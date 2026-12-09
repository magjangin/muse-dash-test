using System;

namespace muse_dash_test
{
    /// <summary>현재 커스텀 곡 선택과 플레이에서 공유되는 런타임 상태입니다.</summary>
    public sealed class CustomPlaySession
    {
        public static CustomPlaySession Current { get; } = new CustomPlaySession();

        private CustomPlaySession() { }

        public string SelectedMusicUid { get; set; } = string.Empty;
        public string LastClickedMusicUid { get; set; } = string.Empty;
        public bool IsExperimentModeActive { get; set; }
        public bool ShouldApplyExperimentChart { get; private set; }
        public string LastApplyDecisionReasonCode { get; private set; } = string.Empty;
        public string LastApplyDecisionDescription { get; private set; } = string.Empty;
        public bool IsDynamicBossSwap { get; set; }

        public int TotalStandard { get; set; }
        public int TotalGears { get; set; }
        public int TotalHearts { get; set; }
        public int TotalBlueNotes { get; set; }

        /// <summary>
        /// 지금 다루는 곡의 UID입니다. "현재 곡"이 필요한 곳은 전부 이 한 곳을 거칩니다.
        ///   1) <see cref="SelectedMusicUid"/> (곡 선택·준비 화면에서 곡이 바뀔 때마다 갱신)
        ///   2) 게임이 기억하는 선택 곡(<c>DBMusicTag.m_CurSelectedMusicInfo</c>) — 1이 비어 있을 때만 읽습니다
        ///   3) <see cref="LastClickedMusicUid"/>
        /// 셋 다 없으면 빈 문자열입니다.
        /// <para>예전에는 이 순서를 10여 곳이 각자 적어 두었고, 이 프로퍼티만 2단계를 빼먹고 있었습니다.</para>
        /// </summary>
        public string LastKnownMusicUid
        {
            get
            {
                if (!string.IsNullOrEmpty(SelectedMusicUid)) return SelectedMusicUid;

                try
                {
                    string onStage = PnlStagePatchHelper.FindSelectedMusicUidOnStage();
                    if (!string.IsNullOrEmpty(onStage)) return onStage;
                }
                catch (Exception ex)
                {
                    ModLogger.Verbose($"[CustomPlaySession] 스테이지 선택 곡 조회 폴백: {ex.GetType().Name}: {ex.Message}");
                }

                return LastClickedMusicUid;
            }
        }

        public string DescribeApplyDecision()
        {
            return $"apply={ShouldApplyExperimentChart}, reason={LastApplyDecisionReasonCode}, detail={LastApplyDecisionDescription}, isExperimentModeActive={IsExperimentModeActive}, selectedUid={SelectedMusicUid}, lastClickedUid={LastClickedMusicUid}";
        }

        public void RememberMusicSelection(string uid)
        {
            string prevUid = SelectedMusicUid;
            bool prevShouldApply = ShouldApplyExperimentChart;
            SelectedMusicUid = uid ?? string.Empty;
            bool isExperimentMode = IsExperimentModeActive;
            var decision = HwaResourceManager.DecideCustomChartForSelection(uid, IsExperimentModeActive);
            ShouldApplyExperimentChart = decision.ShouldApply;
            LastApplyDecisionReasonCode = decision.ReasonCode;
            LastApplyDecisionDescription = decision.Description;
            ModConfig.VerboseLog($"[CustomPlaySession.Debug] RememberMusicSelection 호출: prevUid={prevUid}, newUid={uid ?? "(null)"}, experimentMode={isExperimentMode}, isVirtualSong={decision.IsVirtualSong}, isRegisteredHost={decision.IsRegisteredHost}, prevShouldApply={prevShouldApply}, newShouldApply={decision.ShouldApply}, reason={decision.ReasonCode}, detail={decision.Description}");

            try
            {
                // DiscordPresenceManager.UpdateForSelection 내부에서 중복 호출을 걸러 내며
                // Singleton<Il2Cpp.DiscordManager>.instance.SetUpdateActivity를 호출합니다.
                DiscordPresenceManager.UpdateForSelection(uid);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[CustomPlaySession] Discord Presence 갱신 에러: {ex.Message}");
            }
        }

        // 배틀 시작 때 주입한 채보의 지문을 (곡 UID, 난이도) 쌍으로 고정해 둡니다. 결과 저장 때 파일을 다시 읽으면,
        // 플레이 도중 BMS를 고친 경우 옛 점수에 새 지문이 붙습니다(ChartFingerprint 참고). 그래서 저장은 이 값을 씁니다.
        private string battleChartUid = string.Empty;
        private int battleChartDifficulty;
        private string battleChartFingerprint;

        public void RememberBattleChart(string uid, int difficulty, string fingerprint)
        {
            battleChartUid = uid ?? string.Empty;
            battleChartDifficulty = difficulty;
            battleChartFingerprint = fingerprint;
        }

        /// <summary>
        /// 이번 배틀에서 고정한 지문을 돌려주고 비웁니다. 같은 곡·난이도의 값이 없으면 null입니다(호출부가 파일을 읽어 대신합니다).
        /// </summary>
        public string TakeBattleChartFingerprint(string uid, int difficulty)
        {
            string value = null;
            if (!string.IsNullOrEmpty(uid)
                && battleChartDifficulty == difficulty
                && string.Equals(battleChartUid, uid, StringComparison.Ordinal))
            {
                value = battleChartFingerprint;
            }

            battleChartUid = string.Empty;
            battleChartDifficulty = 0;
            battleChartFingerprint = null;
            return value;
        }

        public void ResetCounts()
        {
            TotalStandard = 0;
            TotalGears = 0;
            TotalHearts = 0;
            TotalBlueNotes = 0;
        }

        /// <summary>
        /// 배틀 종료/이탈 시 실험 차트 적용 결정과 미소비 배틀 지문을 초기화합니다.
        /// RememberMusicSelection은 곡 선택 시점에만 호출되므로, 이 메서드가 없으면
        /// 도중에 나가도 ShouldApplyExperimentChart가 직전 값(true)으로 남아 다음 곡
        /// 선택 전까지 stale 상태가 됩니다.
        /// </summary>
        public void ResetApplyDecision()
        {
            bool prevShouldApply = ShouldApplyExperimentChart;
            ShouldApplyExperimentChart = false;
            battleChartUid = string.Empty;
            battleChartDifficulty = 0;
            battleChartFingerprint = null;
            LastApplyDecisionReasonCode = "BATTLE_EXIT_RESET";
            LastApplyDecisionDescription = "배틀 종료/이탈로 실험 차트 적용 결정 초기화";
            ModConfig.VerboseLog($"[CustomPlaySession.Debug] ResetApplyDecision 호출: prevShouldApply={prevShouldApply}, newShouldApply=false");
        }
    }
}
