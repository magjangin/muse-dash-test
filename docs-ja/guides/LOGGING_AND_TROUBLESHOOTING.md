[한국어](../../docs/guides/LOGGING_AND_TROUBLESHOOTING.md) · [English](../../docs-en/guides/LOGGING_AND_TROUBLESHOOTING.md) · [日本語](LOGGING_AND_TROUBLESHOOTING.md) · [简体中文](../../docs-zh-CN/guides/LOGGING_AND_TROUBLESHOOTING.md)

> このドキュメントは韓国語版の翻訳です。

# ログとトラブルシューティングガイド

このドキュメントは、MOD が出力するログをどのように読み、問題が発生した際にどこから確認すべきかをまとめたガイドです。

## まず見るべきログ

実験中に最も先に確認すべきログは以下です。

```text
[PatchInstaller] 패치 클래스 N개를 적용했습니다.
[PatchHealth] 패치 대상 N개 전부 정상 해석되었습니다.
모드가 로드되었습니다.
[Config] 설정 적용 | 활성 옵션: 판정바, 시네마, ...
[CustomSong] 커스텀 곡 N곡 로드 완료 (채보 M곡)
[Chart] 커스텀 곡 주입 ▶ 「제목」 (uid, 폴더: 폴더명) | Master | 채보: chart.bms (N노트)
[Media] 레디·고 감지, 커스텀 미디어 주입을 시작합니다 ▶ 「제목」 (uid, 폴더: 폴더명)
[Media] 배틀 BGM 주입 ▶ 「제목」 (uid, 폴더: 폴더명) | 파일: bgm.ogg (m:ss)
[Media] 배틀 BGA 준비 ▶ 「제목」 (uid, 폴더: 폴더명) | 파일: bga.mp4
Il2Cpp.Boss.InitBossObject: ... 적용 -> name=..., scene=...   (ボスがある譜面のとき)
```

これらのログがすべて見えていれば MOD は正常にロードされ、譜面/ボスフッキングも概ね動作中と判断できます。上記行はすべてデフォルトログレベル（Info）で出力されます。**`씬이 로드되었습니다`、`[ExperimentChart] 적용 건너뜀`、`실험 노트 추가:`、`PnlPreparation.OnEnable: 곡 이름=…` のような行は `LogLevel = "Verbose"` のときのみ** 出力されるため（下記「ログが多すぎるとき」参照）、見えなくても失敗と断定しないでください。UMPC として検出された端末では `LogLevel = "Auto"` が `Error` になるため上記行はほとんど出ません。

## ログ別の意味

| ログ | レベル | 意味 |
| --- | --- | --- |
| `[PatchInstaller] … 패치를 걸지 않았습니다` | Warning | ゲームアップデートによりそのパッチ本体が現在のゲームでコンパイルできません。後ろの例外メッセージが消滅したメンバー名です。 |
| `[PatchInstaller] … 클래스 단위 적용이 실패해 메서드별로 다시 걸었습니다` | Warning | コンパイル・対象解決は通過しましたが Harmony が適用する段階で失敗しました（元パラメータ名が変わった場合等）。掛かった一部を剥がしメソッド別に再適用し、失敗したメソッドのみ除外されます。括弧内が失敗原因です。 |
| `[Sync.BGA] 음악 시작에 맞춰 BGA 재생 시작` / `오차가 커서 시크` | Info | BGA 映像が BGM 位置から開始された曲あたり1行 / 0.5秒以上ずれてシークした異常兆候です。30秒ごとに出る `최근 30초 BGA-BGM 오차` サマリーは **Verbose** です（2026-11-23 より）。 |
| `[GameVersion] 게임 6.7.0 (검증 버전과 같음)` | Info | 実行中のゲームバージョンと MelonLoader バージョン（0.7.3）が MOD を実機検証した環境と一致しています。ゲームバージョン、`GameAssembly.dll` サイズ、または MelonLoader バージョンが異なると Warning に変わり、[CHECKLIST.md](CHECKLIST.md) 第5節を確認する必要があります。 |
| `모드가 로드되었습니다.` | Info | MelonLoader が DLL を正常にロードしました。 |
| `[CustomSong] 커스텀 곡 N곡 로드 완료 (채보 M곡)` | Info | 起動時 `hwa/` スキャンサマリー1行です。曲別 `[uid] 채보 등록:` 行は **Verbose** です。 |
| `씬이 로드되었습니다` | **Verbose** | Unity シーン遷移が検出されました。 |
| `DBStageInfo.SetRuntimeMusicData 호출됨` | **Verbose** | ゲームがランタイム譜面データを生成しました（公式曲でも記録され、デフォルトレベルではカスタム曲のときのみ下記 `[Chart] 커스텀 곡 주입` 行が出ます）。 |
| `[Chart] 커스텀 곡 주입 ▶ …` / `[ExperimentChart] 적용 시작`・`건너뜀` | Info / **Verbose** | バトルに入ったカスタム曲タイトル・UID・フォルダ・難易度・BMS ファイル・ノーツ数サマリー1行が Info、内部判定理由・元インデックス詳細情報および純正曲スキップは **Verbose** です。 |
| `[ExperimentChart.Dt] 'dt를 권장 표로 고치기' 활성화/비활성화` | Info / Warning | `info.txt` 設定に応じてノーツ `_dt` を推奨表で上書きした個数、`비활성화` 明記時の補正対象プレビュー、または許容範囲外 `_dt` 警告を出力します（[DT_RECOMMENDED_TABLE.md](DT_RECOMMENDED_TABLE.md)）。 |
| `실험 노트 추가` | **Verbose** | ノーツ1つが実際に `MusicData` へ入りました（ノーツごとに1行出るため Verbose にのみ残します）。 |
| `[Media] 배틀 BGM 주입 ▶ …` / `배틀 BGA 준비 ▶ …` | Info | バトルに注入された曲表記と実際にロードされた `.ogg`（長さ） / `.mp4` ファイル名を1行ずつ出力します。 |
| `PnlPreparation.OnEnable: 곡 이름=…` 等（`LogCompact`） | **Verbose** | 準備画面で読み取った曲情報です。過去文書の `PnlStage.ChangeFinalMusic` ログは現在ありません。 |
| `Boss.InitBossObject 호출` | **Verbose** | 実ボスオブジェクト初期化が開始されました（バトル中ボス切替ごとに出るため Verbose へ下げました）。 |
| `Boss.InitBossObject: … 동적 보스 매핑 적용` | Info | BMS の最初の `in` ノーツでボス名/シーンが決まりました。 |
| `Boss.InitBossObject: 변경 건너뜀` | **Verbose** | カスタム譜面を適用しないプレイ（公式曲等）のため触れていません。 |
| `Boss.InitBossObject 완료` | **Verbose** | ボス名/シーン決定が完了しました。 |

## ノーツが見えないとき

### 1. `실험 노트 추가` が出力されるか確認

まず `LogLevel = "Verbose"` に変えないとこの行は出ません。それでも出ない場合は、`DBStageInfo.SetRuntimeMusicData` がまだ呼ばれていないか、その曲にカスタム譜面が適用されていない（`[ExperimentChart] 적용 건너뜀`）か、`ExperimentNotes` 配列構文に問題がある可能性があります。（`ExperimentNotes` はその曲に BMS がないときのみ使われます。BMS がある曲は `[ExperimentChart.Bms] BMS 변환 완료` 行を見てください。）

確認箇所：

```text
muse dash test/Patches/Chart/DBStageInfoPatch.cs
```

確認する値：

- `ExperimentNotes` 配列に目的の行が入っているか
- 行末のカンマが抜けていないか
- `StartTick` がプレイ区間内にあるか
- `SourceNoteIndex` が元リストの範囲内か

### 2. ログの `uid`、`type`、`pathway`、`prefab` 確認

例：

```text
실험 노트 추가: 공중 일반 #1/1, objId=1, tick=15, dt=1.47, showTick=13.53, speed=5, uid=051004, type=1, pathway=1, prefab=051004_air_nor_1
```

確認点：

| 値 | チェック |
| --- | --- |
| `uid` | 意図した UID か |
| `type` | ノーツ種別と合っているか |
| `pathway` | 地上/空中が合っているか |
| `prefab` | 実際のリソース名と合っているか |
| `dt` | 大きすぎたり異常に 0 でないか |
| `showTick` | `tick - dt` が意図した値か |

### 3. UID だけ変えていないか確認

UID だけ変えると見た目やロジックが元ノーツに引っ張られる場合があります。通常は以下の値も合わせて揃える方が安全です。

- `Uid`
- `NoteType`
- `Pathway`
- 必要なら `PrefabName`
- ハート/音符なら `KeyAudio`
- ロング/サンドバッグなら `Length`

## ロングノーツがおかしいとき

ロングノーツは単体ノーツではなく start、middle、end の複数行です。`IsLong=true` を使わず `NoteType=3` だけ指定すると構造が不足する場合があります。

正常例：

```csharp
new ExperimentNoteSpec
{
    Label = "롱 테스트",
    Uid = "050201",
    NoteType = 3,
    Pathway = 0,
    IsLong = true,
    StartTick = 25.0,
    Length = 2.0
},
```

確認点：

- `IsLong=true` か
- `Length` が 0 より大きいか
- `StartTick + Length` が曲の正常プレイ区間内か
- ログに start/end が一緒に出ているか

## サンドバッグ/type 8 がおかしいとき

サンドバッグはロングノーツと異なり単一スロットに長さを持つ構造として扱います。`IsLong=true` ではなく `IsMul=true` を使います。

正常例：

```csharp
new ExperimentNoteSpec
{
    Label = "샌드백",
    Uid = "020401",
    NoteType = 8,
    Pathway = 0,
    IsMul = true,
    StartTick = 32.0,
    Length = 1.2
},
```

## ボスが出ないとき

ボスの問題は2段階に分けて確認します。

### 1. ボスアクショントリガーが入っているか

BMS 譜面を使う曲は登場ノーツ（WAV UID の下4桁 `0101`、例：`010101_…wav`）が譜面にある必要があり、BMS がない曲は `DBStageInfoPatch.cs`（`Patches/Chart/`）の `ExperimentNotes` に `BossAction="in"` が必要です。

`ExperimentNotes` 例：

```csharp
new ExperimentNoteSpec
{
    Label = "보스 등장",
    Uid = "050101",
    NoteType = 0,
    Pathway = 0,
    BossAction = "in",
    StartTick = 15.0
},
```

ログで見るべき値：

```text
prefab=empty_000
type=0
dt=0
showTick=15
```

`empty_000` はボスモデルではなくアクショントリガーです。画面にノーツのように見えないのが正常です。

### 2. 実際のボスプレハブが切り替わったか

ボス名/シーンは BMS 譜面の最初の `in` ノーツで決まります（[BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs)）。

ログ：

```text
Il2Cpp.Boss.InitBossObject 호출: name=..., scene=..., isLast=..., instance=...
Il2Cpp.Boss.InitBossObject: BMS 첫 'in' 노트를 통한 동적 보스 매핑 적용 -> name=0601_boss, scene=6
```

`호출`・`변경 건너뜀` は `LogLevel = "Verbose"` のみで出ます。Info で `… 매핑 적용`・`완료` がなければ Verbose に変えてみてください。`변경 건너뜀` のみあればカスタム譜面非適用の回であり、どちらもなければ BMS に有効な `in` ボスノーツ（`BossName`/`BossScene`）がありません（以前の静的 `BossRewriteRules` フォールバック配列は削除済みです）。

## 曲タイトル/アーティストが変わらないとき

曲タイトル/アーティスト/レベルデザイナー表示は `hwa` 曲フォルダの `info.txt`（マニフェスト）値が優先であり、`PnlMusicOverride.cs`（`Patches/Menu/Music/`）が画面テキストへその値を書き込みます。タイトルを変えるにはコードではなく `info.txt` の `커스텀곡제목`/`커스텀아티스트`/`레벨디자이너` を直してください。マニフェスト参照がすべて失敗したときのみ `PnlMusicOverride` のフォールバック定数（`ExperimentTitle = "Custom Chart"` 等）が表示されます。（`EnableSongTitleExperiment` は常に `true` の定数でありオフにできるスイッチではありません。）

確認点：

- `LogLevel = "Verbose"` で `[SongTitleOverride] 화면 텍스트 적용(WRITE)` ログが出るか
- `info.txt` が読まれたか（Info では起動時 `[HwaResourceManager] 커스텀 곡 폴더 N개 로드 완료` サマリー1行と未知キー警告、曲別 `[uid] 채보 등록:` と読込値全体は `LogLevel = "Verbose"` の `manifest 파싱 완료` 行）
- テキストが別の子オブジェクト名の下に隠れていないか

選曲画面と準備画面は異なる UI 構造を使う場合があります。片方で変わりもう片方で変わらないなら、その画面のテキストオブジェクト候補名を追加する必要があるかもしれません。

候補名配列：

```csharp
TitleTextObjectNames
ArtistTextObjectNames
LevelDesignerLabelTextObjectNames
LevelDesignerNameTextObjectNames
```

## 音楽クリップ名が変なとき

`PnlStage.ChangeMusic` 直後はクリップが前曲やメニュー BGM のように見える場合があります。クリップ名は準備画面側のログ（`LogLevel = "Verbose"` のみ出力）の方を信頼します。

- `PnlPreparation.GameStart: 곡 이름=…, 음악 클립=…`
- `PnlPreparation.OnBattleStart: …`
- `PnlPreparation.OnEnable: …` / `…Delay`（0.25秒・1秒後に再試行）

（旧文書が案内していた `PnlStage.ChangeFinalMusic` ログは現コードにはありません。）

オーディオクリップ探索は2経路を使います。

1. パネルインスタンスのフィールド/プロパティから `AudioClip` または `musicClip`、`demoMusic`、`bgm`、`audio` 名を探す
2. シーンの `AudioSource` から再生中または音楽らしいクリップを探す

クリック音や効果音は `click`、`sfx`、`button` 名を基準に除外します。

## 精度計算および All Perfect バナーがおかしいとき

オールパーフェクト（All Perfect）判定やリザルト画面のゴールドバナー演出が動作しない場合は下記ログと設定を点検してください。

> [!NOTE]
> **`EnableAPMod = false`（MelonPreferences）なら `"ALL PERFECT !"` ゴールドバナー差し替えと `AddScore`/`IsFullCombo` フックのみスキップします。** カスタム譜面精度オーバーライド（`GetAccuracy`/`GetTrueAccuracy`/`GetTrueAccuracyNew` パッチおよび `ActiveTarget` 確保）、リザルト画面進入時の状態整理（`HywStageManager.MarkStageEnded`）、および **カスタム曲記録保存（`CustomRecordStore.SaveResult`）** は `EnableAPMod` をオフにしても正常動作します。

### 1. 精度デバッグログ確認
このログは `GetAccuracy` が呼ばれるたびに出るため **`LogLevel = "Verbose"` のときのみ** 出ます（下記「手動ログレベル設定」節参照）。Verbose に切り替えてプレイ終了時にコンソールへ以下のようなログが残るか確認します。
```text
[APMod.Debug.Accuracy] m_MusicCount=0, m_PerfectResult=351, m_GreatResult=0, m_MissResult=0, m_CoolResult=0, m_HitCount=351, m_LongPressCount=10, m_LongPressHitCount=10, m_EnergyCount=0, GetAccuracy()=0.854000, GetTrueAccuracy()=0.914062, GetTrueAccuracyNew()=0.854015
```
* **確認点**：
  * `m_GreatResult`、`m_MissResult`、`m_CoolResult` がすべて 0 で実精度（`GetTrueAccuracyNew()`）が 100% であって初めて All Perfect 条件を満たします（ゲームアップデート等でリフレクション照会に失敗すると `AccuracyMath.UnreadableJudgeCount` である `-1` になり AP 誤判定されず、記録ファイル保存時のみ `0` に正規化されます）。
  * カスタム譜面の実際のノーツ種別集計が正しく動いたか `LogLevel = "Verbose"` で `[APMod.Accuracy] Custom chart note counts: Standard=..., Gears=..., Hearts=..., BlueNotes=...` ログにより交差検証します。

### 2. HUD フォントキャッシュ状態点検
オールパーフェクト達成時にゴールドバナーを描くためインゲームメインスコアフォント（`LuckiestGuy-Regular_150_115`）を動的キャッシュする必要があります。
```text
[APMod.Debug.Font] HUD 폰트 캐싱 시도 시작 - ...
[APMod.Debug.Font] 일반 폰트 획득 완료: 'LuckiestGuy-Regular_150_115'
```
* **問題状況**：フォントキャッシュに失敗し純正 `"FULL COMBO"` バナーがそのまま出たりゴールドテキストのアウトライン/スタイルが崩れる場合。
* **解決方法**：`PnlBattle.instance.currentComps.scoreValue` オブジェクトがインゲーム内で有効化される前に早期クエリが入っていないか確認し、フォント取得ログが1度でも正しく出力されたか点検してください。

## ログが多すぎるとき（ログレベル制御と UMPC 最適化）

v0.10.0 より **ハードウェア自動検出（`DeviceDetector`）** と **動的ログレベル制御（`ModLogger`）** システムが搭載されました。

### 1. UMPC（ハンドヘルド）環境での自動ミュート（Auto モード）
* **背景**：ROG Ally、Steam Deck、Legion Go 等の UMPC 機器は低消費電力（TDP 15〜25W）と共有メモリ構造を持ちます。ゲームループや譜面パース（ロング/連打マッチング数百件）時にコンソール文字列描画およびディスクファイル I/O による瞬間的な引っ掛かり（Stuttering/フレームドロップ）が発生し得ます。
* **動作**：起動時に UMPC が検出されるとログレベルが **`Error`**（致命的エラーのみ）へ自動降下します。
* **単一窓口（`ModLogger`）**：MOD 内部の全ログは `ModLogger.Msg/Warning/Verbose/Error` を通り、レベル未満ならコンソール描画・ファイル I/O が起きません。通常プレイ中はログが静かに保たれます。
* **文字列構築も省略**：`ModLogger.Msg/Warning/Verbose($"...")` のように補間文字列で呼ぶと専用ハンドラ（`ModLogMessageHandler`）が受け取り、レベル無効時には文字列を作らず `{...}` 内の式も評価しません。そのためログの穴の中に「ログを出さなくても必ず実行すべき処理」を入れないでください。（以前はレベル判定前に文字列が先に作られ、デフォルト設定でも Verbose 文字列 125箇所が毎回作られては捨てられていました。）
* **参考**：v0.10.0 には `MelonLogger` を Harmony でグローバル横取りする方式がありましたが、MelonLoader 0.7.3 でマネージドメソッドデトゥアが NRE で失敗しミュートが一切掛かりませんでした。起動ログに `Failed to HarmonyInit PatchAll: muse_dash_test.MelonLoggerInterceptor` が出ているならそのバージョンです。現在は削除されています。

### 2. 手動ログレベル設定（`MelonPreferences.cfg`）
`UserData/MelonPreferences.cfg` ファイルの `[muse-dash-custom-chart-features]` セクションで `LogLevel` キーを直接変更できます：

```toml
[muse-dash-custom-chart-features]
LogLevel = "Auto" # "Auto", "Silent", "Error", "Warning", "Info", "Verbose"
```

| 値 | 説明 | 出力対象 |
|---|---|---|
| **`Auto`**（デフォルト） | 機器自動判別 | UMPC は `Error`、一般 PC は `Info`（または `EnableVerboseLog=true` 時 `Verbose`） |
| **`Silent`** | 完全ミュート | エラー/警告/メッセージ含め全遮断 |
| **`Error`** | エラー専用 | 致命的例外およびクラッシュエラーのみ出力 |
| **`Warning`** | 警告＋エラー | 警告とエラーのみ出力 |
| **`Info`** | 通常情報 | 基本状態案内および状態変更メッセージを含む |
| **`Verbose`** | 詳細診断 | 内部デバッグ用詳細ログまで全出力 |

### 3. デバッグダンプフラグ
以下はコード上でオン/オフする開発用診断スイッチです。通常プレイ時はデフォルト値のままにしてください。

| 箇所 | デフォルト値 | 説明 |
| --- | --- | --- |
| `DBStageInfo_SetRuntimeMusicData_Patch.DebugExperimentNotes`（`DBStageInfoPatch.cs`） | `false` | `true` に変えて再ビルドするとノーツ生成前後状態を Info で詳細出力しコールスタックまで残します。 |
| `SpineActionContract.DumpEnabled`（`Patches/Skin/SpineActionContract.cs`） | `false` | `true` に変えて再ビルドするとバトルキャラのアクション・アニメーション一覧を `spine contract/` フォルダへ txt ダンプします。オフならフォルダも作りません。 |
| `GameMusicScene_InitTimer_Patch` / `GameMusicScene_PreLoadEnemy_Patch` | `ModConfig.EnableCustomChart` + `LogLevel` | `InitTimer` はタイマー延長時 `Info`、`PRE frame`・シーン区間点検は `Verbose` で出力します。`PreLoadEnemy` は `EnableDebugLogs => ModLogger.IsLevelEnabled(ModLogLevel.Verbose)` ガードにより **Verbose 専用** スキャンを実行します。 |

> `DumpMusicList` はスイッチではなく関数です。**`LogLevel = "Verbose"` のときのみ** 公式曲ロード時に元譜面の未登録ノーツ（シーン 01〜12 範囲外または特殊タイプ）を走査します（README の「特殊ギミック曲スキャン」調査用）。旧文書が案内していた `DumpStageBattleComponentProperties`/`DumpStageInfo` はコードから削除されました。ノーツ詳細ダンプ（`StageBattleMusicDataDump`）は呼び出し元なく残っていたため削除しました。`StageBattleComponent` をリフレクションで全走査する診断であるため [CHECKLIST.md](CHECKLIST.md) の「深く走査する診断」項目に抵触します。どうしても必要ならコミット `e896584` の `StageBattleComponentPatch.cs` から復活させ、デフォルトオフにしてください。

### 4. キー音漏れ計測（`[KeysoundProbe]`、バトル中 `F8`）
叩いたのにヒット音が聞こえないように感じるとき原因を追跡する観察専用計測器（`KeysoundProbe`）です。オーディオ動作自体は変えません。
* **2026-12-10 より Verbose 専用**：`LogLevel` が `Verbose`（または `EnableVerboseLog = true`）のときのみフックを設置しサマリー・`F8` ダンプを残します。普段は計測もログもありません。オンにするにはレベルを上げて **ゲームを再起動** してください（フック設置は起動時判定）。バトル引っ掛かりサマリー（`[HitchProbe]`）も同じ理由で Verbose 専用です（レベルを変えると即反映）。
* **バトル終了サマリー**：同時押しで異なるヒット音が同フレームに重なったり（`sameFrameConflict`）、Unity `AudioSource` 未到達・再生直後停止など、バトルごとに `[KeysoundProbe]` サマリー1行が Verbose で残ります（疑わしい事象があれば `키음 누락 의심 N건`）。
* **リアルタイム手動ダンプ（`F8`）**：バトル中にキーボード **`F8`** を押すと直近キー音イベント16件と現在のオーディオソース状態を即座にログへダンプします。

## ビルドが失敗するとき

### NuGet.Config アクセスエラー

サンドボックス環境では以下のようにユーザー NuGet 設定へのアクセスが拒否されることがあります。

```text
Access to the path 'C:\Users\...\AppData\Roaming\NuGet\NuGet.Config' is denied.
```

この場合は通常の PowerShell/ターミナルでビルドするか、アクセス権限のある環境で実行する必要があります。

### 参照 DLL エラー

`.csproj` はゲームインストールフォルダ（`$(GamePath)`）の DLL をワイルドカードで直接参照します（`HintPath` は使いません）。

```text
$(GamePath)\MelonLoader\net6\*.dll
$(GamePath)\MelonLoader\Il2CppAssemblies\*.dll
```

`GamePath` のデフォルト値は作者環境の `H:\muse dash hwa` です。別の場所にゲームがある場合は伝える必要があります。

```text
dotnet build "muse dash test\muse dash test.csproj" -p:GamePath="D:\Steam\steamapps\common\Muse Dash"
set GAME_PATH=D:\Steam\steamapps\common\Muse Dash    ← build.bat 用（実行前に設定）
```

ビルドが参照 DLL を見つけられない場合は以下を確認します。

- `GamePath`（または `GAME_PATH`）が実際のゲームインストールパスか
- MelonLoader がインストールされており、ゲームを1度起動して `Il2CppAssemblies` が生成されているか
- `MelonLoader\net6` と `MelonLoader\Il2CppAssemblies` フォルダがあるか

ビルド完了後 csproj の `DeployToMods` ターゲットが DLL を `$(GamePath)\Mods` へコピーします。コピーに失敗すると `[AutoDeploy] 배포 실패` 警告が出ますが（ゲーム実行中のファイルロック等）、ビルド後に `Mods` フォルダへ実際に最新 DLL が入ったか目で確認する習慣を推奨します。

## 変更後の基本確認順

1. `dotnet build "muse dash test\muse dash test.csproj"` でビルドします。
2. DLL を Muse Dash `Mods` フォルダへ反映します。
3. ゲーム起動後 `모드가 로드되었습니다.` ログを確認します。
4. 選曲画面で `PnlStage` ログを確認します。
5. ゲーム開始後 `DBStageInfo.SetRuntimeMusicData` と `실험 차트 적용 완료` を確認します。
6. ノーツ実験なら `LogLevel = "Verbose"` で `실험 노트 추가` ログの UID/type/pathway/prefab を確認します。
7. ボス実験なら `Boss.InitBossObject: … 적용` ログ（`동적 보스 매핑 적용` または `Static 폴백 변경 적용`）を確認します。
8. **フォールバック経路も踏んでみます。** 正常（BMS あり曲）だけ確認するとフォールバックは誰も踏みません。曲フォルダを空にするか BMS なしスロットを選びバトルへ実際に入ってみます（[CHECKLIST.md](CHECKLIST.md)）。

## MOD のせいではないと見られるエラー

コンソールに赤字が出ても MOD コードが原因とは限りません。以下は追跡してゲーム側問題と結論づけた（またはそう判断して保留した）エラーです。同じエラーを再び見たらここから確認してください。

### 怪盗リン + Bad Apple：`GirlActionController.GhostDisappear` NRE（保留、2026-09-27）

**症状** — プレイ中にコンソールへ以下のエラーが1回出力されます。

```text
[ERROR] [Il2CppInterop] During invoking native->managed trampoline
System.NullReferenceException: Object reference not set to an instance of an object.
  at DG.Tweening.ShortcutExtensions.DOFloat (UnityEngine.Material target, ...)
  at GirlActionController.GhostDisappear (System.Single dt)
  at GirlActionController.GhostAttack (...)
  at GirlActionController.AttackQuick (...)
  at AttacksController.PlayAttackAnim / ShowAttackEffect / ShowAttack (...)
  at GameLogic.GameTouchPlay.TouchResult (...)
```

**条件** — 3つすべて揃ったときのみ発生します。

- キャラクター：怪盗リン（「二つの顔の怪盗」、バトルオブジェクト `thief_girl_battle(Clone)`）
- 曲：Bad Apple!! feat. Nomico（`42-0`）
- 入力：ホールドを押したまま反対側の単ノーツを叩くとき。本体がホールドに拘束されており分身が代わりに叩く瞬間です（`GhostAttack`）。
  ホールド＋単ノーツはプレイしながら目で確認したもので、ログにはどのノーツで出たかは記録されません。最初のエラー時刻が曲開始後29秒と早かった回や 74〜75秒に出た回があったのもこのためと考えられます。

**実測**（2026-09-27、ゲーム 6.7.0）

| キャラクター | 曲 | MOD 設定 | 結果 |
| --- | --- | --- | --- |
| 怪盗リン | Bad Apple | 通常設定（強制パーフェクト オン） | エラー |
| 怪盗リン | Bad Apple | 強制パーフェクト オフ | エラー |
| 怪盗リン | Bad Apple | 全機能オフ（`MelonPreferences.cfg` の `Enable*` 全項目＋`config.txt` トグル） | エラー |
| 怪盗リン | Bad Apple | 通常設定＋下記3番の診断ガード入りビルド | エラー8回、**リザルト画面までクリア** |
| 怪盗リン | `0-40`（クリア）、`74-4`、`48-8` | 通常設定 | エラーなし |
| `black_girl` | Bad Apple | 通常設定（スキン注入含む） | クリア、エラーなし |

**クラッシュではありません。** ゲームが自発的に落ちたことはありません。前の3回は赤字を見て一時停止してから手動終了しました（`Player.log` に `PnlBattle.OnPauseClicked` 後の正常終了手順が残っています）。最後まで叩いた回ではホールド＋単ノーツごとにエラーが出ましたが（8回、3〜4秒間隔）、曲は止まらずリザルト画面まで進みました。分身が画面から正常に消えるかは未確認です。

**ゲーム側と見る理由と限界**

- 例外が出たのはゲームコードであり、MOD には怪盗リンを個別に扱うコードがありません。
- 全機能をオフにしても出ました。当時（v0.16 以前）は機能をオフにしても `PatchInstaller` が Harmony パッチを全適用していたため `TouchResult` フックが残っており、赤字はそのフックを通過する例外を Il2CppInterop が出力したものです（現在は主要オプションパッチが `Prepare()` ゲートにより無効時未設置となります）。**MOD DLL を抜いた純正状態では未確認のため確定ではありません。**

**ゲームコードの手がかり**（`Decompiled/`）

- 分身フェード用マテリアル配列 `GirlActionController.ghostMtrl` が空です（実測）。怪盗リンはこの配列が **長さ1でその1枠が空** です。
  診断ガードログ：`[GhostGuard] 분신 머티리얼 빈 칸 1/1개 (목록=[0]=(빈 칸)), obj=thief_girl_battle(Clone), uid=42-0`。
  `DOFloat` が最初にすることが `target` マテリアルへのアクセスであるためここで NRE が出ます。
- Bad Apple 専用ロジックが別途あります。ロングノーツは `TouhouLogic.ReplaceBadAppleLongPress(ref MusicData)` と `SetLongCatchColor` が処理し、シルエット切替は `GameMainSpecialLogic.BadAppleLogic`、`ReplaceTools`/`ReplaceSpine`/`ReplaceSkeletonCustomMaterials` が行います。キャラクターごとに `CharacterEnterConfig.isReplaceBadapple` フラグもあります。

**再調査時にすること**

1. `Mods/muse-dash-custom-chart.dll` を一時的に外し同条件でプレイします。MOD がなければコンソール赤字は出ませんが、エラーが出ていれば `%USERPROFILE%\AppData\LocalLow\PeroPeroGames\MuseDash\Player.log` に `GhostDisappear` が残ります。記録されれば純正バグ確定です。
2. 分身が消えず残るなど画面異常があるか確認します。なければ実害はコンソール赤字のみです。
3. MOD 側で防ぐことにする場合、**「同配列内の生きているマテリアルで空枠を埋める」案は通用しません。** `GhostDisappear` Prefix で試験しフックは正常に掛かりましたが、怪盗リンは唯一の枠が空のため埋めるマテリアルがありませんでした。このガードはコミットせず破棄しました。残る選択肢とそれぞれのリスクは次の通りです：
   - Finalizer で例外を握りつぶす：赤字は消えますが `GhostDisappear` の残り（Tween シーケンス、完了コールバック `_GhostDisappear_b__50_0`）が動かず分身が残る恐れがあります。
   - 分身レンダラーの現在マテリアルで埋める：そのマテリアルが本体と共有するアトラスマテリアルなら本体まで一緒にフェードする恐れがあります。
   `GhostDisappear` は public・non-virtual のため [チェックリスト](CHECKLIST.md) の IL2CPP パッチ罠対象ではありません。

差し当たり回避するには Bad Apple だけ別キャラでプレイすれば大丈夫です。

## セーブデータの場所と進行状況の初期化

Muse Dash の実際のアカウント進行度は2箇所に分かれて保存されます。

| 場所 | 内容 | 備考 |
| --- | --- | --- |
| `HKCU\Software\PeroPeroGames\Muse Dash`（および `MuseDash` キー） | 解像度、言語、グラフィック設定など Unity `PlayerPrefs` 設定値 | `Account_h362646116` 等の値もあるが実際のクリア進行度の最終ソースではない |
| `%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav` | 実際のアカウント進行度（クリア記録、ハイスコア、アンロック状態等） | **Steam Cloud で同期される** |

`DataManagerSavePatch.cs` の `DataManager.Save()` パッチで `Application.persistentDataPath` をログ出力すると `C:\Users\...\AppData\LocalLow\PeroPeroGames\MuseDash` が出ますが、ここにはログ/キャッシュしかなく実際のセーブファイルはありません — 本物のセーブは上表の `.sav` パスにあります。

### 進行度を完全に初期化するには

1. **Steam クライアントで先にクラウド同期をオフにする。** ライブラリ → Muse Dash 右クリック → プロパティ → アップデートタブ →「Muse Dash への Steam クラウド同期を有効にする」のチェックを外す。
   - この手順を抜いてローカル `.sav` やレジストリだけ消すと、ゲーム起動瞬間に Steam Cloud が即座に再ダウンロードして復元してしまいます。
2. `%LOCALAPPDATA%\Steam\MuseDash\<steamID>MuseDashSaves.sav` ファイルを削除（またはバックアップ後削除）する。
3. （任意）`HKCU\Software\PeroPeroGames\Muse Dash`、`MuseDash` レジストリキーも削除する。
4. ゲームを起動し新規アカウントのように始まるか確認する。
5. 確認後再びクラウド同期をオンにすると、新規作成された空セーブがクラウドへアップロードされ上書きされます。

復旧が必要になる可能性があるため、削除前には常に `.sav` とレジストリキーをバックアップ（`reg export`、ファイルコピー）しておくことを推奨します。
