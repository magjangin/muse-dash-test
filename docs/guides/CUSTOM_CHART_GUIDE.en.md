[한국어](CUSTOM_CHART_GUIDE.md) · [English](CUSTOM_CHART_GUIDE.en.md) · [日本語](CUSTOM_CHART_GUIDE.ja.md) · [简体中文](CUSTOM_CHART_GUIDE.zh-CN.md)

> This is a translation of the Korean document.

# 🗺️ Custom Chart Creation & Configuration Guide

This guide documents the complete workflow and configuration specifications for using the mod's internal custom song system (`HwaResourceManager`, `HwaBattleMediaController`, `BmsParser`) to inject your own songs, charts (BMS), audio (`.ogg`), and video (BGA) and play them in-game.

---

## 📁 1. Folder Structure & File Layout

Create a `hwa` folder inside the game installation directory, and organize an independent subfolder for each song underneath it:

```text
Muse Dash/
├── Mods/
│   └── muse-dash-custom-chart.dll   # Built mod DLL (same filename as release attachment)
└── hwa/                            # Custom resource root directory
    ├── 01_MyCustomSong/            # First song folder (mapped to 1999-1 in folder-name sort order)
    │   ├── info.txt                # Song configuration text (title, difficulties, etc.)
    │   ├── chart.bms               # BMS chart file (note placement data)
    │   ├── music.ogg               # In-game background music (BGM)
    │   ├── bga.mp4                 # In-game background video (BGA - optional)
    │   └── cover.png               # Song cover image (optional)
    └── 02_SecondSong/              # Second song folder (mapped to 1999-2)
        ├── info.txt
        ├── chart.bms
        ├── music.ogg
        ├── bga.mp4
        └── cover.png
```

> [!IMPORTANT]
> - Subfolders inside `hwa/` are automatically mapped in **case-insensitive alphabetical folder-name order** to virtual in-game song UIDs `1999-1`, `1999-2`, `1999-3`, ... (`1999-0` is the UID of the virtual **album**, not a song).
> - **Because this UID is positional, adding, deleting, or renaming a song folder shifts the UIDs of all subsequent songs.** Play records are stored keyed by song folder name rather than UID and verified by chart fingerprint (BMS hash), so records never attach to the wrong song—however, renaming a song folder will break continuity with that song's previous records.
> - If there are no subfolders inside `hwa/`, the mod creates **3 virtual default test slots (화영왕 1–3, UID `1999-1`–`1999-3`)** for debugging convenience. These slots have no BMS and use the default `ExperimentNotes` array (boss entrance/exit notes; [NOTE_EXPERIMENTS.en.md](../experiments/NOTE_EXPERIMENTS.en.md)).
> - If `.txt`/`.bms` files sit directly in the `hwa/` root with no subfolders, `hwa/` itself is treated as a single song (`1999-1`).

---

## 📝 2. Song Configuration File (`info.txt`) Format

Each song folder must contain a text configuration file describing its metadata (default search priority: `info.txt` or `info1.txt`).

### Configuration Keys & Example

Write freely line by line as `key: value` or `key = value`; `//` comments are supported. Letter casing and surrounding whitespace are normalized automatically during parsing.

```text
// info.txt example
가져올곡: 0-0                 // Search term (song UID/title/artist) to find the original song to thin-clone. Also used as displayed title if 커스텀곡제목 is omitted
가져올앨범: ALBUM1             // Album to narrow the search scope (partial match on album UID / JSON name / title)
씬번호: 4                     // In-game visual background theme number (1: Disco, 2: Space, 4: Retro, etc.)

커스텀곡제목: 나의 멋진 곡     // Actual Korean/multilingual song title displayed in UI
커스텀아티스트: 화영왕        // Composer/artist name displayed in UI
레벨디자이너: 화영왕          // Chart designer name displayed in UI

// Difficulty ratings (1: Easy, 2: Hard, 3: Master, 4: Hidden, 5: Special)
난이도1: 4
난이도2: 7
난이도3: 11

// Per-difficulty chart files (optional). Unspecified difficulties use the default chart.
난이도1 bms: easy.bms
난이도2 bms: hard.bms
난이도3 bms: master.bms

// 🌟 Sync fine-tuning (added in 0.4.7+)
delay: -0.575123             // Delay in seconds (supports up to 28 decimal places)
offset: -0.05123             // Judgment offset in seconds (supports up to 7 decimal places)

// Keep ghost notes visible all the way to the judgment line.
커스텀 곡 고스트 노트 보이기 = 활성화

// Overwrite dt with the recommended table so notes behave normally.
dt를 권장 표로 고치기 = 활성화

// Force Scene 5 to Christmas background & boss regardless of date (only when 씬번호 is 5 or switching to Scene 5 mid-song).
크리스마스 배경 = 활성화
```

### 🔍 Detailed Key Reference

> [!IMPORTANT]
> **Minimum required keys in `info.txt`**: At least one of the three host-identification keys—**`uid`**, **`가져올곡` (`곡제목`/`title`)**, or **`아티스트` (`artist`)**—must be non-empty for the manifest to be valid (writing only `커스텀곡제목` has no host identifier and is ignored). If multiple `.txt` files exist in a folder, the loader searches **root (shallowest folder) first**: `info.txt` → `info1.txt` → first `.txt` alphabetically.

| Korean Key Aliases | English Key Aliases | Type | Description |
| :--- | :--- | :--- | :--- |
| *(any key containing `uid`, e.g. `내가 가져올 uid`)* | `uid` | String | UID of the original song to clone. Takes precedence over `가져올곡` when provided. **This vanilla song is registered as a 'host' in the mod**, classified as a custom song in Discord Rich Presence, etc., and runs the custom chart whenever selected while the Experimental Mode tag is active (`ExperimentHost`). |
| **곡이름, 곡명, 곡제목, 가져올곡** | `song`, `title`, `music` | String | Dual purpose: ① Search query when `uid` is omitted (matched against song UID, title, artist, level designer). ② Displayed title if `커스텀곡제목` is omitted. Album UIDs (like `music_package_0`) do not work as song queries. |
| **아티스트** | `artist`, `author` | String | Dual purpose: ① Search query alongside `가져올곡` when `uid` is omitted (one of the minimum required manifest keys). ② Displayed artist in UI if `커스텀아티스트` is omitted. |
| **가져올앨범, 앨범** | `album` | String | Album used to narrow host-song search (partial match on album UID, JSON name, or title, e.g., `ALBUM1`). If the song query misses, the first song found in this album is used. If everything fails, the default song (`0-0`) is cloned. |
| **씬번호** | `scene` | Integer | In-game visual scene number (controls background and obstacle style). See "Scene Numbers & Backgrounds" below. |
| **커스텀곡제목** | `customtitle` | String | Actual title displayed in the in-game UI (song select & prep screens). |
| **커스텀아티스트, 커스텀곡아티스트, 커스텀작곡가** | `customartist`, `customsongartist`, `custommusicartist`, `customauthor` | String | Artist name displayed in the in-game UI. |
| **레벨디자이너** | `leveldesigner` | String | Chart designer name displayed in the in-game UI. |
| **난이도1 ~ 난이도5** | `difficulty1 ~ 5` | Integer | Difficulty level numbers shown on the song select screen. |
| **난이도1 bms ~ 난이도5 bms** (`난이도1 채보` also works) | `difficulty1 bms ~ 5`, `difficulty1 chart ~ 5` | Filename | Chart file played for that difficulty. See "Per-Difficulty Charts" below. |
| **지연, 지연시간, delay** | `delay` | Float | Music presentation delay (`DBStageInfo.delay`). Lossless up to **28 decimal places**. |
| **싱크, 오프셋, offset** | `offset` | Float | Judgment line & visual offset (`StageBattleComponent.offset`). Lossless up to **7 decimal places**. |
| **커스텀 곡 고스트 노트 보이기** | `ghostnote` | Enable/Disable | Prevents ghost notes (UID `xx=17`) from disappearing near the judgment line. Accepts `true`/`false`, `on`/`off`, `켜기`/`끄기`, `1`/`0` as well as `활성화`/`비활성화`. **If omitted**, follows the global official-song setting (`공식곡에서도 고스트 노트 보이기` in `config.txt`). |
| **dt를 권장 표로 고치기** (any key containing `권장표`, `권장dt`, `dt보정`) | `fixdt`, `recommendeddt` | Enable/Disable | When on, ignores WAV `_dt` and overwrites with the recommended `dt` per note family and speed. When omitted or off, keeps WAV `_dt` and logs warnings only for out-of-range values; songs explicitly set to `비활성화` also log a preview of notes that would have been adjusted. See [DT_RECOMMENDED_TABLE.en.md](DT_RECOMMENDED_TABLE.en.md). |
| **크리스마스 배경** (any key containing `크리스마스`) | `christmas`, `xmas` | Enable/Disable | When on, switches this song's Scene 5 to `scene_05_christmas` and Boss 5 (`0501_boss`) to the Christmas boss regardless of date. **Because the Christmas variant only exists for Scene 5**, it is only visible when `씬번호: 5` or when switching to Scene 5 mid-song via `000405`. When omitted or off, follows the game's date check (Dec 24–25). See "Christmas Background" below. |

### 🎚️ Per-Difficulty Charts

`난이도N` is the level number shown on the song select screen, while `난이도N bms` is the file actually played on that difficulty. Both are written separately:

```text
난이도1: 3
난이도2: 7
난이도3: 11
난이도1 bms: easy.bms
난이도2 bms: hard.bms
// 난이도3 bms is omitted, so Master uses the default chart (chosen by the rules below).
```

- **File path**: Relative to the folder containing `info.txt`. Subfolders (`charts/easy.bms`) are allowed, but paths outside the song folder or non-`.bms` files are rejected.
- **Default chart**: Used by any difficulty without an explicit file. Picks `chart.bms` / `main.bms` / `test.bms` first among files not assigned to any difficulty, or the first file alphabetically if none match. If all files are assigned, picks from all of them using the same rule. Songs without any `난이도N bms` line share a single file across all difficulties as before.
- **Invalid values**: If the file is missing, invalid, or unreadable, the reason is logged and that difficulty falls back to the default chart.
- **Visible difficulties**: A `난이도N` number must be set for that difficulty to appear on the song select screen. Writing only `난이도N bms` logs a warning.
- **Host song**: You can use difficulties that the host song itself lacks. The game loads the host's chart asset (`<song>_map<N>`) first and then replaces notes; if the host lacks that difficulty, an available difficulty asset is substituted automatically (e.g., `0-4` has no Master).
- **Records**: Saved separately per difficulty (`record/{song folder}_{difficulty}.json`) and matched against that difficulty chart's fingerprint. Editing one difficulty does not affect records on other difficulties. Old single-file records simply won't display on difficulties where `난이도N bms` points to a different file (files are not deleted).
- **Switching charts and reverting**: Playing once on a different chart archives the old chart's record to `record/archive/{song folder}_{difficulty}.{chart fingerprint}.json`, and switching back restores it (v0.16.6).
- **File encoding**: UTF-8 is recommended for `info.txt` and BMS files, though Notepad ANSI (CP949) and Shift-JIS are also supported (v0.16.6).
- **Live reload (PC)**: Saving a `.bms` file in the song folder reloads that song's charts per difficulty. Changes to `info.txt` require restarting the game.
- **Shared settings**: Audio, `delay`, `offset`, and scene number apply per song regardless of difficulty.

### 🎨 Scene Numbers & Backgrounds (Verified 2026-10-25)

`씬번호: N` loads the game's `scene_NN` background (`GameMusicScene.LoadScene` swaps the name). Mid-song switching uses `0004NN_..._dt0.wav` notes and only works for Scenes 1–10 and 12 ([SCENE_CHANGE_NOTES.en.md](SCENE_CHANGE_NOTES.en.md)).

The game folder has background bundles (`gamescene_NN_assets_all_*.bundle`) for `01`–`12`. The table below is compiled from **the game's song config files** (`scene` field inside JSON in `config_others_assets_album*` bundles, extracted via UnityPy) and in-game verification.

> **Correction note**: Originally Scene 12 was mistakenly labeled Arknights simply because the word `Arknight` appeared inside the bundle. Scene 12 is actually **Jade Land** (verified in-game 2026-10-25). Never guess a theme solely from strings inside a bundle.

| Scene | Official Songs Using It (from Config) | Notes |
| --- | --- | --- |
| 1–6 | Most standard songs (1: 209 songs, 2: 86, 3: 67, 4: 47, 5: 144, 6: 31) | Scene 5 is Candy-themed and includes the Christmas variant (`scene_05_christmas`) in the same bundle (see below) |
| 7 | `29-0`–`29-5` (Groove Prayer, FUJIN Rumble, etc.) | |
| 8 | Touhou songs (`42-*`, `55-*`, etc., 30 songs) | Bad Apple monochrome mode is triggered by song UID, not scene/options (see below) |
| 9 | `48-*` (glory day, OBLIVION, etc., 15 songs) | |
| 10 | Hatsune Miku & Vocaloid songs (`66-*`, `70-*`) | Has **both Miku and Rin/Len variants** (see below). Bundle includes Rin/Len stage sprites (`s10_len`, `s10_kaito`, `s10_flag_rin`, `s10_guitar_rin`) and Scene 10 enemy skeletons have `Miku`/`RinLen` skins |
| 11 | `72-0` only (P E R O P E R O 兄☆貴☆乱☆舞, special song with only Hard `?`) | **Not in the official theme list.** Only this song uses `scene_11` in config, and `gamescene_11` (~370 KB, much smaller than others) exists. A prior guess calling it "LEN Stage" from object names (`Kagamine`, `Len`, `Kaito`, `AnimMiku`) lacked strong evidence and was removed |
| 12 | `84-0` (喵斯摇), `87-5` (大家好) | **Jade Land** (in-game verified) |
| 13 | `93-0` (Serve, Sushi, Serve!) | No `gamescene_13` bundle exists. Being a Dave the Diver track, likely uses `gamescene_dave` (unverified). Not in the mod's mid-song scene-switch table |

**Arknights is not a scene number.** Arknights songs (`59-*`, `82-*`) use ordinary scenes like 1, 2, or 4 in config. Arknights presentation like the `OPERATION` card is triggered by the song's **album** (`music_package_59` / `music_package_82`) ([ARKNIGHTS_SCENE_INTRO.en.md](../experiments/ARKNIGHTS_SCENE_INTRO.en.md)).

**Scene 10 Miku vs. Rin/Len Variants (ISIL verified)**: `SpineActionController.CryptonSceneInit` defaults Scene 10 enemy skeletons to the `Miku` skin and switches to `RinLen` when:

- Selected character is Miku (Character ID 25) → always Miku variant
- Otherwise, if the song is in `DBMusicTagDefine.IsRinLenEggSong` (`70-0`, `70-1`, `70-2`, `70-3` — the 4 Kagamine tracks) or selected character is Rin/Len (Character ID 26) → Rin/Len variant

This applies to enemy skins; we have not yet traced what swaps background stage images (`s10_len`, etc.). Custom songs (`1999-*`) are not in that list, so they are expected to show the Rin/Len variant only when played with Rin/Len (unverified in-game).

**Bad Apple Monochrome Mode (ISIL re-verified 2026-10-25)**: Not a toggleable option.

- `DBTouhou.AwakeInit` sets `isBadApple = (DBBattleStage.m_MusicUid == "42-0")` during battle prep (`42-0` = Bad Apple!! feat. Nomico). This is the only caller of `set_isBadApple`; no settings screen or other code changes it.
- When true, `GameMainSpecialLogic.BadAppleLogic`, `FeverEffectManager.InvokeBadAppleFever`/`InitFeverBadApple`, and over 20 `TouhouLogic.ReplaceBadApple*` calls convert background (`scene_08` → `scene_touhou_black`), effects, long-note/catch colors, fever, character, elfin, and boss visuals to monochrome.
- Except for a fixed list (`fx_hp_ground`, `dust_fx`, `girl_fx_atk_*`, `hp_on_note`, etc.), `TouhouLogic.ReplaceBadAppleString` **appends `_touhou_black` to asset names**. Notes or effects lacking monochrome variants may fail to load.
- `isTouhouEasterEgg` in the same function is a separate Easter egg triggered when playing a danmaku chart (`SpecialSongManager.IsBarrageBms`) with a Touhou character (`DBSkill.isTouhouRole`).
- **Enabling it in custom charts**: Virtual songs (`1999-*`) cannot trigger it. However, using `uid: 42-0` in `info.txt` via the `ExperimentHost` path keeps the selected song UID as `42-0`, which should enable monochrome. Unverified in-game, and subject to both the `_touhou_black` asset naming issue and host-mode records bypassing save cleansing.

**April Fools Background & Bird Enemies**: When the PC date is **April 1**, `BattleHelper.isFool` becomes true (ISIL verified) and the game loads `_fool` background bundles (`gamescene_NN_fool_*`) and `FoolEnemyController`, turning enemies into birds. Bundles exist for all 01–12. Which function selects `_fool` has not yet been traced.

**Christmas Background Has No Separate Scene Number.** The game's `GameMusicScene.SceneFestival("scene_05")` switches to `scene_05_christmas` only when (ISIL verified, re-checked 2026-11-11):

- PC date is December 24 or 25 (checks `DateTime.Now` directly, bypassing `BattleHelper.isChristmas`), or
- Current song UID is `43-68`, `0-47`, or `38-1`.

Because `LoadScene` calls this for both the initial scene and mid-song scene-switch targets, switching to Scene 5 mid-song also activates the Christmas variant. Bosses work the same way: `Boss.BossFestival("0501_boss")` returns `0501_boss_christmas` if `BattleHelper.isChristmas` is true or UID is `0-47`/`38-1`.

By default, custom songs (`1999-*`) only turn Christmas on Dec 24–25. The mod adds three override paths (`ChristmasFestivalPatch.cs`):

| Method | Scope | What Changes |
| --- | --- | --- |
| `크리스마스 배경 = 활성화` in `info.txt` | Only that custom song (global `ForceChristmas` is blocked from leaking into custom songs) | Scene 5 background, Boss 5, note skins (`skin test/note/`) |
| `공식곡에서도 크리스마스 적용하기 = true` in `save custom key/config.txt` | Official songs only | Scene 5 background, Boss 5 (note skins and `isChristmas` unchanged) |
| `ForceChristmas = true` in `MelonPreferences` (`[muse-dash-custom-chart-features]` in `UserData/MelonPreferences.cfg`) | Official songs + global `BattleHelper.isChristmas` checks | Official song background, boss, note skins + everything checking `BattleHelper.isChristmas` (`GameInit.SpecialLogic`, `ItemManager.ChristmasItemLogic`, `MainManager.InitLoading`) |

`ForceChristmas` defaults to off since it was built as a test toggle to inspect Christmas visuals before Dec 24. Per-song `info.txt` leaves `isChristmas` untouched so unrelated things like items and loading screens aren't altered globally.

Other bundles (`_cy`, `_fool`, `dave`, `touhou_black`) also exist, but cannot be selected via integer `씬번호` (`씬번호` only builds `scene_NN`).

---

## 📊 3. Writing & Mapping BMS Chart Files (`.bms`)

Inside each song folder, the mod prioritizes `chart.bms`, `main.bms`, and `test.bms` in that order, falling back to the first `.bms` file found.

Summary of `#WAVxx` resource declarations and note type mapping (for full details, see [BMS Parsing & Mapping Guide](BMS_PARSING.en.md)):

### Relationship Between WAV Filenames and In-Game Notes
Filenames in `#WAVxx` for `.bms` files authored with the dedicated Muse Dash BMS editor follow this convention (ordinary 2-char BMSE/iBMSC editors cannot output 3-char Base36 cells `000`–`ZZZ`):
- Format: `[6-digit UID]_[designer description]_dt[time offset].wav`, such as **`011001_일반 지상 노멀_dt1.48.wav`**.
- **6-Digit UID (`zzxxyy` structure)**:
  - First 2 digits (`zz`): Scene family (e.g., `05` ➡️ `scene_05`).
  - Middle 2 digits (`xx`): Core code determining **Note Type**:
    - `10`/`11`/`12`: Normal single-hit notes
    - `02`: Long note (start and end points must use matching pairs of the same WAV code)
    - `03`: Gear obstacle
    - `04`: Sandbag (multi-hit)
    - `06`/`07`/`08`: Boss projectile
    - `09`: Boss gear obstacle
    - `17`: Ghost note
  - Last 2 digits (`yy`): Lane and direction:
    - `01` Ground normal, `04` Air normal, `07` Ground Up, `10` Air Up, `13` Ground Down, `16` Air Down
    - Adding +1 / +2 selects Speed 2 / Speed 3 on the same lane & motion (e.g., `02` = Ground normal Speed 2). `dt` varies with speed → [NOTE_SPEED_DT.en.md](../experiments/NOTE_SPEED_DT.en.md)
- **Special Prefabs (Hearts, Music Notes)**:
  - `0002` prefix creates a healing Heart note with SFX set to `sfx_hp`.
  - `0003` prefix creates a score Music Note with SFX set to `sfx_score`.

---

## 🎵 4. Audio (BGM), Video (BGA) & Cover (`cover.png`) Injection Specs

### ① Custom BGM (`.ogg`)
- **Format**: Must be **OGG Vorbis**.
- **Search priority** (song folder and subfolders, case-insensitive):
  1. An OGG file whose stem matches the song folder's config `.txt` (e.g. `hwa info.txt` → `hwa info.ogg`).
  2. An OGG file containing `bgm`, `battle`, `music`, or `song` in its filename.
  3. The first OGG file alphabetically in the folder.
- **Song select previews use the exact same rule and file** (`SongAudioFiles`). Previously, previews had a separate rule (`demo` keyword, ignoring txt filename matching), which could play a different file in folders with multiple OGGs.
- **Behavior**: Loaded asynchronously via Unity `UnityWebRequest` (`DownloadHandlerAudioClip`, streaming) and assigned to loop on **the game's original BGM AudioSource (`AudioManager.bgm`)** (since 6.7.0, the game's reference is preferred over name scanning; see [CHECKLIST.en.md](CHECKLIST.en.md)). Only if that reference cannot be obtained does it fall back to name search or create a dedicated `"HwaBattleBgmSource"`.

### ② Custom BGA Video (`.mp4`)
- **Format**: **MP4 (H.264)** recommended.
- **Search order**: First MP4 file alphabetically in the folder.
- **Behavior**:
  - Dynamically builds a flat quad mesh `"VideoBackgroundQuad"` under the in-game camera.
  - Computes camera `aspect` and `orthographicSize` in real time to fill the screen completely.
  - Applies an `Unlit/Texture` shader material and plays video via `VideoPlayer` Material Override.
  - Sorting layer is `Default`, order `-22`. It covers scene backgrounds (order ≤ -27) and fever background effects (≤ -23), while character shadows (-21), pets (-20), characters, notes, and UI render above it. Scene 12's front lighting (`s12_light_near`) and order-0 foreground props also remain above the BGA.
  - **Video audio is muted by default** (`VideoPlayer.audioOutputMode = None`). Even if an MP4 contains audio, only the BGM (`.ogg`) plays. To hear the MP4's audio for sync checks, set `시네마소리=true` in `save custom key/config.txt` (applied on next song start, `Direct` output). When enabled, even tens of milliseconds of offset between video audio and BGM sounds like a double-track echo. `HwaSyncManager` handles BGM alignment and ±15% speed tracking regardless of this setting.

> [!TIP]
> **Pause / Resume**:
> On game Pause / Resume, **the mod pauses and resumes the video (`VideoPlayer`) in sync.** Because custom BGM is loaded into the game's `AudioManager.bgm` source, the game handles pausing it automatically. The mod's own BGM pause logic only runs on the fallback `"HwaBattleBgmSource"`.

### ③ Custom Cover Image (`cover.png`)
- **Filename**: Exactly **`cover.png`** inside the song folder.
- **Format**: PNG recommended (JPG also decodes). **Square** recommended (e.g., `360×360`, `1024×1024`, `2048×2048`).
- **Optional**: If absent, the host song's cover is shown with no errors.
- **Where it applies**: A single `cover.png` is injected into all 3 places:
  1. Song cell cover in the song list (`ImgCover`)
  2. Album disc on the song select / stage screen (`m_StageImg`)
  3. Cover on the result report card (`imgCover`)
- **Behavior**: `CoverImageManager` decodes `cover.png` into `Texture2D`/`Sprite` and maintains an **LRU cache of up to 64 songs**, immediately releasing native `Sprite`/`Texture2D` assets evicted from cache to prevent VRAM leaks over long sessions. UIDs with missing files or decode failures are negatively cached to eliminate redundant I/O.

### ④ Note Skins (`skin test/note/`, added 2026-11-11, verified in Scene 04)

> [CUSTOM_SKIN_GUIDE.en.md](CUSTOM_SKIN_GUIDE.en.md) is the authoritative guide on creation and the **scaling convention**. Summary below:

- **Location**: `skin test/note/{name}/` under game root. Character skins live in `skin test/character/{name}/` (legacy `skin test/{name}/` is still read).
  Applies **only to songs with Christmas enabled** (`크리스마스 배경 = 활성화`, see the "Christmas Background" table above). Official songs and non-Christmas custom songs use original notes.
- **Files**: Three files exported from Spine 3.8 editor as **JSON**: `{name}.json`, `{name}.atlas`, `{name}.png`. Binary `.skel` cannot be loaded.
- **Naming**: Must match **the original skeleton name being replaced**. To replace `0411_road_SkeletonData` (Scene 04 bundle), place `skin test/note/0411_road/0411_road.*`. Importing the original in Spine and exporting preserves this name automatically. Because multiple note prefabs (speeds 1–3, up/down, etc.) share one skeleton, all of them update together.
- **Scale**: Same convention as character skins. Importing an original `.skel` into Spine halves coordinates, so the mod loads skins at **2×** the original asset `scale` (Scene 04/05 notes: `0.005` → `0.01`, matching the character injector's fixed `0.01`). Do not alter import scale.
- **Animation names**: Original animation names (`in_nor_44`, `out_p`, `out_g`, etc.) must not be deleted or renamed. If even one animation requested by a note is missing, the mod **skips skinning that note** and logs the missing name (`[NoteSkin] ... 애니메이션이 없어 원본 노트를 씁니다`). See [NOTE_SKIN_INJECTION.en.md](../experiments/NOTE_SKIN_INJECTION.en.md) Section 2.
- **Toggle**: Follows `EnableSpineSkin` in `MelonPreferences` (same as character skins).
- **Long-note bodies** use textures rather than Spine and are not replaced by this system.
- Editing files while the game is running reloads them on the next song load.

---

## 🎮 5. In-Game Play Walkthrough

Once all resources are placed, play using these steps:

1. **Build**: Run `build.bat` to compile the mod and copy it to Muse Dash's `Mods/` directory. (If your game is not at the default `H:\muse dash hwa`, set the `GAME_PATH` environment variable or `-p:GamePath=`; see [README.en.md](../../README.en.md#-quick-start-build-and-install).)
2. **Launch Game**: Start Muse Dash and enter the song select screen.
3. **Select Tag**: In the left category tabs, pick **"실험 모드 (Experiment Mod)"**, whose icon is intercepted and replaced with an embedded mod resource.
4. **Select Album**: Click the virtual album **"실험 앨범 (UID: 1999-0)"** inside Experimental Mode.
5. **Select Song & Play**:
   - As many songs as you configured under `hwa/` appear as `1999-1`, `1999-2`, ...
   - Pick a song and press Play.
   - BGM loads, video BGA plays in the background, and notes parsed from the BMS chart appear in-game.

---

## 🔍 6. Gimmick Notes (Screen Effects · Hide · Freeze · Auto-Hit · Quiz)

All 45 gimmick & quiz notes (`000501`–`001102`) from the official game can be used directly by starting `#WAV` filenames with their 6-digit UID. See [GIMMICK_NOTES.en.md](GIMMICK_NOTES.en.md) for the full table and rules, and [SCENE_CHANGE_NOTES.en.md](SCENE_CHANGE_NOTES.en.md) for mid-song background switching (`0004yy`).

Custom questions (`questions.txt`/`quiz.txt`) for `84-0` are documented in the [Quiz Battle section of GIMMICK_NOTES.en.md](GIMMICK_NOTES.en.md#quiz-battle-2025-april-fools).
