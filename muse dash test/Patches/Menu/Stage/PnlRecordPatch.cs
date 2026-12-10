using HarmonyLib;
using System;

namespace muse_dash_test
{
    [HarmonyPatch(typeof(Il2Cpp.PnlRecord), nameof(Il2Cpp.PnlRecord.RefreshRecord), new System.Type[0])]
    public class PnlRecord_RefreshRecord_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;

        public static void Postfix(Il2Cpp.PnlRecord __instance)
        {
            try
            {
                ModLogger.Verbose($"[PnlRecord.RefreshRecord.Postfix] 처리 완료: instance={(__instance != null ? __instance.ToString() : "null")}");
                CustomRecordUiPatchHelper.ApplyCustomRecordToPnlRecord(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("PnlRecord.RefreshRecord", "PnlRecord.RefreshRecord Postfix 예외", ex);
            }
        }
    }
}
