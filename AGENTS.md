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

> 마지막 갱신: 2026-12-08 v0.17.26 릴리즈 (Release·`SignatureDumper` 빌드 경고 0, 로직 테스트 311개 통과, 공식 퀴즈/자동타격 기믹 차트 `config.txt` 우회·36차 전수 감사 반영). v0.17.26(인게임 확인): 수면 린 강제 오토 해제 재수정·직접 플레이 판 결과 화면(배너·신기록·퀘스트), zzz 빨간색, DJMAX 결과 레이아웃 긴 제목 원본 에셋 버그 보정, 배틀 끊김 계측. 미릴리즈(main 머지 완료, 84-0 인게임 확인, 테스트 321개): ① 기믹 차트(퀴즈·물음표·자동 타격)에 들어가면 `[QuizDiag]`/`[GimmickDiag]` 기믹 메서드 호출 로그가 설정과 무관하게 자동 기록됨(`GimmickDiagGate` — 판별 전 줄은 최대 200줄 버퍼 후 기믹 판정 시 방출, 일반 곡은 버림. 초당 수천 회 부르는 `BindView`는 줄 대신 횟수 요약). 알려진 한계: 결과 화면 로그를 남기려고 기믹 판 종료 후에도 기록 상태를 유지하므로, 기믹 곡 바로 다음 일반 곡의 판별 전 호출 몇 줄(`IsSelectFoolQaActSong`·`FoolHandler`, 실측 3줄)이 남음. ② 체력바 없는 판 렉 수정(`HealthBarSearchGate`) — 84-0 레전드 모드는 체력바 대신 배틀 포인트 바(`FoolQaActView`)를 써서 판 내내 0.5초마다 이름 16개 `GameObject.Find`가 돌았음. 배틀 화면이 뜬 뒤 5초간 한 번도 못 찾으면 그 판만 검색 중단(한 번 찾은 판은 연출로 숨은 경우라 계속 검색). 인게임 실측: 5초 뒤 중단 로그 1줄, 끊김은 게임 GC뿐(모드 원인 0회).  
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
