[한국어](../../docs/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) · [English](SCENE04_CUSTOM_BACKGROUND_TEST.md) · [日本語](../../docs-ja/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) · [简体中文](../../docs-zh-CN/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md)

> This is a translation of the Korean document.

# scene_04 Background Sprite Name-Matching Replacement Experiment (Measured, 2026-11-14)

This experiment verified whether replacing `scene_04` background sprites with **PNGs of the same name** renders properly in-game.
The result was a success, and the experimental code was reverted after measurement (commit history is on branch `feature/scene04-custom-background`).

## 1. Objective

- Verify whether the simplest custom background approach (Option A: sprite name → PNG replacement) works in the live game
- Verify whether world size and anchor point are preserved by following the original PPU and pivot
- Verify whether the method used to locate scene roots (`Resources.FindObjectsOfTypeAll<SceneSubControl>()`) actually finds them

## 2. Method

- Target scene: `scene_04` in official songs (excluded for custom charts; applied only when `ShouldApplyExperimentChart == false`)
- Hook timing: `GameMusicScene.InitSceneObject(name, isActive)` Postfix
- Input folder: `{game root}\skin test\custom_background\`
  - File names must match the original sprite name. Example: `s04_building_b1.png`
  - Files placed in the folder: `s04_building_a1`, `a2`, `a3`, `b1`, `c1`, `c2`, `c3` (7 PNGs, width 120–167px, height 163–775px)
- Replacement rules
  - If a PNG with the same name as the original sprite exists, replace it; otherwise keep the original.
  - PPU = original PPU × new width ÷ original width. Thus horizontal width (world size) matches the original, while vertical height follows the PNG aspect ratio.
  - pivot = original pivot ÷ original rect size (normalized).
  - Each PNG is loaded once and cached.
- Verification: Single-line log output and visual inspection on screen

## 3. Measured Results

Log (`MelonLoader/Latest.log`, 13:28:01):

```
[SceneBackgroundSwap] scene_04: 씬 루트 2개, PNG로 교체 332개 (SpriteRenderer 전체 660개):
  s04_building_b1x128, s04_building_a2x24, s04_building_a1x72,
  s04_building_c1x28, s04_building_c2x56, s04_building_c3x24
```

| Item | Value |
| --- | --- |
| Scene root count | 2 (presumed to be the current load's root and a leftover root from an earlier load; exact load count not checked) |
| Total `SpriteRenderer`s | 660 (2 roots × 330) |
| Replaced with PNG | 332 (2 roots × 166) |
| Replacements per root | b1 64, a1 36, c2 28, c1 14, c3 12, a2 12 |
| `[ERROR]` lines | 0 |

- The replacement count per root matches the sprite counts in the scene survey document ([CUSTOM_BACKGROUND_OTHER_SCENES.md](CUSTOM_BACKGROUND_OTHER_SCENES.md)): `s04_building_b1` 64, `a1` 36, `c2` 28, `c1` 14, `c3` 12, `a2` 12.
- Pre/post execution time was not measured.
- Visual inspection: The replaced buildings appeared in their proper positions at their original size. User confirmed: "Applied properly".

## 4. Conclusions

- Option A (name-matched PNG replacement) works on `scene_04`.
- Scene roots are captured via `FindObjectsOfTypeAll<SceneSubControl>()` + name comparison. Roots from previous loads are also captured, but already-replaced sprites have an empty name so they are not replaced twice.
- Even if a PNG is smaller than the original, world size is preserved via PPU adjustment.

## 5. Failed Approaches & Workarounds (During the Same Experiment)

- **Hiding (`enabled = false`)**: Succeeded in the logs, but did not produce the desired visual result.
- **Tinting (`color`) / Outline (scaled child placed behind)**: Worked functionally, but reverted during visual inspection.
- **Substring matching on `building`**: Caught the cat silhouette `s04_building_b4`. Even when the in-game asset name contains `building`, the actual artwork may not be a building. Substring matching causes false positives; using an exact name list is safer.

## 6. Limitations and Next Steps

- Applied to official songs only. There is not yet a toggle via custom song options (`info.txt`).
- Sharpness can drop if the PNG resolution is lower than the original. Minimum image resolution criteria have not been defined.
- Because multiple scene roots remain in memory, repeated loads scan old roots each time. Cost may increase as the number of roots grows.
- The `scene_04` `_christmas` variant and other scenes (`01`–`12`) have not been verified.

## Related Files

- Experimental code: Exists in commit `e8af072` (branch `feature/scene04-custom-background`), and is not on `main` due to a subsequent revert commit.
