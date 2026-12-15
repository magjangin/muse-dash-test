# 최근 릴리스 · 감사 · 실측 이력 (v0.17.27 ~ v0.18.4)

전체 변경 이력은 [CHANGELOG.md](../../CHANGELOG.md), 초기 감사 이력은 [AUDIT_2026-11-14.md](../../docs/architecture/AUDIT_2026-11-14.md)를 참조하십시오.

## 2026-12-15 — v0.18.4
- **내용:** 자동 프리팹 이름(샌드백·톱니·해머·라이더)을 공식 `notedata` 이름에 맞춤 (`Bms/BmsPrefabNames.cs`).
- **유지 정책:** 씬 07·08 보스 동작 번호는 게임 공식과 달라도 기존 채보 호환을 위해 그대로 둡니다 ([NOTE_REFERENCE.md](../../docs/guides/NOTE_REFERENCE.md) 6절).
- **검증:** 로직 테스트 339개 통과, 인게임 실기 미확인.

## 2026-12-14 — v0.18.3
- **내용:** 시네마(BGA) 곡 진입 시 첫 프레임 전 하얀색 깜박임 제거.
  - `TryPlayVideo`에서 `renderer.enabled = false` + `Texture2D.blackTexture` 초기화.
  - `HwaSyncManager`에서 `Play()` 후 `frame >= 0`일 때 `RevealVideoQuadIfReady`로 표시.
- **검증:** Release 빌드 경고 0, 로직 테스트 332개 통과.

## 2026-12-12 — v0.18.2
- **내용:** BGA 소리 토글 `MelonPreferences.cfg`(`EnableCinemaAudio`, 기본 `true`) 추가 및 `HwaSyncManager` 동기화 경량화.
  - 주기 `0.2s`, `length`·`isLooping`·`canSetPlaybackSpeed`·`playbackSpeed` 시작 시 1회 캐싱으로 보정당 IL2CPP 호출 2회로 축소.
  - 영상 끝 도달 및 BGA 없음 상태 즉시 스킵, `Verbose`가 아닐 때 통계 생략.
- **검증:** Release 빌드 경고 0, 로직 테스트 332개 통과.

## 2026-12-12 — v0.18.1
- **내용:** 시네마(BGA) 개선 및 릴리스.
  1. BGA 쿼드 `Default`/-22 레이어 배치 (펫·그림자 아래).
  2. `시네마소리` 기본값 `true` 복구 (`config.txt` v11, `false`로 끌 수 있음).
  3. 식스타게이트 레거시 모드(`sxtg2` `BGABGMSyncHook`)의 `0.1초` 주기 하드 시크(`>0.5초`)·소프트 동기화(`±2%`/`±5%`, 히스테리시스 `0.05s`/`0.01s`) 이식 및 BGM 25% 이상 구간 BGA 비루프 끝 정지(`BgaSyncRules`).
- **검증:** Release 빌드 경고 0, 로직 테스트 332개 통과.

## 2026-12-12 — v0.18.0
- **내용:** 프레임 고정 설정과 게임 '화면조정'(프레임·수직 동기화) 양방향 동기화 (`FrameRateGameSync`, 규칙 `FrameRateSyncRules`).
  - 시작 때 cfg 값을 `DataHelper.fps`·`vsync_sets`에 써 넣고 (`MainManager.InitGraphic` Prefix), 게임 화면에서 바꾸면 cfg에 저장.
  - 게임 화면 프레임 선택지는 `60`·`120`·`240`·`제한 없음`.
- **검증:** 게임 실행으로 시작 동기화·오류 0건 확인, 화면 표시 및 화면 변경 저장은 미확인. 로직 테스트 328개.

## 2026-12-11 — v0.17.77 (71~85차 전수 감사: v0.17.63 ~ v0.17.77)
- **내용:** 71~85차 전수 감사 15회를 `v0.17.63`~`v0.17.77`로 각각 릴리즈.
- **주요 개선:**
  - `FrameRateLock` `NoInlining` JIT 경계 격리.
  - 오프라인 샌드박스·스킨·준비화면·커버·승리배너·체력바 예외 `ErrorOnce`/`WarningOnce` 통일.
  - `ProgressBarPatch`·`JudgmentBar`·`InputOverlay.Colors`·`AgingCurveOverlay`·`HiddenUnlockGuide` 관리 코드 `System.Math` 전환.
  - `HwaBattleMediaController`·`PnlMusicDiagnostics`·`InputOverlay.Config*`·`HwaMenuBgmController` 불필요한 `.ToLowerInvariant()`/문자열 할당 제거.
  - `HwaSyncManager` 비-배틀 프레임 `Time.deltaTime` 호출 제거.
  - `AccuracyMath` 음수/범위 클램프 및 단위 테스트 2종 추가.
- **검증:** Release 빌드 경고 0, 로직 테스트 327개 통과, `CODE_REFERENCE`·링크 검증 통과, 인게임 실기 미확인.

## 2026-12-10 — v0.17.62
- **내용:**
  - 수직동기화·120fps 자동 고정 (`FrameRateLockPatches`, `EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`; 게임의 `GraphicSettings.SetFps`·`FrameRateLimiter.Start`(60 상한) 뒤와 씬 로드마다 재적용, 수직동기화 켬이면 실제 프레임 = 모니터 주사율).
  - `[HitchProbe]`·`[KeysoundProbe]`·Discord 종료 로그 Verbose 전용 전환(사용자 요청).
- **검증:** 게임 실행으로 패치 설치·오류 0건 확인, 실제 프레임 수치는 미확인.

## 2026-12-10 — v0.17.61 (56~70차 전수 감사: v0.17.47 ~ v0.17.61)
- **내용:** 56~70차 전수 감사 15회를 `v0.17.47`~`v0.17.61`로 각각 릴리즈.
- **주요 개선:**
  - `HwaResourceManager.Watcher` 감시자 이벤트 해제·정리.
  - Unity `Object` 네이티브 생존 검사(`== null`) 및 비디오 쿼드·앨범 복제 null 가드.
  - `HwaSyncManager`·`AgingCurveOverlay` 관리 코드 `System.Math` 전환.
  - `StageBattleCleanup`·`InjectButtonState` 중복 제거.
  - 배틀·노트·싱크·씬·입력·결과·차트·메뉴·오프셋 훅 예외 `ErrorOnce`/`WarningOnce` 통일.
- **검증:** Release 빌드 경고 0, 로직 테스트 325개·CI 통과, 인게임 실기 미확인.

## 2026-12-10 — v0.17.46
- **내용:** 플레이 설정 화면 "일반 설정"/"고급 설정" 라벨이 16:9에서 화면 밖으로 잘리던 바닐라 레이아웃을 `PnlPlaySetting_OnEnablePnl_LabelFit_Patch`로 보정.
- **검증:** 인게임 실기 확인 (상세는 [HANDOVER_NOTES.md](../../docs/architecture/HANDOVER_NOTES.md) 1절 "메뉴 UI 레이아웃 보정"). UI 실측은 `UnityInfoBridge`를 `Mods`에 임시로 넣어 수행하고 끝나면 제거.

## 2026-12-09 — v0.17.41 (37~51차 전수 감사: v0.17.27 ~ v0.17.41)
- **내용:** 37~51차 전수 감사 15회를 `v0.17.27`~`v0.17.41`로 각각 릴리즈.
  - `v0.17.27`에 기믹 차트 진단 로그 자동 기록(`GimmickDiagGate`)과 체력바 없는 판 렉 수정(`HealthBarSearchGate`, 84-0 인게임 확인)을 함께 배포.
- **37~51차 요지:**
  - 타격·프레임마다 불리는 훅의 `catch`는 `ModLogger.ErrorOnce`/`WarningOnce`로 첫 1회만 스택을 남김(업데이트로 매번 예외를 던질 때 로그 I/O 렉 방지).
  - `TextNormalizer` 정규식 시간 제한 `100ms` → `1초`·시간 초과 시 원문 반환(CI에서 BMS 파싱 실패로 드러난 실제 버그).
  - 실행 중 로그 레벨 변경 즉시 반영, `AtomicFile` 교체 재시도, 세이브 정리 3단계 개별 격리.
  - BMS 같은 틱 노트 안정 정렬·미정의 BPM 별칭 경고, 빈 기록 파일 무시.
- **알려진 한계 (v0.17.27부터):** 기믹 곡 바로 다음 일반 곡의 판별 전 호출 몇 줄(`IsSelectFoolQaActSong`·`FoolHandler`, 실측 3줄)이 진단 로그에 남음.
- **검증:** Release·`SignatureDumper` 빌드 경고 0, 로직 테스트 325개 통과, 인게임 실기 확인은 하지 않음.
