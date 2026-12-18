[한국어](../../docs/guides/LOGGING_AND_TROUBLESHOOTING.md) · [English](LOGGING_AND_TROUBLESHOOTING.md) · [日本語](../../docs-ja/guides/LOGGING_AND_TROUBLESHOOTING.md) · [简体中文](../../docs-zh-CN/guides/LOGGING_AND_TROUBLESHOOTING.md)

> This is a translation of the Korean document.

# Logging & Troubleshooting Guide

This document explains how to read the logs output by the mod and where to look first when an issue occurs.

## Logs to Check First

During testing, check these logs first:

```text
[PatchInstaller] 패치 클래스 N개를 적용했습니다.
[PatchHealth] 패치 대상 N개 전부 정상 해석되었습니다.
모드가 로드되었습니다.
[Config] 설정 적용 | 활성 옵션: 판정바, 시네마, ...
[CustomSong] 커스텀 곡 N곡 로드 완료 (채보 M곡)
[Chart] 커스텀 곡 주입 ▶ 「제목」 (uid, 폴더: 폴더명) | Master | 채보: chart.bms (N노트)
[Media] 레디·고 감지, 커스텀 미디어 주입을 시작합니다 ▶ 「제목」 (uid, 폴더: 폴더명)
[Media] 배틀 BGM 주입 ▶ 「제목」 (uid, 폴더: 폴더명) | 파일: bgm.ogg (m:ss)
[Media] 배틀 BGA 준비 ▶ 「제목」 (uid, 폴더: 폴더명) | 파일: bga.mp4
Il2Cpp.Boss.InitBossObject: ... 적용 -> name=..., scene=...   (when the chart has a boss)
```

If all of these lines appear, the mod loaded normally and most chart/boss hooks are active. All lines above print at the default log level (`Info`). **Lines such as `씬이 로드되었습니다`, `[ExperimentChart] 적용 건너뜀`, `실험 노트 추가:`, and `PnlPreparation.OnEnable: 곡 이름=…` only print when `LogLevel = "Verbose"`** (see "When Logs Are Too Verbose" below), so do not assume failure just because they are absent. On devices detected as UMPCs, `LogLevel = "Auto"` resolves to `Error`, so almost none of the lines above appear.

## Meaning of Each Log

| Log | Level | Meaning |
| --- | --- | --- |
| `[PatchInstaller] … 패치를 걸지 않았습니다` | Warning | Because of a game update, that patch body does not compile against the current game build. The trailing exception message names the missing member. |
| `[PatchInstaller] … 클래스 단위 적용이 실패해 메서드별로 다시 걸었습니다` | Warning | Compilation and target resolution passed, but Harmony failed while applying at the class level (e.g., original parameter names changed). Partially applied hooks were rolled back and re-applied per method so only the failing method is skipped. The reason is in parentheses. |
| `[Sync.BGA] 음악 시작에 맞춰 BGA 재생 시작` / `오차가 커서 시크` | Info | Per-song summary line indicating BGA playback started aligned to BGM / warning sign that drift exceeded 0.5s and forced a seek. The 30-second `최근 30초 BGA-BGM 오차` summary is **Verbose** (since 2026-11-23). |
| `[GameVersion] 게임 6.7.0 (검증 버전과 같음)` | Info | Running game version and MelonLoader version (`0.7.3`) match the environment in which the mod was verified in-game. If the game version, `GameAssembly.dll` size, or MelonLoader version differs, this changes to a Warning and you should check [CHECKLIST.md](CHECKLIST.md) Section 5. |
| `모드가 로드되었습니다.` | Info | MelonLoader loaded the DLL cleanly. |
| `[CustomSong] 커스텀 곡 N곡 로드 완료 (채보 M곡)` | Info | Single-line `hwa/` scan summary at startup. Per-song `[uid] 채보 등록:` lines are **Verbose**. |
| `씬이 로드되었습니다` | **Verbose** | A Unity scene transition was detected. |
| `DBStageInfo.SetRuntimeMusicData 호출됨` | **Verbose** | The game built runtime chart data (also logs for official songs; at default level, only custom songs emit the `[Chart] 커스텀 곡 주입` line below). |
| `[Chart] 커스텀 곡 주입 ▶ …` / `[ExperimentChart] 적용 시작`·`건너뜀` | Info / **Verbose** | Info prints 1 summary line with custom song title, UID, folder, difficulty, BMS file, and note count on battle entry; internal decision reasons, original index details, and vanilla skips are **Verbose**. |
| `[ExperimentChart.Dt] 'dt를 권장 표로 고치기' 활성화/비활성화` | Info / Warning | Prints how many note `_dt` values were overwritten from `info.txt`, a preview of adjustment candidates when `비활성화` is explicitly set, or warnings for out-of-range `_dt` values ([DT_RECOMMENDED_TABLE.md](DT_RECOMMENDED_TABLE.md)). |
| `실험 노트 추가` | **Verbose** | One note was actually inserted into `MusicData` (Verbose-only because it logs once per note). |
| `[Media] 배틀 BGM 주입 ▶ …` / `배틀 BGA 준비 ▶ …` | Info | Prints 1 line each for the song label and the loaded `.ogg` (duration) / `.mp4` filename injected into battle. |
| `PnlPreparation.OnEnable: 곡 이름=…`, etc. (`LogCompact`) | **Verbose** | Song info read on the preparation screen. The old `PnlStage.ChangeFinalMusic` log from older docs no longer exists. |
| `Boss.InitBossObject 호출` | **Verbose** | Actual boss object initialization started (moved to Verbose because it fires on every mid-battle boss swap). |
| `Boss.InitBossObject: … 동적 보스 매핑 적용` | Info | Boss name/scene was chosen from the first `in` note in the BMS. |
| `Boss.InitBossObject: 변경 건너뜀` | **Verbose** | Round without custom chart injection (e.g., official song), so left untouched. |
| `Boss.InitBossObject 완료` | **Verbose** | Boss name/scene selection finished. |

## When Notes Do Not Appear

### 1. Check Whether `실험 노트 추가` Prints

First set `LogLevel = "Verbose"` so this line appears. If it still does not print, `DBStageInfo.SetRuntimeMusicData` may not have been called yet, custom charts may have been skipped for that song (`[ExperimentChart] 적용 건너뜀`), or there may be a syntax issue in the `ExperimentNotes` array. (`ExperimentNotes` is only used when the song has no BMS. For BMS songs, look for `[ExperimentChart.Bms] BMS 변환 완료`.)

Where to inspect:

```text
muse dash test/Patches/Chart/DBStageInfoPatch.cs
```

What to check:

- Whether the desired entry is in `ExperimentNotes`
- Whether a trailing comma was missed
- Whether `StartTick` falls within the playable section
- Whether `SourceNoteIndex` is within the bounds of the original list

### 2. Check `uid`, `type`, `pathway`, and `prefab` in the Log

Example:

```text
실험 노트 추가: 공중 일반 #1/1, objId=1, tick=15, dt=1.47, showTick=13.53, speed=5, uid=051004, type=1, pathway=1, prefab=051004_air_nor_1
```

Checklist:

| Field | Check |
| --- | --- |
| `uid` | Is it the intended UID? |
| `type` | Does it match the note kind? |
| `pathway` | Is ground/air (`0`/`1`) right? |
| `prefab` | Does it match an actual resource name? |
| `dt` | Is it unexpectedly `0` or overly large? |
| `showTick` | Is `tick - dt` the intended spawn time? |

### 3. Check Whether Only `Uid` Was Changed

Changing only the UID can let appearance or behavior inherit from the template note. Usually it is safer to align all of these together:

- `Uid`
- `NoteType`
- `Pathway`
- `PrefabName` if needed
- `KeyAudio` for hearts / music notes
- `Length` for long notes / sandbags

## When Long Notes Behave Strangely

A long note is not a single note; it spans multiple rows (start, middle, end). Setting only `NoteType=3` without `IsLong=true` can produce incomplete structure.

Valid example:

```csharp
new ExperimentNoteSpec
{
    Label = "롱 테스트",
    Uid = "050201",
    NoteType = 3,
    Pathway = 0,
    IsLong = true,
    StartTick = 25.0,
    Length = 2.0
},
```

What to check:

- Is `IsLong=true` set?
- Is `Length` greater than `0`?
- Does `StartTick + Length` fall inside the playable section of the song?
- Do both start and end appear in the log?

## When Sandbags / `type 8` Behave Strangely

Unlike long notes, sandbags use a single-slot structure with duration. Use `IsMul=true` instead of `IsLong=true`.

Valid example:

```csharp
new ExperimentNoteSpec
{
    Label = "샌드백",
    Uid = "020401",
    NoteType = 8,
    Pathway = 0,
    IsMul = true,
    StartTick = 32.0,
    Length = 1.2
},
```

## When the Boss Does Not Appear

Split boss debugging into two stages:

### 1. Did the Boss Action Trigger Get Injected?

For BMS charts, an entrance note (last 4 digits of WAV UID `0101`, e.g., `010101_…wav`) must exist in the chart; for BMS-less songs, `ExperimentNotes` in `DBStageInfoPatch.cs` (`Patches/Chart/`) must include `BossAction="in"`.

`ExperimentNotes` example:

```csharp
new ExperimentNoteSpec
{
    Label = "보스 등장",
    Uid = "050101",
    NoteType = 0,
    Pathway = 0,
    BossAction = "in",
    StartTick = 15.0
},
```

Values to verify in the log:

```text
prefab=empty_000
type=0
dt=0
showTick=15
```

`empty_000` is an action trigger, not a boss model. It is normal for it not to look like a visible note on screen.

### 2. Was the Actual Boss Prefab Swapped?

The boss name and scene are determined by the first `in` note in the BMS chart ([BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs)).

Logs:

```text
Il2Cpp.Boss.InitBossObject 호출: name=..., scene=..., isLast=..., instance=...
Il2Cpp.Boss.InitBossObject: BMS 첫 'in' 노트를 통한 동적 보스 매핑 적용 -> name=0601_boss, scene=6
```

`호출` and `변경 건너뜀` only print at `LogLevel = "Verbose"`. If Info shows no `… 매핑 적용` or `완료`, switch to Verbose. Seeing only `변경 건너뜀` means custom charts were not active for that play; seeing neither means the BMS has no valid `in` boss note (`BossName`/`BossScene`) (the old static `BossRewriteRules` fallback array has been removed).

## When Song Title / Artist Do Not Update

Song title, artist, and level designer display prioritizes `info.txt` (manifest) in the `hwa` song folder, and `PnlMusicOverride.cs` (`Patches/Menu/Music/`) writes those values onto the UI text components. To change a title, edit `커스텀곡제목`/`커스텀아티스트`/`레벨디자이너` in `info.txt` rather than code. Only when manifest lookup fails entirely do the fallback constants in `PnlMusicOverride` (`ExperimentTitle = "Custom Chart"`, etc.) appear (`EnableSongTitleExperiment` is a constant `true`, not a toggle switch).

What to check:

- Under `LogLevel = "Verbose"`, whether `[SongTitleOverride] 화면 텍스트 적용(WRITE)` is logged
- Whether `info.txt` was read (at Info, `[HwaResourceManager] 커스텀 곡 폴더 N개 로드 완료` 1-line summary + unknown key warnings; per-song `[uid] 채보 등록:` and all parsed fields appear in the `manifest 파싱 완료` line under `LogLevel = "Verbose"`)
- Whether the text lives under a differently named child object

The song select screen and prep screen can use different UI hierarchies. If one screen updates and the other does not, you may need to add a candidate object name for that screen.

Candidate name arrays:

```csharp
TitleTextObjectNames
ArtistTextObjectNames
LevelDesignerLabelTextObjectNames
LevelDesignerNameTextObjectNames
```

## When Audio Clip Names Look Wrong

Right after `PnlStage.ChangeMusic`, the clip may still look like the previous song or menu BGM. Trust the prep-screen logs more (printed only under `LogLevel = "Verbose"`):

- `PnlPreparation.GameStart: 곡 이름=…, 음악 클립=…`
- `PnlPreparation.OnBattleStart: …`
- `PnlPreparation.OnEnable: …` / `…Delay` (retries after 0.25s and 1s)

(The `PnlStage.ChangeFinalMusic` log mentioned in older docs no longer exists in code.)

Audio clip lookup uses two paths:

1. Searching fields/properties on the panel instance for `AudioClip` or names like `musicClip`, `demoMusic`, `bgm`, `audio`
2. Finding a playing or music-like clip on an `AudioSource` in the scene

Click sounds and SFX are excluded by filtering out names containing `click`, `sfx`, or `button`.

## When Accuracy Calculation or All Perfect Banner Behaves Strangely

If All Perfect detection or the gold banner on the result screen fails to trigger, check the logs and settings below:

> [!NOTE]
> **When `EnableAPMod = false` (`MelonPreferences`), only the `"ALL PERFECT !"` gold banner swap and `AddScore`/`IsFullCombo` hooks are skipped.** Custom chart accuracy overrides (`GetAccuracy`/`GetTrueAccuracy`/`GetTrueAccuracyNew` patches and `ActiveTarget` capture), stage-end cleanup (`HywStageManager.MarkStageEnded`), and **custom song record saving (`CustomRecordStore.SaveResult`)** continue working normally even when `EnableAPMod` is disabled.

### 1. Check Accuracy Debug Logs
Because this logs on every `GetAccuracy` call, it only appears when **`LogLevel = "Verbose"`** (see "Manual Log Level Configuration" below). Switch to Verbose and verify that a line like this prints at the end of a play:
```text
[APMod.Debug.Accuracy] m_MusicCount=0, m_PerfectResult=351, m_GreatResult=0, m_MissResult=0, m_CoolResult=0, m_HitCount=351, m_LongPressCount=10, m_LongPressHitCount=10, m_EnergyCount=0, GetAccuracy()=0.854000, GetTrueAccuracy()=0.914062, GetTrueAccuracyNew()=0.854015
```
* **What to verify**:
  * All Perfect requires `m_GreatResult`, `m_MissResult`, and `m_CoolResult` to be `0` and actual accuracy (`GetTrueAccuracyNew()`) to be 100% (if reflection fails after a game update, counts become `AccuracyMath.UnreadableJudgeCount` = `-1` so it is never misjudged as AP, and only normalized to `0` when writing save records).
  * Cross-check under `LogLevel = "Verbose"` that per-note-type counting worked properly via `[APMod.Accuracy] Custom chart note counts: Standard=..., Gears=..., Hearts=..., BlueNotes=...`.

### 2. Check HUD Font Caching
To draw the gold banner on All Perfect, the in-game main score font (`LuckiestGuy-Regular_150_115`) must be cached dynamically:
```text
[APMod.Debug.Font] HUD 폰트 캐싱 시도 시작 - ...
[APMod.Debug.Font] 일반 폰트 획득 완료: 'LuckiestGuy-Regular_150_115'
```
* **Symptoms**: Vanilla `"FULL COMBO"` banner appears instead, or the gold text's outline/styling breaks.
* **Resolution**: Check whether an early query ran before `PnlBattle.instance.currentComps.scoreValue` became active in-game, and verify that the font acquisition log printed cleanly at least once.

## When Logs Are Too Verbose (Log Level Control & UMPC Optimization)

Starting in v0.10.0, **automatic hardware detection (`DeviceDetector`)** and **dynamic log-level control (`ModLogger`)** are included.

### 1. Automatic Muting on UMPC Handhelds (Auto Mode)
* **Background**: UMPC handhelds such as ROG Ally, Steam Deck, and Legion Go operate under low-power TDP (15–25W) and shared memory architectures. Console string rendering and disk file I/O during gameplay loops or chart parsing (matching hundreds of holds/sandbags) can cause momentary stuttering / frame drops.
* **Behavior**: When a UMPC is detected at startup, the log level automatically drops to **`Error`** (fatal errors only).
* **Single Gateway (`ModLogger`)**: All mod logs go through `ModLogger.Msg/Warning/Verbose/Error`; anything below the active level skips console rendering and file I/O completely, keeping logs quiet during normal play.
* **Skips String Interpolation Too**: Calling `ModLogger.Msg/Warning/Verbose($"...")` uses a custom interpolated string handler (`ModLogMessageHandler`), which skips building strings and evaluating `{...}` expressions when the level is disabled. Therefore, never put side effects that must always run inside log interpolation holes. (Previously, strings were built before checking the log level, allocating and discarding 125 Verbose strings even under default settings.)
* **Note**: In v0.10.0, global Harmony interception of `MelonLogger` was attempted, but managed method detours failed with NRE on MelonLoader 0.7.3 so muting didn't engage. If your startup log shows `Failed to HarmonyInit PatchAll: muse_dash_test.MelonLoggerInterceptor`, you are on that version; it has since been removed.

### 2. Manual Log Level Configuration (`MelonPreferences.cfg`)
You can edit `LogLevel` directly under `[muse-dash-custom-chart-features]` in `UserData/MelonPreferences.cfg`:

```toml
[muse-dash-custom-chart-features]
LogLevel = "Auto" # "Auto", "Silent", "Error", "Warning", "Info", "Verbose"
```

| Value | Description | Output Scope |
|---|---|---|
| **`Auto`** (default) | Hardware auto-detection | `Error` on UMPC, `Info` on standard PC (or `Verbose` if `EnableVerboseLog=true`) |
| **`Silent`** | Completely muted | Blocks everything including errors, warnings, and messages |
| **`Error`** | Errors only | Prints only fatal exceptions and crash errors |
| **`Warning`** | Warnings + Errors | Prints warnings and errors only |
| **`Info`** | Standard info | Includes basic status updates and state-change messages |
| **`Verbose`** | Detailed diagnostics | Prints all internal debugging details |

### 3. Debug Dump Flags
Below are developer diagnostic switches toggled in code. Leave them at defaults during normal play:

| Location | Default | Description |
| --- | --- | --- |
| `DBStageInfo_SetRuntimeMusicData_Patch.DebugExperimentNotes` (`DBStageInfoPatch.cs`) | `false` | Rebuilding with `true` logs detailed before/after note generation state at Info along with call stacks. |
| `SpineActionContract.DumpEnabled` (`Patches/Skin/SpineActionContract.cs`) | `false` | Rebuilding with `true` dumps battle character action/animation lists as `.txt` into `spine contract/`. When off, the folder isn't even created. |
| `GameMusicScene_InitTimer_Patch` / `GameMusicScene_PreLoadEnemy_Patch` | `ModConfig.EnableCustomChart` + `LogLevel` | `InitTimer` logs `Info` on timer extension and `Verbose` for `PRE frame` / scene segment checks. `PreLoadEnemy` gates scanning strictly behind `EnableDebugLogs => ModLogger.IsLevelEnabled(ModLogLevel.Verbose)`. |

> `DumpMusicList` is a function, not a toggle switch. Only when **`LogLevel = "Verbose"`**, loading official songs scans for unregistered notes (outside scenes 01–12 or special types; for the README's "special gimmick song scan"). `DumpStageBattleComponentProperties`/`DumpStageInfo` mentioned in older docs have been removed from code. `StageBattleMusicDataDump` was unused dead code and deleted. Because dumping all of `StageBattleComponent` via reflection trips the "deep reflection dump" rule in [CHECKLIST.md](CHECKLIST.md), if ever needed you can resurrect it from commit `e896584`'s `StageBattleComponentPatch.cs`, keeping it default-off.

### 4. Missing Keysound Probe (`[KeysoundProbe]`, press `F8` in battle)
An observation-only probe (`KeysoundProbe`) that tracks down why hits sometimes sound like they dropped their keysound. It never alters audio behavior.
* **Verbose-only since 2026-12-10**: Hooks, summaries, and `F8` dumps are only installed when `LogLevel` is `Verbose` (or `EnableVerboseLog = true`). Normally there is zero measurement and zero logging. To enable it, raise the log level and **restart the game** (hook installation is decided at startup). Battle hitch summaries (`[HitchProbe]`) are also Verbose-only for the same reason (changing level takes effect immediately for hitch probe).
* **End-of-battle summary**: Logs one Verbose `[KeysoundProbe]` line per battle covering same-frame dual-hit conflicts (`sameFrameConflict`), failure to reach Unity `AudioSource`, immediate stop after play, etc. (flags `키음 누락 의심 N건` if suspected).
* **Live manual dump (`F8`)**: Pressing **`F8`** mid-battle immediately dumps the last 16 keysound events and current audio source state to the log.

## When Builds Fail

### NuGet.Config Access Error

In sandboxed environments, access to user NuGet config may be denied:

```text
Access to the path 'C:\Users\...\AppData\Roaming\NuGet\NuGet.Config' is denied.
```

In this case, build from a normal PowerShell/terminal or an environment with file access permissions.

### Missing Reference DLL Error

The `.csproj` directly references DLLs in the game installation folder (`$(GamePath)`) using wildcards (no `HintPath`):

```text
$(GamePath)\MelonLoader\net6\*.dll
$(GamePath)\MelonLoader\Il2CppAssemblies\*.dll
```

`GamePath` defaults to `H:\muse dash hwa` from the author's environment. If your game is elsewhere, specify it:

```text
dotnet build "muse dash test\muse dash test.csproj" -p:GamePath="D:\Steam\steamapps\common\Muse Dash"
set GAME_PATH=D:\Steam\steamapps\common\Muse Dash    ← for build.bat (set before running)
```

If the build cannot find reference DLLs, check:

- Whether `GamePath` (or `GAME_PATH`) points to the actual game installation directory
- Whether MelonLoader is installed and the game has been launched once to generate `Il2CppAssemblies`
- Whether both `MelonLoader\net6` and `MelonLoader\Il2CppAssemblies` folders exist

After building, the `DeployToMods` target in `.csproj` copies the DLL into `$(GamePath)\Mods`. On failure (e.g., file lock while game is running), `[AutoDeploy] 배포 실패` is logged, so developing a habit of checking `Mods` visually after building is recommended.

## Basic Verification Order After Changes

1. Build with `dotnet build "muse dash test\muse dash test.csproj"`.
2. Deploy the DLL into Muse Dash's `Mods` folder.
3. Launch the game and verify `모드가 로드되었습니다.` in the log.
4. Check `PnlStage` logs on the song select screen.
5. Start a song and check `DBStageInfo.SetRuntimeMusicData` and `실험 차트 적용 완료`.
6. For note experiments, set `LogLevel = "Verbose"` and verify UID/type/pathway/prefab on `실험 노트 추가` lines.
7. For boss experiments, check `Boss.InitBossObject: … 적용` (`동적 보스 매핑 적용` or `Static 폴백 변경 적용`).
8. **Also exercise the fallback path.** Testing only normal BMS songs leaves fallback paths untouched. Empty the song folder or pick a BMS-less slot and actually enter battle ([CHECKLIST.md](CHECKLIST.md)).

## Errors That Appear to Come From the Game, Not the Mod

Even when red lines appear in the console, the mod may not be the cause. Below are errors investigated and concluded to be base-game issues (or shelved as such). Start here if you see them again:

### Joker Rin + Bad Apple: `GirlActionController.GhostDisappear` NRE (On Hold, 2026-09-27)

**Symptoms** — During play, the error below prints once (or periodically) to the console:

```text
[ERROR] [Il2CppInterop] During invoking native->managed trampoline
System.NullReferenceException: Object reference not set to an instance of an object.
  at DG.Tweening.ShortcutExtensions.DOFloat (UnityEngine.Material target, ...)
  at GirlActionController.GhostDisappear (System.Single dt)
  at GirlActionController.GhostAttack (...)
  at GirlActionController.AttackQuick (...)
  at AttacksController.PlayAttackAnim / ShowAttackEffect / ShowAttack (...)
  at GameLogic.GameTouchPlay.TouchResult (...)
```

**Conditions** — Only occurs when all three match:

- Character: Joker Rin ("Part-Time Warrior" / "The Girl With Two Faces", battle object `thief_girl_battle(Clone)`)
- Song: Bad Apple!! feat. Nomico (`42-0`)
- Input: Hitting a single note on the opposite lane while holding a long note—when the main body is tied up in the hold and the clone hits instead (`GhostAttack`).
  Hold + single note was observed visually during play; logs do not specify which note triggered it, explaining why the first error happened as early as 29s in one run and at 74–75s in another.

**Measurements** (2026-09-27, Game 6.7.0)

| Character | Song | Mod Settings | Result |
| --- | --- | --- | --- |
| Joker Rin | Bad Apple | Normal settings (Force Perfect on) | Error |
| Joker Rin | Bad Apple | Force Perfect off | Error |
| Joker Rin | Bad Apple | All features off (all `Enable*` in `MelonPreferences.cfg` + `config.txt` toggles) | Error |
| Joker Rin | Bad Apple | Normal settings + diagnostic guard #3 below | 8 errors, **cleared to result screen** |
| Joker Rin | `0-40` (Clear), `74-4`, `48-8` | Normal settings | No error |
| `black_girl` | Bad Apple | Normal settings (incl. skin injection) | Cleared, no error |

**Not a crash.** The game never terminated on its own. In the first three runs, we paused and quit manually after seeing the red text (`Player.log` shows normal shutdown after `PnlBattle.OnPauseClicked`). In the full run, errors fired on every hold + tap (8 times, 3–4s apart), yet the song never stalled and reached the result screen. Whether the clone faded cleanly off screen was not verified.

**Why It Points to the Game & Caveats**

- The exception happens inside game code, and the mod has no special-case code for Joker Rin.
- It still happened with all features off. At the time (pre-v0.16), `PatchInstaller` installed all Harmony patches even when features were disabled, so the `TouchResult` hook stayed active and Il2CppInterop printed exceptions passing through it (nowadays major optional patches skip installation via `Prepare()` gates when disabled). **Not yet tested completely vanilla with the mod DLL removed, so not 100% conclusive.**

**Game Code Clues** (`Decompiled/`)

- `GirlActionController.ghostMtrl` (material array for fading the clone) contains an empty slot—for Joker Rin, the array has **length 1 and that single slot is null**.
  Diagnostic log: `[GhostGuard] 분신 머티리얼 빈 칸 1/1개 (목록=[0]=(빈 칸)), obj=thief_girl_battle(Clone), uid=42-0`.
  The very first thing `DOFloat` does is access `target` material, causing the NRE.
- Bad Apple has dedicated logic: long notes are handled by `TouhouLogic.ReplaceBadAppleLongPress(ref MusicData)` and `SetLongCatchColor`, and silhouettes by `GameMainSpecialLogic.BadAppleLogic` and `ReplaceTools`/`ReplaceSpine`/`ReplaceSkeletonCustomMaterials`. Each character also has `CharacterEnterConfig.isReplaceBadapple`.

**Next Steps If Revisited**

1. Temporarily remove `Mods/muse-dash-custom-chart.dll` and play under the same conditions. Without the mod, no console red line appears, so check `%USERPROFILE%\AppData\LocalLow\PeroPeroGames\MuseDash\Player.log` for `GhostDisappear`; if present, it is confirmed as a vanilla bug.
2. Check whether the clone visibly gets stuck on screen; if not, the only impact is red console text.
3. If blocking it from the mod side, **"fill empty slots with a live material from the same array" does not work.**
   Tested via a `GhostDisappear` Prefix (hook attached cleanly, stack showed `DMD<Il2Cpp.GirlActionController::GhostDisappear>`), but Joker Rin's sole slot was empty, leaving nothing to copy. That guard was discarded without committing.
   Remaining options and their trade-offs:
   - Swallowing exceptions via Finalizer: removes red lines, but skips the rest of `GhostDisappear` (tween sequence and completion callback `_GhostDisappear_b__50_0`), which may leave the clone stuck visible.
   - Filling from the clone renderer's current material: if that material is shared with the main body's atlas, the main body could fade out alongside the clone.
   Because `GhostDisappear` is public and non-virtual, it is not subject to the IL2CPP patching traps in [CHECKLIST.md](CHECKLIST.md).

For an immediate workaround, simply play Bad Apple with a different character.

## Save Data Location and Progress Reset

Muse Dash stores actual account progress in two separate places:

| Location | Contents | Notes |
| --- | --- | --- |
| `HKCU\Software\PeroPeroGames\Muse Dash` (and `MuseDash` key) | Unity `PlayerPrefs` settings (resolution, language, graphics options, etc.) | Contains entries like `Account_h362646116`, but is not the authoritative source of clear progress |
| `%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav` | Actual account progress (clears, high scores, unlocks, etc.) | **Synced via Steam Cloud** |

Logging `Application.persistentDataPath` inside `DataManager.Save()` (`DataManagerSavePatch.cs`) prints `C:\Users\...\AppData\LocalLow\PeroPeroGames\MuseDash`, which only holds logs and caches—the real save file is at the `.sav` path in the table above.

### To Completely Reset Progress

1. **First disable Steam Cloud sync in the Steam client.** Library → right-click Muse Dash → Properties → General/Updates → uncheck "Keep games saves in the Steam Cloud for Muse Dash".
   - If you skip this step and only delete local `.sav` or registry keys, Steam Cloud immediately re-downloads and restores them on launch.
2. Delete (or back up then delete) `%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav`.
3. (Optional) Also delete the `HKCU\Software\PeroPeroGames\Muse Dash` and `MuseDash` registry keys.
4. Launch the game and confirm it starts like a fresh account.
5. Re-enable Steam Cloud sync afterward; the newly created blank save will upload and overwrite the cloud copy.

Always back up `.sav` and registry keys (`reg export`, file copy) beforehand in case you need to restore.
