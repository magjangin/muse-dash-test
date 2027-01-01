[한국어](HANDOVER_NOTES.md) · [English](../../docs-en/architecture/HANDOVER_NOTES.md) · [日本語](../../docs-ja/architecture/HANDOVER_NOTES.md) · [简体中文](../../docs-zh-CN/architecture/HANDOVER_NOTES.md)

# 인수인계 상세 노트 (Handover Notes)

> 이 문서는 루트 [AGENTS.md](../../AGENTS.md)가 시스템 프롬프트 용량 제한으로 잘리는 것을 방지하기 위해 분리한 **상세 설계 의도 · 실측 기록 · 막다른 길(Dead Ends)** 아카이브입니다.  
> 관련 영역(제목/현지화, 노트 속도/dt, 스킨, BGM/BGA 싱크, 세이브 보호, 진행바, 키음 계측, 패치 격리 등)을 수정하거나 디버깅하기 전에 반드시 해당 항목을 먼저 확인하십시오.

---

## 최근 릴리즈 및 주요 실측 이력

- **마지막 갱신**: 2026-12-10 v0.17.46 (플레이 설정 화면 "일반 설정"/"고급 설정" 라벨이 16:9에서 화면 밖으로 잘리던 바닐라 레이아웃 보정, 인게임 실기 확인. 아래 1절 "메뉴 UI 레이아웃 보정")
- **그 전 갱신**: 2026-12-09 v0.17.27~v0.17.41 릴리즈 (37~51차 전수 감사 15회: 고빈도 훅 `catch`의 `ModLogger.ErrorOnce`/`WarningOnce` 전환, `TextNormalizer` 정규식 시간 제한 버그 수정, 런타임 로그 레벨 변경, 세이브 정리 단계 격리, BMS 노트 안정 정렬 등. Release·`SignatureDumper` 빌드 경고 0, 로직 테스트 325개 통과. 인게임 실기 확인은 하지 않음)
- **그 전**: 2026-12-08 v0.17.25 릴리즈 (공식 퀴즈/자동타격 기믹 차트 `config.txt` 우회 + 36차 전수 감사: 기믹/강제퍼펙트/수면린 상호작용 버그·노트 스킨 VRAM 누수·`NoInlining` 격리 10곳·병목·도구/문서 동기화 완료, Release·`SignatureDumper` 빌드 경고 0, 로직 테스트 305개 통과).
- **직전**: 2026-12-07 v0.17.24 (오프라인 오류 팝업 차단·수면 린 시작 시 강제 오토플레이 해제, 로직 테스트 304개) · 2026-12-06 v0.17.14~v0.17.23 (26~35차 전수 감사, 로직 테스트 303개) · 2026-12-05 v0.17.13 (25차 전수 감사, 로직 테스트 302개).
- 그 이전 이력(v0.14.1~v0.17.8, 감사 1~23차)은 [CHANGELOG.md](../../CHANGELOG.md), [AUDIT_2026-11-14.md](AUDIT_2026-11-14.md), `git log --oneline`, `gh release list`를 참조하십시오.

> **2026-11-27 추가 (v0.17.0 반영)**: 곡 선택 화면 진입 직후 ALL 태그인데 목록이 0곡이던 문제의 원인은 이 모드의 `MusicTagManager_RefreshStageDisplayMusics_Patch`였습니다. 1999 NRE를 막으려고 `-1`(게임이 `m_DbMusicTag.m_CurSelectedTagIndex`로 바꿔 쓰는 "지금 태그" 표식, ISIL)까지 막아 `StageRefreshDBDisplayMusics`·`SelectAllTagAndJumpToAssginIndex`의 목록 갱신이 모두 무시됐습니다(2026-06-06 `d9288c2` 도입, 이유 기록 없음). 이제 `-1`은 지금 태그가 1999일 때만 막습니다(`Core/TagRefreshRules.cs`, 로직 테스트 4개). 실측·실기는 에이전트 브리지(`H:\source\repos\muse dash agent bridge`, `stage.tags`)로 했습니다: 수정 전 `-1` → 변화 없음, `1` → 803곡. 수정 후 진입 직후 803곡, 커스텀 태그 16곡 선택, 커스텀 태그인 채로 재진입해도 오류 0건.

> **2026-11-21 추가**: `MelonPreferences.cfg`의 `EnableCustomTag`(기본 true)를 끄면 `CustomTagPatches.MusicTagManager_InitAlbumTagInfo_Patch.Postfix`가 `CustomTagRegistry.RegisterAll`을 건너뛰어 곡 선택창의 '실험 모드' 태그·가상 앨범·곡이 만들어지지 않습니다(실기: 태그 사라짐, 바닐라 곡 선택 화면). `EnableCustomChart`는 태그를 끄지 못합니다(태그 패치에 게이트가 없었고 실기로 확인). 오프라인 샌드박스(`OFFLINE_SANDBOX.txt`)를 끄면 구매 안내가 뜨는 곡이 있고, 한 번은 `SteamApps.BIsDlcInstalled`에서 `Steamworks is not initialized`가 44회 났습니다(Steam 없이 직접 실행, 원인 미확정). 모드 DLL만 뺀 바닐라는 시작 때 '업데이트 요청' 창에 막혀 곡 선택을 못 봅니다(확인 = `VersionHelper.<ShowUpdateConfirmPopup>b__12_0`의 `OpenURL` 뒤 `Application.Quit`, ISIL 확인). 모드의 프리패스는 `DisableUpdateNoticePatch`가 `CheckVersion`·`CheckNeedUpdate`·`CheckUpdateStateAndShowConfirm`·`ShowUpdateTip`·`ShowUpdateConfirmPopup`을 막아 이 경로 전체를 이미 덮습니다(나머지 `HandleVersionInfo` 등은 `CheckVersion`을 통째로 대체해 불리지 않음). 모드 제거 후 롤백 검증(2026-11-21, 일회성): `DisableUpdateNoticePatch.cs`를 링크하고 `ModLogger` 최소 대역만 둔 소형 모드를 메인 모드 대신 `Mods`에 넣고 실행 → 곡 선택(`PnlStage.PlayMusic` 15회)에 도달, `RefreshStageDisplayMusics(1999)` NRE 없음. 로그의 NRE 1건은 시작 때 `IAPHelper.CheckSelectedSkin`(`StartupCheckDlc`)이며 모드 유무와 무관한 바닐라 쪽입니다. 검증에 쓴 세이브는 `SaveSelectionGuard`가 정리한 것이라 오염된 세이브로의 재현은 아닙니다. 소형 모드는 테스트용이라 저장소에 두지 않았습니다(다시 필요하면 이 방식으로 만들면 됩니다).

---

## 1. 설계 의도 (Design Rationale)

### 가상 곡·제목 현지화 & 텍스트 정규화
- 가상 곡은 공식 `MusicInfo`의 얇은 복제본입니다. `MemberwiseClone()` 이후 `BaseDataObject.m_MaskValue` 참조를 원본과 공유하면 가상 곡 마스크 변경이 원본 곡까지 오염시킬 수 있으므로, 복제 직후 `AlbumsInfo`·`MusicInfo` 모두 새 `Dictionary<string, Il2CppSystem.Object>`를 할당해 분리합니다(`CustomTagRegistrySupport`). 제목은 게임이 `m_MusicExInfo.m_AlbumIndex`로 앨범 현지화 표를 고른 뒤 `BaseDataObject.listIndex` 행을 묻는 두 겹 조회로 정해지므로, `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex`에서 `MusicInfoWrapper.listIndex`가 같고 선택 곡 스코프 안일 때만 커스텀 제목으로 답합니다. 판정할 곡은 `SelectedSongLocalizationScope.DrawingUid`(ChangeMusic 안 `SetAchievementPercent`에서 받은 새 곡)를 먼저 씁니다. 세션의 선택 곡은 조회보다 늦게 갱신됩니다.
- 외부 BMS 차트 메타데이터(#TITLE, #ARTIST)나 사용자 작성 `info.txt`에서 인코딩 변환이나 오타로 인해 발생하는 영문 축약형의 비정상적 공백 분리(`you'  re`, `don ' t`, `it ’ s`, `I ` m` 등)는 파싱 단계(`BmsParser`, `HwaManifestLoader`)에서 `TextNormalizer.NormalizeEnglishContractions`로 자동 교정합니다. 인게임 곡 선택, 결과 리포트, Discord RPC 등 전역 UI에서 표준 축약형(`you're`, `don't`, `it's`, `I'm`)이 보장됩니다.

### 노트 속도 · dt · 난이도별 채보 · 씬 스왑
- 노트 속도는 uid `yy`의 속도 자리로 정해집니다. 속도 2·3 uid는 프리팹 끝자리(`_2`/`_3`, 게임에 그 이름만 있음)·`speed`·지상/공중을 그 uid에 맞춥니다. dt는 기본적으로 WAV `_dt`를 그대로 씁니다(권장: 일반 노트 1.48 / 1.28 / 1.18, 홀드 1.47 / 1.26 / 1.10, 보스 발사체 0.8 / 0.76 / 0.6)([NOTE_SPEED_DT.md](../experiments/NOTE_SPEED_DT.md), [HOLD_BAR_LENGTH_DT.md](../experiments/HOLD_BAR_LENGTH_DT.md)). 곡 `info.txt`에 `dt를 권장 표로 고치기 = 활성화`가 있을 때만 `BmsDtTable` 권장표로 덮어쓰고(`ApplyDtTable`, 샌드백·보스 톱니는 제외), 꺼져 있으면 허용 범위(일반 속도 1 = 1.48, 속도 2 = 1.18~1.38, 속도 3 = 0.98~1.28, 나머지 계열은 권장값만) 밖 값을 경고만 합니다(`비활성화`라고 명시한 곡은 켰다면 보정됐을 노트도 미리보기 로그로 보여줍니다). **5번 씬 발사체2·3(`0507yy`·`0508yy`)만 1.07 / 1.03 / 0.83**입니다(비행 애니메이션 `in_boss_2_31/28/24`가 다른 씬 `23/20/17`보다 김, 속도 1 실기 확인 2026-11-11, `BmsDtTable.Scene05ProjectileDt`)([DT_RECOMMENDED_TABLE.md](../guides/DT_RECOMMENDED_TABLE.md), 2026-10-25 추가·실기 확인). 홀드 dt가 다른 이유는 게임이 홀드 막대 길이를 dt가 아니라 속도 단계의 고정 시간(44 / 38 / 33프레임)으로 그리기 때문입니다. 모든 계열을 2026-10-25에 실기로 확정했습니다.
- 난이도별 채보는 `info.txt`의 `난이도N bms`로 지정하고 `BmsChartSet`에 담습니다. 지정 없는 난이도는 기본 채보를 씁니다. 게임의 난이도 값은 두 가지입니다. `DBBattleStage.selectedDifficulty`(`m_MapDifficulty`)는 배틀 씬을 준비할 때 `GetNoteJsonName(out)`으로 채워지므로 배틀에서만 믿을 수 있고(`ResolveBattleDifficulty`), 메뉴는 `DBMusicTag.selectedDiffTglIndex`를 읽습니다(`ResolveSelectedDifficulty`). `TryGetCachedHwaBmsChart`에 난이도 없는 오버로드를 두지 않은 것은, 빠뜨리면 다른 난이도 채보가 조용히 쓰이기 때문입니다. 게임은 숙주의 `<곡>_map<N>`을 먼저 불러오므로, 숙주에 없는 난이도는 `GetMusicDataFromStageInfo` Prefix에서 `m_StageMapName`만 있는 난이도로 바꿉니다. 숙주 차트는 틀일 뿐이고 난이도 번호는 그대로라 채보·기록은 고른 난이도를 따릅니다([CUSTOM_CHART_GUIDE.md](../guides/CUSTOM_CHART_GUIDE.md)).
- 커스텀 음표·하트는 `NoteDataMananger.GetNoteByUid`의 공식 행을 바탕으로 만듭니다. 일반 노트를 복제하면 타격 판정으로 집계됩니다.
- 씬 배경 스왑은 `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)`과 `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)`을 `true`로 패치하여 `LoadMusicData`가 배경 목록(`curSceneChangeType`)만 등록하고 노트 정체(`noteData`/`configData.note_uid`)는 덮어쓰지 못하게 차단합니다(`musicList` 무변형 유지, [SCENE_BACKGROUND_SWAP.md](../experiments/SCENE_BACKGROUND_SWAP.md)).
- 프레임 드랍 직후 늦게 스폰된 Spine 노트는 엔진의 `FixSpineAnim`이 `Animator`만 앞당기고 `SkeletonAnimation`을 빠뜨려 오른쪽에 뒤처지므로, `SpineActionController.PlayByKey`("in")에서 `currentAnimationTime = timeFromMusicStart - showTick`으로 즉시 보정합니다(`NoteAnimationSyncPatch.cs`).

### 정확도 · ALL PERFECT · 강제 퍼펙트
- 커스텀 곡 정확도는 `AccuracyCalculator`가 덮어씁니다: (PERFECT + GREAT/2 + 기어 통과 + 하트 `m_EnergyCount` + 음표 `m_MusicCount`) / 전체.
- ALL PERFECT 판정은 `VictoryDataCache.IsAllPerfect` 한 곳입니다(승리 배너·FC 효과음 뮤트 `AllPerfectSound`·커스텀 기록 저장 공통, 수식은 `AccuracyMath.IsAllPerfect` — FC + Great 0 + Miss 0 + Cool 0 + 실제 정확도 `GetTrueAccuracyNew() >= 0.99999f`). `IsFullCombo()`/`GetTrueAccuracyNew()`는 `NoInlining` 헬퍼로 격리하고, 판정 수는 리플렉션(`ReadJudgeCount`)으로 읽고 **못 읽으면 -1**(`AccuracyMath.UnreadableJudgeCount`)입니다. `ModReflection.GetInt`의 기본 0으로 두면 멤버 이름이 바뀐 업데이트 날 모든 풀콤보가 Great 0·Miss 0으로 읽혀 AP가 됩니다(감사 17차가 그렇게 넣었고 18차에서 고침). 기록에 쓸 때만 `CountForRecord`로 0으로 바꿉니다.
- 강제 퍼펙트는 판정표(`m_TimeNodeOrders`)의 `result`만 그레이트·쿨에서 퍼펙트로 올리고(배틀 중 설정을 끄면 `TimeNodeOrderBackup`으로 원본 값을 복원) `isPerfectNode`는 건드리지 않습니다. 게임은 이 값을 "정확한 시각" 표시로 쓰고, 홀드 꼬리에서는 `LongPressController.OnControllerHit` → `TouchEndResult`가 `isPerfectNode`/`isRight` 칸에서 홀드를 끝냅니다. 게임의 퍼펙트 계열 스킬도 같은 방식입니다(`BlackSkill`은 `BattleProperty.hitRangeAddValue`로 범위만 넓히고 `TimeNodeOrderFactory.RangeFixed`가 칸 생성 전에 반영, `RampageSkill` 등은 `TouchResult`에서 결과 값만 변경).
- **오토플레이 · 수면 린 · 공식 기믹 차트 우회**: `DBSkill.SetAutoPlay`는 `config.txt`의 `오토플레이=false`일 때 몽유소녀 린(수면 린)이 스테이지 시작 스킬 적용(`SkillManager.Apply` 실행 범위, 같은 프레임) 중에 거는 강제 오토플레이만 해제하고, 곡 진행 중의 기믹 오토플레이는 유지합니다. 또한 공식 곡 차트에 물음표/퀴즈(`84-0`·`001101`·`001102`) 또는 자동 타격(`000501`·`000502`) 기믹이 포함된 경우 `ChartGimmickOverrideState.EvaluateForBattle()`가 활성화되어 `config.txt`의 오토플레이·강제퍼펙트·피버충전금지 설정을 우회하며(`StageBattleComponent.Load` Postfix에서 선행 승격된 `m_TimeNodeOrders`도 즉시 원본 복원), 커스텀 곡은 공식 기믹 강제 우회를 적용하지 않고 해당 곡 폴더 로직을 따릅니다.
- **오프라인 샌드박스 오류 팝업 차단**: `OfflineNetworkSandboxPatches`가 `ShowText.ShowInfo`/`ShowInfoForChineseS`/`Show`에서 `OfflineSandboxRules.ShouldSuppressErrorToast`로 오프라인 샌드박스 차단(`-1`)·알 수 없는 오류·게시판/네트워크 오류 보라색 토스트 배너를 원천 차단합니다.

### 커스텀 Spine 스킨 (캐릭터 · 노트)
- 커스텀 Spine 스킨(캐릭터·노트)은 **스킨 파일 좌표가 원본의 ½이고 모드가 원본 `scale` × 2로 읽는** 짝으로 맞춥니다. 게임 원본은 캐릭터·노트 모두 0.005이고 캐릭터 주입기는 0.01 고정, 노트는 `NoteSkinRules.RuntimeScale`입니다. 원본 `.skel`을 Spine으로 가져오는 사용자 작업 흐름에서 좌표가 ½이 되기 때문입니다.
- 스킨 폴더는 종류별로 나눕니다: 캐릭터 `skin test/character/{세트}/`, 노트 `skin test/note/{원본 스켈레톤 이름}/`(`SkinFolderRules`; 새 위치에 없으면 옛 배치 `skin test/{세트}/`를 읽고 세트마다 한 번 로그).
- 사용자가 Spine에서 내보낸 스킨 원본은 `H:\유튜브 곡 모음\음악원본 저작권 O\뮤즈대쉬\내 커스텀 스킨\`에 있습니다(예: `char_1_rampage.atlas/.json/.png`). "스킨 수정했으니 넣어줘"는 여기서 `H:\muse dash hwa\skin test\character\{세트}\`(노트는 `note\{스켈레톤}\`)로 덮어쓰는 뜻이며, 드라이브 전체를 검색하지 마십시오.
- 노트 세트는 원본 `SkeletonDataAsset` 이름(`0411_road_SkeletonData` → `0411_road`)으로 고르고, 프리팹 `actionData`가 부르는 애니메이션이 하나라도 없으면 그 노트는 건너뜁니다([CUSTOM_SKIN_GUIDE.md](../guides/CUSTOM_SKIN_GUIDE.md)).
- 노트 스킨은 **크리스마스 곡에만** 씌웁니다: `ChristmasFestival.ShouldApplyNoteSkinForCurrentSong`(배경·보스 판정 `ShouldForceForCurrentSong`과 같되 config.txt `공식곡에서도 크리스마스 적용하기`는 보지 않음. 그 옵션은 공식 곡의 5번 씬 배경·보스만 바꾸고 `isChristmas`도 건드리지 않음, 2026-11-13 실기 확인)(info.txt `크리스마스 … = 활성화`/`true` 또는 `ForceChristmas`)으로 판정하고, 노트 `Init`마다 부르지 않게 2초 동안 재사용합니다.
- 스킨 아틀라스는 원본 스켈레톤의 아틀라스 머티리얼(`PrimaryMaterial`)을 복사해 텍스처만 바꿉니다(`CustomSkinInjector.BuildAsset`의 `materialPropertySource`, 캐릭터·노트 공통). 동시치기 분신(`*_ghost(Clone)`)은 본체와 같은 텍스처를 전용 셰이더 머티리얼(`char_*_ghost_Material`, `_ColorR/G/B`·`_Alpha`·`_Distortion`)로 그려 반투명 하늘색으로 보이므로 캐릭터 캐시 키를 세트|역할(`SkinFolderRules.CharacterRole`: `main`/`ghost`)로 나눕니다. 또한 동방 블랙(`Bad Apple!!`)에서는 `TouhouLogic.ReplaceBadApple`이 `*_touhou_black` 머티리얼(`PeroPeroGames/BadApple`, 분신은 `Unlit/Ghost`)을 오버라이드하므로, `ResolveEffectiveMaterial`이 `ska.CustomMaterialOverride`와 `SkeletonRendererCustomMaterials.customMaterialOverrides`(`!overrideDisabled`, `SetParent` 중 `OnDisable()`로 사전이 비워지는 경우 대비)를 함께 읽어 변형 캐시 키(`SkinFolderRules.CharacterCacheKey`)로 분리합니다. 원본 머티리얼을 못 읽으면 `Spine/Skeleton` 셰이더로 물러납니다.
- 스킨 파일이 바뀌어 노트 스킨 에셋을 새로 만들면 옛 에셋은 바로 파괴하지 않고 씬 전환(`NoteSkinInjector.ResetSceneCache`) 때 `CustomSkinInjector.DestroyRuntimeAsset`으로 하위 리소스까지 해제합니다(노트는 풀링되어 같은 배틀에서 옛 에셋 머티리얼로 계속 그려지기 때문).
- 캐릭터 스킨은 모든 곡에 적용되며, `save custom key/config.txt` [8] `캐릭터 커스텀 스킨=0/1`로 한꺼번에 끌 수 있습니다(`InputOverlay.enableCharacterSkin`, 집행은 `InjectHelper.TryInject` 한 곳; 사용자가 세트별 항목보다 한 줄 스위치를 원함; 캐릭터↔세트 연결표 `TargetToBaseName`은 게임 오브젝트 이름과 세트 이름이 달라 코드에 둡니다. 노트는 이름이 같아 연결표가 없습니다).

### BGM · BGA · 진행바 · 메뉴 미리듣기 · 키음 계측
- 배틀 커스텀 BGM/BGA 주입(`StartBattleMediaInjection`)은 `StageBattleComponent.Load`가 아니라 **레디·고 직후(`PnlReadyToggle.PlayReadyGo` Postfix, 레디·고 생략 설정일 때는 `PnlReadyToggle.OnStageStart` Postfix)**에 시작하고(`BattleStartSyncPatch.cs`), 클립은 주입 때 `Play()`하지 않고 게임이 음악을 시작하는 `StageBattleComponent.FixedOffset` Postfix에서 틉니다. 게임은 `Load` 약 6.5초 뒤 `FixedOffset`에서 BGM 소스의 `timeSamples`를 `getMusicOffset`(= (delay + 게임시계 − offset) / 클립길이 × 샘플수)로 시크하고 음소거를 풉니다. `Load` 직후에 주입·재생하면 음악이 게임 시작보다 수 초 앞서 흘러 시작 순간에 어긋난 소리가 들렸다가 재동기화됐습니다(2026-11-16 실기 확인). `FixedOffset`은 즉시 시작 경로에서 `FixedMusicOffset`을 인라인하므로 `FixedMusicOffset`만 후킹하면 호출되지 않습니다(둘 다 후킹). `PlayReadyGo`·`OnStageStart`가 모두 불리지 않는 배틀의 안전망으로 `FixedOffset` Postfix에서도 주입을 시작하고, 로드가 늦게 끝나면 `gameMusicStarted`에서 `delay + 게임시계 − offset` 위치로 시크 후 바로 재생합니다.
- 배틀 진행바(`ProgressBarPatch`)는 게임과 같은 공식 **게임 시계(`timeFromMusicStart`, Stopwatch) ÷ 커스텀 음원 길이**(음원이 없을 때만 채보 끝+2초)로 그립니다. 게임의 종료 흐름(`GameMusic.BattleEnd` ISIL, 2026-11-21): 마지막 판정 시각(`lastTnoTime`)에 `BattleEnd`가 시작되고, 승리 배너(`UI/OnShowVictory`)는 `bgm.clip.length − 약 3초`에, `End`는 `timeFromMusicStart ≥ bgm.clip.length`가 되는 순간 예약됩니다. 그래서 같은 시계·분모를 쓰면 `End` 순간 정확히 100%가 됩니다. 게임 트윈(`PnlBattle._MusicProgressInit_b__48_1`)은 숙주 곡 길이로 돌므로 세터 값을 이 비율로 바꾸고, `HwaSyncManager`가 **매 프레임** 같은 값을 넣습니다(0.1초 간격은 숙주 트윈이 끝난 뒤 계단처럼 보였음). 게임 시계는 음악 시작 전엔 지난 배틀 값이 남을 수 있어 `gameMusicStarted`(`FixedOffset`) 뒤에만 쓰고, 기준 길이는 `StopMedia`가 아니라 다음 배틀의 `ResetState`에서만 지웁니다. 승리 배너 때 커스텀 BGM/BGA를 멈추지 않고 바닐라처럼 곡 꼬리를 끝까지 들려주며 정지는 `End`/`Exit`/`Release` Postfix가 맡습니다(사용자 결정). 2026-11-21 실기 "이제 자연스럽다" 확인. ALL PERFECT일 때 `sfx_full_combo`가 안 나는 것은 `AllPerfectSound`의 의도된 뮤트이고 사용자가 유지를 택했습니다(버그로 오인 금지).
- BGA 영상(`video.mp4`, `HwaBattleMediaController.Video.cs` → `HwaSyncManager`)은 레디·고에서 `Prepare()`만 하고, 게임 음악 시작(`gameMusicStarted`) 뒤 BGM이 실제로 돌면 **`bgm.time` 위치(1ms 초과 시 시크)에서** 재생을 시작합니다(`videoStartedAtMusic`; 그 전에는 `ResumeMedia`도 틀지 않음). 기준이 게임 시계가 아니라 `bgm.time`인 것은 영상이 곡 오디오와 같은 타임라인으로 만들어졌기 때문입니다(il vento d'oro: 영상 301.48초, 음원 301.49초). 드리프트는 0.1초마다 재고 15ms 넘게 벗어나면 `playbackSpeed`를 오차에 비례(게인 1.2)해 최대 ±15% 바꿔 따라붙으며, 0.5초 넘을 때만 시크합니다(시크·시작 뒤 2초 대기, 일시정지 복귀 시 `playbackSpeed=1f` 복원 + `NotifyResume()` 0.5초 쿨다운). 영상 오디오는 **기본 끔**(`None`)이고 config.txt `시네마소리=true`일 때만 `Direct`로 냅니다(Prepare 때 정해져 다음 곡부터 반영). 2026-11-21에는 사용자가 영상 소리로 싱크를 판단하려고 켜 두기로 했으나, 2026-12-12 유령열차 BGA를 넣고 "BGM과 BGA에서 동시에 들리는 소리"를 문제로 지적해 기본을 뒤집었습니다. 그 mp4의 오디오는 `music.ogg`와 같은 곡인데 상호상관으로 51ms 늦었고(영상 157.06초, 음원 164.03초), 영상을 `bgm.time`에 맞추는 동기화가 완벽해도 이 51ms가 메아리로 들립니다. BGA 쿼드 정렬은 `Default` 레이어 순서 -22입니다: 게임에는 `Background` 정렬 레이어가 없어(하늘용 `Bg`만 있음) 예전 `Background`/-17은 조용히 `Default`/-17이 됐고, 펫(모든 엘핀 -20)과 캐릭터 그림자(-21)를 덮었습니다(2026-12-12 UnityInfoBridge 실측, 펫 `GameScene/GirlLayer/ElfinPoint/elfin_*`, 카메라 `Camera_2D` 직교 z=-10, 쿼드 월드 z=15). -22는 씬 1~12 배경(`gamescene_NN_assets_all` 정적 분석, Default 최대 -27)과 피버 배경(`char_common_battle`, -23 이하) 바로 위입니다. 대가로 12번 씬 `s12_light_near`(-20)가 BGA 위로 올라옵니다(순서 0 전경 장식은 예전부터 위). 2026-11-21 실기: 평상시 오차 평균 5~6ms, 최대 약 20ms, `[Sync.BGA]` 30초 요약 줄로 확인(이 요약 줄은 2026-11-23부터 Verbose입니다. 싱크를 다시 볼 때는 LogLevel을 Verbose로).
- 키음 누락 계측(`KeysoundProbe`, 관찰 전용)은 게임 키음 경로 `ShowAttackEffect → AttacksController.PlayOneShot(종류별 소스 하나, 재생 중이면 Stop) → AudioManager.PlayOneShot(캐시 없으면 "not cache!" 후 동기 로드) → AudioSource.PlayOneShot(AllPerfectSound 훅)`의 단계마다 실패를 셉니다. 의심 사건(같은 프레임 다른 히트음, Unity 미도달·모드 훅 차단·재생 직후 정지, 타격 연출인데 키음 호출 없음)이 있을 때만 배틀당 Info 한 줄, 개별 줄은 Verbose이고, 배틀 중 **F8**은 최근 키음 16건과 오디오 상태를 덤프합니다. 오탐 제외: 샌드백(`noteData.type == 8`, 게임이 `MultHitEnemyController`에서 소리를 냄), 빈 공격음(`char_common_empty_*`이 홀드 시작음에 묻히는 짝), 같은 프레임 같은 키음, `AudioSource.PlayOneShot` 훅이 한 번도 안 불린 실행의 '미도달'. 2026-11-21 20분 실기: 실제 재생 실패 0건, 귀에 들리는 후보는 동시치기에서 서로 다른 히트음(`sfx_mezzo_1`↔`3`)이 같은 프레임에 겹친 6건뿐(게임의 종류별 소스 하나 설계, 바닐라 동일). 사용자 결정으로 키음 누락과 '모드를 빼면 바닐라가 마지막 선택으로 돌아가는' 부작용은 그대로 두고 계측만 유지합니다.
- 메뉴 미리듣기(`HwaMenuBgmController`)는 배틀 BGM처럼 스트리밍(`streamAudio = true`)으로 읽고, 밀려난 클립은 `RetireGraceSeconds`(3초) 뒤에만 `Destroy`합니다(유예 후 따로 한 번 더 쓸어 담음). 즉시 파괴는 FMOD 스트리머 크래시, 풀 디코딩은 메인 스레드 멈춤을 냅니다. `BGM 주입 완료` 줄의 `getContent=…ms`가 메인 스레드가 막힌 시간이니 렉을 의심하면 이 값부터 보십시오.

### 프레임 고정 · 진단 로그 기본 끔 (2026-12-10) · 게임 설정 화면 동기화 (2026-12-12, v0.18.0)
- 게임 설정 화면 동기화(`FrameRateGameSync.cs`, 규칙 `Core/FrameRateSyncRules.cs`): v0.17.62는 실제 값만 덮어써서 게임 '화면조정'에는 60 FPS가 보이는데 실제로는 120으로 도는 식으로 어긋났습니다(사용자 스크린샷). 이제 **시작 때는 cfg가, 실행 중에는 게임 화면이 기준**입니다. ① `MainManager.InitGraphic` Prefix에서 cfg 값을 게임 저장소에 써 넣음: 프레임 = `DataHelper.fps`(= `DataManager["GameConfig"]["Fps"]`, '제한 없음'은 `-1`), 수직동기화 = `Singleton<ConfigManager>.instance`의 `vsync_sets`(문자열 "True"/"False"; 없거나 틀리면 게임은 꺼짐으로 봄). `InitGraphic`이 이 둘을 읽어 `SetFps`를 부르고, 설정 화면(`PnlGraphicSetting.Awake`·`GraphicSettingSelect.OnInit`)도 이 값을 표시합니다. ② `GraphicSettingSelect.OnFpsChange`(화면조정 프레임 선택: `SetFps` → `DataHelper.fps` 저장 → `DataHelper.Save` 순), `PnlGraphicSetting.OnFpsChanged`(GameConfig Fps 저장 뒤 `SetFps(fps, false)` — 게임 코드가 수직동기화를 끈 채 부름), `PnlGraphicSetting.OnVSyncSettingChanged`(인덱스 0 = 켬, `vsync_sets` 저장 뒤 `SetFps`) Postfix에서 게임 값을 읽어 `ModConfig.SetFrameRateLock`으로 cfg에 저장(바뀐 경우만 `SaveToFile`, Info 1줄)하고 즉시 적용. 게임 화면 프레임 선택지는 `[60, 120, 240, -1]`(`PnlGraphicSetting.m_FpsArray`, ISIL에는 `InitializeArray`만 보여 `global-metadata.dat`에서 정수열 탐색으로 확인; `GraphicSettingSelect.m_Fps`도 같은 크기로 추정). 레지스트리 `GameConfig_h…`의 `Fps`는 화면과 다른 옛 사본(-1)이라 확인에 쓰지 마십시오. 2026-12-12 게임 실행(Verbose 임시)으로 시작 동기화 줄·패치 대상 199개 정상·오류 0건 확인, 설정 화면 표시와 화면에서 바꾼 값의 cfg 저장은 화면으로 확인하지 않았습니다.
- 수직동기화·목표 프레임 고정(`FrameRateLockPatches.cs`, 기본 수직동기화 켬·120fps, 사용자 요청). 게임이 값을 쓰는 곳은 ISIL상 두 군데뿐입니다: `GraphicSettings.SetFps(int fps, bool vsnyc)`(`vSyncCount = vsync ? 1 : 0`, `targetFrameRate = fps`; 부르는 곳 `MainManager.InitGraphic`·`PnlGraphicSetting.OnFpsChanged`/`OnVSyncSettingChanged`·`GraphicSettingSelect.OnFpsChange`)와 `FrameRateLimiter.Start`(목표가 0 이하이거나 60 초과면 60으로). 둘 다 Postfix로 설정값을 다시 씌우고 씬 로드 때도 확인합니다(같으면 쓰지 않음). Unity는 `vSyncCount > 0`이면 `targetFrameRate`를 무시하므로 수직동기화를 켠 상태의 실제 프레임은 **모니터 주사율**입니다. 게임 그래픽 설정 화면의 표시는 사용자가 고른 값 그대로 남지만 실제 값은 곧바로 되돌아갑니다. 2026-12-10 게임 실행으로 패치 설치(122개 적용, 대상 167개 정상)·오류 0건은 확인했으나 실제 프레임 수치는 화면으로 확인하지 않았습니다. 작업 PC 모니터는 100Hz(3440×1440, `Win32_VideoController`)라 수직동기화 켬 상태의 실제 프레임은 100fps이며, 사용자는 120fps(수직동기화 끔·티어링 가능) 대신 이 상태를 유지하기로 했습니다(2026-12-10). 게임 '화면조정'의 프레임·수직동기화 표시는 저장된 게임 값 그대로이며 모드가 바꾸지 않습니다.
- `[HitchProbe]`(배틀 끊김 요약)·`[KeysoundProbe]`(키음 누락 요약·`F8` 덤프)·Discord 종료 줄은 2026-12-10 사용자 요청으로 Verbose 전용이 됐습니다. `KeysoundProbe`는 이전에 '계측 상시 유지'로 정했던 것을 이번 요청으로 뒤집은 것이며, 두 패치에 `Prepare() => Verbose`를 달아 평소에는 키음마다 도는 훅 비용도 없습니다. 끄기 전 마지막 실측(2026-12-10): 끊김은 배틀 시작 0.0s의 200~270ms 두 번(게임 GC·로딩)과 판 중 50~70ms 1~3번, 모드 작업 동반 0회. 키음 '누락 의심'은 전부 같은 프레임 다른 히트음(게임이 종류별 소스 하나를 `Stop` 후 재생하는 구조)이라 모드가 고칠 것이 없었습니다.

### 메뉴 UI 레이아웃 보정
- 플레이 설정 화면 구역 라벨 잘림(`PnlPlaySetting_OnEnablePnl_LabelFit_Patch`, 2026-12-10 실측): 바닐라 프리팹이 `AreaNormalSetting`/`AreaAdvancedSetting`을 패널(캔버스 1920 폭, 전체 스트레치)보다 왼쪽으로 90 튀어나오게(`offsetMin.x = -90`) 두고, 라벨 `TxtNormal`/`TxtAdvanced`는 구역 왼쪽 끝 기준 7.3~222.3(앵커 (0,1), 피벗 오른쪽, 오른쪽 정렬, best fit 36~42)에 그립니다. 16:9에서는 라벨 앞 83이 화면 밖이라 짧은 영어 "General"은 보여도 한글 "일반 설정"/"고급 설정"은 첫 글자가 잘립니다. 모드 버그가 아니라 바닐라 레이아웃 문제입니다. 보정은 `OnEnablePnl` Postfix에서 라벨 왼쪽을 화면 안(90+10)으로, 오른쪽을 첫 설정 줄 배경(`SettingElements/첫 자식/ImgBg`) 왼쪽 − 14까지 넓히고 best fit 최소를 24로 낮춥니다. 좌표는 구역 로컬이라 패널 등장 애니메이션과 무관하고, 원래 값을 라벨 포인터별로 저장해 매번 원래 값에서 다시 계산합니다. 구조가 다르면(앵커·스트레치 가정이 깨지면) 아무것도 바꾸지 않습니다. 실측·실기는 UnityInfoBridge(`H:\source\repos\UnityInfoMCP`의 MelonLoader IL2CPP 빌드를 `Mods`에 임시 설치, 포트 16001)로 했고 확인 후 뺐습니다.

### 세이브 보호 · 버전 체크 · 패치 격리 · 로깅
- 세이브의 '마지막 선택'(`Account.SelectedAlbumTagIndex`/`SelectedAlbumUid`/`SelectedMusicUidFromInfoList`)이 커스텀 태그(1999)·앨범(`1999-0`)·곡(`1999-x`)을 가리키면 `DataManager.Save` Prefix에서 바닐라 값(이번 실행의 마지막 바닐라 선택, 없으면 태그 0 / `music_package_0` / `0-0`)으로 셋을 함께 바꿔 저장하고 Postfix에서 되돌립니다(`SaveSelectionGuard`, 규칙 `SaveSelectionRules`). 모드를 빼면 바닐라가 `MusicTagManager.InitDatas → RefreshStageDisplayMusics(1999)`에서 NRE를 내고 곡 선택 화면이 멈췄기 때문입니다(2026-11-20, 바닐라 `Player.log`). 레지스트리 `HKCU\Software\PeroPeroGames\MuseDash`의 `Account_h…`(JSON)는 정상 종료 뒤에도 갱신되지 않는 옛 사본이었고 실제 저장 위치는 확인하지 못했습니다. 게임이 읽는 값은 Verbose 로그 `[SaveSelectionGuard] 저장 직전 선택:`으로 보십시오(2026-11-20 실기: 한 번 정리 저장 뒤 다음 실행부터 `0 / music_package_0 / 0-0`으로 로드, 바닐라 `Player.log`에 NRE 0건). 바닐라 6.7.0은 시작 시 서버가 '업데이트 요청' 창을 띄우며 Enter(업데이트)는 게임을 끕니다. 대가로 모드를 켠 채 재시작하면 마지막 커스텀 곡이 아니라 마지막 바닐라 선택에서 시작합니다.
- 게임 버전 경고(`GameVersionCheck`): `PatchInstaller`/`PatchHealthCheck`는 메서드가 사라진 업데이트만 잡고, 메서드는 그대로인데 동작이 바뀐 업데이트(6.7.0 `BGM_OneShot`)는 못 잡습니다. 그래서 시작 시 `Application.version`을 검증 버전(`VerifiedGameVersion` = 6.7.0)과 숫자로 비교해 다르면 경고 한 줄만 남기고 기능은 끄지 않습니다. 같은 버전 번호로 바이너리만 바뀐 핫픽스는 `GameAssembly.dll` 바이트 크기(`VerifiedGameAssemblySize` = 67470336)로 잡습니다(크기만 비교하는 값싼 지문, 다르면 확실히 다른 빌드). MelonLoader 버전도 `VerifiedLoaderVersion`(= 0.7.3, `MelonLoader.dll` 어셈블리 버전으로 읽음)과 비교해 다르면 경고합니다(로더 교체는 게임 버전·바이너리 크기를 바꾸지 않지만 Il2Cpp 래퍼를 다시 만듭니다). 새 버전 실기 검증 후 상수들과 [AGENTS.md](../../AGENTS.md) 인수인계 요약 1항을 함께 올립니다([CHECKLIST.md](../guides/CHECKLIST.md) 5절).
- Harmony Prefix/Postfix 본문은 `try`로 감쌉니다. 패치에서 던진 예외는 게임 원본의 호출자로 올라가 배틀 종료·UI 갱신 같은 게임 흐름을 끊습니다. 자주 불리는 조회 패치는 첫 1회만 기록하고 원본으로 넘깁니다.
- 패치 설치 및 초기화 격리(`PatchInstaller`·`FeatureGuard`): `[assembly: HarmonyDontPatchAll]`로 MelonLoader 자동 패치를 끄고 `PatchInstaller.ApplyAll`이 패치 메서드를 사전 JIT(`PrepareMethod`)·대상 해석 후 적용합니다. 다중 메서드 정적 패치 클래스에서 일부 메서드만 JIT 실패하거나 대상이 사라져도 살아남은 메서드 패치만 부분 적용(`ApplySurvivingMethodPatches`)합니다. `MainMod.OnInitializeMelon`의 후속 초기화(`PatchHealthCheck` 포함)와 `OnUpdate`/`OnSceneWasLoaded`는 모두 `FeatureGuard`로 격리됩니다.
- 로그 레벨 기준: 곡·작업당 요약 한 줄만 Info, 항목마다 한 줄인 열거와 휠·저장·씬 전환마다 반복되는 줄은 Verbose입니다(`ModLogger.Verbose` 주석). 시작 로그는 곡마다 `채보 등록:` 한 줄입니다.
- 고빈도 훅의 예외 기록(2026-12-09, 37~50차): 타격·프레임·노트마다 불리는 훅은 본문 `try`로 예외를 삼키므로 `FeatureGuard` 스로틀링이 닿지 않습니다. 그래서 `catch`는 `ModLogger.ErrorOnce(key, message, ex)`(경고면 `WarningOnce`)로 자리(key)마다 첫 1회만 스택 전체를 남기고 이후는 Verbose 한 줄로 낮춥니다. 키는 `클래스.메서드` 형식이며 게임을 다시 켜면 다시 셉니다.
- 로그 레벨은 게임 실행 중 `MelonPreferences.cfg`의 `LogLevel`/`VerboseLog`를 바꾸면 즉시 반영됩니다(`ModConfig.SubscribeLogLevelChanges`, 37차). 단, `Prepare()`에서 Verbose 여부를 보고 설치를 정하는 진단 훅(`Diagnostics/`)은 시작 때만 판단하므로 재시작해야 붙습니다.

---

## 2. 핵심 훅 목록

- `DBStageInfo.SetRuntimeMusicData`: BMS → `MusicData` 주입 (`DBStageInfoExperimentChart*.cs`)
- `StageBattleComponent.GetMusicDataFromStageInfo`: 숙주에 없는 난이도의 차트 에셋 대체 (`StageBattleComponentPatch.cs`)
- `StageBattleComponent.IsIgnoreCurrentNoteChecking` / `GameMusicScene.IsIgnoreCurrentNoteChecking`: 씬 스왑 노트 무변형 보호
- `SpineActionController.PlayByKey`: 고스트 알파 고정 + 스폰 지연 위치 보정
- `SpineActionController.Init` Postfix / `TouhouLogic.ReplaceBadApple` Postfix: 캐릭터·노트 스킨 주입 (`SkinInjectPatches.cs` → `NoteSkinInjector`; 노트는 `OnControllerStart`에서 다시 주입하지 않음)
- `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex` / `MusicInfo.GetLocal`: 커스텀 곡 제목 현지화
- `TaskStageTarget.GetAccuracy*`: 커스텀 곡 정확도 계산
- `GameTouchPlay.TouchResult` / `StageBattleComponent.InitTimeNodeOrder`: 강제 퍼펙트
- `PnlReadyToggle.PlayReadyGo`·`OnStageStart` Postfix: 배틀 커스텀 BGM/BGA 주입 시작 (`BattleStartSyncPatch.cs`)
- `StageBattleComponent.FixedOffset`·`FixedMusicOffset` Postfix: BGM 재생 시작·안전망 주입 (`BattleStartSyncPatch.cs`)
- `DataManager.Save` Prefix/Postfix: 가상 곡 세이브 오염 클렌징·`IsUnlockAllMaster` 복원/재적용 (`DataManagerSavePatch.cs`)
- `SteamApps.BIsDlcInstalled` / `SteamApps.GetEarliestPurchaseUnixTime` / `SteamManager.DLCVerify` Prefix/Postfix: 오프라인 샌드박스 토글 (`OfflineCustomSandbox.cs`, 구매 시각은 `1600000000u`)

---

## 3. 막다른 길 (Dead Ends / Failed Attempts)

- 메뉴 기록을 `selectedDifficulty`로 읽은 것: 지난 배틀의 값이 남아, 탭을 바꿔도 다른 난이도 기록이 보였습니다. 곡마다 난이도 하나만 쓸 때는 드러나지 않았습니다.
- 숙주 `0-4`·`0-0`으로 Master 시작: `difficulty3`이 `"0"`이라 차트 에셋이 없어 `GetMusicDataFromStageInfo`에서 NRE가 나고 보라색 화면에서 멈췄습니다. 재시작 후 첫 시작의 "인터넷 연결 없음" 안내창과 헷갈리기 쉬우니 화면을 먼저 보십시오.
- 현지화 행 번호를 `musicIndex`로 본 것: 값이 우연히 같았을 뿐, 실제는 `listIndex`입니다.
- 하단 제목을 `LongSongNameController.Refresh`에서 바꾸는 것: 화면은 맞지만 원인보다 늦은 자리라 버렸습니다.
- 제목 조회를 세션의 선택 곡(`SelectedMusicUid`)으로 판정한 것: 곡을 넘기는 순간엔 이전 곡이라 원본 제목이 나왔습니다.
- PERFECT 과다를 `ForcePerfect`의 `isPerfectNode` 탓으로 본 것: 강제퍼펙트를 끈 오토플레이에서도 재현되어 무관했습니다.
- 강제 퍼펙트에서 모든 판정 칸에 `isPerfectNode = true`를 켠 것: 홀드가 꼬리 판정 창의 첫 칸에서 완료되어 일찍 끝났습니다. 줄을 빼고 2026-10-25 실기 확인했습니다.
- 노트 속도를 dt만 바꿔 내려는 것: 애니메이션은 uid `yy`가 정하므로 렌더가 깨집니다([NOTE_SPEED_DT.md](../experiments/NOTE_SPEED_DT.md)).
- 속도 2·3 프리팹 끝자리를 `_1`로 두는 것: 게임에 그 이름의 프리팹이 없어 노트가 안 보입니다.
- `HwaSyncManager`에서 `sldProgress.value`를 기준으로 스트리밍 Ogg `bgmSource.time`을 역으로 시크한 것: 호스트 곡 길이로 도는 진행바 때문에 0.5초마다 오디오 디코더 재탐색 히치와 노트 밀림을 유발했습니다.
- 패널 두 개의 씬 스캔을 `lastScanFrame` 하나로 따로따로 제한한 것(`IsStageSelectionContextActive`): 앞 스캔이 값을 올린 직후라 뒤 스캔 조건이 늘 거짓이 되어 `PnlPreparation`을 찾지 않았습니다. 제한 판정은 한 번만 합니다.
- 5번 씬 발사체가 판정보다 늦게 보이는 것을 커스텀 노트 스킨(0508) 탓으로 본 것: 스킨은 원본과 애니메이션·키프레임이 같았고, 원인은 5번 씬 발사체2·3만 비행 애니메이션이 8프레임 긴데 dt를 다른 씬 값 0.8로 쓴 것이었습니다. 스킨 타이밍을 의심하면 먼저 게임 번들의 원본 `.skel`과 프리팹 `actionData`를 비교하십시오.
- 커스텀 스킨 아틀라스를 셰이더 이름(`Spine/Skeleton`)으로만 만든 것: 동시치기 분신이 전용 셰이더(반투명 하늘색)를 잃고 본체처럼 불투명하게 나왔습니다(2026-11-20 사용자 스크린샷). 원인은 번들의 `char_*_ghost_Material`을 UnityPy로 읽어 확인했습니다(분신 SkeletonData → 분신 Atlas → 별도 셰이더 머티리얼, 텍스처는 본체와 같음).
- 노트 스킨을 원본 배율(0.005) 그대로 읽은 것: 노트가 반 크기로 나왔습니다. 스킨 JSON 뼈대 위치가 원본의 정확히 ½이었고, 캐릭터 주입기의 0.01 고정이 같은 현상을 가려 왔습니다.
- 런타임 아틀라스의 `Texture2D.name`을 로그용 라벨(`note:0411_road`)로 준 것: `SpineAtlasAsset.CreateRuntimeInstance`가 페이지 줄 이름으로 텍스처를 찾아 `Could not find matching atlas page`로 실패했습니다. 아틀라스 첫 페이지 줄에서 이름을 얻습니다.
- 홀드 머리·꼬리를 동시치기 짝(`isDouble`)에 넣은 것: 짝마다 `BaseEnemyObjectController.OnControllerAttacked` NRE가 났습니다. 홀드 꼬리 어긋남의 원인은 짝이 아니라 막대 길이 기준과 `_dt`의 차이였습니다([HOLD_BAR_LENGTH_DT.md](../experiments/HOLD_BAR_LENGTH_DT.md)).
- 곡 선택 휠 렉을 로그 출력 탓으로 본 것: 로그를 줄여도 남았고, 계측하니 미리듣기 ogg 풀 디코딩(`DownloadHandlerAudioClip.GetContent`)이 316~450ms 메인 스레드를 막고 있었습니다. 휠을 돌리는 동안은 0.4초 디바운스로 로드가 미뤄져 "멈칫할 때만" 렉이 났습니다.
- 메뉴 미리듣기 `handler.compressed = true`: 이 게임 빌드에서 `getContent` 시간이 그대로였습니다(효과 없음). `AudioClip.loadType`은 스트리밍 클립도 `DecompressOnLoad`로 보고하므로 판단 근거로 쓰지 마십시오.
- 커스텀 BGM 어긋남 원인을 BGA 영상 자체 소리(`VideoAudioOutputMode.Direct`)로 본 것: `video.mp4`를 폴더에서 빼도 재현되어 무관했습니다.
- 진행바를 `bgm.time / max(음원, 채보)`로 그리고 `End` Postfix에서 100%로 채운 것(2026-11-20): `End`는 실제로는 승리 배너 3초 뒤였고, 배너 때 불린 `StopMedia`가 기준 길이를 지워 분모가 채보 길이로 바뀌며 바가 툭 찼습니다. `bgm.time`도 오프셋 주입만큼(약 0.5초) 게임 시계보다 늦었습니다. 사용자가 "진짜 자연스럽게"를 요구해 게임 공식(게임 시계 ÷ 음원 길이)으로 바꿨습니다.
- BGA 영상을 레디·고 때 바로 `Play()`하고 0.35초 넘을 때만 시크한 것(v0.15.1까지): 영상이 음악보다 수 초 먼저 흐르고, 0.35초 안의 오차가 그대로 남았습니다. mp4에 곡 오디오가 들어 있어(`Direct`) 같은 곡이 반 박자쯤 늦게 한 번 더 들렸습니다(사용자 "BGA 있는 곡만 반박자 늦는 감"). 영상 오디오를 `None`으로 끄는 것은 이때 사용자가 거부했으나, 2026-12-12 사용자가 겹침을 지적해 기본 끔 + `시네마소리` 스위치로 바뀌었습니다.
- BGA 쿼드를 `sortingLayerName = "Background"`로 뒤로 보내려 한 것: 이 게임에 그 이름의 정렬 레이어가 없어 `Default`로 들어갔고, 순서 -17이 펫(-20)·캐릭터 그림자(-21)를 덮었습니다. 정렬 레이어 이름을 쓸 때는 실제 존재하는지 런타임에서 확인하십시오(실재: `Default`, 하늘용 `Bg` 등).
- `FixedMusicOffset` Prefix/Postfix만 후킹한 것: 게임이 `FixedOffset` 안에 인라인해 즉시 시작 경로에서는 호출되지 않았습니다. 로그에 훅 줄이 안 찍힌 것이 단서였습니다.
- 일반 노트의 uid별 도착 시각 차이(2026-11-17, `feature/hold-dt-frames`에 `NoteArrivalProbe`와 함께 보관, 폐기): 같은 `in_nor_38`·같은 dt인데 `0411`·`0413`이 `0405`·`0410`·`0412`·`0414`보다 날아오는 도중 20~35ms 늦고 업/다운은 15~35ms 늦습니다(게임 원본 애니메이션 데이터의 차이로 보이고 dt로는 못 고침). 시도와 결과:
  - dt 권장표를 바꾼 것(1.47/1.26/1.18, 1.10, 1.277): 차이가 uid마다 달라 한 값으로 맞지 않았습니다.
  - `PlayByKey("in")` 뒤에 `currentAnimationTime`을 앞당긴 것: 위치가 전혀 안 변했습니다(게임이 스폰 직후 `EnemySkAnimInit → FixSpineAnim`에서 `현재 - showTick`으로 다시 씀). `Animator`는 대부분의 노트에 없습니다.
  - `MoveNote`에서 `showTick`을 앞당긴 것: 그 uid 노트가 아예 안 보였습니다(비행 시작 로그 없음).
  - 판정선 통과는 `in`이 아니라 히트 애니메이션 `out_p`(`note_out_p`, 판정 시 재생) 안에서 일어납니다. `out_p` 시작 시 `currentAnimationTime`을 앞당기면 판정선 도착 오차는 0이 되지만(측정), 눈으로 맞게 보이는지 확정하지 못해 버렸습니다.
  - 측정 기준(그려진 메시 중심이 x=-3.86을 지나는 시각)은 스켈레톤마다 그림 중심이 달라 눈과 안 맞을 수 있습니다. 노트 몸체(transform)는 움직이지 않습니다.
- 끊김(히치)으로 늦게 스폰된 노트가 가끔 일찍(-90~-125ms)/늦게(+317ms) 도착하는 것: 모드의 지연 보정을 끄면 늦게, `currentAnimationTime = lag`로 켜면 스파인 `Update`가 같은 프레임에 `Time.deltaTime`을 더해 이중으로 앞당겨졌습니다. `lag - deltaTime`으로 고쳐도 `0416` 업에서 -89ms가 남아 게임 자체가 이중 보정하는 것으로 보이고, 플레이당 한 번 나올까 말까 해 더 파지 않았습니다.
- 수면 린 시작 시 강제 오토를 `StageBattleComponent.instance.timeFromMusicStart <= 0`으로 판별한 것(v0.17.24~v0.17.25): `timeFromMusicStart`는 판 단위 값이 아니라 `GameGlobal.stopwatch` 경과값이고, 이 스톱워치는 `PnlBattle.GameStart`에서야 리셋됩니다. `GameSceneMainController.Start`는 `InitGame()` → `SkillManager.Apply()` → `SleepSkill.Apply()` → `SetAutoPlay(true)`를 먼저 하고 `GameStart`는 한참 뒤라, 세션 첫 판 이후(재시작·다음 곡)에는 직전 판 시간이 남아 판별이 늘 실패했습니다. 지금은 `SkillManager_Apply_Patch`가 표시한 같은 프레임의 실행 범위로 판별합니다(`AutoPlayRules`). `StageBattleComponent`는 MonoBehaviour가 아닌 `Singleton<>`이라 판이 바뀌어도 인스턴스가 남는다는 점도 기억하십시오.
- 수면 린 zzz를 `AttackEffectManager.sleepSkillEffect`(`fx_sleep_skill` → `ParSleep`)로 본 것: 이름은 딱 맞았지만 화면의 zzz가 아니었고 해제 시점·생성 직후 모두 대상을 찾지 못했습니다(로그 0줄). 화면의 zzz는 캐릭터 프리팹 `sleepy_girl_battle`의 자식 `ParSleepySkill` → `ParSleep`이고, 캐릭터는 오토 해제보다 약 2초 뒤 `SpineActionController.Init`에서 생성됩니다. 이펙트를 고를 때는 이름만 보지 말고 캐릭터 프리팹 계층(UnityPy 덤프)부터 확인하십시오.
- 결과 화면 곡 제목 누락을 수면 린 `isAutoSleepy`(→ `UI/OnShowVictory` 생략) 탓으로 본 것: 그 이벤트는 풀콤보/AP 배너만 켭니다. 제목은 `SetSelectedMusicNameTxt` → `LongSongNameController`가 그리며, 진짜 원인은 게임 원본 `Djmax` 결과 레이아웃의 `MaskPos`가 비활성으로 저장된 에셋 버그였습니다(긴 제목만 숨음, `VictoryLongTitleFixPatch`로 보정). UI가 안 보이면 정적 추론보다 실제 활성 체인(`ResultTitleProbe`)과 번들 원본(UnityPy) 비교를 먼저 하십시오.

## 인게임 인간 ↔ 고양이 캐릭터 즉시 전환 실험 기록 (2027-01-01)

> 프로토타입(`CatSwapController.cs`, `P` 모드 ON/OFF · `O` 인간 ↔ 고양이 전환)으로 실게임 검증 완료 후 코드·임시 브랜치(`feat/cat-swap-prototype`)는 제거하고, 추후 BMS 채보 기믹 노트 연동을 위한 실측 결과만 문서로 남김.

- **공식 고양이 에셋 목록 (`catalog.json` 실측, 14종):**
  - 린(5): `bunny_girl_battle`, `rampage_girl_battle`, `rock_girl_battle`, `santa_girl_battle`, `sleepy_girl_battle`
  - 브로(4): `joker_girl_battle`, `pilot_girl_battle`, `robot_girl_battle`, `zombie_girl_battle`
  - 마리야(5): `black_girl_battle`, `evil_girl_battle`, `magic_girl_battle`, `maid_girl_battle`, `violin_girl_battle`
  - 위 베이스 이름에 `_cat` / `_cat_ghost`를 붙인 **Addressables 단축 키**(예: `violin_girl_battle_cat`)로 로드해야 함.
  - **막다른 길:** `Assets/Static Resources/Data/Characters/.../violin_girl_battle_cat.prefab` 전체 경로(`m_InternalIds`)를 `Addressables.LoadAssetAsync<GameObject>`에 넘기면 예외 없이 `null`을 반환함(`m_KeyDataString`에는 단축 키만 등록됨).
- **실게임 측정 결과 (`violin_girl_battle` 커스텀 스킨 ↔ 공식 `violin_girl_battle_cat`):**
  - 사전 로드 1회(`P` ON): **71.6ms**
  - 즉시 전환(`O`): **1.36ms ~ 2.42ms** (프레임 드랍 없음, AP 100% 완주 확인)
  - 로그 실측:
    - `human=(gac=(idx=-1), anim=(en=True,spd=1.0,ctrl=True), sac=(key=char_jump,anim=run,pause=False,actLen=27,ska=ts=1.0))`
    - `cat=(gac=(null), anim=(en=True,spd=1.0,ctrl=True), sac=(key=in,anim=in,pause=False,actLen=27,ska=ts=1.0))`
    - 전환 직후 `getSacByIdx(-1)Match=True`, `anim=jump`, `pause=False`
- **필수 초기화·전환 절차 (초기 "캐릭터 고정" 버그 원인 & 해결):**
  - 처음에는 고양이 프리팹에 `GirlActionController.Init(sceneIdx)`만 호출해 전환 직후 캐릭터가 고정됨.
  - 실제로는 고양이 프리팹에 `GirlActionController`가 붙어 있지 않음(`gac=(null)`).
  - 사전 로드 시 **`catSac.Init(girlIdx, sceneIdx)`(`girlIdx = -1`) → `catSac.OnControllerStart()` → `catSac.Resume()`** 순서로 초기화해야 `SpineActionController.GetSacByIdx(-1)`이 고양이의 `SpineActionController`를 정상 반환함.
  - 전환 시: `localPosition`/`localRotation`/`localScale` 복사 → `SetActive` 스왑 → `GlobalManagers.girlManager`의 `girl`/`girlGhost`/`m_CurGirlActionController`/`m_CurAnimator`/`m_Sac` 및 `GirlActionController._instance_k__BackingField` 교체 → `m_ProtectLevel = 0`, `m_IsPause = false`, `Animator.enabled = true`/`speed = 1f`, `SkeletonAnimation.timeScale = 1f` → 직전 `curActionKey`(또는 `currentAnimationName`) 재개 후 `ForceUpdateSkAnim(false)` 호출.
- **추후 BMS 채보 기믹 노트 연동 시 참고:**
  - 전환 자체는 ~2ms로 즉시 가능하므로, **사전 로드(71.6ms)만 배틀 시작 시점에 1회** 미리 끝내두고 노트 트리거에서 폼 전환 메서드만 호출하면 됨.
  - 전용 `_cat` 프리팹이 없는 캐릭터(미쿠·위셔델 등)로 플레이할 때는 기본 고양이(`black_girl_battle_cat` 등)로 폴백 처리 가능.
