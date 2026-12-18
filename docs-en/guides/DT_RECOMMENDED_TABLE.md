[한국어](../../docs/guides/DT_RECOMMENDED_TABLE.md) · [English](DT_RECOMMENDED_TABLE.md) · [日本語](../../docs-ja/guides/DT_RECOMMENDED_TABLE.md) · [简体中文](../../docs-zh-CN/guides/DT_RECOMMENDED_TABLE.md)

> This is a translation of the Korean document.

# Recommended Note `dt` Table and Charter Tolerance Range

This document provides the **recommended table** of `_dt` values written in chart WAV filenames and the **tolerance range** within which charters can adjust values around the recommended numbers.
It also explains how to automatically snap `dt` to the recommended table using a single line in `hwa info.txt`.

- Written: 2026-10-25, Game 6.7.0 (`info.txt` toggle verified in-game on 2026-10-25)
- Basis for values (in-game measurements): [HOLD_BAR_LENGTH_DT.md](../experiments/HOLD_BAR_LENGTH_DT.md) Section 1, [NOTE_SPEED_DT.md](../experiments/NOTE_SPEED_DT.md) Section 4
- Speed is determined by UID `yy`, not `dt` (`yy` 01/02/03 = default ground speed 1/2/3, 04/05/06 = default air ...).
  `dt` is chosen to match that speed.

---

## 1. Recommended Table (In-Game Verified Across All Families on 2026-10-25)

| Note Family | Speed 1 (Slow) | Speed 2 (Normal) | Speed 3 (Fast) | In-Game Verification Status |
| --- | --- | --- | --- | --- |
| Normal / Trap / Music Note / Up·Down | 1.48 | 1.28 | 1.18 | In-game verified (exact values confirmed) |
| Hold (Long Note) | 1.47 | 1.26 | 1.10 | In-game verified (0ms tail render error) |
| Boss Projectile | 0.8 | 0.76 | 0.6 | In-game verified (exact values confirmed) |
| **Scene 5** Boss Projectiles 2 & 3 (`0507yy`, `0508yy`) | **1.07** | **1.03** | **0.83** | Speed 1 verified in-game (2026-11-11, summertime); Speeds 2 & 3 calculated |
| Fixed Events: Scene Toggle (`0004yy`) / Boss Action (`0101xx`) | 0 | 0 | 0 | Speed-independent |

### Why Only Scene 5 Boss Projectiles 2 & 3 Have Different Values

Projectiles fly in on a flight animation corresponding to the UID speed slot, arriving at the judgment line on a specific frame. Inspecting projectile prefabs across all scene bundles (2026-11-11) showed that only Scene 5 Projectiles 2 & 3 are 7–8 frames longer:

| Scene | Projectile 1 (`xx06`) Speed 1 / 2 / 3 | Projectiles 2 & 3 (`xx07`·`xx08`) Speed 1 / 2 / 3 |
| --- | --- | --- |
| Scenes 1–4, 6–10, 12 | `in_boss_1_20` / `18` / `15` | `in_boss_2_23` / `20` / `17` |
| **Scene 5** | `in_boss_1_21` / `18` / `15` | **`in_boss_2_31` / `28` / `24`** |

(Scene 11's bundle does not contain these projectile prefabs.) Scene 5 values add this frame difference (1 frame = 1/30 sec) to the base table.
Using `0.8` directly causes **the judgment to arrive ~0.27s earlier than the visual note.** Scene 5 Projectile 1 differs by only 1 frame, so it uses the base table.
Both overwriting with the recommended table and out-of-range warnings follow these values (`BmsDtTable.Scene05ProjectileDt`).

## 2. Charter Tolerance Range

The recommended table lists exact reference values, not strict mandates. For the **Normal family**, charters may pick values within the ranges below:

| Speed | Recommended | Tolerance Range |
| --- | --- | --- |
| 1 | 1.48 | 1.48 (fixed, no range) |
| 2 | 1.28 | 1.18 – 1.38 |
| 3 | 1.18 | 0.98 – 1.28 |

- Ranges apply **only to the Normal family (Normal / Trap / Music Note / Up·Down)**.
- **For Holds, Boss Projectiles, and Fixed Events, use the exact recommended values.** For holds, the game draws the bar length for a fixed time per speed
  (44 / 38 / 33 frames), so if `_dt` differs from the recommended value, the tail drifts from the release judgment time
  ([HOLD_BAR_LENGTH_DT.md](../experiments/HOLD_BAR_LENGTH_DT.md) Section 2).

## 3. How to Configure It

A charter has two choices:

### ① Use the Recommended Table As-Is → One Line in `hwa info.txt`

```text
// Overwrites dt with the recommended table so notes behave properly.
dt를 권장 표로 고치기 = 활성화
```

- When enabled, the mod checks each note's family and UID speed, **ignores the WAV `_dt`, and overwrites it with the Section 1 recommended value.**
  Even if `_dt` is missing or wrong in the WAV filename, the recommended value is applied.
- Logs `[ExperimentChart.Dt] 'dt를 권장 표로 고치기' 활성화: 권장값으로 바꾼 노트 N개`.
- Any key containing `권장표` / `권장 dt` / `dt 보정` / `fix dt` / `recommended dt` is recognized.
  Values support `true`/`false`, `on`/`off`, `켜기`/`끄기`, `1`/`0`, in addition to `활성화`/`비활성화`.

### ② Adjust Numbers Manually → Omit the Line or Set `비활성화`

```text
dt를 권장 표로 고치기 = 비활성화
```

- In this mode, the mod **uses the WAV `_dt` as-is** (previous behavior).
- For **songs explicitly marked `비활성화` in `info.txt`**, values are left unchanged, and a preview log prints how many notes would have been corrected if the option were turned on (grouped up to 20 types; omitted if the line isn't present at all):

  ```text
  [ExperimentChart.Dt] 'dt를 권장 표로 고치기' 비활성화: 켰다면 보정됐을 노트 14개 / 전체 320개 (적용 안 함)
  [ExperimentChart.Dt] 보정 대상: uid=041102, 일반 속도 2: _dt1.3 → 권장 1.28 × 14개
  ```

- Also, if any WAV is outside the Section 2 tolerance range (whether the line is omitted or set to `비활성화`), a warning is logged when loading the song. Values are not altered:

  ```text
  [ExperimentChart.Dt] 권장 범위 밖 dt: uid=051002, 일반 속도 2, _dt1.45 (허용 1.18~1.38) × 12개
  [ExperimentChart.Dt] 권장 범위 밖 dt: uid=050203, 홀드 속도 3, _dt1.07 (허용 1.1) × 4개
  ```

  Identical `(uid, dt)` pairs are grouped into one line, and entries beyond 20 distinct kinds are omitted.

## 4. Notes Untouched by the Recommended Table

The notes below have no in-game verified reference values, so even with the option enabled they **keep the WAV `_dt` (or mod default)** and emit no range warnings:

| Note | Reason |
| --- | --- |
| Sandbag (`xx=04`) | No measured value |
| Boss Gear (`xx=09`) | Looked like 0.667 matching projectiles in official chart (OBLIVION, Speed 2), but unverified in-game |
| UIDs without a speed slot (`yy` outside `01`–`18`) | Speed cannot be determined |

Hearts (`0002yy`) and Ghosts (`xx=17`) are treated as part of the Normal family.

## 5. Code Locations

- Recommended table, tolerance ranges, family classification: `muse dash test/Bms/BmsDtTable.cs` (unit tests: `BmsDtTableTests`)
- `info.txt` key parsing: `HwaManifestLoader.ApplyManifestValue` → `HwaManifest.FixDtToRecommended`
- Application point: `ApplyDtTable` in `DBStageInfoExperimentChart.DtTable.cs` — immediately after constructing BMS note specs, before writing `dt` onto notes
