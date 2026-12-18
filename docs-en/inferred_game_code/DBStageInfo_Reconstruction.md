[한국어](../../docs/inferred_game_code/DBStageInfo_Reconstruction.md) · [English](DBStageInfo_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/DBStageInfo_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/DBStageInfo_Reconstruction.md)

> This is a translation of the Korean document.

# DBStageInfo Inferred Method Body Reconstruction

> [!WARNING]
> **This is a speculative document.** `[Inferred method body]` is pseudocode rather than a measurement, and names such as `AssetBundleManager.LoadChartText`, `BMSParser.ParseToMusicDataList`, and `m_AllStageInfo` may be invented ([notice](README.md)). What is confirmed is that `SetRuntimeMusicData` is called **after** the game finishes building the vanilla note list (`musicList`), and the mod clears and refills that list in-place ([DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs), [MD2 Guide Phase 3](../muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md)). This class also has members such as `sceneDialogEvents`/`sceneDialogDictionary`/`delay` ([DIALOG_INJECTION.md](../experiments/DIALOG_INJECTION.md)).

`Il2CppAssets.Scripts.Database.DBStageInfo` is the core singleton data layer that manages all *Muse Dash* charts, song album metadata (`MusicTagMetaData`), per-difficulty data, and the runtime `musicList` parsing database.

---

## 🏗 Inferred Class Structure (Inferred Field Layout)

```csharp
namespace Il2CppAssets.Scripts.Database
{
    public class DBStageInfo : Il2CppSystem.Object
    {
        public static DBStageInfo instance;

        // [Inferred fields]
        public Il2CppSystem.Collections.Generic.List<MusicData> musicList;
        public Il2CppSystem.Collections.Generic.Dictionary<string, StageInfo> m_AllStageInfo;
        public Il2CppSystem.Collections.Generic.Dictionary<string, MusicTagMetaData> m_AllMusicTagMetaData;
        private string m_CurrentSelectUid;
        private int m_CurrentDifficulty;
    }
}
```

---

## 🔍 Reconstructed Method Bodies

### 1. `SetRuntimeMusicData()`
**Related patch**: [DBStageInfo_SetRuntimeMusicData_Patch](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs#L11-L127)
**Reverse-inference description**: Based on the selected song UID and difficulty number (Easy: 1, Hard: 2, Master: 3, etc.), loads the embedded text/JSON map (bms file data) to build `musicList`, a list of `MusicData` objects.

```csharp
public void SetRuntimeMusicData(string uid, int difficulty)
{
    // [Inferred method body]
    this.m_CurrentSelectUid = uid;
    this.m_CurrentDifficulty = difficulty;

    // 1. Look up StageInfo for the song
    StageInfo stage = this.GetStageInfoByUidAndDiff(uid, difficulty);
    if (stage == null) return;

    // 2. Load raw BMS / Json chart text
    string chartJson = AssetBundleManager.instance.LoadChartText(stage.bmsName);

    // 3. Parse BMS and build MusicData list
    this.musicList = BMSParser.ParseToMusicDataList(chartJson, stage.bpm);

    // 4. Mod Harmony Postfix (SetRuntimeMusicData_Patch) runs
    //    custom BMS / experiment note injection (ApplyExperimentChart)
}
```

---

### 2. `GetMusicInfoFromConfig()`
**Reverse-inference description**: Retrieves or loads song configuration metadata (BPM, song title, artist, connected scene parameters) from cache.

```csharp
public MusicTagMetaData GetMusicInfoFromConfig(string uid)
{
    // [Inferred method body]
    if (this.m_AllMusicTagMetaData != null && this.m_AllMusicTagMetaData.ContainsKey(uid))
    {
        return this.m_AllMusicTagMetaData[uid];
    }

    // Return default fallback metadata
    MusicTagMetaData defaultData = new MusicTagMetaData();
    defaultData.musicUid = uid;
    defaultData.name = "Unknown Music";
    defaultData.author = "Unknown Artist";
    defaultData.bpm = 120.0f;
    return defaultData;
}
```

---

### 3. `GetStageInfoByUidAndDiff()`
**Reverse-inference description**: Fetches stage configuration info (background scene name, boss name, prefab mapping) via the `{uid}_{diff}` key combination.

```csharp
public StageInfo GetStageInfoByUidAndDiff(string uid, int diff)
{
    // [Inferred method body]
    string key = uid + "_" + diff.ToString();
    if (this.m_AllStageInfo != null && this.m_AllStageInfo.ContainsKey(key))
    {
        return this.m_AllStageInfo[key];
    }
    return null;
}
```
