[한국어](../../docs/experiments/NOTE_COLOR_TINTING.md) · [English](../../docs-en/experiments/NOTE_COLOR_TINTING.md) · [日本語](../../docs-ja/experiments/NOTE_COLOR_TINTING.md) · [简体中文](NOTE_COLOR_TINTING.md)

> 本文档为韩语原版的翻译。

# 🎨 Muse Dash 音符色调（Tint）调制可行性与实测规范

> [!NOTE]
> 这是通过运行时诊断补丁（`NoteColorDiagnosticsPatch`）对 *Muse Dash* 局内战斗场景中的所有音符 Spine 骨骼、插槽 RGBA 以及动画时间轴进行实测分析后整理的色调调制技术规范。该诊断补丁以及随后编写的实验性 `GearNoteColorPatch` **均已从仓库中移除**（2026-08-12，`352c07b` · `cc36c14`）。以下数据为当时测得的结果，文末的 C# 代码也未包含在当前构建中，仅供参考。

---

## 1. 🔍 实测验证结果（Executive Summary）

1. **证实 `ColorTimeline` 不存在（最关键的发现）**：
   * 除幽灵音符（`Type 4`、`xx=17`）外，**所有普通小型/大型/沙袋/连打音符的动画（`in_up_26`、`in_down_26`、`in_nor_38`、`out_p`、`hurt_1` 等）中，没有任何 1 条会强制覆写颜色/透明度的 `ColorTimeline`。**
   * **意义**：只需在 C# 代码中修改一次 Spine `Slot.R, G, B, A`（或 `Slot.SetColor`），就不会被动画帧覆写，从而**完美实现 100% 持续性的实时色调（Tint）调制**。

2. **原装插槽着色状态**：
   * 所有音符插槽的初始 RGBA 值均以 `(1.00, 1.00, 1.00, 1.00)`（Pure White）状态传入。
   * Spine 的正片叠底着色（Multiply Tint）公式可 100% 干净正投影。

---

## 2. 📐 正片叠底着色（Multiply Tint）基本原理与局限

Spine 渲染管线的最终像素颜色遵循以下运算：

$$\text{FinalColor}_{RGB} = \text{TexturePixel}_{RGB} \times \text{SlotColor}_{RGB} \times \text{TimelineColor}_{RGB}$$

### ⚠️ 物理约束（Physical Constraints）
1. **通道上限约束**：由于是乘法运算，**无法超过原贴图像素的 RGB 通道数值，也无法救回数值为 0 的通道。**
2. **无法增加发光/亮度**：因为原插槽颜色就是 `1.0` 纯白，施加着色后只会让颜色变暗或偏向特定通道，无法比原版更亮（发光）或漂白成白色。
3. **通道抑制效应**：若原像素的某通道（如 Green）低于 20%，即使把着色色值的 Green 拉满到 `1.0`，实际投影出的 Green 也无法超过 20%。

---

## 3. 📊 各音符类型的着色调制矩阵（Tint Matrix）

| 音符类型 | UID / Type | 原始 Base 颜色 | 着色自由度 | 可调制的代表颜色 | 不可调制的颜色 |
| :--- | :--- | :--- | :---: | :--- | :--- |
| **齿轮（Gear）** | `xx=09` / Type 2 | 灰度（`#A0A0A0`） | **⭐ 最高（100%）** | **红、绿、蓝、黄、紫、薄荷等全色系** | 比白色更亮的发光 |
| **沙袋（Sandbag）** | `xx=04` / Type 8 | 橙/黄（`#FFE040`） | **高（80%）** | **黄、橙、红、黄绿、琥珀** | 蓝、靛蓝、紫 |
| **音符（Score Note）** | `xx=03` / Type 7 | 亮黄（`#FFF060`） | **高（80%）** | **黄、橙、黄绿、绿、玫红** | 蓝、靛蓝 |
| **幽灵（Ghost）** | `xx=17` / Type 4 | 品红/紫（`#FF3EB9`） | **中（50%）** | **红、品红、紫、靛蓝** | 绿、黄、白、浅粉彩 |
| **普通小型/大型** | `xx=01,04..` / Type 1 | 粉 / 蓝（按怪物区分） | **中（50%）** | 粉色基底：红/紫<br>蓝色基底：蓝/薄荷 | 粉底无法出绿/黄<br>蓝底无法出红/橙 |
| **红心（Heart）** | `xx=02` / Type 6 | 亮粉（`#FF4080`） | **中（50%）** | **红、品红、紫** | 绿、黄、青 |
| **长按（Hold）** | `xx=02..` / Type 3 | 粉/蓝长条 | **中低（40%）** | 粉色基底：红/紫 | 绿、黄（各部位颜色割裂） |

---

## 🔍 分音符种类的精细技术分析

### 1. 齿轮音符（`Type 2`，`xx=09`）— **着色调制最强**
* **实测结构**：15 个插槽全部为原装 RGBA `(1,1,1,1)`。
* **原理**：贴图像素由无彩色的灰度（`R≒G≒B≒75%`）构成，3 个通道的余量均衡。
* **结果**：**红、绿、蓝、黄、紫、薄荷等所有原色都能 100% 原样投影**，是最理想的着色目标。

### 2. 沙袋 / 连打音符（`Type 8`，`xx=04`）与音符（`Type 7`，`xx=03`）
* **实测结构**：`R`（100%）与 `G`（85%）通道非常高。
* **结果**：在 **黄 ↔ 橙 ↔ 红 ↔ 黄绿 ↔ 绿** 范围内支持完美的色调变化。（由于 `B` 通道较低，应用靛蓝/紫色时会发暗发灰。）

### 3. 幽灵音符（`Type 4`，`xx=17`）
* **实测结构**：`in_nor_44` 动画内部**存在 8 条 `ColorTimeline`**（内置透明度淡入淡出）。（与 [GHOST_NOTE_ALPHA_HOLD.md](./GHOST_NOTE_ALPHA_HOLD.md) 中的实测为同一动画。本文档早期曾误写为 `in_nor_38`。）
* **原理**：`R`（100%）、`B`（73%）、`G`（24%）。
* **结果**：支持 **红 ↔ 品红 ↔ 紫 ↔ 靛蓝**。由于 `G` 通道上限仅为 24%，绿色/黄色幽灵无法通过着色实现（身体会变暗成浑浊的黑紫色）。
* **特别事项**：需与动画 `ColorTimeline` 透明度关键帧覆写逻辑（[`GHOST_NOTE_ALPHA_HOLD.md`](./GHOST_NOTE_ALPHA_HOLD.md)）配合使用。

### 4. 长按音符（`Type 3`）
* **注意事项**：Head（头部）、Body（身体条带）、Tail（尾部）区域彼此分离，必须同时对 3 个区域注入相同的着色 RGB，才不会产生色差割裂感。

---

## 🛠️ 自定义方案选择指南

| 区分 | Spine 着色（基于 C# 代码） | CustomSkinInjector（资源贴图替换） |
| :--- | :--- | :--- |
| **实现方式** | 操作 `Slot.R, G, B` 数值 | 替换 PNG/Atlas 资源 |
| **内存 / 加载** | ⚡ 0ms（实时代码操作） | 需要加载资源 |
| **颜色自由度** | ⚠️ 受限于原 RGB 上限 | 🎨 100% 完全自由（绿幽灵、纯白、夜光等） |
| **推荐场景** | 齿轮（全色）、沙袋、紫色系幽灵 | 绿/黄幽灵音符、纯白/粉彩色音符 |

---

## 💻 4 层全身着色覆写 C# 参考源码

这段代码是曾在实验补丁中验证过的 **4 层全身着色覆写（Spine Slot + SlotData + Attachments + Unity Renderers）及 `zz03yy`（且 `zz != 00`）精确条件过滤参考逻辑**。实验补丁已删除，因此**当前仓库中并无此代码，也未在当前构建中重新编译验证**，仅作起点参考。

> [!WARNING]
> 直接恢复使用前请先确认以下事项：
> * **会修改共享数据。** `slot.data`（SlotData）与附件（`RegionAttachment`/`MeshAttachment`）的颜色会影响使用同一骨骼的**所有音符乃至后续曲目**。就像幽灵透明度固定那样（[GHOST_NOTE_ALPHA_HOLD.md](./GHOST_NOTE_ALPHA_HOLD.md) §4），在关闭该功能的曲目中**必须记住原颜色并还原**。下方代码未做还原。
> * 读取 `MeshRenderer.material` 会让 Unity 创建材质副本。每个音符都调用会持续累积副本，请考虑 `sharedMaterial` 或 `MaterialPropertyBlock`。
> * `PlayByKey` 是每个音符都会调用的热路径。组件查找（`GetComponentsInChildren`）请做缓存或按骨骼只执行一次。
> * 请按本 Mod 规范改经 `FeatureGuard` 和 `ModLogger`，并遵守 IL2CPP 值类型回写（write-back）契约（[CHECKLIST.md](../guides/CHECKLIST.md)）。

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
