[한국어](../../docs/inferred_game_code/GameMusicScene_Reconstruction.md) · [English](../../docs-en/inferred_game_code/GameMusicScene_Reconstruction.md) · [日本語](GameMusicScene_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/GameMusicScene_Reconstruction.md)

> このドキュメントは韓国語版の翻訳です。

# GameMusicScene Inferred Method Body Reconstruction

> [!WARNING]
> **推測ドキュメントです。** `[推測されたメソッドボディ]` は実測ではなく擬似コードであり、`EnemyPoolManager`、`AssetBundleManager.LoadScenePrefab` のような呼び出し対象は創作された名前である可能性があります（[案内](README.md)）。MOD が実際にフックを掛けるメソッドは `LoadScene`、`InitSceneEvents`、`InitTimer(Decimal)`、`PreLoadEnemy`、`Run` であり（下記の `Init()`/`OnPause()`/`OnUnPause()` はフック対象ではありません）、シーン構造とノーツプール復旧フローは [SCENE_BACKGROUND_SWAP.md](../experiments/SCENE_BACKGROUND_SWAP.md) が実測基準です。

`Il2CppGameLogic.GameMusicScene` クラスは、*Muse Dash* のインゲーム 3D/2D 背景シーン、ボスステージシーンの切り替え、Spine アニメーションコントローラー、およびシーンスロット（Scene Slots）の動的プリロードとオーバーレイ管理を担う中核インゲームホストコンポーネントです。

---

## 🏗 推測されたクラス構造 (Inferred Field Layout)

```csharp
namespace Il2CppGameLogic
{
    public class GameMusicScene : UnityEngine.MonoBehaviour
    {
        // [推測されたメンバーフィールドおよびコレクション]
        public Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject> scenes;
        public Il2CppSystem.Collections.Generic.Dictionary<string, UnityEngine.Animator[]> scenesAnimas;
        public Il2CppSystem.Collections.Generic.Dictionary<int, SceneSubControl> SceneSubCtrls;

        private int m_CurrentSceneIndex;
        private bool m_IsRunning;
    }
}
```

---

## 🔍 中核メソッドボディ復元 (Reconstructed Method Bodies)

### 1. `Init()`
**関連パッチ**: [GameMusicSceneInitPatch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicSceneInitPatch.cs)
**逆追跡説明**: インゲーム進入時に現在のステージの基本背景シーン（Main Scene Prefab）とボスシーンスロットのインスタンスを生成して初期化します。

```csharp
public void Init()
{
    // [推測されたメソッドボディ]
    this.scenes = new Il2CppSystem.Collections.Generic.List<UnityEngine.GameObject>();
    this.scenesAnimas = new Il2CppSystem.Collections.Generic.Dictionary<string, UnityEngine.Animator[]>();
    this.SceneSubCtrls = new Il2CppSystem.Collections.Generic.Dictionary<int, SceneSubControl>();

    StageInfo stage = GlobalDataBase.s_StageInfo.GetCurrentStageInfo();
    string baseSceneName = stage.sceneName;

    // 基本背景オブジェクトのロードおよびシーンスロット登録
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
**関連パッチ**: [GameMusicScenePreLoadEnemyPatch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicScenePreLoadEnemyPatch.cs)
**逆追跡説明**: 譜面の `MusicData` リストに含まれる雑魚敵・ボスモンスター・背景障害物の Spine アニメーション／スプライトを非同期またはフレーム分割で事前ロードします。

```csharp
public void PreLoadEnemy()
{
    // [推測されたメソッドボディ]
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
**関連パッチ**: [GameMusicScene_Run_Patch](../../muse%20dash%20test/Patches/Battle/Scene/GameMusicSceneRunPatch.cs#L8-L135)
**逆追跡説明**: ロード完了後、背景アニメーショントラックとスクロールルーチンを有効化する実際のステージスタート実行メソッドです。

```csharp
public void Run()
{
    // [推測されたメソッドボディ]
    this.m_IsRunning = true;

    // 有効化された全シーンスロットのアニメーターおよびシーンサブコントロールを有効化
    for (int i = 0; i < this.scenes.Count; i++)
    {
        UnityEngine.GameObject sceneObj = this.scenes[i];
        if (sceneObj != null)
        {
            sceneObj.SetActive(true);
        }
    }

    // シーンスクローラーおよび背景メディア同期コルーチン開始
    this.StartCoroutine(this.SceneScrollRoutine());
}
```

---

### 4. `OnPause()` & `OnUnPause()`
**逆追跡説明**: バトル一時停止時にシーン内部の Spine アニメーターの `speed` を 0 に設定し、解除時に元の速度へ戻します。

```csharp
public void OnPause()
{
    // [推測されたメソッドボディ]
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
    // [推測されたメソッドボディ]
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
