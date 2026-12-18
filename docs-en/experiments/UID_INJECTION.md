[한국어](../../docs/experiments/UID_INJECTION.md) · [English](UID_INJECTION.md) · [日本語](../../docs-ja/experiments/UID_INJECTION.md) · [简体中文](../../docs-zh-CN/experiments/UID_INJECTION.md)

> This is a translation of the Korean document.

> [!NOTE]
> **This document consists of early exploration & design notes written when designing custom song UID registration.**
> Most items labeled "Proposed / Next Steps / To Verify" here have since been implemented.
> The actual current registration flow runs as `CustomTagRegistry` (virtual song/album injection) → `CustomPlaySession` (selection tracking) → `DBStageInfo.SetRuntimeMusicData` (chart injection).
> See [ARCHITECTURE.md](../architecture/ARCHITECTURE.md) and [CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) for the current architecture.

**Overview**
- Goal: Outline the procedure for registering custom song UIDs into the database at runtime and making them selectable in the UI.
- **About UID notation**: The text below frequently uses `1999-0` as an example song UID. Under current rules, `1999-0` is the UID of the **virtual album**, and virtual songs start at `1999-1` (`CustomContentIds.CreateVirtualSongUid`). Because these are early notes, the notation was kept—read song UID examples as `1999-1`.

**Prerequisites**
- Albums/tags must first be injected via files such as `CustomTagPatches.cs`. (Ref: [muse dash test/Patches/Menu/Tags/CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs))
- Il2Cpp types (`Il2CppAssets.Scripts.Database.MusicInfo`, `GlobalDataBase.dbMusic`, `GlobalDataBase.dbMusicTag`, etc.) must be accessible.

**Core Concepts Summary**
- Simply inserting into the DB does not automatically populate the UI's current selection (`selectedUid`).
- To appear in UI, you must insert the `MusicInfo` data into the DB, then refresh selection state on the panel (`PnlStage` or `PnlMusicTag`) or directly assign the `MusicInfo` instance on that panel.
- Merely swapping the displayed UID string from `0-0` to `1999-0` causes UI data mismatch: the list/selection UID looks like `1999-0`, while the resolved `MusicInfo` is still `0-0`/`Iyaiya`, pointing cover art, title, prep screen, and chart selection at different songs.
- Thus the goal is not "UID string spoofing" but "proper registration" so the game resolves `1999-0` as a real song.
- Based on C# patches and logs so far, building the DB registration route in the managed IL2CPP/Harmony layer beats native hooks. Because custom chart/note reconstruction in `DBStageInfo.SetRuntimeMusicData` already works in C#, the remaining core work is aligning the song metadata store with UI selection flow.

**Early Experiment Conclusions**
- Changing the returned UID in `DBMusicTag.GetShowStageUidByIndex` (`0-0 -> 1999-0`) helped verify call sites, yet did not change actual `MusicInfo` lookup results.
- Observing `DBMusicTag.GetMusicInfoFromShowMusicUids` showed `MusicInfo.cover`/`coverName` can be read/written to swap cover candidates, though this only decorates an existing `MusicInfo` rather than completing new UID registration.
- `PnlStage`/`PnlPreparation` text can be overwritten via UI-level patches, which is likewise display cosmetics rather than new-song registration.
- Current implementation registers virtual songs into `m_AllMusicInfo` and verifies that reverse lookup `GetMusicInfoFromAll("1999-0")` returns the `MusicInfo` with that exact UID.
- Remaining verification covers ensuring the entire pipeline—song selection, prep screen, battle entry, and save-pollution blocking—consistently sees the same UID.

**Procedure (Summary)**
1. Create `MusicInfo` instance and set fields
   - Populate `uid`, `name`, `author`, `music`, etc.
   - Safe starting point: clone an existing `MusicInfo` and edit `uid`, `name`, `cover`, `coverName`, `music`, `noteJson`, etc.
2. Insert into Global Music DB
   - Add to `GlobalDataBase.dbMusic` or the internal music collection used by the game.
   - Success criteria: querying `1999-0` returns the newly created `MusicInfo`.
3. Link Album / Tag
   - Add `"1999-0"` to `m_MusicUids`/`m_DisplayMusicUids`/`m_AlbumsInfos` on `GlobalDataBase.dbMusicTag`, `stageShowMusicList`, etc.
4. Trigger UI Selection
   - Option A: Invoke selection API (or simulated scroll/click) on `PnlMusicTag` to select the view item.
   - Option B: Set the internal `MusicInfo` field/property on the `PnlStage` instance via reflection and call `Refresh()`.

**Recommended Implementation (Sample, Condensed)**
- Proposed file location (at the time): `muse dash test/Patches/UI/CustomUidRegistrar.cs` — never actually created as a separate file; implemented instead in `Patches/Menu/Tags/CustomTagRegistry.cs`.

Conceptual sample code:
```csharp
// Example Il2Cpp type usage (adjust namespaces/methods to project)
var music = new Il2CppAssets.Scripts.Database.MusicInfo();
music.uid = "1999-0";
music.name = "Test Song";
music.author = "Author";
// Set other required fields

// 1) Add to internal DB list (e.g., locate internal List via reflection and call Add)
var dbMusic = Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusic;
// Verify the collection field name inside dbMusic, then Add/Insert
// e.g., dbMusic.m_MusicList.Add(music)  // (verify actual field name)

// 2) Link tag/album
var dbMusicTag = Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusicTag;
// Add "1999-0" to albumInfo.m_MusicUids or info.m_DisplayMusicUids, etc.

// 3) Force UI selection (e.g., assign directly to PnlStage)
var stage = UnityEngine.Object.FindObjectOfType<Il2CppAssets.Scripts.UI.Panels.PnlStage>();
if(stage != null) {
    // Find internal MusicInfo field/property via reflection and assign
    // Then call stage.Refresh() or related refresh
}
```

**Test Procedure**
- Build, run the game, and check `Latest.log` for:
  - `글로벌 데이터베이스에 커스텀 태그/앨범 데이터 등록 완료` (already exists)
  - `AddCustomAlbumTagsSort로 커스텀 태그 UID(...) 등록 완료`
  - `selectedUid=1999-0` or `uid=1999-0` in `PnlMusicTag`/`PnlStage` logs

**Caveats & Tips**
- In IL2CPP, instantiating Il2Cpp types with `new` or adding to internal collections can behave subtly differently, so combine reflection with cloning existing instances safely.
- UI updates must run on the main (Unity) thread; use coroutines or `UnityEngine.Object` APIs.
- Consult existing logs in `CustomTagPatches.cs`, `PnlMusicTagPatch.cs`, and `PnlStagePatchHelper.cs` to call registration/selection at the right moment (such as right after panel initialization).
- Keep UID spoofing patches only briefly for diagnostics and remove them in real implementations; changing UID without updating `MusicInfo` easily causes UI desync and prep-screen bugs.
- Re-evaluate native hooks only if loading completely new external covers/audio/prefabs demands it. First verify C# routes (`Addressables`/`AssetBundle`/`UnityWebRequest`) and reuse of existing asset keys.

**Next Steps**
- This section was originally a placeholder saying "we will implement it." The actual implementation went into `CustomTagRegistry` (+`Support/CustomTagRegistrySupport.cs`) without a separate `CustomUidRegistrar.cs` ([CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)).

**UID-Related Candidate Methods (Found in Codebase)**
- `Il2CppAssets.Scripts.Database.MusicInfo` accessors: `get_uid()` / `set_uid()` — read/write `MusicInfo`'s UID (verified via reflection dump during early survey; dump file is not kept in the repo).
- `GlobalDataBase.dbMusicTag.AddCustomAlbumTagsSort(int)` — registers custom tag UID in tag sort order (`muse dash test/Patches/Menu/Tags/CustomTagPatches.cs`).
- `GlobalDataBase.dbMusicTag.AddAlbumTagData(int, AlbumTagInfo)` — final registration of album/tag data into global DB (`muse dash test/Patches/Menu/Tags/CustomTagPatches.cs`).
- `CustomPlaySession.Current.LastKnownMusicUid` — single entry point for resolving the current song UID (session selection → `PnlStage` → last click). Direct inspection of `PnlStage` is handled by `PnlStagePatchHelper.FindSelectedMusicUidOnStage()` (`muse dash test/Core/CustomPlaySession.cs`, `muse dash test/Patches/Menu/Stage/PnlStagePatchHelper.TextDebug.cs`).
- `PnlStage` / `LongSongNameController` patches — handle `selectedUid` in UI or log forced overrides (`muse dash test/Patches/Menu/Stage/PnlStagePatch.cs`).
- `PnlMusicTagPatchLogger.ApplyCustomCellTitle()` — identifies cells by `cell.musicInfo.uid` and overrides titles; good example of cell-level UID inspection (`muse dash test/Patches/Menu/Music/PnlMusicTagPatch.cs`).
- `PnlMusicDiagnostics.ExtractMusicInfo(...)` — utility extracting `MusicInfo` from panel objects; useful for understanding UI→data flow (`muse dash test/Patches/Menu/Music/PnlMusicDiagnostics.Extraction.cs`).
- UID handling logic in `DBStageInfoExperimentChart` — examples creating/converting/assigning UIDs in the note/stage domain (`muse dash test/Patches/Chart/DBStageInfoExperimentChart.cs`).

These candidates are direct reference or call sites when creating, registering, and selecting `1999-0`—combine them with the steps above for implementation.
