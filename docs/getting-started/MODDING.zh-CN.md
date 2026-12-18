[한국어](MODDING.md) · [English](MODDING.en.md) · [日本語](MODDING.ja.md) · [简体中文](MODDING.zh-CN.md)

> 本文档为韩语原版的翻译。

# 🧪 Muse Dash 实验模组完整指南 (Modding Guide)

本仓库是一个通过 Hook Muse Dash 运行时数据，来快速实验并扩展音符、Boss 与曲目元数据的模组。
它并非对原有结构进行“大刀阔斧的重构”，而是通过克隆游戏在运行时加载到内存中的对象，或操作 UI 组件，实时覆写为所需数值。

---

## 📁 项目结构

```text
Muse Dash/
├── Mods/
│   └── muse-dash-custom-chart.dll   # 编译完成的模组 DLL（与发布附件同名）
└── hwa/                            # 自定义资源根目录（离线模式）
```

最常查阅的文档如下：

- [用比喻理解模组结构](ANALOGIES.zh-CN.md)：通过比喻快速掌握核心概念（入门向）
- [音符实验](../experiments/NOTE_EXPERIMENTS.zh-CN.md)：普通音符、空中音符、长条、沙袋、红心、音符（乐符）、速度与 dt 实验
- [Boss 实验](../experiments/BOSS_EXPERIMENTS.zh-CN.md)：Boss 动作触发与实际 Boss 预制体替换
- [按文件划分的代码参考](../architecture/CODE_REFERENCE.zh-CN.md)：全部 C# 文件职责、核心类/方法与阅读顺序
- [日志与故障排查](../guides/LOGGING_AND_TROUBLESHOOTING.zh-CN.md)：日志解读及音符/Boss/UI 失效时的排查顺序
- 本文档：整体文件结构、构建、日志确认，以及曲名/艺术家/关卡设计师实验

---

## 🏗️ 1. 需要先理解的游戏内机制 (Core Concepts)

> 本章概念可以通过比喻更轻松地掌握 → [用比喻理解模组结构](ANALOGIES.zh-CN.md)

### 1.1 谱面数据：单一时间轴结构
`MusicData` 并非按类型分别存放地面/空中音符、障碍物与 Boss 信号，而是所有内容按 tick 顺序混入同一个列表的单一时间轴。在音乐播放期间，游戏按顺序从该列表取出音符并显示到屏幕上。

实验时重要的判断依据按顺序如下：

| 依据 | 含义 |
| --- | --- |
| `noteData.type` | 在游戏逻辑上决定这是何种音符的最重要数值。 |
| `noteData.pathway` | 地面/空中轨道。`0` 为地面，`1` 为空中。 |
| `noteData.uid` | 音符资源键。混合包含场景、系列与方向信息。 |
| `noteData.prefab_name` | 决定实际挂载哪个预制体。若只改 UID 而该值仍为原版，外观可能保持不变。 |
| `noteData.key_audio` | 红心、乐符等特殊音符建议连音效也一并匹配，会更稳妥。 |
| `configData.length` | 在长条或沙袋等具有长度的音符中非常重要。 |
| `tick`、`dt`、`showTick` | 决定放置时刻与画面开始显示的时间。 |

---

### 1.2 列表更新：In-place 方式
若将音符列表替换为新的 List 对象，原先引用该列表的其他组件仍会指向旧对象，导致更新无法生效。因此采用保留 List 内存地址不变、先 `Clear()` 清空再填充新音符的 **In-place 更新**。

### 1.3 保留 `[0]` 号槽位
`[0]` 号音符被游戏用作基准点，随意修改或删除可能导致音符无法生成或判定卡住。将 `[0]` 号保持原样、实验音符从 `[1]` 号槽位开始填充是标准原则。

---

## 🛠️ 2. 核心文件与快速修改代码信息

### 2.1 主要修改位置

* **音符实验**：修改 `Database/Stage/DBStageInfoPatch.cs` 中的 `ExperimentNotes` 数组
  ```csharp
  private static readonly ExperimentNoteSpec[] ExperimentNotes =
  {
      new ExperimentNoteSpec { Label = "보스1 등장", Uid = "050101", NoteType = 0, Pathway = 0, StartTick = 15.0, BossAction = "in" },
      new ExperimentNoteSpec { Label = "보스1 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, StartTick = 22.0, BossAction = "out" },
      // new ExperimentNoteSpec { Label = "지상 일반 노트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 5 },
  };
  ```
  > ⚠️ **该数组仅在曲目文件夹中没有 BMS 时使用。** 若存在 BMS，由 BMS 生成的音符会替代此数组（`UseBmsInjection`）。上方两条默认值是仓库中实际自带的默认值（Boss 登场/退场信号）。如需测试，请选择没有 BMS 的曲目槽位。音符写法详见 [NOTE_EXPERIMENTS.zh-CN.md](../experiments/NOTE_EXPERIMENTS.zh-CN.md)。
* **曲目元数据**：曲名、艺术家、关卡设计师从曲目文件夹的 `info.txt` 读取（[CUSTOM_CHART_GUIDE.zh-CN.md](../guides/CUSTOM_CHART_GUIDE.zh-CN.md)）。`Patches/Menu/Music/PnlMusicOverride.cs` 顶部的常量是当 `info.txt` 与原曲查询均失败时使用的**回退显示文案**。
  ```csharp
  private const bool EnableSongTitleExperiment = true;     // 始终为 true，并非用于关闭的开关
  private const string ExperimentTitle = "Custom Chart";
  private const string ExperimentArtist = "Custom Artist";
  private const string ExperimentLevelDesignerLabel = "레벨 디자이너";
  private const string ExperimentLevelDesignerName = "Custom Designer";
  ```
* **Boss 预制体规则**：在自制谱面（`ShouldApplyExperimentChart`）中，[BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs) 的 `Boss_InitBossObject_Patch` 会从 **BMS 谱面的第一个 `in` 音符**（`BmsBossSwapPlanner.ResolveWavInfo`）读取 Boss 名称和场景编号并注入 `InitBossObject`，战斗途中的替换（`swap:<Boss名称>:<场景编号>`）则由 [BossPatch.DynamicSwap.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs) 处理。（早期的静态 `BossRewriteRules`/`BossRule` 回退数组已移除，`Boss_SceneBossChange_Patch` 会阻止自制谱面期间因背景场景切换音符导致的 Boss 消失或替换。）

---

## 🦖 3. 高级视觉与演出控制机制

### 3.1 🌟 实时 Boss 替换 (Dynamic Boss Swap)
在关卡演出中途，当一个 Boss 疲惫退场后，可以**实时替换成完全不同的 Boss** 重新登上舞台。
1. **`swap:` 动作触发器**：将 Boss 动作属性设为 `swap:<Boss名称>:<场景编号>`（例如 `swap:0401_boss:4`），即可在运行时立即重建 Boss 模型。
2. **复活救援**：即使前一个 Boss 因 `out` 演出退场而被彻底停用（`SetActive(false)`），模组也会在触发时追踪父级 Transform，安全地唤醒并激活它。

---

### 3.2 🌟 ALL PERFECT 横幅叠加层
曲目结束时，停用默认显示的 11 个 `FULL COMBO!` 单字图片（`ImgF`、`ImgU` 等），并在原位显示自制 `ALL PERFECT!` 横幅的演出。（比喻说明 → [ANALOGIES.zh-CN.md](ANALOGIES.zh-CN.md#41-all-perfect-横幅--关掉旧招牌挂上新招牌-)）

1. **判定监听**：拦截判定记录（`TaskStageTarget.AddScore`）以缓存 `TaskStageTarget`，并在结算界面弹出的瞬间（`OnShowVictory`）判断是否满足 Great 0、Miss 0、Cool 0、Full Combo 且实际准确率 100%。
2. **标志性字体提取**：在游玩期间从分数 UI 中拦截并缓存游戏内的卡通字体（`LuckiestGuy-Regular`）。
3. **样式移植**：以金黄色（`Color(1f, 0.85f, 0f)`）搭配 4px 黑色描边（`Outline`）与 6px 阴影（`Shadow`）显示横幅。若未满足 All Perfect 条件，则原样显示原本的 Full Combo 横幅。

---

### 3.3 🌟 自定义 BGA
将 VideoPlayer 投射的 Quad（`VideoBackgroundQuad`）固定放置在摄像机前方，并将排序层级设得比音符更低，作为背景视频垫在底层。即使摄像机移动，视频也会铺满画面，而音符从其前方经过。（比喻说明 → [ANALOGIES.zh-CN.md](ANALOGIES.zh-CN.md#42-自定义-bga--固定在镜头前的屏幕-)）

---

## 🚀 4. 构建与部署

1. **准备**：如果游戏目录不是默认路径（`H:\muse dash hwa`），可通过环境变量 `GAME_PATH` 指定。编译时会引用 `<游戏>\MelonLoader\net6\*.dll` 和 `<游戏>\MelonLoader\Il2CppAssemblies\*.dll`，因此需要**至少运行过一次 MelonLoader、已生成 `Il2CppAssemblies` 的游戏目录**。
2. **编译**：在仓库根目录运行 `build.bat`。
   ```powershell
   # 开发用 Debug 构建
   .\build.bat
   
   # 分发用 Release 构建
   .\build.bat release

   # 游戏目录不同时
   $env:GAME_PATH = 'D:\Games\Muse Dash'; .\build.bat
   ```
   由于 `build.bat` 结束时会用 `pause` 暂停，自动化场景请使用 `dotnet build`（通过 `-p:GamePath="..."` 指定路径）。
3. **部署**：`dotnet build` 通过 csproj 的 `DeployToMods` 目标复制，而 `build.bat` 为避免重复复制会使用 `/p:SkipDeploy=true` 构建后再由脚本向 `<游戏>\Mods` 复制一次。若复制失败，会打印 `[AutoDeploy] 배포 실패` 警告；如果游戏正在运行，DLL 会被锁定导致复制失败，因此请亲自确认游戏目录中 DLL 的修改时间与大小是否与刚刚编译的一致（[CHECKLIST.zh-CN.md](../guides/CHECKLIST.zh-CN.md)）。
4. **运行**：在游戏的 **“实验模式”（실험 모드）** 标签页 ➡️ **“实验专辑”（실험 앨범）** 中选择注入的曲目，即可立刻进行谱面实验和演出测试。
