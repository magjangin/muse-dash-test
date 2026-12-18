[한국어](../../docs/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) · [English](../../docs-en/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) · [日本語](CAST_AND_CUSTOM_TAG_GUIDE.md) · [简体中文](../../docs-zh-CN/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)

> このドキュメントは韓国語版の翻訳です。

# 🎵 キャスト抽象化およびカスタムタグ動的注入ガイド (Cast & Custom Tag Guide)

このドキュメントでは、Muse Dash MOD の**ユニバーサルラッパーパターン（Universal Wrapper Pattern）**と、それを基盤とした**カスタムタグ（実験モード）および仮想曲／アルバム動的注入**システムの構造を説明します。

> 比喩でまず全体像を掴みたい場合 → [比喩で理解する MOD 構造](../getting-started/ANALOGIES.md)

---

## 🏗️ 1. 一目で分かるデータフロー (Master Architecture)

パッチレイヤーとビジネスロジックを分離することで、ゲームアップデート時のコード修正を最小化します。

```mermaid
graph TD
    A[MusicTagManager.InitAlbumTagInfo] -->|Harmony Postfix たった 1 行の代理| B(CustomTagRegistry.RegisterAll)
    B -->|1. 仮想曲を動的生成| C[InjectVirtualSong]
    C -->|原本のシャローコピーおよび MusicInfoWrapper 強型付けプロパティ注入| E[GlobalDataBase.dbMusicTag]
    B -->|2. 仮想アルバムを動的生成| D[ConfigManager 複製および AlbumsInfoWrapper 注入]
    D -->|安全フォールバック生成およびデータ結合| F[GlobalDataBase.dbMusicTag]
    G[PnlMusicOverride / PnlStagePatch など UI パッチ] -->|3. 選択された曲の UI テキスト変調| H[対象 Transform 探索]
    H -->|一致するオブジェクトのみピンポイント取得| I[ModReflection キャッシュバインディング]
```

---

## 💎 2. ラッパーとシャローコピー (Wrapper & Clone)

> この節の概念を比喩で見る場合 → [通訳者](../getting-started/ANALOGIES.md#21-ユニバーサルラッパー--通訳者-) · [うまく動くものコピー](../getting-started/ANALOGIES.md#22-シャローコピー--うまく動くものをコピーして名札だけ差し替え-) · [値札をはがす](../getting-started/ANALOGIES.md#23-購入情報の整理--コピーされた値札をはがす-)

### 2.1 ユニバーサルラッパー (Universal Wrapper)
IL2CPP Interop オブジェクトへ直接バインディングして扱うと、ゲームアップデートのたびにフィールド構造が変わって毎回コードを直す羽目になります。ラッパー層（`Il2CppWrapperBase`）を置けば、モッダーは C# の強型付けプロパティでアクセスでき、ラッパーがリフレクションで Interop オブジェクトのフィールド／プロパティ値を読み書きします。

* **[Il2CppWrapperBase.cs](../../muse%20dash%20test/Patches/Common/Il2CppWrapperBase.cs)**: すべてのラッパーのベースクラスで、リフレクション検索を担当します。
* **[ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)**: ラッパーが使うフィールド検索モジュールです。開発元（PeroPeroGames）が変数名の前に `m_` を付けたり、コンパイル過程でバッキングフィールド（`_k__BackingField`）へ名前が変わったりしても大文字・小文字を無視して探し出し、検索失敗によるエラーを防ぎます。
* **[MusicInfoWrapper.cs](../../muse%20dash%20test/Patches/Common/MusicInfoWrapper.cs) & [AlbumsInfoWrapper.cs](../../muse%20dash%20test/Patches/Common/AlbumsInfoWrapper.cs)**: それぞれ曲情報（`MusicInfo`）とアルバム情報（`AlbumsInfo`）専用のラッパーです。`music`（アセット識別子キー）および `musicName`（UI 専用プロパティ）の動的ラッピングに対応します。
* **[LocalALBUMInfo ローカライズインターセプト (v0.9.2)]**: ゲームエンジンの `MusicInfo.GetLocal(int language)` および `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(int index)` 呼び出しをフックし、仮想曲選択時にカスタム `LocalALBUMInfo(name, author)` を返します。これにより言語パック経路が元の曲名へ戻してしまうのを遮断します。
  > **注意 — インデックス検索は「誰についての質問か」を教えてくれません。** `GetLocalAlbumInfoByIndex` は曲 UID ではなく行番号（`BaseDataObject.listIndex`、`MusicInfoWrapper.listIndex`）だけを受け取り、仮想曲は宿主や別アルバムの曲と同じ行番号を持ちます。そのため無条件で横取りすると**別の曲の名前までカスタム曲名に変わってしまいます**（曲インデックス画面で実測）。現在は `SelectedSongLocalizationScope` が開いている間 — 選択曲 1 曲を描画する区間（`ChangeMusic` 中は `SetAchievementPercent` で先に掴んでおいた `DrawingUid` を優先）— にのみ返答します。詳細は [CODE_REFERENCE.md](CODE_REFERENCE.md) の `CustomTagPatches.Album.cs` 節をご覧ください。
  > **注意 — 手動上書きはまだ除去されていません。** `PnlStage.RefreshDiffUI` Postfix の `ApplyTagTitleForMusicInfo` が依然としてラベルテキストを直接書き込んでいます（成功時は早期リターン）。つまり「ネイティブ UI が自力でカスタム曲名を描画する」ことは**まだ検証されていない状態**です。実測ログ（`26-8-6_22-43-5.log`）でも仮想曲選択中にラベルが元の曲名（`单向地铁 Feat.karin`）を表示した後に Postfix が上書きする区間が観測されています。手動経路を取り除くには、まずその経路をオフにしてラベルが維持されるか再測定する必要があります。

---

### 2.2 シャローコピー (Thin Clone)
カスタム曲オブジェクトを `new` で最初から作ると、内部構造の些細な不一致でクラッシュすることがあります。代わりに、すでに正常動作している元の曲オブジェクトを `MemberwiseClone()` でコピーしたうえで、識別子やタイトルなどのメタデータだけを上書きする方式が安全です。

* **`InjectVirtualSong`**: 元の曲を浅くコピーして内部構造を保持した後、`MusicInfoWrapper` で曲識別子（`1999-1`、`1999-2`、…）とタイトルを上書きします。アルバム自体の UID は `1999-0` のため曲番号は 1 から始まります（`CustomContentIds.CreateVirtualSongUid`）。
* **フォールバックガード (Fallback)**: 曲は原本が見つからなければデフォルト曲（`0-0`）を複製元として使います。アルバムの複製が失敗した場合は一時オブジェクト（`new AlbumsInfo()`）を立てるフォールバックを動かしてクラッシュを防ぎます。

---

### 2.3 商品識別子の整理 (CleanPurchase)
元の曲を複製すると原本の DLC 購入関連属性まで一緒にコピーされ、ユーザーに購入ポップアップが出ることがあります。複製直後にこれらの属性を空にして仮想曲を無料で使えるようにします。

* **独立性の維持**: `CleanPurchaseProperties` は複製物に継承された `needPurchase`、`free`、`pay_ids`、`dlc` 属性のみを整理するため、既存の正規ストアや元の購入記録には影響を与えません。
* **実際に掛かる範囲（ゲーム 6.7.0）**: 名前で探してなければ静かにスキップします。6.7.0 でこれらのメンバーを持つのはアルバム（`AlbumsInfo`）だけなので、`needPurchase`・`free`・`pay_ids` のみが実際に変わります。曲（`MusicInfo`/`MusicExInfo`）には該当メンバーがなく、`dlc` はどこにもありません（2026-09-28 ダンプ照合）。

---

## 🏷️ 3. カスタムタグおよび仮想曲／アルバムの動的注入 (Custom Tag & Registry)

[CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs) クラスはカスタムカテゴリ（実験モード）を動的に移植する一連のシーケンスを指揮します。

1. **タグタブ生成**:
   タグボタンがインスタンス化される時点で MOD が介入し、以下の仕様の仮想タグを登録します。
   ```csharp
   var info = new AlbumTagInfo
   {
       name = defaultName,          // 英語名 "Experiment Mod"（多言語表は CreateTagLanguages にある）
       tagUid = "tag-muse-dash-test",
       iconName = "IconCustomAlbums" // カスタムアルバム専用の基本アイコン
   };
   ```
   タブ名は言語別に定めています（韓国語 `실험 모드`、英語 `Experiment Mod`、日本語 `実験モード`、中国語簡体字／繁体字 `实验模式`/`實驗模式`）。
2. **UI アイコン強制変調 (`AlbumTagToggle_Init_Patch`)**:
   インゲームのタグタブ一覧が描画される際、MOD はタブボタンが仮想タグ UID（`tag-muse-dash-test`）を参照しているか確認します。一致する場合、`ゲームフォルダ/hwa tag image/tag_icon.png` を実行時にテクスチャ（`Texture2D`）へデコードし、タブのアイコン画像フィールドへ上書きします。そのファイルがなければ DLL に内蔵された画像をその場所へ先に取り出しておきます（`EmbeddedResource.EnsureExtracted`）。そのためこのファイルを別の画像に差し替えておけばその画像が使われます。

---

## 🚨 4. パッチヘルスチェックと自動ダンプ

> 比喩説明 → [点検センサー](../getting-started/ANALOGIES.md#31-パッチヘルスチェック--起動するたびに回る点検センサー-)

ゲームアップデートによりフック対象メソッド（`InitAlbumTagInfo`）のシグネチャや位置が変わると、パッチが失敗して MOD が止まることがあります。これを防ぐため、MOD ロード時点でフック対象の有効性を自己診断します。

* **検知および自動ダンプ**: `InitAlbumTagInfo` メソッドが見つからなければ、`MusicTagManager` クラスの `Init` で始まる全メソッド情報を `hwa/tag_manager_dump.txt` ファイルへ出力します（`PatchHealthCheck.DumpInitMethods`）。
* **復旧ヒント**: モッダーはこのダンプファイルから変わったメソッド名を探してコードを即座に更新できます。

---

## 🛠️ 5. 拡張および改変開発者ガイド (Developer Extension)

### 5.1 新しい仮想曲を追加したいとき
**コードを直す必要はありません。** 仮想曲は `hwa` フォルダの曲フォルダ一覧から作られます。[CustomTagRegistrySupport.cs](../../muse%20dash%20test/Patches/Menu/Tags/Support/CustomTagRegistrySupport.cs) の `BuildAndInjectVirtualSongs` が、`HwaResourceManager.GetVirtualUids()` の返す UID（`1999-1`、`1999-2`、… — フォルダ並び順）ごとに曲を 1 つずつ注入します。曲フォルダを追加してゲームを再起動すれば「実験モード」タグタブに現れます。フォルダ構成と `info.txt` の書き方は [CUSTOM_CHART_GUIDE.md](../guides/CUSTOM_CHART_GUIDE.md) をご覧ください。

タイトル、アーティスト、レベルデザイナー、難易度は曲フォルダの `info.txt` から読み、なければ `화영왕 <番号>` とデフォルト難易度で埋めます。

コードを直接扱いたい場合、仮想曲 1 つを作る関数は以下のシグネチャです。**呼び出し箇所は `BuildAndInjectVirtualSongs` 内のループ 1 か所だけなので、UID をハードコードした呼び出しを新しく増やさないでください。** そうするとフォルダ順ベースの UID と衝突します。

```csharp
internal static void InjectVirtualSong(
    MusicInfo originalInfo,   // 複製元 (info.txt の元の曲、見つからなければ 0-0)
    string uid,               // "1999-N"
    string name, string author, string levelDesigner,
    int diff1, int diff2, int diff3, int diff4, int diff5,
    List<string> musicList);  // 登録された UID がここに溜まります
```

> **カバー・音源・ノーツ JSON は指定しません。** 仮想曲は `originalInfo` のシャローコピーであるため、`cover` / `music` / `noteJson` アセットキーを複製元からそのまま受け継いで既存アセットを再利用します。実際の音源・譜面・カバーは曲を開始する時点でそれぞれ別に差し替えます（BMS は `DBStageInfo.SetRuntimeMusicData` Postfix、音源は BGM ホットスワップ、カバーは UI パッチ）。詳細は [UID_INJECTION.md](../experiments/UID_INJECTION.md) を参照してください。

その後 `build.bat` でビルドしたなら、ゲームフォルダの `Mods` に DLL が実際にコピーされたか確認してください（[CHECKLIST.md](../guides/CHECKLIST.md)）。曲フォルダを追加しただけならビルドは不要です。
