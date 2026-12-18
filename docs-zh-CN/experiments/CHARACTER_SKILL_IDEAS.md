[한국어](../../docs/experiments/CHARACTER_SKILL_IDEAS.md) · [English](../../docs-en/experiments/CHARACTER_SKILL_IDEAS.md) · [日本語](../../docs-ja/experiments/CHARACTER_SKILL_IDEAS.md) · [简体中文](CHARACTER_SKILL_IDEAS.md)

> 本文档为韩语原版的翻译。

# 角色 · 精灵技能改造构想（搁置）

尝试不依赖是否装备角色/精灵而开启并修改不良少女凛、机器兔-233（Rabot-233）与佑芽（Yume）判定技能的实验记录。
虽已实现并在实机运行过，但**未并入 `main` 而进行了回退**（2026-10-25）。日后重启时请以本文档与以下分支为起点。

- 实测日期：2026-10-25，游戏 6.7.0
- 依据：Cpp2IL ISIL 转储（方法体）、`cpp2il_out` 字段偏移、`Latest.log` 实测
- 代码：两个分支均为未推送至远程的**本地分支**：
  - `feature/skill-counter-999` — 凛·机器兔次数 999、机器兔 MISS→PERFECT、图标数字（`SkillCounterPatch.cs`、`SkillCounterBadge.cs`）
  - `feature/yume-gear-smash` — 佑芽击碎齿轮 + 计为通过（`YumeGearSmashPatch.cs`）

---

## 1. 构想清单

| 构想 | 状态 | 分支 |
| --- | --- | --- |
| 不良少女凛 GREAT→PERFECT 次数 5 → 999，无需装备 | 实机验证可行 | `feature/skill-counter-999` |
| 机器兔-233 MISS→GREAT 次数 5 → 999，无需装备 | 实机验证可行（需特效预加载补救） | `feature/skill-counter-999` |
| 机器兔挽救的音符由 GREAT 改为 PERFECT | 通过实机日志确认触发 | `feature/skill-counter-999` |
| 左上角技能图标显示剩余次数数字 | 实机可见数字 | `feature/skill-counter-999` |
| 无需装备即可使用佑芽碎齿轮，且碎掉的齿轮按通过而非 MISS 结算 | 已验证击碎与单次触发，**结算界面统计未确认** | `feature/yume-gear-smash` |

---

## 2. 不良少女凛 / 机器兔-233

### 2.1 次数与触发处

- 两个技能的剩余次数均为 `BattleProperty`（单例）字段：`greatToPerfect` @0x28、`missToGreat` @0x2C。（`maxHp` @0x10）
- 原版仅仅是 `RampageSkill.Apply`（`Character_1`）填入 `maxHp=250`、`greatToPerfect=5`，`RabbotSkill.Apply` 填入 `missToGreat=5`。
- 触发处**只看剩余次数**，不检查角色/精灵是否装备：
  - `SkillManager.RampageSkill(ref byte result, ref bool isElfinSkill, MusicData md)` ← 由 `GameTouchPlay.TouchResult` 调用。
    条件：`!isElfinSkill && result == 3(Great) && greatToPerfect > 0` → 次数 -1，`result = 4`，`Battle/OnGreat2Perfect`。
    在 `TouchResult` 内仅音符类型 1、4、5（Monster/Hide/Boss）会进入该分支；长按（3）原本就不在范围内。
  - `SkillManager.RobotSkill(int index)` ← 由 `GameMissPlay.SkillMiss` 调用。条件：`missToGreat > 0`，排除长按、连打、维什戴尔 Fever 等。
    通过则次数 -1，调用 `GameTouchPlay.TouchResult(idx, 3, …, isElfinSkill: true)` 并触发 `Battle/OnMiss2Great`。
- 写入这些值的仅有上述两个 `Apply` 和两个触发处，且 `StageBattleComponent.InitGame` 会在新建 `BattleProperty` **之后**调用 `SkillManager.Apply`。因此在 `SkillManager.Apply` Postfix 中覆写为 999 即可同时对官方曲与自定义曲生效。
- `RampageSkill.Apply`/`RabbotSkill.Apply` 为虚方法，故未直接打补丁（检查清单中的 IL2CPP virtual 补丁陷阱）。

### 2.2 未装备机器兔时的 NRE（实测）

- 初版实现中每次 Miss 都会抛出 `During invoking native->managed trampoline … SkillManager.RobotSkill` NRE，且 MISS 依然保留。
- 原因：`RobotSkill` 在改写判定**之前**会移动 `AttackEffectManager.InvokeElfinEffect()` 返回结果的 transform。
  `m_ElfinEffect`（@0xE0）由 `InitAttackSkillFx` **仅在装备精灵为机器兔（索引 3）时**用 `EffectManager.Preload("elfin_carrot_robot_fx_skill", 3, -1)` 填充。
- 解决（分支中）：在 `InitAttackSkillFx` Postfix 中提前加载同一特效，仅在 `RobotSkill` Prefix 时塞入 `m_ElfinEffect`，并在 Finalizer 中置回 null。因暂停、连击、失败处理也会读取 `m_ElfinEffect`，故未常驻填充。
- 凛一侧即使 `InvokeRoleEffect()` 为 null，`SkillManager.SetEffectLocate` 也会判空，因此没有问题。

### 2.3 机器兔 MISS → PERFECT

- 仅筛选 `RobotSkill` 内部调用的 `TouchResult(…, isElfinSkill: true)`，将 `resultCode` 从 3 改为 4。
  在执行 `RobotSkill` 期间立起标志并于 Finalizer 中放下。判定显示、连击与统计均遵循该值。

### 2.4 左上角图标数字

- 图标位于 `UI_2D/Standard/PnlBattle/PnlBattleUI/PnlBattleOthers/Score/SkillIconGrid` 下，由 `Battle/OnGreat2Perfect`/`OnMiss2Great` 事件点亮。
- **游戏 UI 中没有绘制剩余次数的数字文本槽。** 网格里没有任何数字 Text（一次性 UI 诊断确认），像鲜血继承者（Blood Heir）的 `m_ImgCarrotRobotSkill_Img5` 一样，“5”似乎直接画在图片贴图里。
- 分支中为每个图标创建了 `HwaSkillCount` Text 子物体来写入剩余次数，实机可见数字。

---

## 3. 佑芽（齿轮）

### 3.1 原版判定 — 不是 GREAT 而是 MISS

- 佑芽是 `GCSkill`（`Character_15`）。`Apply` 设置 `BattleProperty.isGcCharacter`（@0x12B）= true、`maxHp` = 250。
  读取 `isGcCharacter` 的地方**只有 `GameMissPlay.MissCube` 一处**。
- `GameMusic.TimerStepTrigger(decimal ts)` 遍历判定时间槽（`TimeNodeOrder`，`[rbx+16]`=idx、`[rbx+18]`=result、`[rbx+28]`=isLast）：
  - 若槽位结果为 3（碰撞区间）、音符结果仍为 0 且角色在同一轨道 → 调用 `MissCube(idx, tick)`。
  - 若 `MissCube` 返回 true → 执行 `SkillManager.YumeSkill(idx)`（对音符设 `note_destroy`、角色移至 `pc` 骨骼位置、`sfx_block`）后跳过得分路径。
  - 若槽位为 `isLast` 且结果不为 1 → 正常通过路径：`TaskStageTarget.AddScore` → `SetPlayResult(idx, 4)` → `AddBlock`。
- `MissCube` 中的佑芽分支：音符类型 2（Block）&& `isGcCharacter` && `m_MissHardTime <= 0` → `SetPlayResult(idx, 1 = Miss)` + 成就计数 3001 → 返回 true。（若 `m_MissHardTime > 0` 则不受伤返回 false）
- 也就是说，**佑芽击碎的齿轮会被记为 MISS（1），不加分数也不计入跳过齿轮数**，只是不扣血。

### 3.2 分支实现

- `SkillManager.Apply` Postfix：`isGcCharacter = true`（不改 HP）。
- `MissCube` Prefix：若是齿轮 + 标志则跳过原方法，在相同条件（`m_MissHardTime <= 0`）下直接调用 `YumeSkill` 后返回 false → 走游戏正常通过路径记录，不触发成就计数（3001）。
- 实测问题：单个齿轮包含多个时间槽，碰撞区间内每个槽都会调用 `MissCube`，导致同一齿轮一帧内被击碎 3 次以上。
  原版靠在首个槽位记 Miss 来阻断。改为每局记录已击碎的 idx 使 `YumeSkill` 仅调用一次，并在实机确认为每个 idx 触发 1 次。
- **未确认**：结算界面中击碎的齿轮是否不计入 MISS，以及准确率与跳过齿轮数是否像躲过的齿轮一样正常增加。
  实测的那局在开局约 18 秒后即结束，没有留下结算界面日志。

---

## 4. 重启研究时

1. 将对应分支 rebase 到 main 后构建。
2. 佑芽需用带齿轮的曲目打**完整局直到结算界面**来确认 MISS 与准确率。（Star Trace 自定义谱面中齿轮为 0 个）
3. 在官方曲目中，修改后的判定会原样写入成绩记录；与强制 Perfect 同理，建议离线游玩。
