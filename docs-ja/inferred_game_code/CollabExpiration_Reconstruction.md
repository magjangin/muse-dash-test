[한국어](../../docs/inferred_game_code/CollabExpiration_Reconstruction.md) · [English](../../docs-en/inferred_game_code/CollabExpiration_Reconstruction.md) · [日本語](CollabExpiration_Reconstruction.md) · [简体中文](../../docs-zh-CN/inferred_game_code/CollabExpiration_Reconstruction.md)

> このドキュメントは韓国語版の翻訳です。

# コラボ (IP) DLC 終了日判定ロジック Reconstruction

*Muse Dash* のコラボ（IP）DLC／楽曲パックがいつ終了するかをクライアントコード／データから実際に突き止め、その判定に使われる「現在」時刻がどこから来るかまで逆追跡したドキュメントです。以下の内容は推測ではなく、実際にゲームを実行して Harmony ロギングで**実測**した結果です。

---

## 1. コラボ終了日が保存される場所: `DlcUIExtensionInfo.dlcEndTime`

- `Il2CppAssets.Scripts.Database.DBConfigDlcUIExtension` がゲーム起動時に内蔵 JSON を `Deserialize(string)` して `List<DlcUIExtensionInfo>`（`list`/`m_Items`）を埋める。
- 各 `DlcUIExtensionInfo` 項目は `jsonIndex`（int、コラボ識別子）と `dlcEndTime`（DateTime、終了時刻）を持つ。残りのフィールド（`dlcCountdownPosition`、`dlcCountDownTxtPadding`、`dlcCountDownBaseImg` など）はカウントダウン UI の表示位置／スタイル用設定値である。
- 検索は `DBConfigDlcUIExtension.GetDlcUIExtensionByJsonIndex(int jsonIndex)` で行う。

**重要な制約**: `DlcUIExtensionInfo` は「すべてのコラボの終了日リポジトリ」ではなく、**「現在カウントダウン UI を出す必要があるコラボ」にだけ登録される表**である。`AlbumJsonIndexDefine` に定義された 47 個の名前のうち、実際にこの表に項目があったのは 11 個だけだった（`djmax`、`wacca`、`arcaea`、`cytus` など多数は項目自体がない — 期限がないか、ずっと前に整理されたか、別ルートで管理されていると推定）。

## 2. jsonIndex → 名前マッピング: `AlbumJsonIndexDefine`

`Il2CppPeroPeroGames.GlobalDefines.AlbumJsonIndexDefine`（struct）は `cytus`、`djmax`、`ark_nights` のように名前の付いた `public static int` フィールドでコラボ／アルバムの `jsonIndex` 値を定義している。`DlcUIExtensionInfo.jsonIndex` には数値しかないため、この struct をリフレクション（`GetProperties(BindingFlags.Public | BindingFlags.Static)`）で走査して `jsonIndex -> 名前` の逆マッピングを作らないと人間が読める名前にならない。

## 3. 「現在」時刻の出所: `PeroServerTime`

`Il2CppAssets.Scripts.Common.PeroServerTime`（シングルトン）が期限切れ判定に使われる基準時刻を管理する。

- `GetServerTime(Action<DateTime> callback, Action<long,string> failCallback, bool force)` / `RequireTime(...)` — 実際にサーバーへネットワークリクエストを送りサーバー時刻（UTC）を受け取る。PC のローカル時計操作でカウントダウンを誤魔化せないようにする設計と見られる。
- `serverUtcTime` / `nowLocalServerTime` — 一度受け取ったサーバー時刻＋それ以降の経過時間（`Stopwatch`）で「現在」を近似計算。
- **`ResetToLocal()`** — サーバー時刻の取得に失敗した際、ローカル PC 時計へフォールバックする地点。**サーバーリクエスト自体が届かないオフライン環境ではこのルートを通る可能性が高く、その場合、期限切れ判定の基準が PC システム時計に変わり得る。**（実際にオフライン状態で `ResetToLocal` が呼ばれるかはまだ実測前 — 確認が必要ならここに再度フックを追加すること。）

> ⚠️ 注意: `PeroServerTime.serverUtcTime`/`nowLocalServerTime` getter の実際の戻り値型は `Il2CppSystem.DateTime` であり（`System.DateTime` ではない）、Harmony で `ref System.DateTime __result` としてフックすると**ネイティブクラッシュ**が発生することを確認した（例外ログなしで突然終了する）。この 2 つの getter をフックする際は必ず `ref Il2CppSystem.DateTime __result` に型を合わせること。

## 4. 実際の期限切れ判定関数: `TimeLimitedItemManager`

`Il2CppAssets.Scripts.GameCore.Managers.TimeLimitedItemManager`（static）が「このアイテムはまだ有効期間内か」を最終判定する。

- **`IsItemInTime(string itemType, int itemIndex, bool needServerTime = false)`** → `bool` — 中核判定関数。内部的に `PeroServerTime`（private static `serverTime` プロパティ）を使用。
- `CheckItemArgsInTime(TimeLimitedItemArgs, bool needServerTime)` — 実際の日付比較ロジック（private）。
- `TimeoutItemFiliter(string itemType, List<int> itemIndexs)` — リストから期限切れ項目を除外するフィルター。
- `GetTimeOutItemArgs(List<TimeLimitedItemArgs> container)` — 期限切れ項目だけを抽出。
- 判定の根拠データは `Il2CppAssets.Scripts.Structs.TimeLimitedItemArgs`（`itemType`、`itemIndex`、`startTime`、`endTime`、`useOnSaleMaxVersion`）。

**実測された `itemType` 値**（ゲーム読み込み〜メイン画面までの進行中に観察）: `loading`、`welcome`、`character`、`elfin`。`collab`/`dlc` 系の `itemType` は **DLC／ショップパネルを直接開いたときにのみ呼ばれる**と見られ、今回の調査ではその画面まで入らなかったため実測できていない。実際に期限切れとなった事例も 1 件捕捉した: `itemType=welcome, itemIndex=38 -> False`。

---

## 5. 実測結果: コラボ終了日の全リスト（測定日 2026-08-03）

> この表は **2026-08-03 時点のスナップショット**です。「状態」列はその日基準のため現在とは異なります（例: `neon_abyss` の終了日 2026-08-17 はすでに過ぎています）。最新の値が必要な場合は `LogLevel = "Verbose"` を有効にして `CollabEndTimeDumpPatches` のログを再度確認してください（Verbose 専用パッチのため既定ログレベルではフックが掛かりません）。

`DlcUIExtensionInfo` に実際に項目があった 11 件（jsonIndex 昇順）:

| jsonIndex | 名前 (AlbumJsonIndexDefine) | dlcEndTime | 状態（2026-08-03 基準） |
| :--- | :--- | :--- | :--- |
| 60 | ark_nights | 2026-01-26 15:59:00 | すでに終了 |
| 61 | maimai_dx_limited_time_suite | 2026-01-31 15:00:00 | すでに終了 |
| 66 | neon_abyss | 2026-08-17 15:59:00 | **約 2 週間後に終了** |
| 67 | miku_in_museland | 2024-09-27 15:59:00 | すでに終了 |
| 71 | rin_len_s_mirrorland | 2024-09-27 15:59:00 | すでに終了 |
| 75 | chunithm_class_muse | 2027-05-22 15:00:00 | まだ余裕あり |
| 82 | md_level_tactical_training_blu_ray | 2025-12-27 15:59:00 | すでに終了 |
| 83 | ark_nights_2 | 2026-01-26 15:59:00 | すでに終了 |
| 85 | fool_day_2025 | 0001-01-01（未設定） | 恒久（終了日なし） |
| 94 | （AlbumJsonIndexDefine に一致する名前なし） | 0001-01-01（未設定） | 恒久（終了日なし） |
| 96 | love_horse | 0001-01-01（未設定） | 恒久（終了日なし） |

`AlbumJsonIndexDefine` に名前はあるが `DlcUIExtensionInfo` 項目がまったくないもの（全 47 件中の残り、一部のみ抜粋）: `djmax`（49）、`wacca`（46）、`arcaea`（48）、`cytus`（34）、`TouhouBag`（43）、`ark_nights`/`ark_nights_2` を除くほとんどのイベント／パッケージ系項目。負の `jsonIndex`（`collab`=-40、`vip`=-30、`muse_plus`=-10、`week_free`=-2、`unlock_all`=-1、`no_found`=-100）はカテゴリ定数と見られ、個別コラボではない。

---

## 6. 判定フロー要約（推定）

```
DBConfigDlcUIExtension.Deserialize(json)
    -> List<DlcUIExtensionInfo> をロード（jsonIndex, dlcEndTime, UI 表示設定）

（プレイヤーが DLC／ショップ画面へ遷移、またはコンテンツへのアクセスを試行）
    -> TimeLimitedItemManager.IsItemInTime("collab" 等, jsonIndex, needServerTime=true)
        -> CheckItemArgsInTime(TimeLimitedItemArgs{ itemType, itemIndex, startTime, endTime }, needServerTime)
            -> PeroServerTime.nowLocalServerTime（または serverUtcTime）と endTime を比較
                -> PeroServerTime.RequireTime() でサーバー時刻をリクエスト
                    -> 失敗時に ResetToLocal() へフォールバック -> PC ローカル時計を使用の可能性
        -> false 返却時、該当コラボコンテンツ／購入ボタンを無効化またはリストから除外（TimeoutItemFiliter）
```

---

## 7. 調査範囲から除外したもの

同じ調査セッションで「ゴースト（Hide=4）ノーツがフェードアウトするロジック」も併せて調べたが、次の理由で**この方向性は断念**した（当時のコードはロールバック／削除済み。その後別の方法で解決し、その内容は [GHOST_NOTE_ALPHA_HOLD.md](../experiments/GHOST_NOTE_ALPHA_HOLD.md) にある）:
- `BaseEnemyObjectController.OnUpdate()`、`SpineActionController.SetAlpha(float)` ともに実際には呼ばれない死んだパスだった。
- アルファフェードが Spine アニメーションクリップ自体にカーブとしてベイクされていると推定され、C# メソッドのフックだけでは介入地点を見つけられなかった。
- `skeleton.A` 強制固定（Update／LateUpdate 両方を試行）も効果がなかった。

---

## 8. 参考: 関連診断パッチ

- [CollabEndTimeDumpPatches.cs](../../muse%20dash%20test/Patches/Diagnostics/CollabEndTimeDumpPatches.cs) — `DBConfigDlcUIExtension.Deserialize` Postfix で上記 5 番の表をそのままログにダンプする（名前マッチング含む、`AlbumJsonIndexDefine` 全体の逆参照含む）。`LogLevel = "Verbose"` のときのみ有効化され、起動時に約 50 行を残す診断専用パッチである。
