using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using Il2CppAssets.Scripts.UI.Panels;

namespace muse_dash_test
{
    /// <summary>
    /// 뮤즈대시 원본 DiscordManager의 주요 메서드를 후킹하여 디스코드 상태 업데이트 파라미터를 변조하고,
    /// 홈 메뉴(패널 홈) 복귀 시 디스코드 프로필을 "In Menu" 상태로 명시적 갱신하는 패치입니다.
    /// </summary>
    [HarmonyPatch]
    public static class DiscordManagerDebugPatch
    {
        public static bool Prepare() => ModConfig.EnableDiscordRPC || ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        private static PnlBattle cachedPnlBattle;

        public static void ResetCache()
        {
            cachedPnlBattle = null;
        }

        [HarmonyPatch(typeof(DiscordManager), nameof(DiscordManager.InitDiscord), new Type[0])]
        [HarmonyPrefix]
        public static void InitDiscord_Prefix(DiscordManager __instance)
        {
            try
            {
                ModLogger.Msg($"[DiscordHook.InitDiscord] ⚓ DiscordManager.InitDiscord() 호출됨! Instance={__instance?.Pointer ?? IntPtr.Zero}");
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[DiscordHook.InitDiscord] 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(DiscordManager), nameof(DiscordManager.SetUpdateActivity), new Type[] { typeof(bool), typeof(string) })]
        [HarmonyPrefix]
        public static void SetUpdateActivity_Prefix(DiscordManager __instance, ref bool isPlaying, ref string levelInfo)
        {
            try
            {
                // 기능이 꺼져 있으면 게임이 보내는 Discord 상태 인자를 바꾸지 않습니다. 예전에는 이 게이트가 없어
                // EnableDiscordRPC=false여도 "In Menu" 등으로 인자가 덮였습니다.
                if (!ModConfig.EnableDiscordRPC) return;

                // 모드 자체(DiscordPresenceManager.SetResults / UpdateForSelection / UpdateForPlaying / SetIdleState)가
                // 직접 구성해 보낸 상태 문구는 다시 가로채거나 "In Menu"로 덮어쓰지 않고 그대로 통과시킵니다.
                if (DiscordPresenceManager.IsSendingModPresence) return;

                bool isSelectionActive = AudioSource_SetClip_Patch.IsStageSelectionContextActive();
                // 곡 선택/준비 화면 활성 상태에서는 배틀 중이 아니므로, 매 곡 변경마다 FindObjectOfType<PnlBattle>() 씬 전체 스캔을 건너뜁니다.
                bool isInBattle = !isSelectionActive && IsInBattleStageContext();

                // 곡 선택 패널도 아니고 배틀 중도 아니면 (홈 메뉴 복귀 시) "In Menu"로 명시적 덮어쓰기 전송
                if (!isSelectionActive && !isInBattle)
                {
                    levelInfo = "In Menu";
                    isPlaying = false;
                    ModLogger.Verbose("[DiscordHook.SetUpdateActivity.Prefix] 홈 메뉴 복귀 감지 ➔ 'In Menu' (isPlaying=false) 명시적 갱신 전송");
                    return;
                }

                string currentUid = CustomPlaySession.Current.LastKnownMusicUid;
                bool logVerbose = ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

                if (logVerbose)
                {
                    ModLogger.Verbose("[DiscordHook.SetUpdateActivity.Prefix] ----------------------------------------");
                    ModLogger.Verbose($"  - isPlaying (입력값): {isPlaying}");
                    ModLogger.Verbose($"  - isSelectionActive (곡선택 패널): {isSelectionActive}");
                    ModLogger.Verbose($"  - isInBattle (배틀 여부): {isInBattle}");
                    ModLogger.Verbose($"  - levelInfo (원본 전달값): '{levelInfo ?? "(null)"}'");
                    ModLogger.Verbose($"  - Current Selected UID: '{currentUid}'");
                }

                if (!string.IsNullOrEmpty(currentUid))
                {
                    bool isCustom = CustomContentIds.IsVirtualSong(currentUid) || HwaResourceManager.IsRegisteredCustomHostUid(currentUid);
                    if (isCustom || logVerbose)
                    {
                        DiscordPresenceManager.ResolveSongDetails(currentUid, out string title, out string artist);
                        ModLogger.Verbose($"  - ResolveSongDetails 해석 결과: Title='{title}', Artist='{artist}'");
                        ModLogger.Verbose($"  - IsCustomRelated: {isCustom}");

                        if (isCustom && !string.IsNullOrEmpty(title))
                        {
                            string oldInfo = levelInfo;
                            string statusTag = isInBattle ? "플레이 중" : "곡 선택 중";
                            levelInfo = $"{title} - {artist} ({statusTag})";

                            // isPlaying이 false면 게임 내부 C++ 코드에서 'In Menu'로 강제 덮어쓰므로 true로 전환
                            isPlaying = true;
                            ModLogger.Verbose($"  - [가로채기 성공] levelInfo: '{oldInfo}' ➔ '{levelInfo}', isPlaying -> true 전환 (상태: {statusTag})");
                        }
                    }
                }
                ModLogger.Verbose("[DiscordHook.SetUpdateActivity.Prefix] ----------------------------------------");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[DiscordHook.SetUpdateActivity.Prefix] 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(DiscordManager), nameof(DiscordManager.SetUpdateActivity), new Type[] { typeof(bool), typeof(string) })]
        [HarmonyPostfix]
        public static void SetUpdateActivity_Postfix(DiscordManager __instance, bool isPlaying, string levelInfo)
        {
            try
            {
                ModLogger.Verbose($"[DiscordHook.SetUpdateActivity.Postfix] SetUpdateActivity 처리 완료. 최종 levelInfo: '{levelInfo}'");
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[DiscordHook.SetUpdateActivity.Postfix] 예외: {ex.Message}");
            }
        }

        [HarmonyPatch(typeof(DiscordManager), nameof(DiscordManager.Destroy), new Type[0])]
        [HarmonyPrefix]
        public static void Destroy_Prefix()
        {
            try
            {
                ModLogger.Msg("[DiscordHook.Destroy] 🛑 DiscordManager.Destroy() 호출됨");
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[DiscordHook.Destroy] 예외: {ex.Message}");
            }
        }

        /// <summary>
        /// 실제 인게임 배틀 화면(PnlBattle)이 활성화되어 있는지 확인합니다.
        /// </summary>
        private static bool IsInBattleStageContext()
        {
            try
            {
                if (HywStageManager.IsInStageStatic)
                {
                    return true;
                }

                return IsPnlBattleActiveCore();
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[DiscordHook.IsInBattleStageContext] 예외 폴백: {ex.GetType().Name}: {ex.Message}");
            }

            return false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool IsPnlBattleActiveCore()
        {
            if (cachedPnlBattle == null)
            {
                cachedPnlBattle = UnityEngine.Object.FindObjectOfType<PnlBattle>();
            }
            return cachedPnlBattle != null && cachedPnlBattle.gameObject != null && cachedPnlBattle.gameObject.activeInHierarchy;
        }
    }
}
