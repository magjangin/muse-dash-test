using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.GameCore.Managers;
using Il2CppGameCore.GameObjectLogics.GameObjectControl.MutiGirlController;
using Il2CppGameCore.GameObjectLogics.GameObjectManager._2026FoolActivity;

namespace muse_dash_test
{
    /// <summary>
    /// 일반 샌드백(<c>04yy</c>) 및 보스 샌드백(<c>0113</c>·<c>0114</c>) 연타 시,
    /// 캐릭터의 <c>char_multihit_start</c> 대신 공식 동시치기 액션 키인 <c>char_bighit</c>
    /// (<c>double_hit_1</c> / <c>double_hit_2</c>)를 재생합니다.
    ///
    /// <para><b>격리 설계 (일반·공중 노트 모션 무영향):</b></para>
    /// <list type="bullet">
    /// <item><description><c>SpineActionController.Play</c>/<c>PlayByKey</c>, 캐릭터 <c>actionData</c>,
    /// <c>GirlActionController.Attack*</c> 등 공용 경로는 전혀 건드리지 않습니다.</description></item>
    /// <item><description>샌드백 전용 진입점인 <c>MultHitEnemyController.OnCharacterOneHit</c>과
    /// 린&amp;렌 전용 <c>MultiGirlActionController.ActionMultiHits</c> 두 곳만 가로챕니다.</description></item>
    /// </list>
    /// </summary>
    [HarmonyPatch(typeof(MultHitEnemyController), nameof(MultHitEnemyController.OnCharacterOneHit))]
    public static class MultHitEnemyController_OnCharacterOneHit_DoubleMotion_Patch
    {
        private const string DoubleHitActionKey = "char_bighit";

        public static bool Prefix()
        {
            try
            {
                return HandleOnCharacterOneHit();
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce(
                    "SandbagDoubleMotion.OnCharacterOneHit",
                    $"[SandbagDoubleMotion] OnCharacterOneHit 예외(원본 폴백): {ex.GetType().Name}: {ex.Message}");
                return true;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool HandleOnCharacterOneHit()
        {
            if (!ModConfig.EnableSandbagDoubleMotion)
            {
                return true;
            }

            // 린&렌은 MultiGirlActionController.ActionMultiHits 패치가 따로 처리합니다.
            if (SkillManager.CheckIsRinLen())
            {
                return true;
            }

            // 만우절 2인 플레이 모드는 원본 흐름을 그대로 유지합니다.
            if (DoublePlayGameManager.CheckIsDoublePlayGame())
            {
                return true;
            }

            SpineActionController.Play(DoubleHitActionKey, -1, 0f, true);
            ModLogger.Verbose("[SandbagDoubleMotion] char_multihit_start -> char_bighit");
            return false;
        }
    }

    /// <summary>
    /// 린&amp;렌(<c>MultiGirlActionController</c>) 전용 샌드백 연타 모션을 <c>char_bighit</c>로 치환합니다.
    /// </summary>
    [HarmonyPatch(typeof(MultiGirlActionController), "ActionMultiHits", new Type[] { typeof(int) })]
    public static class MultiGirlActionController_ActionMultiHits_DoubleMotion_Patch
    {
        private const string DoubleHitActionKey = "char_bighit";

        public static bool Prefix(MultiGirlActionController __instance)
        {
            try
            {
                return HandleActionMultiHits(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce(
                    "SandbagDoubleMotion.ActionMultiHits",
                    $"[SandbagDoubleMotion] ActionMultiHits 예외(원본 폴백): {ex.GetType().Name}: {ex.Message}");
                return true;
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool HandleActionMultiHits(MultiGirlActionController instance)
        {
            if (!ModConfig.EnableSandbagDoubleMotion) return true;
            if (instance == null) return true;
            var go = instance.gameObject;
            var sac = instance.spineActionCtrl;
            if (go == null || sac == null) return true;

            SpineActionController.CustomPlay(
                DoubleHitActionKey,
                go,
                sac,
                instance.animator,
                0f,
                true,
                null,
                true);
            ModLogger.Verbose("[SandbagDoubleMotion] (RinLen) char_multihit_start -> char_bighit");
            return false;
        }
    }
}
