[한국어](../../docs/experiments/HOLD_BAR_LENGTH_DT.md) · [English](HOLD_BAR_LENGTH_DT.md) · [日本語](../../docs-ja/experiments/HOLD_BAR_LENGTH_DT.md) · [简体中文](../../docs-zh-CN/experiments/HOLD_BAR_LENGTH_DT.md)

> This is a translation of the Korean document.

# Hold Bar Length and `dt` (Solved)

Documents the issue where tails of Speed 2 & 3 holds passed the judgment line earlier than the judgment time, and the exact hold `dt` values confirmed as the fix.
**`dt` values for all note families have been verified in-game (finalized 2026-10-25, Section 1). Speed 3 for normal notes is `1.18`, not the initially used `1.08` (Section 5).**

- Survey & verification date: 2026-10-24, Game 6.7.0, Mod v0.11.0
- Mod code was not modified; the mod uses WAV `_dt` verbatim ([NOTE_SPEED_DT.md](NOTE_SPEED_DT.md)).
- First spotted at: Star Trace (`hwa\Star Trace\hwa2.bms`, BPM 175), measure 100 = 137.1429s.
  An air hold tail (Speed 3) and ground hold head (Speed 3) were on the exact same beat, yet the ground head appeared to arrive later than the tail.

---

## 1. Per-Family Note `dt` (Finalized 2026-10-25)

Values to write in `_dt` of chart WAV filenames:

| Note Family | Speed 1 (Slow) | Speed 2 (Normal) | Speed 3 (Fast) | In-Game Verification Status |
| --- | --- | --- | --- | --- |
| Normal / Trap / Music Note / Up·Down | 1.48 | 1.28 | **1.18** | In-game verified (exact values confirmed) |
| Hold | 1.47 | **1.26** | **1.10** | In-game verified (0ms tail render error) |
| Boss Projectile | 0.8 | **0.76** | **0.6** | In-game verified (exact values confirmed) |
| Fixed Events: Scene Toggle (`0004yy`) / Boss Action (`0101xx`) | 0 | 0 | 0 | Speed-independent |

Render baselines differ by family, so even at the same speed tier the values differ (Speed 3: Normal `1.18`, Hold `1.10`, Boss Projectile `0.6`).

## 2. Cause: Analogy

A hold is a **train**: the head is the locomotive, the bar is the passenger cars, and the tail is the last car.

- The locomotive (head) departs at `showTick = tick − dt` and runs so it reaches the station (judgment line) in **exactly `dt` seconds**.
  Writing a smaller `dt` makes it run faster so it still arrives on time—so the head arrives on time regardless of what `dt` you write.
- However, the game determines passenger-car length (hold bar length) from a **fixed timetable per speed tier**. For a Speed 3 train, it assumes the trip takes `1.10` seconds and attaches cars sized for that speed.
- If you write `_dt1.07` on a Speed 3 hold, the train runs 2.7% faster than the timetable while the cars stay built for `1.10`s (too short for the faster speed).
  Therefore **the last car (tail) passes the station ahead of schedule.** The longer the hold, the earlier the tail crosses.
- The fix is running the train on timetable—i.e., **matching hold `_dt` to the bar's fixed time**.

At Star Trace measure 100, the ground head on the adjacent track arrived on schedule alongside the early air tail, making it look like "the ground head arrived late."

## 3. Measurements (2026-10-24, Star Trace with Hold `_dt1.07`)

Recorded the head object position and the x-range of the attached bar sprite (`0402_air_renderer`, end cap `s00_press_end`) as notes passed judgment time. Judgment line x is `−3.86`, and the bar moves rigidly with the head. The tail note object itself sits fixed at `(0,0)` and does not reflect where the tail renders.

| Hold | Length (s) | Actual Travel Speed | Speed Assumed by Bar | Tail Arrival − Judgment Time |
| --- | --- | --- | --- | --- |
| #6 & #8 Speed 1 (Air & Ground, `_dt1.47`) | 2.74 | 9.435 u/s | 9.457 u/s | +0.006s |
| #10 Speed 3 Air (`_dt1.07`) | 1.37 | 12.963 u/s | 12.606 u/s | **−0.038s** |
| #11 Speed 3 Ground (`_dt1.07`) | 1.03 | 12.963 u/s | 12.606 u/s | −0.028s |
| #12 Speed 3 Air (`_dt1.07`) | 0.51 | 12.963 u/s | 12.606 u/s | −0.014s |

- Actual travel speed = distance traveled by head ÷ elapsed time (head tick → tail tick)
- Speed assumed by bar = bar length at head tick ÷ hold duration
- Converting via spawn-to-judgment distance (~13.87): travel is `13.87 ÷ 12.963` = **1.070s (= `_dt`)**, whereas the bar assumes `13.87 ÷ 12.606` = **1.100s**.
- Why nudging the ground head earlier by one 32nd step (0.0429s) looked aligned: the #10 tail arrived 0.038s early, and the 32nd-note grid was the closest match.

## 4. Resolution (In-Game Verified 2026-10-24)

| Speed | Hold `_dt` | Bar Reference (Frames / 30) | Verification |
| --- | --- | --- | --- |
| 1 | 1.47 | 44 frames = 1.4667s | Measurement error +0.006s |
| 2 | **1.26** | 38 frames = 1.2667s | A/B tested 1.33 → 1.30 → 1.24 → 1.28 → 1.26 in-game; at 1.26, tail aligned with next on-beat head |
| 3 | **1.10** | 33 frames = 1.100s | Tail arrived at judgment time with 0ms error |

## 5. Normal Note Family (Confirmed 2026-10-25)

Normal / Trap / Music Note / Up·Down were confirmed in-game as **1.48 / 1.28 / 1.18**.

- Initially we used `1.48 / 1.28 / 1.08`, subtracting `0.20s` per tier. Speeds 1 and 2 matched cleanly, and **only Speed 3 changed** (via `1.16` to `1.18` on 2026-10-25). Thus the `-0.20s per step` rule breaks at Speed 3.
- Unlike holds, normal notes do not move their object transform—they fly via Spine bone animations (measured body x velocity = `0`), so they couldn't be measured by object position like holds. Values were determined by placing them next to verified on-beat notes and matching visually in-game.

## 6. Ruled-Out Hypotheses

| Candidate | Finding |
| --- | --- |
| Difference in `dt` between the two notes | Both air tail and ground head had identical `dt = 1.07` and `showTick = 136.07` |
| Late tail spawning | Both tail and head spawned on the exact same frame (`136.066`) per `SpineActionController.OnControllerStart` |
| Removing the old "unify dual pair `dt` to larger value" logic (`0913189`) | That logic only applied to normal note pairs and never touched holds |
| v0.11.0 spawn delay compensation (`NoteAnimationSyncPatch`) | Holds don't pass through `PlayByKey("in")`, so that patch doesn't run on them |
| Body spacing & tail tick rule | Identical to official song (`48-4`): 0.1s body spacing, tail tick = head + duration, `showTick = tick − dt` |
| Same-tick multi-lane handling | At 169.54s (#12) with no ground note present, the tail still arrived early by the exact same ratio |
| One lane shifted globally | Every hold head hit the exact same x (`−3.86`) at judgment time regardless of lane or speed |

Fields linking holds (`longPressPTick`, `endIndex`, `longPressNum`) are filled differently by vanilla vs. the mod (vanilla heads have `0` / all heads have the same value / `0`). We didn't uncover their exact purpose, and they had no bearing on this bug.

## 7. Attempted and Reverted

- **Pairing hold heads/tails as dual notes (`isDouble`/`doubleIdx`).** Every pair threw an NRE inside `BaseEnemyObjectController.OnControllerAttacked` (13 spots in Star Trace). Only normal notes (`type 1`) should be paired.

Related: [NOTE_SPEED_DT.md](NOTE_SPEED_DT.md) (UID speed digit, entrance animations)
