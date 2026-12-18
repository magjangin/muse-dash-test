[한국어](../../docs/inferred_game_code/GameMusicScene_Reconstruction.md) · [English](../../docs-en/inferred_game_code/GameMusicScene_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/GameMusicScene_Reconstruction.md) · [简体中文](GameMusicScene_Reconstruction.md)

> 本文档为韩语原版的翻译。

# GameMusicScene Inferred Method Body Reconstruction

> [!WARNING]
> **本文档为推测文档。** `[推测的方法体]` 是伪代码而非实测，诸如 `EnemyPoolManager`、`AssetBundleManager.LoadScenePrefab` 之类的调用目标可能是编撰出来的名称（[说明](README.md)）。模组实际 Hook 的方法是 `LoadScene`、`InitSceneEvents`、`InitTimer(Decimal)`、`PreLoadEnemy`、`Run`（下方 `Init()`/`OnPause()`/`OnUnPause()` 并非 Hook 目标），场景结构与音符池恢复流程请以 [SCENE_BACKGROUND_SWAP.md](../experiments/SCENE_BACKGROUND_SWAP.md) 作为实测基准。

`Il2CppGameLogic.GameMusicScene` 类是负责 *Muse Dash* 游戏内 3D/2D 背景场景、Boss 关卡场景切换、Spine 动画控制器以及场景槽位（Scene Slots）动态预加载和叠加管理的核心游戏内宿主组件。

---

## 🏗 推测的类结构 (Inferred Field Layout)

```csharp
namespace Il2CppGameLogic
{
    public class GameMusicScene : UnityEngine.MonoBehaviour
    {
        // [推测的成员字段与集合]
        public Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject> scenes;
        public Il2CppSystem.Collections.Generic.Dictionary<string, UnityEngine.Animator[]> scenesAnimas;
        public Il2CppSystem.Collections.Generic.Dictionary<int, SceneSubControl> SceneSubCtrls;

        private int m_CurrentSceneIndex;
        private bool m_IsRunning;
    }
}
```

---

## 🔍 核心方法体还原 (Reconstructed Method Bodies)

### 1. `Init()`
**关联补丁**：[GameMusicSceneInitPatch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicSceneInitPatch.cs)
**逆向说明**：进入游戏内关卡时，创建并初始化当前关卡的基础背景场景（Main Scene Prefab）与 Boss 场景槽位实例。

```csharp
public void Init()
{
    // [推测的方法体]
    this.scenes = new Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject>();
    this.scenesAnimas = new Il2CppSystem.Collections.Generic.Dictionary<string, UnityEngine.Animator[]>();
    this.SceneSubCtrls = new Il2CppSystem.Collections.Generic.Dictionary<int, SceneSubControl>();

    StageInfo stage = GlobalDataBase.s_StageInfo.GetCurrentStageInfo();
    string baseSceneName = stage.sceneName;

    // 加载基础背景对象并注册场景槽位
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
**关联补丁**：[GameMusicScenePreLoadEnemyPatch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicScenePreLoadEnemyPatch.cs)
**逆向说明**：以异步或分帧方式预加载谱面 `MusicData` 列表中包含的小怪、Boss 怪物及背景障碍物的 Spine 动画/精灵。

```csharp
public void PreLoadEnemy()
{
    // [推测的方法体]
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
**关联补丁**：[GameMusicScene_Run_Patch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicSceneRunPatch.cs#L8-L135)
**逆向说明**：加载完成后激活背景动画轨道与滚动例程的实际关卡启动执行方法。

```csharp
public void Run()
{
    // [推测的方法体]
    this.m_IsRunning = true;

    // 激活所有已启用场景槽位的 Animator 及场景子控制器
    for (int i = 0; i < this.scenes.Count; i++)
    {
        UnityEngine.GameObject sceneObj = this.scenes[i];
        if (sceneObj != null)
        {
            sceneObj.SetActive(true);
        }
    }

    // 启动场景滚动器及背景媒体同步协程
    this.StartCoroutine(this.SceneScrollRoutine());
}
```

---

### 4. `OnPause()` & `OnUnPause()`
**逆向说明**：战斗暂停时将场景内部 Spine Animator 的 `speed` 设为 0，恢复时还原为原速度。

```csharp
public void OnPause()
{
    // [推测的方法体]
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
    // [推测的方法体]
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
