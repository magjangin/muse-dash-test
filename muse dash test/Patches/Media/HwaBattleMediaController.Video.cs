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

                renderer.sortingLayerName = "Background";
                renderer.sortingOrder = -17;

                VideoPlayer videoPlayer = quad.AddComponent<VideoPlayer>();
                videoPlayer.renderMode = VideoRenderMode.MaterialOverride;
                videoPlayer.targetMaterialRenderer = renderer;
                videoPlayer.targetMaterialProperty = "_MainTex";
                // 영상 속 오디오는 그대로 내보냅니다(사용자 결정 2026-11-21: 영상 소리를 들으며 싱크를 판단·지시함).
                // mp4에 곡 오디오 트랙이 있으면(il vento d'oro: AAC 301.5초) BGM과 같은 곡이 겹쳐 나오므로,
                // 영상을 BGM에 붙이는 보정(HwaSyncManager.CorrectVideoDrift)이 곧 두 소리의 어긋남을 줄이는 일입니다.
                videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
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
                ModLogger.Verbose($"[HwaBattleMediaController.Video] BGA 비디오 세부 설정: path={mp4Path}, 음악 시작 때 BGM 위치에서 재생, 영상 오디오 켬");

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
                hideFlags = HideFlags.DontUnloadUnusedAsset
            };
            ModLogger.Verbose($"[HwaBattleMediaController.Video] '{shader.name}' 셰이더 기반 공유 비디오 머티리얼을 생성했습니다.");
            return sharedVideoMaterial;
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
