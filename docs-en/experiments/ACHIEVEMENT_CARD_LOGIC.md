[한국어](../../docs/experiments/ACHIEVEMENT_CARD_LOGIC.md) · [English](ACHIEVEMENT_CARD_LOGIC.md) · [日本語](../../docs-ja/experiments/ACHIEVEMENT_CARD_LOGIC.md) · [简体中文](../../docs-zh-CN/experiments/ACHIEVEMENT_CARD_LOGIC.md)

> This is a translation of the Korean document.

# Analysis of `PnlAchCard` (Overall Achievement & Profile Card) & Offline Preservation Logic

First written: 2026-11-10  
Target game: Muse Dash (PC 6.7.0 / Android 6.8.0, Unity 2019.4.41f1, Il2Cpp)  
Basis: `Assembly-CSharp.dll` Cpp2IL RVA analysis & `IsilDump` disassembly tracing

---

## 1. Overview

The **Overall Profile & Achievement Card** opened from the in-game menu (Achievement tab, etc.) is driven by `Assets.Scripts.UI.Panels.PnlAchCard`.  
This card aggregates and renders on one screen the player's level, nickname, avatar head icon, per-difficulty clear counts (`Clear Stats`), judgment rank counts (`Rating Stats`), the 4 most recently played songs (`Latest Records`), most-used characters (`Favorite Characters`), plus custom backgrounds and sticker decorations—and supports saving a clean high-resolution screenshot with UI buttons hidden.

---

## 2. Differences Between `PnlAchCard` and `PnlReportCard`

| Category | `PnlAchCard` (Overall Profile Card) | `PnlReportCard` (Single-Song Score Report Card) |
| :--- | :--- | :--- |
| **Target Screen** | Menu Achievement section | Victory screen Download Report button |
| **Main Contents** | Account-wide stats (total clears, S/SS/SSS totals, last 4 songs, favorite characters) | Score, accuracy, combo, and leaderboard rank of the song just played |
| **Server Communication** | **0 server requests (100% pure local data)** | `GetRankFromPeroServer` (requires async server rank lookup) |
| **Offline Behavior** | **Runs completely standalone without internet or servers** | Displays rank-fetch failure text (`txtGetRankMsgFail`) offline |

---

## 3. Core Structure & Fields (`PnlAchCard`)

```csharp
namespace Assets.Scripts.UI.Panels
{
    public class PnlAchCard : BaseMessageBox
    {
        // 1. Character / Elfin / Background
        public Image imgCharacter;              // Left character illustration
        public Image imgElfin;                  // Bottom-right elfin illustration
        public Image imgBg;                     // Card background illustration
        public Image imgBgUI;                   // UI background frame
        public Image imgBgShine;                // Background highlight shine

        // 2. Basic Player Info
        public Text txtPlayerName;              // Player nickname
        public Text txtPlayerLevel;             // Player level (e.g., LV.628)
        public Image imgPlayerHead;             // Player head icon

        // 3. Clear Stats (Cleared songs per difficulty)
        public Text txtNumEasy;                 // EASY clears
        public Text txtNumHard;                 // HARD clears
        public Text txtNumMaster;               // MASTER clears

        // 4. Rating Stats (Judgment rank totals)
        public Text txtNumFC;                   // Total Full Combos
        public Text txtRedS;                    // Total pink S ranks
        public Text txtNumSilverS;              // Total silver SS ranks
        public Text txtNumGoldS;                // Total gold SSS ranks

        // 5. Latest Records (4 most recently cleared songs)
        public GameObject NewPassMusicCellRootUp;    // Top 2 song slots root
        public GameObject NewPassMusicCellRootDown;  // Bottom 2 song slots root
        public List<NewPassMusicCell> newPassMusicCells; // Individual song cells (jacket, title, difficulty stars, grade)

        // 6. Favorite Characters (Most-played characters)
        public GameObject NewFavoriteCharacterCellRoot;
        public List<NewFavoriteCharacterCell> newFavoriteCharacterCells;

        // 7. Stickers & Screenshot
        public Image imgStickerTop;             // Top-left sticker (e.g., Doctor Buro)
        public Image imgStikerDown;             // Bottom-right sticker (e.g., Silly Ghost)
        public ScreenShotSaver shotSaver;       // Screen capture saver
        public Button btnChangeBg;              // Change background button
        public Button btnChangeSticker;         // Change sticker button
        public Button btnSaveImg;               // Save screenshot button
    }
}
```

---

## 4. Data Sources & ISIL Disassembly Analysis

All data in `PnlAchCard` is extracted from local saves and manager objects without any external API calls:

### (1) Player Profile (`RefreshBgAndPlayerData`, RVA: `0x1ECF0C0`)
* **Nickname (`txtPlayerName`)**:
  Calls `ToolsMgr.GetPlayerName()` (RVA: `0x1DC52A0`).
  - Returns the account nickname if logged into an `Account`, otherwise the platform nickname (Steam, etc.) or local default.
* **Level (`txtPlayerLevel`)**:
  Converts `DataHelper.level` (local save data) to a string formatted as `"LV.{0}"`.
* **Avatar (`imgPlayerHead`)**:
  Retrieves the currently selected head sprite from `ToolsMgr.GetCurSelectedHeadImg()` (RVA: `0x1DC4BA0`).

### (2) Clear Stats (`RefreshLevelPassStatistic`, RVA: `0x1ECFBE0`)
* `DataHelper.globalAchiEasyPass` → `txtNumEasy.text`
* `DataHelper.globalAchiHardPass` → `txtNumHard.text`
* `DataHelper.globalAchiMasterPass` → `txtNumMaster.text`
* Directly displays the per-difficulty clear counts accumulated in the local save file.

### (3) Rating Stats (`RefreshLevelEvaluteUI`, RVA: `0x1ECFA30`)
* `DataHelper.fullComboMusic` → `txtNumFC.text` (Full Combos)
* `DataHelper.GetTargetEvaluateTotalNum(4)` → `txtRedS.text` (S rank)
* `DataHelper.GetTargetEvaluateTotalNum(5)` → `txtNumSilverS.text` (SS rank)
* `DataHelper.GetTargetEvaluateTotalNum(6)` → `txtNumGoldS.text` (SSS rank)

### (4) Latest Records (`RefreshNewPassRecord`, RVA: `0x1ED00A0`)
* Fetches the top 4 entries from the local recent clear queue (`DataHelper.newPassMusic`) and calls `NewPassMusicCell.Refresh(musicUid, evaluate, resultIndex)` (RVA: `0x206A1B0`).
* Inside each cell, sets jacket image (`imgCover`), song title (`longSongNameController`), difficulty star count (`starTxtValues`), and grade text (`txtGrade`).

### (5) Favorite Characters (`RefreshNewFavoriteCharacterDatas`, RVA: `0x1ECFE30`)
* Sorts per-character cumulative play counts to find the top characters and displays avatar and character name via `NewFavoriteCharacterCell.Refresh(characterUid, skinIndex)` (RVA: `0x2069F20`).

### (6) Screenshot Capture Flow (`OnClickSaveCardImg`, RVA: `0x1ECEDB0`)
```
OnClickSaveCardImg()
  ├── StartScreenShot()
  │     └── UI buttons (btnChangeBg, btnChangeSticker, btnSaveImg, etc.) SetActive(false)
  ├── shotSaver.Save()
  │     └── Encode rendered UI texture as high-res PNG and save to disk
  └── EndScreenShot()
        └── Restore hidden UI buttons via SetActive(true)
```
Thanks to this capture sequence, users get a clean finished card image with no control buttons.

---

## 5. Implications for Permanent Offline Preservation (Archive)

1. **Complete Offline Independence**:
   - `PnlAchCard` has zero lines of network-request code to begin with, and is guaranteed to run completely off the local database (`DataHelper`).
   - Therefore it runs flawlessly in Goldberg Emulator offline environments or DRM-free offline preservation setups.

2. **Future Mod Expansion Ideas (Roadmap)**:
   - **Offline Hotkey Invocation (Quick Profile Card)**:
     Without navigating deep menu trees, pressing a hotkey (e.g., `F8`) on the song select or battle pause screen could trigger `UIManager.instance.Show("PnlAchCard")` directly to open the profile card anytime.
   - **Offline Custom Nickname Hook**:
     In environments without internet or Steam, intercepting `ToolsMgr.GetPlayerName` with a Harmony Prefix can output a fixed modder nickname configured in `config.txt` (e.g., `"화영왕"`).
   - **Virtual Aggregation of Custom Song Stats**:
     Currently, to avoid polluting official saves, the mod isolates custom song clear records from the official DB (`RecordStorage`). An option could virtually add isolated custom song stats into the totals only while displaying this card.
