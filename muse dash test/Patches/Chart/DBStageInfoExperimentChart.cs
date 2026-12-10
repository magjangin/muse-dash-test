using Il2CppAssets.Scripts.Database;
using Il2CppGameLogic;
using System;
using System.Globalization;

namespace muse_dash_test
{
    // 실험 차트 핵심 파이프라인: 원본 노트 복제 → 스펙 적용 → 노트 삽입.
    // (보조 로직은 같은 partial 클래스의 .Bms / .Resolve / .Sorting / .Diagnostics 파일로 분리되어 있습니다.)
    public partial class DBStageInfo_SetRuntimeMusicData_Patch
    {
        // true: BMS 파일이 있으면 BMS 차트를 주입, false: ExperimentNotes 배열만 사용
        private static readonly bool UseBmsInjection = true;

        public static void ApplyExperimentChart(DBStageInfo __instance, string activeUid, int difficulty)
        {
            var musicList = __instance.musicList;
            if (musicList == null || musicList.Count <= SourceNoteIndex)
            {
                ModLogger.Warning("실험 차트 적용 실패: 원본 노트가 부족합니다.");
                return;
            }

            // 실제로 필요한 원본은 [0](앵커)과 [SourceNoteIndex](템플릿) 두 개뿐입니다.
            // 곡 전체를 클론하면 노트 수만큼 MusicData/NoteConfigData/MusicConfigData가 낭비되므로
            // 전량 클론은 진단 로그가 켜졌을 때만 수행합니다.
            int sourceCount = musicList.Count;
            var anchor = CloneMusicData(musicList[0]);
            var sourceNote = CloneMusicData(musicList[SourceNoteIndex]);

            DebugMsg($"[ExperimentDebug] source count={sourceCount}, SourceNoteIndex={SourceNoteIndex}");
            DebugNote("[ExperimentDebug] anchor original [0]", anchor);
            DebugNote($"[ExperimentDebug] source original [{SourceNoteIndex}]", sourceNote);
            if (DebugExperimentNotes)
            {
                var sourceNotes = new MusicData[sourceCount];
                for (int i = 0; i < sourceCount; i++)
                {
                    sourceNotes[i] = CloneMusicData(musicList[i]);
                }
                LogOriginalUidMatches(sourceNotes, "05", "05");
            }

            // 노트 목록은 스펙 계산(BMS 변환 포함)이 끝난 뒤에 비웁니다. 변환 중 예외가 나도 원본 목록이 남습니다.
            System.Collections.Generic.List<ExperimentNoteSpec> runtimeSpecs = null;
            bool usedBmsSpecs = false;
            string bmsFileName = null;
            if (UseBmsInjection && muse_dash_test.HwaResourceManager.TryGetCachedHwaBmsChart(activeUid, difficulty, out var bmsChart, out string bmsDescription))
            {
                var bmsSpecs = BuildBmsExperimentNotes(bmsChart, activeUid);
                if (bmsSpecs.Count > 0)
                {
                    runtimeSpecs = BuildRuntimeExperimentNotes(bmsSpecs);
                    usedBmsSpecs = true;
                    bmsFileName = LogFormatRules.GetLastPathSegment(bmsChart?.SourcePath);
                    ModLogger.Verbose($"[ExperimentChart.Bms] BMS 차트 주입 사용: difficulty={difficulty}, specs={runtimeSpecs.Count}, {bmsDescription}");
                }
                else
                {
                    ModLogger.Warning($"[ExperimentChart.Bms] BMS 차트를 찾았지만 변환된 노트가 없어 기존 ExperimentNotes를 사용합니다: {bmsDescription}");
                }
            }
            if (runtimeSpecs == null)
            {
                runtimeSpecs = BuildRuntimeExperimentNotes(ExperimentNotes);
            }

            // 원본 목록을 보관한 뒤 비웁니다. 노트 수 상한을 넘거나 주입 중 예외가 나면 이 보관본으로 되돌립니다.
            var originalNotes = new System.Collections.Generic.List<MusicData>(sourceCount);
            for (int i = 0; i < sourceCount; i++)
            {
                originalNotes.Add(musicList[i]);
            }

            try
            {
                musicList.Clear();
                musicList.Add(anchor);

                foreach (var spec in runtimeSpecs)
                {
                    if (!AddExperimentNotes(musicList, sourceNote, spec))
                    {
                        RestoreOriginalNotes(musicList, originalNotes);
                        RecountNoteTypes(musicList);
                        return;
                    }
                }

                // MusicData.objId는 short입니다. 노트들은 서로를 이 objId(=삽입 시 리스트 인덱스)로 가리키므로,
                // short 범위를 넘기면 objId가 겹쳐 정렬 후 재연결(endIndex/doubleIdx)이 조용히 어긋납니다.
                // 롱노트는 ceil(length / LongMiddleStep)개로 전개되어 노트 수가 빠르게 불어나므로 상한을 감시합니다.
                if (musicList.Count > short.MaxValue)
                {
                    // 상한을 넘긴 채보는 상호참조가 깨져 정상 동작하지 않습니다. 주입하지 않고 원본 목록으로 되돌립니다.
                    ModLogger.Error($"[ExperimentChart] 노트 수 {musicList.Count}개가 objId(short) 상한 {short.MaxValue}을 초과했습니다. " +
                                      "실험 차트를 적용하지 않고 원본 채보를 유지합니다. 롱노트 길이나 노트 수를 줄이세요.");
                    RestoreOriginalNotes(musicList, originalNotes);
                    RecountNoteTypes(musicList);
                    return;
                }

                if (usedBmsSpecs && musicList.Count > 1)
                {
                    ApplyBmsDoubleState(musicList, 1);
                    SortBmsNotesByShowTick(musicList, 1);
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("DBStageInfo.ApplyExperimentChart", "[ExperimentChart] 채보 주입 중 예외 발생, 원본 채보로 복원합니다", ex);
                RestoreOriginalNotes(musicList, originalNotes);
                RecountNoteTypes(musicList);
                return;
            }

            // 인게임 정확도 오버라이드를 위해 노트 타입별 개수를 집계해 세션에 저장합니다.
            RecountNoteTypes(musicList);

            string songLabel = HwaResourceManager.DescribeSongForLog(activeUid);
            string diffName = LogFormatRules.FormatDifficultyName(difficulty);
            string chartLabel = usedBmsSpecs && !string.IsNullOrEmpty(bmsFileName) ? bmsFileName : "기본 테스트 채보";
            ModLogger.Msg($"[Chart] 커스텀 곡 주입 ▶ {songLabel} | {diffName} | 채보: {chartLabel} ({musicList.Count}노트)");
            ModLogger.Verbose($"실험 차트 적용 완료: {musicList.Count}개 노트 ([0] 원본 유지, 원본 index {SourceNoteIndex} 복사 후 지정 노트로 변형)");
        }

        private static void RestoreOriginalNotes(Il2CppSystem.Collections.Generic.List<MusicData> musicList, System.Collections.Generic.List<MusicData> originalNotes)
        {
            musicList.Clear();
            for (int i = 0; i < originalNotes.Count; i++)
            {
                musicList.Add(originalNotes[i]);
            }
        }

        /// <summary>
        /// musicList의 노트 타입별 개수(Standard/Gear/Heart/Blue)를 집계해 <see cref="CustomPlaySession"/>에 기록합니다.
        /// 보스/씬토글 노트는 정확도 분모에서 제외하며, 롱노트는 머리·꼬리 노트(각 1개)만 표준 노트로 세고 중간 몸통 마디는 제외합니다.
        /// </summary>
        private static void RecountNoteTypes(Il2CppSystem.Collections.Generic.List<MusicData> musicList)
        {
            CustomPlaySession.Current.ResetCounts();
            int totalStandard = 0;
            int totalGears = 0;
            int totalHearts = 0;
            int totalBlueNotes = 0;

            int longCount = 0;
            int longDenominatorCount = 0;
            int longHeadCount = 0;
            int longBodyCount = 0;
            int longTailCount = 0;
            int heartCount = 0;
            int blueNoteCount = 0;

            for (int i = 1; i < musicList.Count; i++)
            {
                var note = musicList[i];
                var noteData = note?.noteData;
                if (noteData == null) continue;

                int type = (int)noteData.type;
                if (type == NoteTypes.Long)
                {
                    // 롱노트 조각(수백 개)은 하트/음표/보스/씬토글일 수 없으므로 IL2CPP 문자열(uid) 마샬링을 생략합니다.
                    longCount++;
                    if (note.isLongPressing)
                    {
                        longBodyCount++;
                    }
                    else if (note.isLongPressEnd)
                    {
                        longTailCount++;
                        totalStandard++;
                        longDenominatorCount++;
                    }
                    else
                    {
                        longHeadCount++;
                        totalStandard++;
                        longDenominatorCount++;
                    }
                    continue;
                }

                string uid = noteData.uid ?? string.Empty;

                // 추가 진단 집계 (유형 매칭 또는 UID 접두사 검사)
                bool isHeart = type == NoteTypes.Heart || uid.StartsWith("0002", StringComparison.Ordinal);
                bool isBlue = type == NoteTypes.Blue || uid.StartsWith("0003", StringComparison.Ordinal);
                if (isHeart)
                {
                    heartCount++;
                }
                if (isBlue)
                {
                    blueNoteCount++;
                }

                if (type == NoteTypes.Boss || type == NoteTypes.SceneToggle || NoteTypes.IsOfficialGimmick(type) || uid.StartsWith("0004", StringComparison.Ordinal))
                {
                    continue;
                }
                else if (type == NoteTypes.Gear)
                {
                    totalGears++;
                }
                else if (isHeart)
                {
                    totalHearts++;
                }
                else if (isBlue)
                {
                    totalBlueNotes++;
                }
                else
                {
                    totalStandard++;
                }
            }

            CustomPlaySession.Current.TotalStandard = totalStandard;
            CustomPlaySession.Current.TotalGears = totalGears;
            CustomPlaySession.Current.TotalHearts = totalHearts;
            CustomPlaySession.Current.TotalBlueNotes = totalBlueNotes;

            ModLogger.Verbose($"[APMod.Accuracy] Custom chart note counts: Standard={totalStandard}, Gears={totalGears}, Hearts={totalHearts}, BlueNotes={totalBlueNotes}");
            ModLogger.Verbose($"[APMod.Accuracy.LongDiag] Long 노트 진단: type==Long 총 {longCount}개 (머리={longHeadCount}, 몸통={longBodyCount}, 꼬리={longTailCount}) -> 분모 인정 {longDenominatorCount}개 (머리 및 꼬리만 분모로 인정)");
            ModLogger.Verbose($"[APMod.Accuracy.Diag] 추가 집계 진단: Heart(유형/UID)={heartCount}개, BlueNote(유형/UID)={blueNoteCount}개");
        }

        public static bool AddExperimentNotes(Il2CppSystem.Collections.Generic.List<MusicData> outputList, MusicData sourceNote, ExperimentNoteSpec spec)
        {
            int count = System.Math.Max(1, spec.Count);
            // AddSingleNote/AddLongNote 내부에서 각각 CloneMusicData(template)를 수행하므로,
            // 단건 일반 노트(BMS 노트 대부분)에서는 중간 템플릿 복제를 생략해 IL2CPP 값 타입 복사를 절반으로 줄입니다.
            var template = (count == 1 && !spec.IsLong) ? sourceNote : CloneMusicData(sourceNote);

            DebugSpec("[ExperimentDebug] spec", spec);
            DebugNote("[ExperimentDebug] template before spec", template);

            bool needLabel = DebugExperimentNotes || ModLogger.IsLevelEnabled(ModLogLevel.Verbose);
            for (int i = 0; i < count; i++)
            {
                double tick = spec.StartTick + (spec.Interval * i);
                string label = needLabel ? $"{spec.Label} #{i + 1}/{count}" : spec.Label;

                if (spec.IsLong)
                {
                    if (!AddLongNote(outputList, template, tick, spec.Length > 0.0 ? spec.Length : 1.0, label, spec))
                    {
                        return false;
                    }
                }
                else
                {
                    double length = spec.IsMul ? (spec.Length > 0.0 ? spec.Length : 1.0) : 0.0;
                    AddSingleNote(outputList, template, tick, length, label, spec);
                }
            }
            return true;
        }

        private static void AddSingleNote(Il2CppSystem.Collections.Generic.List<MusicData> musicList, MusicData template, double tick, double length, string label, ExperimentNoteSpec spec)
        {
            var note = CloneMusicData(template);
            MoveNote(ref note, musicList.Count, tick, length, spec);
            if (DebugExperimentNotes) DebugNote($"[ExperimentDebug] {label} after MoveNote", note);
            ApplyNoteSpec(ref note, spec);
            if (DebugExperimentNotes) DebugNote($"[ExperimentDebug] {label} after ApplyNoteSpec", note);
            ResetRuntimeFlags(ref note);
            musicList.Add(note);
            LogInsertedNote(label, note);
        }

        public static bool AddLongNote(Il2CppSystem.Collections.Generic.List<MusicData> musicList, MusicData template, double startTick, double length, string label, ExperimentNoteSpec spec)
        {
            int startIndex = musicList.Count;
            double rawCount = System.Math.Ceiling(length / LongMiddleStep);
            if (!double.IsFinite(rawCount) || rawCount < 0.0 || rawCount > short.MaxValue)
            {
                ModLogger.Error($"[ExperimentChart] 비정상 롱노트 길이로 인해 채보 주입을 중단합니다: length={length}, rawCount={rawCount}");
                return false;
            }
            int longPressCount = (int)rawCount;
            int middleCount = System.Math.Max(0, longPressCount - 1);
            long endIndexLong = (long)startIndex + middleCount + 1;
            if (endIndexLong >= short.MaxValue)
            {
                ModLogger.Error($"[ExperimentChart] 롱노트 전개 결과 노트 수({endIndexLong})가 objId 상한 {short.MaxValue}을 초과해 원본 채보를 유지합니다.");
                return false;
            }
            int endIndex = (int)endIndexLong;
            var startTickDecimal = (Il2CppSystem.Decimal)startTick;
            bool logInserted = ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

            var start = CloneMusicData(template);
            MoveNote(ref start, startIndex, startTick, length, spec);
            if (DebugExperimentNotes) DebugNote($"[ExperimentDebug] {label} start after MoveNote", start);
            ApplyNoteSpec(ref start, spec);
            if (DebugExperimentNotes) DebugNote($"[ExperimentDebug] {label} start after ApplyNoteSpec", start);
            ResetRuntimeFlags(ref start);
            start.longPressPTick = startTickDecimal;
            start.endIndex = endIndex;
            start.longPressNum = longPressCount;
            musicList.Add(start);
            if (logInserted) LogInsertedNote(label + " start", start);

            for (int i = 1; i <= middleCount; i++)
            {
                double middleTick = startTick + (LongMiddleStep * i);
                // start는 이미 동일 spec에 대한 ApplyNoteSpec + ResetRuntimeFlags가 반영된 상태이므로,
                // 0.1초 간격 몸통마다 27개 필드 재해석(ApplyNoteSpec)을 반복하지 않고 start에서 복제해 위치만 갱신합니다.
                var middle = CloneMusicData(start);
                MoveNote(ref middle, musicList.Count, middleTick, 0.0, spec);
                middle.isLongPressing = true;
                middle.isLongPressEnd = false;
                middle.longPressPTick = startTickDecimal;
                middle.endIndex = endIndex;
                middle.longPressNum = longPressCount;
                musicList.Add(middle);
            }

            var end = CloneMusicData(template);
            MoveNote(ref end, musicList.Count, startTick + length, 0.0, spec);
            if (DebugExperimentNotes) DebugNote($"[ExperimentDebug] {label} end after MoveNote", end);
            ApplyNoteSpec(ref end, spec);
            if (DebugExperimentNotes) DebugNote($"[ExperimentDebug] {label} end after ApplyNoteSpec", end);
            ResetRuntimeFlags(ref end);
            end.isLongPressEnd = true;
            end.longPressPTick = startTickDecimal;
            end.endIndex = endIndex;
            end.longPressNum = longPressCount;
            musicList.Add(end);
            if (logInserted) LogInsertedNote(label + " end", end);
            return true;
        }

        public static void ApplyNoteSpec(ref MusicData note, ExperimentNoteSpec spec)
        {
            if (DebugExperimentNotes)
            {
                DebugMsg($"[ExperimentDebug] ApplyNoteSpec begin label={spec.Label}");
                DebugNote("[ExperimentDebug] ApplyNoteSpec input", note);
            }

            var currentNoteData = note.noteData;
            var configData = CloneMusicConfigData(note.configData);

            string uid = !string.IsNullOrEmpty(spec.Uid) ? spec.Uid : currentNoteData?.uid;
            int noteType = spec.NoteType >= 0 ? spec.NoteType : (int)(currentNoteData?.type ?? 0);

            // 음표·하트는 일반 노트를 복제해서 만들면 판정 관련 필드가 일반 노트 값으로 남아,
            // 먹는 아이템이 아니라 타격 판정(PERFECT)으로 집계됐습니다(neon: PERFECT 888 = 콤보 863 + 음표 25).
            // 공식 곡은 PERFECT와 최고 콤보가 같습니다. 게임의 공식 노트 표에서 해당 uid 행을 바탕으로 삼습니다.
            NoteConfigData noteData;
            NoteConfigData official = null;
            bool usesOfficialRow = IsOfficialRowNoteType(noteType) && TryCloneOfficialNoteConfig(uid, currentNoteData, out official);
            if (usesOfficialRow)
            {
                // MoveNote가 미리 기록한 id를 유지합니다(비-BMS 폴백 경로에서는 SortBmsNotesByShowTick이 돌지 않으므로 필수).
                if (currentNoteData != null && !string.IsNullOrEmpty(currentNoteData.id))
                {
                    official.id = currentNoteData.id;
                }
                noteData = official;
            }
            else
            {
                noteData = CloneNoteConfigData(currentNoteData) ?? new NoteConfigData();
            }
            int pathway = spec.Pathway >= 0 ? spec.Pathway : noteData.pathway;

            if (spec.IsLong) noteType = NoteTypes.Long;
            if (spec.IsMul) noteType = NoteTypes.Sandbag;

            noteData.uid = uid;
            // mirror_uid를 uid와 동일하게 설정
            noteData.mirror_uid = uid;
            if (!string.IsNullOrEmpty(spec.IbmsId))
            {
                noteData.ibms_id = spec.IbmsId;
                if (TryParseBase36Int(spec.IbmsId, out int parsedBmsUid))
                {
                    noteData.m_BmsUid = (Il2CppPeroPeroGames.GlobalDefines.BmsNodeUid)parsedBmsUid;
                }
            }
            noteData.type = (uint)noteType;
            noteData.pathway = pathway;

            // 홀드 노트는 isShowPlayEffect=false, 나머지는 true로 명시 설정
            // (공식 행을 바탕으로 한 아이템 노트는 공식 값을 그대로 둡니다)
            if (!usesOfficialRow) noteData.isShowPlayEffect = noteType != NoteTypes.Long;

            // effect가 비어있거나 "0"이면 "1"로 보정 (파티클 이펙트 재생 보장)
            if (!usesOfficialRow && (string.IsNullOrEmpty(noteData.effect) || noteData.effect == "0"))
            {
                noteData.effect = "1";
            }

            if (!string.IsNullOrEmpty(uid))
            {
                if (int.TryParse(uid, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedNoteUid))
                {
                    noteData.noteUid = parsedNoteUid;
                }
                if (!string.IsNullOrEmpty(spec.BossAction) && uid.Length >= 2)
                {
                    noteData.scene = "scene_" + UidCode.Scene(uid);
                }
            }

            if (!string.IsNullOrEmpty(spec.Scene))
            {
                noteData.scene = spec.Scene;
            }

            noteData.sceneChangeNames = null;

            if (!(usesOfficialRow && NoteTypes.IsOfficialGimmick(noteType) && string.IsNullOrEmpty(spec.PrefabName) && !string.IsNullOrEmpty(noteData.prefab_name)))
            {
                string resolvedPrefab = ResolvePrefabName(spec, noteType, uid, pathway);
                if (resolvedPrefab != null) noteData.prefab_name = resolvedPrefab;
            }

            string resolvedKeyAudio = ResolveKeyAudio(spec, noteType, uid);
            if (resolvedKeyAudio != null) noteData.key_audio = resolvedKeyAudio;

            if (!string.IsNullOrEmpty(spec.BossAction))
            {
                noteData.boss_action = spec.BossAction;
            }

            if (spec.Speed >= 0.0)
            {
                noteData.speed = (int)System.Math.Round(spec.Speed);
            }
            else
            {
                int uidSpeed = UidCode.Speed(uid);
                if (uidSpeed >= 2)
                {
                    // 공식 노트의 speed 필드는 uid 속도 자리와 늘 같았습니다. 복제 원본(속도 1) 값을 남기지 않습니다.
                    noteData.speed = uidSpeed;
                }
            }

            // des is intentionally not overridden by spec

            if (configData != null && !string.IsNullOrEmpty(uid))
            {
                configData.note_uid = uid;
                configData.pathway = pathway;
            }

            note.noteData = noteData;
            note.configData = configData;

            if (DebugExperimentNotes)
            {
                DebugMsg($"[ExperimentDebug] ApplyNoteSpec resolved uid={uid}, noteType={noteType}, pathway={pathway}, scene={noteData.scene}, prefab={noteData.prefab_name}, keyAudio={noteData.key_audio}");
                DebugNote("[ExperimentDebug] ApplyNoteSpec output", note);
            }
        }

        public static void MoveNote(ref MusicData note, int objId, double tick, double length, ExperimentNoteSpec spec)
        {
            bool isBossEvent = spec?.NoteType == NoteTypes.Boss && !string.IsNullOrWhiteSpace(spec.BossAction);
            double normalizedConfigTime = isBossEvent ? tick : NormalizeChartValue(tick);
            double normalizedTick = NormalizeTimingValue(isBossEvent ? tick + BossEventTickOffset : tick);
            double normalizedDt = NormalizeTimingValue(GetEffectiveDt(note, spec));
            double normalizedShowTick = NormalizeChartValue(normalizedTick - normalizedDt);

            note.objId = (short)objId;
            note.tick = (Il2CppSystem.Decimal)normalizedTick;
            note.dt = (Il2CppSystem.Decimal)normalizedDt;
            note.showTick = (Il2CppSystem.Decimal)normalizedShowTick;

            // noteData/configData는 IL2CPP 값 타입이라 getter 호출 자체가 il2cpp_value_box로 새 박스에 복사해 돌려줍니다.
            // null 검사 때 한 번, 지역 변수 대입 때 한 번 두 번 읽지 않도록 1회만 꺼내 고친 뒤 setter로 되돌려 씁니다.
            var noteData = note.noteData;
            if (noteData != null)
            {
                noteData.id = objId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                note.noteData = noteData;
            }

            var configData = note.configData;
            if (configData != null)
            {
                configData.id = objId;
                configData.time = (Il2CppSystem.Decimal)(isBossEvent ? normalizedConfigTime : normalizedTick);
                configData.length = (Il2CppSystem.Decimal)NormalizeChartValue(length);
                note.configData = configData;
            }
        }

        private static bool hasCachedZeroDecimal;
        private static Il2CppSystem.Decimal cachedZeroDecimal;

        public static void ResetRuntimeFlags(ref MusicData note)
        {
            if (!hasCachedZeroDecimal)
            {
                cachedZeroDecimal = (Il2CppSystem.Decimal)0.0;
                hasCachedZeroDecimal = true;
            }

            note.doubleIdx = 0;
            note.sameTickNoteIdx = null;
            note.isDouble = false;
            note.isLongPressing = false;
            note.isLongPressEnd = false;
            note.longPressPTick = cachedZeroDecimal;
            note.endIndex = 0;
            note.longPressNum = 0;

            var noteData = note.noteData;
            if (noteData != null)
            {
                string uid = noteData.uid ?? string.Empty;
                if (noteData.type == NoteTypes.SceneToggle || NoteTypes.IsOfficialGimmick((int)noteData.type) || uid.StartsWith("0004", StringComparison.Ordinal))
                {
                    note.doubleIdx = -1;
                }
                else if (noteData.type == NoteTypes.Boss && !string.IsNullOrWhiteSpace(noteData.boss_action))
                {
                    note.doubleIdx = -1;
                }
            }
        }

        private static bool TryParseBase36Int(string raw, out int result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(raw)) return false;

            long value = 0;
            string trimmed = raw.Trim();
            for (int i = 0; i < trimmed.Length; i++)
            {
                char ch = trimmed[i];
                int digit;
                if (ch >= '0' && ch <= '9') digit = ch - '0';
                else if (ch >= 'A' && ch <= 'Z') digit = ch - 'A' + 10;
                else if (ch >= 'a' && ch <= 'z') digit = ch - 'a' + 10;
                else return false;

                value = (value * 36L) + digit;
                if (value > int.MaxValue) return false;
            }

            result = (int)value;
            return true;
        }
    }
}
