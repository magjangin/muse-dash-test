using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;
using muse_dash_test;
using Il2CppAssets.Scripts.UI.Panels;

namespace muse_dash_test.Patches.UI.Stage
{
    /// <summary>
    /// PnlRank 메인 갱신 및 서버 응답 콜백 메서드(Refresh, RefreshGeneral, UIRefresh, NsRefreshFail)의 
    /// 실시간 호출 여부를 정확한 il2cpp 파라미터 시그니처로 추적하는 관찰 패치 클래스입니다.
    /// </summary>
    [HarmonyPatch(typeof(PnlRank), nameof(PnlRank.RefreshGeneral), new Type[] { typeof(string) })]
    public class PnlRank_RefreshGeneral_Logging_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlRank __instance, string uid)
        {
            try
            {
                if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose) || __instance == null) return;
                int bufferChildCount = __instance.m_RankCellBuffer != null ? __instance.m_RankCellBuffer.childCount : 0;
                int ranksDictCount = PnlRankLoggingHelper.GetMRanksCountReflect(__instance);

                ModLogger.Verbose($"👑 [PnlRank.RefreshGeneral] Called! Target UID='{uid}', BufferChildCount={bufferChildCount}, RanksDictCount={ranksDictCount}");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[PnlRank.RefreshGeneral Logging] 예외", "[PnlRank.RefreshGeneral Logging] 예외", ex);
            }
        }
    }

    [HarmonyPatch(typeof(PnlRank), nameof(PnlRank.UIRefresh), new Type[] { typeof(string) })]
    public class PnlRank_UIRefresh_Logging_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlRank __instance, string uid)
        {
            try
            {
                if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose) || __instance == null) return;
                int bufferChildCount = __instance.m_RankCellBuffer != null ? __instance.m_RankCellBuffer.childCount : 0;
                int ranksDictCount = PnlRankLoggingHelper.GetMRanksCountReflect(__instance);

                ModLogger.Verbose($"👑 [PnlRank.UIRefresh] Called! Target UID='{uid}', BufferChildCount={bufferChildCount}, RanksDictCount={ranksDictCount}");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[PnlRank.UIRefresh Logging] 예외", "[PnlRank.UIRefresh Logging] 예외", ex);
            }
        }
    }

    [HarmonyPatch(typeof(PnlRank), nameof(PnlRank.Refresh), new Type[] { typeof(bool) })]
    public class PnlRank_Refresh_Logging_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlRank __instance, bool force)
        {
            try
            {
                if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
                string uid = CustomPlaySession.Current.LastKnownMusicUid;
                ModLogger.Verbose($"👑 [PnlRank.Refresh] Called! force={force}, UID='{uid}'");
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[PnlRankLoggingHelper] m_Ranks.Count 조회 예외: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(PnlRank), nameof(PnlRank.NsRefreshFail), new Type[] { typeof(Il2Cpp.NexResultDescription.ErrorType), typeof(string) })]
    public class PnlRank_NsRefreshFail_Logging_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlRank __instance, Il2Cpp.NexResultDescription.ErrorType errorType, string uid)
        {
            try
            {
                if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
                ModLogger.Verbose($"⚠️ [PnlRank.NsRefreshFail] 서버 갱신 실패 감지! ErrorType={errorType}, UID='{uid}'");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[PnlRank.NsRefreshFail Logging] 예외", "[PnlRank.NsRefreshFail Logging] 예외", ex);
            }
        }
    }

    public static class PnlRankLoggingHelper
    {
        public static int GetMRanksCountReflect(PnlRank instance)
        {
            if (instance == null) return 0;
            try
            {
                object dictObj = ModReflection.GetValue(instance, nameof(PnlRank.m_Ranks), silent: true);
                if (dictObj != null)
                {
                    object val = ModReflection.GetValue(dictObj, "Count", silent: true);
                    if (val is int count) return count;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[PnlRankLoggingHelper] m_Ranks.Count 조회 예외: {ex.GetType().Name}: {ex.Message}");
            }
            return 0;
        }
    }
}
