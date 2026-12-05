using System;
using System.Runtime.CompilerServices;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.UI.Panels;
using UnityEngine;
using UnityEngine.UI;

namespace muse_dash_test
{
    public static partial class PnlStagePatchHelper
    {
        private static string CleanLogText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "(null)" : value.Trim();
        }

        public static bool IsCustomAlbumContext(int tagUid, string musicUid)
        {
            try
            {
                var db = Il2CppAssets.Scripts.Database.GlobalDataBase.dbMusicTag;
                if (db == null || db.stageShowMusicList == null)
                {
                    return false;
                }

                var tag = db.GetAlbumTagInfo(tagUid);
                if (tag?.albumsInfos == null || tag.albumsInfos.Count == 0)
                {
                    return false;
                }

                bool hasExpectedAlbum = false;
                for (int i = 0; i < tag.albumsInfos.Count; i++)
                {
                    var album = tag.albumsInfos[i];
                    if (album != null && album.uid == CustomContentIds.AlbumUid && album.title == "실험 앨범")
                    {
                        hasExpectedAlbum = true;
                        break;
                    }
                }

                if (!hasExpectedAlbum)
                {
                    return false;
                }

                for (int i = 0; i < db.stageShowMusicList.Count; i++)
                {
                    if (db.stageShowMusicList[i] == musicUid)
                    {
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"IsCustomAlbumContext 예외: {ex}");
            }

            return false;
        }

        /// <summary>
        /// 활성 곡 선택 화면(PnlStage)이 들고 있는 곡의 UID를 직접 읽습니다. 없으면 null입니다.
        /// <para>"현재 곡"이 필요하면 이걸 직접 부르지 말고 <see cref="CustomPlaySession.LastKnownMusicUid"/>를 쓰세요.
        /// 그쪽이 세션 값을 먼저 보고, 그게 비어 있을 때만 이 탐색(씬 검색 + 리플렉션)을 합니다.</para>
        /// </summary>
        public static string FindSelectedMusicUidOnStage()
        {
            try
            {
                return FindSelectedMusicUidOnStageCore();
            }
            catch (System.Exception ex)
            {
                ModLogger.Error($"FindSelectedMusicUidOnStage 예외: {ex}");
            }
            return null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string FindSelectedMusicUidOnStageCore()
        {
            string uid = GlobalDataBase.dbMusicTag?.m_CurSelectedMusicInfo?.uid;
            return string.IsNullOrEmpty(uid) ? null : uid;
        }

        private static readonly string[] NormalizedExperimentModeTitles = { "\uc2e4\ud5d8\ubaa8\ub4dc", "experimentmod", "\u5b9e\u9a8c\u6a21\u5f0f", "\u5be6\u9a57\u6a21\u5f0f", "\u5b9f\u9a13\u30e2\u30fc\u30c9" };

        /// <summary>
        /// 현재 선택된 태그 인덱스(<c>m_CurSelectedTagIndex == 1999</c>)를 우선 확인하고,
        /// 읽지 못하는 경우에만 제목 문자열(<paramref name="fallbackTitle"/>)로 실험 모드 활성 여부를 판정합니다.
        /// </summary>
        public static bool ResolveExperimentModeActive(string fallbackTitle)
        {
            if (TryReadIsCustomTagSelectedSafe(out bool selected))
            {
                return selected;
            }

            return IsExperimentModeTitle(fallbackTitle);
        }

        private static bool TryReadIsCustomTagSelectedSafe(out bool isCustomTag)
        {
            try
            {
                return TryReadIsCustomTagSelected(out isCustomTag);
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[PnlStage.ExperimentMode] 태그 인덱스 조회 폴백: {ex.GetType().Name}");
                isCustomTag = false;
                return false;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool TryReadIsCustomTagSelected(out bool isCustomTag)
        {
            var db = GlobalDataBase.dbMusicTag;
            if (db == null)
            {
                isCustomTag = false;
                return false;
            }
            isCustomTag = db.m_CurSelectedTagIndex == CustomContentIds.TagIndex;
            return true;
        }

        public static bool IsExperimentModeTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return false;
            }

            // ALL 태그 스크롤 시 지나는 수많은 앨범 헤더마다 StringBuilder/문자열 할당이 일어나지 않도록 공백 무시 비교로 판정합니다.
            for (int i = 0; i < NormalizedExperimentModeTitles.Length; i++)
            {
                if (EqualsIgnoringWhitespaceOrdinalIgnoreCase(title, NormalizedExperimentModeTitles[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool EqualsIgnoringWhitespaceOrdinalIgnoreCase(string input, string normalizedLowerTarget)
        {
            int tIdx = 0;
            int tLen = normalizedLowerTarget.Length;

            for (int i = 0; i < input.Length; i++)
            {
                char ch = input[i];
                if (char.IsWhiteSpace(ch)) continue;
                if (tIdx >= tLen) return false;
                if (char.ToLowerInvariant(ch) != normalizedLowerTarget[tIdx]) return false;
                tIdx++;
            }

            return tIdx == tLen;
        }

        public static void SyncExperimentModeFromStage(PnlStage stage)
        {
            try
            {
                if (stage == null) return;

                bool logVerbose = ModLogger.IsLevelEnabled(ModLogLevel.Verbose);
                bool isExp;
                string text = string.Empty;
                if (TryReadIsCustomTagSelectedSafe(out bool byTagIndex) && !logVerbose)
                {
                    isExp = byTagIndex;
                }
                else
                {
                    var titleText = stage.titleOwn;
                    text = titleText != null ? (titleText.text ?? string.Empty) : string.Empty;
                    isExp = ResolveExperimentModeActive(text);
                }

                bool previous = CustomPlaySession.Current.IsExperimentModeActive;
                if (isExp != previous)
                {
                    CustomPlaySession.Current.IsExperimentModeActive = isExp;
                }

                if (logVerbose)
                {
                    ModLogger.Verbose($"[PnlStage.ExperimentMode] title='{text}', detected={isExp}, previous={previous}, current={CustomPlaySession.Current.IsExperimentModeActive}");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"SyncExperimentModeFromStage \uc608\uc678: {ex}");
            }
        }
    }
}
