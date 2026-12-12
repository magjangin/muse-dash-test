using System;
using System.Collections.Generic;
using System.IO;

namespace muse_dash_test.LogicTests
{
    public static class CoreAndHelperRulesTests
    {
        public static void CustomContentIds_DistinguishesAlbumAndVirtualSongs()
        {
            Assert.Equal("1999-1", CustomContentIds.CreateVirtualSongUid(0));
            Assert.Equal("1999-2", CustomContentIds.CreateVirtualSongUid(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CustomContentIds.CreateVirtualSongUid(-1));
            Assert.True(CustomContentIds.IsVirtualSong("1999-1"));
            Assert.True(CustomContentIds.IsVirtualSong("1999-42"));
            Assert.False(CustomContentIds.IsVirtualSong(CustomContentIds.AlbumUid));
            Assert.False(CustomContentIds.IsVirtualSong("0-0"));
            Assert.False(CustomContentIds.IsVirtualSong(null));

            Assert.True(CustomContentIds.IsVirtualContent(CustomContentIds.AlbumUid));
            Assert.True(CustomContentIds.IsVirtualContent("1999-1"));
            Assert.False(CustomContentIds.IsVirtualContent("0-0"));
        }

        public static void ScenePatchHelpers_DetectsGhostUidAndFormatsZzCounts()
        {
            Assert.True(ScenePatchHelpers.IsSixDigitUid("051701"));
            Assert.False(ScenePatchHelpers.IsSixDigitUid("05170"));
            Assert.False(ScenePatchHelpers.IsSixDigitUid("05170A"));
            Assert.False(ScenePatchHelpers.IsSixDigitUid(null));

            Assert.True(ScenePatchHelpers.IsGhostNoteUid("051701"));
            Assert.False(ScenePatchHelpers.IsGhostNoteUid("051001"));
            Assert.False(ScenePatchHelpers.IsGhostNoteUid("17"));

            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            ScenePatchHelpers.CountZz(counts, "051001");
            ScenePatchHelpers.CountZz(counts, "020401");
            ScenePatchHelpers.CountZz(counts, "051704");
            ScenePatchHelpers.CountZz(counts, "x");
            Assert.Equal("{02:1, 05:2}", ScenePatchHelpers.FormatZzCounts(counts));
            Assert.Equal("{}", ScenePatchHelpers.FormatZzCounts(null));
        }

        public static void SchemaUidCode_ParsesSpeedAndMotionWhileGuardingSceneAndBossUids()
        {
            Assert.Equal("05", DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Scene("051004"));
            Assert.Equal("10", DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Xx("051004"));
            Assert.Equal("04", DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Yy("051004"));
            Assert.Null(DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Yy("0510"));

            Assert.Equal(1, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Speed("051001"));
            Assert.Equal(2, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Speed("051005"));
            Assert.Equal(3, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Speed("051018"));
            Assert.Equal(0, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.MotionGroup("051001"));
            Assert.Equal(1, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.MotionGroup("051005"));
            Assert.Equal(5, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.MotionGroup("051018"));

            // 0004yy(씬 전환)와 xx=01(보스 동작)은 속도 코드가 아닙니다.
            Assert.Equal(0, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Speed("000402"));
            Assert.Equal(-1, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.MotionGroup("000402"));
            Assert.Equal(0, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Speed("050102"));
            Assert.Equal(0, DBStageInfo_SetRuntimeMusicData_Patch.UidCode.Speed("051019"));
        }

        public static void UnlockAllMasterGuard_CapturesOnlyFirstSessionValue()
        {
            try
            {
                UnlockAllMasterGuard.ResetForTests();
                Assert.False(UnlockAllMasterGuard.IsCaptured);
                Assert.False(UnlockAllMasterGuard.GetRestoreValue());

                UnlockAllMasterGuard.CaptureOnce(false);
                UnlockAllMasterGuard.CaptureOnce(true);
                Assert.True(UnlockAllMasterGuard.IsCaptured);
                Assert.False(UnlockAllMasterGuard.GetRestoreValue());

                UnlockAllMasterGuard.ResetForTests();
                UnlockAllMasterGuard.CaptureOnce(true);
                UnlockAllMasterGuard.CaptureOnce(false);
                Assert.True(UnlockAllMasterGuard.GetRestoreValue());
            }
            finally
            {
                UnlockAllMasterGuard.ResetForTests();
            }
        }

        public static void SafeAccess_ReturnsFallbackWhenNullOrThrowing()
        {
            Assert.Equal(42, SafeAccess.Get(() => 42, -1));
            Assert.Equal(-1, SafeAccess.Get<int>(null, -1));
            Assert.Equal("fallback", SafeAccess.Get<string>(() => throw new InvalidOperationException("boom"), "fallback", "unit-test"));
        }

        public static void ChartFingerprint_HashesOpenFilesAndInvalidatesOnChange()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "md_fp_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string bmsPath = Path.Combine(tempDir, "chart.bms");
            try
            {
                ChartFingerprint.ClearCache();
                Assert.Equal(ChartFingerprint.NoChart, ChartFingerprint.ForFile(null));
                Assert.Equal(ChartFingerprint.NoChart, ChartFingerprint.ForFile(bmsPath));

                File.WriteAllText(bmsPath, "#TITLE Test\n#00111:01\n");
                string fp1;
                using (var writerLock = new FileStream(bmsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete))
                {
                    fp1 = ChartFingerprint.ForFile(bmsPath);
                }
                Assert.NotNull(fp1);
                Assert.Equal(16, fp1.Length);
                Assert.Equal(fp1, ChartFingerprint.ForFile(bmsPath));

                File.WriteAllText(bmsPath, "#TITLE Test Modified Content Longer\n#00111:0102\n");
                string fp2 = ChartFingerprint.ForFile(bmsPath);
                Assert.NotNull(fp2);
                Assert.False(string.Equals(fp1, fp2, StringComparison.Ordinal));
            }
            finally
            {
                ChartFingerprint.ClearCache();
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true); }
                catch (IOException) { }
            }
        }

        public static void AssertEqual_FloatAndDoubleRejectNaNAndMismatchedInfinity()
        {
            Assert.Throws<AssertionException>(() => Assert.Equal(1.0f, float.NaN));
            Assert.Throws<AssertionException>(() => Assert.Equal(float.NaN, 1.0f));
            Assert.Throws<AssertionException>(() => Assert.Equal(1.0, double.NaN));
            Assert.Throws<AssertionException>(() => Assert.Equal(float.PositiveInfinity, float.NegativeInfinity));
            Assert.Equal(float.NaN, float.NaN);
            Assert.Equal(double.PositiveInfinity, double.PositiveInfinity);
        }

        public static void FeatureGuard_TripsCircuitBreakerAndRearmsOnSceneChange()
        {
            string feature = "UnitTest.Feature." + Guid.NewGuid().ToString("N");
            try
            {
                ModConfig.StubFeatureChecker = null;
                int runs = 0;
                for (int i = 0; i < 5; i++)
                {
                    bool ok = FeatureGuard.Run(feature, () =>
                    {
                        runs++;
                        throw new InvalidOperationException("boom");
                    }, maxConsecutiveFailures: 3);
                    Assert.False(ok);
                }

                // 3회 연속 실패에서 서킷 브레이커가 내려가 4·5회차는 본문을 실행하지 않아야 합니다.
                Assert.Equal(3, runs);

                // 씬 전환(RearmAll) 후에는 다시 1회 실행 기회를 얻고 성공하면 정상 복구됩니다.
                FeatureGuard.RearmAll();
                Assert.True(FeatureGuard.Run(feature, () => runs++, maxConsecutiveFailures: 3));
                Assert.Equal(4, runs);
            }
            finally
            {
                ModConfig.StubFeatureChecker = null;
            }
        }

        public static void EmbeddedResource_ExtractsTagIconHealsZeroByteAndPreservesCustomFile()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "md_embed_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                string iconPath = Path.Combine(tempDir, EmbeddedResource.TagIconFileName);
                Assert.True(EmbeddedResource.EnsureTagIcon(tempDir));
                Assert.True(File.Exists(iconPath));
                long extractedSize = new FileInfo(iconPath).Length;
                Assert.True(extractedSize > 64, "추출된 tag_icon.png 크기가 비정상입니다.");

                // 사용자가 직접 바꾼 비어 있지 않은 아이콘 파일은 덮어쓰지 않고 보존해야 합니다.
                byte[] customBytes = { 1, 2, 3, 4, 5 };
                File.WriteAllBytes(iconPath, customBytes);
                Assert.True(EmbeddedResource.EnsureTagIcon(tempDir));
                Assert.Equal(5, (int)new FileInfo(iconPath).Length);

                // 반대로 이전 강제 종료 등으로 0바이트 빈 파일만 남은 경우에는 다시 추출해 복구해야 합니다.
                File.WriteAllBytes(iconPath, Array.Empty<byte>());
                Assert.True(EmbeddedResource.EnsureTagIcon(tempDir));
                Assert.Equal(extractedSize, new FileInfo(iconPath).Length);

                // 없는 내장 리소스 이름은 false를 돌려주고 찌꺼기 파일을 남기지 않습니다.
                string missingTarget = Path.Combine(tempDir, "missing.png");
                Assert.False(EmbeddedResource.EnsureExtracted("muse_dash_test.Resources.no_such_file.png", missingTarget));
                Assert.False(File.Exists(missingTarget));
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true); }
                catch (IOException) { }
            }
        }

        public static void ModLogMessageHandler_SkipsInterpolationExpressionsWhenLevelDisabled()
        {
            ModLogLevel prev = ModLogger.CurrentLogLevel;
            try
            {
                ModLogger.CurrentLogLevel = ModLogLevel.Error;
                int evaluated = 0;
                int Eval() { evaluated++; return 42; }

                // Disabled 레벨(Verbose/Msg)에서는 핸들러가 구멍 식을 평가조차 하지 않아야 합니다.
                ModLogger.Verbose($"disabled {Eval()}");
                ModLogger.Msg($"disabled {Eval()}");
                ModLogger.Warning($"disabled {Eval()}");
                Assert.Equal(0, evaluated);

                // Enabled 레벨(Warning)에서는 구멍 식을 평가해 정상 출력 경로로 넘어갑니다.
                ModLogger.CurrentLogLevel = ModLogLevel.Warning;
                ModLogger.Warning($"enabled {Eval()}");
                Assert.Equal(1, evaluated);
            }
            finally
            {
                ModLogger.CurrentLogLevel = prev;
            }
        }

        public static void ModLogger_ErrorOnceAndWarningOnce_LogFirstAtFullLevelThenVerboseOnly()
        {
            ModLogLevel prev = ModLogger.CurrentLogLevel;
            try
            {
                ModLogger.CurrentLogLevel = ModLogLevel.Verbose;
                string key = "LogicTests.ErrorOnce." + System.Guid.NewGuid().ToString("N");
                var ex = new System.InvalidOperationException("boom");

                MelonLoader.MelonLogger.ResetCounts();
                ModLogger.ErrorOnce(key, "[Test] first", ex);
                Assert.Equal(1, MelonLoader.MelonLogger.ErrorCount);
                ModLogger.ErrorOnce(key, "[Test] again", ex);
                ModLogger.ErrorOnce(key, "[Test] again", null);
                Assert.Equal(1, MelonLoader.MelonLogger.ErrorCount);
                Assert.Equal(2, MelonLoader.MelonLogger.MsgCount);

                // 같은 키라도 WarningOnce는 별도로 셉니다(접두 "W:").
                MelonLoader.MelonLogger.ResetCounts();
                ModLogger.WarningOnce(key, "[Test] warn");
                ModLogger.WarningOnce(key, "[Test] warn");
                Assert.Equal(1, MelonLoader.MelonLogger.WarningCount);
                Assert.Equal(1, MelonLoader.MelonLogger.MsgCount);

                // Verbose가 꺼져 있으면 반복 줄은 아예 나가지 않습니다. null 키도 던지지 않아야 합니다.
                ModLogger.CurrentLogLevel = ModLogLevel.Info;
                MelonLoader.MelonLogger.ResetCounts();
                ModLogger.ErrorOnce(key, "[Test] quiet", ex);
                ModLogger.WarningOnce(key, "[Test] quiet");
                ModLogger.ErrorOnce(null, "[Test] null key", ex);
                ModLogger.ErrorOnce(null, "[Test] null key", ex);
                Assert.Equal(0, MelonLoader.MelonLogger.MsgCount);
                Assert.True(MelonLoader.MelonLogger.ErrorCount <= 1);
            }
            finally
            {
                ModLogger.CurrentLogLevel = prev;
                MelonLoader.MelonLogger.ResetCounts();
            }
        }

        public static void FrameRateSyncRules_ConvertsBetweenModAndGameValues()
        {
            // 게임은 '제한 없음'을 -1로 저장합니다. 0 이하는 모두 -1로 맞춥니다.
            Assert.Equal(-1, FrameRateSyncRules.NormalizeFps(0));
            Assert.Equal(-1, FrameRateSyncRules.NormalizeFps(-5));
            Assert.Equal(120, FrameRateSyncRules.NormalizeFps(120));

            // 게임 설정 화면 선택지는 60·120·240·제한 없음.
            Assert.True(FrameRateSyncRules.IsGameMenuOption(120));
            Assert.True(FrameRateSyncRules.IsGameMenuOption(0));
            Assert.False(FrameRateSyncRules.IsGameMenuOption(144));

            // vsync_sets는 bool.ToString() 형식. 비었거나 틀리면 null(게임은 꺼짐으로 봄).
            Assert.Equal(true, FrameRateSyncRules.ParseVSync("True"));
            Assert.Equal(false, FrameRateSyncRules.ParseVSync(" false "));
            Assert.True(FrameRateSyncRules.ParseVSync(null) == null);
            Assert.True(FrameRateSyncRules.ParseVSync("yes") == null);
            Assert.Equal("True", FrameRateSyncRules.FormatVSync(true));
            Assert.Equal("False", FrameRateSyncRules.FormatVSync(false));

            Assert.Equal("수직동기화 켬, 120fps", FrameRateSyncRules.Describe(120, true));
            Assert.Equal("수직동기화 끔, 제한 없음", FrameRateSyncRules.Describe(-1, false));
        }

        public static void OfflineSandboxRules_TryParseFlagText_ParsesEnabledDisabledAndComments()
        {
            Assert.False(OfflineSandboxRules.TryParseFlagText(null, out _));
            Assert.False(OfflineSandboxRules.TryParseFlagText("# comment only\n// another", out _));

            Assert.True(OfflineSandboxRules.TryParseFlagText("# header\n오프라인_샌드박스 = 활성화\n", out bool on));
            Assert.True(on);

            Assert.True(OfflineSandboxRules.TryParseFlagText("오프라인_샌드박스 = 비활성화", out bool off));
            Assert.False(off);
        }

        public static void CustomRecordStore_ComboNoteCount_SubtractsItemsAndClampsZero()
        {
            Assert.Equal(90, CustomRecordStore.ComboNoteCount(100, 3, 7));
            Assert.Equal(0, CustomRecordStore.ComboNoteCount(5, 3, 7));
            Assert.Equal(0, CustomRecordStore.ComboNoteCount(0, 0, 0));
        }

        public static void FeatureGuard_HandlesNullFeatureZeroThresholdStubFalseAndRecoveryReset()
        {
            int ranNull = 0;
            Assert.False(FeatureGuard.Run(null, () => ranNull++));
            Assert.Equal(0, ranNull);

            Func<bool> prevStub = ModConfig.StubFeatureChecker;
            try
            {
                ModConfig.StubFeatureChecker = () => false;
                int skipped = 0;
                Assert.False(FeatureGuard.Run("GuardStubFalseFeature", () => skipped++));
                Assert.Equal(0, skipped);

                ModConfig.StubFeatureChecker = () => true;
                Assert.False(FeatureGuard.Run("GuardZeroThresholdFeature", () => throw new InvalidOperationException("boom"), maxConsecutiveFailures: 0));
                int ranAfterZeroThreshold = 0;
                Assert.True(FeatureGuard.Run("GuardZeroThresholdFeature", () => ranAfterZeroThreshold++, maxConsecutiveFailures: 0));
                Assert.Equal(1, ranAfterZeroThreshold);

                Assert.False(FeatureGuard.Run("GuardRecoverFeature", () => throw new InvalidOperationException("trip"), maxConsecutiveFailures: 1));
                int blockedAfterDisable = 0;
                Assert.False(FeatureGuard.Run("GuardRecoverFeature", () => blockedAfterDisable++, maxConsecutiveFailures: 1));
                Assert.Equal(0, blockedAfterDisable);

                int recovered = 0;
                FeatureGuard.RearmAll();
                Assert.True(FeatureGuard.Run("GuardRecoverFeature", () => recovered++, maxConsecutiveFailures: 1));
                Assert.Equal(1, recovered);
            }
            finally
            {
                ModConfig.StubFeatureChecker = prevStub;
                FeatureGuard.RearmAll();
            }
        }

        public static void CustomContentIds_ChecksBarePrefixAndWhitespace()
        {
            Assert.False(CustomContentIds.IsVirtualSong("1999-"));
            Assert.False(CustomContentIds.IsVirtualSong(" 1999-1"));
            Assert.False(CustomContentIds.IsVirtualSong(string.Empty));
            Assert.True(CustomContentIds.IsVirtualSong("1999-00"));
            Assert.True(CustomContentIds.IsVirtualContent("1999-"));
        }

        public static void OfflineSandboxRules_UrlMatchers_BlockHostsAndRelativeStandardUrls()
        {
            Assert.False(OfflineSandboxRules.ShouldBlockHostUrl(null));
            Assert.False(OfflineSandboxRules.ShouldBlockHostUrl("   "));
            Assert.True(OfflineSandboxRules.ShouldBlockHostUrl("https://prpr-muse-dash.peropero.net/musedash/v1/approved_version"));
            Assert.True(OfflineSandboxRules.ShouldBlockHostUrl("https://global-te.thinkingdata.cn/sync"));
            Assert.False(OfflineSandboxRules.ShouldBlockHostUrl("https://localhost:8080/local"));

            Assert.False(OfflineSandboxRules.ShouldBlockStandardRequestUrl(null));
            Assert.True(OfflineSandboxRules.ShouldBlockStandardRequestUrl("musedash/v1/approved_version"));
            Assert.True(OfflineSandboxRules.ShouldBlockStandardRequestUrl(" https://account.peropero.net/api/login"));
            Assert.False(OfflineSandboxRules.ShouldBlockStandardRequestUrl("http://127.0.0.1:9000/ping"));
        }

        public static void ModInfo_And_ChartFingerprint_ForUid_AreConsistent()
        {
            Assert.True(GameVersionCheck.TryParseNumericVersion(ModInfo.Version, out _));
            Assert.Equal($"{ModInfo.Version}.0", ModInfo.AssemblyVersion);

            string tempDir = Path.Combine(Path.GetTempPath(), "md_fp_uid_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            var prevChart = HwaResourceManager.StubChart;
            try
            {
                ChartFingerprint.ClearCache();
                Assert.Null(ChartFingerprint.ForUid(null, 3));
                Assert.Null(ChartFingerprint.ForUid("", 3));

                HwaResourceManager.StubChart = null;
                Assert.Equal(ChartFingerprint.NoChart, ChartFingerprint.ForUid("1999-1", 3));

                string bmsPath = Path.Combine(tempDir, "map.bms");
                File.WriteAllText(bmsPath, "#TITLE A\n#00111:01\n");
                var chart = new BmsChart(bmsPath);
                HwaResourceManager.StubChart = chart;
                string uidFp = ChartFingerprint.ForUid("1999-1", 3);
                Assert.Equal(ChartFingerprint.ForFile(bmsPath), uidFp);
            }
            finally
            {
                HwaResourceManager.StubChart = prevChart;
                ChartFingerprint.ClearCache();
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true); }
                catch (IOException) { }
            }
        }

        public static void OfflineSandboxRules_ShouldBlockHostUrl_CoversAllBlockedDomains()
        {
            Assert.True(OfflineSandboxRules.ShouldBlockHostUrl("https://api.peropero.net/status"));
            Assert.True(OfflineSandboxRules.ShouldBlockHostUrl("http://SUB.PEROPERO.NET/v2"));
            Assert.True(OfflineSandboxRules.ShouldBlockHostUrl("https://ta-collect.thinkingdata.cn/track"));
            Assert.False(OfflineSandboxRules.ShouldBlockHostUrl("https://github.com/magjangin/muse-dash-test"));
        }

        public static void OfflineSandboxRules_ShouldSuppressErrorToast_MatchesUnknownErrorAndSandboxMessages()
        {
            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast(null));
            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast("   "));
            Assert.False(OfflineSandboxRules.ShouldSuppressErrorToast("즐겨찾기에 추가되었습니다"));

            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast("우리는 여전히 이 잘못된 팝업이 도대체 무엇을 의미하는지 알지 못한다.(´×ω×`)"));
            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast("我们至今仍未知道那天弹出的错误弹窗的意思(´×ω×`)"));
            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast("We still don't know what this wrong pop-up means.(´×ω×`)"));
            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast("게시판 정보를 얻을수 없어요, 네트워크를 다시 체크하기 바랍니다~"));
            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast("Unable to fetch bulletin, please check your network"));
            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast("오류 발생\nCode:-1"));
            Assert.True(OfflineSandboxRules.ShouldSuppressErrorToast("Offline Sandbox Blocked"));
        }

        public static void CustomContentIds_VirtualContent_AcceptsAlbumAndSongs()
        {
            Assert.True(CustomContentIds.IsVirtualContent("1999-0"));
            Assert.True(CustomContentIds.IsVirtualContent("1999-1"));
            Assert.False(CustomContentIds.IsVirtualContent("0-0"));
            Assert.False(CustomContentIds.IsVirtualContent(null));
        }

        public static void TagRefreshRules_DoesNotSkipCustomAlbumOutsideCustomTag()
        {
            Assert.False(TagRefreshRules.ShouldSkipOriginal(0, null));
            Assert.False(TagRefreshRules.ShouldSkipOriginal(5, 1999));
            Assert.True(TagRefreshRules.ShouldSkipOriginal(CustomContentIds.TagIndex, 1999));
        }
    }
}
