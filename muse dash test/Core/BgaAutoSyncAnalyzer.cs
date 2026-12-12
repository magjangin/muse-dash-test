using System;

namespace muse_dash_test
{
    public readonly struct BgaAutoSyncResult
    {
        public bool Success { get; }
        public float OffsetSeconds { get; }
        public float Confidence { get; }

        public BgaAutoSyncResult(bool success, float offsetSeconds, float confidence)
        {
            Success = success;
            OffsetSeconds = offsetSeconds;
            Confidence = confidence;
        }
    }

    /// <summary>
    /// BGM과 BGA의 오디오 트랙 파형을 정규화 교차상관(NCC)으로 비교해
    /// 두 파일의 길이나 시작 여백이 달라도 정확한 시간차(bgaOffsetSeconds)를 계산합니다.
    /// </summary>
    public static class BgaAutoSyncAnalyzer
    {
        public const int DefaultSampleRate = 8000;
        public const float DefaultMaxLagSeconds = 30f;
        public const float MinConfidence = 0.25f;

        /// <summary>
        /// BGM과 BGA 오디오 샘플을 비교해 <c>expectedVideoTime = masterTime + OffsetSeconds</c>에 쓸 오프셋(초)을 찾습니다.
        /// 양수면 BGA가 BGM보다 앞부분(인트로 등)이 더 길어 앞당겨 시작해야 함을 뜻합니다.
        /// </summary>
        public static BgaAutoSyncResult FindOffsetSeconds(
            float[] bgmSamples,
            float[] bgaSamples,
            int sampleRate = DefaultSampleRate,
            float maxLagSeconds = DefaultMaxLagSeconds)
        {
            if (bgmSamples == null || bgaSamples == null || sampleRate <= 0)
            {
                return new BgaAutoSyncResult(false, 0f, 0f);
            }

            // 최소 2초 이상 비교할 샘플이 있어야 신뢰할 수 있습니다.
            int minRequired = sampleRate * 2;
            if (bgmSamples.Length < minRequired || bgaSamples.Length < minRequired)
            {
                return new BgaAutoSyncResult(false, 0f, 0f);
            }

            // 1단계: 10ms(sampleRate / 100) 단위 에너지 엔벨로프로 ±maxLagSeconds 거친 탐색
            int blockSize = Math.Max(1, sampleRate / 100);
            float[] bgmEnv = BuildEnvelope(bgmSamples, blockSize);
            float[] bgaEnv = BuildEnvelope(bgaSamples, blockSize);
            if (bgmEnv.Length < 20 || bgaEnv.Length < 20)
            {
                return new BgaAutoSyncResult(false, 0f, 0f);
            }

            int maxCoarseLag = Math.Max(1, (int)Math.Round(maxLagSeconds * sampleRate / blockSize));
            int bestCoarseLag = FindBestLagNcc(bgmEnv, bgaEnv, -maxCoarseLag, maxCoarseLag, out float coarseConf);
            if (coarseConf < MinConfidence * 0.6f)
            {
                return new BgaAutoSyncResult(false, 0f, coarseConf);
            }

            // 2단계: 거친 탐색 위치 ±150ms 범위에서 원샘플 정밀 교차상관
            int centerFineLag = bestCoarseLag * blockSize;
            int refineRadius = (int)Math.Round(0.15f * sampleRate);
            int maxFineLag = (int)Math.Round(maxLagSeconds * sampleRate);
            int minLag = Math.Max(-maxFineLag, centerFineLag - refineRadius);
            int maxLag = Math.Min(maxFineLag, centerFineLag + refineRadius);

            int bestFineLag = FindBestLagNcc(bgmSamples, bgaSamples, minLag, maxLag, out float fineConf);
            if (fineConf < MinConfidence)
            {
                return new BgaAutoSyncResult(false, 0f, fineConf);
            }

            float offsetSeconds = bestFineLag / (float)sampleRate;
            return new BgaAutoSyncResult(true, offsetSeconds, fineConf);
        }

        private static float[] BuildEnvelope(float[] samples, int blockSize)
        {
            int count = samples.Length / blockSize;
            float[] env = new float[count];
            double mean = 0;

            for (int i = 0; i < count; i++)
            {
                int start = i * blockSize;
                double sum = 0;
                for (int j = 0; j < blockSize; j++)
                {
                    sum += Math.Abs(samples[start + j]);
                }
                float val = (float)(sum / blockSize);
                env[i] = val;
                mean += val;
            }

            // 평균을 빼서 무음/배경 노이즈 DC 성분을 제거합니다.
            if (count > 0)
            {
                float avg = (float)(mean / count);
                for (int i = 0; i < count; i++)
                {
                    env[i] -= avg;
                }
            }

            return env;
        }

        private static int FindBestLagNcc(float[] bgm, float[] bga, int minLag, int maxLag, out float bestConfidence)
        {
            int bestLag = 0;
            bestConfidence = -1f;

            // 최소 겹침 길이는 짧은 쪽의 35% 이상으로 제한해 끝자락 우연 일치를 막습니다.
            int minOverlap = Math.Max(10, Math.Min(bgm.Length, bga.Length) / 3);

            for (int lag = minLag; lag <= maxLag; lag++)
            {
                // bga[i + lag] 와 bgm[i] 비교
                int start = Math.Max(0, -lag);
                int end = Math.Min(bgm.Length, bga.Length - lag);
                int overlap = end - start;
                if (overlap < minOverlap)
                {
                    continue;
                }

                double dot = 0;
                double normA = 0;
                double normB = 0;
                for (int i = start; i < end; i++)
                {
                    float a = bgm[i];
                    float b = bga[i + lag];
                    dot += a * b;
                    normA += a * a;
                    normB += b * b;
                }

                double denom = Math.Sqrt(normA * normB);
                if (denom <= 1e-9)
                {
                    continue;
                }

                float ncc = (float)(dot / denom);
                if (ncc > bestConfidence)
                {
                    bestConfidence = ncc;
                    bestLag = lag;
                }
            }

            if (bestConfidence < 0f)
            {
                bestConfidence = 0f;
            }

            return bestLag;
        }
    }
}
