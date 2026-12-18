[한국어](../../docs/inferred_game_code/SaveDataManager_Reconstruction.md) · [English](SaveDataManager_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/SaveDataManager_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/SaveDataManager_Reconstruction.md)

> This is a translation of the Korean document.

# DataManager & Save System Inferred Method Body Reconstruction

> [!WARNING]
> **This is a speculative document.** The bodies of `Save()`/`Load()` (serialization method, encryption, save path) are pseudocode rather than measurements ([notice](README.md)). Only the mod's cleansing logic (`CleanIDataList`/`CleanStringList`) is copied from actual code ([DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs)).
> **Correction**: The actual save file is not `game.sav`, but `%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav`, synced via Steam Cloud ([LOGGING_AND_TROUBLESHOOTING.md](../guides/LOGGING_AND_TROUBLESHOOTING.md#save-data-location-and-progress-reset)). `Application.persistentDataPath` (`…\LocalLow\PeroPeroGames\MuseDash`) only holds logs/caches. What the mod hooks is not `SaveDataManager`, but **`DataManager.Save`**. The cleansing target is the single `1999-` prefix (`CustomContentIds.IsVirtualContent`).

`Il2CppAssets.Scripts.PeroTools.Nice.Datas.DataManager` and `Il2CppPeroPeroGames.GlobalSave.SaveDataManager` are the persistent storage managers that encrypt, save to disk in JSON/binary, and restore *Muse Dash* player progress (achievements, song high scores, recent play records `highest` and `recentPassLevelData`, per-difficulty clears `easy_pass`, `hard_pass`, `master_pass`, unlocked items).

---

## 🏗 Inferred Class Structure (Inferred Field Layout)

```csharp
namespace Il2CppAssets.Scripts.PeroTools.Nice.Datas
{
    public class DataManager : Il2CppSystem.Object
    {
        public static DataManager instance;

        // [Inferred member fields and hierarchy]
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

## 🔍 Reconstructed Method Bodies

### 1. `Save()`
**Related patch**: [DataManager_Save_Patch](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs#L16-L330)
**Reverse-inference description**: Iterates over the in-memory `datas` collections (Account, Task, IAP, Achievement), serializes them into a JSON/AES byte array, and writes them to the local `.sav` file.

```csharp
public void Save()
{
    // [Inferred method body]
    // Mod Harmony Prefix (DataManager_Save_Patch.Prefix)
    // precisely cleanses custom/virtual chart ("1999-" prefix) records beforehand.

    if (this.datas == null) return;

    // 1. Convert datas collection to embedded JSON / BSON object form
    string jsonString = JsonMapper.ToJson(this.datas);

    // 2. Encrypt save data (AES or custom XOR key handling)
    byte[] encryptedData = SecurityUtils.EncryptSaveData(jsonString);

    // 3. Synchronous/asynchronous file write (Correction: see notice above for actual path; not persistentDataPath\game.sav)
    string savePath = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "game.sav");
    System.IO.File.WriteAllBytes(savePath, encryptedData);
}
```

---

### 2. `Load()`
**Reverse-inference description**: Reads data from the save file, decrypts it, and restores it into the in-memory `datas` collection.

```csharp
public void Load()
{
    // [Inferred method body]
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

### 3. `CleanIDataList()` & `CleanStringList()` (Save Pollution Prevention Guard)
**Reverse-inference description**: Logic executed in the Harmony Prefix to check for virtual UIDs so custom chart UIDs inside `Achievement.highest` and `recentPassLevelData` are not saved and do not pollute the vanilla database.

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
