[한국어](../../docs/guides/CHECKLIST.md) · [English](CHECKLIST.md) · [日本語](../../docs-ja/guides/CHECKLIST.md) · [简体中文](../../docs-zh-CN/guides/CHECKLIST.md)

> This is a translation of the Korean document.

# Change & Release Checklist

A list to scan before editing code or shipping a release.
Every item captures **only places where a real incident actually happened in this repository**—no generic boilerplate.
The notes in parentheses explain why each item exists; if the underlying cause is ever removed, remove the item too.

---

## 1. When Modifying Code

- [ ] **Before overwriting an original game field, did you verify what that field is used for?**
      Do not overwrite an asset key with a display value. `MusicInfo.music` is an audio asset key (`iyaiya_music`), not a title;
      the title shown on screen is answered by the `MusicInfo.GetLocal` and `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex` hooks.
      (v0.9.2–v0.9.5: overwriting `music` with the display title caused `PnlBattle.MusicProgressInit` to throw NRE. Commit `6025537`)
      Do not judge judgment flags by name alone either. `TimeNodeOrder.isPerfectNode` means "exact timing," not "Perfect judgment,"
      and on hold tails it signals hold completion (`LongPressController.TouchEndResult`).
      (2026-10-25: Force Perfect setting `true` on every slot caused holds to finish early on the first slot of the tail window.)

- [ ] **After renaming something, did you check the localization lookup the screen reads, not just the field you wrote to?**
      Memory aid: **"Songs have a name, albums have a title, the screen reads Local."** The source values are `MusicInfo.name` for songs and `AlbumsInfo.title` for albums,
      but the screen reads `MusicInfo.GetLocal(language).name` and `DBConfigLocalAlbums.GetLocalTitleByIndex(index)`.
      `LocalALBUMInfo` and `DBConfigLocalALBUM` (uppercase `ALBUM`) hold **song** translations, not album ones, and their row number is `listIndex`, not `musicIndex`.
      After the change, switch the game language. If the log shows the new name but the screen shows the old one, suspect localization first.
      (2026-08-12: the album `title` was correct but the pack name showed the default package. 2026-10-23: treating `musicIndex` as the row number showed another song's title.)

- [ ] **When routing through reflection for update resilience, could the failure default accidentally evaluate to "true"?**
      `ModReflection.GetInt` defaults to `0` on failure. If used directly in a check where `0` means passing (such as "Great 0 & Miss 0 = AP"),
      on the day a game update renames those members every Full Combo turns into an AP. Pass `-1` (`AccuracyMath.UnreadableJudgeCount`) in such checks and
      treat unreadable counts as failing. Convert to `0` separately only when writing save records (`AccuracyMath.CountForRecord`).
      (2026-11-29 Audit 17: replacing direct `m_GreatResult`/`m_MissResult` access with `GetInt` put fallback `0` into three AP checks. Audit 18 consolidated them into `VictoryDataCache.IsAllPerfect` and switched to `-1`.)

- [ ] **Did you confirm the root cause by measurement rather than guessing from symptoms?**
      After fixing, compare before/after logs at the **exact same sequence point**.

- [ ] **Did you avoid calling `Destroy` on a streaming `AudioClip` immediately after swapping it out?**
      `streamAudio = true` clips crash with `0xc0000005` if destroyed while FMOD's async streamer is still reading their buffer.
      In both menu (`HwaMenuBgmController`) and battle (`HwaBattleMediaController`), move displaced clips into a retirement list and destroy them only after a grace period (`RetireGraceSeconds`, 3s).
      Also, because `MelonCoroutines.Stop` does not execute `finally` blocks in C# iterators, track any active `UnityWebRequest` via a static reference and explicitly `Abort()`/`Dispose()` it when stopping.
      Do not try to dodge this with full decoding (`streamAudio = false`). `GetContent` decodes the entire song on the main thread,
      causing freezes proportional to song length. `compressed = true` had no effect in this game build.
      (`8351e5c`: prevented rapid wheel-scroll crashes using full decode → 2026-11-12: 316–450ms hitches every time the wheel paused.
      Switching to streaming + grace-period retirement dropped `getContent` to 0–1ms, verified in-game during rapid scrolling & battle round-trips. Audit 17 on 2026-11-29 added 3s battle BGM grace + explicit `activeMenuRequest` cleanup.)

- [ ] **Did you avoid IL2CPP patching traps?**
      Patching `private` + `out` parameter combinations or `virtual` methods causes native crashes with zero log output.
      One-line setters get inlined and never fire hooks. A green PatchHealthCheck does not guarantee execution
      (it only proves the target exists, not that the patch compiled or actually runs).
      Whether patch bodies compile against the current game build is checked separately at startup by `PatchInstaller`,
      which skips uncompilable classes and logs a `[PatchInstaller]` warning.
      Conversely, **you can now trust red health-check results.** Previously, HealthCheck only inspected class-level attributes,
      falsely flagging `[HarmonyPatch(typeof(X))]` + method-level `[HarmonyPatch("M")]` as `X.Normal resolution failed`
      and omitting bare `[HarmonyPatch]` classes from the total count. Fixed on 2026-08-28.

- [ ] **Did you avoid writing directly to an IL2CPP value-type field via `a.b.c = x`?**
      `MusicData`, `NoteConfigData`, and `MusicConfigData` are all value types (`: ValueType`),
      and the getter generated by Il2CppInterop returns a **copy boxed into a new `il2cpp_value_box`**, not a reference to the parent
      (`MusicData.get_noteData` → `new NoteConfigData(il2cpp_value_box(...))`).
      Therefore, `note.noteData.id = x` writes to a temporary box and **is silently discarded.** It compiles without error, throws no exception, and leaves no log. Always read into a local variable, modify, and write back via the setter:

      ```csharp
      var nd = note.noteData;   // copy
      nd.id = newId;
      note.noteData = nd;       // ← Without this, the line above is a no-op
      ```

      For the same reason, null guards like `note.noteData != null` are **always true** (boxing getters never return null). Do not rely on such a guard for safety.
      Items read from a list are also copies and require `list[i] = note` write-back.
      (2026-08-28: `noteData.id` / `configData.id` / `configData.note_uid` writes were being lost in 4 places across `MoveNote`, `SortBmsNotesByShowTick`, and `ApplyTransformedFields`—every single one right next to a proper `configData` clone-modify-assign.)

- [ ] **Did you leave any deep reflection dump over IL2CPP objects turned on?**
      Patches aren't the only hazard—**read-only probes can kill the process too.**
      (2026-08-20: `SceneZzTransformTracker`'s diagnostic dump crashed the game on dense charts.
      Walking 501 `objCtrls` to reflection depth 2 while reading `SpineActionController.m_MusicData` **killed the process on item 193** without even a shutdown log line. Because small charts survived, the crash went unnoticed until much later.)
      Keep diagnostics to **summary metrics only** (counts/distributions) without per-object detail dumps. If ever needed, default it to off and never commit it enabled.

- [ ] **Did you key custom song data by UID? That UID is just a folder index.**
      `i` in `CreateVirtualSongUid(i)` is simply the **alphabetical index** of folders in `hwa/`. Adding, deleting, or renaming a song folder shifts every subsequent UID. Keying purely by UID **attaches another song's data.**
      (2026-08-20: FC/AP records from a 319-note chart appeared as best records on a new 43-note chart.
      `record/1999-3_2.json` remained on disk even with only 2 folders present, waiting to overwrite the 3rd folder as soon as one was added.)
      **Key by a non-positional identifier (records use song folder name → `ResolveRecordKey`) and store/verify what chart it came from (BMS hash → `ChartFingerprint`).** Each prevents a different failure: the first prevents folder shifts from cross-pollinating songs, and the second prevents old records from lingering when swapping BMS files inside the same folder.

- [ ] **Is the difficulty being read from the menu or from battle?**
      `DBBattleStage.selectedDifficulty` is only populated when preparing a battle scene; in the menu it keeps the previous battle's value even after switching tabs.
      Use `ResolveSelectedDifficulty` in menus and `ResolveBattleDifficulty` in battle.
      (2026-11-05: Once per-difficulty charts were added, code that could display another tab's record surfaced—previously obscured because every song only used one difficulty.)

- [ ] **Have you tested a custom song's new difficulty on a host song that lacks that difficulty?**
      Hosts `0-4` and `0-0` have no Master difficulty. The game looks for `<song>_map3`, throws NRE, and freezes on a purple screen with nothing in the mod log. Checking only difficulties present on the host misses this completely.
      (Measured on Android 2026-11-05. Substitutes an available difficulty asset via `BmsHostMaps`.)

- [ ] **Did you put a feature toggle gate only on the "consumer" side?**
      This repo has three places that turn features off: `config.txt`, `MelonPreferences`, and `FeatureGuard` reading both.
      **If you gate only the consumer (drawing/applying) and leave the producer (Harmony hook) running un-gated, data accumulates forever while cleanup never runs.**
      Cleanup placed **after** an early return on the consumer side is especially dangerous.
      (2026-08-28: `JudgmentBar.RegisterHit` was called unconditionally from `GameTouchPlay.TouchResult`, while expiry cleanup sat right **below** `if (!showBar) return;` in `DrawJudgmentBar`. Playing with the bar turned off grew `hitHistory` on every hit.)
      Whenever one place grows a list, keep **the trimming code in the same place**.

- [ ] **Did you pick a game object by substring name match? If the game holds a reference, use it directly.**
      When a game update introduces another object with a similar name, substring searches silently grab the wrong one.
      (2026-09-26: Game 6.7.0 added `AudioManager.m_BgmOneShotSource` (GO `BGM_OneShot`), and battle BGM injection—which picked the first source whose name contained `"bgm"`—grabbed it instead, playing the vanilla and custom BGM on top of each other.
      Fixed to use `AudioManager.bgm` directly; menu BGM also unified onto `GameBgmSource`.) After a game update, dumping via `SignatureDumper` and diffing against the prior dump is the fastest way to spot such shifts.

- [ ] **When attaching new text to game UI, did you check masks and canvas sorting order?**
      When "the code ran with no exceptions yet nothing appears on screen," it's almost always one of these two. Attaching as a child of a game text clips it outside that text's enclosing `Mask`, while moving to another parent puts it underneath a later-drawn nested `Canvas` (higher `sortingOrder`). Log the ancestor chain including `[Mask]` / `[Canvas order]` once before choosing the parent.
      Scene-embedded UI like the song-select header isn't in asset bundles, so logs are the only way to inspect it.
      (2026-09-27: Hidden Unlock Guide failed to show twice—first clipped by `ImgArtistMask` under `TxtArtist`, then hidden under header `Info` (order 4) when placed under `PnlStage` (order 2). Coordinates were right both times; printing the hierarchy revealed the mask/canvas boundary. See `HiddenUnlockGuide.Placement.cs`.)

- [ ] **Does the world renderer's sorting layer name actually exist in this game?**
      Assigning a non-existent `sortingLayerName` silently falls back to `Default` (ID 0) with no exception. Sorting order then compares within `Default`, letting an object you thought was "behind everything" cover character layers. Read back the renderer's `sortingLayerName` at runtime and measure layers you must stay behind (character shadow `-21`, pet `-20`) vs. cover (scene background `<= -27`).
      (2026-12-12: BGA quad used `"Background"`/`-17`, which didn't exist in this game, becoming `Default`/`-17` and covering pets/shadows. Fixed to `-22`.)

- [ ] **When cloning another note to create a different note kind, did you also copy its official judgment fields?**
      Changing `uid` and `type` alone on `NoteConfigData` does not turn it into that note—judgment windows, score, and damage remain those of the cloned template. Obtain official rows via `NoteDataMananger.instance.GetNoteByUid(uid)`.
      (2026-10-23: Cloning normal notes for custom music notes/hearts caused them to be counted as hit judgments rather than collectible items; `neon` AP showed `888 PERFECT / 863 max combo`, whereas official APs have equal counts. Fixing that also exposed accuracy reading collected music notes from the wrong field `m_BluePoint` instead of `m_MusicCount`, which had been masked while music notes counted as hits.)

- [ ] **If measurements merely showed "two values matched," did you rule out coincidence?**
      Never declare one candidate the true source just because two candidates produced the same number once. Re-test where they diverge or verify via game code (ISIL). ISIL dumps take ~30 seconds with `Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil`.
      (2026-08-06: localization lookup `index=4` equaled `musicIndex=4`, so `musicIndex` was assumed to be the key; the real source was `BaseDataObject.listIndex`. Once virtual songs grew to 7, they diverged (`23` vs `10`) and official song titles leaked onto the bottom of the song select screen. Confirmed and fixed via ISIL on 2026-10-23.)

- [ ] **Did you follow the custom skin (Spine) scaling convention?** Skin files use ½ coordinates of the original, and the mod loads at `original scale × 2`.
      Do not switch to "same scale as original" when writing new skin code or tweaking scale. If it ever changes, characters and notes must change together.
      (2026-11-11: Loading note skins at original scale `0.005` rendered them at half size; skin JSON bone coordinates were exactly ½ of the original `.skel`, which the character injector's hardcoded `0.01` had masked. [CUSTOM_SKIN_GUIDE.md](CUSTOM_SKIN_GUIDE.md))

- [ ] **When creating runtime replacement assets, did you inherit the original material (shader & properties) and free sub-resources on destruction?**
      Even when changing only textures, building an atlas with just a shader name loses all effects of the original material.
      Pass the original `AtlasAssetBase.PrimaryMaterial` to `SpineAtlasAsset.CreateRuntimeInstance(..., Material, ...)`.
      Split cache keys by role (main body vs. dual-hit ghost) because different objects in the same set can use different materials.
      Also, when destroying a `SkeletonDataAsset` marked `HideFlags.DontUnloadUnusedAsset`, calling `Destroy(asset)` alone permanently leaks sub-resources (`Material`, `Texture2D`, `SpineAtlasAsset`, `TextAsset`) in VRAM—always use `CustomSkinInjector.DestroyRuntimeAsset`.
      **Check destruction timing too:** notes are pooled and reused in the same battle, so notes on screen may still render with the old material after a hot-reload. Defer destruction until scene transition (`NoteSkinInjector.RetiredAssets`).
      (2026-11-20: Character skins built with `Spine/Skeleton` rendered dual-hit ghosts opaque. 2026-11-29 Audit 17: fixed leaks in `ClearCache`/`NoteSkinInjector` rebuild & failure paths. Same-day Audit 18: Audit 17's immediate destroy could wipe materials still in use by pooled notes during mid-battle skin swaps, so destruction was deferred to scene transitions.)

- [ ] **Does save cleansing also catch fields whose *value* points to virtual content (not just key names)?**
      Scrubbing only entries whose field name (key) is a virtual UID leaves behind value references like `Account.SelectedAlbumTagIndex=1999`.
      The mod looks fine because Prefixes bypass it, while vanilla breaks on startup once the mod is removed. Always boot vanilla once without the mod.
      (2026-11-20: In vanilla, `RefreshStageDisplayMusics(1999)` threw NRE and froze the song select screen blank. Added `SaveSelectionGuard`.)

- [ ] **Did you avoid slicing paths read from chart/config files using only `Path.GetFileName*`?**
      .NET's `Path` only recognizes **the host OS separator**. Charts created on Windows write `#WAV` paths like `folder\file.wav`;
      on Linux/Android, `\` is not a separator, leaving the folder prefix attached to the filename. Strip both `'\'` and `'/'` explicitly.
      (2026-11-23: `BmsWavParser.ParseWavName` failed to parse UIDs on Ubuntu CI, breaking 23 tests while Windows passed cleanly.)

- [ ] **Did you avoid reading user-authored text files with fixed UTF-8 or naive sequential fallback?**
      Files saved in Notepad ANSI (CP949) or Japanese BMS (Shift-JIS) turn Korean/Japanese text into replacement characters under UTF-8, silently dropping Hangul keys.
      Moreover, CP949 (UHC) byte ranges overlap most Shift-JIS kana/kanji pairs as rare Hangul syllables, so naive sequential fallback misreads Japanese Shift-JIS BMS as broken Hangul (`"긡긚긣"`).
      Always use `TextFileDecoder.ReadAllText` with script-scoring disambiguation (BOM → strict UTF-8 → CP949 vs. Shift-JIS character-set scoring).
      (`config.txt` added CP949 fallback early, while BMS/`info.txt` remained UTF-8-only until Audit 11 on 2026-11-26, and the Shift-JIS collision was fixed in Audit 19 on 2026-11-29.)

- [ ] **When using `FileSystemWatcher` or `Threading.Timer`, did you handle error events and overlapping callbacks?**
      Without handling `Error` (`InternalBufferOverflowException`, lost directory access), watcher changes vanish silently.
      Calling `Threading.Timer.Change` before the previous callback finishes invokes concurrent overlapping callbacks on thread-pool threads.
      (2026-11-25 Audit 9: `HwaResourceManager.Watcher` handled neither, so copying an entire song folder or saving multiple files in an editor could lose chart updates or let stale reads overwrite the cache.)

- [ ] **Did you list every new `.cs` source file in `docs/architecture/CODE_REFERENCE.md` Section 12?**
      CI checks this via `tools/check-code-reference.ps1` and fails if any file is missing.
      (2026-11-25: 73 of 161 source files had never been mentioned in the reference doc while tracked manually.)

- [ ] **If you blocked an original method, did you supply a replacement?**
      When intercepting and blocking game behavior, follow "block only when you have something to fill in." Blocking and leaving it empty breaks that spot.

- [ ] **Did you avoid putting a sentinel like `-1` ("current item") into a blocklist condition?** Resolve sentinels to the real underlying value before blocking.
      (2026-11-27: To block `1999` NREs, `RefreshStageDisplayMusics` blocked `-1` ("current tag"), causing list refreshes to be skipped whenever entering song select and leaving the ALL tag at 0 songs—masked for 6 months since June 2026 because clicking a song in the tag panel repopulated it. `TagRefreshRules`.)

- [ ] **Can timeout exceptions from cosmetic `Regex` calls escape into callers (such as chart parsing)?**
      Passing `matchTimeout` to `Regex` throws `RegexMatchTimeoutException` on timeout. If that escapes from cosmetic title normalization, the entire BMS parse fails and drops the whole song.
      Short limits like 100ms can trip even on short strings due to JIT/GC pauses. Use a generous timeout (1s) and wrap replacement in `try` to return the raw string on timeout.
      (2026-12-09 Audit 44: `TextNormalizer.RegexTimeout` at 100ms caused `Normalize_PreservesKoreanAndMixedText` to time out on Ubuntu CI. Increased to 1s with raw fallback in v0.17.34.)

- [ ] **Do `catch` blocks in per-hit / per-frame / per-note hooks log the full stack trace on every exception?**
      A hook wrapping its body in `try` swallows exceptions itself, bypassing `FeatureGuard` throttling. If a game update renames a member so it throws every call, logging a stack trace per hit makes log I/O itself cause lag.
      Use `ModLogger.ErrorOnce(key, ...)` / `WarningOnce(key, ...)` (Error/Warning once, then single-line Verbose thereafter).
      (2026-12-09 Audits 37–50: fixed the same pattern across dozens of hooks including judge, fever, HP, BGM, Discord, song cells, and skin injection.)

---

## 2. Build & Deployment

- [ ] **Did you visually check the `Mods` folder?**
      `[AutoDeploy] Successfully deployed` prints **only when the file was actually copied**; failure logs `배포 실패` (fixed 2026-10-08 so `DeployToMods` checks `Copy`'s `CopiedFiles`). Still, AGENTS.md requires verifying directly after building that the DLL is in that folder:

      ```bash
      ls -la "H:/muse dash hwa/Mods/"
      ```

- [ ] **Is there only ONE copy of this mod's DLL in `Mods/`?**
      MelonLoader loads every `.dll` in the folder. Two copies of the same mod under different filenames cause duplicate Harmony patches and virtual song registrations.

- [ ] **Before committing, check `git diff --stat`—does any file show up as 100% modified?**
      If editing a few lines shows hundreds of changed lines, line endings broke. Run `git ls-files --eol` to verify it isn't `i/-text`.
      (2026-11-09: `HwaMenuBgmController.cs` and `HIDDEN_SHEET_LOGIC.md` were committed with `CR CR LF`, causing git to treat them as binary/963-line diffs and hiding a scan-limit bug in review. Reverted to CRLF the next day.)

- [ ] **Did you avoid spaces in `AssemblyName`?**
      **GitHub automatically converts spaces in release asset filenames to dots.** Not even `gh release upload`'s `#label` syntax stops it (measured in v0.10.1). When `AssemblyName` was `muse dash custom chart`, releases uploaded as `muse.dash.custom.chart.dll`, **leaving both the downloaded DLL and locally built DLL side by side in `Mods/`.**
      (2026-08-20: v0.9.6 remained alongside the local build at 461,824 bytes.)

      Solved in v0.10.1 by changing `AssemblyName` to `muse-dash-custom-chart` (hyphens).
      Hyphens are not rewritten, so release asset names always match build outputs. **Never reintroduce spaces if renaming again.**

- [ ] **Was the release artifact built with `-c Release`?**
      Debug defines `DEBUG` and disables optimizations. You can tell by file size (e.g., v0.10.1 Release 469KB vs. Debug 503KB).
      To be certain, inspect `DebuggableAttribute`: Release has `01-00-02-00-...` (value `2`), whereas Debug sets the disable-optimizations bit.

      ```bash
      dotnet build "muse dash test/muse dash test.csproj" -c Release
      ```

---

## 3. Runtime Verification

- [ ] **Did you check for `[ERROR]` in the log?** This single line catches whole classes of bugs:

      ```bash
      grep -c "\[ERROR\]" "H:/muse dash hwa/MelonLoader/Latest.log"
      ```

- [ ] **Did you actually exercise the fallback path?** ← Most frequently skipped item
      Testing only the happy path leaves fallback code completely untested. At minimum, play one round in both states below:

      | State | Setup | What to Verify in Log |
      | --- | --- | --- |
      | Normal (album present) | Song with BMS in `hwa/` | Actual host song such as `주입 시도 === sourceUid=0-4` |
      | Fallback (no album) | Empty `hwa/` or pick a BMS-less slot | `원본 곡을 찾지 못하여 기본 곡(0-0)으로 폴백` |

      **Do not stop at the song select screen.** You must actually enter battle so `StageBattleComponent.InitData` → `PnlBattle.GameStart` → `MusicProgressInit` runs. NREs occurred ~5 seconds after `GameStart`.

- [ ] **Do you hear misaligned audio at custom song battle start?** Look for `레디·고 감지, 커스텀 미디어 주입을 시작합니다` in the log.
      Injecting/playing BGM right after `StageBattleComponent.Load` started audio ~6.5s ahead of the game's music start (`FixedOffset`), causing desynced audio before resyncing (2026-11-16). Because `FixedOffset` inlines `FixedMusicOffset`, both must be hooked.

- [ ] **Did observational Postfix logs appear?**
      When an original method throws an exception, Harmony Postfixes are skipped. Therefore **"missing expected logs" signals an exception.**
      For example, if `[ProgressBarPatch] sldProgress 슬라이더 감지됨` is missing, `MusicProgressInit` threw.

---

## 4. Before Release

`.\tools\release.ps1` (verify only) → `.\tools\release.ps1 -Publish` (tag & GitHub release) automatically checks the first two items below plus version / `CHANGELOG.md` consistency (added 2026-11-23; PowerShell 5.1 stderr `NativeCommandError` isolation completed 2026-11-27). Before publishing, bump both `ModInfo.Version` and `## [<version>]` in `CHANGELOG.md`. Check the remaining items manually:

- [ ] **Did you check ahead/behind after `git fetch origin`?** (Multiple clones are used, so divergence has actually happened.)

- [ ] **Is CI green?** Check `gh run list --limit 3`—do not rely only on local test runs.
      (2026-11-23: CI had been red with 23 consecutive failures since creation on 11-18 while 4 releases `v0.15.0`–`v0.16.0` shipped unnoticed.)

- [ ] **Does the tag actually contain the target commit?** Chronological order ≠ reachability (`2ac888a` on 08-06 was earlier than `v0.9.1` on 08-07, yet only shipped in `v0.9.2`):

      ```bash
      git tag --contains <commit> --sort=creatordate
      ```

- [ ] **Did you base the release notes' scope on `--contains` output rather than memory or dates?**

- [ ] **When re-uploading assets, did you inspect existing assets first?** `--clobber` replaces existing assets and resets download counts to `0`:

      ```bash
      gh api repos/magjangin/muse-dash-test/releases/tags/<tag> --jq '.assets[] | {name, size, updated_at, download_count}'
      ```

---

## 5. After a Game Update

If the startup log shows `[GameVersion] 게임이 …으로 업데이트되었습니다`, start from this section:

- [ ] **Did you read `[PatchInstaller]` / `[PatchHealth]` warnings first?** Any patch whose target disappeared will be named there.
- [ ] **Did you assume behavior could still change even with zero warnings?** Game 6.7.0 added `BGM_OneShot` without removing any methods, causing overlapping battle BGM with zero warnings (see Section 1 "substring name match"). Re-dump with `SignatureDumper` and diff against the prior dump.
- [ ] **After in-game verification, did you update `GameVersionCheck.VerifiedGameVersion` together with item 1 of [AGENTS.md](../../AGENTS.md) handover?**
      If MelonLoader was updated, bump `GameVersionCheck.VerifiedLoaderVersion` too (a loader update alone regenerates Il2Cpp wrappers).
      Bump `VerifiedGameAssemblySize` as well—hotfixes that keep the same version string while changing the binary only show up via `[GameVersion] GameAssembly.dll 크기…` (added 2026-11-16).
      (2026-11-14: added version warnings; before that, updates were only visible via MelonLoader's header `Game Version` line.)

---

## Related Documents

- [LOGGING_AND_TROUBLESHOOTING.md](LOGGING_AND_TROUBLESHOOTING.md) — How to read logs and what each message means
- [CUSTOM_CHART_GUIDE.md](CUSTOM_CHART_GUIDE.md) — Setting up `hwa/` folders (for creating fallback test states)
- [CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) — Wrapper patterns and virtual song injection architecture
