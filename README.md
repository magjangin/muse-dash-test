[한국어](README.md) · [English](README.en.md) · [日本語](README.ja.md) · [简体中文](README.zh-CN.md)

# muse-dash-custom-chart 🎵

> **뮤즈대시(Muse Dash)를 네이티브 훅(Native Detour) 없이 관리형 Harmony 계층만으로 다뤄, 실시간 커스텀 차트와 보스 연출을 구현한 최초의 모드입니다. (첫 배포 버전)**
>
> "최초"는 **이 고수준(managed) 접근 방식으로 구현한 것이 처음**이라는 뜻입니다. 커스텀 차트 모드 자체의 선후를 주장하는 것이 아닙니다.

---

## 🌟 Key Features (핵심 특징)

* **No Native Hook (네이티브 훅 불필요)**
  * 기존의 어려운 메모리 패치나 네이티브 훅 방식 대신, 게임 런타임에 인메모리에 생성된 `DBStageInfo`의 `MusicData` 리스트(`musicList`)를 **In-place(메모리 내부 제자리 수정)** 방식으로 안전하게 재구성하여 완벽하고 안정적인 커스텀 차트 로드를 구현합니다.

* **Dynamic Boss Swap & Rescue (실시간 보스 교체 및 부활)**
  * 런타임 보스 초기화(`Boss.InitBossObject`)를 제어합니다.
  * 보스 액션 중 `out` 처리로 인해 Unity Game Object가 강제 비활성화(`SetActive(false)`)되어 발생하는 퇴장 상태를 자동으로 감지 및 극복하여, 원하는 시점에 완전히 다른 보스 프리팹을 실시간으로 교체 및 강제 활성화(`swap:[보스명]:[씬번호]`)하는 고난도 기믹을 제공합니다.

* **Custom Tag & LocalALBUMInfo Resolution (커스텀 태그 및 로컬라이제이션 원본 DB 조회 결합) [v0.9.3]** ✅
  * `MusicInfo.GetLocal(int language)` 및 `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex(int index)` 훅을 연동하여 게임 엔진 본연의 로컬라이즈 DB 조회 시 커스텀 곡 제목과 아티스트명을 반환하도록 확장했습니다.
  * 이로써 언어팩 조회 경로가 원본 곡명을 되돌려 놓는 것을 차단하며, UI 상단 곡 제목 및 아티스트명이 정상 렌더링되도록 처리되었습니다. (→ [CAST_AND_CUSTOM_TAG_GUIDE.md](docs/architecture/CAST_AND_CUSTOM_TAG_GUIDE.md))
  * `MusicInfoWrapper`에 `music` 필드 래퍼 프로퍼티를 추가했습니다. 음원 에셋 키(`music`)는 덮어쓰지 않고 원본 값을 그대로 씁니다. 표시 제목은 에셋 키 대신 마스크 렌더링 경로로 바꿉니다(체크리스트 §1 참고).

* **UI Metadata Manipulation (곡 메타데이터 실시간 조작)**
  * 리플렉션과 Unity 컴포넌트 깊이 탐색을 조합하여, 곡 선택 및 플레이 준비 화면의 복잡한 UI 구조 하위에 숨겨진 텍스트 컴포넌트까지 찾아내 곡 제목, 아티스트, 레벨 디자이너 정보(라벨 및 이름)를 런타임에 원하는 텍스트로 실시간 덮어씁니다.

* **Custom Tag Injection (커스텀 태그 동적 주입)** ✅
  * `MusicTagManager.InitAlbumTagInfo` Postfix 패치를 통해 게임 시작 시 글로벌 DB에 커스텀 앨범 태그 카테고리를 동적으로 주입합니다.
  * 커스텀 태그 하위에 원하는 곡 목록(`music_list`)을 바인딩하고, `m_AlbumTagsSort` 정렬 목록에 안전하게 삽입하는 전 과정이 검증 완료되었습니다.
  * `MusicTagManager.InitDatas` Postfix 패치로 1000개 앨범 순회 병목(`m_MaxAlbumUid` 초과)으로 인한 메뉴 렉 및 실험 앨범 곡 미표시 버그를 방지하는 성능 최적화가 적용되어 있습니다.

* **ALL PERFECT! Banner Customization (올 퍼펙트 전용 배너 커스텀)** ✅
  * 곡 완료 시 플레이어의 판정(Great 0, Miss 0, Cool 0, Full Combo, 실제 정확도 100%)을 실시간으로 감지하여, 기존 FULL COMBO 배너 대신 찬란한 골드빛의 **"ALL PERFECT !"** 커스텀 텍스트 배너를 동적으로 교환 적용합니다.
  * 인게임 HUD 스코어 컴포넌트(`ChangeScoreValue`)로부터 뮤즈 대시 메인 서체인 `LuckiestGuy-Regular` 등의 **프리미엄 시그니처 폰트를 실시간 추출/캐싱**하여 결과창에 완벽히 연동시켰으며, 입체적인 3D 섀도우 및 검은색 아웃라인(`Outline`) 효과까지 그대로 재현해 인게임 정체성을 지켰습니다.

* **ModConfig Feature Toggle System (개별 기능 온/오프 제어 시스템) [v0.9.3]** ✅
  * `UserData/MelonPreferences.cfg` 파일의 `[muse-dash-custom-chart-features]` 카테고리를 통해 16가지 개별 기능(커스텀 차트, 커스텀 태그, 히든 해금 표시, 입력 오버레이, 판정바, 디스코드 RPC, 체력바, AP 패치, AP 효과음, 오토플레이, 강제 올퍼펙트, 배틀 미디어, Spine 스킨, 모바일 터치, 에이징 커브 진단, 퀴즈 진단 로그)을 자유롭게 활성화/비활성화할 수 있고, `EnableVerboseLog`/`ForceChristmas`/`LogLevel`과 프레임 고정(`EnableFrameRateLock`/`FrameRateLockVSync`/`LockedFrameRate`, 기본 수직동기화·120fps)도 정할 수 있습니다.

* ~~**Real-Time FavGirl Swapper (인게임/준비화면 실시간 캐릭터 & 스킨 스왑)**~~ 🗑️ **제거됨**
  * 스킬 캐릭터와 외형 캐릭터를 따로 고르는 이 기능이 **2026년 9월 25일 업데이트로 바닐라(게임 본편)에 정식으로 들어가서, 모드로 할 필요가 없어졌습니다.**
  * `P` / `O` 핫키, `skins/skins.txt`, `EnableRealTimeSwap` 설정이 모두 함께 빠졌습니다. 기존 설정이 남아 있어도 무시됩니다(아래 Configuration 절 참고).

* **In-Game Input Overlay & Judgment Bar (키 입력 오버레이 & 판정 타임라인 시각화)** ✅
  * 인게임 플레이 중 실시간 키보드 입력 상황을 직관적인 HUD 오버레이로 표시하며, 화면 하단에 판정 타임라인(`JudgmentBar`)을 그래픽으로 시각화합니다.

* **Spine Custom Skin Injection (Spine 커스텀 스킨 주입)** ✅
  * Spine 애니메이션 캐릭터의 텍스처 및 아틀라스 에셋을 런타임 커스텀 에셋으로 주입 및 바인딩합니다.

* **AutoPlay & Force Perfect (오토 플레이 및 올퍼펙트 파라미터 모드)** ✅
  * 인게임 차트 자동 연주 기능 및 판정 파라미터 조작을 통한 All-Perfect 유도 기능을 선택적으로 활성화할 수 있습니다.

* **Offline Sandbox Toggle (오프라인 샌드박스 플래그 토글) [NEW]** ✅
  * `save custom key/OFFLINE_SANDBOX.txt` 플래그 파일의 설정값(`오프라인_샌드박스=활성화/비활성화`)에 따라 오프라인 샌드박스 패치(전체 DLC 잠금 해제 및 검증 우회, 공식 서버 요청 차단)를 켜고 끕니다. 기본값은 **비활성화**입니다. 이 파일은 시작할 때 한 번만 읽으므로 바꾼 뒤에는 게임을 다시 시작해야 합니다. 사용 전에 [계정 관련 주의](#-계정온라인-사용-시-주의)와 [샌드박스 가이드](docs/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md)를 읽으세요.

* **Menu & Prep BGM Hot-Swapping (곡 선택/준비 화면 BGM 실시간 핫스왑) [NEW]** ✅
  * 가상/커스텀 곡(`1999-*`)을 선택하거나 플레이 준비 화면(`PnlPreparation`)에 진입할 때, 현재 씬에서 재생 중인 BGM/데모용 `AudioSource`를 실시간으로 탐색하여 곡 폴더의 OGG 파일(배틀 BGM과 같은 선택 규칙, `SongAudioFiles`)로 오디오 클립을 비동기 핫스왑(Hot-swap) 적용합니다.
* **Mobile Touch Mode & Mouse Bridge (모바일 터치 설정 복원 및 마우스/터치 브릿지) [NEW]** ✅
  * PC 스팀 빌드 내에 잠들어 있던 모바일 전용 입력 설정창(`PnlInputMobile`)을 완벽 복원하여 좌우/상하 분할 모드, 되돌리기(반전), 오토 피버 옵션을 실시간 제어합니다.
  * 인게임 배틀에서 마우스 좌/우 클릭 및 터치스크린 입력을 공중/지상 타격 및 점프 체공(롱노트 홀드)으로 실시간 변환 주입하며, PC 기본 키 매핑 간섭을 원천 차단하는 상호 배타적 필터링이 적용되었습니다.
  * **터치스크린 10접점 멀티터치 지원**: ROG Ally, 스팀덱, 서피스 등에서 두 손가락으로 공중/지상 동시 입력이 가능합니다. 레거시 `UnityEngine.Input`이 Windows 스탠드얼론에서 터치를 읽지 못하는 문제를 새 Input System 전환으로 해결했으며, Windows의 마우스 승격으로 인한 이중 판정도 차단합니다. (→ [MOBILE_TOUCH_AND_INPUT_GUIDE.md](docs/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md))
* **Hidden Unlock Guide (곡 선택창 히든 해금 조건 표시) [NEW]** ✅
  * 곡 선택창에서 히든이 있는 곡을 고르면 위쪽 탭 줄("기본 패키지 Q / 음악 팩 E") 바로 아래에 해금 조건을 한 줄로 띄웁니다. 예: `히든 해금: Master 버튼 여러 번 연타`
  * 게임에 들어 있는 해금 방식 데이터(`hideMusic`, 6.7.0 기준 119곡)만 씁니다. 정확한 횟수나 "특수 조건"의 내용은 데이터에 없어서 적지 않습니다. 공식 힌트 문구(수수께끼형)는 쓰지 않습니다.
  * 탭 줄을 찾지 못하면(게임 업데이트 등) 아티스트 이름 아래로 대신 표시합니다. 두 자리 모두 인게임에서 확인했습니다(6.7.0).
  * 끄고 켜기: `save custom key/config.txt`의 `히든해금표시=true/false`. 저장하면 약 1초 안에, 곡을 다시 고르지 않아도 반영됩니다. (`MelonPreferences.cfg`의 `EnableHiddenGuide`도 켜져 있어야 합니다)
* **UMPC Hardware Auto-Detection & Lag Optimization (UMPC 자동 감지 및 로그 레벨 렉 최적화) [v0.10.0]** ✅
  * ASUS ROG Ally, Valve Steam Deck, Lenovo Legion Go, AYANEO, GPD 등 핸드헬드 기기 및 배터리/내장 APU 환경을 시작 시 자동 감지합니다 (`DeviceDetector`).
  * UMPC 환경에서는 콘솔 출력 및 파일 I/O 부하로 인한 순간적인 프레임 드랍(스터터링)을 방지하기 위해 기본 로그 레벨을 `Error`로 대폭 낮춥니다. 모드의 모든 로그는 `ModLogger`를 단일 창구로 지나가며, 레벨에 미달하는 출력은 호출부에서 곧바로 차단됩니다.
  * `MelonPreferences.cfg`의 `LogLevel` 설정(`Auto`, `Silent`, `Error`, `Warning`, `Info`, `Verbose`)을 통해 사용자 맞춤 제어를 지원합니다. (→ [LOGGING_AND_TROUBLESHOOTING.md](docs/guides/LOGGING_AND_TROUBLESHOOTING.md))

* **Per-Difficulty BMS Charts (난이도별 독립 BMS 채보 지원) [v0.12.0]** ✅
  * `info.txt`에 `난이도1 bms: easy.bms`, `난이도2 bms: hard.bms`처럼 난이도별 채보를 지정할 수 있으며, 최고 기록과 판정 데이터도 난이도별 채보 해시(지문)를 기준으로 독립 분리 저장됩니다.
  * 숙주 곡에 없는 난이도(예: Master 없는 곡에서 Master 선택)로 진입 시에도 NRE 크래시 없이 안전하게 차트 틀을 자동 대체합니다. (→ [CUSTOM_CHART_GUIDE.md](docs/guides/CUSTOM_CHART_GUIDE.md))

* **Game Update Resilience & JIT Boundary Isolation (게임 업데이트 내성 및 JIT 경계 격리) [v0.12.1]** ✅
  * 전체 패치 타깃을 컴파일 검증형 `nameof(...)`로 전면 승격하여 게임 빌드 갱신 시 오타나 시그니처 변경을 빌드 타임에 감지합니다.
  * **다중 패치 부분 적용**: 패치 클래스 내 일부 대상이 게임 업데이트로 사라져도 살아남은 정상 대상만 개별 적용(`ApplySurvivingMethodPatches`)하여 모드 전체 무력화를 방지합니다 (동적 타깃 지원).
  * **진행바 세터 메서드 동적 폴백**: 컴파일러 생성 세터 메서드(`_MusicProgressInit_b__*`) 번호 변경에 대응하는 2단계 동적 리플렉션 탐색 훅을 탑재했습니다.
  * **JIT 경계 격리 (NoInlining)**: Il2Cpp 및 외부 SDK 호출부를 `NoInlining`으로 분리하여 누락 시에도 JIT 크래시 없이 상위 예외 처리가 작동하도록 격리했습니다.

* **Native Resource Lifecycle Management (장시간 플레이 네이티브 리소스 누수 방지) [v0.12.1]** ✅
  * 비디오 BGA 쿼드 오브젝트(`VideoBackgroundQuad`), 커버 이미지 LRU 캐시, Spine 스켈레톤 에셋, 은퇴 오디오 클립의 완벽한 Destroy 라이프사이클을 확립하여 3시간 이상의 장시간 플레이에서도 네이티브 메모리 누수를 원천 차단했습니다.

* **배틀 시작·진행바·BGA 싱크 [v0.14.2 ~ v0.15.2]** ✅
  * 커스텀 BGM은 레디·고 직후 주입하고 게임이 음악을 시작하는 순간(`FixedOffset`)에 재생해, 시작 순간의 어긋난 소리가 없습니다.
  * 진행바는 게임과 같은 시계(게임 시계 ÷ 커스텀 음원 길이)로 매 프레임 그려 곡이 끝나는 순간 정확히 가득 찹니다. 승리 배너 때 곡 꼬리를 끊지 않습니다.
  * BGA 영상은 BGM 위치에서 시작하고, 재생 속도를 살짝 조절해 오차를 평균 5~6ms로 유지합니다(0.5초 넘게 벗어날 때만 시크).

* **바닐라 복귀 보호 (`SaveSelectionGuard`) [v0.15.1]** ✅
  * 세이브의 '마지막 선택'이 커스텀 태그·앨범·곡이면 저장할 때만 바닐라 값으로 바꿔, 모드를 뺀 게임이 곡 선택 화면에서 멈추지 않습니다.

* **커스텀 태그 끄기 (`EnableCustomTag`) [v0.16.0]** ✅
  * `MelonPreferences.cfg`의 `EnableCustomTag=false`면 곡 선택창의 '실험 모드' 태그·가상 앨범·곡을 만들지 않습니다(게임을 새로 켜야 반영).

* **감사 6~36차 및 오프라인 오류 팝업 차단·수면 린 오토플레이 해제·공식 기믹 차트 `config.txt` 우회 [v0.16.1 ~ v0.17.25]** ✅
  * 공식 곡 물음표/퀴즈(`84-0`·`001101`·`001102`)·자동 타격(`000501`·`000502`) 기믹 차트에서는 `config.txt`의 플레이 보조 설정(오토플레이·강제퍼펙트·피버충전금지)을 우회해 공식 기믹이 순정대로 동작하도록 하고(`ChartGimmickOverrideState`, 커스텀 곡은 폴더 로직 유지), 오프라인 샌드박스 보라색 오류 팝업 원천 차단(`ShowText.ShowInfo*`)과 `오토플레이=false`일 때 수면 린 시작 시 강제 오토플레이 해제(`DBSkill.SetAutoPlay`)를 반영했습니다.
  * 36차 전수 감사로 노트 스킨 `DontUnloadUnusedAsset` VRAM 누수 경로, 공식 기믹 차트 강제퍼펙트/수면린/에이징커브 상호작용 버그, `NoInlining` JIT 격리 10곳, 미플레이 곡 기록 지문 계산 병목, Verbose 비활성 시 `FindObjectsOfTypeAll`·문자열 조립 비용 및 도구/문서 정합성을 일괄 보강했습니다.
  * `HwaSyncManager`·`BossPatch`·`GameMusicScenePreLoadEnemyPatch` `NoInlining` 격리 확대, `OffsetHookPatches`·`NoteAnimationSyncPatch`·`PnlMusicOverride` null 가드, `PnlStagePatch` 기능 게이트 정렬, `DiscordPresenceManager`·`MouseTouchBridgePatches`·진단 패치 Verbose/조기 반환 최적화 및 `release.ps1`·`check-code-reference.ps1`·`build.bat`·`scripts/*` 견고화·전 문서 정합성 동기화를 마쳤습니다.
  * ALL PERFECT 판정에 `Cool 0` 및 실제 정확도 100% 검증을 추가하고 `NoInlining`으로 격리했으며, `ForcePerfect` 중도 해제 시 사전 판정 테이블(`m_TimeNodeOrders`) 원본 복원, `JudgmentBar` 스킬/엘핀 자동 타격 제외 및 키 입력 시각(`gTouch.tickTime`) 반영, `MouseTouchBridgePatches` 단타 레인 판정·메뉴 BGM 배틀 진입 시 즉시 은퇴·`DLCVerify` Postfix·진행바 미탐색 0.5초 쿨다운을 적용했습니다.
  * 일본어 Shift-JIS BMS·`info.txt`가 CP949 확장 한글로 깨지던 인코딩 충돌을 문자군 점수로 해결하고(`TextFileDecoder`), 레디·고 연출 생략 설정에서도 `PnlReadyToggle.OnStageStart` 보조 훅과 정밀 지연 시크로 커스텀 BGM/BGA 싱크를 보장합니다. UMPC 멀티터치 슬롯 컨트롤 캐싱(초당 ~2,600회 IL2CPP 래퍼 할당 제거)과 승리 화면 체력바 탐색 차단으로 프레임 드랍 요인을 제거했습니다.
  * ALL PERFECT 판정(승리 배너·풀콤보 효과음 뮤트·기록 배지)을 한 곳으로 모으고, 게임 업데이트로 판정 수를 못 읽게 되면 AP로 오판하지 않습니다. 배틀 중 노트 스킨 파일을 바꿔도 화면의 노트가 깨지지 않고(옛 스킨은 씬 전환 때 해제), 배틀 진행바 갱신의 매 프레임 할당을 없앴으며 진행바 비활성 시에도 BGA 영상이 독립 재생됩니다.
  * 곡 선택 화면 진입 직후 ALL 태그 목록이 0곡으로 비던 버그(`RefreshStageDisplayMusics(-1)` 오차단)를 수정했습니다(`TagRefreshRules`).
  * BGA-BGM 동기화 정밀도를 강화하고(1ms 시작 시크, 15ms 데드밴드·게인 1.2, 일시정지 복귀 시 `playbackSpeed=1f` 복원 및 0.5초 쿨다운), 배틀 스트리밍 BGM에도 3초 은퇴 유예·지연 스윕을 적용하고 메뉴 BGM `UnityWebRequest` 중지 정리 및 Spine 스킨 하위 네이티브 리소스(`Material`/`Texture2D`/`SpineAtlasAsset`/`TextAsset`) 완전 해제로 장시간 플레이 크래시·VRAM 누수를 차단했습니다.
  * 배틀 중 BMS 수정 시 기존 최고 기록이 덮어써지던 지문 불일치 버그와 `config.txt` 파싱 실패 시 기본값 덮어쓰기 위험, 고스트 노트 `GameRestart` 알파 복원 불능, Verbose 모드 아이템 노트 `effect == null` NRE 등을 수정하고, `SteamApps.GetEarliestPurchaseUnixTime` 샌드박스 훅·`AlbumsInfo`/`MusicInfo` `m_MaskValue` 딕셔너리 분리·BGA 직결 푸시·고스트 알파 포인터 캐시·Base36 `#BPM0G~ZZ` 및 문서 링크/테스트 검증을 보강했습니다.
  * 패치 클래스 일부 실패 시 정적·동적 타깃 모두 메서드별 부분 복구, `Prepare()` 사전 판정 및 비활성·오프라인 샌드박스·진단 전용 훅 미설치, `NoInlining` JIT 경계 격리, 명시적 파라미터 시그니처로 게임·로더 업데이트 내성을 강화했습니다(MelonLoader 0.7.3 버전 경고 포함).
  * 채보를 교체할 때 옛 기록을 `record/archive/`에 채보 지문별로 자동 보관·복원하고(`RecordArchive`, 원자적 공유 복사), BMS·`info.txt`·`OFFLINE_SANDBOX.txt`를 BOM → UTF-8 → CP949 → Shift-JIS 순으로 판별해 읽으며(`TextFileDecoder`), 모든 런타임 파일 읽기를 `FileShare.ReadWrite | FileShare.Delete` 공유 모드로 통일했습니다.
  * 채보 주입·더블 판정·정렬·씬 프리로드·OnGUI 오버레이/판정바·체력바 스타일러·터치 입력·오프셋·스킨 주입 핫패스의 불필요한 문자열·박싱·IL2CPP 마샬링 할당을 제거하고, `tools/release.ps1`(PowerShell 5.1 stderr 격리 포함)과 `tools/check-code-reference.ps1`로 릴리즈·문서 정합성을 자동 검증합니다.

---
## ✅ Verified Results (검증된 실험 결과)

최신 실행 로그(`Latest.log`) 기준으로 아래 항목들이 정상 동작함이 확인되었습니다.

| 기능 | 상태 |
|---|---|
| 커스텀 태그(태그 인덱스 `1999`, 앨범 `1999-0`) 동적 주입 | ✅ 완료 |
| 커스텀 태그에 곡 바인딩 | ✅ 완료 |
| `m_MaxAlbumUid` 성능 최적화 패치 | ✅ 완료 |
| **`MusicInfo.GetLocal` & `DBConfigLocalALBUM` 로컬라이제이션 훅 (`LocalALBUMInfo` 반환)** | ✅ 완료 (v0.9.3) |
| **실험 앨범(커스텀 태그) 선택 시 곡 목록 미표시 버그 수정 및 동적 태그 주입** | ✅ 완료 (v0.9.3) |
| 곡 제목 실시간 변조 (`PnlStage`) | ✅ 완료 |
| 아티스트명 실시간 변조 (`PnlStage`) | ✅ 완료 |
| 준비 화면 텍스트 보강 변조 (`PnlPreparation`) | ✅ 완료 |
| `MusicInfo` 속성 쓰기 가능 여부 리플렉션 스캔 | ✅ 완료 |
| UID 단독 변조 한계 확인 및 정식 등록 방향 정리 | ✅ 완료 |
| 네이티브 훅 없는 인메모리 차트 재구성 | ✅ 완료 |
| **ALL PERFECT! 배너 동적 교체 및 폰트/외곽선 적용** | ✅ 완료 |
| **ModConfig 개별 기능 토글 제어 (`MelonPreferences.cfg`)** | ✅ 완료 (v0.9.3) |
| **인게임 키 입력 오버레이 (`InputOverlay`) & 판정바 (`JudgmentBar`) 표시** | ✅ 완료 |
| ~~`P`/`O` 핫키 기반 실시간 캐릭터/스킨 핫스왑 (`RealTimeSwapper`)~~ | 🗑️ 제거 (2026-09-25 바닐라 정식 도입) |
| **Spine 커스텀 스킨 런타임 텍스처/아틀라스 주입 (`Spine/`)** | ✅ 완료 |
| **오토 플레이(`AutoPlay`) 및 강제 올퍼펙트(`ForcePerfect`) 조작 패치** | ✅ 완료 |
| **오프라인 샌드박스 플래그 파일 제어** (시작 시 1회 읽음) | ✅ 완료 |
| **곡 선택 및 준비 화면 BGM 실시간 핫스왑 (곡 폴더 OGG)** | ✅ 완료 |
| **로컬 `cover.png` 기반 커스텀 곡 셀/디스크 앨범 아트 주입** | ✅ 완료 |
| **가상 곡 플레이 기록(정확도·스코어·최대 콤보·풀콤보) 로컬 JSON 저장 및 결과/기록 카드 표시** | ✅ 완료 |
| **모바일 전용 터치 조작 패널(`PnlInputMobile`) 복원 및 마우스/터치 배틀 입력 브릿지** | ✅ 완료 ([상세 문서](docs/guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md)) |
| **Discord Rich Presence (디스코드 프로필 곡명/상태 실시간 연동)** | ✅ 완료 ([상세 문서](docs/guides/DISCORD_RICH_PRESENCE.md)) |
| **UMPC 하드웨어 자동 감지 및 전역 로그 레벨 렉 최적화** | ✅ 완료 (v0.10.0, [상세 문서](docs/guides/LOGGING_AND_TROUBLESHOOTING.md)) |
| **난이도별 독립 BMS 채보(info.txt) 및 난이도별 플레이 기록 분리** | ✅ 완료 (v0.12.0) |
| **게임 업데이트 내성 강화 (nameof 전면 전환, 다중 패치 부분 적용, 세터 메서드 동적 폴백, JIT 격리)** | ✅ 완료 (v0.12.1) |
| **장시간 플레이 네이티브 리소스 누수 방지 (BGA 비디오 쿼드, 커버 LRU, 은퇴 클립 안전 해제)** | ✅ 완료 (v0.12.1) |


---

## 🔮 RoadMap (향후 계획)

* **완료**: 커스텀 태그 카테고리 동적 주입 및 곡 바인딩
* **완료**: 곡 제목·아티스트·레벨 디자이너 UI 실시간 변조
* **완료**: UID 단독 변조가 UI/`MusicInfo` 불일치를 만든다는 점 확인 및 정식 등록 방향 문서화
* **완료**: `1999-0` 같은 커스텀 UID가 `GetMusicInfoFromAll` 조회에서 주입한 `MusicInfo`로 돌아오도록 게임 DB 저장소에 등록
* **완료**: 오프라인 샌드박스 한글 플래그 파일 제어 (시작 시 적용, 바꾸면 재시작 필요)
* **완료**: `MusicButtonCell` 곡 셀 데이터 가로채기 성공 ➡️ 곡 셀 커버 주입 및 커스텀 앨범 정렬/순서 변경 구현
* **완료**: 커스텀 곡 선택 시 외부 BMS 파일로부터 노트를 실시간으로 읽어와 실제 플레이 가능한 커스텀 차트 로더 구현 (실시간 감시 및 핫 리로드 지원)
* **완료**: 곡 선택/준비 화면의 가상 곡 커스텀 BGM(.ogg) 실시간 핫스왑 로딩 구현
* **완료**: 로컬 `cover.png` 파일 디코딩 및 UID별 캐싱을 통한 커스텀 곡 셀/디스크 앨범 아트 동적 주입
* **완료**: 가상 곡 플레이 데이터(정확도·스코어·최대 콤보·풀콤보)를 순정 세이브 손상 없이 로컬 전용 JSON(`record/{곡 폴더 이름}_{난이도}.json`, 채보 지문으로 대조)으로 기록하고 결과창·기록 카드·곡 선택 화면에 표시 (등급/랭크 이미지 표시는 보류)
* **진행 중**: **특수 기믹 곡 신규 UID/NoteType 스캔 및 커스텀 BMS 매핑 확장**
  * `[OfficialSceneContext]` 미등록 노트 탐지기(`LogUnregisteredOriginalChartNotes`)를 통해 공식 기믹 곡들의 신규 노트 UID 및 NoteType(>17) 분석 진행 중.
  * **대상 대표 기믹 곡 목록:**
    - 🎵 `ペロペロ in the Universe` - 立秋 feat.ちょこ
    - 🎵 `Saishuu kichiku imouto Flandre-S` (최종귀축동생 플랑도르 S) - ビートまりお
    - 🎵 `Spider's Thread` (蜘蛛の糸) - kikuo×cosMo@Bousou-P feat.kagenui hana
    - 🎵 `喵斯摇 (feat. 春哥，渊神)` (Pero Shake) - DJ怪哥/DJ鹏哥
    - 🎵 `Ruler Of My Heart` (VIVINOS - 'Alien Stage Pt5') - STUDIO LICO
    - 🎵 `Nyan Cat` - daniwell
    - 🎵 `Cubibibibism（きゅびびびびずむ）` - 초절정 귀요미 천사 (Needy Streamer Overload)
  * **반영 계획:** 발견된 신규 특수 노트(Note Freeze, RGB Split glitch, Old TV CRT, Pixelate, Grayscale, Wave Shader, Quiz Question 등)를 BMS 파서 및 `#WAV` 매핑 테이블에 이식하여 커스텀 차트에서 기믹 노트로 완벽 사용할 수 있도록 정식 반영할 예정입니다.
* **진행 예정**: BMS 특정 채널 이벤트를 감지해 배경 블러, Fever 트리거 강제 작동 등 시네마틱 카메라/HUD 연출 확장
* **보류**: 커스텀 곡 대사(Dialog) 주입 — 동작하는 프로토타입까지 검증했으나 우선순위 조정으로 본체에서 제거했습니다. 훅 지점, 실측 스타일 값, 알려진 파싱 함정까지 [DIALOG_INJECTION.md](docs/experiments/DIALOG_INJECTION.md)에 보존해 두었습니다.
* **제거**: FavGirl 실시간 캐릭터/스킨 스왑 (`P`/`O` 핫키) — 2026년 9월 25일 업데이트로 바닐라에 정식 도입되어 모드가 필요 없어졌습니다. 마지막으로 포함된 코드는 커밋 `42440fb`에서 볼 수 있습니다.


### DLC 메타데이터 정리의 목적

가상 곡과 가상 앨범은 순정 객체를 얇게 복제하므로, 복제 원본의 `needPurchase`, `pay_ids` 같은 상품 식별 메타데이터까지 함께 상속될 수 있습니다. `CleanPurchaseProperties`는 **모드가 생성한 가상 복제본에서만** 이 상속 정보를 제거하여 커스텀 콘텐츠가 원본 DLC 상품으로 잘못 인식되는 것을 방지합니다. (게임 6.7.0 기준으로 이런 멤버는 앨범(`AlbumsInfo`)에만 있습니다. 곡 쪽에는 없어서 건너뛰고, 코드가 함께 찾는 `dlc`는 어디에도 없습니다.)

이 처리는 원본 곡/앨범 객체, 실제 DLC 소유권, 구매 상태 또는 정식 콘텐츠 잠금을 변경하기 위한 기능이 아닙니다.

단, `MemberwiseClone()`은 얕은 복사이므로 `m_MusicExInfo`, `m_AlbumExInfo` 같은 하위 객체가 원본과 같은 참조인지 반드시 확인해야 합니다. 공유 참조라면 하위 객체도 별도로 복제한 뒤 식별자를 정리해야 원본 메타데이터 변경을 확실히 방지할 수 있습니다.

---

## 📂 Directory Structure (폴더 구조)

```text
├── muse dash test/           # C# 모드 프로젝트 폴더
│   ├── Bms/                  # BMS 파서/렉서, WAV 코드 해석, 노트 매칭, 보스 스왑 플래너
│   ├── Core/                 # 하드웨어 감지, 로그 레벨 제어, 예외 격리, 터치 판독, 세션/기록 저장소, ModConfig 통합 설정
│   │   ├── AccuracyMath.cs   # 커스텀 곡 정확도 계산 순수 로직
│   │   ├── DeviceDetector.cs # UMPC/핸드헬드 하드웨어 자동 판별
│   │   ├── GameBgmSource.cs  # 배틀·메뉴 공용 게임 BGM AudioSource 단일 조회
│   │   ├── GameVersionCheck.cs # 시작 시 게임 버전·GameAssembly.dll 크기 검증 경고
│   │   ├── ModLogger.cs      # 모드 로그의 단일 창구 & 레벨 동적 제어
│   │   ├── ModConfig.cs      # MelonPreferences 기반 16개 개별 기능 및 LogLevel 제어
│   │   ├── SafeAccess.cs     # 진단/방어적 프로퍼티 조회 공통 예외 래퍼
│   │   ├── TextNormalizer.cs # 영문 축약형 공백 분리 자동 정규화
│   │   └── ...
│   ├── Integration/          # Discord RPC 연동
│   │   └── DiscordPresenceManager.cs
│   ├── Patches/              # Harmony 런타임 패치 (기능별 폴더, 규칙: docs/architecture/CODE_REFERENCE.md 12절)
│   │   ├── Infrastructure/   # 패치 설치기·헬스체크 (JIT 실패·대상 누락·Prepare 비활성 격리)
│   │   │   ├── PatchInstaller.cs
│   │   │   └── PatchHealthCheck*.cs
│   │   ├── Common/           # Il2Cpp 래퍼, 리플렉션 헬퍼
│   │   │   ├── AlbumsInfoWrapper.cs
│   │   │   ├── Il2CppWrapperBase.cs
│   │   │   ├── ModReflection.cs
│   │   │   └── MusicInfoWrapper.cs
│   │   ├── Chart/            # 커스텀 채보 주입 (인메모리 차트 수명 주기, BMS 주입, HitPoints 설치)
│   │   │   ├── DBStageInfoPatch.cs
│   │   │   ├── DBStageInfoExperimentChart*.cs
│   │   │   └── ExperimentHitPointInstaller*.cs
│   │   ├── Battle/           # 인게임 배틀
│   │   │   ├── StageBattleComponentPatch.cs # 배틀 수명 주기(로드·일시정지·종료)
│   │   │   ├── PnlBattleGameStartPatch.cs   # 배틀 시작: Discord·BGA 동기화·고스트 캐시
│   │   │   ├── Scene/        # 씬 전환·보스 스왑·크리스마스 강제·씬 스왑 노트 보호
│   │   │   │   ├── BossPatch*.cs
│   │   │   │   ├── ChristmasFestivalPatch.cs
│   │   │   │   ├── GameMusicScene*.cs
│   │   │   │   ├── NoteIdentityGuardPatch.cs
│   │   │   │   ├── SceneFlowPatch.cs
│   │   │   │   └── SceneDiagnosticLogger.cs / ScenePatchHelpers.cs
│   │   │   ├── Judge/        # 판정·정확도·ALL PERFECT·오토플레이·피버
│   │   │   │   ├── AccuracyCalculator.cs
│   │   │   │   ├── AllPerfectJudgePatch.cs
│   │   │   │   ├── AllPerfectSound.cs
│   │   │   │   ├── AutoPlayPatch.cs
│   │   │   │   ├── ChangeFeverValuePatch.cs
│   │   │   │   └── ForcePerfectPatch.cs
│   │   │   ├── Input/        # 마우스·터치 입력 브리지
│   │   │   │   └── MouseTouchBridgePatches.cs
│   │   │   ├── Notes/        # 고스트 노트 알파, 노트 애니메이션 시각 보정
│   │   │   │   ├── GhostNoteAlphaHold.cs
│   │   │   │   └── NoteAnimationSyncPatch.cs
│   │   │   ├── Hud/          # 진행바, 판정바, 키 입력 오버레이, 체력바
│   │   │   │   ├── HpMod/
│   │   │   │   ├── InputOverlay*.cs
│   │   │   │   ├── JudgmentBar.cs
│   │   │   │   └── ProgressBarPatch.cs
│   │   │   └── Result/       # 결과 화면 ALL PERFECT 배너
│   │   │       └── VictoryBannerPatch.cs
│   │   ├── Media/            # 커스텀 BGM·BGA·메뉴 미리듣기, 곡 리소스·매니페스트
│   │   │   ├── AudioManager_PlayBgm_Patch.cs
│   │   │   ├── AudioSource_SetClip_Patch.cs
│   │   │   ├── BattleStartSyncPatch.cs
│   │   │   ├── HwaBattleMediaController*.cs
│   │   │   ├── HwaManifest.cs / HwaManifestLoader.cs
│   │   │   ├── HwaMenuBgmController*.cs
│   │   │   ├── HwaResourceManager*.cs
│   │   │   └── HwaSyncManager.cs
│   │   ├── Menu/             # 메뉴 화면
│   │   │   ├── Home/         # 메인 메뉴 BGM 정지, 업데이트 안내 차단(항상 켜짐)
│   │   │   ├── Stage/        # 곡 선택/준비 화면, 기록·리포트 카드, 히든 해금 안내, 랭킹 Top 10
│   │   │   ├── Music/        # 곡 셀 커버·제목·태그, 미리듣기 진단
│   │   │   ├── Tags/         # 동적 가상 앨범/태그 이식 (+ Support/)
│   │   │   └── Setting/      # 모바일 입력 설정창(PnlInputMobile) 복원
│   │   ├── Save/             # 세이브 가상 데이터 클렌징 및 마지막 선택 바닐라 보호
│   │   │   ├── DataManagerSavePatch.cs
│   │   │   └── SaveSelectionGuard.cs
│   │   ├── Sandbox/          # 오프라인 샌드박스 (DLC 잠금 해제·검증 우회 토글, 공식 서버 요청 차단)
│   │   │   ├── OfflineCustomSandbox.cs
│   │   │   └── OfflineNetworkSandboxPatches.cs
│   │   ├── Skin/             # Spine 커스텀 스킨(캐릭터·노트) 주입
│   │   │   ├── CustomSkinInjector.cs
│   │   │   ├── NoteSkinInjector.cs / NoteSkinRules.cs
│   │   │   ├── SkinFolderRules.cs
│   │   │   ├── SkinInjectPatches.cs
│   │   │   └── SkinNameProbePatch.cs / SpineActionContract.cs
│   │   └── Diagnostics/      # 관찰·로그 전용 (게임 동작 불변): 오프셋, 키음 계측(F8), 결과·메뉴·랭킹 로그
│   │       ├── CollabEndTimeDumpPatches.cs
│   │       ├── DiscordManagerDebugPatches.cs
│   │       ├── GlobalOffsetDiagnostics.cs / HwaChartDiagnostics.cs
│   │       ├── KeysoundProbe*.cs
│   │       ├── OffsetHookPatches.cs
│   │       ├── PnlMenuDebugPatch.cs / PnlRankLoggingPatch.cs / PnlVictoryLoggingPatch.cs
│   │       └── QuizDiagnosticsPatches*.cs
│   ├── Properties/           # AssemblyInfo (어셈블리 메타데이터·버전; MelonInfo/MelonGame은 MainMod.cs)
│   ├── Resources/            # DLL 내장 리소스 (tag_icon.png)
│   ├── MainMod.cs            # MelonLoader 진입점 (MelonMod)
│   └── muse dash test.csproj # C# .NET 6.0 / Il2CppInterop 프로젝트 파일
│
├── docs/                     # 목적별로 분류된 실험/분석 한글 문서 (→ docs/README.md 목차)
│   ├── README.md             # 전체 문서 목차
│   ├── getting-started/      # 처음 읽는 문서
│   │   ├── MODDING_MINDSET.md          # 모딩에서 진짜 중요한 것
│   │   ├── ANALOGIES.md                # 비유로 이해하는 모드 구조
│   │   └── MODDING.md                  # 전체 모딩 빌드 및 연동 기초
│   ├── architecture/         # 시스템 구조와 코드 지도
│   │   ├── ARCHITECTURE.md             # 유지보수 지도 및 핵심 흐름 요약
│   │   ├── AUDIT_2026-11-14.md         # 전수 감사 결함·수정 누적 기록
│   │   ├── HANDOVER_NOTES.md           # 상세 설계 의도·실측 기록·막다른 길 모음
│   │   ├── MOD_SYSTEM_BLUEPRINT.md     # 통합 시스템 설계도 및 기술 명세서
│   │   ├── CODE_REFERENCE.md           # C# 패치 코드 상세 분석 참고서
│   │   └── CAST_AND_CUSTOM_TAG_GUIDE.md # 커스텀 태그 및 캐스트 제어 가이드
│   ├── archive/              # 과거 성능·코드 검토 스냅샷
│   ├── guides/               # 제작·설정·운영 가이드
│   │   ├── CHECKLIST.md                # 코드 변경·릴리즈 전 실수 방지 체크리스트
│   │   ├── CUSTOM_CHART_GUIDE.md       # 커스텀 차트 환경 가이드
│   │   ├── CUSTOM_SKIN_GUIDE.md        # Spine 캐릭터·노트 커스텀 스킨 가이드
│   │   ├── NOTE_REFERENCE.md           # 노트 사전 표 (타입·UID·프리팹·보스 동작)
│   │   ├── GIMMICK_NOTES.md            # 기믹 노트 45종 사전 (화면 연출·퀴즈 등)
│   │   ├── SCENE_CHANGE_NOTES.md       # 배경(씬) 전환 노트 작성법
│   │   ├── DT_RECOMMENDED_TABLE.md     # 노트 계열별 dt 권장표 및 보정 규칙
│   │   ├── BMS_PARSING.md              # BMS 채보 데이터 분석 및 파싱 명세
│   │   ├── MOBILE_TOUCH_AND_INPUT_GUIDE.md # 모바일 터치 복원 및 마우스/터치 브리지 명세
│   │   ├── OFFLINE_CUSTOM_SANDBOX_GUIDE.md # 오프라인 샌드박스 플래그 설정법
│   │   ├── DISCORD_RICH_PRESENCE.md    # 디스코드 리치 프레젠스 연동 명세
│   │   └── LOGGING_AND_TROUBLESHOOTING.md # 로그 분석 및 트러블슈팅 가이드
│   ├── experiments/          # 기능별 실험 기록 (총 20개 → docs/README.md)
│   │   ├── NOTE_EXPERIMENTS.md         # 커스텀 노트 실험법
│   │   ├── BOSS_EXPERIMENTS.md         # 실시간 보스 교환 기믹 가이드
│   │   ├── SCENE_BACKGROUND_SWAP.md    # 씬 배경 스왑 원리
│   │   └── UID_INJECTION.md            # 커스텀 UID 정식 등록 및 UI 선택 흐름 정리
│   ├── muse-dash-2/          # 차기작 대비 분석
│   │   ├── MUSE_DASH_2_SPECULATIVE_GUIDE.md # 뮤즈대시 2 대비 분석 가이드
│   │   └── MD2_TAG_RETARGET_MAP.md     # 태그 리타게팅 맵 분석
│   └── inferred_game_code/   # 디컴파일·실측 기반 게임 원본 코드 역추론
│
├── muse dash test.LogicTests/ # 게임 없이 순수 로직(BMS 파서 등)만 검증하는 테스트 프로젝트
│
├── SignatureDumper/          # 게임의 Il2Cpp 어셈블리를 시그니처 스텁 .cs로 덤프하는 도구 (결과는 gitignore된 Decompiled/)
├── scripts/                  # 진행도 초기화(reset_progress.bat), 씬 구조 조사(scene_survey.py)
├── tools/                    # 릴리즈 자동화(release.ps1), 코드 레퍼런스 대조(check-code-reference.ps1)
│
├── build.bat                 # MSBuild 자동 추적 및 모드 파일(DLL) 빌드/배포 스크립트
├── CHANGELOG.md              # 버전별 변경 이력 (tools/release.ps1 릴리즈 노트 원본)
├── run-logic-tests.bat       # BMS 로직 테스트 실행 스크립트
└── README.md                 # 본 프로젝트 소개 파일
```

---

## ⚙️ Configuration (모드 기능 설정)

게임을 1회 실행하면 Muse Dash 설치 디렉터리의 `UserData/MelonPreferences.cfg` 파일에 `[muse-dash-custom-chart-features]` 카테고리가 자동 생성됩니다. 각 항목을 `true`/`false`로 수정하여 기능을 개별 제어할 수 있습니다.

| 설정 키 (Entry) | 기본값 | 기능 설명 |
|---|---|---|
| `EnableCustomChart` | `true` | 커스텀 차트 로더, 인메모리 BMS 주입, 실험 차트 HitPoints 프리팹 설치 활성화 |
| `EnableCustomTag` | `true` | 곡 선택창에 '실험 모드' 커스텀 태그·가상 앨범·가상 곡 등록. 끄면 태그가 만들어지지 않아 곡 선택창이 바닐라와 같아집니다(게임을 새로 켜야 반영, 2026-11-21 실기 확인). `EnableCustomChart`를 꺼도 태그는 사라지지 않으니 따로 끄세요 |
| `EnableHiddenGuide` | `true` | 곡 선택창에 히든 해금 조건(예: Master 버튼 여러 번 연타) 표시. 게임 중에 끄고 켤 때는 `config.txt`의 `히든해금표시`를 쓰세요(둘 다 켜져 있어야 표시) |
| `EnableInputOverlay` | `true` | 인게임 실시간 키보드 입력 오버레이 HUD 표시 |
| `EnableJudgmentBar` | `true` | 화면 하단 판정 타임라인 시각화 그래프 UI 표시 |
| `EnableDiscordRPC` | `true` | Discord Rich Presence 실시간 상태 연동. 끄면 `DiscordPresenceManager` 전송과 `DiscordManagerDebugPatches` 상태 가로채기 훅이 모두 비활성화됩니다([상세](docs/guides/DISCORD_RICH_PRESENCE.md)) |
| `EnableHpTextMod` | `true` | 배틀 체력바 텍스트 워터마크 표시 |
| `EnableAPMod` | `true` | 올 퍼펙트 배너 및 결과 화면 처리. 끄면 ALL PERFECT 골드 배너 교체만 건너뛰며, 정확도 계산 오버라이드·스테이지 종료 표시·커스텀 곡 기록 저장은 이 값과 무관하게 동작합니다(배틀 미디어는 승리 배너에서 끊지 않고 `End`/`Exit`/`Release`에서 정지) |
| `EnableAllPerfectSound` | `true` | 올 퍼펙트 달성 시 기본 풀콤보 효과음(`sfx_full_combo`)을 뮤트하여 올 퍼펙트 배너 연출과 겹치지 않게 합니다 |
| `EnableAutoPlay` | `true` | 오토 플레이 패치 활성화 |
| `EnableForcePerfect` | `true` | All-Perfect 파라미터 모드 (강제 퍼펙트 판정) 활성화 |
| `EnableBattleMedia` | `true` | 배틀 커스텀 BGA 비디오/미디어 재생기 활성화 |
| `EnableSpineSkin` | `true` | Spine 커스텀 스킨 텍스처/아틀라스 런타임 주입 활성화 |
| `EnableMobileTouch` | `true` | 모바일 터치 조작 모드 및 마우스-터치 브릿지 기능 활성화. 실제로 동작하려면 `config.txt`의 `모바일터치조작=true`도 필요합니다(기본 `false`, 둘 다 켜져 있어야 함) |
| `EnableAgingCurve` | `true` | 에이징 커브 진단 재미 모드 훅 활성화. 실제로 결과 카드까지 표시하려면 `config.txt`의 `에이징커브진단=true`도 필요합니다(v0.17.12부터 기본 `false`) |
| `EnableQuizDiagnostics` | `false` | `84-0` 퀴즈 및 물음표 노트(`001101`/`001102`) 메서드 호출 흐름 진단 로그 출력(기본 `false`에서는 훅 미설치) |
| `EnableVerboseLog` | `false` | 진단 로그 상세 출력(`LogLevel`이 `Auto`일 때 Verbose로 올림). UMPC로 감지되면 `Auto`는 이 값과 무관하게 `Error`가 됩니다 |
| `ForceChristmas` | `false` | 공식 곡과 전역 `BattleHelper.isChristmas` 항목에 크리스마스 테마 배경·보스·노트 스킨 조건을 강제 적용 (커스텀 곡은 각 곡의 `info.txt` 설정이 우선) |
| `EnableFrameRateLock` | `true` | 수직동기화·목표 프레임을 아래 두 값으로 고정하고 **게임 '화면조정'과 같은 값으로 맞춥니다**(v0.18.0). 게임을 켤 때 이 값을 게임 설정에 써 넣어 설정 화면에도 그대로 보이고, 게임 화면에서 프레임·수직 동기화를 바꾸면 그 값이 이 파일에 저장됩니다. 게임이 프레임을 바꿔도(`FrameRateLimiter`의 60fps 상한 포함) 다시 씌웁니다. 끄면 게임 설정을 따릅니다(게임을 새로 켜야 반영) |
| `FrameRateLockVSync` | `true` | 고정할 때 수직동기화 켜기. 켜면 Unity가 목표 프레임 대신 **모니터 주사율**을 따릅니다(120Hz 화면이면 120fps, 60Hz 화면이면 60fps). 정확히 `LockedFrameRate`에 묶으려면 `false` |
| `LockedFrameRate` | `120` | 고정할 목표 프레임(fps). 0 이하는 제한 없음. 게임 화면 선택지는 60·120·240·제한 없음이며, 그 밖의 값(예: 144)은 적용은 되지만 화면에는 다른 값이 보입니다(시작 시 경고 1줄) |
| `LogLevel` | `Auto` | `Auto`, `Silent`, `Error`, `Warning`, `Info`, `Verbose` 중 하나. 자세한 동작은 [LOGGING_AND_TROUBLESHOOTING.md](docs/guides/LOGGING_AND_TROUBLESHOOTING.md) |

> 위 표의 `Enable*` 항목은 **MelonPreferences(기능 전체 스위치)** 이고, 게임 중 메모장으로 고쳐 저장하면 약 1초 안에 반영되는 **`save custom key/config.txt`**(키 오버레이·판정바·오토플레이·강제퍼펙트·피버충전금지·시네마·시네마소리(BGA 영상 소리, 기본 끔)·고스트 노트·공식곡에서도 크리스마스 적용하기·캐릭터 커스텀 스킨·모바일 터치·히든 해금 표시)는 별개입니다. 같은 기능에 스위치가 둘 있을 때는 **둘 다 켜져 있어야** 동작합니다(예: 판정바 = `EnableJudgmentBar` + `판정바표시`).

## ⚠️ 계정(온라인) 사용 시 주의

* **오토플레이(`오토플레이=true`), 강제 퍼펙트(`강제퍼펙트=true`), 피버 충전 금지(`피버충전금지=true`)는 커스텀 곡뿐 아니라 공식곡에도 적용됩니다.** 이 모드는 조작된 판정이 점수 업로드로 가는 길을 따로 막지 않고, 실제로 업로드되는지도 확인하지 않았습니다. 온라인 랭킹·계정에 영향을 줄 수 있으니, 이 기능을 쓰는 동안에는 인터넷을 끊거나 오프라인 상태로 플레이하세요.
* **오프라인 샌드박스(`OFFLINE_SANDBOX.txt`)를 켜면** 모든 DLC를 보유한 것처럼 응답하고 DLC 검증을 우회합니다. 서버의 구매 이력과 대조될 경우 계정·랭킹 제재를 받을 수 있다고 [샌드박스 가이드](docs/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md)도 경고합니다. 기본값은 꺼짐입니다.
* 커스텀 곡(`1999-*`)의 기록은 게임 세이브가 아니라 `record/` 폴더에 따로 저장되고, 세이브 직전에 가상 곡 항목을 걸러냅니다. 그렇더라도 세이브 파일은 백업해 두는 것을 권장합니다.

> **제거된 설정 (FavGirl)** — 실시간 캐릭터/스킨 스왑은 2026년 9월 25일 업데이트로 바닐라에 정식 도입되어 모드에서 뺐습니다.
> 이전 버전이 만든 아래 항목은 이제 아무 코드도 읽지 않으므로, 남아 있어도 무해하고 지워도 됩니다.
>
> * `MelonPreferences.cfg`의 `EnableRealTimeSwap` 키
> * `MelonPreferences.cfg`의 `[muse-dash-custom-chart]` 카테고리 (`favGirl`, `conditionalHideScoreDetails`)
> * 게임 폴더의 `skins/` 폴더 (`skins.txt`). Spine 커스텀 스킨용 `skin test/` 폴더와는 별개이니 헷갈리지 마세요.

---

## 🚀 Quick Start (빌드 및 적용)

### 준비물

* **MelonLoader가 설치된 Muse Dash**: 모드 프로젝트는 게임 폴더의 `MelonLoader\net6\*.dll`과 `MelonLoader\Il2CppAssemblies\*.dll`을 직접 참조합니다. 게임을 MelonLoader로 한 번 실행해 `Il2CppAssemblies`가 만들어져 있어야 합니다(문서·주석은 MelonLoader 0.7.3 기준).
* **.NET SDK**: 모드는 `net6.0` 대상에 C# 11(`LangVersion 11`)을 쓰므로 .NET 7 SDK 이상이 필요하고, 로직 테스트는 `net8.0`이라 **.NET 8 SDK 이상을 권장**합니다. `build.bat`은 추가로 Visual Studio의 MSBuild를 찾습니다(없으면 `dotnet build`를 쓰세요).
* **게임 경로 지정**: 기본값은 작성자 환경의 `H:\muse dash hwa`입니다. 다른 위치라면 아래 둘 중 하나로 알려 주세요.
  * `dotnet build`: `-p:GamePath="D:\Steam\steamapps\common\Muse Dash"`
  * `build.bat`: 실행 전에 환경변수 `GAME_PATH`를 설정 (`set GAME_PATH=D:\Steam\steamapps\common\Muse Dash`)

### 빌드

프로젝트 루트에 위치한 `build.bat`을 실행하면 시스템 내의 MSBuild를 자동으로 찾아 빌드를 수행한 뒤, 게임 경로의 `Mods` 폴더에 배포 및 유효성 검증까지 한 번에 완료해 줍니다. (`build.bat`에 `release`를 붙이면 Release 빌드, 끝에 `pause`가 있어 자동화에서는 멈춥니다.)

```powershell
# 수동 빌드 시 (게임 경로가 기본값이 아니면 -p:GamePath 추가)
dotnet build "muse dash test\muse dash test.csproj" --configuration Debug -p:GamePath="D:\Steam\steamapps\common\Muse Dash"
```

* **빌드 결과물**: `muse dash test/bin/Debug/net6.0/muse-dash-custom-chart.dll` (또는 Release 빌드 시 `bin/Release/net6.0/muse-dash-custom-chart.dll`)
* **적용 위치**: Muse Dash 설치 폴더의 `Mods/` 디렉터리. **`dotnet build`도 빌드가 끝나면 이 폴더로 자동 복사합니다**(csproj의 `DeployToMods`). 복사에 실패하면 `[AutoDeploy] Successfully deployed` 대신 `배포 실패` 경고가 찍힙니다. 그래도 빌드 후 폴더에 실제 파일이 있는지 눈으로 확인하세요([CHECKLIST.md](docs/guides/CHECKLIST.md)).
* `Mods/`에는 이 모드의 DLL이 **하나만** 있어야 합니다. MelonLoader는 폴더 안의 `.dll`을 전부 로드합니다.

---

## 🧪 로직 테스트

모드 본체는 IL2CPP 어셈블리(`Il2CppAssemblies`)를 참조하므로 게임 밖에서 로드할 수 없습니다.
대신 게임에 의존하지 않는 순수 로직(`Bms/` 전체, `HwaManifestLoader`, 오프셋 판정, `DBStageInfoExperimentChart.Schema`, `ScenePatchHelpers`, `Core/`의 `AccuracyMath`·`AgingCurveAnalyzer`·`AgingCurveModels`·`ForcePerfectRules`·`JudgmentBarRules`·`OfflineSandboxRules`·`CustomRecordStore.Serialization`·`PlayRecordMerge`·`RecordArchive`·`ChartFingerprint`·`CustomQuizQuestionParser`·`GameVersionCheck`·`LogFormatRules`·`TextFileDecoder`·`TextNormalizer`·`MusicDecimalText`·`SongAudioFiles`·`HiddenUnlockText`·`FileStampCache`·`AtomicFile`·`EmbeddedResource`·`FeatureGuard`·`CustomContentIds`·`SaveSelectionRules`·`TagRefreshRules`·`SafeAccess`·`UnlockAllMasterGuard`·`ModInfo`·`ModLogger`·`ModLogMessageHandler`, `Patches/Skin/`의 `NoteSkinRules`·`SkinFolderRules`)만 별도 테스트 프로젝트에 **소스 링크**해서 게임 없이 검증합니다. (현재 325개, 자체 러너라 `dotnet test`가 아니라 아래 명령으로 실행하며, GitHub Actions CI [`.github/workflows/logic-tests.yml`](.github/workflows/logic-tests.yml)에서 푸시/PR마다 실행됩니다.)

```powershell
.\run-logic-tests.bat
```

```powershell
# 특정 테스트만 실행 (이름 부분 일치)
.\run-logic-tests.bat BmsWavParser
```

* **검증 대상**: `BmsParser`(헤더/채널→레인/틱·시간 계산), `BmsWavParser`(UID `zzxxyy` → NoteType·보스 액션 매핑), `BmsDtTable`(권장 dt 표·보정 로그 포맷), `BmsBossSwapPlanner`(out→in 보스 교체), `BmsNoteMatcher`(홀드/샌드백 짝 매칭), `BmsChartSet`(난이도별 채보·숙주 대체), `AccuracyMath`, `CustomRecordStore.Serialization`, `GameVersionCheck`, `TextNormalizer`, `NoteSkinRules`/`SkinFolderRules` 등
* **외부 패키지 없음**: NuGet 의존성 없이 `dotnet run`만으로 동작하며, `MelonLogger`는 스텁으로 대체됩니다.

---

## 🤝 Contributors (기여자)

* **[화영왕 (Hwa-young-wang)](https://github.com/magjangin)** - Lead Modder / Admin
* **[지미니(안티그래비티) (Gemini/Antigravity)](https://gemini.google.com)** - AI Coding Assistant
* **[클로드 (Claude)](https://anthropic.com)** - AI Coding Assistant
* **[코덱스 (Codex)](https://openai.com)** - AI Coding Assistant
