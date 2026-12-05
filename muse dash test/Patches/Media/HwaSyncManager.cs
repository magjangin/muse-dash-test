using MelonLoader;
using UnityEngine;
using UnityEngine.Video;
using System;

namespace muse_dash_test
{
    /// <summary>
    /// 배틀 진행 중인 경우, 마스터 오디오 시계(BGM AudioSource 또는 StageBattleComponent.timeFromMusicStart)를 기준으로
    /// BGA 비디오(VideoPlayer)의 재생 시작과 드리프트를 맞추는 컨트롤러입니다(재생 속도 미세 조절, 큰 오차만 시크).
    ///
    /// [주의 - 노트 버벅거림/밀림 방지]
    /// 스트리밍 Ogg Vorbis(`streamAudio = true`)로 로드된 BGM AudioSource에 대해 `bgmSource.time = expectedTime`을
    /// 강제 시크(seek)하면 디코더 버퍼 재탐색으로 프레임 히치가 발생하며, 게임의 `GameMusic.GameMusicFixTimerUpdate`가
    /// 참조하는 `bgm.time`이 흔들려 노트가 뒤로 밀리는 현상이 유발됩니다.
    /// 따라서 BGM AudioSource는 절대 역으로 시크하지 않고 마스터 클럭으로만 읽습니다.
    /// </summary>
    public static class HwaSyncManager
    {
        private static float syncCooldownTimer = 0f;
        private static float syncCheckTimer = 0f;
        private const float SyncCheckInterval = 0.1f;
        private const float VideoSeekCooldown = 2.0f;
        private static VideoPlayer cachedBgaPlayer = null;
        private static bool loggedSyncError = false;
        // 배틀 로드(ResetState)에서 켜고 StopMedia/씬 전환에서 꺼, 커스텀 곡을 선택한 채 메뉴에 머무는 동안
        // 매 프레임 PnlBattle.instance IL2CPP 조회가 일어나지 않게 차단합니다.
        private static bool battleActive = false;

        // 진행바 슬라이더 캐시. 예전엔 매 프레임 PnlBattle.instance → CurrentBattleUIComp(2회) → sldProgress → gameObject를
        // 다시 읽어, 배틀 내내 프레임마다 IL2CPP 래퍼(각각 GC 핸들 포함) 5개를 새로 만들었습니다(144fps면 초당 700개 남짓).
        // 한 번 찾으면 Unity 생존 검사만 하고, 패널이 UI 구성을 바꿔 끼우는 경우에 대비해 1초마다 다시 찾습니다.
        private const float ProgressSliderRevalidateSeconds = 1f;
        private const float ProgressSliderMissingRetrySeconds = 0.5f;
        private static UnityEngine.UI.Slider cachedProgressSlider;
        private static GameObject cachedProgressSliderGo;
        private static bool cachedProgressSliderFound;
        private static float nextProgressSliderLookupTime;

        public static void SetBattleActive(bool active)
        {
            battleActive = active;
        }

        public static void OnSceneChanged()
        {
            battleActive = false;
            ResetCache();
        }

        public static void SetBgaPlayer(VideoPlayer player)
        {
            cachedBgaPlayer = player;
        }

        public static void ResetCache()
        {
            syncCooldownTimer = 0f;
            syncCheckTimer = 0f;
            cachedBgaPlayer = null;
            loggedSyncError = false;
            cachedProgressSlider = null;
            cachedProgressSliderGo = null;
            cachedProgressSliderFound = false;
            nextProgressSliderLookupTime = 0f;
            ResetDriftStats();
        }

        /// <summary>
        /// 일시정지 해제(ResumeMedia) 직후 비디오/오디오 재개 레이턴시 차이로 인한 싱크 급변동을 방지하기 위해
        /// 짧은 동기화 유예 쿨다운(0.5초)을 부여하고 드리프트 통계를 재설정합니다.
        /// </summary>
        public static void NotifyResume()
        {
            syncCooldownTimer = Math.Max(syncCooldownTimer, 0.5f);
            ResetDriftStats();
        }

        public static void HandleBattleSynchronization()
        {
            try
            {
                if (syncCooldownTimer > 0f)
                {
                    syncCooldownTimer = Math.Max(0f, syncCooldownTimer - Time.deltaTime);
                }

                // 커스텀 곡 배틀 중이 아니면 IL2CPP 조회(PnlBattle.instance 등)를 하나도 하지 않고 바로 나갑니다.
                // (커스텀 곡을 고른 채 곡 선택/준비 메뉴에 머물 때도 battleActive == false라 프레임당 0비용)
                if (!battleActive || !CustomPlaySession.Current.ShouldApplyExperimentChart) return;

                // 진행바 갱신은 슬라이더가 없거나 비활성(UI 숨김, 콜라보 UI 교체 전환, 업데이트 필드명 변경 등)이더라도
                // 아래 BGA 비디오 시작·싱크를 가로막지 않도록 분리합니다. 배틀 자체를 벗어난 경우에만 반환합니다.
                if (!TryUpdateProgressBar()) return;

                // BGA 시작은 매 프레임 확인합니다(음악 시작 순간을 놓치지 않게). 캐시된 참조라 BGA 없는 곡에서도 값쌉니다.
                VideoPlayer bgaPlayer = GetOrFindBgaPlayer();
                if (bgaPlayer != null && !HwaBattleMediaController.videoStartedAtMusic)
                {
                    TryStartVideoAtMusicTime(bgaPlayer);
                }

                syncCheckTimer += Time.deltaTime;
                if (syncCheckTimer < SyncCheckInterval)
                {
                    return;
                }
                syncCheckTimer = 0f;

                if (Time.timeScale <= 0f) return;
                if (bgaPlayer == null || !bgaPlayer.isPrepared || !bgaPlayer.isPlaying) return;

                CorrectVideoDrift(bgaPlayer);
            }
            catch (Exception ex)
            {
                if (!loggedSyncError)
                {
                    loggedSyncError = true;
                    ModLogger.Warning($"[Sync.BGA] 동기화 보정 예외 (이후 생략): {ex.GetType().Name}: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 배틀 진행바를 갱신합니다(<see cref="cachedProgressSlider"/> 주석).
        /// 배틀 컨텍스트 자체가 사라졌으면 <see cref="ResetCache"/>로 캐시를 버리고 <c>false</c>를 반환합니다.
        /// 배틀 안인데 슬라이더만 없거나 비활성인 경우에는 진행바 갱신만 건너뛰고 <c>true</c>를 돌려주어 BGA 싱크가 계속 돌게 합니다.
        /// </summary>
        private static bool progressBarAccessDisabled;

        private static bool TryUpdateProgressBar()
        {
            if (progressBarAccessDisabled || !ModConfig.EnableCustomChart)
            {
                return battleActive;
            }

            try
            {
                return TryUpdateProgressBarCore();
            }
            catch (Exception ex) when (ex is MissingMemberException || ex is TypeLoadException || ex is System.MissingMethodException)
            {
                progressBarAccessDisabled = true;
                ModLogger.Warning($"[HwaSync] 진행바 UI 접근 실패로 진행바 갱신만 비활성화합니다(BGA 동기화는 유지): {ex.GetType().Name}: {ex.Message}");
                return battleActive;
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static bool TryUpdateProgressBarCore()
        {
            float now = Time.unscaledTime;
            if (now < nextProgressSliderLookupTime)
            {
                if (cachedProgressSlider != null && cachedProgressSliderGo != null)
                {
                    if (cachedProgressSliderGo.activeInHierarchy)
                    {
                        ProgressBarPatch.UpdateProgress(cachedProgressSlider);
                    }
                    return true;
                }

                // 직전 탐색에서도 슬라이더가 없었으면 0.5초 쿨다운 동안 매 프레임 IL2CPP 재조회를 건너뜁니다.
                if (!cachedProgressSliderFound)
                {
                    return true;
                }
            }

            var pnl = Il2CppAssets.Scripts.UI.Panels.PnlBattle.instance;
            var comps = pnl != null ? pnl.CurrentBattleUIComp : null;
            if (comps == null)
            {
                // 주의: 여기서는 ResetCache()를 부르지 않습니다.
                // PlayReadyGo/OnStageStart 직후 UI 초기화 프레임이나 BattleEnd 이후에도
                // 직접 푸시된 cachedBgaPlayer를 지우거나 0.5초 탐색 쿨다운을 무력화하지 않기 위함입니다.
                cachedProgressSlider = null;
                cachedProgressSliderGo = null;
                cachedProgressSliderFound = false;
                nextProgressSliderLookupTime = now + ProgressSliderMissingRetrySeconds;
                return true;
            }

            var sld = comps.sldProgress;
            var sldGo = sld != null ? sld.gameObject : null;
            cachedProgressSlider = sld;
            cachedProgressSliderGo = sldGo;
            bool found = sld != null && sldGo != null;
            cachedProgressSliderFound = found;
            nextProgressSliderLookupTime = now + (found ? ProgressSliderRevalidateSeconds : ProgressSliderMissingRetrySeconds);
            if (found && sldGo.activeInHierarchy)
            {
                ProgressBarPatch.UpdateProgress(sld);
            }
            return true;
        }

        /// <summary>
        /// <see cref="HwaBattleMediaController"/>가 생성해 주입한 BGA <see cref="VideoPlayer"/>를 반환합니다.
        /// BGA가 없는 곡에서 매초 <c>Camera.main</c> 태그 검색을 돌리지 않도록 직접 푸시받은 참조만 확인합니다.
        /// </summary>
        private static VideoPlayer GetOrFindBgaPlayer()
        {
            return cachedBgaPlayer;
        }

        /// <summary>
        /// 게임이 음악을 시작했고(<c>FixedOffset</c>) BGM이 실제로 돌고 있으며 비디오 준비가 끝났으면, BGM 위치로 맞춰 재생을 시작합니다.
        /// 비디오는 곡 오디오와 같은 타임라인으로 만든 것이므로(il vento d'oro: 영상 301.48초, 음원 301.49초) 기준은 들리는 소리인 <c>bgm.time</c>입니다.
        /// </summary>
        private static void TryStartVideoAtMusicTime(VideoPlayer bgaPlayer)
        {
            if (!HwaBattleMediaController.gameMusicStarted || !bgaPlayer.isPrepared) return;
            if (Time.timeScale <= 0f) return; // 일시정지 중에는 시작하지 않습니다
            if (!TryGetMasterPlaybackTime(out float masterTime)) return;

            HwaBattleMediaController.videoStartedAtMusic = true;
            float videoDuration = (float)bgaPlayer.length;
            float startTime = IsFinite(videoDuration) && videoDuration > 0.5f && bgaPlayer.isLooping ? masterTime % videoDuration : masterTime;
            if (IsFinite(startTime) && startTime > 0.001f) bgaPlayer.time = startTime;
            bgaPlayer.playbackSpeed = 1f;
            bgaPlayer.Play();
            // 시작 시크가 끝날 때까지 video.time은 0을 돌려줍니다. 바로 보정하면 같은 위치로 한 번 더 시크했습니다
            // (2026-11-21 실기: 시작 35ms 뒤 "오차 -1.285초" 시크). 시크 대기 시간만큼 보정을 쉽니다.
            syncCooldownTimer = VideoSeekCooldown;
            ResetDriftStats();
            ModLogger.Msg($"[Sync.BGA] 음악 시작에 맞춰 BGA 재생 시작: bgm.time={masterTime:F3}s, video.time→{startTime:F3}s");
        }

        // 작은 오차는 재생 속도를 살짝 바꿔 따라붙고(시크는 키프레임 탐색이라 멈칫함), 이보다 크면 시크합니다.
        private const float VideoSeekThreshold = 0.5f;
        private const float VideoSpeedDeadband = 0.015f; // 15ms 이내 오차는 안정 유지
        private const float VideoSpeedGain = 1.2f;      // 오차 0.05초(50ms) → 속도 ±6% 조절로 보다 빠르게 밀착 추종
        private const float VideoMaxSpeedDelta = 0.15f;
        private const float DriftReportInterval = 30f;

        private static float driftReportTimer;
        private static float driftMaxAbs;
        private static float driftSumAbs;
        private static int driftSamples;
        private static int driftSeeks;

        private static void ResetDriftStats()
        {
            driftReportTimer = 0f;
            driftMaxAbs = 0f;
            driftSumAbs = 0f;
            driftSamples = 0;
            driftSeeks = 0;
        }

        /// <summary>
        /// BGA를 BGM 위치(<c>bgm.time</c>)에 붙입니다. 예전에는 0.35초가 넘을 때만 시크해서 그 안의 오차(반 박자 남짓)가 그대로 남았습니다.
        /// 이제 오차가 <see cref="VideoSpeedDeadband"/>를 넘으면 <c>playbackSpeed</c>를 오차에 비례해 최대 ±15% 바꿔 부드럽게 따라붙고,
        /// <see cref="VideoSeekThreshold"/>를 넘을 때만 시크합니다(시크 뒤 <see cref="VideoSeekCooldown"/> 동안 대기).
        /// </summary>
        private static void CorrectVideoDrift(VideoPlayer bgaPlayer)
        {
            // 시크/일시정지 복귀 직후(쿨다운 중)에는 video.time이 아직 옛 값이라 보정·통계 모두 건너뜁니다.
            if (syncCooldownTimer > 0f) return;

            float videoDuration = (float)bgaPlayer.length;
            if (!IsFinite(videoDuration) || videoDuration <= 0.5f || !TryGetMasterPlaybackTime(out float masterTime)) return;

            float expectedVideoTime = bgaPlayer.isLooping
                ? (masterTime % videoDuration)
                : Mathf.Min(masterTime, videoDuration);
            float currentVideoTime = (float)bgaPlayer.time;
            if (!IsFinite(currentVideoTime) || !IsFinite(expectedVideoTime)) return;
            float diff = currentVideoTime - expectedVideoTime; // + : 영상이 앞섬

            // 루프 경계를 넘나드는 순간의 위상차는 반대쪽으로 접습니다.
            if (bgaPlayer.isLooping)
            {
                if (diff > videoDuration * 0.5f) diff -= videoDuration;
                else if (diff < -videoDuration * 0.5f) diff += videoDuration;
            }

            float absDiff = Mathf.Abs(diff);
            RecordDrift(absDiff);

            if (absDiff > VideoSeekThreshold)
            {
                ModLogger.Msg($"[Sync.BGA] 오차가 커서 시크: 오차={diff:+0.000;-0.000}초 | 현재={currentVideoTime:F2}초 -> BGM={expectedVideoTime:F2}초");
                bgaPlayer.playbackSpeed = 1f;
                bgaPlayer.time = expectedVideoTime;
                syncCooldownTimer = VideoSeekCooldown;
                driftSeeks++;
                return;
            }

            float targetSpeed = absDiff <= VideoSpeedDeadband
                ? 1f
                : 1f - Mathf.Clamp(diff * VideoSpeedGain, -VideoMaxSpeedDelta, VideoMaxSpeedDelta);
            if (Mathf.Abs(bgaPlayer.playbackSpeed - targetSpeed) > 0.005f)
            {
                bgaPlayer.playbackSpeed = targetSpeed;
            }
        }

        private static void RecordDrift(float absDiff)
        {
            driftSamples++;
            driftSumAbs += absDiff;
            if (absDiff > driftMaxAbs) driftMaxAbs = absDiff;
            driftReportTimer += SyncCheckInterval;
            if (driftReportTimer < DriftReportInterval) return;

            // 곡마다 여러 번 나오는 반복 줄이라 Verbose입니다(로그 레벨 기준: 곡당 요약 한 줄만 Info). 싱크를 의심하면
            // MelonPreferences LogLevel을 Verbose로 올려 이 줄을 보십시오. 이상 징후인 시크 줄은 Info로 둡니다.
            ModLogger.Verbose($"[Sync.BGA] 최근 {driftReportTimer:F0}초 BGA-BGM 오차: 평균 {driftSumAbs / driftSamples * 1000f:F0}ms, 최대 {driftMaxAbs * 1000f:F0}ms, 시크 {driftSeeks}회");
            driftReportTimer = 0f;
            driftMaxAbs = 0f;
            driftSumAbs = 0f;
            driftSamples = 0;
            driftSeeks = 0;
        }

        private static bool TryGetMasterPlaybackTime(out float masterTime)
        {
            masterTime = 0f;

            AudioSource bgmSource = HwaBattleMediaController.ActiveAudioSource;
            if (bgmSource != null && bgmSource.clip != null && bgmSource.isPlaying)
            {
                masterTime = bgmSource.time;
                return IsFinite(masterTime) && masterTime >= 0f;
            }

            return TryReadStagePlaybackTime(out masterTime);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static bool TryReadStagePlaybackTime(out float masterTime)
        {
            masterTime = 0f;
            try
            {
                var stage = Il2CppFormulaBase.StageBattleComponent.instance;
                if (stage != null && stage.isInGame)
                {
                    masterTime = stage.timeFromMusicStart;
                    return IsFinite(masterTime) && masterTime >= 0f;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[HwaSyncManager] StageBattleComponent 재생 시각 조회 실패 (무시): {ex.Message}");
            }

            return false;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
