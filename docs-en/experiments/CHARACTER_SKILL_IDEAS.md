[한국어](../../docs/experiments/CHARACTER_SKILL_IDEAS.md) · [English](CHARACTER_SKILL_IDEAS.md) · [日本語](../../docs-ja/experiments/CHARACTER_SKILL_IDEAS.md) · [简体中文](../../docs-zh-CN/experiments/CHARACTER_SKILL_IDEAS.md)

> This is a translation of the Korean document.

# Character & Elfin Skill Mod Ideas (Shelved)

Notes from experimenting with enabling and modifying the judgment skills of Bad Girl Rin, Rabot-233, and Yume regardless of character/elfin equipment.
We implemented and tested them in-game, then **reverted them without merging into `main`** (2026-10-25). Use this document and the branches below as the starting point if revisiting later.

- Measured: 2026-10-25, Game 6.7.0
- Basis: Cpp2IL ISIL dumps (method bodies), `cpp2il_out` field offsets, `Latest.log` measurements
- Code: Both branches are unpushed **local branches**:
  - `feature/skill-counter-999` — Rin/Rabot counts 999, Rabot MISS→PERFECT, icon counter text (`SkillCounterPatch.cs`, `SkillCounterBadge.cs`)
  - `feature/yume-gear-smash` — Yume gear smash + count as pass (`YumeGearSmashPatch.cs`)

---

## 1. Ideas

| Idea | Status | Branch |
| --- | --- | --- |
| Bad Girl Rin GREAT→PERFECT count 5 → 999, without equipping | Verified working in-game | `feature/skill-counter-999` |
| Rabot-233 MISS→GREAT count 5 → 999, without equipping | Verified working in-game (requires effect preload workaround) | `feature/skill-counter-999` |
| Upgrade Rabot-saved notes to PERFECT instead of GREAT | Trigger confirmed in-game via logs | `feature/skill-counter-999` |
| Show remaining count number on top-left skill icon | Numbers visible in-game | `feature/skill-counter-999` |
| Yume gear smash without equipping, counting smashed gears as Pass instead of MISS | Smash & 1-time handling verified; **result screen totals unverified** | `feature/yume-gear-smash` |

---

## 2. Bad Girl Rin / Rabot-233

### 2.1 Counts & Trigger Site

- Remaining counts for both skills are fields on `BattleProperty` (singleton): `greatToPerfect` @`0x28`, `missToGreat` @`0x2C` (`maxHp` @`0x10`).
- Vanilla `RampageSkill.Apply` (`Character_1`) simply sets `maxHp=250`, `greatToPerfect=5`, and `RabbotSkill.Apply` sets `missToGreat=5`.
- The trigger sites check **only the remaining count**—there is no check for whether the character/elfin is equipped:
  - `SkillManager.RampageSkill(ref byte result, ref bool isElfinSkill, MusicData md)` ← called from `GameTouchPlay.TouchResult`.
    Condition: `!isElfinSkill && result == 3(Great) && greatToPerfect > 0` → count `-1`, `result = 4`, `Battle/OnGreat2Perfect`.
    Inside `TouchResult`, this block only executes for note types 1, 4, and 5 (Monster/Hide/Boss). Long notes (3) are excluded by design.
  - `SkillManager.RobotSkill(int index)` ← called from `GameMissPlay.SkillMiss`. Condition: `missToGreat > 0`, excluding long notes, mashers, Wisadel fever, etc.
    On pass: count `-1`, calls `GameTouchPlay.TouchResult(idx, 3, …, isElfinSkill: true)`, fires `Battle/OnMiss2Great`.
- Only those two `Apply` methods and two trigger sites write these values, and `StageBattleComponent.InitGame` calls `SkillManager.Apply` **after** creating a fresh `BattleProperty`. Therefore overwriting them to `999` in a `SkillManager.Apply` Postfix applies to both official and custom songs.
- `RampageSkill.Apply`/`RabbotSkill.Apply` are virtual, so we did not patch them directly (IL2CPP virtual patch trap in the checklist).

### 2.2 NRE When Rabot Is Not Equipped (Measured)

- In the initial implementation, every miss threw `During invoking native->managed trampoline … SkillManager.RobotSkill` NRE, and the MISS remained a MISS.
- Cause: **Before** altering the judgment, `RobotSkill` moves the transform returned by `AttackEffectManager.InvokeElfinEffect()`.
  `m_ElfinEffect` (@`0xE0`) is populated by `InitAttackSkillFx` with `EffectManager.Preload("elfin_carrot_robot_fx_skill", 3, -1)` **only when the equipped elfin is Rabot (index 3)**.
- Solution (in branch): Preload the same effect in `InitAttackSkillFx` Postfix, plug it into `m_ElfinEffect` only in `RobotSkill` Prefix, and reset to `null` in Finalizer. Because `m_ElfinEffect` is also read during pause/combo/fail handling, it was not kept permanently populated.
- On Rin's side, `SkillManager.SetEffectLocate` checks for null if `InvokeRoleEffect()` returns null, so there is no issue.

### 2.3 Rabot MISS → PERFECT

- Intercepted only `TouchResult(…, isElfinSkill: true)` calls originating from inside `RobotSkill` and changed `resultCode` `3 → 4`.
  Sets a flag during `RobotSkill` execution and clears it in Finalizer. Judgment display, combo, and score totals all follow this value.

### 2.4 Top-Left Icon Counter Text

- Icons sit under `UI_2D/Standard/PnlBattle/PnlBattleUI/PnlBattleOthers/Score/SkillIconGrid` and turn on via `Battle/OnGreat2Perfect` / `OnMiss2Great`.
- **The game UI has no numeric text field for drawing remaining counts.** There was not a single number `Text` inside the grid (one-off UI diagnostic); like Blood Heir's `m_ImgCarrotRobotSkill_Img5`, the `"5"` appears baked into the sprite artwork.
- The branch created a `HwaSkillCount` `Text` child under each icon to display the remaining count, and the numbers rendered in-game.

---

## 3. Yume (Gears)

### 3.1 Vanilla Behavior — Recorded as MISS, Not GREAT

- Yume is `GCSkill` (`Character_15`). `Apply` sets `BattleProperty.isGcCharacter` (@`0x12B`) = `true`, `maxHp` = `250`.
  `isGcCharacter` is read in **only one place**: `GameMissPlay.MissCube`.
- `GameMusic.TimerStepTrigger(decimal ts)` loops through judgment time slots (`TimeNodeOrder`, `[rbx+16]`=idx, `[rbx+18]`=result, `[rbx+28]`=isLast):
  - If slot result is `3` (collision window), note result is still `0`, and character is on the same lane → calls `MissCube(idx, tick)`.
  - If `MissCube` returns `true` → `SkillManager.YumeSkill(idx)` (sets `note_destroy` on note, moves character to `pc` bone, `sfx_block`) and skips the score path.
  - If slot is `isLast` and result is not `1` → normal pass path: `TaskStageTarget.AddScore` → `SetPlayResult(idx, 4)` → `AddBlock`.
- Yume's branch in `MissCube`: `noteType == 2 (Block) && isGcCharacter && m_MissHardTime <= 0` → `SetPlayResult(idx, 1 = Miss)` + achievement counter `3001` → returns `true` (if `m_MissHardTime > 0`, returns `false` with no damage).
- That means **gears smashed by Yume count as MISS (`1`) and do not increase score or gears-passed count**—only HP loss is prevented.

### 3.2 Branch Implementation

- `SkillManager.Apply` Postfix: `isGcCharacter = true` (leaves HP unchanged).
- `MissCube` Prefix: if gear + flag, skips original; under the same condition (`m_MissHardTime <= 0`), calls `YumeSkill` directly and returns `false` → normal pass path records the clear; skips achievement counter (`3001`).
- Measured issue: Because a single gear spans multiple slots, `MissCube` fired on every slot during the collision window, smashing the same gear 3+ times per frame.
  Vanilla stops this by recording Miss on the first slot. Fixed by tracking smashed `idx` per round so `YumeSkill` runs only once per `idx` (verified in-game).
- **Unverified**: Whether smashed gears stay free of MISS on the result screen and increase accuracy / gears-passed count identically to dodged gears.
  The test play ended ~18 seconds after battle start, so no result screen log was captured.

---

## 4. When Resuming Later

1. Rebase the branch onto `main` and build.
2. For Yume, play a chart containing gears **all the way to the result screen** to verify MISS count and accuracy (the Star Trace custom chart has 0 gears).
3. On official charts, altered judgments remain in your records. For the same reason as Force Perfect, play offline.
