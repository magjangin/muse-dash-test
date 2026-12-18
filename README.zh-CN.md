[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文是韩文 README 的翻译。

# muse-dash-custom-chart 🎵

> **首个不使用原生 Hook（Native Detour）、仅通过托管 Harmony 层操作 Muse Dash（喵斯快跑），实现实时自制谱面和 Boss 演出的模组。（首个发布版本）**
>
> 这里的“首个”是指**首次以这种高层（managed）方式实现**，并非主张自制谱面模组本身的先后。

---

## 🌟 Key Features（核心特性）

* **No Native Hook（无需原生 Hook）**
  * 不采用以往难度较高的内存补丁或原生 Hook 方式，而是以 **In-place（在内存中原地修改）** 的方式，安全地重构游戏运行时在内存中生成的 `DBStageInfo` 的 `MusicData` 列表（`musicList`），实现完整且稳定的自制谱面加载。

* **Dynamic Boss Swap & Rescue（实时 Boss 替换与复活）**
  * 控制运行时的 Boss 初始化（`Boss.InitBossObject`）。
  * 自动检测并克服 Boss 动作中因 `out` 处理导致 Unity Game Object 被强制停用（`SetActive(false)`）而产生的退场状态，提供一种高难度机制：在任意时刻将 Boss 实时替换为完全不同的 Boss 预制体并强制激活（`swap:[Boss名称]:[场景编号]`）。

* **Custom Tag & LocalALBUMInfo Resolution（自定义标签与本地化原始 DB 查询整合）[v0.9.3]** ✅
  * 联动 `MusicInfo.GetLocal(int language)` 和 `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(int index)` 的 Hook，扩展为在游戏引擎原生的本地化 DB 查询时返回自定义曲名和艺术家名。
  * 由此阻止了语言包查询路径把曲名还原为原曲名，UI 顶部的曲名和艺术家名可以正常渲染。（→ [CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md](docs/architecture/CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md)）
  * 在 `MusicInfoWrapper` 中添加了 `music` 字段的包装属性。音频资源键（`music`）不做覆盖，直接使用原始值。显示的标题不经由资源键，而是改走遮罩渲染路径（参见检查清单 §1）。

* **UI Metadata Manipulation（曲目元数据实时修改）**
  * 结合反射和 Unity 组件深度遍历，连选曲界面和游玩准备界面复杂 UI 结构下隐藏的文本组件也能找到，并在运行时将曲名、艺术家、关卡设计者信息（字段标签及名称）实时改写为任意文本。

* **Custom Tag Injection（自定义标签动态注入）** ✅
  * 通过 `MusicTagManager.InitAlbumTagInfo` Postfix 补丁，在游戏启动时将自定义专辑标签分类动态注入全局 DB。
  * 在自定义标签下绑定任意曲目列表（`music_list`），并将其安全插入 `m_AlbumTagsSort` 排序列表的完整流程已验证完成。
  * 通过 `MusicTagManager.InitDatas` Postfix 补丁进行了性能优化，防止遍历 1000 个专辑的瓶颈（超出 `m_MaxAlbumUid`）导致的菜单卡顿以及实验专辑曲目不显示的 bug。

* **ALL PERFECT! Banner Customization（ALL PERFECT 专属横幅自定义）** ✅
  * 曲目结束时实时检测玩家的判定（Great 0、Miss 0、Cool 0、Full Combo、实际准确率 100%），用金光闪耀的 **"ALL PERFECT !"** 自定义文字横幅动态替换原有的 FULL COMBO 横幅。
  * 从游戏内 HUD 分数组件（`ChangeScoreValue`）中**实时提取并缓存** Muse Dash 的主字体 `LuckiestGuy-Regular` 等**高级标志性字体**，完美应用到结算界面，并原样再现立体 3D 阴影和黑色描边（`Outline`）效果，保留了游戏内的视觉风格。

* **ModConfig Feature Toggle System（各功能独立开关控制系统）[v0.9.3]** ✅
  * 通过 `UserData/MelonPreferences.cfg` 文件中的 `[muse-dash-custom-chart-features]` 分类，可以自由启用/禁用 16 项独立功能（自制谱面、自定义标签、隐藏谱面解锁提示、输入叠加层、判定条、Discord RPC、体力条、AP 补丁、AP 音效、自动演奏、强制 All Perfect、战斗媒体、Spine 皮肤、移动端触控、反应老化曲线诊断、问答诊断日志），还可以设置 `EnableVerboseLog`/`ForceChristmas`/`LogLevel` 以及帧率锁定（`EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`，默认开启垂直同步、120fps）。

* ~~**Real-Time FavGirl Swapper（游戏内/准备界面实时角色与皮肤切换）**~~ 🗑️ **已移除**
  * 分别选择技能角色和外观角色的这项功能，**已在 2026 年 9 月 25 日的更新中正式加入原版（游戏本体），因此不再需要通过模组实现。**
  * `P` / `O` 快捷键、`skins/skins.txt`、`EnableRealTimeSwap` 设置都已一并移除。即使旧设置仍然存在也会被忽略（参见下方 Configuration 一节）。

* **In-Game Input Overlay & Judgment Bar（按键输入叠加层与判定时间轴可视化）** ✅
  * 在游戏内游玩时，以直观的 HUD 叠加层实时显示键盘输入情况，并在屏幕下方以图形方式可视化判定时间轴（`JudgmentBar`）。

* **Spine Custom Skin Injection（Spine 自定义皮肤注入）** ✅
  * 将 Spine 动画角色的纹理和图集资源注入并绑定为运行时自定义资源。

* **AutoPlay & Force Perfect（自动演奏与 All Perfect 参数模式）** ✅
  * 可选择性启用游戏内谱面自动演奏功能，以及通过操纵判定参数引导达成 All Perfect 的功能。

* **Offline Sandbox Toggle（离线沙盒标志开关）[NEW]** ✅
  * 根据 `save custom key/OFFLINE_SANDBOX.txt` 标志文件的设置值（`오프라인_샌드박스=활성화/비활성화`，即“离线沙盒=启用/禁用”）开启或关闭离线沙盒补丁（解锁全部 DLC 并绕过验证、阻止发往官方服务器的请求）。默认值为**禁用**。该文件只在启动时读取一次，修改后需要重新启动游戏。使用前请阅读[账号相关注意事项](#-使用账号在线时的注意事项)和[沙盒指南](docs/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.zh-CN.md)。

* **Menu & Prep BGM Hot-Swapping（选曲/准备界面 BGM 实时热替换）[NEW]** ✅
  * 选择虚拟/自制曲目（`1999-*`）或进入游玩准备界面（`PnlPreparation`）时，实时查找当前场景中正在播放的 BGM/演示用 `AudioSource`，并用曲目文件夹中的 OGG 文件（与战斗 BGM 相同的选择规则，`SongAudioFiles`）异步热替换（Hot-swap）音频剪辑。
* **Mobile Touch Mode & Mouse Bridge（恢复移动端触控设置及鼠标/触控桥接）[NEW]** ✅
  * 完整恢复沉睡在 PC Steam 版中的移动端专用输入设置窗口（`PnlInputMobile`），实时控制左右/上下分割模式、反转以及自动 Fever 选项。
  * 在游戏内战斗中，将鼠标左/右键点击和触摸屏输入实时转换并注入为空中/地面打击及跳跃滞空（长条按住），并采用互斥过滤，从根本上阻止 PC 默认按键映射的干扰。
  * **支持触摸屏 10 点多点触控**：在 ROG Ally、Steam Deck、Surface 等设备上，可以用两根手指同时进行空中/地面输入。通过切换到新的 Input System，解决了旧版 `UnityEngine.Input` 在 Windows 独立版中无法读取触控的问题，同时也阻止了 Windows 鼠标提升（mouse promotion）造成的双重判定。（→ [MOBILE_TOUCH_AND_INPUT_GUIDE.zh-CN.md](docs/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.zh-CN.md)）
* **Hidden Unlock Guide（选曲界面隐藏谱面解锁条件提示）[NEW]** ✅
  * 在选曲界面选择带有隐藏谱面的曲目时，在顶部标签栏（“基础包 Q / 音乐包 E”）正下方用一行显示解锁条件。例如：`히든 해금: Master 버튼 여러 번 연타`（意为“隐藏解锁：多次连按 Master 按钮”）
  * 只使用游戏内置的解锁方式数据（`hideMusic`，以 6.7.0 为准共 119 首）。确切次数和“特殊条件”的具体内容不在数据中，因此不显示。不使用官方提示文字（谜语式）。
  * 如果找不到标签栏（游戏更新等原因），会改为显示在艺术家名下方。两个位置都已在游戏中确认（6.7.0）。
  * 开关方法：`save custom key/config.txt` 中的 `히든해금표시=true/false`（意为“隐藏解锁显示”）。保存后约 1 秒内生效，无需重新选择曲目。（`MelonPreferences.cfg` 中的 `EnableHiddenGuide` 也必须开启）
* **UMPC Hardware Auto-Detection & Lag Optimization（UMPC 自动检测与日志级别卡顿优化）[v0.10.0]** ✅
  * 启动时自动检测 ASUS ROG Ally、Valve Steam Deck、Lenovo Legion Go、AYANEO、GPD 等掌机设备以及电池/集成 APU 环境（`DeviceDetector`）。
  * 在 UMPC 环境下，为防止控制台输出和文件 I/O 负载造成瞬间掉帧（卡顿），会将默认日志级别大幅降低为 `Error`。模组的所有日志都经由 `ModLogger` 这一单一出口，低于设定级别的输出会在调用处直接被拦截。
  * 支持通过 `MelonPreferences.cfg` 中的 `LogLevel` 设置（`Auto`、`Silent`、`Error`、`Warning`、`Info`、`Verbose`）进行自定义控制。（→ [LOGGING_AND_TROUBLESHOOTING.zh-CN.md](docs/guides/LOGGING_AND_TROUBLESHOOTING.zh-CN.md)）

* **Per-Difficulty BMS Charts（各难度独立 BMS 谱面支持）[v0.12.0]** ✅
  * 可以在 `info.txt` 中像 `난이도1 bms: easy.bms`、`난이도2 bms: hard.bms` 这样为各难度指定谱面（`난이도` 意为“难度”），最佳成绩和判定数据也会以各难度谱面的哈希（指纹）为基准独立分开保存。
  * 即使以宿主曲目没有的难度进入（例如在没有 Master 的曲目中选择 Master），也会安全地自动替代谱面框架，不会发生 NRE 崩溃。（→ [CUSTOM_CHART_GUIDE.zh-CN.md](docs/guides/CUSTOM_CHART_GUIDE.zh-CN.md)）

* **Game Update Resilience & JIT Boundary Isolation（游戏更新耐受性与 JIT 边界隔离）[v0.12.1]** ✅
  * 将所有补丁目标全面升级为经过编译期校验的 `nameof(...)`，在游戏构建更新时，可在构建阶段发现拼写错误或签名变化。
  * **多重补丁部分应用**：即使补丁类中的部分目标因游戏更新而消失，也只单独应用仍然存在的正常目标（`ApplySurvivingMethodPatches`），防止整个模组失效（支持动态目标）。
  * **进度条 setter 方法动态回退**：内置两阶段动态反射查找 Hook，以应对编译器生成的 setter 方法（`_MusicProgressInit_b__*`）编号变化。
  * **JIT 边界隔离（NoInlining）**：将 Il2Cpp 及外部 SDK 调用处以 `NoInlining` 分离隔离，即使目标缺失也不会发生 JIT 崩溃，上层异常处理能够正常工作。

* **Native Resource Lifecycle Management（防止长时间游玩时的原生资源泄漏）[v0.12.1]** ✅
  * 为视频 BGA 四边形对象（`VideoBackgroundQuad`）、封面图 LRU 缓存、Spine 骨骼资源、退役音频剪辑建立了完整的 Destroy 生命周期，即使连续游玩 3 小时以上，也能从根本上杜绝原生内存泄漏。

* **战斗开始、进度条与 BGA 同步 [v0.14.2 ~ v0.15.2]** ✅
  * 自定义 BGM 在 Ready·Go 之后立即注入，并在游戏开始播放音乐的那一刻（`FixedOffset`）播放，开始时不会出现错位的声音。
  * 进度条使用与游戏相同的时钟（游戏时钟 ÷ 自定义音频长度）每帧绘制，在曲目结束的瞬间正好填满。胜利横幅出现时不会截断曲目尾部。
  * BGA 视频从 BGM 的当前位置开始，并通过微调播放速度将误差平均保持在 5~6ms（仅在偏差超过 0.5 秒时才跳转）。

* **原版回退保护（`SaveSelectionGuard`）[v0.15.1]** ✅
  * 如果存档中的“最后选择”是自定义标签、专辑或曲目，仅在保存时将其换成原版值，这样移除模组后的游戏也不会卡在选曲界面。

* **关闭自定义标签（`EnableCustomTag`）[v0.16.0]** ✅
  * 当 `MelonPreferences.cfg` 中 `EnableCustomTag=false` 时，不会在选曲界面创建“实验模式”标签、虚拟专辑和曲目（需重新启动游戏才会生效）。

* **第 6~36 次审查，以及屏蔽离线错误弹窗、解除梦游少女 凛的自动演奏、官方机制谱面绕过 `config.txt` [v0.16.1 ~ v0.17.25]** ✅
  * 在官方曲目的问号/问答（`84-0`·`001101`·`001102`）和自动打击（`000501`·`000502`）机制谱面中，绕过 `config.txt` 的游玩辅助设置（自动演奏、强制 Perfect、禁止 Fever 充能），使官方机制按原样运行（`ChartGimmickOverrideState`，自制曲目保持文件夹逻辑）；同时从根本上屏蔽离线沙盒的紫色错误弹窗（`ShowText.ShowInfo*`），并在 `오토플레이=false`（自动演奏=false）时，于梦游少女 凛（Sleepwalker Rin）开局时解除强制自动演奏（`DBSkill.SetAutoPlay`）。
  * 通过第 36 次全面审查，一并补强了音符皮肤 `DontUnloadUnusedAsset` 的 VRAM 泄漏路径、官方机制谱面中强制 Perfect/梦游少女 凛/反应老化曲线之间的交互 bug、10 处 `NoInlining` JIT 隔离、未游玩曲目记录指纹计算的瓶颈、Verbose 关闭时 `FindObjectsOfTypeAll` 和字符串拼接的开销，以及工具/文档的一致性。
  * 完成了 `HwaSyncManager`·`BossPatch`·`GameMusicScenePreLoadEnemyPatch` 的 `NoInlining` 隔离扩展，`OffsetHookPatches`·`NoteAnimationSyncPatch`·`PnlMusicOverride` 的 null 防护，`PnlStagePatch` 功能开关的对齐，`DiscordPresenceManager`·`MouseTouchBridgePatches`·诊断补丁的 Verbose/提前返回优化，以及 `release.ps1`·`check-code-reference.ps1`·`build.bat`·`scripts/*` 的健壮化和全部文档的一致性同步。
  * 在 ALL PERFECT 判定中加入了 `Cool 0` 和实际准确率 100% 的校验并以 `NoInlining` 隔离；`ForcePerfect` 中途关闭时恢复预判定表（`m_TimeNodeOrders`）的原始值；`JudgmentBar` 排除技能/Elfin 的自动打击并反映按键输入时刻（`gTouch.tickTime`）；`MouseTouchBridgePatches` 应用了单键轨道判定、菜单 BGM 在进入战斗时立即退役、`DLCVerify` Postfix，以及进度条未找到时的 0.5 秒冷却。
  * 通过字符类别评分解决了日文 Shift-JIS BMS 和 `info.txt` 被误读为 CP949 扩展韩文而乱码的编码冲突（`TextFileDecoder`）；即使在跳过 Ready·Go 演出的设置下，也通过 `PnlReadyToggle.OnStageStart` 辅助 Hook 和精确延迟跳转保证自定义 BGM/BGA 同步。通过缓存 UMPC 多点触控槽位控件（消除每秒约 2,600 次 IL2CPP 包装对象分配）以及在胜利界面阻止查找体力条，消除了掉帧因素。
  * 将 ALL PERFECT 判定（胜利横幅、Full Combo 音效静音、记录徽章）集中到一处，并且当游戏更新导致无法读取判定数时，不会误判为 AP。在战斗中更换音符皮肤文件也不会让画面中的音符出错（旧皮肤在场景切换时释放），去除了战斗进度条更新中每帧的内存分配，即使进度条关闭，BGA 视频也会独立播放。
  * 修复了刚进入选曲界面时 ALL 标签列表变为 0 首曲目的 bug（`RefreshStageDisplayMusics(-1)` 被误拦截）（`TagRefreshRules`）。
  * 强化了 BGA-BGM 同步精度（1ms 起始跳转、15ms 死区、增益 1.2，暂停恢复时还原 `playbackSpeed=1f` 并设 0.5 秒冷却），对战斗流式 BGM 也应用了 3 秒退役宽限期和延迟清扫，整理了菜单 BGM 的 `UnityWebRequest` 停止处理，并完全释放 Spine 皮肤下属的原生资源（`Material`/`Texture2D`/`SpineAtlasAsset`/`TextAsset`），从而杜绝长时间游玩时的崩溃和 VRAM 泄漏。
  * 修复了战斗中修改 BMS 时因指纹不一致导致原有最佳成绩被覆盖的 bug、`config.txt` 解析失败时用默认值覆盖的风险、幽灵音符在 `GameRestart` 时无法恢复透明度的问题、Verbose 模式下道具音符 `effect == null` 的 NRE 等，并补强了 `SteamApps.GetEarliestPurchaseUnixTime` 沙盒 Hook、`AlbumsInfo`/`MusicInfo` 的 `m_MaskValue` 字典分离、BGA 直连推送、幽灵透明度指针缓存、Base36 `#BPM0G~ZZ`，以及文档链接/测试验证。
  * 在补丁类部分失败时，静态和动态目标都可以按方法逐个部分恢复；通过 `Prepare()` 预先判定，不安装处于禁用状态的 Hook、离线沙盒 Hook 以及仅用于诊断的 Hook；借助 `NoInlining` JIT 边界隔离和显式参数签名，增强了对游戏和加载器更新的耐受性（包括 MelonLoader 0.7.3 版本警告）。
  * 更换谱面时，会按谱面指纹将旧记录自动归档到 `record/archive/` 并可恢复（`RecordArchive`，原子化共享复制）；BMS、`info.txt`、`OFFLINE_SANDBOX.txt` 按 BOM → UTF-8 → CP949 → Shift-JIS 的顺序判别编码后读取（`TextFileDecoder`）；所有运行时文件读取统一使用 `FileShare.ReadWrite | FileShare.Delete` 共享模式。
  * 去除了谱面注入、双重判定、排序、场景预加载、OnGUI 叠加层/判定条、体力条样式器、触控输入、偏移、皮肤注入等热路径上不必要的字符串、装箱和 IL2CPP 封送分配，并通过 `tools/release.ps1`（包含 PowerShell 5.1 stderr 隔离）和 `tools/check-code-reference.ps1` 自动校验发布和文档的一致性。

---
## ✅ Verified Results（已验证的实验结果）

以最新运行日志（`Latest.log`）为准，已确认以下各项正常运行。

| 功能 | 状态 |
|---|---|
| 自定义标签（标签索引 `1999`，专辑 `1999-0`）动态注入 | ✅ 完成 |
| 将曲目绑定到自定义标签 | ✅ 完成 |
| `m_MaxAlbumUid` 性能优化补丁 | ✅ 完成 |
| **`MusicInfo.GetLocal` & `DBConfigLocalALBUM` 本地化 Hook（返回 `LocalALBUMInfo`）** | ✅ 完成（v0.9.3） |
| **修复选择实验专辑（自定义标签）时不显示曲目列表的 bug 及动态标签注入** | ✅ 完成（v0.9.3） |
| 曲名实时修改（`PnlStage`） | ✅ 完成 |
| 艺术家名实时修改（`PnlStage`） | ✅ 完成 |
| 准备界面文本补充修改（`PnlPreparation`） | ✅ 完成 |
| 反射扫描 `MusicInfo` 属性是否可写 | ✅ 完成 |
| 确认仅修改 UID 的局限并整理正式注册方向 | ✅ 完成 |
| 无原生 Hook 的内存内谱面重构 | ✅ 完成 |
| **ALL PERFECT! 横幅动态替换及字体/描边应用** | ✅ 完成 |
| **ModConfig 各功能开关控制（`MelonPreferences.cfg`）** | ✅ 完成（v0.9.3） |
| **游戏内按键输入叠加层（`InputOverlay`）& 判定条（`JudgmentBar`）显示** | ✅ 完成 |
| ~~基于 `P`/`O` 快捷键的实时角色/皮肤热切换（`RealTimeSwapper`）~~ | 🗑️ 已移除（2026-09-25 原版正式加入） |
| **Spine 自定义皮肤运行时纹理/图集注入（`Spine/`）** | ✅ 完成 |
| **自动演奏（`AutoPlay`）及强制 All Perfect（`ForcePerfect`）操纵补丁** | ✅ 完成 |
| **离线沙盒标志文件控制**（启动时读取一次） | ✅ 完成 |
| **选曲及准备界面 BGM 实时热替换（曲目文件夹 OGG）** | ✅ 完成 |
| **基于本地 `cover.png` 的自制曲目单元格/唱片专辑封面注入** | ✅ 完成 |
| **虚拟曲目游玩记录（准确率·分数·最大连击·Full Combo）本地 JSON 保存及结算/记录卡片显示** | ✅ 完成 |
| **恢复移动端专用触控操作面板（`PnlInputMobile`）及鼠标/触控战斗输入桥接** | ✅ 完成（[详细文档](docs/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.zh-CN.md)） |
| **Discord Rich Presence（Discord 个人资料曲名/状态实时同步）** | ✅ 完成（[详细文档](docs/guides/DISCORD_RICH_PRESENCE.zh-CN.md)） |
| **UMPC 硬件自动检测及全局日志级别卡顿优化** | ✅ 完成（v0.10.0，[详细文档](docs/guides/LOGGING_AND_TROUBLESHOOTING.zh-CN.md)） |
| **各难度独立 BMS 谱面（info.txt）及各难度游玩记录分离** | ✅ 完成（v0.12.0） |
| **增强游戏更新耐受性（全面改用 nameof、多重补丁部分应用、setter 方法动态回退、JIT 隔离）** | ✅ 完成（v0.12.1） |
| **防止长时间游玩时的原生资源泄漏（BGA 视频四边形、封面 LRU、退役剪辑安全释放）** | ✅ 完成（v0.12.1） |


---

## 🔮 RoadMap（后续计划）

* **已完成**：自定义标签分类动态注入及曲目绑定
* **已完成**：曲名·艺术家·关卡设计者 UI 实时修改
* **已完成**：确认仅修改 UID 会造成 UI 与 `MusicInfo` 不一致，并将正式注册方向写成文档
* **已完成**：在游戏 DB 存储中注册，使 `1999-0` 这类自定义 UID 在 `GetMusicInfoFromAll` 查询时返回注入的 `MusicInfo`
* **已完成**：离线沙盒韩文标志文件控制（启动时应用，修改后需重启）
* **已完成**：成功拦截 `MusicButtonCell` 曲目单元格数据 ➡️ 实现曲目单元格封面注入及自定义专辑排序/顺序调整
* **已完成**：实现自制谱面加载器——选择自制曲目时从外部 BMS 文件实时读取音符，生成可实际游玩的谱面（支持实时监视与热重载）
* **已完成**：实现选曲/准备界面中虚拟曲目自定义 BGM（.ogg）的实时热替换加载
* **已完成**：通过解码本地 `cover.png` 文件并按 UID 缓存，动态注入自制曲目单元格/唱片专辑封面
* **已完成**：在不损坏原版存档的前提下，将虚拟曲目游玩数据（准确率·分数·最大连击·Full Combo）记录到本地专用 JSON（`record/{曲目文件夹名}_{难度}.json`，以谱面指纹比对），并显示在结算界面、记录卡片和选曲界面（等级/评级图片显示暂缓）
* **进行中**：**扫描特殊机制曲目的新 UID/NoteType 并扩展自定义 BMS 映射**
  * 正在通过 `[OfficialSceneContext]` 未注册音符检测器（`LogUnregisteredOriginalChartNotes`）分析官方机制曲目中的新音符 UID 及 NoteType（>17）。
  * **代表性目标机制曲目列表：**
    - 🎵 `ペロペロ in the Universe` - 立秋 feat.ちょこ
    - 🎵 `Saishuu kichiku imouto Flandre-S`（最终鬼畜妹妹芙兰朵露 S） - ビートまりお
    - 🎵 `Spider's Thread`（蜘蛛の糸） - kikuo×cosMo@Bousou-P feat.kagenui hana
    - 🎵 `喵斯摇 (feat. 春哥，渊神)`（Pero Shake） - DJ怪哥/DJ鹏哥
    - 🎵 `Ruler Of My Heart`（VIVINOS - 'Alien Stage Pt5'） - STUDIO LICO
    - 🎵 `Nyan Cat` - daniwell
    - 🎵 `Cubibibibism（きゅびびびびずむ）` - 超绝最可爱天使酱（Needy Streamer Overload）
  * **应用计划：** 计划将发现的新特殊音符（Note Freeze、RGB Split glitch、Old TV CRT、Pixelate、Grayscale、Wave Shader、Quiz Question 等）移植到 BMS 解析器和 `#WAV` 映射表中，正式支持在自制谱面中作为机制音符完整使用。
* **计划中**：检测 BMS 特定通道事件，扩展背景模糊、强制触发 Fever 等电影化镜头/HUD 演出
* **暂缓**：自制曲目台词（Dialog）注入——已验证到可运行的原型，但因优先级调整已从本体中移除。Hook 点、实测样式值以及已知的解析陷阱都保存在 [DIALOG_INJECTION.zh-CN.md](docs/experiments/DIALOG_INJECTION.zh-CN.md) 中。
* **已移除**：FavGirl 实时角色/皮肤切换（`P`/`O` 快捷键）——已在 2026 年 9 月 25 日的更新中正式加入原版，不再需要模组。最后包含该功能的代码可在提交 `42440fb` 中查看。


### DLC 元数据清理的目的

虚拟曲目和虚拟专辑是对原版对象的浅层复制，因此复制源的 `needPurchase`、`pay_ids` 等商品标识元数据也可能一并被继承。`CleanPurchaseProperties` **只在模组生成的虚拟副本中**移除这些继承信息，防止自定义内容被误识别为原有的 DLC 商品。（以游戏 6.7.0 为准，此类成员只存在于专辑（`AlbumsInfo`）中。曲目一侧没有，因此会跳过；代码同时查找的 `dlc` 在任何地方都不存在。）

此处理并不是用于修改原始曲目/专辑对象、实际 DLC 所有权、购买状态或正式内容锁定的功能。

不过，`MemberwiseClone()` 是浅复制，因此必须确认 `m_MusicExInfo`、`m_AlbumExInfo` 等子对象是否与原对象为同一引用。如果是共享引用，需要另行复制子对象后再清理标识符，才能确实防止原始元数据被修改。

---

## 📂 Directory Structure（目录结构）

```text
├── muse dash test/           # C# 模组项目文件夹
│   ├── Bms/                  # BMS 解析器/词法分析器、WAV 编码解析、音符配对、Boss 替换规划器
│   ├── Core/                 # 硬件检测、日志级别控制、异常隔离、触控读取、会话/记录存储、ModConfig 统一设置
│   │   ├── AccuracyMath.cs   # 自制曲目准确率计算的纯逻辑
│   │   ├── DeviceDetector.cs # UMPC/掌机硬件自动识别
│   │   ├── GameBgmSource.cs  # 战斗与菜单共用的游戏 BGM AudioSource 统一查询
│   │   ├── GameVersionCheck.cs # 启动时校验游戏版本和 GameAssembly.dll 大小并发出警告
│   │   ├── ModLogger.cs      # 模组日志的单一出口 & 级别动态控制
│   │   ├── ModConfig.cs      # 基于 MelonPreferences 的 16 项独立功能及 LogLevel 控制
│   │   ├── SafeAccess.cs     # 诊断/防御性属性查询的通用异常包装
│   │   ├── TextNormalizer.cs # 英文缩写形式空格拆分的自动规范化
│   │   └── ...
│   ├── Integration/          # Discord RPC 集成
│   │   └── DiscordPresenceManager.cs
│   ├── Patches/              # Harmony 运行时补丁（按功能分文件夹，规则见 docs/architecture/CODE_REFERENCE.md 第 12 节）
│   │   ├── Infrastructure/   # 补丁安装器与健康检查（隔离 JIT 失败、目标缺失、Prepare 禁用）
│   │   │   ├── PatchInstaller.cs
│   │   │   └── PatchHealthCheck*.cs
│   │   ├── Common/           # Il2Cpp 包装器、反射辅助
│   │   │   ├── AlbumsInfoWrapper.cs
│   │   │   ├── Il2CppWrapperBase.cs
│   │   │   ├── ModReflection.cs
│   │   │   └── MusicInfoWrapper.cs
│   │   ├── Chart/            # 自制谱面注入（内存内谱面生命周期、BMS 注入、HitPoints 安装）
│   │   │   ├── DBStageInfoPatch.cs
│   │   │   ├── DBStageInfoExperimentChart*.cs
│   │   │   └── ExperimentHitPointInstaller*.cs
│   │   ├── Battle/           # 游戏内战斗
│   │   │   ├── StageBattleComponentPatch.cs # 战斗生命周期（加载·暂停·结束）
│   │   │   ├── PnlBattleGameStartPatch.cs   # 战斗开始：Discord·BGA 同步·幽灵缓存
│   │   │   ├── Scene/        # 场景切换·Boss 替换·强制圣诞·场景替换音符保护
│   │   │   │   ├── BossPatch*.cs
│   │   │   │   ├── ChristmasFestivalPatch.cs
│   │   │   │   ├── GameMusicScene*.cs
│   │   │   │   ├── NoteIdentityGuardPatch.cs
│   │   │   │   ├── SceneFlowPatch.cs
│   │   │   │   └── SceneDiagnosticLogger.cs / ScenePatchHelpers.cs
│   │   │   ├── Judge/        # 判定·准确率·ALL PERFECT·自动演奏·Fever
│   │   │   │   ├── AccuracyCalculator.cs
│   │   │   │   ├── AllPerfectJudgePatch.cs
│   │   │   │   ├── AllPerfectSound.cs
│   │   │   │   ├── AutoPlayPatch.cs
│   │   │   │   ├── ChangeFeverValuePatch.cs
│   │   │   │   └── ForcePerfectPatch.cs
│   │   │   ├── Input/        # 鼠标·触控输入桥接
│   │   │   │   └── MouseTouchBridgePatches.cs
│   │   │   ├── Notes/        # 幽灵音符透明度、音符动画时间校正
│   │   │   │   ├── GhostNoteAlphaHold.cs
│   │   │   │   └── NoteAnimationSyncPatch.cs
│   │   │   ├── Hud/          # 进度条、判定条、按键输入叠加层、体力条
│   │   │   │   ├── HpMod/
│   │   │   │   ├── InputOverlay*.cs
│   │   │   │   ├── JudgmentBar.cs
│   │   │   │   └── ProgressBarPatch.cs
│   │   │   └── Result/       # 结算界面 ALL PERFECT 横幅
│   │   │       └── VictoryBannerPatch.cs
│   │   ├── Media/            # 自定义 BGM·BGA·菜单试听，曲目资源·清单
│   │   │   ├── AudioManager_PlayBgm_Patch.cs
│   │   │   ├── AudioSource_SetClip_Patch.cs
│   │   │   ├── BattleStartSyncPatch.cs
│   │   │   ├── HwaBattleMediaController*.cs
│   │   │   ├── HwaManifest.cs / HwaManifestLoader.cs
│   │   │   ├── HwaMenuBgmController*.cs
│   │   │   ├── HwaResourceManager*.cs
│   │   │   └── HwaSyncManager.cs
│   │   ├── Menu/             # 菜单界面
│   │   │   ├── Home/         # 主菜单 BGM 停止、屏蔽更新提示（始终开启）
│   │   │   ├── Stage/        # 选曲/准备界面、记录·报告卡片、隐藏谱面解锁提示、排行榜 Top 10
│   │   │   ├── Music/        # 曲目单元格封面·标题·标签、试听诊断
│   │   │   ├── Tags/         # 动态虚拟专辑/标签移植（+ Support/）
│   │   │   └── Setting/      # 恢复移动端输入设置窗口（PnlInputMobile）
│   │   ├── Save/             # 清理存档中的虚拟数据并以原版值保护最后选择
│   │   │   ├── DataManagerSavePatch.cs
│   │   │   └── SaveSelectionGuard.cs
│   │   ├── Sandbox/          # 离线沙盒（DLC 解锁·验证绕过开关，阻止官方服务器请求）
│   │   │   ├── OfflineCustomSandbox.cs
│   │   │   └── OfflineNetworkSandboxPatches.cs
│   │   ├── Skin/             # Spine 自定义皮肤（角色·音符）注入
│   │   │   ├── CustomSkinInjector.cs
│   │   │   ├── NoteSkinInjector.cs / NoteSkinRules.cs
│   │   │   ├── SkinFolderRules.cs
│   │   │   ├── SkinInjectPatches.cs
│   │   │   └── SkinNameProbePatch.cs / SpineActionContract.cs
│   │   └── Diagnostics/      # 仅用于观察和日志（不改变游戏行为）：偏移、键音测量（F8）、结算·菜单·排行榜日志
│   │       ├── CollabEndTimeDumpPatches.cs
│   │       ├── DiscordManagerDebugPatches.cs
│   │       ├── GlobalOffsetDiagnostics.cs / HwaChartDiagnostics.cs
│   │       ├── KeysoundProbe*.cs
│   │       ├── OffsetHookPatches.cs
│   │       ├── PnlMenuDebugPatch.cs / PnlRankLoggingPatch.cs / PnlVictoryLoggingPatch.cs
│   │       └── QuizDiagnosticsPatches*.cs
│   ├── Properties/           # AssemblyInfo（程序集元数据·版本；MelonInfo/MelonGame 位于 MainMod.cs）
│   ├── Resources/            # DLL 内嵌资源（tag_icon.png）
│   ├── MainMod.cs            # MelonLoader 入口点（MelonMod）
│   └── muse dash test.csproj # C# .NET 6.0 / Il2CppInterop 项目文件
│
├── docs/                     # 按用途分类的实验/分析文档（含 .en/.ja/.zh-CN 翻译 → docs/README.zh-CN.md 目录）
│   ├── README.md             # 全部文档目录
│   ├── getting-started/      # 入门首读文档
│   │   ├── MODDING_MINDSET.md          # 模组开发中真正重要的东西
│   │   ├── ANALOGIES.md                # 用比喻理解模组结构
│   │   └── MODDING.md                  # 整体模组构建与集成基础
│   ├── architecture/         # 系统结构与代码地图
│   │   ├── ARCHITECTURE.md             # 维护地图及核心流程概要
│   │   ├── AUDIT_2026-11-14.md         # 全面审查的缺陷与修复累积记录
│   │   ├── HANDOVER_NOTES.md           # 详细设计意图·实测记录·死胡同汇总
│   │   ├── MOD_SYSTEM_BLUEPRINT.md     # 整体系统设计图及技术规格书
│   │   ├── CODE_REFERENCE.md           # C# 补丁代码详细分析参考
│   │   └── CAST_AND_CUSTOM_TAG_GUIDE.md # 自定义标签及演出阵容（Cast）控制指南
│   ├── archive/              # 过往的性能·代码审查快照
│   ├── guides/               # 制作·设置·运维指南
│   │   ├── CHECKLIST.md                # 代码修改·发布前的防失误检查清单
│   │   ├── CUSTOM_CHART_GUIDE.md       # 自制谱面环境指南
│   │   ├── CUSTOM_SKIN_GUIDE.md        # Spine 角色·音符自定义皮肤指南
│   │   ├── NOTE_REFERENCE.md           # 音符词典表（类型·UID·预制体·Boss 动作）
│   │   ├── GIMMICK_NOTES.md            # 45 种机制音符词典（画面演出·问答等）
│   │   ├── SCENE_CHANGE_NOTES.md       # 背景（场景）切换音符的编写方法
│   │   ├── DT_RECOMMENDED_TABLE.md     # 各音符系列的 dt 推荐表及校正规则
│   │   ├── BMS_PARSING.md              # BMS 谱面数据分析及解析规格
│   │   ├── MOBILE_TOUCH_AND_INPUT_GUIDE.md # 移动端触控恢复及鼠标/触控桥接规格
│   │   ├── OFFLINE_CUSTOM_SANDBOX_GUIDE.md # 离线沙盒标志设置方法
│   │   ├── DISCORD_RICH_PRESENCE.md    # Discord Rich Presence 集成规格
│   │   └── LOGGING_AND_TROUBLESHOOTING.md # 日志分析及故障排查指南
│   ├── experiments/          # 各功能的实验记录（共 20 篇 → docs/README.zh-CN.md）
│   │   ├── NOTE_EXPERIMENTS.md         # 自定义音符实验方法
│   │   ├── BOSS_EXPERIMENTS.md         # 实时 Boss 替换机制指南
│   │   ├── SCENE_BACKGROUND_SWAP.md    # 场景背景替换原理
│   │   └── UID_INJECTION.md            # 自定义 UID 正式注册及 UI 选择流程整理
│   ├── muse-dash-2/          # 为续作所做的分析
│   │   ├── MUSE_DASH_2_SPECULATIVE_GUIDE.md # 面向 Muse Dash 2（喵斯快跑2）的分析指南
│   │   └── MD2_TAG_RETARGET_MAP.md     # 标签重定向映射分析
│   └── inferred_game_code/   # 基于反编译和实测逆向推断的游戏原始代码
│
├── muse dash test.LogicTests/ # 不依赖游戏、只验证纯逻辑（BMS 解析器等）的测试项目
│
├── SignatureDumper/          # 将游戏的 Il2Cpp 程序集转储为签名存根 .cs 的工具（输出位于被 gitignore 的 Decompiled/）
├── scripts/                  # 进度重置（reset_progress.bat）、场景结构调查（scene_survey.py）
├── tools/                    # 发布自动化（release.ps1）、代码参考对照（check-code-reference.ps1）
│
├── build.bat                 # 自动查找 MSBuild 并构建/部署模组文件（DLL）的脚本
├── CHANGELOG.md              # 各版本更新日志（tools/release.ps1 发布说明的原始来源）
├── run-logic-tests.bat       # BMS 逻辑测试运行脚本
└── README.md                 # 本项目介绍文件
```

---

## ⚙️ Configuration（模组功能设置）

游戏运行一次后，Muse Dash 安装目录下的 `UserData/MelonPreferences.cfg` 文件中会自动生成 `[muse-dash-custom-chart-features]` 分类。将各项改为 `true`/`false`，即可单独控制各项功能。

| 设置键（Entry） | 默认值 | 功能说明 |
|---|---|---|
| `EnableCustomChart` | `true` | 启用自制谱面加载器、内存内 BMS 注入以及实验谱面 HitPoints 预制体安装 |
| `EnableCustomTag` | `true` | 在选曲界面注册“实验模式”自定义标签、虚拟专辑和虚拟曲目。关闭后不会创建该标签，选曲界面与原版相同（需重新启动游戏才会生效，2026-11-21 实机确认）。关闭 `EnableCustomChart` 并不会让标签消失，请单独关闭 |
| `EnableHiddenGuide` | `true` | 在选曲界面显示隐藏谱面解锁条件（例如：多次连按 Master 按钮）。在游戏运行中开关时，请使用 `config.txt` 中的 `히든해금표시`（两者都开启时才会显示） |
| `EnableInputOverlay` | `true` | 显示游戏内实时键盘输入叠加层 HUD |
| `EnableJudgmentBar` | `true` | 在屏幕下方显示判定时间轴可视化图形 UI |
| `EnableDiscordRPC` | `true` | Discord Rich Presence 实时状态同步。关闭后，`DiscordPresenceManager` 的发送和 `DiscordManagerDebugPatches` 的状态拦截 Hook 都会被禁用（[详情](docs/guides/DISCORD_RICH_PRESENCE.zh-CN.md)） |
| `EnableHpTextMod` | `true` | 在战斗体力条上显示文字水印 |
| `EnableAPMod` | `true` | All Perfect 横幅及结算界面处理。关闭后只会跳过 ALL PERFECT 金色横幅的替换，准确率计算覆盖、关卡结束显示以及自制曲目记录保存与此值无关，照常运行（战斗媒体不会在胜利横幅处中断，而是在 `End`/`Exit`/`Release` 时停止） |
| `EnableAllPerfectSound` | `true` | 达成 All Perfect 时将默认的 Full Combo 音效（`sfx_full_combo`）静音，避免与 All Perfect 横幅演出重叠 |
| `EnableAutoPlay` | `true` | 启用自动演奏补丁 |
| `EnableForcePerfect` | `true` | 启用 All-Perfect 参数模式（强制 Perfect 判定） |
| `EnableBattleMedia` | `true` | 启用战斗自定义 BGA 视频/媒体播放器 |
| `EnableSpineSkin` | `true` | 启用 Spine 自定义皮肤纹理/图集运行时注入 |
| `EnableMobileTouch` | `true` | 启用移动端触控操作模式及鼠标-触控桥接功能。要实际生效，还需要 `config.txt` 中的 `모바일터치조작=true`（移动端触控操作，默认 `false`，两者都必须开启） |
| `EnableAgingCurve` | `true` | 启用反应老化曲线诊断娱乐模式 Hook。要实际显示结果卡片，还需要 `config.txt` 中的 `에이징커브진단=true`（反应老化曲线诊断，自 v0.17.12 起默认 `false`） |
| `EnableQuizDiagnostics` | `false` | 输出 `84-0` 问答及问号音符（`001101`/`001102`）方法调用流程的诊断日志（默认 `false` 时不安装 Hook） |
| `EnableVerboseLog` | `false` | 详细输出诊断日志（`LogLevel` 为 `Auto` 时提升为 Verbose）。若检测为 UMPC，`Auto` 将与此值无关地变为 `Error` |
| `ForceChristmas` | `false` | 对官方曲目和全局 `BattleHelper.isChristmas` 项强制应用圣诞主题背景·Boss·音符皮肤条件（自制曲目以各曲目 `info.txt` 的设置优先） |
| `EnableFrameRateLock` | `true` | 将垂直同步和目标帧率固定为下面两个值，并**与游戏的“画面调整”保持同一数值**（v0.18.0）。启动游戏时会把此值写入游戏设置，设置界面中也会如实显示；在游戏界面中修改帧率或垂直同步时，该值会保存到此文件。即使游戏修改了帧率（包括 `FrameRateLimiter` 的 60fps 上限），也会重新覆盖。关闭后遵循游戏设置（需重新启动游戏才会生效） |
| `FrameRateLockVSync` | `true` | 锁定时开启垂直同步。开启后，Unity 将遵循**显示器刷新率**而非目标帧率（120Hz 屏幕为 120fps，60Hz 屏幕为 60fps）。若要精确锁定为 `LockedFrameRate`，请设为 `false` |
| `LockedFrameRate` | `120` | 要锁定的目标帧率（fps）。0 及以下表示不限制。游戏界面的选项为 60·120·240·不限制，其他值（例如 144）虽然会生效，但界面上会显示为其他值（启动时输出 1 行警告） |
| `LogLevel` | `Auto` | `Auto`、`Silent`、`Error`、`Warning`、`Info`、`Verbose` 之一。详细行为见 [LOGGING_AND_TROUBLESHOOTING.zh-CN.md](docs/guides/LOGGING_AND_TROUBLESHOOTING.zh-CN.md) |

> 上表中的 `Enable*` 项属于 **MelonPreferences（功能总开关）**，与在游戏运行中用记事本修改并保存后约 1 秒内生效的 **`save custom key/config.txt`**（按键叠加层·判定条·自动演奏·强制 Perfect·禁止 Fever 充能·影院模式·影院声音（BGA 视频声音，默认关闭）·幽灵音符·在官方曲目中也应用圣诞主题·角色自定义皮肤·移动端触控·隐藏谱面解锁显示）是分开的。同一功能有两个开关时，**两者都必须开启**才会生效（例如：判定条 = `EnableJudgmentBar` + `판정바표시`）。

## ⚠️ 使用账号（在线）时的注意事项

* **自动演奏（`오토플레이=true`）、强制 Perfect（`강제퍼펙트=true`）、禁止 Fever 充能（`피버충전금지=true`）不仅作用于自制曲目，也会作用于官方曲目。** 本模组没有另行阻止被操纵的判定进入分数上传流程，也没有确认它们是否真的会被上传。这可能影响在线排行榜和账号，因此在使用这些功能期间，请断开网络或在离线状态下游玩。
* **开启离线沙盒（`OFFLINE_SANDBOX.txt`）后**，会像拥有全部 DLC 一样进行响应并绕过 DLC 验证。[沙盒指南](docs/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.zh-CN.md)也警告说，如果与服务器上的购买记录比对，账号或排行榜可能会受到处罚。默认值为关闭。
* 自制曲目（`1999-*`）的记录不保存在游戏存档中，而是单独保存在 `record/` 文件夹里，并且在存档之前会过滤掉虚拟曲目项。即便如此，仍建议备份存档文件。

> **已移除的设置（FavGirl）**——实时角色/皮肤切换已在 2026 年 9 月 25 日的更新中正式加入原版，因此已从模组中移除。
> 旧版本生成的下列项目现在不会被任何代码读取，保留无害，也可以删除。
>
> * `MelonPreferences.cfg` 中的 `EnableRealTimeSwap` 键
> * `MelonPreferences.cfg` 中的 `[muse-dash-custom-chart]` 分类（`favGirl`、`conditionalHideScoreDetails`）
> * 游戏文件夹中的 `skins/` 文件夹（`skins.txt`）。它与 Spine 自定义皮肤使用的 `skin test/` 文件夹是不同的，请勿混淆。

---

## 🚀 Quick Start（构建与应用）

### 准备工作

* **已安装 MelonLoader 的 Muse Dash**：模组项目直接引用游戏文件夹中的 `MelonLoader\net6\*.dll` 和 `MelonLoader\Il2CppAssemblies\*.dll`。需要先用 MelonLoader 运行一次游戏，生成 `Il2CppAssemblies`（文档和注释以 MelonLoader 0.7.3 为准）。
* **.NET SDK**：模组以 `net6.0` 为目标并使用 C# 11（`LangVersion 11`），因此需要 .NET 7 SDK 或更高版本；逻辑测试为 `net8.0`，因此**推荐 .NET 8 SDK 或更高版本**。`build.bat` 还会额外查找 Visual Studio 的 MSBuild（若没有，请使用 `dotnet build`）。
* **指定游戏路径**：默认值是作者环境中的 `H:\muse dash hwa`。如果游戏在其他位置，请通过以下两种方式之一指定。
  * `dotnet build`：`-p:GamePath="D:\Steam\steamapps\common\Muse Dash"`
  * `build.bat`：运行前设置环境变量 `GAME_PATH`（`set GAME_PATH=D:\Steam\steamapps\common\Muse Dash`）

### 构建

运行位于项目根目录的 `build.bat`，会自动查找系统中的 MSBuild 执行构建，然后一次性完成向游戏路径 `Mods` 文件夹的部署及有效性验证。（给 `build.bat` 加上 `release` 参数即为 Release 构建；脚本末尾有 `pause`，在自动化流程中会停住。）

```powershell
# 手动构建时（如果游戏路径不是默认值，请添加 -p:GamePath）
dotnet build "muse dash test\muse dash test.csproj" --configuration Debug -p:GamePath="D:\Steam\steamapps\common\Muse Dash"
```

* **构建产物**：`muse dash test/bin/Debug/net6.0/muse-dash-custom-chart.dll`（Release 构建时为 `bin/Release/net6.0/muse-dash-custom-chart.dll`）
* **应用位置**：Muse Dash 安装文件夹中的 `Mods/` 目录。**`dotnet build` 在构建完成后也会自动复制到此文件夹**（csproj 中的 `DeployToMods`）。如果复制失败，输出的将不是 `[AutoDeploy] Successfully deployed`，而是 `배포 실패`（部署失败）警告。即便如此，构建后仍请亲眼确认文件夹中确实有该文件（[CHECKLIST.zh-CN.md](docs/guides/CHECKLIST.zh-CN.md)）。
* `Mods/` 中只能有**一个**本模组的 DLL。MelonLoader 会加载文件夹中的所有 `.dll`。

---

## 🧪 逻辑测试

模组本体引用了 IL2CPP 程序集（`Il2CppAssemblies`），因此无法在游戏之外加载。
作为替代，只把不依赖游戏的纯逻辑（`Bms/` 全部、`HwaManifestLoader`、偏移判定、`DBStageInfoExperimentChart.Schema`、`ScenePatchHelpers`、`Core/` 中的 `AccuracyMath`·`AgingCurveAnalyzer`·`AgingCurveModels`·`ForcePerfectRules`·`JudgmentBarRules`·`OfflineSandboxRules`·`CustomRecordStore.Serialization`·`PlayRecordMerge`·`RecordArchive`·`ChartFingerprint`·`CustomQuizQuestionParser`·`GameVersionCheck`·`LogFormatRules`·`TextFileDecoder`·`TextNormalizer`·`MusicDecimalText`·`SongAudioFiles`·`HiddenUnlockText`·`FileStampCache`·`AtomicFile`·`EmbeddedResource`·`FeatureGuard`·`CustomContentIds`·`SaveSelectionRules`·`TagRefreshRules`·`SafeAccess`·`UnlockAllMasterGuard`·`ModInfo`·`ModLogger`·`ModLogMessageHandler`，以及 `Patches/Skin/` 中的 `NoteSkinRules`·`SkinFolderRules`）以**源文件链接**的方式放入单独的测试项目，在没有游戏的情况下进行验证。（目前共 325 个测试；由于使用自带的运行器，不是用 `dotnet test`，而是用下面的命令运行；GitHub Actions CI [`.github/workflows/logic-tests.yml`](.github/workflows/logic-tests.yml) 会在每次推送/PR 时运行。）

```powershell
.\run-logic-tests.bat
```

```powershell
# 只运行特定测试（名称部分匹配）
.\run-logic-tests.bat BmsWavParser
```

* **验证对象**：`BmsParser`（头部/通道→轨道/tick·时间计算）、`BmsWavParser`（UID `zzxxyy` → NoteType·Boss 动作映射）、`BmsDtTable`（推荐 dt 表·校正日志格式）、`BmsBossSwapPlanner`（out→in Boss 替换）、`BmsNoteMatcher`（长按/连打配对）、`BmsChartSet`（各难度谱面·宿主替代）、`AccuracyMath`、`CustomRecordStore.Serialization`、`GameVersionCheck`、`TextNormalizer`、`NoteSkinRules`/`SkinFolderRules` 等
* **无外部包**：不依赖 NuGet，仅通过 `dotnet run` 即可运行，`MelonLogger` 由存根替代。

---

## 🤝 Contributors（贡献者）

* **[Hwa-young-wang](https://github.com/magjangin)** - Lead Modder / Admin
* **[Gemini（Antigravity）](https://gemini.google.com)** - AI Coding Assistant
* **[Claude](https://anthropic.com)** - AI Coding Assistant
* **[Codex](https://openai.com)** - AI Coding Assistant
