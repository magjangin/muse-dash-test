[한국어](../../docs/muse-dash-2/MD2_TAG_RETARGET_MAP.md) · [English](../../docs-en/muse-dash-2/MD2_TAG_RETARGET_MAP.md) · [日本語](MD2_TAG_RETARGET_MAP.md) · [简体中文](../../docs-zh-CN/muse-dash-2/MD2_TAG_RETARGET_MAP.md)

> このドキュメントは韓国語版の翻訳です。

# 🗺️ タグ／カテゴリシステム — Muse Dash 2 リターゲティング地図

> **このドキュメントの目的**: Muse Dash 2 がリリースされた際、タグ／カテゴリ部分を**ゼロから書き直すのではなく**、この表の「MD2 名前」欄だけを ILSpy で埋めれば済むように作成した対照地図です。
> タグシステムは MOD の中で**最も多くのゲーム型（約 7 個）・メンバー（約 20 個）**に結び付いているため最も難易度が高いです。そのため専用の地図を用意しています。

---

## 🧭 まず全体像 — タグシステムが担う 4 つの「任務」

```
 ゲーム起動
    │
    ▼
[任務 A] タグタブを作って登録        ← MusicTagManager.InitAlbumTagInfo フック
    │   「実験モード」カテゴリをゲームタグ一覧に差し込む
    ▼
[任務 B] 仮想曲／アルバムを DB へ埋込 ← バニラ曲／アルバムをシャローコピー (MemberwiseClone)
    │   1999-1… 曲、1999-0 アルバムを作ってグローバル DB へ注入
    ▼
[任務 C] 検索時に落ちないよう迂回     ← DBConfigAlbums 検索メソッドの Prefix フック
    │   ゲームが 1999- UID を探す際 NullReference で落ちないよう自前データを返却
    ▼
[任務 D] タグアイコン画像を上書き    ← AlbumTagToggle フック
        タブに自前の tag_icon.png を強制表示
```

> **中核となる直感**: A は「登録」、B は「データ作成」、C は「ゲームが落ちないよう支える」、D は「見た目を着せる」。
> MD2 では **A・C・D はフック（メソッド名）が変わって探し直しが必要**になり、**B はデータ型（フィールド名）が変わって欄を差し替える必要**があります。

---

## ⚠️ 壊れる危険度の信号機（どこから疑うべきか）

| 信号 | 意味 | この地図で該当するもの |
|------|------|------------------------|
| 🔴 | **最も大きく変わる。** UI レイヤー＋MD2 動くカバー（Spine・3D 混用）再設計の直撃 | `AlbumTagToggle`、`PnlMusicTag`（任務 D） |
| 🟡 | **名前は変わっても構造は類似。** データ DB レイヤー | `GlobalDataBase.dbMusicTag`、`DBConfigAlbums`、`MusicInfo`（任務 B・C） |
| 🟢 | **ほぼそのまま残る可能性。** パターン／ユーティリティ | `Singleton<ConfigManager>`、`MemberwiseClone` 方式 |

---

## 📋 任務 A — タグタブを作って登録

**ファイル**: [CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs), [CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs)

| # | MD1 ゲーム型 | MD1 メンバー (メソッド／フィールド) | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---------------|------------------------|------|----------------|------|--------------------------|
| A1 | `MusicTagManager` | `InitAlbumTagInfo()` | フック(Postfix) | タグ登録エントリーポイント | 🟡 | |
| A2 | `MusicTagManager` | `InitDatas()` | フック(Postfix) | `m_MaxAlbumUid` 補正（1000 アルバムラグ防止） | 🟡 | |
| A3 | `GlobalDataBase` | `.dbMusicTag` | フィールド | タグ DB ハンドル | 🟡 | |
| A4 | `dbMusicTag` | `AddAlbumTagData(int, AlbumTagInfo)` | 呼び出し | タグデータの最終登録 | 🟡 | |
| A5 | `dbMusicTag` | `AddCustomAlbumTagsSort(int)` | 呼び出し | ソート一覧にタグを追加 | 🟡 | |
| A6 | `dbMusicTag` | `AllAlbumTagsSortContains(int)` | 呼び出し | 重複登録防止チェック | 🟡 | |
| A7 | `AlbumTagInfo` | `name`, `tagUid`, `iconName` | フィールド | タグ基本情報の設定 | 🟡 | |
| A8 | `AlbumTagInfo` | `InitCustomTagInfo(CustomTagInfo)` | 呼び出し | 多言語／アイコン／曲リスト注入 | 🟡 | |
| A9 | `AlbumTagInfo` | `SetTagUids(List<string>)`, `m_MusicUids`, `m_DisplayMusicUids`, `m_AlbumsInfos` | メソッド／フィールド | タグ–曲バインディング | 🟡 | |
| A10 | `DBConfigCustomTags.CustomTagInfo` | `tag_name`(Dict), `tag_picture`, `music_list` | フィールド | 多言語名＋アイコンパス＋曲リスト | 🟡 | |
| A11 | `AlbumDisplayMusic` | コンストラクタ(`AlbumsInfo`), `AddRangeMusicUid(List<string>)` | 型 | タグ画面の曲スクロールデータ | 🟡 | |

> **多言語注意**（[ガイド Phase 2 警告](MUSE_DASH_2_SPECULATIVE_GUIDE.md)）: A10 の `tag_name` ディクショナリキー（`Korean`、`English`、`Japanese`、`ChineseSimplified`、`ChineseTraditional`）が MD2 の言語コードと厳密に一致しないと、タブラベルが空文字列で表示されます。

---

## 🔑 中核推論 — 「タグタイトル」はどうやって画面に表示されるのか

> 任務 A で最も理解しにくい部分。コードを見るとタイトルが **2 か所**（`AlbumTagInfo.name` と `CustomTagInfo.tag_name`）に入っていますが、**なぜ両方必要なのか**が核心です。丸暗記ではなく、以下の推論で到達した結果です。

### 第 1 段階 — 最初の誤った仮定と症状

最初は当然こう考えます:
```csharp
var info = new AlbumTagInfo { name = "실험 모드" };   // ← タイトルを直接入れればいいのでは？
```
**結果: タブ自体は出るが、ラベルが空欄（""）で表示される。**
→ ここから気づく事実: **`name` 文字列は画面が直接描画する値ではない。** ゲーム UI は別の場所からタイトルを取得している。

### 第 2 段階 — 「では本物のタイトルはどこから来るのか？」（ILSpy 追跡）

ゲームの**バニラタグ**が定義されている箇所（`DBConfigCustomTags`）を ILSpy で開いてみると、バニラタグのタイトルは単一文字列ではなく:
```
CustomTagInfo.tag_name = Dictionary<言語コード, 翻訳された名前>
   { "Korean":"기본 곡", "English":"Default", "Japanese":"...", ... }
```
**言語別ディクショナリ**として入っています。そしてラベルを描画する UI コードは `tag_name[現在のシステム言語]` を参照して画面に出力します。

➡️ **推論の到達点**: タグタイトルは*保存時点*ではなく、**\*表示時点に現在の言語へ翻訳されて決定\***される。単一文字列を書き込むとゲームが「このタグには言語辞書がないな → 空欄」と処理していたのだ。

### 第 3 段階 — そこから作った解法（コードの実際の流れ）

この推論通り、タイトルを表示させるには**言語辞書を作ってゲームが参照しにいく場所へ差し込む**必要があります:

```
① CreateTagLanguages()  →  { Korean:"실험 모드", English:"Experiment Mod", Japanese:"実験モード", ChineseSimplified:"实验模式", ChineseTraditional:"實驗模式" }
                            (ゲームが使う言語コードキーと完全に揃える ★)
                            out defaultName = "Experiment Mod" (English 値)
        │
        ▼
② new AlbumTagInfo { name = defaultName }   ←  ⚠️ フォールバック用。辞書検索が失敗したときに備えた非常用文字列
        │
        ▼
③ new CustomTagInfo { tag_name = ①の辞書 }  ←  ★本物のタイトルの出所。言語別翻訳の束
        │
        ▼
④ info.InitCustomTagInfo(customInfo)         ←  ★決定的な 1 行。
                                                 タグが「自分のタイトルはこの言語辞書から取得せよ」と内部配線される
        │
        ▼
⑤ AddAlbumTagData(TagUid, info)              ←  配線が終わったタグをグローバル DB へ登録 → UI が描画時に ④ の辞書を参照
```

### 第 4 段階 — 「なぜ `name` と `tag_name` の両方があるのか」の最終回答

| フィールド | 役割 | 誰が読むか |
|------|------|-----------|
| `CustomTagInfo.tag_name`（辞書） | **実際に画面に出るタイトル。** 現在の言語に翻訳 | UI ラベル描画コード（通常パス） |
| `AlbumTagInfo.name`（単一文字列） | **フォールバック。** 現在の言語キーが辞書にないときのみ使用 | 検索失敗時の非常用パス |

➡️ つまり **`tag_name` が本陣、`name` は安全網。** 韓国語でゲームを起動すれば `tag_name["Korean"]="실험 모드"` が出て、もしこちらが入れていない言語（例: フランス語）で起動すると `name="Experiment Mod"` へ落ちます。

### 第 5 段階 — 症状から逆追跡する方法（MD2 でそのまま使える診断）

- **タブは出るのにラベルが空欄（""）** → `tag_name` 辞書に**現在のゲーム言語キーがない**。（MD2 が言語コードを `Korean` → `ko` のように変えた可能性あり → ILSpy で言語マネージャーのキー形式から確認）
- **タブ自体が出ない** → タイトルの問題ではなく ④ `InitCustomTagInfo` または ⑤ `AddAlbumTagData` が失敗（任務 A のフックが掛かっていない）

> **MD2 移植時におけるこの推論の意味**: タイトルロジック自体は「言語辞書 ＋ InitCustomTagInfo」という**パターンがそのまま残る可能性が高いです（🟡）**。MD2 で新しく確認すべきなのはたった 2 つ — **(a) 言語コードのキー形式**（`Korean` vs `ko` vs 整数 enum）と **(b) `InitCustomTagInfo` に対応するメソッド名**だけです。つまり「タイトルがなぜ表示されるのか」の原理は再利用され、埋める欄は 2 つだけです。

---

## 📋 任務 B — 仮想曲／アルバムを DB に埋め込む

**ファイル**: [CustomTagRegistrySupport.cs](../../muse%20dash%20test/Patches/Menu/Tags/Support/CustomTagRegistrySupport.cs)

| # | MD1 ゲーム型 | MD1 メンバー | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| B1 | `Singleton<ConfigManager>` | `.instance.GetConfigObject<DBConfigAlbums>()` | パターン | アルバム設定オブジェクト取得 | 🟢 | |
| B2 | `DBConfigAlbums` | `.m_Items` (`List<AlbumsInfo>`) | フィールド | 仮想アルバムを追加するリスト | 🟡 | |
| B3 | `DBConfigAlbums.AlbumsInfo` | `MemberwiseClone()` → `TryCast` | 方式 | **カバー（Spine・3D）参照の絡まりを防ぐシャローコピー** | 🟢 | |
| B4 | `AlbumsInfo` | `uid`, `title`, `tag`, `jsonName`, `prefabsName`, `m_AlbumExInfo` | フィールド(ラッパー) | 複製物のメタデータ差し替え | 🟡 | |
| B5 | `MusicInfo` | `MemberwiseClone()` → `TryCast` | 方式 | バニラ曲のシャローコピー | 🟢 | |
| B6 | `MusicInfo` | `uid`, `name`, `author`, `levelDesigner`, `difficulty1~5` | フィールド(ラッパー) | 仮想曲メタデータ | 🟡 | |
| B7 | `MusicInfo` | `callBackDifficulty1~5` | リフレクション | 難易度コールバック値 | 🟡 | |
| B8 | `MusicInfo` | `m_MaskValue`(`Dictionary<string, Object>`), `m_MusicExInfo`(→ `m_AlbumUidName`, `m_AlbumIndex`, `m_AlbumJsonName`) | フィールド／リフレクション | 曲↔アルバム連結。⚠️ `MusicInfo.albumUidName`・`albumIndex`・`albumJsonIndex`・`albumJsonName` は 6.7.0 で**読み取り専用の計算プロパティ**のためコードの `SetValue` は静かに失敗します。実際に値を作るのは `MemberwiseClone()` 直後の新ディクショナリ割り当て（`m_MaskValue` の原本共有汚染を遮断）＋ `MusicExInfo` の `m_` フィールド ＋ 下記 C6・C7 getter フックです | 🟡 | |
| B9 | `dbMusicTag` | `.m_AllMusicInfo` (`Dictionary<string,MusicInfo>`) | フィールド | **仮想曲を実際に埋め込む場所** | 🟡 | |
| B10 | `dbMusicTag` | `GetMusicInfoFromAll(string)` | 呼び出し | 注入後の検証 ＋ 元の曲探索 | 🟡 | |
| B11 | (商品メタ) | `needPurchase`, `free`, `pay_ids`, `dlc` | リフレクション | **複製物からのみ** DLC 識別子を除去。6.7.0 で実際にあるのは `AlbumsInfo` の `needPurchase`・`free`・`pay_ids` だけ（曲側にはなく、`dlc` はどこにもない） | 🟡 | |

> **B11 境界検証が必須**（[ガイド Phase 2.1](MUSE_DASH_2_SPECULATIVE_GUIDE.md)）: この整理関数は**新しく作ったカスタムオブジェクトにのみ**呼ばれるべきです。原本／購入状態／DLC 所有権を触るものではありません。MD2 移植時は呼び出し境界を必ず再確認してください。

---

## 📋 任務 C — 検索時に落ちないよう迂回（★ゲームが死なないようにする安全網）

**ファイル**: [CustomTagPatches.Album.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.Album.cs), [CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs)

| # | MD1 ゲーム型 | MD1 メンバー | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| C1 | `DBConfigAlbums` | `GetAlbumInfoByMusicInfo(MusicInfo)` | フック(Prefix) | 1999- 曲 → カスタムアルバム返却 | 🟡 | |
| C2 | `DBConfigAlbums` | `GetAlbumsInfoByUid(string)` | フック(Prefix) | 1999-0 → カスタムアルバム返却 | 🟡 | |
| C3 | `DBConfigAlbums` | `GetAlbumIndexByUid(string)` | フック(Prefix) | 1999-0 → TagUid インデックス返却 | 🟡 | |
| C4 | `MusicTagManager` | `RefreshStageDisplayMusics(int)` | フック(Prefix) | カスタム `tagIndex` のとき原本実行を遮断（NRE 防止） | 🟡 | |
| C5 | `MusicInfo` | `GetLocal(int language)` | フック(Prefix) | 仮想曲のローカライズ曲名・アーティスト（`LocalALBUMInfo`）返却 | 🟡 | |
| C6 | `MusicInfo` | `albumUidName` getter | フック(Prefix) | 仮想曲のアルバム UID を `1999-0` と返答（宿主値 `music_package_0` を遮断） | 🟡 | |
| C7 | `MusicInfo` | `albumIndex` getter | フック(Prefix) | 仮想曲のアルバムインデックスをタグインデックスと返答 | 🟡 | |
| C8 | `DBConfigLocalALBUM` | `GetLocalAlbumInfoByIndex(int index)` | フック(Prefix) | **行番号**で来た曲名検索のうち「選択曲自身を描画する区間」だけを横取り | 🔴 | |
| C9 | `DBConfigLocalAlbums` | `GetLocalTitleByIndex(int index)` | フック(Prefix) | 行番号で来たアルバム（パック）名検索を横取り | 🟡 | |

> **任務 C のパターンはガイドの「② 検索／返却（Getter）系列」そのまま**です。MD2 でも `Get...By...`、`Find...` キーワードで ILSpy 検索すれば対応物が見つかります。
>
> **C8 が 🔴 である理由**: ローカライズ DB は曲を UID ではなく二重検索（`m_MusicExInfo.m_AlbumIndex` でアルバム表を選択 → `BaseDataObject.listIndex` で行番号を検索）で問い合わせます。仮想曲は宿主の行番号を引き継ぐか他アルバム曲と同じ `listIndex` を持つため、同じ番号で**別の曲**（曲リスト描画）を問い合わせる検索まで横取りすると、リスト内の無関係な曲までカスタム曲名で表示されます（1 作目で実測）。また `PnlStage.ChangeMusic` は新曲タイトルを先に検索してから `RefreshDiffUI` で初めてセッションの選択曲（`SelectedMusicUid`）を更新するため、検索より先に呼ばれる `PnlStage.SetAchievementPercent(MusicInfo)` で新曲 UID を `SelectedSongLocalizationScope.DrawingUid` に受け取っておき、`MusicInfoWrapper.listIndex` 照合 ＋「今選択中の 1 曲を描画している最中」区間フラグ（[SelectedSongLocalizationScope.cs](../../muse%20dash%20test/Patches/Menu/Tags/SelectedSongLocalizationScope.cs)）で解決しました。（初期は `musicIndex` を行番号と見ていましたが、仮想曲が 7 曲に増えると `listIndex=23` vs `musicIndex=10` に分かれたため ISIL 分析で訂正しました。）2 作目でも `...ByIndex` 系列が見えたらこの問題から疑ってください。

---

## 📋 任務 D — タグアイコン画像を上書き（🔴 MD2 で最も壊れやすい箇所）

**ファイル**: [AlbumTagTogglePatch.cs](../../muse%20dash%20test/Patches/Menu/Tags/AlbumTagTogglePatch.cs), [PnlMusicTagPatch.cs](../../muse%20dash%20test/Patches/Menu/Music/PnlMusicTagPatch.cs)

| # | MD1 ゲーム型 | MD1 メンバー | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---------------|----------|------|----------------|------|--------------------------|
| D1 | `Il2Cpp.AlbumTagToggle` | `Init()` | フック(Postfix) | 仮想タグ検出 ＋ アイコン差し替え開始 | 🔴 | |
| D2 | `AlbumTagToggle` | `SetIconAsync(ref Texture2D)` | フック(Prefix) | テクスチャをカスタムへスワップ | 🔴 | |
| D3 | `AlbumTagToggle` | `SetStateIcon(bool, bool)` | フック(Postfix) | 状態更新時にテクスチャを再スワップ | 🔴 | |
| D4 | `AlbumTagToggle` | `m_IconImg` (`RawImage`) | フィールド | 実際のテクスチャを貼り付ける対象 | 🔴 | |
| D5 | `PnlMusicTag` | `RefreshScrollViewItem()` | フック(Postfix) | タグスクロール項目表示 | 🔴 | |

> 🔴 理由: D はすべて**ロビー UI コンポーネント**です。MD2 の**動くアルバムカバー**（2026-12-05 AGF 現地: Live2D ではなく Spine ＋ 3D 混用）＝ アルバム／タグ UI がほぼ確実に再設計されます。`AlbumTagToggle` という型自体が消えたり完全に新しい構造になる可能性があるため、**ここは「名前の付け替え」ではなく「メカニズムの再分析」が必要になる可能性**が高いです。→ MD2 作業時に**一番最初に、最も多くの時間を確保すべき箇所**。

---

## ✅ MD2 ダンプが取れたらやること（順番通り）

1. **[任務 B・C を先に]** データレイヤー（🟡）は構造が似ているため、ILSpy で `dbMusicTag` / `DBConfigAlbums` / `MusicInfo` 対応型を探して上表の空欄を埋める。→ MOD が**コンパイルできる状態**を回復。
2. **[任務 A]** `InitAlbumTagInfo` 対応のエントリーポイント（`Init...`、`AddAlbumTag...` キーワード）を探してタグ登録フックを復元する。
3. **[任務 D を最後に]** 🔴 UI 部分は動くカバー（Spine・3D）の再設計を見込んで**構造から再分析**する。アイコンが出なくても曲は動くため優先度は最下位。
4. 各欄を埋めるたびに [CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs) のデバッグログ（`[성공] m_AllMusicInfo 맵에...`、`[대성공] GetMusicInfoFromAll...`）で段階的に検証。

> **要約**: この地図で 🟡（データ）は「空欄埋め」で終わり、🔴（UI アイコン）だけ本格的な再分析が必要です。すなわち**「タグ全体を作り直す」のではなく「アイコン部分だけ再分析 ＋ 残りは名前差し替え」**が現実的な規模です。

---

## 📋 精度補正およびリザルト画面 (AP) 演出リターゲティング地図

**ファイル**: [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs), [AccuracyCalculator.cs](../../muse%20dash%20test/Patches/Battle/Judge/AccuracyCalculator.cs), [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs)

| # | MD1 ゲーム型 | MD1 メンバー (メソッド／フィールド) | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---|---|---|---|---|---|
| C1.1 | `TaskStageTarget` | `GetAccuracy()` | フック(Postfix) | 3 桁丸めの全体精度返却 | 🟡 | |
| C1.2 | `TaskStageTarget` | `GetTrueAccuracy()` | フック(Postfix) | 通常ノーツ精密精度返却 | 🟡 | |
| C1.3 | `TaskStageTarget` | `GetTrueAccuracyNew()` | フック(Postfix) | 全オブジェクト精密精度返却 | 🟡 | |
| C1.4 | `TaskStageTarget` | `AddScore(int, int, string, ...)` | フック(Prefix) | `TaskStageTarget` キャッシュおよび HUD フォント横取り | 🟡 | |
| C1.5 | `TaskStageTarget` | `IsFullCombo()` | フック(Postfix) | リザルト画面表示前の `TaskStageTarget` インスタンスバックアップ | 🟡 | |
| C1.6 | `TaskStageTarget` | `m_PerfectResult`, `m_GreatResult`, `m_MissResult`, `m_JumpOverResult`, `m_EnergyCount`, `m_MusicCount` | フィールド | 判定変数値の参照（分子／分母算出。音符数は `m_BluePoint` ではなく `m_MusicCount`） | 🟡 | |
| C1.7 | `PnlVictory2dManager` | `OnShowVictory()` | フック(Postfix) | AP 判定検証および Custom AP ゴールドバナー動的注入 | 🔴 | |
| C1.8 | `PnlBattle` | `instance.currentComps.scoreValue` | UI パス | ポップアート風フォント（`LuckiestGuy-Regular`）リソース抽出 | 🔴 | |

---

## 📋 体力バーカスタムおよび数値変更検知リターゲティング地図

**ファイル**: [ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs), [HywStageManager.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywStageManager.cs)

| # | MD1 ゲーム型 | MD1 メンバー (メソッド／フィールド) | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---|---|---|---|---|---|
| H1.1 | `ChangeHealthValue` | `OnGameStart(Object, Object, Object[])` | フック(Postfix) | バトル開始時に体力テキストスタイラーを強制始動 | 🟡 | |
| H1.2 | `ChangeHealthValue` | `OnHpRateChange(Object, Object, Object[])` | フック(Postfix) | 体力比率変更時に体力バーテキストと書式を更新 | 🟡 | |
| H1.3 | `ChangeHealthValue` | `OnHpDeduct(Object, Object, Object[])` | フック(Postfix) | 被弾時にスタイルを更新・維持 | 🟡 | |
| H1.4 | `ChangeHealthValue` | `OnHpAdd(Object, Object, Object[])` | フック(Postfix) | 回復時にスタイルを更新・維持 | 🟡 | |
| H1.5 | `SldHp` / `TxtHp` | (Unity 階層構造) | UI パス | 体力バープレハブ内のテキストコンポーネントを強制スタイリング | 🔴 | |

---

## 📋 セーブデータ浄化（汚染防止）リターゲティング地図

**ファイル**: [DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs)

| # | MD1 ゲーム型 | MD1 メンバー (メソッド／フィールド) | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---|---|---|---|---|---|
| S1.1 | `DataManager`（MD1 6.7.0 実際のフック対象） | `Save()` | フック(Prefix) | セーブ直前に仮想キー（`1999-` プレフィックス）コレクションを浄化 ＋ 画面用に強制した `IsUnlockAllMaster` を元の値へ戻す | 🟡 | |
| S1.2 | `DataManager` | `Save()` | フック(Postfix) | 保存終了後に `IsUnlockAllMaster` 強制値を再設定（[UnlockAllMasterGuard.cs](../../muse%20dash%20test/Core/UnlockAllMasterGuard.cs)） | 🟡 | |

---

## 🎨 Spine カスタムスキンおよびゴーストノーツアルファ演出リターゲティング地図

**ファイル**: [CustomSkinInjector.cs](../../muse%20dash%20test/Patches/Skin/CustomSkinInjector.cs), [GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)

| # | MD1 ゲーム型 | MD1 メンバー (メソッド／フィールド) | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---|---|---|---|---|---|
| SK1 | `SpineActionController` | `Init(int idx, int curScene)`, `OnControllerStart()` | フック(Postfix) | GameObject 名で対象を選び `skeletonAnimation.skeletonDataAsset` をランタイムアセット（`SpineAtlasAsset`/`SkeletonDataAsset.CreateRuntimeInstance`）へ差し替えて `Initialize(true)` | 🟡 | |
| SK1b | `SpineActionController` | `Awake()` | フック(Postfix) | 名前に `battle` を含むオブジェクト名をログ出力するプローブ（対象名探索用） | 🟢 | |
| SK2 | `SpineActionController` | `PlayByKey(string actionKey, bool isOverride)` | フック(Postfix) | ゴーストノーツの `in` アニメーション（`in_nor_44`）カラータイムラインのアルファキーを 1 で上書き（原本を記憶して後で復元） | 🟡 | |
| SK3 | `SpineActionController` | `PlayByKey` Postfix ＋ `currentAnimationTime`, `ForceUpdateSkAnim(bool)`, `m_MusicData` | フック(Postfix)／フィールド | 遅くスポーンしたノーツの `in` 再生時刻を `timeFromMusicStart - showTick` へ前倒し（エンジンの `FixSpineAnim` が Spine 分岐を落としている、[NoteAnimationSyncPatch.cs](../../muse%20dash%20test/Patches/Battle/Notes/NoteAnimationSyncPatch.cs)） | 🟡 | |

---

## 🔄 リアルタイム少女／スキン差し替え (FavGirl) — 🗑️ 削除済み・リターゲティング不要

スキル用キャラクターと見た目用キャラクターを別々に選ぶ機能が **2026 年 9 月 25 日のアップデートでバニラに正式導入されたため MOD から外しました。**
`RealTimeSwapper.cs`、`FavManager.cs`、`FavSave.cs` がすべて削除されたため、MD2 へ移す対象もありません。
（1 作目で掛けていたフックは `AbstractGirlManager.InstanceGirl` / `AwakeInit`、`MuseShow.OnEnable`、`CharCreate.OnEnable`、`PnlVictory.OnVictory`、`RoleBattleSubControl.Init` でした。コードが必要ならコミット `42440fb` で確認できます。）

---

## 🎯 判定操作・オートプレイ・キー入力オーバーレイリターゲティング地図

**ファイル**: [ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs), [AutoPlayPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AutoPlayPatch.cs), [InputOverlay.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.cs)

| # | MD1 ゲーム型 | MD1 メンバー (メソッド／フィールド) | 種類 | 行うこと | 危険度 | **MD2 名前 (← 埋める欄)** |
|---|---|---|---|---|---|---|
| M1.0 | `StageBattleComponent` | `InitTimeNodeOrder()` Postfix ＋ `m_TimeNodeOrders` (`List<TimeNodeOrder>`) | フック(Postfix)／フィールド | 事前ベイク済み判定テーブルの操作（`Great`/`Cool` → `Prefect` 昇格のみ。`isPerfectNode` はホールド完了信号なので触らない） | 🟡 | |
| M1.1 | `GameTouchPlay` | `TouchResult(int idx, byte resultCode, uint actionType, TimeNodeOrder tno, bool isSkill, bool isElfinSkill)` — MOD は `ref byte resultCode` のみ受け取る | フック(Prefix) | ランタイム判定コード Perfect 強制操作の安全網（`Cool(2)`/`Great(3)` のみ `Prefect(4)` へ昇格、`Miss(1)` はバニラ維持）。判定バー（`JudgmentBar`）も同メソッドに別途フック | 🟡 | |
| M1.2 | `DBSkill` | `SetAutoPlay(ref bool)` | フック(Prefix) | オートプレイ設定引数の強制上書き | 🟡 | |
| M1.3 | `InputOverlay` / `JudgmentBar` | `OnGUI()` | レンダリング | Unity 標準 GUI で画面下部にキーボードオーバーレイおよび判定バーを描画 | 🟢 | |

---

## 🗂️ 1 作目フック全一覧（ゲーム 6.7.0 実測、2026-09-28）

上表は機能別に抜粋したものであるため、抜けているフックが多くあります。以下は **現在の MOD DLL が実際に掛けている対象すべて**です。MOD DLL を 6.7.0 `Il2CppAssemblies` に当て、Harmony と同じ規則（そのクラスに直接宣言されたメンバーのみ検索）で解決した結果であり、パッチクラス 119 個・対象 161 件（同じ対象に Prefix/Postfix の両方がある場合は 2 件）がすべて解決され、パラメーター連結も一致しました。MD2 作業時はこの一覧が「移すもの全体」になります。

> **2026-09-28 集計以降に追加された対象**（上記件数にはなく、下表には反映済み、2026-12-01 コード照合）: `StageBattleComponent.GetMusicDataFromStageInfo(MusicInfo)`（宿主にない難易度の代替）、`PnlReadyToggle.PlayReadyGo`・`OnStageStart`（バトルメディア注入開始）、`StageBattleComponent.IsIgnoreCurrentNoteChecking(string)`・`GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)`（シーン切り替えノーツ保護）、`GameMusicScene.SceneFestival(string)`・`Boss.BossFestival(string)`・`BattleHelper.isChristmas` getter（クリスマス演出）、`PnlBattle._MusicProgressInit_b__48_1(float)`・`StageBattleComponent.GetTimeProgress()`（進行バー）、`SpineActionController.PlayByKey` 2 つ目の Postfix（スポーン遅延補正）、`AudioManager.PlayBGM`（メニュー BGM 防御）、`MusicTagManager.RefreshStageDisplayMusics(int)`（カスタムタグ保護）、`DataManager.Save()` Postfix（`SaveSelectionGuard`/`UnlockAllMasterGuard`）、`SteamApps.GetEarliestPurchaseUnixTime`・`StandardNetworkRequest.Private_SendRequest`（オフラインサンドボックス）、`KeysoundProbe` 観察フック群。件数を再度合わせるには上記と同じ方式で再集計する必要があります。

危険信号は上記と同じです。🔴 UI レイヤー・ログでのみ確認可能、🟡 データ・ロジックレイヤー、🟢 Unity 標準 API のためほぼそのまま。

| 領域 | MD1 対象 (型.メソッド) | MOD ファイル | 危険度 | **MD2 名前** |
|---|---|---|---|---|
| 譜面注入 | `DBStageInfo.SetRuntimeMusicData(List)` Postfix ＋ `NoteDataMananger.instance.GetNoteByUid(string)` 呼び出し（アイテムノーツ公式行の複製） | `Patches/Chart/DBStageInfo*.cs` | 🟡 | |
| オフセット／ディレイ | `StageBattleComponent.FixedOffset()`, `FixedMusicOffset(AudioSource)`, `DBStageInfo.delay` getter（すべて Postfix） | `Patches/Diagnostics/OffsetHookPatches.cs` | 🟡 | |
| バトル寿命周期 | `StageBattleComponent.Load/LoadMusicData/GetMusicDataFromStageInfo/InitData/Pause/Resume/End/Exit/Release/GameRestart`, `StageBattleComponent.InitTimeNodeOrder()`（強制パーフェクト事前テーブル操作） | `Patches/Battle/StageBattleComponentPatch.cs`, `ForcePerfectPatch.cs` | 🟡 | |
| バトルメディア開始 | `PnlReadyToggle.PlayReadyGo()`, `PnlReadyToggle.OnStageStart()` | `Patches/Media/BattleStartSyncPatch.cs` | 🔴 | |
| バトル寿命周期 | `GameMusicScene.LoadScene/InitSceneEvents/InitTimer/PreLoadEnemy/Run` | `Patches/Battle/Scene/GameMusicScene*.cs` | 🟡 | |
| シーン切り替えノーツ保護 | `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)`, `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` — カスタム曲で `true` を返し、`LoadMusicData`/`PreLoad` がノーツ `noteData`・`configData.note_uid` をシーン番号で上書きしないようにする | `Patches/Battle/Scene/GameMusicSceneInitPatch.cs` | 🟡 | |
| クリスマス演出 | `GameMusicScene.SceneFestival(string)`, `Boss.BossFestival(string)`, `BattleHelper.isChristmas` getter | `Patches/Battle/Scene/ChristmasFestivalPatch.cs` | 🟡 | |
| バトル UI | `PnlBattle.GameStart()`（ゴーストアルファキャッシュ初期化）、`PnlBattle.MusicProgressInit()`（観察のみ）、`PnlBattle._MusicProgressInit_b__48_1(float)`（進行バー Tween セッター、**コンパイラ生成メソッド名**）、`StageBattleComponent.GetTimeProgress()` — 進行バーをカスタム曲長基準に | `PnlBattleGameStartPatch.cs`, `ProgressBarPatch.cs` | 🔴 | |
| シーン切り替えノーツ | `SceneChangeController.ChangeScene/ChangeNote/SceneAnimationReset(int)` — カスタム曲で `ChangeNote` 原本を遮断 | `Patches/Battle/Scene/SceneFlowPatch.cs` | 🟡 | |
| ボス | `Boss.Play(string, bool)`（`swap:` キー処理、原本遮断）、`Boss.InitBossObject(string, int, bool)`, `Boss.SceneBossChange(int)`（カスタム譜面中の背景シーン切り替えによるボス消失を遮断） | `Patches/Battle/Scene/BossPatch.cs`, `BossPatch.DynamicSwap.cs` | 🟡 | |
| 判定 | `GameTouchPlay.TouchResult(...)` ×2（強制パーフェクト、判定バー） | `ForcePerfectPatch.cs`, `JudgmentBar.cs` | 🟡 | |
| スコア・精度 | `TaskStageTarget.AddScore/GetAccuracy/GetTrueAccuracy/GetTrueAccuracyNew/IsFullCombo` | `Patches/Battle/Judge/AllPerfectJudgePatch.cs` | 🟡 | |
| リザルト画面 | `PnlVictory2dManager.OnShowVictory(Object, Object, Object[])`, `PnlVictory.OnVictory`（ランタイム対象、診断用） | `VictoryBannerPatch.cs`, `PnlVictory_OnVictory_Logging_Patch.cs` | 🔴 | |
| フィーバー・オート | `AbstractFeverManager.AddFever(int)`, `DBSkill.SetAutoPlay(bool)` | `ChangeFeverValuePatch.cs`, `AutoPlayPatch.cs` | 🟡 | |
| 体力バー | `ChangeHealthValue.OnGameStart/OnHpRateChange/OnHpDeduct/OnHpAdd` | `Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs` | 🔴 | |
| オーディオ | `AudioSource.PlayOneShot(AudioClip)`, `PlayOneShot(AudioClip, float)`（AP 時に FC 効果音ミュート）、`AudioSource.clip` setter（メニュー試聴保護）、`AudioManager.PlayBGM(string, int, bool)` ＋ 参照 `AudioManager.bgm` | `AllPerfectSound.cs`, `AudioManager_PlayBgm_Patch.cs`, `AudioSource_SetClip_Patch.cs`, `HwaMenuBgmController.cs`, `Core/GameBgmSource.cs` | 🟢/🟡 | |
| キー音計測（観察） | `GirlActionController.ShowAttackEffect`, `AttacksController.PlayOneShot`, `AudioManager.PlayOneShot`, `AudioSource.PlayOneShot` | `Patches/Diagnostics/KeysoundProbe.cs` | 🟢/🟡 | |
| 入力 | `StandloneController.GetButton/GetButtonDown/GetButtonUp(MDButtonType)`, `InputManager.GetButton*`, `InputManager.controllerType` getter, `HideCursor.Update` | `Patches/Battle/Input/MouseTouchBridgePatches.cs` | 🟡 | |
| モバイル設定 | `PnlInputMobile.Awake/SetAutoFever/SetTouchReverse/SetLeftRight`, `PnlPlaySetting.OnAwake` | `Patches/Menu/Setting/PnlInputMobilePatch.cs` | 🔴 | |
| キー設定 | `PnlInputKeyboard.OnClickBtnCustomComplete(string)`, `OnCancelCustomize()` | `Patches/Battle/Hud/InputOverlay.Patches.cs` | 🔴 | |
| 曲選択画面 | `PnlStage.OnEnable/ChangeMusic/ChangeFinalMusic/RefreshBg/RefreshDiffUI/RefreshTagTitle/SetAchievementPercent/SetLikeAndHideTglState/IsContainOffPlan/OnAddCollection/OnRemoveCollection/OnHideMusic/OnRemoveHideMusic` | `Patches/Menu/Stage/PnlStagePatch.cs`, `HiddenUnlockGuide.cs` | 🔴 | |
| 曲一覧セル | `MusicButtonCell.UiRefresh/OnButtonClicked`, `MusicStageCell.SetCoverLogic`, `MusicButtonAreaTitle.RefreshTxt(string, bool)`（実験モード判定）、`SetSelectedMusicNameTxt.Awake/OnEnable` | `Patches/Menu/Music/*.cs`, `Patches/Menu/Stage/SetSelectedMusicNameTxtPatch.cs` | 🔴 | |
| 準備・記録画面 | `PnlPreparation.OnEnable/RefreshUi/GameStart/OnBattleStart/OnDownloadBestReport`, `PnlReportCard.RefreshBestRecord`（仮想曲なら原本遮断）、`PnlRecord.RefreshRecord` | `Patches/Menu/Stage/*.cs` | 🔴 | |
| ランキング | `PnlRank.Refresh/RefreshGeneral/UIRefresh/NsRefreshFail`, `RankCell.SetValue` | `PnlRankLoggingPatch.cs`, `RankCellTop10Patch.cs`, `OfflineNetworkSandboxPatches.cs` | 🔴 | |
| タグ・アルバム | 上記任務 A～D 表 ＋ `MusicTagManager.InitDatas()` | `Patches/Menu/Tags/*.cs` | 🟡/🔴 | |
| セーブ | `DataManager.Save()` Prefix ＋ Postfix | `Patches/Save/DataManagerSavePatch.cs` | 🟡 | |
| アップデート通知遮断 | `VersionHelper.CheckNeedUpdate/CheckVersion/CheckUpdateStateAndShowConfirm/ShowUpdateConfirmPopup/ShowUpdateTip`, `WelcomeSelect.Start/OnEnable/AdjustWelcomeUI/OnGetRecommendVersion`, `RecommendVersionController.Awake/Init/OnEnable`, `OptionSelect.OnGetRecommendVersion` | `Patches/Menu/Home/DisableUpdateNoticePatch.cs` | 🔴 | |
| オフラインサンドボックス | `SteamApps.BIsDlcInstalled(AppId_t)`, `SteamApps.GetEarliestPurchaseUnixTime(AppId_t)`, `SteamManager.DLCVerify()`（Prefix+Postfix）、`StandardNetworkRequest.SendRequest()`, `StandardNetworkRequest.Private_SendRequest()`, `StandardNetworkRequest.FailCallback` 経由遮断（`m_RetryCount`）、`PnlRank.RefreshGeneral(string)` | `Patches/Sandbox/*.cs` | 🟡 | |
| Discord | `DiscordManager.InitDiscord/SetUpdateActivity/Destroy`（診断）＋ `SetUpdateActivity` 直接呼び出し | `DiscordManagerDebugPatches.cs`, `Integration/DiscordPresenceManager.cs` | 🟡 | |
| Spine | `SpineActionController.Awake/Init/OnControllerStart`, `PlayByKey` ×2（ゴーストアルファ、スポーン遅延補正） | `Spine/*.cs`, `GhostNoteAlphaHold.cs`, `NoteAnimationSyncPatch.cs` | 🟡 | |
| メニュー | `PnlMenu.OnEnable` ×2（メニュー BGM 停止、診断） | `Patches/Menu/Home/*.cs` | 🔴 | |
| 診断専用 | `DBConfigDlcUIExtension.Deserialize(string)`（コラボ終了日ダンプ） | `Patches/Diagnostics/CollabEndTimeDumpPatches.cs` | 🟢 | |

> **ダンプに出ない依存関係**（表に 🔴 が多い理由）: 曲選択・準備画面テキストはメンバー名ではなく **GameObject 名**（`TxtArtist`、`ImgArtistMask`、`TxtStageDesigner` など）で探し、バトル BGM フォールバック・体力バー探知も名前（`"BGM"`、`"TxtHealthValue"`、`"SldHp"` など）に依存します。これらの名前は MD2 でログからしか埋められません。
