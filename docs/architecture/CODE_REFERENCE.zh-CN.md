[한국어](CODE_REFERENCE.md) · [English](CODE_REFERENCE.en.md) · [日本語](CODE_REFERENCE.ja.md) · [简体中文](CODE_REFERENCE.zh-CN.md)

> 本文档为韩语原版的翻译。

# 按文件划分的代码参考

本文档是一份代码参考，梳理了 `muse dash test` 项目中各 C# 文件的职责、核心类与方法以及交互流程。

---

## 1. 项目整体架构流程

模组由 MelonLoader 在游戏加载时将 `MainMod` 实例注册进内存起步，随后通过 Harmony 补丁介入游戏核心组件的运行时生命周期，以操纵和补全数据。

```mermaid
graph TD
    MelonLoader[MelonLoader 启动] --> MainMod[MainMod.OnInitializeMelon]
    MainMod --> HookStage[Hook DBStageInfo.SetRuntimeMusicData]
    HookStage --> NoteExp[谱面/音符/Boss 自定义注入]
    
    MainMod --> HookUI[UI 与关卡检测]
    HookUI --> CustomTag[CustomTagRegistry 虚拟专辑注入]
    HookUI --> HpTextMod[HywStageManager 体力条文本样式器]
    HookUI --> MobileUI[PnlInputMobilePatch 恢复移动端输入设置窗口]
    
    MainMod --> HookBattle[游戏内战斗控制]
    HookBattle --> AutoPlay[AutoPlayPatch 自动演奏监听]
    HookBattle --> FeverCtrl[ChangeFeverValuePatch 选择性拦截 Fever]
    HookBattle --> VideoPlay[HwaBattleMediaController 自定义 BGM/背景视频播放]
    HookBattle --> APMod[AllPerfectJudgePatch AP 判定 & VictoryBannerPatch 金色横幅动态注入]
    HookBattle --> TouchBridge[MouseTouchBridgePatches 鼠标/触控战斗输入桥接]
```

---

## 2. 入口点与核心基础文件

### 📂 [MainMod.cs](../../muse%20dash%20test/MainMod.cs)
MelonLoader 模组入口点类。
* **`OnInitializeMelon()`**：先执行 `DeviceDetector.Detect()`、`ModConfig.Load()`、`OfflineCustomSandbox.Initialize()`，使补丁类的 `Prepare()` 能读取硬件、配置、离线沙盒与日志级别，随后用 `PatchInstaller.ApplyAll` 安装补丁（为避免安装损坏补丁，不用 MelonLoader 的自动 `PatchAll`）。接着在 `FeatureGuard` 隔离下执行 `PatchHealthCheck.Run`、`GameVersionCheck`、`HwaResourceManager`（预读取清单与谱面并监听 `hwa` 文件夹）、皮肤/标签初始化等。
* **`OnUpdate()`**：每帧运行由 `FeatureGuard` 隔离的任务——`config.txt` 热重载检查（`InputOverlay.LoadConfigIfNeeded`）、战斗同步（`HwaSyncManager`）、战斗关卡检测与体力条水印重新应用（`HywStageManager`，0.1 秒周期）、实验关卡刷新、HitPoints 安装，以及战斗中 F8 按键音诊断转储（`KeysoundProbe.PollMarkKey`）。（Discord Presence 按事件发送，而非每帧发送。）
* **`OnGUI()`**：仅在战斗中的 `Repaint` 事件下绘制输入叠加层与判定条。
* **`OnSceneWasLoaded()`**：记录场景加载日志，通过 `FeatureGuard.RearmAll()` 给自动禁用的功能重试机会，并重置输入叠加层、判定条、HitPoints、结算界面缓存、菜单 BGM 缓存、Discord 状态缓存（`DiscordManagerDebugPatches.ResetCache`）、音符皮肤指针缓存及被替换的旧皮肤资源（`NoteSkinInjector.ResetSceneCache`）、`GameMusicScene_Run_Patch.ResetCache`、`HwaSyncManager.OnSceneChanged` 与偏移 UID 缓存。

### 📂 [Bms/BmsParser.cs](../../muse%20dash%20test/Bms/BmsParser.cs)
用于解析与分析游戏内谱面所用 BMS（Be-Music Source）格式音符的解析器模块。解码 BMS 数据格式规范以辅助曲目分析。

### 📂 [Core/TextNormalizer.cs](../../muse%20dash%20test/Core/TextNormalizer.cs) [v0.12.1]
* 归一化工具，将外部 BMS 谱面元数据（`#TITLE`、`#ARTIST`）或用户编写的 `info.txt` 中因编码损坏或笔误造成的英文缩写异常空格拆分（`you'   re`、`don ' t`、`it ’ s`、`I ` m` 等）自动纠正为标准缩写（`you're`、`don't`、`it's`、`I'm`）。
* 内置针对不含引号（`'`、`’`、`` ` ``、`´`）字符串的 Fast-Path 提前退出守卫与大写缩写（`DON'T`、`YOU'RE`）保留逻辑，安全快速地清洗文本。

### 📂 [Core/FeatureGuard.cs](../../muse%20dash%20test/Core/FeatureGuard.cs) [NEW]
* 功能隔离（Feature Isolation）工具，防止单一功能抛出的异常导致整个模组或 MelonLoader 生命周期崩溃。
* **日志节流 (Log Throttling)**：防止同一错误反复打日志，控制调试日志膨胀。
* **熔断器 (Circuit Breaker)**：当特定功能失败次数累积时自动仅禁用该功能以根绝掉帧，并在场景切换时重新武装（Rearm）给予重试机会。

### 📂 [Core/DeviceDetector.cs](../../muse%20dash%20test/Core/DeviceDetector.cs) [v0.10.0]
* 启动时通过硬件型号名、GPU 设备名与电池有无自动检测当前运行环境是否为 UMPC（ROG Ally、Steam Deck、Legion Go、AYANEO、GPD 等）的模块。
* 提供 `IsUmpc`、`DetectedModel`、`GpuName` 属性，作为面向低功耗/掌机环境的优化分支点。

### 📂 [Core/ModLogger.cs](../../muse%20dash%20test/Core/ModLogger.cs) [v0.10.0]
* 根据日志级别（`Silent`、`Error`、`Warning`、`Info`、`Verbose`）动态控制日志输出的统一日志器。
* 在 UMPC 环境下为从根本上防止控制台/磁盘 I/O 卡顿，将默认级别降至 `Error`，而 `LogAlways()` 绕过过滤以保证首次启动必备横幅输出。
* **模组的所有日志都只经过此类。** 直接调用 `MelonLogger` 的代码仅在 `ModLogger` 内部。
* v0.10.0 曾有通过 Harmony Prefix 全局拦截 `MelonLogger.Msg/Warning/Error` 的 `MelonLoggerInterceptor`，但 MelonLoader 0.7.3 的 HarmonyX 在对**纯托管方法**做 Detour 的路径（`ManagedMethodPatcher.DetourTo` → `ILHookExtensions.GetCurrentTarget`）上抛出 NRE 崩掉，导致该类的整个 `PatchAll` 中断。IL2CPP 目标补丁走 Il2CppInterop 原生路径故不受影响，唯有瞄准托管方法的这个补丁失败，使得**静音完全没有生效**。于是移除了拦截器，改回在调用处判定。

### 📂 [Core/TouchInput.cs](../../muse%20dash%20test/Core/TouchInput.cs) [NEW]
* 读取触摸屏触点的单一入口。**从新 Input System 的 `Touchscreen.current.touches` 读取。**
* **不用旧版 `UnityEngine.Input` 的原因**：游戏是 Unity 2019.4，该版本的旧版 Input 在 Windows 独立版上无法读取触摸数字化仪。在 ROG Ally 上实测为 `touchSupported=True` 但 `touchCount=0`。**切勿被那个 `True` 欺骗。** 旧路径仅保留作为其他环境的回退。
* **触点标识符为槽位索引（0~9）**：Input System 的 `touchId` 单调递增至无限大，不适合传给游戏。
* **鼠标提升拦截 (`ShouldIgnoreMouse`)**：触控期间 Windows 还会把第一根手指提升为鼠标事件发送，两条路径都收会导致一次触摸被判定两次。在存在触点期间及紧随其后 0.25 秒内忽略鼠标。因提升事件比触控晚一两帧到达，需要此宽限期。
* 每帧仅实际查询一次，之后返回缓存。

### 📂 [Common/ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)
* 用 `nameof` 在编译期验证的 Harmony 补丁目标（`typeof(...)` + `nameof(...)`）直接放在各补丁类中，反射成员查找与读写通用逻辑集中于 `ModReflection`。（旧版 `Core/GameBindings.cs` 原始字符串集合已无使用处，于 v0.17.8 删除。）

---

## 3. 战斗机制、结算判定与控制补丁 (`Patches/`)

### 📂 [Battle/Judge/AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) [NEW]
判断是否达成 All Perfect 并替换结算界面 Full Combo 横幅的补丁。

> 按源文件 600 行规则（[AGENTS.md](../../AGENTS.md)）拆分为三个文件。缓存与 `TaskStageTarget` Hook 在 [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs)，准确率公式在 [AccuracyCalculator.cs](../../muse%20dash%20test/Patches/Battle/Judge/AccuracyCalculator.cs)，结算界面横幅演出与记录保存在 [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs)。
* **`VictoryDataCache`**：保存游戏内状态（`TaskStageTarget`）与分数字体（`Font`）以便在结算界面（Victory）复用的静态缓存。
  * **ALL PERFECT 判定只有 `VictoryDataCache.IsAllPerfect` 一处**（v0.17.3）。胜利横幅、Full Combo 音效静音（`AllPerfectSound`）、自定义记录保存（`TrySaveCustomRecord`）全部调用它，公式放在与游戏无关的 `AccuracyMath.IsAllPerfect`（受单元测试覆盖）中。
  * 判定数由 `ReadJudgeCount` 通过反射读取，读不到则返回 `AccuracyMath.UnreadableJudgeCount`（-1）。**绝不能回退为 0**——若更新导致成员改名，所有 Full Combo 都会被误判为 AP。仅在写入记录时由 `AccuracyMath.CountForRecord` 转为 0。
* **`TaskStageTarget_AddScore_Patch` (Prefix)**：
  * Hook 因处理音符而更新分数的运行时事件（`TaskStageTarget.AddScore`）。
  * 在不阻塞执行线程的情况下将激活的 `TaskStageTarget` 对象引用自动登记到静态缓存。
  * 同时从战斗 HUD 分数组件（`PnlBattle.instance.currentComps.scoreValue`）动态扫描并缓存游戏内主标志性字体 `LuckiestGuy-Regular_150_115` 传给结算横幅。
* **`TaskStageTarget_GetAccuracy_Patch`、`GetTrueAccuracy_Patch` & `GetTrueAccuracyNew_Patch` (Postfix)**：
  * 消除游玩自制谱面时因使用原曲固定分母造成的准确率不匹配。加载谱面时全量扫描普通音符（单按、长条头、沙袋等）、锯齿（齿轮）、红心、蓝色乐符并缓存分母，将游戏内判定累计（`Perfect`、`Great`、`JumpOver`、`EnergyCount`、`MusicCount`）代入公式精确算出实际准确率（乐符数为 `m_MusicCount`，而非计分用 `m_BluePoint`）。
  * 刷新准确率时为便于分析记录，将原版与覆写变量状态写入日志（`[APMod.Debug.Accuracy]`，仅 Verbose）。
* **`TaskStageTarget_IsFullCombo_Patch` (Postfix)**：
  * 在 Full Combo 判断时机捕获 `TaskStageTarget` 实例防止丢失。
* **`PnlVictory2dManager_OnShowVictory_Patch` (Postfix)**：
  * 在曲目结束刚要在屏幕上激活 Full Combo 文本横幅的瞬间（`OnShowVictory`）介入。
  * 通过缓存的 `TaskStageTarget` 对象引用判定是否完全满足 **Great 0、Miss 0、Cool 0、Full Combo、实际准确率 100%** 条件（`isAllPerfect`）。（`IsFullCombo()`·`GetTrueAccuracyNew()` 调用用 `NoInlining` 辅助方法隔离）
  * **达成 All Perfect 时**：停用默认输出的 `"F-U-L-L C-O-M-B-O"` 字母图片，新增 `"CustomAPText"` GameObject 并改为显示金色纯色（`RGBA(1, 0.85, 0, 1)`）带黑色描边与阴影的 **"ALL PERFECT !"** 文本。
* **`EnableAPMod` 开关**：`AddScore`·`IsFullCombo` Hook 及 `OnShowVictory` 中的横幅替换在 `ModConfig.EnableAPMod` 关闭时跳过。而准确率覆写、`GetAccuracy` 中缓存 `ActiveTarget`，以及 `OnShowVictory` 前半段的**关卡结束标记（`HywStageManager.MarkStageEnded`）·自制曲目记录保存（`CustomRecordStore.SaveResult`）**位于 `EnableAPMod` 门控之前，即使关闭开关也能正常工作（战斗 BGM/BGA 不在胜利横幅处切断，而是像原版一样把曲尾播完并在 `End`/`Exit`/`Release` 停止）。

### 📂 [Battle/Result/VictoryLongTitleFixPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryLongTitleFixPatch.cs) [NEW]
* **`PnlVictory_OnVictory_LongTitleFix_Patch`** (`Result/VictoryLongTitleFixPatch.cs`)：若结算界面 `LongSongNameController` 的滚动文本（`m_SimpleName`）父容器处于关闭状态则将其打开。用于修正游戏原版 `Djmax` 结算布局中 `MaskPos` 被保存为未激活导致长标题（宽度 > 484）看不见的资源 bug。
* **`ResultTitleProbe`** (`Diagnostics/ResultTitleProbe.cs`，仅观测，仅在 Verbose 下运行)：在 `PnlVictory.OnVictory` 2.5 秒后单行记录激活中的 `SetSelectedMusicNameTxt` 的文本、激活链及 `m_PreWidth`/`m_LongBound`。

### 📂 [Battle/Judge/AutoPlayPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AutoPlayPatch.cs)
* **`DBSkill_SetAutoPlay_Patch`**：Hook 决定技能自动演奏与否的 `DBSkill.SetAutoPlay` 方法。当 `config.txt` 的 `오토플레이=true` 时强制 `enable = true`；为 `false` 时仅解除梦游少女 凛在关卡开始技能应用期间（由 `SkillManager_Apply_Patch` 标记的 `SkillManager.Apply` 执行范围，同一帧）施加的强制自动演奏，让玩家得以亲自游玩（保留曲目进行中的 `000501`·`84-0` 机制）。在官方曲目问答/自动打击机制谱面（`ChartGimmickOverrideState.IsActive`）中绕过 `config.txt` 设置原样保留 `enable` 值。若 `ModConfig.EnableAutoPlay` 关闭，则在 `Prepare()` 中根本不安装 Hook。
* 解除梦游少女 凛强制自动时会用 `SleepyZzzTint.OnAutoPlaySuppressed()` 做标记，随后生成的角色 zzz（`ParSleepySkill`）会变为红色（[Battle/Scene/SleepyZzzTintPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/SleepyZzzTintPatch.cs)）。
* **`SkillManager_Apply_Patch`**：在 `SkillManager.Apply`（关卡开始时应用角色·精灵技能）的 Prefix/Postfix 中用 `Time.frameCount` 标记执行范围。`timeFromMusicStart` 是直到 `PnlBattle.GameStart` 才重置的全局秒表，不能用于判别开局（见死胡同）。判别规则在 `Core/AutoPlayRules.cs`。
* **`BattleHelper_isAutoSleepy_ManualPlay_Patch`**：`BattleHelper.isAutoSleepy` getter Postfix。若本局解除了梦游少女 凛的强制自动（`SkillManager_Apply_Patch.SuppressedThisBattle`，每局开始重置），则返回 false。游戏调用处有 3 处：`GameMusic.BattleEnd`（为 true 时跳过 `UI/OnShowVictory` → 结算界面无 Full Combo/AP 横幅）、`PnlVictory.SetScore`（隐藏新纪录标记）、`StageBattleComponent.Exit`（跳过任务统计）。规则见 `AutoPlayRules.ResolveIsAutoSleepy`。

### 📂 [Battle/Judge/ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs)
当 `config.txt` 的 `강제퍼펙트=true` 时，将**击中音符的判定**升格为 Perfect 的补丁（在官方问答/自动打击机制谱面中由 `ChartGimmickOverrideState.IsActive` 绕过，预先升格的判定表也会在 `Load` Postfix 中立即还原为原版）。与自动演奏（代打输入）无关，音符输入与时机仍由真人敲击。
* **`StageBattleComponent_InitTimeNodeOrder_ForcePerfect_Patch` (Postfix)**：遍历关卡开始时预先烘焙的时间轴判定表（`StageBattleComponent.m_TimeNodeOrders`），将 `Great(3)`/`Cool(2)` 区间备份到 `TimeNodeOrderBackup` 后预先升格为 `Prefect(4)`（战斗中途开启设置时也会立即升格当前表，中途关闭则立即用备份还原原值）。不触碰 `isPerfectNode`。游戏在长条尾部将该值用作“长条完成”信号，全部开启会导致长条在尾部判定窗第一格就提前结束（2026-10-25）。
* **`GameTouchPlay_TouchResult_ForcePerfect_Patch` (Prefix)**：在刚算出触摸判定后的 `GameTouchPlay.TouchResult(int idx, byte resultCode, uint actionType, TimeNodeOrder tno, bool isSkill, bool isElfinSkill)` 中将 `resultCode` 覆写为 `TaskResult.Prefect` 的运行时安全网。该值会同时流向判定显示（`GameTouchPlay.ShowPlayResult`）、角色动作（`GirlActionController.Attack(actKey, result)`）与统计，因此**游戏内判定显示与记录不会脱节**。
* **升格对象限制**：仅将打击判定 `Cool(2)`、`Great(3)` 升为 `Prefect(4)`。`Miss(1)`（漏击）按原策略保持原版，`None(0)`（未判定）、`JumpOver(5)`（跳过锯齿）、`Fever(6)` 属于不同种类的结果，必须保留原样以维持准确率分母和锯齿/Fever 统计。
* **未击中音符（Miss）不予干涉。** Miss 在画面、体力、记录上全部保持原版。

#### 若要连 Miss 一并处理时的实测记录
在尝试将未击中音符也变成 Perfect 的过程中确认到的事实。相关代码已回退（至提交 `59e92a3`），若日后重新接入可以下方作为起点。

* **路径分支**：击中的音符全部进入 `GameTouchPlay.TouchResult`，未击中的音符全部进入 `BattleEnemyManager.SetPlayResult`。未击中音符**根本不会经过**统计入口（`TaskStageTarget.SetPlayResult`）。
* **结算界面的 MISS 是派生值**。实测中即便 `m_MissResult=0`，结算界面仍显示 MISS 223，与总音符 412 − Perfect 189 = 223 完全吻合。也就是说未被计数器捕获的音符全都会显示为 MISS。
* **Miss 处理顺序**（全部在同一帧）：`TriggerNoteMiss()` → `BattleRoleAttributeComponent.Miss()`（体力不变，负责 MISS 演出） → `Hurt(-30, isAir)`（实际扣血） → `BattleEnemyManager.SetPlayResult(idx, Miss)`。
* **`Hurt` 即使传入 0 也会钳制为至少 1 点伤害**。若要阻止扣血，必须跳过调用本身。
* **并非所有 Miss 都会扣血**：223 次 Miss 中 `Hurt` 仅来了 107 次（推测为 `BattleProperty.missHardTime` 无敌区间）。
* **两个已验证的错误线索**：`GameMissPlay.MissCube` **不是**此路径（3 次 Miss 期间调用 1 次·成立 Miss 0 次）。即使把 `GameGlobal.MISS_NO_CHECK_TICK`（原版 `-5`）推到 `999999`，Miss 依然照常发生。

### 📂 [Battle/Notes/GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)
防止幽灵音符（UID `zzxxyy` 中 `xx=17`，type 4）越接近判定线越消失。骨骼·预制体·UID·type 完全不碰，因此**幽灵特有外观原样保留**。

开关位置有两处。**官方曲目**为 `config.txt` 的 `공식곡에서도 고스트 노트 보이기`（默认 `true`），**自制曲目**为各自 `hwa info.txt` 中写的 `커스텀 곡 고스트 노트 보이기`（未写则遵循全局设置）。由于 `SkeletonData` 在整个进程共享，**覆写前会记住原 Alpha，在关闭的曲目中还原回去。**

> [!TIP]
> 关于 Spine 动画时间轴（`in_nor_44`）Alpha 键重写结构、骨骼+动画复合缓存键、时间轴实测淡出数据及曾失败的 4 条死胡同的详细技术规范，请参考 **[👻 GHOST_NOTE_ALPHA_HOLD.zh-CN.md](../experiments/GHOST_NOTE_ALPHA_HOLD.zh-CN.md)** 专门文档。

### 音符颜色诊断 (`NoteColorDiagnosticsPatch`) — 已移除
曾用于转储生成音符 Spine 槽位 RGBA 与动画时间轴的诊断补丁，已于 2026-08-12（`352c07b`）移除。实测结果与色调调制方法保留在 **[🎨 NOTE_COLOR_TINTING.zh-CN.md](../experiments/NOTE_COLOR_TINTING.zh-CN.md)** 中。该文档中的 C# 示例是不在仓库内的参考代码。

### 📂 [Battle/Judge/ChangeFeverValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ChangeFeverValuePatch.cs)
精准控制 Fever 机制的核心补丁。
* **`AbstractFeverManager_AddFever_Patch`**：拦截角色 Fever 充能（`AbstractFeverManager.AddFever`），根据设置（`InputOverlay.blockFever`）将槽充能量拦截为 0（在官方问答/自动打击机制谱面中由 `ChartGimmickOverrideState.IsActive` 绕过）。

### 📂 [Battle/Input/MouseTouchBridgePatches.cs](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs) [NEW]
在 PC 环境下拦截鼠标点击与触摸屏输入，并实时转换为移动端触控手感注入的核心输入桥接补丁。
* **Hook `StandloneController` 与 `InputManager` 三大输入方法**：
  * `GetButtonDown`：鼠标点击及触摸开始时计算分屏坐标（左右/上下、反转模式），向 `BATTLE_AIR` 或 `BATTLE_GROUND` 注入正规键索引（`0`、`1`）。
  * `GetButton`：按住鼠标左/右键时稳定维持跳跃滞空状态与长条打击。
  * `GetButtonUp`：鼠标松开时在精确时机解除输入。
* **互斥过滤 (Mutual Exclusion)**：
  * 检测到因 PC 默认键位映射导致点击鼠标时同时流入 `BATTLE_GROUND` 信号的冲突，在空中（Air）点击期间用 `result.Clear()` 彻底拦截地面信号，从而根绝起跳后立刻下落的 bug。该 `Clear()` 每次都会清空 `BATTLE_AIR`/`BATTLE_GROUND` 结果并只重填鼠标·触控，因此移动端触控开启期间**键盘·手柄的空中/地面输入会整套关闭**（`BATTLE_FEVER` 保持不变）。
* **支持多点触控与鼠标右键连打**：将鼠标左键（Finger 0）和右键（Finger 1）当作独立触控手指处理，支持高难度长条双押及连打游玩。
* **触摸屏 10 点输入**：触点读取委托给 [`Core/TouchInput.cs`](../../muse%20dash%20test/Core/TouchInput.cs)。在 ROG Ally、Steam Deck 等设备上可用两根手指同时进行空中/地面输入。触控激活期间忽略被提升的鼠标以防双重判定。
* **轨道锁定 (`_touchSlotIsAir`)**：仅在按下的瞬间判定空中/地面并按触点记住。若每帧按当前坐标重算，按住长条时手指越过分割线会导致长条断触。

> [!TIP]
> 关于恢复移动端触控设置与战斗输入管线的详细规范，请参考 **[📱 MOBILE_TOUCH_AND_INPUT_GUIDE.zh-CN.md](../guides/MOBILE_TOUCH_AND_INPUT_GUIDE.zh-CN.md)** 文档。

### 📂 [Battle/Scene/BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs) & [Battle/Scene/BossPatch.DynamicSwap.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs)
* **`Boss_InitBossObject_Patch`**：在自制谱面（`ShouldApplyExperimentChart`）中应用 BMS 第一个 `in` 音符的 Boss 名称·场景，并用 `PrewarmBmsBosses` 预加载后续 `swap:` Boss（旧版静态 `BossRewriteRules` 回退数组已移除）。
* **`Boss_SceneBossChange_Patch`**：游玩自制谱面期间（`!IsDynamicBossSwap`）拦截 `SceneBossChange` 调用（`return false`），避免当前 Boss 因背景场景切换音符而消失，从而保住 Boss。
* **`Boss_Play_Patch`**：游戏中遇到嵌入了 `swap:[Boss名称]:[场景编号]` 关键字的 Boss 动作时，激活 `m_CurBossObject` 与父级 Transform 后演出实时 Boss 角色替换。

### 📂 [Battle/PnlBattleGameStartPatch.cs](../../muse%20dash%20test/Patches/Battle/PnlBattleGameStartPatch.cs)
`PnlBattle.GameStart` Postfix。记录调用日志并将 Discord Presence 更新为“游玩中”。**视频播放不是这个文件，而是由下方 `HwaBattleMediaController` 负责。**

### 📂 [Battle/StageBattleComponentPatch.cs](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs)
* **`StageBattleComponent.GetMusicDataFromStageInfo` / `Load` / `Pause` / `Resume` / `End` / `Exit` / `Release` / `GameRestart`**：负责宿主缺失难度的谱面资源替代（`ResolveHostMap`）、战斗加载时初始化会话·AP·反应老化曲线·`ChartGimmickOverrideState.EvaluateForBattle()` 及强制 Perfect 判定表升格/还原，以及暂停·恢复·结束时的自定义 BGM/BGA 同步。

### 📂 [Battle/Hud/ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs) [v0.12.1]
* **`PnlBattle.MusicProgressInit` 与进度条同步**：游玩自制曲目时不再按宿主原曲长度，而是按实际自制谱面与音源总长度精确同步游戏内进度条（`sldProgress`）。包含 DOTween setter 方法动态回退与时间轴修正。（详见第 9 节。）

### 📂 [Media/HwaBattleMediaController.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.cs), [Media/HwaBattleMediaController.Lifecycle.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.Lifecycle.cs) & [Media/HwaBattleMediaController.Video.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.Video.cs) [NEW]
管理自定义 BGM（流式音频）与 BGA（视频）准备、播放、退役的音频/视频控制器。在 Ready·Go（`PlayReadyGo`，跳过时为 `OnStageStart`）处立即停止并退役菜单自定义流式 BGM（`StopCustomMenuBgm`），之后流式加载战斗 BGM 并在摄像机下方 `VideoBackgroundQuad` 上 `Prepare()` `VideoPlayer`，然后在游戏开始播放音乐的 `FixedOffset` 处开始播放。战斗结束（`End`/`Exit`/`Release`）时停止媒体，流式 BGM 剪辑为避免 FMOD 异步读取器崩溃在 3 秒宽限期（`RetireGraceSeconds`）后销毁，被中断的 `UnityWebRequest` 也会显式 `Abort()`/`Dispose()`。

### 📂 [Media/HwaMenuBgmController.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.cs) & [Media/HwaMenuBgmController.SourceAndMemory.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.SourceAndMemory.cs) [NEW]
* 在选曲及游玩准备界面选择虚拟/自制曲目时，用曲目文件夹中的 OGG 文件异步流式热替换（Hot-swap）并管理背景音乐（BGM）与试听音源的音频控制器。选择哪个 OGG 与战斗 BGM 采用相同规则（`SongAudioFiles`：与配置 txt 同名 → `bgm`/`battle`/`music`/`song` 关键字 → 按名称排序的第一个文件）；切到没有 `.ogg` 的虚拟曲目时会退役之前的自定义试听并允许宿主试听。
* 内置快速滚动跳过、被中断 `UnityWebRequest` 立即 `Abort()`/`Dispose()`、被顶替流式剪辑 3 秒宽限释放机制。

### 📂 [Battle/Hud/InputOverlay.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.cs) [NEW]
（附属文件：[Colors.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Colors.cs)、[Config.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Config.cs)、[ConfigFile.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.ConfigFile.cs)、[Patches.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Patches.cs)、[Render.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Render.cs)）
在游戏内画面角落实时渲染并监听按键输入的叠加层功能。内置保留缺失条目的自愈（Self-healing）配置逻辑。

### 📂 [Battle/Hud/JudgmentBar.cs](../../muse%20dash%20test/Patches/Battle/Hud/JudgmentBar.cs) [NEW]
实时分析游戏打击判定时产生的误差时间，并在判定条 UI 上绘制指示刻度的图形可视化补丁。误差在 `GameTouchPlay.TouchResult` Postfix 中通过 `JudgmentBarRules.ResolveInputTimeSeconds` 优先使用按键输入时刻 `gTouch.tickTime`（当 `!isSkill && !isElfinSkill` 且在 `±0.25s` 以内时，否则回退为 `m_LastMusicTick / 1000`），按 `inputTimeSec − md.tick` 计算。与游戏判定逻辑的对照（时钟相同，读取时机与固定 ±50/±130ms 颜色基准可能不同）见 [JUDGMENT_BAR_TIMING.zh-CN.md](../experiments/JUDGMENT_BAR_TIMING.zh-CN.md)。

---

## 4. 谱面注入与存档保护补丁 (`Patches/Chart/`, `Patches/Save/`)

### 📂 [Chart/DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs)
谱面改造的核心补丁。克隆曲目原版数据后，若曲目文件夹中有 BMS 则用由 BMS 生成的 `ExperimentNoteSpec`，若无则用代码中定义的 `ExperimentNotes` 数组重新构建并覆写谱面。
* **`ApplyExperimentChart()`**：为避免内存污染或列表视图不一致，保持 `DBStageInfo` 的音符列表（`musicList`）引用不变，先 `Clear()` 再重新填入锚点（`[0]`）与新音符，以此方式在原地修改（In-place）。

### 📂 [Chart/DBStageInfoExperimentChart.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.cs) (partial 拆分)
负责长条小节运算、Boss 投射体速度修正、特殊场景切换索引（`IbmsId`）映射等复杂谱面加工逻辑，按职责拆分为以下 partial 文件：
* `DBStageInfoExperimentChart.Bms.cs` —— 将 BMS 音符转换为内部 `ExperimentNoteSpec`
* `DBStageInfoExperimentChart.DtTable.cs` —— 核对各音符系列的 dt 推荐表并选择性自动修正（`dt를 권장 표로 고치기`）
* `DBStageInfoExperimentChart.Resolve.cs` —— 解析 UID·预制体·音效·音符类型
* `DBStageInfoExperimentChart.Sorting.cs` —— 音符排序与 double 状态修正
* `DBStageInfoExperimentChart.Schema.cs` —— 规格/常量/辅助模型
* `DBStageInfoExperimentChart.Diagnostics.cs` —— 音符转储与调试日志

### 📂 [Save/DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs) [NEW]
为防止虚拟曲目/专辑（`1999-` 前缀）游玩数据写入实际游戏本地及云存档文件，在 `DataManager.Save()` 时点安全过滤掉集合数据中虚拟键的精准净化模块。

---

## 5. 菜单 UI 与自定义虚拟专辑补丁 (`Patches/Menu/`, `Patches/Battle/Hud/`)

### 📂 [Menu/Tags/CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs)
在运行时向游戏数据库注册 **“实验用虚拟专辑（UID: 1999-0）”** 的管理器。
* **`RegisterAll()`**：将虚拟专辑标签及自制曲目的虚拟记录注册进数据库排序映射（`dbMusicTag`）。
* **`CleanPurchaseProperties()`** (`Support/CustomTagRegistrySupport.cs`)：为防止克隆出的虚拟对象原样继承原版的 DLC 购买信息，按名称查找 `needPurchase`·`free`·`pay_ids`·`dlc` 并清空。没有的成员静默跳过。游戏 6.7.0 中实际命中的只有专辑（`AlbumsInfo`）的 `needPurchase`·`free`·`pay_ids`。曲目（`MusicInfo`/`MusicExInfo`）上没有这些成员，`dlc` 在三个类型中都不存在（对照 2026-09-28 转储）。但因 `MemberwiseClone()` 可能共享引用，需确认引用分离后再应用。

### 📂 [Menu/Tags/CustomTagPatches.Album.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.Album.cs)
* Hook `GetAlbumInfoByMusicInfo` 等，在请求虚拟曲目的专辑信息时返回预先制作好的自定义专辑元数据（`CustomAlbumInfo`），借此让虚拟专辑中也能正常滚动 UI。
* **本地化 DB 不是按 UID，而是按“行号”询问曲目。** `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(index)`（曲名·艺术家）和 `DBConfigLocalAlbums.GetLocalTitleByIndex(index)`（曲包名）两者都只接收一个索引。因此**参数里没有“这是在问谁”**。
  * 虚拟曲目是宿主的浅克隆体或与其他专辑曲目拥有相同的行号（`BaseDataObject.listIndex`、`MusicInfoWrapper.listIndex`）（过去曾把 `musicIndex` 当成行号，但曲目增至 7 首后分化为 `listIndex=23` vs `musicIndex=10`，经 ISIL 分析予以纠正），若只按“对带着该编号的查询都答复自定义名称”来拦截，**就会连其他曲目的名称查询也一并截胡**，使曲目索引界面上无关的曲目显示成自定义曲名。曲包名侧同理，若只以“正在查看自定义标签期间”作条件，界面上的曲包名全都会变成 `실험 앨범`。
  * 因此借助 [SelectedSongLocalizationScope](../../muse%20dash%20test/Patches/Menu/Tags/SelectedSongLocalizationScope.cs)，**仅在“正在绘制当前选中的这一首曲目”的区间内**作答。打开作用域的位置经实测确认有两处——`PnlStage.ChangeMusic`（包裹整个选中曲目信息面板刷新；此时标题查询早于会话 `SelectedMusicUid` 更新，故在先被调用的 `PnlStage.SetAchievementPercent(MusicInfo)` 中将新曲 UID 收入 `DrawingUid`）与 `SetSelectedMusicNameTxt.Awake`/`OnEnable`。即便 `Enter`/`Exit` 配对破损，作用域也会**在跨帧时自行关闭**（因为一直卡在开启状态会让 bug 原封不动复发）。
  * 在作用域之外进来而被拒绝的查询按调用点各记一次日志。**如果看到该日志却有界面不显示自定义名称，就是提示把绘制该界面的方法加入作用域入口。**
  * 遗留局限（可接受）：如果在切歌的 `ChangeMusic` 内部正好同时绘制了列表单元，仅限那一帧里同一行号的一首曲目可能会显示为自定义名称。按 `index == 1999`（全局专辑索引）进来的曲包名查询因实际专辑没那么多，故无关作用域始终作答。

### 📂 [Menu/Tags/AlbumTagTogglePatch.cs](../../muse%20dash%20test/Patches/Menu/Tags/AlbumTagTogglePatch.cs) [NEW]
检测标签按钮页签 UI 组件（`AlbumTagToggle`）并动态替换自定义标签图标图像的 UI 渲染覆写补丁。
* **`AlbumTagToggle_Init_Patch` (Postfix)**：
  * 通过 Harmony Postfix 稳定拦截游戏内标签页签单元初始化的 `AlbumTagToggle.Init` 时点。
  * 类型安全（Type-Safe）地扫描并检测该组件的 `tagInfo` 属性是否指向我们的虚拟标签 UID（`tag-muse-dash-test`）。
  * 检测命中时，读取 `游戏目录/hwa tag image/tag_icon.png` 并通过 `UnityEngine.ImageConversion.LoadImage` 生成 `Texture2D` 缓存。若该文件不存在，会先将 DLL 内置资源（`muse_dash_test.Resources.tag_icon.png`）释放到该位置。
  * 随后直接覆写该 `AlbumTagToggle` 内部子图标组件属性 `m_IconImg`（RawImage）完成自定义纹理替换。

### 📂 [Battle/Hud/HpMod/HywStageManager.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywStageManager.cs) & [Battle/Hud/HpMod/HywTextStyler.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywTextStyler.cs)
管理战斗体力条 UI 强制改造的类。
* **`CheckForStageAndModify()`**：查找体力条对象（`SldHp` 等），存在即视为进入战斗场景并提取体力条下的 `Text` 组件。若战斗界面（`PnlBattle`）出现后 5 秒内一次也没找到体力条（官方问答机制曲目 Legend 模式），用 `HealthBarSearchGate` 停止该局的搜索。`IsBattleRunning` 是与体力条无关的战斗界面状态，供卡顿测量（`BattleHitchProbe`）也能统计没有体力条的局。
* **`ApplyMadeByHywStyle()`**：将找到的体力文本替换为 `"made in 화영왕"` 文案，并调整字号和颜色。

### 📂 [Battle/Hud/HpMod/ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs) [NEW]
直接 Hook 体力条数值变动时触发的原版 C# 事件（`OnGameStart`、`OnHpRateChange`、`OnHpDeduct`、`OnHpAdd`），立即强制刷新文本和格式的体力条 Hook 补丁。实现了防止日志刷屏的 10 秒冷却限制。

### 📂 [Menu/Stage/SetSelectedMusicNameTxtPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/SetSelectedMusicNameTxtPatch.cs) [NEW]
在选曲 UI 中检测虚拟自制曲目，将标题与艺术家文本 UI 组件（`SetSelectedMusicNameTxt`）的输出文本由原曲名替换为虚拟自制曲目数据的补丁。

### 📂 [Menu/Setting/PnlInputMobilePatch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs) [NEW]
恢复 PC Steam 构建内部被停用的移动端专用触控操作设置窗口（`PnlInputMobile`）并联动设置事件的补丁。
* **`PnlPlaySetting_OnAwake_MobileInput_Patch` (Postfix)**：
  * 点击游戏选项窗口（`PnlPlaySetting`）的“输入设置”按钮时，隐藏默认的 PC 键位设置面板（`m_PnlInputSettingStandlone`）并强制激活移动端专用设置面板（`m_PnlInputSettingMobile`）。仅当 `ModConfig.EnableMobileTouch` 与 `config.txt` 的 `모바일터치조작` **两者均开启**时才这么做，否则原样保留 PC 面板。
* **`PnlInputMobileLifecyclePatches` (Postfix)**：
  * Hook `SetLeftRight`（左右/上下模式）、`SetTouchReverse`（反转）、`SetAutoFever`（手动/自动 Fever）方法，实时检测并记录玩家在 UI 中修改的移动端设置值。

### 📂 [Menu/Setting/PnlPlaySetting_OnEnablePnl_LabelFit_Patch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlPlaySetting_OnEnablePnl_LabelFit_Patch.cs) [NEW]
* **`PnlPlaySetting_OnEnablePnl_LabelFit_Patch` (Postfix)**：修正游玩设置界面左侧分区标签（`TxtNormal`/`TxtAdvanced`）在 16:9 下被裁切到画面外的原版布局。将标签左端移入画面内，右端拓宽至第一行设置前，并将 best fit 最小字号降至 24。设计与实测值见 [HANDOVER_NOTES.zh-CN.md](HANDOVER_NOTES.zh-CN.md) 第 1 节“菜单 UI 布局修正”。

### 📂 [Common/ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)
通过反射与类型转换读取 IL2CPP 中难以直接访问的字段或私有结构体的包装工具。在 Unity 主线程中安全提取运行时对象。

### 📂 [Menu/Music/PnlMusicDiagnostics.cs](../../muse%20dash%20test/Patches/Menu/Music/PnlMusicDiagnostics.cs) [NEW]
* 利用反射安全解码并精准转储内存中 Unity UI 组件字符串字段值的分析与日志采集工具。（附属：`PnlMusicDiagnostics.AudioClip.cs`、`PnlMusicDiagnostics.Extraction.cs`）
* **`ApplyPrepMusicInfo` 与名字不同，也会执行写屏操作** —— 若为虚拟曲目则向准备面板覆写标题，若从面板读不到像样的标题也会向 `PnlStage` 覆写。这两项无论日志级别如何都会执行。
* 其余提取（`ExtractMusicInfo` —— 剪辑·艺术家·关卡设计师、面板成员全量反射、场景 `AudioSource` 查找）仅服务于一行 `LogCompact` 观测，因此**仅在 `LogLevel = "Verbose"` 时**执行。关闭时只读取标题（`ExtractTitle`），若确认当前曲目为原版曲则连这步也跳过。

### 📂 [Menu/Stage/PnlStagePatchHelper.Search.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatchHelper.Search.cs) [NEW]
* 从全局 DB 中查找与输入搜索词（Query）匹配的 `MusicInfo` 并返回高相似度曲目的搜索模块。

---

## 6. 其他诊断与音乐联动辅助补丁

### 📂 [Infrastructure/PatchHealthCheck.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchHealthCheck.cs) [NEW]
* 在模组加载时自检是否存在因游戏版本更新等原因损坏的补丁目标（Hook 失败或方法结构变形），并汇总记录错误与结果的诊断模块。

### 📂 [Menu/Music/MusicButtonCellPatch.cs](../../muse%20dash%20test/Patches/Menu/Music/MusicButtonCellPatch.cs)
介入选曲列表单个曲目单元（`MusicButtonCell`）点击/初始化生命周期，追踪选曲状态并动态注入虚拟曲目文本与封面图的补丁。
* **`MusicButtonCell_OnButtonClicked_Patch`**：
  * **(Prefix)** 在点击曲目单元（`OnButtonClicked`）时将该单元的 `musicInfo.uid` 写入 `CustomPlaySession.Current.LastClickedMusicUid`，并用 `RememberMusicSelection(uid)` 刷新会话选中状态。
  * **(Postfix)** 点击处理后立即以 `[Postfix]` 日志输出 `SelectedMusicUid` 和 `LastClickedMusicUid`，诊断两个 UID 是否同步/过时（Stale）。
* **`MusicButtonCell_UiRefresh_Patch` (Postfix)**：
  * 在 `UiRefresh`（`InitMusicCell` 内部也会调用）时仅对虚拟曲目（`CustomContentIds.IsVirtualSong`）用缓存 manifest（`info.txt`）的标题·艺术家覆写单元内的 `Text` 组件（`SongTitle`/`Artist` 等）。
  * 解码并缓存曲目文件夹的 `cover.png`（`CoverImageManager`）替换单元的 `ImgCover` 精灵，并为便于诊断按每个 UID 记录一次当前封面名 `[CoverDiag]`。
* **[CoverImageManager.cs](../../muse%20dash%20test/Patches/Menu/Music/CoverImageManager.cs)**：将曲目文件夹的 `cover.png` 解码为 `Texture2D`/`Sprite` 并按 UID 进行最多 64 个的 LRU 缓存（超出时销毁最久未使用项的原生资源），对于文件不存在或解码失败的 UID 记录到 `missing` 集合，阻止无谓的重试 I/O。

---

## 7. 自定义游玩记录系统与 UI 联动补丁

### 📂 [Core/CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs) [NEW]
将虚拟曲目各难度的游玩记录保存为本地 JSON 文件并读取的数据管理类。
* **`SaveResult(...)`**：将记录序列化为 `{曲目文件夹名}_{difficulty}.json` 文件持久化保存。
* **`LoadResult(string uid, int difficulty)`**：按 文件夹名键 →（旧版）`{uid}_{difficulty}.json` →（更早期）`{uid}.json` 的顺序查找读取。
* **`ResolveRecordKey(string uid)` [v0.10.2]**：将记录文件的键解析为**曲目文件夹名而非 uid**。因为 `uid`（`1999-N`）是 `hwa` 文件夹按名称排序的**序号**（`HwaResourceManager.PreloadHwaManifest`），添加、删除或重命名曲目文件夹就会整体顺移，从而把别人曲子的记录挂上来。若无法解析文件夹或结果就是 `hwa` 根目录本身（3 个测试槽位全变成同名），则退回 `uid`。
* **谱面指纹比对 [v0.10.2]**：通过 `ChartFingerprint` 确认读出来的记录是否属于**当前该槽位里的谱面**，不是则返回 `null`。不会删除文件。
* 两项机制各自防范不同的事故——**文件夹名键**防止序号顺移导致记录张冠李戴，**谱面指纹**防止同一文件夹内只替换了 BMS 时残留旧记录。JSON 中会一并写入 `chartFingerprint` 和 `songFolder`。
* **解析结果缓存**：为了不在每次面板刷新时都重新打开解析同一个文件，按**文件路径**保存在 `FileStampCache` 中（不是按 uid——uid 是序号会顺移）。保存的只是解析结果，路径解析与谱面指纹比对每次都会重做。`SaveResult` 写入后会立刻使该路径失效。`기록 로드 성공` 日志**仅在实际读取了文件时**才会输出，因此重新选择同一首曲目时没有这一行是正常的。

### 📂 [Core/FileStampCache.cs](../../muse%20dash%20test/Core/FileStampCache.cs)
按路径保存读取文件加工后的结果，只要文件大小与修改时间不变就不再重读的小型缓存。不使用文件夹监听或过期时间，因此在游戏外修改或删除文件会在下次查询时反映出来。不依赖游戏，由逻辑测试（`FileStampCacheTests`）验证。
* 以相同大小与相同修改时间重写的文件仅靠属性无法区分（FAT 系列修改时间分辨率为 2 秒）。直接写文件的一方请调用 `Invalidate`。

### 📂 [Core/ChartFingerprint.cs](../../muse%20dash%20test/Core/ChartFingerprint.cs) [v0.10.2]
用 BMS 文件内容 SHA-256 的前 16 位十六进制字符识别“当前该槽位的谱面”。没有 BMS 的槽位为 `none`。
* **为什么需要**：记录文件键为 `{uid}_{难度}`，而这个 uid 是 `hwa` 文件夹按名称排序的**序号**（`HwaResourceManager.PreloadHwaManifest`）。因为谱面内容和文件夹名都没有与记录绑定，只要替换文件夹内的 BMS 或增删曲目文件夹导致序号顺移，**旧谱面的记录就会原封不动挂到别的谱面上**。（2026-08-20 实测：319 音符谱面的 FC/AP 记录显示成了 43 音符新谱面的最佳记录。）
* 由于选曲/准备面板每次会话会重复读取记录数十次（实测 86 次），按路径·大小·修改时间缓存。
* 若指纹计算失败（`null`）则跳过判定放行。因为相比之下，因临时读取失败而把好好的记录藏起来更糟糕。

### 📂 [Menu/Stage/CustomRecordUiPatchHelper.cs](../../muse%20dash%20test/Patches/Menu/Stage/CustomRecordUiPatchHelper.cs) [NEW]
负责将虚拟曲目游玩数据（准确率、分数、最大连击、Full Combo 等）绑定到游戏内各 UI 面板的专用助手。
* **`ApplyCustomRecordToPnlStage`**：更新选曲界面的成就达成百分比标签，若无记录则彻底隐藏该区域使显示整洁。
* **`ApplyCustomRecordToPnlPreparation`**：刷新选曲等待界面的达成度数值，仅当存在游玩履历时才启用**最佳记录详情按钮（`btnDownloadReport`）**。
* **`ApplyCustomRecordToPnlRecord`**：向弹窗详情卡片注入最大连击、累计通关次数（`record.playCount`，最少为 1）、准确率等，没有记录的条目显示连字符（`-`）。

### 📂 [Menu/Stage/PnlReportCardPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlReportCardPatch.cs) [NEW]
在加载游玩最佳记录报告卡片（`PnlReportCard`）时全面防止因查询原版存档数据引发的 NullReferenceException 崩溃，并直接注入元数据的 Harmony 补丁。
* **`RefreshBestRecord` (Prefix)**：
  - 全面拦截游戏原方法执行（`return false`）以防止强退。
  - 将虚拟曲目文件夹的 `info.txt` 清单、`cover.png` 封面图与游玩记录 JSON 映射，绘制专辑封面、标题、艺术家、最高分、连击、FC 丝带。
  - **难度星级与等级联动**：仅激活所选难度标记（`starObjs`）并注入等级数字（`starTxtValues`）。
  - **停用评级图片**：关掉评级图片 `imgS` 对象，以突出记录数据而非不完整的评级。
  - **详细分析日志**：在元数据查询或组件缺失时记录详细警告日志（`[PnlReportCard.RefreshBestRecord.Debug]`）以便排查原因。

### 📂 UI 补丁 Hook 群
* **[PnlStagePatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatch.cs)**：在选曲列表切换与难度 UI 刷新时立即覆写成就达成率。
* **[PnlPreparationPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlPreparationPatch.cs)**：曲目准备面板激活时初始化最佳记录按钮联动状态，并施放延迟协程应对帧延迟。
* **[PnlRecordPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlRecordPatch.cs)**：记录弹窗激活时注入详细统计（分数、准确率等）。

---

## 8. 补丁安装器与健康检查 (`Patches/Infrastructure/`)

### 📂 [Infrastructure/PatchInstaller.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchInstaller.cs) [v0.12.1]
替代 MelonLoader 默认自动补丁（`PatchAll`），手动校验并筛选应用模组全部 Harmony 补丁的类。
* **预 JIT 编译校验 (`TryFindUncompilablePatchMethod`)**：提前检测因游戏更新导致字段或方法消失、从而引发运行时 JIT 错误（`MissingMethodException`）的补丁，仅安全隔离（`skipped`）该补丁类，防止整个游戏崩溃。
* **多重补丁部分应用 (`ApplySurvivingMethodPatches`)**：当一个补丁类内有多个目标方法、且部分方法因游戏更新被修改或删除时，仅对仍然存在的正常目标单独应用 `Prefix`/`Postfix`/`Transpiler`/`Finalizer` 以保住其余功能。同时支持动态目标（`TargetMethods`/`TargetMethod`）与静态特性目标。

### 📂 [Infrastructure/PatchHealthCheck.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchHealthCheck.cs) [v0.12.1]
在游戏加载时全面检查所有补丁目标类及方法实际可绑定与否的健康诊断器。
* **`InspectPatchClassTargets`**：统计各补丁类正常解析的目标数与缺失目标列表。
* **`TryResolveDynamicTargets`**：对使用 `TargetMethod` 或 `TargetMethods` 的运行时动态目标补丁，也通过反射安全提取实际目标 `MethodBase` 列表以检验有效性。

---

## 9. 外部集成与进度条控制

### 📂 [Integration/DiscordPresenceManager.cs](../../muse%20dash%20test/Integration/DiscordPresenceManager.cs) [v0.12.1]
拦截游戏内置 `Il2Cpp.DiscordManager`，将当前选中曲目与游戏内游玩状态实时反映到 Discord 个人资料（Rich Presence）。
* **JIT 边界隔离 (`[MethodImpl(MethodImplOptions.NoInlining)]`)**：将调用部分离为 NoInlining 辅助方法（`TryInvokeSetUpdateActivity`、`IsDiscordManagerInstanceAvailable`、`TryReadSongDetailsFromDb`），即使游戏更新改变了 Discord SDK 或内部方法签名，上层 `try-catch` 也能 100% 吸收异常。
* **事件驱动更新**：不每帧轮询，仅在选曲（`UpdateForSelection`）、进入战斗（`UpdateForPlaying`）、战斗结束时发送事件。

### 📂 [Battle/Hud/ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs) [v0.12.1]
游玩自制曲目时，不再按宿主原曲长度，而是按实际自制谱面与音源长度精确同步游戏内进度条（Slider）。
* **Setter 方法动态回退 (`PnlBattle_MusicProgressSetter_Patch`)**：为应对 `PnlBattle.MusicProgressInit` 内部编译器生成的 DOTween DOSetter 方法（`_MusicProgressInit_b__48_1`）编号因游戏更新而变化，固定名称查找失败时会动态检索 `_MusicProgressInit_b__*` 模式与 `void(float)` 签名并绑定。
* **JIT 隔离**：对 `ReadChartDurationFromStageInfo`、`TryReadStageBattleElapsed` 应用 `NoInlining`，防止 Il2Cpp 绑定变更时发生运行时崩溃。

---

## 10. 资源管理器与运行时会话

### 📂 [Media/HwaResourceManager.cs](../../muse%20dash%20test/Patches/Media/HwaResourceManager.cs) [v0.12.0~v0.12.1]
扫描 `hwa/` 根文件夹内的曲目目录、映射为虚拟曲目 UID（`1999-N`）并统筹管理清单（`info.txt`）与多难度 BMS 谱面套件（`BmsChartSet`）的核心管理器。
* **多难度谱面 (`BmsChartSet`)**：解析 `info.txt` 中的 `난이도N bms: <文件名>` 设置为各难度槽位加载独立谱面，未指定的槽位回退到默认谱面。
* **BMS 文件监听 (`Watcher`)**：检测后台文件变更并加入热重载队列，在稳定延迟后实时重载谱面。
* **全量缓存回收 (`ClearCaches`)**：一并清理清单、BMS 谱面、虚拟曲目列表以及 `CoverImageManager` 纹理与 `ChartFingerprint` 哈希缓存，防止内存泄漏。

### 📂 [Core/CustomPlaySession.cs](../../muse%20dash%20test/Core/CustomPlaySession.cs)
保存当前选中或正在游玩曲目的会话状态（选中曲目 UID、是否应用实验谱面、原曲信息、分难度谱面等）的单例会话容器。
* `ShouldApplyExperimentChart`：担任判断当前曲目是否为自制曲目的单一入口关口。

### 📂 [Core/ModConfig.cs](../../muse%20dash%20test/Core/ModConfig.cs)
与 `UserData/MelonPreferences.cfg` 联动，管理 16 项 `Enable*` 功能开关（含 `EnableAgingCurve`·`EnableQuizDiagnostics`）、`EnableVerboseLog`·`ForceChristmas` 以及诊断日志级别（`LogLevel`）。

---

## 11. 文档与源码同步状态

本文档与模组的实际架构保持持续同步。

* 当前文档完整反映了体力条 UI 模块（`HywHpTextMod`）、背景视频/BGM（`HwaBattleMediaController`）、虚拟专辑系统（`CustomTagRegistry`）、自动演奏/Fever 控制、All Perfect 判定与横幅（`AllPerfectJudgePatch`、`VictoryBannerPatch`）、存档数据净化（`DataManager_Save_Patch`）以及自定义记录保存与 UI 联动模块（`CustomRecordStore`、`CustomRecordUiPatchHelper`、`PnlReportCardPatch`）。
* **v0.12.0~v0.12.1 最新新增反映**：
  * 补丁安装及 JIT 预诊断模块 (`PatchInstaller.cs`, `PatchHealthCheck.cs`)
  * Discord Rich Presence 集成及 JIT 隔离 (`DiscordPresenceManager.cs`)
  * 进度条 setter 方法动态回退及时间轴同步 (`ProgressBarPatch.cs`)
  * 多难度 BMS 谱面及资源生命周期管理 (`HwaResourceManager.cs`)
  * 全局会话及功能开关模块 (`CustomPlaySession.cs`, `ModConfig.cs`)
* **独立子项目**：不依赖游戏的纯逻辑单元测试拆分在 `muse dash test.LogicTests/`，离线静态签名转储器拆分在 `SignatureDumper/SignatureDumper.cs` + `SignatureFormatter.cs`。
* **全部文件列表以下方第 12 节为准。** 上述第 2~10 节仅详细介绍主要文件，其余文件按每行一条列于第 12 节。新建 `.cs` 文件时请在第 12 节补充一行。CI（`Logic Tests`）会用 `tools/check-code-reference.ps1` 检查所有源码文件名（按 `.cs` 文件）是否均出现在 `CODE_REFERENCE.md` 中（正向及 §12 反向），并同时检查 `README.md`·`AGENTS.md`·`CHANGELOG.md`·`docs/**/*.md` 的相对 Markdown 链接完整性，若有遗漏或损坏就会失败（2026-11-25 第 9 次审查：161 个源码文件中有 73 个不在本文档中）。

---

## 12. 全部文件地图

第 2~10 节未单独介绍的文件的单行职责说明。路径以 `muse dash test/` 为基准。详细设计意图见各文件头部注释与 [HANDOVER_NOTES.zh-CN.md](HANDOVER_NOTES.zh-CN.md)。

### `Bms/` — 谱面解析（不依赖游戏，逻辑测试对象）
| 文件 | 职责 |
| --- | --- |
| `BmsParser.Lexer.cs` | BMS 按行分词（注释行判定、头部/通道分离）。`BmsParser` 的 partial |
| `BmsModels.cs` | 解析器结果模型（音符·BPM 变更·小节长度）及同一 Tick 变更的应用顺序 |
| `BmsWavParser.cs` | 从 `#WAV` 定义读取 `uid`·`dt`。直接去掉 `\` 与 `/` 两种文件夹前缀（CHECKLIST 第 1 节），Boss 投射体速度 2·3 uid → 速度 1 映射 |
| `BmsPrefabNames.cs` | `uid` → 官方音符预制体名称（含沙袋·锯齿·锤子·骑士例外，不依赖游戏） |
| `BmsDtTable.cs` | 按音符系列划分的 dt 推荐表与容差范围（含 5 号场景投射体专用值，HANDOVER_NOTES 第 1 节） |
| `BmsGimmickNotes.cs` | 45 种官方机制·问答音符（`0005xx`~`0011xx`）注册表、前缀判别及官方机制谱面 `config.txt` 绕过判定规则（不依赖游戏） |
| `BmsFileNames.cs` | BMS 文件名判定（排除临时文件、难度后缀等） |
| `BmsHostMaps.cs` | 宿主曲目缺少难度时决定代为加载的谱面资源难度（防止 `0-4`·`0-0` Master NRE） |
| `BmsChartSet.cs` · `BmsNoteMatcher.cs` · `BmsBossSwapPlanner.cs` | 分难度谱面集与重载合并、音符 uid 匹配、Boss 替换规划 |

### `Core/` — 共用基础
| 文件 | 职责 |
| --- | --- |
| `ModInfo.cs` | 模组版本号的单一来源（`MelonInfo`·程序集版本读取，随 `CHANGELOG.md` 同步递增） |
| `ModLogMessageHandler.cs` | 插值字符串日志处理器。级别关闭时不构造字符串 |
| `LogFormatRules.cs` | 曲目标记（`「标题」 (uid, 文件夹)`）、难度·时长·启用选项等 Info 日志可读性格式化器（不依赖游戏） |
| `GameVersionCheck.cs` | 与已验证版本（6.7.0）·`GameAssembly.dll` 大小指纹·MelonLoader 版本（0.7.3）对比并输出一行更新警告 |
| `AtomicFile.cs` | 先写临时文件再重命名覆写的安全保存（记录·设置·标志） |
| `RecordArchive.cs` | 将谱面变更槽位的旧记录归档至 `record/archive/{文件}.{指纹}.json` 的规则（改回时还原） |
| `TextFileDecoder.cs` | 按 BOM → 严格 UTF-8 → CP949 → Shift-JIS 顺序判别读取 BMS·`info.txt`（防范记事本 ANSI 保存） |
| `EmbeddedResource.cs` | 将嵌入程序集的资源（标签图标）提取到游戏文件夹（防短读） |
| `SafeAccess.cs` | 诊断·防御性查询的异常吞并 + Verbose 原因记录 |
| `AccuracyMath.cs` | 自制曲目准确率公式与 ALL PERFECT 判定（`IsAllPerfect`: FC+Great0+Miss0+Cool0+100%，`UnreadableJudgeCount` = -1）（不依赖游戏） |
| `AgingCurveAnalyzer.cs` · `AgingCurveModels.cs` | 游玩时分析打击误差·方差（UR）·后半程耐力·高密度处理能力并产出身体年龄与诊断书的趣味模式引擎及快照/报告模型（不依赖游戏） |
| `AutoPlayRules.cs` | `DBSkill.SetAutoPlay` 最终值规则（官方机制谱面优先 → `config.txt` 自动演奏 → 解除技能应用范围内的梦游少女 凛开启请求）与同帧范围判定（不依赖游戏） |
| `GimmickDiagGate.cs` | 机制谱面方法调用诊断日志门控（纯逻辑）。判别前的行最多暂存 200 行，若为机制谱面则输出，普通曲目则丢弃，机制局结束后的结算界面调用也会保留。`ForceAll`（设置 `EnableQuizDiagnostics`）时在所有曲目立即输出。逻辑测试对象。 |
| `ForcePerfectRules.cs` | 强制 Perfect 升格目标判定（`Cool`/`Great`）与 `m_TimeNodeOrders` 原版备份·还原状态（`TimeNodeOrderBackup`，不依赖游戏） |
| `JudgmentBarRules.cs` | 判定条输入时刻决定规则（`ResolveInputTimeSeconds`: 排除技能/精灵自动打击及 0.25s 回退，不依赖游戏） |
| `PlayRecordMerge.cs` | 合并旧记录与新的一局的规则（分离最佳记录与达成徽章） |
| `CustomRecordStore.Serialization.cs` | 自制记录 JSON 序列化与谱面指纹字段 |
| `MusicDecimalText.cs` | 将游戏 `Decimal.ToString()` 结果与区域设置无关地转回 double |
| `HiddenUnlockText.cs` | 隐藏解锁数据 → 选曲界面单行文案规则 |
| `SaveSelectionRules.cs` | 存档“最后选择”若为模组专用标签·专辑·曲目则换成原版值的规则 |
| `OfflineSandboxRules.cs` | `OFFLINE_SANDBOX.txt` 标志解析（`TryParseFlagText`）、拦截 URL 判别及离线紫色错误 Toast 抑制判别（`ShouldSuppressErrorToast`，不依赖游戏） |
| `TagRefreshRules.cs` | 是否拦截 `RefreshStageDisplayMusics` 原版逻辑：1999 始终拦截，-1（当前标签）仅当当前标签为 1999 时拦截 |
| `UnlockAllMasterGuard.cs` | 捕获用于展示而强制的 `IsUnlockAllMaster` 原值并在保存时还原 |
| `HealthBarFinder.cs` | 战斗体力条对象查找（候选名 + 缓存） |
| `HealthBarSearchGate.cs` | 体力条搜索中断门控（纯逻辑）。战斗界面出现后 5 秒内一次也没找到体力条的局（官方问答机制曲 Legend 模式等）停止 `HywStageManager` 的体力条搜索，避免全场景 `GameObject.Find` 重复卡顿。曾找到过的一局继续搜索。逻辑测试对象。 |
| `CustomContentIds.cs` · `CustomPlaySession.cs` · `SongAudioFiles.cs` · `GameBgmSource.cs` | 虚拟 uid 规则、当前曲目会话、曲目文件夹音源选择、游戏 BGM 源引用（不按名字查找） |
| `FrameRateSyncRules.cs` | 帧率锁定设置 ↔ 游戏图形设置值转换规则（无限制 `-1`、`vsync_sets` `"True"`/`"False"`、游戏画面选项 60·120·240·无限制）。不依赖游戏，逻辑测试对象 |
| `BgaSyncRules.cs` | 从 Sixtar Gate 旧版模组（`sxtg2` `BGABGMSyncHook`）移植的 BGA-BGM 同步规则（硬跳转 `>0.5s`、软同步 `±2%`/`±5%`、滞回 `0.05s`/`0.01s`、仅循环不足 25% 的短视频）。不依赖游戏，逻辑测试对象 |
| `CustomQuizQuestionParser.cs` | 2025 愚人节问答战斗（`84-0` 宿主）激活判定及自定义题目文件（`questions.txt`/`quiz.txt`）解析器（不依赖游戏） |

### `Patches/` 文件夹与命名规则
Harmony 补丁全部按功能放在 `Patches/` 下。仅记录日志（不改变游戏行为）的补丁不放进功能文件夹，而是集中到 `Diagnostics/`。

| 文件夹 | 存放内容 |
| --- | --- |
| `Infrastructure/` | 补丁安装器·健康检查（所有补丁的必经之路） |
| `Common/` | IL2CPP 包装器·反射通用工具 |
| `Chart/` | 自定义谱面数据注入（`DBStageInfo`、实验谱面、HitPoints） |
| `Battle/` | 战斗生命周期（`StageBattleComponentPatch.cs`）及下级 `Scene/`（场景·Boss·事件）、`Judge/`（判定·准确率·AP）、`Input/`（鼠标·触控）、`Notes/`（音符动画）、`Hud/`（进度条·判定条·按键叠加层·体力）、`Result/`（结算界面） |
| `Media/` | 自定义 BGM·BGA·菜单试听与曲目资源加载 |
| `Menu/` | 菜单界面：`Home/`（主界面·更新提示）、`Stage/`（选曲·准备·记录·排行）、`Music/`（曲目单元·封面·标题）、`Tags/`（虚拟专辑·标签）、`Setting/` |
| `Save/` · `Sandbox/` · `Skin/` | 存档防污染、离线沙盒、Spine 自定义皮肤 |
| `Diagnostics/` | 仅观测·日志专用补丁及诊断工具 |

补丁类名只使用两种格式：

* **挂载单一目标的类**（类上标 `[HarmonyPatch(typeof(T), nameof(T.M))]`）：`T_M_Patch`。若同一方法也被其他类挂载或名字看不出职责，则为 `T_M_职责_Patch`（如 `GameTouchPlay_TouchResult_JudgmentBar_Patch`、`PnlStage_RefreshDiffUI_HiddenGuide_Patch`）。
* **按方法挂载多个目标的功能集合**（方法上标 `[HarmonyPatch]`）：`功能Patches`（如 `MouseTouchBridgePatches`、`OfflineNetworkSandboxPatches`、`CustomTagPatches`）。

包含功能逻辑的类（如 `KeysoundProbe`、`HiddenUnlockGuide`）不直接挂载补丁特性，而是由遵循上述规则的补丁类去调用其方法。特性省略 `HarmonyLib.` 前缀直接写为 `[HarmonyPatch]`，所有文件均置于 `namespace muse_dash_test` 内。（但作为现有 `Diagnostics/` 及部分旧版补丁文件的向后兼容例外，`OffsetHookPatches.cs`、`DiscordManagerDebugPatches.cs`、`PnlVictoryLoggingPatch.cs`、`PnlRankLoggingPatch.cs`、`PnlMenuDebugPatch.cs`、`MouseTouchBridgePatches.cs`、`PnlInputMobilePatch.cs` 等按现行原样保留原有命名空间与职责布局。）

### `Patches/Infrastructure/` · `Patches/Common/`
| 文件 | 职责 |
| --- | --- |
| `Infrastructure/PatchHealthCheck.Targets.cs` | 健康检查目标计算（合并类与方法特性） |
| `Common/Il2CppWrapperBase.cs` | 通过反射包装 IL2CPP 对象的包装器基类（成员缓存） |
| `Common/AlbumsInfoWrapper.cs` · `Common/MusicInfoWrapper.cs` | `DBConfigAlbums.AlbumsInfo` 及 `MusicInfo` 包装器（`listIndex`·难度·遮罩访问） |

### `Patches/Chart/`
| 文件 | 职责 |
| --- | --- |
| `DBStageInfoExperimentChart.DtTable.cs` | 将音符 dt 与推荐表比对·修正（`dt를 권장 표로 고치기`） |
| `ExperimentHitPointInstaller.cs` · `ExperimentHitPointInstaller.Candidates.cs` | 安装实验谱面中缺失的 HitPoints 预制体及候选查找 |

### `Patches/Battle/`
| 文件 | 职责 |
| --- | --- |
| `Scene/BossPatch.DynamicSwap.cs` | Boss 动态替换及重新激活被关闭的 Boss 对象 |
| `Scene/SleepyZzzTintPatch.cs` | 在解除梦游少女 凛强制自动演奏的局中将角色预制体子对象 `ParSleepySkill`（zzz）粒子起始颜色改为红色（`SleepyZzzTint`：标记在 `SkillManager.Apply` 初始化，上色搭便车挂在 `SkinInjectPatches` 现有的 `SpineActionController.Init`/`OnControllerStart` Postfix 上） |
| `Scene/FoolQuizPatch.cs` | `FoolQaActManager.IsSelectFoolQaActSong` 扩展（虚拟 `84-0` 宿主）、`BattleQuestionData.InitData` 自定义题目注入及官方问答/自动打击机制谱面 `config.txt` 绕过状态（`ChartGimmickOverrideState`） |
| `Scene/ChristmasFestivalPatch.cs` | 强制圣诞演出（曲目 `info.txt`·`ForceChristmas`） |
| `Scene/NoteIdentityGuardPatch.cs` | 场景背景替换期间保护音符不变形（`StageBattleComponent`·`GameMusicScene` 的 `IsIgnoreCurrentNoteChecking`） |
| `Scene/GameMusicSceneInitPatch.cs` | 扩展自制曲目 `InitTimer` 总时长及 `InitSceneEvents` 诊断 |
| `Scene/GameMusicScenePatch.cs` · `GameMusicScenePreLoadEnemyPatch.cs` · `GameMusicSceneRunPatch.cs` | 场景加载·音符池·场景槽位观测（诊断） |
| `Scene/SceneFlowPatch.cs` | `SceneChangeController.ChangeScene`/`ChangeNote` 流程观测日志 |
| `Scene/SceneDiagnosticLogger.cs` · `ScenePatchHelpers.cs` | 场景诊断日志集合、场景补丁共用助手 |
| `Judge/AllPerfectSound.cs` | AP 时静音 Full Combo 音效（`AudioSource.PlayOneShot` 全局 Hook、按剪辑缓存判定） |
| `Judge/AccuracyCalculator.cs` | 准确率计算入口（调用 `AccuracyMath`） |
| `Notes/NoteAnimationSyncPatch.cs` | 修正延迟生成 Spine 音符的飞行动画时刻（`PlayByKey("in")`） |
| `Hud/InputOverlay.Colors.cs` · `InputOverlay.ConfigFile.cs` · `InputOverlay.Config.cs` · `InputOverlay.Patches.cs` · `InputOverlay.Render.cs` | 按键叠加层颜色纹理、`config.txt` 写入·标准化、读取·热重载、输入 Hook、绘制 |
| `Result/VictoryBannerPatch.cs` | 结算界面 ALL PERFECT 金色横幅注入（`PnlVictory2dManager.OnShowVictory`）与结算界面流程守卫 |
| `Result/AgingCurveSession.cs` · `AgingCurveOverlay.cs` · `AgingCurvePatches.cs` | 反应老化曲线诊断趣味模式打击样本采集、结算界面诊断书卡片渲染、`TouchResult`/`PnlVictory` Hook |

### `Patches/Media/`
| 文件 | 职责 |
| --- | --- |
| `AudioManager_PlayBgm_Patch.cs` | 防御游戏在选曲·准备界面切断或替换自定义菜单 BGM |
| `AudioSource_SetClip_Patch.cs` | 监听·拦截向游戏 BGM 源赋 `clip`，判定选曲上下文 |
| `BattleStartSyncPatch.cs` | 将自定义 BGM/BGA 注入延后到 Ready·Go 之后、播放在 `FixedOffset` 时点 |
| `HwaBattleMediaController.Video.cs` | 准备 BGA 视频四边形·`VideoPlayer`（共享材质） |
| `HwaMenuBgmController.SourceAndMemory.cs` | 查找菜单试听源并对被顶替流式剪辑执行宽限释放 |
| `HwaManifest.cs` · `HwaManifestLoader.cs` | 曲目 `info.txt` 模型与解析器 |
| `HwaResourceManager.Bms.cs` · `HwaResourceManager.Watcher.cs` | 谱面加载、BMS 文件实时监听（防抖·重试·监听出错时全量重载） |
| `HwaSyncManager.cs` | 战斗中进度条每帧同步（滑块缓存：Unity 存活检查 + 1 秒复检，未找到时 0.5 秒重试冷却）与 BGA 视频漂移速度微调·Seek |

### `Patches/Menu/`
| 文件 | 职责 |
| --- | --- |
| `Home/PnlMenuBgmStopPatch.cs` | 退出到主菜单时停止自定义菜单 BGM |
| `Home/DisableUpdateNoticePatch.cs` | 拦截版本检查·更新提示弹窗（模组免检通道，参见 HANDOVER_NOTES.zh-CN.md） |
| `Setting/FrameRateLockPatches.cs` | 垂直同步·目标帧率锁定（默认开启垂直同步·120fps，`EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`）。在游戏修改数值的 `GraphicSettings.SetFps`（启动·图形设置）与 `FrameRateLimiter.Start`（60fps 上限）之后及每次场景加载时重新覆写 |
| `Setting/FrameRateGameSync.cs` | 帧率锁定设置与游戏图形设置界面同步（v0.18.0）。启动时通过 `MainManager.InitGraphic` Prefix 将模组值写入 `DataHelper.fps`·`vsync_sets`，并在 `GraphicSettingSelect.OnFpsChange`·`PnlGraphicSetting.OnFpsChanged`/`OnVSyncSettingChanged` 后将游戏值保存并应用到 `MelonPreferences.cfg` |
| `Stage/HiddenUnlockGuide.cs` · `HiddenUnlockGuide.Placement.cs` | 隐藏解锁条件单行显示与布局（遮罩·画布顺序，CHECKLIST 第 1 节） |
| `Stage/PnlPreparationPatch.cs` · `PnlRecordPatch.cs` · `PnlStagePatch.cs` | 曲目准备（`OnEnable`·下载最佳记录）·记录（`RefreshRecord`）·选曲界面 Hook |
| `Stage/PnlStagePatchHelper.cs` · `PnlStagePatchHelper.TextDebug.cs` | 选曲界面标签标题·搜索·诊断助手及直接读取当前曲目 UID（仅当会话值为空时） |
| `Stage/RankCellTop10Patch.cs` | 隐藏排行榜第 11 名及以下单元（显示 Top 10） |
| `Music/MusicStageCellPatch.cs` · `CoverImageManager.cs` | 将曲目圆盘单元封面替换为曲目文件夹 `cover.png`，封面缓存 |
| `Music/MusicButtonAreaTitlePatch.cs` · `PnlMusicOverride.cs` | 覆写曲目标题·艺术家·设计师文本 |
| `Music/PnlMusicTagPatch.cs` | 曲目标签列表（`PnlMusicTag.RefreshScrollViewItem`）刷新 Hook |
| `Music/PnlMusicDiagnostics.AudioClip.cs` · `PnlMusicDiagnostics.Extraction.cs` | 试听剪辑诊断与当前曲目提取 |
| `Tags/CustomTagPatches.cs` · `Tags/CustomTagPatches.Localization.cs` | 自定义标签注册入口·`RefreshStageDisplayMusics` 保护 Hook 及虚拟曲目 `MusicInfo.GetLocal` 标题·作曲家应答 |
| `Tags/SelectedSongLocalizationScope.cs` | 用于标题查询判定的“正在绘制的曲目”作用域 |
| `Tags/Support/CustomTagRegistrySupport.cs` · `Tags/Support/CustomTagRegistryDebug.cs` | 虚拟专辑·虚拟曲目克隆·注入助手及克隆后的 `MusicExInfo` 字段枚举（仅 Verbose） |

### `Patches/Save/` · `Patches/Sandbox/`
| 文件 | 职责 |
| --- | --- |
| `Save/SaveSelectionGuard.cs` | 在 `DataManager.Save` 前后将存档“最后选择”临时换成原版值再还原 |
| `Sandbox/OfflineCustomSandbox.cs` | 通过 `OFFLINE_SANDBOX.txt` 开启/关闭离线沙盒（允许 DLC·购买时间·绕过验证） |
| `Sandbox/OfflineNetworkSandboxPatches.cs` | 沙盒期间从根源拦截外部服务器请求（`Private_SendRequest` · `WebUtils.SendToUrl` · `ThinkingDataAnalyticsManager.InitSDK` · `GameAccountSystem.StartWebSocket`）·本地排行榜·离线紫色错误弹窗（`ShowText.ShowInfo*`）（Steam 初始化以 Goldberg Emulator 为前提） |

### `Patches/Diagnostics/` — 仅观测·日志专用
| 文件 | 职责 |
| --- | --- |
| `OffsetHookPatches.cs` | 自定义曲目偏移·延迟注入 |
| `GlobalOffsetDiagnostics.cs` | 场景切换时记录一次全局偏移值（Verbose） |
| `HwaChartDiagnostics.cs` | WAV 映射样本·Boss 替换候选（仅 Verbose） |
| `BattleHitchProbe.cs` | 在一局结束时单行汇总战斗中超过 50ms 的帧卡顿次数·最大值·曲目时刻以及该帧是否伴随 .NET/游戏（Il2Cpp）GC（无卡顿则不输出，不改变行为） |
| `KeysoundProbe.cs` · `KeysoundProbe.Report.cs` | 按键音遗漏观测测量、F8 转储·战斗汇总（不改变行为） |
| `CollabEndTimeDumpPatches.cs` | 联动 DLC 到期日诊断转储（Verbose） |
| `DiscordManagerDebugPatches.cs` | 拦截游戏 DiscordManager 状态更新，返回主界面时设为 "In Menu" |
| `PnlVictoryLoggingPatch.cs` | 结算界面生命周期观测日志 |
| `PnlMenuDebugPatch.cs` | 进入主菜单时追踪 BGM 状态（仅 Verbose 时 Hook） |
| `PnlRankLoggingPatch.cs` | 观测排行榜面板调用（仅 Verbose 时 Hook） |
| `QuizDiagnosticsPatches.cs` · `QuizDiagnosticsPatches.Formatting.cs` | `84-0` 问答·问号战斗（`FoolQaActManager` · `BattleQuestion` · `FoolHandler`）方法调用诊断日志及格式化助手。Hook 始终安装（目标全为 non-virtual），仅在机制谱面（问答·问号·自动打击，由 `ChartGimmickOverrideState.EvaluateForBattle` 判别）中经 `GimmickDiagLog` 记入 Info。开启 `EnableQuizDiagnostics` 时在所有曲目中均记录。 |
| `GimmickDiagLog.cs` | 将 `GimmickDiagGate` 连接到 `ModLogger` 的出口。`ChartGimmickOverrideState` 通知判别结果（`Decide`）与局结束（`OnBattleEnded`），若为机制谱面则留下一行 `[GimmickDiag] 기믹 차트(…) — 기믹 메서드 호출 로그를 자동으로 기록합니다`。`DBSkill_SetAutoPlay_Patch` 也向此处记录自动打击机制的 `SetAutoPlay` 调用。 |

### `Patches/Skin/` · 其他
| 文件 | 职责 |
| --- | --- |
| `CustomSkinInjector.cs` · `CustomSkinInjector.Lifecycle.cs` | 皮肤套件文件夹解析、复制原材质生成并缓存运行时图集·`SkeletonDataAsset`（着色器损坏时自动重建）及资源释放 |
| `NoteSkinInjector.cs` · `NoteSkinRules.cs` | 圣诞曲目音符皮肤注入及其规则（倍率·名称）。文件变动替换后的旧资源可能仍在被对象池音符使用，故在场景切换（`ResetSceneCache`）时释放 |
| `SkinFolderRules.cs` | 按皮肤种类划分的文件夹规则·角色定位（`main`/`ghost`）·缓存键·损坏着色器判别（`IsBrokenShaderName`） |
| `SkinInjectPatches.cs` | `SpineActionController.Init`/`OnControllerStart` Postfix 角色·音符皮肤注入（`InjectHelper`） |
| `SpineActionContract.cs` · `SkinNameProbePatch.cs` | 预制体动作契约书转储、皮肤名称诊断（Verbose） |
| `Properties/AssemblyInfo.cs` | 程序集版本（`ModInfo.AssemblyVersion`） |
