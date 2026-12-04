using HarmonyLib;
using System;
using System.Reflection;
using Il2CppAssets.Scripts.UI.Panels;

namespace muse_dash_test
{
    // 배틀 시작(PnlBattle.GameStart): Discord 상태를 "플레이 중"으로, BGA 동기화를 켜고, 고스트 노트 캐시를 비웁니다.
    [HarmonyPatch(typeof(PnlBattle), nameof(PnlBattle.GameStart), new Type[0])]
    public class PnlBattle_GameStart_Patch
    {
        public static void Postfix(PnlBattle __instance)
        {
            try
            {
                ModLogger.Verbose($"[PnlBattle.GameStart] 호출됨: {__instance}");
                string uid = muse_dash_test.CustomPlaySession.Current.LastKnownMusicUid;
                muse_dash_test.DiscordPresenceManager.UpdateForPlaying(uid);
                muse_dash_test.HwaSyncManager.SetBattleActive(true);
                muse_dash_test.SpineActionController_PlayByKey_GhostNote_Patch.ResetCache();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[PnlBattleGameStartPatch] 배틀 시작 처리 예외: {ex.Message}");
            }
        }
    }
}
