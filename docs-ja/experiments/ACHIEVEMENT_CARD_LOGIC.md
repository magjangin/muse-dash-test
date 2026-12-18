[한국어](../../docs/experiments/ACHIEVEMENT_CARD_LOGIC.md) · [English](../../docs-en/experiments/ACHIEVEMENT_CARD_LOGIC.md) · [日本語](ACHIEVEMENT_CARD_LOGIC.md) · [简体中文](../../docs-zh-CN/experiments/ACHIEVEMENT_CARD_LOGIC.md)

> このドキュメントは韓国語版の翻訳です。

# PnlAchCard（総合実績・プロフィールカード）システムおよびオフライン保存ロジック解析

初回作成：2026-11-10  
対象ゲーム：Muse Dash（PC 6.7.0 / Android 6.8.0、Unity 2019.4.41f1、Il2Cpp）  
解析根拠：`Assembly-CSharp.dll` Cpp2IL RVA 解析および `IsilDump` 逆アセンブリ追跡

---

## 1. 概要 (Overview)

インゲームメニュー（実績タブ等）から開ける **総合プロフィールおよび成績表カード**（Achievement Card）は `Assets.Scripts.UI.Panels.PnlAchCard` クラスで駆動します。  
このカードはプレイヤーのレベル、ニックネーム、アバターヘッド、難易度別クリア曲数（`Clear Stats`）、ランク別判定数（`Rating Stats`）、最近プレイした4曲の記録（`Latest Records`）、最多使用キャラクター（`Favorite Characters`）、そしてカスタム背景とステッカーデコレーションを1画面にまとめて描画し、ボタンを隠した綺麗な高解像度画像としてスクリーンショット保存をサポートします。

---

## 2. PnlAchCard vs PnlReportCard の違い

| 区分 | `PnlAchCard`（総合プロフィールカード） | `PnlReportCard`（単曲成績表カード） |
| :--- | :--- | :--- |
| **ターゲット画面** | メニューの実績（Achievement）セクション | 勝利（Victory）画面のレポートダウンロードボタン |
| **主な内容** | アカウント全体統計（総クリア数、S/SS/SSS 総計、直近4曲、お気に入りキャラ） | 今プレイした単曲のスコア、精度、コンボ、ランキング |
| **サーバー通信有無** | **サーバー通信 0件（100% 純粋ローカルデータ）** | `GetRankFromPeroServer`（サーバー順位非同期照会が必要） |
| **オフライン動作** | **インターネット/サーバーなしで完全自律動作** | オフライン時は順位照会失敗テキスト（`txtGetRankMsgFail`）表示 |

---

## 3. 中核構造およびフィールド（`PnlAchCard`）

```csharp
namespace Assets.Scripts.UI.Panels
{
    public class PnlAchCard : BaseMessageBox
    {
        // 1. キャラクター / エルフ / 背景
        public Image imgCharacter;              // 左側キャラクターイラスト
        public Image imgElfin;                  // 右下エルフイラスト
        public Image imgBg;                     // カード背景イラスト
        public Image imgBgUI;                   // UI 背景フレーム
        public Image imgBgShine;                // 背景反射光

        // 2. プレイヤー基本情報
        public Text txtPlayerName;              // プレイヤーニックネーム
        public Text txtPlayerLevel;             // プレイヤーレベル（例：LV.628）
        public Image imgPlayerHead;             // プレイヤーヘッドアイコン

        // 3. Clear Stats（難易度別クリア曲数）
        public Text txtNumEasy;                 // EASY クリア曲数
        public Text txtNumHard;                 // HARD クリア曲数
        public Text txtNumMaster;               // MASTER クリア曲数

        // 4. Rating Stats（判定ランク統計）
        public Text txtNumFC;                   // Full Combo 総達成数
        public Text txtRedS;                    // ピンク S 総達成数
        public Text txtNumSilverS;              // 銀 SS 総達成数
        public Text txtNumGoldS;                // 金 SSS 総達成数

        // 5. Latest Records（直近クリア4曲）
        public GameObject NewPassMusicCellRootUp;    // 上段2曲スロットルート
        public GameObject NewPassMusicCellRootDown;  // 下段2曲スロットルート
        public List<NewPassMusicCell> newPassMusicCells; // 個別曲セル（ジャケット、曲名、難易度星、ランク）

        // 6. Favorite Characters（最多プレイキャラクター）
        public GameObject NewFavoriteCharacterCellRoot;
        public List<NewFavoriteCharacterCell> newFavoriteCharacterCells;

        // 7. ステッカーおよびスクリーンショット
        public Image imgStickerTop;             // 左上ステッカー（例：ドクターブロウ）
        public Image imgStikerDown;             // 右下ステッカー（例：Silly Ghost）
        public ScreenShotSaver shotSaver;       // 画面キャプチャ保存機
        public Button btnChangeBg;              // 背景変更ボタン
        public Button btnChangeSticker;         // ステッカー変更ボタン
        public Button btnSaveImg;               // スクリーンショット保存ボタン
    }
}
```

---

## 4. データソースおよび ISIL 逆アセンブリ解析

`PnlAchCard` の全データは外部 API 呼び出しなしでローカルセーブおよびマネージャーオブジェクトから抽出されます：

### (1) プレイヤープロフィール（`RefreshBgAndPlayerData`、RVA：`0x1ECF0C0`）
* **ニックネーム（`txtPlayerName`）**：
  `ToolsMgr.GetPlayerName()`（RVA：`0x1DC52A0`）呼び出し。
  - ログインアカウント情報（`Account`）があれば該当ニックネーム、なければプラットフォーム（Steam 等）ニックネームまたはローカルデフォルト値を返却。
* **レベル（`txtPlayerLevel`）**：
  `DataHelper.level`（ローカルセーブデータ）を文字列へ変換し `"LV.{0}"` でフォーマット。
* **アバター（`imgPlayerHead`）**：
  `ToolsMgr.GetCurSelectedHeadImg()`（RVA：`0x1DC4BA0`）から現在選択中のヘッドスプライトを取得。

### (2) Clear Stats（`RefreshLevelPassStatistic`、RVA：`0x1ECFBE0`）
* `DataHelper.globalAchiEasyPass` → `txtNumEasy.text`
* `DataHelper.globalAchiHardPass` → `txtNumHard.text`
* `DataHelper.globalAchiMasterPass` → `txtNumMaster.text`
* ローカルセーブファイルに蓄積された難易度別クリア曲数がそのまま表示されます。

### (3) Rating Stats（`RefreshLevelEvaluteUI`、RVA：`0x1ECFA30`）
* `DataHelper.fullComboMusic` → `txtNumFC.text`（フルコンボ数）
* `DataHelper.GetTargetEvaluateTotalNum(4)` → `txtRedS.text`（S ランク）
* `DataHelper.GetTargetEvaluateTotalNum(5)` → `txtNumSilverS.text`（SS ランク）
* `DataHelper.GetTargetEvaluateTotalNum(6)` → `txtNumGoldS.text`（SSS ランク）

### (4) Latest Records（`RefreshNewPassRecord`、RVA：`0x1ED00A0`）
* ローカルの直近クリアキュー（`DataHelper.newPassMusic`）から上位4項目を取得し、`NewPassMusicCell.Refresh(musicUid, evaluate, resultIndex)`（RVA：`0x206A1B0`）を呼び出します。
* セル内部でジャケット画像（`imgCover`）、曲名（`longSongNameController`）、難易度星数（`starTxtValues`）、評価ランクテキスト（`txtGrade`）を設定します。

### (5) Favorite Characters（`RefreshNewFavoriteCharacterDatas`、RVA：`0x1ECFE30`）
* キャラクター別累計プレイ回数をソートして最上位キャラクターを抽出し、`NewFavoriteCharacterCell.Refresh(characterUid, skinIndex)`（RVA：`0x2069F20`）でアバターとキャラクター名を表示します。

### (6) スクリーンショットキャプチャフロー（`OnClickSaveCardImg`、RVA：`0x1ECEDB0`）
```
OnClickSaveCardImg()
  ├── StartScreenShot()
  │     └── UI ボタン類（btnChangeBg, btnChangeSticker, btnSaveImg 等）を SetActive(false)
  ├── shotSaver.Save()
  │     └── UI 描画テクスチャを高解像度 PNG ファイルへエンコードしディスク保存
  └── EndScreenShot()
        └── 非表示にした UI ボタン類を SetActive(true) で復元
```
このキャプチャロジックのおかげで、ユーザーは制御ボタンのない綺麗な完成版カードをファイルとして得られます。

---

## 5. オフライン永久保存（Archive）観点での示唆

1. **完全なオフライン独立性**：
   - `PnlAchCard` はそもそもネットワークリクエストコードが 0行であり、純粋なローカルデータベース（`DataHelper`）のみで完全動作が保証されています。
   - したがって Goldberg Emulator ベースのオフライン環境や DRM 解除環境でも一切の欠陥なく動作します。

2. **MOD を通じた今後の拡張可能性（ロードマップ）**：
   - **オフラインホットキー呼び出し（Quick Profile Card）**：
     複雑なメニューツリーを辿らなくても、選曲画面やバトル一時停止画面でショートカットキー（例：`F8`）を押すと `UIManager.instance.Show("PnlAchCard")` を直接トリガーし、いつでもプロフィールカードを開けるようにできます。
   - **オフラインカスタムニックネーム連動**：
     インターネットや Steam がない環境で `ToolsMgr.GetPlayerName` を Harmony Prefix で横取りし、`config.txt` に指定したモッダー固有ニックネーム（例：「화영왕」）を固定出力できます。
   - **カスタム曲統計の仮想合算**：
     現在 MOD は公式セーブ汚染を防ぐためカスタム曲クリア記録を公式 DB に保存せず隔離（`RecordStorage`）しています。このカードを表示するときだけ隔離されたカスタム曲統計を仮想合算して表示するオプションを実装できます。
