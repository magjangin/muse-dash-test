[한국어](SPINE_STRUCTURE.md) · [English](../../docs-en/architecture/SPINE_STRUCTURE.md) · [日本語](../../docs-ja/architecture/SPINE_STRUCTURE.md) · [简体中文](../../docs-zh-CN/architecture/SPINE_STRUCTURE.md)

# Spine 구조 지도 (Muse Dash 6.7.0)

> 2026-12-05 정적 분석. 게임을 실행하지 않고 `H:\muse dash hwa\MuseDash_Data` 전체(파일 5,224개: 번들 5,219 + `.assets` 등)를
> UnityPy로 읽고, 나온 `.skel` 909개를 직접 만든 Spine 3.8 바이너리 해부기(`tools/spine/skel38.py`)로 모두 풀었습니다.
> 909개 전부 **끝 바이트까지 정확히 읽혀** 파서 오류는 0입니다. 다시 재는 법은 [10장](#10-다시-재는-법-toolsspine).
>
> 커스텀 스킨 제작법은 [CUSTOM_SKIN_GUIDE.md](../guides/CUSTOM_SKIN_GUIDE.md), 노트 주입 경로는
> [NOTE_SKIN_INJECTION.md](../experiments/NOTE_SKIN_INJECTION.md)에 있습니다. 이 문서는 그 밑에 깔린 **에셋과 런타임의 구조**를 적습니다.

## 0. 한눈에

| 항목 | 값 |
| --- | --- |
| Spine 데이터 버전 | **3.8.99** (908개). 예외 1개: `welcome_11`의 `welcome11.skel`만 3.8.90 |
| 런타임 | spine-unity 3.8 (`Il2Cppspine-unity`), 셰이더 `Spine/Skeleton`·`Spine/Skeleton Tint`·`Spine/SkeletonGraphic` |
| 스켈레톤 형식 | 전부 **바이너리 `.skel`** (게임 안에 JSON 스켈레톤 없음) |
| 텍스처 알파 | **알파 미리 곱하기(PMA)**. 머티리얼 `_StraightAlphaInput = 0`, 픽셀 검사도 PMA |
| 기본 배율 | `SkeletonDataAsset.scale` **0.005** (배틀·노트·승리/패배·엘핀). 예외는 3장 |
| 객체 수 | `SkeletonDataAsset` 967, `SpineAtlasAsset` 616, `SkeletonAnimation` 2,450, `SkeletonGraphic` 186, `SkeletonMecanim` 104 |
| 게임 래퍼 | `SpineActionController` 2,405개 (배틀의 거의 모든 Spine 오브젝트에 붙음), 노트 잡기용 `BoneFollower` 1,584개 |

`SkeletonDataAsset`(967)이 `.skel`(909)보다 많은 것은 **같은 `.skel`을 다른 아틀라스로 한 번 더 쓰는 에셋**이 있어서입니다
(동시치기 분신 `*_ghost_SkeletonData`가 대표적. 4장).

## 1. 세 가지 그리기 방식

게임은 Spine을 세 컴포넌트로 그립니다. 어느 것이냐에 따라 스킨을 바꾸는 방법이 달라집니다.

| 컴포넌트 | 어디에 | 애니메이션을 누가 돌리나 | 쓰는 곳 |
| --- | --- | --- | --- |
| `SkeletonAnimation` | 월드(배틀 화면) | 게임 코드(`SpineActionController.PlayByKey` → `AnimationState`) | 배틀 캐릭터·노트·보스, 홈 배경, 웰컴 연출 |
| `SkeletonMecanim` | 월드/UI 아래 | Unity `Animator` 컨트롤러(`*_Controller`) | 홈 화면 캐릭터(`*_main_show`), 엘핀, 콤보 연출(`fx_combo_*`), 상점 광고판 |
| `SkeletonGraphic` | UI 캔버스 | 시작 애니메이션 반복(`standby` 등) 또는 UI 스크립트 | 결과 화면 승리/패배, DLC 상점, 웰컴, 엘핀 UI 표시 |

**모드가 지금 다루는 것은 `SkeletonAnimation`뿐입니다**(캐릭터·노트 스킨, `SpineActionController.Init` Postfix).
`SkeletonMecanim`은 애니메이션 이름이 Animator 클립과 연결되어 있고, `SkeletonGraphic`은 머티리얼이 UI 전용(`SkeletonGraphicDefault`)이라
같은 주입기를 그대로 쓰지 못합니다(9장).

## 2. 에셋이 어디 있나 (번들 분류)

`.skel`이 들어 있는 번들은 272개입니다. 번들 이름(해시 앞부분) 기준 분류:

| 분류 | 번들 이름 | `.skel` 수 | 컴포넌트 | 비고 |
| --- | --- | --- | --- | --- |
| 노트·보스 | `gamescene_01`~`12_assets_all` | 475 | `SkeletonAnimation` | 씬마다 38~60개. 일반 노트는 씬 공용 아틀라스(`s05_atlas` 등) |
| 노트 변형 | `gamescene_NN_fool`·`_cy` 등 | 0 | `SkeletonAnimation` | 스켈레톤 없이 **본 번들의 `SkeletonDataAsset`을 외부 참조**하는 프리팹만 있음 |
| 공용 노트 | `gamescene_common` | 5 | `SkeletonAnimation`·`SkeletonGraphic` | 하트(`0002_hp`)·음표(`0003_score`)·벽(`0011_wall`)·동방 아이템 |
| 캐릭터 배틀 | `char_N_이름_battle` | 85 | `SkeletonAnimation` | 4장 |
| 캐릭터 홈 | `char_N_이름_main` | 72 | `SkeletonMecanim` | `*_main_show`, **scale 0.5** |
| 캐릭터 승리 | `char_N_이름_victory` | 59 | `SkeletonGraphic` (일부 Mecanim) | `standby` 반복 |
| 캐릭터 패배 | `char_N_이름_fail` | 52 | `SkeletonGraphic` (일부 Mecanim) | `standby` 반복 |
| 캐릭터 공용 | `char_N_common`, `char_common_battle` | 15 | — | 그림자 `char_N_shadow`, 고양이 그림자 `char_0_shadow_cat` |
| 엘핀 | `elfin_*` | 16 | `SkeletonMecanim` + `SkeletonGraphic` | 같은 SkeletonData 하나를 두 컴포넌트가 함께 씀 |
| 웰컴(접속 연출) | `welcome_01`~`42` | 57 | 셋 다 | 오디오 이벤트를 가진 스켈레톤이 많음(5장) |
| 홈 배경 | `pnlhome`, `pnlhome&navigation` | 17 | `SkeletonAnimation`·`SkeletonGraphic` | 오션월드 배경 scale 0.5 |
| DLC 상점 | `pnldlc` | 9 | `SkeletonGraphic` | 로고·별·번개 등 scale 0.01 |
| 곡 선택 광고판 | `pnlstage` | 8 | `SkeletonMecanim` | `advertising_*`, 미쿠 로고 |
| 회사 로고 | `pnlwelcomecommon` | 6 | — | peropero/hasuhasu 로고 |
| 콤보 연출 | `gamemain` | 5 | `SkeletonMecanim` | `fx_combo_0/1/2`(+동방 블랙판) |
| 데이브 콜라보 | `gamescene_dave`, `spi_*`(물고기 19종) | 28 | `SkeletonAnimation` | 물고기 scale 0.01 |

**1편 앨범 커버는 Spine이 아닙니다.** 이름에 `cover`·`album`·`jacket`이 든 `SkeletonDataAsset`은 하나도 없고,
곡 선택 번들(`pnlstage`)의 Spine은 광고판(`advertising_*`)과 미쿠 로고(`miku_buy_LOGO`, `miku_name`)뿐입니다.

## 3. 배율(`SkeletonDataAsset.scale`)

| 값 | 어디 |
| --- | --- |
| **0.005** | 배틀 캐릭터·그림자·분신, 노트·보스, 승리/패배 화면, 엘핀, 웰컴 대부분 |
| 0.5 | 홈 화면 캐릭터 `*_main_show`, 홈 오션월드 배경(`main_bg_OceanWorld_*`) |
| 0.01 | DLC 상점 장식(`logo`, `star`, `wing`, `lightning`), 데이브 물고기(`spi_*`), 일부 홈 대화 효과 |

0.5·0.01 쪽은 부모 트랜스폼 배율이 다른 것으로 보입니다(미확인). 스킨을 만들 때는 **바꿀 원본 에셋의 scale을 읽어** 쓰는
지금 방식(`NoteSkinRules.RuntimeScale`)을 지키면 됩니다.

## 4. 캐릭터 한 명의 구성 (`char_1_rock` 베이스 린 예)

| 번들 | 스켈레톤 | 뼈 / 슬롯 / 애니 | 그리는 것 |
| --- | --- | --- | --- |
| `char_1_common` | `char_1_shadow` | 4 / 1 / 22 | 배틀 그림자 (`rock_girl_battle_shadow`) |
| `char_1_rock_battle` | `char_1_rock` | 44 / 25 / 30 | 본체 `rock_girl_battle`, 분신 `rock_girl_battle_ghost` |
| 〃 | `char_1_rock_cat` | 3 / 23 / 31 | 고양이 모습 `_cat`, `_cat_ghost` |
| `char_1_rock_main` | `1_rock_main_show` | 126 / 64 / 15 | 홈 화면 (`SkeletonMecanim`, scale 0.5) |
| `char_1_rock_victory` | `1_rock_victory` (+`_hexie`) | 108 / 48 / 1 | 승리 화면 (`SkeletonGraphic`) |
| `char_1_rock_fail` | `char_1_rock_fail` | 70 / 29 / 2 | 패배 화면, 스킨 `default`·`rock` |

변형 규칙:

- **분신 `_ghost`**: 본체와 **같은 `.skel`·같은 `.atlas`** 를 쓰되 `SpineAtlasAsset`을 따로 두고 머티리얼만 전용 셰이더(`char_N_*_ghost_Material`)로 바꿉니다.
  그래서 `SkeletonDataAsset`만 하나 더 있습니다. 모드가 분신 캐시를 따로 두는 이유입니다([HANDOVER_NOTES.md](HANDOVER_NOTES.md) 1절).
- **고양이 `_cat`**: 뼈 3개(`root`, `body_X`, `body_Y`)에 **동작마다 슬롯 하나**(`run`, `jump`, `perfect1`…`perfect4`, `hurt`, `die` 등 23개)를 두고
  애니메이션이 해당 슬롯만 켜는 **그림 교체식**입니다. 뼈 애니메이션 스킨 방식으로는 바꾸기 어렵습니다.
- **심의판 `hexie`**: 별도 스켈레톤(`*_hexie.skel`, 오브젝트 이름 `review`)이거나, 한 스켈레톤 안의 스킨 `hexie`/`origin`
  (`char_1_bunny`, `char_3_evil`, `char_3_magic`, `char_3_maid` 배틀)으로 나뉩니다. 배틀 프리팹의 `initialSkinName`이 `origin`인 것이 이것입니다.
- **머슬 `_muscle` / `musclerin`·`muscleburo`·`musclemarija`**: 별도 캐릭터 스켈레톤. 후자 셋은 애니메이션 12개(`in`, `run`, `road_hit_*`, `face_1~3`)뿐인 단순판입니다.
- **동방 블랙**: `*_Material_touhou_black` 머티리얼과 `SkeletonRendererCustomMaterials`(531개)로 덮어씁니다(스켈레톤은 그대로).

## 5. 스켈레톤 내부 (909개 전수)

| 항목 | 값 |
| --- | --- |
| 첨부물 종류 | region 27,416 · mesh 19,383(그중 가중치 메시 15,643) · clipping 604 · linkedmesh 420 · path 40 |
| 제약 | IK가 있는 스켈레톤 148개, transform 52개, path 16개 |
| 스킨 | 대부분 `default` 하나. 2개 이상은 75개(심의판 `hexie`/`origin`, 레이서 `Mad`/`Normal`, 몸통이 스킨에만 있는 노트 `0301`·`0307` 등) |
| 블렌드 | 슬롯 기준 normal 38,572 · additive 453 · multiply 91 · screen 69 |
| 틴트 블랙(어두운 색) | 슬롯에 dark color가 있는 스켈레톤 144개, two-color 타임라인을 쓰는 것 120개 → 머티리얼이 `Spine/Skeleton Tint`인 이유 |
| 메시 변형(deform) | 애니메이션에 deform 키가 있는 스켈레톤 428개 |
| 그리기 순서 키 | 488개 |
| 에디터 정보(nonessential) | 포함 623개 / 없음 286개. 포함된 것의 FPS는 30(619개), 60(4개) |

**Spine 이벤트는 배틀 로직에 거의 안 씁니다.** 이벤트가 있는 스켈레톤은 30개이고, 배틀 쪽은 `char_1_racer`(`BoomMusic`, `ScreenShakes`)와
노트 `0301`(`0301_portal`) 둘뿐입니다. 나머지는 웰컴·홈·승리 연출용이며 13개는 오디오 경로(`*.mp3`/`*.ogg`)를 이벤트에 담고 있습니다.
배틀 판정 타이밍은 Spine 이벤트가 아니라 게임의 `SkeletActionData.actionEventIdx`(6장)와 노트 데이터가 정합니다.

## 6. 애니메이션 계약

### 6.1 캐릭터: 액션 키 → 애니메이션

배틀 캐릭터 프리팹의 `SpineActionController.actionData`(`SkeletActionData[]`)는 **게임이 부르는 키 → 애니메이션 목록** 표입니다.
키 이름 27개는 캐릭터 공통입니다(`char_run`, `in`, `char_hurt`, `char_jump_hurt`, `char_die`, `char_press`, `char_atk_miss`, `char_atk_g`, `char_atk_p`,
`char_jump`, `char_jumphit`, `char_jumphit_great`, `char_downhit`, `char_downpress`, `char_uphit`, `char_uppress_start`, `char_uppress`, `char_uppress_end`,
`char_uppress_hurt`, `char_big_press`, `char_bighit`, `char_up_press_s`, `char_down_press_s`, `char_up_press_s2b`, `char_down_press_s2b`,
`char_up_press_b2s`, `char_down_press_b2s`). 마리사만 `char_fly`가 더 있습니다(`rock`·`marisa`·`bloodheir`·`rin` 비교).

`SkeletActionData` 필드: `name`(키), `actionIdx`(애니메이션 이름 배열), `isRandomSequence`(배열에서 무작위 하나: `char_atk_p` → `road_hit_perfect_1~4`),
`isEndLoop`(마지막 것을 반복), `protectLevel`/`isSelfProtect`(더 낮은 동작이 끊지 못하게), `actionEventIdx`(애니메이션마다 게임 쪽 이벤트 번호, 값 0·4·6·7·10 관찰, 의미 미확인).

**캐릭터마다 다른 것은 오른쪽 애니메이션 이름입니다.** 예: 베이스 린은 `in` 애니메이션이 없어 키 `in` → `run`, `up_hit`이 없어 `char_uphit` → `air_hit_perfect_4`.
같은 캐릭터의 고양이 모습은 `in` → `in`, `char_uphit` → `up_hit`입니다.

애니메이션 이름 세트는 두 세대로 나뉩니다.

- **1세대 30개** (`rock`, `rampage`, `bunny`, `santa`, `sleepy`, `worker`, `jk`, `joker`, `pilot`, `robot`, `zombie`, `black`, `evil`, `magic`, `maid`, `violin`, `yume`, `neko`):
  `run` `standby` `jump` `jump_hurt` `hurt` `die` `press` `up_press_hit` `down_hit` `down_press_hit` `double_hit_1~2`
  `road_hit_perfect_1~4` `road_hit_great_1~3` `road_hit_miss` `air_hit_perfect_1~4` `air_hit_great_1~3` `air_hit_hurt` `air_press_end` `air_press_hurt`
- **2세대**: 1세대에서 `standby`를 빼고 `in`·`up_hit`을 더함 (`pirate`, `racer`, `thief`, `diver`, `exorcist`, `dancer`, `sister`, `spectre`, `miku`, 고양이 모습 전부 등).
  여기에 캐릭터 고유 동작이 붙습니다: 올라 `*_bug`, 블러드에어 `*_big`·`big_small`·`small_big`, 아미야 `*_fever_*`, 레이무·마리사 `air_die`·`fever`·`jump_to_down`,
  린·렌 `*_cheer_*`(타격 절반을 응원 동작으로 대체), W `*_perfect_5`, 클리어 `hit_miss`, 레전드 부로는 `*_perfect_4` 없음, 경주마는 22개 축약판.

모드의 캐릭터 스킨은 원본과 같은 애니메이션 이름을 전부 갖고 있습니다(5종 확인, 8장).
캐릭터 스킨에도 노트처럼 계약 검사를 넣으려면 그 프리팹의 `actionData`에 나오는 이름만 보면 됩니다(`tools/spine/actiondata.py`로 덤프).

### 6.2 노트·보스: 이름 규칙

씬 번들 475개 스켈레톤의 애니메이션 이름을 숫자만 `N`으로 바꿔 세면:

| 패턴 | 개수 | 뜻 |
| --- | --- | --- |
| `in_nor_N` / `in_up_N` / `in_down_N` | 603 / 381 / 273 | 등장(비행) 애니메이션. `N` = 길이(프레임, 30fps) → 노트 속도 단계([NOTE_SPEED_DT.md](../experiments/NOTE_SPEED_DT.md)) |
| `out_p` / `out_g` | 383 / 383 | 퍼펙트·그레이트로 맞았을 때 |
| `standby` | 361 | 대기 |
| `in_boss_N_N`, `boss_N_nor_N`, `boss_N_up_N`, `boss_N_down_N` | 345 / 156 / 12 / 12 | 보스가 던지는 발사체 |
| `hurt_N`, `out_nor_N` | 48 / 36 | 연타(샌드백) 맞음·놓침 |
| `destroy` | 62 | 톱니 파괴 |
| `in_N_old`, `in_up_N_old`, `in_nor_N_explode`, `in_nor_N_hint` | 57 / 39 / 57 / 7 | 롱노트·폭발·힌트 변형 |

보스는 `NN01`·`NN02`·`NN03` 계열(18개)이고, 예를 들어 `0401`은 `in` `out` `standby` `hurt` `outside`
`close_atk_1_48` `far_atk_1(_start/_standby/_end)` `multi_atk_48(_end)` `multi_atk_hurt(_end)` `atk_1_to_2` 등 24개입니다.
노트 하나의 원본 스켈레톤은 여러 속도의 애니메이션을 다 갖고 있고(`0411_road`: `in_nor_33/38/44`, `in_up_23/26/30`, `in_down_23/26/30`, `out_p`, `out_g`, `standby`),
프리팹이 그중 하나를 `actionData`로 고릅니다.

## 7. 게임 코드 쪽 구조

```text
BaseSpineObjectController (idx, m_Sac, m_Renderer, m_CatchAir/Ground …)
 ├─ BaseEnemyObjectController     노트·보스
 ├─ GirlActionController          배틀 캐릭터
 ├─ SubGirlActionController / MultiGirlActionController
SpineActionController (MonoBehaviour, 위 컨트롤러의 m_Sac)
 ├─ m_SkeletonAnimation, m_Bones(Dictionary<string, Bone>: InitSkField가 채움)
 ├─ actionData / m_FeverActionData : SkeletActionData[]
 ├─ Init(idx, scene) → InitSkField / DoctorSkInit / MikuSkInit / CryptonSceneInit / JkSkillInit
 └─ PlayByKey(key) → TryGetSkeletActionData → PlayByData → SetAnimation/AddAnimation
```

- **노트 잡기 위치**: 노트 프리팹의 자식 `Catch`가 `BoneFollower`로 뼈를 따라갑니다. 대상 뼈는 `Y`(1,177개), `body`(240), `pc`(102), `above_Y`(6).
  커스텀 노트 스켈레톤은 이 뼈 이름을 지워서는 안 됩니다.
- **게임 자체의 스켈레톤 교체 장치** (스킨 주입의 본보기):
  - `SpineActionController.Init` 안의 `DoctorSkInit`·`MikuSkInit`·`CryptonSceneInit`: 조건에 따라 노트의 `SkeletonDataAsset`을 바꿉니다.
  - `SkinSwitchController`(`elfin_egg`): `SkeletonGraphic`에 `switchSkeletonDataAssets` 목록을 돌아가며 넣습니다 → **UI Spine을 갈아끼우는 공식 경로**.
  - `SpineSkeletonGraphicOption`(현지화): 언어마다 `SkeletonGraphic`의 `SkeletonDataAsset`을 바꿉니다.
  - `ReplaceSpine`/`ReplaceSpinePart`: `SkeletonAnimation` 또는 `SkeletonMecanim`+`Animator`에 에셋과 `RuntimeAnimatorController`를 함께 바꾸는 도구지만, 6.7.0 번들에서는 쓰는 곳이 없습니다.
- UI 쪽: `CharacterUISpineAnimationController`(승리/패배 `SkeletonGraphic` 순서 재생), `PreWarmChildrenSkeletonGraphic`, `AddtiveSkeletonAnimationController`.

## 8. 텍스처·머티리얼과 스킨 관행 검증

- 배틀·노트 머티리얼은 `Spine/Skeleton`(틴트 블랙이 있으면 `Spine/Skeleton Tint`), UI는 `Spine/SkeletonGraphic` + `SkeletonGraphicDefault`.
  모두 `_StraightAlphaInput = 0`이고 텍스처도 PMA입니다(반투명 픽셀의 99.5% 이상이 RGB ≤ 알파, 나머지는 압축 잡음 수준).
  사용자 커스텀 스킨 png(캐릭터 5종·노트 14종)도 같은 검사에서 PMA로 나왔습니다. **Spine 내보내기의 "알파 미리 곱하기"는 켠 채로 둡니다.**
- 아틀라스는 3.8 텍스트 형식(`페이지.png` / `size` / `format: RGBA8888` / `filter: Linear,Linear` / `repeat: none`). 페이지가 여러 장이면 머티리얼도 장마다 하나씩입니다.
- **"스킨 파일은 원본의 ½ 좌표" 관행을 원본 `.skel`과 직접 대조했습니다(2026-12-05).** 캐릭터 5종(`char_1_rock`·`char_1_rampage`·`char_1_sleepy`·`char_3_black`·`char_3_violin`)과
  노트 스킨 14개 모두 뼈 위치 비율의 중앙값이 0.500이었고(노트 일부 0.4998~0.4999), 뼈 개수·애니메이션 이름도 원본과 같았습니다.
  그동안 캐릭터 쪽은 "증상으로 본 추정"이었는데 이제 실측입니다.

## 9. 2편(MD2)에 주는 의미

AGF 2026 현장 정보로는 2편이 **Live2D 없이 Spine만 쓰고, 앨범 커버는 Spine + 3D 혼용**입니다(2편 저장소 `docs/MD2_LAUNCH_CHECKLIST.md` 8장 H).
1편 구조에서 끌어낼 수 있는 것:

1. **커버는 UI이므로 `SkeletonGraphic`일 가능성이 큽니다**(추정). 1편에서 UI 캔버스 위 Spine은 승리/패배·DLC·웰컴 모두 `SkeletonGraphic`이었습니다.
   지금 모드의 주입기는 `SkeletonAnimation`(`skeletonAnimation.skeletonDataAsset` 교체 + `Initialize(true)`)만 다루므로, 커버에는
   `SkeletonGraphic.skeletonDataAsset` 교체 + `Initialize(true)` + 머티리얼을 `SkeletonGraphicDefault` 계열로 두는 경로가 새로 필요합니다.
   게임의 `SkinSwitchController`가 바로 이 일을 하므로 2편에서도 같은 이름의 장치부터 찾습니다.
2. **커버가 `SkeletonMecanim`이면** 스킨의 애니메이션 이름이 Animator 클립 이름과 맞아야 합니다. 에셋만 바꾸지 말고 `ReplaceSpinePart`처럼 컨트롤러를 함께 봅니다.
3. **버전 먼저 확인**: 출시일에 `.skel` 하나를 `python -I tools/spine/skel38.py <파일>`로 열면 첫 줄에 버전이 나옵니다.
   3.8이 아니면(예: 4.x) 바이너리 형식이 달라 이 파서와 1편 스킨(3.8.99 JSON)은 그대로 못 쓰며, Spine 에디터에서 다시 내보내야 합니다.
4. 액션 키 표(`actionData`)·`BoneFollower` 뼈 이름·PMA·½ 좌표 관행은 2편 첫 덤프에서 같은 도구로 바로 비교할 수 있습니다.

## 10. 다시 재는 법 (`tools/spine/`)

모두 읽기 전용이며 게임을 실행하지 않습니다. Python 3.12 + UnityPy 1.25(+ Pillow, numpy는 PMA 검사 때만).

| 스크립트 | 하는 일 | 예 |
| --- | --- | --- |
| `scan_bundles.py` | 모든 번들에서 Spine 관련 MonoBehaviour·TextAsset 목록을 jsonl로 (작업자 10개로 약 95초) | `python -I tools/spine/scan_bundles.py "H:/muse dash hwa/MuseDash_Data" out/all.jsonl 10` |
| `census.py` | 위 결과에서 `.skel`이 있는 번들만 다시 열어 전부 해부 → 요약 jsonl (약 7초) | `python -I tools/spine/census.py "H:/muse dash hwa/MuseDash_Data" out/all.jsonl out/census.jsonl` |
| `skel38.py` | `.skel` 하나 해부. `--json`이면 뼈·슬롯·스킨·첨부물·애니메이션별 타임라인까지 | `python -I tools/spine/skel38.py 0411_road.skel` |
| `actiondata.py` | 번들 안 프리팹의 `actionData` 표 출력 | `python -I tools/spine/actiondata.py <char_1_rock_battle 번들> girl_battle` |
| `extract.py` | 번들 그룹에서 `.skel`/`.atlas`/png를 꺼내 `sv-cli`·Spine 에디터가 읽을 수 있게 저장 | `python -I tools/spine/extract.py <번들폴더> out char_1_rock_battle` |

출력(`out/`)은 저장소 밖(스크래치 폴더)에 두십시오. 게임 에셋이 들어 있습니다.

`skel38.py`는 spine-csharp 3.8 `SkeletonBinary`와 같은 순서로 읽고, 끝까지 읽은 바이트 수가 파일 크기와 같은지(`parse=OK`)로 스스로 검증합니다.
`sv-cli info`(spine hwa)는 애니메이션·스킨 목록만 주므로 뼈·슬롯·이벤트·제약이 필요할 때 이것을 씁니다.

## 11. 모르는 것

- `SkeletActionData.actionEventIdx` 값(0·4·6·7·10)의 뜻. ISIL로 `PlayByData`를 보면 풀릴 것입니다.
- `*_main_show`(0.5)·DLC 장식(0.01)의 배율이 0.005와 다른 이유(부모 배율로 추정).
- 엘핀의 `SkeletonMecanim` 오브젝트와 `SkeletonGraphic`(`*_main_show`) 중 배틀에 나오는 쪽.
- `gamescene_NN_fool`의 노트가 참조하는 외부 `SkeletonDataAsset`이 본 씬 번들의 것과 같은지(CAB 경로 ID까지만 확인).
