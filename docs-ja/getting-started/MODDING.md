[한국어](../../docs/getting-started/MODDING.md) · [English](../../docs-en/getting-started/MODDING.md) · [日本語](MODDING.md) · [简体中文](../../docs-zh-CN/getting-started/MODDING.md)

> このドキュメントは韓国語版の翻訳です。

# 🧪 Muse Dash 実験 MOD 全体ガイド (Modding Guide)

このリポジトリは、Muse Dash のランタイムデータをフックしてノーツ、ボス、楽曲メタデータを素早く実験・拡張するための MOD です。
既存構造を「大掛かりに作り直す」のではなく、ゲームが実行時にメモリ上に展開したオブジェクトを複製したり、UI コンポーネントを操作して任意の値でリアルタイムに上書きする方式です。

---

## 📁 プロジェクト構造

```text
Muse Dash/
├── Mods/
│   └── muse-dash-custom-chart.dll   # ビルド完了した MOD DLL（リリース添付ファイルと同名）
└── hwa/                            # カスタムリソースのルートディレクトリ（オフラインモード）
```

最もよく参照するドキュメントは以下の通りです。

- [比喩で理解する MOD 構造](ANALOGIES.md): 中核概念を比喩で素早く掴む（入門向け）
- [ノーツ実験](../experiments/NOTE_EXPERIMENTS.md): 通常ノーツ、空中ノーツ、ロングノーツ、サンドバッグ、ハート、音符、速度、dt 実験
- [ボス実験](../experiments/BOSS_EXPERIMENTS.md): ボスアクショントリガーと実際のボスプレハブ変更
- [コードファイル別リファレンス](../architecture/CODE_REFERENCE.md): 全 C# ファイルの役割、主要クラス／メソッド、読む順序
- [ログとトラブルシューティング](../guides/LOGGING_AND_TROUBLESHOOTING.md): ログの解釈、ノーツ／ボス／UI が動かないときの確認手順
- このドキュメント: 全体のファイル構造、ビルド、ログ確認、曲タイトル／アーティスト／レベルデザイナー実験

---

## 🏗️ 1. 先に理解しておくべきインゲームメカニズム (Core Concepts)

> この章の概念は比喩でより簡単に掴めます → [比喩で理解する MOD 構造](ANALOGIES.md)

### 1.1 譜面データ: 単一タイムライン構造
`MusicData` は地上／空中ノーツ、障害物、ボス信号が種類別に分かれて格納されるのではなく、すべて tick 順に 1 つのリストへ混ざって入る単一タイムラインです。ゲームは音楽が流れる間、このリストから順番にノーツを取り出して画面に表示します。

実験するときに重要な判断基準は以下の順です。

| 基準 | 意味 |
| --- | --- |
| `noteData.type` | ゲームロジック上でどのノーツかを決定する最も重要な値です。 |
| `noteData.pathway` | 地上／空中レーンです。`0` は地上、`1` は空中です。 |
| `noteData.uid` | ノーツのリソースキーです。シーン、系列、方向情報が混ざっています。 |
| `noteData.prefab_name` | 実際にどのプレハブを付けるかを決定します。UID だけ変えてこの値が元のままだと、見た目がそのままになることがあります。 |
| `noteData.key_audio` | ハート、音符のような特殊ノーツはサウンドまで合わせる方が安全です。 |
| `configData.length` | ロングノーツやサンドバッグのように長さを持つノーツで重要です。 |
| `tick`、`dt`、`showTick` | 配置時刻と画面表示の開始時刻を決定します。 |

---

### 1.2 リスト更新: In-place 方式
ノーツリストを新しい List オブジェクトに差し替えると、そのリストを参照していた他のコンポーネントが古いオブジェクトを見続けてしまい、更新が反映されません。したがって List のメモリアドレスはそのままに、`Clear()` で空にして新しいノーツを詰める **In-place 更新**を使用します。

### 1.3 `[0]` 番スロットの保存
`[0]` 番ノーツはゲームが基準点として使用するため、任意に修正・削除するとノーツがスポーンしなかったり判定が止まったりすることがあります。`[0]` 番は元のまま残し、実験ノーツは `[1]` 番スロットから埋めるのが標準原則です。

---

## 🛠️ 2. 中核ファイルとクイック修正コード情報

### 2.1 主な修正箇所

* **ノーツ実験**: `Database/Stage/DBStageInfoPatch.cs` 内の `ExperimentNotes` 配列を修正
  ```csharp
  private static readonly ExperimentNoteSpec[] ExperimentNotes =
  {
      new ExperimentNoteSpec { Label = "보스1 등장", Uid = "050101", NoteType = 0, Pathway = 0, StartTick = 15.0, BossAction = "in" },
      new ExperimentNoteSpec { Label = "보스1 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, StartTick = 22.0, BossAction = "out" },
      // new ExperimentNoteSpec { Label = "지상 일반 노트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 5 },
  };
  ```
  > ⚠️ **この配列は曲フォルダに BMS がないときにのみ使われます。** BMS がある場合は BMS から生成されたノーツがこの配列の代わりになります（`UseBmsInjection`）。上記のデフォルト 2 行はリポジトリに入っている実際の既定値（ボス登場／退場信号）です。テストするなら BMS がない曲スロットを選んでください。ノーツの書き方は [NOTE_EXPERIMENTS.md](../experiments/NOTE_EXPERIMENTS.md) にあります。
* **楽曲メタデータ**: 曲タイトル・アーティスト・レベルデザイナーは曲フォルダの `info.txt` から読み取ります（[CUSTOM_CHART_GUIDE.md](../guides/CUSTOM_CHART_GUIDE.md)）。`Patches/Menu/Music/PnlMusicOverride.cs` 上部の定数は、`info.txt` も元の曲の検索も失敗したときに使う**フォールバック表示文言**です。
  ```csharp
  private const bool EnableSongTitleExperiment = true;     // 常に true。無効化用ではありません
  private const string ExperimentTitle = "Custom Chart";
  private const string ExperimentArtist = "Custom Artist";
  private const string ExperimentLevelDesignerLabel = "레벨 디자이너";
  private const string ExperimentLevelDesignerName = "Custom Designer";
  ```
* **ボスプレハブ規則**: カスタム譜面（`ShouldApplyExperimentChart`）では、[BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs) の `Boss_InitBossObject_Patch` が **BMS 譜面の最初の `in` ノーツ**（`BmsBossSwapPlanner.ResolveWavInfo`）からボス名とシーン番号を読み取って `InitBossObject` に注入し、バトル途中の差し替え（`swap:<ボス名>:<シーン番号>`）は [BossPatch.DynamicSwap.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs) が処理します。（以前の静的 `BossRewriteRules`/`BossRule` フォールバック配列は削除され、`Boss_SceneBossChange_Patch` はカスタム譜面中の背景シーン切り替えノーツによるボス消失・差し替えを防ぎます。）

---

## 🦖 3. 高度なビジュアル・演出制御ギミック

### 3.1 🌟 リアルタイムボス差し替え (Dynamic Boss Swap)
ステージ演出の途中で 1 体のボスが疲れて退いた後、**まったく別のボスをリアルタイムで交換**して再び舞台に立たせることができます。
1. **`swap:` アクショントリガー**: ボスアクション属性に `swap:<ボス名>:<シーン番号>`（例: `swap:0401_boss:4`）を設定すると、実行時にボスモデルを即座に再構築します。
2. **復活救出**: 前のボスが `out` 演出で退いて完全に非アクティブ化（`SetActive(false)`）されていても、MOD がトリガー時点で親トランスフォームを辿って安全に呼び起こしアクティブ化します。

---

### 3.2 🌟 ALL PERFECT バナーオーバーレイ
曲が終わると表示されるデフォルトの `FULL COMBO!` バラ文字画像 11 枚（`ImgF`、`ImgU` など）を非アクティブ化し、その場所に独自作成した `ALL PERFECT!` バナーを表示する演出です。（比喩説明 → [ANALOGIES.md](ANALOGIES.md#41-all-perfect-バナー--古い看板を消して新しい看板に掛け替える-)）

1. **判定監視**: 判定レコード（`TaskStageTarget.AddScore`）を横取りして `TaskStageTarget` をキャッシュしておき、リザルト画面が出る瞬間（`OnShowVictory`）に Great 0・Miss 0・Cool 0・フルコンボ・実際の精度 100% かを判定します。
2. **シグネチャフォント抽出**: ゲーム内のコミック調フォント（`LuckiestGuy-Regular`）をプレイ中のスコア UI から横取りしてキャッシュします。
3. **スタイリング移植**: ゴールドイエロー色（`Color(1f, 0.85f, 0f)`）に 4px の黒枠（`Outline`）と 6px の影（`Shadow`）を適用してバナーを表示します。オールパーフェクト条件を満たさない場合は、既存のバニラフルコンボバナーをそのまま表示します。

---

### 3.3 🌟 カスタム BGA
VideoPlayer が投影される Quad（`VideoBackgroundQuad`）をカメラの前に固定配置し、ノーツより後ろになるようソーティングオーダーを低く設定して背景動画として敷きます。カメラが動いても動画は画面いっぱいに表示され、ノーツはその前を通過します。（比喩説明 → [ANALOGIES.md](ANALOGIES.md#42-カスタム-bga--カメラレンズの前に固定したスクリーン-)）

---

## 🚀 4. ビルドと反映

1. **準備**: ゲームフォルダがデフォルトパス（`H:\muse dash hwa`）でない場合は環境変数 `GAME_PATH` で指定します。コンパイル時に `<ゲーム>\MelonLoader\net6\*.dll` と `<ゲーム>\MelonLoader\Il2CppAssemblies\*.dll` を参照するため、**MelonLoader を一度実行して `Il2CppAssemblies` が生成されたゲームフォルダ**が必要です。
2. **コンパイル**: リポジトリルートで `build.bat` を実行します。
   ```powershell
   # 開発用デバッグビルド
   .\build.bat
   
   # 配布用リリースビルド
   .\build.bat release

   # ゲームフォルダが異なる場合
   $env:GAME_PATH = 'D:\Games\Muse Dash'; .\build.bat
   ```
   `build.bat` は終了時に `pause` で止まるため、自動化には `dotnet build` を使用してください（`-p:GamePath="..."` でパス指定）。
3. **デプロイ**: `dotnet build` は csproj の `DeployToMods` ターゲットで、`build.bat` は重複コピーを防ぐため `/p:SkipDeploy=true` でビルドした後にスクリプトから 1 回 `<ゲーム>\Mods` へコピーします。コピーに失敗すると `[AutoDeploy] 배포 실패` 警告が出ますが、ゲームが起動中だと DLL がロックされてコピーに失敗するため、ゲームフォルダの DLL 更新日時・サイズが今ビルドしたものと同じか直接確認してください（[CHECKLIST.md](../guides/CHECKLIST.md)）。
4. **実行**: ゲームの **「実験モード」（실험 모드）** タグタブ ➡️ **「実験アルバム」（실험 앨범）** から注入された曲を選択し、譜面実験と演出テストを即座に行えます。
