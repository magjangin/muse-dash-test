using MelonLoader;
using System;
using System.Collections.Generic;
using System.Reflection;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.UI.Panels;
using muse_dash_test;

public static partial class PnlStagePatchHelper
{
    private const int CustomTagUid = muse_dash_test.CustomContentIds.TagIndex;
    private const string CustomMusicUid = muse_dash_test.CustomContentIds.FallbackSourceMusicUid;

    private const BindingFlags InstanceMembers =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    public static string DescribeMusicInfo(MusicInfo musicInfo)
    {
        if (musicInfo == null)
        {
            return "MusicInfo(null)";
        }

        try
        {
            return $"MusicInfo(uid={musicInfo.uid ?? "(null)"}, name={musicInfo.name ?? "(null)"}, author={musicInfo.author ?? "(null)"}, cover={musicInfo.cover ?? "(null)"})";
        }
        catch (Exception ex)
        {
            return $"MusicInfo({musicInfo.GetType().Name}, describe failed: {ex.Message})";
        }
    }



    public static bool ShouldApplyHwayoungwang()
    {
        string uid = CustomPlaySession.Current.LastKnownMusicUid;
        return CustomContentIds.IsVirtualSong(uid);
    }

    public static void ApplyTagTitle(string source, PnlStage stage)
    {
        try
        {
            if (stage == null)
            {
                return;
            }

            // 통합 조건 검사 적용
            if (!ShouldApplyHwayoungwang())
            {
                return;
            }

            if (!IsCustomAlbumContext(CustomTagUid, CustomMusicUid))
            {
                return;
            }

            string uid = CustomPlaySession.Current.LastKnownMusicUid;
            if (string.IsNullOrEmpty(uid))
            {
                return;
            }

            // 실험 모드 태그에서 일반 태그의 공식 곡으로 넘어가는 순간 RefreshDiffUI가 ChangeMusic.Postfix보다 먼저 돌 수 있습니다.
            // 이때 순정 공식 곡의 현지화 제목을 원본 name(중국어/내부명)으로 덮어쓰지 않도록 커스텀 대상 곡에만 적용합니다.
            if (!CustomContentIds.IsVirtualSong(uid) && !HwaResourceManager.IsRegisteredCustomHostUid(uid))
            {
                return;
            }

            var musicInfo = GlobalDataBase.dbMusicTag?.GetMusicInfoFromAll(uid);
            if (musicInfo == null)
            {
                return;
            }

            ApplyTitleTexts(stage, musicInfo);
        }
        catch (Exception ex)
        {
            ModLogger.Error($"{source} 커스텀 태그 접근자 적용 예외: {ex}");
        }
    }

    public static void ForceApplyTagTitle(string source, PnlStage stage)
    {
        try
        {
            if (stage == null)
            {
                return;
            }

            if (!CustomPlaySession.Current.IsExperimentModeActive)
            {
                return;
            }

            string uid = CustomPlaySession.Current.LastKnownMusicUid;
            if (string.IsNullOrEmpty(uid))
            {
                return;
            }

            // 실험 모드 태그에서 일반 태그의 공식 곡으로 넘어가는 순간 RefreshDiffUI가 ChangeMusic.Postfix보다 먼저 돌 수 있습니다.
            // 이때 순정 공식 곡의 현지화 제목을 원본 name(중국어/내부명)으로 덮어쓰지 않도록 커스텀 대상 곡에만 적용합니다.
            if (!CustomContentIds.IsVirtualSong(uid) && !HwaResourceManager.IsRegisteredCustomHostUid(uid))
            {
                return;
            }

            var musicInfo = GlobalDataBase.dbMusicTag?.GetMusicInfoFromAll(uid);
            if (musicInfo == null)
            {
                return;
            }

            ApplyTitleTexts(stage, musicInfo);
        }
        catch (Exception ex)
        {
            ModLogger.Error($"{source} 강제 커스텀 태그 접근자 적용 예외: {ex}");
        }
    }

    public static bool ApplyTagTitleForMusicInfo(string source, PnlStage stage, MusicInfo musicInfo)
    {
        try
        {
            if (stage == null || musicInfo == null)
            {
                return false;
            }

            if (!CustomContentIds.IsVirtualSong(musicInfo.uid))
            {
                return false;
            }

            ApplyTitleTexts(stage, musicInfo);

            var musicText = stage.musicNameTitle;
            var artistText = stage.artistNameTitle;
            ModLogger.Verbose($"{source}: musicInfo.uid={musicInfo.uid} direct apply => musicText={CleanLogText(musicText != null ? musicText.text : null)}, artistText={CleanLogText(artistText != null ? artistText.text : null)}");
            return true;
        }
        catch (Exception ex)
        {
            ModLogger.Error($"{source} musicInfo 직접 커스텀 태그 적용 예외: {ex}");
            return false;
        }
    }

    private static void ApplyTitleTexts(PnlStage stage, MusicInfo musicInfo)
    {
        var musicText = stage.musicNameTitle;
        var artistText = stage.artistNameTitle;

        if (musicText != null)
        {
            musicText.text = musicInfo.name;
        }

        if (artistText != null)
        {
            artistText.text = musicInfo.author;
        }
    }

}
