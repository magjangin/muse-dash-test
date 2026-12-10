using HarmonyLib;
using Il2CppAssets.Scripts.Database;
using Il2CppGameLogic;

namespace muse_dash_test
{
    // DBStageInfo.SetRuntimeMusicData 하모니 패치
    [HarmonyPatch(typeof(DBStageInfo), nameof(DBStageInfo.SetRuntimeMusicData),
        new System.Type[] { typeof(Il2CppSystem.Collections.Generic.List<MusicData>) })]
    public partial class DBStageInfo_SetRuntimeMusicData_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart;
        private const double BaseDt = 1.47;

        private const double BossProjectileDt = 0.7;

        private const double BossEventTickOffset = 0.0;

        private const double LongMiddleStep = 0.1;

        // 주입되는 모든 커스텀 노트는 "현재 로드된 순정 곡"의 이 인덱스 노트를 복제해 만듭니다.
        // 즉 템플릿이 호스트 곡에 의존합니다. ResetRuntimeFlags가 롱/더블 런타임 상태는 지우지만
        // noteData의 des/key_audio/scene 같은 필드는 호스트 곡 것을 물려받으므로,
        // 호스트로 쓰는 순정 곡을 바꾸면 노트 연출이 달라질 수 있습니다.
        private const int SourceNoteIndex = 1;

        private static readonly bool DebugExperimentNotes = false;

        // 여기만 수정하면 됩니다. 자세한 규칙은 docs/experiments/NOTE_EXPERIMENTS.md를 참고하세요.
        // NoteType: 1=일반, 2=톱니, 3=롱, 6=하트, 7=음표, 8=샌드백
        // Pathway: 0=지상, 1=공중
        // Speed, Dt는 -1이면 자동/원본 로직을 사용합니다.
        private static readonly ExperimentNoteSpec[] ExperimentNotes =
        {
            // 이 배열만 수정하면 됩니다.
            // 줄을 복사/삭제하면서 원하는 노트만 남기세요.
            new ExperimentNoteSpec { Label = "보스1 등장", Uid = "050101", NoteType = 0, Pathway = 0, StartTick = 15.0, BossAction = "in" },
            new ExperimentNoteSpec { Label = "보스1 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, StartTick = 22.0, BossAction = "out" },


            // 원하는 실험은 아래 예시를 복사해서 주석을 해제하세요.
            // new ExperimentNoteSpec { Label = "지상 일반 8개", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Count = 8, Interval = 0.25 },
            // new ExperimentNoteSpec { Label = "공중 일반 4개", Uid = "051004", NoteType = 1, Pathway = 1, StartTick = 17.5, Count = 4, Interval = 0.5 },
            // new ExperimentNoteSpec { Label = "속도/dt 직접 지정", Uid = "051001", NoteType = 1, Pathway = 0, StartTick = 15.0, Speed = 12.0, Dt = 0.75 },
            // new ExperimentNoteSpec { Label = "롱노트 1개", Uid = "050201", NoteType = 3, Pathway = 0, IsLong = true, StartTick = 20.0, Length = 1.6 },
            // new ExperimentNoteSpec { Label = "샌드백 1개", Uid = "020401", NoteType = 8, Pathway = 0, IsMul = true, StartTick = 24.0, Length = 1.2 },

            // 보스 액션 트리거(type 0)는 empty_000, 보스 발사체(type 1)는 일반 노트 프리팹을 씁니다.
            // 보스 발사체만 만들 때는 BossAction을 비우면 됩니다.
            // 070601 => boss_far_atk_1_R, 070604 => boss_far_atk_1_L, 070701 => boss_far_atk_2, Dt=0.7 권장.
            // new ExperimentNoteSpec { Label = "보스 등장", Uid = "050101", NoteType = 0, Pathway = 0, BossAction = "in", StartTick = 15.0 },
            // new ExperimentNoteSpec { Label = "보스 원거리1 시작", Uid = "050107", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_start", StartTick = 16.0 },
            // new ExperimentNoteSpec { Label = "보스 원거리1 후속(종료)", Uid = "050108", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_1_end", StartTick = 17.0 },
            // new ExperimentNoteSpec { Label = "보스 원거리2 시작", Uid = "050109", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_start", StartTick = 18.0 },
            // new ExperimentNoteSpec { Label = "보스 원거리2 후속(종료)", Uid = "050110", NoteType = 0, Pathway = 0, BossAction = "boss_far_atk_2_end", StartTick = 19.0 },
            // new ExperimentNoteSpec { Label = "보스 퇴장", Uid = "050102", NoteType = 0, Pathway = 0, BossAction = "out", StartTick = 22.0 },
        };

        public class ExperimentNoteSpec
        {
            public string Label = "note";
            public string Uid = "";
            public string Des = "";
            public string PrefabName = "";
            public string KeyAudio = "";
            public string BossAction = "";
            public string BossName = "";
            public int BossScene = -1;
            public string Scene = "";
            public string IbmsId = "";
            public System.Collections.Generic.List<string> SceneChangeNames = null;
            public int NoteType = -1;
            public int Pathway = -1;
            public bool IsLong = false;
            public bool IsMul = false;
            public double StartTick = 15.0;
            public int Count = 1;
            public double Interval = 1.0;
            public double Length = 0.0;
            public double Speed = -1.0;
            public double Dt = -1.0;
        }

        public static void Postfix(DBStageInfo __instance)
        {
            try
            {
                if (__instance == null) return;

                // 진입 시점에 안전하게 현재 선택된 곡 UID를 확인하여 플래그 재업데이트
                string uid = CustomPlaySession.Current.LastKnownMusicUid;

                if (!string.IsNullOrEmpty(uid))
                {
                    CustomPlaySession.Current.RememberMusicSelection(uid);
                }

                ModLogger.Verbose($"DBStageInfo.SetRuntimeMusicData 호출됨: activeUid={uid ?? "(null)"}");

                // [진단] 주입 후 호출 스택 확인 — 이 데이터가 어디로 흘러가는지 역추적.
                // 매 호출(순정 곡 포함)마다 전체 스택을 찍으면 로그가 폭발하므로,
                // 이 서브시스템의 다른 진단 로그들과 동일하게 DebugExperimentNotes 플래그로 게이트한다.
                if (DebugExperimentNotes)
                {
                    ModLogger.Msg("[SetRuntimeMusicData.StackTrace] ↓ 호출 스택");
                    ModLogger.Msg(new System.Diagnostics.StackTrace(true).ToString());
                }

                if (!CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    ModLogger.Verbose($"[ExperimentChart] 적용 건너뜀: {CustomPlaySession.Current.LastApplyDecisionDescription} (현재 UID: {uid ?? "(null)"}, apply={CustomPlaySession.Current.ShouldApplyExperimentChart}, reason={CustomPlaySession.Current.LastApplyDecisionReasonCode}, isExperimentModeActive={CustomPlaySession.Current.IsExperimentModeActive}, selectedUid={CustomPlaySession.Current.SelectedMusicUid}, lastClickedUid={CustomPlaySession.Current.LastClickedMusicUid})");
                    DumpMusicList(__instance);
                    return;
                }

                ModLogger.Verbose($"[ExperimentChart] 적용 시작: uid={uid ?? "(null)"}, reason={CustomPlaySession.Current.LastApplyDecisionReasonCode}, detail={CustomPlaySession.Current.LastApplyDecisionDescription}, isExperimentModeActive={CustomPlaySession.Current.IsExperimentModeActive}, selectedUid={CustomPlaySession.Current.SelectedMusicUid}, lastClickedUid={CustomPlaySession.Current.LastClickedMusicUid}");
                // 이 배틀에서 쓸 채보의 지문을 지금 고정합니다. 결과 저장은 이 값을 써서, 플레이 중 파일이 바뀌어도 기록이 섞이지 않습니다.
                int difficulty = CustomRecordStore.ResolveBattleDifficulty();
                CustomPlaySession.Current.RememberBattleChart(uid, difficulty, muse_dash_test.ChartFingerprint.ForUid(uid, difficulty));
                ApplyExperimentChart(__instance, uid, difficulty);
            }
            catch (System.Exception ex)
            {
                ModLogger.ErrorOnce("DBStageInfo.SetRuntimeMusicData", "실험 차트 적용 중 예외 발생", ex);
            }
        }
    }
}
