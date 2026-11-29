using System;

namespace muse_dash_test
{
    /// <summary>
    /// 커스텀 곡의 정확도(TrueAccuracy / TrueAccuracyNew)를 계산하는 순수 수식 헬퍼입니다.
    /// 게임 객체(<c>TaskStageTarget</c>)와 분리해 로직 테스트에서 직접 검증할 수 있도록 둡니다.
    /// </summary>
    public static class AccuracyMath
    {
        /// <summary>
        /// 판정 수를 게임 객체에서 읽지 못했을 때 쓰는 표식입니다(<c>ModReflection.GetInt</c>의 fallback).
        /// <para>0으로 물러나면 안 됩니다. 업데이트로 <c>m_GreatResult</c>/<c>m_MissResult</c> 이름이 바뀐 날
        /// Great 0·Miss 0으로 읽혀 모든 풀콤보가 ALL PERFECT로 오판되고(배너·효과음 뮤트·기록 배지), 기록에도 AP가 남습니다.</para>
        /// </summary>
        public const int UnreadableJudgeCount = -1;

        /// <summary>
        /// ALL PERFECT(풀콤보 + Great 0 + Miss 0)인지 판정합니다. 읽지 못한 판정 수(<see cref="UnreadableJudgeCount"/>)는 AP가 아닙니다.
        /// 승리 배너(<c>APModPatch.VictoryBanner</c>), 효과음 뮤트(<c>AllPerfectSound</c>), 기록 저장이 모두 이 한 곳을 씁니다.
        /// </summary>
        public static bool IsAllPerfect(bool isFullCombo, int great, int miss)
        {
            return isFullCombo && great == 0 && miss == 0;
        }

        /// <summary>읽지 못한 판정 수(음수)를 기록용 0으로 바꿉니다. AP 판정에는 원래 값을 쓰십시오(<see cref="IsAllPerfect"/>).</summary>
        public static int CountForRecord(int judgeCount)
        {
            return judgeCount < 0 ? 0 : judgeCount;
        }

        public static float ComputeTrueAccuracy(int perfect, int great, int miss, int totalStandard)
        {
            if (totalStandard > 0)
            {
                float numerator = perfect + great * 0.5f;
                return Math.Min(1.0f, numerator / totalStandard);
            }

            float total = perfect + great + miss;
            if (total > 0f)
            {
                return (perfect + great * 0.5f) / total;
            }
            return 1.0f;
        }

        public static float ComputeTrueAccuracyNew(
            int perfect, int great, int miss,
            int jumpOver, int energy, int musicCount,
            int totalStandard, int totalGears, int totalHearts, int totalBlueNotes)
        {
            int denominator = totalStandard + totalGears + totalHearts + totalBlueNotes;
            if (denominator > 0)
            {
                float numerator = perfect + (great * 0.5f) + jumpOver + energy + musicCount;
                return Math.Min(1.0f, numerator / denominator);
            }

            float total = perfect + great + miss;
            if (total > 0f)
            {
                return (perfect + great * 0.5f) / total;
            }
            return 1.0f;
        }
    }
}
