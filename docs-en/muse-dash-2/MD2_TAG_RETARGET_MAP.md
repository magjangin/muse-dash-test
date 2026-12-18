[한국어](../../docs/muse-dash-2/MD2_TAG_RETARGET_MAP.md) · [English](MD2_TAG_RETARGET_MAP.md) · [日本語](../../docs-ja/muse-dash-2/MD2_TAG_RETARGET_MAP.md) · [简体中文](../../docs-zh-CN/muse-dash-2/MD2_TAG_RETARGET_MAP.md)

> This is a translation of the Korean document.

# 🗺️ Tag/Category System — Muse Dash 2 Retargeting Map

> **Purpose of this document**: When Muse Dash 2 releases, this comparison map lets us avoid **rewriting the tag/category part from scratch**—we only need to fill in the "MD2 Name" column in these tables using ILSpy.
> The tag system is bound to **the largest number of game types (~7) and members (~20)** in the mod, making it the hardest part. That is why we keep a dedicated map for it.

---

## 🧭 Big Picture First — The 4 "Missions" of the Tag System

```
 Game Boot
    │
    ▼
[Mission A] Create & register tag tab        ← Hook MusicTagManager.InitAlbumTagInfo
    │   Insert the "Experiment Mod" category into the game's tag list
    ▼
[Mission B] Plant virtual song/album in DB   ← Shallow-clone vanilla song/album (MemberwiseClone)
    │   Create 1999-1… songs and 1999-0 album and inject into global DB
    ▼
[Mission C] Bypass lookups to avoid crashes  ← Prefix hook DBConfigAlbums lookup methods
    │   Return our data when the game looks up 1999- UIDs so it doesn't crash with NullReference
    ▼
[Mission D] Overwrite tag icon image         ← Hook AlbumTagToggle
        Force-display our tag_icon.png on the tab
```

> **Core intuition**: A is "registration", B is "creating data", C is "supporting the game so it doesn't crash", and D is "putting on the outer appearance".
> In MD2, **A, C, and D will have changed hooks (method names) that must be found again**, while **B will have changed data types (field names) whose cells must be swapped**.

---

## ⚠️ Breakage Risk Traffic Lights (Where to Suspect First)

| Signal | Meaning | Covered in This Map |
|------|------|------------------------|
| 🔴 | **Changes the most.** Direct hit from UI layer + MD2 animated cover (Spine + 3D hybrid) redesign | `AlbumTagToggle`, `PnlMusicTag` (Mission D) |
| 🟡 | **Names change, structure stays similar.** Data DB layer | `GlobalDataBase.dbMusicTag`, `DBConfigAlbums`, `MusicInfo` (Missions B & C) |
| 🟢 | **Likely to carry over almost as-is.** Patterns/utilities | `Singleton<ConfigManager>`, `MemberwiseClone` approach |

---

## 📋 Mission A — Create & Register Tag Tab

**Files**: [CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs), [CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs)

| # | MD1 Game Type | MD1 Member (Method/Field) | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---------------|------------------------|------|----------------|------|--------------------------|
| A1 | `MusicTagManager` | `InitAlbumTagInfo()` | Hook (Postfix) | Tag registration entry point | 🟡 | |
| A2 | `MusicTagManager` | `InitDatas()` | Hook (Postfix) | `m_MaxAlbumUid` correction (prevents 1000-album lag) | 🟡 | |
| A3 | `GlobalDataBase` | `.dbMusicTag` | Field | Tag DB handle | 🟡 | |
| A4 | `dbMusicTag` | `AddAlbumTagData(int, AlbumTagInfo)` | Call | Final registration of tag data | 🟡 | |
| A5 | `dbMusicTag` | `AddCustomAlbumTagsSort(int)` | Call | Add tag to sort list | 🟡 | |
| A6 | `dbMusicTag` | `AllAlbumTagsSortContains(int)` | Call | Duplicate registration check | 🟡 | |
| A7 | `AlbumTagInfo` | `name`, `tagUid`, `iconName` | Field | Set basic tag info | 🟡 | |
| A8 | `AlbumTagInfo` | `InitCustomTagInfo(CustomTagInfo)` | Call | Inject localization/icon/song list | 🟡 | |
| A9 | `AlbumTagInfo` | `SetTagUids(List<string>)`, `m_MusicUids`, `m_DisplayMusicUids`, `m_AlbumsInfos` | Method/Field | Tag-to-song binding | 🟡 | |
| A10 | `DBConfigCustomTags.CustomTagInfo` | `tag_name` (Dict), `tag_picture`, `music_list` | Field | Localized names + icon path + song list | 🟡 | |
| A11 | `AlbumDisplayMusic` | Constructor (`AlbumsInfo`), `AddRangeMusicUid(List<string>)` | Type | Tag screen song scroll data | 🟡 | |

> **Localization note** ([Guide Phase 2 warning](MUSE_DASH_2_SPECULATIVE_GUIDE.md)): The dictionary keys in A10's `tag_name` (`Korean`, `English`, `Japanese`, `ChineseSimplified`, `ChineseTraditional`) must match MD2's language codes exactly, or the tab label will render as an empty string.

---

## 🔑 Key Deduction — How the "Tag Title" Appears on Screen

> The hardest part to understand in Mission A. Looking at the code, the title goes into **two places** (`AlbumTagInfo.name` and `CustomTagInfo.tag_name`), and the key question is **why both are needed**. This wasn't memorized—it was reached through the deduction below.

### Step 1 — Initial Wrong Assumption and Symptom

At first, you naturally assume this:
```csharp
var info = new AlbumTagInfo { name = "실험 모드" };   // ← Just hardcode the title, right?
```
**Result: The tab appears, but the label renders as an empty string (`""`).**
→ Fact realized from this: **The `name` string is not what the screen draws directly.** The game UI fetches the title from somewhere else.

### Step 2 — "Then Where Does the Real Title Come From?" (ILSpy Tracing)

Opening where the game's **vanilla tags** are defined (`DBConfigCustomTags`) in ILSpy shows that a vanilla tag title is not a single string, but:
```
CustomTagInfo.tag_name = Dictionary<LanguageCode, TranslatedName>
   { "Korean":"기본 곡", "English":"Default", "Japanese":"...", ... }
```
It is stored as a **per-language dictionary**. And the UI code that draws the label looks up `tag_name[current_system_language]` and prints it to the screen.

➡️ **Conclusion reached**: A tag title is *not* fixed at *save time*, but **\*translated to the current language and resolved at display time\***. Hardcoding a single string made the game treat it as "no language dictionary for this tag → blank."

### Step 3 — The Solution Built from This (Actual Code Flow)

Following this deduction, to make the title appear, we must **build a language dictionary and plug it into where the game looks it up**:

```
① CreateTagLanguages()  →  { Korean:"실험 모드", English:"Experiment Mod", Japanese:"実験モード", ChineseSimplified:"实验模式", ChineseTraditional:"實驗模式" }
                            (Matched identically to the language code keys used by the game ★)
                            out defaultName = "Experiment Mod" (English value)
        │
        ▼
② new AlbumTagInfo { name = defaultName }   ←  ⚠️ Fallback. Emergency string if dictionary lookup fails
        │
        ▼
③ new CustomTagInfo { tag_name = dictionary from ① }  ←  ★Source of the real title. Bundle of per-language translations
        │
        ▼
④ info.InitCustomTagInfo(customInfo)         ←  ★The decisive single line.
                                                 Wires the tag internally: "Fetch my title from this language dictionary"
        │
        ▼
⑤ AddAlbumTagData(TagUid, info)              ←  Register wired tag into global DB → UI queries ④'s dictionary when drawing
```

### Step 4 — Final Answer to "Why Both `name` and `tag_name` Exist"

| Field | Role | Who Reads It |
|------|------|-----------|
| `CustomTagInfo.tag_name` (Dictionary) | **Title actually shown on screen.** Translated to current language | UI label drawing code (normal path) |
| `AlbumTagInfo.name` (Single string) | **Fallback.** Used only if current language key is missing from dictionary | Emergency path on lookup failure |

➡️ That is, **`tag_name` is the main base, and `name` is the safety net.** Launching the game in Korean shows `tag_name["Korean"] = "실험 모드"`, and launching in a language we didn't populate (e.g., French) falls back to `name = "Experiment Mod"`.

### Step 5 — How to Back-Trace from Symptoms (Diagnostics Ready for MD2)

- **Tab appears, but label is blank (`""`)** → **The current game language key is missing** from the `tag_name` dictionary. (MD2 might have changed language codes from `Korean` → `ko`, etc. → Check the language manager's key format in ILSpy first)
- **The tab itself doesn't appear** → Not a title issue; ④ `InitCustomTagInfo` or ⑤ `AddAlbumTagData` failed (Mission A's hook didn't attach)

> **Meaning of this deduction when porting to MD2**: The title logic itself—the pattern "language dictionary + InitCustomTagInfo"—**will likely carry over as-is (🟡)**. In MD2, there are only two new things to check: **(a) language code key format** (`Korean` vs `ko` vs integer enum) and **(b) the method name corresponding to `InitCustomTagInfo`**. In short, the principle of "why the title shows up" is reused, and there are only two boxes to fill in.

---

## 📋 Mission B — Plant Virtual Songs/Album into the DB

**File**: [CustomTagRegistrySupport.cs](../../muse%20dash%20test/Patches/Menu/Tags/Support/CustomTagRegistrySupport.cs)

| # | MD1 Game Type | MD1 Member | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| B1 | `Singleton<ConfigManager>` | `.instance.GetConfigObject<DBConfigAlbums>()` | Pattern | Obtain album config object | 🟢 | |
| B2 | `DBConfigAlbums` | `.m_Items` (`List<AlbumsInfo>`) | Field | List to append virtual album to | 🟡 | |
| B3 | `DBConfigAlbums.AlbumsInfo` | `MemberwiseClone()` → `TryCast` | Method | **Shallow clone to prevent cover (Spine/3D) reference tangling** | 🟢 | |
| B4 | `AlbumsInfo` | `uid`, `title`, `tag`, `jsonName`, `prefabsName`, `m_AlbumExInfo` | Field (Wrapper) | Replace cloned metadata | 🟡 | |
| B5 | `MusicInfo` | `MemberwiseClone()` → `TryCast` | Method | Shallow clone of vanilla song | 🟢 | |
| B6 | `MusicInfo` | `uid`, `name`, `author`, `levelDesigner`, `difficulty1~5` | Field (Wrapper) | Virtual song metadata | 🟡 | |
| B7 | `MusicInfo` | `callBackDifficulty1~5` | Reflection | Difficulty callback values | 🟡 | |
| B8 | `MusicInfo` | `m_MaskValue` (`Dictionary<string, Object>`), `m_MusicExInfo` (→ `m_AlbumUidName`, `m_AlbumIndex`, `m_AlbumJsonName`) | Field/Reflection | Song↔album link. ⚠️ `MusicInfo.albumUidName`/`albumIndex`/`albumJsonIndex`/`albumJsonName` are **read-only computed properties** in 6.7.0, so `SetValue` in code silently fails. What actually produces the values is allocating a new dictionary right after `MemberwiseClone()` (blocking shared `m_MaskValue` pollution with the original) + `m_` fields on `MusicExInfo` + the C6/C7 getter hooks below | 🟡 | |
| B9 | `dbMusicTag` | `.m_AllMusicInfo` (`Dictionary<string,MusicInfo>`) | Field | **Where virtual songs are actually planted** | 🟡 | |
| B10 | `dbMusicTag` | `GetMusicInfoFromAll(string)` | Call | Post-injection verification + original song search | 🟡 | |
| B11 | (Product meta) | `needPurchase`, `free`, `pay_ids`, `dlc` | Reflection | Strip DLC identifiers **only on clones**. In 6.7.0, only `needPurchase`, `free`, `pay_ids` on `AlbumsInfo` actually exist (none on songs; `dlc` exists nowhere) | 🟡 | |

> **B11 boundary check mandatory** ([Guide Phase 2.1](MUSE_DASH_2_SPECULATIVE_GUIDE.md)): This cleanup function must be called **only on newly created custom objects**. It is not meant to touch originals, purchase states, or DLC ownership. Always re-verify call boundaries when porting to MD2.

---

## 📋 Mission C — Bypass Lookups to Avoid Crashes (★Safety Net Keeping the Game Alive)

**Files**: [CustomTagPatches.Album.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.Album.cs), [CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs)

| # | MD1 Game Type | MD1 Member | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| C1 | `DBConfigAlbums` | `GetAlbumInfoByMusicInfo(MusicInfo)` | Hook (Prefix) | `1999-` song → return custom album | 🟡 | |
| C2 | `DBConfigAlbums` | `GetAlbumsInfoByUid(string)` | Hook (Prefix) | `1999-0` → return custom album | 🟡 | |
| C3 | `DBConfigAlbums` | `GetAlbumIndexByUid(string)` | Hook (Prefix) | `1999-0` → return TagUid index | 🟡 | |
| C4 | `MusicTagManager` | `RefreshStageDisplayMusics(int)` | Hook (Prefix) | Block original execution on custom `tagIndex` (prevents NRE) | 🟡 | |
| C5 | `MusicInfo` | `GetLocal(int language)` | Hook (Prefix) | Return localized song title & artist (`LocalALBUMInfo`) for virtual songs | 🟡 | |
| C6 | `MusicInfo` | `albumUidName` getter | Hook (Prefix) | Reply `1999-0` as virtual song's album UID (blocks host value `music_package_0`) | 🟡 | |
| C7 | `MusicInfo` | `albumIndex` getter | Hook (Prefix) | Reply with tag index as virtual song's album index | 🟡 | |
| C8 | `DBConfigLocalALBUM` | `GetLocalAlbumInfoByIndex(int index)` | Hook (Prefix) | Among song name lookups arriving by **row number**, intercept only the "drawing the selected song itself" span | 🔴 | |
| C9 | `DBConfigLocalAlbums` | `GetLocalTitleByIndex(int index)` | Hook (Prefix) | Intercept album (pack) name lookups arriving by row number | 🟡 | |

> **Mission C's pattern matches "② Lookup/Return (Getter) Family" in the guide**. In MD2 as well, searching ILSpy for `Get...By...` and `Find...` keywords will surface the counterparts.
>
> **Why C8 is 🔴**: The localization DB queries songs not by UID, but via a two-layer lookup (select album table via `m_MusicExInfo.m_AlbumIndex` → query row number via `BaseDataObject.listIndex`). Because a virtual song inherits its host's row number or shares the same `listIndex` as another album's song, intercepting lookups that ask for **another song** (song list rendering) with the same number causes unrelated songs in the list to show the custom song's title (measured in MD1). Furthermore, `PnlStage.ChangeMusic` looks up the new song title first and only updates the session's selected song (`SelectedMusicUid`) later in `RefreshDiffUI`, so we solved this by capturing the new song UID into `SelectedSongLocalizationScope.DrawingUid` inside `PnlStage.SetAchievementPercent(MusicInfo)` (called before the lookup), matching `MusicInfoWrapper.listIndex`, and marking the "currently drawing one selected song" span ([SelectedSongLocalizationScope.cs](../../muse%20dash%20test/Patches/Menu/Tags/SelectedSongLocalizationScope.cs)). (Initially we assumed `musicIndex` was the row number, but once virtual songs grew to 7, they diverged to `listIndex=23` vs `musicIndex=10`, which we corrected via ISIL analysis.) If you see `...ByIndex` in MD2 too, suspect this issue first.

---

## 📋 Mission D — Overwrite Tag Icon Image (🔴 Most Likely to Break in MD2)

**Files**: [AlbumTagTogglePatch.cs](../../muse%20dash%20test/Patches/Menu/Tags/AlbumTagTogglePatch.cs), [PnlMusicTagPatch.cs](../../muse%20dash%20test/Patches/Menu/Music/PnlMusicTagPatch.cs)

| # | MD1 Game Type | MD1 Member | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| D1 | `Il2Cpp.AlbumTagToggle` | `Init()` | Hook (Postfix) | Detect virtual tag + start icon replacement | 🔴 | |
| D2 | `AlbumTagToggle` | `SetIconAsync(ref Texture2D)` | Hook (Prefix) | Swap texture with custom one | 🔴 | |
| D3 | `AlbumTagToggle` | `SetStateIcon(bool, bool)` | Hook (Postfix) | Re-swap texture on state refresh | 🔴 | |
| D4 | `AlbumTagToggle` | `m_IconImg` (`RawImage`) | Field | Target receiving the actual texture | 🔴 | |
| D5 | `PnlMusicTag` | `RefreshScrollViewItem()` | Hook (Postfix) | Display tag scroll entry | 🔴 | |

> 🔴 Reason: D consists entirely of **lobby UI components**. MD2's **animated album covers** (2026-12-05 AGF venue: not Live2D, a Spine + 3D hybrid) = the album/tag UI is almost certainly redesigned. The `AlbumTagToggle` type itself may disappear or have a completely new structure, so **here you will likely need to "re-analyze the mechanism" rather than just "rename symbols."** → **First place to inspect and allocate the most time when working on MD2**.

---

## ✅ What to Do Once MD2 Is Dumped (In Order)

1. **[Missions B & C first]** Since the data layer (🟡) has a similar structure, find the counterpart types for `dbMusicTag` / `DBConfigAlbums` / `MusicInfo` in ILSpy and fill in the blanks in the tables above. → Restores the mod to a **compilable state**.
2. **[Mission A]** Find the entry point corresponding to `InitAlbumTagInfo` (`Init...`, `AddAlbumTag...` keywords) and restore the tag registration hook.
3. **[Mission D last]** 🔴 For the UI portion, taking the animated cover (Spine/3D) redesign into account, **re-analyze from structure up**. Songs still run even if the icon doesn't appear, so lowest priority.
4. After filling in each box, verify step-by-step using the debug logs in [CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs) (`[성공] m_AllMusicInfo 맵에...`, `[대성공] GetMusicInfoFromAll...`).

> **Summary**: In this map, 🟡 (data) ends with "filling in blanks," and only 🔴 (UI icon) needs genuine re-analysis. In other words, the realistic scope is **"re-analyze only the icon part + rename the rest," not "rewrite the entire tag system."**

---

## 📋 Accuracy Correction & Result Screen (AP) Presentation Retargeting Map

**Files**: [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs), [AccuracyCalculator.cs](../../muse%20dash%20test/Patches/Battle/Judge/AccuracyCalculator.cs), [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs)

| # | MD1 Game Type | MD1 Member (Method/Field) | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---|---|---|---|---|---|
| C1.1 | `TaskStageTarget` | `GetAccuracy()` | Hook (Postfix) | Return 3-decimal-rounded overall accuracy | 🟡 | |
| C1.2 | `TaskStageTarget` | `GetTrueAccuracy()` | Hook (Postfix) | Return normal-note precision accuracy | 🟡 | |
| C1.3 | `TaskStageTarget` | `GetTrueAccuracyNew()` | Hook (Postfix) | Return all-object precision accuracy | 🟡 | |
| C1.4 | `TaskStageTarget` | `AddScore(int, int, string, ...)` | Hook (Prefix) | Cache `TaskStageTarget` and intercept HUD font | 🟡 | |
| C1.5 | `TaskStageTarget` | `IsFullCombo()` | Hook (Postfix) | Back up `TaskStageTarget` instance before result screen appears | 🟡 | |
| C1.6 | `TaskStageTarget` | `m_PerfectResult`, `m_GreatResult`, `m_MissResult`, `m_JumpOverResult`, `m_EnergyCount`, `m_MusicCount` | Field | Read judgment variables (numerator/denominator calculation; musical note count is `m_MusicCount`, not `m_BluePoint`) | 🟡 | |
| C1.7 | `PnlVictory2dManager` | `OnShowVictory()` | Hook (Postfix) | Verify AP judgment and dynamically inject Custom AP gold banner | 🔴 | |
| C1.8 | `PnlBattle` | `instance.currentComps.scoreValue` | UI path | Extract pop-art style font (`LuckiestGuy-Regular`) resource | 🔴 | |

---

## 📋 HP Bar Customization & Value Change Detection Retargeting Map

**Files**: [ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs), [HywStageManager.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywStageManager.cs)

| # | MD1 Game Type | MD1 Member (Method/Field) | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---|---|---|---|---|---|
| H1.1 | `ChangeHealthValue` | `OnGameStart(Object, Object, Object[])` | Hook (Postfix) | Force-start HP text styler at battle start | 🟡 | |
| H1.2 | `ChangeHealthValue` | `OnHpRateChange(Object, Object, Object[])` | Hook (Postfix) | Update HP bar text and formatting when HP ratio changes | 🟡 | |
| H1.3 | `ChangeHealthValue` | `OnHpDeduct(Object, Object, Object[])` | Hook (Postfix) | Refresh and preserve style when taking damage | 🟡 | |
| H1.4 | `ChangeHealthValue` | `OnHpAdd(Object, Object, Object[])` | Hook (Postfix) | Refresh and preserve style when healing | 🟡 | |
| H1.5 | `SldHp` / `TxtHp` | (Unity hierarchy) | UI path | Force-style text component inside HP bar prefab | 🔴 | |

---

## 📋 Save Data Cleansing (Pollution Prevention) Retargeting Map

**File**: [DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs)

| # | MD1 Game Type | MD1 Member (Method/Field) | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---|---|---|---|---|---|
| S1.1 | `DataManager` (Actual MD1 6.7.0 hook target) | `Save()` | Hook (Prefix) | Cleanse virtual-key (`1999-` prefix) collections right before saving + revert display-forced `IsUnlockAllMaster` back to original value | 🟡 | |
| S1.2 | `DataManager` | `Save()` | Hook (Postfix) | Re-apply forced `IsUnlockAllMaster` after saving completes ([UnlockAllMasterGuard.cs](../../muse%20dash%20test/Core/UnlockAllMasterGuard.cs)) | 🟡 | |

---

## 🎨 Spine Custom Skins & Ghost Note Alpha Presentation Retargeting Map

**Files**: [CustomSkinInjector.cs](../../muse%20dash%20test/Patches/Skin/CustomSkinInjector.cs), [GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)

| # | MD1 Game Type | MD1 Member (Method/Field) | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---|---|---|---|---|---|
| SK1 | `SpineActionController` | `Init(int idx, int curScene)`, `OnControllerStart()` | Hook (Postfix) | Select target by GameObject name, replace `skeletonAnimation.skeletonDataAsset` with runtime asset (`SpineAtlasAsset`/`SkeletonDataAsset.CreateRuntimeInstance`), and call `Initialize(true)` | 🟡 | |
| SK1b | `SpineActionController` | `Awake()` | Hook (Postfix) | Probe logging object names containing `battle` (for finding target names) | 🟢 | |
| SK2 | `SpineActionController` | `PlayByKey(string actionKey, bool isOverride)` | Hook (Postfix) | Overwrite color timeline alpha keys to `1` on ghost note `in` animation (`in_nor_44`) (store original and restore later) | 🟡 | |
| SK3 | `SpineActionController` | `PlayByKey` Postfix + `currentAnimationTime`, `ForceUpdateSkAnim(bool)`, `m_MusicData` | Hook (Postfix)/Field | Advance `in` playback time of late-spawned notes to `timeFromMusicStart - showTick` (engine `FixSpineAnim` misses Spine branch, [NoteAnimationSyncPatch.cs](../../muse%20dash%20test/Patches/Battle/Notes/NoteAnimationSyncPatch.cs)) | 🟡 | |

---

## 🔄 Real-Time Girl/Skin Swapper (FavGirl) — 🗑️ Removed, Retargeting Unnecessary

The feature to choose skill character and appearance character separately was **officially introduced into vanilla in the September 25, 2026 update and removed from the mod.**
Because `RealTimeSwapper.cs`, `FavManager.cs`, and `FavSave.cs` were all deleted, there is nothing to port to MD2.
(In MD1, the hooks were `AbstractGirlManager.InstanceGirl` / `AwakeInit`, `MuseShow.OnEnable`, `CharCreate.OnEnable`, `PnlVictory.OnVictory`, and `RoleBattleSubControl.Init`. If you ever need the code, it can be viewed in commit `42440fb`.)

---

## 🎯 Judgment Manipulation, AutoPlay & Key Input Overlay Retargeting Map

**Files**: [ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs), [AutoPlayPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AutoPlayPatch.cs), [InputOverlay.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.cs)

| # | MD1 Game Type | MD1 Member (Method/Field) | Kind | What We Do | Risk | **MD2 Name (← Fill in)** |
|---|---|---|---|---|---|---|
| M1.0 | `StageBattleComponent` | `InitTimeNodeOrder()` Postfix + `m_TimeNodeOrders` (`List<TimeNodeOrder>`) | Hook (Postfix)/Field | Manipulate pre-baked judgment table (promote `Great`/`Cool` → `Prefect` only; leave `isPerfectNode` untouched as it is the hold-complete signal) | 🟡 | |
| M1.1 | `GameTouchPlay` | `TouchResult(int idx, byte resultCode, uint actionType, TimeNodeOrder tno, bool isSkill, bool isElfinSkill)` — mod only receives `ref byte resultCode` | Hook (Prefix) | Safety net forcing runtime judgment code to Perfect (promotes only `Cool(2)`/`Great(3)` → `Prefect(4)`; keeps `Miss(1)` vanilla). `JudgmentBar` also hooks the same method separately | 🟡 | |
| M1.2 | `DBSkill` | `SetAutoPlay(ref bool)` | Hook (Prefix) | Force-overwrite autoplay setting argument | 🟡 | |
| M1.3 | `InputOverlay` / `JudgmentBar` | `OnGUI()` | Rendering | Render keyboard overlay and judgment bar at the bottom of the screen via standard Unity GUI | 🟢 | |

---

## 🗂️ Complete List of MD1 Hooks (Measured on Game 6.7.0, 2026-09-28)

The tables above only pick representative hooks by feature, so many hooks are omitted. Below is **every target the current mod DLL actually hooks**. This is the result of attaching the mod DLL to 6.7.0 `Il2CppAssemblies` and resolving under Harmony's rules (finding only members declared directly on that class); all 119 patch classes and 161 targets (counted as 2 when both Prefix and Postfix exist on the same target) resolved cleanly with matching parameter bindings. When working on MD2, this list is "everything to migrate."

> **Targets added after the 2026-09-28 tally** (not in the counts above, reflected in the table below, cross-checked against code 2026-12-01): `StageBattleComponent.GetMusicDataFromStageInfo(MusicInfo)` (fallback for missing host difficulty), `PnlReadyToggle.PlayReadyGo`·`OnStageStart` (battle media injection start), `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)`·`GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` (scene-change note protection), `GameMusicScene.SceneFestival(string)`·`Boss.BossFestival(string)`·`BattleHelper.isChristmas` getter (Christmas effects), `PnlBattle._MusicProgressInit_b__48_1(float)`·`StageBattleComponent.GetTimeProgress()` (progress bar), `SpineActionController.PlayByKey` second Postfix (spawn delay compensation), `AudioManager.PlayBGM` (menu BGM guard), `MusicTagManager.RefreshStageDisplayMusics(int)` (custom tag protection), `DataManager.Save()` Postfix (`SaveSelectionGuard`/`UnlockAllMasterGuard`), `SteamApps.GetEarliestPurchaseUnixTime`·`StandardNetworkRequest.Private_SendRequest` (offline sandbox), and `KeysoundProbe` observation hooks. To re-align the totals, recount using the same method above.

Risk signals are as above: 🔴 UI layer / verifiable only via logs, 🟡 data/logic layer, 🟢 standard Unity API (virtually unchanged).

| Area | MD1 Target (Type.Method) | Mod File | Risk | **MD2 Name** |
|---|---|---|---|---|
| Chart injection | `DBStageInfo.SetRuntimeMusicData(List)` Postfix + `NoteDataMananger.instance.GetNoteByUid(string)` call (clone official item note row) | `Patches/Chart/DBStageInfo*.cs` | 🟡 | |
| Offset / Delay | `StageBattleComponent.FixedOffset()`, `FixedMusicOffset(AudioSource)`, `DBStageInfo.delay` getter (all Postfix) | `Patches/Diagnostics/OffsetHookPatches.cs` | 🟡 | |
| Battle lifecycle | `StageBattleComponent.Load/LoadMusicData/GetMusicDataFromStageInfo/InitData/Pause/Resume/End/Exit/Release/GameRestart`, `StageBattleComponent.InitTimeNodeOrder()` (ForcePerfect pre-baked table manipulation) | `Patches/Battle/StageBattleComponentPatch.cs`, `ForcePerfectPatch.cs` | 🟡 | |
| Battle media start | `PnlReadyToggle.PlayReadyGo()`, `PnlReadyToggle.OnStageStart()` | `Patches/Media/BattleStartSyncPatch.cs` | 🔴 | |
| Battle lifecycle | `GameMusicScene.LoadScene/InitSceneEvents/InitTimer/PreLoadEnemy/Run` | `Patches/Battle/Scene/GameMusicScene*.cs` | 🟡 | |
| Scene-change note protection | `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)`, `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` — returns `true` in custom songs to stop `LoadMusicData`/`PreLoad` from overwriting note `noteData` / `configData.note_uid` with scene numbers | `Patches/Battle/Scene/GameMusicSceneInitPatch.cs` | 🟡 | |
| Christmas effects | `GameMusicScene.SceneFestival(string)`, `Boss.BossFestival(string)`, `BattleHelper.isChristmas` getter | `Patches/Battle/Scene/ChristmasFestivalPatch.cs` | 🟡 | |
| Battle UI | `PnlBattle.GameStart()` (reset ghost alpha cache), `PnlBattle.MusicProgressInit()` (observe only), `PnlBattle._MusicProgressInit_b__48_1(float)` (progress bar tween setter, **compiler-generated method name**), `StageBattleComponent.GetTimeProgress()` — base progress bar on custom song length | `PnlBattleGameStartPatch.cs`, `ProgressBarPatch.cs` | 🔴 | |
| Scene-change notes | `SceneChangeController.ChangeScene/ChangeNote/SceneAnimationReset(int)` — blocks original `ChangeNote` in custom songs | `Patches/Battle/Scene/SceneFlowPatch.cs` | 🟡 | |
| Boss | `Boss.Play(string, bool)` (`swap:` key handling, blocks original), `Boss.InitBossObject(string, int, bool)`, `Boss.SceneBossChange(int)` (blocks boss disappearing due to background scene change during custom charts) | `Patches/Battle/Scene/BossPatch.cs`, `BossPatch.DynamicSwap.cs` | 🟡 | |
| Judgment | `GameTouchPlay.TouchResult(...)` ×2 (ForcePerfect, JudgmentBar) | `ForcePerfectPatch.cs`, `JudgmentBar.cs` | 🟡 | |
| Score / Accuracy | `TaskStageTarget.AddScore/GetAccuracy/GetTrueAccuracy/GetTrueAccuracyNew/IsFullCombo` | `Patches/Battle/Judge/AllPerfectJudgePatch.cs` | 🟡 | |
| Result screen | `PnlVictory2dManager.OnShowVictory(Object, Object, Object[])`, `PnlVictory.OnVictory` (runtime target, diagnostic) | `VictoryBannerPatch.cs`, `PnlVictory_OnVictory_Logging_Patch.cs` | 🔴 | |
| Fever / Auto | `AbstractFeverManager.AddFever(int)`, `DBSkill.SetAutoPlay(bool)` | `ChangeFeverValuePatch.cs`, `AutoPlayPatch.cs` | 🟡 | |
| HP bar | `ChangeHealthValue.OnGameStart/OnHpRateChange/OnHpDeduct/OnHpAdd` | `Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs` | 🔴 | |
| Audio | `AudioSource.PlayOneShot(AudioClip)`, `PlayOneShot(AudioClip, float)` (mute FC SFX on AP), `AudioSource.clip` setter (protect menu preview), `AudioManager.PlayBGM(string, int, bool)` + reference `AudioManager.bgm` | `AllPerfectSound.cs`, `AudioManager_PlayBgm_Patch.cs`, `AudioSource_SetClip_Patch.cs`, `HwaMenuBgmController.cs`, `Core/GameBgmSource.cs` | 🟢/🟡 | |
| Keysound measurement (observe) | `GirlActionController.ShowAttackEffect`, `AttacksController.PlayOneShot`, `AudioManager.PlayOneShot`, `AudioSource.PlayOneShot` | `Patches/Diagnostics/KeysoundProbe.cs` | 🟢/🟡 | |
| Input | `StandloneController.GetButton/GetButtonDown/GetButtonUp(MDButtonType)`, `InputManager.GetButton*`, `InputManager.controllerType` getter, `HideCursor.Update` | `Patches/Battle/Input/MouseTouchBridgePatches.cs` | 🟡 | |
| Mobile settings | `PnlInputMobile.Awake/SetAutoFever/SetTouchReverse/SetLeftRight`, `PnlPlaySetting.OnAwake` | `Patches/Menu/Setting/PnlInputMobilePatch.cs` | 🔴 | |
| Key settings | `PnlInputKeyboard.OnClickBtnCustomComplete(string)`, `OnCancelCustomize()` | `Patches/Battle/Hud/InputOverlay.Patches.cs` | 🔴 | |
| Song select screen | `PnlStage.OnEnable/ChangeMusic/ChangeFinalMusic/RefreshBg/RefreshDiffUI/RefreshTagTitle/SetAchievementPercent/SetLikeAndHideTglState/IsContainOffPlan/OnAddCollection/OnRemoveCollection/OnHideMusic/OnRemoveHideMusic` | `Patches/Menu/Stage/PnlStagePatch.cs`, `HiddenUnlockGuide.cs` | 🔴 | |
| Song list cells | `MusicButtonCell.UiRefresh/OnButtonClicked`, `MusicStageCell.SetCoverLogic`, `MusicButtonAreaTitle.RefreshTxt(string, bool)` (experiment mode check), `SetSelectedMusicNameTxt.Awake/OnEnable` | `Patches/Menu/Music/*.cs`, `Patches/Menu/Stage/SetSelectedMusicNameTxtPatch.cs` | 🔴 | |
| Prep / Record screens | `PnlPreparation.OnEnable/RefreshUi/GameStart/OnBattleStart/OnDownloadBestReport`, `PnlReportCard.RefreshBestRecord` (block original for virtual songs), `PnlRecord.RefreshRecord` | `Patches/Menu/Stage/*.cs` | 🔴 | |
| Ranking | `PnlRank.Refresh/RefreshGeneral/UIRefresh/NsRefreshFail`, `RankCell.SetValue` | `PnlRankLoggingPatch.cs`, `RankCellTop10Patch.cs`, `OfflineNetworkSandboxPatches.cs` | 🔴 | |
| Tags / Albums | Missions A–D tables above + `MusicTagManager.InitDatas()` | `Patches/Menu/Tags/*.cs` | 🟡/🔴 | |
| Save | `DataManager.Save()` Prefix + Postfix | `Patches/Save/DataManagerSavePatch.cs` | 🟡 | |
| Block update notices | `VersionHelper.CheckNeedUpdate/CheckVersion/CheckUpdateStateAndShowConfirm/ShowUpdateConfirmPopup/ShowUpdateTip`, `WelcomeSelect.Start/OnEnable/AdjustWelcomeUI/OnGetRecommendVersion`, `RecommendVersionController.Awake/Init/OnEnable`, `OptionSelect.OnGetRecommendVersion` | `Patches/Menu/Home/DisableUpdateNoticePatch.cs` | 🔴 | |
| Offline sandbox | `SteamApps.BIsDlcInstalled(AppId_t)`, `SteamApps.GetEarliestPurchaseUnixTime(AppId_t)`, `SteamManager.DLCVerify()` (Prefix+Postfix), `StandardNetworkRequest.SendRequest()`, `StandardNetworkRequest.Private_SendRequest()`, block via `StandardNetworkRequest.FailCallback` (`m_RetryCount`), `PnlRank.RefreshGeneral(string)` | `Patches/Sandbox/*.cs` | 🟡 | |
| Discord | `DiscordManager.InitDiscord/SetUpdateActivity/Destroy` (diagnostic) + direct `SetUpdateActivity` call | `DiscordManagerDebugPatches.cs`, `Integration/DiscordPresenceManager.cs` | 🟡 | |
| Spine | `SpineActionController.Awake/Init/OnControllerStart`, `PlayByKey` ×2 (ghost alpha, spawn delay compensation) | `Spine/*.cs`, `GhostNoteAlphaHold.cs`, `NoteAnimationSyncPatch.cs` | 🟡 | |
| Menu | `PnlMenu.OnEnable` ×2 (stop menu BGM, diagnostic) | `Patches/Menu/Home/*.cs` | 🔴 | |
| Diagnostics only | `DBConfigDlcUIExtension.Deserialize(string)` (collab end-date dump) | `Patches/Diagnostics/CollabEndTimeDumpPatches.cs` | 🟢 | |

> **Dependencies that don't show up in dumps** (why there are so many 🔴 in the table): Song select and preparation screen text is looked up not by member names, but by **GameObject names** (`TxtArtist`, `ImgArtistMask`, `TxtStageDesigner`, etc.), and battle BGM fallback and HP bar detection also rely on names (`"BGM"`, `"TxtHealthValue"`, `"SldHp"`, etc.). In MD2, these names can only be filled in from logs.
