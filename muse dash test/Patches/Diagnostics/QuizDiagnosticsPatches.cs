using HarmonyLib;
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
    /// <summary>
    /// 2025 만우절 퀴즈 배틀(<c>84-0</c> <c>FoolQaActManager</c>) 및 <c>BattleQuestion</c> / 물음표 노트(<c>001101</c>·<c>001102</c>)
    /// 메서드 흐름을 관찰하는 진단 전용 패치입니다. 게임 동작은 전혀 바꾸지 않습니다.
    /// <see cref="ModConfig.EnableQuizDiagnostics"/>(기본 false)가 켜졌을 때만 훅을 설치하고 Info([QuizDiag]) 로그를 남깁니다.
    /// </summary>
    [HarmonyPatch]
    public static class QuizDiagnosticsPatches
    {
        private const int MaxFoolHandlerSampleNotes = 10;

        private static string lastSelectUid = string.Empty;
        private static bool? lastSelectResult;

        public static bool Prepare() => ModConfig.EnableQuizDiagnostics;

        [HarmonyPatch(typeof(StageBattleComponent), "FoolHandler", new Type[] { typeof(Il2CppSystem.Collections.Generic.List<MusicData>) })]
        [HarmonyPrefix]
        public static void StageBattleComponent_FoolHandler_Prefix(Il2CppSystem.Collections.Generic.List<MusicData> musicDatas)
        {
            try
            {
                LogFoolHandler("Prefix", musicDatas);
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] StageBattleComponent.FoolHandler Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(StageBattleComponent), "FoolHandler", new Type[] { typeof(Il2CppSystem.Collections.Generic.List<MusicData>) })]
        [HarmonyPostfix]
        public static void StageBattleComponent_FoolHandler_Postfix(Il2CppSystem.Collections.Generic.List<MusicData> musicDatas)
        {
            try
            {
                LogFoolHandler("Postfix", musicDatas);
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] StageBattleComponent.FoolHandler Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.IsSelectFoolQaActSong), new Type[0])]
        [HarmonyPostfix]
        public static void FoolQaActManager_IsSelectFoolQaActSong_Postfix(bool __result)
        {
            try
            {
                string curUid = TryGetCurrentUid() ?? "(null)";
                if (lastSelectResult == __result && string.Equals(lastSelectUid, curUid, StringComparison.Ordinal))
                {
                    return;
                }

                lastSelectUid = curUid;
                lastSelectResult = __result;
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.IsSelectFoolQaActSong() -> {__result} (uid={curUid})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] IsSelectFoolQaActSong Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.ReplaceLegendRoleAndElfinInCurrentScene), new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_ReplaceLegendRoleAndElfin_Prefix()
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.ReplaceLegendRoleAndElfinInCurrentScene() (uid={TryGetCurrentUid() ?? "(null)"})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] ReplaceLegendRoleAndElfinInCurrentScene Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.GamePreload), new Type[] { typeof(BattleQuestionCoreController) })]
        [HarmonyPostfix]
        public static void FoolQaActManager_GamePreload_Postfix(FoolQaActManager __instance, BattleQuestionCoreController ctrl)
        {
            try
            {
                bool hasActData = __instance != null && __instance.m_ActData != null;
                bool hasActView = __instance != null && __instance.m_ActView != null;
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.GamePreload(ctrl={(ctrl != null)}, actData={hasActData}, actView={hasActView})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GamePreload Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.GameStart), new Type[0])]
        [HarmonyPostfix]
        public static void FoolQaActManager_GameStart_Postfix(FoolQaActManager __instance)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.GameStart() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GameStart Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), "OnAnswerCompleted", new Type[] { typeof(MusicData), typeof(bool) })]
        [HarmonyPostfix]
        public static void FoolQaActManager_OnAnswerCompleted_Postfix(FoolQaActManager __instance, MusicData md, bool answerResult)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.OnAnswerCompleted(answerResult={answerResult}, {FormatFoolPoints(__instance)}, {FormatMusicData(md)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] OnAnswerCompleted Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), "ShowCharacterRepliedEffects", new Type[] { typeof(MusicData), typeof(bool) })]
        [HarmonyPrefix]
        public static void FoolQaActManager_ShowCharacterRepliedEffects_Prefix(MusicData md, bool answerRes)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.ShowCharacterRepliedEffects(answerRes={answerRes}, {FormatMusicData(md)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] ShowCharacterRepliedEffects Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), "OnBossEnter", new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_OnBossEnter_Prefix(FoolQaActManager __instance)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.OnBossEnter() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] OnBossEnter Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), "GameVictory", new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_GameVictory_Prefix(FoolQaActManager __instance)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.GameVictory() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GameVictory Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), "GameOnFailed", new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_GameOnFailed_Prefix(FoolQaActManager __instance)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.GameOnFailed() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GameOnFailed Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), "GameEndFailed", new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_GameEndFailed_Prefix(FoolQaActManager __instance)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.GameEndFailed() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GameEndFailed Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.GameEnd), new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_GameEnd_Prefix(FoolQaActManager __instance)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] FoolQaActManager.GameEnd() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GameEnd Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionData), nameof(BattleQuestionData.InitData), new Type[0])]
        [HarmonyPostfix]
        public static void BattleQuestionData_InitData_Postfix(BattleQuestionData __instance)
        {
            try
            {
                if (__instance == null)
                {
                    ModLogger.Msg("[QuizDiag] BattleQuestionData.InitData() -> instance=null");
                    return;
                }

                int qCount = __instance.m_BattleQuestionList != null ? __instance.m_BattleQuestionList.Count : -1;
                int locCount = __instance.m_BattleQuestionLocalizedList != null ? __instance.m_BattleQuestionLocalizedList.Count : -1;
                ModLogger.Msg($"[QuizDiag] BattleQuestionData.InitData() -> inited={__instance.m_DataInited}, list={qCount}, localized={locCount}, showNum={__instance.m_ShowQuestionNumber}");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionData.InitData Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionData), nameof(BattleQuestionData.RandomSelectQuestion), new Type[0])]
        [HarmonyPostfix]
        public static void BattleQuestionData_RandomSelectQuestion_Postfix(BattleQuestionState __result)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] BattleQuestionData.RandomSelectQuestion() -> {FormatQuestionState(__result)}");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionData.RandomSelectQuestion Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionContext), nameof(BattleQuestionContext.ResetShowQuestion), new Type[0])]
        [HarmonyPostfix]
        public static void BattleQuestionContext_ResetShowQuestion_Postfix(BattleQuestionContext __instance)
        {
            try
            {
                string stateText = __instance != null ? FormatQuestionState(__instance.CurQuestionInfo) : "ctx=null";
                ModLogger.Msg($"[QuizDiag] BattleQuestionContext.ResetShowQuestion() -> {stateText}");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionContext.ResetShowQuestion Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionContext), nameof(BattleQuestionContext.ClearShowQuestion), new Type[0])]
        [HarmonyPostfix]
        public static void BattleQuestionContext_ClearShowQuestion_Postfix(BattleQuestionContext __instance)
        {
            try
            {
                string stateText = __instance != null ? FormatQuestionState(__instance.CurQuestionInfo) : "ctx=null";
                ModLogger.Msg($"[QuizDiag] BattleQuestionContext.ClearShowQuestion() -> {stateText}");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionContext.ClearShowQuestion Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionContext), nameof(BattleQuestionContext.BindData), new Type[0])]
        [HarmonyPostfix]
        public static void BattleQuestionContext_BindData_Postfix(BattleQuestionContext __instance)
        {
            try
            {
                bool hasData = __instance != null && __instance.m_Data != null;
                ModLogger.Msg($"[QuizDiag] BattleQuestionContext.BindData() -> hasData={hasData}");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionContext.BindData Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionContext), nameof(BattleQuestionContext.BindView), new Type[] { typeof(BaseBattleQuestionView) })]
        [HarmonyPostfix]
        public static void BattleQuestionContext_BindView_Postfix(BaseBattleQuestionView view)
        {
            try
            {
                string viewName = view != null ? view.GetType().Name : "(null)";
                ModLogger.Msg($"[QuizDiag] BattleQuestionContext.BindView(view={viewName})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionContext.BindView Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), "Awake", new Type[0])]
        [HarmonyPostfix]
        public static void BattleQuestionCoreController_Awake_Postfix(BattleQuestionCoreController __instance)
        {
            try
            {
                bool hasUi = __instance != null && __instance.m_UiShowCanvas != null;
                bool hasCam = __instance != null && __instance.m_BattleQuestionCamera != null;
                bool hasView = __instance != null && __instance.m_View != null;
                ModLogger.Msg($"[QuizDiag] BattleQuestionCoreController.Awake(ui={hasUi}, cam={hasCam}, view={hasView})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.Awake Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), "OnQuestionShow", new Type[] { typeof(MusicData) })]
        [HarmonyPostfix]
        public static void BattleQuestionCoreController_OnQuestionShow_Postfix(MusicData md)
        {
            try
            {
                string stateText = TryFormatCurrentContextState();
                ModLogger.Msg($"[QuizDiag] BattleQuestionCoreController.OnQuestionShow({FormatMusicData(md)}, {stateText})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.OnQuestionShow Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), "OnQuestionAnswered", new Type[] { typeof(MusicData) })]
        [HarmonyPostfix]
        public static void BattleQuestionCoreController_OnQuestionAnswered_Postfix(MusicData md)
        {
            try
            {
                string stateText = TryFormatCurrentContextState();
                ModLogger.Msg($"[QuizDiag] BattleQuestionCoreController.OnQuestionAnswered({FormatMusicData(md)}, {stateText})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.OnQuestionAnswered Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), "OnGameFailed", new Type[0])]
        [HarmonyPrefix]
        public static void BattleQuestionCoreController_OnGameFailed_Prefix()
        {
            try
            {
                ModLogger.Msg("[QuizDiag] BattleQuestionCoreController.OnGameFailed()");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.OnGameFailed Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), "OnAutoPlayStateChanged", new Type[] { typeof(bool) })]
        [HarmonyPrefix]
        public static void BattleQuestionCoreController_OnAutoPlayStateChanged_Prefix(bool isAutoPlay)
        {
            try
            {
                ModLogger.Msg($"[QuizDiag] BattleQuestionCoreController.OnAutoPlayStateChanged(isAutoPlay={isAutoPlay})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.OnAutoPlayStateChanged Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), "OnDestroy", new Type[0])]
        [HarmonyPrefix]
        public static void BattleQuestionCoreController_OnDestroy_Prefix()
        {
            try
            {
                ModLogger.Msg("[QuizDiag] BattleQuestionCoreController.OnDestroy()");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.OnDestroy Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolLegendBattleQuestionView), "Start", new Type[0])]
        [HarmonyPostfix]
        public static void FoolLegendBattleQuestionView_Start_Postfix(FoolLegendBattleQuestionView __instance)
        {
            try
            {
                if (__instance == null)
                {
                    ModLogger.Msg("[QuizDiag] FoolLegendBattleQuestionView.Start() -> instance=null");
                    return;
                }

                ModLogger.Msg(
                    $"[QuizDiag] FoolLegendBattleQuestionView.Start(delay={__instance.m_QuestionShowDelay.ToString("0.###", CultureInfo.InvariantCulture)}, " +
                    $"canvas={(__instance.m_ViewCanvas != null)}, txtQ={(__instance.m_TxtQuestion != null)}, " +
                    $"txtAir={(__instance.m_TxtAnswerAir != null)}, txtGround={(__instance.m_TxtAnswerGround != null)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] FoolLegendBattleQuestionView.Start Postfix 예외: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void LogFoolHandler(string phase, Il2CppSystem.Collections.Generic.List<MusicData> musicDatas)
        {
            string curUid = TryGetCurrentUid() ?? "(null)";
            if (musicDatas == null)
            {
                ModLogger.Msg($"[QuizDiag] StageBattleComponent.FoolHandler.{phase}(uid={curUid}, list=null)");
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

            ModLogger.Msg($"[QuizDiag] StageBattleComponent.FoolHandler.{phase}(uid={curUid}, total={total}, quizNotes={quizCount})");
            for (int i = 0; i < samples.Count; i++)
            {
                ModLogger.Msg($"[QuizDiag]   FoolHandler.{phase} sample[{i}]: {samples[i]}");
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
