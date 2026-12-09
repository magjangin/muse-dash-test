using HarmonyLib;
using Il2CppAssets.Scripts.UI.Panels.PnlMusicTag;
using System;

namespace muse_dash_test
{
    internal static class PnlMusicTagPatchLogger
    {
        public static void ApplyCustomCellTitle(PnlMusicTag panel)
        {
            try
            {
                if (panel == null)
                {
                    return;
                }

                var viewItems = panel.viewItems;
                if (viewItems == null)
                {
                    return;
                }

                for (int i = 0; i < viewItems.Count; i++)
                {
                    var item = viewItems[i];
                    if (item == null)
                    {
                        continue;
                    }

                    var cell = item.m_Cell;
                    if (cell == null)
                    {
                        continue;
                    }

                    var musicInfo = cell.musicInfo;
                    if (musicInfo == null)
                    {
                        continue;
                    }

                    if (!CustomContentIds.IsVirtualSong(musicInfo.uid))
                    {
                        continue;
                    }

                    string title = musicInfo.name;
                    string author = musicInfo.author;
                    if (HwaResourceManager.TryGetHwaPrimarySong(musicInfo.uid,
                        out string manifestTitle, out string manifestArtist, out _, out _, out _, out _, out _, out _))
                    {
                        if (!string.IsNullOrWhiteSpace(manifestTitle)) title = manifestTitle;
                        if (!string.IsNullOrWhiteSpace(manifestArtist)) author = manifestArtist;
                    }

                    MusicButtonCell_UiRefresh_Patch.ApplyTitleToCell(cell, title, author);
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[PnlMusicTag] 커스텀 셀 제목 적용 예외", "[PnlMusicTag] 커스텀 셀 제목 적용 예외", ex);
            }
        }
    }

    [HarmonyPatch(typeof(PnlMusicTag), nameof(PnlMusicTag.RefreshScrollViewItem), new Type[0])]
    internal static class PnlMusicTag_RefreshScrollViewItem_Patch
    {
        private static bool Prepare() => ModConfig.EnableCustomTag;

        private static void Postfix(PnlMusicTag __instance)
        {
            try
            {
                PnlMusicTagPatchLogger.ApplyCustomCellTitle(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlMusicTag.RefreshScrollViewItem Postfix 예외", "PnlMusicTag.RefreshScrollViewItem Postfix 예외", ex);
            }
        }
    }
}
