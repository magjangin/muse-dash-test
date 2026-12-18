[한국어](../../docs/experiments/ARKNIGHTS_SCENE_INTRO.md) · [English](ARKNIGHTS_SCENE_INTRO.md) · [日本語](../../docs-ja/experiments/ARKNIGHTS_SCENE_INTRO.md) · [简体中文](../../docs-zh-CN/experiments/ARKNIGHTS_SCENE_INTRO.md)

> This is a translation of the Korean document.

# Arknights-Themed "OPERATION" Intro (Research Only)

Research notes on how the `OPERATION 0-2 / ManiFesto:` title card shown at the start of Arknights songs is triggered. **No mod code was modified.**

> **Correction note**: Originally this document wrote that the card belonged to `씬번호: 12`, which was wrong. Scene 12 is Jade Land (verified in-game), while Arknights songs actually use ordinary scenes like 1, 2, or 4 in config. The Arknights presentation is enabled by **album**, not by scene (Section 2-1).

- Survey date: 2026-10-25, Game 6.7.0 (IL2CPP)
- Method: Read the bodies of `ArkNightGameSceneStartControl`'s `.ctor` / `Start` / `Update` via Cpp2IL ISIL, and checked field offsets in `cpp2il_out` via `ilspycmd -t ArkNightGameSceneStartControl`.

---

## 1. Responsible Class

`ArkNightGameSceneStartControl` (`Assets/Scripts/GameCore/GameObjectLogics/ExtraControl/`)

| Field | Offset | Purpose |
| --- | --- | --- |
| `gaussionDuration` (float) | `0x18` | Background blur intensity |
| `m_LevelTMP` (TextMeshProUGUI) | `0x20` | Large center text `0-2` |
| `m_SongNameTMP` (TextMeshProUGUI) | `0x28` | Song name below `ManiFesto:` |
| `m_SongInfo` (RectTransform) | `0x30` | Text group layout |
| `m_StartBg` (Image) | `0x38` | Blurred background image |
| `m_BgMat` (Material) | `0x40` | Blur shader material |
| `m_SongUidDic` (Dictionary<string, string>) | `0x48` | Song UID → Operation number |

## 2. Behavior (ISIL Verified)

**The constructor** populates `m_SongUidDic` with the two batches of Arknights collab songs:

| Song UID | Operation Number |
| --- | --- |
| `59-0` – `59-7` | `0-1` – `0-8` |
| `82-0` – `82-8` | `1-1` – `1-9` |

**`Start()`**

```
music = GlobalDataBase.dbMusicTag.CurMusicInfo();
if (m_SongUidDic.TryGetValue(music.uid, out level)) m_LevelTMP.text = level;   // e.g., 59-1 → "0-2"
else                                                 m_LevelTMP.text = music.uid; // falls back to raw uid if unlisted
m_SongNameTMP.text = music.GetLocal(...).name;       // song title
LayoutRebuilder.ForceRebuildLayoutImmediate(m_SongInfo);
```

**`Update()`**: Every frame calls `m_BgMat.SetFloat("_Size", gaussionDuration)` to update background blur. `gaussionDuration` appears animated externally (not verified statically).

The `OPERATION` text, red stripe, and background `MUSE DASH` text do not appear in code and look baked into the prefab artwork.

## 2-1. Where Arknights-Song Status Is Decided (ISIL Verified)

- `StageBattleComponent.EnterGameBattle()` calls `GlobalDataBase.dbOther.CheckIsArkNightSong()` upon entering battle.
- `DBOther.CheckIsArkNightSong()` sets `IsArkNightSong = true` if the current song's album (`DBConfigAlbums.GetAlbumInfoByMusicInfo(CurMusicInfo())`) has UID `music_package_59` or `music_package_82`.
- Consumers reading this flag include `PnlVictory2dManager.Init` (result screen) and `ChangeScoreValue.InitUi` (score UI). Where the intro card (`ArkNightGameSceneStartControl`) itself gets enabled has not yet been traced.
- Dedicated Arknights loading screens also exist (`loadinginterlude_assets_interlude_arknights_1~4` bundles).

## 3. Expected Behavior on Custom Songs (Inferred, Unverified In-Game)

- Because custom songs belong to the mod's virtual album (`1999-0`), `IsArkNightSong` is `false`, so **regardless of scene number, neither this card nor the Arknights result screen will appear**.
- Even if the card were forced on, custom song UIDs (`1999-N`) aren't in the operation dictionary so `1999-N` would show verbatim in the center, while the song title would show the custom title thanks to the mod's `MusicInfo.GetLocal` hook.

## 4. If We Were to Customize It (Design Sketch Only)

- Operation number: In an `ArkNightGameSceneStartControl.Start` Postfix for custom songs, overwrite `m_LevelTMP.text` with a new field from `info.txt` (e.g., `작전번호: 2-1`), or populate `1999-N → value` into `m_SongUidDic` in a Prefix so game code uses it natively. Injecting into the dictionary touches less game flow.
- Related Arknights elements on the same theme include Amiya-specific `ArkNightsAmiyaFeverManager` and `ArkNightsAmiyaBattleSubControl` (`Character_22`). Because those belong to character skills, we leave them untouched ([CHARACTER_SKILL_LOGIC.md](CHARACTER_SKILL_LOGIC.md)).
