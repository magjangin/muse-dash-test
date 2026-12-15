using System;

namespace muse_dash_test
{
    /// <summary>
    /// uid에서 공식 노트 프리팹 이름을 만듭니다. 게임 <c>notedata</c> 번들(6.7.0)의 <c>prefab_name</c>과
    /// 대조한 규칙입니다(docs/guides/NOTE_REFERENCE.md 5절).
    /// </summary>
    public static class BmsPrefabNames
    {
        /// <param name="motionGroup">"yy" 묶음(0 지상 기본 ~ 5 공중 Down). 읽을 수 없으면 -1.</param>
        /// <param name="variant">이름 끝자리(노트 속도).</param>
        public static string Build(string uid, int pathway, int motionGroup, string variant)
        {
            if (string.IsNullOrEmpty(uid) || uid.Length < 6)
            {
                return uid;
            }

            // 00 씬(하트·음표·기믹)은 계열 자리가 겹쳐도 아래 몬스터 계열 규칙을 타지 않습니다.
            bool isSceneNote = !uid.StartsWith("00", StringComparison.Ordinal);
            string xx = isSceneNote ? uid.Substring(2, 2) : string.Empty;
            string lane = pathway == 1 ? "air" : "road";
            bool secondGroup = motionGroup == 2 || motionGroup == 3; // yy 07~12
            bool thirdGroup = motionGroup == 4 || motionGroup == 5;  // yy 13~18

            switch (xx)
            {
                case "04" when motionGroup == 0 || motionGroup == 1:
                    // 샌드백은 road/air 조각이 없습니다. 010401_nor_1, 010404_down_1
                    return $"{uid}_{(motionGroup == 1 ? "down" : "nor")}_{variant}";

                case "09" when motionGroup >= 0:
                    // 보스 톱니의 07~12는 상승·하강이 아니라 두 번째 톱니 계열입니다. 010907_road_2_nor_1
                    return $"{uid}_{lane}_{(secondGroup ? "2" : "1")}_nor_{variant}";

                case "03":
                    return $"{uid}_{lane}_{(thirdGroup ? "up" : "nor")}_{variant}";

                case "15":
                    // 해머는 01~06이 하강, 07~12가 상승입니다.
                    return $"{uid}_{lane}_{(secondGroup ? "up" : "down")}_{variant}";

                case "16":
                    // 라이더는 해머의 반대입니다.
                    return $"{uid}_{lane}_{(secondGroup ? "down" : "up")}_{variant}";

                default:
                    return $"{uid}_{lane}_{(secondGroup ? "up" : thirdGroup ? "down" : "nor")}_{variant}";
            }
        }
    }
}
