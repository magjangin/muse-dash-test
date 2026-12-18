[한국어](../../docs/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [English](../../docs-en/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [日本語](MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [简体中文](../../docs-zh-CN/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)

> このドキュメントは韓国語版の翻訳です。

# 📱 モバイルタッチシステム復元および入力ブリッジガイド (Mobile Touch & Input Guide)

Muse Dash PC（Steam）ビルド内部に眠っていた **モバイルタッチ操作設定 UI（`PnlInputMobile`）の復元** と **インゲームバトル マウス/タッチブリッジ（[`MouseTouchBridgePatches`](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs)）** に関する技術仕様および動作原理ドキュメントです。

---

## 1. システム概要と背景

Muse Dash は元々モバイル（iOS / Android）向けに開発されたのち PC（Steam）へ移植されたゲームです。Unity マルチプラットフォーム単一コードベースの特性上、PC Steam クライアント内部にもモバイル専用 UI アセット、翻訳テキスト、タッチ判定ロジックが 100% 完全に保存されていました。

```mermaid
flowchart TD
    subgraph UI ["1. 設定 UI レイヤー"]
        A["PnlPlaySetting (オプション設定画面)"] -->|入力設定クリック| B["PnlInputMobile 強制有効化"]
        B -->|左右/上下・反転設定保存| C["GameTouchPlay 静的フラグ更新"]
    end

    subgraph Battle ["2. インゲームバトル入力レイヤー"]
        T["タッチスクリーン (デジタイザ)"] -->|Input System| TI["TouchInput 接点読取"]
        M["マウス"] --> E["MouseTouchBridgePatches"]
        TI --> E
        TI -.->|接点がある間マウスを遮断| M
        E -->|画面分割座標計算| F{"Air / Ground 判定"}
        F -->|BATTLE_AIR| G["StandloneController / InputManager"]
        F -->|BATTLE_GROUND| G
        G --> H["バトルエンジン 打撃 / 滞空 / コンボ処理"]
    end
```

> [!IMPORTANT]
> タッチスクリーンはレガシー `UnityEngine.Input` ではなく **新しい Input System** で読み取ります。
> 理由と実測根拠は [3.1 タッチ入力バックエンド](#31-タッチ入力バックエンドどのレイヤーで読むか) を参照してください。

---

## 2. モバイル設定 UI 復元（[`PnlInputMobilePatch.cs`](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs)）

### 2.1 パネル構造と役割
* **`PnlPlaySetting`：** インゲーム全体設定管理パネル。PC 環境ではデフォルトで PC 用キー設定（`m_PnlInputSettingStandlone`）を開くようになっている。
* **`PnlInputMobile`：** モバイル専用タッチ設定パネル。
  * **左右分割モード（デフォルト）：** 画面左側 = 空中（Air）、画面右側 = 地上（Ground）
  * **上下分割モード：** 画面上側 = 空中（Air）、画面下側 = 地上（Ground）
  * **反転（Reverse）：** タッチ領域の左右/上下反転
  * **手動 / 自動 FEVER：** フィーバー発動モード設定

### 2.2 パッチ実装
以下は要点のみ絞った要約です（実コードには例外処理とログがさらにあります）。**ボタンリスナー内で両方のスイッチを毎回確認します。** モバイルタッチモードがオフなら PC キー設定パネルをそのまま残します。
```csharp
[HarmonyPatch(typeof(PnlPlaySetting), nameof(PnlPlaySetting.OnAwake))]
public static class PnlPlaySetting_OnAwake_MobileInput_Patch
{
    public static void Postfix(PnlPlaySetting __instance)
    {
        if (__instance.m_BtnInputSetting != null)
        {
            __instance.m_BtnInputSetting.onClick.AddListener((UnityAction)(() =>
            {
                // MelonPreferences(EnableMobileTouch)と config.txt(모바일터치조작)の両方がオンである必要があります。
                if (!ModConfig.EnableMobileTouch || !InputOverlay.enableMobileTouch) return;

                // PC 用キー設定パネル非表示およびモバイルタッチパネル有効化
                if (__instance.m_PnlInputSettingStandlone != null)
                    __instance.m_PnlInputSettingStandlone.SetActive(false);

                if (__instance.m_PnlInputSettingMobile != null)
                    __instance.m_PnlInputSettingMobile.SetActive(true);
            }));
        }
    }
}
```

---

## 3. バトルエンジン マウス/タッチブリッジ（[`MouseTouchBridgePatches.cs`](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs)）

### 3.1 タッチ入力バックエンド：どのレイヤーで読むか

> この節は ROG Ally で画面タッチが指1本しか認識されなかった問題を追跡して確定した内容です。**タッチ関連コードを修正する際は必ず先にお読みください。**

**レガシー `UnityEngine.Input` ではタッチを読み取れません。** ゲームが Unity 2019.4.41f1 であり、このバージョンのレガシー Input は Windows スタンドアロンでタッチデジタイザを読めないためです。

最も危険な点は **レガシー API が「サポートしている」と虚偽の回答をする** ことです。ROG Ally での実測結果です。

| レイヤー | 測定結果 | 判定 |
| :--- | :--- | :--- |
| **1. Windows** | `SM_DIGITIZER=0xC1`（内蔵タッチ＋マルチタッチ＋READY）、`SM_MAXIMUMTOUCHES=10` | ハードウェア正常 |
| **2. レガシー Input** | **`touchSupported=True`** なのに **`touchCount=0`** | **機能停止** |
| **3. 新 Input System** | `Touchscreen` デバイス `enabled=True`、接点スロット 10個 | **正常** |

`Input.touchSupported` が `True` だからといってタッチが入ってくるわけではありません。この値は OS 能力照会結果を反映しているだけで、実際には接点が1つも伝達されません。ゲームに届くのは Windows が昇格させたマウスイベントのみであり、**昇格は指1本しかサポートしない**ため空中/地上同時入力が根本的に不可能になります。

一方、ゲームの `IControlable`（`Il2CppAssets.Scripts.GameCore.Controller`、`SignatureDumper` で出力した `Decompiled/` で確認可能。このフォルダは `.gitignore` 対象のためリポジトリにはありません）には `GetTouchs(List<TouchControl>)` が存在し、`Unity.InputSystem.dll` フルパッケージが搭載されています。**ゲーム自体がすでに Input System ベースであり、機能していなかったのはレガシー経路1つだけでした。**

したがって接点読取は [`TouchInput`](../../muse%20dash%20test/Core/TouchInput.cs) が専任します。

```csharp
var screen = Touchscreen.current;          // 新 Input System
var touches = screen.touches;              // 接点スロット 10個

bool began  = t.press.wasPressedThisFrame;
bool ended  = t.press.wasReleasedThisFrame;
bool held   = t.press.isPressed;
Vector2 pos = t.position.ReadValue();
```

> [!WARNING]
> **接点識別子に `touchId` を使ってはいけません。** Input System の `touchId` は単調増加するためプレイが長くなるほど値が際限なく大きくなります。ゲームに渡す識別子は **スロットインデックス（0〜9）** を使用します。

レガシー経路（`Input.touches`）は他環境向けフォールバックとしてのみ残っており、Windows では呼ばれません。

#### マウス昇格による二重判定の遮断

画面に指が触れている間、Windows は1本目の指を **マウスクリックとしても昇格させて** 送ります。両経路を受け取ると1回のタッチが二重に判定されます。これを防ぐため、接点がある間とその直後 **0.25秒間** マウス入力を無視します。

猶予時間が必要な理由は重要です。昇格されたマウスはタッチより **1〜2フレーム遅れて** 届きます。猶予なしに「接点があるときだけ」遮断すると、指を離した瞬間に接点はすでに消えているのに昇格マウスのリリースが遅れて入り、誤ったレーンにゴースト入力を残します。

指が画面にないときは実際のマウスが通常通り動作します。

### 3.2 PC 入力パイプライン解析
バトル入力は **`StandloneController`**（`Il2CppAssets.Scripts.GameCore.Controller`）と **`InputManager`**（`Il2CppAssets.Scripts.PeroTools.Managers`）の3大メソッドを通じてポーリングされます：
1. `GetButtonDown(MDButtonType buttonName)`：打撃開始フレーム
2. `GetButton(MDButtonType buttonName)`：ホールド（ロングノーツおよびジャンプ滞空維持）フレーム
3. `GetButtonUp(MDButtonType buttonName)`：キーリリースフレーム

### 3.3 中核トラブルシューティング：Air/Ground 同時発動バグ解決
* **問題点：** PC デフォルトキー設定でマウス左クリックがすでに地上（Ground）に割り当てられているため、画面左側（空中）をクリックした際に `BATTLE_AIR`（MOD 注入）と `BATTLE_GROUND`（元の PC マッピング）が同時に呼ばれ、ジャンプした直後に地面へ落ちるバグが発生。
* **解決策（相互排他フィルタリング）：**
  * 空中（Air）領域クリック時：`BATTLE_AIR` にキーを注入し、`BATTLE_GROUND` に残っていた元信号は `result.Clear()` で完全遮断。
  * 地上（Ground）領域クリック時：`BATTLE_GROUND` にキーを注入し、`BATTLE_AIR` 信号は `result.Clear()` で完全遮断。
* **結果としてキーボード・パッドの空中/地上入力はオフになります。** `result.Clear()` は `BATTLE_AIR`/`BATTLE_GROUND` 結果を毎回丸ごと空にしてマウス・タッチ入力だけを入れ直すため、モバイルタッチ操作がオンの間（`EnableMobileTouch` + `모바일터치조작=true`）はキーボードでノーツを叩けません。フィーバー（`BATTLE_FEVER`）には触れません。
* **キー ID 正規化：**
  * 任意の大きなインデックス（100 等）の代わりにインゲーム正規アクションインデックス（`0`、`1`）を使用し、ロングノーツおよびジャンプ滞空が途切れず 100% 正常維持されるよう修正。

### 3.4 画面分割座標判定式
```csharp
private static bool CalculateIsAir(Vector2 screenPos)
{
    bool isLeftRight = GameTouchPlay.isTouchLeftRight;
    bool isReverse = GameTouchPlay.isTouchReverse || GameTouchPlay.isReverse;

    if (isLeftRight)
    {
        // [左右分割] デフォルト: X < Width / 2 なら空中(Air)
        bool isLeft = screenPos.x < (Screen.width * 0.5f);
        return isReverse ? !isLeft : isLeft;
    }
    else
    {
        // [上下分割] デフォルト: Y > Height / 2 なら空中(Air)
        bool isTop = screenPos.y > (Screen.height * 0.5f);
        return isReverse ? !isTop : isTop;
    }
}
```

#### レーン固定（Lane Latch）

この判定は **押し始めた瞬間にのみ** 実行し、結果を接点ごとに記憶します（`_touchSlotIsAir`）。ホールドとリリースは記憶しておいた値を使います。

毎フレーム現在座標で再計算すると、ロングノーツを掴んだまま指が分割線を越えた瞬間に判定レーンが変わりノーツが途切れます。マウスの `_btn0IsAir` / `_btn1IsAir` と同じ役割です。

---

## 4. インゲームテストおよび操作方法

| 操作 | 動作 | 説明 |
| :--- | :--- | :--- |
| **画面左側 / 上側 左クリック** | **空中（Air / Jump）** | クリックでジャンプ打撃、押し続けると空中滞空およびロングノーツ維持 |
| **画面右側 / 下側 左クリック** | **地上（Ground / Punch）** | クリックで地上打撃、押し続けると地上ロングノーツ維持 |
| **マウス右クリック** | **2本目の指（Finger 1）** | マウス左クリックと交互に押して高難度連打・同時押しが可能 |
| **タッチスクリーン直接タッチ** | **10点マルチタッチ** | ROG Ally、Steam Deck、Surface、液タブ等でモバイル同様にタッチプレイ。2本の指で空中/地上同時入力可能 |

> [!NOTE]
> タッチとマウスは **同時に使われません。** 画面に指が触れている間はマウスが無視され（→ [3.1](#マウス昇格による二重判定の遮断)）、指を離して 0.25秒経つとマウスが再び動作します。

---

## 5. 設定ファイル連携仕様（Config Files）

### 5.1 `save custom key/config.txt`
メモ帳等でリアルタイム修正可能な `config.txt` に `[6] 모바일 터치 조작` セクションが追加されました。

```ini
# ============================================================================
#  [6] 모바일 터치 조작 (Mobile Touch & Mouse Bridge)
# ============================================================================
#  모바일터치조작 : true면 인게임 '입력 설정'이 모바일 UI(PnlInputMobile)로 열리고,
#                   마우스 클릭 및 터치스크린 입력을 모바일 터치(공중/지상)로 인식합니다.
#                   (좌우/상하 분할 모드, 되돌리기 반전 설정은 인게임 설정창에서 직접 조절 가능)
#  값 형식        : true / false  (on/off, 켜짐/끔, 1/0 도 됩니다)
# ----------------------------------------------------------------------------
모바일터치조작=false
```

*（`모바일터치조작=true` の場合、インゲーム「入力設定」がモバイル UI `PnlInputMobile` として開き、マウスクリックおよびタッチスクリーン入力をモバイルの空中/地上タッチとして認識します。）*

### 5.2 `UserData/MelonPreferences.cfg`
MelonLoader の統合機能トグル設定にもモバイルタッチ機能のオン/オフ項目が登録されています。（デフォルト：**`true`**）
```toml
[muse-dash-custom-chart-features]
EnableMobileTouch = true
```

**両方のスイッチがオンになって初めて動作します。** `EnableMobileTouch`（機能全体スイッチ、デフォルト `true`）と `config.txt` の `모바일터치조작`（ゲーム中すぐ反映されるユーザースイッチ、デフォルト `false`）です。そのためデフォルト設定のままではオフになっており、`모바일터치조작=true` に変えることでオンになります。

---

## 6. ログ

### 6.1 正常動作時

バトル入力はログを残しません。リズムゲームの特性上1秒間に数回ずつ溜まりログファイルが急速に肥大化するため、v0.9.9 で毎入力ログをすべて削除しました。

タッチが最初に入ったとき **セッションあたり1行** だけ記録します。使用中のバックエンドを特定するための手がかりです。（v0.10.0 から UMPC 環境では `Error` レベルで自動動作するためこの案内ログすら抑制され、例外/エラー時のみ記録されます。）

```text
[TouchInput] 터치스크린 입력을 InputSystem 백엔드로 처리합니다.
```

設定 UI 側のログは `LogLevel = "Verbose"`（`EnableVerboseLog = true`）のときのみ出力されます。（デフォルト `Info` または UMPC の `Error` レベルでは隠れます。）

```text
📱 [MobileSetting] PnlPlaySetting.OnAwake 감지 - 모바일 입력 설정 패널 연동 시도
📱 [MobileSetting] 입력 설정 버튼 클릭됨! -> PnlInputMobile 강제 표시 시도
📱 [PnlInputMobile] 좌우 분할 모드(LeftRight) 설정 변경됨: True
```

### 6.2 異常兆候

以下のログは正常動作中には出ません。出力されたならそれ自体が問題信号です。

| ログ | 意味 | 対応 |
| :--- | :--- | :--- |
| `백엔드로 처리합니다` に **`Legacy`** 表記 | Input System を見つけられずレガシーへフォールバック | Windows ではタッチが1接点に制限される |
| `[TouchInput] Input System 판독 실패` | `Touchscreen` アクセス中の例外 | ゲームアップデートで Input System 構成が変わったか確認 |
| `[MouseTouchBridge] Inject... 에러` | 入力注入中の例外 | スタックトレースで原因追跡 |

### 6.3 タッチが反応しないときの確認順

レイヤーを1つずつ絞り込む必要があります。症状だけ見て原因を断定すると見当違いの箇所を直すことになります。

1. **モバイルタッチモードがオンになっているか** — オフならブリッジ自体が動作しません（`config.txt` の `모바일터치조작`）
2. **バックエンドログが `InputSystem` か** — `Legacy` だったりログ自体がなければ接点がそもそも届いていません
3. **Windows がデジタイザを認識しているか** — `GetSystemMetrics(SM_DIGITIZER)` が `0x80`（READY）ビットを含むか確認。ここで引っかかるなら Unity ではなくドライバの問題です

> [!TIP]
> 3レイヤーを一度に記録する診断プローブを原因究明当時に使用しました。必要なら [v0.9.7 タグ](https://github.com/magjangin/muse-dash-test/releases/tag/v0.9.7) の `Core/TouchBackendProbe.cs` を参照してください。原因が確定したため v0.9.9 で削除しました。
