[한국어](../../docs/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) · [English](CUSTOM_BACKGROUND_FEASIBILITY.md) · [日本語](../../docs-ja/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) · [简体中文](../../docs-zh-CN/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md)

> This is a translation of the Korean document.

# Custom Background (Theme) Feasibility Survey: Based on `scene_10` (Research Only, 2026-11-12)

Records from inspecting Cpp2IL ISIL and game bundles (`UnityPy`) to see whether battle backgrounds can be replaced with user artwork as the next step after note/character skins. The target is **`scene_10` (Crypton / Vocaloid stage)**, with a brief comparison against older `scene_05`. No code has been written yet.

- ISIL: `Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil` (Muse Dash 6.7.0)
- Bundle: `MuseDash_Data/StreamingAssets/aa/StandaloneWindows64/gamescene_10_assets_all_*.bundle` (Addressables)

## 1. Background Loading Path (ISIL, Common Across All Scenes)

```
GameMusicScene.LoadScene(sceneName)
 ├─ SceneFestival(sceneName)                 ← Christmas name replacement (ChristmasFestivalPatch)
 ├─ InitSceneObject(name, isActive=true)     ← Initial background
 ├─ Boss.SetBoss / SetGameBrightnessColor / PreLoadEnemy / PreLoadExtraObjs
 └─ For each mid-song switch entry: String.Format("scene_{0:00}") → SceneFestival → InitSceneObject(name, false)

GameMusicScene.InitSceneObject(name, isActive)
 ├─ TouhouLogic.ReplaceBadAppleScene(name)   ← Precedent of game swapping whole scene itself (scene_touhou_black)
 ├─ StageBattleComponent.CreatePrefabAndCache(name)
 │    = Lookup cache dict → if missing, ResourcesManager.instance.LoadFromName<GameObject>(name) (Addressables) → Object.Instantiate
 ├─ Strip "(Clone)", attach parent
 ├─ Find SceneSubControl → SceneSubControl.Init() → register in SceneSubCtrls dictionary
 └─ SetActive(isActive)

SceneChangeController.ChangeScene(sceneInfo)   ← Mid-song scene-switch note (0004yy)
 └─ Find already-built object by "scene_NN" (+ "_christmas"), SetActive, Boss.SceneBossChange
SceneChangeController.SceneAnimationReset → Animator.Rebind + SceneSubControl.ResetScrollProgress
```

**Every background object (initial scene + mid-song switch scenes) is instantiated in one place: `InitSceneObject`.** A single Postfix there can touch all of them; `ChangeScene` merely toggles already-created objects on and off.

`SceneSubControl.Init` collects `Animator`, `SkeletonAnimation`, `ParticleSystem`, `DOTweenAnimation`, and `SceneScrollableControl` underneath the scene and uses them for Pause, "Freeze Background" (`SetFreeze`), and boss entrance events (`Battle/OnBossIn` / `OnBossOut`). Swapping images in place preserves all of that handling automatically.

### 1-1. Pseudocode Verification (REA/Ghidra, 2026-11-12)

Sliced only the target functions via `pe_slice.py` and decompiled in Ghidra. Field names were matched to `[FieldOffset]` in `cpp2il_out` (`ilspycmd -t Assets.Scripts.UI.GameMain.SceneSubControl`).

`SceneSubControl.UpdateAllData` (RVA `0x1E58950`):

```c
// +0x18 m_SceneIdx: 8 if named "scene_touhou_black", otherwise digits parsed by Regex("\d+")
this->m_SceneScrollableControl (+0x78) = transform.GetComponentInChildren<SceneScrollableControl>(true);
this->m_Animators          (+0x58) = transform.GetComponentsInChildren<Animator>(true).ToList();
this->m_SkeletonAnimations (+0x60) = transform.GetComponentsInChildren<SkeletonAnimation>(true).ToList();
this->m_ParticleSystems    (+0x68) = transform.GetComponentsInChildren<ParticleSystem>(true).ToList();
this->m_DoTweenAnimations  (+0x70) = transform.GetComponentsInChildren<DOTweenAnimation>(true);
foreach (x in m_Animators / m_SkeletonAnimations / m_ParticleSystems) {
    ctrl = x.gameObject.GetComponent<Addtive…Controller>();
    if (ctrl == null) ctrl = x.gameObject.AddComponent<Addtive…Controller>();
    ctrl->sceneSubControl (+0x18) = this;      // Register for Pause / Freeze Background
}
```

`GameMusicScene.InitSceneObject` (RVA `0x1E5F7E0`):

```c
if (TouhouSong) name = TouhouLogic.ReplaceBadAppleScene(name);
this->sceneObj (+0xA0) = StageBattleComponent.instance.CreatePrefabAndCache(name);
if (sceneObj == null) { Debug.Log("Scene " + name + " has no prefabs."); return; }
sceneObj.name = sceneObj.name.Replace("(Clone)", "");
sceneObj.transform.SetParent(<game scene root>);
sub = sceneObj.GetComponent<SceneSubControl>();
if (sub) { sub.Init(); this->SceneSubCtrls (+0xC0).Add(sub.m_SceneIdx, sub); }
sceneObj.SetActive(isActive); …
```

**The code does not care about renderer type.** Whether sprite or Spine, it clones whatever is in the prefab and registers `SkeletonAnimation` for pause alongside `Animator`. Thus whether a background uses sprites or Spine is decided by **prefab data**, not code, and differs per scene.

### 1-2. Full Cross-Scene Tally (Bundle Data)

Counted `SpriteRenderer` and `SkeletonAnimation` components under `scene*` roots across all 30 `gamescene_*.bundle` files (`_cy`, `_fool`, and `common` bundles have no scene root).

| Scene | SpriteRenderer | Spine | Background Spine Elements |
| --- | --- | --- | --- |
| scene_01 | 1714 | 0 | |
| scene_02 | 4183 | 0 | |
| **scene_03** | 220 | **35** | `s03_fire`, `s03_ghost`, `s03_ghost_cy1/2` |
| scene_04 | 330 | 0 | |
| scene_05 / _christmas | 64 / 81 | 0 | |
| scene_06 | 774 | 0 | |
| **scene_07** | 256 | **4** | `sky wheel` (Ferris wheel) |
| **scene_08** | 821 | **2** | `s08_moon` |
| scene_09 | 512 | 0 | |
| scene_10_miku / _rin_len | 295 / 300 | 0 | |
| scene_11 | 296 | 0 | |
| **scene_12** | 258 | **19** | Birds, cats, teacup, hotpot, Arknights fireworks, etc. (Section 5) |

The backdrop across every scene consists of sprites, with Spine mixed in only for **moving props** in a few scenes (03, 07, 08, 12). Images inside game bundles are sprite atlas textures rather than standalone PNG files; PNG is simply the input format we propose for injecting custom artwork.

## 2. Quirk of `scene_10`: Empty Shell + 2 Variants

The `scene_10` prefab in the bundle is an **empty shell with no children, carrying only `CryptonSceneHandler`**. The real stage lives in two variants:

| Prefab | Selection Condition |
| --- | --- |
| `scene_10_miku` | Default |
| `scene_10_rin_len` | `DBMusicTagDefine.IsRinLenEggSong(uid)` is true (selected song UID is in the Rin/Len Easter egg list) |

`CryptonSceneHandler.Awake` picks one variant based on that condition and instantiates it under the shell (`localPosition = 0`) via `InstantiateSceneObject`. Because `Awake` runs inside `Instantiate`, **by the time `InitSceneObject` Postfix runs, the variant is already attached as a child.** Custom songs inherit the host song's UID so they usually get `miku`; to pin a variant, you can use a Prefix on `IsRinLenEggSong`.

## 3. Structure of `scene_10_miku`

```
scene_10_miku (SceneSubControl, SceneScrollableControl[m_DefaultStepPerSecond=8], ScrollableGear, OffsetGroup, CryptonEggControl)
└─ ScrollableGear
   ├─ Near            Glowsticks (LightStick, LightStick2) — each Scrollable
   ├─ Floor           s10_track, s10_road_dark, s10_track_line, s10_shadow_white, s10_speaker_box_small
   ├─ Mid1            Vocaloids (s10_miku/kaito/meiko/rin/len), spotlights, large/medium speakers
   ├─ Mid2            Stage (s10_stage, s10_stage_mark, s10_stage_miku_1/2), flags, cubes, synth, notes, guitar (has SpriteMask)
   ├─ Mid2_lightStick Rear glowsticks
   ├─ Mid3            6 × stars (s10_star)
   ├─ Far             AudioClips: GameAudioVisualization, 128 visualizer bars
   └─ Bg              Single s10_bg sprite (no scroll)
└─ par_star (ParticleSystem)
```

Background visuals are **100% `SpriteRenderer`**. Spine (`SkeletonAnimation`) exists only on notes and bosses.

> **Verification (2026-11-12):** Dumped full object paths for every Spine component in `gamescene_10_assets_all` and `gamescene_10_fool_assets_all`. Every root was either a note prefab (`10xxyy`) or boss (`1001`), with **0 under `scene_10*`**. `CryptonEggControl`/`SceneEggAbstractController` do not load external assets at runtime either (no `LoadFromName` or `Instantiate` in ISIL). Vocaloid characters (`s10_miku`, `s10_kaito`, `s10_rin`, etc.) are single sprites animated in position/scale by parent `Animator`s (`Miku`, `Kaito`, `kagamine`). Confirmed by extracting PNG sprites from a matching bundle copy (`H:\유튜브 곡 모음\…\gamescene\`, identical SHA1 to game folder). Note that `s10_bg` is a stretched 16×16 solid-color swatch, so replacing it requires adjusting scale as well. The `rin_len` variant uses the exact same skeleton with sprites swapped to `_rin`/`_rin_len` editions (`s10_track_rin_len`, `s10_stage_rin`, `s10_star_rin`, yellow/orange glowsticks, etc.).

### 3-1. Scrolling: New `Scrollable` System (Not Legacy `Animator`)

`SceneScrollableControl.Update` → `OnUpdate(tick)` advances each layer's scroll offset by (ISIL):

```
offset += speedMul × m_DefaultStepPerSecond(8) × deltaTime × Scrollable.m_SpeedFactor
progress = Repeat(offset / m_ScrollLength)   → OffsetGroup translates along m_Angle (−180 = left)
```

Layers with `m_IsGroup = 1` arrange their children to tile within `m_ScrollLength` in `Scrollable.Start` (`m_Anchor` as origin). Serialized values in the bundle (`miku` variant):

| Layer | `m_ScrollLength` (Repeat Interval) | `m_SpeedFactor` | Speed (units/sec = 8 × factor) |
| --- | --- | --- | --- |
| Near/LightStick | 15.4 | 0.8 | 6.4 |
| Near/LightStick2 | 15.4 | 0.7 | 5.6 |
| Floor | 12.8 | 0.65 | 5.2 |
| Mid1 | 73.2 | 0.4 | 3.2 |
| Mid2 / Mid2_lightStick / Mid3 | 54.9 | 0.3 | 2.4 |
| Far | 44.8 | 0.2 | 1.6 |
| Bg | (No Scrollable, static) | — | 0 |

Because these are serialized fields, **length and speed can be changed at runtime** (unlike legacy scenes where curves are baked into Animator clips).

### 3-2. Do Animations Overwrite Sprites?

Inspected all 20 AnimationClips in the `scene_10` bundle: **zero sprite (`PPtr`) curves exist.** Clips only animate Transform position/rotation/scale, `SpriteRenderer` color, and GameObject active flags. Therefore replacing sprites will not be reverted by `Animator.Rebind` (scene reset) or playing animations. Color-tinting clips (`lightstick_red_in/out`, `MikuScreen`, `RinLenScreen`) continue tinting the replacement artwork naturally.

### 3-3. Audio Visualization

`GameAudioVisualization` under `Far/AudioClips` animates 128 bars in `FixedUpdate` from the audio spectrum (`GetSpectrumAudiosource` → `MakeFrequencyBands` → `BandBuffer` → `CreateAudioBands`). Whether it reacts to custom song audio depends on which `AudioSource` the game listens to and must be checked in-game.

## 4. Candidate Implementation Paths (`scene_10`)

### A. Sprite Replacement (Recommended, Low Risk)

In `GameMusicScene.InitSceneObject` Postfix, locate the variant under `scene_10`, iterate `GetComponentsInChildren<SpriteRenderer>(true)`, and replace each matching sprite with **a `Sprite` built from a PNG named `{original sprite name}.png`**:

- Folder convention mirrors note skins: `skin test/scene/scene_10/{original sprite name}.png` (or `scene_10_miku/` / `scene_10_rin_len/` if variant-specific). Missing files keep the original sprite.
- Setting `Sprite.Create` pivot to `originalPivot / rect.size` and `pixelsPerUnit` to the original keeps position and size identical; use PPU if you want to resize art.
- Seamless tiling: **for single-sprite repeating layers like Floor, image width must match the repeat interval (12.8 units).** Standalone props like stage/characters have no size constraint.
- Providing a dump script extracting original PNGs plus a pivot/PPU table makes authoring easy (doable with UnityPy).
- Song targeting toggles via per-song `info.txt` like note skins; modify only cloned instances—never touch original prefabs/atlases—so official songs are unaffected.

### B. Layer Addition / Scroll Tuning (Medium)

- Disabling original props (`SetActive(false)`) and parenting a new `GameObject + SpriteRenderer` under the same layer (`Mid1`, etc.) inherits that layer's scrolling automatically.
- Tweaking `Scrollable.m_ScrollLength` and `m_SpeedFactor` adjusts repeat spacing and parallax speed. Because `m_IsGroup` layers compute child placement in `Start`, **they must be changed before `Start` (same-frame Postfix)**; modifying later requires checking `ResetScrollProgress` / re-layout.

### C. Full Custom Scene (High)

Since `CryptonSceneHandler` already uses a "shell + runtime instantiation" pattern, attaching a custom hierarchy beneath the shell is the most natural approach. Requires: `SceneSubControl` (scene index parsed from name), `SceneScrollableControl` + `ScrollableGear` + per-layer `Scrollable`/`OffsetGroup` (`AddComponent` and populate fields), and reusing host `HitPoints_10`/boss positions. Evaluate after verifying A and B in-game.

## 5. `scene_12`: Scene With Spine in the Background (Verified 2026-11-12)

Unlike `scene_10`, **`scene_12` has 19 Spine (`SkeletonAnimation`) objects inside its background** (the rest of the 164 Spine components in the bundle belong to notes/bosses). Scrolling uses the same new `Scrollable` system as `scene_10`, with no shell/variant split (everything lives in a single `scene_12` prefab).

```
scene_12 (SceneSubControl, DefaultEggControl, ScrollableGear, OffsetGroup)
├─ ScrollableGear (SceneScrollableControl[8], SceneChangeController ← attached with empty fields)
│  ├─ Near           Floor/Near                               ScrollLength 50,   SpeedFactor 0.6
│  ├─ Mid
│  │  ├─ Mid_building  Buildings biuld_1..6, Arknights (off) 100,               0.45
│  │  ├─ mid_far       mid_1..6, firework particles, Arknights fireworks (off) 87.5, 0.3
│  │  └─ far_building  s12_far_a/b/c                           102.08,            0.25
│  ├─ Far            s12_middle_rockery × 3                    40.68,             0.15
│  ├─ Far_mountain   s12_far_mountain_1/2/4                    105,               0.008
│  └─ Bg             Sky/gradient (static), clouds 1..3/pagoda/sun (each Scrollable, 0.001–0.05), Arknights_long
└─ s12_light (ParticleSystem)
```

Background Spine list (each uses **its own dedicated atlas**, unlike notes' shared atlas):

| `SkeletonData` | `scale` | Path |
| --- | --- | --- |
| `s12_bird_big` / `s12_bird_small` | 0.01 | `Mid/mid_far/mid_1·mid_4·mid_6 (1)` (birds) |
| `s12_middle_cat` | 0.01 | `mid_far/mid_6`, `Mid_building/biuld_5` (cats) |
| `s12_middle_a_teacup` | 0.01 | `Mid_building/biuld_2_s/windows_all` (teacup) |
| `s12_Arknights_hotpot` | 0.01 | `Mid_building/Arknights/s12_Arknights_gourd` (hotpot) |
| `s12_Arknights_fireworks` | 0.01 | `mid_far/s12_Arknights_spinefireworks` (6 fireworks) |
| `s12_Arknights_smalllong` | **0.005** | `Bg/Arknights_long` |
| `s12_Arknights_long` | 0.01 | (In bundle only, unused in scene) |

Most background Spines have an original `scale` of **0.01**, differing from notes/characters (`0.005`). Applying the existing skin injector's "half-coordinate → original scale × 2" rule as-is produces `0.02` here; first check whether importing these `.skel` files into Spine also halves coordinates.

### 5-1. Arknights Scene Easter Egg (`DefaultEggControl`)

`DefaultEggControl.m_SceneEggs` contains an entry with `m_Index = 4` (`SceneTag.Arknight`). Songs carrying this tag run `SceneEggAbstractController.NormalSceneEggHandler` → `GameSceneEgg.Toggle` as follows:

| Original (Disabled) | Swapped In (Enabled; disabled by default in prefab) |
| --- | --- |
| `Mid_building/biuld_2_s/windows_all` (incl. teacup Spine) | `Mid_building/Arknights` (hotpot, lanterns, curtains, wheat, animals) |
| | `mid_far/s12_Arknights_spinefireworks` (6 Spine fireworks) |
| | `Bg/Arknights_long/Spine GameObject (s12_Arknights_smalllong)` |
| | `mid_far/s12_fx_fireworks` (particle fireworks) |

The `m_Index = 3` (`Touhou`) entry has a null reference. Because custom songs are judged by the host song's tag, enabling or disabling the Arknights variant requires handling this toggle. Whether its song list matches the intro card check in [ARKNIGHTS_SCENE_INTRO.md](ARKNIGHTS_SCENE_INTRO.md) has not yet been verified.

### 5-2. Impact on Custom Paths

- **Sprite layers** (sky, mountains, buildings, rocks, clouds): handled via sprite swap (Option A) just like `scene_10`. The 3 clips in `scene_12` (`s12_lantern_light`, `s12_lantern_light1`, `s12_boss_fx`) also have zero sprite curves.
- **Spine props** (birds, cats, teacup, fireworks, hotpot): `SkeletonDataAsset` must be swapped at runtime like note skins. Because background Spines have no `SpineActionController` (only `AddtiveSkeletonAnimationController`), injection should run in `InitSceneObject` Postfix by finding `SkeletonAnimation` directly. Check in-game whether this happens before or after `AddtiveSkeletonAnimationController` registers into `SceneSubControl`'s pause list.
- `AddtiveSkeletonAnimationController` registers itself in `Init(SceneSubControl)` and grabs `SkeletonAnimation` in `Start`, without playing any named animation itself (ISIL). Whatever plays is the serialized default `_animationName` on each `SkeletonAnimation` (all `loop = 1`): `animation` for birds/teacup/hotpot/`smalllong`, `animation`/`animation2` for cats, `R`/`L`/`LRboom` for Arknights fireworks. **Replacement `.skel` files must keep these exact animation names** (skipping that prop if missing is safest, like note skins).

## 6. Note: Differences From Legacy Scenes (`scene_05`)

`scene_05` uses an older setup where layer parent `Animator`s loop `localPosition.x` from `0` to `−(repeat interval)` (e.g., floor 15.30 units / 3.017s, bg 6.66 units / 7s). Sprite replacement (Option A) still works identically, though repeat interval and speed are baked into clips so Option B tuning doesn't apply. `scene_10`'s newer `Scrollable` architecture makes a much better template for custom backgrounds.

## 7. Lobby (Song Select) Background Themes Are Separate

Menu background themes (`StageBackgroundDataManager`, `PnlStageBackground*`) use a different path: `LobbyBackgroundLoader.SwitchAndLoadBackground(bgId)` → `LoadBackground(StageBackgroundData)` → `OnLoadBgCompleted(showBg)` (localization, `SkeletonAnimation.ForceUpdate`, `AdaptScreen`). Swapping sprites inside `showBg` during `OnLoadBgCompleted` looks feasible by the same principle, though prefab structure was not inspected.

## 8. Remaining Checks (In-Game)

1. On a `scene_10` host song, replace `s10_bg` (static) and `s10_track` (Floor, scrolling) one at a time in `InitSceneObject` Postfix → verify seamless tiling, pause, Freeze Background setting, and persistence after restart.
2. Check logs to see which variant (`scene_10_miku` vs. `rin_len`) spawns on custom songs.
3. Verify whether `GameAudioVisualization` reacts to custom song audio.
4. Verify whether a `scene_10` loaded via mid-song scene transition (`0004yy`) is also updated by the same Postfix.
