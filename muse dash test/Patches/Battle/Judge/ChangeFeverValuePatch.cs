using HarmonyLib;
using Il2Cpp;

namespace muse_dash_test
{
    // === 피버 메커니즘 차단 패치 (설정 파일 연동) ===

    [HarmonyPatch(typeof(Il2CppAssets.Scripts.GameCore.Managers.AbstractFeverManager), nameof(Il2CppAssets.Scripts.GameCore.Managers.AbstractFeverManager.AddFever), new System.Type[] { typeof(int) })]
    public class AbstractFeverManager_AddFever_Patch
    {
        private static System.DateTime lastLogTime = System.DateTime.MinValue;

        public static bool Prefix(Il2CppAssets.Scripts.GameCore.Managers.AbstractFeverManager __instance, ref int value)
        {
            try
            {
                // AddFever는 매 노트 타격마다 호출되므로 Verbose가 꺼져 있으면 시계 조회(DateTime.UtcNow)를 건너뜁니다.
                // 불필요한 매 타격 Postfix 트램펄린 호출을 없애기 위해 Verbose 로그도 Prefix에서 처리합니다.
                bool shouldLog = ModLogger.IsLevelEnabled(ModLogLevel.Verbose)
                    && (System.DateTime.UtcNow - lastLogTime).TotalSeconds >= 10.0;
                if (shouldLog)
                {
                    lastLogTime = System.DateTime.UtcNow;
                    ModLogger.Verbose($"[FeverPatch] AbstractFeverManager.AddFever 호출 감지: 원래 value={value}, 피버 차단 설정값={InputOverlay.blockFever}");
                }

                if (InputOverlay.blockFever && !ChartGimmickOverrideState.IsActive)
                {
                    // 피버 게이지가 쌓이지 않도록 0으로 설정합니다.
                    value = 0;
                    if (shouldLog)
                    {
                        // 연주 중 10초마다 반복되는 줄이라 Verbose입니다. (설정 값은 config.txt 적용 로그에 이미 남습니다)
                        ModLogger.Verbose("[FeverPatch] 피버 게이지 충전 차단 적용 (value -> 0)");
                    }
                }
            }
            catch (System.Exception ex)
            {
                ModLogger.ErrorOnce("[AbstractFeverManager.AddFever.Prefix] 예외 발생", "[AbstractFeverManager.AddFever.Prefix] 예외 발생", ex);
            }
            return true;
        }
    }
}
