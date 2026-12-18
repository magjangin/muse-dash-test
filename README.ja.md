[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> この文書は韓国語 README の翻訳です。

# muse-dash-custom-chart 🎵

> **Muse Dash をネイティブフック（Native Detour）なしで、マネージドな Harmony レイヤーだけで扱い、リアルタイムのカスタム譜面とボス演出を実装した初めての MOD です。（初回リリース版）**
>
> 「初めて」とは、**この高レベル（managed）なアプローチで実装したのが初めて**という意味です。カスタム譜面 MOD そのものの先後を主張するものではありません。

---

## 🌟 Key Features (主な特徴)

* **No Native Hook (ネイティブフック不要)**
  * 従来の難しいメモリパッチやネイティブフックの方式の代わりに、ゲームのランタイム中にメモリ上に生成された `DBStageInfo` の `MusicData` リスト（`musicList`）を **In-place（メモリ内でのその場修正）** 方式で安全に再構成し、完全かつ安定したカスタム譜面の読み込みを実現します。

* **Dynamic Boss Swap & Rescue (リアルタイムのボス差し替えと復活)**
  * ランタイムのボス初期化（`Boss.InitBossObject`）を制御します。
  * ボスアクション中の `out` 処理によって Unity の Game Object が強制的に非アクティブ化（`SetActive(false)`）されて生じる退場状態を自動で検出・克服し、任意のタイミングでまったく別のボスプレハブにリアルタイムで差し替えて強制的にアクティブ化する（`swap:[보스명]:[씬번호]`、ボス名とシーン番号を指定）高難度のギミックを提供します。

* **Custom Tag & LocalALBUMInfo Resolution (カスタムタグとローカライズ元 DB 参照の統合) [v0.9.3]** ✅
  * `MusicInfo.GetLocal(int language)` と `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(int index)` のフックを連携させ、ゲームエンジン本来のローカライズ DB を参照する際にカスタム楽曲のタイトルとアーティスト名を返すよう拡張しました。
  * これにより、言語パックの参照経路が元の曲名に戻してしまうのを防ぎ、UI 上部の楽曲タイトルとアーティスト名が正しく描画されるようになりました。（→ [CAST_AND_CUSTOM_TAG_GUIDE.md](docs-ja/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)）
  * `MusicInfoWrapper` に `music` フィールドのラッパープロパティを追加しました。音源のアセットキー（`music`）は上書きせず、元の値をそのまま使います。表示タイトルはアセットキーではなく、マスク描画の経路で差し替えます（チェックリスト §1 参照）。

* **UI Metadata Manipulation (楽曲メタデータのリアルタイム操作)**
  * リフレクションと Unity コンポーネントの深い探索を組み合わせ、楽曲選択画面とプレイ準備画面の複雑な UI 構造の下に隠れたテキストコンポーネントまで見つけ出し、楽曲タイトル、アーティスト、レベルデザイナー情報（ラベルと名前）をランタイムで任意のテキストにリアルタイムで上書きします。

* **Custom Tag Injection (カスタムタグの動的注入)** ✅
  * `MusicTagManager.InitAlbumTagInfo` の Postfix パッチにより、ゲーム起動時にグローバル DB へカスタムアルバムタグのカテゴリを動的に注入します。
  * カスタムタグの下に任意の楽曲リスト（`music_list`）をバインドし、`m_AlbumTagsSort` のソートリストへ安全に挿入するまでの全工程を検証済みです。
  * `MusicTagManager.InitDatas` の Postfix パッチで、1000 個のアルバムを走査するボトルネック（`m_MaxAlbumUid` 超過）によるメニューのラグと、実験アルバムの楽曲が表示されないバグを防ぐパフォーマンス最適化を適用しています。

* **ALL PERFECT! Banner Customization (オールパーフェクト専用バナーのカスタマイズ)** ✅
  * 楽曲クリア時にプレイヤーの判定（Great 0、Miss 0、Cool 0、Full Combo、実際の精度 100%）をリアルタイムで検出し、従来の FULL COMBO バナーの代わりに、輝くゴールドの **"ALL PERFECT !"** カスタムテキストバナーに動的に差し替えます。
  * インゲーム HUD のスコアコンポーネント（`ChangeScoreValue`）から、Muse Dash のメインフォントである `LuckiestGuy-Regular` などの **プレミアムなシグネチャーフォントをリアルタイムで抽出・キャッシュ**してリザルト画面に完全に連動させ、立体的な 3D シャドウと黒いアウトライン（`Outline`）効果までそのまま再現して、インゲームのアイデンティティを保っています。

* **ModConfig Feature Toggle System (機能ごとのオン/オフ制御システム) [v0.9.3]** ✅
  * `UserData/MelonPreferences.cfg` ファイルの `[muse-dash-custom-chart-features]` カテゴリで、16 種類の個別機能（カスタム譜面、カスタムタグ、隠し譜面の解禁条件表示、入力オーバーレイ、判定バー、Discord RPC、HP バー、AP パッチ、AP 効果音、オートプレイ、強制オールパーフェクト、バトルメディア、Spine スキン、モバイルタッチ、エイジングカーブ診断、クイズ診断ログ）を自由に有効化/無効化でき、`EnableVerboseLog`/`ForceChristmas`/`LogLevel` とフレームレート固定（`EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`、既定は垂直同期・120fps）も設定できます。

* ~~**Real-Time FavGirl Swapper (インゲーム/準備画面でのリアルタイムキャラクター & スキン差し替え)**~~ 🗑️ **削除済み**
  * スキル用キャラクターと見た目用キャラクターを別々に選べるこの機能が **2026 年 9 月 25 日のアップデートでバニラ（ゲーム本編）に正式搭載されたため、MOD で行う必要がなくなりました。**
  * `P` / `O` ホットキー、`skins/skins.txt`、`EnableRealTimeSwap` 設定もすべて一緒に削除されました。古い設定が残っていても無視されます（下記の Configuration の節を参照）。

* **In-Game Input Overlay & Judgment Bar (キー入力オーバーレイ & 判定タイムラインの可視化)** ✅
  * インゲームのプレイ中、リアルタイムのキーボード入力状況を直感的な HUD オーバーレイで表示し、画面下部に判定タイムライン（`JudgmentBar`）をグラフィカルに可視化します。

* **Spine Custom Skin Injection (Spine カスタムスキンの注入)** ✅
  * Spine アニメーションキャラクターのテクスチャとアトラスアセットを、ランタイムでカスタムアセットとして注入・バインドします。

* **AutoPlay & Force Perfect (オートプレイとオールパーフェクトのパラメーターモード)** ✅
  * インゲームの譜面自動演奏機能と、判定パラメーターの操作による All-Perfect 誘導機能を選択的に有効化できます。

* **Offline Sandbox Toggle (オフラインサンドボックスのフラグ切り替え) [NEW]** ✅
  * `save custom key/OFFLINE_SANDBOX.txt` フラグファイルの設定値（`오프라인_샌드박스=활성화/비활성화`、「オフライン_サンドボックス=有効/無効」）に応じて、オフラインサンドボックスパッチ（全 DLC のロック解除と検証のバイパス、公式サーバーへのリクエストのブロック）をオン/オフします。既定値は **無効** です。このファイルは起動時に一度だけ読み込まれるため、変更後はゲームを再起動する必要があります。使用前に[アカウントに関する注意](#-アカウントオンライン利用時の注意)と[サンドボックスガイド](docs-ja/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md)をお読みください。

* **Menu & Prep BGM Hot-Swapping (楽曲選択/準備画面 BGM のリアルタイムホットスワップ) [NEW]** ✅
  * 仮想/カスタム楽曲（`1999-*`）を選択したとき、またはプレイ準備画面（`PnlPreparation`）に入ったとき、現在のシーンで再生中の BGM/デモ用 `AudioSource` をリアルタイムに探索し、楽曲フォルダの OGG ファイル（バトル BGM と同じ選択ルール、`SongAudioFiles`）でオーディオクリップを非同期にホットスワップ（Hot-swap）します。
* **Mobile Touch Mode & Mouse Bridge (モバイルタッチ設定の復元とマウス/タッチブリッジ) [NEW]** ✅
  * PC の Steam ビルド内に眠っていたモバイル専用の入力設定画面（`PnlInputMobile`）を完全に復元し、左右/上下分割モード、反転、オートフィーバーのオプションをリアルタイムで制御します。
  * インゲームのバトルで、マウスの左/右クリックとタッチスクリーン入力を空中/地上の打撃とジャンプ滞空（ロングノーツのホールド）にリアルタイムで変換して注入し、PC の既定キーマッピングとの干渉を根本から遮断する相互排他的なフィルタリングを適用しています。
  * **タッチスクリーン 10 点マルチタッチ対応**: ROG Ally、Steam Deck、Surface などで、2 本の指による空中/地上の同時入力が可能です。レガシーの `UnityEngine.Input` が Windows スタンドアロンでタッチを読み取れない問題を新しい Input System への切り替えで解決し、Windows のマウス昇格による二重判定もブロックします。（→ [MOBILE_TOUCH_AND_INPUT_GUIDE.md](docs-ja/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)）
* **Hidden Unlock Guide (楽曲選択画面での隠し譜面の解禁条件表示) [NEW]** ✅
  * 楽曲選択画面で隠し譜面のある楽曲を選ぶと、上部のタブ行（「基本パッケージ Q / 楽曲パック E」）のすぐ下に解禁条件を 1 行で表示します。例: `히든 해금: Master 버튼 여러 번 연타`（「隠し譜面の解禁: Master ボタンを何度も連打」）
  * ゲームに含まれている解禁方式のデータ（`hideMusic`、6.7.0 時点で 119 曲）だけを使います。正確な回数や「特殊条件」の内容はデータにないため表示しません。公式のヒント文（なぞなぞ形式）は使いません。
  * タブ行が見つからない場合（ゲームのアップデートなど）は、代わりにアーティスト名の下に表示します。どちらの位置もインゲームで確認済みです（6.7.0）。
  * オン/オフの切り替え: `save custom key/config.txt` の `히든해금표시=true/false`（隠し譜面解禁表示）。保存すると約 1 秒以内に、楽曲を選び直さなくても反映されます。（`MelonPreferences.cfg` の `EnableHiddenGuide` も有効になっている必要があります）
* **UMPC Hardware Auto-Detection & Lag Optimization (UMPC の自動検出とログレベルによるラグ最適化) [v0.10.0]** ✅
  * ASUS ROG Ally、Valve Steam Deck、Lenovo Legion Go、AYANEO、GPD などのハンドヘルド機器や、バッテリー駆動/内蔵 APU 環境を起動時に自動検出します（`DeviceDetector`）。
  * UMPC 環境では、コンソール出力やファイル I/O の負荷による瞬間的なフレーム落ち（スタッタリング）を防ぐため、既定のログレベルを `Error` まで大きく下げます。MOD のすべてのログは `ModLogger` を単一の窓口として通過し、レベルに満たない出力は呼び出し側ですぐに遮断されます。
  * `MelonPreferences.cfg` の `LogLevel` 設定（`Auto`、`Silent`、`Error`、`Warning`、`Info`、`Verbose`）で、ユーザーごとのカスタム制御に対応しています。（→ [LOGGING_AND_TROUBLESHOOTING.md](docs-ja/guides/LOGGING_AND_TROUBLESHOOTING.md)）

* **Per-Difficulty BMS Charts (難易度ごとの独立した BMS 譜面に対応) [v0.12.0]** ✅
  * `info.txt` に `난이도1 bms: easy.bms`、`난이도2 bms: hard.bms` のように難易度ごとの譜面を指定でき（`난이도` は「難易度」）、ベストスコアと判定データも難易度ごとの譜面ハッシュ（フィンガープリント）を基準に独立して分けて保存されます。
  * ホスト楽曲にない難易度（例: Master のない楽曲で Master を選択）で開始した場合も、NRE クラッシュを起こさずに譜面の枠を安全に自動で代替します。（→ [CUSTOM_CHART_GUIDE.md](docs-ja/guides/CUSTOM_CHART_GUIDE.md)）

* **Game Update Resilience & JIT Boundary Isolation (ゲームアップデートへの耐性と JIT 境界の分離) [v0.12.1]** ✅
  * すべてのパッチ対象をコンパイル時に検証される `nameof(...)` へ全面的に切り替え、ゲームビルドの更新時のタイプミスやシグネチャの変更をビルド時に検出します。
  * **複数パッチの部分適用**: パッチクラス内の一部の対象がゲームアップデートで消えても、残った正常な対象だけを個別に適用（`ApplySurvivingMethodPatches`）し、MOD 全体が無効化されるのを防ぎます（動的ターゲット対応）。
  * **進行バーのセッターメソッドの動的フォールバック**: コンパイラ生成のセッターメソッド（`_MusicProgressInit_b__*`）の番号変更に対応する、2 段階の動的リフレクション探索フックを搭載しました。
  * **JIT 境界の分離（NoInlining）**: Il2Cpp と外部 SDK の呼び出し部を `NoInlining` で切り離し、欠落があっても JIT クラッシュを起こさず上位の例外処理が働くように分離しました。

* **Native Resource Lifecycle Management (長時間プレイでのネイティブリソースリーク防止) [v0.12.1]** ✅
  * 動画 BGA のクアッドオブジェクト（`VideoBackgroundQuad`）、カバー画像の LRU キャッシュ、Spine スケルトンアセット、リタイアしたオーディオクリップの完全な Destroy ライフサイクルを確立し、3 時間以上の長時間プレイでもネイティブメモリのリークを根本から防いでいます。

* **バトル開始・進行バー・BGA の同期 [v0.14.2 ~ v0.15.2]** ✅
  * カスタム BGM はレディ・ゴーの直後に注入し、ゲームが音楽を開始する瞬間（`FixedOffset`）に再生するため、開始時に音がずれることはありません。
  * 進行バーはゲームと同じクロック（ゲームクロック ÷ カスタム音源の長さ）で毎フレーム描画し、楽曲が終わる瞬間にぴったり満タンになります。勝利バナーの際に楽曲の末尾を途切れさせません。
  * BGA 動画は BGM の位置から開始し、再生速度をわずかに調整して誤差を平均 5～6ms に保ちます（0.5 秒以上ずれたときだけシーク）。

* **バニラ復帰の保護（`SaveSelectionGuard`）[v0.15.1]** ✅
  * セーブデータの「最後の選択」がカスタムタグ・アルバム・楽曲の場合は、保存時にだけバニラの値に置き換えるため、MOD を外したゲームが楽曲選択画面で止まりません。

* **カスタムタグのオフ（`EnableCustomTag`）[v0.16.0]** ✅
  * `MelonPreferences.cfg` の `EnableCustomTag=false` のときは、楽曲選択画面の「実験モード」タグ・仮想アルバム・楽曲を作成しません（反映にはゲームの再起動が必要）。

* **監査 6～36 回目、オフラインエラーポップアップのブロック・夢遊少女リンのオートプレイ解除・公式ギミック譜面の `config.txt` バイパス [v0.16.1 ~ v0.17.25]** ✅
  * 公式楽曲のハテナ/クイズ（`84-0`・`001101`・`001102`）・自動打撃（`000501`・`000502`）ギミック譜面では、`config.txt` のプレイ補助設定（オートプレイ・強制パーフェクト・フィーバーチャージ禁止）をバイパスして公式ギミックが本来どおりに動作するようにし（`ChartGimmickOverrideState`、カスタム楽曲はフォルダのロジックを維持）、オフラインサンドボックスの紫色のエラーポップアップの根本的なブロック（`ShowText.ShowInfo*`）と、`오토플레이=false` のときに夢遊少女リンの開始時に強制されるオートプレイの解除（`DBSkill.SetAutoPlay`）を反映しました。
  * 36 回目の全数監査で、ノーツスキンの `DontUnloadUnusedAsset` による VRAM リークの経路、公式ギミック譜面での強制パーフェクト/夢遊少女リン/エイジングカーブの相互作用バグ、`NoInlining` による JIT 分離 10 か所、未プレイ楽曲の記録フィンガープリント計算のボトルネック、Verbose 無効時の `FindObjectsOfTypeAll`・文字列組み立てのコスト、ツール/ドキュメントの整合性をまとめて補強しました。
  * `HwaSyncManager`・`BossPatch`・`GameMusicScenePreLoadEnemyPatch` の `NoInlining` 分離の拡大、`OffsetHookPatches`・`NoteAnimationSyncPatch`・`PnlMusicOverride` の null ガード、`PnlStagePatch` の機能ゲートの整理、`DiscordPresenceManager`・`MouseTouchBridgePatches`・診断パッチの Verbose/早期リターン最適化、そして `release.ps1`・`check-code-reference.ps1`・`build.bat`・`scripts/*` の堅牢化と全ドキュメントの整合性の同期を完了しました。
  * ALL PERFECT 判定に `Cool 0` と実際の精度 100% の検証を追加して `NoInlining` で分離し、`ForcePerfect` を途中で解除したときの事前判定テーブル（`m_TimeNodeOrders`）の元データの復元、`JudgmentBar` でのスキル/エルフィンによる自動打撃の除外とキー入力時刻（`gTouch.tickTime`）の反映、`MouseTouchBridgePatches` の単押しレーン判定・バトル突入時のメニュー BGM の即時リタイア・`DLCVerify` の Postfix・進行バー未検出時の 0.5 秒クールダウンを適用しました。
  * 日本語 Shift-JIS の BMS・`info.txt` が CP949 拡張ハングルとして文字化けしていたエンコーディングの衝突を文字種のスコアリングで解決し（`TextFileDecoder`）、レディ・ゴー演出を省略する設定でも `PnlReadyToggle.OnStageStart` の補助フックと精密な遅延シークでカスタム BGM/BGA の同期を保証します。UMPC のマルチタッチのスロットコントロールのキャッシュ（毎秒約 2,600 回の IL2CPP ラッパー割り当てを除去）と、勝利画面での HP バー探索のブロックにより、フレーム落ちの要因を取り除きました。
  * ALL PERFECT 判定（勝利バナー・フルコンボ効果音のミュート・記録バッジ）を 1 か所に集約し、ゲームのアップデートで判定数を読み取れなくなった場合でも AP と誤判定しません。バトル中にノーツスキンのファイルを変更しても画面上のノーツが崩れず（古いスキンはシーン切り替え時に解放）、バトル進行バー更新の毎フレームの割り当てをなくし、進行バーが無効のときも BGA 動画が独立して再生されます。
  * 楽曲選択画面に入った直後に ALL タグのリストが 0 曲で空になるバグ（`RefreshStageDisplayMusics(-1)` の誤ブロック）を修正しました（`TagRefreshRules`）。
  * BGA-BGM の同期精度を強化し（1ms の開始シーク、15ms のデッドバンド・ゲイン 1.2、一時停止からの復帰時の `playbackSpeed=1f` の復元と 0.5 秒のクールダウン）、バトルのストリーミング BGM にも 3 秒のリタイア猶予・遅延スイープを適用し、メニュー BGM の `UnityWebRequest` の停止処理の整理と、Spine スキン配下のネイティブリソース（`Material`/`Texture2D`/`SpineAtlasAsset`/`TextAsset`）の完全な解放によって、長時間プレイでのクラッシュと VRAM リークを防ぎました。
  * バトル中に BMS を修正すると既存のベストスコアが上書きされていたフィンガープリント不一致のバグ、`config.txt` のパース失敗時に既定値で上書きされる危険、ゴーストノーツの `GameRestart` でアルファ値が復元されない問題、Verbose モードでのアイテムノーツの `effect == null` による NRE などを修正し、`SteamApps.GetEarliestPurchaseUnixTime` のサンドボックスフック・`AlbumsInfo`/`MusicInfo` の `m_MaskValue` ディクショナリの分離・BGA への直接プッシュ・ゴーストアルファのポインタキャッシュ・Base36 の `#BPM0G~ZZ`、およびドキュメントのリンク/テストの検証を補強しました。
  * パッチクラスの一部が失敗した場合に静的・動的ターゲットの両方でメソッドごとに部分復旧し、`Prepare()` による事前判定と、無効化された機能・オフラインサンドボックス・診断専用のフックの未インストール、`NoInlining` による JIT 境界の分離、明示的なパラメーターシグネチャによって、ゲームとローダーのアップデートへの耐性を強化しました（MelonLoader 0.7.3 のバージョン警告を含む）。
  * 譜面を差し替えるときに古い記録を `record/archive/` に譜面フィンガープリントごとに自動で保管・復元し（`RecordArchive`、アトミックな共有コピー）、BMS・`info.txt`・`OFFLINE_SANDBOX.txt` を BOM → UTF-8 → CP949 → Shift-JIS の順に判別して読み込み（`TextFileDecoder`）、すべてのランタイムのファイル読み込みを `FileShare.ReadWrite | FileShare.Delete` の共有モードに統一しました。
  * 譜面の注入・ダブル判定・ソート・シーンのプリロード・OnGUI のオーバーレイ/判定バー・HP バーのスタイラー・タッチ入力・オフセット・スキン注入のホットパスから不要な文字列・ボックス化・IL2CPP マーシャリングの割り当てを取り除き、`tools/release.ps1`（PowerShell 5.1 の stderr 分離を含む）と `tools/check-code-reference.ps1` でリリースとドキュメントの整合性を自動検証します。

---
## ✅ Verified Results (検証済みの実験結果)

最新の実行ログ（`Latest.log`）をもとに、以下の項目が正常に動作することを確認しました。

| 機能 | 状態 |
|---|---|
| カスタムタグ（タグインデックス `1999`、アルバム `1999-0`）の動的注入 | ✅ 完了 |
| カスタムタグへの楽曲のバインド | ✅ 完了 |
| `m_MaxAlbumUid` のパフォーマンス最適化パッチ | ✅ 完了 |
| **`MusicInfo.GetLocal` & `DBConfigLocalALBUM` のローカライズフック（`LocalALBUMInfo` を返す）** | ✅ 完了 (v0.9.3) |
| **実験アルバム（カスタムタグ）選択時に楽曲リストが表示されないバグの修正と動的タグ注入** | ✅ 完了 (v0.9.3) |
| 楽曲タイトルのリアルタイム書き換え（`PnlStage`） | ✅ 完了 |
| アーティスト名のリアルタイム書き換え（`PnlStage`） | ✅ 完了 |
| 準備画面テキストの補強書き換え（`PnlPreparation`） | ✅ 完了 |
| `MusicInfo` プロパティの書き込み可否のリフレクションスキャン | ✅ 完了 |
| UID 単独の書き換えの限界の確認と正式登録の方針整理 | ✅ 完了 |
| ネイティブフックなしのインメモリ譜面再構成 | ✅ 完了 |
| **ALL PERFECT! バナーの動的差し替えとフォント/アウトラインの適用** | ✅ 完了 |
| **ModConfig による機能ごとのトグル制御（`MelonPreferences.cfg`）** | ✅ 完了 (v0.9.3) |
| **インゲームのキー入力オーバーレイ（`InputOverlay`）& 判定バー（`JudgmentBar`）の表示** | ✅ 完了 |
| ~~`P`/`O` ホットキーによるリアルタイムのキャラクター/スキンのホットスワップ（`RealTimeSwapper`）~~ | 🗑️ 削除（2026-09-25 にバニラへ正式導入） |
| **Spine カスタムスキンのランタイムテクスチャ/アトラス注入（`Spine/`）** | ✅ 完了 |
| **オートプレイ（`AutoPlay`）と強制オールパーフェクト（`ForcePerfect`）の操作パッチ** | ✅ 完了 |
| **オフラインサンドボックスのフラグファイル制御**（起動時に 1 回読み込み） | ✅ 完了 |
| **楽曲選択画面と準備画面の BGM のリアルタイムホットスワップ（楽曲フォルダの OGG）** | ✅ 完了 |
| **ローカルの `cover.png` によるカスタム楽曲のセル/ディスクのアルバムアート注入** | ✅ 完了 |
| **仮想楽曲のプレイ記録（精度・スコア・最大コンボ・フルコンボ）のローカル JSON 保存と、リザルト/記録カードへの表示** | ✅ 完了 |
| **モバイル専用タッチ操作パネル（`PnlInputMobile`）の復元とマウス/タッチのバトル入力ブリッジ** | ✅ 完了（[詳細ドキュメント](docs-ja/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)） |
| **Discord Rich Presence（Discord プロフィールへの曲名/状態のリアルタイム連携）** | ✅ 完了（[詳細ドキュメント](docs-ja/guides/DISCORD_RICH_PRESENCE.md)） |
| **UMPC ハードウェアの自動検出とグローバルログレベルによるラグ最適化** | ✅ 完了（v0.10.0、[詳細ドキュメント](docs-ja/guides/LOGGING_AND_TROUBLESHOOTING.md)） |
| **難易度ごとの独立した BMS 譜面（info.txt）と難易度ごとのプレイ記録の分離** | ✅ 完了 (v0.12.0) |
| **ゲームアップデートへの耐性強化（nameof への全面移行、複数パッチの部分適用、セッターメソッドの動的フォールバック、JIT 分離）** | ✅ 完了 (v0.12.1) |
| **長時間プレイでのネイティブリソースリーク防止（BGA 動画クアッド、カバー LRU、リタイアしたクリップの安全な解放）** | ✅ 完了 (v0.12.1) |


---

## 🔮 RoadMap (今後の計画)

* **完了**: カスタムタグカテゴリの動的注入と楽曲のバインド
* **完了**: 楽曲タイトル・アーティスト・レベルデザイナーの UI のリアルタイム書き換え
* **完了**: UID 単独の書き換えが UI と `MusicInfo` の不一致を生むことの確認と、正式登録の方針のドキュメント化
* **完了**: `1999-0` のようなカスタム UID が `GetMusicInfoFromAll` の参照で注入した `MusicInfo` を返すよう、ゲームの DB ストレージに登録
* **完了**: オフラインサンドボックスのハングル名フラグファイルによる制御（起動時に適用、変更時は再起動が必要）
* **完了**: `MusicButtonCell` の楽曲セルデータの横取りに成功 ➡️ 楽曲セルへのカバー注入と、カスタムアルバムのソート/順序変更を実装
* **完了**: カスタム楽曲の選択時に外部の BMS ファイルからノーツをリアルタイムで読み込み、実際にプレイできるカスタム譜面ローダーを実装（リアルタイム監視とホットリロードに対応）
* **完了**: 楽曲選択/準備画面での仮想楽曲のカスタム BGM（.ogg）のリアルタイムホットスワップ読み込みを実装
* **完了**: ローカルの `cover.png` ファイルのデコードと UID ごとのキャッシュによる、カスタム楽曲のセル/ディスクのアルバムアートの動的注入
* **完了**: 仮想楽曲のプレイデータ（精度・スコア・最大コンボ・フルコンボ）を、バニラのセーブデータを損なうことなくローカル専用の JSON（`record/{楽曲フォルダ名}_{難易度}.json`、譜面フィンガープリントで照合）に記録し、リザルト画面・記録カード・楽曲選択画面に表示（ランク画像の表示は保留）
* **進行中**: **特殊ギミック楽曲の新規 UID/NoteType のスキャンとカスタム BMS マッピングの拡張**
  * `[OfficialSceneContext]` の未登録ノーツ検出器（`LogUnregisteredOriginalChartNotes`）により、公式ギミック楽曲の新規ノーツ UID と NoteType（>17）を分析中です。
  * **対象となる代表的なギミック楽曲:**
    - 🎵 `ペロペロ in the Universe` - 立秋 feat.ちょこ
    - 🎵 `Saishuu kichiku imouto Flandre-S`（最終鬼畜妹フランドール・S） - ビートまりお
    - 🎵 `Spider's Thread`（蜘蛛の糸） - kikuo×cosMo@Bousou-P feat.kagenui hana
    - 🎵 `喵斯摇 (feat. 春哥，渊神)`（Pero Shake） - DJ怪哥/DJ鹏哥
    - 🎵 `Ruler Of My Heart`（VIVINOS - 'Alien Stage Pt5'） - STUDIO LICO
    - 🎵 `Nyan Cat` - daniwell
    - 🎵 `Cubibibibism（きゅびびびびずむ）` - 超絶最かわてんしちゃん (Needy Streamer Overload)
  * **反映計画:** 見つかった新規の特殊ノーツ（Note Freeze、RGB Split glitch、Old TV CRT、Pixelate、Grayscale、Wave Shader、Quiz Question など）を BMS パーサーと `#WAV` マッピングテーブルに移植し、カスタム譜面でギミックノーツとして完全に使えるよう正式に反映する予定です。
* **予定**: BMS の特定チャンネルのイベントを検出し、背景ブラー、Fever トリガーの強制発動など、シネマティックなカメラ/HUD 演出を拡張
* **保留**: カスタム楽曲のセリフ（Dialog）注入 — 動作するプロトタイプまで検証しましたが、優先度の調整により本体から削除しました。フックポイント、実測したスタイル値、既知のパースの落とし穴まで [DIALOG_INJECTION.md](docs-ja/experiments/DIALOG_INJECTION.md) に保存してあります。
* **削除**: FavGirl のリアルタイムキャラクター/スキン差し替え（`P`/`O` ホットキー） — 2026 年 9 月 25 日のアップデートでバニラに正式導入され、MOD は不要になりました。最後に含まれていたコードはコミット `42440fb` で確認できます。


### DLC メタデータ整理の目的

仮想楽曲と仮想アルバムはバニラのオブジェクトを浅く複製するため、複製元の `needPurchase`、`pay_ids` のような商品識別用のメタデータまで一緒に継承されることがあります。`CleanPurchaseProperties` は **MOD が生成した仮想の複製でのみ** この継承情報を取り除き、カスタムコンテンツが元の DLC 商品として誤認されるのを防ぎます。（ゲーム 6.7.0 時点では、このようなメンバーはアルバム（`AlbumsInfo`）にしかありません。楽曲側にはないためスキップし、コードが一緒に探す `dlc` はどこにもありません。）

この処理は、元の楽曲/アルバムオブジェクト、実際の DLC の所有権、購入状態、または正規コンテンツのロックを変更するための機能ではありません。

ただし、`MemberwiseClone()` は浅いコピーなので、`m_MusicExInfo`、`m_AlbumExInfo` のような下位オブジェクトが元と同じ参照かどうかを必ず確認する必要があります。共有参照であれば、下位オブジェクトも別途複製してから識別子を整理しないと、元のメタデータの変更を確実に防ぐことはできません。

---

## 📂 Directory Structure (フォルダ構成)

```text
├── muse dash test/           # C# MOD プロジェクトフォルダ
│   ├── Bms/                  # BMS パーサー/レキサー、WAV コードの解釈、ノーツのマッチング、ボス差し替えプランナー
│   ├── Core/                 # ハードウェア検出、ログレベル制御、例外の分離、タッチの読み取り、セッション/記録ストア、ModConfig 統合設定
│   │   ├── AccuracyMath.cs   # カスタム楽曲の精度計算の純粋ロジック
│   │   ├── DeviceDetector.cs # UMPC/ハンドヘルドハードウェアの自動判別
│   │   ├── GameBgmSource.cs  # バトル・メニュー共通のゲーム BGM AudioSource の単一参照
│   │   ├── GameVersionCheck.cs # 起動時のゲームバージョン・GameAssembly.dll サイズの検証警告
│   │   ├── ModLogger.cs      # MOD ログの単一窓口 & レベルの動的制御
│   │   ├── ModConfig.cs      # MelonPreferences ベースの 16 個の個別機能と LogLevel の制御
│   │   ├── SafeAccess.cs     # 診断/防御的なプロパティ参照の共通例外ラッパー
│   │   ├── TextNormalizer.cs # 英語の短縮形の空白分割の自動正規化
│   │   └── ...
│   ├── Integration/          # Discord RPC 連携
│   │   └── DiscordPresenceManager.cs
│   ├── Patches/              # Harmony ランタイムパッチ（機能別フォルダ、規則: docs/architecture/CODE_REFERENCE.md 第 12 節）
│   │   ├── Infrastructure/   # パッチインストーラー・ヘルスチェック（JIT 失敗・対象欠落・Prepare 無効の分離）
│   │   │   ├── PatchInstaller.cs
│   │   │   └── PatchHealthCheck*.cs
│   │   ├── Common/           # Il2Cpp ラッパー、リフレクションヘルパー
│   │   │   ├── AlbumsInfoWrapper.cs
│   │   │   ├── Il2CppWrapperBase.cs
│   │   │   ├── ModReflection.cs
│   │   │   └── MusicInfoWrapper.cs
│   │   ├── Chart/            # カスタム譜面の注入（インメモリ譜面のライフサイクル、BMS 注入、HitPoints の設置）
│   │   │   ├── DBStageInfoPatch.cs
│   │   │   ├── DBStageInfoExperimentChart*.cs
│   │   │   └── ExperimentHitPointInstaller*.cs
│   │   ├── Battle/           # インゲームバトル
│   │   │   ├── StageBattleComponentPatch.cs # バトルのライフサイクル（ロード・一時停止・終了）
│   │   │   ├── PnlBattleGameStartPatch.cs   # バトル開始: Discord・BGA 同期・ゴーストキャッシュ
│   │   │   ├── Scene/        # シーン切り替え・ボス差し替え・クリスマス強制・シーン差し替えノーツの保護
│   │   │   │   ├── BossPatch*.cs
│   │   │   │   ├── ChristmasFestivalPatch.cs
│   │   │   │   ├── GameMusicScene*.cs
│   │   │   │   ├── NoteIdentityGuardPatch.cs
│   │   │   │   ├── SceneFlowPatch.cs
│   │   │   │   └── SceneDiagnosticLogger.cs / ScenePatchHelpers.cs
│   │   │   ├── Judge/        # 判定・精度・ALL PERFECT・オートプレイ・フィーバー
│   │   │   │   ├── AccuracyCalculator.cs
│   │   │   │   ├── AllPerfectJudgePatch.cs
│   │   │   │   ├── AllPerfectSound.cs
│   │   │   │   ├── AutoPlayPatch.cs
│   │   │   │   ├── ChangeFeverValuePatch.cs
│   │   │   │   └── ForcePerfectPatch.cs
│   │   │   ├── Input/        # マウス・タッチ入力ブリッジ
│   │   │   │   └── MouseTouchBridgePatches.cs
│   │   │   ├── Notes/        # ゴーストノーツのアルファ、ノーツアニメーションの時刻補正
│   │   │   │   ├── GhostNoteAlphaHold.cs
│   │   │   │   └── NoteAnimationSyncPatch.cs
│   │   │   ├── Hud/          # 進行バー、判定バー、キー入力オーバーレイ、HP バー
│   │   │   │   ├── HpMod/
│   │   │   │   ├── InputOverlay*.cs
│   │   │   │   ├── JudgmentBar.cs
│   │   │   │   └── ProgressBarPatch.cs
│   │   │   └── Result/       # リザルト画面の ALL PERFECT バナー
│   │   │       └── VictoryBannerPatch.cs
│   │   ├── Media/            # カスタム BGM・BGA・メニューのプレビュー、楽曲リソース・マニフェスト
│   │   │   ├── AudioManager_PlayBgm_Patch.cs
│   │   │   ├── AudioSource_SetClip_Patch.cs
│   │   │   ├── BattleStartSyncPatch.cs
│   │   │   ├── HwaBattleMediaController*.cs
│   │   │   ├── HwaManifest.cs / HwaManifestLoader.cs
│   │   │   ├── HwaMenuBgmController*.cs
│   │   │   ├── HwaResourceManager*.cs
│   │   │   └── HwaSyncManager.cs
│   │   ├── Menu/             # メニュー画面
│   │   │   ├── Home/         # メインメニューの BGM 停止、アップデート案内のブロック（常に有効）
│   │   │   ├── Stage/        # 楽曲選択/準備画面、記録・レポートカード、隠し譜面の解禁案内、ランキング Top 10
│   │   │   ├── Music/        # 楽曲セルのカバー・タイトル・タグ、プレビューの診断
│   │   │   ├── Tags/         # 動的な仮想アルバム/タグの移植（+ Support/）
│   │   │   └── Setting/      # モバイル入力設定画面（PnlInputMobile）の復元
│   │   ├── Save/             # セーブの仮想データのクレンジングと、最後の選択のバニラ保護
│   │   │   ├── DataManagerSavePatch.cs
│   │   │   └── SaveSelectionGuard.cs
│   │   ├── Sandbox/          # オフラインサンドボックス（DLC のロック解除・検証バイパスのトグル、公式サーバーへのリクエストのブロック）
│   │   │   ├── OfflineCustomSandbox.cs
│   │   │   └── OfflineNetworkSandboxPatches.cs
│   │   ├── Skin/             # Spine カスタムスキン（キャラクター・ノーツ）の注入
│   │   │   ├── CustomSkinInjector.cs
│   │   │   ├── NoteSkinInjector.cs / NoteSkinRules.cs
│   │   │   ├── SkinFolderRules.cs
│   │   │   ├── SkinInjectPatches.cs
│   │   │   └── SkinNameProbePatch.cs / SpineActionContract.cs
│   │   └── Diagnostics/      # 観察・ログ専用（ゲームの動作は不変）: オフセット、キー音の計測（F8）、リザルト・メニュー・ランキングのログ
│   │       ├── CollabEndTimeDumpPatches.cs
│   │       ├── DiscordManagerDebugPatches.cs
│   │       ├── GlobalOffsetDiagnostics.cs / HwaChartDiagnostics.cs
│   │       ├── KeysoundProbe*.cs
│   │       ├── OffsetHookPatches.cs
│   │       ├── PnlMenuDebugPatch.cs / PnlRankLoggingPatch.cs / PnlVictoryLoggingPatch.cs
│   │       └── QuizDiagnosticsPatches*.cs
│   ├── Properties/           # AssemblyInfo（アセンブリのメタデータ・バージョン。MelonInfo/MelonGame は MainMod.cs）
│   ├── Resources/            # DLL 埋め込みリソース（tag_icon.png）
│   ├── MainMod.cs            # MelonLoader のエントリポイント（MelonMod）
│   └── muse dash test.csproj # C# .NET 6.0 / Il2CppInterop プロジェクトファイル
│
├── docs/                     # 目的別に分類した実験/分析ドキュメント（英語: docs-en/、日本語: docs-ja/、簡体字中国語: docs-zh-CN/ → docs-ja/README.md 目次）
│   ├── README.md             # ドキュメント全体の目次
│   ├── getting-started/      # 最初に読むドキュメント
│   │   ├── MODDING_MINDSET.md          # MOD 制作で本当に大切なこと
│   │   ├── ANALOGIES.md                # たとえで理解する MOD の構造
│   │   └── MODDING.md                  # MOD 制作全体のビルドと連携の基礎
│   ├── architecture/         # システム構造とコードマップ
│   │   ├── ARCHITECTURE.md             # 保守用マップと主要フローの概要
│   │   ├── AUDIT_2026-11-14.md         # 全数監査の欠陥・修正の累積記録
│   │   ├── HANDOVER_NOTES.md           # 詳細な設計意図・実測記録・行き止まりのまとめ
│   │   ├── MOD_SYSTEM_BLUEPRINT.md     # 統合システム設計図と技術仕様書
│   │   ├── CODE_REFERENCE.md           # C# パッチコードの詳細分析リファレンス
│   │   └── CAST_AND_CUSTOM_TAG_GUIDE.md # カスタムタグとキャスト制御のガイド
│   ├── archive/              # 過去のパフォーマンス・コードレビューのスナップショット
│   ├── guides/               # 制作・設定・運用ガイド
│   │   ├── CHECKLIST.md                # コード変更・リリース前のミス防止チェックリスト
│   │   ├── CUSTOM_CHART_GUIDE.md       # カスタム譜面の環境ガイド
│   │   ├── CUSTOM_SKIN_GUIDE.md        # Spine キャラクター・ノーツのカスタムスキンガイド
│   │   ├── NOTE_REFERENCE.md           # ノーツ辞典の表（タイプ・UID・プレハブ・ボスの動作）
│   │   ├── GIMMICK_NOTES.md            # ギミックノーツ 45 種の辞典（画面演出・クイズなど）
│   │   ├── SCENE_CHANGE_NOTES.md       # 背景（シーン）切り替えノーツの書き方
│   │   ├── DT_RECOMMENDED_TABLE.md     # ノーツ系統別の dt 推奨表と補正ルール
│   │   ├── BMS_PARSING.md              # BMS 譜面データの分析とパース仕様
│   │   ├── MOBILE_TOUCH_AND_INPUT_GUIDE.md # モバイルタッチの復元とマウス/タッチブリッジの仕様
│   │   ├── OFFLINE_CUSTOM_SANDBOX_GUIDE.md # オフラインサンドボックスのフラグ設定方法
│   │   ├── DISCORD_RICH_PRESENCE.md    # Discord Rich Presence 連携の仕様
│   │   └── LOGGING_AND_TROUBLESHOOTING.md # ログ分析とトラブルシューティングのガイド
│   ├── experiments/          # 機能別の実験記録（全 20 個 → docs-ja/README.md）
│   │   ├── NOTE_EXPERIMENTS.md         # カスタムノーツの実験方法
│   │   ├── BOSS_EXPERIMENTS.md         # リアルタイムのボス差し替えギミックのガイド
│   │   ├── SCENE_BACKGROUND_SWAP.md    # シーン背景差し替えの仕組み
│   │   └── UID_INJECTION.md            # カスタム UID の正式登録と UI 選択フローの整理
│   ├── muse-dash-2/          # 次回作に備えた分析
│   │   ├── MUSE_DASH_2_SPECULATIVE_GUIDE.md # Muse Dash 2 に備えた分析ガイド
│   │   └── MD2_TAG_RETARGET_MAP.md     # タグのリターゲティングマップの分析
│   └── inferred_game_code/   # 逆コンパイル・実測に基づくゲームの元コードの逆推論
│
├── muse dash test.LogicTests/ # ゲームなしで純粋なロジック（BMS パーサーなど）だけを検証するテストプロジェクト
│
├── SignatureDumper/          # ゲームの Il2Cpp アセンブリをシグネチャスタブの .cs としてダンプするツール（結果は gitignore された Decompiled/）
├── scripts/                  # 進行状況の初期化（reset_progress.bat）、シーン構造の調査（scene_survey.py）
├── tools/                    # リリースの自動化（release.ps1）、コードリファレンスの照合（check-code-reference.ps1）
│
├── build.bat                 # MSBuild の自動検出と MOD ファイル（DLL）のビルド/配置スクリプト
├── CHANGELOG.md              # バージョンごとの変更履歴（tools/release.ps1 のリリースノートの元）
├── run-logic-tests.bat       # BMS ロジックテストの実行スクリプト
└── README.md                 # このプロジェクトの紹介ファイル
```

---

## ⚙️ Configuration (MOD の機能設定)

ゲームを 1 回起動すると、Muse Dash のインストールディレクトリにある `UserData/MelonPreferences.cfg` ファイルに `[muse-dash-custom-chart-features]` カテゴリが自動で作成されます。各項目を `true`/`false` に書き換えることで、機能を個別に制御できます。

| 設定キー (Entry) | 既定値 | 機能の説明 |
|---|---|---|
| `EnableCustomChart` | `true` | カスタム譜面ローダー、インメモリ BMS 注入、実験譜面の HitPoints プレハブの設置を有効化 |
| `EnableCustomTag` | `true` | 楽曲選択画面に「実験モード」のカスタムタグ・仮想アルバム・仮想楽曲を登録。オフにするとタグが作成されず、楽曲選択画面がバニラと同じになります（反映にはゲームの再起動が必要、2026-11-21 に実機で確認）。`EnableCustomChart` をオフにしてもタグは消えないので、別途オフにしてください |
| `EnableHiddenGuide` | `true` | 楽曲選択画面に隠し譜面の解禁条件（例: Master ボタンを何度も連打）を表示。ゲーム中にオン/オフするときは `config.txt` の `히든해금표시` を使ってください（両方が有効なときに表示） |
| `EnableInputOverlay` | `true` | インゲームのリアルタイムのキーボード入力オーバーレイ HUD を表示 |
| `EnableJudgmentBar` | `true` | 画面下部に判定タイムラインの可視化グラフ UI を表示 |
| `EnableDiscordRPC` | `true` | Discord Rich Presence のリアルタイム状態連携。オフにすると `DiscordPresenceManager` の送信と `DiscordManagerDebugPatches` の状態横取りフックがどちらも無効になります（[詳細](docs-ja/guides/DISCORD_RICH_PRESENCE.md)） |
| `EnableHpTextMod` | `true` | バトルの HP バーにテキストのウォーターマークを表示 |
| `EnableAPMod` | `true` | オールパーフェクトのバナーとリザルト画面の処理。オフにすると ALL PERFECT のゴールドバナーへの差し替えだけをスキップし、精度計算のオーバーライド・ステージ終了の表示・カスタム楽曲の記録保存はこの値に関係なく動作します（バトルメディアは勝利バナーで途切れさせず、`End`/`Exit`/`Release` で停止） |
| `EnableAllPerfectSound` | `true` | オールパーフェクト達成時に既定のフルコンボ効果音（`sfx_full_combo`）をミュートし、オールパーフェクトのバナー演出と重ならないようにします |
| `EnableAutoPlay` | `true` | オートプレイパッチを有効化 |
| `EnableForcePerfect` | `true` | All-Perfect パラメーターモード（強制パーフェクト判定）を有効化 |
| `EnableBattleMedia` | `true` | バトルのカスタム BGA 動画/メディアプレーヤーを有効化 |
| `EnableSpineSkin` | `true` | Spine カスタムスキンのテクスチャ/アトラスのランタイム注入を有効化 |
| `EnableMobileTouch` | `true` | モバイルタッチ操作モードとマウス-タッチブリッジ機能を有効化。実際に動作させるには `config.txt` の `모바일터치조작=true` も必要です（既定は `false`、両方が有効である必要あり） |
| `EnableAgingCurve` | `true` | エイジングカーブ診断のお遊びモードのフックを有効化。実際に結果カードまで表示するには `config.txt` の `에이징커브진단=true` も必要です（v0.17.12 から既定は `false`） |
| `EnableQuizDiagnostics` | `false` | `84-0` のクイズとハテナノーツ（`001101`/`001102`）のメソッド呼び出しフローの診断ログを出力（既定の `false` ではフックをインストールしない） |
| `EnableVerboseLog` | `false` | 診断ログの詳細出力（`LogLevel` が `Auto` のとき Verbose に引き上げ）。UMPC と判定された場合、`Auto` はこの値に関係なく `Error` になります |
| `ForceChristmas` | `false` | 公式楽曲とグローバルな `BattleHelper.isChristmas` の項目に、クリスマステーマの背景・ボス・ノーツスキンの条件を強制適用（カスタム楽曲は各楽曲の `info.txt` の設定が優先） |
| `EnableFrameRateLock` | `true` | 垂直同期・目標フレームレートを下の 2 つの値で固定し、**ゲームの「画面調整」と同じ値に揃えます**（v0.18.0）。ゲーム起動時にこの値をゲーム設定に書き込むため設定画面にもそのまま表示され、ゲーム画面でフレームレート・垂直同期を変更するとその値がこのファイルに保存されます。ゲームがフレームレートを変更しても（`FrameRateLimiter` の 60fps 上限を含む）再度上書きします。オフにするとゲーム設定に従います（反映にはゲームの再起動が必要） |
| `FrameRateLockVSync` | `true` | 固定時に垂直同期をオン。オンにすると Unity は目標フレームレートではなく **モニターのリフレッシュレート** に従います（120Hz の画面なら 120fps、60Hz の画面なら 60fps）。正確に `LockedFrameRate` に固定するには `false` |
| `LockedFrameRate` | `120` | 固定する目標フレームレート（fps）。0 以下は無制限。ゲーム画面の選択肢は 60・120・240・無制限で、それ以外の値（例: 144）は適用されますが、画面には別の値が表示されます（起動時に警告 1 行） |
| `LogLevel` | `Auto` | `Auto`、`Silent`、`Error`、`Warning`、`Info`、`Verbose` のいずれか。詳しい動作は [LOGGING_AND_TROUBLESHOOTING.md](docs-ja/guides/LOGGING_AND_TROUBLESHOOTING.md) |

> 上の表の `Enable*` 項目は **MelonPreferences（機能全体のスイッチ）** で、ゲーム中にメモ帳で編集して保存すると約 1 秒以内に反映される **`save custom key/config.txt`**（キーオーバーレイ・判定バー・オートプレイ・強制パーフェクト・フィーバーチャージ禁止・シネマ・シネマ音声（BGA 動画の音声、既定はオフ）・ゴーストノーツ・公式楽曲にもクリスマスを適用・キャラクターのカスタムスキン・モバイルタッチ・隠し譜面の解禁表示）とは別物です。同じ機能にスイッチが 2 つある場合は、**両方が有効になっている必要があります**（例: 判定バー = `EnableJudgmentBar` + `판정바표시`）。

## ⚠️ アカウント（オンライン）利用時の注意

* **オートプレイ（`오토플레이=true`）、強制パーフェクト（`강제퍼펙트=true`）、フィーバーチャージ禁止（`피버충전금지=true`）は、カスタム楽曲だけでなく公式楽曲にも適用されます。** この MOD は、操作された判定がスコアのアップロードに流れる経路を個別にはブロックしておらず、実際にアップロードされるかどうかも確認していません。オンラインのランキングやアカウントに影響する可能性があるため、これらの機能を使っている間はインターネットを切断するか、オフライン状態でプレイしてください。
* **オフラインサンドボックス（`OFFLINE_SANDBOX.txt`）をオンにすると**、すべての DLC を所有しているかのように応答し、DLC の検証をバイパスします。サーバーの購入履歴と照合された場合、アカウントやランキングに対する制裁を受ける可能性があると[サンドボックスガイド](docs-ja/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md)でも警告しています。既定値はオフです。
* カスタム楽曲（`1999-*`）の記録はゲームのセーブデータではなく `record/` フォルダに別途保存され、セーブ直前に仮想楽曲の項目を除外します。それでも、セーブファイルはバックアップしておくことをおすすめします。

> **削除された設定（FavGirl）** — リアルタイムのキャラクター/スキン差し替えは 2026 年 9 月 25 日のアップデートでバニラに正式導入されたため、MOD から削除しました。
> 以前のバージョンが作成した以下の項目は、もうどのコードからも読み込まれないため、残っていても無害で、削除しても構いません。
>
> * `MelonPreferences.cfg` の `EnableRealTimeSwap` キー
> * `MelonPreferences.cfg` の `[muse-dash-custom-chart]` カテゴリ（`favGirl`、`conditionalHideScoreDetails`）
> * ゲームフォルダの `skins/` フォルダ（`skins.txt`）。Spine カスタムスキン用の `skin test/` フォルダとは別物なので、混同しないでください。

---

## 🚀 Quick Start (ビルドと適用)

### 必要なもの

* **MelonLoader がインストールされた Muse Dash**: MOD プロジェクトは、ゲームフォルダの `MelonLoader\net6\*.dll` と `MelonLoader\Il2CppAssemblies\*.dll` を直接参照します。ゲームを MelonLoader で一度起動し、`Il2CppAssemblies` が生成されている必要があります（ドキュメント・コメントは MelonLoader 0.7.3 基準）。
* **.NET SDK**: MOD は `net6.0` を対象に C# 11（`LangVersion 11`）を使うため .NET 7 SDK 以上が必要で、ロジックテストは `net8.0` なので **.NET 8 SDK 以上を推奨**します。`build.bat` はさらに Visual Studio の MSBuild を探します（ない場合は `dotnet build` を使ってください）。
* **ゲームパスの指定**: 既定値は作者の環境の `H:\muse dash hwa` です。別の場所にある場合は、以下のいずれかの方法で指定してください。
  * `dotnet build`: `-p:GamePath="D:\Steam\steamapps\common\Muse Dash"`
  * `build.bat`: 実行前に環境変数 `GAME_PATH` を設定（`set GAME_PATH=D:\Steam\steamapps\common\Muse Dash`）

### ビルド

プロジェクトのルートにある `build.bat` を実行すると、システム内の MSBuild を自動で見つけてビルドを行い、ゲームパスの `Mods` フォルダへの配置と妥当性の検証までを一度に完了します。（`build.bat` に `release` を付けると Release ビルドになります。末尾に `pause` があるため、自動化では停止します。）

```powershell
# 手動ビルドの場合（ゲームパスが既定値でなければ -p:GamePath を追加）
dotnet build "muse dash test\muse dash test.csproj" --configuration Debug -p:GamePath="D:\Steam\steamapps\common\Muse Dash"
```

* **ビルド成果物**: `muse dash test/bin/Debug/net6.0/muse-dash-custom-chart.dll`（Release ビルドの場合は `bin/Release/net6.0/muse-dash-custom-chart.dll`）
* **適用先**: Muse Dash のインストールフォルダの `Mods/` ディレクトリ。**`dotnet build` もビルド完了後にこのフォルダへ自動でコピーします**（csproj の `DeployToMods`）。コピーに失敗すると、`[AutoDeploy] Successfully deployed` の代わりに `배포 실패`（配置失敗）の警告が出力されます。それでも、ビルド後にフォルダに実際のファイルがあるかを目で確認してください（[CHECKLIST.md](docs-ja/guides/CHECKLIST.md)）。
* `Mods/` には、この MOD の DLL が **1 つだけ** ある必要があります。MelonLoader はフォルダ内の `.dll` をすべて読み込みます。

---

## 🧪 ロジックテスト

MOD 本体は IL2CPP アセンブリ（`Il2CppAssemblies`）を参照しているため、ゲームの外では読み込めません。
その代わり、ゲームに依存しない純粋なロジック（`Bms/` 全体、`HwaManifestLoader`、オフセット判定、`DBStageInfoExperimentChart.Schema`、`ScenePatchHelpers`、`Core/` の `AccuracyMath`・`AgingCurveAnalyzer`・`AgingCurveModels`・`ForcePerfectRules`・`JudgmentBarRules`・`OfflineSandboxRules`・`CustomRecordStore.Serialization`・`PlayRecordMerge`・`RecordArchive`・`ChartFingerprint`・`CustomQuizQuestionParser`・`GameVersionCheck`・`LogFormatRules`・`TextFileDecoder`・`TextNormalizer`・`MusicDecimalText`・`SongAudioFiles`・`HiddenUnlockText`・`FileStampCache`・`AtomicFile`・`EmbeddedResource`・`FeatureGuard`・`CustomContentIds`・`SaveSelectionRules`・`TagRefreshRules`・`SafeAccess`・`UnlockAllMasterGuard`・`ModInfo`・`ModLogger`・`ModLogMessageHandler`、`Patches/Skin/` の `NoteSkinRules`・`SkinFolderRules`）だけを別のテストプロジェクトに **ソースリンク** し、ゲームなしで検証します。（現在 325 件。独自のランナーなので `dotnet test` ではなく下記のコマンドで実行し、GitHub Actions CI [`.github/workflows/logic-tests.yml`](.github/workflows/logic-tests.yml) でプッシュ/PR ごとに実行されます。）

```powershell
.\run-logic-tests.bat
```

```powershell
# 特定のテストだけを実行（名前の部分一致）
.\run-logic-tests.bat BmsWavParser
```

* **検証対象**: `BmsParser`（ヘッダー/チャンネル→レーン/ティック・時間の計算）、`BmsWavParser`（UID `zzxxyy` → NoteType・ボスアクションのマッピング）、`BmsDtTable`（推奨 dt 表・補正ログの形式）、`BmsBossSwapPlanner`（out→in のボス差し替え）、`BmsNoteMatcher`（ホールド/連打のペアマッチング）、`BmsChartSet`（難易度ごとの譜面・ホスト楽曲の代替）、`AccuracyMath`、`CustomRecordStore.Serialization`、`GameVersionCheck`、`TextNormalizer`、`NoteSkinRules`/`SkinFolderRules` など
* **外部パッケージなし**: NuGet の依存関係なしに `dotnet run` だけで動作し、`MelonLogger` はスタブに置き換えられます。

---

## 🤝 Contributors (貢献者)

* **[ファヨンワン (Hwa-young-wang)](https://github.com/magjangin)** - Lead Modder / Admin
* **[ジェミニ（アンチグラビティ） (Gemini/Antigravity)](https://gemini.google.com)** - AI Coding Assistant
* **[クロード (Claude)](https://anthropic.com)** - AI Coding Assistant
* **[コーデックス (Codex)](https://openai.com)** - AI Coding Assistant
