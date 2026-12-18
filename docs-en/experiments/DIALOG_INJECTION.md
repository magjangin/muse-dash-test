[한국어](../../docs/experiments/DIALOG_INJECTION.md) · [English](DIALOG_INJECTION.md) · [日本語](../../docs-ja/experiments/DIALOG_INJECTION.md) · [简体中文](../../docs-zh-CN/experiments/DIALOG_INJECTION.md)

> This is a translation of the Korean document.

# Custom Dialog Injection — Shelved Design

> **Status: Shelved.** We built and verified a working prototype, then removed it from the main codebase after deciding it is not a feature to ship right now. This document preserves the findings so future reintroduction **does not have to reverse-engineer everything from scratch**.

## How to Restore the Code

The full prototype is preserved in commit `0220555`. Originally on branch `backup/local-main-20260809`, that branch was merged into `main` history (`d0652a4`, no tree change), so you can extract it straight from `main` without needing the branch:

```bash
git show 0220555 --stat
```

```bash
git checkout 0220555 -- "muse dash test/Patches/Media/HwaDialogFile.cs" "muse dash test/Patches/Chart/DialogInjectPatch.cs" "muse dash test/Patches/Chart/DBStageInfoDialogClearPatch.cs"
```

Before restoring, read **[Must Fix Before Reintroducing](#must-fix-before-reintroducing)** below—it contains one known parsing bug.

---

## 1. Problem Statement

Custom chart injection replaces **only notes**. As a result, dialog data from the host song remains, displaying irrelevant lines during play.

Two things are needed:

1. **Clear the host song's dialog** when playing a custom chart
2. **Inject dialog from `dialog.txt`** if present in the song folder

---

## 2. Game-Side Data Model (Verified)

> References to `../../Decompiled/...` in this section are **local-only**. `Decompiled/` is gitignored and not in the repository—it holds decompiled Il2CppInterop proxy assemblies. Dump locally if needed; the notes below are self-contained by type and member names.

Dialogs live in two dictionaries on `DBStageInfo`:

| Member | Type | Role |
|---|---|---|
| `sceneDialogEvents` | `Dictionary<string, List<GameDialogArgs>>` | Raw **per-language** dialog entries. Keys are `"English"`, `"Korean"`, etc. |
| `sceneDialogDictionary` | `Dictionary<Decimal, List<GameDialogArgs>>` | **Per-timestamp** dialogs. Actually queried by tick triggers |

Both are auto-properties—`<sceneDialogEvents>k__BackingField` / `<sceneDialogDictionary>k__BackingField` exist on `DBStageInfo.cs`. **Writing directly to the backing field is identical to calling the property setter; no extra logic is skipped.** (The setter is `protected`, so using the backing field is simpler.)

### `GameDialogArgs` Fields

Because this is an IL2CPP struct, interop generates `sealed class GameDialogArgs : ValueType`, which **is copied by value the moment it is added to a `List`**. Fill every field before calling `Add`:

| Field | Notes |
|---|---|
| `index` | Prototype set all to `0` and worked fine; whether the game uses it for sorting/ID is unconfirmed |
| `time` | `Decimal`. Must match the key in the per-timestamp dictionary |
| `dialogType` | Selects speech bubble sprite |
| `dialogIndex` | Speech bubble position (top / bottom) |
| `dialogState` | `None` / `Show` / `Hide` — `DialogState.cs` |
| `text`, `speed`, `fontSize`, `textColor`, `bgColor`, `dialogSize`, `alignment` | Display properties |

### Do Not Hardcode Type/Direction Constants

`GameDialogArgs` **exposes static constants directly**:

- `DIALOG_TYPE_ROLE`, `DIALOG_TYPE_BOSS`, `DIALOG_TYPE_UI`
- `DIALOG_UP`, `DIALOG_DOWN`

The prototype hardcoded measured values `0`/`1`/`2` in `DialogTypeCodes` / `DialogDirCodes`. **When reintroducing, read the game's constants at runtime** so they survive game version updates.

### Measured Style Values (Official Song `how_to_make_otoge_kyoku`)

| Property | Value |
|---|---|
| Text color | White |
| Alignment | `Center` |
| Display speed | `1.0` |
| Default box size | `300x150` |
| UI **bottom** bubble only | Width `400` |
| Game clamp range | `150x100` – `1200x200` (`DialogSubControl`) |
| `bgColor` | `(0, 0, 0, 0.498)` — **not reflected on screen.** Speech bubbles render from prefab sprites (`TalkBaseImg`: roleLT/roleLB, bossRT/bossRB, asideUp/asideDown) |

Like vanilla, opening a speech bubble requires **two entries at the same timestamp: `Show` + `None`**.

---

## 3. Hook Points & Order (Critical)

| Target | Timing | Action |
|---|---|---|
| `DBStageInfo.SetDialogArgs` | **Postfix** | Remove host song dialog |
| `DBStageInfo.DialogDataToDic` | **Postfix** | Same (covers alternate rebuild paths) |
| `GameMusicScene.InitTimer(Decimal)` | **Prefix** | Inject `dialog.txt` dialog |

### Must Inject **Immediately Before** `InitTimer`

When `InitTimer` builds the tick timeline, it registers triggers **only for dialog timestamps already present at that moment**. Populating the dictionary afterward never fires `DialogEventTrigger` (verified in-game).

One corollary of this is noted in [Open Questions](#5-open-questions-verify-on-reintroduction) (B) below.

### Why Replace With a New Dictionary Instead of `Clear()`

The original dictionary passed into `SetDialogArgs` may be cached or shared elsewhere. Calling `Clear()` risks **affecting official song plays**. Replacing with a fresh empty dictionary keeps the original object intact so official data repopulates cleanly on the next song load.

### Patch Signature Caution

`InitTimer` must explicitly specify parameter types:

```csharp
[HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), "InitTimer", new Type[] { typeof(Il2CppSystem.Decimal) })]
```

Methods with the same name also exist on `GameMusic.InitTimer(Decimal)` and `MainManager.InitTimer()`. `SetDialogArgs` and `DialogDataToDic` have no overloads, so string names alone are unambiguous.

---

## 4. `dialog.txt` Format

Slash-delimited; trailing columns are optional:

```text
// time / type / direction / state / font / box_size / text
5초    / ui   / 아래 / 활성화   / 30 / 400x150 / 첫 줄입니다
7.25초 /      /      /          /    /         / 두 번째 줄
9초    /      /      / 비활성화 /
```

- **Leaving type/direction/font/box_size blank inherits the previous line's values**, so writing just two columns like `5초 / Hello` works.
- **Leaving state blank** opens the bubble if currently closed, or replaces its text if already open.
- **The last column is always treated as text.** Therefore, when setting only the state with no text, **add a trailing slash** to create an empty text column (like the `9초` line above). Omitting it prints the state keyword as dialog text — see [Bug Below](#must-fix-before-reintroducing).
- To use slashes inside text, fill all 6 preceding columns (leaving them blank with slashes is fine); everything from column 7 onward is taken verbatim as text, slashes included.
- `\n` inside text becomes a line break.
- Blank lines and lines starting with `//` or `#` are ignored.
- **Save the file as UTF-8.** The parser uses `File.ReadAllLines`, so CP949 (ANSI) Hangul silently turns into mojibake.

### Accepted Keywords

| Column | Values |
|---|---|
| Type | `ui`·`방백` / `boss`·`보스` / `role`·`캐릭터`·`주인공` |
| Direction | `위`·`up`·`위쪽` / `아래`·`down`·`아래쪽` |
| State | `활성화`·`show`·`열기`·`표시` / `비활성화`·`hide`·`숨김`·`닫기` / `유지`·`갱신`·`update`·`none` (or blank) |
| Box Size | `400x150` or width only `400` |

### Timestamp Precision

Because the game's timestamp dictionary keys use 2 decimal places, the parser must round to 2 decimal places to match ticks accurately.

Note that the prototype used `Math.Round(double, 2, AwayFromZero)`, where binary floating-point error turns `0.145 → 0.14`. To preserve exact 2-decimal semantics, **parse directly as `decimal`**.

---

## Must Fix Before Reintroducing

### Parsing Bug Printing State Keywords as Dialog Text

The prototype parser **always treats the last column as text**. Writing only 4 columns like `9초 / / / 비활성화` shifts the state column (index 3) out of bounds into blank, resulting in:

- State → inherits blank → slot is open, so `Update`
- Text → `"비활성화"`

In short, **instead of closing the bubble, a bubble literally saying `"비활성화"` appears.** `5초 / hide` hits the exact same bug.

Actual behavior in table form:

| Input | Columns | State Column | Text | Result |
|---|---|---|---|---|
| `9초 / / / 비활성화` | 4 | (inherits blank) | `비활성화` | ❌ Prints as text |
| `9초 / / / 비활성화 /` | 5 | `비활성화` | (blank) | ✅ Closes properly |

The culprit is `lastMiddle = columns.Length - 2` in `HwaDialogFile.Column()`. Section 4 above already documents the working syntax (extra trailing `/`), and when reintroducing, **add a guard warning if the text matches a state keyword verbatim while the state column is blank** so nobody falls into this trap again.

---

## 5. Open Questions (Verify on Reintroduction)

### (A) Aligning `delay` with Dialog Timestamps

Vanilla has `GameDialogArgs.FixDialogDelay(argsDic, Decimal delay)`—meaning **the schema itself expects dialog timestamps to be delay-adjusted**.

In the current build it shows `CallerCount(0)` and appears uncalled, which is why the prototype using raw seconds from `dialog.txt` worked fine.

**However, this mod directly overrides `DBStageInfo.delay` on virtual songs** (`Patches/Diagnostics/OffsetHookPatches.cs`). If the note timeline consumes `delay` while dialogs do not, notes shift while dialogs don't, **desyncing by exactly `delay`**.

> How to check: set manifest `delay` to ~2s and run an A/B test to see if notes and dialogs shift together.

### (B) Calling `SetDialogArgs` Again After Injection Permanently Wipes Dialogs

The vanilla signature is `SetDialogArgs(dialogArgs, bool isRefresh)`, so **a refresh path exists**.

Order is `Clear (Postfix)` → `Inject (InitTimer Prefix)`; if `SetDialogArgs` runs again after `InitTimer`, the clearing patch wipes injected dialogs—and per §3 (triggers aren't registered after `InitTimer`), **re-injecting afterward cannot revive them**.

> Mitigation: track an injected flag and log a warning if the clearing patch runs afterward so failures aren't silent.

### (C) Language Keys Share the Same `List` Instance

The prototype inserted **the exact same `List` object** under all 5 language keys (`English`, `ChineseS`, `ChineseT`, `Japanese`, `Korean`). The goal was showing the same dialog regardless of language, yet if the game runs `GameDialogArgs.Format` again it mutates the same list 5 times. Creating a separate list per language is trivial and safe.

---

## 6. Clarifying High-Level vs. Low-Level Hooks

There is **no separate "low-level answer"** for this feature, because a high-level Harmony patch **is already a native detour**:

Evidence (from installed binaries, MelonLoader 0.7.3):

| Inspected Binary | Findings |
|---|---|
| `Il2CppInterop.HarmonySupport.dll` | `Il2CppDetourMethodPatcher`, `nativeDetour` |
| `MelonLoader.dll` | `il2CppDetourMethodPatcher`, `NativeDetour`, `NativeHookAttach`, `NativeHookDetach`, `NativeUtils` |

Furthermore, the **original C++ method pointer that the detour patches is exposed directly in the interop assembly** (`DBStageInfo.cs`):

```text
NativeMethodInfoPtr_SetDialogArgs_Public_Void_Dictionary_2_String_List_1_GameDialogArgs_Boolean_0
```

`[HarmonyPatch(typeof(DBStageInfo), "SetDialogArgs")]` → HarmonySupport reads that `IntPtr` → installs a native detour. Hand-writing `MelonUtils.NativeHookAttach` hits **the exact same address**, with only downsides: manual marshaling of the hidden trailing `MethodInfo*`, manual GC handle lifetime management, and losing Harmony's per-patch exception isolation.

### When Manual Low-Level Hooks Are Actually Needed

1. Targets with no interop proxy — AOT-inlined with no standalone native function (`CallerCount(0)`), obfuscated, or uninstantiated generic specializations
2. **Non-managed** exports such as `il2cpp_*` runtime functions
3. Signatures Harmony cannot marshal (`byref struct`, non-standard calling conventions)

None of the dialog hook targets fall into these three: `GameMusicScene.InitTimer` is `CallerCount(2)`, and `SetDialogArgs` / `DialogDataToDic` both have intact proxies and method pointers.

### Things Often Mistaken for "Low-Level"

- **Writing `_sceneDialogEvents_k__BackingField` directly** — that's a field write, **not interception**. It bypasses a property, not the runtime.
- **Using `Il2CppSystem.*` types** — those are ordinary interop types.

---

## Related Documents

- [CUSTOM_CHART_GUIDE.md](../guides/CUSTOM_CHART_GUIDE.md) — Custom chart folder layout & resource specs
- [MOD_SYSTEM_BLUEPRINT.md](../architecture/MOD_SYSTEM_BLUEPRINT.md) — Full list of hook points
- [BMS_PARSING.md](../guides/BMS_PARSING.md) — Note timing reference (same clock as dialog timestamps)
