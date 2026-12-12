using MelonLoader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace muse_dash_test
{
    /// <summary>
    /// 배틀 진입 시 커스텀 BGM(.ogg) 및 커스텀 BGA(.mp4)를 디스크에서 로딩하고 재생/라이프사이클을 제어하는 컨트롤러 클래스입니다.
    /// 오디오 로딩/주입 로직은 이 파일에, 비디오 BGA 재생은 HwaBattleMediaController.Video.cs에,
    /// 일시정지/재개/정지 등 재생 라이프사이클 제어는 HwaBattleMediaController.Lifecycle.cs에 분리되어 있습니다.
    /// </summary>
    public static partial class HwaBattleMediaController
    {
        private static bool battleMediaInjectionStarted;
        // 게임이 음악을 이미 시작했는지(FixedOffset 이후). 레디·고 훅이 못 불린 배틀에서 주입이 늦게 끝나도 바로 틀기 위함입니다.
        internal static bool gameMusicStarted;
        /// <summary>BGA 비디오를 게임 음악 시작 뒤 BGM 위치에서 재생 시작했는지. 그 전에는 일시정지 해제(ResumeMedia)로도 틀지 않습니다.</summary>
        internal static bool videoStartedAtMusic;

        // 로드 코루틴이 끝났을 때 아직 같은 배틀인지 확인하는 번호입니다. 정지·리셋마다 올립니다.
        // 정지 뒤에 끝난 옛 로드가 클립을 틀어 결과 화면에서 소리가 되살아나던 문제를 막습니다.
        internal static int mediaGeneration;
        private static AudioSource injectedAudioSource;
        private static AudioSource cachedFallbackBgmSource;
        private static bool fallbackBgmLookupAttempted;
        // MelonCoroutines.Stop은 C# 이터레이터의 finally를 실행하지 않으므로 배틀 BGM 로드 코루틴과 요청도 추적해 중지 시 명시 해제합니다.
        private static object activeBattleBgmCoroutine;
        private static UnityWebRequest activeBattleRequest;
        // 우리가 직접 주입한 커스텀 배틀 BGM 클립만 추적합니다(해제 대상 한정).
        private static AudioClip injectedClip;
        // 이전 배틀에서 썼던 커스텀 클립들을 모아 두었다가, 어떤 AudioSource도 더 이상 참조하지 않고
        // FMOD 비동기 스트리머 유예 시간(RetireGraceSeconds)이 지난 뒤에만 안전하게 Destroy합니다.
        private static readonly List<RetiredClip> retiredClips = new List<RetiredClip>();
        private const float RetireGraceSeconds = 3f;

        private struct RetiredClip
        {
            public AudioClip Clip;
            public float RetiredAt;
        }

        internal static bool HasRetiredClips => retiredClips.Count > 0;
        internal static bool IsBattleMediaInjectionStarted => battleMediaInjectionStarted;
        internal static AudioSource ActiveAudioSource => injectedAudioSource;
        internal static AudioClip ActiveAudioClip => injectedClip;
        internal static string ActiveMp4Path { get; private set; }
        internal static string ActiveOggPath { get; private set; }

        private static void StopActiveBattleCoroutine()
        {
            if (activeBattleBgmCoroutine != null)
            {
                MelonCoroutines.Stop(activeBattleBgmCoroutine);
                activeBattleBgmCoroutine = null;
            }
            if (activeBattleRequest != null)
            {
                try
                {
                    activeBattleRequest.Abort();
                    activeBattleRequest.Dispose();
                }
                catch (Exception ex)
                {
                    ModLogger.Verbose($"[HwaBattleMediaController] 진행 중 UnityWebRequest 정리 예외(무시): {ex.Message}");
                }
                activeBattleRequest = null;
            }
        }

        public static void ResetState()
        {
            bool logVerbose = ModLogger.IsLevelEnabled(ModLogLevel.Verbose);
            long currentMem = logVerbose ? GC.GetTotalMemory(false) : 0L;
            string clipDesc = logVerbose ? DescribeAudioClip(injectedClip) : null;
            battleMediaInjectionStarted = false;
            gameMusicStarted = false;
            videoStartedAtMusic = false;
            injectedAudioSource = null;
            cachedFallbackBgmSource = null;
            fallbackBgmLookupAttempted = false;
            mediaGeneration++;
            StopActiveBattleCoroutine();
            DestroyActiveVideoQuad(null);
            // 여기서 즉시 Destroy하면 아직 새 클립이 로드되기 전이라 AudioManager.bgm.clip이 파괴된 클립을 가리켜
            // 재시작/결과창이 멈춥니다(b14b0a5 참고). 대신 은퇴 목록에 옮겨 두고 AudioManager.bgm.clip이 다른 클립으로
            // 교체된 뒤에 DestroyUnreferencedRetiredClips에서 안전하게 해제합니다.
            RetireClip(injectedClip);
            injectedClip = null;
            ProgressBarPatch.Reset();
            ProgressBarPatch.BeginBattle(); // 지난 배틀의 '끝까지 채움'이 새 배틀 GetTimeProgress에 남지 않게
            KeysoundProbe.Reset();
            HwaSyncManager.ResetCache();
            HwaSyncManager.SetBattleActive(true);
            if (logVerbose)
            {
                ModLogger.Verbose($"[HwaBattleMediaController.Memory] ResetState 상태 초기화 완료 (추적 클립={clipDesc}, 은퇴 대기={retiredClips.Count}개, ManagedHeap={currentMem / 1048576f:F2}MB)");
            }
        }

        private static AudioSource GetFallbackBgmSource()
        {
            if (cachedFallbackBgmSource != null) return cachedFallbackBgmSource;
            if (fallbackBgmLookupAttempted) return null;
            fallbackBgmLookupAttempted = true;
            GameObject go = GameObject.Find("HwaBattleBgmSource");
            if (go != null)
            {
                cachedFallbackBgmSource = go.GetComponent<AudioSource>();
            }
            return cachedFallbackBgmSource;
        }

        private static bool battleSweepPending;

        private static void RetireClip(AudioClip clip)
        {
            if (clip == null) return;
            for (int i = 0; i < retiredClips.Count; i++)
            {
                if (retiredClips[i].Clip == clip) return;
            }

            retiredClips.Add(new RetiredClip { Clip = clip, RetiredAt = Time.realtimeSinceStartup });
            // 다른 곳에서 정리를 부르지 않아도 유예(3초)가 끝나면 안전하게 해제되도록 지연 스윕을 1회만 예약합니다.
            if (!battleSweepPending)
            {
                battleSweepPending = true;
                MelonCoroutines.Start(SweepRetiredClipsAfterGrace());
            }
        }

        private static IEnumerator SweepRetiredClipsAfterGrace()
        {
            try
            {
                while (retiredClips.Count > 0)
                {
                    yield return new WaitForSecondsRealtime(RetireGraceSeconds + 0.5f);
                    DestroyUnreferencedRetiredClips("retire grace elapsed");
                }
            }
            finally
            {
                battleSweepPending = false;
            }
        }

        /// <summary>
        /// 은퇴 목록(<see cref="retiredClips"/>)에 있는 이전 배틀 커스텀 클립 중,
        /// 현재 활성 BGM <see cref="AudioSource"/>가 더 이상 물고 있지 않고
        /// FMOD 비동기 스트리머 유예 시간(<see cref="RetireGraceSeconds"/>)이 지난 클립만 골라 안전하게 파괴합니다.
        /// </summary>
        public static void DestroyUnreferencedRetiredClips(string reason)
        {
            if (retiredClips.Count == 0) return;

            try
            {
                AudioSource gameBgm = GameBgmSource.TryGet(out _);
                AudioClip activeGameClip = gameBgm != null ? gameBgm.clip : null;
                AudioClip activeInjectedSourceClip = injectedAudioSource != null ? injectedAudioSource.clip : null;

                AudioClip activeFallbackClip = null;
                AudioSource fallbackSource = GetFallbackBgmSource();
                if (fallbackSource != null)
                {
                    activeFallbackClip = fallbackSource.clip;
                }

                float now = Time.realtimeSinceStartup;
                bool logVerbose = ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

                for (int i = retiredClips.Count - 1; i >= 0; i--)
                {
                    AudioClip candidate = retiredClips[i].Clip;
                    if (candidate == null)
                    {
                        retiredClips.RemoveAt(i);
                        continue;
                    }

                    if (candidate == injectedClip ||
                        candidate == activeGameClip ||
                        candidate == activeInjectedSourceClip ||
                        candidate == activeFallbackClip)
                    {
                        continue;
                    }

                    // streamAudio = true 클립을 교체 직후 바로 Destroy하면 FMOD 비동기 스트리머가
                    // 버퍼를 읽는 도중 0xc0000005 크래시를 낼 수 있으므로 3초 유예 뒤 해제합니다.
                    if (now - retiredClips[i].RetiredAt < RetireGraceSeconds)
                    {
                        continue;
                    }

                    string candidateName = logVerbose ? candidate.name : null;
                    retiredClips.RemoveAt(i);
                    UnityEngine.Object.Destroy(candidate);
                    if (logVerbose)
                    {
                        ModLogger.Verbose($"[HwaBattleMediaController.Memory] 은퇴한 배틀 BGM 클립 해제 완료 ({reason}): {candidateName}");
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[HwaBattleMediaController.Memory] 은퇴 클립 정리 중 예외 ({reason}): {ex.Message}");
            }
        }

        public static void StartBattleMediaInjection()
        {
            if (!ModConfig.EnableBattleMedia)
            {
                ModLogger.Verbose("[HwaBattleMediaController.Debug] 스킵: ModConfig에서 BattleMedia 기능이 비활성화됨");
                return;
            }
            try
            {
                string debugUid = CustomPlaySession.Current.LastKnownMusicUid;
                ModLogger.Verbose($"[HwaBattleMediaController.Debug] StartBattleMediaInjection 호출: uid={debugUid}, {CustomPlaySession.Current.DescribeApplyDecision()}, battleMediaInjectionStarted={battleMediaInjectionStarted}");

                if (battleMediaInjectionStarted)
                {
                    ModLogger.Verbose("[HwaBattleMediaController.Debug] 스킵: 이미 이번 배틀에서 주입을 시작함 (battleMediaInjectionStarted=true)");
                    return;
                }

                if (!CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    ModLogger.Verbose($"[HwaBattleMediaController.Debug] 스킵: 커스텀 배틀 미디어 비활성 ({CustomPlaySession.Current.DescribeApplyDecision()})");
                    return;
                }

                HwaMenuBgmController.StopCustomMenuBgm("battle media injection started");
                battleMediaInjectionStarted = true;
                InjectBattleMedia();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController] 주입 시작 실패: {ex}");
            }
        }

        private static void InjectBattleMedia()
        {
            string uid = CustomPlaySession.Current.LastKnownMusicUid;

            bool isRootFallback = true;
            string songDir = HwaResourceManager.HwaFolderPath;
            if (HwaResourceManager.TryGetSongDirectory(uid, out string customDir) && !string.IsNullOrEmpty(customDir))
            {
                songDir = customDir;
                isRootFallback = false;
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                ModLogger.Verbose($"[HwaBattleMediaController] 메인 카메라 감지 완료: name={mainCam.name}, position={mainCam.transform.position}");
                if (InputOverlay.enableCinema)
                {
                    TryPlayVideo(mainCam, songDir, includeSubdirectories: !isRootFallback);
                }
                else
                {
                    ModLogger.Verbose("[HwaBattleMediaController] 시네마(BGA)가 설정에서 비활성화되어 있어 비디오 재생을 건너뜁니다.");
                }
            }
            else
            {
                ModLogger.Warning("[HwaBattleMediaController] 메인 카메라를 찾지 못했습니다.");
            }

            // 곡 선택 화면 미리듣기와 같은 규칙으로 고릅니다(SongAudioFiles). 루트 폴백 시에는 다른 곡 하위 폴더를 훑지 않습니다.
            string oggPath = SongAudioFiles.ResolveBgmOggPath(songDir, includeSubdirectories: !isRootFallback);
            ActiveOggPath = oggPath;
            if (string.IsNullOrWhiteSpace(oggPath))
            {
                ModLogger.Verbose($"[HwaBattleMediaController] ogg 파일을 찾지 못했습니다: folder={songDir}");
                return;
            }

            if (!string.IsNullOrEmpty(ActiveMp4Path))
            {
                var manifest = HwaResourceManager.GetManifest(uid);
                if (manifest == null || !manifest.BgaOffsetSeconds.HasValue)
                {
                    BgaAutoSyncService.StartBackgroundAnalysis(ActiveMp4Path, oggPath);
                }
            }

            if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
            {
                FileInfo oggInfo = new FileInfo(oggPath);
                ModLogger.Verbose($"[HwaBattleMediaController] ogg 주입 대상 발견: path={oggPath}, fileName={oggInfo.Name}, size={oggInfo.Length}, lastWrite={oggInfo.LastWriteTime:yyyy-MM-dd HH:mm:ss}");
            }

            AudioSource targetSource = FindBattleAudioSource();
            if (targetSource == null)
            {
                targetSource = CreateBattleAudioSource();
            }

            if (targetSource == null)
            {
                ModLogger.Warning("[HwaBattleMediaController] 배틀 AudioSource를 찾거나 생성하지 못했습니다.");
                return;
            }

            ModLogger.Verbose($"[HwaBattleMediaController] 대상 AudioSource 선택: {DescribeAudioSource(targetSource)}");
            StopActiveBattleCoroutine();
            activeBattleBgmCoroutine = MelonCoroutines.Start(LoadAndApplyClip(targetSource, oggPath, uid, mediaGeneration));
        }

        private static IEnumerator LoadAndApplyClip(AudioSource targetSource, string oggPath, string uid, int generation)
        {
            string uri = null;
            bool uriReady = false;
            try
            {
                uri = new Uri(oggPath).AbsoluteUri;
                uriReady = true;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController] ogg 경로 변환 실패: {ex}");
            }

            if (!uriReady)
            {
                yield break;
            }

            UnityWebRequest request = new UnityWebRequest(uri, "GET");
            activeBattleRequest = request;
            try
            {
                DownloadHandlerAudioClip handler = new DownloadHandlerAudioClip(uri, AudioType.OGGVORBIS);
                handler.streamAudio = true;
                request.downloadHandler = handler;
                yield return request.SendWebRequest();

                // 요청이 도는 동안 배틀이 끝났거나 다시 시작됐다면 이 클립은 더 이상 쓸 곳이 없습니다.
                if (generation != mediaGeneration || targetSource == null)
                {
                    ModLogger.Verbose($"[HwaBattleMediaController] 로드 도중 배틀 미디어가 정지되어 주입을 취소합니다: {oggPath}");
                    yield break;
                }

                if (!string.IsNullOrWhiteSpace(request.error))
                {
                    ModLogger.Error($"[HwaBattleMediaController] ogg 로드 실패: path={oggPath}, error={request.error}");
                    yield break;
                }

                AudioClip clip = null;
                bool clipReady = false;
                try
                {
                    clip = DownloadHandlerAudioClip.GetContent(request);
                    clipReady = true;
                }
                catch (Exception ex)
                {
                    ModLogger.Error($"[HwaBattleMediaController] 오디오 클립 변환 실패: {oggPath}, error={ex}");
                }

                if (!clipReady || clip == null)
                {
                    ModLogger.Error($"[HwaBattleMediaController] 오디오 클립이 비어 있습니다: {oggPath}");
                    yield break;
                }

                clip.name = Path.GetFileName(oggPath);
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    ModLogger.Verbose($"[HwaBattleMediaController] 로드한 클립 정보: {DescribeAudioClip(clip)}");
                }

                RetireClip(injectedClip);
                injectedClip = clip;
                targetSource.clip = clip;
                targetSource.loop = true;
                targetSource.playOnAwake = false;
                // 여기서 Play()하지 않습니다. 레디·고 이전에 틀면 게임 음악 시작(FixedOffset)과 어긋난 채 먼저 흘러갑니다.
                // 재생은 게임이 음악을 시작하는 순간 StartPlaybackAtGameStart가 맡습니다.
                targetSource.Stop();
                if (gameMusicStarted)
                {
                    // 디스크 지연 등으로 FixedOffset 이후에 로드가 끝났다면 게임의 getMusicOffset 공식
                    // (delay + timeFromMusicStart - offset)과 동일한 음악 타임라인 위치로 1회 시크한 뒤 재생합니다.
                    // 음수 delay 대기 후 FixedOffset 직후에는 timeFromMusicStart가 이미 |delay|초만큼 흘러 있으므로,
                    // delay·offset을 빼먹고 timeFromMusicStart만 넣으면 곡 앞부분이 잘리고 채보보다 앞서 재생됩니다.
                    TrySeekOnDelayedLoad(targetSource, clip, uid);
                    targetSource.Play();
                }
                injectedAudioSource = targetSource;
                DestroyUnreferencedRetiredClips("new battle BGM applied");
                ProgressBarPatch.OnCustomAudioClipLoaded(clip.length);

                string songLabel = HwaResourceManager.DescribeSongForLog(uid);
                string dur = LogFormatRules.FormatDuration(clip.length);
                string durSuffix = string.IsNullOrEmpty(dur) ? string.Empty : $" ({dur})";
                ModLogger.Msg($"[Media] 배틀 BGM 주입 ▶ {songLabel} | 파일: {clip.name}{durSuffix}");

                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    long heapMem = GC.GetTotalMemory(false);
                    ModLogger.Verbose($"[HwaBattleMediaController.Memory] 배틀 BGM 주입 완료 (ManagedHeap={heapMem / 1048576f:F2}MB): loadedClip={DescribeAudioClip(clip)}");
                }
            }
            finally
            {
                if (ReferenceEquals(activeBattleRequest, request))
                {
                    activeBattleRequest = null;
                }
                if (generation == mediaGeneration)
                {
                    activeBattleBgmCoroutine = null;
                }
                request.Dispose();
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void TrySeekOnDelayedLoad(AudioSource targetSource, AudioClip clip, string uid)
        {
            try
            {
                var stage = Il2CppFormulaBase.StageBattleComponent.instance;
                if (stage == null || !stage.isInGame) return;

                float elapsed = stage.timeFromMusicStart;
                var manifest = HwaResourceManager.GetManifest(uid);
                var stageInfo = Il2CppAssets.Scripts.Database.GlobalDataBase.s_StageInfo;
                float delay = manifest?.Delay.HasValue == true
                    ? (float)manifest.Delay.Value
                    : (stageInfo != null ? stageInfo.floatDelay : 0f);
                float offset = manifest?.Offset.HasValue == true
                    ? (float)manifest.Offset.Value
                    : stage.offset;
                float targetTime = delay + elapsed - offset;
                if (!float.IsNaN(targetTime) && !float.IsInfinity(targetTime)
                    && targetTime > 0.005f && clip.length > 0.1f && targetTime < clip.length - 0.05f)
                {
                    targetSource.time = targetTime;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[HwaBattleMediaController] 지연 로드 시크 보정 생략: {ex.Message}");
            }
        }

        private static AudioSource FindBattleAudioSource()
        {
            // 게임 6.7.0부터 AudioManager가 BGM 옆에 "BGM_OneShot"(m_BgmOneShotSource) 소스를 하나 더 만듭니다.
            // 아래 이름 스캔만 쓰면 FindObjectsOfType 순서에 따라 그쪽이 먼저 걸려, 원곡은 진짜 BGM에서 그대로
            // 나오고 커스텀 곡은 옆에서 따로 나와 둘이 겹쳐 들립니다. 그래서 게임이 원곡을 트는 소스를 직접 씁니다.
            // (AudioManager 접근은 GameBgmSource에 분리돼 있어서, 그 멤버가 업데이트로 사라져도 아래 스캔은 돕니다.)
            AudioSource gameBgm = GameBgmSource.TryGet(out string failure);
            if (gameBgm != null)
            {
                return gameBgm;
            }
            ModLogger.Warning($"[HwaBattleMediaController] AudioManager.bgm을 얻지 못해 이름 스캔으로 대상 AudioSource를 찾습니다: {failure}");

            try
            {
                AudioSource[] sources = UnityEngine.Object.FindObjectsOfType<AudioSource>();
                if (sources == null || sources.Length == 0)
                {
                    return null;
                }

                AudioSource fallback = null;
                foreach (AudioSource source in sources)
                {
                    if (source == null || source.gameObject == null)
                    {
                        continue;
                    }

                    if (GameBgmSource.IsOneShotSource(source))
                    {
                        continue;
                    }

                    string objectName = source.gameObject.name ?? string.Empty;
                    string clipName = source.clip != null ? source.clip.name : string.Empty;
                    if (LooksLikeBattleAudio(objectName) || LooksLikeBattleAudio(clipName))
                    {
                        return source;
                    }

                    if (fallback == null && source.gameObject.activeInHierarchy)
                    {
                        fallback = source;
                    }
                }

                return fallback;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController] AudioSource 탐색 실패: {ex}");
                return null;
            }
        }

        private static AudioSource CreateBattleAudioSource()
        {
            try
            {
                GameObject gameObject = new GameObject("HwaBattleBgmSource");
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = true;
                cachedFallbackBgmSource = source;
                fallbackBgmLookupAttempted = true;
                return source;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController] AudioSource 생성 실패: {ex}");
                return null;
            }
        }

        private static bool LooksLikeBattleAudio(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            return text.IndexOf("battle", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("bgm", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("music", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("stage", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("song", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string DescribeAudioSource(AudioSource source)
        {
            if (source == null) return "(null)";
            string goName = source.gameObject != null ? source.gameObject.name : "(no go)";
            string clipName = source.clip != null ? source.clip.name : "(null)";
            string clipDetails = source.clip != null ? DescribeAudioClip(source.clip) : "(null)";
            return $"AudioSource(go={goName}, clip={clipName}, playing={source.isPlaying}, mute={source.mute}, volume={source.volume}, loop={source.loop}, enabled={source.enabled}, clipInfo={clipDetails})";
        }

        private static string DescribeAudioClip(AudioClip clip)
        {
            if (clip == null) return "(null)";
            return $"AudioClip(name={clip.name}, length={clip.length:0.000}, samples={clip.samples}, frequency={clip.frequency}, channels={clip.channels}, loadType={clip.loadType}, loadState={clip.loadState}, preload={clip.preloadAudioData})";
        }
    }
}
