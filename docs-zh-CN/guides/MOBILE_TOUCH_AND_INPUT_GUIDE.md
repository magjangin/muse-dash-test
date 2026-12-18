[한국어](../../docs/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [English](../../docs-en/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [日本語](../../docs-ja/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) · [简体中文](MOBILE_TOUCH_AND_INPUT_GUIDE.md)

> 本文档为韩语原版的翻译。

# 📱 移动端触控系统恢复与输入桥接指南 (Mobile Touch & Input Guide)

本文档介绍在 Muse Dash PC（Steam）版中**恢复原本休眠的移动端触控设置界面（`PnlInputMobile`）**以及**局内战斗鼠标/触控桥接（[`MouseTouchBridgePatches`](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs)）**的技术规格与工作原理。

---

## 1. 系统概述与背景

Muse Dash 最初面向移动端（iOS / Android）开发，之后移植到 PC（Steam）。由于 Unity 多平台单一代码库的特性，PC Steam 客户端内部依然 100% 完整保留了移动端专用 UI 资产、翻译文本与触控判定逻辑。

```mermaid
flowchart TD
    subgraph UI ["1. 设置 UI 层"]
        A["PnlPlaySetting (选项设置界面)"] -->|点击输入设置| B["强制激活 PnlInputMobile"]
        B -->|保存左右/上下、反转设置| C["更新 GameTouchPlay 静态标志"]
    end

    subgraph Battle ["2. 局内战斗输入层"]
        T["触摸屏 (数位化触控层)"] -->|Input System| TI["TouchInput 读取触点"]
        M["鼠标"] --> E["MouseTouchBridgePatches"]
        TI --> E
        TI -.->|存在触点期间屏蔽鼠标| M
        E -->|分屏坐标计算| F{"Air / Ground 判定"}
        F -->|BATTLE_AIR| G["StandloneController / InputManager"]
        F -->|BATTLE_GROUND| G
        G --> H["战斗引擎 击打 / 滞空 / 连击处理"]
    end
```

> [!IMPORTANT]
> 触摸屏并非通过传统 `UnityEngine.Input` 读取，而是通过 **新版 Input System** 读取。
> 原因与实测依据见 [3.1 触控输入后端](#31-触控输入后端从哪一层读取)。

---

## 2. 移动端设置 UI 恢复（[`PnlInputMobilePatch.cs`](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs)）

### 2.1 面板结构与职责
* **`PnlPlaySetting`：** 游戏全局设置管理面板。在 PC 环境下默认打开 PC 键位设置面板（`m_PnlInputSettingStandlone`）。
* **`PnlInputMobile`：** 移动端专用触控设置面板。
  * **左右分屏模式（默认）：** 屏幕左侧 = 空中（Air），屏幕右侧 = 地面（Ground）
  * **上下分屏模式：** 屏幕上方 = 空中（Air），屏幕下方 = 地面（Ground）
  * **反转（Reverse）：** 左右/上下触控区域对调
  * **手动 / 自动 FEVER：** 设定 Fever 触发模式

### 2.2 补丁实现
下面仅列出核心逻辑摘要（实际代码还包含异常处理与日志）。**每次点击按钮时都会在监听器内检查两个开关。** 若未开启移动端触控模式，则保留原 PC 键位面板不动。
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
                // MelonPreferences(EnableMobileTouch) 与 config.txt(모바일터치조작) 必须同时开启。
                if (!ModConfig.EnableMobileTouch || !InputOverlay.enableMobileTouch) return;

                // 隐藏 PC 键位设置面板并激活移动端触控面板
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

## 3. 战斗引擎鼠标/触控桥接（[`MouseTouchBridgePatches.cs`](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs)）

### 3.1 触控输入后端：从哪一层读取

> 本节是在排查 ROG Ally 屏幕触控仅识别 1 根手指的问题时确认的结论。**修改任何触控相关代码前请务必先阅读本节。**

**传统 `UnityEngine.Input` 无法读取触控。** 游戏基于 Unity 2019.4.41f1，该版本的传统 Input 模块在 Windows 独立版构建中无法读取触控数位层。

最危险之处在于 **传统 API 会谎报“支持”**。以下为 ROG Ally 实测结果：

| 层级 | 实测结果 | 结论 |
| :--- | :--- | :--- |
| **1. Windows** | `SM_DIGITIZER=0xC1`（内置触控 + 多点触控 + READY）、`SM_MAXIMUMTOUCHES=10` | 硬件正常 |
| **2. 传统 Input** | **`touchSupported=True`** 但 **`touchCount=0`** | **已失效** |
| **3. 新 Input System** | `Touchscreen` 设备 `enabled=True`，10 个触点槽位 | **正常** |

`Input.touchSupported` 为 `True` 并不代表触控能传进来。该属性仅仅反映了系统能力查询结果，实际上一个触点都不会送达。真正到达游戏的只有 Windows 提升（promote）过来的鼠标事件，而 **鼠标提升仅支持单指**，导致根本无法同时触发空中/地面输入。

另一方面，游戏自身的 `IControlable`（`Il2CppAssets.Scripts.GameCore.Controller`，可在 `SignatureDumper` 生成的 `Decompiled/` 中查看；该目录被 `.gitignore` 忽略故不在仓库内）存在 `GetTouchs(List<TouchControl>)`，并内置了完整的 `Unity.InputSystem.dll`。**游戏本身早已基于 Input System，失效的仅是传统路径而已。**

因此触点读取由 [`TouchInput`](../../muse%20dash%20test/Core/TouchInput.cs) 专门负责：

```csharp
var screen = Touchscreen.current;          // 新版 Input System
var touches = screen.touches;              // 10 个触点槽位

bool began  = t.press.wasPressedThisFrame;
bool ended  = t.press.wasReleasedThisFrame;
bool held   = t.press.isPressed;
Vector2 pos = t.position.ReadValue();
```

> [!WARNING]
> **切勿使用 `touchId` 作为触点标识符。** Input System 的 `touchId` 单调递增，游玩时间越长数值会无限增大。传给游戏的标识符必须使用 **槽位索引（0~9）**。

传统路径（`Input.touches`）仅保留作其他环境的回退方案，在 Windows 上不会被调用。

#### 屏蔽鼠标提升导致的双重判定

手指接触屏幕期间，Windows 还会把第一根手指**同时提升为鼠标点击**发送出来。若两边都接收，一次点击会被判定两次。为防止这一点，只要存在触点及随后 **0.25 秒** 内一律忽略鼠标输入。

之所以需要缓冲窗口非常关键：被提升的鼠标事件到达时间比触摸**晚一到两帧**。如果不留缓冲只做到“存在触点时拦截”，在抬手瞬间触点刚消失，滞后到达的鼠标松手事件就会在错误轨道上留下幽灵输入。

屏幕无触点时，真实鼠标照常工作。

### 3.2 PC 输入管线分析
战斗输入通过 **`StandloneController`**（`Il2CppAssets.Scripts.GameCore.Controller`）与 **`InputManager`**（`Il2CppAssets.Scripts.PeroTools.Managers`）的 3 个核心方法轮询：
1. `GetButtonDown(MDButtonType buttonName)`：击打起始帧
2. `GetButton(MDButtonType buttonName)`：按住帧（长按及跳跃滞空维持）
3. `GetButtonUp(MDButtonType buttonName)`：松键帧

### 3.3 核心排障：解决 Air/Ground 同时触发 Bug
* **问题：** PC 默认键位中鼠标左键已经绑定到地面（Ground），因此点击屏幕左侧（空中）时会同时触发 `BATTLE_AIR`（Mod 注入）与 `BATTLE_GROUND`（原版 PC 映射），导致刚跳起来就立刻掉回地面。
* **解决方案（互斥过滤）：**
  * 点击空中（Air）区域时：向 `BATTLE_AIR` 注入按键，并用 `result.Clear()` 彻底清除残留在 `BATTLE_GROUND` 的原信号。
  * 点击地面（Ground）区域时：向 `BATTLE_GROUND` 注入按键，并用 `result.Clear()` 彻底清除 `BATTLE_AIR` 信号。
* **副作用——键盘/手柄的空中与地面输入将被关闭：** 因为 `result.Clear()` 每帧都会清空 `BATTLE_AIR`/`BATTLE_GROUND` 的结果并只重新填入鼠标与触控输入，所以在开启移动端触控操作期间（`EnableMobileTouch` + `모바일터치조작=true`）无法用键盘打音符；Fever（`BATTLE_FEVER`）不受影响。
* **按键 ID 规范化：**
  * 放弃随意的大索引（如 100），改用局内正规动作索引（`0`、`1`），确保长按与空中滞空 100% 稳定维持不中断。

### 3.4 分屏坐标判定公式
```csharp
private static bool CalculateIsAir(Vector2 screenPos)
{
    bool isLeftRight = GameTouchPlay.isTouchLeftRight;
    bool isReverse = GameTouchPlay.isTouchReverse || GameTouchPlay.isReverse;

    if (isLeftRight)
    {
        // [左右分屏] 默认：X < Width / 2 为空中(Air)
        bool isLeft = screenPos.x < (Screen.width * 0.5f);
        return isReverse ? !isLeft : isLeft;
    }
    else
    {
        // [上下分屏] 默认：Y > Height / 2 为空中(Air)
        bool isTop = screenPos.y > (Screen.height * 0.5f);
        return isReverse ? !isTop : isTop;
    }
}
```

#### 轨道锁存（Lane Latch）

该判定**仅在按下的瞬间执行**，并按触点记住结果（`_touchSlotIsAir`）。长按与松手均复用此前记住的值。

若每帧按当前坐标重新计算，按住长条期间手指只要滑过分割线就会切轨断链。鼠标的 `_btn0IsAir` / `_btn1IsAir` 也是同样原理。

---

## 4. 局内测试与操作方法

| 操作 | 动作 | 说明 |
| :--- | :--- | :--- |
| **屏幕左侧 / 上侧 左键点击** | **空中（Air / Jump）** | 点击跳跃打击，按住维持滞空及空中长按 |
| **屏幕右侧 / 下侧 左键点击** | **地面（Ground / Punch）** | 点击地面打击，按住维持地面长按 |
| **鼠标右键点击** | **第二根手指（Finger 1）** | 与左键交替点击即可应对高难连打与双押 |
| **触摸屏直接触控** | **10 点多点触控** | 在 ROG Ally、Steam Deck、Surface、数位屏等设备上像手机一样触控游玩；双指可同时输入空中与地面 |

> [!NOTE]
> 触控与鼠标**不会同时生效**。手指接触屏幕期间鼠标会被忽略（→ [3.1](#屏蔽鼠标提升导致的双重判定)），所有手指离开屏幕 0.25 秒后鼠标恢复工作。

---

## 5. 配置文件联动规格（Config Files）

### 5.1 `save custom key/config.txt`
可在记事本等实时编辑的 `config.txt` 中新增了 `[6] 모바일 터치 조작` 段落：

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

*（当 `모바일터치조작=true` 时，游戏内“输入设置”会打开移动端 UI `PnlInputMobile`，鼠标点击与触摸屏输入都会按移动端空中/地面触控识别。）*

### 5.2 `UserData/MelonPreferences.cfg`
MelonLoader 的统一功能开关中也注册了移动端触控总开关（默认值：**`true`**）：
```toml
[muse-dash-custom-chart-features]
EnableMobileTouch = true
```

**必须两个开关同时开启才会生效：** `EnableMobileTouch`（功能总开关，默认 `true`）与 `config.txt` 中的 `모바일터치조작`（局内即时生效的用户开关，默认 `false`）。因此保持默认配置时是关闭状态，需改为 `모바일터치조작=true` 才会开启。

---

## 6. 日志

### 6.1 正常运行时

战斗输入本身不记录日志。由于音游特性每秒会累积多次，日志文件会迅速膨胀，因此已在 v0.9.9 移除全部逐输入日志。

首次收到触控时仅记录**每会话一行**，用于追溯当前使用的后端。（自 v0.10.0 起在 UMPC 环境下自动以 `Error` 级别运行，连此提示日志也会被抑制，仅在异常/出错时记录。）

```text
[TouchInput] 터치스크린 입력을 InputSystem 백엔드로 처리합니다.
```

设置 UI 侧日志仅在 `LogLevel = "Verbose"`（`EnableVerboseLog = true`）时输出。（在默认 `Info` 或 UMPC `Error` 级别下隐藏。）

```text
📱 [MobileSetting] PnlPlaySetting.OnAwake 감지 - 모바일 입력 설정 패널 연동 시도
📱 [MobileSetting] 입력 설정 버튼 클릭됨! -> PnlInputMobile 강제 표시 시도
📱 [PnlInputMobile] 좌우 분할 모드(LeftRight) 설정 변경됨: True
```

### 6.2 异常征兆

下列日志在正常运行时不会出现；一旦出现本身就是故障信号：

| 日志 | 含义 | 处理 |
| :--- | :--- | :--- |
| `백엔드로 처리합니다` 中显示 **`Legacy`** | 未能找到 Input System 而回退至传统后端 | Windows 下触控将被限制为单指 |
| `[TouchInput] Input System 판독 실패` | 访问 `Touchscreen` 时抛异常 | 检查游戏更新是否改变了 Input System 结构 |
| `[MouseTouchBridge] Inject... 에러` | 注入输入时抛异常 | 查看堆栈跟踪定位原因 |

### 6.3 触控失灵时的排查顺序

必须逐层缩小范围；仅凭现象主观臆断容易修错地方：

1. **是否开启了移动端触控模式** — 未开启时桥接根本不会工作（`config.txt` 的 `모바일터치조작`）
2. **后端日志是否为 `InputSystem`** — 若为 `Legacy` 或干脆没有日志，说明根本没有收到触点
3. **Windows 是否识别到触控数位层** — 检查 `GetSystemMetrics(SM_DIGITIZER)` 是否包含 `0x80`（READY）位。卡在这一步说明是驱动问题而非 Unity 问题

> [!TIP]
> 排查根因时曾使用过一次性打印 3 层信息的诊断探针。若有需要可参考 [v0.9.7 标签](https://github.com/magjangin/muse-dash-test/releases/tag/v0.9.7) 中的 `Core/TouchBackendProbe.cs`。原因确认后已于 v0.9.9 移除。
