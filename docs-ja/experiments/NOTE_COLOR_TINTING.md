[한국어](../../docs/experiments/NOTE_COLOR_TINTING.md) · [English](../../docs-en/experiments/NOTE_COLOR_TINTING.md) · [日本語](NOTE_COLOR_TINTING.md) · [简体中文](../../docs-zh-CN/experiments/NOTE_COLOR_TINTING.md)

> このドキュメントは韓国語版の翻訳です。

# 🎨 Muse Dash ノーツ色調（Tint）変調の可能性および実測仕様書

> [!NOTE]
> ランタイム診断パッチ（`NoteColorDiagnosticsPatch`）を通じて *Muse Dash* インゲームバトルシーンのすべてのノーツ Spine スケルトン、スロット RGBA およびアニメーションタイムラインを実測分析した色調変調技術仕様書です。その診断パッチと続いて作成した試験用 `GearNoteColorPatch` は**両方ともリポジトリから削除されました**（2026-08-12、`352c07b`・`cc36c14`）。以下の数値はその際に計測した結果であり、ドキュメント末尾の C# コードも現行ビルドには含まれていない参考用です。

---

## 1. 🔍 実測検証結果（Executive Summary）

1. **`ColorTimeline` 不在の立証（最も決定的な発見）**：
   * ゴーストノーツ（`Type 4`、`xx=17`）を除く**すべての一般小型・大型・サンドバッグ・連打ノーツのアニメーション（`in_up_26`、`in_down_26`、`in_nor_38`、`out_p`、`hurt_1` 等）には、色／アルファを強制上書きする `ColorTimeline` が1つも存在しません。**
   * **意味**：C# コードで Spine `Slot.R, G, B, A`（または `Slot.SetColor`）を1回だけ変更してあげれば、アニメーションフレームによって上書きされることなく**100% 持続的なリアルタイム色調（Tint）変調が完璧に適用**されます。

2. **純正スロットティント状態**：
   * すべてのノーツスロットの初期 RGBA 値は `(1.00, 1.00, 1.00, 1.00)`（Pure White）状態で入ります。
   * Spine の乗算ティント（Multiply Tint）公式が 100% 綺麗に正投影されます。

---

## 2. 📐 乗算ティント（Multiply Tint）の基本原理と限界

Spine レンダリングパイプラインの最終ピクセル色は次の演算に従います：

$$\text{FinalColor}_{RGB} = \text{TexturePixel}_{RGB} \times \text{SlotColor}_{RGB} \times \text{TimelineColor}_{RGB}$$

### ⚠️ 物理的制約事項（Physical Constraints）
1. **チャンネル上限の制約**：乗算演算であるため、**元テクスチャピクセルの RGB チャンネル値を超えたり、0 であるチャンネルを蘇らせたりすることはできません。**
2. **発光・明度増加不可**：元のスロット色が `1.0` 純白であるため、ティントを掛けると色が暗くなったり特定チャンネルへ寄ったりするだけで、元より明るくする（発光）ことや白く飛ばすことはできません。
3. **チャンネル抑制演算**：元ピクセルの特定チャンネル（例：Green）が 20% 以下であれば、ティント側で Green をいくら `1.0` にしても実際に投影される Green は 20% を超えられません。

---

## 3. 📊 ノーツタイプ別ティント変調マトリクス（Tint Matrix）

| ノーツタイプ | UID / Type | 元 Base 色 | ティント自由度 | 変調可能な代表色 | 変調不可能な色 |
| :--- | :--- | :--- | :---: | :--- | :--- |
| **歯車（Gear）** | `xx=09` / Type 2 | グレースケール（`#A0A0A0`） | **⭐ 最上（100%）** | **赤・緑・青・黄・紫・ミント等全色** | 白より明るい発光 |
| **サンドバッグ（Sandbag）** | `xx=04` / Type 8 | 橙/黄（`#FFE040`） | **高（80%）** | **黄・橙・赤・黄緑・アンバー** | 青・紺・紫 |
| **音符（Score Note）** | `xx=03` / Type 7 | 明るい黄（`#FFF060`） | **高（80%）** | **黄・橙・黄緑・緑・ホットピンク** | 青・紺 |
| **ゴースト（Ghost）** | `xx=17` / Type 4 | マゼンタ/紫（`#FF3EB9`） | **中（50%）** | **赤・マゼンタ・紫・紺** | 緑・黄・白・パステル |
| **一般小型/大型** | `xx=01,04..` / Type 1 | ピンク / 青（モンスター別） | **中（50%）** | ピンク系：赤/紫<br>ブルー系：青/ミント | ピンクから緑/黄<br>ブルーから赤/橙 |
| **ハート（Heart）** | `xx=02` / Type 6 | ホットピンク（`#FF4080`） | **中（50%）** | **赤・マゼンタ・紫** | 緑・黄・シアン |
| **ロングノーツ（Hold）** | `xx=02..` / Type 3 | ピンク/青帯 | **中低（40%）** | ピンク系：赤/紫 | 緑・黄（部位ごとの色違和感） |

---

## 🔍 ノーツ種別の精密技術分析

### 1. 歯車 / ギアノーツ（`Type 2`、`xx=09`）— **ティント変調最強**
* **実測構造**：スロット 15個すべて純正 RGBA `(1,1,1,1)`。
* **原理**：テクスチャピクセルが無彩色のグレースケール（R≒G≒B≒75%）で構成されており、3チャンネルの余裕値が均等。
* **結果**：**赤・緑・青・黄・紫・ミントなどすべての原色が 100% 原形のまま投影**される最高のティント対象。

### 2. サンドバッグ / 連打ノーツ（`Type 8`、`xx=04`）& 音符（`Type 7`、`xx=03`）
* **実測構造**：R（100%）と G（85%）チャンネルが非常に高い。
* **結果**：**黄 ↔ 橙 ↔ 赤 ↔ 黄緑 ↔ 緑** の範囲内で完璧な色調変化をサポート。（B チャンネルが低いため紺・紫適用時は暗く沈む）。

### 3. ゴーストノーツ（`Type 4`、`xx=17`）
* **実測構造**：`in_nor_44` アニメーション内に **8個の `ColorTimeline` が存在**（透明度フェード内蔵）。（[GHOST_NOTE_ALPHA_HOLD.md](./GHOST_NOTE_ALPHA_HOLD.md) の実測と同じアニメーションです。このドキュメント初期には `in_nor_38` と書かれていましたが誤った名前でした。）
* **原理**：R（100%）、B（73%）、G（24%）。
* **結果**：**赤 ↔ マゼンタ ↔ 紫 ↔ 紺** をサポート。G チャンネル上限が 24% のため、緑・黄色のゴーストはティントでは不可（胴体がくすんだ黒紫に沈む）。
* **特記事項**：アニメーション `ColorTimeline` アルファキー上書きロジック（[`GHOST_NOTE_ALPHA_HOLD.md`](./GHOST_NOTE_ALPHA_HOLD.md)）との併用が必要。

### 4. ロングノーツ（`Type 3`）
* **注意事項**：Head（頭）、Body（胴体帯）、Tail（尾）領域が分離されているため、3領域へ同一のティント RGB を同時に注入しないと違和感が生じます。

---

## 🛠️ カスタム方式の選択ガイド

| 区分 | Spine ティント（C# コードベース） | CustomSkinInjector（アセットテクスチャ差し替え） |
| :--- | :--- | :--- |
| **実装方式** | `Slot.R, G, B` 数値操作 | PNG/Atlas アセット置換 |
| **メモリ / ロード** | ⚡ 0ms（リアルタイムコード操作） | アセットロードが必要 |
| **色の自由度** | ⚠️ 元 RGB 上限内の制限 | 🎨 100% 完全自由（緑ゴースト、白、夜光など） |
| **推奨ケース** | 歯車（全色）、サンドバッグ、紫系ゴースト | 緑/黄ゴーストノーツ、完全白/パステルノーツ |

---

## 💻 4層全身ティント上書き C# リファレンスソースコード

このコードは試験パッチで検証していた **4層全身ティント上書き（Spine Slot + SlotData + Attachments + Unity Renderers）および `zz03yy`（ただし `zz != 00`）ピンポイント条件フィルタリング参照ロジック**です。試験パッチは削除されたため**現在のリポジトリにはこのコードは無く、現行ビルドで再コンパイル確認したコードでもありません。** 出発点としてのみ使用してください。

> [!WARNING]
> そのまま復活させる前に以下を先に確認してください。
> * **共有データを書き換えます。** `slot.data`（SlotData）とアタッチメント（`RegionAttachment`/`MeshAttachment`）の色は、同じスケルトンを使う**すべてのノーツと以降の曲まで**影響します。ゴーストアルファ固定がそうであったように（[GHOST_NOTE_ALPHA_HOLD.md](./GHOST_NOTE_ALPHA_HOLD.md) §4）、無効にする曲では**元の色を記憶しておいて戻す必要**があります。下のコードは元に戻しません。
> * `MeshRenderer.material` を読むと Unity がマテリアルのコピーを生成します。ノーツごとに呼ぶとコピーが溜まり続けるため `sharedMaterial` や `MaterialPropertyBlock` を検討してください。
> * `PlayByKey` はノーツごとに呼ばれるホットパスです。コンポーネント検索（`GetComponentsInChildren`）はキャッシュするかスケルトン単位で1回だけ行ってください。
> * この Mod の規則どおり `FeatureGuard` と `ModLogger` を通すよう直し、IL2CPP 値型の書き戻し（write-back）契約を守ってください（[CHECKLIST.md](../guides/CHECKLIST.md)）。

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
