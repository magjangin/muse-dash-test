using System;

namespace muse_dash_test
{
    public readonly struct BgaSyncPlan
    {
        public bool IsLooping { get; }
        public float BaseSpeed { get; }
        public float ExpectedVideoTime { get; }
        public bool ShouldWait { get; }
        public bool IsVideoEnded { get; }

        public BgaSyncPlan(bool isLooping, float baseSpeed, float expectedVideoTime, bool shouldWait, bool isVideoEnded)
        {
            IsLooping = isLooping;
            BaseSpeed = baseSpeed;
            ExpectedVideoTime = expectedVideoTime;
            ShouldWait = shouldWait;
            IsVideoEnded = isVideoEnded;
        }
    }

    public enum BgaDriftActionKind
    {
        Skip,
        WaitAtStart,
        Seek,
        AdjustSpeed,
    }

    public readonly struct BgaDriftCorrection
    {
        public BgaDriftActionKind Kind { get; }
        public float Diff { get; }
        public float AbsDiff { get; }
        public float TargetTime { get; }
        public float TargetSpeed { get; }

        public BgaDriftCorrection(BgaDriftActionKind kind, float diff, float absDiff, float targetTime, float targetSpeed)
        {
            Kind = kind;
            Diff = diff;
            AbsDiff = absDiff;
            TargetTime = targetTime;
            TargetSpeed = targetSpeed;
        }
    }

    /// <summary>
    /// 리듬게임 표준 방식(1:1 원속도 + 시작 오프셋 + 끝 도달 시 정지/루프 분리)으로
    /// BGM과 BGA 길이가 달라도 동기화 계획을 계산하는 순수 규칙입니다.
    /// </summary>
    public static class BgaSyncRules
    {
        public const float MinValidDuration = 0.5f;
        public const float ShortLoopRatioThreshold = 0.25f;

        public const float VideoSeekThreshold = 0.5f;
        public const float VideoSpeedDeadband = 0.015f; // 15ms 이내 오차는 안정 유지
        public const float VideoSpeedGain = 1.2f;      // 오차 50ms -> 속도 ±6% 조절로 밀착 추종
        public const float VideoMaxSpeedDelta = 0.15f;

        public static bool ResolveLooping(float bgmDuration, float videoDuration, bool? loopOverride)
        {
            if (loopOverride.HasValue)
            {
                return loopOverride.Value;
            }

            // BGM 길이를 알 수 없으면 기존처럼 짧은 루프 폴백을 허용합니다.
            if (!float.IsFinite(bgmDuration) || bgmDuration <= MinValidDuration)
            {
                return true;
            }

            if (!float.IsFinite(videoDuration) || videoDuration <= MinValidDuration)
            {
                return false;
            }

            // BGM의 25% 미만인 짧은 영상만 반복 루프 배경(BGA)으로 보고, 일반 길이는 루프하지 않습니다.
            return (videoDuration / bgmDuration) < ShortLoopRatioThreshold;
        }

        public static BgaSyncPlan ComputePlan(
            float masterTime,
            float bgmDuration,
            float videoDuration,
            float bgaOffsetSeconds = 0f,
            bool? loopOverride = null)
        {
            bool isLooping = ResolveLooping(bgmDuration, videoDuration, loopOverride);
            if (!float.IsFinite(videoDuration) || videoDuration <= MinValidDuration)
            {
                return new BgaSyncPlan(isLooping, baseSpeed: 1f, expectedVideoTime: 0f, shouldWait: false, isVideoEnded: false);
            }

            float safeMaster = float.IsFinite(masterTime) && masterTime >= 0f ? masterTime : 0f;
            float safeOffset = float.IsFinite(bgaOffsetSeconds) ? bgaOffsetSeconds : 0f;
            float timelineTime = safeMaster + safeOffset;

            // 음수 오프셋(BGA가 BGM보다 늦게 시작)으로 아직 시작 시각이 안 됐으면 첫 프레임에서 대기합니다.
            if (timelineTime < 0f)
            {
                return new BgaSyncPlan(isLooping, baseSpeed: 1f, expectedVideoTime: 0f, shouldWait: true, isVideoEnded: false);
            }

            if (isLooping)
            {
                return new BgaSyncPlan(
                    isLooping: true,
                    baseSpeed: 1f,
                    expectedVideoTime: timelineTime % videoDuration,
                    shouldWait: false,
                    isVideoEnded: false);
            }

            float clamped = Math.Clamp(timelineTime, 0f, videoDuration);
            bool ended = timelineTime >= videoDuration - 0.05f;
            return new BgaSyncPlan(isLooping: false, baseSpeed: 1f, expectedVideoTime: clamped, shouldWait: false, isVideoEnded: ended);
        }

        public static BgaDriftCorrection ComputeDriftCorrection(BgaSyncPlan plan, float currentVideoTime, float videoDuration)
        {
            if (plan.ShouldWait)
            {
                return new BgaDriftCorrection(BgaDriftActionKind.WaitAtStart, 0f, 0f, 0f, 1f);
            }

            if (!float.IsFinite(videoDuration) || videoDuration <= MinValidDuration ||
                !float.IsFinite(currentVideoTime) || currentVideoTime < 0f ||
                !float.IsFinite(plan.ExpectedVideoTime))
            {
                return new BgaDriftCorrection(BgaDriftActionKind.Skip, 0f, 0f, 0f, 1f);
            }

            if (plan.IsVideoEnded && currentVideoTime >= videoDuration - 0.15f)
            {
                return new BgaDriftCorrection(BgaDriftActionKind.Skip, 0f, 0f, plan.ExpectedVideoTime, 1f);
            }

            float diff = currentVideoTime - plan.ExpectedVideoTime; // + : 영상이 앞섬
            if (plan.IsLooping)
            {
                if (diff > videoDuration * 0.5f) diff -= videoDuration;
                else if (diff < -videoDuration * 0.5f) diff += videoDuration;
            }

            float absDiff = Math.Abs(diff);
            if (absDiff > VideoSeekThreshold)
            {
                return new BgaDriftCorrection(BgaDriftActionKind.Seek, diff, absDiff, plan.ExpectedVideoTime, 1f);
            }

            float targetSpeed = absDiff <= VideoSpeedDeadband
                ? 1f
                : 1f - Math.Clamp(diff * VideoSpeedGain, -VideoMaxSpeedDelta, VideoMaxSpeedDelta);
            return new BgaDriftCorrection(BgaDriftActionKind.AdjustSpeed, diff, absDiff, plan.ExpectedVideoTime, targetSpeed);
        }
    }
}
