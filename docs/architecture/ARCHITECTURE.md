[한국어](ARCHITECTURE.md) · [English](../../docs-en/architecture/ARCHITECTURE.md) · [日本語](../../docs-ja/architecture/ARCHITECTURE.md) · [简体中文](../../docs-zh-CN/architecture/ARCHITECTURE.md)

# 유지보수 지도

이 문서는 `muse-dash-custom-chart`를 처음 보는 사람이나 AI가 어디부터 읽어야 하는지 빠르게 파악하기 위한 지도입니다.
자세한 파일별 설명은 [`CODE_REFERENCE.md`](CODE_REFERENCE.md), 사용법은 [`CUSTOM_CHART_GUIDE.md`](../guides/CUSTOM_CHART_GUIDE.md), 로그 해석은 [`LOGGING_AND_TROUBLESHOOTING.md`](../guides/LOGGING_AND_TROUBLESHOOTING.md)를 봅니다.

---

## 한 줄 요약

이 모드는 `hwa/` 폴더의 커스텀 곡 리소스를 읽고, 게임 DB에 가상 곡/앨범을 주입한 뒤, 곡 선택 상태에 따라 `DBStageInfo.SetRuntimeMusicData` 시점에 원본 차트 데이터를 커스텀 BMS 기반 노트로 재구성합니다.

---

## 먼저 볼 파일 10개

| 우선순위 | 파일 | 역할 |
| --- | --- | --- |
| 1 | `muse dash test/MainMod.cs` | MelonLoader 진입점, 초기화, 프레임 업데이트, 씬 전환 처리 |
| 2 | `muse dash test/Core/FeatureGuard.cs` | 기능별 예외 격리, 로그 스로틀링, 자동 비활성화 |
| 3 | `muse dash test/Patches/Common/ModReflection.cs` | 리플렉션 멤버 조회·속성 읽기/쓰기 공통 헬퍼. 패치 대상은 각 `[HarmonyPatch]`의 `typeof(...)` + `nameof(...)`에 있음 |
| 4 | `muse dash test/Patches/Infrastructure/PatchHealthCheck.cs` | 시작 시 Harmony 패치 대상 생존 여부 점검 |
| 5 | `muse dash test/Patches/Media/HwaResourceManager.cs` | `hwa/` 곡 폴더 탐색, manifest/BMS 캐시, 커스텀 UID 판정 |
| 6 | `muse dash test/Patches/Media/HwaManifestLoader.cs` | `info.txt` 파싱 |
| 7 | `muse dash test/Patches/Menu/Tags/CustomTagRegistry.cs` | 커스텀 태그/가상 앨범/가상 곡 주입 진입점 |
| 8 | `muse dash test/Core/CustomPlaySession.cs` | 현재 선택 곡, 실험 모드 여부, 커스텀 차트 적용 여부 저장 |
| 9 | `muse dash test/Patches/Chart/DBStageInfoPatch.cs` | 게임의 런타임 차트 생성 시점을 잡는 핵심 Harmony 패치 |
| 10 | `muse dash test/Patches/Chart/DBStageInfoExperimentChart.cs` | 실제 노트 복제, 이동, 타입 적용, BMS 주입 실행 |

---

## 핵심 흐름

```mermaid
flowchart TD
    A["MelonLoader loads DLL"] --> B["MainMod.OnInitializeMelon"]
    B --> C0["PatchInstaller.ApplyAll"]
    C0 --> C["PatchHealthCheck.Run"]
    B --> D["HwaResourceManager.PreloadHwaManifest"]
    D --> E["Discover hwa song folders"]
    E --> F["Load info.txt manifest"]
    E --> G["Load BMS chart"]
    F --> H["Register virtual UIDs 1999-*"]
    G --> H

    H --> I["MusicTagManager patches"]
    I --> J["CustomTagRegistry injects custom tag, album, songs"]
    J --> K["PnlStage / MusicButtonCell patches track selection"]
    K --> L["CustomPlaySession remembers selected UID"]
    L --> M["PnlPreparation / GameStart"]
    M --> N["DBStageInfo.SetRuntimeMusicData"]
    N --> O["DBStageInfoExperimentChart.ApplyExperimentChart"]
    O --> P["BMS notes converted to MusicData"]
    P --> Q["Battle starts with custom chart"]
    Q --> R["Battle UI, BGM, BGA, boss, AP, record patches"]
```

---

## 시스템별 책임

### 초기화와 안전장치

`MainMod`는 모드의 생명주기 중심입니다. 시작 시 폴더 생성, manifest 선로드, 패치 상태 점검, 설정 로드 등을 수행합니다.

`FeatureGuard`는 매 프레임 또는 씬 전환에서 호출되는 기능을 감싸서 한 기능의 예외가 전체 모드를 죽이지 않게 합니다. 새 기능을 `OnUpdate`, `OnGUI`, 씬 이벤트에 넣을 때는 가능하면 `FeatureGuard.Run("기능명", ...)`으로 감쌉니다.

`PatchHealthCheck`는 게임 업데이트 후 Harmony 대상 메서드가 사라졌는지 확인합니다. 패치가 갑자기 동작하지 않으면 먼저 이 로그를 봅니다. 대상 타입이 사라진 클래스가 있어도 그 클래스만 따로 보고하고 나머지 점검은 계속합니다.

`PatchInstaller`는 MelonLoader 대신 패치를 겁니다(`[assembly: HarmonyDontPatchAll]`). `DeviceDetector.Detect`·`ModConfig.Load`가 그보다 먼저 돌므로(2026-11-23), 시작 때 정해지고 실행 중 바뀌지 않는 설정(`MelonPreferences.cfg` 토글, 로그 레벨)에 묶인 패치는 `static bool Prepare()`에서 false를 돌려 아예 걸지 않을 수 있습니다(예: `SpineActionController_Awake_SkinNameProbe_Patch`). `config.txt`처럼 실행 중 바뀌는 설정에는 쓰지 마십시오. 걸기 전에 패치 메서드를 미리 JIT 해 보고, 현재 게임 빌드에서 컴파일되지 않는 클래스(본문이 쓰던 게임 멤버가 사라진 경우)는 걸지 않습니다. 그런 패치가 걸린 채로 두면 호출마다 `During invoking native->managed trampoline` 에러가 나고, Prefix였다면 게임 원본 메서드까지 실행되지 않습니다. 패치 본문 안의 try/catch로는 이 예외를 잡을 수 없습니다. 컴파일·대상 해석은 통과했는데 Harmony가 거는 단계에서 던지면(원본 파라미터 이름이 바뀌어 인자를 못 묶는 경우 등), 그 클래스가 이미 건 일부를 걷어낸 뒤 메서드별로 다시 걸어 실패한 메서드만 뺍니다(`TryRecoverFailedClass`, 2026-11-23).

게임 멤버를 만지는 코드에 폴백을 붙일 때는 멤버 접근을 **별도 메서드로 분리**해야 폴백이 실제로 돕니다. 같은 메서드에 두면 멤버가 사라졌을 때 메서드 전체가 JIT에 실패해 폴백까지 같이 죽습니다(`GameBgmSource` 참고).

패치 대상은 `typeof(...)` + `nameof(...)`로 적습니다. 게임 업데이트로 이름이 바뀌면 빌드가 먼저 깨집니다. (예전의 raw 문자열 상수 모음 `GameBindings.cs`는 모든 대상이 `nameof(...)`로 이전되면서 2026-12-01 v0.17.8에서 삭제했습니다.)

### 커스텀 곡 로딩

`HwaResourceManager`가 `hwa/` 하위 폴더를 정렬 순서대로 읽고 `1999-1`, `1999-2` 같은 가상 곡 UID를 부여합니다.

`HwaManifestLoader`는 `info.txt`를 읽어 제목, 아티스트, 난이도, 원본 숙주 UID, 씬 번호, delay/offset 같은 메타데이터를 만듭니다.

`HwaResourceManager.Bms.cs`는 곡 폴더에서 `.bms` 파일을 찾고 `BmsParser` 결과를 곡마다 `BmsChartSet`(난이도별 채보 + 기본 채보)으로 캐시에 저장합니다. 채보를 찾을 때는 항상 난이도를 함께 넘깁니다. 파일 변경 감시는 `HwaResourceManager.Watcher.cs`가 담당합니다.

### 가상 곡/앨범 주입

`CustomTagRegistry`와 `CustomTagRegistrySupport`는 게임의 음악/앨범 DB에 커스텀 태그, 가상 앨범, 가상 곡을 넣습니다.

이 부분은 순정 DB 객체를 얇게 복제해서 사용하므로, 원본 곡/앨범의 구매 정보나 세이브 데이터를 오염시키지 않는 것이 중요합니다. 관련 보호 로직은 `DataManager_Save_Patch`, `CustomRecordStore`, `CustomContentIds`와 함께 봅니다.

### 곡 선택 상태 추적

`PnlStagePatch`, `MusicButtonCellPatch`, `MusicButtonAreaTitlePatch`, `PnlPreparationPatch`는 사용자가 어떤 곡을 보고 있는지, 실험 모드 태그 안에 있는지, 실제 플레이에 커스텀 차트를 적용해야 하는지 추적합니다.

최종 판정은 `CustomPlaySession.Current.ShouldApplyExperimentChart`에 모입니다. 커스텀 차트가 원치 않는 순정 곡에 적용되면 이 값을 먼저 의심합니다.

### 차트 주입

`DBStageInfoPatch`는 게임이 런타임 노트 리스트를 만드는 `DBStageInfo.SetRuntimeMusicData`를 후킹합니다.

`DBStageInfoExperimentChart`는 원본 노트를 복제하고, BMS 또는 `ExperimentNotes` 스펙을 `MusicData`로 변환해 리스트에 다시 넣습니다.

부속 partial 파일의 대략적 역할은 다음과 같습니다.

| 파일 | 역할 |
| --- | --- |
| `DBStageInfoExperimentChart.Bms.cs` | BMS 노트를 내부 `ExperimentNoteSpec`으로 변환 |
| `DBStageInfoExperimentChart.DtTable.cs` | 노트 계열별 dt 권장표 대조 및 선택적 보정 |
| `DBStageInfoExperimentChart.Resolve.cs` | UID, 프리팹, 효과음, 노트 타입 해석 |
| `DBStageInfoExperimentChart.Sorting.cs` | 노트 정렬 및 double 상태 보정 |
| `DBStageInfoExperimentChart.Schema.cs` | 스펙/상수/헬퍼 모델 |
| `DBStageInfoExperimentChart.Diagnostics.cs` | 노트 덤프와 디버그 로그 |

### 배틀 중 부가 기능

배틀 진입 후에는 아래 기능들이 추가로 작동합니다.

| 영역 | 주요 파일 | 역할 |
| --- | --- | --- |
| 오디오/BGA | `HwaBattleMediaController*`, `HwaSyncManager` | 커스텀 BGM/BGA 재생, 정지, 싱크 |
| 메뉴 BGM | `HwaMenuBgmController` | 곡 선택/준비 화면에서 곡 폴더 OGG 핫스왑(배틀과 같은 선택 규칙, `SongAudioFiles`) |
| 보스 | `BossPatch`, `BmsBossSwapPlanner` | BMS 이벤트 기반 보스 교체/액션 |
| 정확도/결과 | `AllPerfectJudgePatch`, `VictoryBannerPatch`, `CustomRecordStore` | 커스텀 차트 정확도, AP 배너, 기록 저장 |
| 모바일 터치/입력 | `MouseTouchBridgePatches`, `PnlInputMobilePatch`, `TouchInput` | 모바일 터치 설정 복원, 마우스/터치 배틀 입력 변환 및 키 충돌 방지. 터치 접점은 새 Input System으로 판독 (레거시 `UnityEngine.Input`은 Windows에서 동작하지 않음) |
| UI 보조 | InputOverlay, JudgmentBar, ProgressBarPatch | 입력 표시, 판정바, 진행바 동기화(커스텀 BGM/채보 길이 기준 진행바 슬라이더 동적 제어) |
| 씬/렌더 보정 | `NoteIdentityGuardPatch`(`IsIgnoreCurrentNoteChecking`), `SceneFlowPatch` | 씬 전환, 배경만 바꾸고 노트는 그대로 두는 보호 |

---

## 업데이트 후 먼저 점검할 곳

게임 업데이트 뒤 문제가 생기면 아래 순서로 봅니다.

1. `Latest.log`에서 `[PatchInstaller]`, `[PatchHealth]` 경고 확인 (`[PatchInstaller] ... 패치를 걸지 않았습니다` 뒤의 예외 메시지가 사라진 멤버 이름입니다)
2. 깨진 메서드명이 있으면 해당 패치 클래스의 `[HarmonyPatch(typeof(...), nameof(...))]` 확인 (새 인터롭 어셈블리로 빌드하면 바뀐 이름은 컴파일 오류로 드러납니다)
3. 커스텀 곡이 안 보이면 `CustomTagRegistry`와 `MusicTagManager.InitAlbumTagInfo` 패치 확인
4. 곡은 보이는데 차트가 순정이면 `CustomPlaySession.ShouldApplyExperimentChart` 확인
5. 차트 주입 로그가 없으면 `DBStageInfo.SetRuntimeMusicData` 패치 확인
6. BMS는 읽히는데 노트가 이상하면 `BmsParser`, `BmsNoteMatcher`, `DBStageInfoExperimentChart.Bms.cs` 확인
7. 배틀 미디어만 이상하면 `HwaBattleMediaController`, `HwaSyncManager`, `HwaMenuBgmController` 확인

---

## AI에게 작업을 맡길 때 붙여넣을 요약

```text
이 프로젝트는 Muse Dash용 MelonLoader 커스텀 차트 모드다.
핵심 흐름은 MainMod 초기화 -> HwaResourceManager가 hwa 폴더와 info.txt/BMS를 읽음 -> CustomTagRegistry가 1999-* 가상 곡/앨범을 게임 DB에 주입 -> UI 패치가 선택 상태를 CustomPlaySession에 저장 -> DBStageInfo.SetRuntimeMusicData 패치가 BMS 기반 MusicData를 주입 -> 배틀 중 BGM/BGA/보스/정확도/기록 패치가 보조한다.

순정 세이브와 원본 DB 객체를 오염시키면 안 된다.
FeatureGuard, PatchHealthCheck, PatchInstaller 구조는 유지한다.
새 Harmony 대상은 typeof/nameof로 적고, 불가피한 리플렉션 멤버 이름만 ModReflection이나 해당 패치 내부 상수로 둔다.
커스텀 차트 적용 여부는 CustomPlaySession.Current.ShouldApplyExperimentChart를 우선 확인한다.
커스텀 곡 UID 규칙은 CustomContentIds를 따른다.
빌드 검증은 dotnet build "muse dash test\muse dash test.csproj" --configuration Debug 로 한다.
```

---

## 수정할 때 지켜야 할 규칙

- 순정 곡/앨범/세이브를 직접 바꾸는 코드는 피하고, 가상 UID 또는 복제 객체에만 적용합니다.
- 매 프레임 실행되는 코드는 `FeatureGuard`와 캐시를 사용해 예외/리플렉션/탐색 비용을 줄입니다.
- 패치 대상은 `nameof(...)`로 적습니다. `nameof`를 쓸 수 없는 문자열(리플렉션 멤버 이름 등)은 흩뿌리지 말고 `ModReflection`이나 가까운 상수로 모읍니다.
- 진단 코드는 가능하면 `Diagnostics` 파일 또는 명확한 디버그 플래그 뒤에 둡니다.
- 새 기능은 “패치 진입점”, “상태 판정”, “Unity 적용”, “로그/진단” 책임을 가능한 분리합니다.
- 빌드가 통과해도 게임 런타임 동작은 별개이므로, 핵심 흐름 로그까지 확인합니다.

---

## 문서 길잡이

| 필요 | 문서 |
| --- | --- |
| 전체 지도 | [`ARCHITECTURE.md`](ARCHITECTURE.md) |
| 파일별 상세 설명 | [`CODE_REFERENCE.md`](CODE_REFERENCE.md) |
| 커스텀 곡 제작법 | [`CUSTOM_CHART_GUIDE.md`](../guides/CUSTOM_CHART_GUIDE.md) |
| BMS 규칙 | [`BMS_PARSING.md`](../guides/BMS_PARSING.md) |
| 로그/문제 해결 | [`LOGGING_AND_TROUBLESHOOTING.md`](../guides/LOGGING_AND_TROUBLESHOOTING.md) |
| UID/태그 주입 | [`UID_INJECTION.md`](../experiments/UID_INJECTION.md), [`CAST_AND_CUSTOM_TAG_GUIDE.md`](CAST_AND_CUSTOM_TAG_GUIDE.md) |
| 보스/씬 연출 | [`BOSS_EXPERIMENTS.md`](../experiments/BOSS_EXPERIMENTS.md), [`SCENE_BACKGROUND_SWAP.md`](../experiments/SCENE_BACKGROUND_SWAP.md) |

