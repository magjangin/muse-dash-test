[한국어](../../docs/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) · [English](../../docs-en/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) · [日本語](SCENE04_CUSTOM_BACKGROUND_TEST.md) · [简体中文](../../docs-zh-CN/experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md)

> このドキュメントは韓国語版の翻訳です。

# scene_04 背景スプライト名一致置換実験（実測、2026-11-14）

`scene_04` 背景のスプライトを**同名の PNG** に差し替えてもゲーム内で正常に表示されるかを確認した実験です。
結果は成功であり、実験コードは実測後に差し戻しました（コミット履歴はブランチ `feature/scene04-custom-background`）。

## 1. 目的

- カスタム背景の最も単純な方式（A案：スプライト名 → PNG 置換）が実機で動作するか確認
- 元の PPU・pivot に合わせることでワールドサイズと基準点が維持されるか確認
- シーンルートを検索する方法（`Resources.FindObjectsOfTypeAll<SceneSubControl>()`）で実際に捕捉できるか確認

## 2. 方法

- 対象シーン：公式曲の `scene_04`（カスタム譜面は除外、`ShouldApplyExperimentChart == false` の場合のみ適用）
- タイミング：`GameMusicScene.InitSceneObject(name, isActive)` Postfix
- 入力フォルダ：`{ゲームルート}\skin test\custom_background\`
  - ファイル名は元のスプライト名と一致させる必要があります。例：`s04_building_b1.png`
  - 配置していたファイル：`s04_building_a1`、`a2`、`a3`、`b1`、`c1`、`c2`、`c3`（PNG 7枚、幅 120〜167px、高さ 163〜775px）
- 置換ルール
  - 元のスプライトと同名の PNG があれば差し替えます。なければ元のまま残します。
  - PPU = 元の PPU × 新しい幅 ÷ 元の幅。そのため横幅（ワールドサイズ）は元と同じになり、縦は PNG のアスペクト比に従います。
  - pivot = 元の pivot ÷ 元の rect サイズ（正規化）。
  - 同じ PNG は1回だけ読み込んでキャッシュします。
- 確認方法：1行ログと画面の目視確認

## 3. 実測結果

ログ（`MelonLoader/Latest.log`、13:28:01）：

```
[SceneBackgroundSwap] scene_04: 씬 루트 2개, PNG로 교체 332개 (SpriteRenderer 전체 660개):
  s04_building_b1x128, s04_building_a2x24, s04_building_a1x72,
  s04_building_c1x28, s04_building_c2x56, s04_building_c3x24
```

| 項目 | 値 |
| --- | --- |
| シーンルート数 | 2（今回のロードのルートと以前に残ったルートと推定、ロード回数は未確認） |
| `SpriteRenderer` 合計 | 660（ルート 2個 × 330） |
| PNG で置換 | 332（ルート 2個 × 166） |
| 1ルートあたりの置換数 | b1 64, a1 36, c2 28, c1 14, c3 12, a2 12 |
| `[ERROR]` 行 | 0 |

- 1ルートあたりの置換数はシーン調査ドキュメント（[CUSTOM_BACKGROUND_OTHER_SCENES.md](CUSTOM_BACKGROUND_OTHER_SCENES.md)）のスプライト数と一致します。`s04_building_b1` 64、`a1` 36、`c2` 28、`c1` 14、`c3` 12、`a2` 12。
- 実行前後の所要時間は計測していません。
- 目視確認：差し替えた建物が元の位置・元のサイズで表示されました。ユーザー確認では「しっかり適用されている」。

## 4. 結論

- A案（名前一致による PNG 置換）は `scene_04` で動作します。
- シーンルートは `FindObjectsOfTypeAll<SceneSubControl>()` + 名前比較で捕捉できます。以前のロードのルートも一緒に取得されますが、すでに差し替えたスプライトは名前が空になっているため二重に差し替わりません。
- PNG が元より小さくても、ワールドサイズは PPU 補正によって維持されます。

## 5. 失敗・迂回記録（同実験中）

- **非表示（`enabled = false`）**：ログ上は成功したものの、意図した結果になりませんでした。
- **ティント（`color`）・輪郭線（背面に拡大配置した子オブジェクト）**：動作はしましたが、視覚確認段階で取り消しました。
- **部分一致 `building`**：猫のシルエット `s04_building_b4` まで引っかかりました。ゲーム内の名前が `building` であっても実際の絵が建物とは限りません。部分一致は誤検知を招くため、正確な名前リストを使う方が安全です。

## 6. 限界と次のステップ

- 公式曲のみに適用しました。カスタム譜面（`info.txt` オプション）で有効化する仕組みはまだありません。
- PNG の解像度が元より低い場合、鮮明さが落ちることがあります。画像解像度の基準は定めていません。
- シーンルートが複数残る構造のため、ロードを繰り返すと古いルートも毎回走査します。ルート数が増えるとコストが大きくなる可能性があります。
- `scene_04` `_christmas` 版や他のシーン（`01`〜`12`）は未確認です。

## 関連ファイル

- 実験コード：コミット `e8af072`（ブランチ `feature/scene04-custom-background`）にあり、その後のリバートコミットにより `main` には含まれていません。
