using System;

namespace muse_dash_test.LogicTests
{
    public static class BgaAutoSyncAnalyzerTests
    {
        private static float[] BuildBeatSignal(int sampleRate, float durationSeconds)
        {
            int len = (int)(sampleRate * durationSeconds);
            float[] buf = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sampleRate;
                // 비주기적 리듬 엔벨로프(박자 펄스 + 다중 고조파)로 단일 주기 오탐을 막습니다.
                float pulse = (MathF.Sin(t * 2.1f) > 0.35f ? 1f : 0.15f) * (MathF.Sin(t * 0.73f) > -0.2f ? 1f : 0.25f);
                buf[i] = pulse * (0.5f * MathF.Sin(2f * MathF.PI * 220f * t) + 0.3f * MathF.Sin(2f * MathF.PI * 337f * t) + 0.2f * MathF.Sin(2f * MathF.PI * 511f * t));
            }
            return buf;
        }

        public static void FindOffsetSeconds_PositiveIntroInBga_ReturnsPositiveOffset()
        {
            int sr = 8000;
            float[] bgm = BuildBeatSignal(sr, 12f);
            // BGA 앞에 2.5초 인트로(무음)가 붙어 총 14.5초 -> 오프셋 +2.500초
            int introSamples = (int)(sr * 2.5f);
            float[] bga = new float[introSamples + bgm.Length];
            Array.Copy(bgm, 0, bga, introSamples, bgm.Length);

            var res = BgaAutoSyncAnalyzer.FindOffsetSeconds(bgm, bga, sr, maxLagSeconds: 10f);
            Assert.True(res.Success, $"자동 싱크가 성공해야 합니다 (confidence={res.Confidence})");
            Assert.True(Math.Abs(res.OffsetSeconds - 2.5f) < 0.005f, $"Expected +2.500s, got {res.OffsetSeconds}");
        }

        public static void FindOffsetSeconds_DelayedBgaBy51ms_ReturnsNegativeOffset()
        {
            int sr = 8000;
            float[] bga = BuildBeatSignal(sr, 12f);
            // BGM 앞에 0.051초 먼저 시작된 구간이 있음 -> BGA가 51ms 늦게 시작해야 함 (-0.051s)
            int leadSamples = (int)Math.Round(sr * 0.051f);
            float[] bgm = new float[leadSamples + bga.Length];
            Array.Copy(bga, 0, bgm, leadSamples, bga.Length);

            var res = BgaAutoSyncAnalyzer.FindOffsetSeconds(bgm, bga, sr, maxLagSeconds: 10f);
            Assert.True(res.Success, $"51ms 오차 자동 싱크가 성공해야 합니다 (confidence={res.Confidence})");
            Assert.True(Math.Abs(res.OffsetSeconds - (-0.051f)) < 0.002f, $"Expected -0.051s, got {res.OffsetSeconds}");
        }

        public static void FindOffsetSeconds_UnrelatedSignals_ReturnsFalse()
        {
            int sr = 8000;
            float[] bgm = BuildBeatSignal(sr, 10f);
            float[] bga = new float[sr * 10]; // 완전 무음 BGA

            var res = BgaAutoSyncAnalyzer.FindOffsetSeconds(bgm, bga, sr, maxLagSeconds: 5f);
            Assert.True(!res.Success, "무음/무관한 신호는 실패(false)를 반환해야 합니다");
        }
    }
}
