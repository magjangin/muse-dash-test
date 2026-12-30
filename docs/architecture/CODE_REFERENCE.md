[한국어](CODE_REFERENCE.md) · [English](../../docs-en/architecture/CODE_REFERENCE.md) · [日本語](../../docs-ja/architecture/CODE_REFERENCE.md) · [简体中文](../../docs-zh-CN/architecture/CODE_REFERENCE.md)

# 코드 파일별 레퍼런스

이 문서는 `muse dash test` 프로젝트의 C# 파일별 역할, 주요 클래스·메서드, 상호 작용 흐름을 정리한 코드 레퍼런스입니다.

---

## 1. 프로젝트 전체 아키텍처 흐름

모드는 MelonLoader가 게임 로드 시점에 `MainMod` 인스턴스를 메모리에 등록하며 시작됩니다. 이후 하모니(Harmony) 패치를 통해 게임 핵심 컴포넌트의 런타임 수명 주기에 개입하여 데이터를 조작 및 보완합니다.

```mermaid
graph TD
    MelonLoader[MelonLoader 시작] --> MainMod[MainMod.OnInitializeMelon]
    MainMod --> HookStage[DBStageInfo.SetRuntimeMusicData 후킹]
    HookStage --> NoteExp[차트/노트/보스 커스텀 주입]
    
    MainMod --> HookUI[UI 및 스테이지 감지]
    HookUI --> CustomTag[CustomTagRegistry 가상 앨범 주입]
    HookUI --> HpTextMod[HywStageManager 체력바 텍스트 스타일러]
    HookUI --> MobileUI[PnlInputMobilePatch 모바일 입력 설정창 복원]
    
    MainMod --> HookBattle[인게임 배틀 제어]
    HookBattle --> AutoPlay[AutoPlayPatch 오토플레이 모니터링]
    HookBattle --> FeverCtrl[ChangeFeverValuePatch 피버 선택적 차단]
    HookBattle --> VideoPlay[HwaBattleMediaController 커스텀 BGM/배경 영상 재생]
    HookBattle --> APMod[AllPerfectJudgePatch 올 퍼펙트 판단 & VictoryBannerPatch 골드 배너 동적 주입]
    HookBattle --> TouchBridge[MouseTouchBridgePatches 마우스/터치 배틀 입력 브릿지]
```

---

## 2. 진입점 & 핵심 코어 파일

### 📂 [MainMod.cs](../../muse%20dash%20test/MainMod.cs)
MelonLoader 모드 진입점 클래스입니다.
* **`OnInitializeMelon()`**: 먼저 `DeviceDetector.Detect()`, `ModConfig.Load()`, `OfflineCustomSandbox.Initialize()`를 실행해 패치 클래스의 `Prepare()`가 하드웨어·설정·오프라인 샌드박스·로그 레벨을 읽을 수 있게 한 뒤, `PatchInstaller.ApplyAll`로 패치를 겁니다(깨진 패치를 걸지 않기 위해 MelonLoader의 자동 `PatchAll`이 아닙니다). 이어서 `FeatureGuard` 격리 아래 `PatchHealthCheck.Run`, `GameVersionCheck`, `HwaResourceManager`(매니페스트·채보 선읽기 및 `hwa` 폴더 감시), 스킨/태그 초기화 등을 수행합니다.
* **`OnUpdate()`**: 매 프레임 `FeatureGuard`로 격리한 작업들을 돌립니다 — `config.txt` 핫리로드 확인(`InputOverlay.LoadConfigIfNeeded`), 배틀 동기화(`HwaSyncManager`), 배틀 스테이지 감지와 체력바 워터마크 재적용(`HywStageManager`, 0.1초 주기), 실험 스테이지 갱신, 히트포인트 설치, 그리고 배틀 중 F8 키음 진단 덤프(`KeysoundProbe.PollMarkKey`). (Discord Presence는 매 프레임이 아니라 이벤트마다 보냅니다.)
* **`OnGUI()`**: 배틀 중 `Repaint` 이벤트에서만 입력 오버레이와 판정바를 그립니다.
* **`OnSceneWasLoaded()`**: 씬 로드 로그를 남기고, `FeatureGuard.RearmAll()`로 자동 비활성화된 기능에 재시도 기회를 주며, 입력 오버레이·판정바·히트포인트·결과 화면 캐시·메뉴 BGM 캐시·Discord 상태 캐시(`DiscordManagerDebugPatches.ResetCache`)·노트 스킨 포인터 캐시와 교체된 옛 스킨 에셋(`NoteSkinInjector.ResetSceneCache`)·`GameMusicScene_Run_Patch.ResetCache`·`HwaSyncManager.OnSceneChanged`·오프셋 UID 캐시를 초기화합니다.

### 📂 [Bms/BmsParser.cs](../../muse%20dash%20test/Bms/BmsParser.cs)
인게임 차트에 쓰이는 BMS(Be-Music Source) 형태의 노트를 해석하고 분석하기 위한 파서 모듈입니다. BMS 데이터 포맷 규격을 디코딩하여 곡 분석 작업을 보조합니다.

### 📂 [Core/TextNormalizer.cs](../../muse%20dash%20test/Core/TextNormalizer.cs) [v0.12.1]
* 외부 BMS 차트 메타데이터(`#TITLE`, `#ARTIST`)나 사용자 작성 `info.txt`에서 인코딩 깨짐이나 오타로 인해 발생하는 영문 축약형의 비정상적 공백 분리(`you'   re`, `don ' t`, `it ’ s`, `I ` m` 등)를 표준 축약형(`you're`, `don't`, `it's`, `I'm`)으로 자동 교정하는 정규화 유틸리티입니다.
* 따옴표(`'`, `’`, `` ` ``, `´`) 미포함 문자열에 대한 Fast-Path 조기 탈출 가드와 대문자 축약형(`DON'T`, `YOU'RE`) 보존 로직이 탑재되어 안전하고 신속하게 텍스트를 정제합니다.

### 📂 [Core/FeatureGuard.cs](../../muse%20dash%20test/Core/FeatureGuard.cs) [NEW]
* 한 기능에서 발생한 예외가 모드 전체나 MelonLoader 라이프사이클을 크래시하지 않도록 돕는 기능 격리(Feature Isolation) 유틸리티입니다.
* **로그 스로틀링(Log Throttling)**: 동일한 에러 발생 시 반복 로깅을 방지하여 디버그 로그 비대화를 제어합니다.
* **서킷 브레이커(Circuit Breaker)**: 특정 기능의 실패가 누적될 경우 자동으로 해당 기능만 비활성화하여 프레임 드랍을 원천 차단하고, 씬 전환 시 재장전(Rearm)하여 재시도할 기회를 부여합니다.

### 📂 [Core/DeviceDetector.cs](../../muse%20dash%20test/Core/DeviceDetector.cs) [v0.10.0]
* 현재 실행 환경이 UMPC(ROG Ally, Steam Deck, Legion Go, AYANEO, GPD 등)인지 여부를 하드웨어 모델명, GPU 장치명, 배터리 유무를 통해 자동 감지하는 모듈입니다.
* `IsUmpc`, `DetectedModel`, `GpuName` 프로퍼티를 제공하여 저전력/핸드헬드 환경에 맞춘 최적화 분기점으로 동작합니다.

### 📂 [Core/ModLogger.cs](../../muse%20dash%20test/Core/ModLogger.cs) [v0.10.0]
* 로그 레벨(`Silent`, `Error`, `Warning`, `Info`, `Verbose`)에 따라 로그 출력을 동적으로 제어하는 통합 로거입니다.
* UMPC 환경에서는 콘솔/디스크 I/O 렉을 원천 방지하기 위해 기본 레벨을 `Error`로 낮추며, `LogAlways()`는 필터링을 우회하여 최초 필수 시작 배너를 보장합니다.
* **모드의 모든 로그는 이 클래스만 거칩니다.** `MelonLogger`를 직접 호출하는 코드는 `ModLogger` 내부뿐입니다.
* v0.10.0에는 `MelonLogger.Msg/Warning/Error`를 Harmony Prefix로 전역 가로채는 `MelonLoggerInterceptor`가 있었으나, MelonLoader 0.7.3의 HarmonyX가 **순수 관리 메서드**를 디투어하는 경로(`ManagedMethodPatcher.DetourTo` → `ILHookExtensions.GetCurrentTarget`)에서 NRE로 터지면서 해당 클래스의 `PatchAll`이 통째로 중단됐습니다. IL2CPP 대상 패치는 Il2CppInterop의 네이티브 경로를 타므로 영향이 없었고, 관리 메서드를 노린 이 패치만 실패해 **음소거가 전혀 걸리지 않았습니다.** 그래서 인터셉터를 제거하고 호출부 판정으로 되돌렸습니다.

### 📂 [Core/TouchInput.cs](../../muse%20dash%20test/Core/TouchInput.cs) [NEW]
* 터치스크린 접점을 판독하는 단일 창구입니다. **새 Input System의 `Touchscreen.current.touches`에서 읽습니다.**
* **레거시 `UnityEngine.Input`을 쓰지 않는 이유**: 게임이 Unity 2019.4이고, 이 버전의 레거시 Input은 Windows 스탠드얼론에서 터치 디지타이저를 읽지 못합니다. ROG Ally 실측에서 `touchSupported=True`인데 `touchCount=0`으로 확인되었습니다. **저 `True`에 속으면 안 됩니다.** 레거시 경로는 타 환경용 폴백으로만 남아 있습니다.
* **접점 식별자는 슬롯 인덱스(0~9)**: Input System의 `touchId`는 단조 증가하여 값이 무한정 커지므로 게임에 넘기기 부적합합니다.
* **마우스 승격 차단 (`ShouldIgnoreMouse`)**: 터치 중 Windows가 첫 손가락을 마우스로도 승격시켜 보내므로, 두 경로를 다 받으면 한 번의 터치가 두 번 판정됩니다. 접점이 있는 동안과 그 직후 0.25초 마우스를 무시합니다. 승격이 터치보다 한두 프레임 늦게 도착하기 때문에 유예가 필요합니다.
* 프레임당 1회만 실제 조회하고 이후에는 캐시를 반환합니다.

### 📂 [Common/ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)
* `nameof`로 컴파일 타임에 검증되는 Harmony 패치 대상(`typeof(...)` + `nameof(...)`)은 각 패치 클래스에 직접 두고, 리플렉션 멤버 조회·읽기/쓰기 공통 로직은 `ModReflection`에 모았습니다. (예전의 `Core/GameBindings.cs` raw 문자열 모음은 사용처가 없어 v0.17.8에서 삭제했습니다.)

---

## 3. 배틀 메커니즘, 결과 판정 & 제어 패치 (`Patches/`)

### 📂 [Battle/Judge/AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs) [NEW]
올 퍼펙트(All Perfect) 여부를 판정하고 결과창의 풀콤보 배너를 교체하는 패치입니다.

> 소스 파일 600줄 규칙([AGENTS.md](../../AGENTS.md))에 따라 세 파일로 나뉘어 있습니다. 캐시와 `TaskStageTarget` 훅은 [AllPerfectJudgePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AllPerfectJudgePatch.cs), 정확도 공식은 [AccuracyCalculator.cs](../../muse%20dash%20test/Patches/Battle/Judge/AccuracyCalculator.cs), 결과 화면 배너 연출과 기록 저장은 [VictoryBannerPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryBannerPatch.cs)에 있습니다.
* **`VictoryDataCache`**: 인게임 상태(`TaskStageTarget`)와 스코어 폰트(`Font`)를 결과 화면(Victory)에서 다시 쓸 수 있도록 보관하는 정적 캐시입니다.
  * **ALL PERFECT 판정은 `VictoryDataCache.IsAllPerfect` 한 곳**입니다(v0.17.3). 승리 배너, 풀콤보 효과음 뮤트(`AllPerfectSound`), 커스텀 기록 저장(`TrySaveCustomRecord`)이 모두 이것을 부르고, 수식은 게임 비의존인 `AccuracyMath.IsAllPerfect`(테스트 대상)에 있습니다.
  * 판정 수는 `ReadJudgeCount`가 리플렉션으로 읽고, 못 읽으면 `AccuracyMath.UnreadableJudgeCount`(-1)를 돌려줍니다. **0으로 물러나면 안 됩니다** — 업데이트로 멤버 이름이 바뀌면 모든 풀콤보가 AP로 오판됩니다. 기록에 쓸 때만 `AccuracyMath.CountForRecord`로 0으로 바꿉니다.
* **`TaskStageTarget_AddScore_Patch` (Prefix)**:
  * 노트 처리로 인해 스코어가 업데이트되는 런타임 이벤트(`TaskStageTarget.AddScore`)를 후킹합니다.
  * 실행 스레드 차단 없이 활성화된 `TaskStageTarget` 객체 참조를 정적 캐시에 자동 등록합니다.
  * 동시에, 배틀 HUD 스코어 컴포넌트(`PnlBattle.instance.currentComps.scoreValue`)로부터 인게임용 메인 시그니처 폰트인 `LuckiestGuy-Regular_150_115`를 dynamic 스캔하여 결과 배너로 넘기기 위해 캐싱 처리합니다.
* **`TaskStageTarget_GetAccuracy_Patch`, `GetTrueAccuracy_Patch` & `GetTrueAccuracyNew_Patch` (Postfix)**:
  * 커스텀 차트 플레이 시, 원본 곡의 고정 분모로 인해 발생하는 정확도 부정합을 해소합니다. 차트 로딩 시점에 일반 노트(단타, 롱노트 머리, 샌드백 등), 톱니바퀴(기어), 하트, 파란 음표를 전수 스캔하여 분모를 캐싱하고, 인게임 판정 누계(`Perfect`, `Great`, `JumpOver`, `EnergyCount`, `MusicCount`)를 공식에 대입하여 실제 정확도를 정밀 산출합니다(음표 수는 점수용 `m_BluePoint`가 아니라 `m_MusicCount`).
  * 정확도 갱신 시 분석 및 로깅을 위해 원본 및 오버라이드 변수 상태를 로그(`[APMod.Debug.Accuracy]`, Verbose 전용)로 기록합니다.
* **`TaskStageTarget_IsFullCombo_Patch` (Postfix)**:
  * 풀콤보 판단 타이밍에 `TaskStageTarget` 인스턴스를 확보하여 유실을 방지합니다.
* **`PnlVictory2dManager_OnShowVictory_Patch` (Postfix)**:
  * 곡 플레이 종료 직후 화면에 풀콤보 텍스트 배너가 활성화되는 순간(`OnShowVictory`)에 개입합니다.
  * 캐싱해 둔 `TaskStageTarget` 객체 참조를 통해 **Great 0, Miss 0, Cool 0, Full Combo, 실제 정확도 100%** 조건이 완벽히 만족되는지(`isAllPerfect`) 판정합니다. (`IsFullCombo()`·`GetTrueAccuracyNew()` 호출은 `NoInlining` 헬퍼로 격리)
  * **올 퍼펙트 달성 시**: 기본 출력되는 `"F-U-L-L C-O-M-B-O"` 알파벳 이미지들을 모두 비활성화하고, 새 `"CustomAPText"` GameObject를 추가해 골드 단색(`RGBA(1, 0.85, 0, 1)`)과 검은 외곽선·그림자가 적용된 **"ALL PERFECT !"** 텍스트를 대신 표시합니다.
* **`EnableAPMod` 스위치**: `AddScore`·`IsFullCombo` 훅과 `OnShowVictory`의 배너 교체는 `ModConfig.EnableAPMod`가 꺼져 있으면 건너뜁니다. 반면 정확도 오버라이드 및 `GetAccuracy`에서의 `ActiveTarget` 캐싱, 그리고 `OnShowVictory` 앞부분의 **스테이지 종료 표시(`HywStageManager.MarkStageEnded`)·커스텀 곡 기록 저장(`CustomRecordStore.SaveResult`)** 은 `EnableAPMod` 게이트보다 먼저 실행되므로 스위치를 꺼도 정상 동작합니다(배틀 BGM/BGA는 승리 배너에서 끊지 않고 바닐라처럼 곡 꼬리를 끝까지 들려준 뒤 `End`/`Exit`/`Release`에서 정지합니다).

### 📂 [Battle/Result/VictoryLongTitleFixPatch.cs](../../muse%20dash%20test/Patches/Battle/Result/VictoryLongTitleFixPatch.cs) [NEW]
* **`PnlVictory_OnVictory_LongTitleFix_Patch`** (`Result/VictoryLongTitleFixPatch.cs`): 결과 화면 `LongSongNameController`의 스크롤 텍스트(`m_SimpleName`) 부모 컨테이너가 꺼져 있으면 켭니다. 게임 원본 `Djmax` 결과 레이아웃의 `MaskPos`가 비활성으로 저장돼 긴 제목(폭 > 484)이 안 보이던 에셋 버그 보정입니다.
* **`ResultTitleProbe`** (`Diagnostics/ResultTitleProbe.cs`, 관찰 전용, Verbose에서만 동작): `PnlVictory.OnVictory` 2.5초 뒤 활성 `SetSelectedMusicNameTxt`의 텍스트·활성 체인·`m_PreWidth`/`m_LongBound`를 한 줄로 기록합니다.

### 📂 [Battle/Judge/AutoPlayPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/AutoPlayPatch.cs)
* **`DBSkill_SetAutoPlay_Patch`**: 스킬 오토플레이 여부를 결정하는 `DBSkill.SetAutoPlay` 메서드를 후킹합니다. `config.txt`의 `오토플레이=true`면 `enable = true`로 강제하고, `false`면 몽유소녀 린(수면 린)이 스테이지 시작 스킬 적용 중(`SkillManager_Apply_Patch`가 표시한 `SkillManager.Apply` 실행 범위, 같은 프레임)에 거는 강제 오토플레이만 해제해 직접 플레이할 수 있게 합니다(곡 진행 중 `000501`·`84-0` 기믹은 유지). 공식 곡 퀴즈/자동타격 기믹 차트(`ChartGimmickOverrideState.IsActive`)에서는 `config.txt` 설정을 우회해 원본 `enable` 값을 그대로 유지합니다. `ModConfig.EnableAutoPlay`가 꺼져 있으면 `Prepare()`에서 훅 자체가 설치되지 않습니다.
* 수면 린 강제 오토를 해제하면 `SleepyZzzTint.OnAutoPlaySuppressed()`로 표시해, 뒤이어 생성되는 캐릭터의 zzz(`ParSleepySkill`)를 빨간색으로 바꿉니다([Battle/Scene/SleepyZzzTintPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/SleepyZzzTintPatch.cs)).
* **`SkillManager_Apply_Patch`**: `SkillManager.Apply`(스테이지 시작 시 캐릭터·엘핀 스킬 적용) Prefix/Postfix로 실행 범위를 `Time.frameCount`로 표시합니다. `timeFromMusicStart`는 `PnlBattle.GameStart`에서야 리셋되는 전역 스톱워치라 시작 판별에 쓸 수 없습니다(막다른 길 참고). 판별 규칙은 `Core/AutoPlayRules.cs`.
* **`BattleHelper_isAutoSleepy_ManualPlay_Patch`**: `BattleHelper.isAutoSleepy` 게터 Postfix. 이번 판에 수면 린 강제 오토를 해제했으면(`SkillManager_Apply_Patch.SuppressedThisBattle`, 판 시작마다 초기화) false를 돌려줍니다. 게임 호출처는 `GameMusic.BattleEnd`(true면 `UI/OnShowVictory` 생략 → 결과 화면 풀콤보/AP 배너 없음), `PnlVictory.SetScore`(신기록 표시 숨김), `StageBattleComponent.Exit`(퀘스트 집계 생략) 3곳입니다. 규칙은 `AutoPlayRules.ResolveIsAutoSleepy`.

### 📂 [Battle/Judge/ForcePerfectPatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ForcePerfectPatch.cs)
`config.txt`의 `강제퍼펙트=true`일 때 **친 노트의 판정을** Perfect로 승격시키는 패치입니다(공식 퀴즈/자동타격 기믹 차트에서는 `ChartGimmickOverrideState.IsActive`에 의해 우회되며, 선행 승격된 판정표도 `Load` Postfix에서 즉시 원본 복원됩니다). 오토플레이(입력 대행)와는 무관하며, 노트 입력과 타이밍은 그대로 사람이 칩니다.
* **`StageBattleComponent_InitTimeNodeOrder_ForcePerfect_Patch` (Postfix)**: 스테이지 시작 시 사전 구워진 시간축 판정 테이블(`StageBattleComponent.m_TimeNodeOrders`)을 순회하며 `Great(3)`/`Cool(2)` 구간을 `TimeNodeOrderBackup`에 백업한 뒤 `Prefect(4)`로 미리 승격합니다(배틀 도중 설정을 켰을 때도 즉시 현재 테이블을 승격하고, 배틀 도중 끄면 백업해 둔 원본 값으로 즉시 복원합니다). `isPerfectNode`는 건드리지 않습니다. 게임이 홀드 꼬리에서 이 값을 "홀드 완료" 신호로 써서, 전부 켜면 홀드가 꼬리 판정 창 첫 칸에서 일찍 끝났습니다(2026-10-25).
* **`GameTouchPlay_TouchResult_ForcePerfect_Patch` (Prefix)**: 터치 판정이 산출된 직후인 `GameTouchPlay.TouchResult(int idx, byte resultCode, uint actionType, TimeNodeOrder tno, bool isSkill, bool isElfinSkill)`의 `resultCode`를 `TaskResult.Prefect`로 덮어쓰는 런타임 안전망입니다. 이 값이 판정 표시(`GameTouchPlay.ShowPlayResult`), 캐릭터 액션(`GirlActionController.Attack(actKey, result)`), 집계로 함께 흘러가므로 **인게임 판정 표시와 기록이 어긋나지 않습니다**.
* **승격 대상 제한**: 타격 판정인 `Cool(2)`, `Great(3)`만 `Prefect(4)`로 올립니다. `Miss(1)`(미스)는 원문 정책대로 순정 유지하며, `None(0)`(미판정), `JumpOver(5)`(톱니 회피), `Fever(6)`는 종류가 다른 결과이므로 그대로 두어야 정확도 분모와 톱니/피버 집계가 유지됩니다.
* **안 친 노트(미스)는 손대지 않습니다.** 미스는 화면·체력·기록 모두 순정 그대로입니다.

#### 미스까지 다룰 때를 위한 실측 기록
안 친 노트를 퍼펙트로 만들려는 시도에서 확인된 사실들입니다. 관련 코드는 되돌렸으므로(커밋 `59e92a3`까지) 다시 붙일 때 아래를 출발점으로 삼으면 됩니다.

* **경로 분기**: 친 노트는 전부 `GameTouchPlay.TouchResult`, 안 친 노트는 전부 `BattleEnemyManager.SetPlayResult`로 들어옵니다. 안 친 노트는 집계 진입점(`TaskStageTarget.SetPlayResult`)을 **아예 거치지 않습니다**.
* **결과창의 MISS는 파생값**입니다. 실측에서 `m_MissResult=0`인데도 결과창에 MISS 223이 떴고, 총 노트 412 − Perfect 189 = 223으로 정확히 일치했습니다. 즉 카운터에 잡히지 않은 노트가 전부 MISS로 표시됩니다.
* **미스 처리 순서**(전부 같은 프레임): `TriggerNoteMiss()` → `BattleRoleAttributeComponent.Miss()`(체력 불변, MISS 연출 담당) → `Hurt(-30, isAir)`(실제 체력 감소) → `BattleEnemyManager.SetPlayResult(idx, Miss)`.
* **`Hurt`는 값을 0으로 넘겨도 최소 1 데미지로 클램프**합니다. 막으려면 호출 자체를 건너뛰어야 합니다.
* **미스 전부가 데미지를 주지는 않습니다**: 미스 223회 중 `Hurt`는 107회만 왔습니다(`BattleProperty.missHardTime` 무적 구간으로 추정).
* **검증된 오답 두 가지**: `GameMissPlay.MissCube`는 이 경로가 **아닙니다**(미스 3회 동안 호출 1회·미스 성립 0회). `GameGlobal.MISS_NO_CHECK_TICK`(원본 `-5`)을 `999999`로 밀어도 미스는 동일하게 발생합니다.

### 📂 [Battle/Notes/GhostNoteAlphaHold.cs](../../muse%20dash%20test/Patches/Battle/Notes/GhostNoteAlphaHold.cs)
고스트 노트(UID `zzxxyy`의 `xx=17`, type 4)가 판정선에 가까워질수록 사라지는 것을 막습니다. 스켈레톤·프리팹·UID·type을 전부 건드리지 않아 **고스트 고유 외형이 그대로 유지됩니다.**

켜고 끄는 곳이 둘입니다. **공식곡**은 `config.txt`의 `공식곡에서도 고스트 노트 보이기`(기본 `true`), **커스텀 곡**은 각자의 `hwa info.txt`에 적은 `커스텀 곡 고스트 노트 보이기`(안 적으면 전역 설정을 따름)입니다. `SkeletonData`가 프로세스 내내 공유되므로 **덮기 전 알파를 기억해 뒀다가 꺼진 곡에서는 되돌립니다.**

> [!TIP]
> Spine 애니메이션 타임라인(`in_nor_44`) 알파 키 재작성 구조, 스켈레톤+애니메이션 복합 캐시 키, 타임라인 실측 페이드 데이터 및 실패했던 4가지 막다른 길에 관한 정밀 기술 명세는 **[👻 GHOST_NOTE_ALPHA_HOLD.md](../experiments/GHOST_NOTE_ALPHA_HOLD.md)** 전용 문서를 참고하세요.

### 노트 색 진단 (`NoteColorDiagnosticsPatch`) — 삭제됨
스폰되는 노트의 Spine 슬롯 RGBA와 애니메이션 타임라인을 덤프하던 진단 패치였으나 2026-08-12(`352c07b`)에 제거됐습니다. 실측 결과와 색조 변조 방법은 **[🎨 NOTE_COLOR_TINTING.md](../experiments/NOTE_COLOR_TINTING.md)**에 남아 있습니다. 그 문서의 C# 예시는 저장소에 없는 참고용 코드입니다.

### 📂 [Battle/Judge/ChangeFeverValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Judge/ChangeFeverValuePatch.cs)
피버 메커니즘을 정밀 통제하는 핵심 패치입니다.
* **`AbstractFeverManager_AddFever_Patch`**: 캐릭터 피버 충전(`AbstractFeverManager.AddFever`)을 가로채 설정(`InputOverlay.blockFever`)에 따라 게이지 충전량을 0으로 차단합니다(공식 퀴즈/자동타격 기믹 차트에서는 `ChartGimmickOverrideState.IsActive`에 의해 우회).

### 📂 [Battle/Input/MouseTouchBridgePatches.cs](../../muse%20dash%20test/Patches/Battle/Input/MouseTouchBridgePatches.cs) [NEW]
PC 환경에서 마우스 클릭 및 터치스크린 입력을 가로채어 모바일 터치 조작감으로 실시간 변환 주입하는 핵심 입력 브릿지 패치입니다.
* **`StandloneController` & `InputManager` 3대 입력 메서드 후킹**:
  * `GetButtonDown`: 마우스 클릭 및 터치 시작 시 화면 분할 좌표(좌우/상하, 반전 모드)를 계산하여 `BATTLE_AIR` 또는 `BATTLE_GROUND`에 정규 키 인덱스(`0`, `1`)를 주입합니다.
  * `GetButton`: 마우스 좌클릭/우클릭 홀드 시 점프 체공 상태 및 롱노트 타격을 안정적으로 유지합니다.
  * `GetButtonUp`: 마우스 릴리즈 시 정확한 타이밍에 입력을 해제합니다.
* **상호 배타적 필터링 (Mutual Exclusion)**:
  * PC 기본 키 매핑으로 인해 마우스 클릭 시 `BATTLE_GROUND` 신호가 동시 유입되는 충돌을 감지하여, 공중(Air) 클릭 중에는 지상 신호를 `result.Clear()`로 완전 차단함으로써 점프 후 즉시 낙하하는 버그를 완벽하게 방지합니다. 이 `Clear()`는 `BATTLE_AIR`/`BATTLE_GROUND` 결과를 매번 비우고 마우스·터치만 다시 채우므로, 모바일 터치 조작이 켜진 동안에는 **키보드·패드의 공중/지상 입력이 통째로 꺼집니다**(`BATTLE_FEVER`는 그대로).
* **멀티터치 & 마우스 우클릭 연타 지원**: 마우스 좌클릭(Finger 0)과 우클릭(Finger 1)을 독립된 터치 손가락으로 처리하여 고난도 롱노트 동시치기 및 연타 플레이를 지원합니다.
* **터치스크린 10접점 입력**: 접점 판독은 [`Core/TouchInput.cs`](../../muse%20dash%20test/Core/TouchInput.cs)에 위임합니다. ROG Ally, 스팀덱 등에서 두 손가락으로 공중/지상 동시 입력이 가능합니다. 터치가 활성인 동안에는 승격된 마우스를 무시해 이중 판정을 막습니다.
* **레인 고정 (`_touchSlotIsAir`)**: 공중/지상 판정을 누르는 순간에만 수행하고 접점별로 기억합니다. 매 프레임 현재 좌표로 재계산하면 롱노트를 잡은 채 손가락이 분할선을 넘을 때 노트가 끊기기 때문입니다.

> [!TIP]
> 모바일 터치 설정 복원 및 배틀 입력 파이프라인에 관한 정밀 명세는 **[📱 MOBILE_TOUCH_AND_INPUT_GUIDE.md](../guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)** 문서를 참조하세요.

### 📂 [Battle/Scene/BossPatch.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.cs) & [Battle/Scene/BossPatch.DynamicSwap.cs](../../muse%20dash%20test/Patches/Battle/Scene/BossPatch.DynamicSwap.cs)
* **`Boss_InitBossObject_Patch`**: 커스텀 차트(`ShouldApplyExperimentChart`)에서 BMS 첫 `in` 노트의 보스 이름·씬을 적용하고 후속 `swap:` 보스들을 `PrewarmBmsBosses`로 사전 로드합니다(예전의 정적 `BossRewriteRules` 폴백 배열은 제거됨).
* **`Boss_SceneBossChange_Patch`**: 커스텀 차트 플레이 중(`!IsDynamicBossSwap`) 배경 씬 전환 노트로 인해 현재 보스가 꺼지지 않도록 `SceneBossChange` 호출을 차단(`return false`)해 보스를 유지합니다.
* **`Boss_Play_Patch`**: 인게임 도중 `swap:[보스명]:[씬번호]` 키워드가 삽입된 보스 액션을 만나면 `m_CurBossObject`와 부모 트랜스폼을 활성화한 뒤 실시간 보스 캐릭터 스왑을 연출합니다.

### 📂 [Battle/PnlBattleGameStartPatch.cs](../../muse%20dash%20test/Patches/Battle/PnlBattleGameStartPatch.cs)
`PnlBattle.GameStart` Postfix입니다. 호출 로그를 남기고 Discord Presence를 "플레이 중"으로 갱신합니다. **영상 재생은 이 파일이 아니라 아래 `HwaBattleMediaController`가 합니다.**

### 📂 [Battle/StageBattleComponentPatch.cs](../../muse%20dash%20test/Patches/Battle/StageBattleComponentPatch.cs)
* **`StageBattleComponent.GetMusicDataFromStageInfo` / `Load` / `Pause` / `Resume` / `End` / `Exit` / `Release` / `GameRestart`**: 숙주에 없는 난이도의 차트 에셋 틀 대체(`ResolveHostMap`), 배틀 로드 시 세션·AP·에이징커브·`ChartGimmickOverrideState.EvaluateForBattle()` 초기화 및 강제 퍼펙트 판정표 승격/복원, 일시정지·재개·종료 시 커스텀 BGM/BGA 동기화를 담당합니다.

### 📂 [Battle/Hud/ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs) [v0.12.1]
* **`PnlBattle.MusicProgressInit` 및 진행바 동기화**: 커스텀 곡 플레이 시 호스트 원본 곡 길이가 아닌 실제 커스텀 차트 및 음원 총 길이에 맞춰 인게임 진행바(`sldProgress`)를 정확히 동기화합니다. DOTween 세터 메서드 동적 폴백과 타임라인 보정을 포함합니다. (상세는 9절 참조)

### 📂 [Media/HwaBattleMediaController.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.cs), [Media/HwaBattleMediaController.Lifecycle.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.Lifecycle.cs) & [Media/HwaBattleMediaController.Video.cs](../../muse%20dash%20test/Patches/Media/HwaBattleMediaController.Video.cs) [NEW]
커스텀 BGM(스트리밍 오디오) 및 BGA(비디오)의 준비·재생·은퇴를 관리하는 오디오/비디오 컨트롤러입니다. 레디·고(`PlayReadyGo` 또는 생략 시 `OnStageStart`)에서 메뉴 커스텀 스트리밍 BGM을 즉시 정지·은퇴(`StopCustomMenuBgm`)시킨 뒤 배틀 BGM을 스트리밍 로드하고 카메라 아래 `VideoBackgroundQuad`에 `VideoPlayer`를 `Prepare()`하며, 게임이 음악을 시작하는 `FixedOffset`에서 재생을 시작합니다. 배틀 종료(`End`/`Exit`/`Release`) 시 미디어를 정지하고, 스트리밍 BGM 클립은 FMOD 비동기 리더 충돌을 피하기 위해 3초 유예(`RetireGraceSeconds`) 후 파괴하며 중단된 `UnityWebRequest`도 명시적으로 `Abort()`/`Dispose()`합니다.

### 📂 [Media/HwaMenuBgmController.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.cs) & [Media/HwaMenuBgmController.SourceAndMemory.cs](../../muse%20dash%20test/Patches/Media/HwaMenuBgmController.SourceAndMemory.cs) [NEW]
* 곡 선택 및 플레이 준비 화면에서 가상/커스텀 곡을 선택할 때 배경음악(BGM) 및 데모 음원을 곡 폴더의 OGG 파일로 비동기 스트리밍 핫스왑(Hot-swap) 적용 및 관리하는 오디오 제어기입니다. 어느 OGG를 쓸지는 배틀 BGM과 같은 규칙(`SongAudioFiles`: 설정 txt와 같은 이름 → `bgm`/`battle`/`music`/`song` 키워드 → 이름순 첫 파일)으로 고르며, `.ogg`가 없는 가상 곡으로 옮기면 이전 커스텀 미리듣기를 은퇴시키고 숙주 미리듣기를 허용합니다.
* 빠른 스크롤 스킵, 중단된 `UnityWebRequest` 즉시 `Abort()`/`Dispose()`, 밀려난 스트리밍 클립 3초 유예 해제 장치가 내장되어 있습니다.

### 📂 [Battle/Hud/InputOverlay.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.cs) [NEW]
(부속 파일: [Colors.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Colors.cs), [Config.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Config.cs), [ConfigFile.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.ConfigFile.cs), [Patches.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Patches.cs), [Render.cs](../../muse%20dash%20test/Patches/Battle/Hud/InputOverlay.Render.cs))
인게임 화면 구석에 실시간 키 입력을 렌더링하여 모니터링하는 오버레이 기능입니다. 누락된 항목을 보존하는 자체 복구(Self-healing) 설정 로직을 내장하고 있습니다.

### 📂 [Battle/Hud/JudgmentBar.cs](../../muse%20dash%20test/Patches/Battle/Hud/JudgmentBar.cs) [NEW]
게임 타격 판정 시 발생한 오차 시간을 실시간으로 분석하여 판정바 UI 상에 인디케이터 눈금으로 그려주는 그래픽 시각화 패치입니다. 오차는 `GameTouchPlay.TouchResult` Postfix에서 `JudgmentBarRules.ResolveInputTimeSeconds`를 통해 키 입력 시각 `gTouch.tickTime`을 우선 사용(`!isSkill && !isElfinSkill` 및 `±0.25s` 이내일 때, 아니면 `m_LastMusicTick / 1000`으로 폴백)해 `inputTimeSec − md.tick`으로 계산합니다. 게임 판정 로직과의 대조(시계는 같고, 읽는 시점과 고정 ±50/±130ms 색 기준이 다를 수 있음)는 [JUDGMENT_BAR_TIMING.md](../experiments/JUDGMENT_BAR_TIMING.md)에 있습니다.

---

## 4. 차트 주입 & 세이브 보호 패치 (`Patches/Chart/`, `Patches/Save/`)

### 📂 [Chart/DBStageInfoPatch.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoPatch.cs)
차트 개조의 핵심 패치입니다. 곡의 원본 데이터를 복제한 뒤, 곡 폴더에 BMS가 있으면 BMS에서 만든 `ExperimentNoteSpec`으로, 없으면 코드에 정의한 `ExperimentNotes` 배열로 차트를 다시 빌드하여 덮어씁니다.
* **`ApplyExperimentChart()`**: 메모리 오염이나 리스트 뷰 불일치를 피하기 위해 `DBStageInfo`의 노트 리스트(`musicList`) 참조를 그대로 두고, `Clear()` 뒤 앵커(`[0]`)와 새 노트를 다시 채우는 방식으로 제자리에서 수정(In-place)합니다.

### 📂 [Chart/DBStageInfoExperimentChart.cs](../../muse%20dash%20test/Patches/Chart/DBStageInfoExperimentChart.cs) (partial 분할)
롱노트 마디 연산, 보스 투사체 속도 보정, 특수 씬 전환 인덱스(`IbmsId`) 매핑 등 복잡한 차트 가공 로직을 담당하며, 책임별로 다음 partial 파일들로 분할되어 있습니다.
* `DBStageInfoExperimentChart.Bms.cs` — BMS 노트를 내부 `ExperimentNoteSpec`으로 변환
* `DBStageInfoExperimentChart.DtTable.cs` — 노트 계열별 dt 권장표 대조 및 선택적 자동 보정(`dt를 권장 표로 고치기`)
* `DBStageInfoExperimentChart.Resolve.cs` — UID·프리팹·효과음·노트 타입 해석
* `DBStageInfoExperimentChart.Sorting.cs` — 노트 정렬 및 double 상태 보정
* `DBStageInfoExperimentChart.Schema.cs` — 스펙/상수/헬퍼 모델
* `DBStageInfoExperimentChart.Diagnostics.cs` — 노트 덤프 및 디버그 로그

### 📂 [Save/DataManagerSavePatch.cs](../../muse%20dash%20test/Patches/Save/DataManagerSavePatch.cs) [NEW]
가상 곡/앨범(`1999-` 접두사) 플레이 데이터가 실제 게임 로컬 및 클라우드 세이브 파일에 기록되지 않도록, `DataManager.Save()` 시점에 컬렉션 데이터의 가상 키들을 안전하게 걸러내는 정밀 정화 모듈입니다.

---

## 5. 메뉴 UI & 커스텀 가상 앨범 패치 (`Patches/Menu/`, `Patches/Battle/Hud/`)

### 📂 [Menu/Tags/CustomTagRegistry.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagRegistry.cs)
게임 데이터베이스에 **"실험용 가상 앨범(UID: 1999-0)"**을 런타임에 등록하는 매니저입니다.
* **`RegisterAll()`**: 가상 앨범 태그와 커스텀 곡들의 가상 레코드를 데이터베이스 정렬 맵(`dbMusicTag`)에 등록합니다.
* **`CleanPurchaseProperties()`** (`Support/CustomTagRegistrySupport.cs`): 복제로 만든 가상 객체가 원본의 DLC 구매 정보를 그대로 물려받지 않도록 `needPurchase`·`free`·`pay_ids`·`dlc`를 이름으로 찾아 비웁니다. 없는 멤버는 조용히 건너뜁니다. 게임 6.7.0에서 실제로 걸리는 것은 앨범(`AlbumsInfo`)의 `needPurchase`·`free`·`pay_ids`뿐입니다. 곡(`MusicInfo`/`MusicExInfo`)에는 이 멤버들이 없고, `dlc`는 세 타입 어디에도 없습니다(2026-09-28 덤프 대조). 단, `MemberwiseClone()`이 참조를 공유할 수 있으므로 참조 분리를 확인한 뒤 적용해야 합니다.

### 📂 [Menu/Tags/CustomTagPatches.Album.cs](../../muse%20dash%20test/Patches/Menu/Tags/CustomTagPatches.Album.cs)
* `GetAlbumInfoByMusicInfo` 등을 후킹하여, 가상 곡의 앨범 정보를 요청하면 미리 만들어 둔 커스텀 앨범 메타데이터(`CustomAlbumInfo`)를 반환합니다. 이를 통해 가상 앨범에서도 UI 스크롤이 정상 동작합니다.
* **현지화 DB는 곡을 UID가 아니라 "행 번호"로 물어봅니다.** `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(index)`(곡명·아티스트)와 `DBConfigLocalAlbums.GetLocalTitleByIndex(index)`(팩 이름) 둘 다 인덱스 하나만 받습니다. 그래서 **"누구를 위한 질문인지"가 인자에 없습니다.**
  * 가상 곡은 숙주의 얇은 복제본이거나 다른 앨범 곡과 같은 행 번호(`BaseDataObject.listIndex`, `MusicInfoWrapper.listIndex`)를 가집니다(예전에는 `musicIndex`를 행 번호로 보았으나 곡이 7개로 늘자 `listIndex=23` vs `musicIndex=10`으로 갈라져 ISIL 분석으로 바로잡았습니다). "그 번호로 오는 조회에 커스텀 이름을 답한다"로만 막으면 **다른 곡의 이름 조회까지 가로채** 곡 인덱스 화면의 엉뚱한 곡들이 커스텀 곡명으로 보입니다. 팩 이름 쪽도 마찬가지로 "커스텀 태그를 보는 동안"만 조건으로 두면 화면의 팩 이름이 전부 `실험 앨범`이 됩니다.
  * 그래서 [SelectedSongLocalizationScope](../../muse%20dash%20test/Patches/Menu/Tags/SelectedSongLocalizationScope.cs)로 **"지금 선택된 곡 한 곡을 그리는 중"인 구간에서만** 답합니다. 스코프를 여는 곳은 실측으로 확인된 두 곳입니다 — `PnlStage.ChangeMusic`(선택 곡 정보 패널 갱신 일체를 감쌉니다. 이때 제목 조회가 세션의 `SelectedMusicUid` 갱신보다 먼저 일어나므로 앞서 불리는 `PnlStage.SetAchievementPercent(MusicInfo)`에서 새 곡 UID를 `DrawingUid`로 받아 둡니다)과 `SetSelectedMusicNameTxt.Awake`/`OnEnable`. 스코프는 `Enter`/`Exit` 짝이 깨져도 **프레임이 넘어가면 스스로 닫힙니다**(열린 채 고착되면 버그가 그대로 돌아오기 때문).
  * 스코프 밖에서 들어와 거절된 조회는 호출 지점당 1회 로그를 남깁니다. **그 로그가 보이는데 커스텀 이름이 안 나오는 화면이 생겼다면, 그 화면을 그리는 메서드를 스코프 진입점에 추가하라는 신호입니다.**
  * 남은 한계(허용): 곡을 넘기는 `ChangeMusic` 안에서 목록 셀이 같이 그려지면, 그 프레임 한정으로 같은 행 번호의 곡 하나가 커스텀 이름으로 보일 수 있습니다. `index == 1999`(전역 앨범 인덱스)로 들어오는 팩 이름 조회는 실제 앨범이 그만큼 많지 않으므로 스코프와 무관하게 항상 답합니다.

### 📂 [Menu/Tags/AlbumTagTogglePatch.cs](../../muse%20dash%20test/Patches/Menu/Tags/AlbumTagTogglePatch.cs) [NEW]
태그 버튼 탭 UI 컴포넌트(`AlbumTagToggle`)를 감지하여 커스텀 태그 아이콘 이미지를 동적으로 교체하는 UI 렌더링 오버라이더 패치입니다.
* **`AlbumTagToggle_Init_Patch` (Postfix)**:
  * 인게임의 태그 탭 셀이 초기화되는 `AlbumTagToggle.Init` 시점을 Harmony Postfix로 안정적으로 가로챕니다.
  * 해당 컴포넌트의 `tagInfo` 속성이 우리의 가상 태그 UID(`tag-muse-dash-test`)를 가리키는지 타입 안전(Type-Safe)하게 스캔 및 감지합니다.
  * 감지 완료 시, `게임 폴더/hwa tag image/tag_icon.png`를 읽어 `UnityEngine.ImageConversion.LoadImage`로 `Texture2D`를 만들고 캐싱합니다. 그 파일이 없으면 DLL에 내장된 리소스(`muse_dash_test.Resources.tag_icon.png`)를 그 자리에 먼저 꺼내 놓습니다.
  * 이후 해당 `AlbumTagToggle` 내부의 하위 아이콘 컴포넌트 속성인 `m_IconImg`(RawImage)에 커스텀 텍스처를 직접 오버라이딩하여 교체 적용을 마칩니다.

### 📂 [Battle/Hud/HpMod/HywStageManager.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywStageManager.cs) & [Battle/Hud/HpMod/HywTextStyler.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/HywTextStyler.cs)
배틀 체력바 UI의 강제 개조를 관리하는 클래스들입니다.
* **`CheckForStageAndModify()`**: 체력바 오브젝트(`SldHp` 등)를 찾아 존재하면 배틀 씬으로 진입한 것으로 감지하고 체력바 하위의 `Text` 컴포넌트를 추출합니다. 배틀 화면(`PnlBattle`)이 떴는데 5초 동안 체력바가 한 번도 안 나오면(공식 퀴즈 기믹 곡 레전드 모드) `HealthBarSearchGate`로 그 판의 검색을 멈춥니다. `IsBattleRunning`은 체력바와 무관한 배틀 화면 상태로, 끊김 계측(`BattleHitchProbe`)이 체력바 없는 판도 재도록 씁니다.
* **`ApplyMadeByHywStyle()`**: 찾아낸 체력 텍스트를 "made in 화영왕" 문구로 바꾸고 폰트 크기와 색상을 조정합니다.

### 📂 [Battle/Hud/HpMod/ChangeHealthValuePatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/HpMod/ChangeHealthValuePatch.cs) [NEW]
체력바 수치가 변경될 때 작동하는 원본 C# 이벤트들(`OnGameStart`, `OnHpRateChange`, `OnHpDeduct`, `OnHpAdd`)을 직접 후킹하여 즉시 텍스트와 서식을 강제 갱신하는 체력바 후크 패치입니다. 과도한 로그 스팸 방지를 위한 10초 쿨다운 제한이 구현되어 있습니다.

### 📂 [Menu/Stage/SetSelectedMusicNameTxtPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/SetSelectedMusicNameTxtPatch.cs) [NEW]
곡 선택 UI에서 가상 커스텀 곡을 감지하여 제목과 아티스트 텍스트 UI 컴포넌트(`SetSelectedMusicNameTxt`)의 출력 텍스트를 원본 곡 명이 아닌 가상 커스텀 곡 데이터로 알맞게 대치 적용하는 패치입니다.

### 📂 [Menu/Setting/PnlInputMobilePatch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlInputMobilePatch.cs) [NEW]
PC 스팀 빌드 내부에서 비활성화되어 있던 모바일 전용 터치 조작 설정창(`PnlInputMobile`)을 복원하고 설정 이벤트를 연동하는 패치입니다.
* **`PnlPlaySetting_OnAwake_MobileInput_Patch` (Postfix)**:
  * 게임 옵션창(`PnlPlaySetting`)의 '입력 설정' 버튼 클릭 시, 기본 PC 키설정 패널(`m_PnlInputSettingStandlone`)을 숨기고 모바일 전용 설정 패널(`m_PnlInputSettingMobile`)을 강제 활성화합니다. `ModConfig.EnableMobileTouch`와 `config.txt`의 `모바일터치조작`이 **둘 다** 켜져 있을 때만 그렇게 하고, 아니면 PC 패널을 그대로 둡니다.
* **`PnlInputMobileLifecyclePatches` (Postfix)**:
  * `SetLeftRight`(좌우/상하 모드), `SetTouchReverse`(되돌리기 반전), `SetAutoFever`(수동/자동 피버) 메서드를 후킹하여 플레이어가 UI에서 변경한 모바일 설정값을 실시간으로 감지하고 로깅합니다.

### 📂 [Menu/Setting/PnlPlaySetting_OnEnablePnl_LabelFit_Patch.cs](../../muse%20dash%20test/Patches/Menu/Setting/PnlPlaySetting_OnEnablePnl_LabelFit_Patch.cs) [NEW]
* **`PnlPlaySetting_OnEnablePnl_LabelFit_Patch` (Postfix)**: 플레이 설정 화면 왼쪽 구역 라벨(`TxtNormal`/`TxtAdvanced`)이 16:9에서 화면 밖으로 잘리는 바닐라 레이아웃을 보정합니다. 라벨 왼쪽 끝을 화면 안으로, 오른쪽 끝을 첫 설정 줄 앞까지 넓히고 best fit 최소 크기를 24로 낮춥니다. 설계·실측 값은 [HANDOVER_NOTES.md](HANDOVER_NOTES.md) 1절 "메뉴 UI 레이아웃 보정".

### 📂 [Common/ModReflection.cs](../../muse%20dash%20test/Patches/Common/ModReflection.cs)
IL2CPP에서 직접 접근하기 어려운 필드나 프라이빗 구조체를 리플렉션·캐스팅으로 읽어오는 래퍼 도구입니다. 유니티 메인 스레드에서 런타임 오브젝트를 안전하게 추출합니다.

### 📂 [Menu/Music/PnlMusicDiagnostics.cs](../../muse%20dash%20test/Patches/Menu/Music/PnlMusicDiagnostics.cs) [NEW]
* 리플렉션을 활용해 인메모리 유니티 UI 컴포넌트의 문자열 필드 값을 안전하게 디코딩하고 정밀 덤프해 주는 분석 및 로그 수집 도구입니다. (부속: `PnlMusicDiagnostics.AudioClip.cs`, `PnlMusicDiagnostics.Extraction.cs`)
* **`ApplyPrepMusicInfo`는 이름과 달리 화면에 쓰는 일도 합니다** — 가상 곡이면 준비 패널에 제목을 덮어쓰고, 패널에서 쓸 만한 제목을 못 읽었으면 `PnlStage`에도 덮어씁니다. 이 두 가지는 로그 수준과 무관하게 실행됩니다.
* 그 밖의 추출(`ExtractMusicInfo` — 클립·아티스트·레벨 디자이너, 패널 멤버 전체 리플렉션, 씬 `AudioSource` 검색)은 `LogCompact` 한 줄을 위한 관찰이라 **`LogLevel = "Verbose"`일 때만** 실행됩니다. 꺼져 있으면 제목만 읽고(`ExtractTitle`), 지금 곡이 순정 곡으로 확인되면 그것도 건너뜁니다.

### 📂 [Menu/Stage/PnlStagePatchHelper.Search.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatchHelper.Search.cs) [NEW]
* 입력된 검색어(Query)와 일치하는 `MusicInfo`를 글로벌 DB에서 찾아 유사도가 높은 곡을 반환하는 검색 모듈입니다.

---

## 6. 기타 진단 및 음악 연동 보조 패치

### 📂 [Infrastructure/PatchHealthCheck.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchHealthCheck.cs) [NEW]
* 모드 로드 시점에 게임 버전 업데이트 등으로 인해 깨진 패치 대상(Hook 실패 또는 메서드 구조 변형)이 있는지 유효성 무결성을 자가 진단하여 에러 및 결과를 요약 로깅하는 진단 모듈입니다.

### 📂 [Menu/Music/MusicButtonCellPatch.cs](../../muse%20dash%20test/Patches/Menu/Music/MusicButtonCellPatch.cs)
곡 선택 리스트의 개별 곡 셀(`MusicButtonCell`) 클릭/초기화 수명 주기에 개입하여 곡 선택 상태를 추적하고, 가상 곡의 텍스트·커버 아트를 동적으로 주입하는 패치입니다.
* **`MusicButtonCell_OnButtonClicked_Patch`**:
  * **(Prefix)** 곡 셀 클릭(`OnButtonClicked`) 시점에 해당 셀의 `musicInfo.uid`를 `CustomPlaySession.Current.LastClickedMusicUid`에 기록하고 `RememberMusicSelection(uid)`로 세션 선택 상태를 갱신합니다.
  * **(Postfix)** 클릭 처리 직후 `SelectedMusicUid`와 `LastClickedMusicUid`를 `[Postfix]` 로그로 출력하여 두 UID의 동기화/Stale 여부를 진단합니다.
* **`MusicButtonCell_UiRefresh_Patch` (Postfix)**:
  * `UiRefresh`(`InitMusicCell` 내부에서도 호출됨) 시 가상 곡(`CustomContentIds.IsVirtualSong`)에 한해 캐시된 manifest(`info.txt`)의 제목·아티스트로 셀 내부 `Text` 컴포넌트(`SongTitle`/`Artist` 등)를 덮어씁니다.
  * 곡 폴더의 `cover.png`를 디코딩·캐싱(`CoverImageManager`)하여 셀의 `ImgCover` 스프라이트로 교체하고, 진단을 위해 UID당 1회 현재 커버명을 `[CoverDiag]`로 로깅합니다.
* **[CoverImageManager.cs](../../muse%20dash%20test/Patches/Menu/Music/CoverImageManager.cs)**: 곡 폴더의 `cover.png`를 `Texture2D`/`Sprite`로 디코딩하여 UID별로 최대 64개까지 LRU 캐싱(초과 시 가장 오래 미사용 항목의 네이티브 리소스 파괴)하며, 파일이 없거나 디코딩에 실패한 UID는 `missing` 집합에 기록해 불필요한 재시도 I/O를 차단합니다.

---

## 7. 커스텀 플레이 기록 시스템 및 UI 연동 패치

### 📂 [Core/CustomRecordStore.cs](../../muse%20dash%20test/Core/CustomRecordStore.cs) [NEW]
가상 곡의 난이도별 플레이 기록을 로컬 JSON 파일로 저장하고 로드하는 데이터 관리 클래스입니다.
* **`SaveResult(...)`**: 기록을 `{곡 폴더 이름}_{difficulty}.json` 파일로 직렬화하여 영구 저장합니다.
* **`LoadResult(string uid, int difficulty)`**: 폴더 이름 키 → (구버전) `{uid}_{difficulty}.json` → (더 옛날) `{uid}.json` 순으로 훑어 읽습니다.
* **`ResolveRecordKey(string uid)` [v0.10.2]**: 기록 파일의 키를 **uid가 아니라 곡 폴더 이름으로** 해석합니다. uid(`1999-N`)는 `hwa` 폴더를 이름순 정렬한 **순번**이라(`HwaResourceManager.PreloadHwaManifest`) 곡 폴더를 추가·삭제·개명하면 통째로 밀리고, 그러면 남의 곡 기록이 붙습니다. 폴더를 해석할 수 없거나 결과가 `hwa` 루트 자체이면(테스트 슬롯 3개가 전부 같은 이름이 됨) uid로 돌아갑니다.
* **채보 지문 대조 [v0.10.2]**: 읽어온 기록이 **지금 그 슬롯에 들어 있는 채보**의 것인지 `ChartFingerprint`로 확인하고, 아니면 `null`을 돌려줍니다. 파일은 지우지 않습니다.
* 두 장치는 서로 다른 사고를 막습니다 — **폴더 이름 키**는 순번이 밀려 기록이 다른 곡에 붙는 것을, **채보 지문**은 같은 폴더 안에서 BMS만 갈아끼웠을 때 옛 기록이 남는 것을 막습니다. JSON에는 `chartFingerprint`와 `songFolder`가 함께 기록됩니다.
* **파싱 결과 캐시**: 패널이 갱신될 때마다 같은 파일을 다시 열어 파싱하지 않도록 `FileStampCache`에 **파일 경로별로** 보관합니다(uid별이 아닙니다 — uid는 순번이라 밀립니다). 보관하는 것은 파싱 결과뿐이고 경로 해석과 채보 지문 대조는 매번 다시 합니다. `SaveResult`는 쓴 직후 그 경로를 무효화합니다. `기록 로드 성공` 로그는 **파일을 실제로 읽었을 때만** 나오므로, 같은 곡을 다시 골랐을 때 이 줄이 없는 것은 정상입니다.

### 📂 [Core/FileStampCache.cs](../../muse%20dash%20test/Core/FileStampCache.cs)
파일을 읽어 가공한 결과를 경로별로 보관하고, 파일의 크기·수정시각이 그대로면 다시 읽지 않는 작은 캐시입니다. 폴더 감시나 만료 시간을 쓰지 않으므로 게임 밖에서 파일을 고치거나 지워도 다음 조회에 반영됩니다. 게임에 의존하지 않아 로직 테스트(`FileStampCacheTests`)로 검증됩니다.
* 같은 크기·같은 수정시각으로 다시 쓰인 파일은 속성만으로 구분할 수 없습니다(FAT 계열은 수정시각 해상도가 2초). 파일을 직접 쓰는 쪽은 `Invalidate`를 부르십시오.

### 📂 [Core/ChartFingerprint.cs](../../muse%20dash%20test/Core/ChartFingerprint.cs) [v0.10.2]
BMS 파일 내용의 SHA-256 앞 16자리로 "지금 그 슬롯의 채보"를 식별합니다. BMS가 없는 슬롯은 `none`입니다.
* **왜 필요한가**: 기록 파일 키는 `{uid}_{난이도}`인데 이 uid는 `hwa` 폴더를 이름순 정렬한 **순번**입니다(`HwaResourceManager.PreloadHwaManifest`). 채보 내용도 폴더 이름도 기록과 묶여 있지 않아서, 폴더 안 BMS만 갈아끼우거나 곡 폴더를 추가·삭제해 순번이 밀리면 **예전 채보의 기록이 다른 채보에 그대로 붙습니다.** (2026-08-20 실측: 319노트 채보의 FC/AP 기록이 43노트짜리 새 채보의 최고 기록으로 표시됐습니다.)
* 곡 선택/준비 패널이 기록을 세션당 수십 번 다시 읽으므로(실측 86회), 경로·크기·수정시각으로 캐시합니다.
* 지문 계산에 실패하면(`null`) 판정을 건너뛰고 통과시킵니다. 일시적인 읽기 실패로 멀쩡한 기록을 숨기는 쪽이 더 나쁘기 때문입니다.

### 📂 [Menu/Stage/CustomRecordUiPatchHelper.cs](../../muse%20dash%20test/Patches/Menu/Stage/CustomRecordUiPatchHelper.cs) [NEW]
가상 곡 플레이 데이터(정확도, 점수, 최대 콤보, 풀콤보 등)를 게임 내 각 UI 패널에 바인딩해 주는 전용 도우미입니다.
* **`ApplyCustomRecordToPnlStage`**: 곡 선택 화면의 업적 달성 백분율 레이블을 업데이트하거나, 기록이 없는 경우 영역을 완전히 숨겨 깔끔하게 표시합니다.
* **`ApplyCustomRecordToPnlPreparation`**: 곡 대기 화면의 달성도 수치를 갱신하고, 플레이 이력이 있는 경우에만 **최고 기록 상세 버튼(`btnDownloadReport`)**을 활성화합니다.
* **`ApplyCustomRecordToPnlRecord`**: 팝업 상세 카드 내 최대 콤보, 누적 클리어 횟수(`record.playCount`, 최소 1), 정확도 등을 주입하고, 기록이 없는 항목은 하이픈(`-`) 처리합니다.

### 📂 [Menu/Stage/PnlReportCardPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlReportCardPatch.cs) [NEW]
플레이 최고 기록 리포트 카드(`PnlReportCard`) 로드 시점에 원본 세이브 데이터 조회로 인한 NullReferenceException 크래시를 전격 방지하고 메타데이터를 직접 주입하는 Harmony 패치입니다.
* **`RefreshBestRecord` (Prefix)**:
  - 게임 원본 메서드 실행을 전면 차단(`return false`)하여 강제 종료를 막습니다.
  - 가상 곡 폴더의 `info.txt` 매니페스트·`cover.png` 커버 이미지와 플레이 기록 JSON을 매핑하여 앨범 아트, 제목, 아티스트, 최고 스코어, 콤보, FC 리본을 그립니다.
  - **난이도 별점 및 레벨 연동**: 선택한 난이도 마크(`starObjs`)만 활성화하고 레벨 숫자(`starTxtValues`)를 주입합니다.
  - **등급 이미지 비활성화**: 등급 이미지 `imgS` 오브젝트를 꺼서 불완전한 등급 대신 기록 데이터만 부각합니다.
  - **상세 분석 로그**: 메타데이터 조회나 컴포넌트 유실 시 원인을 파악할 수 있는 상세 경고 로그(`[PnlReportCard.RefreshBestRecord.Debug]`)를 로깅합니다.

### 📂 UI 패치 훅들
* **[PnlStagePatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlStagePatch.cs)**: 곡 선택 리스트 전환 및 난이도 UI 리프레시 시점에 업적 달성률을 즉각적으로 오버라이드합니다.
* **[PnlPreparationPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlPreparationPatch.cs)**: 곡 준비 패널 활성화 시 최고 기록 버튼 연동 상태를 초기화하고 프레임 딜레이 대응을 위해 Delayed 코루틴을 시전합니다.
* **[PnlRecordPatch.cs](../../muse%20dash%20test/Patches/Menu/Stage/PnlRecordPatch.cs)**: 기록 팝업 활성화 시 세부 스태츠(점수, 정확도 등)를 주입합니다.

---

## 8. 패치 설치기 및 헬스체크 (`Patches/Infrastructure/`)

### 📂 [Infrastructure/PatchInstaller.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchInstaller.cs) [v0.12.1]
MelonLoader의 기본 자동 패치(`PatchAll`)를 대체하여 모드의 모든 Harmony 패치를 수동 검증 및 선별 적용하는 클래스입니다.
* **사전 JIT 컴파일 검증 (`TryFindUncompilablePatchMethod`)**: 게임 업데이트로 필드나 메서드가 사라져 런타임 JIT 에러(`MissingMethodException`)를 유발하는 패치를 사전에 감지하고, 해당 패치 클래스만 안전하게 격리(`skipped`)하여 게임 전체 크래시를 방지합니다.
* **다중 패치 부분 적용 (`ApplySurvivingMethodPatches`)**: 한 패치 클래스 내에 여러 타깃 메서드가 있을 때, 일부 메서드가 게임 업데이트로 변경되거나 삭제되더라도 존재하는 정상 대상에만 개별 `Prefix`/`Postfix`/`Transpiler`/`Finalizer`를 적용하여 나머지 기능을 살립니다. 동적 타깃(`TargetMethods`/`TargetMethod`)과 정적 어트리뷰트 타깃을 모두 지원합니다.

### 📂 [Infrastructure/PatchHealthCheck.cs](../../muse%20dash%20test/Patches/Infrastructure/PatchHealthCheck.cs) [v0.12.1]
게임 로드 시점에 모든 패치 대상 클래스 및 메서드의 실제 바인딩 가능 여부를 전수 검사하는 건전성 진단기입니다.
* **`InspectPatchClassTargets`**: 패치 클래스별 정상 해석 타깃 수와 누락된 타깃 목록을 집계합니다.
* **`TryResolveDynamicTargets`**: `TargetMethod` 또는 `TargetMethods`를 사용하는 런타임 동적 타깃 패치도 리플렉션을 통해 안전하게 실제 대상 `MethodBase` 목록을 추출해 유효성을 점검합니다.

---

## 9. 외부 연동 및 진행바 제어

### 📂 [Integration/DiscordPresenceManager.cs](../../muse%20dash%20test/Integration/DiscordPresenceManager.cs) [v0.12.1]
게임 내장 `Il2Cpp.DiscordManager`를 가로채어 현재 선택 곡 및 인게임 플레이 상태를 디스코드 프로필(Rich Presence)에 실시간으로 반영합니다.
* **JIT 경계 격리 (`[MethodImpl(MethodImplOptions.NoInlining)]`)**: 게임 업데이트 시 Discord SDK나 내부 메서드 시그니처가 변경되더라도 상위 `try-catch`에서 예외를 100% 흡수할 수 있도록 호출부를 NoInlining 헬퍼(`TryInvokeSetUpdateActivity`, `IsDiscordManagerInstanceAvailable`, `TryReadSongDetailsFromDb`)로 분리했습니다.
* **이벤트 기반 갱신**: 매 프레임 폴링하지 않고, 곡 선택(`UpdateForSelection`), 배틀 진입(`UpdateForPlaying`), 배틀 종료 시점에만 이벤트를 전송합니다.

### 📂 [Battle/Hud/ProgressBarPatch.cs](../../muse%20dash%20test/Patches/Battle/Hud/ProgressBarPatch.cs) [v0.12.1]
커스텀 곡 플레이 시 호스트 원본 곡 길이가 아닌 실제 커스텀 차트 및 음원 길이에 맞춰 인게임 진행바(Slider)를 정확히 동기화합니다.
* **세터 메서드 동적 폴백 (`PnlBattle_MusicProgressSetter_Patch`)**: `PnlBattle.MusicProgressInit` 내부의 컴파일러 생성 DOTween DOSetter 메서드(`_MusicProgressInit_b__48_1`) 번호가 게임 업데이트로 바뀔 때를 대비하여, 고정 이름 조회 실패 시 `_MusicProgressInit_b__*` 패턴과 `void(float)` 시그니처를 동적으로 탐색하여 바인딩합니다.
* **JIT 격리**: `ReadChartDurationFromStageInfo`, `TryReadStageBattleElapsed`에 `NoInlining`을 적용해 Il2Cpp 바인딩 변경 시 런타임 크래시를 방지합니다.

---

## 10. 리소스 매니저 및 런타임 세션

### 📂 [Media/HwaResourceManager.cs](../../muse%20dash%20test/Patches/Media/HwaResourceManager.cs) [v0.12.0~v0.12.1]
`hwa/` 루트 폴더 내의 곡 디렉터리를 스캔하여 가상 곡 UID(`1999-N`)로 매핑하고, 매니페스트(`info.txt`)와 다중 난이도별 BMS 채보 세트(`BmsChartSet`)를 총괄 관리하는 핵심 매니저입니다.
* **다중 난이도 채보 (`BmsChartSet`)**: `info.txt`의 `난이도N bms: <파일명>` 설정을 파싱하여 각 난이도 슬롯별로 독립된 차트를 로드하고, 지정이 없는 슬롯은 기본 채보로 폴백합니다.
* **BMS 파일 감시자 (`Watcher`)**: 백그라운드 파일 변경을 감지해 핫리로드 대기열에 넣고, 안정화 지연 후 차트를 실시간 재로드합니다.
* **전체 캐시 회수 (`ClearCaches`)**: 매니페스트, BMS 차트, 가상 곡 목록뿐만 아니라 `CoverImageManager`의 텍스처와 `ChartFingerprint` 해시 캐시까지 일괄 정리하여 메모리 누수를 방지합니다.

### 📂 [Core/CustomPlaySession.cs](../../muse%20dash%20test/Core/CustomPlaySession.cs)
현재 선택되거나 플레이 중인 곡의 세션 상태(선택 곡 UID, 실험 차트 적용 여부, 원본 곡 정보, 난이도별 채보 등)를 보관하는 싱글톤 세션 컨테이너입니다.
* `ShouldApplyExperimentChart`: 현재 곡이 커스텀 곡인지 여부를 판단하는 단일 관문 역할을 수행합니다.

### 📂 [Core/ModConfig.cs](../../muse%20dash%20test/Core/ModConfig.cs)
`UserData/MelonPreferences.cfg`와 연동하여 16가지 `Enable*` 기능 토글(`EnableAgingCurve`·`EnableQuizDiagnostics` 포함), `EnableVerboseLog`·`ForceChristmas`, 진단 로그 레벨(`LogLevel`)을 관리합니다.

---

## 11. 문서와 소스 코드의 동기화 상태

이 문서는 모드의 실제 아키텍처와 지속적으로 동기화됩니다.

* 현재 문서는 체력바 UI 모듈(`HywHpTextMod`), 배경 영상/BGM(`HwaBattleMediaController`), 가상 앨범 시스템(`CustomTagRegistry`), 오토플레이/피버 제어, 올 퍼펙트 판정·배너(`AllPerfectJudgePatch`, `VictoryBannerPatch`), 세이브 데이터 정화(`DataManager_Save_Patch`), 커스텀 기록 저장 및 UI 연동 모듈(`CustomRecordStore`, `CustomRecordUiPatchHelper`, `PnlReportCardPatch`)을 완벽히 반영합니다.
* **v0.12.0~v0.12.1 최신 추가 반영**:
  * 패치 설치 및 JIT 사전 진단 모듈 (`PatchInstaller.cs`, `PatchHealthCheck.cs`)
  * Discord Rich Presence 연동 및 JIT 격리 (`DiscordPresenceManager.cs`)
  * 진행바 세터 메서드 동적 폴백 및 타임라인 동기화 (`ProgressBarPatch.cs`)
  * 다중 난이도 BMS 채보 및 리소스 수명 주기 관리 (`HwaResourceManager.cs`)
  * 전역 세션 및 기능 토글 모듈 (`CustomPlaySession.cs`, `ModConfig.cs`)
* **별도 하위 프로젝트**: 게임 비의존 순수 로직 단위 테스트는 `muse dash test.LogicTests/`에, 오프라인 정적 시그니처 덤퍼는 `SignatureDumper/SignatureDumper.cs` + `SignatureFormatter.cs`에 분리되어 있습니다.
* **전체 파일 목록은 아래 12절이 기준입니다.** 위 2~10절은 주요 파일만 자세히 다루고, 나머지 파일은 12절에 한 줄씩 있습니다. 새 `.cs` 파일을 만들면 12절에 한 줄을 추가하십시오. CI(`Logic Tests`)가 `tools/check-code-reference.ps1`로 모든 소스 파일 이름(`.cs` 단위)이 이 문서에 있는지(정방향·§12 역방향) 확인하고 `README.md`·`AGENTS.md`·`CHANGELOG.md`·`docs/**/*.md`의 상대 마크다운 링크 무결성도 함께 검사해, 빠지거나 깨지면 실패합니다(2026-11-25 감사 9차: 소스 161개 중 73개가 이 문서에 없었습니다).

---

## 12. 전체 파일 지도

2~10절에서 따로 다루지 않은 파일의 한 줄 역할입니다. 경로는 `muse dash test/` 기준입니다. 자세한 설계 의도는 각 파일 머리 주석과 [HANDOVER_NOTES.md](HANDOVER_NOTES.md)를 보십시오.

### `Bms/` — 채보 해석(게임 비의존, 로직 테스트 대상)
| 파일 | 역할 |
| --- | --- |
| `BmsParser.Lexer.cs` | BMS 줄 단위 토큰화(주석 줄 판정, 헤더·채널 분리). `BmsParser`의 partial |
| `BmsModels.cs` | 파서 결과 모델(노트·BPM 변경·마디 길이)과 같은 틱의 변경 적용 순서 |
| `BmsWavParser.cs` | `#WAV` 정의에서 uid·dt를 읽음. 폴더 접두를 `\`·`/` 둘 다 직접 자름(CHECKLIST 1절), 보스 발사체 속도 2·3 uid → 속도 1 매핑 |
| `BmsPrefabNames.cs` | uid → 공식 노트 프리팹 이름(샌드백·톱니·해머·라이더 예외 포함, 게임 비의존) |
| `BmsDtTable.cs` | 노트 계열별 dt 권장표·허용 범위(5번 씬 발사체 전용 값 포함, HANDOVER_NOTES 1절) |
| `BmsGimmickNotes.cs` | 공식 기믹·퀴즈 노트(`0005xx`~`0011xx`) 45종 레지스트리, 접두사 판별 및 공식 기믹 차트 `config.txt` 우회 판정 규칙(게임 비의존) |
| `BmsFileNames.cs` | BMS 파일 이름 판정(임시 파일 제외, 난이도 접미 등) |
| `BmsHostMaps.cs` | 숙주 곡에 없는 난이도일 때 대신 불러올 차트 에셋 난이도 결정(`0-4`·`0-0` Master NRE 방지) |
| `BmsChartSet.cs` · `BmsNoteMatcher.cs` · `BmsBossSwapPlanner.cs` | 난이도별 채보 묶음·재로드 병합, 노트 uid 매칭, 보스 스왑 계획 |

### `Core/` — 공용 기반
| 파일 | 역할 |
| --- | --- |
| `ModInfo.cs` | 모드 버전의 단일 출처(`MelonInfo`·어셈블리 버전이 읽음, `CHANGELOG.md`와 함께 올림) |
| `ModLogMessageHandler.cs` | 보간 문자열 로그 핸들러. 레벨이 꺼져 있으면 문자열을 만들지 않음 |
| `LogFormatRules.cs` | 곡 표기(`「제목」 (uid, 폴더)`), 난이도·길이·활성 옵션 등 Info 로그 가독성 포매터(게임 비의존) |
| `GameVersionCheck.cs` | 검증 버전(6.7.0)·`GameAssembly.dll` 크기 지문·MelonLoader 버전(0.7.3)과 비교해 업데이트 경고 한 줄 |
| `AtomicFile.cs` | 임시 파일에 쓰고 이름 바꾸기로 덮어쓰는 안전 저장(기록·설정·플래그) |
| `RecordArchive.cs` | 채보가 바뀐 슬롯의 옛 기록을 `record/archive/{파일}.{지문}.json`으로 보관하는 규칙(되돌리면 복원) |
| `TextFileDecoder.cs` | BMS·`info.txt`를 BOM → 엄격 UTF-8 → CP949 → Shift-JIS 순으로 가려 읽음(메모장 ANSI 저장 대비) |
| `EmbeddedResource.cs` | 어셈블리에 박은 리소스(태그 아이콘)를 게임 폴더로 꺼냄(짧은 읽기 방지) |
| `SafeAccess.cs` | 진단·방어적 조회의 예외 삼킴 + Verbose 원인 기록 |
| `AccuracyMath.cs` | 커스텀 곡 정확도 수식과 ALL PERFECT 판정(`IsAllPerfect`: FC+Great0+Miss0+Cool0+100%, `UnreadableJudgeCount` = -1)(게임 비의존) |
| `AgingCurveAnalyzer.cs` · `AgingCurveModels.cs` | 플레이 중 타격 오차·분산(UR)·후반 지구력·고밀도 처리력을 분석해 피지컬 나이와 진단서를 산출하는 재미 모드 엔진과 스냅샷/리포트 모델(게임 비의존) |
| `AutoPlayRules.cs` | `DBSkill.SetAutoPlay` 최종 값 규칙(공식 기믹 차트 우선 → `config.txt` 오토플레이 → 스킬 적용 범위 안의 수면 린 켜기 요청 해제)과 같은 프레임 범위 판정(게임 비의존) |
| `GimmickDiagGate.cs` | 기믹 차트 메서드 호출 진단 로그 게이트(순수 로직). 판별 전 줄은 최대 200줄 모아 두었다가 기믹 차트면 내보내고 일반 곡이면 버리며, 기믹 판이 끝난 뒤 결과 화면 호출도 남깁니다. `ForceAll`(설정 `EnableQuizDiagnostics`)이면 모든 곡에서 바로 출력. 로직 테스트 대상. |
| `ForcePerfectRules.cs` | 강제 퍼펙트 승격 대상 판정(`Cool`/`Great`)과 `m_TimeNodeOrders` 원본 백업·복원 상태(`TimeNodeOrderBackup`, 게임 비의존) |
| `JudgmentBarRules.cs` | 판정바 입력 시각 결정 규칙(`ResolveInputTimeSeconds`: 스킬/엘핀 자동 타격 제외 및 0.25s 폴백, 게임 비의존) |
| `PlayRecordMerge.cs` | 이전 기록과 새 판을 합치는 규칙(최고 기록과 달성 배지 분리) |
| `CustomRecordStore.Serialization.cs` | 커스텀 기록 JSON 직렬화와 채보 지문 필드 |
| `MusicDecimalText.cs` | 게임 `Decimal.ToString()` 결과를 로케일 무관하게 double로 되돌림 |
| `HiddenUnlockText.cs` | 히든 해금 데이터 → 곡 선택창 한 줄 문구 규칙 |
| `SaveSelectionRules.cs` | 세이브 '마지막 선택'이 모드 전용 태그·앨범·곡이면 바닐라 값으로 바꾸는 규칙 |
| `OfflineSandboxRules.cs` | `OFFLINE_SANDBOX.txt` 플래그 파싱(`TryParseFlagText`), 차단 URL 판별 및 오프라인 보라색 오류 토스트 억제 판별(`ShouldSuppressErrorToast`, 게임 비의존) |
| `TagRefreshRules.cs` | `RefreshStageDisplayMusics` 원본을 막을지: 1999는 항상, -1(지금 태그)은 지금 태그가 1999일 때만 |
| `UnlockAllMasterGuard.cs` | 표시용으로 강제한 `IsUnlockAllMaster` 원래 값을 캡처해 저장 때 원복 |
| `HealthBarFinder.cs` | 배틀 체력바 오브젝트 탐색(이름 후보 + 캐시) |
| `HealthBarSearchGate.cs` | 체력바 검색 중단 게이트(순수 로직). 배틀 화면이 뜬 뒤 5초 동안 체력바를 한 번도 못 찾은 판(공식 퀴즈 기믹 곡 레전드 모드 등)은 `HywStageManager`의 체력바 검색을 멈춰 씬 전체 `GameObject.Find` 반복 렉을 막습니다. 한 번 찾은 판은 계속 검색. 로직 테스트 대상. |
| `CustomContentIds.cs` · `CustomPlaySession.cs` · `SongAudioFiles.cs` · `GameBgmSource.cs` | 가상 uid 규칙, 현재 곡 세션, 곡 폴더 음원 선택, 게임 BGM 소스 참조(이름으로 찾지 않음) |
| `FrameRateSyncRules.cs` | 프레임 고정 값 ↔ 게임 그래픽 설정 값 변환 규칙(제한 없음 `-1`, `vsync_sets` "True"/"False", 게임 화면 선택지 60·120·240·제한 없음). 게임 비의존, 로직 테스트 대상 |
| `BgaSyncRules.cs` | 식스타게이트 레거시 모드(`sxtg2` `BGABGMSyncHook`) 이식 BGA-BGM 동기화 규칙(하드 시크 `>0.5s`, 소프트 동기화 `±2%`/`±5%`, 히스테리시스 `0.05s`/`0.01s`, 25% 미만 짧은 영상만 루프). 게임 비의존, 로직 테스트 대상 |
| `CustomQuizQuestionParser.cs` | 2025 만우절 퀴즈 배틀(`84-0` 숙주) 활성화 판정 및 커스텀 문항 파일(`questions.txt`/`quiz.txt`) 파서(게임 비의존) |

### `Patches/` 폴더·이름 규칙
Harmony 패치는 모두 `Patches/` 아래에 기능별로 둡니다. 로그만 남기는(게임 동작을 바꾸지 않는) 패치는 기능 폴더가 아니라 `Diagnostics/`에 모읍니다.

| 폴더 | 담는 것 |
| --- | --- |
| `Infrastructure/` | 패치 설치기·헬스체크(모든 패치가 지나가는 길) |
| `Common/` | IL2CPP 래퍼·리플렉션 공용 도구 |
| `Chart/` | 커스텀 채보 데이터 주입(`DBStageInfo`, 실험 차트, HitPoints) |
| `Battle/` | 배틀 수명 주기(`StageBattleComponentPatch.cs`)와 하위 `Scene/`(씬·보스·이벤트), `Judge/`(판정·정확도·AP), `Input/`(마우스·터치), `Notes/`(노트 애니메이션), `Hud/`(진행바·판정바·키 오버레이·체력), `Result/`(결과 화면) |
| `Media/` | 커스텀 BGM·BGA·메뉴 미리듣기와 곡 리소스 로딩 |
| `Menu/` | 메뉴 화면: `Home/`(메인·업데이트 안내), `Stage/`(곡 선택·준비·기록·랭킹), `Music/`(곡 셀·커버·제목), `Tags/`(가상 앨범·태그), `Setting/` |
| `Save/` · `Sandbox/` · `Skin/` | 세이브 오염 방지, 오프라인 샌드박스, Spine 커스텀 스킨 |
| `Diagnostics/` | 관찰·로그 전용 패치와 진단 도구 |

패치 클래스 이름은 두 가지 꼴만 씁니다.

* **대상 하나를 거는 클래스**(클래스에 `[HarmonyPatch(typeof(T), nameof(T.M))]`): `T_M_Patch`. 같은 메서드를 다른 클래스도 걸거나 역할이 이름에서 안 드러나면 `T_M_역할_Patch`(예: `GameTouchPlay_TouchResult_JudgmentBar_Patch`, `PnlStage_RefreshDiffUI_HiddenGuide_Patch`).
* **여러 대상을 메서드마다 거는 기능 묶음**(메서드에 `[HarmonyPatch]`): `기능Patches`(예: `MouseTouchBridgePatches`, `OfflineNetworkSandboxPatches`, `CustomTagPatches`).

기능 로직을 담은 클래스(예: `KeysoundProbe`, `HiddenUnlockGuide`)에는 패치 어트리뷰트를 직접 달지 않고, 위 규칙의 패치 클래스가 그 메서드를 부릅니다. 속성은 `HarmonyLib.` 접두 없이 `[HarmonyPatch]`로 쓰고, 모든 파일은 `namespace muse_dash_test` 안에 둡니다. (단, 기존 `Diagnostics/`·일부 레거시 패치 파일의 하위 호환 예외로 `OffsetHookPatches.cs`, `DiscordManagerDebugPatches.cs`, `PnlVictoryLoggingPatch.cs`, `PnlRankLoggingPatch.cs`, `PnlMenuDebugPatch.cs`, `MouseTouchBridgePatches.cs`, `PnlInputMobilePatch.cs` 등은 기존 네임스페이스·역할 배치를 현행대로 유지합니다.)

### `Patches/Infrastructure/` · `Patches/Common/`
| 파일 | 역할 |
| --- | --- |
| `Infrastructure/PatchHealthCheck.Targets.cs` | 헬스체크 대상 계산(클래스·메서드 어트리뷰트 합성) |
| `Common/Il2CppWrapperBase.cs` | IL2CPP 객체를 리플렉션으로 감싸는 래퍼 베이스(멤버 캐시) |
| `Common/AlbumsInfoWrapper.cs` · `Common/MusicInfoWrapper.cs` | `DBConfigAlbums.AlbumsInfo` 및 `MusicInfo` 래퍼(`listIndex`·난이도·마스크 접근) |

### `Patches/Chart/`
| 파일 | 역할 |
| --- | --- |
| `DBStageInfoExperimentChart.DtTable.cs` | 노트 dt를 권장표와 대조·보정(`dt를 권장 표로 고치기`) |
| `ExperimentHitPointInstaller.cs` · `ExperimentHitPointInstaller.Candidates.cs` | 실험 차트에서 빠지는 HitPoints 프리팹 설치와 후보 탐색 |

### `Patches/Battle/`
| 파일 | 역할 |
| --- | --- |
| `Scene/BossPatch.DynamicSwap.cs` | 보스 동적 스왑과 꺼진 보스 오브젝트 재활성화 |
| `Scene/SleepyZzzTintPatch.cs` | 수면 린 강제 오토플레이를 해제한 판에서 캐릭터 프리팹 자식 `ParSleepySkill`(zzz) 파티클 시작 색을 빨간색으로(`SleepyZzzTint`, 표시는 `SkillManager.Apply`에서 초기화, 칠하기는 `SkinInjectPatches`의 기존 `SpineActionController.Init`/`OnControllerStart` Postfix에 얹음) |
| `Scene/FoolQuizPatch.cs` | `FoolQaActManager.IsSelectFoolQaActSong` 확장(가상 `84-0` 숙주), `BattleQuestionData.InitData` 커스텀 문항 주입 및 공식 퀴즈/자동타격 기믹 차트 `config.txt` 우회 상태(`ChartGimmickOverrideState`) |
| `Scene/ChristmasFestivalPatch.cs` | 크리스마스 연출 강제(곡 `info.txt`·`ForceChristmas`) |
| `Scene/NoteIdentityGuardPatch.cs` | 씬 배경 스왑 중 노트 무변형 보호(`StageBattleComponent`·`GameMusicScene`의 `IsIgnoreCurrentNoteChecking`) |
| `Scene/GameMusicSceneInitPatch.cs` | 커스텀 곡 `InitTimer` 총 시간 확장과 `InitSceneEvents` 진단 |
| `Scene/GameMusicScenePatch.cs` · `GameMusicScenePreLoadEnemyPatch.cs` · `GameMusicSceneRunPatch.cs` | 씬 로드·노트 풀·씬 슬롯 관찰(진단) |
| `Scene/SceneFlowPatch.cs` | `SceneChangeController.ChangeScene`/`ChangeNote` 흐름 관찰 로그 |
| `Scene/SceneDiagnosticLogger.cs` · `ScenePatchHelpers.cs` | 씬 진단 로그 묶음, 씬 패치 공용 헬퍼 |
| `Judge/AllPerfectSound.cs` | AP일 때 풀콤보 효과음 뮤트(`AudioSource.PlayOneShot` 전역 훅, 클립별 판정 캐시) |
| `Judge/AccuracyCalculator.cs` | 정확도 계산 진입점(`AccuracyMath` 호출) |
| `Notes/NoteAnimationSyncPatch.cs` | 늦게 스폰된 Spine 노트의 비행 애니메이션 시각 보정(`PlayByKey("in")`) |
| `Notes/SandbagDoubleMotionPatch.cs` | 일반·보스 샌드백 연타 시 캐릭터 모션을 `char_bighit`(복싱 모션)로 교체 (`EnableSandbagDoubleMotion` 토글) |
| `Hud/InputOverlay.Colors.cs` · `InputOverlay.ConfigFile.cs` · `InputOverlay.Config.cs` · `InputOverlay.Patches.cs` · `InputOverlay.Render.cs` | 키 오버레이 색 텍스처, `config.txt` 쓰기·표준화, 읽기·핫리로드, 입력 훅, 그리기 |
| `Result/VictoryBannerPatch.cs` | 결과 화면 ALL PERFECT 골드 배너 주입(`PnlVictory2dManager.OnShowVictory`)과 결과 화면 흐름 가드 |
| `Result/AgingCurveSession.cs` · `AgingCurveOverlay.cs` · `AgingCurvePatches.cs` | 에이징 커브 진단 재미 모드 타격 표본 수집, 결과 화면 진단서 카드 렌더링, `TouchResult`/`PnlVictory` 훅 |

### `Patches/Media/`
| 파일 | 역할 |
| --- | --- |
| `AudioManager_PlayBgm_Patch.cs` | 곡 선택·준비 화면에서 게임이 커스텀 메뉴 BGM을 끊거나 바꾸지 못하게 방어 |
| `AudioSource_SetClip_Patch.cs` | 게임 BGM 소스의 `clip` 대입 감시·차단, 곡 선택 컨텍스트 판정 |
| `BattleStartSyncPatch.cs` | 커스텀 BGM/BGA 주입을 레디·고 뒤로, 재생을 `FixedOffset` 시점으로 |
| `HwaBattleMediaController.Video.cs` | BGA 영상 쿼드·`VideoPlayer` 준비(공유 머티리얼) |
| `HwaMenuBgmController.SourceAndMemory.cs` | 메뉴 미리듣기 소스 탐색과 밀려난 스트리밍 클립의 유예 해제 |
| `HwaManifest.cs` · `HwaManifestLoader.cs` | 곡 `info.txt` 모델과 파서 |
| `HwaResourceManager.Bms.cs` · `HwaResourceManager.Watcher.cs` | 채보 로드, BMS 파일 실시간 감시(디바운스·재시도·감시 오류 시 전체 재로드) |
| `HwaSyncManager.cs` | 배틀 중 진행바 매 프레임 동기화(슬라이더 캐시: Unity 생존 검사 + 1초 재검증, 미탐색 시 0.5초 재시도 쿨다운)와 BGA 영상 드리프트 속도 미세 조절·시크 |

### `Patches/Menu/`
| 파일 | 역할 |
| --- | --- |
| `Home/PnlMenuBgmStopPatch.cs` | 메인 메뉴로 나가면 커스텀 메뉴 BGM 정지 |
| `Home/DisableUpdateNoticePatch.cs` | 버전 점검·업데이트 안내창 차단(모드 프리패스, HANDOVER_NOTES.md 참고) |
| `Setting/FrameRateLockPatches.cs` | 수직동기화·목표 프레임 고정(기본 수직동기화 켬·120fps, `EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`). 게임이 값을 바꾸는 `GraphicSettings.SetFps`(시작·그래픽 설정)와 `FrameRateLimiter.Start`(60fps 상한) 뒤, 그리고 씬 로드마다 다시 씌움 |
| `Setting/FrameRateGameSync.cs` | 프레임 고정 설정과 게임 그래픽 설정 화면 동기화(v0.18.0). 시작 때 `MainManager.InitGraphic` Prefix로 모드 값을 `DataHelper.fps`·`vsync_sets`에 써 넣고, `GraphicSettingSelect.OnFpsChange`·`PnlGraphicSetting.OnFpsChanged`/`OnVSyncSettingChanged` 뒤 게임 값을 `MelonPreferences.cfg`에 저장·적용 |
| `Stage/HiddenUnlockGuide.cs` · `HiddenUnlockGuide.Placement.cs` | 히든 해금 조건 한 줄 표시와 배치(마스크·캔버스 순서, CHECKLIST 1절) |
| `Stage/PnlPreparationPatch.cs` · `PnlRecordPatch.cs` · `PnlStagePatch.cs` | 곡 준비(`OnEnable`·최고 기록 다운로드)·기록(`RefreshRecord`)·곡 선택 화면 훅 |
| `Stage/PnlStagePatchHelper.cs` · `PnlStagePatchHelper.TextDebug.cs` | 곡 선택 화면 태그 제목·검색·진단 헬퍼와 현재 곡 UID 직접 읽기(세션 값이 빌 때만) |
| `Stage/RankCellTop10Patch.cs` | 랭킹 11위 이하 셀 숨김(Top 10 표시) |
| `Music/MusicStageCellPatch.cs` · `CoverImageManager.cs` | 곡 디스크 셀 커버를 곡 폴더 `cover.png`로 교체, 커버 캐시 |
| `Music/MusicButtonAreaTitlePatch.cs` · `PnlMusicOverride.cs` | 곡 제목·아티스트·디자이너 텍스트 덮어쓰기 |
| `Music/PnlMusicTagPatch.cs` | 곡 태그 목록(`PnlMusicTag.RefreshScrollViewItem`) 갱신 훅 |
| `Music/PnlMusicDiagnostics.AudioClip.cs` · `PnlMusicDiagnostics.Extraction.cs` | 미리듣기 클립 진단과 현재 곡 추출 |
| `Tags/CustomTagPatches.cs` · `Tags/CustomTagPatches.Localization.cs` | 커스텀 태그 등록 진입·`RefreshStageDisplayMusics` 보호 훅과 가상 곡 `MusicInfo.GetLocal` 제목·작곡가 응답 |
| `Tags/SelectedSongLocalizationScope.cs` | 제목 조회 판정에 쓸 '그리는 중인 곡' 스코프 |
| `Tags/Support/CustomTagRegistrySupport.cs` · `Tags/Support/CustomTagRegistryDebug.cs` | 가상 앨범·가상 곡 복제·주입 헬퍼와 복제한 `MusicExInfo` 필드 열거(Verbose 전용) |

### `Patches/Save/` · `Patches/Sandbox/`
| 파일 | 역할 |
| --- | --- |
| `Save/SaveSelectionGuard.cs` | `DataManager.Save` 전후로 세이브 '마지막 선택'을 바닐라 값으로 바꿨다 되돌림 |
| `Sandbox/OfflineCustomSandbox.cs` | `OFFLINE_SANDBOX.txt`로 오프라인 샌드박스(DLC 허용·구매시각·검증 우회) 켜고 끄기 |
| `Sandbox/OfflineNetworkSandboxPatches.cs` | 샌드박스 중 외부 서버 요청(`Private_SendRequest` · `WebUtils.SendToUrl` · `ThinkingDataAnalyticsManager.InitSDK` · `GameAccountSystem.StartWebSocket` 차단)·로컬 랭킹·오프라인 보라색 오류 팝업(`ShowText.ShowInfo*`) 원천 차단 (Steam 초기화는 Goldberg Emulator 전제) |

### `Patches/Diagnostics/` — 관찰·로그 전용
| 파일 | 역할 |
| --- | --- |
| `OffsetHookPatches.cs` | 커스텀 곡 오프셋·딜레이 주입 |
| `GlobalOffsetDiagnostics.cs` | 전역 오프셋 값을 씬 전환 때 한 번 기록(Verbose) |
| `HwaChartDiagnostics.cs` | WAV 매핑 샘플·보스 스왑 후보(Verbose 전용) |
| `BattleHitchProbe.cs` | 배틀 중 50ms 초과 프레임 끊김 수·최대값·곡 시각과 그 프레임의 .NET/게임(Il2Cpp) GC 동반 여부를 판 종료 시 한 줄 요약(끊김 없으면 무출력, 동작 불변) |
| `KeysoundProbe.cs` · `KeysoundProbe.Report.cs` | 키음 누락 관찰 계측, F8 덤프·배틀 요약(동작 불변) |
| `CollabEndTimeDumpPatches.cs` | 콜라보 DLC 종료일 진단 덤프(Verbose) |
| `DiscordManagerDebugPatches.cs` | 게임 DiscordManager 상태 갱신 가로채기, 홈 복귀 시 "In Menu" |
| `PnlVictoryLoggingPatch.cs` | 결과 화면 수명 주기 관찰 로그 |
| `PnlMenuDebugPatch.cs` | 메인 메뉴 진입 시 BGM 상태 추적(Verbose일 때만 훅) |
| `PnlRankLoggingPatch.cs` | 랭킹 패널 호출 관찰(Verbose일 때만 훅) |
| `QuizDiagnosticsPatches.cs` · `QuizDiagnosticsPatches.Formatting.cs` | 84-0 퀴즈·물음표 배틀(`FoolQaActManager` · `BattleQuestion` · `FoolHandler`) 메서드 호출 진단 로그와 포매팅 헬퍼. 훅은 항상 설치되고(대상 전부 non-virtual), 기믹 차트(퀴즈·물음표·자동 타격, `ChartGimmickOverrideState.EvaluateForBattle` 판별)에서만 `GimmickDiagLog`를 거쳐 Info로 남습니다. `EnableQuizDiagnostics`를 켜면 모든 곡에서 남깁니다. |
| `GimmickDiagLog.cs` | `GimmickDiagGate`를 `ModLogger`에 연결하는 출구. `ChartGimmickOverrideState`가 판별 결과(`Decide`)와 판 종료(`OnBattleEnded`)를 알리고, 기믹 차트면 `[GimmickDiag] 기믹 차트(…) — 기믹 메서드 호출 로그를 자동으로 기록합니다` 한 줄을 남깁니다. `DBSkill_SetAutoPlay_Patch`도 여기로 자동 타격 기믹의 `SetAutoPlay` 호출을 기록합니다. |

### `Patches/Skin/` · 기타
| 파일 | 역할 |
| --- | --- |
| `CustomSkinInjector.cs` · `CustomSkinInjector.Lifecycle.cs` | 스킨 세트 폴더 해석, 원본 머티리얼을 복사한 런타임 아틀라스·`SkeletonDataAsset` 생성·캐시(셰이더 손상 시 자동 재빌드) 및 리소스 해제 |
| `NoteSkinInjector.cs` · `NoteSkinRules.cs` | 크리스마스 곡 노트 스킨 주입과 그 규칙(배율·이름). 파일이 바뀌어 교체된 옛 에셋은 풀링 노트가 쓰는 중일 수 있어 씬 전환(`ResetSceneCache`) 때 해제 |
| `SkinFolderRules.cs` | 스킨 종류별 폴더 규칙·캐릭터 역할(`main`/`ghost`)·캐시 키·손상 셰이더 판별(`IsBrokenShaderName`) |
| `SkinInjectPatches.cs` | `SpineActionController.Init`/`OnControllerStart` Postfix 캐릭터·노트 스킨 주입(`InjectHelper`) |
| `SpineActionContract.cs` · `SkinNameProbePatch.cs` | 프리팹 액션 계약서 덤프, 스킨 이름 진단(Verbose) |
| `Properties/AssemblyInfo.cs` | 어셈블리 버전(`ModInfo.AssemblyVersion`) |
