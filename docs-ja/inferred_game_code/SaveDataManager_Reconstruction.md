[한국어](../../docs/inferred_game_code/SaveDataManager_Reconstruction.md) · [English](../../docs-en/inferred_game_code/SaveDataManager_Reconstruction.md) · [日本語](SaveDataManager_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/SaveDataManager_Reconstruction.md)

> このドキュメントは韓国語版の翻訳です。

# DataManager & Save System Inferred Method Body Reconstruction

> [!WARNING]
> **推測ドキュメントです。** `Save()`/`Load()` の本体（シリアライズ方式、暗号化、保存パス）は実測ではなく擬似コードです（[案内](README.md)）。MOD の浄化ロジック（`CleanIDataList`/`CleanStringList`）のみが実際のコード（[DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs)）を転記したものです。
> **訂正**: 実際のセーブファイルは `game.sav` ではなく `%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav` であり、Steam Cloud で同期されます（[LOGGING_AND_TROUBLESHOOTING.md](../guides/LOGGING_AND_TROUBLESHOOTING.md#セーブデータの場所と進行状況の初期化)）。`Application.persistentDataPath`（`…\LocalLow\PeroPeroGames\MuseDash`）にはログ／キャッシュのみがあります。MOD がフックする対象は `SaveDataManager` ではなく **`DataManager.Save`** です。浄化対象は `1999-` プレフィックス 1 つのみです（`CustomContentIds.IsVirtualContent`）。

`Il2CppAssets.Scripts.PeroTools.Nice.Datas.DataManager` および `Il2CppPeroPeroGames.GlobalSave.SaveDataManager` クラスは、*Muse Dash* のプレイヤー進行状況（実績、曲のハイスコア、直近プレイ記録 `highest`・`recentPassLevelData`、難易度別クリア `easy_pass`・`hard_pass`・`master_pass`、アンロックアイテム）をディスクの JSON／バイナリとして暗号化保存し復元する永続ストレージマネージャーです。

---

## 🏗 推測されたクラス構造 (Inferred Field Layout)

```csharp
namespace Il2CppAssets.Scripts.PeroTools.Nice.Datas
{
    public class DataManager : Il2CppSystem.Object
    {
        public static DataManager instance;

        // [推測されたメンバーフィールドおよび階層構造]
        public Il2CppSystem.Collections.Generic.Dictionary<string, SubData> datas;
        private string m_SaveFilePath;
    }

    public class SubData : Il2CppSystem.Object
    {
        public Il2CppSystem.Collections.Generic.Dictionary<string, Variable> fields;
    }
}
```

---

## 🔍 中核メソッドボディ復元 (Reconstructed Method Bodies)

### 1. `Save()`
**関連パッチ**: [DataManager_Save_Patch](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs#L16-L330)
**逆追跡説明**: インメモリの `datas` コレクション（Account、Task、IAP、Achievement）を走査し、JSON/AES のディスクバイト配列へシリアライズ（Serialize）してローカル `.sav` ファイルに書き込みます。

```csharp
public void Save()
{
    // [推測されたメソッドボディ]
    // MOD の Harmony Prefix (DataManager_Save_Patch.Prefix) で
    // カスタム／仮想譜面 ("1999-" プレフィックス) 記録を事前に精密浄化 (Cleanse) する。

    if (this.datas == null) return;

    // 1. datas コレクションを内蔵 JSON / BSON オブジェクト形式に変換
    string jsonString = JsonMapper.ToJson(this.datas);

    // 2. セーブデータ暗号化 (AES またはカスタム XOR キー処理)
    byte[] encryptedData = SecurityUtils.EncryptSaveData(jsonString);

    // 3. ファイルへ同期／非同期書き込み (訂正: 実際のパスは上記案内を参照。persistentDataPath\game.sav ではない)
    string savePath = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "game.sav");
    System.IO.File.WriteAllBytes(savePath, encryptedData);
}
```

---

### 2. `Load()`
**逆追跡説明**: セーブファイルからデータを読み込んで復号した後、メモリ内の `datas` コレクションへ復元します。

```csharp
public void Load()
{
    // [推測されたメソッドボディ]
    string savePath = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "game.sav");
    if (!System.IO.File.Exists(savePath))
    {
        this.InitDefaultSaveData();
        return;
    }

    byte[] encryptedData = System.IO.File.ReadAllBytes(savePath);
    string jsonString = SecurityUtils.DecryptSaveData(encryptedData);

    this.datas = JsonMapper.ToObject<Il2CppSystem.Collections.Generic.Dictionary<string, SubData>>(jsonString);
}
```

---

### 3. `CleanIDataList()` & `CleanStringList()` (セーブ汚染防止ガード)
**逆追跡説明**: `Achievement.highest` および `recentPassLevelData` 内にカスタム譜面の Uid が保存されてバニラデータベースを汚染するのを防ぐため、Harmony Prefix で仮想 Uid 検査を行うロジックです。

```csharp
private static int CleanIDataList(Il2CppSystem.Collections.Generic.List<IData> list)
{
    if (list == null) return 0;
    int removedCount = 0;

    for (int i = list.Count - 1; i >= 0; i--)
    {
        var item = list[i];
        if (item == null) continue;

        var songResult = item.TryCast<SavedSongResult>();
        if (songResult != null && CustomContentIds.IsVirtualContent(songResult.uid))
        {
            list.RemoveAt(i);
            removedCount++;
        }
    }
    return removedCount;
}
```
