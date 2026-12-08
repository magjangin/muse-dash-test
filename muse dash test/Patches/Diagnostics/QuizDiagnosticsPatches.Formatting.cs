using Il2CppAssets.Scripts.Database;
using Il2CppFormulaBase;
using Il2CppGameCore.GameObjectLogics.GameObjectManager._2025FoolActivity;
using Il2CppGameCore.GameObjectLogics.GameObjectManager.BattleQuestion;
using Il2CppGameLogic;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace muse_dash_test
{
    public static partial class QuizDiagnosticsPatches
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void LogFoolHandler(string phase, Il2CppSystem.Collections.Generic.List<MusicData> musicDatas)
        {
            // 모든 곡의 로드마다 불리므로, 버려질 판(일반 곡)에서는 노트 순회와 문자열 조립을 건너뜁니다.
            if (!GimmickDiagLog.IsCapturing) return;

            string curUid = TryGetCurrentUid() ?? "(null)";
            if (musicDatas == null)
            {
                GimmickDiagLog.Write($"[QuizDiag] StageBattleComponent.FoolHandler.{phase}(uid={curUid}, list=null)");
                return;
            }

            int total = musicDatas.Count;
            int quizCount = 0;
            var samples = new List<string>(MaxFoolHandlerSampleNotes);

            for (int i = 0; i < total; i++)
            {
                MusicData md = musicDatas[i];
                NoteConfigData nd = md.noteData;
                string uid = nd != null ? (nd.uid ?? string.Empty) : string.Empty;
                int noteType = nd != null ? (int)nd.type : -1;

                if (uid == "001101" || uid == "001102" || noteType == 50 || noteType == 51)
                {
                    quizCount++;
                    if (samples.Count < MaxFoolHandlerSampleNotes)
                    {
                        samples.Add(FormatMusicData(md));
                    }
                }
            }

            GimmickDiagLog.Write($"[QuizDiag] StageBattleComponent.FoolHandler.{phase}(uid={curUid}, total={total}, quizNotes={quizCount})");
            for (int i = 0; i < samples.Count; i++)
            {
                GimmickDiagLog.Write($"[QuizDiag]   FoolHandler.{phase} sample[{i}]: {samples[i]}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string TryGetCurrentUid()
        {
            try
            {
                return GlobalDataBase.dbMusicTag?.CurMusicInfo()?.uid;
            }
            catch
            {
                return null;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string FormatFoolPoints(FoolQaActManager manager)
        {
            if (manager == null)
            {
                return "manager=null";
            }

            try
            {
                FoolQaActData data = manager.Data ?? manager.m_ActData;
                if (data == null)
                {
                    return "data=null";
                }

                return $"rolePt={data.RoleBattlePoint}, bossPt={data.BossBattlePoint}, lost={manager.m_BossHitLostPoint}, bossMul={manager.m_IsBossMul}";
            }
            catch (Exception ex)
            {
                return $"ptErr={ex.Message}";
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string TryFormatCurrentContextState()
        {
            try
            {
                BattleQuestionContext ctx = BattleQuestionCoreController.Context;
                return ctx != null ? FormatQuestionState(ctx.CurQuestionInfo) : "ctx=null";
            }
            catch (Exception ex)
            {
                return $"ctxErr={ex.Message}";
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string FormatMusicData(MusicData md)
        {
            try
            {
                NoteConfigData nd = md.noteData;
                string uid = nd != null ? (nd.uid ?? "(null)") : "(nd-null)";
                string typeStr = nd != null ? ((int)nd.type).ToString(CultureInfo.InvariantCulture) : "-1";
                string prefab = nd != null ? (nd.prefab_name ?? "(null)") : "(null)";
                string pathway = nd != null ? nd.pathway.ToString(CultureInfo.InvariantCulture) : "-";
                string tickStr = MusicDecimalText.Parse(md.tick.ToString()).ToString("0.###", CultureInfo.InvariantCulture);
                string dtStr = MusicDecimalText.Parse(md.dt.ToString()).ToString("0.###", CultureInfo.InvariantCulture);
                return $"objId={md.objId}, uid={uid}, type={typeStr}, tick={tickStr}, dt={dtStr}, prefab={prefab}, pathway={pathway}";
            }
            catch (Exception ex)
            {
                return $"mdErr={ex.Message}";
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string FormatQuestionState(BattleQuestionState state)
        {
            try
            {
                DBLocalizedBattleQuestion q = state.question;
                var sb = new StringBuilder();
                sb.Append("bindNoteId=").Append(state.bindNoteId);
                sb.Append(", airIsRight=").Append(state.airIsRight);
                if (q == null)
                {
                    sb.Append(", q=null");
                }
                else
                {
                    sb.Append(", qId=").Append(q.m_QuestionId ?? "(null)");
                    sb.Append(", qStr=").Append(Truncate(q.m_QuestionStr, 40));
                    sb.Append(", right=").Append(Truncate(q.m_RightAnswer, 24));
                    sb.Append(", wrong=").Append(Truncate(q.m_WrongAnswer, 24));
                }
                return sb.ToString();
            }
            catch (Exception ex)
            {
                return $"qStateErr={ex.Message}";
            }
        }

        private static string Truncate(string text, int maxLen)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "(empty)";
            }

            string singleLine = text.Replace("\r", " ").Replace("\n", " ");
            return singleLine.Length <= maxLen ? singleLine : singleLine.Substring(0, maxLen) + "...";
        }
    }
}
