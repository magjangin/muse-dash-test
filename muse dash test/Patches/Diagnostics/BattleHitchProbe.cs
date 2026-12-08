using System;
using System.Text;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// 진단(관찰 전용): 배틀 중 50ms를 넘는 프레임 끊김(히치)을 세어 판이 끝날 때 요약 한 줄을 남깁니다.
    /// 끊긴 프레임마다 .NET(모드 쪽) GC와 게임(Il2Cpp) GC가 그 프레임에 돌았는지도 함께 기록해,
    /// 렉이 모드 할당 때문인지 게임 쪽 GC 때문인지, 아니면 GC와 무관한지 가를 수 있게 합니다.
    /// 끊김이 없던 판은 아무것도 남기지 않습니다. 게임 동작은 바꾸지 않습니다.
    /// </summary>
    internal static class BattleHitchProbe
    {
        private const float HitchSeconds = 0.05f;
        private const int MaxListed = 8;

        private static bool s_InStage;
        private static int s_SkipFrames;
        private static int s_Hitches;
        private static int s_WithManagedGc;
        private static int s_WithGameGc;
        private static float s_WorstMs;
        private static int s_LastManagedGc;
        private static int s_LastGameGc;
        private static readonly StringBuilder s_List = new StringBuilder(256);
        private static int s_Listed;

        /// <summary>MainMod.OnUpdate에서 매 프레임 부릅니다(static, 할당 없음).</summary>
        internal static void Update(bool inStage)
        {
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

            if (s_Listed < MaxListed)
            {
                s_Listed++;
                float songTime = SafeSongTime();
                if (s_List.Length > 0) s_List.Append(", ");
                s_List.Append(songTime.ToString("F1")).Append("s ").Append(ms.ToString("F0")).Append("ms");
                if (managedRan) s_List.Append("(.NET GC)");
                if (gameRan) s_List.Append("(게임 GC)");
            }
        }

        private static void Begin()
        {
            s_Hitches = 0;
            s_WithManagedGc = 0;
            s_WithGameGc = 0;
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
            ModLogger.Msg($"[HitchProbe] 배틀 중 끊김(>{HitchSeconds * 1000f:F0}ms) {s_Hitches}회, 최대 {s_WorstMs:F0}ms " +
                          $"(.NET GC 동반 {s_WithManagedGc}회, 게임 GC 동반 {s_WithGameGc}회) — {s_List}{more}");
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
