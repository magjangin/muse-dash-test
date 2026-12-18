[한국어](MUSE_DASH_2_SPECULATIVE_GUIDE.md) · [English](MUSE_DASH_2_SPECULATIVE_GUIDE.en.md) · [日本語](MUSE_DASH_2_SPECULATIVE_GUIDE.ja.md) · [简体中文](MUSE_DASH_2_SPECULATIVE_GUIDE.zh-CN.md)

> 本文档为韩语原版的翻译。

# 🔮 Muse Dash 2（喵斯快跑2）模组开发先行指南 (Muse Dash 2 Speculative Modding Guide)

正如在预告片中所确认的那样，Muse Dash 2 直接延续并继承了 1 代直观的 **2 轨（地面/空中）横版卷轴战斗音游**机制。

因此，在 1 代模组中打磨完成的独特**抽象化架构（包装器模式）**与**拦截（Intercept）管线**，在 2 代模组开发中也将继续作为核心宝典发挥作用。本指南是一份必备手册，整理了在 2 代发售时为了快速跑通自制谱面所需的分析思路与 ILSpy 搜索策略。

> **标签/曲目/专辑部分的“待填栏位”表与 1 代 Hook 完整列表**位于 [MD2_TAG_RETARGET_MAP.zh-CN.md](MD2_TAG_RETARGET_MAP.zh-CN.md)。本指南负责“做什么、按什么顺序做”，而该地图负责“精确到哪个成员”。

---

## 🧰 先行须知 — 1 代中通过实测确认的事实（2026-10-25 更新，游戏 6.7.0）

本指南其余部分包含推测，而下方内容是通过 1 代代码、转储和日志确认的事实。2 代计划建立在这些前提之上。

- **1 代是 IL2CPP 游戏。** 用 ILSpy 打开 `Assembly-CSharp.dll`（MelonLoader 生成的 `Il2CppAssemblies`）时，**只能看到签名而没有方法体。** 本仓库通过 [SignatureDumper](../../SignatureDumper) 将其转储到 `Decompiled/` 后进行检索。本指南中的“ILSpy 搜索”请按**转储检索**来理解。如果 2 代是 Mono，就可以用 `ilspycmd` 直接看到方法体，分析会轻松得多。**拿到 2 代后最先确认的就是后端**（有 `GameAssembly.dll` 就是 IL2CPP）。
- **需要方法体时，将日志反向追踪 + Cpp2IL ISIL 转储结合使用。** 1 代的 [inferred_game_code](../inferred_game_code/README.zh-CN.md) 文档集正是根据 Postfix 日志和调用栈反向追踪行为的结果。在此基础上，单靠日志无法得知的内部字段读取或调用顺序，我们通过 MelonLoader 内置的 `Cpp2IL.exe --game-path "<游戏路径>" --output-as isil --output-to <文件夹>` 提取 ISIL（中间汇编，耗时约 30 秒）直接阅读了方法体（例如：`MusicInfo.GetLocal` 传入的是 `BaseDataObject.listIndex` 而非 `musicIndex`，以及 `StageBattleComponent.InitTimeNodeOrder` 的判定表结构）。在 2 代中也请按 签名检索 → 日志探针 → 仅对需要的函数看 ISIL 的顺序推进。
- **在 IL2CPP 中，Harmony 补丁就是原生 Detour（Native Detour）。** MelonLoader 的 `Il2CppInterop.HarmonySupport`（`Il2CppDetourMethodPatcher`）会在游戏函数的原生指针（`MethodPointer`）上挂 Detour，并在其前方放置托管代码蹦床（trampoline）。日志中的 `During invoking native->managed trampoline` 和调用栈里的 `DMD<...>` 就是其痕迹。也就是说，**“因为用了托管包装器所以不是原生 Hook”并不成立**（参见 Phase 1 警告）。
- **存在编译器检查管不到的游戏成员名。** 用 `typeof`/`nameof` 写出来的会在构建期被检查，但通过 [ModReflection](../../muse%20dash%20test/Patches/Common/ModReflection.cs)、包装器或 `[HarmonyPatch(..., "字符串")]` 写的名称在放进游戏运行之前无从知晓。6.7.0 核对时这类名称大约有 50 个。
- **绝对无法从转储中确认的内容**：GameObject 名称（`"BGM"`、`"TxtArtist"` 等）、场景层级、资源/预制体名称、动画名称。这些只能通过日志确认，也是 2 代中会一直保持不确定到最后的部分。

---

## 🎯 2 代模组开发的 3 大核心问题 (Core Questions)

开始 2 代模组开发时，比起抽象地思考“要找什么对象”，更应该集中精力寻找以下 **3 个直接且务实的核心问题**的答案：

1. **“曲目列表数据库（DB）的真正主人是谁，常驻在哪里？”**
   - **含义**：找出游戏启动或绘制大厅界面时，保存全部曲目信息的**实际内存列表（List/Dictionary）的位置和变量名**。（1 代：`GlobalDataBase.dbMusicTag.m_AllMusicInfo` —— UID → `MusicInfo` 字典。查询用 `dbMusicTag.GetMusicInfoFromAll(uid)`）
2. **“接收 BMS 谱面并撒出音符的‘传送带’起点在哪里？”**
   - **含义**：找出按下游玩按钮时，将谱面数据组装成屏幕上放置的运行时音符数据的**核心方法（函数）**。必须守住这个函数的必经之路，才能随心所欲替换谱面。（1 代：`DBStageInfo.SetRuntimeMusicData` 的 **Postfix** —— 在游戏构建完原版音符列表后，在原地清空该列表并重新填充。参见 Phase 3）
3. **“当分类/标签页 UI 创建时，每个标签单元（Toggle）加载并绑定特定专辑数据和图标的‘规则与时机’是什么？”**
   - **含义**：当分类/标签页（基础曲包、联动、自定义标签等）在大厅界面生成时，抓住每个单元由哪个组件（如 `AlbumTagToggle`）初始化，以及点击时连接滚动视图与专辑数据的 **UI 事件监听器必经之路**。只有准确摸清这一机制，才能干净地覆写我们注入的自定义标签图标图像，并顺利跑通曲目滚动。BGM/BGA 注入只需配合进入游戏内的时机挂到摄像机和音源上，是一项简单的工作，因此**打通这套 UI 绑定的结构流向是最高优先级**。

---

## 🔍 ILSpy 搜索目标分类 (ILSpy Search Categories)

打开 ILSpy 分析 `Assembly-CSharp.dll` 时，不要漫无目的地搜索，而是按方法性质归入以下 **3 大系列**进行精准打击搜索：

### ① 注册/添加 (Registration / Injection) 系列
- **目的**：用于寻找将自定义标签或虚拟曲目/专辑强行插入游戏内部排序列表的目标。
- **主要关键字**：`Add...`、`Register...`、`Insert...`、`Init...`
- **示例**：1 代的 `AddAlbumTagData()`、`AddCustomAlbumTagsSort()`

### ② 查询/返回 (Lookup / Getter) 系列（★最重要）
- **目的**：用于拦截回退返回路径，使游戏引擎查询虚拟 UID（`1999-0` 等）时不至于抛出 NullReference 异常崩溃，而是正常找到我们准备好的克隆数据。
- **主要关键字**：`Get...By...`、`Find...`、`Search...`
- **示例**：1 代的 `GetMusicInfoFromAll(string uid)`（仅调用）、`GetAlbumInfoByMusicInfo()`、`GetAlbumIndexByUid()`（以 Prefix 拦截）
- **1 代中后期才发现的陷阱 —— 不是按 UID 而是按“行号”查询的双层查找**：本地化 DB（`DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(index)`、`DBConfigLocalAlbums.GetLocalTitleByIndex(index)`）不是按 UID，而是用一个索引查询曲目。ISIL 分析确认的实际结构是：先用 `m_MusicExInfo.m_AlbumIndex`（`albumJsonIndex`）选定专辑本地化表，再将 **`BaseDataObject.listIndex`**（最初误判为 `musicIndex`，曲目增至 7 首后才分化为 `listIndex=23` vs `musicIndex=10`）作为行号传入的双层查询。此外，`PnlStage.ChangeMusic` 会先查询新曲标题，之后才调用 `RefreshDiffUI` 更新会话的选中曲目（`SelectedMusicUid`），因此在早于查询被调用的 `PnlStage.SetAchievementPercent(MusicInfo)` 中将新曲 UID 存入 `SelectedSongLocalizationScope.DrawingUid`，并结合 `listIndex` 比对进行拦截。在 2 代中遇到 `...ByIndex` 系列时，也务必确认 ① 真正传入的索引字段（`listIndex` vs `musicIndex`）和 ② 选中曲目更新与标题查询的先后关系。

### ③ 过滤/排除 (Filter / Sanitization) 系列
- **目的**：用于寻找在通关虚拟曲目并保存分数时，防止假 UID 记录混入官方存档文件导致存档损坏的目标。
- **主要关键字**：`Save...`、`Write...`、`Serialize...`、`Clean...`
- **示例**：1 代 `SaveDataManager.Save()` 时点的游玩数据字典净化逻辑

---

## 🧯 Phase 0. 拿到第一个构建时的步骤（应对 1 代 6.7.0 更新时实际采用的手顺）

2 代的第一天，就相当于把 1 代的“应对游戏更新”完整放大做一次。2026-09-25 更新（6.7.0）时正是按这个顺序执行的，同时附上每一步抓到了什么问题。

1. **先做转储。** MelonLoader 重新生成 `Il2CppAssemblies` 后，用 SignatureDumper 重新导出 `Decompiled/`。**删除旧转储前先备份一份。** 6.7.0 的 BGM 事故（见下文 Phase 4）就是通过对比“更新前转储中没有的 `AudioManager.m_BgmOneShotSource`”找到的。在 2 代中，1 代转储就扮演着那份“旧转储”的角色。
2. **看能否编过。** 用 `typeof`/`nameof` 写的游戏成员在这里会全部暴露出来。编译错误列表直接就是“改名成员”列表。
3. **进游戏跑一次，观察 `[PatchInstaller]`、`[PatchHealth]` 日志行。** 1 代会在补丁方法无法针对当前游戏完成 JIT 时**不安装该类**并记下类名（[PatchInstaller.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchInstaller.cs)）。因为坏掉的补丁一旦挂上，不止单个功能失效，连原版游戏都会卡死（JIT 失败的 Prefix 每次调用都会抛异常且原方法不会执行）。2 代模组也请优先移植这一套结构。（注意：`PatchInstaller` 只检查补丁方法自身的 JIT，无法检测补丁方法内部调用的**下级辅助方法或委托的 JIT 失败**。因此有随版本变动风险的游戏成员访问应拆进单独的辅助方法，并在补丁主体中用 `try/catch` 包裹隔离。此时 Prefix 的 `catch` 不能只吞掉异常，而必须 `return true` 让**原方法继续执行**。吞掉异常却返回 `false` 会导致原方法不执行从而卡死游戏。）
4. **核对编译器看不到的名称。** 将 Harmony 目标字符串、包装器/反射成员名与转储逐一核对。两点注意：
   - Harmony 只在**直接声明于该类上的成员**中查找目标（`AccessTools.DeclaredMethod`）。被移到父类的方法“明明存在”也挂不上。1 代 `PatchHealthCheck` 会向上查到父类，因此这种情况下可能会误亮绿灯。
   - `ModReflection` 允许 `m_` 前缀、忽略大小写以及后备字段回退，因此**可能会静默抓错成员**；而连后备字段都没有的纯计算只读属性在写入时会留下一条警告并**失败**（如 1 代 `MusicInfo.musicName`）。请把“找到了吗”和“能写入吗”分开看。
5. **转储里看不到的东西通过日志确认。** GameObject 名称、Canvas/Mask 顺序、动画名称。1 代检查清单（[CHECKLIST.zh-CN.md](../guides/CHECKLIST.zh-CN.md)）中的“是否用名称部分匹配来挑选”和“是否确认过 Mask 与 Canvas 顺序”这两条都是在这个阶段踩过的坑。
6. **把回退路径也实际走一遍。** 不仅进带有 BMS 的自制曲目，也要把没有 BMS/专辑、回退到 `0-0` 的曲目实际推进战斗看看。

---

## 🛠️ Phase 1. 配置反射层与准备包装器

2 代构建相比 1 代必然会有不同的变量名、全新的组件命名以及更强的代码混淆。为了避免静态依赖断裂导致连编译都通不过的惨剧，直接原样复制并移植 **[Il2CppWrapperBase.cs](../../muse%20dash%20test/Patches/Common/Il2CppWrapperBase.cs)** 和 **[ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)**。

### 1. ILSpy 扫描目标
- **游戏资源加载层**：探索对应 `AlbumsInfo`、`MusicInfo` 的核心数据类名。
- **映射变更示例**：
  ```csharp
  // 1 代
  public string uid => Get<string>("uid");
  
  // 2 代推测 (例: uid 变量名被混淆/改名为 uniqueSongId 时)
  public string uid => Get<string>("uniqueSongId");
  ```
  *我们只需替换包装器属性里的字符串键，就能保留全部模组源码。*

> [!CAUTION]
> **多人联机/反作弊应对 —— 警惕“因为是托管代码所以安全”的错觉**：
> 如果 Muse Dash 2 搭载了多人联机（合作/对抗模式）或反作弊系统，篡改游戏内存的 Hook 极易触发检测并导致制裁（封号）。
> 这里常见的误区是“只要只用 MelonLoader 的托管 IL2CPP 包装器和 Harmony 就不是原生 Hook”。**这并非事实。** 在 IL2CPP 游戏中，Harmony 补丁是由 `Il2CppInterop.HarmonySupport` 向游戏函数的原生指针挂 Detour 来实现的（见上方“先行须知”）。只是模组没有直接手写机器码而已，在反作弊看来可能与代码补丁别无二致，且 MelonLoader 注入本身也可能成为检测目标。
> 包装器（`Il2CppWrapperBase`）与反射带来的是**游戏更新耐受性**（字段名变了也能静默失败而非崩溃），而不是绕过反作弊。BitSummit 官方介绍页（2026-10-16 确认）明确提到 2 代**将新增多人联机功能**（页面未标发售日）。由于服务端校验范围未知，**仅在离线环境下使用模组，并先确认成绩上传路径是否已拦截**才是现实的防御手段。1 代仅在离线沙盒开启时拦截 `peropero.net` 请求（`StandardNetworkRequest.Private_SendRequest` + `m_RetryCount`、`WebUtils.SendToUrl`、`ThinkingDataAnalyticsManager.InitSDK`、`GameAccountSystem.StartWebSocket`），关闭时并没有单独代码阻止自制曲目成绩进入游戏的分数上传（`GameAccountSystem.UploadScore`、`SceneUploadResultData.musicUid`）（2026-09-28 确认，实际是否发生上传尚未验证）。在 6.7.0 转储中，上传候选只有 `GameAccountSystem.UploadScore(SceneUploadResultData, List<Beat>, Action<int>)` 和 `StatisticsManager.UploadScore(SceneUploadResultData)`（private）两个，1 代对两者均未 Hook（2026-10-16 静态核对，基于仓库 `*.cs` 检索）。在 2 代中请先确认这两个方法的调用路径。2 代是否存在反作弊及其方式从公开资料中无法确认（2026-10-16 网络检索，无 2 代专属信息），只能在拿到 2 代构建后再作判断。

---

## 🏷️ Phase 2. 大厅 UI 与自定义分类（标签）注入

2 代同样会进行分类排序与多语言标签页管理，因此找到入口标签页 UI 生成的位置抛下鱼钩。

### 1. ILSpy 分析与寻找 Hook 目标
- **搜索关键字**：`MusicTagManager`、`TagController`、`CategoryPanel`、`InitTags`
- **目标**：在标签页按钮以列表形式生成并完成初始化的时间点安装 **Postfix Hook**。

### 2. 虚拟曲目 DB 注册流程
- 获取 2 代中同样会存在的 `GlobalDataBase` 或 `SongDatabase` 形态的同步对象。
- 凭空用 `new` 创建新实例可能会导致 Unity 原生内存崩溃。沿用 1 代成功的**浅克隆（Thin Clone，`MemberwiseClone()`）**方式复制现有原版曲目信息后，注入虚拟曲目标识符（`1999-1`、`1999-2`、…）。
- 将登记了虚拟曲目的专辑（`1999-0`）列表也插入全局列表。

### 2.1 克隆源 DLC 标识与自定义对象分离
浅克隆原版曲目或专辑时，原版的 `needPurchase`、`pay_ids` 等商品元数据可能会残留在克隆体中。（1 代 6.7.0 实测：这类成员只存在于专辑 `AlbumsInfo` 中，曲目 `MusicInfo`/`MusicExInfo` 里没有；代码一并查找的 `dlc` 在任何地方都不存在。在 2 代中请先确认商品信息挂在哪个类型上。）此时自定义对象可能会被误分类为原版 DLC 商品，因此**仅针对虚拟克隆体**必须移除继承来的商品标识符。

此清理并非修改原版数据、实际购买状态、DLC 所有权或官方内容锁定的流程。移植到 2 代时也必须校验调用边界，确保清理函数只接收新创建的自定义对象。

此外，`MemberwiseClone()` 可能会共享下级对象引用。清理对应 `MusicExInfo`、`AlbumExInfo` 的扩展对象时，要先确认引用是否已与原版分离，若仍在共享则连该下级对象也要一并克隆。

> [!IMPORTANT]
> **动态专辑封面警告 —— 必须浅拷贝对象**：
> **订正（2026-12-05 AGF 2026 现场考察，试玩版为准，含现场工作人员口述）**：以前仅看预告片推测封面是 Live2D，但在现场确认**并未采用 Live2D 而是只用 Spine，专辑封面则是由 Spine 与 3D 混合制作**。待发售版再行确认（2 代仓库 `docs/MD2_LAUNCH_CHECKLIST.md` 第 3 章、第 8 章 H）。
> 由于封面与 Spine 骨骼或 3D 对象绑定，随意替换资源或直接用 `new` 新建封面对象可能会引发运行时错误（推测，发售后确认）。
> 因此注入专辑信息（`AlbumsInfo` 系列）时，挑选封面构筑完整的原版专辑执行**浅对象拷贝（`MemberwiseClone()`）**，仅修改标题文本和索引等元数据才安全。至于更换封面本身，先从 Spine 封面尝试沿用 1 代皮肤注入方式，3D 封面等发售后看清结构再单独决定。

> [!WARNING]
> **故障排查 —— 标签名称显示为空字符串（`""`）的现象**：
> 如果已经添加并修改了自定义标签名称，但 UI 标签页文字显示为空白（空字符串），**最先应该怀疑注册在多语言本地名称字典（Languages Dictionary）中的语言键**。
> 务必通过 ILSpy 的翻译管理器交叉核对：游戏当前运行的本地语言环境（如 `Korean`、`English`、`Japanese`、`ChineseSimplified` 等）对应的系统语言代码键是否准确包含在要注入的字典中，字符串拼写有无错漏。

### 3. 注入成功时的直观调试日志示例
完成虚拟曲目与虚拟专辑注册后，为了验证模组是否成功注入，建议按如下方式编写代码，在控制台和文件中输出**追踪各阶段成败的调试日志**：

```text
// 调试日志分析示例
[성공] m_AllMusicInfo 맵에 '1999-1' 신규 주입 완료!
 ➡️ 表示已无冲突地将虚拟曲目 UID 注册进游戏全局曲目元数据 DB 表。

[대성공] GetMusicInfoFromAll('1999-1') 검증 성공! 반환된 곡 이름: '테스트'
 ➡️ 表示运行时验证通过：注入后立即用虚拟 UID 反向调用游戏查询 API 时，未发生 Null 错误，完美返回了我们设置的实际虚拟曲目实例。

[성공] 커스텀 태그 노출 목록에 '1999-1' 추가 완료!
 ➡️ 表示虚拟曲目编号已稳定归属并配置在新注册的自定义分类标签页下。

가상 곡 생성 완료: count=1
 ➡️ 表示扫描 hwa/ 目录内的曲目文件夹后，生成了预期数量的虚拟曲目。

[성공] 얇은 복제 방식으로 DBConfigAlbums.m_Items에 가상 앨범(1998-0) 주입 완료!
 ➡️ 表示为防止动态专辑封面（Spine·3D）引用纠缠，已通过克隆原版数据完成向虚拟专辑列表的追加。
```

> **1 代的实际标识符**（[CustomContentIds.cs](../../muse%20dash%20test/Core/CustomContentIds.cs)）：虚拟专辑 UID 为 `1999-0`，虚拟曲目从 `1999-1` 开始（为不与专辑冲突而从 1 计数），标签索引为 `1999`，标签 UID 字符串为 `tag-muse-dash-test`。上方最后一行日志中的 `(1998-0)` 是代码里残留的旧措辞，实际注入的专辑是 `1999-0`（`jsonName` 也沿用旧名称 `custom_album_1998_0`）。存档净化也只看 `1999-` 这一个前缀。
>
> **虚拟曲目 UID 是 `hwa/` 文件夹按名称排序后的序号。** 添加、删除或重命名曲目文件夹会导致 UID 整体顺移。1 代因此将记录文件键从 UID 改为了曲目文件夹名（[CHECKLIST.zh-CN.md](../guides/CHECKLIST.zh-CN.md)）。在 2 代保存单曲数据时请从一开始就不要使用序号作为键。

### 💡 1 代自定义标签注入成功公式 10 行总结

1. **时机 Hook**：抓住游戏将原版标签加载进内存的时点（`MusicTagManager.InitAlbumTagInfo`）的 Postfix Hook。
2. **标签实例化**：新建拥有虚拟标签唯一标识名（`tag-muse-dash-test`、标签索引 `1999`）的 `AlbumTagInfo` 对象。
3. **多语言映射**：向 `Korean`、`English` 等系统翻译字典（Dictionary）注册并注入要匹配的标签标题名称。
4. **原版曲目浅克隆**：为防内存指针纠缠，对现有 `MusicInfo` 执行 `MemberwiseClone()` 克隆为虚拟曲目。下级对象 `m_MusicExInfo` 因引用共享需单独克隆。
5. **虚拟曲目注入**：为克隆曲目分配虚拟 UID（从 `1999-1` 起）并添加到全局曲目 DB（`GlobalDataBase.dbMusicTag.m_AllMusicInfo`）。
6. **虚拟专辑注入**：克隆现有 `AlbumsInfo` 生成虚拟专辑（`1999-0`）并注册到专辑列表（`DBConfigAlbums.m_Items`）。
7. **标签–曲目绑定**：将虚拟曲目 UID 作为字符串注册到目标虚拟标签的曲目列表（`music_list`）集合中。
8. **全局标签注册**：将虚拟标签信息挂载到最终全局标签 DB，并执行排序函数（`AddCustomAlbumTagsSort`）完成构建。
9. **查询拦截器绕过**：安装曲目滚动时针对虚拟 UID 返回 `AlbumsInfo` 的 Hook，防止 Null 异常并吐出虚拟专辑信息。由于 `MusicInfo.albumUidName`/`albumIndex` 在游戏侧是只读计算属性无法写入，故直接用 Prefix 拦截 getter 本身。曲名和艺术家也必须连本地化 DB 的“行号”查询（`GetLocalAlbumInfoByIndex`）和 `MusicInfo.GetLocal` 一起拦截才能显示在屏幕上。
10. **内置图像覆写**：通过标签页组件（`AlbumTagToggle.Init`）Hook 切入，从 DLL 资源提取图像二进制并强行覆写标签图标。

---

## 🎮 Phase 3. 打通游戏内谱面改写管线

当玩家点击虚拟曲目进入战斗场景时，用我们准备好的 BMS 数据替换原版谱面的管线。

### 1. ILSpy 分析与寻找 Hook 目标
- **搜索关键字**：`SetRuntimeMusicData`、`LoadChart`、`InitializeStage`、`MusicData`
- **目标**：找到游戏将原版谱面**全部组装成运行时音符列表之后**、音符生成器（`NoteSpawner`）读取该列表之前的位置。1 代是 `DBStageInfo.SetRuntimeMusicData` 的 **Postfix**（不是 Prefix）。因为要以游戏构建好的列表作模板，必须在“构建完之后”。

### 2. 谱面改写机制（1 代实际流程，[DBStageInfoExperimentChart.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.cs)）
- 将原版列表的 `[0]`（锚点）和 `[1]`（音符模板）两项克隆为基本模板。普通音符在克隆该模板后只改 UID、类型和时刻即可生成。**但乐符（`0003`，类型 7）和红心（`0002`，类型 6）等收集型道具音符若直接克隆普通音符模板，会残留打击判定相关字段而被统计为打击音符（`PERFECT`）（实测：`PERFECT` 数量超过 `maxCombo`），因此必须从 `NoteDataMananger.instance.GetNoteByUid(uid)` 获取官方道具音符行再克隆**（[DBStageInfoExperimentChart.Resolve.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.Resolve.cs)）。
- **音符速度（1·2·3 档）与双押（Double Note）处理**（[NOTE_SPEED_DT.zh-CN.md](../experiments/NOTE_SPEED_DT.zh-CN.md)）：
  - 6 位 UID `zzxxyy` 中的 `yy`（`01`~`18`）每 3 个一组：`(yy - 1) / 3` 是轨道/动作组（偶数组=地面，奇数组=空中），`(yy - 1) % 3 + 1` 是速度（1·2·3）（场景切换 `0004yy` 与 Boss 本体 `xx=01` 除外）。
  - 速度 2·3 音符在游戏资源中只存在末尾带 `_2`·`_3` 的预制体（保持 `_1` 会因找不到预制体而看不见音符），因此预制体名后缀（`GetPrefabVariant`）、`noteData.speed` 以及地面/空中判定都必须对齐 `yy` 的速度。Boss 远程弹（`xx=06/07/08`）的速度 2·3（`yy=02/03`、`05/06`）在查询 Boss 发射动作时需归一化为速度 1 的键（`01`/`04`）。
  - 音符登场动画在 `time - dt` 时刻播放 Spine 动作 `in`，飞行速度不是由 `dt` 决定，而是由 `yy` 选中的 Spine 动画长度（`frames / 30` 秒）决定。因此 `dt` 默认直接使用 WAV 定义的 `_dt`（推荐值：普通音符速度 1=`1.48`、速度 2=`1.28`、速度 3=`1.18`；长条为 `1.47`/`1.26`/`1.10`，Boss 投射物为 `0.8`/`0.76`/`0.6`：[HOLD_BAR_LENGTH_DT.zh-CN.md](../experiments/HOLD_BAR_LENGTH_DT.zh-CN.md)）。仅当曲目 `info.txt` 中配有 `dt를 권장 표로 고치기 = 활성화` 时才用推荐表（[BmsDtTable.cs](../../muse%20dash%20test/Bms/BmsDtTable.cs)）覆写（`ApplyDtTable`，沙袋和 Boss 锯齿除外），关闭时仅对超出容差范围的值给出警告（[DT_RECOMMENDED_TABLE.zh-CN.md](../guides/DT_RECOMMENDED_TABLE.zh-CN.md)）。长条 dt 不同的原因在于游戏绘制长条长度用的是速度档位的固定时长而非 dt，因此在 2 代中也要按音符系列分别实测 dt。
  - 同一 tick 的地面+空中双押（`ApplyBmsDoubleState`）中也只绑定 `isDouble`/`doubleIdx`，不要覆写各音符的 `dt` 和 `showTick`，这样不同速度的双押演出才不会错乱。配对**仅限普通音符（类型 1）之间**。曾把长条头/尾放进配对，结果每对都触发 `BaseEnemyObjectController.OnControllerAttacked` NRE（已回退）。
- **阻止场景背景切换触碰音符**（[NoteIdentityGuardPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/NoteIdentityGuardPatch.cs)、[SCENE_BACKGROUND_SWAP.zh-CN.md](../experiments/SCENE_BACKGROUND_SWAP.zh-CN.md)）。1 代 `StageBattleComponent.LoadMusicData` 在开启场景切换后会用场景编号覆写后续音符的 `noteData`（`uid`、`prefab_name`）和 `configData.note_uid`。以前曾用先覆写再恢复的两段式绕过，但通过 ISIL 分析发现只要 `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)` 和 `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` 返回 `true`，就会只注册背景列表而跳过音符覆写，于是改为在自制曲目中让两者都返回 `true`（不改 `musicList`）。在 2 代中如果遇到“改背景就改音符”，也请先找这种跳过分支而不是修改后再恢复。
- 对列表执行 `Clear()` 并放回锚点后，`Add` 由 `BmsParser` 解析出的音符。接着对齐双押状态并按 `showTick` 顺序排序。
- **克隆函数需要手动逐一复制字段。** 一旦游戏更新给音符数据新增了字段，该字段就会静默丢失。1 代 6.7.0 核对中，完整复制了 `MusicData` 15 个、`NoteConfigData` 27 个、`MusicConfigData` 6 个成员。2 代中最先要做的就是重新核对这组字段。
- 音符之间通过 `objId`（1 代为 `short`）互相指向。长条会细分展开导致音符数量迅速膨胀，需监控上限。
- 音符类型值必须与游戏 enum 一致。1 代 6.7.0 的 `NoteType`：0 None（用于 Boss 动作指示）、1 Monster（普通）、2 Block（锯齿）、3 Press（长条）、4 Hide（幽灵）、5 Boss、6 Hp（红心）、7 Music（乐符）、8 Mul（沙袋）、9 SceneChange。模组侧常量名（`NoteTypes.Boss = 0`）对应游戏的 `None`，切勿只看名字照搬。
- 届时如果 2 代新增了机制音符（例如 3 轨音符、特殊演出音符等），只需在 6 位 UID 解析规则（[BMS_PARSING.zh-CN.md](../guides/BMS_PARSING.zh-CN.md)）上增加对应音符类型代码的分支即可。

---

## 🎬 Phase 4. 劫持自定义音频 (BGM) 与视频 (BGA)

2 代的画面与演出必然全面进化，是否支持背景视频（BGA）将决定模组的质感。尤其是**精准对齐并匹配排序属性（Sorting Layer/Order 与 Z 轴距离）以及播放/同步时机**，就能轻松完成稳定的演出效果。

### 1. AudioSource 检测与替换
- 搜索在游戏游玩期间负责播放背景音乐的专用音频源。
- **ILSpy 关键字**：`MusicAudioSource`、`BgmPlayer`、`BattleBgm`、`AudioManager`
- **行为**：在进入 Unity 战斗场景的瞬间拦截并停止该音频源，随后用 `UnityWebRequestMultimedia.GetAudioClip` 从磁盘读取 `.ogg` 进行覆写。

> [!WARNING]
> **切勿按名称挑选音频源（1 代 6.7.0 真实事故）**：
> 1 代曾经挑选名称带 `"bgm"` 的第一个 `AudioSource`，当时凑巧只有一个 `"BGM"` 才蒙混过关。6.7.0 新增 `AudioManager.m_BgmOneShotSource`（GameObject `"BGM_OneShot"`）后，它反而先被选中，导致原曲和自制曲叠加播放。现在优先使用游戏自身持有的引用（`Singleton<AudioManager>.instance.bgm`）（[GameBgmSource.cs](../../muse%20dash%20test/Core/GameBgmSource.cs)）。
> **使用游戏引用带来的副作用也要处理。** 如今自定义音频剪辑会放进与游戏**共享**的 BGM 源中。1 代在注入时对它写入 `loop=true`、`playOnAwake=false` 且战斗结束后不还原，菜单试听保护 Hook（`AudioSource.clip` setter Prefix）也盯着同一个源。在 2 代中，请把“在战斗结束时将写入共享源的设置还原”一并做成配套逻辑。

### 2. 移植基于 3D Quad 网格的视频渲染
- 2 代的摄像机结构大概率不会大改。在 `Camera.main` 下创建虚拟 Quad 网格（`VideoBackgroundQuad`）建立父子关系。
- 计算摄像机分辨率宽高比（`aspect`）和尺寸搭建铺满画面的画布，挂载 `VideoPlayer` 组件以 Material Override 模式输出磁盘上的 `.mp4` 文件。

> [!IMPORTANT]
> **为保证 BGA 稳定输出的排序属性与 Z 轴配置**：
> - **本地 Z 轴位置**：将 `transform.localPosition` 设为合适的深度值（如 `25f`），确保稳稳落在摄像机裁剪平面内。
> - **排序层与排序值（Sorting Layer & Order）**：1 代中不存在 `"Background"` 排序层，填这个名字会静默回退为 `Default`（2026-12-12 实测）。1 代使用 `Default` 层序号 `-22`（高于场景背景 ≤ -27 与 Fever 背景 ≤ -23，低于角色阴影 -21 与宠物 -20）。在 2 代中务必先在运行时实测实际的排序层名称与背景/角色层级顺序再确定。

> [!TIP]
> **音画同步 —— 只调视频，绝对不要 Seek BGM**（[HwaSyncManager.cs](../../muse%20dash%20test/Patches/Media/HwaSyncManager.cs)）：
> - 基准时钟是自定义 BGM 的 `AudioSource.time`，没有 BGM 时则是 `StageBattleComponent.timeFromMusicStart`。只让视频（`VideoPlayer.time`）去对齐这个时钟（每 0.1 秒检查一次，误差超过 `15ms` 时微调 `playbackSpeed` 最多 `±15%`，超过 `0.5秒` 时 Seek，Seek 后冷却 `2秒`·暂停恢复冷却 `0.5秒`，循环视频做边界相位折叠）。
> - **死胡同（1 代真实事故）**：过去曾根据进度条（`sldProgress.value`）比例算出目标时间并强行同步 BGM `time`。因为进度条按宿主曲长走，基准本身就错了，而且每次对流式 Ogg（`streamAudio = true`）执行 Seek 都会引发解码器重新寻道卡顿，进而晃动游戏当作音符时钟读取的 `bgm.time`，导致音符偏移。在 2 代中也请只**读取**音游的音乐时钟。
> - **进度条也必须单独修复**（[ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs)）：1 代 `PnlBattle.MusicProgressInit` 会在自定义 `.ogg` 加载前被调用，用宿主曲长创建 DOTween。因此将该补间的 setter（编译器生成方法 `_MusicProgressInit_b__48_1(float)`）和 `StageBattleComponent.GetTimeProgress()` 改为基于**自定义音频长度**（仅在无音源时回退到谱面长度）的比例。由于编译器生成的 setter 名称在每次构建间很容易改变编号，在 2 代中应将其视为最先坏掉的 Hook。

---

## 🎯 Phase 4.5. 准确率修正 (Accuracy Override) 与结算界面 (Victory) 演出改造

1 代模组曾遇到过的最精细的问题之一，就是游玩自制谱面时**准确率计算异常（如明明 All Perfect 却显示 85.4%），或者不弹出 All Perfect 专属横幅**。2 代模组开发中同样会因相同原理出现准确率公式不匹配，因此需要预先设计解决方案。

### 1. ILSpy 分析与寻找 Hook 目标
- **准确率函数搜索**：`GetAccuracy`、`GetTrueAccuracy`、`GetTrueAccuracyNew`
- **结算界面管理器搜索**：`PnlVictory`、`VictoryManager`、`OnShowVictory`
- **目标**：
  - 给累计判定分数的游戏内统计对象（`TaskStageTarget` 系列）的准确率计算方法挂上 **Postfix Hook**，用正确的运行时计算值覆写。
  - 在曲目结束演出的节点介入，覆写判定结果图片和组件。

### 2. 设计精确准确率计算公式
2 代中各判定统计变量（`Perfect`、`Great`、`Miss`、`JumpOver`/锯齿、`EnergyCount`/红心、`MusicCount`/乐符等）也会分别保存在不同字段中。（注意：1 代 `TaskStageTarget` 中既有计分用的 `m_BluePoint`，也有实际乐符获取数 **`m_MusicCount`**。早期因读取 `m_BluePoint`，一旦乐符按自身类型判定，准确率就会超过 100% 或算偏，改用 `m_MusicCount` 后才解决。）
- **分母扫描**：加载谱面时排除虚拟/事件音符，按类型全量统计实际产生判定的音符，预先汇总**真实分母值**：
  - 普通判定音符（单按、长条头、沙袋等）数量：`TotalStandard`
  - 锯齿数量：`TotalGears`
  - 红心数量：`TotalHearts`
  - 乐符数量：`TotalBlueNotes`
- **返回值重校准公式**：
  - **`GetTrueAccuracy()`**（针对普通音符）：
    $$\text{Accuracy} = \frac{\text{Perfect} + \text{Great} \times 0.5}{\text{TotalStandard}}$$
  - **`GetTrueAccuracyNew()`**（针对全对象）：
    $$\text{Accuracy} = \frac{\text{Perfect} + \text{Great} \times 0.5 + \text{JumpOver} + \text{EnergyCount} + \text{MusicCount}}{\text{TotalStandard} + \text{TotalGears} + \text{TotalHearts} + \text{TotalBlueNotes}}$$
  - **`GetAccuracy()`**（最终展示用）：返回用于 UI 显示的保留 3 位小数四舍五入值。

### 3. 结算界面 ALL PERFECT 金色横幅动态注入
- 当玩家的判定结果满足 **Great 0、Miss 0、Cool 0、Full Combo（实际准确率 100%）** 时（`isAllPerfect`），停用原有的 `"FULL COMBO"` 单字图片。
- 新建文本对象，应用从游戏内 HUD 提取的描边字体（如 `LuckiestGuy-Regular`），生成并放置带有金色纯色（`RGBA(1, 0.85, 0, 1)`）与黑色描边·阴影的 **"ALL PERFECT !"** 横幅。

---

## 🔒 Phase 5. 启动安全阀（防止存档文件污染）

通关虚拟曲目（`1999-0`）时记录的分数和结算信息如果混入正式存档文件结构中，日后关掉模组时可能会引发存档数据损坏（数据解析失败）报错。

### 1. ILSpy 分析与寻找 Hook 目标
- **搜索关键字**：`Save`、`Serialize`、`SaveDataManager`、`LocalSave`、`CloudSave`
- **目标**：打通游戏执行保存命令时点的 **Prefix Hook**。1 代使用的是 `Il2CppAssets.Scripts.PeroTools.Nice.Datas.DataManager.Save()` 的 Prefix + Postfix（以 6.7.0 为准，同类中还有 `_Save()`、`FixSave()`，因此在 2 代中要先确认**保存路径是否只有一条**）。

### 2. 存档净化 (Sanitization)（1 代实际行为，[DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs)）
- 保存前夕过滤掉以 `1999-` 开头的条目（`CustomContentIds.IsVirtualContent`）。检查位置：各数据包字段键、`Achievement.highest`（最高记录）、`Achievement.recentPassLevelData`（近期游玩）、`easy_pass`/`hard_pass`/`master_pass`（各难度通关列表）。
- **用于界面显示的强制值也要在保存前夕还原。** 1 代为了在选曲界面解除锁定会强制把 `IsUnlockAllMaster` 设为 `true`，若放任不管就会永久留在存档里。因此第一次强制时先记住原值（[UnlockAllMasterGuard.cs](../../muse%20dash%20test/Core/UnlockAllMasterGuard.cs)），在 `Save()` Prefix 中还原后再保存，并于 Postfix 中重新强制（若原版 `Save` 抛异常则会跳过 Postfix，下次进入选曲界面时会重新挂上）。2 代中也要把“删掉虚拟 UID”和“还原用于展示而改动的真实存档值”一起纳入净化范围。
- **自制曲目记录不写进游戏存档，而是单独写到模组专用文件夹（`record/`）**（[CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs)）。2 代中也要把“从游戏存档删除”和“在我方单独留存”成对迁移。
- **净化拦截不到的路径**：不是用虚拟 UID，而是**用原版 UID 打自制谱面**的情况。1 代中如果在实验模式下选择清单 `uid:` 指定的宿主曲目就会应用自制谱面（`ExperimentHost`），这一局的记录不是 `1999-` 开头，不在净化范围内。2 代中要么不留这种路径，要么留了也必须拦截其记录。

---

## 🎨 Phase 6. Spine 自定义皮肤注入 (Custom Spine Skin Injection)

2 代中角色与 Boss 渲染继续使用 Spine 2D 动画的概率在 90% 以上。自定义皮肤注入是不改动角色 3D 网格、在运行时替换独立 `.png` / `.atlas` / `.json` 套件的核心技术。

### 1. Spine 资源注入机制 (`CustomSkinInjector`)
- **皮肤套件文件夹扫描**：从 `skin test/character/<set_name>/`（例如 `skin test/character/char_3_black/`）及音符皮肤 `skin test/note/<skeleton_name>/` 文件夹（兼容旧版扁平放置 `skin test/<set_name>/` 回退）检测独立的纹理、图集与骨骼 JSON 数据。
- **ILSpy 分析与 Hook 目标**：
  - **搜索关键字**：`SpineActionController`、`SkeletonAnimation`、`SkeletonDataAsset`、`CreateRuntimeInstance`
  - **1 代实际方式**（[SkinInjectPatches.cs](../../muse%20dash%20test/Patches/Skin/SkinInjectPatches.cs)、[CustomSkinInjector.cs](../../muse%20dash%20test/Patches/Skin/CustomSkinInjector.cs)）：不触碰 Spine 初始化函数。在角色对象就绪的 `SpineActionController.Init(int, int)` 和 `OnControllerStart()` 的 **Postfix** 中，按 **GameObject 名称**（如 `black_girl_battle(Clone)`）选出目标，再将用 `SpineAtlasAsset.CreateRuntimeInstance` → `SkeletonDataAsset.CreateRuntimeInstance` 构建的资源放进 `skeletonAnimation.skeletonDataAsset`，调用 `Initialize(true)` 重新初始化。6.7.0 中依然留有注入成功的日志。
  - 由于目标名称无法从转储得知，可通过 `SpineActionController.Awake` Postfix（`SpineActionController_Awake_SkinNameProbe_Patch`）打印名称包含 `battle` 的对象。2 代也先移植这个探针，就能快速填满目标列表。
- **2 代注意事项**：若 Spine 运行时版本升级（如 Spine 3.8 → Spine 4.x），图集文件头与网格 UV 坐标格式可能变化，需提前检查 Spine 版本匹配。1 代 6.7.0 仍在使用 3.8 系列类型名（`ColorTimeline`、`TwoColorTimeline`）（Phase 7 正依赖此结构）。

---

## 👻 Phase 7. 幽灵音符保持透明度与特殊演出 (Ghost Note Alpha Control)

在自制谱面中，幽灵音符（Ghost Note）或特殊演出音符在连打/长按途中可能会被动画控制器强行恢复为原本的不透明 Alpha 值。

### 1. ILSpy 分析与 Hook 目标
- **搜索关键字**：`SpineActionController`、`PlayByKey`、`PlayAnimation`
- **目标**：抓住音符对象播放动画的 `PlayByKey(string actionKey, bool isOverride)` 的 **Postfix**（1 代 [GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)）。

### 2. 1 代实际解决之道 —— 不是代码，而是动画数据
- 幽灵音符消失的原因不是 C# 代码，而是 **Spine 动画的 Alpha 键**。幽灵音符飞过来期间运行的动作只有 `in`（动画 `in_nor_44`）一个，而正是这个动画的颜色时间轴把 Alpha 削掉了。
- 因此当 `actionKey == "in"` 且为幽灵音符（UID `zzxxyy` 中 `xx=17`，类型 4）时，**只将该动画颜色时间轴里的 Alpha 键覆写为 1**。位移与缩放时间轴不去动它。
- 由于 `SkeletonData` 在整个进程中共享，覆写前会记住原 Alpha，在关闭该设置的曲目中还原回去。分曲设置方面，自制曲目遵循 `info.txt`，官方曲目遵循 `config.txt`。
- **已确认的死胡同**（防止在 2 代重蹈覆辙）：`SetAlpha`、`OnNoteDisappear`、`NoteDisappearLogic` 对幽灵音符根本不会被调用；而整段替换动画会导致飞行位移一起消失使音符停在原地。音符数据（`NoteConfigData`/`MusicData`）任何地方都没有 Alpha 字段，所以在谱面注入阶段无从下手。
- **已解决的重入缓存陷阱**：退出战斗再重新进入会新建 `SkeletonData` 原生实例，若只以骨骼名和动画名作为缓存键，模组就会误以为“已经覆写过了”，导致从第二局起幽灵音符再次变透明。通过将缓存键设为 **`AnimCacheKey(IntPtr DataPtr, string AnimName)`** 结构体（已卸载资源用 `PruneUnloadedAssets` 清理），并在每次战斗开始（`PnlBattle.GameStart`）时调用 `ResetCache()` 得以解决。2 代中也请从一开始就把原生指针放进缓存键。
- **同一个 `PlayByKey("in")` 位置上还有第二个补丁 —— 延迟生成音符位置修正**（[NoteAnimationSyncPatch.cs](../../muse%20dash%20test/Patches/Battle/Notes/NoteAnimationSyncPatch.cs)）。刚掉帧后晚于 `showTick` 生成的音符，游戏本应通过 `OnControllerStart` → `FixSpineAnim()` 把动画按延迟量提前，但查看 ISIL 后发现 `FixSpineAnim` 只提前了 `Animator` 而漏掉了 `SkeletonAnimation`（Spine 音符）分支，导致音符落在判定线右侧落后。因此写入 `currentAnimationTime = timeFromMusicStart - showTick` 并用 `ForceUpdateSkAnim` 立即刷新（延迟 ≤ 20ms 或 ≥ dt 的 85% 时跳过）。`PlayByKey` 是角色与所有音符都会经过的热路径，故在第一行即按 `actionKey` 过滤。2 代若也出现“仅在掉帧后音符偏移”，请先怀疑引擎的生成延迟补偿函数。
- `SpineActionContract` 不是控制 Alpha 的装置，而是**把动画列表转储成文件的只读探针**（仅通过开发者开关开启）。上面那个 `in_nor_44` 也正是靠这份转储找到的。

---

## 🔄 Phase 8. 实时角色/外观切换 (FavGirl & RealTime Swapper) — 🗑️ 已移除

1 代的 FavGirl 实时外观切换（分离技能角色与外观角色、`P`/`O` 快捷键）
**已在 2026 年 9 月 25 日更新中正式加入原版，因此从模组中移除。** 2 代中同样跳过此步骤。
如果 2 代本体没有相同功能而需要重做，可在提交 `42440fb` 的 `Integration/RealTimeSwapper.cs`、`Patches/Fav/FavManager.cs`、`Core/FavSave.cs` 中查看 1 代实现。

---

## 🎯 Phase 9. 强制判定 (Force Perfect)、自动演奏与 HUD 叠加层

为了录制模组演示视频、测试自制谱面难度、进行机器人模拟，会精确操纵判定或在屏幕上渲染按键输入可视化。

### 1. All-Perfect Parameter Mod ([ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs))
- **两阶段防御结构（通过 1 代 6.7.0 ISIL 分析完成）**：
  1. **第 1 阶段 —— 预判定表操纵 (`StageBattleComponent.InitTimeNodeOrder` Postfix)**：游戏加载曲目时会生成一个列表（`StageBattleComponent.m_TimeNodeOrders`），按各音符的每个时间轴偏移预先烘焙好判定等级（`Great`/`Cool`/`Prefect`）。将此表中 `result` 为 `Great(3)` 或 `Cool(2)` 的格子覆写为 `Prefect(4)`（战斗中途开启设置时也会立即将当前表升格）。
     - **死胡同**：最初把所有格子的 `isPerfectNode = true` 也一并开启了。但游戏把这个值当作“精确时刻”标记，而在长条尾部，`LongPressController.OnControllerHit` → `TouchEndResult` 会在开启了 `isPerfectNode` 或 `isRight` 的格子直接结束长条。于是长条在尾部判定窗的第一个格子就提前结束了。游戏自带的 Perfect 类技能也不碰这个标志：`BlackSkill`（`Character_12`）只是在建表前通过 `BattleProperty.hitRangeAddValue` 扩大判定范围（`TimeNodeOrderFactory.RangeFixed`），`RampageSkill` 等也只在 `TouchResult` 中修改结果值。在 2 代中也请保留判定表的结构标志不动，只改结果值。
  2. **第 2 阶段 —— 运行时判定升格安全网 (`GameTouchPlay.TouchResult` Prefix)**：仅将 `Cool(2)`·`Great(3)` 打击判定代码（`resultCode`）覆写为 `Prefect(4)`（`Miss(1)`·`None`·`JumpOver`·`Fever` 等特殊/漏击代码保持原版）。
- **范围注意**：1 代会将此操纵以及自动演奏、Fever 屏蔽**同样应用于官方曲目**（通过 `config.txt` 开关）。如果 2 代会上传在线记录，必须配套设置防止受操纵判定的记录发往服务器的拦截机制（参见 Phase 1 警告）。

### 2. 自动演奏技能补丁 (`AutoPlayPatch`)
- **ILSpy 目标**：`DBSkill.SetAutoPlay`
- **行为**：拦截游戏的自动演奏设置函数，强行覆写为模组配置文件（`forceAutoPlay`）中的值。

### 3. 按键输入叠加层 & 判定条 UI (`InputOverlay` / `JudgmentBar`)
- 在 Unity `OnGUI` 管线中每帧绘制动态纹理样式（`airActiveStyle`、`groundActiveStyle`），在屏幕下方实时展示硬件按键输入状态与判定条。

---

## 💡 总结：2 代模组开发全流程分析时间线
0. **第一天**：确认后端（IL2CPP/Mono）→ 转储 → 与 1 代转储对比（Phase 0）。在 [MD2_TAG_RETARGET_MAP.zh-CN.md](MD2_TAG_RETARGET_MAP.zh-CN.md) 的“1 代 Hook 完整列表”中先标出存在对应类型的行。
1. **一周以内**：移植 `ModReflection`，确认数据包装器类的变量名正常绑定。
2. **两周以内**：跑通大厅 UI 标签注入 Hook，成功将“实验模式”分类显示在列表滚动中。
3. **三周以内**：跑通进入游戏内 Hook，完成读取磁盘自定义 `.ogg` 播放并将 `.bms` 谱面音符渲染到实际战斗轨道上。
4. **一个月以内**：完成 Spine 自定义皮肤注入、幽灵音符 Alpha 保持、自动演奏/判定操纵在 2 代的绑定。
