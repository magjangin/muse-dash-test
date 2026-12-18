[한국어](../../docs/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [English](../../docs-en/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [日本語](CUSTOM_ROLE_SLOT_EXPERIMENT.md) · [简体中文](../../docs-zh-CN/experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md)

> このドキュメントは韓国語版の翻訳です。

# カスタムキャラクタースロット＆複合スキル実験記録（2026-11-14）

`PnlRole`（キャラクター選択画面）に既存キャラクター（ベース・リン `Bassist`）を複製したカスタムスロットを追加し、体力 `999` ＋ `GREAT/MISS → PERFECT` 999回カウンターバッジ ＋ ユメ歯車破壊スキルを組み合わせてインゲーム動作を検証した実験です。  
実機確認後 MOD コードは実験前の状態へ戻し、実験中に確認した構造・注意事項をこのドキュメントに残します。

## 1. 目的

- `DBConfigCharacter` / `DBConfigLocalCharacter` / `PnlRole` 複製方式で新しいキャラクタースロットを安全に差し込み、解禁・選択・バトル進入まで動作するか確認
- 複製スロット専用に3つの効果を同時バインドした際、競合なく動作するか確認
  1. 最大体力 `999`（`BattleProperty.maxHp = 999`）
  2. `GREAT → PERFECT` 999回、`MISS → PERFECT` 999回（`SkillCounterPatch`）および左上 `SkillIconGrid` バッジ表示（`SkillCounterBadge`）
  3. ユメ（Yume）歯車破壊（`YumeGearSmashPatch`）

## 2. 実験構成（ブランチ `feature/custom-role-slot-experiment`）

- **キャラクタースロット複製（`CustomRoleSlotExperiment.cs`）**
  - `DBConfigCharacter.m_Items` からベース・リン（`Bassist`）を複製し `ClonedRoleIndex = 37`、`ClonedRoleOrder = 38` として追加
  - `DBConfigLocalCharacter.m_Items[37]` へ `[실험] 기타 린 (복제)` ローカライズ行を注入
  - `PnlRoleSkinContainer.m_SelectedSkinIndexs` 長さ拡張および `RefreshButtonState` 解禁（`BtnApply.ButtonState.Apply` / `InUse`、`hasGotCharacter = true`）
  - `BattleProperty` 初期化時に `IsClonedRoleActive()` なら `maxHp = 999` 適用
- **999 カウンター＆左上バッジ（`SkillCounterPatch.cs`、`SkillCounterBadge.cs`）**
  - `BattleProperty.greatToPerfect = 999`、`missToGreat = 999` 設定および `Il2CppGameLogic.GameTouchPlay.TouchResult` での減算・`PERFECT` 転換
  - `Object.FindObjectOfType<SkillIconGridShowControl>()` で `SkillIconGrid` 探索後 `ImgRampageSkill`、`ImgCarrotRobotSkill` 有効化維持
- **ユメ歯車破壊（`YumeGearSmashPatch.cs`）**
  - `IsClonedRoleActive()` 条件で `isGcCharacter = true`、`MissCube` 遮断バイパス、`YumeSkill` エフェクト・通常通過スコア適用

## 3. 実測結果および核心発見

- **スロット複製および戦闘進入**：`PnlRole` に `[실험] 기타 린 (복제)` スロットが正常露出・解禁・選択され、インゲームで `rock_girl_battle(Clone)` スポーンおよび下部体力バー `999/999` 表示を確認しました。
- **IL2CPP / バインディング注意点**：
  - `ButtonState` は `BtnApply` のネスト型（`BtnApply.ButtonState`）です。
  - `GameTouchPlay` Harmony ターゲットは `GameBindings.GameTouchPlay` ではなく `Il2CppGameLogic.GameTouchPlay.TouchResult` です。
- **左上スキルバッジ（`SkillIconGrid`）実測発見**：
  - `SkillIconGridShowControl.Awake()`（ISIL 確認）は `selectedElfinIndex == 9` のときのみ `SkillIconGrid` を隠しますが、個別アイコン（`ImgRampageSkill`、`ImgCarrotRobotSkill`）は `PnlBattle` 初期化過程で再び非活性化（`active=False`）されます。1フレーム目に `shownGreat`/`shownMiss` をキャッシュして早期返却するとアイコンが消えたまま残るため、`icon.gameObject.SetActive(true)` 維持は回数変化と切り離す必要があります。
  - アイコン下部のデフォルト `1` 表記は本体スプライトではなく **`Img1`〜`Img5` 子オブジェクト**（`ChangeGreat1`、`ChangeMiss1`）です。したがって背景ボックスで覆う必要なく `Img1`〜`Img5` を `SetActive(false)` で隠し、`Img1` の `RectTransform` 位置に `999` テキストだけ載せればゲーム UI と自然に馴染みます。
  - HUD シグネチャーフォント（`LuckiestGuy-Regular_150_115`）は最初のノーツ判定時点（`VictoryDataCache.PremiumFont`）にキャッシュされるため、バッジ更新経路でもフォントを再確認して適用しないと `Arial` のまま残ります。
- **初期化タイミング**：ゲーム起動直後に `PnlRole` を開かず直接曲へ入った場合 `EnsureClonedRoleInjected` が回らず `ClonedRoleIndex = -1` 状態となり元のベース・リンで突入しました。正式機能として入れる際はゲーム起動/DB ロード時点にも自動注入されるよう接続する必要があります。

## 4. 整理状態

- 実験コードは差し戻し `main` を実験前状態へ復旧しました。
- 一時実験ブランチ（`feature/custom-role-slot-experiment`、`feature/skill-counter-999`、`feature/yume-gear-smash`）は削除整理しました。
