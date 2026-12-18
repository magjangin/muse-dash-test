[한국어](../../docs/experiments/NOTE_SKIN_INJECTION.md) · [English](../../docs-en/experiments/NOTE_SKIN_INJECTION.md) · [日本語](NOTE_SKIN_INJECTION.md) · [简体中文](../../docs-zh-CN/experiments/NOTE_SKIN_INJECTION.md)

> このドキュメントは韓国語版の翻訳です。

# ノーツスキン注入可能性の調査

> 調査（2026-11-11）の同日に `feature/note-skin` ブランチへ実装し、シーン 04 公式曲（`0-18`）にて `0411_road`・`0411_air` スキンが
> 元のサイズで表示されることを実機確認しました。制作手順と倍率の慣行は [CUSTOM_SKIN_GUIDE.md](../guides/CUSTOM_SKIN_GUIDE.md) を参照してください。
> 根拠は ISIL（`GameMusicScene.PreloadGameObject`、`SpineActionController.Init`）および
> `gamescene_05` バンドルを UnityPy で開いた結果です。他のシーンバンドルや共通バンドル（ハート・音符など）は開いていません。

## 結論

**可能と判断します。** ゲーム自身がすでに同じことを行っています。`SpineActionController.Init` 内で特定条件を満たすと
ノーツの `SkeletonDataAsset` を別のものへ差し替えます（`DoctorSkInit` の `0613_road_rd_SkeletonData`、
曲 `66-8` の `1000_hp_SkeletonData`）。キャラクタースキン注入（`Patches/Skin/SkinInjectPatches.cs`）も
同じ `Init` Postfix で動いています。ただし現在の注入器をそのままノーツへ流用すると、以下の4点が異なります。

| # | 現在のキャラクター注入器 | ノーツに必要なこと | 根拠 |
| --- | --- | --- | --- |
| 1 | オブジェクト名の完全一致（`black_girl_battle(Clone)`） | ノーツデータの `prefab_name` で選択 | ノーツのオブジェクト名が `{プレハブ}(Clone){objId}` に変わる |
| 2 | `scale` 0.01 固定 | 元アセットの `scale` に合わせる（scene 05 ノーツは **0.005**） | バンドル内の `*_SkeletonData.scale` |
| 3 | JSON のみ読み込み | そのまま JSON（ゲーム原本はバイナリ `.skel`） | バンドル内の `TextAsset` 名・ヘッダ |
| 4 | ファイルセット 5個がコードに固定 | 曲フォルダまたは設定から対象プレハブを指定 | `CustomSkinInjector.KnownBaseNames` |

## 1. ノーツが生成される経路

`GameMusicScene.PreLoad` → `PreloadGameObject(preObj, md, curScene, hasSceneChange)` がノーツごとに1つずつ生成します（ISIL 確認済み）。

1. プレハブを `Instantiate` します。
2. 名前を `元の名前 + objId` に変更します（`Object.get_name` → `String.Concat(name, (Int16)…)` → `set_name`、ISIL 268〜317行）。
   例：`051001_road_nor_1(Clone)` の後ろに数字が付きます。**そのため、名前の完全一致ではノーツを選択できません。**
   [CHECKLIST.md](../guides/CHECKLIST.md) にも「部分一致で選ばないこと」とあるため、
   `SpineActionController.m_MusicData`（`Init` 内で `StageBattleComponent.GetMusicDataByIdx` により設定）の `noteData.prefab_name`/`uid` で選択します。
   `m_MusicData` が空のコントローラが存在する記録があるため（`GhostNoteIdentity`）、名前先頭6桁の uid を補助として使います。
3. `NodeInitController.InitWithoutRun` → `SpineActionController.Init(idx, curScene)`（ISIL 456行）。

ノーツはプールから取り出して再利用するのではなく、ノーツごとに個別のインスタンスを持ちます。したがって `Init` Postfix で1回差し替えれば、そのノーツは最後までそのスキンになります。
曲途中のシーン切り替え用シーン別複製（`PreloadTmpGameObject`）は Mod が `IsIgnoreCurrentNoteChecking` で止めているため、カスタム譜面では発生しません（[SCENE_BACKGROUND_SWAP.md](SCENE_BACKGROUND_SWAP.md)）。

### `Init` がスケルトンからあらかじめ保持するもの

- `m_SkeletonAnimation`（`@0x38`）：コンポーネント参照であるため、スケルトンを差し替えてもそのまま有効です。
- `m_Bones`（`@0x40`、`Dictionary<string, Bone>`）：`InitSkField(ska)` が埋めます。`Initialize(true)` でスケルトンを再構築すると
  **古い Bone オブジェクトを指したままになります。** `get_bones` の呼び出し箇所は ISIL 全体で見つかりませんでしたが、安全のため注入後に `InitSkField(ska)` を再実行します（未確認）。
- 掴みノーツは子オブジェクト `Catch` の `BoneFollower.SkeletonRenderer` を `PreloadGameObject` で接続します。ボーン名が異なると追従できない可能性があります。

## 2. カスタムスケルトンが守るべきアニメーション名（アクション契約）

ゲームはアニメーション名を直接呼び出しません。プレハブの `SpineActionController.actionData` に記載された **キー → アニメーション名** の表を経由します。
以下は `gamescene_05` バンドルのプレハブから読み取った値です。カスタムスケルトンに**右側の名前のアニメーションがない場合、その動作でノーツが停止したり見えなくなったりします。**

| プレハブ | `in` | `note_out_g` | `note_out_p` | その他 |
| --- | --- | --- | --- | --- |
| `051001_road_nor_1`（速度 1） | `in_nor_44` | `out_g` | `out_p` | |
| `051002_road_nor_2`（速度 2） | `in_nor_38` | `out_g` | `out_p` | |
| `051003_road_nor_3`（速度 3） | `in_nor_33` | `out_g` | `out_p` | |
| `051004_air_nor_1` | `in_nor_44` | `out_g` | `out_p`（ランダム順フラグ有効） | |
| `051007_road_up_1` | `in_up_30` | `out_g` | `out_p` | |
| `050401_nor_1`（連打） | `in_nor_44` | `out_g` | `out_p` | `note_multihit_hurt` → `hurt_1`・`hurt_2`・`hurt_3` ランダム、`note_multi_alive` → `out_nor_44` |
| `050404_down_1`（連打） | `in_down_27` | `out_g` | `out_p` | 同上 |
| `050301_road_nor_1`（歯車） | `in_nor_44` | | | `note_destroy` → `destroy` |
| `050201_road_nor_1`（ロングノーツ頭） | （空リスト） | | | Spine ではない。下記3節参照 |

- `in_nor_44/38/33` の数字は登場アニメーション長（フレーム数）です。速度 1・2・3 のプレハブがそれぞれ1つずつ使います（[NOTE_SPEED_DT.md](NOTE_SPEED_DT.md)）。**譜面で使う速度の数だけアニメーションを作成する必要があります。**
- 原本 `0510_road.skel` には `in_up_23/26/30`、`in_down_23/26/30`、`in_nor_44_hint`、`standby` も含まれています。1つのスケルトンを複数のプレハブで共有しています。
- ゴーストノーツ（`xx=17`）は `in_nor_44` の `ColorTimeline` で透明になります。Mod のアルファ固定（[GHOST_NOTE_ALPHA_HOLD.md](GHOST_NOTE_ALPHA_HOLD.md)）はスケルトンデータポインタをキャッシュキーにしているため、カスタムスケルトンにも個別に適用されると見られます（未確認）。
- この表はシーン 05 のみを確認したものです。他のシーンは数値（`in_down_27` 等）が異なる可能性があるため、対象プレハブを直接読み取る必要があります。

## 3. 元アセットの形式（`gamescene_05` バンドル）

| 項目 | 値 |
| --- | --- |
| Spine バージョン | `3.8.99`（`.skel` ヘッダ）。Mod のキャラクタースキン JSON も `3.8.99` |
| スケルトン形式 | **バイナリ `.skel`**（`0510_road.skel` 31KB 等） |
| `SkeletonDataAsset.scale` | **0.005**（`0503`、`0503_air`、`0510_road` すべて）。キャラクター注入器は `0.01` 固定 |
| アトラス | 一般モンスターノーツはシーン共用アトラス1枚（`s05_atlas.atlas`、2048×512）を共有。歯車（`0503`）・ロングノーツ胴体（`0509_*`）は別 |
| ロングノーツ（`0502`） | Spine ではなくテクスチャ（`0502_road_body`、`0502_road_note_up` …）と `0502_road_renderer` プレハブ |
| クリスマス | ボスのみ別スケルトン（`0501_christmas.skel`）。ノーツは共用 |

ここから導かれる結論：

- **カスタムノーツ 1つごとに専用の png・atlas・json セットを持ちます。** 共用アトラスを改変する必要はありませんが、マテリアルが変わるためそのノーツ分だけドローコールが増えます。
- `scale` は定数にせず、**差し替え前の元アセットの `scale` を読み取って**新規アセット生成（`SkeletonDataAsset.CreateRuntimeInstance(…, scale)`）に渡します。そうすればシーンごとに異なる値にも追従します。
- バイナリ `.skel` をランタイムで読み込むにはバイト列 `TextAsset` が必要ですが、Unity 2019.4 には `byte[]` コンストラクタがありません。**カスタムスキンは Spine 3.8 エディタから JSON として書き出すことを前提とします。** 元データをベースに編集するにはエディタへ `.skel` をインポートする必要があります（インポート可否は未確認）。
- ロングノーツはこの方式では差し替えられません。テクスチャを差し替える別経路が必要です。

## 4. 実装（2026-11-11、実機未確認）

まず初期スケッチから変わった点を記します。

- **セットはプレハブではなく元のスケルトン名で選択します。** `ska.skeletonDataAsset.name`（`0411_road_SkeletonData`）から末尾を取り除いた
  `0411_road` がゲームルートの `skin test/note/0411_road/0411_road.json·.atlas·.png` に対応します（`NoteSkinRules`、フォルダ規則は `SkinFolderRules`。最初はキャラクターと同じ `skin test/{セット}/` でしたがノーツセットが増えたため同日に `note/`・`character/` へ分離し、旧配置も読み込みます）。ゲームが保持しているアセット参照を使うため、
  名前の部分一致も `m_MusicData` 依存もありません。エディタで原本を取り込んで編集すれば、書き出した名前がそのまま一致します。
  1つのスケルトンを使うプレハブ（速度 1・2・3 等）は一括で差し替わり、契約チェックはプレハブごとに個別に行います。
- **公式曲にも適用します。** 最初はカスタム曲フォルダ `note skin/` のみから読み込んでいましたが、実験段階では公式曲ですぐ確認できる方が速いとの判断から同日に `skin test/` へ移しました。続いて同日に**クリスマス曲のみに**適用するよう絞り込みました
  （`NoteSkinInjector.IsChristmasSong` → `ChristmasFestival.ShouldApplyNoteSkinForCurrentSong`、背景・ボスと同一判定）。
  2026-11-13 からは `config.txt` の `` `공식곡에서도 크리스마스 적용하기` ``（「公式曲でもクリスマスを適用する」）は背景・ボスのみに使い、ノーツスキン判定からは外しています。
  `gamescene_04` バンドルに `0411_road_SkeletonData`・`0411_air_SkeletonData`（scale `0.005`）が存在することを UnityPy で確認しました。
- キャラクター注入器がすでに差し替えたスケルトン（`CustomSkinInjector.IsCachedAsset`）には触れません。
- **初回実測（2026-11-11、シーン 04 公式曲 `0-18`）**：セットの検出には成功したものの、アトラス生成が `Could not find matching atlas page in the texture array` で失敗しました。`SpineAtlasAsset.CreateRuntimeInstance` はアトラスのページ行（`0411_road.png`）を `Texture2D.name` で探しますが、テクスチャ名をログ用の `note:0411_road` にしていたためです。
  現在はテクスチャ名をアトラス先頭ページ行から取得します（`NoteSkinRules.AtlasTextureName`）。ビルドに失敗したセットは同じファイルで再試行しません（ノーツごとに例外ログが溜まらないように）。
- **第2回実測：ノーツが半分サイズになる。** 注入自体は成功（scale `0.005`）しましたがノーツが小さく表示されました。原本 `0411_road.skel`（バンドル）とスキン JSON を比較したところ、**すべてのボーン座標が正確に ½** でした（`body` `11.22,25.41` → `5.61,12.70`、`hp` `y` `150` → `75`。ボーン `scale` 値は同一）。
  ゲーム原本ではキャラクター（`char_1_bunny_SkeletonData` 等）もノーツも scale **0.005** ですが、キャラクター注入器が `0.01` 固定になっていたため、同じ制作フロー（インポートで座標 ½）のスキンがキャラクターでは元の大きさに見えていたわけです（キャラクター JSON が ½ かどうかは原本と直接照合していない推定）。
  ユーザー判断によりノーツもこの慣行に従い、**元の scale × 2**（`NoteSkinRules.RuntimeScale`）で読み込みます。ボーン比率による自動補正案は採用しませんでした。
- 注入は `Init` Postfix でのみ行います。`OnControllerStart` で `Initialize(true)` を呼ぶと再生中状態が消えてしまいます。
- キャラクター・ボスも `Init` を通るため、同じ規則で該当スケルトン名のセットを配置すれば差し替わります（契約チェックも同様に適用）。

コード：`Patches/Skin/NoteSkinInjector.cs`（注入）、`Patches/Skin/NoteSkinRules.cs`（名前・契約規則、`NoteSkinRulesTests`）、
`CustomSkinInjector.BuildAsset`（キャラクター注入器と共有するセットビルダー、`scale` 引数）。以下は初期スケッチです。

### 初期スケッチ

1. `InjectHelper.TryInject` にノーツ経路を追加：`m_MusicData.noteData.prefab_name`（無ければ名前先頭）→ 曲フォルダの `note skin/{prefab_name または uid}/` セットを検索。
   カスタム譜面（`CustomPlaySession.Current.ShouldApplyExperimentChart`）でのみ有効化し、公式曲には触れません。
2. `CustomSkinInjector.GetOrBuild` に `scale` 引数を追加し、キャッシュキーを `(セットパス, scale)` にします。
3. 注入直後の契約チェック：そのプレハブの `actionData` にあるアニメーション名が新スケルトンにすべて存在するか確認し、不足があれば警告を残して**注入をスキップ**します（固まるノーツより元ノーツの方が良いため）。
4. `ska.Initialize(true)` の後に `InitSkField(ska)` を再呼び出し。
5. `Initialize` はノーツごとに呼ばれるため（曲ロード中に数百〜数千回）、ロード時間を計測して記録します。`GetOrBuild` はセットごとに1回だけ生成します。

## 5. 実測で確認すべき項目

- [ ] `Init` Postfix 時点で `m_MusicData.noteData.prefab_name` が埋まっているか
- [ ] `scale 0.005` で作成した JSON スケルトンが原本と同じサイズ・位置で表示されるか
- [ ] `in`/`out_p`/`out_g` 再生、連打 `hurt_*`、歯車 `destroy` が正常か
- [ ] フレームドロップ補正（`NoteAnimationSyncPatch` の `currentAnimationTime` 調整）がカスタムスケルトンでも一致するか
- [ ] ノーツ 1,000個以上の曲でのロード時間差
- [ ] リスタート（`GameRestart`）後もスキンが維持されるか（`OnControllerStart` 経路）
- [ ] フォールバック経路（`0-0`）や公式曲で何も変化しないか
