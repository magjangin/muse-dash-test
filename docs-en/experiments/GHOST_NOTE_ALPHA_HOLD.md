[한국어](../../docs/experiments/GHOST_NOTE_ALPHA_HOLD.md) · [English](GHOST_NOTE_ALPHA_HOLD.md) · [日本語](../../docs-ja/experiments/GHOST_NOTE_ALPHA_HOLD.md) · [简体中文](../../docs-zh-CN/experiments/GHOST_NOTE_ALPHA_HOLD.md)

> This is a translation of the Korean document.

# 👻 Ghost Note Alpha Hold (Transparency Prevention & Tint Analysis)

> [!NOTE]
> Technical specification for solving the issue where ghost notes (`xx=17` in UID `zzxxyy`, `NoteType 4`) vanish near the judgment line—without breaking original animations—by **manipulating Spine animation timelines** rather than C# logic.

---

## 1. Overview & Solution Principle

By default, ghost notes gradually fade out as they approach the judgment line and disappear completely right before judgment.  
Originally we tried manipulating C# object schedulers or alpha properties, but investigation revealed that **the fading lives inside the Spine animation data itself rather than C# code**.

* **Spine Action Analysis**:
  Ghost notes only have 3 Spine actions:
  1. `in` → `in_nor_44`: the sole flight animation played over the 1.5s flight window (`dt=1.48s`) — the cause of alpha fade-out
  2. `note_out_g` → `out_g`: Great judgment animation
  3. `note_out_p` → `out_p`: Perfect judgment animation

* **Solution Principle**:
  Inside the `SpineActionController.PlayByKey` (Postfix) hook, immediately after the `in` animation starts, iterate over `ColorTimeline` / `TwoColorTimeline` on `in_nor_44` and **rewrite only the Alpha keyframes to `1.0`**.
  Translation, scale, and rotation timelines remain untouched, preserving the original entrance motion and movement path.

---

## 2. Measured Fade Data & Caching Strategy

### ⏱️ Measured Fade Timeline
A one-off dump of the 8 color timelines inside `in_nor_44` (2.1s duration) showed:
* Every color timeline has 3 keyframes (`t=0s`, `t=0.3s`, `t=end`).
* Alpha holds at `0.796` (= `203/255`, ghost note's original translucency) until `0.3s`, then linearly drops to `0`.
* **Exact fade-out timestamps (`a=0`) per part**:
  * Hands: `0.733s`
  * Mouth: `0.933s`
  * Eyebrows: `1.100s`
  * Body / Eyes: `1.267s`
* Because they hit 0 well before arrival (`dt=1.48s`), visibility ends before reaching the judgment line.

### 🔑 Cache Key Strategy (`AnimCacheKey(IntPtr DataPtr, string AnimName)`)
Because `SkeletonData` is shared by all notes referencing the same asset, alpha modification is performed only once per combination to avoid redundant work:
* **Important**: The cache key is not just the animation name string, but the **`AnimCacheKey` value struct (`IntPtr DataPtr`, `string AnimName`)**—zero-allocation lookup with no per-frame string construction.
* Ground ghosts (`071701_road_nor_1`) and air ghosts (`071704_air_nor_1`) use distinct prefabs/skeletons with different `SkeletonData` pointers, so even though both share the internal animation name `in_nor_44`, they do not collide and both are processed properly.

---

## 3. Ghost Note Palette & Tint Analysis

### 🎨 Original Palette Structure
Ghost note slot colors and attachment tints are all default `(1,1,1,1)`. Thus `#FFFFFF` in color timelines exposes the raw texture colors directly, whose measured palette consists of 3 colors:
1. `#FF3EB9` (Body / hand fill)
2. `#A1099F` (Outlines & eyebrows)
3. `#FEE09C` (Eyes / mouth)

### 🌈 Achievable Tint Range (RGB Multiplication)
You can customize ghost note hues by modifying RGB keys in timelines, but **because tinting multiplies against the texture, it cannot exceed the texture's original channel values**:

| Part | Original Color | Max R | Max G | Max B | Achievable Hue Range |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Body / Hands** | `#FF3EB9` | 100% | 24% | 73% | Red ↔ Magenta ↔ Purple ↔ Indigo |
| **Eyes / Mouth** | `#FEE09C` | 100% | 88% | 61% | Yellow ↔ Orange ↔ Green ↔ Mint |
| **Eyebrows** | `#A1099F` | 63% | 3.5% | 62% | Very narrow purple range |

> [!WARNING]
> Because the body's Green (G) cap is extremely low (`24%`), green or yellow ghost notes look unnatural (purple body with green eyes/mouth). Colors brighter than the original, pure white, or pastel tones are also impossible via tint multiplication and require texture replacement through `CustomSkinInjector`.

> [!TIP]
> For **tint feasibility and measurements across all note types** (gears, sandbags, holds, small/big notes, etc.), see **[🎨 NOTE_COLOR_TINTING.md](./NOTE_COLOR_TINTING.md)**.

---

## 4. Toggle Configuration System (Config & Manifest)

Ghost note visibility supports both global and per-song settings:

1. **Official songs**: `공식곡에서도 고스트 노트 보이기=true/false` in `config.txt` (legacy key `고스트노트보이기` also supported)
2. **Custom songs**: `ghostnote=true/false` in `hwa info.txt` (`ShowGhostNotes` property)
3. **State Restoration**:
   Because `SkeletonData` remains shared in memory across the process lifecycle, after fixing alpha to opaque, playing a song where the feature is disabled requires **restoring the backed-up original alpha values** (otherwise ghost notes stay visible even on songs where it's turned off).

---

## 5. Four Verified Dead Ends

Recorded so we don't repeat fruitless experiments:

1. **Hooking C# disappear methods** (`SetAlpha`, `SpineActionController.OnNoteDisappear`, `BaseEnemyObjectController.NoteDisappearLogic`)
   * ❌ None of these C# methods are **ever called once** for ghost notes.
2. **Swapping to `standby` animation**
   * ❌ `in_nor_44` also contains flight translation transforms, so swapping to `standby` freezes the note in the middle of the screen.
3. **Modifying BMS injection / ZZ restore layers**
   * ❌ Neither `NoteConfigData` nor `MusicData` has any alpha/opacity fields, so control at data injection time is impossible.
4. **Unspecified `Il2CppInterop` overload signatures**
   * ❌ Patching `OnNoteDisappear` / `NoteDisappearLogic` without specifying argument types triggers `AmbiguousMatchException`, silently dropping the entire patch class.

---

## 6. Resolved Issue: "Ghost Visibility Disengages on Its Own" (as of 2026-10-17)

**Symptom**: Even with alpha hold enabled, ghost notes turned translucent/invisible again after re-entering a scene or retrying.

**Cause (confirmed by fixing the hypothesis)**: Both caches (`originalAlphas`, `opaqueAnimations`) used `{skeleton name}|{animation name}` keys and were never cleared. When `SkeletonData` was recreated on scene re-entry, its alpha reset to the original fade, yet the cache remembered "already patched opaque" and returned early without reapplying.

> [!NOTE]
> There is no recorded observation of `[GhostNote.Probe]`'s `★불일치★` log; we accepted the hypothesis after the user confirmed the symptom vanished following the fix. If it ever recurs, this wasn't the sole cause.

**Fix** (`7f71db0` → v0.17.7 zero-alloc & lifecycle hardening):
* Switched cache keys to the `AnimCacheKey(IntPtr DataPtr, string AnimName)` struct so newly allocated `SkeletonData` instances are always treated as fresh entries and re-patched (`PruneUnloadedAssets` also cleans up unloaded `SkeletonDataAsset` entries).
* Calls `ResetCache()` on `PnlBattle.GameStart` (`PnlBattleGameStartPatch`) and scene transitions to clear `opaqueAnimations` and song visibility caches (while preserving `originalAlphas`—the original alpha backup for process-shared `SkeletonData`—for `GameRestart` and restoring disabled songs; hardened in v0.17.2).
* Removed temporary diagnostics (`ProbeCachedState` / `ReadMinAlpha` / `ScanAlpha` / `RecordProbePointer`). If the same issue ever returns, suspect the §2 cache key strategy first.
