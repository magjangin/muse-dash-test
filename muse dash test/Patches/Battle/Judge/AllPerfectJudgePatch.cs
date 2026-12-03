using System.Runtime.CompilerServices;
using System;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.UI;

namespace muse_dash_test.Patches
{
    public static class VictoryDataCache
    {
        public static Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget ActiveTarget { get; set; }
        public static Font PremiumFont { get; set; }
        public static bool AttemptedFontCache { get; set; }

        public static void ResetSession()
        {
            ActiveTarget = null;
            AttemptedFontCache = false;
        }

        /// <summary>
        /// 판정 수(<c>PerfectResult</c>/<c>GreatResult</c>/<c>MissResult</c> 등)를 리플렉션으로 읽습니다.
        /// 멤버를 못 찾으면 <see cref="AccuracyMath.UnreadableJudgeCount"/>(-1)를 돌려줍니다(0이면 AP로 오판됨).
        /// </summary>
        internal static int ReadJudgeCount(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget target, string memberName)
        {
            return ModReflection.GetInt(target, memberName, AccuracyMath.UnreadableJudgeCount);
        }

        /// <summary>
        /// 이번 결과가 ALL PERFECT인지 판정합니다. 배너·효과음 뮤트·기록 저장이 같은 판정을 쓰도록 한 곳에 둡니다
        /// (예전엔 세 곳에 따로 있었고 한 곳만 컴파일 타임 필드 접근이었습니다).
        /// </summary>
        internal static bool IsAllPerfect(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget target, out bool isFullCombo, out int great, out int miss)
        {
            isFullCombo = false;
            great = AccuracyMath.UnreadableJudgeCount;
            miss = AccuracyMath.UnreadableJudgeCount;
            if (target is null) return false;

            isFullCombo = TryReadIsFullCombo(target);
            great = ReadJudgeCount(target, "GreatResult");
            miss = ReadJudgeCount(target, "MissResult");
            int cool = ReadJudgeCount(target, "CoolResult");
            float trueAccuracy = TryReadTrueAccuracyNew(target);
            return AccuracyMath.IsAllPerfect(isFullCombo, great, miss, cool, trueAccuracy);
        }

        /// <summary>
        /// 이번 결과가 ALL GREAT(풀콤보 + Perfect 0 + Great 1 이상 + Miss 0 + Cool 0)인지 판정합니다.
        /// </summary>
        internal static bool IsAllGreat(
            Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget target,
            out bool isFullCombo,
            out int perfect,
            out int great,
            out int miss)
        {
            isFullCombo = false;
            perfect = AccuracyMath.UnreadableJudgeCount;
            great = AccuracyMath.UnreadableJudgeCount;
            miss = AccuracyMath.UnreadableJudgeCount;
            if (target is null) return false;

            isFullCombo = TryReadIsFullCombo(target);
            perfect = ReadJudgeCount(target, "PerfectResult");
            great = ReadJudgeCount(target, "GreatResult");
            miss = ReadJudgeCount(target, "MissResult");
            int cool = ReadJudgeCount(target, "CoolResult");
            return AccuracyMath.IsAllGreat(isFullCombo, perfect, great, miss, cool);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool TryReadIsFullCombo(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget target)
        {
            try
            {
                return target.IsFullCombo();
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[APMod] TaskStageTarget.IsFullCombo 호출 실패: {ex.GetType().Name}: {ex.Message}");
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static float TryReadTrueAccuracyNew(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget target)
        {
            try
            {
                return target.GetTrueAccuracyNew();
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[APMod] TaskStageTarget.GetTrueAccuracyNew 호출 실패: {ex.GetType().Name}: {ex.Message}");
                return float.NaN;
            }
        }

        internal static void RememberTarget(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget instance, string source)
        {
            if (instance is null) return;
            var current = ActiveTarget;
            if (current is not null && current.Pointer == instance.Pointer) return;
            ActiveTarget = instance;
            ModLogger.Verbose($"[APMod] {source}를 통해 TaskStageTarget 캐싱 완료. Pointer={instance.Pointer}");
        }
    }

    // 플레이 중 점수가 갱신될 때 TaskStageTarget 인스턴스를 캐싱합니다.
    [HarmonyPatch(typeof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget), nameof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget.AddScore),
        new Type[] { typeof(int), typeof(int), typeof(string), typeof(bool), typeof(float), typeof(byte) })]
    public class TaskStageTarget_AddScore_Patch
    {
        public static void Prefix(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget __instance)
        {
            try
            {
                // 커스텀 곡 기록 저장(TrySaveCustomRecord)과 AP 효과음(AllPerfectSound)은 EnableAPMod가 꺼져 있어도
                // ActiveTarget을 쓰므로, 게이트 앞에서 포인터 비교로 1회만 캐싱합니다.
                VictoryDataCache.RememberTarget(__instance, "AddScore");
                if (!ModConfig.EnableAPMod) return;

                // HUD에서 게임플레이용 꾸밈 폰트를 캐싱합니다.
                // AttemptedFontCache(순수 bool)를 먼저 검사해 캐싱 완료 후 매 타격 Unity op_Equality(IL2CPP) 호출을 막습니다.
                // 콜라보 HUD 필드(djmaxText/arkNightText)가 게임 업데이트로 바뀌더라도 위 RememberTarget 훅 전체가
                // JIT 실패로 제외되지 않도록 NoInlining 헬퍼로 분리합니다.
                if (!VictoryDataCache.AttemptedFontCache)
                {
                    TryCacheHudFont();
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod] AddScore Prefix 예외 발생: {ex}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryCacheHudFont()
        {
            try
            {
                if (VictoryDataCache.PremiumFont != null)
                {
                    VictoryDataCache.AttemptedFontCache = true;
                    return;
                }

                var battleInstance = Il2CppAssets.Scripts.UI.Panels.PnlBattle.instance;
                if (battleInstance != null && battleInstance.currentComps != null && battleInstance.currentComps.scoreValue != null)
                {
                    var scoreValue = battleInstance.currentComps.scoreValue;

                    // UI 컴포넌트가 아직 초기화되지 않았으면 타격마다 조회하지 않고 다음 기회로 미룹니다.
                    if (scoreValue.text == null && scoreValue.djmaxText == null && scoreValue.arkNightText == null)
                    {
                        return;
                    }

                    VictoryDataCache.AttemptedFontCache = true;
                    Font font = null;

                    ModLogger.Verbose($"[APMod.Debug.Font] HUD 폰트 캐싱 시도 시작 - textObj={scoreValue.text != null}, djmaxTextObj={scoreValue.djmaxText != null}, arkNightTextObj={scoreValue.arkNightText != null}");

                    if (scoreValue.text != null)
                    {
                        font = scoreValue.text.font;
                        if (font != null) ModLogger.Verbose($"[APMod.Debug.Font] 일반 폰트 획득 완료: '{font.name}'");
                    }
                    if (font == null && scoreValue.djmaxText != null)
                    {
                        font = scoreValue.djmaxText.font;
                        if (font != null) ModLogger.Verbose($"[APMod.Debug.Font] DJMAX 폰트 획득 완료: '{font.name}'");
                    }
                    if (font == null && scoreValue.arkNightText != null)
                    {
                        font = scoreValue.arkNightText.font;
                        if (font != null) ModLogger.Verbose($"[APMod.Debug.Font] 아크나이츠 폰트 획득 완료: '{font.name}'");
                    }

                    if (font != null)
                    {
                        VictoryDataCache.PremiumFont = font;
                        ModLogger.Verbose($"[APMod] 게임플레이 HUD에서 최종 메인 시그니처 폰트 캐싱 완료: '{font.name}'");
                    }
                    else
                    {
                        ModLogger.Warning("[APMod.Debug.Font] HUD 텍스트 컴포넌트들을 찾았으나 Font 리소스가 null 상태입니다.");
                    }
                }
            }
            catch (Exception ex)
            {
                VictoryDataCache.AttemptedFontCache = true;
                ModLogger.Verbose($"[APMod.Debug.Font] HUD 폰트 캐싱 생략: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    // 정확도를 물어볼 때 TaskStageTarget 인스턴스를 캐싱하고, 커스텀 곡이면 정확도를 덮어씁니다.
    [HarmonyPatch(typeof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget), nameof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget.GetAccuracy), new Type[0])]
    public class TaskStageTarget_GetAccuracy_Patch
    {
        public static void Postfix(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget __instance, ref float __result)
        {
            try
            {
                VictoryDataCache.RememberTarget(__instance, "GetAccuracy");

                // 아래 진단 로그는 게임 원래 값과 비교하려는 것이므로, 덮어쓰기 '전에' 받아 둡니다.
                float rawGetAccuracy = __result;

                if (CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    float accuracyNew = AccuracyCalculator.CalculateTrueAccuracyNew(__instance);
                    __result = (float)Math.Round(accuracyNew, 3);
                }

                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    LogVerboseAccuracyDetails(__instance, rawGetAccuracy);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod] GetAccuracy Postfix 예외 발생: {ex}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void LogVerboseAccuracyDetails(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget target, float rawGetAccuracy)
        {
            try
            {
                float rawGetTrueAccuracy = target.GetTrueAccuracy();
                float rawGetTrueAccuracyNew = target.GetTrueAccuracyNew();

                ModLogger.Verbose($"[APMod.Debug.Accuracy] " +
                                $"m_MusicCount={target.m_MusicCount}, " +
                                $"m_PerfectResult={target.m_PerfectResult}, " +
                                $"m_GreatResult={target.m_GreatResult}, " +
                                $"m_MissResult={target.m_MissResult}, " +
                                $"m_CoolResult={target.m_CoolResult}, " +
                                $"m_HitCount={target.m_HitCount}, " +
                                $"m_LongPressCount={target.m_LongPressCount}, " +
                                $"m_LongPressHitCount={target.m_LongPressHitCount}, " +
                                $"m_EnergyCount={target.m_EnergyCount}, " +
                                $"GetAccuracy()={rawGetAccuracy:F6}, " +
                                $"GetTrueAccuracy()={rawGetTrueAccuracy:F6}, " +
                                $"GetTrueAccuracyNew()={rawGetTrueAccuracyNew:F6}");
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[AllPerfectJudgePatch] TaskStageTarget 로그 예외: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget), nameof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget.GetTrueAccuracy), new Type[0])]
    public class TaskStageTarget_GetTrueAccuracy_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart;

        public static void Postfix(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget __instance, ref float __result)
        {
            try
            {
                if (CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    __result = AccuracyCalculator.CalculateTrueAccuracy(__instance);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod] GetTrueAccuracy Postfix 예외 발생: {ex}");
            }
        }
    }

    [HarmonyPatch(typeof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget), nameof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget.GetTrueAccuracyNew), new Type[0])]
    public class TaskStageTarget_GetTrueAccuracyNew_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart;

        public static void Postfix(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget __instance, ref float __result)
        {
            try
            {
                if (CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    __result = AccuracyCalculator.CalculateTrueAccuracyNew(__instance);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod] GetTrueAccuracyNew Postfix 예외 발생: {ex}");
            }
        }
    }

    // 풀콤보 여부를 확인할 때 TaskStageTarget 인스턴스를 캐싱합니다.
    [HarmonyPatch(typeof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget), nameof(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget.IsFullCombo), new Type[0])]
    public class TaskStageTarget_IsFullCombo_Patch
    {
        public static void Postfix(Il2CppAssets.Scripts.GameCore.HostComponent.TaskStageTarget __instance, bool __result)
        {
            try
            {
                VictoryDataCache.RememberTarget(__instance, "IsFullCombo");
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod] IsFullCombo Postfix 예외 발생: {ex}");
            }
        }
    }
}
