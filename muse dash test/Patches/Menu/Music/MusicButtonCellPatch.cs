using HarmonyLib;
using Il2CppAssets.Scripts.UI.Panels.PnlMusicTag;
using Il2CppAssets.Scripts.Database;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace muse_dash_test
{
    // MusicButtonCell.OnButtonClicked 후킹
    [HarmonyPatch(typeof(MusicButtonCell), nameof(MusicButtonCell.OnButtonClicked), new Type[0])]
    public class MusicButtonCell_OnButtonClicked_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart || ModConfig.EnableCustomTag;

        public static void Prefix(MusicButtonCell __instance)
        {
            try
            {
                if (__instance != null)
                {
                    var musicInfo = __instance.musicInfo;
                    if (musicInfo == null || string.IsNullOrEmpty(musicInfo.uid)) return;
                    CustomPlaySession.Current.LastClickedMusicUid = musicInfo.uid;
                    CustomPlaySession.Current.RememberMusicSelection(musicInfo.uid);
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("MusicButtonCell.OnButtonClicked.Prefix", "MusicButtonCell.OnButtonClicked Prefix 예외", ex);
            }
        }

        public static void Postfix(MusicButtonCell __instance)
        {
            try
            {
                ModLogger.Verbose($"[Postfix] SelectedMusicUid={CustomPlaySession.Current.SelectedMusicUid}, LastClickedMusicUid={CustomPlaySession.Current.LastClickedMusicUid}");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("MusicButtonCell.OnButtonClicked.Postfix", "MusicButtonCell.OnButtonClicked Postfix 예외", ex);
            }
        }
    }

    // MusicButtonCell.UiRefresh 후킹 (InitMusicCell 내부에서도 UiRefresh를 호출하므로 두 경로를 한 번에 처리)
    [HarmonyPatch(typeof(MusicButtonCell), nameof(MusicButtonCell.UiRefresh), new Type[0])]
    public class MusicButtonCell_UiRefresh_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        public static void Postfix(MusicButtonCell __instance)
        {
            try
            {
                if (__instance == null) return;
                MusicInfo musicInfo = __instance.musicInfo;
                if (musicInfo == null) return;

                // 가상 곡인지 여부 체크
                if (!CustomContentIds.IsVirtualSong(musicInfo.uid)) return;

                // [조사] cover.png 주입 대상 컴포넌트를 찾기 위해 셀의 이미지 후보를 UID당 1회 덤프합니다.
                MusicCellImageDiagnostics.LogCellImagesOnce(__instance, musicInfo.uid);

                // 캐시된 manifest 정보를 먼저 보고, 비어 있는 칸만 게임 값(IL2CPP 문자열 마샬링)으로 채웁니다.
                // 스크롤할 때마다 셀마다 불리는 자리라, 예전처럼 manifest가 덮어쓸 값까지 미리 읽지 않습니다.
                string title = null;
                string author = null;
                if (HwaResourceManager.TryGetHwaPrimarySong(musicInfo.uid,
                    out string manifestTitle, out string manifestArtist, out _, out _, out _, out _, out _, out _))
                {
                    if (!string.IsNullOrWhiteSpace(manifestTitle)) title = manifestTitle;
                    if (!string.IsNullOrWhiteSpace(manifestArtist)) author = manifestArtist;
                }
                if (title == null) title = musicInfo.name;
                if (author == null) author = musicInfo.author;

                ApplyTitleToCell(__instance, title, author);

                // 곡 폴더의 cover.png를 ImgCover에 주입 (있을 때만)
                ApplyCustomCover(__instance, musicInfo.uid);
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("MusicButtonCell.UiRefresh Postfix 예외", "MusicButtonCell.UiRefresh Postfix 예외", ex);
            }
        }

        internal static void ApplyTitleToCell(MusicButtonCell cell, string title, string author = null)
        {
            if (cell == null) return;

            var longCtrl = cell.m_LongTxtCtrl;
            if (longCtrl != null)
            {
                SetTextIfDifferent(longCtrl.m_TxtSimpleName, title);
                SetTextIfDifferent(longCtrl.m_TxtBackupName, title);
                SetTextIfDifferent(longCtrl.m_MidSimpleName, title);
                return;
            }

            var go = cell.gameObject;
            if (go == null) return;

            var texts = go.GetComponentsInChildren<Text>(true);
            if (texts == null) return;
            for (int i = 0; i < texts.Length; i++)
            {
                var text = texts[i];
                if (text == null || text.gameObject == null) continue;

                string objectName = text.gameObject.name;
                bool isTitle = objectName.IndexOf("SongTitle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               objectName.IndexOf("TxtTitle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               objectName.IndexOf("Name", StringComparison.OrdinalIgnoreCase) >= 0;

                if (isTitle)
                {
                    SetTextIfDifferent(text, title);
                }
                else if (author != null)
                {
                    bool isAuthor = objectName.IndexOf("Artist", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    objectName.IndexOf("TxtAuthor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    objectName.IndexOf("Author", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isAuthor)
                    {
                        SetTextIfDifferent(text, author);
                    }
                }
            }
        }

        private static void SetTextIfDifferent(Text text, string value)
        {
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }

        // 곡 셀의 ImgCover(m_Img) 컴포넌트를 커스텀 커버 스프라이트로 교체합니다.
        private static void ApplyCustomCover(MusicButtonCell cell, string uid)
        {
            if (!CoverImageManager.TryGetCoverSprite(uid, out var coverSprite) || coverSprite == null)
            {
                return;
            }

            Image directImg = cell.m_Img;
            if (directImg != null)
            {
                if (directImg.sprite != coverSprite)
                {
                    directImg.sprite = coverSprite;
                    ModLogger.Verbose($"[Cover] 곡 셀 m_Img 스프라이트를 커스텀 커버로 교체 uid='{uid}'");
                }
                return;
            }

            var cellGo = cell.gameObject;
            if (cellGo == null) return;

            var images = cellGo.GetComponentsInChildren<Image>(true);
            if (images == null) return;
            foreach (var img in images)
            {
                if (img == null || img.gameObject == null) continue;
                if (img.gameObject.name != "ImgCover") continue;

                if (img.sprite != coverSprite)
                {
                    img.sprite = coverSprite;
                    ModLogger.Verbose($"[Cover] 곡 셀 ImgCover 스프라이트를 커스텀 커버로 교체 uid='{uid}'");
                }
                return;
            }

            ModLogger.WarningOnce($"Cover.ImgCoverMissing.{uid}", $"[Cover] ImgCover 컴포넌트를 찾지 못했습니다 uid='{uid}'");
        }
    }
}
