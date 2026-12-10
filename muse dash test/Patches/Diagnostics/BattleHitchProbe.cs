using System;
using System.Text;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// 진단(관찰 전용): 배틀 중 50ms를 넘는 프레임 끊김(히치)을 세어 판이 끝날 때 요약 한 줄을 남깁니다.
    /// 끊긴 프레임마다 .NET(모드 쪽) GC와 게임(Il2Cpp) GC가 그 프레임에 돌았는지, 그리고 직전 프레임에
    /// FeatureGuard로 돈 모드 작업 시간(총합·가장 오래 걸린 기능)을 함께 기록해 원인을 가를 수 있게 합니다.
    /// Harmony 패치 본문(노트 생성·판정 훅 등)은 FeatureGuard 밖이라 이 집계에 들어가지 않습니다.
    /// 끊김이 없던 판은 아무것도 남기지 않습니다. 게임 동작은 바꾸지 않습니다.
    /// 로그 레벨이 Verbose일 때만 계측·기록합니다(2026-12-10 사용자 요청으로 평소 로그에서 뺌. 실측 요약에서 모드 작업 동반은
    /// 늘 0회였고, 큰 끊김은 배틀 시작 직후 게임 GC·로딩이었음).
    /// </summary>
    internal static class BattleHitchProbe
    {
        private const float HitchSeconds = 0.05f;
        private const int MaxListed = 8;
        /// <summary>끊긴 프레임에서 모드 작업(FeatureGuard 집계)이 이 이상이면 '모드 작업 동반'으로 셉니다.</summary>
        private const double ModHeavyMs = 10.0;

        private static bool s_InStage;
        private static int s_SkipFrames;
        private static int s_Hitches;
        private static int s_WithManagedGc;
        private static int s_WithGameGc;
        private static int s_WithModHeavy;
        private static float s_WorstMs;
        private static int s_LastManagedGc;
        private static int s_LastGameGc;
        private static readonly StringBuilder s_List = new StringBuilder(256);
        private static int s_Listed;

        /// <summary>MainMod.OnUpdate에서 매 프레임 부릅니다(static, 할당 없음).</summary>
        internal static void Update(bool inStage)
        {
            // 직전 프레임(OnUpdate·OnGUI)에 FeatureGuard로 돈 모드 작업 시간. 매 프레임 꺼내 비웁니다.
            FeatureGuard.TakeFrameTiming(out double modTotalMs, out double modMaxMs, out string modMaxFeature);

            // Verbose가 아니면 계측하지 않습니다. 배틀 중에 Verbose로 바꾸면 다음 프레임부터 새 판으로 셉니다.
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
            {
                s_InStage = false;
                return;
            }

            if (inStage != s_InStage)
            {
                if (inStage) Begin();
                else Report();
                s_InStage = inStage;
                return;
            }
            if (!inStage) return;

            int managedGc = GC.CollectionCount(0);
            int gameGc = Il2CppSystem.GC.CollectionCount(0);
            bool managedRan = managedGc != s_LastManagedGc;
            bool gameRan = gameGc != s_LastGameGc;
            s_LastManagedGc = managedGc;
            s_LastGameGc = gameGc;

            // 배틀 진입 직후 몇 프레임은 로딩 잔여라 셈에서 뺍니다.
            if (s_SkipFrames > 0)
            {
                s_SkipFrames--;
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= HitchSeconds) return;

            float ms = dt * 1000f;
            s_Hitches++;
            if (managedRan) s_WithManagedGc++;
            if (gameRan) s_WithGameGc++;
            if (ms > s_WorstMs) s_WorstMs = ms;
            if (modTotalMs >= ModHeavyMs) s_WithModHeavy++;

            if (s_Listed < MaxListed)
            {
                s_Listed++;
                float songTime = SafeSongTime();
                if (s_List.Length > 0) s_List.Append(", ");
                s_List.Append(songTime.ToString("F1")).Append("s ").Append(ms.ToString("F0")).Append("ms");
                if (managedRan) s_List.Append("(.NET GC)");
                if (gameRan) s_List.Append("(게임 GC)");
                s_List.Append("[모드 ").Append(modTotalMs.ToString("F1")).Append("ms");
                if (modMaxFeature != null && modMaxMs >= 1.0)
                {
                    s_List.Append(", 최대 ").Append(modMaxFeature).Append(' ').Append(modMaxMs.ToString("F1")).Append("ms");
                }
                s_List.Append(']');
            }
        }

        private static void Begin()
        {
            s_Hitches = 0;
            s_WithManagedGc = 0;
            s_WithGameGc = 0;
            s_WithModHeavy = 0;
            s_WorstMs = 0f;
            s_Listed = 0;
            s_List.Clear();
            s_SkipFrames = 30;
            s_LastManagedGc = GC.CollectionCount(0);
            s_LastGameGc = Il2CppSystem.GC.CollectionCount(0);
        }

        private static void Report()
        {
            if (s_Hitches == 0) return;
            string more = s_Hitches > s_Listed ? $" 외 {s_Hitches - s_Listed}건" : "";
            ModLogger.Verbose($"[HitchProbe] 배틀 중 끊김(>{HitchSeconds * 1000f:F0}ms) {s_Hitches}회, 최대 {s_WorstMs:F0}ms " +
                          $"(.NET GC 동반 {s_WithManagedGc}회, 게임 GC 동반 {s_WithGameGc}회, 모드 작업 {ModHeavyMs:F0}ms 이상 동반 {s_WithModHeavy}회) — {s_List}{more}");
        }

        private static float SafeSongTime()
        {
            try
            {
                var sbc = Il2CppFormulaBase.StageBattleComponent.instance;
                return sbc == null ? -1f : sbc.timeFromMusicStart;
            }
            catch
            {
                return -1f;
            }
        }
    }
}
