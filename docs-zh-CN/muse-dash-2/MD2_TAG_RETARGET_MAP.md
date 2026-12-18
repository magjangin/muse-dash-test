[한국어](../../docs/muse-dash-2/MD2_TAG_RETARGET_MAP.md) · [English](../../docs-en/muse-dash-2/MD2_TAG_RETARGET_MAP.md) · [日本語](../../docs-ja/muse-dash-2/MD2_TAG_RETARGET_MAP.md) · [简体中文](MD2_TAG_RETARGET_MAP.md)

> 本文档为韩语原版的翻译。

# 🗺️ 标签/分类系统 — Muse Dash 2 重定向地图

> **本文档目的**：当 Muse Dash 2 发布时，为了在标签/分类部分**不用从头重写**，只需用 ILSpy 填满本表中的“MD2 名称”一栏即可使用的对照地图。
> 标签系统在模组中绑定了**最多数量的游戏类型（约 7 个）和成员（约 20 个）**，因此难度最高，特意单独制作此地图。

---

## 🧭 先看全局 — 标签系统承担的 4 项“任务”

```
 游戏启动
    │
    ▼
[任务 A] 创建并注册标签页              ← Hook MusicTagManager.InitAlbumTagInfo
    │   把“实验模式”分类插入游戏标签列表
    ▼
[任务 B] 向 DB 植入虚拟曲目/专辑       ← 浅克隆原版曲目/专辑 (MemberwiseClone)
    │   制作 1999-1… 曲目与 1999-0 专辑并注入全局 DB
    ▼
[任务 C] 查询时绕过以防崩溃            ← Prefix Hook DBConfigAlbums 查询方法
    │   游戏查找 1999- UID 时返回我方数据，避免 NullReference 崩溃
    ▼
[任务 D] 覆写标签图标图像              ← Hook AlbumTagToggle
        在标签页上强制显示我方的 tag_icon.png
```

> **核心直觉**：A 是“注册”，B 是“造数据”，C 是“托住游戏让它不崩溃”，D 是“套上外观”。
> 在 MD2 中，**A、C、D 会因为 Hook（方法名）改变而需要重新查找**，而 **B 会因为数据类型（字段名）改变而需要替换对应格子**。

---

## ⚠️ 损坏风险红绿灯（先怀疑哪里）

| 信号 | 含义 | 本地图中对应部分 |
|------|------|------------------------|
| 🔴 | **变化最大。** UI 层 + MD2 动态封面（Spine 与 3D 混用）重设计的正面冲击 | `AlbumTagToggle`、`PnlMusicTag`（任务 D） |
| 🟡 | **名字会变但结构相似。** 数据 DB 层 | `GlobalDataBase.dbMusicTag`、`DBConfigAlbums`、`MusicInfo`（任务 B、C） |
| 🟢 | **大概率几乎原样沿用。** 模式/工具类 | `Singleton<ConfigManager>`、`MemberwiseClone` 方式 |

---

## 📋 任务 A — 创建并注册标签页

**文件**：[CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs), [CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs)

| # | MD1 游戏类型 | MD1 成员 (方法/字段) | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---------------|------------------------|------|----------------|------|--------------------------|
| A1 | `MusicTagManager` | `InitAlbumTagInfo()` | Hook(Postfix) | 标签注册入口 | 🟡 | |
| A2 | `MusicTagManager` | `InitDatas()` | Hook(Postfix) | `m_MaxAlbumUid` 修正（防止 1000 专辑卡顿） | 🟡 | |
| A3 | `GlobalDataBase` | `.dbMusicTag` | 字段 | 标签 DB 句柄 | 🟡 | |
| A4 | `dbMusicTag` | `AddAlbumTagData(int, AlbumTagInfo)` | 调用 | 标签数据最终注册 | 🟡 | |
| A5 | `dbMusicTag` | `AddCustomAlbumTagsSort(int)` | 调用 | 向排序列表添加标签 | 🟡 | |
| A6 | `dbMusicTag` | `AllAlbumTagsSortContains(int)` | 调用 | 防重复注册检查 | 🟡 | |
| A7 | `AlbumTagInfo` | `name`, `tagUid`, `iconName` | 字段 | 设置标签基础信息 | 🟡 | |
| A8 | `AlbumTagInfo` | `InitCustomTagInfo(CustomTagInfo)` | 调用 | 注入多语言/图标/曲目列表 | 🟡 | |
| A9 | `AlbumTagInfo` | `SetTagUids(List<string>)`, `m_MusicUids`, `m_DisplayMusicUids`, `m_AlbumsInfos` | 方法/字段 | 标签-曲目绑定 | 🟡 | |
| A10 | `DBConfigCustomTags.CustomTagInfo` | `tag_name`(Dict), `tag_picture`, `music_list` | 字段 | 多语言名称 + 图标路径 + 曲目列表 | 🟡 | |
| A11 | `AlbumDisplayMusic` | 构造函数(`AlbumsInfo`), `AddRangeMusicUid(List<string>)` | 类型 | 标签界面曲目滚动数据 | 🟡 | |

> **多语言注意**（[指南 Phase 2 警告](MUSE_DASH_2_SPECULATIVE_GUIDE.md)）：A10 的 `tag_name` 字典键（`Korean`、`English`、`Japanese`、`ChineseSimplified`、`ChineseTraditional`）必须与 MD2 的语言代码完全一致，否则标签页文字会显示为空字符串。

---

## 🔑 核心推断 — “标签标题”是如何显示到屏幕上的

> 任务 A 中最难理解的部分。看代码会发现标题写在了**两个地方**（`AlbumTagInfo.name` 和 `CustomTagInfo.tag_name`），关键在于**为什么两个都需要**。这并不是死记硬背的，而是通过下方推论得出的结果。

### 第 1 步 — 最初的错误假设与症状

一开始很自然会这么想：
```csharp
var info = new AlbumTagInfo { name = "실험 모드" };   // ← 直接把标题写死不就行了？
```
**结果：标签页确实出现了，但标签文字显示为空白（`""`）。**
→ 由此意识到的事实：**`name` 字符串并不是界面直接绘制的值。** 游戏 UI 是从别的地方取标题的。

### 第 2 步 — “那真正的标题从哪儿来？”（ILSpy 追踪）

用 ILSpy 打开游戏**原版标签**定义之处（`DBConfigCustomTags`）会发现，原版标签标题不是单一字符串，而是：
```
CustomTagInfo.tag_name = Dictionary<语言代码, 翻译后的名称>
   { "Korean":"기본 곡", "English":"Default", "Japanese":"...", ... }
```
存放在**按语言划分的字典**里。而绘制标签文字的 UI 代码会查询 `tag_name[当前系统语言]` 并绘制到屏幕上。

➡️ **推论终点**：标签标题不是在*保存时*决定，而是在**\*显示时按当前语言翻译并决定\***。硬塞一个单一字符串时，游戏会判定“这个标签没有语言字典 → 留空”。

### 第 3 步 — 据此做出的解法（代码实际流程）

按此推论，要让标题显示出来，就必须**构造语言字典并插到游戏会去查找的位置**：

```
① CreateTagLanguages()  →  { Korean:"실험 모드", English:"Experiment Mod", Japanese:"実験モード", ChineseSimplified:"实验模式", ChineseTraditional:"實驗模式" }
                            (与游戏使用的语言代码键完全对齐 ★)
                            out defaultName = "Experiment Mod" (English 值)
        │
        ▼
② new AlbumTagInfo { name = defaultName }   ←  ⚠️ 回退用。字典查询失败时备用的应急字符串
        │
        ▼
③ new CustomTagInfo { tag_name = ①的字典 }   ←  ★真正标题的来源。各语言翻译集合
        │
        ▼
④ info.InitCustomTagInfo(customInfo)         ←  ★决定性的一行。
                                                 内部将标签接线为“我的标题从这个语言字典里取”
        │
        ▼
⑤ AddAlbumTagData(TagUid, info)              ←  将接线完成的标签注册进全局 DB → UI 绘制时查询 ④ 的字典
```

### 第 4 步 — “为什么同时存在 `name` 和 `tag_name`”的最终答案

| 字段 | 作用 | 谁来读取 |
|------|------|-----------|
| `CustomTagInfo.tag_name`（字典） | **实际显示在屏幕上的标题。** 按当前语言翻译 | UI 标签绘制代码（正常路径） |
| `AlbumTagInfo.name`（单一字符串） | **回退。** 仅当字典中缺少当前语言键时使用 | 查询失败时的应急路径 |

➡️ 也就是说，**`tag_name` 是主力，`name` 是安全网。** 用韩语启动游戏时显示 `tag_name["Korean"]="실험 모드"`，如果用我们没填入的语言（如法语）启动，就会回退到 `name="Experiment Mod"`。

### 第 5 步 — 从症状反向排查的方法（MD2 中可直接沿用的诊断）

- **标签页出来了但文字空白（`""`）** → `tag_name` 字典中**缺少当前游戏语言键**。（MD2 可能把语言代码从 `Korean` 改成了 `ko` 之类 → 先用 ILSpy 确认语言管理器的键格式）
- **标签页本身不出现** → 不是标题问题，而是 ④ `InitCustomTagInfo` 或 ⑤ `AddAlbumTagData` 失败（任务 A 的 Hook 没挂上）

> **移植到 MD2 时该推论的意义**：标题逻辑本身的“语言字典 + InitCustomTagInfo”**模式极有可能原样沿用（🟡）**。在 MD2 中需要重新确认的只有两点——**(a) 语言代码键格式**（`Korean` vs `ko` vs 整数 enum）和 **(b) 对应 `InitCustomTagInfo` 的方法名**。也就是说“标题为什么会显示”的原理可以复用，只需填两个空即可。

---

## 📋 任务 B — 向 DB 植入虚拟曲目/专辑

**文件**：[CustomTagRegistrySupport.cs](../../muse%20dash%20test/Patches/Menu/Tags/Support/CustomTagRegistrySupport.cs)

| # | MD1 游戏类型 | MD1 成员 | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| B1 | `Singleton<ConfigManager>` | `.instance.GetConfigObject<DBConfigAlbums>()` | 模式 | 获取专辑配置对象 | 🟢 | |
| B2 | `DBConfigAlbums` | `.m_Items` (`List<AlbumsInfo>`) | 字段 | 用于追加虚拟专辑的列表 | 🟡 | |
| B3 | `DBConfigAlbums.AlbumsInfo` | `MemberwiseClone()` → `TryCast` | 方式 | **防止封面（Spine·3D）引用纠缠的浅克隆** | 🟢 | |
| B4 | `AlbumsInfo` | `uid`, `title`, `tag`, `jsonName`, `prefabsName`, `m_AlbumExInfo` | 字段(包装器) | 替换克隆体元数据 | 🟡 | |
| B5 | `MusicInfo` | `MemberwiseClone()` → `TryCast` | 方式 | 原版曲目浅克隆 | 🟢 | |
| B6 | `MusicInfo` | `uid`, `name`, `author`, `levelDesigner`, `difficulty1~5` | 字段(包装器) | 虚拟曲目元数据 | 🟡 | |
| B7 | `MusicInfo` | `callBackDifficulty1~5` | 反射 | 难度回调值 | 🟡 | |
| B8 | `MusicInfo` | `m_MaskValue` (`Dictionary<string, Object>`), `m_MusicExInfo` (→ `m_AlbumUidName`, `m_AlbumIndex`, `m_AlbumJsonName`) | 字段/反射 | 曲目↔专辑关联。⚠️ `MusicInfo.albumUidName`、`albumIndex`、`albumJsonIndex`、`albumJsonName` 在 6.7.0 中是**只读计算属性**，代码中的 `SetValue` 会静默失败。真正产生数值的是 `MemberwiseClone()` 后立即分配新字典（切断与原版共享 `m_MaskValue` 的污染）+ `MusicExInfo` 的 `m_` 字段 + 下方 C6·C7 getter Hook | 🟡 | |
| B9 | `dbMusicTag` | `.m_AllMusicInfo` (`Dictionary<string,MusicInfo>`) | 字段 | **实际植入虚拟曲目的位置** | 🟡 | |
| B10 | `dbMusicTag` | `GetMusicInfoFromAll(string)` | 调用 | 注入后校验 + 搜索原曲 | 🟡 | |
| B11 | (商品元数据) | `needPurchase`, `free`, `pay_ids`, `dlc` | 反射 | **仅在克隆体上**移除 DLC 标识。6.7.0 中实际存在的只有 `AlbumsInfo` 的 `needPurchase`、`free`、`pay_ids`（曲目侧没有，`dlc` 在任何地方都不存在） | 🟡 | |

> **必须校验 B11 边界**（[指南 Phase 2.1](MUSE_DASH_2_SPECULATIVE_GUIDE.md)）：该清理函数必须**仅对新创建的自定义对象**调用。绝非用于触碰原版/购买状态/DLC 所有权。移植到 MD2 时务必再次确认调用边界。

---

## 📋 任务 C — 查询时绕过以防崩溃（★保证游戏不崩的安全网）

**文件**：[CustomTagPatches.Album.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.Album.cs), [CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs)

| # | MD1 游戏类型 | MD1 成员 | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| C1 | `DBConfigAlbums` | `GetAlbumInfoByMusicInfo(MusicInfo)` | Hook(Prefix) | `1999-` 曲目 → 返回自定义专辑 | 🟡 | |
| C2 | `DBConfigAlbums` | `GetAlbumsInfoByUid(string)` | Hook(Prefix) | `1999-0` → 返回自定义专辑 | 🟡 | |
| C3 | `DBConfigAlbums` | `GetAlbumIndexByUid(string)` | Hook(Prefix) | `1999-0` → 返回 TagUid 索引 | 🟡 | |
| C4 | `MusicTagManager` | `RefreshStageDisplayMusics(int)` | Hook(Prefix) | 自定义 `tagIndex` 时拦截原版执行（防 NRE） | 🟡 | |
| C5 | `MusicInfo` | `GetLocal(int language)` | Hook(Prefix) | 返回虚拟曲目的本地化曲名与艺术家（`LocalALBUMInfo`） | 🟡 | |
| C6 | `MusicInfo` | `albumUidName` getter | Hook(Prefix) | 将虚拟曲目的专辑 UID 答复为 `1999-0`（拦截宿主值 `music_package_0`） | 🟡 | |
| C7 | `MusicInfo` | `albumIndex` getter | Hook(Prefix) | 将虚拟曲目的专辑索引答复为标签索引 | 🟡 | |
| C8 | `DBConfigLocalALBUM` | `GetLocalAlbumInfoByIndex(int index)` | Hook(Prefix) | 按**行号**进来的曲名查询中，仅拦截“正在绘制当前选中曲目自身”的区间 | 🔴 | |
| C9 | `DBConfigLocalAlbums` | `GetLocalTitleByIndex(int index)` | Hook(Prefix) | 拦截按行号进来的专辑（曲包）名称查询 | 🟡 | |

> **任务 C 的模式原样对应指南中的“② 查询/返回 (Getter) 系列”**。在 MD2 中同样用 `Get...By...`、`Find...` 关键字在 ILSpy 搜索就能找到对应项。
>
> **C8 为 🔴 的原因**：本地化 DB 不是按 UID，而是通过双层查询（用 `m_MusicExInfo.m_AlbumIndex` 选定专辑表 → 用 `BaseDataObject.listIndex` 查询行号）来查找曲目。由于虚拟曲目会继承宿主的行号或与其他专辑曲目拥有相同的 `listIndex`，如果把用同一行号查询**其他曲目**（曲目列表渲染）的请求也一并拦截，就会导致列表中毫不相干的曲目显示成自定义曲名（1 代实测）。此外，`PnlStage.ChangeMusic` 会先查询新曲目标题，之后才在 `RefreshDiffUI` 中更新会话选中曲目（`SelectedMusicUid`），因此我们在先于查询被调用的 `PnlStage.SetAchievementPercent(MusicInfo)` 中将新曲 UID 存入 `SelectedSongLocalizationScope.DrawingUid`，再结合 `MusicInfoWrapper.listIndex` 比对 + “正在绘制当前选中单曲”区间标记（[SelectedSongLocalizationScope.cs](../../muse%20dash%20test/Patches/Menu/Tags/SelectedSongLocalizationScope.cs)）来解决。（最初曾把 `musicIndex` 当作行号，但虚拟曲目增至 7 首后分化为 `listIndex=23` vs `musicIndex=10`，经 ISIL 分析予以纠正。）在 2 代中只要看到 `...ByIndex` 系列也请先怀疑这个问题。

---

## 📋 任务 D — 覆写标签图标图像（🔴 MD2 中最容易坏掉的地方）

**文件**：[AlbumTagTogglePatch.cs](../../muse%20dash%20test/Patches/Menu/Tags/AlbumTagTogglePatch.cs), [PnlMusicTagPatch.cs](../../muse%20dash%20test/Patches/Menu/Music/PnlMusicTagPatch.cs)

| # | MD1 游戏类型 | MD1 成员 | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| D1 | `Il2Cpp.AlbumTagToggle` | `Init()` | Hook(Postfix) | 检测虚拟标签 + 开始替换图标 | 🔴 | |
| D2 | `AlbumTagToggle` | `SetIconAsync(ref Texture2D)` | Hook(Prefix) | 将纹理替换为自定义纹理 | 🔴 | |
| D3 | `AlbumTagToggle` | `SetStateIcon(bool, bool)` | Hook(Postfix) | 状态刷新时重新替换纹理 | 🔴 | |
| D4 | `AlbumTagToggle` | `m_IconImg` (`RawImage`) | 字段 | 实际写入纹理的目标 | 🔴 | |
| D5 | `PnlMusicTag` | `RefreshScrollViewItem()` | Hook(Postfix) | 显示标签滚动条目 | 🔴 | |

> 🔴 原因：D 全部都是**大厅 UI 组件**。MD2 的**动态专辑封面**（2026-12-05 AGF 现场：非 Live2D，而是 Spine + 3D 混用）＝ 专辑/标签 UI 几乎必然会重设计。`AlbumTagToggle` 这个类型本身就可能消失或变成全新结构，因此**这里很可能不是“改个名字”，而是需要“重新分析机制”**。→ 在 MD2 工作中**最先着手、分配最多时间的地方**。

---

## ✅ 拿到 MD2 转储后要做的事（按顺序）

1. **[先做任务 B、C]** 数据层（🟡）结构相似，用 ILSpy 找到 `dbMusicTag` / `DBConfigAlbums` / `MusicInfo` 对应类型并填满上表空栏。→ 恢复模组到**可编译状态**。
2. **[任务 A]** 找到 `InitAlbumTagInfo` 对应的入口（`Init...`、`AddAlbumTag...` 关键字），恢复标签注册 Hook。
3. **[最后做任务 D]** 🔴 UI 部分考虑到动态封面（Spine·3D）重设计，**从结构开始重新分析**。即使图标不显示曲目也能跑，因此优先级最低。
4. 每填完一栏，就用 [CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs) 的调试日志（`[성공] m_AllMusicInfo 맵에...`、`[대성공] GetMusicInfoFromAll...`）逐步验证。

> **总结**：在这张地图里，🟡（数据）只需“填空”即可完成，只有 🔴（UI 图标）真正需要重新分析。也就是说现实工作量是**“只重分析图标部分 + 其余改名替换”**，而非“重写整个标签系统”。

---

## 📋 准确率修正与结算界面 (AP) 演出重定向地图

**文件**：[AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs), [AccuracyCalculator.cs](../../muse%20dash%20test/Patches/Battle/Judge/AccuracyCalculator.cs), [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs)

| # | MD1 游戏类型 | MD1 成员 (方法/字段) | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---|---|---|---|---|---|
| C1.1 | `TaskStageTarget` | `GetAccuracy()` | Hook(Postfix) | 返回保留 3 位小数的总准确率 | 🟡 | |
| C1.2 | `TaskStageTarget` | `GetTrueAccuracy()` | Hook(Postfix) | 返回普通音符精确准确率 | 🟡 | |
| C1.3 | `TaskStageTarget` | `GetTrueAccuracyNew()` | Hook(Postfix) | 返回全对象精确准确率 | 🟡 | |
| C1.4 | `TaskStageTarget` | `AddScore(int, int, string, ...)` | Hook(Prefix) | 缓存 `TaskStageTarget` 及拦截 HUD 字体 | 🟡 | |
| C1.5 | `TaskStageTarget` | `IsFullCombo()` | Hook(Postfix) | 结算界面展示前备份 `TaskStageTarget` 实例 | 🟡 | |
| C1.6 | `TaskStageTarget` | `m_PerfectResult`, `m_GreatResult`, `m_MissResult`, `m_JumpOverResult`, `m_EnergyCount`, `m_MusicCount` | 字段 | 读取判定变量值（计算分子/分母；乐符数为 `m_MusicCount`，非 `m_BluePoint`） | 🟡 | |
| C1.7 | `PnlVictory2dManager` | `OnShowVictory()` | Hook(Postfix) | 校验 AP 判定并动态注入 Custom AP 金色横幅 | 🔴 | |
| C1.8 | `PnlBattle` | `instance.currentComps.scoreValue` | UI 路径 | 提取波普艺术风字体（`LuckiestGuy-Regular`）资源 | 🔴 | |

---

## 📋 体力条自定义与数值变更监听重定向地图

**文件**：[ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs), [HywStageManager.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywStageManager.cs)

| # | MD1 游戏类型 | MD1 成员 (方法/字段) | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---|---|---|---|---|---|
| H1.1 | `ChangeHealthValue` | `OnGameStart(Object, Object, Object[])` | Hook(Postfix) | 战斗开始时强制启动体力文本样式器 | 🟡 | |
| H1.2 | `ChangeHealthValue` | `OnHpRateChange(Object, Object, Object[])` | Hook(Postfix) | 体力比例变化时更新体力条文本及格式 | 🟡 | |
| H1.3 | `ChangeHealthValue` | `OnHpDeduct(Object, Object, Object[])` | Hook(Postfix) | 受伤时刷新并保持样式 | 🟡 | |
| H1.4 | `ChangeHealthValue` | `OnHpAdd(Object, Object, Object[])` | Hook(Postfix) | 回复时刷新并保持样式 | 🟡 | |
| H1.5 | `SldHp` / `TxtHp` | (Unity 层级结构) | UI 路径 | 强制设置体力条预制体内文本组件样式 | 🔴 | |

---

## 📋 存档数据净化（防污染）重定向地图

**文件**：[DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs)

| # | MD1 游戏类型 | MD1 成员 (方法/字段) | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---|---|---|---|---|---|
| S1.1 | `DataManager`（MD1 6.7.0 实际 Hook 目标） | `Save()` | Hook(Prefix) | 保存前夕净化虚拟键（`1999-` 前缀）集合 + 将用于界面显示的强制 `IsUnlockAllMaster` 还原为原值 | 🟡 | |
| S1.2 | `DataManager` | `Save()` | Hook(Postfix) | 保存结束后重新挂上 `IsUnlockAllMaster` 强制值（[UnlockAllMasterGuard.cs](../../muse%20dash%20test/Core/UnlockAllMasterGuard.cs)） | 🟡 | |

---

## 🎨 Spine 自定义皮肤与幽灵音符透明度演出重定向地图

**文件**：[CustomSkinInjector.cs](../../muse%20dash%20test/Patches/Skin/CustomSkinInjector.cs), [GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)

| # | MD1 游戏类型 | MD1 成员 (方法/字段) | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---|---|---|---|---|---|
| SK1 | `SpineActionController` | `Init(int idx, int curScene)`, `OnControllerStart()` | Hook(Postfix) | 按 GameObject 名称选定目标，将 `skeletonAnimation.skeletonDataAsset` 替换为运行时资源（`SpineAtlasAsset`/`SkeletonDataAsset.CreateRuntimeInstance`）并调用 `Initialize(true)` | 🟡 | |
| SK1b | `SpineActionController` | `Awake()` | Hook(Postfix) | 记录名称中包含 `battle` 的对象名的探针（用于查找目标名称） | 🟢 | |
| SK2 | `SpineActionController` | `PlayByKey(string actionKey, bool isOverride)` | Hook(Postfix) | 将幽灵音符 `in` 动画（`in_nor_44`）颜色时间轴 Alpha 键覆写为 1（记录原值以便恢复） | 🟡 | |
| SK3 | `SpineActionController` | `PlayByKey` Postfix + `currentAnimationTime`, `ForceUpdateSkAnim(bool)`, `m_MusicData` | Hook(Postfix)/字段 | 将延迟生成音符的 `in` 播放时刻提前至 `timeFromMusicStart - showTick`（引擎 `FixSpineAnim` 漏掉了 Spine 分支，[NoteAnimationSyncPatch.cs](../../muse%20dash%20test/Patches/Battle/Notes/NoteAnimationSyncPatch.cs)） | 🟡 | |

---

## 🔄 实时角色/皮肤切换 (FavGirl) — 🗑️ 已移除，无需重定向

分别选择技能角色和外观角色的功能**已于 2026 年 9 月 25 日更新中正式加入原版，因此从模组中移除。**
`RealTimeSwapper.cs`、`FavManager.cs`、`FavSave.cs` 已全部删除，没有需要迁移到 MD2 的对象。
（1 代曾挂载的 Hook 为 `AbstractGirlManager.InstanceGirl` / `AwakeInit`、`MuseShow.OnEnable`、`CharCreate.OnEnable`、`PnlVictory.OnVictory`、`RoleBattleSubControl.Init`。如需参考代码，可在提交 `42440fb` 中查看。）

---

## 🎯 判定操纵、自动演奏与按键输入叠加层重定向地图

**文件**：[ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs), [AutoPlayPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AutoPlayPatch.cs), [InputOverlay.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.cs)

| # | MD1 游戏类型 | MD1 成员 (方法/字段) | 类型 | 我方所做操作 | 风险 | **MD2 名称 (← 待填栏位)** |
|---|---|---|---|---|---|---|
| M1.0 | `StageBattleComponent` | `InitTimeNodeOrder()` Postfix + `m_TimeNodeOrders` (`List<TimeNodeOrder>`) | Hook(Postfix)/字段 | 操纵预先烘焙的判定表（仅将 `Great`/`Cool` 升格为 `Prefect`；`isPerfectNode` 是长条完成信号，不可触碰） | 🟡 | |
| M1.1 | `GameTouchPlay` | `TouchResult(int idx, byte resultCode, uint actionType, TimeNodeOrder tno, bool isSkill, bool isElfinSkill)` — 模组仅接收 `ref byte resultCode` | Hook(Prefix) | 运行时判定代码强制 Perfect 的安全网（仅将 `Cool(2)`/`Great(3)` 升格为 `Prefect(4)`；`Miss(1)` 保持原版）。判定条（`JudgmentBar`）也单独 Hook 同一方法 | 🟡 | |
| M1.2 | `DBSkill` | `SetAutoPlay(ref bool)` | Hook(Prefix) | 强制覆写自动演奏设置参数 | 🟡 | |
| M1.3 | `InputOverlay` / `JudgmentBar` | `OnGUI()` | 渲染 | 使用 Unity 标准 GUI 在屏幕下方绘制键盘叠加层与判定条 | 🟢 | |

---

## 🗂️ 1 代 Hook 完整列表（游戏 6.7.0 实测，2026-09-28）

上表均为按功能挑选收录，遗漏了许多 Hook。下方是**当前模组 DLL 实际挂载的全部目标**。这是将模组 DLL 接入 6.7.0 `Il2CppAssemblies` 后，按与 Harmony 相同的规则（仅在该类自身直接声明的成员中查找）解析的结果，119 个补丁类、161 个目标（同一目标同时存在 Prefix/Postfix 时计为 2 个）全部解析成功且参数绑定吻合。开发 MD2 时，这份列表就是“要迁移的全部对象”。

> **2026-09-28 统计之后新增的目标**（未计入上方数字，已反映在下表中，2026-12-01 代码核对）：`StageBattleComponent.GetMusicDataFromStageInfo(MusicInfo)`（宿主缺失难度的替代）、`PnlReadyToggle.PlayReadyGo`·`OnStageStart`（战斗媒体注入起点）、`StageBattleComponent.IsIgnoreCurrentNoteChecking(string)`·`GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)`（场景切换音符保护）、`GameMusicScene.SceneFestival(string)`·`Boss.BossFestival(string)`·`BattleHelper.isChristmas` getter（圣诞演出）、`PnlBattle._MusicProgressInit_b__48_1(float)`·`StageBattleComponent.GetTimeProgress()`（进度条）、`SpineActionController.PlayByKey` 第二个 Postfix（生成延迟补偿）、`AudioManager.PlayBGM`（菜单 BGM 防护）、`MusicTagManager.RefreshStageDisplayMusics(int)`（自定义标签保护）、`DataManager.Save()` Postfix（`SaveSelectionGuard`/`UnlockAllMasterGuard`）、`SteamApps.GetEarliestPurchaseUnixTime`·`StandardNetworkRequest.Private_SendRequest`（离线沙盒）、`KeysoundProbe` 观测 Hook 群。如需重新对齐总数，需按上述相同方式重新统计。

风险信号同上：🔴 UI 层·仅能通过日志确认，🟡 数据·逻辑层，🟢 Unity 标准 API 几乎原样沿用。

| 领域 | MD1 目标 (类型.方法) | 模组文件 | 风险 | **MD2 名称** |
|---|---|---|---|---|
| 谱面注入 | `DBStageInfo.SetRuntimeMusicData(List)` Postfix + `NoteDataMananger.instance.GetNoteByUid(string)` 调用（克隆道具音符官方行） | `Patches/Chart/DBStageInfo*.cs` | 🟡 | |
| 偏移/延迟 | `StageBattleComponent.FixedOffset()`, `FixedMusicOffset(AudioSource)`, `DBStageInfo.delay` getter（均为 Postfix） | `Patches/Diagnostics/OffsetHookPatches.cs` | 🟡 | |
| 战斗生命周期 | `StageBattleComponent.Load/LoadMusicData/GetMusicDataFromStageInfo/InitData/Pause/Resume/End/Exit/Release/GameRestart`, `StageBattleComponent.InitTimeNodeOrder()`（强制 Perfect 预判定表操纵） | `Patches/Battle/StageBattleComponentPatch.cs`, `ForcePerfectPatch.cs` | 🟡 | |
| 战斗媒体启动 | `PnlReadyToggle.PlayReadyGo()`, `PnlReadyToggle.OnStageStart()` | `Patches/Media/BattleStartSyncPatch.cs` | 🔴 | |
| 战斗生命周期 | `GameMusicScene.LoadScene/InitSceneEvents/InitTimer/PreLoadEnemy/Run` | `Patches/Battle/Scene/GameMusicScene*.cs` | 🟡 | |
| 场景切换音符保护 | `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)`, `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` — 在自制曲目中返回 `true`，阻止 `LoadMusicData`/`PreLoad` 用场景编号覆写音符的 `noteData`·`configData.note_uid` | `Patches/Battle/Scene/GameMusicSceneInitPatch.cs` | 🟡 | |
| 圣诞演出 | `GameMusicScene.SceneFestival(string)`, `Boss.BossFestival(string)`, `BattleHelper.isChristmas` getter | `Patches/Battle/Scene/ChristmasFestivalPatch.cs` | 🟡 | |
| 战斗 UI | `PnlBattle.GameStart()`（重置幽灵透明度缓存）、`PnlBattle.MusicProgressInit()`（仅观测）、`PnlBattle._MusicProgressInit_b__48_1(float)`（进度条补间 setter，**编译器生成方法名**）、`StageBattleComponent.GetTimeProgress()` — 使进度条以自制曲目长度为准 | `PnlBattleGameStartPatch.cs`, `ProgressBarPatch.cs` | 🔴 | |
| 场景切换音符 | `SceneChangeController.ChangeScene/ChangeNote/SceneAnimationReset(int)` — 在自制曲目中拦截 `ChangeNote` 原版逻辑 | `Patches/Battle/Scene/SceneFlowPatch.cs` | 🟡 | |
| Boss | `Boss.Play(string, bool)`（`swap:` 键处理，拦截原版）、`Boss.InitBossObject(string, int, bool)`, `Boss.SceneBossChange(int)`（阻止自制谱面期间因背景场景切换导致 Boss 消失） | `Patches/Battle/Scene/BossPatch.cs`, `BossPatch.DynamicSwap.cs` | 🟡 | |
| 判定 | `GameTouchPlay.TouchResult(...)` ×2（强制 Perfect、判定条） | `ForcePerfectPatch.cs`, `JudgmentBar.cs` | 🟡 | |
| 分数·准确率 | `TaskStageTarget.AddScore/GetAccuracy/GetTrueAccuracy/GetTrueAccuracyNew/IsFullCombo` | `Patches/Battle/Judge/AllPerfectJudgePatch.cs` | 🟡 | |
| 结算界面 | `PnlVictory2dManager.OnShowVictory(Object, Object, Object[])`, `PnlVictory.OnVictory`（运行时目标，诊断用） | `VictoryBannerPatch.cs`, `PnlVictory_OnVictory_Logging_Patch.cs` | 🔴 | |
| Fever·自动 | `AbstractFeverManager.AddFever(int)`, `DBSkill.SetAutoPlay(bool)` | `ChangeFeverValuePatch.cs`, `AutoPlayPatch.cs` | 🟡 | |
| 体力条 | `ChangeHealthValue.OnGameStart/OnHpRateChange/OnHpDeduct/OnHpAdd` | `Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs` | 🔴 | |
| 音频 | `AudioSource.PlayOneShot(AudioClip)`, `PlayOneShot(AudioClip, float)`（AP 时静音 FC 音效）、`AudioSource.clip` setter（保护菜单试听）、`AudioManager.PlayBGM(string, int, bool)` + 引用 `AudioManager.bgm` | `AllPerfectSound.cs`, `AudioManager_PlayBgm_Patch.cs`, `AudioSource_SetClip_Patch.cs`, `HwaMenuBgmController.cs`, `Core/GameBgmSource.cs` | 🟢/🟡 | |
| 按键音测量（观测） | `GirlActionController.ShowAttackEffect`, `AttacksController.PlayOneShot`, `AudioManager.PlayOneShot`, `AudioSource.PlayOneShot` | `Patches/Diagnostics/KeysoundProbe.cs` | 🟢/🟡 | |
| 输入 | `StandloneController.GetButton/GetButtonDown/GetButtonUp(MDButtonType)`, `InputManager.GetButton*`, `InputManager.controllerType` getter, `HideCursor.Update` | `Patches/Battle/Input/MouseTouchBridgePatches.cs` | 🟡 | |
| 移动端设置 | `PnlInputMobile.Awake/SetAutoFever/SetTouchReverse/SetLeftRight`, `PnlPlaySetting.OnAwake` | `Patches/Menu/Setting/PnlInputMobilePatch.cs` | 🔴 | |
| 按键设置 | `PnlInputKeyboard.OnClickBtnCustomComplete(string)`, `OnCancelCustomize()` | `Patches/Battle/Hud/InputOverlay.Patches.cs` | 🔴 | |
| 选曲界面 | `PnlStage.OnEnable/ChangeMusic/ChangeFinalMusic/RefreshBg/RefreshDiffUI/RefreshTagTitle/SetAchievementPercent/SetLikeAndHideTglState/IsContainOffPlan/OnAddCollection/OnRemoveCollection/OnHideMusic/OnRemoveHideMusic` | `Patches/Menu/Stage/PnlStagePatch.cs`, `HiddenUnlockGuide.cs` | 🔴 | |
| 曲目列表单元 | `MusicButtonCell.UiRefresh/OnButtonClicked`, `MusicStageCell.SetCoverLogic`, `MusicButtonAreaTitle.RefreshTxt(string, bool)`（实验模式判定）、`SetSelectedMusicNameTxt.Awake/OnEnable` | `Patches/Menu/Music/*.cs`, `Patches/Menu/Stage/SetSelectedMusicNameTxtPatch.cs` | 🔴 | |
| 准备·记录界面 | `PnlPreparation.OnEnable/RefreshUi/GameStart/OnBattleStart/OnDownloadBestReport`, `PnlReportCard.RefreshBestRecord`（虚拟曲目时拦截原版）、`PnlRecord.RefreshRecord` | `Patches/Menu/Stage/*.cs` | 🔴 | |
| 排行榜 | `PnlRank.Refresh/RefreshGeneral/UIRefresh/NsRefreshFail`, `RankCell.SetValue` | `PnlRankLoggingPatch.cs`, `RankCellTop10Patch.cs`, `OfflineNetworkSandboxPatches.cs` | 🔴 | |
| 标签·专辑 | 上方任务 A~D 表 + `MusicTagManager.InitDatas()` | `Patches/Menu/Tags/*.cs` | 🟡/🔴 | |
| 存档 | `DataManager.Save()` Prefix + Postfix | `Patches/Save/DataManagerSavePatch.cs` | 🟡 | |
| 拦截更新提示 | `VersionHelper.CheckNeedUpdate/CheckVersion/CheckUpdateStateAndShowConfirm/ShowUpdateConfirmPopup/ShowUpdateTip`, `WelcomeSelect.Start/OnEnable/AdjustWelcomeUI/OnGetRecommendVersion`, `RecommendVersionController.Awake/Init/OnEnable`, `OptionSelect.OnGetRecommendVersion` | `Patches/Menu/Home/DisableUpdateNoticePatch.cs` | 🔴 | |
| 离线沙盒 | `SteamApps.BIsDlcInstalled(AppId_t)`, `SteamApps.GetEarliestPurchaseUnixTime(AppId_t)`, `SteamManager.DLCVerify()`（Prefix+Postfix）、`StandardNetworkRequest.SendRequest()`, `StandardNetworkRequest.Private_SendRequest()`, 经由 `StandardNetworkRequest.FailCallback` 拦截（`m_RetryCount`）、`PnlRank.RefreshGeneral(string)` | `Patches/Sandbox/*.cs` | 🟡 | |
| Discord | `DiscordManager.InitDiscord/SetUpdateActivity/Destroy`（诊断）+ 直接调用 `SetUpdateActivity` | `DiscordManagerDebugPatches.cs`, `Integration/DiscordPresenceManager.cs` | 🟡 | |
| Spine | `SpineActionController.Awake/Init/OnControllerStart`, `PlayByKey` ×2（幽灵透明度、生成延迟补偿） | `Spine/*.cs`, `GhostNoteAlphaHold.cs`, `NoteAnimationSyncPatch.cs` | 🟡 | |
| 菜单 | `PnlMenu.OnEnable` ×2（停止菜单 BGM、诊断） | `Patches/Menu/Home/*.cs` | 🔴 | |
| 仅诊断用 | `DBConfigDlcUIExtension.Deserialize(string)`（联动到期日转储） | `Patches/Diagnostics/CollabEndTimeDumpPatches.cs` | 🟢 | |

> **转储中看不到的依赖**（表中 🔴 较多的原因）：选曲与准备界面的文本不是通过成员名，而是通过 **GameObject 名称**（`TxtArtist`、`ImgArtistMask`、`TxtStageDesigner` 等）查找；战斗 BGM 回退与体力条探测也依赖名称（`"BGM"`、`"TxtHealthValue"`、`"SldHp"` 等）。这些名称在 MD2 中只能通过日志补齐。
