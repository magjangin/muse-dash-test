[한국어](../../docs/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [English](../../docs-en/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [日本語](../../docs-ja/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [简体中文](CUSTOM_ROLE_SLOT_EXPERIMENT.md)

> 本文档为韩语原版的翻译。

# 自定义角色槽位与复合技能实验记录（2026-11-14）

在 `PnlRole`（角色选择界面）中添加克隆自现有角色（贝斯凛 `Bassist`）的自定义槽位，并将 `999` 体力 + `GREAT/MISS → PERFECT` 999 次计数徽章 + 佑芽碎齿轮技能组合起来验证局内表现的实验。  
实机确认后已将 Mod 代码回退至实验前状态，并将实验期间确认的结构与注意事项保留于本文档。

## 1. 目的

- 验证通过克隆 `DBConfigCharacter` / `DBConfigLocalCharacter` / `PnlRole` 的方式能否安全插入新角色槽位，并跑通解锁、选择到进入战斗全流程
- 验证仅为克隆槽位同时绑定 3 种效果时能否无冲突运行：
  1. 最大体力 `999`（`BattleProperty.maxHp = 999`）
  2. `GREAT → PERFECT` 999 次、`MISS → PERFECT` 999 次（`SkillCounterPatch`）以及左上角 `SkillIconGrid` 徽章显示（`SkillCounterBadge`）
  3. 佑芽（Yume）击碎齿轮（`YumeGearSmashPatch`）

## 2. 实验配置（分支 `feature/custom-role-slot-experiment`）

- **角色槽位克隆（`CustomRoleSlotExperiment.cs`）**
  - 从 `DBConfigCharacter.m_Items` 克隆贝斯凛（`Bassist`）并追加为 `ClonedRoleIndex = 37`、`ClonedRoleOrder = 38`
  - 向 `DBConfigLocalCharacter.m_Items[37]` 注入本地化行 `[실험] 기타 린 (복제)`
  - 扩展 `PnlRoleSkinContainer.m_SelectedSkinIndexs` 长度并在 `RefreshButtonState` 中解锁（`BtnApply.ButtonState.Apply` / `InUse`，`hasGotCharacter = true`）
  - 初始化 `BattleProperty` 时若 `IsClonedRoleActive()` 则应用 `maxHp = 999`
- **999 计数器与左上角徽章（`SkillCounterPatch.cs`、`SkillCounterBadge.cs`）**
  - 设置 `BattleProperty.greatToPerfect = 999`、`missToGreat = 999`，并在 `Il2CppGameLogic.GameTouchPlay.TouchResult` 中扣减并转为 `PERFECT`
  - 通过 `Object.FindObjectOfType<SkillIconGridShowControl>()` 查找 `SkillIconGrid` 后保持 `ImgRampageSkill`、`ImgCarrotRobotSkill` 激活
- **佑芽击碎齿轮（`YumeGearSmashPatch.cs`）**
  - 在 `IsClonedRoleActive()` 条件下设置 `isGcCharacter = true`、绕过 `MissCube` 拦截、应用 `YumeSkill` 特效与正常通过分数

## 3. 实测结果与关键发现

- **槽位克隆与进入战斗**：`PnlRole` 中正常显示、解锁并选中了 `[실험] 기타 린 (복제)` 槽位，并在局内确认生成 `rock_girl_battle(Clone)` 以及底部体力条显示 `999/999`。
- **IL2CPP / 绑定注意事项**：
  - `ButtonState` 是 `BtnApply` 的嵌套类型（`BtnApply.ButtonState`）。
  - `GameTouchPlay` Harmony 目标不是 `GameBindings.GameTouchPlay`，而是 `Il2CppGameLogic.GameTouchPlay.TouchResult`。
- **左上角技能徽章（`SkillIconGrid`）实测发现**：
  - `SkillIconGridShowControl.Awake()`（ISIL 确认）仅在 `selectedElfinIndex == 9` 时隐藏 `SkillIconGrid`，但各个单独图标（`ImgRampageSkill`、`ImgCarrotRobotSkill`）在 `PnlBattle` 初始化过程中会再次被禁用（`active=False`）。若第 1 帧缓存了 `shownGreat`/`shownMiss` 后提前返回，图标会一直处于关闭状态，因此保持 `icon.gameObject.SetActive(true)` 必须与次数变化解耦。
  - 图标底部的默认 `1` 字样并不在本体精灵里，而是 **`Img1`~`Img5` 子对象**（`ChangeGreat1`、`ChangeMiss1`）。因此无需用背景框遮盖，只需通过 `SetActive(false)` 隐藏 `Img1`~`Img5`，再把 `999` 文本放在 `Img1` 的 `RectTransform` 位置即可自然融入游戏 UI。
  - HUD 标志性字体（`LuckiestGuy-Regular_150_115`）在首个音符判定时（`VictoryDataCache.PremiumFont`）才缓存，因此徽章刷新路径也必须重新确认并应用字体，否则会一直停留在 `Arial`。
- **初始化时机**：启动游戏后若未打开 `PnlRole` 就直接进曲，不会执行 `EnsureClonedRoleInjected`，导致 `ClonedRoleIndex = -1` 并以原版贝斯凛进局。若要做成正式功能，需连接到游戏启动/DB 加载阶段自动注入。

## 4. 清理状态

- 实验代码已回退，将 `main` 恢复至实验前状态。
- 临时实验分支（`feature/custom-role-slot-experiment`、`feature/skill-counter-999`、`feature/yume-gear-smash`）已删除清理。
