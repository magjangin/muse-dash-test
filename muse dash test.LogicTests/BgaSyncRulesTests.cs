using System;

namespace muse_dash_test.LogicTests
{
    public static class BgaSyncRulesTests
    {
        public static void ComputePlan_DifferentLengthBga_Keeps1xNonLooping()
        {
            // BGM 100초, BGA 150초라도 배속을 비틀지 않고 1:1 비루프로 재생합니다.
            var plan = BgaSyncRules.ComputePlan(masterTime: 50f, bgmDuration: 100f, videoDuration: 150f);
            Assert.True(!plan.IsLooping, "일반 길이 BGA는 루프하지 않아야 합니다");
            Assert.True(!plan.ShouldWait, "대기 상태가 아니어야 합니다");
            Assert.True(Math.Abs(plan.BaseSpeed - 1f) < 0.0001f, $"Expected 1.0, got {plan.BaseSpeed}");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 50f) < 0.0001f, $"Expected 50.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputePlan_ShorterBga_StopsAtEndWithoutLoopJump()
        {
            // BGM 160초, BGA 120초 -> 130초 시점에도 0초로 튀지 않고 끝(120초)에서 멈춥니다.
            var plan = BgaSyncRules.ComputePlan(masterTime: 130f, bgmDuration: 160f, videoDuration: 120f);
            Assert.True(!plan.IsLooping, "일반 BGA가 BGM보다 짧아도 루프 점프하지 않아야 합니다");
            Assert.True(plan.IsVideoEnded, "영상 끝 도달 상태여야 합니다");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 120f) < 0.0001f, $"Expected 120.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputePlan_PositiveOffset_SkipsIntro()
        {
            // BGA에 3초 인트로가 있어 bgaOffsetSeconds = +3.0f -> BGM 10초일 때 BGA 13초
            var plan = BgaSyncRules.ComputePlan(masterTime: 10f, bgmDuration: 180f, videoDuration: 183f, bgaOffsetSeconds: 3f);
            Assert.True(!plan.ShouldWait, "양수 오프셋은 대기하지 않아야 합니다");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 13f) < 0.0001f, $"Expected 13.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputePlan_NegativeOffset_WaitsUntilOffsetReached()
        {
            // BGA가 BGM보다 2초 늦게 시작 (bgaOffsetSeconds = -2.0f)
            var waiting = BgaSyncRules.ComputePlan(masterTime: 1.5f, bgmDuration: 180f, videoDuration: 178f, bgaOffsetSeconds: -2f);
            Assert.True(waiting.ShouldWait, "오프셋 도달 전에는 대기해야 합니다");
            Assert.True(Math.Abs(waiting.ExpectedVideoTime - 0f) < 0.0001f, $"Expected 0.0, got {waiting.ExpectedVideoTime}");

            var playing = BgaSyncRules.ComputePlan(masterTime: 5.0f, bgmDuration: 180f, videoDuration: 178f, bgaOffsetSeconds: -2f);
            Assert.True(!playing.ShouldWait, "오프셋 도달 후에는 재생해야 합니다");
            Assert.True(Math.Abs(playing.ExpectedVideoTime - 3f) < 0.0001f, $"Expected 3.0, got {playing.ExpectedVideoTime}");
        }

        public static void ComputePlan_VeryShortBga_LoopsAt1x()
        {
            // BGM 180초, BGA 15초 (25% 미만) -> 짧은 루프 영상으로 간주
            var plan = BgaSyncRules.ComputePlan(masterTime: 50f, bgmDuration: 180f, videoDuration: 15f);
            Assert.True(plan.IsLooping, "짧은 영상은 루프해야 합니다");
            Assert.True(Math.Abs(plan.BaseSpeed - 1f) < 0.0001f, $"Expected 1.0, got {plan.BaseSpeed}");
            Assert.True(Math.Abs(plan.ExpectedVideoTime - 5f) < 0.0001f, $"Expected 5.0, got {plan.ExpectedVideoTime}");
        }

        public static void ComputePlan_LoopOverride_RespectsExplicitSetting()
        {
            var forcedNoLoop = BgaSyncRules.ComputePlan(masterTime: 20f, bgmDuration: 180f, videoDuration: 15f, loopOverride: false);
            Assert.True(!forcedNoLoop.IsLooping, "명시적 false면 짧은 영상도 루프하지 않아야 합니다");

            var forcedLoop = BgaSyncRules.ComputePlan(masterTime: 150f, bgmDuration: 180f, videoDuration: 120f, loopOverride: true);
            Assert.True(forcedLoop.IsLooping, "명시적 true면 긴 영상도 루프해야 합니다");
            Assert.True(Math.Abs(forcedLoop.ExpectedVideoTime - 30f) < 0.0001f, $"Expected 30.0, got {forcedLoop.ExpectedVideoTime}");
        }

        public static void ComputeDriftCorrection_AdjustsAround1xAndSeeksOnLargeError()
        {
            var plan = BgaSyncRules.ComputePlan(masterTime: 50f, bgmDuration: 180f, videoDuration: 183f, bgaOffsetSeconds: 3f);
            var corr = BgaSyncRules.ComputeDriftCorrection(plan, currentVideoTime: 53.05f, videoDuration: 183f);
            Assert.True(corr.Kind == BgaDriftActionKind.AdjustSpeed, "작은 오차는 속도 조절이어야 합니다");
            Assert.True(Math.Abs(corr.TargetSpeed - 0.94f) < 0.001f, $"Expected 0.94, got {corr.TargetSpeed}");

            var seekCorr = BgaSyncRules.ComputeDriftCorrection(plan, currentVideoTime: 51.0f, videoDuration: 183f);
            Assert.True(seekCorr.Kind == BgaDriftActionKind.Seek, "큰 오차는 시크해야 합니다");
            Assert.True(Math.Abs(seekCorr.TargetTime - 53f) < 0.0001f, $"Expected 53.0, got {seekCorr.TargetTime}");
            Assert.True(Math.Abs(seekCorr.TargetSpeed - 1f) < 0.0001f, $"Expected 1.0, got {seekCorr.TargetSpeed}");
        }

        public static void ComputeDriftCorrection_EndedNonLooping_SkipsSeek()
        {
            var plan = BgaSyncRules.ComputePlan(masterTime: 150f, bgmDuration: 160f, videoDuration: 120f);
            var corr = BgaSyncRules.ComputeDriftCorrection(plan, currentVideoTime: 119.95f, videoDuration: 120f);
            Assert.True(corr.Kind == BgaDriftActionKind.Skip, "끝에 도달한 비루프 영상은 보정을 건너뛰어야 합니다");
        }

        public static void ManifestLoader_ParsesSecondsAndMilliseconds()
        {
            double? ms = HwaManifestLoader.TryParseNullableSeconds("-51ms");
            double? sec = HwaManifestLoader.TryParseNullableSeconds("2.5s");
            double? plain = HwaManifestLoader.TryParseNullableSeconds("1.25");
            Assert.True(ms.HasValue && Math.Abs(ms.Value - (-0.051)) < 0.0001, $"Expected -0.051, got {ms}");
            Assert.True(sec.HasValue && Math.Abs(sec.Value - 2.5) < 0.0001, $"Expected 2.5, got {sec}");
            Assert.True(plain.HasValue && Math.Abs(plain.Value - 1.25) < 0.0001, $"Expected 1.25, got {plain}");
        }
    }
}
