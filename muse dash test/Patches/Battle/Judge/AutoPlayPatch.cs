using HarmonyLib;
using System;
using System.Runtime.CompilerServices;
using Il2CppAssets.Scripts.Database;
using Il2CppFormulaBase;

namespace muse_dash_test
{
    // === 오토플레이 설정 파일 연동 패치 ===
    // - config.txt의 '오토플레이'가 true일 때: DBSkill.SetAutoPlay(true)로 강제 활성화합니다.
    // - config.txt의 '오토플레이'가 false일 때:
    //   • 몽유소녀 린(수면 린, selectedRole == 2)이 스테이지 시작 시 거는 강제 오토플레이(SleepSkill.Apply)는
    //     꺼서 직접 플레이할 수 있게 합니다(체력 200 효과는 그대로 유지).
    //   • 곡 진행 중의 게임 기믹 오토플레이(000501 기믹, 84-0 퀴즈 등)는 덮어쓰지 않고 그대로 통과시킵니다.
    //   • SleepSkill.Apply는 IL2CPP virtual 메서드이므로 직접 패치하지 않고 non-virtual DBSkill.SetAutoPlay에서만 판별합니다.

    [HarmonyPatch(typeof(DBSkill), nameof(DBSkill.SetAutoPlay), new Type[] { typeof(bool) })]
    public class DBSkill_SetAutoPlay_Patch
    {
        private const int SleepyRinRoleIndex = 2; // Character_2 (SleepSkill)

        public static bool Prepare() => ModConfig.EnableAutoPlay;

        public static void Prefix(DBSkill __instance, ref bool enable)
        {
            if (!ModConfig.EnableAutoPlay) return;
            try
            {
                bool original = enable;
                if (ChartGimmickOverrideState.IsActive || FoolQuizHelper.IsOfficialBattleFoolQaSong())
                {
                    // 공식 곡 물음표/퀴즈·자동 타격 기믹 차트에서는 config.txt 설정을 무시하고 공식 기믹의 enable 값을 그대로 따릅니다.
                    ModLogger.Verbose($"[AutoPlayPatch] 공식 기믹 차트 우선 적용: DBSkill.SetAutoPlay({enable}) 원본 유지");
                    return;
                }

                if (InputOverlay.forceAutoPlay)
                {
                    enable = true;
                    // 원래 false였던 호출을 모드가 true로 바꾼 경우만 기록합니다.
                    // 이후 게임 자체(예: 수면 린 SleepSkill.Apply)가 true로 호출하면 플래그를 내려
                    // 공식 기믹 차트에서 캐릭터 고유 오토플레이까지 꺼지지 않도록 보호합니다.
                    ChartGimmickOverrideState.ForcedAutoPlayBeforeLoad = !original;
                }
                else if (enable && IsSleepyRinStageInit())
                {
                    // config.txt의 '오토플레이'가 꺼져 있을 때 수면 린의 시작 시 강제 오토플레이를 비활성화합니다.
                    enable = false;
                }

                if (original != enable)
                {
                    ModLogger.Verbose($"[AutoPlayPatch] DBSkill.SetAutoPlay 인자 변경: {original} -> {enable}");
                }
                else
                {
                    ModLogger.Verbose($"[AutoPlayPatch] DBSkill.SetAutoPlay 호출: enable={enable} (유지)");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[DBSkill.SetAutoPlay.Prefix] Prefix 예외 발생: {ex}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool IsSleepyRinStageInit()
        {
            var stage = GlobalDataBase.s_DbBattleStage;
            if (stage == null || stage.selectedRole != SleepyRinRoleIndex)
            {
                return false;
            }

            // SleepSkill.Apply()는 StageBattleComponent.InitGame() 직전(곡 시작 전, timeFromMusicStart <= 0)에 호출됩니다.
            // 곡 진행 중(timeFromMusicStart > 0)의 000501 기믹·84-0 퀴즈 오토플레이는 건드리지 않습니다.
            var sbc = StageBattleComponent.instance;
            return sbc == null || sbc.timeFromMusicStart <= 0f;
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
                ModLogger.Error($"[DBSkill.SetAutoPlay.Postfix] Postfix 예외 발생: {ex}");
            }
        }
    }
}
