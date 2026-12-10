using HarmonyLib;
using Il2CppAccount;
using Il2CppAssets.Scripts.Structs.Network;
using Il2CppAssets.Scripts.UI.Controls;
using Il2CppAssets.Scripts.UI.Panels;
using Il2CppPeroPeroGames.DataStatistics;
using Il2CppPeroTools2.Commons;
using System;
using System.Runtime.CompilerServices;

namespace muse_dash_test
{
    /// <summary>
    /// 오프라인 샌드박스 활성화 시, 외부 공식 서버(peropero.net, thinkingdata 등)로의
    /// 백그라운드 웹 요청·텔레메트리·WebSocket 연결을 원천 차단하고 랭킹을 100% 로컬 독립형으로 격리하는 패치입니다.
    /// </summary>
    [HarmonyPatch]
    public static class OfflineNetworkSandboxPatches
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
        // 1. StandardNetworkRequest 비가상 진입점 차단 (상대 경로 포함)
        //    (virtual SendRequest는 IL2CPP 가상 패치 위험을 피해 Private_SendRequest만 후킹)
        // ----------------------------------------------------------------------
        [HarmonyPatch(typeof(StandardNetworkRequest), nameof(StandardNetworkRequest.Private_SendRequest), new Type[0])]
        [HarmonyPrefix]
        public static bool StandardNetworkRequest_PrivateSendRequest_Prefix(StandardNetworkRequest __instance)
            => !ShouldBlockStandardRequest(__instance, "Private_SendRequest");

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool ShouldBlockStandardRequest(StandardNetworkRequest instance, string hookName)
        {
            if (!OfflineCustomSandbox.IsEnabled) return false;

            try
            {
                string url = instance?.url;
                if (OfflineSandboxRules.ShouldBlockStandardRequestUrl(url))
                {
                    ModLogger.Verbose($"[OfflineSandbox.Network] 🛡️ 외부 서버 요청 원천 차단 (오프라인 격리/{hookName}): {url}");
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
                ModLogger.WarningOnce($"OfflineSandbox.StandardRequest.{hookName}", $"[OfflineSandbox.Network] {hookName} Prefix 예외: {ex.Message}");
            }

            return false;
        }

        // ----------------------------------------------------------------------
        // 2. 하위 공용 HTTP 전송(PeroTools2.Commons.WebUtils.SendToUrl) 차단
        //    직접 WebUtils/GameAccountSystem.SendToUrl을 호출하는 17개+ 경로의 풀 URL을 일괄 차단합니다.
        // ----------------------------------------------------------------------
        [HarmonyPatch(typeof(WebUtils), nameof(WebUtils.SendToUrl), new Type[] { typeof(WebUtils.PeroWebRequest) })]
        [HarmonyPrefix]
        public static bool WebUtils_SendToUrl_Prefix(WebUtils.PeroWebRequest webRequest, ref WebUtils.PeroWebRequest __result)
        {
            if (!OfflineCustomSandbox.IsEnabled) return true;

            try
            {
                if (TryBlockPeroWebRequest(webRequest))
                {
                    __result = webRequest;
                    return false;
                }
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("OfflineSandbox.WebUtils.SendToUrl", $"[OfflineSandbox.Network] WebUtils.SendToUrl Prefix 예외: {ex.Message}");
            }

            return true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool TryBlockPeroWebRequest(WebUtils.PeroWebRequest webRequest)
        {
            if (webRequest == null) return false;

            string url = webRequest.url;
            if (!OfflineSandboxRules.ShouldBlockHostUrl(url)) return false;

            ModLogger.Verbose($"[OfflineSandbox.Network] 🛡️ WebUtils HTTP 요청 원천 차단: {url}");
            try
            {
                webRequest.faillCallback?.Invoke(-1L, "Offline Sandbox Blocked");
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[OfflineSandbox.WebUtils] faillCallback 무시된 예외: {ex.Message}");
            }

            try
            {
                webRequest.completeCallback?.Invoke();
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[OfflineSandbox.WebUtils] completeCallback 무시된 예외: {ex.Message}");
            }

            return true;
        }

        // ----------------------------------------------------------------------
        // 3. ThinkingData 텔레메트리 SDK 초기화 및 WebSocket 연결 차단
        // ----------------------------------------------------------------------
        [HarmonyPatch(typeof(ThinkingDataAnalyticsManager), nameof(ThinkingDataAnalyticsManager.InitSDK), new Type[0])]
        [HarmonyPrefix]
        public static bool ThinkingDataAnalyticsManager_InitSDK_Prefix()
        {
            if (!OfflineCustomSandbox.IsEnabled) return true;
            try
            {
                ModLogger.Verbose("[OfflineSandbox.Telemetry] 🛡️ ThinkingDataAnalyticsManager.InitSDK 차단");
                return false;
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("OfflineSandbox.Telemetry.InitSDK", $"[OfflineSandbox.Telemetry] InitSDK Prefix 예외: {ex.Message}");
                return true;
            }
        }

        [HarmonyPatch(typeof(GameAccountSystem), nameof(GameAccountSystem.StartWebSocket), new Type[0])]
        [HarmonyPrefix]
        public static bool GameAccountSystem_StartWebSocket_Prefix()
        {
            if (!OfflineCustomSandbox.IsEnabled) return true;
            try
            {
                ModLogger.Verbose("[OfflineSandbox.Network] 🛡️ GameAccountSystem.StartWebSocket 차단");
                return false;
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("OfflineSandbox.Network.StartWebSocket", $"[OfflineSandbox.Network] StartWebSocket Prefix 예외: {ex.Message}");
                return true;
            }
        }

        // ----------------------------------------------------------------------
        // 4. PnlRank 랭킹 조회 차단 및 로컬 독립 UI 전환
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
                ModLogger.WarningOnce("OfflineSandbox.PnlRank.RefreshGeneral", $"[OfflineSandbox.PnlRank] RefreshGeneral Prefix 예외: {ex.Message}");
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

        // ----------------------------------------------------------------------
        // 5. 보라색 오류 토스트(ShowText) 원천 차단
        //    오프라인 샌드박스 차단(-1)이나 알 수 없는 오류 코드 팝업("우리는 여전히 이 잘못된 팝업이...")을
        //    ShowInfo / ShowInfoForChineseS / Show 진입점에서 차단해 배너와 [ShowInfo] LogError를 모두 막습니다.
        // ----------------------------------------------------------------------
        [HarmonyPatch(typeof(ShowText), nameof(ShowText.ShowInfo), new Type[] { typeof(string) })]
        [HarmonyPrefix]
        public static bool ShowText_ShowInfo_Prefix(string info)
            => !ShouldSuppressToast(info, "ShowInfo");

        [HarmonyPatch(typeof(ShowText), nameof(ShowText.ShowInfoForChineseS), new Type[] { typeof(string) })]
        [HarmonyPrefix]
        public static bool ShowText_ShowInfoForChineseS_Prefix(string info)
            => !ShouldSuppressToast(info, "ShowInfoForChineseS");

        [HarmonyPatch(typeof(ShowText), nameof(ShowText.Show), new Type[] { typeof(string) })]
        [HarmonyPrefix]
        public static bool ShowText_Show_Prefix(string info)
            => !ShouldSuppressToast(info, "Show");

        private static bool ShouldSuppressToast(string info, string hookName)
        {
            if (!OfflineCustomSandbox.IsEnabled) return false;
            try
            {
                if (OfflineSandboxRules.ShouldSuppressErrorToast(info))
                {
                    ModLogger.Verbose($"[OfflineSandbox.Toast] 보라색 오류 팝업 차단({hookName}): {info ?? "(empty)"}");
                    return true;
                }
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce($"OfflineSandbox.Toast.{hookName}", $"[OfflineSandbox.Toast] {hookName} Prefix 예외: {ex.Message}");
            }
            return false;
        }
    }
}
