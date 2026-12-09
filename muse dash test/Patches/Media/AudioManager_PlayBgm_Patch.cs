using HarmonyLib;
using System;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using Il2CppAssets.Scripts.PeroTools.Managers;

namespace muse_dash_test
{
    /// <summary>
    /// 가상 곡(커스텀 곡) 선택 상태에서 곡 선택 화면(PnlStage) 및 준비 화면(PnlPreparation)에 머무는 동안,
    /// 게임 내부 로직(캐릭터 전용 BGM, 공식 데모 BGM 등)이 커스텀 BGM을 임의로 중단하거나
    /// 다른 클립으로 교체하지 못하도록 AudioManager의 BGM 제어 메서드를 방어합니다.
    /// </summary>
    [HarmonyPatch]
    public static class AudioManager_PlayBgm_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        private static IEnumerable<MethodBase> TargetMethods()
        {
            var methods = new List<MethodBase>();
            try
            {
                var type = typeof(AudioManager);
                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (m.Name == "PlayBGM" || m.Name == "StopBGM")
                    {
                        var ps = m.GetParameters();
                        if (ps.Length > 0 && ps[ps.Length - 1].IsDefined(typeof(ParamArrayAttribute), false))
                        {
                            continue;
                        }
                        methods.Add(m);
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[MenuBGM.Patch] TargetMethods 탐색 중 예외: {ex}");
            }
            return methods;
        }

        [HarmonyPrefix]
        public static bool Prefix(MethodBase __originalMethod)
        {
            try
            {
                string selectedUid = CustomPlaySession.Current.LastKnownMusicUid;
                if (!HwaMenuBgmController.ShouldProtectCustomMenuBgm(selectedUid))
                {
                    return true;
                }

                bool inStageSelectionContext = AudioSource_SetClip_Patch.IsStageSelectionContextActive();
                bool isVirtualLoading = !string.IsNullOrEmpty(HwaMenuBgmController.CurrentLoadingUid)
                    && CustomContentIds.IsVirtualSong(HwaMenuBgmController.CurrentLoadingUid);

                if (inStageSelectionContext || isVirtualLoading)
                {
                    if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                    {
                        string methodName = __originalMethod != null ? __originalMethod.Name : "(unknown)";
                        ModLogger.Verbose($"[MenuBGM.Patch] 가상 곡 활성화 중 AudioManager.{methodName} 차단! (selectedUid={selectedUid})");
                    }

                    EnsureCustomBgmPlaying();
                    return false;
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("MenuBGM.AudioManager." + __originalMethod?.Name, $"[MenuBGM.Patch] AudioManager.{__originalMethod?.Name} Prefix 예외", ex);
            }
            return true;
        }

        private static void EnsureCustomBgmPlaying()
        {
            try
            {
                AudioSource src = GameBgmSource.TryGet(out _);
                if (src != null && src.clip != null)
                {
                    AudioClip injected = HwaMenuBgmController.InjectedMenuClip;
                    bool isCustomClip = (injected != null && src.clip == injected)
                        || (!string.IsNullOrEmpty(src.clip.name) && src.clip.name.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase));
                    if (!isCustomClip)
                    {
                        return;
                    }

                    if (src.volume < 0.05f)
                    {
                        src.volume = 1.0f;
                    }
                    if (!src.isPlaying)
                    {
                        src.Play();
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[AudioManager.PlayBgm] Prefix 예외: {ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}
