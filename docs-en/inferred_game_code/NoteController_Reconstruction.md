[한국어](../../docs/inferred_game_code/NoteController_Reconstruction.md) · [English](NoteController_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/NoteController_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/NoteController_Reconstruction.md)

> This is a translation of the Korean document.

# NoteController & Hit Judgment Inferred Method Body Reconstruction

> [!WARNING]
> **This is a speculative document.** The `[Inferred method body]` code and figures such as scores (300/150) and HP deductions (20/40) are pseudocode rather than measurements. Do not use them as evidence ([notice](README.md)).
> **Correction**: In this mod's codebase, `pathway` is **0 = ground, 1 = air** (`ResolveBmsPathway`, `road`/`air` prefab rules in `PnlStagePatch`). The comment `"0: Air, 1: Ground"` in the field example below was written backwards. Also, accuracy is tallied by the game's `TaskStageTarget` (`Il2CppAssets.Scripts.GameCore.HostComponent`) via `PerfectResult`/`GreatResult`/`MissResult`, etc., and the mod [recalculates](../architecture/MOD_SYSTEM_BLUEPRINT.md) those results.

`Il2CppGameLogic.NoteController` and `TaskStageTarget` (`Il2CppAssets.Scripts.GameCore.HostComponent`) form the judgment engine coordinating *Muse Dash*'s note hit judgments (Perfect, Great, Pass, Miss), key-sound audio playback on hit, score/combo updates, and player HP changes (`ChangeHealthValue`).

---

## 🏗 Inferred Class Structure (Inferred Field Layout)

```csharp
namespace Il2CppGameLogic
{
    public class NoteController : UnityEngine.MonoBehaviour
    {
        public MusicData noteData;
        public int noteType; // 1: Small, 2: Saw, 3: Long, 6: Heart, 7: Note, 8: Sandbag
        public int pathway;  // (Correction) 0: Ground (road), 1: Air (air) — the original "0: Air, 1: Ground" was wrong
        public float speed;
        public float hitTime;
        private bool m_IsHitted;
    }
}
```

---

## 🔍 Reconstructed Method Bodies

### 1. `OnHit(int resultResult)`
**Reverse-inference description**: Adds score, increments combo, charges the character fever gauge, and spawns judgment effects according to the input judgment (0: Perfect, 1: Great, 2: Early/Late Miss).

```csharp
public void OnHit(int judgeResult)
{
    // [Inferred method body]
    if (this.m_IsHitted) return;
    this.m_IsHitted = true;

    // 1. Play key-audio file
    if (this.noteData != null && !string.IsNullOrEmpty(this.noteData.noteData.key_audio))
    {
        AudioManager.instance.PlayKeyAudio(this.noteData.noteData.key_audio);
    }

    // 2. Calculate score and combo based on judgment result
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

    // 3. Destroy note or return to object pool
    ObjectPoolManager.instance.RecycleNote(this.gameObject);
}
```

---

### 2. `OnMiss()`
**Reverse-inference description**: Deducts player HP and plays the hit animation when missing a note or colliding with an obstacle/saw.

```csharp
public void OnMiss()
{
    // [Inferred method body]
    if (this.m_IsHitted) return;
    this.m_IsHitted = true;

    // Reset combo
    TaskStageTarget.instance.BreakCombo();

    // Calculate HP deduction by note type
    int hpDamage = 20;
    if (this.noteType == 2) hpDamage = 40; // Saw monster

    // Trigger HP deduction event (ChangeHealthValue patch hook point)
    Il2Cpp.ChangeHealthValue.OnHpDeduct(hpDamage);

    // Return note to pool
    ObjectPoolManager.instance.RecycleNote(this.gameObject);
}
```

---

### 3. `ChangeHealthValue.OnHpDeduct(int damage)`
**Related patch**: [ChangeHealthValue_OnHpDeduct_Patch](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs#L91-L101)
**Reverse-inference description**: Updates the player HP gauge slider and HP text UI when HP is deducted.

```csharp
public static void OnHpDeduct(int damage)
{
    // [Inferred method body]
    int currentHp = PlayerSessionData.instance.hp - damage;
    if (currentHp < 0) currentHp = 0;
    PlayerSessionData.instance.hp = currentHp;

    // Calculate HP ratio (0.0 ~ 1.0) and bind to UI
    float hpRate = (float)currentHp / (float)PlayerSessionData.instance.maxHp;
    UIManager.instance.UpdateHpBar(hpRate);

    // Handle stage failure if remaining HP is 0 or below
    if (currentHp <= 0)
    {
        StageBattleComponent.instance.OnPlayerDeath();
    }
}
```
