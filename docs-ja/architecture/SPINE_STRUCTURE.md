[한국어](../../docs/architecture/SPINE_STRUCTURE.md) · [English](../../docs-en/architecture/SPINE_STRUCTURE.md) · [日本語](SPINE_STRUCTURE.md) · [简体中文](../../docs-zh-CN/architecture/SPINE_STRUCTURE.md)

> このドキュメントは韓国語版の翻訳です。

# Spine 構造地図 (Muse Dash 6.7.0)

> 2026-12-05 静的解析。ゲームを起動せず `H:\muse dash hwa\MuseDash_Data` 全体（ファイル 5,224 個: バンドル 5,219 ＋ `.assets` 等）を
> UnityPy で読み込み、抽出した `.skel` 909 個を自作の Spine 3.8 バイナリ解剖器（`tools/spine/skel38.py`）で全数展開しました。
> 909 個すべて**最終バイトまで正確に読み取れ**、パーサーエラーは 0 です。再測定の方法は [10 章](#10-再測定の方法-toolsspine)。
>
> カスタムスキンの作り方は [CUSTOM_SKIN_GUIDE.md](../guides/CUSTOM_SKIN_GUIDE.md)、ノーツ注入経路は
> [NOTE_SKIN_INJECTION.md](../experiments/NOTE_SKIN_INJECTION.md) にあります。このドキュメントはその下敷きとなる**アセットとランタイムの構造**を記します。

## 0. 一目で

| 項目 | 値 |
| --- | --- |
| Spine データバージョン | **3.8.99**（908 個）。例外 1 つ: `welcome_11` の `welcome11.skel` のみ 3.8.90 |
| ランタイム | spine-unity 3.8（`Il2Cppspine-unity`）、シェーダー `Spine/Skeleton`・`Spine/Skeleton Tint`・`Spine/SkeletonGraphic` |
| スケルトン形式 | すべて**バイナリ `.skel`**（ゲーム内に JSON スケルトンなし） |
| テクスチャアルファ | **乗算済みアルファ（PMA）**。マテリアル `_StraightAlphaInput = 0`、ピクセル検査でも PMA |
| 既定倍率 | `SkeletonDataAsset.scale` **0.005**（バトル・ノーツ・勝利／敗北・エルフ）。例外は 3 章 |
| オブジェクト数 | `SkeletonDataAsset` 967、`SpineAtlasAsset` 616、`SkeletonAnimation` 2,450、`SkeletonGraphic` 186、`SkeletonMecanim` 104 |
| ゲームラッパー | `SpineActionController` 2,405 個（バトルのほぼ全 Spine オブジェクトに付属）、ノーツ捕捉用 `BoneFollower` 1,584 個 |

`SkeletonDataAsset`（967）が `.skel`（909）より多いのは、**同じ `.skel` を別のアトラスでもう一度使うアセット**があるためです
（同時押し分身 `*_ghost_SkeletonData` が代表例。4 章）。

## 1. 3 つの描画方式

ゲームは Spine を 3 つのコンポーネントで描画します。どれを使うかによってスキン差し替え方法が変わります。

| コンポーネント | どこに | アニメーションを誰が回すか | 用途 |
| --- | --- | --- | --- |
| `SkeletonAnimation` | ワールド（バトル画面） | ゲームコード（`SpineActionController.PlayByKey` → `AnimationState`） | バトルキャラクター・ノーツ・ボス、ホーム背景、ウェルカム演出 |
| `SkeletonMecanim` | ワールド／UI 配下 | Unity `Animator` コントローラー（`*_Controller`） | ホーム画面キャラクター（`*_main_show`）、エルフ、コンボ演出（`fx_combo_*`）、ショップ看板 |
| `SkeletonGraphic` | UI キャンバス | 開始アニメーション反復（`standby` 等）または UI スクリプト | リザルト画面勝利／敗北、DLC ショップ、ウェルカム、エルフ UI 表示 |

**MOD が現在扱っているのは `SkeletonAnimation` のみです**（キャラクター・ノーツスキン、`SpineActionController.Init` Postfix）。
`SkeletonMecanim` はアニメーション名が Animator クリップと紐付いており、`SkeletonGraphic` はマテリアルが UI 専用（`SkeletonGraphicDefault`）のため、
同じインジェクターをそのまま使えません（9 章）。

## 2. アセットがどこにあるか（バンドル分類）

`.skel` が入っているバンドルは 272 個です。バンドル名（ハッシュ前半）基準の分類:

| 分類 | バンドル名 | `.skel` 数 | コンポーネント | 備考 |
| --- | --- | --- | --- | --- |
| ノーツ・ボス | `gamescene_01`～`12_assets_all` | 475 | `SkeletonAnimation` | シーンごとに 38～60 個。通常ノーツはシーン共用アトラス（`s05_atlas` 等） |
| ノーツ変種 | `gamescene_NN_fool`・`_cy` 等 | 0 | `SkeletonAnimation` | スケルトンなしで**本バンドルの `SkeletonDataAsset` を外部参照**するプレハブのみ |
| 共用ノーツ | `gamescene_common` | 5 | `SkeletonAnimation`・`SkeletonGraphic` | ハート（`0002_hp`）・音符（`0003_score`）・壁（`0011_wall`）・東方アイテム |
| キャラクター バトル | `char_N_名前_battle` | 85 | `SkeletonAnimation` | 4 章 |
| キャラクター ホーム | `char_N_名前_main` | 72 | `SkeletonMecanim` | `*_main_show`、**scale 0.5** |
| キャラクター 勝利 | `char_N_名前_victory` | 59 | `SkeletonGraphic`（一部 Mecanim） | `standby` 反復 |
| キャラクター 敗北 | `char_N_名前_fail` | 52 | `SkeletonGraphic`（一部 Mecanim） | `standby` 反復 |
| キャラクター 共用 | `char_N_common`、`char_common_battle` | 15 | — | 影 `char_N_shadow`、猫の影 `char_0_shadow_cat` |
| エルフ | `elfin_*` | 16 | `SkeletonMecanim` ＋ `SkeletonGraphic` | 同じ 1 つの SkeletonData を両コンポーネントで共用 |
| ウェルカム（起動演出） | `welcome_01`～`42` | 57 | 3 つすべて | オーディオイベントを持つスケルトンが多い（5 章） |
| ホーム背景 | `pnlhome`、`pnlhome&navigation` | 17 | `SkeletonAnimation`・`SkeletonGraphic` | オーシャンワールド背景 scale 0.5 |
| DLC ショップ | `pnldlc` | 9 | `SkeletonGraphic` | ロゴ・星・稲妻など scale 0.01 |
| 曲選択看板 | `pnlstage` | 8 | `SkeletonMecanim` | `advertising_*`、ミクロゴ |
| 会社ロゴ | `pnlwelcomecommon` | 6 | — | peropero/hasuhasu ロゴ |
| コンボ演出 | `gamemain` | 5 | `SkeletonMecanim` | `fx_combo_0/1/2`（＋東方ブラック版） |
| デイヴ コラボ | `gamescene_dave`、`spi_*`（魚 19 種） | 28 | `SkeletonAnimation` | 魚 scale 0.01 |

**1 作目のアルバムカバーは Spine ではありません。** 名前に `cover`・`album`・`jacket` を含む `SkeletonDataAsset` は 1 つもなく、
曲選択バンドル（`pnlstage`）の Spine は看板（`advertising_*`）とミクロゴ（`miku_buy_LOGO`、`miku_name`）だけです。

## 3. 倍率 (`SkeletonDataAsset.scale`)

| 値 | どこ |
| --- | --- |
| **0.005** | バトルキャラクター・影・分身、ノーツ・ボス、勝利／敗北画面、エルフ、ウェルカムの大半 |
| 0.5 | ホーム画面キャラクター `*_main_show`、ホーム オーシャンワールド背景（`main_bg_OceanWorld_*`） |
| 0.01 | DLC ショップ装飾（`logo`、`star`、`wing`、`lightning`）、デイヴの魚（`spi_*`）、一部ホーム会話エフェクト |

0.5・0.01 側は親トランスフォームの倍率が異なると見られます（未確認）。スキンを作る際は**差し替える元アセットの scale を読み取って**使う現在の方式（`NoteSkinRules.RuntimeScale`）を守れば問題ありません。

## 4. キャラクター 1 名の構成（`char_1_rock` ベース リン例）

| バンドル | スケルトン | ボーン / スロット / アニメ | 描画対象 |
| --- | --- | --- | --- |
| `char_1_common` | `char_1_shadow` | 4 / 1 / 22 | バトル影（`rock_girl_battle_shadow`） |
| `char_1_rock_battle` | `char_1_rock` | 44 / 25 / 30 | 本体 `rock_girl_battle`、分身 `rock_girl_battle_ghost` |
| 〃 | `char_1_rock_cat` | 3 / 23 / 31 | 猫姿 `_cat`、`_cat_ghost` |
| `char_1_rock_main` | `1_rock_main_show` | 126 / 64 / 15 | ホーム画面（`SkeletonMecanim`、scale 0.5） |
| `char_1_rock_victory` | `1_rock_victory`（+`_hexie`） | 108 / 48 / 1 | 勝利画面（`SkeletonGraphic`） |
| `char_1_rock_fail` | `char_1_rock_fail` | 70 / 29 / 2 | 敗北画面、スキン `default`・`rock` |

変形ルール:

- **分身 `_ghost`**: 本体と**同じ `.skel`・同じ `.atlas`** を使いつつ `SpineAtlasAsset` を別に持ち、マテリアルだけ専用シェーダー（`char_N_*_ghost_Material`）に差し替えます。
  そのため `SkeletonDataAsset` だけもう 1 つ存在します。MOD が分身キャッシュを別途持つ理由です（[HANDOVER_NOTES.md](HANDOVER_NOTES.md) 1 節）。
- **猫姿 `_cat`**: ボーン 3 本（`root`、`body_X`、`body_Y`）に**動作ごと 1 スロット**（`run`、`jump`、`perfect1`…`perfect4`、`hurt`、`die` 等 23 個）を置き、
  アニメーションが該当スロットだけを有効にする**絵差し替え式**です。ボーンアニメーションスキン方式では差し替えにくいです。
- **規制版 `hexie`**: 別スケルトン（`*_hexie.skel`、オブジェクト名 `review`）か、1 つのスケルトン内のスキン `hexie`/`origin`
  （`char_1_bunny`、`char_3_evil`、`char_3_magic`、`char_3_maid` バトル）に分かれます。バトルプレハブの `initialSkinName` が `origin` のものがこれです。
- **マッスル `_muscle` / `musclerin`・`muscleburo`・`musclemarija`**: 別キャラクタースケルトン。後者 3 つはアニメーション 12 個（`in`、`run`、`road_hit_*`、`face_1~3`）だけの簡易版です。
- **東方ブラック**: `*_Material_touhou_black` マテリアルと `SkeletonRendererCustomMaterials`（531 個）で上書きします（スケルトンはそのまま）。

## 5. スケルトン内部（909 個全数）

| 項目 | 値 |
| --- | --- |
| アタッチメント種類 | region 27,416 · mesh 19,383（うちウェイト付きメッシュ 15,643） · clipping 604 · linkedmesh 420 · path 40 |
| コンストレイント | IK あり 148 個、transform 52 個、path 16 個 |
| スキン | 大半は `default` 1 つ。2 つ以上は 75 個（規制版 `hexie`/`origin`、レーサー `Mad`/`Normal`、胴体がスキンにのみあるノーツ `0301`・`0307` 等） |
| ブレンド | スロット基準 normal 38,572 · additive 453 · multiply 91 · screen 69 |
| ティントブラック（暗色） | スロットに dark color があるスケルトン 144 個、two-color タイムラインを使うもの 120 個 → マテリアルが `Spine/Skeleton Tint` である理由 |
| メッシュ変形 (deform) | アニメーションに deform キーがあるスケルトン 428 個 |
| 描画順キー | 488 個 |
| エディタ情報 (nonessential) | 含む 623 個 / なし 286 個。含むものの FPS は 30（619 個）、60（4 個） |

**Spine イベントはバトルロジックでほとんど使いません。** イベントがあるスケルトンは 30 個で、バトル側は `char_1_racer`（`BoomMusic`、`ScreenShakes`）と
ノーツ `0301`（`0301_portal`）の 2 つだけです。残りはウェルカム・ホーム・勝利演出用であり、13 個はオーディオパス（`*.mp3`/`*.ogg`）をイベントに含んでいます。
バトル判定タイミングは Spine イベントではなくゲームの `SkeletActionData.actionEventIdx`（6 章）とノーツデータが決めます。

## 6. アニメーション契約

### 6.1 キャラクター: アクションキー → アニメーション

バトルキャラクタープレハブの `SpineActionController.actionData`（`SkeletActionData[]`）は**ゲームが呼ぶキー → アニメーション一覧**の表です。
キー名 27 個はキャラクター共通です（`char_run`、`in`、`char_hurt`、`char_jump_hurt`、`char_die`、`char_press`、`char_atk_miss`、`char_atk_g`、`char_atk_p`、
`char_jump`、`char_jumphit`、`char_jumphit_great`、`char_downhit`、`char_downpress`、`char_uphit`、`char_uppress_start`、`char_uppress`、`char_uppress_end`、
`char_uppress_hurt`、`char_big_press`、`char_bighit`、`char_up_press_s`、`char_down_press_s`、`char_up_press_s2b`、`char_down_press_s2b`、
`char_up_press_b2s`、`char_down_press_b2s`）。魔理沙だけ `char_fly` が追加であります（`rock`・`marisa`・`bloodheir`・`rin` 比較）。

`SkeletActionData` フィールド: `name`（キー）、`actionIdx`（アニメーション名配列）、`isRandomSequence`（配列からランダムに 1 つ: `char_atk_p` → `road_hit_perfect_1~4`）、
`isEndLoop`（最後のものを反復）、`protectLevel`/`isSelfProtect`（より低い動作が途切れさせないよう保護）、`actionEventIdx`（アニメーションごとのゲーム側イベント番号、値 0・4・6・7・10 を観測、意味未確認）。

**キャラクターごとに異なるのは右側のアニメーション名です。** 例: ベースリンは `in` アニメーションがなくキー `in` → `run`、`up_hit` がなく `char_uphit` → `air_hit_perfect_4`。
同じキャラクターの猫姿は `in` → `in`、`char_uphit` → `up_hit` です。

アニメーション名セットは 2 世代に分かれます。

- **第 1 世代 30 種**（`rock`、`rampage`、`bunny`、`santa`、`sleepy`、`worker`、`jk`、`joker`、`pilot`、`robot`、`zombie`、`black`、`evil`、`magic`、`maid`、`violin`、`yume`、`neko`）:
  `run` `standby` `jump` `jump_hurt` `hurt` `die` `press` `up_press_hit` `down_hit` `down_press_hit` `double_hit_1~2`
  `road_hit_perfect_1~4` `road_hit_great_1~3` `road_hit_miss` `air_hit_perfect_1~4` `air_hit_great_1~3` `air_hit_hurt` `air_press_end` `air_press_hurt`
- **第 2 世代**: 第 1 世代から `standby` を抜いて `in`・`up_hit` を追加（`pirate`、`racer`、`thief`、`diver`、`exorcist`、`dancer`、`sister`、`spectre`、`miku`、猫姿すべて等）。
  ここにキャラクター固有動作が付きます: オーラ `*_bug`、ブラッドハイアー `*_big`・`big_small`・`small_big`、アーミヤ `*_fever_*`、霊夢・魔理沙 `air_die`・`fever`・`jump_to_down`、
  リン・レン `*_cheer_*`（打撃の半分を応援動作に置換）、W `*_perfect_5`、クリア `hit_miss`、レジェンドブロウは `*_perfect_4` なし、競走馬は 22 個短縮版。

MOD のキャラクタースキンは原本と同じアニメーション名をすべて持っています（5 種確認、8 章）。
キャラクタースキンにもノーツのような契約検査を入れるなら、そのプレハブの `actionData` に出てくる名前だけを見れば十分です（`tools/spine/actiondata.py` でダンプ）。

### 6.2 ノーツ・ボス: 命名規則

シーンバンドル 475 個のスケルトンのアニメーション名を数字だけ `N` に置換して数えると:

| パターン | 個数 | 意味 |
| --- | --- | --- |
| `in_nor_N` / `in_up_N` / `in_down_N` | 603 / 381 / 273 | 登場（飛行）アニメーション。`N` ＝ 長さ（フレーム、30fps）→ ノーツ速度段階（[NOTE_SPEED_DT.md](../experiments/NOTE_SPEED_DT.md)） |
| `out_p` / `out_g` | 383 / 383 | パーフェクト・グレイトで叩かれたとき |
| `standby` | 361 | 待機 |
| `in_boss_N_N`, `boss_N_nor_N`, `boss_N_up_N`, `boss_N_down_N` | 345 / 156 / 12 / 12 | ボスが投げる発射体 |
| `hurt_N`, `out_nor_N` | 48 / 36 | 連打（サンドバッグ）命中・見逃し |
| `destroy` | 62 | 歯車破壊 |
| `in_N_old`, `in_up_N_old`, `in_nor_N_explode`, `in_nor_N_hint` | 57 / 39 / 57 / 7 | ロングノーツ・爆発・ヒント変種 |

ボスは `NN01`・`NN02`・`NN03` 系列（18 個）で、たとえば `0401` は `in` `out` `standby` `hurt` `outside`
`close_atk_1_48` `far_atk_1(_start/_standby/_end)` `multi_atk_48(_end)` `multi_atk_hurt(_end)` `atk_1_to_2` 等 24 個です。
ノーツ 1 つの元スケルトンは複数速度のアニメーションをすべて持っており（`0411_road`: `in_nor_33/38/44`、`in_up_23/26/30`、`in_down_23/26/30`、`out_p`、`out_g`、`standby`）、
プレハブがそのうち 1 つを `actionData` で選びます。

## 7. ゲームコード側の構造

```text
BaseSpineObjectController (idx, m_Sac, m_Renderer, m_CatchAir/Ground …)
 ├─ BaseEnemyObjectController     ノーツ・ボス
 ├─ GirlActionController          バトルキャラクター
 ├─ SubGirlActionController / MultiGirlActionController
SpineActionController (MonoBehaviour, 上記コントローラーの m_Sac)
 ├─ m_SkeletonAnimation, m_Bones(Dictionary<string, Bone>: InitSkField が充填)
 ├─ actionData / m_FeverActionData : SkeletActionData[]
 ├─ Init(idx, scene) → InitSkField / DoctorSkInit / MikuSkInit / CryptonSceneInit / JkSkillInit
 └─ PlayByKey(key) → TryGetSkeletActionData → PlayByData → SetAnimation/AddAnimation
```

- **ノーツ捕捉位置**: ノーツプレハブの子 `Catch` が `BoneFollower` でボーンに追従します。対象ボーンは `Y`（1,177 個）、`body`（240）、`pc`（102）、`above_Y`（6）。
  カスタムノーツスケルトンではこれらのボーン名を消してはいけません。
- **ゲーム自体のスケルトン差し替え機構**（スキン注入の手本）:
  - `SpineActionController.Init` 内の `DoctorSkInit`・`MikuSkInit`・`CryptonSceneInit`: 条件に応じてノーツの `SkeletonDataAsset` を変えます。
  - `SkinSwitchController`（`elfin_egg`）: `SkeletonGraphic` へ `switchSkeletonDataAssets` リストを順番に入れます → **UI Spine を差し替える公式経路**。
  - `SpineSkeletonGraphicOption`（ローカライズ）: 言語ごとに `SkeletonGraphic` の `SkeletonDataAsset` を変えます。
  - `ReplaceSpine`/`ReplaceSpinePart`: `SkeletonAnimation` または `SkeletonMecanim`＋`Animator` にアセットと `RuntimeAnimatorController` をまとめて差し替えるツールですが、6.7.0 バンドルでは使用箇所がありません。
- UI 側: `CharacterUISpineAnimationController`（勝利／敗北 `SkeletonGraphic` 順次再生）、`PreWarmChildrenSkeletonGraphic`、`AddtiveSkeletonAnimationController`。

## 8. テクスチャ・マテリアルとスキン慣行の検証

- バトル・ノーツマテリアルは `Spine/Skeleton`（ティントブラックがあれば `Spine/Skeleton Tint`）、UI は `Spine/SkeletonGraphic` ＋ `SkeletonGraphicDefault`。
  すべて `_StraightAlphaInput = 0` でテクスチャも PMA です（半透明ピクセルの 99.5% 以上が RGB ≤ アルファ、残りは圧縮ノイズ水準）。
  ユーザーカスタムスキン png（キャラクター 5 種・ノーツ 14 種）も同じ検査で PMA と判定されました。**Spine 書き出しの「乗算済みアルファ（Premultiply alpha）」はオンのままにしておきます。**
- アトラスは 3.8 テキスト形式（`ページ.png` / `size` / `format: RGBA8888` / `filter: Linear,Linear` / `repeat: none`）。ページが複数枚ならマテリアルも枚数分あります。
- **「スキンファイルは原本の ½ 座標」慣行を原本 `.skel` と直接照合しました（2026-12-05）。** キャラクター 5 種（`char_1_rock`・`char_1_rampage`・`char_1_sleepy`・`char_3_black`・`char_3_violin`）と
  ノーツスキン 14 個すべてでボーン位置比率の中央値が 0.500 であり（ノーツ一部 0.4998～0.4999）、ボーン数・アニメーション名も原本と同じでした。
  これまでキャラクター側は「症状から見た推定」でしたが、今は実測です。

## 9. 2 作目 (MD2) への示唆

AGF 2026 現地情報によれば、2 作目は **Live2D なしで Spine のみを使い、アルバムカバーは Spine ＋ 3D 混用**です（2 作目リポジトリ `docs/MD2_LAUNCH_CHECKLIST.md` 8 章 H）。
1 作目の構造から引き出せること:

1. **カバーは UI のため `SkeletonGraphic` である可能性が高いです**（推定）。1 作目で UI キャンバス上の Spine は勝利／敗北・DLC・ウェルカムすべて `SkeletonGraphic` でした。
   今の MOD のインジェクターは `SkeletonAnimation`（`skeletonAnimation.skeletonDataAsset` 差し替え ＋ `Initialize(true)`）のみを扱うため、カバーには
   `SkeletonGraphic.skeletonDataAsset` 差し替え ＋ `Initialize(true)` ＋ マテリアルを `SkeletonGraphicDefault` 系に置く経路が新しく必要です。
   ゲームの `SkinSwitchController` がまさにこの仕事をするため、2 作目でも同じ名前の機構から探します。
2. **カバーが `SkeletonMecanim` なら**スキンのアニメーション名が Animator クリップ名と一致する必要があります。アセットだけ変えず `ReplaceSpinePart` のようにコントローラーも併せて見ます。
3. **バージョンを先に確認**: 発売日に `.skel` 1 つを `python -I tools/spine/skel38.py <ファイル>` で開けば 1 行目にバージョンが出ます。
   3.8 でなければ（例: 4.x）バイナリ形式が異なりこのパーサーと 1 作目スキン（3.8.99 JSON）はそのまま使えないため、Spine エディタから書き出し直す必要があります。
4. アクションキー表（`actionData`）・`BoneFollower` ボーン名・PMA・½ 座標慣行は、2 作目初ダンプで同じツールにより即比較できます。

## 10. 再測定の方法 (`tools/spine/`)

すべて読み取り専用でありゲームを実行しません。Python 3.12 ＋ UnityPy 1.25（＋ Pillow、numpy は PMA 検査時のみ）。

| スクリプト | すること | 例 |
| --- | --- | --- |
| `scan_bundles.py` | 全バンドルから Spine 関連 MonoBehaviour・TextAsset 一覧を jsonl 化（ワーカー 10 個で約 95 秒） | `python -I tools/spine/scan_bundles.py "H:/muse dash hwa/MuseDash_Data" out/all.jsonl 10` |
| `census.py` | 上記結果から `.skel` のあるバンドルだけ開き直して全解剖 → 要約 jsonl（約 7 秒） | `python -I tools/spine/census.py "H:/muse dash hwa/MuseDash_Data" out/all.jsonl out/census.jsonl` |
| `skel38.py` | `.skel` 1 つを解剖。`--json` でボーン・スロット・スキン・アタッチメント・アニメーション別タイムラインまで | `python -I tools/spine/skel38.py 0411_road.skel` |
| `actiondata.py` | バンドル内プレハブの `actionData` 表を出力 | `python -I tools/spine/actiondata.py <char_1_rock_battle バンドル> girl_battle` |
| `extract.py` | バンドルグループから `.skel`/`.atlas`/png を取り出し `sv-cli`・Spine エディタで読めるよう保存 | `python -I tools/spine/extract.py <バンドルフォルダ> out char_1_rock_battle` |

出力（`out/`）はリポジトリ外（スクラッチフォルダ）に置いてください。ゲームアセットが含まれます。

`skel38.py` は spine-csharp 3.8 `SkeletonBinary` と同じ順で読み、最後まで読んだバイト数がファイルサイズと同じか（`parse=OK`）を自己検証します。
`sv-cli info`（spine hwa）はアニメーション・スキン一覧しか出さないため、ボーン・スロット・イベント・コンストレイントが必要なときにこれを使います。

## 11. 不明な点

- `SkeletActionData.actionEventIdx` の値（0・4・6・7・10）の意味。ISIL で `PlayByData` を見れば判明するはず。
- `*_main_show`（0.5）・DLC 装飾（0.01）の倍率が 0.005 と異なる理由（親倍率と推定）。
- エルフの `SkeletonMecanim` オブジェクトと `SkeletonGraphic`（`*_main_show`）のうちバトルに出てくる側。
- `gamescene_NN_fool` のノーツが参照する外部 `SkeletonDataAsset` が本シーンバンドルのものと同じか（CAB パス ID までのみ確認）。
