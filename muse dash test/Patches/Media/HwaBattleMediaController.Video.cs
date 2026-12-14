using MelonLoader;
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace muse_dash_test
{
    public static partial class HwaBattleMediaController
    {
        // 비디오 BGA 쿼드용 공유 머티리얼(매 배틀 new Material 생성으로 인한 네이티브 누수 방지).
        private static Material sharedVideoMaterial;
        private static GameObject activeVideoQuad;
        private static VideoPlayer activeVideoPlayer;
        private static bool videoQuadRevealed;

        // BGA 쿼드의 정렬 위치. 게임에는 "Background" 정렬 레이어가 없어(있는 것은 하늘용 "Bg") 예전 값 "Background"는
        // 조용히 Default로 들어갔고, 순서 -17이 펫(-20)·캐릭터 그림자(-21)보다 위라서 BGA가 둘을 덮었습니다(2026-12-12 실측).
        // -22는 그 둘 바로 아래이자, 씬 1~12 배경(Default 레이어 최대 -27)과 피버 배경 연출(char_common_battle, -23 이하)보다 위입니다.
        // 같은 순서(-22)인 캐릭터 연출(boom_light_dark)은 카메라에 더 가까워 BGA 위에 그려집니다.
        // 이 값이 바꾸는 것: 12번 씬의 s12_light_near(-20)도 이제 BGA 위에 보입니다(순서 0인 전경 장식은 예전부터 위).
        private const string VideoSortingLayer = "Default";
        private const int VideoSortingOrder = -22;

        private static void TryPlayVideo(Camera mainCam, string folderPath, bool includeSubdirectories = true)
        {
            GameObject quad = null;
            try
            {
                if (mainCam == null || !Directory.Exists(folderPath))
                {
                    return;
                }

                SearchOption searchOption = includeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                string[] mp4Files = Directory.GetFiles(folderPath, "*.mp4", searchOption);
                if (mp4Files == null || mp4Files.Length == 0)
                {
                    ModLogger.Verbose($"[HwaBattleMediaController.Video] {folderPath} 폴더에 mp4 파일이 없습니다.");
                    return;
                }

                Array.Sort(mp4Files, StringComparer.OrdinalIgnoreCase);
                string mp4Path = mp4Files[0];
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    FileInfo mp4Info = new FileInfo(mp4Path);
                    ModLogger.Verbose($"[HwaBattleMediaController.Video] mp4 비디오 주입 대상 발견: path={mp4Path}, fileName={mp4Info.Name}, size={mp4Info.Length}");
                }

                DestroyActiveVideoQuad(mainCam);

                quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                if (quad == null) return;
                quad.name = "VideoBackgroundQuad";

                var col = quad.GetComponent("MeshCollider");
                if (col != null) UnityEngine.Object.Destroy(col);

                quad.transform.parent = mainCam.transform;
                quad.transform.localPosition = new Vector3(0f, 0f, 25f);

                float height = mainCam.orthographicSize * 2f;
                float width = height * mainCam.aspect;
                quad.transform.localScale = new Vector3(width, height, 1f);

                MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
                if (renderer == null)
                {
                    UnityEngine.Object.Destroy(quad);
                    quad = null;
                    return;
                }
                Material videoMaterial = GetOrCreateSharedVideoMaterial();
                if (videoMaterial != null)
                {
                    renderer.sharedMaterial = videoMaterial;
                }
                else
                {
                    ModLogger.Warning("[HwaBattleMediaController.Video] 폴백 셰이더를 찾지 못하여 기본 생성된 머티리얼을 재사용합니다.");
                }

                renderer.sortingLayerName = VideoSortingLayer;
                renderer.sortingOrder = VideoSortingOrder;
                // 첫 프레임이 디코딩되기 전에는 _MainTex가 비어 있어 화면 전체가 하얗게 그려집니다.
                // Play() 후 첫 프레임이 준비될 때까지 렌더러를 꺼 두어 뒤쪽 스테이지 배경을 유지합니다.
                renderer.enabled = false;
                videoQuadRevealed = false;

                VideoPlayer videoPlayer = quad.AddComponent<VideoPlayer>();
                videoPlayer.renderMode = VideoRenderMode.MaterialOverride;
                videoPlayer.targetMaterialRenderer = renderer;
                videoPlayer.targetMaterialProperty = "_MainTex";
                // 항상 Direct 출력으로 준비하되 SetDirectAudioMute로 음소거를 제어하면
                // MelonPreferences(EnableCinemaAudio) 또는 config.txt(시네마소리) 변경 시에도 즉시 BGA 소리를 켜고 끌 수 있습니다.
                bool cinemaAudio = ModConfig.EnableCinemaAudio && InputOverlay.enableCinemaAudio;
                videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
                videoPlayer.SetDirectAudioMute(0, !cinemaAudio);
                videoPlayer.playOnAwake = false;
                videoPlayer.skipOnDrop = true;
                videoPlayer.waitForFirstFrame = true;
                videoPlayer.url = mp4Path;
                videoPlayer.isLooping = true;
                // 여기(레디·고)서는 디코더만 준비합니다. 재생은 게임이 음악을 시작한 뒤 BGM 위치에서 시작합니다
                // (HwaSyncManager.TryStartVideoAtMusicTime). 예전에는 여기서 Play()해 음악보다 수 초 먼저 흘렀습니다.
                videoStartedAtMusic = false;
                activeVideoQuad = quad;
                activeVideoPlayer = videoPlayer;
                HwaSyncManager.SetBgaPlayer(videoPlayer);
                videoPlayer.Prepare();
                string songLabel = HwaResourceManager.DescribeSongForLog(CustomPlaySession.Current.LastKnownMusicUid);
                ModLogger.Msg($"[Media] 배틀 BGA 준비 ▶ {songLabel} | 파일: {Path.GetFileName(mp4Path)}");
                ModLogger.Verbose($"[HwaBattleMediaController.Video] BGA 비디오 세부 설정: path={mp4Path}, 음악 시작 때 BGM 위치에서 재생, 영상 오디오 {(cinemaAudio ? "켬" : "끔")}");

                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    MelonCoroutines.Start(MonitorVideoPlayback(videoPlayer, mediaGeneration));
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[HwaBattleMediaController.Video] 비디오 재생 중 오류 발생: {ex}");

                // 쿼드를 만든 뒤 설정(정렬 레이어·VideoPlayer 추가 등) 중에 던지면, 기본 머티리얼의 쿼드가 카메라에 붙은 채
                // 남아 배경을 가렸고 정리 대상(activeVideoQuad)에도 없어 배틀이 끝나도 지워지지 않았습니다.
                if (quad != null && !ReferenceEquals(quad, activeVideoQuad))
                {
                    try { UnityEngine.Object.Destroy(quad); }
                    catch (Exception destroyEx) { ModLogger.Verbose($"[HwaBattleMediaController.Video] 실패한 쿼드 정리 예외: {destroyEx.Message}"); }
                }
            }
        }

        private static bool DestroyActiveVideoQuad(Camera mainCam)
        {
            bool destroyed = false;
            if (activeVideoPlayer != null)
            {
                try
                {
                    activeVideoPlayer.Stop();
                    activeVideoPlayer.targetMaterialRenderer = null;
                }
                catch { }
            }
            if (activeVideoQuad != null)
            {
                try
                {
                    activeVideoQuad.transform.SetParent(null, false);
                    UnityEngine.Object.Destroy(activeVideoQuad);
                    destroyed = true;
                }
                catch { }
            }
            activeVideoPlayer = null;
            activeVideoQuad = null;
            videoQuadRevealed = false;
            HwaSyncManager.SetBgaPlayer(null);

            if (mainCam != null)
            {
                Transform existingQuad = mainCam.transform.Find("VideoBackgroundQuad");
                if (existingQuad != null && existingQuad.gameObject != null)
                {
                    VideoPlayer oldVp = existingQuad.GetComponent<VideoPlayer>();
                    if (oldVp != null)
                    {
                        oldVp.Stop();
                        oldVp.targetMaterialRenderer = null;
                    }
                    existingQuad.SetParent(null, false);
                    UnityEngine.Object.Destroy(existingQuad.gameObject);
                    destroyed = true;
                }
            }
            return destroyed;
        }

        internal static void ApplyCinemaAudioSetting(bool enabled)
        {
            try
            {
                VideoPlayer vp = GetActiveVideoPlayer();
                if (vp != null)
                {
                    vp.SetDirectAudioMute(0, !(ModConfig.EnableCinemaAudio && enabled));
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[HwaBattleMediaController.Video] BGA 음소거 전환 예외(무시): {ex.Message}");
            }
        }

        private static VideoPlayer GetActiveVideoPlayer()
        {
            if (activeVideoPlayer != null) return activeVideoPlayer;
            Camera mainCam = Camera.main;
            return mainCam != null ? mainCam.GetComponentInChildren<VideoPlayer>() : null;
        }

        private static Material GetOrCreateSharedVideoMaterial()
        {
            if (sharedVideoMaterial != null)
            {
                return sharedVideoMaterial;
            }

            Shader shader = Shader.Find("Unlit/Texture")
                         ?? Shader.Find("Sprites/Default")
                         ?? Shader.Find("UI/Default");
            if (shader == null)
            {
                return null;
            }

            sharedVideoMaterial = new Material(shader)
            {
                name = "HwaSharedVideoMaterial",
                mainTexture = Texture2D.blackTexture,
                hideFlags = HideFlags.DontUnloadUnusedAsset
            };
            ModLogger.Verbose($"[HwaBattleMediaController.Video] '{shader.name}' 셰이더 기반 공유 비디오 머티리얼을 생성했습니다.");
            return sharedVideoMaterial;
        }

        /// <summary>
        /// Play() 호출 후 첫 비디오 프레임이 실제로 디코딩되면 숨겨 두었던 BGA 쿼드 렌더러를 켭니다.
        /// 이미 켜졌으면 bool 검사만으로 즉시 빠져나가 매 프레임 IL2CPP 비용을 만들지 않습니다.
        /// </summary>
        internal static void RevealVideoQuadIfReady(VideoPlayer vp)
        {
            if (videoQuadRevealed || vp == null) return;
            try
            {
                if (!vp.isPrepared || !vp.isPlaying || vp.frame < 0) return;
                Renderer renderer = vp.targetMaterialRenderer;
                if (renderer == null && activeVideoQuad != null)
                {
                    renderer = activeVideoQuad.GetComponent<MeshRenderer>();
                }
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
                videoQuadRevealed = true;
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[HwaBattleMediaController.Video] BGA 쿼드 표시 전환 예외(무시): {ex.Message}");
                videoQuadRevealed = true;
            }
        }

        private static IEnumerator MonitorVideoPlayback(VideoPlayer vp, int generation)
        {
            if (vp == null) yield break;
            yield return new WaitForSeconds(1.0f);
            try
            {
                if (generation != mediaGeneration || vp == null) yield break;
                if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) yield break;

                ModLogger.Verbose(
                    $"[HwaBattleMediaController.Video.Debug] 1초 후 비디오 상태: isPlaying={vp.isPlaying}, isPrepared={vp.isPrepared}, " +
                    $"url={vp.url}, res={vp.width}x{vp.height}, frames={vp.frameCount}, fps={vp.frameRate:0.00}, time={vp.time:0.00}s/{vp.length:0.00}s");
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[HwaBattleMediaController.Video.Debug] 비디오 상태 점검 예외(무시): {ex.Message}");
            }
        }
    }
}
