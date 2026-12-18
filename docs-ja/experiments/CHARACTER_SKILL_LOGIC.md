[한국어](../../docs/experiments/CHARACTER_SKILL_LOGIC.md) · [English](../../docs-en/experiments/CHARACTER_SKILL_LOGIC.md) · [日本語](CHARACTER_SKILL_LOGIC.md) · [简体中文](../../docs-zh-CN/experiments/CHARACTER_SKILL_LOGIC.md)

> このドキュメントは韓国語版の翻訳です。

# キャラクター・エルフスキルロジック地図（6.7.0）

キャラクターとエルフスキルがゲーム内で何を変えるか整理した表です。スキルを修正したりカスタム曲でスキル由来の問題を調べる際の出発点として使います。

- 調査日：2026-10-25、ゲーム 6.7.0（IL2CPP）
- 手法：Cpp2IL ISIL で `Assets/Scripts/GameCore/Skill/*Skill.Apply()` 本体を読み、書き込むフィールド位置を `cpp2il_out` の `BattleProperty`（`ilspycmd -t Assets.Scripts.GameCore.Managers.BattleProperty`）と突合しました。体力減少経路は REA（Ghidra）で `GameMusic.TimerStepTrigger` を逆コンパイルして確認しました。
- **静的解析です。** uid（`Character_N`/`Elfin_N`）とゲーム内キャラクター名の対応はコードにないため、実機で確認したもののみ名前を書きました。

---

## 1. 構造

```
StageBattleComponent.InitGame()            ← バトル開始（選曲完了後）
  └ SkillManager.Apply()
      └ SkillManager.ApplyRoleSkill(roleIdx) → <キャラクター>Skill.Apply(), <エルフ>Skill.Apply()
            └ Singleton<BattleProperty>.instance のフィールドを変更
バトル中: GameMusic.TimerStepTrigger, GameTouchPlay.TouchResult, TimeNodeOrderFactory.RangeFixed 等が
          BattleProperty 値と SkillManager.<キャラクター>_... メソッドを読んで効果を出します。
```

- `Apply` はほとんど **数値のみ** を入れます。発動条件があるスキル（回数、特定ノーツ反応）は `SkillManager` のキャラクター別メソッドにあります（例：`RampageSkill`（不良少女リン GREAT→PERFECT）、`PirateRin_*`、`MikuSkill_*`、`RinLenSkill_*`、`WisadelSkill_*`、`BloodHeirSkill_*`、`SkillRacerRin_*`）。
- MOD でスキル値を変えるには **そのスキルの `Apply` Postfix で `BattleProperty` フィールドを書き換えること** が最も狭い箇所です。バトルごとに `Apply` が再度呼ばれるため値が次のプレイへ漏れません。ただし **現在 MOD はキャラクタースキルを変更しない方針です**（2026-10-25 決定、第3節）。

## 2. スキル別 `Apply` が変える値

値は ISIL の即値であり、`float` は16進数を展開して記載しています。

### キャラクター

| uid | クラス | `Apply` が入れる値 | 備考 |
| --- | --- | --- | --- |
| Character_0 | RockSkill | maxHp 300 | |
| Character_1 | RampageSkill | maxHp 250, greatToPerfect 5 | 不良少女リン（実機確認、[CHARACTER_SKILL_IDEAS.md](CHARACTER_SKILL_IDEAS.md)）。実際の変換は `TouchResult` 内 `SkillManager.RampageSkill` |
| Character_2 | SleepSkill | maxHp 200, `DBSkill.SetAutoPlay` 呼び出し | 自動演奏系列 |
| Character_3 | BunnySkill | maxHp 200, heartNoteRate・musicNoteRate・hideNoteRate・blockNoteRate 3.0 | |
| Character_4 | PilotSkill | maxHp 250, isFeverGod | |
| Character_5 | IdolSkill | maxHp 200, expRate（値はレジスタのため未確認） | |
| Character_6 | ZombieSkill | maxHp 250, hasGodChance, godTimeCount 1 | |
| Character_7 | JokerSkill | maxHp 200, comboRate 0.7 | |
| Character_8 | ViolinSkill | maxHp 250, missComboMax 100 | |
| Character_9 | MaidSkill | maxHp 250, hpSkillCount 1, hpRevive 100, reviveRate 2.5, skillMissHardTime 2.0 | 復活系列 |
| Character_10 | MagicSkill | maxHp 200, maxFever 100 | |
| **Character_11** | **EvilSkill** | **maxHp 200, hpChangedPerTime −0.1, scoreExtraRate 1.25** | **時間あたり体力減少がある唯一のスキル。** 小悪魔マリヤと推定（名前は実機未確認） |
| Character_12 | BlackSkill | maxHp 250, hitRangeAddValue +0.01, blockRG −0.03, isCloseOptimize | 判定範囲拡大。`TimeNodeOrderFactory.RangeFixed` がスロットを作る前に加算 |
| Character_13 | SantaRinSkill | maxHp 250 | |
| Character_14 | JKSkill | maxHp 250, isCatchAvailable, scoreCoefficient 0.8 | |
| Character_15 | GCSkill | maxHp 250, isGcCharacter | |
| Character_16 | NekoSkill | maxHp 250 | |
| Character_17 | WorkerSkill | maxHp 250 | |
| Character_18 | ReimuSkill | maxHp 250, maxFever 120, blockRG −0.03, isCloseOptimize, jumpAndFloat | |
| Character_19 | ClearSkill | maxHp 250 | |
| Character_20 | SisterSkill | maxHp 250 | ノーツ処理は `SkillManager.SisterSkill`（譜面ロード中に呼ばれる） |
| Character_21 | MarisaSkill | maxHp 200, heartNoteRate・musicNoteRate 3.0, jumpAndFloat | |
| Character_22 | AmiyaSkill | maxHp 250 | `SkillManager.AmiyaSkillG2P`（TouchResult） |
| Character_23 | OlaSkill | maxHp 250, isFeverGod | |
| Character_24 | TaoistSkill | maxHp 200, feverScoreRate 1.3 | |
| Character_25 | MikuSkill | maxHp 250 | 判定反転系列 `SkillManager.MikuSkill_*` |
| Character_26 | RinLenSkill | maxHp 250 | `SkillManager.RinLenSkill_*` |
| Character_29 | WisadelSkill | maxHp 250 | `SkillManager.WisadelSkill_*` |
| Character_34 | HorseSkill | maxHp 250, missComboMax 100 | |
| Character_35 | SpectreSkill | maxHp 250 | |
| Character_36 | ThiefSkill | maxHp 200, 他キャラスキルを `ApplyRoleSkill` で代理適用 | 盗んだスキルの `Apply` がそのまま呼ばれる |

### エルフ

| uid | クラス | `Apply` が入れる値 |
| --- | --- | --- |
| Elfin_0 | MioSirSkill | feverTime 7.0 |
| Elfin_1 | AngelSkill | hurtReduce 6 |
| Elfin_2 | ThanatosSkill | isBloodMissHardTime, missHardTime（値未確認） |
| Elfin_3 | RabbotSkill | missToGreat 5 |
| Elfin_4 | FanRobotSkill | reviveDeadline 50 |
| Elfin_5 | MagicGirlSkill | feverScoreRate 1.2 |
| Elfin_6 | DragonGirlSkill | bossAttackScoreRate 1.3 |
| Elfin_7 | LilithSkill | perfectScoreExtra 1.05, 条件付き perfectHpRevive 2・musicNoteAddHp 2 |
| Elfin_8 | RhythmSkill | isRhythmElfin 等のリズム状態初期化 |
| Elfin_10 | NeonEggSkill | ネオンエッグ状態初期化 |
| Elfin_11 | BetaDogSkill | expRate（値未確認） |

## 3. 小悪魔マリヤ体力減少（確認済み）

`GameMusic.TimerStepTrigger(decimal ts)`（RVA `0x4977B0`）が 0.01秒目盛りごとに以下を行います。

```
if (BattleProperty.isHpChangable && BattleProperty.hpChangedPerTime != 0 && !StageBattleComponent.isDead)
    if (ts % hpChangedPerTime == 0)
        BattleRoleAttributeComponent.instance.AddHp((int)(hpChangedPerTime / Math.Abs(hpChangedPerTime)));
```

- `EvilSkill` は `hpChangedPerTime = −0.1` のため **0.1秒ごとに体力 1**（毎秒 10）減り、最大体力は 200 です。回復なしで 20秒で尽きます。
- `isHpChangable` は `TimerStepTrigger` が最初のノーツを処理するときオンになりバトル終了時にオフになります。ホールドアニメーション（`PlayLongPressAnimator`）と連打（`MultHitEnemyController.OnControllerAttacked`/`InvokeHitEnd`）でもオン/オフしますが、どの瞬間にオフにするかはまだ見ていません。
- **入れて外したオプション**：`config.txt` の `어린 악마 마리쟈 체력 감소 속도`（0〜100）で `EvilSkill.Apply` Postfix にて間隔を `0.1 × 100 / 値` 秒へ伸ばす機能を作りましたが（コミット `6f22de5`）、実機確認前に「キャラクターには触れない」という決定で外しました。再度必要なら該当コミットを参照してください。間隔はゲーム時間目盛り（0.01秒）の倍数でなければ剰余演算が 0 になる瞬間が合わず、`hpChangedPerTime = 0` ならゲームが減少をスキップします。
