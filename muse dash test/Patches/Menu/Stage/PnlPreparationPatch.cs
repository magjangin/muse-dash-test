using HarmonyLib;
using MelonLoader;
using System;
using System.Reflection;

namespace muse_dash_test
{
    // Il2Cpp.PnlPreparation OnEnable 후킹
    [HarmonyPatch(typeof(Il2Cpp.PnlPreparation), nameof(Il2Cpp.PnlPreparation.OnEnable), new Type[0])]
    public class PnlPreparation_OnEnable_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart || ModConfig.EnableCustomTag;

        public static void Prefix(Il2Cpp.PnlPreparation __instance)
        {
            try
            {
                AudioSource_SetClip_Patch.RegisterPreparationPanel(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlPreparation.OnEnable.Prefix", "PnlPreparation.OnEnable Prefix 예외", ex);
            }
        }

        public static void Postfix(Il2Cpp.PnlPreparation __instance)
        {
            try
            {
                string selectedUid = CustomPlaySession.Current.LastKnownMusicUid;
                if (!CustomContentIds.IsVirtualSong(selectedUid))
                {
                    return;
                }

                PnlMusicDiagnostics.ApplyPrepMusicInfo(__instance, "PnlPreparation.OnEnable");
                HwaMenuBgmController.TriggerMenuBgmChange(selectedUid);

                CustomRecordUiPatchHelper.ApplyCustomRecordToPnlPreparation(__instance);
                int recGen = CustomRecordUiPatchHelper.NextDelayedPrepGeneration();
                int diagGen = PnlMusicDiagnostics.NextPrepApplyGeneration();
                MelonCoroutines.Start(CustomRecordUiPatchHelper.DelayedApplyPrep(__instance, 0.25f, recGen));
                MelonCoroutines.Start(CustomRecordUiPatchHelper.DelayedApplyPrep(__instance, 1.0f, recGen));

                MelonCoroutines.Start(PnlMusicDiagnostics.DelayedApplyPrepMusicInfo(__instance, "PnlPreparation.OnEnable.Delay", 0.25f, diagGen));
                MelonCoroutines.Start(PnlMusicDiagnostics.DelayedApplyPrepMusicInfo(__instance, "PnlPreparation.OnEnable.DelayLong", 1.0f, diagGen));
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlPreparation.OnEnable.Postfix", "PnlPreparation.OnEnable Postfix 예외", ex);
            }
        }
    }

    // Il2Cpp.PnlPreparation.OnDownloadBestReport 후킹
    [HarmonyPatch(typeof(Il2Cpp.PnlPreparation), nameof(Il2Cpp.PnlPreparation.OnDownloadBestReport), new Type[0])]
    public class PnlPreparation_OnDownloadBestReport_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        public static void Prefix(Il2Cpp.PnlPreparation __instance)
        {
            try
            {
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    ModConfig.VerboseLog($"[PnlPreparation.OnDownloadBestReport.Prefix] 호출 감지: instance={(__instance != null ? __instance.ToString() : "null")}");
                }
                DumpRecordContext(__instance, "Prefix");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlPreparation.OnDownloadBestReport.Prefix", "PnlPreparation.OnDownloadBestReport Prefix 예외", ex);
            }
        }

        public static void Postfix(Il2Cpp.PnlPreparation __instance)
        {
            try
            {
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    ModConfig.VerboseLog($"[PnlPreparation.OnDownloadBestReport.Postfix] 처리 완료: instance={(__instance != null ? __instance.ToString() : "null")}");
                }
                DumpRecordContext(__instance, "Postfix");
                if (!CustomContentIds.IsVirtualSong(CustomPlaySession.Current.LastKnownMusicUid))
                {
                    return;
                }

                PnlMusicDiagnostics.ApplyPrepMusicInfo(__instance, "PnlPreparation.OnDownloadBestReport");

                CustomRecordUiPatchHelper.ApplyCustomRecordToPnlPreparation(__instance);
                int recGen = CustomRecordUiPatchHelper.NextDelayedPrepGeneration();
                int diagGen = PnlMusicDiagnostics.NextPrepApplyGeneration();
                MelonCoroutines.Start(CustomRecordUiPatchHelper.DelayedApplyPrep(__instance, 0.25f, recGen));

                MelonCoroutines.Start(PnlMusicDiagnostics.DelayedApplyPrepMusicInfo(__instance, "PnlPreparation.OnDownloadBestReport.Delay", 0.25f, diagGen));
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlPreparation.OnDownloadBestReport.Postfix", "PnlPreparation.OnDownloadBestReport Postfix 예외", ex);
            }
        }

        private static void DumpRecordContext(Il2Cpp.PnlPreparation __instance, string phase)
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;

            try
            {
                string selectedUid = CustomPlaySession.Current.LastKnownMusicUid;

                ModConfig.VerboseLog($"[PnlPreparation.OnDownloadBestReport.{phase}] selectedUid={selectedUid ?? "(null)"}");

                if (__instance == null)
                {
                    return;
                }

                Type type = __instance.GetType();
                var fields = type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (var field in fields)
                {
                    string fieldName = field.Name ?? string.Empty;
                    if (fieldName.IndexOf("record", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fieldName.IndexOf("score", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fieldName.IndexOf("uid", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fieldName.IndexOf("music", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fieldName.IndexOf("best", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fieldName.IndexOf("difficulty", StringComparison.OrdinalIgnoreCase) < 0 &&
                        fieldName.IndexOf("result", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    object value;
                    try
                    {
                        value = field.GetValue(__instance);
                    }
                    catch (Exception ex)
                    {
                        value = $"(error: {ex.Message})";
                    }

                    ModConfig.VerboseLog($"[PnlPreparation.OnDownloadBestReport.{phase}] field {fieldName}={value ?? "(null)"}");
                }

                var properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                foreach (var property in properties)
                {
                    string propertyName = property.Name ?? string.Empty;
                    if (!property.CanRead || property.GetIndexParameters().Length != 0)
                    {
                        continue;
                    }

                    if (propertyName.IndexOf("record", StringComparison.OrdinalIgnoreCase) < 0 &&
                        propertyName.IndexOf("score", StringComparison.OrdinalIgnoreCase) < 0 &&
                        propertyName.IndexOf("uid", StringComparison.OrdinalIgnoreCase) < 0 &&
                        propertyName.IndexOf("music", StringComparison.OrdinalIgnoreCase) < 0 &&
                        propertyName.IndexOf("best", StringComparison.OrdinalIgnoreCase) < 0 &&
                        propertyName.IndexOf("difficulty", StringComparison.OrdinalIgnoreCase) < 0 &&
                        propertyName.IndexOf("result", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    object value;
                    try
                    {
                        value = property.GetValue(__instance);
                    }
                    catch (Exception ex)
                    {
                        value = $"(error: {ex.Message})";
                    }

                    ModConfig.VerboseLog($"[PnlPreparation.OnDownloadBestReport.{phase}] property {propertyName}={value ?? "(null)"}");
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce($"PnlPreparation.OnDownloadBestReport.Dump.{phase}", $"PnlPreparation.OnDownloadBestReport {phase} 기록 컨텍스트 덤프 예외", ex);
            }
        }
    }

    // Il2Cpp.PnlPreparation RefreshUi 후킹
    [HarmonyPatch(typeof(Il2Cpp.PnlPreparation), nameof(Il2Cpp.PnlPreparation.RefreshUi), new Type[0])]
    public class PnlPreparation_RefreshUi_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        public static void Postfix(Il2Cpp.PnlPreparation __instance)
        {
            try
            {
                if (!CustomContentIds.IsVirtualSong(CustomPlaySession.Current.LastKnownMusicUid))
                {
                    return;
                }

                PnlMusicDiagnostics.ApplyPrepMusicInfo(__instance, "PnlPreparation.RefreshUi");

                CustomRecordUiPatchHelper.ApplyCustomRecordToPnlPreparation(__instance);
                int recGen = CustomRecordUiPatchHelper.NextDelayedPrepGeneration();
                int diagGen = PnlMusicDiagnostics.NextPrepApplyGeneration();
                MelonCoroutines.Start(CustomRecordUiPatchHelper.DelayedApplyPrep(__instance, 0.25f, recGen));

                MelonCoroutines.Start(PnlMusicDiagnostics.DelayedApplyPrepMusicInfo(__instance, "PnlPreparation.RefreshUi.Delay", 0.25f, diagGen));
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlPreparation.RefreshUi.Postfix", "PnlPreparation.RefreshUi Postfix 예외", ex);
            }
        }
    }

    // Il2Cpp.PnlPreparation.GameStart 후킹 (Verbose 진단 전용)
    [HarmonyPatch(typeof(Il2Cpp.PnlPreparation), nameof(Il2Cpp.PnlPreparation.GameStart), new Type[0])]
    public class PnlPreparation_GameStart_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag && ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Postfix(Il2Cpp.PnlPreparation __instance)
        {
            try
            {
                if (!CustomContentIds.IsVirtualSong(CustomPlaySession.Current.LastKnownMusicUid)) return;
                PnlMusicDiagnostics.ApplyPrepMusicInfo(__instance, "PnlPreparation.GameStart");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlPreparation.GameStart.Postfix", "PnlPreparation.GameStart Postfix 예외", ex);
            }
        }
    }

    // Il2Cpp.PnlPreparation.OnBattleStart 후킹 (Verbose 진단 전용)
    [HarmonyPatch(typeof(Il2Cpp.PnlPreparation), nameof(Il2Cpp.PnlPreparation.OnBattleStart), new Type[0])]
    public class PnlPreparation_OnBattleStart_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag && ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Postfix(Il2Cpp.PnlPreparation __instance)
        {
            try
            {
                if (!CustomContentIds.IsVirtualSong(CustomPlaySession.Current.LastKnownMusicUid)) return;
                PnlMusicDiagnostics.ApplyPrepMusicInfo(__instance, "PnlPreparation.OnBattleStart");
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlPreparation.OnBattleStart.Postfix", "PnlPreparation.OnBattleStart Postfix 예외", ex);
            }
        }
    }
}
