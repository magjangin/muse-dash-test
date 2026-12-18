[한국어](MOD_SYSTEM_BLUEPRINT.md) · [English](MOD_SYSTEM_BLUEPRINT.en.md) · [日本語](MOD_SYSTEM_BLUEPRINT.ja.md) · [简体中文](MOD_SYSTEM_BLUEPRINT.zh-CN.md)

> このドキュメントは韓国語版の翻訳です。

# Muse Dash Custom Chart Mod - 統合システム設計図および技術仕様書 (Mod System Blueprint)

このドキュメントは、`muse-dash-custom-chart` MOD の全体動作メカニズム、パッチフッキング地図、中核数式、およびデータフローを一覧できるようにまとめたマスター技術仕様書です。

---

## 1. システムアーキテクチャおよびデータフロー (Master Architecture & Data Flow)

MOD は MelonLoader の初期化から始まり、インゲームデータベースロード、バトルプレイ、セーブファイル保存に至る全過程を Harmony フッキングを通じて安全に制御します。

```mermaid
graph TD
    MelonLoader[MelonLoader 初期化] --> MainMod["MainMod ロード (ModInfo.Version)"]
    MainMod --> PatchInst["PatchInstaller: Prepare/事前 JIT 検証後にパッチ適用"]
    PatchInst --> Diagnostics[PatchHealthCheck: MOD ロード時のパッチ整合性検査]
    MainMod --> Preload[HwaResourceManager: hwa フォルダ & info.txt メタ先読み]
    
    subgraph 1. データベースおよびアルバム注入
        Preload --> CustomTag[CustomTagRegistry: 仮想アルバム／曲レコード注入および 1999-0 カテゴリタブ生成]
    end
    
    subgraph 2. 譜面ロードおよびノーツ分析
        SelectSong[曲選択 & 開始] --> DBStageExp[DBStageInfoPatch: SetRuntimeMusicData Postfix で BMS 譜面注入]
        DBStageExp --> ParseTiming["BMS timing 公式適用および仮想ノーツ生成"]
        DBStageExp --> ScanCount["ノーツ種別カウント保存 (CustomPlaySession)"]
        SelectSong --> BgmSwap[HwaMenuBgmController: 曲選択／準備画面 BGM リアルタイムホットスワップ]
    end
    
    subgraph 3. インゲームバトルおよびリザルト描画
        PlayBattle[バトルプレイ開始] --> HUD_Cache[VictoryDataCache: HUD フォントキャッシュ]
        PlayBattle --> AccOverride[AllPerfectJudgePatch: ランタイムリアルタイム精度再計算 & オーバーライド]
        PlayBattle --> VictoryShow[PnlVictory2dManager.OnShowVictory: ALL PERFECT 可否判定]
        VictoryShow --> BannerInject["ALL PERFECT ! ゴールドバナー動的生成および画像非表示"]
    end
    
    subgraph 4. 終了および安全なセーブ
        PlayEnd[プレイ終了 / メイン復帰] --> SavePatch[DataManager_Save_Patch: DataManager.Save Prefix]
        SavePatch --> PurifyMemory["仮想曲 UIDs (1999- プレフィックス) メモリ精密清掃"]
        PurifyMemory --> PhysicsSave[物理ディスク保存: バニラ状態セーブ保証]
    end
```

---

## 2. フッキングマスター地図 (Hooking Master Map)

MOD がターゲットとする原作ゲーム（`Assembly-CSharp.dll`）の中核クラスとフッキング目的を明記します。

> ⚠️ **この表は全一覧ではなく代表的なフッキングのみを抜き出したものです。** ボス・ノーツ変形、レコード UI、リザルト画面、診断フックなどは抜けています。全フッキングは [CODE_REFERENCE.ja.md](CODE_REFERENCE.ja.md) と `Patches/` フォルダ、および起動時ログの `PatchHealthCheck` 結果を参照してください。すべてのパッチ対象は各パッチクラスでコンパイル検証型の `typeof(...)` ＋ `nameof(...)` により直接指定されています。

| フッキング対象クラスおよびメソッド | パッチタイプ | 実装ファイル | 主な役割および保守上の目的 |
| :--- | :---: | :--- | :--- |
| `DataManager.Save` | **Prefix/Postfix** | [DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs) | 物理保存直前の仮想選択・セーブ汚染浄化（`SaveSelectionGuard`）および保存後のランタイム選択・全マスター解禁復元 |
| `DBStageInfo.SetRuntimeMusicData` | **Postfix** | [DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs) | カスタム譜面（BMS）を読み取りインゲーム仮想ランタイムノーツへ複製・変換注入 |
| `TaskStageTarget.AddScore` | **Prefix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | リアルタイムスコア累計収集およびインゲーム HUD フォントリソースのキャッシュ |
| `TaskStageTarget.GetAccuracy` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | 小数点第 3 位丸めの可読精度出力（`GetTrueAccuracyNew` ベース） |
| `TaskStageTarget.GetTrueAccuracy` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | 通常ノーツベースの精度計算式のオーバーライド |
| `TaskStageTarget.GetTrueAccuracyNew` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | 歯車、ハート、音符を合算した総合オブジェクト精度式のオーバーライド |
| `PnlVictory2dManager.OnShowVictory` | **Postfix** | [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs) | ステージ終了表示・カスタム曲記録保存（`EnableAPMod` 無関係）および ALL PERFECT 達成時のゴールド 3D テキストバナー注入 |
| `TaskStageTarget.IsFullCombo` | **Postfix** | [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) | リザルト画面で使う `TaskStageTarget` インスタンスをキャッシュ（`EnableAPMod` がオフでも `GetAccuracy` で確保） |
| `ChangeHealthValue.OnGameStart/OnHpRateChange/OnHpDeduct/OnHpAdd` | **Postfix** | [ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs) | 体力バーテキストを `made in 화영왕` ウォーターマークへ差し替え（`EnableHpTextMod` オン ＋ カスタム譜面適用中のみ）。体力値や死亡判定には触れません |
| `PnlStage.RefreshDiffUI(MusicInfo)` | **Prefix/Postfix** | [PnlStagePatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatch.cs) | 曲選択時に難易度 UI を更新し、仮想曲なら `HwaMenuBgmController.TriggerMenuBgmChange` でメニュー BGM をホットスワップ（同じメソッドに [HiddenUnlockGuide.cs](../../muse%20dash%20test/Patches/Menu/Stage/HiddenUnlockGuide.cs) のパッチも付いている） |
| `PnlPreparation.OnEnable` | **Postfix** | [PnlPreparationPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlPreparationPatch.cs) | 準備画面進入時に仮想曲なら BGM ホットスワップをトリガーしカスタム記録 UI を適用 |
| `AudioSource.clip` (setter) | **Prefix** | [AudioSource_SetClip_Patch.cs](../../muse%20dash%20test/Patches/Media/AudioSource_SetClip_Patch.cs) | `GameBgmSource`（`AudioManager.bgm`）参照比較によりゲームがカスタム BGM の上にクリップを上書きしようとした際に防御 |
| `PnlPlaySetting.OnAwake` | **Postfix** | [PnlInputMobilePatch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs) | PC 入力設定クリック時にモバイル専用タッチ操作設定画面（`PnlInputMobile`）を強制復元 |
| `StandloneController.GetButtonDown/GetButton/GetButtonUp` | **Postfix** | [MouseTouchBridgePatches.cs](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs) | マウスクリック／タッチを空中／地上へ変換注入および相互排他フィルタリングで PC キー衝突遮断 |

---

## 3. 中核数学および時間計算公式 (Core Formulas)

### ① BMS Tick–時間変換公式 (BMS Timing Formula)
BMS ファイルから抽出した Tick および累積 `deltaTick` を用いて実際のインゲームオフセット時間（`time`）を計算する標準物理公式です。

* **基本 Tick 変換公式**:
$$time = \frac{tick \times 240}{BPM}$$

* **累積デルタ Tick 変換公式**:
$$time = time + \left(deltaTick \times \frac{240}{BPM}\right)$$

* **BPM 変更処理 (BPM Change Accumulation)**:
  譜面内で `#BPMxx` あるいは `#BPM [値]` イベントが検知されるたびに、その時点まで計算された時間を基準点として固定し、以降の区間は新しい BPM 値を代入して計算を更新します。

---

### ② 判定精度計算公式 (Accuracy Formulas)
カスタム譜面は元の収録曲の固定オブジェクト個数分母を使うと誤差が生じるため、譜面開始時にスキャンした実際のノーツカウントを分母に設定します。

#### 1) 通常判定精度 (`GetTrueAccuracy()`)
通常ノーツ（単押し、ロングノーツ頭、サンドバッグなど）の判定のみを基準に計算します。
$$\text{Accuracy (Standard)} = \min\left(1.0, \frac{\text{Perfect} + \text{Great} \times 0.5}{\text{TotalStandard}}\right)$$

#### 2) 総合判定精度 (`GetTrueAccuracyNew()`)
歯車、ハート、音符を含むすべてのオブジェクト判定を含めて計算します。
$$\text{Accuracy (All-Object)} = \min\left(1.0, \frac{\text{Perfect} + \text{Great} \times 0.5 + \text{JumpOver} + \text{EnergyCount} + \text{MusicCount}}{\text{TotalStandard} + \text{TotalGears} + \text{TotalHearts} + \text{TotalBlueNotes}}\right)$$

---

## 4. ALL PERFECT リザルトバナー動的注入演出 (Victory Banner Injection)

リザルト画面進入時に `VictoryBannerPatch` が仮想ゲームオブジェクトを構築するプロセスです。

1. **オブジェクト構造探索**:
   * Victory 画面コンポーネント内部の `fullCombo` トランスフォーム配下の子要素（`ImgF`、`ImgU`、`ImgL` など）をすべて非アクティブ化（`SetActive(false)`）処理します。
2. **仮想テキストオブジェクト (`CustomAPText`) 移植**:
   * 新しい `GameObject` を生成し、`UnityEngine.UI.Text` コンポーネントを追加します。
3. **フォントリソースキャッシュバインディング**:
   * インゲームプレイ中のスコア UI コンポーネント（`scoreValue`）から取得した署名フォントである `LuckiestGuy-Regular_150_115` をバインドして復元します。HUD フォントが欠落している場合は `PnlVictory` 内のコンポーネントまたは既定の `Arial.ttf` へ順次フォールバックします。
4. **ビジュアルシェーダーおよびコンポーネント属性設定**:
   * **テキスト**: `"ALL PERFECT !"`（フォントサイズ: `110`）
   * **色 (Color)**: 単色ゴールド／イエロー `RGBA(1.0, 0.85, 0.0, 1.0)`（グラデーションは使いません）
   * **アウトライン (Outline)**: 太い黒のアウトラインコンポーネント追加（`effectDistance = Vector2(4, -4)`）
   * **シャドウ (Shadow)**: 滑らかな 3D 立体投影シャドウコンポーネント追加（`effectDistance = Vector2(6, -6)`）

---

## 5. セーブ仮想レコード精密浄化メカニズム (Save Purifier Cleansing)

仮想曲 UIDs をセーブファイルから完全にふるい落とし、MOD 削除時にもクラッシュを防ぐメモリクレンジング手順です。

```
[DataManager.Save 呼び出し]
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 1. ジェネリックコレクション走査 (Account, Task, IAP 等) │
│    - Key 検査: CustomContentIds.IsVirtualContent(key)  │
│    - マッチした仮想フィールドを即座に除去 (Remove)      │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 2. Achievement ベスト記録 & 直近プレイリスト浄化       │
│    - fields["highest"] および fields["recentPassLevelData"] │
│    - 逆方向ループ実行: (Count - 1) down to 0           │
│    - SavedSongResult キャスト検査および UID 照合後除去 │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 3. 3 段階難易度クリアリスト浄化                        │
│    - easy_pass, hard_pass, master_pass リスト走査      │
│    - 仮想 UIDs 発見時にリストから RemoveAt             │
└────────────────────────────────────────────────────────┘
      │
      ▼
┌────────────────────────────────────────────────────────┐
│ 4. 最終選択およびマスター解禁フラグの一時復元           │
│    - SaveSelectionGuard: カスタムタグ(1999)/アルバム/  │
│      曲なら保存の間だけバニラ値に置換 (Postfix で復元) │
│    - UnlockAllMasterGuard: IsUnlockAllMaster 原本復元  │
└────────────────────────────────────────────────────────┘
      │
      ▼
[バニラ化されたセーブデータをディスクへ書き込み]
```

---

## 6. 全ドキュメントディレクトリインデックス (Documentation Index)

MOD の各技術パートを細部まで深く分析したいときに必要な原典 Markdown ファイルの場所と参照マップです。

1. **環境ビルドおよび初期セットアップ**
   * [MODDING.ja.md](../getting-started/MODDING.ja.md): プロジェクト構造、インゲーム中核概念、クイック修正箇所、ビルド（`build.bat`）とゲームフォルダ反映方法。MelonLoader 自体のインストールは扱いません。
   * [OFFLINE_CUSTOM_SANDBOX_GUIDE.ja.md](../guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.ja.md): オフラインサンドボックス（フラグファイル `save custom key/OFFLINE_SANDBOX.txt`）の動作原理と使い方。起動時に一度だけ読みます。
2. **曲データベース拡張およびアルバムタグ**
   * [UID_INJECTION.ja.md](../experiments/UID_INJECTION.ja.md): 仮想アルバムおよび仮想曲 UID 動的インジェクションプロセス仕様。
   * [CAST_AND_CUSTOM_TAG_GUIDE.ja.md](CAST_AND_CUSTOM_TAG_GUIDE.ja.md): IL2CPP 型変換ガイドおよびカスタムアルバムタグ UI 追加方法。
3. **BMS エンジンおよび譜面操作**
   * [BMS_PARSING.ja.md](../guides/BMS_PARSING.ja.md): BMS 構文解釈、WAV ファイル名パース規則およびノーツタイプ詳細コードマッピング。
   * [NOTE_EXPERIMENTS.ja.md](../experiments/NOTE_EXPERIMENTS.ja.md): 仮想ノーツスペック定義および動的ランタイム生成構造。
   * [BOSS_EXPERIMENTS.ja.md](../experiments/BOSS_EXPERIMENTS.ja.md): ボスアクション（アニメーション、フェーズ切り替え）マッピング制御フロー。
4. **ロギングおよびトラブルシューティング**
   * [LOGGING_AND_TROUBLESHOOTING.ja.md](../guides/LOGGING_AND_TROUBLESHOOTING.ja.md): デバッグロギング手法、フォントキャッシュおよびフレームワーククラッシュ自己診断ガイド。
5. **コアコード構造仕様**
   * [CODE_REFERENCE.ja.md](CODE_REFERENCE.ja.md): 各ソースファイルの構成要素、主要メソッドおよびランタイム寿命周期マッチングリファレンス。
6. **次世代プラットフォーム (Muse Dash 2) ポーティングガイド**
   * [MUSE_DASH_2_SPECULATIVE_GUIDE.ja.md](../muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.ja.md): 2026 年末新作ポーティングに備えたパッチシナリオおよび設計ロードマップ。
   * [MD2_TAG_RETARGET_MAP.ja.md](../muse-dash-2/MD2_TAG_RETARGET_MAP.ja.md): Muse Dash 2 の新規クラスマッピング予想リターゲティングレイアウト。
