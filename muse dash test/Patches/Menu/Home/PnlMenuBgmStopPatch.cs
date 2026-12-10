using HarmonyLib;
using System;

namespace muse_dash_test
{
    // 메인 메뉴/캐릭터·엘핀 선택 패널(PnlMenu)이 표시될 때, 곡 선택 화면에서 주입했던
    // 커스텀 곡 미리듣기 BGM이 따라와 계속 재생되는 문제를 막기 위한 패치입니다.
    [HarmonyPatch(typeof(Il2CppAssets.Scripts.UI.Panels.PnlMenu), nameof(Il2CppAssets.Scripts.UI.Panels.PnlMenu.OnEnable), new System.Type[0])]
    public class PnlMenu_OnEnable_BgmStop_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart || ModConfig.EnableCustomTag;

        public static void Prefix(Il2CppAssets.Scripts.UI.Panels.PnlMenu __instance)
        {
            try
            {
                AudioSource_SetClip_Patch.RegisterMenuPanel(__instance);
                HwaMenuBgmController.StopCustomMenuBgm("PnlMenu.OnEnable");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlMenu.OnEnable.BgmStop", "PnlMenu.OnEnable Prefix 예외", ex);
            }
        }
    }
}
