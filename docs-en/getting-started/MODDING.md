[한국어](../../docs/getting-started/MODDING.md) · [English](MODDING.md) · [日本語](../../docs-ja/getting-started/MODDING.md) · [简体中文](../../docs-zh-CN/getting-started/MODDING.md)

> This is a translation of the Korean document.

# 🧪 Muse Dash Experiment Mod Full Guide (Modding Guide)

This repository is a mod for hooking Muse Dash's runtime data to rapidly experiment with and extend notes, bosses, and song metadata.
Rather than "tearing down and rewriting" the existing structure on a large scale, it clones objects loaded into memory by the game at runtime or manipulates UI components to overwrite them with desired values in real time.

---

## 📁 Project Structure

```text
Muse Dash/
├── Mods/
│   └── muse-dash-custom-chart.dll   # Compiled mod DLL (same name as the release attachment)
└── hwa/                            # Custom resource root directory (offline mode)
```

The most frequently referenced documents are:

- [Understanding the Mod Architecture by Analogy](ANALOGIES.md): Quickly grasp core concepts through analogies (introductory)
- [Note Experiments](../experiments/NOTE_EXPERIMENTS.md): Normal notes, air notes, hold notes, punching bags, hearts, musical notes, speed, and `dt` experiments
- [Boss Experiments](../experiments/BOSS_EXPERIMENTS.md): Boss action triggers and swapping actual boss prefabs
- [Per-File Code Reference](../architecture/CODE_REFERENCE.md): Roles of all C# files, key classes/methods, and reading order
- [Logs and Troubleshooting](../guides/LOGGING_AND_TROUBLESHOOTING.md): Interpreting logs and checklist order when notes/bosses/UI fail
- This document: Overall file structure, building, checking logs, and experimenting with song title/artist/level designer

---

## 🏗️ 1. In-Game Mechanisms to Understand First (Core Concepts)

> The concepts in this chapter can be grasped even more easily via analogies → [Understanding the Mod Architecture by Analogy](ANALOGIES.md)

### 1.1 Chart Data: Single Timeline Structure
`MusicData` does not store ground/air notes, obstacles, and boss signals separately by type; instead, it is a single timeline where everything is mixed into one list in `tick` order. While the music plays, the game pulls notes from this list in order and displays them on screen.

When experimenting, the key criteria are in the order below:

| Criterion | Meaning |
| --- | --- |
| `noteData.type` | The most important value determining what kind of note it is in game logic. |
| `noteData.pathway` | Ground/air lane. `0` is ground, `1` is air. |
| `noteData.uid` | Note resource key. Contains scene, family, and direction info. |
| `noteData.prefab_name` | Determines which prefab is actually attached. If you only change UID and leave this as the original, the appearance may stay unchanged. |
| `noteData.key_audio` | For special notes like hearts and musical notes, it is safer to match the sound too. |
| `configData.length` | Important for notes with length, such as hold notes or punching bags. |
| `tick`, `dt`, `showTick` | Determines placement time and when the note starts appearing on screen. |

---

### 1.2 List Updates: In-Place Approach
If you replace the note list with a new `List` object, other components referencing that list keep pointing to the old object and the updates won't take effect. Therefore, we use **in-place updates** that preserve the `List`'s memory address, empty it with `Clear()`, and populate it with new notes.

### 1.3 Preserving Slot `[0]`
Because the game uses note `[0]` as an anchor point, arbitrarily modifying or deleting it can prevent notes from spawning or stall judgment. Keeping `[0]` as the original and filling experimental notes starting at slot `[1]` is the standard rule.

---

## 🛠️ 2. Key Files and Quick Edit Code Info

### 2.1 Main Edit Locations

* **Note experiments**: Edit the `ExperimentNotes` array in `Database/Stage/DBStageInfoPatch.cs`
  ```csharp
  private static readonly ExperimentNoteSpec[] ExperimentNotes =
  {
      new ExperimentNoteSpec { Label = "보스1 등장", Uid = "050101", NoteType = 0, Pathway = 0, StartTick = 15.0, BossAction = "in" },
      new ExperimentNoteSpec { Label = "보스1 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, StartTick = 22.0, BossAction = "out" },
      // new ExperimentNoteSpec { Label = "지상 일반 노트", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 5 },
  };
  ```
  > ⚠️ **This array is only used when there is no BMS in the song folder.** If a BMS exists, notes built from the BMS replace this array (`UseBmsInjection`). The two default lines above are the actual defaults present in the repository (boss enter/exit signals). If you want to test this, choose a song slot without a BMS. How to write notes is covered in [NOTE_EXPERIMENTS.md](../experiments/NOTE_EXPERIMENTS.md).
* **Song metadata**: Song title, artist, and level designer are read from `info.txt` in the song folder ([CUSTOM_CHART_GUIDE.md](../guides/CUSTOM_CHART_GUIDE.md)). The constants at the top of `Patches/Menu/Music/PnlMusicOverride.cs` are **fallback display text** used when both `info.txt` and original song lookup fail.
  ```csharp
  private const bool EnableSongTitleExperiment = true;     // Always true. Not meant to be turned off
  private const string ExperimentTitle = "Custom Chart";
  private const string ExperimentArtist = "Custom Artist";
  private const string ExperimentLevelDesignerLabel = "레벨 디자이너";
  private const string ExperimentLevelDesignerName = "Custom Designer";
  ```
* **Boss prefab rules**: In custom charts (`ShouldApplyExperimentChart`), `Boss_InitBossObject_Patch` in [BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs) reads the boss name and scene number from **the first `in` note of the BMS chart** (`BmsBossSwapPlanner.ResolveWavInfo`) and injects them into `InitBossObject`, while mid-battle swaps (`swap:<boss_name>:<scene_number>`) are handled by [BossPatch.DynamicSwap.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs). (The old static `BossRewriteRules`/`BossRule` fallback array has been removed, and `Boss_SceneBossChange_Patch` prevents boss disappearance/replacement caused by background scene-change notes during custom charts.)

---

## 🦖 3. Advanced Visual & Presentation Control Gimmicks

### 3.1 🌟 Dynamic Boss Swap
After one boss tires and retreats during a stage sequence, you can **swap in a completely different boss in real time** and put it back on stage.
1. **`swap:` action trigger**: Setting the boss action property to `swap:<boss_name>:<scene_number>` (e.g., `swap:0401_boss:4`) immediately rebuilds the boss model at runtime.
2. **Rescue revival**: Even if the previous boss withdrew via an `out` sequence and became completely deactivated (`SetActive(false)`), the mod traces the parent transform at trigger time to safely wake and activate it.

---

### 3.2 🌟 ALL PERFECT Banner Overlay
When a song finishes, this sequence deactivates the 11 default individual letter images (`ImgF`, `ImgU`, etc.) of `FULL COMBO!` and displays a custom-built `ALL PERFECT!` banner in their place. (Analogy → [ANALOGIES.md](ANALOGIES.md#41-all-perfect-banner--turn-off-the-old-sign-and-hang-a-new-one-))

1. **Judgment monitoring**: Intercepts judgment records (`TaskStageTarget.AddScore`) to cache `TaskStageTarget`, then at the moment the result screen appears (`OnShowVictory`), checks if Great == 0, Miss == 0, Cool == 0, Full Combo, and actual accuracy == 100%.
2. **Signature font extraction**: Intercepts and caches the game's comic-style font (`LuckiestGuy-Regular`) from the score UI during play.
3. **Styling transfer**: Displays the banner in gold yellow (`Color(1f, 0.85f, 0f)`) with a 4px black `Outline` and 6px `Shadow`. If the ALL PERFECT conditions are not met, the vanilla Full Combo banner is shown as-is.

---

### 3.3 🌟 Custom BGA
Places a Quad (`VideoBackgroundQuad`) projected by `VideoPlayer` fixed in front of the camera with a low sorting order so it renders behind notes as a background video. Even when the camera moves, the video fills the screen and notes pass in front of it. (Analogy → [ANALOGIES.md](ANALOGIES.md#42-custom-bga--a-screen-fixed-in-front-of-the-camera-lens-))

---

## 🚀 4. Building and Deploying

1. **Preparation**: If your game folder is not the default path (`H:\muse dash hwa`), specify it via the `GAME_PATH` environment variable. Because compilation references `<game>\MelonLoader\net6\*.dll` and `<game>\MelonLoader\Il2CppAssemblies\*.dll`, **you need a game folder where MelonLoader has been run at least once so `Il2CppAssemblies` is generated**.
2. **Compile**: Run `build.bat` at the repository root.
   ```powershell
   # Development debug build
   .\build.bat
   
   # Distribution release build
   .\build.bat release

   # When the game folder is different
   $env:GAME_PATH = 'D:\Games\Muse Dash'; .\build.bat
   ```
   Because `build.bat` stops with `pause` at the end, use `dotnet build` for automation (specify path with `-p:GamePath="..."`).
3. **Deploy**: `dotnet build` copies to `<game>\Mods` via the csproj `DeployToMods` target, whereas `build.bat` builds with `/p:SkipDeploy=true` to avoid duplicate copying and then copies once in the script. If copying fails, an `[AutoDeploy] 배포 실패` warning is logged—however, if the game is running the DLL is locked and copying will fail, so manually verify that the DLL's modified timestamp and size in the game folder match the build you just ran ([CHECKLIST.md](../guides/CHECKLIST.md)).
4. **Run**: Select the injected songs from the **"실험 모드"** ("Experiment Mode") tag tab ➡️ **"실험 앨범"** ("Experiment Album") on the song select screen to immediately run chart experiments and presentation tests.
