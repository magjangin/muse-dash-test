[한국어](../../docs/inferred_game_code/NoteController_Reconstruction.md) · [English](../../docs-en/inferred_game_code/NoteController_Reconstruction.md) · [日本語](../../docs-ja/inferred_game_code/NoteController_Reconstruction.md) · [简体中文](NoteController_Reconstruction.md)

> 本文档为韩语原版的翻译。

# NoteController & Hit Judgment Inferred Method Body Reconstruction

> [!WARNING]
> **本文档为推测文档。** `[推测的方法体]` 的代码以及分数（300/150）、体力扣减量（20/40）等数值均为伪代码而非实测，请勿将其作为依据（[说明](README.md)）。
> **订正**：在本模组代码中，`pathway` 为 **0=地面、1=空中**（`ResolveBmsPathway`、`PnlStagePatch` 的 `road`/`air` 预制体规则）。下方字段示例中的 `"0: Air, 1: Ground"` 注释写反了。此外，准确率由游戏的 `TaskStageTarget`（`Il2CppAssets.Scripts.GameCore.HostComponent`）统计 `PerfectResult`/`GreatResult`/`MissResult` 等，再由模组对结果进行[重新计算](../architecture/MOD_SYSTEM_BLUEPRINT.md)。

`Il2CppGameLogic.NoteController` 与 `TaskStageTarget`（`Il2CppAssets.Scripts.GameCore.HostComponent`）类是协调 *Muse Dash* 音符打击判定（Perfect、Great、Pass、Miss）、打击时按键音音频播放、分数/连击更新以及玩家 HP 增减（`ChangeHealthValue`）运算的判定引擎。

---

## 🏗 推测的类结构 (Inferred Field Layout)

```csharp
namespace Il2CppGameLogic
{
    public class NoteController : UnityEngine.MonoBehaviour
    {
        public MusicData noteData;
        public int noteType; // 1: Small, 2: Saw, 3: Long, 6: Heart, 7: Note, 8: Sandbag
        public int pathway;  // (订正) 0: 地面(road), 1: 空中(air) — 原文的 "0: Air, 1: Ground" 是错误的
        public float speed;
        public float hitTime;
        private bool m_IsHitted;
    }
}
```

---

## 🔍 核心方法体还原 (Reconstructed Method Bodies)

### 1. `OnHit(int resultResult)`
**逆向说明**：根据输入判定（0: Perfect、1: Great、2: Early/Late Miss）增加分数、提高连击、为角色 Fever 槽充能并生成判定特效。

```csharp
public void OnHit(int judgeResult)
{
    // [推测的方法体]
    if (this.m_IsHitted) return;
    this.m_IsHitted = true;

    // 1. 播放按键音音频文件
    if (this.noteData != null && !string.IsNullOrEmpty(this.noteData.noteData.key_audio))
    {
        AudioManager.instance.PlayKeyAudio(this.noteData.noteData.key_audio);
    }

    // 2. 根据判定结果计算分数与连击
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

    // 3. 销毁音符或归还至对象池
    ObjectPoolManager.instance.RecycleNote(this.gameObject);
}
```

---

### 2. `OnMiss()`
**逆向说明**：漏掉音符或撞到障碍物/锯齿时扣减玩家体力并播放受击动画。

```csharp
public void OnMiss()
{
    // [推测的方法体]
    if (this.m_IsHitted) return;
    this.m_IsHitted = true;

    // 重置连击
    TaskStageTarget.instance.BreakCombo();

    // 按音符类型计算体力扣减量
    int hpDamage = 20;
    if (this.noteType == 2) hpDamage = 40; // 锯齿怪物

    // 触发扣血事件 (ChangeHealthValue 补丁 Hook 点位)
    Il2Cpp.ChangeHealthValue.OnHpDeduct(hpDamage);

    // 音符归还对象池
    ObjectPoolManager.instance.RecycleNote(this.gameObject);
}
```

---

### 3. `ChangeHealthValue.OnHpDeduct(int damage)`
**关联补丁**：[ChangeHealthValue_OnHpDeduct_Patch](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs#L91-L101)
**逆向说明**：发生体力扣减时更新玩家 HP 槽滑块和体力文本 UI。

```csharp
public static void OnHpDeduct(int damage)
{
    // [推测的方法体]
    int currentHp = PlayerSessionData.instance.hp - damage;
    if (currentHp < 0) currentHp = 0;
    PlayerSessionData.instance.hp = currentHp;

    // 计算体力比例 (0.0 ~ 1.0) 并绑定 UI
    float hpRate = (float)currentHp / (float)PlayerSessionData.instance.maxHp;
    UIManager.instance.UpdateHpBar(hpRate);

    // 剩余体力小于等于 0 时处理关卡失败
    if (currentHp <= 0)
    {
        StageBattleComponent.instance.OnPlayerDeath();
    }
}
```
