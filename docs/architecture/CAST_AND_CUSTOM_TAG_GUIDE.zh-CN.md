[한국어](CAST_AND_CUSTOM_TAG_GUIDE.md) · [English](CAST_AND_CUSTOM_TAG_GUIDE.en.md) · [日本語](CAST_AND_CUSTOM_TAG_GUIDE.ja.md) · [简体中文](CAST_AND_CUSTOM_TAG_GUIDE.zh-CN.md)

> 本文档为韩语原版的翻译。

# 🎵 演出阵容抽象与自定义标签动态注入指南 (Cast & Custom Tag Guide)

本文档介绍 Muse Dash 模组的**通用包装器模式（Universal Wrapper Pattern）**，以及基于该模式实现的**自定义标签（实验模式）与虚拟曲目/专辑动态注入**系统结构。

> 如果想先通过比喻把握整体画面 → [用比喻理解模组结构](../getting-started/ANALOGIES.zh-CN.md)

---

## 🏗️ 1. 一目了然的数据流 (Master Architecture)

通过分离补丁层与业务逻辑，将游戏更新时的代码修改降到最低。

```mermaid
graph TD
    A[MusicTagManager.InitAlbumTagInfo] -->|Harmony Postfix 仅 1 行代理| B(CustomTagRegistry.RegisterAll)
    B -->|1. 动态创建虚拟曲目| C[InjectVirtualSong]
    C -->|浅克隆原版并注入 MusicInfoWrapper 强类型属性| E[GlobalDataBase.dbMusicTag]
    B -->|2. 动态创建虚拟专辑| D[克隆 ConfigManager 并注入 AlbumsInfoWrapper]
    D -->|创建安全回退并绑定数据| F[GlobalDataBase.dbMusicTag]
    G[PnlMusicOverride / PnlStagePatch 等 UI 补丁] -->|3. 篡改选中曲目的 UI 文本| H[搜索目标 Transform]
    H -->|仅精准获取匹配对象| I[ModReflection 缓存绑定]
```

---

## 💎 2. 包装器与浅克隆 (Wrapper & Clone)

> 如需用比喻理解本节概念 → [翻译官](../getting-started/ANALOGIES.zh-CN.md#21-通用包装器--翻译官-) · [复制能跑通的现成店](../getting-started/ANALOGIES.zh-CN.md#22-浅克隆--复制能跑通的现成店只换招牌-) · [撕掉价格标签](../getting-started/ANALOGIES.zh-CN.md#23-购买信息清理--撕掉复制过来的价格标签-)

### 2.1 通用包装器 (Universal Wrapper)
如果直接绑定 IL2CPP Interop 对象来操作，每次游戏更新字段结构变化都要重写代码。引入包装器层（`Il2CppWrapperBase`）后，模组开发者只需通过 C# 强类型属性访问，由包装器通过反射读写 Interop 对象的字段/属性值。

* **[Il2CppWrapperBase.cs](../../muse%20dash%20test/Patches/Common/Il2CppWrapperBase.cs)**：所有包装器的基类，负责反射查询。
* **[ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)**：包装器使用的字段搜索模块。即使开发商（PeroPeroGames）在变量名前加 `m_`，或在编译过程中改名为后备字段（`_k__BackingField`），也能忽略大小写找到它，避免查询失败导致报错。
* **[MusicInfoWrapper.cs](../../muse%20dash%20test/Patches/Common/MusicInfoWrapper.cs) & [AlbumsInfoWrapper.cs](../../muse%20dash%20test/Patches/Common/AlbumsInfoWrapper.cs)**：分别是曲目信息（`MusicInfo`）与专辑信息（`AlbumsInfo`）专用包装器。支持对 `music`（资源标识键）与 `musicName`（UI 专用属性）进行动态包装。
* **[LocalALBUMInfo 本地化拦截 (v0.9.2)]**：Hook 游戏引擎的 `MusicInfo.GetLocal(int language)` 和 `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(int index)` 调用，在选中虚拟曲目时返回自定义 `LocalALBUMInfo(name, author)`。由此阻止语言包路径将曲名还原为原曲名。
  > **注意 —— 索引查询不会告诉你“问的是谁”。** `GetLocalAlbumInfoByIndex` 只接收行号（`BaseDataObject.listIndex`、`MusicInfoWrapper.listIndex`）而不接收曲目 UID，且虚拟曲目会与宿主或其他专辑曲目共用同一个行号。因此若无条件拦截，**连其他曲目的名字都会变成自定义曲名**（在曲目索引界面实测过）。目前仅在 `SelectedSongLocalizationScope` 打开期间——即绘制当前选中单曲的区间（`ChangeMusic` 期间优先使用在 `SetAchievementPercent` 中预先捕获的 `DrawingUid`）——才作答。详情参见 [CODE_REFERENCE.zh-CN.md](CODE_REFERENCE.zh-CN.md) 的 `CustomTagPatches.Album.cs` 一节。
  > **注意 —— 手动覆写尚未移除。** `PnlStage.RefreshDiffUI` Postfix 中的 `ApplyTagTitleForMusicInfo` 仍在直接写入标签文本（成功时提前返回）。也就是说，“原生 UI 自行绘制自定义曲名”**仍处于未验证状态**。在实测日志（`26-8-6_22-43-5.log`）中也能观察到：选中虚拟曲目期间标签会先显示原曲名（`单向地铁 Feat.karin`），随后被 Postfix 覆写。要移除手动路径，必须先关闭该路径并重新实测标签是否能够保持。

---

### 2.2 浅克隆 (Thin Clone)
如果从零开始用 `new` 创建自制曲目对象，微小的内部结构不一致就可能引发崩溃。更稳妥的做法是用 `MemberwiseClone()` 复制已经正常运转的原曲对象，然后只覆写标识符和标题等元数据。

* **`InjectVirtualSong`**：浅拷贝原曲保留内部结构，再用 `MusicInfoWrapper` 覆写曲目标识符（`1999-1`、`1999-2`、…）和标题。因为专辑本身的 UID 是 `1999-0`，所以曲目编号从 1 开始（`CustomContentIds.CreateVirtualSongUid`）。
* **回退守卫 (Fallback)**：曲目若找不到原曲，则以默认曲（`0-0`）作为克隆源。专辑克隆失败时，会启动回退创建一个临时对象（`new AlbumsInfo()`）以防止崩溃。

---

### 2.3 商品标识符清理 (CleanPurchase)
克隆原曲时会把原曲的 DLC 购买相关属性也一并复制过来，导致向玩家弹出购买弹窗。克隆后立即清空这些属性，即可让虚拟曲目免费使用。

* **保持独立性**：`CleanPurchaseProperties` 仅清理克隆体继承来的 `needPurchase`、`free`、`pay_ids`、`dlc` 属性，不会影响原有官方商店或正版购买记录。
* **实际命中的范围（游戏 6.7.0）**：按名称查找，找不到就静默跳过。6.7.0 中带有这些成员的只有专辑（`AlbumsInfo`），因此实际会改变的只有 `needPurchase`、`free`、`pay_ids`。曲目（`MusicInfo`/`MusicExInfo`）上没有对应成员，`dlc` 在任何地方都不存在（对照 2026-09-28 转储）。

---

## 🏷️ 3. 自定义标签与虚拟曲目/专辑动态注入 (Custom Tag & Registry)

[CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs) 类负责指挥将自定义分类（实验模式）动态移植进去的一系列流程。

1. **创建标签页**：
   在标签按钮实例化的时刻由模组介入，注册以下规格的虚拟标签：
   ```csharp
   var info = new AlbumTagInfo
   {
       name = defaultName,          // 英文名 "Experiment Mod"（多语言表在 CreateTagLanguages 中）
       tagUid = "tag-muse-dash-test",
       iconName = "IconCustomAlbums" // 自定义专辑专用默认图标
   };
   ```
   标签页名称按语言分别设定（韩语 `실험 모드`、英语 `Experiment Mod`、日语 `実験モード`、简体/繁体中文 `实验模式`/`實驗模式`）。
2. **UI 图标强制修改 (`AlbumTagToggle_Init_Patch`)**：
   在游戏内绘制标签页列表时，模组会检查标签按钮是否引用了虚拟标签 UID（`tag-muse-dash-test`）。若匹配，则在运行时将 `游戏目录/hwa tag image/tag_icon.png` 解码为纹理（`Texture2D`）并覆写标签的图标图像字段。若该文件不存在，会先将 DLL 内置图像释放到该位置（`EmbeddedResource.EnsureExtracted`）。因此将该文件换成其他图片时就会使用新图片。

---

## 🚨 4. 补丁健康检查与自动转储

> 比喻说明 → [巡检传感器](../getting-started/ANALOGIES.zh-CN.md#31-补丁健康检查--每次开机都巡检的传感器-)

游戏更新后若 Hook 目标方法（`InitAlbumTagInfo`）的签名或位置发生变化，补丁就会失败并导致模组停摆。为此在模组加载时对 Hook 目标的有效性进行自检。

* **检测与自动转储**：若找不到 `InitAlbumTagInfo` 方法，则将 `MusicTagManager` 类中所有以 `Init` 开头的方法信息输出到 `hwa/tag_manager_dump.txt` 文件（`PatchHealthCheck.DumpInitMethods`）。
* **修复提示**：模组开发者可从这份转储文件中找到改名后的方法名并立即更新代码。

---

## 🛠️ 5. 扩展与定制开发者指南 (Developer Extension)

### 5.1 想添加新的虚拟曲目时
**不需要修改代码。** 虚拟曲目是根据 `hwa` 文件夹下的曲目文件夹列表生成的。[CustomTagRegistrySupport.cs](../../muse%20dash%20test/Patches/Menu/Tags/Support/CustomTagRegistrySupport.cs) 中的 `BuildAndInjectVirtualSongs` 会为 `HwaResourceManager.GetVirtualUids()` 返回的每个 UID（`1999-1`、`1999-2`、… —— 按文件夹排序顺序）各注入一首曲目。只需添加曲目文件夹并重启游戏，就会出现在“实验模式”标签页下。文件夹结构和 `info.txt` 写法请见 [CUSTOM_CHART_GUIDE.zh-CN.md](../guides/CUSTOM_CHART_GUIDE.zh-CN.md)。

标题、艺术家、关卡设计师、难度均从曲目文件夹的 `info.txt` 读取，若缺失则填入 `화영왕 <编号>` 和默认难度。

如果想直接操作代码，创建单个虚拟曲目的函数签名如下。**调用处只有 `BuildAndInjectVirtualSongs` 里的那一个循环，因此切勿新增硬编码 UID 的调用**——那样会和按文件夹顺序生成的 UID 冲突。

```csharp
internal static void InjectVirtualSong(
    MusicInfo originalInfo,   // 克隆源 (info.txt 中的原曲，找不到则为 0-0)
    string uid,               // "1999-N"
    string name, string author, string levelDesigner,
    int diff1, int diff2, int diff3, int diff4, int diff5,
    List<string> musicList);  // 注册成功的 UID 会汇总到这里
```

> **不指定封面、音源、音符 JSON。** 由于虚拟曲目是 `originalInfo` 的浅克隆体，它会直接从克隆源继承 `cover` / `music` / `noteJson` 资源键并复用现有资源。实际的音源、谱面、封面会在开始或展示曲目时分别替换（BMS 通过 `DBStageInfo.SetRuntimeMusicData` Postfix，音源通过 BGM 热替换，封面通过 UI 补丁）。详情参见 [UID_INJECTION.zh-CN.md](../experiments/UID_INJECTION.zh-CN.md)。

之后如果用 `build.bat` 进行了构建，请确认 DLL 是否已实际复制到游戏目录的 `Mods` 中（[CHECKLIST.zh-CN.md](../guides/CHECKLIST.zh-CN.md)）。如果只是添加了曲目文件夹，则无需重新构建。
