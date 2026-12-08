using System;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace muse_dash_test
{
    /// <summary>
    /// 커스텀 곡(1999-*, 1998-*)의 플레이 기록을 게임 세이브와 분리된 별도 폴더(record/)에 저장합니다.
    ///
    /// 게임 세이브 시스템은 "최고 기록만 유지"하고 가상 곡 데이터를 오염시키므로(그래서 SaveDataManagerPatch가
    /// 저장 직전 가상 기록을 제거합니다), 커스텀 곡 기록은 당사 전용 샌드박스로 직접 관리합니다.
    ///
    /// [최고 기록 갱신 & 플레이 횟수 누적 지원]
    /// 1. 이전 기록보다 점수/정확도/FC/AP 상태가 우수할 때만 최고 기록(High Score)을 갱신합니다.
    /// 2. 플레이할 때마다 플레이/클리어 횟수(playCount)가 누적 갱신됩니다.
    /// </summary>
    public static partial class CustomRecordStore
    {
        /// <summary>기록 파일이 저장되는 폴더입니다. 게임 루트의 record/ 입니다.</summary>
        public static readonly string RecordFolderPath =
            Path.Combine(MelonLoader.Utils.MelonEnvironment.GameRootDirectory, "record");

        /// <summary>
        /// 이번 배틀에서 실제로 불러온 난이도입니다. 배틀 진입 후(채보 주입·보스·승리 기록)에 씁니다.
        /// 게임이 배틀 씬을 준비할 때 <c>BattleHelper.GetNoteJsonName</c>의 결과로 채우는 값이라,
        /// 곡 선택 화면에서 탭을 바꿔도 다음 배틀 전까지 바뀌지 않습니다. 값을 못 구하면 1로 폴백합니다.
        /// </summary>
        public static int ResolveBattleDifficulty()
        {
            try
            {
                int diff = ReadBattleDifficulty();
                if (diff > 0) return diff;
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[CustomRecordStore] 배틀 난이도 해석 실패, 1로 폴백: {ex.Message}");
            }
            return 1;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int ReadBattleDifficulty()
        {
            var stage = Il2CppAssets.Scripts.Database.GlobalDataBase.s_DbBattleStage;
            return stage != null ? stage.selectedDifficulty : 1;
        }

        /// <summary>
        /// 곡 선택·준비 화면에서 지금 고른 난이도 탭입니다. 메뉴 패널의 기록 표시에 씁니다.
        /// 게임이 다음 배틀에서 <c>GetNoteJsonName</c>으로 읽는 값과 같은 칸(<c>DBMusicTag.selectedDiffTglIndex</c>)입니다.
        /// 값이 없으면 <see cref="ResolveBattleDifficulty"/>로 대신합니다.
        /// </summary>
        public static int ResolveSelectedDifficulty()
        {
            try
            {
                int diff = ReadSelectedDifficulty();
                if (diff > 0) return diff;
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[CustomRecordStore] 선택 난이도 해석 실패, 배틀 난이도로 대신합니다: {ex.Message}");
            }
            return ResolveBattleDifficulty();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int ReadSelectedDifficulty()
        {
            var musicTag = Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusicTag;
            return musicTag != null ? musicTag.selectedDiffTglIndex : 0;
        }

        /// <summary>
        /// 기록 파일의 키를 해석합니다. <b>uid가 아니라 곡 폴더 이름</b>입니다.
        ///
        /// <para>uid(<c>1999-N</c>)는 <c>hwa</c> 폴더를 이름순 정렬한 <b>순번</b>이라서
        /// (<c>HwaResourceManager.PreloadHwaManifest</c>), 곡 폴더를 추가·삭제·개명하면 통째로 밀립니다.
        /// uid를 키로 쓰면 그때마다 <b>남의 곡 기록이 붙습니다.</b> 폴더 이름은 순번과 무관하므로
        /// 폴더를 어디에 끼워 넣어도 기록이 따라다니지 않습니다.</para>
        ///
        /// <para>폴더를 해석할 수 없거나(테스트 슬롯 등) 해석 결과가 <c>hwa</c> 루트 자체이면
        /// 슬롯을 구분할 수 없으므로 예전처럼 uid로 돌아갑니다.</para>
        /// </summary>
        public static string ResolveRecordKey(string uid)
        {
            try
            {
                if (string.IsNullOrEmpty(uid)) return uid;
                if (!HwaResourceManager.TryGetSongDirectory(uid, out string dir) || string.IsNullOrEmpty(dir)) return uid;

                // hwa 루트 자체는 테스트 슬롯 3개가 전부 같은 이름으로 해석되므로 키가 될 수 없습니다.
                if (string.Equals(TrimSeparators(dir), TrimSeparators(HwaResourceManager.HwaFolderPath), StringComparison.OrdinalIgnoreCase))
                {
                    return uid;
                }

                string folderName = Path.GetFileName(TrimSeparators(dir));
                return string.IsNullOrWhiteSpace(folderName) ? uid : folderName;
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[CustomRecordStore] uid={uid} 곡 폴더 해석 실패, uid를 키로 씁니다: {ex.Message}");
                return uid;
            }
        }

        private static string TrimSeparators(string path)
        {
            return string.IsNullOrEmpty(path)
                ? path
                : path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        private static string RecordPathFor(string key, int difficulty)
        {
            return Path.Combine(RecordFolderPath, $"{SanitizeFileName(key)}_{difficulty}.json");
        }

        /// <summary>
        /// 읽을 기록 파일을 찾습니다. 폴더 이름 키 → (구버전) uid 키 → (더 옛날) uid.json 순으로 훑습니다.
        /// </summary>
        private static string FindExistingRecordPath(string uid, int difficulty)
        {
            string keyPath = RecordPathFor(ResolveRecordKey(uid), difficulty);
            if (File.Exists(keyPath)) return keyPath;

            string uidPath = RecordPathFor(uid, difficulty);
            if (!string.Equals(uidPath, keyPath, StringComparison.OrdinalIgnoreCase) && File.Exists(uidPath))
                return uidPath;

            string legacyPath = Path.Combine(RecordFolderPath, SanitizeFileName(uid) + ".json");
            return File.Exists(legacyPath) ? legacyPath : null;
        }

        /// <summary>
        /// 한 판의 플레이 결과를 record/{곡 폴더 이름}_{difficulty}.json 에 기록합니다.
        /// (최고 점수 갱신 비교 및 플레이 횟수 누적을 수행합니다.)
        /// </summary>
        public static void SaveResult(
            string uid, int difficulty,
            int standard, int gears, int hearts, int blueNotes,
            int perfect, int great, int miss,
            int score, int maxCombo,
            float accuracy,
            bool isFullCombo, bool isAllPerfect)
        {
            try
            {
                if (string.IsNullOrEmpty(uid))
                {
                    ModLogger.Warning("[CustomRecordStore] uid가 비어 있어 기록 저장을 건너뜁니다.");
                    return;
                }

                Directory.CreateDirectory(RecordFolderPath);

                int noteCount = standard + gears + hearts + blueNotes;
                // 게임 필드(m_MaxCombo) 읽기에 실패했을 때만 보정합니다. 하트·음표는 콤보에 들어가지 않으므로
                // 전체 노트 수로 채우면 안 됩니다(neon: 노트 888, 최고 콤보 863 — 음표 25개 차이).
                if (isFullCombo && maxCombo <= 0) maxCombo = ComboNoteCount(noteCount, hearts, blueNotes);

                // 0. 배틀 시작 시 고정한 채보 지문을 먼저 확보합니다.
                //    배틀 도중 에디터로 BMS를 수정한 경우 LoadResult가 디스크의 새 지문으로 비교하면
                //    existing == null이 되어 기존 최고 기록을 아카이브도 없이 덮어쓸 수 있으므로,
                //    로드·아카이브·저장 모두 동일한 배틀 지문을 일관되게 사용합니다.
                string battleFingerprint = CustomPlaySession.Current.TakeBattleChartFingerprint(uid, difficulty)
                    ?? ChartFingerprint.ForUid(uid, difficulty);

                // 1. 기존 기록을 읽어와 최고 점수 비교 및 플레이 횟수 누적을 수행합니다.
                var existing = LoadResultInternal(uid, difficulty, battleFingerprint);
                // 일시적 지문 계산 실패(null) 시에도 기존 기록의 지문을 "none"으로 덮어쓰지 않고 보존합니다.
                string savedFingerprint = battleFingerprint
                    ?? (!string.IsNullOrEmpty(existing?.chartFingerprint) ? existing.chartFingerprint : ChartFingerprint.NoChart);

                int updatedPlayCount = (existing != null && existing.playCount > 0) ? existing.playCount + 1 : 1;

                // 2. 최고 기록 / 달성 배지 / 최고 콤보 판정.
                //    셋은 서로 다른 개념이라 규칙을 PlayRecordMerge로 분리했습니다.
                //    (한 플래그로 겸하다가 낮은 점수의 AP가 최고점을 덮고, 반대로 점수만 높은 판이
                //     이미 딴 FC/AP를 지우는 사고가 있었습니다. 자세한 배경은 PlayRecordMerge 참고)
                var merged = PlayRecordMerge.Merge(
                    existing != null,
                    existing?.score ?? 0, existing?.maxCombo ?? 0, existing?.accuracy ?? 0f,
                    existing?.isFullCombo ?? false, existing?.isAllPerfect ?? false,
                    score, maxCombo, accuracy, isFullCombo, isAllPerfect);

                bool isNewHighScore = merged.IsNewHighScore;
                int finalScore = merged.Score;
                int finalMaxCombo = merged.MaxCombo;
                float finalAccuracy = merged.Accuracy;
                bool finalIsFullCombo = merged.IsFullCombo;
                bool finalIsAllPerfect = merged.IsAllPerfect;

                int finalNoteCount = isNewHighScore || existing == null ? noteCount : existing.noteCount;
                int finalStandard = isNewHighScore || existing == null ? standard : existing.standard;
                int finalGears = isNewHighScore || existing == null ? gears : existing.gears;
                int finalHearts = isNewHighScore || existing == null ? hearts : existing.hearts;
                int finalBlueNotes = isNewHighScore || existing == null ? blueNotes : existing.blueNotes;
                int finalPerfect = isNewHighScore || existing == null ? perfect : existing.perfect;
                int finalGreat = isNewHighScore || existing == null ? great : existing.great;
                int finalMiss = isNewHighScore || existing == null ? miss : existing.miss;
                string finalSavedAt = isNewHighScore || existing == null ? DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture) : existing.savedAtUtc;

                string recordKey = ResolveRecordKey(uid);
                string filePath = RecordPathFor(recordKey, difficulty);
                string json = BuildJson(uid, finalNoteCount, finalStandard, finalGears, finalHearts, finalBlueNotes,
                    finalPerfect, finalGreat, finalMiss, finalScore, finalMaxCombo, finalAccuracy,
                    finalIsFullCombo, finalIsAllPerfect, updatedPlayCount, finalSavedAt, savedFingerprint, recordKey);

                ArchiveIfDifferentChart(filePath, savedFingerprint);
                KeepBackupBeforeOverwrite(filePath);

                // 쓰는 도중 크래시가 나도 옛 기록이 잘리지 않도록 임시 파일을 거쳐 교체합니다(AtomicFile 참고).
                AtomicFile.WriteAllText(filePath, json, Encoding.UTF8);
                RecordCache.Invalidate(filePath);
                ModLogger.Msg($"[CustomRecordStore] 기록 저장 완료 (신규 최고기록: {isNewHighScore}) → {filePath} (playCount={updatedPlayCount}, score={finalScore}, maxCombo={finalMaxCombo}, acc={finalAccuracy:0.0000}, FC={finalIsFullCombo}, AP={finalIsAllPerfect})");

                if (ModConfig.EnableDiscordRPC)
                {
                    try
                    {
                        DiscordPresenceManager.ResolveSongDetails(uid, out string title, out _);
                        // 역대 최고 기록이 아니라 이번 플레이의 실제 결과를 방송합니다.
                        DiscordPresenceManager.SetResults(title, accuracy, isFullCombo, isAllPerfect);
                    }
                    catch (Exception ex)
                    {
                        ModLogger.Error($"[CustomRecordStore] Discord Presence 갱신 에러: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[CustomRecordStore] 기록 저장 중 예외: {ex}");
            }
        }

        /// <summary>
        /// 덮을 기록 파일이 다른 채보의 것이면 <c>record/archive/</c>에 지문별로 보관합니다(<see cref="RecordArchive"/>).
        /// 채보를 갈아끼웠다가 되돌렸을 때 <see cref="LoadResult"/>가 이 보관본을 찾아 옛 기록을 다시 보여줍니다.
        /// 보관 실패가 기록 저장을 막지 않도록 예외는 경고로만 남깁니다.
        /// </summary>
        private static void ArchiveIfDifferentChart(string filePath, string newFingerprint)
        {
            try
            {
                var current = RecordCache.GetOrLoad(filePath, ReadRecordFile, out _);
                if (current == null) return;

                string archived = RecordArchive.ArchiveCopy(filePath, current.chartFingerprint, newFingerprint);
                if (archived != null)
                {
                    RecordCache.Invalidate(archived);
                    ModLogger.Msg($"[CustomRecordStore] 다른 채보의 기록을 덮기 전에 보관했습니다 → {archived} (보관 지문={current.chartFingerprint}, 새 지문={newFingerprint}, score={current.score})");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[CustomRecordStore] 다른 채보 기록 보관에 실패했습니다(저장은 계속합니다): {filePath}, {ex.Message}");
            }
        }

        /// <summary>
        /// 덮어쓰기 전에 기존 기록 파일을 <c>.bak</c>으로 한 번 남깁니다. 옛 버전(지문 없는 기록 등)은 화면에 나오지 않지만
        /// 파일이 사라지면 복구할 수 없으므로, 처음 덮어쓸 때의 원본을 보관합니다. 코드는 이 파일을 읽지 않습니다.
        /// 백업 실패가 기록 저장을 막지 않도록 예외는 경고로만 남깁니다.
        /// </summary>
        private static void KeepBackupBeforeOverwrite(string filePath)
        {
            try
            {
                string backupPath = filePath + ".bak";
                if (File.Exists(filePath) && !File.Exists(backupPath))
                {
                    AtomicFile.CopyAtomicShared(filePath, backupPath, overwrite: false);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[CustomRecordStore] 기존 기록의 .bak 백업에 실패했습니다(저장은 계속합니다): {filePath}, {ex.Message}");
            }
        }

        /// <summary>
        /// 기록 파일을 파싱한 결과입니다. 곡 선택/준비 패널이 갱신될 때마다(준비 화면은 즉시 + 0.25초 + 1초 지연 적용)
        /// 같은 파일을 다시 열어 파싱하지 않도록, 파일이 그대로인 동안 재사용합니다.
        ///
        /// <para>키는 uid가 아니라 <b>파일 경로</b>입니다. uid는 폴더 순번이라 밀릴 수 있고, 경로는
        /// <see cref="FindExistingRecordPath"/>가 매번 지금의 곡 폴더 이름으로 다시 해석합니다.
        /// 보관하는 것은 파싱 결과뿐이고, 채보 지문 대조(<see cref="BelongsToCurrentChartWithFingerprint"/>)는 매번 다시 합니다.</para>
        /// </summary>
        private static readonly FileStampCache<PlayRecord> RecordCache = new FileStampCache<PlayRecord>();

        /// <summary>같은 사유를 매 패널 갱신마다 찍지 않도록, 슬롯별로 한 번만 경고합니다(실측 세션당 86회 로드).</summary>
        private static readonly System.Collections.Generic.HashSet<string> WarnedSlots =
            new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// 읽어온 기록이 <b>지금 그 슬롯에 들어 있는 채보</b>의 것인지 판정합니다.
        ///
        /// <para>기록 파일은 uid(= hwa 폴더 순번)로만 묶이므로, 폴더 안 BMS를 갈아끼우거나
        /// 곡 폴더를 추가·삭제해 순번이 밀리면 남의 기록이 그대로 표시됩니다. 그래서 채보 지문으로 걸러냅니다.
        /// 자세한 배경은 <see cref="ChartFingerprint"/> 참고.</para>
        ///
        /// <para>판정에 실패했을 때(지문 계산 예외)는 <b>통과시킵니다</b>. 일시적인 파일 읽기 실패로
        /// 멀쩡한 기록을 숨기는 쪽이 더 나쁘기 때문입니다.</para>
        /// </summary>
        private static bool BelongsToCurrentChartWithFingerprint(PlayRecord record, string uid, int difficulty, string filePath, string current, bool warn = true)
        {
            if (record == null) return false;

            if (current == null) return true; // 지문 계산 실패 → 판정 불가, 통과

            if (string.IsNullOrEmpty(record.chartFingerprint))
            {
                if (warn) WarnOnce(uid, difficulty,
                    $"[CustomRecordStore] 채보 지문이 없는 옛 기록이라 표시하지 않습니다 → {filePath} "
                    + "(v0.10.1 이하에서 저장된 기록입니다. 이 채보를 한 번 플레이하면 지문과 함께 새로 기록됩니다. 파일은 지우지 않았습니다.)");
                return false;
            }

            if (!string.Equals(record.chartFingerprint, current, StringComparison.OrdinalIgnoreCase))
            {
                if (warn) WarnOnce(uid, difficulty,
                    $"[CustomRecordStore] 다른 채보의 기록이라 표시하지 않습니다 → {filePath} "
                    + $"(기록 지문={record.chartFingerprint}, 현재 채보 지문={current}, 기록 노트수={record.noteCount}). "
                    + "이 슬롯의 BMS가 바뀌었거나 곡 폴더 순번이 밀린 것입니다.");
                return false;
            }

            return true;
        }

        private static void WarnOnce(string uid, int difficulty, string message)
        {
            string key = uid + "_" + difficulty;
            lock (WarnedSlots)
            {
                if (!WarnedSlots.Add(key)) return;
            }
            ModLogger.Warning(message);
        }

        /// <summary>
        /// record/{uid}_{difficulty}.json 에서 플레이 기록을 로드합니다.
        /// 지금 채보의 기록이 아니면 null을 돌려줍니다(<see cref="BelongsToCurrentChartWithFingerprint"/>).
        /// </summary>
        public static PlayRecord LoadResult(string uid, int difficulty)
        {
            if (string.IsNullOrEmpty(uid)) return null;
            // 기록 파일이 아예 없는 미플레이 곡은 BMS 파일 stat / SHA-256 지문 계산을 건너뜁니다.
            string existingPath = FindExistingRecordPath(uid, difficulty);
            if (existingPath == null) return null;
            return LoadResultInternal(uid, difficulty, ChartFingerprint.ForUid(uid, difficulty), existingPath);
        }

        private static PlayRecord LoadResultInternal(string uid, int difficulty, string currentFingerprint, string preResolvedPath = null)
        {
            try
            {
                if (string.IsNullOrEmpty(uid)) return null;

                string filePath = preResolvedPath ?? FindExistingRecordPath(uid, difficulty);
                if (filePath == null) return null;

                // 보관본을 호출자가 고쳐도 다음 조회에 번지지 않도록 사본을 돌려줍니다.
                var record = RecordCache.GetOrLoad(filePath, ReadRecordFile, out bool readFromDisk)?.Clone();

                if (!BelongsToCurrentChartWithFingerprint(record, uid, difficulty, filePath, currentFingerprint, warn: false))
                {
                    // 본 파일이 다른 채보의 것이면, 지금 채보로 예전에 남긴 기록이 보관소에 있는지 먼저 봅니다
                    // (채보를 갈아끼웠다가 되돌린 경우). 없을 때만 "표시하지 않음" 경고를 남깁니다.
                    PlayRecord archived = TryLoadArchived(uid, difficulty, currentFingerprint);
                    if (archived != null) return archived;

                    BelongsToCurrentChartWithFingerprint(record, uid, difficulty, filePath, currentFingerprint, warn: true);
                    return null;
                }

                // 파일을 실제로 읽었을 때만 남깁니다. 패널 갱신마다 찍으면 이 로그 자체가 콘솔·디스크 I/O가 됩니다.
                if (readFromDisk)
                {
                    ModLogger.Verbose($"[CustomRecordStore] 기록 로드 성공 → {filePath} (playCount={record?.playCount}, score={record?.score}, acc={record?.accuracy:0.0000}, FC={record?.isFullCombo})");
                }
                return record;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[CustomRecordStore] 기록 로드 중 예외 (uid={uid}, diff={difficulty}): {ex}");
                return null;
            }
        }

        /// <summary>
        /// 지금 채보 지문의 보관본(<c>record/archive/</c>)을 읽습니다. 없거나 지문이 맞지 않으면 null입니다.
        /// </summary>
        private static PlayRecord TryLoadArchived(string uid, int difficulty, string currentFingerprint = null)
        {
            string current = currentFingerprint ?? ChartFingerprint.ForUid(uid, difficulty);
            if (string.IsNullOrEmpty(current)) return null;

            string recordKey = ResolveRecordKey(uid);
            string archivePath = RecordArchive.PathFor(RecordPathFor(recordKey, difficulty), current);
            if (archivePath == null) return null;

            // 폴더 키 보관본이 아직 없고 recordKey != uid인 경우, uid 키 보관본도 확인(구버전 호환)
            if (!File.Exists(archivePath) && !string.Equals(recordKey, uid, StringComparison.Ordinal))
            {
                string legacyArchivePath = RecordArchive.PathFor(RecordPathFor(uid, difficulty), current);
                if (legacyArchivePath != null && File.Exists(legacyArchivePath))
                {
                    archivePath = legacyArchivePath;
                }
            }

            var archived = RecordCache.GetOrLoad(archivePath, ReadRecordFile, out bool readFromDisk)?.Clone();
            if (archived == null || !BelongsToCurrentChartWithFingerprint(archived, uid, difficulty, archivePath, current, warn: false)) return null;

            if (readFromDisk)
            {
                ModLogger.Verbose($"[CustomRecordStore] 지금 채보의 보관 기록을 불러왔습니다 → {archivePath} (playCount={archived.playCount}, score={archived.score})");
            }
            return archived;
        }
    }
}
