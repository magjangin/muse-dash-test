[한국어](ARCHITECTURE.md) · [English](ARCHITECTURE.en.md) · [日本語](ARCHITECTURE.ja.md) · [简体中文](ARCHITECTURE.zh-CN.md)

> このドキュメントは韓国語版の翻訳です。

# メンテナンス地図

このドキュメントは、`muse-dash-custom-chart` を初めて見る人や AI がどこから読み始めるべきかを素早く把握するための地図です。
詳細なファイル別説明は [`CODE_REFERENCE.ja.md`](CODE_REFERENCE.ja.md)、使い方は [`CUSTOM_CHART_GUIDE.ja.md`](../guides/CUSTOM_CHART_GUIDE.ja.md)、ログ解釈は [`LOGGING_AND_TROUBLESHOOTING.ja.md`](../guides/LOGGING_AND_TROUBLESHOOTING.ja.md) を参照してください。

---

## 1 行要約

この MOD は `hwa/` フォルダのカスタム曲リソースを読み取り、ゲーム DB へ仮想曲／アルバムを注入したうえで、曲選択状態に応じて `DBStageInfo.SetRuntimeMusicData` 時点で元の譜面データをカスタム BMS ベースのノーツへ再構成します。

---

## 最初に見るべきファイル 10 選

| 優先順位 | ファイル | 役割 |
| --- | --- | --- |
| 1 | `muse dash test/MainMod.cs` | MelonLoader エントリーポイント、初期化、フレーム更新、シーン遷移処理 |
| 2 | `muse dash test/Core/FeatureGuard.cs` | 機能別例外隔離、ログスロットリング、自動無効化 |
| 3 | `muse dash test/Patches/Common/ModReflection.cs` | リフレクションメンバー検索・プロパティ読み書き共通ヘルパー。パッチ対象は各 `[HarmonyPatch]` の `typeof(...)` ＋ `nameof(...)` にある |
| 4 | `muse dash test/Patches/Infrastructure/PatchHealthCheck.cs` | 起動時に Harmony パッチ対象の生存有無を点検 |
| 5 | `muse dash test/Patches/Media/HwaResourceManager.cs` | `hwa/` 曲フォルダ探索、manifest/BMS キャッシュ、カスタム UID 判定 |
| 6 | `muse dash test/Patches/Media/HwaManifestLoader.cs` | `info.txt` パース |
| 7 | `muse dash test/Patches/Menu/Tags/CustomTagRegistry.cs` | カスタムタグ／仮想アルバム／仮想曲注入のエントリーポイント |
| 8 | `muse dash test/Core/CustomPlaySession.cs` | 現在選択中の曲、実験モード有無、カスタム譜面適用有無の保存 |
| 9 | `muse dash test/Patches/Chart/DBStageInfoPatch.cs` | ゲームのランタイム譜面生成時点を捕まえる中核 Harmony パッチ |
| 10 | `muse dash test/Patches/Chart/DBStageInfoExperimentChart.cs` | 実際のノーツ複製、移動、タイプ適用、BMS 注入を実行 |

---

## 中核フロー

```mermaid
flowchart TD
    A["MelonLoader loads DLL"] --> B["MainMod.OnInitializeMelon"]
    B --> C0["PatchInstaller.ApplyAll"]
    C0 --> C["PatchHealthCheck.Run"]
    B --> D["HwaResourceManager.PreloadHwaManifest"]
    D --> E["Discover hwa song folders"]
    E --> F["Load info.txt manifest"]
    E --> G["Load BMS chart"]
    F --> H["Register virtual UIDs 1999-*"]
    G --> H

    H --> I["MusicTagManager patches"]
    I --> J["CustomTagRegistry injects custom tag, album, songs"]
    J --> K["PnlStage / MusicButtonCell patches track selection"]
    K --> L["CustomPlaySession remembers selected UID"]
    L --> M["PnlPreparation / GameStart"]
    M --> N["DBStageInfo.SetRuntimeMusicData"]
    N --> O["DBStageInfoExperimentChart.ApplyExperimentChart"]
    O --> P["BMS notes converted to MusicData"]
    P --> Q["Battle starts with custom chart"]
    Q --> R["Battle UI, BGM, BGA, boss, AP, record patches"]
```

---

## システム別の責務

### 初期化と安全装置

`MainMod` は MOD のライフサイクルの中心です。起動時にフォルダ生成、manifest 先読み、パッチ状態点検、設定ロードなどを実行します。

`FeatureGuard` は毎フレームまたはシーン遷移で呼ばれる機能を包み、1 つの機能の例外で MOD 全体が落ちないようにします。新機能を `OnUpdate`、`OnGUI`、シーンイベントに入れる際は可能な限り `FeatureGuard.Run("機能名", ...)` で包みます。

`PatchHealthCheck` はゲームアップデート後に Harmony 対象メソッドが消えていないか確認します。パッチが急に動かなくなったらまずこのログを見ます。対象型が消えたクラスがあってもそのクラスだけ別途報告し、残りの点検は続行します。

`PatchInstaller` は MelonLoader の代わりにパッチを掛けます（`[assembly: HarmonyDontPatchAll]`）。`DeviceDetector.Detect`・`ModConfig.Load` がそれより先に回るため（2026-11-23）、起動時に決まり実行中に変わらない設定（`MelonPreferences.cfg` トグル、ログレベル）に紐付いたパッチは `static bool Prepare()` で false を返してそもそも掛けないようにできます（例: `SpineActionController_Awake_SkinNameProbe_Patch`）。`config.txt` のように実行中に変わる設定には使わないでください。掛ける前にパッチメソッドを事前 JIT してみて、現在のゲームビルドでコンパイルされないクラス（本文が使っていたゲームメンバーが消えた場合）は掛けません。そのようなパッチを掛けたままにすると呼び出しごとに `During invoking native->managed trampoline` エラーが出て、Prefix だった場合はゲーム元のメソッドまで実行されなくなります。パッチ本文内の try/catch ではこの例外を捕捉できません。コンパイル・対象解決は通ったのに Harmony が掛ける段階で投げた場合（元パラメーター名が変わって引数を束縛できない場合など）は、そのクラスがすでに掛けた一部を外してからメソッド別に掛け直し、失敗したメソッドだけ外します（`TryRecoverFailedClass`、2026-11-23）。

ゲームメンバーを触るコードにフォールバックを付けるときは、メンバーアクセスを**別メソッドに分離**して初めてフォールバックが実際に動きます。同じメソッドに置くとメンバーが消えたときメソッド全体が JIT に失敗してフォールバックまで道連れになります（`GameBgmSource` 参照）。

パッチ対象は `typeof(...)` ＋ `nameof(...)` で書きます。ゲームアップデートで名前が変われば先にビルドが壊れます。（以前の生文字列定数集 `GameBindings.cs` は全対象が `nameof(...)` へ移行したことで 2026-12-01 v0.17.8 にて削除しました。）

### カスタム曲ロード

`HwaResourceManager` が `hwa/` サブフォルダをソート順に読み込み、`1999-1`、`1999-2` のような仮想曲 UID を付与します。

`HwaManifestLoader` は `info.txt` を読み、タイトル、アーティスト、難易度、元宿主 UID、シーン番号、delay/offset などのメタデータを作成します。

`HwaResourceManager.Bms.cs` は曲フォルダから `.bms` ファイルを探し、`BmsParser` 結果を曲ごとに `BmsChartSet`（難易度別譜面＋基本譜面）としてキャッシュに保存します。譜面を探すときは常に難易度を一緒に渡します。ファイル変更監視は `HwaResourceManager.Watcher.cs` が担当します。

### 仮想曲／アルバム注入

`CustomTagRegistry` と `CustomTagRegistrySupport` はゲームの音楽／アルバム DB へカスタムタグ、仮想アルバム、仮想曲を入れます。

この部分は純正 DB オブジェクトを薄く複製して使うため、元の曲／アルバムの購入情報やセーブデータを汚染しないことが重要です。関連保護ロジックは `DataManager_Save_Patch`、`CustomRecordStore`、`CustomContentIds` と併せて確認します。

### 曲選択状態の追跡

`PnlStagePatch`、`MusicButtonCellPatch`、`MusicButtonAreaTitlePatch`、`PnlPreparationPatch` はユーザーがどの曲を見ているか、実験モードタグ内にいるか、実際のプレイにカスタム譜面を適用すべきかを追跡します。

最終判定は `CustomPlaySession.Current.ShouldApplyExperimentChart` に集約されます。カスタム譜面が意図しないバニラ曲に適用される場合はまずこの値を疑います。

### 譜面注入

`DBStageInfoPatch` はゲームがランタイムノーツリストを作る `DBStageInfo.SetRuntimeMusicData` をフックします。

`DBStageInfoExperimentChart` は元のノーツを複製し、BMS または `ExperimentNotes` スペックを `MusicData` へ変換してリストに詰め直します。

付属 partial ファイルの大まかな役割は次の通りです。

| ファイル | 役割 |
| --- | --- |
| `DBStageInfoExperimentChart.Bms.cs` | BMS ノーツを内部 `ExperimentNoteSpec` へ変換 |
| `DBStageInfoExperimentChart.DtTable.cs` | ノーツ系列別 dt 推奨表の照合および選択的補正 |
| `DBStageInfoExperimentChart.Resolve.cs` | UID、プレハブ、効果音、ノーツタイプの解釈 |
| `DBStageInfoExperimentChart.Sorting.cs` | ノーツ整列および double 状態の補正 |
| `DBStageInfoExperimentChart.Schema.cs` | スペック／定数／ヘルパーモデル |
| `DBStageInfoExperimentChart.Diagnostics.cs` | ノーツダンプとデバッグログ |

### バトル中の付加機能

バトル進入後は以下の機能が追加で動作します。

| 領域 | 主なファイル | 役割 |
| --- | --- | --- |
| オーディオ／BGA | `HwaBattleMediaController*`、`HwaSyncManager` | カスタム BGM/BGA 再生、停止、同期 |
| メニュー BGM | `HwaMenuBgmController` | 曲選択／準備画面で曲フォルダ OGG をホットスワップ（バトルと同じ選択規則、`SongAudioFiles`） |
| ボス | `BossPatch`、`BmsBossSwapPlanner` | BMS イベントベースのボス差し替え／アクション |
| 精度／リザルト | `AllPerfectJudgePatch`、`VictoryBannerPatch`、`CustomRecordStore` | カスタム譜面精度、AP バナー、記録保存 |
| モバイルタッチ／入力 | `MouseTouchBridgePatches`、`PnlInputMobilePatch`、`TouchInput` | モバイルタッチ設定復元、マウス／タッチのバトル入力変換およびキー衝突防止。タッチ接点は新 Input System で読み取り（レガシー `UnityEngine.Input` は Windows で動作しない） |
| UI 補助 | `InputOverlay`、`JudgmentBar`、`ProgressBarPatch` | 入力表示、判定バー、進行バー同期（カスタム BGM/譜面長基準で進行バースライダーを動的制御） |
| シーン／描画補正 | `NoteIdentityGuardPatch`（`IsIgnoreCurrentNoteChecking`）、`SceneFlowPatch` | シーン切り替え、背景だけ変えてノーツをそのままにする保護 |

---

## アップデート後に最初に点検すべき箇所

ゲームアップデート後に問題が起きたら以下の順で確認します。

1. `Latest.log` で `[PatchInstaller]`、`[PatchHealth]` 警告を確認（`[PatchInstaller] ... 패치를 걸지 않았습니다` の後ろの例外メッセージが消えたメンバー名です）
2. 壊れたメソッド名があれば該当パッチクラスの `[HarmonyPatch(typeof(...), nameof(...))]` を確認（新しい Interop アセンブリでビルドすれば変わった名前はコンパイルエラーとして表れます）
3. カスタム曲が見えなければ `CustomTagRegistry` と `MusicTagManager.InitAlbumTagInfo` パッチを確認
4. 曲は見えるのに譜面がバニラなら `CustomPlaySession.ShouldApplyExperimentChart` を確認
5. 譜面注入ログがなければ `DBStageInfo.SetRuntimeMusicData` パッチを確認
6. BMS は読めているのにノーツがおかしければ `BmsParser`、`BmsNoteMatcher`、`DBStageInfoExperimentChart.Bms.cs` を確認
7. バトルメディアだけおかしければ `HwaBattleMediaController`、`HwaSyncManager`、`HwaMenuBgmController` を確認

---

## AI へ作業を任せる際に貼り付ける要約

```text
このプロジェクトは Muse Dash 用 MelonLoader カスタム譜面 MOD である。
中核フロー: MainMod 初期化 -> HwaResourceManager が hwa フォルダと info.txt/BMS を読み込み -> CustomTagRegistry が 1999-* 仮想曲／アルバムをゲーム DB へ注入 -> UI パッチが選択状態を CustomPlaySession へ保存 -> DBStageInfo.SetRuntimeMusicData パッチが BMS ベースの MusicData を注入 -> バトル中は BGM/BGA/ボス/精度/記録パッチが補助する。

バニラセーブと元 DB オブジェクトを汚染してはならない。
FeatureGuard、PatchHealthCheck、PatchInstaller 構造を維持する。
新しい Harmony 対象は typeof/nameof で書き、避けられないリフレクションメンバー名のみ ModReflection または該当パッチ内部の定数に置く。
カスタム譜面適用の有無は CustomPlaySession.Current.ShouldApplyExperimentChart を優先確認する。
カスタム曲 UID 規則は CustomContentIds に従う。
ビルド検証は dotnet build "muse dash test\muse dash test.csproj" --configuration Debug で行う。
```

---

## 修正時に守るべきルール

- バニラの曲／アルバム／セーブを直接変えるコードは避け、仮想 UID または複製オブジェクトにのみ適用します。
- 毎フレーム実行されるコードは `FeatureGuard` とキャッシュを使い、例外／リフレクション／探索コストを抑えます。
- パッチ対象は `nameof(...)` で書きます。`nameof` を使えない文字列（リフレクションメンバー名など）は散らさず `ModReflection` か近くの定数へまとめます。
- 診断コードは可能な限り `Diagnostics` ファイルまたは明確なデバッグフラグの後ろに置きます。
- 新機能は「パッチエントリーポイント」「状態判定」「Unity 適用」「ログ／診断」の責務を可能な限り分離します。
- ビルドが通ってもゲームのランタイム動作は別物なので、中核フローのログまで確認します。

---

## ドキュメント案内

| 目的 | ドキュメント |
| --- | --- |
| 全体地図 | [`ARCHITECTURE.ja.md`](ARCHITECTURE.ja.md) |
| ファイル別詳細説明 | [`CODE_REFERENCE.ja.md`](CODE_REFERENCE.ja.md) |
| カスタム曲の作り方 | [`CUSTOM_CHART_GUIDE.ja.md`](../guides/CUSTOM_CHART_GUIDE.ja.md) |
| BMS 規則 | [`BMS_PARSING.ja.md`](../guides/BMS_PARSING.ja.md) |
| ログ／トラブルシューティング | [`LOGGING_AND_TROUBLESHOOTING.ja.md`](../guides/LOGGING_AND_TROUBLESHOOTING.ja.md) |
| UID／タグ注入 | [`UID_INJECTION.ja.md`](../experiments/UID_INJECTION.ja.md)、[`CAST_AND_CUSTOM_TAG_GUIDE.ja.md`](CAST_AND_CUSTOM_TAG_GUIDE.ja.md) |
| ボス／シーン演出 | [`BOSS_EXPERIMENTS.ja.md`](../experiments/BOSS_EXPERIMENTS.ja.md)、[`SCENE_BACKGROUND_SWAP.ja.md`](../experiments/SCENE_BACKGROUND_SWAP.ja.md) |
