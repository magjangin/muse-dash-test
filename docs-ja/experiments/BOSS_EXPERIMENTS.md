[한국어](../../docs/experiments/BOSS_EXPERIMENTS.md) · [English](../../docs-en/experiments/BOSS_EXPERIMENTS.md) · [日本語](BOSS_EXPERIMENTS.md) · [简体中文](../../docs-zh-CN/experiments/BOSS_EXPERIMENTS.md)

> このドキュメントは韓国語版の翻訳です。

# ボス実験ガイド

ボス実験では「ボスアクショントリガー」と「実際のボスプレハブ」を必ず分けて見る必要があります。両者は同じように見えますが役割が異なります。

> [!NOTE]
> 以下の `ExperimentNotes` 例は **BMS が無い曲** でのみ使われます。BMS 譜面として作る場合は WAV ファイル名先頭の 6桁 UID（末尾 4桁 `0101`=登場、`0102`=退場 等、例：`010101_ボス登場_dt0.wav`）で同じトリガーを表現します（[BMS_PARSING.md](../guides/BMS_PARSING.md)）。

| 区分 | 編集箇所 | 意味 |
| --- | --- | --- |
| ボスアクショントリガー | `DBStageInfoPatch.cs`（`Patches/Chart/`）の `ExperimentNotes` | `in`、`boss_far_atk_1_start`、`boss_far_atk_2_start`、`out` などのボス動作を実行 |
| 実際のボスプレハブ | BMS 譜面の最初の `in` ノーツ（`BossPatch.cs` `TryGetFirstBmsBoss`、動的差し替えは `BossPatch.DynamicSwap.cs`） | 画面に表示されるボスオブジェクトを決定 |

## 中核概念

ボスアクショントリガーノーツは画面に見えるノーツではありません。`prefab_name=empty_000` の空トリガーを譜面に入れ、そのトリガーがボスへ `in`、`boss_far_atk_1_start`、`boss_far_atk_2_start`、`out` といった命令を伝える構造です。

実際のボスモデル／オブジェクトは `empty_000` からは出ません。実際のボスはゲームの `Boss.InitBossObject(name, scene, isLast)` 呼び出しで生成されます。そのため別シーンのボスを呼び出したい場合は、`BossPatch.cs` で `name` と `scene` を変更する必要があります。

## ボスアクショントリガーの作成

編集箇所：

```text
muse dash test/Patches/Chart/DBStageInfoPatch.cs
```

例：

```csharp
new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 시작", Uid = "050107", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_start", StartTick = 16.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 후속(종료)", Uid = "050108", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_end", StartTick = 17.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 시작", Uid = "050109", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_start", StartTick = 18.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 후속(종료)", Uid = "050110", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_end", StartTick = 19.0 },
new ExperimentNoteSpec { Label = "보스 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, BossAction = "out", StartTick = 22.0 },
```

`NoteType=0` のボスアクショントリガーに `BossAction` を入れると、自動的に以下の値が適用されます。

- `prefab_name=empty_000`
- `key_audio=""`
- `boss_action` は指定した値
- `Dt` を省略すると `dt=0`
- `showTick=tick`

ボス弾幕は上記の規則と異なります。`xx=06/07/08`、`yy=01/04` 系統は `NoteType=1` の視認できる一般ノーツです。`BossAction` を入れることはできますが、プレハブは `empty_000` ではなく一般ノーツと同様に `{uid}_road_nor_1` または `{uid}_air_nor_1` を使います。`Dt` は 0.7 程度が適切です。ボスアクションなしで弾幕だけを作る場合は `BossAction` を空にするか省略します。

```csharp
new ExperimentNoteSpec { Label = "보스 발사체만 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "" },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, PrefabName = "070601_road_nor_1", BossAction = "boss_far_atk_1_R", Dt = 0.7 },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070701", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "boss_far_atk_2", Dt = 0.7 },
```

確認された弾幕アクション：

| UID パターン | Pathway | プレハブ例 | `BossAction` |
| --- | --- | --- | --- |
| `**0601` | `0` | `070601_road_nor_1` | `boss_far_atk_1_R` |
| `**0604` | `1` | `070604_air_nor_1` | `boss_far_atk_1_L` |
| `**0701` | `0` | `070701_road_nor_1` | `boss_far_atk_2` |

ノーツの `scene` を直接合わせたい場合は `Scene` を指定できます。この値は `BossAction` とは別に `noteData.scene` のみを上書きします。

```csharp
new ExperimentNoteSpec { Label = "보스 등장 씬 테스트", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", Scene = "scene_00", StartTick = 15.0 },
```

`Dt` を直接指定すると、直接指定値が優先されます。

```csharp
new ExperimentNoteSpec { Label = "보스 등장 dt 테스트", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0, Dt = 0.25 },
```

シーン切り替えノーツは `0004xx` 系統です。このノーツは `ibms_id` が `sceneInfo` 辞書のキーと一致して初めて実際の切り替えが発生します。

```csharp
new ExperimentNoteSpec { Label = "씬 변환 노트", Uid = "000401", NoteType = 9, Pathway = 0, StartTick = 20.0, PrefabName = "000401", KeyAudio = "0", IbmsId = "1O" },
```

> [!WARNING]
> 以前の例では `BossAction = "0", Scene = "0"` を併記していましたが、**`Scene` を `"0"` に直接指定すると実在しない `scene_00` が登録されて紫（マゼンタ）画面になります。** `Scene` は空のままにしておけば複製元ノーツの実際のシーンを引き継ぎます（[NOTE_EXPERIMENTS.md のシーン切り替えノーツ節](NOTE_EXPERIMENTS.md#シーン切り替えノーツ) 参照）。

`000401` は `IbmsId = "1O"` であり、ログ上では `sceneInfo[1O]=1` としてマッピングされます。シーン切り替え時には `Boss.SceneBossChange` も呼ばれますが、現在の `Boss_SceneBossChange_Patch` は**呼び出しを Verbose ログにのみ残す観察用**でありインデックスを変更しないためボスが維持されます。

観察された `IbmsId` マッピング：

| UID | `IbmsId` | `sceneInfo` |
| --- | --- | --- |
| `000401` | `1O` | `1` |
| `000402` | `1P` | `2` |
| `000403` | `1Q` | `3` |
| `000404` | `1R` | `4` |
| `000405` | `1S` | `5` |
| `000406` | `1T` | `6` |
| `000407` | `1U` | `7` |
| `000408` | `1V` | `8` |
| `000409` | `1W` | `9` |
| `000410` | `1X` | `10` |
| `000412` | `1Y` | `12` |

## UID メモ

UID 先頭2桁 `zz` はシーン系統です。ボストークンは末尾4桁（`xxyy`）基準で以下のように観察されています。

| 末尾4桁 | 観察された動作 |
| --- | --- |
| `0101` | `in` |
| `0107` | `boss_far_atk_1_start` |
| `0108` | `boss_far_atk_1_end` |
| `0109` | `boss_far_atk_2_start` |
| `0110` | `boss_far_atk_2_end` |
| `0102` | `out` |

ボスは通常 `in -> action -> out` の順に配置してテストする方が安全です。離れすぎた tick に配置すると動作確認が紛らわしくなるため、最初は近い時間帯に固めて実験するのがよいです。

### ボス UID の読み方

ボスアクション UID も全体形式は `zzxxyy` として見ます。

```text
050101
││└─ 01 = 詳細アクション値
│└── 01 = ボスアクション系統
└─── 05 = シーン系統
```

すなわち `050101`、`040101`、`070101` はすべて末尾4桁だけ見れば `0101`、ボス登場アクションです。ただし先頭2桁 `zz` はシーン系統なので、現在の譜面／シーンと大きくかけ離れた値を入れるとロードの流れと噛み合わない場合があります。

> [!WARNING]
> ゲーム公式データでは**シーン `07`・`08` でボス動作番号が異なります**（`070107` は遠距離 **2** 開始）。下の表は Mod が BMS で使う番号であり、かつ `05` シーンの公式番号です。シーン別比較は [NOTE_REFERENCE.md 6節](../guides/NOTE_REFERENCE.md#6-ボス動作xx01) を参照してください。

現在の実験で重要視している値は以下のとおりです。

| 例 UID | 末尾4桁 | `BossAction` | `prefab_name` | `dt/showTick` デフォルト値 | メモ |
| --- | --- | --- | --- | --- | --- |
| `050101` | `0101` | `in` | `empty_000` | `dt=0`、`showTick=tick` | ボス登場 |
| `050107` | `0107` | `boss_far_atk_1_start` | `empty_000` | `dt=0`、`showTick=tick` | ボス遠距離1攻撃開始 |
| `050108` | `0108` | `boss_far_atk_1_end` | `empty_000` | `dt=0`、`showTick=tick` | ボス遠距離1攻撃終了 |
| `050109` | `0109` | `boss_far_atk_2_start` | `empty_000` | `dt=0`、`showTick=tick` | ボス遠距離2攻撃開始 |
| `050110` | `0110` | `boss_far_atk_2_end` | `empty_000` | `dt=0`、`showTick=tick` | ボス遠距離2攻撃終了 |
| **`020113`** | **`0113`** | **`multi_atk_48`** | `boss_multihit_160` | `type=8`、`configLength > 0` | **ボスサンドバッグ/連打開始** |
| **`020114`** | **`0114`** | **`multi_atk_48_end`** | `boss_multihit_160` | `type=8`、`configLength > 0` | **ボスサンドバッグ/連打終了** |
| `050102` | `0102` | `out` | `empty_000` | `dt=0`、`showTick=tick` | ボス退場 |

> [!IMPORTANT]
> **ボスサンドバッグ/連打（Boss Multi-hit）実データ規格の確定（`zz0113` & `zz0114`）**
> - **ボスサンドバッグ開始（`zz0113`）**：`type=8`（Sandbag）、`boss_action="multi_atk_48"`、`prefab_name="boss_multihit_160"`、`configData.length > 0`
> - **ボスサンドバッグ終了（`zz0114`）**：`type=8`（Sandbag）、`boss_action="multi_atk_48_end"`、`prefab_name="boss_multihit_160"`、`configData.length > 0`
> - サンドバッグノーツは中間行がない**単一 `MusicData` スロット + `configData.length`** 構造で生成されます。
> - **⚠️ 一般サンドバッグ参考**：ボスサンドバッグと異なり、**一般サンドバッグ（モンスター形態の連打）**はシーン／ステージ／デザインごとのモンスタープレハブや UID 候補（`010401`、`020401`、`030401` 等）が多すぎて単一規格として特定するのが困難です。

`empty_000` はボスアクションノーツのプレハブ名です。名前のせいでボスプレハブのように見えますが、実際の役割は「見えないアクショントリガー」です。

### ボスノーツとボスアクションの違い

ドキュメントやログを見る際は、以下の系統を分けて見ることが重要です。

| 系統 | UID パターン | 主に見える `type` | 意味 |
| --- | --- | --- | --- |
| ボスアクショントリガー | `**0101`, `**0107`, `**0108`, `**0109`, `**0110`, `**0102` | `0` | ボス登場／遠距離攻撃／退場コマンド |
| ボス弾幕 | `**0601`, `**0604`, `**0701`, `**0704`, `**0801`, `**0804` | `1` | ボスが撃つ一般型ノーツ。`empty_000` ではなく一般ノーツプレハブを使用 |
| ボス歯車 | `**09yy` | `2` | ボス演出が混ざった歯車系統 |
| ボス 1回叩き | 元のボス打撃系統 | `5` | 弾幕とは別個のボス打撃ノーツ |
| サンドバッグ/マルチヒット | `**04yy` | `8` | 長さを持つ単一スロットのマルチヒット |

したがって「ボスが出ない」という問題は通常次の種類に分かれます。

- ボスアクショントリガーが入っていない場合：`DBStageInfoPatch.cs`（`Patches/Chart/`）の `ExperimentNotes` と `empty_000` ログを確認します。
- 実際のボスモデルが狙ったものに変わっていない場合：BMS の最初の `in` ノーツ（`BmsBossSwapPlanner`）と `Boss.InitBossObject` ログを確認します。（以前コードにあった静的 `BossRewriteRules` フォールバック配列は削除されたため、`in` ノーツが無い譜面はホスト原本のボス名がそのまま維持されます。）
- ボスのシーン切り替えが疑われる場合：`Boss.SceneBossChange` ログ（`LogLevel = "Verbose"`）を確認します。カスタム譜面プレイ中（`!IsDynamicBossSwap`）は背景シーン切り替えノーツで現在のボスが消えないよう `Boss_SceneBossChange_Patch` が元呼び出しを止めます（`return false`）。公式曲や `swap:` 動的差し替え中は元の `SceneBossChange` がそのまま実行されます。
- 音楽シーン自体が別のものとしてロードされるか確認するには `[GameMusicScene.LoadScene]` ログを見ます。カスタム曲は `info.txt` の `` `씬번호` ``（「シーン番号」、`scene_NN`）へシーン名が書き換わってロードされます（`GameMusicScenePatch.cs`）。

## ボスノーツ歯車候補 UID

`xxyy` 基準でボスノーツ歯車候補と見なした UID は以下のとおりです。

| `xxyy` | 備考 |
| --- | --- |
| `0902` | ボスノーツ歯車候補 UID |
| `0903` | ボスノーツ歯車候補 UID、`boss_far_atk_1_R` の可能性が高い |
| `0906` | ボスノーツ歯車候補 UID、`boss_far_atk_1_L` の可能性が高い |
| `0908` | ボスノーツ歯車候補 UID |
| `0909` | ボスノーツ歯車候補 UID、`boss_far_atk_2` の可能性が高い |
| `0911` | ボスノーツ歯車候補 UID |
| `0912` | ボスノーツ歯車候補 UID、`boss_far_atk_2` の可能性が高い |

実際のログと併せて見ると良いプレハブ／地上・空中情報は次のように整理できます。

| `xxyy` | `pathway` | 意味 | プレハブ例 |
| --- | --- | --- | --- |
| `0902` | `0` | 地上 | `090902_road_1_nor_2` |
| `0903` | `0` | 地上 | `010903_road_1_nor_3` |
| `0906` | `1` | 空中 | `010906_air_1_nor_3` |
| `0908` | `0` | 地上 | `090908_road_2_nor_2` |
| `0909` | `0` | 地上 | `010909_road_2_nor_3` |
| `0911` | `1` | 空中 | `090911_air_2_nor_2` |
| `0912` | `1` | 空中 | `010912_air_2_nor_3` |

ここで `pathway=0` は地上（`road`）、`pathway=1` は空中（`air`）です。プレハブは通常 `{uid}_{road/air}_{nor/up/down}_{variant}` の形式に見え、末尾の数字（`2`、`3` など）はバリエーション番号のように観察されます。

`0902 = boss_far_atk_1_R`、`0908 = boss_far_atk_2`、`0911 = boss_far_atk_2` である可能性が高いです。

`boss_far_atk_1_R` は地上である可能性が高く、`boss_far_atk_1_L` は空中である可能性が高いです。`boss_far_atk_2` はまだ完全には解明できていません。

`boss_far_atk_2` は `_road_2_nor_2` や `_air_2_nor_2` 系統プレハブである可能性が高いです。

ボス無しで生成したい場合は `BossAction` を空にするか省略すればよいです。

例：

```csharp
new ExperimentNoteSpec { Label = "보스 기어 노트 070902", Uid = "070902", NoteType = 2, Pathway = 0, PrefabName = "070902_road_1_nor_2", KeyAudio = "sfx_jump", BossAction = "boss_far_atk_1_R", StartTick = 20.0, Dt = 0.7 },
```

## 実際のボスプレハブを変更する

実装箇所：

```text
muse dash test/Patches/Battle/Scene/BossPatch.cs
muse dash test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs
```

> [!NOTE]
> カスタム譜面を適用中のとき、`Boss.InitBossObject` は **BMS 譜面の最初の `in` ノーツ**（`TryGetFirstBmsBoss`）からボス名・シーン番号を読み取って適用し、続く `swap:` 用ボスも `PrewarmBmsBosses` で事前ロードします。（以前コードにあった `BossRewriteRules` / `BossRule` 静的フォールバック配列は削除されたため、`in` ノーツがない譜面はホスト原本のボスをそのまま使います。クリスマス設定がオンの曲の 5番ボスは `0501_boss_christmas` に正規化されます。）公式曲（カスタム譜面未適用）では何も変更しません。

BMS `#WAVxx` にて `040101_등장.wav`（先頭2桁 `04` = `scene 4` → `0401_boss`、末尾4桁 `0101` = `in`）のようにボス登場ノーツを配置すると、自動的に該当ボスプレハブが選択されます。（実験ノーツでテストするときも `in` WAV 定義または `swap:0401_boss:4` アクションを使います。）

## ログ確認

実際のボスプレハブ変更が適用されると、以下のように出力されます。

```text
Il2Cpp.Boss.InitBossObject 호출: name=0501_boss, scene=5, isLast=True, instance=...
Il2Cpp.Boss.InitBossObject: BMS 첫 'in' 노트를 통한 동적 보스 매핑 적용 -> name=0401_boss, scene=4
Il2Cpp.Boss.InitBossObject 완료: name=0401_boss, scene=4, isLast=True
```

公式曲（またはカスタム譜面が適用されなかった回）では `호출` 行の次に `Il2Cpp.Boss.InitBossObject: 변경 건너뜀 (...)` が出力され、値はそのままです。`호출`・`변경 건너뜀` の2行は 2026-11-12 から `LogLevel = "Verbose"` のときのみ出力されます。

ボスアクショントリガーが追加されるとノーツログにも表示されます。

```text
실험 노트 추가: 보스 등장 #1/1, objId=1, tick=15, dt=0, showTick=15, speed=..., uid=050101, type=0, pathway=0, prefab=empty_000
```

## よく混同される点

`empty_000` はボスプレハブではありません。ボスアクションを実行させる空トリガーです。実際のボスモデルは `BossPatch.cs` の `NewName`、`NewScene` で決まります。

`zz` はシーン系統です。先頭2桁が異なる UID を入れると、現在ロードされているボスの流れと噛み合わず表示されないことがあります。

`NoteType=0` ボスアクショントリガーは画面に一般ノーツのように見えないのが正常です。ボス弾幕は `BossAction` があっても `NoteType=1` と一般プレハブを使うため画面に見えるノーツになります。

## 出ないときのチェックリスト

- `ExperimentNotes` に `BossAction="in"` が実際に入っているか
- アクショントリガーなら `실험 노트 추가` ログに `prefab=empty_000` が出ているか
- ボス弾幕なら `prefab=070601_road_nor_1` のような一般プレハブと `dt=0.7` が出ているか
- `dt=0`、`dt=0.7` または直接指定した `Dt` が意図どおり出ているか
- `Boss.InitBossObject: … 매핑 적용` ログが出ているか（`변경 건너뜀` ならカスタム譜面が適用されていないプレイです）
- `NewName`、`NewScene` の組み合わせが実在するボスか
- `in -> action -> out` の順序が不自然すぎないか
- ゲームがその区間で実際にボスを初期化するタイミングになっているか

## 実験の推奨順序

最初はボスアクション（`ExperimentNotes` または BMS 最初の `in` ノーツ）1つだけを入れます。

```csharp
new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
```

他シーンのボスを出すには BMS 最初の `in` ノーツの 2桁シーンコード（`040101` 等）を指定するか、`BossAction = "swap:0401_boss:4"` 動的スワップを使います。

ボスが出現したら `boss_far_atk_1_start`、`boss_far_atk_1_end`、`boss_far_atk_2_start`、`boss_far_atk_2_end`、`out` を追加します。一度に多くの変数を変えると原因の特定が難しくなります。

## リアルタイムボス交代（Dynamic Boss Swap）

ステージ進行中に1体のボスが退場した後、**まったく異なる種類のボスをリアルタイムで入れ替えて登場させる**演出を実装できます。

### 動作原理

1. **`swap:[ボス名]:[シーン]` キーワードを使用**：
   譜面のボスアクション（`BossAction`）属性に `swap:ボス名:シーン番号`（例：`swap:0401_boss:4`）を記述すると、Mod がそれを検出します。
2. **`out` 退場による非アクティブ化の自動復旧**：
   前のボスが `out` アクションを再生して画面外へ退場すると、ボスオブジェクトが非アクティブ化（`SetActive(false)`）されます。Mod は `swap:` キーワードが入った瞬間にボスオブジェクトとその親を強制的にオン（`SetActive(true)`）にした後、新しいボスを注入します。

   > ⚠️ **`Il2Cpp.Boss` は `MonoBehaviour` ではありません。**
   > デコンパイル確認の結果、`public class Boss : Il2CppSystem.Object` です。したがって
   > `boss.Cast<UnityEngine.Component>()` は成立せず、常に
   > `Can't cast object of type Boss to type UnityEngine.Component` をスローします。
   > （このドキュメントもしばらく「Unity コンポーネントへのキャストで起こす」と書かれていましたが、
   > そのコードは例外が `catch` に握り潰されて**一度も実行されたことがありませんでした。**）
   >
   > ボスの `GameObject` は **`boss.m_CurBossObject`**（`GameObject` フィールド、今画面にあるボスインスタンス）で取得します。
   >
   > 併用できる状態メンバ：`m_BossObjects`（`Dictionary<int, GameObject>`）、
   > `m_CurBossIndex`、`curBossIsIn`、`BossHasEntered`、`m_DisappearBoss`、`SetDisappear(bool)`。
   >
   > `InitBossObject` は `m_CurBossObject` を新しいボスに差し替えるため、
   > **アクティブ化は `InitBossObject` の前後で2回**行って初めて新しいオブジェクトまでオンになります。

   > ⚠️ **`boss.go` は交代中に使ってはいけません。**
   > `Boss` には `GameObject go` プロパティがありますが、交代時点で呼ぶと
   > `KeyNotFoundException`（`Dictionary.get_Item`）をスローします。
   > Boss の唯一の辞書は `m_BossObjects`（キー = **シーン番号**）ですが、
   > 実測ではキーが `[9, 8]` である一方、`m_CurBossIndex` は `2` でした。
   > すなわち `m_CurBossIndex` は `m_BossObjects` のキーではないため `get_go` が成立しません。
   > 実際にボスを蘇らせるのに必要なものも `m_CurBossObject` 1つだけでした。

   **実測ログ（正常動作時）** — 3段階すべて `[DynamicSwap.State]` として出力されます。

   ```text
   ① swap 요청 직전   : curBossObject='0901_boss'(self=True,  hierarchy=True ), curBossIndex=2, bossObjects=1개[9],   curBossIsIn=False
   ② InitBossObject 직후: curBossObject='0801_boss'(self=False, hierarchy=False), curBossIndex=2, bossObjects=2개[9,8], curBossIsIn=False
      [DynamicSwap] InitBossObject 후/m_CurBossObject: '0801_boss'이(가) 꺼져 있어 강제로 켰습니다.
   ③ Play(in) 직후    : curBossObject='0801_boss'(self=True,  hierarchy=True ), curBossIndex=2, bossObjects=2개[9,8], curBossIsIn=True
   ```

   読み方：
   - ②で新しいボスが**オフになった状態で**生成されます。ここでオンにしないとスワップが画面に出ません。
   - ③で `self`/`hierarchy` が `True`、`curBossIsIn` が `True` なら成功です。
   - ③でも `self=False` ならアクティブ化が妨げられており、`curBossIsIn=False` なら `Play("in")` が効いていません。
3. **リダイレクションフィルタの迂回**：
   動的交代中に呼ばれる `InitBossObject` が再び BMS 最初の `in` ノーツマッピングや `SceneBossChange` 遮断に引っかからないよう、`CustomPlaySession.Current.IsDynamicBossSwap` フラグで迂回します（交代呼び出しが終わると `finally` でオフになります）。
4. **自動登場演出**：
   新しいボスプレハブが組み立てられた直後、内部的に登場アニメーション（`Play("in")`）を自動トリガーし、即座に滑らかに画面内へ飛び込んでくるようにします。

### リアルタイム交代設定例（`DBStageInfoPatch.cs`）

以下のタイムラインは、最初の黒虎ボスが攻撃後に**完全に退場（`out`）**したあと、新しいピンク音楽ボスへ交代する高難易度タッグマッチ演出の定石例です。

```csharp
private static readonly ExperimentNoteSpec[] ExperimentNotes =
{
    // [1] 보스1 등장 및 1페이즈 공격 후 완전 퇴장 (22.0초)
    new ExperimentNoteSpec { Label = "보스1 등장", Uid = "050101", NoteType = 0, Pathway = 0, StartTick = 15.0, BossAction = "in" },
    new ExperimentNoteSpec { Label = "보스1 공격", Uid = "050107", NoteType = 0, Pathway = 0, StartTick = 17.5, BossAction = "boss_far_atk_1_start" },
    new ExperimentNoteSpec { Label = "보스1 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, StartTick = 22.0, BossAction = "out" },

    // [2] 24.0초에 보스2(0401_boss)로 교체 및 자동 등장
    new ExperimentNoteSpec { Label = "보스2 교체", Uid = "050101", NoteType = 0, Pathway = 0, StartTick = 24.0, BossAction = "swap:0401_boss:4" },

    // [3] 보스2 공격 후 퇴장 (31.0초)
    new ExperimentNoteSpec { Label = "보스2 공격", Uid = "050107", NoteType = 0, Pathway = 0, StartTick = 26.5, BossAction = "boss_far_atk_1_start" },
    new ExperimentNoteSpec { Label = "보스2 퇴장", Uid = "050108", NoteType = 0, Pathway = 0, StartTick = 31.0, BossAction = "boss_far_atk_1_end" },
};
```
