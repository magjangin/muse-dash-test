using MelonLoader;
using System;
using System.IO;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: MelonInfo(typeof(muse_dash_test.MainMod), "muse-dash-custom-chart", muse_dash_test.ModInfo.Version, "화영왕")]
[assembly: MelonColor(255, 147, 112, 219)] // 모드 이름 색상: 보라색(MediumPurple #9370DB)
[assembly: MelonGame("PeroPeroGames", "MuseDash")]
// 패치는 MelonLoader가 아니라 OnInitializeMelon 초반(기기 감지·설정 로드 직후)의 PatchInstaller가 겁니다(깨진 패치를 걸지 않기 위해).
[assembly: HarmonyDontPatchAll]

namespace muse_dash_test
{
    /// <summary>
    /// 모드의 주요 초기화 및 프레임 틱 업데이트(라이프사이클)를 담당하는 MelonMod 구현 클래스입니다.
    /// </summary>
    public class MainMod : MelonMod
    {
        private static readonly HywStageManager hywStageManager = new HywStageManager();
        private static float hywCheckTimer = 0f;
        private const float HywCheckInterval = 0.1f;

        public override void OnInitializeMelon()
        {
            // 기기 감지·기능 토글·오프라인 샌드박스 플래그는 패치 설치보다 먼저 읽습니다.
            // 셋 다 패치에 의존하지 않고, 패치 클래스의 Prepare()가 설정을 보고 비활성 훅을 아예 걸지 않게 하기 위해서입니다.
            // 로그 레벨도 여기서 정해지므로 UMPC에서는 아래 패치 설치 로그부터 억제됩니다.
            try { DeviceDetector.Detect(); }
            catch (Exception ex) { ModLogger.Warning($"[DeviceDetector] 기기 감지 중 예외 (기본 PC로 진행): {ex.Message}"); }
            ModConfig.Load();
            FeatureGuard.Run("Init.OfflineSandbox", OfflineCustomSandbox.Initialize, maxConsecutiveFailures: 0);

            // 예전에 MelonLoader가 패치를 걸던 자리와 같은 시점이 되도록 초기화 맨 앞에서 겁니다. 이 아래 초기화는
            // 전부 패치가 걸린 뒤에 돌던 코드입니다. 이유와 동작은 PatchInstaller 주석을 보십시오.
            PatchInstaller.ApplyAll(HarmonyInstance, MelonAssembly.Assembly);

            if (DeviceDetector.IsUmpc)
            {
                ModLogger.LogAlways($"[DeviceDetector] UMPC 기기가 감지되었습니다 ({DeviceDetector.DetectedModel} / {DeviceDetector.GpuName}).");
                ModLogger.LogAlways($"[DeviceDetector] 렉 및 프레임 드랍을 방지하기 위해 로그 레벨을 '{ModLogger.CurrentLogLevel}'(으)로 최적화(억제)했습니다.");
            }

            ModLogger.Msg("모드가 로드되었습니다.");
            try { EnableMultiTouch(); } catch (Exception ex) { ModLogger.Verbose($"[MainMod.Init] 무시된 예외: {ex.Message}"); }
            ModLogger.Verbose("HywHpTextMod - 체력바 텍스트 모드가 성공적으로 연동 활성화되었습니다!");

            // hwa 작업 폴더 생성 및 이전 실행의 진단 덤프 정리는 PatchHealthCheck보다 먼저 수행합니다.
            // 역순이면 PatchHealthCheck가 게임 업데이트로 생성한 tag_manager_dump.txt를 CleanupStaleDumpFiles가 즉시 지웁니다.
            FeatureGuard.Run("Init.HwaFolder", () =>
            {
                string hwaPath = HwaResourceManager.HwaFolderPath;
                Directory.CreateDirectory(hwaPath);
                ModLogger.Verbose($"hwa 폴더를 확인/생성했습니다: {hwaPath}");
                CleanupStaleDumpFiles(hwaPath);
            }, maxConsecutiveFailures: 0);

            // 게임 업데이트로 깨진 패치 대상이 있는지 시작 시 점검하여 요약 로그로 표시합니다.
            FeatureGuard.Run("Init.PatchHealthCheck", PatchHealthCheck.Run, maxConsecutiveFailures: 0);

            // 메서드는 그대로인데 동작이 바뀐 업데이트는 위 점검이 못 잡습니다. 버전이 다르면 한 줄 경고를 남깁니다.
            FeatureGuard.Run("Init.GameVersionCheck", LogGameVersionCheck, maxConsecutiveFailures: 0);
            FeatureGuard.Run("Init.GameBinaryCheck", LogGameBinaryCheck, maxConsecutiveFailures: 0);
            FeatureGuard.Run("Init.LoaderVersionCheck", LogLoaderVersionCheck, maxConsecutiveFailures: 0);

            // 초기화 단계의 각 기능을 독립적으로 격리합니다. 한 기능의 실패가 뒤따르는
            // 다른 기능의 초기화를 막지 않도록 FeatureGuard로 분리합니다.
            // (1회성 초기화이므로 서킷 브레이커 자동 비활성화는 사용하지 않습니다: maxConsecutiveFailures=0)

            // 게임이 켜질 때 즉시 설정 폴더/파일을 감지 및 생성/로드합니다.
            // config.txt는 키 오버레이 전용이 아니라 오토플레이·강제퍼펙트·판정바까지 담은 공용
            // 설정 파일이므로, 기능 토글에 묶지 않습니다(ModConfig.RegisterFeatureMapping 주석 참고).
            FeatureGuard.Run("Init.ConfigFile", InputOverlay.LoadConfigIfNeeded, maxConsecutiveFailures: 0);

            // hwa tag image 폴더 생성 및 내장 태그 아이콘 추출
            FeatureGuard.Run("Init.HwaTagImage", () =>
            {
                string hwaTagImageFolderPath = Path.Combine(MelonLoader.Utils.MelonEnvironment.GameRootDirectory, "hwa tag image");
                Directory.CreateDirectory(hwaTagImageFolderPath);
                ModLogger.Verbose($"hwa tag image 폴더를 확인/생성했습니다: {hwaTagImageFolderPath}");
                EmbeddedResource.EnsureTagIcon(hwaTagImageFolderPath);
            }, maxConsecutiveFailures: 0);

            // skin test 폴더 + 종류별(character/·note/) 폴더 생성 (커스텀 Spine 스킨 주입용 원본 파일 위치)
            // 예: skin test/character/char_3_black/char_3_black.png/.atlas/.json 세트를 두면 black_girl_battle에 주입됨
            //     skin test/note/0411_road/0411_road.png/.atlas/.json 세트를 두면 0411_road 스켈레톤 노트에 주입됨
            FeatureGuard.Run("Init.SpineSkinFolder", () =>
            {
                CustomSkinInjector.EnsureSetFolders();
                ModLogger.Verbose($"skin test 폴더를 확인/생성했습니다: {CustomSkinInjector.SkinTestDirectory}");
                foreach (var baseName in CustomSkinInjector.KnownBaseNames)
                {
                    ModLogger.Verbose($"  - 캐릭터 세트 폴더: {CustomSkinInjector.GetSetDirectory(SkinKind.Character, baseName)}");
                }
                ModLogger.Verbose($"  - 노트 세트 폴더: {SkinFolderRules.KindDirectory(CustomSkinInjector.SkinTestDirectory, SkinKind.Note)}/{{원본 스켈레톤 이름}}");
            }, maxConsecutiveFailures: 0);

            // hwa 매니페스트 사전 로드
            FeatureGuard.Run("Init.PreloadManifest", HwaResourceManager.PreloadHwaManifest, maxConsecutiveFailures: 0);

            // Discord Rich Presence 초기화
            FeatureGuard.Run("Init.DiscordRPC", DiscordPresenceManager.Initialize, maxConsecutiveFailures: 0);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void EnableMultiTouch()
        {
            UnityEngine.Input.multiTouchEnabled = true;
        }

        private static void LogGameVersionCheck()
        {
            string runtimeVersion = Application.version;
            var result = GameVersionCheck.Evaluate(runtimeVersion);
            string message = GameVersionCheck.Describe(result, runtimeVersion);
            if (message == null)
            {
                ModLogger.Msg($"[GameVersion] 게임 {runtimeVersion} (검증 버전과 같음)");
                return;
            }

            ModLogger.Warning($"[GameVersion] {message}");
        }

        private static void LogGameBinaryCheck()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath) ?? string.Empty, "GameAssembly.dll");
            long size = System.IO.File.Exists(path) ? new System.IO.FileInfo(path).Length : 0;
            string message = GameVersionCheck.DescribeBinaryMismatch(size);
            if (message != null) ModLogger.Warning($"[GameVersion] {message}");
        }

        /// <summary>
        /// MelonLoader 버전을 검증 버전과 비교합니다. 로더 업데이트는 게임 버전·바이너리 크기를 바꾸지 않아
        /// 위 두 검사로는 드러나지 않습니다. 어셈블리 버전을 읽으므로 로더 내부 API(BuildInfo 등)에 기대지 않습니다.
        /// </summary>
        private static void LogLoaderVersionCheck()
        {
            Version loaderVersion = typeof(MelonMod).Assembly.GetName().Version;
            string message = GameVersionCheck.DescribeLoaderMismatch(loaderVersion?.ToString());
            if (message != null) ModLogger.Warning($"[GameVersion] {message}");
        }

        // 이전 실행에서 생성된 진단 덤프 파일 목록. 매 실행 시작 시 삭제하여 새로 기록되게 합니다.
        private static readonly string[] StaleDumpFileNames =
        {
            "album_tag_dump.txt",
            "album_tag_dump.md",
            "music_info_dump.txt",
            "tag_manager_dump.txt",
        };

        /// <summary>
        /// 이전 실행에서 남은 진단 덤프 파일들을 삭제합니다.
        /// </summary>
        private static void CleanupStaleDumpFiles(string hwaPath)
        {
            foreach (var name in StaleDumpFileNames)
            {
                string path = Path.Combine(hwaPath, name);
                try
                {
                    if (File.Exists(path)) File.Delete(path);
                }
                catch (Exception ex)
                {
                    ModLogger.Warning($"[MainMod.Init] 이전 진단 덤프 삭제 실패({name}): {ex.Message}");
                }
            }
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            ModLogger.Verbose($"씬이 로드되었습니다: {sceneName} (빌드 인덱스: {buildIndex})");

            // 씬 전환은 게임 상태가 크게 바뀌는 지점이므로, 특정 씬에서만 일시적으로 실패해
            // 자동 비활성화된 기능들에게 1회 재시도 기회를 부여합니다.
            FeatureGuard.RearmAll();

            FeatureGuard.Run("Scene.ResetInputOverlay", InputOverlay.ResetCache);
            FeatureGuard.Run("Scene.ResetJudgmentBar", JudgmentBar.ResetCache);
            FeatureGuard.Run("Scene.ResetAgingCurve", AgingCurveSession.ResetSession);
            FeatureGuard.Run("Scene.ResetHitPoint", ExperimentHitPointInstaller.Reset);
            FeatureGuard.Run("Scene.ResetVictoryCache", Patches.VictoryDataCache.ResetSession);
            FeatureGuard.Run("Scene.ResetMenuBgmCache", HwaMenuBgmController.ResetSceneCache);
            FeatureGuard.Run("Scene.ResetNoteAnimSync", SpineActionController_PlayByKey_NoteLagSync_Patch.ResetCache);
            FeatureGuard.Run("Scene.ResetSandboxCache", OfflineNetworkSandboxPatches.ResetCache);
            FeatureGuard.Run("Scene.ResetNoteSkinCache", NoteSkinInjector.ResetSceneCache);
            FeatureGuard.Run("Scene.ResetCharacterSkinCache", InjectHelper.ResetSceneCache);
            FeatureGuard.Run("Scene.ResetHywStageCache", HywStageManager.OnSceneChanged);
            FeatureGuard.Run("Scene.ResetHealthBarCache", HealthBarFinder.ResetCache);
            FeatureGuard.Run("Scene.ResetGameMusicSceneRun", GameMusicScene_Run_Patch.ResetCache);
            FeatureGuard.Run("Scene.ResetSyncBattleFlag", HwaSyncManager.OnSceneChanged);
            // 게임이 씬마다 FrameRateLimiter 등으로 프레임을 바꿔도 모드 설정값으로 되돌립니다(같으면 아무것도 쓰지 않음).
            FeatureGuard.Run("Scene.FrameRateLock", FrameRateLock.ApplyOnSceneLoad);
            if (string.Equals(sceneName, "GameMain", StringComparison.Ordinal))
            {
                FeatureGuard.Run("Scene.ClearCoverCache", CoverImageManager.ClearCache);
                FeatureGuard.Run("Scene.ClearMusicOverrideCache", PnlMusicOverride.ClearCache);
            }
            // 오프셋 훅이 들고 있는 폴백 UID 캐시를 버립니다. 씬이 바뀌면 곡도 바뀔 수 있습니다.
            FeatureGuard.Run("Scene.ResetOffsetUidCache", OffsetHookPatches.ResetUidCache);
            // 전역 오프셋 진단. Verbose일 때만 값을 읽고, 바뀌지 않았으면 아무것도 하지 않습니다.
            FeatureGuard.Run("Scene.LogGlobalOffset", GlobalOffsetDiagnostics.LogGlobalOffsetIfChanged);
        }

        public override void OnUpdate()
        {
            // 매 프레임 호출되므로 각 기능을 FeatureGuard로 격리합니다.
            // 델리게이트 클로저 대신 정적 메서드를 전달하여 매 프레임 GC 가비지 생성을 차단합니다.
            // (정적 메서드 그룹의 델리게이트 캐시는 C# 11부터입니다. csproj의 LangVersion을 낮추면 다시 매번 할당됩니다.)
            // 아래 본문들은 전부 static이어야 합니다. 인스턴스 메서드 그룹은 대상 객체까지 함께
            // 담아야 하므로 C# 11에서도 캐시되지 않고, 매 프레임 델리게이트를 새로 할당합니다.
            // 진단: 배틀 중 프레임 끊김 요약. 맨 앞에 두어야 직전 프레임(OnUpdate·OnGUI)의 모드 작업 시간을 정확히 가져갑니다.
            FeatureGuard.Run("BattleHitchProbe", UpdateBattleHitchProbe);
            FeatureGuard.Run("ConfigFile.Reload", InputOverlay.LoadConfigIfNeeded);
            FeatureGuard.Run("HwaSync.Battle", HwaSyncManager.HandleBattleSynchronization);
            FeatureGuard.Run("StageCheck", UpdateStageCheck);
            FeatureGuard.Run("ExperimentStage", HandleExperimentStageUpdate);
            FeatureGuard.Run("ExperimentHitPoint", UpdateExperimentHitPoint);
            FeatureGuard.Run("KeysoundProbe.F8", KeysoundProbe.PollMarkKey); // 진단: 키음이 안 들린 순간 F8로 표시
            FeatureGuard.Run("ResultTitleProbe", ResultTitleProbe.Update); // 진단: 결과 화면 곡 제목 상태 1회 기록
        }

        private static void UpdateBattleHitchProbe()
        {
            // 체력바가 없는 판(공식 퀴즈 기믹 곡)도 계측하도록 배틀 화면 기준도 함께 봅니다.
            BattleHitchProbe.Update(hywStageManager != null && (hywStageManager.IsInStage || hywStageManager.IsBattleRunning));
        }

        private static void UpdateStageCheck()
        {
            hywCheckTimer += Time.unscaledDeltaTime;
            if (hywCheckTimer >= HywCheckInterval)
            {
                hywCheckTimer = 0f;
                hywStageManager.CheckForStageAndModify();
            }
        }

        private static void UpdateExperimentHitPoint()
        {
            ExperimentHitPointInstaller.Update(hywStageManager != null && hywStageManager.IsInStage);
        }

        public override void OnGUI()
        {
            // 결과 화면 에이징 커브 진단서는 IsInStage가 꺼진 상태(결과 패널)에서 표시되며,
            // 접기/닫기 GUI.Button 클릭을 받기 위해 Repaint 전용 게이트 바깥에서 그립니다.
            if (AgingCurveSession.IsCardVisible)
            {
                FeatureGuard.Run("AgingCurve.Draw", AgingCurveOverlay.DrawResultCard);
            }

            // 인게임 오버레이 및 판정바 그리기(GUI). 각 그리기를 FeatureGuard로 격리하여
            // 예외 발생 시 로그 폭발/프레임 드랍을 방지합니다.
            if (hywStageManager == null || !hywStageManager.IsInStage) return;
            if (!ModConfig.EnableInputOverlay && !ModConfig.EnableJudgmentBar) return;

            // OnGUI는 프레임당 1회가 아니라 Layout 1회 + Repaint 1회 + 입력 이벤트 1건당 1회씩
            // 호출됩니다. 리듬 게임은 키 입력이 초당 수십 건이라, 게이트가 없으면 오버레이와
            // 판정바 전체가 그 횟수만큼 다시 그려집니다. 실제 픽셀이 찍히는 Repaint에서만 그립니다.
            // (Event.current가 null이면 GUI 문맥을 알 수 없는 경우이므로, 오버레이가 통째로
            //  사라지지 않도록 막지 않고 그립니다.)
            var guiEvent = Event.current;
            if (guiEvent != null && guiEvent.type != EventType.Repaint) return;

            FeatureGuard.Run("InputOverlay.Draw", InputOverlay.DrawInputOverlay);
            FeatureGuard.Run("JudgmentBar.Draw", JudgmentBar.DrawJudgmentBar);
        }

        /// <summary>
        /// 커스텀 차트 적용 중이고 인게임 스테이지에 들어가 있으면, 체력바 텍스트 워터마크
        /// ("made in 화영왕")가 게임에 의해 덮어써졌는지 주기적으로 확인해 다시 적용합니다.
        /// (가상 노트 생성/주입은 여기가 아니라 DBStageInfoExperimentChart에서 차트 주입 시점에 수행됩니다.)
        /// <para>반드시 <c>static</c>이어야 합니다. OnUpdate가 매 프레임 이 메서드를 FeatureGuard.Run에 넘기는데,
        /// C# 11의 델리게이트 캐시는 정적 메서드 그룹에만 적용됩니다. 인스턴스 메서드였던 동안은
        /// 매 프레임 Action이 새로 할당되고 있었습니다(주변 호출 중 유일한 예외였습니다).</para>
        /// </summary>
        private static void HandleExperimentStageUpdate()
        {
            if (!CustomPlaySession.Current.ShouldApplyExperimentChart)
            {
                return;
            }

            if (hywStageManager.IsInStage)
            {
                hywStageManager.CheckForNoteEvents();
            }
        }

        public override void OnApplicationQuit()
        {
            // 종료 정리도 격리합니다. Discord SDK 해제가 던지면 아래 종료 로그가 빠져, 로그만 보고는
            // 정상 종료인지 크래시인지 구분할 수 없었습니다.
            FeatureGuard.Run("Quit.DiscordRPC", DiscordPresenceManager.Shutdown, maxConsecutiveFailures: 0);
            ModLogger.Msg("모드가 종료되었습니다.");
        }

    }
}
