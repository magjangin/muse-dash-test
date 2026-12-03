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

            if (report.IsAutoPlayDetected)
            {
                CollapsedSummaryText = $"진단서: {report.AgeDisplay}";
                AgeHeaderText = $"게임 피지컬 나이: {report.AgeDisplay}  [{report.RankGrade}]";
            }
            else if (report.IsInsufficientSamples)
            {
                CollapsedSummaryText = "진단서: 측정 불가";
                AgeHeaderText = "게임 피지컬 나이: 측정 불가";
            }
            else
            {
                CollapsedSummaryText = $"진단서: {report.AgeDisplay} ({report.RankGrade})";
                AgeHeaderText = $"게임 피지컬 나이: {report.AgeDisplay}  [{report.RankGrade} · {report.OverallScore}점]";
            }

            DiagnosisTitleText = report.DiagnosisTitle ?? string.Empty;

            string meanSign = report.MeanOffsetMs >= 0f ? "+" : string.Empty;
            ReactionValueText = string.Format(
                CultureInfo.InvariantCulture,
                "{0}점 (평균 {1}{2:F1}ms)",
                report.ReactionScore,
                meanSign,
                report.MeanOffsetMs);

            PrecisionValueText = string.Format(
                CultureInfo.InvariantCulture,
                "{0}점 (UR {1:F0})",
                report.PrecisionScore,
                report.UnstableRate);

            string staminaNote;
            if (report.IsSpecialResult)
            {
                staminaNote = "-";
            }
            else if (report.SampleCount < AgingCurveAnalyzer.MinimumStaminaSamples)
            {
                staminaNote = "표본 소수";
            }
            else
            {
                string deltaSign = report.StaminaDeltaMs >= 0f ? "+" : string.Empty;
                staminaNote = string.Format(CultureInfo.InvariantCulture, "후반 {0}{1:F1}ms", deltaSign, report.StaminaDeltaMs);
            }
            StaminaValueText = string.Format(
                CultureInfo.InvariantCulture,
                "{0}점 ({1})",
                report.StaminaScore,
                staminaNote);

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

        private static Color ResolveAccentColor(AgingCurveReport report)
        {
            if (report.IsAutoPlayDetected) return new Color(0.72f, 0.45f, 0.98f, 1f);
            if (report.IsInsufficientSamples) return new Color(0.62f, 0.66f, 0.72f, 1f);

            switch (report.RankGrade)
            {
                case "SSS":
                    return new Color(1.0f, 0.82f, 0.20f, 1f);
                case "S":
                    return new Color(0.25f, 0.88f, 0.82f, 1f);
                case "A":
                    return new Color(0.35f, 0.88f, 0.42f, 1f);
                case "B":
                    return new Color(0.96f, 0.82f, 0.28f, 1f);
                case "C":
                    return new Color(0.98f, 0.56f, 0.22f, 1f);
                default:
                    return new Color(0.94f, 0.30f, 0.30f, 1f);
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
        private static bool? currentSongEligible;

        private static AgingCurveDisplayData currentDisplay;
        private static bool isCardVisible;
        private static bool isCardCollapsed;

        internal static bool IsRecordingEnabled => ModConfig.EnableAgingCurve && InputOverlay.enableAgingCurve;
        internal static bool IsCardVisible => isCardVisible && currentDisplay != null && IsRecordingEnabled;
        internal static bool IsCardCollapsed => isCardCollapsed;
        internal static AgingCurveDisplayData CurrentDisplay => currentDisplay;

        /// <summary>
        /// 배틀 중 쌓인 표본과 도핑 플래그만 비웁니다. 기능이 꺼졌을 때 메모리 누적을 막기 위해 사용합니다.
        /// </summary>
        internal static void DiscardSamples()
        {
            if (samples.Count > 0) samples.Clear();
            usedAutoPlay = false;
            usedForcePerfect = false;
            currentSongEligible = null;
        }

        internal static bool IsCurrentSongEligible()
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
                string raw = !string.IsNullOrWhiteSpace(levelStr) ? levelStr : numericLevel.ToString(CultureInfo.InvariantCulture);
                ModLogger.Msg($"[AgingCurve] 난이도 '{raw}'({starLevel}성) — {AgingCurveAnalyzer.MaxAllowedStarLevel}성 이하 전용이라 이번 판 진단을 건너뜁니다.");
            }

            return eligible;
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
            bool autoPlayActive)
        {
            if (!IsRecordingEnabled)
            {
                DiscardSamples();
                return;
            }

            if (autoPlayActive) usedAutoPlay = true;
            if (forcePerfectActive) usedForcePerfect = true;

            if (!float.IsFinite(noteTimeSec) || !float.IsFinite(offsetMs)) return;
            if (samples.Count >= MaxSampleCount) return;

            AgingHitGrade grade;
            if (forcePerfectActive)
            {
                float abs = Math.Abs(offsetMs);
                if (abs <= 50f) grade = AgingHitGrade.Perfect;
                else if (abs <= 130f) grade = AgingHitGrade.Great;
                else grade = AgingHitGrade.Cool;
            }
            else if (resultCode == (byte)TaskResult.Prefect)
            {
                grade = AgingHitGrade.Perfect;
            }
            else if (resultCode == (byte)TaskResult.Great)
            {
                grade = AgingHitGrade.Great;
            }
            else
            {
                grade = AgingHitGrade.Cool;
            }

            samples.Add(new AgingHitSample(noteTimeSec, offsetMs, grade));
        }

        internal static void FinalizeOnVictory()
        {
            if (!IsRecordingEnabled || !IsCurrentSongEligible())
            {
                ResetSession();
                return;
            }

            if (InputOverlay.forceAutoPlay || TryReadGameAutoPlay())
            {
                usedAutoPlay = true;
            }
            if (ModConfig.EnableForcePerfect && ForcePerfectState.Enabled)
            {
                usedForcePerfect = true;
            }

            TryReadVictoryMetrics(
                out int perfect,
                out int great,
                out int cool,
                out int miss,
                out float accuracy,
                out bool isFullCombo,
                out bool isAllPerfect);

            var input = new AgingCurveInput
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
            };

            AgingCurveReport report = AgingCurveAnalyzer.Analyze(input);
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

        internal static void DismissCard()
        {
            isCardVisible = false;
        }

        internal static void ToggleCollapsed()
        {
            if (currentDisplay == null) return;
            isCardCollapsed = !isCardCollapsed;
        }

        public static void ResetSession()
        {
            DiscardSamples();
            currentDisplay = null;
            isCardVisible = false;
            isCardCollapsed = false;
            AgingCurveOverlay.ResetStyleCache();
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
