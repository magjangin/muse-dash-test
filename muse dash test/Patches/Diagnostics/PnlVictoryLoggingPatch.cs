using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.GameCore.HostComponent;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Runtime.CompilerServices;

namespace muse_dash_test.Patches.Battle.UI
{
    /// <summary>
    /// PnlVictory.OnVictory 진입 시 스테이지 종료 래치 및 FlowGuard 완료를 알리고,
    /// Verbose/Info 진단 로그를 격리 출력하는 패치 클래스입니다.
    /// </summary>
    [HarmonyPatch(typeof(PnlVictory), nameof(PnlVictory.OnVictory),
        new Type[] { typeof(Il2CppSystem.Object), typeof(Il2CppSystem.Object), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
    public static class PnlVictory_OnVictory_Logging_Patch
    {
        public static void Prefix(PnlVictory __instance)
        {
            try
            {
                ModLogger.Verbose($"🏆 [PnlVictory.OnVictory.Prefix] 호출됨! ActiveSelf={(__instance != null && __instance.gameObject != null ? __instance.gameObject.activeSelf.ToString() : "null")}");
                HywStageManager.Instance?.MarkStageEnded();
                Patches.VictoryFlowGuard.MarkCompleted();
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[PnlVictory_OnVictory_Logging_Patch.Prefix] 예외 발생", "[PnlVictory_OnVictory_Logging_Patch.Prefix] 예외 발생", ex);
            }
        }

        public static void Postfix(PnlVictory __instance)
        {
            try
            {
                ModLogger.Verbose("🏆 [PnlVictory.OnVictory.Postfix] 실행 완료!");
                ResultTitleProbe.Arm();
                if (__instance != null && ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    LogVictoryDetails(__instance);
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[PnlVictory_OnVictory_Logging_Patch.Postfix] 예외 발생", "[PnlVictory_OnVictory_Logging_Patch.Postfix] 예외 발생", ex);
            }
        }

        private static void LogVictoryDetails(PnlVictory instance)
        {
            try
            {
                string uid = CustomPlaySession.Current.LastKnownMusicUid;
                ModLogger.Verbose($"📊 [PnlVictory.Diagnostics] 결과 패치 상세 진단 (UID={uid}):");

                var target = VictoryDataCache.ActiveTarget;
                if (target != null)
                {
                    int perfect = ModReflection.GetInt(target, "PerfectResult");
                    int great = ModReflection.GetInt(target, "GreatResult");
                    int miss = ModReflection.GetInt(target, "MissResult");
                    int score = ModReflection.GetInt(target, "Score");
                    int maxCombo = ModReflection.GetInt(target, "MaxCombo");
                    float acc = TryReadAccuracy(target);
                    bool fc = TryReadIsFullCombo(target);

                    ModLogger.Verbose($"   - [TargetRecord] Score={score}, MaxCombo={maxCombo}, Acc={acc * 100f:F2}%, Perfect={perfect}, Great={great}, Miss={miss}, FC={fc}");
                }
                else
                {
                    ModLogger.Verbose("   - [TargetRecord] VictoryDataCache.ActiveTarget가 null입니다.");
                }

                var curControls = ModReflection.GetValue(instance, "CurControls", silent: true);
                if (curControls != null)
                {
                    ModLogger.Verbose($"   - [CurControls] 발견됨: type={curControls.GetType().Name}");
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[PnlVictory_OnVictory_Logging_Patch.LogVictoryDetails] 예외 발생", "[PnlVictory_OnVictory_Logging_Patch.LogVictoryDetails] 예외 발생", ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static float TryReadAccuracy(TaskStageTarget target)
        {
            try { return target.GetAccuracy(); }
            catch { return 0f; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool TryReadIsFullCombo(TaskStageTarget target)
        {
            try { return target.IsFullCombo(); }
            catch { return false; }
        }
    }
}
