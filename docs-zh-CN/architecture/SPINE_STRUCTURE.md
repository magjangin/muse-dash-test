[한국어](../../docs/architecture/SPINE_STRUCTURE.md) · [English](../../docs-en/architecture/SPINE_STRUCTURE.md) · [日本語](../../docs-ja/architecture/SPINE_STRUCTURE.md) · [简体中文](SPINE_STRUCTURE.md)

> 本文档为韩语原版的翻译。

# Spine 结构地图 (Muse Dash 6.7.0)

> 2026-12-05 静态分析。在不运行游戏的情况下，使用 UnityPy 读取了 `H:\muse dash hwa\MuseDash_Data` 全部内容（共 5,224 个文件：5,219 个 AssetBundle + `.assets` 等），
> 并用自制的 Spine 3.8 二进制解包器（`tools/spine/skel38.py`）解析了提取出的全部 909 个 `.skel` 文件。
> 全部 909 个文件均**精准读取至最后一个字节**，解析错误为 0。重新测量的方法见[第 10 章](#10-重新测量的方法-toolsspine)。
>
> 自定义皮肤制作方法见 [CUSTOM_SKIN_GUIDE.md](../guides/CUSTOM_SKIN_GUIDE.md)，音符注入路径见
> [NOTE_SKIN_INJECTION.md](../experiments/NOTE_SKIN_INJECTION.md)。本文档记录其底层的**资源与运行时结构**。

## 0. 一览

| 项目 | 数值 |
| --- | --- |
| Spine 数据版本 | **3.8.99**（908 个）。唯一例外：`welcome_11` 的 `welcome11.skel` 为 3.8.90 |
| 运行时 | spine-unity 3.8（`Il2Cppspine-unity`），着色器 `Spine/Skeleton` · `Spine/Skeleton Tint` · `Spine/SkeletonGraphic` |
| 骨骼格式 | 全部为**二进制 `.skel`**（游戏内无 JSON 骨骼） |
| 纹理 Alpha | **预乘 Alpha (PMA)**。材质 `_StraightAlphaInput = 0`，像素检查亦为 PMA |
| 默认倍率 | `SkeletonDataAsset.scale` **0.005**（战斗、音符、胜利/失败、精灵）。例外见第 3 章 |
| 对象数量 | `SkeletonDataAsset` 967、`SpineAtlasAsset` 616、`SkeletonAnimation` 2,450、`SkeletonGraphic` 186、`SkeletonMecanim` 104 |
| 游戏包装器 | `SpineActionController` 2,405 个（挂载于几乎所有战斗 Spine 对象），用于抓音符的 `BoneFollower` 1,584 个 |

`SkeletonDataAsset`（967）多于 `.skel`（909）的原因在于**存在用不同图集再次复用同一 `.skel` 的资源**
（典型代表为双押分身 `*_ghost_SkeletonData`，第 4 章）。

## 1. 三种绘制方式

游戏通过三个组件绘制 Spine。使用哪个组件，更换皮肤的方式就不同。

| 组件 | 所在位置 | 谁驱动动画 | 用途 |
| --- | --- | --- | --- |
| `SkeletonAnimation` | 世界空间（战斗界面） | 游戏代码（`SpineActionController.PlayByKey` → `AnimationState`） | 战斗角色·音符·Boss、主界面背景、欢迎演出 |
| `SkeletonMecanim` | 世界空间 / UI 下方 | Unity `Animator` 控制器（`*_Controller`） | 主界面角色（`*_main_show`）、精灵、连击演出（`fx_combo_*`）、商店广告牌 |
| `SkeletonGraphic` | UI 画布 (Canvas) | 起始动画循环（`standby` 等）或 UI 脚本 | 结算界面胜利/失败、DLC 商店、欢迎界面、精灵 UI 显示 |

**模组目前处理的只有 `SkeletonAnimation`**（角色·音符皮肤，`SpineActionController.Init` Postfix）。
`SkeletonMecanim` 的动画名与 Animator 剪辑绑定，而 `SkeletonGraphic` 的材质为 UI 专用（`SkeletonGraphicDefault`），
因此无法直接沿用同一套注入器（第 9 章）。

## 2. 资源所在位置（AssetBundle 分类）

包含 `.skel` 的 AssetBundle 共 272 个。按 Bundle 名称（哈希前半部分）分类：

| 分类 | Bundle 名称 | `.skel` 数 | 组件 | 备注 |
| --- | --- | --- | --- | --- |
| 音符·Boss | `gamescene_01`~`12_assets_all` | 475 | `SkeletonAnimation` | 每场景 38~60 个。普通音符使用场景共用图集（`s05_atlas` 等） |
| 音符变体 | `gamescene_NN_fool`·`_cy` 等 | 0 | `SkeletonAnimation` | 不含骨骼，仅有**外部引用主 Bundle 中 `SkeletonDataAsset`** 的预制体 |
| 共用音符 | `gamescene_common` | 5 | `SkeletonAnimation` · `SkeletonGraphic` | 红心（`0002_hp`）·乐符（`0003_score`）·墙（`0011_wall`）·东方道具 |
| 角色战斗 | `char_N_名称_battle` | 85 | `SkeletonAnimation` | 第 4 章 |
| 角色主界面 | `char_N_名称_main` | 72 | `SkeletonMecanim` | `*_main_show`，**scale 0.5** |
| 角色胜利 | `char_N_名称_victory` | 59 | `SkeletonGraphic`（部分 Mecanim） | `standby` 循环 |
| 角色失败 | `char_N_名称_fail` | 52 | `SkeletonGraphic`（部分 Mecanim） | `standby` 循环 |
| 角色共用 | `char_N_common`、`char_common_battle` | 15 | — | 阴影 `char_N_shadow`、猫咪阴影 `char_0_shadow_cat` |
| 精灵 | `elfin_*` | 16 | `SkeletonMecanim` + `SkeletonGraphic` | 两个组件共用同一个 `SkeletonData` |
| 欢迎（登录演出） | `welcome_01`~`42` | 57 | 三者均有 | 许多骨骼带有音频事件（第 5 章） |
| 主界面背景 | `pnlhome`、`pnlhome&navigation` | 17 | `SkeletonAnimation` · `SkeletonGraphic` | 海洋世界背景 scale 0.5 |
| DLC 商店 | `pnldlc` | 9 | `SkeletonGraphic` | Logo·星星·闪电等 scale 0.01 |
| 选曲广告牌 | `pnlstage` | 8 | `SkeletonMecanim` | `advertising_*`、初音未来 Logo |
| 公司 Logo | `pnlwelcomecommon` | 6 | — | peropero/hasuhasu Logo |
| 连击演出 | `gamemain` | 5 | `SkeletonMecanim` | `fx_combo_0/1/2`（+东方黑版） |
| 戴夫联动 | `gamescene_dave`、`spi_*`（19 种鱼） | 28 | `SkeletonAnimation` | 鱼 scale 0.01 |

**1 代专辑封面不是 Spine。** 名称中带有 `cover`、`album`、`jacket` 的 `SkeletonDataAsset` 一个都没有，
选曲 Bundle（`pnlstage`）里的 Spine 只有广告牌（`advertising_*`）和初音未来 Logo（`miku_buy_LOGO`、`miku_name`）。

## 3. 倍率 (`SkeletonDataAsset.scale`)

| 数值 | 位置 |
| --- | --- |
| **0.005** | 战斗角色·阴影·分身、音符·Boss、胜利/失败界面、精灵、绝大多数欢迎界面 |
| 0.5 | 主界面角色 `*_main_show`、主界面海洋世界背景（`main_bg_OceanWorld_*`） |
| 0.01 | DLC 商店装饰（`logo`、`star`、`wing`、`lightning`）、戴夫鱼（`spi_*`）、部分主界面对话特效 |

0.5 和 0.01 侧看起来是因为父级 Transform 倍率不同（未确认）。制作皮肤时只需遵循**读取要替换的原版资源 scale 来使用**的现行方式（`NoteSkinRules.RuntimeScale`）即可。

## 4. 单个角色的构成（以 `char_1_rock` 贝斯手凛为例）

| Bundle | 骨骼 | 骨骼数 / 槽位 / 动画 | 绘制内容 |
| --- | --- | --- | --- |
| `char_1_common` | `char_1_shadow` | 4 / 1 / 22 | 战斗阴影（`rock_girl_battle_shadow`） |
| `char_1_rock_battle` | `char_1_rock` | 44 / 25 / 30 | 本体 `rock_girl_battle`，分身 `rock_girl_battle_ghost` |
| 〃 | `char_1_rock_cat` | 3 / 23 / 31 | 猫咪形态 `_cat`、`_cat_ghost` |
| `char_1_rock_main` | `1_rock_main_show` | 126 / 64 / 15 | 主界面（`SkeletonMecanim`，scale 0.5） |
| `char_1_rock_victory` | `1_rock_victory`（+`_hexie`） | 108 / 48 / 1 | 胜利界面（`SkeletonGraphic`） |
| `char_1_rock_fail` | `char_1_rock_fail` | 70 / 29 / 2 | 失败界面，皮肤 `default`·`rock` |

变体规则：

- **分身 `_ghost`**：与本体共用**同一个 `.skel` 和同一个 `.atlas`**，但单独持有一个 `SpineAtlasAsset` 并且只把材质换成专用着色器（`char_N_*_ghost_Material`）。
  因此才会多出一个 `SkeletonDataAsset`，这也是模组单独维护分身缓存的原因（[HANDOVER_NOTES.md](HANDOVER_NOTES.md) 第 1 节）。
- **猫咪形态 `_cat`**：在 3 根骨骼（`root`、`body_X`、`body_Y`）上为**每个动作分配一个槽位**（`run`、`jump`、`perfect1`…`perfect4`、`hurt`、`die` 等共 23 个），
  属于由动画点亮对应槽位的**换图式**结构，很难用骨骼动画皮肤方式替换。
- **和谐版 `hexie`**：分为独立骨骼（`*_hexie.skel`，对象名 `review`）或同一个骨骼内的 `hexie`/`origin` 皮肤
  （`char_1_bunny`、`char_3_evil`、`char_3_magic`、`char_3_maid` 战斗）。战斗预制体中 `initialSkinName` 为 `origin` 的就是这类。
- **肌肉 `_muscle` / `musclerin`·`muscleburo`·`musclemarija`**：独立角色骨骼。后三者是仅有 12 个动画（`in`、`run`、`road_hit_*`、`face_1~3`）的简化版。
- **东方黑**：通过 `*_Material_touhou_black` 材质与 `SkeletonRendererCustomMaterials`（531 个）覆写（骨骼不变）。

## 5. 骨骼内部情况（全量 909 个）

| 项目 | 数值 |
| --- | --- |
| 附件类型 | region 27,416 · mesh 19,383（其中权重网格 15,643） · clipping 604 · linkedmesh 420 · path 40 |
| 约束 | 含 IK 的骨骼 148 个、transform 52 个、path 16 个 |
| 皮肤 | 绝大多数只有 `default` 一个。2 个以上的有 75 个（和谐版 `hexie`/`origin`、赛车手 `Mad`/`Normal`、身体只在皮肤里的音符 `0301`·`0307` 等） |
| 混合模式 | 按槽位统计：normal 38,572 · additive 453 · multiply 91 · screen 69 |
| 暗色着色 (Tint Black) | 槽位带 dark color 的骨骼 144 个，使用 two-color 时间轴的 120 个 → 这正是材质为 `Spine/Skeleton Tint` 的原因 |
| 网格变形 (deform) | 动画中含 deform 键的骨骼 428 个 |
| 绘制顺序键 | 488 个 |
| 编辑器信息 (nonessential) | 包含 623 个 / 无 286 个。包含者的 FPS 为 30（619 个）、60（4 个） |

**Spine 事件几乎不用于战斗逻辑。** 带有事件的骨骼共 30 个，战斗侧仅有 `char_1_racer`（`BoomMusic`、`ScreenShakes`）和
音符 `0301`（`0301_portal`）两个。其余用于欢迎·主界面·胜利演出，其中 13 个在事件中带有音频路径（`*.mp3`/`*.ogg`）。
战斗判定时机不是由 Spine 事件决定，而是由游戏的 `SkeletActionData.actionEventIdx`（第 6 章）和音符数据决定。

## 6. 动画契约

### 6.1 角色：动作键 → 动画

战斗角色预制体的 `SpineActionController.actionData`（`SkeletActionData[]`）是一张**游戏调用的键 → 动画列表**映射表。
27 个键名在角色间通用（`char_run`、`in`、`char_hurt`、`char_jump_hurt`、`char_die`、`char_press`、`char_atk_miss`、`char_atk_g`、`char_atk_p`、
`char_jump`、`char_jumphit`、`char_jumphit_great`、`char_downhit`、`char_downpress`、`char_uphit`、`char_uppress_start`、`char_uppress`、`char_uppress_end`、
`char_uppress_hurt`、`char_big_press`、`char_bighit`、`char_up_press_s`、`char_down_press_s`、`char_up_press_s2b`、`char_down_press_s2b`、
`char_up_press_b2s`、`char_down_press_b2s`）。只有魔理沙额外多一个 `char_fly`（对比 `rock`·`marisa`·`bloodheir`·`rin`）。

`SkeletActionData` 字段：`name`（键）、`actionIdx`（动画名数组）、`isRandomSequence`（从数组中随机选一个：`char_atk_p` → `road_hit_perfect_1~4`）、
`isEndLoop`（循环最后一个）、`protectLevel`/`isSelfProtect`（防止被更低优先级动作打断）、`actionEventIdx`（每个动画的游戏侧事件编号，观测到 0·4·6·7·10，含义未确认）。

**每个角色不同的是右侧的动画名称。** 例如：贝斯手凛没有 `in` 动画，故键 `in` → `run`；没有 `up_hit`，故 `char_uphit` → `air_hit_perfect_4`。
同一角色的猫咪形态则是 `in` → `in`、`char_uphit` → `up_hit`。

动画名集合分为两代：

- **第 1 代 30 个**（`rock`、`rampage`、`bunny`、`santa`、`sleepy`、`worker`、`jk`、`joker`、`pilot`、`robot`、`zombie`、`black`、`evil`、`magic`、`maid`、`violin`、`yume`、`neko`）：
  `run` `standby` `jump` `jump_hurt` `hurt` `die` `press` `up_press_hit` `down_hit` `down_press_hit` `double_hit_1~2`
  `road_hit_perfect_1~4` `road_hit_great_1~3` `road_hit_miss` `air_hit_perfect_1~4` `air_hit_great_1~3` `air_hit_hurt` `air_press_end` `air_press_hurt`
- **第 2 代**：在第 1 代中去掉 `standby` 并增加 `in`·`up_hit`（`pirate`、`racer`、`thief`、`diver`、`exorcist`、`dancer`、`sister`、`spectre`、`miku`、全部猫咪形态等）。
  在此基础上附加角色特有动作：欧拉 `*_bug`、血族（Bloodheir）`*_big`·`big_small`·`small_big`、阿米娅 `*_fever_*`、灵梦/魔理沙 `air_die`·`fever`·`jump_to_down`、
  镜音铃/连 `*_cheer_*`（半数打击替换为应援动作）、W `*_perfect_5`、Clear `hit_miss`、Legend 布若缺少 `*_perfect_4`、赛马为 22 个精简版。

模组的角色皮肤拥有与原版完全相同的全部动画名（已确认 5 种，第 8 章）。
如果要为角色皮肤也加入像音符那样的契约检查，只需查看该预制体 `actionData` 中出现的名称即可（用 `tools/spine/actiondata.py` 转储）。

### 6.2 音符·Boss：命名规则

将场景 Bundle 475 个骨骼的动画名称中的数字统一替换为 `N` 后统计：

| 模式 | 数量 | 含义 |
| --- | --- | --- |
| `in_nor_N` / `in_up_N` / `in_down_N` | 603 / 381 / 273 | 登场（飞行）动画。`N` = 长度（帧数，30fps）→ 音符速度档位（[NOTE_SPEED_DT.md](../experiments/NOTE_SPEED_DT.md)） |
| `out_p` / `out_g` | 383 / 383 | 以 Perfect / Great 击中时 |
| `standby` | 361 | 待机 |
| `in_boss_N_N`, `boss_N_nor_N`, `boss_N_up_N`, `boss_N_down_N` | 345 / 156 / 12 / 12 | Boss 投掷的投射物 |
| `hurt_N`, `out_nor_N` | 48 / 36 | 连打（沙袋）击中/漏击 |
| `destroy` | 62 | 锯齿破坏 |
| `in_N_old`, `in_up_N_old`, `in_nor_N_explode`, `in_nor_N_hint` | 57 / 39 / 57 / 7 | 长条·爆炸·提示变体 |

Boss 为 `NN01`·`NN02`·`NN03` 系列（18 个），例如 `0401` 有 `in` `out` `standby` `hurt` `outside`
`close_atk_1_48` `far_atk_1(_start/_standby/_end)` `multi_atk_48(_end)` `multi_atk_hurt(_end)` `atk_1_to_2` 等 24 个。
单个音符的原版骨骼包含全部速度的动画（`0411_road`：`in_nor_33/38/44`、`in_up_23/26/30`、`in_down_23/26/30`、`out_p`、`out_g`、`standby`），
预制体通过 `actionData` 从中选取其中之一。

## 7. 游戏代码侧结构

```text
BaseSpineObjectController (idx, m_Sac, m_Renderer, m_CatchAir/Ground …)
 ├─ BaseEnemyObjectController     音符·Boss
 ├─ GirlActionController          战斗角色
 ├─ SubGirlActionController / MultiGirlActionController
SpineActionController (MonoBehaviour, 上述控制器的 m_Sac)
 ├─ m_SkeletonAnimation, m_Bones(Dictionary<string, Bone>: 由 InitSkField 填充)
 ├─ actionData / m_FeverActionData : SkeletActionData[]
 ├─ Init(idx, scene) → InitSkField / DoctorSkInit / MikuSkInit / CryptonSceneInit / JkSkillInit
 └─ PlayByKey(key) → TryGetSkeletActionData → PlayByData → SetAnimation/AddAnimation
```

- **音符抓取位置**：音符预制体的子对象 `Catch` 通过 `BoneFollower` 跟随骨骼。目标骨骼为 `Y`（1,177 个）、`body`（240）、`pc`（102）、`above_Y`（6）。
  自定义音符骨骼不可删除这些骨骼名。
- **游戏自身的骨骼替换装置**（皮肤注入的范本）：
  - `SpineActionController.Init` 内的 `DoctorSkInit`·`MikuSkInit`·`CryptonSceneInit`：按条件替换音符的 `SkeletonDataAsset`。
  - `SkinSwitchController`（`elfin_egg`）：向 `SkeletonGraphic` 轮流填入 `switchSkeletonDataAssets` 列表 → **替换 UI Spine 的官方路径**。
  - `SpineSkeletonGraphicOption`（本地化）：按语言切换 `SkeletonGraphic` 的 `SkeletonDataAsset`。
  - `ReplaceSpine`/`ReplaceSpinePart`：在 `SkeletonAnimation` 或 `SkeletonMecanim`+`Animator` 上一并替换资源与 `RuntimeAnimatorController` 的工具，但在 6.7.0 Bundle 中尚无使用处。
- UI 侧：`CharacterUISpineAnimationController`（顺序播放胜利/失败 `SkeletonGraphic`）、`PreWarmChildrenSkeletonGraphic`、`AddtiveSkeletonAnimationController`。

## 8. 纹理、材质与皮肤惯例验证

- 战斗·音符材质为 `Spine/Skeleton`（有暗色着色时为 `Spine/Skeleton Tint`），UI 为 `Spine/SkeletonGraphic` + `SkeletonGraphicDefault`。
  全部均为 `_StraightAlphaInput = 0`，纹理亦为 PMA（半透明像素中 99.5% 以上满足 RGB ≤ Alpha，其余为压缩噪点级别）。
  玩家自定义皮肤 png（5 种角色·14 种音符）在同一检查中也均为 PMA。**Spine 导出时的“预乘 Alpha (Premultiply alpha)”请保持开启。**
- 图集为 3.8 文本格式（`页面.png` / `size` / `format: RGBA8888` / `filter: Linear,Linear` / `repeat: none`）。若有多张图集页面，则每张页面对应一个材质。
- **将“皮肤文件为原版的 ½ 坐标”惯例与原版 `.skel` 直接进行了比对（2026-12-05）。** 5 种角色（`char_1_rock`·`char_1_rampage`·`char_1_sleepy`·`char_3_black`·`char_3_violin`）与
  14 个音符皮肤的骨骼位置比例中位数均为 0.500（部分音符为 0.4998~0.4999），骨骼数量和动画名称也与原版一致。
  此前角色侧只是“根据症状推测”，如今已是实测结果。

## 9. 对续作 (MD2) 的意义

据 AGF 2026 现场情报，2 代**不用 Live2D 只用 Spine，且专辑封面采用 Spine + 3D 混用**（2 代仓库 `docs/MD2_LAUNCH_CHECKLIST.md` 第 8 章 H）。
从 1 代结构中可以推导出：

1. **由于封面属于 UI，大概率是 `SkeletonGraphic`**（推测）。在 1 代中，UI 画布上的 Spine——胜利/失败、DLC、欢迎界面——全都是 `SkeletonGraphic`。
   目前模组的注入器只处理 `SkeletonAnimation`（替换 `skeletonAnimation.skeletonDataAsset` + `Initialize(true)`），因此对封面需要
   新建一条“替换 `SkeletonGraphic.skeletonDataAsset` + `Initialize(true)` + 材质设为 `SkeletonGraphicDefault` 系列”的路径。
   游戏的 `SkinSwitchController` 做的正是这件事，所以 2 代也先找同名装置。
2. **如果封面是 `SkeletonMecanim`**，则皮肤的动画名必须与 Animator 剪辑名一致。不要只换资源，要像 `ReplaceSpinePart` 那样连同控制器一起处理。
3. **先确认版本**：发售日用 `python -I tools/spine/skel38.py <文件>` 打开一个 `.skel`，第一行就会显示版本号。
   若不是 3.8（如 4.x），二进制格式不同，本解析器与 1 代皮肤（3.8.99 JSON）都无法直接使用，必须从 Spine 编辑器重新导出。
4. 动作键表（`actionData`）·`BoneFollower` 骨骼名·PMA·½ 坐标惯例在 2 代首次转储时即可用同一套工具直接比对。

## 10. 重新测量的方法 (`tools/spine/`)

全部为只读脚本，不会运行游戏。Python 3.12 + UnityPy 1.25（+ Pillow，numpy 仅在 PMA 检查时需要）。

| 脚本 | 作用 | 示例 |
| --- | --- | --- |
| `scan_bundles.py` | 从所有 Bundle 提取 Spine 相关 MonoBehaviour·TextAsset 列表生成 jsonl（10 进程约 95 秒） | `python -I tools/spine/scan_bundles.py "H:/muse dash hwa/MuseDash_Data" out/all.jsonl 10` |
| `census.py` | 从上述结果中仅重开含 `.skel` 的 Bundle 并全部解包 → 汇总 jsonl（约 7 秒） | `python -I tools/spine/census.py "H:/muse dash hwa/MuseDash_Data" out/all.jsonl out/census.jsonl` |
| `skel38.py` | 解包单个 `.skel`。加上 `--json` 可输出至骨骼·槽位·皮肤·附件·分动画时间轴 | `python -I tools/spine/skel38.py 0411_road.skel` |
| `actiondata.py` | 输出 Bundle 内预制体的 `actionData` 表 | `python -I tools/spine/actiondata.py <char_1_rock_battle Bundle> girl_battle` |
| `extract.py` | 从 Bundle 组导出 `.skel`/`.atlas`/png 并保存为 `sv-cli`·Spine 编辑器可读格式 | `python -I tools/spine/extract.py <Bundle目录> out char_1_rock_battle` |

输出（`out/`）请放在仓库之外（scratch 文件夹），其中包含游戏资源。

`skel38.py` 按与 spine-csharp 3.8 `SkeletonBinary` 相同的顺序读取，并通过核对读取至末尾的字节数是否等于文件大小（`parse=OK`）来自行校验。
`sv-cli info`（spine hwa）仅给出动画与皮肤列表，因此需要骨骼·槽位·事件·约束时请使用此工具。

## 11. 未知项

- `SkeletActionData.actionEventIdx` 值（0·4·6·7·10）的含义。用 ISIL 查看 `PlayByData` 应该就能解开。
- `*_main_show`（0.5）·DLC 装饰（0.01）的倍率与 0.005 不同的原因（推测为父级倍率）。
- 精灵的 `SkeletonMecanim` 对象与 `SkeletonGraphic`（`*_main_show`）中哪一侧在战斗中出现。
- `gamescene_NN_fool` 音符所引用的外部 `SkeletonDataAsset` 是否与主场景 Bundle 中的一致（仅确认到 CAB 路径 ID）。
