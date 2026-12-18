[한국어](../../docs/inferred_game_code/DBStageInfo_Reconstruction.md) · [English](../../docs-en/inferred_game_code/DBStageInfo_Reconstruction.md) · [日本語](DBStageInfo_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/DBStageInfo_Reconstruction.md)

> このドキュメントは韓国語版の翻訳です。

# DBStageInfo Inferred Method Body Reconstruction

> [!WARNING]
> **推測ドキュメントです。** `[推測されたメソッドボディ]` は実測ではなく擬似コードであり、`AssetBundleManager.LoadChartText`、`BMSParser.ParseToMusicDataList`、`m_AllStageInfo` のような名前は創作である可能性があります（[案内](README.md)）。確認されている事実は、`SetRuntimeMusicData` がゲームがバニラのノーツリスト（`musicList`）を作り終えた**後**に呼ばれ、MOD がそのリストをその場で空にして詰め直すということです（[DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs)、[MD2 ガイド Phase 3](../muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md)）。このクラスには `sceneDialogEvents`/`sceneDialogDictionary`/`delay` といったメンバーもあります（[DIALOG_INJECTION.md](../experiments/DIALOG_INJECTION.md)）。

`Il2CppAssets.Scripts.Database.DBStageInfo` クラスは、*Muse Dash* の全譜面（Chart）、曲アルバム情報（`MusicTagMetaData`）、難易度別データ、および実行時 `musicList` 解析データベースを管理する中核シングルトンデータレイヤーです。

---

## 🏗 推測されたクラス構造 (Inferred Field Layout)

```csharp
namespace Il2CppAssets.Scripts.Database
{
    public class DBStageInfo : Il2CppSystem.Object
    {
        public static DBStageInfo instance;

        // [推測されたフィールド]
        public Il2CppSystem.Collections.Generic.List<MusicData> musicList;
        public Il2CppSystem.Collections.Generic.Dictionary<string, StageInfo> m_AllStageInfo;
        public Il2CppSystem.Collections.Generic.Dictionary<string, MusicTagMetaData> m_AllMusicTagMetaData;
        private string m_CurrentSelectUid;
        private int m_CurrentDifficulty;
    }
}
```

---

## 🔍 中核メソッドボディ復元 (Reconstructed Method Bodies)

### 1. `SetRuntimeMusicData()`
**関連パッチ**: [DBStageInfo_SetRuntimeMusicData_Patch](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs#L11-L127)
**逆追跡説明**: 選択された曲 UID と難易度番号（Easy: 1、Hard: 2、Master: 3 など）に応じて内蔵テキスト／JSON マップ（bms ファイルデータ）を読み込み、`MusicData` オブジェクトのリストである `musicList` を構成します。

```csharp
public void SetRuntimeMusicData(string uid, int difficulty)
{
    // [推測されたメソッドボディ]
    this.m_CurrentSelectUid = uid;
    this.m_CurrentDifficulty = difficulty;

    // 1. 該当曲の StageInfo 検索
    StageInfo stage = this.GetStageInfoByUidAndDiff(uid, difficulty);
    if (stage == null) return;

    // 2. BMS / Json 譜面原文テキストのロード
    string chartJson = AssetBundleManager.instance.LoadChartText(stage.bmsName);

    // 3. BMS 解析および MusicData リスト構築
    this.musicList = BMSParser.ParseToMusicDataList(chartJson, stage.bpm);

    // 4. MOD の Harmony Postfix (SetRuntimeMusicData_Patch) にて
    //    カスタム BMS／実験ノーツ注入 (ApplyExperimentChart) が実行される
}
```

---

### 2. `GetMusicInfoFromConfig()`
**逆追跡説明**: 曲設定（BPM、曲タイトル、アーティスト、コネクションシーンパラメーター）メタデータをキャッシュから検索するか新規取得します。

```csharp
public MusicTagMetaData GetMusicInfoFromConfig(string uid)
{
    // [推測されたメソッドボディ]
    if (this.m_AllMusicTagMetaData != null && this.m_AllMusicTagMetaData.ContainsKey(uid))
    {
        return this.m_AllMusicTagMetaData[uid];
    }

    // デフォルト代替メタデータの返却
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
**逆追跡説明**: 曲 UID と難易度キーの組み合わせ（`{uid}_{diff}`）を通じてステージ構成情報（背景シーン名、ボス名、プレハブマッピング）を取得します。

```csharp
public StageInfo GetStageInfoByUidAndDiff(string uid, int diff)
{
    // [推測されたメソッドボディ]
    string key = uid + "_" + diff.ToString();
    if (this.m_AllStageInfo != null && this.m_AllStageInfo.ContainsKey(key))
    {
        return this.m_AllStageInfo[key];
    }
    return null;
}
```
