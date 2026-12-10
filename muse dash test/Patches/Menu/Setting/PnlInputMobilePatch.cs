using System;
using UnityEngine.Events;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.UI.PnlOptions;

namespace muse_dash_test.Patches.UI.Setting
{
    /// <summary>
    /// PC 환경에서 모바일 터치 설정창(PnlInputMobile)을 강제로 활성화하고 동작을 검증하는 테스트 패치 클래스입니다.
    /// </summary>
    [HarmonyPatch(typeof(PnlPlaySetting), nameof(PnlPlaySetting.OnAwake), new Type[0])]
    public static class PnlPlaySetting_OnAwake_MobileInput_Patch
    {
        public static bool Prepare() => ModConfig.EnableMobileTouch;

        public static void Postfix(PnlPlaySetting __instance)
        {
            try
            {
                if (__instance == null) return;

                ModLogger.Verbose("📱 [MobileSetting] PnlPlaySetting.OnAwake 감지 - 모바일 입력 설정 패널 연동 시도");
                AttachInputSettingListener(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlPlaySetting.OnAwake.Mobile", "[MobileSetting] PnlPlaySetting.OnAwake 패치 에러", ex);
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void AttachInputSettingListener(PnlPlaySetting instance)
        {
            if (instance.m_BtnInputSetting == null) return;

            // 기존 리스너 외에 모바일 패널 강제 활성화 리스너 추가
            instance.m_BtnInputSetting.onClick.AddListener((UnityAction)(() =>
            {
                try
                {
                    if (instance == null) return;
                    if (!ModConfig.EnableMobileTouch || !InputOverlay.enableMobileTouch)
                    {
                        ModLogger.Verbose("📱 [MobileSetting] 모바일 터치 설정이 꺼져 있어 PC 기본 키설정 패널을 유지합니다.");
                        return;
                    }

                    ModLogger.Verbose("📱 [MobileSetting] 입력 설정 버튼 클릭됨! -> PnlInputMobile 강제 표시 시도");
                    ToggleMobileInputPanels(instance);
                }
                catch (Exception ex)
                {
                    ModLogger.ErrorOnce("PnlPlaySetting.MobileClick", "[MobileSetting] onClick 핸들러 에러", ex);
                }
            }));
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void ToggleMobileInputPanels(PnlPlaySetting instance)
        {
            if (instance == null) return;

            if (instance.m_PnlInputSettingStandlone != null)
            {
                instance.m_PnlInputSettingStandlone.SetActive(false);
            }

            if (instance.m_PnlInputSettingMobile != null)
            {
                instance.m_PnlInputSettingMobile.SetActive(true);
                ModLogger.Verbose("📱 [MobileSetting] m_PnlInputSettingMobile.SetActive(true) 성공!");
            }
            else
            {
                ModLogger.Warning("⚠️ [MobileSetting] m_PnlInputSettingMobile 오브젝트가 null입니다.");
            }
        }
    }

    /// <summary>
    /// PnlInputMobile의 라이프사이클 및 설정 변경 이벤트 로깅 및 동작 검증 패치
    /// </summary>
    [HarmonyPatch(typeof(PnlInputMobile))]
    public static class PnlInputMobileLifecyclePatches
    {
        public static bool Prepare() => ModConfig.EnableMobileTouch && ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        [HarmonyPatch(nameof(PnlInputMobile.Awake), new Type[0])]
        [HarmonyPostfix]
        public static void Awake_Postfix(PnlInputMobile __instance)
        {
            try
            {
                if (__instance == null) return;
                LogAwakeState(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[PnlInputMobile] Awake_Postfix 로깅 실패: {ex.Message}");
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void LogAwakeState(PnlInputMobile instance)
        {
            ModLogger.Verbose($"📱 [PnlInputMobile] Awake 완료! (IsLeftRight: {instance.m_IsLeftRight}, IsTouchReverse: {instance.m_IsTouchReverse}, IsAutoFever: {instance.m_IsAutoFever})");
        }

        [HarmonyPatch(nameof(PnlInputMobile.SetAutoFever), new Type[] { typeof(bool) })]
        [HarmonyPostfix]
        public static void SetAutoFever_Postfix(bool autoFever)
        {
            try { ModLogger.Verbose($"📱 [PnlInputMobile] 오토 피버(AutoFever) 설정 변경됨: {autoFever}"); }
            catch (Exception ex) { ModLogger.Verbose($"[PnlInputMobile] SetAutoFever_Postfix 예외: {ex.Message}"); }
        }

        [HarmonyPatch(nameof(PnlInputMobile.SetTouchReverse), new Type[] { typeof(bool) })]
        [HarmonyPostfix]
        public static void SetTouchReverse_Postfix(bool reverse)
        {
            try { ModLogger.Verbose($"📱 [PnlInputMobile] 터치 좌우 반전(TouchReverse) 설정 변경됨: {reverse}"); }
            catch (Exception ex) { ModLogger.Verbose($"[PnlInputMobile] SetTouchReverse_Postfix 예외: {ex.Message}"); }
        }

        [HarmonyPatch(nameof(PnlInputMobile.SetLeftRight), new Type[] { typeof(bool) })]
        [HarmonyPostfix]
        public static void SetLeftRight_Postfix(bool leftRight)
        {
            try { ModLogger.Verbose($"📱 [PnlInputMobile] 좌우 분할 모드(LeftRight) 설정 변경됨: {leftRight}"); }
            catch (Exception ex) { ModLogger.Verbose($"[PnlInputMobile] SetLeftRight_Postfix 예외: {ex.Message}"); }
        }
    }
}
