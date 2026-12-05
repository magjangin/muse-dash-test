using HarmonyLib;
using System;
using Il2CppAssets.Scripts.Database;

namespace muse_dash_test
{
    // === 오토플레이 설정 파일 연동 패치 ===
    // config.txt의 '오토플레이'가 true일 때만 DBSkill.SetAutoPlay(true)로 강제합니다.
    // false일 때는 게임이 합법적으로 켜는 오토플레이(000501 기믹, 84-0 퀴즈, 몽유병 린 등)를
    // 덮어쓰지 않고 그대로 통과시킵니다(판 시작/종료 시 게임이 m_IsGMAutoPlay=false로 초기화함).

    [HarmonyPatch(typeof(DBSkill), nameof(DBSkill.SetAutoPlay), new Type[] { typeof(bool) })]
    public class DBSkill_SetAutoPlay_Patch
    {
        public static bool Prepare() => ModConfig.EnableAutoPlay;

        public static void Prefix(DBSkill __instance, ref bool enable)
        {
            if (!ModConfig.EnableAutoPlay) return;
            try
            {
                // 설정 파일에서 오토플레이가 켜져 있을 때만 강제로 true로 올립니다.
                bool original = enable;
                if (InputOverlay.forceAutoPlay)
                {
                    enable = true;
                }

                if (original != enable)
                {
                    ModLogger.Verbose($"[AutoPlayPatch] DBSkill.SetAutoPlay 인자 강제 활성화: {original} -> {enable}");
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

        public static void Postfix(DBSkill __instance, bool enable)
        {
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
