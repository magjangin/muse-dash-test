[한국어](../../docs/experiments/NOTE_COLOR_TINTING.md) · [English](NOTE_COLOR_TINTING.md) · [日本語](../../docs-ja/experiments/NOTE_COLOR_TINTING.md) · [简体中文](../../docs-zh-CN/experiments/NOTE_COLOR_TINTING.md)

> This is a translation of the Korean document.

# 🎨 Muse Dash Note Tint Feasibility and Measurement Specification

> [!NOTE]
> This is a tint-modulation technical specification based on runtime measurements of all note Spine skeletons, slot RGBA values, and animation timelines in *Muse Dash* in-game battle scenes via a runtime diagnostics patch (`NoteColorDiagnosticsPatch`). Both that diagnostic patch and the subsequent experimental `GearNoteColorPatch` **have been removed from the repository** (2026-08-12, `352c07b` · `cc36c14`). The numbers below were measured at that time, and the C# code at the end of this document is for reference only and is not included in the current build.

---

## 1. 🔍 Measurement Verification Results (Executive Summary)

1. **Proof of Absence of `ColorTimeline` (Most Decisive Finding)**:
   * Except for ghost notes (`Type 4`, `xx=17`), **not a single `ColorTimeline` that forcibly overwrites color/alpha exists in any normal small / big / sandbag / masher note animations (`in_up_26`, `in_down_26`, `in_nor_38`, `out_p`, `hurt_1`, etc.).**
   * **Implication**: Once C# code modifies Spine `Slot.R, G, B, A` (or `Slot.SetColor`) a single time, animation frames will not overwrite it, and **100% persistent real-time tint modulation is cleanly applied**.

2. **Stock Slot Tint State**:
   * All note slots arrive with initial RGBA values of `(1.00, 1.00, 1.00, 1.00)` (Pure White).
   * Spine's Multiply Tint formula projects cleanly at 100%.

---

## 2. 📐 Multiply Tint Fundamentals and Limitations

Final pixel color in the Spine rendering pipeline follows this formula:

$$\text{FinalColor}_{RGB} = \text{TexturePixel}_{RGB} \times \text{SlotColor}_{RGB} \times \text{TimelineColor}_{RGB}$$

### ⚠️ Physical Constraints
1. **Channel Ceiling Constraint**: Because this is multiplication, **you cannot exceed the original texture pixel's RGB channel value or revive a channel that is 0.**
2. **Cannot Increase Glow/Brightness**: Since the original slot color is `1.0` pure white, applying tint only darkens colors or shifts toward specific channels; it cannot brighten beyond the original (glow) or bleach toward white.
3. **Channel Suppression**: If a specific channel in the original pixel (e.g., Green) is 20% or lower, no matter how close to `1.0` you set Green in the tint color, the actually projected Green cannot exceed 20%.

---

## 3. 📊 Tint Matrix by Note Type

| Note Type | UID / Type | Original Base Color | Tint Freedom | Representative Tintable Colors | Untintable Colors |
| :--- | :--- | :--- | :---: | :--- | :--- |
| **Gear** | `xx=09` / Type 2 | Grayscale (`#A0A0A0`) | **⭐ Best (100%)** | **All colors: red, green, blue, yellow, purple, mint, etc.** | Glow brighter than white |
| **Sandbag** | `xx=04` / Type 8 | Orange/Yellow (`#FFE040`) | **High (80%)** | **Yellow, orange, red, lime, amber** | Blue, indigo, purple |
| **Music Note (Score Note)** | `xx=03` / Type 7 | Bright Yellow (`#FFF060`) | **High (80%)** | **Yellow, orange, lime, green, hot pink** | Blue, indigo |
| **Ghost** | `xx=17` / Type 4 | Magenta/Purple (`#FF3EB9`) | **Medium (50%)** | **Red, magenta, purple, indigo** | Green, yellow, white, pastel |
| **Normal Small/Big** | `xx=01,04..` / Type 1 | Pink / Blue (by monster) | **Medium (50%)** | On pink base: red/purple<br>On blue base: blue/mint | Green/yellow on pink<br>Red/orange on blue |
| **Heart** | `xx=02` / Type 6 | Hot Pink (`#FF4080`) | **Medium (50%)** | **Red, magenta, purple** | Green, yellow, cyan |
| **Hold Note** | `xx=02..` / Type 3 | Pink/Blue ribbon | **Medium-Low (40%)** | On pink base: red/purple | Green, yellow (color mismatch across parts) |

---

## 🔍 Detailed Technical Analysis by Note Type

### 1. Gear Note (`Type 2`, `xx=09`) — **Strongest for Tint Modulation**
* **Measured Structure**: All 15 slots are stock RGBA `(1,1,1,1)`.
* **Mechanism**: Texture pixels consist of achromatic grayscale (`R≒G≒B≒75%`), leaving equal headroom across all three channels.
* **Result**: Best tint target where **all primary colors—red, green, blue, yellow, purple, mint, etc.—project faithfully at 100%**.

### 2. Sandbag / Masher Note (`Type 8`, `xx=04`) & Music Note (`Type 7`, `xx=03`)
* **Measured Structure**: `R` (100%) and `G` (85%) channels are very high.
* **Result**: Supports clean color shifts across **Yellow ↔ Orange ↔ Red ↔ Lime ↔ Green**. (Because `B` is low, indigo/purple turns dark and muddy.)

### 3. Ghost Note (`Type 4`, `xx=17`)
* **Measured Structure**: Contains **8 `ColorTimeline` entries** inside the `in_nor_44` animation (built-in transparency fade). (Same animation measured in [GHOST_NOTE_ALPHA_HOLD.md](./GHOST_NOTE_ALPHA_HOLD.md); earlier versions of this document mistakenly wrote `in_nor_38`.)
* **Mechanism**: `R` (100%), `B` (73%), `G` (24%).
* **Result**: Supports **Red ↔ Magenta ↔ Purple ↔ Indigo**. Because the `G` ceiling is 24%, green/yellow ghosts are impossible via tint (the body collapses into dull blackish-purple).
* **Note**: Must be paired with animation `ColorTimeline` alpha-key overwrite logic ([`GHOST_NOTE_ALPHA_HOLD.md`](./GHOST_NOTE_ALPHA_HOLD.md)).

### 4. Hold Note (`Type 3`)
* **Caveat**: Head, Body ribbon, and Tail regions are separate, so identical tint RGB must be injected into all three regions simultaneously to avoid visual mismatch.

---

## 🛠️ Custom Approach Selection Guide

| Aspect | Spine Tint (C# Code-Based) | CustomSkinInjector (Asset Texture Swap) |
| :--- | :--- | :--- |
| **Implementation** | Manipulate `Slot.R, G, B` values | Replace PNG/Atlas assets |
| **Memory / Loading** | ⚡ 0ms (real-time code manipulation) | Requires asset loading |
| **Color Freedom** | ⚠️ Limited within original RGB ceilings | 🎨 100% complete freedom (green ghost, white, neon, etc.) |
| **Recommended Cases** | Gears (any color), sandbags, purple-spectrum ghosts | Green/yellow ghost notes, pure white/pastel notes |

---

## 💻 4-Layer Full-Body Tint Overwrite C# Reference Source Code

This code is the **4-layer full-body tint overwrite (Spine Slot + SlotData + Attachments + Unity Renderers) and pinpoint `zz03yy` (`zz != 00`) filtering reference logic** verified in the experimental patch. Because the experimental patch was deleted, **this code does not exist in the current repository and has not been recompiled/verified against the current build.** Use it only as a starting point.

> [!WARNING]
> Check the following before reviving it as-is:
> * **It mutates shared data.** Colors on `slot.data` (`SlotData`) and attachments (`RegionAttachment`/`MeshAttachment`) affect **all notes using the same skeleton and even subsequent songs**. Just like ghost alpha hold ([GHOST_NOTE_ALPHA_HOLD.md](./GHOST_NOTE_ALPHA_HOLD.md) §4), on songs where it is disabled you **must remember and restore the original colors**. The code below does not restore them.
> * Reading `MeshRenderer.material` makes Unity instantiate material copies. Calling it per note leaks copies continuously, so consider `sharedMaterial` or `MaterialPropertyBlock`.
> * `PlayByKey` is a hot path called for every note. Cache `GetComponentsInChildren` lookups or run them only once per skeleton.
> * Adapt it to go through `FeatureGuard` and `ModLogger` per this mod's conventions, and follow the IL2CPP value-type write-back contract ([CHECKLIST.md](../guides/CHECKLIST.md)).

```csharp
using System;
using System.Collections.Generic;
using MelonLoader;
using Il2Cpp;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// Spine 슬롯, SlotData, Attachments 및 Unity Component Renderers까지 
    /// 4계층 100% 전신 틴트 덮어쓰기를 수행하는 참조용 로직입니다.
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(SpineActionController), nameof(SpineActionController.PlayByKey))]
    public class NoteColorTintReferencePatch
    {
        // 🎨 커스텀 틴트 RGB (네온 라임 그린: R=0.1, G=1.0, B=0.3)
        public static float customR = 0.1f;
        public static float customG = 1.0f;
        public static float customB = 0.3f;

        public static void Postfix(SpineActionController __instance, string actionKey)
        {
            try
            {
                if (__instance == null) return;

                string objName = __instance.gameObject != null ? __instance.gameObject.name : "";
                if (string.IsNullOrEmpty(objName)) return;

                // 캐릭터 / 플레이어 / 이펙트 제외
                if (objName.Contains("girl") || objName.Contains("char") || objName.Contains("player") || objName.Contains("Elfin")) return;

                var skeletonAnimation = __instance.skeletonAnimation;
                var skeleton = skeletonAnimation != null ? skeletonAnimation.skeleton : null;
                if (skeleton == null) return;

                string skelName = skeleton.Data != null && !string.IsNullOrEmpty(skeleton.Data.name) ? skeleton.Data.name : objName;

                // 🎯 zz03yy (xx=03 & zz != 00) 타겟 조건 필터링
                if (!IsZz03Yy(objName) && !IsZz03Yy(skelName)) return;

                // -------------------------------------------------------------
                // 1계층: Spine 스켈레톤, 런타임 슬롯, SetupPose SlotData & Attachments
                // -------------------------------------------------------------
                var slots = skeleton.Slots;
                if (slots != null && slots.Items != null)
                {
                    int count = Math.Min(slots.Count, slots.Items.Length);
                    for (int i = 0; i < count; i++)
                    {
                        var slot = slots.Items[i];
                        if (slot == null) continue;

                        string slotName = slot.data != null ? slot.data.name : "";
                        if (string.Equals(slotName, "shadow", StringComparison.OrdinalIgnoreCase)) continue;

                        // 1-1. Runtime Slot Color
                        slot.r = customR;
                        slot.g = customG;
                        slot.b = customB;

                        // 1-2. SetupPose SlotData Color (포즈 초기화 시 되돌아감 방지)
                        if (slot.data != null)
                        {
                            slot.data.r = customR;
                            slot.data.g = customG;
                            slot.data.b = customB;
                        }

                        // 1-3. Region / Mesh Attachment Color (부위별 틴트 100% 덮어쓰기)
                        var attachment = slot.Attachment;
                        if (attachment != null)
                        {
                            var region = attachment.TryCast<Il2CppSpine.RegionAttachment>();
                            if (region != null)
                            {
                                region.r = customR;
                                region.g = customG;
                                region.b = customB;
                            }

                            var mesh = attachment.TryCast<Il2CppSpine.MeshAttachment>();
                            if (mesh != null)
                            {
                                mesh.r = customR;
                                mesh.g = customG;
                                mesh.b = customB;
                            }
                        }
                    }
                }

                // -------------------------------------------------------------
                // 2계층: Unity 하위 SpriteRenderer / MeshRenderer (롱노트 몸통 띠 메쉬 등 커버)
                // -------------------------------------------------------------
                if (__instance.gameObject != null)
                {
                    var spriteRenderers = __instance.gameObject.GetComponentsInChildren<SpriteRenderer>(true);
                    if (spriteRenderers != null)
                    {
                        foreach (var sr in spriteRenderers)
                        {
                            if (sr != null)
                            {
                                Color old = sr.color;
                                sr.color = new Color(customR, customG, customB, old.a);
                            }
                        }
                    }

                    var meshRenderers = __instance.gameObject.GetComponentsInChildren<MeshRenderer>(true);
                    if (meshRenderers != null)
                    {
                        foreach (var mr in meshRenderers)
                        {
                            if (mr != null && mr.material != null)
                            {
                                try
                                {
                                    if (mr.material.HasProperty("_Color"))
                                    {
                                        Color old = mr.material.color;
                                        mr.material.color = new Color(customR, customG, customB, old.a);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MelonLogger.Error($"[NoteColorTint] 틴트 처리 중 예외 발생: {ex}");
            }
        }

        /// <summary>
        /// zz03yy 패턴 필터: xx="03" 이고 zz != "00" 인 노트 매칭 (예: 070301, 020301 등)
        /// </summary>
        private static bool IsZz03Yy(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;

            // 1. "0003..." 등 zz="00" 인 명칭 제외
            if (name.StartsWith("0003")) return false;

            // 2. "zz03yy" 패턴 검사 (6자리 이상 UID 명칭에서 xx=03 위치 검사)
            if (name.Length >= 4 && char.IsDigit(name[0]) && char.IsDigit(name[1]) && name[2] == '0' && name[3] == '3')
            {
                // zz가 "00"이면 제외 (zz != "00")
                if (name[0] == '0' && name[1] == '0') return false;

                return true;
            }

            // 3. 명시적 키워드 "0301", "0304" 등 포함되지만 zz="00"이 아닌 경우
            if (name.Contains("0301") || name.Contains("0304") || name.Contains("0302") || name.Contains("0305"))
            {
                if (!name.Contains("0003")) return true;
            }

            return false;
        }
    }
}
```
