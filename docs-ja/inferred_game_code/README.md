[한국어](../../docs/inferred_game_code/README.md) · [English](../../docs-en/inferred_game_code/README.md) · [日本語](README.md) · [简体中文](../../docs-zh-CN/inferred_game_code/README.md)

> このドキュメントは韓国語版の翻訳です。

# Muse Dash IL2CPP 逆推論ゲームコード メソッドボディ復元

このディレクトリは、*Muse Dash*（IL2CPP）のゲームクラスが**どのような役割を担っているか**を MOD パッチ（[muse dash test/Patches](../../muse%20dash%20test/Patches)）とログから逆算して推測し記録したドキュメント集です。

> [!WARNING]
> **`CollabExpiration_Reconstruction.md` を除く残り 5 本のドキュメントのメソッド本体は実測ではなく推測です。**
> ゲーム本体は IL2CPP のため中を見ることができず（`SignatureDumper` でダンプした `Decompiled/` にはシグネチャしかありません）、これらのドキュメントの `[推測されたメソッドボディ]` コードはクラス名とパッチ箇所から創作した擬似コードです。スコア（300/150）、体力減少量（20/40）、セーブファイルパス、呼び出す別クラス名といった**具体的な値には根拠がありません。** これらの値をコードや他ドキュメントの根拠として使わないでください。
> 実際の値は、このリポジトリのコード（`muse dash test/`）、実測ログ、[MD2_TAG_RETARGET_MAP.md](../muse-dash-2/MD2_TAG_RETARGET_MAP.md) の 6.7.0 対照表、および [CHECKLIST.md](../guides/CHECKLIST.md) を基準にしてください。
> これらのドキュメントと実際に確認された事実が食い違っている箇所は、各ドキュメント内で「訂正」表記により直してあります。

## 📌 なぜこのようなドキュメントがあるのか
`Decompiled/` フォルダ内の IL2CPP Interop C# ファイルは MelonLoader Interop ジェネレーターで生成されたダミースタブであるため、主要な実行メソッドの本体が空だったり `throw new NullReferenceException()` になっていたりします。そのため初期段階では、MOD がゲーム内部のどこを触っているのかを把握するため、**「このメソッドはおおよそこのような処理をするはずだ」という内容を擬似コードとして書き留めておきました。** 現在の基準では「ゲームが実際にこのように動く」という根拠ではなく、**読み進める順序を掴むためのスケッチ**としてのみ使ってください。

---

## 🗂 ドキュメント一覧とマッピング表

| ドキュメントファイル | 性質 | 対象オリジナルクラス | ドキュメント内に実際に載っているメソッド |
| :--- | :--- | :--- | :--- |
| [StageBattleComponent_Reconstruction.md](./StageBattleComponent_Reconstruction.md) | ⚠️ 推測 | `Il2CppFormulaBase.StageBattleComponent` | `LoadMusicData()`、`InitData()`、`Load()`、`Pause()`、`Resume()`、`Exit()`（`End`/`Release`/`GameRestart` は名前のみ言及） |
| [GameMusicScene_Reconstruction.md](./GameMusicScene_Reconstruction.md) | ⚠️ 推測 | `Il2CppGameLogic.GameMusicScene` | `Init()`、`PreLoadEnemy()`、`Run()`、`OnPause()`、`OnUnPause()` |
| [DBStageInfo_Reconstruction.md](./DBStageInfo_Reconstruction.md) | ⚠️ 推測 | `Il2CppAssets.Scripts.Database.DBStageInfo` | `SetRuntimeMusicData()`、`GetMusicInfoFromConfig()`、`GetStageInfoByUidAndDiff()` |
| [NoteController_Reconstruction.md](./NoteController_Reconstruction.md) | ⚠️ 推測 | `Il2CppGameLogic.NoteController` | `OnHit()`、`OnMiss()`、`ChangeHealthValue.OnHpDeduct()` |
| [SaveDataManager_Reconstruction.md](./SaveDataManager_Reconstruction.md) | ⚠️ 推測（MOD の浄化ロジック説明は実コード基準） | `Il2CppAssets.Scripts.PeroTools.Nice.Datas.DataManager`（MOD がフックする対象） | `Save()`、`Load()`、MOD の `CleanIDataList()`/`CleanStringList()` |
| [CollabExpiration_Reconstruction.md](./CollabExpiration_Reconstruction.md) | ✅ **実測** | `DBConfigDlcUIExtension`、`TimeLimitedItemManager`、`PeroServerTime` | `Deserialize()`、`IsItemInTime()`、`GetServerTime()`/`ResetToLocal()` — コラボ終了日の実測結果を含む |

---

## 🔬 逆追跡の中核手法 (Methodology)

1. **Harmony Prefix/Postfix の差分把握**:
   - `Prefix` におけるパラメーター（`ref` 含む）修正および `__result` 返却地点の分析。
   - `Postfix` におけるオブジェクトの `__instance` フィールド変異（State Mutation）の分析。
2. **時間–Tick 演算数式の逆算**:
   - `time = tick * 240.0 / bpm` および累積デルタ Tick `time = time + (deltaTick * 240.0 / bpm)`、ノーツ別の `dt`（飛行時間）、`showTick` 演算フローの復元。
3. **Il2Cpp System Collection ラッピングの逆分析**:
   - `Il2CppSystem.Collections.Generic.List<MusicData>` の処理方式およびオブジェクトリフレクションフィールドの逆追跡。
