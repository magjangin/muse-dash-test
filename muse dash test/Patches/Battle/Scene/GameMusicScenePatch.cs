using HarmonyLib;
using System;
using System.Globalization;

namespace muse_dash_test
{
    // Il2CppGameLogic.GameMusicScene.LoadScene(string sceneName) 후킹
    [HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), nameof(Il2CppGameLogic.GameMusicScene.LoadScene), new Type[] { typeof(string) })]
    public class GameMusicScene_LoadScene_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart || ModConfig.EnableJudgmentBar;

        public static void Prefix(Il2CppGameLogic.GameMusicScene __instance, ref string sceneName)
        {
            try
            {
                // 새 스테이지 로드 및 인게임 재시작(GameRestart)마다 판정바 잔상 캐시를 비웁니다.
                JudgmentBar.ResetCache();

                if (!CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    ExperimentHitPointInstaller.Reset();
                    ModLogger.Verbose($"[GameMusicScene.LoadScene] 스킵: 커스텀 씬 리다이렉션 비활성, scene={sceneName}, {CustomPlaySession.Current.DescribeApplyDecision()}");
                    return;
                }

                string uid = CustomPlaySession.Current.LastKnownMusicUid;

                bool hasCachedScene = muse_dash_test.HwaResourceManager.TryGetCachedHwaScene(uid, out int scene);
                ModLogger.Verbose($"[GameMusicScene.LoadScene] uid={uid ?? "(null)"}, sceneName={sceneName}, hasCachedScene={hasCachedScene}, resolvedScene={scene}");

                if (!hasCachedScene)
                {
                    ExperimentHitPointInstaller.RememberLoadSceneRedirect(sceneName, sceneName);
                    ModLogger.Verbose($"[GameMusicScene.LoadScene] manifest scene이 없어 리다이렉션을 건너뜁니다: current={sceneName}");
                    return;
                }

                string redirectedSceneName = $"scene_{scene.ToString("00", CultureInfo.InvariantCulture)}";
                ExperimentHitPointInstaller.RememberLoadSceneRedirect(sceneName, redirectedSceneName);
                ModLogger.Msg($"[GameMusicScene.LoadScene] scene 리다이렉션: {sceneName} -> {redirectedSceneName}");
                sceneName = redirectedSceneName;
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("GameMusicScene.LoadScene", "GameMusicScene.LoadScene Prefix 예외", ex);
            }
        }
    }
}
