[한국어](../../docs/architecture/CODE_REFERENCE.md) · [English](../../docs-en/architecture/CODE_REFERENCE.md) · [日本語](CODE_REFERENCE.md) · [简体中文](../../docs-zh-CN/architecture/CODE_REFERENCE.md)

> このドキュメントは韓国語版の翻訳です。

# コードファイル別リファレンス

このドキュメントは、`muse dash test` プロジェクトの C# ファイル別の役割、主要クラス・メソッド、相互作用フローをまとめたコードリファレンスです。

---

## 1. プロジェクト全体アーキテクチャフロー

MOD は MelonLoader がゲームロード時点で `MainMod` インスタンスをメモリに登録するところから始まります。その後、Harmony パッチを通じてゲームの中核コンポーネントのランタイムライフサイクルへ介入し、データを操作・補完します。

```mermaid
graph TD
    MelonLoader[MelonLoader 起動] --> MainMod[MainMod.OnInitializeMelon]
    MainMod --> HookStage[DBStageInfo.SetRuntimeMusicData フッキング]
    HookStage --> NoteExp[譜面／ノーツ／ボスのカスタム注入]
    
    MainMod --> HookUI[UI およびステージ検知]
    HookUI --> CustomTag[CustomTagRegistry 仮想アルバム注入]
    HookUI --> HpTextMod[HywStageManager 体力バーテキストスタイラー]
    HookUI --> MobileUI[PnlInputMobilePatch モバイル入力設定画面復元]
    
    MainMod --> HookBattle[インゲームバトル制御]
    HookBattle --> AutoPlay[AutoPlayPatch オートプレイ監視]
    HookBattle --> FeverCtrl[ChangeFeverValuePatch フィーバー選択的遮断]
    HookBattle --> VideoPlay[HwaBattleMediaController カスタム BGM/背景映像再生]
    HookBattle --> APMod[AllPerfectJudgePatch AP 判定 & VictoryBannerPatch ゴールドバナー動的注入]
    HookBattle --> TouchBridge[MouseTouchBridgePatches マウス／タッチバトル入力ブリッジ]
```

---

## 2. エントリーポイント & 中核コアファイル

### 📂 [MainMod.cs](../../muse%20dash%20test/MainMod.cs)
MelonLoader MOD エントリーポイントクラスです。
* **`OnInitializeMelon()`**: まず `DeviceDetector.Detect()`、`ModConfig.Load()`、`OfflineCustomSandbox.Initialize()` を実行してパッチクラスの `Prepare()` がハードウェア・設定・オフラインサンドボックス・ログレベルを読めるようにした後、`PatchInstaller.ApplyAll` でパッチを掛けます（壊れたパッチを掛けないため MelonLoader の自動 `PatchAll` ではありません）。続けて `FeatureGuard` 隔離のもと `PatchHealthCheck.Run`、`GameVersionCheck`、`HwaResourceManager`（マニフェスト・譜面の先読みおよび `hwa` フォルダ監視）、スキン／タグ初期化などを実行します。
* **`OnUpdate()`**: 毎フレーム `FeatureGuard` で隔離した作業を回します — `config.txt` ホットリロード確認（`InputOverlay.LoadConfigIfNeeded`）、バトル同期（`HwaSyncManager`）、バトルステージ検知と体力バーウォーターマーク再適用（`HywStageManager`、0.1 秒周期）、実験ステージ更新、ヒットポイント設置、そしてバトル中の F8 キー音診断ダンプ（`KeysoundProbe.PollMarkKey`）。（Discord Presence は毎フレームではなくイベントごとに送信します。）
* **`OnGUI()`**: バトル中の `Repaint` イベントでのみ入力オーバーレイと判定バーを描画します。
* **`OnSceneWasLoaded()`**: シーンロードログを残し、`FeatureGuard.RearmAll()` で自動無効化された機能へ再試行の機会を与え、入力オーバーレイ・判定バー・ヒットポイント・リザルト画面キャッシュ・メニュー BGM キャッシュ・Discord 状態キャッシュ（`DiscordManagerDebugPatches.ResetCache`）・ノーツスキンポインタキャッシュと差し替えられた古いスキンアセット（`NoteSkinInjector.ResetSceneCache`）・`GameMusicScene_Run_Patch.ResetCache`・`HwaSyncManager.OnSceneChanged`・オフセット UID キャッシュを初期化します。

### 📂 [Bms/BmsParser.cs](../../muse%20dash%20test/Bms/BmsParser.cs)
インゲーム譜面に用いる BMS（Be-Music Source）形式のノーツを解釈・分析するためのパーサーモジュールです。BMS データフォーマット規格をデコードして曲分析作業を補助します。

### 📂 [Core/TextNormalizer.cs](../../muse%20dash%20test/Core/TextNormalizer.cs) [v0.12.1]
* 外部 BMS 譜面メタデータ（`#TITLE`、`#ARTIST`）やユーザー作成 `info.txt` で文字化けや誤記により生じる英語短縮形の異常な空白分割（`you'   re`、`don ' t`、`it ’ s`、`I ` m` 等）を標準短縮形（`you're`、`don't`、`it's`、`I'm`）へ自動補正する正規化ユーティリティです。
* アポストロフィ（`'`、`’`、`` ` ``、`´`）未含有文字列に対する Fast-Path 早期脱出ガードと大文字短縮形（`DON'T`、`YOU'RE`）保持ロジックを搭載しており、安全かつ迅速にテキストを精製します。

### 📂 [Core/FeatureGuard.cs](../../muse%20dash%20test/Core/FeatureGuard.cs) [NEW]
* ある機能で発生した例外が MOD 全体や MelonLoader ライフサイクルをクラッシュさせないよう助ける機能隔離（Feature Isolation）ユーティリティです。
* **ログスロットリング (Log Throttling)**: 同一エラー発生時の反復ロギングを防ぎ、デバッグログ肥大化を抑えます。
* **サーキットブレーカー (Circuit Breaker)**: 特定機能の失敗が蓄積した場合、自動的に該当機能のみを無効化してフレーム落ちを根元から遮断し、シーン遷移時に再装填（Rearm）して再試行の機会を与えます。

### 📂 [Core/DeviceDetector.cs](../../muse%20dash%20test/Core/DeviceDetector.cs) [v0.10.0]
* 現在の実行環境が UMPC（ROG Ally、Steam Deck、Legion Go、AYANEO、GPD 等）かどうかをハードウェアモデル名、GPU デバイス名、バッテリー有無を通じて自動検知するモジュールです。
* `IsUmpc`、`DetectedModel`、`GpuName` プロパティを提供し、低電力／ハンドヘルド環境に合わせた最適化分岐点として動作します。

### 📂 [Core/ModLogger.cs](../../muse%20dash%20test/Core/ModLogger.cs) [v0.10.0]
* ログレベル（`Silent`、`Error`、`Warning`、`Info`、`Verbose`）に応じてログ出力を動的に制御する統合ロガーです。
* UMPC 環境ではコンソール／ディスク I/O ラグを根本防止するため既定レベルを `Error` まで下げ、`LogAlways()` はフィルタリングをバイパスして初回必須の起動バナーを保証します。
* **MOD のすべてのログはこのクラスだけを通ります。** `MelonLogger` を直接呼ぶコードは `ModLogger` 内部だけです。
* v0.10.0 には `MelonLogger.Msg/Warning/Error` を Harmony Prefix でグローバルに横取りする `MelonLoggerInterceptor` がありましたが、MelonLoader 0.7.3 の HarmonyX が**純粋マネージドメソッド**をディトゥアする経路（`ManagedMethodPatcher.DetourTo` → `ILHookExtensions.GetCurrentTarget`）で NRE によりクラッシュし、そのクラスの `PatchAll` が丸ごと中断されました。IL2CPP 対象パッチは Il2CppInterop のネイティブ経路を通るため影響がなく、マネージドメソッドを狙ったこのパッチだけが失敗して**ミュートがまったく掛かりませんでした。** そのためインターセプターを除去し呼び出し側判定へ戻しました。

### 📂 [Core/TouchInput.cs](../../muse%20dash%20test/Core/TouchInput.cs) [NEW]
* タッチスクリーン接点を読み取る単一窓口です。**新しい Input System の `Touchscreen.current.touches` から読み取ります。**
* **レガシー `UnityEngine.Input` を使わない理由**: ゲームが Unity 2019.4 であり、このバージョンのレガシー Input は Windows スタンドアロンでタッチデジタイザを読み取れません。ROG Ally 実測で `touchSupported=True` なのに `touchCount=0` と確認されました。**あの `True` に騙されてはいけません。** レガシー経路は他環境用フォールバックとしてのみ残っています。
* **接点識別子はスロットインデックス（0～9）**: Input System の `touchId` は単調増加して値が際限なく大きくなるためゲームへ渡すのに不向きです。
* **マウス昇格遮断 (`ShouldIgnoreMouse`)**: タッチ中に Windows が 1 本目の指をマウスとしても昇格送信するため、両経路を受けると 1 回のタッチが 2 回判定されます。接点がある間とその直後 0.25 秒間はマウスを無視します。昇格がタッチより 1～2 フレーム遅れて届くため猶予が必要です。
* フレームあたり 1 回だけ実取得し、以降はキャッシュを返します。

### 📂 [Common/ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)
* `nameof` でコンパイル時に検証される Harmony パッチ対象（`typeof(...)` ＋ `nameof(...)`）は各パッチクラスに直接置き、リフレクションメンバー検索・読み書き共通ロジックは `ModReflection` にまとめました。（以前の `Core/GameBindings.cs` 生文字列集は使用箇所がなく v0.17.8 で削除しました。）

---

## 3. バトルメカニズム、リザルト判定 & 制御パッチ (`Patches/`)

### 📂 [Battle/Judge/AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) [NEW]
オールパーフェクト（All Perfect）可否を判定し、リザルト画面のフルコンボバナーを差し替えるパッチです。

> ソースファイル 600 行ルール（[AGENTS.md](../../AGENTS.md)）に従い 3 ファイルに分かれています。キャッシュと `TaskStageTarget` フックは [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs)、精度公式は [AccuracyCalculator.cs](../../muse%20dash%20test/Patches/Battle/Judge/AccuracyCalculator.cs)、リザルト画面バナー演出と記録保存は [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs) にあります。
* **`VictoryDataCache`**: インゲーム状態（`TaskStageTarget`）とスコアフォント（`Font`）をリザルト画面（Victory）で再利用できるよう保管する静的キャッシュです。
  * **ALL PERFECT 判定は `VictoryDataCache.IsAllPerfect` の 1 か所**です（v0.17.3）。勝利バナー、フルコンボ効果音ミュート（`AllPerfectSound`）、カスタム記録保存（`TrySaveCustomRecord`）のすべてがこれを呼び、数式はゲーム非依存の `AccuracyMath.IsAllPerfect`（テスト対象）にあります。
  * 判定数は `ReadJudgeCount` がリフレクションで読み取り、読めなければ `AccuracyMath.UnreadableJudgeCount`（-1）を返します。**0 にフォールバックしてはなりません** — アップデートでメンバー名が変わると全フルコンボが AP と誤判定されます。記録に書くときにのみ `AccuracyMath.CountForRecord` で 0 に変えます。
* **`TaskStageTarget_AddScore_Patch` (Prefix)**:
  * ノーツ処理によりスコアが更新されるランタイムイベント（`TaskStageTarget.AddScore`）をフックします。
  * 実行スレッドを止めずにアクティブな `TaskStageTarget` オブジェクト参照を静的キャッシュへ自動登録します。
  * 同時に、バトル HUD スコアコンポーネント（`PnlBattle.instance.currentComps.scoreValue`）からインゲーム用のメインシグネチャフォント `LuckiestGuy-Regular_150_115` を動的スキャンしてリザルトバナーへ渡すためキャッシュします。
* **`TaskStageTarget_GetAccuracy_Patch`、`GetTrueAccuracy_Patch` & `GetTrueAccuracyNew_Patch` (Postfix)**:
  * カスタム譜面プレイ時、元曲の固定分母により生じる精度不整合を解消します。譜面ロード時点で通常ノーツ（単押し、ロングノーツ頭、サンドバッグ等）、歯車（ギア）、ハート、青い音符を全数スキャンして分母をキャッシュし、インゲーム判定累計（`Perfect`、`Great`、`JumpOver`、`EnergyCount`、`MusicCount`）を公式へ代入して実際の精度を精密算出します（音符数はスコア用 `m_BluePoint` ではなく `m_MusicCount`）。
  * 精度更新時に分析およびロギングのため、原本およびオーバーライド変数状態をログ（`[APMod.Debug.Accuracy]`、Verbose 専用）へ記録します。
* **`TaskStageTarget_IsFullCombo_Patch` (Postfix)**:
  * フルコンボ判定タイミングで `TaskStageTarget` インスタンスを確保して喪失を防ぎます。
* **`PnlVictory2dManager_OnShowVictory_Patch` (Postfix)**:
  * 曲プレイ終了直後、画面にフルコンボテキストバナーが有効化される瞬間（`OnShowVictory`）に介入します。
  * キャッシュしておいた `TaskStageTarget` オブジェクト参照を通じて **Great 0、Miss 0、Cool 0、Full Combo、実際の精度 100%** 条件が完全に満たされるか（`isAllPerfect`）判定します。（`IsFullCombo()`・`GetTrueAccuracyNew()` 呼び出しは `NoInlining` ヘルパーで隔離）
  * **オールパーフェクト達成時**: デフォルト出力される `"F-U-L-L C-O-M-B-O"` アルファベット画像をすべて非アクティブ化し、新しい `"CustomAPText"` GameObject を追加してゴールド単色（`RGBA(1, 0.85, 0, 1)`）と黒のアウトライン・シャドウを適用した **"ALL PERFECT !"** テキストを代わりに表示します。
* **`EnableAPMod` スイッチ**: `AddScore`・`IsFullCombo` フックと `OnShowVictory` のバナー差し替えは `ModConfig.EnableAPMod` がオフならスキップします。一方、精度オーバーライドおよび `GetAccuracy` での `ActiveTarget` キャッシュ、そして `OnShowVictory` 前半の**ステージ終了表示（`HywStageManager.MarkStageEnded`）・カスタム曲記録保存（`CustomRecordStore.SaveResult`）**は `EnableAPMod` ゲートより先に実行されるため、スイッチをオフにしても正常動作します（バトル BGM/BGA は勝利バナーで切らずバニラのように曲の尻尾を最後まで聴かせた後に `End`/`Exit`/`Release` で停止します）。

### 📂 [Battle/Result/VictoryLongTitleFixPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryLongTitleFixPatch.cs) [NEW]
* **`PnlVictory_OnVictory_LongTitleFix_Patch`** (`Result/VictoryLongTitleFixPatch.cs`): リザルト画面 `LongSongNameController` のスクロールテキスト（`m_SimpleName`）親コンテナがオフになっていればオンにします。ゲーム原本 `Djmax` リザルトレイアウトの `MaskPos` が非アクティブで保存され長いタイトル（幅 > 484）が見えなかったアセットバグの補正です。
* **`ResultTitleProbe`** (`Diagnostics/ResultTitleProbe.cs`、観察専用、Verbose でのみ動作): `PnlVictory.OnVictory` 2.5 秒後にアクティブな `SetSelectedMusicNameTxt` のテキスト・アクティブチェーン・`m_PreWidth`/`m_LongBound` を 1 行で記録します。

### 📂 [Battle/Judge/AutoPlayPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AutoPlayPatch.cs)
* **`DBSkill_SetAutoPlay_Patch`**: スキルオートプレイ可否を決める `DBSkill.SetAutoPlay` メソッドをフックします。`config.txt` の `오토플레이=true` なら `enable = true` を強制し、`false` なら夢遊少女リンがステージ開始スキル適用中（`SkillManager_Apply_Patch` が印を付けた `SkillManager.Apply` 実行範囲、同フレーム）に掛ける強制オートプレイだけを解除して手動プレイできるようにします（曲進行中の `000501`・`84-0` ギミックは維持）。公式曲クイズ／自動打撃ギミック譜面（`ChartGimmickOverrideState.IsActive`）では `config.txt` 設定をバイパスして元の `enable` 値をそのまま維持します。`ModConfig.EnableAutoPlay` がオフなら `Prepare()` でフック自体が設置されません。
* 夢遊少女リンの強制オートを解除すると `SleepyZzzTint.OnAutoPlaySuppressed()` で印を付け、続いて生成されるキャラクターの zzz（`ParSleepySkill`）を赤色に変えます（[Battle/Scene/SleepyZzzTintPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/SleepyZzzTintPatch.cs)）。
* **`SkillManager_Apply_Patch`**: `SkillManager.Apply`（ステージ開始時のキャラクター・エルフスキル適用）Prefix/Postfix で実行範囲を `Time.frameCount` により印を付けます。`timeFromMusicStart` は `PnlBattle.GameStart` で初めてリセットされるグローバルストップウォッチのため開始判別に使えません（行き止まり参照）。判別規則は `Core/AutoPlayRules.cs`。
* **`BattleHelper_isAutoSleepy_ManualPlay_Patch`**: `BattleHelper.isAutoSleepy` ゲッター Postfix。今回のプレイで夢遊少女リンの強制オートを解除していれば（`SkillManager_Apply_Patch.SuppressedThisBattle`、プレイ開始ごとに初期化）false を返します。ゲーム呼び出し元は `GameMusic.BattleEnd`（true なら `UI/OnShowVictory` 省略 → リザルト画面フルコンボ／AP バナーなし）、`PnlVictory.SetScore`（新記録表示非表示）、`StageBattleComponent.Exit`（クエスト集計省略）の 3 か所です。規則は `AutoPlayRules.ResolveIsAutoSleepy`。

### 📂 [Battle/Judge/ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs)
`config.txt` の `강제퍼펙트=true` のとき**叩いたノーツの判定を** Perfect へ昇格させるパッチです（公式クイズ／自動打撃ギミック譜面では `ChartGimmickOverrideState.IsActive` によりバイパスされ、先行昇格された判定表も `Load` Postfix で即座に原本復元されます）。オートプレイ（入力代行）とは無関係であり、ノーツ入力とタイミングはそのまま人間が叩きます。
* **`StageBattleComponent_InitTimeNodeOrder_ForcePerfect_Patch` (Postfix)**: ステージ開始時に事前ベイクされた時間軸判定テーブル（`StageBattleComponent.m_TimeNodeOrders`）を走査し、`Great(3)`/`Cool(2)` 区間を `TimeNodeOrderBackup` へバックアップした後 `Prefect(4)` へ事前昇格します（バトル途中で設定をオンにしたときも即座に現在のテーブルを昇格し、バトル途中でオフにしたらバックアップしておいた元の値へ即座に復元します）。`isPerfectNode` には触れません。ゲームがホールド末尾でこの値を「ホールド完了」信号として使うため、すべてオンにするとホールドが末尾判定ウィンドウ最初の欄で早く終わりました（2026-10-25）。
* **`GameTouchPlay_TouchResult_ForcePerfect_Patch` (Prefix)**: タッチ判定が算出された直後である `GameTouchPlay.TouchResult(int idx, byte resultCode, uint actionType, TimeNodeOrder tno, bool isSkill, bool isElfinSkill)` の `resultCode` を `TaskResult.Prefect` で上書きするランタイム安全網です。この値が判定表示（`GameTouchPlay.ShowPlayResult`）、キャラクターアクション（`GirlActionController.Attack(actKey, result)`）、集計へ一緒に流れるため**インゲーム判定表示と記録が食い違いません**。
* **昇格対象の制限**: 打撃判定である `Cool(2)`、`Great(3)` のみを `Prefect(4)` へ上げます。`Miss(1)`（ミス）は原文方針通りバニラを維持し、`None(0)`（未判定）、`JumpOver(5)`（歯車回避）、`Fever(6)` は種類の異なる結果なのでそのままにしておかないと精度分母と歯車／フィーバー集計が保たれません。
* **叩かなかったノーツ（ミス）には手を付けません。** ミスは画面・体力・記録すべてバニラのままです。

#### ミスまで扱う場合のための実測記録
叩かなかったノーツをパーフェクトにしようとした試みで確認された事実です。関連コードは巻き戻したため（コミット `59e92a3` まで）、再び付ける際は以下を出発点にしてください。

* **経路分岐**: 叩いたノーツはすべて `GameTouchPlay.TouchResult`、叩かなかったノーツはすべて `BattleEnemyManager.SetPlayResult` に入ります。叩かなかったノーツは集計エントリーポイント（`TaskStageTarget.SetPlayResult`）を**まったく通りません**。
* **リザルト画面の MISS は派生値**です。実測で `m_MissResult=0` なのにリザルト画面に MISS 223 が出て、総ノーツ 412 − Perfect 189 = 223 と正確に一致しました。すなわちカウンターに捕まらなかったノーツがすべて MISS として表示されます。
* **ミス処理順序**（すべて同一フレーム）: `TriggerNoteMiss()` → `BattleRoleAttributeComponent.Miss()`（体力不変、MISS 演出担当） → `Hurt(-30, isAir)`（実際の体力減少） → `BattleEnemyManager.SetPlayResult(idx, Miss)`。
* **`Hurt` は値に 0 を渡しても最小 1 ダメージへクランプ**します。防ぐには呼び出し自体をスキップする必要があります。
* **ミスすべてがダメージを与えるわけではありません**: ミス 223 回中 `Hurt` は 107 回だけ来ました（`BattleProperty.missHardTime` 無敵区間と推定）。
* **検証済みの誤答 2 つ**: `GameMissPlay.MissCube` はこの経路では**ありません**（ミス 3 回の間に呼び出し 1 回・ミス成立 0 回）。`GameGlobal.MISS_NO_CHECK_TICK`（原本 `-5`）を `999999` にずらしてもミスは同様に発生します。

### 📂 [Battle/Notes/GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)
ゴーストノーツ（UID `zzxxyy` の `xx=17`、type 4）が判定線に近づくほど消えていくのを防ぎます。スケルトン・プレハブ・UID・type を一切触らないため**ゴースト固有の見た目がそのまま保たれます。**

オン／オフする場所が 2 つあります。**公式曲**は `config.txt` の `공식곡에서도 고스트 노트 보이기`（既定 `true`）、**カスタム曲**はそれぞれの `hwa info.txt` に書いた `커스텀 곡 고스트 노트 보이기`（書かなければグローバル設定に従う）です。`SkeletonData` がプロセス全体で共有されるため、**上書き前のアルファを覚えておいてオフの曲では元へ戻します。**

> [!TIP]
> Spine アニメーションタイムライン（`in_nor_44`）アルファキー書き換え構造、スケルトン＋アニメーション複合キャッシュキー、タイムライン実測フェードデータ、および失敗した 4 つの行き止まりに関する精密技術仕様は **[👻 GHOST_NOTE_ALPHA_HOLD.md](../experiments/GHOST_NOTE_ALPHA_HOLD.md)** 専用ドキュメントを参照してください。

### ノーツ色診断 (`NoteColorDiagnosticsPatch`) — 削除済み
スポーンするノーツの Spine スロット RGBA とアニメーションタイムラインをダンプしていた診断パッチでしたが、2026-08-12（`352c07b`）に除去されました。実測結果と色調変調方法は **[🎨 NOTE_COLOR_TINTING.md](../experiments/NOTE_COLOR_TINTING.md)** に残っています。そのドキュメントの C# 例はリポジトリにない参考用コードです。

### 📂 [Battle/Judge/ChangeFeverValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ChangeFeverValuePatch.cs)
フィーバーメカニズムを精密制御する中核パッチです。
* **`AbstractFeverManager_AddFever_Patch`**: キャラクターのフィーバー充電（`AbstractFeverManager.AddFever`）を横取りし、設定（`InputOverlay.blockFever`）に応じてゲージ充電量を 0 へ遮断します（公式クイズ／自動打撃ギミック譜面では `ChartGimmickOverrideState.IsActive` によりバイパス）。

### 📂 [Battle/Input/MouseTouchBridgePatches.cs](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs) [NEW]
PC 環境でマウスクリックおよびタッチスクリーン入力を横取りし、モバイルタッチ操作感へリアルタイム変換注入する中核入力ブリッジパッチです。
* **`StandloneController` & `InputManager` 3 大入力メソッドフッキング**:
  * `GetButtonDown`: マウスクリックおよびタッチ開始時に画面分割座標（左右／上下、反転モード）を計算し、`BATTLE_AIR` または `BATTLE_GROUND` へ正規キーインデックス（`0`、`1`）を注入します。
  * `GetButton`: マウス左クリック／右クリックホールド時にジャンプ滞空状態およびロングノーツ打撃を安定維持します。
  * `GetButtonUp`: マウスリリース時に正確なタイミングで入力を解除します。
* **相互排他的フィルタリング (Mutual Exclusion)**:
  * PC 既定キーマッピングによりマウスクリック時に `BATTLE_GROUND` 信号が同時流入する衝突を検知し、空中（Air）クリック中は地上信号を `result.Clear()` で完全遮断することでジャンプ直後に落下するバグを完全に防ぎます。この `Clear()` は `BATTLE_AIR`/`BATTLE_GROUND` 結果を毎回空にしてマウス・タッチだけ詰め直すため、モバイルタッチ操作がオンの間は**キーボード・パッドの空中／地上入力が丸ごとオフになります**（`BATTLE_FEVER` はそのまま）。
* **マルチタッチ & マウス右クリック連打対応**: マウス左クリック（Finger 0）と右クリック（Finger 1）を独立したタッチ指として処理し、高難度ロングノーツ同時押しおよび連打プレイに対応します。
* **タッチスクリーン 10 接点入力**: 接点読み取りは [`Core/TouchInput.cs`](../../muse%20dash%20test/Core/TouchInput.cs) に委譲します。ROG Ally、Steam Deck 等で 2 本の指による空中／地上同時入力が可能です。タッチがアクティブな間は昇格マウスを無視して二重判定を防ぎます。
* **レーン固定 (`_touchSlotIsAir`)**: 空中／地上判定を押した瞬間にのみ行い接点ごとに記憶します。毎フレーム現在座標で再計算するとロングノーツを押さえたまま指が分割線を越えたときにノーツが切れるためです。

> [!TIP]
> モバイルタッチ設定復元およびバトル入力パイプラインに関する精密仕様は **[📱 MOBILE_TOUCH_AND_INPUT_GUIDE.md](../guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)** ドキュメントを参照してください。

### 📂 [Battle/Scene/BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs) & [Battle/Scene/BossPatch.DynamicSwap.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs)
* **`Boss_InitBossObject_Patch`**: カスタム譜面（`ShouldApplyExperimentChart`）で BMS 最初の `in` ノーツのボス名・シーンを適用し、後続の `swap:` ボス群を `PrewarmBmsBosses` で事前ロードします（以前の静的 `BossRewriteRules` フォールバック配列は削除済み）。
* **`Boss_SceneBossChange_Patch`**: カスタム譜面プレイ中（`!IsDynamicBossSwap`）に背景シーン切り替えノーツで現在のボスが消えないよう `SceneBossChange` 呼び出しを遮断（`return false`）してボスを維持します。
* **`Boss_Play_Patch`**: インゲーム途中で `swap:[ボス名]:[シーン番号]` キーワードが埋め込まれたボスアクションに出会うと `m_CurBossObject` と親トランスフォームを有効化したうえでリアルタイムボスキャラクタースワップを演出します。

### 📂 [Battle/PnlBattleGameStartPatch.cs](../../muse%20dash%20test/Patches/Battle/PnlBattleGameStartPatch.cs)
`PnlBattle.GameStart` Postfix です。呼び出しログを残し Discord Presence を「プレイ中」へ更新します。**映像再生はこのファイルではなく下記 `HwaBattleMediaController` が行います。**

### 📂 [Battle/StageBattleComponentPatch.cs](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs)
* **`StageBattleComponent.GetMusicDataFromStageInfo` / `Load` / `Pause` / `Resume` / `End` / `Exit` / `Release` / `GameRestart`**: 宿主にない難易度の譜面アセット代替（`ResolveHostMap`）、バトルロード時のセッション・AP・エイジングカーブ・`ChartGimmickOverrideState.EvaluateForBattle()` 初期化および強制パーフェクト判定表昇格／復元、一時停止・再開・終了時のカスタム BGM/BGA 同期を担当します。

### 📂 [Battle/Hud/ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs) [v0.12.1]
* **`PnlBattle.MusicProgressInit` および進行バー同期**: カスタム曲プレイ時にホスト元曲長ではなく実際のカスタム譜面および音源総長に合わせてインゲーム進行バー（`sldProgress`）を正確に同期します。DOTween セッターメソッド動的フォールバックとタイムライン補正を含みます。（詳細は 9 節参照。）

### 📂 [Media/HwaBattleMediaController.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.cs), [Media/HwaBattleMediaController.Lifecycle.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.Lifecycle.cs) & [Media/HwaBattleMediaController.Video.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.Video.cs) [NEW]
カスタム BGM（ストリーミングオーディオ）および BGA（ビデオ）の準備・再生・リタイアを管理するオーディオ／ビデオコントローラーです。レディ・ゴー（`PlayReadyGo`、または省略時は `OnStageStart`）でメニューカスタムストリーミング BGM を即座に停止・リタイア（`StopCustomMenuBgm`）させたうえでバトル BGM をストリーミングロードし、カメラ下の `VideoBackgroundQuad` で `VideoPlayer` を `Prepare()` し、ゲームが音楽を開始する `FixedOffset` で再生を開始します。バトル終了（`End`/`Exit`/`Release`）時にメディアを停止し、ストリーミング BGM クリップは FMOD 非同期リーダークラッシュを避けるため 3 秒猶予（`RetireGraceSeconds`）後に破棄し、中断された `UnityWebRequest` も明示的に `Abort()`/`Dispose()` します。

### 📂 [Media/HwaMenuBgmController.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.cs) & [Media/HwaMenuBgmController.SourceAndMemory.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.SourceAndMemory.cs) [NEW]
* 曲選択およびプレイ準備画面で仮想／カスタム曲を選んだ際、背景音楽（BGM）およびデモ音源を曲フォルダの OGG ファイルで非同期ストリーミングホットスワップ（Hot-swap）適用・管理するオーディオ制御器です。どの OGG を使うかはバトル BGM と同じ規則（`SongAudioFiles`: 設定 txt と同名 → `bgm`/`battle`/`music`/`song` キーワード → 名前順先頭ファイル）で選び、`.ogg` がない仮想曲へ移ると以前のカスタム試聴をリタイアさせて宿主試聴を許可します。
* 高速スクロールスキップ、中断された `UnityWebRequest` 即時 `Abort()`/`Dispose()`、押し出されたストリーミングクリップの 3 秒猶予解放機構を内蔵しています。

### 📂 [Battle/Hud/InputOverlay.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.cs) [NEW]
(付属ファイル: [Colors.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Colors.cs), [Config.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Config.cs), [ConfigFile.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.ConfigFile.cs), [Patches.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Patches.cs), [Render.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Render.cs))
インゲーム画面隅にリアルタイムキー入力を描画してモニタリングするオーバーレイ機能です。欠落項目を保持する自己修復（Self-healing）設定ロジックを内蔵しています。

### 📂 [Battle/Hud/JudgmentBar.cs](../../muse%20dash%20test/Patches/Battle/Hud/JudgmentBar.cs) [NEW]
ゲーム打撃判定時に生じた誤差時間をリアルタイムで分析し、判定バー UI 上にインジケーター目盛りとして描画するグラフィック可視化パッチです。誤差は `GameTouchPlay.TouchResult` Postfix にて `JudgmentBarRules.ResolveInputTimeSeconds` を通じキー入力時刻 `gTouch.tickTime` を優先使用して（`!isSkill && !isElfinSkill` かつ `±0.25s` 以内のとき、そうでなければ `m_LastMusicTick / 1000` へフォールバック）`inputTimeSec − md.tick` で計算します。ゲーム判定ロジックとの照合（時計は同じで、読み取り時点と固定 ±50/±130ms 色基準が異なり得る）は [JUDGMENT_BAR_TIMING.md](../experiments/JUDGMENT_BAR_TIMING.md) にあります。

---

## 4. 譜面注入 & セーブ保護パッチ (`Patches/Chart/`, `Patches/Save/`)

### 📂 [Chart/DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs)
譜面改造の中核パッチです。曲の元データを複製した後、曲フォルダに BMS があれば BMS から作った `ExperimentNoteSpec` で、なければコードに定義した `ExperimentNotes` 配列で譜面を再構築して上書きします。
* **`ApplyExperimentChart()`**: メモリ汚染やリストビュー不一致を避けるため `DBStageInfo` のノーツリスト（`musicList`）参照をそのままにし、`Clear()` 後にアンカー（`[0]`）と新しいノーツを詰め直す方式でその場修正（In-place）します。

### 📂 [Chart/DBStageInfoExperimentChart.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.cs) (partial 分割)
ロングノーツ小節演算、ボス投射体速度補正、特殊シーン切り替えインデックス（`IbmsId`）マッピングなど複雑な譜面加工ロジックを担当し、責務ごとに次の partial ファイルへ分割されています。
* `DBStageInfoExperimentChart.Bms.cs` — BMS ノーツを内部 `ExperimentNoteSpec` へ変換
* `DBStageInfoExperimentChart.DtTable.cs` — ノーツ系列別 dt 推奨表の照合および選択的自動補正（`dt를 권장 표로 고치기`）
* `DBStageInfoExperimentChart.Resolve.cs` — UID・プレハブ・効果音・ノーツタイプ解釈
* `DBStageInfoExperimentChart.Sorting.cs` — ノーツ整列および double 状態補正
* `DBStageInfoExperimentChart.Schema.cs` — スペック／定数／ヘルパーモデル
* `DBStageInfoExperimentChart.Diagnostics.cs` — ノーツダンプおよびデバッグログ

### 📂 [Save/DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs) [NEW]
仮想曲／アルバム（`1999-` プレフィックス）のプレイデータが実際のゲームローカルおよびクラウドセーブファイルに記録されないよう、`DataManager.Save()` 時点でコレクションデータの仮想キー群を安全にふるい落とす精密浄化モジュールです。

---

## 5. メニュー UI & カスタム仮想アルバムパッチ (`Patches/Menu/`, `Patches/Battle/Hud/`)

### 📂 [Menu/Tags/CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs)
ゲームデータベースに **「実験用仮想アルバム（UID: 1999-0）」** を実行時に登録するマネージャーです。
* **`RegisterAll()`**: 仮想アルバムタグとカスタム曲の仮想レコードをデータベースソートマップ（`dbMusicTag`）へ登録します。
* **`CleanPurchaseProperties()`** (`Support/CustomTagRegistrySupport.cs`): 複製で作った仮想オブジェクトが元の DLC 購入情報をそのまま受け継がないよう、`needPurchase`・`free`・`pay_ids`・`dlc` を名前で探して空にします。ないメンバーは静かにスキップします。ゲーム 6.7.0 で実際に引っ掛かるのはアルバム（`AlbumsInfo`）の `needPurchase`・`free`・`pay_ids` だけです。曲（`MusicInfo`/`MusicExInfo`）にはこれらメンバーがなく、`dlc` は 3 つの型どこにもありません（2026-09-28 ダンプ照合）。ただし `MemberwiseClone()` が参照を共有し得るため、参照分離を確認したうえで適用する必要があります。

### 📂 [Menu/Tags/CustomTagPatches.Album.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.Album.cs)
* `GetAlbumInfoByMusicInfo` 等をフックし、仮想曲のアルバム情報を要求されたらあらかじめ作っておいたカスタムアルバムメタデータ（`CustomAlbumInfo`）を返します。これにより仮想アルバムでも UI スクロールが正常動作します。
* **ローカライズ DB は曲を UID ではなく「行番号」で問い合わせます。** `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(index)`（曲名・アーティスト）と `DBConfigLocalAlbums.GetLocalTitleByIndex(index)`（パック名）どちらもインデックス 1 つだけを受け取ります。そのため**「誰についての質問か」が引数にありません。**
  * 仮想曲は宿主のシャローコピーまたは別アルバム曲と同じ行番号（`BaseDataObject.listIndex`、`MusicInfoWrapper.listIndex`）を持つため（以前は `musicIndex` を行番号と見ていたが曲が 7 曲に増えると `listIndex=23` vs `musicIndex=10` に分かれたため ISIL 分析で訂正）、単に「その番号で来る検索へカスタム名で答える」だけで防ぐと**他の曲の名前検索まで横取りして**曲インデックス画面の無関係な曲がカスタム曲名に見えます。パック名側も同様に「カスタムタグを見ている間」だけ条件にすると画面のパック名が全部 `실험 앨범` になります。
  * そこで [SelectedSongLocalizationScope](../../muse%20dash%20test/Patches/Menu/Tags/SelectedSongLocalizationScope.cs) により**「今選択された 1 曲を描画している最中」の区間でのみ**答えます。スコープを開く場所は実測で確認された 2 か所です — `PnlStage.ChangeMusic`（選択曲情報パネル更新一式を包みます。この際タイトル検索がセッションの `SelectedMusicUid` 更新より先に起きるため、先に呼ばれる `PnlStage.SetAchievementPercent(MusicInfo)` で新曲 UID を `DrawingUid` に受け取っておきます）と `SetSelectedMusicNameTxt.Awake`/`OnEnable`。スコープは `Enter`/`Exit` ペアが壊れても**フレームが越えれば自動で閉じます**（開いたまま固着するとバグがそのまま戻るため）。
  * スコープ外から入って拒絶された検索は呼び出し地点あたり 1 回ログを残します。**そのログが出ているのにカスタム名が出ない画面があれば、その画面を描画するメソッドをスコープ入り口へ追加せよという合図です。**
  * 残る限界（許容）: 曲を送る `ChangeMusic` の中でリストセルが一緒に描画されると、そのフレームに限り同じ行番号の曲 1 つがカスタム名に見えることがあります。`index == 1999`（グローバルアルバムインデックス）で入るパック名検索は実アルバムがそれほど多くないためスコープと無関係に常に答えます。

### 📂 [Menu/Tags/AlbumTagTogglePatch.cs](../../muse%20dash%20test/Patches/Menu/Tags/AlbumTagTogglePatch.cs) [NEW]
タグボタンタブ UI コンポーネント（`AlbumTagToggle`）を検知してカスタムタグアイコン画像を動的に差し替える UI レンダリングオーバーライダーパッチです。
* **`AlbumTagToggle_Init_Patch` (Postfix)**:
  * インゲームのタグタブセルが初期化される `AlbumTagToggle.Init` 時点を Harmony Postfix で安定して横取りします。
  * 当該コンポーネントの `tagInfo` プロパティが仮想タグ UID（`tag-muse-dash-test`）を指しているか型安全（Type-Safe）にスキャン・検知します。
  * 検知完了時、`ゲームフォルダ/hwa tag image/tag_icon.png` を読んで `UnityEngine.ImageConversion.LoadImage` で `Texture2D` を作りキャッシュします。そのファイルがなければ DLL に内蔵されたリソース（`muse_dash_test.Resources.tag_icon.png`）をその場へ先に取り出します。
  * その後、該当 `AlbumTagToggle` 内部の下位アイコンコンポーネントプロパティ `m_IconImg`（RawImage）へカスタムテクスチャを直接オーバーライドして差し替えを完了します。

### 📂 [Battle/Hud/HpMod/HywStageManager.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywStageManager.cs) & [Battle/Hud/HpMod/HywTextStyler.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywTextStyler.cs)
バトル体力バー UI の強制改造を管理するクラス群です。
* **`CheckForStageAndModify()`**: 体力バーオブジェクト（`SldHp` 等）を探して存在すればバトルシーンへ入ったと検知し、体力バー配下の `Text` コンポーネントを抽出します。バトル画面（`PnlBattle`）が出たのに 5 秒間体力バーが一度も見つからなければ（公式クイズギミック曲レジェンドモード）`HealthBarSearchGate` でそのプレイの検索を止めます。`IsBattleRunning` は体力バーと無関係なバトル画面状態であり、引っかかり計測（`BattleHitchProbe`）が体力バーのないプレイも測れるよう使います。
* **`ApplyMadeByHywStyle()`**: 見つけた体力テキストを `"made in 화영왕"` 文言に変え、フォントサイズと色を調整します。

### 📂 [Battle/Hud/HpMod/ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs) [NEW]
体力バー数値が変わるときに動く元の C# イベント群（`OnGameStart`、`OnHpRateChange`、`OnHpDeduct`、`OnHpAdd`）を直接フックして即座にテキストと書式を強制更新する体力バーフックパッチです。過度なログスパム防止のための 10 秒クールダウン制限が実装されています。

### 📂 [Menu/Stage/SetSelectedMusicNameTxtPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/SetSelectedMusicNameTxtPatch.cs) [NEW]
曲選択 UI で仮想カスタム曲を検知し、タイトルとアーティストテキスト UI コンポーネント（`SetSelectedMusicNameTxt`）の出力テキストを元曲名ではなく仮想カスタム曲データへ適切に置き換えて適用するパッチです。

### 📂 [Menu/Setting/PnlInputMobilePatch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs) [NEW]
PC Steam ビルド内部で無効化されていたモバイル専用タッチ操作設定画面（`PnlInputMobile`）を復元し、設定イベントを連動させるパッチです。
* **`PnlPlaySetting_OnAwake_MobileInput_Patch` (Postfix)**:
  * ゲームオプション画面（`PnlPlaySetting`）の「入力設定」ボタンクリック時、既定の PC キー設定パネル（`m_PnlInputSettingStandlone`）を隠しモバイル専用設定パネル（`m_PnlInputSettingMobile`）を強制有効化します。`ModConfig.EnableMobileTouch` と `config.txt` の `모바일터치조작` が**両方とも**オンのときにのみそうし、そうでなければ PC パネルをそのままにします。
* **`PnlInputMobileLifecyclePatches` (Postfix)**:
  * `SetLeftRight`（左右／上下モード）、`SetTouchReverse`（反転）、`SetAutoFever`（手動／自動フィーバー）メソッドをフックし、プレイヤーが UI で変更したモバイル設定値をリアルタイムで検知・ロギングします。

### 📂 [Menu/Setting/PnlPlaySetting_OnEnablePnl_LabelFit_Patch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlPlaySetting_OnEnablePnl_LabelFit_Patch.cs) [NEW]
* **`PnlPlaySetting_OnEnablePnl_LabelFit_Patch` (Postfix)**: プレイ設定画面の左区分ラベル（`TxtNormal`/`TxtAdvanced`）が 16:9 で画面外に切れるバニラレイアウトを補正します。ラベル左端を画面内へ、右端を最初の設定行の前まで広げ、best fit 最小サイズを 24 へ下げます。設計・実測値は [HANDOVER_NOTES.md](HANDOVER_NOTES.md) 1 節「メニュー UI レイアウト補正」。

### 📂 [Common/ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)
IL2CPP から直接アクセスしにくいフィールドやプライベート構造体をリフレクション・キャストで読み込むラッパーツールです。Unity メインスレッド上でランタイムオブジェクトを安全に抽出します。

### 📂 [Menu/Music/PnlMusicDiagnostics.cs](../../muse%20dash%20test/Patches/Menu/Music/PnlMusicDiagnostics.cs) [NEW]
* リフレクションを活用し、インメモリ Unity UI コンポーネントの文字列フィールド値を安全にデコードして精密ダンプする分析およびログ収集ツールです。（付属: `PnlMusicDiagnostics.AudioClip.cs`、`PnlMusicDiagnostics.Extraction.cs`）
* **`ApplyPrepMusicInfo` は名前と違い画面へ書き込む処理も行います** — 仮想曲なら準備パネルにタイトルを上書きし、パネルから使えそうなタイトルを読めなければ `PnlStage` にも上書きします。この 2 つはログ水準と無関係に実行されます。
* それ以外の抽出（`ExtractMusicInfo` — クリップ・アーティスト・レベルデザイナー、パネルメンバー全体リフレクション、シーン `AudioSource` 検索）は `LogCompact` 1 行のための観察なので **`LogLevel = "Verbose"` のときにのみ**実行されます。オフならタイトルだけ読み（`ExtractTitle`）、今の曲がバニラ曲と確認されればそれもスキップします。

### 📂 [Menu/Stage/PnlStagePatchHelper.Search.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatchHelper.Search.cs) [NEW]
* 入力された検索語（Query）に一致する `MusicInfo` をグローバル DB から探し類似度の高い曲を返す検索モジュールです。

---

## 6. その他診断および音楽連携補助パッチ

### 📂 [Infrastructure/PatchHealthCheck.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchHealthCheck.cs) [NEW]
* MOD ロード時点でゲームバージョンアップデート等により壊れたパッチ対象（Hook 失敗またはメソッド構造変形）がないか有効性・整合性を自己診断し、エラーおよび結果を要約ロギングする診断モジュールです。

### 📂 [Menu/Music/MusicButtonCellPatch.cs](../../muse%20dash%20test/Patches/Menu/Music/MusicButtonCellPatch.cs)
曲選択リストの個別曲セル（`MusicButtonCell`）のクリック／初期化ライフサイクルへ介入し、曲選択状態を追跡して仮想曲のテキスト・カバーアートを動的に注入するパッチです。
* **`MusicButtonCell_OnButtonClicked_Patch`**:
  * **(Prefix)** 曲セルクリック（`OnButtonClicked`）時点で当該セルの `musicInfo.uid` を `CustomPlaySession.Current.LastClickedMusicUid` に記録し、`RememberMusicSelection(uid)` でセッション選択状態を更新します。
  * **(Postfix)** クリック処理直後に `SelectedMusicUid` と `LastClickedMusicUid` を `[Postfix]` ログへ出力し、両 UID の同期／Stale 可否を診断します。
* **`MusicButtonCell_UiRefresh_Patch` (Postfix)**:
  * `UiRefresh`（`InitMusicCell` 内部からも呼ばれる）時に仮想曲（`CustomContentIds.IsVirtualSong`）に限りキャッシュ済み manifest（`info.txt`）のタイトル・アーティストでセル内部 `Text` コンポーネント（`SongTitle`/`Artist` 等）を上書きします。
  * 曲フォルダの `cover.png` をデコード・キャッシュ（`CoverImageManager`）してセルの `ImgCover` スプライトへ差し替え、診断のため UID あたり 1 回現在のカバー名を `[CoverDiag]` としてロギングします。
* **[CoverImageManager.cs](../../muse%20dash%20test/Patches/Menu/Music/CoverImageManager.cs)**: 曲フォルダの `cover.png` を `Texture2D`/`Sprite` へデコードして UID 別に最大 64 件まで LRU キャッシュ（超過時は最も長く未使用だった項目のネイティブリソースを破棄）し、ファイルがないかデコード失敗した UID は `missing` 集合に記録して不要な再試行 I/O を遮断します。

---

## 7. カスタムプレイ記録システムおよび UI 連携パッチ

### 📂 [Core/CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs) [NEW]
仮想曲の難易度別プレイ記録をローカル JSON ファイルとして保存・読み込みするデータ管理クラスです。
* **`SaveResult(...)`**: 記録を `{曲フォルダ名}_{difficulty}.json` ファイルへシリアライズして永続保存します。
* **`LoadResult(string uid, int difficulty)`**: フォルダ名キー →（旧版）`{uid}_{difficulty}.json` →（さらに古い）`{uid}.json` の順に探して読み込みます。
* **`ResolveRecordKey(string uid)` [v0.10.2]**: 記録ファイルのキーを **uid ではなく曲フォルダ名で**解釈します。uid（`1999-N`）は `hwa` フォルダを名前順ソートした**連番**のため（`HwaResourceManager.PreloadHwaManifest`）、曲フォルダを追加・削除・改名すると丸ごとずれて他人の曲の記録が付いてしまいます。フォルダを解決できないか結果が `hwa` ルート自身（テストスロット 3 つが全部同名になる）なら uid へ戻ります。
* **譜面指紋照合 [v0.10.2]**: 読み込んだ記録が**今そのスロットに入っている譜面**のものかを `ChartFingerprint` で確認し、違えば `null` を返します。ファイルは消しません。
* 2 つの仕組みは異なる事故を防ぎます — **フォルダ名キー**は連番ずれで記録が別曲に付くのを、**譜面指紋**は同じフォルダ内で BMS だけ差し替えたとき古い記録が残るのを防ぎます。JSON には `chartFingerprint` と `songFolder` が一緒に記録されます。
* **パース結果キャッシュ**: パネル更新のたびに同じファイルを開き直してパースしないよう `FileStampCache` に**ファイルパス別で**保管します（uid 別ではありません — uid は連番なのでずれます）。保管するのはパース結果だけで、パス解決と譜面指紋照合は毎回やり直します。`SaveResult` は書き込み直後にそのパスを無効化します。`기록 로드 성공` ログは**ファイルを実際に読んだときだけ**出るため、同じ曲を選び直したときにこの行がないのは正常です。

### 📂 [Core/FileStampCache.cs](../../muse%20dash%20test/Core/FileStampCache.cs)
ファイルを読み加工した結果をパス別に保管し、ファイルのサイズ・更新時刻がそのままだと読み直さない小さなキャッシュです。フォルダ監視や有効期限を使わないためゲーム外でファイルを修正・削除しても次回検索に反映されます。ゲーム非依存でロジックテスト（`FileStampCacheTests`）により検証されます。
* 同じサイズ・同じ更新時刻で書き直されたファイルは属性だけでは区別できません（FAT 系は更新時刻解像度が 2 秒）。ファイルを直接書く側は `Invalidate` を呼んでください。

### 📂 [Core/ChartFingerprint.cs](../../muse%20dash%20test/Core/ChartFingerprint.cs) [v0.10.2]
BMS ファイル内容の SHA-256 先頭 16 桁で「今そのスロットの譜面」を識別します。BMS がないスロットは `none` です。
* **なぜ必要か**: 記録ファイルキーは `{uid}_{難易度}` なのに、この uid は `hwa` フォルダを名前順ソートした**連番**です（`HwaResourceManager.PreloadHwaManifest`）。譜面内容もフォルダ名も記録と結び付いていないため、フォルダ内の BMS だけ差し替えたり曲フォルダを追加・削除して連番がずれると**以前の譜面の記録が別譜面にそのまま付きます。**（2026-08-20 実測: 319 ノーツ譜面の FC/AP 記録が 43 ノーツの新譜面のベスト記録として表示されました。）
* 曲選択／準備パネルが記録をセッションあたり数十回読み直すため（実測 86 回）、パス・サイズ・更新時刻でキャッシュします。
* 指紋計算に失敗したら（`null`）判定をスキップして通過させます。一時的な読み込み失敗で正常な記録を隠す方が悪いためです。

### 📂 [Menu/Stage/CustomRecordUiPatchHelper.cs](../../muse%20dash%20test/Patches/Menu/Stage/CustomRecordUiPatchHelper.cs) [NEW]
仮想曲プレイデータ（精度、スコア、最大コンボ、フルコンボ等）をゲーム内各 UI パネルへバインドする専用ヘルパーです。
* **`ApplyCustomRecordToPnlStage`**: 曲選択画面の達成率パーセントラベルを更新するか、記録がない場合は領域を完全に隠して綺麗にみせます。
* **`ApplyCustomRecordToPnlPreparation`**: 曲待機画面の達成度数値を更新し、プレイ履歴がある場合にのみ**ベスト記録詳細ボタン（`btnDownloadReport`）**を有効化します。
* **`ApplyCustomRecordToPnlRecord`**: ポップアップ詳細カード内の最大コンボ、累計クリア回数（`record.playCount`、最小 1）、精度等を注入し、記録がない項目はハイフン（`-`）処理します。

### 📂 [Menu/Stage/PnlReportCardPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlReportCardPatch.cs) [NEW]
プレイベスト記録レポートカード（`PnlReportCard`）ロード時点で元のセーブデータ検索による NullReferenceException クラッシュを完全に防ぎ、メタデータを直接注入する Harmony パッチです。
* **`RefreshBestRecord` (Prefix)**:
  - ゲーム元メソッドの実行を全面遮断（`return false`）して強制終了を防ぎます。
  - 仮想曲フォルダの `info.txt` マニフェスト・`cover.png` カバー画像とプレイ記録 JSON をマッピングし、アルバムアート、タイトル、アーティスト、ベストスコア、コンボ、FC リボンを描画します。
  - **難易度星印およびレベル連動**: 選択した難易度マーク（`starObjs`）だけを有効化しレベル数値（`starTxtValues`）を注入します。
  - **ランク画像無効化**: ランク画像 `imgS` オブジェクトをオフにして不完全なランクの代わりに記録データのみを際立たせます。
  - **詳細分析ログ**: メタデータ検索やコンポーネント欠落時に原因を把握できる詳細警告ログ（`[PnlReportCard.RefreshBestRecord.Debug]`）をロギングします。

### 📂 UI パッチフック群
* **[PnlStagePatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatch.cs)**: 曲選択リスト切り替えおよび難易度 UI リフレッシュ時点で達成率を即座にオーバーライドします。
* **[PnlPreparationPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlPreparationPatch.cs)**: 曲準備パネル有効化時にベスト記録ボタン連動状態を初期化し、フレーム遅延対応のため Delayed コルーチンを実行します。
* **[PnlRecordPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlRecordPatch.cs)**: 記録ポップアップ有効化時に詳細スタッツ（スコア、精度等）を注入します。

---

## 8. パッチインストーラーおよびヘルスチェック (`Patches/Infrastructure/`)

### 📂 [Infrastructure/PatchInstaller.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchInstaller.cs) [v0.12.1]
MelonLoader の既定自動パッチ（`PatchAll`）に代わり、MOD の全 Harmony パッチを手動検証および選別適用するクラスです。
* **事前 JIT コンパイル検証 (`TryFindUncompilablePatchMethod`)**: ゲームアップデートでフィールドやメソッドが消えてランタイム JIT エラー（`MissingMethodException`）を誘発するパッチを事前に検知し、該当パッチクラスだけを安全に隔離（`skipped`）してゲーム全体のクラッシュを防ぎます。
* **複数パッチ部分適用 (`ApplySurvivingMethodPatches`)**: 1 つのパッチクラス内に複数のターゲットメソッドがあるとき、一部メソッドがゲームアップデートで変更または削除されても存在する正常対象にのみ個別の `Prefix`/`Postfix`/`Transpiler`/`Finalizer` を適用して残り機能を生かします。動的ターゲット（`TargetMethods`/`TargetMethod`）と静的アトリビュートターゲットの両方に対応します。

### 📂 [Infrastructure/PatchHealthCheck.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchHealthCheck.cs) [v0.12.1]
ゲームロード時点で全パッチ対象クラスおよびメソッドの実際のバインディング可否を全数検査する健全性診断器です。
* **`InspectPatchClassTargets`**: パッチクラス別の正常解決ターゲット数と欠落ターゲット一覧を集計します。
* **`TryResolveDynamicTargets`**: `TargetMethod` または `TargetMethods` を使うランタイム動的ターゲットパッチも、リフレクションで安全に実対象 `MethodBase` 一覧を抽出して有効性を点検します。

---

## 9. 外部連携および進行バー制御

### 📂 [Integration/DiscordPresenceManager.cs](../../muse%20dash%20test/Integration/DiscordPresenceManager.cs) [v0.12.1]
ゲーム内蔵 `Il2Cpp.DiscordManager` を横取りし、現在選択曲およびインゲームプレイ状態を Discord プロフィール（Rich Presence）へリアルタイム反映します。
* **JIT 境界隔離 (`[MethodImpl(MethodImplOptions.NoInlining)]`)**: ゲームアップデート時に Discord SDK や内部メソッドシグネチャが変わっても上位 `try-catch` で例外を 100% 吸収できるよう、呼び出し部を NoInlining ヘルパー（`TryInvokeSetUpdateActivity`、`IsDiscordManagerInstanceAvailable`、`TryReadSongDetailsFromDb`）へ分離しました。
* **イベントベース更新**: 毎フレームポーリングせず、曲選択（`UpdateForSelection`）、バトル進入（`UpdateForPlaying`）、バトル終了時点でのみイベントを送信します。

### 📂 [Battle/Hud/ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs) [v0.12.1]
カスタム曲プレイ時にホスト元曲長ではなく実際のカスタム譜面および音源長に合わせてインゲーム進行バー（Slider）を正確に同期します。
* **セッターメソッド動的フォールバック (`PnlBattle_MusicProgressSetter_Patch`)**: `PnlBattle.MusicProgressInit` 内部のコンパイラ生成 DOTween DOSetter メソッド（`_MusicProgressInit_b__48_1`）番号がゲームアップデートで変わる場合に備え、固定名検索失敗時は `_MusicProgressInit_b__*` パターンと `void(float)` シグネチャを動的に探索してバインドします。
* **JIT 隔離**: `ReadChartDurationFromStageInfo`、`TryReadStageBattleElapsed` に `NoInlining` を適用し Il2Cpp バインディング変更時のランタイムクラッシュを防ぎます。

---

## 10. リソースマネージャーおよびランタイムセッション

### 📂 [Media/HwaResourceManager.cs](../../muse%20dash%20test/Patches/Media/HwaResourceManager.cs) [v0.12.0～v0.12.1]
`hwa/` ルートフォルダ内の曲ディレクトリをスキャンして仮想曲 UID（`1999-N`）へマッピングし、マニフェスト（`info.txt`）と複数難易度別 BMS 譜面セット（`BmsChartSet`）を統括管理する中核マネージャーです。
* **複数難易度譜面 (`BmsChartSet`)**: `info.txt` の `난이도N bms: <ファイル名>` 設定をパースして各難易度スロット別に独立した譜面をロードし、指定のないスロットは基本譜面へフォールバックします。
* **BMS ファイル監視 (`Watcher`)**: バックグラウンドファイル変更を検知してホットリロード待機列へ入れ、安定化遅延後に譜面をリアルタイム再ロードします。
* **全体キャッシュ回収 (`ClearCaches`)**: マニフェスト、BMS 譜面、仮想曲一覧だけでなく `CoverImageManager` のテクスチャと `ChartFingerprint` ハッシュキャッシュまで一括整理してメモリリークを防ぎます。

### 📂 [Core/CustomPlaySession.cs](../../muse%20dash%20test/Core/CustomPlaySession.cs)
現在選択またはプレイ中の曲のセッション状態（選択曲 UID、実験譜面適用可否、元曲情報、難易度別譜面等）を保管するシングルトンセッションコンテナです。
* `ShouldApplyExperimentChart`: 現在の曲がカスタム曲か否かを判断する単一関門の役割を担います。

### 📂 [Core/ModConfig.cs](../../muse%20dash%20test/Core/ModConfig.cs)
`UserData/MelonPreferences.cfg` と連携し、16 種類の `Enable*` 機能トグル（`EnableAgingCurve`・`EnableQuizDiagnostics` 含む）、`EnableVerboseLog`・`ForceChristmas`、診断ログレベル（`LogLevel`）を管理します。

---

## 11. ドキュメントとソースコードの同期状態

このドキュメントは MOD の実アーキテクチャと継続的に同期されます。

* 現在のドキュメントは体力バー UI モジュール（`HywHpTextMod`）、背景映像／BGM（`HwaBattleMediaController`）、仮想アルバムシステム（`CustomTagRegistry`）、オートプレイ／フィーバー制御、オールパーフェクト判定・バナー（`AllPerfectJudgePatch`、`VictoryBannerPatch`）、セーブデータ浄化（`DataManager_Save_Patch`）、カスタム記録保存および UI 連携モジュール（`CustomRecordStore`、`CustomRecordUiPatchHelper`、`PnlReportCardPatch`）を完全に反映しています。
* **v0.12.0～v0.12.1 最新追加反映**:
  * パッチ設置および JIT 事前診断モジュール (`PatchInstaller.cs`, `PatchHealthCheck.cs`)
  * Discord Rich Presence 連携および JIT 隔離 (`DiscordPresenceManager.cs`)
  * 進行バーセッターメソッド動的フォールバックおよびタイムライン同期 (`ProgressBarPatch.cs`)
  * 複数難易度 BMS 譜面およびリソース寿命周期管理 (`HwaResourceManager.cs`)
  * グローバルセッションおよび機能トグルモジュール (`CustomPlaySession.cs`, `ModConfig.cs`)
* **別サブプロジェクト**: ゲーム非依存純粋ロジック単体テストは `muse dash test.LogicTests/` に、オフライン静的シグネチャダンパーは `SignatureDumper/SignatureDumper.cs` ＋ `SignatureFormatter.cs` に分離されています。
* **全ファイル一覧は下記 12 節が基準です。** 上記 2～10 節は主要ファイルのみを詳しく扱い、残りファイルは 12 節に 1 行ずつ載っています。新しい `.cs` ファイルを作ったら 12 節へ 1 行追加してください。CI（`Logic Tests`）が `tools/check-code-reference.ps1` で全ソースファイル名（`.cs` 単位）がこのドキュメントにあるか（正方向・§12 逆方向）を確認し、`README.md`・`AGENTS.md`・`CHANGELOG.md`・`docs/**/*.md` の相対 Markdown リンク整合性も併せて検査するため、抜けたり壊れたりすると失敗します（2026-11-25 監査第 9 回: ソース 161 個中 73 個がこのドキュメントにありませんでした）。

---

## 12. 全ファイル地図

2～10 節で個別に扱わなかったファイルの 1 行役割です。パスは `muse dash test/` 基準です。詳細な設計意図は各ファイル先頭コメントと [HANDOVER_NOTES.md](HANDOVER_NOTES.md) を参照してください。

### `Bms/` — 譜面解釈（ゲーム非依存、ロジックテスト対象）
| ファイル | 役割 |
| --- | --- |
| `BmsParser.Lexer.cs` | BMS 行単位トークン化（コメント行判定、ヘッダー・チャンネル分離）。`BmsParser` の partial |
| `BmsModels.cs` | パーサー結果モデル（ノーツ・BPM 変更・小節長）および同 Tick 変更の適用順 |
| `BmsWavParser.cs` | `#WAV` 定義から uid・dt を読み取る。フォルダ接頭を `\`・`/` 両方直接削り（CHECKLIST 1 節）、ボス発射体速度 2・3 uid → 速度 1 マッピング |
| `BmsPrefabNames.cs` | uid → 公式ノーツプレハブ名（サンドバッグ・歯車・ハンマー・ライダー例外含む、ゲーム非依存） |
| `BmsDtTable.cs` | ノーツ系列別 dt 推奨表・許容範囲（5 番シーン発射体専用値含む、HANDOVER_NOTES 1 節） |
| `BmsGimmickNotes.cs` | 公式ギミック・クイズノーツ（`0005xx`～`0011xx`）45 種レジストリ、接頭辞判別および公式ギミック譜面 `config.txt` バイパス判定規則（ゲーム非依存） |
| `BmsFileNames.cs` | BMS ファイル名判定（一時ファイル除外、難易度接尾辞など） |
| `BmsHostMaps.cs` | 宿主にない難易度のとき代わりに読み込む譜面アセット難易度を決定（`0-4`・`0-0` Master NRE 防止） |
| `BmsChartSet.cs` · `BmsNoteMatcher.cs` · `BmsBossSwapPlanner.cs` | 難易度別譜面束・再ロードマージ、ノーツ uid マッチング、ボススワップ計画 |

### `Core/` — 共用基盤
| ファイル | 役割 |
| --- | --- |
| `ModInfo.cs` | MOD バージョンの単一ソース（`MelonInfo`・アセンブリバージョンが読む、`CHANGELOG.md` とともに更新） |
| `ModLogMessageHandler.cs` | 補間文字列ログハンドラー。レベルがオフなら文字列を作らない |
| `LogFormatRules.cs` | 曲表記（`「タイトル」 (uid, フォルダ)`）、難易度・長さ・有効オプション等 Info ログ可読性フォーマッター（ゲーム非依存） |
| `GameVersionCheck.cs` | 検証バージョン（6.7.0）・`GameAssembly.dll` サイズ指紋・MelonLoader バージョン（0.7.3）と比較しアップデート警告 1 行 |
| `AtomicFile.cs` | 一時ファイルに書いてリネーム上書きする安全保存（記録・設定・フラグ） |
| `RecordArchive.cs` | 譜面が変わったスロットの古い記録を `record/archive/{ファイル}.{指紋}.json` へ保管する規則（戻せば復元） |
| `TextFileDecoder.cs` | BMS・`info.txt` を BOM → 厳格 UTF-8 → CP949 → Shift-JIS の順に見分けて読む（メモ帳 ANSI 保存対策） |
| `EmbeddedResource.cs` | アセンブリに埋め込んだリソース（タグアイコン）をゲームフォルダへ取り出す（短い読み取り防止） |
| `SafeAccess.cs` | 診断・防御的検索の例外飲み込み ＋ Verbose 原因記録 |
| `AccuracyMath.cs` | カスタム曲精度数式と ALL PERFECT 判定（`IsAllPerfect`: FC+Great0+Miss0+Cool0+100%、`UnreadableJudgeCount` = -1）（ゲーム非依存） |
| `AgingCurveAnalyzer.cs` · `AgingCurveModels.cs` | プレイ中の打撃誤差・分散（UR）・後半持久力・高密度処理力を分析してフィジカル年齢と診断書を算出するお遊びモードエンジンとスナップショット／レポートモデル（ゲーム非依存） |
| `AutoPlayRules.cs` | `DBSkill.SetAutoPlay` 最終値規則（公式ギミック譜面優先 → `config.txt` オートプレイ → スキル適用範囲内の夢遊少女リンオン要求解除）と同フレーム範囲判定（ゲーム非依存） |
| `GimmickDiagGate.cs` | ギミック譜面メソッド呼び出し診断ログゲート（純粋ロジック）。判別前の行は最大 200 行溜めておきギミック譜面なら出力し通常曲なら破棄、ギミックプレイ終了後のリザルト画面呼び出しも残す。`ForceAll`（設定 `EnableQuizDiagnostics`）なら全曲で即出力。ロジックテスト対象。 |
| `ForcePerfectRules.cs` | 強制パーフェクト昇格対象判定（`Cool`/`Great`）と `m_TimeNodeOrders` 原本バックアップ・復元状態（`TimeNodeOrderBackup`、ゲーム非依存） |
| `JudgmentBarRules.cs` | 判定バー入力時刻決定規則（`ResolveInputTimeSeconds`: スキル／エルフ自動打撃除外および 0.25s フォールバック、ゲーム非依存） |
| `PlayRecordMerge.cs` | 前回記録と新規プレイを合わせる規則（ベスト記録と達成バッジ分離） |
| `CustomRecordStore.Serialization.cs` | カスタム記録 JSON シリアライズと譜面指紋フィールド |
| `MusicDecimalText.cs` | ゲーム `Decimal.ToString()` 結果をロケール無関係で double へ戻す |
| `HiddenUnlockText.cs` | 隠し解禁データ → 曲選択画面 1 行文言規則 |
| `SaveSelectionRules.cs` | セーブ「最後の選択」が MOD 専用タグ・アルバム・曲ならバニラ値に変える規則 |
| `OfflineSandboxRules.cs` | `OFFLINE_SANDBOX.txt` フラグパース（`TryParseFlagText`）、遮断 URL 判別およびオフライン紫色エラートースト抑制判別（`ShouldSuppressErrorToast`、ゲーム非依存） |
| `TagRefreshRules.cs` | `RefreshStageDisplayMusics` 原本を止めるか: 1999 は常時、-1（現在のタグ）は現在のタグが 1999 のときのみ |
| `UnlockAllMasterGuard.cs` | 表示用に強制した `IsUnlockAllMaster` 元値をキャプチャし保存時に復元 |
| `HealthBarFinder.cs` | バトル体力バーオブジェクト探索（名前候補 ＋ キャッシュ） |
| `HealthBarSearchGate.cs` | 体力バー検索中断ゲート（純粋ロジック）。バトル画面表示後 5 秒間体力バーが一度も見つからなかったプレイ（公式クイズギミック曲レジェンドモード等）は `HywStageManager` の体力バー検索を止め、シーン全体 `GameObject.Find` 反復ラグを防ぐ。一度見つかったプレイは継続検索。ロジックテスト対象。 |
| `CustomContentIds.cs` · `CustomPlaySession.cs` · `SongAudioFiles.cs` · `GameBgmSource.cs` | 仮想 uid 規則、現在曲セッション、曲フォルダ音源選択、ゲーム BGM ソース参照（名前で探さない） |
| `FrameRateSyncRules.cs` | フレーム固定値 ↔ ゲームグラフィック設定値変換規則（制限なし `-1`、`vsync_sets` "True"/"False"、ゲーム画面選択肢 60・120・240・制限なし）。ゲーム非依存、ロジックテスト対象 |
| `BgaSyncRules.cs` | シクスターゲートレガシー MOD（`sxtg2` `BGABGMSyncHook`）移植 BGA-BGM 同期規則（ハードシーク `>0.5s`、ソフト同期 `±2%`/`±5%`、ヒステリシス `0.05s`/`0.01s`、25% 未満の短い映像のみループ）。ゲーム非依存、ロジックテスト対象 |
| `CustomQuizQuestionParser.cs` | 2025 エイプリルフールクイズバトル（`84-0` 宿主）有効化判定およびカスタム問題ファイル（`questions.txt`/`quiz.txt`）パーサー（ゲーム非依存） |

### `Patches/` フォルダ・命名規則
Harmony パッチはすべて `Patches/` 配下に機能別で置きます。ログだけ残す（ゲーム動作を変えない）パッチは機能フォルダではなく `Diagnostics/` にまとめます。

| フォルダ | 入れるもの |
| --- | --- |
| `Infrastructure/` | パッチインストーラー・ヘルスチェック（全パッチが通る道） |
| `Common/` | IL2CPP ラッパー・リフレクション共用ツール |
| `Chart/` | カスタム譜面データ注入（`DBStageInfo`、実験譜面、HitPoints） |
| `Battle/` | バトル寿命周期（`StageBattleComponentPatch.cs`）および配下 `Scene/`（シーン・ボス・イベント）、`Judge/`（判定・精度・AP）、`Input/`（マウス・タッチ）、`Notes/`（ノーツアニメーション）、`Hud/`（進行バー・判定バー・キーオーバーレイ・体力）、`Result/`（リザルト画面） |
| `Media/` | カスタム BGM・BGA・メニュー試聴と曲リソース読み込み |
| `Menu/` | メニュー画面: `Home/`（メイン・アップデート案内）、`Stage/`（曲選択・準備・記録・ランキング）、`Music/`（曲セル・カバー・タイトル）、`Tags/`（仮想アルバム・タグ）、`Setting/` |
| `Save/` · `Sandbox/` · `Skin/` | セーブ汚染防止、オフラインサンドボックス、Spine カスタムスキン |
| `Diagnostics/` | 観察・ログ専用パッチと診断ツール |

パッチクラス名は 2 つの形式のみ使います。

* **対象 1 つを掛けるクラス**（クラスに `[HarmonyPatch(typeof(T), nameof(T.M))]`）: `T_M_Patch`。同じメソッドを別クラスも掛けたり役割が名前から表れない場合は `T_M_役割_Patch`（例: `GameTouchPlay_TouchResult_JudgmentBar_Patch`、`PnlStage_RefreshDiffUI_HiddenGuide_Patch`）。
* **複数対象をメソッドごとに掛ける機能束**（メソッドに `[HarmonyPatch]`）: `機能Patches`（例: `MouseTouchBridgePatches`、`OfflineNetworkSandboxPatches`、`CustomTagPatches`）。

機能ロジックを収めたクラス（例: `KeysoundProbe`、`HiddenUnlockGuide`）にはパッチ属性を直接付けず、上記規則のパッチクラスがそのメソッドを呼びます。属性は `HarmonyLib.` 接頭辞なしで `[HarmonyPatch]` と書き、全ファイルを `namespace muse_dash_test` 内に置きます。（ただし既存 `Diagnostics/`・一部レガシーパッチファイルの下位互換例外として `OffsetHookPatches.cs`、`DiscordManagerDebugPatches.cs`、`PnlVictoryLoggingPatch.cs`、`PnlRankLoggingPatch.cs`、`PnlMenuDebugPatch.cs`、`MouseTouchBridgePatches.cs`、`PnlInputMobilePatch.cs` などは既存名前空間・役割配置を現行通り維持します。）

### `Patches/Infrastructure/` · `Patches/Common/`
| ファイル | 役割 |
| --- | --- |
| `Infrastructure/PatchHealthCheck.Targets.cs` | ヘルスチェック対象計算（クラス・メソッド属性合成） |
| `Common/Il2CppWrapperBase.cs` | IL2CPP オブジェクトをリフレクションで包むラッパーベース（メンバーキャッシュ） |
| `Common/AlbumsInfoWrapper.cs` · `Common/MusicInfoWrapper.cs` | `DBConfigAlbums.AlbumsInfo` および `MusicInfo` ラッパー（`listIndex`・難易度・マスクアクセス） |

### `Patches/Chart/`
| ファイル | 役割 |
| --- | --- |
| `DBStageInfoExperimentChart.DtTable.cs` | ノーツ dt を推奨表と照合・補正（`dt를 권장 표로 고치기`） |
| `ExperimentHitPointInstaller.cs` · `ExperimentHitPointInstaller.Candidates.cs` | 実験譜面で欠ける HitPoints プレハブ設置と候補探索 |

### `Patches/Battle/`
| ファイル | 役割 |
| --- | --- |
| `Scene/BossPatch.DynamicSwap.cs` | ボス動的スワップとオフになったボスオブジェクト再有効化 |
| `Scene/SleepyZzzTintPatch.cs` | 夢遊少女リン強制オートプレイを解除したプレイでキャラクタープレハブ子 `ParSleepySkill`（zzz）パーティクル開始色を赤色に（`SleepyZzzTint`、印は `SkillManager.Apply` で初期化、着色は `SkinInjectPatches` の既存 `SpineActionController.Init`/`OnControllerStart` Postfix に相乗り） |
| `Scene/FoolQuizPatch.cs` | `FoolQaActManager.IsSelectFoolQaActSong` 拡張（仮想 `84-0` 宿主）、`BattleQuestionData.InitData` カスタム問題注入および公式クイズ／自動打撃ギミック譜面 `config.txt` バイパス状態（`ChartGimmickOverrideState`） |
| `Scene/ChristmasFestivalPatch.cs` | クリスマス演出強制（曲 `info.txt`・`ForceChristmas`） |
| `Scene/NoteIdentityGuardPatch.cs` | シーン背景スワップ中のノーツ無変形保護（`StageBattleComponent`・`GameMusicScene` の `IsIgnoreCurrentNoteChecking`） |
| `Scene/GameMusicSceneInitPatch.cs` | カスタム曲 `InitTimer` 総時間拡張と `InitSceneEvents` 診断 |
| `Scene/GameMusicScenePatch.cs` · `GameMusicScenePreLoadEnemyPatch.cs` · `GameMusicSceneRunPatch.cs` | シーンロード・ノーツプール・シーンスロット観察（診断） |
| `Scene/SceneFlowPatch.cs` | `SceneChangeController.ChangeScene`/`ChangeNote` フロー観察ログ |
| `Scene/SceneDiagnosticLogger.cs` · `ScenePatchHelpers.cs` | シーン診断ログ束、シーンパッチ共用ヘルパー |
| `Judge/AllPerfectSound.cs` | AP 時フルコンボ効果音ミュート（`AudioSource.PlayOneShot` グローバルフック、クリップ別判定キャッシュ） |
| `Judge/AccuracyCalculator.cs` | 精度計算エントリーポイント（`AccuracyMath` 呼び出し） |
| `Notes/NoteAnimationSyncPatch.cs` | 遅くスポーンした Spine ノーツの飛行アニメーション時刻補正（`PlayByKey("in")`） |
| `Hud/InputOverlay.Colors.cs` · `InputOverlay.ConfigFile.cs` · `InputOverlay.Config.cs` · `InputOverlay.Patches.cs` · `InputOverlay.Render.cs` | キーオーバーレイ色テクスチャ、`config.txt` 書き込み・標準化、読み込み・ホットリロード、入力フック、描画 |
| `Result/VictoryBannerPatch.cs` | リザルト画面 ALL PERFECT ゴールドバナー注入（`PnlVictory2dManager.OnShowVictory`）とリザルト画面フローガード |
| `Result/AgingCurveSession.cs` · `AgingCurveOverlay.cs` · `AgingCurvePatches.cs` | エイジングカーブ診断お遊びモードの打撃標本収集、リザルト画面診断書カード描画、`TouchResult`/`PnlVictory` フック |

### `Patches/Media/`
| ファイル | 役割 |
| --- | --- |
| `AudioManager_PlayBgm_Patch.cs` | 曲選択・準備画面でゲームがカスタムメニュー BGM を止めたり変えたりできないよう防御 |
| `AudioSource_SetClip_Patch.cs` | ゲーム BGM ソースの `clip` 代入監視・遮断、曲選択コンテキスト判定 |
| `BattleStartSyncPatch.cs` | カスタム BGM/BGA 注入をレディ・ゴー後へ、再生を `FixedOffset` 時点へ |
| `HwaBattleMediaController.Video.cs` | BGA 映像クアッド・`VideoPlayer` 準備（共有マテリアル） |
| `HwaMenuBgmController.SourceAndMemory.cs` | メニュー試聴ソース探索と押し出されたストリーミングクリップの猶予解放 |
| `HwaManifest.cs` · `HwaManifestLoader.cs` | 曲 `info.txt` モデルとパーサー |
| `HwaResourceManager.Bms.cs` · `HwaResourceManager.Watcher.cs` | 譜面ロード、BMS ファイルリアルタイム監視（デバウンス・再試行・監視エラー時全体再ロード） |
| `HwaSyncManager.cs` | バトル中の進行バー毎フレーム同期（スライダーキャッシュ: Unity 生存検査 ＋ 1 秒再検証、未探索時 0.5 秒再試行クールダウン）と BGA 映像ドリフト速度微調整・シーク |

### `Patches/Menu/`
| ファイル | 役割 |
| --- | --- |
| `Home/PnlMenuBgmStopPatch.cs` | メインメニューへ戻ったらカスタムメニュー BGM 停止 |
| `Home/DisableUpdateNoticePatch.cs` | バージョン点検・アップデート案内ウィンドウ遮断（MOD フリーパス、HANDOVER_NOTES.md 参照） |
| `Setting/FrameRateLockPatches.cs` | 垂直同期・目標フレーム固定（既定 垂直同期オン・120fps、`EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`）。ゲームが値を変える `GraphicSettings.SetFps`（起動・グラフィック設定）と `FrameRateLimiter.Start`（60fps 上限）の後、およびシーンロードごとに再設定 |
| `Setting/FrameRateGameSync.cs` | フレーム固定設定とゲームグラフィック設定画面同期（v0.18.0）。起動時 `MainManager.InitGraphic` Prefix で MOD 値を `DataHelper.fps`・`vsync_sets` へ書き込み、`GraphicSettingSelect.OnFpsChange`・`PnlGraphicSetting.OnFpsChanged`/`OnVSyncSettingChanged` 後にゲーム値を `MelonPreferences.cfg` へ保存・適用 |
| `Stage/HiddenUnlockGuide.cs` · `HiddenUnlockGuide.Placement.cs` | 隠し解禁条件 1 行表示と配置（マスク・キャンバス順、CHECKLIST 1 節） |
| `Stage/PnlPreparationPatch.cs` · `PnlRecordPatch.cs` · `PnlStagePatch.cs` | 曲準備（`OnEnable`・ベスト記録ダウンロード）・記録（`RefreshRecord`）・曲選択画面フック |
| `Stage/PnlStagePatchHelper.cs` · `PnlStagePatchHelper.TextDebug.cs` | 曲選択画面タグタイトル・検索・診断ヘルパーと現在曲 UID 直接取得（セッション値が空のときのみ） |
| `Stage/RankCellTop10Patch.cs` | ランキング 11 位以下セル非表示（Top 10 表示） |
| `Music/MusicStageCellPatch.cs` · `CoverImageManager.cs` | 曲ディスクセルカバーを曲フォルダ `cover.png` へ差し替え、カバーキャッシュ |
| `Music/MusicButtonAreaTitlePatch.cs` · `PnlMusicOverride.cs` | 曲タイトル・アーティスト・デザイナーテキスト上書き |
| `Music/PnlMusicTagPatch.cs` | 曲タグ一覧（`PnlMusicTag.RefreshScrollViewItem`）更新フック |
| `Music/PnlMusicDiagnostics.AudioClip.cs` · `PnlMusicDiagnostics.Extraction.cs` | 試聴クリップ診断と現在曲抽出 |
| `Tags/CustomTagPatches.cs` · `Tags/CustomTagPatches.Localization.cs` | カスタムタグ登録進入・`RefreshStageDisplayMusics` 保護フックと仮想曲 `MusicInfo.GetLocal` タイトル・作曲家返答 |
| `Tags/SelectedSongLocalizationScope.cs` | タイトル検索判定に使う「描画中の曲」スコープ |
| `Tags/Support/CustomTagRegistrySupport.cs` · `Tags/Support/CustomTagRegistryDebug.cs` | 仮想アルバム・仮想曲複製・注入ヘルパーと複製した `MusicExInfo` フィールド列挙（Verbose 専用） |

### `Patches/Save/` · `Patches/Sandbox/`
| ファイル | 役割 |
| --- | --- |
| `Save/SaveSelectionGuard.cs` | `DataManager.Save` 前後でセーブ「最後の選択」をバニラ値に変えて戻す |
| `Sandbox/OfflineCustomSandbox.cs` | `OFFLINE_SANDBOX.txt` でオフラインサンドボックス（DLC 許可・購入時刻・検証バイパス）オン/オフ |
| `Sandbox/OfflineNetworkSandboxPatches.cs` | サンドボックス中の外部サーバーリクエスト（`Private_SendRequest`・`WebUtils.SendToUrl`・`ThinkingDataAnalyticsManager.InitSDK`・`GameAccountSystem.StartWebSocket` 遮断）・ローカルランキング・オフライン紫色エラーポップアップ（`ShowText.ShowInfo*`）を根本遮断（Steam 初期化は Goldberg Emulator 前提） |

### `Patches/Diagnostics/` — 観察・ログ専用
| ファイル | 役割 |
| --- | --- |
| `OffsetHookPatches.cs` | カスタム曲オフセット・ディレイ注入 |
| `GlobalOffsetDiagnostics.cs` | グローバルオフセット値をシーン遷移時に一度記録（Verbose） |
| `HwaChartDiagnostics.cs` | WAV マッピングサンプル・ボススワップ候補（Verbose 専用） |
| `BattleHitchProbe.cs` | バトル中の 50ms 超フレーム引っかかり数・最大値・曲時刻とそのフレームの .NET/ゲーム（Il2Cpp）GC 同伴有無をプレイ終了時に 1 行要約（引っかかりなければ無出力、動作不変） |
| `KeysoundProbe.cs` · `KeysoundProbe.Report.cs` | キー音漏れ観察計測、F8 ダンプ・バトル要約（動作不変） |
| `CollabEndTimeDumpPatches.cs` | コラボ DLC 終了日診断ダンプ（Verbose） |
| `DiscordManagerDebugPatches.cs` | ゲーム DiscordManager 状態更新横取り、ホーム復帰時 "In Menu" |
| `PnlVictoryLoggingPatch.cs` | リザルト画面寿命周期観察ログ |
| `PnlMenuDebugPatch.cs` | メインメニュー進入時の BGM 状態追跡（Verbose のときのみフック） |
| `PnlRankLoggingPatch.cs` | ランキングパネル呼び出し観察（Verbose のときのみフック） |
| `QuizDiagnosticsPatches.cs` · `QuizDiagnosticsPatches.Formatting.cs` | 84-0 クイズ・ハテナバトル（`FoolQaActManager`・`BattleQuestion`・`FoolHandler`）メソッド呼び出し診断ログとフォーマットヘルパー。フックは常時設置（対象すべて non-virtual）、ギミック譜面（クイズ・ハテナ・自動打撃、`ChartGimmickOverrideState.EvaluateForBattle` 判別）でのみ `GimmickDiagLog` を経て Info に残す。`EnableQuizDiagnostics` をオンにすれば全曲で残す。 |
| `GimmickDiagLog.cs` | `GimmickDiagGate` を `ModLogger` へ繋ぐ出口。`ChartGimmickOverrideState` が判別結果（`Decide`）とプレイ終了（`OnBattleEnded`）を通知し、ギミック譜面なら `[GimmickDiag] 기믹 차트(…) — 기믹 메서드 호출 로그를 자동으로 기록합니다` 1 行を残す。`DBSkill_SetAutoPlay_Patch` もここへ自動打撃ギミックの `SetAutoPlay` 呼び出しを記録する。 |

### `Patches/Skin/` · その他
| ファイル | 役割 |
| --- | --- |
| `CustomSkinInjector.cs` · `CustomSkinInjector.Lifecycle.cs` | スキンセットフォルダ解釈、元マテリアルをコピーしたランタイムアトラス・`SkeletonDataAsset` 生成・キャッシュ（シェーダー破損時自動再ビルド）およびリソース解放 |
| `NoteSkinInjector.cs` · `NoteSkinRules.cs` | クリスマス曲ノーツスキン注入とその規則（倍率・名前）。ファイルが変わって差し替えられた古いアセットはプーリングノーツが使用中の可能性があるためシーン切り替え（`ResetSceneCache`）時に解放 |
| `SkinFolderRules.cs` | スキン種類別フォルダ規則・キャラクター役割（`main`/`ghost`）・キャッシュキー・破損シェーダー判別（`IsBrokenShaderName`） |
| `SkinInjectPatches.cs` | `SpineActionController.Init`/`OnControllerStart` Postfix キャラクター・ノーツスキン注入（`InjectHelper`） |
| `SpineActionContract.cs` · `SkinNameProbePatch.cs` | プレハブアクション契約書ダンプ、スキン名診断（Verbose） |
| `Properties/AssemblyInfo.cs` | アセンブリバージョン（`ModInfo.AssemblyVersion`） |
