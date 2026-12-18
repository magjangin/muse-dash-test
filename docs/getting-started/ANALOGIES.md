[한국어](ANALOGIES.md) · [English](../../docs-en/getting-started/ANALOGIES.md) · [日本語](../../docs-ja/getting-started/ANALOGIES.md) · [简体中文](../../docs-zh-CN/getting-started/ANALOGIES.md)

# 🧩 비유로 이해하는 모드 구조 (Concepts by Analogy)

이 문서는 모드의 핵심 개념을 **비유**로 설명합니다. 코드를 처음 보는 사람도 "왜 이렇게 짰는지"를 빠르게 잡을 수 있도록, 각 비유 뒤에 **실제 의미**와 **관련 파일/문서**를 함께 적었습니다.

> 비유는 어디까지나 이해를 돕는 도구입니다. 문화권에 상관없이 통하는 보편적인 비유를 골랐고, 정확한 동작은 항상 "실제 의미" 항목과 코드를 기준으로 판단하세요.

관련 기술 문서: [코드 레퍼런스](../architecture/CODE_REFERENCE.md) · [모딩 가이드](MODDING.md) · [캐스트/커스텀 태그](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md)

---

## 1. 데이터 구조

### 1.1 차트 데이터 ➡️ "하나의 긴 컨베이어 벨트" 🎢
> **비유**: 뮤즈 대시 채보는 지상 노트·공중 노트·장애물·보스 신호가 종류별로 나뉘어 담겨 있지 않습니다. **하나의 긴 컨베이어 벨트** 위에 모든 노트와 보스 등장 신호가 시간 순서대로 섞여 올라가 있고, 음악이 흐르면 게임이 벨트에서 차례대로 꺼내 화면에 띄웁니다.

**실제 의미**: `MusicData`는 종류별로 분리된 컬렉션이 아니라, 모든 노트가 tick 순서로 한 리스트에 섞여 들어가는 단일 타임라인입니다. 그래서 노트를 추가/수정할 때 "어느 바구니"가 아니라 "벨트의 어느 시점(tick)"인지를 기준으로 다룹니다.

판단에 쓰는 주요 필드: `noteData.type`, `pathway`, `uid`, `prefab_name`, `key_audio`, `configData.length`, `tick`/`dt`/`showTick`.

→ [노트 실험](../experiments/NOTE_EXPERIMENTS.md), [모딩 가이드 1장](MODDING.md)

### 1.2 리스트 갱신 ➡️ "방은 그대로, 가구만 교체" 🛋️
> **비유**: 방(엔진이 들고 있는 참조 주소)에 놓인 가구를 바꾸고 싶을 때, 방을 통째로 부수고 새 방(새 List 객체)으로 옮기면 다른 관리자들이 옛 방을 계속 바라봐서 길을 잃습니다. 방의 골격은 그대로 두고 **안의 가구만 비우고 다시 채우는** 편이 안전합니다.

**실제 의미**: List를 새 객체로 교체하지 않고, 기존 List의 메모리 주소를 유지한 채 `Clear()` 후 새 항목을 채우는 **In-place 갱신**을 씁니다. 이렇게 해야 그 List를 참조하던 모든 컴포넌트가 변경된 결과를 그대로 보게 됩니다.

→ `DBStageInfoPatch.ApplyExperimentChart()` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

### 1.3 `[0]`번 슬롯 ➡️ "건드리지 않는 기준점" 🧱
> **비유**: 줄 세운 도미노의 맨 앞 한 개(`[0]`번 슬롯)를 함부로 빼면 줄 전체가 무너지듯, 0번 노트를 깨면 노트가 아예 스폰되지 않거나 판정이 멈출 수 있습니다.

**실제 의미**: `[0]`번 노트는 게임이 기준점으로 쓰므로 원본 그대로 두고, 실험 노트는 `[1]`번 슬롯부터 채우는 것이 이 모드의 표준 원칙입니다.

→ [노트 실험](../experiments/NOTE_EXPERIMENTS.md)

---

## 2. 객체 주입 (래퍼 & 복제)

### 2.1 유니버설 래퍼 ➡️ "통역사" 🗣️
> **비유**: 낯선 언어로 된 매뉴얼(IL2CPP Interop 객체)을 매번 직접 해독하면, 게임이 업데이트될 때마다 표현이 바뀌어 다시 분석해야 합니다. 그래서 중간에 **통역사(`Il2CppWrapperBase`)**를 두었습니다. 모더는 익숙한 언어(C# 강타입 프로퍼티)로 요청하고, 통역사가 Interop 객체 필드/프로퍼티 값을 대신 가져옵니다.

**실제 의미**: 래퍼 계층이 리플렉션으로 Interop 객체 필드를 읽고 씁니다. `ModReflection`은 개발사가 변수명에 `m_`를 붙이거나 컴파일 시 백킹 필드(`_k__BackingField`)로 이름이 바뀌어도 대소문자를 무시하고 찾아내, 조회 실패로 인한 오류를 방지합니다.

→ `Il2CppWrapperBase.cs`, `ModReflection.cs`, `MusicInfoWrapper.cs`, `AlbumsInfoWrapper.cs`

### 2.2 얇은 복제 ➡️ "잘 되는 것을 복사한 뒤 이름표만 교체" 🍳
> **비유**: 새 요리(커스텀 곡)를 내려고 주방을 맨땅부터 새로 짓다간(`new`로 빈 오브젝트 생성) 사소한 규격 오류로 통째로 무너질(크래시) 수 있습니다. 이미 잘 돌아가는 옆 가게 주방(원본 곡 객체)을 통째로 복사(`MemberwiseClone()`)한 뒤, 메뉴판 글씨(제목·난이도)만 바꿔 다는 편이 안전합니다.

**실제 의미**: `InjectVirtualSong`은 원본 곡을 얕게 복사해 내부 구조를 보존한 뒤, 래퍼로 곡 식별자(`1999-1`, `1999-2`, …)와 제목 등 메타데이터만 덮어씁니다. 곡을 못 찾으면 기본 곡(`0-0`)을 복제 원본으로 쓰고, 가상 앨범(`1999-0`) 복제가 실패하면 임시 객체(`new AlbumsInfo()`)를 세우는 폴백으로 크래시를 막습니다.

→ `CustomTagRegistrySupport.InjectVirtualSong`

### 2.3 구매 정보 정리 ➡️ "복사된 가격표 떼기" 🏷️
> **비유**: 옆 가게 주방을 통째로 복사하다 보면, 원본에 붙어 있던 "유료(DLC 구매 필요)" 가격표까지 같이 복사됩니다. 떼지 않으면 유저에게 구매 팝업이 뜨므로, 복제 직후 그 가격표를 떼어 무료로 쓸 수 있게 만듭니다.

**실제 의미**: `CleanPurchaseProperties`는 복제본에 딸려 온 `needPurchase`, `pay_ids` 같은 구매 관련 속성만 비웁니다(게임 6.7.0에서 이런 속성은 앨범에만 있습니다). 원본이나 정식 상점 기록에는 영향을 주지 않습니다.

→ `CustomTagRegistrySupport.CleanPurchaseProperties`

---

## 3. 안정성

### 3.1 패치 헬스체크 ➡️ "켤 때마다 도는 점검 센서" 🚪
> **비유**: 게임이 크게 업데이트되면, 원래 있던 문고리(`InitAlbumTagInfo` 메서드)가 다른 모양이나 위치로 바뀔 수 있습니다. 모드가 무작정 문을 열려다 문고리가 부서지면(패치 에러) 모드 전체가 멈춥니다. 그래서 모드가 켜질 때 문고리가 멀쩡한지 먼저 확인하는 **점검 센서(`PatchHealthCheck`)**를 둡니다.

**실제 의미**: 후킹 대상 메서드가 사라졌는지 모드 로드 시점에 자가 진단합니다. 대상을 못 찾으면 `MusicTagManager`에서 `Init`으로 시작하는 메서드 목록을 `hwa/tag_manager_dump.txt`로 출력해, 모더가 바뀐 메서드 이름을 찾아 바로 고칠 수 있게 합니다.

→ `PatchHealthCheck.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

---

## 4. 인게임 연출

### 4.1 올 퍼펙트 배너 ➡️ "기존 간판을 끄고 새 간판으로 교체" 💡
> **비유**: 곡이 끝나면 원래 뜨는 `FULL COMBO!` 낱개 글자판 11개를 모두 끄고, 그 자리에 미리 만들어 둔 `ALL PERFECT!` 간판을 대신 걸어 둡니다.

**실제 의미**: 플레이 중에는 판정 레코드(`TaskStageTarget.AddScore`)를 가로채 `TaskStageTarget`과 게임 폰트(`LuckiestGuy-Regular`)를 캐싱해 둡니다. 결과 화면이 뜨는 순간(`OnShowVictory`) Great 0·Miss 0·Cool 0·풀콤보·실제 정확도 100%인지 판정하고, 조건이 맞으면 기본 `FULL COMBO` 이미지들을 비활성화한 뒤 골드 단색에 외곽선·그림자를 적용한 `ALL PERFECT !` 배너를 표시합니다. 조건 미달이면 순정 배너를 그대로 둡니다.

→ `AllPerfectJudgePatch.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

### 4.2 커스텀 BGA ➡️ "카메라 렌즈 앞에 고정한 스크린" 📽️
> **비유**: 카메라 렌즈 바로 앞에 스크린(`VideoBackgroundQuad`)을 붙여 고정해 둔 것과 같습니다. 카메라가 움직여도 화면을 꽉 채운 비디오가 늘 스크린에 비치고, 노트들은 그 스크린 앞을 지나갑니다.

**실제 의미**: VideoPlayer가 투사되는 Quad를 카메라 앞에 배치하고, 노트보다 뒤로 가도록 소팅 오더를 낮게 잡아 배경 영상으로 깔립니다.

→ `HwaBattleMediaController.cs` ([CODE_REFERENCE](../architecture/CODE_REFERENCE.md))

---

## 부록: 비유 ↔ 실제 용어 빠른 표

| 비유 | 실제 대상 |
| --- | --- |
| 긴 컨베이어 벨트 | `MusicData` 단일 타임라인 |
| 방은 그대로, 가구만 교체 | List In-place 갱신 (`Clear` 후 재충전) |
| 건드리지 않는 기준점 | `[0]`번 노트 슬롯 보존 |
| 통역사 | `Il2CppWrapperBase` / `ModReflection` |
| 잘 되는 것 복사 + 이름표 교체 | `MemberwiseClone()` + 메타데이터 덮어쓰기 |
| 복사된 가격표 떼기 | `CleanPurchaseProperties` |
| 점검 센서 | `PatchHealthCheck` |
| 간판 교체 | `VictoryBannerPatch` 올 퍼펙트 배너 |
| 렌즈 앞 스크린 | `HwaBattleMediaController` 커스텀 BGA |
