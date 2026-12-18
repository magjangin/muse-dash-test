[한국어](../../docs/experiments/GHOST_NOTE_ALPHA_HOLD.md) · [English](../../docs-en/experiments/GHOST_NOTE_ALPHA_HOLD.md) · [日本語](../../docs-ja/experiments/GHOST_NOTE_ALPHA_HOLD.md) · [简体中文](GHOST_NOTE_ALPHA_HOLD.md)

> 本文档为韩语原版的翻译。

# 👻 Ghost Note Alpha Hold（幽灵音符防透明化与着色分析）

> [!NOTE]
> 本技术规格书说明如何不破坏原有形态，通过**操纵 Spine 动画时间轴**而非修改 C# 逻辑，解决幽灵音符（UID `zzxxyy` 中 `xx=17`，`NoteType 4`）在判定线附近消失的问题。

---

## 1. 概述与解决原理

幽灵音符登场后在接近判定线时会逐渐变透明，并在判定前一刻完全消失。  
最初曾尝试修改 C# 侧的对象调度器或透明度属性，但分析结果表明**透明化的根因不在 C# 代码，而在 Spine 动画数据本身**。

* **Spine 动作分析**：
  幽灵音符的 Spine 动作仅有 3 个：
  1. `in` → `in_nor_44`：在 1.5 秒飞行时间（`dt=1.48s`）内播放的唯一飞行动画（削减 Alpha 的元凶）
  2. `note_out_g` → `out_g`：Great 判定时刻
  3. `note_out_p` → `out_p`：Perfect 判定时刻

* **解决原理**：
  在 `SpineActionController.PlayByKey`（Postfix）钩子中，当 `in` 动画刚刚开始时遍历正在播放的 `in_nor_44` 动画的 `ColorTimeline` / `TwoColorTimeline`，**仅将 Alpha 关键帧重写为 `1.0`**。
  不触碰位移、缩放、旋转时间轴，因此登场动作与位移轨迹完全保留原貌。

---

## 2. 实测淡出数据与缓存策略

### ⏱️ 淡出时间轴实测值
对 `in_nor_44` 动画（时长 2.1 秒）的 8 条颜色时间轴进行一次性转储分析后得知：
* 所有颜色时间轴均由 3 个关键帧（`t=0s`、`t=0.3s`、`t=结束`）构成。
* Alpha 值以 `0.796`（= `203/255`，幽灵音符原本的半透明度）维持到 `0.3 秒`，之后线性降至 `0`。
* **各部位完全消失时刻（`a=0`）**：
  * 手：`0.733 秒`
  * 嘴：`0.933 秒`
  * 眉毛：`1.100 秒`
  * 身体 / 眼睛：`1.267 秒`
* 由于远早于飞行结束时刻（`dt=1.48 秒`）就降为 0，在到达判定线前就已经不可见。

### 🔑 缓存键策略（`AnimCacheKey(IntPtr DataPtr, string AnimName)`）
共享同一资产的所有音符都会共用同一份 `SkeletonData`，因此每组组合仅执行一次 Alpha 修改以避免无效重复处理：
* **关键**：缓存键不是简单的动画名字符串，而是 **`AnimCacheKey` 值结构体（`IntPtr DataPtr`, `string AnimName`）** 组合，每帧无需拼接字符串实现零分配查找。
* 地面幽灵（`071701_road_nor_1`）与空中幽灵（`071704_air_nor_1`）属于不同的预制体/骨架，其 `SkeletonData` 指针不同，因此即使内部动画名同为 `in_nor_44` 也不会冲突，各自正常处理。

---

## 3. 幽灵音符调色盘与着色（Tint）分析

### 🎨 原版调色盘结构
幽灵音符插槽颜色与附件着色默认均为 `(1,1,1,1)`。也就是说颜色时间轴的 `#FFFFFF` 直接展现贴图原色，实测调色盘由 3 种像素颜色组成：
1. `#FF3EB9`（身体 / 手填充色）
2. `#A1099F`（轮廓线与眉毛）
3. `#FEE09C`（眼睛 / 嘴巴）

### 🌈 可调色范围（RGB 乘法运算）
可以通过修改时间轴的 RGB 关键帧来定制幽灵音符色调，但**由于是乘法着色，无法超出贴图原始通道值上限**：

| 部位 | 原色 | R 上限 | G 上限 | B 上限 | 可变范围 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **身体 / 手** | `#FF3EB9` | 100% | 24% | 73% | 红 ↔ 洋红 ↔ 紫 ↔ 靛蓝 |
| **眼睛 / 嘴巴** | `#FEE09C` | 100% | 88% | 61% | 黄 ↔ 橙 ↔ 绿 ↔ 薄荷 |
| **眉毛** | `#A1099F` | 63% | 3.5% | 62% | 极窄的紫色系 |

> [!WARNING]
> 因为身体的 G（绿）通道上限低至 `24%`，无法自然做出绿色或黄色幽灵音符（会出现身体发紫而眼嘴单独发绿的割裂感）。比原色更亮的颜色、纯白或粉彩色同样无法通过乘法着色实现，有此需求时必须通过 `CustomSkinInjector` 替换贴图。

> [!TIP]
> 齿轮、沙袋、长按、大小音符等**全音符种类着色可行性及实测分析规格**，请参阅 **[🎨 NOTE_COLOR_TINTING.md](./NOTE_COLOR_TINTING.md)**。

---

## 4. 开关配置系统（Config & Manifest）

幽灵音符防透明化功能同时支持全局设置与单曲设置：

1. **官方曲目**：`config.txt` 中的 `공식곡에서도 고스트 노트 보이기=true/false`（兼容旧版键名 `고스트노트보이기`）
2. **自定义曲目**：`hwa info.txt` 中的 `ghostnote=true/false`（`ShowGhostNotes` 属性）
3. **状态恢复（State Restoration）**：
   `SkeletonData` 在进程生命周期内常驻内存共享，因此在固定 Alpha 之后游玩关闭该功能的曲目时，必须**重新还原此前保存的原始 Alpha 值**（否则会导致在关闭的曲目中也一直看见幽灵音符）。

---

## 5. 已验证的 4 条死胡同（Dead Ends）

记录曾尝试过的方法，避免重复踩坑：

1. **挂钩 C# 消失相关方法**（`SetAlpha`、`SpineActionController.OnNoteDisappear`、`BaseEnemyObjectController.NoteDisappearLogic`）
   * ❌ 对幽灵音符而言，以上 C# 方法**一次都不会被调用**。
2. **替换为 `standby` 动画**
   * ❌ `in_nor_44` 动画内部还包含飞行位移变换数据，换成 `standby` 会导致音符停在屏幕中央不动。
3. **修改 BMS 注入 / ZZ 恢复层**
   * ❌ `NoteConfigData` 与 `MusicData` 中不存在 Alpha/透明度相关字段，无法在数据注入阶段控制。
4. **未指定 `Il2CppInterop` 重载签名**
   * ❌ 对 `OnNoteDisappear` / `NoteDisappearLogic` 打补丁时若不显式指定参数类型，会触发 `AmbiguousMatchException` 导致整个补丁类静默失效。

---

## 6. 已解决问题：“幽灵可见会自动失效”（截至 2026-10-17）

**现象**：明明开启了 Alpha 固定，但在重新进入场景或重试后幽灵音符又变回透明。

**原因（修正假说后已解决）**：两个缓存（`originalAlphas`、`opaqueAnimations`）使用了 `{骨架名}|{动画名}` 键且从未清空。切回场景重建 `SkeletonData` 后 Alpha 会还原为原版，但缓存仍记着“已写为不透明”并提前返回，导致未能重新覆写。

> [!NOTE]
> 并无直接目击 `[GhostNote.Probe]` 输出 `★불일치★` 日志的记录；修复后用户确认现象消失从而采信该假说。若日后再次复发，说明该原因并非全部真相。

**修复**（`7f71db0` → v0.17.7 零分配与生命周期加固）：
* 改用 `AnimCacheKey(IntPtr DataPtr, string AnimName)` 结构体作缓存键，新生成的 `SkeletonData` 始终被视为新条目重新覆写 Alpha（`PruneUnloadedAssets` 一并清理已卸载的 `SkeletonDataAsset` 条目）。
* 在 `PnlBattle.GameStart`（`PnlBattleGameStartPatch`）及场景切换时调用 `ResetCache()` 清空 `opaqueAnimations` 与曲目可见性缓存（不过进程内共享的 `SkeletonData` 原 Alpha 备份 `originalAlphas` 会保留用于 `GameRestart` 及恢复关闭曲目，v0.17.2 加固）。
* 移除了临时诊断代码（`ProbeCachedState` / `ReadMinAlpha` / `ScanAlpha` / `RecordProbePointer`）。若日后追查同类问题，请优先怀疑 §2 的缓存键策略。
