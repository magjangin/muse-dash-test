[한국어](README.md) · [English](../docs-en/README.md) · [日本語](../docs-ja/README.md) · [简体中文](../docs-zh-CN/README.md)

# 📚 문서 목차 (Docs Index)

`muse-dash-custom-chart` 문서는 읽는 목적에 따라 아래 7개 폴더(`archive/` 과거 검토 보존분 포함)로 나뉘어 있습니다.
처음 왔다면 **getting-started → architecture → guides** 순서로 읽는 것을 권장합니다.

---

## 🚪 getting-started/ — 처음 읽는 문서

| 문서 | 내용 |
| --- | --- |
| [MODDING_MINDSET.md](getting-started/MODDING_MINDSET.md) | 모딩에서 진짜 중요한 것 (문법이 아니라 탐색·문제 해결) |
| [ANALOGIES.md](getting-started/ANALOGIES.md) | 비유로 이해하는 모드 구조 |
| [MODDING.md](getting-started/MODDING.md) | 실험 모드 전체 가이드 (빌드·연동 기초) |

## 🏛️ architecture/ — 시스템 구조와 코드 지도

| 문서 | 내용 |
| --- | --- |
| [ARCHITECTURE.md](architecture/ARCHITECTURE.md) | 유지보수 지도, 어디부터 읽어야 하는지 |
| [MOD_SYSTEM_BLUEPRINT.md](architecture/MOD_SYSTEM_BLUEPRINT.md) | 통합 시스템 설계도 및 기술 명세서 |
| [CODE_REFERENCE.md](architecture/CODE_REFERENCE.md) | C# 파일별 역할·클래스·흐름 레퍼런스 |
| [HANDOVER_NOTES.md](architecture/HANDOVER_NOTES.md) | 상세 설계 의도·실측 기록·막다른 길(Dead Ends) 모음 |
| [CAST_AND_CUSTOM_TAG_GUIDE.md](architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) | 유니버설 래퍼 패턴 및 커스텀 태그 동적 주입 구조 |
| [SPINE_STRUCTURE.md](architecture/SPINE_STRUCTURE.md) | 게임 전체 Spine 에셋·스켈레톤 구조 지도(909개 전수), 액션 계약, PMA·½ 좌표 실측, 2편 시사점, `tools/spine/` 사용법 |
| [AUDIT_2026-11-14.md](architecture/AUDIT_2026-11-14.md) | 안정화·전수 감사(1~25차) 누적 기록 |

## 📦 archive/ — 과거 검토 스냅샷 (보존용)

| 문서 | 내용 |
| --- | --- |
| [PERFORMANCE_REVIEW_2026-09-20.md](archive/PERFORMANCE_REVIEW_2026-09-20.md) | 전체 추적 파일 성능 검색, 병목 후보·실행 근거·검증 결과 (문서 끝에 후속 처리 상태 표 있음) |
| [PERFORMANCE_REVIEW_2026-10-25.md](archive/PERFORMANCE_REVIEW_2026-10-25.md) | 후속 검토: 지난 7개 항목 해결 확인, 꺼진 기능의 상시 입력 훅·미사용 씬 추적기 등 새 후보 |
| [CODE_REVIEW_2026-11-10.md](archive/CODE_REVIEW_2026-11-10.md) | 코드 검토: 준비 패널 탐색 굶김 버그, BGM 소스 참조 비교, 죽은 `GameBindings` 상수 정리, 축약형 교정 오탐 등 고친 것과 남긴 것 |
| [PERFORMANCE_REVIEW_2026-09-20_FILES.md](archive/PERFORMANCE_REVIEW_2026-09-20_FILES.md) | 위 검토의 파일 목록 스냅샷 (기준 커밋 시점 것이라 이후 삭제·이동된 파일은 백틱 표기) |

## 🛠️ guides/ — 제작·설정·운영 가이드

| 문서 | 내용 |
| --- | --- |
| [CUSTOM_CHART_GUIDE.md](guides/CUSTOM_CHART_GUIDE.md) | 커스텀 곡/차트/음원/BGA 제작 및 폴더 구성 |
| [BMS_PARSING.md](guides/BMS_PARSING.md) | BMS 파싱·매핑 규칙 및 셀 코드 사양 |
| [NOTE_REFERENCE.md](guides/NOTE_REFERENCE.md) | **노트 사전(표)** — NoteType·UID 계열·`yy` 코드·프리팹 이름·보스 동작 번호 |
| [GIMMICK_NOTES.md](guides/GIMMICK_NOTES.md) | **기믹 노트 사전** — 화면 연출·숨김·정지·자동 타격·퀴즈 45종의 번호별 연출과 BMS 작성 규칙 |
| [SCENE_CHANGE_NOTES.md](guides/SCENE_CHANGE_NOTES.md) | 곡 중간에 배경을 바꾸는 `0004yy` 노트 작성법과 `ibms_id` 표 |
| [DT_RECOMMENDED_TABLE.md](guides/DT_RECOMMENDED_TABLE.md) | 노트 dt 권장표, 차터 허용 범위, info.txt `dt를 권장 표로 고치기` 옵션 |
| [OFFLINE_CUSTOM_SANDBOX_GUIDE.md](guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) | 오프라인 샌드박스 구성 및 플래그 설정 |
| [DISCORD_RICH_PRESENCE.md](guides/DISCORD_RICH_PRESENCE.md) | 디스코드 리치 프레젠스 연동 명세 |
| [LOGGING_AND_TROUBLESHOOTING.md](guides/LOGGING_AND_TROUBLESHOOTING.md) | 로그 읽는 법과 문제 해결 순서 |
| [MOBILE_TOUCH_AND_INPUT_GUIDE.md](guides/MOBILE_TOUCH_AND_INPUT_GUIDE.md) | 모바일 터치 설정창 복원 및 인게임 마우스/터치 브릿지 명세 |
| [CUSTOM_SKIN_GUIDE.md](guides/CUSTOM_SKIN_GUIDE.md) | 캐릭터·노트 Spine 스킨 제작법과 **배율 관행**(스킨 파일 ½ 좌표 ↔ 모드 원본 scale × 2), 파일 배치·애니메이션 이름·로그 확인 |
| [CHECKLIST.md](guides/CHECKLIST.md) | 변경·릴리즈 전 검토 체크리스트 (실제 사고 지점만 수록) |

## 🧪 experiments/ — 기능별 실험 기록

| 문서 | 내용 |
| --- | --- |
| [NOTE_EXPERIMENTS.md](experiments/NOTE_EXPERIMENTS.md) | `ExperimentNotes` 배열로 노트를 만들어 보는 실험법 |
| [BOSS_EXPERIMENTS.md](experiments/BOSS_EXPERIMENTS.md) | 보스 액션 트리거와 보스 프리팹 교체 |
| [SCENE_BACKGROUND_SWAP.md](experiments/SCENE_BACKGROUND_SWAP.md) | 배경만 바꾸고 노트 정체는 유지하는 씬 스왑 원리 |
| [UID_INJECTION.md](experiments/UID_INJECTION.md) | 가상 곡 UID 등록 초기 설계·탐색 메모 |
| [DIALOG_INJECTION.md](experiments/DIALOG_INJECTION.md) | 커스텀 곡 대사(Dialog) 주입 설계 및 실측 기록 (보류) |
| [GHOST_NOTE_ALPHA_HOLD.md](experiments/GHOST_NOTE_ALPHA_HOLD.md) | 고스트 노트가 사라지지 않게 하는 Spine 알파 키 재작성 원리와 캐시 무효화(포인터 키) 해결 기록 |
| [NOTE_SPEED_DT.md](experiments/NOTE_SPEED_DT.md) | 노트 속도별 dt 실측 — uid `yy`의 속도 자리와 Spine 등장 애니메이션 길이(프레임/30) |
| [HOLD_BAR_LENGTH_DT.md](experiments/HOLD_BAR_LENGTH_DT.md) | 노트 계열별 최종 dt 표(전 계열 실기 확정), 홀드 막대 길이와 dt가 어긋나 꼬리가 일찍 지나가던 문제의 원인·해결 |
| [ARKNIGHTS_SCENE_INTRO.md](experiments/ARKNIGHTS_SCENE_INTRO.md) | 명일방주 곡의 `OPERATION 0-2` 인트로 카드 로직(곡 uid → 작전 번호 표, 앨범으로 켜짐), 커스텀 곡에서의 예상 동작 (조사만) |
| [CHARACTER_SKILL_LOGIC.md](experiments/CHARACTER_SKILL_LOGIC.md) | 캐릭터·엘핀 스킬이 `BattleProperty`에 넣는 값 전체 표, 어린 악마 마리쟈 체력 감소 경로 |
| [JUDGMENT_BAR_TIMING.md](experiments/JUDGMENT_BAR_TIMING.md) | 판정바 오차 계산을 REA로 게임 판정 로직과 대조한 점검 기록(시계는 같음, 읽는 시점·색 기준 차이) |
| [NOTE_SKIN_INJECTION.md](experiments/NOTE_SKIN_INJECTION.md) | 노트 Spine 스킨 교체 가능성: 노트 생성 경로(`PreloadGameObject` → `Init`), 프리팹별 액션 계약(애니메이션 이름) 표, 원본 에셋 형식(바이너리 `.skel`, scale 0.005, 공용 아틀라스), `skin test/note/{스켈레톤 이름}/` 주입 구현 (2026-11-11 씬 04 실기 확인) |
| [CUSTOM_BACKGROUND_FEASIBILITY.md](experiments/CUSTOM_BACKGROUND_FEASIBILITY.md) | 커스텀 전투 배경 가능성(scene_10 기준, scene_12 배경 Spine 19개·명일방주 씬 이스터에그 포함): `InitSceneObject` 단일 생성 경로, `CryptonSceneHandler`의 miku/rin_len 변형 선택, 레이어 구조(SpriteRenderer + 신형 `Scrollable` 스크롤, 반복 간격·속도 표), 스프라이트 커브 없음 확인, 스프라이트 교체/레이어 추가/완전 커스텀 씬 3안, 로비 배경 테마 경로 (조사만) |
| [SCENE04_CUSTOM_BACKGROUND_TEST.md](experiments/SCENE04_CUSTOM_BACKGROUND_TEST.md) | scene_04 배경 스프라이트를 이름 같은 PNG로 교체한 실측(A안): 로그 332/660 교체, `[ERROR]` 0, 육안 확인, 숨김·틴트·외곽선 실패 기록 |
| [CUSTOM_BACKGROUND_OTHER_SCENES.md](experiments/CUSTOM_BACKGROUND_OTHER_SCENES.md) | 커스텀 배경 가능성: scene_10 외 나머지 씬(01~09·11·touhou_black, `_cy`/`_fool`/`dave`/`common` 번들) 번들 전수 조사: 전 씬 스프라이트 교체 커브 0, 01~09 구형 Animator 스크롤 vs 10~12 신형 Scrollable, 씬별 Spine·변형·큰 스프라이트 표, scene_11이 scene_10 그림 재사용(52/53), 시작점 후보 04·touhou_black (조사만, `scripts/scene_survey.py`) |
| [NOTE_COLOR_TINTING.md](experiments/NOTE_COLOR_TINTING.md) | 노트 종류별 색조(Tint) 변조 가능성 실측 (참고용 코드, 현재 모드에는 포함되지 않음) |
| [HIDDEN_SHEET_LOGIC.md](experiments/HIDDEN_SHEET_LOGIC.md) | 숨겨진 채보 발동 방식(자켓 길게 누르기·연타·난이도 전환 순서·날짜), 안내 팝업/팁 시스템(mopemope 빨간 글씨 이스터에그 포함) 및 플레이 시 _map4 교체 경로 ISIL 판독 (조사만) |
| [CHARACTER_SKILL_IDEAS.md](experiments/CHARACTER_SKILL_IDEAS.md) | 불량소녀 린·라봇-233 횟수 999, 유메 톱니 부수기 아이디어와 ISIL·실측 기록 (보류, 코드는 로컬 브랜치에만) |
| [ACHIEVEMENT_CARD_LOGIC.md](experiments/ACHIEVEMENT_CARD_LOGIC.md) | 업적·프로필 카드 데이터 및 표시 경로 분석 |
| [CUSTOM_ROLE_SLOT_EXPERIMENT.md](experiments/CUSTOM_ROLE_SLOT_EXPERIMENT.md) | 커스텀 캐릭터 슬롯 확장 가능성 조사 및 실험 메모 |

## 🔮 muse-dash-2/ — 차기작 대비 분석

| 문서 | 내용 |
| --- | --- |
| [MUSE_DASH_2_SPECULATIVE_GUIDE.md](muse-dash-2/MUSE_DASH_2_SPECULATIVE_GUIDE.md) | 뮤즈 대시 2 모딩 선행 가이드 및 ILSpy 검색 전략 |
| [MD2_TAG_RETARGET_MAP.md](muse-dash-2/MD2_TAG_RETARGET_MAP.md) | 태그/카테고리 시스템 MD2 재타깃팅 대조 지도 |

## 🔍 inferred_game_code/ — 게임 원본 코드 역추론

게임 내부 클래스를 다룬 문서 모음입니다. **`CollabExpiration_Reconstruction.md`만 실제 게임에서 실측한 기록**이고, 나머지 5개(`DBStageInfo`, `GameMusicScene`, `NoteController`, `SaveDataManager`, `StageBattleComponent`)는 패치 코드에서 짐작해 쓴 **의사코드(추측)** 입니다. 근거로 삼기 전에 [inferred_game_code/README.md](inferred_game_code/README.md)의 안내를 먼저 읽으세요.

| 문서 | 성격 |
| --- | --- |
| [CollabExpiration_Reconstruction.md](inferred_game_code/CollabExpiration_Reconstruction.md) | 실측 (콜라보 종료일 판정) |
| [DBStageInfo](inferred_game_code/DBStageInfo_Reconstruction.md) · [GameMusicScene](inferred_game_code/GameMusicScene_Reconstruction.md) · [NoteController](inferred_game_code/NoteController_Reconstruction.md) · [SaveDataManager](inferred_game_code/SaveDataManager_Reconstruction.md) · [StageBattleComponent](inferred_game_code/StageBattleComponent_Reconstruction.md) | 추측 의사코드 |
