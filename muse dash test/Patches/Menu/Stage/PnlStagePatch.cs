using HarmonyLib;
using System;
using System.Runtime.CompilerServices;
using Il2CppAssets.Scripts.UI.Panels;
using UnityEngine.UI;
using Il2CppAssets.Scripts.PeroTools.Nice.Interface;
using Il2CppAssets.Scripts.PeroTools.Nice.Datas;
using Il2CppAssets.Scripts.PeroTools.Commons;

namespace muse_dash_test
{
    internal static class PnlStageUnlockHelper
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        internal static void TryEnsureUnlockAllMaster(string source, string musicUid = null, bool logDetailed = false)
        {
            try
            {
                var dataManager = Singleton<DataManager>.instance;
                DataObject account = null;
                IVariable val = null;
                bool success = false;

                if (dataManager != null)
                {
                    account = dataManager["Account"]?.TryCast<DataObject>();
                    if (account != null)
                    {
                        val = account["IsUnlockAllMaster"];
                        if (val != null)
                        {
                            bool current = val.GetResult<bool>();
                            UnlockAllMasterGuard.CaptureOnce(current);
                            if (!current)
                            {
                                VariableUtils.SetResult(val, (Il2CppSystem.Object)true);
                            }
                            success = true;
                        }
                    }
                }

                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    if (logDetailed)
                    {
                        string dmPtr = dataManager != null ? "Active" : "Null";
                        string accPtr = account != null ? "Found" : "Null";
                        string varState = val != null ? "Found" : "Null";
                        string execState = success ? "SUCCESS" : "FAILED";
                        ModConfig.VerboseLog($"[🔓 Unlock Process] {source} -> Target: [{musicUid ?? "(null)"}]");
                        ModConfig.VerboseLog($"  ├─ Step 1: DataManager dm = Singleton<DataManager>.instance; -> {dmPtr}");
                        ModConfig.VerboseLog($"  ├─ Step 2: DataObject account = dm[\"Account\"]?.TryCast<DataObject>(); -> {accPtr}");
                        ModConfig.VerboseLog($"  ├─ Step 3: IVariable variable = account[\"IsUnlockAllMaster\"]; -> {varState}");
                        ModConfig.VerboseLog($"  └─ Step 4: VariableUtils.SetResult(variable, true); -> {execState}");
                    }
                    else if (success)
                    {
                        ModConfig.VerboseLog($"[🔓 FixLocksPatch] {source} - IsUnlockAllMaster를 true로 설정 완료!");
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[🔓 FixLocksPatch] {source} IsUnlockAllMaster 처리 예외: {ex.Message}");
            }
        }
    }

    // PnlStage.OnEnable 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.OnEnable), new Type[0])]
    public class PnlStage_OnEnable_Patch
    {
        public static void Prefix(PnlStage __instance)
        {
            try
            {
                AudioSource_SetClip_Patch.RegisterStagePanel(__instance);
                if (ModConfig.EnableCustomChart || ModConfig.EnableCustomTag)
                {
                    PnlStageUnlockHelper.TryEnsureUnlockAllMaster("PnlStage.OnEnable");
                }
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnEnable Prefix 예외", "PnlStage.OnEnable Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance)
        {
            try
            {
                PnlStagePatchHelper.SyncExperimentModeFromStage(__instance);
                if (ModConfig.EnableCustomTag)
                {
                    PnlStagePatchHelper.ApplyTagTitle("PnlStage.OnEnable", __instance);
                }
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnEnable Postfix 예외", "PnlStage.OnEnable Postfix 예외", ex); }
        }
    }

    // PnlStage.ChangeMusic(int) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.ChangeMusic), new Type[] { typeof(int) })]
    public class PnlStage_ChangeMusic_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        // 선택 곡의 제목·아티스트·팩 이름 현지화 조회가 이 안에서 일어납니다
        // (실측: 조회 → PnlStage.RefreshDiffUI → ChangeMusic 반환). 그동안만 인덱스 기반 응답을 허용합니다.
        public static void Prefix(out bool __state)
        {
            __state = false;
            try { __state = SelectedSongLocalizationScope.Enter(); }
            catch (Exception ex) { ModLogger.Verbose($"[PnlStage.ChangeMusic] Prefix 예외: {ex.Message}"); }
        }

        public static void Postfix(PnlStage __instance, int i)
        {
            try
            {
                ModConfig.VerboseLog($"[PnlStage.ChangeMusic] enter index={i}, previousSelectedUid={CustomPlaySession.Current.SelectedMusicUid}, previousShouldApply={CustomPlaySession.Current.ShouldApplyExperimentChart}, previousExperimentMode={CustomPlaySession.Current.IsExperimentModeActive}");
                PnlStagePatchHelper.SyncExperimentModeFromStage(__instance);
                PnlStagePatchHelper.ApplyTagTitle("PnlStage.ChangeMusic", __instance);
                PnlStagePatchHelper.ForceApplyTagTitle("PnlStage.ChangeMusic.Force", __instance);
                ModConfig.VerboseLog($"[PnlStage.ChangeMusic] exit index={i}, selectedUid={CustomPlaySession.Current.SelectedMusicUid}, currentShouldApply={CustomPlaySession.Current.ShouldApplyExperimentChart}, currentExperimentMode={CustomPlaySession.Current.IsExperimentModeActive}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.ChangeMusic Postfix 예외", "PnlStage.ChangeMusic Postfix 예외", ex); }
        }

        public static void Finalizer(bool __state)
        {
            if (!__state) return;
            try { SelectedSongLocalizationScope.Exit(); }
            catch (Exception ex) { ModLogger.Verbose($"[PnlStage.ChangeMusic] Finalizer 예외: {ex.Message}"); }
        }
    }

    // PnlStage.ChangeFinalMusic(int) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.ChangeFinalMusic), new Type[] { typeof(int) })]
    public class PnlStage_ChangeFinalMusic_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        public static void Postfix(PnlStage __instance, int i)
        {
            try
            {
                PnlStagePatchHelper.ForceApplyTagTitle("PnlStage.ChangeFinalMusic.Force", __instance);
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.ChangeFinalMusic Postfix 예외", "PnlStage.ChangeFinalMusic Postfix 예외", ex); }
        }
    }

    // PnlStage.RefreshTagTitle 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.RefreshTagTitle), new Type[0])]
    public class PnlStage_RefreshTagTitle_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        public static void Postfix(PnlStage __instance)
        {
            try
            {
                PnlStagePatchHelper.ApplyTagTitle("PnlStage.RefreshTagTitle", __instance);
                PnlStagePatchHelper.ForceApplyTagTitle("PnlStage.RefreshTagTitle.Force", __instance);
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.RefreshTagTitle Postfix 예외", "PnlStage.RefreshTagTitle Postfix 예외", ex); }
        }
    }

    // PnlStage.OnAddCollection(MusicInfo) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.OnAddCollection), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo) })]
    public class PnlStage_OnAddCollection_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.OnAddCollection Prefix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnAddCollection Prefix 예외", "PnlStage.OnAddCollection Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.OnAddCollection Postfix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnAddCollection Postfix 예외", "PnlStage.OnAddCollection Postfix 예외", ex); }
        }
    }

    // PnlStage.OnRemoveCollection(MusicInfo) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.OnRemoveCollection), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo) })]
    public class PnlStage_OnRemoveCollection_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.OnRemoveCollection Prefix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnRemoveCollection Prefix 예외", "PnlStage.OnRemoveCollection Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.OnRemoveCollection Postfix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnRemoveCollection Postfix 예외", "PnlStage.OnRemoveCollection Postfix 예외", ex); }
        }
    }

    // PnlStage.OnHideMusic(MusicInfo) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.OnHideMusic), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo) })]
    public class PnlStage_OnHideMusic_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.OnHideMusic Prefix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnHideMusic Prefix 예외", "PnlStage.OnHideMusic Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.OnHideMusic Postfix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnHideMusic Postfix 예외", "PnlStage.OnHideMusic Postfix 예외", ex); }
        }
    }

    // PnlStage.OnRemoveHideMusic(MusicInfo) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.OnRemoveHideMusic), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo) })]
    public class PnlStage_OnRemoveHideMusic_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.OnRemoveHideMusic Prefix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnRemoveHideMusic Prefix 예외", "PnlStage.OnRemoveHideMusic Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.OnRemoveHideMusic Postfix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.OnRemoveHideMusic Postfix 예외", "PnlStage.OnRemoveHideMusic Postfix 예외", ex); }
        }
    }

    // PnlStage.SetLikeAndHideTglState(MusicInfo, bool) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.SetLikeAndHideTglState), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo), typeof(bool) })]
    public class PnlStage_SetLikeAndHideTglState_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo, bool isUnlock)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.SetLikeAndHideTglState Prefix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}, isUnlock={isUnlock}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.SetLikeAndHideTglState Prefix 예외", "PnlStage.SetLikeAndHideTglState Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo, bool isUnlock)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.SetLikeAndHideTglState Postfix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}, isUnlock={isUnlock}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.SetLikeAndHideTglState Postfix 예외", "PnlStage.SetLikeAndHideTglState Postfix 예외", ex); }
        }
    }

    // PnlStage.SetAchievementPercent(MusicInfo) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.SetAchievementPercent), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo) })]
    public class PnlStage_SetAchievementPercent_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.SetAchievementPercent Prefix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
                // ChangeMusic 안에서는 이 호출 직후 새 곡 제목을 조회합니다(SelectedSongLocalizationScope.DrawingUid 참고).
                SelectedSongLocalizationScope.SetDrawingUid(musicInfo?.uid);
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.SetAchievementPercent Prefix 예외", "PnlStage.SetAchievementPercent Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.SetAchievementPercent Postfix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
                CustomRecordUiPatchHelper.ApplyCustomRecordToPnlStage(__instance, musicInfo);
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.SetAchievementPercent Postfix 예외", "PnlStage.SetAchievementPercent Postfix 예외", ex); }
        }
    }

    // PnlStage.RefreshDiffUI(MusicInfo) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.RefreshDiffUI), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo) })]
    public class PnlStage_RefreshDiffUI_Patch
    {
        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                if ((ModConfig.EnableCustomChart || ModConfig.EnableCustomTag) && !UnlockAllMasterGuard.IsCaptured)
                {
                    PnlStageUnlockHelper.TryEnsureUnlockAllMaster("PnlStage.RefreshDiffUI", musicInfo?.uid, logDetailed: true);
                }

                if (musicInfo != null && !string.IsNullOrEmpty(musicInfo.uid))
                {
                    CustomPlaySession.Current.RememberMusicSelection(musicInfo.uid);
                    HwaMenuBgmController.TriggerMenuBgmChange(musicInfo.uid);
                }
                // 곡을 고를 때마다 도는 자리입니다. 아래는 리플렉션으로 필드 다섯 개를 읽는 진단이라
                // 로그 수준이 Verbose가 아니면 만들지도 않습니다.
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    string musicText = __instance != null && __instance.musicNameTitle != null ? __instance.musicNameTitle.text : "(null)";
                    string artistText = __instance != null && __instance.artistNameTitle != null ? __instance.artistNameTitle.text : "(null)";

                    var infoWrap = musicInfo != null ? new MusicInfoWrapper(musicInfo) : null;
                    string argDetails = infoWrap != null ? $"uid={infoWrap.uid}, name='{infoWrap.name}', musicName='{infoWrap.musicName}', author='{infoWrap.author}', diff1='{infoWrap.difficulty1}'" : "(null)";
                    ModConfig.VerboseLog($"PnlStage.RefreshDiffUI Prefix: musicNameTitle='{musicText}', artistNameTitle='{artistText}' | [Passed musicInfo details]: {argDetails}");
                }
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.RefreshDiffUI Prefix 예외", "PnlStage.RefreshDiffUI Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    var infoWrap = musicInfo != null ? new MusicInfoWrapper(musicInfo) : null;
                    string argDetails = infoWrap != null ? $"uid={infoWrap.uid}, name='{infoWrap.name}', musicName='{infoWrap.musicName}', author='{infoWrap.author}'" : "(null)";
                    ModConfig.VerboseLog($"[PnlStage.RefreshDiffUI.Postfix] enter uid={musicInfo?.uid ?? "(null)"}, argDetails=[{argDetails}], currentSelectedUid={CustomPlaySession.Current.SelectedMusicUid}, experimentMode={CustomPlaySession.Current.IsExperimentModeActive}, shouldApply={CustomPlaySession.Current.ShouldApplyExperimentChart}");
                }
                CustomRecordUiPatchHelper.ApplyCustomRecordToPnlStage(__instance, musicInfo);

                if (PnlStagePatchHelper.ApplyTagTitleForMusicInfo("PnlStage.RefreshDiffUI.Direct", __instance, musicInfo))
                {
                    // 다이내믹 주입에 성공했으면 다른 정적 주입은 실행하지 않고 리턴합니다.
                    if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                    {
                        string mText = __instance != null && __instance.musicNameTitle != null ? __instance.musicNameTitle.text : "(null)";
                        string aText = __instance != null && __instance.artistNameTitle != null ? __instance.artistNameTitle.text : "(null)";
                        ModConfig.VerboseLog($"PnlStage.RefreshDiffUI Postfix (Direct Applied): musicNameTitle='{mText}', artistNameTitle='{aText}'");
                    }
                    return;
                }
                PnlStagePatchHelper.ApplyTagTitle("PnlStage.RefreshDiffUI", __instance);
                PnlStagePatchHelper.ForceApplyTagTitle("PnlStage.RefreshDiffUI.Force", __instance);

                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    ModConfig.VerboseLog($"[PnlStage.RefreshDiffUI.Postfix] exit uid={musicInfo?.uid ?? "(null)"}, currentSelectedUid={CustomPlaySession.Current.SelectedMusicUid}, experimentMode={CustomPlaySession.Current.IsExperimentModeActive}, shouldApply={CustomPlaySession.Current.ShouldApplyExperimentChart}");
                    string musicText = __instance != null && __instance.musicNameTitle != null ? __instance.musicNameTitle.text : "(null)";
                    string artistText = __instance != null && __instance.artistNameTitle != null ? __instance.artistNameTitle.text : "(null)";
                    ModConfig.VerboseLog($"PnlStage.RefreshDiffUI Postfix: musicNameTitle='{musicText}', artistNameTitle='{artistText}'");
                }
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.RefreshDiffUI Postfix 예외", "PnlStage.RefreshDiffUI Postfix 예외", ex); }
        }
    }

    // PnlStage.RefreshBg(MusicInfo, bool) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.RefreshBg), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo), typeof(bool) })]
    public class PnlStage_RefreshBg_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo, bool hideText)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.RefreshBg Prefix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}, hideText={hideText}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.RefreshBg Prefix 예외", "PnlStage.RefreshBg Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo, bool hideText)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.RefreshBg Postfix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}, hideText={hideText}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.RefreshBg Postfix 예외", "PnlStage.RefreshBg Postfix 예외", ex); }
        }
    }

    // PnlStage.IsContainOffPlan(MusicInfo) 후킹
    [HarmonyPatch(typeof(PnlStage), nameof(PnlStage.IsContainOffPlan), new Type[] { typeof(Il2CppAssets.Scripts.Database.MusicInfo) })]
    public class PnlStage_IsContainOffPlan_Patch
    {
        public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.IsContainOffPlan Prefix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.IsContainOffPlan Prefix 예외", "PnlStage.IsContainOffPlan Prefix 예외", ex); }
        }

        public static void Postfix(PnlStage __instance, Il2CppAssets.Scripts.Database.MusicInfo musicInfo, ref bool __result)
        {
            try
            {
                ModConfig.VerboseLog($"PnlStage.IsContainOffPlan Postfix: {PnlStagePatchHelper.DescribeMusicInfo(musicInfo)}, result={__result}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("PnlStage.IsContainOffPlan Postfix 예외", "PnlStage.IsContainOffPlan Postfix 예외", ex); }
        }
    }
}
