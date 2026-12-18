[한국어](MOD_SYSTEM_BLUEPRINT.md) · [English](MOD_SYSTEM_BLUEPRINT.en.md) · [日本語](MOD_SYSTEM_BLUEPRINT.ja.md) · [简体中文](MOD_SYSTEM_BLUEPRINT.zh-CN.md)

> This is a translation of the Korean document.

# Muse Dash Custom Chart Mod - Integrated System Blueprint & Technical Specification

This document is the master technical specification clearly summarizing the overall operating mechanism, patch hooking map, core mathematical formulas, and data flows of the `muse-dash-custom-chart` mod.

---

## 1. System Architecture & Data Flow (Master Architecture & Data Flow)

From MelonLoader initialization through in-game database loading, battle play, and save file writing, the mod safely controls the entire lifecycle via Harmony hooking.

```mermaid
graph TD
    MelonLoader[MelonLoader Initialization] --> MainMod["MainMod Load (ModInfo.Version)"]
    MainMod --> PatchInst["PatchInstaller: Apply patches after Prepare/pre-JIT check"]
    PatchInst --> Diagnostics[PatchHealthCheck: Patch integrity check at mod load]
    MainMod --> Preload[HwaResourceManager: Pre-read hwa folder & info.txt meta]
    
    subgraph 1. Database & Album Injection
        Preload --> CustomTag[CustomTagRegistry: Inject virtual album/song records & create 1999-0 category tab]
    end
    
    subgraph 2. Chart Loading & Note Analysis
        SelectSong[Select & Start Song] --> DBStageExp[DBStageInfoPatch: Inject BMS chart via SetRuntimeMusicData Postfix]
        DBStageExp --> ParseTiming["Apply BMS timing formula & generate virtual notes"]
        DBStageExp --> ScanCount["Store note type counts (CustomPlaySession)"]
        SelectSong --> BgmSwap[HwaMenuBgmController: Real-time hot-swap of song select/prep BGM]
    end
    
    subgraph 3. In-Game Battle & Result Rendering
        PlayBattle[Battle Play Start] --> HUD_Cache[VictoryDataCache: Cache HUD font]
        PlayBattle --> AccOverride[AllPerfectJudgePatch: Real-time accuracy recalculation & override]
        PlayBattle --> VictoryShow[PnlVictory2dManager.OnShowVictory: Determine ALL PERFECT status]
        VictoryShow --> BannerInject["Dynamically create ALL PERFECT ! gold banner & hide FC images"]
    end
    
    subgraph 4. Exit & Safe Saving
        PlayEnd[Play End / Return to Menu] --> SavePatch[DataManager_Save_Patch: DataManager.Save Prefix]
        SavePatch --> PurifyMemory["Cleanse virtual song UIDs (1999- prefix) in memory"]
        PurifyMemory --> PhysicsSave[Write to physical disk: Guarantee vanilla save state]
    end
```

---

## 2. Hooking Master Map

Specifies the core classes and hooking purposes in the original game (`Assembly-CSharp.dll`) targeted by the mod.

> ⚠️ **This table is not an exhaustive list—it only highlights representative hooks.** Boss/note transformation, record UI, result screens, diagnostic hooks, etc. are omitted. For all hooks, see [CODE_REFERENCE.en.md](CODE_REFERENCE.en.md), the `Patches/` folder, and `PatchHealthCheck` results in the startup log. All patch targets are specified directly in each patch class using compile-checked `typeof(...)` + `nameof(...)`.

| Target Class & Method | Patch Type | Implementation File | Primary Role & Maintenance Purpose |
| :--- | :---: | :--- | :--- |
| `DataManager.Save` | **Prefix/Postfix** | [DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs) | Cleanse virtual selections & save pollution (`SaveSelectionGuard`) right before physical save, and restore runtime selection & UnlockAllMaster after save |
| `DBStageInfo.SetRuntimeMusicData` | **Postfix** | [DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs) | Read custom chart (BMS), clone/convert into in-game virtual runtime notes, and inject |
| `TaskStageTarget.AddScore` | **Prefix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | Collect running score totals and cache in-game HUD font resources |
| `TaskStageTarget.GetAccuracy` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | Output display accuracy rounded to 3 decimal places (based on `GetTrueAccuracyNew`) |
| `TaskStageTarget.GetTrueAccuracy` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | Override accuracy calculation formula for normal notes |
| `TaskStageTarget.GetTrueAccuracyNew` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | Override comprehensive all-object accuracy formula including gears, hearts, and musical notes |
| `PnlVictory2dManager.OnShowVictory` | **Postfix** | [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs) | Stage-end indicator, custom song record saving (regardless of `EnableAPMod`), and gold 3D text banner injection on ALL PERFECT |
| `TaskStageTarget.IsFullCombo` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | Cache `TaskStageTarget` instance for result screen (still captured in `GetAccuracy` even if `EnableAPMod` is off) |
| `ChangeHealthValue.OnGameStart/OnHpRateChange/OnHpDeduct/OnHpAdd` | **Postfix** | [ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs) | Replace HP bar text with `made in 화영왕` watermark (only when `EnableHpTextMod` is on + custom chart active). Does not touch HP values or death checks |
| `PnlStage.RefreshDiffUI(MusicInfo)` | **Prefix/Postfix** | [PnlStagePatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatch.cs) | Refresh difficulty UI on song selection and hot-swap menu BGM via `HwaMenuBgmController.TriggerMenuBgmChange` if virtual song (also patched by [HiddenUnlockGuide.cs](../../muse%20dash%20test/Patches/Menu/Stage/HiddenUnlockGuide.cs) on the same method) |
| `PnlPreparation.OnEnable` | **Postfix** | [PnlPreparationPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlPreparationPatch.cs) | Trigger BGM hot-swap and apply custom record UI if virtual song when entering preparation screen |
| `AudioSource.clip` (setter) | **Prefix** | [AudioSource_SetClip_Patch.cs](../../muse%20dash%20test/Patches/Media/AudioSource_SetClip_Patch.cs) | Guard against game overwriting clips onto custom BGM by comparing against `GameBgmSource` (`AudioManager.bgm`) reference |
| `PnlPlaySetting.OnAwake` | **Postfix** | [PnlInputMobilePatch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs) | Force-restore mobile-only touch input settings panel (`PnlInputMobile`) when clicking PC input settings |
| `StandloneController.GetButtonDown/GetButton/GetButtonUp` | **Postfix** | [MouseTouchBridgePatches.cs](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs) | Convert mouse clicks/touches into air/ground hits and block PC key interference via mutually exclusive filtering |

---

## 3. Core Mathematical & Timing Formulas

### ① BMS Tick-to-Time Conversion Formula
Standard physics formula computing actual in-game offset time (`time`) using ticks extracted from a BMS file and cumulative `deltaTick`.

* **Basic tick conversion formula**:
$$time = \frac{tick \times 240}{BPM}$$

* **Cumulative delta tick conversion formula**:
$$time = time + \left(deltaTick \times \frac{240}{BPM}\right)$$

* **BPM change handling (BPM Change Accumulation)**:
  Whenever a `#BPMxx` or `#BPM <value>` event is detected in the chart, the time computed up to that point is locked as an anchor, and subsequent sections update calculations using the new BPM value.

---

### ② Judgment Accuracy Formulas
Because custom charts produce errors if they use the original host song's fixed object-count denominator, the actual note counts scanned at chart start are set as the denominators.

#### 1) Standard Note Accuracy (`GetTrueAccuracy()`)
Computed based strictly on normal notes (taps, hold heads, punching bags, etc.).
$$\text{Accuracy (Standard)} = \min\left(1.0, \frac{\text{Perfect} + \text{Great} \times 0.5}{\text{TotalStandard}}\right)$$

#### 2) All-Object Accuracy (`GetTrueAccuracyNew()`)
Computed including all object judgments: gears, hearts, and musical notes.
$$\text{Accuracy (All-Object)} = \min\left(1.0, \frac{\text{Perfect} + \text{Great} \times 0.5 + \text{JumpOver} + \text{EnergyCount} + \text{MusicCount}}{\text{TotalStandard} + \text{TotalGears} + \text{TotalHearts} + \text{TotalBlueNotes}}\right)$$

---

## 4. ALL PERFECT Victory Banner Dynamic Injection

Process by which `VictoryBannerPatch` constructs a virtual GameObject when entering the result screen:

1. **Object hierarchy traversal**:
   * Deactivates (`SetActive(false)`) all children (`ImgF`, `ImgU`, `ImgL`, etc.) under the `fullCombo` transform inside the Victory screen component.
2. **Transplanting virtual text object (`CustomAPText`)**:
   * Creates a new `GameObject` and attaches a `UnityEngine.UI.Text` component.
3. **Cached font resource binding**:
   * Binds and restores `LuckiestGuy-Regular_150_115`, the signature font captured from the score UI component (`scoreValue`) during gameplay. Falls back sequentially to a component inside `PnlVictory` or default `Arial.ttf` if the HUD font is missing.
4. **Visual shader and component property setup**:
   * **Text**: `"ALL PERFECT !"` (font size: `110`)
   * **Color**: Solid gold/yellow `RGBA(1.0, 0.85, 0.0, 1.0)` (no gradient used)
   * **Outline**: Adds thick black outline component (`effectDistance = Vector2(4, -4)`)
   * **Shadow**: Adds smooth 3D drop shadow component (`effectDistance = Vector2(6, -6)`)

---

## 5. Save Virtual Record Sanitization Mechanism (Save Purifier Cleansing)

Memory cleansing procedure that completely filters virtual song UIDs out of save files so removing the mod later never causes crashes.

```
[DataManager.Save called]
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 1. Traverse generic collections (Account, Task, IAP…)  │
│    - Key check: CustomContentIds.IsVirtualContent(key) │
│    - Immediately Remove matching virtual fields        │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 2. Cleanse Achievement highest & recent plays          │
│    - fields["highest"] & fields["recentPassLevelData"] │
│    - Reverse loop: (Count - 1) down to 0               │
│    - Cast SavedSongResult, match UID, and Remove       │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 3. Cleanse 3-difficulty clear lists                    │
│    - Traverse easy_pass, hard_pass, master_pass lists  │
│    - RemoveAt whenever virtual UIDs are found          │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 4. Temporarily revert last selection & unlock flags    │
│    - SaveSelectionGuard: if custom tag (1999)/album/   │
│      song, swap to vanilla only during save (restore   │
│      in Postfix)                                       │
│    - UnlockAllMasterGuard: restore original            │
└────────────────────────────────────────────────────────┘
      │
      ▼
[Write purified save data to disk]
```

---

## 6. Full Documentation Directory Index

Location and reference map of the source Markdown files needed when analyzing each technical subsystem of the mod in depth.

1. **Environment Build & Initial Setup**
   * [MODDING.en.md](../getting-started/MODDING.en.md): Project structure, core in-game concepts, quick edit locations, building (`build.bat`), and deploying to the game folder. Does not cover installing MelonLoader itself.
   * [OFFLINE_CUSTOM_SANDBOX_GUIDE.en.md](../guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.en.md): How the offline sandbox (flag file `save custom key/OFFLINE_SANDBOX.txt`) works and how to use it. Read only once at startup.
2. **Song Database Expansion & Album Tags**
   * [UID_INJECTION.en.md](../experiments/UID_INJECTION.en.md): Specification of the dynamic virtual album and virtual song UID injection process.
   * [CAST_AND_CUSTOM_TAG_GUIDE.en.md](CAST_AND_CUSTOM_TAG_GUIDE.en.md): IL2CPP casting guide and how to add custom album tag UI.
3. **BMS Engine & Chart Manipulation**
   * [BMS_PARSING.en.md](../guides/BMS_PARSING.en.md): BMS syntax parsing, WAV filename parsing rules, and detailed note type code mapping.
   * [NOTE_EXPERIMENTS.en.md](../experiments/NOTE_EXPERIMENTS.en.md): Defining virtual note specs and dynamic runtime generation structure.
   * [BOSS_EXPERIMENTS.en.md](../experiments/BOSS_EXPERIMENTS.en.md): Boss action (animation, phase transition) mapping control flow.
4. **Logging & Troubleshooting**
   * [LOGGING_AND_TROUBLESHOOTING.en.md](../guides/LOGGING_AND_TROUBLESHOOTING.en.md): Debugging logging techniques, font cache, and framework crash self-diagnosis guide.
5. **Core Code Architecture Specification**
   * [CODE_REFERENCE.en.md](CODE_REFERENCE.en.md): Components of each source file, key methods, and runtime lifecycle matching reference.
6. **Next-Gen Platform (Muse Dash 2) Porting Guide**
   * [MUSE_DASH_2_SPECULATIVE_GUIDE.en.md](../muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.en.md): Patch scenarios and design roadmap for porting to the late-2026 sequel.
   * [MD2_TAG_RETARGET_MAP.en.md](../muse-dash-2/MD2_TAG_RETARGET_MAP.en.md): Expected retargeting layout for Muse Dash 2's new class mappings.
