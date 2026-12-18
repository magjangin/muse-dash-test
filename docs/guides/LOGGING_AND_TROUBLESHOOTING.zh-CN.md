[한국어](LOGGING_AND_TROUBLESHOOTING.md) · [English](LOGGING_AND_TROUBLESHOOTING.en.md) · [日本語](LOGGING_AND_TROUBLESHOOTING.ja.md) · [简体中文](LOGGING_AND_TROUBLESHOOTING.zh-CN.md)

> 本文档为韩语原版的翻译。

# 日志与故障排查指南

本文档整理了如何阅读 Mod 输出的日志，以及出现问题时应先从哪里排查。

## 最先查看的日志

测试时最先确认的日志如下：

```text
[PatchInstaller] 패치 클래스 N개를 적용했습니다.
[PatchHealth] 패치 대상 N개 전부 정상 해석되었습니다.
모드가 로드되었습니다.
[Config] 설정 적용 | 활성 옵션: 판정바, 시네마, ...
[CustomSong] 커스텀 곡 N곡 로드 완료 (채보 M곡)
[Chart] 커스텀 곡 주입 ▶ 「제목」 (uid, 폴더: 폴더명) | Master | 채보: chart.bms (N노트)
[Media] 레디·고 감지, 커스텀 미디어 주입을 시작합니다 ▶ 「제목」 (uid, 폴더: 폴더명)
[Media] 배틀 BGM 주입 ▶ 「제목」 (uid, 폴더: 폴더명) | 파일: bgm.ogg (m:ss)
[Media] 배틀 BGA 준비 ▶ 「제목」 (uid, 폴더: 폴더명) | 파일: bga.mp4
Il2Cpp.Boss.InitBossObject: ... 적용 -> name=..., scene=...   (存在 Boss 的谱面时)
```

只要能看到以上全部日志，就可以认为 Mod 已正常加载，且谱面/Boss 钩子大多正在工作。上述各行均在默认日志级别（Info）下输出。**诸如 `씬이 로드되었습니다`、`[ExperimentChart] 적용 건너뜀`、`실험 노트 추가:`、`PnlPreparation.OnEnable: 곡 이름=…` 等行仅在 `LogLevel = "Verbose"` 时输出**（参见下文“日志过多时”），因此没看到不要直接断定失败。在被识别为 UMPC 的设备上，`LogLevel = "Auto"` 会取 `Error`，因此上面大部分行都不会出现。

## 各条日志含义

| 日志 | 级别 | 含义 |
| --- | --- | --- |
| `[PatchInstaller] … 패치를 걸지 않았습니다` | Warning | 因游戏更新，该补丁主体在当前游戏中无法编译；后面的异常信息即为消失的成员名。 |
| `[PatchInstaller] … 클래스 단위 적용이 실패해 메서드별로 다시 걸었습니다` | Warning | 编译与目标解析通过，但 Harmony 在按类挂载阶段失败（如原参数名变化）。已剥离部分挂载并改为按方法重挂，仅剔除失败方法；括号内为失败原因。 |
| `[Sync.BGA] 음악 시작에 맞춰 BGA 재생 시작` / `오차가 커서 시크` | Info | 每曲一行，说明 BGA 视频已对齐 BGM 位置起播 / 异常征兆（偏差超过 0.5 秒触发跳转）。每 30 秒输出一次的 `최근 30초 BGA-BGM 오차` 摘要为 **Verbose**（自 2026-11-23 起）。 |
| `[GameVersion] 게임 6.7.0 (검증 버전과 같음)` | Info | 当前运行的游戏版本及 MelonLoader 版本（0.7.3）与实机验证环境一致。若游戏版本、`GameAssembly.dll` 大小或 MelonLoader 版本不同，将变为 Warning，需核对 [CHECKLIST.zh-CN.md](CHECKLIST.zh-CN.md) 第 5 节。 |
| `모드가 로드되었습니다.` | Info | MelonLoader 已正常加载 DLL。 |
| `[CustomSong] 커스텀 곡 N곡 로드 완료 (채보 M곡)` | Info | 启动时扫描 `hwa/` 的 1 行摘要；每曲 `[uid] 채보 등록:` 行为 **Verbose**。 |
| `씬이 로드되었습니다` | **Verbose** | 检测到 Unity 场景切换。 |
| `DBStageInfo.SetRuntimeMusicData 호출됨` | **Verbose** | 游戏生成了运行时谱面数据（官方曲也会记录；默认级别下仅自定义曲会输出下方 `[Chart] 커스텀 곡 주입` 行）。 |
| `[Chart] 커스텀 곡 주입 ▶ …` / `[ExperimentChart] 적용 시작`·`건너뜀` | Info / **Verbose** | 进入战斗的自定义曲标题、UID、文件夹、难度、BMS 文件及音符数 1 行摘要为 Info；内部判定原因、原索引详情与原版曲跳过为 **Verbose**。 |
| `[ExperimentChart.Dt] 'dt를 권장 표로 고치기' 활성화/비활성화` | Info / Warning | 根据 `info.txt` 设置输出以推荐表覆盖的音符 `_dt` 数量、显式 `비활성화` 时的校正对象预览或越界 `_dt` 告警（[DT_RECOMMENDED_TABLE.zh-CN.md](DT_RECOMMENDED_TABLE.zh-CN.md)）。 |
| `실험 노트 추가` | **Verbose** | 单个音符已实际写入 `MusicData`（每个音符一行，故仅在 Verbose 保留）。 |
| `[Media] 배틀 BGM 주입 ▶ …` / `배틀 BGA 준비 ▶ …` | Info | 各自输出 1 行战斗注入曲目标识及实际加载的 `.ogg`（时长）/ `.mp4` 文件名。 |
| `PnlPreparation.OnEnable: 곡 이름=…` 等（`LogCompact`） | **Verbose** | 在准备界面读到的曲目信息。旧文档提及的 `PnlStage.ChangeFinalMusic` 日志现已不存在。 |
| `Boss.InitBossObject 호출` | **Verbose** | 实际 Boss 对象初始化开始（局内每次切换 Boss 都会打印，已降级至 Verbose）。 |
| `Boss.InitBossObject: … 동적 보스 매핑 적용` | Info | 已根据 BMS 首个 `in` 音符确定 Boss 名称/场景。 |
| `Boss.InitBossObject: 변경 건너뜀` | **Verbose** | 未应用自定义谱面的场次（如官方曲），故未改动。 |
| `Boss.InitBossObject 완료` | **Verbose** | Boss 名称/场景决策结束。 |

## 看不到音符时

### 1. 确认是否打印了 `실험 노트 추가`

首先需将 `LogLevel = "Verbose"` 才会出现该行。若仍不出现，可能是 `DBStageInfo.SetRuntimeMusicData` 尚未调用、该曲跳过了自定义谱面（`[ExperimentChart] 적용 건너뜀`），或 `ExperimentNotes` 数组存在语法问题。（`ExperimentNotes` 仅在该曲没有 BMS 时使用；有 BMS 的曲目请看 `[ExperimentChart.Bms] BMS 변환 완료` 行。）

查看位置：

```text
muse dash test/Patches/Chart/DBStageInfoPatch.cs
```

核查项：

- `ExperimentNotes` 数组中是否包含目标条目
- 行尾逗号是否遗漏
- `StartTick` 是否在游玩区间内
- `SourceNoteIndex` 是否在原列表范围内

### 2. 检查日志中的 `uid`、`type`、`pathway`、`prefab`

示例：

```text
실험 노트 추가: 공중 일반 #1/1, objId=1, tick=15, dt=1.47, showTick=13.53, speed=5, uid=051004, type=1, pathway=1, prefab=051004_air_nor_1
```

核对项：

| 字段 | 检查 |
| --- | --- |
| `uid` | 是否为预期 UID |
| `type` | 是否符合音符种类 |
| `pathway` | 地面/空中（`0`/`1`）是否正确 |
| `prefab` | 是否匹配实际资源名 |
| `dt` | 是否过大或异常为 `0` |
| `showTick` | `tick - dt` 是否为预期值 |

### 3. 确认是否只改了 `Uid`

只改 UID 可能导致外观或逻辑被原音符带偏。通常建议一并对齐以下字段：

- `Uid`
- `NoteType`
- `Pathway`
- 需要时填写 `PrefabName`
- 红心/音符需设 `KeyAudio`
- 长按/沙袋需设 `Length`

## 长按音符异常时

长按并非单个音符，而是包含 start、middle、end 多行。若不设 `IsLong=true` 而仅指定 `NoteType=3` 可能结构残缺。

正常示例：

```csharp
new ExperimentNoteSpec
{
    Label = "롱 테스트",
    Uid = "050201",
    NoteType = 3,
    Pathway = 0,
    IsLong = true,
    StartTick = 25.0,
    Length = 2.0
},
```

核对项：

- 是否设了 `IsLong=true`
- `Length` 是否大于 0
- `StartTick + Length` 是否在正常游玩区间内
- 日志中是否成对出现 start/end

## 沙袋 / `type 8` 异常时

沙袋与长按不同，按单槽位带时长结构处理，应使用 `IsMul=true` 而非 `IsLong=true`。

正常示例：

```csharp
new ExperimentNoteSpec
{
    Label = "샌드백",
    Uid = "020401",
    NoteType = 8,
    Pathway = 0,
    IsMul = true,
    StartTick = 32.0,
    Length = 1.2
},
```

## Boss 不出场时

Boss 问题分两步排查：

### 1. 是否注入了 Boss 动作触发器

使用 BMS 谱面的曲目中必须包含登场音符（WAV UID 后 4 位为 `0101`，如 `010101_…wav`）；无 BMS 的曲目则需在 `DBStageInfoPatch.cs`（`Patches/Chart/`）的 `ExperimentNotes` 中加入 `BossAction="in"`。

`ExperimentNotes` 示例：

```csharp
new ExperimentNoteSpec
{
    Label = "보스 등장",
    Uid = "050101",
    NoteType = 0,
    Pathway = 0,
    BossAction = "in",
    StartTick = 15.0
},
```

日志应出现的值：

```text
prefab=empty_000
type=0
dt=0
showTick=15
```

`empty_000` 是动作触发器而非 Boss 模型，屏幕上不显示像音符一样的物体属于正常现象。

### 2. 实际 Boss 预制体是否已切换

Boss 名称与场景由 BMS 谱面中首个 `in` 音符决定（[BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs)）。

日志：

```text
Il2Cpp.Boss.InitBossObject 호출: name=..., scene=..., isLast=..., instance=...
Il2Cpp.Boss.InitBossObject: BMS 첫 'in' 노트를 통한 동적 보스 매핑 적용 -> name=0601_boss, scene=6
```

`호출` 与 `변경 건너뜀` 仅在 `LogLevel = "Verbose"` 输出。若 Info 下没有 `… 매핑 적용` 或 `완료` 请切换至 Verbose；若只有 `변경 건너뜀` 说明本局未开启自定义谱面，两者均无则说明 BMS 中没有有效的 `in` Boss 音符（`BossName`/`BossScene`）（旧版静态 `BossRewriteRules` 回退数组已移除）。

## 曲目标题/曲师不更新时

曲目标题、曲师与谱师显示以 `hwa` 曲目文件夹 `info.txt`（清单）为优先，由 `PnlMusicOverride.cs`（`Patches/Menu/Music/`）写入界面文本。修改标题请改 `info.txt` 的 `커스텀곡제목`/`커스텀아티스트`/`레벨디자이너`，不要改代码。仅当清单查找全部失败时才会显示 `PnlMusicOverride` 的回退常量（`ExperimentTitle = "Custom Chart"` 等）。（`EnableSongTitleExperiment` 为常量 `true`，并非可关闭的开关。）

核对项：

- `LogLevel = "Verbose"` 下是否打印 `[SongTitleOverride] 화면 텍스트 적용(WRITE)`
- 是否读入了 `info.txt`（Info 启动时打印 1 行 `[HwaResourceManager] 커스텀 곡 폴더 N개 로드 완료` 摘要与未知键告警；各曲 `[uid] 채보 등록:` 与读取字段全貌在 `LogLevel = "Verbose"` 的 `manifest 파싱 완료` 行）
- 文本是否隐藏在另一个子对象名称下

选曲界面与准备界面可能采用不同 UI 结构；若一个界面变了而另一个没变，可能需要补充该界面的文本对象候选名。

候选名称数组：

```csharp
TitleTextObjectNames
ArtistTextObjectNames
LevelDesignerLabelTextObjectNames
LevelDesignerNameTextObjectNames
```

## 音乐剪辑名称异常时

刚触发 `PnlStage.ChangeMusic` 后，剪辑可能仍看似上一首歌或菜单 BGM，应以准备界面侧日志（仅 `LogLevel = "Verbose"` 输出）为准：

- `PnlPreparation.GameStart: 곡 이름=…, 음악 클립=…`
- `PnlPreparation.OnBattleStart: …`
- `PnlPreparation.OnEnable: …` / `…Delay`（0.25 秒、1 秒后重试）

（旧文档提及的 `PnlStage.ChangeFinalMusic` 日志现代码已无。）

音频剪辑查找走两条路径：

1. 在面板实例字段/属性中查找 `AudioClip` 或 `musicClip`、`demoMusic`、`bgm`、`audio` 名称
2. 在场景 `AudioSource` 中查找正在播放或类似音乐的剪辑

点击音或音效依据 `click`、`sfx`、`button` 名称过滤排除。

## 准确率计算或 All Perfect 横幅异常时

若 All Perfect 判定或结算界面的金色横幅演出未生效，请检查以下日志与配置：

> [!NOTE]
> **当 `EnableAPMod = false`（`MelonPreferences`）时，仅跳过 `"ALL PERFECT !"` 金色横幅替换与 `AddScore`/`IsFullCombo` 钩子。** 自定义谱面准确率覆盖（`GetAccuracy`/`GetTrueAccuracy`/`GetTrueAccuracyNew` 补丁及 `ActiveTarget` 获取）、结算界面状态清理（`HywStageManager.MarkStageEnded`）以及**自定义曲成绩保存（`CustomRecordStore.SaveResult`）**即使关闭 `EnableAPMod` 也会正常运行。

### 1. 检查准确率调试日志
该日志每次调用 `GetAccuracy` 都会打印，因此**仅在 `LogLevel = "Verbose"` 时**输出（参见下文“手动设置日志级别”一节）。切换为 Verbose 后确认结算时控制台是否有类似日志：
```text
[APMod.Debug.Accuracy] m_MusicCount=0, m_PerfectResult=351, m_GreatResult=0, m_MissResult=0, m_CoolResult=0, m_HitCount=351, m_LongPressCount=10, m_LongPressHitCount=10, m_EnergyCount=0, GetAccuracy()=0.854000, GetTrueAccuracy()=0.914062, GetTrueAccuracyNew()=0.854015
```
* **核对要点**：
  * 必须 `m_GreatResult`、`m_MissResult`、`m_CoolResult` 全为 0 且实际准确率（`GetTrueAccuracyNew()`）为 100% 才满足 All Perfect 条件（若因游戏更新导致反射查询失败，计数会变为 `AccuracyMath.UnreadableJudgeCount` 即 `-1` 而不被误判为 AP，仅在写回存档时规范化为 `0`）。
  * 在 `LogLevel = "Verbose"` 下通过 `[APMod.Accuracy] Custom chart note counts: Standard=..., Gears=..., Hearts=..., BlueNotes=...` 交叉校验自定义谱面各类音符统计是否正确。

### 2. 检查 HUD 字体缓存状态
达成 All Perfect 时为了绘制金色横幅，需要动态缓存局内主分数字体（`LuckiestGuy-Regular_150_115`）：
```text
[APMod.Debug.Font] HUD 폰트 캐싱 시도 시작 - ...
[APMod.Debug.Font] 일반 폰트 획득 완료: 'LuckiestGuy-Regular_150_115'
```
* **异常现象**：字体缓存失败导致仍显示原版 `"FULL COMBO"` 横幅，或金色文字的描边/样式错乱。
* **排查方法**：检查是否在 `PnlBattle.instance.currentComps.scoreValue` 于局内激活前就过早发起查询，并确认字体获取日志至少成功打印过一次。

## 日志过多时（日志级别控制与 UMPC 优化）

自 v0.10.0 起内置了**硬件自动检测（`DeviceDetector`）**与**动态日志级别控制（`ModLogger`）**系统。

### 1. UMPC（掌机）环境自动静音（Auto 模式）
* **背景**：ROG Ally、Steam Deck、Legion Go 等 UMPC 设备采用低功耗（TDP 15~25W）与共享内存架构，在游戏循环或谱面解析（数百组长按/沙袋配对）时频繁控制台渲染与磁盘 I/O 可能造成瞬间卡顿/掉帧。
* **机制**：启动检测到 UMPC 时，日志级别自动降至 **`Error`**（仅致命错误）。
* **单一入口（`ModLogger`）**：Mod 内部所有日志均经过 `ModLogger.Msg/Warning/Verbose/Error`，低于当前级别时直接跳过控制台渲染与文件 I/O，日常游玩保持安静。
* **同步跳过字符串拼接**：以 `ModLogger.Msg/Warning/Verbose($"...")` 插值字符串方式调用时，由专用处理器（`ModLogMessageHandler`）接收，在级别关闭时既不构造字符串也不求值 `{...}` 内表达式——因此切勿在日志插值孔位中放入“不打日志也必须执行的逻辑”。（过去在判断级别前就先拼出字符串，导致默认设置下也会每次构造并丢弃 125 处 Verbose 字符串。）
* **参考**：v0.10.0 曾尝试用 Harmony 全局拦截 `MelonLogger`，但在 MelonLoader 0.7.3 上因托管方法重定向抛 NRE 失效；若启动日志出现 `Failed to HarmonyInit PatchAll: muse_dash_test.MelonLoggerInterceptor` 即为该旧版，现已移除。

### 2. 手动设置日志级别（`MelonPreferences.cfg`）
可在 `UserData/MelonPreferences.cfg` 的 `[muse-dash-custom-chart-features]` 节直接修改 `LogLevel`：

```toml
[muse-dash-custom-chart-features]
LogLevel = "Auto" # "Auto", "Silent", "Error", "Warning", "Info", "Verbose"
```

| 值 | 说明 | 输出范围 |
|---|---|---|
| **`Auto`**（默认） | 自动识别设备 | UMPC 为 `Error`，常规 PC 为 `Info`（开启 `EnableVerboseLog=true` 时为 `Verbose`） |
| **`Silent`** | 完全静音 | 拦截包含错误、警告、消息在内的全部日志 |
| **`Error`** | 仅错误 | 仅输出致命异常与崩溃错误 |
| **`Warning`** | 警告 + 错误 | 仅输出警告与错误 |
| **`Info`** | 常规信息 | 包含基础状态提示与状态变更消息 |
| **`Verbose`** | 详细诊断 | 输出包含内部调试详情在内的全部日志 |

### 3. 调试转储开关
以下是在代码中开关的开发用诊断标志，日常游玩请保持默认值：

| 位置 | 默认值 | 说明 |
| --- | --- | --- |
| `DBStageInfo_SetRuntimeMusicData_Patch.DebugExperimentNotes`（`DBStageInfoPatch.cs`） | `false` | 改为 `true` 重编后会在 Info 详细打印音符生成前后状态及调用栈。 |
| `SpineActionContract.DumpEnabled`（`Patches/Skin/SpineActionContract.cs`） | `false` | 改为 `true` 重编后会将战斗角色动作与动画列表以 txt 转储至 `spine contract/` 文件夹；关闭时连目录都不建。 |
| `GameMusicScene_InitTimer_Patch` / `GameMusicScene_PreLoadEnemy_Patch` | `ModConfig.EnableCustomChart` + `LogLevel` | `InitTimer` 在延长计时器时打 `Info`，`PRE frame` 与场景片段检查打 `Verbose`；`PreLoadEnemy` 受 `EnableDebugLogs => ModLogger.IsLevelEnabled(ModLogLevel.Verbose)` 守卫控制，仅在 **Verbose** 时扫描。 |

> `DumpMusicList` 是函数而非开关，**仅在 `LogLevel = "Verbose"` 时**加载官方曲目会扫描原谱面未登记音符（01~12 场景之外或特殊类型，供 README“特殊机制曲目扫描”研究用）。旧文档提及的 `DumpStageBattleComponentProperties`/`DumpStageInfo` 已移除，`StageBattleMusicDataDump` 因无调用方也已删除。因其会反射深度遍历 `StageBattleComponent` 触及 [CHECKLIST.zh-CN.md](CHECKLIST.zh-CN.md) 的“深度遍历诊断”条目，如确需使用可从提交 `e896584` 的 `StageBattleComponentPatch.cs` 恢复并保持默认关闭。

### 4. 按键音漏音监测（`[KeysoundProbe]`，局内按 `F8`）
仅用于观察的探针（`KeysoundProbe`），用于排查“明明击打了却感觉没听到打击音”的原因，不会改变任何音频行为。
* **自 2026-12-10 起仅限 Verbose**：仅当 `LogLevel` 为 `Verbose`（或 `EnableVerboseLog = true`）时才挂载钩子、输出摘要与响应 `F8` 转储；平时零采样零日志。如需开启，请调高级别并**重启游戏**（挂载在启动时决定）。卡顿摘要（`[HitchProbe]`）出于同样原因也仅限 Verbose（修改级别即时生效）。
* **对局结束摘要**：双押同帧撞音（`sameFrameConflict`）、未能送达 Unity `AudioSource`、刚播放即被停止等情况，每局结束会在 Verbose 留 1 行 `[KeysoundProbe]` 摘要（怀疑漏音时标注 `키음 누락 의심 N건`）。
* **实时手动转储（`F8`）**：战斗中按键盘 **`F8`** 会立刻将最近 16 条按键音事件及当前音源状态转储到日志。

## 构建失败时

### NuGet.Config 访问报错

沙盒环境下可能因无权访问用户 NuGet 配置而报错：

```text
Access to the path 'C:\Users\...\AppData\Roaming\NuGet\NuGet.Config' is denied.
```

此时请在普通 PowerShell/终端中构建，或在具备访问权限的环境中运行。

### 引用 DLL 报错

`.csproj` 通过通配符直接引用游戏安装目录（`$(GamePath)`）下的 DLL（不使用 `HintPath`）：

```text
$(GamePath)\MelonLoader\net6\*.dll
$(GamePath)\MelonLoader\Il2CppAssemblies\*.dll
```

`GamePath` 默认值为作者环境的 `H:\muse dash hwa`。若游戏在其他路径，请按如下方式指定：

```text
dotnet build "muse dash test\muse dash test.csproj" -p:GamePath="D:\Steam\steamapps\common\Muse Dash"
set GAME_PATH=D:\Steam\steamapps\common\Muse Dash    ← build.bat 用（运行前设置）
```

若找不到引用 DLL，请检查：

- `GamePath`（或 `GAME_PATH`）是否为真实游戏安装目录
- 是否已安装 MelonLoader 并至少启动过一次游戏生成 `Il2CppAssemblies`
- 是否存在 `MelonLoader\net6` 与 `MelonLoader\Il2CppAssemblies` 文件夹

构建完成后 `.csproj` 中的 `DeployToMods` 目标会自动将 DLL 复制到 `$(GamePath)\Mods`。复制失败时（如游戏运行中文件被占用）会打印 `[AutoDeploy] 배포 실패` 告警，建议养成构建后肉眼核查 `Mods` 文件夹的习惯。

## 改动后的基本验证顺序

1. 运行 `dotnet build "muse dash test\muse dash test.csproj"` 构建。
2. 将 DLL 部署至 Muse Dash 的 `Mods` 文件夹。
3. 启动游戏，确认日志中出现 `모드가 로드되었습니다.`。
4. 在选曲界面确认 `PnlStage` 相关日志。
5. 开局后确认 `DBStageInfo.SetRuntimeMusicData` 与 `실험 차트 적용 완료`。
6. 若为音符实验，以 `LogLevel = "Verbose"` 检查 `실험 노트 추가` 日志中的 UID/type/pathway/prefab。
7. 若为 Boss 实验，检查 `Boss.InitBossObject: … 적용`（`동적 보스 매핑 적용` 或 `Static 폴백 변경 적용`）。
8. **务必走通回退路径。** 只测正常带 BMS 的曲目会漏测回退逻辑；请清空曲目文件夹或选无 BMS 槽位实际打进战斗（[CHECKLIST.zh-CN.md](CHECKLIST.zh-CN.md)）。

## 看似并非 Mod 导致的报错

控制台出现红字时未必是 Mod 代码引发。以下报错经追踪判定（或暂按此结论搁置）为游戏本体问题，再遇到时请先从这里排查：

### 怪盗凛 + Bad Apple：`GirlActionController.GhostDisappear` NRE（搁置，2026-09-27）

**症状** — 游玩途中控制台打印一次以下报错：

```text
[ERROR] [Il2CppInterop] During invoking native->managed trampoline
System.NullReferenceException: Object reference not set to an instance of an object.
  at DG.Tweening.ShortcutExtensions.DOFloat (UnityEngine.Material target, ...)
  at GirlActionController.GhostDisappear (System.Single dt)
  at GirlActionController.GhostAttack (...)
  at GirlActionController.AttackQuick (...)
  at AttacksController.PlayAttackAnim / ShowAttackEffect / ShowAttack (...)
  at GameLogic.GameTouchPlay.TouchResult (...)
```

**触发条件** — 仅当三者同时满足时触发：

- 角色：怪盗凛（“双面怪盗”，战斗对象 `thief_girl_battle(Clone)`）
- 曲目：Bad Apple!! feat. Nomico（`42-0`）
- 输入：按住长按期间击打另一侧单音符——本体被长按占用而由分身代打的瞬间（`GhostAttack`）。长按+单音符系游玩肉眼确认，日志不会标出具体哪个音符触发，这也是某局第 29 秒即首次报错而另一局在 74~75 秒才报错的原因。

**实测**（2026-09-27，游戏 6.7.0）

| 角色 | 曲目 | Mod 设置 | 结果 |
| --- | --- | --- | --- |
| 怪盗凛 | Bad Apple | 常规设置（强制 Perfect 开启） | 报错 |
| 怪盗凛 | Bad Apple | 强制 Perfect 关闭 | 报错 |
| 怪盗凛 | Bad Apple | 全部功能关闭（`MelonPreferences.cfg` 全 `Enable*` + `config.txt` 开关） | 报错 |
| 怪盗凛 | Bad Apple | 常规设置 + 下方第 3 项诊断守卫构建 | 报错 8 次，**顺利打完至结算界面** |
| 怪盗凛 | `0-40`（通关）、`74-4`、`48-8` | 常规设置 | 无报错 |
| `black_girl` | Bad Apple | 常规设置（含皮肤注入） | 通关，无报错 |

**并非崩溃。** 游戏从未自行闪退。前三局是因为看到红字后手动暂停退出（`Player.log` 中留有 `PnlBattle.OnPauseClicked` 之后的正常退出流程）。打到底的一局里每次长按+单音符都会报错（共 8 次，间隔 3~4 秒），但歌曲未中断且正常进入结算界面；分身是否从画面正常消失尚未确认。

**判定倾向游戏本体的依据与局限**

- 异常发生位置在游戏自身代码，而 Mod 中并无针对怪盗凛的专门代码。
- 关闭所有功能依然复现。当时（v0.16 之前）即使关闭功能 `PatchInstaller` 也会全量挂载 Harmony 补丁，因此 `TouchResult` 钩子仍在，红字是 Il2CppInterop 打印了穿过该钩子的异常（如今主要可选功能已由 `Prepare()` 门控在禁用时不挂载）。**但因未拆掉 Mod DLL 在纯原版下复测，尚不能 100% 定论。**

**游戏代码线索**（`Decompiled/`）

- 分身淡出材质数组 `GirlActionController.ghostMtrl` 存在空槽——怪盗凛该数组**长度为 1 且唯一的这一格为空**。
  诊断日志：`[GhostGuard] 분신 머티리얼 빈 칸 1/1개 (목록=[0]=(빈 칸)), obj=thief_girl_battle(Clone), uid=42-0`。
  `DOFloat` 上来就访问 `target` 材质，因此抛出 NRE。
- Bad Apple 另有专属逻辑：长按由 `TouhouLogic.ReplaceBadAppleLongPress(ref MusicData)` 与 `SetLongCatchColor` 处理，剪影替换由 `GameMainSpecialLogic.BadAppleLogic` 及 `ReplaceTools`/`ReplaceSpine`/`ReplaceSkeletonCustomMaterials` 负责，各角色还带有 `CharacterEnterConfig.isReplaceBadapple` 标志。

**日后复查步骤**

1. 暂时移出 `Mods/muse-dash-custom-chart.dll` 并按相同条件游玩；若仍报错，会在 `%USERPROFILE%\AppData\LocalLow\PeroPeroGames\MuseDash\Player.log` 中留下 `GhostDisappear`，即可实锤为原版 Bug。
2. 观察分身是否残留在画面上；若画面正常，实际影响仅止于控制台红字。
3. 若由 Mod 侧拦截，**“用同数组内的存活材质填充空槽”方案走不通**（怪盗凛唯一一格就是空的，无可用材质）。剩余方案各有代价：
   - 用 Finalizer 吞掉异常：红字会消失，但 `GhostDisappear` 后续（补间序列与完成回调 `_GhostDisappear_b__50_0`）无法执行，可能导致分身残留。
   - 用分身渲染器当前材质填充：若该材质与本体共用图集材质，可能连带让本体一并淡出。
   `GhostDisappear` 为 public 非虚方法，不受 [检查清单](CHECKLIST.zh-CN.md) 中 IL2CPP 补丁陷阱影响。

眼下只需避免用怪盗凛游玩 Bad Apple 即可规避。

## 存档数据位置与进度重置

Muse Dash 的真实账号进度分两处保存：

| 位置 | 内容 | 备注 |
| --- | --- | --- |
| `HKCU\Software\PeroPeroGames\Muse Dash`（及 `MuseDash` 键） | 分辨率、语言、画质选项等 Unity `PlayerPrefs` 设置 | 虽含 `Account_h362646116` 等键值，但并非通关进度的最终来源 |
| `%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav` | 真实账号进度（通关记录、最高分、解锁状态等） | **通过 Steam Cloud 同步** |

在 `DataManagerSavePatch.cs` 的 `DataManager.Save()` 补丁中打印 `Application.persistentDataPath` 会得到 `C:\Users\...\AppData\LocalLow\PeroPeroGames\MuseDash`，但那里只有日志和缓存，没有真实存档——真正存档位于上表的 `.sav` 路径。

### 彻底重置进度步骤

1. **先在 Steam 客户端关闭云存档同步。** 库 → 右键 Muse Dash → 属性 → 更新选项卡 → 取消勾选“为 Muse Dash 启用 Steam 云同步”。
   - 若跳过此步仅删除本地 `.sav` 或注册表，启动游戏瞬间 Steam Cloud 会立刻重新下载覆盖还原。
2. 删除（或备份后删除）`%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav`。
3. （可选）一并删除 `HKCU\Software\PeroPeroGames\Muse Dash` 与 `MuseDash` 注册表项。
4. 启动游戏确认是否像新账号一样从头开始。
5. 确认无误后再开启云同步，新建的空存档会上传并覆盖云端。

由于后续可能需要恢复，删除前始终建议先备份 `.sav` 与注册表项（`reg export`、文件拷贝）。
