[한국어](../../docs/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [English](../../docs-en/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [日本語](OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [简体中文](../../docs-zh-CN/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md)

> このドキュメントは韓国語版の翻訳です。

# 🧪 オフラインカスタムおよび個人研究用サンドボックス構成ガイド

このドキュメントは、ローカルテスト環境でオフラインカスタム譜面およびボス演出実験を円滑に進めるために適用された **オフラインサンドボックス構成** の動作原理と推奨使用法について説明します。

---

## ⚙️ 設定ファイル（`save custom key/OFFLINE_SANDBOX.txt`）

MOD を初回起動すると、ゲームフォルダ配下に `save custom key/OFFLINE_SANDBOX.txt` ファイルがデフォルト値（**無効化**）で自動生成されます。

```ini
오프라인_샌드박스=비활성화
```

- **有効化するには**：値を `오프라인_샌드박스=활성화`（空白可：`오프라인_샌드박스 = 활성화`）へ書き換えて保存した後、**ゲームを再起動**します。このフラグは起動時に1度だけ読み込まれ、UTF-8・UTF-16・CP949（メモ帳 ANSI）・Shift-JIS エンコーディングをすべて認識します。
- **無効化するには**：`오프라인_샌드박스=비활성화` に戻してゲームを再起動します。

---

## 🔍 動作原理

本 MOD は **ローカル開発および個人テスト目的** で、Steam 連携と外部ネットワークリクエストをオフラインサンドボックス環境へ安全にラッピング（Wrapping）して動作します（`OfflineCustomSandbox.cs`、`OfflineSandboxRules.cs`、`OfflineNetworkSandboxPatches.cs`）。

1. **`SteamApps.BIsDlcInstalled` & `SteamApps.GetEarliestPurchaseUnixTime` パッチ**
   - ローカル環境でカスタム曲およびリソースを正常に初期化・ロードできるよう、Steam クライアントからのライブラリ検証呼び出しに対して有効状態（`true`）をシミュレートし、購入時刻（`GetEarliestPurchaseUnixTime`）に有効な過去の Unix タイムスタンプ（`1600000000u`）を返します。
2. **`SteamManager.DLCVerify` パッチ（Prefix + Postfix）**
   - オフラインサンドボックス内で内部リソース競合や検証ループ遅延によりローカルビルドテストが中断されるのを防ぐため、呼び出し前後に有効性フラグ（`m_DoSomething1 = true`、`m_DoSomething3 = true`）を強制注入します。
3. **公式サーバーリクエスト遮断（`OfflineNetworkSandboxPatches`）**
   - オフラインサンドボックスが有効の間、`StandardNetworkRequest.Private_SendRequest`、`Il2CppPeroTools2.Commons.WebUtils.SendToUrl(PeroWebRequest)`、`ThinkingDataAnalyticsManager.InitSDK`、`GameAccountSystem.StartWebSocket` を遮断し、`m_RetryCount = m_MaxRetryCount` に揃えてから失敗コールバックへ渡すことで、公式サーバー（`peropero.net`、`thinkingdata`）への HTTP リクエスト/リトライ・WebSocket・テレメトリおよびランキングリクエストが外へ出ないようローカルで隔離します。（Steam API 初期化自体のオフラインエミュレーションは Goldberg Emulator 構成を前提とします。）
4. **オフライン紫色エラーポップアップ遮断（`ShowText.ShowInfo*` · `OfflineSandboxRules.ShouldSuppressErrorToast`）**
   - 外部サーバー遮断によりゲームが表示する紫色トーストバナー（`-1`、未知のエラー、掲示板/ネットワーク情報エラー等）と `[ShowInfo]` エラーログを `ShowText.ShowInfo`/`ShowInfoForChineseS`/`Show` Prefix で根本遮断し、遮断事実のみを Verbose ログとして隔離します。

> **再起動必要案内**：`OFFLINE_SANDBOX.txt` はゲーム起動時に `Initialize()` から `Reload()` を1回呼んで読み込み（別途ファイル監視なし）、Harmony `Prepare()` の適用可否を決定します。ファイルを編集した後はゲームを完全に終了してから再起動してください。

---

## 🛡️ オフラインサンドボックスの目的およびセキュリティ分析

> [!IMPORTANT]
> 本構成は **オフライン環境での個人研究およびカスタム譜面開発** を支援するためのサンドボックス機能です。他者の権利を侵害したり商業目的で使用してはなりません。

### 1. Steam プラットフォーム連携
* 本処理はローカルメモリ上でのみ動作するシミュレーションです。Steam プラットフォーム自体のアカウント状態や有効性には一切影響を与えず、安全に隔離されています。

### 2. インゲームオンライン制裁リスク防止（非常に重要）
* **注意事項**：オフラインサンドボックス機能が有効な状態で専用曲のプレイスコアをサーバーへ送信すると、サーバー側の購入履歴照合検証によりアカウントプロフィールやランキング制限措置を受ける可能性があります。
* **推奨行動**：オフラインカスタム譜面のプレイ時には必ずインターネット接続を遮断するか、オフラインモードで安全にテストを実施することを推奨します。

---

## 💡 オフライン環境 推奨安全ルール

1. **オンラインランキングアップロード防止**
   - カスタムおよび研究用楽曲をプレイしている間は、ランキングスコア登録やクラウドデータ同期の試行を避けてください。
2. **開発および個人所蔵用としての活用**
   - 個人所蔵譜面の制作やボスフェーズ演出実験など、本来の研究/開発目的のみでご利用ください。
