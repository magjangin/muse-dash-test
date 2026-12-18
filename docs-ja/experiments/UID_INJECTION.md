[한국어](../../docs/experiments/UID_INJECTION.md) · [English](../../docs-en/experiments/UID_INJECTION.md) · [日本語](UID_INJECTION.md) · [简体中文](../../docs-zh-CN/experiments/UID_INJECTION.md)

> このドキュメントは韓国語版の翻訳です。

> [!NOTE]
> **このドキュメントは仮想曲 UID 登録機能を最初に設計した際の探索・企画メモです。**
> ここで「提案 / 次の段階 / 検証予定」と書かれている内容は現在ほとんど実装完了しています。
> 実際の現行登録フローは `CustomTagRegistry`（仮想曲/アルバム注入） → `CustomPlaySession`（選択状態追跡） → `DBStageInfo.SetRuntimeMusicData`（譜面注入）の順で動作します。
> 最新構造は [ARCHITECTURE.md](../architecture/ARCHITECTURE.md) と [CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) を参照してください。

**概要**
- 目的：ランタイムにカスタム曲 UID をデータベースへ登録し、UI で選択できるよう処理する手順を整理します。
- **UID 表記について**：下記本文には曲の例として `1999-0` が頻繁に出ます。現行規則では `1999-0` は **仮想アルバム** の UID であり、仮想曲は `1999-1` から始まります（`CustomContentIds.CreateVirtualSongUid`）。初期メモのためそのまま残しているので、曲 UID として読む際は `1999-1` に読み替えてください。

**前提条件**
- `CustomTagPatches.cs` のようなファイルでアルバム/タグを先に注入する必要があります。（参照：[muse dash test/Patches/Menu/Tags/CustomTagPatches.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.cs)）
- Il2Cpp 型（例：`Il2CppAssets.Scripts.Database.MusicInfo`、`GlobalDataBase.dbMusic`、`GlobalDataBase.dbMusicTag`）へアクセス可能な状態である必要があります。

**核心概念サマリー**
- DB 登録だけでは UI の現在選択（`selectedUid`）が自動で埋まりません。
- UI に表示させるには音楽データ（`MusicInfo`）を DB に挿入したあと、パネル（`PnlStage` または `PnlMusicTag`）の選択状態を更新するか、該当パネルに `MusicInfo` インスタンスを直接割り当てる必要があります。
- 単に表示 UID だけ `0-0` から `1999-0` へ変えると UI データが食い違います。リスト/選択 UID は `1999-0` のように見えても、実際参照された `MusicInfo` が依然 `0-0`/`Iyaiya` だと、カバー・タイトル・準備画面・譜面選択が互いに異なる曲を指してしまいます。
- したがって目標は「UID 文字列改ざん」ではなく、ゲームが `1999-0` を実曲として照会できるようになる「正式登録」です。
- これまでの C# パッチとログ基準では、ネイティブフックよりマネージド IL2CPP/Harmony レイヤーで DB 登録ルートを先に掘るのが妥当です。`DBStageInfo.SetRuntimeMusicData` 段階のカスタム譜面/ノーツ再構成はすでに C# で可能なため、残る核心は曲メタデータストアと UI 選択フローを一貫して揃えることです。

**最新実験結論**
- `DBMusicTag.GetShowStageUidByIndex` で `0-0 -> 1999-0` のように戻り UID を変える実験は呼び出し箇所確認には有用でしたが、実際の `MusicInfo` 照会結果までは変えられませんでした。
- `DBMusicTag.GetMusicInfoFromShowMusicUids` 観察結果、`MusicInfo.cover`/`coverName` は読み書き可能でありカバー候補を変える実験も可能です。ただしこれは既存 `MusicInfo` インスタンスを装飾するだけで、新 UID 登録を完結させるものではありません。
- `PnlStage`/`PnlPreparation` テキストは UI コンポーネントレベルで補強パッチにより上書きできます。これも表示補正であり新曲登録の代替ではありません。
- 現行実装は `m_AllMusicInfo` に仮想曲を登録したあと `GetMusicInfoFromAll("1999-0")` 逆照会で同 UID の `MusicInfo` が返ることまで検証します。
- 残る検証範囲は曲選択、準備画面、プレイ進入、リザルト保存遮断まで全フローが同一 UID を一貫して参照するか確認することです。

**手順（要約）**
1. `MusicInfo` インスタンス生成およびフィールド設定
   - `uid`、`name`、`author`、`music` 等必要な属性を設定。
   - 安全な出発点は既存 `MusicInfo` をコピーしてから `uid`、`name`、`cover`、`coverName`、`music`、`noteJson` 等必要な属性を変える方式です。
2. グローバル音楽 DB へ挿入
   - `GlobalDataBase.dbMusic` またはゲームが使う音楽リスト（内部コレクション）へ追加。
   - 成功基準は `1999-0` で照会したときに今作った `MusicInfo` が返ることです。
3. アルバム/タグ連結
   - `GlobalDataBase.dbMusicTag` の `m_MusicUids`/`m_DisplayMusicUids`/`m_AlbumsInfos` と `stageShowMusicList` 等へ `"1999-0"` 追加。
4. UI 選択トリガー
   - 可能手法 A：`PnlMusicTag` の選択 API（またはスクロール/クリックシミュレーション）を呼び出しビューアイテム選択を誘導。
   - 可能手法 B：`PnlStage` インスタンスの内部 `MusicInfo` フィールド（またはプロパティ）をリフレクションで直接設定し `Refresh()` 呼び出し。

**推奨実装（サンプル、簡潔版）**
- ファイル位置提案（当時）：`muse dash test/Patches/UI/CustomUidRegistrar.cs` — 現在は独立ファイルの代わりに `Patches/Menu/Tags/CustomTagRegistry.cs` として実装されており実際には作られませんでした。

サンプルコード（概念的）：
```csharp
// Il2Cpp 型使用例（実際の名前空間/メソッドはプロジェクトに合わせて調整）
var music = new Il2CppAssets.Scripts.Database.MusicInfo();
music.uid = "1999-0";
music.name = "テスト曲";
music.author = "作者";
// 必要な他フィールド設定

// 1) DB 内部リストへ追加（例: reflection で内部 List を探し Add 呼び出し）
var dbMusic = Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusic;
// dbMusic 内部のコレクションフィールド名を確認後 Add/Insert 実行
// 例: dbMusic.m_MusicList.Add(music)  // (実フィールド名要確認)

// 2) タグ/アルバム連結
var dbMusicTag = Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusicTag;
// albumInfo.m_MusicUids または info.m_DisplayMusicUids 等に "1999-0" 追加

// 3) UI 選択強制（例: PnlStage へ直接割り当て）
var stage = UnityEngine.Object.FindObjectOfType<Il2CppAssets.Scripts.UI.Panels.PnlStage>();
if(stage != null) {
    // リフレクションで内部 MusicInfo フィールド/プロパティを探し割り当て
    // その後 stage.Refresh() または関連更新呼び出し
}
```

**テスト手順**
- ビルド後ゲーム起動、`Latest.log` に次のログ行が見えるか確認：
  - `글로벌 데이터베이스에 커스텀 태그/앨범 데이터 등록 완료`（既存）
  - `AddCustomAlbumTagsSort로 커스텀 태그 UID(...) 등록 완료`
  - `PnlMusicTag`/`PnlStage` ログで `selectedUid=1999-0` または `uid=1999-0` 関連出力

**注意事項およびヒント**
- IL2CPP 環境では直接 `new` で Il2Cpp 型を生成したり内部コレクションへ追加する挙動が微妙に異なるため、リフレクションと既存インスタンス複製を組み合わせて安全に実装してください。
- UI 更新はメインスレッド（Unity スレッド）で実行する必要があります。コルーチンまたは `UnityEngine.Object` 関連 API を使ってください。
- 既存の `CustomTagPatches.cs`、`PnlMusicTagPatch.cs`、`PnlStagePatchHelper.cs` のログ出力を参考に、正しいタイミング（パネル初期化直後等）で登録/選択コードを呼んでください。
- UID 改変パッチは診断用にのみ短く使い、正式実装では外す方が安全です。UID だけ変わり `MusicInfo` がそのままの状態は UI 不一致や準備画面誤表示を招きやすいです。
- 外部カバー/音源/プレハブまで完全に新規ロードすべき段階でのみネイティブフックの必要性を再判断します。まず Addressables/AssetBundle/UnityWebRequest のような C# 経路と既存アセットキー再利用可能性を確認してください。

**次の段階**
- この節は初期メモで「実装して差し上げます」と書いていた箇所です。実際の実装は別ファイル `CustomUidRegistrar.cs` なしで `CustomTagRegistry`（＋`Support/CustomTagRegistrySupport.cs`）に入りました（[CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) 参照）。

**UID 関連候補メソッド（コードベースで発見された項目）**
- `Il2CppAssets.Scripts.Database.MusicInfo` アクセサ：`get_uid()` / `set_uid()` — `MusicInfo` の uid を読み書きできます。（初期調査時にリフレクションダンプで確認。そのダンプファイルはリポジトリに残っていません。）
- `GlobalDataBase.dbMusicTag.AddCustomAlbumTagsSort(int)` — カスタムタグ UID をタグソートリストへ登録します。（ファイル：`muse dash test/Patches/Menu/Tags/CustomTagPatches.cs`）
- `GlobalDataBase.dbMusicTag.AddAlbumTagData(int, AlbumTagInfo)` — アルバム/タグデータをグローバル DB へ最終登録します。（ファイル：`muse dash test/Patches/Menu/Tags/CustomTagPatches.cs`）
- `CustomPlaySession.Current.LastKnownMusicUid` — 現在曲 UID を解決する唯一の窓口です（セッション選択 → `PnlStage` → 最後クリック順）。`PnlStage` を直接探る段階は `PnlStagePatchHelper.FindSelectedMusicUidOnStage()` が担います。（ファイル：`muse dash test/Core/CustomPlaySession.cs`、`muse dash test/Patches/Menu/Stage/PnlStagePatchHelper.TextDebug.cs`）
- `PnlStage` / `LongSongNameController` 関連パッチ — UI で `selectedUid` を処理したり強制変更ログを残す箇所です。（ファイル：`muse dash test/Patches/Menu/Stage/PnlStagePatch.cs`）
- `PnlMusicTagPatchLogger.ApplyCustomCellTitle()` — `cell.musicInfo.uid` でセルを識別しタイトルを変更します；セルレベルで UID を検査する好例です。（ファイル：`muse dash test/Patches/Menu/Music/PnlMusicTagPatch.cs`）
- `PnlMusicDiagnostics.ExtractMusicInfo(...)` — パネルオブジェクトから `MusicInfo` を抽出するユーティリティで、UI→データ連動フロー理解に有用です。（ファイル：`muse dash test/Patches/Menu/Music/PnlMusicDiagnostics.Extraction.cs`）
- `DBStageInfoExperimentChart` の UID 処理ロジック — ノーツ/ステージ領域で UID を生成/変換/割り当てする例が存在します。（ファイル：`muse dash test/Patches/Chart/DBStageInfoExperimentChart.cs`）

上記候補は `1999-0` を生成・登録・選択状態にする実装で直接参照または呼び出せるポイントです。文書上段の手順と組み合わせて実装を進めればよいでしょう。
