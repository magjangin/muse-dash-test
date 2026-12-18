[한국어](../../docs/getting-started/ANALOGIES.md) · [English](ANALOGIES.md) · [日本語](../../docs-ja/getting-started/ANALOGIES.md) · [简体中文](../../docs-zh-CN/getting-started/ANALOGIES.md)

> This is a translation of the Korean document.

# 🧩 Understanding the Mod Architecture by Analogy (Concepts by Analogy)

This document explains the mod's core concepts through **analogies**. After each analogy, we also list its **actual meaning** and **related files/docs** so that anyone reading the code for the first time can quickly grasp *why* it was written this way.

> Analogies are strictly an aid to understanding. We chose universal analogies that work across cultures; always judge exact behavior by the "Actual meaning" section and the code itself.

Related technical docs: [Code Reference](../architecture/CODE_REFERENCE.md) · [Modding Guide](MODDING.md) · [Cast / Custom Tag Guide](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)

---

## 1. Data Structures

### 1.1 Chart Data ➡️ "One Long Conveyor Belt" 🎢
> **Analogy**: A Muse Dash chart does not store ground notes, air notes, obstacles, and boss signals in separate bins by type. All notes and boss appearance signals sit mixed together in chronological order on **one long conveyor belt**, and as the music plays, the game pulls them off the belt in order and puts them on screen.

**Actual meaning**: `MusicData` is not a set of collections separated by type, but a single timeline where all notes are mixed into one list in `tick` order. Therefore, when adding or modifying notes, you work by "where on the belt (`tick`)" rather than "which basket."

Key fields used for decisions: `noteData.type`, `pathway`, `uid`, `prefab_name`, `key_audio`, `configData.length`, `tick`/`dt`/`showTick`.

→ [Note Experiments](../experiments/NOTE_EXPERIMENTS.md), [Modding Guide §1](MODDING.md)

### 1.2 List Updates ➡️ "Keep the Room, Replace Only the Furniture" 🛋️
> **Analogy**: When you want to change the furniture inside a room (a reference address held by the engine), if you demolish the entire room and move to a new room (a new `List` object), other managers keep staring at the old room and lose their way. Keeping the room's frame intact and **emptying and refilling only the furniture inside** is much safer.

**Actual meaning**: Rather than replacing a `List` with a new object, we use **in-place updates** that preserve the existing `List`'s memory address, call `Clear()`, and refill it with new items. That way, every component holding a reference to that `List` sees the updated contents directly.

→ `DBStageInfoPatch.ApplyExperimentChart()` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

### 1.3 Slot `[0]` ➡️ "The Untouchable Anchor Point" 🧱
> **Analogy**: Just as pulling out the very first domino in a line (slot `[0]`) can collapse the whole row, breaking note 0 can stop notes from spawning at all or freeze judgment.

**Actual meaning**: Because the game uses note `[0]` as an anchor point, this mod's standard rule is to leave `[0]` untouched and populate experimental notes starting from slot `[1]`.

→ [Note Experiments](../experiments/NOTE_EXPERIMENTS.md)

---

## 2. Object Injection (Wrappers & Cloning)

### 2.1 Universal Wrapper ➡️ "Interpreter" 🗣️
> **Analogy**: If you manually decode manuals written in an unfamiliar language (IL2CPP Interop objects) every time, every game update changes the wording and forces you to re-analyze everything. So we placed an **interpreter (`Il2CppWrapperBase`)** in between. The modder asks in a familiar language (strongly typed C# properties), and the interpreter fetches or sets the Interop object's field/property values on their behalf.

**Actual meaning**: The wrapper layer reads and writes Interop object fields via reflection. Even if the game developer prefixes variable names with `m_` or compiles them into backing fields (`_k__BackingField`), `ModReflection` finds them case-insensitively, preventing lookup failures.

→ `Il2CppWrapperBase.cs`, `ModReflection.cs`, `MusicInfoWrapper.cs`, `AlbumsInfoWrapper.cs`

### 2.2 Shallow Clone ➡️ "Copy What Works, Then Swap the Nameplate" 🍳
> **Analogy**: If you build a kitchen from scratch (`new` empty object) to serve a new dish (custom song), a minor spec mismatch can make the whole thing collapse (crash). It is safer to copy the kitchen next door that already runs smoothly (original song object) via `MemberwiseClone()`, and just change the text on the menu board (title, difficulty).

**Actual meaning**: `InjectVirtualSong` shallow-copies an original song to preserve its internal structure, then uses wrappers to overwrite only metadata such as song identifiers (`1999-1`, `1999-2`, …) and titles. If a song isn't found, it falls back to cloning the default song (`0-0`), and if cloning the virtual album (`1999-0`) fails, it constructs a fallback temporary object (`new AlbumsInfo()`) to prevent crashes.

→ `CustomTagRegistrySupport.InjectVirtualSong`

### 2.3 Purchase Info Cleanup ➡️ "Peeling Off the Copied Price Tag" 🏷️
> **Analogy**: When you copy the kitchen next door wholesale, the "Paid (DLC purchase required)" price tag attached to the original gets copied along too. If you don't peel it off, the user gets a purchase popup—so right after cloning, we peel off that price tag to make it free to use.

**Actual meaning**: `CleanPurchaseProperties` clears only purchase-related properties brought along on the clone, such as `needPurchase` and `pay_ids` (in game version 6.7.0, these properties exist only on albums). It does not affect originals or official store records.

→ `CustomTagRegistrySupport.CleanPurchaseProperties`

---

## 3. Stability

### 3.1 Patch Health Check ➡️ "Inspection Sensor That Runs Every Startup" 🚪
> **Analogy**: When the game receives a major update, an existing doorknob (`InitAlbumTagInfo` method) can change shape or move somewhere else. If the mod blindly tries to open the door and the doorknob snaps (patch error), the whole mod halts. So we place an **inspection sensor (`PatchHealthCheck`)** that checks whether the doorknob is intact when the mod turns on.

**Actual meaning**: At mod load time, it self-diagnoses whether target hook methods have disappeared. If a target cannot be found, it dumps a list of methods starting with `Init` on `MusicTagManager` to `hwa/tag_manager_dump.txt` so the modder can locate the renamed method and fix it right away.

→ `PatchHealthCheck.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

---

## 4. In-Game Presentation

### 4.1 ALL PERFECT Banner ➡️ "Turn Off the Old Sign and Hang a New One" 💡
> **Analogy**: When a song finishes, we turn off all 11 individual letter tiles of the default `FULL COMBO!` sign and hang our pre-built `ALL PERFECT!` sign in its place.

**Actual meaning**: During play, we intercept judgment records (`TaskStageTarget.AddScore`) to cache `TaskStageTarget` and the game font (`LuckiestGuy-Regular`). The moment the result screen appears (`OnShowVictory`), we check whether Great == 0, Miss == 0, Cool == 0, Full Combo, and actual accuracy == 100%; if all conditions are met, we deactivate the default `FULL COMBO` images and display a solid gold `ALL PERFECT !` banner with outline and shadow effects. If not met, the vanilla banner is left untouched.

→ `AllPerfectJudgePatch.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

### 4.2 Custom BGA ➡️ "A Screen Fixed in Front of the Camera Lens" 📽️
> **Analogy**: It is like mounting a screen (`VideoBackgroundQuad`) directly in front of the camera lens. Even if the camera moves, the video fills the entire screen on that surface, and notes pass in front of the screen.

**Actual meaning**: A Quad projected by `VideoPlayer` is placed in front of the camera with a low sorting order so it renders behind the notes as background video.

→ `HwaBattleMediaController.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

---

## Appendix: Analogy ↔ Actual Term Quick Table

| Analogy | Actual Target |
| --- | --- |
| Long conveyor belt | `MusicData` single timeline |
| Keep the room, replace only the furniture | In-place `List` update (`Clear` then refill) |
| Untouchable anchor point | Preserving note slot `[0]` |
| Interpreter | `Il2CppWrapperBase` / `ModReflection` |
| Copy what works + swap nameplate | `MemberwiseClone()` + metadata overwrite |
| Peel off copied price tag | `CleanPurchaseProperties` |
| Inspection sensor | `PatchHealthCheck` |
| Sign swap | `VictoryBannerPatch` ALL PERFECT banner |
| Screen in front of lens | `HwaBattleMediaController` custom BGA |
