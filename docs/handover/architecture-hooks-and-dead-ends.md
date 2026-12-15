# 아키텍처 원칙 · 핵심 훅 · 막다른 길 (Dead Ends)

이 문서는 `muse dash test`의 핵심 설계 원칙, 주요 Harmony 훅, 대표 막다른 길 및 관련 아키텍처 문서 라우팅을 정리합니다.
상세 설계 의도·실측 기록·막다른 길 전체(27건)는 반드시 [HANDOVER_NOTES.md](../../docs/architecture/HANDOVER_NOTES.md)를 먼저 확인한 뒤 해당 영역을 수정/디버깅하십시오.

## 1. 핵심 설계 원칙 ([HANDOVER_NOTES.md](../../docs/architecture/HANDOVER_NOTES.md) 1절 참조)

### 패치 격리 및 예외 안전
- `[assembly: HarmonyDontPatchAll]`을 선언하고 `PatchInstaller.ApplyAll`을 통해 사전 JIT 및 부분 적용을 수행합니다.
- 기능 단위 장애 격리를 위해 `FeatureGuard`를 사용합니다.
- 모든 Harmony Prefix/Postfix 본문은 반드시 `try` 블록으로 감쌉니다.

### 커스텀 채보 · 난이도 · 판정
- **난이도 해석:** 배틀 중에는 `ResolveBattleDifficulty`, 메뉴에서는 `ResolveSelectedDifficulty`로 구분해 처리합니다.
- **AP 판정:** `VictoryDataCache.IsAllPerfect` 단일 경로로 판정하며, `NoInlining` 격리 및 리플렉션 실패 시 `-1` 반환 정책을 따릅니다.
- **강제 퍼펙트(Auto/Force Perfect):** `m_TimeNodeOrders`의 `result`만 승격하며 `isPerfectNode`는 변경하지 않습니다. 해제 시에는 `TimeNodeOrderBackup`으로 복원합니다.

### 미디어 · 진행바 · 세이브 보호
- **배틀 BGM/BGA 주입 및 재생:** 주입은 `PlayReadyGo` / `OnStageStart`에서 시작하고, 실제 재생은 `FixedOffset`에서 시작합니다.
- **진행바 계산 공식:** `timeFromMusicStart ÷ 커스텀 음원 길이`
- **메뉴 미리듣기:** 스트리밍 방식을 사용하며, 정지/전환 후 3초 유예를 둔 뒤 클립을 파괴합니다.
- **세이브 오염 방지:** `DataManager.Save` Prefix에서 커스텀 선택 인덱스(`1999`)를 바닐라 값으로 임시 치환해 세이브 오염을 막습니다(`SaveSelectionGuard`).

### 커스텀 Spine 스킨
- **좌표·스케일 규약:** 좌표 ½ / `scale` × 2 (2026-12-05 원본 에셋 대조로 실측 확인).
- 게임 Spine 에셋 전체 구조, 액션 계약, PMA 세부 사항은 [SPINE_STRUCTURE.md](../../docs/architecture/SPINE_STRUCTURE.md)를 참조하고, 분석 도구는 `tools/spine/`을 사용합니다.

### 로그 레벨 정책
- **Info:** 곡·작업당 요약 1줄만 출력합니다.
- **Verbose:** 열거 항목, 반복 호출, 상세 진단 로그는 Verbose 레벨로 기록합니다.

### 패치 배치 및 네이밍 규칙 ([CODE_REFERENCE.md](../../docs/architecture/CODE_REFERENCE.md) 12절 참조)
- **폴더 배치:**
  - 모든 Harmony 패치는 `Patches/` 아래 기능별 폴더(`Chart` · `Battle/*` · `Media` · `Menu/*` · `Save` · `Sandbox` · `Skin`)에 배치합니다.
  - 게임 동작을 바꾸지 않는 관찰·로그 전용 코드만 `Diagnostics/`에 둡니다(옮기기 전 본문 전체를 확인).
- **클래스 명명:**
  - 대상 메서드가 하나인 패치: `대상타입_메서드[_역할]_Patch`
  - 여러 메서드에 걸쳐 거는 기능 묶음: `기능Patches`
- **속성 및 네임스페이스:** 속성은 `[HarmonyPatch]`를 사용하고, 네임스페이스는 `muse_dash_test` 하나로 통일합니다.

## 2. 핵심 훅 목록 ([HANDOVER_NOTES.md](../../docs/architecture/HANDOVER_NOTES.md) 2절 참조)

- **차트 · 스테이지 데이터:**
  - `DBStageInfo.SetRuntimeMusicData`
  - `StageBattleComponent.GetMusicDataFromStageInfo`
  - `IsIgnoreCurrentNoteChecking`
  - `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex`
- **스킨 · Spine:**
  - `SpineActionController.Init` / `PlayByKey`
- **판정 · 정확도:**
  - `TaskStageTarget.GetAccuracy*`
  - `GameTouchPlay.TouchResult` / `InitTimeNodeOrder`
- **미디어 · 오프셋 · 배틀 진입:**
  - `PnlReadyToggle.PlayReadyGo` / `OnStageStart`
  - `StageBattleComponent.FixedOffset` / `FixedMusicOffset`
- **세이브 · DLC:**
  - `DataManager.Save`
  - `SteamApps.BIsDlcInstalled` / `GetEarliestPurchaseUnixTime` / `SteamManager.DLCVerify`

## 3. 대표 막다른 길 (전체 27건은 [HANDOVER_NOTES.md](../../docs/architecture/HANDOVER_NOTES.md) 3절 참조)

1. 강제 퍼펙트에서 `isPerfectNode = true`로 설정 금지 (홀드 노트가 조기 종료됨).
2. `FixedMusicOffset`만 단독 후킹 금지 (`FixedOffset` 내부에 인라인됨).
3. 노트 속도를 `dt`만으로 변경하거나 속도 2·3 프리팹 끝자리를 `_1`로 두기 금지.
4. 메뉴 미리듣기 클립 즉시 파괴(FMOD 크래시) 및 풀 디코딩(메인 스레드 렉) 금지.
5. `sldProgress.value` 기준으로 `bgmSource.time` 역-시크(seek) 금지.

## 4. 관련 기존 아키텍처 및 레퍼런스 문서

- [HANDOVER_NOTES.md](../../docs/architecture/HANDOVER_NOTES.md) — 상세 설계 의도(1절), 핵심 훅(2절), 막다른 길 27건(3절) 및 실측 기록 전체
- [CODE_REFERENCE.md](../../docs/architecture/CODE_REFERENCE.md) — 코드 구조 및 패치 배치·이름 규칙(12절)
- [SPINE_STRUCTURE.md](../../docs/architecture/SPINE_STRUCTURE.md) — Spine 에셋 전체 구조·액션 계약·PMA
- [AUDIT_2026-11-14.md](../../docs/architecture/AUDIT_2026-11-14.md) — 코드 감사 이력
- [NOTE_REFERENCE.md](../../docs/guides/NOTE_REFERENCE.md) — 노트·프리팹 레퍼런스 (6절: 씬 07·08 보스 동작 번호 규약)
