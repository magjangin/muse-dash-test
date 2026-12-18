[한국어](../../docs/inferred_game_code/SaveDataManager_Reconstruction.md) · [English](../../docs-en/inferred_game_code/SaveDataManager_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/SaveDataManager_Reconstruction.md) · [简体中文](SaveDataManager_Reconstruction.md)

> 本文档为韩语原版的翻译。

# DataManager & Save System Inferred Method Body Reconstruction

> [!WARNING]
> **本文档为推测文档。** `Save()`/`Load()` 的方法体（序列化方式、加密、保存路径）是伪代码而非实测（[说明](README.md)）。只有模组的净化逻辑（`CleanIDataList`/`CleanStringList`）抄自实际代码（[DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs)）。
> **订正**：实际存档文件不是 `game.sav`，而是 `%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav`，并通过 Steam Cloud 同步（[LOGGING_AND_TROUBLESHOOTING.md](../guides/LOGGING_AND_TROUBLESHOOTING.md#存档数据位置与进度重置)）。`Application.persistentDataPath`（`…\LocalLow\PeroPeroGames\MuseDash`）里只有日志和缓存。模组 Hook 的目标不是 `SaveDataManager`，而是 **`DataManager.Save`**。净化目标只有 `1999-` 前缀这一个（`CustomContentIds.IsVirtualContent`）。

`Il2CppAssets.Scripts.PeroTools.Nice.Datas.DataManager` 与 `Il2CppPeroPeroGames.GlobalSave.SaveDataManager` 类是将 *Muse Dash* 的玩家进度（成就、曲目最高分、近期游玩记录 `highest`、`recentPassLevelData`、各难度通关 `easy_pass`、`hard_pass`、`master_pass`、解锁道具）以磁盘 JSON/二进制形式加密保存并还原的持久化存储管理器。

---

## 🏗 推测的类结构 (Inferred Field Layout)

```csharp
namespace Il2CppAssets.Scripts.PeroTools.Nice.Datas
{
    public class DataManager : Il2CppSystem.Object
    {
        public static DataManager instance;

        // [推测的成员字段与层级结构]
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

## 🔍 核心方法体还原 (Reconstructed Method Bodies)

### 1. `Save()`
**关联补丁**：[DataManager_Save_Patch](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs#L16-L330)
**逆向说明**：遍历内存中的 `datas` 集合（Account、Task、IAP、Achievement），序列化为 JSON/AES 磁盘字节数组并写入本地 `.sav` 文件。

```csharp
public void Save()
{
    // [推测的方法体]
    // 在模组 Harmony Prefix (DataManager_Save_Patch.Prefix) 中
    // 事先精准净化自定义/虚拟谱面 ("1999-" 前缀) 记录。

    if (this.datas == null) return;

    // 1. 将 datas 集合转换为内置 JSON / BSON 对象形式
    string jsonString = JsonMapper.ToJson(this.datas);

    // 2. 存档数据加密 (AES 或自定义 XOR 密钥处理)
    byte[] encryptedData = SecurityUtils.EncryptSaveData(jsonString);

    // 3. 同步/异步写入文件 (订正：实际路径见上方说明，并非 persistentDataPath\game.sav)
    string savePath = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "game.sav");
    System.IO.File.WriteAllBytes(savePath, encryptedData);
}
```

---

### 2. `Load()`
**逆向说明**：从存档文件读取数据并解密后，还原回内存中的 `datas` 集合。

```csharp
public void Load()
{
    // [推测的方法体]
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

### 3. `CleanIDataList()` & `CleanStringList()`（防止存档污染守卫）
**逆向说明**：为防止 `Achievement.highest` 与 `recentPassLevelData` 中保存自定义谱面 Uid 而污染原版数据库，在 Harmony Prefix 中执行虚拟 Uid 检查的逻辑。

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
