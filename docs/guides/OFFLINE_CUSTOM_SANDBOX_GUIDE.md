[한국어](OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [English](../../docs-en/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [日本語](../../docs-ja/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md) · [简体中文](../../docs-zh-CN/guides/OFFLINE_CUSTOM_SANDBOX_GUIDE.md)

# 🧪 오프라인 커스텀 및 개인 연구용 샌드박스 구성 가이드

본 문서는 로컬 테스트 환경에서 오프라인 커스텀 채보 및 보스 연출 실험을 원활하게 진행하기 위해 적용된 **오프라인 샌드박스 구성**의 동작 원리와 권장 사용법에 대해 설명합니다.

---

## ⚙️ 설정 파일 (`save custom key/OFFLINE_SANDBOX.txt`)

모드를 처음 실행하면 게임 폴더 아래 `save custom key/OFFLINE_SANDBOX.txt` 파일이 기본값(**비활성화**)으로 자동 생성됩니다.

```ini
오프라인_샌드박스=비활성화
```

- **활성화하려면**: 값을 `오프라인_샌드박스=활성화`(공백 허용: `오프라인_샌드박스 = 활성화`)로 고치고 저장한 뒤 **게임을 다시 시작**합니다. 이 플래그는 시작 시 한 번 읽으며, UTF-8·UTF-16·CP949(메모장 ANSI)·Shift-JIS 인코딩을 모두 인식합니다.
- **비활성화하려면**: `오프라인_샌드박스=비활성화`로 되돌리고 게임을 다시 시작합니다.

---

## 🔍 동작 원리

본 모드는 **로컬 개발 및 개인 테스트 목적**으로 스팀 연동 및 외부 네트워크 요청을 오프라인 샌드박스 환경으로 안전하게 래핑(Wrapping)하여 동작합니다(`OfflineCustomSandbox.cs`, `OfflineSandboxRules.cs`, `OfflineNetworkSandboxPatches.cs`).

1. **`SteamApps.BIsDlcInstalled` & `SteamApps.GetEarliestPurchaseUnixTime` 패치**
   - 로컬 환경에서 커스텀 곡 및 리소스를 정상적으로 초기화하고 로드할 수 있도록, 스팀 클라이언트로부터의 라이브러리 검증 호출에 대해 활성화 상태(`true`)를 시뮬레이션하고 구매 시각(`GetEarliestPurchaseUnixTime`)에 유효한 과거 Unix 타임스탬프(`1600000000u`)를 반환합니다.
2. **`SteamManager.DLCVerify` 패치 (Prefix + Postfix)**
   - 오프라인 샌드박스 내에서 내부 리소스 충돌이나 검증 루프 지연으로 인해 로컬 빌드 테스트가 중단되는 것을 방지하기 위해 호출 전후로 유효성 플래그(`m_DoSomething1 = true`, `m_DoSomething3 = true`)를 강제 주입합니다.
3. **공식 서버 요청 차단 (`OfflineNetworkSandboxPatches`)**
   - 오프라인 샌드박스가 켜져 있는 동안 `StandardNetworkRequest.Private_SendRequest`, `Il2CppPeroTools2.Commons.WebUtils.SendToUrl(PeroWebRequest)`, `ThinkingDataAnalyticsManager.InitSDK`, `GameAccountSystem.StartWebSocket`을 차단하고 `m_RetryCount = m_MaxRetryCount`로 맞춘 뒤 실패 콜백으로 넘겨, 공식 서버(`peropero.net`, `thinkingdata`)로의 HTTP 요청/재시도·웹소켓·텔레메트리와 랭킹 요청이 나가지 않도록 로컬에서 격리합니다. (Steam API 초기화 자체의 오프라인 에뮬레이션은 Goldberg Emulator 구성을 전제로 합니다.)
4. **오프라인 보라색 오류 팝업 차단 (`ShowText.ShowInfo*` · `OfflineSandboxRules.ShouldSuppressErrorToast`)**
   - 외부 서버 차단으로 인해 게임이 띄우는 보라색 토스트 배너(`-1`, 알 수 없는 오류, 게시판/네트워크 정보 오류 등)와 `[ShowInfo]` 에러 로그를 `ShowText.ShowInfo`/`ShowInfoForChineseS`/`Show` Prefix에서 원천 차단하고, 차단 사실만 Verbose 로그로 격리합니다.

> **재시작 필요 안내**: `OFFLINE_SANDBOX.txt`는 게임 시작 시 `Initialize()`에서 `Reload()`를 1회 호출해 읽으며(별도 파일 감시 없음) Harmony `Prepare()` 적용 여부를 결정합니다. 파일을 수정한 뒤에는 게임을 완전히 종료했다가 다시 시작해야 반영됩니다.

---

## 🛡️ 오프라인 샌드박스 목적 및 보안 분석

> [!IMPORTANT]
> 본 구성은 **오프라인 환경에서의 개인 연구 및 커스텀 채보 개발**을 돕기 위한 샌드박스 기능입니다. 타인의 권리를 침해하거나 상업적인 목적으로 사용되어서는 안 됩니다.

### 1. 스팀 플랫폼 연동
* 본 처리는 로컬 메모리상에서만 동작하는 시뮬레이션입니다. 스팀 플랫폼 자체의 계정 상태나 유효성에는 어떠한 영향을 주지 않으며 안전하게 격리되어 있습니다.

### 2. 인게임 온라인 제재 리스크 방지 (매우 중요)
* **주의 사항**: 오프라인 샌드박스 기능이 활성화된 상태에서 전용 곡들의 플레이 점수를 서버로 전송할 경우, 서버와의 구매 이력 대조 검증을 통해 계정 프로필이나 랭킹 제한 조치를 받을 수 있습니다.
* **권장 행동**: 오프라인 커스텀 채보 플레이 시에는 반드시 인터넷 연결을 차단하거나 오프라인 모드로 안전하게 테스트를 진행할 것을 권장합니다.

---

## 💡 오프라인 환경 권장 안전 수칙

1. **온라인 랭킹 업로드 방지**
   - 커스텀 및 연구용 곡을 플레이하는 동안에는 랭킹 점수 등록이나 클라우드 데이터 동기화 시도를 피하십시오.
2. **개발 및 개인 소장용 활용**
   - 개인 소장 채보 제작 및 보스 페이즈 연출 실험 등 본연의 연구/개발 목적으로만 활용해주시기 바랍니다.
