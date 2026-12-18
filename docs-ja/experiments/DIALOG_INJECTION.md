[한국어](../../docs/experiments/DIALOG_INJECTION.md) · [English](../../docs-en/experiments/DIALOG_INJECTION.md) · [日本語](DIALOG_INJECTION.md) · [简体中文](../../docs-zh-CN/experiments/DIALOG_INJECTION.md)

> このドキュメントは韓国語版の翻訳です。

# カスタムセリフ（Dialog）注入 — 保留された設計

> **状態：保留（Shelved）。** 動作するプロトタイプまで作って検証を終えましたが、現段階で入れる機能ではないと判断し本体から外しました。このドキュメントは将来再導入する際 **最初から掘り起こし直さないための** 記録です。

## コードの復旧方法

プロトタイプ全体がコミット `0220555` に保存されています。元々は `backup/local-main-20260809` ブランチにあったコミットですが、そのブランチを main 履歴へマージ（`d0652a4`、ツリー変更なし）してあるため、ブランチなしでも main から直接取り出せます。復元するときは：

```bash
git show 0220555 --stat
```

```bash
git checkout 0220555 -- "muse dash test/Patches/Media/HwaDialogFile.cs" "muse dash test/Patches/Chart/DialogInjectPatch.cs" "muse dash test/Patches/Chart/DBStageInfoDialogClearPatch.cs"
```

復旧前に下記 **[再導入前に必ず直すこと](#再導入前に必ず直すこと)** 項目を先にお読みください。既知のパースバグが1つ含まれています。

---

## 1. 問題定義

カスタム譜面注入は **ノーツのみ** を差し替えます。そのため原曲に付随するセリフデータがそのまま残り、新しい譜面と無関係なセリフがプレイ中に画面へ表示されます。

必要なのは2点です。

1. カスタム譜面でプレイするとき **原曲セリフを消す**
2. 曲フォルダに `dialog.txt` があれば **その内容をセリフとして流し込む**

---

## 2. ゲーム側データモデル（検証済み）

> この節の `../../Decompiled/...` リンクは **ローカル専用** です。`Decompiled/` は `.gitignore` 対象のためリポジトリに含まれません — Il2CppInterop が生成したプロキシ アセンブリを逆コンパイルした参照資料であり、開けない場合は直接ダンプしてください。型・メンバー名だけでも内容は追えるよう記述しています。

セリフは `DBStageInfo` のディクショナリ2つに入っています。

| メンバー | 型 | 役割 |
|---|---|---|
| `sceneDialogEvents` | `Dictionary<string, List<GameDialogArgs>>` | **言語別** セリフ原本。キーは `"English"`、`"Korean"` 等 |
| `sceneDialogDictionary` | `Dictionary<Decimal, List<GameDialogArgs>>` | **時刻別** セリフ。ティックトリガーが実際に参照する側 |

両方とも auto-property です — `DBStageInfo.cs` に `<sceneDialogEvents>k__BackingField` / `<sceneDialogDictionary>k__BackingField` が存在します。**つまりバッキングフィールドへの直接書き込みはプロパティ setter を呼ぶのと完全に同一であり、省略されるロジックはありません。**（setter は `protected` のためバッキングフィールド経路を使う方が簡便です。）

### `GameDialogArgs` フィールド

IL2CPP struct のためインターロップでは `sealed class GameDialogArgs : ValueType` として生成され、**`List` に入れた瞬間に値がコピー** されます。したがって全フィールドを埋めてから `Add` する必要があります。

| フィールド | 備考 |
|---|---|
| `index` | プロトタイプはすべて `0` を入れて問題なく動作。ゲームがソート/識別に使うかは未確認 |
| `time` | `Decimal`。時刻別ディクショナリのキーと同じ値である必要あり |
| `dialogType` | 吹き出しスプライト選択 |
| `dialogIndex` | 吹き出し位置（上/下） |
| `dialogState` | `None` / `Show` / `Hide` — `DialogState.cs` |
| `text`, `speed`, `fontSize`, `textColor`, `bgColor`, `dialogSize`, `alignment` | 表示属性 |

### タイプ/方向定数はハードコードしないこと

`GameDialogArgs` が **static 定数を直接公開しています**：

- `DIALOG_TYPE_ROLE`, `DIALOG_TYPE_BOSS`, `DIALOG_TYPE_UI`
- `DIALOG_UP`, `DIALOG_DOWN`

プロトタイプは実測した `0`/`1`/`2` を `DialogTypeCodes` / `DialogDirCodes` へハードコードしました。**再導入時はゲーム定数をランタイムに読んでください。** ゲームバージョンが上がっても生き残ります。

### 実測したスタイル値（公式曲 `how_to_make_otoge_kyoku`）

| 項目 | 値 |
|---|---|
| 文字色 | 白 |
| 整列 | `Center` |
| 表示速度 | `1.0` |
| ボックス基本サイズ | `300x150` |
| UI **下側** 吹き出しのみ | 横幅 `400` |
| ゲームのクランプ範囲 | `150x100` 〜 `1200x200`（`DialogSubControl`） |
| `bgColor` | `(0, 0, 0, 0.498)` — **画面に反映されない。** 吹き出しはプレハブスプライト（`TalkBaseImg` の roleLT/roleLB、bossRT/bossRB、asideUp/asideDown）で描画される |

吹き出しを開く行は原本同様 **同時刻に `Show`＋`None` の2項目** として展開する必要があります。

---

## 3. フック箇所と順序（ここが核心）

| 対象 | タイミング | 行うこと |
|---|---|---|
| `DBStageInfo.SetDialogArgs` | **Postfix** | 原曲セリフ除去 |
| `DBStageInfo.DialogDataToDic` | **Postfix** | 上に同じ（別経路で再構成される場合をカバー） |
| `GameMusicScene.InitTimer(Decimal)` | **Prefix** | `dialog.txt` セリフ注入 |

### 必ず `InitTimer` **直前** に注入する必要があります

`InitTimer` がティックタイムラインを作る際、**その時点で存在するセリフ時刻に対してのみ** トリガーを登録します。後からディクショナリを埋めても `DialogEventTrigger` は永遠に呼ばれません。（実測確認済み）

この事実の派生結論が1つあり、下記 [未解決課題](#5-未解決課題再導入時に確認) (B) に記載しています。

### なぜ `Clear()` ではなく新規ディクショナリへ差し替えるのか

`SetDialogArgs` へ渡された元ディクショナリは他箇所でキャッシュ/共有されている可能性があります。中身を `Clear()` すると **純正曲プレイにまで** 影響が残る恐れがあります。空のディクショナリへ **差し替え** れば元オブジェクトはそのまま残り、次の曲ロード時に元データが正常に再充填されます。

### パッチシグネチャ注意

`InitTimer` は必ず引数型を明示する必要があります：

```csharp
[HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), "InitTimer", new Type[] { typeof(Il2CppSystem.Decimal) })]
```

同名メソッドが `GameMusic.InitTimer(Decimal)`、`MainManager.InitTimer()` にもあります。`SetDialogArgs` / `DialogDataToDic` はオーバーロードが各1つのみのため文字列名だけで曖昧性はありません。

---

## 4. `dialog.txt` 形式

スラッシュ区切り、後ろの欄は省略可能：

```text
// 時間 / タイプ / 方向 / 状態 / フォント / ボックスサイズ / テキスト
5초    / ui   / 아래 / 활성화   / 30 / 400x150 / 첫 줄입니다
7.25초 /      /      /          /    /         / 두 번째 줄
9초    /      /      / 비활성화 /
```

- **タイプ/方向/フォント/ボックスサイズを空にすると直前行の値を引き継ぎます。** そのため `5초 / こんにちは` のように2欄だけ書いても構いません。
- **状態を空にすると**、その吹き出しが閉じていれば開く処理、開いていればテキスト差し替えとして処理します。
- **最後の欄は常にテキストです。** したがって状態だけ指定してテキストを書かないときは **後ろにスラッシュをもう1つ打って** 空のテキスト欄を作る必要があります（上記例の `9초` 行）。これを抜かすと状態単語がテキストとして出力されます — [下記バグ](#再導入前に必ず直すこと) 参照。
- テキストにスラッシュを含めるには前の6欄をすべて埋めてください（空欄でも構わないのでスラッシュだけ並べればよい）。7番目の欄からはスラッシュを含め丸ごとテキストとして扱われます。
- テキスト内の `\n` は改行になります。
- `//` または `#` で始まる行と空行は無視します。
- **ファイルは UTF-8 で保存してください。** パーサーが `File.ReadAllLines` を使うため CP949(ANSI) で保存されたハングルは例外なく静かに文字化けします。

### 使用可能な単語

| 欄 | 値 |
|---|---|
| タイプ | `ui`·`방백` / `boss`·`보스` / `role`·`캐릭터`·`주인공` |
| 方向 | `위`·`up`·`위쪽` / `아래`·`down`·`아래쪽` |
| 状態 | `활성화`·`show`·`열기`·`표시` / `비활성화`·`hide`·`숨김`·`닫기` / `유지`·`갱신`·`update`·`none`（または空欄） |
| ボックスサイズ | `400x150` または横幅のみ `400` |

### 時間精度

ゲームの時刻別ディクショナリキーが小数第2位までなので、パーサーも小数第2位に丸めて揃えないとティックが正確に一致しません。

ただしプロトタイプは `Math.Round(double, 2, AwayFromZero)` を使いましたが double 表現誤差のため `0.145 → 0.14` になります。2桁の意味を正確に守るには **`decimal` で直接パース** してください。

---

## 再導入前に必ず直すこと

### 状態単語がテキストとして出力されるパースバグ

プロトタイプのパーサーは **最後の欄を常にテキストとして扱います**。そのため `9초 / / / 비활성화` のように4欄だけ書くと状態欄（index 3）が範囲外へ押し出されて空欄になり、結果として：

- 状態 → 空欄継承 → スロットが開いているので `Update`
- テキスト → `"비활성화"`

つまり **吹き出しが閉じる代わりに「비활성화」と書かれた吹き出しが出ます。** `5초 / hide` も同類です。

実際の動作を表にすると：

| 入力 | 欄数 | 状態欄 | テキスト | 結果 |
|---|---|---|---|---|
| `9초 / / / 비활성화` | 4 | （空欄継承） | `비활성화` | ❌ テキストとして出力 |
| `9초 / / / 비활성화 /` | 5 | `비활성화` | （空欄） | ✅ 正常終了 |

原因は `HwaDialogFile.Column()` の `lastMiddle = columns.Length - 2` です。上記 §4 形式解説ではすでに正しい側（`/` 1つ追加）で記載していますが、再導入時には **テキストが状態単語と完全一致するのに状態欄が空なら警告を出すガード** を入れて同じ罠を二度と踏まないようにしてください。

---

## 5. 未解決課題（再導入時に確認）

### (A) `delay` とセリフ時刻整列

原本に `GameDialogArgs.FixDialogDelay(argsDic, Decimal delay)` が存在します。すなわち **スキーマ自体がセリフ時刻の delay 補正を前提** としています。

現ビルドでは `CallerCount(0)` のため呼ばれていないように見え、それゆえ `dialog.txt` の生の秒数をそのまま使ったプロトタイプが正常動作しました。

**ただし本 MOD は仮想曲の `DBStageInfo.delay` getter を直接オーバーライドします**（`Patches/Diagnostics/OffsetHookPatches.cs`）。ノーツタイムラインが `delay` を消費するならノーツだけずれてセリフはずれず **正確に delay 分だけ食い違います。**

> 確認方法：マニフェスト `delay` に 2秒ほど入れ、ノーツとセリフが一緒にずれるか A/B 確認。

### (B) 注入後に `SetDialogArgs` が再度呼ばれるとセリフが永久消失する

元シグネチャが `SetDialogArgs(dialogArgs, bool isRefresh)` のため **リフレッシュ経路が存在** します。

順序が `除去(Postfix)` → `注入(InitTimer Prefix)` ですが、`InitTimer` 以降に `SetDialogArgs` が再び呼ばれると除去パッチが注入分を消します。そして §3 で確認した事実（`InitTimer` 以降に埋めてもトリガー未登録）により **再注入しても救えません。**

> 対策：注入済みフラグを持ち、除去パッチがその後で実行されたら警告ログを残してください。静かに消える代わりにログで捕捉できます。

### (C) 言語キーが同じ List インスタンスを共有

プロトタイプは5言語（`English`、`ChineseS`、`ChineseT`、`Japanese`、`Korean`）キーに **同一の `List` オブジェクト** を入れました。どの言語でプレイしても同じセリフを見せる意図でしたが、ゲームが `GameDialogArgs.Format` を回し直すと同リストを5回触ります。言語別にリストを分けて作るコストはゼロです。

---

## 6. 高水準/低水準についての整理

この機能には **別途の「低水準の答え」は存在しません。** 高水準で書いた Harmony パッチが **すでにネイティブデトゥア** であるためです。

根拠（インストール済みバイナリ基準、MelonLoader 0.7.3）：

| 確認対象 | 発見内容 |
|---|---|
| `Il2CppInterop.HarmonySupport.dll` | `Il2CppDetourMethodPatcher`, `nativeDetour` |
| `MelonLoader.dll` | `il2CppDetourMethodPatcher`, `NativeDetour`, `NativeHookAttach`, `NativeHookDetach`, `NativeUtils` |

そしてデトゥアが刺さる **C++ 原メソッドポインタがインターロップアセンブリにそのまま露出** しています（`DBStageInfo.cs`）：

```text
NativeMethodInfoPtr_SetDialogArgs_Public_Void_Dictionary_2_String_List_1_GameDialogArgs_Boolean_0
```

`[HarmonyPatch(typeof(DBStageInfo), "SetDialogArgs")]` → HarmonySupport がその `IntPtr` を取り出し → ネイティブデトゥア設置。`MelonUtils.NativeHookAttach` で手書きしても **同じアドレス** を叩きます。違いは利得ではなく損失です：隠れた `MethodInfo*` 末尾引数を手動マーシャリングする必要があり、GC ハンドルを手動管理しなければならず、Harmony のパッチ別例外隔離を失います。

### 手動低水準フックが実際に必要な条件

1. インターロッププロキシがない対象 — AOT インライン化され独立ネイティブ関数がない場合（`CallerCount(0)`）、難読化、未生成ジェネリックインスタンス
2. `il2cpp_*` ランタイムエクスポートのように **マネージドでない** 関数
3. Harmony がマーシャリングできないシグネチャ（byref struct、非標準呼出規約）

セリフフック箇所はいずれも該当しません。`GameMusicScene.InitTimer` は `CallerCount(2)` であり、`SetDialogArgs` / `DialogDataToDic` もプロキシとメソッドポインタが正常です。

### 低水準と錯覚しやすいもの

- **`_sceneDialogEvents_k__BackingField` 直接書込** — フィールド書込であって **インターセプトではありません。** プロパティを迂回しているのでありランタイムを迂回しているのではありません。
- **`Il2CppSystem.*` 型使用** — 単なるインターロップ型です。

---

## 関連ドキュメント

- [CUSTOM_CHART_GUIDE.md](../guides/CUSTOM_CHART_GUIDE.md) — カスタム譜面フォルダ構造とリソース規約
- [MOD_SYSTEM_BLUEPRINT.md](../architecture/MOD_SYSTEM_BLUEPRINT.md) — 全フック箇所一覧
- [BMS_PARSING.md](../guides/BMS_PARSING.md) — ノーツ時間基準（セリフ時間と同基準）
