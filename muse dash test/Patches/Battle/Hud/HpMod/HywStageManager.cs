using UnityEngine;

namespace muse_dash_test
{
    public class HywStageManager
    {
        private static HywStageManager instance;
        public static HywStageManager Instance => instance;

        public HywStageManager()
        {
            instance = this;
        }

        private bool isInStage = false;
        private bool stageEnded = false;
        private UnityEngine.UI.Text targetTextComponent = null;
        private int attemptedHealthBarId = 0;
        private bool battleActive = false;
        private readonly HealthBarSearchGate searchGate = new HealthBarSearchGate();

        // 워터마크 복구 검사 주기. 매 프레임 텍스트를 읽지 않기 위한 스로틀입니다.
        private float noteEventTimer = 0f;
        private const float NoteEventCheckInterval = 0.1f;

        public bool IsInStage => isInStage;

        /// <summary>
        /// 배틀 화면(PnlBattle)이 떠 있고 결과 연출로 넘어가지 않은 상태. 체력바 발견 여부와 무관해
        /// 체력바가 없는 공식 퀴즈 기믹 곡(레전드 모드)에서도 참입니다. 끊김 계측 같은 관찰용으로만 씁니다.
        /// </summary>
        public bool IsBattleRunning => battleActive && !stageEnded;
        public static bool IsInStageStatic { get; private set; } = false;

        /// <summary>
        /// 새 스테이지 로드(`StageBattleComponent.Load`) 또는 씬 전환 시 종료 래치를 풀어 다음 판 체력바 감지를 재개합니다.
        /// </summary>
        public void NotifyBattleLoaded()
        {
            stageEnded = false;
            attemptedHealthBarId = 0;
            searchGate.Reset();
            HealthBarFinder.ResetCache();
            HywTextStyler.ResetCache();
        }

        public static void OnSceneChanged()
        {
            IsInStageStatic = false;
            instance?.ResetForSceneChange();
            HealthBarFinder.ResetCache();
            HywTextStyler.ResetCache();
        }

        private void ResetForSceneChange()
        {
            stageEnded = false;
            isInStage = false;
            IsInStageStatic = false;
            targetTextComponent = null;
            attemptedHealthBarId = 0;
            noteEventTimer = 0f;
            battleActive = false;
            searchGate.Reset();
        }

        /// <summary>
        /// 승리 연출, 결과 화면 진입, 강제 이탈 시 외부에서 즉시 스테이지 종료 상태로 전환합니다.
        /// 결과 화면 체류 중 GameMain 씬이 유지되어도 FindHealthBar(16개 이름 씬 스캔)가 반복되지 않도록 래치를 세웁니다.
        /// </summary>
        public void MarkStageEnded()
        {
            stageEnded = true;
            LeaveStage("[HywHpTextMod] 스테이지 종료 감지 (이벤트 트리거).");
        }

        /// <summary>스테이지 안이었다면 종료 상태로 바꾸고 캐시를 비웁니다. 이미 밖이면 아무것도 하지 않습니다.</summary>
        private void LeaveStage(string logMessage)
        {
            HywTextStyler.ResetCache();
            if (!isInStage) return;

            isInStage = false;
            IsInStageStatic = false;
            targetTextComponent = null;
            attemptedHealthBarId = 0;
            ModLogger.Verbose(logMessage);
        }

        public void CheckForStageAndModify()
        {
            var pnl = Il2CppAssets.Scripts.UI.Panels.PnlBattle.instance;
            bool isBattleActive = pnl != null && pnl.CurrentBattleUIComp != null && pnl.gameObject != null && pnl.gameObject.activeInHierarchy;
            battleActive = isBattleActive;

            if (!isBattleActive)
            {
                stageEnded = false;
                LeaveStage("[HywHpTextMod] 스테이지 종료 감지.");
                return;
            }

            if (stageEnded)
            {
                return;
            }

            // 이미 체력바 텍스트 컴포넌트를 확보했고 현재 씬에서 활성 상태이면
            // 매 주기 무거운 GameObject.Find 16개 씬 전체 순회 검색을 건너뜁니다.
            if (isInStage && targetTextComponent != null && targetTextComponent.gameObject != null && targetTextComponent.gameObject.activeInHierarchy)
            {
                IsInStageStatic = true;
                return;
            }

            // 체력바 컴포넌트가 파괴되었거나 비활성화(결과 화면 진입 등)되었으면 캐시를 리셋합니다.
            if (targetTextComponent != null && (targetTextComponent.gameObject == null || !targetTextComponent.gameObject.activeInHierarchy))
            {
                targetTextComponent = null;
            }

            // 체력바가 끝내 안 나오는 판(공식 퀴즈 기믹 곡의 레전드 모드 등)은 검색을 멈춰
            // 0.5초마다 이름 16개로 씬 전체를 뒤지는 검색이 판 내내 반복되지 않게 합니다.
            if (!isInStage && !searchGate.ShouldSearch())
            {
                return;
            }

            var healthBarGo = HealthBarFinder.FindHealthBar();
            bool foundHealth = healthBarGo != null;

            if (foundHealth)
            {
                searchGate.OnFound();
                int barId = healthBarGo.GetInstanceID();
                if (!isInStage)
                {
                    // 최초 진입
                    isInStage = true;
                    IsInStageStatic = true;
                    targetTextComponent = null;
                    attemptedHealthBarId = barId;

                    // 아래는 워터마크 적용만 EnableHpTextMod에 묶습니다.
                    // 위의 isInStage/IsInStageStatic 추적은 입력 오버레이·판정바·HitPoint 설치와
                    // OnGUI 게이트가 함께 쓰므로 이 설정과 무관하게 항상 돌아야 합니다.
                    if (HywHpText.ShouldApply)
                    {
                        ModLogger.Verbose("[HywHpTextMod] 스테이지 진입 감지: UI 덮어쓰기를 실행합니다.");
                        ModifyHealthBar();
                    }
                }
                else if (HywHpText.ShouldApply && targetTextComponent == null && attemptedHealthBarId != barId)
                {
                    // 재시작 감지 (새 체력바 오브젝트가 생겼는데 아직 워터마크가 붙지 않은 경우)
                    attemptedHealthBarId = barId;
                    ModLogger.Verbose("[HywHpTextMod] 스테이지 재시작 감지: UI를 다시 덮어씁니다.");
                    ModifyHealthBar();
                }
            }
            else
            {
                if (searchGate.OnMiss(Time.unscaledTime))
                {
                    ModLogger.Msg($"[HywHpTextMod] 배틀 화면이 뜬 뒤 {HealthBarSearchGate.GiveUpSeconds:F0}초 동안 체력바가 없어 이번 판은 체력바 검색을 멈춥니다 (공식 퀴즈 기믹 곡 등 체력바 없는 판).");
                }
                LeaveStage("[HywHpTextMod] 스테이지 종료 감지.");
            }
        }

        public void CheckForNoteEvents()
        {
            if (!HywHpText.ShouldApply) return;

            // 이 메서드는 MainMod.OnUpdate에서 매 프레임 호출됩니다. targetTextComponent.text 읽기는
            // IL2CPP → 관리 문자열 마샬링이라 프레임마다 새 문자열이 할당됩니다. 워터마크 복구는
            // 즉각성이 필요한 작업이 아니므로 0.1초 주기로 낮춰 인게임 GC 압력을 줄입니다.
            noteEventTimer += Time.deltaTime;
            if (noteEventTimer < NoteEventCheckInterval) return;
            noteEventTimer = 0f;

            if (targetTextComponent != null)
            {
                string currentText = targetTextComponent.text;
                
                // 초기 체력과 같은 문자열("250/250" 등)로 되돌아온 경우에도 누락 없이 즉시 복구합니다.
                if (!string.Equals(currentText, "made in 화영왕", System.StringComparison.Ordinal))
                {
                    targetTextComponent.text = "made in 화영왕";
                }
            }
        }

        private void ModifyHealthBar()
        {
            if (!HywHpText.ShouldApply) return;

            try
            {
                var textComponent = HealthBarFinder.FindHealthText();
                if (textComponent == null)
                {
                    return;
                }

                // 텍스트 컴포넌트 저장
                targetTextComponent = textComponent;

                // 텍스트 렌더링 상태 분석 디버그 로그(Verbose가 켜져 있을 때만 상위 Canvas 탐색 수행)
                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    Canvas parentCanvas = textComponent.GetComponentInParent<Canvas>();
                    if (parentCanvas != null)
                    {
                        ModLogger.Verbose($"[HywHpTextMod.Debug] 체력바 텍스트 렌더링 상태 상세 분석:");
                        ModLogger.Verbose($"  - Parent Canvas: {parentCanvas.name}");
                        ModLogger.Verbose($"  - Render Mode: {parentCanvas.renderMode}");
                        ModLogger.Verbose($"  - Sorting Layer Name: {parentCanvas.sortingLayerName}");
                        ModLogger.Verbose($"  - Sorting Order: {parentCanvas.sortingOrder}");
                        ModLogger.Verbose($"  - Local Position: {textComponent.transform.localPosition}");
                        ModLogger.Verbose($"  - World Position: {textComponent.transform.position}");
                    }
                    else
                    {
                        ModLogger.Verbose("[HywHpTextMod.Debug] 체력바 텍스트의 상위 Canvas를 찾을 수 없습니다.");
                    }
                }
                
                // 텍스트 스타일 적용
                HywTextStyler.ApplyMadeByHywStyle(textComponent);
                ModLogger.Verbose("체력바 텍스트가 성공적으로 변경되었습니다!");
            }
            catch (System.Exception ex)
            {
                ModLogger.WarningOnce("HywStageManager.UpdateText", $"체력바 수정 중 오류 발생: {ex.Message}");
            }
        }
    }
}
