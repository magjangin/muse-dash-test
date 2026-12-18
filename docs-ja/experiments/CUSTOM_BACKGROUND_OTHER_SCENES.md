[한국어](../../docs/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) · [English](../../docs-en/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) · [日本語](CUSTOM_BACKGROUND_OTHER_SCENES.md) · [简体中文](../../docs-zh-CN/experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md)

> このドキュメントは韓国語版の翻訳です。

# カスタム背景（テーマ）可能性：scene_10 以外の残りシーン調査（調査のみ、2026-11-14）

[CUSTOM_BACKGROUND_FEASIBILITY.md](CUSTOM_BACKGROUND_FEASIBILITY.md)（scene_10 基準）と同じ手法で、残りのシーン（01〜09、11、touhou_black、および `_cy`/`_fool`/`dave`/`common` バンドル）をバンドルデータで確認した記録です。コードはまだありません。ロード経路（`InitSceneObject` 単一生成経路）は上記文書第1節と全シーン共通のため繰り返しません。

- 手法：UnityPy（`FALLBACK_UNITY_VERSION=2019.4.41f1`）で `gamescene_*.bundle` 30個を読み、`scene*` ルート別のコンポーネント・スプライト・アニメーションクリップを集計しました。再実行：`python scripts/scene_survey.py`（結果 JSON は `%TEMP%\_scene_survey.json`）。
- スプライトサイズ・PPU はバンドル2つを同時に開かないと解決しない参照があるため別途読み込みました（下記 scene_11）。
- ISIL・Ghidra でコードを新しく見た点はありません。以下はすべて **バンドルデータ** から得た内容です。

## 1. 全シーン共通で確認されたこと

| 項目 | 結果 |
| --- | --- |
| スプライト差し替えカーブ（`m_PPtrCurves`） | **全シーン AnimationClip すべて 0個。** scene_10 で見たのと同じく、スプライトを変えてもアニメーションが元の絵へ戻しません |
| スプライト PPU | 確認した全スプライトが 100（1ユニット = 100px） |
| 絵の形式 | 背景の地はすべて `SpriteRenderer`。Spine は 03・07・08・12 の動く小物にのみ存在（scene_10 文書 1-2節表と一致） |
| スクロール方式 | **旧型**：01〜09 はレイヤー親の `Animator` が位置カーブを反復（クリップ長がそのまま反復周期）。**新型**：10・11・12 は `Scrollable`/`OffsetGroup`/`SceneScrollableControl` |
| `_cy` バンドル | シーンルート・プレハブがなく **スプライトアトラステクスチャ1枚＋Sprite 数個** のみです（01：8個、02：5個、04：15個＋クリップ1個、05：4個＋クリスマスアトラス、06：1個）。通常バンドルの同シーンが参照する追加アトラスと見られ、どの条件で使われるかは確認できていません |
| `_fool` バンドル | シーンバンドルではなくエイプリルフール演出オブジェクト（`ParGuText`、`CatchCircle` 等、01_fool は GameObject 297個）であり、`gamescene_11_fool` は `Scene11_Aprilfoolsday` テクスチャ1枚です |
| `gamescene_dave` | デイヴ・ザ・ダイバー ミニゲーム（`dave_game_main`、`DaveGameAnimationController`、`SkeletonPartsRenderer`）。背景シーン（`scene_NN`）ではなく `SpriteRenderer` もなし |
| `gamescene_common` | ノーツ・ボス・UI エフェクトプレハブ集（`SpineActionController` 等）のため背景とは無関係 |

> クリップのカーブは Generic クリップのため `m_MuscleClip`・`m_ClipBindingConstant` に入っています。位置/回転/大きさの数はバインディングの `typeID`・`attribute` で数え、スプライトカーブのみ `m_PPtrCurves` に別途あるためその長さで判定しました。

## 2. シーン別サマリー

| シーン | SpriteRenderer（固有スプライト） | Spine | 最上位の子 | シーン専用スクリプト | スクロールクリップ（反復周期） |
| --- | --- | --- | --- | --- | --- |
| 01 | 1714 (32) | 0 | `Bg` `Mid` `Near` `Near_air` | `DoublePlaySceneObjControl`, `DefaultEggControl` | `s01_floor` 0.75s, `s01_floor_air` 0.75s, `s01_well`/`_1`〜`_5` 8〜11s |
| 02 | 4183 (66) | 0 | `Bg` `Far_1` `Far_2` `Mid_2` `Near` `far_bg` `far_rocket` | `SpriteMask` 48個, `DOTweenAnimation`, `DefaultEggControl` | `s02_floor` 18.67s, `s02_far` 12s, `s02_Far_2` 13s, `s02_Mid_2` 5.25s 他 |
| 03 | 220 (49) | **35** | `Bg` `Default` `Far` `FxGhost_special` `FxParticle` | `DefaultEggControl`, `Localization` 34個 | `s03_floor` 0.5s, `s03_closs_shot` 0.45s, `s03_long_shot` 4s, `s03_medium_shot` 15s |
| 04 | 330 (33) | 0 | `Bg` `Far` `Mid` `Near` `rain_sfx` | `DefaultEggControl` | `s04_floor` 2.83s, `s04_far` 3.17s, `s04_mid` 20s |
| 05 / _christmas | 64 (19) / 81 (20) | 0 | `Far` `Mid` `Near` `s05_scene_sfx` | `BACandyEggHandler` 2個（非クリスマスのみ） | scene_10 文書第6節参照 |
| 06 | 774 (62) | 0 | `Bg` `Bg_cat` `Bg_cat _Cy_static` `Bg_moutain` `Bg_tree_Touhou` `Far ` `FxParticle` `Light` `Mid` `Near` `far_floor` | `DOTweenAnimation` 9個, `DefaultEggControl` | `s06_floor` 0.8s, `s06_far` 12s, `s06_mid` 20s, `s06_bg_moutain` 21s |
| 07 | 256 (23) | 4（観覧車） | `GameObject` `Near_road` `cloud` `far` `farlight_all` `mid` `par_star` `sky` `stars` | `GameAudioVisualization`, `GCClip` 128個（`DefaultEggControl` なし） | `s07_road` 4.08s, `s07_far` 89.9s, `s07_mid` 80s, `s07_cloud` 50s |
| 08 | 821 (68) | 2（月 `08_moon`） | `Bg` `Far_all` `Ice_all` `Mid_A_0` `Mid_A_all` `Mid_B_1` `Mid_B_all` `Mid_color` `Near_all` `water` | `DefaultEggControl` | `08_road` 18s, `08_near` 12s, `08_far`/`_far_2` 32/30s, `08_ice` 11.3s |
| 09 | 512 (69) | 0 | `Bg` `Far_all` `Mid_A_all` `Mid_B_all` `Mid_color` `Near_all` `par_leaves` | なし（`DefaultEggControl` もなし） | `09_near_floor` 10.5s, `09_far_a` 28s, `09_far_c` 60s |
| 11 | 296 (53) | 0 | `ScrollableGear` `par_star` | scene_10 と同じクリプトン系統構成（`CryptonEggControl`、`Scrollable` 8個等） | 新型 `Scrollable` |
| touhou_black | 3 (2) | 0 | `Touhou_black` | `SceneSubControl` のみ | なし |

固有スプライト数は1枚絵の名前基準のため、同じ絵を複数回使うシーンはレンダラー数よりずっと少ないです。したがって **スプライト名 → PNG 差し替え方式（scene_10 文書第4節 A案）では1シーンあたり 20〜70枚だけ描けば済みます。**

### 最大のスプライト（描きやすい手がかり、横×縦 px）

| シーン | 大きいスプライト上位3件 |
| --- | --- |
| 01 | `s01_well_1_ba3` 511×271, `s01_well_1_ba4` 511×255, `s01_well_1_ba2` 511×255 |
| 02 | `S02_Station` 584×316, `mid_B5_Arknights` 1618×96, `S02_word` 1198×125 |
| 03 | `S03_Candles` 1858×471, `s03_far` 550×481, `s03_well_2` 250×660 |
| 04 | `s04_building_b4_Touhou` 568×640, `s04_Arknights_5` 664×464, `s04_Arknights_3` 725×356 |
| 05 | `s05_far_tree` 1250×513, `s05_floor` 1530×394, `s05_garbage_can_ba` 1318×428 |
| 05 クリスマス | `s05_far_tree_christmas` 1250×640, `s05_floor_christmas` 1530×394, `s05_bg_christmas` 666×620 |
| 06 | `far_uuz_tree_Touhou` 716×856, `middle_girl_Touhou` 692×556, `mountain` 460×440 |
| 07 | `tower` 647×1202, `roller_coaster_b` 789×531, `roller_coaster_a` 673×453 |
| 08 | `moon5` 1381×604, `sakura_tree 1` 990×672, `tree` 888×719 |
| 09 | `planet_glow` 923×923, `planet_01` 709×709, `floor_n_02` 1040×263 |
| 12 | `s12_far_c` 1893×719, `s12_middle_BIGb` 1575×729, `s12_far_b` 1565×661 |

（`s10_bg` のように 16×16 片を引き伸ばして使う絵はこの表にありません。この順位は元画像サイズであり、画面上の占有サイズは `scale` まで見る必要があります。）

## 3. シーン別に目立つ点

- **scene_01**：床（`s01_floor`）と空中床（`s01_floor_air`）が各自 0.75秒周期で別々に回ります。床照明は `s01_floor_light_standby/_act` が `SpriteRenderer` 色（クラス 212）のみ変更します。`DoublePlaySceneObjControl`（名前上2人プレイ用）はこのシーンにのみ存在し動作は見ていません。
- **scene_02**：`SpriteMask` 48個とレンダラー 4183個で最重量です。スプライト名に `Arknights`・`Touhou`・`cy` が付いた変形（`mid_B5_Arknights`、`mid_B5_Touhou`、`s02_mid_h7B_cy`、`mid_F2_tuzi_Arknights`）と対応クリップ（`s02_mid_B5_arknights` 25.9秒）があります。**名前だけ見てどの曲でオンになるか断定しません**（12番をアークナイツと書いて外れた先例、CUSTOM_CHART_GUIDE 第5節）。点灯条件は `DefaultEggControl` を別途読んで初めて分かります。
- **scene_03**：唯一背景に **Spine が 35個**（`Fire`、`Ghost2` 等、井戸 `Well1/3`・`Well3_special`・`Well3_Wacca`・`Well3_Touhou` 配下）あります。井戸変形が `Default/Mid/` 配下で曲種類別に分かれており `FxGhost_special` は別途あります。地（`Bg`・`Far`）はスプライトのため差し替え可能ですが、井戸の炎・幽霊は Spine のため scene_12 と同じ問題（差し替え不可、非表示化や Spine スキン方式が必要）があります。
- **scene_04**：固有スプライトが 33個と少なく `s04_Arknights_1~5`、`s04_building_b4_Touhou` のようなコラボ変形が混ざっています。`_cy` バンドルに `s04` クリップ1個とコントローラが別途あります。スプライト差し替えに最も負担が少ないシーン候補です（Spine 0、スクロールクリップ 3個）。
- **scene_05**：すでに scene_10 文書第6節で扱いました。この調査で追加されたのは、クリスマス版（`scene_05_christmas`）が **同じバンドルに別ルート** として存在しスプライトが `_christmas` 接尾辞で別にあること、非クリスマス版にのみ `BACandyEggHandler` があることです。クリスマス版の飛行クリップは `s05_long_shot_christmas`（11.17秒、位置 5個）です。
- **scene_06**：クリップ `s06_cat_ball_cy` が位置 19・大きさ 19・回転 11個で最も複雑なカーブ1塊です。最上位に `Bg_cat _Cy_static`、`Bg_tree_Touhou` のようにコラボ専用子要素があり、**`Far `（末尾空白）** のように名前に空白が付いたノードがあるためパスで探す際注意が必要です。
- **scene_07**：`GameAudioVisualization` ＋ `GCClip` 128個（scene_10 と同じバー可視化）。スクロール周期が非常に長いため（`far` 89.9秒、`mid` 80秒）継ぎ目が目立ちにくいです。観覧車 Spine 4個（`sky_wheel_1`）が `mid/roller_coaster_A` 配下にあります。`DefaultEggControl` がない2シーン（07、09）の1つです。
- **scene_08**：`Mid_B`・`Mid_A` クリップが位置 12〜13個持ちで木・家が個別カーブを持ちます（`08_mid_B` 位置 13、`08_mid_A_1` 位置 12）。スプライト名を変えても位置カーブはそのままのため絵の大きさを大きく変えるとずれます。Spine は月（`08_moon`）1種のみです。曲 uid でオンになる Bad Apple モノクロ演出は別バンドル `gamescene_touhou_black`（scene_touhou_black、スプライト 3個）へ行きます。
- **scene_09**：クリップに会話ウィンドウ（`dialog_change_m/n`、`dialog_recover_m/n`）が入っています。位置ではなく **回転カーブ 15〜48個** 持ちのためこのシーンのみ背景内にセリフ演出がある模様です（動作は未確認）。`planet_glow`（923×923）・`planet_01` が大きな背景地です。
- **scene_11**：**scene_10 の絵をそのまま使います。** バンドル2つを一緒に開いてスプライトを解いたところ、固有スプライト 53個中 52個が `scene_10_miku` と同名で、`rin_len` とは 29個のみ重なります（残り1個は解けない参照）。自バンドルにアトラスがなくスプライトが scene_10 バンドルを指しているため（自バンドルには AnimationClip も 0個のためアニメーションも scene_10 側を使うと見られるが参照を直接確認はしていない）、`gamescene_11` バンドルだけ開くとスプライト名が1つも解けません。そのため CUSTOM_CHART_GUIDE 第5節の「バンドルが小さい（370KB）」はこのせいであり、先の「LEN舞台」推定が根拠薄弱とした判断も正しいです（スプライトはミク版基準）。**差し替え方式を名前基準で作ると scene_10 PNG が scene_11 にも同時適用されます**（意図した動作か決める必要あり）。曲途中転換は 1〜10・12 のみ可能とされているため 11 は曲全体シーンとしてのみ使われます。
- **scene_12**：scene_10 文書第5節参照（変更なし）。
- **touhou_black**：`scene_touhou_black` は `Touhou_black` 子要素1つにスプライト 3個（固有 2個）のみです。`TouhouLogic.ReplaceBadAppleScene` が名前を差し替えて呼ぶ対象です。差し替える絵が最も少ないシーンです。

## 4. カスタム経路への影響（scene_10 文書第4節基準で整理）

| 案 | 可能なシーン | 備考 |
| --- | --- | --- |
| A. スプライト名 → PNG 差し替え | **全シーン** | スプライト差し替えカーブがないため安全。01・02・06・08 はレンダラー数が多く初回ロード時 `GetComponentsInChildren` コストがあり得るためシーンあたり1回だけ回してキャッシュすべき（`InitSceneObject` はシーン生成時のみ呼ばれる） |
| 小物 Spine（03 井戸・07 観覧車・08 月・12） | 03・07・08・12 | A案では変わらない。該当 `SkeletonAnimation` オフまたは Spine スキン差し替えが必要 |
| B. スクロール値調整 | **10・11・12 のみ** | 01〜09 は位置カーブがクリップ固定のため周期・距離調整不可。同間隔で反復する絵のみ入れないと継ぎ目が見える |
| 曲途中転換 | 1〜10・12 | `InitSceneObject` 1箇所で作られるため同じ Postfix で処理される（scene_10 文書第1節） |

**出発点として適したシーン**：04（Spine 0、スクロールクリップ 3個、固有スプライト 33個）または touhou_black（スプライト 2個）。scene_10 で作った方式をそのまま拡張すれば済みます。逆に 03 は Spine 35個、02 はレンダラー 4183個のため最後に回すべきです。

## 5. 残った確認

1. `DefaultEggControl` の点灯条件（コラボ変形 `Arknights`/`Touhou`/`cy` を選ぶ方式）：ISIL で `DefaultEggControl` と `SceneEggTag` を読む必要あり。今回調査ではバンドルデータのみ参照。
2. `_cy` バンドルがどの条件でロードされるか（`LoadFromName` 呼び出し元）。
3. scene_09 の `dialog_*` クリップがどのイベントで再生されるか、scene_01 の `DoublePlaySceneObjControl` 動作。
4. scene_11 のスプライト参照 1個（未解決）が何か。
5. 実機検証は scene_10 文書第8節と同じくまだありません。
