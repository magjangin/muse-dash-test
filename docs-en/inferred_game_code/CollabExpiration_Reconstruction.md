[한국어](../../docs/inferred_game_code/CollabExpiration_Reconstruction.md) · [English](CollabExpiration_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/CollabExpiration_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/CollabExpiration_Reconstruction.md)

> This is a translation of the Korean document.

# Collaboration (IP) DLC Expiration Date Judgment Logic Reconstruction

This document traces in *Muse Dash*'s client code and data where collaboration (IP) DLC/music pack end dates are stored and where the "current" time used for that judgment comes from. The contents below are not guesses—they are **measured** results obtained by running the actual game with Harmony logging.

---

## 1. Where Collaboration End Dates Are Stored: `DlcUIExtensionInfo.dlcEndTime`

- At game startup, `Il2CppAssets.Scripts.Database.DBConfigDlcUIExtension` calls `Deserialize(string)` on embedded JSON to populate `List<DlcUIExtensionInfo>` (`list`/`m_Items`).
- Each `DlcUIExtensionInfo` entry has `jsonIndex` (int, collaboration identifier) and `dlcEndTime` (DateTime, expiration time). The remaining fields (`dlcCountdownPosition`, `dlcCountDownTxtPadding`, `dlcCountDownBaseImg`, etc.) are layout/style settings for the countdown UI.
- Lookups are performed via `DBConfigDlcUIExtension.GetDlcUIExtensionByJsonIndex(int jsonIndex)`.

**Important limitation**: `DlcUIExtensionInfo` is not a "store of expiration dates for every collaboration," but rather **a table registered only for collaborations that currently need to display a countdown UI**. Out of the 47 names defined in `AlbumJsonIndexDefine`, only 11 actually had entries in this table (`djmax`, `wacca`, `arcaea`, `cytus`, and many others had no entry at all—presumed to either have no time limit, have been cleaned up long ago, or be managed through another path).

## 2. jsonIndex → Name Mapping: `AlbumJsonIndexDefine`

`Il2CppPeroPeroGames.GlobalDefines.AlbumJsonIndexDefine` (struct) defines collaboration/album `jsonIndex` values using named `public static int` fields such as `cytus`, `djmax`, and `ark_nights`. Because `DlcUIExtensionInfo.jsonIndex` only holds numbers, you must scan this struct via reflection (`GetProperties(BindingFlags.Public | BindingFlags.Static)`) to build a `jsonIndex -> name` reverse map in order to get human-readable names.

## 3. Source of "Now": `PeroServerTime`

`Il2CppAssets.Scripts.Common.PeroServerTime` (singleton) manages the reference timestamp used for expiration checks.

- `GetServerTime(Action<DateTime> callback, Action<long,string> failCallback, bool force)` / `RequireTime(...)` — Actually sends a network request to the server to fetch server time (UTC). This appears designed to prevent bypassing countdowns by manipulating the PC's local clock.
- `serverUtcTime` / `nowLocalServerTime` — Approximates "now" using the server time fetched once plus elapsed time since then (`Stopwatch`).
- **`ResetToLocal()`** — Fallback point to the local PC clock when fetching server time fails. **In an offline environment where server requests cannot succeed at all, this path is likely taken, in which case the expiration check's reference may switch to the PC system clock.** (Whether `ResetToLocal` is actually called in an offline state has not yet been measured—if verification is needed, add a hook here again.)

> ⚠️ Caution: The actual return type of the `PeroServerTime.serverUtcTime`/`nowLocalServerTime` getters is `Il2CppSystem.DateTime` (not `System.DateTime`), and we confirmed that hooking them in Harmony with `ref System.DateTime __result` causes a **native crash** (abrupt termination with no exception log). When hooking these two getters, always match the type with `ref Il2CppSystem.DateTime __result`.

## 4. Actual Expiration Judgment Function: `TimeLimitedItemManager`

`Il2CppAssets.Scripts.GameCore.Managers.TimeLimitedItemManager` (static) makes the final decision on "is this item still within its valid period?"

- **`IsItemInTime(string itemType, int itemIndex, bool needServerTime = false)`** → `bool` — The core judgment function. Internally uses `PeroServerTime` (private static `serverTime` property).
- `CheckItemArgsInTime(TimeLimitedItemArgs, bool needServerTime)` — Actual date comparison logic (private).
- `TimeoutItemFiliter(string itemType, List<int> itemIndexs)` — Filter that strips expired items from a list.
- `GetTimeOutItemArgs(List<TimeLimitedItemArgs> container)` — Extracts only expired items.
- The backing judgment data is `Il2CppAssets.Scripts.Structs.TimeLimitedItemArgs` (`itemType`, `itemIndex`, `startTime`, `endTime`, `useOnSaleMaxVersion`).

**Observed `itemType` values** (monitored from game load through main screen): `loading`, `welcome`, `character`, `elfin`. The `collab`/`dlc` `itemType` values appear to be **called only when directly opening the DLC/shop panel**, which was not entered during this investigation and thus not measured. One actually expired case was also caught: `itemType=welcome, itemIndex=38 -> False`.

---

## 5. Measured Results: Full List of Collaboration End Dates (Measured 2026-08-03)

> This table is a **snapshot as of 2026-08-03**. The "Status" column reflects that date and differs from today (for example, `neon_abyss`'s end date of 2026-08-17 has already passed). If you need the latest values, turn on `LogLevel = "Verbose"` and check the `CollabEndTimeDumpPatches` log again (because it is a Verbose-only patch, its hook is not installed at the default log level).

The 11 entries that actually existed in `DlcUIExtensionInfo` (in ascending `jsonIndex` order):

| jsonIndex | Name (AlbumJsonIndexDefine) | dlcEndTime | Status (as of 2026-08-03) |
| :--- | :--- | :--- | :--- |
| 60 | ark_nights | 2026-01-26 15:59:00 | Already ended |
| 61 | maimai_dx_limited_time_suite | 2026-01-31 15:00:00 | Already ended |
| 66 | neon_abyss | 2026-08-17 15:59:00 | **Ends in ~2 weeks** |
| 67 | miku_in_museland | 2024-09-27 15:59:00 | Already ended |
| 71 | rin_len_s_mirrorland | 2024-09-27 15:59:00 | Already ended |
| 75 | chunithm_class_muse | 2027-05-22 15:00:00 | Still far ahead |
| 82 | md_level_tactical_training_blu_ray | 2025-12-27 15:59:00 | Already ended |
| 83 | ark_nights_2 | 2026-01-26 15:59:00 | Already ended |
| 85 | fool_day_2025 | 0001-01-01 (unset) | Permanent (no end date) |
| 94 | (No name match in AlbumJsonIndexDefine) | 0001-01-01 (unset) | Permanent (no end date) |
| 96 | love_horse | 0001-01-01 (unset) | Permanent (no end date) |

Entries that exist by name in `AlbumJsonIndexDefine` but have no `DlcUIExtensionInfo` entry at all (the rest of the 47 total, partial examples): `djmax` (49), `wacca` (46), `arcaea` (48), `cytus` (34), `TouhouBag` (43), and most event/pack entries other than `ark_nights`/`ark_nights_2`. Negative `jsonIndex` values (`collab`=-40, `vip`=-30, `muse_plus`=-10, `week_free`=-2, `unlock_all`=-1, `no_found`=-100) appear to be category constants rather than individual collaborations.

---

## 6. Judgment Flow Summary (Inferred)

```
DBConfigDlcUIExtension.Deserialize(json)
    -> Load List<DlcUIExtensionInfo> (jsonIndex, dlcEndTime, UI display settings)

(Player enters DLC/shop screen or attempts to access content)
    -> TimeLimitedItemManager.IsItemInTime("collab" etc., jsonIndex, needServerTime=true)
        -> CheckItemArgsInTime(TimeLimitedItemArgs{ itemType, itemIndex, startTime, endTime }, needServerTime)
            -> Compare PeroServerTime.nowLocalServerTime (or serverUtcTime) against endTime
                -> Request server time via PeroServerTime.RequireTime()
                    -> On failure, fallback to ResetToLocal() -> may use PC local clock
        -> On false return, disable that collab content/purchase button or exclude from list (TimeoutItemFiliter)
```

---

## 7. Excluded from Investigation Scope

During the same investigation session, we also looked into "the logic that fades out Ghost (Hide=4) notes," but **abandoned that direction** for the following reasons (the code from then was rolled back/deleted; later solved by another method, documented in [GHOST_NOTE_ALPHA_HOLD.md](../experiments/GHOST_NOTE_ALPHA_HOLD.md)):
- Both `BaseEnemyObjectController.OnUpdate()` and `SpineActionController.SetAlpha(float)` turned out to be dead paths not actually called.
- The alpha fade was suspected to be baked as curves into the Spine animation clips themselves, so no hook point could be found via C# method hooking alone.
- Forcing `skeleton.A` (tried in both `Update` and `LateUpdate`) had no effect either.

---

## 8. Reference: Related Diagnostic Patch

- [CollabEndTimeDumpPatches.cs](../../muse%20dash%20test/Patches/Diagnostics/CollabEndTimeDumpPatches.cs) — Dumps the table in §5 above directly to the log in a `DBConfigDlcUIExtension.Deserialize` Postfix (including name matching and full reverse lookup of `AlbumJsonIndexDefine`). A diagnostics-only patch that activates only when `LogLevel = "Verbose"`, leaving about 50 lines at startup.
