using HarmonyLib;
using System;
using UnityEngine;

namespace muse_dash_test
{
    [HarmonyPatch(typeof(AudioSource), nameof(AudioSource.clip), MethodType.Setter)]
    public class AudioSource_SetClip_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag || ModConfig.EnableBattleMedia;

        private static Il2CppAssets.Scripts.UI.Panels.PnlStage cachedPnlStage;
        private static Il2Cpp.PnlPreparation cachedPnlPreparation;
        private static Il2CppAssets.Scripts.UI.Panels.PnlMenu cachedPnlMenu;
        private static bool isMenuPanelActive = false;
        private static bool lastScanResult = false;
        private static int lastScanFrame = -1;

        /// <summary>패널 씬 스캔(<c>FindObjectOfType</c>) 사이에 둘 최소 프레임 수.</summary>
        private const int ScanIntervalFrames = 30;

        // 게임 BGM 소스의 네이티브 포인터. 프레임당 한 번만 다시 얻습니다(IsGameBgmSource 참고).
        private static IntPtr gameBgmPointer = IntPtr.Zero;
        private static int gameBgmPointerFrame = -1;
        private static int lastBgmScanFrame = -1;

        /// <summary>
        /// 이 소스가 게임이 원곡을 트는 BGM 소스인지 확인합니다.
        ///
        /// <para>게임이 들고 있는 참조(<see cref="GameBgmSource"/>)와 포인터를 비교합니다. 이 세터는 모든
        /// <c>AudioSource</c>가 공유하므로, 예전처럼 호출마다 <c>gameObject.name == "BGM"</c>을 보면 Prefix·Postfix에서
        /// 한 번씩 이름 문자열이 마샬링됩니다. 이름으로 고르는 방식은 게임이 비슷한 이름의 오브젝트를 추가하면
        /// 엉뚱한 쪽이 걸리는 문제도 있습니다(CHECKLIST "이름 부분 일치로 고르지 않았는가").
        /// 클립을 주입하는 쪽(<c>FindMenuAudioSource</c>)이 같은 참조를 먼저 쓰므로 기준도 일치합니다.</para>
        ///
        /// <para>참조를 못 얻을 때만(초기화 전, 게임 업데이트로 멤버가 사라진 경우) 종전의 이름 비교로 돌아갑니다.</para>
        /// </summary>
        private static bool IsGameBgmSource(AudioSource source)
        {
            if (source == null) return false;

            int frame = Time.frameCount;
            if (frame != gameBgmPointerFrame)
            {
                gameBgmPointerFrame = frame;
                AudioSource gameBgm = GameBgmSource.TryGet(out _);
                if (gameBgm == null && (lastBgmScanFrame < 0 || frame - lastBgmScanFrame >= ScanIntervalFrames))
                {
                    lastBgmScanFrame = frame;
                    gameBgm = GameBgmSource.FindNamedBgmObject();
                }
                gameBgmPointer = gameBgm != null ? gameBgm.Pointer : IntPtr.Zero;
            }

            if (gameBgmPointer != IntPtr.Zero)
            {
                return source.Pointer == gameBgmPointer;
            }

            return source.gameObject != null && source.gameObject.name == "BGM";
        }

        public static bool Prefix(AudioSource __instance, ref AudioClip value)
        {
            try
            {
                if (HwaMenuBgmController.IsStoppingMenuBgm) return true;
                if (IsGameBgmSource(__instance))
                {
                    string selectedUid = CustomPlaySession.Current.LastKnownMusicUid;
                    bool isCustomMenuActive = HwaMenuBgmController.IsCustomMenuBgmActive;
                    bool isVirtualLoading = !string.IsNullOrEmpty(HwaMenuBgmController.CurrentLoadingUid)
                        && CustomContentIds.IsVirtualSong(HwaMenuBgmController.CurrentLoadingUid);
                    bool shouldProtect = HwaMenuBgmController.ShouldProtectCustomMenuBgm(selectedUid);
                    bool needContextScan = isCustomMenuActive || shouldProtect || ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

                    // MD는 단일 씬(UISystem_PC) 구조라 씬 이름으로는 "곡 선택/준비 화면을 벗어났는지"를 구분할 수 없다.
                    // 대신 곡 선택(PnlStage)/준비(PnlPreparation) 패널이 실제로 활성 상태인지를 필요 시점에만 확인한다.
                    bool inStageSelectionContext = needContextScan && IsStageSelectionContextActive();
                    if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                    {
                        string clipNameForLog = value != null ? value.name : "(null)";
                        ModLogger.Verbose($"[MenuBGM.Patch.Debug] set_clip 호출: selectedUid={selectedUid ?? "(null)"}, requestedClip={clipNameForLog}, inStageSelectionContext={inStageSelectionContext}");
                    }

                    if (needContextScan && !inStageSelectionContext)
                    {
                        // 곡 선택/준비 화면을 벗어나면 활성 상태인 커스텀 메뉴 BGM 재생만 정지하고 모니터링을 종료하여 게임이 자기 BGM을 회복하도록 합니다.
                        // 단, 가상 곡 로딩이 방금 시작된 도중(CurrentLoadingUid 활성)에는 패널 활성화 전환 지연일 수 있으므로 취소하지 않습니다.
                        if (isCustomMenuActive && string.IsNullOrEmpty(HwaMenuBgmController.CurrentLoadingUid))
                        {
                            ModLogger.Verbose($"[MenuBGM.Patch] 곡 선택 화면을 벗어남을 감지, 커스텀 BGM 정지 및 모니터링 종료: selectedUid={selectedUid ?? "(null)"}");
                            HwaMenuBgmController.StopCustomMenuBgm("곡 선택/준비 화면 이탈 감지");
                            HwaMenuBgmController.StopMenuMonitoring("곡 선택/준비 화면 이탈 감지");
                        }
                    }

                    // 클립 대입 차단은 곡 선택/준비 화면 안이거나 가상 곡 로딩 중이고 실제 대체 커스텀 BGM이 있을 때만 적용합니다.
                    if ((inStageSelectionContext || isVirtualLoading) && shouldProtect)
                    {
                        bool isCustomClip = IsCustomOggClip(value);
                        if (!isCustomClip)
                        {
                            // [중요] 비커스텀 클립 대입 시 __instance.Stop()을 절대 호출하면 안 됩니다!
                            // __instance는 현재 커스텀 BGM이 돌고 있는 AudioSource이므로, Stop()을 부르면
                            // 재생 중이던 커스텀 BGM이 꺼져버립니다. 클립 대입만 차단(return false)하고
                            // 현재 커스텀 클립이 계속 재생되도록 보장합니다.
                            if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                            {
                                string clipNameForLog = value != null ? value.name : "(null)";
                                ModLogger.Verbose($"[MenuBGM.Patch] 가상 곡 활성화 중 허용되지 않은 클립 대입 차단! (selectedUid={selectedUid}, 요청 클립: {clipNameForLog})");
                            }
                            if (__instance != null && __instance.clip != null && !__instance.isPlaying && IsCustomOggClip(__instance.clip))
                            {
                                __instance.Play();
                            }
                            return false;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("MenuBGM.set_clip", "[MenuBGM.Patch] set_clip 패치 에러", ex);
            }
            return true;
        }

        public static void Postfix(AudioSource __instance)
        {
            if (!HwaBattleMediaController.HasRetiredClips && !HwaMenuBgmController.HasRetiredClips) return;
            try
            {
                if (IsGameBgmSource(__instance))
                {
                    HwaBattleMediaController.DestroyUnreferencedRetiredClips("BGM.set_clip Postfix");
                    HwaMenuBgmController.DestroyUnreferencedRetiredClips("BGM.set_clip Postfix");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[MenuBGM.Patch] set_clip Postfix 무시된 예외: {ex.Message}");
            }
        }

        private static bool IsCustomOggClip(AudioClip clip)
        {
            if (clip == null)
            {
                return false;
            }

            AudioClip injectedMenu = HwaMenuBgmController.InjectedMenuClip;
            if (injectedMenu != null && clip.Pointer == injectedMenu.Pointer) return true;
            AudioClip injectedBattle = HwaBattleMediaController.ActiveAudioClip;
            if (injectedBattle != null && clip.Pointer == injectedBattle.Pointer) return true;

            string clipName = clip.name;
            return !string.IsNullOrEmpty(clipName) && clipName.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase);
        }

        public static void ResetCache()
        {
            cachedPnlStage = null;
            cachedPnlPreparation = null;
            cachedPnlMenu = null;
            isMenuPanelActive = false;
            lastScanResult = false;
            lastScanFrame = -1;
            gameBgmPointer = IntPtr.Zero;
            gameBgmPointerFrame = -1;
            lastBgmScanFrame = -1;
        }

        internal static void RegisterMenuPanel(Il2CppAssets.Scripts.UI.Panels.PnlMenu panel)
        {
            if (panel != null)
            {
                cachedPnlMenu = panel;
            }
            isMenuPanelActive = true;
        }

        internal static void RegisterStagePanel(Il2CppAssets.Scripts.UI.Panels.PnlStage panel)
        {
            if (panel != null)
            {
                cachedPnlStage = panel;
            }
            isMenuPanelActive = false;
        }

        internal static void RegisterPreparationPanel(Il2Cpp.PnlPreparation panel)
        {
            if (panel != null)
            {
                cachedPnlPreparation = panel;
            }
            isMenuPanelActive = false;
        }

        private static bool IsAlive<T>(T comp) where T : UnityEngine.Component
        {
            if (comp == null) return false;
            try
            {
                if (comp.Pointer == IntPtr.Zero) return false;
                var go = comp.gameObject;
                return go != null && go.Pointer != IntPtr.Zero;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsAliveAndActive<T>(T comp) where T : UnityEngine.Component
        {
            if (!IsAlive(comp)) return false;
            try
            {
                return comp.gameObject.activeInHierarchy;
            }
            catch
            {
                return false;
            }
        }

        private static T FindSceneComponent<T>() where T : UnityEngine.Component
        {
            try
            {
                T comp = UnityEngine.Object.FindObjectOfType<T>();
                if (comp != null) return comp;

                // 비활성 상태인 오브젝트도 검색 (PnlPreparation 등이 비활성화 상태로 씬에 상주할 때)
                var all = Resources.FindObjectsOfTypeAll<T>();
                if (all != null)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        var candidate = all[i];
                        if (candidate != null && candidate.gameObject != null && candidate.gameObject.scene.isLoaded)
                        {
                            return candidate;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[AudioSource.SetClip] FindSceneComponent<{typeof(T).Name}> 예외: {ex.GetType().Name}: {ex.Message}");
            }
            return null;
        }

        /// <summary>
        /// 곡 선택(PnlStage) 또는 곡 준비(PnlPreparation) 패널이 현재 실제로 활성 상태인지 확인합니다.
        /// MD가 단일 씬 안에서 패널만 켜고 끄는 구조이므로, 이게 "곡 선택 컨텍스트에 있는지"의 유일하게 신뢰 가능한 신호입니다.
        /// </summary>
        internal static bool IsStageSelectionContextActive()
        {
            try
            {
                // 씬 언로드로 파괴된 이전 C# 래퍼 참조는 null로 정리
                if (cachedPnlStage != null && !IsAlive(cachedPnlStage))
                {
                    cachedPnlStage = null;
                }
                if (cachedPnlPreparation != null && !IsAlive(cachedPnlPreparation))
                {
                    cachedPnlPreparation = null;
                }
                if (cachedPnlMenu != null && !IsAlive(cachedPnlMenu))
                {
                    cachedPnlMenu = null;
                }

                // 기존 캐시가 살아있으면 activeInHierarchy 확인 (같은 프레임 안에서도 패널 전환 즉시 반영)
                bool stageActive = IsAliveAndActive(cachedPnlStage);
                bool prepActive = IsAliveAndActive(cachedPnlPreparation);

                if (isMenuPanelActive)
                {
                    if (cachedPnlMenu == null && (stageActive || prepActive))
                    {
                        int frame = Time.frameCount;
                        if (lastScanFrame < 0 || frame - lastScanFrame >= ScanIntervalFrames)
                        {
                            lastScanFrame = frame;
                            cachedPnlMenu = FindSceneComponent<Il2CppAssets.Scripts.UI.Panels.PnlMenu>();
                        }
                    }

                    // PnlMenu.OnEnable 후 PnlStage/PnlPreparation OnEnable 패치가 누락돼 플래그가 남아 있더라도,
                    // PnlMenu가 실제로 비활성화된 상태라면 자동으로 플래그를 해제해 곡 선택 컨텍스트를 복구합니다.
                    if (cachedPnlMenu != null && !IsAliveAndActive(cachedPnlMenu))
                    {
                        isMenuPanelActive = false;
                        ModLogger.Verbose("[MenuBGM.Patch] PnlMenu 비활성 감지로 isMenuPanelActive 자동 복구");
                    }
                    else
                    {
                        lastScanResult = false;
                        return false;
                    }
                }

                if (stageActive || prepActive)
                {
                    lastScanResult = true;
                    return true;
                }

                // 둘 다 비활성이거나 파괴되었을 때 스캔
                // 단, 직전까지 활성이었다가 방금 꺼진 경우(PnlStage ↔ PnlPreparation 전환 순간)에는
                // 30프레임 스로틀링을 즉시 우회하여 대상 패널 활성화를 즉시 감지합니다.
                int currentFrame = Time.frameCount;
                bool justDeactivated = lastScanResult;
                bool scanAllowed = justDeactivated || lastScanFrame < 0 || currentFrame - lastScanFrame >= ScanIntervalFrames;
                if (scanAllowed)
                {
                    lastScanFrame = currentFrame;

                    if (cachedPnlStage == null)
                    {
                        cachedPnlStage = FindSceneComponent<Il2CppAssets.Scripts.UI.Panels.PnlStage>();
                    }

                    if (cachedPnlPreparation == null)
                    {
                        cachedPnlPreparation = FindSceneComponent<Il2Cpp.PnlPreparation>();
                    }

                    if (IsAliveAndActive(cachedPnlStage) || IsAliveAndActive(cachedPnlPreparation))
                    {
                        lastScanResult = true;
                        return true;
                    }
                }

                lastScanResult = false;
                return false;
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("MenuBGM.IsStageSelectionContextActive", "[MenuBGM.Patch] IsStageSelectionContextActive 예외", ex);
            }
            return false;
        }
    }
}
