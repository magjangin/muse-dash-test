[한국어](../../docs/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [English](../../docs-en/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [日本語](../../docs-ja/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [简体中文](OFFLINE_CUSTOM_SANDBOX_GUIDE.md)

> 本文档为韩语原版的翻译。

# 🧪 离线自定义与个人研究用沙盒配置指南

本文档说明在本地测试环境中为顺畅进行离线自定义谱面与 Boss 演出实验而应用的**离线沙盒配置**的工作原理及建议使用方式。

---

## ⚙️ 配置文件（`save custom key/OFFLINE_SANDBOX.txt`）

首次运行 Mod 时，游戏目录下会自动生成默认值为**禁用**的 `save custom key/OFFLINE_SANDBOX.txt` 文件：

```ini
오프라인_샌드박스=비활성화
```

- **启用方法**：将值修改为 `오프라인_샌드박스=활성화`（允许空格：`오프라인_샌드박스 = 활성화`），保存后**重启游戏**。该标志在启动时读取一次，兼容 UTF-8、UTF-16、CP949（记事本 ANSI）和 Shift-JIS 编码。
- **禁用方法**：改回 `오프라인_샌드박스=비활성화` 后重启游戏。

---

## 🔍 工作原理

本 Mod 出于**本地开发与个人测试目的**，将 Steam 集成及外部网络请求安全地封装到离线沙盒环境中运行（`OfflineCustomSandbox.cs`、`OfflineSandboxRules.cs`、`OfflineNetworkSandboxPatches.cs`）。

1. **`SteamApps.BIsDlcInstalled` & `SteamApps.GetEarliestPurchaseUnixTime` 补丁**
   - 为保证离线环境下正常初始化并加载自定义曲目及资源，对 Steam 客户端的曲包授权校验返回已激活状态（`true`），并在查询购买时间（`GetEarliestPurchaseUnixTime`）时返回合法的历史 Unix 时间戳（`1600000000u`）。
2. **`SteamManager.DLCVerify` 补丁（Prefix + Postfix）**
   - 为防止在离线沙盒中因内部资源冲突或校验循环延迟导致本地测试中断，在调用前后强制注入有效性标志（`m_DoSomething1 = true`、`m_DoSomething3 = true`）。
3. **拦截官方服务器请求（`OfflineNetworkSandboxPatches`）**
   - 离线沙盒开启期间，拦截 `StandardNetworkRequest.Private_SendRequest`、`Il2CppPeroTools2.Commons.WebUtils.SendToUrl(PeroWebRequest)`、`ThinkingDataAnalyticsManager.InitSDK`、`GameAccountSystem.StartWebSocket`，并将 `m_RetryCount` 设为 `m_MaxRetryCount` 后直接走失败回调，从而将客户端在本地隔离，避免向官方服务器（`peropero.net`、`thinkingdata`）发送 HTTP 请求/重试、WebSocket、遥测与排行榜请求。（Steam API 初始化本身的离线模拟以 Goldberg Emulator 配置为前提。）
4. **拦截离线紫色报错弹窗（`ShowText.ShowInfo*` · `OfflineSandboxRules.ShouldSuppressErrorToast`）**
   - 在 `ShowText.ShowInfo`/`ShowInfoForChineseS`/`Show` Prefix 中从源头拦截因屏蔽外部服务器而触发的紫色提示条（`-1`、未知错误、公告栏/网络信息错误等）与 `[ShowInfo]` 错误日志，仅在 Verbose 日志中记录拦截事实。

> **需要重启说明**：`OFFLINE_SANDBOX.txt` 仅在游戏启动时由 `Initialize()` 调用 `Reload()` 读取 1 次（无额外文件监听），并据此决定 Harmony `Prepare()` 是否挂载相关补丁。修改文件后必须彻底退出游戏并重新启动才会生效。

---

## 🛡️ 离线沙盒目的与安全分析

> [!IMPORTANT]
> 本配置是旨在辅助**离线环境下进行个人研究与自定义谱面开发**的沙盒功能，不得用于侵犯他人权益或商业用途。

### 1. Steam 平台联动
* 本处理仅在本地内存中运行模拟，不会对 Steam 平台本身的账号状态或有效性产生任何影响，且经过安全隔离。

### 2. 防范局内在线封禁风险（非常重要）
* **注意事项**：若在开启离线沙盒功能的状态下向服务器上传限定/付费曲目的游玩成绩，服务器在核对购买记录后可能会对账号资料或排行榜采取限制措施。
* **建议做法**：游玩离线自定义谱面时，请务必断开网络连接或在离线模式下安全测试。

---

## 💡 离线环境建议安全准则

1. **避免上传在线排行榜**
   - 游玩自定义或研究用曲目期间，请避免提交排行榜分数或尝试云端存档同步。
2. **仅限开发与个人收藏使用**
   - 请仅将其用于制作个人收藏谱面、测试 Boss 阶段演出等原本的研究/开发目的。
