using System;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.UI.Panels;

namespace muse_dash_test
{
    public static partial class PnlStagePatchHelper
    {
        private const int CustomTagUid = muse_dash_test.CustomContentIds.TagIndex;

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

                string uid = CustomPlaySession.Current.LastKnownMusicUid;
                if (!CustomContentIds.IsVirtualSong(uid))
                {
                    return;
                }

                if (!IsCustomAlbumContext(CustomTagUid, uid))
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
                if (!CustomContentIds.IsVirtualSong(uid))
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
}
