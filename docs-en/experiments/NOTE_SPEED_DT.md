[한국어](../../docs/experiments/NOTE_SPEED_DT.md) · [English](NOTE_SPEED_DT.md) · [日本語](../../docs-ja/experiments/NOTE_SPEED_DT.md) · [简体中文](../../docs-zh-CN/experiments/NOTE_SPEED_DT.md)

> This is a translation of the Korean document.

# Measured dt by Note Speed

This is a measurement log of how `dt` is determined for each note speed (slow / normal / fast) in official songs.
`dt` is the time it takes from when a note appears on screen until it reaches the judgment line, determining `showTick = tick - dt`.

- Measurement date: 2026-10-23, Game 6.7.0
- Measured songs: OBLIVION - ESTi (official, mixes speeds 1, 2, 3), neon (custom, speed 1 only)
- Tool: `NoteSpeedProbe` on the `feature/note-speed-probe` branch
  (`EnableNoteSpeedProbe = true` in `MelonPreferences.cfg`). Logs are `[NoteSpeedProbe]` lines.

---

## 1. Conclusions

1. **Speed is encoded in the last two digits (`yy`) of the uid.** `yy` encodes lane, motion, and speed all at once.

   | `yy` | Lane · Motion | Speed |
   | --- | --- | --- |
   | `01` `02` `03` | Ground Normal | 1 · 2 · 3 |
   | `04` `05` `06` | Air Normal | 1 · 2 · 3 |
   | `07` `08` `09` | Ground Up | 1 · 2 · 3 |
   | `10` `11` `12` | Air Up | 1 · 2 · 3 |
   | `13` `14` `15` | Ground Down | 1 · 2 · 3 |
   | `16` `17` `18` | Air Down | 1 · 2 · 3 |

   In short, `speed = (yy - 1) % 3 + 1`, `lane/motion = (yy - 1) / 3`.
   The `speed` field in the logs (`NoteConfigData.speed`) matched this rule on every line.

2. **`dt` is the length of the Spine entrance animation played by that uid.** The trailing number in the animation name is
   the frame count at 30fps, and `dt = frame count / 30` matches accurately on every line
   (`in_nor_44` → 44/30 = 1.467, `in_nor_38` → 1.267, `in_up_26` → 0.867, `in_21` → 0.7, `in_18` → 0.6).
   The actual elapsed time from note appearance to judgment line (`lead`) also matched `dt` within 10ms.

3. **Therefore, changing only `dt` breaks rendering.** Because the animation is selected by uid (`yy`), feeding
   a speed 2 `dt` to a speed 1 uid cuts off a 1.467s animation at 1.267s. To change speed,
   **you must change `yy` of the uid AND match `dt` to that animation's duration.**

## 2. Measurement Table

| `xx` (Note Family) | Lane · Motion | Speed | Animation | dt |
| --- | --- | --- | --- | --- |
| `10`–`14`, `03`, etc. Normal | Normal (Ground/Air) | 1 | `in_nor_44` | 1.467 |
| 〃 | Normal (Ground/Air) | 2 | `in_nor_38` | 1.267 |
| `10`–`12` | Up (Ground/Air) | 2 | `in_up_26` | 0.867 |
| `10`–`12` | Down (Ground/Air) | 2 | `in_down_26` | 0.867 |
| `15` | Ground/Air | 2 | `in_21` | 0.7 |
| `15` | Ground | 3 | `in_18` | 0.6 |
| `07` `08` (Boss projectile) | Ground/Air | 2 | `in_boss_2_20` | 0.667 |
| `09` (Boss gear) | 〃 | 2 | `boss_2_nor_20` | 0.667 |
| `0003` Music Note | Ground/Air | 1 / 2 | `in_road` / `in_air` | 1.467 / 1.267 |

The music note's entrance animation (`in_road` 0.5s, `in_air` 0s) is unrelated to flight time, yet `dt` still followed the same `yy` rule.

## 3. Mod Integration (2026-10-23)

Reads the uid speed digit via `UidCode.Speed` / `UidCode.MotionGroup` (`DBStageInfoExperimentChart.Schema.cs`) and
adjusts the following for speed 2 and 3 notes. **Speed 1 notes (all existing charts) behave identically to before.**
In the editor, write the WAV name's uid ending as `02`/`03` (ground normal), `05`/`06` (air normal), etc., and write `_dt` using the values in Section 4.

| Item | Behavior on Speed 2 · 3 Notes | Rationale |
| --- | --- | --- |
| Prefab name suffix | Uses speed digit (`011002` → `011002_road_nor_2`). Previously always `_1` | In the game asset list, each uid has only one prefab whose suffix is the speed (`021405_air_nor_2` exists, `021405_air_nor_1` does not). Testing with `_1` made notes invisible |
| Up · Down detection | By `yy` group (`08` is also Up). Previously only `07/10/13/16` | Table 1 |
| `noteData.speed` | Uses speed digit. Previously kept the cloned source (speed 1) value | Official notes always match the uid speed digit |
| dt | **Not compensated.** Uses `_dt` from the WAV name verbatim. If `_dt` is omitted, defaults to speed 1 (same as before) | Write Section 4 values directly in the chart |
| Ground · Air detection (`ResolveBmsPathway`) | Odd `yy` groups (Air Normal · Up · Down) are Air. Previously only `04/10/16` were Air, so `021405` became Ground → nonexistent prefab `021405_road_nor_2` → invisible note | Only `021405_air_nor_2` exists in the game catalog |
| Boss projectile detection (`IsBossProjectileUid`) | All speeds (`01`–`06`) on ground/air normal lanes for `xx=06`–`08`. Previously only `01/04` | Prevents speed 2/3 projectiles used alongside boss actions from being misclassified as boss events |

**Simultaneous hits (Double, Ground + Air on the same beat)**: Only pairs them (`isDouble` / `doubleIdx`, the character's double-hit animation) and
keeps each note's own `dt`. Previously both were unified to the larger `dt` (a temporary workaround), which caused the faster note in a mixed-speed pair to receive the slower note's `dt` and desync from its entrance animation; this was removed on 2026-10-23 (`ApplyBmsDoubleState`).
For mixed-speed double-hit combinations, see Section 5. The mod does not adjust combinations automatically.

### UIDs Without Speed

UIDs where `yy` must not be interpreted as speed are filtered out by `UidCode.HasLaneSpeedYy`.

- **Scene switch note `0004yy`**: `yy` is the target scene number (`000412` = scene 12).
- **Boss enter / exit / action `xx=01`**: `yy` is the action number (`010107` = ranged attack 1 start).

### In-Game Verification Log

To test without editing WAV files, we temporarily tested with a switch that rewrote speed 1 note uid endings to 2/3 at injection time
(`ForceCustomNoteSpeed` in `MelonPreferences`). Once verified, the switch was removed from both code and config
(preserved in commit history `6e086c4` ~ `f6976af`).

1. **Speed 2** (09:42, custom song): Notes sped up and rendering did not break.
2. **Scene switch broke**: In the same run, the switch turned `000401` into `000402`, changing a scene 1 switch into scene 2
   (log: `sceneInfo=02, activeRenderZz=07`). Fixed by adding the "UIDs without speed" rule above.
3. **Speed 3** (09:46 MARENOIA): Speedup confirmed. However, the switch intentionally skipped holds and `_boss` projectiles,
   and projectiles fired without a boss were not recognized as projectiles and received normal-note `dt`.
4. **Speed 3, including holds & projectiles** (09:50–09:57, MARENOIA · 꺾어 · 연애의 조건): Holds (`xx=02`), projectiles, and boss gears
   all changed speed. User concluded speed manipulation works.
   - For projectiles with boss actions attached, we looked up `boss_action` for the rewritten uid in the official note table (`NoteDataMananger.GetNoteByUid`),
     and across all three plays there were 0 cases where it changed (no official row, or identical action). Boss actions appear safe to leave independent of speed.
5. **Speed 2 notes written directly via WAV** (16:02~, Star Trace): `021405` (big note 2, air, speed 2) was initially invisible.
   Because ground/air detection only knew speed 1 numbers (`04/10/16`), it was classified as ground and searched for the nonexistent `021405_road_nor_2`.
   After fixing detection to use `yy` groups and making `dt` follow WAV `_dt`, proper output was confirmed with `_dt1.18`.
6. **Prefab suffix `_1` test** (16:22~): Testing `_1` on speed 2 and 3 made `021405` disappear again.
   The suffix must pair with speed (reverted to `_2`).

All per-speed `dt` values were finalized by the user in custom charts (Section 4). The hardcoded per-speed `dt` table, estimated values, and
fallback rule for WAVs missing `_dt` were removed from the mod on 2026-10-23. All note family `dt` values were finalized in-game on 2026-10-25 (Section 4).

## 4. dt by Speed (User-Confirmed, 2026-10-23 · Speed 3 Revised 2026-10-25)

These are the `dt` values confirmed by the user on custom charts for normal notes (Normal / Trap / Music Note / Up·Down). Write these values into `_dt` of the chart's WAV names.

| Speed | Normal Note dt | Reference: Official Song Animation |
| --- | --- | --- |
| 1 | 1.48 | `in_nor_44` (44/30 = 1.467) |
| 2 | 1.28 | `in_nor_38` (38/30 = 1.267) |
| 3 | **1.18** | — |

- Initially `1.08` (stepping down by `0.2` per speed) was tried for speed 3, then confirmed as `1.16` in-game on 2026-10-25, and revised the same day to **1.18**. Speed 3 does not follow the `0.2` step.
- Initially speed 2 was measured across `1.38–1.18` and speed 3 across `1.28–0.98`. Those ranges are now the **allowed range** a charter may choose instead of the recommended value (2026-10-25).
  Setting `dt를 권장 표로 고치기 = 활성화` in `info.txt` ("Fix dt to recommended table = enabled") makes the mod overwrite with the recommended values ([DT_RECOMMENDED_TABLE.md](../guides/DT_RECOMMENDED_TABLE.md)).
- **Holds have different dt: 1.47 / 1.26 / 1.10** (in-game verified 2026-10-24). Because the game draws hold bar length using a fixed speed-tier duration (44 / 38 / 33 frames), if a hold's `_dt` differs from that value, its tail drifts out of sync. The final per-family table (including boss projectiles 0.8 / 0.76 / 0.6 and fixed events 0) is in Section 1 of [HOLD_BAR_LENGTH_DT.md](HOLD_BAR_LENGTH_DT.md).
- `dt` alone does not determine speed. Speed is set via uid `yy` (Section 1), and `dt` is written to match that speed.

## 5. Boss Projectiles · Boss Gear Hints

### Observed in Official Songs (OBLIVION, Speed 2)

| uid | Type | Prefab | Animation | dt |
| --- | --- | --- | --- | --- |
| `090702` / `090705` | Projectile `xx=07` Ground/Air | `090702_road_nor_2` / `090705_air_nor_2` | `in_boss_2_20` | 0.667 |
| `090802` / `090805` | Projectile `xx=08` Ground/Air | `090802_road_nor_2` / `090805_air_nor_2` | `in_boss_2_20` | 0.667 |
| `090908` / `090911` | Boss gear `xx=09` Ground/Air | `090908_road_2_nor_2` / `090911_air_2_nor_2` | `boss_2_nor_20` | 0.667 |

- Projectiles follow the same rule as normal notes: `yy` speed digit → prefab suffix → animation name number (20 frames) → `dt` (`20/30`).
- `boss_2` in the animation name likely indicates the projectile family (ranged attack 2), and the trailing number `20` is the frame count.
- **`yy` `07`–`12` on boss gear `xx=09` is not Up/Down, but a different variant.** The prefab gets an extra `_2_`
  (`road_2_nor_2`). Starting v0.18.4, the mod's automatic prefab generator (`BmsPrefabNames`) produces this name (unverified in-game).
- Current charts use `_dt0.8` in WAV names for speed 1 projectiles. When `_dt` is omitted in the WAV, the mod's default is `0.7`.

### Caveats When Authoring Speed 2 · 3 Projectiles in WAV

- **Automatic boss-action mapping looks up speed 2 and 3 projectiles using speed 1 numbers.** Because `BmsWavParser`'s `XxyyProjectileAction` table
  only had speed 1 entries like `0601` → `boss_far_atk_1_R`, `0604` → `boss_far_atk_1_L`, `0701`·`0704`·`0801`·`0804` → `boss_far_atk_2`,
  initially attaching `_boss` to a speed 2/3 projectile like `020702_…_boss.wav` left the boss action blank so **only the projectile flew in while the boss stood still** (2026-10-23, Star Trace). Now `SpeedOneProjectileXxyy` maps `yy` `02·03 → 01`, `05·06 → 04` before lookup. Writing the action name directly in the WAV name (`boss_far_atk_1_r` / `boss_far_atk_1_l` / `boss_far_atk_2`) takes priority over the table.
- **Boss gear `xx=09` has `0902`·`0903` (→ `boss_far_atk_1_R`) and `0906` (→ `boss_far_atk_1_L`) in the mapping table.**
  By Section 1's rules, `0902`/`0903` are ground speed 2/3 and `0906` is air speed 3. This indicates boss gear speed 2/3 uids were already being paired with actions.
- Projectile and boss gear `dt` also uses WAV `_dt` verbatim; the mod does not adjust it by speed.
  Boss projectile `dt` was confirmed in-game as **0.8 / 0.76 / 0.6** (speed 1 / 2 / 3) (2026-10-24, [HOLD_BAR_LENGTH_DT.md](HOLD_BAR_LENGTH_DT.md) Section 1).
  **However, scene 5 projectiles 2 and 3 (`0507yy`·`0508yy`) are 1.07 / 1.03 / 0.83.** Their flight animation is `in_boss_2_31` / `28` / `24`,
  which is 7–8 frames longer than other scenes (`23` / `20` / `17`). With `0.8`, the judgment arrives about 0.27s earlier than the note (2026-11-11; per-scene table in
  [DT_RECOMMENDED_TABLE.md](../guides/DT_RECOMMENDED_TABLE.md) Section 1). Initially a custom note skin (`0508`) was suspected,
  but the skin matched the original down to the keyframes, and even the original note exhibits the same offset.
- Boss actions themselves (`xx=01`: enter, exit, ranged start/end) have no speed. They are empty triggers with `dt=0` and `showTick=tick`, so changing speed requires touching nothing ([BOSS_EXPERIMENTS.md](BOSS_EXPERIMENTS.md)).

### Creating Simultaneous Hits with a Normal Note and a Boss Projectile (User-Confirmed)

To place a normal note and a boss projectile on the same beat as a simultaneous hit (double), pair their two speeds in reverse as follows:

| Normal Note | Boss Projectile |
| --- | --- |
| Speed 1 | Speed 3 |
| Speed 3 | Speed 1 |

The mod does not adjust this combination automatically. Pick the uid speed digits like this directly in your chart.
Each note in the simultaneous pair uses its own WAV `_dt` (Section 3).

Related: [GHOST_NOTE_ALPHA_HOLD.md](GHOST_NOTE_ALPHA_HOLD.md) (observation that `in_nor_44` is the only animation played during flight),
[BOSS_EXPERIMENTS.md](BOSS_EXPERIMENTS.md) (boss action triggers · projectile speed 1 rule)
