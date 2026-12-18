[한국어](CUSTOM_SKIN_GUIDE.md) · [English](../../docs-en/guides/CUSTOM_SKIN_GUIDE.md) · [日本語](../../docs-ja/guides/CUSTOM_SKIN_GUIDE.md) · [简体中文](../../docs-zh-CN/guides/CUSTOM_SKIN_GUIDE.md)

# 커스텀 스킨 제작 가이드 (캐릭터·노트)

캐릭터와 노트의 Spine 스킨을 바꾸는 법입니다. 둘은 **같은 파일 형식, 같은 로더, 같은 배율 관행**을 씁니다.
노트 스킨은 2026-11-11 씬 04 공식 곡(`0-18`)에서 실기 확인했습니다.

---

## ⚠️ 먼저 지킬 관행: 스킨 파일은 "원본의 절반 좌표", 모드는 "원본 배율 × 2"

**스킨을 새로 만들거나, 스킨을 읽는 코드를 고칠 때 반드시 이 짝을 지키십시오.**

| 쪽 | 하는 일 |
| --- | --- |
| 스킨 파일 (Spine 에디터) | 원본 `.skel`을 평소대로 가져와 작업합니다. 이 작업 흐름에서는 **좌표가 원본의 정확히 ½**이 됩니다. 가져오기·내보내기 배율을 따로 바꾸지 않습니다. |
| 모드 | 원본 에셋 `scale`의 **2배**로 읽습니다. 게임 원본은 캐릭터·노트 모두 `0.005`이므로 실제 값은 `0.01`입니다. |

비유하면 스킨 파일은 **반으로 축소 복사된 도면**이고, 모드는 그것을 **2배 확대해서 찍는 복사기**입니다. 둘을 같이 써야 원래 크기가 나옵니다.

- 캐릭터: `CustomSkinInjector.GetOrBuild`가 `0.01` 고정.
- 노트: `NoteSkinRules.RuntimeScale(원본 scale)` = 원본 × `HalfImportFactor`(2).

### 이 관행이 생긴 이유 (실제 사고)

노트 스킨을 처음 만들 때 "원본과 같은 배율(0.005)"로 읽게 했더니 **노트가 반 크기**로 나왔습니다(2026-11-11).
원본 `0411_road.skel`(게임 번들)과 스킨 JSON을 비교하자 모든 뼈대 위치가 정확히 ½이었습니다.

| 뼈대 | 원본 `.skel` | 스킨 JSON |
| --- | --- | --- |
| `body` | (11.22, 25.41) | (5.61, 12.70) |
| `fx` | (49.59, −39.31) | (24.79, −19.66) |
| `hp` | (0, 150) | (0, 75) |

캐릭터는 이 문제가 드러나지 않았습니다. 예전 spine skin 모드에서 가져온 캐릭터 주입기가 원본(0.005)의 2배인 0.01로 고정되어 있어,
반 좌표 스킨이 우연히 원래 크기로 나왔기 때문입니다. 그래서 노트도 같은 관행을 따르기로 했습니다.
2026-12-05에 원본 `.skel`과 직접 대조해 확인했습니다: 캐릭터 5종과 노트 스킨 14개 모두 뼈 위치가 원본의 정확히 ½(비율 중앙값 0.500)이고,
뼈 개수·애니메이션 이름도 원본과 같습니다([SPINE_STRUCTURE.md](../architecture/SPINE_STRUCTURE.md) 8장).

### 하지 말 것

- **Spine 데이터 가져오기 배율을 2로 바꿔 "원래 크기" 스킨을 만들기**: 모드가 다시 2배 하므로 **2배 크기**로 나옵니다.
- **모드 쪽 배율을 원본 그대로(×1)로 바꾸기**: 기존 캐릭터·노트 스킨이 전부 반 크기가 됩니다.
- **`팩 설정`의 배율로 크기를 맞추기**: 그림 해상도만 바뀌고 노트·캐릭터 크기는 그대로입니다.

배율 관행을 바꿔야 할 일이 생기면 캐릭터·노트를 **함께** 바꾸고, 이미 만든 스킨을 모두 다시 내보내야 합니다.

---

## 1. 파일 배치

게임 루트 `skin test/` 아래에 **종류별로** 나눠 둡니다. 캐릭터는 `skin test/character/{세트 이름}/`, 노트는 `skin test/note/{세트 이름}/`.
세트 폴더 안에 `{세트 이름}.json`·`.atlas`·`.png`. 세 파일 이름과 폴더 이름이 모두 같아야 합니다.

```text
H:\muse dash hwa\skin test\
├── character\
│   └── char_1_rock\char_1_rock.json / .atlas / .png      # 캐릭터 (이름 고정 5종)
└── note\
    ├── 0411_road\0411_road.json / .atlas / .png          # 노트 (원본 스켈레톤 이름)
    └── 0411_air\0411_air.json / .atlas / .png
```

- 모드가 시작할 때 `character/`·`note/`와 캐릭터 세트 5종의 빈 폴더를 만듭니다.
- **옛 배치**(`skin test/{세트 이름}/`, 2026-11-11 이전)도 계속 읽습니다. 새 위치에 같은 세트가 없을 때만 쓰고,
  로그에 `옛 위치(...)에서 읽었습니다`가 세트마다 한 번 남습니다. 둘 다 있으면 새 위치가 이깁니다(`SkinFolderRules`).
- 노트 세트를 `character/`에 넣으면 읽지 않습니다(반대도 마찬가지). 종류 폴더는 섞지 않습니다.

| 종류 | 세트 이름 | 바뀌는 대상 |
| --- | --- | --- |
| 캐릭터 | `char_3_black`, `char_1_sleepy`, `char_1_rock`, `char_1_rampage`, `char_3_violin` (코드에 고정) | 해당 캐릭터의 배틀 오브젝트와 고스트(그림자 제외) |
| 노트 | **원본 스켈레톤 이름**. 게임의 `0411_road_SkeletonData`면 `0411_road` | 그 스켈레톤을 쓰는 모든 노트 프리팹(속도 1·2·3 등) |

- 노트 스킨은 **크리스마스 곡에만** 적용됩니다: 커스텀 곡은 `info.txt`에 `크리스마스 … = 활성화`(또는 `true`)를 둔 곡만 해당하며(전역 `ForceChristmas`는 커스텀 곡에 누출되지 않음), 공식 곡은 MelonPreferences `ForceChristmas = true`를 켠 때 적용됩니다.
  config.txt `공식곡에서도 크리스마스 적용하기`는 공식 곡의 배경·보스만 바꾸고 노트 스킨은 켜지 않습니다.
  그 밖의 곡(크리스마스 옵션이 꺼진 곡)은 원본 노트입니다. 로그 `[NoteSkin] 크리스마스 곡이라 노트 스킨을 씌웁니다`로 확인합니다(2026-11-11 변경, 그전엔 모든 곡).
  캐릭터 스킨은 이 조건과 상관없이 모든 곡에 적용됩니다.
- 기능 전체를 켜고 끄는 스위치는 MelonPreferences의 `EnableSpineSkin`입니다.
- 캐릭터 스킨만 한꺼번에 끄려면 `save custom key/config.txt` [8] `캐릭터 커스텀 스킨=0`(또는 false)으로 둡니다(2026-11-15 추가).
  모든 캐릭터가 원래 모습이 되고 노트 스킨은 그대로입니다. 배틀 중에는 config.txt를 다시 읽지 않으므로 다음 판부터 반영됩니다.
  어느 캐릭터에 어느 세트를 씌우는지는 코드(`InjectHelper.TargetToBaseName`)에 있습니다.
- 게임 실행 중에 노트 스킨 파일을 고치면 다음 곡을 로딩할 때 다시 읽습니다. 캐릭터 스킨은 게임을 다시 켜야 합니다.
- **머티리얼은 원본 것을 그대로 씁니다.** 모드는 원본 스켈레톤의 아틀라스 머티리얼(`PrimaryMaterial`)을 복사해 텍스처만 스킨 png로 바꿉니다
  (`CustomSkinInjector.BuildAsset`의 `materialPropertySource`). 동시치기 분신(`*_ghost`)은 본체와 같은 텍스처를 전용 셰이더 머티리얼
  (`char_3_black_ghost_Material`: `_ColorR/G/B`·`_Alpha`·`_Distortion`)로 그려 반투명 하늘색으로 보이므로, 분신용 에셋은 본체와 따로 만듭니다
  (`SkinFolderRules.CharacterRole`). 원본 머티리얼을 못 읽으면 예전처럼 `Spine/Skeleton` 셰이더로 만들고 경고를 남깁니다.
  (2026-11-20: 모든 스킨을 `Spine/Skeleton`으로 만들어 분신이 본체처럼 불투명하게 나왔습니다.)
  로그 `[Inject] … 스킨 주입 완료 (ghost, char_3_black_ghost_Material…)`에서 어떤 머티리얼로 그렸는지 봅니다.
- **동방 블랙(`Bad Apple!!`) 실루엣 지원**: 본체(`*_touhou_black`, `PeroPeroGames/BadApple`)와 동시치기 분신(`*_ghost_Material_touhou_black`, `Unlit/Ghost`)의 머티리얼 오버라이드(`CustomMaterialOverride` 및 `SkeletonRendererCustomMaterials.customMaterialOverrides`)도 그대로 이어받으며, 일반 곡과 별도 캐시(`SkinFolderRules.CharacterCacheKey`)로 관리됩니다(v0.17.10).

## 2. 만드는 순서

1. AssetStudio류 도구로 게임 번들에서 원본 스켈레톤(`.skel`)과 그림을 뽑습니다.
   노트는 `gamescene_{씬번호}_assets_all_*.bundle`에 있습니다(예: `0411_road`는 `gamescene_04`).
2. Spine **3.8** 에디터로 원본을 가져옵니다. **배율은 손대지 않습니다**(위 관행).
3. 그림을 고칩니다. **애니메이션 이름은 지우거나 바꾸지 않습니다**(아래 3절).
4. **JSON**으로 내보냅니다(텍스처 아틀라스: 팩 → 어태치먼트). 바이너리(`.skel`)로 내보내면 모드가 읽지 못합니다.
5. 내보낸 세 파일을 캐릭터면 `skin test/character/{세트 이름}/`, 노트면 `skin test/note/{세트 이름}/`에 넣습니다.

### 파일 이름을 바꾸고 싶을 때

내보낸 파일 이름은 Spine 트리 맨 위의 **스켈레톤 이름**에서 나옵니다. 거기서 바꾸고 다시 내보내는 것이 안전합니다.
파일만 직접 바꿨다면 `.atlas`의 첫 페이지 줄(`0411_road.png`)도 맞춰야 합니다. 모드는 텍스처 이름을 이 줄에서 얻습니다
(`NoteSkinRules.AtlasTextureName`). 맞지 않으면 `Could not find matching atlas page in the texture array`로 실패합니다.

## 3. 애니메이션 이름 (노트의 액션 계약)

노트 프리팹은 `actionData`에 적힌 이름으로 애니메이션을 부릅니다(`in` → `in_nor_44`, `note_out_p` → `out_p` 등).
스킨에 그 이름이 하나라도 없으면 모드는 **그 노트에는 스킨을 씌우지 않고** 로그를 남깁니다.

```text
[NoteSkin] 0411_road: 프리팹 '...'이(가) 부르는 애니메이션이 없어 원본 노트를 씁니다: out_p
```

프리팹별 이름 표는 [NOTE_SKIN_INJECTION.md](../experiments/NOTE_SKIN_INJECTION.md) 2절에 있습니다.

## 4. 파츠 추가·숨기기 (캐릭터)

2026-11-13 `char_1_rock`(베이스 린)으로 실기 확인했습니다.

**원본 캐릭터 애니메이션은 모든 동작이 0초에 기존 슬롯 전부의 그림을 다시 지정합니다.**
`char_1_rock`은 애니메이션 30개 모두가 슬롯 25개 전부에 `attachment` 키를 갖고 있습니다. 여기서 두 규칙이 나옵니다.

| 하고 싶은 것 | 되는 방법 | 안 되는 방법 |
| --- | --- | --- |
| 새 파츠 붙이기(귀, 꼬리 등) | 기존 뼈(`head` 등) 밑에 **새 슬롯**을 만들고 그림을 넣습니다. 어떤 애니메이션도 이 슬롯을 모르므로 키 없이 run~die 전부 뼈를 따라갑니다. die의 그리기 순서 키(`drawOrder`)가 있어도 층이 흔들리지 않았습니다. | — |
| 기존 파츠 없애기·바꾸기(베이스 → 다른 물건) | 그 영역의 **그림 자체를 덮어씁니다**(바꿀 그림을 그리거나, 없애려면 투명하게 칠하기). | 기본 자세에서 슬롯 그림을 "없음"으로 끄기: 다음 동작이 시작할 때 다시 켜집니다(베이스가 계속 보였음). |

- 실험 방법: head 뼈에 슬롯 `test_ear_L/R`(기존 `silly_hair` 영역을 `path`로 재사용, 자홍색)을 추가하고 `weapon` 슬롯의 기본 그림을 뺐습니다.
  결과: 귀는 die까지 자연스럽게 따라다녔고, 베이스는 계속 보였습니다.
- **die 전용 그림**: `face_die`는 die에서만 나옵니다(0.033초). 평소 동작만 보고 그리면 빠뜨리기 쉬우니, 스킨을 만들면 die도 꼭 확인하십시오.
  die는 0.367초에 `body_2`·`cloth_2`로도 바꾸고(퍼펙트 공격 모션과 공유), 오른손·무기의 그리기 순서를 옮깁니다.
- 다른 캐릭터 세트는 키 구성을 따로 확인하지 않았습니다. 같은 방식으로 내보낸 것으로 보이지만, 숨기기가 안 먹히면 이 규칙부터 의심하십시오.

## 5. 로그로 확인하기

`생성 완료` 줄은 스킨마다 한 줄이라 `LogLevel = "Verbose"`에서만 나옵니다. `노트 스킨 주입 N개째` 줄은 기본 수준(Info)에서도 나옵니다.

```text
[CustomSkinInjector] note:0411_road 커스텀 SkeletonDataAsset 생성 완료 (scale 0.01, material=0411_road_Material)
[NoteSkin] 노트 스킨 주입 1개째 (0411_road, 041102_road_nor_2)
```

- `scale 0.01`이 아니면 배율 관행이 깨진 것입니다(씬 04·05 노트 기준).
- 배틀 도중 `skin test/note/…` 파일을 덮어써 새 에셋이 만들어지면, 풀링되어 화면에 남아 있는 노트가 깨지지 않도록 옛 에셋은 `NoteSkinInjector.RetiredAssets`에 보관했다가 다음 씬 전환(`ResetSceneCache`) 때 하위 리소스(`Material`·`Texture2D`·`SpineAtlasAsset`·`TextAsset`)까지 일괄 해제합니다.
- 노트가 반 크기·2배 크기로 나오면 위 관행부터 의심하십시오.
- `생성 완료` 줄 없이 `[ERROR] ... 예외`가 있으면 파일 형식이나 아틀라스 페이지 이름을 보십시오.

## 관련 문서

- [NOTE_SKIN_INJECTION.md](../experiments/NOTE_SKIN_INJECTION.md) — 노트 생성 경로, 액션 계약 표, 원본 에셋 형식, 실측 기록
- [CHECKLIST.md](CHECKLIST.md) — 변경 전 체크리스트 (배율 관행 항목)
