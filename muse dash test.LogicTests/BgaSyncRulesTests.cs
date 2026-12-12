using System;

namespace muse_dash_test.LogicTests
{
    public static class BgaSyncRulesTests
    {
        public static void ComputePlan_SameLength_Uses1xNonLooping()
        {
            var plan = BgaSyncRules.ComputePlan(masterTime: 60f, bgmDuration: 180f, videoDuration: 180.2f);
            Assert.True(!plan.IsLooping, "거의 같은 길이 BGA는 루프하지 않아야 합니다");
            Assert.True(!plan.IsRateScaled, "배율 동기화가 아니어야 합니다");
            Assert.True(Math.Abs(plan.BaseSpeed - 1f) < 0.0001f, $"Expected 1.0, got {plan.BaseSpeed}");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 60f) < 0.0001f, $"Expected 60.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputePlan_LongerBga_ScalesSpeedUp()
        {
            // BGM 100초, BGA 150초 -> 배율 1.5x, BGM 50초일 때 BGA 75초
            var plan = BgaSyncRules.ComputePlan(masterTime: 50f, bgmDuration: 100f, videoDuration: 150f);
            Assert.True(!plan.IsLooping, "비율 동기화 BGA는 루프하지 않아야 합니다");
            Assert.True(plan.IsRateScaled, "비율 동기화가 활성화되어야 합니다");
            Assert.True(Math.Abs(plan.BaseSpeed - 1.5f) < 0.0001f, $"Expected 1.5, got {plan.BaseSpeed}");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 75f) < 0.0001f, $"Expected 75.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputePlan_ShorterBga_ScalesSpeedDown()
        {
            // BGM 160초, BGA 120초 -> 배율 0.75x, BGM 80초일 때 BGA 60초
            var plan = BgaSyncRules.ComputePlan(masterTime: 80f, bgmDuration: 160f, videoDuration: 120f);
            Assert.True(!plan.IsLooping, "비율 동기화 BGA는 루프하지 않아야 합니다");
            Assert.True(plan.IsRateScaled, "비율 동기화가 활성화되어야 합니다");
            Assert.True(Math.Abs(plan.BaseSpeed - 0.75f) < 0.0001f, $"Expected 0.75, got {plan.BaseSpeed}");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 60f) < 0.0001f, $"Expected 60.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputePlan_VeryShortBga_LoopsAt1x()
        {
            // BGM 180초, BGA 15초 (25% 미만) -> 짧은 루프 영상으로 간주
            var plan = BgaSyncRules.ComputePlan(masterTime: 50f, bgmDuration: 180f, videoDuration: 15f);
            Assert.True(plan.IsLooping, "짧은 영상은 루프해야 합니다");
            Assert.True(!plan.IsRateScaled, "짧은 루프 영상은 배속을 바꾸지 않아야 합니다");
            Assert.True(Math.Abs(plan.BaseSpeed - 1f) < 0.0001f, $"Expected 1.0, got {plan.BaseSpeed}");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 5f) < 0.0001f, $"Expected 5.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputePlan_UnknownBgmDuration_FallsBackToLoop()
        {
            var plan = BgaSyncRules.ComputePlan(masterTime: 25f, bgmDuration: 0f, videoDuration: 20f);
            Assert.True(plan.IsLooping, "BGM 길이를 모르면 루프로 폴백해야 합니다");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 5f) < 0.0001f, $"Expected 5.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputeDriftCorrection_RateScaled_AdjustsAroundBaseSpeed()
        {
            // BaseSpeed = 1.5x, 기대 75.00초, 현재 75.05초(+0.05초 앞섬) -> 속도 1.5 - 0.06 = 1.44x
            var plan = BgaSyncRules.ComputePlan(masterTime: 50f, bgmDuration: 100f, videoDuration: 150f);
            var corr = BgaSyncRules.ComputeDriftCorrection(plan, currentVideoTime: 75.05f, videoDuration: 150f);
            Assert.True(corr.Kind == BgaDriftActionKind.AdjustSpeed, "작은 오차는 속도 조절이어야 합니다");
            Assert.True(Math.Abs(corr.TargetSpeed - 1.44f) < 0.001f, $"Expected 1.44, got {corr.TargetSpeed}");
        }

        public static void ComputeDriftCorrection_LargeError_SeeksAndRestoresBaseSpeed()
        {
            var plan = BgaSyncRules.ComputePlan(masterTime: 50f, bgmDuration: 100f, videoDuration: 150f);
            var corr = BgaSyncRules.ComputeDriftCorrection(plan, currentVideoTime: 73.0f, videoDuration: 150f);
            Assert.True(corr.Kind == BgaDriftActionKind.Seek, "큰 오차는 시크해야 합니다");
            Assert.True(Math.Abs(corr.TargetTime - 75f) < 0.0001f, $"Expected 75.0, got {corr.TargetTime}");
            Assert.True(Math.Abs(corr.TargetSpeed - 1.5f) < 0.0001f, $"Expected 1.5, got {corr.TargetSpeed}");
        }

        public static void ComputeDriftCorrection_EndedNonLooping_SkipsSeek()
        {
            var plan = BgaSyncRules.ComputePlan(masterTime: 100f, bgmDuration: 100f, videoDuration: 150f);
            var corr = BgaSyncRules.ComputeDriftCorrection(plan, currentVideoTime: 149.95f, videoDuration: 150f);
            Assert.True(corr.Kind == BgaDriftActionKind.Skip, "끝에 도달한 비루프 영상은 보정을 건너뛰어야 합니다");
        }
    }
}
