using System;
using System.Reflection;
using Il2CppAssets.Scripts.UI.Panels;

namespace muse_dash_test
{
    /// <summary>
    /// pnlInstance의 멤버를 리플렉션으로 훑어 곡 정보(MusicInfo)를 추출하는 로직.
    /// </summary>
    public static partial class PnlMusicDiagnostics
    {
        private static MusicInfo ExtractMusicInfo(object pnlInstance, string resolvedUid = null)
        {
            var info = new MusicInfo();
            if (pnlInstance == null) return info;

            info.Title = ReadTitleMembers(pnlInstance);

            info.Artist = FirstNonEmpty(
                GetMemberText(pnlInstance, "artistNameTitle"),
                GetMemberText(pnlInstance, "artistText"),
                GetMemberText(pnlInstance, "artistName"));

            info.LevelDesigner = FirstNonEmpty(
                GetMemberText(pnlInstance, "levelDesignerName"),
                GetMemberText(pnlInstance, "levelDesignerText"),
                GetMemberText(pnlInstance, "designerName"),
                GetMemberText(pnlInstance, "designerText"),
                GetMemberText(pnlInstance, "chartDesignerName"),
                GetMemberText(pnlInstance, "stageDesignerName"));

            // 앞 후보가 값을 주면 뒤 후보는 찾지 않습니다. 인자로 나란히 넘기면 전부 먼저 평가되어,
            // 패널에서 클립을 찾았어도 씬 검색(GameObject.Find + 전체 AudioSource 검색)이 매번 돌았습니다.
            string sceneClipReason = null;
            info.Clip = FirstNonEmpty(FindAudioClipName(pnlInstance, out string clipReason));
            if (info.Clip == null)
            {
                info.Clip = FirstNonEmpty(FindSceneMusicAudioClipName(out sceneClipReason));
            }
            if (info.Clip == null)
            {
                info.Clip = FirstNonEmpty(
                    GetMemberText(pnlInstance, "musicClip"),
                    GetMemberText(pnlInstance, "demoMusic"),
                    GetMemberText(pnlInstance, "clipName"),
                    GetMemberText(pnlInstance, "audioClip"));
            }
            info.ClipReason = string.IsNullOrWhiteSpace(info.Clip) ? FirstNonEmpty(clipReason, sceneClipReason) : null;

            if (string.IsNullOrEmpty(info.Title) || string.IsNullOrEmpty(info.Artist) || string.IsNullOrEmpty(info.LevelDesigner) || string.IsNullOrEmpty(info.Clip))
                FillByNamedMembers(pnlInstance, info);

            if (string.IsNullOrWhiteSpace(info.LevelDesigner) || info.LevelDesigner == "레벨 디자이너" || IsUiObjectName(info.LevelDesigner))
            {
                string selectedUid = resolvedUid ?? ResolveCustomMusicUid(pnlInstance);
                if (!string.IsNullOrEmpty(selectedUid)
                    && HwaResourceManager.TryGetHwaPrimarySong(selectedUid, out _, out _, out string manifestLevelDesigner, out _, out _, out _, out _, out _)
                    && !string.IsNullOrWhiteSpace(manifestLevelDesigner))
                {
                    info.LevelDesigner = manifestLevelDesigner;
                }
                else
                {
                    var musicInfo = !string.IsNullOrEmpty(selectedUid)
                        ? Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusicTag?.GetMusicInfoFromAll(selectedUid)
                        : null;
                    if (musicInfo != null)
                    {
                        info.LevelDesigner = musicInfo.levelDesigner;
                    }
                    else
                    {
                        info.LevelDesigner = "(unknown)";
                    }
                }
            }

            return info;
        }

        /// <summary>
        /// 제목만 읽습니다. <see cref="ExtractMusicInfo"/>가 채우는 <c>Title</c>과 같은 값이지만
        /// 클립 탐색(씬 검색)이나 나머지 멤버 읽기는 하지 않습니다. Verbose가 꺼져 있을 때 씁니다.
        /// </summary>
        private static string ExtractTitle(object pnlInstance)
        {
            if (pnlInstance == null) return null;

            string title = ReadTitleMembers(pnlInstance);
            return string.IsNullOrEmpty(title) ? FindTitleByNamedMembers(pnlInstance) : title;
        }

        private static string ReadTitleMembers(object pnlInstance)
        {
            return FirstNonEmpty(
                GetMemberText(pnlInstance, "musicNameTitle"),
                GetMemberText(pnlInstance, "songNameTitle"),
                GetMemberText(pnlInstance, "titleText"),
                GetMemberText(pnlInstance, "musicTitle"));
        }

        /// <summary>
        /// <see cref="FillByNamedMembers"/>가 제목을 고르는 규칙만 떼어 낸 것입니다(프로퍼티 → 필드 순, 첫 후보).
        /// 이름이 제목 후보가 아닌 멤버는 값을 읽지 않습니다.
        /// </summary>
        private static string FindTitleByNamedMembers(object obj)
        {
            var t = obj.GetType();

            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;
                if (!IsTitleMemberName(p.Name)) continue;
                string text = SafeAccess.Get(() => ValueToUsefulText(p.GetValue(obj)), null);
                if (!string.IsNullOrWhiteSpace(text) && !IsUiObjectName(text)) return text;
            }

            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (!IsTitleMemberName(f.Name)) continue;
                string text = SafeAccess.Get(() => ValueToUsefulText(f.GetValue(obj)), null);
                if (!string.IsNullOrWhiteSpace(text) && !IsUiObjectName(text)) return text;
            }

            return null;
        }

        private static bool IsTitleMemberName(string memberName)
        {
            return ContainsIgnoreCase(memberName, "song")
                || ContainsIgnoreCase(memberName, "title")
                || ContainsIgnoreCase(memberName, "musicname");
        }

        private static string GetMemberText(object obj, string memberName)
        {
            if (obj == null) return null;
            return SafeAccess.Get(
                () => ValueToUsefulText(ModReflection.GetValue(obj, memberName, silent: true)),
                null,
                $"PnlMusicDiagnostics.GetMemberText({memberName})");
        }

        private static string ValueToUsefulText(object value)
        {
            if (value == null) return null;
            if (value is string s) return string.IsNullOrWhiteSpace(s) ? null : s.Trim();

            string text = SafeGetProp(value, "text") ?? SafeGetProp(value, "m_Text");
            if (!string.IsNullOrWhiteSpace(text)) return text.Trim();

            string name = SafeGetProp(value, "name");
            if (!string.IsNullOrWhiteSpace(name)) return name.Trim();

            return null;
        }

        private static string SafeGetProp(object obj, string propName)
        {
            return ModReflection.GetValue(obj, propName, silent: true)?.ToString();
        }

        private static PnlStage FindLivePnlStage()
        {
            try { return UnityEngine.Object.FindObjectOfType<PnlStage>(); }
            catch { return null; }
        }

        private static bool NeedsMemberValue(string memberName, MusicInfo info)
        {
            if (string.IsNullOrEmpty(info.Title) && IsTitleMemberName(memberName)) return true;
            if (string.IsNullOrEmpty(info.Artist) && ContainsIgnoreCase(memberName, "artist")) return true;
            if (string.IsNullOrEmpty(info.LevelDesigner) && (ContainsIgnoreCase(memberName, "designer") || ContainsIgnoreCase(memberName, "design") || ContainsIgnoreCase(memberName, "chart"))) return true;
            if (string.IsNullOrEmpty(info.Clip) && (ContainsIgnoreCase(memberName, "clip") || ContainsIgnoreCase(memberName, "audio") || ContainsIgnoreCase(memberName, "bgm"))) return true;
            return false;
        }

        private static void FillByNamedMembers(object obj, MusicInfo info)
        {
            if (obj == null) return;
            var t = obj.GetType();

            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (!p.CanRead || p.GetIndexParameters().Length > 0) continue;
                if (!NeedsMemberValue(p.Name, info)) continue;
                SafeAccess.Get(() => { ApplyNamedValue(p.Name, p.GetValue(obj), info); return true; }, false);
            }

            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (!NeedsMemberValue(f.Name, info)) continue;
                SafeAccess.Get(() => { ApplyNamedValue(f.Name, f.GetValue(obj), info); return true; }, false);
            }
        }

        private static void ApplyNamedValue(string memberName, object value, MusicInfo info)
        {
            string text = ValueToUsefulText(value);
            if (string.IsNullOrWhiteSpace(text)) return;
            if (IsUiObjectName(text)) return;

            if (string.IsNullOrEmpty(info.Title) && IsTitleMemberName(memberName))
                info.Title = text;
            else if (string.IsNullOrEmpty(info.Artist) && ContainsIgnoreCase(memberName, "artist"))
                info.Artist = text;
            else if (string.IsNullOrEmpty(info.LevelDesigner) && (ContainsIgnoreCase(memberName, "designer") || ContainsIgnoreCase(memberName, "design") || ContainsIgnoreCase(memberName, "chart")))
                info.LevelDesigner = text;
            else if (string.IsNullOrEmpty(info.Clip) && (ContainsIgnoreCase(memberName, "clip") || ContainsIgnoreCase(memberName, "audio") || ContainsIgnoreCase(memberName, "bgm")))
                info.Clip = text;
        }

        private static bool IsUiObjectName(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return true;
            string trimmed = text.Trim();
            return trimmed.StartsWith("Img", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("Txt", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("Pnl", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("Btn", StringComparison.OrdinalIgnoreCase)
                || trimmed.Contains("Mask")
                || trimmed.Contains("(Clone)");
        }
    }
}
