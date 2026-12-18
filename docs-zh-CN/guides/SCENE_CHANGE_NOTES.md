[한국어](../../docs/guides/SCENE_CHANGE_NOTES.md) · [English](../../docs-en/guides/SCENE_CHANGE_NOTES.md) · [日本語](../../docs-ja/guides/SCENE_CHANGE_NOTES.md) · [简体中文](SCENE_CHANGE_NOTES.md)

> 本文档为韩语原版的翻译。

# 场景切换音符（`0004yy`）

`0004xx` 系列属于场景切换音符（`NoteType=9`）。UID 末尾 2 位（`yy`）代表**要切换的目标场景号（`sceneInfo`）**，当该音符到达指定 tick 时会触发游戏的 `SceneChangeController.ChangeScene/ChangeNote` 从而切换局内背景。仅像普通音符那样对上 UID/预制体是不够的，**`ibms_id` 必须与 `sceneInfo` 字典键一致**才会真正触发切换。

## 方法 1 — 通过 BMS 文件制作（推荐）

将 WAV 文件名命名为 `0004{2位场景号}_..._dt0.wav` 并作为音符放在谱面目标 tick 即可。通道放在可作音符读取的 `13`、`14`、`15`、`18` 中任意一条均可（场景切换音符无需配对，直接单独注入）。

```text
000401_1번 씬으로 전환_dt0.wav    → 切换到场景 1
000407_7번 씬으로 전환_dt0.wav    → 切换到场景 7
```

Mod 会自动完成以下处理：

- `0004` 前缀 → 归类为 `NoteType=9`（尽管中间 `xx=04` 与连打重叠，但 `0004` 前缀优先）
- 根据 UID 末尾 2 位自动映射 `ibms_id`（`000407` → `1U`，见下表）
- `prefab_name` 设为原始 UID，`key_audio` 设为静音（`"0"`）
- **保持 `scene` 标签不变，继承原曲实际场景** → 避免紫屏

验证日志：

```text
[ExperimentChart.Bms.SceneToggle] uid=000407, ibms_id=1U, prefab=000407, ...
SceneChangeController.ChangeNote Prefix: sceneInfo=7   ← 游戏实际执行切换
```

## 方法 2 — 通过 `ExperimentNotes` 数组制作

```csharp
new ExperimentNoteSpec { Label = "씬 변환 노트", Uid = "000401", NoteType = 9, Pathway = 0, StartTick = 20.0, PrefabName = "000401", KeyAudio = "0", IbmsId = "1O" },
```

> [!WARNING]
> 若像旧示例那样直接填 `Scene = "0"` 会出现**紫屏**。因为 `"0"`/`scene_00` 并非真实存在的场景，游戏找不到该背景对应的着色器，会用洋红（紫色）错误材质渲染。**请保持 `Scene` 为空**——它会继承被克隆模板音符的真实场景。

## UID 末尾 2 位（`yy`） → `ibms_id` 映射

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

> 场景 `11` 因尚未确认映射而空缺。使用未支持编号时会打印警告 `[ExperimentChart.Bms] 씬 전환 ibms_id 매핑을 찾지 못했습니다`。

## 如果出现紫色（洋红）画面

紫色 = **Unity 找不到着色器的背景**。若场景切换音符的 `noteData.scene` 被写死为不存在的场景（如 `scene_00`、`"0"` 等），游戏把该假场景当作背景拉起时就会因缺少着色器而变紫。关键在于分清两个场景概念：

- **切换目标场景**（要切到哪里）= 由 `ibms_id` 决定
- **音符所属场景**（`noteData.scene`）= 必须是真实已加载的场景 → 因此留空 `Scene` 以继承克隆模板的场景

## Boss 伴随注意事项

切换场景时也会同时调用 `Boss.SceneBossChange`。游玩自定义谱面期间（`!IsDynamicBossSwap`），为避免普通的背景场景切换音符把当前 Boss 关掉或弄消失，`Boss_SceneBossChange_Patch` 会拦截原方法执行以保留 Boss（官方曲目与 `swap:` 动态切换期间放行原方法，日志在 `LogLevel = "Verbose"` 下输出）。排查 Boss 或场景切换问题时请设置 `LogLevel = "Verbose"` 并查看 `[SceneFlow.*]` 与 `Boss.SceneBossChange` 日志。

## 相关文档

- [SCENE_BACKGROUND_SWAP.md](../experiments/SCENE_BACKGROUND_SWAP.md)：仅更换背景并保留音符身份的原理与历史实验记录
- [GIMMICK_NOTES.md](GIMMICK_NOTES.md)：包含画面演出等 45 种机制音符
