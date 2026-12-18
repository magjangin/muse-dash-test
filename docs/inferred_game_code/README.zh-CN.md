[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> 本文档为韩语原版的翻译。

# Muse Dash IL2CPP 逆向推断游戏代码方法体还原

本目录收录的文档是从模组补丁（[muse dash test/Patches](../../muse%20dash%20test/Patches)）和日志反向推测 *Muse Dash*（IL2CPP）游戏类**承担何种职责**的记录集合。

> [!WARNING]
> **除 `CollabExpiration_Reconstruction.zh-CN.md` 外，其余 5 篇文档的方法体均为推测而非实测。**
> 由于游戏本体为 IL2CPP 无法直接查看（用 `SignatureDumper` 导出的 `Decompiled/` 中只有签名），这些文档中的 `[推测的方法体]` 代码是根据类名和补丁位置编撰的伪代码。诸如分数（300/150）、体力扣减量（20/40）、存档文件路径、调用的其他类名等**具体数值均无依据**。请勿将这些数值用作代码或其他文档的依据。
> 实际数值请以本仓库代码（`muse dash test/`）、实测日志、[MD2_TAG_RETARGET_MAP.zh-CN.md](../muse-dash-2/MD2_TAG_RETARGET_MAP.zh-CN.md) 的 6.7.0 对照表以及 [CHECKLIST.zh-CN.md](../guides/CHECKLIST.zh-CN.md) 为准。
> 这些文档与实际已确认事实不符之处，已在各文档内通过“订正”标注进行了修正。

## 📌 为什么会有这些文档
`Decompiled/` 文件夹内的 IL2CPP Interop C# 文件是由 MelonLoader Interop 生成器创建的桩代码（dummy stub），主要执行方法的方法体为空或直接 `throw new NullReferenceException()`。因此在早期，为了摸清模组触及游戏内部的哪些位置，曾将 **“这个方法大概会做这样的事”写成伪代码**。按现在的标准，请不要将其视为“游戏实际就是这样运行”的依据，而仅作为**理清阅读顺序的草图**来使用。

---

## 🗂 文档列表与映射表

| 文档文件 | 性质 | 目标原版类 | 文档中实际包含的方法 |
| :--- | :--- | :--- | :--- |
| [StageBattleComponent_Reconstruction.zh-CN.md](./StageBattleComponent_Reconstruction.zh-CN.md) | ⚠️ 推测 | `Il2CppFormulaBase.StageBattleComponent` | `LoadMusicData()`、`InitData()`、`Load()`、`Pause()`、`Resume()`、`Exit()`（`End`/`Release`/`GameRestart` 仅提及名称） |
| [GameMusicScene_Reconstruction.zh-CN.md](./GameMusicScene_Reconstruction.zh-CN.md) | ⚠️ 推测 | `Il2CppGameLogic.GameMusicScene` | `Init()`、`PreLoadEnemy()`、`Run()`、`OnPause()`、`OnUnPause()` |
| [DBStageInfo_Reconstruction.zh-CN.md](./DBStageInfo_Reconstruction.zh-CN.md) | ⚠️ 推测 | `Il2CppAssets.Scripts.Database.DBStageInfo` | `SetRuntimeMusicData()`、`GetMusicInfoFromConfig()`、`GetStageInfoByUidAndDiff()` |
| [NoteController_Reconstruction.zh-CN.md](./NoteController_Reconstruction.zh-CN.md) | ⚠️ 推测 | `Il2CppGameLogic.NoteController` | `OnHit()`、`OnMiss()`、`ChangeHealthValue.OnHpDeduct()` |
| [SaveDataManager_Reconstruction.zh-CN.md](./SaveDataManager_Reconstruction.zh-CN.md) | ⚠️ 推测（模组净化逻辑说明以实际代码为准） | `Il2CppAssets.Scripts.PeroTools.Nice.Datas.DataManager`（模组实际 Hook 的目标） | `Save()`、`Load()`，以及模组的 `CleanIDataList()`/`CleanStringList()` |
| [CollabExpiration_Reconstruction.zh-CN.md](./CollabExpiration_Reconstruction.zh-CN.md) | ✅ **实测** | `DBConfigDlcUIExtension`、`TimeLimitedItemManager`、`PeroServerTime` | `Deserialize()`、`IsItemInTime()`、`GetServerTime()`/`ResetToLocal()` — 包含联动到期日实测结果 |

---

## 🔬 逆向追溯核心手法 (Methodology)

1. **把握 Harmony Prefix/Postfix 增量差异**：
   - 分析 `Prefix` 中的参数（含 `ref`）修改以及 `__result` 返回点。
   - 分析 `Postfix` 中对象的 `__instance` 字段状态变更（State Mutation）。
2. **时间–Tick 运算公式反推**：
   - 还原 `time = tick * 240.0 / bpm` 与累积增量 Tick `time = time + (deltaTick * 240.0 / bpm)`、按音符区分的 `dt`（飞行时间）以及 `showTick` 运算流程。
3. **Il2Cpp System Collection 包装逆向分析**：
   - 反向追溯 `Il2CppSystem.Collections.Generic.List<MusicData>` 的处理方式及对象反射字段。
