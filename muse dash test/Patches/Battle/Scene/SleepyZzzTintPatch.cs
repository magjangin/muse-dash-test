using System;
using System.Runtime.CompilerServices;
using Il2Cpp;
using UnityEngine;

namespace muse_dash_test
{
    // === 수면 린 직접 플레이 표시: zzz 이펙트를 빨간색으로 ===
    // config.txt의 '오토플레이'가 꺼져 있어 수면 린 강제 오토플레이를 해제한 판(DBSkill_SetAutoPlay_Patch)에서만
    // 캐릭터 머리 위 zzz 파티클의 시작 색을 빨간색으로 바꿉니다.
    //
    // 대상: 캐릭터 프리팹(sleepy_girl_battle 등)에 직접 붙은 자식 'ParSleepySkill' → 'ParSleep'.
    //   AttackEffectManager.sleepSkillEffect(fx_sleep_skill)는 화면의 zzz가 아니었습니다(2026-12-08 실측, 막다른 길 참고).
    //
    // 순서: SkillManager.Apply(판 시작 스킬 적용, 여기서 표시 초기화) → SleepSkill.Apply(오토 해제, 표시 켬)
    //   → 캐릭터 SpineActionController.Init(여기서 칠함, 실측상 해제 약 2초 뒤).
    //   캐릭터 훅은 SkinInjectPatches의 기존 Init/OnControllerStart Postfix에 얹었습니다.
    //   (같은 메서드에 별도 패치 클래스를 붙이면 그쪽 Postfix가 실행되지 않았던 기록이 있습니다.)
    //   캐릭터는 판마다 새로 생성되므로 원래 색 복원은 필요 없습니다.
    internal static class SleepyZzzTint
    {
        internal const string ZzzChildName = "ParSleepySkill";
        internal static readonly Color ManualPlayColor = new Color(1f, 0.15f, 0.15f, 1f);

        private static bool s_SuppressedThisBattle;
        private static bool s_LoggedThisBattle;

        /// <summary>판 시작 스킬 적용(SkillManager.Apply) 직전에 부릅니다.</summary>
        internal static void OnStageSkillApplyStart()
        {
            s_SuppressedThisBattle = false;
            s_LoggedThisBattle = false;
        }

        /// <summary>수면 린 강제 오토플레이를 해제했을 때 부릅니다.</summary>
        internal static void OnAutoPlaySuppressed()
        {
            s_SuppressedThisBattle = true;
        }

        /// <summary>SpineActionController.Init / OnControllerStart Postfix에서 부릅니다. 노트마다 불리므로 표시가 꺼져 있으면 바로 끝냅니다.</summary>
        internal static void OnSpineController(SpineActionController sac)
        {
            if (!s_SuppressedThisBattle || sac == null) return;
            try
            {
                TintCore(sac);
            }
            catch (Exception ex)
            {
                // 노트마다 불리는 자리라, 게임 업데이트로 파티클 API·자식 이름이 바뀌어 던지기 시작하면
                // 예전에는 판 내내 노트 수만큼 Error가 찍혔습니다. 이번 판은 칠하기를 포기하고 한 번만 남깁니다(다음 판에서 다시 시도).
                s_SuppressedThisBattle = false;
                ModLogger.ErrorOnce("SleepyZzzTint.PlayByKey", "[SleepyZzzTint] zzz 색 적용 예외(이번 판은 원래 색으로 둡니다)", ex);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TintCore(SpineActionController sac)
        {
            var tr = sac.transform;
            if (tr == null) return;
            var zzz = tr.Find(ZzzChildName);
            if (zzz == null) return;

            var systems = zzz.GetComponentsInChildren<ParticleSystem>(true);
            if (systems == null || systems.Length == 0) return;

            int count = 0;
            foreach (var ps in systems)
            {
                if (ps == null) continue;
                var main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(ManualPlayColor);
                // 이미 떠 있는 입자는 예전 색이므로 비웁니다(다음 입자부터 빨간색).
                ps.Clear(false);
                count++;
            }

            // 본체를 칠했으면 이번 판은 끝입니다(고스트·그림자 프리팹에는 zzz가 없습니다).
            // 이후 노트마다 불리는 Init/OnControllerStart에서는 첫 줄에서 바로 반환됩니다.
            s_SuppressedThisBattle = false;

            if (!s_LoggedThisBattle)
            {
                s_LoggedThisBattle = true;
                ModLogger.Msg($"[SleepyZzzTint] 수면 린 직접 플레이: zzz 이펙트를 빨간색으로 바꿨습니다 ({sac.gameObject.name}, 파티클 {count}개).");
            }
        }
    }
}
