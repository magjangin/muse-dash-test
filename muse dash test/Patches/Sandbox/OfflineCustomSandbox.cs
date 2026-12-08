using MelonLoader;
using HarmonyLib;
using Il2CppSteamworks;
using Il2Cpp;
using System;
using System.Collections.Generic;
using System.IO;

namespace muse_dash_test
{
    /// <summary>
    /// "save custom key/OFFLINE_SANDBOX.txt" 파일의 내용에 따라
    /// 오프라인 샌드박스 패치를 동적으로 활성화/비활성화합니다.
    ///
    /// 파일 내용:
    ///   오프라인_샌드박스=활성화  →  패치 ON  (DLC 전체 허용, DLCVerify 바이패스, 외부 서버 요청 차단·로컬 랭킹 등)
    ///   오프라인_샌드박스=비활성화 →  패치 OFF (원본 게임 로직 그대로)
    /// </summary>
    public static class OfflineCustomSandbox
    {
        // ──────────────────────────────────────────────
        // 경로 및 키 상수
        // ──────────────────────────────────────────────
        private const string FlagFileName = OfflineSandboxRules.FlagFileName;
        private const string FlagKey      = OfflineSandboxRules.FlagKey;
        private const string ValueOn      = OfflineSandboxRules.ValueOn;
        private const string ValueOff     = OfflineSandboxRules.ValueOff;

        private static string FlagFilePath =>
            Path.Combine(
                MelonLoader.Utils.MelonEnvironment.GameRootDirectory,
                "save custom key",
                FlagFileName);

        // ──────────────────────────────────────────────
        // 공개 상태
        // ──────────────────────────────────────────────
        public static bool IsEnabled { get; private set; } = false;

        // ──────────────────────────────────────────────
        // 초기화: 게임 시작 시 1회 호출
        // ──────────────────────────────────────────────
        public static void Initialize()
        {
            EnsureFlagFile();
            Reload();
        }

        // ──────────────────────────────────────────────
        // 재로드: 런타임 중 플래그 값을 갱신합니다.
        // 주의: 아래 Harmony 패치들은 Prepare() => IsEnabled 를 쓰므로 시작 시 비활성화였다면
        //       게임을 재시작해야 패치가 적용됩니다.
        // ──────────────────────────────────────────────
        public static void Reload()
        {
            try
            {
                bool prev = IsEnabled;
                IsEnabled = ReadFlag();

                if (IsEnabled != prev)
                {
                    ModLogger.Msg(IsEnabled
                        ? "[OfflineSandbox] ✅ 오프라인 샌드박스가 활성화되었습니다 (시작 시 비활성 상태였다면 재시작 필요)."
                        : "[OfflineSandbox] ⛔ 오프라인 샌드박스가 비활성화되었습니다.");
                }
                else
                {
                    ModLogger.Msg($"[OfflineSandbox] 현재 상태: {(IsEnabled ? "활성화" : "비활성화")}");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[OfflineSandbox] 플래그 파일 읽기 실패: {ex.Message}");
                IsEnabled = false;
            }
        }

        // ──────────────────────────────────────────────
        // 내부 유틸
        // ──────────────────────────────────────────────
        private static bool ReadFlag()
        {
            if (!File.Exists(FlagFilePath))
            {
                ModLogger.Warning($"[OfflineSandbox] 플래그 파일 없음 → 비활성화 처리: {FlagFilePath}");
                return false;
            }

            // 메모장 ANSI(CP949) 저장 및 '=' 앞뒤 공백도 안전하게 인식합니다(TextFileDecoder 참고).
            string text = TextFileDecoder.ReadAllText(FlagFilePath, out string encodingName);
            if (TextFileDecoder.IsLegacyEncoding(encodingName))
            {
                ModLogger.Msg($"[OfflineSandbox] OFFLINE_SANDBOX.txt를 UTF-8이 아닌 {encodingName}(으)로 읽었습니다: {FlagFilePath}");
            }

            if (TryParseFlagText(text, out bool enabled))
            {
                return enabled;
            }

            ModLogger.Warning($"[OfflineSandbox] '{FlagKey}' 키를 찾지 못했습니다 → 비활성화 처리");
            return false;
        }

        internal static bool TryParseFlagText(string text, out bool enabled)
            => OfflineSandboxRules.TryParseFlagText(text, out enabled);

        private static void WriteFlag(bool enable)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FlagFilePath)!);
                AtomicFile.WriteAllText(FlagFilePath,
                    $"{FlagKey}={( enable ? ValueOn : ValueOff )}\n",
                    System.Text.Encoding.UTF8);

                IsEnabled = enable;
                ModLogger.Msg(enable
                    ? "[OfflineSandbox] ✅ 플래그 파일 → 활성화로 저장되었습니다."
                    : "[OfflineSandbox] ⛔ 플래그 파일 → 비활성화로 저장되었습니다.");
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[OfflineSandbox] 플래그 파일 쓰기 실패: {ex.Message}");
            }
        }

        private static void EnsureFlagFile()
        {
            if (!File.Exists(FlagFilePath))
            {
                ModLogger.Msg($"[OfflineSandbox] 플래그 파일이 없어 기본값(비활성화)으로 생성합니다: {FlagFilePath}");
                WriteFlag(false);
            }
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Harmony 패치: BIsDlcInstalled
    // ──────────────────────────────────────────────────────────────────────────
    [HarmonyPatch(typeof(SteamApps), nameof(SteamApps.BIsDlcInstalled), new Type[] { typeof(AppId_t) })]
    public class SteamApps_BIsDlcInstalled_Patch
    {
        private static HashSet<uint> loggedDLCs = new HashSet<uint>();
        private static bool loggedError;

        static bool Prepare() => OfflineCustomSandbox.IsEnabled;

        static bool Prefix(ref bool __result, AppId_t appID)
        {
            try
            {
                if (!OfflineCustomSandbox.IsEnabled)
                    return true; // 원본 로직 실행

                if (loggedDLCs.Add(appID.m_AppId))
                {
                    ModLogger.Verbose($"[OfflineSandbox] DLC {appID.m_AppId} → 오프라인 샌드박스 허용");
                }

                __result = true;
                return false; // 원본 로직 스킵
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModLogger.Warning($"[OfflineSandbox] BIsDlcInstalled 패치 예외 (원본으로 복귀): {ex.Message}");
                }
                return true;
            }
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Harmony 패치: GetEarliestPurchaseUnixTime
    // ISIL 실측: SteamManager.DLCVerify / CheckMPVerify 는 BIsDlcInstalled(true) 직후
    // GetDlcUnlockTime → SteamApps.GetEarliestPurchaseUnixTime(AppId_t)를 호출합니다.
    // Steamworks 에뮬레이터(Goldberg 등) 병행 환경에서 완전 오프라인 해금(만료 콜라보 포함)을 보장합니다.
    // (주의: Goldberg 없이 Steamworks가 아예 초기화되지 않은 단독 실행에서는 PlatformVerification·SteamAPI.Init 경로로 인해 DLCVerify에 도달하지 않습니다.)
    // ──────────────────────────────────────────────────────────────────────────
    [HarmonyPatch(typeof(SteamApps), nameof(SteamApps.GetEarliestPurchaseUnixTime), new Type[] { typeof(AppId_t) })]
    public class SteamApps_GetEarliestPurchaseUnixTime_Patch
    {
        private const uint PreMusePlusUnixTimestamp = 1600000000u; // 2020-09-13 UTC
        private static bool loggedError;

        static bool Prepare() => OfflineCustomSandbox.IsEnabled;

        static bool Prefix(ref uint __result, AppId_t nAppID)
        {
            try
            {
                if (!OfflineCustomSandbox.IsEnabled)
                    return true;

                __result = PreMusePlusUnixTimestamp;
                return false;
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModLogger.Warning($"[OfflineSandbox] GetEarliestPurchaseUnixTime 패치 예외 (원본으로 복귀, appId={nAppID.m_AppId}): {ex.Message}");
                }
                return true;
            }
        }
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Harmony 패치: DLCVerify
    // ──────────────────────────────────────────────────────────────────────────
    [HarmonyPatch(typeof(SteamManager), nameof(SteamManager.DLCVerify), new Type[0])]
    public class SteamManager_DLCVerify_Patch
    {
        private static bool loggedError;

        static bool Prepare() => OfflineCustomSandbox.IsEnabled;

        static bool Prefix(SteamManager __instance)
        {
            try
            {
                if (!OfflineCustomSandbox.IsEnabled || __instance == null)
                    return true; // 원본 로직 실행

                ModLogger.Verbose("[OfflineSandbox] DLCVerify 바이패스 (오프라인 샌드박스 활성 중)");
                SetVerifyFlags(__instance);
                return true;
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModLogger.Warning($"[OfflineSandbox] DLCVerify 패치 예외 (원본으로 복귀): {ex.Message}");
                }
                return true;
            }
        }

        static void Postfix(SteamManager __instance)
        {
            try
            {
                if (!OfflineCustomSandbox.IsEnabled || __instance == null)
                    return;

                SetVerifyFlags(__instance);
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModLogger.Warning($"[OfflineSandbox] DLCVerify Postfix 예외: {ex.Message}");
                }
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void SetVerifyFlags(SteamManager instance)
        {
            instance.m_DoSomething1 = true;
            instance.m_DoSomething3 = true;
        }
    }
}
