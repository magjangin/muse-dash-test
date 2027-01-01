# 변경 이력

`tools/release.ps1`이 `## [<버전>]` 항목 본문을 GitHub 릴리즈 노트로 씁니다. 버전은 `muse dash test/Core/ModInfo.cs`의 `ModInfo.Version`과 같아야 합니다.
v0.16.0 이전 이력은 [GitHub 릴리즈 목록](https://github.com/magjangin/muse-dash-test/releases)과 `git log --oneline`을 보십시오.

## [0.18.7] - 2027-01-01

씬 리다이렉션 시 보스 대포 연기 파티클이 나오지 않던 버그를 수정하고, 보스 톱니(`xx=09`)를 dt 권장표에 포함합니다(Release 빌드 경고 0, 로직 테스트 339개 통과, 1·2·10·12번 씬 인게임 실기 확인 완료).

### 고침 · 개선
- **보스 `m_CurBossIndex` 동기화로 대포 연기 파티클 복구** (`Patches/Battle/Scene/BossPatch.cs`):
  - `GameMusicScene.LoadScene` 리다이렉션 후 `InitBossObject` 시점에 `m_BossObjects`는 아직 `null`이고 `m_CurBossIndex`가 숙주 씬 값(`5`)으로 남아 있어 보스 대포 연기 등 이펙트가 출력되지 않던 문제를 수정했습니다.
  - `Boss_InitBossObject_Patch.Postfix`에서 커스텀 차트 적용 중이고 `isLast=True`일 때 `m_CurBossIndex`를 리다이렉션된 `scene`으로 동기화합니다.
- **보스 톱니(`xx=09`) dt 권장표 추가** (`Bms/BmsDtTable.cs`, `BmsDtTableTests.cs`, `docs/guides/DT_RECOMMENDED_TABLE.md`):
  - 11개 씬 게임 번들 실측 결과(`boss_1_nor_21/18/15`, `boss_2_nor_23/20/17`, 5번 씬 톱니2=`31/28/24`)에 따라 보스 톱니를 `DtFamily.BossProjectile`로 분류하고 5번 씬 톱니2(`050907`~`050912`)에 `1.07 / 1.03 / 0.83`을 적용합니다.

## [0.18.6] - 2026-12-30

일반·보스 샌드백 연타 시 캐릭터 모션을 동시치기(`char_bighit`, 복싱 모션)로 바꾸는 격리 패치를 추가하고 설정 토글을 제공합니다(Release 빌드 경고 0, 인게임 실기 확인 완료).

### 추가
- **샌드백 복싱 모션(`char_bighit`) 교체 패치** (`Patches/Battle/Notes/SandbagDoubleMotionPatch.cs`):
  - 일반 샌드백(`04yy`)·보스 샌드백(`0113`·`0114`) 전용 진입점인 `MultHitEnemyController.OnCharacterOneHit()`과 린&렌 전용 `MultiGirlActionController.ActionMultiHits(int)` 두 곳만 가로채 `char_multihit_start` 대신 `char_bighit`(`double_hit_1` / `double_hit_2`)를 재생합니다.
  - `SpineActionController.Play`/`PlayByKey`, 캐릭터 `actionData`, `GirlActionController.Attack*` 등 공용 경로는 건드리지 않아 일반·공중·롱노트 모션에는 영향이 없습니다.
- **`MelonPreferences.cfg` 토글 추가** (`Core/ModConfig.cs`): `EnableSandbagDoubleMotion`(기본 `true`)으로 언제든 켜고 끌 수 있습니다(`false`면 바닐라 연타 모션으로 즉시 복귀).

## [0.18.5] - 2026-12-30

보스 원거리 전환(`0111`·`0112`)과 보스 샌드백(`0113`·`0114`)을 BMS에서 정상 동작하도록 지원합니다(Release 빌드 경고 0, 로직 테스트 339개 통과, 보스 샌드백·일반 샌드백 인게임 실기 확인).

### 추가 · 고침
- **보스 원거리 1↔2 전환 매핑 추가** (`Bms/BmsWavParser.cs`): `xx=01` 전환 테이블(`XxyyTransitionMap`)에 `0111`(`atk_1_to_2`)과 `0112`(`atk_2_to_1`)을 빈 트리거(`NoteType=0`, `empty_000`)로 등록했습니다.
- **보스 샌드백(`0113`·`0114`) 규격 수정** (`Bms/BmsWavParser.cs`, `Bms/BmsDtTable.cs`, `Patches/Chart/DBStageInfoExperimentChart.Resolve.cs`):
  - `0113`(`multi_atk_48`)과 `0114`(`multi_atk_48_end`)를 `NoteType=8`(Sandbag), `prefab_name=boss_multihit_160`, `key_audio=sfx_mezzo_1`로 파싱해 `BmsNoteMatcher`가 시작·끝 쌍으로 길이를 계산하도록 고쳤습니다.
  - `IsOfficialRowNoteType`에 `NoteTypes.Sandbag`을 포함해 공식 `notedata` 행(`ibms_id`·`damage`·`fever` 등)을 복제하고, 보스 샌드백의 기본 `dt`를 48프레임 돌진 애니메이션에 맞춘 `1.6`초로 지정했습니다(`BmsDtTable`에서도 `NoteType=8`이 `FixedEvent` `dt=0`으로 덮어쓰이지 않게 분기).
- **문서·테스트 갱신** (`docs/guides/NOTE_REFERENCE.md`, `BmsWavParserTests.cs`): `0111`~`0114` 매핑 표와 단위 테스트를 반영했습니다.

## [0.18.4] - 2026-12-15

샌드백·톱니·해머·라이더의 자동 프리팹 이름을 게임 공식 이름에 맞춥니다(Release 빌드 경고 0, 로직 테스트 339개 통과, 인게임 실기 미확인).

### 고침
- **자동 프리팹 이름** (`Bms/BmsPrefabNames.cs`): WAV 파일 이름이 UID(와 한글 설명)뿐일 때 만드는 이름이 일부 계열에서 게임에 없는 이름이었습니다. 샌드백 `{uid}_nor_/down_`, 보스 톱니 `_{1|2}_nor_`, 해머·라이더 `yy` 07~12의 상승·하강 방향, 톱니 `yy` 07~18을 `notedata`의 `prefab_name`에 맞췄습니다.

## [0.18.3] - 2026-12-14

시네마(BGA) 곡 진입 시 첫 프레임 전에 하얀 화면이 깜박이던 현상을 수정합니다(Release 빌드 경고 0, 로직 테스트 332개 통과).

### 고침
- **시네마(BGA) 곡 진입 시 하얀색 깜박임 제거** (`HwaBattleMediaController.Video.cs`, `HwaSyncManager.cs`):
  - `TryPlayVideo()`에서 BGA 쿼드 생성 시 `renderer.enabled = false`로 숨긴 채 `Prepare()`를 진행하고, 공유 비디오 머티리얼의 초기 텍스처도 `Texture2D.blackTexture`로 설정해 `_MainTex`가 비어 있는 동안 흰색 사각형이 화면을 덮지 않게 했습니다.
  - `HwaSyncManager.HandleBattleSynchronization()`에서 `Play()` 호출 후 첫 비디오 프레임이 실제로 디코딩(`isPrepared && isPlaying && frame >= 0`)되면 `RevealVideoQuadIfReady()`로 렌더러를 켜도록 했습니다.

## [0.18.2] - 2026-12-12

BGA 소리 설정을 `MelonPreferences.cfg`에도 추가하고 BGA-BGM 동기화의 IL2CPP 호출을 경량화합니다(Release 빌드 경고 0, 로직 테스트 332개 통과).

### 추가 · 개선
- **`MelonPreferences.cfg`에 BGA 소리 토글(`EnableCinemaAudio`) 추가** (`Core/ModConfig.cs`, `HwaBattleMediaController.Video.cs`, `HwaSyncManager.cs`): `save custom key/config.txt`의 `시네마소리`와 함께 `UserData/MelonPreferences.cfg`의 `EnableCinemaAudio`(기본 `true`)로도 BGA 영상 소리를 켜고 끌 수 있습니다.
- **BGA-BGM 동기화 경량화** (`HwaSyncManager.cs`):
  - BGA가 없는 곡은 진행바만 갱신하고 동기화 타이머·IL2CPP 조회를 즉시 건너뜁니다.
  - 체크 주기를 `0.2초`로 조정하고, `length`·`isLooping`·`canSetPlaybackSpeed`·`playbackSpeed`·`clip.length`를 시작 시 1회만 읽어 캐싱해 보정 시 IL2CPP 호출을 `bgaPlayer.time`과 `bgmSource.time` 2회로 줄였습니다.
  - 비루프 BGA가 끝에 도달하면 이후 동기화 체크를 중단하고, 드리프트 통계 누적은 `Verbose` 로그가 켜져 있을 때만 수행합니다.

## [0.18.1] - 2026-12-12

BGA 정렬 순서 수정, `시네마소리` 기본값 복구, 식스타게이트 레거시 모드(`sxtg2`) BGA-BGM 동기화 이식(Release 빌드 경고 0, 로직 테스트 332개 통과).

### 추가 · 개선
- **BGA 소리(`시네마소리`) 기본값 복구** (`InputOverlay.Config*.cs`, `HwaBattleMediaController.Video.cs`): `시네마소리` 기본값을 다시 켬(`true`)으로 되돌렸습니다(`config.txt` v11). BGM과 겹쳐 들릴 때는 `save custom key/config.txt`에서 `시네마소리=false`로 끌 수 있습니다.
- **식스타게이트 레거시 모드(`sxtg2` `BGABGMSyncHook`) BGA 동기화 이식** (`Core/BgaSyncRules.cs`, `HwaSyncManager.cs`):
  - `0.1초` 간격으로 BGA와 BGM의 재생 시각 차이를 확인해 `0.5초` 초과 오차는 하드 시크 후 `1.0x` 복귀, `0.05초` 초과(조정 중에는 `0.01초` 초과) 오차는 `±2%` / `±5%` 속도로 부드럽게 맞춥니다.
  - BGM의 25% 미만인 짧은 영상만 루프 재생하고, BGM보다 짧은 일반 BGA가 끝났을 때는 `0초`로 되감지 않습니다.

### 고침
- **시네마를 켜면 펫과 캐릭터 그림자가 BGA에 가려지던 문제**: BGA 정렬 레이어로 쓴 `Background`가 이 게임에 없어 `Default` 순서 -17로 들어갔고, 펫(-20)·그림자(-21)보다 위에 그려졌습니다. BGA를 `Default` 순서 -22로 내렸습니다(씬 1~12 배경 -27 이하·피버 배경 -23 이하는 그대로 가림). 12번 씬의 앞쪽 조명(`s12_light_near`)은 이제 BGA 위에 보입니다.

## [0.18.0] - 2026-12-12

프레임 고정과 게임 그래픽 설정 화면을 같은 값으로 맞춥니다(빌드 경고 0, 로직 테스트 328개 통과, 게임 실행으로 시작 동기화·오류 0건 확인).

### 추가
- **수직동기화·프레임 제한 게임 설정 동기화** (`FrameRateGameSync.cs`, `Core/FrameRateSyncRules.cs`): 예전에는 모드가 실제 값만 덮어써서 게임 '화면조정'에는 60 FPS가 보이는데 실제로는 120fps로 도는 식으로 어긋났습니다.
  - 게임을 켤 때 모드 설정값(`LockedFrameRate`·`FrameRateLockVSync`)을 게임 설정에 써 넣어, 설정 화면에도 같은 값이 보입니다.
  - 게임 화면에서 프레임 설정이나 수직 동기화를 바꾸면 그 값이 `MelonPreferences.cfg`에 저장되고 바로 적용됩니다(다음 실행에도 유지).
  - 게임 화면의 프레임 선택지는 60·120·240·제한 없음입니다. cfg에 그 밖의 값(예: 144)을 쓰면 적용은 되지만 화면에는 다른 값이 보이며, 시작 때 경고 한 줄을 남깁니다.

## [0.17.77] - 2026-12-11

85차 감사(문서화 마무리) — 71~85차 연속 감사(`v0.17.63`~`v0.17.77`) 인수인계·감사 이력·문서 정합성 검증 마무리(빌드 경고 0, 로직 테스트 327개 통과).

- **감사 이력·인수인계 문서 최신화 (`AGENTS.md` · `docs/architecture/AUDIT_2026-11-14.md`)**: 71~85차 연속 감사에서 수행한 JIT 경계 격리(`NoInlining`), Unity 생존 검사, 관리 코드 `System.Math` 전환, 비-Verbose/문자열 할당 제거, 전 영역 예외/경고 1회 기록(`ErrorOnce`/`WarningOnce`) 통일, `AccuracyMath` 경계 방어 및 단위 테스트 보강 요지를 기록했습니다.
- **문서·코드 대조 검증 (`tools/check-code-reference.ps1`)**: 전체 소스 파일 대조 및 마크다운 상대 링크 무결성 검증을 통과했습니다.

## [0.17.76] - 2026-12-11

84차 감사 — 승리 배너·체력바 매니저(`VictoryBannerPatch` · `HywStageManager`) 예외/경고 1회 기록 통일(빌드 경고 0, 로직 테스트 327개 통과).

- **승리 화면·기록 저장 예외/경고 1회 제한 (`VictoryBannerPatch`)**: `OnShowVictory` · `TrySaveCustomRecord`의 `ModLogger.Error`/`Warning` 5곳을 `ErrorOnce`/`WarningOnce`로 전환했습니다.
- **체력바 주기 갱신 경고 1회 제한 (`HywStageManager`)**: 0.1초 주기로 실행되는 체력바 수정 루프의 `ModLogger.Warning`을 `ModLogger.WarningOnce`로 전환해 업데이트 불일치 시 반복 로그를 차단했습니다.

## [0.17.75] - 2026-12-11

83차 감사 — 정확도 계산 경계 방어(`AccuracyMath`) 및 `LogicTests` 단위 테스트 보강(빌드 경고 0, 로직 테스트 327개 통과).

- **음수/미판독 판정 수 클램프 (`AccuracyMath`)**: `ComputeTrueAccuracy` · `ComputeTrueAccuracyNew`에서 음수 입력을 `CountForRecord`로 0 이상으로 보정하고 결과 비율을 `[0, 1]`로 클램프해 비정상 입력 시 음수 정확도가 나오지 않도록 했습니다.
- **단위 테스트 추가 (`AccuracyMathTests`)**: 음수 입력 및 상한 클램프를 검증하는 테스트 2종을 추가했습니다(총 327개 통과).

## [0.17.74] - 2026-12-11

82차 감사 — 커버 이미지·곡 메타데이터(`CoverImageManager` · `MusicButtonCellPatch` · `PnlMusicOverride` · `PnlMusicDiagnostics`) 예외/경고 1회 기록 통일(빌드 경고 0, 로직 테스트 325개 통과).

- **커버 로드·LRU·진단 경고/예외 1회 제한 (`CoverImageManager` · `MusicButtonCellPatch`)**: 파일 잠금(`IOException`/`UnauthorizedAccessException`) 재시도 허용은 유지하면서 곡별 1회 경고(`WarningOnce`)로 로그 폭주를 막고, 캐시 초기화·진단 로깅·`ImgCover` 누락 경고를 `WarningOnce`/`ErrorOnce`로 통일했습니다.
- **준비 화면 메타데이터·바인딩 예외 1회 제한 (`PnlMusicDiagnostics` · `PnlMusicOverride`)**: `ApplyPrepMusicInfo`와 `BuildBinding`의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 전환했습니다.

## [0.17.73] - 2026-12-11

81차 감사 — 준비 화면·선택 곡명(`PnlPreparationPatch` · `SetSelectedMusicNameTxtPatch`) 예외 1회 기록 통일 및 JIT 경계 격리(빌드 경고 0, 로직 테스트 325개 통과).

- **예외 1회 제한 및 비-Verbose `ToString()` 방지 (`PnlPreparationPatch`)**: 8곳의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 통일하고, `OnDownloadBestReport`의 `__instance.ToString()` 호출을 `ModLogger.IsLevelEnabled(ModLogLevel.Verbose)`로 감쌌습니다.
- **JIT 경계 격리 및 예외 1회 제한 (`SetSelectedMusicNameTxtPatch`)**: `Apply`에 `[MethodImpl(MethodImplOptions.NoInlining)]`을 추가하고 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 전환했습니다.

## [0.17.72] - 2026-12-11

80차 감사 — 미디어 싱크·메뉴 BGM 탐색(`HwaSyncManager` · `HwaMenuBgmController.SourceAndMemory`) 비-배틀 프레임 비용 제거 및 로깅 가드(빌드 경고 0, 로직 테스트 325개 통과).

- **비-배틀 프레임 `Time.deltaTime` IL2CPP 호출 제거 (`HwaSyncManager`)**: `HandleBattleSynchronization`에서 `battleActive` · `ShouldApplyExperimentChart` 조기 반환을 `syncCooldownTimer` 감산 앞으로 옮겨 메뉴 화면에서 매 프레임 `Time.deltaTime`을 읽지 않도록 했습니다.
- **메뉴 BGM 탐색 비-Verbose 할당 및 NRE 방어 (`HwaMenuBgmController.SourceAndMemory`)**: `FindMenuAudioSource`의 `.ToLowerInvariant()` 호출을 제거하고 `ModLogger.IsLevelEnabled(ModLogLevel.Verbose)` 및 `clip != null` 가드로 감쌌습니다.

## [0.17.71] - 2026-12-11

79차 감사 — 설정 파일 직렬화·파싱(`InputOverlay.ConfigFile` · `InputOverlay.Config`) 불필요한 문자열 할당 제거 및 null 가드(빌드 경고 0, 로직 테스트 325개 통과).

- **불리언 직렬화 할당 제거 (`InputOverlay.ConfigFile`)**: `config.txt` 저장 시 13곳에서 쓰던 `.ToString().ToLowerInvariant()`를 리터럴 반환 헬퍼 `BoolStr`로 교체해 임시 문자열 할당 26건을 없앴습니다.
- **불리언 파싱 null 가드 및 할당 제거 (`InputOverlay.Config.ParseBool`)**: `null`/공백 입력 시 `val.Trim()` NRE를 방지하고 `.ToLowerInvariant()` 대신 `StringComparison.OrdinalIgnoreCase` 비교를 사용하도록 개선했습니다.

## [0.17.70] - 2026-12-11

78차 감사 — 미디어·진단(`HwaBattleMediaController` · `PnlMusicDiagnostics`) `.ToLowerInvariant()` 문자열 할당 제거(빌드 경고 0, 로직 테스트 325개 통과).

- **문자열 소문자 변환 할당 제거**: `HwaBattleMediaController.LooksLikeBattleAudio`와 `PnlMusicDiagnostics.AudioClip` · `PnlMusicDiagnostics.Extraction`의 `.ToLowerInvariant()` 호출을 `StringComparison.OrdinalIgnoreCase` 기반 비교로 교체해 불필요한 임시 문자열 할당을 없앴습니다.

## [0.17.69] - 2026-12-11

77차 감사 — 에이징 커브·히든 해금 가이드(`AgingCurveOverlay` · `HiddenUnlockGuide.Placement`) `System.Math` 전환 및 경고 1회 통일(빌드 경고 0, 로직 테스트 325개 통과).

- **관리 코드 `System.Math` 전환 (`AgingCurveOverlay` · `HiddenUnlockGuide.Placement`)**: `Mathf.RoundToInt` · `Mathf.Min` · `Mathf.Max` 호출 17곳을 `System.Math.Round` · `System.Math.Min` · `System.Math.Max`로 교체해 IL2CPP 경계 호출을 줄였습니다.
- **수동 1회 경고 플래그 제거 (`HiddenUnlockGuide.Placement`)**: `tabBarFallbackLogged` 수동 플래그를 제거하고 `ModLogger.WarningOnce`로 통일했습니다.

## [0.17.68] - 2026-12-11

76차 감사 — 배틀 HUD(`ProgressBarPatch` · `JudgmentBar` · `InputOverlay.Colors`) `System.Math` 전환(빌드 경고 0, 로직 테스트 325개 통과).

- **매 프레임·OnGUI IL2CPP `Mathf` 호출 제거**: `ProgressBarPatch`의 `Mathf.Max` · `Mathf.Clamp01`, `JudgmentBar`의 `Mathf.Clamp` · `Mathf.Clamp01`, `InputOverlay.Colors`의 `Mathf.Clamp01`을 순수 관리 코드 `System.Math.Max` · `System.Math.Clamp`로 전환했습니다.

## [0.17.67] - 2026-12-11

75차 감사 — AP 판정·효과음(`AllPerfectJudgePatch` · `AllPerfectSound`) 비-Verbose IL2CPP 문자열 마샬링 제거 및 null 가드(빌드 경고 0, 로직 테스트 325개 통과).

- **비-Verbose IL2CPP 문자열 마샬링 제거 (`AllPerfectJudgePatch` · `AllPerfectSound`)**: `font.name` 및 `clip.name` 읽기를 `ModLogger.IsLevelEnabled(ModLogLevel.Verbose)` 가드 안으로 옮겨 기본 로그 레벨에서 불필요한 네이티브 문자열 복사를 막았습니다.
- **경고 1회 제한 및 null 가드 (`AllPerfectJudgePatch`)**: HUD 폰트 null 경고를 `ModLogger.WarningOnce`로 전환하고, `GetAccuracy` · `GetTrueAccuracy` · `GetTrueAccuracyNew` Postfix에 `__instance != null` 가드를 추가했습니다.

## [0.17.66] - 2026-12-11

74차 감사 — 스킨 주입(`CustomSkinInjector` · `SkinInjectPatches`) Unity 생존 가드 및 JIT 경계 격리(빌드 경고 0, 로직 테스트 325개 통과).

- **Unity `Object` 네이티브 생존 검사 보강 (`CustomSkinInjector.PrimaryMaterialOfCore`)**: `asset?.atlasAssets` 대신 Unity `== null` 검사를 먼저 수행해 파괴된 `SkeletonDataAsset` 접근을 차단했습니다.
- **JIT 경계 격리 및 예외 1회 기록 (`SkinInjectPatches`)**: `TouhouLogic.ReplaceBadApple` Postfix의 IL2CPP 호출을 `[MethodImpl(MethodImplOptions.NoInlining)]` `ApplyCore`로 격리하고, `Init` · `OnControllerStart` · `ReplaceBadApple` Postfix 예외를 `ModLogger.WarningOnce`로 전환했습니다.

## [0.17.65] - 2026-12-11

73차 감사 — 태그·노트 식별 가드·키음 프로브(`CustomTagPatches` · `NoteIdentityGuardPatch` · `KeysoundProbe`) 예외 1회 기록 통일 및 Unity 생존 가드(빌드 경고 0, 로직 테스트 325개 통과).

- **수동 1회 에러 플래그 제거 (`CustomTagPatches` · `NoteIdentityGuardPatch`)**: `RefreshStageDisplayMusics`와 `IsIgnoreCurrentNoteChecking` 2곳의 수동 `bool loggedError`를 제거하고 `ModLogger.WarningOnce` · `ModLogger.ErrorOnce`로 통일했습니다.
- **Unity `Object` null 가드 보강 (`CustomTagPatches`)**: `TryGetCurrentTagIndex` · `TryResetCurrentTagIndex`의 `?.` 연산자를 Unity `!= null` 검사로 교체했습니다.
- **비-Verbose 예외 문자열 할당 방지 (`KeysoundProbe`)**: `LogErrorOnce` 진입 시 `ModLogger.IsLevelEnabled(ModLogLevel.Verbose)`를 먼저 확인해 비-Verbose 상태에서의 문자열 보간을 건너뜁니다.

## [0.17.64] - 2026-12-11

72차 감사 — 오프라인 샌드박스(`OfflineCustomSandbox` · `OfflineNetworkSandboxPatches`) 예외 1회 기록 통일(빌드 경고 0, 로직 테스트 325개 통과).

- **수동 1회 에러 플래그 제거 (`OfflineCustomSandbox`)**: `BIsDlcInstalled` · `GetEarliestPurchaseUnixTime` · `DLCVerify` 패치의 수동 `bool loggedError` 3개를 제거하고 `ModLogger.WarningOnce`로 통일했습니다.
- **네트워크/토스트 차단 훅 예외 1회 제한 (`OfflineNetworkSandboxPatches`)**: `StandardNetworkRequest` · `WebUtils.SendToUrl` · `ThinkingDataAnalyticsManager.InitSDK` · `GameAccountSystem.StartWebSocket` · `PnlRank.RefreshGeneral` · `ShowText` 토스트 차단 훅 6곳의 `ModLogger.Warning`을 `ModLogger.WarningOnce`로 전환해 반복 호출 시 로그 폭주를 막았습니다.

## [0.17.63] - 2026-12-11

71차 감사 — 프레임 고정 패치(`FrameRateLockPatches`) JIT 경계 격리 및 비-Verbose 문자열 할당 제거(빌드 경고 0, 로직 테스트 325개 통과).

- **JIT 경계 격리 (`FrameRateLock.Apply`)**: Unity IL2CPP 프로퍼티(`QualitySettings.vSyncCount`, `Application.targetFrameRate`) 접근을 `[MethodImpl(MethodImplOptions.NoInlining)]`으로 격리해 게임 업데이트 시 Harmony `Postfix`가 JIT 단계에서 깨지지 않고 `ErrorOnce`로 안전하게 잡히도록 보강했습니다.
- **비-Verbose 문자열 할당 제거**: 첫 프레임 고정 적용 시 `ModLogger.IsLevelEnabled(ModLogLevel.Verbose)`가 꺼져 있으면 안내 문자열 보간을 건너뛰도록 했습니다.

## [0.17.62] - 2026-12-10

수직동기화·120fps 자동 고정과 배틀 진단 로그 정리(빌드 경고 0, 로직 테스트 325개 통과, 게임 실행으로 패치 설치·오류 0건 확인).

### 추가
- **수직동기화·120fps 자동 고정** (`FrameRateLockPatches.cs`): 게임이 시작·그래픽 설정 변경(`GraphicSettings.SetFps`)·`FrameRateLimiter.Start`(60fps 상한)·씬 전환 때 프레임 설정을 바꿔도 모드 설정값으로 다시 씌웁니다. 새 설정 `EnableFrameRateLock`(기본 `true`), `FrameRateLockVSync`(기본 `true`), `LockedFrameRate`(기본 `120`). 수직동기화를 켜면 Unity가 목표 프레임 대신 모니터 주사율을 따르므로, 120Hz 화면에서 120fps입니다.

### 변경
- 배틀마다 남던 `[HitchProbe]` 끊김 요약, `[KeysoundProbe]` 키음 누락 요약·`F8` 덤프, `[DiscordRPC]` 종료 줄을 Verbose 전용으로 바꿨습니다. 키음 계측 훅은 Verbose가 아니면 아예 설치하지 않습니다(키음마다 돌던 계측 비용 제거).

## [0.17.61] - 2026-12-10

70차 감사(문서화 마무리) — 56~70차 연속 감사(v0.17.47~v0.17.61) 인수인계 및 감사 이력 문서 최신화(빌드 경고 0, 로직 테스트 325개 통과).

- **감사 이력·인수인계 문서 최신화 (`AGENTS.md` · `docs/architecture/AUDIT_2026-11-14.md`)**: 56~70차 연속 감사에서 수행한 Unity 생존 검사(`== null`), 리소스 정리(`DisposeBmsWatcher`), `System.Math` 전환, 중복 경로 통합(`StageBattleCleanup` · `InjectButtonState`), 전 영역 예외 1회 기록(`ErrorOnce`/`WarningOnce`) 요지를 `AUDIT_2026-11-14.md` 31절과 `AGENTS.md` 인수인계 요약에 기록했습니다.

## [0.17.60] - 2026-12-10

69차 감사 — 오프셋·딜레이 주입 훅(`OffsetHookPatches`) 예외 1회 기록 통합(빌드 경고 0, 로직 테스트 325개 통과).

- **수동 1회 에러 플래그 제거 및 `ErrorOnce` 통일 (`OffsetHookPatches`)**: 배틀 중 매 프레임 수차례 불리는 `DBStageInfo.delay` Getter와 `FixedOffset`·`FixedMusicOffset` Postfix의 수동 bool 플래그 3개(`loggedFixedOffsetError`·`loggedFixedMusicOffsetError`·`loggedDelayError`)를 제거하고 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.59] - 2026-12-10

68차 감사 — 태그·홈·설정 메뉴 패치(`CustomTagRegistrySupport` · `PnlMenuBgmStopPatch` · `PnlInputMobilePatch`) null 가드 및 예외 1회 기록(빌드 경고 0, 로직 테스트 325개 통과).

- **가상 앨범 복제 원본 null 가드 추가 (`CustomTagRegistrySupport.CreateAndInjectAlbumInfo`)**: `items[0]`이 null일 때 `MemberwiseClone()` 호출로 NRE가 나지 않도록 null 검사를 추가했습니다.
- **태그·홈·설정 훅 예외 1회 제한**: `CreateVirtualSongs`, `CreateAndInjectAlbumInfo`, `PnlMenu.OnEnable`, `PnlPlaySetting.OnAwake` 및 클릭 핸들러의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.58] - 2026-12-10

67차 감사 — 곡 선택·기록·셀 메뉴 패치(`PnlReportCardPatch` · `PnlStagePatchHelper` · `PnlRecordPatch` · `MusicButtonCellPatch`) 예외 1회 기록 전환(빌드 경고 0, 로직 테스트 325개 통과).

- **메뉴 UI 훅 예외 로그 폭주 방지**: 곡 전환·스크롤·리포트 카드 갱신 시 반복 호출되는 `RefreshBestRecord`, `ApplyTagTitle` 계열 3곳, `PnlRecord.RefreshRecord`, `MusicButtonCell.OnButtonClicked` Prefix/Postfix의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.57] - 2026-12-10

66차 감사 — 채보 주입(`DBStageInfoPatch` · `DBStageInfoExperimentChart`) null 가드 및 예외 1회 기록(빌드 경고 0, 로직 테스트 325개 통과).

- **`DBStageInfo.SetRuntimeMusicData` 인스턴스 null 가드 추가 (`DBStageInfoPatch`)**: `Postfix` 진입부에서 `__instance == null` 검사를 수행하고 미사용 `System.Reflection` 참조를 제거했습니다.
- **채보 주입 예외 1회 제한 (`DBStageInfoPatch` · `DBStageInfoExperimentChart`)**: `SetRuntimeMusicData`와 `ApplyExperimentChart`의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.56] - 2026-12-10

65차 감사 — 결과 화면·에이징 커브(`AgingCurveOverlay` · `AgingCurvePatches` · `VictoryLongTitleFixPatch`) 수학 연산 전환 및 예외 1회 기록(빌드 경고 0, 로직 테스트 325개 통과).

- **OnGUI IL2CPP `Mathf` 제거 (`AgingCurveOverlay`)**: 매 프레임 호출되는 `DrawResultCard`·`DrawMetricBar`의 `Mathf.Clamp`·`Mathf.Clamp01`을 순수 관리 코드 `Math.Clamp`로 교체했습니다.
- **수동 1회 로그 플래그 제거 및 `ErrorOnce` 통일 (`AgingCurveOverlay` · `AgingCurvePatches` · `VictoryLongTitleFixPatch`)**: 수동 bool 플래그 4개를 제거하고 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.55] - 2026-12-10

64차 감사 — 입력 브리지·진행바(`MouseTouchBridgePatches` · `ProgressBarPatch`) 중복 제거 및 예외 1회 기록(빌드 경고 0, 로직 테스트 325개 통과).

- **마우스/터치 홀드·릴리즈 주입 경로 통합 (`MouseTouchBridgePatches`)**: 동일 구조로 중복되어 있던 `InjectButtonHold`와 `InjectButtonUp`을 단일 헬퍼 `InjectButtonState`로 통합했습니다.
- **프레임당 입력·진행바 훅 예외 1회 기록 (`MouseTouchBridgePatches` · `ProgressBarPatch`)**: 수동 bool 플래그 5개를 제거하고 `ModLogger.ErrorOnce`로 통일했으며, `MusicProgressInit` Postfix도 `ErrorOnce`로 전환했습니다.

## [0.17.54] - 2026-12-10

63차 감사 — 보스·연출 씬 패치(`SleepyZzzTintPatch` · `BossPatch` · `ChristmasFestivalPatch`) Unity 생존 검사 및 예외 1회 기록(빌드 경고 0, 로직 테스트 325개 통과).

- **잠자는 요정 Zzz 색 억제 Unity 생존 검사 보강 (`SleepyZzzTintPatch`)**: `sac is null`을 Unity `op_Equality`(`sac == null`)로 교체해 파괴된 `SpineActionController` 접근을 차단했습니다.
- **보스·크리스마스 연출 훅 예외 1회 제한 (`BossPatch` · `BossPatch.DynamicSwap` · `ChristmasFestivalPatch` · `SleepyZzzTintPatch`)**: 매 액션·전환마다 불릴 수 있는 훅 9곳의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.53] - 2026-12-10

62차 감사 — `GameMusicScene` · `SceneFlow` 계열 훅 예외 1회 기록 전환(빌드 경고 0, 로직 테스트 325개 통과).

- **배틀 씬·전환 훅 예외 로그 폭주 방지 (`GameMusicSceneInitPatch` · `GameMusicScenePatch` · `GameMusicScenePreLoadEnemyPatch` · `GameMusicSceneRunPatch` · `SceneFlowPatch`)**: 게임 업데이트로 멤버가 바뀌거나 반복 호출되는 씬 전환·실행 훅 16곳의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 전환해 첫 1회만 스택 트레이스를 기록하도록 했습니다.

## [0.17.52] - 2026-12-10

61차 감사 — 배틀 라이프사이클(`StageBattleComponentPatch` · `PnlBattleGameStartPatch`) 중복 정리 통합 및 예외 1회 기록(빌드 경고 0, 로직 테스트 325개 통과).

- **배틀 종료·해제·재시작 정리 로직 단일화 (`StageBattleComponentPatch`)**: `Exit`·`Release`·`GameRestart` Postfix에 중복되어 있던 3벌의 상태 초기화·미디어 정지 코드를 `StageBattleCleanup.CleanupOnExitOrRestart` 단일 헬퍼로 통합했습니다.
- **배틀 훅 예외 1회 제한 (`StageBattleComponentPatch` · `PnlBattleGameStartPatch`)**: 각 라이프사이클 훅의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 통일하고, `PnlBattleGameStartPatch`의 미사용 `System.Reflection` 참조를 제거했습니다.

## [0.17.51] - 2026-12-10

60차 감사 — 메뉴 BGM(`AudioSource_SetClip_Patch` · `HwaMenuBgmController.SourceAndMemory`) Unity 생존 검사 및 문자열 할당 제거(빌드 경고 0, 로직 테스트 325개 통과).

- **Unity `Object` 네이티브 생존 검사 보강 (`AudioSource_SetClip_Patch.IsGameBgmSource`)**: `source is null`을 Unity `op_Equality`(`source == null`)로 교체해 파괴된 `AudioSource`의 `Pointer`/`gameObject` 접근을 차단했습니다.
- **오디오 소스 판별 문자열 할당 제거 및 예외 1회 기록 (`HwaMenuBgmController.SourceAndMemory`)**: `IsLikelySoundtrackSource`·`IsPlayingNonEffectSource`의 `.ToLowerInvariant()` 할당을 `IndexOf(..., StringComparison.OrdinalIgnoreCase)`로 바꾸고, `FindMenuAudioSource` 예외를 `ModLogger.ErrorOnce`로 제한했습니다.

## [0.17.50] - 2026-12-10

59차 감사 — 배틀 미디어(`HwaBattleMediaController.Video` · `Lifecycle`) Unity 생존 검사 및 예외 1회 기록(빌드 경고 0, 로직 테스트 325개 통과).

- **BGA 쿼드·렌더러 생존 가드 보강 (`HwaBattleMediaController.Video.TryPlayVideo`)**: `mainCam == null`, `CreatePrimitive` 결과 `quad == null`, `GetComponent<MeshRenderer>() == null`인 경우를 명시적으로 차단하고, 렌더러가 없으면 생성한 쿼드를 즉시 파괴해 고아 오브젝트 잔류를 막았습니다.
- **배틀 미디어 라이프사이클 예외 1회 제한 (`HwaBattleMediaController.Lifecycle`)**: `OnGameMusicStarted`·`PauseMedia`·`ResumeMedia`·`StopMedia`의 `catch`를 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.49] - 2026-12-10

58차 감사 — BGA 싱크(`HwaSyncManager` · `BattleStartSyncPatch`) 관리 코드 수학 전환 및 예외 1회 기록(빌드 경고 0, 로직 테스트 325개 통과).

- **BGA 드리프트 보정 IL2CPP `Mathf` 제거 (`HwaSyncManager.CorrectVideoDrift`)**: 주기적으로 호출되는 `Mathf.Min`·`Mathf.Abs`·`Mathf.Clamp`를 순수 관리 코드 `System.Math`로 교체해 불필요한 IL2CPP 네이티브 경계 호출을 없앴습니다.
- **싱크·배틀 시작 훅 예외 1회 제한 (`HwaSyncManager` · `BattleStartSyncPatch`)**: `HandleBattleSynchronization`의 수동 bool 플래그를 `ModLogger.WarningOnce`로 정리하고, `PlayReadyGo`·`OnStageStart`·`FixedOffset`·`FixedMusicOffset` 훅의 예외 기록을 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.48] - 2026-12-10

57차 감사 — 노트 패치(`GhostNoteAlphaHold` · `NoteAnimationSyncPatch`) Unity 생존 검사 및 예외 기록 보강(빌드 경고 0, 로직 테스트 325개 통과).

- **Unity `Object` 네이티브 생존 검사 보강 (`GhostNoteAlphaHold`)**: `GhostNoteIdentity.IsGhost`의 `controller is null`을 Unity `op_Equality`(`controller == null`)로 교체해 파괴된 IL2CPP `SpineActionController` 접근을 차단하고, `ApplyToCurrentAnimation` 진입부에도 동일 가드를 추가했습니다.
- **노트 지연 보정 훅 예외 1회 경고 (`NoteAnimationSyncPatch`)**: `PlayByKey` Postfix의 예외 처리를 `ModLogger.Verbose`에서 `ModLogger.WarningOnce`로 바꿔 업데이트 호환성 문제를 첫 1회만 경고로 남기도록 했습니다.

## [0.17.47] - 2026-12-10

56차 감사 — BMS 파일 감시자(`HwaResourceManager.Watcher`) 리소스 정리 및 로그 폭주 방지(빌드 경고 0, 로직 테스트 325개 통과).

- **감시자 이벤트 해제 및 정리 메서드 추가 (`HwaResourceManager.Watcher`)**: `InitializeBmsWatcher` 재초기화·실패 시 `FileSystemWatcher`의 5개 이벤트를 먼저 해제하고 `Dispose`하는 `DisposeBmsWatcher`/`DisposeBmsWatcherLocked`를 분리했습니다.
- **고빈도 파일 이벤트 예외 1회 제한 및 경로 비교 할당 제거**: `OnBmsWatcherError`와 `HandleBmsFileEvent`의 `ModLogger.Error`를 `ModLogger.ErrorOnce`로 바꾸고, 곡 폴더 접두사 비교 시 `fullSongDir + Path.DirectorySeparatorChar` 문자열 연결 할당을 인덱스 기반 구분자 검사로 대체했습니다.

## [0.17.46] - 2026-12-10

플레이 설정 화면 라벨 잘림 수정(인게임 실기 확인).

- **"일반 설정"/"고급 설정" 라벨이 화면 밖으로 잘리던 문제 (`PnlPlaySetting_OnEnablePnl_LabelFit_Patch`)**: 게임 프리팹이 두 구역을 화면보다 왼쪽으로 90 내밀어 두어, 16:9에서는 한글 라벨 첫 글자가 잘려 "반 설정"/"급 설정"으로 보였습니다(바닐라 문제). 패널이 열릴 때 라벨을 화면 안으로 옮기고 설정 줄 앞까지 넓혀 전체가 보이게 했습니다. 넓은 화면처럼 이미 화면 안이면 건드리지 않습니다.

## [0.17.45] - 2026-12-10

55차 감사 — `BmsParser` 안정 정렬 LINQ 할당 제거(빌드 경고 0, 로직 테스트 325개 통과).

- **BMS 노트 안정 정렬 LINQ 제거 (`BmsParser.ParseContent`)**: `OrderBy(Tick).ThenBy(Channel).ToList()`를 원본 인덱스 보존형 `Array.Sort` 제자리 덮어쓰기로 교체해, 같은 틱·같은 채널 노트의 선언 순서를 그대로 지키면서 LINQ 이터레이터 및 새 리스트 할당을 제거했습니다.

## [0.17.44] - 2026-12-10

54차 감사 — 판정바(`JudgmentBar`) 예외 로그 통합 및 관리 코드 수학 연산 전환(빌드 경고 0, 로직 테스트 325개 통과).

- **판정바 예외 로그 `ModLogger.ErrorOnce` 통일 (`JudgmentBar`)**: 매 타격마다 불리는 `RegisterHit`의 `ModLogger.Error`와 `OnGUI`·`TouchResult`의 수동 bool 플래그를 `ModLogger.ErrorOnce`로 통일해 로그 폭주 방지 및 중복 상태를 제거했습니다.
- **프레임당 IL2CPP `Mathf.Max` 호출 제거**: `TrimExpiredTicks`와 `DrawJudgmentBar`의 `Mathf.Max`를 순수 관리 코드 `Math.Max`로 교체했습니다.

## [0.17.43] - 2026-12-10

53차 감사 — 전역 효과음·판정 훅 예외 로그 폭주 방지(빌드 경고 0, 로직 테스트 325개 통과).

- **전역 효과음 뮤트 훅 예외 1회 제한 (`AllPerfectSound`)**: `AudioSource.PlayOneShot`마다 불리는 `ShouldPlayOneShot`과 `IsAllPerfect`의 `catch`를 `ModLogger.ErrorOnce`·`WarningOnce`로 바꿔 게임 업데이트 시 효과음 호출마다 스택 트레이스가 쏟아지는 로그 I/O 병목을 막았습니다.
- **강제 퍼펙트 판정 테이블 훅 예외 1회 제한 (`ForcePerfectPatch`)**: `PromoteTimeNodeOrders`·`RestoreTimeNodeOrders`·`InitTimeNodeOrder`의 예외 기록을 `ModLogger.ErrorOnce`로 통일했습니다.

## [0.17.42] - 2026-12-10

52차 감사 — 커버 스프라이트 메시 최적화 및 오토플레이 훅 예외 로그 폭주 방지(빌드 경고 0, 로직 테스트 325개 통과).

- **커버 PNG 스프라이트 `FullRect` 전환 (`CoverImageManager.TryGetOrLoad`)**: `Sprite.Create`가 기본 `Tight` 모드로 알파 윤곽 메시를 생성하느라 큰 커버 이미지마다 메인 스레드 비용이 늘던 것을 `SpriteMeshType.FullRect`로 바꿔 메시 생성 부하를 제거했습니다.
- **고빈도 오토플레이 훅 예외 로그 1회 제한 (`AutoPlayPatch`)**: `DBSkill.SetAutoPlay` 및 `BattleHelper.isAutoSleepy` 훅의 `catch`에서 `ModLogger.Error` 대신 `ModLogger.ErrorOnce`를 써서 업데이트 시 반복 예외로 인한 로그 I/O 렉을 방지했습니다.

## [0.17.41] - 2026-12-09

51차 감사(문서·테스트) — 37~51차 연속 감사의 마지막 회차입니다.

### 테스트
- `ModLogger.ErrorOnce`/`WarningOnce`가 자리(key)마다 첫 1회만 Error/Warning으로 남기고 이후는 Verbose 한 줄로 낮추는지, Verbose가 꺼져 있으면 반복 줄이 나가지 않는지, `null` 키에서도 던지지 않는지 확인하는 로직 테스트를 추가했습니다(테스트용 `MelonLogger` 대역이 레벨별 호출 횟수를 셉니다). 로직 테스트 325개.

### 문서
- `CHECKLIST.md`: 실제 사고 2건을 항목으로 추가 — 꾸미기용 정규식의 시간 초과 예외가 BMS 파싱까지 새지 않게 할 것(44차 CI 실패), 고빈도 훅의 `catch`는 `ErrorOnce`/`WarningOnce`를 쓸 것(37~50차).
- `HANDOVER_NOTES.md`: 고빈도 훅 예외 기록 규칙과 실행 중 로그 레벨 변경(및 진단 훅 `Prepare` 한계)을 설계 의도에 기록.
- `AGENTS.md` 인수인계 요약과 `AUDIT_2026-11-14.md` 30절에 37~51차 감사 요지를 정리하고, README의 테스트 개수를 갱신했습니다.

## [0.17.40] - 2026-12-09

50차 전수 감사(Diagnostics: 관찰·로그 전용 패치)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **진단 패치가 오류 로그를 쏟지 않게 (`PnlRankLoggingPatch` · `PnlVictoryLoggingPatch` · `CollabEndTimeDumpPatches` · `PnlMenuDebugPatch`)**: 관찰 전용 훅인데 실패하면 호출마다 스택 전체를 Error로 남겼습니다(특히 `CollabEndTime`은 가상 `Deserialize`마다 불림). 8곳을 `ModLogger.ErrorOnce`로 바꿔 자리마다 첫 예외만 남깁니다. 진단 패치는 게임 동작을 바꾸지 않으므로 실패가 플레이에 주는 영향은 로그 I/O뿐이었습니다.
- **문서: 실행 중 로그 레벨 변경의 한계 (`ModConfig.SubscribeLogLevelChanges`)**: 37차에서 `LogLevel`·`EnableVerboseLog`를 실행 중에 반영하게 했지만, `Prepare()`가 Verbose일 때만 설치되는 진단 훅(PnlRank·PnlMenu·CollabEndTime·`GameMusicScene_Run_Patch` 등)은 시작할 때 한 번만 걸리므로 그 로그를 보려면 재시작이 필요하다는 점을 주석에 적었습니다(내릴 때는 본문이 레벨을 다시 확인해 바로 멈춤).

## [0.17.39] - 2026-12-09

49차 전수 감사(Skin: 캐릭터·노트 Spine 스킨 주입)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **공용 헬퍼 `ModLogger.WarningOnce` 추가**: `ErrorOnce`의 경고 버전입니다. 같은 자리의 첫 경고만 Warning으로, 이후는 Verbose로 남깁니다. "기능 하나가 안 될 뿐 게임은 계속되는" 고빈도 실패용입니다.
- **업데이트 내성: 스킨 주입 경고 폭주 방지**: 캐릭터 스킨 주입(`InjectHelper.TryInject`), 노트 스킨 주입(`NoteSkinInjector.TryInject`), 액션 계약서 공급 덤프(`SpineActionContract.DumpSupply`)는 `SpineActionController.Init`에서 노트가 생길 때마다 불립니다. 게임 업데이트로 Spine 런타임 구조가 바뀌어 던지기 시작하면 노트 수만큼 경고가 찍혔습니다. 첫 경고만 남깁니다.
- 스킨 에셋 수명(`CustomSkinInjector.Lifecycle`·`NoteSkinInjector.DestroyRetiredAssets`)은 36차에서 하위 리소스 회수까지 보강돼 있어 변경하지 않았습니다.

## [0.17.38] - 2026-12-09

48차 전수 감사(Save·Sandbox·Common·Infrastructure)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **세이브 오염 방지 강화: 정화 단계별 격리 (`DataManager_Save_Patch.Prefix`)**: 저장 직전 가상 곡 기록을 지우는 세 단계(컬렉션 필드 → Achievement 리스트 → Account 리스트)가 한 `try` 안에 있어, 게임 업데이트로 한 컬렉션 구조가 바뀌어 앞 단계가 던지면 뒤 단계가 통째로 건너뛰어졌고 멀쩡히 지울 수 있던 가상 곡 기록(최고 기록·최근 플레이·즐겨찾기 등)까지 세이브 파일에 남았습니다. 단계마다 격리해 실패한 단계만 Error로 남기고 나머지는 계속 정화합니다.
- 리플렉션 헬퍼(`ModReflection`)는 실패 결과까지 캐시하고 실패 로그를 키당 한 번만 남기고 있어, 오프라인 샌드박스·패치 설치(`PatchInstaller`·`PatchHealthCheck`)는 시작 1회 경로라 변경하지 않았습니다.

## [0.17.37] - 2026-12-09

47차 전수 감사(Menu 곡 선택·준비 화면·커스텀 태그)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **업데이트 내성: 곡 선택 화면 훅 28곳 예외 폭주 방지**: `PnlStage`의 `ChangeMusic`·`RefreshDiffUI`·`RefreshBg`·`SetAchievementPercent`·`IsContainOffPlan` 등은 곡 선택 휠을 한 칸 돌릴 때마다 불립니다. 게임 업데이트로 패널 필드가 바뀌어 던지기 시작하면 휠을 돌릴 때마다 훅 수만큼 스택이 찍혔습니다. `PnlStagePatch`의 Prefix/Postfix 23곳, 커스텀 기록 UI(`CustomRecordUiPatchHelper`의 PnlStage·PnlPrep·PnlRecord 3곳), `IsCustomAlbumContext`·`SyncExperimentModeFromStage`에 `ModLogger.ErrorOnce`를 적용해 자리마다 첫 예외만 전체를 남깁니다. 동작은 그대로입니다.
- 커스텀 태그(`CustomTagPatches`·`CustomTagRegistry`)는 등록 1회 경로라 기존 로그 정책을 유지했습니다.

## [0.17.36] - 2026-12-09

46차 전수 감사(Menu 홈·곡 목록·설정)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **업데이트 내성: 곡 목록 스크롤 고빈도 훅 예외 폭주 방지**: 곡 목록을 스크롤할 때마다 셀마다 불리는 `MusicButtonCell.UiRefresh` Postfix, `MusicStageCell.SetCoverLogic` Postfix(`[Cover.Disc]`), `PnlMusicTag.RefreshScrollViewItem` Postfix와 커스텀 셀 제목 적용, `MusicButtonAreaTitle.RefreshTxt` Prefix에 `ModLogger.ErrorOnce`를 적용했습니다. 게임 업데이트로 셀 구조가 바뀌어도 스택은 자리마다 한 번만 남습니다.
- **병목: 가상 곡 셀 갱신의 불필요한 문자열 마샬링 제거 (`MusicButtonCell_UiRefresh_Patch`)**: manifest 제목·아티스트가 있으면 덮어쓸 게임 값(`musicInfo.name`/`author`, IL2CPP 문자열)을 스크롤마다 미리 읽던 것을, manifest가 비어 있는 칸만 읽도록 바꿨습니다. 표시 결과는 같습니다.
- 커버 캐시(`CoverImageManager`)는 LRU 상한·실패 시 즉시 해제·`ClearCache` 일괄 파괴가 이미 갖춰져 있어 변경하지 않았습니다.

## [0.17.35] - 2026-12-09

45차 전수 감사(Media 2/2: 배틀 BGA·Discord 연동)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **BGA 쿼드가 배경을 가린 채 남을 수 있던 문제 수정 (`HwaBattleMediaController.TryPlayVideo`)**: 영상용 쿼드를 만든 뒤 정렬 레이어 지정·`VideoPlayer` 추가 같은 설정 중에 예외가 나면, 기본 머티리얼 쿼드가 카메라에 붙은 채 남아 배경을 가렸고 정리 대상(`activeVideoQuad`)에도 없어 배틀이 끝나도 지워지지 않았습니다. 설정이 끝나기 전에 실패하면 이번에 만든 쿼드를 치웁니다.
- **Discord 연동 실패 로그 반복 방지 (`DiscordPresenceManager.SendPresence`)**: Discord 클라이언트가 꺼져 있는 등으로 `SetUpdateActivity`가 던지면 곡을 고를 때마다 Error가 찍혔습니다. `ModLogger.ErrorOnce`로 첫 실패만 전체를 남깁니다(시그니처 변경 시 세션 비활성화는 그대로).

## [0.17.34] - 2026-12-09

44차 전수 감사(Media 1/2: 메뉴 BGM 훅·BMS 폴더 감시)와 CI에서 드러난 제목 교정 정규식 시간 초과 버그 수정을 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **업데이트 내성: 메뉴 BGM 고빈도 훅 예외 폭주 방지 (`AudioSource_SetClip_Patch` · `AudioManager_PlayBgm_Patch`)**: `AudioSource.clip` 세터는 게임의 모든 오디오 소스가 공유해 효과음·BGM이 바뀔 때마다 불리고, `AudioManager.PlayBgm*` 계열도 곡 선택 휠을 돌릴 때마다 불립니다. 게임 업데이트로 패널·필드가 바뀌어 던지기 시작하면 호출마다 스택 전체가 Error로 찍혔습니다. `set_clip` Prefix, `IsStageSelectionContextActive`, `AudioManager.*` Prefix(메서드별)에 43차의 `ModLogger.ErrorOnce`를 적용해 첫 예외만 전체를 남깁니다.
- **채보 읽기가 정규식 시간 초과로 통째로 실패할 수 있던 버그 수정 (`TextNormalizer.NormalizeEnglishContractions`)**: `#TITLE`·`#ARTIST` 영문 축약형 교정 정규식의 시간 제한이 100ms라, 첫 호출의 JIT·GC 멈춤만으로 넘을 수 있었습니다(CI에서 한글 섞인 짧은 문자열로 실측 시간 초과). 그 예외가 `BmsParser.ParseText` 밖으로 새면 곡이 통째로 안 떴습니다. 제한을 1초로 늘리고(치명적 백트래킹 안전망 유지), 넘더라도 원문을 그대로 씁니다.
- BMS 폴더 감시(`HwaResourceManager.Watcher`)는 오류 이벤트·콜백 겹침(`bmsReloadRunning`) 처리가 이미 갖춰져 있어 변경하지 않았습니다.

## [0.17.33] - 2026-12-09

43차 전수 감사(Battle 판정·노트·결과)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **공용 헬퍼 `ModLogger.ErrorOnce` 추가**: 같은 자리(키)에서 처음 난 예외만 스택 전체를 Error로 남기고 이후는 Verbose 한 줄로 낮춥니다. 타격·프레임마다 불리는 Harmony 훅은 예외를 안에서 삼켜 `FeatureGuard`의 로그 스로틀링이 닿지 않으므로, 게임 업데이트로 멤버가 바뀌면 타격마다 스택이 찍혀 로그 I/O 자체가 렉이 됐습니다.
- **업데이트 내성: 고빈도 판정 훅 8곳에 적용**: `TaskStageTarget.AddScore` Prefix, `GetAccuracy`·`GetTrueAccuracy`·`GetTrueAccuracyNew`·`IsFullCombo` Postfix(`AllPerfectJudgePatch`), `GameTouchPlay.TouchResult` Prefix(`ForcePerfectPatch`), `AbstractFeverManager.AddFever` Prefix(`ChangeFeverValuePatch`), 고스트 노트 알파 타임라인(`GhostNoteAlphaHold`). 42차의 체력바 텍스트 훅(`HywHpText.Apply`)도 같은 헬퍼로 바꿨습니다. 정상 동작은 그대로입니다.

## [0.17.32] - 2026-12-09

42차 전수 감사(Battle HUD: 체력바 텍스트·키 오버레이 설정·판정바·진행바·터치 입력)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **업데이트 내성: 체력바 텍스트 예외 폭주 방지 (`HywHpText.Apply`)**: `OnHpDeduct`·`OnHpAdd`는 피격·회복마다 불려, 게임 업데이트로 체력바 텍스트 컴포넌트가 바뀌어 던지기 시작하면 맞을 때마다 스택 전체가 Error로 찍혔습니다. 훅마다 첫 예외만 전체를 남기고 이후는 Verbose로 낮췄습니다.
- **config.txt 감시 오류 반복 기록 방지 (`InputOverlay.LoadConfigIfNeeded`)**: 1초 주기 폴링이라 폴더 권한 문제처럼 계속 나는 예외는 같은 Error 줄이 초마다 쌓였습니다. 오류 내용이 바뀔 때만 남기고, 정상으로 돌아오면 다시 셉니다.

## [0.17.31] - 2026-12-09

41차 전수 감사(Battle Scene: 씬 흐름·보스·기믹·수면 린 표시)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **업데이트 내성: zzz 색칠 예외 폭주 방지 (`SleepyZzzTint.OnSpineController`)**: 노트마다 불리는 `SpineActionController.Init`/`OnControllerStart` Postfix라, 게임 업데이트로 파티클 API나 자식 이름(`ParSleepySkill`)이 바뀌어 색칠이 던지기 시작하면 판 내내 노트 수만큼 Error가 찍혔습니다. 예외가 나면 그 판은 칠하기를 포기하고 한 번만 남기며, 다음 판에서 다시 시도합니다.
- 나머지 씬 흐름(`SceneFlowPatch`)·보스 교체(`BossPatch`)·판정 가드(`NoteIdentityGuardPatch`)·씬 덤프(`GameMusicSceneRunPatch`)는 고빈도 경로의 로그 1회 제한·Verbose 게이트가 이미 갖춰져 있어 변경하지 않았습니다.

## [0.17.30] - 2026-12-09

40차 전수 감사(Chart: 채보 주입·HitPoint 설치)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **HitPoint 설치 재시도 로그 폭주 방지 (`ExperimentHitPointInstaller.Update`)**: 설치 예외를 안에서 삼키므로 `FeatureGuard`의 로그 스로틀링이 닿지 않아, 같은 예외의 스택 전체가 스테이지당 최대 40번(0.5초 간격 재시도) 찍혔습니다. 예외 내용이 바뀔 때만 전체를 남기고, 스테이지 리셋·인게임 재시작 때 다시 셉니다.
- **HitPoint 고아 인스턴스 방지 (`ExperimentHitPointInstaller.Update`)**: 프리팹을 복제한 뒤 이름·부모 연결·활성화 중 예외가 나면 씬 루트에 연결 안 된 인스턴스가 남고 다음 재시도가 또 하나를 만들었습니다. 이번에 만든 인스턴스를 치우고 예외를 그대로 올립니다.

## [0.17.29] - 2026-12-09

39차 전수 감사(Bms 파서)를 반영했습니다(빌드 경고 0, 로직 테스트 324개 통과).

- **선언되지 않은 BPM 별칭 경고 (`BmsParser`)**: 채널 08이 `#BPMxx`로 선언되지 않은(또는 0 이하라 버려진) 별칭을 가리키면 그 BPM 변경을 조용히 건너뛰어 "중간에 BPM이 안 바뀐다"는 증상만 남았습니다. 이제 무시한 별칭 이름(최대 8개)과 파일 경로를 채보당 한 줄 경고로 남깁니다. 동작(해당 변경 무시)은 그대로입니다.
- **같은 틱·같은 채널 노트의 순서 고정 (`BmsParser.ParseText`)**: 같은 마디에 같은 채널 줄이 둘 이상인 채보에서 겹치는 노트의 순서가 불안정 정렬(`List.Sort`) 때문에 노트가 16개를 넘으면 실행마다 바뀔 수 있었습니다. 안정 정렬로 바꿔 파일에 적힌 순서를 지킵니다. 틱·채널이 다른 노트의 순서는 예전과 같습니다.
- 로직 테스트 2개(`ParseText_KeepsFileOrderForSameTickAndChannelNotes`, `ParseText_IgnoresUndeclaredBpmAliasReference`)를 추가했습니다.

## [0.17.28] - 2026-12-09

38차 전수 감사(Core 기록·세션부: 기록 파일·현재 곡 조회)를 반영했습니다(빌드 경고 0, 로직 테스트 322개 통과).

- **빈 기록 파일 처리 (`CustomRecordStore.ReadRecordFile`)**: 0바이트·공백뿐인 기록 파일(디스크 가득 참, 외부 도구가 비운 경우)을 모든 값이 0인 기록으로 읽어 "채보 지문이 없는 옛 기록(v0.10.1 이하)"이라는 엉뚱한 경고를 내던 것을 고쳤습니다. 이제 기록 없음으로 보고 파일 경로당 한 번만 경고하며, 다음 플레이가 `.bak` 백업을 남긴 뒤 새로 씁니다. 로직 테스트 1개를 추가했습니다.
- **업데이트 내성: 선택 곡 UID 조회 실패 로그 폭주 방지 (`PnlStagePatchHelper.FindSelectedMusicUidOnStage`)**: `CustomPlaySession.LastKnownMusicUid`를 부르는 곳이 50곳이 넘어, 게임 업데이트로 `DBMusicTag.m_CurSelectedMusicInfo`가 바뀌면 호출마다 스택 전체가 Error로 찍혔습니다. 첫 실패만 경고로 남기고 이후는 Verbose로 낮췄습니다.
- **문서 동기화**: `CustomPlaySession.LastKnownMusicUid`·`OffsetHookPatches`·`FindSelectedMusicUidOnStage` 주석이 예전 구현(`FindObjectOfType<PnlStage>` + 리플렉션 씬 검색)을 설명하고 있어 지금 구현(`DBMusicTag` 필드 읽기)에 맞게 고쳤습니다.

## [0.17.27] - 2026-12-09

37차 전수 감사(Core 기반부: 설정·격리 게이트·파일 저장·종료 처리)와 인게임 확인을 마친 기믹 차트 자동 진단 로그·체력바 없는 판 렉 수정을 반영했습니다(빌드 경고 0, 로직 테스트 321개 통과).

- **37차 감사: 업데이트 내성·안정성 (`FeatureGuard` · `ModConfig` · `AtomicFile` · `MainMod`)**:
  - `FeatureGuard.Run`: 기능 토글 판정(`ModConfig` 엔트리 읽기)을 격리 범위 안으로 옮겼습니다. 로더 업데이트 등으로 판정이 던지면 예전에는 예외가 Harmony 패치 본문·MelonLoader 콜백으로 그대로 새어 나갔고, 이제는 실패로 집계돼 서킷 브레이커가 다룹니다.
  - `ModConfig`: `LogLevel`·`EnableVerboseLog`를 게임 실행 중에 바꾸면(MelonPreferences 다시 읽기 등) 바로 반영합니다. 예전에는 시작 시 한 번만 정해져 진단하려고 Verbose를 켜도 재시작 전까지 로그가 늘지 않았습니다. 구독이 실패해도 시작 시 레벨로 계속 동작합니다.
  - `AtomicFile`: 임시 파일로 대상을 바꿔 끼우는 단계가 백신·클라우드 동기화의 일시적 잠금으로 막히면 20ms 간격으로 두 번 더 시도합니다(최대 40ms). 계속 잠겨 있으면 예전처럼 예외를 던지고 옛 파일은 그대로 남습니다.
  - `MainMod.OnApplicationQuit`: Discord 종료 정리를 `FeatureGuard`로 격리해, 정리가 던져도 `모드가 종료되었습니다` 줄이 남게 했습니다(정상 종료와 크래시 구분).
- **기믹 차트에 들어가면 기믹 메서드 호출 로그 자동 기록 (`GimmickDiagLog` · `GimmickDiagGate` · `QuizDiagnosticsPatches`)**:
  - 퀴즈(`84-0`)·물음표(`001101`/`001102`)·자동 타격(`000501`/`000502`) 기믹이 있는 차트에 들어가면, 설정을 켜지 않아도 `[QuizDiag]`/`[GimmickDiag]` 메서드 호출 로그(`FoolQaActManager`·`BattleQuestion`·`FoolHandler`·곡 진행 중 `DBSkill.SetAutoPlay`)가 Info로 남습니다. 일반 곡에서는 남지 않습니다.
  - 기믹 판별(`StageBattleComponent.Load`) 전에 불린 호출은 모아 두었다가 기믹 차트로 판정되면 함께 내보냅니다. `EnableQuizDiagnostics=true`면 예전처럼 모든 곡에서 남깁니다.
  - 한 판에 수천 번 불리는 `BattleQuestionContext.BindView`(84-0 진입 전 7411회 실측)는 줄 대신 횟수만 세어 판별 시점·판 종료 시점에 `반복 호출 N회 (view a, null b)` 한 줄로 요약합니다. 로직 테스트 7개를 추가했습니다.
- **체력바 없는 판의 렉 수정 (`HealthBarSearchGate` · `HywStageManager`)**:
  - 공식 퀴즈 기믹 곡(`84-0` 레전드 모드)은 체력바 대신 배틀 포인트 바(`FoolQaActView`)를 써서 모드가 체력바를 끝내 못 찾았고, 판 내내 0.5초마다 이름 16개로 씬 전체를 뒤지는 `GameObject.Find`가 반복되어 렉이 났습니다.
  - 배틀 화면이 뜬 뒤 5초 동안 체력바가 한 번도 안 나오면 그 판은 검색을 멈추고 `[HywHpTextMod] … 체력바 검색을 멈춥니다` 한 줄을 남깁니다. 한 번 찾은 판(연출로 잠깐 숨겨진 경우)은 예전처럼 계속 검색하고, 새 판 로드·씬 전환 때 다시 셉니다.
  - 같은 이유로 이런 판에서는 끊김 계측(`[HitchProbe]`)도 꺼져 있었습니다. 이제 배틀 화면(`PnlBattle`) 기준으로도 계측합니다. 로직 테스트 3개를 추가했습니다.

## [0.17.26] - 2026-12-08

- **DJMAX 결과 화면 레이아웃에서 긴 곡 제목이 안 보이던 게임 원본 버그 보정 (`VictoryLongTitleFixPatch`)**:
  - 게임 번들 원본의 `Djmax/PnlVictory/.../ImgSongTittleMask/MaskPos`만 비활성으로 저장돼 있어, 폭이 기준(484)보다 넓은 제목(예: Memory of Beach)은 스크롤 텍스트가 통째로 숨어 결과 화면에 제목이 비었습니다. Default·Arknights·4:3 레이아웃은 정상입니다.
  - 결과 화면이 뜰 때 꺼져 있는 긴 제목 스크롤 컨테이너를 켭니다. 짧은 제목은 컨트롤러가 텍스트를 개별로 끄므로 영향이 없습니다.
- **진단: 결과 화면 곡 제목 상태 기록 (`ResultTitleProbe`)**: Verbose 로그 수준에서 결과 화면이 뜨고 2.5초 뒤 제목 텍스트 값·활성 체인·긴 제목 판정값을 한 줄로 남깁니다.
- **수면 린 직접 플레이 판의 결과 화면에 풀콤보/ALL PERFECT 배너가 안 뜨던 버그 수정 (`BattleHelper_isAutoSleepy_ManualPlay_Patch`)**:
  - 게임은 `BattleHelper.isAutoSleepy`(수면 린 오토 판정)가 true면 `GameMusic.BattleEnd`에서 `UI/OnShowVictory` 호출을 생략하고(풀콤보/AP 배너 연출 없음), `PnlVictory.SetScore`에서 신기록 표시를 숨기고, `StageBattleComponent.Exit`에서 퀘스트 집계를 건너뜁니다.
  - 강제 오토를 해제해 직접 친 판에서는 이 판정을 false로 돌려 일반 캐릭터와 같은 결과 화면·신기록·퀘스트 처리를 받습니다. 오토플레이가 켜진 판·공식 기믹 차트는 그대로입니다. 로직 테스트 1개를 추가했습니다.
- **진단: 배틀 프레임 끊김 계측 (`BattleHitchProbe`)**: 배틀 중 50ms를 넘는 프레임을 세어 판이 끝날 때 횟수·최대값·곡 시각과 .NET/게임 GC 동반 여부를 한 줄로 남깁니다(끊김이 없던 판은 무출력).
- **수면 린 직접 플레이 표시: zzz 이펙트 빨간색 (`SleepyZzzTintPatch`)**:
  - `config.txt`의 `오토플레이=false`로 수면 린 강제 오토플레이를 해제한 판에서는 캐릭터 머리 위 zzz 파티클(프리팹 자식 `ParSleepySkill`)을 빨간색으로 표시합니다. 오토플레이가 켜진 판·공식 기믹 차트는 원래 색 그대로입니다.
- **수면 린 강제 오토플레이 해제가 두 번째 판부터 안 되던 버그 수정 (`AutoPlayPatch` · `AutoPlayRules`)**:
  - `config.txt`의 `오토플레이=false`여도 재시작·다음 곡부터 몽유소녀 린(수면 린)이 다시 자동으로 플레이되던 문제를 고쳤습니다.
  - 원인: 시작 판별에 쓰던 `timeFromMusicStart`는 `PnlBattle.GameStart`에서야 리셋되는 전역 스톱워치(`GameGlobal.stopwatch`) 값이라, 그보다 먼저 실행되는 `SleepSkill.Apply` 시점에는 직전 판의 경과 시간이 남아 있었습니다.
  - 이제 `SkillManager.Apply` 실행 범위(같은 프레임)에 들어온 켜기 요청만 수면 린 것으로 보고 해제합니다. 곡 진행 중 `000501`·`84-0` 기믹 오토플레이와 공식 기믹 차트 우회는 그대로입니다. 로직 테스트 5개를 추가했습니다.

## [0.17.25] - 2026-12-08

공식 퀴즈/자동타격 기믹 차트의 `config.txt` 플레이 보조 설정 우회 기능과 36차 전수 감사(버그·스킨 VRAM 누수·업데이트 내성·성능 병목·도구·문서 동기화) 결과를 반영했습니다(Release·`SignatureDumper` 빌드 경고 0, 로직 테스트 305개 통과).

- **공식 퀴즈·자동타격 기믹 차트 `config.txt` 우회 (`BmsGimmickNotes` · `FoolQuizPatch` · `AutoPlayPatch` · `ForcePerfectPatch` · `ChangeFeverValuePatch` · `StageBattleComponentPatch`)**:
  - 공식 곡 차트에 물음표/퀴즈(`84-0`·`001101`·`001102`) 또는 자동 타격(`000501`·`000502`) 기믹이 포함되면 `config.txt`의 플레이 보조 설정(오토플레이·강제퍼펙트·피버충전금지)을 우회해 공식 기믹이 순정대로 동작하도록 했습니다. 커스텀 곡은 공식 기믹 강제 우회를 적용하지 않고 해당 곡 폴더의 로직을 유지합니다.
  - `StageBattleComponent.Load` Postfix에서 `ChartGimmickOverrideState.EvaluateForBattle()` 이후 선행 승격된 `m_TimeNodeOrders`를 즉시 원본 복원하고, `ForcePerfectState.OnSettingChanged`와 `AgingCurvePatches`/`AgingCurveSession`에도 `ChartGimmickOverrideState.IsActive`를 반영했습니다.
  - `AutoPlayPatch`에서 게임 자체가 `SetAutoPlay(true)`를 넘긴 경우(수면 린 `SleepSkill.Apply`) `ForcedAutoPlayBeforeLoad`를 내려 공식 기믹 차트에서 수면 린의 고유 오토플레이까지 꺼지지 않도록 보호했습니다.
  - `ScanRuntimeMusicList`에 `noteData == null` 가드를 추가하고, `noteType == 0`인 경우에만 `nd.uid` IL2CPP 문자열을 마샬링하도록 최적화했습니다.
- **리소스 누수·게이트·안정성 수정**:
  - `NoteSkinInjector` (`DestroyRetiredAssets`·`GetOrBuild`) 및 `CustomSkinInjector.Lifecycle` (`ClearCache`): 본체 `SkeletonDataAsset`이 먼저 파괴돼도 `OwnedResources`의 `DontUnloadUnusedAsset` 텍스처·머티리얼·텍스트 에셋을 끝까지 회수하고, `ClearCache`가 노트 스킨 소유 리소스 추적을 지우지 않도록 수정했습니다.
  - `DiscordManagerDebugPatches.SetUpdateActivity_Postfix`: 누락된 `ModConfig.EnableDiscordRPC` 게이트를 추가했습니다.
  - `TouchInput`: 10회 연속 실패로 백엔드가 영구 비활성화될 때 경고 로그가 누락되지 않도록 보강했습니다.
  - `BmsParser.Lexer`: 음수 `#BPM`·`#BPMxx`가 일반 메타데이터로 누수되지 않고 경고와 함께 거부되도록 정규식을 보강했습니다.
- **업데이트 내성 강화**:
  - `OfflineCustomSandbox` (`SteamManager_DLCVerify_Patch`), `OfflineNetworkSandboxPatches` (`ShouldBlockStandardRequest`), `CustomTagPatches.Localization` (`PrefixCore` 2곳), `PnlInputMobilePatch`, `FoolQuizPatch` (`MarkDataInited`), `ForcePerfectPatch` (`IsComponentInGame`), `StageBattleComponentPatch` (`TryRemapHostStageMapName`), `AgingCurvePatches` (`TryReadHitTiming`), `GameMusicScenePreLoadEnemyPatch` (`LogPreLoadEnemyPostfix`), `KeysoundProbe` (`DescribeNoKeysoundAttack`)에 `[MethodImpl(MethodImplOptions.NoInlining)]` JIT 격리를 적용했습니다.
  - `PatchInstaller.ApplyAll`에 `FileNotFoundException`/`FileLoadException` 부분 적용 복구를 추가하고, `DataManagerSavePatch`·`SaveSelectionGuard`의 `(DataObject)` 직접 캐스팅을 `TryCast<DataObject>()`로 전환했습니다.
- **성능 병목·로케일·위생 개선**:
  - `CustomRecordStore.LoadResult`: 기록 파일이 없는 미플레이 곡에서 불필요한 BMS 파일 stat / SHA-256 지문 계산과 동일 경로 중복 `File.Exists`를 제거했습니다.
  - `PatchHealthCheck`: `HarmonyAttribute` 확인 후 `ShouldApplyByPrepare`를 호출하도록 순서를 바로잡아 비-패치 타입 전체 리플렉션을 제거했습니다.
  - `ExperimentHitPointInstaller`, `DBStageInfoExperimentChart.Resolve`, `KeysoundProbe`, `SaveSelectionGuard`, `HwaResourceManager.Bms`, `AutoPlayPatch`: Verbose 비활성 시 불필요한 `Resources.FindObjectsOfTypeAll`·문자열 조립·`Stopwatch` 할당을 차단했습니다.
  - `JudgmentBar` (`GUI.color` 조기 호출 제거), `HealthBarFinder` (`FindHealthText` 0.5초 쿨다운), `InputOverlay.Render` (`OnGUI` `Time.unscaledTime` 비교), `AudioSource_SetClip_Patch` (`ResetCache` `lastBgmScanFrame = -1`), `PnlStagePatchHelper.Search` (앨범 제목 로컬 캐시), `CustomSkinInjector` (중복 조회 제거·`Warning` 통일), `ModLogMessageHandler` (`InvariantCulture` 일괄 적용), `ForcePerfectRules` (`TryAdd`), `SongAudioFiles` (무할당 `IndexOf`), `MainMod` (`ModLogger.Warning`)를 개선했습니다.
- **도구·청소·문서 동기화**:
  - `tools/release.ps1` 오프라인 드라이런 `ls-remote` 폴백, `tools/check-code-reference.ps1` `§12` 미매칭 실패 처리, `build.bat` 전 실패 경로 `NO_PAUSE` 분기 및 중복 검사 제거, `SignatureDumper` `GAME_PATH` 환경변수 폴백을 적용했습니다.
  - 추적 중이던 `tools/spine/__pycache__/skel38.cpython-312.pyc`를 제거하고 `.gitignore`에 `__pycache__/`·`*.pyc`를 추가했으며, `AGENTS.md`·`README.md`·`HANDOVER_NOTES.md`·`CODE_REFERENCE.md`·`OFFLINE_CUSTOM_SANDBOX_GUIDE.md`·`AUDIT_2026-11-14.md`를 최신 상태로 동기화했습니다.

## [0.17.24] - 2026-12-07

오프라인 샌드박스 환경의 보라색 오류 팝업 원천 차단과 몽유소녀 린(수면 린) 강제 오토플레이 해제를 반영했습니다(Release 빌드 경고 0, 로직 테스트 304개 통과).

- **오프라인 샌드박스 오류 팝업 차단**:
  - `OfflineSandboxRules.ShouldSuppressErrorToast` · `OfflineNetworkSandboxPatches` (`ShowText.ShowInfo`/`ShowInfoForChineseS`/`Show`): 오프라인 샌드박스 차단(`-1`)·알 수 없는 오류(`우리는 여전히 이 잘못된 팝업이...`)·게시판/네트워크 오류(`게시판 정보를 얻을수 없어요...`) 보라색 토스트 배너와 `[ShowInfo]` 에러 로그를 원천 차단했습니다(차단 로그는 Verbose 레벨로 격리).
- **오토플레이 수정**:
  - `AutoPlayPatch` (`DBSkill.SetAutoPlay`): `config.txt`의 `오토플레이=false`일 때 몽유소녀 린(수면 린, `selectedRole == 2`)이 스테이지 시작 시(`timeFromMusicStart <= 0`) 거는 강제 오토플레이만 해제해 직접 플레이할 수 있게 했습니다. 체력 200 효과와 곡 진행 중의 `000501` 기믹·`84-0` 퀴즈 오토플레이는 그대로 유지됩니다.
- **테스트**:
  - `CoreAndHelperRulesTests`: `OfflineSandboxRules.ShouldSuppressErrorToast` 단위 테스트를 추가했습니다.

## [0.17.23] - 2026-12-06

35차 전수 감사(10/10회차: `SignatureDumper` · `LogicTests` · `tools/` · 전체 문서) 및 26~35차 연속 감사 마무리를 반영했습니다(로직 테스트 303개 통과, 전 `.cs` 파일 600줄 미만 확인).

- **테스트 · 문서 동기화**:
  - `SongAudioFilesTests`: 다중 `.txt`/`.ogg` 환경에서 대소문자 무시 스템 우선 매칭 단위 테스트(`PickBgmOgg_MatchesStemCaseInsensitivelyAcrossMultipleFiles`)를 추가했습니다.
  - `AGENTS.md`: 인수인계 요약 최신 버전(`v0.17.23`) 및 로직 테스트 수(303개)를 동기화했습니다.

## [0.17.22] - 2026-12-06

34차 전수 감사(9/10회차: `Patches/Skin/`)에서 파괴된 IL2CPP 오브젝트 조회 방어를 보강했습니다.

- **안전성 보강**:
  - `SkinInjectPatches` (`InjectHelper.IsKnownCharacterObject`): 파괴되거나 수명이 다한 `SpineActionController`의 `Pointer`/`gameObject.name` 접근 시 예외가 전파되지 않도록 `try/catch` 방어를 추가했습니다.

## [0.17.21] - 2026-12-06

33차 전수 감사(8/10회차: `Patches/Menu/Tags · Save · Sandbox`)에서 불필요한 진단 문자열 할당을 제거했습니다.

- **성능·로그 위생**:
  - `CustomTagRegistry.AnalyzeMaxUids`: Verbose 로그가 꺼져 있을 때 `string.Format` 기반 진단 리포트 생성 전체를 건너뛰도록 조기 반환 가드를 추가했습니다.

## [0.17.20] - 2026-12-06

32차 전수 감사(7/10회차: `Patches/Menu/Home · Music · Setting · Stage`)에서 업데이트 내성을 보강했습니다.

- **업데이트 내성**:
  - `PnlMusicOverride`: `GlobalDataBase.dbMusicTag.GetMusicInfoFromAll` 폴백 조회를 `[MethodImpl(MethodImplOptions.NoInlining)]` `TryReadFallbackMusicInfo`와 `try/catch`로 분리해 게임 DB API 변경 시 `ApplySongTitleOverride`의 JIT·런타임 실패를 격리했습니다.

## [0.17.19] - 2026-12-06

31차 전수 감사(6/10회차: `Patches/Media/`)에서 .NET 6 표준 API 정리 및 미디어 컨트롤러 안전성을 확인했습니다.

- **코드 위생**:
  - `HwaSyncManager`: 자체 `IsFinite` 헬퍼를 .NET 6 표준 `float.IsFinite` 호출로 통일했습니다.

## [0.17.18] - 2026-12-06

30차 전수 감사(5/10회차: `Patches/Battle/Judge · Notes · Result · Scene`)에서 업데이트 내성을 보강했습니다.

- **업데이트 내성**:
  - `SceneFlowPatch` (`SceneFlowLog.SafeCurScene`): `SceneChangeController.curScene` 정적 프로퍼티 접근에 `[MethodImpl(MethodImplOptions.NoInlining)]`을 적용해 게임 업데이트로 필드가 변경되더라도 상위 `ChangeScene`/`ChangeNote`/`SceneAnimationReset` 패치의 JIT 컴파일이 깨지지 않도록 격리했습니다.

## [0.17.17] - 2026-12-06

29차 전수 감사(4/10회차: `Patches/Battle/Hud` · `Patches/Battle/Input`)에서 업데이트 내성을 보강했습니다.

- **업데이트 내성**:
  - `MouseTouchBridgePatches.CalculateIsAir`: `GameTouchPlay.isTouchLeftRight` / `isTouchReverse` / `isReverse` 접근에 `[MethodImpl(MethodImplOptions.NoInlining)]`을 적용해 게임 업데이트로 필드가 변경되어도 상위 `InjectButtonDown`/`Hold`/`Up`의 `try/catch`가 JIT 예외를 정상 포착하도록 보강했습니다.

## [0.17.16] - 2026-12-06

28차 전수 감사(3/10회차: `Patches/Chart/` · `Patches/Diagnostics/`)에서 업데이트 내성과 Verbose 비활성 시 핫패스 할당 제거를 보강했습니다.

- **업데이트 내성·성능**:
  - `DBStageInfoExperimentChart.Resolve`: `NoteDataMananger.instance.GetNoteByUid` 접근을 `[NoInlining]` `ReadOfficialNoteRow`로 분리해 `TryCloneOfficialNoteConfig`의 JIT 실패를 격리했고, `ModLogger.Verbose` 문자열 연결(`+`)을 단일 보간 문자열로 합쳐 Verbose 비활성 시 `DescribeNoteConfigDiff` 호출 및 문자열 할당을 제거했습니다.

## [0.17.15] - 2026-12-06

27차 전수 감사(2/10회차: `Bms/` 파서·매처·유틸리티)에서 중복 제거 및 불필요한 할당을 정리했습니다.

- **코드 위생·성능**:
  - `BmsWavParser`: `ApplyBossTargetFromName`의 중복 UID 폴백 로직을 `ApplyBossTargetFromUid(info)` 호출로 통합하고, 공식 기믹 노트(`BmsGimmickNotes`) 조기 반환 경로에서 불필요한 `ToLowerInvariant()` 문자열 할당을 건너뛰도록 순서를 조정했습니다.
  - `BmsNoteMatcher`: `isHold`/`isSandbag` 상호 배타 분기를 `else if (isSandbag)`로 명확화했습니다.

## [0.17.14] - 2026-12-06

26차 전수 감사(1/10회차: `Core/` · `MainMod.cs` · `Integration/`)에서 병목·스레드 안전성·씬 캐시 정리를 보강했습니다.

- **성능·캐시 보강**:
  - `HealthBarFinder`: `FindHealthText()`가 매 0.1초마다 `GetComponentInChildren<Text>()`를 반복 호출하던 부분을 `cachedHealthText` 캐시로 제거하고, `MainMod.OnSceneWasLoaded`에서 `HealthBarFinder.ResetCache()`를 호출해 씬 전환 시 잔여 참조를 정리하도록 보강했습니다.
  - `SongAudioFiles.PickBgmOgg`: `oggStems`를 1회 사전 계산해 `.txt`×`.ogg` 중첩 루프의 반복 문자열 할당을 제거했습니다.
- **스레드 안전성**:
  - `FeatureGuard`: `States` 딕셔너리 조회·삽입·`RearmAll()` 순회에 `lock (States)`를 적용해 동시 접근 내성을 확보했습니다.

## [0.17.13] - 2026-12-05

25차 전수 감사에서 발견한 버그·회귀·업데이트 내성·성능 병목·코드 위생·테스트·도구/CI·문서 불일치를 일괄 수정·보강했습니다(로직 테스트 302개 통과, Release 빌드 경고 0).

- **버그·회귀 수정**:
  - `AutoPlayPatch`: 유저 오토플레이가 꺼져 있을 때 공식 기믹 `000501`·`84-0` 퀴즈 오토플레이·`SleepSkill`의 `enable = true`까지 덮어쓰지 않도록 `if (InputOverlay.forceAutoPlay) enable = true;`로 한정.
  - `DBStageInfoExperimentChart`: 45종 공식 기믹 노트 정렬 시 `doubleIdx = -1` 보존 및 미등록 경고에서 제외, `endIndexLong >= short.MaxValue` 롱노트 한계 방어, `ApplyNoteSpec`에서 `m_BmsUid` 동기 갱신.
  - `FoolQuizPatch` · `CustomQuizQuestionParser`: 튜토리얼 배틀에서 `84-0` 퀴즈 활성화 제외, `questions.txt` 읽기 실패 시 `quiz.txt` 자동 폴백 및 스킵 줄 수 보고, `InitData` `m_DataInited`/빈 파일 가드.
  - `OfflineNetworkSandboxPatches` · `OfflineSandboxRules`: `virtual` `StandardNetworkRequest.SendRequest` 패치 제거(비-가상 `Private_SendRequest` + `WebUtils.SendToUrl` + `ThinkingDataAnalyticsManager.InitSDK` + `GameAccountSystem.StartWebSocket` 차단, 상대 URL 판별 포함).
  - `CustomSkinInjector` · `NoteSkinInjector` · `SkinInjectPatches`: 파괴 시 `OwnedAssetResources`로 머티리얼 에러 셰이더 텍스처까지 완전 회수, `CachedAssetPointers` O(1) 조회, `IsKnownCharacterObject` 가드 및 `GetComponentsInChildren<SpineActionController>(true)` 보강.
  - `CustomTagRegistry` · `CustomTagPatches` · `SelectedSongLocalizationScope` · `PnlStagePatchHelper.Search`: 빈 커스텀 태그 등록 생략, 가상 곡 검색 제외 및 `0-0` 순차 폴백, `MusicExInfo.m_ChangedDiff` 복제, `m_MaxAlbumUid` 계산 보강, `PnlReportCardPatch`·`RankCellTop10Patch`·`PnlMusicTagPatch`·`CustomRecordUiPatchHelper` 콤보 클램프·`SaveSelectionGuard` `int.TryParse` 수정.
  - `HwaBattleMediaController` · `HwaMenuBgmController` · `AudioSource_SetClip_Patch` · `BmsWavParser` · `BmsParser` · `TextNormalizer` · `AgingCurveAnalyzer` · `FileStampCache` · `SongAudioFiles` · `Il2CppWrapperBase`: 메뉴 BGM `WaitForSecondsRealtime(0.4f)`, 일반 몬스터 `typeResolvedFromUid = true`, 동시타 버스트·`UsedForcePerfect` 보존, `AgingCurveModels` 분리.
- **업데이트 내성 & 성능 병목·위생**:
  - `ModReflection.ResolveIl2CppTryCastMethod()`, `DeviceDetector` `ReadHardwareInfo` `[NoInlining]` 분리, `PatchInstaller` `FileNotFoundException`/`FileLoadException` 처리, `PatchHealthCheck` 비활성 패치 제외, `DiscordPresenceManager` `invocationUnavailable` 1회 비활성화, `KeysoundProbe` · `AllPerfectSound` · `DisableUpdateNoticePatch` · `PnlReportCardPatch` · `PnlInputMobilePatch` · `PnlStagePatchHelper.TextDebug` · `HwaSyncManager` `[NoInlining]` 및 null/1회 로그 가드.
  - `MouseTouchBridgePatches` `List<TouchContact>` 무할당 열거 + 1회 오류 가드, `AgingCurveSession` `HasAutoPlayUsed` + `ShouldCollectInCurrentBattle` 단일화, `ModLogger` `volatile` + `ErrorLogLevel` 보간 핸들러, `InputOverlay.Render` `unscaledDeltaTime`, 미사용 `using`·중복 분기 정리.
- **도구·테스트·CI·문서**:
  - `SignatureDumper`를 `SignatureFormatter.cs`로 분할(600줄 미만)하고 `[Out]`/`in`/`ref`·제네릭 생성자·델리게이트·혼합 배열·중첩 제네릭·`NaN`/`Infinity`·제어문자·enum `UnderlyingType`·파일명 충돌 `_2`·`Ordinal` 정렬·`stagingDir` 예외 보호 수정.
  - `LogicTests`를 302개까지 확장(`DoubleTolerance = 1e-9`, 스택 트레이스 출력, 비-정적 테스트 메서드 탐지)하고 `check-code-reference.ps1` 역방향 검사·`release.ps1`·`scripts/*`·`build.bat`·`.github/workflows/logic-tests.yml` 보강 및 전체 문서 동기화 완료.

## [0.17.12] - 에이징 커브 기본 꺼짐 · 84-0 퀴즈·공식 기믹 노트 지원 · 퀴즈/물음표 진단 로그 모드

에이징 커브 진단 재미 모드의 기본값을 꺼짐으로 변경하고, **2025 만우절 퀴즈 배틀(`84-0`)·공식 기믹 노트 45종 지원**과 **퀴즈/물음표 메서드 진단 로그 모드**를 추가했습니다.

- **에이징 커브 진단 기본값 변경 (`InputOverlay.Config` · `InputOverlay.ConfigFile`)**:
  - `save custom key/config.txt`의 `에이징커브진단` 기본값을 `true`에서 `false`(기본 꺼짐)로 변경했습니다. (기존 사용자의 `config.txt` 설정값은 그대로 유지됩니다.)
- **2025 만우절 퀴즈 배틀(`84-0`) 및 공식 기믹 노트 45종 지원 (`BmsGimmickNotes` · `CustomQuizQuestionParser` · `FoolQuizPatch` · `DBStageInfoExperimentChart`)**:
  - 공식 기믹·퀴즈 노트(`0005xx`~`0011xx`, type 10~51) 45종을 BMS `#WAV` 파싱·`BmsDtTable`·`DBStageInfoExperimentChart`에 통합해 보스 발사체 충돌과 레인·속도 오판을 방지하고 공식 노트 표(`NoteDataMananger`) 규칙을 적용했습니다.
  - `84-0`을 숙주로 복제한 가상 곡(`1999-N`)에서도 `FoolQaActManager.IsSelectFoolQaActSong`이 활성화되도록 확장하고, 곡 폴더의 `questions.txt` / `quiz.txt`(`질문 | 정답 | 오답`)로 커스텀 문항을 주입할 수 있습니다.
- **퀴즈/물음표 메서드 진단 로그 모드 (`ModConfig.EnableQuizDiagnostics` · `QuizDiagnosticsPatches`)**:
  - `UserData/MelonPreferences.cfg`의 `EnableQuizDiagnostics`(기본 `false`)를 켜면 `StageBattleComponent.FoolHandler`, `FoolQaActManager`, `BattleQuestionData`, `BattleQuestionContext`, `BattleQuestionCoreController`, `FoolLegendBattleQuestionView.Start`의 비-가상 메서드 호출 흐름과 퀴즈/물음표 노트(`001101`/`001102`) 상태를 `[QuizDiag]` Info 로그로 출력합니다. (기본값 `false`에서는 훅을 설치하지 않습니다.)
- **로직 테스트**: 공식 기믹·퀴즈 파서 테스트 7종을 추가해 총 278개 테스트가 통과합니다.

## [0.17.11] - 패치 구조 정리 · 에이징 커브 진단 재미 모드 · 커스텀 스킨 셰이더 손상 복구

패치 폴더·이름 규칙을 통일하고, **에이징 커브 진단 재미 모드**와 **씬 전환 후 커스텀 스킨 셰이더 손상 복구**를 추가했습니다.

- **패치 배치·클래스명·네임스페이스 통일 (`refactor/patch-layout-cleanup`)**:
  - `Patches/` 아래 기능별 폴더(`Battle/Hud|Judge|Notes|Result|Scene`, `Chart`, `Media`, `Menu/*`, `Save`, `Sandbox`, `Skin`, `Diagnostics`)로 패치 파일을 재배치하고, 관찰·로그 전용 패치를 `Diagnostics/`로 모았습니다.
  - 네임스페이스(`muse_dash_test`), `[HarmonyPatch]` 속성 표기, 패치 클래스 이름(`대상타입_메서드[_역할]_Patch` / `기능Patches`)을 통일하고 `CODE_REFERENCE.md` 및 관련 문서를 동기화했습니다.
- **에이징 커브 진단 재미 모드 (`AgingCurveAnalyzer` · `AgingCurveSession` · `AgingCurveOverlay` · `AgingCurvePatches`)**:
  - 플레이 중 타격 오차(ms) 편향·분산(UR)·후반 지구력 저하·고밀도 연타 처리력을 분석해 6성 이하 곡 클리어 시 `PnlVictory` 결과 화면 우측 상단에 병원 진단서 컨셉의 **게임 피지컬 나이(14~85세)·등급·진단명·소견 카드**를 표시합니다(6성 이하 실기 확인 완료, 7성 이상 배틀당 1줄 안내 로그 후 건너뜀).
  - `save custom key/config.txt` v9 `[9] 재미 모드`에 `에이징커브진단=true`(기본 켜짐) 토글을 추가했습니다.
  - 오토플레이 사용 시 `0세 (AI)` / `오토플레이 도핑 적발!`, 강제퍼펙트 사용 시 실제 손 타이밍 기준 나이 + `[강제퍼펙트 도핑]`을 표시합니다.
- **커스텀 스킨 캐시 셰이더 손상 복구 (`CustomSkinInjector` · `NoteSkinInjector` · `SkinFolderRules.IsBrokenShaderName`)**:
  - 곡 선택창(`UISystem_PC`) 복귀 후 배틀 재진입 시 게임 번들 셰이더 언로드로 캐시된 커스텀 스킨 머티리얼이 `Hidden/InternalErrorShader`로 바뀌어 캐릭터가 투명해지던 문제를 감지해, 손상된 캐시를 파괴하고 원본 머티리얼로부터 자동 재빌드하도록 수정했습니다.
  - `CustomSkinInjector`의 리소스 해제/캐시 정리를 `CustomSkinInjector.Lifecycle.cs`로 분리했습니다.
- **로직 테스트**: 에이징 커브 분석 10종 및 손상 셰이더 판별 1종을 추가해 총 271개 테스트가 통과합니다.

## [0.17.10] - 동방 블랙(Bad Apple!!) 커스텀 캐릭터·분신 스킨 머티리얼 오버라이드 지원

`Bad Apple!!`(`scene_touhou_black`)에서 커스텀 캐릭터 스킨과 동시치기 분신(`*_ghost`)이 일반 컬러/하늘색으로 남던 문제를 수정했습니다(`Bad Apple!!` 실기 확인 완료).

- **`CustomSkinInjector.ResolveEffectiveMaterial`**: `SkeletonAnimation.CustomMaterialOverride`와 `SkeletonRendererCustomMaterials.customMaterialOverrides`(`!overrideDisabled`) 폴백 조회를 추가해, `SetParent` 중 `OnDisable()`로 사전이 비워져도 동방 블랙(`*_touhou_black`) 본체(`PeroPeroGames/BadApple`)·동시치기 분신(`Unlit/Ghost`) 머티리얼을 그대로 이어받도록 수정했습니다.
- **`SkinFolderRules.CharacterCacheKey`·`CharacterBuildLabel`**: 머티리얼 오버라이드 변형별로 캐릭터 스킨 캐시 키를 분리해 일반 곡과 동방 블랙 곡을 오갈 때 캐시가 섞이지 않게 했습니다.
- **`Patch_Inject_ReplaceBadApple`**: `TouhouLogic.ReplaceBadApple(GameObject)` Postfix 안전망을 추가해 `Init` 이후 오버라이드가 채워지는 경로도 덮었습니다.
- **로직 테스트**: 변형 캐시 키 및 라벨 단위 테스트 3종을 추가했습니다(총 260개 통과).

## [0.17.9] - 감사 24차: 도구·스크립트 견고화·전 문서 실측 정합성 동기화·저장소 위생 정리

v0.17.8 이후 3차 감사(24차)에서 릴리즈/빌드/초기화/분석 스크립트의 방어력을 높이고, `README.md`·가이드·실험·아키텍처·MD2 문서 전반의 실코드 불일치 항목을 일괄 정정했습니다.

### 도구 · 스크립트 · 저장소 위생
- **`tools/check-code-reference.ps1` & `tools/release.ps1`**: 마크다운 상대 링크 검증 범위에 루트 `CHANGELOG.md`를 추가(총 55개 마크다운 파일 검증)했고, `release.ps1`의 `$GamePath` 따옴표·공백·슬래시 정규화(공백 시 `-p:GamePath` 생략) 및 문서 검증 오류 메시지를 정정했습니다.
- **`build.bat` & `scripts/`**: `build.bat`에서 MSBuild 실행 전 비어 있거나 존재하지 않는 `GAME_PATH`를 즉시 차단하고 Visual Studio `BuildTools` 에디션을 탐색 목록에 추가했습니다. `scripts/reset_progress.bat`는 백업 파일명에 `<steamID>` 접두(`!TIMESTAMP!_!SAV_NAME!`)를 보존하고 삭제(`DEL_ERR`/`REG_ERR`) 실패 시 exit 1로 종료하도록 보강했으며, `scripts/scene_survey.py`는 `goOfTr.get(t)` 안전 조회 및 400개 절단 전 `nsprites_distinct` 집계를 적용했습니다.
- **`.gitignore` 및 작업 트리 정리**: 로컬 `IsilDump/`와 빈 `.agents/` 디렉터리를 `.gitignore`에 추가하고 미추적 빈 `.agents/` 폴더를 제거했습니다.

### 문서 정합성 전수 동기화
- **보스·크리스마스·강제 퍼펙트·오프라인 샌드박스 정정**: 제거된 `BossRewriteRules`/`BossRule` 잔재를 `MODDING.md`·`LOGGING_AND_TROUBLESHOOTING.md`·`BOSS_EXPERIMENTS.md`·`CODE_REFERENCE.md`에서 정리하고 `Boss_SceneBossChange_Patch`의 커스텀 차트 보스 유지 차단을 명시했습니다. `ForceChristmas` 범위(공식곡·전역, 커스텀 곡 `info.txt` 격리)와 `ForcePerfectPatch`(`Cool(2)`/`Great(3)`만 승격, `Miss(1)` 순정 유지), `OfflineNetworkSandboxPatch.Private_SendRequest`·`DLCVerify` Prefix/Postfix·`OFFLINE_SANDBOX.txt` 시작 시 1회 로드(`Reload()`)를 관련 가이드 및 MD2 문서에 반영했습니다.
- **내부 구조·링크·표 동기화**: `CODE_REFERENCE.md`(`MusicButtonCell_UiRefresh_Patch`), `CUSTOM_CHART_GUIDE.md`(`아티스트` 키 행 추가·빈 행 제거·전용 BMS 에디터 안내), `MOBILE_TOUCH_AND_INPUT_GUIDE.md`(설정 UI 로그 Verbose 전용), `GHOST_NOTE_ALPHA_HOLD.md`(`AnimCacheKey` 구조체 키), `StageBattleComponent_Reconstruction.md`(패치 줄 번호 링크 현행화), `MOD_SYSTEM_BLUEPRINT.md`(`DataManager.Save` Prefix/Postfix), `MD2_TAG_RETARGET_MAP.md`(누락 훅 3행 및 `m_MaskValue` 딕셔너리 분리 반영), `MUSE_DASH_2_SPECULATIVE_GUIDE.md`(BGA 15ms/±15%/0.5s·진행바 오디오 길이 기준·AP `Cool 0`+골드 단색·`skin test/character|note/` 구조)를 실제 코드 기준으로 동기화했습니다.

## [0.17.8] - 감사 23차: 업데이트 내성 격리·핫패스 할당/마샬링 제거·죽은 코드/로그 정리

v0.17.7 이후 2차 전수 감사(23차)에서 업데이트 시 JIT/링킹 실패 위험, 프레임·로드 핫패스의 불필요한 할당·IL2CPP 마샬링, 죽은 코드 및 반복 로그 노이즈를 정리했습니다.

### 업데이트 내성 · 안전성 보강
- **`NoInlining` JIT 격리 확대 및 비활성 재시도 방지**: `HwaSyncManager.TryUpdateProgressBarCore()`(`progressBarAccessDisabled` 1회 비활성화), `BossPatch.ReadCurBossIndexSafe()`, `GameMusicScenePreLoadEnemyPatch.LogPreLoadEnemyState()`를 `NoInlining` 헬퍼로 분리하고, `NoteAnimationSyncPatch`·`KeysoundProbe`·`PnlMusicOverride`의 Unity null 체크(`== null`) 및 공유 헬퍼(`GetStageBattle`)를 보강했습니다.
- **패치 방어·게이트 정합성**: `OffsetHookPatches`의 3개 Postfix(`FixedOffset`/`FixedMusicOffset`/`DBStageInfo.delay`)에 `__instance == null` 방어를 추가하고, `JudgmentBar.TouchResult`에 오류 1회 로깅 가드, `HywStageManager`의 `FeatureGuard("StageCheck")` 단일 격리, `PnlStagePatch`의 `EnableCustomChart`/`EnableCustomTag` 게이트, `ModReflection.SafeGetNonIndexedProperty` 베이스 타입 탐색 보강, `FeatureGuard` null 기능명 방어, `HwaMenuBgmController` 은퇴 클립 정리 외곽 예외 격리를 적용했습니다.

### 핫패스 성능 · 할당/마샬링 제거
- **프레임·디스코드·마우스·비디오**: `DiscordPresenceManager.SetResults`에서 `!EnableDiscordRPC` 조기 반환 및 미사용 `score` 매개변수를 제거했고, `MouseTouchBridgePatch`의 `Cursor.visible`/`lockState` 중복 대입을 차단했으며, `HwaBattleMediaController.MonitorVideoPlayback` 코루틴과 `CustomTagPatch.LogIndexDiagnostics`, `GameMusicSceneInitPatch.InspectPureSceneSegmentsFromStageInfo`, `CollabEndTimeDumpPatch`를 `Verbose` 게이트/`Prepare()` 뒤로 격리했습니다.
- **패널·지문**: `PnlMusicDiagnostics.Extraction`의 `GetValue` 사전 필터, `PnlStagePatchHelper.TextDebug`의 조건부 문자열 마샬링, `PnlRecordPatch`의 Verbose 전용 Prefix 제거, `ChartFingerprint` 중복 `File.Exists` 제거를 적용했습니다.

### 정리 · 테스트 · 문서
- **죽은 코드 및 미사용 `using` 제거**: 미참조 상태였던 `Core/GameBindings.cs`와 `Il2CppWrapperBase.AddMaskValue`, `DeviceDetector._hasBattery` 정적 필드, `BmsParser.IsCommentLine`, 빈 `DiscordManagerDebugPatch.ResetCache()`, `PnlStagePatchHelper.InstanceMembers`, 중복 `CustomRecordStore.ComboNoteCount` 본문을 정리하고 다수 파일의 미사용 `using MelonLoader;` 및 과도한 반복 `Msg` 로그를 `Verbose`로 낮췄습니다.
- **로직 테스트·문서 동기화**: `CustomRecordStore.ComboNoteCount` 및 `FeatureGuard` 경계 테스트 2종을 추가해 총 257개 테스트가 모두 통과하며, `ARCHITECTURE.md`·`CODE_REFERENCE.md`·`MOD_SYSTEM_BLUEPRINT.md`를 현행화했습니다.

## [0.17.7] - 감사 22차: v0.17.6 회귀 복구·ISIL 오프라인 네트워크 차단·누수/수치 방어

v0.17.6 감사 직후 2차 전수·ISIL 교차 검증에서 발견한 회귀 3건, 실 HTTP 재시도 누수, 네이티브/리소스 누수, 비유한 수치 경계를 수정했습니다.

### 고친 것 (회귀 · 오프라인 차단 · 누수 · 수명주기)
- **v0.17.6 회귀 3건 복구**:
  - `InputOverlay.Config`: `airAlpha`·`groundAlpha`·`inactiveAlpha` 클램프가 `0..1`로 들어가 `0..100` 백분율 설정(기본 85/85/55)이 1% 투명도로 뭉개지던 회귀를 `0..100`으로 바로잡았습니다.
  - `HwaSyncManager`: `TryUpdateProgressBar()`에서 UI 미탐색 시 `ResetCache()`를 호출해 직접 푸시된 `cachedBgaPlayer`를 지우고 탐색 쿨다운을 초기화하던 회귀를 제거하고 슬라이더 캐시만 비우도록 수정했습니다.
  - `PatchInstaller`: `TryRegisterPatchMethod`의 `GetMergedFromType` 호출을 `try/catch (TypeLoadException)`으로 감싸 클래스 레벨 누락 타입이 있어도 생존 메서드 부분 적용이 실제로 복구되도록 고쳤습니다.
- **ISIL 실측 기반 오프라인 네트워크 재시도 차단 (`OfflineNetworkSandboxPatch`)**: `StandardNetworkRequest.FailCallback`이 `m_RetryCount < m_MaxRetryCount`일 때 `Private_SendRequest()`로 즉시 재시도해 실 HTTP 요청을 보내던 경로를 차단하도록 `m_RetryCount = m_MaxRetryCount` 설정과 비가상 `Private_SendRequest` Prefix를 추가했습니다.
- **리소스·상태·커스텀 매칭 보강**:
  - `HwaMenuBgmController` 코루틴 완료 시 `activeMenuBgmCoroutine` null 초기화, 요청 준비 예외 시 `request?.Dispose()`, 적용 예외 시 `RetireMenuClip` 호출을 추가했습니다.
  - `BattleStartSyncPatch`의 `FixedOffset`/`FixedMusicOffset` 훅과 `ModConfig.FeatureMap["HwaSync.Battle"]`을 `EnableBattleMedia || EnableCustomChart`로 열어 `EnableBattleMedia=false`에서도 커스텀 차트 진행바가 동작하게 했습니다.
  - `TouchInput` `ResetInputSystemSlotCache()` 예외 격리 + `FileNotFoundException` 치명 분류, `CustomRecordStore.SaveResult` 일시적 지문 실패(`null`) 시 기존 지문 보존, `CustomRecordStore.Serialization` `\uXXXX`/`\b`/`\f` 역이스케이프 및 `float.IsFinite`, `AccuracyMath`/`DiscordPresenceManager`/`BmsParser.Lexer`/`BmsWavParser`의 `Infinity`/`NaN` 방어를 추가했습니다.
  - `DiscordPresenceManager.SyncExternalPresence`로 외부 `SetUpdateActivity` 후 중복 제거 캐시 고착을 방지하고, `NoteSkinInjector` 씬 캐시 리셋·실험모드 전환 감지, `GhostNoteAlphaHold` 언로드 `SkeletonDataAsset` 가지치기, `DBStageInfoExperimentChart` 비정상 롱노트 길이 상한 조기 중단, `MouseTouchBridgePatch` 프레임별 비활성 터치 슬롯 정리, `PnlMusicTagPatch` 실시간 매니페스트 제목 반영, `SignatureDumper` 멤버별·백업 삭제 격리를 반영했습니다(로직 테스트 255개 통과).

## [0.17.6] - 감사 21차: 전수 감사·오프라인/커스텀 태그 안정화·핫패스 병목 해소·문서/테스트 보강

저장소 전체 C# 소스·스크립트·테스트·문서를 전수 재감사하여 잠재 버그, 리소스 누수, 업데이트 내성, 핫패스 할당 병목을 일괄 개선했습니다.

### 고친 것 (오프라인 · 커스텀 태그 · BMS · UI · 미디어)
- **오프라인 샌드박스 구매 시각 우회 (`OfflineCustomSandbox`, `OfflineSandboxRules`)**: `SteamApps.GetEarliestPurchaseUnixTime(AppId_t)` Prefix(`1600000000u`)를 추가하고, `OFFLINE_SANDBOX.txt` 파싱 규칙을 게임 비의존 `OfflineSandboxRules`로 분리했습니다.
- **가상 곡/앨범 `m_MaskValue` 공유 및 태그 재등록 보강 (`CustomTagRegistrySupport`)**: 복제된 `AlbumsInfo`·`MusicInfo`에 독립 `m_MaskValue` 딕셔너리를 할당하고 실패하던 `AddMaskValue`/무효 `SetAlbumMetadata` 호출을 정리했으며, 재등록 시 기존 슬롯을 안전하게 교체하도록 개선했습니다.
- **BMS 파싱 · WAV 해석 정확성 (`BmsParser`, `BmsParser.Lexer`, `BmsWavParser`, `BmsDtTable`, `TextNormalizer`)**: Base36 `#BPM0G`~`#BPMZZ` 키를 지원하고 채널 `02`(변박/마디 길이) 무시 경고를 추가했으며, `#WAV*` 경로가 영문 축약형 정규화에 오염되지 않게 표시 메타데이터(`TITLE`/`ARTIST`/`SUBTITLE`/`GENRE`)만 정규화했습니다. `Initial 'D'` 등 따옴표 표기가 합쳐지지 않게 부정 전방탐색을 보강하고, `BossNameRegex` 선행 숫자 앵커(`(?<![0-9])`)와 `BossSceneRegex`/`DtRegex` 경계·`NumberStyles.None` 검증으로 오매칭을 막았습니다.
- **매니페스트 · 파일 · 기록 저장 (`HwaManifestLoader`, `AtomicFile`, `CustomRecordStore`, `ChartFingerprint`)**: 루트 `info.txt`를 하위 폴더보다 우선하고 `커스텀곡아티스트` 별칭 및 `NaN`/`Infinity` 거부를 추가했습니다. `AtomicFile` 임시 파일명을 GUID 기반으로 고유화하고, `CustomRecordStore.ParseJson`의 null 가드·제어문자(`\r\n\t`) 이스케이프·`NaN` 방어 및 현재 판 결과 기준 Discord RPC 갱신을 적용했습니다.
- **UI · 미디어 · 씬 수명주기 (`HwaMenuBgmController`, `HwaBattleMediaController`, `HwaSyncManager`, `CoverImageManager`, `StageBattleComponentPatch`, `ForcePerfectPatch`, `InputOverlay`, `JudgmentBar`, `PnlPreparationPatch`, `HywStageManager`)**: 메뉴 BGM 유예 클립 코루틴 coalescing·상태 초기화 보강, BGA `VideoPlayer` 직결 푸시(1초 `Camera.main` 폴링 제거), `GameMain` 진입 시 커버/제목 캐시 정리, `MusicButtonCell.UiRefresh` 훅 및 `DBMusicTag.m_CurSelectedMusicInfo` O(1) 조회 전환(220+ 멤버 리플렉션 스캔 제거), `config.txt` 빈/잠금 파일 보존 및 수치 클램프, `GhostNoteAlphaHold` `(IntPtr, string)` 구조체 키·`NoteSkinInjector` `injectedCount` 리셋·`APModPatch` 배틀 2회차 이후 `PremiumFont` 재탐색 차단·`DiscordManagerDebugPatch` `PnlBattle.instance` 직결을 적용했습니다.

### 업데이트 내성 · 도구 · 문서 · 테스트
- **업데이트 내성·리플렉션·로깅**: `ModReflection` 베이스 타입·백킹 필드·`Enum.Parse` 및 부정 캐시 지원, `PatchInstaller` 클래스+메서드 Harmony 어트리뷰트 병합, `DeviceDetector` 일반 노트북 UMPC 오탐 축소, `KeysoundProbe` `ProbeState __state` 및 `StageBattleComponent` 캐싱, `ChristmasFestivalPatch`/`DisableUpdateNoticePatch`/`SaveDataManagerPatch`/`PnlStagePatch`/`SetSelectedMusicNameTxtPatch` `try/catch`/`Finalizer`/`Prepare()`/`new Type[0]` 보강, 불필요한 `BossRewriteRules` 및 Verbose 미사용 `Msg` 노이즈를 정리했습니다.
- **도구·문서·로직 테스트**: `tools/release.ps1`의 `Push-Location`/종료코드/빈 `FileVersion`/`GameVersionCheck` 파싱/안전한 태그 정리를 보강하고, `tools/check-code-reference.ps1`에 문서 상대 마크다운 링크 전수 검사를 추가했으며 `build.bat`·`reset_progress.bat`·`scene_survey.py`를 다듬었습니다. 로직 테스트를 253개(모두 통과)로 확장하고 전체 문서를 동기화했습니다.

## [0.17.5] - 감사 20차: 판정바·ALL PERFECT·강제퍼펙트·터치·리소스·업데이트 내성·성능 보강

`f371129` 판정/AP/강제퍼펙트 보강과 20차 정적 감사를 묶어 런타임 정확성, 중도 설정 전환, 리소스 정리, 업데이트 내성, 프레임 성능 및 문서·테스트를 보강했습니다.

### 고친 것 (판정 · 입력 · 리소스 · 세이브)
- **ALL PERFECT 판정 및 판정바/강제퍼펙트 정교화 (`f371129` + 20차 보완)**:
  - `AccuracyMath.IsAllPerfect`에 `CoolResult == 0`과 반올림 전 실제 정확도(`GetTrueAccuracyNew() >= 0.99999f`) 조건을 추가해 Cool 1 이상이거나 하트/음표 누락(은별)을 AP로 오판하지 않도록 바로잡았습니다.
  - `ForcePerfectPatch`는 `Cool`/`Great`만 승격(미스 미승격)하고 `GameTouchPlay.TouchResult` 6파라미터 시그니처를 명시했으며, `m_TimeNodeOrders` 승격 전 원본 `tno.result`를 `TimeNodeOrderBackup`에 백업해 배틀 도중 `강제퍼펙트`를 끌 때 즉시 원본 판정으로 복원하고 배틀마다 초기화합니다.
  - `JudgmentBar`는 `GameGlobal.gTouch.tickTime`을 우선 사용해 실제 키 입력 오차를 표시하되, `!isSkill && !isElfinSkill` 가드(`JudgmentBarRules.ResolveInputTimeSeconds`)로 캐릭터·엘핀 스킬 자동 판정이 직전 키 입력 시각을 빌리지 않게 차단했습니다.
- **터치스크린 단타(같은 프레임 `Began && Ended`) 레인 판정 수정 (`MouseTouchBridgePatch`)**: `InjectButtonUp`에서 `_touchSlotHasLane`이 미기록이거나 `contact.Began`이 true인 경우 슬롯의 옛 값이 아니라 현재 `contact.Position`으로 레인을 직접 계산하도록 보완했습니다.
- **배틀 진입 시 메뉴 커스텀 스트리밍 BGM 즉시 은퇴 (`HwaBattleMediaController`)**: `StopMenuMonitoring` 대신 `StopCustomMenuBgm`을 호출해 배틀 시작 시점에 메뉴 미리듣기 스트리밍 `AudioClip`을 즉시 정지·은퇴시킵니다.
- **곡 셀 null 선택 오염 방지 (`MusicButtonCellPatch`)**: `musicInfo == null` 또는 빈 UID일 때 `"(null)"` 문자열로 `LastClickedMusicUid`·`RememberMusicSelection`을 덮어쓰지 않고 조기 반환합니다.
- **오프라인 샌드박스 `DLCVerify` 보강 (`OfflineCustomSandbox`)**: `SteamManager.DLCVerify`에 `Postfix`를 추가해 샌드박스 활성 시 메서드 실행 후에도 `m_DoSomething1 = true`, `m_DoSomething3 = true`를 보장하고, 구현되지 않은 콜라보 날짜 고정 주석을 실제 동작 설명으로 바로잡았습니다.

### 업데이트 내성 · 성능 · 정리
- **업데이트 내성 강화**:
  - `APModPatch`의 `target.IsFullCombo()`·`target.GetTrueAccuracyNew()` 호출을 `[NoInlining]` + `try/catch` 헬퍼로 격리해 게임 업데이트 시 시그니처가 바뀌어도 `TrySaveCustomRecord`가 중단되지 않게 했습니다.
  - `PnlRankHookPatch`의 `PnlRank.NsRefreshFail` 훅에 `Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose)`와 명시적 파라미터 배열(`typeof(Il2Cpp.NexResultDescription.ErrorType), typeof(string)`)을 추가했습니다.
  - `ProgressBarPatch`의 `PnlBattle.MusicProgressInit` 훅에 `Prepare() => ModConfig.EnableCustomChart`와 `new Type[0]`을 명시했습니다.
- **성능 최적화 (`HwaSyncManager`)**: 배틀 UI에 `sldProgress`가 없을 때도 `ProgressSliderMissingRetrySeconds`(0.5초) 쿨다운을 적용해 매 프레임 `PnlBattle.instance`·`sldProgress` IL2CPP 조회가 반복되지 않게 했습니다.
- **코드 정리·문서·테스트**:
  - `ForcePerfectPatch` 요약 로그의 불필요한 `Miss=...` 필드, `AlbumTagTogglePatch` 임시 주석, `BmsParserTests` 중복 테스트를 제거하고 `DBStageInfoExperimentChart` XML 주석·`APModPatch.VictoryBanner` 주석 및 README·가이드·레퍼런스 문서를 현행화했습니다.
  - `ForcePerfectRules`·`JudgmentBarRules` 순수 헬퍼와 회귀 단위 테스트 5종을 추가했습니다(총 246개 통과).

## [0.17.4] - 감사 19차: 일본어 Shift-JIS BMS 디코딩·레디고 생략 싱크·BGA/미리듣기/디스코드 버그 수정, 업데이트 내성·UMPC 핫패스·문서 전면 보강

저장소 전체 C# 소스(166개)·테스트·스크립트·문서를 전수 정밀 재감사하고, 실제 게임 로그(`26-11-28_15-10-13.log`)와 `Decompiled/`·`Unity.InputSystem.dll` 대조로 찾아낸 버그·리소스 누수·업데이트 취약점·UMPC 프레임 병목·문서 불일치를 일괄 해소했습니다.

### 고친 것 (버그 · 싱크 · 세이브 · 리소스 보호)
- **일본어 Shift-JIS BMS·`info.txt` CP949 오디코딩(文字化け) 수정 (`TextFileDecoder`)**: CP949(통합완성형 UHC)의 선행·후행 바이트 범위가 Shift-JIS 히라가나·가타카나·1수준 한자 바이트 쌍 대부분을 희귀 확장 한글 음절로 포함해 `#TITLE テスト` 같은 일본어 BMS가 예외 없이 깨진 희귀 한글(`"긡긚긣"`)로 읽히던 문제를 고쳤습니다. CP949와 Shift-JIS가 둘 다 엄격 디코딩에 성공하면 KS X 1001 상용 한글·자모·한자 점수와 Shift-JIS 전각 가나·한자 점수를 비교해 인코딩을 정확히 판별합니다(한국어 CP949 한글·한자는 그대로 `cp949` 유지).
- **레디·고 생략 설정 시 배틀 미디어 미주입 및 지연 로드 싱크 오차 수정 (`BattleStartSyncPatch`, `HwaBattleMediaController`)**: 게임 설정에서 레디·고 연출이 생략되면 `PnlReadyToggle.PlayReadyGo`가 호출되지 않아 `FixedOffset`까지 숙주 곡 음소거가 풀리고, 지연 로드 보정이 음수 `delay`·`offset`을 빼먹어 영구 싱크 오차가 생기던 문제를 수정했습니다. `PnlReadyToggle.OnStageStart` Postfix를 보조 주입 지점으로 추가하고, `gameMusicStarted` 이후 도착한 BGM은 `Math.Max(0, delay + timeFromMusicStart - offset)`으로 정확히 시크합니다.
- **진행바 비활성 시 BGA 영상 미재생 회귀 수정 (`HwaSyncManager`)**: v0.17.3 슬라이더 캐시 리팩토링에서 `sldProgress`가 비활성·미탐색이면 BGA 시작(`TryStartVideoAtMusicTime`)과 드리프트 동기화까지 건너뛰던 조기 반환을 분리하고, `NaN`/`Infinity` 방어를 추가했습니다.
- **오디오 없는 가상 곡 선택 시 이전 커스텀 미리듣기 잔류 수정 (`HwaMenuBgmController`, `AudioManager_PlayBgm_Patch`, `AudioSource_SetClip_Patch`)**: `.ogg`가 없는 가상 곡으로 옮길 때도 이전 커스텀 미리듣기 보호 훅이 숙주 미리듣기를 막고 옛 클립을 계속 재생하던 문제를 `ShouldProtectCustomMenuBgm`으로 바로잡고, `menuSource.clip` 대입 전에 `injectedMenuClip`을 먼저 기록해 Postfix 오인 은퇴를 차단했습니다.
- **기타 런타임·리소스·세이브 결함 수정**:
  - `DiscordPresenceManager` 재진입 가드(`IsSendingModPresence`)를 추가해 모드가 보낸 Presence를 `DiscordManagerDebugPatch`가 게임 호출로 오인해 `"In Menu"`로 덮어쓰던 경쟁을 차단하고, 미초기화 시 불필요한 `Shutdown()` 로그를 없앴습니다.
  - `CustomPlaySession.RememberBattleChart`/`TakeBattleChartFingerprint`에 `(uid, difficulty)` 쌍을 함께 보관해 배틀 중단 후 다른 곡·난이도 결과 저장 시 옛 지문이 섞이지 않게 하고, `CustomRecordStore.Serialization` JSON 파서에 역이스케이프(`\"`, `\\`, `\n`, `\uXXXX`)를 추가했습니다.
  - `SaveDataManagerPatch` 세이브 정화 대상에 `full_combo_music`·`fail_count` 및 `Account` 하위 리스트(`History`, `ForceSelectedHistory`, `Collections`, `Hides`, `UnlockMasters`, `UnlockAlbums`, `Brightnesses`, `LevelConfig`, `UnlockStages`)를 보강했습니다.
  - `HwaBattleMediaController`의 진행 중 배틀 BGM 코루틴·`UnityWebRequest` 중지 시 명시적 `Abort()`/`Dispose()` 해제, 비디오 재진입 시 쿼드 파괴 전 `Stop()`, `CustomSkinInjector` 아틀라스 머티리얼 `DontUnloadUnusedAsset` 설정, `EmbeddedResource` 0바이트 파일 자가 복구 및 원자적 쓰기, `MainMod`의 `Init.HwaFolder` 순서 교정(`PatchHealthCheck` 덤프 삭제 방지), `HywStageManager` 첫 프레임 워터마크 미복구·승리 화면 조기 종료 판정 수정, `StageBattleComponentPatch` `GameRestart` 허위 경고 억제, `HwaManifestLoader` 하위 폴더 존재 시 `info.txt` 최우선 선택을 적용했습니다.

### 업데이트 내성 강화
- **패치 사전 검증·JIT 격리·리플렉션 폴백 확대**: `PatchInstaller`가 `CreateClassProcessor` 전에 대상 메서드 존재(`InspectPatchClassTargets`)를 먼저 확인하고, 다중 메서드 패치 클래스의 개별 어트리뷰트 `TypeLoadException`을 격리했습니다. `ModReflection`은 읽기 전용/쓰기 전용 프로퍼티 뒤에 숨은 백킹 필드(`m_X`/`_x`/`<X>k__BackingField`) 폴백과 1회 경고를 지원합니다.
- **비활성 기능 `Prepare()` 게이트 및 명시적 파라미터 타입 확대**: `BattleStartSyncPatch`(`EnableBattleMedia`), `DBStageInfoPatch`(`EnableCustomChart`), `GameMusicSceneInitPatch`/`GameMusicScenePreLoadEnemyPatch`/`SceneFlowPatch`, `SetSelectedMusicNameTxtPatch`/`MusicButtonAreaTitlePatch`/`PnlMusicTagPatch` 등에 `Prepare()`와 오버로드 안전 `Type[]` 명시를 확대하고, `APModPatch`·`ForcePerfectPatch`·`StageBattleComponentPatch`·`SaveDataManagerPatch`·`CustomPlaySession.LastKnownMusicUid`에 `NoInlining`/예외 격리를 보강했습니다.
- **`SignatureDumper` 리플렉션 방어**: 손상된 메타데이터 기본값의 `FormatException` 방어, `DBNull`/`Missing` 스킵, 문자·문자열 리터럴 이스케이프, `build.bat`/`release.ps1` `GamePath` 끝 슬래시 정규화를 적용했습니다.

### 병목 및 UMPC 프레임 할당 최적화
- **UMPC 멀티터치 매 프레임 IL2CPP 래퍼·박싱 약 2,600회/초 제거 (`TouchInput`)**: `Touchscreen.Pointer` 인스턴스별로 10개 슬롯의 `TouchPressControl`·`Vector2Control` 참조를 캐시(`InputSystemSlotCache`)해 매 프레임 `touches` `ReadOnlyArray` 생성과 슬롯별 `press`/`position` 래퍼·GC 핸들 할당을 제거했습니다.
- **배틀·승리 화면·채보 주입 핫패스 경량화**:
  - `HywStageManager`가 승리/실패 화면 진입 후 매초 160회씩 `GameObject.Find`를 돌던 현상을 `stageEnded` 래치와 `HealthBarFinder` 0.5초 재탐색 쿨다운으로 차단하고, 비-Verbose에서 `GetComponentInParent<Canvas>()` 탐색을 생략했습니다.
  - `GhostNoteAlphaHold`의 곡별 가시성 판정 2초 캐시 및 비-고스트 노트(`type != 0`) `note.uid` 문자열 마샬링 생략, `Patch_Inject_BlackGirlBattle`의 비-캐릭터 컨트롤러 포인터 캐시(`NonCharacterControllers`)로 노트 풀 재사용 시 `gameObject.name` 마샬링 제거, `MouseTouchBridgePatch`의 `StandloneController`↔`InputManager` 중복 실행 방지 가드(`_inInputManagerCall` + Finalizer), `ChangeFeverValuePatch` Postfix 트램펄린 제거를 적용했습니다.
  - `DBStageInfoExperimentChart`에서 홀드 중간 마디 생성 시 `start` 복제 재사용(마디당 27필드 마샬링 제거), `RecountNoteTypes` 홀드 마디 `uid` 마샬링 생략, `MoveNote` 값 타입 1회 읽기, 공식 곡 미등록 노트 스캔의 Verbose 전환(씬 10~12 포함)을 적용했습니다.

### 문서 및 테스트
- `README.md`(`EnableAllPerfectSound`·`EnableAPMod` 설명 교정, 폴더 트리 누락 파일 추가), `AGENTS.md`, `CODE_REFERENCE.md`, `ARCHITECTURE.md`, `MOD_SYSTEM_BLUEPRINT.md`, `MODDING.md`, `LOGGING_AND_TROUBLESHOOTING.md`(`F8` `KeysoundProbe` 섹션 추가), `CUSTOM_CHART_GUIDE.md`, `CUSTOM_SKIN_GUIDE.md`, `CHECKLIST.md`, 실험·역추론·Muse Dash 2 대비 문서의 코드 줄 번호 및 동작 설명을 현행 소스와 일치시켰습니다.
- `Assert.Equal`의 `NaN`/`Infinity` 처리와 테스트 러너의 비공개/비-`void` 테스트 누락 검증을 추가하고, Shift-JIS/CP949 디코딩·JSON 역이스케이프·스킨 JSON 바이트 검사·오프셋/매니페스트 우선순위 등 단위 테스트 10종을 보강했습니다(총 241개 통과).

## [0.17.3] - 감사 18차: AP 판정 일원화·업데이트 오판 방지, 노트 스킨 교체 안전화, 배틀 프레임 할당 제거

v0.17.2에서 새로 들어간 코드(1,136줄)를 실기 전에 다시 정독해 고친 묶음입니다.

### 고친 것
- **ALL PERFECT 판정 3중 중복 일원화 및 업데이트 오판 방지**: 승리 배너(`APModPatch.VictoryBanner`), 풀콤보 효과음 뮤트(`AllPerfectSound`), 커스텀 기록 저장이 AP를 따로 판정했고(한 곳은 컴파일 타임 필드 접근), 리플렉션으로 판정 수를 못 읽으면 `0`으로 물러났습니다. 게임 업데이트로 `m_GreatResult`/`m_MissResult` 이름이 바뀌는 날 모든 풀콤보가 Great 0·Miss 0으로 읽혀 AP 배너·효과음 뮤트·기록 AP 배지가 잘못 붙을 수 있었습니다. 판정을 `VictoryDataCache.IsAllPerfect` → `AccuracyMath.IsAllPerfect` 한 곳으로 모으고, 못 읽은 값은 `-1`(`AccuracyMath.UnreadableJudgeCount`)로 받아 AP가 아니게 했습니다(기록에는 0으로 저장).
- **배틀 중 노트 스킨 파일 교체 시 화면 노트 깨짐 방지 (`NoteSkinInjector`)**: v0.17.2부터 옛 스킨 에셋을 하위 머티리얼·텍스처까지 파괴하게 되면서, 배틀 도중 `skin test/note/…` 파일을 덮어쓰면 재사용(풀링) 중인 노트가 지워진 머티리얼로 그려질 수 있었습니다. 교체된 옛 에셋은 은퇴 목록(`RetiredAssets`)에 두었다가 그 노트들이 사라지는 씬 전환(`ResetSceneCache`) 때 해제합니다.

### 병목
- **배틀 중 매 프레임 IL2CPP 래퍼 할당 제거 (`HwaSyncManager`)**: 진행바 갱신이 프레임마다 `PnlBattle.instance` → `CurrentBattleUIComp`(2회) → `sldProgress` → `gameObject`를 다시 읽어 래퍼(각각 GC 핸들 포함) 5개를 새로 만들었습니다(144fps면 초당 700개 남짓). 슬라이더를 캐시하고 Unity 생존 검사만 하며, UI 구성 교체에 대비해 1초마다 다시 찾습니다. 배틀 밖 판정·캐시 초기화는 예전과 같습니다.
- `ProgressBarPatch.ReadChartDurationFromStageInfo`가 노트마다 `configData`(값 타입 박싱 getter)를 두 번 읽던 것을 한 번으로 줄였습니다.

### 정리
- 호출되지 않던 `CustomSkinInjector.CheckObfuscatedJson`(파일을 따로 한 번 더 읽는 옛 검사), `DBStageInfo_SetRuntimeMusicData_Patch.GetDoubleExclusionReason`, `AudioSource_SetClip_Patch.SetMenuPanelActive`를 지웠습니다.
- `AGENTS.md` 인수인계 머리말의 누적 이력(세션마다 자동으로 읽히는 긴 한 줄)을 최근 항목만 남기고 `CHANGELOG.md`·감사 문서로 넘겼습니다.

### 테스트
- `AccuracyMathTests`에 AP 판정·못 읽은 판정 수·기록용 보정 테스트 3종을 추가했습니다(총 231개 통과).

## [0.17.2] - 감사 17차: 기록·FMOD/VRAM 누수·BGA 복귀 싱크 버그 수정, 업데이트 내성·핫패스·도구·문서 전면 보강

### 고친 것 (버그 · 크래시 · 리소스 누수)
- **배틀 중 BMS 수정 시 기존 최고 기록 덮어쓰기 버그 수정**: `CustomRecordStore.SaveResult()`가 로드 단계에서는 디스크의 현재 BMS 지문을, 저장·아카이브 단계에서는 배틀 시작 지문(`TakeBattleChartFingerprint`)을 쓰던 불일치를 해소해 로드·아카이브·저장이 모두 동일한 배틀 지문을 사용하도록 통일했습니다.
- **배틀 스트리밍 BGM 즉시 파괴 크래시 위험 해소 (`HwaBattleMediaController`)**: 메뉴 BGM과 동일하게 `streamAudio = true` 배틀 BGM 클립에도 3초 은퇴 유예(`RetireGraceSeconds`)와 지연 스윕 코루틴을 적용해 FMOD 비동기 스트리머 UAF 크래시(`0xc0000005`)를 원천 차단했습니다.
- **메뉴 BGM `UnityWebRequest` 네이티브 누수 및 공식 곡 전환 미은퇴 수정 (`HwaMenuBgmController`)**: `MelonCoroutines.Stop`이 `finally`를 실행하지 않아 빠른 곡 전환 시 `UnityWebRequest`가 누수되던 문제를 명시적 `Abort()`/`Dispose()` 추적으로 수정하고, 공식 곡으로 전환할 때도 이전 `injectedMenuClip`을 은퇴 처리하며 정지 중 `AudioSource_SetClip_Patch` 재진입 가드를 추가했습니다.
- **Spine 커스텀 스킨 네이티브 VRAM 영구 누수 수정 (`CustomSkinInjector`, `NoteSkinInjector`)**: `DontUnloadUnusedAsset`이 걸린 하위 `Material`·`Texture2D`·`SpineAtlasAsset`·`TextAsset`까지 함께 해제하는 `DestroyRuntimeAsset`을 도입하고, 난독화 JSON 감지·PNG 디코딩 실패 시 즉시 정리 반환하며, 씬 전환 시 노트 스킨 포인터 캐시를 초기화(`ResetSceneCache`)합니다.
- **일시정지 복귀 시 BGA 자가 드리프트 및 지연 로드 싱크 보정**: `ResumeMedia`가 비디오 재개 직전 `playbackSpeed = 1f`로 복구하도록 수정해 0.5초 쿨다운 동안 변속 상태가 유지되며 오차가 누적되던 문제를 해결했고, `HwaSyncManager.ResetCache()`에 `ResetDriftStats()`를 연동하며, 배틀 BGM 로드가 `FixedOffset` 이후 끝난 경우 `timeFromMusicStart` 위치로 1회 시크 후 재생하도록 보강했습니다.
- **고스트 알파 복원 불능·크리스마스 5번 보스 누락·Verbose 아이템 노트 NRE 수정**: `GhostNoteAlphaHold.ResetCache()`가 `originalAlphas`를 지우지 않게 하여 `GameRestart`/공유 `SkeletonData` 재사용 시 고스트 알파 복원을 보장하고, `BossPatch`에서 숙주 씬 ≠ 5 + 크리스마스 활성 + BMS 첫 보스 `0501_boss` 조합을 `0501_boss_christmas`로 정규화했으며, `DBStageInfoExperimentChart` Verbose 로그의 `noteData.effect == null` NRE와 주입 예외 시 `originalNotes` 롤백·공식 행 아이템 노트 `noteData.id` 보존을 추가했습니다.
- **`config.txt` 파싱 실패 덮어쓰기 방지 및 안내문 교정 (`InputOverlay.ConfigFile`)**: `EnsureCanonicalConfigFile()`이 이미 읽은 텍스트를 단일 파싱하고 파싱 실패 시 기본값으로 기존 `config.txt`를 덮어쓰지 않도록 수정했으며, 오토플레이 주석을 실제 동작(첫 로드부터 반영)에 맞게 바로잡았습니다.
- **`SignatureDumper` 중첩 타입 덮어쓰기 및 시그니처 오출력 수정**: 중첩 타입 파일명에 선언 타입 체인(`Outer.Inner.cs`)을 포함해 덮어쓰기 소실을 막고, `const` 접근 제어자·`static` 프로퍼티·이벤트 접근 제어자를 정확히 출력하도록 수정했습니다.

### 업데이트 내성 · 스레드 안전성 · 도구
- **비활성·오프라인 샌드박스·진단 패치 `Prepare()` 확대 (25+개)**: `OfflineCustomSandbox.Initialize()`를 `PatchInstaller.ApplyAll` 앞으로 옮겨 오프라인 샌드박스·커스텀 태그·커스텀 차트·체력바·히든 가이드·입력 오버레이·Verbose 진단 훅들이 꺼진 상태에서 네이티브 트램펄린 자체를 걸지 않도록 확장했습니다.
- **JIT 격리·부분 복구·리플렉션 내성 강화**: `PatchHealthCheck.CheckMusicTagManagerPatchHealth`(`NoInlining` + `DumpInitMethods` 폴더 생성 + `StaticConstructor` 지원), `PatchInstaller`(동적 타깃 JIT 부분 복구 및 어트리뷰트 병합), `ModReflection`(`TryCast` 닫힌 제네릭 캐싱 + `SafeGetField` `AmbiguousMatchException` 방어), `APModPatch.VictoryBanner`/`AllPerfectSound`/`BossPatch` 리플렉션·`NoInlining` 일원화, `TouchInput` 깨진 백엔드 자동 비활성화, `MainMod.HandleExperimentStageUpdate` 중복 `try/catch` 제거(`FeatureGuard` 정상 연동), `SaveSelectionGuard` 빈 값 오염 방지를 적용했습니다.
- **스레드·원자적 I/O 보강**: `OffsetHookPatches`에 `SyncLock` 동기화 및 `EnableCustomChart`/숙주 곡 정합화를 적용하고, `AtomicFile.WriteAllBytes`/`CopyAtomicShared` 및 EOF 확장 읽기를 추가해 기록 `.bak`·아카이브 복사도 공유·원자적 방식으로 통일했습니다.
- **릴리즈·빌드 스크립트 보강**: `tools/release.ps1`의 `gh run list` JSON·`git` 조회에서 PowerShell 5.1 `stderr` 혼입을 분리(`Invoke-CapturedStdout`)했고, `build.bat`의 이중 `Mods` 복사·`Restore` 오류 미검사·빈 `GAME_PATH` 경로 오작동을 수정했습니다.

### 병목 및 메모리 할당 최적화
- **채보 주입·정렬·더블 판정 파이프라인 경량화**: `DBStageInfoExperimentChart`의 단건 일반 노트 이중 복제 생략, 아이템 노트 불필요 `CloneNoteConfigData` 생략, `ApplyBmsDoubleState` 조기 필터링·`Sort()` 제거, `SortBmsNotesByShowTick`의 `noteData` 6회→1회 박싱 축소, `GameMusicScenePreLoadEnemyPatch` Verbose 게이트 전환.
- **인게임 프레임·UI·입력 핫패스 최적화**: `HwaSyncManager` 메뉴 체류 시 `PnlBattle.instance` 조회 0화 및 쿨다운 조기 반환, `InputOverlay.Render`·`JudgmentBar` `OnGUI` 매 프레임 `GUIStyle.normal` IL2CPP 래퍼 할당 제거 및 `tickDuration <= 0` NaN 방어, `HywTextStyler` 포인터 캐시로 매 HP 틱 `GetComponent<Shadow>/<Outline>` 제거, `TouchInput` `t.press` 30→10회/프레임, `AudioSource_SetClip_Patch` Postfix `HasRetiredClips` 선행 체크, `APModPatch.AddScore` 단락 평가 순서 교정, `DiscordManagerDebugPatch` 곡 선택 중 `FindObjectOfType<PnlBattle>()` 생략, `CustomTagPatch.LocalizationPatches` 스코프 선검사, `PnlPreparationPatch` 공식 곡 지연 코루틴 제거, `SaveDataManagerPatch` 공식 곡 2차 조회 생략, `SongAudioFiles`·`TextFileDecoder`·`TextNormalizer` 캐시/문화권 최적화.

### 문서 및 테스트
- `README.md`, `AGENTS.md`, `CODE_REFERENCE.md`, `DISCORD_RICH_PRESENCE.md`, `CHECKLIST.md`, `AUDIT_2026-11-14.md`의 오래된 설명과 코드 불일치를 전면 현행화했습니다.
- `AtomicFileTests`·`RecordArchiveTests`·`ManifestAndOffsetTests`에 단위 테스트 6종을 추가했습니다(총 228개 통과).

## [0.17.1] - BGA 영상-BGM 싱크 정밀도 대폭 향상·일시정지 복귀 위상 보호

### BGA 비디오 및 오디오 동기화 개선
- **배틀 시작 시점 미세 위상차 제거**: `HwaSyncManager.TryStartVideoAtMusicTime`에서 시작 시간 검사 임계치를 기존 `0.05f`(50ms)에서 `0.001f`(1ms)로 완화했습니다. 배틀 시작 시점에 BGM이 0.01~0.04초 부근을 지나고 있을 때 비디오 시크를 건너뛰어 초반에 최대 40~50ms의 위상차가 형성된 채 출발하던 문제를 원천 차단했습니다.
- **일시정지 복귀(`ResumeMedia`) 위상 보호**: ESC 일시정지 후 배틀 재개 시 `VideoPlayer`와 `AudioSource` 간의 재개 레이턴시 차이로 순간적인 오차 점프가 생기던 문제를 방지하기 위해 `HwaSyncManager.NotifyResume()`을 신설했습니다. 재개 직후 0.5초간 안전 쿨다운을 부여하고 통계를 재설정하여 BGA가 급격히 튀거나 떨리지 않고 부드럽게 동기화 상태로 복귀합니다.
- **동적 드리프트 추종 게인 강화**: 데드밴드를 20ms에서 15ms로 정밀화하고 속도 조절 게인을 `1.0`에서 `1.2`로 향상시켰습니다(오차 50ms 발생 시 즉시 ±6% 재생 속도 조절). BGA 영상 속 오디오 트랙과 BGM 간의 콤 필터링(에코/플랜징) 위상차를 훨씬 빠르고 부드럽게 밀착 수렴시킵니다.

## [0.17.0] - 곡 선택 ALL 태그 목록 0곡 버그 수정·감사 15차 업데이트 내성·병목·도구 전면 보강

### 고친 것
- **곡 선택 화면 진입 직후 ALL 태그 목록 0곡 버그 수정**: 곡 선택 화면에 들어가면 ALL 태그인데도 곡 목록이 0곡으로 비어 있던 문제를 고쳤습니다(태그 패널에서 곡을 눌러야 채워졌음). 원인은 커스텀 태그(`1999`) NRE를 막는 `MusicTagManager_RefreshStageDisplayMusics_Patch`가 게임의 "지금 태그로 갱신"(`-1`)까지 막은 것입니다. 이제 `-1`은 지금 태그가 커스텀(`1999`)일 때만 막습니다(`TagRefreshRules`). 실기 확인(2026-11-27): 진입 직후 803곡 정상 표시, 커스텀 태그 16곡 선택·그 상태로 재진입 시 오류 0건.
- **`EnableAPMod=false` 기록 저장·효과음 연동 누락 수정**: `EnableAPMod`가 꺼져 있을 때 `AddScore`/`IsFullCombo` 훅이 빠져 `VictoryDataCache.ActiveTarget`이 비면서 커스텀 곡 플레이 기록 저장(`CustomRecordStore.SaveResult`)과 올 퍼펙트 효과음 제어가 함께 건너뛰어지던 문제를 고쳤습니다. 이제 `GetAccuracy` 패치가 `EnableAPMod`와 무관하게 `ActiveTarget`을 확보합니다.
- **커스텀 Spine 스킨 JSON 난독화 검사 오류 수정**: `CustomSkinInjector`에서 공백만 있는 `.json` 파일을 읽을 때 `IndexOutOfRangeException`이 나거나, UTF-8 BOM이 붙은 정상 `.json`을 암호화된 파일로 오진해 `[ERROR]` 배너를 띄우던 문제를 고쳤습니다.
- **강제 퍼펙트 설정 스위치 반영 보강**: 배틀 중 `config.txt`의 `강제퍼펙트`가 켜질 때 `ModConfig.EnableForcePerfect` 스위치도 함께 확인하도록 정합성을 맞췄습니다.
- **릴리즈 스크립트(`tools/release.ps1`) PowerShell 5.1 `stderr` 오판 수정**: Windows PowerShell 5.1의 `$ErrorActionPreference = 'Stop'`이 `git push`·`dotnet` 등의 정상 `stderr` 진행 출력을 종료 예외(`NativeCommandError`)로 승격해 태그 푸시 후 실패로 오판하던 문제를 `Invoke-Native`/`Invoke-Captured` 격리로 해결했습니다. 또한 `10` 이상 패치 버전 번호에 대한 `FileVersion` 접두 비교와 `dist/notes-v*.md` 이전 초안 자동 정리를 추가했습니다.

### 업데이트 내성 강화
- **JIT 경계 격리(`NoInlining`) 확대**: `MainMod.EnableMultiTouch`, `TouchInput.ReadInputSystemCore`/`ReadLegacyCore`, `CustomRecordStore.ReadBattleDifficulty`/`ReadSelectedDifficulty`, `CustomSkinInjector.PrimaryMaterialOfCore`, `NoteSkinInjector.TryInjectCore`, `Patch_Inject_BlackGirlBattle.TryInjectCore`, `Patch_SpineActionContract.DumpSupplyCore`, `SelectedSongLocalizationScope.ReadFrameCountCore`를 별도 `NoInlining` 메서드로 분리해 게임 업데이트나 런타임 환경 차이로 멤버가 바뀔 때 상위 폴백·예외 격리가 안전하게 작동하도록 보강했습니다.
- **비활성 기능·Verbose 전용 패치 `Prepare()` 게이트 확대**: `PatchInstaller`에서 `Prepare()` 판정을 사전 JIT 검사보다 먼저 수행하고, `AutoPlayPatch`, `ForcePerfectPatch`, `BossPatch`, `StageBattleComponent_LoadMusicData_Patch`, `JudgmentBar`, `PnlInputMobilePatch`, `DiscordManagerDebugPatch`, `GameMusicScene_Run_Patch`, `SceneFlowPatch`(관찰 전용 3개, `ChangeNote` 제외), `PnlStagePatch`(관찰 전용 7개), `PnlRankHookPatch`(관찰 전용 3개)에 `Prepare()`를 추가해 꺼진 기능이나 기본 로그 수준에서 불필요한 네이티브 트램펄린 자체를 걸지 않습니다.
- **오버로드·파라미터 모호성 차단**: `ModReflection`, `Il2CppWrapperBase`, `InputOverlay`에서 `AmbiguousMatchException`을 방어하고, 주요 `[HarmonyPatch]` 어트리뷰트에 명시적 파라미터 타입 배열을 지정했으며 `PnlVictoryLoggingPatch`/`AudioManager_PlayBgm_Patch`의 동적 타깃에서 Il2CppInterop 합성 `params` 래퍼를 제외했습니다.
- **핫리로드 스레드 안전성 및 파일 삭제 공유**: `HwaResourceManager`의 매니페스트·가상 UID 컬렉션에 락 동기화를 일원화해 백그라운드 BMS 감시 스레드와의 경합을 막고, `AtomicFile`·`ChartFingerprint` 공유 읽기에 `FileShare.Delete`를 추가해 에디터의 원자적 교체 저장과 충돌하지 않게 했습니다.

### 병목 및 메모리 할당 최적화
- **채보 주입 및 배틀 시작 대량 할당 제거**: `DBStageInfoExperimentChart`에서 `DebugExperimentNotes`/Verbose가 꺼져 있을 때도 조립되던 노트당 문자열 보간·IL2CPP 마샬링 수만 건을 게이트 뒤로 옮기고, `SortBmsNotesByShowTick`의 리스트 재구성을 제자리 덮어쓰기로 바꿨으며, `GameMusicScenePreLoadEnemyPatch`에서 배틀 시작마다 최대 6,000회 발생하던 클로저·박싱 할당을 제거했습니다.
- **인게임 프레임·타격 핫패스 경량화**: `GhostNoteAlphaHold`(고스트 보이기 꺼짐 시 조기 반환), `NoteSkinInjector`(스킨 미존재 스켈레톤 포인터 캐시), `OffsetHookPatches`(`Il2CppSystem.Decimal` 캐시), `APModPatch`(포인터 비교로 매 타격 인터롭 비교 제거), `AudioManager_PlayBgm_Patch`(`object[] __args` 박싱 제거), `BmsDtTable`·`ExperimentHitPointInstaller`(`Substring` 제거), `BmsParser`(`#` 비헤더 줄 조기 통과·정규화 무할당 패스트패스), `SongAudioFiles`(음원 없음 결과 캐시), `CustomSkinInjector`(대용량 스킨 JSON 이중 디코딩 제거), `SaveDataManagerPatch`(`TryGetValue` 단일 조회) 등 전역 병목을 해소했습니다.
- **로케일·크로스플랫폼 일관성**: `SignatureDumper`(실수 리터럴 `InvariantCulture` 및 `AssemblyResolve` 해제), `CustomRecordStore.Serialization`, `CustomRecordUiPatchHelper`, `PnlReportCardPatch`, `RankCellHookPatch`, `HwaManifestLoader` 등에 `CultureInfo.InvariantCulture`와 `\`/`/` 공통 경로 분리를 완비했습니다.

### 문서 및 테스트
- `tools/check-code-reference.ps1`이 부분 문자열 대신 정확한 `.cs` 파일명 단위로 대조하도록 강화하고 `CODE_REFERENCE.md` 누락 항목·`LOGGING_AND_TROUBLESHOOTING.md`·`OFFLINE_CUSTOM_SANDBOX_GUIDE.md`·`MOD_SYSTEM_BLUEPRINT.md`·`README.md`를 최신 코드 기준으로 정비했습니다. CI 워크플로에 `fix/*` 브랜치 트리거를 추가하고 순수 로직 단위 테스트를 222개로 확장했습니다.

## [0.16.9] - 감사 14차·보스 전환 맵 2중 조회 해소·고스트 판정 힙 할당 방지·임시 채보 필터 강화

게임 동작을 바꾸는 기능 추가는 없습니다.

### 병목 및 할당 최적화
- `BmsWavParser`: `xxyy` 보스 전환 노트 판정 시 `XxyyTransitionMap.ContainsKey` 호출 후 `ApplyBossTransitionFromXxyy` 내부에서 다시 `XxyyTransitionMap.TryGetValue`를 호출하던 2중 딕셔너리 조회를 제거했습니다. `ApplyBossTransitionFromXxyy`를 직접 호출하고 결과 상태로 UID 해석 여부를 판별하여 핫패스 룩업을 절반으로 줄였습니다.
- `GameMusicSceneInitPatch`: 씬 노트 로드 시 고스트 노트(`xx=17`) 검사 경로에서 `uid.Substring(2, 2) != "17"` 호출로 인해 매 노트마다 발생하던 `string` 힙 할당을 제거했습니다. `ScenePatchHelpers.IsGhostNoteUid`(`uid[2] == '1' && uid[3] == '7'`)를 도입하여 무할당 인덱스 검사로 최적화했습니다.
- `CustomTagRegistrySupport`: 언어 맵의 기본 이름 조회 시 `languages.ContainsKey("English") ? languages["English"] : ...`의 2중 조회를 `languages.TryGetValue("English", out string eng)` 단일 조회로 단축했습니다.

### 채보 파일 필터링 안정성
- `BmsFileNames.IsTempFile`: 에디터나 다운로더/백업 툴이 남길 수 있는 `.tmp` 및 `.temp` 확장자 파일(`chart.bms.tmp`, `chart.bms.temp`, `*.TMP`)을 임시 파일로 명확히 감지하도록 필터를 보강했습니다.

## [0.16.8] - 감사 13차·공유 읽기 안정화·리스트 할당 최적화·로케일 보강

게임 동작을 바꾸는 기능 추가는 없습니다.

### 파일 입출력 안정화 (공유 잠금 위반 방지)
- `AtomicFile.ReadAllBytesShared` 및 `AtomicFile.ReadAllTextShared`(`FileShare.ReadWrite`)를 신설하고 모든 런타임 파일 읽기 경로에 일괄 적용했습니다.
  - 적용 대상: `TextFileDecoder`, `CustomRecordStore.Serialization`, `CoverImageManager`(`cover.png`), `AlbumTagTogglePatch`(`tag_icon.png`), `InputOverlay.Config`(`config.txt`), `CustomSkinInjector`(`char/note *.atlas`, `*.png`, `*.json`).
  - 외부 텍스트 에디터(메모장, VS Code 등), Spine 에디터, 그래픽 툴, 클라우드 동기화 또는 백업 프로그램이 쓰기 핸들을 쥐고 있어도 공유 위반 예외(`IOException`) 없이 안전하게 로드됩니다.

### 병목 및 할당 최적화
- `CustomTagRegistry.RegisterAll`: 가상 앨범 및 곡 등록 시 마샬링된 Il2Cpp 문자열 리스트(`displayMusicList`)를 `info.SetTagUids`에서 재사용하도록 개선했습니다. 매 실행 및 태그 갱신마다 불필요하게 4회씩 발생하던 무거운 네이티브 리스트 할당을 1회 줄였습니다.
- `BmsNoteMatcher`: 차트 채널별 노트 분류 시 `notesByChannel.ContainsKey` 후 인덱서 접근(`notesByChannel[...]`)을 수행하던 2중 딕셔너리 조회를 `TryGetValue` 1회 조회로 단축했습니다.
- `CoverImageManager`: `MusicCellImageDiagnostics`의 `loggedUids` `HashSet`에 `StringComparer.Ordinal`을 지정하여 불필요한 문화권 가중치 비교 연산을 제거했습니다.
- `CustomContentIds.IsVirtualSong`: 가상 곡 식별 비교를 `!string.Equals(uid, AlbumUid, StringComparison.Ordinal)`로 최적화했습니다.
- `AlbumTagTogglePatch`: 태그 UID 판정 시 `string.Equals(..., StringComparison.Ordinal)`을 적용했습니다.

### 로케일·문화권 일관성
- `DiscordPresenceManager`: 플레이 결과 리포트 시 정확도 포맷(`{displayAcc:F2}%`)에 `CultureInfo.InvariantCulture`를 적용하여 쉼표 표기 OS 환경에서도 온점 표기(`0.00%`)로 일관되게 전송되도록 보강했습니다.
- `JudgmentBar`: 판정 오프셋 표시(`{offsetMs:F0} ms`)에 `CultureInfo.InvariantCulture`를 적용했습니다.

### 테스트
- `AtomicFileTests`에 파일이 `FileAccess.ReadWrite, FileShare.ReadWrite`로 열려 있는 동시성 상황에서의 바이트/텍스트 공유 읽기 검증 테스트 2종을 추가했습니다 (총 211개 로직 테스트 통과).

## [0.16.7] - 감사 12차·기록 조회 병목 해소·아카이브 구버전 호환·BMS 파서 내성

게임 동작을 바꾸는 기능 추가는 없습니다.

### 병목 해소
- 곡 선택/준비 화면에서 슬롯마다 불리는 `CustomRecordStore.LoadResult` 안에서 `ChartFingerprint.ForUid`를 최대 4회 중복 호출하던 것을 1회 계산 후 전달하도록 개선했습니다. 동일 파일에 대한 불필요한 `FileInfo` 파일시스템 메타데이터 질의가 제거되었습니다.
- `TextFileDecoder.ReadAllText`가 `MemoryStream` 버퍼 복사를 거치던 것을 파일 크기 기반 직접 배열 할당 읽기로 전환해 대형 채보 읽기 시 버퍼 재할당 및 GC 압박을 줄였습니다.

### 업데이트 내성·안정성
- 채보 지문 보관소(`RecordArchive`) 복원 시 폴더 키 보관본이 없을 경우 레거시 `uid` 키 보관본(`record/archive/{uid}_{diff}.{fingerprint}.json`)도 확인하도록 보강했습니다. 폴더 명칭 도입 이전이나 과도기에 보관된 옛 기록도 안전하게 복원됩니다.
- 오프라인 플래그(`OFFLINE_SANDBOX.txt`) 및 기록 파일(`record/*.json`) 읽기를 공유 읽기 모드(`FileShare.ReadWrite`)로 전환하여 외부 에디터나 클라우드 동기화 툴이 파일을 열고 있을 때 발생할 수 있는 파일 잠금 충돌(`IOException`)을 방지했습니다. `OFFLINE_SANDBOX.txt` 파싱에 `StringComparison.Ordinal`을 적용했습니다.
- `AtomicFile.WriteAllText`의 `finally` 정리 과정에서 임시 파일(`.tmp`) 삭제 실패 시 원본 예외나 성공 상태가 덮어써지지 않도록 안전하게 격리했습니다.
- BMS 파서(`BmsParser.Lexer`)가 `#WAV` 접두를 가진 비-WAV 헤더(예: `#WAVETABLE` 등)를 만났을 때 셀 폭을 비정상적으로 확장하여 마디 파싱을 망가뜨리던 문제를 해결했습니다. 이제 표준 Base36 규격(2 또는 3자리 영숫자)만 WAV 키로 인식합니다.
- `BmsWavParser`에서 `_dt`가 있는 노트 파싱 시 `NormalizePrefabName`을 불필요하게 2회 중복 호출하던 것을 1회로 정리했습니다.

### 로케일·로그 최적화
- `CustomRecordUiPatchHelper`의 점수(`FormatScore`, 천 단위 구분 `N0`) 및 정확도(`FormatAccuracy`, `0.00%`) 포맷에 `CultureInfo.InvariantCulture`를 적용하여 유럽 등 쉼표 소수점 OS 환경에서도 일관된 UI 문자열을 보장합니다.
- 타이틀 및 메뉴 전환 시 반복 호출되던 `DisableUpdateNoticePatch` 버전 체크 훅의 로그 레벨을 `Msg`에서 `Verbose`로 하향하여 콘솔을 깔끔하게 유지합니다.

## [0.16.6] - 감사 11차·채보별 기록 보관·BMS/info.txt 인코딩 판별

### 기록
- 곡 폴더의 BMS를 갈아끼운 뒤 한 판 하면, 덮기 직전의 옛 채보 기록을 `record/archive/{곡 폴더}_{난이도}.{채보 지문}.json`으로 보관합니다. 예전에는 처음 덮을 때의 원본 하나만 `.bak`으로 남아, A → B → C로 바꾸면 B의 최고 기록이 사라졌습니다.
- 채보를 예전 것으로 되돌리면 그 채보의 보관 기록을 찾아 결과창·기록 카드·곡 선택 화면에 다시 보여주고, 다음 판부터 그 기록에 이어서 최고 기록·플레이 횟수를 쌓습니다. 예전에는 되돌려도 "다른 채보의 기록이라 표시하지 않습니다"로 빈 기록부터 시작했습니다.

### 인코딩
- BMS 채보와 곡 폴더의 `info.txt`를 UTF-8로만 읽던 것을, BOM(UTF-8/UTF-16) → UTF-8 → CP949 → Shift-JIS 순으로 가려 읽습니다(`TextFileDecoder`). 메모장에서 'ANSI'로 저장한 `info.txt`의 한글 키(`난이도N bms`, `크리스마스 …`, `dt를 권장 표로 고치기`)가 깨져 조용히 무시되거나, CP949·Shift-JIS BMS의 `#TITLE`·`#WAV` 파일 이름이 깨질 수 있었습니다. 올바른 UTF-8 파일은 예전과 똑같이 읽힙니다. UTF-8이 아닌 `info.txt`를 읽으면 로그에 한 줄 남깁니다.

## [0.16.5] - 감사 10차·MelonLoader 버전 경고·문화권 무관 문자열 비교

게임 동작을 바꾸는 기능 추가는 없습니다.

### 업데이트 내성
- 시작할 때 MelonLoader 버전을 검증 버전(0.7.3)과 비교해 다르면 `[GameVersion]` 경고 한 줄을 남깁니다. 로더가 바뀌면 Il2Cpp 래퍼 어셈블리가 다시 만들어지는데, 게임 버전·`GameAssembly.dll` 크기 검사로는 이 경우가 드러나지 않았습니다. 버전은 `MelonLoader.dll`의 어셈블리 버전으로 읽어 로더 내부 API에 기대지 않습니다. 기능은 끄지 않습니다.
- `config.txt`의 키·참/거짓 값 해석과 메뉴 BGM 소스 이름 매칭이 실행 PC의 문화권(`ToLower()`)을 따르던 것을 문화권 무관(`ToLowerInvariant()`)으로 바꿨습니다. 터키어 등 대소문자 규칙이 다른 로케일에서 `I`가 다른 글자로 바뀌어 매칭이 어긋날 수 있었습니다. `config.txt`에 쓰는 `true`/`false`도 같은 방식으로 씁니다.

### 병목
- 노트 uid 접두 판정(`uid.StartsWith("0002")` 등, 채보 주입 때 노트마다 호출)과 그 밖의 리터럴 접두 비교 26곳을 서수 비교(`StringComparison.Ordinal`)로 바꿨습니다. 기본 `StartsWith(string)`은 문화권 비교라 ICU를 거쳐 느리고, 로케일에 따라 결과가 달라질 수 있습니다.

## [0.16.4] - 감사 9차·BMS 감시 오류 복구·키음 계측 비용·코드 레퍼런스 전수화

게임 동작을 바꾸는 기능 추가는 없습니다.

### 업데이트 내성·안정성
- 채보 실시간 감시(`HwaResourceManager.Watcher`)가 감시자 오류를 받지 않아, 에디터가 여러 파일을 한꺼번에 저장하거나 곡 폴더를 복사해 감시 버퍼가 넘치면 그 사이 채보 변경이 로그 없이 반영되지 않던 문제를 고쳤습니다. 이제 오류를 경고로 남기고 모든 곡을 다시 읽도록 예약하며, 감시가 멈췄으면 다시 겁니다. 감시 버퍼도 8KB → 64KB로 늘렸습니다.
- 재로드 타이머 콜백이 앞 콜백이 끝나기 전에 다른 스레드에서 겹쳐 돌 수 있어, 같은 곡을 두 번 동시에 읽고 늦게 끝난 쪽(옛 내용일 수 있음)이 캐시를 덮을 수 있었습니다. 도는 중에 온 예약은 콜백이 끝난 뒤 한 번 더 돌게 미룹니다.

### 병목
- 상시 켜진 키음 계측(`KeysoundProbe`)이 키음마다 `clip.name`(IL2CPP 문자열 복사)을 읽던 것을 클립별 한 번으로 줄였습니다(배틀마다 캐시 비움, `AllPerfectSound`와 같은 방식).
- 게임 BGM 소스의 `clip` 대입 훅이 로그에만 쓰는 클립 이름을 Verbose가 꺼져 있어도 읽던 것을 Verbose일 때만 읽습니다.

### 문서
- `docs/architecture/CODE_REFERENCE.md`에 '12. 전체 파일 지도'를 추가했습니다. 모드 소스 161개 중 73개가 문서에 한 번도 나오지 않았습니다.
- `tools/check-code-reference.ps1`을 추가해 CI(`Logic Tests`)와 `tools/release.ps1`이 모든 소스 파일이 레퍼런스 문서에 있는지 확인합니다. 새 파일을 문서에 안 적으면 실패합니다.
- `ModConfig` 설명의 토글 개수(13 → 14)를 바로잡았습니다.

## [0.16.3] - 감사 8차·패치 Prepare 일관화·핫패스 비용·로케일 수정

게임 동작을 바꾸는 기능 추가는 없습니다. (`v0.16.2`는 별도 태그·릴리즈를 올리지 않았으므로, 아래 `0.16.2` 항목도 이번 `v0.16.3` 배포에 함께 포함됩니다.)

### 업데이트 내성
- `PatchInstaller`가 패치 클래스의 `Prepare()` / `[HarmonyPrepare]`를 일반 설치(`ApplyAll`)와 부분 복구(`ApplySurvivingMethodPatches`) 양쪽에서 일관되게 검사하도록 보강했습니다. `Prepare()`가 `false`를 돌려주거나 예외를 던진 패치는 대상 검사·적용·집계에서 안전하게 제외됩니다.

### 병목
- 매 노트 타격마다 불리는 `AbstractFeverManager.AddFever` 훅에서 `Verbose` 로그가 꺼져 있으면 `DateTime.UtcNow` 시계 조회를 건너뛰고 Postfix를 즉시 반환하도록 줄였습니다.
- 진단 전용 훅 `PnlMenu_OnEnable_DebugPatch`에 `Prepare()`를 붙여 `Verbose`가 꺼져 있을 때는 훅 자체를 걸지 않습니다.
- `CollabEndTimeDumpPatch`가 `Verbose`가 꺼져 있을 때 `AlbumJsonIndexDefine`의 정적 프로퍼티 60여 개를 리플렉션으로 읽던 시작 시 비용을 제거했습니다.
- `MouseTouchBridgePatch`(매 프레임 불리는 입력·커서 훅 8개)에 `Prepare() => ModConfig.EnableMobileTouch`를 붙여 `EnableMobileTouch=false`일 때 훅 자체를 걸지 않도록 했습니다.
- `SpineActionController.PlayByKey` 핫패스(`GhostNoteAlphaHold`, `NoteAnimationSyncPatch`)와 `KeysoundProbe.OnUnityPlayOneShot`의 null 비교를 관리 비교(`is null` / `is not null`)로 바꿨습니다.

### 버그 수정
- `InputOverlay.WriteConfigFile`이 실수 설정값(`판정바틱유지시간` 등)을 시스템 로케일로 쓰던 문제를 `CultureInfo.InvariantCulture`로 고쳤습니다(쉼표 소수점 OS에서 `1,2`로 저장돼 `TryParseFloat`가 못 읽던 왕복 불일치 해소).
- `GhostNoteAlphaHold`의 복사·붙여넣기 예외 로그 라벨을 실제 메서드 이름으로 바로잡았습니다.

### 문서
- `README.md`, `docs/architecture/AUDIT_2026-11-14.md`, `AGENTS.md`를 최신 기능·릴리즈 자동화(`tools/release.ps1`·`CHANGELOG.md`)·감사 8차 결과에 맞게 갱신했습니다.

## [0.16.2] - 감사 7차·설정 핫리로드 누락 수정·노트 경로 비용

게임 동작을 바꾸는 기능 추가는 없습니다.

### 버그 수정
- `config.txt`를 메모장 등이 저장하는 도중(파일이 비었거나 잠긴 순간)에 읽으면 그 변경이 다음 저장 때까지 반영되지 않던 문제를 고쳤습니다. 이제 읽기에 성공했을 때만 수정 시각을 기록하고, 같은 변경을 1초 간격으로 최대 5번 다시 읽습니다.

### 병목
- 스킨 이름 진단 훅(`SpineActionController.Awake`, 노트·캐릭터가 생길 때마다 호출)을 `EnableSpineSkin`과 Verbose 로그가 둘 다 켜진 실행에서만 겁니다. 예전에는 본문이 바로 돌아가도 노트마다 훅 호출 비용이 들었습니다.
- 모든 효과음마다 불리는 `AudioSource.PlayOneShot` 훅에서 Unity 비교(IL2CPP 호출) 대신 관리 비교를 씁니다.

### 내부
- 기기 감지·기능 토글 로드를 패치 설치보다 먼저 합니다. 패치의 `Prepare()`가 설정을 볼 수 있고, UMPC에서는 패치 설치 로그부터 억제됩니다.
- README에 v0.13~v0.16 기능 요약을 추가했습니다.

## [0.16.1] - 감사 6차·업데이트 내성·릴리즈 자동화

게임 동작을 바꾸는 기능 추가는 없습니다. 정상 경로의 결과는 그대로이고, 업데이트·예외 상황의 복구와 매 프레임 비용을 줄였습니다.

### 업데이트 내성
- 패치 클래스 하나가 적용 중 실패해도(게임 업데이트로 원본 파라미터 이름이 바뀐 경우 등) 이미 걸린 일부를 걷어낸 뒤 메서드별로 다시 걸어, 실패한 메서드만 빠지게 했습니다(`PatchInstaller`).
- `#WAV` 경로의 폴더 접두를 `\`·`/` 둘 다 직접 잘라, Windows에서 만든 채보를 Linux 계열 런타임(Android 포함)에서도 UID로 읽습니다.
- 키음 계측의 타격 연출 깊이가 원본 예외로 고착되면 다음 프레임에 스스로 풀립니다.

### 병목
- 공식 곡 배틀·메뉴에서 BGA 싱크가 프레임마다 IL2CPP 조회를 하지 않습니다.
- `캐릭터 커스텀 스킨=0`이면 노트가 생길 때마다 오브젝트 이름을 읽지 않습니다.
- 배틀 밖(메뉴·로딩)에서는 키음 계측의 F8 키 확인(`Input.GetKeyDown`)을 하지 않습니다.

### 견고성·로그
- 음원 없는 곡에서 채보 길이를 처음 0으로 읽으면 진행바가 멈춰 있을 수 있던 것을 1초 뒤 다시 구하도록 고쳤습니다.
- 30초마다 나오던 `[Sync.BGA]` 오차 요약을 Verbose로 내렸습니다.

### 개발
- CI(Logic Tests)를 Windows 러너로 옮겨 처음으로 초록불이 되었습니다(11-18 도입 뒤 줄곧 실패).
- `tools/release.ps1`: 버전·CHANGELOG·git·CI 확인 → Release 빌드 → 로직 테스트 → 태그·GitHub 릴리즈를 한 번에 합니다. `-p:SkipDeploy=true`로 Mods 폴더 복사를 건너뛸 수 있습니다.
