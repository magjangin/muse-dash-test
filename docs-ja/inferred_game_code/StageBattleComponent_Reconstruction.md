[한국어](../../docs/inferred_game_code/StageBattleComponent_Reconstruction.md) · [English](../../docs-en/inferred_game_code/StageBattleComponent_Reconstruction.md) · [日本語](StageBattleComponent_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/StageBattleComponent_Reconstruction.md)

> このドキュメントは韓国語版の翻訳です。

# StageBattleComponent Inferred Method Body Reconstruction

> [!WARNING]
> **推測ドキュメントです。** `[推測されたメソッドボディ]` は実測ではなく擬似コードであり、以下の `AudioMaster`、`ObjectPoolManager`、`SceneFlowController` のような呼び出し対象は創作された名前である可能性があります（[案内](README.md)）。
> **訂正**: `showTick` はこの MOD のコードおよび[ノーツ実験ドキュメント](../experiments/NOTE_EXPERIMENTS.md)基準で **`showTick = tick - dt`** です（`dt` は画面表示の先行時間、秒単位）。以下の `LoadMusicData()` の `dt * (BPM / 240.0)` 式には根拠がありません。このクラスで実際に確認されているのは MOD がフックを掛ける地点（`Load`/`InitData`/`Pause`/`Resume`/`End`/`Exit`/`Release`/`GameRestart`）だけであり、各フックで行う処理は [StageBattleComponentPatch.cs](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs) が正解です。

`Il2CppFormulaBase.StageBattleComponent` クラスは、Muse Dash インゲームバトルセッションの状態制御、譜面データ（`MusicData`）のロード、およびライフサイクルイベント（開始、一時停止、終了、再スタート、リソース解放）を司る中核インゲームマネージャーです。

---

## 🏗 推測されたクラス構造 (Inferred Field Layout)

```csharp
namespace Il2CppFormulaBase
{
    public class StageBattleComponent : UnityEngine.MonoBehaviour
    {
        // [推測フィールド]
        private Il2CppSystem.Collections.Generic.List<MusicData> m_MusicDataList;
        private MusicData m_CurrentMusicData;
        private bool m_IsPaused;
        private bool m_IsBattleEnded;
        private float m_BattleTime;
        private string m_StageUid;

        // ライフサイクルおよび中核メソッドボディの推測
    }
}
```

---

## 🔍 中核メソッドボディ復元 (Reconstructed Method Bodies)

### 1. `LoadMusicData()`
**関連パッチ**: [StageBattleComponent_LoadMusicData_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L15-L35)
**逆追跡説明**: `DBStageInfo` で構成された `MusicData` リストを受け取り、インゲーム Tick および時間単位で整列し、各ノーツオブジェクト（`noteData`、`configData`）のプレハブプリロードキューを構築します。

```csharp
public void LoadMusicData()
{
    // [推測されたメソッドボディ]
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
                // (訂正) 実際の規則は showTick = tick - dt です。以下の原文式は根拠のない推測でした。
                // note.showTick = note.tick - (float)(note.dt * (note.bpm / 240.0));
                note.showTick = note.tick - note.dt;
                
                // ボスイベント / シーン切り替えプレハブ予約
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
**関連パッチ**: [StageBattleComponent_InitData_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L80-L98)
**逆追跡説明**: 曲 UID 情報を受け取り、ステージ初期セッション変数（スコア、判定カウント、フィーバーゲージ、体力）を初期化します。

```csharp
public void InitData()
{
    // [推測されたメソッドボディ]
    this.m_BattleTime = 0f;
    this.m_IsPaused = false;
    this.m_IsBattleEnded = false;
    
    // スコアおよびコンボボーダー初期化
    GameLogic.TaskStageTarget.instance.ResetScoreAndCombo();
    
    // プレイヤーキャラクター / パートナースキル能力値の積載
    Il2CppPeroPeroGames.GlobalSave.SaveDataManager.instance.ApplyEquippedSkill();
}
```

---

### 3. `Load()`
**関連パッチ**: [StageBattleComponent_Load_Patch](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L99-L132)
**逆追跡説明**: リソース積載完了後、バトルメディア状態のリセット、サウンドトラック、インゲーム判定ライン UI コンポーネントを準備させるメソッドです（実際のカスタム BGM/BGA 注入はレディ・ゴー直後に `BattleStartSyncPatch` で開始されます）。

```csharp
public void Load()
{
    // [推測されたメソッドボディ]
    this.LoadMusicData();
    this.PrepareAudioTrack();
    this.PrepareBackgroundSpine();
    
    // Harmony Postfix を通じてバトルセッション状態リセットおよび強制パーフェクト判定表昇格を実行
}
```

---

### 4. `Pause(bool pauseCoroutine)` & `Resume(bool isExit)`
**逆追跡説明**: インゲーム時系列コルーチンおよびオーディオトラック再生状態を一時停止または復旧します。

```csharp
public void Pause(bool pauseCoroutine)
{
    // [推測されたメソッドボディ]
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
    // [推測されたメソッドボディ]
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
**関連パッチ**: [StageBattleComponent Exit/Release Patches](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs#L172-L284)
**逆追跡説明**: ステージクリア／死亡／強制終了時に呼び出され、セッション整理、メディア停止、リザルト画面遷移、および勝利フローガード（`VictoryFlowGuard.MarkCompleted()`）を実行させます。

```csharp
public void Exit()
{
    // [推測されたメソッドボディ]
    this.m_IsBattleEnded = true;
    AudioMaster.instance.StopBgm();
    
    // メモリ整理およびオブジェクトプール返却
    ObjectPoolManager.instance.ClearAllPools();
    
    // メインメニュー／選曲画面シーンへの遷移準備
    SceneFlowController.instance.ChangeScene("Music");
}
```
