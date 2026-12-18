[한국어](../../docs/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [English](MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [日本語](../../docs-ja/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [简体中文](../../docs-zh-CN/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)

> This is a translation of the Korean document.

# 📱 Mobile Touch Restoration & Input Bridge Guide

Technical specification and behavior guide for **restoring the dormant mobile touch input settings UI (`PnlInputMobile`)** inside the PC (Steam) build of Muse Dash and the **in-game battle mouse/touch bridge ([`MouseTouchBridgePatches`](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs))**.

---

## 1. System Overview & Background

Muse Dash was originally developed for mobile (iOS / Android) and later ported to PC (Steam). Because of Unity's unified multi-platform codebase, 100% of the mobile-only UI assets, localized strings, and touch judgment logic remained intact inside the PC Steam client.

```mermaid
flowchart TD
    subgraph UI ["1. Settings UI Layer"]
        A["PnlPlaySetting (Options Menu)"] -->|Click Input Settings| B["Force-enable PnlInputMobile"]
        B -->|Save Left-Right / Top-Bottom & Reverse settings| C["Update GameTouchPlay static flags"]
    end

    subgraph Battle ["2. In-Game Battle Input Layer"]
        T["Touchscreen (Digitizer)"] -->|Input System| TI["TouchInput contact reader"]
        M["Mouse"] --> E["MouseTouchBridgePatches"]
        TI --> E
        TI -.->|Block mouse while contacts exist| M
        E -->|Screen-split coordinate check| F{"Air / Ground Check"}
        F -->|BATTLE_AIR| G["StandloneController / InputManager"]
        F -->|BATTLE_GROUND| G
        G --> H["Battle engine hit / float / combo handling"]
    end
```

> [!IMPORTANT]
> Touchscreens are read via the **new Input System**, not legacy `UnityEngine.Input`.
> See [3.1 Touch Input Backend](#31-touch-input-backend-which-layer-reads-touch) for the reason and measured evidence.

---

## 2. Mobile Settings UI Restoration ([`PnlInputMobilePatch.cs`](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs))

### 2.1 Panel Structure & Roles
* **`PnlPlaySetting`:** Overall in-game settings panel. On PC, it defaults to opening the PC keybinding panel (`m_PnlInputSettingStandlone`).
* **`PnlInputMobile`:** Mobile-only touch settings panel.
  * **Left/Right Split Mode (Default):** Left half of screen = Air, Right half = Ground
  * **Top/Bottom Split Mode:** Top half of screen = Air, Bottom half = Ground
  * **Reverse:** Flips Air/Ground halves left-right or top-bottom
  * **Manual / Auto FEVER:** Fever activation mode setting

### 2.2 Patch Implementation
Below is a condensed summary (actual code includes extra exception handling and logging). **Both toggles are checked on every click inside the button listener.** If mobile touch mode is off, the PC keybinding panel is left intact.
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
                // Both MelonPreferences(EnableMobileTouch) and config.txt(모바일터치조작) must be on.
                if (!ModConfig.EnableMobileTouch || !InputOverlay.enableMobileTouch) return;

                // Hide PC keybinding panel and show mobile touch panel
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

## 3. Battle Engine Mouse/Touch Bridge ([`MouseTouchBridgePatches.cs`](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs))

### 3.1 Touch Input Backend: Which Layer Reads Touch

> This section records findings from tracking down why the ROG Ally touchscreen only recognized a single finger. **Read this before modifying any touch-related code.**

**Touches cannot be read with legacy `UnityEngine.Input`.** The game runs on Unity 2019.4.41f1, whose legacy Input module cannot read touch digitizers on Windows standalone builds.

The biggest trap is that **the legacy API falsely reports "supported"**. Here are actual measurements on an ROG Ally:

| Layer | Measurement | Verdict |
| :--- | :--- | :--- |
| **1. Windows** | `SM_DIGITIZER=0xC1` (integrated touch + multi-touch + READY), `SM_MAXIMUMTOUCHES=10` | Hardware healthy |
| **2. Legacy Input** | **`touchSupported=True`**, yet **`touchCount=0`** | **Dead** |
| **3. New Input System** | `Touchscreen` device `enabled=True`, 10 contact slots | **Working** |

`Input.touchSupported == True` does not mean touches arrive. That property merely reflects OS capability queries, while zero contacts are ever delivered. What reaches the game is only Windows-promoted mouse events—and **promotion supports only 1 finger**, making simultaneous Air/Ground input impossible.

Meanwhile, the game's `IControlable` (`Il2CppAssets.Scripts.GameCore.Controller`, viewable in `SignatureDumper`'s gitignored `Decompiled/` folder) has `GetTouchs(List<TouchControl>)` and ships the full `Unity.InputSystem.dll` package. **The game itself is already Input System-based; only the legacy path was dead.**

Therefore, [`TouchInput`](../../muse%20dash%20test/Core/TouchInput.cs) handles contact reading exclusively:

```csharp
var screen = Touchscreen.current;          // New Input System
var touches = screen.touches;              // 10 contact slots

bool began  = t.press.wasPressedThisFrame;
bool ended  = t.press.wasReleasedThisFrame;
bool held   = t.press.isPressed;
Vector2 pos = t.position.ReadValue();
```

> [!WARNING]
> **Do not use `touchId` as the contact identifier.** Input System's `touchId` increases monotonically and grows unboundedly during long sessions. Always pass the **slot index (0–9)** to the game.

The legacy path (`Input.touches`) remains only as a fallback for other platforms and is never called on Windows.

#### Blocking Double Judgments from Mouse Promotion

While a finger touches the screen, Windows also promotes the first finger into a **mouse click**. Accepting both paths causes a single touch to be judged twice. To prevent this, mouse input is ignored while any contact is active and for **0.25 seconds** immediately afterward.

That grace window matters: promoted mouse events arrive **one or two frames later** than raw touch contacts. Blocking only "while a contact exists" lets the delayed mouse-release arrive right after the finger lifts, leaving a ghost input on the wrong lane.

When no fingers are on the screen, the real mouse works normally.

### 3.2 PC Input Pipeline Analysis
Battle inputs are polled via 3 core methods on **`StandloneController`** (`Il2CppAssets.Scripts.GameCore.Controller`) and **`InputManager`** (`Il2CppAssets.Scripts.PeroTools.Managers`):
1. `GetButtonDown(MDButtonType buttonName)`: Hit start frame
2. `GetButton(MDButtonType buttonName)`: Hold frame (long-note hold & air float maintenance)
3. `GetButtonUp(MDButtonType buttonName)`: Key release frame

### 3.3 Key Troubleshooting: Resolving Simultaneous Air/Ground Trigger Bug
* **Problem:** PC default keybindings already map mouse left-click to Ground, so clicking the left half of the screen (Air) fired both `BATTLE_AIR` (mod-injected) and `BATTLE_GROUND` (original PC mapping) simultaneously, causing the character to drop straight back to the ground right after jumping.
* **Solution (Mutually Exclusive Filtering):**
  * When clicking/touching the Air region: inject into `BATTLE_AIR` and completely block leftover original signals in `BATTLE_GROUND` via `result.Clear()`.
  * When clicking/touching the Ground region: inject into `BATTLE_GROUND` and completely block `BATTLE_AIR` signals via `result.Clear()`.
* **Side effect—keyboard/gamepad Air/Ground inputs are disabled:** Because `result.Clear()` wipes `BATTLE_AIR`/`BATTLE_GROUND` results every frame and repopulates only mouse/touch inputs, you cannot hit notes with the keyboard while mobile touch mode is active (`EnableMobileTouch` + `모바일터치조작=true`). `BATTLE_FEVER` is left untouched.
* **Action ID Normalization:**
  * Uses the game's canonical action IDs (`0`, `1`) instead of arbitrary large integers (e.g. 100) so long-note holds and mid-air float remain 100% intact.

### 3.4 Screen-Split Coordinate Judgment Formula
```csharp
private static bool CalculateIsAir(Vector2 screenPos)
{
    bool isLeftRight = GameTouchPlay.isTouchLeftRight;
    bool isReverse = GameTouchPlay.isTouchReverse || GameTouchPlay.isReverse;

    if (isLeftRight)
    {
        // [Left/Right Split] Default: X < Width / 2 is Air
        bool isLeft = screenPos.x < (Screen.width * 0.5f);
        return isReverse ? !isLeft : isLeft;
    }
    else
    {
        // [Top/Bottom Split] Default: Y > Height / 2 is Air
        bool isTop = screenPos.y > (Screen.height * 0.5f);
        return isReverse ? !isTop : isTop;
    }
}
```

#### Lane Latching

This check runs **only at press start**, and the result is latched per contact (`_touchSlotIsAir`). Hold and release events reuse the latched lane.

Recalculating every frame would switch lanes the moment a finger crosses the center split line mid-hold, breaking long notes. Mouse inputs do the same via `_btn0IsAir` / `_btn1IsAir`.

---

## 4. In-Game Testing & Controls

| Input | Action | Description |
| :--- | :--- | :--- |
| **Left / Top half left-click** | **Air / Jump** | Attacks upward on click; holding maintains air float & air long notes |
| **Right / Bottom half left-click** | **Ground / Punch** | Attacks downward on click; holding maintains ground long notes |
| **Mouse right-click** | **Second Finger (Finger 1)** | Alternate with left-click for fast streams and dual hits |
| **Direct touchscreen touch** | **10-Point Multi-Touch** | Play just like mobile on ROG Ally, Steam Deck, Surface, pen displays, etc. Two fingers can hit Air & Ground simultaneously |

> [!NOTE]
> Touch and mouse are **not active simultaneously**. While a finger touches the screen, mouse input is ignored (→ [3.1](#blocking-double-judgments-from-mouse-promotion)), and resumes 0.25s after all fingers lift.

---

## 5. Configuration Files

### 5.1 `save custom key/config.txt`
Section `[6] 모바일 터치 조작` has been added to `config.txt`, which can be edited live in Notepad:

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

*(When `모바일터치조작=true`, in-game Input Settings opens `PnlInputMobile`, and mouse clicks + touchscreen inputs are handled as mobile Air/Ground touches.)*

### 5.2 `UserData/MelonPreferences.cfg`
MelonLoader's feature toggles also register the mobile touch master switch (default: **`true`**):
```toml
[muse-dash-custom-chart-features]
EnableMobileTouch = true
```

**Both switches must be enabled for it to work:** `EnableMobileTouch` (overall feature toggle, default `true`) and `모바일터치조작` in `config.txt` (live user switch, default `false`). Therefore, it is off out of the box and activates once you set `모바일터치조작=true`.

---

## 6. Logs

### 6.1 Normal Operation

Battle inputs are not logged. Because rhythm games generate multiple events per second and quickly bloat log files, all per-input logs were removed in v0.9.9.

When the first touch arrives, only **one line per session** is logged as a clue to which backend is active (from v0.10.0, UMPC devices default to `Error` log level, suppressing even this info line so logs only record exceptions/errors):

```text
[TouchInput] 터치스크린 입력을 InputSystem 백엔드로 처리합니다.
```

Settings UI logs only appear when `LogLevel = "Verbose"` (`EnableVerboseLog = true`) (hidden at default `Info` or UMPC `Error` level):

```text
📱 [MobileSetting] PnlPlaySetting.OnAwake 감지 - 모바일 입력 설정 패널 연동 시도
📱 [MobileSetting] 입력 설정 버튼 클릭됨! -> PnlInputMobile 강제 표시 시도
📱 [PnlInputMobile] 좌우 분할 모드(LeftRight) 설정 변경됨: True
```

### 6.2 Warning Signs

The logs below never appear during normal operation; if printed, they indicate a fault:

| Log | Meaning | Action |
| :--- | :--- | :--- |
| `백엔드로 처리합니다` mentions **`Legacy`** | Could not find Input System and fell back to Legacy | Touch on Windows is limited to 1 contact |
| `[TouchInput] Input System 판독 실패` | Exception while reading `Touchscreen` | Check if a game update changed Input System setup |
| `[MouseTouchBridge] Inject... 에러` | Exception during input injection | Check stack trace to find cause |

### 6.3 Checklist When Touch Does Not Work

Narrow down layer by layer; guessing from symptoms alone leads to fixing the wrong layer:

1. **Is mobile touch mode enabled?** — If off, the bridge does not run at all (`모바일터치조작` in `config.txt`).
2. **Does the backend log say `InputSystem`?** — If it says `Legacy` or there is no log at all, contacts are not arriving.
3. **Does Windows see the digitizer?** — Verify `GetSystemMetrics(SM_DIGITIZER)` includes the `0x80` (READY) bit. If it fails here, it is a driver issue rather than Unity.

> [!TIP]
> A 3-layer diagnostic probe was used while tracking down the root cause. If needed, refer to `Core/TouchBackendProbe.cs` at the [v0.9.7 tag](https://github.com/magjangin/muse-dash-test/releases/tag/v0.9.7). Once the cause was confirmed, it was removed in v0.9.9.
