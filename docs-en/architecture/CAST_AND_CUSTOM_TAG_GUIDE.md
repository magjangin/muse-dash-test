[한국어](../../docs/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) · [English](CAST_AND_CUSTOM_TAG_GUIDE.md) · [日本語](../../docs-ja/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) · [简体中文](../../docs-zh-CN/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)

> This is a translation of the Korean document.

# 🎵 Cast Abstraction & Dynamic Custom Tag Injection Guide

This document explains the Muse Dash mod's **Universal Wrapper Pattern** and the architecture built on it for **dynamically injecting the custom tag (Experiment Mod) and virtual songs/album**.

> If you want the big picture through analogies first → [Understanding the Mod Architecture by Analogy](../getting-started/ANALOGIES.md)

---

## 🏗️ 1. Data Flow at a Glance (Master Architecture)

Separating the patch layer from business logic minimizes code edits when the game updates.

```mermaid
graph TD
    A[MusicTagManager.InitAlbumTagInfo] -->|Single-line Harmony Postfix delegation| B(CustomTagRegistry.RegisterAll)
    B -->|1. Dynamic virtual song creation| C[InjectVirtualSong]
    C -->|Shallow-clone original & inject strongly typed MusicInfoWrapper props| E[GlobalDataBase.dbMusicTag]
    B -->|2. Dynamic virtual album creation| D[Clone ConfigManager & inject AlbumsInfoWrapper]
    D -->|Create safety fallback & bind data| F[GlobalDataBase.dbMusicTag]
    G[PnlMusicOverride / PnlStagePatch UI patches] -->|3. Mutate UI text of selected song| H[Search target Transform]
    H -->|Pinpoint only matching objects| I[ModReflection cache binding]
```

---

## 💎 2. Wrappers & Shallow Cloning

> For analogies of the concepts in this section → [Interpreter](../getting-started/ANALOGIES.md#21-universal-wrapper--interpreter-) · [Copy What Works](../getting-started/ANALOGIES.md#22-shallow-clone--copy-what-works-then-swap-the-nameplate-) · [Peel Off Price Tag](../getting-started/ANALOGIES.md#23-purchase-info-cleanup--peeling-off-the-copied-price-tag-)

### 2.1 Universal Wrapper
If you bind directly to IL2CPP Interop objects, changing field layouts on every game update forces you to rewrite code repeatedly. Placing a wrapper layer (`Il2CppWrapperBase`) in between lets modders access strongly typed C# properties while the wrapper reads and writes Interop object fields/properties via reflection.

* **[Il2CppWrapperBase.cs](../../muse%20dash%20test/Patches/Common/Il2CppWrapperBase.cs)**: Base class for all wrappers, handling reflection lookups.
* **[ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)**: Field lookup module used by wrappers. Even if the developer (PeroPeroGames) prefixes variable names with `m_` or compiles them into backing fields (`_k__BackingField`), it finds them case-insensitively to prevent lookup errors.
* **[MusicInfoWrapper.cs](../../muse%20dash%20test/Patches/Common/MusicInfoWrapper.cs) & [AlbumsInfoWrapper.cs](../../muse%20dash%20test/Patches/Common/AlbumsInfoWrapper.cs)**: Dedicated wrappers for song info (`MusicInfo`) and album info (`AlbumsInfo`) respectively. Supports dynamic wrapping of `music` (asset identifier key) and `musicName` (UI-only property).
* **[LocalALBUMInfo Localization Interception (v0.9.2)]**: Hooks the game engine's `MusicInfo.GetLocal(int language)` and `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(int index)` calls to return a custom `LocalALBUMInfo(name, author)` when a virtual song is selected. This blocks the language pack path from reverting the song title to the original.
  > **Caution — Index lookups do not tell you "who the question is about."** `GetLocalAlbumInfoByIndex` receives only a row number (`BaseDataObject.listIndex`, `MusicInfoWrapper.listIndex`) rather than a song UID, and virtual songs share the same row number as their host or another album's song. Therefore, intercepting unconditionally **changes other songs' names into the custom song's name too** (measured on the song index screen). Currently, it answers only while `SelectedSongLocalizationScope` is open—the span drawing the single selected song (during `ChangeMusic`, prioritizing `DrawingUid` captured early in `SetAchievementPercent`). See the `CustomTagPatches.Album.cs` section in [CODE_REFERENCE.md](CODE_REFERENCE.md) for details.
  > **Caution — Manual overwriting has not been removed yet.** `ApplyTagTitleForMusicInfo` in the `PnlStage.RefreshDiffUI` Postfix still writes the label text directly (returning early on success). That means "native UI draws the custom song title on its own" is **not yet verified**. Even in measured logs (`26-8-6_22-43-5.log`), we observe a span during virtual song selection where the label briefly shows the original song title (`单向地铁 Feat.karin`) before the Postfix overwrites it. To remove the manual path, you must turn it off first and re-measure whether the label holds.

---

### 2.2 Thin Clone
Building a custom song object from scratch with `new` can crash due to minor internal structure mismatches. Instead, copying an already-working original song object via `MemberwiseClone()` and overwriting only metadata like identifier and title is safe.

* **`InjectVirtualSong`**: Shallow-copies the original song to preserve its internal structure, then uses `MusicInfoWrapper` to overwrite song identifiers (`1999-1`, `1999-2`, …) and title. Because the album itself has UID `1999-0`, song numbers start at 1 (`CustomContentIds.CreateVirtualSongUid`).
* **Fallback Guard**: If a song cannot find its original, it uses the default song (`0-0`) as the clone source. If album cloning fails, a fallback constructs a temporary object (`new AlbumsInfo()`) to prevent crashes.

---

### 2.3 Product Identifier Cleanup (`CleanPurchase`)
Cloning an original song also copies DLC purchase-related attributes from the original, which can trigger purchase popups for the user. Clearing these attributes immediately after cloning makes the virtual song usable for free.

* **Independence preserved**: `CleanPurchaseProperties` clears only `needPurchase`, `free`, `pay_ids`, and `dlc` inherited on the clone, so it never affects the official store or original purchase records.
* **Actual scope affected (Game 6.7.0)**: It looks up each name and silently skips missing ones. In 6.7.0, only albums (`AlbumsInfo`) have these members, so only `needPurchase`, `free`, and `pay_ids` actually change. Songs (`MusicInfo`/`MusicExInfo`) have none of them, and `dlc` exists nowhere (cross-checked against 2026-09-28 dump).

---

## 🏷️ 3. Dynamic Injection of Custom Tag & Virtual Songs/Album

[CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs) orchestrates the sequence for dynamically transplanting the custom category (Experiment Mod).

1. **Tag tab creation**:
   At the moment tag buttons are instantiated, the mod intervenes and registers a virtual tag with the spec below.
   ```csharp
   var info = new AlbumTagInfo
   {
       name = defaultName,          // English name "Experiment Mod" (multilingual table is in CreateTagLanguages)
       tagUid = "tag-muse-dash-test",
       iconName = "IconCustomAlbums" // Default icon dedicated to custom albums
   };
   ```
   Tab names are set per language (Korean `실험 모드`, English `Experiment Mod`, Japanese `実験モード`, Simplified/Traditional Chinese `实验模式`/`實驗模式`).
2. **UI icon forced override (`AlbumTagToggle_Init_Patch`)**:
   When the in-game tag tab list is drawn, the mod checks whether a tab button references the virtual tag UID (`tag-muse-dash-test`). If it matches, it decodes `<game_folder>/hwa tag image/tag_icon.png` into a `Texture2D` at runtime and overwrites the tab's icon image field. If that file doesn't exist, it first extracts the image embedded in the DLL to that path (`EmbeddedResource.EnsureExtracted`). Thus, replacing that file with another image makes the mod use your image.

---

## 🚨 4. Patch Health Check and Auto-Dump

> Analogy → [Inspection Sensor](../getting-started/ANALOGIES.md#31-patch-health-check--inspection-sensor-that-runs-every-startup-)

If a game update changes the signature or location of a hooked target method (`InitAlbumTagInfo`), patching fails and can halt the mod. To prevent this, target validity is self-diagnosed at mod load time.

* **Detection and auto-dump**: If `InitAlbumTagInfo` cannot be found, info on every method in `MusicTagManager` starting with `Init` is written to `hwa/tag_manager_dump.txt` (`PatchHealthCheck.DumpInitMethods`).
* **Recovery hint**: Modders can find the renamed method in this dump file and update the code immediately.

---

## 🛠️ 5. Developer Extension & Customization Guide

### 5.1 When You Want to Add New Virtual Songs
**No code changes are needed.** Virtual songs are created from the list of song folders in `hwa/`. `BuildAndInjectVirtualSongs` in [CustomTagRegistrySupport.cs](../../muse%20dash%20test/Patches/Menu/Tags/Support/CustomTagRegistrySupport.cs) injects one song for each UID returned by `HwaResourceManager.GetVirtualUids()` (`1999-1`, `1999-2`, … in sorted folder order). Simply add a song folder and restart the game to see it under the "Experiment Mod" tag tab. See [CUSTOM_CHART_GUIDE.md](../guides/CUSTOM_CHART_GUIDE.md) for folder layout and `info.txt` syntax.

Title, artist, level designer, and difficulties are read from `info.txt` in the song folder, or filled with `화영왕 <number>` and default difficulties if absent.

If you want to call the code directly, the function that creates one virtual song has the signature below. **The only call site is the single loop inside `BuildAndInjectVirtualSongs`, so do not add new calls with hardcoded UIDs**—doing so will collide with folder-order UIDs.

```csharp
internal static void InjectVirtualSong(
    MusicInfo originalInfo,   // Clone source (original song from info.txt, or 0-0 if not found)
    string uid,               // "1999-N"
    string name, string author, string levelDesigner,
    int diff1, int diff2, int diff3, int diff4, int diff5,
    List<string> musicList);  // Registered UIDs accumulate here
```

> **Cover, audio, and note JSON are not specified here.** Because a virtual song is a shallow clone of `originalInfo`, it inherits `cover`, `music`, and `noteJson` asset keys directly from the clone source and reuses existing assets. Actual audio, chart, and cover are swapped separately when starting or displaying the song (BMS via `DBStageInfo.SetRuntimeMusicData` Postfix, audio via BGM hot-swap, cover via UI patches). See [UID_INJECTION.md](../experiments/UID_INJECTION.md) for details.

Afterward, if you built with `build.bat`, confirm the DLL was actually copied into `<game>\Mods` ([CHECKLIST.md](../guides/CHECKLIST.md)). If you only added a song folder, no build is needed.
