[한국어](../../docs/guides/DISCORD_RICH_PRESENCE.md) · [English](../../docs-en/guides/DISCORD_RICH_PRESENCE.md) · [日本語](DISCORD_RICH_PRESENCE.md) · [简体中文](../../docs-zh-CN/guides/DISCORD_RICH_PRESENCE.md)

> このドキュメントは韓国語版の翻訳です。

# Muse Dash Discord Rich Presence モッディング＆統合ガイド

このドキュメントは、*Muse Dash* カスタム譜面 MOD において Discord Rich Presence（リッチプレゼンス）を連携し、ゲーム元 C# ロジックの動作制限をフッキングによって解決した技術仕様およびノウハウを記録します。

---

## 1. 概要およびモッディング戦略の転換

### ❌ 従来 P/Invoke（外部 `discord-rpc.dll`）方式の限界
- 当初は外部 `discord-rpc.dll` による P/Invoke 連携を試みましたが、ユーザーのゲーム実行環境に外部 DLL が存在しない場合 `DllNotFoundException` が発生し無効化される限界がありました。

### ✅ ゲーム内蔵 `Il2Cpp.DiscordManager` フッキング方式（最終採用）
- Muse Dash は独自に Discord SDK を内蔵しており、`Il2Cpp.DiscordManager` シングルトンクラスを通じて Discord クライアントと通信します。
- 外部 DLL 依存なしでゲーム内蔵 `DiscordManager` の中核メソッドを Harmony Prefix で横取りすることで、Discord プロフィール状態を100%リアルタイム制御できるようになりました。

---

## 2. 中核メソッド解析およびゲーム元 C# 動作特性

### 🔑 決定的中核メソッド
```csharp
Il2Cpp.DiscordManager.SetUpdateActivity(bool isPlaying, string levelInfo)
```

### ⚠️ ゲーム元の上書きメカニズムと回避手法

1. **`isPlaying = false` 時の特性**：
   - ゲーム元 C# メソッド本体のロジックは `levelInfo` 引数に何が渡されてもそれを無視し、Discord SDK `Activity.State` を強制的に **`"In Menu"`** テキストで上書きして送信します。
   - これにより、曲一覧/選曲パネルで曲を選んで止まっている間も Discord プロフィールが常に **"In Menu"** と表示され続ける現象が発生していました。

2. **`isPlaying = true` 時の特性**：
   - ゲームエンジンが `levelInfo` 引数文字列を加工せず Discord SDK へそのまま渡します。

3. **解決策（Prefix Intercept & Force `isPlaying = true`）**：
   - Harmony Prefix で `ref bool isPlaying` および `ref string levelInfo` 引数を参照受け取りします。
   - カスタム曲選択時に `levelInfo = $"{title} - {artist} (곡 선택 중)"` で上書きし、**`isPlaying = true` へ強制スイッチング**することで元ロジックによる `"In Menu"` 上書きを根本遮断します。

---

## 3. 画面パネル別状態制御ロジック（`DiscordManagerDebugPatches.cs`）

### 📱 パネルコンテキスト判定関数
- **`IsStageSelectionContextActive()`**：`PnlStage`（選曲パネル）または `PnlPreparation`（準備パネル）の `activeInHierarchy` を確認。
- **`IsInBattleStageContext()`**：`PnlBattle`（バトルパネル）の `activeInHierarchy` を確認。

### 🔄 状態遷移マトリクス

| 画面コンテキスト | `isSelectionActive` | `isInBattle` | `levelInfo` 改変 | `isPlaying` 強制 | Discord 最終表記 |
| :--- | :---: | :---: | :--- | :---: | :--- |
| **ホームパネル（メイン/設定/キャラ）** | `False` | `False` | `"In Menu"` を明示代入 | `False` | `In Menu`（ゲーム原本復元） |
| **曲一覧 / 選曲パネル** | `True` | `False` | `{title} - {artist} (곡 선택 중)` | `True` | `曲名 - アーティスト (곡 선택 중)` |
| **インゲームバトル中** | `False/True` | `True` | `{title} - {artist} (플레이 중)` | `True` | `曲名 - アーティスト (플레이 중)` |

---

## 4. ソースコード参照連携構造

- **[DiscordManagerDebugPatches.cs](../../muse%20dash%20test/Patches/Diagnostics/DiscordManagerDebugPatches.cs)**：
  - `DiscordManager.SetUpdateActivity` Prefix/Postfix フックおよびパネル状態ガード実装
- **[DiscordPresenceManager.cs](../../muse%20dash%20test/Integration/DiscordPresenceManager.cs)**：
  - UID ベースの曲タイトル/アーティスト情報解決ヘルパー（`ResolveSongDetails`）
- **[CustomPlaySession.cs](../../muse%20dash%20test/Core/CustomPlaySession.cs)**：
  - 曲探索・選択イベント時に `DiscordPresenceManager.UpdateForSelection(uid)` 呼び出し（`EnableDiscordRPC` ゲート適用）
- **[HwaMenuBgmController.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.cs)**：
  - 選曲パネル離脱（`StopCustomMenuBgm`）時に `DiscordPresenceManager.SetIdleState()` を呼び出してメニュー状態を復元（`EnableDiscordRPC` ゲート適用）
- **[PnlBattleGameStartPatch.cs](../../muse%20dash%20test/Patches/Battle/PnlBattleGameStartPatch.cs)**：
  - バトル開始（`PnlBattle.GameStart` Postfix）時に `DiscordPresenceManager.UpdateForPlaying` 呼び出し
- **[CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs)**：
  - カスタム曲リザルト保存時に `DiscordPresenceManager.SetResults` で `CLEAR!`/`FULL COMBO!`/`ALL PERFECT!` と精度を表示

---

## 5. 設定スイッチとプライバシー（2026-11-29 コード照合）

### `EnableDiscordRPC=false` でオフにすると MOD 側の Discord 連携がすべて停止します

`EnableDiscordRPC`（MelonPreferences）を `false` に設定すると下記の経路がすべて無効化されます。

| 経路 | 動作 |
| :--- | :--- |
| `DiscordPresenceManager`（`UpdateForSelection`、`UpdateForPlaying`、`SetResults`、`SetIdleState`） | `ModConfig.EnableDiscordRPC` が `false` なら即座に返却し送信をスキップ |
| `CustomPlaySession.RememberMusicSelection` / `HwaMenuBgmController.StopCustomMenuBgm` | 直接 `DiscordManager` を呼ばず `DiscordPresenceManager` 経由でゲートを通過 |
| `DiscordManagerDebugPatches`（`SetUpdateActivity` Prefix/Postfix） | `Prepare()` が `ModConfig.EnableDiscordRPC \|\| Verbose` を検査し、Prefix 先頭行でも `EnableDiscordRPC` を確認して元引数を変更しない |

> **参考**：ゲーム本体自体のデフォルト Discord Rich Presence 連携はそのまま維持されます。ゲーム自体のアクティビティ表示まで隠したい場合は Discord アプリ設定から「ゲームアクティビティを表示」をオフにしてください。

### 他人に何が見えるか

* 選曲中とプレイ中に **曲タイトルとアーティスト** が Discord プロフィールに表示されます。カスタム曲は楽曲フォルダの `info.txt` に書いたタイトル・アーティストがそのまま送信されるため、他人に見られると困る名前は書かないでください。
* カスタム曲のリザルトは精度と `ALL PERFECT!`/`FULL COMBO!`/`CLEAR!` の有無まで表示します。
* 公式曲も `공식 차트`/`공식 플레이` として表示されます。カスタム曲のみを対象とする機能ではありません。
* 定期的に何かを送信するポーリングはなく、上記イベントごとに1回ずつ送信します（`DiscordPresenceManager` を経由する経路は同一内容を再送信しません）。毎フレーム呼んでいた空の `Update()` は削除しました。

---

*最終作成日：2026-07-25 · 2026-11-29 コード照合後に 4〜5 章最新化*  
*著者：화영왕 (Hwa-young-wang) & Antigravity AI*
