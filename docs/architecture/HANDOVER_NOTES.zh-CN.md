[한국어](HANDOVER_NOTES.md) · [English](HANDOVER_NOTES.en.md) · [日本語](HANDOVER_NOTES.ja.md) · [简体中文](HANDOVER_NOTES.zh-CN.md)

> 本文档为韩语原版的翻译。

# 交接详细笔记 (Handover Notes)

> 本文档是为了防止根目录 [AGENTS.md](../../AGENTS.md) 受系统提示词容量限制而被截断，从中拆出保存的 **详细设计意图 · 实测记录 · 死胡同 (Dead Ends)** 档案。  
> 修改或调试相关领域（标题/本地化、音符速度/dt、皮肤、BGM/BGA 同步、存档保护、进度条、按键音测量、补丁隔离等）前，请务必先确认对应条目。

---

## 近期发布及主要实测记录

- **最后更新**：2026-12-10 v0.17.46（修正游玩设置界面“일반 설정”（常规设置）/“고급 설정”（高级设置）标签在 16:9 下被裁切到画面外的原版布局，游戏内实机确认。见下方第 1 节“菜单 UI 布局修正”）
- **此前更新**：2026-12-09 v0.17.27~v0.17.41 发布（第 37~51 次全面审查共 15 次：高频 Hook `catch` 改为 `ModLogger.ErrorOnce`/`WarningOnce`、修复 `TextNormalizer` 正则超时 bug、运行时日志级别切换、存档清理阶段隔离、BMS 音符稳定排序等。Release·`SignatureDumper` 构建零警告，325 项逻辑测试通过。未进行游戏内实机确认）
- **再之前**：2026-12-08 v0.17.25 发布（官方问答/自动打击机制谱面绕过 `config.txt` + 第 36 次全面审查：完成机制/强制 Perfect/梦游少女 凛交互 bug、音符皮肤 VRAM 泄漏、10 处 `NoInlining` 隔离、瓶颈及工具/文档同步，Release·`SignatureDumper` 构建零警告，305 项逻辑测试通过）。
- **紧邻之前**：2026-12-07 v0.17.24（屏蔽离线错误弹窗·梦游少女 凛开局解除强制自动演奏，304 项逻辑测试） · 2026-12-06 v0.17.14~v0.17.23（第 26~35 次全面审查，303 项逻辑测试） · 2026-12-05 v0.17.13（第 25 次全面审查，302 项逻辑测试）。
- 更早历史（v0.14.1~v0.17.8，第 1~23 次审查）请参考 [CHANGELOG.md](../../CHANGELOG.md)、[AUDIT_2026-11-14.zh-CN.md](AUDIT_2026-11-14.zh-CN.md)、`git log --oneline`、`gh release list`。

> **2026-11-27 补充（已纳入 v0.17.0）**：刚进入选曲界面时明明是 ALL 标签列表却显示 0 首曲目的原因，正是本模组的 `MusicTagManager_RefreshStageDisplayMusics_Patch`。为了防止 1999 NRE，连 `-1`（游戏会替换为 `m_DbMusicTag.m_CurSelectedTagIndex` 来用的“当前标签”标志，ISIL）也一并拦截，导致 `StageRefreshDBDisplayMusics` 与 `SelectAllTagAndJumpToAssginIndex` 的列表刷新全被忽略（2026-06-06 `d9288c2` 引入，未记录理由）。现在仅在当前标签为 1999 时才拦截 `-1`（`Core/TagRefreshRules.cs`，4 项逻辑测试）。实测与实机验证通过代理桥接（`H:\source\repos\muse dash agent bridge`，`stage.tags`）完成：修改前 `-1` → 无变化，`1` → 803 首；修改后进入即显示 803 首、自定义标签选中 16 首、保持自定义标签重进亦为 0 错误。

> **2026-11-21 补充**：关闭 `MelonPreferences.cfg` 中的 `EnableCustomTag`（默认 true）后，`CustomTagPatches.MusicTagManager_InitAlbumTagInfo_Patch.Postfix` 会跳过 `CustomTagRegistry.RegisterAll`，选曲界面就不会生成“实验模式”标签、虚拟专辑与曲目（实机：标签消失，呈现原版选曲界面）。`EnableCustomChart` 无法关闭标签（标签补丁无开关门控且已实机确认）。关闭离线沙盒（`OFFLINE_SANDBOX.txt`）后部分曲目会弹出购买提示，且有一次在 `SteamApps.BIsDlcInstalled` 中出现了 44 次 `Steamworks is not initialized`（无 Steam 直接启动，原因未确定）。仅拿掉模组 DLL 的原版在启动时会被“请求更新”弹窗挡住看不到选曲（已确认 = `VersionHelper.<ShowUpdateConfirmPopup>b__12_0` 的 `OpenURL` 后接 `Application.Quit`，ISIL 确认）。模组的免检通道依靠 `DisableUpdateNoticePatch` 拦截 `CheckVersion`、`CheckNeedUpdate`、`CheckUpdateStateAndShowConfirm`、`ShowUpdateTip`、`ShowUpdateConfirmPopup`，早已覆盖整条路径（其余 `HandleVersionInfo` 等因整体替换了 `CheckVersion` 而不会被调用）。移除模组后的回滚验证（2026-11-21，一次性）：将只链接 `DisableUpdateNoticePatch.cs` 并带最小 `ModLogger` 桩的小型模组代替主模组放入 `Mods` 运行 → 成功抵达选曲（`PnlStage.PlayMusic` 15 次），无 `RefreshStageDisplayMusics(1999)` NRE。日志中的 1 条 NRE 是启动时的 `IAPHelper.CheckSelectedSkin`（`StartupCheckDlc`），属于与模组无关的原版侧问题。验证所用存档已经由 `SaveSelectionGuard` 清理过，故并非污染存档复现。小型模组仅用于测试，未放入仓库（若再次需要按此法制作即可）。

---

## 1. 设计意图 (Design Rationale)

### 虚拟曲目·标题本地化与文本归一化
- 虚拟曲目是官方 `MusicInfo` 的浅克隆体。如果在 `MemberwiseClone()` 后与原版共享 `BaseDataObject.m_MaskValue` 引用，修改虚拟曲目遮罩可能会污染原曲，因此在克隆后立即为 `AlbumsInfo` 和 `MusicInfo` 均分配新的 `Dictionary<string, Il2CppSystem.Object>` 加以隔离（`CustomTagRegistrySupport`）。由于标题是通过游戏先按 `m_MusicExInfo.m_AlbumIndex` 选定专辑本地化表、再查询 `BaseDataObject.listIndex` 行的双层查询决定的，因此在 `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex` 中仅当 `MusicInfoWrapper.listIndex` 相同且处于选中曲目作用域内时才以自定义标题作答。判定曲目优先使用 `SelectedSongLocalizationScope.DrawingUid`（`ChangeMusic` 内 `SetAchievementPercent` 中预先收到的新曲）。会话中的选中曲目比查询更晚刷新。
- 外部 BMS 谱面元数据（`#TITLE`、`#ARTIST`）或用户编写的 `info.txt` 中因编码转换或笔误导致的英文缩写异常空格拆分（`you'  re`、`don ' t`、`it ’ s`、`I ` m` 等），在解析阶段（`BmsParser`、`HwaManifestLoader`）由 `TextNormalizer.NormalizeEnglishContractions` 自动纠正。确保游戏内选曲、结算报告、Discord RPC 等全局 UI 均显示标准缩写（`you're`、`don't`、`it's`、`I'm`）。

### 音符速度 · dt · 分难度谱面 · 场景替换
- 音符速度由 uid `yy` 的速度位决定。速度 2·3 的 uid 会将预制体后缀（`_2`/`_3`，游戏中仅存在该名称）、`speed`、地面/空中全部对齐该 uid。dt 默认原样使用 WAV 的 `_dt`（推荐：普通音符 1.48 / 1.28 / 1.18，长条 1.47 / 1.26 / 1.10，Boss 投射物 0.8 / 0.76 / 0.6）（[NOTE_SPEED_DT.zh-CN.md](../experiments/NOTE_SPEED_DT.zh-CN.md)、[HOLD_BAR_LENGTH_DT.zh-CN.md](../experiments/HOLD_BAR_LENGTH_DT.zh-CN.md)）。仅当曲目 `info.txt` 中存在 `dt를 권장 표로 고치기 = 활성화` 时才用 `BmsDtTable` 推荐表覆写（`ApplyDtTable`，沙袋与 Boss 锯齿除外）；关闭时仅对超出容差范围（普通速度 1 = 1.48、速度 2 = 1.18~1.38、速度 3 = 0.98~1.28，其余系列仅看推荐值）的值发出警告（显式写为 `비활성화` 的曲目也会在预览日志中列出若开启本会被修正的音符）。**仅 5 号场景投射物 2·3（`0507yy`·`0508yy`）为 1.07 / 1.03 / 0.83**（飞行动画 `in_boss_2_31/28/24` 比其他场景 `23/20/17` 更长，速度 1 实机确认 2026-11-11，`BmsDtTable.Scene05ProjectileDt`）（[DT_RECOMMENDED_TABLE.zh-CN.md](../guides/DT_RECOMMENDED_TABLE.zh-CN.md)，2026-10-25 补充并实机确认）。长条 dt 不同的原因在于游戏绘制长条长度使用的不是 dt，而是速度档位的固定时长（44 / 38 / 33 帧）。全系列已于 2026-10-25 实机敲定。
- 分难度谱面通过 `info.txt` 的 `난이도N bms` 指定并存入 `BmsChartSet`。未指定的难度使用默认谱面。游戏的难度值有两个：`DBBattleStage.selectedDifficulty`（`m_MapDifficulty`）在准备战斗场景时由 `GetNoteJsonName(out)` 填充，因此仅在战斗中可信（`ResolveBattleDifficulty`）；而菜单读取 `DBMusicTag.selectedDiffTglIndex`（`ResolveSelectedDifficulty`）。`TryGetCachedHwaBmsChart` 之所以不提供无难度参数的重载，是因为一旦漏传就会静默用到其他难度的谱面。由于游戏会先加载宿主的 `<曲目>_map<N>`，宿主缺失的难度会在 `GetMusicDataFromStageInfo` Prefix 中改为仅替换成存在 `m_StageMapName` 的难度。宿主谱面只是框架而难度编号保持不变，因此谱面与记录都遵循所选难度（[CUSTOM_CHART_GUIDE.zh-CN.md](../guides/CUSTOM_CHART_GUIDE.zh-CN.md)）。
- 自定义乐符与红心基于 `NoteDataMananger.GetNoteByUid` 的官方行构建。直接克隆普通音符会被统计为打击判定。
- 场景背景替换通过将 `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)` 与 `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` 补丁为返回 `true`，阻止 `LoadMusicData` 覆写音符身份（`noteData`/`configData.note_uid`），同时仅登记背景列表（`curSceneChangeType`）（保持 `musicList` 不被修改，[SCENE_BACKGROUND_SWAP.zh-CN.md](../experiments/SCENE_BACKGROUND_SWAP.zh-CN.md)）。
- 刚掉帧后晚于 `showTick` 生成的 Spine 音符，因引擎的 `FixSpineAnim` 只提前了 `Animator` 却漏掉了 `SkeletonAnimation` 而落后于右侧，故在 `SpineActionController.PlayByKey`（"in"）中用 `currentAnimationTime = timeFromMusicStart - showTick` 立即修正（`NoteAnimationSyncPatch.cs`）。

### 准确率 · ALL PERFECT · 强制 Perfect
- 自制曲目准确率由 `AccuracyCalculator` 覆写：(PERFECT + GREAT/2 + 穿过锯齿 + 红心 `m_EnergyCount` + 乐符 `m_MusicCount`) / 总数。
- ALL PERFECT 判定统一归于 `VictoryDataCache.IsAllPerfect` 一处（胜利横幅、FC 音效静音 `AllPerfectSound`、自制记录保存共用，公式 `AccuracyMath.IsAllPerfect` —— FC + Great 0 + Miss 0 + Cool 0 + 实际准确率 `GetTrueAccuracyNew() >= 0.99999f`）。`IsFullCombo()`/`GetTrueAccuracyNew()` 用 `NoInlining` 辅助函数隔离，判定数通过反射（`ReadJudgeCount`）读取，**读不到时返回 -1**（`AccuracyMath.UnreadableJudgeCount`）。若让 `ModReflection.GetInt` 默认返回 0，成员改名的更新当天所有 Full Combo 都会被读成 Great 0·Miss 0 而判定为 AP（第 17 次审查引入，第 18 次修复）。仅在写入记录时才用 `CountForRecord` 转为 0。
- 强制 Perfect 仅将判定表（`m_TimeNodeOrders`）的 `result` 从 Great/Cool 升格为 Prefect（战斗中途关闭设置时会用 `TimeNodeOrderBackup` 还原原值），不触碰 `isPerfectNode`。游戏将该值用作“精确时刻”标记，在长条尾部，`LongPressController.OnControllerHit` → `TouchEndResult` 会在标有 `isPerfectNode`/`isRight` 的格子结束长条。游戏自身的 Perfect 类技能也是同样方式（`BlackSkill` 仅通过 `BattleProperty.hitRangeAddValue` 扩大范围并在建格前由 `TimeNodeOrderFactory.RangeFixed` 生效，`RampageSkill` 等也只在 `TouchResult` 中修改结果值）。
- **自动演奏 · 梦游少女 凛 · 官方机制谱面绕过**：`DBSkill.SetAutoPlay` 在 `config.txt` 的 `오토플레이=false` 时，仅解除梦游少女 凛在关卡开始技能应用期间（`SkillManager.Apply` 执行范围内，同一帧）施加的强制自动演奏，曲目进行中的机制自动演奏予以保留。此外，当官方曲目谱面包含问号/问答（`84-0`·`001101`·`001102`）或自动打击（`000501`·`000502`）机制时，`ChartGimmickOverrideState.EvaluateForBattle()` 会激活并绕过 `config.txt` 的自动演奏、强制 Perfect、禁止 Fever 充能设置（在 `StageBattleComponent.Load` Postfix 中预先升格的 `m_TimeNodeOrders` 也会立即还原原版）；自制曲目不应用官方机制强制绕过，遵循对应曲目文件夹逻辑。
- **离线沙盒错误弹窗拦截**：`OfflineNetworkSandboxPatches` 在 `ShowText.ShowInfo`/`ShowInfoForChineseS`/`Show` 中通过 `OfflineSandboxRules.ShouldSuppressErrorToast` 从根源拦截离线沙盒屏蔽（`-1`）、未知错误、公告栏/网络错误的紫色 Toast 横幅。

### 自定义 Spine 皮肤（角色 · 音符）
- 自定义 Spine 皮肤（角色·音符）采用**皮肤文件坐标为原版的 ½、模组按原版 `scale` × 2 读取**的配对方式。游戏原版角色和音符均为 0.005，角色注入器固定为 0.01，音符为 `NoteSkinRules.RuntimeScale`。这是因为玩家将原版 `.skel` 导入 Spine 的工作流中坐标会变为 ½。
- 皮肤文件夹按种类划分：角色 `skin test/character/{套件}/`，音符 `skin test/note/{原骨骼名称}/`（`SkinFolderRules`；新位置没有时读取旧布局 `skin test/{套件}/` 并按套件记录一次日志）。
- 玩家从 Spine 导出的皮肤源文件位于 `H:\유튜브 곡 모음\음악원본 저작권 O\뮤즈대쉬\내 커스텀 스킨\`（如 `char_1_rampage.atlas/.json/.png`）。“我改好皮肤了帮忙放进去”意思就是从这里覆盖复制到 `H:\muse dash hwa\skin test\character\{套件}\`（音符为 `note\{骨骼}\`），不要全盘搜索。
- 音符套件按原版 `SkeletonDataAsset` 名称（`0411_road_SkeletonData` → `0411_road`）匹配，只要预制体 `actionData` 调用的动画缺少哪怕一个，就会跳过该音符（[CUSTOM_SKIN_GUIDE.zh-CN.md](../guides/CUSTOM_SKIN_GUIDE.zh-CN.md)）。
- 音符皮肤**仅在圣诞曲目中**套用：由 `ChristmasFestival.ShouldApplyNoteSkinForCurrentSong` 判定（与背景/Boss 判定 `ShouldForceForCurrentSong` 相同，但不看 config.txt `공식곡에서도 크리스마스 적용하기`——该选项只改官方曲 5 号场景背景/Boss 且不碰 `isChristmas`，2026-11-13 实机确认）（依据 info.txt `크리스마스 … = 활성화`/`true` 或 `ForceChristmas`），为避免每次音符 `Init` 都调用而复用缓存 2 秒。
- 皮肤图集复制原版骨骼的图集材质（`PrimaryMaterial`）并仅替换纹理（`CustomSkinInjector.BuildAsset` 的 `materialPropertySource`，角色·音符通用）。双押分身（`*_ghost(Clone)`）将与本体相同的纹理用专用着色器材质（`char_*_ghost_Material`、`_ColorR/G/B`·`_Alpha`·`_Distortion`）绘制成半透明天蓝色，因此角色缓存键拆分为 `套件|角色定位`（`SkinFolderRules.CharacterRole`：`main`/`ghost`）。此外在东方黑（`Bad Apple!!`）中 `TouhouLogic.ReplaceBadApple` 会覆写 `*_touhou_black` 材质（`PeroPeroGames/BadApple`，分身为 `Unlit/Ghost`），因此 `ResolveEffectiveMaterial` 会同时读取 `ska.CustomMaterialOverride` 与 `SkeletonRendererCustomMaterials.customMaterialOverrides`（`!overrideDisabled`，防范 `SetParent` 期间 `OnDisable()` 清空字典）并拆分为变体缓存键（`SkinFolderRules.CharacterCacheKey`）。若读不到原材质则回退至 `Spine/Skeleton` 着色器。
- 当皮肤文件变更而新建音符皮肤资源时，不会立即销毁旧资源，而是在场景切换（`NoteSkinInjector.ResetSceneCache`）时用 `CustomSkinInjector.DestroyRuntimeAsset` 连同下级资源一并释放（因为音符会被对象池复用，同一场战斗中还会继续用旧资源材质绘制）。
- 角色皮肤对所有曲目生效，可通过 `save custom key/config.txt` [8] `캐릭터 커스텀 스킨=0/1` 一键关闭（`InputOverlay.enableCharacterSkin`，统一在 `InjectHelper.TryInject` 一处执行；玩家比起分套件条目更希望一行开关；由于游戏对象名与套件名不同，角色↔套件映射表 `TargetToBaseName` 留在代码中，音符名称相同则无需映射表）。

### BGM · BGA · 进度条 · 菜单试听 · 按键音测量
- 战斗自定义 BGM/BGA 注入（`StartBattleMediaInjection`）不在 `StageBattleComponent.Load`，而是在 **Ready·Go 之后立即开始（`PnlReadyToggle.PlayReadyGo` Postfix；跳过 Ready·Go 设置时为 `PnlReadyToggle.OnStageStart` Postfix）**（`BattleStartSyncPatch.cs`），音频剪辑不在注入时 `Play()`，而是在游戏开始播放音乐的 `StageBattleComponent.FixedOffset` Postfix 中播放。游戏会在 `Load` 约 6.5 秒后于 `FixedOffset` 中将 BGM 源的 `timeSamples` Seek 到 `getMusicOffset`（= `(delay + 游戏时钟 − offset) / 剪辑长度 × 采样数`）并解除静音。若在 `Load` 后立即注入并播放，音乐会比游戏开始早跑数秒，导致开局瞬间听到错位声音随后才重新同步（2026-11-16 实机确认）。`FixedOffset` 在立即开始路径中会内联 `FixedMusicOffset`，因此只 Hook `FixedMusicOffset` 不会被调用（两者都 Hook）。作为 `PlayReadyGo` 和 `OnStageStart` 均未被调用的战斗的安全网，`FixedOffset` Postfix 也会启动注入，若加载结束较晚则在 `gameMusicStarted` 中 Seek 到 `delay + 游戏时钟 − offset` 位置并立即播放。
- 战斗进度条（`ProgressBarPatch`）按与游戏相同的公式绘制：**游戏时钟（`timeFromMusicStart`，Stopwatch） ÷ 自定义音频长度**（仅无音源时用谱面末尾 + 2 秒）。游戏结束流程（`GameMusic.BattleEnd` ISIL，2026-11-21）：在最后判定时刻（`lastTnoTime`）启动 `BattleEnd`，胜利横幅（`UI/OnShowVictory`）安排在 `bgm.clip.length − 约 3 秒`，`End` 则在 `timeFromMusicStart >= bgm.clip.length` 的瞬间预约。因此使用同一时钟与分母时，会在 `End` 瞬间精确达到 100%。由于游戏补间（`PnlBattle._MusicProgressInit_b__48_1`）按宿主曲长走，故将 setter 值改写为此比例，并由 `HwaSyncManager` **每帧**写入同一数值（0.1 秒间隔在宿主补间结束后看起来像阶梯）。音乐开始前游戏时钟可能残留上一局的值，因此仅在 `gameMusicStarted`（`FixedOffset`）之后使用，基准长度也不在 `StopMedia` 而仅在下一局的 `ResetState` 中清除。出现胜利横幅时不停止自定义 BGM/BGA，而是像原版一样把曲尾播完，停止交由 `End`/`Exit`/`Release` Postfix 负责（玩家决定）。2026-11-21 实机确认“现在很自然”。ALL PERFECT 时不响 `sfx_full_combo` 是 `AllPerfectSound` 刻意静音的结果，玩家选择保留（切勿误判为 bug）。
- BGA 视频（`video.mp4`，`HwaBattleMediaController.Video.cs` → `HwaSyncManager`）在 Ready·Go 时仅执行 `Prepare()`，待游戏音乐开始（`gameMusicStarted`）后 BGM 实际跑起来时，**从 `bgm.time` 位置（偏差超过 1ms 时 Seek）**开始播放（`videoStartedAtMusic`；在此之前 `ResumeMedia` 也不会播放）。以 `bgm.time` 而非游戏时钟作基准，是因为视频是按曲目音频同一时间轴制作的（il vento d'oro：视频 301.48 秒，音源 301.49 秒）。每 0.1 秒测一次漂移，偏差超过 15ms 时按误差比例（增益 1.2）最多调整 `playbackSpeed` ±15% 追赶，仅在超过 0.5 秒时才 Seek（Seek/开始后等待 2 秒，暂停恢复时还原 `playbackSpeed=1f` + `NotifyResume()` 0.5 秒冷却）。视频音频**默认关闭**（`None`），仅当 config.txt `시네마소리=true` 时才以 `Direct` 输出（在 Prepare 时决定，从下一首生效）。2026-11-21 时玩家曾为了靠视频声音判断同步而选择开启，但 2026-12-12 放入幽灵列车 BGA 后指出“BGM 和 BGA 同时出声”问题，于是推翻了默认设置。该 mp4 中的音频虽与 `music.ogg` 是同一首歌，经互相关测量却慢了 51ms（视频 157.06 秒，音源 164.03 秒），即使视频完美对齐 `bgm.time`，这 51ms 听起来也像回声。BGA 四边形排序为 `Default` 层序号 -22：游戏里没有 `Background` 排序层（只有天空用的 `Bg`），过去的 `Background`/-17 会静默变成 `Default`/-17，盖住宠物（所有精灵 -20）和角色阴影（-21）（2026-12-12 UnityInfoBridge 实测，宠物 `GameScene/GirlLayer/ElfinPoint/elfin_*`，摄像机 `Camera_2D` 正交 z=-10，四边形世界坐标 z=15）。-22 正好在场景 1~12 背景（`gamescene_NN_assets_all` 静态分析，Default 最大 -27）和 Fever 背景（`char_common_battle`，-23 以下）之上。代价是 12 号场景 `s12_light_near`（-20）会盖到 BGA 上方（序号 0 前景装饰原本就在上方）。2026-11-21 实机：平时误差平均 5~6ms，最大约 20ms，由 `[Sync.BGA]` 30 秒汇总行确认（该汇总行自 2026-11-23 起为 Verbose；重测同步时请将 LogLevel 设为 Verbose）。
- 按键音遗漏测量（`KeysoundProbe`，仅观测）在游戏按键音路径 `ShowAttackEffect → AttacksController.PlayOneShot(按种类单一音源，若播放中则 Stop) → AudioManager.PlayOneShot(无缓存时输出 "not cache!" 后同步加载) → AudioSource.PlayOneShot(AllPerfectSound Hook)` 的每一步统计失败。仅当出现可疑事件（同帧不同打击音、未到达 Unity·被模组 Hook 拦截·播放后立即停止、有打击演出却未调用按键音）时每场战斗打印一行 Info，单条记录为 Verbose，战斗中按 **F8** 可转储最近 16 条按键音及音频状态。误报排除：沙袋（`noteData.type == 8`，游戏在 `MultHitEnemyController` 中发声）、空攻击音（`char_common_empty_*` 被长条起手音盖住的成对情况）、同帧相同按键音、`AudioSource.PlayOneShot` Hook 从未被调用过的运行中的“未到达”。2026-11-21 20 分钟实机：实际播放失败 0 次，耳朵能听出的候选仅有双押时不同打击音（`sfx_mezzo_1`↔`3`）在同一帧重叠的 6 次（游戏按种类单一音源的设计，原版亦然）。按玩家决定，按键音遗漏和“卸载模组后原版回到最后选择”的副作用保持原样，仅保留测量。
- 菜单试听（`HwaMenuBgmController`）与战斗 BGM 一样以流式（`streamAudio = true`）读取，被顶替下来的剪辑仅在 `RetireGraceSeconds`（3 秒）之后才 `Destroy`（宽限期后再单独清扫一次）。立即销毁会导致 FMOD 流播放器崩溃，全量解码则会卡死主线程。`BGM 주입 완료` 行的 `getContent=…ms` 即为主线程阻塞时间，怀疑卡顿时先看这个值。

### 帧率锁定 · 诊断日志默认关闭 (2026-12-10) · 游戏设置界面同步 (2026-12-12, v0.18.0)
- 游戏设置界面同步（`FrameRateGameSync.cs`，规则 `Core/FrameRateSyncRules.cs`）：v0.17.62 仅覆写实际数值，导致游戏“画面调整”里显示 60 FPS 而实际却以 120 运行的错位（玩家截图）。现在改为**启动时以 cfg 为准，运行时以游戏画面为准**。① 在 `MainManager.InitGraphic` Prefix 中将 cfg 值写入游戏存储：帧率 = `DataHelper.fps`（= `DataManager["GameConfig"]["Fps"]`，“无限制”为 `-1`），垂直同步 = `Singleton<ConfigManager>.instance` 的 `vsync_sets`（字符串 `"True"`/`"False"`；缺失或错误时游戏视为关闭）。`InitGraphic` 会读取这两项并调用 `SetFps`，设置界面（`PnlGraphicSetting.Awake`·`GraphicSettingSelect.OnInit`）也会显示该值。② 在 `GraphicSettingSelect.OnFpsChange`（画面调整帧率选择：`SetFps` → 保存 `DataHelper.fps` → `DataHelper.Save` 顺序）、`PnlGraphicSetting.OnFpsChanged`（保存 GameConfig Fps 后调用 `SetFps(fps, false)` — 游戏代码关闭垂直同步调用）、`PnlGraphicSetting.OnVSyncSettingChanged`（索引 0 = 开启，保存 `vsync_sets` 后调用 `SetFps`）Postfix 中读取游戏数值，用 `ModConfig.SetFrameRateLock` 保存到 cfg（仅当变化时 `SaveToFile`，1 行 Info）并立即生效。游戏画面帧率选项为 `[60, 120, 240, -1]`（`PnlGraphicSetting.m_FpsArray`，ISIL 中只能看到 `InitializeArray`，故在 `global-metadata.dat` 中搜索整数序列确认；`GraphicSettingSelect.m_Fps` 推测同大小）。注册表 `GameConfig_h…` 中的 `Fps` 是与画面不同的旧副本（-1），切勿用于核查。2026-12-12 运行游戏（临时 Verbose）确认启动同步日志、199 个补丁目标正常、0 错误；设置界面显示与画面改值保存至 cfg 未在屏幕上目视核对。
- 垂直同步·目标帧率锁定（`FrameRateLockPatches.cs`，默认开启垂直同步·120fps，应玩家要求）。据 ISIL，游戏写入该值的地方只有两处：`GraphicSettings.SetFps(int fps, bool vsnyc)`（`vSyncCount = vsync ? 1 : 0`，`targetFrameRate = fps`；调用处 `MainManager.InitGraphic`·`PnlGraphicSetting.OnFpsChanged`/`OnVSyncSettingChanged`·`GraphicSettingSelect.OnFpsChange`）与 `FrameRateLimiter.Start`（目标 ≤ 0 或 > 60 时设为 60）。两者均在 Postfix 中重新覆写设置值并在场景加载时检查（相同时不写）。由于 Unity 在 `vSyncCount > 0` 时会忽略 `targetFrameRate`，开启垂直同步后的实际帧率是**显示器刷新率**。游戏图形设置界面的显示会停留在玩家所选数值，而实际值会立刻被还原。2026-12-10 运行游戏确认补丁安装（应用 122 个、167 个目标正常）·0 错误，但未在画面上确认实际帧数。因工作 PC 显示器为 100Hz（3440×1440，`Win32_VideoController`），开启垂直同步的实际帧率为 100fps，玩家决定保持此状态而非 120fps（关闭垂直同步·可能撕裂）（2026-12-10）。游戏“画面调整”中的帧率·垂直同步显示保持游戏已保存的值，模组不会改动它。
- `[HitchProbe]`（战斗卡顿汇总）·`[KeysoundProbe]`（按键音遗漏汇总·`F8` 转储）·Discord 结束行于 2026-12-10 应玩家要求改为仅限 Verbose。`KeysoundProbe` 推翻了此前“常驻保持测量”的决定，两处补丁都加上了 `Prepare() => Verbose`，平时连每次按键音触发的 Hook 开销都没有。关闭前最后一次实测（2026-12-10）：卡顿为战斗开始 0.0s 时的两次 200~270ms（游戏 GC·加载）和曲中的 1~3 次 50~70ms，伴随模组操作 0 次。按键音“疑似遗漏”全部是同帧不同打击音（游戏按种类单一音源在 `Stop` 后播放的结构所致），模组无可修正之处。

### 菜单 UI 布局修正
- 游玩设置界面分区标签裁切（`PnlPlaySetting_OnEnablePnl_LabelFit_Patch`，2026-12-10 实测）：原版预制体让 `AreaNormalSetting`/`AreaAdvancedSetting` 比面板（1920 宽画布、全拉伸）向左突出 90（`offsetMin.x = -90`），标签 `TxtNormal`/`TxtAdvanced` 则以分区左端为基准绘制在 7.3~222.3（锚点 (0,1)、轴心靠右、右对齐、best fit 36~42）。在 16:9 下标签前 83 在画面外，所以短英文 "General" 能显示，韩文 "일반 설정"/"고급 설정" 第一个字却被切掉。这不是模组 bug 而是原版布局问题。修正在 `OnEnablePnl` Postfix 中把标签左边挪进画面内（90+10），右边拓宽至首行设置背景（`SettingElements/第一个子对象/ImgBg`）左侧 − 14，并将 best fit 最小值降至 24。坐标属于分区局部坐标，不受面板入场动画影响，且按标签指针分别保存原值，每次都从原值重新计算。若结构不同（破坏锚点/拉伸假设）则不做任何改动。实测与实机确认使用 UnityInfoBridge（临时将 `H:\source\repos\UnityInfoMCP` 的 MelonLoader IL2CPP 构建装入 `Mods`，端口 16001）完成并在确认后移除。

### 存档保护 · 版本检查 · 补丁隔离 · 日志记录
- 当存档的“最后选择”（`Account.SelectedAlbumTagIndex`/`SelectedAlbumUid`/`SelectedMusicUidFromInfoList`）指向自定义标签（1999）、专辑（`1999-0`）或曲目（`1999-x`）时，`DataManager.Save` Prefix 会一并将三者换成原版值（本次运行的最后一次原版选择，若无则标签 0 / `music_package_0` / `0-0`）进行保存，并在 Postfix 中恢复（`SaveSelectionGuard`，规则 `SaveSelectionRules`）。因为卸载模组后原版会在 `MusicTagManager.InitDatas → RefreshStageDisplayMusics(1999)` 抛出 NRE 并卡死在选曲界面（2026-11-20，原版 `Player.log`）。注册表 `HKCU\Software\PeroPeroGames\MuseDash` 的 `Account_h…`（JSON）是正常退出后也不会更新的旧副本，实际保存位置尚未查明。游戏读取的值请看 Verbose 日志 `[SaveSelectionGuard] 저장 직전 선택:`（2026-11-20 实机：清理保存一次后，下次启动起按 `0 / music_package_0 / 0-0` 加载，原版 `Player.log` 中 0 条 NRE）。原版 6.7.0 启动时服务器会弹出“请求更新”窗口，按 Enter（更新）会关闭游戏。代价是开着模组重启时会从最后一次原版选择而非最后一次自制曲目开始。
- 游戏版本警告（`GameVersionCheck`）：`PatchInstaller`/`PatchHealthCheck` 只能抓到方法消失的更新，抓不到方法名还在但行为改变的更新（6.7.0 `BGM_OneShot`）。因此启动时将 `Application.version` 与已验证版本（`VerifiedGameVersion` = 6.7.0）按数字对比，不同则仅留下一行警告而不关闭功能。同版本号仅替换二进制的热更新则通过 `GameAssembly.dll` 字节大小（`VerifiedGameAssemblySize` = 67470336）捕捉（仅比对大小的廉价指纹，不同则必定是不同构建）。MelonLoader 版本也会与 `VerifiedLoaderVersion`（= 0.7.3，从 `MelonLoader.dll` 程序集版本读取）对比，不同则发出警告（更换加载器不会改变游戏版本或二进制大小，但会重新生成 Il2Cpp 包装器）。新版本实机验证后，将这些常量连同 [AGENTS.md](../../AGENTS.md) 交接摘要第 1 项一并更新（[CHECKLIST.zh-CN.md](../guides/CHECKLIST.zh-CN.md) 第 5 节）。
- Harmony Prefix/Postfix 主体用 `try` 包裹。补丁中抛出的异常会冒泡到游戏原生调用方，打断战斗结束、UI 刷新等游戏流程。高频调用的查询补丁仅首次记录一次并放行给原版。
- 补丁安装与初始化隔离（`PatchInstaller`·`FeatureGuard`）：通过 `[assembly: HarmonyDontPatchAll]` 关闭 MelonLoader 自动打补丁，由 `PatchInstaller.ApplyAll` 对补丁方法预 JIT（`PrepareMethod`）并解析目标后再应用。在多方法静态补丁类中，即使仅部分方法 JIT 失败或目标消失，也对存活的方法补丁执行部分应用（`ApplySurvivingMethodPatches`）。`MainMod.OnInitializeMelon` 的后续初始化（含 `PatchHealthCheck`）与 `OnUpdate`/`OnSceneWasLoaded` 均由 `FeatureGuard` 隔离。
- 日志级别基准：每首曲目/任务仅汇总一行 Info；逐条列举以及随滚轮、保存、场景切换重复出现的行均为 Verbose（`ModLogger.Verbose` 注释）。启动日志每首曲目一行 `채보 등록:`。
- 高频 Hook 的异常记录（2026-12-09，第 37~50 次）：每次打击、每帧、每个音符都会调用的 Hook 会在主体 `try` 中吞掉异常，`FeatureGuard` 节流触及不到。因此 `catch` 使用 `ModLogger.ErrorOnce(key, message, ex)`（警告则 `WarningOnce`），每个位置（key）仅首次保留完整堆栈，之后降为一行 Verbose。键为 `类.方法` 格式，重启游戏后重新计数。
- 在游戏运行期间修改 `MelonPreferences.cfg` 的 `LogLevel`/`VerboseLog` 会立即生效（`ModConfig.SubscribeLogLevelChanges`，第 37 次）。不过在 `Prepare()` 中根据是否 Verbose 决定是否安装的诊断 Hook（`Diagnostics/`）仅在启动时判断，需重启才会挂上。

---

## 2. 核心 Hook 列表

- `DBStageInfo.SetRuntimeMusicData`：BMS → `MusicData` 注入（`DBStageInfoExperimentChart*.cs`）
- `StageBattleComponent.GetMusicDataFromStageInfo`：宿主缺失难度的谱面资源替代（`StageBattleComponentPatch.cs`）
- `StageBattleComponent.IsIgnoreCurrentNoteChecking` / `GameMusicScene.IsIgnoreCurrentNoteChecking`：场景替换音符无变形保护
- `SpineActionController.PlayByKey`：幽灵 Alpha 固定 + 生成延迟位置修正
- `SpineActionController.Init` Postfix / `TouhouLogic.ReplaceBadApple` Postfix：角色·音符皮肤注入（`SkinInjectPatches.cs` → `NoteSkinInjector`；音符不在 `OnControllerStart` 中重复注入）
- `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex` / `MusicInfo.GetLocal`：自制曲目标题本地化
- `TaskStageTarget.GetAccuracy*`：自制曲目准确率计算
- `GameTouchPlay.TouchResult` / `StageBattleComponent.InitTimeNodeOrder`：强制 Perfect
- `PnlReadyToggle.PlayReadyGo`·`OnStageStart` Postfix：开始战斗自定义 BGM/BGA 注入（`BattleStartSyncPatch.cs`）
- `StageBattleComponent.FixedOffset`·`FixedMusicOffset` Postfix：开始播放 BGM·安全网注入（`BattleStartSyncPatch.cs`）
- `DataManager.Save` Prefix/Postfix：虚拟曲目存档污染清洗·`IsUnlockAllMaster` 还原/重新应用（`DataManagerSavePatch.cs`）
- `SteamApps.BIsDlcInstalled` / `SteamApps.GetEarliestPurchaseUnixTime` / `SteamManager.DLCVerify` Prefix/Postfix：离线沙盒开关（`OfflineCustomSandbox.cs`，购买时间为 `1600000000u`）

---

## 3. 死胡同 (Dead Ends / Failed Attempts)

- 用 `selectedDifficulty` 读取菜单记录：会残留上一场战斗的值，即使切换标签页也会显示别的难度记录。每首曲子只用一个难度时并未暴露。
- 用宿主 `0-4`·`0-0` 开始 Master：因 `difficulty3` 为 `"0"` 没有谱面资源，在 `GetMusicDataFromStageInfo` 发生 NRE 并卡在紫屏。很容易与重启后首次启动的“无网络连接”提示窗混淆，请先看画面。
- 把本地化行号看成 `musicIndex`：只是数值碰巧相同，实际为 `listIndex`。
- 在 `LongSongNameController.Refresh` 中修改底部标题：画面是对的，但位置晚于根因，故弃用。
- 用会话选中曲目（`SelectedMusicUid`）判定标题查询：切歌瞬间还是上一首，导致显示原标题。
- 把 PERFECT 过多归咎于 `ForcePerfect` 的 `isPerfectNode`：关闭强制 Perfect 的自动演奏下也复现，无关。
- 在强制 Perfect 中把所有判定格都开启 `isPerfectNode = true`：长条会在尾部判定窗第一格就判定完成并提前结束。去掉该行后于 2026-10-25 实机确认。
- 想只改 `dt` 来降低音符速度：动画由 uid `yy` 决定，会导致渲染错乱（[NOTE_SPEED_DT.zh-CN.md](../experiments/NOTE_SPEED_DT.zh-CN.md)）。
- 将速度 2·3 预制体后缀留作 `_1`：游戏中没有该名称的预制体，导致音符看不见。
- 在 `HwaSyncManager` 中以 `sldProgress.value` 为基准反向 Seek 流式 Ogg `bgmSource.time`：由于进度条按宿主曲长走，导致每 0.5 秒触发音频解码器重新寻道卡顿与音符偏移。
- 用同一个 `lastScanFrame` 分别限制两个面板的场景扫描（`IsStageSelectionContextActive`）：前一次扫描刚把值加完，后一次扫描条件永远为假，导致找不到 `PnlPreparation`。限制判定只做一次。
- 把 5 号场景投射物看起来晚于判定归咎于自定义音符皮肤（0508）：皮肤的动画与关键帧和原版完全相同，真正原因是唯独 5 号场景投射物 2·3 的飞行动画长 8 帧，却用了其他场景的 dt 值 0.8。怀疑皮肤时机时，请先比对游戏 AssetBundle 中的原版 `.skel` 与预制体 `actionData`。
- 仅凭着色器名（`Spine/Skeleton`）制作自定义皮肤图集：双押分身失去专用着色器（半透明天蓝），变得像本体一样不透明（2026-11-20 玩家截图）。通过 UnityPy 读取 AssetBundle 中的 `char_*_ghost_Material` 确认了原因（分身 SkeletonData → 分身 Atlas → 独立着色器材质，纹理与本体相同）。
- 按原倍率（0.005）原样读取音符皮肤：音符显示为一半大小。皮肤 JSON 骨骼位置正好是原版的 ½，角色注入器写死的 0.01 掩盖了同一现象。
- 将日志用标签（`note:0411_road`）作为运行时图集的 `Texture2D.name`：`SpineAtlasAsset.CreateRuntimeInstance` 按页行名查找纹理，导致报 `Could not find matching atlas page` 失败。从图集第一页行获取名称。
- 把长条头·尾放进双押配对（`isDouble`）：每对都报 `BaseEnemyObjectController.OnControllerAttacked` NRE。长条尾部错位的原因不在配对，而在长条长度基准与 `_dt` 的差异（[HOLD_BAR_LENGTH_DT.zh-CN.md](../experiments/HOLD_BAR_LENGTH_DT.zh-CN.md)）。
- 把选曲滚轮卡顿归咎于日志输出：减少日志后依然存在，测量发现是试听 ogg 全量解码（`DownloadHandlerAudioClip.GetContent`）阻塞主线程 316~450ms。转动滚轮期间因 0.4 秒防抖推迟加载，所以“只有停顿时”才卡。
- 菜单试听 `handler.compressed = true`：在本游戏构建中 `getContent` 耗时毫无变化（无效）。`AudioClip.loadType` 连流式剪辑也会报 `DecompressOnLoad`，切勿作判断依据。
- 把自定义 BGM 错位原因归咎于 BGA 视频自带声音（`VideoAudioOutputMode.Direct`）：从文件夹移走 `video.mp4` 照样复现，无关。
- 将进度条画成 `bgm.time / max(音源, 谱面)` 并在 `End` Postfix 中填满 100%（2026-11-20）：`End` 实际上是在胜利横幅后 3 秒，横幅时调用的 `StopMedia` 清掉了基准长度，导致分母变成谱面长度、进度条突然蹿满。`bgm.time` 也比游戏时钟慢了约偏移注入的量（约 0.5 秒）。因玩家要求“真正自然”，改为游戏公式（游戏时钟 ÷ 音源长度）。
- 在 Ready·Go 时立即对 BGA 视频调用 `Play()` 并仅在超过 0.35 秒时 Seek（截至 v0.15.1）：视频比音乐提前跑数秒，0.35 秒内的误差一直残留。由于 mp4 内含曲目音频（`Direct`），同一首歌会晚半拍再响一遍（玩家“只有带 BGA 的曲子感觉晚半拍”）。当时玩家拒绝将视频音频关为 `None`，到 2026-12-12 玩家指出声音重叠后改为默认关闭 + `시네마소리` 开关。
- 试图用 `sortingLayerName = "Background"` 把 BGA 四边形放到后面：本游戏中没有该名称的排序层，因而进入 `Default`，序号 -17 盖住了宠物（-20）与角色阴影（-21）。使用排序层名称时务必在运行时确认是否真实存在（实际存在：`Default`、天空用 `Bg` 等）。
- 仅 Hook `FixedMusicOffset` Prefix/Postfix：游戏将其内联进了 `FixedOffset`，在立即开始路径中根本不会调用。日志里没打出 Hook 行就是线索。
- 普通音符按 uid 区分的到达时刻差异（2026-11-17，连同 `NoteArrivalProbe` 保存在 `feature/hold-dt-frames` 后废弃）：同样 `in_nor_38`·同样 dt，但 `0411`·`0413` 在飞行途中比 `0405`·`0410`·`0412`·`0414` 慢 20~35ms，上/下轨慢 15~35ms（似乎是游戏原版动画数据差异，无法用 dt 修正）。尝试与结果：
  - 改 recommended `dt` 表（1.47/1.26/1.18、1.10、1.277）：差异随 uid 而变，无法用一个值对齐。
  - 在 `PlayByKey("in")` 后提前 `currentAnimationTime`：位置纹丝不动（游戏生成后立即在 `EnemySkAnimInit → FixSpineAnim` 中改写为 `当前 - showTick`）。绝大多数音符没有 `Animator`。
  - 在 `MoveNote` 中提前 `showTick`：该 uid 音符完全看不见（无飞行开始日志）。
  - 通过判定线不是在 `in`，而是在打击动画 `out_p`（`note_out_p`，判定时播放）内发生。在 `out_p` 开始时提前 `currentAnimationTime` 可使判定线到达误差变为 0（实测），但因无法确定肉眼看是否正常而放弃。
  - 测量基准（绘制的网格中心经过 x=-3.86 的时刻）因各骨骼画面中心不同而可能与肉眼不一致。音符本体（transform）并不移动。
- 因卡顿（hitch）延迟生成的音符偶尔提前（-90~-125ms）/延后（+317ms）到达：关闭模组延迟补偿会延后，用 `currentAnimationTime = lag` 开启则 Spine `Update` 会在同一帧加上 `Time.deltaTime` 造成双重提前。即便改为 `lag - deltaTime`，在 `0416` 上轨仍残留 -89ms，似乎游戏自身也在做双重补偿；一局难得出现一次，未再深挖。
- 用 `StageBattleComponent.instance.timeFromMusicStart <= 0` 判别梦游少女 凛开局强制自动（v0.17.24~v0.17.25）：`timeFromMusicStart` 不是按局计的值，而是 `GameGlobal.stopwatch` 经过时间，且该秒表直到 `PnlBattle.GameStart` 才重置。由于 `GameSceneMainController.Start` 先执行 `InitGame()` → `SkillManager.Apply()` → `SleepSkill.Apply()` → `SetAutoPlay(true)`，很久之后才到 `GameStart`，因此会话第一局之后（重开·下一首）残留上一局时间导致判别恒失败。现在改用 `SkillManager_Apply_Patch` 标记的同帧执行范围判别（`AutoPlayRules`）。另请记住 `StageBattleComponent` 不是 MonoBehaviour 而是 `Singleton<>`，换局后实例依然保留。
- 把梦游少女 凛 zzz 当成 `AttackEffectManager.sleepSkillEffect`（`fx_sleep_skill` → `ParSleep`）：名字完全对得上，但并非画面上的 zzz，无论在解除时点还是刚生成后都找不到目标（日志 0 行）。画面上的 zzz 是角色预制体 `sleepy_girl_battle` 的子对象 `ParSleepySkill` → `ParSleep`，且角色是在解除自动约 2 秒后于 `SpineActionController.Init` 中生成的。挑选特效时切勿只看名字，应先确认角色预制体层级（UnityPy 转储）。
- 把结算界面曲名缺失归咎于梦游少女 凛 `isAutoSleepy`（→ 跳过 `UI/OnShowVictory`）：该事件只负责开启 Full Combo/AP 横幅。标题由 `SetSelectedMusicNameTxt` → `LongSongNameController` 绘制，真正原因是游戏原版 `Djmax` 结算布局中的 `MaskPos` 被保存为未激活的资源 bug（仅隐藏长标题，通过 `VictoryLongTitleFixPatch` 修正）。UI 不显示时，比起静态推断更应先对比实际激活链（`ResultTitleProbe`）与原版 AssetBundle（UnityPy）。
