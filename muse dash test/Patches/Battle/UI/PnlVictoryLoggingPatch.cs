using MelonLoader;
using HarmonyLib;
using Il2Cpp;
using System;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace muse_dash_test.Patches.Battle.UI
{
    /// <summary>
    /// PnlVictory(결과 정산 화면)의 라이프사이클 및 주요 이벤트 콜백을 실시간으로 감시하고 진단 로그를 남기는 패치 클래스입니다.
    /// </summary>
    [HarmonyPatch]
    public static class PnlVictoryLoggingPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var methods = new List<MethodBase>();
            try
            {
                var type = typeof(PnlVictory);
                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (m.Name == "OnVictory" || m.Name == "Awake" || m.Name == "OnEnable" || m.Name == "Init" || m.Name == "Show" || m.Name == "SetResult")
                    {
                        // Il2CppInterop이 편의용으로 만든 순수 관리 C# params 래퍼 오버로드는 제외합니다(네이티브 메서드만 후킹).
                        var ps = m.GetParameters();
                        if (ps.Length > 0 && ps[ps.Length - 1].IsDefined(typeof(ParamArrayAttribute), false))
                        {
                            continue;
                        }
                        methods.Add(m);
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[PnlVictoryLoggingPatch] TargetMethods 탐색 중 예외: {ex}");
            }
            return methods;
        }

        public static void Prefix(MethodBase __originalMethod, PnlVictory __instance)
        {
            try
            {
                string methodName = __originalMethod != null ? __originalMethod.Name : "(unknown)";
                ModLogger.Msg($"🏆 [PnlVictory.{methodName}.Prefix] 호출됨! ActiveSelf={(__instance != null && __instance.gameObject != null ? __instance.gameObject.activeSelf.ToString() : "null")}");

                // Awake/Init은 씬 로드·프리워밍 시점에 호출될 수 있으므로, 실제 결과 화면 표시 메서드에서만 스테이지 종료 처리합니다.
                if (methodName == "OnVictory" || methodName == "OnEnable" || methodName == "Show" || methodName == "SetResult")
                {
                    HywStageManager.Instance?.MarkStageEnded();
                    Patches.VictoryFlowGuard.MarkCompleted();
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[PnlVictoryLoggingPatch.Prefix] 예외 발생: {ex}");
            }
        }

        public static void Postfix(MethodBase __originalMethod, PnlVictory __instance)
        {
            try
            {
                string methodName = __originalMethod != null ? __originalMethod.Name : "(unknown)";
                ModLogger.Msg($"🏆 [PnlVictory.{methodName}.Postfix] 실행 완료!");

                if (__instance != null && (methodName == "OnVictory" || methodName == "OnEnable" || methodName == "SetResult"))
                {
                    LogVictoryDetails(__instance);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[PnlVictoryLoggingPatch.Postfix] 예외 발생: {ex}");
            }
        }

        private static void LogVictoryDetails(PnlVictory instance)
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Info)) return;
            try
            {
                string uid = CustomPlaySession.Current.LastKnownMusicUid;

                ModLogger.Msg($"📊 [PnlVictory.Diagnostics] 결과 패치 상세 진단 (UID={uid}):");

                var target = VictoryDataCache.ActiveTarget;
                if (target != null)
                {
                    int perfect = ModReflection.GetInt(target, "PerfectResult");
                    int great = ModReflection.GetInt(target, "GreatResult");
                    int miss = ModReflection.GetInt(target, "MissResult");
                    int score = ModReflection.GetInt(target, "Score");
                    int maxCombo = ModReflection.GetInt(target, "MaxCombo");
                    float acc = target.GetAccuracy();
                    bool fc = target.IsFullCombo();

                    ModLogger.Msg($"   - [TargetRecord] Score={score}, MaxCombo={maxCombo}, Acc={acc * 100f:F2}%, Perfect={perfect}, Great={great}, Miss={miss}, FC={fc}");
                }
                else
                {
                    ModLogger.Warning("   - [TargetRecord] VictoryDataCache.ActiveTarget가 null입니다.");
                }

                var curControls = ModReflection.GetValue(instance, "CurControls", silent: true);
                if (curControls != null)
                {
                    ModLogger.Msg($"   - [CurControls] 발견됨: type={curControls.GetType().Name}");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[PnlVictoryLoggingPatch.LogVictoryDetails] 예외 발생: {ex}");
            }
        }
    }
}
