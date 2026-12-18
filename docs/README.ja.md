[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

> このドキュメントは韓国語版の翻訳です。

# 📚 ドキュメント目次 (Docs Index)

`muse-dash-custom-chart` のドキュメントは、読む目的に応じて以下の 7 つのフォルダ（`archive/` 過去レビュー保存分を含む）に分かれています。
初めて訪れた方は **getting-started → architecture → guides** の順に読むことをおすすめします。

---

## 🚪 getting-started/ — 最初に読むドキュメント

| ドキュメント | 内容 |
| --- | --- |
| [MODDING_MINDSET.ja.md](getting-started/MODDING_MINDSET.ja.md) | モッディングで本当に重要なこと（構文ではなく探索と問題解決） |
| [ANALOGIES.ja.md](getting-started/ANALOGIES.ja.md) | 比喩で理解する MOD 構造 |
| [MODDING.ja.md](getting-started/MODDING.ja.md) | 実験 MOD 全体ガイド（ビルドと連携の基礎） |

## 🏛️ architecture/ — システム構造とコード地図

| ドキュメント | 内容 |
| --- | --- |
| [ARCHITECTURE.ja.md](architecture/ARCHITECTURE.ja.md) | メンテナンス地図、どこから読み始めるべきか |
| [MOD_SYSTEM_BLUEPRINT.ja.md](architecture/MOD_SYSTEM_BLUEPRINT.ja.md) | 統合システム設計図および技術仕様書 |
| [CODE_REFERENCE.ja.md](architecture/CODE_REFERENCE.ja.md) | C# ファイル別の役割・クラス・フローのリファレンス |
| [HANDOVER_NOTES.ja.md](architecture/HANDOVER_NOTES.ja.md) | 詳細な設計意図・実測記録・行き止まり（Dead Ends）集 |
| [CAST_AND_CUSTOM_TAG_GUIDE.ja.md](architecture/CAST_AND_CUSTOM_TAG_GUIDE.ja.md) | ユニバーサルラッパーパターンとカスタムタグ動的注入構造 |
| [SPINE_STRUCTURE.ja.md](architecture/SPINE_STRUCTURE.ja.md) | ゲーム全体の Spine アセット・スケルトン構造地図（909 件全数）、アクション契約、PMA・½ 座標実測、続編への示唆、`tools/spine/` の使い方 |
| [AUDIT_2026-11-14.ja.md](architecture/AUDIT_2026-11-14.ja.md) | 安定化・全数監査（第 1～25 回）の累積記録 |

## 📦 archive/ — 過去レビューのスナップショット（保存用・韓国語）

| ドキュメント | 内容 |
| --- | --- |
| [PERFORMANCE_REVIEW_2026-09-20.md](archive/PERFORMANCE_REVIEW_2026-09-20.md) | 全追跡ファイルのパフォーマンス検索、ボトルネック候補・実行根拠・検証結果（末尾に後続処理状況表あり） |
| [PERFORMANCE_REVIEW_2026-10-25.md](archive/PERFORMANCE_REVIEW_2026-10-25.md) | フォローアップレビュー：前回 7 項目の解決確認、無効機能の常時入力フック・未使用シーントラッカーなどの新規候補 |
| [CODE_REVIEW_2026-11-10.md](archive/CODE_REVIEW_2026-11-10.md) | コードレビュー：準備パネル探索の飢餓バグ、BGM ソース参照比較、死んだ `GameBindings` 定数の整理、短縮形補正の誤検知など修正したものと残したもの |
| [PERFORMANCE_REVIEW_2026-09-20_FILES.md](archive/PERFORMANCE_REVIEW_2026-09-20_FILES.md) | 上記レビューのファイル一覧スナップショット（基準コミット時点のもののため、以降に削除・移動されたファイルはバッククォート表記） |

## 🛠️ guides/ — 制作・設定・運用ガイド

| ドキュメント | 内容 |
| --- | --- |
| [CUSTOM_CHART_GUIDE.ja.md](guides/CUSTOM_CHART_GUIDE.ja.md) | カスタム曲/譜面/音源/BGA の制作とフォルダ構成 |
| [BMS_PARSING.ja.md](guides/BMS_PARSING.ja.md) | BMS 解析・マッピング規則およびセルコード仕様 |
| [NOTE_REFERENCE.ja.md](guides/NOTE_REFERENCE.ja.md) | **ノーツ辞典（表）** — NoteType・UID 系列・`yy` コード・プレハブ名・ボス動作番号 |
| [GIMMICK_NOTES.ja.md](guides/GIMMICK_NOTES.ja.md) | **ギミックノーツ辞典** — 画面演出・非表示・停止・自動打撃・クイズ 45 種の番号別演出と BMS 記述規則 |
| [SCENE_CHANGE_NOTES.ja.md](guides/SCENE_CHANGE_NOTES.ja.md) | 曲中で背景を切り替える `0004yy` ノーツの書き方と `ibms_id` 表 |
| [DT_RECOMMENDED_TABLE.ja.md](guides/DT_RECOMMENDED_TABLE.ja.md) | ノーツ dt 推奨表、譜面制作者の許容範囲、info.txt の `dt를 권장 표로 고치기` オプション |
| [OFFLINE_CUSTOM_SANDBOX_GUIDE.ja.md](guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.ja.md) | オフラインサンドボックスの構成およびフラグ設定 |
| [DISCORD_RICH_PRESENCE.ja.md](guides/DISCORD_RICH_PRESENCE.ja.md) | Discord Rich Presence 連携仕様 |
| [LOGGING_AND_TROUBLESHOOTING.ja.md](guides/LOGGING_AND_TROUBLESHOOTING.ja.md) | ログの読み方とトラブルシューティング手順 |
| [MOBILE_TOUCH_AND_INPUT_GUIDE.ja.md](guides/MOBILE_TOUCH_AND_INPUT_GUIDE.ja.md) | モバイルタッチ設定画面の復元およびインゲームマウス/タッチブリッジ仕様 |
| [CUSTOM_SKIN_GUIDE.ja.md](guides/CUSTOM_SKIN_GUIDE.ja.md) | キャラクター・ノーツ Spine スキンの作り方と **倍率慣行**（スキンファイル ½ 座標 ↔ MOD 原版 scale × 2）、ファイル配置・アニメーション名・ログ確認 |
| [CHECKLIST.ja.md](guides/CHECKLIST.ja.md) | 変更・リリース前の確認チェックリスト（実際に事故が起きた箇所のみ収録） |

## 🧪 experiments/ — 機能別実験記録

| ドキュメント | 内容 |
| --- | --- |
| [NOTE_EXPERIMENTS.ja.md](experiments/NOTE_EXPERIMENTS.ja.md) | `ExperimentNotes` 配列でノーツを生成してみる実験手法 |
| [BOSS_EXPERIMENTS.ja.md](experiments/BOSS_EXPERIMENTS.ja.md) | ボスアクショントリガーとボスプレハブの差し替え |
| [SCENE_BACKGROUND_SWAP.ja.md](experiments/SCENE_BACKGROUND_SWAP.ja.md) | 背景だけを差し替え、ノーツの正体を維持するシーンスワップの原理 |
| [UID_INJECTION.ja.md](experiments/UID_INJECTION.ja.md) | 仮想曲 UID 登録の初期設計・探索メモ |
| [DIALOG_INJECTION.ja.md](experiments/DIALOG_INJECTION.ja.md) | カスタム曲セリフ（Dialog）注入の設計および実測記録（保留） |
| [GHOST_NOTE_ALPHA_HOLD.ja.md](experiments/GHOST_NOTE_ALPHA_HOLD.ja.md) | ゴーストノーツが消えないようにする Spine アルファキー書き換え原理とキャッシュ無効化（ポインタキー）解決記録 |
| [NOTE_SPEED_DT.ja.md](experiments/NOTE_SPEED_DT.ja.md) | ノーツ速度別 dt 実測 — uid `yy` の速度桁と Spine 登場アニメーション長（フレーム/30） |
| [HOLD_BAR_LENGTH_DT.ja.md](experiments/HOLD_BAR_LENGTH_DT.ja.md) | ノーツ系列別の最終 dt 表（全系列実機確定）、ホールドバーの長さと dt がずれて末尾が早く通過していた問題の原因・解決 |
| [ARKNIGHTS_SCENE_INTRO.ja.md](experiments/ARKNIGHTS_SCENE_INTRO.ja.md) | アークナイツ曲の `OPERATION 0-2` イントロカードロジック（曲 uid → 作戦番号表、アルバムで有効化）、カスタム曲での予想動作（調査のみ） |
| [CHARACTER_SKILL_LOGIC.ja.md](experiments/CHARACTER_SKILL_LOGIC.ja.md) | キャラクター・エルフスキルが `BattleProperty` に設定する値の全表、小悪魔マリヤの体力減少パス |
| [JUDGMENT_BAR_TIMING.ja.md](experiments/JUDGMENT_BAR_TIMING.ja.md) | 判定バーの誤差計算を REA でゲーム判定ロジックと照合した点検記録（時計は同じ、読み取りタイミング・色基準の差異） |
| [NOTE_SKIN_INJECTION.ja.md](experiments/NOTE_SKIN_INJECTION.ja.md) | ノーツ Spine スキン差し替え可能性：ノーツ生成パス（`PreloadGameObject` → `Init`）、プレハブ別アクション契約（アニメーション名）表、原版アセット形式（バイナリ `.skel`、scale 0.005、共有アトラス）、`skin test/note/{スケルトン名}/` 注入実装（2026-11-11 シーン 04 実機確認済み） |
| [CUSTOM_BACKGROUND_FEASIBILITY.ja.md](experiments/CUSTOM_BACKGROUND_FEASIBILITY.ja.md) | カスタム戦闘背景の可能性（`scene_10` 基準、`scene_12` 背景 Spine 19 個・アークナイツシーンイースターエッグ含む）：`InitSceneObject` 単一生成パス、`CryptonSceneHandler` の miku/rin_len バリアント選択、レイヤー構造（`SpriteRenderer` + 新型 `Scrollable` スクロール、反復間隔・速度表）、スプライトカーブなし確認、スプライト差し替え/レイヤー追加/完全カスタムシーンの 3 案、ロビー背景テーマパス（調査のみ） |
| [SCENE04_CUSTOM_BACKGROUND_TEST.ja.md](experiments/SCENE04_CUSTOM_BACKGROUND_TEST.ja.md) | `scene_04` 背景スプライトを同名 PNG で差し替えた実測（A 案）：ログ 332/660 差し替え、`[ERROR]` 0、目視確認、非表示・ティント・アウトライン失敗記録 |
| [CUSTOM_BACKGROUND_OTHER_SCENES.ja.md](experiments/CUSTOM_BACKGROUND_OTHER_SCENES.ja.md) | カスタム背景の可能性：`scene_10` 以外の残りシーン（`01`～`09`・`11`・`touhou_black`、`_cy`/`_fool`/`dave`/`common` バンドル）全数調査：全シーンスプライト差し替えカーブ 0、`01`～`09` 旧型 Animator スクロール vs `10`～`12` 新型 Scrollable、シーン別 Spine・バリアント・大スプライト表、`scene_11` が `scene_10` の絵を再利用（52/53）、開始候補 `04`・`touhou_black`（調査のみ、`scripts/scene_survey.py`） |
| [NOTE_COLOR_TINTING.ja.md](experiments/NOTE_COLOR_TINTING.ja.md) | ノーツ種類別の色調（Tint）変調可能性の実測（参考用コード、現在の MOD には含まれません） |
| [HIDDEN_SHEET_LOGIC.ja.md](experiments/HIDDEN_SHEET_LOGIC.ja.md) | 隠し譜面の起動方式（ジャケット長押し・連打・難易度切り替え順・日付）、案内ポップアップ/チップシステム（`mopemope` 赤文字イースターエッグ含む）およびプレイ時の `_map4` 差し替えパス ISIL 解読（調査のみ） |
| [CHARACTER_SKILL_IDEAS.ja.md](experiments/CHARACTER_SKILL_IDEAS.ja.md) | 不良少女リン・ラビット-233 回数 999、ユメ歯車破壊アイデアと ISIL・実測記録（保留、コードはローカルブランチのみ） |
| [ACHIEVEMENT_CARD_LOGIC.ja.md](experiments/ACHIEVEMENT_CARD_LOGIC.ja.md) | 実績・プロフィールカードのデータおよび表示パスの分析 |
| [CUSTOM_ROLE_SLOT_EXPERIMENT.ja.md](experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.ja.md) | カスタムキャラクタースロット拡張可能性の調査および実験メモ |

## 🔮 muse-dash-2/ — 次期作への備えの分析

| ドキュメント | 内容 |
| --- | --- |
| [MUSE_DASH_2_SPECULATIVE_GUIDE.ja.md](muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.ja.md) | Muse Dash 2 モッディング先行ガイドおよび ILSpy 検索戦略 |
| [MD2_TAG_RETARGET_MAP.ja.md](muse-dash-2/MD2_TAG_RETARGET_MAP.ja.md) | タグ/カテゴリシステム MD2 リターゲティング対照地図 |

## 🔍 inferred_game_code/ — ゲーム原版コードの逆推論

ゲーム内部クラスを扱ったドキュメント集です。**`CollabExpiration_Reconstruction.ja.md` だけが実ゲームで実測した記録**であり、残りの 5 つ（`DBStageInfo`、`GameMusicScene`、`NoteController`、`SaveDataManager`、`StageBattleComponent`）はパッチコードから推測して書いた**擬似コード（推測）**です。根拠として参照する前に [inferred_game_code/README.ja.md](inferred_game_code/README.ja.md) の案内を先にお読みください。

| ドキュメント | 性質 |
| --- | --- |
| [CollabExpiration_Reconstruction.ja.md](inferred_game_code/CollabExpiration_Reconstruction.ja.md) | 実測（コラボ終了日判定） |
| [DBStageInfo](inferred_game_code/DBStageInfo_Reconstruction.ja.md) · [GameMusicScene](inferred_game_code/GameMusicScene_Reconstruction.ja.md) · [NoteController](inferred_game_code/NoteController_Reconstruction.ja.md) · [SaveDataManager](inferred_game_code/SaveDataManager_Reconstruction.ja.md) · [StageBattleComponent](inferred_game_code/StageBattleComponent_Reconstruction.ja.md) | 推測擬似コード |
