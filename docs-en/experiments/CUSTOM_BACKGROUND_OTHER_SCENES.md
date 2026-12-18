[한국어](../../docs/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) · [English](CUSTOM_BACKGROUND_OTHER_SCENES.md) · [日本語](../../docs-ja/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) · [简体中文](../../docs-zh-CN/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md)

> This is a translation of the Korean document.

# Custom Background (Theme) Feasibility: Remaining Scenes Beyond `scene_10` (Research Only, 2026-11-14)

Records from inspecting the remaining scenes (`01`–`09`, `11`, `touhou_black`, plus `_cy`/`_fool`/`dave`/`common` bundles) via bundle data using the same methodology as [CUSTOM_BACKGROUND_FEASIBILITY.md](CUSTOM_BACKGROUND_FEASIBILITY.md) (`scene_10`). No code exists yet. The loading path (single instantiation path in `InitSceneObject`) is identical across all scenes per Section 1 of that document and is not repeated here.

- Method: Read 30 `gamescene_*.bundle` files with UnityPy (`FALLBACK_UNITY_VERSION=2019.4.41f1`) to tally components, sprites, and animation clips per `scene*` root. Re-run: `python scripts/scene_survey.py` (outputs JSON to `%TEMP%\_scene_survey.json`).
- Sprite sizes and PPU required opening two bundles together for `scene_11` due to cross-bundle references (see `scene_11` below).
- No new ISIL/Ghidra code inspection was done here; everything below comes strictly from **bundle data**.

## 1. Findings Common to All Scenes

| Item | Result |
| --- | --- |
| Sprite-swap curves (`m_PPtrCurves`) | **0 across all AnimationClips in all scenes.** Just like `scene_10`, animations never revert swapped sprites back to the originals |
| Sprite PPU | Every sprite checked uses `100` (1 unit = 100px) |
| Artwork type | Backdrops are 100% `SpriteRenderer`; Spine appears only on moving props in `03`, `07`, `08`, `12` (matches Section 1-2 table in `scene_10` doc) |
| Scrolling mechanism | **Legacy**: `01`–`09` loop position curves in layer-parent `Animator`s (clip length = repeat period). **New**: `10`, `11`, `12` use `Scrollable` / `OffsetGroup` / `SceneScrollableControl` |
| `_cy` bundles | No scene root or prefab—just **one sprite atlas texture + a handful of Sprites** (`01`: 8, `02`: 5, `04`: 15 + 1 clip, `05`: 4 + Christmas atlas, `06`: 1). Appear to be extra atlases referenced by matching scenes in regular bundles; exact trigger conditions unverified |
| `_fool` bundles | Not scene bundles, but April Fools effect objects (`ParGuText`, `CatchCircle`, etc.; `01_fool` has 297 GameObjects), and `gamescene_11_fool` is a single `Scene11_Aprilfoolsday` texture |
| `gamescene_dave` | Dave the Diver minigame (`dave_game_main`, `DaveGameAnimationController`, `SkeletonPartsRenderer`). Not a `scene_NN` background and has no `SpriteRenderer` |
| `gamescene_common` | Collection of note/boss/UI effect prefabs (`SpineActionController`, etc.), unrelated to backgrounds |

> Animation curves live inside `m_MuscleClip` and `m_ClipBindingConstant` because clips are Generic. Position/rotation/scale counts were tallied via binding `typeID`/`attribute`, while sprite curves reside separately in `m_PPtrCurves` and were checked by length.

## 2. Per-Scene Summary

| Scene | `SpriteRenderer` (Unique Sprites) | Spine | Top-Level Children | Scene-Specific Scripts | Scroll Clips (Repeat Period) |
| --- | --- | --- | --- | --- | --- |
| 01 | 1714 (32) | 0 | `Bg` `Mid` `Near` `Near_air` | `DoublePlaySceneObjControl`, `DefaultEggControl` | `s01_floor` 0.75s, `s01_floor_air` 0.75s, `s01_well`/`_1`–`_5` 8–11s |
| 02 | 4183 (66) | 0 | `Bg` `Far_1` `Far_2` `Mid_2` `Near` `far_bg` `far_rocket` | 48 `SpriteMask`s, `DOTweenAnimation`, `DefaultEggControl` | `s02_floor` 18.67s, `s02_far` 12s, `s02_Far_2` 13s, `s02_Mid_2` 5.25s, etc. |
| 03 | 220 (49) | **35** | `Bg` `Default` `Far` `FxGhost_special` `FxParticle` | `DefaultEggControl`, 34 `Localization`s | `s03_floor` 0.5s, `s03_closs_shot` 0.45s, `s03_long_shot` 4s, `s03_medium_shot` 15s |
| 04 | 330 (33) | 0 | `Bg` `Far` `Mid` `Near` `rain_sfx` | `DefaultEggControl` | `s04_floor` 2.83s, `s04_far` 3.17s, `s04_mid` 20s |
| 05 / _christmas | 64 (19) / 81 (20) | 0 | `Far` `Mid` `Near` `s05_scene_sfx` | 2 `BACandyEggHandler`s (non-Christmas only) | See `scene_10` doc Section 6 |
| 06 | 774 (62) | 0 | `Bg` `Bg_cat` `Bg_cat _Cy_static` `Bg_moutain` `Bg_tree_Touhou` `Far ` `FxParticle` `Light` `Mid` `Near` `far_floor` | 9 `DOTweenAnimation`s, `DefaultEggControl` | `s06_floor` 0.8s, `s06_far` 12s, `s06_mid` 20s, `s06_bg_moutain` 21s |
| 07 | 256 (23) | 4 (Ferris wheel) | `GameObject` `Near_road` `cloud` `far` `farlight_all` `mid` `par_star` `sky` `stars` | `GameAudioVisualization`, 128 `GCClip`s (no `DefaultEggControl`) | `s07_road` 4.08s, `s07_far` 89.9s, `s07_mid` 80s, `s07_cloud` 50s |
| 08 | 821 (68) | 2 (Moon `08_moon`) | `Bg` `Far_all` `Ice_all` `Mid_A_0` `Mid_A_all` `Mid_B_1` `Mid_B_all` `Mid_color` `Near_all` `water` | `DefaultEggControl` | `08_road` 18s, `08_near` 12s, `08_far`/`_far_2` 32/30s, `08_ice` 11.3s |
| 09 | 512 (69) | 0 | `Bg` `Far_all` `Mid_A_all` `Mid_B_all` `Mid_color` `Near_all` `par_leaves` | None (no `DefaultEggControl` either) | `09_near_floor` 10.5s, `09_far_a` 28s, `09_far_c` 60s |
| 11 | 296 (53) | 0 | `ScrollableGear` `par_star` | Same Crypton structure as `scene_10` (`CryptonEggControl`, 8 `Scrollable`s, etc.) | New `Scrollable` |
| touhou_black | 3 (2) | 0 | `Touhou_black` | `SceneSubControl` only | None |

Unique sprite counts reflect distinct sprite names, so scenes reusing the same image many times have far fewer sprites than renderers. Therefore **under the sprite-name → PNG swap approach (Option A in the `scene_10` doc), each scene only needs 20–70 PNGs.**

### Largest Sprites (Handy Art Targets, Width × Height px)

| Scene | Top 3 Largest Sprites |
| --- | --- |
| 01 | `s01_well_1_ba3` 511×271, `s01_well_1_ba4` 511×255, `s01_well_1_ba2` 511×255 |
| 02 | `S02_Station` 584×316, `mid_B5_Arknights` 1618×96, `S02_word` 1198×125 |
| 03 | `S03_Candles` 1858×471, `s03_far` 550×481, `s03_well_2` 250×660 |
| 04 | `s04_building_b4_Touhou` 568×640, `s04_Arknights_5` 664×464, `s04_Arknights_3` 725×356 |
| 05 | `s05_far_tree` 1250×513, `s05_floor` 1530×394, `s05_garbage_can_ba` 1318×428 |
| 05 Christmas | `s05_far_tree_christmas` 1250×640, `s05_floor_christmas` 1530×394, `s05_bg_christmas` 666×620 |
| 06 | `far_uuz_tree_Touhou` 716×856, `middle_girl_Touhou` 692×556, `mountain` 460×440 |
| 07 | `tower` 647×1202, `roller_coaster_b` 789×531, `roller_coaster_a` 673×453 |
| 08 | `moon5` 1381×604, `sakura_tree 1` 990×672, `tree` 888×719 |
| 09 | `planet_glow` 923×923, `planet_01` 709×709, `floor_n_02` 1040×263 |
| 12 | `s12_far_c` 1893×719, `s12_middle_BIGb` 1575×729, `s12_far_b` 1565×661 |

(Stretched 16×16 swatches like `s10_bg` are excluded. Sizes reflect source textures; on-screen coverage also depends on `scale`.)

## 3. Notable Per-Scene Details

- **`scene_01`**: Ground floor (`s01_floor`) and air floor (`s01_floor_air`) loop independently every 0.75s. Floor lighting (`s01_floor_light_standby/_act`) only changes `SpriteRenderer` color (class 212). `DoublePlaySceneObjControl` (presumably for 2-player mode) exists only here; behavior not inspected.
- **`scene_02`**: Heaviest scene with 48 `SpriteMask`s and 4183 renderers. Contains sprite variants tagged `Arknights`, `Touhou`, `cy` (`mid_B5_Arknights`, `mid_B5_Touhou`, `s02_mid_h7B_cy`, `mid_F2_tuzi_Arknights`) and matching clips (`s02_mid_B5_arknights`, 25.9s). **Do not infer song conditions from names alone** (lesson learned when mislabeling Scene 12 as Arknights; CUSTOM_CHART_GUIDE Section 5)—read `DefaultEggControl` separately for trigger rules.
- **`scene_03`**: The only scene with **35 Spines in the background** (`Fire`, `Ghost2`, etc., under `Well1/3`, `Well3_special`, `Well3_Wacca`, `Well3_Touhou`). Well variants split by song kind under `Default/Mid/`, plus separate `FxGhost_special`. Backdrops (`Bg`, `Far`) are sprites and swappable, while well flames/ghosts are Spine with the same limitation as `scene_12` (require hiding or Spine skinning).
- **`scene_04`**: Only 33 unique sprites, mixed with collab variants like `s04_Arknights_1~5` and `s04_building_b4_Touhou`. Has a separate `s04` clip + controller in `_cy` bundle. Easiest candidate for sprite swapping (0 Spines, 3 scroll clips).
- **`scene_05`**: Already covered in `scene_10` doc Section 6. Added findings here: the Christmas variant (`scene_05_christmas`) is a **separate root in the same bundle** with `_christmas`-suffixed sprites, and `BACandyEggHandler` exists only on the non-Christmas variant. The Christmas flyover clip is `s05_long_shot_christmas` (11.17s, 5 position keys).
- **`scene_06`**: Clip `s06_cat_ball_cy` is the single most complex curve bundle (19 position, 19 scale, 11 rotation curves). Top-level includes collab-specific children (`Bg_cat _Cy_static`, `Bg_tree_Touhou`), and **note trailing spaces in node names like `'Far '`** when looking up paths.
- **`scene_07`**: `GameAudioVisualization` + 128 `GCClip`s (same bar visualizer as `scene_10`). Very long scroll periods (`far` 89.9s, `mid` 80s), making seams inconspicuous. Contains 4 Ferris-wheel Spines (`sky_wheel_1`) under `mid/roller_coaster_A`. One of two scenes (`07`, `09`) lacking `DefaultEggControl`.
- **`scene_08`**: `Mid_B` and `Mid_A` clips contain 12–13 position tracks animating individual trees/houses (`08_mid_B` 13, `08_mid_A_1` 12). Changing sprite dimensions drastically will misalign with those curves. Only 1 Spine kind: moon (`08_moon`). Bad Apple monochrome triggered by song UID uses a separate bundle `gamescene_touhou_black` (`scene_touhou_black`, 3 sprites).
- **`scene_09`**: Clips include dialog boxes (`dialog_change_m/n`, `dialog_recover_m/n`) driven by **15–48 rotation curves** rather than position—appears to be the only scene with background dialog effects (unverified). `planet_glow` (923×923) and `planet_01` form the large backdrop.
- **`scene_11`**: **Reuses `scene_10`'s artwork verbatim.** Opening both bundles together shows 52 of its 53 unique sprites share exact names with `scene_10_miku`, and 29 overlap with `rin_len` (1 remaining sprite reference failed to resolve). Because `scene_11` has no atlas of its own and points into `scene_10`'s bundle (and has 0 AnimationClips, likely reusing `scene_10` clips too, though references weren't traced directly), opening `gamescene_11` alone resolves zero sprite names. This explains why `gamescene_11` is tiny (370 KB) in CUSTOM_CHART_GUIDE Section 5, and confirms the prior "LEN stage" guess was weak (sprites match the Miku edition). **Name-based PNG replacement for `scene_10` will also apply to `scene_11`** (decide whether that is intended). Mid-song switching only supports `1`–`10` and `12`, so `11` is only used as a full-song scene.
- **`scene_12`**: See `scene_10` doc Section 5 (unchanged).
- **`touhou_black`**: `scene_touhou_black` has just one child `Touhou_black` with 3 sprites (2 unique)—the target invoked by `TouhouLogic.ReplaceBadAppleScene`, and the scene with the fewest images to replace.

## 4. Impact on Custom Paths (Organized by Option in `scene_10` Doc Section 4)

| Option | Supported Scenes | Notes |
| --- | --- | --- |
| A. Sprite name → PNG swap | **All scenes** | Safe because zero sprite-swap curves exist. `01`, `02`, `06`, `08` have many renderers, so `GetComponentsInChildren` may cost at first load—scan once per scene and cache (`InitSceneObject` only runs on scene creation) |
| Prop Spines (`03` well, `07` Ferris wheel, `08` moon, `12`) | `03`, `07`, `08`, `12` | Not altered by Option A; require hiding those `SkeletonAnimation`s or Spine skin swapping |
| B. Scroll parameter tuning | **`10`, `11`, `12` only** | `01`–`09` bake position curves into clips, so period/distance cannot be tuned; repeat tiles must match original spacing to hide seams |
| Mid-song transitions | `1`–`10`, `12` | All instantiated through `InitSceneObject`, so handled by the same Postfix (`scene_10` doc Section 1) |

**Best starting scenes**: `04` (0 Spines, 3 scroll clips, 33 unique sprites) or `touhou_black` (2 sprites). Whatever is built for `scene_10` generalizes directly. Conversely, leave `03` (35 Spines) and `02` (4183 renderers) for last.

## 5. Remaining Checks

1. Enable conditions of `DefaultEggControl` (how `Arknights`/`Touhou`/`cy` variants are picked): requires reading `DefaultEggControl` and `SceneEggTag` in ISIL; this survey inspected bundle data only.
2. Under what conditions `_cy` bundles are loaded (`LoadFromName` callers).
3. Which events trigger `scene_09`'s `dialog_*` clips, and how `scene_01`'s `DoublePlaySceneObjControl` behaves.
4. What the 1 unresolved sprite reference in `scene_11` points to.
5. In-game verification—same as Section 8 of the `scene_10` doc, still pending.
