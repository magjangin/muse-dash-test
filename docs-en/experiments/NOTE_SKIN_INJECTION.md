[한국어](../../docs/experiments/NOTE_SKIN_INJECTION.md) · [English](NOTE_SKIN_INJECTION.md) · [日本語](../../docs-ja/experiments/NOTE_SKIN_INJECTION.md) · [简体中文](../../docs-zh-CN/experiments/NOTE_SKIN_INJECTION.md)

> This is a translation of the Korean document.

# Note Skin Injection Feasibility Investigation

> After the investigation (2026-11-11), it was implemented the same day on the `feature/note-skin` branch, and verified in-game on scene 04 official song (`0-18`) that the `0411_road` and `0411_air` skins appear at their original size. Creation instructions and scale conventions are in [CUSTOM_SKIN_GUIDE.md](../guides/CUSTOM_SKIN_GUIDE.md).
> Evidence comes from ISIL (`GameMusicScene.PreloadGameObject`, `SpineActionController.Init`) and opening the `gamescene_05` bundle with UnityPy. Other scene bundles and common bundles (hearts, music notes, etc.) have not been opened.

## Conclusion

**It appears feasible.** The game already does the same thing: inside `SpineActionController.Init`, under certain conditions, it swaps a note's `SkeletonDataAsset` for another (`0613_road_rd_SkeletonData` in `DoctorSkInit`, `1000_hp_SkeletonData` in song `66-8`). Character skin injection (`Patches/Skin/SkinInjectPatches.cs`) also runs in the same `Init` Postfix. However, reusing the current injector directly for notes differs in the following 4 respects:

| # | Current character injector | What notes need | Evidence |
| --- | --- | --- | --- |
| 1 | Exact GameObject name match (`black_girl_battle(Clone)`) | Select by note data's `prefab_name` | Note object names become `{prefab}(Clone){objId}` |
| 2 | Fixed `scale` of `0.01` | Follow the original asset's `scale` (scene 05 notes are **0.005**) | `*_SkeletonData.scale` in the bundle |
| 3 | Reads JSON only | Keep JSON (game originals are binary `.skel`) | `TextAsset` names and headers in the bundle |
| 4 | 5 file sets hardcoded in code | Determine target prefab from song folder or config | `CustomSkinInjector.KnownBaseNames` |

## 1. How Notes Are Created

`GameMusicScene.PreLoad` → `PreloadGameObject(preObj, md, curScene, hasSceneChange)` creates one instance per note (verified via ISIL).

1. `Instantiate`s the prefab.
2. Renames it to `original name + objId` (`Object.get_name` → `String.Concat(name, (Int16)…)` → `set_name`, ISIL lines 268–317).
   Example: a number is appended after `051001_road_nor_1(Clone)`. **Therefore, notes cannot be selected by exact name matching.**
   As [CHECKLIST.md](../guides/CHECKLIST.md) also warns ("do not match by substring"),
   select by `noteData.prefab_name` / `uid` on `SpineActionController.m_MusicData` (populated inside `Init` via `StageBattleComponent.GetMusicDataByIdx`).
   Because there are recorded cases of controllers with an empty `m_MusicData` (`GhostNoteIdentity`), use the first 6 digits of the name (`uid`) as a fallback.
3. `NodeInitController.InitWithoutRun` → `SpineActionController.Init(idx, curScene)` (ISIL line 456).

Notes are not pulled from and reused in an object pool; each note has its own separate instance. Therefore, swapping the skin once in `Init` Postfix keeps that skin for the note's entire lifetime.
Per-scene duplication for mid-song scene transitions (`PreloadTmpGameObject`) is already blocked by the mod via `IsIgnoreCurrentNoteChecking`, so it does not occur in custom charts ([SCENE_BACKGROUND_SWAP.md](SCENE_BACKGROUND_SWAP.md)).

### What `Init` Caches from the Skeleton

- `m_SkeletonAnimation` (`@0x38`): Component reference, so it remains valid even after swapping the skeleton.
- `m_Bones` (`@0x40`, `Dictionary<string, Bone>`): Populated by `InitSkField(ska)`. Recreating the skeleton with `Initialize(true)` causes it to
  **point to the old `Bone` objects.** No callers of `get_bones` were found anywhere in ISIL, but to be safe, call `InitSkField(ska)` again after injection (unverified).
- Catch notes connect `BoneFollower.SkeletonRenderer` on the child `Catch` inside `PreloadGameObject`. If bone names differ, it may fail to follow.

## 2. Animation Names Custom Skeletons Must Follow (Action Contract)

The game does not call animation names directly. It goes through a **key → animation name** table stored in the prefab's `SpineActionController.actionData`.
Below are values read from prefabs in the `gamescene_05` bundle. If a custom skeleton **lacks an animation with the name on the right, the note will freeze or disappear during that action.**

| Prefab | `in` | `note_out_g` | `note_out_p` | Other |
| --- | --- | --- | --- | --- |
| `051001_road_nor_1` (speed 1) | `in_nor_44` | `out_g` | `out_p` | |
| `051002_road_nor_2` (speed 2) | `in_nor_38` | `out_g` | `out_p` | |
| `051003_road_nor_3` (speed 3) | `in_nor_33` | `out_g` | `out_p` | |
| `051004_air_nor_1` | `in_nor_44` | `out_g` | `out_p` (random-order flag enabled) | |
| `051007_road_up_1` | `in_up_30` | `out_g` | `out_p` | |
| `050401_nor_1` (masher) | `in_nor_44` | `out_g` | `out_p` | `note_multihit_hurt` → random `hurt_1` / `hurt_2` / `hurt_3`, `note_multi_alive` → `out_nor_44` |
| `050404_down_1` (masher) | `in_down_27` | `out_g` | `out_p` | Same as above |
| `050301_road_nor_1` (gear) | `in_nor_44` | | | `note_destroy` → `destroy` |
| `050201_road_nor_1` (hold head) | (empty list) | | | Not Spine. See Section 3 below |

- The number in `in_nor_44/38/33` is the entrance animation length (in frames). Speed 1, 2, and 3 prefabs each use one ([NOTE_SPEED_DT.md](NOTE_SPEED_DT.md)). **You must author animations for every speed used in the chart.**
- The original `0510_road.skel` also contains `in_up_23/26/30`, `in_down_23/26/30`, `in_nor_44_hint`, and `standby`. Multiple prefabs share one skeleton.
- Ghost notes (`xx=17`) become transparent via `ColorTimeline` in `in_nor_44`. Because the mod's alpha hold ([GHOST_NOTE_ALPHA_HOLD.md](GHOST_NOTE_ALPHA_HOLD.md)) uses the skeleton data pointer as its cache key, it is expected to apply independently to custom skeletons as well (unverified).
- This table only inspected scene 05. Other scenes may have different frame numbers (`in_down_27`, etc.), so the target prefab must be inspected directly.

## 3. Original Asset Format (`gamescene_05` Bundle)

| Item | Value |
| --- | --- |
| Spine version | `3.8.99` (`.skel` header). The mod's character skin JSONs are also `3.8.99` |
| Skeleton format | **Binary `.skel`** (`0510_road.skel` 31KB, etc.) |
| `SkeletonDataAsset.scale` | **0.005** (`0503`, `0503_air`, `0510_road` all use it). Character injector is fixed at `0.01` |
| Atlas | Normal monster notes share one scene-wide atlas (`s05_atlas.atlas`, 2048×512). Gears (`0503`) and hold bodies (`0509_*`) are separate |
| Hold notes (`0502`) | Not Spine; uses textures (`0502_road_body`, `0502_road_note_up`, …) and the `0502_road_renderer` prefab |
| Christmas | Only the boss has a separate skeleton (`0501_christmas.skel`). Notes are shared |

Conclusions drawn from this:

- **Each custom note carries its own png·atlas·json set.** You do not need to modify the shared atlas, though changing the material adds draw calls for that note.
- Do not hardcode `scale`; **read the original asset's `scale` before replacing** and pass it into `SkeletonDataAsset.CreateRuntimeInstance(…, scale)`. That automatically follows values that differ by scene.
- Loading binary `.skel` at runtime requires a byte-backed `TextAsset`, but Unity 2019.4 lacks a `byte[]` constructor. **Custom skins assume export as JSON from the Spine 3.8 editor.** To edit based on an original, import `.skel` into the editor (importability unverified).
- Hold notes cannot be replaced via this method; they require a separate texture-replacement path.

## 4. Implementation (2026-11-11, Unverified In-Game)

First, differences from the initial sketch:

- **Sets are selected by original skeleton name rather than prefab.** Stripping the suffix from `ska.skeletonDataAsset.name` (`0411_road_SkeletonData`) gives `0411_road`, which maps to `{game root}/skin test/note/0411_road/0411_road.json·.atlas·.png` (`NoteSkinRules`; folder rules are in `SkinFolderRules`—initially `{game root}/skin test/{set}/` alongside characters, then split into `note/` and `character/` later that day as note sets grew, while still reading the legacy layout). Because it uses the asset reference held by the game, it avoids substring name matching and any `m_MusicData` dependency. Importing and modifying the original in the editor naturally produces a matching exported name.
  All prefabs sharing one skeleton (speed 1, 2, 3, etc.) swap together, while contract checks run per prefab.
- **Also applied to official songs.** Initially it only read from the custom song folder `note skin/`, but it was moved to `skin test/` the same day for faster testing on official songs. Later that day, it was narrowed to apply **only to Christmas songs** (`NoteSkinInjector.IsChristmasSong` → `ChristmasFestival.ShouldApplyNoteSkinForCurrentSong`, matching backgrounds and bosses).
  Starting 2026-11-13, `config.txt` option `` `공식곡에서도 크리스마스 적용하기` `` ("Apply Christmas on official songs too") applies only to backgrounds and bosses and is excluded from note skin determination.
  Verified via UnityPy that the `gamescene_04` bundle contains `0411_road_SkeletonData` and `0411_air_SkeletonData` (scale `0.005`).
- Skeletons already swapped by the character injector (`CustomSkinInjector.IsCachedAsset`) are left untouched.
- **First measurement (2026-11-11, scene 04 official song `0-18`)**: The set was found properly, but atlas creation failed with `Could not find matching atlas page in the texture array`. `SpineAtlasAsset.CreateRuntimeInstance` looks up the atlas page line (`0411_road.png`) by `Texture2D.name`, whereas the texture had been named `note:0411_road` for logging.
  Now the texture name is taken from the first page line of the atlas (`NoteSkinRules.AtlasTextureName`). Sets that fail to build are not retried from the same files (preventing exception log spam per note).
- **Second measurement: Notes rendered at half size.** Injection succeeded (scale `0.005`), but the notes appeared small. Comparing the original `0411_road.skel` (from the bundle) with the skin JSON revealed **every bone position was exactly ½** (`body` `11.22,25.41` → `5.61,12.70`, `hp` `y` `150` → `75`; bone `scale` values were identical).
  In the original game, both characters (`char_1_bunny_SkeletonData`, etc.) and notes have scale **0.005**, whereas the character injector is hardcoded to `0.01`, which is why character skins produced with the same workflow (½ coordinates on import) appeared at original size (it is inferred without direct comparison against original character `.skel` that character JSONs are also ½).
  By user decision, notes follow this convention and load at **original scale × 2** (`NoteSkinRules.RuntimeScale`). Auto-scaling by bone ratios was not adopted.
- Injection is performed only in `Init` Postfix. Calling `Initialize(true)` in `OnControllerStart` wipes mid-playback state.
- Characters and bosses also pass through `Init`, so placing a set under their skeleton name follows the same rule and swaps them (with identical contract checks).

Code: `Patches/Skin/NoteSkinInjector.cs` (injection), `Patches/Skin/NoteSkinRules.cs` (naming and contract rules, `NoteSkinRulesTests`),
`CustomSkinInjector.BuildAsset` (set builder shared with the character injector, with `scale` parameter). Below is the initial sketch.

### Initial Sketch

1. Add a note path to `InjectHelper.TryInject`: look up `{prefab_name or uid}` in the song folder's `note skin/{prefab_name or uid}/` via `m_MusicData.noteData.prefab_name` (or name prefix if absent).
   Enable only on custom charts (`CustomPlaySession.Current.ShouldApplyExperimentChart`); leave official songs untouched.
2. Add a `scale` parameter to `CustomSkinInjector.GetOrBuild` and key the cache on `(set path, scale)`.
3. Contract check immediately after injection: verify that all animation names in the prefab's `actionData` exist in the new skeleton; if any are missing, log a warning and **skip injection** (an original note is better than a frozen note).
4. Re-invoke `InitSkField(ska)` after `ska.Initialize(true)`.
5. Because `Initialize` is called per note (hundreds to thousands of times while loading a song), measure and log load time. `GetOrBuild` builds once per set.

## 5. Checklist to Verify In-Game

- [ ] Is `m_MusicData.noteData.prefab_name` populated at `Init` Postfix time?
- [ ] Does a JSON skeleton built at scale `0.005` render at the same size and position as the original?
- [ ] Do `in`/`out_p`/`out_g` playback, masher `hurt_*`, and gear `destroy` behave normally?
- [ ] Does frame-drop compensation (`currentAnimationTime` adjustment in `NoteAnimationSyncPatch`) also align on custom skeletons?
- [ ] Loading time difference on songs with 1,000+ notes
- [ ] Does the skin persist after restart (`GameRestart`, via `OnControllerStart`)?
- [ ] Does nothing change on the fallback path (`0-0`) or official songs?
