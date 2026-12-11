using HarmonyLib;
using System;
using System.Runtime.CompilerServices;
using UnityEngine.UI;

namespace muse_dash_test
{
    internal static class SetSelectedMusicNameTxtPatchHelper
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Apply(Il2Cpp.SetSelectedMusicNameTxt instance, string source)
        {
            try
            {
                if (instance == null) return;

                // 현재 곡은 LastKnownMusicUid 한 곳에서 해석합니다(세션 선택 → PnlStage → 마지막 클릭).
                // 마지막 클릭은 셀을 누를 때만 갱신되는 stale 값이라 맨 뒤에 둡니다. 예전 로직은
                // 앞의 값이 순정곡이면 이 stale 값으로 되돌아가, 커스텀곡을 본 직후 순정곡 준비화면에
                // 직전 커스텀 제목이 잔상으로 남는 버그가 있었습니다. 순정곡이면 아래에서 바로 끝납니다.
                string uid = CustomPlaySession.Current.LastKnownMusicUid;

                if (!CustomContentIds.IsVirtualSong(uid)) return;
                if (!HwaResourceManager.TryGetHwaPrimarySong(
                        uid,
                        out string title,
                        out string artist,
                        out _, out _, out _, out _, out _, out _))
                {
                    return;
                }

                string value = null;
                if (instance.isMusicName && !string.IsNullOrWhiteSpace(title))
                {
                    value = title;
                }
                else if (instance.isMusicAuthor && !string.IsNullOrWhiteSpace(artist))
                {
                    value = artist;
                }

                if (string.IsNullOrWhiteSpace(value)) return;

                int writes = 0;
                if (instance.txt != null)
                {
                    instance.txt.text = value;
                    writes++;
                }

                // 긴 제목 컨트롤러는 simple/backup 텍스트를 별도로 보유합니다.
                // 해당 컨트롤러가 활성화되는 화면에서도 같은 값으로 맞춥니다.
                if (instance.m_LongCtrl != null && instance.m_LongCtrl.gameObject != null)
                {
                    var texts = instance.m_LongCtrl.gameObject.GetComponentsInChildren<Text>(true);
                    if (texts != null)
                    {
                        foreach (var text in texts)
                        {
                            if (text == null || text.text == value) continue;
                            text.text = value;
                            writes++;
                        }
                    }
                }

                ModLogger.Verbose($"[SetSelectedMusicNameTxt.{source}] uid={uid}, value={value}, writes={writes}");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce($"SetSelectedMusicNameTxt.{source}", $"[SetSelectedMusicNameTxt.{source}] 커스텀 곡 정보 적용 예외", ex);
            }
        }
    }

    // 이 컴포넌트는 선택 곡 한 곡의 이름만 그립니다. 그리는 동안 도는 인덱스 기반 현지화 조회는
    // 선택 곡 자신을 위한 것이므로 스코프를 열어 둡니다(실측: Awake/OnEnable 사이에 index=4 조회 1건).
    [HarmonyPatch(typeof(Il2Cpp.SetSelectedMusicNameTxt), nameof(Il2Cpp.SetSelectedMusicNameTxt.Awake), new Type[0])]
    internal static class SetSelectedMusicNameTxt_Awake_Patch
    {
        private static bool Prepare() => ModConfig.EnableCustomTag;

        private static void Prefix(out bool __state)
        {
            __state = false;
            try { __state = SelectedSongLocalizationScope.Enter(); }
            catch (Exception ex) { ModLogger.Verbose($"[SetSelectedMusicNameTxt.Awake] Prefix 예외: {ex.Message}"); }
        }

        private static void Postfix(Il2Cpp.SetSelectedMusicNameTxt __instance)
        {
            try { SetSelectedMusicNameTxtPatchHelper.Apply(__instance, "Awake"); }
            catch (Exception ex) { ModLogger.Verbose($"[SetSelectedMusicNameTxt.Awake] Postfix 예외: {ex.Message}"); }
        }

        private static void Finalizer(bool __state)
        {
            if (!__state) return;
            try { SelectedSongLocalizationScope.Exit(); }
            catch (Exception ex) { ModLogger.Verbose($"[SetSelectedMusicNameTxt.Awake] Finalizer 예외: {ex.Message}"); }
        }
    }

    [HarmonyPatch(typeof(Il2Cpp.SetSelectedMusicNameTxt), nameof(Il2Cpp.SetSelectedMusicNameTxt.OnEnable), new Type[0])]
    internal static class SetSelectedMusicNameTxt_OnEnable_Patch
    {
        private static bool Prepare() => ModConfig.EnableCustomTag;

        private static void Prefix(out bool __state)
        {
            __state = false;
            try { __state = SelectedSongLocalizationScope.Enter(); }
            catch (Exception ex) { ModLogger.Verbose($"[SetSelectedMusicNameTxt.OnEnable] Prefix 예외: {ex.Message}"); }
        }

        private static void Postfix(Il2Cpp.SetSelectedMusicNameTxt __instance)
        {
            try { SetSelectedMusicNameTxtPatchHelper.Apply(__instance, "OnEnable"); }
            catch (Exception ex) { ModLogger.Verbose($"[SetSelectedMusicNameTxt.OnEnable] Postfix 예외: {ex.Message}"); }
        }

        private static void Finalizer(bool __state)
        {
            if (!__state) return;
            try { SelectedSongLocalizationScope.Exit(); }
            catch (Exception ex) { ModLogger.Verbose($"[SetSelectedMusicNameTxt.OnEnable] Finalizer 예외: {ex.Message}"); }
        }
    }
}
