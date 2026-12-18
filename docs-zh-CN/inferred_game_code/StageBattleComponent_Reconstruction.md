[한국어](../../docs/inferred_game_code/StageBattleComponent_Reconstruction.md) · [English](../../docs-en/inferred_game_code/StageBattleComponent_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/StageBattleComponent_Reconstruction.md) · [简体中文](StageBattleComponent_Reconstruction.md)

> 本文档为韩语原版的翻译。

# StageBattleComponent Inferred Method Body Reconstruction

> [!WARNING]
> **本文档为推测文档。** `[推测的方法体]` 是伪代码而非实测，下文中的 `AudioMaster`、`ObjectPoolManager`、`SceneFlowController` 等调用目标可能是编撰出来的名称（[说明](README.md)）。
> **订正**：以本模组代码与[音符实验文档](../experiments/NOTE_EXPERIMENTS.md)为准，`showTick` 为 **`showTick = tick - dt`**（`dt` 为画面显示提前时间，单位为秒）。下面 `LoadMusicData()` 中的 `dt * (BPM / 240.0)` 公式没有依据。此类中实际得到确认的只有模组挂载 Hook 的位置（`Load`/`InitData`/`Pause`/`Resume`/`End`/`Exit`/`Release`/`GameRestart`），各 Hook 中执行的操作请以 [StageBattleComponentPatch.cs](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs) 为准。

`Il2CppFormulaBase.StageBattleComponent` 类是掌管 Muse Dash 游戏内战斗会话状态控制、谱面数据（`MusicData`）加载以及生命周期事件（开始、暂停、结束、重新开始、资源释放）的核心游戏内管理器。

---

## 🏗 推测的类结构 (Inferred Field Layout)

```csharp
namespace Il2CppFormulaBase
{
    public class StageBattleComponent : UnityEngine.MonoBehaviour
    {
        // [推测字段]
        private Il2CppSystem.Collections.Generic.List<MusicData> m_MusicDataList;
        private MusicData m_CurrentMusicData;
        private bool m_IsPaused;
        private bool m_IsBattleEnded;
        private float m_BattleTime;
        private string m_StageUid;

        // 生命周期及核心方法体推测
    }
}
```

---

## 🔍 核心方法体还原 (Reconstructed Method Bodies)

### 1. `LoadMusicData()`
**关联补丁**：[StageBattleComponent_LoadMusicData_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L15-L35)
**逆向说明**：接收在 `DBStageInfo` 中构建的 `MusicData` 列表，按游戏内 Tick 与时间单位排序，并构建各音符对象（`noteData`、`configData`）的预制体预加载队列。

```csharp
public void LoadMusicData()
{
    // [推测的方法体]
    if (this.m_MusicDataList == null)
    {
        this.m_MusicDataList = DBStageInfo.instance.GetRuntimeMusicData();
    }

    if (this.m_MusicDataList != null)
    {
        for (int i = 0; i < this.m_MusicDataList.Count; i++)
        {
            MusicData note = this.m_MusicDataList[i];
            if (note != null && note.noteData != null)
            {
                // (订正) 实际规则为 showTick = tick - dt。下方原文公式为无依据推测。
                // note.showTick = note.tick - (float)(note.dt * (note.bpm / 240.0));
                note.showTick = note.tick - note.dt;
                
                // 预约 Boss 事件 / 场景切换预制体
                if (note.noteData.type == NoteType.SceneToggle && note.noteData.sceneChangeNames != null)
                {
                    PreloadSceneAssets(note.noteData.sceneChangeNames);
                }
            }
        }
    }
}
```

---

### 2. `InitData()`
**关联补丁**：[StageBattleComponent_InitData_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L80-L98)
**逆向说明**：接收曲目 UID 信息，初始化关卡初始会话变量（分数、判定计数、Fever 槽、体力）。

```csharp
public void InitData()
{
    // [推测的方法体]
    this.m_BattleTime = 0f;
    this.m_IsPaused = false;
    this.m_IsBattleEnded = false;
    
    // 初始化分数与连击栏
    GameLogic.TaskStageTarget.instance.ResetScoreAndCombo();
    
    // 加载玩家角色 / 搭档技能属性
    Il2CppPeroPeroGames.GlobalSave.SaveDataManager.instance.ApplyEquippedSkill();
}
```

---

### 3. `Load()`
**关联补丁**：[StageBattleComponent_Load_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L99-L132)
**逆向说明**：资源加载完成后，准备战斗媒体状态重置、原声带、游戏内判定线 UI 组件的方法（实际的自制 BGM/BGA 注入在 Ready·Go 之后立即由 `BattleStartSyncPatch` 启动）。

```csharp
public void Load()
{
    // [推测的方法体]
    this.LoadMusicData();
    this.PrepareAudioTrack();
    this.PrepareBackgroundSpine();
    
    // 通过 Harmony Postfix 执行战斗会话状态重置与强制 Perfect 判定表升级
}
```

---

### 4. `Pause(bool pauseCoroutine)` & `Resume(bool isExit)`
**逆向说明**：暂停或恢复游戏内时间序列协程及音轨播放状态。

```csharp
public void Pause(bool pauseCoroutine)
{
    // [推测的方法体]
    this.m_IsPaused = true;
    UnityEngine.Time.timeScale = 0f;
    AudioMaster.instance.PauseBgm();
    
    if (pauseCoroutine)
    {
        this.StopAllBattleCoroutines();
    }
}

public void Resume(bool isExit)
{
    // [推测的方法体]
    if (isExit)
    {
        this.Exit();
        return;
    }
    
    this.m_IsPaused = false;
    UnityEngine.Time.timeScale = 1f;
    AudioMaster.instance.ResumeBgm();
}
```

---

### 5. `End()`, `Exit()`, `Release()`, `GameRestart()`
**关联补丁**：[StageBattleComponent Exit/Release Patches](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L172-L284)
**逆向说明**：关卡通关/死亡/强制退出时调用，执行会话清理、媒体停止、结算界面切换以及胜利流程守卫（`VictoryFlowGuard.MarkCompleted()`）。

```csharp
public void Exit()
{
    // [推测的方法体]
    this.m_IsBattleEnded = true;
    AudioMaster.instance.StopBgm();
    
    // 内存清理及归还对象池
    ObjectPoolManager.instance.ClearAllPools();
    
    // 准备切换至主菜单/选曲界面场景
    SceneFlowController.instance.ChangeScene("Music");
}
```
