using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace muse_dash_test
{
    /// <summary>
    /// 결과 화면 긴 곡 제목이 안 보이는 게임 원본 에셋 버그를 보정합니다.
    /// </summary>
    /// <remarks>
    /// 결과 화면 곡 제목은 <c>LongSongNameController</c>가 그립니다. 제목 폭이 기준(484)보다 넓으면
    /// 가운데 텍스트를 끄고, <c>MaskPos</c> 아래 스크롤용 텍스트 2개(<c>m_SimpleName</c>/<c>m_BackupName</c>)를 켜서 흘립니다.
    /// 그런데 게임 6.7.0 번들(gamemain_assets_all)의 <c>Djmax/PnlVictory/PnlVictory_3D/SongTittle/ImgSongTittleMask/MaskPos</c>만
    /// 비활성으로 저장돼 있습니다. Default·Arknights·4:3 레이아웃은 모두 활성입니다. 그래서 DJMAX 결과 레이아웃에서는
    /// 긴 제목(예: Memory of Beach, 폭 525)이 아예 보이지 않았습니다(2026-12-08 실측, ResultTitleProbe).
    /// 컨트롤러는 스크롤 텍스트를 개별로 켜고 끄므로, 그 부모 컨테이너를 켜 두어도 짧은 제목에는 영향이 없습니다.
    /// </remarks>
    [HarmonyPatch(typeof(PnlVictory), nameof(PnlVictory.OnVictory),
        new Type[] { typeof(Il2CppSystem.Object), typeof(Il2CppSystem.Object), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
    public static class PnlVictory_OnVictory_LongTitleFix_Patch
    {
        private static bool s_LoggedError;

        public static void Postfix(PnlVictory __instance)
        {
            try
            {
                if (__instance == null) return;
                ActivateScrollContainers(__instance);
            }
            catch (Exception ex)
            {
                if (s_LoggedError) return;
                s_LoggedError = true;
                ModLogger.Error($"[VictoryLongTitleFix] 결과 화면 긴 제목 보정 예외 (이후 생략): {ex}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ActivateScrollContainers(PnlVictory instance)
        {
            var controllers = instance.GetComponentsInChildren<LongSongNameController>(true);
            if (controllers == null) return;

            int fixedCount = 0;
            for (int i = 0; i < controllers.Length; i++)
            {
                var lc = controllers[i];
                if (lc == null || !lc.isActiveAndEnabled) continue;
                var simple = lc.m_SimpleName;
                if (simple == null) continue;

                // 스크롤 텍스트의 부모가 컨트롤러 자신이 아니라 별도 컨테이너(MaskPos)일 때만 손댑니다.
                var container = simple.parent;
                if (container == null || container == lc.transform) continue;
                if (container.gameObject.activeSelf) continue;

                container.gameObject.SetActive(true);
                fixedCount++;
            }

            if (fixedCount > 0)
            {
                ModLogger.Verbose($"[VictoryLongTitleFix] 꺼진 긴 제목 스크롤 컨테이너 {fixedCount}개를 켰습니다.");
            }
        }
    }
}
