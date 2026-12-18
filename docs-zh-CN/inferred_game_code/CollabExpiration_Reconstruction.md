[한국어](../../docs/inferred_game_code/CollabExpiration_Reconstruction.md) · [English](../../docs-en/inferred_game_code/CollabExpiration_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/CollabExpiration_Reconstruction.md) · [简体中文](CollabExpiration_Reconstruction.md)

> 本文档为韩语原版的翻译。

# 联动（IP）DLC 到期日判定逻辑 Reconstruction

本文档从客户端代码与数据中实际查明 *Muse Dash* 的联动（IP）DLC/曲包何时到期，并反向追溯该判定所使用的“当前”时间来自何处。以下内容并非猜测，而是实际运行游戏并通过 Harmony 日志**实测**得到的结果。

---

## 1. 联动到期日的存储位置：`DlcUIExtensionInfo.dlcEndTime`

- `Il2CppAssets.Scripts.Database.DBConfigDlcUIExtension` 在游戏启动时对内置 JSON 调用 `Deserialize(string)`，填充 `List<DlcUIExtensionInfo>`（`list`/`m_Items`）。
- 每个 `DlcUIExtensionInfo` 条目包含 `jsonIndex`（int，联动标识符）和 `dlcEndTime`（DateTime，到期时间）。其余字段（`dlcCountdownPosition`、`dlcCountDownTxtPadding`、`dlcCountDownBaseImg` 等）为倒计时 UI 的显示位置/样式配置值。
- 查询通过 `DBConfigDlcUIExtension.GetDlcUIExtensionByJsonIndex(int jsonIndex)` 完成。

**重要限制**：`DlcUIExtensionInfo` 并不是“所有联动到期日的仓库”，而是**仅在“当前需要弹出倒计时 UI 的联动”中登记的表**。在 `AlbumJsonIndexDefine` 定义的 47 个名称中，实际在此表中有条目的只有 11 个（`djmax`、`wacca`、`arcaea`、`cytus` 等大多数条目本身就不存在——推测是没有期限限制、很早以前就已清理，或通过其他路径管理）。

## 2. jsonIndex → 名称映射：`AlbumJsonIndexDefine`

`Il2CppPeroPeroGames.GlobalDefines.AlbumJsonIndexDefine`（struct）用带有名称的 `public static int` 字段定义了联动/专辑的 `jsonIndex` 值，例如 `cytus`、`djmax`、`ark_nights`。因为 `DlcUIExtensionInfo.jsonIndex` 里只有数字，所以必须用反射（`GetProperties(BindingFlags.Public | BindingFlags.Static)`）遍历该 struct 构建 `jsonIndex -> 名称` 反向映射，才能得到人类可读的名称。

## 3. “当前”时间的来源：`PeroServerTime`

`Il2CppAssets.Scripts.Common.PeroServerTime`（单例）管理用于到期判定的基准时间。

- `GetServerTime(Action<DateTime> callback, Action<long,string> failCallback, bool force)` / `RequireTime(...)` —— 实际向服务器发送网络请求获取服务器时间（UTC）。看得出是为了防止通过修改 PC 本地时钟欺骗倒计时而设计的。
- `serverUtcTime` / `nowLocalServerTime` —— 用一次获取到的服务器时间加上之后经过的时间（`Stopwatch`）近似推算“当前”。
- **`ResetToLocal()`** —— 获取服务器时间失败时回退到本地 PC 时钟的节点。**在根本无法向服务器发起请求的离线环境下，很有可能会走这条路径，此时到期判定的基准就可能变成 PC 系统时钟。**（离线状态下是否实际调用了 `ResetToLocal` 尚未实测——如需确认，请在此处重新加上 Hook。）

> ⚠️ 注意：`PeroServerTime.serverUtcTime`/`nowLocalServerTime` getter 的实际返回值类型是 `Il2CppSystem.DateTime`（而不是 `System.DateTime`），已确认若在 Harmony 中用 `ref System.DateTime __result` 去 Hook，会导致**原生崩溃**（没有任何异常日志直接中断）。Hook 这两个 getter 时，务必用 `ref Il2CppSystem.DateTime __result` 对齐类型。

## 4. 实际到期判定函数：`TimeLimitedItemManager`

`Il2CppAssets.Scripts.GameCore.Managers.TimeLimitedItemManager`（static）最终判定“该条目是否仍在有效期内”。

- **`IsItemInTime(string itemType, int itemIndex, bool needServerTime = false)`** → `bool` —— 核心判定函数。内部使用 `PeroServerTime`（private static `serverTime` 属性）。
- `CheckItemArgsInTime(TimeLimitedItemArgs, bool needServerTime)` —— 实际日期比较逻辑（private）。
- `TimeoutItemFiliter(string itemType, List<int> itemIndexs)` —— 从列表中过滤掉已过期条目的过滤器。
- `GetTimeOutItemArgs(List<TimeLimitedItemArgs> container)` —— 仅提取已过期的条目。
- 判定依据数据为 `Il2CppAssets.Scripts.Structs.TimeLimitedItemArgs`（`itemType`、`itemIndex`、`startTime`、`endTime`、`useOnSaleMaxVersion`）。

**实测到的 `itemType` 值**（在游戏加载至主界面期间观察）：`loading`、`welcome`、`character`、`elfin`。`collab`/`dlc` 系列的 `itemType` 看起来**只有在直接打开 DLC/商店面板时才会被调用**，本次调查未进入该界面因而未能实测。但也确实抓到了一个已过期的实例：`itemType=welcome, itemIndex=38 -> False`。

---

## 5. 实测结果：联动到期日完整列表（测量日期 2026-08-03）

> 本表是 **2026-08-03 时点的快照**。“状态”栏以当天为基准，与现在不同（例如 `neon_abyss` 的到期日 2026-08-17 已经过去）。如需最新数值，请打开 `LogLevel = "Verbose"` 后重新查看 `CollabEndTimeDumpPatches` 的日志（因是 Verbose 专用补丁，默认日志级别下不会安装 Hook）。

`DlcUIExtensionInfo` 中实际有条目的 11 项（按 jsonIndex 升序）：

| jsonIndex | 名称 (AlbumJsonIndexDefine) | dlcEndTime | 状态（以 2026-08-03 为准） |
| :--- | :--- | :--- | :--- |
| 60 | ark_nights | 2026-01-26 15:59:00 | 已到期 |
| 61 | maimai_dx_limited_time_suite | 2026-01-31 15:00:00 | 已到期 |
| 66 | neon_abyss | 2026-08-17 15:59:00 | **约 2 周后到期** |
| 67 | miku_in_museland | 2024-09-27 15:59:00 | 已到期 |
| 71 | rin_len_s_mirrorland | 2024-09-27 15:59:00 | 已到期 |
| 75 | chunithm_class_muse | 2027-05-22 15:00:00 | 还有很久 |
| 82 | md_level_tactical_training_blu_ray | 2025-12-27 15:59:00 | 已到期 |
| 83 | ark_nights_2 | 2026-01-26 15:59:00 | 已到期 |
| 85 | fool_day_2025 | 0001-01-01（未设置） | 永久（无到期日） |
| 94 | （在 AlbumJsonIndexDefine 中未匹配到名称） | 0001-01-01（未设置） | 永久（无到期日） |
| 96 | love_horse | 0001-01-01（未设置） | 永久（无到期日） |

在 `AlbumJsonIndexDefine` 中有名称但完全没有 `DlcUIExtensionInfo` 条目的项（共 47 个中的其余项，仅举部分示例）：`djmax`（49）、`wacca`（46）、`arcaea`（48）、`cytus`（34）、`TouhouBag`（43），以及除 `ark_nights`/`ark_nights_2` 之外的大多数活动/曲包类条目。负的 `jsonIndex`（`collab`=-40、`vip`=-30、`muse_plus`=-10、`week_free`=-2、`unlock_all`=-1、`no_found`=-100）似乎是分类常量，而非单个联动。

---

## 6. 判定流程摘要（推测）

```
DBConfigDlcUIExtension.Deserialize(json)
    -> 加载 List<DlcUIExtensionInfo>（jsonIndex, dlcEndTime, UI 显示设置）

（玩家进入 DLC/商店界面或尝试访问内容）
    -> TimeLimitedItemManager.IsItemInTime("collab" 等, jsonIndex, needServerTime=true)
        -> CheckItemArgsInTime(TimeLimitedItemArgs{ itemType, itemIndex, startTime, endTime }, needServerTime)
            -> 将 PeroServerTime.nowLocalServerTime（或 serverUtcTime）与 endTime 比较
                -> 通过 PeroServerTime.RequireTime() 请求服务器时间
                    -> 失败时回退至 ResetToLocal() -> 可能使用 PC 本地时钟
        -> 返回 false 时，禁用该联动内容/购买按钮或从列表中排除（TimeoutItemFiliter）
```

---

## 7. 排除出调查范围的内容

在同一次调查会话中，我们也查看过“幽灵（Hide=4）音符淡出的逻辑”，但出于以下原因**放弃了这个方向**（当时的代码已回滚/删除；之后用另一种方法解决了，详见 [GHOST_NOTE_ALPHA_HOLD.md](../experiments/GHOST_NOTE_ALPHA_HOLD.md)）：
- `BaseEnemyObjectController.OnUpdate()`、`SpineActionController.SetAlpha(float)` 实际上都是不会被调用的死路径。
- 推测透明度淡出被作为曲线直接烘焙在了 Spine 动画剪辑本身中，因此仅靠 Hook C# 方法找不到介入点。
- 强制固定 `skeleton.A`（Update/LateUpdate 两边都试过）也没有效果。

---

## 8. 参考：相关诊断补丁

- [CollabEndTimeDumpPatches.cs](../../muse%20dash%20test/Patches/Diagnostics/CollabEndTimeDumpPatches.cs) —— 在 `DBConfigDlcUIExtension.Deserialize` Postfix 中将上面第 5 节的表格原样转储到日志（含名称匹配及 `AlbumJsonIndexDefine` 全量反查）。仅在 `LogLevel = "Verbose"` 时激活的诊断专用补丁，启动时会留下约 50 行日志。
