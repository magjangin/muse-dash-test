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
                ModLogger.ErrorOnce("IsCustomAlbumContext 예외", "IsCustomAlbumContext 예외", ex);
            }

            return false;
        }

        /// <summary>
        /// 게임이 기억하는 선택 곡(<c>DBMusicTag.m_CurSelectedMusicInfo.uid</c>)을 읽습니다. 없으면 null입니다.
        /// <para>"현재 곡"이 필요하면 이걸 직접 부르지 말고 <see cref="CustomPlaySession.LastKnownMusicUid"/>를 쓰세요.
        /// 그쪽이 세션 값을 먼저 보고, 그게 비어 있을 때만 이 조회를 합니다. 예전에는 씬 검색(<c>FindObjectOfType&lt;PnlStage&gt;</c>)
        /// + 리플렉션이었지만 지금은 필드 두 번 읽기라 쌉니다.</para>
        /// <para>실패는 첫 번째만 경고로 남깁니다. <c>LastKnownMusicUid</c>를 부르는 곳이 50곳이 넘어, 게임 업데이트로
        /// 필드 이름이 바뀌면 예전에는 호출마다 스택 전체가 Error로 찍혀 로그가 폭발했습니다.</para>
        /// </summary>
        public static string FindSelectedMusicUidOnStage()
        {
            try
            {
                return FindSelectedMusicUidOnStageCore();
            }
            catch (System.Exception ex)
            {
                if (!selectedMusicUidFailureLogged)
                {
                    selectedMusicUidFailureLogged = true;
                    ModLogger.Warning($"[PnlStage] 선택 곡 UID 조회 실패(이후 같은 실패는 Verbose로만 남깁니다): {ex}");
                }
                else
                {
                    ModLogger.Verbose($"[PnlStage] 선택 곡 UID 조회 실패: {ex.GetType().Name}: {ex.Message}");
                }
            }
            return null;
        }

        private static bool selectedMusicUidFailureLogged;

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
                ModLogger.ErrorOnce("SyncExperimentModeFromStage \uc608\uc678", "SyncExperimentModeFromStage \uc608\uc678", ex);
            }
        }
    }
}
