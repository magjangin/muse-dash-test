[한국어](MOD_SYSTEM_BLUEPRINT.md) · [English](MOD_SYSTEM_BLUEPRINT.en.md) · [日本語](MOD_SYSTEM_BLUEPRINT.ja.md) · [简体中文](MOD_SYSTEM_BLUEPRINT.zh-CN.md)

> 本文档为韩语原版的翻译。

# Muse Dash Custom Chart Mod - 综合系统设计图与技术规格书 (Mod System Blueprint)

本文档是一份主技术规格书，清晰梳理了 `muse-dash-custom-chart` 模组的整体运行机制、补丁 Hook 地图、核心数学公式以及数据流向。

---

## 1. 系统架构与数据流 (Master Architecture & Data Flow)

模组从 MelonLoader 初始化开始，经由 Harmony Hook 安全控制涵盖游戏内数据库加载、战斗游玩到存档文件保存的全过程。

```mermaid
graph TD
    MelonLoader[MelonLoader 初始化] --> MainMod["MainMod 加载 (ModInfo.Version)"]
    MainMod --> PatchInst["PatchInstaller: 经 Prepare/预 JIT 验证后应用补丁"]
    PatchInst --> Diagnostics[PatchHealthCheck: 模组加载时检查补丁完整性]
    MainMod --> Preload[HwaResourceManager: 预读取 hwa 文件夹与 info.txt 元数据]
    
    subgraph 1. 数据库与专辑注入
        Preload --> CustomTag[CustomTagRegistry: 注入虚拟专辑/曲目记录并创建 1999-0 分类标签]
    end
    
    subgraph 2. 谱面加载与音符分析
        SelectSong[选曲并开始] --> DBStageExp[DBStageInfoPatch: 通过 SetRuntimeMusicData Postfix 注入 BMS 谱面]
        DBStageExp --> ParseTiming["应用 BMS timing 公式并生成虚拟音符"]
        DBStageExp --> ScanCount["保存音符类型计数 (CustomPlaySession)"]
        SelectSong --> BgmSwap[HwaMenuBgmController: 选曲/准备界面 BGM 实时热替换]
    end
    
    subgraph 3. 游戏内战斗与结算渲染
        PlayBattle[开始战斗游玩] --> HUD_Cache[VictoryDataCache: 缓存 HUD 字体]
        PlayBattle --> AccOverride[AllPerfectJudgePatch: 运行时实时重算并覆写准确率]
        PlayBattle --> VictoryShow[PnlVictory2dManager.OnShowVictory: 判断是否 ALL PERFECT]
        VictoryShow --> BannerInject["动态生成 ALL PERFECT ! 金色横幅并隐藏图片"]
    end
    
    subgraph 4. 结束与安全存档
        PlayEnd[结束游玩 / 返回主界面] --> SavePatch[DataManager_Save_Patch: DataManager.Save Prefix]
        SavePatch --> PurifyMemory["精准清理内存中虚拟曲目 UIDs (1999- 前缀)"]
        PurifyMemory --> PhysicsSave[写入物理磁盘: 保证原版状态存档]
    end
```

---

## 2. Hook 主地图 (Hooking Master Map)

列出模组所针对的原版游戏（`Assembly-CSharp.dll`）核心类与 Hook 目的。

> ⚠️ **本表并非完整列表，而是仅筛选了代表性 Hook。** Boss/音符变形、记录 UI、结算界面、诊断 Hook 等未列入其中。完整 Hook 请查看 [CODE_REFERENCE.zh-CN.md](CODE_REFERENCE.zh-CN.md)、`Patches/` 文件夹以及启动时日志中的 `PatchHealthCheck` 结果。所有补丁目标均在各补丁类中通过经编译期校验的 `typeof(...)` + `nameof(...)` 直接指定。

| Hook 目标类及方法 | 补丁类型 | 实现文件 | 主要职责与维护目的 |
| :--- | :---: | :--- | :--- |
| `DataManager.Save` | **Prefix/Postfix** | [DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs) | 物理保存前夕净化虚拟选择与存档污染（`SaveSelectionGuard`），保存后还原运行时选择及全 Master 解锁 |
| `DBStageInfo.SetRuntimeMusicData` | **Postfix** | [DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs) | 读取自制谱面（BMS），克隆并转换为游戏内虚拟运行时音符后注入 |
| `TaskStageTarget.AddScore` | **Prefix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | 实时收集分数累计并缓存游戏内 HUD 字体资源 |
| `TaskStageTarget.GetAccuracy` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | 输出四舍五入保留 3 位小数的可读准确率（基于 `GetTrueAccuracyNew`） |
| `TaskStageTarget.GetTrueAccuracy` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | 覆写基于普通音符的准确率计算公式 |
| `TaskStageTarget.GetTrueAccuracyNew` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | 覆写包含锯齿、红心、乐符在内的综合全对象准确率公式 |
| `PnlVictory2dManager.OnShowVictory` | **Postfix** | [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs) | 关卡结束显示、自制曲目记录保存（与 `EnableAPMod` 无关），以及达成 ALL PERFECT 时注入金色 3D 文本横幅 |
| `TaskStageTarget.IsFullCombo` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | 缓存供结算界面使用的 `TaskStageTarget` 实例（即使 `EnableAPMod` 关闭也会在 `GetAccuracy` 中捕获） |
| `ChangeHealthValue.OnGameStart/OnHpRateChange/OnHpDeduct/OnHpAdd` | **Postfix** | [ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs) | 将体力条文本替换为 `made in 화영왕` 水印（仅在 `EnableHpTextMod` 开启 + 正在应用自制谱面时）。不触碰体力值或死亡判定 |
| `PnlStage.RefreshDiffUI(MusicInfo)` | **Prefix/Postfix** | [PnlStagePatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatch.cs) | 选曲时刷新难度 UI，若为虚拟曲目则通过 `HwaMenuBgmController.TriggerMenuBgmChange` 热替换菜单 BGM（同一方法上还挂有 [HiddenUnlockGuide.cs](../../muse%20dash%20test/Patches/Menu/Stage/HiddenUnlockGuide.cs) 的补丁） |
| `PnlPreparation.OnEnable` | **Postfix** | [PnlPreparationPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlPreparationPatch.cs) | 进入准备界面时若为虚拟曲目则触发 BGM 热替换并应用自定义记录 UI |
| `AudioSource.clip` (setter) | **Prefix** | [AudioSource_SetClip_Patch.cs](../../muse%20dash%20test/Patches/Media/AudioSource_SetClip_Patch.cs) | 通过比对 `GameBgmSource`（`AudioManager.bgm`）引用，防止游戏将原剪辑覆写到自定义 BGM 上 |
| `PnlPlaySetting.OnAwake` | **Postfix** | [PnlInputMobilePatch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs) | 点击 PC 输入设置时强制恢复移动端专用触控操作设置界面（`PnlInputMobile`） |
| `StandloneController.GetButtonDown/GetButton/GetButtonUp` | **Postfix** | [MouseTouchBridgePatches.cs](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs) | 将鼠标点击/触摸转换注入为空中/地面输入，并通过互斥过滤拦截 PC 按键冲突 |

---

## 3. 核心数学与时间计算公式 (Core Formulas)

### ① BMS Tick–时间转换公式 (BMS Timing Formula)
利用从 BMS 文件提取的 Tick 及累积 `deltaTick` 计算实际游戏内偏移时间（`time`）的标准物理公式。

* **基本 Tick 转换公式**：
$$time = \frac{tick \times 240}{BPM}$$

* **累积增量 Tick 转换公式**：
$$time = time + \left(deltaTick \times \frac{240}{BPM}\right)$$

* **BPM 变更处理 (BPM Change Accumulation)**：
  每当在谱面中检测到 `#BPMxx` 或 `#BPM [值]` 事件时，将截至该时点计算出的时间固定为基准点，之后区间代入新的 BPM 值刷新计算。

---

### ② 判定准确率计算公式 (Accuracy Formulas)
自制谱面若使用原版收录曲的固定对象数量分母会产生误差，因此将谱面开始时扫描出的实际音符计数设为分母。

#### 1) 普通判定准确率 (`GetTrueAccuracy()`)
仅以普通音符（单按、长条头、沙袋等）判定为基准计算。
$$\text{Accuracy (Standard)} = \min\left(1.0, \frac{\text{Perfect} + \text{Great} \times 0.5}{\text{TotalStandard}}\right)$$

#### 2) 综合判定准确率 (`GetTrueAccuracyNew()`)
包含锯齿、红心、乐符在内的一切对象判定一并纳入计算。
$$\text{Accuracy (All-Object)} = \min\left(1.0, \frac{\text{Perfect} + \text{Great} \times 0.5 + \text{JumpOver} + \text{EnergyCount} + \text{MusicCount}}{\text{TotalStandard} + \text{TotalGears} + \text{TotalHearts} + \text{TotalBlueNotes}}\right)$$

---

## 4. ALL PERFECT 结算横幅动态注入演出 (Victory Banner Injection)

进入结算界面时，`VictoryBannerPatch` 构建虚拟游戏对象的流程：

1. **遍历对象结构**：
   * 将 Victory 界面组件内部 `fullCombo` Transform 下的所有子对象（`ImgF`、`ImgU`、`ImgL` 等）全部停用（`SetActive(false)`）。
2. **移植虚拟文本对象 (`CustomAPText`)**：
   * 创建新的 `GameObject` 并添加 `UnityEngine.UI.Text` 组件。
3. **绑定缓存字体资源**：
   * 绑定并还原游戏内游玩期间从分数 UI 组件（`scoreValue`）获取的标志性字体 `LuckiestGuy-Regular_150_115`。若 HUD 字体缺失，则依次回退到 `PnlVictory` 内的组件或默认 `Arial.ttf`。
4. **设置视觉着色器与组件属性**：
   * **文本**：`"ALL PERFECT !"`（字号：`110`）
   * **颜色 (Color)**：纯色金色/黄色 `RGBA(1.0, 0.85, 0.0, 1.0)`（不使用渐变）
   * **描边 (Outline)**：添加粗黑色描边组件（`effectDistance = Vector2(4, -4)`）
   * **阴影 (Shadow)**：添加柔和的 3D 立体投影阴影组件（`effectDistance = Vector2(6, -6)`）

---

## 5. 存档虚拟记录精准净化机制 (Save Purifier Cleansing)

将虚拟曲目 UIDs 从存档文件中彻底过滤掉，保证即使卸载模组也不会崩溃的内存清洗流程：

```
[调用 DataManager.Save]
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 1. 遍历泛型集合 (Account, Task, IAP 等)                │
│    - 键检查: CustomContentIds.IsVirtualContent(key)    │
│    - 立即移除匹配的虚拟字段 (Remove)                   │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 2. 净化 Achievement 最高记录与近期游玩列表              │
│    - fields["highest"] 与 fields["recentPassLevelData"]│
│    - 执行逆向循环: (Count - 1) down to 0               │
│    - SavedSongResult 类型转换检查与 UID 比对后移除     │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 3. 净化 3 个难度的通关列表                             │
│    - 遍历 easy_pass, hard_pass, master_pass 列表       │
│    - 发现虚拟 UIDs 时从列表中 RemoveAt                 │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 4. 临时还原最后选择与 Master 解锁标志                  │
│    - SaveSelectionGuard: 若为自定义标签(1999)/专辑/    │
│      曲目则仅在保存期间替换为原版值 (Postfix 中恢复)   │
│    - UnlockAllMasterGuard: 还原 IsUnlockAllMaster 原值 │
└────────────────────────────────────────────────────────┘
      │
      ▼
[将净化后的存档数据写入磁盘]
```

---

## 6. 全部文档目录索引 (Documentation Index)

深入分析模组各个技术模块时所需的源 Markdown 文件位置与参照地图：

1. **环境构建与初始配置**
   * [MODDING.zh-CN.md](../getting-started/MODDING.zh-CN.md)：项目结构、游戏内核心概念、快速修改位置、构建（`build.bat`）与部署到游戏文件夹的方法。不涉及 MelonLoader 本身的安装。
   * [OFFLINE_CUSTOM_SANDBOX_GUIDE.zh-CN.md](../guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.zh-CN.md)：离线沙盒（标志文件 `save custom key/OFFLINE_SANDBOX.txt`）工作原理与用法。仅在启动时读取一次。
2. **曲目数据库扩展与专辑标签**
   * [UID_INJECTION.zh-CN.md](../experiments/UID_INJECTION.zh-CN.md)：虚拟专辑与虚拟曲目 UID 动态注入流程规格。
   * [CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md](CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md)：IL2CPP 类型转换指南及自定义专辑标签 UI 添加方法。
3. **BMS 引擎与谱面操纵**
   * [BMS_PARSING.zh-CN.md](../guides/BMS_PARSING.zh-CN.md)：BMS 语法解析、WAV 文件名解析规则与音符类型详细代码映射。
   * [NOTE_EXPERIMENTS.zh-CN.md](../experiments/NOTE_EXPERIMENTS.zh-CN.md)：虚拟音符规格定义与动态运行时生成结构。
   * [BOSS_EXPERIMENTS.zh-CN.md](../experiments/BOSS_EXPERIMENTS.zh-CN.md)：Boss 动作（动画、阶段切换）映射控制流。
4. **日志与故障排查**
   * [LOGGING_AND_TROUBLESHOOTING.zh-CN.md](../guides/LOGGING_AND_TROUBLESHOOTING.zh-CN.md)：调试日志技巧、字体缓存与框架崩溃自检指南。
5. **核心代码结构规格**
   * [CODE_REFERENCE.zh-CN.md](CODE_REFERENCE.zh-CN.md)：各源文件的组成要素、核心方法与运行时生命周期匹配参考。
6. **次世代平台 (Muse Dash 2) 移植指南**
   * [MUSE_DASH_2_SPECULATIVE_GUIDE.zh-CN.md](../muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.zh-CN.md)：面向 2026 年底新作移植的补丁方案与设计路线图。
   * [MD2_TAG_RETARGET_MAP.zh-CN.md](../muse-dash-2/MD2_TAG_RETARGET_MAP.zh-CN.md)：Muse Dash 2 新类映射预期重定向布局。
