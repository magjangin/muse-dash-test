[한국어](ARCHITECTURE.md) · [English](ARCHITECTURE.en.md) · [日本語](ARCHITECTURE.ja.md) · [简体中文](ARCHITECTURE.zh-CN.md)

> 本文档为韩语原版的翻译。

# 维护地图

本文档旨在帮助第一次接触 `muse-dash-custom-chart` 的人或 AI 快速了解应该从哪里开始阅读。
各文件的详细说明请见 [`CODE_REFERENCE.zh-CN.md`](CODE_REFERENCE.zh-CN.md)，用法请见 [`CUSTOM_CHART_GUIDE.zh-CN.md`](../guides/CUSTOM_CHART_GUIDE.zh-CN.md)，日志解读请见 [`LOGGING_AND_TROUBLESHOOTING.zh-CN.md`](../guides/LOGGING_AND_TROUBLESHOOTING.zh-CN.md)。

---

## 一句话总结

本模组读取 `hwa/` 文件夹中的自制曲目资源，将虚拟曲目/专辑注入游戏 DB，并根据选曲状态在 `DBStageInfo.SetRuntimeMusicData` 时点将原版谱面数据重构为基于自定义 BMS 的音符。

---

## 最先看的 10 个文件

| 优先级 | 文件 | 职责 |
| --- | --- | --- |
| 1 | `muse dash test/MainMod.cs` | MelonLoader 入口点、初始化、每帧更新、场景切换处理 |
| 2 | `muse dash test/Core/FeatureGuard.cs` | 按功能隔离异常、日志节流、自动禁用 |
| 3 | `muse dash test/Patches/Common/ModReflection.cs` | 反射成员查询与属性读写的通用辅助类。补丁目标写在各 `[HarmonyPatch]` 的 `typeof(...)` + `nameof(...)` 中 |
| 4 | `muse dash test/Patches/Infrastructure/PatchHealthCheck.cs` | 启动时检查 Harmony 补丁目标是否仍然存活 |
| 5 | `muse dash test/Patches/Media/HwaResourceManager.cs` | 扫描 `hwa/` 曲目文件夹、manifest/BMS 缓存、自定义 UID 判定 |
| 6 | `muse dash test/Patches/Media/HwaManifestLoader.cs` | 解析 `info.txt` |
| 7 | `muse dash test/Patches/Menu/Tags/CustomTagRegistry.cs` | 自定义标签/虚拟专辑/虚拟曲目注入入口 |
| 8 | `muse dash test/Core/CustomPlaySession.cs` | 保存当前选中曲目、是否处于实验模式、是否应用自制谱面 |
| 9 | `muse dash test/Patches/Chart/DBStageInfoPatch.cs` | 捕获游戏运行时谱面生成时点的核心 Harmony 补丁 |
| 10 | `muse dash test/Patches/Chart/DBStageInfoExperimentChart.cs` | 执行实际的音符克隆、移动、类型应用及 BMS 注入 |

---

## 核心流程

```mermaid
flowchart TD
    A["MelonLoader loads DLL"] --> B["MainMod.OnInitializeMelon"]
    B --> C0["PatchInstaller.ApplyAll"]
    C0 --> C["PatchHealthCheck.Run"]
    B --> D["HwaResourceManager.PreloadHwaManifest"]
    D --> E["Discover hwa song folders"]
    E --> F["Load info.txt manifest"]
    E --> G["Load BMS chart"]
    F --> H["Register virtual UIDs 1999-*"]
    G --> H

    H --> I["MusicTagManager patches"]
    I --> J["CustomTagRegistry injects custom tag, album, songs"]
    J --> K["PnlStage / MusicButtonCell patches track selection"]
    K --> L["CustomPlaySession remembers selected UID"]
    L --> M["PnlPreparation / GameStart"]
    M --> N["DBStageInfo.SetRuntimeMusicData"]
    N --> O["DBStageInfoExperimentChart.ApplyExperimentChart"]
    O --> P["BMS notes converted to MusicData"]
    P --> Q["Battle starts with custom chart"]
    Q --> R["Battle UI, BGM, BGA, boss, AP, record patches"]
```

---

## 各子系统职责

### 初始化与安全保护

`MainMod` 是模组的生命周期核心，负责在启动时创建文件夹、预加载 manifest、检查补丁状态、加载配置等。

`FeatureGuard` 包裹每帧或在场景切换时调用的功能，避免某一个功能的异常拖垮整个模组。将新功能加入 `OnUpdate`、`OnGUI` 或场景事件时，应尽可能用 `FeatureGuard.Run("功能名", ...)` 包裹。

`PatchHealthCheck` 在游戏更新后确认 Harmony 目标方法是否消失。补丁突然失效时最先看这份日志。即使某个类的目标类型消失，也只会单独报告该类并继续其余检查。

`PatchInstaller` 代替 MelonLoader 挂载补丁（`[assembly: HarmonyDontPatchAll]`）。由于 `DeviceDetector.Detect` 与 `ModConfig.Load` 会先于它运行（2026-11-23），绑定到启动时确定且运行期间不会更改的设置（`MelonPreferences.cfg` 开关、日志级别）的补丁可在 `static bool Prepare()` 中返回 `false` 从而完全不挂载（如 `SpineActionController_Awake_SkinNameProbe_Patch`）。请勿用于 `config.txt` 这类运行期间会改变的设置。挂载前会对补丁方法进行预 JIT，若该类在当前游戏构建下无法编译（方法体用到的游戏成员已消失），则不予挂载。若强行保留此类补丁，每次调用都会报 `During invoking native->managed trampoline` 错误，如果是 Prefix 甚至会导致游戏原方法无法执行。补丁主体内的 `try/catch` 无法捕获该异常。若编译与目标解析通过，但在 Harmony 挂载阶段抛异常（如原参数名变更导致无法绑定参数），则会先撤回该类已挂载的部分再逐方法重挂，仅剔除失败的方法（`TryRecoverFailedClass`，2026-11-23）。

为触及游戏成员的代码添加回退逻辑时，必须把成员访问**拆到单独的方法中**，回退才能真正生效。放在同一个方法里时，一旦成员消失整个方法都会 JIT 失败，连带回退一起挂掉（参见 `GameBgmSource`）。

补丁目标均使用 `typeof(...)` + `nameof(...)` 编写。游戏更新改名时构建会先报错。（旧版原始字符串常量集合 `GameBindings.cs` 已随着全部目标迁入 `nameof(...)` 而于 2026-12-01 v0.17.8 删除。）

### 自制曲目加载

`HwaResourceManager` 按排序顺序读取 `hwa/` 子文件夹，并分配 `1999-1`、`1999-2` 等虚拟曲目 UID。

`HwaManifestLoader` 读取 `info.txt`，生成标题、艺术家、难度、原版宿主 UID、场景编号、delay/offset 等元数据。

`HwaResourceManager.Bms.cs` 在曲目文件夹中查找 `.bms` 文件，并将 `BmsParser` 的结果按曲目缓存为 `BmsChartSet`（分难度谱面 + 默认谱面）。查找谱面时务必一并传入难度。文件变更监听由 `HwaResourceManager.Watcher.cs` 负责。

### 虚拟曲目/专辑注入

`CustomTagRegistry` 与 `CustomTagRegistrySupport` 将自定义标签、虚拟专辑、虚拟曲目插入游戏的音乐/专辑 DB。

这部分通过浅克隆原版 DB 对象来实现，因此务必不能污染原曲/原专辑的购买信息或存档数据。相关保护逻辑请与 `DataManager_Save_Patch`、`CustomRecordStore`、`CustomContentIds` 一起查看。

### 选曲状态追踪

`PnlStagePatch`、`MusicButtonCellPatch`、`MusicButtonAreaTitlePatch`、`PnlPreparationPatch` 负责追踪玩家正在查看哪首曲目、是否处于实验模式标签下、实际游玩时是否应应用自制谱面。

最终判断汇总到 `CustomPlaySession.Current.ShouldApplyExperimentChart`。如果自制谱面被错误应用到了不该应用的原版曲目上，最先怀疑这个值。

### 谱面注入

`DBStageInfoPatch` Hook 游戏生成运行时音符列表的 `DBStageInfo.SetRuntimeMusicData`。

`DBStageInfoExperimentChart` 克隆原版音符，并将 BMS 或 `ExperimentNotes` 规格转换为 `MusicData` 重新填入列表。

附属 partial 文件的大致职责如下：

| 文件 | 职责 |
| --- | --- |
| `DBStageInfoExperimentChart.Bms.cs` | 将 BMS 音符转换为内部 `ExperimentNoteSpec` |
| `DBStageInfoExperimentChart.DtTable.cs` | 核对各音符系列的 dt 推荐表并选择性修正 |
| `DBStageInfoExperimentChart.Resolve.cs` | 解析 UID、预制体、音效与音符类型 |
| `DBStageInfoExperimentChart.Sorting.cs` | 音符排序及双押（double）状态修正 |
| `DBStageInfoExperimentChart.Schema.cs` | 规格/常量/辅助模型 |
| `DBStageInfoExperimentChart.Diagnostics.cs` | 音符转储与调试日志 |

### 战斗中的附加功能

进入战斗后还会运行以下功能：

| 领域 | 主要文件 | 职责 |
| --- | --- | --- |
| 音频/BGA | `HwaBattleMediaController*`、`HwaSyncManager` | 自定义 BGM/BGA 播放、停止、同步 |
| 菜单 BGM | `HwaMenuBgmController` | 在选曲/准备界面热替换曲目文件夹的 OGG（与战斗相同的选择规则，`SongAudioFiles`） |
| Boss | `BossPatch`、`BmsBossSwapPlanner` | 基于 BMS 事件的 Boss 替换/动作 |
| 准确率/结算 | `AllPerfectJudgePatch`、`VictoryBannerPatch`、`CustomRecordStore` | 自制谱面准确率、AP 横幅、记录保存 |
| 移动端触控/输入 | `MouseTouchBridgePatches`、`PnlInputMobilePatch`、`TouchInput` | 恢复移动端触控设置、鼠标/触控战斗输入转换及按键冲突防护。触控触点通过新 Input System 读取（旧版 `UnityEngine.Input` 在 Windows 上无效） |
| UI 辅助 | `InputOverlay`、`JudgmentBar`、`ProgressBarPatch` | 按键显示、判定条、进度条同步（按自定义 BGM/谱面长度动态控制进度条滑块） |
| 场景/渲染修正 | `NoteIdentityGuardPatch`（`IsIgnoreCurrentNoteChecking`）、`SceneFlowPatch` | 场景切换、只换背景不动音符的保护 |

---

## 游戏更新后最先排查的地方

游戏更新后若出现问题，按以下顺序查看：

1. 在 `Latest.log` 中检查 `[PatchInstaller]`、`[PatchHealth]` 警告（`[PatchInstaller] ... 패치를 걸지 않았습니다` 后面的异常消息就是消失的成员名）
2. 若有损坏的方法名，查看对应补丁类的 `[HarmonyPatch(typeof(...), nameof(...))]`（使用新版 Interop 程序集构建时，改名成员会直接报编译错误）
3. 若看不到自制曲目，检查 `CustomTagRegistry` 与 `MusicTagManager.InitAlbumTagInfo` 补丁
4. 若能看到曲目但谱面仍是原版，检查 `CustomPlaySession.ShouldApplyExperimentChart`
5. 若没有谱面注入日志，检查 `DBStageInfo.SetRuntimeMusicData` 补丁
6. 若 BMS 能读取但音符异常，检查 `BmsParser`、`BmsNoteMatcher`、`DBStageInfoExperimentChart.Bms.cs`
7. 若只有战斗媒体异常，检查 `HwaBattleMediaController`、`HwaSyncManager`、`HwaMenuBgmController`

---

## 交给 AI 处理任务时粘贴的摘要

```text
本项目是面向 Muse Dash 的 MelonLoader 自制谱面模组。
核心流程：MainMod 初始化 -> HwaResourceManager 读取 hwa 文件夹与 info.txt/BMS -> CustomTagRegistry 将 1999-* 虚拟曲目/专辑注入游戏 DB -> UI 补丁将选中状态存入 CustomPlaySession -> DBStageInfo.SetRuntimeMusicData 补丁注入基于 BMS 的 MusicData -> 战斗中由 BGM/BGA/Boss/准确率/记录补丁辅助。

绝不能污染原版存档与原版 DB 对象。
保持 FeatureGuard、PatchHealthCheck、PatchInstaller 结构。
新的 Harmony 目标使用 typeof/nameof 编写，仅将不可避免的反射成员名放在 ModReflection 或对应补丁内部常量中。
是否应用自制谱面优先检查 CustomPlaySession.Current.ShouldApplyExperimentChart。
自制曲目 UID 规则遵循 CustomContentIds。
构建验证使用：dotnet build "muse dash test\muse dash test.csproj" --configuration Debug
```

---

## 修改代码时需遵守的规则

- 避免直接修改原版曲目/专辑/存档的代码，仅对虚拟 UID 或克隆对象应用更改。
- 每帧执行的代码应使用 `FeatureGuard` 和缓存以降低异常、反射和查找开销。
- 补丁目标用 `nameof(...)` 编写。无法使用 `nameof` 的字符串（如反射成员名）不要四处分散，集中放在 `ModReflection` 或邻近常量中。
- 诊断代码尽量放在 `Diagnostics` 文件或明确的调试开关之后。
- 新功能尽可能分离“补丁入口”、“状态判定”、“Unity 应用”、“日志/诊断”职责。
- 即使构建通过，游戏运行时行为也是另一回事，务必确认核心流程日志。

---

## 文档导航

| 需求 | 文档 |
| --- | --- |
| 整体地图 | [`ARCHITECTURE.zh-CN.md`](ARCHITECTURE.zh-CN.md) |
| 各文件详细说明 | [`CODE_REFERENCE.zh-CN.md`](CODE_REFERENCE.zh-CN.md) |
| 自制曲目制作方法 | [`CUSTOM_CHART_GUIDE.zh-CN.md`](../guides/CUSTOM_CHART_GUIDE.zh-CN.md) |
| BMS 规则 | [`BMS_PARSING.zh-CN.md`](../guides/BMS_PARSING.zh-CN.md) |
| 日志/故障排查 | [`LOGGING_AND_TROUBLESHOOTING.zh-CN.md`](../guides/LOGGING_AND_TROUBLESHOOTING.zh-CN.md) |
| UID/标签注入 | [`UID_INJECTION.zh-CN.md`](../experiments/UID_INJECTION.zh-CN.md)、[`CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md`](CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md) |
| Boss/场景演出 | [`BOSS_EXPERIMENTS.zh-CN.md`](../experiments/BOSS_EXPERIMENTS.zh-CN.md)、[`SCENE_BACKGROUND_SWAP.zh-CN.md`](../experiments/SCENE_BACKGROUND_SWAP.zh-CN.md) |
