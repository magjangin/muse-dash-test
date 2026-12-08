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
    /// 훅은 항상 설치되며, 기믹 차트(물음표/퀴즈·자동 타격, <c>ChartGimmickOverrideState.EvaluateForBattle</c> 판별)에서만
    /// Info([QuizDiag]) 로그를 남깁니다(<see cref="GimmickDiagLog"/>). 판별 전에 불린 호출은 모아 두었다가 함께 내보냅니다.
    /// <see cref="ModConfig.EnableQuizDiagnostics"/>를 켜면 모든 곡에서 남깁니다. 대상 메서드는 모두 non-virtual입니다(6.7.0 확인).
    /// </summary>
    [HarmonyPatch]
    public static partial class QuizDiagnosticsPatches
    {
        private const int MaxFoolHandlerSampleNotes = 10;

        private static string lastSelectUid = string.Empty;
        private static bool? lastSelectResult;

        public static bool Prepare() => true;

        [HarmonyPatch(typeof(StageBattleComponent), nameof(StageBattleComponent.FoolHandler), new Type[] { typeof(Il2CppSystem.Collections.Generic.List<MusicData>) })]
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

        [HarmonyPatch(typeof(StageBattleComponent), nameof(StageBattleComponent.FoolHandler), new Type[] { typeof(Il2CppSystem.Collections.Generic.List<MusicData>) })]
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
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.IsSelectFoolQaActSong() -> {__result} (uid={curUid})");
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
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.ReplaceLegendRoleAndElfinInCurrentScene() (uid={TryGetCurrentUid() ?? "(null)"})");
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
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.GamePreload(ctrl={(ctrl != null)}, actData={hasActData}, actView={hasActView})");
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
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.GameStart() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GameStart Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.OnAnswerCompleted), new Type[] { typeof(MusicData), typeof(bool) })]
        [HarmonyPostfix]
        public static void FoolQaActManager_OnAnswerCompleted_Postfix(FoolQaActManager __instance, MusicData md, bool answerResult)
        {
            try
            {
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.OnAnswerCompleted(answerResult={answerResult}, {FormatFoolPoints(__instance)}, {FormatMusicData(md)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] OnAnswerCompleted Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.ShowCharacterRepliedEffects), new Type[] { typeof(MusicData), typeof(bool) })]
        [HarmonyPrefix]
        public static void FoolQaActManager_ShowCharacterRepliedEffects_Prefix(MusicData md, bool answerRes)
        {
            try
            {
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.ShowCharacterRepliedEffects(answerRes={answerRes}, {FormatMusicData(md)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] ShowCharacterRepliedEffects Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.OnBossEnter), new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_OnBossEnter_Prefix(FoolQaActManager __instance)
        {
            try
            {
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.OnBossEnter() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] OnBossEnter Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.GameVictory), new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_GameVictory_Prefix(FoolQaActManager __instance)
        {
            try
            {
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.GameVictory() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GameVictory Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.GameOnFailed), new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_GameOnFailed_Prefix(FoolQaActManager __instance)
        {
            try
            {
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.GameOnFailed() ({FormatFoolPoints(__instance)})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] GameOnFailed Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.GameEndFailed), new Type[0])]
        [HarmonyPrefix]
        public static void FoolQaActManager_GameEndFailed_Prefix(FoolQaActManager __instance)
        {
            try
            {
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.GameEndFailed() ({FormatFoolPoints(__instance)})");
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
                GimmickDiagLog.Write($"[QuizDiag] FoolQaActManager.GameEnd() ({FormatFoolPoints(__instance)})");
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
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionData.InitData() -> inited={__instance.m_DataInited}, list={qCount}, localized={locCount}, showNum={__instance.m_ShowQuestionNumber}");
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
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionData.RandomSelectQuestion() -> {FormatQuestionState(__result)}");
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
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionContext.ResetShowQuestion() -> {stateText}");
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
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionContext.ClearShowQuestion() -> {stateText}");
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
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionContext.BindData() -> hasData={hasData}");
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
                // 한 판에 수천 번 불려(84-0 진입 전 7411회 실측) 줄로 남기면 다른 호출 로그를 덮으므로 횟수만 셉니다.
                GimmickDiagLog.Count("BattleQuestionContext.BindView", view != null ? "view" : "null");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionContext.BindView Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), nameof(BattleQuestionCoreController.Awake), new Type[0])]
        [HarmonyPostfix]
        public static void BattleQuestionCoreController_Awake_Postfix(BattleQuestionCoreController __instance)
        {
            try
            {
                bool hasUi = __instance != null && __instance.m_UiShowCanvas != null;
                bool hasCam = __instance != null && __instance.m_BattleQuestionCamera != null;
                bool hasView = __instance != null && __instance.m_View != null;
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionCoreController.Awake(ui={hasUi}, cam={hasCam}, view={hasView})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.Awake Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), nameof(BattleQuestionCoreController.OnQuestionShow), new Type[] { typeof(MusicData) })]
        [HarmonyPostfix]
        public static void BattleQuestionCoreController_OnQuestionShow_Postfix(MusicData md)
        {
            try
            {
                string stateText = TryFormatCurrentContextState();
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionCoreController.OnQuestionShow({FormatMusicData(md)}, {stateText})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.OnQuestionShow Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), nameof(BattleQuestionCoreController.OnQuestionAnswered), new Type[] { typeof(MusicData) })]
        [HarmonyPostfix]
        public static void BattleQuestionCoreController_OnQuestionAnswered_Postfix(MusicData md)
        {
            try
            {
                string stateText = TryFormatCurrentContextState();
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionCoreController.OnQuestionAnswered({FormatMusicData(md)}, {stateText})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.OnQuestionAnswered Postfix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), nameof(BattleQuestionCoreController.OnGameFailed), new Type[0])]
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

        [HarmonyPatch(typeof(BattleQuestionCoreController), nameof(BattleQuestionCoreController.OnAutoPlayStateChanged), new Type[] { typeof(bool) })]
        [HarmonyPrefix]
        public static void BattleQuestionCoreController_OnAutoPlayStateChanged_Prefix(bool isAutoPlay)
        {
            try
            {
                GimmickDiagLog.Write($"[QuizDiag] BattleQuestionCoreController.OnAutoPlayStateChanged(isAutoPlay={isAutoPlay})");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[QuizDiag] BattleQuestionCoreController.OnAutoPlayStateChanged Prefix 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(BattleQuestionCoreController), nameof(BattleQuestionCoreController.OnDestroy), new Type[0])]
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

        [HarmonyPatch(typeof(FoolLegendBattleQuestionView), nameof(FoolLegendBattleQuestionView.Start), new Type[0])]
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
    }
}
