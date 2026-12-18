[한국어](../../docs/experiments/HIDDEN_SHEET_LOGIC.md) · [English](HIDDEN_SHEET_LOGIC.md) · [日本語](../../docs-ja/experiments/HIDDEN_SHEET_LOGIC.md) · [简体中文](../../docs-zh-CN/experiments/HIDDEN_SHEET_LOGIC.md)

> This is a translation of the Korean document.

# Hidden Sheet Logic — ISIL Disassembly Notes

These are notes read from ISIL detailing when the game unlocks hidden charts, what it modifies once unlocked, and which chart it loads when played.
**This was investigation only.** Nothing has been applied to mod code, and no in-game measurements have been taken.

- Investigation date: 2026-11-08
- Game: Muse Dash 6.7.0 (`H:\muse dash hwa`, Il2Cpp)
- Sources
  - ISIL: `Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil` → `IsilDump/Assembly-CSharp/SpecialSongManager.txt`, `SpecialSongManager_NestedType___c__DisplayClass41_0.txt`, `Assets/Scripts/UI/Panels/PnlStage.txt`, `StageBtnPlaySpecial.txt`
  - Field offsets: `ilspycmd -t <Type>` on `cpp2il_out/Assembly-CSharp.dll`

Uncertain interpretations are marked **(inferred)**.

---

## 1. Types and Fields Involved

### `HideMusicInfo` (Row of `DBConfigHideMusic`, loaded from server/config)

| Offset | Field | Meaning |
|---|---|---|
| 0x20 | `musicUid` | Song uid |
| 0x28 | `invokeType` | Trigger type. `HideMapInvokeType`: `0` None, `1` LongPress (long-pressing the album cover/jacket), `2` DifficultySwitch, `3` MultiClick, `4` Other |
| 0x2C | `diffIndex` | Difficulty slot where the hidden chart attaches (`1` Easy, `2` Hard, `3` Master) |
| 0x30 | `hideShowMaster` | (Unused in this traced code path) |
| 0x34 | `changedIndex` | Actual chart index to load. Usually `4` → `<song>_map4` |
| 0x38 | `handleType` | Post-trigger handling mode. `0` uses per-song hardcoded branches; non-zero uses the generic path (Section 6) |

`DBConfigHideMusic`: `m_Items` (`0x38`, `List<HideMusicInfo>`), `m_HideMusicObjectMapping` (`0x40`, uid → `HideMusicInfo`).

### `SpecialSongManager.HideBmsInfo` (Runtime Copy Created by the Manager)

| Offset | Field | Value |
|---|---|---|
| 0x10 | `musicUid` | |
| 0x18 | `triggerDiff` | `HideMusicInfo.diffIndex`. `-1` means any difficulty |
| 0x20 | `extraCondition` | `Func<bool>` |
| 0x28 | `resultMapName` | Replacement chart asset name to load |
| 0x30 | `m_HideDiff` | `HideMusicInfo.changedIndex` |

Constructor: `HideBmsInfo(string musicUid, int triggerDiff, int hideDiff, string resultMap, Func<bool> extraCondition = null)`

### Key Fields on `SpecialSongManager`

| Offset | Field | Usage |
|---|---|---|
| 0x28 | `m_HideBmsInfos` | uid → `HideBmsInfo` |
| 0x30 | `m_ConfigHideMusic` | `DBConfigHideMusic` |
| 0x40 | `m_RecordChangedValue` | Difficulty switch history string (`DifficultySwitch`) |
| 0x48 | `m_IsInvokeHideDic` | uid → unlocked flag |
| 0x50 | `m_PrevMusicUid` | Reference song for multi-click counter |
| 0x5C | `m_ClickTglIndex` | Reference difficulty tab for multi-click counter |
| 0x60 | `m_DiffTglClickCount` | Multi-click count |
| 0x68 | `m_GameInTime` | Date-event evaluation timestamp (`DateTime.Now` in `InitHideBmsInfoDic`) |

---

## 2. Data Preparation — `InitHideBmsInfoDic()`

1. Calls `InitManager()` and stores `m_GameInTime = DateTime.Now`.
2. Returns immediately if `m_HideBmsInfos` already exists. Built only once.
3. Iterates `m_ConfigHideMusic.m_HideMusicObjectMapping` per song:
   - Skips if **both** `diffIndex` and `changedIndex` are **`-1`**.
   - `musicInfo = DBMusicTag.GetMusicInfoFromAll(uid)`
   - `resultMapName = string.Format("{0}{1}", musicInfo.mapName, changedIndex)` → e.g. `xxx_map` + `4`
   - `extraCondition` = `<>c__DisplayClass41_0.<InitHideBmsInfoDic>b__2`
   - Inserts `new HideBmsInfo(uid, diffIndex, changedIndex, resultMapName, extraCondition)` into the dictionary.
4. Directly adds two date-event songs in code:

| uid | triggerDiff | hideDiff | resultMap | extraCondition |
|---|---|---|---|---|
| `4-5` | `2` (Hard) | `4` | `goodtek_map4` | `b__41_0`: `m_GameInTime` is **April 1** |
| `8-3` | `-1` (any) | `4` | `sweet_witch_girl_map4` | `b__41_1`: `m_GameInTime` is **November 1** |

The body of `b__2` is `return __4__this.IsInvokeHideBms(pair.Key);`. It checks whether the song being iterated has already been triggered using its key.

---

## 3. Chart Swap at Play Time — `HideBmsCheck(MusicInfo selectedMusic, ref int selectedDifficulty)` → `string`

1. `InitHideBmsInfoDic()` (built once only)
2. If the global flag (`0x10` bool on the `GlobalDataBase` static field `0x38` object, **(inferred) Touhou Danmaku / Barrage mode**) is on and `DBMusicTagDefine.GetBarrageIndex(uid) >= 0`:
   `selectedDifficulty = 5`, `return null`.
3. Returns `null` if `m_HideBmsInfos.TryGetValue(uid, out info)` fails.
4. `extra = info.extraCondition?.Invoke() ?? true`
   `diffOk = info.triggerDiff == -1 || info.triggerDiff == selectedDifficulty`
5. If `extra && diffOk`, sets `selectedDifficulty = info.m_HideDiff` and returns `info.resultMapName`. Otherwise returns `null`.

In short, starting an unlocked song on the designated difficulty slot changes the difficulty number to `4` and loads `<song>_map4`.

---

## 4. Trigger Methods

### 3 `MultiClick` — `OnDiffToggleClicked(int tglIndex, bool isOn)`

Condition: current song has `invokeType == 3`, `isOn`, not yet triggered.

```
if (m_PrevMusicUid != uid) { m_DiffTglClickCount = 1; m_PrevMusicUid = uid; }
if (m_ClickTglIndex != tglIndex) { m_DiffTglClickCount = 1; m_ClickTglIndex = tglIndex; }
m_DiffTglClickCount++;
if (m_DiffTglClickCount >= 10) InvokeHideBms(music);
```

Triggered by repeatedly tapping the same difficulty tab on the same song. Immediately after resetting, `1` increments straight to `2`, so it takes **about 9 clicks**.
`OnDiffClicked(MusicInfo, int, bool)` uses the same counting logic, without checking `invokeType` (assumed filtered by the caller, **(inferred)**).

### 2 `DifficultySwitch` — `OnDifficultyChanged(sender, rev, args)`

Condition: `invokeType == 2`, not yet triggered. History is cleared when switching songs.
Each time difficulty changes, the current difficulty number is appended to `m_RecordChangedValue`, and if the history contains **`"321232123"`**, `InvokeHideBms` is called.
This corresponds to Master → Hard → Easy → Hard → Master → Hard → Easy → Hard → Master.

### 1 `LongPress` (Long-Pressing Album Cover/Jacket) — `StageBtnPlaySpecial.Update` → `HandleHideBms`

Triggered on the song-select screen when the player **holds down on the song's album cover (jacket illustration) area**.
In code, the component overlaid on the cover area is named `StageBtnPlaySpecial`, making it look like a "play button," but in practice it is a **long-press interaction on the cover (jacket)**.

- On songs where `SpecialSongManager.IsSpecialMusic()` is true, holding down on the cover area (`StageBtnPlaySpecial`) fills a circular ring gauge (`Image.fillAmount`, `btnPress`). Once full (reaches field `0x24`), `HandleHideBms` executes.
- Dragging beyond the dead distance (field `0x38`, `m_DeadDistance`) while holding cancels activation.
- The **hold duration required to fill the gauge** is serialized in the prefab rather than C# code, so it requires in-game measurement.
- `86-0`, `86-1`, `86-4` (Rotaeno collab, etc.) take a separate branch inside `HandleHideBms` with a special presentation that opens the `PnlRotaenoSpecial` panel.
- `PnlStage.OnInvokeLongPressHideBms` immediately calls `OnBtnPlayClicked()` after unlocking to enter battle directly.

### Dedicated Gestures — `InputListener()`

When the current song has not yet been triggered:
- `22-1`: `UpdateFDInput()`. Screen-quadrant-based input tracking (`RecordFDInput`, `GetScreenQuadrant`, `SetFDOperationInfo`)
- `34-5`: `UpdateXInput()`. X-shaped input (`XInputCalc`)

Detailed patterns (`m_OperationInfos`, `m_CircleData`) were not read in this pass.

### Forced Date Activation — `PnlStage.SetHideDifficulty()`

- If `BattleHelper.isFool`, calls `InvokeHideBms(4-5)`
- If `BattleHelper.isHalloween`, calls `InvokeHideBms(8-3)`

---

## 5. Activation Status — `IsInvokeHideBms(string musicUid)`

| uid | Result |
|---|---|
| `42-0` | `true` if the global flag (same flag as Section 3 item 2, **(inferred) Danmaku mode**) is on. If off, falls through to the dictionary lookup below |
| `39-0`, `0-54`, `0-56`, `0-58`, `0-60` | Always `false` |
| Others | Value of `m_IsInvokeHideDic.TryGetValue(uid)` |

`InitHideInvoke()` obtains the list of hidden songs via `DBMusicTagDefine.GetAllHiddenMusicUids(buffer, normalHide, touhou)` and populates `m_IsInvokeHideDic`.

---

## 6. Trigger Handling — `InvokeHideBms(MusicInfo musicInfo, bool forceSet = false)`

Common preamble:
1. Returns if already triggered and `!forceSet`.
2. If the Danmaku flag is on and `DBMusicTagDefine.IsContainsBarrageSong(uid)`, resets `m_DiffTglClickCount = 0` and returns.
3. Looks up `HideMusicInfo` in `m_ConfigHideMusic` mapping and sets `m_IsInvokeHideDic[uid] = true`.

### `handleType != 0` — Generic Path

```
musicInfo.AddMaskValue($"difficulty{diffIndex}", musicInfo.difficulty4);
musicInfo.SetDifficulty(diffIndex, 4);
if (handleType == 1) musicInfo.AddMaskValue($"levelDesigner{diffIndex}", musicInfo.levelDesigner4);
if (invokeType == 1) EventManager.Invoke("UI/OnSpecialsMusic", ...);
if (!forceSet)
{
    // Looks up DBConfigLocalHideMusicTip and opens PnlSpecialsBmsAsk popup (see Section 7)
}
```

Overlays the displayed level and (optionally) chart designer of the target difficulty slot with the hidden chart's values. Because it uses `AddMaskValue`, it masks without altering the original fields.

### `handleType == 0` — Per-Song Hardcoded Branches

A switch branching on uid string hash. Read branches:

| uid | Handling |
|---|---|
| `60-4` | Masks `difficulty2`, calls `SetDifficulty`, changes `selectedDiffTglIndex` |
| `43-71`, `35-4` | Masks `levelDesigner2` and `difficulty2`, calls `SetDifficulty` |
| `0-60` | `DBMusicTag.ReplaceMusic(..., "0-59")`, switches tab |
| `66-5` | Masks `difficulty3`, calls `SetDifficulty` |
| `51-4` | Fires `"UI/OnSpecialsMusic"`, appends `"2"` to audio name for `AudioManager.PlayBGM`, masks `music` |
| `0-56` | Replaces with `"0-55"` |
| `39-0` | `ReplaceMusic` with `"39-8"`, switches tab, plays BGM |
| `0-58` | Replaces with `"0-57"` |
| `0-54` | Replaces with `"0-53"` |
| `41-0` / `41-5` | Masks `difficulty2`, sets `music` to `"heracles_sp_music"` |
| `4-5`, `8-3` | Sets `difficulty1`/`difficulty3` to `"0"`, masks `difficulty2` |
| `21-2` | Looks up album localization (`GetLocalAlbumInfoByIndex`) and sets `name` to `"Irreplaceable feat.AKINO with bless4"` |

Only part of the branch-specific details (exact values put into each mask) were checked. Re-read the specific branch before using it.

---

## 7. Hidden Unlock Notice Popup (`ShowSpecialsBmsPopUp`) and mopemope (`35-4`) Easter Egg

Internal structure of the notice popup system displayed on screen when a player satisfies hidden-chart unlock conditions.

```mermaid
sequenceDiagram
    participant Player as Player (Jacket LongPress / Tab MultiClick, etc.)
    participant SSM as SpecialSongManager
    participant TipDB as DBConfigLocalHideMusicTip
    participant PTM as PnlTipsManager
    participant PopUp as ShowSpecialsBmsPopUp (PnlSpecialsBmsAsk)

    Player->>SSM: Satisfies hidden condition (invokeType trigger)
    SSM->>SSM: InvokeHideBms(musicInfo, forceSet: false)
    SSM->>TipDB: GetHideTipsByMusicUid(musicInfo.uid)
    TipDB-->>SSM: Returns string tipContent
    SSM->>PTM: instance.GetMessageBox("PnlSpecialsBmsAsk")
    PTM-->>SSM: GameObject / AbstractMessageBox
    SSM->>PopUp: Show(tipContent, musicInfo)
    alt musicInfo.uid == "35-4" (mopemope)
        PopUp->>PopUp: txtContent.color = Color.red (blood-red Easter egg!)
    else Normal hidden song
        PopUp->>PopUp: txtContent.color = m_DefTextColor
    end
    PopUp->>Player: Activates popup and displays notice message
```

### 1) `ShowSpecialsBmsPopUp` Component Structure

- **Prefab**: `PnlSpecialsBmsAsk` (UI popup box)
- **Inherits**: `AbstractMessageBox`
- **Key fields**:
  - `0x68` (`104`): `txtContent` (`Text` / `TextMeshProUGUI`)
  - `0xE9` (`233`): `byte` initialization flag
  - `0xF0` (`240`): `m_DefTextColor` (`UnityEngine.Color`, default text color)

### 2) `Show(string info, MusicInfo musicInfo)` Logic and mopemope (`35-4`) Easter Egg

ISIL reading of `ShowSpecialsBmsPopUp.txt`:

```csharp
public override void Show(string info, MusicInfo musicInfo)
{
    // 1. 안내 메시지 텍스트 세팅
    base.MessageBoxText = info;

    // 2. 모페모페(35-4) 전용 하드코딩 이스터에그 검사
    if (musicInfo != null && musicInfo.uid == "35-4")
    {
        // 모페모페의 기괴하고 그로테스크한 악곡 분위기에 맞춰 글자색을 핏빛 빨간색으로 강제 변경
        this.txtContent.color = Color.red;
    }
    else
    {
        // 일반 곡은 프리팹 원본의 기본 텍스트 색상 적용
        this.txtContent.color = this.m_DefTextColor;
    }

    // 3. 팝업창 활성화 및 표시
    base.Show();
}
```

> [!NOTE]
> `35-4` (`mopemope`) is famous for its cute flower-blooming animation abruptly turning into horror/grotesque visuals. To maximize this effect, the developers hardcoded an `if (musicInfo.uid == "35-4")` branch directly into the hidden popup text-rendering code to give it special treatment with **red text (`Color.red`)**.

### 3) Hidden Tip Data (`DBConfigLocalHideMusicTip`)

Examples of prompt strings for major songs registered in the actual game asset bundle (`config_korean_assets_hidemusictip_korean`):

| Song uid | Song Title (Reference) | Trigger Type | In-Game Prompt (`tipContent`) |
|---|---|---|---|
| `10-6` | Lights of Muse | LongPress (Cover) | `` `자켓을 꾹 눌러 숨겨진 난이도를 해금하세요.` `` ("Hold the jacket to unlock the hidden difficulty.") |
| `35-4` | mopemope | MultiClick | `` `꽃을 연속으로 터치하여 난이도를 해금하세요.` `` ("Tap the flower repeatedly to unlock the difficulty.") *(Rendered in red text!)* |
| `43-71` | XODUS | DifficultySwitch | `` `상하로 빠르게 전환하여 난이도를 해금하세요.` `` ("Switch up and down rapidly to unlock the difficulty.") |
| `60-4` | Cthugha | MultiClick | `` `난이도를 반복해서 터치하여 해금하세요.` `` ("Tap the difficulty repeatedly to unlock.") |
| `86-0` | Rotaeno Collab Song | LongPress (Cover) | Hold the jacket to enter the special presentation panel (`PnlRotaenoSpecial`) |

`DBConfigLocalHideMusicTip` is a client localization text table, and `GetHideTipsByMusicUid(uid)` looks up the song uid and returns the tip string in the corresponding language. If the song is unregistered or the string is empty, unlocking completes directly with no popup.

---

## 8. Notes When Using for Custom Songs

- For a custom song to have a hidden chart, it needs an entry in the `m_ConfigHideMusic` mapping. Because `m_HideBmsInfos` is built once and never rebuilt, to add one you must either insert a row into `DBConfigHideMusic` **before** `InitHideBmsInfoDic`, or insert directly into `m_HideBmsInfos` afterward **(inferred, untested)**.
- The replacement chart name is `musicInfo.mapName + changedIndex`. Because our mod's virtual songs use host chart assets as a template (`AGENTS.md` Section 3, `GetMusicDataFromStageInfo` Prefix), if `_map4` does not exist on the host, the same fallback handling is required.
- Since `HideBmsCheck` changes `selectedDifficulty` to `4`, per-difficulty BMS (`BmsChartSet`) and score/record keys also route to difficulty `4`.
- When judgment conditions are not explicit in the outer method, you must also inspect call paths inside compiler-generated classes (`__c__DisplayClassNN_0`).
