using Il2CppAssets.Scripts.Database;
using Il2CppGameLogic;
using System;

namespace muse_dash_test
{
    // 실험 차트 디버깅용 덤프/로깅 헬퍼. 게임 로직에는 영향을 주지 않습니다.
    public partial class DBStageInfo_SetRuntimeMusicData_Patch
    {
        // DebugExperimentNotes 플래그를 내부에서 검사하는 게이트 래퍼들.
        // 호출부에서 매번 'if (DebugExperimentNotes)'를 반복하지 않도록 해 파이프라인 가독성을 높입니다.
        private static void DebugMsg(string message)
        {
            if (DebugExperimentNotes) ModLogger.Msg(message);
        }

        private static void DebugNote(string label, MusicData note)
        {
            if (DebugExperimentNotes) LogNoteState(label, note);
        }

        private static void DebugSpec(string label, ExperimentNoteSpec spec)
        {
            if (DebugExperimentNotes) LogSpec(label, spec);
        }

        public static void DumpMusicList(DBStageInfo __instance)
        {
            var musicList = __instance.musicList;
            if (musicList == null)
            {
                return;
            }

            // 원본 차트 전체 노트 중 모드 표준 노트를 제외한 신규/미등록 노트(UID 및 NoteType > 17) 서치 로그
            LogUnregisteredOriginalChartNotes(musicList);
        }

        /// <summary>
        /// 원본 차트(공식 곡) 덤프 시, 모드 기본 노트 UID 및 표준 NoteType(0~17)을 제외한
        /// 새로운/미등록 노트(UID 및 NoteType > 17)를 감지하여 덤프 출력합니다.
        /// </summary>
        public static void LogUnregisteredOriginalChartNotes(Il2CppSystem.Collections.Generic.List<MusicData> musicList)
        {
            // 공식 곡을 플레이할 때마다 수백~수천 노트의 값 타입 박싱·문자열 마샬링을 일으키므로 Verbose일 때만 훑습니다.
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
            if (musicList == null || musicList.Count == 0) return;

            var loggedUids = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            int newNoteTotalCount = 0;

            ModLogger.Verbose($"[OfficialSceneContext] ★ 원본 차트 신규/미등록 노트(UID & NoteType) 서치 시작 (total={musicList.Count}) ★");

            for (int i = 0; i < musicList.Count; i++)
            {
                var note = musicList[i];
                var noteData = note?.noteData;
                if (noteData == null) continue;

                string uid = noteData.uid ?? string.Empty;
                uint noteTypeVal = (uint)noteData.type;

                // 표준 NoteType (0:None ~ 17:SceneHideOff) + 공식 기믹 노트(10~51) 및 모드 표준 UID 패턴(01~12번 씬 포함)인지 검사
                bool isStandardType = noteTypeVal <= 17 || NoteTypes.IsOfficialGimmick((int)noteTypeVal);
                bool isKnownUidPrefix = isStandardType && (
                    uid.StartsWith("0001", StringComparison.Ordinal) || uid.StartsWith("0002", StringComparison.Ordinal) || uid.StartsWith("0003", StringComparison.Ordinal) ||
                    uid.StartsWith("0004", StringComparison.Ordinal) || uid.StartsWith("0017", StringComparison.Ordinal) ||
                    BmsGimmickNotes.TryLookup(uid, out _) ||
                    IsStandardScenePrefix(uid)
                );

                // 표준 노트(기본 몬스터/블록/홀드/보스/HP/점수/씬체인지)가 아닌 새로운 노트인 경우
                bool isUnregisteredOrNew = !isStandardType || (!string.IsNullOrEmpty(uid) && !isKnownUidPrefix);

                if (isUnregisteredOrNew)
                {
                    newNoteTotalCount++;
                    string key = $"{uid}_type{noteTypeVal}";

                    // 콘솔 중복 출력을 방지하며 고유한 신규 노트 타입/UID만 상세 출력
                    if (loggedUids.Add(key))
                    {
                        string ibmsId = SafeLogValue(() => noteData.ibms_id);
                        string prefab = SafeLogValue(() => noteData.prefab_name);
                        string bossAction = SafeLogValue(() => noteData.boss_action);
                        string pathway = SafeLogValue(() => noteData.pathway);
                        string keyAudio = SafeLogValue(() => noteData.key_audio);
                        string scene = SafeLogValue(() => noteData.scene);
                        string tick = SafeLogValue(() => note.tick);
                        string dt = SafeLogValue(() => note.dt);
                        string showTick = SafeLogValue(() => note.showTick);

                        ModLogger.Verbose(
                            $"[OfficialSceneContext] ★신규/미등록 노트 감지★ index={i}, objId={note.objId}, tick={tick}, dt={dt}, showTick={showTick}, " +
                            $"uid={uid}, ibms_id={ibmsId}, type={noteTypeVal}, scene={scene}, pathway={pathway}, " +
                            $"prefab={prefab}, key_audio={keyAudio}, boss_action={bossAction}"
                        );
                    }
                }
            }

            if (newNoteTotalCount > 0)
            {
                ModLogger.Verbose($"[OfficialSceneContext] ★ 원본 차트 신규/미등록 노트 서치 완료: 감지 노트={newNoteTotalCount}개, 고유 타입={loggedUids.Count}개 ★");
            }
            else
            {
                ModLogger.Verbose("[OfficialSceneContext] ★ 원본 차트 신규/미등록 노트 서치 완료: 감지 노트=0개 ★");
            }
        }

        private static bool IsStandardScenePrefix(string uid)
        {
            if (uid == null || uid.Length < 6) return false;
            char c0 = uid[0], c1 = uid[1];
            return (c0 == '0' && c1 >= '1' && c1 <= '9')
                || (c0 == '1' && c1 >= '0' && c1 <= '2');
        }

        public static void DumpSortedBmsBossContext(Il2CppSystem.Collections.Generic.List<MusicData> musicList, int startIndex)
        {
            // 보스 이벤트마다 앞뒤 ±2 노트를 찍으므로 이벤트 하나당 5줄입니다. 보스 액션이 잦은
            // 채보에서는 이것만으로 수십 줄이 되고, 줄마다 SafeLogValue로 IL2CPP 필드를 다시 읽습니다.
            // 레벨 판정을 순회보다 먼저 둬서 꺼져 있을 때는 리스트를 아예 훑지 않습니다.
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;

            for (int i = startIndex; i < musicList.Count; i++)
            {
                var note = musicList[i];
                if (note.noteData?.type != NoteTypes.Boss || string.IsNullOrWhiteSpace(note.noteData.boss_action))
                {
                    continue;
                }

                ModLogger.Verbose($"[BmsSortedBossContext] === index={i}, action={note.noteData.boss_action} ===");
                int firstIndex = System.Math.Max(startIndex, i - 2);
                int lastIndex = System.Math.Min(musicList.Count - 1, i + 2);
                for (int contextIndex = firstIndex; contextIndex <= lastIndex; contextIndex++)
                {
                    var contextNote = musicList[contextIndex];
                    string role = contextIndex == i ? "EVENT" : contextIndex < i ? "PREV" : "NEXT";
                    ModLogger.Verbose(
                        $"[BmsSortedBossContext] {role} index={contextIndex}, objId={contextNote.objId}, " +
                        $"tick={contextNote.tick}, dt={contextNote.dt}, showTick={contextNote.showTick}, " +
                        $"config.time={SafeLogValue(() => contextNote.configData?.time)}, uid={SafeLogValue(() => contextNote.noteData?.uid)}, " +
                        $"type={SafeLogValue(() => contextNote.noteData?.type)}, boss_action={SafeLogValue(() => contextNote.noteData?.boss_action)}");
                }
            }
        }

        public static void LogOriginalUidMatches(MusicData[] sourceNotes, string targetScene, string targetXx)
        {
            if (sourceNotes == null || string.IsNullOrWhiteSpace(targetScene) || string.IsNullOrWhiteSpace(targetXx))
            {
                return;
            }

            int count = 0;
            for (int i = 0; i < sourceNotes.Length; i++)
            {
                try
                {
                    var note = sourceNotes[i];
                    if (note == null)
                    {
                        continue;
                    }

                    var noteData = note.noteData;
                    if (noteData == null)
                    {
                        continue;
                    }

                    string uid = noteData.uid;
                    if (string.IsNullOrEmpty(uid) || uid.Length < 4)
                    {
                        continue;
                    }

                    string scene = UidCode.Scene(uid);
                    string xxyy = UidCode.Xx(uid);
                    if (!string.Equals(scene, targetScene, System.StringComparison.OrdinalIgnoreCase) || !string.Equals(xxyy, targetXx, System.StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    count++;
                    string type = SafeLogValue(() => noteData.type);
                    string pathway = SafeLogValue(() => noteData.pathway);
                    string pathwayLabel = SafeLogValue(() => GetPathwayLabel(noteData.pathway));
                    string sceneName = SafeLogValue(() => noteData.scene);
                    string prefab = SafeLogValue(() => noteData.prefab_name);
                    string keyAudio = SafeLogValue(() => noteData.key_audio);
                    string bossAction = SafeLogValue(() => noteData.boss_action);
                    string configTime = SafeLogValue(() => note.configData?.time);
                    string configPathway = SafeLogValue(() => note.configData?.pathway);
                    string doubleIdx = SafeLogValue(() => note.doubleIdx);
                    string sameTickNoteIdx = SafeLogValue(() => note.sameTickNoteIdx);
                    string isDouble = SafeLogValue(() => note.isDouble);
                    string jumpNote = SafeLogValue(() => noteData.jumpNote);
                    string score = SafeLogValue(() => noteData.score);
                    string objId = SafeLogValue(() => note.objId);
                    string tick = SafeLogValue(() => note.tick);
                    string dt = SafeLogValue(() => note.dt);
                    string showTick = SafeLogValue(() => note.showTick);

                    ModLogger.Msg($"[ExperimentDebug.Search] 원본 UID 발견: uid={uid}, idx={i}, objId={objId}, tick={tick}, dt={dt}, showTick={showTick}, type={type}, pathway={pathway}({pathwayLabel}), scene={sceneName}, prefab={prefab}, keyAudio={keyAudio}, bossAction={bossAction}, doubleIdx={doubleIdx}, sameTickNoteIdx={sameTickNoteIdx}, isDouble={isDouble}, jumpNote={jumpNote}, score={score}, config.time={configTime}, config.pathway={configPathway}");
                }
                catch (System.Exception ex)
                {
                    ModLogger.Warning($"[ExperimentDebug.Search] 원본 UID 검사 중 예외 발생: idx={i}, error={ex.Message}");
                }
            }

            ModLogger.Msg($"[ExperimentDebug.Search] 원본 UID 검색 완료: scene={targetScene}, xx={targetXx}, count={count}");
        }

        public static void LogInsertedNote(string label, MusicData note)
        {
            // 노트마다 한 줄이고, 그 한 줄을 만들자고 아래에서 IL2CPP 박싱 getter를 열댓 번 두드립니다.
            // 배틀 진입 경로라 버려질 문자열에 그 비용을 치르면 안 됩니다 — CHECKLIST에 적힌 대로
            // 진단 탐침이 노트 많은 곡에서 프로세스를 통째로 날린 적이 있습니다.
            // 그래서 레벨 판정을 필드 접근보다 먼저 둡니다.
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;

            var noteData = note.noteData;
            string uid = noteData?.uid ?? "(null)";
            bool isBmsNote = label != null && label.StartsWith("BMS ", System.StringComparison.OrdinalIgnoreCase);
            if (!isBmsNote && !IsUidMiddlePair(uid, "09")) return;
            var configData = note.configData;
            string prefab = noteData?.prefab_name ?? "(null)";
            string type = noteData != null ? noteData.type.ToString() : "(null)";
            string pathway = noteData != null ? noteData.pathway.ToString() : "(null)";
            string pathwayLabel = noteData != null ? GetPathwayLabel(noteData.pathway) : "(null)";
            string speed = noteData != null ? noteData.speed.ToString() : "(null)";
            string scene = noteData?.scene ?? "(null)";
            string bossAction = noteData?.boss_action ?? "(null)";
            string configTime = configData != null ? configData.time.ToString() : "(null)";
            string effect = noteData?.effect ?? "(null)";
            string isShowPlayEffect = noteData != null ? noteData.isShowPlayEffect.ToString() : "(null)";
            string sceneChangeNames = noteData != null ? FormatSceneChangeNames(noteData.sceneChangeNames) : "(null)";
            string ibmsId = noteData?.ibms_id ?? "(null)";
            ModLogger.Verbose($"실험 노트 추가: {label}, objId={note.objId}, tick={note.tick}, dt={note.dt}, showTick={note.showTick}, config.time={configTime}, speed={speed}, uid={uid}, ibms_id={ibmsId}, type={type}, pathway={pathway}({pathwayLabel}), scene={scene}, sceneChangeNames={sceneChangeNames}, prefab={prefab}, boss_action={bossAction}, effect={effect}, isShowPlayEffect={isShowPlayEffect}");
        }

        // note.noteData.sceneChangeNames(Il2Cpp List<string>)를 사람이 읽기 좋은 형태로 변환합니다.
        private static string FormatSceneChangeNames(Il2CppSystem.Collections.Generic.List<string> names)
        {
            if (names == null) return "(null)";
            try
            {
                var values = new System.Collections.Generic.List<string>();
                for (int i = 0; i < names.Count; i++)
                {
                    values.Add(names[i] ?? "(null)");
                }
                return "[" + string.Join(",", values) + "]";
            }
            catch
            {
                return "(error)";
            }
        }

        public static void LogSpec(string label, ExperimentNoteSpec spec)
        {
            string sceneChangeNames = spec.SceneChangeNames != null ? string.Join(",", spec.SceneChangeNames) : "(null)";
            ModLogger.Msg($"{label}: Label={spec.Label}, Uid={spec.Uid}, NoteType={spec.NoteType}, Pathway={spec.Pathway}, PrefabName={spec.PrefabName}, KeyAudio={spec.KeyAudio}, BossAction={spec.BossAction}, BossName={spec.BossName}, BossScene={spec.BossScene}, Scene={spec.Scene}, IbmsId={spec.IbmsId}, SceneChangeNames={sceneChangeNames}, IsLong={spec.IsLong}, IsMul={spec.IsMul}, StartTick={spec.StartTick}, Count={spec.Count}, Interval={spec.Interval}, Length={spec.Length}, Speed={spec.Speed}, Dt={spec.Dt}");
        }

        public static void LogNoteState(string label, MusicData note)
        {
            string noteUid = SafeLogValue(() => note.noteData?.uid);
            bool isExperimentDebug = label != null && label.StartsWith("[ExperimentDebug]", System.StringComparison.OrdinalIgnoreCase);
            if (!isExperimentDebug && !IsUidMiddlePair(noteUid, "09")) return;
            string noteType = SafeLogValue(() => note.noteData?.type);
            string notePathway = SafeLogValue(() => note.noteData?.pathway);
            string notePathwayLabel = SafeLogValue(() => GetPathwayLabel(note.noteData?.pathway ?? 0));
            string prefab = SafeLogValue(() => note.noteData?.prefab_name);
            string keyAudio = SafeLogValue(() => note.noteData?.key_audio);
            string bossAction = SafeLogValue(() => note.noteData?.boss_action);
            string speed = SafeLogValue(() => note.noteData?.speed);
            string noteUidValue = SafeLogValue(() => note.noteData?.noteUid);
            string bmsUid = SafeLogValue(() => note.noteData?.m_BmsUid);

            string configId = SafeLogValue(() => note.configData?.id);
            string configTime = SafeLogValue(() => note.configData?.time);
            string configUid = SafeLogValue(() => note.configData?.note_uid);
            string configLength = SafeLogValue(() => note.configData?.length);
            string configPathway = SafeLogValue(() => note.configData?.pathway);

            ModLogger.Msg($"{label}: objId={note.objId}, tick={note.tick}, dt={note.dt}, showTick={note.showTick}, note.uid={noteUid}, note.type={noteType}, note.pathway={notePathway}({notePathwayLabel}), note.noteUid={noteUidValue}, note.m_BmsUid={bmsUid}, note.prefab={prefab}, note.speed={speed}, note.key_audio={keyAudio}, note.boss_action={bossAction}, config.id={configId}, config.time={configTime}, config.note_uid={configUid}, config.length={configLength}, config.pathway={configPathway}, isLongPressing={note.isLongPressing}, isLongPressEnd={note.isLongPressEnd}, longPressPTick={note.longPressPTick}, endIndex={note.endIndex}, longPressNum={note.longPressNum}");
        }

        public static string SafeLogValue(System.Func<object> getter)
        {
            try
            {
                object value = getter();
                return value != null ? value.ToString() : "(null)";
            }
            catch (System.Exception ex)
            {
                return $"(예외: {ex.GetType().Name})";
            }
        }
    }
}
