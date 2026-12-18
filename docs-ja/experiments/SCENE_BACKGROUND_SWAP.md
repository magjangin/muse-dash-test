[한국어](../../docs/experiments/SCENE_BACKGROUND_SWAP.md) · [English](../../docs-en/experiments/SCENE_BACKGROUND_SWAP.md) · [日本語](SCENE_BACKGROUND_SWAP.md) · [简体中文](../../docs-zh-CN/experiments/SCENE_BACKGROUND_SWAP.md)

> このドキュメントは韓国語版の翻訳です。

# 背景だけ変わりノーツはそのまま：シーン背景スワップの仕組み（結合度分離アーキテクチャ）

このドキュメントでは、**「区間ごとに背景（scene）を切り替えつつ、ノーツの見た目・正体は BMS 原本のまま維持する」** 動作が
どのように実装されているかを説明します。

関連ファイル：

- `muse dash test/Patches/Battle/Scene/GameMusicScenePatch.cs` — 初期背景シーン（`LoadScene`）のリダイレクション
- `muse dash test/Patches/Battle/Scene/NoteIdentityGuardPatch.cs` — `StageBattleComponent.IsIgnoreCurrentNoteChecking` および `GameMusicScene.IsIgnoreCurrentNoteChecking` のフック（ノーツ正体の上書きを根本遮断）+ 長時間曲の `InitTimer` 拡張
- `muse dash test/Patches/Battle/Scene/GameMusicScenePreLoadEnemyPatch.cs` — プール構築前後の無変形正体診断
- `muse dash test/Patches/Battle/Scene/SceneFlowPatch.cs` — ランタイム `ChangeNote` 遮断（背景 `ChangeScene` のみ通過）
- `muse dash test/Patches/Chart/DBStageInfoExperimentChart.Bms.cs` — シーン切り替えノーツ（`0004yy`）の `ibms_id`（`1O`〜`1Y`）マッピング

---

## 1. 問題：背景とノーツが一塊に結び付いている

Muse Dash は単一の「GameMain」シーンの中で動作し、`scene_NN` 背景はコンテンツとして差し替えられます。
ところがゲームエンジン（`StageBattleComponent.LoadMusicData` および `SceneChangeController`）は、シーンが切り替わる際に
背景を変えるだけでなく、**その区間以降に登場するすべてのノーツの `uid`・`prefab_name` 先頭2桁（`zz`）まで切り替え先のシーン番号で上書きする**ように設計されています。

ゲーム内部にはシーン切り替えに関与する3つの箇所があります。

1. **`StageBattleComponent.LoadMusicData()`**：
   - 譜面にシーン切り替えノーツ（`ibms_id` が `sceneInfo` 辞書にある `1O`〜`1Y`）があると、`curSceneChangeType`（`m_Scenes`）にシーンを登録し `isSceneChangeType = true` をオンにします。
   - 直後に `StageBattleComponent.IsIgnoreCurrentNoteChecking(prefabName)` が `false` を返すと、`GetNoteInfoName(switchSceneId, prefabName)` を呼び出して**以降のすべてのノーツの `noteData`（`uid`、`prefab_name`、`mirror_uid`、`noteUid`、`scene`）と `configData.note_uid` を切り替え先シーン番号（`zz`）でインプレース上書きします。**
   - また2つ目のループで、シーン切り替え前後のノーツの `configData.scenes` リストを埋めます。
2. **`GameMusicScene.PreLoad(int idx)`**：
   - `configData.scenes` が埋まっており、かつ `GameMusicScene.IsIgnoreCurrentNoteChecking(curScene, notePrefabName)` が `false` の場合、ノーツごとにシーン別複製プレハブを生成します。
3. **`SceneChangeController.ChangeScene(int)` / `ChangeNote(int)`**：
   - インゲームでシーン切り替えノーツを通過すると `ChangeScene` で背景を切り替え、`ChangeNote` でノーツのレンダーセットを差し替えます。

---

## 2. 解決策：変形なしの結合度分離（Zero-Mutation Decoupling）

以前は `StageBattleComponent.LoadMusicData()` がノーツを上書きする理由が分からなかったため、`InitTimer` でノーツを再変形（`TransformSceneSegments`）してから `PreLoadEnemy` 直後に `RestoreIdentities` と `RestoreRuntimeObjects` で復元する2段階迂回構造（Modify → Restore）を使っていました。

Cpp2IL/ISIL リバースエンジニアリングで `LoadMusicData()` と `PreLoad()` の内部分岐を確定させた後は、**データを一度たりとも変形しない純粋な分離構造**へ移行しました。

### 2-1. 初期背景およびシーン切り替え背景の登録

- **初期背景**：`GameMusicScene_LoadScene_Patch`（`GameMusicScenePatch.cs`）が `hwa info.txt` の `scene` 設定値を読み取り、`GameMusicScene.LoadScene(ref sceneName)` に `scene_NN` を注入します。
- **曲途中のシーン切り替え（`0004yy`）**：`DBStageInfoExperimentChart.Bms.cs` が `0004yy` ノーツに `ibms_id`（`1O`〜`1Y`）を付与します。`StageBattleComponent.LoadMusicData()` はこの `ibms_id` を見て切り替わる背景群を `curSceneChangeType` に正常登録し、`GameMusicScene.LoadScene` が該当背景オブジェクトをあらかじめインスタンス化します。

### 2-2. ノーツ正体の上書きを根本遮断（`IsIgnoreCurrentNoteChecking` パッチ）

`NoteIdentityGuardPatch.cs` で両メソッドを Prefix フックし、カスタム譜面プレイ中は常に `true` を返すようにします。

1. **`StageBattleComponent.IsIgnoreCurrentNoteChecking(string prefabName)` → `true`**
   - `LoadMusicData()` が背景リスト（`curSceneChangeType`）と `isSceneChangeType = true` はそのまま設定しつつ、個別ノーツの `noteData`/`configData.note_uid` 上書きと `configData.scenes` の設定を**すべてスキップします。**
2. **`GameMusicScene.IsIgnoreCurrentNoteChecking(int curScene, string notePrefabName)` → `true`**
   - `GameMusicScene.PreLoad(idx)` が各ノーツを BMS 原本の `prefab_name` のままインスタンス化します。

### 2-3. ランタイムノーツセット差し替えの遮断（`ChangeNote` パッチ）

`SceneFlowPatch.cs` の `SceneChangeController_ChangeNote_Patch` がカスタム譜面プレイ中の `ChangeNote(int)` 呼び出しのみを遮断し、`ChangeScene(int)` はそのまま通過させます。

---

## 3. タイムライン一覧

| 順序 | タイミング / フック | ファイル | 処理内容 |
| --- | --- | --- | --- |
| 1 | `SetRuntimeMusicData` | `DBStageInfoExperimentChart.cs` | BMS 原本の `uid`・`prefab_name` で `musicList` を生成（`0004yy` は `ibms_id` マッピング） |
| 2 | `LoadMusicData` | `NoteIdentityGuardPatch.cs` | `StageBattleComponent.IsIgnoreCurrentNoteChecking` → `true` 返却により背景のみ登録しノーツ変形を根本遮断 |
| 3 | `InitTimer` Prefix | `GameMusicSceneInitPatch.cs` | 長時間カスタム曲時に `FixUpdateTimer` 総時間（`total`）を拡張し、無変形 `zz` 分布をロギング |
| 4 | `LoadScene` Prefix | `GameMusicScenePatch.cs` | マニフェスト初期背景（`scene_NN`）リダイレクション + 切り替え背景のプリロード |
| 5 | `PreLoadEnemy` | `NoteIdentityGuardPatch.cs` | `GameMusicScene.IsIgnoreCurrentNoteChecking` → `true` 返却により BMS 原本プレハブのままノーツプール生成 |
| 6 | インゲームシーン切り替え | `SceneFlowPatch.cs` | `ChangeScene` 通過（背景切り替え）、`ChangeNote` 遮断（ノーツ外観維持） |

## 付録：BMS 原本 `zzxxyy` とプリロード処理（現行設計および過去の実験記録）

> [!NOTE]
> **現行動作の要約**：現在の Mod は下記の旧型 `SceneZzTransformTracker` 事後復元方式の代わりに、`StageBattleComponent.IsIgnoreCurrentNoteChecking(string)` と `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)` を `true` にパッチし `SceneChangeController.ChangeNote` 元処理を遮断することで、**ゲームが `musicList` ノーツの `noteData`・`configData.note_uid` をシーン番号で上書きできないよう根本保護**しています（このドキュメント本文）。以下の流れと `[SceneZzTransformTracker]` ログは、その解法に到達する前に検証していた歴史的記録です（`PreLoadEnemy` ログは現在 Verbose 専用）。

BMS UID は `zzxxyy` 構造として扱います。ここで先頭2桁 `zz` は単なる飾りではなく、実際のノーツプレハブ／Spine リソースの選択に関与します。シーン切り替えノーツがある譜面ではゲームが途中で後続ノーツの UID を現在シーン基準で書き換えることがあるため、**BMS 原本 `zz` が上書きされないよう維持する必要**があります。

処理の流れ：

1. `DBStageInfo.SetRuntimeMusicData` で BMS ノーツ注入および `showTick` ソートを終えた後、`objId -> 原本 BMS UID` を登録します。
2. `GameMusicScene.InitTimer` 時点でゲームが一部の後続ノーツを `01xxxx` 等に書き換えている場合があります。
3. プリロード前に各ノーツのレンダー用 `zz` を決定します。
   - BMS 原本 UID があれば原本 BMS `zz` を優先使用します。
   - BMS 原本 UID がない場合のみ manifest scene `zz` をフォールバックとして使用します。
4. `PreLoadEnemy` がこのレンダー用 UID／プレハブ名でプールをベイクします。
5. プール生成後、`musicList`、`BaseSpineObjectController`、GameObject 名などランタイムオブジェクトに残った一時レンダー UID を BMS 原本の正体へ復元します。

重要な結論：

- **原本 BMS `zz` があるなら、最初からその `zz` でベイクするのが正しいです。**
- 例：原本が `121304` ならプリロード前に `121304_air_nor_1` として作られるべきです。一度 `071304_air_nor_1` としてベイクした後に名前だけ `121304` に変えても、内部の Spine／プレハブリソースは `07` 状態のまま残ることがあります。
- 原本 BMS `zz` が `01` であっても例外扱いしません。原本が `010204` なら `01` でベイクし、`121304` なら `12` でベイクします。
- `0004yy` シーン切り替えノーツは `yy` を観察ログとして残しますが、現在の安定ロジックではこの値で後続ノーツを強制上書きしません。後続ノーツの最終レンダー `zz` は BMS 原本 UID が優先されます。

代表ログ：

```text
[SceneZzTransformTracker] BMS 원본 UID 등록: count=66, zz분포={00:9, 07:56, 12:1}
[GameMusicScene.InitTimer] 씬 전환 구간 관찰: index=38, uid=000401, sceneInfo=01, activeRenderZz=07
[GameMusicScene.InitTimer] 구간 렌더 zz 변형 분포: {01:28}
[PreLoadEnemy] PRE ... musicList ... zz분포={00:9, 07:56, 12:1}
[SceneZzTransformTracker] non-07 original tracked: objId=58, originalUid=121304, renderUid=121304, scene=scene_05, prefab=121304_air_nor_1
```

ログの解釈：

- `BMS 원본 UID 등록` に `12:1` が見えれば、BMS パース／注入段階では `121304` が生きています。
- `PreLoadEnemy PRE` にも `12:1` が見えてこそ、`121304` が実際のプレハブプール構築前に `12` リソースとしてベイクされます。
- `non-07 original tracked` で `originalUid=121304, renderUid=121304` であれば、`12` ノーツは `07` 迂回を通らず原本 BMS `zz` として維持されています。
- `renderUid=071304` のように見えていれば `12` ノーツを `07` としてベイクしてしまったことになるため、失敗方向です。
