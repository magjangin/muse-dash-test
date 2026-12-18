[한국어](CUSTOM_CHART_GUIDE.md) · [English](CUSTOM_CHART_GUIDE.en.md) · [日本語](CUSTOM_CHART_GUIDE.ja.md) · [简体中文](CUSTOM_CHART_GUIDE.zh-CN.md)

> 本文档为韩语原版的翻译。

# 🗺️ 自定义谱面制作与配置指南 (Custom Chart Guide)

本文档汇总使用 Mod 内部自定义曲目系统（`HwaResourceManager`、`HwaBattleMediaController`、`BmsParser`）注入玩家自己的曲目、谱面（BMS）、音源（.ogg）与视频（BGA）并在游戏内游玩的完整流程与配置规格（速查手册）。

---

## 📁 1. 整体目录结构与文件构成

在游戏安装目录下新建 `hwa` 文件夹，并在其下为每首曲目建立独立的子文件夹：

```text
Muse Dash/
├── Mods/
│   └── muse-dash-custom-chart.dll   # 构建完成的 Mod DLL（与发布附件同名）
└── hwa/                            # 自定义资源根目录
    ├── 01_MyCustomSong/            # 第 1 首歌文件夹（按文件夹名排序映射为 1999-1）
    │   ├── info.txt                # 曲目配置文本（曲名、难度等）
    │   ├── chart.bms               # BMS 谱面文件（音符配置数据）
    │   ├── music.ogg               # 局内播放用背景音乐（BGM）
    │   ├── bga.mp4                 # 局内背景渲染用视频（BGA - 可选）
    │   └── cover.png               # 曲绘封面图（可选）
    └── 02_SecondSong/              # 第 2 首歌文件夹（映射为 1999-2）
        ├── info.txt
        ├── chart.bms
        ├── music.ogg
        ├── bga.mp4
        └── cover.png
```

> [!IMPORTANT]
> - `hwa/` 目录下的子文件夹会按照**文件夹名排序顺序（忽略大小写）**自动依次映射为局内虚拟曲目 UID `1999-1`、`1999-2`、`1999-3`…（`1999-0` 不是曲目，而是虚拟**专辑**的 UID）。
> - **该 UID 基于文件夹顺位，因此增删或重命名曲目文件夹会导致后面曲目的 UID 整体顺移。** 游玩记录按曲目文件夹名而非 UID 保存，并通过谱面指纹（BMS 哈希）校验，因此记录不会串到别的曲目上；但修改曲目文件夹名后，该曲原有的历史记录将无法延续。
> - 若 `hwa/` 文件夹下没有任何子文件夹，Mod 为方便调试会虚拟生成 **3 个默认测试槽位（화영왕 1~3，UID `1999-1`~`1999-3`）**。这些槽位没有 BMS，故使用 `ExperimentNotes` 默认数组（Boss 登场/退场音符，[NOTE_EXPERIMENTS.zh-CN.md](../experiments/NOTE_EXPERIMENTS.zh-CN.md)）。
> - 若 `hwa/` 根目录下没有子文件夹而直接放着 `.txt`/`.bms`，则会把 `hwa/` 本身当作一首曲目（`1999-1`）。

---

## 📝 2. 曲目配置文件（`info.txt`）编写规范

每首曲目的文件夹内必须存在描述元数据的文本配置文件（默认搜索优先级：`info.txt` 或 `info1.txt`）。

### 配置项清单与示例

按换行符分隔，自由编写为 `键: 值` 或 `键 = 值` 形式，支持注释（`//`）。解析阶段会自动规范化大小写与空格。

```text
// info.txt 示例
가져올곡: 0-0                 // 用于查找浅克隆(Thin Clone)原曲的搜索词（曲目 UID、标题、曲师）。若无 커스텀곡제목 也用作界面标题
가져올앨범: ALBUM1             // 用于缩小搜索范围的专辑（专辑 UID、JSON 名称、标题部分匹配）
씬번호: 4                     // 游玩时的局内背景主题编号（1：迪斯科，2：宇宙，4：复古风等）

커스텀곡제목: 나의 멋진 곡     // 最终显示在 UI 上的实际曲目韩文/多语言标题
커스텀아티스트: 화영왕        // 最终显示在 UI 上的作曲家名
레벨디자이너: 화영왕          // 显示在 UI 上的谱师名

// 难度设置 (1: Easy, 2: Hard, 3: Master, 4: Hidden, 5: Special)
난이도1: 4
난이도2: 7
난이도3: 11

// 分难度谱面文件（可选）。未填写的难度使用默认谱面。
난이도1 bms: easy.bms
난이도2 bms: hard.bms
난이도3 bms: master.bms

// 🌟 同步微调 (0.4.7+ 新增)
delay: -0.575123             // 延迟时间（秒，最高支持 28 位小数）
offset: -0.05123             // 判定偏移（秒，最高支持 7 位小数）

// 可使幽灵音符一直显示到判定线。
커스텀 곡 고스트 노트 보이기 = 활성화

// 按推荐表覆盖 dt 以使其正常显现。
dt를 권장 표로 고치기 = 활성화

// 无视日期将 5 号场景切换为圣诞背景与 Boss（仅当 씬번호 为 5 或曲中切至 5 号场景时生效）。
크리스마스 배경 = 활성화
```

### 🔍 参数详细说明

> [!IMPORTANT]
> **`info.txt` 最低必填键**：下表中的宿主识别键 **`uid`**、**`가져올곡`（`곡제목`/`title`）**、**`아티스트`（`artist`）** 三者中**至少必须有一个非空**，才会视作有效清单（仅写 `커스텀곡제목` 因缺少宿主识别键会被忽略）。文件夹内若存在多个 `.txt`，按**根目录（最浅层级）优先**：`info.txt` → `info1.txt` → 按文件名排序首个 `.txt` 读取。

| 韩文键候选 | 英文键候选 | 类型 | 说明 |
| :--- | :--- | :--- | :--- |
| *（键中包含 `uid` 的行，如 `내가 가져올 uid`）* | `uid` | 字符串 | 克隆原曲的 UID。填写时优先于下方的 `가져올곡`。**该原版曲目会在 Mod 中注册为“宿主”**，在 Discord 显示等处归类为自定义曲目，且在实验模式标签开启时选择该曲会应用自定义谱面（`ExperimentHost`）。 |
| **곡이름, 곡명, 곡제목, 가져올곡** | `song`, `title`, `music` | 字符串 | 两用：① 未填 `uid` 时用于搜索克隆原曲的关键词（匹配曲目 UID、标题、曲师、谱师）。② 未填 `커스텀곡제목` 时界面显示的标题。专辑 UID（如 `music_package_0`）不能作为曲目搜索词。 |
| **아티스트** | `artist`, `author` | 字符串 | 两用：① 未填 `uid` 时与 `가져올곡` 共同用于搜索克隆原曲（清单最低必填键之一）。② 未填 `커스텀아티스트` 时 UI 显示的曲师名。 |
| **가져올앨범, 앨범** | `album` | 字符串 | 缩小原曲搜索范围的专辑（部分匹配专辑 UID、JSON 名、标题，如 `ALBUM1`）。若按曲目关键词找不到，则使用该专辑内命中的第一首曲目；均失败则克隆默认曲目（`0-0`）。 |
| **씬번호** | `scene` | 整数 | 游玩时的局内视觉场景号（决定背景与障碍物美术）。参见下文“场景号与背景”。 |
| **커스텀곡제목** | `customtitle` | 字符串 | 局内 UI（选曲、准备界面）显示的实际标题。 |
| **커스텀아티스트, 커스텀곡아티스트, 커스텀작곡가** | `customartist`, `customsongartist`, `custommusicartist`, `customauthor` | 字符串 | 局内 UI 显示的曲师名。 |
| **레벨디자이너** | `leveldesigner` | 字符串 | 局内 UI 显示的谱师名。 |
| **난이도1 ~ 난이도5** | `difficulty1 ~ 5` | 整数 | 选曲界面显示的难度等级数值。 |
| **난이도1 bms ~ 난이도5 bms**（`난이도1 채보` 亦可） | `difficulty1 bms ~ 5`, `difficulty1 chart ~ 5` | 文件名 | 该难度下实际游玩的谱面文件。参见下文“分难度谱面”。 |
| **지연, 지연시간, delay** | `delay` | 实数 | 曲目音乐演出延迟属性（`DBStageInfo.delay`），无损保留至**最多 28 位小数**。 |
| **싱크, 오프셋, offset** | `offset` | 实数 | 音符判定线及演出基准偏移（`StageBattleComponent.offset`），无损保留至**最多 7 位小数**。 |
| **커스텀 곡 고스트 노트 보이기** | `ghostnote` | 启用/禁用 | 让幽灵音符（UID `xx=17`）在接近判定线时不消失。除 `활성화`/`비활성화` 外还支持 `true`/`false`、`on`/`off`、`켜기`/`끄기`、`1`/`0`。**若省略**，则沿用官方曲全局设置（`config.txt` 的 `공식곡에서도 고스트 노트 보이기`）。 |
| **dt를 권장 표로 고치기**（键中包含 `권장표`、`권장dt`、`dt보정` 的行） | `fixdt`, `recommendeddt` | 启用/禁用 | 开启后会忽略 WAV `_dt`，按音符系列与速度以推荐 `dt` 覆盖；不写或关闭时原样采用 WAV `_dt`，仅对越界值输出警告；明确写明 `비활성화` 的曲目还会在日志中预览若开启将被校正的音符。推荐表与允许范围见 [DT_RECOMMENDED_TABLE.zh-CN.md](DT_RECOMMENDED_TABLE.zh-CN.md)。 |
| **크리스마스 배경**（键中包含 `크리스마스` 的行） | `christmas`, `xmas` | 启用/禁用 | 开启后无视日期将该曲 5 号场景改为 `scene_05_christmas`，5 号 Boss（`0501_boss`）改为圣诞 Boss。**由于圣诞版仅存在于 5 号场景**，仅当 `씬번호: 5` 或曲中通过 `000405` 切至 5 号场景时可见；不写或关闭时沿用游戏日期判定（12 月 24、25 日）。参见下文“圣诞背景”。 |

### 🎚️ 分难度谱面

`난이도N` 是选曲界面显示的等级数字，而 `난이도N bms` 是该难度实际游玩的谱面文件，两者分开填写：

```text
난이도1: 3
난이도2: 7
난이도3: 11
난이도1 bms: easy.bms
난이도2 bms: hard.bms
// 未写 난이도3 bms，因此 Master 使用默认谱面（按以下规则选出的文件）。
```

- **文件位置**：以 `info.txt` 所在文件夹为基准。支持子文件夹（`charts/easy.bms`），但不接受曲目文件夹外或非 `.bms` 文件。
- **默认谱面**：未单独指定文件的难度所用的谱面。在未分配给任何难度的文件中优先选 `chart.bms` / `main.bms` / `test.bms`，若无则选按字母序排首的文件；若所有文件均已分配，则在全部文件中按同样规则选取。不含任何 `난이도N bms` 行的曲目照旧由所有难度共用同一个文件。
- **值异常时**：若文件不存在、路径不合规或无法读取，会记录原因到日志，该难度回退使用默认谱面。
- **选曲界面显示的难度**：必须填写 `난이도N` 数字才会显示该难度；仅写 `난이도N bms` 会在日志留下警告。
- **宿主曲目**：可以使用宿主曲目本身没有的难度。游戏会先加载宿主的谱面资产（`<song>_map<N>`）再替换音符；若宿主缺少该难度，会自动借用已有难度的资产替代（例如没有 Master 的 `0-4`）。
- **游玩记录**：按难度分开存储（`record/{曲目文件夹}_{难度}.json`），并与该难度谱面指纹校验。更换某个难度的文件不影响其他难度记录；此前用单文件累积的旧记录仅在 `난이도N bms` 指定了新文件的难度上不展示（不会删除文件）。
- **切换谱面又改回时**：用另一谱面打一局后，旧谱面记录会被归档至 `record/archive/{曲目文件夹}_{难度}.{谱面指纹}.json`，换回原谱面时会自动恢复显示（v0.16.6）。
- **文件编码**：`info.txt` 与 BMS 推荐使用 UTF-8，但也兼容记事本“ANSI”（CP949）与 Shift-JIS（v0.16.6）。
- **实时重载（PC）**：保存曲目文件夹中的 `.bms` 会按难度重新加载该曲谱面；修改 `info.txt` 后需重启游戏生效。
- **全曲共享项**：音源、`delay`、`offset` 与场景号不分难度，整首曲目共用一份。

### 🎨 场景号与背景（2026-10-25 确认）

`씬번호: N` 会加载游戏的 `scene_NN` 背景（在 `GameMusicScene.LoadScene` 中改名替换）。曲中切换使用 WAV 名为 `0004NN_..._dt0.wav` 的音符，仅支持 1~10 与 12（[SCENE_CHANGE_NOTES.zh-CN.md](SCENE_CHANGE_NOTES.zh-CN.md)）。

游戏目录包含 `01`~`12` 号背景资源包（`gamescene_NN_assets_all_*.bundle`）。下表依据**游戏曲目配置文件**（通过 UnityPy 从 `config_others_assets_album*` 包内 JSON 提取的 `scene` 字段）与实机确认整理：

> **勘误记录**：起初仅因包内出现 `Arknight` 字样而将 12 号写成明日方舟，这是错误的。12 号实际是翡翠乐园（2026-10-25 实机确认）。切勿仅凭包内字符串主观断定主题。

| 场景号 | 使用它的官方曲目（以配置文件为准） | 备注 |
| --- | --- | --- |
| 1~6 | 绝大多数常规曲目（1 号 209 首、2 号 86 首、3 号 67 首、4 号 47 首、5 号 144 首、6 号 31 首） | 5 号为糖果系，同包内含圣诞版（`scene_05_christmas`）（见下文） |
| 7 | `29-0`~`29-5`（Groove Prayer、FUJIN Rumble 等） | |
| 8 | 东方曲目（`42-*`、`55-*` 等 30 首） | Bad Apple 黑白演出不是开关选项，而是靠曲目 UID 触发（见下文） |
| 9 | `48-*`（glory day、OBLIVION 等 15 首） | |
| 10 | 初音未来 · VOCALOID 曲目（`66-*`、`70-*`） | 有**初音版与铃·连版两种样式**（见下文）。包内含 `s10_len`、`s10_kaito`、`s10_flag_rin`、`s10_guitar_rin` 等铃·连舞台图片，10 号敌人骨架自带 `Miku`/`RinLen` 皮肤 |
| 11 | 仅 `72-0` 一首（P E R O P E R O 兄☆貴☆乱☆舞，仅含 Hard `?` 难度的特殊曲目） | **不在官方主题列表中。** 配置文件里写 `scene_11` 的只有这一首，且包体 `gamescene_11`（约 370KB，远小于其他场景）确实存在。此前仅凭包内对象名（`Kagamine`、`Len`、`Kaito`、`AnimMiku`）推测为“LEN 舞台”因证据不足已撤回 |
| 12 | `84-0`（喵斯摇）、`87-5`（大家好） | **翡翠乐园**（实机确认） |
| 13 | `93-0`（Serve, Sushi, Serve!） | 无 `gamescene_13` 包。因属《潜水员戴夫》曲目，推测使用 `gamescene_dave` 包（未确认）。不在 Mod 的曲中切换表内 |

**明日方舟并非场景号。** 明日方舟曲目（`59-*`、`82-*`）在配置中使用 1、2、4 号等普通场景。`OPERATION` 卡片等明日方舟演出由曲目所属**专辑**（`music_package_59`/`music_package_82`）触发（[ARKNIGHTS_SCENE_INTRO.zh-CN.md](../experiments/ARKNIGHTS_SCENE_INTRO.zh-CN.md)）。

**10 号 初音版 / 铃·连版（ISIL 确认）**：`SpineActionController.CryptonSceneInit` 默认给 10 号场景的敌人骨架套用 `Miku` 皮肤，满足下列条件时改为 `RinLen` 皮肤：

- 所选角色为初音未来（角色编号 25）→ 恒为初音版
- 否则若曲目位于 `DBMusicTagDefine.IsRinLenEggSong` 列表（`70-0`、`70-1`、`70-2`、`70-3` — 镜音 4 曲）或所选角色为镜音铃·连（角色编号 26）→ 铃·连版

以上以敌人皮肤为准，背景舞台图片（`s10_len` 等）的切换位置尚未追踪。自定义曲目（uid `1999-*`）不在该列表中，预计仅在使用镜音铃·连游玩时呈现铃·连版（未实机确认）。

**Bad Apple 黑白演出（ISIL 复核，2026-10-25）**：不是配置开关。

- `DBTouhou.AwakeInit` 在战斗准备阶段通过 `isBadApple = (DBBattleStage.m_MusicUid == "42-0")` 决定（`42-0` = Bad Apple!! feat. Nomico）。写入该值的入口（`set_isBadApple`）仅此一处，设置界面或其他代码没有修改途径。
- 为真时，`GameMainSpecialLogic.BadAppleLogic`、`FeverEffectManager.InvokeBadAppleFever`/`InitFeverBadApple` 以及 20 余处 `TouhouLogic.ReplaceBadApple*` 调用会将背景（`scene_08` → `scene_touhou_black`）、特效、长按与红心/音符配色、Fever、角色、精灵及 Boss 画面切换为黑白版。
- `TouhouLogic.ReplaceBadAppleString` 除少数预设名（`fx_hp_ground`、`dust_fx`、`girl_fx_atk_*`、`hp_on_note` 等）外，都会在**名称末尾追加 `_touhou_black`**。若使用了没有黑白版贴图的音符或特效，可能会找不到资源。
- 同函数中的 `isTouhouEasterEgg` 是在用东方角色（`DBSkill.isTouhouRole`）游玩弹幕谱面（`SpecialSongManager.IsBarrageBms`）时触发的另一个独立彩蛋。
- **在自定义曲目中开启的途径**：虚拟曲目（uid `1999-*`）无法触发。但若在 `info.txt` 中写 `uid: 42-0` 通过官方 Bad Apple 宿主路径（`ExperimentHost`）游玩，因选中曲目 uid 为 `42-0`，预计会开启黑白演出；不过尚未实机确认，且存在上述 `_touhou_black` 命名问题及宿主路径记录不经存档清理的问题。

**愚人节背景与变鸟敌人**：当电脑日期为 **4 月 1 日** 时，`BattleHelper.isFool` 为真（ISIL 确认），游戏使用 `_fool` 版背景包（`gamescene_NN_fool_*`）与 `FoolEnemyController`，敌人变成小鸟的就是这一版本。01~12 号资源包全部存在；具体由哪个函数切换为 `_fool` 版尚未追踪。

**圣诞背景没有单独的场景号。** 仅当满足以下任一条件时，游戏的 `GameMusicScene.SceneFestival("scene_05")` 才会将 5 号场景切换为 `scene_05_christmas`（ISIL 确认，2026-11-11 复核）：

- 电脑日期为 12 月 24 日或 25 日（直接读取 `DateTime.Now`，不经 `BattleHelper.isChristmas`）
- 当前曲目 UID 为 `43-68`、`0-47`、`38-1` 之一

由于 `LoadScene` 在初始场景及曲中切换目标场景时都会调用该函数，曲中切进 5 号场景同样会变成圣诞版。Boss 也采用相同结构：`Boss.BossFestival("0501_boss")` 在 `BattleHelper.isChristmas` 为真或 UID 为 `0-47`/`38-1` 时返回 `0501_boss_christmas`。

仅靠游戏自身判定，自定义曲目（uid `1999-*`）只会在圣诞两天生效。Mod 额外提供了三条途径（`ChristmasFestivalPatch.cs`）：

| 方法 | 作用范围 | 改变内容 |
| --- | --- | --- |
| `info.txt` 的 `크리스마스 배경 = 활성화` | 仅该自定义曲目（已拦截全局 `ForceChristmas` 防止泄漏至自定义曲） | 5 号场景背景、5 号 Boss、音符皮肤（`skin test/note/`） |
| `save custom key/config.txt` 的 `공식곡에서도 크리스마스 적용하기 = true` | 仅官方曲目 | 5 号场景背景、5 号 Boss（音符皮肤与 `isChristmas` 不变） |
| MelonPreferences `ForceChristmas = true`（`UserData/MelonPreferences.cfg` 的 `[muse-dash-custom-chart-features]`） | 官方曲目 + 全局 `BattleHelper.isChristmas` 判定 | 官方曲背景、Boss、音符皮肤 + 所有读取 `BattleHelper.isChristmas` 之处（`GameInit.SpecialLogic`、`ItemManager.ChristmasItemLogic`、`MainManager.InitLoading`） |

`ForceChristmas` 是为在 12 月 24 日前实机查验圣诞演出而设的测试开关，默认关闭。单曲选项不去碰 `isChristmas`，是因为后者会连道具、加载界面等与曲目无关的地方一并改掉。

此外还有 `_cy`、`_fool`（愚人节）、`dave`、`touhou_black` 资源包，但无法通过整数 `씬번호` 选择（`씬번호` 仅拼出 `scene_NN`）。

---

## 📊 3. BMS 谱面文件（`.bms`）编写与映射

Mod 在曲目文件夹中按顺序优先查找 `chart.bms`、`main.bms`、`test.bms`，均不存在时则解析找到的第一个 `.bms` 文件。

BMS 内 `#WAVxx` 资源声明规则与音符类型映射要点如下（详细映射参见 [BMS 解析与映射指南](BMS_PARSING.zh-CN.md)）：

### WAV 文件名与局内音符的核心关系
使用专用 Muse Dash BMS 编辑器制作的 `.bms` 中 `#WAVxx` 区域填写的文件名遵循如下命名法（普通 2 位 BMSE/iBMSC 等无法输出 3 位 Base36 单元格 `000~ZZZ`）：
- 格式为 `[6位UID]_[谱师说明]_dt[时间偏移].wav`，例如 **`011001_일반 지상 노멀_dt1.48.wav`**。
- **6 位 UID（`zzxxyy` 结构）**：
  - 前 2 位（`zz`）：表示场景系列（例如 `05` ➡️ `scene_05`）。
  - 中间 2 位（`xx`）：决定**音符类型**的核心编码：
    - `10`/`11`/`12`：普通单击音符
    - `02`：长按（长按的起点与终点必须由同一 WAV 编码成对匹配）
    - `03`：齿轮障碍物
    - `04`：沙袋（可多击连打）
    - `06`/`07`/`08`：Boss 弹幕 / 发射物
    - `09`：Boss 齿轮障碍物
    - `17`：幽灵音符
  - 后 2 位（`yy`）：指代轨道与方向：
    - `01` 地面默认、`04` 空中默认、`07` 地面 Up、`10` 空中 Up、`13` 地面 Down、`16` 空中 Down
    - 各值 +1、+2 对应同轨道·动作的速度 2、3（例如 `02` 地面默认速度 2）。不同速度对应不同 dt → [NOTE_SPEED_DT.zh-CN.md](../experiments/NOTE_SPEED_DT.zh-CN.md)
- **特殊预制体（红心、音符）**：
  - 以 `0002` 前缀开头会成为回血红心音符，音效自动补正为 `sfx_hp`。
  - 以 `0003` 前缀开头会成为得分音符，音效自动补正为 `sfx_score`。

---

## 🎵 4. 音频（BGM）· 视频（BGA）· 封面（cover.png）注入规格

### ① 自定义 BGM（`.ogg`）
- **格式**：必须为 **OGG Vorbis** 格式。
- **文件名查找顺序**（曲目文件夹及其子文件夹，文件名比较不区分大小写）：
  1. 与曲目文件夹内配置 txt（如 `hwa info.txt`）除去扩展名后同名的 OGG 文件。
  2. 文件名中包含 `bgm`、`battle`、`music`、`song` 关键词的 OGG 文件。
  3. 文件夹内按字母序排列的第一个 OGG 文件。
- **选曲界面试听也遵循同一规则播放同一文件**（`SongAudioFiles`）。此前试听曾有一套单独规则（只看 `demo` 关键词而不匹配 txt 同名），导致拥有多个 OGG 的文件夹在试听与战斗时可能播放不同文件。
- **原理**：通过 Unity 的 `UnityWebRequest`（`DownloadHandlerAudioClip`，流式加载）异步读取后，将剪辑填入**游戏用于播放原曲的 BGM 音源（`AudioManager.bgm`）**循环播放（6.7.0 起优先使用游戏引用而非按名搜索，见 [CHECKLIST.zh-CN.md](CHECKLIST.zh-CN.md)）。仅当获取不到该引用时才按名查找，仍找不到则新建专用音源 `"HwaBattleBgmSource"`。

### ② 自定义 BGA 视频（`.mp4`）
- **格式**：推荐使用 **MP4（H.264 编码）** 视频格式。
- **文件名查找顺序**：文件夹内按字母序排列的第一个 MP4 文件。
- **原理**：
  - 在局内摄像机下动态构建名为 `"VideoBackgroundQuad"` 的平面网格。
  - 实时计算摄像机纵横比（`aspect`）与视口大小（`orthographicSize`），将 Quad 调整至刚好铺满屏幕。
  - 套用 `Unlit/Texture` 优化着色器材质，通过 `VideoPlayer` 组件的 Material Override 技术叠加播放视频。
  - 渲染排序层为 `Default`，顺序为 `-22`：覆盖场景背景（顺序 ≤ -27）与 Fever 背景演出（≤ -23），而角色影子（-21）、精灵（-20）、角色、音符与 UI 显示在其上方。12 号场景的前景光照（`s12_light_near`）与顺序 0 的前景装饰也会留在 BGA 上方。
  - **视频声音默认关闭**（`VideoPlayer.audioOutputMode = None`）。即使放入带音轨的 MP4，也只会听到 BGM（`.ogg`）。仅当希望听着视频里的声音核对同步时，可在 `save custom key/config.txt` 中设置 `시네마소리=true`（从新开一局起生效，`Direct` 输出）。开启后即便视频音频与 BGM 只差几十毫秒，也会像回声一样重影播放。将视频对齐 BGM 位置以及 ±15% 精细速度追随由 `HwaSyncManager` 负责，与声音开关无关。

> [!TIP]
> **暂停/恢复**：
> 游戏暂停（Pause）与恢复（Resume）时，**Mod 会联动暂停并继续播放视频（`VideoPlayer`）。** 由于自定义 BGM 放入了游戏的 BGM 音源（`AudioManager.bgm`），会直接跟随游戏自身的暂停处理；Mod 的 BGM 暂停代码仅在新建专用音源（`HwaBattleBgmSource`）的回退场景下生效。

### ③ 自定义封面图（`cover.png`）
- **文件名**：曲目文件夹内准确命名为 **`cover.png`**。
- **格式**：推荐 PNG（也支持解码 JPG），推荐**正方形**（如 `360×360`、`1024×1024`、`2048×2048`）。
- **可选项**：若缺失该文件，则直接展示宿主原曲封面，不会报错。
- **生效位置**：单个 `cover.png` 会同时注入以下 3 处：
  1. 选曲列表中的曲目单元格封面（`ImgCover`）
  2. 选曲/关卡界面中的唱片圆盘（专辑封面，`m_StageImg`）
  3. 结算报告卡片中的封面（`imgCover`）
- **原理**：`CoverImageManager` 将 `cover.png` 解码为 `Texture2D`/`Sprite`，并维护**最多 64 首的 LRU（最近最少使用）缓存**，对被淘汰封面的原生 `Sprite`/`Texture2D` 立即释放，防止长时间游玩导致显存泄漏。文件不存在或解码失败的 UID 会记入负缓存以减少无效磁盘 I/O。

### ④ 音符皮肤（`skin test/note/`，2026-11-11 新增 · 场景 04 实机验证）

> 制作方法与**缩放惯例**以 [CUSTOM_SKIN_GUIDE.zh-CN.md](CUSTOM_SKIN_GUIDE.zh-CN.md) 为基准文档，下文为概要：

- **位置**：游戏根目录下的 `skin test/note/{名称}/` 文件夹。角色皮肤放在 `skin test/character/{名称}/`（旧位置 `skin test/{名称}/` 仍兼容读取）。
  **仅对开启圣诞的曲目生效**（`크리스마스 배경 = 활성화`，见上文“圣诞背景”表）。官方曲与未开启圣诞的曲目使用原版音符。
- **文件**：从 Spine 3.8 编辑器以 **JSON** 导出的 `{名称}.json`、`{名称}.atlas`、`{名称}.png` 三个文件，不支持二进制 `.skel`。
- **命名**：必须与**要替换的原版骨架名称**一致。例如要替换游戏中的 `0411_road_SkeletonData`（场景 04 包），应放在 `skin test/note/0411_road/0411_road.*`。若从编辑器导入原版修改，骨架名本来就一致，直接放入导出文件即可。由于同一套骨架会被多个音符预制体（速度 1·2·3、上下等）共用，这些音符会一并变更。
- **大小**：与角色自定义皮肤采用相同惯例。将原版 `.skel` 导入 Spine 时坐标会减半，因此 Mod 以原版资产 `scale` 的 **2 倍** 读取（场景 04·05 音符：0.005 → 0.01，与角色注入器固定的 0.01 相同）。导入时切勿改动缩放，按常规操作即可。
- **动画名称**：不可删除或更改原版中已有的动画名（`in_nor_44`、`out_p`、`out_g` 等）。只要缺少该音符调用的任意一个名称，Mod 就**不会为该音符套用皮肤**，并在日志输出缺失名称（`[NoteSkin] ... 애니메이션이 없어 원본 노트를 씁니다`）。详见 [NOTE_SKIN_INJECTION.zh-CN.md](../experiments/NOTE_SKIN_INJECTION.zh-CN.md) 第 2 节。
- **开关**：与角色皮肤共用 `EnableSpineSkin`（MelonPreferences）。
- **长按条身**属于普通纹理而非 Spine，无法通过本方式替换。
- 游戏运行中修改文件后，将在加载下一首曲目时重新读取。

---

## 🎮 5. 局内游玩步骤（速查）

全部资源配置妥当后按以下步骤游玩：

1. **构建**：运行 `build.bat` 编译 Mod 并复制到 Muse Dash 的 `Mods/` 目录。（若游戏不在默认路径 `H:\muse dash hwa`，需通过 `GAME_PATH` 环境变量或 `-p:GamePath=` 指定，见 [README.zh-CN.md](../../README.zh-CN.md#-quick-start构建与应用)。）
2. **启动游戏**：运行游戏并进入选曲标签页。
3. **选择标签**：在左侧分类标签中，选择由 Mod 拦截资源并用内嵌图标替换的 **“실험 모드 (Experiment Mod)”** 标签。
4. **选择专辑**：点击实验模式内部的虚拟专辑 **“실험 앨범 (UID: 1999-0)”**。
5. **选曲游玩**：
   - `hwa/` 文件夹中配置的曲目已按数量以 `1999-1`、`1999-2` 的形式注入。
   - 点击想玩的曲目并按下播放按钮。
   - 开始游玩后即会加载 BGM、在背景播放视频 BGA，并出现从 BMS 文件解析出的自定义谱面音符。

---

## 🔍 6. 机制音符（画面演出 · 隐藏 · 停滞 · 自动打击 · 问答）

官方游戏的 45 种机制与问答音符（`000501`~`001102`）只需在 `#WAV` 文件名开头写上 6 位 UID 即可直接使用。编号对应的演出及编写规则见 [GIMMICK_NOTES.zh-CN.md](GIMMICK_NOTES.zh-CN.md)，背景切换（`0004yy`）见 [SCENE_CHANGE_NOTES.zh-CN.md](SCENE_CHANGE_NOTES.zh-CN.md)。

`84-0` 自定义问答题库（`questions.txt`/`quiz.txt`）详见 [GIMMICK_NOTES.zh-CN.md 的问答战章节](GIMMICK_NOTES.zh-CN.md#问答战-2025-愚人节)。
