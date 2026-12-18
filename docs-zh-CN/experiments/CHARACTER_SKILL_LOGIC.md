[한국어](../../docs/experiments/CHARACTER_SKILL_LOGIC.md) · [English](../../docs-en/experiments/CHARACTER_SKILL_LOGIC.md) · [日本語](../../docs-ja/experiments/CHARACTER_SKILL_LOGIC.md) · [简体中文](CHARACTER_SKILL_LOGIC.md)

> 本文档为韩语原版的翻译。

# 角色 · 精灵技能逻辑地图（6.7.0）

梳理角色与精灵技能在游戏内部会修改哪些内容的对照表。修改技能或排查自定义曲目中因技能引发的问题时，可将其作为起点。

- 调查日期：2026-10-25，游戏 6.7.0（IL2CPP）
- 方法：用 Cpp2IL ISIL 阅读 `Assets/Scripts/GameCore/Skill/*Skill.Apply()` 函数体，并将写入的字段偏移与 `cpp2il_out` 中的 `BattleProperty`（`ilspycmd -t Assets.Scripts.GameCore.Managers.BattleProperty`）对齐；扣血路径通过 REA（Ghidra）反编译 `GameMusic.TimerStepTrigger` 确认。
- **属于静态分析。** 代码中没有 uid（`Character_N`/`Elfin_N`）与游戏内角色名的直接映射，因此仅在实机确认之处标注了名字。

---

## 1. 结构

```
StageBattleComponent.InitGame()            ← 战斗开始（选曲结束后）
  └ SkillManager.Apply()
      └ SkillManager.ApplyRoleSkill(roleIdx) → <角色>Skill.Apply(), <精灵>Skill.Apply()
            └ 修改 Singleton<BattleProperty>.instance 的字段
战斗中: GameMusic.TimerStepTrigger, GameTouchPlay.TouchResult, TimeNodeOrderFactory.RangeFixed 等
        读取 BattleProperty 数值和 SkillManager.<角色>_... 方法产生效果。
```

- `Apply` 绝大多数**只填入数值**。带有触发条件的技能（次数、特定音符响应）位于 `SkillManager` 的各角色方法中（例：`RampageSkill`（不良少女凛 GREAT→PERFECT）、`PirateRin_*`、`MikuSkill_*`、`RinLenSkill_*`、`WisadelSkill_*`、`BloodHeirSkill_*`、`SkillRacerRin_*`）。
- 要在 Mod 中改动技能数值，**在该技能的 `Apply` Postfix 中修改 `BattleProperty` 字段**是切口最小的位置。每局战斗都会重新调用 `Apply`，因此数值不会泄漏到下一局。不过**目前 Mod 决定不去修改角色技能**（2026-10-25 决定，见第 3 节）。

## 2. 各技能 `Apply` 修改的值

数值为 ISIL 中的立即数，`float` 已从十六进制还原。

### 角色

| uid | 类 | `Apply` 写入的值 | 备注 |
| --- | --- | --- | --- |
| Character_0 | RockSkill | maxHp 300 | |
| Character_1 | RampageSkill | maxHp 250, greatToPerfect 5 | 不良少女凛（实机确认，[CHARACTER_SKILL_IDEAS.md](CHARACTER_SKILL_IDEAS.md)）。实际转换位于 `TouchResult` 中的 `SkillManager.RampageSkill` |
| Character_2 | SleepSkill | maxHp 200, 调用 `DBSkill.SetAutoPlay` | 自动演奏系列 |
| Character_3 | BunnySkill | maxHp 200, heartNoteRate·musicNoteRate·hideNoteRate·blockNoteRate 3.0 | |
| Character_4 | PilotSkill | maxHp 250, isFeverGod | |
| Character_5 | IdolSkill | maxHp 200, expRate（值为寄存器未确认） | |
| Character_6 | ZombieSkill | maxHp 250, hasGodChance, godTimeCount 1 | |
| Character_7 | JokerSkill | maxHp 200, comboRate 0.7 | |
| Character_8 | ViolinSkill | maxHp 250, missComboMax 100 | |
| Character_9 | MaidSkill | maxHp 250, hpSkillCount 1, hpRevive 100, reviveRate 2.5, skillMissHardTime 2.0 | 复活系列 |
| Character_10 | MagicSkill | maxHp 200, maxFever 100 | |
| **Character_11** | **EvilSkill** | **maxHp 200, hpChangedPerTime −0.1, scoreExtraRate 1.25** | **唯一会随时间流逝扣血的技能。** 推测为小恶魔玛莉嘉（名称未实机确认） |
| Character_12 | BlackSkill | maxHp 250, hitRangeAddValue +0.01, blockRG −0.03, isCloseOptimize | 扩大判定范围。在 `TimeNodeOrderFactory.RangeFixed` 生成槽位前叠加 |
| Character_13 | SantaRinSkill | maxHp 250 | |
| Character_14 | JKSkill | maxHp 250, isCatchAvailable, scoreCoefficient 0.8 | |
| Character_15 | GCSkill | maxHp 250, isGcCharacter | |
| Character_16 | NekoSkill | maxHp 250 | |
| Character_17 | WorkerSkill | maxHp 250 | |
| Character_18 | ReimuSkill | maxHp 250, maxFever 120, blockRG −0.03, isCloseOptimize, jumpAndFloat | |
| Character_19 | ClearSkill | maxHp 250 | |
| Character_20 | SisterSkill | maxHp 250 | 音符处理在 `SkillManager.SisterSkill`（加载谱面时调用） |
| Character_21 | MarisaSkill | maxHp 200, heartNoteRate·musicNoteRate 3.0, jumpAndFloat | |
| Character_22 | AmiyaSkill | maxHp 250 | `SkillManager.AmiyaSkillG2P`（TouchResult） |
| Character_23 | OlaSkill | maxHp 250, isFeverGod | |
| Character_24 | TaoistSkill | maxHp 200, feverScoreRate 1.3 | |
| Character_25 | MikuSkill | maxHp 250 | 判定反转系列 `SkillManager.MikuSkill_*` |
| Character_26 | RinLenSkill | maxHp 250 | `SkillManager.RinLenSkill_*` |
| Character_29 | WisadelSkill | maxHp 250 | `SkillManager.WisadelSkill_*` |
| Character_34 | HorseSkill | maxHp 250, missComboMax 100 | |
| Character_35 | SpectreSkill | maxHp 250 | |
| Character_36 | ThiefSkill | maxHp 200, 通过 `ApplyRoleSkill` 代理应用其他角色技能 | 直接调用偷来技能的 `Apply` |

### 精灵

| uid | 类 | `Apply` 写入的值 |
| --- | --- | --- |
| Elfin_0 | MioSirSkill | feverTime 7.0 |
| Elfin_1 | AngelSkill | hurtReduce 6 |
| Elfin_2 | ThanatosSkill | isBloodMissHardTime, missHardTime（值未确认） |
| Elfin_3 | RabbotSkill | missToGreat 5 |
| Elfin_4 | FanRobotSkill | reviveDeadline 50 |
| Elfin_5 | MagicGirlSkill | feverScoreRate 1.2 |
| Elfin_6 | DragonGirlSkill | bossAttackScoreRate 1.3 |
| Elfin_7 | LilithSkill | perfectScoreExtra 1.05, 条件式 perfectHpRevive 2·musicNoteAddHp 2 |
| Elfin_8 | RhythmSkill | 初始化 `isRhythmElfin` 等节奏状态 |
| Elfin_10 | NeonEggSkill | 初始化霓虹蛋状态 |
| Elfin_11 | BetaDogSkill | expRate（值未确认） |

## 3. 小恶魔玛莉嘉体力减少（已确认）

`GameMusic.TimerStepTrigger(decimal ts)`（RVA `0x4977B0`）每 0.01 秒刻度执行如下逻辑：

```
if (BattleProperty.isHpChangable && BattleProperty.hpChangedPerTime != 0 && !StageBattleComponent.isDead)
    if (ts % hpChangedPerTime == 0)
        BattleRoleAttributeComponent.instance.AddHp((int)(hpChangedPerTime / Math.Abs(hpChangedPerTime)));
```

- `EvilSkill` 因 `hpChangedPerTime = −0.1` 而**每 0.1 秒减少 1 点体力**（每秒 10 点），最大体力 200，若不回血 20 秒就会耗尽。
- `isHpChangable` 在 `TimerStepTrigger` 处理第一个音符时开启、战斗结束时关闭。在长按动画（`PlayLongPressAnimator`）与连打（`MultHitEnemyController.OnControllerAttacked`/`InvokeHitEnd`）中也会开关，但具体在哪个瞬间关闭尚未查看。
- **曾加入又撤回的选项**：曾制作过用 `config.txt` 的 `어린 악마 마리쟈 체력 감소 속도`（0~100）在 `EvilSkill.Apply` Postfix 中把间隔拉长为 `0.1 × 100 / 值` 秒的功能（提交 `6f22de5`），但在实机验证前因“不去触碰角色”的决定而移除了；若日后再需要可查看该提交。间隔必须是游戏时间刻度（0.01 秒）的整数倍才会命中余数为 0 的时刻；若设为 `hpChangedPerTime = 0` 游戏则会跳过扣血。
