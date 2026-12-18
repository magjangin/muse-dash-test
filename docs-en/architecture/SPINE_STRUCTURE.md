[한국어](../../docs/architecture/SPINE_STRUCTURE.md) · [English](SPINE_STRUCTURE.md) · [日本語](../../docs-ja/architecture/SPINE_STRUCTURE.md) · [简体中文](../../docs-zh-CN/architecture/SPINE_STRUCTURE.md)

> This is a translation of the Korean document.

# Spine Structure Map (Muse Dash 6.7.0)

> Static analysis dated 2026-12-05. Without launching the game, we read all of `H:\muse dash hwa\MuseDash_Data` (5,224 files: 5,219 bundles + `.assets`, etc.)
> with UnityPy and unpacked all 909 resulting `.skel` files using our custom Spine 3.8 binary dissector (`tools/spine/skel38.py`).
> Every single one of the 909 files **parsed cleanly to the exact final byte**, with 0 parser errors. See [Chapter 10](#10-how-to-re-measure-toolsspine) for how to re-measure.
>
> Custom skin creation instructions are in [CUSTOM_SKIN_GUIDE.md](../guides/CUSTOM_SKIN_GUIDE.md), and the note injection path is in
> [NOTE_SKIN_INJECTION.md](../experiments/NOTE_SKIN_INJECTION.md). This document describes the **underlying asset and runtime structure**.

## 0. At a Glance

| Item | Value |
| --- | --- |
| Spine data version | **3.8.99** (908 assets). 1 exception: only `welcome11.skel` in `welcome_11` is 3.8.90 |
| Runtime | spine-unity 3.8 (`Il2Cppspine-unity`), shaders `Spine/Skeleton` · `Spine/Skeleton Tint` · `Spine/SkeletonGraphic` |
| Skeleton format | 100% **binary `.skel`** (no JSON skeletons in the game) |
| Texture alpha | **Premultiplied Alpha (PMA)**. Material `_StraightAlphaInput = 0`, confirmed PMA via pixel inspection |
| Default scale | `SkeletonDataAsset.scale` **0.005** (battle, notes, victory/fail, Elfins). Exceptions in §3 |
| Object counts | `SkeletonDataAsset` 967, `SpineAtlasAsset` 616, `SkeletonAnimation` 2,450, `SkeletonGraphic` 186, `SkeletonMecanim` 104 |
| Game wrappers | `SpineActionController` 2,405 (attached to almost every battle Spine object), `BoneFollower` for note catching 1,584 |

`SkeletonDataAsset` (967) outnumbers `.skel` (909) because **some assets reuse the same `.skel` with a different atlas**
(notably double-hit afterimages `*_ghost_SkeletonData`, §4).

## 1. Three Rendering Modes

The game renders Spine using three components. How a skin can be swapped depends on which one it uses.

| Component | Where | What Drives Animation | Used For |
| --- | --- | --- | --- |
| `SkeletonAnimation` | World (battle screen) | Game code (`SpineActionController.PlayByKey` → `AnimationState`) | Battle characters/notes/bosses, home backgrounds, welcome sequences |
| `SkeletonMecanim` | World / under UI | Unity `Animator` controller (`*_Controller`) | Home screen characters (`*_main_show`), Elfins, combo FX (`fx_combo_*`), shop billboards |
| `SkeletonGraphic` | UI Canvas | Looping start animation (`standby`, etc.) or UI script | Result victory/fail, DLC shop, welcome, Elfin UI display |

**The mod currently handles only `SkeletonAnimation`** (character and note skins, `SpineActionController.Init` Postfix).
`SkeletonMecanim` ties animation names to Animator clips, and `SkeletonGraphic` uses a UI-only material (`SkeletonGraphicDefault`),
so the same injector cannot be used directly (§9).

## 2. Where Assets Live (Bundle Classification)

There are 272 bundles containing `.skel` files. Breakdown by bundle name (prefix before hash):

| Category | Bundle Name | `.skel` Count | Component | Notes |
| --- | --- | --- | --- | --- |
| Notes & Bosses | `gamescene_01`–`12_assets_all` | 475 | `SkeletonAnimation` | 38–60 per scene. Normal notes use per-scene shared atlas (`s05_atlas`, etc.) |
| Note Variants | `gamescene_NN_fool`, `_cy`, etc. | 0 | `SkeletonAnimation` | No skeletons inside; only prefabs **externally referencing `SkeletonDataAsset` from the main bundle** |
| Shared Notes | `gamescene_common` | 5 | `SkeletonAnimation` · `SkeletonGraphic` | Heart (`0002_hp`), musical note (`0003_score`), wall (`0011_wall`), Touhou items |
| Character Battle | `char_N_<name>_battle` | 85 | `SkeletonAnimation` | §4 |
| Character Home | `char_N_<name>_main` | 72 | `SkeletonMecanim` | `*_main_show`, **scale 0.5** |
| Character Victory | `char_N_<name>_victory` | 59 | `SkeletonGraphic` (some Mecanim) | `standby` loop |
| Character Fail | `char_N_<name>_fail` | 52 | `SkeletonGraphic` (some Mecanim) | `standby` loop |
| Character Shared | `char_N_common`, `char_common_battle` | 15 | — | Shadows `char_N_shadow`, cat shadow `char_0_shadow_cat` |
| Elfins | `elfin_*` | 16 | `SkeletonMecanim` + `SkeletonGraphic` | Both components share the same single `SkeletonData` |
| Welcome (Login FX) | `welcome_01`–`42` | 57 | All three | Many skeletons contain audio events (§5) |
| Home Background | `pnlhome`, `pnlhome&navigation` | 17 | `SkeletonAnimation` · `SkeletonGraphic` | OceanWorld background scale 0.5 |
| DLC Shop | `pnldlc` | 9 | `SkeletonGraphic` | Logos, stars, lightning, etc. scale 0.01 |
| Song Select Billboards | `pnlstage` | 8 | `SkeletonMecanim` | `advertising_*`, Miku logo |
| Company Logos | `pnlwelcomecommon` | 6 | — | peropero / hasuhasu logos |
| Combo FX | `gamemain` | 5 | `SkeletonMecanim` | `fx_combo_0/1/2` (+ Touhou black variant) |
| Dave Collab | `gamescene_dave`, `spi_*` (19 fish) | 28 | `SkeletonAnimation` | Fish scale 0.01 |

**MD1 album covers are not Spine.** There is not a single `SkeletonDataAsset` with `cover`, `album`, or `jacket` in its name,
and the only Spines in the song select bundle (`pnlstage`) are billboards (`advertising_*`) and the Miku logo (`miku_buy_LOGO`, `miku_name`).

## 3. Scale (`SkeletonDataAsset.scale`)

| Value | Where |
| --- | --- |
| **0.005** | Battle characters/shadows/afterimages, notes/bosses, victory/fail screens, Elfins, most welcomes |
| 0.5 | Home screen characters `*_main_show`, home OceanWorld background (`main_bg_OceanWorld_*`) |
| 0.01 | DLC shop decorations (`logo`, `star`, `wing`, `lightning`), Dave fish (`spi_*`), some home dialog effects |

0.5 and 0.01 appear to have different parent Transform scales (unconfirmed). When creating skins, simply follow the current rule (`NoteSkinRules.RuntimeScale`) of **reading and using the scale of the original asset being replaced**.

## 4. Anatomy of One Character (`char_1_rock` Base Rin Example)

| Bundle | Skeleton | Bones / Slots / Anims | Renders |
| --- | --- | --- | --- |
| `char_1_common` | `char_1_shadow` | 4 / 1 / 22 | Battle shadow (`rock_girl_battle_shadow`) |
| `char_1_rock_battle` | `char_1_rock` | 44 / 25 / 30 | Main body `rock_girl_battle`, afterimage `rock_girl_battle_ghost` |
| 〃 | `char_1_rock_cat` | 3 / 23 / 31 | Cat form `_cat`, `_cat_ghost` |
| `char_1_rock_main` | `1_rock_main_show` | 126 / 64 / 15 | Home screen (`SkeletonMecanim`, scale 0.5) |
| `char_1_rock_victory` | `1_rock_victory` (+`_hexie`) | 108 / 48 / 1 | Victory screen (`SkeletonGraphic`) |
| `char_1_rock_fail` | `char_1_rock_fail` | 70 / 29 / 2 | Fail screen, skins `default` · `rock` |

Variant rules:

- **Afterimage `_ghost`**: Uses the **same `.skel` and same `.atlas`** as the main body, with a separate `SpineAtlasAsset` and only the material swapped to a dedicated shader (`char_N_*_ghost_Material`).
  That is why there is one extra `SkeletonDataAsset`, and why the mod keeps a separate afterimage cache ([HANDOVER_NOTES.md](HANDOVER_NOTES.md) §1).
- **Cat form `_cat`**: Has 3 bones (`root`, `body_X`, `body_Y`) and **one slot per action** (`run`, `jump`, `perfect1`…`perfect4`, `hurt`, `die`, 23 total)—a **sprite-swap style** where animations simply toggle the matching slot on. Hard to replace using a skeletal-animation skin workflow.
- **Censored version `hexie`**: Split either as a separate skeleton (`*_hexie.skel`, object name `review`) or as `hexie`/`origin` skins inside one skeleton
  (`char_1_bunny`, `char_3_evil`, `char_3_magic`, `char_3_maid` battle). Battle prefabs with `initialSkinName = origin` are these.
- **Muscle `_muscle` / `musclerin` · `muscleburo` · `musclemarija`**: Separate character skeletons. The latter three are simplified variants with only 12 animations (`in`, `run`, `road_hit_*`, `face_1~3`).
- **Touhou Black**: Overwritten via `*_Material_touhou_black` materials and `SkeletonRendererCustomMaterials` (531 instances; skeleton untouched).

## 5. Inside the Skeletons (All 909)

| Item | Value |
| --- | --- |
| Attachment types | region 27,416 · mesh 19,383 (weighted meshes 15,643) · clipping 604 · linkedmesh 420 · path 40 |
| Constraints | 148 skeletons with IK, 52 transform, 16 path |
| Skins | Mostly single `default`. 75 have 2+ skins (censored `hexie`/`origin`, Racer `Mad`/`Normal`, notes `0301`/`0307` whose bodies exist only in skins, etc.) |
| Blend modes | By slot: normal 38,572 · additive 453 · multiply 91 · screen 69 |
| Tint black (dark color) | 144 skeletons have dark color on slots, 120 use two-color timelines → why the material is `Spine/Skeleton Tint` |
| Mesh deformation (`deform`) | 428 skeletons have `deform` keys in animations |
| Draw order keys | 488 skeletons |
| Editor info (`nonessential`) | Included 623 / omitted 286. FPS of included ones: 30 (619), 60 (4) |

**Spine events are barely used in battle logic.** 30 skeletons have events, and on the battle side there are only two: `char_1_racer` (`BoomMusic`, `ScreenShakes`) and
note `0301` (`0301_portal`). The rest are for welcome/home/victory sequences, and 13 carry audio paths (`*.mp3`/`*.ogg`) in events.
Battle judgment timing is determined not by Spine events, but by the game's `SkeletActionData.actionEventIdx` (§6) and note data.

## 6. Animation Contracts

### 6.1 Characters: Action Keys → Animations

`SpineActionController.actionData` (`SkeletActionData[]`) on battle character prefabs is a **key called by the game → animation list** table.
27 key names are common across characters (`char_run`, `in`, `char_hurt`, `char_jump_hurt`, `char_die`, `char_press`, `char_atk_miss`, `char_atk_g`, `char_atk_p`,
`char_jump`, `char_jumphit`, `char_jumphit_great`, `char_downhit`, `char_downpress`, `char_uphit`, `char_uppress_start`, `char_uppress`, `char_uppress_end`,
`char_uppress_hurt`, `char_big_press`, `char_bighit`, `char_up_press_s`, `char_down_press_s`, `char_up_press_s2b`, `char_down_press_s2b`,
`char_up_press_b2s`, `char_down_press_b2s`). Only Marisa has an extra `char_fly` (compared across `rock`, `marisa`, `bloodheir`, `rin`).

`SkeletActionData` fields: `name` (key), `actionIdx` (animation name array), `isRandomSequence` (pick one randomly from array: `char_atk_p` → `road_hit_perfect_1~4`),
`isEndLoop` (loop the last one), `protectLevel`/`isSelfProtect` (prevent lower-priority actions from interrupting), `actionEventIdx` (game-side event ID per animation; values 0, 4, 6, 7, 10 observed, meaning unconfirmed).

**What differs per character is the right-hand animation names.** Example: Base Rin has no `in` animation so key `in` → `run`, and no `up_hit` so `char_uphit` → `air_hit_perfect_4`.
The cat form of the same character maps `in` → `in` and `char_uphit` → `up_hit`.

Animation name sets split into two generations:

- **1st Gen (30)** (`rock`, `rampage`, `bunny`, `santa`, `sleepy`, `worker`, `jk`, `joker`, `pilot`, `robot`, `zombie`, `black`, `evil`, `magic`, `maid`, `violin`, `yume`, `neko`):
  `run` `standby` `jump` `jump_hurt` `hurt` `die` `press` `up_press_hit` `down_hit` `down_press_hit` `double_hit_1~2`
  `road_hit_perfect_1~4` `road_hit_great_1~3` `road_hit_miss` `air_hit_perfect_1~4` `air_hit_great_1~3` `air_hit_hurt` `air_press_end` `air_press_hurt`
- **2nd Gen**: Drops `standby` from 1st Gen and adds `in` and `up_hit` (`pirate`, `racer`, `thief`, `diver`, `exorcist`, `dancer`, `sister`, `spectre`, `miku`, all cat forms, etc.).
  Character-unique actions attach on top of this: Ola `*_bug`, Bloodheir `*_big`·`big_small`·`small_big`, Amiya `*_fever_*`, Reimu/Marisa `air_die`·`fever`·`jump_to_down`,
  Rin & Len `*_cheer_*` (replaces half of hits with cheer actions), W `*_perfect_5`, Clear `hit_miss`, Legend Buro lacks `*_perfect_4`, Racing Horse is a 22-anim abridged set.

The mod's character skins carry all the same animation names as the originals (5 verified, §8).
To add contract checks to character skins like notes, you only need to inspect the names appearing in that prefab's `actionData` (dumped via `tools/spine/actiondata.py`).

### 6.2 Notes & Bosses: Naming Conventions

Counting animation names across the 475 skeletons in scene bundles with numbers normalized to `N`:

| Pattern | Count | Meaning |
| --- | --- | --- |
| `in_nor_N` / `in_up_N` / `in_down_N` | 603 / 381 / 273 | Entrance (flight) animation. `N` = length (frames at 30fps) → note speed tier ([NOTE_SPEED_DT.md](../experiments/NOTE_SPEED_DT.md)) |
| `out_p` / `out_g` | 383 / 383 | When hit with Perfect / Great |
| `standby` | 361 | Idle |
| `in_boss_N_N`, `boss_N_nor_N`, `boss_N_up_N`, `boss_N_down_N` | 345 / 156 / 12 / 12 | Projectiles thrown by bosses |
| `hurt_N`, `out_nor_N` | 48 / 36 | Multi-hit (punching bag) hit / miss |
| `destroy` | 62 | Gear destruction |
| `in_N_old`, `in_up_N_old`, `in_nor_N_explode`, `in_nor_N_hint` | 57 / 39 / 57 / 7 | Hold, explode, and hint variants |

Bosses belong to the `NN01` / `NN02` / `NN03` families (18 total); for example `0401` has 24 animations including `in` `out` `standby` `hurt` `outside`
`close_atk_1_48` `far_atk_1(_start/_standby/_end)` `multi_atk_48(_end)` `multi_atk_hurt(_end)` `atk_1_to_2`.
A single note's original skeleton contains animations for all speeds (`0411_road`: `in_nor_33/38/44`, `in_up_23/26/30`, `in_down_23/26/30`, `out_p`, `out_g`, `standby`),
and each prefab selects one via `actionData`.

## 7. Game Code Architecture

```text
BaseSpineObjectController (idx, m_Sac, m_Renderer, m_CatchAir/Ground …)
 ├─ BaseEnemyObjectController     Notes & bosses
 ├─ GirlActionController          Battle characters
 ├─ SubGirlActionController / MultiGirlActionController
SpineActionController (MonoBehaviour, m_Sac of the controllers above)
 ├─ m_SkeletonAnimation, m_Bones (Dictionary<string, Bone>: populated by InitSkField)
 ├─ actionData / m_FeverActionData : SkeletActionData[]
 ├─ Init(idx, scene) → InitSkField / DoctorSkInit / MikuSkInit / CryptonSceneInit / JkSkillInit
 └─ PlayByKey(key) → TryGetSkeletActionData → PlayByData → SetAnimation/AddAnimation
```

- **Note catch position**: Child `Catch` on note prefabs follows a bone via `BoneFollower`. Target bones are `Y` (1,177), `body` (240), `pc` (102), `above_Y` (6).
  Custom note skeletons must not delete these bone names.
- **The game's own skeleton-swapping mechanisms** (models for skin injection):
  - `DoctorSkInit` · `MikuSkInit` · `CryptonSceneInit` inside `SpineActionController.Init`: swap a note's `SkeletonDataAsset` conditionally.
  - `SkinSwitchController` (`elfin_egg`): cycles a list of `switchSkeletonDataAssets` into `SkeletonGraphic` → **official path for swapping UI Spine**.
  - `SpineSkeletonGraphicOption` (localization): swaps `SkeletonGraphic`'s `SkeletonDataAsset` per language.
  - `ReplaceSpine`/`ReplaceSpinePart`: tools that swap assets and `RuntimeAnimatorController` together on `SkeletonAnimation` or `SkeletonMecanim`+`Animator`, though unused in 6.7.0 bundles.
- UI side: `CharacterUISpineAnimationController` (sequential playback of victory/fail `SkeletonGraphic`), `PreWarmChildrenSkeletonGraphic`, `AddtiveSkeletonAnimationController`.

## 8. Texture, Material & Skin Convention Verification

- Battle/note materials are `Spine/Skeleton` (`Spine/Skeleton Tint` if tint black is present), and UI is `Spine/SkeletonGraphic` + `SkeletonGraphicDefault`.
  All have `_StraightAlphaInput = 0` and textures are PMA (>99.5% of translucent pixels have RGB ≤ Alpha, with the remainder being compression noise).
  User custom skin PNGs (5 characters, 14 notes) also came out PMA under the same check. **Keep "Premultiply alpha" enabled in Spine export.**
- Atlases use 3.8 text format (`page.png` / `size` / `format: RGBA8888` / `filter: Linear,Linear` / `repeat: none`). Multi-page atlases have one material per page.
- **Directly cross-checked the "skin files are ½ coordinates of original" convention against original `.skel` files (2026-12-05).** Across 5 characters (`char_1_rock`, `char_1_rampage`, `char_1_sleepy`, `char_3_black`, `char_3_violin`) and
  all 14 note skins, the median bone position ratio was 0.500 (some notes 0.4998–0.4999), and bone counts and animation names matched the originals.
  Previously, the character side was "inferred from symptoms"; now it is measured fact.

## 9. Implications for Sequel (MD2)

According to AGF 2026 on-site info, MD2 **uses only Spine without Live2D, and album covers mix Spine + 3D** (MD2 repo `docs/MD2_LAUNCH_CHECKLIST.md` §8 H).
What can be carried over from MD1's structure:

1. **Because covers are UI, they are likely `SkeletonGraphic`** (inferred). In MD1, all Spines on UI canvases—victory/fail, DLC, welcome—were `SkeletonGraphic`.
   Since the current mod's injector only handles `SkeletonAnimation` (replacing `skeletonAnimation.skeletonDataAsset` + `Initialize(true)`), covers will need
   a new path that replaces `SkeletonGraphic.skeletonDataAsset` + calls `Initialize(true)` + keeps materials in the `SkeletonGraphicDefault` family.
   Because the game's `SkinSwitchController` does exactly this, look for a similarly named mechanism first in MD2.
2. **If covers are `SkeletonMecanim`**, skin animation names must match Animator clip names. Don't swap assets alone—inspect the controller too, like `ReplaceSpinePart`.
3. **Check version first**: On launch day, opening one `.skel` with `python -I tools/spine/skel38.py <file>` prints the version on line 1.
   If it is not 3.8 (e.g., 4.x), the binary format differs, so this parser and MD1 skins (3.8.99 JSON) cannot be used as-is and must be re-exported from the Spine editor.
4. Action key tables (`actionData`), `BoneFollower` bone names, PMA, and ½-coordinate conventions can be immediately compared on MD2's first dump using the same tools.

## 10. How to Re-Measure (`tools/spine/`)

All scripts are read-only and do not launch the game. Python 3.12 + UnityPy 1.25 (+ Pillow, numpy only for PMA checks).

| Script | What It Does | Example |
| --- | --- | --- |
| `scan_bundles.py` | Lists Spine-related `MonoBehaviour` and `TextAsset` entries across all bundles as jsonl (~95s with 10 workers) | `python -I tools/spine/scan_bundles.py "H:/muse dash hwa/MuseDash_Data" out/all.jsonl 10` |
| `census.py` | Re-opens only bundles with `.skel` from above and dissects all of them → summary jsonl (~7s) | `python -I tools/spine/census.py "H:/muse dash hwa/MuseDash_Data" out/all.jsonl out/census.jsonl` |
| `skel38.py` | Dissects one `.skel`. With `--json`, includes bones, slots, skins, attachments, and per-animation timelines | `python -I tools/spine/skel38.py 0411_road.skel` |
| `actiondata.py` | Prints the `actionData` table of a prefab inside a bundle | `python -I tools/spine/actiondata.py <char_1_rock_battle bundle> girl_battle` |
| `extract.py` | Extracts `.skel`/`.atlas`/png from a bundle group so `sv-cli` / Spine editor can read them | `python -I tools/spine/extract.py <bundle_dir> out char_1_rock_battle` |

Place output (`out/`) outside the repository (in a scratch folder), as it contains game assets.

`skel38.py` reads in the exact same order as spine-csharp 3.8 `SkeletonBinary` and self-verifies whether the byte count read to the end equals the file size (`parse=OK`).
`sv-cli info` (`spine hwa`) only lists animations and skins, so use this when bones, slots, events, or constraints are needed.

## 11. Unknowns

- Meaning of `SkeletActionData.actionEventIdx` values (0, 4, 6, 7, 10). Inspecting `PlayByData` in ISIL should reveal it.
- Why `*_main_show` (0.5) and DLC decorations (0.01) have scales different from 0.005 (presumed parent scale).
- Which of an Elfin's `SkeletonMecanim` object vs. `SkeletonGraphic` (`*_main_show`) appears in battle.
- Whether external `SkeletonDataAsset` references on `gamescene_NN_fool` notes match the ones in the main scene bundle (verified only up to CAB path ID).
