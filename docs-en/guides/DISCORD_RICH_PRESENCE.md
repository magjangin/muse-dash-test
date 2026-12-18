[한국어](../../docs/guides/DISCORD_RICH_PRESENCE.md) · [English](DISCORD_RICH_PRESENCE.md) · [日本語](../../docs-ja/guides/DISCORD_RICH_PRESENCE.md) · [简体中文](../../docs-zh-CN/guides/DISCORD_RICH_PRESENCE.md)

> This is a translation of the Korean document.

# Muse Dash Discord Rich Presence Modding & Integration Guide

This document records the technical specifications and know-how behind integrating Discord Rich Presence in the *Muse Dash* custom chart mod and hooking around limitations in the game's original C# logic.

---

## 1. Overview & Shift in Modding Strategy

### ❌ Limitations of the Old P/Invoke (External `discord-rpc.dll`) Approach
- Initially, an external `discord-rpc.dll` P/Invoke integration was attempted, but if the external DLL was missing from the user's game directory, it threw a `DllNotFoundException` and became disabled.

### ✅ Built-In `Il2Cpp.DiscordManager` Hooking (Final Approach)
- Muse Dash bundles the Discord SDK internally and communicates with the Discord client through the `Il2Cpp.DiscordManager` singleton class.
- By intercepting the core method of the game's built-in `DiscordManager` via a Harmony Prefix without any external DLL dependency, we gained 100% real-time control over Discord profile status.

---

## 2. Core Method Analysis & Original Game C# Behavior

### 🔑 Crucial Target Method
```csharp
Il2Cpp.DiscordManager.SetUpdateActivity(bool isPlaying, string levelInfo)
```

### ⚠️ Game's Original Overwrite Mechanism & Bypass Technique

1. **Behavior when `isPlaying = false`**:
   - The original C# method body ignores whatever is passed in the `levelInfo` parameter and forcibly overwrites Discord SDK `Activity.State` with **`"In Menu"`**.
   - As a result, when stopping on a song in the song list / song selection panel, the Discord profile kept showing **"In Menu"**.

2. **Behavior when `isPlaying = true`**:
   - The game engine passes the `levelInfo` string untouched to the Discord SDK.

3. **Solution (Prefix Intercept & Force `isPlaying = true`)**:
   - The Harmony Prefix takes `ref bool isPlaying` and `ref string levelInfo` by reference.
   - When selecting a custom song, it overwrites `levelInfo = $"{title} - {artist} (곡 선택 중)"` and **forces `isPlaying = true`**, preventing the original logic from overwriting it with `"In Menu"`.

---

## 3. Per-Panel State Control Logic (`DiscordManagerDebugPatches.cs`)

### 📱 Panel Context Checks
- **`IsStageSelectionContextActive()`**: Checks `activeInHierarchy` of `PnlStage` (song select panel) or `PnlPreparation` (song prep panel).
- **`IsInBattleStageContext()`**: Checks `activeInHierarchy` of `PnlBattle` (battle panel).

### 🔄 State Transition Matrix

| Screen Context | `isSelectionActive` | `isInBattle` | `levelInfo` Modification | Force `isPlaying` | Final Discord Display |
| :--- | :---: | :---: | :--- | :---: | :--- |
| **Home Panels (Main Menu / Settings / Character)** | `False` | `False` | Explicitly assign `"In Menu"` | `False` | `In Menu` (original game behavior restored) |
| **Song List / Song Select Panel** | `True` | `False` | `{title} - {artist} (곡 선택 중)` | `True` | `Title - Artist (곡 선택 중)` |
| **In-Game Battle** | `False/True` | `True` | `{title} - {artist} (플레이 중)` | `True` | `Title - Artist (플레이 중)` |

---

## 4. Source Code Integration Structure

- **[DiscordManagerDebugPatches.cs](../../muse%20dash%20test/Patches/Diagnostics/DiscordManagerDebugPatches.cs)**:
  - Implements `DiscordManager.SetUpdateActivity` Prefix/Postfix hooks and panel state guards
- **[DiscordPresenceManager.cs](../../muse%20dash%20test/Integration/DiscordPresenceManager.cs)**:
  - Helper to resolve song title/artist by UID (`ResolveSongDetails`)
- **[CustomPlaySession.cs](../../muse%20dash%20test/Core/CustomPlaySession.cs)**:
  - Calls `DiscordPresenceManager.UpdateForSelection(uid)` on song browsing/selection events (gated by `EnableDiscordRPC`)
- **[HwaMenuBgmController.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.cs)**:
  - Calls `DiscordPresenceManager.SetIdleState()` when leaving the song select panel (`StopCustomMenuBgm`) to restore menu state (gated by `EnableDiscordRPC`)
- **[PnlBattleGameStartPatch.cs](../../muse%20dash%20test/Patches/Battle/PnlBattleGameStartPatch.cs)**:
  - Calls `DiscordPresenceManager.UpdateForPlaying` at battle start (`PnlBattle.GameStart` Postfix)
- **[CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs)**:
  - Calls `DiscordPresenceManager.SetResults` when saving custom song results to show `CLEAR!`/`FULL COMBO!`/`ALL PERFECT!` and accuracy

---

## 5. Config Toggle & Privacy (Verified Against Code on 2026-11-29)

### Turning `EnableDiscordRPC=false` Stops All Mod-Side Discord Integration

Setting `EnableDiscordRPC` (in `MelonPreferences`) to `false` disables all paths below:

| Path | Behavior |
| :--- | :--- |
| `DiscordPresenceManager` (`UpdateForSelection`, `UpdateForPlaying`, `SetResults`, `SetIdleState`) | Returns immediately when `ModConfig.EnableDiscordRPC` is `false`, skipping transmission |
| `CustomPlaySession.RememberMusicSelection` / `HwaMenuBgmController.StopCustomMenuBgm` | Never calls `DiscordManager` directly; goes through the gate in `DiscordPresenceManager` |
| `DiscordManagerDebugPatches` (`SetUpdateActivity` Prefix/Postfix) | `Prepare()` checks `ModConfig.EnableDiscordRPC \|\| Verbose`, and the first line of the Prefix also checks `EnableDiscordRPC` so original arguments are untouched |

> **Note**: The base game's own built-in Discord Rich Presence remains active. To hide game activity altogether, disable "Display current activity as a status message" in Discord app settings.

### What Others Can See

* While selecting or playing a song, the **song title and artist** appear on your Discord profile. For custom songs, the title and artist written in the song folder's `info.txt` are sent verbatim, so do not put names you wouldn't want others to see.
* Custom song results also display accuracy and `ALL PERFECT!`/`FULL COMBO!`/`CLEAR!` status.
* Official songs also show `공식 차트`/`공식 플레이`. This feature does not apply exclusively to custom songs.
* There is no periodic polling loop; updates are sent once per event listed above (paths routed through `DiscordPresenceManager` also avoid re-sending identical payloads). The old empty per-frame `Update()` method was removed.

---

*Last written: 2026-07-25 · Sections 4–5 updated after code cross-check on 2026-11-29*  
*Authors: 화영왕 (Hwa-young-wang) & Antigravity AI*
