using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.GameCore.Managers;
using Il2CppAssets.Scripts.PeroTools.Commons;
using Il2CppAssets.Scripts.PeroTools.Managers;
using Il2CppUI.Panels;

namespace muse_dash_test
{
    /// <summary>
    /// 모드 프레임 고정 설정(<c>LockedFrameRate</c>·<c>FrameRateLockVSync</c>)과 게임 그래픽 설정 화면을 같은 값으로 맞춥니다(2026-12-12 사용자 요청).
    /// 예전(v0.17.62)에는 모드가 실제 값만 덮어써서, 게임 '화면조정'에는 60 FPS가 보이는데 실제로는 120으로 도는 식으로 둘이 어긋났습니다.
    ///
    /// <para><b>규칙</b>: ① 게임 시작 때(<c>MainManager.InitGraphic</c> 직전) 모드 설정값을 게임 저장소에 써 넣습니다
    /// (프레임 = <c>DataHelper.fps</c>, 곧 <c>GameConfig.Fps</c>; 수직동기화 = <c>ConfigManager</c>의 <c>vsync_sets</c>).
    /// 그러면 게임이 그 값으로 <c>SetFps</c>를 부르고 설정 화면도 그 값을 보여 줍니다.
    /// ② 실행 중 게임 설정 화면에서 프레임·수직동기화를 바꾸면(<c>GraphicSettingSelect.OnFpsChange</c>,
    /// <c>PnlGraphicSetting.OnFpsChanged</c>/<c>OnVSyncSettingChanged</c>) 게임 저장소의 새 값을 읽어 모드 설정(<c>MelonPreferences.cfg</c>)에 저장하고
    /// 곧바로 적용합니다. 즉 시작 때는 cfg가, 실행 중에는 게임 화면이 기준이며, 어느 쪽에서 바꿔도 다음부터 둘이 같습니다.</para>
    ///
    /// <para><b>왜 실행 중 변경 뒤 다시 적용하나</b>: <c>PnlGraphicSetting.OnFpsChanged</c>는 <c>SetFps(fps, false)</c>로 수직동기화를 끈 채 부르고(게임 코드),
    /// <c>GraphicSettingSelect.OnFpsChange</c>는 <c>SetFps</c>를 <c>DataHelper.fps</c> 저장보다 먼저 부릅니다. 그래서 <c>SetFps</c> Postfix
    /// (<see cref="FrameRateLock"/>) 시점에는 아직 옛 값이 적용되며, 핸들러가 끝난 뒤 여기서 새 값으로 맞춥니다.</para>
    ///
    /// <para>게임 화면의 프레임 선택지는 60·120·240·제한 없음뿐입니다(<see cref="FrameRateSyncRules.GameMenuFpsOptions"/>).
    /// cfg에 그 밖의 값(예: 144)을 쓰면 실제로는 그 값으로 돌지만 화면에는 첫 선택지가 보입니다.</para>
    /// </summary>
    internal static class FrameRateGameSync
    {
        private const string VSyncConfigKey = "vsync_sets";
        private static bool s_WarnedNonMenuFps;

        /// <summary>모드 설정 → 게임 저장소. 이미 같으면 쓰지 않습니다.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void PushConfigToGame()
        {
            if (!ModConfig.EnableFrameRateLock) return;

            int fps = FrameRateSyncRules.NormalizeFps(ModConfig.LockedFrameRate);
            bool vSync = ModConfig.FrameRateLockVSync;

            if (DataHelper.fps != fps) DataHelper.fps = fps;

            var config = Singleton<ConfigManager>.instance;
            if (config != null)
            {
                bool? stored = FrameRateSyncRules.ParseVSync(config.GetString(VSyncConfigKey));
                if (stored != vSync) config.SaveString(VSyncConfigKey, FrameRateSyncRules.FormatVSync(vSync));
            }

            if (!s_WarnedNonMenuFps && !FrameRateSyncRules.IsGameMenuOption(fps))
            {
                s_WarnedNonMenuFps = true;
                ModLogger.Warning($"[FrameRateLock] LockedFrameRate={fps}은 게임 설정 화면 선택지(60·120·240·제한 없음)에 없어 화면에는 다른 값이 보입니다. 실제 적용은 {fps}fps입니다.");
            }
            ModLogger.Verbose($"[FrameRateLock] 시작 시 모드 설정을 게임 설정에 반영: {FrameRateSyncRules.Describe(fps, vSync)}");
        }

        /// <summary>게임 저장소 → 모드 설정(파일 저장) 후 적용. 게임 설정 화면 핸들러가 끝난 뒤 부릅니다.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void PullGameToConfig(string source)
        {
            if (!ModConfig.EnableFrameRateLock) return;

            int fps = FrameRateSyncRules.NormalizeFps(DataHelper.fps);
            var config = Singleton<ConfigManager>.instance;
            bool vSync = (config != null ? FrameRateSyncRules.ParseVSync(config.GetString(VSyncConfigKey)) : null) ?? false;

            if (ModConfig.SetFrameRateLock(fps, vSync))
            {
                ModLogger.Msg($"[FrameRateLock] 게임 설정 화면에서 바꾼 값을 모드 설정에 저장했습니다: {FrameRateSyncRules.Describe(fps, vSync)} ({source})");
            }
            FrameRateLock.Apply(source);
        }
    }

    /// <summary>게임이 저장된 그래픽 설정을 읽어 적용하기 직전에 모드 설정값을 써 넣습니다.</summary>
    [HarmonyPatch(typeof(MainManager), nameof(MainManager.InitGraphic), new Type[0])]
    internal static class MainManager_InitGraphic_FrameRateSync_Patch
    {
        public static bool Prepare() => ModConfig.EnableFrameRateLock;

        public static void Prefix()
        {
            try
            {
                FrameRateGameSync.PushConfigToGame();
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("FrameRateSync.InitGraphic", "[FrameRateLock] 시작 시 게임 설정 반영 실패", ex);
            }
        }
    }

    /// <summary>'화면조정'의 프레임 선택(<c>GraphicSettingSelect.OnFpsChange</c>) 뒤 게임 값을 모드 설정으로 가져옵니다.</summary>
    [HarmonyPatch(typeof(GraphicSettingSelect), nameof(GraphicSettingSelect.OnFpsChange), new Type[] { typeof(int) })]
    internal static class GraphicSettingSelect_OnFpsChange_FrameRateSync_Patch
    {
        public static bool Prepare() => ModConfig.EnableFrameRateLock;

        public static void Postfix()
        {
            try
            {
                FrameRateGameSync.PullGameToConfig("화면조정 프레임 변경");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("FrameRateSync.OnFpsChange", "[FrameRateLock] 프레임 변경 동기화 실패", ex);
            }
        }
    }

    /// <summary>그래픽 설정 패널의 프레임·수직동기화 토글 뒤 게임 값을 모드 설정으로 가져옵니다(켜지는 쪽 콜백만).</summary>
    [HarmonyPatch]
    internal static class PnlGraphicSettingFrameRateSyncPatches
    {
        public static bool Prepare() => ModConfig.EnableFrameRateLock;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PnlGraphicSetting), nameof(PnlGraphicSetting.OnFpsChanged), new Type[] { typeof(int), typeof(bool) })]
        public static void OnFpsChangedPostfix(bool enable)
        {
            if (!enable) return;
            try
            {
                FrameRateGameSync.PullGameToConfig("그래픽 설정 프레임 변경");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("FrameRateSync.PnlFps", "[FrameRateLock] 프레임 변경 동기화 실패", ex);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(PnlGraphicSetting), nameof(PnlGraphicSetting.OnVSyncSettingChanged), new Type[] { typeof(int), typeof(bool) })]
        public static void OnVSyncSettingChangedPostfix(bool enable)
        {
            if (!enable) return;
            try
            {
                FrameRateGameSync.PullGameToConfig("그래픽 설정 수직동기화 변경");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("FrameRateSync.PnlVSync", "[FrameRateLock] 수직동기화 변경 동기화 실패", ex);
            }
        }
    }
}
