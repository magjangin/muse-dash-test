[한국어](../../docs/experiments/NOTE_EXPERIMENTS.md) · [English](../../docs-en/experiments/NOTE_EXPERIMENTS.md) · [日本語](../../docs-ja/experiments/NOTE_EXPERIMENTS.md) · [简体中文](NOTE_EXPERIMENTS.md)

> 本文档为韩语原版的翻译。

# 音符实验指南

音符实验只需修改 `muse dash test/Patches/Chart/DBStageInfoPatch.cs` 中的 `ExperimentNotes` 数组即可。当前方式是从原谱面复制第一个可游玩音符，改写为想要的值后当作新谱面注入。

> [!IMPORTANT]
> **`ExperimentNotes` 仅在该曲目没有 BMS 谱面时使用。** 若曲目文件夹中有 BMS 且成功转换为音符，BMS 会替换该数组（`ApplyExperimentChart`）。相反，在没有 BMS 的曲目槽位（包括 `hwa/` 为空时创建的测试槽位）中会原样填入该数组，因此**仓库默认数组中的 Boss 登场（15 tick）与退场（22 tick）音符会出现在该曲目中。** 实验结束后请将数组恢复原状。
>
> 编写直接修改音符字段的代码时，请先阅读 [CHECKLIST.md](../guides/CHECKLIST.md) 中的“是否避免了直接对 IL2CPP 值类型字段执行 `a.b.c = x`？”。如果写成 `note.noteData.id = x`，只会写入临时装箱副本并静默丢弃（必须先接到局部变量修改后再通过 setter 写回）。

在实际游戏内部，普通音符、空中音符、长按音符、沙袋以及 Boss 触发器全部都在同一个 `MusicData` 列表中。

## `MusicData` 结构

游戏中的一行谱面大致为如下结构：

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

实验时最常查看的字段如下：

| 字段 | 含义 | 实验注意事项 |
| --- | --- | --- |
| `objId` | 音符标识符 / 序号 | 若重复或顺序错乱，可能会出现日志里有但屏幕上看不见的情况。当前代码会自动分配。 |
| `tick` | 实际判定 / 出现基准时间 | 根据 `StartTick`、`Interval`、`Count` 计算。 |
| `showTick` | 开始在屏幕上显示的时间 | 通常为 `tick - dt`。Boss 动作默认为 `showTick=tick`。 |
| `dt` | **屏幕显示提前时间（Display Time）** | 音符从屏幕右侧生成并移动到判定线所需的**屏幕显示提前时间偏移量**。**（⚠️ 并非音符持续时间 / 长度！）** |
| `configData.length` | **音符的实际持续时间 / 长度（Length）** | 保存沙袋/连打/长按音符等**具有持续时间的音符实际长度（Duration / Length）**的核心字段。 |
| `configData` | 谱面侧配置数据 | 同步 `time`、`length`、`note_uid`、`id` 等。 |
| `noteData` | 音符定义数据 | 修改 `uid`、`type`、`pathway`、`prefab_name`、`key_audio`、`speed` 等。 |
| `isLongPressing` | 是否为长按中间段 | 当 `IsLong=true` 时由代码自动生成。 |
| `isLongPressEnd` | 是否为长按尾段 | 当 `IsLong=true` 时由代码自动生成。 |
| `longPressPTick` | 长按起始 tick | 长按 start/middle/end 必须共享同一个起始 tick。 |

> [!IMPORTANT]
> **明确区分音符持续时间（Length）与显示时间（dt）**
> - **`dt`**：音符屏幕生成的提前时间偏移（**Display Time**），绝非音符长度（`showTick = tick - dt`）。
> - **`configData.length`**：沙袋、Boss 连打、长按音符的**真正音符持续时间 / 长度（Length）**。
> - **沙袋 / Boss 连打（`type=8`）音符结构**：不像长按那样拆成起始/中间/结束多行，而是以**不存在中间行（Middle）的“单个 `MusicData` 槽位 + `configData.length`”结构**生成在判定线上。

重点在于 `MusicData` 是 struct。直接修改原对象可能导致内部引用错乱，因此当前代码会先复制基础音符，并将 `configData` 和 `noteData` 也克隆为新实例后再修改。

## 查找音符数值

`NoteType`、UID（`zzxxyy`）系列、`pathway` 和预制体名称请在 [NOTE_REFERENCE.md](../guides/NOTE_REFERENCE.md) 的表格中查找。只改 `Uid` 可能无法变成想要的音符；游戏会同时看 `noteData.type`、`pathway`、`prefab_name` 和 `key_audio`。

## 基本结构

修改位置：

```csharp
private static readonly ExperimentNoteSpec[] ExperimentNotes =
{
    new ExperimentNoteSpec { Label = "지상 일반 노트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 5 },
};
```

要同时实验多个音符，在数组中填入多行即可：

```csharp
private static readonly ExperimentNoteSpec[] ExperimentNotes =
{
    new ExperimentNoteSpec { Label = "지상 일반", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0 },
    new ExperimentNoteSpec { Label = "공중 일반", Uid = "051004", NoteType = 1, Pathway = 1, StartTick = 16.0 },
};
```

## 字段说明

| 字段 | 说明 |
| --- | --- |
| `Label` | 打印到日志中的名称。仅用于区分实验，不影响游戏资源。 |
| `Uid` | 想要创建的音符 UID。用于自动生成预制体、`scene_XX` 与 `noteUid` 计算。 |
| `NoteType` | 音符类型。已实验 `1` 普通、`2` 齿轮、`3` 长按、`6` 红心、`7` 音符、`8` 沙袋。 |
| `Pathway` | `0` 地面、`1` 空中。在自动预制体名中体现为 `road` / `air`。 |
| `PrefabName` | 手动指定预制体名时使用。留空则自动生成。 |
| `KeyAudio` | 用于红心/音符等音效重要的音符。部分类型会自动修正。 |
| `BossAction` | 用于 Boss 动作触发器或 Boss 投射物。填入 `in`、`boss_far_atk_1_start`、`boss_far_atk_2_start`、`boss_far_atk_2`、`out` 等。 |
| `Scene` | 直接设置 `noteData.scene`。留空则会根据 UID 前两位自动设为 `scene_XX`。例如：`Scene = "scene_00"` |
| `IbmsId` | 直接设置 `noteData.ibms_id`。在场景切换音符中作为 `sceneInfo` 字典的键，十分重要。 |
| `StartTick` | 首个音符放置的 tick。 |
| `Count` | 重复数量。默认值为 `1`。 |
| `Interval` | 重复间隔。当 `Count` 大于等于 2 时按 `StartTick + Interval * index` 放置。 |
| `Length` | 长按 / 沙袋长度。 |
| `IsLong` | 为 `true` 时生成长按链（start/middle/end）。 |
| `IsMul` | 为 `true` 时生成像 type 8 沙袋一样带长度的单个音符。 |
| `Speed` | 直接指定音符速度。为 `-1` 时保持原/既有值。由于游戏字段为整数，会四舍五入。 |
| `Dt` | 直接指定用于 `showTick = tick - Dt` 的 `dt`。为 `-1` 时沿用自动逻辑。 |

## 普通音符

1 个地面普通音符：

```csharp
new ExperimentNoteSpec { Label = "지상 일반 1개", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0 },
```

1 个空中普通音符：

```csharp
new ExperimentNoteSpec { Label = "공중 일반 1개", Uid = "051004", NoteType = 1, Pathway = 1, StartTick = 15.0 },
```

8 个空中普通音符：

```csharp
new ExperimentNoteSpec { Label = "공중 연타", Uid = "051004", NoteType = 1, Pathway = 1, StartTick = 20.0, Count = 8, Interval = 0.5 },
```

## 速度与 dt

仅指定速度：

```csharp
new ExperimentNoteSpec { Label = "속도 테스트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 5 },
```

仅指定 dt：

```csharp
new ExperimentNoteSpec { Label = "dt 테스트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Dt = 0.75 },
```

同时指定速度与 dt：

```csharp
new ExperimentNoteSpec { Label = "속도/dt 테스트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 12.0, Dt = 0.75 },
```

当 `Speed=-1` 时，保留从原谱第一个可游玩音符复制来的速度。当 `Dt=-1` 时沿用既有的自动逻辑。`NoteType=0` Boss 动作触发器在省略 `Dt` 时为 `dt=0`。Boss 投射物（`xx=06/07/08`、`yy=01/04`）即使带有 `BossAction` 也属于可见普通音符，因此默认使用 `dt=0.7`。只要直接指定了 `Dt`，直接指定值始终优先。

可在日志中确认的值：

```text
실험 노트 추가: ..., tick=15, dt=0.75, showTick=14.25, speed=12, uid=051001, ...
```

## 长按音符

长按音符使用 `IsLong=true`。

```csharp
new ExperimentNoteSpec { Label = "롱 테스트", Uid = "050201", NoteType = 3, Pathway = 0, IsLong = true, StartTick = 25.0, Length = 2.0 },
```

若要生成多个，可同时使用 `Count` 与 `Interval`。

```csharp
new ExperimentNoteSpec { Label = "롱 2개", Uid = "050201", NoteType = 3, Pathway = 0, IsLong = true, StartTick = 25.0, Count = 2, Interval = 4.0, Length = 2.0 },
```

长按音符在内部会生成 start、middle、end 音符。以 `LongMiddleStep = 0.1` 为步长生成中间音符。

### 长按音符内部结构

长按音符不是单行音符，而是拆分成多行 `MusicData`。

| 区分 | 条件/状态 | `tick` | `length` | `longPressPTick` | 标志 |
| --- | --- | --- | --- | --- | --- |
| 长按 start | `type=3`、`length>0` | 起始 tick | 总长度 | 起始 tick | `isLongPressing=false`、`isLongPressEnd=false` |
| 长按 middle | 中间段 | `起始 tick + 0.1 * n` | 0 | 起始 tick | `isLongPressing=true` |
| 长按 end | 尾段 | `起始 tick + length` | 0 | 起始 tick | `isLongPressEnd=true` |

例如 `StartTick=25.0`、`Length=2.0` 时，start 生成在 25.0，middle 生成在 25.1、25.2、25.3 等处，end 生成在 27.0。

修改长按音符时不能只改 start。middle 与 end 的 `tick`、`showTick`、`longPressPTick`、`objId` 必须一并对齐才能正常显示。当前实验代码在 `IsLong=true` 时会自动构建该链条。

## 沙袋 / type 8

像沙袋一样带有长度的单个音符使用 `IsMul=true`。

```csharp
new ExperimentNoteSpec { Label = "샌드백 테스트", Uid = "020401", NoteType = 8, Pathway = 0, IsMul = true, StartTick = 32.0, Length = 1.2 },
```

### type 3 长按音符与 type 8 沙袋的区别

两者都使用 `Length`，但结构不同。

| 区分 | type 3 长按音符 | type 8 沙袋 |
| --- | --- | --- |
| 行数 | start + 多个 middle + end | 通常为单行 `MusicData` |
| 中间段 | 存在多个 `isLongPressing=true` 行 | 无中间行 |
| 长度表达 | 需要同时设置 start 的 `length` 与 middle/end 排布 | 用单个槽位的 `length` 表示连打区间 |
| 实验标志 | `IsLong=true` | `IsMul=true` |
| 代表 UID | `050201` 系列 | `020401` 系列 |

若把沙袋像长按一样做成 middle/end 链，会与游戏期待的结构不一致；反之把长按做成 type 8 那样的单行，则会让长按尾部或判定错位。

## 红心与音符

红心：

```csharp
new ExperimentNoteSpec { Label = "하트", Uid = "000201", NoteType = 6, Pathway = 0, KeyAudio = "sfx_hp", StartTick = 35.0 },
```

音符：

```csharp
new ExperimentNoteSpec { Label = "음표", Uid = "000301", NoteType = 7, Pathway = 0, KeyAudio = "sfx_score", StartTick = 36.0 },
```

`NoteType=6` 或 `Uid=0002xx` 会自动应用 `sfx_hp`；`NoteType=7` 或 `Uid=0003xx` 会自动应用 `sfx_score`。

## 直接指定预制体名

当自动预制体命名不匹配时，直接指定 `PrefabName`：

```csharp
new ExperimentNoteSpec { Label = "직접 프리팹", Uid = "051001", NoteType = 1, Pathway = 0, PrefabName = "051001_road_nor_1", StartTick = 15.0 },
```

留空 `PrefabName` 时，大致按如下格式自动生成：

```text
{uid}_{road/air}_{nor/up/down}_1
```

示例：

```text
051001_road_nor_1
051004_air_nor_1
```

## Boss 动作音符

也可以在 `ExperimentNotes` 中创建 Boss 动作触发器：

```csharp
new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 시작", Uid = "050107", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_start", StartTick = 16.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 후속", Uid = "050108", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_end", StartTick = 17.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 시작", Uid = "050109", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_start", StartTick = 18.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 후속", Uid = "050110", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_end", StartTick = 19.0 },
new ExperimentNoteSpec { Label = "보스 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, BossAction = "out", StartTick = 22.0 },
```

`NoteType=0` 的 Boss 动作不是可见音符，而是空触发器。此时只要存在 `BossAction`，即便留空 `PrefabName` 也会自动应用 `empty_000`。

Boss 投射物音符则不同。`xx=06/07/08`、`yy=01/04` 系列属于 `NoteType=1`，不使用 `empty_000`，而是像普通音符一样使用 `{uid}_road_nor_1` 或 `{uid}_air_nor_1` 预制体。`Dt` 设为 `0.7` 左右较合适。若只创建投射物音符而不带 Boss 动作，将 `BossAction` 留空或省略即可。

```csharp
new ExperimentNoteSpec { Label = "보스 발사체만 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "" },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, PrefabName = "070601_road_nor_1", BossAction = "boss_far_atk_1_R", Dt = 0.7 },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070604", NoteType = 1, Pathway = 1, StartTick = 20.0, PrefabName = "070604_air_nor_1", BossAction = "boss_far_atk_1_L", Dt = 0.7 },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070701", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "boss_far_atk_2", Dt = 0.7 },
```

已确认的 Boss 投射物动作：

| UID 模式 | 预制体示例 | `BossAction` |
| --- | --- | --- |
| `**0601` | `070601_road_nor_1` | `boss_far_atk_1_R` |
| `**0604` | `070604_air_nor_1` | `boss_far_atk_1_L` |
| `**0701` | `070701_road_nor_1` | `boss_far_atk_2` |

## 场景切换音符

`0004yy` 场景切换音符（`NoteType=9`）的写法与 `ibms_id` 映射表已迁至 [SCENE_CHANGE_NOTES.md](../guides/SCENE_CHANGE_NOTES.md)。

## 日志确认

代表日志：

```text
실험 노트 추가: 지상 일반 노트 #1/1, objId=1, tick=15, dt=1.47, showTick=13.53, speed=5, uid=051001, type=1, pathway=0, scene=scene_05, prefab=051001_road_nor_1
실험 차트 적용 완료: 2개 노트 ([0] 원본 유지, 원본 index 1 복사 후 지정 노트로 변형)
```

若日志已打印但屏幕上不可见，请检查以下各项：

- UID 对应的资源是否真实存在
- `PrefabName` 是否与实际预制体名称一致
- `Pathway` 是否与预制体名称匹配
- 若直接指定了 `Scene`，日志是否打印了如 `scene=scene_00`
- 若为场景切换音符，`IbmsId` 是否与原版映射一致
- `showTick` 是否偏移到过于靠前（过去）或靠后（未来）
- `Speed` 是否传入了过小或过大的值

## 注意事项

- `[0]` 号槽位为保证稳定性保持不动。
- 实际复制基础为 `SourceNoteIndex = 1`。
- 将 `SourceNoteIndex` 改为 `0` 虽然更接近原版第一个音符，但可能导致显示不稳定。
- 由于 `Speed` 在游戏中是整型字段，填入 `12.7` 会四舍五入为 `13`。
- 若 `Dt` 设置过大，会导致 `showTick` 过于提前。
- 若游戏资源中不存在该 UID 与预制体组合，日志虽显示已生成，画面上仍可能看不见。
- 仅修改 `Uid` 可能不够，至少应同步对齐 `NoteType`、`Pathway`，必要时连同 `PrefabName`、`KeyAudio` 一起匹配。

## 机关音符

45 种画面演出·隐藏·暂停·自动打击·问答机关音符（`000501`~`001102`）的按编号演出说明见 [GIMMICK_NOTES.md](../guides/GIMMICK_NOTES.md)。
