# 게임 환경 고정 · 런타임 · 디컴파일 가이드

이 문서는 대상 게임의 고정 버전 정보, Il2Cpp 디컴파일·정적/의사코드 분석 환경 및 커스텀 스킨 원본/배포 경로를 정리합니다.

## 1. 대상 게임 버전 및 고정 환경

- **게임 버전:** Muse Dash `6.7.0`
- **엔진:** Unity `2019.4.41f1`
- **모드 로더:** MelonLoader `v0.7.3`
- **작업용 게임 사본 경로:** `H:\muse dash hwa` (Steam 밖 독립 사본으로 운영하며 자동 업데이트 차단)
- **런타임 버전 검증 상수 (`GameVersionCheck`):**
  - `VerifiedGameVersion` = `6.7.0`
  - `VerifiedGameAssemblySize` = `67470336`
  - `VerifiedLoaderVersion` = `0.7.3`

## 2. 런타임 백엔드 및 디컴파일 · 리버싱 경로

- **런타임 백엔드:** Il2Cpp
- **관리형 시그니처 참조:**
  - `Decompiled/` (SignatureDumper 산출물)
  - `H:\muse dash hwa\MelonLoader\Dependencies\Il2CppAssemblyGenerator\Cpp2IL\cpp2il_out` (`ilspycmd -t <타입>` 으로 조회)
- **메서드 본문 ISIL 덤프:**
  ```powershell
  Cpp2IL.exe --game-path "H:/muse dash hwa" --output-as isil --output-to <폴더>
  ```
- **네이티브 의사코드 분석 (Ghidra / REA):**
  - `H:\source\repos\rea-hwa\tools\pe_slice.py`로 대상 함수만 잘라낸 조각 PE를 만든 뒤 REA `open_binary` (`provider_id: "ghidra"`)로 분석합니다.
  - **주의:** `GameAssembly.dll`을 통째로 `open_binary`로 열면 시간 초과가 발생하므로 반드시 슬라이싱 후 분석합니다.

## 3. 커스텀 스킨 · UI 실측 환경 경로

- **커스텀 Spine 스킨 원본 폴더:**
  - `H:\유튜브 곡 모음\음악원본 저작권 O\뮤즈대쉬\내 커스텀 스킨\`
- **커스텀 Spine 스킨 배포 폴더:**
  - 캐릭터 세트: `H:\muse dash hwa\skin test\character\{세트}\`
  - 노트 스켈레톤: `H:\muse dash hwa\skin test\note\{스켈레톤}\`
  - 주의: 스킨 경로를 찾을 때 드라이브 전체 검색을 하지 마십시오.
- **UI 레이아웃 실측 도구 (임시):**
  - UI 실측이 필요할 때는 `UnityInfoBridge`를 `Mods` 폴더에 임시로 넣어 측정하고 작업이 끝나면 반드시 제거합니다.
