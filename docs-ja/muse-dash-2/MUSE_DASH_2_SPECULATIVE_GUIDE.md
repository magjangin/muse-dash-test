[한국어](../../docs/muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md) · [English](../../docs-en/muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md) · [日本語](MUSE_DASH_2_SPECULATIVE_GUIDE.md) · [简体中文](../../docs-zh-CN/muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md)

> このドキュメントは韓国語版の翻訳です。

# 🔮 Muse Dash 2 モッディング先行ガイド (Muse Dash 2 Speculative Modding Guide)

トレーラーで確認された通り、Muse Dash 2 は 1 作目の直感的な **2 レーン（地上／空中）スクロール戦闘リズムゲーム**メカニズムをそのまま維持・継承する延長線上にあります。

したがって、1 作目の MOD で完成された独自の**抽象化アーキテクチャ（ラッパーパターン）**と**インターセプト（横取り）パイプライン**は、2 作目のモッディングでも中核バイブルとして機能します。本ガイドは 2 作目リリース時に素早くカスタム譜面を稼働させるために必要な分析哲学と ILSpy 検索戦略をまとめた必須ハンドブックです。

> **タグ／曲／アルバム部分の「埋める欄」表と 1 作目フック全一覧**は [MD2_TAG_RETARGET_MAP.md](MD2_TAG_RETARGET_MAP.md) にあります。本ガイドが「何を・どの順で」を、地図が「正確にどのメンバーを」を担います。

---

## 🧰 まず知っておくべきこと — 1 作目で実測により確認された事実（2026-10-25 更新、ゲーム 6.7.0）

このガイドの残りの部分には推測が混ざっていますが、以下は 1 作目のコード・ダンプ・ログで確認した事実です。2 作目の計画はこの前提の上に立てます。

- **1 作目は IL2CPP ゲームです。** ILSpy で `Assembly-CSharp.dll`（MelonLoader が生成した `Il2CppAssemblies`）を開くと**シグネチャだけが見えてメソッド本体はありません。** このリポジトリは [SignatureDumper](../../SignatureDumper) で `Decompiled/` へダンプして検索します。本ガイドの「ILSpy 検索」は**ダンプ検索**と読み替えてください。2 作目が Mono なら `ilspycmd` で本体まで見られるため分析がはるかに楽になります。**2 作目を入手したら真っ先にバックエンドから確認します**（`GameAssembly.dll` があれば IL2CPP）。
- **本体が必要なときはログ逆追跡 ＋ Cpp2IL ISIL ダンプを併用します。** 1 作目の [inferred_game_code](../inferred_game_code/README.md) ドキュメント群は Postfix ログとコールスタックから動作を逆追跡した結果です。さらに、ログだけでは分からない内部フィールド参照や呼び出し順序は MelonLoader 内蔵の `Cpp2IL.exe --game-path "<ゲームパス>" --output-as isil --output-to <フォルダ>` で ISIL（中間アセンブリ、約 30 秒所要）を抜き出してメソッド本体を直接読みました（例: `MusicInfo.GetLocal` が `musicIndex` ではなく `BaseDataObject.listIndex` を渡す事実、`StageBattleComponent.InitTimeNodeOrder` の判定表構造）。2 作目でもシグネチャ検索 → ログ探針 → 必要な関数のみ ISIL 確認の順でアプローチしてください。
- **IL2CPP で Harmony パッチはネイティブディトゥア（Native Detour）です。** MelonLoader の `Il2CppInterop.HarmonySupport`（`Il2CppDetourMethodPatcher`）はゲーム関数のネイティブポインタ（`MethodPointer`）にディトゥアを掛け、その前にマネージドコードのトランポリンを置きます。ログの `During invoking native->managed trampoline` とスタックの `DMD<...>` がその痕跡です。つまり**「マネージドラッパーを使うからネイティブフックではない」は成立しません**（Phase 1 警告参照）。
- **ゲームメンバー名がコンパイラの検査を通らない箇所が別にあります。** `typeof`/`nameof` で書いたものはビルド時に捕まりますが、[ModReflection](../../muse%20dash%20test/Patches/Common/ModReflection.cs)・ラッパー・`[HarmonyPatch(..., "文字列")]` で書いた名前はゲームで動かしてみるまで分かりません。6.7.0 照合時はこのような名前が約 50 個ありました。
- **ダンプでは絶対に確認できないもの**: GameObject 名（`"BGM"`、`"TxtArtist"` など）、シーン階層、アセット／プレハブ名、アニメーション名。これらはログでしか確認できません。2 作目で最も遅くまで不確実なまま残る部分です。

---

## 🎯 2 作目モッディングの 3 大核心質問 (Core Questions)

2 作目のモッディングを始めるとき、単に「どのオブジェクトを探すか」という抽象的な思考ではなく、次の **3 つの直接的かつ実務的な核心質問**への答えを見つけることに集中すべきです。

1. **「曲一覧データベース（DB）の本当の主人は誰で、どこに常駐しているのか？」**
   - **意味**: ゲーム起動時やロビー画面描画時に全曲情報を保持する**実際のメモリリスト（List/Dictionary）の位置と変数名**を探すことです。（1 作目: `GlobalDataBase.dbMusicTag.m_AllMusicInfo` — UID → `MusicInfo` ディクショナリ。検索は `dbMusicTag.GetMusicInfoFromAll(uid)`）
2. **「BMS 譜面を受け取ってノーツを撒く『コンベアベルト』の始点はどこか？」**
   - **意味**: プレイボタンを押したとき、譜面データを画面に配置するランタイムノーツデータへと組み立てる**中核メソッド（関数）**を探すことです。この関数の関所を押さえておかないと譜面を思い通りに差し替えられません。（1 作目: `DBStageInfo.SetRuntimeMusicData` の **Postfix** — ゲームがバニラのノーツリストを作り終えた後、そのリストをその場で空にして詰め直します。Phase 3 参照）
3. **「カテゴリ／タグタブ UI が生成されるとき、各タブセル（Toggle）が特定のアルバムデータおよびアイコンをロードしてバインドする『規則とタイミング』はいつか？」**
   - **意味**: ロビー画面でカテゴリ／タグタブ（デフォルト曲、コラボ、カスタムタグなど）がスポーンする際、各セルがどのコンポーネント（例: `AlbumTagToggle`）で初期化され、クリック時にスクロールビューとアルバムデータを繋ぐ **UI イベントリスナーの関所**を捕まえることです。このメカニズムを正確に知ってこそ、注入したカスタムタグアイコン画像を綺麗にオーバーライドし、曲スクロールを無事通過させられます。BGM/BGA 注入は単にインゲーム進入タイミングに合わせてカメラとオーディオソースに乗せるだけの簡単な作業であるため、**この UI バインディングの構造的流れを貫通させることが最優先**となります。

---

## 🔍 ILSpy 検索対象系列の分類 (ILSpy Search Categories)

ILSpy を開いて `Assembly-CSharp.dll` を分析する際、闇雲に検索するのではなくメソッドの性質に応じて次の **3 大系列**に束ねて精密検索を行います。

### ① 登録／追加 (Registration / Injection) 系列
- **目的**: カスタムタグや仮想曲／アルバムをゲーム内部のソートリストへ強制挿入するターゲットを探すのに使います。
- **主なキーワード**: `Add...`、`Register...`、`Insert...`、`Init...`
- **例**: 1 作目の `AddAlbumTagData()`、`AddCustomAlbumTagsSort()`

### ② 検索／返却 (Lookup / Getter) 系列（★最重要）
- **目的**: ゲームエンジンが仮想 UID（`1999-0` など）を検索する際に NullReference 例外で爆死せず、こちらが用意した複製データへ正常に辿り着けるよう迂回返却ルートを横取りするのに使います。
- **主なキーワード**: `Get...By...`、`Find...`、`Search...`
- **例**: 1 作目の `GetMusicInfoFromAll(string uid)`（呼び出しのみ）、`GetAlbumInfoByMusicInfo()`、`GetAlbumIndexByUid()`（Prefix で横取り）
- **1 作目で後から見つかった罠 — UID ではなく「行番号」で問い合わせる二重検索**: ローカライズ DB（`DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(index)`、`DBConfigLocalAlbums.GetLocalTitleByIndex(index)`）は曲を UID ではなく 1 つのインデックスで問い合わせます。ISIL 分析で確認した実構造は、`m_MusicExInfo.m_AlbumIndex`（`albumJsonIndex`）でアルバムローカライズ表を選んだうえで **`BaseDataObject.listIndex`**（当初は `musicIndex` と誤認していたが曲が 7 曲に増えると `listIndex=23` vs `musicIndex=10` に分かれた）を行番号として渡す二重検索です。さらに `PnlStage.ChangeMusic` は新曲タイトルを先に検索してから `RefreshDiffUI` を呼んで初めてセッションの選択曲（`SelectedMusicUid`）を更新するため、検索より先に呼ばれる `PnlStage.SetAchievementPercent(MusicInfo)` で新曲 UID を `SelectedSongLocalizationScope.DrawingUid` に受け取っておき、`listIndex` 照合と合わせて横取りします。2 作目でも `...ByIndex` 系列は ① 本当に渡しているインデックスフィールド（`listIndex` vs `musicIndex`）と ② 選択曲更新とタイトル検索の前後関係を必ず確認してください。

### ③ フィルター／除外 (Filter / Sanitization) 系列
- **目的**: 仮想曲をクリアしてスコアを保存する際、偽 UID 記録が純正セーブファイルに含まれてセーブが壊れる現象を防ぐターゲットを探すのに使います。
- **主なキーワード**: `Save...`、`Write...`、`Serialize...`、`Clean...`
- **例**: 1 作目の `SaveDataManager.Save()` 時点のプレイデータディクショナリ浄化ロジック

---

## 🧯 Phase 0. 初ビルドを受け取ったときの手順（1 作目 6.7.0 アップデート対応で実際に使った手順）

2 作目の初日は、1 作目の「ゲームアップデート対応」を大きく 1 回行うようなものです。2026-09-25 アップデート（6.7.0）時に実際にこの順番で進め、各段階が何を捕まえたかも併記します。

1. **まずダンプを取ります。** MelonLoader が `Il2CppAssemblies` を新しく作ったら SignatureDumper で `Decompiled/` を取り直します。**前のダンプを消す前にコピーしておいてください。** 6.7.0 の BGM 事故（下記 Phase 4）は「アップデート前ダンプにはなかった `AudioManager.m_BgmOneShotSource`」を比較で見つけました。2 作目では 1 作目のダンプがその「前のダンプ」の役割を果たします。
2. **ビルドが通るか見ます。** `typeof`/`nameof` で書いたゲームメンバーはここで全部引っ掛かります。コンパイルエラー一覧がそのまま「名前が変わったメンバー」一覧です。
3. **ゲームを一度起動して `[PatchInstaller]`、`[PatchHealth]` 行を見ます。** 1 作目はパッチメソッドが現在のゲームで JIT できなければそのクラスを**掛けず**名前を残します（[PatchInstaller.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchInstaller.cs)）。壊れたパッチが掛かると 1 機能だけで終わらずゲーム本体まで止まるためです（JIT に失敗した Prefix は呼び出しごとに例外を出し、元のメソッドも実行されない）。2 作目 MOD にもこの構造を先に移してください。（注意: `PatchInstaller` はパッチメソッド自体の JIT だけを検査し、パッチメソッドが呼び出す**下位ヘルパーメソッドやデリゲートの JIT 失敗**は検知しません。したがってバージョン変更リスクがあるゲームメンバーへのアクセスは別ヘルパーメソッドへ切り出し、パッチ本体で `try/catch` で包む隔離パターンを併用する必要があります。この際 Prefix の `catch` は例外を握りつぶすだけではダメで、`return true` にして**元のメソッドが実行されるよう**返さなければなりません。例外を握りつぶして `false` を返すと元メソッドが実行されずゲームが止まります。）
4. **コンパイラが見られない名前を照合します。** Harmony 対象文字列、ラッパー／リフレクションメンバー名をダンプと突き合わせます。注意点 2 つ:
   - Harmony は対象を**そのクラスに直接宣言されたメンバーからだけ**探します（`AccessTools.DeclaredMethod`）。親クラスへ移されたメソッドは「あるのに」掛けられません。1 作目の `PatchHealthCheck` は親まで探すためこの場合緑ランプが点くことがあります。
   - `ModReflection` は `m_` プレフィックス・大文字小文字無視・バッキングフィールドフォールバックまで許容するため**誤ったメンバーを静かに掴むことがあり**、バッキングフィールドさえない純粋計算型の読み取り専用プロパティは書き込み時に 1 回警告を残して**失敗**します（1 作目 `MusicInfo.musicName` などがそうです）。「見つかったか」と「書けるか」を分けて見てください。
5. **ダンプで見られないものはログで確認します。** GameObject 名、キャンバス／マスク順、アニメーション名。1 作目チェックリスト（[CHECKLIST.md](../guides/CHECKLIST.md)）の「名前部分一致で選んでいないか」「マスクとキャンバスの順番を確認したか」の両方がこの段階で起きた事故です。
6. **フォールバックパスまで実際に踏みます。** カスタム曲（BMS あり）だけでなく、BMS・アルバムがなくて `0-0` へフォールバックする曲もバトルまで入ってみます。

---

## 🛠️ Phase 1. リフレクション層の設定およびラッパー準備

2 作目のビルドは 1 作目とは異なる変数名、新しいコンポーネント命名、そして強力な難読化が適用されるでしょう。静的依存性が壊れてコンパイルすら通らない惨事を避けるため、**[Il2CppWrapperBase.cs](../../muse%20dash%20test/Patches/Common/Il2CppWrapperBase.cs)** と **[ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)** をそのままコピーして移植します。

### 1. ILSpy スキャンターゲット
- **ゲームアセットローダー層**: `AlbumsInfo`、`MusicInfo` に対応する中核データクラス名を探索します。
- **マッピング変更例**:
  ```csharp
  // 1 作目
  public string uid => Get<string>("uid");
  
  // 2 作目推測 (例: uid 変数名が uniqueSongId へ難読化／変更された場合)
  public string uid => Get<string>("uniqueSongId");
  ```
  *ラッパープロパティの文字列キーだけを差し替えれば、MOD ソース全体を維持できます。*

> [!CAUTION]
> **マルチプレイヤー／アンチチート対策 — 「マネージドだから安全」という思い込みに注意**:
> もし Muse Dash 2 にマルチプレイヤー（協力／対戦モード）やアンチチートが搭載されれば、ゲームメモリを改変するフックは検知と制裁（アカウント停止）につながる危険が高いです。
> ここでよくある誤解が「MelonLoader の managed IL2CPP ラッパーと Harmony だけ使えばネイティブフックではない」というものです。**事実ではありません。** IL2CPP ゲームで Harmony パッチは `Il2CppInterop.HarmonySupport` がゲーム関数のネイティブポインタにディトゥアを掛ける方式で適用されます（上記「まず知っておくべきこと」参照）。MOD が機械語を直接書かないだけで、アンチチートの立場からはコードパッチと区別されない可能性があり、MelonLoader の注入自体も検知対象になり得ます。
> ラッパー（`Il2CppWrapperBase`）とリフレクションがもたらすのは**ゲームアップデート耐性**（フィールド名が変わってもクラッシュせず静かに失敗する）であって、アンチチート回避ではありません。BitSummit 公式紹介ページ（2026-10-16 確認）は 2 作目に**マルチプレイヤー機能が追加される**と明かしました（発売日はページに記載なし）。サーバー検証の範囲は確認されていないため、**MOD はオフライン専用としてのみ使い、記録アップロード経路を塞いであるかから確認する**のが現実的な防御です。1 作目はオフラインサンドボックスが有効なときだけ `peropero.net` リクエスト（`StandardNetworkRequest.Private_SendRequest` ＋ `m_RetryCount`、`WebUtils.SendToUrl`、`ThinkingDataAnalyticsManager.InitSDK`、`GameAccountSystem.StartWebSocket`）を遮断し、無効なときにカスタム曲の結果がゲームのスコアアップロード（`GameAccountSystem.UploadScore`、`SceneUploadResultData.musicUid`）へ行く道を別途塞ぐコードはありません（2026-09-28 確認、アップロードが実際に起きるかは未確認）。6.7.0 ダンプでのアップロード候補は `GameAccountSystem.UploadScore(SceneUploadResultData, List<Beat>, Action<int>)` と `StatisticsManager.UploadScore(SceneUploadResultData)`（private）の 2 つであり、1 作目はどちらもフックしていません（2026-10-16 静的照合、リポジトリ `*.cs` 検索基準）。2 作目ではこの 2 つのメソッドの呼び出し経路から確認してください。2 作目のアンチチートの有無と方式は公開資料では確認できていません（2026-10-16 Web 検索、2 作目専用情報なし）。この項目は 2 作目ビルドを受け取った後にのみ判断できます。

---

## 🏷️ Phase 2. ロビー UI およびカスタムカテゴリ（タグ）注入

2 作目もソートおよび多言語タブ管理を行うはずなので、入り口タブ UI がスポーンする地点を探して釣り針を垂らします。

### 1. ILSpy 分析およびフックターゲット探索
- **検索キーワード**: `MusicTagManager`、`TagController`、`CategoryPanel`、`InitTags`
- **目標**: タブボタンがリスト形式でスポーンし初期化が完了する時点の **Postfix フック**を設置します。

### 2. 仮想曲 DB 登録シーケンス
- 2 作目にも存在するであろう `GlobalDataBase` あるいは `SongDatabase` 形態のシンクオブジェクトを確保します。
- 新しいインスタンスを無から `new` で作ると Unity ネイティブメモリがクラッシュすることがあります。1 作目で成功した**シャローコピー（Thin Clone、`MemberwiseClone()`）**方式を適用して既存のバニラ曲情報を複製した後、仮想曲識別子（`1999-1`、`1999-2`、…）を注入します。
- 仮想曲が登録されたアルバム（`1999-0`）一覧もグローバルリストへ挿入します。

### 2.1 複製元の DLC 識別子とカスタムオブジェクトの分離
バニラ曲やアルバムを浅く複製すると、元の `needPurchase`、`pay_ids` といった商品メタデータも複製物に残ることがあります。（1 作目 6.7.0 実測: このようなメンバーはアルバム `AlbumsInfo` にしかなく、曲 `MusicInfo`/`MusicExInfo` にはありません。コードが一緒に探している `dlc` はどこにもありません。2 作目では商品情報がどの型に付いているかから確認してください。）この場合カスタムオブジェクトが元の DLC 商品と誤分類され得るため、**仮想複製物に限り**継承された商品識別子を除去する必要があります。

この整理は元データ、実際の購入状態、DLC 所有権、または正規コンテンツのロックを変更する手順ではありません。2 作目移植時も整理関数が必ず新しく生成したカスタムオブジェクトのみを受け取るよう呼び出し境界を検証してください。

また `MemberwiseClone()` は下位オブジェクト参照を共有することがあります。`MusicExInfo`、`AlbumExInfo` に対応する拡張オブジェクトを整理する際は、原本と参照が分離されているか先に確認し、共有中ならその下位オブジェクトも複製する必要があります。

> [!IMPORTANT]
> **動くアルバムカバー警告 — 浅いオブジェクトコピー必須**:
> **訂正（2026-12-05 AGF 2026 現地訪問、試遊版基準、現地伝聞含む）**: 以前はトレーラーだけを見てカバーを Live2D と推測していましたが、現地で**Live2D は使わず Spine のみを使い、アルバムカバーは Spine と 3D を混ぜて作った**と確認しました。発売版で再度確認します（2 作目リポジトリ `docs/MD2_LAUNCH_CHECKLIST.md` 3 章・8 章 H）。
> カバーが Spine スケルトンや 3D オブジェクトに結び付いているため、アセットを任意に差し替えたりカバーオブジェクトを直接新規作成（`new`）すると実行時エラーが出る可能性があります（推測、発売後確認）。
> したがってアルバム情報（`AlbumsInfo` 系）を注入する際は、カバーが完全構成されたバニラアルバムを選んで**浅いオブジェクトコピー（`MemberwiseClone()`）を行い**、タイトルテキストやインデックスのようなメタデータだけを変える方式が安全です。カバー自体を変える作業は Spine カバーから 1 作目のスキン注入方式で試し、3D カバーは発売後に構成を見てから別途決めます。

> [!WARNING]
> **トラブルシューティング — タグ名が空文字列（`""`）で出る現象**:
> カスタムタグ名称を追加・修正したのに UI タブラベルが空欄（空文字列）で表示される問題が起きたら、**まず多言語ローカルネーム辞書（Languages Dictionary）に登録された言語キー値を疑う**必要があります。
> ゲームが現在起動しているローカル言語環境（例: `Korean`、`English`、`Japanese`、`ChineseSimplified` など）のシステム言語コードキーが注入しようとしているディクショナリに正確に含まれているか、文字列スペルに誤記がないか ILSpy の翻訳管理マネージャーを通じて必ず交差確認してください。

### 3. 注入成功時の直感的なデバッグログ例
仮想曲と仮想アルバム登録作業を完了した後、MOD が正しく注入に成功したか検証するため、次のように**各段階別の成否を追跡するデバッグログ**をコンソールとファイルに残すようコーディングするのが良いです。

```text
// デバッグログ分析例
[성공] m_AllMusicInfo 맵에 '1999-1' 신규 주입 완료!
 ➡️ ゲームの全曲メタデータ DB テーブルへ仮想曲 UID を衝突なく登録完了したという意味。

[대성공] GetMusicInfoFromAll('1999-1') 검증 성공! 반환된 곡 이름: '테스트'
 ➡️ 注入直後、ゲーム検索 API を仮想 UID で逆呼び出しした際 Null エラーなしで設定した実仮想曲インスタンスが完璧に返されたことをランタイム検証したという意味。

[성공] 커스텀 태그 노출 목록에 '1999-1' 추가 완료!
 ➡️ 新しく登録したカスタムカテゴリタグタブ配下に仮想曲番号が安定して所属・配置されたという意味。

가상 곡 생성 완료: count=1
 ➡️ hwa/ ディレクトリ内の曲フォルダをスキャンして仮想曲を意図した数だけ完成させたという意味。

[성공] 얇은 복제 방식으로 DBConfigAlbums.m_Items에 가상 앨범(1998-0) 주입 완료!
 ➡️ 動くアルバムカバー（Spine・3D）の参照絡まりを防ぐためバニラデータを複製して仮想アルバム一覧へ追加完了したという意味。
```

> **1 作目の実際の識別子**（[CustomContentIds.cs](../../muse%20dash%20test/Core/CustomContentIds.cs)）: 仮想アルバム UID は `1999-0`、仮想曲は `1999-1` から（アルバムと重ならないよう 1 からカウント）、タグインデックスは `1999`、タグ UID 文字列は `tag-muse-dash-test` です。上記最後のログの `(1998-0)` はコードに残った古い文言であり、実際に注入されるアルバムは `1999-0` です（`jsonName` も古い名前 `custom_album_1998_0` をそのまま使用）。セーブ浄化も `1999-` プレフィックス 1 つだけを見ます。
>
> **仮想曲 UID は `hwa/` フォルダを名前順ソートした連番です。** 曲フォルダを追加・削除・改名すると UID が丸ごとずれます。1 作目はこのため記録ファイルキーを UID ではなく曲フォルダ名に変えました（[CHECKLIST.md](../guides/CHECKLIST.md)）。2 作目で曲別データを作るときは最初から連番ではないキーを使ってください。

### 💡 1 作目のカスタムタグ注入成功公式 10 行要約

1. **タイミングフック**: ゲームがバニラタグをメモリへ載せる時点（`MusicTagManager.InitAlbumTagInfo`）の Postfix フックを捕まえる。
2. **タグインスタンス化**: 仮想タグの固有識別名称（`tag-muse-dash-test`、タグインデックス `1999`）を持つ `AlbumTagInfo` オブジェクトを新規生成する。
3. **多言語マッピング**: `Korean`、`English` などシステム翻訳辞書（Dictionary）にマッチさせるタグタイトル名称を登録して注入する。
4. **バニラ曲の浅い複製**: メモリポインタの絡まり防止のため既存 `MusicInfo` を `MemberwiseClone()` して仮想曲として複製する。下位オブジェクト `m_MusicExInfo` は参照が共有されるため別途複製する。
5. **仮想曲注入**: 複製した曲へ仮想 UID（`1999-1` から）を割り当て、グローバル曲 DB（`GlobalDataBase.dbMusicTag.m_AllMusicInfo`）へ追加する。
6. **仮想アルバム注入**: 既存 `AlbumsInfo` を複製して仮想アルバム（`1999-0`）を生成し、アルバムリスト（`DBConfigAlbums.m_Items`）へ登録する。
7. **タグ–曲バインディング**: 仮想曲の UID を注入対象である仮想タグの曲リスト（`music_list`）コレクションへ文字列として登録する。
8. **グローバルタグ登録**: 仮想タグ情報を最終グローバルタグ DB に載せ、ソート関数（`AddCustomAlbumTagsSort`）を実行してビルドする。
9. **検索インターセプター迂回**: 曲スクロール時に仮想 UID に対する `AlbumsInfo` 返却フックを設置して Null 例外を防ぎ仮想アルバム情報を返させる。`MusicInfo.albumUidName`/`albumIndex` はゲーム側が読み取り専用の計算プロパティで値を書き込めないため、getter 自体を Prefix で横取りする。曲名・アーティストはローカライズ DB の「行番号」検索（`GetLocalAlbumInfoByIndex`）と `MusicInfo.GetLocal` まで横取りして初めて画面に出る。
10. **内蔵画像オーバーライド**: タブコンポーネント（`AlbumTagToggle.Init`）フックで進入し、DLL リソースから画像バイナリを抽出してタグアイコンを強制オーバーライドする。

---

## 🎮 Phase 3. インゲーム譜面改変パイプライン開放

プレイヤーが仮想曲をクリックしてバトルシーンへ進入するとき、元の譜面の代わりにこちらが用意した BMS データを流し込むパイプラインです。

### 1. ILSpy 分析およびフックターゲット探索
- **検索キーワード**: `SetRuntimeMusicData`、`LoadChart`、`InitializeStage`、`MusicData`
- **目標**: ゲームが純正譜面をランタイムノーツリストへ**組み立て終えた直後**、ノーツ生成器（`NoteSpawner`）がそのリストを読む前の地点を探します。1 作目は `DBStageInfo.SetRuntimeMusicData` の **Postfix** です（Prefix ではない）。ゲームが作ったリストをテンプレートとして使うため「作られた後」でなければなりません。

### 2. 譜面改変メカニズム（1 作目の実フロー、[DBStageInfoExperimentChart.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.cs)）
- 純正リストの `[0]`（アンカー）と `[1]`（ノーツテンプレート）の 2 つを基本テンプレートとして複製しておきます。通常ノーツはこのテンプレートを複製したうえで UID・タイプ・時刻だけ変えて作ります。**ただし、音符（`0003`、タイプ 7）やハート（`0002`、タイプ 6）のような収集型アイテムノーツは通常ノーツテンプレートをそのまま複製すると打撃判定関連フィールドが残って打撃ノーツ（`PERFECT`）として集計されてしまうため（実測: `maxCombo` より `PERFECT` が多くなる）、必ず `NoteDataMananger.instance.GetNoteByUid(uid)` から公式アイテムノーツ行を取得して複製する必要があります**（[DBStageInfoExperimentChart.Resolve.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.Resolve.cs)）。
- **ノーツ速度（1・2・3 速）と同時押し（Double Note）処理**（[NOTE_SPEED_DT.md](../experiments/NOTE_SPEED_DT.md)）:
  - 6 桁 UID `zzxxyy` の `yy`（`01`～`18`）は 3 つ区切りで `(yy - 1) / 3` がレーン・モーション組（偶数の組＝地上、奇数の組＝空中）であり、`(yy - 1) % 3 + 1` が速度（1・2・3）です（シーン切り替え `0004yy` とボス本体 `xx=01` を除く）。
  - 速度 2・3 ノーツはゲームアセットにプレハブ末尾 `_2`・`_3` のみ存在するため（`_1` のままだとプレハブがなくノーツが見えない）、プレハブ名末尾（`GetPrefabVariant`）、`noteData.speed`、地上／空中判定をすべて `yy` の速度に合わせる必要があります。ボス遠距離弾（`xx=06/07/08`）の速度 2・3（`yy=02/03`、`05/06`）はボス発射モーション検索時に速度 1 のキー（`01`/`04`）へ正規化します。
  - ノーツの登場アニメーションは `time - dt` 時点で Spine アクション `in` を再生し、飛行速度は `dt` ではなく `yy` が選んだ Spine アニメーション長（`frames / 30` 秒）が決めます。したがって `dt` は基本的に WAV 定義の `_dt` をそのまま使います（推奨値: 通常ノーツ速度 1=`1.48`、速度 2=`1.28`、速度 3=`1.18`。ホールドは `1.47`/`1.26`/`1.10`、ボス発射体は `0.8`/`0.76`/`0.6`: [HOLD_BAR_LENGTH_DT.md](../experiments/HOLD_BAR_LENGTH_DT.md)）。曲 `info.txt` に `dt를 권장 표로 고치기 = 활성화` があるときだけ推奨表（[BmsDtTable.cs](../../muse%20dash%20test/Bms/BmsDtTable.cs)）で上書きし（`ApplyDtTable`、サンドバッグ・ボス歯車除く）、オフのときは許容範囲外の値のみ警告します（[DT_RECOMMENDED_TABLE.md](../guides/DT_RECOMMENDED_TABLE.md)）。ホールド dt が異なる理由は、ゲームがホールドバーの長さを dt ではなく速度段階の固定時間で描画するためなので、2 作目でもノーツ系列別に dt を別途測り直す必要があります。
  - 同一 tick の地上＋空中同時押し（`ApplyBmsDoubleState`）でも `isDouble`/`doubleIdx` だけを束ね、各ノーツの `dt` と `showTick` は上書きしないことで異なる速度同士の同時押し演出が壊れません。ペアは**通常ノーツ（タイプ 1）同士のみ**組みます。ホールドの頭・尾をペアに入れたらペアごとに `BaseEnemyObjectController.OnControllerAttacked` NRE が出ました（巻き戻し）。
- **シーン背景切り替えがノーツを触らないよう防ぎます**（[NoteIdentityGuardPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/NoteIdentityGuardPatch.cs)、[SCENE_BACKGROUND_SWAP.md](../experiments/SCENE_BACKGROUND_SWAP.md)）。1 作目 `StageBattleComponent.LoadMusicData` はシーン切り替えが有効になると以降のノーツの `noteData`（`uid`、`prefab_name`）と `configData.note_uid` をシーン番号で上書きします。以前は上書き後に復旧する 2 段迂回を使っていましたが、ISIL 分析で `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)` と `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` が `true` なら背景リストだけ登録してノーツ上書きを飛ばすことを突き止め、カスタム曲ではこの 2 つに `true` を返させる方式に変えました（`musicList` 無変形）。2 作目でも「背景を変えるとノーツが変わる」なら変形・復旧より先にこのようなスキップ分岐を探してください。
- リストを `Clear()` してアンカーを戻した後、`BmsParser` が解釈したノーツを `Add` します。続けてダブルノーツ状態を揃え `showTick` 順にソートします。
- **複製関数はフィールドを 1 つずつ手作業でコピーします。** ゲームアップデートでノーツデータにフィールドが増えるとそのフィールドは静かに抜けます。1 作目 6.7.0 照合では `MusicData` 15 個、`NoteConfigData` 27 個、`MusicConfigData` 6 個のメンバーを漏れなくコピーしていました。2 作目ではこの照合を真っ先にやり直してください。
- ノーツ同士は `objId`（1 作目は `short`）で互いを指します。ロングノーツは細かく展開されてノーツ数がすぐ膨らむため上限を監視します。
- ノーツタイプ値はゲーム enum と一致させる必要があります。1 作目 6.7.0 の `NoteType`: 0 None（ボス動作指示用）、1 Monster（通常）、2 Block（歯車）、3 Press（ロング）、4 Hide（ゴースト）、5 Boss、6 Hp（ハート）、7 Music（音符）、8 Mul（サンドバッグ）、9 SceneChange。MOD 側の定数名（`NoteTypes.Boss = 0`）はゲームの `None` に対応するため、名前だけ見て移さないでください。
- このとき、2 作目で新しく追加されたギミックノーツ（例: 3 レーンノーツ、特殊演出ノーツなど）があれば、6 桁 UID 解析規則（[BMS_PARSING.md](../guides/BMS_PARSING.md)）へ該当ノーツ種別コードを分岐処理で載せるだけで済みます。

---

## 🎬 Phase 4. カスタムオーディオ (BGM) およびビデオ (BGA) 乗っ取り

2 作目はグラフィックと演出が進化しているはずなので、背景映像（BGA）対応の可否がモッディングのクオリティを左右します。特に**ソーティング属性（Sorting Layer/Order と Z 軸距離）と再生／同期タイミングを精密に整列・一致させる**ことで安定した演出を容易に完成できます。

### 1. AudioSource 検出および差し替え
- ゲームプレイ中に背景音楽を再生する専用オーディオソースを検索します。
- **ILSpy キーワード**: `MusicAudioSource`、`BgmPlayer`、`BattleBgm`、`AudioManager`
- **動作**: Unity バトルシーン進入時点で該当オーディオソースを奪って停止させた後、`UnityWebRequestMultimedia.GetAudioClip` でディスクの `.ogg` を読み込んでオーバーライドします。

> [!WARNING]
> **オーディオソースを名前で選ばないでください（1 作目 6.7.0 実事故）**:
> 1 作目は名前に "bgm" が含まれる最初の `AudioSource` を選んでいましたが、そのようなソースが `"BGM"` 1 つしかなかったため偶然合っていただけでした。6.7.0 が `AudioManager.m_BgmOneShotSource`（GameObject `"BGM_OneShot"`）を追加するとそちらが先に引っ掛かり、原曲とカスタム曲が重なって聞こえました。現在はゲームが保持している参照（`Singleton<AudioManager>.instance.bgm`）を第 1 優先で使います（[GameBgmSource.cs](../../muse%20dash%20test/Core/GameBgmSource.cs)）。
> **ゲーム参照を使うことで生じる副作用もケアしてください。** 今度はカスタムクリップがゲームと**共有する** BGM ソースに入ります。1 作目は注入時に `loop=true`、`playOnAwake=false` をそのソースへ書き込みバトルが終わっても戻さず、メニュー試聴保護フック（`AudioSource.clip` setter Prefix）も同じソースを見ています。2 作目では共有ソースへ書いた設定をバトル終了時に元へ戻すところまで一括で作ってください。

### 2. 3D Quad メッシュベースのビデオレンダリング移植
- 2 作目でもカメラ構造は大きく変わらないはずです。`Camera.main` 配下に仮想の Quad メッシュ（`VideoBackgroundQuad`）を生成して親子関係を作ります。
- カメラ解像度アスペクト比（`aspect`）とサイズを計算して画面いっぱいのキャンバスを構築し、`VideoPlayer` コンポーネントを付けてディスクの `.mp4` ファイルを Material Override モードで出力します。

> [!IMPORTANT]
> **安定した BGA 出力のためのソーティング属性および Z 軸配置設定**:
> - **ローカル Z 軸位置**: `transform.localPosition` を適切な深度値（例: `25f`）に設定し、カメラのクリッピングプレーン内に安定して収める必要があります。
> - **ソーティングレイヤーおよびオーダー**: 1 作目には `"Background"` ソーティングレイヤーが存在せず、その名前を使うと静かに `Default` になります（2026-12-12 実測）。1 作目は `Default` レイヤー順序 `-22`（シーン背景 -27 以下・フィーバー背景 -23 以下より上、キャラクター影 -21・ペット -20 より下）を使います。2 作目では実際のソーティングレイヤー名と背景・キャラクター層の順番を実行時にまず測ってから決めてください。

> [!TIP]
> **オーディオ–ビデオ同期 — ビデオだけを合わせ、BGM は絶対にシークしません**（[HwaSyncManager.cs](../../muse%20dash%20test/Patches/Media/HwaSyncManager.cs)）:
> - 基準時計はカスタム BGM の `AudioSource.time` であり、BGM がなければ `StageBattleComponent.timeFromMusicStart` です。この時計にビデオ（`VideoPlayer.time`）だけを合わせます（0.1 秒ごとに検査、誤差 `15ms` 超過時に `playbackSpeed` 最大 `±15%` 微調整、`0.5秒` 超過時にシーク、シーク後クールダウン `2秒`・一時停止復帰クールダウン `0.5秒`、ループ映像は境界位相を折り返し）。
> - **行き止まり（1 作目実事故）**: 以前は進行バー（`sldProgress.value`）比率から目標時刻を計算し BGM `time` まで強制調整していました。進行バーがホスト曲長で動くため基準自体が誤っており、ストリーミング Ogg（`streamAudio = true`）をシークするたびにデコーダ再探索ヒッチが発生し、ゲームがノーツ時計として読む `bgm.time` が揺れてノーツがずれました。2 作目でもリズムゲームの音楽時計は読むだけにしてください。
> - **進行バーも別途直す必要があります**（[ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs)）: 1 作目 `PnlBattle.MusicProgressInit` はカスタム `.ogg` がロードされる前に呼ばれホスト曲長で DOTween を作ります。そのためその Tween のセッター（コンパイラ生成メソッド `_MusicProgressInit_b__48_1(float)`）と `StageBattleComponent.GetTimeProgress()` を**カスタム音源長**（音源がないときのみ譜面長へフォールバック）基準の比率へ変えます。セッター名はビルドごとに番号が変わりやすいため、2 作目で最初に壊れるフックと見てください。

---

## 🎯 Phase 4.5. 精度補正 (Accuracy Override) およびリザルト画面 (Victory) 演出改造

1 作目 MOD で発生した最も精密な課題の 1 つは、カスタム譜面プレイ時に**精度が異常計算（例: オールパーフェクトなのに 85.4% と表示）されたり、オールパーフェクト専用バナーが出ない問題**でした。2 作目モッディング時も同じ原理で精度式の不整合が起きるため、これを解決する設計が必要です。

### 1. ILSpy 分析およびフックターゲット探索
- **精度関数検索**: `GetAccuracy`、`GetTrueAccuracy`、`GetTrueAccuracyNew`
- **リザルト画面マネージャー検索**: `PnlVictory`、`VictoryManager`、`OnShowVictory`
- **目標**:
  - 判定スコアが累計されるインゲーム統計オブジェクト（`TaskStageTarget` 系）の精度算出メソッドに **Postfix フック**を掛け、正しいランタイム計算値で上書きします。
  - 曲終了演出の時点へ介入し、判定結果画像とコンポーネントをオーバーライドします。

### 2. 精密精度算出式の設計
2 作目でも判定統計変数群（`Perfect`、`Great`、`Miss`、`JumpOver`/歯車、`EnergyCount`/ハート、`MusicCount`/音符など）はそれぞれ別のフィールドに保管されるはずです。（注意: 1 作目 `TaskStageTarget` にはスコア用 `m_BluePoint` と実際の音符獲得数である **`m_MusicCount`** が別々にあります。初期は `m_BluePoint` を読んでいたため音符ノーツが本来のタイプで判定されると精度が 100% を超えたりずれたりし、`m_MusicCount` へ正して解決しました。）
- **分母スキャン**: 譜面ロード時点でダミー／イベントノーツを除き、実際に判定が発生するノーツを種類別に全数調査して**本物の分母値**を事前集計します。
  - 通常判定ノーツ（単押し、ロングノーツ頭、サンドバッグなど）数量: `TotalStandard`
  - 歯車数量: `TotalGears`
  - ハート数量: `TotalHearts`
  - 音符数量: `TotalBlueNotes`
- **戻り値再補正公式**:
  - **`GetTrueAccuracy()`**（通常ノーツ対象）:
    $$\text{Accuracy} = \frac{\text{Perfect} + \text{Great} \times 0.5}{\text{TotalStandard}}$$
  - **`GetTrueAccuracyNew()`**（全オブジェクト対象）:
    $$\text{Accuracy} = \frac{\text{Perfect} + \text{Great} \times 0.5 + \text{JumpOver} + \text{EnergyCount} + \text{MusicCount}}{\text{TotalStandard} + \text{TotalGears} + \text{TotalHearts} + \text{TotalBlueNotes}}$$
  - **`GetAccuracy()`**（最終表示用）: UI に表示する小数点第 3 位丸め値を返します。

### 3. リザルト画面 ALL PERFECT ゴールドバナー動的注入
- プレイヤーの判定結果が **Great 0、Miss 0、Cool 0、Full Combo（実際の精度 100%）**を満たす場合（`isAllPerfect`）、既存の `"FULL COMBO"` バラ文字画像を非アクティブ化します。
- 新しいテキストオブジェクトを生成し、インゲーム HUD から抽出したアウトラインフォント（例: `LuckiestGuy-Regular`）を適用してゴールド単色（`RGBA(1, 0.85, 0, 1)`）と黒のアウトライン・シャドウが付いた **"ALL PERFECT !"** バナーを生成・配置します。

---

## 🔒 Phase 5. 安全弁の稼働（セーブファイル汚染防止）

仮想曲（`1999-0`）をクリアした際に記録されるスコアとリザルト情報が正規セーブファイル構造に含まれると、後日 MOD を外したときにセーブデータ破損（データパース失敗）エラーを起こす恐れがあります。

### 1. ILSpy 分析およびフックターゲット探索
- **検索キーワード**: `Save`、`Serialize`、`SaveDataManager`、`LocalSave`、`CloudSave`
- **目標**: ゲーム保存コマンドが実行される時点の **Prefix フック**を開通させます。1 作目は `Il2CppAssets.Scripts.PeroTools.Nice.Datas.DataManager.Save()` の Prefix ＋ Postfix です（6.7.0 基準で同クラスに `_Save()`、`FixSave()` もあるため、2 作目では**保存経路が 1 つだけか**先に確認してください）。

### 2. セーブ浄化 (Sanitization)（1 作目実動作、[DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs)）
- 保存直前に `1999-` で始まる項目を取り除きます（`CustomContentIds.IsVirtualContent`）。確認対象: 各データ束のフィールドキー、`Achievement.highest`（ベスト記録）、`Achievement.recentPassLevelData`（直近プレイ）、`easy_pass`/`hard_pass`/`master_pass`（難易度別クリア一覧）。
- **画面用に強制した値も保存直前に元へ戻します。** 1 作目は曲選択画面でロックを解除するため `IsUnlockAllMaster` を強制的に `true` へ変えますが、そのままにするとこの値がセーブに永続保存されます。そのため最初に強制するとき元の値を一度記憶しておき（[UnlockAllMasterGuard.cs](../../muse%20dash%20test/Core/UnlockAllMasterGuard.cs)）、`Save()` Prefix で元の値へ戻してから保存し Postfix で再び強制します（元の `Save` が例外を投げると Postfix がスキップされるため次の曲選択進入時に再度掛かる）。2 作目でも「仮想 UID 削除」だけでなく「表示用に変えた本物のセーブ値を戻す」まで浄化範囲に入れてください。
- **カスタム曲記録はゲームセーブの代わりに MOD 専用フォルダ（`record/`）へ別途書きます**（[CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs)）。2 作目でも「ゲームセーブから消す」と「こちら側に別途残す」をペアで移してください。
- **浄化で防げない経路**: 仮想 UID ではなく**純正 UID でカスタム譜面を叩く場合**です。1 作目はマニフェストの `uid:` で指定した宿主曲を実験モードで選ぶとカスタム譜面を適用する経路（`ExperimentHost`）がありますが、このプレイの記録は `1999-` ではないため浄化対象になりません。2 作目ではこうした経路を置かないか、置くならその記録も塞ぐ必要があります。

---

## 🎨 Phase 6. Spine カスタムスキン注入 (Custom Spine Skin Injection)

2 作目でもキャラクターおよびボス描画に Spine 2D アニメーションが引き続き使われる可能性が 90% 以上です。カスタムスキン注入はキャラクターの 3D メッシュを変えずに個別の `.png` / `.atlas` / `.json` セットを実行時に差し替える中核技術です。

### 1. Spine アセット注入メカニズム (`CustomSkinInjector`)
- **スキンセットフォルダスキャン**: `skin test/character/<set_name>/`（例: `skin test/character/char_3_black/`）およびノーツスキン `skin test/note/<skeleton_name>/` フォルダ（旧フラット配置 `skin test/<set_name>/` フォールバック対応）から個別テクスチャ、アトラス、スケルトン JSON データを検知します。
- **ILSpy 分析およびフックターゲット**:
  - **検索キーワード**: `SpineActionController`、`SkeletonAnimation`、`SkeletonDataAsset`、`CreateRuntimeInstance`
  - **1 作目実方式**（[SkinInjectPatches.cs](../../muse%20dash%20test/Patches/Skin/SkinInjectPatches.cs)、[CustomSkinInjector.cs](../../muse%20dash%20test/Patches/Skin/CustomSkinInjector.cs)）: Spine 初期化関数を触りません。キャラクターオブジェクトが準備される `SpineActionController.Init(int, int)` と `OnControllerStart()` の **Postfix** で、**GameObject 名**（`black_girl_battle(Clone)` 等）により対象を選び、`SpineAtlasAsset.CreateRuntimeInstance` → `SkeletonDataAsset.CreateRuntimeInstance` で作ったアセットを `skeletonAnimation.skeletonDataAsset` へ入れて `Initialize(true)` で再初期化します。6.7.0 でも注入成功ログが残っています。
  - 対象名はダンプから分からないため、`SpineActionController.Awake` Postfix（`SpineActionController_Awake_SkinNameProbe_Patch`）が名前に `battle` を含むオブジェクトをログ出力してくれます。2 作目でもこの探針から移せば対象リストを素早く埋められます。
- **2 作目注意事項**: Spine ランタイムバージョン（例: Spine 3.8 → Spine 4.x）がアップグレードされるとアトラスヘッダおよびメッシュ UV 座標フォーマットが変わり得るため、Spine バージョン整合性を事前に点検する必要があります。1 作目 6.7.0 はまだ 3.8 系列の型名（`ColorTimeline`、`TwoColorTimeline`）を使っています（Phase 7 がこの構造に依存しています）。

---

## 👻 Phase 7. ゴーストノーツアルファ維持および特殊演出 (Ghost Note Alpha Control)

カスタム譜面で透明ノーツ（Ghost Note）や特殊演出ノーツが連打／ホールド中にアニメーションコントローラーによって元の不透明アルファ値へ強制復元される問題が起き得ます。

### 1. ILSpy 分析およびフックターゲット
- **検索キーワード**: `SpineActionController`、`PlayByKey`、`PlayAnimation`
- **目標**: ノーツオブジェクトがアニメーションを再生する `PlayByKey(string actionKey, bool isOverride)` の **Postfix** を捕まえます（1 作目 [GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)）。

### 2. 1 作目で実際に解決した方法 — コードではなくアニメーションデータ
- ゴーストノーツが消える原因は C# コードではなく **Spine アニメーションのアルファキー**でした。ゴーストノーツが飛んでくる間に回るアクションは `in`（アニメーション `in_nor_44`）1 つだけであり、このアニメーションのカラータイムラインがアルファを削ります。
- そのため `actionKey == "in"` かつゴーストノーツ（UID `zzxxyy` の `xx=17`、タイプ 4）のとき、そのアニメーションのカラータイムラインから**アルファキーだけを 1 で上書き**します。移動・スケールタイムラインは触りません。
- `SkeletonData` はプロセス全体で共有されるため、上書き前のアルファを覚えておき設定がオフの曲では元へ戻します。曲別設定はカスタム曲なら `info.txt`、公式曲なら `config.txt` に従います。
- **確認済みの行き止まり**（2 作目で再び掘らないように）: `SetAlpha`、`OnNoteDisappear`、`NoteDisappearLogic` はゴーストノーツに対して呼ばれず、アニメーションを丸ごと差し替えると飛行移動まで消えてノーツが止まりました。アルファフィールドはノーツデータ（`NoteConfigData`/`MusicData`）のどこにもないため譜面注入段階では触れません。
- **解決済みの再進入キャッシュ罠**: バトルを出て入り直すと `SkeletonData` ネイティブインスタンスが新しく作られますが、キャッシュキーをスケルトン名とアニメーション名だけで取ると MOD が「すでに上書き済み」と勘違いし、2 戦目からゴーストノーツが再び透明になりました。キャッシュキーを **`AnimCacheKey(IntPtr DataPtr, string AnimName)`** 構造体で管理（アンロードされたアセットは `PruneUnloadedAssets` で整理）し、バトル開始（`PnlBattle.GameStart`）のたびに `ResetCache()` を呼ぶことで解決しました。2 作目でも最初からネイティブポインタをキャッシュキーに入れてください。
- **同じ `PlayByKey("in")` の場所に 2 つ目のパッチがあります — 遅くスポーンしたノーツの位置補正**（[NoteAnimationSyncPatch.cs](../../muse%20dash%20test/Patches/Battle/Notes/NoteAnimationSyncPatch.cs)）。フレームドロップ直後に `showTick` より遅れてスポーンしたノーツは、ゲームの `OnControllerStart` → `FixSpineAnim()` が遅延分だけアニメーションを早めるべきところ、ISIL で見ると `FixSpineAnim` は `Animator` だけを早め `SkeletonAnimation`（Spine ノーツ）分岐が抜けているためノーツが判定線より右に遅れました。そのため `currentAnimationTime = timeFromMusicStart - showTick` を入れて `ForceUpdateSkAnim` で即時反映します（遅延が 20ms 以下または dt の 85% 以上ならスキップ）。`PlayByKey` はキャラクター・全ノーツが通るホットパスなので 1 行目で `actionKey` で弾きます。2 作目でも「フレームが跳ねた直後だけノーツがずれる」ならエンジンのスポーン遅延補正関数から疑ってください。
- `SpineActionContract` はアルファを制御する装置ではなく**アニメーション一覧をファイルへ落とす読み取り専用探針**です（開発者スイッチでのみ有効化）。上記 `in_nor_44` を見つけたのもこのダンプでした。

---

## 🔄 Phase 8. リアルタイムキャラクター／見た目差し替え (FavGirl & RealTime Swapper) — 🗑️ 削除済み

1 作目の FavGirl リアルタイム見た目差し替え（スキル用キャラクターと見た目用キャラクターの分離、`P`/`O` ホットキー）は
**2026 年 9 月 25 日のアップデートでバニラに正式導入されたため MOD から外しました。** 2 作目でもこの段階はスキップします。
2 作目本編に同じ機能がなくて作り直す必要がある場合は、1 作目の実装をコミット `42440fb` の `Integration/RealTimeSwapper.cs`、`Patches/Fav/FavManager.cs`、`Core/FavSave.cs` で確認できます。

---

## 🎯 Phase 9. 判定強制 (Force Perfect)、オートプレイおよび HUD オーバーレイ

MOD 実演動画の制作、カスタム譜面の難易度テスト、ボットシミュレーションのために判定を精密操作したり画面へキー入力の可視化を描画したりします。

### 1. All-Perfect Parameter Mod ([ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs))
- **2 段階防御構造（1 作目 6.7.0 ISIL 分析で完成）**:
  1. **第 1 段階 — 事前判定テーブル操作 (`StageBattleComponent.InitTimeNodeOrder` Postfix)**: ゲームは曲ロード時に各ノーツの時間軸オフセットごとに判定グレード（`Great`/`Cool`/`Prefect`）を事前ベイクしたリスト（`StageBattleComponent.m_TimeNodeOrders`）を作ります。このテーブルで `result` が `Great(3)` または `Cool(2)` の欄を `Prefect(4)` で上書きします（バトル途中で設定をオンにしたときも即座に現在のテーブルを昇格）。
     - **行き止まり**: 最初はすべての欄で `isPerfectNode = true` もオンにしました。ところがゲームはこの値を「正確な時刻」の目印として使い、ホールド末尾では `LongPressController.OnControllerHit` → `TouchEndResult` が `isPerfectNode` や `isRight` の立った欄でホールドを終了させます。そのため末尾判定ウィンドウの最初の欄でホールドが早く終わってしまいました。ゲームの Perfect 系スキルもこのフラグは触りません。`BlackSkill`（`Character_12`）は欄を作る前に `BattleProperty.hitRangeAddValue` で判定範囲を広げるだけ（`TimeNodeOrderFactory.RangeFixed`）で、`RampageSkill` 等は `TouchResult` で結果値だけを変えます。2 作目でも判定表の構造フラグはそのままにし、結果値だけを変えてください。
  2. **第 2 段階 — ランタイム判定昇格安全網 (`GameTouchPlay.TouchResult` Prefix)**: `Cool(2)`・`Great(3)` の打撃判定コード（`resultCode`）だけを `Prefect(4)` で上書きします（`Miss(1)`・`None`・`JumpOver`・`Fever` など特殊／ミスコードはバニラ維持）。
- **範囲注意**: 1 作目はこの操作とオートプレイ・フィーバー遮断を**公式曲にも**適用します（`config.txt` でオン/オフ）。2 作目がオンライン記録を上げるなら、操作された判定の記録がサーバーへ行かないよう塞ぐ装置を併設する必要があります（Phase 1 警告参照）。

### 2. オートプレイ スキルパッチ (`AutoPlayPatch`)
- **ILSpy ターゲット**: `DBSkill.SetAutoPlay`
- **動作**: ゲームのオートプレイ設定関数を横取りし、MOD 設定ファイル（`forceAutoPlay`）の値で強制上書きします。

### 3. キー入力オーバーレイ & 判定バー UI (`InputOverlay` / `JudgmentBar`)
- Unity の `OnGUI` パイプラインで毎フレーム動的テクスチャスタイル（`airActiveStyle`、`groundActiveStyle`）を描画し、画面下部のハードウェアキー入力状態と判定バーをリアルタイムで表示します。

---

## 💡 要約: 2 作目モッディング全体分析タイムライン
0. **初日**: バックエンド（IL2CPP/Mono）確認 → ダンプ → 1 作目ダンプと比較（Phase 0）。[MD2_TAG_RETARGET_MAP.md](MD2_TAG_RETARGET_MAP.md) の「1 作目フック全一覧」で対応型がある行から印を付ける。
1. **1 週間以内**: `ModReflection` を移植しデータラッパークラス群の変数名の正常バインディングを確認。
2. **2 週間以内**: ロビー UI タグ注入フックを成功させ、「実験モード」カテゴリをリストスクロールへ表示成功。
3. **3 週間以内**: インゲーム進入フックを成功させ、ディスクのカスタム `.ogg` 再生および `.bms` 譜面ノーツを実際のバトルレーンに描画完了。
4. **1 か月以内**: Spine カスタムスキン注入、ゴーストノーツアルファ保存、オートプレイ／判定操作の 2 作目バインディング完了。
