[한국어](CHECKLIST.md) · [English](../../docs-en/guides/CHECKLIST.md) · [日本語](../../docs-ja/guides/CHECKLIST.md) · [简体中文](../../docs-zh-CN/guides/CHECKLIST.md)

# 변경·릴리즈 체크리스트

코드를 고치거나 릴리즈를 올리기 전에 훑는 목록입니다.
각 항목은 **실제로 이 저장소에서 사고가 났던 지점**만 담았습니다. 일반론은 넣지 않습니다.
괄호 안은 그 항목이 생긴 이유이며, 근거가 사라지면 항목도 지우세요.

---

## 1. 코드를 고칠 때

- [ ] **게임 원본 필드를 덮어쓰기 전에 그 필드의 용도를 확인했는가?**
      표시용 값으로 에셋 키를 덮지 말 것. `MusicInfo.music`은 제목이 아니라 음원 에셋 키(`iyaiya_music`)이고,
      화면에 나오는 제목은 `MusicInfo.GetLocal`과 `DBConfigLocalALBUM.GetLocalAlbumInfoByIndex` 훅이 답합니다.
      (v0.9.2~v0.9.5: `music`을 표시 제목으로 덮어써 `PnlBattle.MusicProgressInit`이 NRE. 커밋 `6025537`)
      이름만 보고 판정 플래그를 고치지도 말 것. `TimeNodeOrder.isPerfectNode`는 "퍼펙트 판정"이 아니라
      "정확한 시각" 표시이고, 홀드 꼬리에서는 홀드 완료 신호입니다(`LongPressController.TouchEndResult`).
      (2026-10-25: 강제 퍼펙트가 모든 칸에 `true`를 켜서 홀드가 꼬리 판정 창 첫 칸에서 일찍 끝남)

- [ ] **이름을 바꿨다면, 값을 넣은 필드만이 아니라 화면이 읽는 현지화 조회까지 확인했는가?**
      외우는 말: **"곡은 네임, 앨범은 타이틀, 화면은 로컬."** 원본 값은 곡이 `MusicInfo.name`, 앨범이 `AlbumsInfo.title`이지만,
      화면은 `MusicInfo.GetLocal(언어).name`과 `DBConfigLocalAlbums.GetLocalTitleByIndex(번호)`를 읽습니다.
      `LocalALBUMInfo`·`DBConfigLocalALBUM`(대문자 `ALBUM`)은 앨범이 아니라 **곡** 번역이고, 그 행 번호는 `musicIndex`가 아니라 `listIndex`입니다.
      고친 뒤에는 게임 언어를 바꿔 보십시오. 로그에는 새 이름인데 화면은 옛 이름이면 현지화부터 의심합니다.
      (2026-08-12: 앨범 `title`은 맞는데 팩 이름이 '기본 패키지'로 나옴. 2026-10-23: `musicIndex`를 행 번호로 봐서 다른 곡 제목이 나옴)

- [ ] **업데이트 내성으로 리플렉션에 넘길 때, 실패 기본값이 판정을 '참'으로 만들지 않는가?**
      `ModReflection.GetInt`의 기본 fallback은 0입니다. "Great 0·Miss 0이면 AP"처럼 0이 곧 합격인 판정에 그대로 쓰면,
      멤버 이름이 바뀌는 업데이트 날 모든 풀콤보가 AP가 됩니다. 이런 자리에는 `-1`(`AccuracyMath.UnreadableJudgeCount`)을 넘기고
      못 읽은 값은 불합격으로 다루십시오. 저장할 값만 따로 0으로 바꿉니다(`AccuracyMath.CountForRecord`).
      (2026-11-29 감사 17차: `m_GreatResult`/`m_MissResult` 직접 접근을 `GetInt`로 바꾸며 fallback 0이 AP 판정 세 곳에 들어감. 감사 18차에서 판정을 `VictoryDataCache.IsAllPerfect` 한 곳으로 모으고 -1로 바꿈)

- [ ] **원인을 계측으로 확정했는가?** 증상에서 원인을 단정하지 말 것.
      고친 뒤에는 수정 전/후 로그를 **같은 시퀀스 위치**에서 대조해 확인합니다.

- [ ] **스트리밍 `AudioClip`을 교체 직후에 `Destroy`하지 않았는가?**
      `streamAudio = true` 클립은 FMOD 비동기 스트리머가 버퍼를 읽는 동안 파괴되면 0xc0000005로 죽습니다.
      밀려난 클립은 메뉴(`HwaMenuBgmController`)와 배틀(`HwaBattleMediaController`) 모두 은퇴 목록에 넣고 유예(`RetireGraceSeconds`, 3초) 뒤에 해제합니다.
      또한 `MelonCoroutines.Stop`은 C# 이터레이터의 `finally`를 실행하지 않으므로, 코루틴 내부의 `UnityWebRequest`는 정적 참조로 추적해 중지 시 명시적으로 `Abort()`/`Dispose()`합니다.
      그렇다고 풀 디코딩(`streamAudio = false`)으로 피하지 마십시오. `GetContent`가 곡 전체를 메인 스레드에서 풀어
      곡 길이에 비례해 멈춥니다. `compressed = true`는 이 게임 빌드에서 효과가 없었습니다.
      (8351e5c: 곡 선택 휠 급회전 크래시를 풀 디코딩으로 막음 → 2026-11-12: 휠을 멈칫할 때마다 316~450ms 렉.
      스트리밍 + 유예 해제로 `getContent` 0~1ms, 급회전·배틀 왕복 실기 확인. 2026-11-29 감사 17차에서 배틀 BGM 3초 유예와 `activeMenuRequest` 명시 해제 보강)

- [ ] **IL2CPP 패치 함정을 건드리지 않았는가?**
      `private` + `out` 조합이나 `virtual` 메서드 패치는 로그 한 줄 없이 네이티브 크래시가 납니다.
      한 줄짜리 세터는 인라인돼서 훅이 아예 안 걸립니다. 패치 헬스체크가 초록불이어도 실행을 보장하지 않습니다
      (대상이 존재한다는 뜻일 뿐, 패치가 걸렸다는 뜻도 실행된다는 뜻도 아닙니다).
      패치 본문이 현재 게임 빌드에서 컴파일되는지는 시작 시 `PatchInstaller`가 따로 보고,
      안 되는 클래스는 걸지 않고 `[PatchInstaller]` 경고를 남깁니다.
      반대로 **빨간불은 이제 믿어도 됩니다.** 예전에는 헬스체크가 클래스 레벨 어트리뷰트만 읽어서
      `[HarmonyPatch(typeof(X))]` + 메서드 레벨 `[HarmonyPatch("M")]` 형태를 `X.Normal 해석 실패`로
      오진했고, 맨 `[HarmonyPatch]` 클래스는 총계에서조차 빠졌습니다. 2026-08-28에 고쳤습니다.

- [ ] **IL2CPP 값 타입 필드에 `a.b.c = x`로 바로 쓰지 않았는가?**
      `MusicData` / `NoteConfigData` / `MusicConfigData`는 전부 값 타입(`: ValueType`)이고,
      Il2CppInterop이 만든 getter는 부모를 가리키는 게 아니라 **`il2cpp_value_box`로 새 박스에
      복사해서** 돌려줍니다(`MusicData.get_noteData` → `new NoteConfigData(il2cpp_value_box(...))`).
      그래서 `note.noteData.id = x`는 임시 박스에만 쓰이고 **조용히 버려집니다.** 컴파일도 되고
      예외도 안 나고 로그도 안 남습니다. 반드시 지역 변수로 받아 고친 뒤 setter로 되돌려 쓰십시오.

      ```csharp
      var nd = note.noteData;   // 사본
      nd.id = newId;
      note.noteData = nd;       // ← 이게 없으면 위 줄은 무의미
      ```

      같은 이유로 `note.noteData != null` 류의 널 가드는 **항상 참**입니다(박싱 getter는 null을
      못 냅니다). 그 가드를 믿고 방어했다고 생각하지 마십시오.
      리스트에서 꺼낸 노트도 사본이므로 `list[i] = note` 되쓰기가 따로 필요합니다.
      (2026-08-28: `MoveNote`·`SortBmsNotesByShowTick`·`ApplyTransformedFields` 4곳에서
      `noteData.id` / `configData.id` / `configData.note_uid` 쓰기가 유실되고 있었습니다.
      전부 **올바른 write-back 바로 옆 줄**이었습니다 — `MoveNote`는 두 줄 아래 configData는
      clone→수정→대입을 제대로 하면서 noteData만 빠뜨렸습니다.)

- [ ] **IL2CPP 객체를 리플렉션으로 깊게 훑는 진단을 켜둔 채 두지 않았는가?**
      패치만 위험한 게 아니라 **읽기만 하는 탐침도 프로세스를 날립니다.**
      (2026-08-20: `SceneZzTransformTracker`의 진단 덤프가 노트 많은 곡에서 게임을 죽였습니다.
      objCtrls 501개를 리플렉션으로 깊이 2까지 훑으며 `SpineActionController.m_MusicData`를 읽다가
      **193번째에서 프로세스가 사라졌고**, 로그에는 종료 줄조차 남지 않았습니다. 작은 채보에서는
      멀쩡했기 때문에 한참 뒤에야 드러났습니다.)
      진단은 **규모 요약까지만** 남기고(개수·분포) 객체별 상세 덤프는 넣지 마십시오. 꼭 필요하면
      기본값 off로 두고, 켠 채로 커밋하지 마십시오.

- [ ] **커스텀 곡 데이터를 uid로 묶었는가? 그 uid는 폴더 순번이다.**
      `CreateVirtualSongUid(i)`의 `i`는 `hwa` 폴더를 이름순 정렬한 **인덱스**입니다. 곡 폴더를
      추가·삭제·개명하면 uid가 통째로 밀립니다. uid만 키로 쓰면 **남의 곡 데이터가 붙습니다.**
      (2026-08-20: 319노트 채보의 FC/AP 기록이 43노트짜리 새 채보의 최고 기록으로 표시됐습니다.
      `record/1999-3_2.json`은 곡 폴더가 2개뿐인데도 남아 있어, 세 번째 폴더를 추가하는 순간
      그 곡이 6월 기록을 물려받을 상태였습니다.)
      **키는 순번이 아닌 것으로 잡고(기록은 곡 폴더 이름 → `ResolveRecordKey`), 무엇의 데이터인지
      함께 적어 읽을 때 대조하십시오(기록은 BMS 해시 → `ChartFingerprint`).** 둘은 막는 사고가
      다릅니다 — 앞은 순번이 밀려 다른 곡에 붙는 것을, 뒤는 같은 폴더에서 BMS만 갈아끼웠을 때
      옛 기록이 남는 것을 막습니다.

- [ ] **난이도를 읽는 곳이 메뉴인가 배틀인가?**
      `DBBattleStage.selectedDifficulty`는 배틀 씬을 준비할 때만 채워져, 메뉴에서는 탭을 바꿔도 지난 배틀 값 그대로입니다.
      메뉴는 `ResolveSelectedDifficulty`, 배틀은 `ResolveBattleDifficulty`를 쓰십시오.
      (2026-11-05: 난이도별 채보를 넣자 다른 탭의 기록이 보일 수 있는 코드가 드러났습니다. 곡마다 난이도 하나만 쓰던 동안은 값이 우연히 같았습니다.)

- [ ] **커스텀 곡의 새 난이도를 숙주에 없는 난이도까지 밟아봤는가?**
      숙주 `0-4`·`0-0`에는 Master가 없습니다. 게임이 `<곡>_map3`을 찾다 NRE를 내고 보라색 화면에서 멈추는데,
      모드 로그에는 아무것도 안 남습니다. 숙주에 있는 난이도만 확인하면 놓칩니다.
      (2026-11-05 Android 실측. `BmsHostMaps`가 있는 난이도의 에셋으로 대체합니다.)

- [ ] **기능을 끄는 게이트를 '쓰는 쪽'에만 달지 않았는가?**
      이 저장소는 기능을 끄는 창구가 셋입니다 — `config.txt`, MelonPreferences, 그리고 그 둘을 읽는
      `FeatureGuard`. 소비하는 쪽(그리기·적용)에만 게이트를 달고 **생산하는 쪽(Harmony 훅)을 그대로
      두면, 끈 상태에서 데이터만 쌓이고 비우는 코드는 영영 실행되지 않습니다.**
      정리 코드를 소비 쪽 early return **뒤에** 두었다면 특히 위험합니다.
      (2026-08-28: `JudgmentBar.RegisterHit`은 `GameTouchPlay.TouchResult` 훅에서 게이트 없이
      불렸는데, 만료 정리는 `DrawJudgmentBar`의 `if (!showBar) return;` **다음 줄**에만 있었습니다.
      판정바를 끄고 플레이하면 노트마다 `hitHistory`가 늘기만 했습니다.)
      목록을 늘리는 곳이 하나면, **줄이는 코드도 같은 곳에** 두는 편이 안전합니다.

- [ ] **게임 오브젝트를 이름 부분 일치로 고르지 않았는가?** 게임이 참조를 들고 있으면 그걸 쓰십시오.
      게임 업데이트가 비슷한 이름의 오브젝트를 새로 만들면 조용히 엉뚱한 쪽이 걸립니다.
      (2026-09-26: 게임 6.7.0이 `AudioManager.m_BgmOneShotSource`(GO `BGM_OneShot`)를 추가했고,
      이름에 "bgm"이 든 첫 소스를 고르던 배틀 BGM 주입이 그쪽을 집어 원곡과 커스텀 곡이 겹쳐 들렸습니다.
      `AudioManager.bgm`을 직접 쓰도록 고쳤습니다. 메뉴 BGM도 같은 참조를 쓰도록 `GameBgmSource`로 모았습니다.) 게임이 업데이트되면 `SignatureDumper`로 새로 덤프해
      이전 덤프와 비교하는 것이 원인을 가장 빨리 찾는 길이었습니다.

- [ ] **게임 UI에 새 글자를 붙일 때 마스크와 캔버스 순서를 확인했는가?**
      "코드는 돌았고 예외도 없는데 화면에 없다"면 대개 이 둘입니다. 게임 텍스트의 자식으로 붙이면 그 텍스트를
      감싼 `Mask` 밖에서 잘리고, 다른 부모로 옮기면 더 나중에 그려지는 중첩 `Canvas`(sortingOrder가 더 큰 쪽)
      밑에 깔립니다. 붙일 대상의 조상 경로를 `[Mask]`/`[Canvas order]`까지 로그로 한 번 찍어 보고 정하십시오.
      선택창 헤더처럼 게임 씬에 직접 들어 있는 UI는 에셋 번들에 없어서 로그 말고는 볼 방법이 없었습니다.
      (2026-09-27: 히든 해금 가이드가 두 번 안 보였습니다. 1차는 `TxtArtist`의 자식이라 `ImgArtistMask`에 잘렸고,
      2차는 `PnlStage`(order 2)로 옮겼더니 헤더 `Info`(order 4) 밑에 깔렸습니다. 위치는 두 번 다 맞았습니다.
      경로를 찍어 본 뒤에야 같은 캔버스·마스크 바깥이라는 답이 나왔습니다. `HiddenUnlockGuide.Placement.cs` 참고.)

- [ ] **월드 렌더러의 정렬 레이어 이름이 이 게임에 실제로 있는가?**
      없는 이름을 `sortingLayerName`에 넣으면 예외 없이 `Default`(ID 0)로 들어갑니다. 순서 값은 그 `Default` 안에서 비교되니,
      "뒤로 보냈다"고 믿은 오브젝트가 캐릭터 층을 덮을 수 있습니다. 런타임에서 렌더러의 `sortingLayerName`을 다시 읽어 보고,
      덮지 말아야 할 층(캐릭터 그림자 -21, 펫 -20)과 덮을 층(씬 배경 -27 이하)의 순서를 재서 정하십시오.
      (2026-12-12: BGA 쿼드가 `"Background"`/-17이었는데 게임에는 그 레이어가 없어 `Default`/-17이 되어 펫·그림자를 가림. -22로 고침)

- [ ] **다른 노트를 복제해 새 종류의 노트를 만들 때, 판정 필드까지 그 종류의 공식 값으로 맞췄는가?**
      `NoteConfigData`는 uid·type만 바꿔서는 그 노트가 되지 않습니다. 판정 범위·점수·데미지 같은 필드가
      복제 원본 값으로 남습니다. 공식 행은 `NoteDataMananger.instance.GetNoteByUid(uid)`로 얻습니다.
      (2026-10-23: 커스텀 음표·하트를 일반 노트를 복제해 만들어, 먹는 아이템이 아니라 타격 판정으로
      집계됐습니다. neon AP가 PERFECT 888 / 최고 콤보 863. 공식 곡 AP는 두 값이 같습니다.
      고친 뒤엔 정확도 계산이 먹은 음표 수를 엉뚱한 필드(`m_BluePoint`)에서 읽던 것이 드러났습니다 —
      판정이 틀린 동안엔 PERFECT에 섞여 있어 안 보였습니다. `m_MusicCount`가 맞습니다.)

- [ ] **실측이 "값이 같았다"뿐이라면, 우연히 같았을 가능성을 지웠는가?**
      두 후보가 한 번 같은 값을 냈다고 그중 하나를 출처로 확정하지 말 것. 값이 갈라지는 조건에서 다시 보거나
      게임 코드(ISIL)를 읽어 확정하십시오. ISIL은 `Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil`로
      30초 남짓에 뽑힙니다.
      (2026-08-06 실측에서 현지화 조회 index=4가 musicIndex=4와 같아 출처를 musicIndex로 정했는데,
      실제 출처는 `BaseDataObject.listIndex`였습니다. 가상 곡이 7개로 늘자 23 vs 10으로 갈라져,
      곡 선택 화면 하단에 원본 곡 제목이 나왔습니다. 2026-10-23 ISIL로 확인해 고쳤습니다.)

- [ ] **커스텀 스킨(Spine) 배율 관행을 지켰는가?** 스킨 파일은 원본의 ½ 좌표, 모드는 원본 `scale` × 2로 읽습니다.
      스킨을 새로 읽는 코드를 만들거나 배율을 고칠 때 "원본과 같은 배율"로 바꾸지 마십시오. 바꿔야 하면 캐릭터·노트를 함께 바꿉니다.
      (2026-11-11: 노트 스킨을 원본 배율 0.005로 읽었더니 반 크기로 나왔습니다. 스킨 JSON의 뼈대 위치가 원본 `.skel`의 정확히 ½이었고,
      캐릭터 주입기는 0.01 고정으로 이를 가려 왔습니다. [CUSTOM_SKIN_GUIDE.md](CUSTOM_SKIN_GUIDE.md))

- [ ] **게임 에셋을 런타임에 새로 만들어 바꿔 끼울 때, 원본 머티리얼(셰이더·속성)을 이어받고 파괴 시 하위 리소스까지 해제했는가?**
      텍스처만 바꿀 생각이어도 새 아틀라스를 셰이더 이름 하나로 만들면 원본 머티리얼의 효과가 통째로 빠집니다.
      원본 `AtlasAssetBase.PrimaryMaterial`을 `SpineAtlasAsset.CreateRuntimeInstance(…, Material, …)`에 넘기십시오.
      같은 세트라도 오브젝트마다 머티리얼이 다를 수 있으니(본체/분신) 캐시 키를 나눕니다.
      또한 `HideFlags.DontUnloadUnusedAsset`을 건 `SkeletonDataAsset`을 파괴할 때는 `Destroy(asset)`만 부르면 하위 `Material`·`Texture2D`·`SpineAtlasAsset`·`TextAsset`이 VRAM에 영구 누수됩니다 — 반드시 `CustomSkinInjector.DestroyRuntimeAsset`을 쓰십시오.
      **파괴 시점도 보십시오.** 노트는 풀링되어 같은 배틀에서 재사용되므로, 배틀 중에 교체한 옛 에셋은 화면의 노트가 아직 그 머티리얼로 그리고 있습니다. 즉시 파괴하지 말고 씬 전환까지 미룹니다(`NoteSkinInjector.RetiredAssets`).
      (2026-11-20: 캐릭터 스킨을 `Spine/Skeleton`으로 만들어 분신이 불투명하게 나옴. 2026-11-29 감사 17차: `ClearCache`/`NoteSkinInjector` 재빌드·실패 경로 누수 보강. 같은 날 감사 18차: 17차의 즉시 파괴가 배틀 중 스킨 파일 교체 때 풀링 노트의 머티리얼까지 지울 수 있어 씬 전환으로 미룸)

- [ ] **세이브 정화가 '키'뿐 아니라 '값'으로 가리키는 가상 콘텐츠도 잡는가?**
      가상 곡 uid가 필드 이름(키)으로 들어간 경우만 지우면, `Account.SelectedAlbumTagIndex=1999`처럼 **값**으로 가리키는 것이 남습니다.
      모드는 그 값을 Prefix로 우회해 멀쩡해 보이지만, 모드를 빼면 바닐라가 시작부터 깨집니다. 모드를 뺀 바닐라로 한 번 켜 보십시오.
      (2026-11-20: 바닐라에서 `RefreshStageDisplayMusics(1999)` NRE로 곡 선택 화면이 빈 채 멈춤. `SaveSelectionGuard` 추가)

- [ ] **채보·설정 파일에서 읽은 경로를 `Path.GetFileName*`로만 자르지 않았는가?**
      .NET의 `Path`는 **실행 중인 OS의 구분자만** 봅니다. 채보는 Windows에서 만들어 `#WAV` 값이 `폴더\파일.wav`인데,
      Linux·Android에서는 `\`가 구분자가 아니라 폴더 이름까지 파일 이름으로 남습니다. `'\'`와 `'/'`를 직접 자르십시오.
      (2026-11-23: `BmsWavParser.ParseWavName`이 ubuntu CI에서 UID를 못 읽어 테스트 23개가 실패. Windows에서는 멀쩡해 몰랐습니다.)

- [ ] **사용자가 만든 텍스트 파일을 UTF-8 고정이나 단순 순서 폴백으로만 읽지 않았는가?**
      메모장 'ANSI'(CP949)나 일본 BMS(Shift-JIS)로 저장된 파일은 UTF-8로 읽으면 한글·일본어가 대체 문자로 바뀌고, 한글 키는 조용히 무시됩니다.
      또한 CP949(통합완성형 UHC) 바이트 범위는 Shift-JIS 가나·한자 대부분을 희귀 확장 한글로 포함하므로, 단순 순서 폴백만 쓰면 일본어 Shift-JIS BMS가 깨진 한글(`"긡긚긣"`)로 읽힙니다.
      반드시 문자군 점수 판별이 들어간 `TextFileDecoder.ReadAllText`를 쓰십시오(BOM → 엄격 UTF-8 → CP949 vs Shift-JIS 문자군 점수 비교).
      (`config.txt`는 일찍이 CP949 폴백을 넣었지만 BMS·`info.txt`는 2026-11-26 감사 11차 전까지 UTF-8 고정이었고, Shift-JIS 충돌은 2026-11-29 감사 19차에서 해소했습니다.)

- [ ] **`FileSystemWatcher`·`Threading.Timer`를 쓰면 오류 이벤트와 콜백 겹침을 처리했는가?**
      감시자는 `Error`(버퍼 넘침 `InternalBufferOverflowException`, 폴더 접근 끊김)를 받지 않으면 그 사이 변경이 로그 없이 사라집니다.
      `Threading.Timer`는 콜백이 끝나기 전에 `Change`하면 다른 스레드에서 콜백을 겹쳐 부릅니다.
      (2026-11-25 감사 9차: `HwaResourceManager.Watcher`가 둘 다 처리하지 않아, 곡 폴더를 통째로 복사하거나 에디터가 여러 파일을
      한꺼번에 저장하면 채보 변경이 반영되지 않을 수 있었고, 같은 곡을 두 스레드가 읽어 늦게 끝난 옛 내용이 캐시를 덮을 수 있었습니다.)

- [ ] **새 소스 파일을 `docs/architecture/CODE_REFERENCE.md` 12절에 적었는가?**
      CI가 `tools/check-code-reference.ps1`로 확인하고, 빠지면 실패합니다.
      (2026-11-25: 소스 161개 중 73개가 레퍼런스 문서에 한 번도 나오지 않았습니다. 손으로만 따라가던 동안 아무도 확인하지 않았습니다.)

- [ ] **원본을 막았으면 대체품을 넣었는가?**
      게임 동작을 가로채 차단할 때는 "채울 것이 있을 때만 막기". 막아 놓고 비워두면 그 자리가 죽습니다.

- [ ] **차단 조건에 `-1` 같은 '현재 것' 표식 값을 넣지 않았는가?** 표식은 원본이 실제 값으로 바꿔 쓰므로, 그 실제 값을 풀어 보고 막으십시오.
      (2026-11-27: `RefreshStageDisplayMusics` 패치가 1999 NRE를 막으려고 `-1`(지금 태그)까지 막아, 곡 선택 화면에 들어갈 때마다 목록 갱신이 무시되고 ALL 태그가 0곡으로 남았습니다. 2026-06 도입 뒤 반년 동안 태그 패널에서 곡을 누르면 채워져서 드러나지 않았습니다. `TagRefreshRules`.)

- [ ] **꾸미기용 `Regex`의 시간 제한 예외가 호출자(채보 파싱)까지 올라가지 않는가?**
      `Regex`에 `matchTimeout`을 주면 시간 초과 때 `RegexMatchTimeoutException`을 던집니다. 제목 다듬기 같은 꾸미기 단계에서 이 예외가 새면 BMS 파싱 전체가 실패해 곡이 통째로 빠집니다.
      100ms 같은 짧은 제한은 입력이 짧아도 JIT·GC 멈춤만으로 넘을 수 있습니다. 제한은 넉넉히(1초) 두고, 치환은 `try`로 감싸 시간 초과 때 원문을 돌려주십시오.
      (2026-12-09 감사 44차: `TextNormalizer.RegexTimeout`이 100ms라 CI(ubuntu)에서 `Normalize_PreservesKoreanAndMixedText`가 시간 초과로 실패. 1초로 늘리고 원문 폴백 추가, v0.17.34.)

- [ ] **타격·프레임·노트마다 불리는 훅의 `catch`가 예외마다 스택 전체를 남기지 않는가?**
      본문을 `try`로 감싼 훅은 예외를 스스로 삼키므로 `FeatureGuard`의 실패 스로틀링이 닿지 않습니다. 게임 업데이트로 멤버가 바뀌어 매번 던지면 타격마다 스택이 찍혀 로그 I/O가 그 자체로 렉이 됩니다.
      `ModLogger.ErrorOnce(key, ...)`/`WarningOnce(key, ...)`를 쓰십시오(첫 1회만 Error/Warning, 이후는 Verbose 한 줄).
      (2026-12-09 감사 37~50차: 판정·피버·체력·BGM·Discord·곡 선택 셀·스킨 주입 등 수십 곳에서 같은 패턴을 고침.)

---

## 2. 빌드·배포

- [ ] **Mods 폴더를 눈으로 확인했는가?**
      `[AutoDeploy] Successfully deployed`는 **실제로 복사됐을 때만** 찍힙니다. 실패하면 `배포 실패` 경고가 나옵니다
      (`DeployToMods`가 `Copy`의 `CopiedFiles`를 보도록 2026-10-08에 고쳤습니다). 그래도 AGENTS.md가 요구하므로
      빌드 후 DLL이 그 폴더에 실제로 있는지 직접 확인합니다.

      ```bash
      ls -la "H:/muse dash hwa/Mods/"
      ```

- [ ] **Mods 폴더에 DLL이 하나뿐인가?**
      MelonLoader는 폴더 안의 `.dll`을 전부 로드합니다. 이름만 다른 같은 모드가 두 개 있으면
      Harmony 패치와 가상 곡 등록이 중복됩니다.

- [ ] **커밋 전 `git diff --stat`에서 한 파일이 통째로 바뀐 것으로 나오지 않는가?**
      몇 줄만 고쳤는데 수백 줄 변경으로 찍히면 줄바꿈이 깨진 것입니다. `git ls-files --eol`에서
      그 파일이 `i/-text`로 나오는지 보십시오.
      (2026-11-09: `HwaMenuBgmController.cs`와 `HIDDEN_SHEET_LOGIC.md`가 `CR CR LF`로 커밋돼 git이
      바이너리로 취급했습니다. diff는 963줄 변경으로 나와 실제로 바뀐 몇 줄을 읽을 수 없었고,
      같은 커밋에 든 스캔 제한 버그가 리뷰에서 가려졌습니다. 다음 날 CRLF로 되돌렸습니다.)

- [ ] **`AssemblyName`에 공백을 넣지 않았는가?**
      **GitHub는 릴리즈 첨부 파일 이름의 공백을 점으로 자동 변환합니다.** `gh release upload`의
      `#표시이름` 문법으로도 못 막습니다(v0.10.1에서 실측). `AssemblyName`이
      `muse dash custom chart`(공백)이던 시절, 릴리즈 에셋은 매번 `muse.dash.custom.chart.dll`로
      바뀌어 올라갔고, **내려받은 DLL과 직접 빌드한 DLL이 이름이 달라 `Mods` 폴더에 나란히 남았습니다.**
      (2026-08-20: v0.9.6 에셋이 빌드본 옆에 461,824바이트로 남아 있었습니다.)

      v0.10.1에서 `AssemblyName`을 `muse-dash-custom-chart`(하이픈)로 바꿔 해결했습니다.
      하이픈은 변환되지 않으므로 릴리즈 에셋 이름과 빌드 산출물 이름이 항상 같습니다.
      **이름을 다시 건드릴 일이 있으면 공백을 넣지 마십시오.**

- [ ] **릴리즈에 올릴 산출물은 `-c Release`로 빌드했는가?**
      Debug는 `DEBUG` 상수가 정의되고 최적화가 꺼집니다. 크기로 구분됩니다 — v0.10.1 기준 Release 469KB / Debug 503KB.
      확실히 하려면 `DebuggableAttribute`를 봅니다. Release는 `01-00-02-00-...`(값 2), Debug는 최적화 해제 비트가 켜집니다.

      ```bash
      dotnet build "muse dash test/muse dash test.csproj" -c Release
      ```

---

## 3. 실행 검증

- [ ] **로그의 `[ERROR]`를 확인했는가?** 이 한 줄이 이번 버그를 찾아낸 전부입니다.

      ```bash
      grep -c "\[ERROR\]" "H:/muse dash hwa/MelonLoader/Latest.log"
      ```

- [ ] **폴백 경로도 실제로 밟아봤는가?** ← 가장 자주 빠뜨리는 항목
      정상 경로만 확인하면 폴백은 아무도 안 밟습니다. 최소한 아래 두 상태를 각각 한 판씩 플레이합니다.

      | 상태 | 만드는 법 | 로그에서 확인 |
      | --- | --- | --- |
      | 정상 (앨범 있음) | hwa 폴더에 BMS 있는 곡 | `주입 시도 === sourceUid=0-4` 처럼 실제 원본 곡 |
      | 폴백 (앨범 없음) | hwa 폴더를 비우거나 BMS 없는 슬롯 선택 | `원본 곡을 찾지 못하여 기본 곡(0-0)으로 폴백` |

      **곡 선택 화면까지만 보고 끝내지 말 것.** 배틀에 실제로 진입해야 `StageBattleComponent.InitData` →
      `PnlBattle.GameStart` → `MusicProgressInit` 경로가 돕니다. NRE는 `GameStart` 약 5초 뒤에 터졌습니다.

- [ ] **커스텀 곡 배틀 시작 때 어긋난 소리가 들리지 않는가?** 로그에 `레디·고 감지, 커스텀 미디어 주입을 시작합니다`가 있어야 합니다.
      BGM을 `StageBattleComponent.Load` 직후에 주입·재생하면 게임 음악 시작(`FixedOffset`)보다 약 6.5초 앞서 흘러
      시작 순간에 어긋난 소리가 들렸다가 재동기화됩니다(2026-11-16). `FixedOffset`은 `FixedMusicOffset`을 인라인하므로
      후킹은 둘 다 필요합니다.

- [ ] **관찰용 Postfix 로그가 찍혔는가?**
      원본이 예외를 던지면 Harmony Postfix는 건너뛰어집니다. 그래서 **"있어야 할 로그가 없는 것"이 예외의 신호**입니다.
      예: `[ProgressBarPatch] sldProgress 슬라이더 감지됨`이 안 보이면 `MusicProgressInit`이 던진 것입니다.

---

## 4. 릴리즈 전

`.\tools\release.ps1`(검증만) → `.\tools\release.ps1 -Publish`(태그·GitHub 릴리즈)가 아래 첫 두 항목과 버전·CHANGELOG 일치를 자동으로 확인합니다(2026-11-23 추가, 2026-11-27 PowerShell 5.1 stderr `NativeCommandError` 격리 완료). 게시 전에 `ModInfo.Version`과 `CHANGELOG.md`의 `## [<버전>]` 항목을 같이 올리십시오. 나머지 항목은 여전히 손으로 봅니다.

- [ ] **`git fetch origin` 후 ahead/behind를 확인했는가?** (여러 클론에서 작업하므로 실제로 갈라진 적이 있습니다)

- [ ] **CI가 초록인가?** `gh run list --limit 3`. 로컬 테스트 통과만 보지 마십시오.
      (2026-11-23: CI는 만든 날(11-18)부터 실패 23개로 빨간불이었는데, 그동안 릴리즈 4개(v0.15.0~v0.16.0)가 나가도록 아무도 보지 않았습니다.)

- [ ] **태그가 그 커밋을 정말 포함하는가?** 날짜순 ≠ 포함 관계입니다.
      `2ac888a`(08-06)는 날짜상 앞서지만 `v0.9.1`(08-07)에 들어가지 않았고, `v0.9.2`부터 나갔습니다.

      ```bash
      git tag --contains <커밋> --sort=creatordate
      ```

- [ ] **릴리즈 노트의 영향 범위를 `--contains` 결과로 적었는가?** 기억이나 날짜로 적지 말 것.

- [ ] **에셋 재업로드 시 기존 파일을 확인했는가?** `--clobber`는 기존 에셋을 대체하고 다운로드 수를 0으로 되돌립니다.

      ```bash
      gh api repos/magjangin/muse-dash-test/releases/tags/<태그> --jq '.assets[] | {name, size, updated_at, download_count}'
      ```

---

## 5. 게임 업데이트 후

시작 로그에 `[GameVersion] 게임이 …으로 업데이트되었습니다` 경고가 보이면 이 절부터 봅니다.

- [ ] **`[PatchInstaller]`/`[PatchHealth]` 경고를 먼저 읽었는가?** 대상이 사라진 패치는 여기에 이름이 나옵니다.
- [ ] **경고가 없어도 동작이 바뀌었을 수 있다고 보았는가?** 6.7.0은 메서드를 지우지 않고 `BGM_OneShot` 소스를 새로 만들었고,
      경고 하나 없이 배틀 BGM이 겹쳤습니다(1절 "이름 부분 일치" 항목). `SignatureDumper`로 새로 덤프해 이전 덤프와 비교하십시오.
- [ ] **실기 검증을 마친 뒤 `GameVersionCheck.VerifiedGameVersion`과 [AGENTS.md](../../AGENTS.md) 인수인계 요약 1항의 버전을 함께 올렸는가?**
      MelonLoader를 올렸다면 `GameVersionCheck.VerifiedLoaderVersion`도 함께 올립니다(로더만 바꿔도 Il2Cpp 래퍼가 다시 생성됩니다).
      `GameAssembly.dll` 크기 지문(`VerifiedGameAssemblySize`)도 같이 올립니다. 버전 번호는 그대로인데
      바이너리만 바뀐 핫픽스는 `[GameVersion] GameAssembly.dll 크기…` 경고로만 드러납니다(2026-11-16 추가).
      (2026-11-14: 버전 경고를 추가했습니다. 그 전까지는 업데이트 여부를 MelonLoader 머리말의 `Game Version` 줄로만 알 수 있었습니다.)

---

## 관련 문서

- [LOGGING_AND_TROUBLESHOOTING.md](LOGGING_AND_TROUBLESHOOTING.md) — 로그 읽는 법과 로그별 의미
- [CUSTOM_CHART_GUIDE.md](CUSTOM_CHART_GUIDE.md) — hwa 폴더 구성 (폴백 경로 테스트용 상태 만들 때)
- [CAST_AND_CUSTOM_TAG_GUIDE.md](../architecture/CAST_AND_CUSTOM_TAG_GUIDE.md) — 래퍼 패턴과 가상 곡 주입 구조
