using System;

namespace muse_dash_test
{
    public readonly struct BgaSyncPlan
    {
        public bool IsLooping { get; }
        public float BaseSpeed { get; }
        public float ExpectedVideoTime { get; }
        public bool IsRateScaled { get; }
        public bool IsVideoEnded { get; }

        public BgaSyncPlan(bool isLooping, float baseSpeed, float expectedVideoTime, bool isRateScaled, bool isVideoEnded)
        {
            IsLooping = isLooping;
            BaseSpeed = baseSpeed;
            ExpectedVideoTime = expectedVideoTime;
            IsRateScaled = isRateScaled;
            IsVideoEnded = isVideoEnded;
        }
    }

    public enum BgaDriftActionKind
    {
        Skip,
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
    /// BGM과 BGA의 길이가 같거나 다를 때의 재생 모드(루프/비율 동기화)와 드리프트 보정량을 계산하는 순수 규칙입니다.
    /// </summary>
    public static class BgaSyncRules
    {
        public const float MinValidDuration = 0.5f;
        public const float SameDurationToleranceSeconds = 0.5f;
        public const float MinScaleRatio = 0.25f;
        public const float MaxScaleRatio = 4.0f;

        public const float VideoSeekThreshold = 0.5f;
        public const float VideoSpeedDeadband = 0.015f; // 15ms 이내 오차는 안정 유지
        public const float VideoSpeedGain = 1.2f;      // 오차 50ms -> 속도 ±6% 조절로 밀착 추종
        public const float VideoMaxSpeedDelta = 0.15f;
        public const float MinPlaybackSpeed = 0.1f;
        public const float MaxPlaybackSpeed = 4.5f;

        public static BgaSyncPlan ComputePlan(float masterTime, float bgmDuration, float videoDuration)
        {
            if (!float.IsFinite(videoDuration) || videoDuration <= MinValidDuration)
            {
                return new BgaSyncPlan(isLooping: true, baseSpeed: 1f, expectedVideoTime: 0f, isRateScaled: false, isVideoEnded: false);
            }

            float safeMaster = float.IsFinite(masterTime) && masterTime >= 0f ? masterTime : 0f;

            // BGM 전체 길이를 알 수 없으면 기존처럼 1:1 루프 재생으로 폴백합니다.
            if (!float.IsFinite(bgmDuration) || bgmDuration <= MinValidDuration)
            {
                return new BgaSyncPlan(
                    isLooping: true,
                    baseSpeed: 1f,
                    expectedVideoTime: safeMaster % videoDuration,
                    isRateScaled: false,
                    isVideoEnded: false);
            }

            float diff = Math.Abs(videoDuration - bgmDuration);
            if (diff <= SameDurationToleranceSeconds)
            {
                float expected = Math.Clamp(safeMaster, 0f, videoDuration);
                bool ended = expected >= videoDuration - 0.05f;
                return new BgaSyncPlan(isLooping: false, baseSpeed: 1f, expectedVideoTime: expected, isRateScaled: false, isVideoEnded: ended);
            }

            float ratio = videoDuration / bgmDuration;
            if (ratio < MinScaleRatio)
            {
                // BGM의 25% 미만인 짧은 영상은 반복 루프용 BGA로 보고 1:1 루프 재생합니다.
                return new BgaSyncPlan(
                    isLooping: true,
                    baseSpeed: 1f,
                    expectedVideoTime: safeMaster % videoDuration,
                    isRateScaled: false,
                    isVideoEnded: false);
            }

            if (ratio <= MaxScaleRatio)
            {
                // BGM과 BGA 길이가 다르면 재생 비율(videoDuration / bgmDuration)로 맞춰 처음과 끝을 동기화합니다.
                float expected = Math.Clamp(safeMaster * ratio, 0f, videoDuration);
                bool ended = expected >= videoDuration - 0.05f;
                return new BgaSyncPlan(isLooping: false, baseSpeed: ratio, expectedVideoTime: expected, isRateScaled: true, isVideoEnded: ended);
            }

            // 4배 초과로 긴 영상은 과도한 배속을 피하기 위해 1:1 속도로 재생하고 끝에서 멈춥니다.
            float clamped = Math.Clamp(safeMaster, 0f, videoDuration);
            bool videoEnded = clamped >= videoDuration - 0.05f;
            return new BgaSyncPlan(isLooping: false, baseSpeed: 1f, expectedVideoTime: clamped, isRateScaled: false, isVideoEnded: videoEnded);
        }

        public static BgaDriftCorrection ComputeDriftCorrection(BgaSyncPlan plan, float currentVideoTime, float videoDuration)
        {
            if (!float.IsFinite(videoDuration) || videoDuration <= MinValidDuration ||
                !float.IsFinite(currentVideoTime) || currentVideoTime < 0f ||
                !float.IsFinite(plan.ExpectedVideoTime))
            {
                return new BgaDriftCorrection(BgaDriftActionKind.Skip, 0f, 0f, 0f, plan.BaseSpeed);
            }

            if (plan.IsVideoEnded && currentVideoTime >= videoDuration - 0.15f)
            {
                return new BgaDriftCorrection(BgaDriftActionKind.Skip, 0f, 0f, plan.ExpectedVideoTime, plan.BaseSpeed);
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
                return new BgaDriftCorrection(BgaDriftActionKind.Seek, diff, absDiff, plan.ExpectedVideoTime, plan.BaseSpeed);
            }

            float speedOffset = absDiff <= VideoSpeedDeadband
                ? 0f
                : Math.Clamp(diff * VideoSpeedGain, -VideoMaxSpeedDelta, VideoMaxSpeedDelta);
            float targetSpeed = Math.Clamp(plan.BaseSpeed - speedOffset, MinPlaybackSpeed, MaxPlaybackSpeed);
            return new BgaDriftCorrection(BgaDriftActionKind.AdjustSpeed, diff, absDiff, plan.ExpectedVideoTime, targetSpeed);
        }
    }
}
