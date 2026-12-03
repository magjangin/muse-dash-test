using HarmonyLib;
using Il2Cpp;
using Il2CppFormulaBase;
using Il2CppGameLogic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppPeroPeroGames.GlobalDefines;
using System;

namespace muse_dash_test
{
    /// <summary>
    /// 에이징 커브 진단 재미 모드의 타격 표본 수집 및 결과 화면 수명 주기 훅입니다.
    /// </summary>
    [HarmonyPatch]
    public static class AgingCurvePatches
    {
        private static bool loggedTouchError;
        private static bool loggedVictoryError;

        public static bool Prepare() => ModConfig.EnableAgingCurve;

        [HarmonyPatch(typeof(GameTouchPlay), nameof(GameTouchPlay.TouchResult),
            new Type[] { typeof(int), typeof(byte), typeof(uint), typeof(TimeNodeOrder), typeof(bool), typeof(bool) })]
        [HarmonyPostfix]
        public static void TouchResult_Postfix(
            int idx,
            byte resultCode,
            uint actionType,
            TimeNodeOrder tno,
            bool isSkill,
            bool isElfinSkill)
        {
            try
            {
                if (!AgingCurveSession.IsRecordingEnabled || !AgingCurveSession.IsCurrentSongEligible())
                {
                    AgingCurveSession.DiscardSamples();
                    return;
                }

                bool autoPlayActive = InputOverlay.forceAutoPlay || AgingCurveSession.TryReadGameAutoPlay();
                if (autoPlayActive)
                {
                    AgingCurveSession.MarkAutoPlayUsed();
                }

                if (tno == null) return;
                if (resultCode != (byte)TaskResult.Prefect
                    && resultCode != (byte)TaskResult.Great
                    && resultCode != (byte)TaskResult.Cool)
                {
                    return;
                }

                if (tno.isLongPressing || tno.isLongPressEnd || tno.isMuling) return;
                if (isSkill || isElfinSkill) return;

                var music = GameGlobal.gGameMusic;
                if (music == null) return;

                // tno.md는 IL2CPP 값 타입이므로 1회만 읽고, (float)md.tick으로 문자열 할당을 피합니다.
                var md = tno.md;
                float tickVal = (float)md.tick;

                float lastMusicSec = music.m_LastMusicTick / 1000f;
                var touch = GameGlobal.gTouch;
                float touchTick = touch != null ? touch.tickTime : 0f;
                float inputTimeSec = JudgmentBarRules.ResolveInputTimeSeconds(
                    lastMusicSec, touchTick, touch != null, isSkill: false, isElfinSkill: false);

                float offsetMs = (inputTimeSec - tickVal) * 1000f;
                bool forcePerfectActive = ModConfig.EnableForcePerfect && ForcePerfectState.Enabled;

                AgingCurveSession.RecordHit(tickVal, offsetMs, resultCode, forcePerfectActive, autoPlayActive);
            }
            catch (Exception ex)
            {
                if (!loggedTouchError)
                {
                    loggedTouchError = true;
                    ModLogger.Error($"[AgingCurve.Hook] TouchResult Postfix 예외 (이후 생략): {ex}");
                }
            }
        }

        [HarmonyPatch(typeof(PnlVictory), nameof(PnlVictory.OnVictory),
            new Type[] { typeof(Il2CppSystem.Object), typeof(Il2CppSystem.Object), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
        [HarmonyPostfix]
        public static void PnlVictory_OnVictory_Postfix()
        {
            try
            {
                AgingCurveSession.FinalizeOnVictory();
            }
            catch (Exception ex)
            {
                if (!loggedVictoryError)
                {
                    loggedVictoryError = true;
                    ModLogger.Error($"[AgingCurve.Hook] OnVictory Postfix 예외 (이후 생략): {ex}");
                }
            }
        }

        [HarmonyPatch(typeof(PnlVictory), nameof(PnlVictory.OnContinueClicked), new Type[0])]
        [HarmonyPostfix]
        public static void PnlVictory_OnContinueClicked_Postfix()
        {
            try
            {
                AgingCurveSession.ResetSession();
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[AgingCurve.Hook] OnContinueClicked 정리 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(PnlVictory), nameof(PnlVictory.OnResetClicked), new Type[0])]
        [HarmonyPostfix]
        public static void PnlVictory_OnResetClicked_Postfix()
        {
            try
            {
                AgingCurveSession.ResetSession();
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[AgingCurve.Hook] OnResetClicked 정리 예외: {ex.Message}");
            }
        }
    }
}
