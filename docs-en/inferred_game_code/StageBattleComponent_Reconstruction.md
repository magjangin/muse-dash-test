[한국어](../../docs/inferred_game_code/StageBattleComponent_Reconstruction.md) · [English](StageBattleComponent_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/StageBattleComponent_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/StageBattleComponent_Reconstruction.md)

> This is a translation of the Korean document.

# StageBattleComponent Inferred Method Body Reconstruction

> [!WARNING]
> **This is a speculative document.** `[Inferred method body]` is pseudocode rather than a measurement, and call targets below such as `AudioMaster`, `ObjectPoolManager`, and `SceneFlowController` may be invented names ([notice](README.md)).
> **Correction**: Based on this mod's code and the [Note Experiments document](../experiments/NOTE_EXPERIMENTS.md), `showTick` is **`showTick = tick - dt`** (`dt` is screen-display lead time, in seconds). The formula `dt * (BPM / 240.0)` in `LoadMusicData()` below has no basis. The only things actually confirmed on this class are the points the mod hooks (`Load`/`InitData`/`Pause`/`Resume`/`End`/`Exit`/`Release`/`GameRestart`), and [StageBattleComponentPatch.cs](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs) is the source of truth for what each hook does.

`Il2CppFormulaBase.StageBattleComponent` is the core in-game manager overseeing Muse Dash in-game battle session state control, loading chart data (`MusicData`), and lifecycle events (start, pause, end, restart, resource release).

---

## 🏗 Inferred Class Structure (Inferred Field Layout)

```csharp
namespace Il2CppFormulaBase
{
    public class StageBattleComponent : UnityEngine.MonoBehaviour
    {
        // [Inferred fields]
        private Il2CppSystem.Collections.Generic.List<MusicData> m_MusicDataList;
        private MusicData m_CurrentMusicData;
        private bool m_IsPaused;
        private bool m_IsBattleEnded;
        private float m_BattleTime;
        private string m_StageUid;

        // Lifecycle and core method body inferences
    }
}
```

---

## 🔍 Reconstructed Method Bodies

### 1. `LoadMusicData()`
**Related patch**: [StageBattleComponent_LoadMusicData_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L15-L35)
**Reverse-inference description**: Receives the `MusicData` list built in `DBStageInfo`, sorts it by in-game ticks and time units, and constructs the prefab preload queue for each note object (`noteData`, `configData`).

```csharp
public void LoadMusicData()
{
    // [Inferred method body]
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
                // (Correction) The actual rule is showTick = tick - dt. The original formula below was an unfounded guess.
                // note.showTick = note.tick - (float)(note.dt * (note.bpm / 240.0));
                note.showTick = note.tick - note.dt;
                
                // Schedule boss event / scene transition prefabs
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
**Related patch**: [StageBattleComponent_InitData_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L80-L98)
**Reverse-inference description**: Receives song UID info and initializes initial stage session variables (score, judgment counts, fever gauge, HP).

```csharp
public void InitData()
{
    // [Inferred method body]
    this.m_BattleTime = 0f;
    this.m_IsPaused = false;
    this.m_IsBattleEnded = false;
    
    // Reset score and combo board
    GameLogic.TaskStageTarget.instance.ResetScoreAndCombo();
    
    // Load player character / partner skill stats
    Il2CppPeroPeroGames.GlobalSave.SaveDataManager.instance.ApplyEquippedSkill();
}
```

---

### 3. `Load()`
**Related patch**: [StageBattleComponent_Load_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L99-L132)
**Reverse-inference description**: After resource loading completes, prepares battle media state reset, soundtrack, and in-game judgment line UI components (actual custom BGM/BGA injection starts right after Ready/Go in `BattleStartSyncPatch`).

```csharp
public void Load()
{
    // [Inferred method body]
    this.LoadMusicData();
    this.PrepareAudioTrack();
    this.PrepareBackgroundSpine();
    
    // Battle session state reset and ForcePerfect judgment table promotion via Harmony Postfix
}
```

---

### 4. `Pause(bool pauseCoroutine)` & `Resume(bool isExit)`
**Reverse-inference description**: Pauses or restores in-game time-series coroutines and audio track playback state.

```csharp
public void Pause(bool pauseCoroutine)
{
    // [Inferred method body]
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
    // [Inferred method body]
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
**Related patch**: [StageBattleComponent Exit/Release Patches](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L172-L284)
**Reverse-inference description**: Called on stage clear, death, or forced exit; performs session cleanup, media stop, result screen transition, and victory flow guard (`VictoryFlowGuard.MarkCompleted()`).

```csharp
public void Exit()
{
    // [Inferred method body]
    this.m_IsBattleEnded = true;
    AudioMaster.instance.StopBgm();
    
    // Memory cleanup and object pool return
    ObjectPoolManager.instance.ClearAllPools();
    
    // Prepare transition to main menu / song select scene
    SceneFlowController.instance.ChangeScene("Music");
}
```
