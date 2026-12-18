[한국어](../../docs/guides/DISCORD_RICH_PRESENCE.md) · [English](../../docs-en/guides/DISCORD_RICH_PRESENCE.md) · [日本語](../../docs-ja/guides/DISCORD_RICH_PRESENCE.md) · [简体中文](DISCORD_RICH_PRESENCE.md)

> 本文档为韩语原版的翻译。

# Muse Dash Discord Rich Presence 模组开发与集成指南

本文档记录在 *Muse Dash* 自定义谱面 Mod 中成功接入 Discord Rich Presence，并通过挂钩解决游戏原版 C# 逻辑限制的技术规格与经验。

---

## 1. 概述与模组策略转型

### ❌ 传统 P/Invoke（外部 `discord-rpc.dll`）方案的局限
- 起初尝试过外部 `discord-rpc.dll` P/Invoke 接入方式，但如果用户的游戏运行环境中缺少该外部 DLL，就会抛出 `DllNotFoundException` 并导致功能失效。

### ✅ 挂钩游戏内置 `Il2Cpp.DiscordManager` 方案（最终采用）
- Muse Dash 本身内置了 Discord SDK，并通过 `Il2Cpp.DiscordManager` 单例类与 Discord 客户端通信。
- 无需依赖外部 DLL，通过 Harmony Prefix 拦截游戏内置 `DiscordManager` 的核心方法，即可 100% 实时控制 Discord 个人资料状态。

---

## 2. 核心方法分析与游戏原版 C# 行为特性

### 🔑 关键核心方法
```csharp
Il2Cpp.DiscordManager.SetUpdateActivity(bool isPlaying, string levelInfo)
```

### ⚠️ 游戏原版覆盖机制与绕过技巧

1. **`isPlaying = false` 时的特性**：
   - 游戏原版 C# 方法体逻辑会无视 `levelInfo` 参数传入的内容，强行将 Discord SDK `Activity.State` 覆写为 **`"In Menu"`** 后发送。
   - 这导致在曲目列表或选曲面板选定曲目并停留时，Discord 资料仍一直显示 **"In Menu"**。

2. **`isPlaying = true` 时的特性**：
   - 游戏引擎会将 `levelInfo` 参数字符串原封不动地传给 Discord SDK。

3. **解决方案（Prefix 拦截并强制 `isPlaying = true`）**：
   - 在 Harmony Prefix 中通过 `ref bool isPlaying` 与 `ref string levelInfo` 按引用接收参数。
   - 选中自定义曲目时将 `levelInfo` 改写为 `$"{title} - {artist} (곡 선택 중)"`，并**强制切换 `isPlaying = true`**，从而彻底阻断原版逻辑的 `"In Menu"` 覆盖。

---

## 3. 分界面状态控制逻辑（`DiscordManagerDebugPatches.cs`）

### 📱 面板上下文判断函数
- **`IsStageSelectionContextActive()`**：检查 `PnlStage`（选曲面板）或 `PnlPreparation`（准备面板）的 `activeInHierarchy` 状态。
- **`IsInBattleStageContext()`**：检查 `PnlBattle`（战斗面板）的 `activeInHierarchy` 状态。

### 🔄 状态转换矩阵

| 界面上下文 | `isSelectionActive` | `isInBattle` | `levelInfo` 修改 | 强制 `isPlaying` | Discord 最终显示 |
| :--- | :---: | :---: | :--- | :---: | :--- |
| **主界面面板（主页/设置/角色）** | `False` | `False` | 显式赋值 `"In Menu"` | `False` | `In Menu`（恢复游戏原版） |
| **曲目列表 / 选曲面板** | `True` | `False` | `{title} - {artist} (곡 선택 중)` | `True` | `曲名 - 曲师 (곡 선택 중)` |
| **局内战斗中** | `False/True` | `True` | `{title} - {artist} (플레이 중)` | `True` | `曲名 - 曲师 (플레이 중)` |

---

## 4. 源码引用联动结构

- **[DiscordManagerDebugPatches.cs](../../muse%20dash%20test/Patches/Diagnostics/DiscordManagerDebugPatches.cs)**：
  - 实现 `DiscordManager.SetUpdateActivity` Prefix/Postfix 钩子与面板状态守卫
- **[DiscordPresenceManager.cs](../../muse%20dash%20test/Integration/DiscordPresenceManager.cs)**：
  - 基于 UID 解析曲目标题与曲师信息的辅助类（`ResolveSongDetails`）
- **[CustomPlaySession.cs](../../muse%20dash%20test/Core/CustomPlaySession.cs)**：
  - 在浏览和选择曲目事件时调用 `DiscordPresenceManager.UpdateForSelection(uid)`（受 `EnableDiscordRPC` 门控）
- **[HwaMenuBgmController.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.cs)**：
  - 离开选曲面板（`StopCustomMenuBgm`）时调用 `DiscordPresenceManager.SetIdleState()` 恢复菜单状态（受 `EnableDiscordRPC` 门控）
- **[PnlBattleGameStartPatch.cs](../../muse%20dash%20test/Patches/Battle/PnlBattleGameStartPatch.cs)**：
  - 开始战斗（`PnlBattle.GameStart` Postfix）时调用 `DiscordPresenceManager.UpdateForPlaying`
- **[CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs)**：
  - 保存自定义曲成绩时通过 `DiscordPresenceManager.SetResults` 显示 `CLEAR!`/`FULL COMBO!`/`ALL PERFECT!` 及准确率

---

## 5. 配置开关与隐私说明（2026-11-29 代码对照）

### 将 `EnableDiscordRPC=false` 关闭后，Mod 侧所有 Discord 联动均会停止

将 `EnableDiscordRPC`（MelonPreferences）设为 `false` 后，以下路径会全部禁用：

| 路径 | 行为 |
| :--- | :--- |
| `DiscordPresenceManager`（`UpdateForSelection`、`UpdateForPlaying`、`SetResults`、`SetIdleState`） | 当 `ModConfig.EnableDiscordRPC` 为 `false` 时立即返回，跳过发送 |
| `CustomPlaySession.RememberMusicSelection` / `HwaMenuBgmController.StopCustomMenuBgm` | 不直接调用 `DiscordManager`，统一经过 `DiscordPresenceManager` 门控 |
| `DiscordManagerDebugPatches`（`SetUpdateActivity` Prefix/Postfix） | `Prepare()` 检查 `ModConfig.EnableDiscordRPC \|\| Verbose`，且 Prefix 首行同样检查 `EnableDiscordRPC` 以保证不修改原参数 |

> **说明**：游戏本体自带的基础 Discord Rich Presence 联动仍会保持。若要连游戏本身的活动展示一并隐藏，请在 Discord 应用设置中关闭“显示当前活动状态”。

### 别人能看到什么

* 在选曲和游玩过程中，**曲目标题和曲师**会显示在 Discord 个人资料中。自定义曲目会直接发送曲目文件夹 `info.txt` 中填写的标题和曲师，请勿填写不便公开展示的名称。
* 自定义曲目的结算结果还会显示准确率以及 `ALL PERFECT!`/`FULL COMBO!`/`CLEAR!` 状态。
* 官方曲目同样会显示为 `공식 차트`/`공식 플레이`，该功能并不仅限于自定义曲目。
* 不存在定时轮询发送机制，仅在上述事件发生时发送一次（经过 `DiscordPresenceManager` 的路径也不会重复发送相同内容）。以前每帧调用的空 `Update()` 已经移除。

---

*最后撰写：2026-07-25 · 2026-11-29 对照代码后更新第 4~5 章*  
*作者：화영왕 (Hwa-young-wang) & Antigravity AI*
