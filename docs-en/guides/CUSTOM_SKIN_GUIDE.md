[한국어](../../docs/guides/CUSTOM_SKIN_GUIDE.md) · [English](CUSTOM_SKIN_GUIDE.md) · [日本語](../../docs-ja/guides/CUSTOM_SKIN_GUIDE.md) · [简体中文](../../docs-zh-CN/guides/CUSTOM_SKIN_GUIDE.md)

> This is a translation of the Korean document.

# Custom Skin Creation Guide (Character · Note)

This guide covers how to replace Spine skins for characters and notes. Both use **the same file format, the same loader, and the same scaling convention**.
Note skins were verified in-game on 2026-11-11 in Scene 04 on an official song (`0-18`).

---

## ⚠️ Convention to Follow First: Skin Files Use "Half of Original Coordinates", Mod Uses "Original Scale × 2"

**Whenever creating a new skin or editing skin-loading code, always preserve this pairing:**

| Side | What It Does |
| --- | --- |
| Skin file (Spine editor) | Import the original `.skel` normally and work on it. In this workflow, **coordinates become exactly ½ of the original**. Do not alter import or export scale. |
| Mod | Reads at **2×** the original asset's `scale`. Since the base game uses `0.005` for both characters and notes, the actual runtime value is `0.01`. |

As an analogy, the skin file is a **blueprint shrunk to half size**, and the mod is a **photocopier enlarging it 2×**. Both must be used together to produce the original size.

- Characters: `CustomSkinInjector.GetOrBuild` fixes scale at `0.01`.
- Notes: `NoteSkinRules.RuntimeScale(originalScale)` = original × `HalfImportFactor` (2).

### Why This Convention Exists (Real Incident)

When first building note skins, loading them at "the same scale as original (`0.005`)" caused **notes to appear at half size** (2026-11-11).
Comparing the original `0411_road.skel` (from the game bundle) against the skin JSON showed every bone position was exactly ½:

| Bone | Original `.skel` | Skin JSON |
| --- | --- | --- |
| `body` | (11.22, 25.41) | (5.61, 12.70) |
| `fx` | (49.59, −39.31) | (24.79, −19.66) |
| `hp` | (0, 150) | (0, 75) |

This issue had not surfaced for characters because the character injector brought over from an older spine skin mod happened to hardcode `0.01` (2× the original `0.005`), so half-coordinate skins accidentally came out at original size. Thus we chose to follow the same convention for notes.
Checked directly against original `.skel` files on 2026-12-05: all 5 character skins and 14 note skins have bone positions at exactly ½ of original (median ratio `0.500`), with identical bone counts and animation names ([SPINE_STRUCTURE.md](../architecture/SPINE_STRUCTURE.md) Section 8).

### What NOT to Do

- **Changing Spine data import scale to 2 to make a "full-size" skin**: the mod doubles it again, resulting in **2× size**.
- **Changing the mod's scale back to original (×1)**: all existing character and note skins will render at half size.
- **Adjusting size via `Pack Settings` scale**: that only changes texture resolution; note/character size remains unchanged.

If you ever need to change this scaling convention, you must change characters and notes **together** and re-export every existing skin.

---

## 1. File Placement

Place files under `skin test/` in the game root, **separated by type**: characters in `skin test/character/{set_name}/`, notes in `skin test/note/{set_name}/`.
Inside each set folder, place `{set_name}.json`, `.atlas`, and `.png`. All three filenames and the folder name must match identically.

```text
H:\muse dash hwa\skin test\
├── character\
│   └── char_1_rock\char_1_rock.json / .atlas / .png      # Character (5 fixed names)
└── note\
    ├── 0411_road\0411_road.json / .atlas / .png          # Note (original skeleton name)
    └── 0411_air\0411_air.json / .atlas / .png
```

- On startup, the mod creates `character/`, `note/`, and empty folders for the 5 character sets.
- **Legacy placement** (`skin test/{set_name}/`, prior to 2026-11-11) is still read as a fallback when no matching set exists in the new location, logging `옛 위치(...)에서 읽었습니다` once per set. If both exist, the new location wins (`SkinFolderRules`).
- Placing a note set inside `character/` will not load it (and vice versa). Do not mix type folders.

| Type | Set Name | Target Replaced |
| --- | --- | --- |
| Character | `char_3_black`, `char_1_sleepy`, `char_1_rock`, `char_1_rampage`, `char_3_violin` (hardcoded in code) | Battle object and dual-hit ghost (excluding shadow) of that character |
| Note | **Original skeleton name**. For `0411_road_SkeletonData` in-game, use `0411_road` | All note prefabs using that skeleton (speeds 1, 2, 3, etc.) |

- Note skins apply **only to Christmas songs**: for custom songs, only songs with `크리스마스 … = 활성화` (or `true`) in `info.txt` (global `ForceChristmas` does not leak into custom songs); for official songs, when `ForceChristmas = true` is enabled in `MelonPreferences`.
  `공식곡에서도 크리스마스 적용하기` in `config.txt` only swaps the background and boss on official songs and does not enable note skins.
  All other songs (with Christmas disabled) use original notes. Check the log `[NoteSkin] 크리스마스 곡이라 노트 스킨을 씌웁니다` (changed on 2026-11-11; previously applied to all songs).
  Character skins apply to all songs regardless of this condition.
- The master switch for the entire feature is `EnableSpineSkin` in `MelonPreferences`.
- To turn off only character skins globally, set `[8] 캐릭터 커스텀 스킨=0` (or `false`) in `save custom key/config.txt` (added 2026-11-15).
  All characters revert to their original appearance while note skins stay active. `config.txt` is not reloaded mid-battle, so changes apply from the next play.
  The mapping of which character receives which set lives in code (`InjectHelper.TargetToBaseName`).
- If you edit note skin files while the game is running, they reload when loading the next song. Character skins require restarting the game.
- **Materials reuse the original.** The mod clones the original skeleton's atlas material (`PrimaryMaterial`) and swaps only the texture to the skin `.png` (`materialPropertySource` in `CustomSkinInjector.BuildAsset`). Dual-hit ghosts (`*_ghost`) draw the same texture as the main character using a dedicated shader material (`char_3_black_ghost_Material`: `_ColorR/G/B`, `_Alpha`, `_Distortion`) for the translucent light-blue look, so ghost assets are built separately from the main character (`SkinFolderRules.CharacterRole`). If the original material cannot be read, it falls back to `Spine/Skeleton` shader and logs a warning (as on 2026-11-20, when building everything with `Spine/Skeleton` made ghosts opaque like the main body).
  Check `[Inject] … 스킨 주입 완료 (ghost, char_3_black_ghost_Material…)` in logs to verify which material was used.
- **Touhou Black (`Bad Apple!!`) silhouette support**: Material overrides (`CustomMaterialOverride` and `SkeletonRendererCustomMaterials.customMaterialOverrides`) for both the main body (`*_touhou_black`, `PeroPeroGames/BadApple`) and dual-hit ghost (`*_ghost_Material_touhou_black`, `Unlit/Ghost`) are preserved and cached separately from normal songs (`SkinFolderRules.CharacterCacheKey`, v0.17.10).

## 2. Creation Steps

1. Extract the original skeleton (`.skel`) and images from game bundles using an AssetStudio-like tool.
   Notes are located in `gamescene_{scene_number}_assets_all_*.bundle` (e.g., `0411_road` is in `gamescene_04`).
2. Import the original into the Spine **3.8** editor. **Do not change the scale** (per the convention above).
3. Edit the artwork. **Do not delete or rename animation names** (see Section 3).
4. Export as **JSON** (Texture Atlas: Pack → Attachments). Binary `.skel` exports cannot be read by the mod.
5. Place the three exported files into `skin test/character/{set_name}/` for characters or `skin test/note/{set_name}/` for notes.

### When You Want to Rename Files

Exported filenames come from the **skeleton name** at the top of the Spine tree. Renaming it there and re-exporting is safest.
If you only rename the files manually, you must also update the first page line in `.atlas` (`0411_road.png`). The mod reads the texture name from that line (`NoteSkinRules.AtlasTextureName`). A mismatch fails with `Could not find matching atlas page in the texture array`.

## 3. Animation Names (Note Action Contract)

Note prefabs play animations by the names written in `actionData` (`in` → `in_nor_44`, `note_out_p` → `out_p`, etc.).
If even one required name is missing from the skin, the mod **does not apply the skin to that note** and logs:

```text
[NoteSkin] 0411_road: 프리팹 '...'이(가) 부르는 애니메이션이 없어 원본 노트를 씁니다: out_p
```

See Section 2 of [NOTE_SKIN_INJECTION.md](../experiments/NOTE_SKIN_INJECTION.md) for the per-prefab name table.

## 4. Adding & Hiding Parts (Characters)

Verified in-game on 2026-11-13 with `char_1_rock` (Bass Rin).

**Original character animations reassign the attachment of every existing slot at frame 0 for every action.**
All 30 animations in `char_1_rock` have `attachment` keys for all 25 slots. Two rules follow from this:

| Goal | What Works | What Does Not Work |
| --- | --- | --- |
| Attaching new parts (ears, tails, etc.) | Create a **new slot** under an existing bone (e.g. `head`) and attach the image there. Since no existing animation knows about this slot, it follows the bone from `run` through `die` without keyframes. Even with `drawOrder` keys in `die`, layering remained stable. | — |
| Removing or replacing existing parts (e.g., bass → another object) | **Overwrite the image itself** in that region (draw the replacement, or paint it transparent to hide). | Setting the slot attachment to empty/none in the setup pose: the next animation immediately re-enables it (the bass kept reappearing). |

- Test setup: added `test_ear_L/R` slots on the `head` bone (reusing the existing `silly_hair` region via `path`, magenta) and cleared the default attachment of the `weapon` slot.
  Result: the ears tracked smoothly up through `die`, while the bass kept reappearing.
- **`die`-only artwork**: `face_die` only appears in `die` (`0.033s`). It is easy to miss if you only check idle/run poses, so always verify `die` when creating a skin.
  At `0.367s`, `die` also swaps to `body_2` and `cloth_2` (shared with the Perfect attack motion) and reorders the draw order of the right hand and weapon.
- Key layouts on other character sets were not separately checked. They appear exported the same way, so if hiding fails, suspect this rule first.

## 5. Verifying via Logs

The `생성 완료` line prints once per skin, so it only appears under `LogLevel = "Verbose"`. The `노트 스킨 주입 N개째` line also prints at the default level (`Info`).

```text
[CustomSkinInjector] note:0411_road 커스텀 SkeletonDataAsset 생성 완료 (scale 0.01, material=0411_road_Material)
[NoteSkin] 노트 스킨 주입 1개째 (0411_road, 041102_road_nor_2)
```

- Anything other than `scale 0.01` means the scaling convention was broken (for Scene 04/05 notes).
- If `skin test/note/…` files are overwritten mid-battle and new assets are built, old assets are stored in `NoteSkinInjector.RetiredAssets` so pooled notes still on screen do not break, and sub-resources (`Material`, `Texture2D`, `SpineAtlasAsset`, `TextAsset`) are freed together on the next scene transition (`ResetSceneCache`).
- If notes appear at half size or double size, suspect the scaling convention first.
- If `[ERROR] ... 예외` appears without a `생성 완료` line, check the file format or atlas page name.

## Related Documents

- [NOTE_SKIN_INJECTION.md](../experiments/NOTE_SKIN_INJECTION.md) — Note creation path, action contract table, original asset format, measurements
- [CHECKLIST.md](CHECKLIST.md) — Pre-change checklist (scaling convention items)
