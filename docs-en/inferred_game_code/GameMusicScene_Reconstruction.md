[한국어](../../docs/inferred_game_code/GameMusicScene_Reconstruction.md) · [English](GameMusicScene_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/GameMusicScene_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/GameMusicScene_Reconstruction.md)

> This is a translation of the Korean document.

# GameMusicScene Inferred Method Body Reconstruction

> [!WARNING]
> **This is a speculative document.** `[Inferred method body]` is pseudocode rather than a measurement, and call targets like `EnemyPoolManager` and `AssetBundleManager.LoadScenePrefab` may be invented names ([notice](README.md)). The methods the mod actually hooks are `LoadScene`, `InitSceneEvents`, `InitTimer(Decimal)`, `PreLoadEnemy`, and `Run` (`Init()`/`OnPause()`/`OnUnPause()` below are not hook targets), and [SCENE_BACKGROUND_SWAP.md](../experiments/SCENE_BACKGROUND_SWAP.md) is the measured source of truth for scene structure and note pool recovery flow.

`Il2CppGameLogic.GameMusicScene` is the core in-game host component responsible for *Muse Dash*'s in-game 3D/2D background scenes, boss stage scene switching, Spine animation controllers, and dynamic preloading and overlay management of scene slots.

---

## 🏗 Inferred Class Structure (Inferred Field Layout)

```csharp
namespace Il2CppGameLogic
{
    public class GameMusicScene : UnityEngine.MonoBehaviour
    {
        // [Inferred member fields and collections]
        public Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject> scenes;
        public Il2CppSystem.Collections.Generic.Dictionary<string, UnityEngine.Animator[]> scenesAnimas;
        public Il2CppSystem.Collections.Generic.Dictionary<int, SceneSubControl> SceneSubCtrls;

        private int m_CurrentSceneIndex;
        private bool m_IsRunning;
    }
}
```

---

## 🔍 Reconstructed Method Bodies

### 1. `Init()`
**Related patch**: [GameMusicSceneInitPatch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicSceneInitPatch.cs)
**Reverse-inference description**: Upon entering gameplay, instantiates and initializes the current stage's base background scene (Main Scene Prefab) and boss scene slot instances.

```csharp
public void Init()
{
    // [Inferred method body]
    this.scenes = new Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject>();
    this.scenesAnimas = new Il2CppSystem.Collections.Generic.Dictionary<string, UnityEngine.Animator[]>();
    this.SceneSubCtrls = new Il2CppSystem.Collections.Generic.Dictionary<int, SceneSubControl>();

    StageInfo stage = GlobalDataBase.s_StageInfo.GetCurrentStageInfo();
    string baseSceneName = stage.sceneName;

    // Load base background object and register scene slot
    UnityEngine.GameObject baseSceneObj = AssetBundleManager.instance.LoadScenePrefab(baseSceneName);
    if (baseSceneObj != null)
    {
        UnityEngine.GameObject inst = UnityEngine.Object.Instantiate(baseSceneObj, this.transform);
        this.scenes.Add(inst);
        this.RegisterSceneAnimators(baseSceneName, inst);
    }
}
```

---

### 2. `PreLoadEnemy()`
**Related patch**: [GameMusicScenePreLoadEnemyPatch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicScenePreLoadEnemyPatch.cs)
**Reverse-inference description**: Preloads Spine animations/sprites asynchronously or across frames for regular enemies, boss monsters, and background obstacles contained in the chart's `MusicData` list.

```csharp
public void PreLoadEnemy()
{
    // [Inferred method body]
    var musicList = GlobalDataBase.s_StageInfo.musicList;
    if (musicList == null) return;

    for (int i = 0; i < musicList.Count; i++)
    {
        MusicData note = musicList[i];
        if (note != null && note.noteData != null)
        {
            string prefabName = note.noteData.prefab_name;
            if (!string.IsNullOrEmpty(prefabName))
            {
                EnemyPoolManager.instance.PreloadPrefab(prefabName);
            }
        }
    }
}
```

---

### 3. `Run()`
**Related patch**: [GameMusicScene_Run_Patch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicSceneRunPatch.cs#L8-L135)
**Reverse-inference description**: The actual stage-start execution method that activates background animation tracks and scrolling routines after loading completes.

```csharp
public void Run()
{
    // [Inferred method body]
    this.m_IsRunning = true;

    // Activate animators and scene sub-controls across all active scene slots
    for (int i = 0; i < this.scenes.Count; i++)
    {
        UnityEngine.GameObject sceneObj = this.scenes[i];
        if (sceneObj != null)
        {
            sceneObj.SetActive(true);
        }
    }

    // Start scene scroller and background media sync coroutine
    this.StartCoroutine(this.SceneScrollRoutine());
}
```

---

### 4. `OnPause()` & `OnUnPause()`
**Reverse-inference description**: Sets the `speed` of Spine animators inside the scene to `0` on battle pause, or restores them to their original speed on unpause.

```csharp
public void OnPause()
{
    // [Inferred method body]
    var enumerator = this.scenesAnimas.GetEnumerator();
    while (enumerator.MoveNext())
    {
        UnityEngine.Animator[] anims = enumerator.Current.Value;
        if (anims != null)
        {
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] != null) anims[i].speed = 0f;
            }
        }
    }
}

public void OnUnPause()
{
    // [Inferred method body]
    var enumerator = this.scenesAnimas.GetEnumerator();
    while (enumerator.MoveNext())
    {
        UnityEngine.Animator[] anims = enumerator.Current.Value;
        if (anims != null)
        {
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i] != null) anims[i].speed = 1f;
            }
        }
    }
}
```
