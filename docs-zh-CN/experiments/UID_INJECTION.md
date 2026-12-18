[한국어](../../docs/experiments/UID_INJECTION.md) · [English](../../docs-en/experiments/UID_INJECTION.md) · [日本語](../../docs-ja/experiments/UID_INJECTION.md) · [简体中文](UID_INJECTION.md)

> 本文档为韩语原版的翻译。

> [!NOTE]
> **本文档是最初设计虚拟曲目 UID 注册功能时的探索与规划备忘。**
> 文中标注为“建议 / 下一步 / 待验证”的内容目前已大多实现完毕。
> 现行实际注册流程按 `CustomTagRegistry`（虚拟曲目/专辑注入） → `CustomPlaySession`（选中状态跟踪） → `DBStageInfo.SetRuntimeMusicData`（谱面注入）顺序运行。
> 最新架构请参阅 [ARCHITECTURE.md](../architecture/ARCHITECTURE.md) 与 [CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)。

**概述**
- 目的：梳理在运行时将自定义曲目 UID 注册进数据库并在 UI 中变为可选状态的流程。
- **关于 UID 写法**：下文中常以 `1999-0` 作为曲目示例。按现行规则，`1999-0` 是**虚拟专辑**的 UID，而虚拟曲目从 `1999-1` 开始（`CustomContentIds.CreateVirtualSongUid`）。由于属于早期备忘未作改写，阅读时请将作为曲目 UID 的 `1999-0` 视为 `1999-1`。

**前置条件**
- 需先通过 `CustomTagPatches.cs` 等文件注入专辑/标签。（参考：[muse dash test/Patches/Menu/Tags/CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs)）
- 须处于可访问 Il2Cpp 类型（如 `Il2CppAssets.Scripts.Database.MusicInfo`、`GlobalDataBase.dbMusic`、`GlobalDataBase.dbMusicTag`）的状态。

**核心概念摘要**
- 仅完成数据库注册不会自动填充 UI 的当前选中项（`selectedUid`）。
- 要在 UI 显示，必须把音乐数据（`MusicInfo`）插入 DB 后，刷新面板（`PnlStage` 或 `PnlMusicTag`）的选中状态，或直接向该面板赋入 `MusicInfo` 实例。
- 仅将显示 UID 从 `0-0` 改成 `1999-0` 会导致 UI 数据错位：列表/选中 UID 看似 `1999-0`，实际查到的 `MusicInfo` 仍是 `0-0`/`Iyaiya`，使封面、标题、准备界面、选谱各自指向不同曲目。
- 因此目标不是“篡改 UID 字符串”，而是让游戏能将 `1999-0` 当作真实曲目查询到的“正式注册”。
- 结合已有 C# 补丁与日志来看，在托管 IL2CPP/Harmony 层打通 DB 注册路线优于原生钩子。`DBStageInfo.SetRuntimeMusicData` 阶段的自定义谱面/音符重构已可在 C# 实现，剩余核心是将曲目元数据存储与 UI 选中流一致地衔接起来。

**早期实验结论**
- 在 `DBMusicTag.GetShowStageUidByIndex` 将返回 UID 改为 `0-0 -> 1999-0` 虽有助于确认调用点，但无法改变实际的 `MusicInfo` 查询结果。
- 观察 `DBMusicTag.GetMusicInfoFromShowMusicUids` 发现可读写 `MusicInfo.cover`/`coverName` 替换封面候选，但这只是装饰既有 `MusicInfo` 实例，并非完成新 UID 注册。
- `PnlStage`/`PnlPreparation` 文本可通过 UI 组件层补丁覆写，这同样属于显示修补，不能替代新曲注册。
- 当前实现在将虚拟曲注册进 `m_AllMusicInfo` 后，会通过 `GetMusicInfoFromAll("1999-0")` 反向查询验证是否返回同一 UID 的 `MusicInfo`。
- 剩余验证范围是确认从选曲、准备界面、进入游玩到拦截存档污染的整条链路是否一致指向同一 UID。

**流程（摘要）**
1. 创建 `MusicInfo` 实例并配置字段
   - 填写 `uid`、`name`、`author`、`music` 等所需属性。
   - 稳妥起点是复制既有 `MusicInfo` 后修改 `uid`、`name`、`cover`、`coverName`、`music`、`noteJson` 等属性。
2. 插入全局音乐 DB
   - 加入 `GlobalDataBase.dbMusic` 或游戏使用的音乐列表（内部集合）。
   - 成功标准：查询 `1999-0` 时能返回刚创建的 `MusicInfo`。
3. 关联专辑/标签
   - 向 `GlobalDataBase.dbMusicTag` 的 `m_MusicUids`/`m_DisplayMusicUids`/`m_AlbumsInfos` 与 `stageShowMusicList` 等添加 `"1999-0"`。
4. 触发 UI 选中
   - 可行方式 A：调用 `PnlMusicTag` 的选中 API（或模拟滚动/点击）引导选中视图条目。
   - 可行方式 B：通过反射直接设置 `PnlStage` 实例内部的 `MusicInfo` 字段（或属性）并调用 `Refresh()`。

**建议实现（示例，简版）**
- 当时提议的文件路径：`muse dash test/Patches/UI/CustomUidRegistrar.cs` — 实际并未创建该独立文件，而是合并实现于 `Patches/Menu/Tags/CustomTagRegistry.cs`。

示例代码（概念性）：
```csharp
// Il2Cpp 类型使用示例（实际命名空间/方法按项目调整）
var music = new Il2CppAssets.Scripts.Database.MusicInfo();
music.uid = "1999-0";
music.name = "测试曲目";
music.author = "作者";
// 设置其他所需字段

// 1) 加入 DB 内部列表（例：通过反射找到内部 List 并调用 Add）
var dbMusic = Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusic;
// 确认 dbMusic 内部集合字段名后执行 Add/Insert
// 例: dbMusic.m_MusicList.Add(music)  // (需核实实际字段名)

// 2) 关联标签/专辑
var dbMusicTag = Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusicTag;
// 向 albumInfo.m_MusicUids 或 info.m_DisplayMusicUids 等添加 "1999-0"

// 3) 强制选中 UI（例：直接赋给 PnlStage）
var stage = UnityEngine.Object.FindObjectOfType<Il2CppAssets.Scripts.UI.Panels.PnlStage>();
if(stage != null) {
    // 通过反射找到内部 MusicInfo 字段/属性并赋值
    // 随后调用 stage.Refresh() 或相关刷新方法
}
```

**测试流程**
- 构建后运行游戏，确认 `Latest.log` 出现以下日志行：
  - `글로벌 데이터베이스에 커스텀 태그/앨범 데이터 등록 완료`（已存在）
  - `AddCustomAlbumTagsSort로 커스텀 태그 UID(...) 등록 완료`
  - `PnlMusicTag`/`PnlStage` 日志中出现 `selectedUid=1999-0` 或 `uid=1999-0` 相关输出

**注意事项与技巧**
- IL2CPP 环境下直接 `new` 创建 Il2Cpp 类型或添加到内部集合可能有细微差异，请结合反射与克隆既有实例稳妥实现。
- UI 更新必须在主线程（Unity 线程）中执行，请使用协程或 `UnityEngine.Object` 相关 API。
- 参考既有 `CustomTagPatches.cs`、`PnlMusicTagPatch.cs`、`PnlStagePatchHelper.cs` 的日志输出，在正确时机（如面板初始化刚完成时）调用注册/选中代码。
- UID 篡改补丁仅作短时诊断用途，正式实现中宜移除；仅改 UID 而 `MusicInfo` 未变极易导致 UI 不一致与准备界面错乱。
- 仅在需要彻底全新加载外部封面/音源/预制体阶段时再重新评估是否需要原生钩子；请先确认 Addressables/AssetBundle/UnityWebRequest 等 C# 路径与既有资产键复用方案。

**下一步**
- 本节原为早期备忘中写着“为您实现”的位置。实际实现未新建 `CustomUidRegistrar.cs`，而是落在了 `CustomTagRegistry`（+`Support/CustomTagRegistrySupport.cs`）（参见 [CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)）。

**UID 相关候选方法（代码库中已发现项）**
- `Il2CppAssets.Scripts.Database.MusicInfo` 访问器：`get_uid()` / `set_uid()` — 可读写 `MusicInfo` 的 uid（早期调研时通过反射转储确认，该转储文件未留在仓库中）。
- `GlobalDataBase.dbMusicTag.AddCustomAlbumTagsSort(int)` — 将自定义标签 UID 注册到标签排序列表（文件：`muse dash test/Patches/Menu/Tags/CustomTagPatches.cs`）。
- `GlobalDataBase.dbMusicTag.AddAlbumTagData(int, AlbumTagInfo)` — 将专辑/标签数据最终注册到全局 DB（文件：`muse dash test/Patches/Menu/Tags/CustomTagPatches.cs`）。
- `CustomPlaySession.Current.LastKnownMusicUid` — 解析当前曲目 UID 的唯一入口（依次为会话选择 → `PnlStage` → 最后点击）；直接翻找 `PnlStage` 的步骤由 `PnlStagePatchHelper.FindSelectedMusicUidOnStage()` 负责（文件：`muse dash test/Core/CustomPlaySession.cs`、`muse dash test/Patches/Menu/Stage/PnlStagePatchHelper.TextDebug.cs`）。
- `PnlStage` / `LongSongNameController` 相关补丁 — 在 UI 处理 `selectedUid` 或留下强制修改日志的位置（文件：`muse dash test/Patches/Menu/Stage/PnlStagePatch.cs`）。
- `PnlMusicTagPatchLogger.ApplyCustomCellTitle()` — 按 `cell.musicInfo.uid` 识别单元格并修改标题，是单元格级检查 UID 的良好范例（文件：`muse dash test/Patches/Menu/Music/PnlMusicTagPatch.cs`）。
- `PnlMusicDiagnostics.ExtractMusicInfo(...)` — 从面板对象提取 `MusicInfo` 的工具，有助于理解 UI→数据联动流（文件：`muse dash test/Patches/Menu/Music/PnlMusicDiagnostics.Extraction.cs`）。
- `DBStageInfoExperimentChart` 的 UID 处理逻辑 — 存在音符/关卡域创建、转换、分配 UID 的示例（文件：`muse dash test/Patches/Chart/DBStageInfoExperimentChart.cs`）。

以上候选均可在创建、注册并选中 `1999-0` 的实现中直接参考或调用，结合文档上方流程推进即可。
