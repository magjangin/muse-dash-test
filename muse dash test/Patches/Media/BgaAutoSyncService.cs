using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using MelonLoader.Utils;

namespace muse_dash_test
{
    /// <summary>
    /// FFmpeg로 BGM(.ogg)과 BGA(.mp4)의 오디오 트랙을 백그라운드에서 추출·비교해
    /// 곡별 BGA 오프셋을 자동 계산하고 <c>save custom key/bga_sync_cache.txt</c>에 영구 캐싱합니다.
    /// </summary>
    internal static class BgaAutoSyncService
    {
        private const string CacheFileName = "bga_sync_cache.txt";
        private static readonly string SaveFolderPath = Path.Combine(MelonEnvironment.GameRootDirectory, "save custom key");
        private static readonly string CachePath = Path.Combine(SaveFolderPath, CacheFileName);

        private static readonly object CacheLock = new object();
        private static Dictionary<string, float> cacheMap;
        private static string cachedFfmpegPath;
        private static bool ffmpegSearched;

        private static readonly object PendingLock = new object();
        private static string pendingKey;
        private static float pendingOffset;
        private static bool hasPendingResult;
        private static int activeGeneration;

        public static void InvalidatePending()
        {
            lock (PendingLock)
            {
                activeGeneration++;
                hasPendingResult = false;
                pendingKey = null;
            }
        }

        public static bool TryConsumePendingOffset(string expectedMp4Path, string expectedOggPath, out float offsetSeconds)
        {
            offsetSeconds = 0f;
            if (string.IsNullOrEmpty(expectedMp4Path) || string.IsNullOrEmpty(expectedOggPath))
            {
                return false;
            }

            string expectedKey = BuildStampKey(expectedMp4Path, expectedOggPath);
            lock (PendingLock)
            {
                if (!hasPendingResult || !string.Equals(pendingKey, expectedKey, StringComparison.Ordinal))
                {
                    return false;
                }

                offsetSeconds = pendingOffset;
                hasPendingResult = false;
                pendingKey = null;
                return true;
            }
        }

        public static bool TryGetCachedOffset(string mp4Path, string oggPath, out float offsetSeconds)
        {
            offsetSeconds = 0f;
            if (string.IsNullOrEmpty(mp4Path) || string.IsNullOrEmpty(oggPath))
            {
                return false;
            }

            string key = BuildStampKey(mp4Path, oggPath);
            if (string.IsNullOrEmpty(key)) return false;

            lock (CacheLock)
            {
                EnsureCacheLoadedLocked();
                return cacheMap.TryGetValue(key, out offsetSeconds);
            }
        }

        public static void SaveCachedOffset(string mp4Path, string oggPath, float offsetSeconds)
        {
            if (string.IsNullOrEmpty(mp4Path) || string.IsNullOrEmpty(oggPath) || !float.IsFinite(offsetSeconds))
            {
                return;
            }

            string key = BuildStampKey(mp4Path, oggPath);
            if (string.IsNullOrEmpty(key)) return;

            lock (CacheLock)
            {
                EnsureCacheLoadedLocked();
                cacheMap[key] = offsetSeconds;
                WriteCacheLocked();
            }
        }

        public static void StartBackgroundAnalysis(string mp4Path, string oggPath, bool forceReanalyze = false)
        {
            if (string.IsNullOrEmpty(mp4Path) || string.IsNullOrEmpty(oggPath)) return;
            if (!File.Exists(mp4Path) || !File.Exists(oggPath)) return;

            if (!forceReanalyze && TryGetCachedOffset(mp4Path, oggPath, out _))
            {
                return;
            }

            string ffmpeg = ResolveFfmpegPath();
            if (string.IsNullOrEmpty(ffmpeg))
            {
                ModLogger.Verbose("[BgaAutoSync] ffmpeg.exe를 찾지 못해 자동 파형 싱크를 건너뜁니다.");
                return;
            }

            string key = BuildStampKey(mp4Path, oggPath);
            if (string.IsNullOrEmpty(key)) return;

            int generation;
            lock (PendingLock)
            {
                activeGeneration++;
                generation = activeGeneration;
                hasPendingResult = false;
                pendingKey = null;
            }

            Task.Run(() =>
            {
                try
                {
                    float[] bgmSamples = ExtractPcm8kMono(ffmpeg, oggPath, maxSeconds: 45);
                    if (bgmSamples == null || bgmSamples.Length < BgaAutoSyncAnalyzer.DefaultSampleRate * 2)
                    {
                        ModLogger.Verbose("[BgaAutoSync] BGM 오디오 추출 샘플 부족으로 자동 싱크를 건너뜁니다.");
                        return;
                    }

                    float[] bgaSamples = ExtractPcm8kMono(ffmpeg, mp4Path, maxSeconds: 75);
                    if (bgaSamples == null || bgaSamples.Length < BgaAutoSyncAnalyzer.DefaultSampleRate * 2)
                    {
                        ModLogger.Verbose("[BgaAutoSync] BGA 영상에 오디오 트랙이 없거나 짧아 자동 싱크를 건너뜁니다.");
                        return;
                    }

                    BgaAutoSyncResult result = BgaAutoSyncAnalyzer.FindOffsetSeconds(
                        bgmSamples,
                        bgaSamples,
                        BgaAutoSyncAnalyzer.DefaultSampleRate,
                        BgaAutoSyncAnalyzer.DefaultMaxLagSeconds);

                    if (!result.Success)
                    {
                        ModLogger.Msg($"[Sync.BGA] 자동 파형 분석: 일치 구간 없음 (신뢰도 {result.Confidence:F2}) -> 기본 0.000s 유지");
                        return;
                    }

                    SaveCachedOffset(mp4Path, oggPath, result.OffsetSeconds);
                    ModLogger.Msg($"[Sync.BGA] 자동 파형 싱크 계산 완료: 오프셋={result.OffsetSeconds:+0.000;-0.000;0.000}s (신뢰도 {result.Confidence:F2})");

                    lock (PendingLock)
                    {
                        if (generation == activeGeneration)
                        {
                            pendingKey = key;
                            pendingOffset = result.OffsetSeconds;
                            hasPendingResult = true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    ModLogger.WarningOnce("BgaAutoSync.Worker", $"[Sync.BGA] 자동 파형 분석 예외 (무시): {ex.GetType().Name}: {ex.Message}");
                }
            });
        }

        private static float[] ExtractPcm8kMono(string ffmpegPath, string mediaPath, int maxSeconds)
        {
            var psi = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = $"-nostdin -v error -i \"{mediaPath}\" -t {maxSeconds} -vn -ac 1 -ar {BgaAutoSyncAnalyzer.DefaultSampleRate} -f s16le pipe:1",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            using (var proc = Process.Start(psi))
            {
                if (proc == null) return null;

                using (var ms = new MemoryStream())
                {
                    proc.StandardOutput.BaseStream.CopyTo(ms);
                    proc.WaitForExit(15000);
                    byte[] raw = ms.ToArray();
                    int sampleCount = raw.Length / 2;
                    if (sampleCount == 0) return null;

                    float[] samples = new float[sampleCount];
                    for (int i = 0; i < sampleCount; i++)
                    {
                        short s = (short)(raw[i * 2] | (raw[i * 2 + 1] << 8));
                        samples[i] = s / 32768f;
                    }
                    return samples;
                }
            }
        }

        private static string ResolveFfmpegPath()
        {
            if (ffmpegSearched) return cachedFfmpegPath;
            ffmpegSearched = true;

            string[] candidates =
            {
                @"C:\ffmpeg\bin\ffmpeg.exe",
                Path.Combine(SaveFolderPath, "ffmpeg.exe"),
            };

            foreach (string c in candidates)
            {
                if (File.Exists(c))
                {
                    cachedFfmpegPath = c;
                    return cachedFfmpegPath;
                }
            }

            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (string dir in pathEnv.Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                try
                {
                    string candidate = Path.Combine(dir.Trim(), "ffmpeg.exe");
                    if (File.Exists(candidate))
                    {
                        cachedFfmpegPath = candidate;
                        return cachedFfmpegPath;
                    }
                }
                catch { }
            }

            return null;
        }

        private static string BuildStampKey(string mp4Path, string oggPath)
        {
            try
            {
                var mp4Info = new FileInfo(mp4Path);
                var oggInfo = new FileInfo(oggPath);
                if (!mp4Info.Exists || !oggInfo.Exists) return null;
                return $"{mp4Info.Name}|{mp4Info.Length}|{mp4Info.LastWriteTimeUtc.Ticks}|{oggInfo.Name}|{oggInfo.Length}|{oggInfo.LastWriteTimeUtc.Ticks}";
            }
            catch
            {
                return null;
            }
        }

        private static void EnsureCacheLoadedLocked()
        {
            if (cacheMap != null) return;
            cacheMap = new Dictionary<string, float>(StringComparer.Ordinal);
            if (!File.Exists(CachePath)) return;

            try
            {
                foreach (string line in File.ReadAllLines(CachePath))
                {
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#", StringComparison.Ordinal)) continue;
                    int eq = line.LastIndexOf('=');
                    if (eq <= 0 || eq >= line.Length - 1) continue;
                    string key = line.Substring(0, eq).Trim();
                    string valStr = line.Substring(eq + 1).Trim();
                    if (float.TryParse(valStr, NumberStyles.Float, CultureInfo.InvariantCulture, out float val) && float.IsFinite(val))
                    {
                        cacheMap[key] = val;
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[BgaAutoSync] 캐시 로드 실패(무시): {ex.Message}");
            }
        }

        private static void WriteCacheLocked()
        {
            try
            {
                Directory.CreateDirectory(SaveFolderPath);
                var lines = new List<string>(cacheMap.Count + 1)
                {
                    "# BGA-BGM 자동/수동 오프셋 캐시 (초 단위)"
                };
                foreach (var kv in cacheMap)
                {
                    lines.Add($"{kv.Key}={kv.Value.ToString("F4", CultureInfo.InvariantCulture)}");
                }
                AtomicFile.WriteAllText(CachePath, string.Join(Environment.NewLine, lines) + Environment.NewLine, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[BgaAutoSync] 캐시 저장 실패(무시): {ex.Message}");
            }
        }
    }
}
