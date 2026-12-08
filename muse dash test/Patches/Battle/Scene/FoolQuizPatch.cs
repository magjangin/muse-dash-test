using HarmonyLib;
using Il2CppAssets.Scripts.Database;
using Il2CppGameCore.GameObjectLogics.GameObjectManager._2025FoolActivity;
using Il2CppGameCore.GameObjectLogics.GameObjectManager.BattleQuestion;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;

namespace muse_dash_test
{
    internal static class FoolQuizHelper
    {
        private static string lastLoggedActiveUid;

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static string TryGetActiveMusicUid()
        {
            try
            {
                return GlobalDataBase.dbMusicTag?.CurMusicInfo()?.uid;
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[FoolQuiz] CurMusicInfo 조회 중 예외: {ex.Message}");
                return null;
            }
        }

        internal static bool IsVirtualFoolQaSong(string activeUid)
        {
            if (string.IsNullOrEmpty(activeUid))
            {
                return false;
            }

            HwaResourceManager.TryGetHostUid(activeUid, out string resolvedHostUid);
            string manifestHostUid = HwaResourceManager.GetManifest(activeUid)?.Uid;
            return CustomQuizQuestionParser.ShouldEnableFoolQaActForHost(activeUid, resolvedHostUid, manifestHostUid);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static bool IsTutorialBattle()
        {
            try
            {
                var stage = GlobalDataBase.s_DbBattleStage;
                return stage != null && stage.isTutorial;
            }
            catch
            {
                return false;
            }
        }

        internal static bool IsOfficialBattleFoolQaSong()
        {
            if (IsTutorialBattle())
            {
                return false;
            }

            string curUid = TryGetActiveMusicUid();
            return !CustomContentIds.IsVirtualSong(curUid)
                && string.Equals(curUid, "84-0", StringComparison.Ordinal);
        }

        internal static void LogActivatedOnce(string activeUid)
        {
            if (string.Equals(lastLoggedActiveUid, activeUid, StringComparison.Ordinal))
            {
                return;
            }

            lastLoggedActiveUid = activeUid;
            ModLogger.Msg($"[FoolQuiz] 가상 곡({activeUid})의 숙주가 84-0이므로 공식 퀴즈 배틀 모드를 활성화합니다.");
        }
    }

    /// <summary>
    /// 2025 만우절 퀴즈 배틀(<c>84-0</c> 喵斯摇) 판정 훅.
    /// 바닐라 <see cref="FoolQaActManager.IsSelectFoolQaActSong"/>는 <c>CurMusicInfo().uid == "84-0"</c>만 확인하므로,
    /// <c>84-0</c>을 숙주로 복제한 가상 곡(<c>1999-N</c>)에서도 true를 반환하도록 확장합니다.
    /// </summary>
    [HarmonyPatch(typeof(FoolQaActManager), nameof(FoolQaActManager.IsSelectFoolQaActSong), new Type[0])]
    public static class FoolQaActManager_IsSelectFoolQaActSong_Patch
    {
        static bool Prepare() => ModConfig.EnableCustomChart;

        static void Postfix(ref bool __result)
        {
            try
            {
                if (__result || FoolQuizHelper.IsTutorialBattle())
                {
                    return;
                }

                string curUid = FoolQuizHelper.TryGetActiveMusicUid();
                if (!FoolQuizHelper.IsVirtualFoolQaSong(curUid))
                {
                    return;
                }

                __result = true;
                FoolQuizHelper.LogActivatedOnce(curUid);
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[FoolQuiz] IsSelectFoolQaActSong Postfix 중 예외: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// <see cref="BattleQuestionData.InitData"/> Postfix.
    /// <c>84-0</c> 숙주 가상 곡 폴더에 <c>questions.txt</c> 또는 <c>quiz.txt</c>가 있으면 커스텀 문항으로 교체하고,
    /// 없으면 공식 퀴즈 문항을 그대로 유지합니다.
    /// </summary>
    [HarmonyPatch(typeof(BattleQuestionData), nameof(BattleQuestionData.InitData), new Type[0])]
    public static class BattleQuestionData_InitData_Patch
    {
        static bool Prepare() => ModConfig.EnableCustomChart;

        static void Postfix(BattleQuestionData __instance, ref BattleQuestionData __result)
        {
            try
            {
                if (__instance == null)
                {
                    return;
                }

                string curUid = FoolQuizHelper.TryGetActiveMusicUid();
                if (!FoolQuizHelper.IsVirtualFoolQaSong(curUid))
                {
                    return;
                }

                string songDir = HwaResourceManager.GetManifest(curUid)?.SongRootDirectory;
                if (CustomQuizQuestionParser.TryLoadFromSongDirectory(songDir, out List<CustomQuizQuestion> customQuestions, out string loadedPath, out int skippedLines))
                {
                    ReplaceQuestions(__instance, customQuestions);
                    MarkDataInited(__instance);
                    if (__result == null)
                    {
                        __result = __instance;
                    }
                    string skippedNote = skippedLines > 0 ? $" (형식 오류로 건너뛴 줄 {skippedLines}개)" : string.Empty;
                    ModLogger.Msg($"[FoolQuiz] [{curUid}] 커스텀 퀴즈 {customQuestions.Count}문항을 주입했습니다: {Path.GetFileName(loadedPath)}{skippedNote}");
                    return;
                }

                if (!string.IsNullOrEmpty(loadedPath))
                {
                    ModLogger.Warning($"[FoolQuiz] [{curUid}] 커스텀 퀴즈 파일({Path.GetFileName(loadedPath)})에 유효한 문항이 없어 공식 퀴즈를 유지합니다.");
                }

                int officialCount = CountOfficialQuestions(__instance);
                ModLogger.Msg($"[FoolQuiz] [{curUid}] 커스텀 퀴즈 파일이 없어 공식 퀴즈 {officialCount}문항을 그대로 사용합니다.");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[FoolQuiz] BattleQuestionData.InitData Postfix 중 예외: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MarkDataInited(BattleQuestionData instance)
        {
            instance.m_DataInited = true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int CountOfficialQuestions(BattleQuestionData instance)
        {
            return instance.m_BattleQuestionList != null ? instance.m_BattleQuestionList.Count : 0;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ReplaceQuestions(BattleQuestionData instance, List<CustomQuizQuestion> customQuestions)
        {
            var questionList = instance.m_BattleQuestionList;
            if (questionList == null)
            {
                questionList = new Il2CppSystem.Collections.Generic.List<DBBattleQuestion>(customQuestions.Count);
                instance.m_BattleQuestionList = questionList;
            }
            else
            {
                questionList.Clear();
            }

            var localizedList = instance.m_BattleQuestionLocalizedList;
            if (localizedList == null)
            {
                localizedList = new Il2CppSystem.Collections.Generic.List<DBLocalizedBattleQuestion>(customQuestions.Count);
                instance.m_BattleQuestionLocalizedList = localizedList;
            }
            else
            {
                localizedList.Clear();
            }

            for (int i = 0; i < customQuestions.Count; i++)
            {
                CustomQuizQuestion item = customQuestions[i];
                var q = new DBBattleQuestion
                {
                    m_QuestionId = item.Id
                };
                var localized = new DBLocalizedBattleQuestion
                {
                    m_QuestionId = item.Id,
                    m_QuestionStr = item.Question,
                    m_RightAnswer = item.RightAnswer,
                    m_WrongAnswer = item.WrongAnswer
                };
                questionList.Add(q);
                localizedList.Add(localized);
            }

            instance.m_ShowQuestionNumber = 0;
        }
    }

    /// <summary>
    /// 물음표/퀴즈 기믹(<c>84-0</c>·<c>001101</c>·<c>001102</c>) 또는 자동 타격 기믹(<c>000501</c>·<c>000502</c>)이
    /// 포함된 차트에서는 <c>config.txt</c>의 플레이 보조 설정(오토플레이·강제퍼펙트·피버충전금지)을 무시하고
    /// 차트 본연의 기믹을 따르도록 배틀 단위 상태를 관리합니다.
    /// </summary>
    internal static class ChartGimmickOverrideState
    {
        internal static bool IsActive { get; private set; }
        internal static bool ForcedAutoPlayBeforeLoad { get; set; }
        internal static bool IsConfigAutoPlayEffective => InputOverlay.forceAutoPlay && !IsActive;

        internal static void Reset()
        {
            IsActive = false;
            ForcedAutoPlayBeforeLoad = false;
            GimmickDiagLog.OnBattleEnded();
        }

        internal static void EvaluateForBattle()
        {
            try
            {
                string curUid = FoolQuizHelper.TryGetActiveMusicUid();
                bool isCustomSong = CustomContentIds.IsVirtualSong(curUid)
                    || CustomPlaySession.Current.ShouldApplyExperimentChart;
                bool isFoolQaSong = !FoolQuizHelper.IsTutorialBattle()
                    && (string.Equals(curUid, "84-0", StringComparison.Ordinal) || FoolQuizHelper.IsVirtualFoolQaSong(curUid));
                bool hasQuizNotes = false;
                bool hasAutoPlayGimmickNotes = false;

                ScanRuntimeMusicList(ref hasQuizNotes, ref hasAutoPlayGimmickNotes);

                bool hasAnyGimmick = isFoolQaSong || hasQuizNotes || hasAutoPlayGimmickNotes;
                // 공식·커스텀 관계없이 기믹이 있는 차트면 기믹 메서드 호출 진단 로그를 자동으로 남깁니다.
                GimmickDiagLog.Decide(hasAnyGimmick, curUid);
                if (BmsGimmickNotes.RequiresConfigOverride(isCustomSong, isFoolQaSong, hasQuizNotes, hasAutoPlayGimmickNotes))
                {
                    IsActive = true;

                    // Load() 이전에 AutoPlayPatch가 config.txt의 오토플레이=true를 강제해 둔 상태라면
                    // 공식 곡 기믹이 순정 상태에서 시작하도록 오토플레이를 되돌립니다.
                    if (ForcedAutoPlayBeforeLoad)
                    {
                        ForcedAutoPlayBeforeLoad = false;
                        TryResetPreloadAutoPlay();
                    }

                    string reason = BmsGimmickNotes.DescribeOverrideReason(isFoolQaSong, hasQuizNotes, hasAutoPlayGimmickNotes);
                    ModLogger.Msg($"[GimmickOverride] 공식 곡({curUid ?? "unknown"}) {reason} 감지 — config.txt 설정(오토플레이·강제퍼펙트·피버충전금지)을 무시하고 공식 기믹을 따릅니다.");
                    return;
                }

                IsActive = false;
                ForcedAutoPlayBeforeLoad = false;

                if (isCustomSong && hasAnyGimmick)
                {
                    string reason = BmsGimmickNotes.DescribeOverrideReason(isFoolQaSong, hasQuizNotes, hasAutoPlayGimmickNotes);
                    ModLogger.Msg($"[GimmickOverride] 커스텀 곡({curUid ?? "custom"}) 판정 ({reason}) — 공식 기믹 강제 우회를 적용하지 않고 해당 곡 폴더의 로직대로 작동합니다.");
                }
            }
            catch (Exception ex)
            {
                IsActive = false;
                ForcedAutoPlayBeforeLoad = false;
                GimmickDiagLog.Decide(false, null);
                ModLogger.Warning($"[GimmickOverride] 기믹 차트 판별 중 예외: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ScanRuntimeMusicList(ref bool hasQuizNotes, ref bool hasAutoPlayGimmickNotes)
        {
            var stageInfo = GlobalDataBase.s_StageInfo;
            var musicList = stageInfo?.musicList;
            if (musicList == null)
            {
                return;
            }

            int count = musicList.Count;
            for (int i = 0; i < count; i++)
            {
                var md = musicList[i];
                var nd = md.noteData;
                if (nd == null)
                {
                    continue;
                }

                int noteType = (int)nd.type;
                // noteType만으로 대부분 판별되므로, 알 수 없는 타입(0)일 때만 nd.uid IL2CPP 문자열을 마샬링합니다.
                string uid = noteType == 0 ? nd.uid : null;

                if (!hasQuizNotes && BmsGimmickNotes.IsQuizGimmickNote(noteType, uid))
                {
                    hasQuizNotes = true;
                }
                if (!hasAutoPlayGimmickNotes && BmsGimmickNotes.IsAutoPlayGimmickNote(noteType, uid))
                {
                    hasAutoPlayGimmickNotes = true;
                }

                if (hasQuizNotes && hasAutoPlayGimmickNotes)
                {
                    break;
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryResetPreloadAutoPlay()
        {
            try
            {
                var skill = GlobalDataBase.s_DbSkill;
                if (skill != null && skill.isAutoPlay)
                {
                    skill.SetAutoPlay(false);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[GimmickOverride] 사전 강제 오토플레이 복원 예외: {ex.Message}");
            }
        }
    }
}
