[한국어](../../docs/experiments/BOSS_EXPERIMENTS.md) · [English](../../docs-en/experiments/BOSS_EXPERIMENTS.md) · [日本語](../../docs-ja/experiments/BOSS_EXPERIMENTS.md) · [简体中文](BOSS_EXPERIMENTS.md)

> 本文档为韩语原版的翻译。

# Boss 实验指南

进行 Boss 实验时，必须将“Boss 动作触发器”和“实际 Boss 预制体”区分开来看待。两者看似相同，但职责不同。

> [!NOTE]
> 下方的 `ExperimentNotes` 示例仅用于**没有 BMS 的曲目**。以 BMS 谱面制作时，通过 WAV 文件名开头的 6 位 UID（后 4 位 `0101`=登场、`0102`=退场 等，例如 `010101_보스 등장_dt0.wav`）即可表达相同的触发器（[BMS_PARSING.md](../guides/BMS_PARSING.md)）。

| 区分 | 修改位置 | 含义 |
| --- | --- | --- |
| Boss 动作触发器 | `DBStageInfoPatch.cs`（`Patches/Chart/`）中的 `ExperimentNotes` | 执行 `in`、`boss_far_atk_1_start`、`boss_far_atk_2_start`、`out` 等 Boss 动作 |
| 实际 Boss 预制体 | BMS 谱面的首个 `in` 音符（`BossPatch.cs` `TryGetFirstBmsBoss`，动态切换位于 `BossPatch.DynamicSwap.cs`） | 决定屏幕上显示的 Boss 对象 |

## 核心概念

Boss 动作触发器音符并不是屏幕上可见的音符，而是在谱面中放入 `prefab_name=empty_000` 的空触发器，由该触发器向 Boss 发送 `in`、`boss_far_atk_1_start`、`boss_far_atk_2_start`、`out` 等指令的结构。

实际的 Boss 模型/对象并非来自 `empty_000`，而是在游戏调用 `Boss.InitBossObject(name, scene, isLast)` 时生成的。因此如果想调出其他场景的 Boss，必须在 `BossPatch.cs` 中修改 `name` 和 `scene`。

## 创建 Boss 动作触发器

修改位置：

```text
muse dash test/Patches/Chart/DBStageInfoPatch.cs
```

示例：

```csharp
new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 시작", Uid = "050107", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_start", StartTick = 16.0 },
new ExperimentNoteSpec { Label = "보스 원거리1 후속(종료)", Uid = "050108", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_end", StartTick = 17.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 시작", Uid = "050109", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_start", StartTick = 18.0 },
new ExperimentNoteSpec { Label = "보스 원거리2 후속(종료)", Uid = "050110", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_end", StartTick = 19.0 },
new ExperimentNoteSpec { Label = "보스 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, BossAction = "out", StartTick = 22.0 },
```

在 `NoteType=0` 的 Boss 动作触发器中填入 `BossAction` 后，会自动应用以下值：

- `prefab_name=empty_000`
- `key_audio=""`
- `boss_action` 为指定的值
- 若省略 `Dt` 则 `dt=0`
- `showTick=tick`

Boss 投射物与上述规则不同。`xx=06/07/08`、`yy=01/04` 系列属于 `NoteType=1` 的可见普通音符。虽然可以填入 `BossAction`，但预制体不是 `empty_000`，而是像普通音符一样使用 `{uid}_road_nor_1` 或 `{uid}_air_nor_1`。`Dt` 设为 `0.7` 左右较合适。若只创建投射物而不触发 Boss 动作，将 `BossAction` 留空或省略即可。

```csharp
new ExperimentNoteSpec { Label = "보스 발사체만 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "" },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070601", NoteType = 1, Pathway = 0, StartTick = 20.0, PrefabName = "070601_road_nor_1", BossAction = "boss_far_atk_1_R", Dt = 0.7 },
new ExperimentNoteSpec { Label = "보스 단타 노트 1개", Uid = "070701", NoteType = 1, Pathway = 0, StartTick = 20.0, BossAction = "boss_far_atk_2", Dt = 0.7 },
```

已确认的投射物动作：

| UID 模式 | Pathway | 预制体示例 | `BossAction` |
| --- | --- | --- | --- |
| `**0601` | `0` | `070601_road_nor_1` | `boss_far_atk_1_R` |
| `**0604` | `1` | `070604_air_nor_1` | `boss_far_atk_1_L` |
| `**0701` | `0` | `070701_road_nor_1` | `boss_far_atk_2` |

如果想直接指定音符的 `scene`，可以传入 `Scene`。该值独立于 `BossAction`，仅覆写 `noteData.scene`。

```csharp
new ExperimentNoteSpec { Label = "보스 등장 씬 테스트", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", Scene = "scene_00", StartTick = 15.0 },
```

如果直接指定 `Dt`，则直接指定值优先。

```csharp
new ExperimentNoteSpec { Label = "보스 등장 dt 테스트", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0, Dt = 0.25 },
```

场景切换音符属于 `0004xx` 系列。该音符只有 `ibms_id` 与 `sceneInfo` 字典的键匹配时才会真正发生切换。

```csharp
new ExperimentNoteSpec { Label = "씬 변환 노트", Uid = "000401", NoteType = 9, Pathway = 0, StartTick = 20.0, PrefabName = "000401", KeyAudio = "0", IbmsId = "1O" },
```

> [!WARNING]
> 以前曾同时示例过 `BossAction = "0", Scene = "0"`，但**将 `Scene` 直接设为 `"0"` 会注册不存在的 `scene_00`，从而出现紫色（品红）画面。** 只要留空 `Scene`，就会继承克隆源音符的实际场景（参见 [NOTE_EXPERIMENTS.md 的场景切换音符一节](NOTE_EXPERIMENTS.md#场景切换音符)）。

`000401` 的 `IbmsId = "1O"` 在日志中映射为 `sceneInfo[1O]=1`。场景切换时也会调用 `Boss.SceneBossChange`，但目前的 `Boss_SceneBossChange_Patch` **仅作为将调用写入 Verbose 日志的观察用途**，不会修改索引，因此 Boss 会继续保留。

观察到的 `IbmsId` 映射：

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

## UID 笔记

UID 的前两位 `zz` 是场景系列。Boss 标记按后 4 位（`xxyy`）观察如下：

| 后 4 位 | 观察到的动作 |
| --- | --- |
| `0101` | `in` |
| `0107` | `boss_far_atk_1_start` |
| `0108` | `boss_far_atk_1_end` |
| `0109` | `boss_far_atk_2_start` |
| `0110` | `boss_far_atk_2_end` |
| `0102` | `out` |

测试时通常按 `in -> action -> out` 顺序放置更安全。间隔过多 tick 放置会让人难以确认动作，因此初期建议集中在相近的时间段内测试。

### Boss UID 的解读方式

Boss 动作 UID 的完整形态也按 `zzxxyy` 看待：

```text
050101
││└─ 01 = 具体动作值
│└── 01 = Boss 动作系列
└─── 05 = 场景系列
```

也就是说，`050101`、`040101`、`070101` 只要看后 4 位，就全都是 `0101`，即 Boss 登场动作。不过前两位 `zz` 是场景系列，如果填入与当前谱面/场景相差过大的值，可能会与加载流程不匹配。

> [!WARNING]
> 在游戏官方数据中，**场景 `07`、`08` 的 Boss 动作编号不同**（`070107` 是远程 **2** 开始）。下表为 Mod 在 BMS 中使用的编号，同时也是 `05` 场景的官方编号。各场景对比请见 [NOTE_REFERENCE.md 第 6 节](../guides/NOTE_REFERENCE.md#6-boss-动作xx01)。

当前实验中重点关注的数值如下：

| 示例 UID | 后 4 位 | `BossAction` | `prefab_name` | `dt/showTick` 默认值 | 备注 |
| --- | --- | --- | --- | --- | --- |
| `050101` | `0101` | `in` | `empty_000` | `dt=0`、`showTick=tick` | Boss 登场 |
| `050107` | `0107` | `boss_far_atk_1_start` | `empty_000` | `dt=0`、`showTick=tick` | Boss 远程 1 攻击开始 |
| `050108` | `0108` | `boss_far_atk_1_end` | `empty_000` | `dt=0`、`showTick=tick` | Boss 远程 1 攻击结束 |
| `050109` | `0109` | `boss_far_atk_2_start` | `empty_000` | `dt=0`、`showTick=tick` | Boss 远程 2 攻击开始 |
| `050110` | `0110` | `boss_far_atk_2_end` | `empty_000` | `dt=0`、`showTick=tick` | Boss 远程 2 攻击结束 |
| **`020113`** | **`0113`** | **`multi_atk_48`** | `boss_multihit_160` | `type=8`、`configLength > 0` | **Boss 沙袋/连打开始** |
| **`020114`** | **`0114`** | **`multi_atk_48_end`** | `boss_multihit_160` | `type=8`、`configLength > 0` | **Boss 沙袋/连打结束** |
| `050102` | `0102` | `out` | `empty_000` | `dt=0`、`showTick=tick` | Boss 退场 |

> [!IMPORTANT]
> **Boss 沙袋/连打（Boss Multi-hit）实测数据规格确定（`zz0113` & `zz0114`）**
> - **Boss 沙袋开始（`zz0113`）**：`type=8`（Sandbag）、`boss_action="multi_atk_48"`、`prefab_name="boss_multihit_160"`、`configData.length > 0`
> - **Boss 沙袋结束（`zz0114`）**：`type=8`（Sandbag）、`boss_action="multi_atk_48_end"`、`prefab_name="boss_multihit_160"`、`configData.length > 0`
> - 沙袋音符采用无中间行的**单 `MusicData` 槽位 + `configData.length`** 结构生成。
> - **⚠️ 普通沙袋参考**：与 Boss 沙袋不同，**普通沙袋（怪物形态连打）**因按场景/关卡/设计划分的怪物预制体及 UID 候选（`010401`、`020401`、`030401` 等）过多，难以收敛为单一规格。

`empty_000` 是 Boss 动作音符的预制体名。名字容易让人误以为是 Boss 预制体，但实际职责是“看不见的动作触发器”。

### Boss 音符与 Boss 动作的区别

查看文档或日志时，必须将以下系列分开看待：

| 系列 | UID 模式 | 常见 `type` | 含义 |
| --- | --- | --- | --- |
| Boss 动作触发器 | `**0101`, `**0107`, `**0108`, `**0109`, `**0110`, `**0102` | `0` | Boss 登场/远程攻击/退场指令 |
| Boss 投射物 | `**0601`, `**0604`, `**0701`, `**0704`, `**0801`, `**0804` | `1` | Boss 发射的普通型音符；不用 `empty_000`，而是普通音符预制体 |
| Boss 齿轮 | `**09yy` | `2` | 带有 Boss 演出的齿轮系列 |
| Boss 单下打击 | 原版 Boss 打击系列 | `5` | 独立于投射物的 Boss 打击音符 |
| 沙袋/连打 | `**04yy` | `8` | 带长度的单槽位连打 |

因此“Boss 不出来”的问题通常分为以下几类：

- 未加入 Boss 动作触发器：查看 `DBStageInfoPatch.cs`（`Patches/Chart/`）的 `ExperimentNotes` 与 `empty_000` 日志。
- 实际 Boss 模型未替换成目标：查看 BMS 的首个 `in` 音符（`BmsBossSwapPlanner`）与 `Boss.InitBossObject` 日志。（旧代码中的静态 `BossRewriteRules` 回退数组已被移除，因此没有 `in` 音符的谱面会保留宿主原版 Boss 名称。）
- 怀疑 Boss 场景切换导致消失：查看 `Boss.SceneBossChange` 日志（`LogLevel = "Verbose"`）。游玩自定义谱面期间（`!IsDynamicBossSwap`），`Boss_SceneBossChange_Patch` 会拦截原调用（`return false`），防止背景场景切换音符把当前 Boss 关掉。官方曲目与 `swap:` 动态切换过程中则会正常执行原版 `SceneBossChange`。
- 若要确认音乐场景本身是否被换成了别的场景加载，查看 `[GameMusicScene.LoadScene]` 日志。自定义曲目会将场景名替换为 `info.txt` 中的 `` `씬번호` ``（场景编号，`scene_NN`）进行加载（`GameMusicScenePatch.cs`）。

## Boss 音符齿轮候选 UID

按 `xxyy` 整理的 Boss 音符齿轮候选 UID 如下：

| `xxyy` | 备注 |
| --- | --- |
| `0902` | Boss 音符齿轮候选 UID |
| `0903` | Boss 音符齿轮候选 UID，极可能为 `boss_far_atk_1_R` |
| `0906` | Boss 音符齿轮候选 UID，极可能为 `boss_far_atk_1_L` |
| `0908` | Boss 音符齿轮候选 UID |
| `0909` | Boss 音符齿轮候选 UID，极可能为 `boss_far_atk_2` |
| `0911` | Boss 音符齿轮候选 UID |
| `0912` | Boss 音符齿轮候选 UID，极可能为 `boss_far_atk_2` |

结合实际日志来看，对应的预制体与地面/空中信息可整理如下：

| `xxyy` | `pathway` | 含义 | 预制体示例 |
| --- | --- | --- | --- |
| `0902` | `0` | 地面 | `090902_road_1_nor_2` |
| `0903` | `0` | 地面 | `010903_road_1_nor_3` |
| `0906` | `1` | 空中 | `010906_air_1_nor_3` |
| `0908` | `0` | 地面 | `090908_road_2_nor_2` |
| `0909` | `0` | 地面 | `010909_road_2_nor_3` |
| `0911` | `1` | 空中 | `090911_air_2_nor_2` |
| `0912` | `1` | 空中 | `010912_air_2_nor_3` |

此处 `pathway=0` 为地面（`road`），`pathway=1` 为空中（`air`）。预制体通常呈现为 `{uid}_{road/air}_{nor/up/down}_{variant}` 形式，末尾数字（`2`、`3` 等）观察下来类似变体编号。

极可能对应：`0902 = boss_far_atk_1_R`、`0908 = boss_far_atk_2`、`0911 = boss_far_atk_2`。

`boss_far_atk_1_R` 极可能为地面，`boss_far_atk_1_L` 极可能为空中。`boss_far_atk_2` 尚未完全摸清。

`boss_far_atk_2` 极可能对应 `_road_2_nor_2` 或 `_air_2_nor_2` 系列预制体。

如果想在不触发 Boss 的情况下生成，将 `BossAction` 留空或省略即可。

示例：

```csharp
new ExperimentNoteSpec { Label = "보스 기어 노트 070902", Uid = "070902", NoteType = 2, Pathway = 0, PrefabName = "070902_road_1_nor_2", KeyAudio = "sfx_jump", BossAction = "boss_far_atk_1_R", StartTick = 20.0, Dt = 0.7 },
```

## 更换实际 Boss 预制体

实现位置：

```text
muse dash test/Patches/Battle/Scene/BossPatch.cs
muse dash test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs
```

> [!NOTE]
> 应用自定义谱面时，`Boss.InitBossObject` 会从 **BMS 谱面的首个 `in` 音符**（`TryGetFirstBmsBoss`）读取 Boss 名称与场景编号并应用，同时通过 `PrewarmBmsBosses` 预加载后续供 `swap:` 使用的 Boss。（曾写在代码中的 `BossRewriteRules` / `BossRule` 静态回退数组已移除，因此没有 `in` 音符的谱面将保留宿主原版 Boss。开启圣诞设置的曲目中，5 号 Boss 会归一化为 `0501_boss_christmas`。）在官方曲目（未应用自定义谱面）中不做任何更改。

在 BMS `#WAVxx` 中像 `040101_등장.wav`（前 2 位 `04` = `scene 4` → `0401_boss`，后 4 位 `0101` = `in`）这样放置 Boss 登场音符时，就会自动选择对应的 Boss 预制体。（用实验音符测试时同样使用 `in` WAV 定义或 `swap:0401_boss:4` 动作。）

## 日志确认

当实际 Boss 预制体替换生效时，会输出如下日志：

```text
Il2Cpp.Boss.InitBossObject 호출: name=0501_boss, scene=5, isLast=True, instance=...
Il2Cpp.Boss.InitBossObject: BMS 첫 'in' 노트를 통한 동적 보스 매핑 적용 -> name=0401_boss, scene=4
Il2Cpp.Boss.InitBossObject 완료: name=0401_boss, scene=4, isLast=True
```

在官方曲目（或未应用自定义谱面的对局）中，`호출` 行之后会打印 `Il2Cpp.Boss.InitBossObject: 변경 건너뜀 (...)`，数值保持不变。自 2026-11-12 起，`호출` 与 `변경 건너뜀` 两行仅在 `LogLevel = "Verbose"` 时输出。

添加 Boss 动作触发器后，也会显示在音符日志中：

```text
실험 노트 추가: 보스 등장 #1/1, objId=1, tick=15, dt=0, showTick=15, speed=..., uid=050101, type=0, pathway=0, prefab=empty_000
```

## 常见误区

`empty_000` 不是 Boss 预制体，而是用来触发 Boss 动作的空触发器。实际 Boss 模型由 `BossPatch.cs` 中的 `NewName`、`NewScene` 决定。

`zz` 是场景系列。如果填入前两位不同的 UID，可能会与当前加载的 Boss 流程不匹配而导致不可见。

`NoteType=0` 的 Boss 动作触发器不会像普通音符那样显示在屏幕上，这是正常的。Boss 投射物即使带有 `BossAction` 也会使用 `NoteType=1` 和普通预制体，因此是屏幕上可见的音符。

## 不显示时的排查清单

- `ExperimentNotes` 中是否确实写入了 `BossAction="in"`
- 若为动作触发器，`실험 노트 추가` 日志中是否打印了 `prefab=empty_000`
- 若为 Boss 投射物，是否打印了诸如 `prefab=070601_road_nor_1` 的普通预制体与 `dt=0.7`
- `dt=0`、`dt=0.7` 或直接指定的 `Dt` 是否按预期打印
- 是否打印了 `Boss.InitBossObject: … 매핑 적용` 日志（若显示 `변경 건너뜀` 则说明该局未启用自定义谱面）
- `NewName`、`NewScene` 组合是否为游戏中实际存在的 Boss
- `in -> action -> out` 的顺序是否过于反常
- 游戏在该段落是否确实处于初始化 Boss 的时机

## 推荐实验顺序

一开始只放一个 Boss 动作（`ExperimentNotes` 或 BMS 首个 `in` 音符）：

```csharp
new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
```

要调出其他场景的 Boss，请指定 BMS 首个 `in` 音符的 2 位场景码（如 `040101`）或使用动态切换 `BossAction = "swap:0401_boss:4"`。

Boss 出现后，再追加 `boss_far_atk_1_start`、`boss_far_atk_1_end`、`boss_far_atk_2_start`、`boss_far_atk_2_end`、`out`。一次改动过多变量会增加定位原因的难度。

## 实时 Boss 切换（Dynamic Boss Swap）

可以实现关卡进行途中一个 Boss 退场后，**实时更换并让完全不同种类的 Boss 登场**的演出效果。

### 工作原理

1. **使用 `swap:[Boss名称]:[场景]` 关键字**：
   在谱面的 Boss 动作（`BossAction`）属性中写入 `swap:Boss名称:场景编号`（例如：`swap:0401_boss:4`），Mod 即可识别。
2. **自动恢复因 `out` 退场导致的失活状态**：
   上一个 Boss 播放 `out` 动作退场至屏幕外后，Boss 对象会被禁用（`SetActive(false)`）。一旦收到 `swap:` 关键字，Mod 会立刻强制开启 Boss 对象及其父对象（`SetActive(true)`），再注入新 Boss。

   > ⚠️ **`Il2Cpp.Boss` 不是 `MonoBehaviour`。**
   > 反编译确认其为 `public class Boss : Il2CppSystem.Object`。因此
   > `boss.Cast<UnityEngine.Component>()` 绝对无法成立，总是会抛出
   > `Can't cast object of type Boss to type UnityEngine.Component`。
   > （本文档之前也曾写过“通过转换为 Unity 组件来唤醒”，但那段代码
   > 的异常被 `catch` 吞掉，**从未真正执行过一次。**）
   >
   > Boss 的 `GameObject` 需通过 **`boss.m_CurBossObject`**（`GameObject` 字段，当前屏幕上显示的 Boss 实例）获取。
   >
   > 可配合使用的状态成员：`m_BossObjects`（`Dictionary<int, GameObject>`）、
   > `m_CurBossIndex`、`curBossIsIn`、`BossHasEntered`、`m_DisappearBoss`、`SetDisappear(bool)`。
   >
   > 由于 `InitBossObject` 会将 `m_CurBossObject` 替换为新 Boss，
   > **必须在 `InitBossObject` 前后各激活一次**，新对象才会一并开启。

   > ⚠️ **切换过程中绝不可访问 `boss.go`。**
   > 虽然 `Boss` 有 `GameObject go` 属性，但在切换时调用会抛出
   > `KeyNotFoundException`（`Dictionary.get_Item`）。
   > Boss 唯一的字典是 `m_BossObjects`（键 = **场景编号**），而
   > 实测中字典键为 `[9, 8]`，`m_CurBossIndex` 却是 `2`。
   > 即 `m_CurBossIndex` 并不是 `m_BossObjects` 的键，因此 `get_go` 不成立。
   > 实际复活 Boss 所需的也只有 `m_CurBossObject` 这一个字段。

   **实测日志（正常运行时）** — 三个阶段都会以 `[DynamicSwap.State]` 输出：

   ```text
   ① swap 요청 직전   : curBossObject='0901_boss'(self=True,  hierarchy=True ), curBossIndex=2, bossObjects=1개[9],   curBossIsIn=False
   ② InitBossObject 직후: curBossObject='0801_boss'(self=False, hierarchy=False), curBossIndex=2, bossObjects=2개[9,8], curBossIsIn=False
      [DynamicSwap] InitBossObject 후/m_CurBossObject: '0801_boss'이(가) 꺼져 있어 강제로 켰습니다.
   ③ Play(in) 직후    : curBossObject='0801_boss'(self=True,  hierarchy=True ), curBossIndex=2, bossObjects=2개[9,8], curBossIsIn=True
   ```

   读法：
   - 在 ② 时新 Boss 会**以关闭状态**生成。若此处不开启，屏幕上就不会显示切换后的 Boss。
   - 在 ③ 时若 `self`/`hierarchy` 为 `True` 且 `curBossIsIn` 为 `True` 即表示成功。
   - 若到了 ③ 依然 `self=False`，说明激活被拦截；若 `curBossIsIn=False`，说明 `Play("in")` 未生效。
3. **绕过重定向过滤**：
   为避免动态切换期间调用的 `InitBossObject` 再次命中 BMS 首个 `in` 音符映射或 `SceneBossChange` 拦截，通过 `CustomPlaySession.Current.IsDynamicBossSwap` 标志绕过（切换调用结束后在 `finally` 中关闭）。
4. **自动登场演出**：
   新 Boss 预制体组装完毕的瞬间，会在内部自动触发登场动画（`Play("in")`），使其立刻平滑飞入屏幕中。

### 实时切换配置示例（`DBStageInfoPatch.cs`）

下方时间线是第一个黑虎 Boss 攻击后**完全退场（`out`）**，随后切换为新的粉色音乐 Boss 的高难度双人接力演出经典示例：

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
