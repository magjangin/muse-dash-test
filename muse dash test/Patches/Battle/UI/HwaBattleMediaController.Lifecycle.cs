using MelonLoader;
using System;
using UnityEngine;
using UnityEngine.Video;

namespace muse_dash_test
{
    /// <summary>
    /// HwaBattleMediaController의 재생 라이프사이클 제어부입니다.
    /// 일시정지/재개(일시정지 화면 진입·복귀), 정지(배틀 종료)에 맞춰
    /// 커스텀 BGM(injectedAudioSource / HwaBattleBgmSource)과 배경 비디오(VideoPlayer)의 상태를 일괄 조작합니다.
    /// 미디어 로딩/주입 로직은 HwaBattleMediaController.cs를 참고하세요.
    /// </summary>
    public static partial class HwaBattleMediaController
    {
        // ==========================================
        // 라이프사이클 미디어 상태 일괄 조작 인터페이스
        // ==========================================

        /// <summary>
        /// 게임이 음악을 시작(오프셋 시크 + 음소거 해제)한 직후 커스텀 BGM이 안 돌고 있으면 틉니다.
        /// 게임이 이미 시크해 둔 위치(timeSamples)에서 이어 재생됩니다.
        /// </summary>
        public static void OnGameMusicStarted(AudioSource bgm)
        {
            try
            {
                gameMusicStarted = true;
                // 레디·고 훅이 불리지 않은 배틀의 안전망: 아직 주입 전이면 지금 시작합니다(로드가 끝나면 바로 재생).
                StartBattleMediaInjection();
                // 게임 업데이트로 AudioManager.bgm이 바뀌어 bgm이 null이더라도, 이름 스캔 폴백으로 잡은 injectedAudioSource가 있으면 재생합니다.
                AudioSource target = bgm != null ? bgm : injectedAudioSource;
                if (target == null || injectedAudioSource == null || target.Pointer != injectedAudioSource.Pointer || target.clip == null)
                {
                    return;
                }

                if (!target.isPlaying)
                {
                    target.Play();
                    ModLogger.Msg($"[HwaBattleMediaController] 게임 음악 시작 시점에 커스텀 BGM 재생 시작: bgm.time={target.time:F3}");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController] StartPlaybackAtGameStart 중 오류: {ex}");
            }
        }

        public static void PauseMedia()
        {
            try
            {
                ModLogger.Msg("[HwaBattleMediaController] PauseMedia 호출됨 - 비디오 및 BGM을 일시정지합니다.");
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    VideoPlayer vp = mainCam.GetComponentInChildren<VideoPlayer>();
                    if (vp != null && vp.isPlaying)
                    {
                        vp.Pause();
                        ModLogger.Msg("[HwaBattleMediaController] 배경 비디오 재생을 일시정지했습니다.");
                    }
                }

                if (injectedAudioSource != null && injectedAudioSource.isPlaying)
                {
                    injectedAudioSource.Pause();
                    ModLogger.Msg("[HwaBattleMediaController] 주입된 BGM 오디오 재생을 일시정지했습니다.");
                }

                AudioSource bgm = GetFallbackBgmSource();
                if (bgm != null && bgm.isPlaying)
                {
                    bgm.Pause();
                    ModLogger.Msg("[HwaBattleMediaController] 커스텀 BGM 오디오 재생을 일시정지했습니다.");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController] PauseMedia 중 오류: {ex}");
            }
        }

        public static void ResumeMedia(bool isExit)
        {
            try
            {
                ModLogger.Verbose($"[HwaBattleMediaController] ResumeMedia 호출됨 (isExit={isExit}) - 비디오 및 BGM을 재개/정지합니다.");
                if (isExit)
                {
                    StopMedia();
                    return;
                }

                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    VideoPlayer vp = mainCam.GetComponentInChildren<VideoPlayer>();
                    // 음악 시작 전(카운트다운 중 일시정지)에는 틀지 않습니다. 시작은 HwaSyncManager가 BGM 위치에서 합니다.
                    if (vp != null && videoStartedAtMusic)
                    {
                        bool wasPlaying = vp.isPlaying;
                        bool wasPrepared = vp.isPrepared;
                        // 일시정지 직전에 드리프트 보정으로 변속(±15%)되어 있었다면 1배속으로 복구해야
                        // NotifyResume() 0.5초 쿨다운 동안 변속 상태가 유지되며 자가 드리프트가 생기는 문제를 막습니다.
                        vp.playbackSpeed = 1f;
                        vp.Play();
                        ModLogger.Msg($"[HwaBattleMediaController] 배경 비디오 재생을 재개했습니다. (이전 상태: isPlaying={wasPlaying}, isPrepared={wasPrepared})");
                    }
                }

                if (injectedAudioSource != null && !injectedAudioSource.isPlaying)
                {
                    injectedAudioSource.UnPause();
                    ModLogger.Msg("[HwaBattleMediaController] 주입된 BGM 오디오 재생을 재개했습니다.");
                }

                AudioSource bgm = GetFallbackBgmSource();
                if (bgm != null && !bgm.isPlaying)
                {
                    bgm.UnPause();
                    ModLogger.Msg("[HwaBattleMediaController] 커스텀 BGM 오디오 재생을 재개했습니다.");
                }

                HwaSyncManager.NotifyResume();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController] ResumeMedia 중 오류: {ex}");
            }
        }

        public static void StopMedia()
        {
            // 진행 중인 로드가 끝나도 재생하지 않도록 세대를 올리고 활성 로드 요청도 즉시 중단합니다.
            mediaGeneration++;
            StopActiveBattleCoroutine();
            // 진행바 기준 길이(ProgressBarPatch.Reset)는 여기서 지우지 않습니다. StopMedia 뒤에도 End까지 진행바가
            // 같은 분모로 차올라야 하고(예전엔 여기서 지워 채보 길이로 바뀌며 바가 툭 찼음), 다음 배틀의 ResetState가 지웁니다.
            HwaSyncManager.SetBattleActive(false);
            HwaSyncManager.ResetCache();
            try
            {
                if (ModLogger.IsLevelEnabled(ModLogLevel.Info))
                {
                    long heapMem = GC.GetTotalMemory(false);
                    ModLogger.Msg($"[HwaBattleMediaController.Memory] StopMedia 호출됨 - 비디오 및 BGM 정지 시작 (ManagedHeap={heapMem / 1048576f:F2}MB)");
                }
                
                Camera mainCam = Camera.main;
                if (mainCam != null)
                {
                    Transform existingQuad = mainCam.transform.Find("VideoBackgroundQuad");
                    if (existingQuad != null && existingQuad.gameObject != null)
                    {
                        VideoPlayer vp = existingQuad.GetComponent<VideoPlayer>();
                        if (vp != null)
                        {
                            vp.Stop();
                            vp.targetMaterialRenderer = null;
                        }
                        // Destroy는 프레임 끝까지 계층에 남아 같은 프레임의 Transform.Find 충돌을 일으킬 수 있으므로 부모에서 먼저 분리합니다.
                        existingQuad.SetParent(null, false);
                        UnityEngine.Object.Destroy(existingQuad.gameObject);
                        ModLogger.Msg("[HwaBattleMediaController] 배경 비디오 쿼드 오브젝트를 정상 파괴하고 리소스를 반환했습니다.");
                    }
                    else
                    {
                        VideoPlayer vp = mainCam.GetComponentInChildren<VideoPlayer>();
                        if (vp != null)
                        {
                            vp.Stop();
                            ModLogger.Msg("[HwaBattleMediaController] 배경 비디오 재생을 완전히 멈췄습니다.");
                        }
                    }
                }

                // 캐싱된 주입 BGM 소스 정지
                if (injectedAudioSource != null)
                {
                    try
                    {
                        if (injectedAudioSource.gameObject != null)
                        {
                            injectedAudioSource.Stop();
                            ModLogger.Msg($"[HwaBattleMediaController] 캐싱된 주입 BGM 소스 정지 완료: go={injectedAudioSource.gameObject.name}, playing={injectedAudioSource.isPlaying}");
                        }
                    }
                    catch (Exception ex)
                    {
                        ModLogger.Warning($"[HwaBattleMediaController] 캐싱된 주입 BGM 소스 정지 중 예외 발생: {ex.Message}");
                    }
                    injectedAudioSource = null;
                }

                // [중요] 여기서 injectedClip을 즉시 Destroy하면 안 됩니다.
                // StopMedia는 게임 종료 흐름(End, 예전에는 OnShowVictory 동기 이벤트) 안에서 호출되는데, 그 흐름은
                // 게임의 GameMusic.BattleEnd() 실행 도중 동기로 디스패치됩니다. 게임의 BGM AudioSource는
                // 아직 이 클립을 참조 중이라, 여기서 파괴하면 BattleEnd가 복귀해 파괴된 클립을 건드려
                // NullReferenceException으로 죽고(매 프레임 반복), 결과 화면으로 절대 넘어가지 못합니다.
                // 또한 ResetState() 시점에도 아직 새 클립이 로드되기 전이라 AudioManager.bgm.clip이
                // 이전 클립을 가리키고 있으므로 그 자리에서 바로 파괴하면 재도전이 멈춥니다(b14b0a5).
                //
                // 대신 ResetState()에서는 클립을 retiredClips 목록으로만 옮기고, 다음 배틀 클립이나
                // 메뉴 BGM이 AudioManager.bgm.clip을 실제로 교체한 직후에만 DestroyUnreferencedRetiredClips로
                // 참조가 완전히 끊긴 은퇴 클립을 파괴하여 장시간(3시간+) 플레이 시 FMOD/오디오 스트림 누수를 막습니다.

                AudioSource bgm = GetFallbackBgmSource();
                if (bgm != null)
                {
                    bgm.Stop();
                    ModLogger.Msg("[HwaBattleMediaController] HwaBattleBgmSource 재생을 완전히 멈췄습니다.");
                }

                // 진단용: Verbose가 켜져 있을 때만 씬의 AudioSource 전체를 스캔합니다.
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    AudioSource[] allSources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
                    if (allSources != null && allSources.Length > 0)
                    {
                        ModLogger.Verbose($"[HwaBattleMediaController.Debug] 현재 씬의 AudioSource 진단 (총 {allSources.Length}개):");
                        foreach (var src in allSources)
                        {
                            if (src == null || src.gameObject == null) continue;
                            string clipName = src.clip != null ? src.clip.name : "(null)";
                            ModLogger.Verbose($"  - GameObject='{src.gameObject.name}', clip='{clipName}', isPlaying={src.isPlaying}, loop={src.loop}, volume={src.volume}");
                        }
                    }
                    else
                    {
                        ModLogger.Verbose("[HwaBattleMediaController.Debug] 현재 씬에 AudioSource가 존재하지 않습니다.");
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController] StopMedia 중 오류: {ex}");
            }
        }
    }
}
