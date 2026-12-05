using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Database;
using System;
using System.Runtime.CompilerServices;

namespace muse_dash_test
{
    /// <summary>
    /// MusicTagManager 패치를 통해 커스텀 태그 주입 흐름을 안전하게 가로챕니다.
    /// </summary>
    internal partial class CustomTagPatches
    {
        /// <summary>
        /// 런타임에 게임 데이터베이스에 우리의 "실험 모드" 커스텀 태그 카테고리를 동적으로 주입합니다.
        /// </summary>
        [HarmonyPatch(typeof(MusicTagManager), nameof(MusicTagManager.InitAlbumTagInfo), new System.Type[0])]
        internal class MusicTagManager_InitAlbumTagInfo_Patch
        {
            private static bool Prepare() => ModConfig.EnableCustomTag;

            private static void Postfix(MusicTagManager __instance)
            {
                try
                {
                    // 가상 곡 주입 및 가상 앨범/태그 생성 비즈니스 로직을 모듈러 레지스트리로 이송하여 단 1줄로 초슬림 처리합니다.
                    CustomTagRegistry.RegisterAll(__instance);
                }
                catch (Exception ex)
                {
                    ModLogger.Error($"[CustomTagPatches] RegisterAll 예외: {ex}");
                }
            }
        }
    }

    /// <summary>
    /// 커스텀 태그(1999)일 때 게임 내부의 RefreshStageDisplayMusics에서 발생하는 NullReferenceException을 우회합니다.
    /// -1(지금 태그)은 지금 태그가 커스텀일 때만 막습니다(판정은 <see cref="TagRefreshRules"/>).
    /// </summary>
    // 의도적으로 Prepare() 없음: CustomTag 비활성 상태에서도 세이브에 남은 1999 태그 인덱스를 0으로 정리하는 안전망 역할을 수행한다.
    [HarmonyPatch(typeof(MusicTagManager), nameof(MusicTagManager.RefreshStageDisplayMusics), new Type[] { typeof(int) })]
    public class MusicTagManager_RefreshStageDisplayMusics_Patch
    {
        private static bool loggedError;

        public static bool Prefix(MusicTagManager __instance, ref int tagIndex)
        {
            try
            {
                ModLogger.Verbose($"[RefreshStageDisplayMusics Patch] Prefix called: tagIndex={tagIndex}");
                // -1(= 지금 태그)은 지금 태그가 커스텀일 때만 막습니다. 통째로 막으면 곡 선택 목록이 0곡으로 남습니다(TagRefreshRules).
                int? currentTag = null;
                if (tagIndex == TagRefreshRules.CurrentTag)
                {
                    currentTag = TryGetCurrentTagIndex(__instance);
                }
                if (TagRefreshRules.ShouldSkipOriginal(tagIndex, currentTag))
                {
                    // EnableCustomTag가 꺼져 있으면 1999 태그 자체가 등록되지 않으므로 0(ALL)으로 정리하고 원본 갱신을 실행합니다.
                    if (!ModConfig.EnableCustomTag)
                    {
                        ModLogger.Verbose($"[RefreshStageDisplayMusics Patch] CustomTag 비활성 상태라 태그 {tagIndex}를 0(ALL)으로 정리해 갱신합니다.");
                        tagIndex = 0;
                        TryResetCurrentTagIndex(__instance);
                        return true;
                    }

                    ModLogger.Verbose($"[RefreshStageDisplayMusics Patch] Bypassing: tagIndex={tagIndex}");
                    return false; // 원래 메서드 실행 차단
                }
                return true;
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModLogger.Warning($"[RefreshStageDisplayMusics Patch] 예외 (원본으로 복귀): {ex.Message}");
                }
                return true;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int? TryGetCurrentTagIndex(MusicTagManager instance)
        {
            var db = instance?.m_DbMusicTag;
            return db != null ? db.m_CurSelectedTagIndex : (int?)null;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryResetCurrentTagIndex(MusicTagManager instance)
        {
            var db = instance?.m_DbMusicTag;
            if (db != null && db.m_CurSelectedTagIndex == CustomContentIds.TagIndex)
            {
                db.m_CurSelectedTagIndex = 0;
            }
        }
    }
}
