[한국어](../../docs/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [English](OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [日本語](../../docs-ja/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [简体中文](../../docs-zh-CN/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md)

> This is a translation of the Korean document.

# 🧪 Offline Custom & Personal Research Sandbox Guide

This document explains the mechanism and recommended usage of the **Offline Sandbox configuration** used in a local test environment to smoothly run offline custom charts and boss presentation experiments.

---

## ⚙️ Configuration File (`save custom key/OFFLINE_SANDBOX.txt`)

On first launch, the mod automatically creates `save custom key/OFFLINE_SANDBOX.txt` under the game folder with the default value (**disabled**):

```ini
오프라인_샌드박스=비활성화
```

- **To enable**: Change the value to `오프라인_샌드박스=활성화` (spaces allowed: `오프라인_샌드박스 = 활성화`), save, and **restart the game**. This flag is read once on startup and supports UTF-8, UTF-16, CP949 (Notepad ANSI), and Shift-JIS encodings.
- **To disable**: Change it back to `오프라인_샌드박스=비활성화` and restart the game.

---

## 🔍 How It Works

For **local development and personal testing**, the mod safely wraps Steam integration and outbound network requests into an offline sandbox environment (`OfflineCustomSandbox.cs`, `OfflineSandboxRules.cs`, `OfflineNetworkSandboxPatches.cs`).

1. **`SteamApps.BIsDlcInstalled` & `SteamApps.GetEarliestPurchaseUnixTime` Patches**
   - To ensure custom songs and resources initialize and load properly offline, library entitlement queries from the Steam client simulate an active state (`true`), and purchase time queries (`GetEarliestPurchaseUnixTime`) return a valid historical Unix timestamp (`1600000000u`).
2. **`SteamManager.DLCVerify` Patch (Prefix + Postfix)**
   - Forcibly injects validation flags (`m_DoSomething1 = true`, `m_DoSomething3 = true`) before and after the call so internal resource conflicts or verification loop delays inside the offline sandbox do not halt local build tests.
3. **Official Server Request Blocking (`OfflineNetworkSandboxPatches`)**
   - While the offline sandbox is enabled, `StandardNetworkRequest.Private_SendRequest`, `Il2CppPeroTools2.Commons.WebUtils.SendToUrl(PeroWebRequest)`, `ThinkingDataAnalyticsManager.InitSDK`, and `GameAccountSystem.StartWebSocket` are intercepted, `m_RetryCount` is set to `m_MaxRetryCount`, and the failure callback is invoked. This isolates the client locally so HTTP requests/retries, WebSockets, telemetry, and leaderboard requests never leave toward official servers (`peropero.net`, `thinkingdata`). (Offline emulation of `SteamAPI` initialization itself assumes a Goldberg Emulator setup.)
4. **Offline Purple Error Toast Suppression (`ShowText.ShowInfo*` · `OfflineSandboxRules.ShouldSuppressErrorToast`)**
   - Blocks purple error toast banners (`-1`, unknown error, bulletin/network info errors, etc.) and `[ShowInfo]` error logs triggered by server blocking at the `ShowText.ShowInfo`/`ShowInfoForChineseS`/`Show` Prefix, isolating only a Verbose log noting the suppression.

> **Restart Required**: `OFFLINE_SANDBOX.txt` is read once during startup when `Initialize()` calls `Reload()` (there is no file watcher) and controls whether Harmony `Prepare()` applies these patches. After editing the file, fully close and restart the game for changes to take effect.

---

## 🛡️ Offline Sandbox Purpose & Security Analysis

> [!IMPORTANT]
> This setup is a sandbox feature intended to assist **personal research and custom chart development in an offline environment**. It must not be used to infringe on others' rights or for commercial purposes.

### 1. Steam Platform Integration
* This handling is an in-memory local simulation only. It does not affect the state or validity of your Steam account on the Steam platform itself and remains safely isolated.

### 2. Avoiding In-Game Online Sanctions (Very Important)
* **Caution**: If play scores for DLC/exclusive songs are transmitted to the server while the offline sandbox feature is active, purchase-history verification on the server may result in account profile or leaderboard restrictions.
* **Recommended Practice**: When playing offline custom charts, always disconnect from the internet or test safely in offline mode.

---

## 💡 Recommended Safety Guidelines for Offline Environments

1. **Prevent Online Leaderboard Uploads**
   - While playing custom or research charts, avoid submitting leaderboard scores or triggering cloud save synchronization.
2. **Use for Development & Personal Archival Only**
   - Please use this solely for its intended research/development purposes such as personal chart creation and boss phase experiments.
