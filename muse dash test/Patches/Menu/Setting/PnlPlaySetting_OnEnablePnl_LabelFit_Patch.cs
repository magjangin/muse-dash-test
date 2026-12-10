using System;
using System.Collections.Generic;
using HarmonyLib;
using Il2CppAssets.Scripts.UI.PnlOptions;
using UnityEngine;
using UnityEngine.UI;

namespace muse_dash_test
{
    /// <summary>
    /// 플레이 설정 화면 왼쪽의 구역 라벨("일반 설정"/"고급 설정")이 화면 밖으로 잘리는 바닐라 레이아웃 문제를 고칩니다.
    /// <para>
    /// 게임은 <c>AreaNormalSetting</c>/<c>AreaAdvancedSetting</c>을 패널(=캔버스 전체)보다 왼쪽으로 90 튀어나오게 두고,
    /// 라벨은 그 왼쪽 끝 기준 7~222 구간에 오른쪽 정렬로 그립니다. 16:9에서는 라벨 앞 83이 화면 밖이라
    /// 영어 "General"처럼 짧은 문자열은 보이지만 한글 "일반 설정"은 앞 글자가 잘립니다(2026-12-10 실측, 6.7.0).
    /// </para>
    /// <para>
    /// 라벨 왼쪽 끝을 화면 안(여백 <see cref="EdgeMargin"/>)으로, 오른쪽 끝을 설정 줄 배경 바로 앞까지 넓히고
    /// best fit 최소 크기를 낮춰 길이에 맞게 줄어들게 합니다. 좌표는 모두 구역(Area) 로컬 기준이라 패널 등장 애니메이션 중에도 같습니다.
    /// 원래 값을 저장해 두고 매번 원래 값에서 다시 계산하므로 창 비율이 바뀌어도 누적되지 않습니다.
    /// </para>
    /// </summary>
    [HarmonyPatch(typeof(PnlPlaySetting), nameof(PnlPlaySetting.OnEnablePnl), new Type[0])]
    public static class PnlPlaySetting_OnEnablePnl_LabelFit_Patch
    {
        private const float EdgeMargin = 10f;
        private const float RowGap = 14f;
        private const int MinFontSize = 24;

        private static readonly (string Area, string Label)[] s_Labels =
        {
            ("AreaNormalSetting", "TxtNormal"),
            ("AreaAdvancedSetting", "TxtAdvanced"),
        };

        // 라벨 RectTransform 포인터 → 원래 offsetMin.x / offsetMax.x
        private static readonly Dictionary<IntPtr, (float Left, float Right)> s_Originals =
            new Dictionary<IntPtr, (float Left, float Right)>();

        public static void Postfix(PnlPlaySetting __instance)
        {
            try
            {
                if (__instance == null) return;
                var panel = __instance.transform;
                foreach (var (areaName, labelName) in s_Labels)
                    FitLabel(panel, areaName, labelName);
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PlaySettingLabelFit", "[PlaySettingLabelFit] 라벨 위치 보정 실패", ex);
            }
        }

        private static void FitLabel(Transform panel, string areaName, string labelName)
        {
            var panelRect = panel.TryCast<RectTransform>();
            var area = panel.Find(areaName)?.TryCast<RectTransform>();
            var label = area?.Find(labelName)?.TryCast<RectTransform>();
            if (panelRect == null || area == null || label == null) return;

            // 가정: 패널은 캔버스 전체로 늘어나 있고, 구역은 패널 왼쪽 끝에, 라벨은 구역 왼쪽 끝에 앵커됨.
            // 다른 구조면(게임 업데이트 등) 건드리지 않음.
            if (panelRect.anchorMin.x != 0f || panelRect.anchorMax.x != 1f || panelRect.offsetMin.x != 0f) return;
            if (area.anchorMin.x != 0f || label.anchorMin.x != 0f || label.anchorMax.x != 0f) return;

            var key = label.Pointer;
            if (!s_Originals.TryGetValue(key, out var original))
            {
                original = (label.offsetMin.x, label.offsetMax.x);
                s_Originals[key] = original;
            }

            // 화면 왼쪽 끝(=패널 왼쪽 끝)을 구역 왼쪽 끝 기준 오프셋으로
            float visibleLeft = -area.offsetMin.x;
            float targetLeft = visibleLeft + EdgeMargin;
            if (original.Left >= targetLeft) return; // 이미 화면 안(넓은 화면 등)

            float targetRight = original.Right;
            if (TryGetRowLeft(area, out float rowLeft) && rowLeft - RowGap > targetRight)
                targetRight = rowLeft - RowGap;
            if (targetRight - targetLeft < 60f) return; // 공간이 너무 좁으면 원래대로 둠

            label.offsetMin = new Vector2(targetLeft, label.offsetMin.y);
            label.offsetMax = new Vector2(targetRight, label.offsetMax.y);

            var text = label.GetComponent<Text>();
            if (text != null && text.resizeTextForBestFit && text.resizeTextMinSize > MinFontSize)
                text.resizeTextMinSize = MinFontSize;

            ModLogger.Verbose($"[PlaySettingLabelFit] {labelName}: x {original.Left:0.#}~{original.Right:0.#} → {targetLeft:0.#}~{targetRight:0.#}");
        }

        /// <summary>구역 안 첫 설정 줄 배경(<c>SettingElements/첫 자식/ImgBg</c>)의 왼쪽 끝을 구역 왼쪽 끝 기준 오프셋으로 구합니다.</summary>
        private static bool TryGetRowLeft(RectTransform area, out float rowLeft)
        {
            rowLeft = 0f;
            var elements = area.Find("SettingElements");
            if (elements == null || elements.childCount == 0) return false;
            var bg = elements.GetChild(0).Find("ImgBg")?.TryCast<RectTransform>();
            if (bg == null) return false;

            var corners = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3>(4);
            bg.GetWorldCorners(corners);
            float localX = area.InverseTransformPoint(corners[0]).x;
            rowLeft = localX - area.rect.xMin;
            return true;
        }
    }
}
