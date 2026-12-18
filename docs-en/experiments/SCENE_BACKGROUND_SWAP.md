[한국어](../../docs/experiments/SCENE_BACKGROUND_SWAP.md) · [English](SCENE_BACKGROUND_SWAP.md) · [日本語](../../docs-ja/experiments/SCENE_BACKGROUND_SWAP.md) · [简体中文](../../docs-zh-CN/experiments/SCENE_BACKGROUND_SWAP.md)

> This is a translation of the Korean document.

# Only the Background Changes, Notes Stay the Same: Scene Background Swap Architecture (Decoupled Design)

This document explains how **"swapping the background (scene) per section while keeping note appearance and identity identical to the original BMS"** is implemented.

Related files:

- `muse dash test/Patches/Battle/Scene/GameMusicScenePatch.cs` — Initial background scene (`LoadScene`) redirection
- `muse dash test/Patches/Battle/Scene/NoteIdentityGuardPatch.cs` — Hooks `StageBattleComponent.IsIgnoreCurrentNoteChecking` and `GameMusicScene.IsIgnoreCurrentNoteChecking` (blocking note identity overwrite at the source) + extends `InitTimer` for long songs
- `muse dash test/Patches/Battle/Scene/GameMusicScenePreLoadEnemyPatch.cs` — Zero-mutation identity diagnostics before and after pool build
- `muse dash test/Patches/Battle/Scene/SceneFlowPatch.cs` — Blocks runtime `ChangeNote` (lets only background `ChangeScene` pass through)
- `muse dash test/Patches/Chart/DBStageInfoExperimentChart.Bms.cs` — Maps scene-switch notes (`0004yy`) to `ibms_id` (`1O`–`1Y`)

---

## 1. The Problem: Background and Notes Are Coupled Together

Muse Dash runs inside a single `"GameMain"` scene, swapping `scene_NN` backgrounds as content.
However, when switching scenes, the game engine (`StageBattleComponent.LoadMusicData` and `SceneChangeController`) is designed not only to swap the background,
but also to **overwrite the first 2 digits (`zz`) of every subsequent note's `uid` and `prefab_name` with the target scene number**.

Inside the game, three places participate in scene switching:

1. **`StageBattleComponent.LoadMusicData()`**:
   - When the chart contains a scene-switch note (`ibms_id` `1O`–`1Y` present in the `sceneInfo` dictionary), it registers the scene in `curSceneChangeType` (`m_Scenes`) and enables `isSceneChangeType = true`.
   - Immediately afterward, if `StageBattleComponent.IsIgnoreCurrentNoteChecking(prefabName)` returns `false`, it calls `GetNoteInfoName(switchSceneId, prefabName)` and **overwrites `noteData` (`uid`, `prefab_name`, `mirror_uid`, `noteUid`, `scene`) and `configData.note_uid` in-place with the switched scene number (`zz`) for all subsequent notes.**
   - In a second loop, it also populates `configData.scenes` for notes before and after the scene transition.
2. **`GameMusicScene.PreLoad(int idx)`**:
   - If `configData.scenes` is populated and `GameMusicScene.IsIgnoreCurrentNoteChecking(curScene, notePrefabName)` returns `false`, it instantiates per-scene duplicate prefabs for each note.
3. **`SceneChangeController.ChangeScene(int)` / `ChangeNote(int)`**:
   - When passing a scene-switch note in-game, `ChangeScene` switches the background and `ChangeNote` swaps the note render set.

---

## 2. Solution: Zero-Mutation Decoupling

Previously, because we did not know why `StageBattleComponent.LoadMusicData()` was overwriting notes, we used a two-step workaround (Modify → Restore) that transformed notes in `InitTimer` (`TransformSceneSegments`) and then restored them right after `PreLoadEnemy` via `RestoreIdentities` and `RestoreRuntimeObjects`.

After confirming the internal branches of `LoadMusicData()` and `PreLoad()` through Cpp2IL/ISIL reverse engineering, we switched to a **purely decoupled architecture that never mutates note data even once**.

### 2-1. Initial Background and Scene-Switch Background Registration

- **Initial background**: `GameMusicScene_LoadScene_Patch` (`GameMusicScenePatch.cs`) reads the `scene` setting in `hwa info.txt` and injects `scene_NN` into `GameMusicScene.LoadScene(ref sceneName)`.
- **Mid-song scene switch (`0004yy`)**: `DBStageInfoExperimentChart.Bms.cs` assigns `ibms_id` (`1O`–`1Y`) to `0004yy` notes. `StageBattleComponent.LoadMusicData()` reads these `ibms_id` values and properly registers the target backgrounds in `curSceneChangeType`, and `GameMusicScene.LoadScene` pre-instantiates those background objects.

### 2-2. Blocking Note Identity Overwrite at the Source (`IsIgnoreCurrentNoteChecking` Patch)

`NoteIdentityGuardPatch.cs` hooks both methods with a Prefix so they always return `true` when playing a custom chart.

1. **`StageBattleComponent.IsIgnoreCurrentNoteChecking(string prefabName)` → `true`**
   - `LoadMusicData()` still sets the background list (`curSceneChangeType`) and `isSceneChangeType = true` as normal, while **completely skipping** overwriting individual notes' `noteData`/`configData.note_uid` and populating `configData.scenes`.
2. **`GameMusicScene.IsIgnoreCurrentNoteChecking(int curScene, string notePrefabName)` → `true`**
   - `GameMusicScene.PreLoad(idx)` instantiates each note directly using its original BMS `prefab_name`.

### 2-3. Blocking Runtime Note-Set Swapping (`ChangeNote` Patch)

`SceneChangeController_ChangeNote_Patch` in `SceneFlowPatch.cs` blocks only `ChangeNote(int)` calls during custom chart play while allowing `ChangeScene(int)` to run normally.

---

## 3. Timeline at a Glance

| Step | Timing / Hook | File | What It Does |
| --- | --- | --- | --- |
| 1 | `SetRuntimeMusicData` | `DBStageInfoExperimentChart.cs` | Builds `musicList` with original BMS `uid` and `prefab_name` (`0004yy` maps `ibms_id`) |
| 2 | `LoadMusicData` | `NoteIdentityGuardPatch.cs` | `StageBattleComponent.IsIgnoreCurrentNoteChecking` → returns `true` so only backgrounds are registered and note mutation is blocked at the source |
| 3 | `InitTimer` Prefix | `GameMusicSceneInitPatch.cs` | Extends `FixUpdateTimer` total duration (`total`) for long custom songs and logs unmutated `zz` distribution |
| 4 | `LoadScene` Prefix | `GameMusicScenePatch.cs` | Redirects manifest initial background (`scene_NN`) + preloads transition backgrounds |
| 5 | `PreLoadEnemy` | `NoteIdentityGuardPatch.cs` | `GameMusicScene.IsIgnoreCurrentNoteChecking` → returns `true` so the note pool is built with original BMS prefabs |
| 6 | In-game scene switch | `SceneFlowPatch.cs` | Lets `ChangeScene` pass (switches background), blocks `ChangeNote` (preserves note appearance) |

## Appendix: Original BMS `zzxxyy` and Preload Handling (Current Design & Historical Experiment Notes)

> [!NOTE]
> **Current Behavior Summary**: Instead of the legacy `SceneZzTransformTracker` post-hoc restoration approach below, the current mod patches `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)` and `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` to return `true`, and blocks the original `SceneChangeController.ChangeNote`, **preventing the game from overwriting `noteData` and `configData.note_uid` in `musicList` with scene numbers at the source** (main body of this document). The flow and `[SceneZzTransformTracker]` logs below are historical records verified before reaching that solution (`PreLoadEnemy` logs are now Verbose-only).

A BMS UID follows the `zzxxyy` structure. Here, the leading two digits `zz` are not mere decoration—they determine actual note prefab/Spine resource selection. In charts with scene-switch notes, the game can rewrite subsequent notes' UIDs based on the current scene, so **the original BMS `zz` must be preserved without being overwritten**.

Processing flow:

1. After `DBStageInfo.SetRuntimeMusicData` finishes BMS note injection and `showTick` sorting, register `objId -> original BMS UID`.
2. At `GameMusicScene.InitTimer`, the game may have already rewritten some subsequent notes to `01xxxx`, etc.
3. Before preloading, determine each note's render `zz`:
   - If an original BMS UID exists, prefer the original BMS `zz`.
   - Use the manifest scene `zz` as a fallback only when no original BMS UID exists.
4. `PreLoadEnemy` bakes the pool using this render UID/prefab name.
5. After pool creation, restore temporary render UIDs left on runtime objects (`musicList`, `BaseSpineObjectController`, GameObject names, etc.) back to the original BMS identity.

Key takeaways:

- **If an original BMS `zz` exists, it is right to bake with that `zz` from the start.**
- Example: If the original is `121304`, it must be built as `121304_air_nor_1` before preload. Once baked as `071304_air_nor_1`, merely renaming it to `121304` can still leave internal Spine/prefab resources in state `07`.
- Even when the original BMS `zz` is `01`, do not treat it as an exception. If the original is `010204`, bake as `01`; if `121304`, bake as `12`.
- `0004yy` scene-switch notes log `yy` as an observation, but in the stabilized logic they do not force-overwrite subsequent notes. The final render `zz` of subsequent notes prioritizes the original BMS UID.

Representative logs:

```text
[SceneZzTransformTracker] BMS 원본 UID 등록: count=66, zz분포={00:9, 07:56, 12:1}
[GameMusicScene.InitTimer] 씬 전환 구간 관찰: index=38, uid=000401, sceneInfo=01, activeRenderZz=07
[GameMusicScene.InitTimer] 구간 렌더 zz 변형 분포: {01:28}
[PreLoadEnemy] PRE ... musicList ... zz분포={00:9, 07:56, 12:1}
[SceneZzTransformTracker] non-07 original tracked: objId=58, originalUid=121304, renderUid=121304, scene=scene_05, prefab=121304_air_nor_1
```

Log interpretation:

- If `12:1` appears in `BMS 원본 UID 등록`, `121304` is intact during BMS parsing/injection.
- `12:1` must also appear in `PreLoadEnemy PRE` so that `121304` is baked with `12` resources before prefab pool construction.
- In `non-07 original tracked`, `originalUid=121304, renderUid=121304` means the `12` note bypassed the `07` fallback and kept its original BMS `zz`.
- Seeing `renderUid=071304` means the `12` note was baked as `07`, indicating failure.
