using System;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// 결과 화면(PnlVictory) 우측 상단에 '에이징 커브 진단서' 카드를 렌더링합니다.
    /// </summary>
    public static class AgingCurveOverlay
    {
        private static Texture2D whiteTex;
        private static float cachedScale = -1f;
        private static bool loggedDrawError;

        private static GUIStyle titleStyle;
        private static GUIStyle ageStyle;
        private static GUIStyle diagnosisStyle;
        private static GUIStyle metricLabelStyle;
        private static GUIStyle metricValueStyle;
        private static GUIStyle bodyStyle;
        private static GUIStyle noteStyle;
        private static GUIStyle hintLeftStyle;
        private static GUIStyle hintRightStyle;
        private static GUIStyle buttonStyle;

        public static void ResetStyleCache()
        {
            cachedScale = -1f;
            loggedDrawError = false;
            titleStyle = null;
            ageStyle = null;
            diagnosisStyle = null;
            metricLabelStyle = null;
            metricValueStyle = null;
            bodyStyle = null;
            noteStyle = null;
            hintLeftStyle = null;
            hintRightStyle = null;
            buttonStyle = null;
        }

        public static void DrawResultCard()
        {
            AgingCurveDisplayData data = AgingCurveSession.CurrentDisplay;
            if (data == null || !AgingCurveSession.IsCardVisible) return;

            Color prevColor = GUI.color;
            try
            {
                if (whiteTex == null) whiteTex = Texture2D.whiteTexture;

                float scale = Mathf.Clamp(Screen.height / 1080f, 0.72f, 1.75f);
                EnsureStyles(scale);

                float margin = 20f * scale;
                float cardW = Math.Min(Math.Max(360f, 420f * scale), Screen.width - (margin * 2f));
                float x = Screen.width - cardW - margin;
                float y = margin;

                if (AgingCurveSession.IsCardCollapsed)
                {
                    DrawCollapsedCard(x, y, cardW, scale, data);
                    return;
                }

                DrawExpandedCard(x, y, cardW, scale, data);
            }
            catch (Exception ex)
            {
                if (!loggedDrawError)
                {
                    loggedDrawError = true;
                    ModLogger.Error($"[AgingCurve] OnGUI 카드 그리기 예외 (이후 생략): {ex.Message}");
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        private static void DrawCollapsedCard(float x, float y, float cardW, float scale, AgingCurveDisplayData data)
        {
            float pad = 12f * scale;
            float headerH = Math.Max(36f * scale, titleStyle.fontSize + 18f);
            float accentH = 3f * scale;
            float btnW = Math.Max(54f, 60f * scale);
            float closeW = Math.Max(26f, 28f * scale);
            float btnH = Math.Max(22f, buttonStyle.fontSize + 10f);
            float btnY = y + accentH + ((headerH - btnH) * 0.5f);

            DrawRect(new Rect(x, y, cardW, accentH + headerH), new Color(0.08f, 0.09f, 0.13f, 0.88f));
            DrawRect(new Rect(x, y, cardW, accentH), data.AccentColor);

            float textW = cardW - (pad * 2f) - btnW - closeW - (12f * scale);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + pad, y + accentH, textW, headerH), data.CollapsedSummaryText, titleStyle);

            if (DrawHeaderButton(new Rect(x + cardW - pad - closeW - btnW - (6f * scale), btnY, btnW, btnH), "펼치기"))
            {
                AgingCurveSession.ToggleCollapsed();
            }
            if (DrawHeaderButton(new Rect(x + cardW - pad - closeW, btnY, closeW, btnH), "×"))
            {
                AgingCurveSession.DismissCard();
            }
        }

        private static void DrawExpandedCard(float x, float y, float cardW, float scale, AgingCurveDisplayData data)
        {
            float pad = 14f * scale;
            float innerW = cardW - (pad * 2f);
            float accentH = 4f * scale;

            float headerH = Math.Max(26f * scale, titleStyle.fontSize + 12f);
            float ageH = Math.Max(28f * scale, ageStyle.fontSize + 10f);
            float diagH = Math.Max(22f * scale, diagnosisStyle.fontSize + 8f);

            float metricTextH = Math.Max(18f * scale, metricLabelStyle.fontSize + 8f);
            float barGap = Math.Max(3f, 3f * scale);
            float barH = Math.Max(5f, 6f * scale);
            float metricRowGap = Math.Max(7f, 8f * scale);
            float metricRowH = metricTextH + barGap + barH + metricRowGap;

            float distH = Math.Max(20f * scale, bodyStyle.fontSize + 8f);
            float noteH = Math.Max(44f * scale, (noteStyle.fontSize * 3.2f) + 12f);
            float footerH = Math.Max(18f * scale, hintLeftStyle.fontSize + 8f);
            float gap = Math.Max(6f, 6f * scale);

            float totalH = accentH + pad
                + headerH + gap
                + ageH + (2f * scale)
                + diagH + gap + (6f * scale)
                + (metricRowH * 4f) + (4f * scale)
                + distH + (5f * scale)
                + noteH + (5f * scale)
                + footerH + pad;

            // 바깥 카드 배경 + 얇은 테두리 + 상단 등급 컬러 바
            DrawRect(new Rect(x, y, cardW, totalH), new Color(0.07f, 0.08f, 0.12f, 0.90f));
            DrawRect(new Rect(x, y, cardW, accentH), data.AccentColor);
            DrawRect(new Rect(x, y + totalH - 1f, cardW, 1f), new Color(1f, 1f, 1f, 0.14f));

            float cy = y + accentH + pad;
            float btnW = Math.Max(46f, 50f * scale);
            float closeW = Math.Max(26f, 28f * scale);
            float btnH = Math.Max(22f, buttonStyle.fontSize + 10f);
            float btnY = cy + ((headerH - btnH) * 0.5f);

            // 헤더 + 접기/닫기 버튼
            GUI.color = new Color(0.86f, 0.90f, 0.97f, 1f);
            GUI.Label(new Rect(x + pad, cy, innerW - btnW - closeW - (12f * scale), headerH), "[진단서] 리듬게임 에이징 커브", titleStyle);

            if (DrawHeaderButton(new Rect(x + cardW - pad - closeW - btnW - (6f * scale), btnY, btnW, btnH), "접기"))
            {
                AgingCurveSession.ToggleCollapsed();
            }
            if (DrawHeaderButton(new Rect(x + cardW - pad - closeW, btnY, closeW, btnH), "×"))
            {
                AgingCurveSession.DismissCard();
            }
            cy += headerH + gap;

            // 핵심 요약: 피지컬 나이 + 진단명
            GUI.color = data.AccentColor;
            GUI.Label(new Rect(x + pad, cy, innerW, ageH), data.AgeHeaderText, ageStyle);
            cy += ageH + (2f * scale);

            GUI.color = Color.white;
            GUI.Label(new Rect(x + pad, cy, innerW, diagH), data.DiagnosisTitleText, diagnosisStyle);
            cy += diagH + gap;

            DrawRect(new Rect(x + pad, cy, innerW, 1f), new Color(1f, 1f, 1f, 0.12f));
            cy += 6f * scale;

            // 4대 지표 프로그레스 바
            AgingCurveReport r = data.Report;
            DrawMetricRow(x + pad, cy, innerW, metricTextH, barGap, barH, "반응속도", data.ReactionValueText, r.ReactionScore, new Color(0.32f, 0.78f, 1.0f, 1f));
            cy += metricRowH;
            DrawMetricRow(x + pad, cy, innerW, metricTextH, barGap, barH, "정밀도", data.PrecisionValueText, r.PrecisionScore, new Color(0.38f, 0.90f, 0.56f, 1f));
            cy += metricRowH;
            DrawMetricRow(x + pad, cy, innerW, metricTextH, barGap, barH, "후반지구력", data.StaminaValueText, r.StaminaScore, new Color(0.98f, 0.78f, 0.28f, 1f));
            cy += metricRowH;
            DrawMetricRow(x + pad, cy, innerW, metricTextH, barGap, barH, data.BurstMetricLabel, data.BurstValueText, r.BurstScore, new Color(0.95f, 0.48f, 0.72f, 1f));
            cy += metricRowH + (4f * scale);

            // 타격 분포 요약 + 소견
            GUI.color = new Color(0.78f, 0.83f, 0.90f, 1f);
            GUI.Label(new Rect(x + pad, cy, innerW, distH), data.DistributionText, bodyStyle);
            cy += distH + (5f * scale);

            DrawRect(new Rect(x + pad, cy, innerW, noteH), new Color(1f, 1f, 1f, 0.05f));
            GUI.color = new Color(0.96f, 0.96f, 0.98f, 1f);
            GUI.Label(new Rect(x + pad + (6f * scale), cy + (4f * scale), innerW - (12f * scale), noteH - (8f * scale)), data.DoctorNoteText, noteStyle);
            cy += noteH + (5f * scale);

            // 하단 안내
            GUI.color = new Color(0.62f, 0.67f, 0.75f, 1f);
            GUI.Label(new Rect(x + pad, cy, innerW * 0.6f, footerH), "결과 화면 [접기]/[×]", hintLeftStyle);
            GUI.Label(new Rect(x + pad + (innerW * 0.6f), cy, innerW * 0.4f, footerH), "※ 재미용 진단", hintRightStyle);
        }

        private static void DrawMetricRow(
            float x,
            float y,
            float width,
            float textH,
            float barGap,
            float barH,
            string label,
            string valueText,
            int score,
            Color barColor)
        {
            GUI.color = new Color(0.86f, 0.89f, 0.95f, 1f);
            GUI.Label(new Rect(x, y, width * 0.40f, textH), label, metricLabelStyle);

            GUI.color = new Color(0.96f, 0.97f, 1.0f, 1f);
            GUI.Label(new Rect(x + (width * 0.34f), y, width * 0.66f, textH), valueText, metricValueStyle);

            float barY = y + textH + barGap;
            DrawRect(new Rect(x, barY, width, barH), new Color(1f, 1f, 1f, 0.12f));

            float fillRatio = Mathf.Clamp01(score / 100f);
            if (fillRatio > 0f)
            {
                DrawRect(new Rect(x, barY, width * fillRatio, barH), barColor);
            }
        }

        private static bool DrawHeaderButton(Rect rect, string text)
        {
            DrawRect(rect, new Color(1f, 1f, 1f, 0.14f));
            GUI.color = Color.white;
            return GUI.Button(rect, text, buttonStyle);
        }

        private static void DrawRect(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, whiteTex);
        }

        private static void EnsureStyles(float scale)
        {
            if (titleStyle != null && Math.Abs(cachedScale - scale) < 0.01f) return;

            cachedScale = scale;

            titleStyle = CreateStyle(Math.Max(12, Mathf.RoundToInt(13f * scale)), FontStyle.Bold, TextAnchor.MiddleLeft);
            ageStyle = CreateStyle(Math.Max(16, Mathf.RoundToInt(19f * scale)), FontStyle.Bold, TextAnchor.MiddleLeft);
            diagnosisStyle = CreateStyle(Math.Max(12, Mathf.RoundToInt(14f * scale)), FontStyle.Bold, TextAnchor.MiddleLeft);
            metricLabelStyle = CreateStyle(Math.Max(11, Mathf.RoundToInt(12f * scale)), FontStyle.Bold, TextAnchor.MiddleLeft);
            metricValueStyle = CreateStyle(Math.Max(11, Mathf.RoundToInt(12f * scale)), FontStyle.Normal, TextAnchor.MiddleRight);
            bodyStyle = CreateStyle(Math.Max(11, Mathf.RoundToInt(12f * scale)), FontStyle.Normal, TextAnchor.MiddleLeft);
            noteStyle = CreateStyle(Math.Max(11, Mathf.RoundToInt(12f * scale)), FontStyle.Normal, TextAnchor.UpperLeft, wordWrap: true);
            hintLeftStyle = CreateStyle(Math.Max(10, Mathf.RoundToInt(11f * scale)), FontStyle.Normal, TextAnchor.MiddleLeft);
            hintRightStyle = CreateStyle(Math.Max(10, Mathf.RoundToInt(11f * scale)), FontStyle.Normal, TextAnchor.MiddleRight);

            buttonStyle = CreateStyle(Math.Max(11, Mathf.RoundToInt(11f * scale)), FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private static GUIStyle CreateStyle(int fontSize, FontStyle fontStyle, TextAnchor alignment, bool wordWrap = false)
        {
            var style = new GUIStyle(GUI.skin.label);
            style.fontSize = fontSize;
            style.fontStyle = fontStyle;
            style.alignment = alignment;
            style.wordWrap = wordWrap;
            style.clipping = wordWrap ? TextClipping.Clip : TextClipping.Overflow;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            style.normal.textColor = Color.white;
            return style;
        }
    }
}
