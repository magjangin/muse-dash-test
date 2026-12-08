using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using Il2CppAssets.Scripts.Database;
using Il2CppPeroPeroGames.GlobalDefines;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// OnGUI 매 프레임 문자열 할당을 없애기 위해 진단 완료 시 1회만 포맷해 두는 표시용 스냅샷입니다.
    /// </summary>
    internal sealed class AgingCurveDisplayData
    {
        public AgingCurveReport Report { get; }
        public Color AccentColor { get; }
        public string CollapsedSummaryText { get; }
        public string AgeHeaderText { get; }
        public string DiagnosisTitleText { get; }
        public string ReactionValueText { get; }
        public string PrecisionValueText { get; }
        public string StaminaValueText { get; }
        public string BurstMetricLabel { get; }
        public string BurstValueText { get; }
        public string DistributionText { get; }
        public string DoctorNoteText { get; }

        public AgingCurveDisplayData(AgingCurveReport report)
        {
            Report = report;
            AccentColor = ResolveAccentColor(report);

            FormatHeaderTexts(report, out string collapsed, out string ageHeader);
            CollapsedSummaryText = collapsed;
            AgeHeaderText = ageHeader;
            DiagnosisTitleText = report.DiagnosisTitle ?? string.Empty;

            ReactionValueText = string.Format(
                CultureInfo.InvariantCulture,
                "{0}점 (평균 {1})",
                report.ReactionScore,
                FormatSignedMs(report.MeanOffsetMs));

            PrecisionValueText = string.Format(
                CultureInfo.InvariantCulture,
                "{0}점 (UR {1:F0})",
                report.PrecisionScore,
                report.UnstableRate);

            StaminaValueText = string.Format(
                CultureInfo.InvariantCulture,
                "{0}점 ({1})",
                report.StaminaScore,
                FormatStaminaNote(report));

            BurstMetricLabel = report.UsedBurstMetric ? "고밀도처리" : "노트정확도";
            BurstValueText = report.UsedBurstMetric
                ? string.Format(CultureInfo.InvariantCulture, "{0}점 (연타 {1:F0}%)", report.BurstScore, report.BurstRatioOrAccuracy)
                : string.Format(CultureInfo.InvariantCulture, "{0}점 (정확도 {1:F1}%)", report.BurstScore, report.BurstRatioOrAccuracy);

            DistributionText = string.Format(
                CultureInfo.InvariantCulture,
                "타격 {0}개  |  빠름 {1} · 정박 {2} · 느림 {3}",
                report.SampleCount,
                report.EarlyCount,
                report.JustCount,
                report.LateCount);

            DoctorNoteText = $"소견: {report.DoctorNote}";
        }

        private static void FormatHeaderTexts(AgingCurveReport report, out string collapsed, out string ageHeader)
        {
            if (report.IsAutoPlayDetected)
            {
                collapsed = $"진단서: {report.AgeDisplay}";
                ageHeader = $"게임 피지컬 나이: {report.AgeDisplay}  [{report.RankGrade}]";
                return;
            }

            if (report.IsInsufficientSamples)
            {
                collapsed = "진단서: 측정 불가";
                ageHeader = "게임 피지컬 나이: 측정 불가";
                return;
            }

            collapsed = $"진단서: {report.AgeDisplay} ({report.RankGrade})";
            ageHeader = $"게임 피지컬 나이: {report.AgeDisplay}  [{report.RankGrade} · {report.OverallScore}점]";
        }

        private static string FormatSignedMs(float ms)
        {
            string sign = ms >= 0f ? "+" : string.Empty;
            return string.Format(CultureInfo.InvariantCulture, "{0}{1:F1}ms", sign, ms);
        }

        private static string FormatStaminaNote(AgingCurveReport report)
        {
            if (report.IsSpecialResult) return "-";
            if (report.SampleCount < AgingCurveAnalyzer.MinimumStaminaSamples) return "표본 소수";
            return $"후반 {FormatSignedMs(report.StaminaDeltaMs)}";
        }

        private static Color ResolveAccentColor(AgingCurveReport report)
        {
            if (report.IsAutoPlayDetected) return new Color(0.72f, 0.45f, 0.98f, 1f);
            if (report.IsInsufficientSamples) return new Color(0.62f, 0.66f, 0.72f, 1f);

            switch (report.RankGrade)
            {
                case "SSS": return new Color(1.0f, 0.82f, 0.20f, 1f);
                case "S": return new Color(0.25f, 0.88f, 0.82f, 1f);
                case "A": return new Color(0.35f, 0.88f, 0.42f, 1f);
                case "B": return new Color(0.96f, 0.82f, 0.28f, 1f);
                case "C": return new Color(0.98f, 0.56f, 0.22f, 1f);
                default: return new Color(0.94f, 0.30f, 0.30f, 1f);
            }
        }
    }

    /// <summary>
    /// 배틀 중 타격 오차 표본을 모으고, 클리어 시 에이징 커브 진단서를 생성·보관합니다.
    /// </summary>
    public static class AgingCurveSession
    {
        private const int MaxSampleCount = 20000;

        private static readonly List<AgingHitSample> samples = new List<AgingHitSample>(512);
        private static bool usedAutoPlay;
        private static bool usedForcePerfect;
        // 배틀 중 1회만 성급을 판별·로깅하고, 판이 끝날 때(ResetSession)까지 캐시를 유지합니다.
        private static bool? currentSongEligible;

        private static AgingCurveDisplayData currentDisplay;
        private static bool isCardVisible;
        private static bool isCardCollapsed;

        internal static bool IsRecordingEnabled => ModConfig.EnableAgingCurve && InputOverlay.enableAgingCurve;
        internal static bool HasAutoPlayUsed => usedAutoPlay;
        internal static bool IsCardVisible => isCardVisible && currentDisplay != null && IsRecordingEnabled;
        internal static bool IsCardCollapsed => isCardCollapsed;
        internal static AgingCurveDisplayData CurrentDisplay => currentDisplay;

        /// <summary>
        /// 현재 배틀에서 타격 표본을 수집·진단할 수 있는지 확인합니다.
        /// 비활성 상태거나 6성 초과 곡이면 표본만 비우고 <see cref="currentSongEligible"/> 캐시는 보존합니다.
        /// </summary>
        internal static bool ShouldCollectInCurrentBattle()
        {
            if (!IsRecordingEnabled || !IsCurrentSongEligible())
            {
                ClearRecordedSamples();
                return false;
            }
            return true;
        }

        internal static void MarkAutoPlayUsed()
        {
            if (!IsRecordingEnabled) return;
            usedAutoPlay = true;
        }

        internal static void RecordHit(
            float noteTimeSec,
            float offsetMs,
            byte resultCode,
            bool forcePerfectActive,
            bool autoPlayActive,
            bool skipEligibilityCheck = false)
        {
            if (!skipEligibilityCheck && !ShouldCollectInCurrentBattle()) return;

            if (autoPlayActive) usedAutoPlay = true;
            if (forcePerfectActive) usedForcePerfect = true;

            if (!float.IsFinite(noteTimeSec) || !float.IsFinite(offsetMs)) return;
            if (samples.Count >= MaxSampleCount) return;

            AgingHitGrade grade = ResolveHitGrade(offsetMs, resultCode, forcePerfectActive);
            samples.Add(new AgingHitSample(noteTimeSec, offsetMs, grade));
        }

        internal static void FinalizeOnVictory()
        {
            if (!ShouldCollectInCurrentBattle())
            {
                ResetSession();
                return;
            }

            if (ChartGimmickOverrideState.IsConfigAutoPlayEffective || TryReadGameAutoPlay()) usedAutoPlay = true;
            if (ModConfig.EnableForcePerfect && ForcePerfectState.Enabled) usedForcePerfect = true;

            TryReadVictoryMetrics(
                out int perfect,
                out int great,
                out int cool,
                out int miss,
                out float accuracy,
                out bool isFullCombo,
                out bool isAllPerfect);

            AgingCurveReport report = AgingCurveAnalyzer.Analyze(new AgingCurveInput
            {
                Samples = samples,
                TotalPerfect = perfect,
                TotalGreat = great,
                TotalCool = cool,
                TotalMiss = miss,
                Accuracy = accuracy,
                IsFullCombo = isFullCombo,
                IsAllPerfect = isAllPerfect,
                UsedAutoPlay = usedAutoPlay,
                UsedForcePerfect = usedForcePerfect,
            });

            currentDisplay = new AgingCurveDisplayData(report);
            isCardVisible = true;
            isCardCollapsed = false;

            string meanSign = report.MeanOffsetMs >= 0f ? "+" : string.Empty;
            ModLogger.Msg(string.Format(
                CultureInfo.InvariantCulture,
                "[AgingCurve] 진단 완료: {0} ({1}, {2}점) - {3} (표본={4}, 평균={5}{6:F1}ms, UR={7:F0})",
                report.AgeDisplay,
                report.RankGrade,
                report.OverallScore,
                report.DiagnosisTitle,
                report.SampleCount,
                meanSign,
                report.MeanOffsetMs,
                report.UnstableRate));
        }

        internal static void DismissCard() => isCardVisible = false;

        internal static void ToggleCollapsed()
        {
            if (currentDisplay == null) return;
            isCardCollapsed = !isCardCollapsed;
        }

        /// <summary>
        /// 배틀·씬이 바뀔 때 표본, 성급 캐시, 결과 카드 상태를 모두 초기화합니다.
        /// </summary>
        public static void ResetSession()
        {
            ClearRecordedSamples();
            currentSongEligible = null;
            currentDisplay = null;
            isCardVisible = false;
            isCardCollapsed = false;
            AgingCurveOverlay.ResetStyleCache();
        }

        /// <summary>
        /// 쌓인 타격 표본과 도핑 플래그만 비웁니다.
        /// 성급 캐시(<see cref="currentSongEligible"/>)는 건드리지 않아 7성 이상 곡에서 반복 조회·로그 스팸을 막습니다.
        /// </summary>
        private static void ClearRecordedSamples()
        {
            if (samples.Count > 0) samples.Clear();
            usedAutoPlay = false;
            usedForcePerfect = false;
        }

        private static bool IsCurrentSongEligible()
        {
            if (currentSongEligible.HasValue)
            {
                return currentSongEligible.Value;
            }

            TryReadCurrentBattleStarLevel(out string levelStr, out int numericLevel);
            bool eligible = AgingCurveAnalyzer.IsStarLevelEligible(levelStr, numericLevel, out int starLevel);
            currentSongEligible = eligible;

            if (!eligible)
            {
                string raw = !string.IsNullOrWhiteSpace(levelStr)
                    ? levelStr
                    : numericLevel.ToString(CultureInfo.InvariantCulture);
                ModLogger.Msg($"[AgingCurve] 난이도 '{raw}'({starLevel}성) — {AgingCurveAnalyzer.MaxAllowedStarLevel}성 이하 전용이라 이번 판 진단을 건너뜁니다.");
            }

            return eligible;
        }

        private static AgingHitGrade ResolveHitGrade(float offsetMs, byte resultCode, bool forcePerfectActive)
        {
            if (forcePerfectActive)
            {
                float abs = Math.Abs(offsetMs);
                if (abs <= 50f) return AgingHitGrade.Perfect;
                return abs <= 130f ? AgingHitGrade.Great : AgingHitGrade.Cool;
            }

            if (resultCode == (byte)TaskResult.Prefect) return AgingHitGrade.Perfect;
            return resultCode == (byte)TaskResult.Great ? AgingHitGrade.Great : AgingHitGrade.Cool;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryReadCurrentBattleStarLevel(out string levelStr, out int numericLevel)
        {
            levelStr = null;
            numericLevel = 0;

            try
            {
                var stage = GlobalDataBase.s_DbBattleStage;
                if (stage == null) return;

                levelStr = stage.selectMusicLevelStr;
                numericLevel = stage.selectedMusicLevel;

                if (string.IsNullOrWhiteSpace(levelStr) && numericLevel <= 0)
                {
                    var musicInfo = stage.selectedMusicInfo;
                    if (musicInfo != null)
                    {
                        switch (stage.selectedDifficulty)
                        {
                            case 1: levelStr = musicInfo.difficulty1; break;
                            case 2: levelStr = musicInfo.difficulty2; break;
                            case 3: levelStr = musicInfo.difficulty3; break;
                            case 4: levelStr = musicInfo.difficulty4; break;
                            case 5: levelStr = musicInfo.difficulty5; break;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[AgingCurve] 배틀 난이도 성급 조회 생략: {ex.GetType().Name}: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool TryReadGameAutoPlay()
        {
            try
            {
                var skill = GlobalDataBase.dbSkill;
                return skill != null && skill.isAutoPlay;
            }
            catch
            {
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryReadVictoryMetrics(
            out int perfect,
            out int great,
            out int cool,
            out int miss,
            out float accuracy,
            out bool isFullCombo,
            out bool isAllPerfect)
        {
            perfect = AccuracyMath.UnreadableJudgeCount;
            great = AccuracyMath.UnreadableJudgeCount;
            cool = AccuracyMath.UnreadableJudgeCount;
            miss = AccuracyMath.UnreadableJudgeCount;
            accuracy = float.NaN;
            isFullCombo = false;
            isAllPerfect = false;

            try
            {
                var target = Patches.VictoryDataCache.ActiveTarget;
                if (target == null) return;

                perfect = Patches.VictoryDataCache.ReadJudgeCount(target, "PerfectResult");
                cool = Patches.VictoryDataCache.ReadJudgeCount(target, "CoolResult");
                isAllPerfect = Patches.VictoryDataCache.IsAllPerfect(target, out isFullCombo, out great, out miss);
                accuracy = target.GetAccuracy();
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[AgingCurve] 결과 지표 조회 생략: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
