[한국어](CUSTOM_SKIN_GUIDE.md) · [English](CUSTOM_SKIN_GUIDE.en.md) · [日本語](CUSTOM_SKIN_GUIDE.ja.md) · [简体中文](CUSTOM_SKIN_GUIDE.zh-CN.md)

> 本文档为韩语原版的翻译。

# 自定义皮肤制作指南（角色 · 音符）

本文介绍如何替换角色和音符的 Spine 皮肤。两者使用**相同的文件格式、相同的加载器以及相同的缩放惯例**。
音符皮肤已于 2026-11-11 在场景 04 官方曲（`0-18`）中实机验证。

---

## ⚠️ 必须首先遵守的惯例：皮肤文件使用“原版一半坐标”，Mod 使用“原版倍率 × 2”

**制作新皮肤或修改皮肤读取代码时，务必成对遵守这一规则：**

| 一侧 | 所做处理 |
| --- | --- |
| 皮肤文件（Spine 编辑器） | 按常规导入原版 `.skel` 进行编辑。在此工作流下，**坐标会恰好变为原版的 ½**。不要单独更改导入/导出缩放倍率。 |
| Mod | 以原版资产 `scale` 的 **2 倍** 读取。游戏原版中角色和音符均为 `0.005`，因此实际值为 `0.01`。 |

打个比方，皮肤文件就像是**缩小到一半的图纸**，而 Mod 则是将其**放大 2 倍复印出来的复印机**。只有两边配合使用才能得到原版尺寸。

- 角色：`CustomSkinInjector.GetOrBuild` 固定为 `0.01`。
- 音符：`NoteSkinRules.RuntimeScale(原版 scale)` = 原版 × `HalfImportFactor`(2)。

### 这一惯例的由来（真实事故）

最初制作音符皮肤时曾尝试以“与原版相同倍率（0.005）”读取，结果**音符只有一半大小**（2026-11-11）。
对比游戏资源包中的原版 `0411_road.skel` 与皮肤 JSON 后发现，所有骨骼坐标都恰好是 ½：

| 骨骼 | 原版 `.skel` | 皮肤 JSON |
| --- | --- | --- |
| `body` | (11.22, 25.41) | (5.61, 12.70) |
| `fx` | (49.59, −39.31) | (24.79, −19.66) |
| `hp` | (0, 150) | (0, 75) |

角色之所以没有暴露这个问题，是因为从旧版 spine skin Mod 沿用过来的角色注入器把缩放写死为原版（0.005）的 2 倍即 `0.01`，半坐标皮肤阴差阳错地刚好以原版大小显示。因此音符也决定沿用同一惯例。
2026-12-05 与原版 `.skel` 直接核对确认：5 种角色皮肤与 14 个音符皮肤的骨骼位置全部恰好为原版的 ½（比例中位数 `0.500`），且骨骼数量和动画名称也与原版一致（[SPINE_STRUCTURE.zh-CN.md](../architecture/SPINE_STRUCTURE.zh-CN.md) 第 8 章）。

### 禁止事项

- **把 Spine 数据导入缩放改为 2 来制作“原大”皮肤**：Mod 会再次乘 2，导致**变成 2 倍大小**。
- **把 Mod 侧缩放改回原版（×1）**：所有现有角色和音符皮肤都会变成一半大小。
- **通过 `打包设置` 的缩放去凑尺寸**：这只会改变图片分辨率，音符与角色的实际大小不变。

若日后确需更改缩放惯例，必须将角色和音符**一并**修改，并重新导出所有已制作的皮肤。

---

## 1. 文件放置

在游戏根目录 `skin test/` 下**按类别**存放：角色放在 `skin test/character/{套装名}/`，音符放在 `skin test/note/{套装名}/`。
套装文件夹内放入 `{套装名}.json`、`.atlas`、`.png`。三个文件名与文件夹名必须完全一致。

```text
H:\muse dash hwa\skin test\
├── character\
│   └── char_1_rock\char_1_rock.json / .atlas / .png      # 角色（名称固定 5 种）
└── note\
    ├── 0411_road\0411_road.json / .atlas / .png          # 音符（原版骨架名）
    └── 0411_air\0411_air.json / .atlas / .png
```

- Mod 启动时会自动创建 `character/`、`note/` 以及 5 种角色套装的空文件夹。
- **旧版路径**（`skin test/{套装名}/`，2026-11-11 之前）仍会继续读取：仅当新路径没有同名套装时使用，并在日志中按套装记录一次 `옛 위치(...)에서 읽었습니다`。若两处同时存在，则新路径优先（`SkinFolderRules`）。
- 把音符套装放进 `character/` 不会读取（反之亦然），请勿混放分类文件夹。

| 类别 | 套装名称 | 替换目标 |
| --- | --- | --- |
| 角色 | `char_3_black`、`char_1_sleepy`、`char_1_rock`、`char_1_rampage`、`char_3_violin`（代码中固定） | 对应角色的战斗对象及分身（不含阴影） |
| 音符 | **原版骨架名**。若游戏中为 `0411_road_SkeletonData`，则命名为 `0411_road` | 使用该骨架的所有音符预制体（速度 1·2·3 等） |

- 音符皮肤**仅在圣诞曲目生效**：自定义曲仅限在 `info.txt` 中设置了 `크리스마스 … = 활성화`（或 `true`）的曲目（全局 `ForceChristmas` 不会泄漏到自定义曲）；官方曲则在 MelonPreferences 中开启 `ForceChristmas = true` 时生效。
  `config.txt` 的 `공식곡에서도 크리스마스 적용하기` 仅切换官方曲的背景与 Boss，不会开启音符皮肤。
  其余曲目（关闭圣诞选项的曲目）保持原版音符。可通过日志 `[NoteSkin] 크리스마스 곡이라 노트 스킨을 씌웁니다` 确认（2026-11-11 更改，此前为全曲目）。
  角色皮肤不受此条件限制，对所有曲目均生效。
- 整个功能的总开关是 MelonPreferences 中的 `EnableSpineSkin`。
- 若只想统一关闭角色皮肤，可在 `save custom key/config.txt` [8] 中设置 `캐릭터 커스텀 스킨=0`（或 `false`）（2026-11-15 新增）。
  所有角色会恢复原版外观，而音符皮肤保留生效。战斗中不会重读 `config.txt`，因此从下一局开始生效。
  哪个角色套用哪套皮肤由代码（`InjectHelper.TargetToBaseName`）决定。
- 游戏运行中修改音符皮肤文件后，会在加载下一首曲目时重新读取；角色皮肤则需要重启游戏。
- **材质直接沿用原版。** Mod 会复制原版骨架的图集材质（`PrimaryMaterial`），仅将贴图替换为皮肤 `.png`（`CustomSkinInjector.BuildAsset` 的 `materialPropertySource`）。双押分身（`*_ghost`）需要用专用着色器材质（`char_3_black_ghost_Material`：`_ColorR/G/B`、`_Alpha`、`_Distortion`）绘制与本体相同的贴图来呈现半透明天蓝色效果，因此分身资产会与本体分开构建（`SkinFolderRules.CharacterRole`）。若无法读取原版材质，则按旧方案使用 `Spine/Skeleton` 着色器创建并记录警告（2026-11-20 曾因全部分用 `Spine/Skeleton` 构建导致分身像本体一样不透明）。
  可在日志 `[Inject] … 스킨 주입 완료 (ghost, char_3_black_ghost_Material…)` 中查看实际使用的材质。
- **东方黑（`Bad Apple!!`）剪影支持**：本体（`*_touhou_black`，`PeroPeroGames/BadApple`）与双押分身（`*_ghost_Material_touhou_black`，`Unlit/Ghost`）的材质覆写（`CustomMaterialOverride` 与 `SkeletonRendererCustomMaterials.customMaterialOverrides`）也会一并继承，并与普通曲目分开缓存管理（`SkinFolderRules.CharacterCacheKey`，v0.17.10）。

## 2. 制作步骤

1. 使用 AssetStudio 类工具从游戏资源包中提取原版骨架（`.skel`）与图片。
   音符位于 `gamescene_{场景号}_assets_all_*.bundle` 中（例如 `0411_road` 在 `gamescene_04`）。
2. 用 Spine **3.8** 编辑器导入原版。**切勿修改缩放**（遵守上述惯例）。
3. 修改图片。**切勿删除或更改动画名称**（见第 3 节）。
4. 导出为 **JSON**（纹理图集：打包 → 附件）。若导出为二进制（`.skel`），Mod 将无法读取。
5. 将导出的三个文件放至 `skin test/character/{套装名}/`（角色）或 `skin test/note/{套装名}/`（音符）。

### 需要修改文件名时

导出的文件名取决于 Spine 层级树最顶部的**骨架名称**。在那里修改后重新导出是最稳妥的做法。
如果只手动重命名了文件，还必须同步修改 `.atlas` 第一页的文件名行（`0411_road.png`）。Mod 从该行获取纹理名称（`NoteSkinRules.AtlasTextureName`）；若不匹配，会因 `Could not find matching atlas page in the texture array` 报错失败。

## 3. 动画名称（音符动作契约）

音符预制体会按 `actionData` 中记录的名称调用动画（`in` → `in_nor_44`、`note_out_p` → `out_p` 等）。
只要皮肤中缺少其中任何一个名称，Mod 就**不会为该音符套用皮肤**，并输出日志：

```text
[NoteSkin] 0411_road: 프리팹 '...'이(가) 부르는 애니메이션이 없어 원본 노트를 씁니다: out_p
```

各预制体的名称表见 [NOTE_SKIN_INJECTION.zh-CN.md](../experiments/NOTE_SKIN_INJECTION.zh-CN.md) 第 2 节。

## 4. 新增与隐藏部件（角色）

已于 2026-11-13 使用 `char_1_rock`（贝斯凛）实机验证。

**原版角色动画的每个动作都会在 0 秒时重新指定所有现有插槽的图片。**
`char_1_rock` 的 30 个动画全部都在全部 25 个插槽上带有 `attachment` 关键帧。由此得出两条规则：

| 目标 | 可行做法 | 不可行做法 |
| --- | --- | --- |
| 挂载新部件（耳朵、尾巴等） | 在现有骨骼（如 `head`）下新建一个**新插槽**并放入图片。由于任何现有动画都不知道该插槽，无需关键帧即可从 `run` 到 `die` 全程跟随骨骼。即使 `die` 存在绘制顺序关键帧（`drawOrder`），层级也不会错乱。 | — |
| 消除或替换已有部件（贝斯 → 其他物体） | **直接覆盖该区域的图片本身**（重绘新图，或涂成全透明以隐藏）。 | 在基础姿态（Setup）把插槽图片设为“无”来关闭：下一个动作开始时立刻又会被打开（贝斯一直看得见）。 |

- 实验方式：在 `head` 骨骼上新增 `test_ear_L/R` 插槽（通过 `path` 复用现有 `silly_hair` 区域，洋红色）并清空 `weapon` 插槽的默认图片。
  结果：耳朵直到 `die` 都能自然跟随，而贝斯依然持续显示。
- **`die` 专用贴图**：`face_die` 只在 `die` 中出现（0.033 秒）。若只看平时动作来画很容易遗漏，制作皮肤时务必检查 `die`。
  `die` 在 0.367 秒还会切换为 `body_2` 与 `cloth_2`（与 Perfect 攻击动作共用），并调整右手与武器的绘制顺序。
- 其余角色套装尚未逐一检查关键帧结构。看样子应采用相同方式导出，若遇隐藏失效请优先排查此规则。

## 5. 通过日志确认

`생성 완료` 行每套皮肤仅输出一次，因此只在 `LogLevel = "Verbose"` 时显示；`노트 스킨 주입 N개째` 行在默认级别（Info）也会输出。

```text
[CustomSkinInjector] note:0411_road 커스텀 SkeletonDataAsset 생성 완료 (scale 0.01, material=0411_road_Material)
[NoteSkin] 노트 스킨 주입 1개째 (0411_road, 041102_road_nor_2)
```

- 若不是 `scale 0.01`，说明违背了缩放惯例（以场景 04·05 音符为准）。
- 若战斗途中覆写 `skin test/note/…` 文件生成了新资产，为防止对象池中仍在画面上的音符损坏，旧资产会暂存于 `NoteSkinInjector.RetiredAssets`，并在下次切换场景（`ResetSceneCache`）时连同下级资源（`Material`、`Texture2D`、`SpineAtlasAsset`、`TextAsset`）一并释放。
- 若音符以半倍或双倍大小出现，请优先检查上述缩放惯例。
- 若未见到 `생성 완료` 而出现 `[ERROR] ... 예외`，请检查文件格式或图集页名称。

## 相关文档

- [NOTE_SKIN_INJECTION.zh-CN.md](../experiments/NOTE_SKIN_INJECTION.zh-CN.md) — 音符生成路径、动作契约表、原版资产格式、实测记录
- [CHECKLIST.zh-CN.md](CHECKLIST.zh-CN.md) — 改动前检查清单（缩放惯例项）
