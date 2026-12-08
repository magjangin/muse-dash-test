using System;
using System.Text;
using Il2Cpp;
using UnityEngine;
using UnityEngine.UI;

namespace muse_dash_test
{
    /// <summary>
    /// 결과 화면 곡 제목 진단(관찰 전용). 결과 화면이 뜨고 잠시 뒤, 활성화된 곡 제목 컴포넌트
    /// (<c>SetSelectedMusicNameTxt</c> + <c>LongSongNameController</c>)의 실제 상태를 한 줄로 남깁니다.
    /// 제목이 '비어 있는지'와 '값은 있는데 안 보이는지(알파·마스크·위치·폰트)'를 가리기 위한 것입니다.
    /// </summary>
    internal static class ResultTitleProbe
    {
        private const float DelaySeconds = 2.5f;
        private static float s_ArmedAt = -1f;

        /// <summary>결과 화면 진입(<c>PnlVictory.OnVictory</c> Postfix)에서 호출합니다.</summary>
        public static void Arm()
        {
            // Verbose가 꺼져 있으면 무장하지 않아 FindObjectsOfType 비용도 들지 않습니다.
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
            s_ArmedAt = Time.realtimeSinceStartup;
        }

        /// <summary>매 프레임 호출합니다. 무장된 뒤 지연 시간이 지나면 한 번만 기록합니다.</summary>
        public static void Update()
        {
            if (s_ArmedAt < 0f) return;
            if (Time.realtimeSinceStartup - s_ArmedAt < DelaySeconds) return;
            s_ArmedAt = -1f;
            Dump();
        }

        private static void Dump()
        {
            var comps = UnityEngine.Object.FindObjectsOfType<SetSelectedMusicNameTxt>();
            int count = comps == null ? 0 : comps.Length;
            if (count == 0)
            {
                ModLogger.Verbose("[ResultTitleProbe] 결과 화면에 활성화된 곡 제목 컴포넌트가 없습니다.");
                return;
            }

            for (int i = 0; i < count; i++)
            {
                var c = comps[i];
                if (c == null || !c.isMusicName) continue;
                var sb = new StringBuilder();
                sb.Append("[ResultTitleProbe] ").Append(PathOf(c.transform));
                sb.Append(" | txt=").Append(DescribeText(c.txt));
                var lc = c.m_LongCtrl;
                if (lc != null)
                {
                    sb.Append(" | long(on=").Append(lc.isActiveAndEnabled)
                      .Append(", init=").Append(lc.m_Init)
                      .Append(", special=").Append(lc.m_IsSpecialFont)
                      .Append(", longAnim=").Append(lc.m_PlayLongAnim)
                      .Append(", mask=").Append(lc.m_ParentMask != null && lc.m_ParentMask.enabled)
                      .Append(", preW=").Append(lc.m_PreWidth.ToString("0"))
                      .Append(", bound=").Append(lc.m_LongBound)
                      .Append(") simple=").Append(DescribeText(lc.m_TxtSimpleName))
                      .Append(" backup=").Append(DescribeText(lc.m_TxtBackupName))
                      .Append(" mid=").Append(DescribeText(lc.m_MidSimpleName));
                }
                sb.Append(" | groupAlpha=").Append(ParentAlpha(c.transform).ToString("0.##"));
                ModLogger.Verbose(sb.ToString());
            }
        }

        private static string DescribeText(Text t)
        {
            if (t == null) return "null";
            string value = t.text ?? "(null)";
            if (value.Length > 40) value = value.Substring(0, 40) + "…";
            var rt = t.rectTransform;
            string pos = rt != null ? $"{rt.anchoredPosition.x:0},{rt.anchoredPosition.y:0} w={rt.rect.width:0}" : "?";
            string font = t.font != null ? t.font.name : "null";
            return $"'{value}'(on={t.isActiveAndEnabled}, en={t.enabled}, chain={ActiveChain(t.transform)}, a={t.color.a:0.##}, font={font}, pos={pos})";
        }

        // 자기부터 위로 3단계까지 activeSelf를 이름과 함께 나열합니다(어느 단계가 꺼졌는지 확인용).
        private static string ActiveChain(Transform t)
        {
            var sb = new StringBuilder();
            for (int i = 0; t != null && i < 4; i++, t = t.parent)
            {
                if (i > 0) sb.Append('<');
                sb.Append(t.name).Append(':').Append(t.gameObject.activeSelf ? '1' : '0');
            }
            return sb.ToString();
        }

        // 부모 CanvasGroup 알파를 곱해 실제 보이는 정도를 구합니다.
        private static float ParentAlpha(Transform t)
        {
            float alpha = 1f;
            while (t != null)
            {
                var cg = t.GetComponent<CanvasGroup>();
                if (cg != null) alpha *= cg.alpha;
                t = t.parent;
            }
            return alpha;
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            int depth = 0;
            for (var p = t.parent; p != null && depth < 4; p = p.parent, depth++)
            {
                path = p.name + "/" + path;
            }
            return path;
        }
    }
}
