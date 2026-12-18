[한국어](../../docs/inferred_game_code/NoteController_Reconstruction.md) · [English](../../docs-en/inferred_game_code/NoteController_Reconstruction.md) · [日本語](NoteController_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/NoteController_Reconstruction.md)

> このドキュメントは韓国語版の翻訳です。

# NoteController & Hit Judgment Inferred Method Body Reconstruction

> [!WARNING]
> **推測ドキュメントです。** `[推測されたメソッドボディ]` のコードやスコア（300/150）・体力減少量（20/40）のような数値は実測ではなく擬似コードです。根拠として使わないでください（[案内](README.md)）。
> **訂正**: この MOD のコードでは `pathway` は **0=地上、1=空中** です（`ResolveBmsPathway`、`PnlStagePatch` の `road`/`air` プレハブ規則）。以下のフィールド例の `"0: Air, 1: Ground"` コメントは逆に書かれています。また精度はゲームの `TaskStageTarget`（`Il2CppAssets.Scripts.GameCore.HostComponent`）が `PerfectResult`/`GreatResult`/`MissResult` などを集計し、MOD がその結果を[再計算](../architecture/MOD_SYSTEM_BLUEPRINT.md)します。

`Il2CppGameLogic.NoteController` および `TaskStageTarget`（`Il2CppAssets.Scripts.GameCore.HostComponent`）クラスは、*Muse Dash* のノーツ打撃判定（Perfect、Great、Pass、Miss）、打撃時のキー音オーディオ再生、スコア／コンボ更新、およびプレイヤー HP 増減（`ChangeHealthValue`）演算を統括する判定エンジンです。

---

## 🏗 推測されたクラス構造 (Inferred Field Layout)

```csharp
namespace Il2CppGameLogic
{
    public class NoteController : UnityEngine.MonoBehaviour
    {
        public MusicData noteData;
        public int noteType; // 1: Small, 2: Saw, 3: Long, 6: Heart, 7: Note, 8: Sandbag
        public int pathway;  // (訂正) 0: 地上(road), 1: 空中(air) — 原文の "0: Air, 1: Ground" は誤りです
        public float speed;
        public float hitTime;
        private bool m_IsHitted;
    }
}
```

---

## 🔍 中核メソッドボディ復元 (Reconstructed Method Bodies)

### 1. `OnHit(int resultResult)`
**逆追跡説明**: 入力判定（0: Perfect、1: Great、2: Early/Late Miss）に合わせてスコア加算、コンボ増加、キャラクターのフィーバーゲージ充填、および判定エフェクトを生成します。

```csharp
public void OnHit(int judgeResult)
{
    // [推測されたメソッドボディ]
    if (this.m_IsHitted) return;
    this.m_IsHitted = true;

    // 1. キー音オーディオファイルの再生
    if (this.noteData != null && !string.IsNullOrEmpty(this.noteData.noteData.key_audio))
    {
        AudioManager.instance.PlayKeyAudio(this.noteData.noteData.key_audio);
    }

    // 2. 判定結果に応じたスコアおよびコンボ計算
    int addedScore = 0;
    if (judgeResult == 0) // Perfect
    {
        addedScore = 300;
        TaskStageTarget.instance.AddCombo(1);
    }
    else if (judgeResult == 1) // Great
    {
        addedScore = 150;
        TaskStageTarget.instance.AddCombo(1);
    }
    else // Miss / Pass
    {
        TaskStageTarget.instance.BreakCombo();
    }

    TaskStageTarget.instance.AddScore(addedScore);

    // 3. ノーツ破棄またはオブジェクトプールへ返却
    ObjectPoolManager.instance.RecycleNote(this.gameObject);
}
```

---

### 2. `OnMiss()`
**逆追跡説明**: ノーツを見逃したり障害物／歯車に衝突した際にプレイヤー体力を減算し、被弾アニメーションを再生させます。

```csharp
public void OnMiss()
{
    // [推測されたメソッドボディ]
    if (this.m_IsHitted) return;
    this.m_IsHitted = true;

    // コンボリセット
    TaskStageTarget.instance.BreakCombo();

    // ノーツ種類別の体力減少量を計算
    int hpDamage = 20;
    if (this.noteType == 2) hpDamage = 40; // 歯車モンスター

    // 体力減少イベントトリガー (ChangeHealthValue パッチフック地点)
    Il2Cpp.ChangeHealthValue.OnHpDeduct(hpDamage);

    // ノーツをプールへ返却
    ObjectPoolManager.instance.RecycleNote(this.gameObject);
}
```

---

### 3. `ChangeHealthValue.OnHpDeduct(int damage)`
**関連パッチ**: [ChangeHealthValue_OnHpDeduct_Patch](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs#L91-L101)
**逆追跡説明**: 体力減少発生時にプレイヤー HP ゲージスライダーと体力テキスト UI を更新します。

```csharp
public static void OnHpDeduct(int damage)
{
    // [推測されたメソッドボディ]
    int currentHp = PlayerSessionData.instance.hp - damage;
    if (currentHp < 0) currentHp = 0;
    PlayerSessionData.instance.hp = currentHp;

    // 体力比率 (0.0 ~ 1.0) の計算および UI バインド
    float hpRate = (float)currentHp / (float)PlayerSessionData.instance.maxHp;
    UIManager.instance.UpdateHpBar(hpRate);

    // 残余体力が 0 以下の場合はステージ失敗処理
    if (currentHp <= 0)
    {
        StageBattleComponent.instance.OnPlayerDeath();
    }
}
```
