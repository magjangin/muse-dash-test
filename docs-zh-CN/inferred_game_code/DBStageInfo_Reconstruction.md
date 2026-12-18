[한국어](../../docs/inferred_game_code/DBStageInfo_Reconstruction.md) · [English](../../docs-en/inferred_game_code/DBStageInfo_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/DBStageInfo_Reconstruction.md) · [简体中文](DBStageInfo_Reconstruction.md)

> 本文档为韩语原版的翻译。

# DBStageInfo Inferred Method Body Reconstruction

> [!WARNING]
> **本文档为推测文档。** `[推测的方法体]` 是伪代码而非实测，诸如 `AssetBundleManager.LoadChartText`、`BMSParser.ParseToMusicDataList`、`m_AllStageInfo` 之类的名称可能是编撰出来的（[说明](README.md)）。已确认的事实是：`SetRuntimeMusicData` 会在游戏构建完原版音符列表（`musicList`）**之后**被调用，模组会在原地清空该列表并重新填充（[DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs)、[MD2 指南 Phase 3](../muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md)）。该类中还包含 `sceneDialogEvents`/`sceneDialogDictionary`/`delay` 等成员（[DIALOG_INJECTION.md](../experiments/DIALOG_INJECTION.md)）。

`Il2CppAssets.Scripts.Database.DBStageInfo` 类是管理 *Muse Dash* 全部谱面（Chart）、曲目专辑信息（`MusicTagMetaData`）、各难度数据以及运行时 `musicList` 解析数据库的核心单例数据层。

---

## 🏗 推测的类结构 (Inferred Field Layout)

```csharp
namespace Il2CppAssets.Scripts.Database
{
    public class DBStageInfo : Il2CppSystem.Object
    {
        public static DBStageInfo instance;

        // [推测的字段]
        public Il2CppSystem.Collections.Generic.List<MusicData> musicList;
        public Il2CppSystem.Collections.Generic.Dictionary<string, StageInfo> m_AllStageInfo;
        public Il2CppSystem.Collections.Generic.Dictionary<string, MusicTagMetaData> m_AllMusicTagMetaData;
        private string m_CurrentSelectUid;
        private int m_CurrentDifficulty;
    }
}
```

---

## 🔍 核心方法体还原 (Reconstructed Method Bodies)

### 1. `SetRuntimeMusicData()`
**关联补丁**：[DBStageInfo_SetRuntimeMusicData_Patch](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs#L11-L127)
**逆向说明**：根据选定的曲目 UID 和难度编号（Easy: 1、Hard: 2、Master: 3 等），加载内置文本/JSON 谱图（bms 文件数据），构建 `MusicData` 对象列表 `musicList`。

```csharp
public void SetRuntimeMusicData(string uid, int difficulty)
{
    // [推测的方法体]
    this.m_CurrentSelectUid = uid;
    this.m_CurrentDifficulty = difficulty;

    // 1. 查找该曲目的 StageInfo
    StageInfo stage = this.GetStageInfoByUidAndDiff(uid, difficulty);
    if (stage == null) return;

    // 2. 加载 BMS / Json 谱面原文文本
    string chartJson = AssetBundleManager.instance.LoadChartText(stage.bmsName);

    // 3. 解析 BMS 并构建 MusicData 列表
    this.musicList = BMSParser.ParseToMusicDataList(chartJson, stage.bpm);

    // 4. 在模组 Harmony Postfix (SetRuntimeMusicData_Patch) 中
    //    执行自制 BMS / 实验音符注入 (ApplyExperimentChart)
}
```

---

### 2. `GetMusicInfoFromConfig()`
**逆向说明**：从缓存查询或新获取曲目配置（BPM、曲名、艺术家、关联场景参数）元数据。

```csharp
public MusicTagMetaData GetMusicInfoFromConfig(string uid)
{
    // [推测的方法体]
    if (this.m_AllMusicTagMetaData != null && this.m_AllMusicTagMetaData.ContainsKey(uid))
    {
        return this.m_AllMusicTagMetaData[uid];
    }

    // 返回默认替代元数据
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
**逆向说明**：通过曲目 UID 与难度键组合（`{uid}_{diff}`）获取关卡配置信息（背景场景名、Boss 名称、预制体映射）。

```csharp
public StageInfo GetStageInfoByUidAndDiff(string uid, int diff)
{
    // [推测的方法体]
    string key = uid + "_" + diff.ToString();
    if (this.m_AllStageInfo != null && this.m_AllStageInfo.ContainsKey(key))
    {
        return this.m_AllStageInfo[key];
    }
    return null;
}
```
