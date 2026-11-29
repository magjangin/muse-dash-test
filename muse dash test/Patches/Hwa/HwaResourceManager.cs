using MelonLoader;
using System;
using System.Collections.Generic;
using System.IO;

namespace muse_dash_test
{
    /// <summary>
    /// hwa/ 폴더의 하위 폴더별 커스텀 곡 설정(Manifest) 및 BMS 차트를 스캔하고 관리하는 리소스 캐시 매니저입니다.
    /// 책임별로 다음 partial 파일들로 분리되어 있습니다:
    ///   - HwaResourceManager.Bms.cs     : BMS 차트 탐색/로드
    ///   - HwaResourceManager.Watcher.cs : BMS 파일 변경 실시간 감지/재로드
    /// </summary>
    public static partial class HwaResourceManager
    {
        public static readonly string HwaFolderPath = Path.Combine(MelonLoader.Utils.MelonEnvironment.GameRootDirectory, "hwa");
        private static readonly Dictionary<string, HwaManifest> cachedManifests = new Dictionary<string, HwaManifest>(StringComparer.Ordinal);
        private static readonly Dictionary<string, BmsChartSet> cachedBmsCharts = new Dictionary<string, BmsChartSet>(StringComparer.Ordinal);
        private static readonly Dictionary<string, int[]> hostMapsByUid = new Dictionary<string, int[]>(StringComparer.Ordinal);
        private static readonly List<string> virtualUids = new List<string>();

        // 커스텀으로 "주장된" 모든 uid 집합. 가상 uid(1999-N)와, 매니페스트가 숙주로 지정한
        // 순정 uid(info.txt의 uid: 값, 예: 66-0)를 함께 담아 곡 단위 커스텀 판정의 단일 출처로 씁니다.
        private static readonly HashSet<string> customClaimedUids = new HashSet<string>(StringComparer.Ordinal);

        public static void PreloadHwaManifest()
        {
            try
            {
                ModLogger.Verbose("[HwaResourceManager] 모드 로드 시 manifest 선읽기 시작");
                ClearCaches();

                List<string> songDirs = DiscoverSongDirectories();
                if (songDirs.Count > 0)
                {
                    ModLogger.Msg($"[HwaResourceManager] 총 {songDirs.Count}개의 하위 폴더/곡 폴더를 발견했습니다.");
                    for (int i = 0; i < songDirs.Count; i++)
                    {
                        string uid = CustomContentIds.CreateVirtualSongUid(i);
                        RegisterSongDirectory(uid, songDirs[i]);
                    }
                }
                else
                {
                    GenerateTestSlots();
                }

                InitializeBmsWatcher();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaResourceManager] 모드 로드 시 manifest 선읽기 실패: {ex}");
            }
        }

        private static void ClearCaches()
        {
            lock (cachedManifests)
            {
                cachedManifests.Clear();
            }
            lock (cachedBmsCharts)
            {
                cachedBmsCharts.Clear();
            }
            lock (hostMapsByUid)
            {
                hostMapsByUid.Clear();
            }
            lock (virtualUids)
            {
                virtualUids.Clear();
            }
            lock (customClaimedUids)
            {
                customClaimedUids.Clear();
            }
            CoverImageManager.ClearCache();
            ChartFingerprint.ClearCache();
            SongAudioFiles.ClearCache();
        }

        /// <summary>
        /// hwa/ 아래 곡 폴더 목록을 찾습니다. 하위 폴더가 없고 루트에 직접 txt/bms가 있으면 hwa/ 자체를 단일 곡으로 취급합니다.
        /// </summary>
        private static List<string> DiscoverSongDirectories()
        {
            var songDirs = new List<string>();
            if (!Directory.Exists(HwaFolderPath))
            {
                return songDirs;
            }

            string[] subDirs = Directory.GetDirectories(HwaFolderPath);
            if (subDirs != null && subDirs.Length > 0)
            {
                Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase);
                songDirs.AddRange(subDirs);
            }

            if (songDirs.Count == 0)
            {
                string[] rootTxts = Directory.GetFiles(HwaFolderPath, "*.txt", SearchOption.TopDirectoryOnly);
                string[] rootBms = Directory.GetFiles(HwaFolderPath, "*.bms", SearchOption.TopDirectoryOnly);
                if ((rootTxts != null && rootTxts.Length > 0) || (rootBms != null && rootBms.Length > 0))
                {
                    songDirs.Add(HwaFolderPath);
                }
            }

            return songDirs;
        }

        /// <summary>
        /// 단일 곡 폴더의 manifest(없으면 폴백)와 BMS 차트를 로드해 캐시에 등록합니다.
        /// </summary>
        private static void RegisterSongDirectory(string uid, string dir)
        {
            ModConfig.VerboseLog($"[HwaResourceManager] [{uid}] 매핑 시도: folder={dir}");

            HwaManifest manifest = LoadHwaManifest(dir) ?? CreateFallbackManifest(uid, dir);
            if (string.IsNullOrEmpty(manifest.SourcePath))
            {
                manifest.SourcePath = Path.Combine(dir, "info.txt");
            }

            BmsChartSet bmsCharts = LoadHwaBmsChartSet(dir, manifest);

            lock (cachedManifests)
            {
                cachedManifests[uid] = manifest;
            }
            if (bmsCharts != null)
            {
                lock (cachedBmsCharts)
                {
                    cachedBmsCharts[uid] = bmsCharts;
                }
                ModLogger.Msg($"[HwaResourceManager] [{uid}] 채보 등록: {bmsCharts.Describe()}");
            }
            else
            {
                ModLogger.Warning($"[HwaResourceManager] [{uid}] BMS 로드 실패 또는 파일 없음");
            }

            lock (virtualUids)
            {
                virtualUids.Add(uid);
            }
            lock (customClaimedUids)
            {
                customClaimedUids.Add(uid);
            }

            // 매니페스트가 순정 슬롯을 숙주로 지정했다면(uid: 66-0 등) 그 uid도 커스텀으로 인식되게 등록.
            if (!string.IsNullOrWhiteSpace(manifest.Uid))
            {
                string trimmedHostUid = manifest.Uid.Trim();
                lock (customClaimedUids)
                {
                    customClaimedUids.Add(trimmedHostUid);
                }
                ModConfig.VerboseLog($"[HwaResourceManager] [{uid}] 숙주 uid '{trimmedHostUid}'를 커스텀 곡으로 등록했습니다.");
            }

            ModConfig.VerboseLog($"[HwaResourceManager] [{uid}] 등록 완료: {HwaManifestLoader.DescribeManifest(manifest)}");
        }

        private static HwaManifest CreateFallbackManifest(string uid, string dir)
        {
            string dirName = Path.GetFileName(dir);
            if (string.Equals(dir, HwaFolderPath, StringComparison.OrdinalIgnoreCase))
            {
                dirName = "HwaRoot";
            }

            ModConfig.VerboseLog($"[HwaResourceManager] [{uid}] 설정 파일(info.txt)이 없어 폴백 설정을 생성했습니다.");
            return new HwaManifest
            {
                SourcePath = Path.Combine(dir, "info.txt"),
                Title = dirName,
                Artist = "Unknown",
                LevelDesigner = "Hwa"
            };
        }

        /// <summary>
        /// hwa/ 폴더가 비어 있을 때 동작 확인용 가상 곡 3개(1999-1~3)를 생성합니다.
        /// </summary>
        private static void GenerateTestSlots()
        {
            ModLogger.Msg("[HwaResourceManager] 하위 폴더가 발견되지 않았습니다. 테스트용 3개 슬롯(1999-1~3)을 기본 생성합니다.");
            for (int i = 0; i < 3; i++)
            {
                string uid = CustomContentIds.CreateVirtualSongUid(i);
                var testManifest = new HwaManifest
                {
                    SourcePath = Path.Combine(HwaFolderPath, "info.txt"),
                    Title = $"화영왕 {i + 1}",
                    Artist = $"화영왕 {i + 1}",
                    LevelDesigner = $"화영왕 {i + 1}",
                    Difficulty1 = 2 + i,
                    Difficulty2 = 5 + i
                };
                lock (cachedManifests)
                {
                    cachedManifests[uid] = testManifest;
                }
                lock (virtualUids)
                {
                    virtualUids.Add(uid);
                }
                lock (customClaimedUids)
                {
                    customClaimedUids.Add(uid);
                }
            }
        }

        public static bool IsRegisteredCustomHostUid(string uid)
        {
            if (string.IsNullOrEmpty(uid) || CustomContentIds.IsVirtualSong(uid)) return false;
            lock (customClaimedUids)
            {
                return customClaimedUids.Contains(uid);
            }
        }

        public sealed class CustomChartSelectionDecision
        {
            public bool ShouldApply;
            public string ReasonCode;
            public string Description;
            public bool IsVirtualSong;
            public bool IsRegisteredHost;
            public bool IsExperimentModeActive;
        }

        public static CustomChartSelectionDecision DecideCustomChartForSelection(string uid, bool isExperimentModeActive)
        {
            var decision = new CustomChartSelectionDecision
            {
                IsExperimentModeActive = isExperimentModeActive,
                ReasonCode = "OfficialOrUnknown",
                Description = "공식 곡 또는 알 수 없는 UID이므로 원본 차트를 유지합니다."
            };

            if (!ModConfig.EnableCustomChart)
            {
                decision.ReasonCode = "ConfigDisabled";
                decision.Description = "ModConfig에서 EnableCustomChart 설정이 비활성화되어 원본 차트를 유지합니다.";
                return decision;
            }

            if (string.IsNullOrEmpty(uid))
            {
                decision.ReasonCode = "EmptyUid";
                decision.Description = "선택 UID가 비어 있어 커스텀 차트를 적용하지 않습니다.";
                return decision;
            }

            decision.IsVirtualSong = CustomContentIds.IsVirtualSong(uid);
            decision.IsRegisteredHost = IsRegisteredCustomHostUid(uid);

            if (decision.IsVirtualSong)
            {
                decision.ShouldApply = true;
                decision.ReasonCode = "VirtualSong";
                decision.Description = "1999-* 가상 곡이므로 커스텀 차트를 적용합니다.";
                return decision;
            }

            if (decision.IsRegisteredHost && isExperimentModeActive)
            {
                decision.ShouldApply = true;
                decision.ReasonCode = "ExperimentHost";
                decision.Description = "커스텀 태그/실험 모드에서 선택된 숙주 UID이므로 커스텀 차트를 적용합니다.";
                return decision;
            }

            if (decision.IsRegisteredHost)
            {
                decision.ReasonCode = "OfficialHostProtected";
                decision.Description = "등록된 숙주 UID이지만 공식 앨범 문맥이므로 원본 차트를 보호합니다.";
                return decision;
            }

            return decision;
        }

        public static HwaManifest GetManifest(string uid)
        {
            if (uid == null) return null;
            lock (cachedManifests)
            {
                return cachedManifests.TryGetValue(uid, out var manifest) ? manifest : null;
            }
        }

        public static bool TryGetCachedHwaSearchTerms(string uid, out string sourceUid, out string sourceTitle, out string sourceArtist, out string sourceAlbum)
        {
            HwaManifest manifest = GetManifest(uid);
            if (manifest == null)
            {
                sourceUid = null;
                sourceTitle = null;
                sourceArtist = null;
                sourceAlbum = null;
                return false;
            }

            sourceUid = manifest.Uid;
            sourceTitle = manifest.Title;
            sourceArtist = manifest.Artist;
            sourceAlbum = manifest.Album;
            return true;
        }

        public static bool TryGetCachedHwaSearchTerms(string uid, out string sourceUid, out string sourceTitle, out string sourceArtist, out string sourceAlbum, out string description)
        {
            HwaManifest manifest = GetManifest(uid);
            if (manifest == null)
            {
                sourceUid = null;
                sourceTitle = null;
                sourceArtist = null;
                sourceAlbum = null;
                description = string.Empty;
                return false;
            }

            sourceUid = manifest.Uid;
            sourceTitle = manifest.Title;
            sourceArtist = manifest.Artist;
            sourceAlbum = manifest.Album;
            description = HwaManifestLoader.DescribeManifest(manifest);
            return true;
        }

        public static bool TryGetHwaPrimarySong(string uid, out string title, out string artist, out string levelDesigner, out int diff1, out int diff2, out int diff3, out int diff4, out int diff5)
        {
            return TryGetHwaPrimarySongCore(GetManifest(uid), out title, out artist, out levelDesigner, out diff1, out diff2, out diff3, out diff4, out diff5);
        }

        public static bool TryGetHwaPrimarySong(string uid, out string title, out string artist, out string levelDesigner, out int diff1, out int diff2, out int diff3, out int diff4, out int diff5, out string description)
        {
            HwaManifest manifest = GetManifest(uid);
            if (!TryGetHwaPrimarySongCore(manifest, out title, out artist, out levelDesigner, out diff1, out diff2, out diff3, out diff4, out diff5))
            {
                description = string.Empty;
                return false;
            }

            description = HwaManifestLoader.DescribeManifest(manifest);
            return true;
        }

        private static bool TryGetHwaPrimarySongCore(HwaManifest manifest, out string title, out string artist, out string levelDesigner, out int diff1, out int diff2, out int diff3, out int diff4, out int diff5)
        {
            title = null;
            artist = null;
            levelDesigner = null;
            diff1 = 2;
            diff2 = 5;
            diff3 = 0;
            diff4 = 0;
            diff5 = 0;

            if (manifest == null)
            {
                return false;
            }

            title = !string.IsNullOrWhiteSpace(manifest.CustomTitle) ? manifest.CustomTitle : manifest.Title;
            artist = !string.IsNullOrWhiteSpace(manifest.CustomArtist) ? manifest.CustomArtist : manifest.Artist;
            levelDesigner = manifest.LevelDesigner;
            bool anyDiffSpecified = manifest.Difficulty1.HasValue ||
                                    manifest.Difficulty2.HasValue ||
                                    manifest.Difficulty3.HasValue ||
                                    manifest.Difficulty4.HasValue ||
                                    manifest.Difficulty5.HasValue;

            if (anyDiffSpecified)
            {
                diff1 = manifest.Difficulty1 ?? 0;
                diff2 = manifest.Difficulty2 ?? 0;
                diff3 = manifest.Difficulty3 ?? 0;
                diff4 = manifest.Difficulty4 ?? 0;
                diff5 = manifest.Difficulty5 ?? 0;
            }

            return true;
        }

        public static bool TryGetCachedHwaScene(string uid, out int scene)
        {
            scene = default;

            HwaManifest manifest = GetManifest(uid);
            if (manifest == null || !manifest.Scene.HasValue)
            {
                return false;
            }

            scene = manifest.Scene.Value;
            return true;
        }

        public static List<string> GetVirtualUids()
        {
            lock (virtualUids)
            {
                return new List<string>(virtualUids);
            }
        }
    }
}
