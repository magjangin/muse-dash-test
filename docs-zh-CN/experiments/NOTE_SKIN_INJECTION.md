[한국어](../../docs/experiments/NOTE_SKIN_INJECTION.md) · [English](../../docs-en/experiments/NOTE_SKIN_INJECTION.md) · [日本語](../../docs-ja/experiments/NOTE_SKIN_INJECTION.md) · [简体中文](NOTE_SKIN_INJECTION.md)

> 本文档为韩语原版的翻译。

# 音符皮肤注入可行性调查

> 调查（2026-11-11）当天即在 `feature/note-skin` 分支实现，并在场景 04 官方曲目（`0-18`）中实机确认了 `0411_road`、`0411_air` 皮肤以原始大小正常显示。制作方法与倍率惯例见 [CUSTOM_SKIN_GUIDE.md](../guides/CUSTOM_SKIN_GUIDE.md)。
> 依据来自 ISIL（`GameMusicScene.PreloadGameObject`、`SpineActionController.Init`）以及使用 UnityPy 打开 `gamescene_05` AssetBundle 的结果。其他场景 Bundle 与公共 Bundle（红心、音符等）尚未打开核查。

## 结论

**判断可行。** 游戏本身已经在做同样的事：在 `SpineActionController.Init` 内部满足特定条件时，会把音符的 `SkeletonDataAsset` 替换为另一个（`DoctorSkInit` 的 `0613_road_rd_SkeletonData`、曲目 `66-8` 的 `1000_hp_SkeletonData`）。角色皮肤注入（`Patches/Skin/SkinInjectPatches.cs`）同样运行在同一个 `Init` Postfix 中。但若直接把现行角色注入器用于音符，以下 4 点不同：

| # | 现行角色注入器 | 音符所需方案 | 依据 |
| --- | --- | --- | --- |
| 1 | 对象名称完全匹配（`black_girl_battle(Clone)`） | 按音符数据的 `prefab_name` 选择 | 音符对象名称会变为 `{预制体}(Clone){objId}` |
| 2 | 固定 `scale` 为 `0.01` | 跟随原资源 `scale`（scene 05 音符为 **0.005**） | Bundle 中的 `*_SkeletonData.scale` |
| 3 | 仅读取 JSON | 保持 JSON（游戏原版为二进制 `.skel`） | Bundle 中的 `TextAsset` 名称与文件头 |
| 4 | 代码中硬编码 5 套文件 | 从曲目文件夹或配置中指定目标预制体 | `CustomSkinInjector.KnownBaseNames` |

## 1. 音符的生成路径

`GameMusicScene.PreLoad` → `PreloadGameObject(preObj, md, curScene, hasSceneChange)` 为每个音符各生成一个实例（已通过 ISIL 确认）。

1. 对预制体执行 `Instantiate`。
2. 将名称修改为 `原名称 + objId`（`Object.get_name` → `String.Concat(name, (Int16)…)` → `set_name`，ISIL 第 268~317 行）。
   示例：`051001_road_nor_1(Clone)` 后面会附加数字。**因此无法通过名称完全匹配来选中音符。**
   [CHECKLIST.md](../guides/CHECKLIST.md) 也提示“不要按名称部分匹配来选择”，
   因此应通过 `SpineActionController.m_MusicData`（在 `Init` 内部经 `StageBattleComponent.GetMusicDataByIdx` 填充）的 `noteData.prefab_name`/`uid` 来选择。
   由于存在 `m_MusicData` 为空的控制器记录（`GhostNoteIdentity`），将名称前 6 位 `uid` 作为辅助依据。
3. `NodeInitController.InitWithoutRun` → `SpineActionController.Init(idx, curScene)`（ISIL 第 456 行）。

音符不是从对象池取出复用的，而是每个音符各自拥有独立实例。因此只要在 `Init` Postfix 中替换一次，该音符自始至终都会使用该皮肤。
曲目中途切换场景时的按场景复制（`PreloadTmpGameObject`）已被 Mod 通过 `IsIgnoreCurrentNoteChecking` 拦下，因此在自定义谱面中不会生成（[SCENE_BACKGROUND_SWAP.md](SCENE_BACKGROUND_SWAP.md)）。

### `Init` 预先从骨骼抓取的字段

- `m_SkeletonAnimation`（`@0x38`）：组件引用，更换骨骼后依然有效。
- `m_Bones`（`@0x40`，`Dictionary<string, Bone>`）：由 `InitSkField(ska)` 填充。若用 `Initialize(true)` 重建骨骼，
  会**继续指向旧的 `Bone` 对象**。整个 ISIL 中未找到 `get_bones` 的调用点，但保险起见注入后应重新调用 `InitSkField(ska)`（未验证）。
- 抓取类音符会在 `PreloadGameObject` 中连接子对象 `Catch` 的 `BoneFollower.SkeletonRenderer`。若骨骼名称不同，可能无法跟随。

## 2. 自定义骨骼必须遵守的动画名称（动作契约）

游戏不会直接按动画名调用，而是经由预制体 `SpineActionController.actionData` 中记录的 **键 → 动画名** 映射表。
下表为从 `gamescene_05` Bundle 的预制体中读取的值。若自定义骨骼中**缺少右侧名称的动画，音符会在该动作时卡死或消失。**

| 预制体 | `in` | `note_out_g` | `note_out_p` | 其他 |
| --- | --- | --- | --- | --- |
| `051001_road_nor_1`（速度 1） | `in_nor_44` | `out_g` | `out_p` | |
| `051002_road_nor_2`（速度 2） | `in_nor_38` | `out_g` | `out_p` | |
| `051003_road_nor_3`（速度 3） | `in_nor_33` | `out_g` | `out_p` | |
| `051004_air_nor_1` | `in_nor_44` | `out_g` | `out_p`（启用随机顺序标志） | |
| `051007_road_up_1` | `in_up_30` | `out_g` | `out_p` | |
| `050401_nor_1`（连打） | `in_nor_44` | `out_g` | `out_p` | `note_multihit_hurt` → 随机 `hurt_1`/`hurt_2`/`hurt_3`，`note_multi_alive` → `out_nor_44` |
| `050404_down_1`（连打） | `in_down_27` | `out_g` | `out_p` | 同上 |
| `050301_road_nor_1`（齿轮） | `in_nor_44` | | | `note_destroy` → `destroy` |
| `050201_road_nor_1`（长按头部） | （空列表） | | | 非 Spine，见下文第 3 节 |

- `in_nor_44/38/33` 中的数字为入场动画长度（帧数）。速度 1、2、3 预制体各用其一（[NOTE_SPEED_DT.md](NOTE_SPEED_DT.md)）。**必须按谱面使用的速度种类制作对应数量的动画。**
- 原版 `0510_road.skel` 中还包含 `in_up_23/26/30`、`in_down_23/26/30`、`in_nor_44_hint`、`standby`。多个预制体会共用同一个骨骼。
- 幽灵音符（`xx=17`）通过 `in_nor_44` 中的 `ColorTimeline` 变透明。Mod 的透明度固定（[GHOST_NOTE_ALPHA_HOLD.md](GHOST_NOTE_ALPHA_HOLD.md)）以骨骼数据指针作为缓存键，预计也会独立作用于自定义骨骼（未验证）。
- 本表仅查看了场景 05。其他场景的数字（如 `in_down_27` 等）可能不同，必须直接读取目标预制体。

## 3. 原版资源形态（`gamescene_05` Bundle）

| 项目 | 值 |
| --- | --- |
| Spine 版本 | `3.8.99`（`.skel` 文件头）。Mod 的角色皮肤 JSON 同样为 `3.8.99` |
| 骨骼格式 | **二进制 `.skel`**（`0510_road.skel` 31KB 等） |
| `SkeletonDataAsset.scale` | **0.005**（`0503`、`0503_air`、`0510_road` 全部如此）。角色注入器固定为 `0.01` |
| 图集 | 普通怪物音符共用同一张场景公共图集（`s05_atlas.atlas`，2048×512）。齿轮（`0503`）与长按条身（`0509_*`）单独存放 |
| 长按音符（`0502`） | 非 Spine，使用贴图（`0502_road_body`、`0502_road_note_up` …）与 `0502_road_renderer` 预制体 |
| 圣诞节 | 仅 Boss 有单独骨骼（`0501_christmas.skel`），音符共用 |

由此得出的结论：

- **每个自定义音符各自拥有独立的 png·atlas·json 套件。** 无需修改公共图集，但由于材质不同，该音符会增加 DrawCall。
- 不要把 `scale` 写死为常量，应**在替换前读取原资源的 `scale`**，传给新建资源调用（`SkeletonDataAsset.CreateRuntimeInstance(…, scale)`），这样各场景不同的值也能自动适配。
- 运行时读取二进制 `.skel` 需要字节形式构建的 `TextAsset`，但 Unity 2019.4 没有 `byte[]` 构造函数。**因此自定义皮肤以在 Spine 3.8 编辑器中导出为 JSON 为前提。** 若要基于原版修改，需先将 `.skel` 导入编辑器（是否可顺利导入未验证）。
- 长按音符无法通过该方式替换，需要单独的贴图替换路径。

## 4. 实现（2026-11-11，尚未实机全验证）

先说明与最初草图相比发生变化之处：

- **套件按原骨骼名称选择，而非预制体名称。** 从 `ska.skeletonDataAsset.name`（`0411_road_SkeletonData`）去掉后缀得到 `0411_road`，对应游戏根目录 `skin test/note/0411_road/0411_road.json·.atlas·.png`（`NoteSkinRules`，目录规则见 `SkinFolderRules`；最初与角色同在 `skin test/{套件}/`，同日因音符套件增多拆分为 `note/` 与 `character/`，同时也兼容旧布局）。由于直接使用游戏自身持有的资源引用，既无需名称部分匹配，也不依赖 `m_MusicData`。在编辑器导入原版修改后再导出，名称天然匹配。
  共用同一个骨骼的预制体（速度 1、2、3 等）会一起替换，而契约检查按每个预制体分别执行。
- **同样应用于官方曲目。** 最初仅从自定义曲目文件夹 `note skin/` 读取，但考虑到实验阶段直接用官方曲目测试更快，同日改至 `skin test/`。随后同日又收窄为**仅对圣诞曲目生效**（`NoteSkinInjector.IsChristmasSong` → `ChristmasFestival.ShouldApplyNoteSkinForCurrentSong`，与背景、Boss 判定一致）。
  自 2026-11-13 起，`config.txt` 中的 `` `공식곡에서도 크리스마스 적용하기` ``（“官方曲目也应用圣诞效果”）仅用于背景与 Boss，不再纳入音符皮肤判定。
  已用 UnityPy 确认 `gamescene_04` Bundle 中存在 `0411_road_SkeletonData` 与 `0411_air_SkeletonData`（scale `0.005`）。
- 已被角色注入器替换过的骨骼（`CustomSkinInjector.IsCachedAsset`）不做干预。
- **首次实测（2026-11-11，场景 04 官方曲目 `0-18`）**：成功找到了套件，但创建图集时因 `Could not find matching atlas page in the texture array` 失败。原因是 `SpineAtlasAsset.CreateRuntimeInstance` 按 `Texture2D.name` 查找图集页行（`0411_road.png`），而当时给贴图取的名字是供日志用的 `note:0411_road`。
  现已改为从图集首行页名获取贴图名称（`NoteSkinRules.AtlasTextureName`）。构建失败的套件不会再次用同一批文件重试（避免每个音符都刷出异常日志）。
- **第二次实测：音符缩小一半。** 注入成功（scale `0.005`），但音符偏小。比对原版 `0411_road.skel`（Bundle）与皮肤 JSON 后发现，**所有骨骼坐标都恰好为 ½**（`body` `11.22,25.41` → `5.61,12.70`，`hp` `y` `150` → `75`；骨骼 `scale` 值相同）。
  游戏原版中角色（`char_1_bunny_SkeletonData` 等）与音符的 scale 均为 **0.005**，而角色注入器被固定为 `0.01`，所以采用相同工作流（导入后坐标为 ½）制作的皮肤在角色上看起来刚好是原大小（未经与原版角色直接比对，推测角色 JSON 同样为 ½）。
  经用户决定，音符也遵循此惯例，按**原 scale × 2**（`NoteSkinRules.RuntimeScale`）加载。未采用按骨骼比例自动修正的方案。
- 注入仅在 `Init` Postfix 中执行。若在 `OnControllerStart` 中调用 `Initialize(true)`，会清掉播放中的状态。
- 角色与 Boss 同样会经过 `Init`，因此按相同规则放置对应骨骼名称的套件也会生效（契约检查同样适用）。

代码：`Patches/Skin/NoteSkinInjector.cs`（注入）、`Patches/Skin/NoteSkinRules.cs`（名称与契约规则、`NoteSkinRulesTests`）、
`CustomSkinInjector.BuildAsset`（与角色注入器共用的套件构建器，含 `scale` 参数）。以下为最初草图。

### 最初草图

1. 在 `InjectHelper.TryInject` 中添加音符路径：通过 `m_MusicData.noteData.prefab_name`（缺失时取名称前半部分）→ 查找曲目文件夹下的 `note skin/{prefab_name 或 uid}/` 套件。
   仅在自定义谱面（`CustomPlaySession.Current.ShouldApplyExperimentChart`）时启用，不干预官方曲目。
2. 让 `CustomSkinInjector.GetOrBuild` 接收 `scale` 参数，缓存键改为 `(套件路径, scale)`。
3. 注入后立刻做契约检查：检查该预制体 `actionData` 中的动画名是否全部存在于新骨骼中，若有缺失则记入警告并**跳过注入**（宁可用原版音符，也不要卡死音符）。
4. `ska.Initialize(true)` 之后重新调用 `InitSkField(ska)`。
5. 由于每个音符都会调用 `Initialize`（加载一首歌期间数百到数千次），需测量并记录加载耗时；`GetOrBuild` 每个套件只构建一次。

## 5. 待实机确认事项

- [ ] `Init` Postfix 时点 `m_MusicData.noteData.prefab_name` 是否已填充
- [ ] 以 scale `0.005` 制作的 JSON 骨骼是否按原版同等大小与位置显示
- [ ] `in`/`out_p`/`out_g` 播放、连打 `hurt_*`、齿轮 `destroy` 是否正常
- [ ] 掉帧补偿（`NoteAnimationSyncPatch` 的 `currentAnimationTime` 调整）在自定义骨骼上是否对齐
- [ ] 1,000 音符以上曲目的加载耗时差异
- [ ] 重开（`GameRestart`）后皮肤是否依然保持（`OnControllerStart` 路径）
- [ ] 回退路径（`0-0`）与官方曲目是否保持完全无改动
