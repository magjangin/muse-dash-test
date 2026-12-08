using HarmonyLib;
using System;
using System.Runtime.CompilerServices;
using Il2CppAssets.Scripts.GameCore.GameObjectLogics.GameObjectManager;
using Il2CppAssets.Scripts.UI.Panels;
using UnityEngine;

namespace muse_dash_test
{
    // === 수면 린 직접 플레이 표시: zzz 이펙트를 빨간색으로 ===
    // config.txt의 '오토플레이'가 꺼져 있어 수면 린 강제 오토플레이를 해제한 판(DBSkill_SetAutoPlay_Patch)에서만
    // 머리 위 zzz 파티클(fx_sleep_skill → ParSleep, 동방 변형 포함)의 시작 색을 빨간색으로 바꿉니다.
    //
    // 순서 무관 설계:
    //   AttackEffectManager.InitAttackSkillFx(이펙트 생성, BattleRoleAttributeComponent에서 호출)와
    //   SkillManager.Apply(수면 린 강제 오토 해제)의 앞뒤가 정해져 있지 않습니다.
    //   - 해제 시점에 이펙트가 이미 있으면 바로 칠합니다.
    //   - 아직 없으면 '칠할 예정'으로 표시하고 생성 직후(InitAttackSkillFx Postfix) 칠합니다.
    //   - 표시는 PnlBattle.GameStart(두 작업이 모두 끝난 뒤)에서 비워 다음 판으로 새지 않게 합니다.
    //   이펙트는 판마다 새로 Instantiate되므로 원래 색 복원은 필요 없습니다.
    internal static class SleepyZzzTint
    {
        internal static readonly Color ManualPlayColor = new Color(1f, 0.15f, 0.15f, 1f);

        private static bool s_Pending;

        /// <summary>수면 린 강제 오토플레이를 해제했을 때 부릅니다.</summary>
        internal static void OnAutoPlaySuppressed()
        {
            s_Pending = true;
            try
            {
                var mgr = AttackEffectManager.instance;
                if (mgr != null && TryTint(mgr.sleepSkillEffect, "해제 시점"))
                {
                    s_Pending = false;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[SleepyZzzTint] 해제 시점 색 적용 예외: {ex.Message}");
            }
        }

        internal static void OnEffectsCreated(AttackEffectManager mgr)
        {
            if (!s_Pending || mgr == null) return;
            if (TryTint(mgr.sleepSkillEffect, "이펙트 생성 직후"))
            {
                s_Pending = false;
            }
        }

        internal static void OnBattleStart()
        {
            if (s_Pending)
            {
                ModLogger.Verbose("[SleepyZzzTint] 배틀 시작까지 zzz 이펙트를 찾지 못해 색을 바꾸지 않았습니다.");
            }
            s_Pending = false;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool TryTint(GameObject effect, string when)
        {
            if (effect == null) return false;

            var systems = effect.GetComponentsInChildren<ParticleSystem>(true);
            if (systems == null || systems.Length == 0) return false;

            int count = 0;
            foreach (var ps in systems)
            {
                if (ps == null) continue;
                var main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(ManualPlayColor);
                // 이미 떠 있는 입자는 예전 색이므로 비우고 다시 뿜게 합니다(재생 중이던 것만).
                if (ps.isPlaying)
                {
                    ps.Clear(false);
                }
                count++;
            }

            ModLogger.Msg($"[SleepyZzzTint] 수면 린 직접 플레이: zzz 이펙트를 빨간색으로 바꿨습니다 ({effect.name}, 파티클 {count}개, {when}).");
            return true;
        }
    }

    [HarmonyPatch(typeof(AttackEffectManager), nameof(AttackEffectManager.InitAttackSkillFx))]
    public class AttackEffectManager_InitAttackSkillFx_SleepyTint_Patch
    {
        public static bool Prepare() => ModConfig.EnableAutoPlay;

        public static void Postfix(AttackEffectManager __instance)
        {
            try
            {
                SleepyZzzTint.OnEffectsCreated(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[AttackEffectManager.InitAttackSkillFx.Postfix] zzz 색 적용 예외: {ex.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(PnlBattle), nameof(PnlBattle.GameStart), new Type[0])]
    public class PnlBattle_GameStart_SleepyTint_Patch
    {
        public static bool Prepare() => ModConfig.EnableAutoPlay;

        public static void Postfix()
        {
            try
            {
                SleepyZzzTint.OnBattleStart();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[PnlBattle.GameStart.SleepyTint.Postfix] 예외: {ex.Message}");
            }
        }
    }
}
