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
        private static float cachedBgaOffsetSeconds = 0f;
        private static bool? cachedBgaLoopOverride = null;
        private static bool waitingForOffsetStart = false;
        public static bool IsWaitingForOffsetStart => waitingForOffsetStart;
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
            cachedBgaOffsetSeconds = 0f;
            cachedBgaLoopOverride = null;
            waitingForOffsetStart = false;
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
                // 커스텀 곡 배틀 중이 아니면 IL2CPP 조회(Time.deltaTime, PnlBattle.instance 등)를 하나도 하지 않고 바로 나갑니다.
                // (커스텀 곡을 고른 채 곡 선택/준비 메뉴에 머물 때도 battleActive == false라 프레임당 0비용)
                if (!battleActive || !CustomPlaySession.Current.ShouldApplyExperimentChart) return;

                if (syncCooldownTimer > 0f)
                {
                    syncCooldownTimer = Math.Max(0f, syncCooldownTimer - Time.deltaTime);
                }

                // 진행바 갱신은 슬라이더가 없거나 비활성(UI 숨김, 콜라보 UI 교체 전환, 업데이트 필드명 변경 등)이더라도
                // 아래 BGA 비디오 시작·싱크를 가로막지 않도록 분리합니다. 배틀 자체를 벗어난 경우에만 반환합니다.
                if (!TryUpdateProgressBar()) return;

                // BGA 시작은 매 프레임 확인합니다(음악 시작 순간을 놓치지 않게). 캐시된 참조라 BGA 없는 곡에서도 값쌉니다.
                VideoPlayer bgaPlayer = GetOrFindBgaPlayer();
                if (bgaPlayer != null)
                {
                    if (!HwaBattleMediaController.videoStartedAtMusic)
                    {
                        TryStartVideoAtMusicTime(bgaPlayer);
                    }
                    else
                    {
                        TryApplyPendingAutoSync(bgaPlayer);
                        ProcessBgaHotkeys(bgaPlayer);
                    }
                }

                syncCheckTimer += Time.deltaTime;
                if (syncCheckTimer < SyncCheckInterval)
                {
                    return;
                }
                syncCheckTimer = 0f;

                if (Time.timeScale <= 0f) return;
                if (bgaPlayer == null || !bgaPlayer.isPrepared) return;
                if (!bgaPlayer.isPlaying && !waitingForOffsetStart) return;

                CorrectVideoDrift(bgaPlayer);
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("HwaSync.HandleBattleSynchronization", $"[Sync.BGA] 동기화 보정 예외 (이후 생략): {ex.GetType().Name}: {ex.Message}");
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
            catch (Exception ex) when (ex is MissingMemberException || ex is TypeLoadException)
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
            if (!TryGetMasterPlaybackTime(out float masterTime, out float bgmDuration)) return;

            var manifest = HwaResourceManager.GetManifest(CustomPlaySession.Current.LastKnownMusicUid);
            if (manifest?.BgaOffsetSeconds is double off && double.IsFinite(off))
            {
                cachedBgaOffsetSeconds = (float)off;
            }
            else if (BgaAutoSyncService.TryGetCachedOffset(HwaBattleMediaController.ActiveMp4Path, HwaBattleMediaController.ActiveOggPath, out float cachedOff))
            {
                cachedBgaOffsetSeconds = cachedOff;
            }
            else
            {
                cachedBgaOffsetSeconds = 0f;
            }
            cachedBgaLoopOverride = manifest?.BgaLoop;

            HwaBattleMediaController.videoStartedAtMusic = true;
            float videoDuration = (float)bgaPlayer.length;
            BgaSyncPlan plan = BgaSyncRules.ComputePlan(masterTime, bgmDuration, videoDuration, cachedBgaOffsetSeconds, cachedBgaLoopOverride);
            bgaPlayer.isLooping = plan.IsLooping;
            bgaPlayer.playbackSpeed = 1f;
            bgaPlayer.SetDirectAudioMute(0, !InputOverlay.enableCinemaAudio);

            string offsetNote = Math.Abs(cachedBgaOffsetSeconds) > 0.0005f ? $", 오프셋={cachedBgaOffsetSeconds:+0.000;-0.000}s" : string.Empty;
            string lengthNote = float.IsFinite(bgmDuration) && bgmDuration > 0.5f && float.IsFinite(videoDuration) && videoDuration > 0.5f
                ? $" (BGM={bgmDuration:F1}s, BGA={videoDuration:F1}s, {(plan.IsLooping ? "루프" : "비루프")}{offsetNote})"
                : string.Empty;

            if (plan.ShouldWait)
            {
                waitingForOffsetStart = true;
                bgaPlayer.time = 0;
                if (bgaPlayer.isPlaying) bgaPlayer.Pause();
                ResetDriftStats();
                ModLogger.Msg($"[Sync.BGA] 오프셋 대기로 BGA 시작 보류: bgm.time={masterTime:F3}s{lengthNote}");
                return;
            }

            waitingForOffsetStart = false;
            if (float.IsFinite(plan.ExpectedVideoTime) && plan.ExpectedVideoTime > 0.001f) bgaPlayer.time = plan.ExpectedVideoTime;
            bgaPlayer.Play();
            // 시작 시크가 끝날 때까지 video.time은 0을 돌려줍니다. 바로 보정하면 같은 위치로 한 번 더 시크했습니다
            // (2026-11-21 실기: 시작 35ms 뒤 "오차 -1.285초" 시크). 시크 대기 시간만큼 보정을 쉽니다.
            syncCooldownTimer = VideoSeekCooldown;
            ResetDriftStats();
            ModLogger.Msg($"[Sync.BGA] 음악 시작에 맞춰 BGA 재생 시작: bgm.time={masterTime:F3}s, video.time→{plan.ExpectedVideoTime:F3}s{lengthNote}");
        }

        private static void TryApplyPendingAutoSync(VideoPlayer bgaPlayer)
        {
            if (!BgaAutoSyncService.TryConsumePendingOffset(HwaBattleMediaController.ActiveMp4Path, HwaBattleMediaController.ActiveOggPath, out float autoOffset))
            {
                return;
            }

            var manifest = HwaResourceManager.GetManifest(CustomPlaySession.Current.LastKnownMusicUid);
            if (manifest != null && manifest.BgaOffsetSeconds.HasValue)
            {
                return;
            }

            ApplyNewOffsetImmediately(bgaPlayer, autoOffset, "자동 파형 싱크 적용");
        }

        private static void ProcessBgaHotkeys(VideoPlayer bgaPlayer)
        {
            if (Time.timeScale <= 0f) return;

            if (Input.GetKeyDown(KeyCode.F6))
            {
                bool enabled = InputOverlay.ToggleCinemaAudio();
                ModLogger.Msg($"[Sync.BGA] F6: BGA 소리 {(enabled ? "켬" : "끔")}");
                return;
            }

            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float step = shift ? 0.01f : 0.05f;

            if (Input.GetKeyDown(KeyCode.F7))
            {
                float next = cachedBgaOffsetSeconds - step;
                BgaAutoSyncService.SaveCachedOffset(HwaBattleMediaController.ActiveMp4Path, HwaBattleMediaController.ActiveOggPath, next);
                ApplyNewOffsetImmediately(bgaPlayer, next, $"F7: BGA 오프셋 {step * 1000f:F0}ms 늦춤");
            }
            else if (Input.GetKeyDown(KeyCode.F8))
            {
                float next = cachedBgaOffsetSeconds + step;
                BgaAutoSyncService.SaveCachedOffset(HwaBattleMediaController.ActiveMp4Path, HwaBattleMediaController.ActiveOggPath, next);
                ApplyNewOffsetImmediately(bgaPlayer, next, $"F8: BGA 오프셋 {step * 1000f:F0}ms 앞당김");
            }
            else if (Input.GetKeyDown(KeyCode.F9))
            {
                if (shift)
                {
                    BgaAutoSyncService.SaveCachedOffset(HwaBattleMediaController.ActiveMp4Path, HwaBattleMediaController.ActiveOggPath, 0f);
                    ApplyNewOffsetImmediately(bgaPlayer, 0f, "Shift+F9: BGA 오프셋 초기화");
                }
                else
                {
                    ModLogger.Msg("[Sync.BGA] F9: 자동 파형 싱크 재분석 시작");
                    BgaAutoSyncService.StartBackgroundAnalysis(HwaBattleMediaController.ActiveMp4Path, HwaBattleMediaController.ActiveOggPath, forceReanalyze: true);
                }
            }
        }

        private static void ApplyNewOffsetImmediately(VideoPlayer bgaPlayer, float newOffsetSeconds, string reason)
        {
            cachedBgaOffsetSeconds = newOffsetSeconds;
            if (!bgaPlayer.isPrepared || !TryGetMasterPlaybackTime(out float masterTime, out float bgmDuration))
            {
                return;
            }

            float videoDuration = (float)bgaPlayer.length;
            BgaSyncPlan plan = BgaSyncRules.ComputePlan(masterTime, bgmDuration, videoDuration, cachedBgaOffsetSeconds, cachedBgaLoopOverride);
            bgaPlayer.isLooping = plan.IsLooping;
            bgaPlayer.playbackSpeed = 1f;

            if (plan.ShouldWait)
            {
                waitingForOffsetStart = true;
                bgaPlayer.time = 0;
                if (bgaPlayer.isPlaying) bgaPlayer.Pause();
                ModLogger.Msg($"[Sync.BGA] {reason} -> 오프셋={newOffsetSeconds:+0.000;-0.000;0.000}s (대기 중)");
                return;
            }

            waitingForOffsetStart = false;
            bgaPlayer.time = plan.ExpectedVideoTime;
            if (!bgaPlayer.isPlaying) bgaPlayer.Play();
            syncCooldownTimer = VideoSeekCooldown;
            ModLogger.Msg($"[Sync.BGA] {reason} -> 오프셋={newOffsetSeconds:+0.000;-0.000;0.000}s, video.time→{plan.ExpectedVideoTime:F3}s");
        }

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
            if (!float.IsFinite(videoDuration) || videoDuration <= 0.5f || !TryGetMasterPlaybackTime(out float masterTime, out float bgmDuration)) return;

            BgaSyncPlan plan = BgaSyncRules.ComputePlan(masterTime, bgmDuration, videoDuration, cachedBgaOffsetSeconds, cachedBgaLoopOverride);
            if (bgaPlayer.isLooping != plan.IsLooping)
            {
                bgaPlayer.isLooping = plan.IsLooping;
            }

            if (waitingForOffsetStart)
            {
                if (plan.ShouldWait) return;

                waitingForOffsetStart = false;
                if (float.IsFinite(plan.ExpectedVideoTime) && plan.ExpectedVideoTime > 0.001f) bgaPlayer.time = plan.ExpectedVideoTime;
                bgaPlayer.playbackSpeed = 1f;
                bgaPlayer.Play();
                syncCooldownTimer = VideoSeekCooldown;
                ModLogger.Msg($"[Sync.BGA] 오프셋 도달로 BGA 재생 시작: bgm.time={masterTime:F3}s, video.time→{plan.ExpectedVideoTime:F3}s");
                return;
            }

            float currentVideoTime = (float)bgaPlayer.time;
            BgaDriftCorrection correction = BgaSyncRules.ComputeDriftCorrection(plan, currentVideoTime, videoDuration);
            if (correction.Kind == BgaDriftActionKind.Skip || correction.Kind == BgaDriftActionKind.WaitAtStart) return;

            RecordDrift(correction.AbsDiff);

            if (correction.Kind == BgaDriftActionKind.Seek)
            {
                ModLogger.Msg($"[Sync.BGA] 오차가 커서 시크: 오차={correction.Diff:+0.000;-0.000}초 | 현재={currentVideoTime:F2}초 -> 기대={correction.TargetTime:F2}초");
                bgaPlayer.playbackSpeed = 1f;
                bgaPlayer.time = correction.TargetTime;
                syncCooldownTimer = VideoSeekCooldown;
                driftSeeks++;
                return;
            }

            if (Math.Abs(bgaPlayer.playbackSpeed - correction.TargetSpeed) > 0.005f)
            {
                bgaPlayer.playbackSpeed = correction.TargetSpeed;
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

        private static bool TryGetMasterPlaybackTime(out float masterTime, out float bgmDuration)
        {
            masterTime = 0f;
            bgmDuration = 0f;

            AudioSource bgmSource = HwaBattleMediaController.ActiveAudioSource;
            if (bgmSource != null && bgmSource.clip != null && bgmSource.isPlaying)
            {
                masterTime = bgmSource.time;
                bgmDuration = bgmSource.clip.length;
                return float.IsFinite(masterTime) && masterTime >= 0f;
            }

            if (TryReadStagePlaybackTime(out masterTime))
            {
                bgmDuration = ProgressBarPatch.GetEffectiveDuration();
                return true;
            }

            return false;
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
                    return float.IsFinite(masterTime) && masterTime >= 0f;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[HwaSyncManager] StageBattleComponent 재생 시각 조회 실패 (무시): {ex.Message}");
            }

            return false;
        }
    }
}
