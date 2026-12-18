[한국어](ARCHITECTURE.md) · [English](ARCHITECTURE.en.md) · [日本語](ARCHITECTURE.ja.md) · [简体中文](ARCHITECTURE.zh-CN.md)

> This is a translation of the Korean document.

# Maintenance Map

This document is a map for someone or an AI looking at `muse-dash-custom-chart` for the first time to quickly identify where to start reading.
For detailed per-file explanations, see [`CODE_REFERENCE.en.md`](CODE_REFERENCE.en.md); for usage, see [`CUSTOM_CHART_GUIDE.en.md`](../guides/CUSTOM_CHART_GUIDE.en.md); for interpreting logs, see [`LOGGING_AND_TROUBLESHOOTING.en.md`](../guides/LOGGING_AND_TROUBLESHOOTING.en.md).

---

## One-Line Summary

This mod reads custom song resources from the `hwa/` folder, injects virtual songs and a virtual album into the game DB, and—depending on song selection state—rebuilds the original chart data into custom BMS-based notes at `DBStageInfo.SetRuntimeMusicData` time.

---

## Top 10 Files to Read First

| Priority | File | Role |
| --- | --- | --- |
| 1 | `muse dash test/MainMod.cs` | MelonLoader entry point, initialization, per-frame updates, scene transition handling |
| 2 | `muse dash test/Core/FeatureGuard.cs` | Per-feature exception isolation, log throttling, automatic disabling |
| 3 | `muse dash test/Patches/Common/ModReflection.cs` | Shared helper for reflection member lookup and property read/write. Patch targets reside in `typeof(...)` + `nameof(...)` on each `[HarmonyPatch]` |
| 4 | `muse dash test/Patches/Infrastructure/PatchHealthCheck.cs` | Checks at startup whether Harmony patch targets still exist |
| 5 | `muse dash test/Patches/Media/HwaResourceManager.cs` | Scans `hwa/` song folders, caches manifest/BMS, determines custom UIDs |
| 6 | `muse dash test/Patches/Media/HwaManifestLoader.cs` | Parses `info.txt` |
| 7 | `muse dash test/Patches/Menu/Tags/CustomTagRegistry.cs` | Entry point for injecting custom tag, virtual album, and virtual songs |
| 8 | `muse dash test/Core/CustomPlaySession.cs` | Stores currently selected song, experiment mode state, and whether custom chart applies |
| 9 | `muse dash test/Patches/Chart/DBStageInfoPatch.cs` | Core Harmony patch hooking the game's runtime chart generation point |
| 10 | `muse dash test/Patches/Chart/DBStageInfoExperimentChart.cs` | Executes actual note cloning, movement, type application, and BMS injection |

---

## Core Flow

```mermaid
flowchart TD
    A["MelonLoader loads DLL"] --> B["MainMod.OnInitializeMelon"]
    B --> C0["PatchInstaller.ApplyAll"]
    C0 --> C["PatchHealthCheck.Run"]
    B --> D["HwaResourceManager.PreloadHwaManifest"]
    D --> E["Discover hwa song folders"]
    E --> F["Load info.txt manifest"]
    E --> G["Load BMS chart"]
    F --> H["Register virtual UIDs 1999-*"]
    G --> H

    H --> I["MusicTagManager patches"]
    I --> J["CustomTagRegistry injects custom tag, album, songs"]
    J --> K["PnlStage / MusicButtonCell patches track selection"]
    K --> L["CustomPlaySession remembers selected UID"]
    L --> M["PnlPreparation / GameStart"]
    M --> N["DBStageInfo.SetRuntimeMusicData"]
    N --> O["DBStageInfoExperimentChart.ApplyExperimentChart"]
    O --> P["BMS notes converted to MusicData"]
    P --> Q["Battle starts with custom chart"]
    Q --> R["Battle UI, BGM, BGA, boss, AP, record patches"]
```

---

## Responsibilities by Subsystem

### Initialization and Safeguards

`MainMod` is the lifecycle hub of the mod. At startup it creates folders, preloads manifests, checks patch status, loads config, and so on.

`FeatureGuard` wraps features called every frame or on scene transitions so an exception in one feature never kills the entire mod. Whenever adding a new feature to `OnUpdate`, `OnGUI`, or scene events, wrap it in `FeatureGuard.Run("feature_name", ...)` whenever possible.

`PatchHealthCheck` verifies after a game update whether Harmony target methods have disappeared. If a patch suddenly stops working, check this log first. Even if a class whose target type disappeared exists, it reports only that class separately and continues the rest of the checks.

`PatchInstaller` applies patches in place of MelonLoader (`[assembly: HarmonyDontPatchAll]`). Because `DeviceDetector.Detect` and `ModConfig.Load` run beforehand (2026-11-23), patches tied to settings decided at startup that never change at runtime (`MelonPreferences.cfg` toggles, log level) can return `false` in `static bool Prepare()` so they aren't installed at all (e.g., `SpineActionController_Awake_SkinNameProbe_Patch`). Do not use this for settings that change at runtime like `config.txt`. Before patching, it pre-JITs patch methods and skips installing any class that fails to compile against the current game build (e.g., when a game member used in the body disappeared). Leaving such a patch installed causes `During invoking native->managed trampoline` errors on every call, and if it was a Prefix, stops even the game's original method from running. A `try/catch` inside the patch body cannot catch that exception. If compilation and target resolution pass, yet Harmony throws during the patching step (such as failing to bind arguments when original parameter names change), it rolls back the methods already patched by that class, re-applies method-by-method, and drops only the failing method (`TryRecoverFailedClass`, 2026-11-23).

When adding a fallback to code touching game members, **isolate member access into a separate method** so the fallback actually runs. Keeping them in the same method causes the entire method to fail JIT when the member disappears, taking the fallback down with it (see `GameBgmSource`).

Patch targets are written with `typeof(...)` + `nameof(...)`. If a game update renames something, the build breaks first. (The old raw string constant collection `GameBindings.cs` was deleted in 2026-12-01 v0.17.8 once all targets migrated to `nameof(...)`.)

### Loading Custom Songs

`HwaResourceManager` reads subfolders under `hwa/` in sorted order and assigns virtual song UIDs such as `1999-1` and `1999-2`.

`HwaManifestLoader` reads `info.txt` to produce metadata such as title, artist, difficulties, original host UID, scene number, and delay/offset.

`HwaResourceManager.Bms.cs` locates `.bms` files in song folders and caches `BmsParser` results per song as a `BmsChartSet` (per-difficulty charts + default chart). Always pass the difficulty when looking up a chart. File change watching is handled by `HwaResourceManager.Watcher.cs`.

### Virtual Song / Album Injection

`CustomTagRegistry` and `CustomTagRegistrySupport` insert the custom tag, virtual album, and virtual songs into the game's music/album DBs.

Because this part shallow-clones vanilla DB objects, it is critical not to pollute purchase info or save data of original songs/albums. Inspect related guard logic alongside `DataManager_Save_Patch`, `CustomRecordStore`, and `CustomContentIds`.

### Tracking Song Selection State

`PnlStagePatch`, `MusicButtonCellPatch`, `MusicButtonAreaTitlePatch`, and `PnlPreparationPatch` track which song the user is viewing, whether they are inside the Experiment Mode tag, and whether a custom chart should be applied to actual play.

The final decision converges in `CustomPlaySession.Current.ShouldApplyExperimentChart`. If a custom chart applies to an unintended vanilla song, suspect this value first.

### Chart Injection

`DBStageInfoPatch` hooks `DBStageInfo.SetRuntimeMusicData`, where the game builds the runtime note list.

`DBStageInfoExperimentChart` clones original notes and converts BMS or `ExperimentNotes` specs into `MusicData` to re-populate the list.

Approximate roles of companion partial files:

| File | Role |
| --- | --- |
| `DBStageInfoExperimentChart.Bms.cs` | Converts BMS notes into internal `ExperimentNoteSpec` |
| `DBStageInfoExperimentChart.DtTable.cs` | Checks against per-note-family recommended `dt` table and optionally corrects |
| `DBStageInfoExperimentChart.Resolve.cs` | Resolves UID, prefab, sound effect, and note type |
| `DBStageInfoExperimentChart.Sorting.cs` | Sorts notes and aligns double-note state |
| `DBStageInfoExperimentChart.Schema.cs` | Specs, constants, and helper models |
| `DBStageInfoExperimentChart.Diagnostics.cs` | Note dumps and debug logs |

### Additional In-Battle Features

After entering battle, the following features also operate:

| Area | Main Files | Role |
| --- | --- | --- |
| Audio/BGA | `HwaBattleMediaController*`, `HwaSyncManager` | Custom BGM/BGA playback, stopping, and sync |
| Menu BGM | `HwaMenuBgmController` | Hot-swaps OGG from song folder on song select/prep screens (same selection rule as battle, `SongAudioFiles`) |
| Boss | `BossPatch`, `BmsBossSwapPlanner` | BMS event-based boss swapping and actions |
| Accuracy/Results | `AllPerfectJudgePatch`, `VictoryBannerPatch`, `CustomRecordStore` | Custom chart accuracy, AP banner, record saving |
| Mobile Touch/Input | `MouseTouchBridgePatches`, `PnlInputMobilePatch`, `TouchInput` | Restores mobile touch settings, converts mouse/touch battle inputs and prevents key conflicts. Reads touch contacts via new Input System (legacy `UnityEngine.Input` does not work on Windows) |
| UI Helpers | `InputOverlay`, `JudgmentBar`, `ProgressBarPatch` | Input display, judgment bar, progress bar sync (dynamically drives progress bar slider based on custom BGM/chart length) |
| Scene/Render Correction | `NoteIdentityGuardPatch` (`IsIgnoreCurrentNoteChecking`), `SceneFlowPatch` | Scene transitions, protecting notes while changing only the background |

---

## Where to Check First After a Game Update

If issues appear after a game update, inspect in this order:

1. Check `[PatchInstaller]` and `[PatchHealth]` warnings in `Latest.log` (the exception message after `[PatchInstaller] ... 패치를 걸지 않았습니다` is the missing member name)
2. If any method names broke, inspect `[HarmonyPatch(typeof(...), nameof(...))]` on that patch class (building against new interop assemblies surfaces renamed members as compile errors)
3. If custom songs don't appear, check `CustomTagRegistry` and the `MusicTagManager.InitAlbumTagInfo` patch
4. If the song appears but plays the vanilla chart, check `CustomPlaySession.ShouldApplyExperimentChart`
5. If there is no chart injection log, check the `DBStageInfo.SetRuntimeMusicData` patch
6. If BMS loads but notes look wrong, check `BmsParser`, `BmsNoteMatcher`, and `DBStageInfoExperimentChart.Bms.cs`
7. If only battle media misbehaves, check `HwaBattleMediaController`, `HwaSyncManager`, and `HwaMenuBgmController`

---

## Summary Prompt to Paste When Delegating Work to AI

```text
This project is a MelonLoader custom chart mod for Muse Dash.
Core flow: MainMod initializes -> HwaResourceManager reads hwa folders and info.txt/BMS -> CustomTagRegistry injects 1999-* virtual songs/album into the game DB -> UI patches store selection state in CustomPlaySession -> DBStageInfo.SetRuntimeMusicData patch injects BMS-based MusicData -> in-battle BGM/BGA/boss/accuracy/record patches assist.

Do not pollute vanilla saves or original DB objects.
Preserve FeatureGuard, PatchHealthCheck, and PatchInstaller structures.
Write new Harmony targets with typeof/nameof, and keep unavoidable reflection member names in ModReflection or as constants inside that patch.
Check CustomPlaySession.Current.ShouldApplyExperimentChart first for whether custom charts apply.
Follow CustomContentIds for custom song UID rules.
Verify builds with: dotnet build "muse dash test\muse dash test.csproj" --configuration Debug
```

---

## Rules to Follow When Modifying Code

- Avoid code that directly mutates vanilla songs, albums, or saves; apply changes only to virtual UIDs or cloned objects.
- For per-frame code, use `FeatureGuard` and caching to reduce exception, reflection, and lookup overhead.
- Write patch targets with `nameof(...)`. Don't scatter strings that can't use `nameof` (such as reflection member names); centralize them in `ModReflection` or nearby constants.
- Place diagnostic code in `Diagnostics` files or behind an explicit debug flag whenever possible.
- For new features, separate "patch entry point", "state decision", "Unity application", and "logging/diagnostics" responsibilities as cleanly as possible.
- Even if a build passes, game runtime behavior is separate—verify key flow logs as well.

---

## Documentation Guide

| Need | Document |
| --- | --- |
| Overall map | [`ARCHITECTURE.en.md`](ARCHITECTURE.en.md) |
| Detailed per-file guide | [`CODE_REFERENCE.en.md`](CODE_REFERENCE.en.md) |
| Creating custom songs | [`CUSTOM_CHART_GUIDE.en.md`](../guides/CUSTOM_CHART_GUIDE.en.md) |
| BMS rules | [`BMS_PARSING.en.md`](../guides/BMS_PARSING.en.md) |
| Logs/troubleshooting | [`LOGGING_AND_TROUBLESHOOTING.en.md`](../guides/LOGGING_AND_TROUBLESHOOTING.en.md) |
| UID/tag injection | [`UID_INJECTION.en.md`](../experiments/UID_INJECTION.en.md), [`CAST_AND_CUSTOM_TAG_GUIDE.en.md`](CAST_AND_CUSTOM_TAG_GUIDE.en.md) |
| Boss/scene effects | [`BOSS_EXPERIMENTS.en.md`](../experiments/BOSS_EXPERIMENTS.en.md), [`SCENE_BACKGROUND_SWAP.en.md`](../experiments/SCENE_BACKGROUND_SWAP.en.md) |
