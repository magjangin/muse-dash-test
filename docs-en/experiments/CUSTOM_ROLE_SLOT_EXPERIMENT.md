[한국어](../../docs/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [English](CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [日本語](../../docs-ja/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [简体中文](../../docs-zh-CN/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md)

> This is a translation of the Korean document.

# Custom Character Slot & Composite Skill Experiment Log (2026-11-14)

An experiment adding a custom character slot cloned from an existing character (Bassist Rin `Bassist`) into `PnlRole` (character selection screen), combining `999` HP + `999`-count `GREAT/MISS → PERFECT` counter badges + Yume's gear-smashing skill, and verifying in-game behavior.  
After in-game verification, mod code was reverted to the pre-experiment state, and the structures and caveats discovered during the test are preserved in this document.

## 1. Purpose

- Verify whether cloning `DBConfigCharacter` / `DBConfigLocalCharacter` / `PnlRole` safely inserts a new character slot and works end-to-end through unlock, selection, and battle entry
- Verify whether binding 3 effects exclusively to the cloned slot works simultaneously without conflict:
  1. Max HP `999` (`BattleProperty.maxHp = 999`)
  2. `GREAT → PERFECT` ×999, `MISS → PERFECT` ×999 (`SkillCounterPatch`) and top-left `SkillIconGrid` badge display (`SkillCounterBadge`)
  3. Yume gear smashing (`YumeGearSmashPatch`)

## 2. Experiment Setup (Branch `feature/custom-role-slot-experiment`)

- **Character Slot Cloning (`CustomRoleSlotExperiment.cs`)**
  - Cloned Bassist Rin (`Bassist`) from `DBConfigCharacter.m_Items` and appended as `ClonedRoleIndex = 37`, `ClonedRoleOrder = 38`
  - Injected localized row `[실험] 기타 린 (복제)` into `DBConfigLocalCharacter.m_Items[37]`
  - Expanded `PnlRoleSkinContainer.m_SelectedSkinIndexs` length and unlocked in `RefreshButtonState` (`BtnApply.ButtonState.Apply` / `InUse`, `hasGotCharacter = true`)
  - Applied `maxHp = 999` on `BattleProperty` initialization whenever `IsClonedRoleActive()` is true
- **999 Counters & Top-Left Badges (`SkillCounterPatch.cs`, `SkillCounterBadge.cs`)**
  - Set `BattleProperty.greatToPerfect = 999`, `missToGreat = 999`, and decremented / converted to `PERFECT` in `Il2CppGameLogic.GameTouchPlay.TouchResult`
  - Found `SkillIconGrid` via `Object.FindObjectOfType<SkillIconGridShowControl>()` and kept `ImgRampageSkill` and `ImgCarrotRobotSkill` active
- **Yume Gear Smashing (`YumeGearSmashPatch.cs`)**
  - Under `IsClonedRoleActive()`, set `isGcCharacter = true`, bypassed `MissCube` blocking, and applied `YumeSkill` effect + normal pass score

## 3. Measured Results & Key Findings

- **Slot Cloning & Battle Entry**: `[실험] 기타 린 (복제)` displayed, unlocked, and selected normally in `PnlRole`, and spawned `rock_girl_battle(Clone)` in-game with bottom HP bar showing `999/999`.
- **IL2CPP / Binding Caveats**:
  - `ButtonState` is a nested type of `BtnApply` (`BtnApply.ButtonState`).
  - The Harmony target for `GameTouchPlay` is `Il2CppGameLogic.GameTouchPlay.TouchResult`, not `GameBindings.GameTouchPlay`.
- **Top-Left Skill Badge (`SkillIconGrid`) Findings**:
  - `SkillIconGridShowControl.Awake()` (ISIL verified) only hides `SkillIconGrid` when `selectedElfinIndex == 9`, yet individual icons (`ImgRampageSkill`, `ImgCarrotRobotSkill`) are disabled again (`active=False`) during `PnlBattle` initialization. If you cache `shownGreat`/`shownMiss` on frame 1 and return early, the icons stay hidden—so keeping `icon.gameObject.SetActive(true)` must be decoupled from count changes.
  - The default `"1"` indicator at the bottom of the icon is not baked into the main sprite, but comes from **`Img1`–`Img5` child objects** (`ChangeGreat1`, `ChangeMiss1`). Therefore there is no need to cover it with a background box: hide `Img1`–`Img5` via `SetActive(false)` and place the `999` text at `Img1`'s `RectTransform` position for a clean fit with the game UI.
  - Because the HUD signature font (`LuckiestGuy-Regular_150_115`) is cached on the first note judgment (`VictoryDataCache.PremiumFont`), the badge updater must re-check and apply the font afterward so it doesn't stay `Arial`.
- **Initialization Timing**: Launching straight into a song right after startup without opening `PnlRole` skipped `EnsureClonedRoleInjected`, leaving `ClonedRoleIndex = -1` and entering battle as original Bassist Rin. For a production feature, hook injection into startup / DB load as well.

## 4. Cleanup Status

- Experiment code was reverted, restoring `main` to its pre-experiment state.
- Temporary experiment branches (`feature/custom-role-slot-experiment`, `feature/skill-counter-999`, `feature/yume-gear-smash`) were deleted.
