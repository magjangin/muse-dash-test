namespace muse_dash_test
{
    /// <summary>
    /// 기믹 차트 메서드 호출 진단 로그 출구입니다(<see cref="GimmickDiagGate"/>를 <see cref="ModLogger"/>에 연결).
    /// 기믹 차트(<c>ChartGimmickOverrideState.EvaluateForBattle</c>에서 판별)에 들어가면 설정과 관계없이 Info로 남고,
    /// 설정 <see cref="ModConfig.EnableQuizDiagnostics"/>가 켜져 있으면 모든 곡에서 남습니다.
    /// </summary>
    internal static class GimmickDiagLog
    {
        private static readonly GimmickDiagGate s_Gate = new GimmickDiagGate(line => ModLogger.Msg(line));

        /// <summary>false면 지금 줄은 버려지므로 호출 측이 문자열 조립을 건너뛰어도 됩니다.</summary>
        internal static bool IsCapturing
        {
            get
            {
                s_Gate.ForceAll = ModConfig.EnableQuizDiagnostics;
                return s_Gate.IsCapturing;
            }
        }

        internal static void Write(string line)
        {
            s_Gate.ForceAll = ModConfig.EnableQuizDiagnostics;
            s_Gate.Write(line);
        }

        /// <summary>한 판에 수천 번 불리는 메서드는 줄 대신 횟수만 셉니다(<see cref="GimmickDiagGate.Count"/>).</summary>
        internal static void Count(string name, string variant)
        {
            s_Gate.ForceAll = ModConfig.EnableQuizDiagnostics;
            s_Gate.Count(name, variant);
        }

        internal static void Decide(bool isGimmickChart, string uid)
        {
            s_Gate.ForceAll = ModConfig.EnableQuizDiagnostics;
            int buffered = s_Gate.BufferedCount;
            if (isGimmickChart)
            {
                ModLogger.Msg($"[GimmickDiag] 기믹 차트({uid ?? "unknown"}) — 기믹 메서드 호출 로그를 자동으로 기록합니다 (판별 전 {buffered}줄 포함).");
            }
            s_Gate.Decide(isGimmickChart);
        }

        internal static void OnBattleEnded()
        {
            s_Gate.ForceAll = ModConfig.EnableQuizDiagnostics;
            s_Gate.OnBattleEnded();
        }
    }
}
