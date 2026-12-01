using Il2CppFormulaBase;

namespace muse_dash_test.LogicTests
{
    internal static class ManifestAndOffsetTests
    {
        public static void FirstSeparatorPreservesAllRemainingSeparators()
        {
            foreach (string separator in new[] { "=", ":", "：" })
            {
                Assert.True(HwaManifestLoader.TryParseManifestLine($"곡제목 {separator} Re:Zero：A=B // 주석", out var key, out var value));
                Assert.Equal("곡제목", key);
                Assert.Equal("Re:Zero：A=B", value);
            }
        }

        public static void CustomTitleAliasesPreserveHostSong()
        {
            foreach (string alias in new[] { "커스텀 곡 이름", "커스텀 곡명", "custom song name", "커스텀 곡제목", "custom title" })
            {
                var manifest = new HwaManifest();
                HwaManifestLoader.ApplyManifestValue(manifest, "가져올곡", "원본");
                Assert.True(HwaManifestLoader.TryParseManifestLine($"{alias} = Re:Zero", out var key, out var value));
                HwaManifestLoader.ApplyManifestValue(manifest, key, value);
                Assert.Equal("원본", manifest.Title);
                Assert.Equal("Re:Zero", manifest.CustomTitle);
            }
        }

        public static void ChristmasSceneOptionParsesWithoutStealingOtherKeys()
        {
            foreach (string alias in new[] { "크리스마스 배경", "크리스마스", "크리스마스 활성화", "christmas scene", "xmas" })
            {
                var manifest = new HwaManifest();
                Assert.True(HwaManifestLoader.TryParseManifestLine($"{alias} = 활성화", out var key, out var value));
                HwaManifestLoader.ApplyManifestValue(manifest, key, value);
                Assert.Equal(true, manifest.ChristmasScene);
                Assert.Equal(null, manifest.Scene);
            }

            // 실제 사용 중인 info.txt 줄(2026-11-11): 값이 true여도 켜집니다. 노트 스킨도 이 값으로 곡을 고릅니다.
            var userLine = new HwaManifest();
            Assert.True(HwaManifestLoader.TryParseManifestLine("크리스마스 활성화 = true", out var userKey, out var userValue));
            HwaManifestLoader.ApplyManifestValue(userLine, userKey, userValue);
            Assert.Equal(true, userLine.ChristmasScene);

            var off = new HwaManifest();
            HwaManifestLoader.ApplyManifestValue(off, "크리스마스 배경", "비활성화");
            Assert.Equal(false, off.ChristmasScene);

            var other = new HwaManifest();
            HwaManifestLoader.ApplyManifestValue(other, "씬번호", "5");
            HwaManifestLoader.ApplyManifestValue(other, "커스텀 곡 고스트 노트 보이기", "활성화");
            Assert.Equal(null, other.ChristmasScene);
            Assert.Equal(5, other.Scene);
        }

        public static void CommentsAndInvalidLinesRemainIgnored()
        {
            foreach (string line in new[] { "", "// offset: 1", "제목", "= 값", "offset=" })
                Assert.False(HwaManifestLoader.TryParseManifestLine(line, out _, out _));
            Assert.True(HwaManifestLoader.TryParseManifestLine("곡제목 = https://example.com/a:b", out _, out var value));
            Assert.Equal("https://example.com/a:b", value);
        }

        public static void BothOffsetHooksKeepLegacyAbsoluteOffset()
        {
            try
            {
                CustomPlaySession.Current.SelectedMusicUid = "1999-1";
                HwaResourceManager.Manifest = new HwaManifest { Offset = -0.05123 };
                foreach (var hook in Hooks())
                {
                    var stage = new StageBattleComponent { offset = -0.1f };
                    hook(stage);
                    Assert.Equal(-0.05123f, stage.offset);
                    stage.offset = 0f; // 게임 원본이 새 보정값을 계산한 이후의 Postfix 입력
                    hook(stage);
                    Assert.Equal(-0.05123f, stage.offset);
                    stage.offset = 0.1f;
                    hook(stage);
                    Assert.Equal(-0.05123f, stage.offset);
                }
            }
            finally { Reset(); }
        }

        public static void MissingOffsetAndOfficialSongsRemainUnchanged()
        {
            try
            {
                foreach (var hook in Hooks())
                {
                    foreach (var manifest in new[] { null, new HwaManifest() })
                    {
                        CustomPlaySession.Current.SelectedMusicUid = "1999-1";
                        HwaResourceManager.Manifest = manifest;
                        var stage = new StageBattleComponent { offset = -0.1f };
                        hook(stage);
                        Assert.Equal(-0.1f, stage.offset);
                    }
                    CustomPlaySession.Current.SelectedMusicUid = "0-0";
                    HwaResourceManager.Manifest = new HwaManifest { Offset = 0.5 };
                    var official = new StageBattleComponent { offset = -0.1f };
                    hook(official);
                    Assert.Equal(-0.1f, official.offset);
                }
            }
            finally { Reset(); }
        }

        public static void ExpensiveUidLookupIsNotRepeatedForEveryHookCall()
        {
            try
            {
                // 세션이 곡을 모르는 상태여야 폴백(비싼 리플렉션 조회)이 돕니다.
                CustomPlaySession.Current.SelectedMusicUid = null;
                CustomPlaySession.Current.LastClickedMusicUid = null;
                PnlStagePatchHelper.StubUid = "1999-1";
                HwaResourceManager.Manifest = new HwaManifest { Offset = -0.02 };
                OffsetHookPatches.ResetUidCache();
                PnlStagePatchHelper.CallCount = 0;

                var stage = new StageBattleComponent { offset = 0f };
                for (int i = 0; i < 20; i++)
                {
                    OffsetHookPatches.PostfixFixedOffset(stage);
                }

                // 훅을 20번 불러도 비싼 조회가 20번 돌지는 않습니다.
                // (캐시 창이 100ms라 과부하된 CI 러너에서 몇 번 더 도는 것까지는 허용하되, 매 호출 반복은 차단합니다.)
                Assert.True(PnlStagePatchHelper.CallCount <= 5, $"비싼 UID 조회가 {PnlStagePatchHelper.CallCount}번 돌았습니다.");
                // 캐시를 써도 주입 결과는 그대로여야 합니다.
                Assert.Equal(-0.02f, stage.offset);

                // 씬이 바뀌면 시간 만료를 기다리지 않고 바로 다시 조회해야 합니다.
                int before = PnlStagePatchHelper.CallCount;
                OffsetHookPatches.ResetUidCache();
                OffsetHookPatches.PostfixFixedOffset(stage);
                Assert.True(PnlStagePatchHelper.CallCount == before + 1,
                    $"캐시를 버린 뒤 조회가 {PnlStagePatchHelper.CallCount - before}번 돌았습니다.");
            }
            finally { Reset(); }
        }

        public static void OffsetHooksSkipWhenCustomChartDisabled()
        {
            try
            {
                ModConfig.EnableCustomChart = false;
                CustomPlaySession.Current.SelectedMusicUid = "1999-1";
                CustomPlaySession.Current.ShouldApplyExperimentChart = true;
                HwaResourceManager.Manifest = new HwaManifest { Offset = -0.05 };
                foreach (var hook in Hooks())
                {
                    var stage = new StageBattleComponent { offset = -0.1f };
                    hook(stage);
                    Assert.Equal(-0.1f, stage.offset);
                }
            }
            finally { Reset(); }
        }

        public static void OffsetHooksApplyForRegisteredHostWhenExperimentChartEnabled()
        {
            try
            {
                ModConfig.EnableCustomChart = true;
                CustomPlaySession.Current.SelectedMusicUid = "0-4";
                CustomPlaySession.Current.ShouldApplyExperimentChart = true;
                HwaResourceManager.Manifest = new HwaManifest { Offset = -0.075 };
                foreach (var hook in Hooks())
                {
                    var stage = new StageBattleComponent { offset = -0.1f };
                    hook(stage);
                    Assert.Equal(-0.075f, stage.offset);
                }
            }
            finally { Reset(); }
        }

        public static void DelayHookOverridesCustomDelayAndCachesDecimal()
        {
            try
            {
                CustomPlaySession.Current.SelectedMusicUid = "1999-1";
                HwaResourceManager.Manifest = new HwaManifest { Delay = -0.575123 };
                var info = new Il2CppAssets.Scripts.Database.DBStageInfo();

                var first = (Il2CppSystem.Decimal)0.0;
                OffsetHookPatches.PostfixGetDelay(info, ref first);
                Assert.Equal(-0.575123, first.Value);

                var second = (Il2CppSystem.Decimal)0.0;
                OffsetHookPatches.PostfixGetDelay(info, ref second);
                Assert.Same(first, second, "같은 Delay 값에서는 캐시된 Il2CppSystem.Decimal 인스턴스를 재사용해야 합니다.");

                OffsetHookPatches.ResetUidCache();
                var afterReset = (Il2CppSystem.Decimal)0.0;
                OffsetHookPatches.PostfixGetDelay(info, ref afterReset);
                Assert.Equal(-0.575123, afterReset.Value);

                // 공식 곡 및 비활성 설정에서는 원본 결과 유지
                CustomPlaySession.Current.SelectedMusicUid = "0-0";
                var official = (Il2CppSystem.Decimal)0.25;
                OffsetHookPatches.PostfixGetDelay(info, ref official);
                Assert.Equal(0.25, official.Value);

                CustomPlaySession.Current.SelectedMusicUid = "1999-1";
                ModConfig.EnableCustomChart = false;
                var disabled = (Il2CppSystem.Decimal)0.25;
                OffsetHookPatches.PostfixGetDelay(info, ref disabled);
                Assert.Equal(0.25, disabled.Value);
            }
            finally { Reset(); }
        }

        public static void LoadHwaManifest_PrefersInfoTxtAndRequiresHostIdentity()
        {
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "md_manifest_test_" + System.Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(tempDir);
            try
            {
                // 핵심 숙주 키(가져올곡/곡제목/아티스트)가 모두 비어 있으면 null
                string infoPath = System.IO.Path.Combine(tempDir, "info.txt");
                System.IO.File.WriteAllText(infoPath, "커스텀곡제목 = 테스트\n씬번호 = 5\n");
                Assert.Null(HwaManifestLoader.LoadHwaManifest(tempDir));

                // info.txt가 info1.txt(및 하위 폴더 txt)보다 우선이며, uid와 가져올곡(Title) 매핑 확인
                string info1Path = System.IO.Path.Combine(tempDir, "info1.txt");
                System.IO.File.WriteAllText(info1Path, "uid = 0-1\n가져올곡 = 차순위숙주\n커스텀곡제목 = 차순위\n");
                System.IO.File.WriteAllText(infoPath, "uid = 0-0\n가져올곡 = 최우선숙주\n커스텀곡제목 = 최우선\n");

                var loaded = HwaManifestLoader.LoadHwaManifest(tempDir);
                Assert.NotNull(loaded);
                Assert.Equal("0-0", loaded.Uid);
                Assert.Equal("최우선숙주", loaded.Title);
                Assert.Equal("최우선", loaded.CustomTitle);
            }
            finally
            {
                try { if (System.IO.Directory.Exists(tempDir)) System.IO.Directory.Delete(tempDir, true); }
                catch (System.IO.IOException) { }
            }
        }

        public static void LoadHwaManifest_PrefersRootOverAlphabeticallyEarlierSubfolderAndParsesCustomArtistAndRejectsNonFinite()
        {
            string tempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "md_manifest_depth_" + System.Guid.NewGuid().ToString("N"));
            string subDir = System.IO.Path.Combine(tempDir, "a_backup");
            System.IO.Directory.CreateDirectory(subDir);
            try
            {
                // 하위 폴더(a_backup/info.txt)가 알파벳순으로 앞서도 루트 info.txt가 우선 선택돼야 합니다.
                System.IO.File.WriteAllText(System.IO.Path.Combine(subDir, "info.txt"), "uid = 0-1\n가져올곡 = 백업곡\n");
                System.IO.File.WriteAllText(System.IO.Path.Combine(tempDir, "info.txt"),
                    "uid = 0-2\n가져올곡 = 루트곡\n커스텀 곡 아티스트 = 테스트아티스트\ndelay = NaN\noffset = Infinity\n");

                var loaded = HwaManifestLoader.LoadHwaManifest(tempDir);
                Assert.NotNull(loaded);
                Assert.Equal("0-2", loaded.Uid);
                Assert.Equal("루트곡", loaded.Title);
                Assert.Equal("테스트아티스트", loaded.CustomArtist);
                Assert.Null(loaded.Delay);
                Assert.Null(loaded.Offset);
            }
            finally
            {
                try { if (System.IO.Directory.Exists(tempDir)) System.IO.Directory.Delete(tempDir, true); }
                catch (System.IO.IOException) { }
            }
        }

        private static Action<StageBattleComponent>[] Hooks() => new Action<StageBattleComponent>[]
        {
            OffsetHookPatches.PostfixFixedOffset,
            stage => OffsetHookPatches.PostfixFixedMusicOffset(stage, null)
        };

        private static void Reset()
        {
            ModConfig.EnableCustomChart = true;
            CustomPlaySession.Current.SelectedMusicUid = null;
            CustomPlaySession.Current.LastClickedMusicUid = null;
            CustomPlaySession.Current.ShouldApplyExperimentChart = false;
            HwaResourceManager.Manifest = null;
            PnlStagePatchHelper.StubUid = null;
            PnlStagePatchHelper.CallCount = 0;
            OffsetHookPatches.ResetUidCache();
        }
    }
}
