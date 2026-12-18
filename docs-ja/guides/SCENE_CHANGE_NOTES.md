[한국어](../../docs/guides/SCENE_CHANGE_NOTES.md) · [English](../../docs-en/guides/SCENE_CHANGE_NOTES.md) · [日本語](SCENE_CHANGE_NOTES.md) · [简体中文](../../docs-zh-CN/guides/SCENE_CHANGE_NOTES.md)

> このドキュメントは韓国語版の翻訳です。

# シーン転換ノーツ（`0004yy`）

`0004xx` 系列はシーン転換ノーツ（`NoteType=9`）です。UID 末尾2桁（`yy`）が **転換先シーン番号（`sceneInfo`）** であり、このノーツが指定 tick に到達するとゲームの `SceneChangeController.ChangeScene/ChangeNote` が呼ばれてインゲーム背景が切り替わります。通常ノーツのように UID/プレハブを合わせるだけでは不十分で、**`ibms_id` が `sceneInfo` ディクショナリキーと一致して初めて** 転換が実際に呼ばれます。

## 方法 1 — BMS ファイルで作る（推奨）

WAV ファイル名を `0004{シーン番号2桁}_..._dt0.wav` として、譜面の任意の tick にノーツとして配置すれば完了です。チャンネルはノーツとして読み込まれる `13`・`14`・`15`・`18` のどこでも構いません（シーン転換ノーツはペアマッチング対象ではなく単一で注入されます）。

```text
000401_1번 씬으로 전환_dt0.wav    → シーン 1 へ転換
000407_7번 씬으로 전환_dt0.wav    → シーン 7 へ転換
```

MOD が自動処理すること：

- `0004` 接頭辞 → `NoteType=9` 分類（UID 中間 `xx=04` が連打と重なるが `0004` 接頭辞が優先）
- `ibms_id` を UID 末尾2桁へ自動マッピング（`000407` → `1U`、下記表）
- `prefab_name` は生 UID、`key_audio` は無音（`"0"`）処理
- **`scene` タグには触れず元曲の実際のシーンを継承** → 紫色画面防止

確認ログ：

```text
[ExperimentChart.Bms.SceneToggle] uid=000407, ibms_id=1U, prefab=000407, ...
SceneChangeController.ChangeNote Prefix: sceneInfo=7   ← ゲームが実際に転換を実行
```

## 方法 2 — `ExperimentNotes` 配列で作る

```csharp
new ExperimentNoteSpec { Label = "씬 변환 노트", Uid = "000401", NoteType = 9, Pathway = 0, StartTick = 20.0, PrefabName = "000401", KeyAudio = "0", IbmsId = "1O" },
```

> [!WARNING]
> 旧例のように `Scene = "0"` を直接入れると **紫色画面** が出ます。`"0"`/`scene_00` は実在しないシーンであるため、ゲームがその背景のシェーダを見つけられずマゼンタ（紫色）エラーマテリアルで描画してしまうためです。**`Scene` は空のままにしてください** — 複製元ノーツの実際のシーンを継承します。

## UID 末尾2桁（`yy`） → `ibms_id` マッピング

| UID | `IbmsId` | `sceneInfo` |
| --- | --- | --- |
| `000401` | `1O` | `1` |
| `000402` | `1P` | `2` |
| `000403` | `1Q` | `3` |
| `000404` | `1R` | `4` |
| `000405` | `1S` | `5` |
| `000406` | `1T` | `6` |
| `000407` | `1U` | `7` |
| `000408` | `1V` | `8` |
| `000409` | `1W` | `9` |
| `000410` | `1X` | `10` |
| `000412` | `1Y` | `12` |

> シーン `11` はマッピングが確認されていないため抜けています。未対応番号を使うと `[ExperimentChart.Bms] 씬 전환 ibms_id 매핑을 찾지 못했습니다` 警告が出ます。

## 紫色（マゼンタ）画面が出た場合

紫色 = **Unity がシェーダを見つけられなかった背景** です。シーン転換ノーツの `noteData.scene` が実在しないシーン（`scene_00`、`"0"` 等）に固定されると、ゲームがその偽シーンを背景として表示しようとしてシェーダがないため紫色になります。重要なのは2つのシーン概念を分離することです：

- **転換目的地シーン**（どこへ行くか）= `ibms_id` が決定
- **ノーツが属するシーン**（`noteData.scene`）= 必ず実際にロードされたシーンでなければならない → そのため `Scene` を空にして複製元のシーンを継承させる

## ボス同伴の注意

シーン転換時に `Boss.SceneBossChange` も同時に呼ばれます。カスタム譜面プレイ中（`!IsDynamicBossSwap`）には単なる背景シーン転換ノーツで現在のボスが消えたり非表示になったりしないよう `Boss_SceneBossChange_Patch` が元処理を遮断してボスを維持します（公式曲および `swap:` 動的切替中は元処理実行を許可、ログは `LogLevel = "Verbose"` で出力）。ボスやシーン転換を診断する際は `LogLevel = "Verbose"` で `[SceneFlow.*]`、`Boss.SceneBossChange` ログを確認してください。

## 関連ドキュメント

- [SCENE_BACKGROUND_SWAP.md](../experiments/SCENE_BACKGROUND_SWAP.md)：背景のみ変更しノーツの正体を維持する原理と過去の実験記録
- [GIMMICK_NOTES.md](GIMMICK_NOTES.md)：画面演出等のギミックノーツ45種
