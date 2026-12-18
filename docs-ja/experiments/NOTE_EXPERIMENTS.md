[한국어](../../docs/experiments/NOTE_EXPERIMENTS.md) · [English](../../docs-en/experiments/NOTE_EXPERIMENTS.md) · [日本語](NOTE_EXPERIMENTS.md) · [简体中文](../../docs-zh-CN/experiments/NOTE_EXPERIMENTS.md)

> このドキュメントは韓国語版の翻訳です。

# ノーツ実験ガイド

ノーツ実験は `muse dash test/Patches/Chart/DBStageInfoPatch.cs` の `ExperimentNotes` 配列を修正するだけで行えます。現在の方式では、元譜面から最初のプレイノーツを複製し、希望の値へ書き換えて新しい譜面のように注入します。

> [!IMPORTANT]
> **`ExperimentNotes` はその曲に BMS 譜面が無い場合のみ使用されます。** 曲フォルダに BMS がありノーツへ変換されると、BMS が配列を置き換えます（`ApplyExperimentChart`）。逆に BMS が無い曲スロット（`hwa/` が空のときに作られるテストスロットを含む）にはこの配列がそのまま入るため、**リポジトリのデフォルト配列にあるボス登場（15ティック）・退場（22ティック）ノーツがその曲に出現します。** 実験を終えたら配列を元に戻しておいてください。
>
> ノーツのフィールドを直接書き換えるコードを書く際は、先に [CHECKLIST.md](../guides/CHECKLIST.md) の「IL2CPP 値型フィールドに `a.b.c = x` で直接書き込んでいないか？」を読んでください。`note.noteData.id = x` のように書くと一時ボックスにだけ書き込まれて静かに破棄されます（ローカル変数へ受けて変更した後、setter で書き戻す必要があります）。

実際のゲーム内では、一般ノーツ・空中ノーツ・ロングノーツ・サンドバッグ・ボストリガーがすべて同じ `MusicData` リストに入ります。

## `MusicData` 構造

ゲームの譜面1行はおおよそ次のような構造です。

```csharp
public struct MusicData
{
    public short objId;
    public decimal tick;
    public MusicConfigData configData;
    public NoteConfigData noteData;
    public bool isLongPressing;
    public bool isLongPressEnd;
    public decimal longPressPTick;
    public decimal dt;
    public decimal showTick;
}
```

実験時によく見るフィールドは以下のとおりです。

| フィールド | 意味 | 実験時の注意 |
| --- | --- | --- |
| `objId` | ノーツ識別子／連番 | 重複したり順序が狂ったりすると、ログには出ているのに画面に見えないことがあります。現在のコードは自動割り当てです。 |
| `tick` | 実際の判定／到達基準時間 | `StartTick`、`Interval`、`Count` で計算します。 |
| `showTick` | 画面に表示され始める時間 | 通常は `tick - dt` です。ボスアクションは基本 `showTick=tick` です。 |
| `dt` | **画面表示先行時間（Display Time）** | ノーツが画面右端からスポーンして判定線に到達するまでの**画面表示先行時間オフセット**です。**（⚠️ ノーツ持続時間／長さではありません！）** |
| `configData.length` | **ノーツの実際の持続時間／長さ（Length）** | サンドバッグ／連打／ロングノーツなど**持続時間を持つノーツの実際の長さ（Duration / Length）**が格納される中核フィールドです。 |
| `configData` | 譜面側の設定データ | `time`、`length`、`note_uid`、`id` などを同期します。 |
| `noteData` | ノーツ定義データ | `uid`、`type`、`pathway`、`prefab_name`、`key_audio`、`speed` などを変更します。 |
| `isLongPressing` | ロングノーツ中間パーツかどうか | `IsLong=true` のときコードが自動生成します。 |
| `isLongPressEnd` | ロングノーツ終端パーツかどうか | `IsLong=true` のときコードが自動生成します。 |
| `longPressPTick` | ロングノーツ開始 tick | ロング start/middle/end が同じ開始 tick を共有する必要があります。 |

> [!IMPORTANT]
> **ノーツ持続時間（Length） vs ディスプレイタイム（dt）の明確な区別**
> - **`dt`**：ノーツの画面スポーン先行時間オフセット（**Display Time**）。決してノーツの長さではありません（`showTick = tick - dt`）。
> - **`configData.length`**：サンドバッグ・ボス連打・ロングノーツの**本当のノーツ持続時間／長さ（Length）**。
> - **サンドバッグ／ボスマルチヒット（`type=8`）ノーツ構造**：ロングノーツのように開始／中間／終了の複数行に分かれるのではなく、**中間行（Middle）が存在しない「単一 `MusicData` スロット + `configData.length`」構造**で判定線にスポーンします。

重要な点として、`MusicData` は struct です。元データをそのまま触ると内部参照が壊れることがあるため、現在のコードはベースノーツをコピーし、`configData` と `noteData` も新しいインスタンスへ複製してから修正しています。

## ノーツ値の調べ方

`NoteType`、UID（`zzxxyy`）系統、`pathway`、プレハブ名は [NOTE_REFERENCE.md](../guides/NOTE_REFERENCE.md) の表で探してください。`Uid` だけ変えても意図したノーツにならないことがあります。ゲームは `noteData.type`・`pathway`・`prefab_name`・`key_audio` を合わせて参照します。

## 基本構造

編集箇所：

```csharp
private static readonly ExperimentNoteSpec[] ExperimentNotes =
{
    new ExperimentNoteSpec { Label = "지상 일반 노트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 5 },
};
```

複数を同時に実験するには、配列内に複数行を並べます。

```csharp
private static readonly ExperimentNoteSpec[] ExperimentNotes =
{
    new ExperimentNoteSpec { Label = "지상 일반", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0 },
    new ExperimentNoteSpec { Label = "공중 일반", Uid = "051004", NoteType = 1, Pathway = 1, StartTick = 16.0 },
};
```

## フィールド説明

| フィールド | 説明 |
| --- | --- |
| `Label` | ログに出力される名前です。実験識別用のためゲームリソースには影響しません。 |
| `Uid` | 作成したいノーツ UID です。プレハブ自動生成、`scene_XX`、`noteUid` の計算に使われます。 |
| `NoteType` | ノーツタイプです。`1` 一般、`2` 歯車、`3` ロング、`6` ハート、`7` 音符、`8` サンドバッグで実験しています。 |
| `Pathway` | `0` 地上、`1` 空中です。自動プレハブ名では `road` / `air` として反映されます。 |
| `PrefabName` | プレハブ名を直接指定するときに使います。空にすると自動生成されます。 |
| `KeyAudio` | ハート／音符のようにサウンドが重要なノーツに指定します。一部のタイプは自動補正されます。 |
| `BossAction` | ボスアクショントリガーまたはボス弾幕用です。`in`、`boss_far_atk_1_start`、`boss_far_atk_2_start`、`boss_far_atk_2`、`out` などを入れます。 |
| `Scene` | `noteData.scene` を直接設定します。空にすると UID 先頭2桁から `scene_XX` が自動設定されます。例：`Scene = "scene_00"` |
| `IbmsId` | `noteData.ibms_id` を直接設定します。シーン切り替えノーツでは `sceneInfo` 辞書のキーとして使われるため重要です。 |
| `StartTick` | 最初のノーツが配置される tick です。 |
| `Count` | 繰り返し回数です。デフォルトは `1` です。 |
| `Interval` | 繰り返し間隔です。`Count` が 2 以上のとき `StartTick + Interval * index` で配置されます。 |
| `Length` | ロングノーツ／サンドバッグの長さです。 |
| `IsLong` | `true` ならロングノーツチェーン（start/middle/end）を作ります。 |
| `IsMul` | `true` なら type 8 サンドバッグのように長さを持つ単一ノーツを作ります。 |
| `Speed` | ノーツ速度の直接指定です。`-1` なら元／既存の値を維持します。ゲームフィールドが整数のため四捨五入されます。 |
| `Dt` | `showTick = tick - Dt` に使う dt の直接指定です。`-1` なら既存の自動ロジックを使います。 |

## 一般ノーツ

地上一般ノーツ 1個：

```csharp
new ExperimentNoteSpec { Label = "지상 일반 1개", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0 },
```

空中一般ノーツ 1個：

```csharp
new ExperimentNoteSpec { Label = "공중 일반 1개", Uid = "051004", NoteType = 1, Pathway = 1, StartTick = 15.0 },
```

空中一般ノーツ 8個：

```csharp
new ExperimentNoteSpec { Label = "공중 연타", Uid = "051004", NoteType = 1, Pathway = 1, StartTick = 20.0, Count = 8, Interval = 0.5 },
```

## 速度と dt

速度のみ指定：

```csharp
new ExperimentNoteSpec { Label = "속도 테스트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 5 },
```

dt のみ指定：

```csharp
new ExperimentNoteSpec { Label = "dt 테스트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Dt = 0.75 },
```

速度と dt を同時指定：

```csharp
new ExperimentNoteSpec { Label = "속도/dt 테스트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 12.0, Dt = 0.75 },
```

`Speed=-1` の場合は元の最初のプレイノーツからコピーされた速度を維持します。`Dt=-1` なら既存の自動ロジックを使用します。`NoteType=0` ボスアクショントリガーは `Dt` を省略すると `dt=0` になります。ボス弾幕（`xx=06/07/08`、`yy=01/04`）は `BossAction` があっても視認できる一般ノーツなのでデフォルト `dt=0.7` を使用します。`Dt` を直接指定した場合は直接指定値が常に優先されます。

ログで確認する値：

```text
실험 노트 추가: ..., tick=15, dt=0.75, showTick=14.25, speed=12, uid=051001, ...
```

## ロングノーツ

ロングノーツは `IsLong=true` を使います。

```csharp
new ExperimentNoteSpec { Label = "롱 테스트", Uid = "050201", NoteType = 3, Pathway = 0, IsLong = true, StartTick = 25.0, Length = 2.0 },
```

複数作るには `Count` と `Interval` を併用します。

```csharp
new ExperimentNoteSpec { Label = "롱 2개", Uid = "050201", NoteType = 3, Pathway = 0, IsLong = true, StartTick = 25.0, Count = 2, Interval = 4.0, Length = 2.0 },
```

ロングノーツは内部的に start、middle、end ノーツを生成します。`LongMiddleStep = 0.1` 基準で中間ノーツが生成されます。

### ロングノーツ内部構造

ロングノーツは1行だけのノーツではなく、複数の `MusicData` 行に分かれます。

| 区分 | 条件/状態 | `tick` | `length` | `longPressPTick` | フラグ |
| --- | --- | --- | --- | --- | --- |
| ロング start | `type=3`、`length>0` | 開始 tick | 全長 | 開始 tick | `isLongPressing=false`、`isLongPressEnd=false` |
| ロング middle | 中間パーツ | 開始 tick + 0.1 * n | 0 | 開始 tick | `isLongPressing=true` |
| ロング end | 終端パーツ | 開始 tick + length | 0 | 開始 tick | `isLongPressEnd=true` |

たとえば `StartTick=25.0`、`Length=2.0` なら start は 25.0 に、middle は 25.1、25.2、25.3 のように生成され、end は 27.0 に生成されます。

ロングノーツを修正するときは start だけ変えてはいけません。middle と end の `tick`、`showTick`、`longPressPTick`、`objId` が一緒に揃って初めて正常に表示されます。現在の実験コードは `IsLong=true` のときこのチェーンを自動生成します。

## サンドバッグ/type 8

サンドバッグのように長さを持つ単一ノーツは `IsMul=true` を使います。

```csharp
new ExperimentNoteSpec { Label = "샌드백 테스트", Uid = "020401", NoteType = 8, Pathway = 0, IsMul = true, StartTick = 32.0, Length = 1.2 },
```

### type 3 ロングノーツと type 8 サンドバッグの違い

どちらも `Length` を使いますが構造が異なります。

| 区分 | type 3 ロングノーツ | type 8 サンドバッグ |
| --- | --- | --- |
| 行数 | start + middle 複数個 + end | 通常単一の `MusicData` 行 |
| 中間パーツ | `isLongPressing=true` 行が複数ある | 中間行なし |
| 長さの表現 | start の `length` と middle/end 配置の両方が必要 | 1スロットの `length` でマルチヒット区間を表現 |
| 実験フラグ | `IsLong=true` | `IsMul=true` |
| 代表 UID | `050201` 系統 | `020401` 系統 |

サンドバッグをロングノーツのように middle/end チェーンで作るとゲームが期待する構造と食い違うことがあります。逆にロングノーツを type 8 のように1行だけにするとロングの終端や判定がズレることがあります。

## ハートと音符

ハート：

```csharp
new ExperimentNoteSpec { Label = "하트", Uid = "000201", NoteType = 6, Pathway = 0, KeyAudio = "sfx_hp", StartTick = 35.0 },
```

音符：

```csharp
new ExperimentNoteSpec { Label = "음표", Uid = "000301", NoteType = 7, Pathway = 0, KeyAudio = "sfx_score", StartTick = 36.0 },
```

`NoteType=6` または `Uid=0002xx` は `sfx_hp` を自動適用します。`NoteType=7` または `Uid=0003xx` は `sfx_score` を自動適用します。

## プレハブ名の直接指定

プレハブ名の自動生成が合わないときは `PrefabName` を直接指定します。

```csharp
new ExperimentNoteSpec { Label = "직접 프리팹", Uid = "051001", NoteType = 1, Pathway = 0, PrefabName = "051001_road_nor_1", StartTick = 15.0 },
```

`PrefabName` を空にすると概ね以下の形式で自動生成されます。

```text
{uid}_{road/air}_{nor/up/down}_1
```

例：

```text
051001_road_nor_1
051004_air_nor_1
```

## ボスアクションノーツ

ボスアクショントリガーも `ExperimentNotes` で作成できます。

```csharp
new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 시작", Uid = "050107", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_start", StartTick = 16.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 후속", Uid = "050108", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_end", StartTick = 17.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 시작", Uid = "050109", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_start", StartTick = 18.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 후속", Uid = "050110", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_end", StartTick = 19.0 },
new ExperimentNoteSpec { Label = "보스 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, BossAction = "out", StartTick = 22.0 },
```

`NoteType=0` ボスアクションは見えるノーツではなく空のトリガーです。この場合 `BossAction` があれば `PrefabName` を空にしても `empty_000` が自動適用されます。

ボス弾幕ノーツは異なります。`xx=06/07/08`、`yy=01/04` 系統は `NoteType=1` であり、`empty_000` ではなく一般ノーツのように `{uid}_road_nor_1` または `{uid}_air_nor_1` プレハブを使います。`Dt` は 0.7 程度が適切です。ボスアクションなしで弾幕ノーツだけを作るときは `BossAction` を空にするか省略すればよいです。

```csharp
new ExperimentNoteSpec { Label = "보스 발사체만 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "" },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, PrefabName = "070601_road_nor_1", BossAction = "boss_far_atk_1_R", Dt = 0.7 },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070604", NoteType = 1, Pathway = 1, StartTick = 20.0, PrefabName = "070604_air_nor_1", BossAction = "boss_far_atk_1_L", Dt = 0.7 },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070701", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "boss_far_atk_2", Dt = 0.7 },
```

確認されたボス弾幕アクション：

| UID パターン | プレハブ例 | `BossAction` |
| --- | --- | --- |
| `**0601` | `070601_road_nor_1` | `boss_far_atk_1_R` |
| `**0604` | `070604_air_nor_1` | `boss_far_atk_1_L` |
| `**0701` | `070701_road_nor_1` | `boss_far_atk_2` |

## シーン切り替えノーツ

`0004yy` シーン切り替えノーツ（`NoteType=9`）の書き方と `ibms_id` マッピング表は [SCENE_CHANGE_NOTES.md](../guides/SCENE_CHANGE_NOTES.md) へ移しました。

## ログ確認

代表ログ：

```text
실험 노트 추가: 지상 일반 노트 #1/1, objId=1, tick=15, dt=1.47, showTick=13.53, speed=5, uid=051001, type=1, pathway=0, scene=scene_05, prefab=051001_road_nor_1
실험 차트 적용 완료: 2개 노트 ([0] 원본 유지, 원본 index 1 복사 후 지정 노트로 변형)
```

ログは出ているのに画面に見えない場合は以下を確認します。

- UID に該当するリソースが実際にあるか
- `PrefabName` が実際のプレハブ名と合っているか
- `Pathway` がプレハブ名と合っているか
- `Scene` を直接指定した場合、`scene=scene_00` のようにログに出ているか
- シーン切り替えノーツなら `IbmsId` が元のマッピングと合っているか
- `showTick` が過去や未来へズレすぎていないか
- `Speed` が小さすぎる値や大きすぎる値になっていないか

## 注意

- `[0]` スロットは安定性のためそのまま残します。
- 実際のコピー元ベースは `SourceNoteIndex = 1` です。
- `SourceNoteIndex` を `0` に変えると元の最初のノーツにより近づきますが、表示が不安定になることがあります。
- `Speed` はゲームフィールドが整数のため `12.7` を入れると `13` のように四捨五入されます。
- `Dt` を大きく取りすぎると `showTick` が前倒しになりすぎることがあります。
- UID とプレハブの組み合わせがゲームリソースに無ければ、ログ上では生成されても画面に見えないことがあります。
- `Uid` だけ変えても足りない場合があります。最低限 `NoteType`、`Pathway`、必要なら `PrefabName`、`KeyAudio` まで合わせておくと安全です。

## ギミックノーツ

画面演出・非表示・停止・自動打撃・クイズノーツ 45種（`000501`〜`001102`）の番号別演出は [GIMMICK_NOTES.md](../guides/GIMMICK_NOTES.md) にあります。
