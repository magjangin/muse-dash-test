[한국어](../../docs/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) · [English](../../docs-en/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) · [日本語](CUSTOM_BACKGROUND_FEASIBILITY.md) · [简体中文](../../docs-zh-CN/experiments/CUSTOM_BACKGROUND_FEASIBILITY.md)

> このドキュメントは韓国語版の翻訳です。

# カスタム背景（テーマ）可能性調査：scene_10 基準（調査のみ、2026-11-12）

ノーツ・キャラクタースキンの次の段階として、戦闘背景をユーザー画像へ差し替えられるか Cpp2IL ISIL とゲームバンドル（UnityPy）で確認した記録です。対象は **scene_10（クリプトン/ボーカロイド舞台）** であり、比較用として旧型シーン scene_05 を短く付記しました。コードはまだありません。

- ISIL：`Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil`（Muse Dash 6.7.0）
- バンドル：`MuseDash_Data/StreamingAssets/aa/StandaloneWindows64/gamescene_10_assets_all_*.bundle`（Addressables）

## 1. 背景を読み込む経路（ISIL、全シーン共通）

```
GameMusicScene.LoadScene(sceneName)
 ├─ SceneFestival(sceneName)                 ← クリスマス名置換 (ChristmasFestivalPatch)
 ├─ InitSceneObject(name, isActive=true)     ← 最初の背景
 ├─ Boss.SetBoss / SetGameBrightnessColor / PreLoadEnemy / PreLoadExtraObjs
 └─ 曲途中転換リストごと: String.Format("scene_{0:00}") → SceneFestival → InitSceneObject(name, false)

GameMusicScene.InitSceneObject(name, isActive)
 ├─ TouhouLogic.ReplaceBadAppleScene(name)   ← ゲーム自身がシーンを丸ごと変える先例 (scene_touhou_black)
 ├─ StageBattleComponent.CreatePrefabAndCache(name)
 │    = キャッシュ辞書照会 → なければ ResourcesManager.instance.LoadFromName<GameObject>(name) (Addressables) → Object.Instantiate
 ├─ "(Clone)" 除去、親付け
 ├─ SceneSubControl 探索 → SceneSubControl.Init() → SceneSubCtrls 辞書へ登録
 └─ SetActive(isActive)

SceneChangeController.ChangeScene(sceneInfo)   ← 曲途中シーン転換ノーツ (0004yy)
 └─ 名前 "scene_NN"(+ "_christmas") で既製オブジェクトを探し SetActive, Boss.SceneBossChange
SceneChangeController.SceneAnimationReset → Animator.Rebind + SceneSubControl.ResetScrollProgress
```

**すべての背景オブジェクト（最初のシーン＋曲途中転換シーン）は `InitSceneObject` の1箇所で作られます。** ここの Postfix 1つで丸ごと手が入り、`ChangeScene` はすでに作ったオブジェクトをオン/オフするだけです。

`SceneSubControl.Init` はシーン配下の `Animator`・`SkeletonAnimation`・`ParticleSystem`・`DOTweenAnimation`・`SceneScrollableControl` を集め、一時停止・「背景停止」設定（`SetFreeze`）・ボス登場イベント（`Battle/OnBossIn`/`OnBossOut`）に使います。元の位置に絵だけ差し替えればこの処理がそのまま付いてきます。

### 1-1. 疑似コード検証（REA/Ghidra、2026-11-12）

`pe_slice.py` で関数のみ切り出し Ghidra で逆コンパイルしました。フィールド名は `cpp2il_out` の `[FieldOffset]`（`ilspycmd -t Assets.Scripts.UI.GameMain.SceneSubControl`）と突合しました。

`SceneSubControl.UpdateAllData`（RVA `0x1E58950`）：

```c
// +0x18 m_SceneIdx: 名前が "scene_touhou_black" なら 8、そうでなければ Regex("\d+") で名前から数字
this->m_SceneScrollableControl (+0x78) = transform.GetComponentInChildren<SceneScrollableControl>(true);
this->m_Animators          (+0x58) = transform.GetComponentsInChildren<Animator>(true).ToList();
this->m_SkeletonAnimations (+0x60) = transform.GetComponentsInChildren<SkeletonAnimation>(true).ToList();
this->m_ParticleSystems    (+0x68) = transform.GetComponentsInChildren<ParticleSystem>(true).ToList();
this->m_DoTweenAnimations  (+0x70) = transform.GetComponentsInChildren<DOTweenAnimation>(true);
foreach (x in m_Animators / m_SkeletonAnimations / m_ParticleSystems) {
    ctrl = x.gameObject.GetComponent<Addtive…Controller>();
    if (ctrl == null) ctrl = x.gameObject.AddComponent<Addtive…Controller>();
    ctrl->sceneSubControl (+0x18) = this;      // 一時停止・背景停止対象として登録
}
```

`GameMusicScene.InitSceneObject`（RVA `0x1E5F7E0`）：

```c
if (東方曲) name = TouhouLogic.ReplaceBadAppleScene(name);
this->sceneObj (+0xA0) = StageBattleComponent.instance.CreatePrefabAndCache(name);
if (sceneObj == null) { Debug.Log("Scene " + name + " has no prefabs."); return; }
sceneObj.name = sceneObj.name.Replace("(Clone)", "");
sceneObj.transform.SetParent(<ゲームシーンルート>);
sub = sceneObj.GetComponent<SceneSubControl>();
if (sub) { sub.Init(); this->SceneSubCtrls (+0xC0).Add(sub.m_SceneIdx, sub); }
sceneObj.SetActive(isActive); …
```

**コードはレンダラー種類を問いません。** スプライトでも Spine でもプレハブに入っている通りに複製し、`SkeletonAnimation` も Animator とまったく同様に集めて一時停止対象へ登録します。そのため「背景がスプライトか Spine か」はコードではなく **プレハブデータ** が決めており、シーンごとに異なります。

### 1-2. 全シーン全数集計（バンドルデータ）

`gamescene_*.bundle` 30個すべてから `scene*` ルート配下の `SpriteRenderer` と `SkeletonAnimation` を数えました（`_cy`・`_fool`・`common` バンドルにはシーンルートなし）。

| シーン | SpriteRenderer | Spine | 背景 Spine |
| --- | --- | --- | --- |
| scene_01 | 1714 | 0 | |
| scene_02 | 4183 | 0 | |
| **scene_03** | 220 | **35** | `s03_fire`, `s03_ghost`, `s03_ghost_cy1/2` |
| scene_04 | 330 | 0 | |
| scene_05 / _christmas | 64 / 81 | 0 | |
| scene_06 | 774 | 0 | |
| **scene_07** | 256 | **4** | `sky wheel`（観覧車） |
| **scene_08** | 821 | **2** | `s08_moon` |
| scene_09 | 512 | 0 | |
| scene_10_miku / _rin_len | 295 / 300 | 0 | |
| scene_11 | 296 | 0 | |
| **scene_12** | 258 | **19** | 鳥・猫・茶碗・火鍋・アークナイツ花火等（第5節） |

背景の地は全シーンがスプライトであり、Spine は一部シーン（03・07・08・12）の **動く小物** にのみ混ざっています。ゲームバンドルの画像は PNG ファイルではなくスプライトアトラステクスチャであり、PNG はカスタム画像を入れる際に使おうとする入力形式です。

## 2. `scene_10` の特異点：空の殻＋変形2種

バンドル内の `scene_10` プレハブは **子がなく `CryptonSceneHandler` のみ付いた殻** です。実際の舞台は2つの変形にあります。

| プレハブ | 選ぶ条件 |
| --- | --- |
| `scene_10_miku` | デフォルト |
| `scene_10_rin_len` | `DBMusicTagDefine.IsRinLenEggSong(uid)` が真（選択曲 uid がリン・レン イースターエッグ一覧にある） |

`CryptonSceneHandler.Awake` が上記条件で1つの変形を選び `InstantiateSceneObject` で殻の下（`localPosition = 0`）へ複製します。`Awake` は `Instantiate` 内で回るため **`InitSceneObject` Postfix 時点では変形がすでに子として付いています。** カスタム曲は宿主曲 uid で判定されるため通常 `miku` であり、固定するには `IsRinLenEggSong` Prefix で決められます。

## 3. `scene_10_miku` 構造

```
scene_10_miku (SceneSubControl, SceneScrollableControl[m_DefaultStepPerSecond=8], ScrollableGear, OffsetGroup, CryptonEggControl)
└─ ScrollableGear
   ├─ Near            ペンライト (LightStick, LightStick2) — それぞれ Scrollable
   ├─ Floor           s10_track, s10_road_dark, s10_track_line, s10_shadow_white, s10_speaker_box_small
   ├─ Mid1            ボーカロイド (s10_miku/kaito/meiko/rin/len), スポットライト, 大・中型スピーカー
   ├─ Mid2            舞台 (s10_stage, s10_stage_mark, s10_stage_miku_1/2), 旗, キューブ, シンセ, 音符, ギター (SpriteMask あり)
   ├─ Mid2_lightStick 後方ペンライト
   ├─ Mid3            星 s10_star × 6
   ├─ Far             AudioClips: GameAudioVisualization, バー 128本
   └─ Bg              s10_bg 1枚 (スクロールなし)
└─ par_star (ParticleSystem)
```

背景画像は **すべて `SpriteRenderer`** です。Spine（`SkeletonAnimation`）はノーツ・ボスにのみあります。

> **検証（2026-11-12）：** `gamescene_10_assets_all` と `gamescene_10_fool_assets_all` バンドルの Spine コンポーネント全体を付随オブジェクトのフルパスで抽出しました。ルートがすべてノーツプレハブ（`10xxyy`）かボス（`1001`）であり、**`scene_10*` 配下には 0個** でした。`CryptonEggControl`/`SceneEggAbstractController` もランタイムに他アセットを読み込みません（ISIL に `LoadFromName`・`Instantiate` なし）。ボーカロイドキャラ（`s10_miku`・`s10_kaito`・`s10_rin` 等）は1枚絵のスプライトで、親 `Animator`（`Miku`、`Kaito`、`kagamine`）が位置・大きさだけ揺らします。同一バンドルのコピー（`H:\유튜브 곡 모음\…\gamescene\`、SHA1 がゲームフォルダと同じ）からスプライトを PNG へ抽出して確認しました。`s10_bg` は 16×16 の単色片を引き伸ばして使う絵のため、変える際は大きさ（スケール）も合わせる必要があります。`rin_len` 変形は同じ骨組みにスプライトだけ `_rin`・`_rin_len` 版（`s10_track_rin_len`、`s10_stage_rin`、`s10_star_rin`、ペンライト Y/O 色等）へ差し替えた構成です。

### 3-1. スクロール：新型 `Scrollable` 方式（旧型 Animator 方式ではない）

`SceneScrollableControl.Update` → `OnUpdate(tick)` がレイヤーごとに次の値だけ移動量を増やします（ISIL）。

```
移動量 += speedMul × m_DefaultStepPerSecond(8) × deltaTime × Scrollable.m_SpeedFactor
進行度 = Repeat(이동량 / m_ScrollLength)   → OffsetGroup が m_Angle(-180 = 左) 方向へ位置を移動
```

（上記 `이동량` は `offset` 相当。）`m_IsGroup = 1` のレイヤーは `Scrollable.Start` で子要素を各々 `m_ScrollLength` 内で回るよう配置します（`m_Anchor` が基準点）。下表の値はバンドルにシリアライズされた値です（miku 変形）。

| レイヤー | `m_ScrollLength`（反復間隔） | `m_SpeedFactor` | 速度（ユニット/秒 = 8 × factor） |
| --- | --- | --- | --- |
| Near/LightStick | 15.4 | 0.8 | 6.4 |
| Near/LightStick2 | 15.4 | 0.7 | 5.6 |
| Floor | 12.8 | 0.65 | 5.2 |
| Mid1 | 73.2 | 0.4 | 3.2 |
| Mid2 / Mid2_lightStick / Mid3 | 54.9 | 0.3 | 2.4 |
| Far | 44.8 | 0.2 | 1.6 |
| Bg | （Scrollable なし、固定） | — | 0 |

これらの値はシリアライズフィールドのため **ランタイムに長さ・速度を変更できます**（旧型シーンは Animator クリップ内に焼き込まれており変更不可）。

### 3-2. アニメーションがスプライトを上書きするか

scene_10 バンドルの AnimationClip 20個すべてを確認しました。**スプライト（PPtr）カーブが1つもありません。** クリップが触れるのは Transform 位置・回転・大きさ、`SpriteRenderer` 色、GameObject オン/オフのみです。そのためスプライトを差し替えても `Animator.Rebind`（シーンリセット）や再生中アニメーションが元の絵へ戻しません。色を変えるクリップ（`lightstick_red_in/out`、`MikuScreen`、`RinLenScreen`）は新しい絵にもそのまま色を乗せます。

### 3-3. オーディオビジュアライゼーション

`Far/AudioClips` の `GameAudioVisualization` は `FixedUpdate` でオーディオスペクトラム（`GetSpectrumAudiosource` → `MakeFrequencyBands` → `BandBuffer` → `CreateAudioBands`）によりバー 128本を動かします。カスタム曲オーディオにも反応するかはゲームが聴く AudioSource 次第のため実機で確認する必要があります。

## 4. 実装経路候補（scene_10）

### A. スプライト差し替え（推奨、リスク低）

`GameMusicScene.InitSceneObject` Postfix で `scene_10` 配下の変形を探し、`GetComponentsInChildren<SpriteRenderer>(true)` を回して **元スプライト名 → PNG から作った `Sprite`** へ差し替えます。

- フォルダはノーツスキンと同じ規則：`skin test/scene/scene_10/{元スプライト名}.png`（変形ごとに異なるなら `scene_10_miku/`・`scene_10_rin_len/`）。ないファイルは原本維持。
- `Sprite.Create` の pivot は元スプライトの `pivot / rect.size`、`pixelsPerUnit` は元と同じにすれば位置・大きさがそのままです。絵の大きさを変えたいなら PPU で合わせます。
- スクロール継ぎ目：**Floor のように1枚が反復するレイヤーは絵の幅が反復間隔（12.8ユニット）と一致する必要** があります。舞台・キャラのように飛び石配置の装飾はサイズ制約がありません。
- 元 PNG と pivot・PPU 表を書き出すダンプスクリプトがあればユーザーが描きやすくなります（UnityPy で可能）。
- 対象曲判定はノーツスキンのように曲オプション（`info.txt`）でオンにします。公式曲へ波及しないようプレハブ・アトラス原本には触れず複製済みインスタンスのみ変更します。

### B. レイヤー追加・値調整（中）

- 元の装飾をオフにし（`SetActive(false)`）同じレイヤー（`Mid1` 等）配下に新規 `GameObject + SpriteRenderer` を付ければそのレイヤーのスクロールにそのまま乗ります。
- `Scrollable.m_ScrollLength`・`m_SpeedFactor` を変えて反復間隔・視差速度を調整できます。ただし `m_IsGroup` レイヤーは `Start` で子配置を計算するため **`Start` 前（同フレームの Postfix）に変える必要** があります。別時点なら `ResetScrollProgress`/再配置要否を確認する必要があります。

### C. 完全カスタムシーン（高）

`CryptonSceneHandler` がすでに「殻＋ランタイム複製」構造のため、同じ方式で殻の下へ自作階層を付けるのが最も自然です。必要なもの：`SceneSubControl`（シーン番号は名前の数字から読む）、`SceneScrollableControl` ＋ `ScrollableGear` ＋ レイヤー別 `Scrollable`/`OffsetGroup`（ゲームコンポーネントを `AddComponent` してフィールド設定）、`HitPoints_10`・ボス位置は宿主のものを使用。A・B が実機確認された後に検討します。

## 5. `scene_12`：背景内に Spine があるシーン（2026-11-12 確認）

scene_10 と異なり **scene_12 は背景内に Spine（`SkeletonAnimation`）19個** があります（バンドル全体 164個のうち残りはノーツ・ボス）。スクロールは scene_10 と同じ新型 `Scrollable` 方式で、殻・変形構造はありません（`scene_12` プレハブ1つに全部入っています）。

```
scene_12 (SceneSubControl, DefaultEggControl, ScrollableGear, OffsetGroup)
├─ ScrollableGear (SceneScrollableControl[8], SceneChangeController ← 空フィールドで付いている)
│  ├─ Near           Floor/Near                                      ScrollLength 50,   SpeedFactor 0.6
│  ├─ Mid
│  │  ├─ Mid_building  建物 biuld_1..6, Arknights(オフ)              100,               0.45
│  │  ├─ mid_far       mid_1..6, 花火パーティクル, アークナイツ花火(オフ) 87.5,          0.3
│  │  └─ far_building  s12_far_a/b/c                                  102.08,            0.25
│  ├─ Far            s12_middle_rockery × 3                           40.68,             0.15
│  ├─ Far_mountain   s12_far_mountain_1/2/4                           105,               0.008
│  └─ Bg             空・グラデーション(固定), 雲 1..3・塔・太陽(各 Scrollable, 0.001~0.05), Arknights_long
└─ s12_light (ParticleSystem)
```

背景 Spine 一覧（それぞれ **自分専用アトラス** を使用、ノーツのような共用アトラスではない）：

| SkeletonData | scale | 場所 |
| --- | --- | --- |
| `s12_bird_big` / `s12_bird_small` | 0.01 | `Mid/mid_far/mid_1·mid_4·mid_6 (1)`（鳥） |
| `s12_middle_cat` | 0.01 | `mid_far/mid_6`、`Mid_building/biuld_5`（猫） |
| `s12_middle_a_teacup` | 0.01 | `Mid_building/biuld_2_s/windows_all`（茶碗） |
| `s12_Arknights_hotpot` | 0.01 | `Mid_building/Arknights/s12_Arknights_gourd`（火鍋） |
| `s12_Arknights_fireworks` | 0.01 | `mid_far/s12_Arknights_spinefireworks`（花火 6個） |
| `s12_Arknights_smalllong` | **0.005** | `Bg/Arknights_long` |
| `s12_Arknights_long` | 0.01 | （バンドルにのみ存在、シーンで使われる箇所なし） |

背景 Spine の元 `scale` は **ほとんどが 0.01** で、ノーツ・キャラ（0.005）と異なります。現行スキン注入器の「スキン座標が原本の ½ → 元 scale × 2」規則をそのまま使うとこちらは 0.02 になります。ユーザーがこの `.skel` を Spine へインポートする際も座標が ½ になるか先に確認する必要があります。

### 5-1. アークナイツ シーン イースターエッグ（`DefaultEggControl`）

`DefaultEggControl.m_SceneEggs` に `m_Index = 4`（`SceneTag.Arknight`）項目があります。このタグが付いた曲なら `SceneEggAbstractController.NormalSceneEggHandler` → `GameSceneEgg.Toggle` で次のように切り替えます。

| 原本（オフ） | 切替（オン、プレハブデフォルトはオフ） |
| --- | --- |
| `Mid_building/biuld_2_s/windows_all`（茶碗 Spine 含む） | `Mid_building/Arknights`（火鍋・提灯・カーテン・麦・動物） |
| | `mid_far/s12_Arknights_spinefireworks`（Spine 花火 6個） |
| | `Bg/Arknights_long/Spine GameObject (s12_Arknights_smalllong)` |
| | `mid_far/s12_fx_fireworks`（パーティクル花火） |

`m_Index = 3`（`Touhou`）項目は参照が空です。カスタム曲では宿主曲のタグで判定されるため、アークナイツ版を使うかオフにするにはこのトグル側を扱う必要があります。この判定の曲一覧が [ARKNIGHTS_SCENE_INTRO.md](ARKNIGHTS_SCENE_INTRO.md) のイントロカード判定と同じかはまだ確認していません。

### 5-2. カスタム経路への影響

- **スプライトレイヤー**（空・山・建物・岩・雲）：scene_10 と全く同じくスプライト差し替え（A案）で可能です。scene_12 のクリップ 3個（`s12_lantern_light`、`s12_lantern_light1`、`s12_boss_fx`）にもスプライトカーブはありません。
- **Spine 小物**（鳥・猫・茶碗・花火・火鍋）：ノーツスキンと同じ方式で `SkeletonDataAsset` をランタイムのものへ差し替える必要があります。注入地点は `SpineActionController.Init` ではなく（背景 Spine には `SpineActionController` がなく `AddtiveSkeletonAnimationController` のみ存在）`InitSceneObject` Postfix で `SkeletonAnimation` を探して直接変える側です。`AddtiveSkeletonAnimationController` が `SceneSubControl` の一時停止リストに入る順序（`Init` 前後）は実機で確認する必要があります。
- `AddtiveSkeletonAnimationController` は `Init(SceneSubControl)` で自身を登録し `Start` で `SkeletonAnimation` を掴むだけで、特定アニメーションを再生しません（ISIL）。再生されるのは各 `SkeletonAnimation` にシリアライズされたデフォルトアニメーション（`_animationName`、すべて `loop = 1`）です：鳥・茶碗・火鍋・`smalllong` は `animation`、猫は `animation`/`animation2`、アークナイツ花火は `R`/`L`/`LRboom`。**差し替える `.skel` にもこの名前のアニメーションが必要** です（なければノーツスキンのようにその小物はスキップする規則が安全）。

## 6. 参考：旧型シーン（`scene_05`）との違い

scene_05 はレイヤー親の `Animator` が `localPosition.x` を 0 → −（反復間隔）で繰り返す旧型方式です（例：床 15.30ユニット/3.017秒、背景 6.66ユニット/7秒）。スプライト差し替え（A）は同様にできますが、反復間隔・速度がクリップに固定されており B の値調整は不可です。scene_10 は新型 `Scrollable` 方式のためカスタム背景の土台としてより有利です。

## 7. ロビー（選曲）背景テーマは別物

メニューの背景テーマ（`StageBackgroundDataManager`、`PnlStageBackground*`）は別経路です。`LobbyBackgroundLoader.SwitchAndLoadBackground(bgId)` → `LoadBackground(StageBackgroundData)` → `OnLoadBgCompleted(showBg)`（ローカライズ適用・`SkeletonAnimation.ForceUpdate`・`AdaptScreen`）。`OnLoadBgCompleted` で `showBg` 内の絵を変える方式が同じ原理で可能に見えますが、プレハブ構造は見ていません。

## 8. 残った確認（実機）

1. scene_10 宿主曲で `InitSceneObject` Postfix により `s10_bg`（固定）と `s10_track`（Floor、スクロール）を1つずつ差し替え → 継ぎ目・一時停止・背景停止設定・リスタート後維持確認。
2. カスタム曲で `scene_10_miku`/`rin_len` のどちらの変形が出るかログで確認。
3. `GameAudioVisualization` がカスタム曲オーディオに反応するか。
4. 曲途中シーン転換（`0004yy`）で入る scene_10 も同じ Postfix で変わるか。
