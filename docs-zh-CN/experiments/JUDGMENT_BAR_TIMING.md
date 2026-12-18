[한국어](../../docs/experiments/JUDGMENT_BAR_TIMING.md) · [English](../../docs-en/experiments/JUDGMENT_BAR_TIMING.md) · [日本語](../../docs-ja/experiments/JUDGMENT_BAR_TIMING.md) · [简体中文](JUDGMENT_BAR_TIMING.md)

> 本文档为韩语原版的翻译。

# 判定条误差计算核查（REA）

使用 REA（Ghidra）反编译游戏本体，对照判定条（[JudgmentBar.cs](../../muse%20dash%20test/Patches/Battle/Hud/JudgmentBar.cs)）显示的误差与游戏实际用于判定的误差是否一致的核查记录。

- 核查日期：2026-10-25，游戏 6.7.0（IL2CPP），Mod v0.11.0
- 方法：用 `rea-hwa/tools/pe_slice.py` 从 `GameAssembly.dll` 切出目标函数，再经 REA `open_binary`（provider `ghidra`） → `procedure_pseudo_code`；字段偏移通过 `ilspycmd -t` 对照 `cpp2il_out` 确认。
- **仅作静态分析。** 下文“待确认”项需通过实机日志确定；本次核查未修改 Mod 代码。

---

## 1. 游戏自身的判定方式（已确认）

| 阶段 | 游戏函数 | 作用 |
| --- | --- | --- |
| 基准时钟 | `GameGlobal.stopwatch`（`System.Diagnostics.Stopwatch`） | 自曲目开始经过的真实时间 |
| 曲目时刻 | `StageBattleComponent.timeFromMusicStart`（RVA `0x1D77440`） | `stopwatch.ElapsedMilliseconds / 1000`（秒，float） |
| 输入时刻 | `TouchScript.KeyHandler`（RVA `0x531CE0`） | 在按键落下的当下记录 `TouchScript.tickTime = timeFromMusicStart` |
| 查询判定格 | `GameTouchPlay.TouchActionResult`（RVA `0x1E684A0`） → `StageBattleComponent.GetTimeNodeByTick(float)`（RVA `0x1D71C30`） | 将 `GameGlobal.gTouch.tickTime` 转为 `(int)(tick * 1000)` 毫秒键，在 `m_TimeNodeOrders` 中查找该毫秒对应的判定格列表 |
| 判定格 | `TimeNodeOrderFactory.CreateNoteTicks` → `TimeNodeOrder.CopyTimeNodeOrder` | 在音符时刻前后生成 **1ms 间隔** 槽位；若槽位毫秒误差超出该音符的 Perfect 范围则 `result = Great(3)`，否则 `Prefect(4)` |
| 判定范围 | `NoteConfigData.left/right_perfect_range`、`left/right_great_range` + `BattleProperty.hitRangeAddValue`（`TimeNodeOrderFactory.RangeFixed`） | **每个音符各自独立**拥有范围，且角色技能可将其拓宽（如 `BlackSkill` +0.01 秒） |
| 结果传递 | `GameTouchPlay.TouchResult(idx, resultCode, actionType, tno, ...)` | 将查到槽位的 `result` 作为 `resultCode` 传入 |

也就是说，游戏实际使用的误差是 **`tickTime − 音符时刻`（1ms 精度）**，而判定等级则通过将该误差与**单音符独立范围**比较来决定。

## 2. 判定条原本的做法

```csharp
float gap = (GameGlobal.gGameMusic.m_LastMusicTick / 1000f) - (float)tno.md.tick;   // TouchResult Postfix
// 颜色: |gap| <= 50ms 金色, <= 130ms 绿色, 其余偏早(蓝)/偏晚(红)
```

- `GameMusic.m_LastMusicTick` 由 `GameMusicFixTimerUpdate`（RVA `0x4956F0`）和 `GameMusicTimerUpdate`（RVA `0x4957D0`）填入 `(float)StageBattleComponent.realTimeTick`，而 `realTimeTick`（RVA `0x1D772A0`）即 `stopwatch.ElapsedMilliseconds`。

## 3. 对照结果

| 项目 | 结论 | 内容 |
| --- | --- | --- |
| 时钟 | ✅ 一致 | 两者均使用 `GameGlobal.stopwatch`，单位（ms → 秒换算）也正确。 |
| 读取时刻 | ⚠️ 不同（待确认） | 游戏在**按键按下瞬间**存入 `tickTime`，而判定条读取的是**上一次 GameMusic 定时器更新时**写入的 `m_LastMusicTick`。同一帧内几乎无差异，但视更新顺序与周期最多可能相差一个更新间隔。具体幅度需实测；若要完全等于游戏判定所用值，`GameGlobal.gTouch.tickTime − md.tick` 才是精确值。 |
| 判定格单位 | ✅ 无问题 | 游戏判定格本身为 1ms 间隔，与判定条的 ms 精度一致。 |
| 颜色基准（±50 / ±130ms） | ⚠️ 可能与游戏不同 | 游戏每个音符的 Perfect/Great 范围各不相同且受技能加成（`hitRangeAddValue`）；判定条此前用固定阈值，可能与实际判定颜色不一致（如黑衣玛莉嘉打出了 Perfect 却显示绿条）。各音符实值尚未静态提取，若按真实等级着色的正确做法是看 `resultCode`（或 `tno.result`）。 |
| 与强制 Perfect 的关系 | ✅ 无问题 | 颜色仅看误差决定，即便强制 Perfect 改写了 `resultCode`，判定条仍显示真实打击时机（符合设计意图）。 |
| 排除长按/连打 | ✅ 正确 | 长按中间/尾部和连打期间 `OnControllerHit` 每格都会调用 `TouchResult`（`LongPressController` ISIL），因此过滤 `isLongPressing`/`isLongPressEnd`/`isMuling` 格是正确的；长按头部按普通打击记录。 |
| 注释错误 | 📝 代码注释 | 钩子里的 `// Miss(0)` 注释是错的：`TaskResult` 为 `None=0, Miss=1, Cool=2, Great=3, Prefect=4`。代码只过滤 `resultCode == 0`（None），没有判定格的输入根本不会进入 `TouchResult`。 |

## 4. 结论

误差的**时钟与单位均正确**，但有两点可能与游戏实际判定所用值不同：

1. 读取时刻：用 `GameGlobal.gTouch.tickTime` 代替 `m_LastMusicTick` 即可与游戏完全一致。
2. 颜色基准：用 `resultCode` 代替固定 ±50/±130ms 选取等级，即可反映各音符范围与技能加成。

两者均需改代码，本次核查仅作记录；改动前可用实机日志先测第 1 项的实际偏差大小（`m_LastMusicTick` vs `tickTime`）来排优先级。

---

## 5. 2026-11-29 修复落实（`fix/judgment-detection`）

已将上述结论 1、2 与 `resultCode` 过滤修复落实到 `JudgmentBar.cs`：

- **打击判定过滤**：将原仅过滤 `resultCode == 0` 改为仅放行真实打击判定（`Cool=2`、`Great=3`、`Prefect=4`），排除 `None=0`、`Miss=1`、`JumpOver=5`、`Fever=6`。
- **输入时刻修正**：优先采用 `GameGlobal.gTouch.tickTime`，但为防止自动演奏等不经过 `KeyHandler` 的路径使用未刷新的旧 `tickTime`，仅当其与 `m_LastMusicTick / 1000f` 相差在 0.25 秒以内时才采用，否则回退至 `m_LastMusicTick / 1000f`。
- **颜色与文案基准**：正常游玩时遵循 `resultCode`（`Prefect` / `Great` / `Cool`）体现单音符判定范围与技能加成；仅在开启强制 Perfect（`ForcePerfect`）期间沿用原误差阈值（±50/±130ms）以展示真实打击时机。
