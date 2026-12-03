using MelonLoader;
using System;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using UnityEngine.UI;

namespace muse_dash_test.Patches
{
    public static class VictoryFlowGuard
    {
        private static bool isEndReached = false;
        private static int guardGeneration;

        public static void StartGuard()
        {
            isEndReached = false;
            int gen = ++guardGeneration;
            MelonCoroutines.Start(CheckTimeout(gen));
        }

        public static void MarkCompleted()
        {
            isEndReached = true;
            guardGeneration++;
        }

        private static System.Collections.IEnumerator CheckTimeout(int generation)
        {
            yield return new UnityEngine.WaitForSeconds(6.0f);
            if (generation == guardGeneration && !isEndReached)
            {
                ModLogger.Msg("ℹ️ [APMod.Guard] 승리 연출 후 결과 화면 진입이 스킵되었거나 이탈(재시작/퇴장)되었습니다.");
            }
        }
    }

    // 잠깐 뜨는 풀콤보 배너를 가로채, 조건이 맞으면 ALL PERFECT로 바꿉니다.
    [HarmonyPatch(typeof(Il2CppAssets.Scripts.UI.GameMain.PnlVictory2dManager), nameof(Il2CppAssets.Scripts.UI.GameMain.PnlVictory2dManager.OnShowVictory), new Type[] { typeof(Il2CppSystem.Object), typeof(Il2CppSystem.Object), typeof(Il2CppReferenceArray<Il2CppSystem.Object>) })]
    public class PnlVictory2dManager_OnShowVictory_Patch
    {
        public static void Postfix(Il2CppAssets.Scripts.UI.GameMain.PnlVictory2dManager __instance, Il2CppSystem.Object sender, Il2CppSystem.Object rev, Il2CppReferenceArray<Il2CppSystem.Object> pars)
        {
            // 커스텀 BGM/BGA는 여기서 멈추지 않습니다. 게임은 승리 배너를 음원 끝 약 3초 전에 띄우고(GameMusic.BattleEnd),
            // 음원이 끝나는 순간 StageBattleComponent.End를 부릅니다. 바닐라처럼 배너 동안 곡 꼬리를 끝까지 들려주고,
            // 정지는 End/Exit/Release Postfix의 StopMedia가 맡습니다(2026-11-21 사용자 결정, 예전엔 여기서 끊어 3초가 잘렸음).
            // 커스텀 기록 저장은 AP 배너 설정과 무관하게 항상 실행합니다(아래 게이트 앞).

            // [인게임 오버레이 정리] 스테이지 클리어 연출 시작 시 인게임 키 뷰어와 판정바가 결과 화면에 잔존하지 않도록 즉시 종료 처리합니다.
            try
            {
                HywStageManager.Instance?.MarkStageEnded();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod] 스테이지 종료 상태 알림 중 예외: {ex}");
            }

            // [기록 1단계] 커스텀 곡이면 별도 record/ 폴더에 플레이 결과를 저장합니다.
            // 배너 UI(__instance) 유무, AP 설정과 무관하게 기록은 남도록 여기서 먼저 처리합니다.
            try
            {
                TrySaveCustomRecord();
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[CustomRecordStore] 기록 저장 진입 예외: {ex}");
            }

            if (!ModConfig.EnableAPMod && !ModConfig.EnableAllGreatBanner) return;
            try
            {
                TryUpdateVictoryBanner(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod] OnShowVictory Postfix 예외 발생: {ex}");
            }
        }

        private const string CustomApObjectName = "CustomAPText";
        private const string CustomAgObjectName = "CustomAGText";
        private static readonly Color AllPerfectBannerColor = new Color(1f, 0.85f, 0f, 1f);
        private static readonly Color AllGreatBannerColor = new Color(0.25f, 0.92f, 0.35f, 1f);

        private static bool IsCustomBannerObject(string name)
        {
            return string.Equals(name, CustomApObjectName, StringComparison.Ordinal)
                || string.Equals(name, CustomAgObjectName, StringComparison.Ordinal);
        }

        // 배너 UI 필드(m_CurVictoryComp/fullCombo)가 게임 업데이트로 바뀌더라도 상위 OnShowVictory Postfix가
        // JIT 실패로 제외되어 위 TrySaveCustomRecord(커스텀 곡 기록 저장)까지 꺼지지 않도록 분리합니다.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void TryUpdateVictoryBanner(Il2CppAssets.Scripts.UI.GameMain.PnlVictory2dManager instance)
        {
            ModLogger.Verbose("[APMod] PnlVictory2dManager.OnShowVictory Postfix 감지!");
            VictoryFlowGuard.StartGuard();

            if (instance == null)
            {
                ModLogger.Msg("[APMod] __instance가 null입니다!");
                return;
            }

            var comp = instance.m_CurVictoryComp;
            if (comp == null)
            {
                ModLogger.Msg("[APMod] m_CurVictoryComp가 null입니다!");
                return;
            }

            var fcGo = comp.fullCombo; // PnlFullComboText GameObject
            if (fcGo == null)
            {
                ModLogger.Msg("[APMod] comp.fullCombo가 null입니다.");
                return;
            }

            if (ModConfig.EnableAPMod && IsAllPerfect())
            {
                ModLogger.Msg("[APMod] ★ALL PERFECT 달성!★ 승리 배너 수정 프로세스 개시.");
                ShowCustomBanner(fcGo.transform, CustomApObjectName, "ALL PERFECT !", AllPerfectBannerColor);
            }
            else if (ModConfig.EnableAllGreatBanner && IsAllGreat())
            {
                ModLogger.Msg("[AGMod] ★ALL GREAT 달성!★ 초록색 승리 배너 표시.");
                ShowCustomBanner(fcGo.transform, CustomAgObjectName, "ALL GREAT !", AllGreatBannerColor);
            }
            else
            {
                ModLogger.Msg("[APMod] 일반 풀콤보 또는 조건 미달성. 기존 FULL COMBO 문자 복원 활성화.");
                RestoreFullComboBanner(fcGo.transform);
            }
        }

        // [기록 1단계] 커스텀 곡 플레이 결과를 record/ 폴더에 저장합니다.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void TrySaveCustomRecord()
        {
            try
            {
                string uid = CustomPlaySession.Current.LastKnownMusicUid;
                if (!CustomContentIds.IsVirtualSong(uid))
                {
                    // 순정 곡은 게임 세이브가 처리하므로 우리 기록 대상이 아닙니다.
                    return;
                }

                var target = VictoryDataCache.ActiveTarget;
                if (target == null)
                {
                    ModLogger.Warning("[CustomRecordStore] ActiveTarget이 null이라 기록을 저장할 수 없습니다.");
                    return;
                }

                // 판정 수를 못 읽으면(-1) AP로 기록하지 않고, 저장 값만 0으로 둡니다(AccuracyMath.UnreadableJudgeCount).
                int perfect = AccuracyMath.CountForRecord(VictoryDataCache.ReadJudgeCount(target, "PerfectResult"));
                bool isAllPerfect = VictoryDataCache.IsAllPerfect(target, out bool isFullCombo, out int rawGreat, out int rawMiss);
                int great = AccuracyMath.CountForRecord(rawGreat);
                int miss = AccuracyMath.CountForRecord(rawMiss);
                float accuracy = target.GetAccuracy();

                // 실제 점수/최대콤보를 게임 필드(m_Score, m_MaxCombo)에서 직접 읽습니다. (추정 공식 대신)
                int score = ModReflection.GetInt(target, "Score");
                int maxCombo = ModReflection.GetInt(target, "MaxCombo");

                int difficulty = CustomRecordStore.ResolveBattleDifficulty();

                var session = CustomPlaySession.Current;
                CustomRecordStore.SaveResult(
                    uid, difficulty,
                    session.TotalStandard, session.TotalGears, session.TotalHearts, session.TotalBlueNotes,
                    perfect, great, miss,
                    score, maxCombo,
                    accuracy,
                    isFullCombo, isAllPerfect);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[CustomRecordStore] 기록 저장 시도 중 예외: {ex}");
            }
        }

        // 풀콤보이면서 Great 0, Miss 0, Cool 0이고 실제 정확도가 100%이면 ALL PERFECT로 판정합니다.
        private static bool IsAllPerfect()
        {
            if (VictoryDataCache.ActiveTarget == null)
            {
                ModLogger.Verbose("[APMod.Debug.Victory] [주의] VictoryDataCache.ActiveTarget가 null입니다! 콤보 판정을 가져올 수 없습니다.");
                return false;
            }

            var target = VictoryDataCache.ActiveTarget;
            bool isAllPerfect = VictoryDataCache.IsAllPerfect(target, out bool isFullCombo, out int greatCount, out int missCount);

            if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
            {
                ModLogger.Verbose($"[APMod.Debug.Victory] 판정 결과 확인 - FC={isFullCombo}, Great={greatCount}, Miss={missCount}, Accuracy={target.GetAccuracy()}");
            }

            return isAllPerfect;
        }

        // 풀콤보이면서 Perfect 0, Great 1 이상, Miss 0, Cool 0이면 ALL GREAT로 판정합니다.
        private static bool IsAllGreat()
        {
            var target = VictoryDataCache.ActiveTarget;
            if (target == null) return false;

            bool isAllGreat = VictoryDataCache.IsAllGreat(target, out bool isFullCombo, out int perfectCount, out int greatCount, out int missCount);
            if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
            {
                ModLogger.Verbose($"[AGMod.Debug.Victory] 판정 결과 확인 - FC={isFullCombo}, Perfect={perfectCount}, Great={greatCount}, Miss={missCount}");
            }

            return isAllGreat;
        }

        // 기존 "FULL COMBO!" 문자들과 다른 커스텀 배너를 숨기고 지정한 커스텀 배너를 표시합니다.
        private static void ShowCustomBanner(Transform fcTransform, string targetObjectName, string bannerText, Color textColor)
        {
            int hiddenCount = 0;
            for (int i = 0; i < fcTransform.childCount; i++)
            {
                var child = fcTransform.GetChild(i);
                if (child == null) continue;

                ModLogger.Verbose($"[APMod.Debug.Victory] 발견된 자식 오브젝트: index={i}, name='{child.name}', active={child.gameObject.activeSelf}");
                if (!string.Equals(child.name, targetObjectName, StringComparison.Ordinal))
                {
                    child.gameObject.SetActive(false);
                    hiddenCount++;
                }
            }
            ModLogger.Verbose($"[APMod.Debug.Victory] 기존 배너 관련 오브젝트 총 {hiddenCount}개 숨김 처리 완료.");

            var existingTransform = fcTransform.Find(targetObjectName);
            if (existingTransform != null)
            {
                existingTransform.gameObject.SetActive(true);
                ModLogger.Msg($"[VictoryBanner] 커스텀 '{bannerText}' 배너 텍스트 활성화 완료.");
                return;
            }

            CreateCustomBanner(fcTransform, targetObjectName, bannerText, textColor);
        }

        // 커스텀 승리 배너 텍스트 오브젝트를 신규 생성하고 스타일을 적용합니다.
        private static void CreateCustomBanner(Transform fcTransform, string objectName, string bannerText, Color textColor)
        {
            ModLogger.Msg($"[VictoryBanner] {objectName} 게임 오브젝트 신규 생성 프로세스 시작...");
            var bannerGo = new GameObject(objectName);
            bannerGo.transform.SetParent(fcTransform, false);

            var customTextComp = bannerGo.AddComponent<Text>();
            customTextComp.font = ResolveBannerFont();
            customTextComp.text = bannerText;
            customTextComp.fontSize = 110;
            customTextComp.alignment = TextAnchor.MiddleCenter;
            customTextComp.color = textColor;

            // 3D 입체감을 위한 그림자
            var shadow = bannerGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(6f, -6f);

            // Muse Dash UI 스타일에 맞춰 두꺼운 검은 외곽선을 더합니다.
            var outline = bannerGo.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 1f);
            outline.effectDistance = new Vector2(4f, -4f);

            var rect = bannerGo.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(1000f, 200f);
            }

            ModLogger.Msg($"[VictoryBanner] 커스텀 '{bannerText}' 배너 텍스트 생성 성공.");
        }

        // 게임플레이 중 캐싱한 프리미엄 폰트 → PnlVictory accuracyTxt → 씬 내 임의 Text → Arial 순으로 폰트를 해석합니다.
        private static Font ResolveBannerFont()
        {
            Font targetFont = VictoryDataCache.PremiumFont;
            if (targetFont != null)
            {
                ModLogger.Verbose($"[APMod.Debug.Victory] 캐싱해 둔 HUD 메인 시그니처 폰트 적용: '{targetFont.name}'");
                return targetFont;
            }

            ModLogger.Verbose("[APMod.Debug.Victory] 캐싱된 HUD 폰트가 null 상태입니다. PnlVictory에서 조회를 시도합니다.");
            var victoryPanel = GameObject.FindObjectOfType<Il2Cpp.PnlVictory>();
            if (victoryPanel != null)
            {
                // m_CurControls.accuracyTxt.font 체인을 리플렉션으로 안전하게 탐색 (필드명 변경 시 예외 없이 폴백)
                var curControls = ModReflection.GetValue(victoryPanel, "CurControls", silent: true);
                var accuracyTxt = curControls != null ? ModReflection.GetValue(curControls, "accuracyTxt", silent: true) : null;
                targetFont = accuracyTxt != null ? ModReflection.GetValue(accuracyTxt, "font", silent: true) as Font : null;
                if (targetFont != null)
                {
                    VictoryDataCache.PremiumFont = targetFont; // 다음 호출 시 FindObjectOfType 회피용 캐싱
                    ModLogger.Verbose($"[APMod.Debug.Victory] PnlVictory의 accuracyTxt에서 폰트 추출 및 캐싱 성공: '{targetFont.name}'");
                    return targetFont;
                }
            }

            var anyText = GameObject.FindObjectOfType<Text>();
            if (anyText != null && anyText.font != null)
            {
                targetFont = anyText.font;
                VictoryDataCache.PremiumFont = targetFont; // 다음 호출 시 FindObjectOfType 회피용 캐싱
                ModLogger.Msg("[APMod] 활성화된 씬 내 Text 컴포넌트에서 폰트 획득 및 캐싱 완료.");
                return targetFont;
            }

            ModLogger.Msg("[APMod] 폴백 빌트인 Arial 폰트 적용.");
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        // 일반 풀콤보/조건 미달성 시 기존 "FULL COMBO!" 문자를 복원하고 커스텀 배너들을 숨깁니다.
        private static void RestoreFullComboBanner(Transform fcTransform)
        {
            for (int i = 0; i < fcTransform.childCount; i++)
            {
                var child = fcTransform.GetChild(i);
                if (child == null) continue;
                child.gameObject.SetActive(!IsCustomBannerObject(child.name));
            }
        }

    }
}
