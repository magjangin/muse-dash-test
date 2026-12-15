namespace muse_dash_test.LogicTests
{
    // BmsPrefabNames: uid → 공식 프리팹 이름. 기대값은 게임 notedata의 prefab_name입니다.
    public static class BmsPrefabNamesTests
    {
        private static string Build(string uid)
        {
            int group = DBStageInfo_SetRuntimeMusicData_Patch.UidCode.MotionGroup(uid);
            int speed = DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Speed(uid);
            return BmsPrefabNames.Build(uid, group % 2 == 1 ? 1 : 0, group, speed.ToString());
        }

        public static void Build_NamesNormalMonstersByMotionGroup()
        {
            Assert.Equal("051001_road_nor_1", Build("051001"));
            Assert.Equal("051004_air_nor_1", Build("051004"));
            Assert.Equal("051008_road_up_2", Build("051008"));
            Assert.Equal("051018_air_down_3", Build("051018"));
        }

        public static void Build_NamesSandbagsWithoutLaneSegment()
        {
            Assert.Equal("010401_nor_1", Build("010401"));
            Assert.Equal("050403_nor_3", Build("050403"));
            Assert.Equal("050404_down_1", Build("050404"));
            Assert.Equal("120406_down_3", Build("120406"));
        }

        public static void Build_NamesBossGearsWithFamilyNumber()
        {
            Assert.Equal("010901_road_1_nor_1", Build("010901"));
            Assert.Equal("010906_air_1_nor_3", Build("010906"));
            Assert.Equal("090908_road_2_nor_2", Build("090908"));
            Assert.Equal("090911_air_2_nor_2", Build("090911"));
            Assert.Equal("010913_road_1_nor_1", Build("010913"));
        }

        public static void Build_ReversesHammerAndRiderDirectionForSecondGroup()
        {
            Assert.Equal("011501_road_down_1", Build("011501"));
            Assert.Equal("011507_road_up_1", Build("011507"));
            Assert.Equal("121512_air_up_3", Build("121512"));
            Assert.Equal("011601_road_up_1", Build("011601"));
            Assert.Equal("011607_road_down_1", Build("011607"));
            Assert.Equal("121612_air_down_3", Build("121612"));
        }

        public static void Build_NamesGearVariants()
        {
            Assert.Equal("050301_road_nor_1", Build("050301"));
            Assert.Equal("080308_road_nor_2", Build("080308"));
            Assert.Equal("080318_air_up_3", Build("080318"));
        }

        public static void Build_LeavesZeroSceneNotesOnTheDefaultRule()
        {
            // 000301(음표)은 계열 자리가 "03"이지만 톱니 규칙을 타지 않습니다.
            Assert.Equal("000301_road_nor_1", Build("000301"));
            Assert.Equal("000306_air_nor_3", Build("000306"));
        }

        // 기존 커스텀 채보의 씬 07·08 보스 WAV는 다른 씬과 같은 번호를 씁니다(게임 공식 번호와 다름).
        public static void ParseWavName_KeepsSameBossNumbersOnScenesSevenAndEight()
        {
            Assert.Equal("boss_far_atk_1_start", BmsWavParser.ParseWavName("070107_7번 씬 보스 원거리1 액션 시작_dt0.wav").BossAction);
            Assert.Equal("boss_far_atk_1_end", BmsWavParser.ParseWavName("080108_8번 씬 보스 원거리1 액션 끝_dt0.wav").BossAction);
            Assert.Equal("boss_far_atk_2_start", BmsWavParser.ParseWavName("080109_8번 씬 보스 원거리2 액션 시작_dt0.wav").BossAction);
            Assert.Equal("boss_far_atk_2_end", BmsWavParser.ParseWavName("070110_7번 씬 보스 원거리2 액션 끝_dt0.wav").BossAction);
        }
    }
}
