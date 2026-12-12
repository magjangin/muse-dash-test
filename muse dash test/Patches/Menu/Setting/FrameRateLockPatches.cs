using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Graphics;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// 수직동기화와 목표 프레임을 모드 설정값(기본: 수직동기화 켬, 120fps)으로 고정합니다(2026-12-10 사용자 요청).
    ///
    /// <para><b>게임이 프레임을 바꾸는 곳(ISIL, 6.7.0)</b>:
    /// ① <c>GraphicSettings.SetFps(int fps, bool vsnyc)</c> — <c>QualitySettings.vSyncCount = vsync ? 1 : 0</c>,
    /// <c>Application.targetFrameRate = fps</c>. 시작(<c>MainManager.InitGraphic</c>)과 그래픽 설정 화면
    /// (<c>PnlGraphicSetting.OnFpsChanged</c>/<c>OnVSyncSettingChanged</c>, <c>GraphicSettingSelect.OnFpsChange</c>)에서 부릅니다.
    /// ② <c>FrameRateLimiter.Start</c> — 목표 프레임이 0 이하이거나 60을 넘으면 60으로 낮춥니다.
    /// 그래서 두 곳 모두 Postfix로 설정값을 다시 씌우고, 씬이 바뀔 때도 한 번 확인합니다(<see cref="MainMod"/>).</para>
    ///
    /// <para><b>주의</b>: Unity는 수직동기화가 켜져 있으면(<c>vSyncCount &gt; 0</c>) <c>targetFrameRate</c>를 무시하고
    /// 모니터 주사율에 맞춥니다. 즉 120Hz 화면에서는 120fps, 60Hz 화면에서는 60fps입니다. 정확히 120에 묶고 싶으면
    /// <c>FrameRateLockVSync = false</c>로 두십시오. 끄려면 <c>EnableFrameRateLock = false</c>.</para>
    ///
    /// <para><b>게임 설정 화면과의 동기화</b>(v0.18.0): 시작 때 이 값을 게임 저장소에 써 넣고, 게임 화면에서 바꾸면 그 값을 모드 설정에
    /// 저장합니다(<see cref="FrameRateGameSync"/>). 그래서 여기서 덮어쓰는 값과 게임 화면 표시가 항상 같습니다.</para>
    /// </summary>
    internal static class FrameRateLock
    {
        private static bool s_Logged;

        /// <summary>씬 로드 때 <see cref="MainMod"/>가 부릅니다(FeatureGuard용 인자 없는 진입점).</summary>
        internal static void ApplyOnSceneLoad() => Apply("씬 로드");

        /// <summary>설정값을 Unity에 씌웁니다. 이미 같으면 아무것도 쓰지 않습니다.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void Apply(string reason)
        {
            if (!ModConfig.EnableFrameRateLock) return;

            int vSync = ModConfig.FrameRateLockVSync ? 1 : 0;
            int fps = ModConfig.LockedFrameRate;
            if (fps <= 0) fps = -1; // 0 이하 = 플랫폼 기본(제한 없음)

            bool changed = false;
            if (QualitySettings.vSyncCount != vSync)
            {
                QualitySettings.vSyncCount = vSync;
                changed = true;
            }
            if (Application.targetFrameRate != fps)
            {
                Application.targetFrameRate = fps;
                changed = true;
            }

            if (changed && !s_Logged)
            {
                s_Logged = true;
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    ModLogger.Verbose($"[FrameRateLock] 수직동기화 {(vSync > 0 ? "켬" : "끔")}, 목표 {fps}fps로 고정 ({reason}). 이후 덮어쓰기는 기록하지 않습니다.");
                }
            }
        }
    }

    /// <summary>게임 시작·그래픽 설정 변경 때 게임이 정한 값을 모드 설정값으로 다시 씌웁니다.</summary>
    [HarmonyPatch(typeof(GraphicSettings), nameof(GraphicSettings.SetFps), new Type[] { typeof(int), typeof(bool) })]
    internal static class GraphicSettings_SetFps_FrameRateLock_Patch
    {
        public static bool Prepare() => ModConfig.EnableFrameRateLock;

        public static void Postfix()
        {
            try
            {
                FrameRateLock.Apply("GraphicSettings.SetFps");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("FrameRateLock.SetFps", "[FrameRateLock] GraphicSettings.SetFps 뒤 적용 실패", ex);
            }
        }
    }

    /// <summary><c>FrameRateLimiter.Start</c>의 60fps 상한을 모드 설정값으로 되돌립니다.</summary>
    [HarmonyPatch(typeof(FrameRateLimiter), nameof(FrameRateLimiter.Start), new Type[0])]
    internal static class FrameRateLimiter_Start_FrameRateLock_Patch
    {
        public static bool Prepare() => ModConfig.EnableFrameRateLock;

        public static void Postfix()
        {
            try
            {
                FrameRateLock.Apply("FrameRateLimiter.Start");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("FrameRateLock.Limiter", "[FrameRateLock] FrameRateLimiter.Start 뒤 적용 실패", ex);
            }
        }
    }
}
