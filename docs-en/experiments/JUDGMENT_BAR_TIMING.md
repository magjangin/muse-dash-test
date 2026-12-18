[한국어](../../docs/experiments/JUDGMENT_BAR_TIMING.md) · [English](JUDGMENT_BAR_TIMING.md) · [日本語](../../docs-ja/experiments/JUDGMENT_BAR_TIMING.md) · [简体中文](../../docs-zh-CN/experiments/JUDGMENT_BAR_TIMING.md)

> This is a translation of the Korean document.

# Judgment Bar Offset Calculation Audit (REA)

Audit comparing the timing offset displayed by the judgment bar ([JudgmentBar.cs](../../muse%20dash%20test/Patches/Battle/Hud/JudgmentBar.cs)) against the offset the game actually uses for judgment, verified by decompiling game binaries with REA (Ghidra).

- Audit date: 2026-10-25, Game 6.7.0 (IL2CPP), Mod v0.11.0
- Method: Sliced target functions out of `GameAssembly.dll` via `rea-hwa/tools/pe_slice.py`, then ran REA `open_binary` (provider `ghidra`) → `procedure_pseudo_code`. Field offsets were checked via `ilspycmd -t` on `cpp2il_out`.
- **Static analysis only.** Items marked "verify" below should be confirmed via in-game logs. Mod code was not modified during this audit.

---

## 1. How the Game Judges Hits (Verified)

| Stage | Game Function | Behavior |
| --- | --- | --- |
| Reference clock | `GameGlobal.stopwatch` (`System.Diagnostics.Stopwatch`) | Actual elapsed time since song start |
| Song time | `StageBattleComponent.timeFromMusicStart` (RVA `0x1D77440`) | `stopwatch.ElapsedMilliseconds / 1000` (seconds, float) |
| Input time | `TouchScript.KeyHandler` (RVA `0x531CE0`) | Right where the key press is handled: `TouchScript.tickTime = timeFromMusicStart` |
| Slot lookup | `GameTouchPlay.TouchActionResult` (RVA `0x1E684A0`) → `StageBattleComponent.GetTimeNodeByTick(float)` (RVA `0x1D71C30`) | Converts `GameGlobal.gTouch.tickTime` to `(int)(tick * 1000)` ms key and looks up judgment slots in `m_TimeNodeOrders` |
| Judgment slots | `TimeNodeOrderFactory.CreateNoteTicks` → `TimeNodeOrder.CopyTimeNodeOrder` | Creates **1ms-spaced** slots before/after note time; if slot ms error exceeds that note's Perfect window, `result = Great(3)`, else `Prefect(4)` |
| Judgment window | `NoteConfigData.left/right_perfect_range`, `left/right_great_range` + `BattleProperty.hitRangeAddValue` (`TimeNodeOrderFactory.RangeFixed`) | Each **note has its own** window, and character skills can widen it (e.g., `BlackSkill` +0.01s) |
| Result dispatch | `GameTouchPlay.TouchResult(idx, resultCode, actionType, tno, ...)` | Passes the found slot's `result` as `resultCode` |

In other words, the actual error used by the game is **`tickTime − noteTime` (1ms granularity)**, and the judgment grade is chosen by comparing that error against **per-note windows**.

## 2. What the Judgment Bar Did

```csharp
float gap = (GameGlobal.gGameMusic.m_LastMusicTick / 1000f) - (float)tno.md.tick;   // TouchResult Postfix
// Color: |gap| <= 50ms gold, <= 130ms green, otherwise early (blue) / late (red)
```

- `GameMusic.m_LastMusicTick` is filled by `GameMusicFixTimerUpdate` (RVA `0x4956F0`) and `GameMusicTimerUpdate` (RVA `0x4957D0`) with `(float)StageBattleComponent.realTimeTick`, where `realTimeTick` (RVA `0x1D772A0`) is `stopwatch.ElapsedMilliseconds`.

## 3. Comparison Findings

| Item | Verdict | Details |
| --- | --- | --- |
| Clock | ✅ Identical | Both use `GameGlobal.stopwatch`; units (`ms → s`) also match. |
| Read timestamp | ⚠️ Different (verify) | The game captures `tickTime` **at the exact key-press moment**, while the judgment bar read `m_LastMusicTick` from **the last GameMusic timer update**. Within the same frame there's barely any difference, though depending on update order/cadence it could differ by up to one update interval. Exact magnitude requires in-game measurement. To match the exact value used for judgment, `GameGlobal.gTouch.tickTime − md.tick` is exact. |
| Slot resolution | ✅ Good | Game slots are spaced at 1ms, matching the judgment bar's ms readout precision. |
| Color thresholds (±50 / ±130ms) | ⚠️ May differ from game | The game has per-note Perfect/Great windows plus skill bonuses (`hitRangeAddValue`). Because the judgment bar used fixed thresholds, its color could disagree with actual judgment (e.g., green on a Black Marija Perfect). Per-note values weren't extracted statically; picking color from `resultCode` (or `tno.result`) matches actual grade cleanly. |
| Interaction with Force Perfect | ✅ Good | Because color is based on timing error, even when Force Perfect overwrites `resultCode`, the judgment bar still displays true timing (as intended). |
| Hold & Mash exclusion | ✅ Correct | For hold middles/tails and mashers, `OnControllerHit` invokes `TouchResult` on every slot while held (`LongPressController` ISIL), so filtering `isLongPressing`/`isLongPressEnd`/`isMuling` is right. Hold heads are recorded like normal taps. |
| Comment error | 📝 Code comment | The hook's `// Miss(0)` comment was wrong: `TaskResult` is `None=0, Miss=1, Cool=2, Great=3, Prefect=4`. The code only filtered `resultCode == 0` (`None`), and inputs with no slot never reach `TouchResult`. |

## 4. Conclusion

The offset **clock and units were accurate**, though two points could diverge from the game's actual judgment:

1. Timestamp read: using `GameGlobal.gTouch.tickTime` instead of `m_LastMusicTick` yields the exact value used by the game.
2. Color criteria: using `resultCode` instead of fixed ±50/±130ms reflects per-note windows and skill bonuses.

Both required code edits, so this audit only documented them; measuring the actual divergence of #1 (`m_LastMusicTick` vs `tickTime`) via logs helps prioritize.

---

## 5. Fixes Applied on 2026-11-29 (`fix/judgment-detection`)

Incorporated conclusions 1 & 2 above plus the `resultCode` filtering fix into `JudgmentBar.cs`:

- **Hit judgment filtering**: Changed from filtering only `resultCode == 0` to passing only true hit judgments (`Cool=2`, `Great=3`, `Prefect=4`), excluding `None=0`, `Miss=1`, `JumpOver=5`, and `Fever=6`.
- **Input timestamp correction**: Prefers `GameGlobal.gTouch.tickTime`, but to avoid picking up stale `tickTime` on paths that bypass `KeyHandler` (such as Autoplay), adopts it only when within `0.25s` of `m_LastMusicTick / 1000f`, otherwise falling back to `m_LastMusicTick / 1000f`.
- **Color & label criteria**: During normal play, follows `resultCode` (`Prefect` / `Great` / `Cool`) to reflect per-note windows and skill bonuses; only while Force Perfect (`ForcePerfect`) is active does it revert to fixed error thresholds (±50/±130ms) to show actual timing.
