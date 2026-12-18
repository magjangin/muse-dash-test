[한국어](../../docs/experiments/SCENE_BACKGROUND_SWAP.md) · [English](../../docs-en/experiments/SCENE_BACKGROUND_SWAP.md) · [日本語](../../docs-ja/experiments/SCENE_BACKGROUND_SWAP.md) · [简体中文](SCENE_BACKGROUND_SWAP.md)

> 本文档为韩语原版的翻译。

# 只换背景不改音符：场景背景切换原理（解耦架构）

本文档说明**“按段落更换背景（scene），同时保持音符外观与身份与 BMS 原版完全一致”**的行为是如何实现的。

相关文件：

- `muse dash test/Patches/Battle/Scene/GameMusicScenePatch.cs` — 初始背景场景（`LoadScene`）重定向
- `muse dash test/Patches/Battle/Scene/NoteIdentityGuardPatch.cs` — Hook `StageBattleComponent.IsIgnoreCurrentNoteChecking` 与 `GameMusicScene.IsIgnoreCurrentNoteChecking`（从源头阻断音符身份覆写）+ 长曲目 `InitTimer` 扩展
- `muse dash test/Patches/Battle/Scene/GameMusicScenePreLoadEnemyPatch.cs` — 对象池构建前后的无变形身份诊断
- `muse dash test/Patches/Battle/Scene/SceneFlowPatch.cs` — 运行时阻断 `ChangeNote`（仅放行背景 `ChangeScene`）
- `muse dash test/Patches/Chart/DBStageInfoExperimentChart.Bms.cs` — 场景切换音符（`0004yy`）的 `ibms_id`（`1O`~`1Y`）映射

---

## 1. 问题：背景与音符被捆绑为一体

Muse Dash 运行在同一个 `"GameMain"` 场景内，`scene_NN` 背景作为内容进行热替换。
然而游戏引擎（`StageBattleComponent.LoadMusicData` 与 `SceneChangeController`）在切换场景时，
并非只更换背景，还会**将该段落之后登场的所有音符的 `uid`、`prefab_name` 前 2 位（`zz`）一并覆写为切换后的场景编号**。

游戏内部共有三处参与场景切换：

1. **`StageBattleComponent.LoadMusicData()`**：
   - 当谱面中存在场景切换音符（`ibms_id` 位于 `sceneInfo` 字典中的 `1O`~`1Y`）时，会将场景注册到 `curSceneChangeType`（`m_Scenes`）并开启 `isSceneChangeType = true`。
   - 紧接着，如果 `StageBattleComponent.IsIgnoreCurrentNoteChecking(prefabName)` 返回 `false`，就会调用 `GetNoteInfoName(switchSceneId, prefabName)`，**就地把之后所有音符的 `noteData`（`uid`、`prefab_name`、`mirror_uid`、`noteUid`、`scene`）以及 `configData.note_uid` 覆写为切换后的场景编号（`zz`）。**
   - 此外在第二个循环中，还会填充场景切换前后音符的 `configData.scenes` 列表。
2. **`GameMusicScene.PreLoad(int idx)`**：
   - 若 `configData.scenes` 已被填充且 `GameMusicScene.IsIgnoreCurrentNoteChecking(curScene, notePrefabName)` 返回 `false`，则会为每个音符按场景生成复制预制体。
3. **`SceneChangeController.ChangeScene(int)` / `ChangeNote(int)`**：
   - 游戏内经过场景切换音符时，通过 `ChangeScene` 切换背景，通过 `ChangeNote` 替换音符渲染集。

---

## 2. 解决方案：无变形解耦（Zero-Mutation Decoupling）

过去由于不知道 `StageBattleComponent.LoadMusicData()` 为何会覆写音符，我们曾采用先在 `InitTimer` 中重新变形音符（`TransformSceneSegments`），再在 `PreLoadEnemy` 后立刻通过 `RestoreIdentities` 和 `RestoreRuntimeObjects` 恢复的两段式绕过结构（Modify → Restore）。

在通过 Cpp2IL/ISIL 逆向工程确认 `LoadMusicData()` 与 `PreLoad()` 的内部分支后，我们切换为了**一次都不修改数据的纯解耦结构**。

### 2-1. 初始背景与场景切换背景注册

- **初始背景**：`GameMusicScene_LoadScene_Patch`（`GameMusicScenePatch.cs`）读取 `hwa info.txt` 中的 `scene` 设置值，并将 `scene_NN` 注入 `GameMusicScene.LoadScene(ref sceneName)`。
- **曲目中途场景切换（`0004yy`）**：`DBStageInfoExperimentChart.Bms.cs` 为 `0004yy` 音符赋予 `ibms_id`（`1O`~`1Y`）。`StageBattleComponent.LoadMusicData()` 根据该 `ibms_id` 将待切换的背景正常注册到 `curSceneChangeType`，随后 `GameMusicScene.LoadScene` 预先实例化这些背景对象。

### 2-2. 从源头阻断音符身份覆写（`IsIgnoreCurrentNoteChecking` 补丁）

在 `NoteIdentityGuardPatch.cs` 中对两个方法挂载 Prefix，在游玩自定义谱面时始终返回 `true`。

1. **`StageBattleComponent.IsIgnoreCurrentNoteChecking(string prefabName)` → `true`**
   - `LoadMusicData()` 仍会照常设置背景列表（`curSceneChangeType`）和 `isSceneChangeType = true`，但会**完全跳过**覆写单个音符的 `noteData`/`configData.note_uid` 以及填充 `configData.scenes`。
2. **`GameMusicScene.IsIgnoreCurrentNoteChecking(int curScene, string notePrefabName)` → `true`**
   - `GameMusicScene.PreLoad(idx)` 直接按 BMS 原版 `prefab_name` 实例化每个音符。

### 2-3. 阻断运行时音符集替换（`ChangeNote` 补丁）

`SceneFlowPatch.cs` 中的 `SceneChangeController_ChangeNote_Patch` 在游玩自定义谱面期间仅阻断 `ChangeNote(int)` 调用，而放行 `ChangeScene(int)`。

---

## 3. 时间线一览

| 顺序 | 时机 / Hook | 文件 | 作用 |
| --- | --- | --- | --- |
| 1 | `SetRuntimeMusicData` | `DBStageInfoExperimentChart.cs` | 用 BMS 原版 `uid`、`prefab_name` 生成 `musicList`（`0004yy` 映射 `ibms_id`） |
| 2 | `LoadMusicData` | `NoteIdentityGuardPatch.cs` | `StageBattleComponent.IsIgnoreCurrentNoteChecking` → 返回 `true`，仅注册背景并从源头阻断音符变形 |
| 3 | `InitTimer` Prefix | `GameMusicSceneInitPatch.cs` | 在长自定义曲目时扩展 `FixUpdateTimer` 总时间（`total`），并记录无变形 `zz` 分布日志 |
| 4 | `LoadScene` Prefix | `GameMusicScenePatch.cs` | 重定向清单初始背景（`scene_NN`）+ 预加载切换背景 |
| 5 | `PreLoadEnemy` | `NoteIdentityGuardPatch.cs` | `GameMusicScene.IsIgnoreCurrentNoteChecking` → 返回 `true`，直接以 BMS 原版预制体生成音符池 |
| 6 | 局内场景切换 | `SceneFlowPatch.cs` | 放行 `ChangeScene`（切换背景），阻断 `ChangeNote`（保持音符外观） |

## 附录：BMS 原版 `zzxxyy` 与预加载处理（现行设计与历史实验记录）

> [!NOTE]
> **现行行为摘要**：当前 Mod 已不再使用下方旧版 `SceneZzTransformTracker` 事后恢复方式，而是将 `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)` 与 `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` 补丁为返回 `true`，并阻断原始 `SceneChangeController.ChangeNote`，**从源头保护 `musicList` 音符的 `noteData` 和 `configData.note_uid` 不被游戏覆写为场景编号**（本文档正文）。下方的流程与 `[SceneZzTransformTracker]` 日志是在找到该方案前所验证的历史记录（`PreLoadEnemy` 日志目前仅限 Verbose 输出）。

BMS UID 按 `zzxxyy` 结构理解。其中前两位 `zz` 并非单纯装饰，而是直接参与实际音符预制体/Spine 资源的选择。在包含场景切换音符的谱面中，游戏可能会中途按当前场景重写后续音符的 UID，因此**必须保证 BMS 原版 `zz` 不被覆写**。

处理流程：

1. 在 `DBStageInfo.SetRuntimeMusicData` 完成 BMS 音符注入与 `showTick` 排序后，注册 `objId -> 原版 BMS UID`。
2. 到 `GameMusicScene.InitTimer` 时点，游戏可能已将部分后续音符改写为 `01xxxx` 等。
3. 预加载前决定每个音符用于渲染的 `zz`：
   - 若存在 BMS 原版 UID，则优先使用原版 BMS `zz`。
   - 仅当没有 BMS 原版 UID 时，才将清单 scene `zz` 作为回退使用。
4. `PreLoadEnemy` 使用该渲染 UID/预制体名烘焙对象池。
5. 对象池生成后，将残留在 `musicList`、`BaseSpineObjectController`、GameObject 名称等运行时对象上的临时渲染 UID 恢复为 BMS 原版身份。

关键结论：

- **只要存在原版 BMS `zz`，就应该从一开始便用该 `zz` 烘焙。**
- 例如：若原版为 `121304`，则必须在预加载前构建为 `121304_air_nor_1`。一旦先按 `071304_air_nor_1` 烘焙，后续即便只把名字改回 `121304`，内部 Spine/预制体资源仍可能停留在 `07` 状态。
- 即使原版 BMS `zz` 为 `01` 也不做例外处理。原版为 `010204` 就按 `01` 烘焙，为 `121304` 就按 `12` 烘焙。
- `0004yy` 场景切换音符会将 `yy` 记入观察日志，但在当前稳定逻辑中不会用该值强行覆盖后续音符。后续音符的最终渲染 `zz` 以原版 BMS UID 为优先。

代表日志：

```text
[SceneZzTransformTracker] BMS 원본 UID 등록: count=66, zz분포={00:9, 07:56, 12:1}
[GameMusicScene.InitTimer] 씬 전환 구간 관찰: index=38, uid=000401, sceneInfo=01, activeRenderZz=07
[GameMusicScene.InitTimer] 구간 렌더 zz 변형 분포: {01:28}
[PreLoadEnemy] PRE ... musicList ... zz분포={00:9, 07:56, 12:1}
[SceneZzTransformTracker] non-07 original tracked: objId=58, originalUid=121304, renderUid=121304, scene=scene_05, prefab=121304_air_nor_1
```

日志解读：

- 若 `BMS 원본 UID 등록` 中出现 `12:1`，说明在 BMS 解析/注入阶段 `121304` 仍处于存活状态。
- `PreLoadEnemy PRE` 中也必须看到 `12:1`，才能确保 `121304` 在实际预制体池构建前按 `12` 资源进行烘焙。
- 在 `non-07 original tracked` 中若显示 `originalUid=121304, renderUid=121304`，说明 `12` 音符未走 `07` 绕过路径，而是保留了原版 BMS `zz`。
- 若显示为 `renderUid=071304`，说明将 `12` 音符按 `07` 烘焙了，属于失败方向。
