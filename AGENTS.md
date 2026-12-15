# Project Instructions

- If a source file grows beyond 600 lines, automatically refactor it into smaller, focused units before adding more substantial logic.
- Keep refactors behavior-preserving unless the user explicitly asks for behavior changes.
- After changes, run `dotnet build` when practical.
- Review `docs/guides/CHECKLIST.md` before finishing a code change and before publishing a release. Every item there records an actual past incident in this repo, not general advice — in particular, verifying the fallback path (no BMS/album → `0-0` fallback → actually enter battle) and checking that the build really landed in the game's `Mods` folder. When a new incident is worth preventing, add an item; when its rationale no longer holds, delete it. (단, 단순 문서 수정이나 게임과 무관한 독립 툴(`SignatureDumper`) 수정 시에는 게임 런타임 관련 항목을 생략하고 해당 범위의 빌드/테스트만 확인합니다.)
- After completing work, always create a git commit.
- Before starting any work, run `git fetch origin` and check `git status -sb` for `ahead/behind` against `origin/main`. This repo is worked on from multiple clones/sessions, and unsynced starts have caused real divergence before (duplicate reimplementation of the same feature, docs reorganized into two different folder schemes on the same day). If behind, pull/rebase before making changes. If diverged (both ahead and behind), stop and surface it instead of guessing which side is authoritative — that call is the user's.
- **Branching & Working Directory**: 게임 모드 코드 변경은 기능 브랜치(feature branch)를 만들어 작업합니다. 단, 단순 문서 수정이나 사용자의 명시적인 요청이 있을 때는 `main` 브랜치에 직접 커밋할 수 있습니다.
- **Pushing**: 원격 `origin`으로의 `push`는 사용자가 요청하거나 명시적으로 승인했을 때만 실행합니다. Never `git push --force` to `main`, and never delete a branch (local or remote) without explicit confirmation, even if it looks merged or stale.

# 인수인계 요약 (Handover)

> 2026-12-15 v0.18.4: 자동 프리팹 이름(샌드백·톱니·해머·라이더)을 공식 `notedata` 이름에 맞춤(`Bms/BmsPrefabNames.cs`), 로직 테스트 339개 통과, 인게임 실기 미확인. 씬 07·08 보스 동작 번호는 게임 공식과 달라도 기존 채보 때문에 그대로 둡니다(`docs/guides/NOTE_REFERENCE.md` 6절).
> 2026-12-14 v0.18.3: 시네마(BGA) 곡 진입 시 첫 프레임 전 하얀색 깜박임 제거(`TryPlayVideo`에서 `renderer.enabled = false` + `Texture2D.blackTexture` 초기화, `HwaSyncManager`에서 `Play()` 후 `frame >= 0`일 때 `RevealVideoQuadIfReady`로 표시). Release 빌드 경고 0, 로직 테스트 332개 통과.
> 2026-12-12 v0.18.2: BGA 소리 토글 `MelonPreferences.cfg`(`EnableCinemaAudio`, 기본 `true`) 추가 및 `HwaSyncManager` 동기화 경량화(주기 `0.2s`, `length`·`isLooping`·`canSetPlaybackSpeed`·`playbackSpeed` 시작 시 1회 캐싱으로 보정당 IL2CPP 호출 2회로 축소, 영상 끝 도달·BGA 없음 즉시 스킵, `Verbose` 아닐 때 통계 생략). Release 빌드 경고 0, 로직 테스트 332개 통과.
> 2026-12-12 v0.18.1: 시네마(BGA) 개선 및 릴리즈. ① BGA 쿼드 `Default`/-22(펫·그림자 아래). ② `시네마소리` 기본값 `true` 복구(`config.txt` v11, `false`로 끌 수 있음). ③ 식스타게이트 레거시 모드(`sxtg2` `BGABGMSyncHook`)의 `0.1초` 주기 하드 시크(`>0.5초`)·소프트 동기화(`±2%`/`±5%`, 히스테리시스 `0.05s`/`0.01s`) 이식 및 BGM 25% 이상 BGA 비루프 끝 정지(`BgaSyncRules`). Release 빌드 경고 0, 로직 테스트 332개 통과.
> 2026-12-12 v0.18.0: 프레임 고정 설정과 게임 '화면조정'(프레임·수직 동기화) 양방향 동기화(`FrameRateGameSync`, 규칙 `FrameRateSyncRules`): 시작 때 cfg 값을 `DataHelper.fps`·`vsync_sets`에 써 넣고(`MainManager.InitGraphic` Prefix), 게임 화면에서 바꾸면 cfg에 저장. 게임 화면 프레임 선택지는 60·120·240·제한 없음. 게임 실행으로 시작 동기화·오류 0건 확인, 화면 표시·화면 변경 저장은 미확인. 로직 테스트 328개.
> 2026-12-11 v0.17.77: 71~85차 전수 감사 15회를 `v0.17.63`~`v0.17.77`로 각각 릴리즈(Release 빌드 경고 0, 로직 테스트 327개 통과, `CODE_REFERENCE`·링크 검증 통과, 인게임 실기 미확인). 주요 개선: `FrameRateLock` `NoInlining` JIT 경계 격리, 오프라인 샌드박스·스킨·준비화면·커버·승리배너·체력바 예외 `ErrorOnce`/`WarningOnce` 통일, `ProgressBarPatch`·`JudgmentBar`·`InputOverlay.Colors`·`AgingCurveOverlay`·`HiddenUnlockGuide` 관리 코드 `System.Math` 전환, `HwaBattleMediaController`·`PnlMusicDiagnostics`·`InputOverlay.Config*`·`HwaMenuBgmController` 불필요한 `.ToLowerInvariant()`/문자열 할당 제거, `HwaSyncManager` 비-배틀 프레임 `Time.deltaTime` 호출 제거, `AccuracyMath` 음수/범위 클램프 및 단위 테스트 2종 추가.
> 2026-12-10 v0.17.62: 수직동기화·120fps 자동 고정(`FrameRateLockPatches`, `EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`; 게임의 `GraphicSettings.SetFps`·`FrameRateLimiter.Start`(60 상한) 뒤와 씬 로드마다 재적용, 수직동기화 켬이면 실제 프레임 = 모니터 주사율)과 `[HitchProbe]`·`[KeysoundProbe]`·Discord 종료 로그 Verbose 전용 전환(사용자 요청). 게임 실행으로 패치 설치·오류 0건 확인, 실제 프레임 수치는 미확인.
> 2026-12-10 v0.17.61: 56~70차 전수 감사 15회를 `v0.17.47`~`v0.17.61`로 각각 릴리즈(Release 빌드 경고 0, 로직 테스트 325개·CI 통과, 인게임 실기 미확인). 주요 개선: `HwaResourceManager.Watcher` 감시자 이벤트 해제·정리, Unity `Object` 네이티브 생존 검사(`== null`) 및 비디오 쿼드·앨범 복제 null 가드, `HwaSyncManager`·`AgingCurveOverlay` 관리 코드 `System.Math` 전환, `StageBattleCleanup`·`InjectButtonState` 중복 제거, 배틀·노트·싱크·씬·입력·결과·차트·메뉴·오프셋 훅 예외 `ErrorOnce`/`WarningOnce` 통일.
> 2026-12-10 v0.17.46: 플레이 설정 화면 "일반 설정"/"고급 설정" 라벨이 16:9에서 화면 밖으로 잘리던 바닐라 레이아웃을 `PnlPlaySetting_OnEnablePnl_LabelFit_Patch`로 보정(인게임 실기 확인, 상세는 HANDOVER_NOTES 1절 "메뉴 UI 레이아웃 보정"). UI 실측은 UnityInfoBridge를 `Mods`에 임시로 넣어 했고 끝나면 뺍니다.
> 마지막 큰 갱신: 2026-12-09 v0.17.41 릴리즈 (37~51차 전수 감사 15회를 v0.17.27~v0.17.41로 각각 릴리즈. Release·`SignatureDumper` 빌드 경고 0, 로직 테스트 325개 통과, 인게임 실기 확인은 하지 않음). v0.17.27에 기믹 차트 진단 로그 자동 기록(`GimmickDiagGate`)과 체력바 없는 판 렉 수정(`HealthBarSearchGate`, 84-0 인게임 확인)이 함께 나갔습니다. 37~51차 요지: 타격·프레임마다 불리는 훅의 `catch`는 `ModLogger.ErrorOnce`/`WarningOnce`로 첫 1회만 스택을 남김(업데이트로 매번 던질 때 로그 I/O 렉 방지), `TextNormalizer` 정규식 시간 제한 100ms→1초·시간 초과 시 원문 반환(CI에서 BMS 파싱 실패로 드러난 실제 버그), 실행 중 로그 레벨 변경 즉시 반영, `AtomicFile` 교체 재시도, 세이브 정리 3단계 개별 격리, BMS 같은 틱 노트 안정 정렬·미정의 BPM 별칭 경고, 빈 기록 파일 무시. 알려진 한계(v0.17.27부터): 기믹 곡 바로 다음 일반 곡의 판별 전 호출 몇 줄(`IsSelectFoolQaActSong`·`FoolHandler`, 실측 3줄)이 진단 로그에 남음.
> **상세 설계 의도 · 실측 기록 · 막다른 길(Dead Ends) 전체**는 [HANDOVER_NOTES.md](docs/architecture/HANDOVER_NOTES.md)에 분리해 두었습니다. 관련 영역(제목/현지화, 노트 속도·dt, Spine 스킨, BGM/BGA 싱크, 세이브 보호, 진행바, 키음 계측, 패치 격리 등)을 수정하거나 디버깅하기 전에 반드시 먼저 확인하십시오. 감사 이력은 [AUDIT_2026-11-14.md](docs/architecture/AUDIT_2026-11-14.md), 변경 이력은 [CHANGELOG.md](CHANGELOG.md)를 참조하십시오.

1. **게임 버전·고정**: Muse Dash 6.7.0, Unity 2019.4.41f1, MelonLoader v0.7.3. 작업용 사본은 `H:\muse dash hwa`(Steam 밖 독립 사본, 자동 업데이트 차단). 버전 검증 상수는 `GameVersionCheck`(`VerifiedGameVersion` = `6.7.0`, `VerifiedGameAssemblySize` = `67470336`, `VerifiedLoaderVersion` = `0.7.3`).
2. **런타임·디컴파일**: Il2Cpp. 시그니처는 `Decompiled/`(SignatureDumper)와 `H:\muse dash hwa\MelonLoader\Dependencies\Il2CppAssemblyGenerator\Cpp2IL\cpp2il_out`(`ilspycmd -t <타입>`). 메서드 본문은 `Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil --output-to <폴더>`로 ISIL 덤프. 의사코드는 `H:\source\repos\rea-hwa\tools\pe_slice.py`로 함수만 잘라 REA `open_binary`(`provider_id: "ghidra"`)로 분석(`GameAssembly.dll` 통째로 열면 시간 초과).
3. **핵심 설계 원칙 (상세는 [HANDOVER_NOTES.md](docs/architecture/HANDOVER_NOTES.md) 1절)**
   - **패치 격리·예외 안전**: `[assembly: HarmonyDontPatchAll]` + `PatchInstaller.ApplyAll`(사전 JIT·부분 적용) + `FeatureGuard` 격리. Harmony Prefix/Postfix 본문은 반드시 `try`로 감쌈.
   - **커스텀 채보·판정**: 난이도는 배틀 `ResolveBattleDifficulty` / 메뉴 `ResolveSelectedDifficulty`로 구분. AP 판정은 `VictoryDataCache.IsAllPerfect` 단일 경로(`NoInlining` 격리 + 리플렉션 실패 시 `-1`). 강제 퍼펙트는 `m_TimeNodeOrders`의 `result`만 승격(`isPerfectNode` 미변경, 해제 시 `TimeNodeOrderBackup` 복원).
   - **미디어·진행바·세이브**: 배틀 BGM/BGA 주입은 `PlayReadyGo`/`OnStageStart`에서 시작하고 재생은 `FixedOffset`에서 시작. 진행바는 `timeFromMusicStart ÷ 커스텀 음원 길이` 공식. 메뉴 미리듣기는 스트리밍 + 3초 유예 후 파괴. `DataManager.Save` Prefix에서 커스텀 선택(1999)을 바닐라 값으로 임시 치환해 세이브 오염 방지(`SaveSelectionGuard`).
   - **커스텀 Spine 스킨**: 좌표 ½ / `scale` × 2 규약(2026-12-05 원본 대조로 실측 확인). 게임 Spine 에셋 전체 구조·액션 계약·PMA는 [SPINE_STRUCTURE.md](docs/architecture/SPINE_STRUCTURE.md), 분석 도구는 `tools/spine/`. 원본 폴더는 `H:\유튜브 곡 모음\음악원본 저작권 O\뮤즈대쉬\내 커스텀 스킨\`, 배포 폴더는 `H:\muse dash hwa\skin test\character\{세트}\` 및 `note\{스켈레톤}\`(드라이브 전체 검색 금지).
   - **로그 레벨**: 곡·작업당 요약 1줄만 Info, 열거·반복 줄은 Verbose.
   - **패치 배치·이름 규칙**: Harmony 패치는 모두 `Patches/` 아래 기능별 폴더(`Chart`·`Battle/*`·`Media`·`Menu/*`·`Save`·`Sandbox`·`Skin`)에 두고, 게임 동작을 바꾸지 않는 관찰·로그 전용만 `Diagnostics/`에 둠(옮기기 전 본문 전체 확인). 클래스는 대상 하나면 `대상타입_메서드[_역할]_Patch`, 메서드마다 거는 기능 묶음이면 `기능Patches`. 속성은 `[HarmonyPatch]`, 네임스페이스는 `muse_dash_test` 하나. 상세는 [CODE_REFERENCE.md](docs/architecture/CODE_REFERENCE.md) 12절.
4. **핵심 훅 (상세는 [HANDOVER_NOTES.md](docs/architecture/HANDOVER_NOTES.md) 2절)**: `DBStageInfo.SetRuntimeMusicData`, `StageBattleComponent.GetMusicDataFromStageInfo`, `IsIgnoreCurrentNoteChecking`, `SpineActionController.Init`/`PlayByKey`, `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex`, `TaskStageTarget.GetAccuracy*`, `GameTouchPlay.TouchResult`/`InitTimeNodeOrder`, `PnlReadyToggle.PlayReadyGo`/`OnStageStart`, `StageBattleComponent.FixedOffset`/`FixedMusicOffset`, `DataManager.Save`, `SteamApps.BIsDlcInstalled`/`GetEarliestPurchaseUnixTime`/`SteamManager.DLCVerify`.
5. **대표 막다른 길 (전체 27건은 [HANDOVER_NOTES.md](docs/architecture/HANDOVER_NOTES.md) 3절)**:
   - 강제 퍼펙트에서 `isPerfectNode = true` 금지(홀드 조기 종료).
   - `FixedMusicOffset`만 후킹 금지(`FixedOffset`에 인라인됨).
   - 노트 속도를 dt만으로 변경하거나 속도 2·3 프리팹 끝자리를 `_1`로 두기 금지.
   - 메뉴 미리듣기 클립 즉시 파괴(FMOD 크래시) 및 풀 디코딩(메인 스레드 렉) 금지.
   - `sldProgress.value` 기준 `bgmSource.time` 역-시크 금지.
6. **빌드·배포·릴리즈**
   - **빌드·배포**: `dotnet build`(또는 `build.bat`) → `H:\muse dash hwa\Mods\muse-dash-custom-chart.dll`로 자동 배포. `[AutoDeploy] Successfully deployed` 줄과 `ls -la "H:/muse dash hwa/Mods/"`로 확인.
   - **릴리즈**: `ModInfo.Version`과 `CHANGELOG.md` `## [<버전>]`을 함께 올리고 `main`에 머지한 뒤, 게임 설치 PC에서 `.\tools\release.ps1 -Publish` 실행(버전·git·CI 확인 → Release 빌드(`SkipDeploy`) → 로직 테스트 → 태그 푸시 → `gh release create`, 첨부는 `muse-dash-custom-chart.dll` 하나). 모드 빌드는 게임 interop DLL이 필요해 GitHub Actions에서는 불가(`release.ps1` 바깥에서 `2>&1`로 감싸지 말 것).

## GitHub 릴리스 배포 규칙

- **GitHub 릴리스에 배포할 때는 빌드된 `.dll` 파일 자체를 릴리스 에셋으로 올린다.** zip으로 묶어 올리지 않는다.
- 여러 DLL이 필요하면 각 `.dll`을 개별 에셋으로 첨부한다. (2026-12-01 사용자 지시)
