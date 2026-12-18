[한국어](../../docs/experiments/CHARACTER_SKILL_IDEAS.md) · [English](../../docs-en/experiments/CHARACTER_SKILL_IDEAS.md) · [日本語](CHARACTER_SKILL_IDEAS.md) · [简体中文](../../docs-zh-CN/experiments/CHARACTER_SKILL_IDEAS.md)

> このドキュメントは韓国語版の翻訳です。

# キャラクター・エルフスキル改造アイデア（保留）

不良少女リン・ラビット-233・ユメの判定スキルをキャラクター・エルフ装備の有無に関係なく有効化・改変しようとした記録です。
実装して実機まで動かしましたが **main には入れず差し戻しました**（2026-10-25）。再開する際はこのドキュメントと下記ブランチを出発点にしてください。

- 測定日：2026-10-25、ゲーム 6.7.0
- 根拠：Cpp2IL ISIL ダンプ（メソッド本体）、`cpp2il_out` フィールドオフセット、`Latest.log` 実測
- コード：両ブランチともリモート未プッシュの **ローカルブランチ** です。
  - `feature/skill-counter-999` — リン・ラビット回数 999、ラビット MISS→PERFECT、アイコン数字（`SkillCounterPatch.cs`、`SkillCounterBadge.cs`）
  - `feature/yume-gear-smash` — ユメ歯車破壊＋通過記録（`YumeGearSmashPatch.cs`）

---

## 1. アイデア

| アイデア | 状態 | ブランチ |
| --- | --- | --- |
| 不良少女リン GREAT→PERFECT 回数を 5 → 999、装備なし | 実機動作確認 | `feature/skill-counter-999` |
| ラビット-233 MISS→GREAT 回数を 5 → 999、装備なし | 実機動作確認（エフェクト代替必要） | `feature/skill-counter-999` |
| ラビットが救ったノーツを GREAT の代わりに PERFECT に | 実機ログで発動確認 | `feature/skill-counter-999` |
| 左上スキルアイコンに残り回数数字を表示 | 実機で数字視認 | `feature/skill-counter-999` |
| ユメ歯車破壊を装備なしで、破壊した歯車を MISS の代わりに通過へ | 破壊・1回処理まで確認、**リザルト画面集計は未確認** | `feature/yume-gear-smash` |

---

## 2. 不良少女リン / ラビット-233

### 2.1 回数と発動部

- 両スキルの残り回数は `BattleProperty`（シングルトン）フィールドです。`greatToPerfect` @0x28、`missToGreat` @0x2C。（`maxHp` @0x10）
- 原本は `RampageSkill.Apply`（`Character_1`）が `maxHp=250`、`greatToPerfect=5` を、`RabbotSkill.Apply` が `missToGreat=5` を入れるだけです。
- 発動部は **残り回数のみ** を見ます。キャラ・エルフ装備検査はありません。
  - `SkillManager.RampageSkill(ref byte result, ref bool isElfinSkill, MusicData md)` ← `GameTouchPlay.TouchResult`。
    条件：`!isElfinSkill && result == 3(Great) && greatToPerfect > 0` → 回数 -1、`result = 4`、`Battle/OnGreat2Perfect`。
    `TouchResult` 内ではノーツタイプ 1・4・5（Monster/Hide/Boss）のときのみこのブロックに入ります。ロングノーツ（3）は元々対象外です。
  - `SkillManager.RobotSkill(int index)` ← `GameMissPlay.SkillMiss`。条件：`missToGreat > 0`、ロング・連打・ウィシャデルフィーバー除外等。
    通過すると回数 -1、`GameTouchPlay.TouchResult(idx, 3, …, isElfinSkill: true)`、`Battle/OnMiss2Great`。
- 値を書く箇所は上記 Apply 2つと発動部 2つのみであり、`StageBattleComponent.InitGame` が `BattleProperty` を新規作成した **後に** `SkillManager.Apply` を呼びます。そのため `SkillManager.Apply` Postfix で 999 で上書きすれば公式曲・カスタム曲の両方に適用されます。
- `RampageSkill.Apply`/`RabbotSkill.Apply` は virtual のためパッチしていません（チェックリストの IL2CPP virtual パッチ罠）。

### 2.2 ラビット未装備時の NRE（実測）

- 初期実装ではミスごとに `During invoking native->managed trampoline … SkillManager.RobotSkill` NRE が発生し、MISS がそのまま残りました。
- 原因：`RobotSkill` は判定を変える **前に** `AttackEffectManager.InvokeElfinEffect()` 結果の transform を移動します。
  `m_ElfinEffect`（@0xE0）は `InitAttackSkillFx` が **装備エルフがラビット（インデックス 3）のときのみ**
  `EffectManager.Preload("elfin_carrot_robot_fx_skill", 3, -1)` で埋めます。
- 解決（ブランチ）：`InitAttackSkillFx` Postfix で同エフェクトを事前ロードし、`RobotSkill` Prefix でのみ `m_ElfinEffect` に差し込んで Finalizer で null に戻します。`m_ElfinEffect` は一時停止・コンボ・失敗処理でも読まれるため常時埋めませんでした。
- リン側は `InvokeRoleEffect()` が null でも `SkillManager.SetEffectLocate` が null 検査するため問題ありません。

### 2.3 ラビット MISS→PERFECT

- `RobotSkill` 内で呼ぶ `TouchResult(…, isElfinSkill: true)` のみ選んで `resultCode` 3 → 4 へ変更しました。
  `RobotSkill` 実行中フラグを立て Finalizer で下ろします。判定表示・コンボ・集計すべてこの値に従います。

### 2.4 左上アイコン数字

- アイコンは `UI_2D/Standard/PnlBattle/PnlBattleUI/PnlBattleOthers/Score/SkillIconGrid` 配下にあり、`Battle/OnGreat2Perfect`・`OnMiss2Great` イベントでオンになります。
- **ゲーム UI には残り回数を描く数字欄がありません。** グリッド内に数字 Text が1つもなく（1回限りの UI 診断）、ブラッド相続者の `m_ImgCarrotRobotSkill_Img5` のように「5」は絵の中に描かれているようです。
- ブランチではアイコンごとに `HwaSkillCount` Text 子要素を作って残り回数を書き込み、実機で数字が見えました。

---

## 3. ユメ（歯車）

### 3.1 原本判定 — GREAT ではなく MISS

- ユメは `GCSkill`（`Character_15`）。`Apply` が `BattleProperty.isGcCharacter`（@0x12B）= true、`maxHp` = 250。
  `isGcCharacter` を読む箇所は `GameMissPlay.MissCube` **1箇所のみ** です。
- `GameMusic.TimerStepTrigger(decimal ts)` が判定時間スロット（`TimeNodeOrder`、`[rbx+16]`=idx、`[rbx+18]`=result、`[rbx+28]`=isLast）を巡回し：
  - スロット結果が 3（衝突区間）でノーツ結果がまだ 0 かつキャラが同じラインなら `MissCube(idx, tick)`。
  - `MissCube` が true なら `SkillManager.YumeSkill(idx)`（ノーツに `note_destroy`、キャラ `pc` ボーン位置へ移動、`sfx_block`）後にスコア経路をスキップ。
  - スロットが `isLast` で結果が 1 でなければ通常通過経路：`TaskStageTarget.AddScore` → `SetPlayResult(idx, 4)` → `AddBlock`。
- `MissCube` のユメ分岐：ノーツタイプ 2（Block） && `isGcCharacter` && `m_MissHardTime <= 0` → `SetPlayResult(idx, 1 = Miss)` ＋実績カウント 3001 → true。（`m_MissHardTime > 0` なら被弾なしで false）
- すなわち **ユメが壊した歯車は MISS（1）として記録され、スコア・歯車通過数が上がりません。** 体力だけ減らない仕組みです。

### 3.2 ブランチ実装

- `SkillManager.Apply` Postfix：`isGcCharacter = true`（HP は変えない）。
- `MissCube` Prefix：歯車＋フラグなら元処理をスキップし、同条件（`m_MissHardTime <= 0`）で `YumeSkill` を直接呼んだあと false 返却 → ゲームの通常通過経路が記録。実績カウント（3001）は呼ばない。
- 実測問題：歯車1個にスロットが複数あるため衝突区間中にスロットごとに `MissCube` が呼ばれ、同じ歯車が1フレームに3回以上壊されました。
  原本は最初のスロットで Miss を記録して防いでいます。プレイごとに壊した idx を記憶し `YumeSkill` を1度だけ呼ぶよう修正し、実機で idx ごとに1回を確認しました。
- **未確認**：リザルト画面で壊した歯車が MISS にカウントされないか、精度・歯車通過数が回避した歯車と同様に上がるか。
  確認したプレイは戦闘開始約18秒後に終了したためリザルト画面ログがありませんでした。

---

## 4. 再開するとき

1. 該当ブランチを main に rebase してビルドします。
2. ユメは歯車がある曲で **リザルト画面まで** プレイして MISS・精度を確認します。（Star Trace カスタム譜面は歯車 0個）
3. 公式曲では操作された判定がそのまま記録に残ります。強制パーフェクトと同じ理由でオフラインプレイを推奨します。
