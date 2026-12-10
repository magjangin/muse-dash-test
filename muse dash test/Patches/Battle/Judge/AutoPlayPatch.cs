using HarmonyLib;
using System;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.GameCore.Managers;

namespace muse_dash_test
{
    // === 오토플레이 설정 파일 연동 패치 ===
    // - config.txt의 '오토플레이'가 true일 때: DBSkill.SetAutoPlay(true)로 강제 활성화합니다.
    // - config.txt의 '오토플레이'가 false일 때:
    //   • 몽유소녀 린(수면 린)이 스테이지 시작 시 거는 강제 오토플레이(SleepSkill.Apply)는
    //     꺼서 직접 플레이할 수 있게 합니다(체력 200 효과는 그대로 유지).
    //   • 곡 진행 중의 게임 기믹 오토플레이(000501 기믹, 84-0 퀴즈 등)는 덮어쓰지 않고 그대로 통과시킵니다.
    // - 판별 규칙은 AutoPlayRules(순수 로직, 로직 테스트 대상)에 있습니다.
    //
    // 수면 린 판별 방식 (2026-12-08 수정):
    //   GameSceneMainController.Start 순서는 InitGame() → SkillManager.Apply() → SleepSkill.Apply()
    //   → DBSkill.SetAutoPlay(true) → … → PnlBattle.GameStart()(GameGlobal.stopwatch 리셋)입니다.
    //   timeFromMusicStart는 그 전역 스톱워치 경과값이라 SleepSkill.Apply 시점에는 직전 판 시간이 남아 있습니다.
    //   그래서 'timeFromMusicStart <= 0'으로 판별하면 세션 첫 판 이후(재시작·다음 곡)에는 강제 오토가 풀리지 않았습니다.
    //   지금은 SkillManager.Apply 실행 범위(같은 프레임)에 들어온 켜기 요청만 수면 린 것으로 봅니다.
    //   SleepSkill.Apply는 IL2CPP virtual 메서드이므로 직접 패치하지 않습니다.

    [HarmonyPatch(typeof(DBSkill), nameof(DBSkill.SetAutoPlay), new Type[] { typeof(bool) })]
    public class DBSkill_SetAutoPlay_Patch
    {
        public static bool Prepare() => ModConfig.EnableAutoPlay;

        public static void Prefix(DBSkill __instance, ref bool enable)
        {
            if (!ModConfig.EnableAutoPlay) return;
            try
            {
                bool original = enable;
                bool officialGimmick = ChartGimmickOverrideState.IsActive || FoolQuizHelper.IsOfficialBattleFoolQaSong();
                bool inStageSkillApply = SkillManager_Apply_Patch.IsInScope;
                if (officialGimmick)
                {
                    // 공식 곡 물음표/퀴즈·자동 타격 기믹 차트에서는 config.txt 설정을 무시하고 공식 기믹의 enable 값을 그대로 따릅니다.
                    ModLogger.Verbose($"[AutoPlayPatch] 공식 기믹 차트 우선 적용: DBSkill.SetAutoPlay({enable}) 원본 유지");
                    WriteGimmickDiag(original, enable, inStageSkillApply);
                    return;
                }

                bool configAutoPlay = InputOverlay.forceAutoPlay;
                enable = AutoPlayRules.ResolveEnable(original, configAutoPlay, officialGimmick, inStageSkillApply);
                WriteGimmickDiag(original, enable, inStageSkillApply);

                if (configAutoPlay)
                {
                    // 원래 false였던 호출을 모드가 true로 바꾼 경우만 기록합니다.
                    // 이후 게임 자체(예: 수면 린 SleepSkill.Apply)가 true로 호출하면 플래그를 내려
                    // 공식 기믹 차트에서 캐릭터 고유 오토플레이까지 꺼지지 않도록 보호합니다.
                    ChartGimmickOverrideState.ForcedAutoPlayBeforeLoad = !original;
                }

                if (original && !enable)
                {
                    // 판당 한 번(스테이지 시작 스킬 적용 시)만 나오는 요약 줄입니다.
                    ModLogger.Msg("[AutoPlayPatch] 수면 린 시작 시 강제 오토플레이를 해제했습니다 (config.txt 오토플레이=false).");
                    SkillManager_Apply_Patch.SuppressedThisBattle = true;
                    SleepyZzzTint.OnAutoPlaySuppressed();
                }
                else if (original != enable)
                {
                    ModLogger.Verbose($"[AutoPlayPatch] DBSkill.SetAutoPlay 인자 변경: {original} -> {enable} (config.txt 오토플레이)");
                }
                else
                {
                    ModLogger.Verbose($"[AutoPlayPatch] DBSkill.SetAutoPlay 호출: enable={enable} (유지, 스킬적용중={inStageSkillApply})");
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("DBSkill.SetAutoPlay.Prefix", "[DBSkill.SetAutoPlay.Prefix] Prefix 예외 발생", ex);
            }
        }

        // 자동 타격 기믹(000501·000502)이 곡 진행 중 오토플레이를 켜고 끄는 호출을 기믹 차트 진단 로그에 남깁니다.
        // 기믹 차트가 아니면 GimmickDiagLog가 버리므로, 그때는 문자열도 만들지 않습니다.
        private static void WriteGimmickDiag(bool requested, bool final, bool inStageSkillApply)
        {
            if (!GimmickDiagLog.IsCapturing) return;
            string when = inStageSkillApply ? "스테이지 시작 스킬 적용" : "곡 진행 중";
            GimmickDiagLog.Write($"[GimmickDiag] DBSkill.SetAutoPlay({requested}) {when} 호출 → 최종 {final}");
        }

        public static void Postfix(DBSkill __instance, bool enable)
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;
            try
            {
                ModLogger.Verbose($"[AutoPlayPatch] DBSkill.SetAutoPlay Postfix 최종 설정 적용 완료: enable={enable}, instance={__instance}");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("DBSkill.SetAutoPlay.Postfix", "[DBSkill.SetAutoPlay.Postfix] Postfix 예외 발생", ex);
            }
        }
    }

    /// <summary>
    /// 스테이지 시작 시 캐릭터·엘핀 스킬을 적용하는 <c>SkillManager.Apply</c>의 실행 범위를 표시합니다.
    /// 이 범위 안에서 들어오는 <c>DBSkill.SetAutoPlay(true)</c>는 수면 린 <c>SleepSkill.Apply</c>뿐입니다.
    /// </summary>
    [HarmonyPatch(typeof(SkillManager), nameof(SkillManager.Apply))]
    public class SkillManager_Apply_Patch
    {
        private static int s_ScopeFrame = AutoPlayRules.NoFrame;

        internal static bool IsInScope => AutoPlayRules.IsWithinStageSkillApply(s_ScopeFrame, UnityEngine.Time.frameCount);

        /// <summary>
        /// 이번 판 시작 때 수면 린 강제 오토를 해제했는지 여부입니다. 판 시작(<c>SkillManager.Apply</c>)마다 초기화되며,
        /// 결과 화면과 <c>StageBattleComponent.Exit</c>까지 유지되어 <see cref="BattleHelper_isAutoSleepy_ManualPlay_Patch"/>가 씁니다.
        /// </summary>
        internal static bool SuppressedThisBattle;

        public static bool Prepare() => ModConfig.EnableAutoPlay;

        public static void Prefix()
        {
            SuppressedThisBattle = false;
            try
            {
                SleepyZzzTint.OnStageSkillApplyStart();
                s_ScopeFrame = UnityEngine.Time.frameCount;
            }
            catch (Exception ex)
            {
                s_ScopeFrame = AutoPlayRules.NoFrame;
                ModLogger.Error($"[SkillManager.Apply.Prefix] Prefix 예외 발생: {ex}");
            }
        }

        public static void Postfix()
        {
            s_ScopeFrame = AutoPlayRules.NoFrame;
        }
    }

    /// <summary>
    /// 수면 린 강제 오토를 해제해 직접 친 판에서는 게임의 수면 린 오토 판정을 false로 돌립니다.
    /// 게임(6.7.0) 호출처 3곳은 모두 '오토로 친 판'을 전제로 일반 처리를 건너뜁니다:
    ///   • <c>GameMusic.BattleEnd</c>: true면 <c>UI/OnShowVictory</c> 지연 호출을 생략 → 결과 화면 풀콤보/AP 배너가 안 뜸
    ///   • <c>PnlVictory.SetScore</c>: true면 신기록 표시를 숨김
    ///   • <c>StageBattleComponent.Exit</c>: true면 <c>TaskManager.Do</c>에 실패로 넘겨 퀘스트 집계를 안 함
    /// </summary>
    [HarmonyPatch(typeof(BattleHelper), nameof(BattleHelper.isAutoSleepy), MethodType.Getter)]
    public class BattleHelper_isAutoSleepy_ManualPlay_Patch
    {
        public static bool Prepare() => ModConfig.EnableAutoPlay;

        public static void Postfix(ref bool __result)
        {
            try
            {
                __result = AutoPlayRules.ResolveIsAutoSleepy(__result, SkillManager_Apply_Patch.SuppressedThisBattle);
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("BattleHelper.isAutoSleepy.Postfix", "[BattleHelper.isAutoSleepy.Postfix] Postfix 예외 발생", ex);
            }
        }
    }
}
