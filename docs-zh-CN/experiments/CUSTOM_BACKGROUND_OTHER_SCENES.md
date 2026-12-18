[한국어](../../docs/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) · [English](../../docs-en/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) · [日本語](../../docs-ja/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) · [简体中文](CUSTOM_BACKGROUND_OTHER_SCENES.md)

> 本文档为韩语原版的翻译。

# 自定义背景（主题）可行性：除 `scene_10` 之外其余场景调研（仅调研，2026-11-14）

使用与 [CUSTOM_BACKGROUND_FEASIBILITY.md](CUSTOM_BACKGROUND_FEASIBILITY.md)（`scene_10` 为基准）相同的方法，从资源包数据核查其余场景（01~09、11、touhou_black 及 `_cy`/`_fool`/`dave`/`common` 包）的记录。目前尚无代码。加载路径（`InitSceneObject` 单一创建入口）所有场景均与前文第 1 节相同，此处不赘述。

- 方法：用 UnityPy（`FALLBACK_UNITY_VERSION=2019.4.41f1`）读取全部 30 个 `gamescene_*.bundle`，统计各 `scene*` 根节点下的组件、精灵与动画剪辑。重跑脚本：`python scripts/scene_survey.py`（结果 JSON 输出至 `%TEMP%\_scene_survey.json`）。
- 部分精灵尺寸与 PPU 需同时打开两个包体才能解开跨包引用，已另行读取（见下文 `scene_11`）。
- 未新增 ISIL/Ghidra 代码分析；以下内容全部来自**资源包数据**。

## 1. 全场景通用确认项

| 项目 | 结论 |
| --- | --- |
| 精灵替换曲线（`m_PPtrCurves`） | **全场景所有 AnimationClip 均为 0 条。** 与 `scene_10` 相同，替换精灵后动画不会把图还原回原版 |
| 精灵 PPU | 已查看的所有精灵均为 100（1 单位 = 100px） |
| 图片形式 | 背景底图 100% 为 `SpriteRenderer`；Spine 仅出现在 03·07·08·12 的动态小物件上（与 `scene_10` 文档 1-2 节表一致） |
| 滚动方式 | **旧式**：01~09 由图层父级 `Animator` 循环播放位置曲线（剪辑长度即循环周期）。**新式**：10·11·12 使用 `Scrollable`/`OffsetGroup`/`SceneScrollableControl` |
| `_cy` 资源包 | 无场景根/预制体，仅有**一张精灵图集纹理 + 几个 Sprite**（01：8 个、02：5 个、04：15 个 + 1 个剪辑、05：4 个 + 圣诞图集、06：1 个）。应为普通包中同名场景引用的追加图集，触发条件尚未确认 |
| `_fool` 资源包 | 非场景包，而是愚人节演出对象（`ParGuText`、`CatchCircle` 等，01_fool 有 297 个 GameObject）；`gamescene_11_fool` 是一张 `Scene11_Aprilfoolsday` 纹理 |
| `gamescene_dave` | 《潜水员戴夫》小游戏（`dave_game_main`、`DaveGameAnimationController`、`SkeletonPartsRenderer`）。非背景场景（`scene_NN`），也无 `SpriteRenderer` |
| `gamescene_common` | 音符/Boss/UI 特效预制体合集（`SpineActionController` 等），与背景无关 |

> 由于剪辑属于 Generic 类型，曲线存放在 `m_MuscleClip` 与 `m_ClipBindingConstant` 中；位置/旋转/缩放数量通过绑定的 `typeID`·`attribute` 统计，只有精灵曲线单独位于 `m_PPtrCurves`，据此长度判定。

## 2. 分场景汇总

| 场景 | SpriteRenderer（独立精灵） | Spine | 顶层子节点 | 场景专用脚本 | 滚动剪辑（循环周期） |
| --- | --- | --- | --- | --- | --- |
| 01 | 1714 (32) | 0 | `Bg` `Mid` `Near` `Near_air` | `DoublePlaySceneObjControl`, `DefaultEggControl` | `s01_floor` 0.75s, `s01_floor_air` 0.75s, `s01_well`/`_1`~`_5` 8~11s |
| 02 | 4183 (66) | 0 | `Bg` `Far_1` `Far_2` `Mid_2` `Near` `far_bg` `far_rocket` | 48 个 `SpriteMask`, `DOTweenAnimation`, `DefaultEggControl` | `s02_floor` 18.67s, `s02_far` 12s, `s02_Far_2` 13s, `s02_Mid_2` 5.25s 等 |
| 03 | 220 (49) | **35** | `Bg` `Default` `Far` `FxGhost_special` `FxParticle` | `DefaultEggControl`, 34 个 `Localization` | `s03_floor` 0.5s, `s03_closs_shot` 0.45s, `s03_long_shot` 4s, `s03_medium_shot` 15s |
| 04 | 330 (33) | 0 | `Bg` `Far` `Mid` `Near` `rain_sfx` | `DefaultEggControl` | `s04_floor` 2.83s, `s04_far` 3.17s, `s04_mid` 20s |
| 05 / _christmas | 64 (19) / 81 (20) | 0 | `Far` `Mid` `Near` `s05_scene_sfx` | 2 个 `BACandyEggHandler`（仅非圣诞版） | 见 `scene_10` 文档第 6 节 |
| 06 | 774 (62) | 0 | `Bg` `Bg_cat` `Bg_cat _Cy_static` `Bg_moutain` `Bg_tree_Touhou` `Far ` `FxParticle` `Light` `Mid` `Near` `far_floor` | 9 个 `DOTweenAnimation`, `DefaultEggControl` | `s06_floor` 0.8s, `s06_far` 12s, `s06_mid` 20s, `s06_bg_moutain` 21s |
| 07 | 256 (23) | 4（摩天轮） | `GameObject` `Near_road` `cloud` `far` `farlight_all` `mid` `par_star` `sky` `stars` | `GameAudioVisualization`, 128 个 `GCClip`（无 `DefaultEggControl`） | `s07_road` 4.08s, `s07_far` 89.9s, `s07_mid` 80s, `s07_cloud` 50s |
| 08 | 821 (68) | 2（月亮 `08_moon`） | `Bg` `Far_all` `Ice_all` `Mid_A_0` `Mid_A_all` `Mid_B_1` `Mid_B_all` `Mid_color` `Near_all` `water` | `DefaultEggControl` | `08_road` 18s, `08_near` 12s, `08_far`/`_far_2` 32/30s, `08_ice` 11.3s |
| 09 | 512 (69) | 0 | `Bg` `Far_all` `Mid_A_all` `Mid_B_all` `Mid_color` `Near_all` `par_leaves` | 无（也无 `DefaultEggControl`） | `09_near_floor` 10.5s, `09_far_a` 28s, `09_far_c` 60s |
| 11 | 296 (53) | 0 | `ScrollableGear` `par_star` | 与 `scene_10` 相同的克里普顿结构（`CryptonEggControl`、8 个 `Scrollable` 等） | 新式 `Scrollable` |
| touhou_black | 3 (2) | 0 | `Touhou_black` | 仅 `SceneSubControl` | 无 |

独立精灵数是按单张贴图名称去重后的数量，因此同一张图被复用的场景远少于渲染器总数；于是**按精灵名 → PNG 替换方案（`scene_10` 文档第 4 节 A 方案），每个场景只需准备 20~70 张 PNG 即可。**

### 最大尺寸精灵（便于绘制参考，宽×高 px）

| 场景 | 最大尺寸精灵前 3 名 |
| --- | --- |
| 01 | `s01_well_1_ba3` 511×271, `s01_well_1_ba4` 511×255, `s01_well_1_ba2` 511×255 |
| 02 | `S02_Station` 584×316, `mid_B5_Arknights` 1618×96, `S02_word` 1198×125 |
| 03 | `S03_Candles` 1858×471, `s03_far` 550×481, `s03_well_2` 250×660 |
| 04 | `s04_building_b4_Touhou` 568×640, `s04_Arknights_5` 664×464, `s04_Arknights_3` 725×356 |
| 05 | `s05_far_tree` 1250×513, `s05_floor` 1530×394, `s05_garbage_can_ba` 1318×428 |
| 05 圣诞 | `s05_far_tree_christmas` 1250×640, `s05_floor_christmas` 1530×394, `s05_bg_christmas` 666×620 |
| 06 | `far_uuz_tree_Touhou` 716×856, `middle_girl_Touhou` 692×556, `mountain` 460×440 |
| 07 | `tower` 647×1202, `roller_coaster_b` 789×531, `roller_coaster_a` 673×453 |
| 08 | `moon5` 1381×604, `sakura_tree 1` 990×672, `tree` 888×719 |
| 09 | `planet_glow` 923×923, `planet_01` 709×709, `floor_n_02` 1040×263 |
| 12 | `s12_far_c` 1893×719, `s12_middle_BIGb` 1575×729, `s12_far_b` 1565×661 |

（像 `s10_bg` 那样拉伸 16×16 小色块的图未列入。此排行是原图纹理像素尺寸，画面实际占比还需结合 `scale`。）

## 3. 各场景值得注意的细节

- **`scene_01`**：地面（`s01_floor`）与空中地面（`s01_floor_air`）各自按 0.75 秒周期独立滚动；地面灯光 `s01_floor_light_standby/_act` 只改 `SpriteRenderer` 颜色（类 212）。`DoublePlaySceneObjControl`（从名字看应为双人模式用）仅此场景有，未查看其行为。
- **`scene_02`**：拥有 48 个 `SpriteMask` 和 4183 个渲染器，最重度。存在带 `Arknights`、`Touhou`、`cy` 后缀的精灵变体（`mid_B5_Arknights`、`mid_B5_Touhou`、`s02_mid_h7B_cy`、`mid_F2_tuzi_Arknights`）及对应剪辑（`s02_mid_B5_arknights` 25.9 秒）。**切勿只凭名字断定在哪些曲目开启**（此前错把 12 号写成明日方舟就是前车之鉴，CUSTOM_CHART_GUIDE 第 5 节），开启条件需另读 `DefaultEggControl`。
- **`scene_03`**：唯一背景中存在 **35 个 Spine**（`Fire`、`Ghost2` 等，位于水井 `Well1/3`、`Well3_special`、`Well3_Wacca`、`Well3_Touhou` 下）的场景。水井变体在 `Default/Mid/` 下按曲种划分，另有 `FxGhost_special`。背景底图（`Bg`、`Far`）是精灵可替换，但水井的火焰与幽灵是 Spine，存在与 `scene_12` 相同的问题（不可直接替换图，需隐藏或走 Spine 换肤）。
- **`scene_04`**：独立精灵仅 33 个且混有 `s04_Arknights_1~5`、`s04_building_b4_Touhou` 等联动变体；`_cy` 包另有一个 `s04` 剪辑和控制器。是做精灵替换最轻量的候选场景（0 个 Spine、3 个滚动剪辑）。
- **`scene_05`**：已在 `scene_10` 文档第 6 节介绍；本次补充确认圣诞版（`scene_05_christmas`）作为**同一包内的独立根节点**存在，精灵带 `_christmas` 后缀，且仅非圣诞版带有 `BACandyEggHandler`；圣诞版飞行剪辑为 `s05_long_shot_christmas`（11.17 秒，5 个位置关键帧）。
- **`scene_06`**：剪辑 `s06_cat_ball_cy` 拥有 19 位置·19 缩放·11 旋转曲线，是单个最复杂剪辑；顶层有 `Bg_cat _Cy_static`、`Bg_tree_Touhou` 等联动专用子节点，且存在 **`Far `（末尾带空格）** 节点，按路径查找时需留心。
- **`scene_07`**：拥有 `GameAudioVisualization` + 128 根 `GCClip`（与 `scene_10` 同款频谱柱）。滚动周期极长（`far` 89.9 秒、`mid` 80 秒），接缝不易察觉；`mid/roller_coaster_A` 下有 4 个摩天轮 Spine（`sky_wheel_1`）；属于缺少 `DefaultEggControl` 的两个场景之一（07、09）。
- **`scene_08`**：`Mid_B`·`Mid_A` 剪辑带有 12~13 条位置轨迹，树木与房屋各有独立曲线（`08_mid_B` 13 条、`08_mid_A_1` 12 条），大幅改变精灵尺寸会出现错位。Spine 仅月亮（`08_moon`）一种。按曲目 uid 开启的 Bad Apple 黑白演出则切换至独立包 `gamescene_touhou_black`（`scene_touhou_black`，3 个精灵）。
- **`scene_09`**：剪辑内含对话框（`dialog_change_m/n`、`dialog_recover_m/n`），带有 **15~48 条旋转曲线**而非位置曲线，似乎只有该场景在背景内做了台词演出（未实机验证）。`planet_glow`（923×923）与 `planet_01` 是主要大背景图。
- **`scene_11`**：**直接沿用 `scene_10` 的贴图。** 同时打开两个包体解算精灵后，53 个独立精灵中有 52 个与 `scene_10_miku` 同名，与 `rin_len` 仅重合 29 个（余下 1 个未能解出引用）。由于自身包内没有图集且精灵指向 `scene_10` 包（自身 AnimationClip 也为 0 个，动画大概率也借用 `scene_10`，未直接追引用），单开 `gamescene_11` 一个精灵名也解不出。这也解释了 CUSTOM_CHART_GUIDE 第 5 节提到的“包很小（370KB）”，也印证了此前撤回“LEN 舞台”猜测的合理性（精灵以初音版为基准）。**若按名称匹配替换，`scene_10` 的 PNG 也会同时作用于 `scene_11`**（需决定这是否为预期行为）。曲中切换仅支持 1~10 与 12，因此 11 仅作整曲初始场景使用。
- **`scene_12`**：见 `scene_10` 文档第 5 节（无变动）。
- **`touhou_black`**：`scene_touhou_black` 仅有一个 `Touhou_black` 子节点与 3 个精灵（2 个独立精灵），即 `TouhouLogic.ReplaceBadAppleScene` 改名加载的目标，是要绘制图最少的一个场景。

## 4. 对自定义路径的影响（按 `scene_10` 文档第 4 节分类整理）

| 方案 | 可用场景 | 备注 |
| --- | --- | --- |
| A. 精灵名 → PNG 替换 | **全部场景** | 无精灵替换曲线故安全；01·02·06·08 渲染器较多，首次加载 `GetComponentsInChildren` 可能有开销，需每场景只遍历一次并缓存（`InitSceneObject` 仅在创建场景时调用） |
| 道具 Spine（03 水井·07 摩天轮·08 月亮·12） | 03·07·08·12 | A 方案不会改变它们；需关闭对应 `SkeletonAnimation` 或改换 Spine 皮肤 |
| B. 调整滚动数值 | **仅 10·11·12** | 01~09 位置曲线写死在剪辑内，无法调整周期/距离；平铺图必须匹配原周期间距才不露接缝 |
| 曲中切换 | 1~10·12 | 同样在 `InitSceneObject` 创建，由同一 Postfix 一并处理（`scene_10` 文档第 1 节） |

**适合作为起点的场景**：`04`（0 Spine、3 滚动剪辑、33 独立精灵）或 `touhou_black`（2 精灵），直接把在 `scene_10` 做出的方案推广即可；相反 `03`（35 Spine）和 `02`（4183 渲染器）应放到最后。

## 5. 尚待确认

1. `DefaultEggControl` 的开启条件（如何选用 `Arknights`/`Touhou`/`cy` 变体）：需在 ISIL 中阅读 `DefaultEggControl` 与 `SceneEggTag`，本次调研只看了包体数据。
2. `_cy` 包在何种条件下加载（`LoadFromName` 调用方）。
3. `scene_09` 的 `dialog_*` 剪辑在什么事件下播放，以及 `scene_01` 的 `DoublePlaySceneObjControl` 行为。
4. `scene_11` 中那 1 个未解出的精灵引用指向何处。
5. 实机验证与 `scene_10` 文档第 8 节一样尚未开展。
