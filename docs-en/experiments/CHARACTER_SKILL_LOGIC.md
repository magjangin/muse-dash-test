[한국어](../../docs/experiments/CHARACTER_SKILL_LOGIC.md) · [English](CHARACTER_SKILL_LOGIC.md) · [日本語](../../docs-ja/experiments/CHARACTER_SKILL_LOGIC.md) · [简体中文](../../docs-zh-CN/experiments/CHARACTER_SKILL_LOGIC.md)

> This is a translation of the Korean document.

# Character & Elfin Skill Logic Map (6.7.0)

A reference table mapping what each character and elfin skill alters inside the game. Use this as a starting point when modifying skills or diagnosing skill-related issues in custom songs.

- Survey date: 2026-10-25, Game 6.7.0 (IL2CPP)
- Method: Read the bodies of `Assets/Scripts/GameCore/Skill/*Skill.Apply()` via Cpp2IL ISIL and matched written field offsets against `BattleProperty` in `cpp2il_out` (`ilspycmd -t Assets.Scripts.GameCore.Managers.BattleProperty`). The HP drain path was confirmed by decompiling `GameMusic.TimerStepTrigger` in REA (Ghidra).
- **Static analysis.** There is no direct mapping between UID (`Character_N`/`Elfin_N`) and in-game character names in code, so names are noted only where confirmed in-game.

---

## 1. Architecture

```
StageBattleComponent.InitGame()            ← Battle start (after song selection completes)
  └ SkillManager.Apply()
      └ SkillManager.ApplyRoleSkill(roleIdx) → <Character>Skill.Apply(), <Elfin>Skill.Apply()
            └ Writes fields on Singleton<BattleProperty>.instance
During battle: GameMusic.TimerStepTrigger, GameTouchPlay.TouchResult, TimeNodeOrderFactory.RangeFixed, etc.
               read BattleProperty values and SkillManager.<Character>_... methods to produce effects.
```

- Most `Apply` methods **only write numbers**. Skills with activation conditions (charge counts, note-specific reactions) live in per-character methods on `SkillManager` (e.g., `RampageSkill` (Bad Girl Rin GREAT→PERFECT), `PirateRin_*`, `MikuSkill_*`, `RinLenSkill_*`, `WisadelSkill_*`, `BloodHeirSkill_*`, `SkillRacerRin_*`).
- To change a skill value from a mod, **modifying `BattleProperty` fields in that skill's `Apply` Postfix** is the narrowest hook site. Because `Apply` is called again on every battle, values do not leak into subsequent plays. However, **this mod has decided not to alter character skills** (decision made 2026-10-25; see Section 3).

## 2. Values Written per Skill's `Apply`

Values are immediate constants from ISIL; `float` values were decoded from hex.

### Characters

| UID | Class | Values Set by `Apply` | Notes |
| --- | --- | --- | --- |
| Character_0 | RockSkill | `maxHp 300` | |
| Character_1 | RampageSkill | `maxHp 250`, `greatToPerfect 5` | Bad Girl Rin (verified in-game, [CHARACTER_SKILL_IDEAS.md](CHARACTER_SKILL_IDEAS.md)). Actual conversion happens in `SkillManager.RampageSkill` inside `TouchResult` |
| Character_2 | SleepSkill | `maxHp 200`, calls `DBSkill.SetAutoPlay` | Autoplay family |
| Character_3 | BunnySkill | `maxHp 200`, `heartNoteRate`/`musicNoteRate`/`hideNoteRate`/`blockNoteRate` `3.0` | |
| Character_4 | PilotSkill | `maxHp 250`, `isFeverGod` | |
| Character_5 | IdolSkill | `maxHp 200`, `expRate` (value in register, unconfirmed) | |
| Character_6 | ZombieSkill | `maxHp 250`, `hasGodChance`, `godTimeCount 1` | |
| Character_7 | JokerSkill | `maxHp 200`, `comboRate 0.7` | |
| Character_8 | ViolinSkill | `maxHp 250`, `missComboMax 100` | |
| Character_9 | MaidSkill | `maxHp 250`, `hpSkillCount 1`, `hpRevive 100`, `reviveRate 2.5`, `skillMissHardTime 2.0` | Revive family |
| Character_10 | MagicSkill | `maxHp 200`, `maxFever 100` | |
| **Character_11** | **EvilSkill** | **`maxHp 200`, `hpChangedPerTime −0.1`, `scoreExtraRate 1.25`** | **Only skill with continuous HP drain over time.** Presumed Little Devil Marija (name not verified in-game) |
| Character_12 | BlackSkill | `maxHp 250`, `hitRangeAddValue +0.01`, `blockRG −0.03`, `isCloseOptimize` | Judgment window expansion; added before `TimeNodeOrderFactory.RangeFixed` builds slots |
| Character_13 | SantaRinSkill | `maxHp 250` | |
| Character_14 | JKSkill | `maxHp 250`, `isCatchAvailable`, `scoreCoefficient 0.8` | |
| Character_15 | GCSkill | `maxHp 250`, `isGcCharacter` | |
| Character_16 | NekoSkill | `maxHp 250` | |
| Character_17 | WorkerSkill | `maxHp 250` | |
| Character_18 | ReimuSkill | `maxHp 250`, `maxFever 120`, `blockRG −0.03`, `isCloseOptimize`, `jumpAndFloat` | |
| Character_19 | ClearSkill | `maxHp 250` | |
| Character_20 | SisterSkill | `maxHp 250` | Note handling in `SkillManager.SisterSkill` (called during chart loading) |
| Character_21 | MarisaSkill | `maxHp 200`, `heartNoteRate`/`musicNoteRate` `3.0`, `jumpAndFloat` | |
| Character_22 | AmiyaSkill | `maxHp 250` | `SkillManager.AmiyaSkillG2P` (`TouchResult`) |
| Character_23 | OlaSkill | `maxHp 250`, `isFeverGod` | |
| Character_24 | TaoistSkill | `maxHp 200`, `feverScoreRate 1.3` | |
| Character_25 | MikuSkill | `maxHp 250` | Judgment inversion family `SkillManager.MikuSkill_*` |
| Character_26 | RinLenSkill | `maxHp 250` | `SkillManager.RinLenSkill_*` |
| Character_29 | WisadelSkill | `maxHp 250` | `SkillManager.WisadelSkill_*` |
| Character_34 | HorseSkill | `maxHp 250`, `missComboMax 100` | |
| Character_35 | SpectreSkill | `maxHp 250` | |
| Character_36 | ThiefSkill | `maxHp 200`, applies another character's skill via `ApplyRoleSkill` | Calls the stolen skill's `Apply` directly |

### Elfins

| UID | Class | Values Set by `Apply` |
| --- | --- | --- |
| Elfin_0 | MioSirSkill | `feverTime 7.0` |
| Elfin_1 | AngelSkill | `hurtReduce 6` |
| Elfin_2 | ThanatosSkill | `isBloodMissHardTime`, `missHardTime` (value unconfirmed) |
| Elfin_3 | RabbotSkill | `missToGreat 5` |
| Elfin_4 | FanRobotSkill | `reviveDeadline 50` |
| Elfin_5 | MagicGirlSkill | `feverScoreRate 1.2` |
| Elfin_6 | DragonGirlSkill | `bossAttackScoreRate 1.3` |
| Elfin_7 | LilithSkill | `perfectScoreExtra 1.05`, conditional `perfectHpRevive 2` & `musicNoteAddHp 2` |
| Elfin_8 | RhythmSkill | Initializes rhythm states such as `isRhythmElfin` |
| Elfin_10 | NeonEggSkill | Initializes Neon Egg state |
| Elfin_11 | BetaDogSkill | `expRate` (value unconfirmed) |

## 3. Little Devil Marija HP Drain (Verified)

`GameMusic.TimerStepTrigger(decimal ts)` (RVA `0x4977B0`) executes the following on every 0.01-second tick:

```
if (BattleProperty.isHpChangable && BattleProperty.hpChangedPerTime != 0 && !StageBattleComponent.isDead)
    if (ts % hpChangedPerTime == 0)
        BattleRoleAttributeComponent.instance.AddHp((int)(hpChangedPerTime / Math.Abs(hpChangedPerTime)));
```

- `EvilSkill` sets `hpChangedPerTime = −0.1`, draining **1 HP every 0.1 seconds** (10 HP/sec) out of `maxHp = 200`—emptying in 20 seconds without healing.
- `isHpChangable` is turned on when `TimerStepTrigger` processes the first note and turned off when the battle ends. It is also toggled in hold animations (`PlayLongPressAnimator`) and sandbags (`MultHitEnemyController.OnControllerAttacked`/`InvokeHitEnd`), though we haven't checked the exact turn-off point there.
- **Added then removed option**: We built a feature reading `어린 악마 마리쟈 체력 감소 속도` (0–100) from `config.txt` to stretch the interval to `0.1 × 100 / value` seconds in an `EvilSkill.Apply` Postfix (commit `6f22de5`), then removed it before in-game verification per the decision "do not touch characters." If needed again, refer to that commit. The interval must be a multiple of the game time step (`0.01`s) for the modulo check to hit `0`, and `hpChangedPerTime = 0` skips draining entirely.
