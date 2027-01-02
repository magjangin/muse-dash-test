[한국어](../../docs/guides/CHECKLIST.md) · [English](../../docs-en/guides/CHECKLIST.md) · [日本語](CHECKLIST.md) · [简体中文](../../docs-zh-CN/guides/CHECKLIST.md)

> このドキュメントは韓国語版の翻訳です。

# 変更・リリースチェックリスト

コードを修正したりリリースを上げたりする前に目を通す一覧です。
各項目には **実際にこのリポジトリで事故が起きた箇所** のみを収めています。一般論は入れません。
括弧内はその項目が生まれた理由であり、根拠がなくなったら項目も削除してください。

---

## 1. コードを修正するとき

- [ ] **ゲーム原本フィールドを上書きする前にそのフィールドの用途を確認したか？**
      表示用の値でアセットキーを上書きしないこと。`MusicInfo.music` はタイトルではなく音源アセットキー（`iyaiya_music`）であり、
      画面に出るタイトルは `MusicInfo.GetLocal` と `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex` のフックが答えます。
      （v0.9.2〜v0.9.5：`music` を表示タイトルで上書きして `PnlBattle.MusicProgressInit` が NRE。コミット `6025537`）
      名前だけ見て判定フラグを直さないことも同様。`TimeNodeOrder.isPerfectNode` は「パーフェクト判定」ではなく
      「正確な時刻」表示であり、ホールド末尾ではホールド完了信号です（`LongPressController.TouchEndResult`）。
      （2026-10-25：強制パーフェクトが全スロットに `true` を立ててホールドが末尾判定窓の最初のマスで早期終了した）

- [ ] **名前を変えたとき、値を入れたフィールドだけでなく、画面が読むローカライズ照会まで確認したか？**
      覚え方：**「曲はネーム、アルバムはタイトル、画面はローカル。」** 元の値は曲が `MusicInfo.name`、アルバムが `AlbumsInfo.title` ですが、
      画面は `MusicInfo.GetLocal(言語).name` と `DBConfigLocalAlbums.GetLocalTitleByIndex(番号)` を読みます。
      `LocalALBUMInfo`・`DBConfigLocalALBUM`（大文字の `ALBUM`）はアルバムではなく**曲**の翻訳で、その行番号は `musicIndex` ではなく `listIndex` です。
      直した後はゲームの言語を切り替えてください。ログは新しい名前なのに画面が古い名前なら、まずローカライズを疑います。
      （2026-08-12：アルバムの `title` は正しいのにパック名がデフォルトパッケージになった。2026-10-23：`musicIndex` を行番号とみなし、別の曲のタイトルが出た）

- [ ] **アップデート耐性としてリフレクションへ逃がす際、失敗デフォルト値が判定を「真」にしないか？**
      `ModReflection.GetInt` のデフォルトフォールバックは 0 です。「Great 0・Miss 0 なら AP」のように 0 が即合格となる判定にそのまま使うと、
      メンバー名が変わるアップデートの日にすべてのフルコンボが AP になります。このような場所には `-1`（`AccuracyMath.UnreadableJudgeCount`）を渡し
      読めなかった値は不合格として扱ってください。保存する値だけ別途 0 に変換します（`AccuracyMath.CountForRecord`）。
      （2026-11-29 監査 17次：`m_GreatResult`/`m_MissResult` 直接アクセスを `GetInt` に変えた際フォールバック 0 が AP 判定3箇所に入った。監査 18次で判定を `VictoryDataCache.IsAllPerfect` の1箇所へ集め -1 に変更）

- [ ] **原因を計測で確定したか？** 症状から原因を断定しないこと。
      修正後は修正前/後のログを **同じシーケンス位置** で対照して確認します。

- [ ] **ストリーミング `AudioClip` を差し替え直後に `Destroy` していないか？**
      `streamAudio = true` クリップは FMOD 非同期ストリーマーがバッファを読んでいる最中に破棄されると `0xc0000005` で落ちます。
      押し出されたクリップはメニュー（`HwaMenuBgmController`）とバトル（`HwaBattleMediaController`）の双方で退役リストへ入れ、猶予（`RetireGraceSeconds`、3秒）後に解放します。
      また `MelonCoroutines.Stop` は C# イテレータの `finally` を実行しないため、コルーチン内部の `UnityWebRequest` は静的参照で追跡し停止時に明示的に `Abort()`/`Dispose()` します。
      だからといってフルデコード（`streamAudio = false`）へ逃げないでください。`GetContent` が曲全体をメインスレッドで展開し
      曲長に比例して固まります。`compressed = true` はこのゲームビルドでは効果がありませんでした。
      （`8351e5c`：曲選択ホイール急回転クラッシュをフルデコードで回避 → 2026-11-12：ホイールを止めるたび 316〜450ms カクつき。
      ストリーミング＋猶予解放で `getContent` 0〜1ms、急回転・バトル往復実機確認。2026-11-29 監査 17次でバトル BGM 3秒猶予と `activeMenuRequest` 明示解放を補強）

- [ ] **IL2CPP パッチの罠を踏んでいないか？**
      `private` + `out` の組み合わせや `virtual` メソッドへのパッチはログ1行なくネイティブクラッシュします。
      1行だけのセッターはインライン化されフック自体が掛かりません。パッチヘルスチェックが緑でも実行は保証しません
      （対象が存在するという意味であり、パッチが掛かったことも実行されることも意味しません）。
      パッチ本体が現在のゲームビルドでコンパイルできるかは起動時に `PatchInstaller` が別途確認し、
      通らないクラスは掛けずに `[PatchInstaller]` 警告を残します。
      逆に **赤信号は今は信じて構いません。** 以前はヘルスチェックがクラスレベル属性のみ読んでいたため
      `[HarmonyPatch(typeof(X))]` + メソッドレベル `[HarmonyPatch("M")]` 形式を `X.Normal 解決失敗` と誤診し、
      無印 `[HarmonyPatch]` クラスは合計数からすら抜けていました。2026-08-28 に修正しました。

- [ ] **IL2CPP 値型フィールドに `a.b.c = x` で直接書き込んでいないか？**
      `MusicData` / `NoteConfigData` / `MusicConfigData` はすべて値型（`: ValueType`）であり、
      Il2CppInterop が作る getter は親を指すのではなく **`il2cpp_value_box` で新しいボックスにコピーして** 返します（`MusicData.get_noteData` → `new NoteConfigData(il2cpp_value_box(...))`）。
      そのため `note.noteData.id = x` は一時ボックスにのみ書かれ **静かに捨てられます。** コンパイルも通り例外も出ずログも残りません。必ずローカル変数で受け取って修正し setter で書き戻してください。

      ```csharp
      var nd = note.noteData;   // コピー
      nd.id = newId;
      note.noteData = nd;       // ← これがないと上の行は無意味
      ```

      同じ理由で `note.noteData != null` 類の null ガードは **常に真** です（ボックス化 getter は null を返せません）。そのガードを信じて防御したと思わないでください。
      リストから取り出したノーツもコピーなので `list[i] = note` の書き戻しが別途必要です。
      （2026-08-28：`MoveNote`・`SortBmsNotesByShowTick`・`ApplyTransformedFields` の4箇所で `noteData.id` / `configData.id` / `configData.note_uid` の書き込みが消失していました。いずれも正しい write-back のすぐ隣の行でした）

- [ ] **IL2CPP オブジェクトをリフレクションで深く走査する診断を有効のまま残していないか？**
      危険なのはパッチだけでなく **読み取りだけのプローブもプロセスを飛ばします。**
      （2026-08-20：`SceneZzTransformTracker` の診断ダンプがノーツの多い曲でゲームを落としました。`objCtrls` 501個をリフレクション深さ2まで辿り `SpineActionController.m_MusicData` を読む途中で **193番目でプロセスが消滅** し、ログに終了行すら残りませんでした。）
      診断は **規模サマリーまで** に留め（個数・分布）、オブジェクト別詳細ダンプは入れないでください。どうしても必要ならデフォルトオフにし、オンのままコミットしないでください。

- [ ] **カスタム曲データを uid で紐づけていないか？その uid はフォルダ連番だ。**
      `CreateVirtualSongUid(i)` の `i` は `hwa` フォルダを名前順ソートした **インデックス** です。曲フォルダを追加・削除・改名すると uid が丸ごとずれます。uid だけをキーにすると **他曲のデータが付きます。**
      （2026-08-20：319ノーツ譜面の FC/AP 記録が43ノーツの新譜面のハイスコアとして表示されました。）
      **キーは連番ではないもので取り（記録は曲フォルダ名 → `ResolveRecordKey`）、何のデータかを併記して読込時に照合してください（記録は BMS ハッシュ → `ChartFingerprint`）。** 両者は防ぐ事故が異なります — 前者は連番ずれによる他曲への誤付与を、後者は同フォルダ内で BMS のみ差し替えた際に古い記録が残るのを防ぎます。

- [ ] **難易度を読む場所がメニューかバトルか？**
      `DBBattleStage.selectedDifficulty` はバトルシーン準備時にのみ埋められ、メニューではタブを変えても前回バトルの値のままです。
      メニューは `ResolveSelectedDifficulty`、バトルは `ResolveBattleDifficulty` を使ってください。
      （2026-11-05：難易度別譜面を入れた際、他タブの記録が見え得るコードが露呈しました。）

- [ ] **カスタム曲の新難易度を宿主にない難易度まで踏んでみたか？**
      宿主 `0-4`・`0-0` には Master がありません。ゲームが `<song>_map3` を探して NRE を出し紫色画面で止まりますが、MOD ログには何も残りません。宿主にある難易度だけ確認すると見落とします。
      （2026-11-05 Android 実測。`BmsHostMaps` がある難易度のアセットで代替します。）

- [ ] **機能をオフにするゲートを「使う側」だけに付けていないか？**
      このリポジトリは機能をオフにする窓口が3つあります — `config.txt`、MelonPreferences、そしてその両方を読む `FeatureGuard`。
      **消費側（描画・適用）にだけゲートを付け、生産側（Harmony フック）をそのままにすると、オフ状態でデータだけが溜まり続け解放コードは永遠に動きません。**
      整理コードを消費側の early return **の後ろ** に置いていると特に危険です。
      （2026-08-28：`JudgmentBar.RegisterHit` が `GameTouchPlay.TouchResult` フックからゲートなしで呼ばれる一方、期限切れ整理は `DrawJudgmentBar` の `if (!showBar) return;` の **次の行** にしかありませんでした。）
      リストを増やす箇所が1つなら **減らすコードも同じ場所** に置く方が安全です。

- [ ] **ゲームオブジェクトを名前部分一致で選んでいないか？ゲームが参照を持っているならそれを使え。**
      ゲームアップデートが似た名前のオブジェクトを新しく作ると静かに誤った方を掴みます。
      （2026-09-26：ゲーム 6.7.0 が `AudioManager.m_BgmOneShotSource`（GO `BGM_OneShot`）を追加し、名前に "bgm" を含む最初のソースを選んでいたバトル BGM 注入がそちらを掴んで原曲とカスタム曲が重なって聞こえました。`AudioManager.bgm` を直接使うよう修正し、メニュー BGM も同じ参照を使う `GameBgmSource` へまとめました。）ゲームが更新されたら `SignatureDumper` で新規ダンプし過去ダンプと比較するのが原因特定の最短経路です。

- [ ] **ゲーム UI に新しい文字を貼る際、マスクとキャンバス順を確認したか？**
      「コードは動いて例外もないのに画面に出ない」なら大抵この2つです。ゲームテキストの子として貼るとそのテキストを包む `Mask` 外で切り抜かれ、別親へ移すと後から描かれるネストされた `Canvas`（`sortingOrder` が大きい側）の下に敷かれます。貼る対象の祖先パスを `[Mask]`/`[Canvas order]` までログに1度出して確認してください。
      選曲ヘッダのようにゲームシーンに直接入っている UI はアセットバンドルにないためログ以外に確認手段がありませんでした。
      （2026-09-27：隠し譜面解禁ガイドが2度見えませんでした。1回目は `TxtArtist` の子だったため `ImgArtistMask` で切られ、2回目は `PnlStage`（order 2）へ移したらヘッダ `Info`（order 4）の下に隠れました。位置は2回とも合っていました。`HiddenUnlockGuide.Placement.cs` 参照。）

- [ ] **ワールドレンダラーのソーティングレイヤー名がこのゲームに実在するか？**
      存在しない名前を `sortingLayerName` に入れると例外なく `Default`（ID 0）に入ります。オーダー値はその `Default` 内で比較されるため、「後ろに送った」と信じたオブジェクトがキャラ層を覆うことがあります。ランタイムでレンダラーの `sortingLayerName` を読み直し、覆ってはならない層（キャラ影 -21、ペット -20）と覆う層（シーン背景 -27 以下）の順序を測って決めてください。
      （2026-12-12：BGA クアッドが `"Background"`/-17 だったがゲームにそのレイヤーがなく `Default`/-17 になりペット・影を隠した。-22 に修正）

- [ ] **別ノーツを複製して新種のノーツを作る際、判定フィールドまでその種類の公式値に揃えたか？**
      `NoteConfigData` は uid・type を変えただけではそのノーツになりません。判定範囲・スコア・ダメージ等のフィールドが複製元の値のまま残ります。公式行は `NoteDataMananger.instance.GetNoteByUid(uid)` で取得します。
      （2026-10-23：カスタム音符・ハートを通常ノーツ複製で作ったため、取得アイテムではなく打撃判定として集計されました。`neon` AP が PERFECT 888 / 最大コンボ 863。直した後には精度計算が取得音符数を誤ったフィールド `m_BluePoint` から読んでいたことが判明 — 正しくは `m_MusicCount`。）

- [ ] **実測が「値が同じだった」だけなら、偶然同じだった可能性を消したか？**
      2つの候補が一度同じ値を出したからといって一方を出典と断定しないこと。値が分かれる条件で見直すかゲームコード（ISIL）を読んで確定してください。ISIL は `Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil` で30秒ほどで出ます。
      （2026-08-06 実測でローカライズ照会 index=4 が musicIndex=4 と一致したため出典を musicIndex と決めたが、実際の出典は `BaseDataObject.listIndex` でした。仮想曲が7曲に増えると 23 vs 10 に分かれ選曲画面下部に原曲タイトルが出ました。2026-10-23 ISIL で確認し修正。）

- [ ] **カスタムスキン（Spine）倍率慣行を守ったか？** スキンファイルは原本の ½ 座標、MOD は原本 `scale` × 2 で読み込みます。
      スキン読込コードを新規作成したり倍率を直したりする際「原本と同じ倍率」に変えないでください。変えるならキャラ・ノーツを一緒に変えます。
      （2026-11-11：ノーツスキンを原本倍率 0.005 で読んだところ半サイズで出ました。[CUSTOM_SKIN_GUIDE.md](CUSTOM_SKIN_GUIDE.md)）

- [ ] **ゲームアセットをランタイムで新規生成して差し替える際、原本マテリアル（シェーダー・属性）を引き継ぎ破棄時に下位リソースまで解放したか？**
      テクスチャだけ変えるつもりでも新しいアトラスをシェーダー名1つで作ると原本マテリアルの効果が丸ごと抜けます。
      原本 `AtlasAssetBase.PrimaryMaterial` を `SpineAtlasAsset.CreateRuntimeInstance(…, Material, …)` へ渡してください。
      同じセットでもオブジェクトごとにマテリアルが異なる場合（本体/分身）はキャッシュキーを分けます。
      また `HideFlags.DontUnloadUnusedAsset` を付けた `SkeletonDataAsset` を破棄する際は `Destroy(asset)` だけ呼ぶと下位 `Material`・`Texture2D`・`SpineAtlasAsset`・`TextAsset` が VRAM に永久リークします — 必ず `CustomSkinInjector.DestroyRuntimeAsset` を使ってください。
      **破棄タイミングも見てください。** ノーツはプーリングされて同バトルで再利用されるため、バトル中に差し替えた古いアセットは画面ノーツがまだそのマテリアルで描いています。即時破棄せずシーン遷移まで遅らせます（`NoteSkinInjector.RetiredAssets`）。
      （2026-11-20・2026-11-29 監査 17次・18次で修正。）

- [ ] **セーブ浄化が「キー」だけでなく「値」で指す仮想コンテンツも捕捉するか？**
      仮想曲 uid がフィールド名（キー）に入った場合だけ消すと、`Account.SelectedAlbumTagIndex=1999` のように **値** で指すものが残ります。
      MOD はその値を Prefix で回避して正常に見えますが、MOD を外すとバニラが起動直後から壊れます。MOD を抜いたバニラで1度起動してみてください。
      （2026-11-20：バニラで `RefreshStageDisplayMusics(1999)` NRE により選曲画面が空のまま停止。`SaveSelectionGuard` 追加）

- [ ] **譜面・設定ファイルから読んだパスを `Path.GetFileName*` だけで切っていないか？**
      .NET の `Path` は **実行中 OS の区切り文字のみ** を見ます。譜面は Windows で作られ `#WAV` 値が `フォルダ\ファイル.wav` ですが、Linux・Android では `\` が区切り文字ではないためフォルダ名までファイル名に残ります。`'\'` と `'/'` を直接切り出してください。
      （2026-11-23：`BmsWavParser.ParseWavName` が ubuntu CI で UID を読めずテスト23件が失敗。）

- [ ] **ユーザーが作成したテキストファイルを UTF-8 固定や単純順次フォールバックだけで読んでいないか？**
      メモ帳「ANSI」（CP949）や日本 BMS（Shift-JIS）で保存されたファイルは UTF-8 で読むとハングル・日本語が置換文字に化け、ハングルキーは静かに無視されます。
      また CP949（UHC）バイト範囲は Shift-JIS 仮名・漢字の大部分を稀少拡張ハングルとして含むため、単純順次フォールバックだけでは日本語 Shift-JIS BMS が文字化けハングル（`"긡긚긣"`）として読まれます。
      必ず文字群スコア判別入りの `TextFileDecoder.ReadAllText` を使ってください（BOM → 厳格 UTF-8 → CP949 vs Shift-JIS 文字群スコア比較）。

- [ ] **`FileSystemWatcher`・`Threading.Timer` を使うならエラーイベントとコールバック重複を処理したか？**
      ウォッチャーは `Error` を受けないとバッファ溢れ時の変更がログなしで消えます。`Threading.Timer` は前回完了前に `Change` すると別スレッドで重複実行されます。
      （2026-11-25 監査 9次：`HwaResourceManager.Watcher` で対処。）

- [ ] **新規ソースファイルを `docs/architecture/CODE_REFERENCE.md` 第12節に書いたか？**
      CI が `tools/check-code-reference.ps1` で確認し、漏れていると失敗します。
      （2026-11-25：ソース161個中73個が未記載だった。）

- [ ] **元処理をブロックしたなら代替品を入れたか？**
      ゲーム動作を横取りして遮断するときは「埋めるものがあるときだけ止める」。止めて空のままにするとその箇所が死にます。

- [ ] **遮断条件に `-1` のような「現在のもの」標識値を入れていないか？** 標識は元処理が実値へ変換して使うため、その実値を解いてから遮断してください。
      （2026-11-27：`RefreshStageDisplayMusics` パッチが 1999 NRE を防ごうと `-1` まで止め、ALL タグが0曲のままになっていた。`TagRefreshRules`。）

- [ ] **装飾用 `Regex` のタイムアウト例外が呼び出し元（譜面パース）まで上がらないか？**
      `Regex` に `matchTimeout` を与えるとタイムアウト時に `RegexMatchTimeoutException` を投げます。タイトル整形のような装飾段階でこれが漏れると BMS パース全体が失敗し曲が丸ごと落ちます。
      制限は余裕をもって（1秒）置き、置換は `try` で囲んでタイムアウト時は原文を返してください。
      （2026-12-09 監査 44次：100ms 制限が CI でタイムアウトし1秒＋原文フォールバックへ修正、v0.17.34。）

- [ ] **打撃・フレーム・ノーツごとに呼ばれるフックの `catch` が例外ごとにスタック全体を残していないか？**
      本体を `try` で囲んだフックは自ら例外を飲み込むため `FeatureGuard` の失敗スロットリングが効きません。ゲームアップデートで毎回投げるようになると打撃ごとのログ I/O 自体がラグになります。
      `ModLogger.ErrorOnce(key, ...)`/`WarningOnce(key, ...)` を使ってください（初回1回のみ Error/Warning、以降は Verbose 1行）。

---

## 2. ビルド・配布

- [ ] **`Mods` フォルダを目で確認したか？**
      `[AutoDeploy] Successfully deployed` は **実際にコピーされたときのみ** 出ます。失敗すると `배포 실패` 警告が出ます。それでも AGENTS.md の要求通りビルド後に DLL がそのフォルダに実際にあるか直接確認します。

      ```bash
      ls -la "H:/muse dash hwa/Mods/"
      ```

- [ ] **`Mods` フォルダに DLL が1つだけか？**
      MelonLoader はフォルダ内の `.dll` をすべてロードします。名前違いの同一 MOD が2つあると Harmony パッチと仮想曲登録が重複します。

- [ ] **コミット前 `git diff --stat` で1ファイル丸ごと変更になっていないか？**
      数行直しただけなのに数百行変更になるなら改行コードが壊れています。`git ls-files --eol` で `i/-text` になっていないか見てください。
      （2026-11-09：`CR CR LF` 混入で963行 diff になった事例あり。）

- [ ] **`AssemblyName` に空白を入れていないか？**
      **GitHub はリリース添付ファイル名の空白をドットに自動変換します。** ハイフン（`muse-dash-custom-chart`）は変換されないためリリースアセット名とビルド成果物名が常に一致します。**名前を触ることがあっても空白は入れないでください。**

- [ ] **リリースに上げる成果物は `-c Release` でビルドしたか？**
      Debug は `DEBUG` 定数が定義され最適化がオフになります。`DebuggableAttribute` で Release（`01-00-02-00-...`）を確認できます。

      ```bash
      dotnet build "muse dash test/muse dash test.csproj" -c Release
      ```

---

## 3. 実行検証

- [ ] **ログの `[ERROR]` を確認したか？** この1行が今回のバグを見つけたすべてです。

      ```bash
      grep -c "\[ERROR\]" "H:/muse dash hwa/MelonLoader/Latest.log"
      ```

- [ ] **フォールバック経路も実際に踏んでみたか？** ← 最もよく抜ける項目
      正常経路だけ確認するとフォールバックは誰も踏みません。最低でも下記2状態を各1プレイ確認します。

      | 状態 | 作り方 | ログで確認 |
      | --- | --- | --- |
      | 正常（アルバムあり） | hwa フォルダに BMS がある曲 | `주입 시도 === sourceUid=0-4` のような実際の元曲 |
      | フォールバック（アルバムなし） | hwa フォルダを空にするか BMS なしスロット選択 | `원본 곡을 찾지 못하여 기본 곡(0-0)으로 폴백` |

      **選曲画面まで見て終わらないこと。** バトルへ実際に突入して初めて `StageBattleComponent.InitData` → `PnlBattle.GameStart` → `MusicProgressInit` 経路が回ります。

- [ ] **カスタム曲バトル開始時にずれた音が聞こえないか？** ログに `레디·고 감지, 커스텀 미디어 주입을 시작합니다` があるはずです。
      `FixedOffset` は `FixedMusicOffset` をインライン化するためフッキングは両方必要です。

- [ ] **観察用 Postfix ログが出力されたか？**
      元メソッドが例外を投げると Harmony Postfix はスキップされます。そのため **「あるべきログがないこと」が例外のサイン** です。
      例：`[ProgressBarPatch] sldProgress 슬라이더 감지됨` が見えなければ `MusicProgressInit` が例外を投げています。

---

## 4. リリース前

`.\tools\release.ps1`（検証のみ）→ `.\tools\release.ps1 -Publish`（タグ・GitHub リリース）が下記最初の2項目とバージョン・CHANGELOG 一致を自動確認します。公開前に `ModInfo.Version` と `CHANGELOG.md` の `## [<バージョン>]` 項目を合わせて上げてください。残りの項目は引き続き手動で確認します。

- [ ] **`git fetch origin` 後に ahead/behind を確認したか？**（複数クローンで作業するため実際に分岐したことがあります）

- [ ] **CI が緑か？** `gh run list --limit 3`。ローカルテスト通過だけ見ないでください。

- [ ] **タグがそのコミットを本当に含んでいるか？** 日付順 ≠ 包含関係です。

      ```bash
      git tag --contains <コミット> --sort=creatordate
      ```

- [ ] **リリースノートの影響範囲を `--contains` 結果で書いたか？** 記憶や日付で書かないこと。

- [ ] **アセット再アップロード時に既存ファイルを確認したか？** `--clobber` は既存アセットを置換しダウンロード数を 0 に戻します。

      ```bash
      gh api repos/magjangin/muse-dash-test/releases/tags/<タグ> --jq '.assets[] | {name, size, updated_at, download_count}'
      ```

---

## 5. ゲームアップデート後

起動ログに `[GameVersion] 게임이 …으로 업데이트되었습니다` 警告が見えたらこの節から確認します。

- [ ] **`[PatchInstaller]`/`[PatchHealth]` 警告を先に読んだか？** 対象が消滅したパッチはここに名前が出ます。
- [ ] **警告がなくても動作が変わった可能性があると見たか？** 6.7.0 はメソッドを消さず `BGM_OneShot` ソースを新設し、警告1つなくバトル BGM が重なりました（第1節「名前部分一致」項目）。`SignatureDumper` で新規ダンプし過去ダンプと比較してください。
- [ ] **実機検証を終えたあと `GameVersionCheck.VerifiedGameVersion` と [AGENTS.md](../../AGENTS.md) 引き継ぎ要約第1項のバージョンを一緒に上げたか？**
      MelonLoader を上げたなら `GameVersionCheck.VerifiedLoaderVersion` も一緒に上げます。`GameAssembly.dll` サイズ指紋（`VerifiedGameAssemblySize`）も合わせて更新します。

---

## 関連ドキュメント

- [LOGGING_AND_TROUBLESHOOTING.md](LOGGING_AND_TROUBLESHOOTING.md) — ログの読み方とログ別意味
- [CUSTOM_CHART_GUIDE.md](CUSTOM_CHART_GUIDE.md) — hwa フォルダ構成（フォールバック経路テスト用状態を作るとき）
- [CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) — ラッパーパターンと仮想曲注入構造
