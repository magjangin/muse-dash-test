using HarmonyLib;
using System;

namespace muse_dash_test
{
    // MusicButtonAreaTitle.RefreshTxt 후킹
    [HarmonyPatch(typeof(Il2Cpp.MusicButtonAreaTitle), nameof(Il2Cpp.MusicButtonAreaTitle.RefreshTxt), new Type[] { typeof(string), typeof(bool) })]
    public class MusicButtonAreaTitle_RefreshTxt_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        public static void Prefix(Il2Cpp.MusicButtonAreaTitle __instance, string title, bool isSpecialFont)
        {
            try
            {
                if (__instance != null)
                {
                    // MusicButtonAreaTitle은 태그 헤더("실험 모드")뿐 아니라 앨범 구분선("실험 앨범")에도 재사용됩니다.
                    // 따라서 문자열만 보면 실험 모드 태그 안에서도 "실험 앨범" 렌더링 직후 false로 덮어써지므로
                    // DB의 현재 선택 태그 인덱스(1999)를 우선 확인하고 불가능할 때만 제목 문자열로 폴백합니다.
                    bool isExperimentMode = PnlStagePatchHelper.ResolveExperimentModeActive(title);
                    CustomPlaySession.Current.IsExperimentModeActive = isExperimentMode;
                    ModLogger.Verbose($"[MusicButtonAreaTitle] title='{title ?? "(null)"}', isExperimentMode={isExperimentMode}");
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("MusicButtonAreaTitle.RefreshTxt Prefix 예외", "MusicButtonAreaTitle.RefreshTxt Prefix 예외", ex);
            }
        }
    }
}
