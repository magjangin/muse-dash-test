[한국어](../../docs/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) · [English](../../docs-en/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) · [日本語](../../docs-ja/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) · [简体中文](CUSTOM_BACKGROUND_FEASIBILITY.md)

> 本文档为韩语原版的翻译。

# 自定义背景（主题）可行性调研：以 `scene_10` 为基准（仅调研，2026-11-12）

作为音符与角色皮肤的下一步，通过 Cpp2IL ISIL 与游戏资源包（UnityPy）调查能否将战斗背景替换为玩家自定义图片的记录。目标为 **`scene_10`（克里普顿 / VOCALOID 舞台）**，并简短附带旧式场景 `scene_05` 作对比。目前尚未编写代码。

- ISIL：`Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil`（Muse Dash 6.7.0）
- 资源包：`MuseDash_Data/StreamingAssets/aa/StandaloneWindows64/gamescene_10_assets_all_*.bundle`（Addressables）

## 1. 背景加载路径（ISIL，全场景通用）

```
GameMusicScene.LoadScene(sceneName)
 ├─ SceneFestival(sceneName)                 ← 圣诞名称替换 (ChristmasFestivalPatch)
 ├─ InitSceneObject(name, isActive=true)     ← 初始背景
 ├─ Boss.SetBoss / SetGameBrightnessColor / PreLoadEnemy / PreLoadExtraObjs
 └─ 对曲中切换列表每项: String.Format("scene_{0:00}") → SceneFestival → InitSceneObject(name, false)

GameMusicScene.InitSceneObject(name, isActive)
 ├─ TouhouLogic.ReplaceBadAppleScene(name)   ← 游戏自身整场替换的先例 (scene_touhou_black)
 ├─ StageBattleComponent.CreatePrefabAndCache(name)
 │    = 查缓存字典 → 没有则 ResourcesManager.instance.LoadFromName<GameObject>(name) (Addressables) → Object.Instantiate
 ├─ 去掉 "(Clone)"，挂上父级
 ├─ 查找 SceneSubControl → SceneSubControl.Init() → 注册进 SceneSubCtrls 字典
 └─ SetActive(isActive)

SceneChangeController.ChangeScene(sceneInfo)   ← 曲中切换场景音符 (0004yy)
 └─ 按名 "scene_NN"(+ "_christmas") 找到已生成对象并 SetActive，调用 Boss.SceneBossChange
SceneChangeController.SceneAnimationReset → Animator.Rebind + SceneSubControl.ResetScrollProgress
```

**所有背景对象（初始场景 + 曲中切换场景）都在 `InitSceneObject` 这一处创建。** 在此处挂一个 Postfix 即可全部接管；`ChangeScene` 只是开关已创建好的对象。

`SceneSubControl.Init` 会收集场景下的 `Animator`、`SkeletonAnimation`、`ParticleSystem`、`DOTweenAnimation`、`SceneScrollableControl`，用于暂停、“背景停滞”设置（`SetFreeze`）以及 Boss 登场事件（`Battle/OnBossIn`/`OnBossOut`）。原地替换图片后，这套处理会自动沿用。

### 1-1. 伪代码验证（REA/Ghidra，2026-11-12）

用 `pe_slice.py` 仅切出目标函数交由 Ghidra 反编译，字段名与 `cpp2il_out` 中的 `[FieldOffset]`（`ilspycmd -t Assets.Scripts.UI.GameMain.SceneSubControl`）核对。

`SceneSubControl.UpdateAllData`（RVA `0x1E58950`）：

```c
// +0x18 m_SceneIdx: 若名字为 "scene_touhou_black" 则为 8，否则用 Regex("\d+") 从名字取数字
this->m_SceneScrollableControl (+0x78) = transform.GetComponentInChildren<SceneScrollableControl>(true);
this->m_Animators          (+0x58) = transform.GetComponentsInChildren<Animator>(true).ToList();
this->m_SkeletonAnimations (+0x60) = transform.GetComponentsInChildren<SkeletonAnimation>(true).ToList();
this->m_ParticleSystems    (+0x68) = transform.GetComponentsInChildren<ParticleSystem>(true).ToList();
this->m_DoTweenAnimations  (+0x70) = transform.GetComponentsInChildren<DOTweenAnimation>(true);
foreach (x in m_Animators / m_SkeletonAnimations / m_ParticleSystems) {
    ctrl = x.gameObject.GetComponent<Addtive…Controller>();
    if (ctrl == null) ctrl = x.gameObject.AddComponent<Addtive…Controller>();
    ctrl->sceneSubControl (+0x18) = this;      // 注册为暂停·背景停滞对象
}
```

`GameMusicScene.InitSceneObject`（RVA `0x1E5F7E0`）：

```c
if (东方曲目) name = TouhouLogic.ReplaceBadAppleScene(name);
this->sceneObj (+0xA0) = StageBattleComponent.instance.CreatePrefabAndCache(name);
if (sceneObj == null) { Debug.Log("Scene " + name + " has no prefabs."); return; }
sceneObj.name = sceneObj.name.Replace("(Clone)", "");
sceneObj.transform.SetParent(<游戏场景根>);
sub = sceneObj.GetComponent<SceneSubControl>();
if (sub) { sub.Init(); this->SceneSubCtrls (+0xC0).Add(sub.m_SceneIdx, sub); }
sceneObj.SetActive(isActive); …
```

**代码不挑渲染器类型。** 不管是精灵还是 Spine，都会按预制体所含内容原样克隆，并把 `SkeletonAnimation` 和 Animator 一样纳入暂停管理。因此“背景是精灵还是 Spine”由**预制体数据**而非代码决定，随场景不同而异。

### 1-2. 全场景全量统计（资源包数据）

统计了全部 30 个 `gamescene_*.bundle` 中 `scene*` 根节点下的 `SpriteRenderer` 与 `SkeletonAnimation` 数量（`_cy`、`_fool`、`common` 包不含场景根）。

| 场景 | SpriteRenderer | Spine | 背景 Spine |
| --- | --- | --- | --- |
| scene_01 | 1714 | 0 | |
| scene_02 | 4183 | 0 | |
| **scene_03** | 220 | **35** | `s03_fire`、`s03_ghost`、`s03_ghost_cy1/2` |
| scene_04 | 330 | 0 | |
| scene_05 / _christmas | 64 / 81 | 0 | |
| scene_06 | 774 | 0 | |
| **scene_07** | 256 | **4** | `sky wheel`（摩天轮） |
| **scene_08** | 821 | **2** | `s08_moon` |
| scene_09 | 512 | 0 | |
| scene_10_miku / _rin_len | 295 / 300 | 0 | |
| scene_11 | 296 | 0 | |
| **scene_12** | 258 | **19** | 鸟·猫·茶杯·火锅·明日方舟烟花等（第 5 节） |

背景底图在所有场景中都是精灵，Spine 仅混用在部分场景（03、07、08、12）的**动态小物件**上。游戏资源包里的图是精灵图集纹理而非散装 PNG 文件；PNG 是我们拟定的注入自定义图片时的输入格式。

## 2. `scene_10` 的特点：空壳 + 2 个变体

包内的 `scene_10` 预制体是一个**没有子节点、仅挂着 `CryptonSceneHandler` 的空壳**，实际舞台在两个变体中：

| 预制体 | 选择条件 |
| --- | --- |
| `scene_10_miku` | 默认 |
| `scene_10_rin_len` | `DBMusicTagDefine.IsRinLenEggSong(uid)` 为真（所选曲目 uid 在镜音铃·连彩蛋列表中） |

`CryptonSceneHandler.Awake` 会按上述条件挑一个变体，通过 `InstantiateSceneObject` 克隆到空壳下（`localPosition = 0`）。因 `Awake` 在 `Instantiate` 内部执行，**到 `InitSceneObject` Postfix 时变体已作为子节点挂好**。自定义曲按宿主曲 uid 判定故通常为 `miku`，若要固定可用 `IsRinLenEggSong` Prefix 指定。

## 3. `scene_10_miku` 结构

```
scene_10_miku (SceneSubControl, SceneScrollableControl[m_DefaultStepPerSecond=8], ScrollableGear, OffsetGroup, CryptonEggControl)
└─ ScrollableGear
   ├─ Near            荧光棒 (LightStick, LightStick2) — 各自 Scrollable
   ├─ Floor           s10_track, s10_road_dark, s10_track_line, s10_shadow_white, s10_speaker_box_small
   ├─ Mid1            VOCALOID (s10_miku/kaito/meiko/rin/len), 聚光灯, 大/中型音箱
   ├─ Mid2            舞台 (s10_stage, s10_stage_mark, s10_stage_miku_1/2), 旗帜, 方块, 合成器, 音符, 吉他 (带 SpriteMask)
   ├─ Mid2_lightStick 后排荧光棒
   ├─ Mid3            星星 s10_star × 6
   ├─ Far             AudioClips: GameAudioVisualization, 128 根频谱柱
   └─ Bg              s10_bg 一张图 (不滚动)
└─ par_star (ParticleSystem)
```

背景图**全部是 `SpriteRenderer`**；Spine（`SkeletonAnimation`）仅存在于音符与 Boss 上。

> **验证（2026-11-12）：** 提取了 `gamescene_10_assets_all` 与 `gamescene_10_fool_assets_all` 包内全部 Spine 组件的完整对象路径，根节点全都是音符预制体（`10xxyy`）或 Boss（`1001`），**`scene_10*` 下为 0 个**。`CryptonEggControl`/`SceneEggAbstractController` 运行时也不加载外部资产（ISIL 中无 `LoadFromName`、`Instantiate`）。VOCALOID 角色（`s10_miku`、`s10_kaito`、`s10_rin` 等）均为单张精灵，靠父级 `Animator`（`Miku`、`Kaito`、`kagamine`）摇晃位移和缩放。已从同款包体副本（`H:\유튜브 곡 모음\…\gamescene\`，SHA1 与游戏目录一致）将精灵导出为 PNG 确认。`s10_bg` 是把 16×16 纯色小块拉长铺满，替换时须一并匹配尺寸（缩放）。`rin_len` 变体则是同一套骨架下仅把精灵换成了 `_rin`·`_rin_len` 版（`s10_track_rin_len`、`s10_stage_rin`、`s10_star_rin`、黄/橙荧光棒等）。

### 3-1. 滚动：新型 `Scrollable` 方式（非旧式 Animator 方式）

`SceneScrollableControl.Update` → `OnUpdate(tick)` 按层累加移动距离（ISIL）：

```
移动量 += speedMul × m_DefaultStepPerSecond(8) × deltaTime × Scrollable.m_SpeedFactor
进度 = Repeat(移动量 / m_ScrollLength)   → OffsetGroup 朝 m_Angle(-180 = 向左) 方向移动位置
```

`m_IsGroup = 1` 的层会在 `Scrollable.Start` 将子节点按各自 `m_ScrollLength` 循环排布（`m_Anchor` 为基准点）。下表为资源包中的序列化数值（miku 变体）：

| 层 | `m_ScrollLength`（重复间隔） | `m_SpeedFactor` | 速度（单位/秒 = 8 × factor） |
| --- | --- | --- | --- |
| Near/LightStick | 15.4 | 0.8 | 6.4 |
| Near/LightStick2 | 15.4 | 0.7 | 5.6 |
| Floor | 12.8 | 0.65 | 5.2 |
| Mid1 | 73.2 | 0.4 | 3.2 |
| Mid2 / Mid2_lightStick / Mid3 | 54.9 | 0.3 | 2.4 |
| Far | 44.8 | 0.2 | 1.6 |
| Bg | （无 Scrollable，固定） | — | 0 |

这些值是序列化字段，**可以在运行时修改长度与速度**（旧式场景写死在 Animator 剪辑中无法修改）。

### 3-2. 动画是否会覆写精灵

已查看 `scene_10` 包全部 20 个 AnimationClip：**没有任何精灵（PPtr）曲线**。剪辑只动 Transform 位置/旋转/缩放、`SpriteRenderer` 颜色与 GameObject 开关。因此替换精灵后，`Animator.Rebind`（场景重置）或播放中的动画都不会把图还原回去；而改变颜色的剪辑（`lightstick_red_in/out`、`MikuScreen`、`RinLenScreen`）依然会为新图染上颜色。

### 3-3. 音频可视化

`Far/AudioClips` 中的 `GameAudioVisualization` 在 `FixedUpdate` 读取音频频谱（`GetSpectrumAudiosource` → `MakeFrequencyBands` → `BandBuffer` → `CreateAudioBands`）驱动 128 根频谱柱。是否响应自定义曲目音频取决于游戏监听的 AudioSource，需实机确认。

## 4. 实现方案候选（scene_10）

### A. 替换精灵（推荐，低风险）

在 `GameMusicScene.InitSceneObject` Postfix 中找到 `scene_10` 下的变体，遍历 `GetComponentsInChildren<SpriteRenderer>(true)` 并将其替换为 **由 `{原精灵名}.png` 创建的 `Sprite`**：

- 文件夹规则与音符皮肤一致：`skin test/scene/scene_10/{原精灵名}.png`（若分变体则 `scene_10_miku/`·`scene_10_rin_len/`）；缺少文件则保留原版。
- `Sprite.Create` 的 pivot 设为原精灵 `pivot / rect.size`、`pixelsPerUnit` 与原版一致即可保持位置大小不变；想调整大小可用 PPU 控制。
- 滚动接缝：**像 Floor 这样单张平铺循环的层，图片宽度必须匹配重复间隔（12.8 单位）**；舞台、角色等间隔摆放的装饰无尺寸限制。
- 若配合导出原版 PNG 与 pivot/PPU 表的脚本会更方便绘制（UnityPy 可实现）。
- 目标曲目判定像音符皮肤一样通过单曲选项（`info.txt`）开启，只修改克隆出来的实例、不碰原版预制体与图集，避免波及官方曲。

### B. 增改图层与调整滚动参数（中等）

- 关闭原版装饰（`SetActive(false)`）后在同一层（如 `Mid1`）下挂载新 `GameObject + SpriteRenderer`，即可直接跟随该层滚动。
- 可通过修改 `Scrollable.m_ScrollLength` 与 `m_SpeedFactor` 调整重复间距与视差速度；但因 `m_IsGroup` 层在 `Start` 时计算子节点排列，**必须在 `Start` 前（同帧 Postfix）修改**。

### C. 完全自定义场景（高）

`CryptonSceneHandler` 本身已是“空壳 + 运行时实例化”结构，沿用同样方式在空壳下挂入自制层级最自然：需要 `SceneSubControl`（从名字数字读场景号）、`SceneScrollableControl` + `ScrollableGear` + 各层 `Scrollable`/`OffsetGroup`（`AddComponent` 并填字段），并借用宿主的 `HitPoints_10` 与 Boss 位置。待 A、B 实机确认后再评估。

## 5. `scene_12`：背景内含有 Spine 的场景（2026-11-12 确认）

不同于 `scene_10`，**`scene_12` 背景内部有 19 个 Spine（`SkeletonAnimation`）**（整包 164 个中其余为音符与 Boss）。滚动采用与 `scene_10` 相同的新型 `Scrollable`，无空壳/变体结构（全部包含在单个 `scene_12` 预制体内）。

```
scene_12 (SceneSubControl, DefaultEggControl, ScrollableGear, OffsetGroup)
├─ ScrollableGear (SceneScrollableControl[8], SceneChangeController ← 带空字段挂载)
│  ├─ Near           Floor/Near                                      ScrollLength 50,   SpeedFactor 0.6
│  ├─ Mid
│  │  ├─ Mid_building  建筑 biuld_1..6, Arknights(关闭)              100,               0.45
│  │  ├─ mid_far       mid_1..6, 烟花粒子, 明日方舟烟花(关闭)         87.5,              0.3
│  │  └─ far_building  s12_far_a/b/c                                  102.08,            0.25
│  ├─ Far            s12_middle_rockery × 3                           40.68,             0.15
│  ├─ Far_mountain   s12_far_mountain_1/2/4                           105,               0.008
│  └─ Bg             天空·渐变(固定), 云 1..3·塔·太阳(各自 Scrollable, 0.001~0.05), Arknights_long
└─ s12_light (ParticleSystem)
```

背景 Spine 清单（各自使用**专属图集**，不像音符那样共用图集）：

| SkeletonData | scale | 位置 |
| --- | --- | --- |
| `s12_bird_big` / `s12_bird_small` | 0.01 | `Mid/mid_far/mid_1·mid_4·mid_6 (1)`（鸟） |
| `s12_middle_cat` | 0.01 | `mid_far/mid_6`、`Mid_building/biuld_5`（猫） |
| `s12_middle_a_teacup` | 0.01 | `Mid_building/biuld_2_s/windows_all`（茶杯） |
| `s12_Arknights_hotpot` | 0.01 | `Mid_building/Arknights/s12_Arknights_gourd`（火锅） |
| `s12_Arknights_fireworks` | 0.01 | `mid_far/s12_Arknights_spinefireworks`（6 朵烟花） |
| `s12_Arknights_smalllong` | **0.005** | `Bg/Arknights_long` |
| `s12_Arknights_long` | 0.01 | （仅存在于包内，场景未使用） |

背景 Spine 原版 `scale` **大多为 0.01**，与音符/角色（0.005）不同。若直接套用当前皮肤注入器“皮肤坐标为原版 ½ → 原版 `scale × 2`”规则，这边会变成 `0.02`，需先确认导入 Spine 时坐标是否也会减半。

### 5-1. 明日方舟场景彩蛋（`DefaultEggControl`）

`DefaultEggControl.m_SceneEggs` 中存在 `m_Index = 4`（`SceneTag.Arknight`）条目。带有该标签的曲目会经 `SceneEggAbstractController.NormalSceneEggHandler` → `GameSceneEgg.Toggle` 进行如下切换：

| 原版（关闭） | 替换（开启，预制体默认关闭） |
| --- | --- |
| `Mid_building/biuld_2_s/windows_all`（含茶杯 Spine） | `Mid_building/Arknights`（火锅·灯笼·窗帘·麦穗·动物） |
| | `mid_far/s12_Arknights_spinefireworks`（6 朵 Spine 烟花） |
| | `Bg/Arknights_long/Spine GameObject (s12_Arknights_smalllong)` |
| | `mid_far/s12_fx_fireworks`（粒子烟花） |

`m_Index = 3`（`Touhou`）引用为空。在自定义曲中按宿主曲目标签判定，因此要启用或关闭明日方舟版需控制此开关。该判定的曲目列表是否与 [ARKNIGHTS_SCENE_INTRO.md](ARKNIGHTS_SCENE_INTRO.md) 的开场卡片判定一致尚未确认。

### 5-2. 对自定义路径的影响

- **精灵层**（天空、山、建筑、岩石、云）：与 `scene_10` 完全相同，可通过替换精灵（A 方案）实现。`scene_12` 的 3 个剪辑（`s12_lantern_light`、`s12_lantern_light1`、`s12_boss_fx`）同样没有精灵曲线。
- **Spine 小物件**（鸟、猫、茶杯、烟花、火锅）：须与音符皮肤一样在运行时替换 `SkeletonDataAsset`。因背景 Spine 没有 `SpineActionController`（只有 `AddtiveSkeletonAnimationController`），应在 `InitSceneObject` Postfix 中查找 `SkeletonAnimation` 直接替换；注册进 `SceneSubControl` 暂停列表的先后顺序需实机确认。
- `AddtiveSkeletonAnimationController` 仅在 `Init(SceneSubControl)` 注册自身并在 `Start` 抓住 `SkeletonAnimation`，不主动播指定动画（ISIL）；播放的是各 `SkeletonAnimation` 序列化的默认动画（`_animationName`，全为 `loop = 1`）：鸟/茶杯/火锅/`smalllong` 为 `animation`，猫为 `animation`/`animation2`，明日方舟烟花为 `R`/`L`/`LRboom`。**替换 `.skel` 也必须包含同名动画**（缺失时像音符皮肤一样跳过该物件较安全）。

## 6. 参考：与旧式场景（`scene_05`）的差异

`scene_05` 采用图层父级 `Animator` 循环移动 `localPosition.x`（0 → −重复间隔）的旧式方案（例如地面 15.30 单位/3.017 秒、背景 6.66 单位/7 秒）。精灵替换（A 方案）同样可行，但重复间隔与速度写死在剪辑中无法走 B 方案调参；因此 `scene_10` 的新型 `Scrollable` 更适合做自定义背景底板。

## 7. 大厅（选曲）背景主题另当别论

菜单背景主题（`StageBackgroundDataManager`、`PnlStageBackground*`）走另一条路：`LobbyBackgroundLoader.SwitchAndLoadBackground(bgId)` → `LoadBackground(StageBackgroundData)` → `OnLoadBgCompleted(showBg)`（应用本地化、`SkeletonAnimation.ForceUpdate`、`AdaptScreen`）。在 `OnLoadBgCompleted` 替换 `showBg` 内部图片按同一原理看似可行，但尚未查看其预制体结构。

## 8. 尚待确认（实机）

1. 在 `scene_10` 宿主曲目通过 `InitSceneObject` Postfix 逐个替换 `s10_bg`（静态）与 `s10_track`（Floor，滚动），确认接缝、暂停、背景停滞设置与重开后保持。
2. 通过日志确认自定义曲目出现 `scene_10_miku` 还是 `rin_len` 变体。
3. 确认 `GameAudioVisualization` 是否响应自定义曲目音频。
4. 确认通过曲中切场（`0004yy`）进入的 `scene_10` 是否也会被同一 Postfix 替换。
