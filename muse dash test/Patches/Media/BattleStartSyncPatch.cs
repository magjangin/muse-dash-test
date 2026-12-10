using System;
using HarmonyLib;
using Il2CppAssets.Scripts.UI.GameMain;
using Il2CppFormulaBase;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace muse_dash_test
{
    /// <summary>
    /// 커스텀 BGM/BGA 주입을 레디·고 직후(PnlReadyToggle.PlayReadyGo)로 미루고,
    /// 재생은 게임이 음악을 실제로 시작(FixedOffset: 오프셋 시크 + 음소거 해제)하는 시점에 시작합니다.
    /// 배틀 로드 직후에 주입하면 게임 음악 시작보다 수 초 앞서 흘러 어긋난 소리가 들렸다가 재동기화됐습니다.
    /// </summary>
    [HarmonyPatch(typeof(PnlReadyToggle), nameof(PnlReadyToggle.PlayReadyGo), new Type[0])]
    public class PnlReadyToggle_PlayReadyGo_Inject_Patch
    {
        public static bool Prepare() => ModConfig.EnableBattleMedia;

        public static void Postfix()
        {
            try
            {
                if (!CustomPlaySession.Current.ShouldApplyExperimentChart) return;
                string songLabel = HwaResourceManager.DescribeSongForLog(CustomPlaySession.Current.LastKnownMusicUid);
                ModLogger.Msg($"[Media] 레디·고 감지, 커스텀 미디어 주입을 시작합니다 ▶ {songLabel}");
                HwaBattleMediaController.StartBattleMediaInjection();
            }
            catch (System.Exception ex)
            {
                ModLogger.ErrorOnce("BattleStartSync.PlayReadyGo", "[PlayReadyGo] 주입 예외", ex);
            }
        }
    }

    /// <summary>
    /// 인게임 설정 등에서 레디·고 연출이 꺼져 있으면(<c>CheckNeedToPlayReadyGo() == false</c>) <c>PlayReadyGo</c>가 호출되지 않습니다.
    /// <c>OnStageStart</c>는 <c>PlayReadyGo</c>를 감싸는 상위 이벤트 핸들러이므로, Postfix에서 아직 주입이 시작되지 않은 경우에만
    /// 같은 시점(음악 시작 약 5초 전)에 미디어 주입을 시작해 호스트 원곡 유출과 지연 시크 오차를 예방합니다.
    /// (Il2CppInterop 합성 <c>params</c> 래퍼와 겹치지 않도록 네이티브 배열 오버로드를 명시합니다.)
    /// </summary>
    [HarmonyPatch(typeof(PnlReadyToggle), nameof(PnlReadyToggle.OnStageStart),
        new Type[] { typeof(Il2CppSystem.Object), typeof(Il2CppSystem.Object), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
    public class PnlReadyToggle_OnStageStart_Inject_Patch
    {
        public static bool Prepare() => ModConfig.EnableBattleMedia;

        public static void Postfix()
        {
            try
            {
                if (HwaBattleMediaController.IsBattleMediaInjectionStarted) return;
                if (!CustomPlaySession.Current.ShouldApplyExperimentChart) return;

                string songLabel = HwaResourceManager.DescribeSongForLog(CustomPlaySession.Current.LastKnownMusicUid);
                ModLogger.Msg($"[Media] 스테이지 시작 감지(레디·고 생략), 커스텀 미디어 주입을 시작합니다 ▶ {songLabel}");
                HwaBattleMediaController.StartBattleMediaInjection();
            }
            catch (System.Exception ex)
            {
                ModLogger.ErrorOnce("BattleStartSync.OnStageStart", "[OnStageStart] 주입 예외", ex);
            }
        }
    }

    /// <summary>FixedOffset은 즉시 시작 경로에서 FixedMusicOffset을 인라인하므로 둘 다 후킹합니다.</summary>
    [HarmonyPatch(typeof(StageBattleComponent), nameof(StageBattleComponent.FixedOffset), new Type[0])]
    public class StageBattleComponent_FixedOffset_StartPlay_Patch
    {
        public static bool Prepare() => ModConfig.EnableBattleMedia || ModConfig.EnableCustomChart;

        public static void Postfix()
        {
            try
            {
                HwaBattleMediaController.OnGameMusicStarted(GameBgmSource.TryGet(out _));
            }
            catch (System.Exception ex)
            {
                ModLogger.ErrorOnce("BattleStartSync.FixedOffset", "[FixedOffset] 커스텀 BGM 시작 처리 예외", ex);
            }
        }
    }

    [HarmonyPatch(typeof(StageBattleComponent), nameof(StageBattleComponent.FixedMusicOffset), new Type[] { typeof(UnityEngine.AudioSource) })]
    public class StageBattleComponent_FixedMusicOffset_StartPlay_Patch
    {
        public static bool Prepare() => ModConfig.EnableBattleMedia || ModConfig.EnableCustomChart;

        public static void Postfix(UnityEngine.AudioSource bgm)
        {
            try
            {
                HwaBattleMediaController.OnGameMusicStarted(bgm);
            }
            catch (System.Exception ex)
            {
                ModLogger.ErrorOnce("BattleStartSync.FixedMusicOffset", "[FixedMusicOffset] 커스텀 BGM 시작 처리 예외", ex);
            }
        }
    }
}
