[한국어](../../docs/getting-started/ANALOGIES.md) · [English](../../docs-en/getting-started/ANALOGIES.md) · [日本語](../../docs-ja/getting-started/ANALOGIES.md) · [简体中文](ANALOGIES.md)

> 本文档为韩语原版的翻译。

# 🧩 用比喻理解模组结构 (Concepts by Analogy)

本文档用**比喻**来解释模组的核心概念。为了让第一次看代码的人也能快速理解“为什么这么写”，每个比喻后面都附带了**实际含义**和**相关文件/文档**。

> 比喻归根结底只是辅助理解的工具。这里挑选了跨文化也能通用的比喻，准确行为请始终以“实际含义”条目和代码本身为准。

相关技术文档：[代码参考](../architecture/CODE_REFERENCE.md) · [模组指南](MODDING.md) · [演出阵容/自定义标签](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)

---

## 1. 数据结构

### 1.1 谱面数据 ➡️ “一条长长的传送带” 🎢
> **比喻**：Muse Dash 的谱面并不是把地面音符、空中音符、障碍物、Boss 信号按类型分门别类放进不同盒子。所有音符和 Boss 登场信号都按时间顺序混在一起放在**一条长长的传送带**上，音乐响起时，游戏按顺序从传送带上取出并显示到屏幕中。

**实际含义**：`MusicData` 不是按种类分开的集合，而是所有音符按 `tick` 顺序混入同一个列表的单一时间轴。因此添加或修改音符时，不是看“放进哪个篮子”，而是看“在传送带的哪个时间点（tick）”。

判断使用的主要字段：`noteData.type`、`pathway`、`uid`、`prefab_name`、`key_audio`、`configData.length`、`tick`/`dt`/`showTick`。

→ [音符实验](../experiments/NOTE_EXPERIMENTS.md)、[模组指南第 1 章](MODDING.md)

### 1.2 列表更新 ➡️ “房子不动，只换家具” 🛋️
> **比喻**：如果想更换房间（引擎持有的引用地址）里的家具，却把整栋房子拆掉搬去新房子（新的 List 对象），其他管理员就会一直盯着旧房子看而迷路。保持房间框架不变，**只清空里面的家具再重新摆进去**才更安全。

**实际含义**：不把 List 替换成新对象，而是在保留现有 List 内存地址的前提下，调用 `Clear()` 后再填入新条目，即 **In-place（原地）更新**。这样一来，所有持有该 List 引用的组件都能直接看到变更后的结果。

→ `DBStageInfoPatch.ApplyExperimentChart()` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

### 1.3 `[0]` 号槽位 ➡️ “不可触碰的基准点” 🧱
> **比喻**：就像抽掉一排多米诺骨牌最前面那张（`[0]` 号槽位）会让整排倒塌一样，破坏 0 号音符可能会导致音符完全不生成或判定卡死。

**实际含义**：`[0]` 号音符被游戏用作基准点，因此保持原样不动，实验音符从 `[1]` 号槽位开始填充，这是本模组的标准原则。

→ [音符实验](../experiments/NOTE_EXPERIMENTS.md)

---

## 2. 对象注入（包装器与克隆）

### 2.1 通用包装器 ➡️ “翻译官” 🗣️
> **比喻**：如果每次都亲自去啃陌生语言写成的说明书（IL2CPP Interop 对象），游戏一更新表述就变了，又得重新分析。于是我们在中间放了一个**翻译官（`Il2CppWrapperBase`）**。模组开发者用熟悉的语言（C# 强类型属性）提出请求，翻译官代为去取或写 Interop 对象的字段/属性值。

**实际含义**：包装层通过反射读写 Interop 对象字段。即使游戏开发商给变量名加上 `m_` 前缀，或者编译后改名成后备字段（`_k__BackingField`），`ModReflection` 也能忽略大小写找到它，避免因查找失败而报错。

→ `Il2CppWrapperBase.cs`、`ModReflection.cs`、`MusicInfoWrapper.cs`、`AlbumsInfoWrapper.cs`

### 2.2 浅克隆 ➡️ “复制能跑通的现成店，只换招牌” 🍳
> **比喻**：为了推出新菜品（自制曲目）而从零开始建厨房（`new` 一个空对象），很容易因为微小规格不符而整间塌掉（崩溃）。更稳妥的做法是把隔壁运转顺畅的厨房（原曲对象）整套复制过来（`MemberwiseClone()`），然后只改菜单牌上的字（标题、难度）。

**实际含义**：`InjectVirtualSong` 对原曲进行浅拷贝以保留内部结构，再通过包装器仅覆写曲目标识符（`1999-1`、`1999-2`、…）和标题等元数据。找不到原曲时就用默认曲（`0-0`）作为克隆源；如果虚拟专辑（`1999-0`）克隆失败，则用新建临时对象（`new AlbumsInfo()`）的回退方案防止崩溃。

→ `CustomTagRegistrySupport.InjectVirtualSong`

### 2.3 购买信息清理 ➡️ “撕掉复制过来的价格标签” 🏷️
> **比喻**：把隔壁厨房整套复制过来时，原本贴在上面的“付费（需购买 DLC）”价格标签也会一并被复制过来。不撕掉的话玩家就会看到购买弹窗，所以克隆完立刻把那张价格标签撕掉，让它可以免费使用。

**实际含义**：`CleanPurchaseProperties` 仅清空随克隆体一起带过来的 `needPurchase`、`pay_ids` 等购买相关属性（在游戏 6.7.0 中这类属性只存在于专辑上）。不会影响原版或官方商店记录。

→ `CustomTagRegistrySupport.CleanPurchaseProperties`

---

## 3. 稳定性

### 3.1 补丁健康检查 ➡️ “每次开机都巡检的传感器” 🚪
> **比喻**：游戏大更新后，原本的门把手（`InitAlbumTagInfo` 方法）可能会换个形状或挪到别的位置。如果模组贸然去开门把门把手掰断（补丁报错），整个模组都会停摆。因此在模组启动时先检查门把手是否完好，这就是**巡检传感器（`PatchHealthCheck`）**。

**实际含义**：在模组加载时自检目标 Hook 方法是否消失。如果找不到目标，就把 `MusicTagManager` 中以 `Init` 开头的方法列表输出到 `hwa/tag_manager_dump.txt`，方便模组开发者找到改名后的方法并立即修复。

→ `PatchHealthCheck.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

---

## 4. 游戏内演出

### 4.1 ALL PERFECT 横幅 ➡️ “关掉旧招牌，挂上新招牌” 💡
> **比喻**：曲目结束时，把原本会亮起的 `FULL COMBO!` 11 块单字灯牌全部关掉，在原位置换上事先做好的 `ALL PERFECT!` 招牌。

**实际含义**：游玩过程中拦截判定记录（`TaskStageTarget.AddScore`），缓存 `TaskStageTarget` 和游戏字体（`LuckiestGuy-Regular`）。结算界面弹出的瞬间（`OnShowVictory`）判断是否满足 Great 0、Miss 0、Cool 0、Full Combo 且实际准确率 100%；条件满足则停用默认的 `FULL COMBO` 图片，并显示带金色纯色、描边和阴影效果的 `ALL PERFECT !` 横幅。不满足条件则保留原版横幅。

→ `AllPerfectJudgePatch.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

### 4.2 自定义 BGA ➡️ “固定在镜头前的屏幕” 📽️
> **比喻**：就像把一块屏幕（`VideoBackgroundQuad`）贴在摄像机镜头正前方固定住。即使摄像机移动，铺满画面的视频也始终投射在屏幕上，而音符则从屏幕前方经过。

**实际含义**：把 VideoPlayer 投射的 Quad 放在摄像机前方，并将排序层级（sorting order）设得比音符更低，使其作为背景视频垫在最底层。

→ `HwaBattleMediaController.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

---

## 附录：比喻 ↔ 实际术语速查表

| 比喻 | 实际对象 |
| --- | --- |
| 长长的传送带 | `MusicData` 单一时间轴 |
| 房子不动，只换家具 | List 原地更新（`Clear` 后重新填充） |
| 不可触碰的基准点 | 保留 `[0]` 号音符槽位 |
| 翻译官 | `Il2CppWrapperBase` / `ModReflection` |
| 复制能跑通的现成店 + 换招牌 | `MemberwiseClone()` + 元数据覆写 |
| 撕掉复制过来的价格标签 | `CleanPurchaseProperties` |
| 巡检传感器 | `PatchHealthCheck` |
| 更换招牌 | `VictoryBannerPatch` ALL PERFECT 横幅 |
| 镜头前的屏幕 | `HwaBattleMediaController` 自定义 BGA |
