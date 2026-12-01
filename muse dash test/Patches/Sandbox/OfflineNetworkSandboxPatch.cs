using HarmonyLib;
using Il2CppAssets.Scripts.Structs.Network;
using Il2CppAssets.Scripts.UI.Panels;
using MelonLoader;
using System;
using System.Runtime.CompilerServices;

namespace muse_dash_test
{
    /// <summary>
    /// 오프라인 샌드박스 활성화 시, 외부 공식 서버(peropero.net, thinkingdata 등)로의 
    /// 백그라운드 웹 요청을 원천 차단하고 랭킹을 100% 로컬 독립형으로 격리하는 패치입니다.
    /// </summary>
    [HarmonyPatch]
    public static class OfflineNetworkSandboxPatch
    {
        public static bool Prepare() => OfflineCustomSandbox.IsEnabled;

        private const string SandboxBannerText = "오프라인 샌드박스";
        private static IntPtr cachedNoNetPtr;
        private static UnityEngine.UI.Text[] cachedNoNetTexts;

        public static void ResetCache()
        {
            cachedNoNetPtr = IntPtr.Zero;
            cachedNoNetTexts = null;
        }

        // ----------------------------------------------------------------------
        // 1. StandardNetworkRequest 원천 차단 (버전 체크, 통계 피드백, IAP 검증, 재시도 경로 포함)
        // ----------------------------------------------------------------------
        [HarmonyPatch(typeof(StandardNetworkRequest), nameof(StandardNetworkRequest.SendRequest), new Type[0])]
        [HarmonyPrefix]
        public static bool StandardNetworkRequest_SendRequest_Prefix(StandardNetworkRequest __instance)
            => !ShouldBlockRequest(__instance, "SendRequest");

        [HarmonyPatch(typeof(StandardNetworkRequest), nameof(StandardNetworkRequest.Private_SendRequest), new Type[0])]
        [HarmonyPrefix]
        public static bool StandardNetworkRequest_PrivateSendRequest_Prefix(StandardNetworkRequest __instance)
            => !ShouldBlockRequest(__instance, "Private_SendRequest");

        private static bool ShouldBlockRequest(StandardNetworkRequest instance, string hookName)
        {
            if (!OfflineCustomSandbox.IsEnabled) return false;

            try
            {
                string url = instance?.url;
                if (!string.IsNullOrEmpty(url) && (url.IndexOf("peropero.net", StringComparison.OrdinalIgnoreCase) >= 0 || url.IndexOf("thinkingdata", StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    ModLogger.Msg($"[OfflineSandbox.Network] 🛡️ 외부 서버 요청 원천 차단 (오프라인 격리/{hookName}): {url}");
                    try
                    {
                        // FailCallback은 m_RetryCount < m_MaxRetryCount이면 Private_SendRequest()로 즉시 재시도하므로
                        // 먼저 재시도 한도에 맞춘 뒤 실패 콜백으로 넘깁니다.
                        instance.m_RetryCount = instance.m_MaxRetryCount;
                        instance.FailCallback(-1, "Offline Sandbox Blocked");
                    }
                    catch (Exception ex) { ModLogger.Verbose($"[OfflineNetworkSandbox.FailCallback] 무시된 예외: {ex.Message}"); }
                    return true;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[OfflineSandbox.Network] {hookName} Prefix 예외: {ex.Message}");
            }

            return false;
        }

        // ----------------------------------------------------------------------
        // 2. PnlRank 랭킹 조회 차단 및 로컬 독립 UI 전환
        // ----------------------------------------------------------------------
        [HarmonyPatch(typeof(PnlRank), nameof(PnlRank.RefreshGeneral), new Type[] { typeof(string) })]
        [HarmonyPrefix]
        public static bool PnlRank_RefreshGeneral_Prefix(PnlRank __instance, string uid)
        {
            if (!OfflineCustomSandbox.IsEnabled) return true;

            try
            {
                ModLogger.Verbose($"[OfflineSandbox.PnlRank] 🛡️ 오프라인 샌드박스: 원격 랭킹 조회 스킵 (Target UID='{uid}')");
                ApplyOfflineRankUi(__instance);
                return false; // 원격 서버 랭킹 HTTP GET 요청 스킵
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[OfflineSandbox.PnlRank] RefreshGeneral Prefix 예외: {ex.Message}");
                return true;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ApplyOfflineRankUi(PnlRank instance)
        {
            if (instance == null) return;
            try
            {
                // 로딩 인디케이터 즉시 끄고 "서버 연결 없음(noNet)" 상태로 전환 및 커스텀 문구 적용
                if (instance.loading != null) instance.loading.SetActive(false);
                if (instance.loadingTipSwitch != null) instance.loadingTipSwitch.SetActive(false);
                if (instance.noNet != null)
                {
                    if (!instance.noNet.activeSelf) instance.noNet.SetActive(true);
                    IntPtr ptr = instance.noNet.Pointer;
                    if (ptr != cachedNoNetPtr || cachedNoNetTexts == null)
                    {
                        cachedNoNetPtr = ptr;
                        cachedNoNetTexts = instance.noNet.GetComponentsInChildren<UnityEngine.UI.Text>(true);
                    }
                    if (cachedNoNetTexts != null)
                    {
                        for (int i = 0; i < cachedNoNetTexts.Length; i++)
                        {
                            var t = cachedNoNetTexts[i];
                            if (t != null && !string.Equals(t.text, SandboxBannerText, StringComparison.Ordinal))
                            {
                                t.text = SandboxBannerText;
                            }
                        }
                    }
                }
                if (instance.noRank != null) instance.noRank.SetActive(false);
                if (instance.scrollView != null) instance.scrollView.SetActive(false);
                if (instance.server != null) instance.server.SetActive(true);
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[OfflineSandbox.PnlRank] UI 전환 실패(네트워크 차단은 유지): {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
