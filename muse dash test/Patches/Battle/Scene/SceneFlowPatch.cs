using HarmonyLib;
using System;
using System.Runtime.CompilerServices;

namespace muse_dash_test
{
    // SceneChangeController 후킹/로깅.
    // 씬 전환 실행부(ChangeScene/ChangeNote/SceneAnimationReset)를 가로채 호출 타이밍·순번·curScene 전후를
    // 기록한다. "투 톱 연타"(같은 tick에 여러 씬 토글)가 하드컷인지 ChangeNote로 고스트를 만드는지 실측용.
    // 배틀 도중(공식곡 포함) 씬이 바뀔 때마다 도는 자리라 Verbose에만 남긴다. Info로 두면 데스크톱에서
    // 연주 중에 콘솔·파일 쓰기가 끼어든다. 실측할 때는 LogLevel=Verbose로 켜면 된다.
    internal static class SceneFlowLog
    {
        private static int _seq;

        // frameCount/time을 같이 찍어 같은 프레임 내 연타인지, 프레임 분산인지 구분한다.
        public static string Stamp()
        {
            int frame = SafeAccess.Get(() => UnityEngine.Time.frameCount, 0, "SceneFlowLog.Stamp.frame");
            float time = SafeAccess.Get(() => UnityEngine.Time.time, 0f, "SceneFlowLog.Stamp.time");
            return $"#{++_seq} frame={frame} t={time:F3}";
        }

        // curScene은 il2cpp 바인딩상 static(전역 현재 씬)이라 타입명으로 접근한다.
        // 실패 시 반환하는 -888은 실제 씬 번호가 아니라 "curScene 읽기 실패"를 뜻하는
        // 센티널 값이다. 로그에서 -888이 보이면 게임 상태가 아니라 접근 실패로 해석한다.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static int SafeCurScene(Il2Cpp.SceneChangeController inst)
        {
            try { return Il2Cpp.SceneChangeController.curScene; }
            catch { return -888; }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.SceneChangeController), nameof(Il2Cpp.SceneChangeController.ChangeScene), new Type[] { typeof(int) })]
    public class SceneChangeController_ChangeScene_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);
        public static void Prefix(Il2Cpp.SceneChangeController __instance, ref int sceneInfo)
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
            try
            {
                ModLogger.Verbose($"[SceneFlow.ChangeScene] PRE  {SceneFlowLog.Stamp()}, sceneInfo={sceneInfo}, curScene={SceneFlowLog.SafeCurScene(__instance)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("SceneFlow.ChangeScene.Prefix", "[SceneFlow.ChangeScene] Prefix 예외", ex); }
        }

        public static void Postfix(Il2Cpp.SceneChangeController __instance, int sceneInfo)
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
            try
            {
                ModLogger.Verbose($"[SceneFlow.ChangeScene] POST {SceneFlowLog.Stamp()}, sceneInfo={sceneInfo}, curScene={SceneFlowLog.SafeCurScene(__instance)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("SceneFlow.ChangeScene.Postfix", "[SceneFlow.ChangeScene] Postfix 예외", ex); }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.SceneChangeController), nameof(Il2Cpp.SceneChangeController.ChangeNote), new Type[] { typeof(int) })]
    public class SceneChangeController_ChangeNote_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart;

        public static bool Prefix(Il2Cpp.SceneChangeController __instance, ref int sceneInfo)
        {
            try
            {
                if (!muse_dash_test.CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    return true; // 순정곡이면 원본 ChangeNote 실행 허용
                }

                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    ModLogger.Verbose($"[SceneFlow.ChangeNote]  PRE(SKIP) {SceneFlowLog.Stamp()}, sceneInfo={sceneInfo}, curScene={SceneFlowLog.SafeCurScene(__instance)}");
                }
                return false; // 커스텀곡일때만 원본 실행 차단
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("SceneFlow.ChangeNote.Prefix", "[SceneFlow.ChangeNote] Prefix 예외", ex);
                return true;
            }
        }

        public static void Postfix(Il2Cpp.SceneChangeController __instance, int sceneInfo)
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
            try
            {
                ModLogger.Verbose($"[SceneFlow.ChangeNote]  POST {SceneFlowLog.Stamp()}, sceneInfo={sceneInfo}, curScene={SceneFlowLog.SafeCurScene(__instance)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("SceneFlow.ChangeNote.Postfix", "[SceneFlow.ChangeNote] Postfix 예외", ex); }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.SceneChangeController), nameof(Il2Cpp.SceneChangeController.SceneAnimationReset), new Type[] { typeof(int) })]
    public class SceneChangeController_SceneAnimationReset_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);
        public static void Prefix(Il2Cpp.SceneChangeController __instance, ref int sceneInfo)
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
            try
            {
                ModLogger.Verbose($"[SceneFlow.AnimReset]   PRE  {SceneFlowLog.Stamp()}, sceneInfo={sceneInfo}, curScene={SceneFlowLog.SafeCurScene(__instance)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("SceneFlow.SceneAnimationReset", "[SceneFlow.SceneAnimationReset] Prefix 예외", ex); }
        }
    }
}
