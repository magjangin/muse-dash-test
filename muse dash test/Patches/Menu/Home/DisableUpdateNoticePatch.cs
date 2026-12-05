using System;
using HarmonyLib;
using Il2CppAssets.Scripts.Helpers;
using Il2CppAssets.Scripts.UI;
using Il2CppAssets.Scripts.UI.Panels;
using UnityEngine;

namespace muse_dash_test.Patches.UI.Welcome
{
    /// <summary>
    /// 타이틀 화면, 설정(OptionSelect) 및 전역 버전 점검 엔진(VersionHelper)을 후킹하여
    /// 로직상 게임이 최신 상태(업데이트 불필요)로 판정되도록 처리하고 알림 UI를 완전 차단하는 패치입니다.
    /// </summary>
    public static class DisableUpdateNoticePatch
    {
        // -------------------------------------------------------------
        // 1. 버전 관리 로직 엔진 (VersionHelper) 후킹
        // -------------------------------------------------------------

        /// <summary>
        /// 업데이트가 필요한지 판단하는 로직 메서드를 후킹하여 강제로 false(업데이트 불필요)를 반환합니다.
        /// </summary>
        [HarmonyPatch(typeof(VersionHelper), nameof(VersionHelper.CheckNeedUpdate), new Type[0])]
        public static class VersionHelper_CheckNeedUpdate_Patch
        {
            public static bool Prefix(ref bool __result)
            {
                try
                {
                    __result = false;
                    ModLogger.Verbose("[UI.UpdateNotice] 🛡️ VersionHelper.CheckNeedUpdate() 호출 감지 ➔ 강제로 false(업데이트 불필요) 반환!");
                    return false; // 원본 실행 건너뛰기
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[UI.UpdateNotice] VersionHelper.CheckNeedUpdate 예외: {ex.Message}");
                    return true;
                }
            }
        }

        /// <summary>
        /// 서버 네트워크 버전 체크 요청을 인터셉트하여 s_NeedUpdateValue를 false로 갱신하고 콜백에 false를 전달합니다.
        /// </summary>
        [HarmonyPatch(typeof(VersionHelper), nameof(VersionHelper.CheckVersion), new Type[] { typeof(Il2CppSystem.Action<bool>) })]
        public static class VersionHelper_CheckVersion_Patch
        {
            public static bool Prefix(Il2CppSystem.Action<bool> callback)
            {
                try
                {
                    SetNeedUpdateFalse();
                    ModLogger.Verbose("[UI.UpdateNotice] 🛡️ VersionHelper.CheckVersion() 호출 감지 ➔ 네트워크 서버 요청 차단 및 s_NeedUpdateValue=false 갱신!");
                    callback?.Invoke(false);
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[UI.UpdateNotice] VersionHelper.CheckVersion 콜백 처리 중 경고: {ex.Message}");
                }
                return false; // 원본 네트워크 요청 생략
            }

            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
            private static void SetNeedUpdateFalse()
            {
                VersionHelper.s_NeedUpdateValue = false;
            }
        }

        /// <summary>
        /// 업데이트 안내 팝업 및 팁 표시 로직을 차단합니다.
        /// </summary>
        [HarmonyPatch(typeof(VersionHelper), nameof(VersionHelper.CheckUpdateStateAndShowConfirm), new Type[0])]
        public static class VersionHelper_CheckUpdateStateAndShowConfirm_Patch
        {
            public static bool Prefix()
            {
                try
                {
                    ModLogger.Verbose("[UI.UpdateNotice] 🛡️ VersionHelper.CheckUpdateStateAndShowConfirm() 호출 차단!");
                    return false;
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[UI.UpdateNotice] CheckUpdateStateAndShowConfirm 예외: {ex.Message}");
                    return true;
                }
            }
        }

        [HarmonyPatch(typeof(VersionHelper), nameof(VersionHelper.ShowUpdateTip), new Type[0])]
        public static class VersionHelper_ShowUpdateTip_Patch
        {
            public static bool Prefix()
            {
                try
                {
                    ModLogger.Verbose("[UI.UpdateNotice] 🛡️ VersionHelper.ShowUpdateTip() 호출 차단!");
                    return false;
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[UI.UpdateNotice] ShowUpdateTip 예외: {ex.Message}");
                    return true;
                }
            }
        }

        [HarmonyPatch(typeof(VersionHelper), nameof(VersionHelper.ShowUpdateConfirmPopup), new Type[0])]
        public static class VersionHelper_ShowUpdateConfirmPopup_Patch
        {
            public static bool Prefix()
            {
                try
                {
                    ModLogger.Verbose("[UI.UpdateNotice] 🛡️ VersionHelper.ShowUpdateConfirmPopup() 호출 차단!");
                    return false;
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[UI.UpdateNotice] ShowUpdateConfirmPopup 예외: {ex.Message}");
                    return true;
                }
            }
        }

        // -------------------------------------------------------------
        // 2. 패널별 버전 수신 핸들러 (WelcomeSelect, OptionSelect) 후킹
        // -------------------------------------------------------------

        [HarmonyPatch(typeof(WelcomeSelect), nameof(WelcomeSelect.OnGetRecommendVersion), new Type[] { typeof(bool) })]
        public static class WelcomeSelect_OnGetRecommendVersion_Patch
        {
            public static bool Prefix(ref bool isRecommendVersionReleased)
            {
                try
                {
                    isRecommendVersionReleased = false;
                    ModLogger.Verbose("[UI.UpdateNotice] 🛡️ WelcomeSelect.OnGetRecommendVersion() 호출 감지 ➔ isRecommendVersionReleased = false 전달!");
                    return true;
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[UI.UpdateNotice] WelcomeSelect.OnGetRecommendVersion 예외: {ex.Message}");
                    return true;
                }
            }
        }

        [HarmonyPatch(typeof(WelcomeSelect), nameof(WelcomeSelect.OnEnable), new Type[0])]
        public static class WelcomeSelect_OnEnable_Patch
        {
            public static void Postfix(WelcomeSelect __instance)
            {
                try { DisableUpdateNoticeHelper.DisableUpdateTip(__instance); }
                catch (Exception ex) { ModLogger.Verbose($"[UI.UpdateNotice] WelcomeSelect.OnEnable 예외: {ex.Message}"); }
            }
        }

        [HarmonyPatch(typeof(WelcomeSelect), nameof(WelcomeSelect.Start), new Type[0])]
        public static class WelcomeSelect_Start_Patch
        {
            public static void Postfix(WelcomeSelect __instance)
            {
                try { DisableUpdateNoticeHelper.DisableUpdateTip(__instance); }
                catch (Exception ex) { ModLogger.Verbose($"[UI.UpdateNotice] WelcomeSelect.Start 예외: {ex.Message}"); }
            }
        }

        [HarmonyPatch(typeof(WelcomeSelect), nameof(WelcomeSelect.AdjustWelcomeUI), new Type[0])]
        public static class WelcomeSelect_AdjustWelcomeUI_Patch
        {
            public static void Postfix(WelcomeSelect __instance)
            {
                try { DisableUpdateNoticeHelper.DisableUpdateTip(__instance); }
                catch (Exception ex) { ModLogger.Verbose($"[UI.UpdateNotice] WelcomeSelect.AdjustWelcomeUI 예외: {ex.Message}"); }
            }
        }

        [HarmonyPatch(typeof(Il2Cpp.OptionSelect), nameof(Il2Cpp.OptionSelect.OnGetRecommendVersion), new Type[] { typeof(bool) })]
        public static class OptionSelect_OnGetRecommendVersion_Patch
        {
            public static bool Prefix(ref bool showRecommendSign)
            {
                try
                {
                    showRecommendSign = false;
                    ModLogger.Verbose("[UI.UpdateNotice] 🛡️ OptionSelect.OnGetRecommendVersion() 호출 감지 ➔ showRecommendSign = false 전달!");
                    return true;
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[UI.UpdateNotice] OptionSelect.OnGetRecommendVersion 예외: {ex.Message}");
                    return true;
                }
            }
        }

        // -------------------------------------------------------------
        // 3. UI 컨트롤러 (RecommendVersionController) 비활성화
        // -------------------------------------------------------------

        [HarmonyPatch(typeof(RecommendVersionController), nameof(RecommendVersionController.OnEnable), new Type[0])]
        public static class RecommendVersionController_OnEnable_Patch
        {
            public static void Postfix(RecommendVersionController __instance)
            {
                try { DisableUpdateNoticeHelper.DisableRecommendVersionController(__instance); }
                catch (Exception ex) { ModLogger.Verbose($"[UI.UpdateNotice] RecommendVersionController.OnEnable 예외: {ex.Message}"); }
            }
        }

        [HarmonyPatch(typeof(RecommendVersionController), nameof(RecommendVersionController.Awake), new Type[0])]
        public static class RecommendVersionController_Awake_Patch
        {
            public static void Postfix(RecommendVersionController __instance)
            {
                try { DisableUpdateNoticeHelper.DisableRecommendVersionController(__instance); }
                catch (Exception ex) { ModLogger.Verbose($"[UI.UpdateNotice] RecommendVersionController.Awake 예외: {ex.Message}"); }
            }
        }

        [HarmonyPatch(typeof(RecommendVersionController), nameof(RecommendVersionController.Init), new Type[0])]
        public static class RecommendVersionController_Init_Patch
        {
            public static void Postfix(RecommendVersionController __instance)
            {
                try { DisableUpdateNoticeHelper.DisableRecommendVersionController(__instance); }
                catch (Exception ex) { ModLogger.Verbose($"[UI.UpdateNotice] RecommendVersionController.Init 예외: {ex.Message}"); }
            }
        }
    }

    public static class DisableUpdateNoticeHelper
    {
        public static void DisableUpdateTip(WelcomeSelect instance)
        {
            try
            {
                if (instance == null) return;

                if (instance.m_NewVersionTip != null && instance.m_NewVersionTip.activeSelf)
                {
                    instance.m_NewVersionTip.SetActive(false);
                    ModLogger.Verbose("[UI.UpdateNotice] 타이틀 화면의 '업데이트 요청!' 배지를 자동으로 비활성화했습니다.");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[UI.UpdateNotice] 업데이트 배지 비활성화 중 경고: {ex.Message}");
            }
        }

        public static void DisableRecommendVersionController(RecommendVersionController controller)
        {
            try
            {
                if (controller == null || controller.gameObject == null) return;

                if (controller.gameObject.activeSelf)
                {
                    controller.gameObject.SetActive(false);
                    ModLogger.Verbose("[UI.UpdateNotice] 설정 화면 등의 전역 '업데이트 요청!' 컨트롤러(RecommendVersionController)를 비활성화했습니다.");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[UI.UpdateNotice] RecommendVersionController 비활성화 중 경고: {ex.Message}");
            }
        }
    }
}
