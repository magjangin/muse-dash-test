# muse dash test (AGENTS.md)

Muse Dash 커스텀 채보·미디어·스킨·오프라인 보존 기능을 제공하는 C# Harmony 모드(`muse-dash-custom-chart.dll`) 저장소입니다.  
대상 환경은 **Muse Dash `6.7.0`** · **Unity `2019.4.41f1` (Il2Cpp)** · **MelonLoader `v0.7.3`**이며, 작업 사본은 `H:\muse dash hwa`에 버전 고정되어 있습니다.  
(최신 릴리스: `v0.18.6`, 로직 테스트 339개 통과)

## 핵심 불변 규칙 (Always-On Invariants)

1. **원격 동기화 · 브랜치 · 커밋**: 시작 전 `git fetch origin` + `git status -sb`로 `origin/main` 대비 `ahead/behind`를 확인합니다(behind면 pull/rebase, diverged면 중단 후 사용자 확인). 모드 코드 변경은 기능 브랜치에서 진행하고(단순 문서/명시 요청만 `main` 허용), 작업 후 항상 커밋합니다.
2. **푸시 · 브랜치 보호**: 원격 `origin` 푸시·`--force`·브랜치 삭제는 사용자의 명시적 요청/승인 없이 절대 실행하지 않습니다.
3. **리팩토링 · 체크리스트**: 소스 파일이 600줄을 초과하면 새 로직 추가 전 분리하며, 요청 없는 한 동작을 보존합니다. 코드 완료 및 릴리스 전 [CHECKLIST.md](docs/guides/CHECKLIST.md)(특히 `0-0` 폴백 배틀 진입 및 `Mods/` 배포 확인)를 점검합니다.
4. **Il2Cpp 분석 · 버전 고정**: `GameVersionCheck`(`6.7.0`, `GameAssembly.dll` `67470336`B, `0.7.3`)를 유지합니다. 시그니처는 `Decompiled/`·`cpp2il_out`, 본문은 `Cpp2IL` ISIL, 의사코드는 `pe_slice.py`로 함수만 잘라 REA(`ghidra`)로 분석합니다(`GameAssembly.dll` 통째 열기 금지).
5. **패치 격리 · 예외 안전 · 네이밍**: `[assembly: HarmonyDontPatchAll]` + `PatchInstaller.ApplyAll` + `FeatureGuard`로 격리하고 모든 Prefix/Postfix 본문은 `try`로 감쌉니다. 훅 예외는 `ErrorOnce`/`WarningOnce` 첫 1회만 기록하고, Info 로그는 작업당 1줄만 출력합니다. 패치는 `Patches/<기능>/`(`Diagnostics/`는 관찰 전용), 네임스페이스는 `muse_dash_test` 하나로 통일합니다.
6. **미디어 · 판정 · 세이브 · 스킨**: 강제 퍼펙트 시 `isPerfectNode` 변경 금지, `FixedMusicOffset` 단독 후킹 금지(`FixedOffset` 인라인), `sldProgress.value` 역-시크 금지, 메뉴 미리듣기 즉시 파괴/풀 디코딩 금지, `DataManager.Save` 시 `1999` 바닐라 치환(`SaveSelectionGuard`), Spine 스킨은 좌표 ½ / `scale` × 2 규약을 준수합니다.
7. **GitHub 릴리스 에셋 규칙**: 릴리스 첨부는 zip으로 묶지 않고 빌드된 `.dll` 파일(`muse-dash-custom-chart.dll`) 자체를 개별 에셋으로 올립니다.

## 빌드 · 테스트 · 실행

- **빌드 & 자동 배포**: `dotnet build` 또는 `.\build.bat` → `H:\muse dash hwa\Mods\muse-dash-custom-chart.dll`
- **배포 확인**: 빌드 출력의 `[AutoDeploy] Successfully deployed` 및 `ls -la "H:/muse dash hwa/Mods/"` 확인
- **로직 테스트**: `.\run-logic-tests.bat` (끝나면 CI와 같은 문서 검사 `tools/check-code-reference.ps1`까지 돕니다. 새 `.cs` 파일을 만들면 `CODE_REFERENCE.md` 12장에 한 줄 적어야 통과합니다)
- **릴리스 발행**: `ModInfo.Version`·`CHANGELOG.md` 갱신 및 `main` 머지 후 게임 설치 PC에서 `.\tools\release.ps1 -Publish` 실행 (`2>&1` 래핑 금지, GitHub Actions 빌드 불가)

## 상세 문서 라우팅 (docs/handover/)

| 문서 | 다루는 내용 |
| --- | --- |
| [workflow-and-git-rules.md](docs/handover/workflow-and-git-rules.md) | 600줄 리팩토링, `CHECKLIST.md` 기준, Git 동기화·브랜치·푸시, 빌드·릴리스(`.dll` 첨부) 절차 |
| [environment-and-decompile.md](docs/handover/environment-and-decompile.md) | `6.7.0` 고정 환경(`GameVersionCheck`), `Cpp2IL`/ISIL/`pe_slice.py`/REA 분석 경로, 스킨·UI 실측 경로 |
| [architecture-hooks-and-dead-ends.md](docs/handover/architecture-hooks-and-dead-ends.md) | 패치 격리·판정·미디어·세이브·스킨·네이밍 설계 원칙, 핵심 훅 목록, 대표 막다른 길 |
| [release-history.md](docs/handover/release-history.md) | `v0.17.27`~`v0.18.4` 최근 릴리스, 전수 감사 요약, 실측/미확인 상태 이력 |

### 기존 핵심 레퍼런스 문서

- [HANDOVER_NOTES.md](docs/architecture/HANDOVER_NOTES.md) — 상세 설계 의도 · 핵심 훅 · 막다른 길 27건 전체
- [CODE_REFERENCE.md](docs/architecture/CODE_REFERENCE.md) · [SPINE_STRUCTURE.md](docs/architecture/SPINE_STRUCTURE.md) · [AUDIT_2026-11-14.md](docs/architecture/AUDIT_2026-11-14.md)
- [NOTE_REFERENCE.md](docs/guides/NOTE_REFERENCE.md) · [CHANGELOG.md](CHANGELOG.md) · [README.md](README.md)
