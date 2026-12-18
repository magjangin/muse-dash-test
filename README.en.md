[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> This is a translation of the Korean README.

# muse-dash-custom-chart 🎵

> **The first mod to handle Muse Dash purely through the managed Harmony layer, without any native hook (Native Detour), and to implement real-time custom charts and boss sequences that way. (First release)**
>
> "First" means that this is **the first implementation using this high-level (managed) approach**. It does not claim precedence for custom chart mods as such.

---

## 🌟 Key Features

* **No Native Hook (no native hook required)**
  * Instead of difficult memory patching or native hooks, it safely rebuilds the `MusicData` list (`musicList`) of the `DBStageInfo` created in memory at game runtime **in place** (modified directly inside memory), achieving complete and stable custom chart loading.

* **Dynamic Boss Swap & Rescue (real-time boss swap and revival)**
  * Controls runtime boss initialization (`Boss.InitBossObject`).
  * Automatically detects and overcomes the exit state that occurs when a boss's `out` action forcibly deactivates the Unity Game Object (`SetActive(false)`), providing an advanced gimmick that swaps in and force-activates a completely different boss prefab in real time at any point you choose (`swap:[보스명]:[씬번호]`, i.e. `swap:[boss name]:[scene number]`).

* **Custom Tag & LocalALBUMInfo Resolution (custom tags combined with lookups in the original localization DB) [v0.9.3]** ✅
  * Hooks `MusicInfo.GetLocal(int language)` and `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(int index)` so that the game engine's own localized DB lookups return the custom song title and artist name.
  * This prevents the language pack lookup path from restoring the original song title, so the song title and artist name at the top of the UI render correctly. (→ [CAST_AND_CUSTOM_TAG_GUIDE.md](docs-en/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md))
  * Added a wrapper property for the `music` field to `MusicInfoWrapper`. The audio asset key (`music`) is not overwritten; the original value is used as is. The displayed title is changed through the mask rendering path instead of the asset key (see checklist §1).

* **UI Metadata Manipulation (real-time manipulation of song metadata)**
  * Combines reflection with deep traversal of Unity components to find even text components hidden deep inside the complex UI structure of the song select and play preparation screens, and overwrites the song title, artist, and level designer information (labels and names) with any text at runtime.

* **Custom Tag Injection (dynamic custom tag injection)** ✅
  * A `MusicTagManager.InitAlbumTagInfo` Postfix patch dynamically injects a custom album tag category into the global DB at game startup.
  * The whole process of binding the desired song list (`music_list`) under the custom tag and safely inserting it into the `m_AlbumTagsSort` sort list has been verified.
  * A `MusicTagManager.InitDatas` Postfix patch applies a performance optimization that prevents menu lag and the bug where experimental album songs are not shown, both caused by the bottleneck of iterating over 1000 albums (exceeding `m_MaxAlbumUid`).

* **ALL PERFECT! Banner Customization (dedicated All Perfect banner)** ✅
  * When a song is completed, the player's judgments (Great 0, Miss 0, Cool 0, Full Combo, actual accuracy 100%) are detected in real time, and the regular FULL COMBO banner is dynamically replaced with a brilliant gold **"ALL PERFECT !"** custom text banner.
  * **Premium signature fonts** such as `LuckiestGuy-Regular`, Muse Dash's main typeface, are **extracted and cached in real time** from the in-game HUD score component (`ChangeScoreValue`) and fully wired into the result screen, and the three-dimensional 3D shadow and black outline (`Outline`) effects are reproduced as well, preserving the in-game identity.

* **ModConfig Feature Toggle System (per-feature on/off control system) [v0.9.3]** ✅
  * Through the `[muse-dash-custom-chart-features]` category in the `UserData/MelonPreferences.cfg` file, you can freely enable or disable 16 individual features (custom charts, custom tags, hidden unlock display, input overlay, judgment bar, Discord RPC, HP bar, AP patch, AP sound effect, autoplay, force All Perfect, battle media, Spine skins, mobile touch, aging curve diagnosis, quiz diagnostic log), and you can also set `EnableVerboseLog`/`ForceChristmas`/`LogLevel` and the frame rate lock (`EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`, default VSync and 120fps).

* ~~**Real-Time FavGirl Swapper (real-time character & skin swap in game / on the preparation screen)**~~ 🗑️ **Removed**
  * This feature, which let you pick the skill character and the appearance character separately, **was officially added to vanilla (the base game) in the 2026-09-25 update, so there is no longer any need to do it with a mod.**
  * The `P` / `O` hotkeys, `skins/skins.txt`, and the `EnableRealTimeSwap` setting were all removed with it. Any leftover settings are ignored (see the Configuration section below).

* **In-Game Input Overlay & Judgment Bar (key input overlay & judgment timeline visualization)** ✅
  * Shows real-time keyboard input during in-game play as an intuitive HUD overlay, and graphically visualizes a judgment timeline (`JudgmentBar`) at the bottom of the screen.

* **Spine Custom Skin Injection** ✅
  * Injects and binds runtime custom assets as the texture and atlas assets of Spine-animated characters.

* **AutoPlay & Force Perfect (autoplay and All Perfect parameter mode)** ✅
  * You can optionally enable automatic in-game chart play and an All-Perfect mode driven by manipulating judgment parameters.

* **Offline Sandbox Toggle (offline sandbox flag toggle) [NEW]** ✅
  * Turns the offline sandbox patch (unlocks all DLC and bypasses verification, blocks requests to the official servers) on or off according to the value in the `save custom key/OFFLINE_SANDBOX.txt` flag file (`오프라인_샌드박스=활성화/비활성화`, i.e. offline sandbox = enabled/disabled). The default is **disabled**. The file is read only once at startup, so you must restart the game after changing it. Before using it, read the [account caveats](#-caveats-when-using-an-account-online) and the [sandbox guide](docs-en/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md).

* **Menu & Prep BGM Hot-Swapping (real-time BGM hot-swap on the song select / preparation screens) [NEW]** ✅
  * When you select a virtual/custom song (`1999-*`) or enter the play preparation screen (`PnlPreparation`), it finds in real time the BGM/demo `AudioSource` playing in the current scene and asynchronously hot-swaps its audio clip with the OGG file in the song folder (same selection rule as the battle BGM, `SongAudioFiles`).
* **Mobile Touch Mode & Mouse Bridge (restored mobile touch settings and mouse/touch bridge) [NEW]** ✅
  * Fully restores the mobile-only input settings panel (`PnlInputMobile`) that lay dormant in the PC Steam build, giving real-time control over the left/right and top/bottom split modes, reversal (invert), and the auto fever option.
  * In in-game battles, left/right mouse clicks and touchscreen input are converted in real time and injected as air/ground hits and jump hang time (long note hold), with mutually exclusive filtering that completely blocks interference from the default PC key mapping.
  * **10-point touchscreen multi-touch support**: on the ROG Ally, Steam Deck, Surface and similar devices you can hit the air and ground lanes simultaneously with two fingers. The problem of legacy `UnityEngine.Input` not reading touches in the Windows standalone build was solved by switching to the new Input System, and double judgments caused by Windows promoting touches to mouse events are blocked as well. (→ [MOBILE_TOUCH_AND_INPUT_GUIDE.md](docs-en/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md))
* **Hidden Unlock Guide (hidden chart unlock conditions on the song select screen) [NEW]** ✅
  * When you select a song that has a hidden chart on the song select screen, the unlock condition is shown on one line directly below the top tab row ("Base package Q / Music pack E"). Example: `히든 해금: Master 버튼 여러 번 연타` ("Hidden unlock: tap the Master button repeatedly")
  * Only the unlock method data contained in the game (`hideMusic`, 119 songs as of 6.7.0) is used. Exact counts and the contents of "special conditions" are not in the data, so they are not shown. The official (riddle-style) hint texts are not used.
  * If the tab row cannot be found (after a game update, etc.), the condition is shown below the artist name instead. Both positions have been confirmed in game (6.7.0).
  * Toggling: `히든해금표시=true/false` in `save custom key/config.txt`. Once saved, the change takes effect within about one second, without reselecting the song. (`EnableHiddenGuide` in `MelonPreferences.cfg` must also be on)
* **UMPC Hardware Auto-Detection & Lag Optimization (UMPC auto-detection and log-level lag optimization) [v0.10.0]** ✅
  * Automatically detects handheld devices such as the ASUS ROG Ally, Valve Steam Deck, Lenovo Legion Go, AYANEO, and GPD, as well as battery/integrated APU environments, at startup (`DeviceDetector`).
  * In UMPC environments, the default log level is lowered sharply to `Error` to prevent momentary frame drops (stuttering) caused by console output and file I/O load. All of the mod's logs pass through `ModLogger` as a single gateway, and output below the current level is cut off right at the call site.
  * The `LogLevel` setting in `MelonPreferences.cfg` (`Auto`, `Silent`, `Error`, `Warning`, `Info`, `Verbose`) allows user-specific control. (→ [LOGGING_AND_TROUBLESHOOTING.md](docs-en/guides/LOGGING_AND_TROUBLESHOOTING.md))

* **Per-Difficulty BMS Charts (independent BMS chart per difficulty) [v0.12.0]** ✅
  * In `info.txt` you can assign a chart per difficulty, such as `난이도1 bms: easy.bms` and `난이도2 bms: hard.bms` (difficulty 1 / difficulty 2), and best records and judgment data are also stored separately, keyed by each difficulty's chart hash (fingerprint).
  * Even when you enter a difficulty the host song does not have (for example, selecting Master on a song without a Master chart), the chart template is safely substituted automatically without an NRE crash. (→ [CUSTOM_CHART_GUIDE.md](docs-en/guides/CUSTOM_CHART_GUIDE.md))

* **Game Update Resilience & JIT Boundary Isolation [v0.12.1]** ✅
  * All patch targets have been promoted to compile-checked `nameof(...)`, so typos and signature changes are caught at build time when the game build is updated.
  * **Partial application of multi-target patches**: even if some targets in a patch class disappear in a game update, only the surviving valid targets are applied individually (`ApplySurvivingMethodPatches`), preventing the whole mod from being disabled (dynamic targets supported).
  * **Dynamic fallback for the progress bar setter method**: includes a two-stage dynamic reflection lookup hook that copes with changes in the number of the compiler-generated setter method (`_MusicProgressInit_b__*`).
  * **JIT boundary isolation (NoInlining)**: call sites for Il2Cpp and external SDKs are split out with `NoInlining`, so that even if they are missing, higher-level exception handling works without a JIT crash.

* **Native Resource Lifecycle Management (preventing native resource leaks during long play sessions) [v0.12.1]** ✅
  * Establishes a complete Destroy lifecycle for the video BGA quad object (`VideoBackgroundQuad`), the cover image LRU cache, Spine skeleton assets, and retired audio clips, completely preventing native memory leaks even in play sessions of three hours or more.

* **Battle start, progress bar, and BGA sync [v0.14.2 ~ v0.15.2]** ✅
  * The custom BGM is injected right after Ready/Go and played at the moment the game starts its music (`FixedOffset`), so there is no misaligned sound at the start.
  * The progress bar is drawn every frame using the same clock as the game (game clock ÷ custom audio length), so it fills exactly at the moment the song ends. The tail of the song is not cut off by the victory banner.
  * The BGA video starts at the BGM position, and its playback speed is adjusted slightly to keep the average drift at 5–6 ms (it seeks only when it drifts by more than 0.5 seconds).

* **Vanilla fallback protection (`SaveSelectionGuard`) [v0.15.1]** ✅
  * If the save's "last selection" is a custom tag, album, or song, it is replaced with a vanilla value only when saving, so the game does not freeze on the song select screen once the mod is removed.

* **Turning off custom tags (`EnableCustomTag`) [v0.16.0]** ✅
  * If `EnableCustomTag=false` is set in `MelonPreferences.cfg`, the "Experimental mode" tag, virtual albums, and songs are not created on the song select screen (takes effect after restarting the game).

* **Audits 6–36 plus blocking offline error popups, releasing Sleepwalker Girl Rin's autoplay, and bypassing `config.txt` for official gimmick charts [v0.16.1 ~ v0.17.25]** ✅
  * For official question-mark/quiz (`84-0`, `001101`, `001102`) and auto-hit (`000501`, `000502`) gimmick charts, the play assist settings in `config.txt` (autoplay, force perfect, no fever charge) are bypassed so that the official gimmicks behave as in the unmodded game (`ChartGimmickOverrideState`; custom songs keep the folder logic). Also added: complete blocking of the purple offline sandbox error popup (`ShowText.ShowInfo*`), and forced release of autoplay when Sleepwalker Girl Rin starts while `오토플레이=false` (`DBSkill.SetAutoPlay`).
  * The 36th full audit reinforced, in one pass, the note skin `DontUnloadUnusedAsset` VRAM leak path, interaction bugs between force perfect / Sleepwalker Girl Rin / aging curve on official gimmick charts, `NoInlining` JIT isolation in 10 places, the chart fingerprint calculation bottleneck for records of unplayed songs, the cost of `FindObjectsOfTypeAll` and string building when Verbose is off, and consistency of the tools and documentation.
  * Completed: wider `NoInlining` isolation for `HwaSyncManager`, `BossPatch`, and `GameMusicScenePreLoadEnemyPatch`; null guards for `OffsetHookPatches`, `NoteAnimationSyncPatch`, and `PnlMusicOverride`; feature gate alignment for `PnlStagePatch`; Verbose/early-return optimizations for `DiscordPresenceManager`, `MouseTouchBridgePatches`, and the diagnostic patches; hardening of `release.ps1`, `check-code-reference.ps1`, `build.bat`, and `scripts/*`; and synchronization of all documentation.
  * Added `Cool 0` and actual-accuracy-100% checks to the ALL PERFECT judgment and isolated it with `NoInlining`; applied restoration of the original pre-judgment table (`m_TimeNodeOrders`) when `ForcePerfect` is turned off mid-play, exclusion of skill/Elfin auto-hits from `JudgmentBar` and use of the key input time (`gTouch.tickTime`), single-hit lane judgment in `MouseTouchBridgePatches`, immediate retirement of the menu BGM on entering battle, a `DLCVerify` Postfix, and a 0.5-second cooldown when the progress bar is not found.
  * Resolved, with per-character-class scoring (`TextFileDecoder`), the encoding conflict where Japanese Shift-JIS BMS and `info.txt` files were garbled as CP949 extended Hangul; custom BGM/BGA sync is now guaranteed even with the Ready/Go animation skipped, through a `PnlReadyToggle.OnStageStart` auxiliary hook and a precisely delayed seek. Removed frame drop causes by caching UMPC multi-touch slot controls (eliminating ~2,600 IL2CPP wrapper allocations per second) and by blocking HP bar lookups on the victory screen.
  * The ALL PERFECT judgment (victory banner, full combo sound effect mute, record badge) is now gathered in one place, and if a game update makes the judgment counts unreadable, it is not misjudged as AP. Changing a note skin file during battle no longer breaks the notes on screen (the old skin is released on scene change), the per-frame allocation in the battle progress bar update has been removed, and the BGA video plays independently even when the progress bar is disabled.
  * Fixed a bug where the ALL tag list was empty with 0 songs right after entering the song select screen (wrongly blocked `RefreshStageDisplayMusics(-1)`) (`TagRefreshRules`).
  * Strengthened BGA–BGM sync precision (1 ms start seek, 15 ms deadband and gain 1.2, restoring `playbackSpeed=1f` and a 0.5-second cooldown when resuming from pause), applied a 3-second retirement grace period and delayed sweep to streaming battle BGM as well, cleaned up stopping of the menu BGM `UnityWebRequest`, and fully released the native resources under Spine skins (`Material`/`Texture2D`/`SpineAtlasAsset`/`TextAsset`), preventing crashes and VRAM leaks during long play sessions.
  * Fixed the fingerprint mismatch bug where editing a BMS during battle overwrote the existing best record, the risk of overwriting with defaults when `config.txt` fails to parse, ghost notes failing to restore alpha on `GameRestart`, and the `effect == null` NRE for item notes in Verbose mode, among others; and reinforced the `SteamApps.GetEarliestPurchaseUnixTime` sandbox hook, separation of the `AlbumsInfo`/`MusicInfo` `m_MaskValue` dictionaries, direct BGA push, the ghost alpha pointer cache, Base36 `#BPM0G~ZZ`, and documentation link/test verification.
  * Strengthened resilience to game and loader updates (including a MelonLoader 0.7.3 version warning) through per-method partial recovery for both static and dynamic targets when part of a patch class fails, pre-checks in `Prepare()` so that hooks for disabled features, the offline sandbox, and diagnostics only are not installed, `NoInlining` JIT boundary isolation, and explicit parameter signatures.
  * When a chart is replaced, old records are automatically archived to and restored from `record/archive/` per chart fingerprint (`RecordArchive`, atomic shared copy); BMS, `info.txt`, and `OFFLINE_SANDBOX.txt` are read by detecting the encoding in the order BOM → UTF-8 → CP949 → Shift-JIS (`TextFileDecoder`); and all runtime file reads are unified on the `FileShare.ReadWrite | FileShare.Delete` sharing mode.
  * Removed unnecessary string, boxing, and IL2CPP marshalling allocations from the hot paths of chart injection, double judgment, sorting, scene preloading, the OnGUI overlay/judgment bar, the HP bar styler, touch input, offsets, and skin injection; release and documentation consistency are verified automatically with `tools/release.ps1` (including PowerShell 5.1 stderr isolation) and `tools/check-code-reference.ps1`.

---
## ✅ Verified Results

Based on the latest run log (`Latest.log`), the items below have been confirmed to work correctly.

| Feature | Status |
|---|---|
| Dynamic injection of the custom tag (tag index `1999`, album `1999-0`) | ✅ Done |
| Binding songs to the custom tag | ✅ Done |
| `m_MaxAlbumUid` performance optimization patch | ✅ Done |
| **`MusicInfo.GetLocal` & `DBConfigLocalALBUM` localization hooks (returning `LocalALBUMInfo`)** | ✅ Done (v0.9.3) |
| **Fixed the bug where the song list was not shown when selecting the experimental album (custom tag), plus dynamic tag injection** | ✅ Done (v0.9.3) |
| Real-time song title override (`PnlStage`) | ✅ Done |
| Real-time artist name override (`PnlStage`) | ✅ Done |
| Additional text override on the preparation screen (`PnlPreparation`) | ✅ Done |
| Reflection scan of which `MusicInfo` properties are writable | ✅ Done |
| Confirmed the limits of overriding the UID alone and settled on proper registration | ✅ Done |
| In-memory chart rebuilding without native hooks | ✅ Done |
| **Dynamic replacement of the ALL PERFECT! banner with font/outline applied** | ✅ Done |
| **Per-feature toggle control via ModConfig (`MelonPreferences.cfg`)** | ✅ Done (v0.9.3) |
| **In-game key input overlay (`InputOverlay`) & judgment bar (`JudgmentBar`) display** | ✅ Done |
| ~~Real-time character/skin hot-swap with the `P`/`O` hotkeys (`RealTimeSwapper`)~~ | 🗑️ Removed (officially added to vanilla on 2026-09-25) |
| **Runtime texture/atlas injection for Spine custom skins (`Spine/`)** | ✅ Done |
| **Autoplay (`AutoPlay`) and force All Perfect (`ForcePerfect`) patches** | ✅ Done |
| **Offline sandbox control via flag file** (read once at startup) | ✅ Done |
| **Real-time BGM hot-swap on the song select and preparation screens (OGG from the song folder)** | ✅ Done |
| **Custom song cell/disc album art injection from a local `cover.png`** | ✅ Done |
| **Saving virtual song play records (accuracy, score, max combo, full combo) to local JSON and showing them on result/record cards** | ✅ Done |
| **Restored mobile-only touch control panel (`PnlInputMobile`) and mouse/touch battle input bridge** | ✅ Done ([details](docs-en/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)) |
| **Discord Rich Presence (real-time song title/status on your Discord profile)** | ✅ Done ([details](docs-en/guides/DISCORD_RICH_PRESENCE.md)) |
| **UMPC hardware auto-detection and global log-level lag optimization** | ✅ Done (v0.10.0, [details](docs-en/guides/LOGGING_AND_TROUBLESHOOTING.md)) |
| **Independent BMS chart per difficulty (info.txt) and separate play records per difficulty** | ✅ Done (v0.12.0) |
| **Stronger game update resilience (full switch to nameof, partial application of multi-target patches, dynamic setter method fallback, JIT isolation)** | ✅ Done (v0.12.1) |
| **Prevention of native resource leaks in long play sessions (BGA video quad, cover LRU, safe release of retired clips)** | ✅ Done (v0.12.1) |


---

## 🔮 RoadMap

* **Done**: Dynamic injection of the custom tag category and binding songs to it
* **Done**: Real-time UI override of song title, artist, and level designer
* **Done**: Confirmed that overriding the UID alone causes a mismatch between the UI and `MusicInfo`, and documented the proper registration approach
* **Done**: Registered in the game's DB store so that a custom UID such as `1999-0` returns the injected `MusicInfo` from `GetMusicInfoFromAll` lookups
* **Done**: Offline sandbox control via a flag file with Korean keys (applied at startup; changes require a restart)
* **Done**: Successfully intercepted `MusicButtonCell` song cell data ➡️ implemented song cell cover injection and custom album sorting/reordering
* **Done**: Implemented a custom chart loader that reads notes in real time from an external BMS file when a custom song is selected, producing a truly playable custom chart (with live file watching and hot reload)
* **Done**: Implemented real-time hot-swap loading of custom BGM (.ogg) for virtual songs on the song select/preparation screens
* **Done**: Dynamic injection of custom song cell/disc album art by decoding a local `cover.png` file and caching it per UID
* **Done**: Recording virtual song play data (accuracy, score, max combo, full combo) to local-only JSON (`record/{song folder name}_{difficulty}.json`, matched by chart fingerprint) without damaging the unmodded save, and showing it on the result screen, record cards, and the song select screen (grade/rank image display is on hold)
* **In progress**: **Scanning new UIDs/NoteTypes of special gimmick songs and extending the custom BMS mapping**
  * Analyzing new note UIDs and NoteTypes (>17) of official gimmick songs through the `[OfficialSceneContext]` unregistered note detector (`LogUnregisteredOriginalChartNotes`).
  * **Representative gimmick songs targeted:**
    - 🎵 `ペロペロ in the Universe` - 立秋 feat.ちょこ
    - 🎵 `Saishuu kichiku imouto Flandre-S` (最終鬼畜妹フランドール・S) - ビートまりお
    - 🎵 `Spider's Thread` (蜘蛛の糸) - kikuo×cosMo@Bousou-P feat.kagenui hana
    - 🎵 `喵斯摇 (feat. 春哥，渊神)` (Pero Shake) - DJ怪哥/DJ鹏哥
    - 🎵 `Ruler Of My Heart` (VIVINOS - 'Alien Stage Pt5') - STUDIO LICO
    - 🎵 `Nyan Cat` - daniwell
    - 🎵 `Cubibibibism（きゅびびびびずむ）` - KAngel (Needy Streamer Overload)
  * **Plan:** Port the newly found special notes (Note Freeze, RGB Split glitch, Old TV CRT, Pixelate, Grayscale, Wave Shader, Quiz Question, etc.) into the BMS parser and the `#WAV` mapping table, and officially support them so they can be fully used as gimmick notes in custom charts.
* **Planned**: Extend cinematic camera/HUD effects by detecting events on specific BMS channels, such as background blur and forcing the Fever trigger
* **On hold**: Custom song dialog (Dialog) injection — verified up to a working prototype, but removed from the main mod after reprioritization. The hook points, measured style values, and known parsing pitfalls are preserved in [DIALOG_INJECTION.md](docs-en/experiments/DIALOG_INJECTION.md).
* **Removed**: FavGirl real-time character/skin swap (`P`/`O` hotkeys) — officially added to vanilla in the 2026-09-25 update, so the mod no longer needs it. The last code that included it can be seen in commit `42440fb`.


### Purpose of the DLC metadata cleanup

Virtual songs and virtual albums are shallow clones of unmodded objects, so product-identifying metadata of the clone source, such as `needPurchase` and `pay_ids`, can be inherited along with them. `CleanPurchaseProperties` removes this inherited information **only from the virtual clones created by the mod**, preventing custom content from being mistaken for an original DLC product. (As of game version 6.7.0, such members exist only on albums (`AlbumsInfo`). Songs do not have them, so they are skipped, and `dlc`, which the code also looks for, exists nowhere.)

This processing is not meant to change the original song/album objects, actual DLC ownership, purchase status, or the locking of official content.

However, because `MemberwiseClone()` is a shallow copy, you must check whether sub-objects such as `m_MusicExInfo` and `m_AlbumExInfo` share the same reference as the original. If they are shared references, the sub-objects must also be cloned separately before their identifiers are cleaned up, to reliably avoid changing the original metadata.

---

## 📂 Directory Structure

```text
├── muse dash test/           # C# mod project folder
│   ├── Bms/                  # BMS parser/lexer, WAV code interpretation, note matching, boss swap planner
│   ├── Core/                 # Hardware detection, log level control, exception isolation, touch reading, session/record storage, unified ModConfig settings
│   │   ├── AccuracyMath.cs   # Pure logic for custom song accuracy calculation
│   │   ├── DeviceDetector.cs # Automatic UMPC/handheld hardware detection
│   │   ├── GameBgmSource.cs  # Single lookup of the game BGM AudioSource shared by battle and menu
│   │   ├── GameVersionCheck.cs # Startup warning that checks the game version and GameAssembly.dll size
│   │   ├── ModLogger.cs      # Single gateway for mod logs & dynamic level control
│   │   ├── ModConfig.cs      # MelonPreferences-based control of 16 individual features and LogLevel
│   │   ├── SafeAccess.cs     # Common exception wrapper for diagnostic/defensive property lookups
│   │   ├── TextNormalizer.cs # Automatic normalization that splits English contractions by spacing
│   │   └── ...
│   ├── Integration/          # Discord RPC integration
│   │   └── DiscordPresenceManager.cs
│   ├── Patches/              # Harmony runtime patches (folders by feature; rules: docs/architecture/CODE_REFERENCE.md section 12)
│   │   ├── Infrastructure/   # Patch installer and health check (isolates JIT failures, missing targets, Prepare-disabled patches)
│   │   │   ├── PatchInstaller.cs
│   │   │   └── PatchHealthCheck*.cs
│   │   ├── Common/           # Il2Cpp wrappers, reflection helpers
│   │   │   ├── AlbumsInfoWrapper.cs
│   │   │   ├── Il2CppWrapperBase.cs
│   │   │   ├── ModReflection.cs
│   │   │   └── MusicInfoWrapper.cs
│   │   ├── Chart/            # Custom chart injection (in-memory chart lifecycle, BMS injection, HitPoints installation)
│   │   │   ├── DBStageInfoPatch.cs
│   │   │   ├── DBStageInfoExperimentChart*.cs
│   │   │   └── ExperimentHitPointInstaller*.cs
│   │   ├── Battle/           # In-game battle
│   │   │   ├── StageBattleComponentPatch.cs # Battle lifecycle (load, pause, end)
│   │   │   ├── PnlBattleGameStartPatch.cs   # Battle start: Discord, BGA sync, ghost cache
│   │   │   ├── Scene/        # Scene transitions, boss swap, forced Christmas, note protection on scene swap
│   │   │   │   ├── BossPatch*.cs
│   │   │   │   ├── ChristmasFestivalPatch.cs
│   │   │   │   ├── GameMusicScene*.cs
│   │   │   │   ├── NoteIdentityGuardPatch.cs
│   │   │   │   ├── SceneFlowPatch.cs
│   │   │   │   └── SceneDiagnosticLogger.cs / ScenePatchHelpers.cs
│   │   │   ├── Judge/        # Judgment, accuracy, ALL PERFECT, autoplay, fever
│   │   │   │   ├── AccuracyCalculator.cs
│   │   │   │   ├── AllPerfectJudgePatch.cs
│   │   │   │   ├── AllPerfectSound.cs
│   │   │   │   ├── AutoPlayPatch.cs
│   │   │   │   ├── ChangeFeverValuePatch.cs
│   │   │   │   └── ForcePerfectPatch.cs
│   │   │   ├── Input/        # Mouse/touch input bridge
│   │   │   │   └── MouseTouchBridgePatches.cs
│   │   │   ├── Notes/        # Ghost note alpha, visual correction of note animations
│   │   │   │   ├── GhostNoteAlphaHold.cs
│   │   │   │   └── NoteAnimationSyncPatch.cs
│   │   │   ├── Hud/          # Progress bar, judgment bar, key input overlay, HP bar
│   │   │   │   ├── HpMod/
│   │   │   │   ├── InputOverlay*.cs
│   │   │   │   ├── JudgmentBar.cs
│   │   │   │   └── ProgressBarPatch.cs
│   │   │   └── Result/       # ALL PERFECT banner on the result screen
│   │   │       └── VictoryBannerPatch.cs
│   │   ├── Media/            # Custom BGM, BGA, menu preview, song resources and manifests
│   │   │   ├── AudioManager_PlayBgm_Patch.cs
│   │   │   ├── AudioSource_SetClip_Patch.cs
│   │   │   ├── BattleStartSyncPatch.cs
│   │   │   ├── HwaBattleMediaController*.cs
│   │   │   ├── HwaManifest.cs / HwaManifestLoader.cs
│   │   │   ├── HwaMenuBgmController*.cs
│   │   │   ├── HwaResourceManager*.cs
│   │   │   └── HwaSyncManager.cs
│   │   ├── Menu/             # Menu screens
│   │   │   ├── Home/         # Main menu BGM stop, update notice blocking (always on)
│   │   │   ├── Stage/        # Song select/preparation screens, record and report cards, hidden unlock guide, leaderboard Top 10
│   │   │   ├── Music/        # Song cell cover, title, tags, preview diagnostics
│   │   │   ├── Tags/         # Dynamic virtual album/tag injection (+ Support/)
│   │   │   └── Setting/      # Restored mobile input settings panel (PnlInputMobile)
│   │   ├── Save/             # Cleansing virtual data from saves and protecting the last selection for vanilla
│   │   │   ├── DataManagerSavePatch.cs
│   │   │   └── SaveSelectionGuard.cs
│   │   ├── Sandbox/          # Offline sandbox (toggle for DLC unlock and verification bypass, blocks requests to official servers)
│   │   │   ├── OfflineCustomSandbox.cs
│   │   │   └── OfflineNetworkSandboxPatches.cs
│   │   ├── Skin/             # Spine custom skin (character, note) injection
│   │   │   ├── CustomSkinInjector.cs
│   │   │   ├── NoteSkinInjector.cs / NoteSkinRules.cs
│   │   │   ├── SkinFolderRules.cs
│   │   │   ├── SkinInjectPatches.cs
│   │   │   └── SkinNameProbePatch.cs / SpineActionContract.cs
│   │   └── Diagnostics/      # Observation/logging only (game behavior unchanged): offsets, keysound measurement (F8), result/menu/leaderboard logs
│   │       ├── CollabEndTimeDumpPatches.cs
│   │       ├── DiscordManagerDebugPatches.cs
│   │       ├── GlobalOffsetDiagnostics.cs / HwaChartDiagnostics.cs
│   │       ├── KeysoundProbe*.cs
│   │       ├── OffsetHookPatches.cs
│   │       ├── PnlMenuDebugPatch.cs / PnlRankLoggingPatch.cs / PnlVictoryLoggingPatch.cs
│   │       └── QuizDiagnosticsPatches*.cs
│   ├── Properties/           # AssemblyInfo (assembly metadata and version; MelonInfo/MelonGame are in MainMod.cs)
│   ├── Resources/            # Resources embedded in the DLL (tag_icon.png)
│   ├── MainMod.cs            # MelonLoader entry point (MelonMod)
│   └── muse dash test.csproj # C# .NET 6.0 / Il2CppInterop project file
│
├── docs/                     # Experiment/analysis documents organized by purpose (English: docs-en/, Japanese: docs-ja/, Simplified Chinese: docs-zh-CN/ → docs-en/README.md)
│   ├── README.md             # Table of contents for all documentation
│   ├── getting-started/      # Documents to read first
│   │   ├── MODDING_MINDSET.md          # What really matters in modding
│   │   ├── ANALOGIES.md                # Understanding the mod structure through analogies
│   │   └── MODDING.md                  # Basics of building and integrating the whole mod
│   ├── architecture/         # System structure and code map
│   │   ├── ARCHITECTURE.md             # Maintenance map and summary of core flows
│   │   ├── AUDIT_2026-11-14.md         # Cumulative record of full-audit defects and fixes
│   │   ├── HANDOVER_NOTES.md           # Detailed design intent, measurements, and dead ends
│   │   ├── MOD_SYSTEM_BLUEPRINT.md     # Integrated system blueprint and technical specification
│   │   ├── CODE_REFERENCE.md           # Detailed reference analysis of the C# patch code
│   │   └── CAST_AND_CUSTOM_TAG_GUIDE.md # Guide to custom tags and cast control
│   ├── archive/              # Past performance and code review snapshots
│   ├── guides/               # Creation, configuration, and operation guides
│   │   ├── CHECKLIST.md                # Checklist to avoid mistakes before code changes and releases
│   │   ├── CUSTOM_CHART_GUIDE.md       # Custom chart environment guide
│   │   ├── CUSTOM_SKIN_GUIDE.md        # Spine character/note custom skin guide
│   │   ├── NOTE_REFERENCE.md           # Note reference tables (type, UID, prefab, boss behavior)
│   │   ├── GIMMICK_NOTES.md            # Reference of 45 gimmick notes (screen effects, quizzes, etc.)
│   │   ├── SCENE_CHANGE_NOTES.md       # How to write background (scene) change notes
│   │   ├── DT_RECOMMENDED_TABLE.md     # Recommended dt table per note family and correction rules
│   │   ├── BMS_PARSING.md              # BMS chart data analysis and parsing specification
│   │   ├── MOBILE_TOUCH_AND_INPUT_GUIDE.md # Specification for mobile touch restoration and the mouse/touch bridge
│   │   ├── OFFLINE_CUSTOM_SANDBOX_GUIDE.md # How to set the offline sandbox flag
│   │   ├── DISCORD_RICH_PRESENCE.md    # Discord Rich Presence integration specification
│   │   └── LOGGING_AND_TROUBLESHOOTING.md # Log analysis and troubleshooting guide
│   ├── experiments/          # Experiment records per feature (20 in total → docs-en/README.md)
│   │   ├── NOTE_EXPERIMENTS.md         # How to experiment with custom notes
│   │   ├── BOSS_EXPERIMENTS.md         # Guide to the real-time boss swap gimmick
│   │   ├── SCENE_BACKGROUND_SWAP.md    # How scene background swapping works
│   │   └── UID_INJECTION.md            # Proper registration of custom UIDs and the UI selection flow
│   ├── muse-dash-2/          # Analysis in preparation for the sequel
│   │   ├── MUSE_DASH_2_SPECULATIVE_GUIDE.md # Analysis guide in preparation for Muse Dash 2
│   │   └── MD2_TAG_RETARGET_MAP.md     # Tag retargeting map analysis
│   └── inferred_game_code/   # Reverse-inferred original game code based on decompilation and measurements
│
├── muse dash test.LogicTests/ # Test project that verifies only pure logic (BMS parser, etc.) without the game
│
├── SignatureDumper/          # Tool that dumps the game's Il2Cpp assemblies as signature stub .cs files (output goes to the gitignored Decompiled/)
├── scripts/                  # Progress reset (reset_progress.bat), scene structure survey (scene_survey.py)
├── tools/                    # Release automation (release.ps1), code reference cross-check (check-code-reference.ps1)
│
├── build.bat                 # Script that automatically locates MSBuild and builds/deploys the mod file (DLL)
├── CHANGELOG.md              # Changelog by version (source of the tools/release.ps1 release notes)
├── run-logic-tests.bat       # Script that runs the BMS logic tests
└── README.md                 # This project's introduction file
```

---

## ⚙️ Configuration (mod feature settings)

After you run the game once, the `[muse-dash-custom-chart-features]` category is created automatically in the `UserData/MelonPreferences.cfg` file in the Muse Dash installation directory. You can control each feature individually by setting its entry to `true`/`false`.

| Setting key (Entry) | Default | Description |
|---|---|---|
| `EnableCustomChart` | `true` | Enables the custom chart loader, in-memory BMS injection, and installation of HitPoints prefabs for experimental charts |
| `EnableCustomTag` | `true` | Registers the "Experimental mode" custom tag, virtual albums, and virtual songs on the song select screen. When turned off, the tag is not created and the song select screen is the same as vanilla (takes effect after restarting the game; confirmed on real hardware on 2026-11-21). Turning off `EnableCustomChart` does not remove the tag, so turn this off separately |
| `EnableHiddenGuide` | `true` | Shows hidden chart unlock conditions on the song select screen (e.g. tap the Master button repeatedly). To toggle it during play, use `히든해금표시` (show hidden unlock) in `config.txt` (both must be on for it to show) |
| `EnableInputOverlay` | `true` | Shows the in-game real-time keyboard input overlay HUD |
| `EnableJudgmentBar` | `true` | Shows the judgment timeline visualization graph UI at the bottom of the screen |
| `EnableDiscordRPC` | `true` | Real-time status integration with Discord Rich Presence. When turned off, both `DiscordPresenceManager` sending and the `DiscordManagerDebugPatches` status interception hooks are disabled ([details](docs-en/guides/DISCORD_RICH_PRESENCE.md)) |
| `EnableHpTextMod` | `true` | Shows the text watermark on the battle HP bar |
| `EnableAPMod` | `true` | All Perfect banner and result screen handling. When turned off, only the ALL PERFECT gold banner replacement is skipped; the accuracy calculation override, stage end display, and custom song record saving work regardless of this value (battle media is not cut off at the victory banner and stops at `End`/`Exit`/`Release`) |
| `EnableAllPerfectSound` | `true` | Mutes the default full combo sound effect (`sfx_full_combo`) when All Perfect is achieved, so it does not overlap with the All Perfect banner sequence |
| `EnableAutoPlay` | `true` | Enables the autoplay patch |
| `EnableForcePerfect` | `true` | Enables the All-Perfect parameter mode (forced perfect judgments) |
| `EnableBattleMedia` | `true` | Enables the battle custom BGA video/media player |
| `EnableSpineSkin` | `true` | Enables runtime texture/atlas injection for Spine custom skins |
| `EnableMobileTouch` | `true` | Enables the mobile touch control mode and the mouse-to-touch bridge. To actually work, `모바일터치조작=true` (mobile touch control) in `config.txt` is also required (default `false`; both must be on) |
| `EnableAgingCurve` | `true` | Enables the hooks for the aging curve diagnosis fun mode. To actually show the result card, `에이징커브진단=true` (aging curve diagnosis) in `config.txt` is also required (default `false` since v0.17.12) |
| `EnableQuizDiagnostics` | `false` | Outputs diagnostic logs of the method call flow for the `84-0` quiz and question-mark notes (`001101`/`001102`) (with the default `false`, the hooks are not installed) |
| `EnableVerboseLog` | `false` | Detailed diagnostic log output (raises to Verbose when `LogLevel` is `Auto`). If a UMPC is detected, `Auto` becomes `Error` regardless of this value |
| `ForceChristmas` | `false` | Forces the Christmas-themed background, boss, and note skin conditions on official songs and the global `BattleHelper.isChristmas` entry (for custom songs, each song's `info.txt` setting takes precedence) |
| `EnableFrameRateLock` | `true` | Locks VSync and the target frame rate to the two values below and **keeps them in sync with the game's "Display" settings** (v0.18.0). When the game starts, these values are written into the game settings so the settings screen shows them too, and if you change the frame rate or VSync on the game's screen, that value is saved to this file. Even if the game changes the frame rate (including the 60fps cap of `FrameRateLimiter`), it is overridden again. When turned off, the game settings are followed (takes effect after restarting the game) |
| `FrameRateLockVSync` | `true` | Turns VSync on when locking. When on, Unity follows the **monitor refresh rate** instead of the target frame rate (120fps on a 120Hz screen, 60fps on a 60Hz screen). Set `false` to bind exactly to `LockedFrameRate` |
| `LockedFrameRate` | `120` | Target frame rate (fps) to lock to. 0 or less means unlimited. The game screen offers 60, 120, 240, and unlimited; other values (e.g. 144) are applied, but the screen shows a different value (one warning line at startup) |
| `LogLevel` | `Auto` | One of `Auto`, `Silent`, `Error`, `Warning`, `Info`, `Verbose`. For detailed behavior, see [LOGGING_AND_TROUBLESHOOTING.md](docs-en/guides/LOGGING_AND_TROUBLESHOOTING.md) |

> The `Enable*` entries in the table above are **MelonPreferences (master switches for whole features)**, which are separate from **`save custom key/config.txt`** (key overlay, judgment bar, autoplay, force perfect, no fever charge, Cinema, Cinema sound (BGA video sound, off by default), ghost notes, apply Christmas to official songs too, character custom skins, mobile touch, hidden unlock display), which takes effect within about one second when you edit and save it in Notepad during play. When the same feature has two switches, **both must be on** for it to work (e.g. judgment bar = `EnableJudgmentBar` + `판정바표시`).

## ⚠️ Caveats when using an account (online)

* **Autoplay (`오토플레이=true`), force perfect (`강제퍼펙트=true`), and no fever charge (`피버충전금지=true`) apply not only to custom songs but also to official songs.** This mod does not separately block manipulated judgments from reaching score upload, and it has not been checked whether they are actually uploaded. Since this can affect online leaderboards and your account, disconnect from the internet or play offline while using these features.
* **When the offline sandbox (`OFFLINE_SANDBOX.txt`) is turned on**, the game responds as if you owned all DLC, and DLC verification is bypassed. The [sandbox guide](docs-en/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) also warns that if this is checked against the server's purchase history, your account or leaderboard standing may be sanctioned. It is off by default.
* Records for custom songs (`1999-*`) are stored separately in the `record/` folder rather than in the game save, and virtual song entries are filtered out right before saving. Even so, backing up your save file is recommended.

> **Removed settings (FavGirl)** — Real-time character/skin swapping was officially added to vanilla in the 2026-09-25 update, so it was removed from the mod.
> The items below, created by earlier versions, are no longer read by any code, so they are harmless if left in place and safe to delete.
>
> * The `EnableRealTimeSwap` key in `MelonPreferences.cfg`
> * The `[muse-dash-custom-chart]` category in `MelonPreferences.cfg` (`favGirl`, `conditionalHideScoreDetails`)
> * The `skins/` folder in the game folder (`skins.txt`). It is separate from the `skin test/` folder used for Spine custom skins, so do not confuse the two.

---

## 🚀 Quick Start (build and install)

### What you need

* **Muse Dash with MelonLoader installed**: the mod project directly references `MelonLoader\net6\*.dll` and `MelonLoader\Il2CppAssemblies\*.dll` in the game folder. You must run the game once with MelonLoader so that `Il2CppAssemblies` is generated (documentation and comments are based on MelonLoader 0.7.3).
* **.NET SDK**: the mod targets `net6.0` and uses C# 11 (`LangVersion 11`), so the .NET 7 SDK or later is required; the logic tests target `net8.0`, so **the .NET 8 SDK or later is recommended**. `build.bat` additionally looks for Visual Studio's MSBuild (if it is not available, use `dotnet build`).
* **Setting the game path**: the default is `H:\muse dash hwa` from the author's environment. If your game is somewhere else, specify it in one of the two ways below.
  * `dotnet build`: `-p:GamePath="D:\Steam\steamapps\common\Muse Dash"`
  * `build.bat`: set the environment variable `GAME_PATH` before running it (`set GAME_PATH=D:\Steam\steamapps\common\Muse Dash`)

### Build

Running `build.bat` in the project root automatically finds MSBuild on your system, builds the mod, and then deploys it to the `Mods` folder in the game path and validates it, all in one go. (Add `release` to `build.bat` for a Release build; it ends with `pause`, so it will stop when used in automation.)

```powershell
# For a manual build (add -p:GamePath if the game path is not the default)
dotnet build "muse dash test\muse dash test.csproj" --configuration Debug -p:GamePath="D:\Steam\steamapps\common\Muse Dash"
```

* **Build output**: `muse dash test/bin/Debug/net6.0/muse-dash-custom-chart.dll` (or `bin/Release/net6.0/muse-dash-custom-chart.dll` for a Release build)
* **Install location**: the `Mods/` directory in the Muse Dash installation folder. **`dotnet build` also copies the file to this folder automatically when the build finishes** (`DeployToMods` in the csproj). If the copy fails, a `배포 실패` ("deployment failed") warning is printed instead of `[AutoDeploy] Successfully deployed`. Even so, check with your own eyes that the file is actually in the folder after building ([CHECKLIST.md](docs-en/guides/CHECKLIST.md)).
* `Mods/` must contain **only one** DLL of this mod. MelonLoader loads every `.dll` in the folder.

---

## 🧪 Logic tests

The mod itself references the IL2CPP assemblies (`Il2CppAssemblies`), so it cannot be loaded outside the game.
Instead, only the pure logic that does not depend on the game (all of `Bms/`, `HwaManifestLoader`, offset judgment, `DBStageInfoExperimentChart.Schema`, `ScenePatchHelpers`, from `Core/`: `AccuracyMath`, `AgingCurveAnalyzer`, `AgingCurveModels`, `ForcePerfectRules`, `JudgmentBarRules`, `OfflineSandboxRules`, `CustomRecordStore.Serialization`, `PlayRecordMerge`, `RecordArchive`, `ChartFingerprint`, `CustomQuizQuestionParser`, `GameVersionCheck`, `LogFormatRules`, `TextFileDecoder`, `TextNormalizer`, `MusicDecimalText`, `SongAudioFiles`, `HiddenUnlockText`, `FileStampCache`, `AtomicFile`, `EmbeddedResource`, `FeatureGuard`, `CustomContentIds`, `SaveSelectionRules`, `TagRefreshRules`, `SafeAccess`, `UnlockAllMasterGuard`, `ModInfo`, `ModLogger`, `ModLogMessageHandler`, and from `Patches/Skin/`: `NoteSkinRules`, `SkinFolderRules`) is **source-linked** into a separate test project and verified without the game. (Currently 325 tests. It uses its own runner, so run it with the command below rather than `dotnet test`; it also runs on every push/PR in GitHub Actions CI [`.github/workflows/logic-tests.yml`](.github/workflows/logic-tests.yml).)

```powershell
.\run-logic-tests.bat
```

```powershell
# Run only specific tests (partial name match)
.\run-logic-tests.bat BmsWavParser
```

* **What is verified**: `BmsParser` (header/channel → lane/tick and time calculation), `BmsWavParser` (UID `zzxxyy` → NoteType and boss action mapping), `BmsDtTable` (recommended dt table and correction log format), `BmsBossSwapPlanner` (out→in boss swap), `BmsNoteMatcher` (hold/masher pair matching), `BmsChartSet` (per-difficulty charts and host substitution), `AccuracyMath`, `CustomRecordStore.Serialization`, `GameVersionCheck`, `TextNormalizer`, `NoteSkinRules`/`SkinFolderRules`, and more
* **No external packages**: it works with just `dotnet run` and no NuGet dependencies, and `MelonLogger` is replaced with a stub.

---

## 🤝 Contributors

* **[Hwa-young-wang](https://github.com/magjangin)** - Lead Modder / Admin
* **[Gemini/Antigravity](https://gemini.google.com)** - AI Coding Assistant
* **[Claude](https://anthropic.com)** - AI Coding Assistant
* **[Codex](https://openai.com)** - AI Coding Assistant
