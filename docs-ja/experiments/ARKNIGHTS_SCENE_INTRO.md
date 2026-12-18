[한국어](../../docs/experiments/ARKNIGHTS_SCENE_INTRO.md) · [English](../../docs-en/experiments/ARKNIGHTS_SCENE_INTRO.md) · [日本語](ARKNIGHTS_SCENE_INTRO.md) · [简体中文](../../docs-zh-CN/experiments/ARKNIGHTS_SCENE_INTRO.md)

> このドキュメントは韓国語版の翻訳です。

# アークナイツ背景の「OPERATION」イントロ（調査のみ）

アークナイツ曲で曲開始時に表示される `OPERATION 0-2 / ManiFesto:` タイトルカードがどのように決まるか調査した記録です。**MOD コードは変更していません。**

> **訂正記録**：当初はこのカードが `씬번호: 12` に紐づくと書いていましたが誤りでした。12番はヒスイの園（翡翠ランド）であり（実機確認）、アークナイツ曲は設定上 1・2・4番のような一般シーンを使います。アークナイツ演出はシーンではなく **アルバム** で有効になります（第2-1節）。

- 調査日：2026-10-25、ゲーム 6.7.0（IL2CPP）
- 手法：Cpp2IL ISIL で `ArkNightGameSceneStartControl` の `.ctor`/`Start`/`Update` 本体を読み、フィールド位置は `cpp2il_out` を `ilspycmd -t ArkNightGameSceneStartControl` で確認しました。

---

## 1. 担当クラス

`ArkNightGameSceneStartControl`（`Assets/Scripts/GameCore/GameObjectLogics/ExtraControl/`）

| フィールド | 位置 | 用途 |
| --- | --- | --- |
| `gaussionDuration` (float) | 0x18 | 背景ぼかし具合 |
| `m_LevelTMP` (TextMeshProUGUI) | 0x20 | 中央の大きい文字 `0-2` |
| `m_SongNameTMP` (TextMeshProUGUI) | 0x28 | 下の曲名 `ManiFesto:` |
| `m_SongInfo` (RectTransform) | 0x30 | 文字グループレイアウト |
| `m_StartBg` (Image) | 0x38 | ぼかし背景画像 |
| `m_BgMat` (Material) | 0x40 | ぼかしシェーダーマテリアル |
| `m_SongUidDic` (Dictionary<string, string>) | 0x48 | 曲 uid → 作戦番号 |

## 2. 動作（ISIL 確認）

**コンストラクタ** が `m_SongUidDic` を埋めます。アークナイツコラボ曲2グループです。

| 曲 uid | 作戦番号 |
| --- | --- |
| `59-0` 〜 `59-7` | `0-1` 〜 `0-8` |
| `82-0` 〜 `82-8` | `1-1` 〜 `1-9` |

**`Start()`**

```
music = GlobalDataBase.dbMusicTag.CurMusicInfo();
if (m_SongUidDic.TryGetValue(music.uid, out level)) m_LevelTMP.text = level;   // 例: 59-1 → "0-2"
else                                                 m_LevelTMP.text = music.uid; // 表になければ uid をそのまま使用
m_SongNameTMP.text = music.GetLocal(...).name;       // 曲名
LayoutRebuilder.ForceRebuildLayoutImmediate(m_SongInfo);
```

**`Update()`**：毎フレーム `m_BgMat.SetFloat("_Size", gaussionDuration)` で背景ぼかしを更新します。`gaussionDuration` 値はアニメーションが変更している模様です（静的には未確認）。

`OPERATION` 文字と赤い帯、後ろの `MUSE DASH` 文字はコードにないためプレハブに埋め込まれた画像のようです。

## 2-1. アークナイツ曲か決める箇所（ISIL 確認）

- `StageBattleComponent.EnterGameBattle()` がバトル進入時に `GlobalDataBase.dbOther.CheckIsArkNightSong()` を呼びます。
- `DBOther.CheckIsArkNightSong()` は現在曲のアルバム（`DBConfigAlbums.GetAlbumInfoByMusicInfo(CurMusicInfo())`）の uid が `music_package_59` または `music_package_82` なら `IsArkNightSong = true` に設定します。
- この値を読む箇所として `PnlVictory2dManager.Init`（リザルト画面）と `ChangeScoreValue.InitUi`（スコア UI）を見つけました。カード（`ArkNightGameSceneStartControl`）がどこで有効化されるかはまだ追跡していません。
- ローディング画面画像（`loadinginterlude_assets_interlude_arknights_1~4` バンドル）もアークナイツ専用があります。

## 3. カスタム曲で起きること（推定、実機未確認）

- カスタム曲は MOD が作った仮想アルバム（`1999-0`）に属するため `IsArkNightSong` が偽となり、**シーン番号に関係なくこのカードとアークナイツリザルト画面は出ない** 見込みです。
- 仮にカードをオンにした場合、カスタム曲 uid（`1999-N`）は作戦番号表にないため中央に `1999-N` がそのまま表示され、曲名は MOD が横取りした `MusicInfo.GetLocal` のおかげでカスタムタイトルが出るはずです。

## 4. 修正するとしたら（構想のみ）

- 作戦番号：`ArkNightGameSceneStartControl.Start` Postfix でカスタム曲のとき `m_LevelTMP.text` を `info.txt` の新しい値（例：`작전번호: 2-1`）に変えるか、Prefix で `m_SongUidDic` に `1999-N → 値` を入れておけばゲームコードがそのまま使います。辞書に入れる方がゲームフローへの干渉が少なくなります。
- 同じ背景に紐づくアークナイツ要素としてアーミヤ専用 `ArkNightsAmiyaFeverManager`、`ArkNightsAmiyaBattleSubControl` があります（キャラクター `Character_22`）。キャラクター側のため触れません（[CHARACTER_SKILL_LOGIC.md](CHARACTER_SKILL_LOGIC.md)）。
