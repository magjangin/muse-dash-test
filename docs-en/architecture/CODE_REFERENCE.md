[한국어](../../docs/architecture/CODE_REFERENCE.md) · [English](CODE_REFERENCE.md) · [日本語](../../docs-ja/architecture/CODE_REFERENCE.md) · [简体中文](../../docs-zh-CN/architecture/CODE_REFERENCE.md)

> This is a translation of the Korean document.

# Per-File Code Reference

This document is a code reference summarizing the roles, key classes/methods, and interaction flows of each C# file in the `muse dash test` project.

---

## 1. Overall Project Architecture Flow

The mod starts when MelonLoader registers the `MainMod` instance in memory at game load time. It then intervenes in the runtime lifecycle of core game components via Harmony patches to manipulate and supplement data.

```mermaid
graph TD
    MelonLoader[MelonLoader Startup] --> MainMod[MainMod.OnInitializeMelon]
    MainMod --> HookStage[Hook DBStageInfo.SetRuntimeMusicData]
    HookStage --> NoteExp[Custom Chart / Note / Boss Injection]
    
    MainMod --> HookUI[UI & Stage Detection]
    HookUI --> CustomTag[CustomTagRegistry Virtual Album Injection]
    HookUI --> HpTextMod[HywStageManager HP Bar Text Styler]
    HookUI --> MobileUI[PnlInputMobilePatch Restore Mobile Input Settings]
    
    MainMod --> HookBattle[In-Game Battle Control]
    HookBattle --> AutoPlay[AutoPlayPatch AutoPlay Monitoring]
    HookBattle --> FeverCtrl[ChangeFeverValuePatch Selective Fever Block]
    HookBattle --> VideoPlay[HwaBattleMediaController Custom BGM/BGA Playback]
    HookBattle --> APMod[AllPerfectJudgePatch AP Judge & VictoryBannerPatch Dynamic Gold Banner]
    HookBattle --> TouchBridge[MouseTouchBridgePatches Mouse/Touch Battle Input Bridge]
```

---

## 2. Entry Point & Core Files

### 📂 [MainMod.cs](../../muse%20dash%20test/MainMod.cs)
The MelonLoader mod entry point class.
* **`OnInitializeMelon()`**: First executes `DeviceDetector.Detect()`, `ModConfig.Load()`, and `OfflineCustomSandbox.Initialize()` so patch classes' `Prepare()` methods can read hardware, config, offline sandbox, and log level; then installs patches via `PatchInstaller.ApplyAll` (not MelonLoader's automatic `PatchAll`, to avoid installing broken patches). Next, under `FeatureGuard` isolation, runs `PatchHealthCheck.Run`, `GameVersionCheck`, `HwaResourceManager` (preloading manifests/charts and watching the `hwa` folder), and skin/tag initialization.
* **`OnUpdate()`**: Every frame, runs tasks isolated by `FeatureGuard` — `config.txt` hot-reload check (`InputOverlay.LoadConfigIfNeeded`), battle sync (`HwaSyncManager`), battle stage detection and HP bar watermark re-application (`HywStageManager`, 0.1s interval), experiment stage updates, hit point installation, and in-battle F8 keysound diagnostic dump (`KeysoundProbe.PollMarkKey`). (Discord Presence is sent per event, not every frame.)
* **`OnGUI()`**: Draws the input overlay and judgment bar only during `Repaint` events in battle.
* **`OnSceneWasLoaded()`**: Logs scene loads, gives auto-disabled features a retry opportunity via `FeatureGuard.RearmAll()`, and resets input overlay, judgment bar, hit points, result screen cache, menu BGM cache, Discord state cache (`DiscordManagerDebugPatches.ResetCache`), note skin pointer cache and retired old skin assets (`NoteSkinInjector.ResetSceneCache`), `GameMusicScene_Run_Patch.ResetCache`, `HwaSyncManager.OnSceneChanged`, and offset UID caches.

### 📂 [Bms/BmsParser.cs](../../muse%20dash%20test/Bms/BmsParser.cs)
Parser module for interpreting and analyzing BMS (Be-Music Source) notes used in in-game charts. Decodes BMS format specifications to support song analysis.

### 📂 [Core/TextNormalizer.cs](../../muse%20dash%20test/Core/TextNormalizer.cs) [v0.12.1]
* Normalization utility that automatically fixes abnormal whitespace splits in English contractions caused by encoding corruption or typos in external BMS chart metadata (`#TITLE`, `#ARTIST`) or user-written `info.txt` (`you'   re`, `don ' t`, `it ’ s`, `I ` m`, etc.) back into standard contractions (`you're`, `don't`, `it's`, `I'm`).
* Equipped with a fast-path early exit guard for strings without apostrophes (`'`, `’`, `` ` ``, `´`) and uppercase contraction preservation (`DON'T`, `YOU'RE`) for safe, rapid text cleaning.

### 📂 [Core/FeatureGuard.cs](../../muse%20dash%20test/Core/FeatureGuard.cs) [NEW]
* Feature isolation utility preventing an exception in one feature from crashing the entire mod or MelonLoader lifecycle.
* **Log Throttling**: Prevents repeated logging of identical errors to control debug log bloat.
* **Circuit Breaker**: Automatically disables only a specific failing feature after repeated failures to prevent frame drops at the source, then rearms on scene transitions to give it another chance.

### 📂 [Core/DeviceDetector.cs](../../muse%20dash%20test/Core/DeviceDetector.cs) [v0.10.0]
* Module that automatically detects at startup whether the current environment is a UMPC (ROG Ally, Steam Deck, Legion Go, AYANEO, GPD, etc.) via hardware model name, GPU device name, and battery presence.
* Provides `IsUmpc`, `DetectedModel`, and `GpuName` properties as branching points for low-power/handheld optimizations.

### 📂 [Core/ModLogger.cs](../../muse%20dash%20test/Core/ModLogger.cs) [v0.10.0]
* Unified logger dynamically controlling log output according to log level (`Silent`, `Error`, `Warning`, `Info`, `Verbose`).
* In UMPC environments, lowers the default level to `Error` to prevent console/disk I/O stutter at the source, while `LogAlways()` bypasses filtering to guarantee essential startup banners.
* **Every log in the mod passes solely through this class.** Only code inside `ModLogger` calls `MelonLogger` directly.
* In v0.10.0 there was a `MelonLoggerInterceptor` globally intercepting `MelonLogger.Msg/Warning/Error` with Harmony Prefixes, but MelonLoader 0.7.3's HarmonyX threw an NRE on the **pure managed method** detour path (`ManagedMethodPatcher.DetourTo` → `ILHookExtensions.GetCurrentTarget`), aborting `PatchAll` for that entire class. IL2CPP target patches were unaffected because they go through Il2CppInterop's native path, so only this managed-method patch failed and **muting never took effect at all.** Thus the interceptor was removed and filtering returned to call sites.

### 📂 [Core/TouchInput.cs](../../muse%20dash%20test/Core/TouchInput.cs) [NEW]
* Single gateway for reading touchscreen contacts. **Reads from the new Input System's `Touchscreen.current.touches`.**
* **Why legacy `UnityEngine.Input` is not used**: The game runs Unity 2019.4, whose legacy Input cannot read touch digitizers on Windows standalone builds. Measured on ROG Ally: `touchSupported=True` yet `touchCount=0`. **Do not be fooled by that `True`.** The legacy path remains only as a fallback for other environments.
* **Contact identifier is slot index (0–9)**: The Input System's `touchId` increments monotonically toward infinity, making it unsuitable to pass to the game.
* **Mouse promotion blocking (`ShouldIgnoreMouse`)**: During touch, Windows also promotes the first finger to mouse input, so accepting both paths double-judges a single touch. Ignores mouse while contacts are active and for 0.25s immediately afterward. The grace period is necessary because promoted mouse events arrive a frame or two behind touch.
* Queries once per frame and returns the cached result thereafter.

### 📂 [Common/ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)
* Compile-time verified Harmony patch targets (`typeof(...)` + `nameof(...)`) live directly on each patch class, while shared reflection member lookup and read/write logic is centralized in `ModReflection`. (The old raw string collection `Core/GameBindings.cs` had no remaining callers and was deleted in v0.17.8.)

---

## 3. Battle Mechanics, Result Judgment & Control Patches (`Patches/`)

### 📂 [Battle/Judge/AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) [NEW]
Patch that determines All Perfect status and replaces the Full Combo banner on the result screen.

> Split across three files under the 600-line source file rule ([AGENTS.md](../../AGENTS.md)). Caching and `TaskStageTarget` hooks are in [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs), accuracy formulas in [AccuracyCalculator.cs](../../muse%20dash%20test/Patches/Battle/Judge/AccuracyCalculator.cs), and result banner presentation & record saving in [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs).
* **`VictoryDataCache`**: Static cache preserving in-game state (`TaskStageTarget`) and score font (`Font`) for reuse on the Victory screen.
  * **ALL PERFECT determination lives in one place: `VictoryDataCache.IsAllPerfect`** (v0.17.3). Victory banner, Full Combo SFX mute (`AllPerfectSound`), and custom record saving (`TrySaveCustomRecord`) all call this, and the formula resides in game-independent `AccuracyMath.IsAllPerfect` (unit-tested).
  * Judgment counts are read via reflection by `ReadJudgeCount`, returning `AccuracyMath.UnreadableJudgeCount` (-1) if unreadable. **Never fall back to 0** — if a game update renames members, every Full Combo would be misjudged as AP. Only `AccuracyMath.CountForRecord` converts -1 to 0 when writing records.
* **`TaskStageTarget_AddScore_Patch` (Prefix)**:
  * Hooks the runtime event (`TaskStageTarget.AddScore`) where scores update as notes are hit.
  * Automatically registers the active `TaskStageTarget` object reference into the static cache without blocking the execution thread.
  * Simultaneously scans and caches the game's main signature font `LuckiestGuy-Regular_150_115` from the battle HUD score component (`PnlBattle.instance.currentComps.scoreValue`) to pass to the result banner.
* **`TaskStageTarget_GetAccuracy_Patch`, `GetTrueAccuracy_Patch` & `GetTrueAccuracyNew_Patch` (Postfix)**:
  * Eliminates accuracy mismatches caused by using the original song's fixed denominator when playing custom charts. At chart load time, exhaustively scans normal notes (taps, hold heads, punching bags, etc.), gears, hearts, and blue musical notes to cache denominators, then substitutes running judgment totals (`Perfect`, `Great`, `JumpOver`, `EnergyCount`, `MusicCount`) into the formula to calculate true accuracy precisely (musical note count is `m_MusicCount`, not scoring `m_BluePoint`).
  * Logs original and overridden variable states (`[APMod.Debug.Accuracy]`, Verbose-only) on accuracy updates for analysis.
* **`TaskStageTarget_IsFullCombo_Patch` (Postfix)**:
  * Captures the `TaskStageTarget` instance at Full Combo check time to prevent loss.
* **`PnlVictory2dManager_OnShowVictory_Patch` (Postfix)**:
  * Intervenes right after song completion when the Full Combo text banner activates (`OnShowVictory`).
  * Checks via the cached `TaskStageTarget` reference whether **Great 0, Miss 0, Cool 0, Full Combo, and actual accuracy 100%** are all satisfied (`isAllPerfect`). (Calls to `IsFullCombo()` and `GetTrueAccuracyNew()` are isolated in `NoInlining` helpers.)
  * **On All Perfect**: Deactivates all default `"F-U-L-L C-O-M-B-O"` letter images, adds a new `"CustomAPText"` GameObject, and displays **"ALL PERFECT !"** in solid gold (`RGBA(1, 0.85, 0, 1)`) with black outline and shadow.
* **`EnableAPMod` switch**: `AddScore`/`IsFullCombo` hooks and the banner replacement in `OnShowVictory` are skipped when `ModConfig.EnableAPMod` is off. In contrast, accuracy overrides, caching `ActiveTarget` in `GetAccuracy`, and **marking stage end (`HywStageManager.MarkStageEnded`) & saving custom song records (`CustomRecordStore.SaveResult`)** at the top of `OnShowVictory` execute before the `EnableAPMod` gate and continue working even when the switch is off (battle BGM/BGA are not cut off at the victory banner, playing the song tail to the end like vanilla and stopping in `End`/`Exit`/`Release`).

### 📂 [Battle/Result/VictoryLongTitleFixPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryLongTitleFixPatch.cs) [NEW]
* **`PnlVictory_OnVictory_LongTitleFix_Patch`** (`Result/VictoryLongTitleFixPatch.cs`): Enables the parent container of scrolling text (`m_SimpleName`) in `LongSongNameController` on the result screen if it is disabled. Workaround for a vanilla asset bug in the `Djmax` result layout where `MaskPos` was saved inactive, hiding long titles (width > 484).
* **`ResultTitleProbe`** (`Diagnostics/ResultTitleProbe.cs`, observation-only, runs only in Verbose): Logs the text, active chain, and `m_PreWidth`/`m_LongBound` of active `SetSelectedMusicNameTxt` in one line 2.5s after `PnlVictory.OnVictory`.

### 📂 [Battle/Judge/AutoPlayPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AutoPlayPatch.cs)
* **`DBSkill_SetAutoPlay_Patch`**: Hooks `DBSkill.SetAutoPlay`, which controls skill autoplay. Forces `enable = true` when `config.txt` has `오토플레이=true`; when `false`, releases only the forced autoplay applied by Sleepwalker Girl Rin during stage-start skill application (`SkillManager.Apply` execution scope marked by `SkillManager_Apply_Patch`, same frame) so you can play manually (preserving mid-song `000501` / `84-0` gimmicks). On official quiz/auto-hit gimmick charts (`ChartGimmickOverrideState.IsActive`), bypasses `config.txt` and preserves the original `enable` value. When `ModConfig.EnableAutoPlay` is off, `Prepare()` skips installing the hook altogether.
* When suppressing Sleepwalker Girl Rin's forced auto, marks `SleepyZzzTint.OnAutoPlaySuppressed()` so the subsequently spawned character's zzz (`ParSleepySkill`) turns red ([Battle/Scene/SleepyZzzTintPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/SleepyZzzTintPatch.cs)).
* **`SkillManager_Apply_Patch`**: Marks the execution scope of `SkillManager.Apply` (applying character/Elfin skills at stage start) using `Time.frameCount` via Prefix/Postfix. `timeFromMusicStart` is a global stopwatch not reset until `PnlBattle.GameStart`, so it cannot be used to detect start (see Dead Ends). Decision rules are in `Core/AutoPlayRules.cs`.
* **`BattleHelper_isAutoSleepy_ManualPlay_Patch`**: `BattleHelper.isAutoSleepy` getter Postfix. Returns `false` if Sleepwalker Girl Rin's forced auto was suppressed in this run (`SkillManager_Apply_Patch.SuppressedThisBattle`, reset each run). Game call sites are 3 places: `GameMusic.BattleEnd` (if true, skips `UI/OnShowVictory` → no Full Combo / AP banner on result screen), `PnlVictory.SetScore` (hides New Best indicator), and `StageBattleComponent.Exit` (skips quest tally). Rules in `AutoPlayRules.ResolveIsAutoSleepy`.

### 📂 [Battle/Judge/ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs)
Promotes **hit notes' judgments** to Perfect when `config.txt` has `강제퍼펙트=true` (bypassed by `ChartGimmickOverrideState.IsActive` on official quiz/auto-hit gimmick charts, where pre-promoted judgment tables are immediately restored to vanilla in `Load` Postfix). Unrelated to AutoPlay (input automation)—note timing and input are still played by a human.
* **`StageBattleComponent_InitTimeNodeOrder_ForcePerfect_Patch` (Postfix)**: Iterates over the pre-baked time-axis judgment table (`StageBattleComponent.m_TimeNodeOrders`) at stage start, backs up `Great(3)`/`Cool(2)` slots into `TimeNodeOrderBackup`, and pre-promotes them to `Prefect(4)` (also immediately promotes the current table if enabled mid-battle, and restores backed-up originals immediately if disabled mid-battle). Does not touch `isPerfectNode`. The game uses that flag on hold tails as a "hold complete" signal, so turning it on everywhere ended holds early at the first slot of the tail window (2026-10-25).
* **`GameTouchPlay_TouchResult_ForcePerfect_Patch` (Prefix)**: Runtime safety net overwriting `resultCode` in `GameTouchPlay.TouchResult(int idx, byte resultCode, uint actionType, TimeNodeOrder tno, bool isSkill, bool isElfinSkill)` to `TaskResult.Prefect` right after touch judgment is computed. Because this value flows into judgment display (`GameTouchPlay.ShowPlayResult`), character actions (`GirlActionController.Attack(actKey, result)`), and score tallying together, **in-game judgment display and records stay consistent**.
* **Promotion scope restriction**: Only hit judgments `Cool(2)` and `Great(3)` are promoted to `Prefect(4)`. `Miss(1)` stays vanilla per policy, and `None(0)` (unjudged), `JumpOver(5)` (gear dodge), and `Fever(6)` are distinct result types that must remain untouched to keep accuracy denominators and gear/fever tallies accurate.
* **Missed notes (not hit) are untouched.** Misses remain vanilla across screen, HP, and records.

#### Measured Notes for Handling Misses Too
Facts confirmed during an attempt to turn missed notes into Perfect as well. The related code was reverted (up to commit `59e92a3`), so use the notes below as a starting point if re-attaching it later.

* **Path split**: All hit notes enter `GameTouchPlay.TouchResult`; all missed notes enter `BattleEnemyManager.SetPlayResult`. Missed notes **never pass through** the tally entry point (`TaskStageTarget.SetPlayResult`).
* **MISS on the result screen is a derived value**. In measurements, even when `m_MissResult=0`, the result screen showed MISS 223, matching Total Notes 412 − Perfect 189 = 223 exactly. That is, every note not captured by counters is shown as MISS.
* **Miss processing order** (all in the same frame): `TriggerNoteMiss()` → `BattleRoleAttributeComponent.Miss()` (HP unchanged, handles MISS visual) → `Hurt(-30, isAir)` (actual HP deduction) → `BattleEnemyManager.SetPlayResult(idx, Miss)`.
* **`Hurt` clamps to at least 1 damage even if 0 is passed**. To prevent damage, you must skip the call itself.
* **Not all misses deal damage**: Out of 223 misses, `Hurt` arrived only 107 times (presumed `BattleProperty.missHardTime` invincibility frames).
* **Two verified wrong leads**: `GameMissPlay.MissCube` is **not** this path (called 1 time during 3 misses, 0 misses caused). Pushing `GameGlobal.MISS_NO_CHECK_TICK` (original `-5`) to `999999` still triggers misses identically.

### 📂 [Battle/Notes/GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)
Prevents ghost notes (`xx=17` in UID `zzxxyy`, type 4) from vanishing as they approach the judgment line. Leaves skeleton, prefab, UID, and type completely untouched so **the ghost's unique appearance stays intact.**

There are two toggles: for **official songs**, `공식곡에서도 고스트 노트 보이기` in `config.txt` (default `true`); for **custom songs**, `커스텀 곡 고스트 노트 보이기` in each song's `hwa info.txt` (follows global setting if omitted). Because `SkeletonData` is shared process-wide, **we remember the alpha before overwriting and restore it on songs where it is off.**

> [!TIP]
> For detailed technical specifications on Spine animation timeline (`in_nor_44`) alpha key rewriting, skeleton+animation composite cache keys, measured timeline fade data, and 4 failed dead ends, see **[👻 GHOST_NOTE_ALPHA_HOLD.md](../experiments/GHOST_NOTE_ALPHA_HOLD.md)**.

### Note Color Diagnostics (`NoteColorDiagnosticsPatch`) — Removed
Was a diagnostic patch dumping Spine slot RGBA and animation timelines of spawned notes, removed on 2026-08-12 (`352c07b`). Measured results and tinting methods remain in **[🎨 NOTE_COLOR_TINTING.md](../experiments/NOTE_COLOR_TINTING.md)**. C# examples in that document are reference code not present in the repository.

### 📂 [Battle/Judge/ChangeFeverValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ChangeFeverValuePatch.cs)
Core patch precisely controlling the fever mechanism.
* **`AbstractFeverManager_AddFever_Patch`**: Intercepts character fever charging (`AbstractFeverManager.AddFever`) and blocks charge amount to 0 according to setting (`InputOverlay.blockFever`) (bypassed by `ChartGimmickOverrideState.IsActive` on official quiz/auto-hit gimmick charts).

### 📂 [Battle/Input/MouseTouchBridgePatches.cs](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs) [NEW]
Core input bridge patch intercepting mouse clicks and touchscreen inputs on PC and converting/injecting them in real time with mobile touch controls.
* **Hooking the 3 major input methods of `StandloneController` & `InputManager`**:
  * `GetButtonDown`: On mouse click / touch down, evaluates split-screen coordinates (left/right or top/bottom, inverted mode) and injects normalized key indices (`0`, `1`) into `BATTLE_AIR` or `BATTLE_GROUND`.
  * `GetButton`: Stably holds jump hang time and long-note hits while left/right mouse buttons are held.
  * `GetButtonUp`: Releases input at the exact timing of mouse release.
* **Mutual Exclusion Filtering**:
  * Detects conflicts where default PC key bindings inject `BATTLE_GROUND` simultaneously on mouse clicks, and clears ground signals via `result.Clear()` during air clicks to completely eliminate the bug of dropping immediately after jumping. Because this `Clear()` empties `BATTLE_AIR`/`BATTLE_GROUND` results every call and refills only mouse/touch, **keyboard and gamepad air/ground inputs are completely turned off** while mobile touch controls are active (`BATTLE_FEVER` stays untouched).
* **Multi-touch & alternating mouse right-click support**: Treats left click (Finger 0) and right click (Finger 1) as independent touch fingers to support complex simultaneous hold notes and rapid alternating taps.
* **10-point touchscreen input**: Delegates contact reading to [`Core/TouchInput.cs`](../../muse%20dash%20test/Core/TouchInput.cs). Enables simultaneous two-finger air/ground input on ROG Ally, Steam Deck, etc. Ignores promoted mouse events while touch is active to prevent double judgments.
* **Lane locking (`_touchSlotIsAir`)**: Decides air/ground only at touch-down and remembers it per contact slot. Recomputing every frame from current coordinates would cut off a hold note if a finger crosses the split line while holding.

> [!TIP]
> For detailed specs on the restored mobile touch settings and battle input pipeline, see **[📱 MOBILE_TOUCH_AND_INPUT_GUIDE.md](../guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)**.

### 📂 [Battle/Scene/BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs) & [Battle/Scene/BossPatch.DynamicSwap.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs)
* **`Boss_InitBossObject_Patch`**: In custom charts (`ShouldApplyExperimentChart`), applies the boss name and scene from the BMS's first `in` note and preloads subsequent `swap:` bosses via `PrewarmBmsBosses` (the old static `BossRewriteRules` fallback array was removed).
* **`Boss_SceneBossChange_Patch`**: During custom chart play (`!IsDynamicBossSwap`), blocks `SceneBossChange` calls (`return false`) so background scene-change notes do not turn off the current boss.
* **`Boss_Play_Patch`**: When encountering a boss action embedded with `swap:[boss_name]:[scene_num]` during gameplay, activates `m_CurBossObject` and its parent transform and performs a real-time boss character swap.

### 📂 [Battle/PnlBattleGameStartPatch.cs](../../muse%20dash%20test/Patches/Battle/PnlBattleGameStartPatch.cs)
`PnlBattle.GameStart` Postfix. Logs the call and updates Discord Presence to "Playing". **Video playback is handled not here, but by `HwaBattleMediaController` below.**

### 📂 [Battle/StageBattleComponentPatch.cs](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs)
* **`StageBattleComponent.GetMusicDataFromStageInfo` / `Load` / `Pause` / `Resume` / `End` / `Exit` / `Release` / `GameRestart`**: Handles chart asset fallback (`ResolveHostMap`) for difficulties absent on the host, initializes session / AP / aging curve / `ChartGimmickOverrideState.EvaluateForBattle()` and promotes/restores Force Perfect judgment tables on battle load, and syncs custom BGM/BGA on pause, resume, and exit.

### 📂 [Battle/Hud/ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs) [v0.12.1]
* **`PnlBattle.MusicProgressInit` & progress bar sync**: When playing custom songs, accurately syncs the in-game progress bar (`sldProgress`) to the actual custom chart and audio duration rather than the host song's length. Includes dynamic fallback for the DOTween setter method and timeline adjustment. (Details in §9.)

### 📂 [Media/HwaBattleMediaController.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.cs), [Media/HwaBattleMediaController.Lifecycle.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.Lifecycle.cs) & [Media/HwaBattleMediaController.Video.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.Video.cs) [NEW]
Audio/video controller managing preparation, playback, and retirement of custom BGM (streaming audio) and BGA (video). At Ready/Go (`PlayReadyGo`, or `OnStageStart` if skipped), immediately stops and retires any custom streaming menu BGM (`StopCustomMenuBgm`), streams battle BGM, `Prepare()`s `VideoPlayer` on `VideoBackgroundQuad` under the camera, and starts playback at `FixedOffset` when the game begins music. On battle end (`End`/`Exit`/`Release`), stops media, destroys streaming BGM clips only after a 3s grace period (`RetireGraceSeconds`) to avoid FMOD async reader crashes, and explicitly `Abort()`/`Dispose()`s canceled `UnityWebRequest`s.

### 📂 [Media/HwaMenuBgmController.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.cs) & [Media/HwaMenuBgmController.SourceAndMemory.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.SourceAndMemory.cs) [NEW]
* Audio controller that asynchronously stream-hot-swaps BGM/demo audio on the song select and play preparation screens with OGG files from the song folder when selecting virtual/custom songs. Picks which OGG to use with the same rules as battle BGM (`SongAudioFiles`: same name as config txt → `bgm`/`battle`/`music`/`song` keywords → first file alphabetically); moving to a virtual song without `.ogg` retires the previous custom preview and allows the host preview.
* Built-in fast-scroll skip, immediate `Abort()`/`Dispose()` of canceled `UnityWebRequest`s, and 3-second grace-period disposal for displaced streaming clips.

### 📂 [Battle/Hud/InputOverlay.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.cs) [NEW]
(Companion files: [Colors.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Colors.cs), [Config.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Config.cs), [ConfigFile.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.ConfigFile.cs), [Patches.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Patches.cs), [Render.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Render.cs))
Overlay feature rendering and monitoring real-time key inputs in the corner of the in-game screen. Includes self-healing config logic that preserves missing entries.

### 📂 [Battle/Hud/JudgmentBar.cs](../../muse%20dash%20test/Patches/Battle/Hud/JudgmentBar.cs) [NEW]
Graphical visualization patch analyzing timing error on each hit judgment in real time and drawing tick marks on the judgment bar UI. Error is calculated in `GameTouchPlay.TouchResult` Postfix as `inputTimeSec − md.tick`, prioritizing key input time `gTouch.tickTime` via `JudgmentBarRules.ResolveInputTimeSeconds` (when `!isSkill && !isElfinSkill` and within `±0.25s`, otherwise falling back to `m_LastMusicTick / 1000`). Comparison with the game's judgment logic (same clock, possible differences in read time and fixed ±50/±130ms color thresholds) is in [JUDGMENT_BAR_TIMING.md](../experiments/JUDGMENT_BAR_TIMING.md).

---

## 4. Chart Injection & Save Protection Patches (`Patches/Chart/`, `Patches/Save/`)

### 📂 [Chart/DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs)
Core patch for chart modification. After cloning the song's original data, rebuilds and overwrites the chart using `ExperimentNoteSpec` generated from BMS if a BMS exists in the song folder, or from the code-defined `ExperimentNotes` array otherwise.
* **`ApplyExperimentChart()`**: Modifies `DBStageInfo`'s note list (`musicList`) **in-place** by keeping the list reference intact, calling `Clear()`, and refilling anchor `[0]` and new notes, avoiding memory pollution or list view mismatches.

### 📂 [Chart/DBStageInfoExperimentChart.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.cs) (partial splits)
Handles complex chart processing logic including hold-note measure expansion, boss projectile speed correction, and special scene-change index (`IbmsId`) mapping, split by responsibility into these partial files:
* `DBStageInfoExperimentChart.Bms.cs` — Converts BMS notes into internal `ExperimentNoteSpec`
* `DBStageInfoExperimentChart.DtTable.cs` — Checks against per-note-family recommended `dt` table and optionally auto-corrects (`dt를 권장 표로 고치기`)
* `DBStageInfoExperimentChart.Resolve.cs` — Resolves UID, prefab, sound effect, and note type
* `DBStageInfoExperimentChart.Sorting.cs` — Sorts notes and aligns double-note state
* `DBStageInfoExperimentChart.Schema.cs` — Specs, constants, and helper models
* `DBStageInfoExperimentChart.Diagnostics.cs` — Note dumps and debug logs

### 📂 [Save/DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs) [NEW]
Precision sanitization module that safely filters out virtual keys in collection data at `DataManager.Save()` time so virtual song/album (`1999-` prefix) play data is never written to real local or cloud save files.

---

## 5. Menu UI & Custom Virtual Album Patches (`Patches/Menu/`, `Patches/Battle/Hud/`)

### 📂 [Menu/Tags/CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs)
Manager registering the **"Experiment Virtual Album (UID: 1999-0)"** into the game database at runtime.
* **`RegisterAll()`**: Registers the virtual album tag and virtual records for custom songs into the database sort map (`dbMusicTag`).
* **`CleanPurchaseProperties()`** (`Support/CustomTagRegistrySupport.cs`): Looks up `needPurchase`, `free`, `pay_ids`, and `dlc` by name and clears them so cloned virtual objects do not inherit DLC purchase info from originals. Silently skips absent members. In game 6.7.0, only `needPurchase`, `free`, and `pay_ids` on albums (`AlbumsInfo`) actually match; songs (`MusicInfo`/`MusicExInfo`) lack these members, and `dlc` exists on none of the three types (cross-checked against 2026-09-28 dump). Because `MemberwiseClone()` can share references, apply only after confirming reference separation.

### 📂 [Menu/Tags/CustomTagPatches.Album.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.Album.cs)
* Hooks `GetAlbumInfoByMusicInfo`, etc., returning our pre-built custom album metadata (`CustomAlbumInfo`) whenever virtual song album info is requested, enabling normal UI scrolling in the virtual album.
* **The localization DB queries songs by "row number" rather than UID.** Both `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(index)` (song title/artist) and `DBConfigLocalAlbums.GetLocalTitleByIndex(index)` (pack name) receive only a single index. Thus **"who the question is about" is not in the arguments.**
  * Because a virtual song is a shallow clone of a host or shares the same row number (`BaseDataObject.listIndex`, `MusicInfoWrapper.listIndex`) as another album's song (previously we treated `musicIndex` as row number, but once songs grew to 7, they split to `listIndex=23` vs `musicIndex=10`, corrected via ISIL analysis), merely blocking "answer custom name for queries with that number" **intercepts other songs' name queries too**, making unrelated songs on the song index screen appear with custom song names. Likewise on the pack name side, gating only on "while viewing custom tag" makes every pack name on screen read `실험 앨범`.
  * Therefore, using [SelectedSongLocalizationScope](../../muse%20dash%20test/Patches/Menu/Tags/SelectedSongLocalizationScope.cs), it answers **only during the span "currently drawing the single selected song."** Two empirically verified sites open the scope: `PnlStage.ChangeMusic` (wraps the entire selected-song info panel refresh; because title lookup precedes updating the session's `SelectedMusicUid`, `DrawingUid` captures the new song UID beforehand in `PnlStage.SetAchievementPercent(MusicInfo)`) and `SetSelectedMusicNameTxt.Awake`/`OnEnable`. Even if an `Enter`/`Exit` pair breaks, the scope **closes itself automatically when the frame advances** (because getting stuck open brings the bug right back).
  * Rejected queries arriving outside the scope log once per call site. **If you see that log while a screen fails to display custom names, that's your cue to add the method drawing that screen as a scope entry point.**
  * Remaining limitation (accepted): If a list cell happens to render inside `ChangeMusic` while switching songs, one song with the same row number can show the custom name for that single frame. Pack name queries arriving with `index == 1999` (global album index) always answer regardless of scope since there aren't that many real albums.

### 📂 [Menu/Tags/AlbumTagTogglePatch.cs](../../muse%20dash%20test/Patches/Menu/Tags/AlbumTagTogglePatch.cs) [NEW]
UI rendering override patch detecting tag button tab UI components (`AlbumTagToggle`) to dynamically swap in the custom tag icon image.
* **`AlbumTagToggle_Init_Patch` (Postfix)**:
  * Reliably intercepts `AlbumTagToggle.Init` via Harmony Postfix when in-game tag tab cells initialize.
  * Type-safely scans and detects whether the component's `tagInfo` property points to our virtual tag UID (`tag-muse-dash-test`).
  * On match, reads `<game_folder>/hwa tag image/tag_icon.png`, decodes it into a `Texture2D` via `UnityEngine.ImageConversion.LoadImage`, and caches it. If missing, first extracts the embedded DLL resource (`muse_dash_test.Resources.tag_icon.png`) there.
  * Then directly overrides `m_IconImg` (`RawImage`) inside that `AlbumTagToggle` with the custom texture to finish swapping.

### 📂 [Battle/Hud/HpMod/HywStageManager.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywStageManager.cs) & [Battle/Hud/HpMod/HywTextStyler.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywTextStyler.cs)
Classes managing forced customization of the battle HP bar UI.
* **`CheckForStageAndModify()`**: Searches for HP bar objects (`SldHp`, etc.); if found, detects entry into the battle scene and extracts the `Text` component beneath the HP bar. If the battle screen (`PnlBattle`) has appeared yet no HP bar is found once within 5 seconds (e.g., official quiz gimmick song Legend Mode), `HealthBarSearchGate` stops searching for that run. `IsBattleRunning` tracks battle screen state independent of the HP bar so hitch instrumentation (`BattleHitchProbe`) still measures runs without an HP bar.
* **`ApplyMadeByHywStyle()`**: Replaces the located HP text with `"made in 화영왕"` and adjusts font size and color.

### 📂 [Battle/Hud/HpMod/ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs) [NEW]
HP bar hook patch directly hooking original C# events fired when HP changes (`OnGameStart`, `OnHpRateChange`, `OnHpDeduct`, `OnHpAdd`) to immediately force-refresh text and styling. Includes a 10-second cooldown to prevent excessive log spam.

### 📂 [Menu/Stage/SetSelectedMusicNameTxtPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/SetSelectedMusicNameTxtPatch.cs) [NEW]
Detects virtual custom songs on the song select UI and replaces output text on the title/artist text UI component (`SetSelectedMusicNameTxt`) with virtual custom song data instead of the original song title.

### 📂 [Menu/Setting/PnlInputMobilePatch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs) [NEW]
Restores the mobile-only touch input settings panel (`PnlInputMobile`) that was disabled inside the PC Steam build and hooks up its setting events.
* **`PnlPlaySetting_OnAwake_MobileInput_Patch` (Postfix)**:
  * When clicking 'Input Settings' in the game options (`PnlPlaySetting`), hides the default PC key-binding panel (`m_PnlInputSettingStandlone`) and force-enables the mobile-only settings panel (`m_PnlInputSettingMobile`). Only does so when **both** `ModConfig.EnableMobileTouch` and `config.txt`'s `모바일터치조작` are enabled; otherwise leaves the PC panel as-is.
* **`PnlInputMobileLifecyclePatches` (Postfix)**:
  * Hooks `SetLeftRight` (left/right vs. top/bottom mode), `SetTouchReverse` (invert), and `SetAutoFever` (manual/auto fever) to detect and log mobile settings changed by the player in UI in real time.

### 📂 [Menu/Setting/PnlPlaySetting_OnEnablePnl_LabelFit_Patch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlPlaySetting_OnEnablePnl_LabelFit_Patch.cs) [NEW]
* **`PnlPlaySetting_OnEnablePnl_LabelFit_Patch` (Postfix)**: Corrects the vanilla layout where Play Settings left section labels (`TxtNormal`/`TxtAdvanced`) clip off-screen in 16:9. Moves the left edge inside the screen, extends the right edge up to the first setting row, and lowers best-fit min size to 24. Design and measured values in [HANDOVER_NOTES.md](HANDOVER_NOTES.md) §1 "Menu UI Layout Correction".

### 📂 [Common/ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)
Wrapper tool reading fields and private structs hard to access directly in IL2CPP via reflection and casting. Safely extracts runtime objects on Unity's main thread.

### 📂 [Menu/Music/PnlMusicDiagnostics.cs](../../muse%20dash%20test/Patches/Menu/Music/PnlMusicDiagnostics.cs) [NEW]
* Analysis and log-gathering tool that safely decodes and dumps string fields of in-memory Unity UI components via reflection. (Companions: `PnlMusicDiagnostics.AudioClip.cs`, `PnlMusicDiagnostics.Extraction.cs`)
* **Contrary to its name, `ApplyPrepMusicInfo` also writes to the screen** — overwrites the title on the prep panel for virtual songs, and also overwrites `PnlStage` if no usable title could be read from the panel. Both run regardless of log level.
* Other extraction (`ExtractMusicInfo` — clip/artist/level designer, full panel member reflection, scene `AudioSource` scan) exists solely for a single `LogCompact` observation line, so it runs **only when `LogLevel = "Verbose"`**. When off, only the title is read (`ExtractTitle`), and if the current song is confirmed vanilla, even that is skipped.

### 📂 [Menu/Stage/PnlStagePatchHelper.Search.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatchHelper.Search.cs) [NEW]
* Search module finding `MusicInfo` matching an input query in the global DB and returning the closest match.

---

## 6. Other Diagnostics & Music Integration Helper Patches

### 📂 [Infrastructure/PatchHealthCheck.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchHealthCheck.cs) [NEW]
* Diagnostic module self-checking at mod load whether any patch targets broke (hook failure or method structure changes) due to game updates, and logging a summary of errors and results.

### 📂 [Menu/Music/MusicButtonCellPatch.cs](../../muse%20dash%20test/Patches/Menu/Music/MusicButtonCellPatch.cs)
Intervenes in click and initialization lifecycles of individual song cells (`MusicButtonCell`) in the song select list to track selection state and dynamically inject virtual songs' text and cover art.
* **`MusicButtonCell_OnButtonClicked_Patch`**:
  * **(Prefix)** On song cell click (`OnButtonClicked`), records that cell's `musicInfo.uid` into `CustomPlaySession.Current.LastClickedMusicUid` and updates session selection via `RememberMusicSelection(uid)`.
  * **(Postfix)** Immediately after click handling, logs `SelectedMusicUid` and `LastClickedMusicUid` under `[Postfix]` to diagnose sync/stale status between the two UIDs.
* **`MusicButtonCell_UiRefresh_Patch` (Postfix)**:
  * On `UiRefresh` (also called inside `InitMusicCell`), for virtual songs (`CustomContentIds.IsVirtualSong`) only, overwrites `Text` components inside the cell (`SongTitle`/`Artist`, etc.) with title and artist from cached manifest (`info.txt`).
  * Decodes and caches `cover.png` from the song folder (`CoverImageManager`) to replace the cell's `ImgCover` sprite, and logs the current cover name once per UID under `[CoverDiag]` for diagnostics.
* **[CoverImageManager.cs](../../muse%20dash%20test/Patches/Menu/Music/CoverImageManager.cs)**: Decodes `cover.png` from song folders into `Texture2D`/`Sprite` with an LRU cache of up to 64 per UID (destroying native resources of least-recently-used entries on overflow), and records missing or failed-to-decode UIDs in a `missing` set to prevent redundant retry I/O.

---

## 7. Custom Play Record System & UI Integration Patches

### 📂 [Core/CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs) [NEW]
Data management class saving and loading per-difficulty play records for virtual songs as local JSON files.
* **`SaveResult(...)`**: Serializes records into `{song_folder_name}_{difficulty}.json` for persistent storage.
* **`LoadResult(string uid, int difficulty)`**: Searches in order: folder name key → (legacy) `{uid}_{difficulty}.json` → (older) `{uid}.json`.
* **`ResolveRecordKey(string uid)` [v0.10.2]**: Resolves the record file key **by song folder name rather than uid**. Because `uid` (`1999-N`) is a **sequential index** of `hwa` folders sorted by name (`HwaResourceManager.PreloadHwaManifest`), adding, deleting, or renaming a song folder shifts all UIDs and attaches records to the wrong songs. Falls back to `uid` if the folder cannot be resolved or resolves to the `hwa` root itself (otherwise all 3 test slots would share the same name).
* **Chart fingerprint verification [v0.10.2]**: Verifies via `ChartFingerprint` whether the loaded record belongs to **the chart currently in that slot**, returning `null` if not. Does not delete the file.
* The two safeguards prevent different accidents — **folder-name keys** stop shifted indices from attaching records to other songs, while **chart fingerprints** stop old records from lingering when only the BMS inside the same folder is swapped. Both `chartFingerprint` and `songFolder` are recorded in the JSON.
* **Parsed result cache**: Stored **by file path** in `FileStampCache` (not by `uid`, since `uid` shifts) so the same file isn't re-opened and re-parsed every time panels refresh. Only the parsed result is cached; path resolution and chart fingerprint checks run every time. `SaveResult` invalidates that path right after writing. Because the `기록 로드 성공` log appears **only when the file is actually read**, not seeing that line when re-selecting the same song is normal.

### 📂 [Core/FileStampCache.cs](../../muse%20dash%20test/Core/FileStampCache.cs)
Small cache storing processed file results per path and skipping re-reads while file size and last-write timestamp remain unchanged. Because it uses no folder watchers or expiration timers, editing or deleting files outside the game reflects on the next lookup. Game-independent and verified by logic tests (`FileStampCacheTests`).
* Files rewritten with identical size and identical modification timestamp cannot be distinguished by attributes alone (FAT filesystems have 2s timestamp resolution). Writers modifying files directly should call `Invalidate`.

### 📂 [Core/ChartFingerprint.cs](../../muse%20dash%20test/Core/ChartFingerprint.cs) [v0.10.2]
Identifies "the chart currently in that slot" using the first 16 hex chars of the BMS file's SHA-256. Slots without a BMS use `none`.
* **Why it's needed**: Record file keys are `{uid}_{difficulty}`, where `uid` is a **sequential index** of `hwa` folders sorted alphabetically (`HwaResourceManager.PreloadHwaManifest`). Because neither chart content nor folder name was tied to records, swapping only the BMS in a folder or shifting indices by adding/removing song folders **left old chart records attached to completely different charts.** (Measured 2026-08-20: an FC/AP record from a 319-note chart showed as the best record on a new 43-note chart.)
* Because song select/prep panels re-read records dozens of times per session (measured 86 times), results are cached by path, size, and modification time.
* If computing the fingerprint fails (`null`), verification is skipped and the record passes through, since hiding a valid record due to a transient read failure is worse.

### 📂 [Menu/Stage/CustomRecordUiPatchHelper.cs](../../muse%20dash%20test/Patches/Menu/Stage/CustomRecordUiPatchHelper.cs) [NEW]
Dedicated helper binding virtual song play data (accuracy, score, max combo, full combo, etc.) to in-game UI panels.
* **`ApplyCustomRecordToPnlStage`**: Updates the achievement percentage label on the song select screen, or cleanly hides the area if there is no record.
* **`ApplyCustomRecordToPnlPreparation`**: Updates completion percentage on the song prep screen and enables the **Best Record Detail button (`btnDownloadReport`)** only when play history exists.
* **`ApplyCustomRecordToPnlRecord`**: Populates max combo, cumulative clears (`record.playCount`, minimum 1), accuracy, etc. into the popup detail card, displaying hyphens (`-`) for missing entries.

### 📂 [Menu/Stage/PnlReportCardPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlReportCardPatch.cs) [NEW]
Harmony patch preventing NullReferenceException crashes from vanilla save lookups when loading the Best Record report card (`PnlReportCard`) and directly injecting metadata.
* **`RefreshBestRecord` (Prefix)**:
  - Blocks execution of the game's original method (`return false`) to prevent crashes.
  - Maps the virtual song folder's `info.txt` manifest, `cover.png`, and play record JSON to render album art, title, artist, best score, combo, and FC ribbon.
  - **Difficulty stars & level sync**: Enables only the selected difficulty marks (`starObjs`) and injects level numbers (`starTxtValues`).
  - **Grade image disabled**: Turns off the grade image `imgS` object to highlight record data cleanly instead of an incomplete grade.
  - **Detailed diagnostic log**: Logs `[PnlReportCard.RefreshBestRecord.Debug]` warnings to pinpoint causes when metadata lookup fails or components are missing.

### 📂 UI Patch Hooks
* **[PnlStagePatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatch.cs)**: Immediately overrides achievement completion rate on song list transitions and difficulty UI refreshes.
* **[PnlPreparationPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlPreparationPatch.cs)**: Initializes the best record button link state when activating the song prep panel and runs a delayed coroutine to handle frame delays.
* **[PnlRecordPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlRecordPatch.cs)**: Injects detailed stats (score, accuracy, etc.) when the record popup activates.

---

## 8. Patch Installer & Health Check (`Patches/Infrastructure/`)

### 📂 [Infrastructure/PatchInstaller.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchInstaller.cs) [v0.12.1]
Replaces MelonLoader's default auto-patching (`PatchAll`) to manually validate and selectively apply all Harmony patches in the mod.
* **Pre-JIT compile check (`TryFindUncompilablePatchMethod`)**: Detects patches ahead of time that would cause runtime JIT errors (`MissingMethodException`) due to fields or methods disappearing in a game update, and safely isolates (`skipped`) only that patch class to prevent crashing the entire game.
* **Partial application of multi-target patches (`ApplySurvivingMethodPatches`)**: When a patch class contains multiple target methods and some change or vanish in a game update, applies individual `Prefix`/`Postfix`/`Transpiler`/`Finalizer` patches only to surviving valid targets so the rest of the functionality stays alive. Supports both dynamic targets (`TargetMethods`/`TargetMethod`) and static attribute targets.

### 📂 [Infrastructure/PatchHealthCheck.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchHealthCheck.cs) [v0.12.1]
Health check diagnostic verifying at game load whether every patch target class and method can actually bind.
* **`InspectPatchClassTargets`**: Aggregates successfully resolved target counts and missing target lists per patch class.
* **`TryResolveDynamicTargets`**: Safely extracts actual target `MethodBase` lists via reflection even for runtime dynamic-target patches using `TargetMethod` or `TargetMethods` to verify validity.

---

## 9. External Integration & Progress Bar Control

### 📂 [Integration/DiscordPresenceManager.cs](../../muse%20dash%20test/Integration/DiscordPresenceManager.cs) [v0.12.1]
Intercepts the built-in `Il2Cpp.DiscordManager` to reflect currently selected songs and in-game play status on the user's Discord profile (Rich Presence) in real time.
* **JIT boundary isolation (`[MethodImpl(MethodImplOptions.NoInlining)]`)**: Separated call sites into NoInlining helpers (`TryInvokeSetUpdateActivity`, `IsDiscordManagerInstanceAvailable`, `TryReadSongDetailsFromDb`) so higher-level `try-catch` absorbs 100% of exceptions even if the Discord SDK or internal method signatures change in a game update.
* **Event-driven updates**: Does not poll every frame; sends events only on song select (`UpdateForSelection`), battle entry (`UpdateForPlaying`), and battle end.

### 📂 [Battle/Hud/ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs) [v0.12.1]
Accurately synchronizes the in-game progress bar (Slider) to the actual custom chart and audio duration rather than the host song's length during custom song play.
* **Dynamic setter method fallback (`PnlBattle_MusicProgressSetter_Patch`)**: In case the compiler-generated DOTween DOSetter method number (`_MusicProgressInit_b__48_1`) inside `PnlBattle.MusicProgressInit` changes in a game update, dynamically searches for `_MusicProgressInit_b__*` with a `void(float)` signature when the fixed-name lookup fails.
* **JIT isolation**: Applies `NoInlining` to `ReadChartDurationFromStageInfo` and `TryReadStageBattleElapsed` to prevent runtime crashes if Il2Cpp bindings change.

---

## 10. Resource Manager & Runtime Session

### 📂 [Media/HwaResourceManager.cs](../../muse%20dash%20test/Patches/Media/HwaResourceManager.cs) [v0.12.0–v0.12.1]
Core manager scanning song directories under the `hwa/` root folder, mapping them to virtual song UIDs (`1999-N`), and overseeing manifests (`info.txt`) and per-difficulty BMS chart sets (`BmsChartSet`).
* **Multi-difficulty charts (`BmsChartSet`)**: Parses `난이도N bms: <filename>` settings in `info.txt` to load an independent chart per difficulty slot, falling back to the default chart for unspecified slots.
* **BMS file watcher (`Watcher`)**: Detects background file changes, queues them for hot-reload, and reloads charts live after a stabilization delay.
* **Full cache reclamation (`ClearCaches`)**: Cleans up manifests, BMS charts, virtual song lists, as well as `CoverImageManager` textures and `ChartFingerprint` hash caches together to prevent memory leaks.

### 📂 [Core/CustomPlaySession.cs](../../muse%20dash%20test/Core/CustomPlaySession.cs)
Singleton session container holding session state for the currently selected or playing song (selected song UID, whether experiment chart applies, original song info, per-difficulty charts, etc.).
* `ShouldApplyExperimentChart`: Serves as the single gateway deciding whether the current song is a custom song.

### 📂 [Core/ModConfig.cs](../../muse%20dash%20test/Core/ModConfig.cs)
Integrates with `UserData/MelonPreferences.cfg` to manage 16 `Enable*` feature toggles (including `EnableAgingCurve` and `EnableQuizDiagnostics`), `EnableVerboseLog`/`ForceChristmas`, and diagnostic log level (`LogLevel`).

---

## 11. Documentation & Source Code Sync Status

This document is kept continuously synchronized with the mod's actual architecture.

* Currently reflects the HP bar UI module (`HywHpTextMod`), background video/BGM (`HwaBattleMediaController`), virtual album system (`CustomTagRegistry`), autoplay/fever controls, All Perfect judgment & banner (`AllPerfectJudgePatch`, `VictoryBannerPatch`), save data cleansing (`DataManager_Save_Patch`), and custom record saving & UI integration modules (`CustomRecordStore`, `CustomRecordUiPatchHelper`, `PnlReportCardPatch`).
* **Added in v0.12.0–v0.12.1**:
  * Patch installer and pre-JIT diagnostic modules (`PatchInstaller.cs`, `PatchHealthCheck.cs`)
  * Discord Rich Presence integration and JIT isolation (`DiscordPresenceManager.cs`)
  * Progress bar setter dynamic fallback and timeline synchronization (`ProgressBarPatch.cs`)
  * Multi-difficulty BMS charts and resource lifecycle management (`HwaResourceManager.cs`)
  * Global session and feature toggle modules (`CustomPlaySession.cs`, `ModConfig.cs`)
* **Separate subprojects**: Game-independent pure logic unit tests live in `muse dash test.LogicTests/`, and the offline static signature dumper lives in `SignatureDumper/SignatureDumper.cs` + `SignatureFormatter.cs`.
* **Section 12 below is the source of truth for the full file list.** Sections 2–10 cover major files in detail, and all remaining files appear one per line in Section 12. Whenever creating a new `.cs` file, add one line to Section 12. CI (`Logic Tests`) checks with `tools/check-code-reference.ps1` that every source filename (per `.cs` file) appears in `CODE_REFERENCE.md` (forward & §12 reverse) and also checks relative Markdown link integrity across `README.md`, `AGENTS.md`, `CHANGELOG.md`, and `docs/**/*.md`, failing if any are missing or broken (2026-11-25 audit round 9: 73 of 161 source files were absent from this doc).

---

## 12. Full File Map

One-line role for files not covered separately in §§2–10. Paths are relative to `muse dash test/`. For detailed design intent, see each file's header comment and [HANDOVER_NOTES.md](HANDOVER_NOTES.md).

### `Bms/` — Chart Parsing (Game-Independent, Covered by Logic Tests)
| File | Role |
| --- | --- |
| `BmsParser.Lexer.cs` | Line-by-line BMS tokenization (comment line detection, header/channel splitting). Partial of `BmsParser` |
| `BmsModels.cs` | Parser output models (notes, BPM changes, measure lengths) and application order for same-tick changes |
| `BmsWavParser.cs` | Reads `uid` and `dt` from `#WAV` definitions. Strips both `\` and `/` folder prefixes directly (CHECKLIST §1), maps boss projectile speed 2/3 UIDs → speed 1 |
| `BmsPrefabNames.cs` | `uid` → official note prefab name (includes punching bag, saw, hammer, rider exceptions; game-independent) |
| `BmsDtTable.cs` | Per-note-family recommended `dt` table & allowed ranges (includes Scene 5 projectile dedicated values, HANDOVER_NOTES §1) |
| `BmsGimmickNotes.cs` | Registry of 45 official gimmick/quiz notes (`0005xx`–`0011xx`), prefix detection, and official gimmick chart `config.txt` bypass rules (game-independent) |
| `BmsFileNames.cs` | BMS filename classification (excludes temp files, difficulty suffixes, etc.) |
| `BmsHostMaps.cs` | Picks substitute chart asset difficulty when host song lacks a difficulty (prevents `0-4` / `0-0` Master NRE) |
| `BmsChartSet.cs` · `BmsNoteMatcher.cs` · `BmsBossSwapPlanner.cs` | Per-difficulty chart bundle & reload merge, note UID matching, boss swap planning |

### `Core/` — Shared Foundations
| File | Role |
| --- | --- |
| `ModInfo.cs` | Single source of truth for mod version (read by `MelonInfo` and assembly version, bumped alongside `CHANGELOG.md`) |
| `ModLogMessageHandler.cs` | Interpolated string log handler. Skips string construction when the level is off |
| `LogFormatRules.cs` | Readability formatter for Info logs: song display (`「Title」 (uid, folder)`), difficulty, length, active options (game-independent) |
| `GameVersionCheck.cs` | Compares against verified version (6.7.0), `GameAssembly.dll` size fingerprint, and MelonLoader version (0.7.3) to emit one update warning line |
| `AtomicFile.cs` | Safe save via write-to-temp-file and rename overwrite (records, settings, flags) |
| `RecordArchive.cs` | Rules for archiving old records of slots whose chart changed to `record/archive/{file}.{fingerprint}.json` (restores if reverted) |
| `TextFileDecoder.cs` | Detects encoding in order BOM → strict UTF-8 → CP949 → Shift-JIS when reading BMS and `info.txt` (guards against Notepad ANSI saves) |
| `EmbeddedResource.cs` | Extracts embedded assembly resource (tag icon) to game folder (guards against short reads) |
| `SafeAccess.cs` | Swallows exceptions in diagnostic/defensive lookups + logs cause at Verbose |
| `AccuracyMath.cs` | Custom song accuracy math and ALL PERFECT judge (`IsAllPerfect`: FC+Great0+Miss0+Cool0+100%, `UnreadableJudgeCount` = -1) (game-independent) |
| `AgingCurveAnalyzer.cs` · `AgingCurveModels.cs` | Fun-mode engine analyzing hit error, variance (UR), late-game stamina, and high-density handling during play to produce physical age and diagnostic card, plus snapshot/report models (game-independent) |
| `AutoPlayRules.cs` | Final `DBSkill.SetAutoPlay` value rules (official gimmick chart priority → `config.txt` autoplay → suppress Sleepwalker Girl Rin turn-on requests within skill-apply scope) and same-frame range checks (game-independent) |
| `GimmickDiagGate.cs` | Gimmick chart method-call diagnostic log gate (pure logic). Buffers up to 200 lines before classification—flushes if gimmick chart, discards if normal song—and also keeps result screen calls after a gimmick run. Outputs on all songs when `ForceAll` (`EnableQuizDiagnostics`) is enabled. Logic-tested. |
| `ForcePerfectRules.cs` | Force Perfect promotion target judgment (`Cool`/`Great`) and `m_TimeNodeOrders` original backup/restore state (`TimeNodeOrderBackup`, game-independent) |
| `JudgmentBarRules.cs` | Judgment bar input time resolution rule (`ResolveInputTimeSeconds`: excludes skill/Elfin auto-hits, 0.25s fallback, game-independent) |
| `PlayRecordMerge.cs` | Rules merging previous record and new run (separates best record from achievement badges) |
| `CustomRecordStore.Serialization.cs` | Custom record JSON serialization and chart fingerprint field |
| `MusicDecimalText.cs` | Converts game `Decimal.ToString()` output back to `double` locale-independently |
| `HiddenUnlockText.cs` | Hidden unlock data → single-line song select banner text rules |
| `SaveSelectionRules.cs` | Rules replacing save's "last selection" with vanilla values if it points to mod-only tag, album, or song |
| `OfflineSandboxRules.cs` | `OFFLINE_SANDBOX.txt` flag parsing (`TryParseFlagText`), blocked URL classification, and offline purple error toast suppression (`ShouldSuppressErrorToast`, game-independent) |
| `TagRefreshRules.cs` | Whether to block original `RefreshStageDisplayMusics`: always for 1999, and for -1 (current tag) only when current tag is 1999 |
| `UnlockAllMasterGuard.cs` | Captures original `IsUnlockAllMaster` value forced for display and restores it on save |
| `HealthBarFinder.cs` | Battle HP bar object lookup (name candidates + cache) |
| `HealthBarSearchGate.cs` | HP bar search cutoff gate (pure logic). Stops `HywStageManager` HP bar searches on runs where no HP bar is found within 5s of battle screen appearing (such as official quiz gimmick Legend Mode), preventing per-frame full-scene `GameObject.Find` lag. Continues searching on runs where found once. Logic-tested. |
| `CustomContentIds.cs` · `CustomPlaySession.cs` · `SongAudioFiles.cs` · `GameBgmSource.cs` | Virtual UID rules, current song session, song folder audio selection, game BGM source reference (never looked up by name) |
| `FrameRateSyncRules.cs` | Conversion rules between frame lock settings and game graphics settings (unlimited `-1`, `vsync_sets` `"True"`/`"False"`, in-game choices 60/120/240/Unlimited). Game-independent, logic-tested |
| `BgaSyncRules.cs` | BGA–BGM sync rules ported from Sixtar Gate legacy mod (`sxtg2` `BGABGMSyncHook`) (hard seek `>0.5s`, soft sync `±2%`/`±5%`, hysteresis `0.05s`/`0.01s`, loop only short clips under 25%). Game-independent, logic-tested |
| `CustomQuizQuestionParser.cs` | 2025 April Fools' quiz battle (`84-0` host) activation check and custom question file (`questions.txt`/`quiz.txt`) parser (game-independent) |

### `Patches/` Folder & Naming Conventions
All Harmony patches live under `Patches/` grouped by feature. Patches that only log (without altering game behavior) go in `Diagnostics/` rather than feature folders.

| Folder | Contents |
| --- | --- |
| `Infrastructure/` | Patch installer & health check (path every patch passes through) |
| `Common/` | IL2CPP wrappers & shared reflection utilities |
| `Chart/` | Custom chart data injection (`DBStageInfo`, experiment charts, HitPoints) |
| `Battle/` | Battle lifecycle (`StageBattleComponentPatch.cs`) and subfolders `Scene/` (scenes, bosses, events), `Judge/` (judgments, accuracy, AP), `Input/` (mouse, touch), `Notes/` (note animation), `Hud/` (progress bar, judgment bar, key overlay, HP), `Result/` (result screen) |
| `Media/` | Custom BGM, BGA, menu preview, and song resource loading |
| `Menu/` | Menu screens: `Home/` (main menu, update notices), `Stage/` (song select, prep, records, ranking), `Music/` (song cells, covers, titles), `Tags/` (virtual album, tag), `Setting/` |
| `Save/` · `Sandbox/` · `Skin/` | Save pollution prevention, offline sandbox, custom Spine skins |
| `Diagnostics/` | Observation/logging-only patches and diagnostic tools |

Patch class names follow only two patterns:

* **Class hooking one target** (`[HarmonyPatch(typeof(T), nameof(T.M))]` on the class): `T_M_Patch`. If another class also hooks the same method or the role isn't obvious from the name, use `T_M_<Role>_Patch` (e.g., `GameTouchPlay_TouchResult_JudgmentBar_Patch`, `PnlStage_RefreshDiffUI_HiddenGuide_Patch`).
* **Feature bundle hooking multiple targets per method** (`[HarmonyPatch]` on methods): `<Feature>Patches` (e.g., `MouseTouchBridgePatches`, `OfflineNetworkSandboxPatches`, `CustomTagPatches`).

Classes containing feature logic (e.g., `KeysoundProbe`, `HiddenUnlockGuide`) do not carry patch attributes directly; instead, a patch class following the rules above calls their methods. Attributes omit `HarmonyLib.` (`[HarmonyPatch]`), and all files reside in `namespace muse_dash_test`. (As backward-compatibility exceptions for existing `Diagnostics/` and certain legacy patch files, `OffsetHookPatches.cs`, `DiscordManagerDebugPatches.cs`, `PnlVictoryLoggingPatch.cs`, `PnlRankLoggingPatch.cs`, `PnlMenuDebugPatch.cs`, `MouseTouchBridgePatches.cs`, `PnlInputMobilePatch.cs`, etc. keep their existing namespaces and role layouts as-is.)

### `Patches/Infrastructure/` · `Patches/Common/`
| File | Role |
| --- | --- |
| `Infrastructure/PatchHealthCheck.Targets.cs` | Computes health-check targets (combines class and method attributes) |
| `Common/Il2CppWrapperBase.cs` | Wrapper base wrapping IL2CPP objects via reflection (member cache) |
| `Common/AlbumsInfoWrapper.cs` · `Common/MusicInfoWrapper.cs` | `DBConfigAlbums.AlbumsInfo` and `MusicInfo` wrappers (`listIndex`, difficulties, mask access) |

### `Patches/Chart/`
| File | Role |
| --- | --- |
| `DBStageInfoExperimentChart.DtTable.cs` | Compares and corrects note `dt` against recommended table (`dt를 권장 표로 고치기`) |
| `ExperimentHitPointInstaller.cs` · `ExperimentHitPointInstaller.Candidates.cs` | Installs missing HitPoints prefabs in experiment charts and searches candidates |

### `Patches/Battle/`
| File | Role |
| --- | --- |
| `Scene/BossPatch.DynamicSwap.cs` | Dynamic boss swap and reactivating disabled boss objects |
| `Scene/SleepyZzzTintPatch.cs` | Colors character prefab child `ParSleepySkill` (zzz) particle start color red on runs where Sleepwalker Girl Rin forced autoplay was suppressed (`SleepyZzzTint`: flag initialized in `SkillManager.Apply`, tinting piggybacks on existing `SpineActionController.Init`/`OnControllerStart` Postfixes in `SkinInjectPatches`) |
| `Scene/FoolQuizPatch.cs` | `FoolQaActManager.IsSelectFoolQaActSong` extension (virtual `84-0` host), `BattleQuestionData.InitData` custom question injection, and official quiz/auto-hit gimmick chart `config.txt` bypass state (`ChartGimmickOverrideState`) |
| `Scene/ChristmasFestivalPatch.cs` | Forces Christmas presentation (song `info.txt`, `ForceChristmas`) |
| `Scene/NoteIdentityGuardPatch.cs` | Protects notes from mutation during scene background swap (`IsIgnoreCurrentNoteChecking` on `StageBattleComponent` and `GameMusicScene`) |
| `Scene/GameMusicSceneInitPatch.cs` | Expands custom song `InitTimer` total time and diagnoses `InitSceneEvents` |
| `Scene/GameMusicScenePatch.cs` · `GameMusicScenePreLoadEnemyPatch.cs` · `GameMusicSceneRunPatch.cs` | Observes scene loading, note pools, and scene slots (diagnostic) |
| `Scene/SceneFlowPatch.cs` | Logs observing `SceneChangeController.ChangeScene`/`ChangeNote` flow |
| `Scene/SceneDiagnosticLogger.cs` · `ScenePatchHelpers.cs` | Scene diagnostic log bundle and shared scene patch helpers |
| `Judge/AllPerfectSound.cs` | Mutes Full Combo SFX on AP (global `AudioSource.PlayOneShot` hook, per-clip decision cache) |
| `Judge/AccuracyCalculator.cs` | Accuracy calculation entry point (calls `AccuracyMath`) |
| `Notes/NoteAnimationSyncPatch.cs` | Compensates flight animation time on late-spawned Spine notes (`PlayByKey("in")`) |
| `Hud/InputOverlay.Colors.cs` · `InputOverlay.ConfigFile.cs` · `InputOverlay.Config.cs` · `InputOverlay.Patches.cs` · `InputOverlay.Render.cs` | Key overlay color textures, `config.txt` writing/normalization, reading/hot-reload, input hooks, drawing |
| `Result/VictoryBannerPatch.cs` | Victory screen ALL PERFECT gold banner injection (`PnlVictory2dManager.OnShowVictory`) and result screen flow guard |
| `Result/AgingCurveSession.cs` · `AgingCurveOverlay.cs` · `AgingCurvePatches.cs` | Fun aging-curve diagnostic mode hit sample collection, result screen diagnostic card rendering, `TouchResult`/`PnlVictory` hooks |

### `Patches/Media/`
| File | Role |
| --- | --- |
| `AudioManager_PlayBgm_Patch.cs` | Prevents game from stopping or replacing custom menu BGM on song select/prep screens |
| `AudioSource_SetClip_Patch.cs` | Monitors/blocks `clip` assignment on game BGM source, determines song select context |
| `BattleStartSyncPatch.cs` | Delays custom BGM/BGA injection until after Ready/Go, starts playback at `FixedOffset` |
| `HwaBattleMediaController.Video.cs` | Prepares BGA video quad and `VideoPlayer` (shared material) |
| `HwaMenuBgmController.SourceAndMemory.cs` | Finds menu preview source and performs grace-period disposal of displaced streaming clips |
| `HwaManifest.cs` · `HwaManifestLoader.cs` | Song `info.txt` model and parser |
| `HwaResourceManager.Bms.cs` · `HwaResourceManager.Watcher.cs` | Chart loading and real-time BMS file watching (debounce, retry, full reload on watcher error) |
| `HwaSyncManager.cs` | Per-frame progress bar sync in battle (slider cache: Unity alive check + 1s revalidation, 0.5s retry cooldown when not found) and BGA video drift speed fine-tuning & seeking |

### `Patches/Menu/`
| File | Role |
| --- | --- |
| `Home/PnlMenuBgmStopPatch.cs` | Stops custom menu BGM when returning to main menu |
| `Home/DisableUpdateNoticePatch.cs` | Blocks version check & update notice popups (mod free pass; see HANDOVER_NOTES.md) |
| `Setting/FrameRateLockPatches.cs` | VSync & target frame rate lock (default VSync on, 120fps; `EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`). Re-applies after `GraphicSettings.SetFps` (startup/graphics settings) and `FrameRateLimiter.Start` (60fps cap), and on every scene load |
| `Setting/FrameRateGameSync.cs` | Syncs frame lock settings with in-game graphics settings screen (v0.18.0). Writes mod values into `DataHelper.fps`/`vsync_sets` in `MainManager.InitGraphic` Prefix at startup, and saves/applies game values to `MelonPreferences.cfg` after `GraphicSettingSelect.OnFpsChange` and `PnlGraphicSetting.OnFpsChanged`/`OnVSyncSettingChanged` |
| `Stage/HiddenUnlockGuide.cs` · `HiddenUnlockGuide.Placement.cs` | Single-line hidden unlock condition display and placement (mask/canvas order, CHECKLIST §1) |
| `Stage/PnlPreparationPatch.cs` · `PnlRecordPatch.cs` · `PnlStagePatch.cs` | Hooks for song prep (`OnEnable`, download best record), record (`RefreshRecord`), and song select screens |
| `Stage/PnlStagePatchHelper.cs` · `PnlStagePatchHelper.TextDebug.cs` | Song select tag title, search, diagnostic helpers, and direct current song UID lookup (only when session value is empty) |
| `Stage/RankCellTop10Patch.cs` | Hides ranking cells below 11th place (shows Top 10) |
| `Music/MusicStageCellPatch.cs` · `CoverImageManager.cs` | Replaces song disc cell cover with `cover.png` from song folder, cover cache |
| `Music/MusicButtonAreaTitlePatch.cs` · `PnlMusicOverride.cs` | Overwrites song title, artist, and designer text |
| `Music/PnlMusicTagPatch.cs` | Song tag list (`PnlMusicTag.RefreshScrollViewItem`) refresh hook |
| `Music/PnlMusicDiagnostics.AudioClip.cs` · `PnlMusicDiagnostics.Extraction.cs` | Preview clip diagnostics and current song extraction |
| `Tags/CustomTagPatches.cs` · `Tags/CustomTagPatches.Localization.cs` | Custom tag registration entry, `RefreshStageDisplayMusics` guard hook, and virtual song `MusicInfo.GetLocal` title/composer response |
| `Tags/SelectedSongLocalizationScope.cs` | "Song currently being drawn" scope for title lookup filtering |
| `Tags/Support/CustomTagRegistrySupport.cs` · `Tags/Support/CustomTagRegistryDebug.cs` | Virtual album/song clone & injection helpers and cloned `MusicExInfo` field dump (Verbose-only) |

### `Patches/Save/` · `Patches/Sandbox/`
| File | Role |
| --- | --- |
| `Save/SaveSelectionGuard.cs` | Temporarily swaps save's "last selection" to vanilla values around `DataManager.Save` |
| `Sandbox/OfflineCustomSandbox.cs` | Toggles offline sandbox (DLC allow, purchase timestamp, verification bypass) via `OFFLINE_SANDBOX.txt` |
| `Sandbox/OfflineNetworkSandboxPatches.cs` | Blocks external server requests during sandbox (`Private_SendRequest`, `WebUtils.SendToUrl`, `ThinkingDataAnalyticsManager.InitSDK`, `GameAccountSystem.StartWebSocket`), local rankings, and offline purple error popups (`ShowText.ShowInfo*`) at source (assumes Goldberg Emulator for Steam init) |

### `Patches/Diagnostics/` — Observation & Logging Only
| File | Role |
| --- | --- |
| `OffsetHookPatches.cs` | Custom song offset & delay injection |
| `GlobalOffsetDiagnostics.cs` | Logs global offset value once on scene transition (Verbose) |
| `HwaChartDiagnostics.cs` | WAV mapping samples & boss swap candidates (Verbose-only) |
| `BattleHitchProbe.cs` | Logs one-line summary at run end with count of >50ms frame hitches, max hitch, song time, and whether .NET/game (Il2Cpp) GC accompanied those frames (silent if no hitches, zero behavior change) |
| `KeysoundProbe.cs` · `KeysoundProbe.Report.cs` | Missing-keysound observation instrumentation, F8 dump, battle summary (zero behavior change) |
| `CollabEndTimeDumpPatches.cs` | Collaboration DLC end-date diagnostic dump (Verbose) |
| `DiscordManagerDebugPatches.cs` | Intercepts game DiscordManager status updates, sets "In Menu" on return home |
| `PnlVictoryLoggingPatch.cs` | Result screen lifecycle observation log |
| `PnlMenuDebugPatch.cs` | Tracks BGM status on main menu entry (hooks only when Verbose) |
| `PnlRankLoggingPatch.cs` | Observes ranking panel calls (hooks only when Verbose) |
| `QuizDiagnosticsPatches.cs` · `QuizDiagnosticsPatches.Formatting.cs` | Diagnostic logging and formatting helpers for `84-0` quiz/question-mark battle (`FoolQaActManager`, `BattleQuestion`, `FoolHandler`) method calls. Hooks are always installed (all targets non-virtual), logging to Info via `GimmickDiagLog` only on gimmick charts (quiz, question-mark, auto-hit, decided by `ChartGimmickOverrideState.EvaluateForBattle`). Logs on all songs when `EnableQuizDiagnostics` is on. |
| `GimmickDiagLog.cs` | Output bridge connecting `GimmickDiagGate` to `ModLogger`. `ChartGimmickOverrideState` notifies classification (`Decide`) and run end (`OnBattleEnded`), emitting `[GimmickDiag] 기믹 차트(…) — 기믹 메서드 호출 로그를 자동으로 기록합니다` for gimmick charts. `DBSkill_SetAutoPlay_Patch` also logs auto-hit gimmick `SetAutoPlay` calls here. |

### `Patches/Skin/` · Others
| File | Role |
| --- | --- |
| `CustomSkinInjector.cs` · `CustomSkinInjector.Lifecycle.cs` | Skin set folder resolution, creating/caching runtime atlases & `SkeletonDataAsset` copied from original materials (auto-rebuilds on broken shader), and resource release |
| `NoteSkinInjector.cs` · `NoteSkinRules.cs` | Christmas song note skin injection and rules (scale, names). Old assets replaced after file changes may still be used by pooled notes, so freed on scene change (`ResetSceneCache`) |
| `SkinFolderRules.cs` | Per-skin-type folder rules, character role (`main`/`ghost`), cache keys, broken shader detection (`IsBrokenShaderName`) |
| `SkinInjectPatches.cs` | Character & note skin injection on `SpineActionController.Init`/`OnControllerStart` Postfix (`InjectHelper`) |
| `SpineActionContract.cs` · `SkinNameProbePatch.cs` | Prefab action contract dump and skin name diagnostics (Verbose) |
| `Properties/AssemblyInfo.cs` | Assembly version (`ModInfo.AssemblyVersion`) |
