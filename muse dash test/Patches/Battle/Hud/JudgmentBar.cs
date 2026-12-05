using HarmonyLib;
using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;
using Il2CppGameLogic;
using Il2CppFormulaBase;
using Il2CppPeroPeroGames.GlobalDefines;

namespace muse_dash_test
{
    public struct HitTick
    {
        public float offsetMs;
        public float timeAdded;
        public Color color;
    }

    public static class JudgmentBar
    {
        private const int MaxHitHistoryCount = 64;

        private static readonly List<HitTick> hitHistory = new List<HitTick>(MaxHitHistoryCount);
        private static float lastHitTime = -999f;
        private static Color lastHitColor = Color.white;

        // 단일 화이트 텍스처를 캐싱하여 GUI.color와 조합해 모든 단색 도형을 렌더링 (GC 및 메모리 최적화)
        private static Texture2D whiteTex;
        private static GUIStyle labelStyle;
        private static int cachedLabelFontSize = -1;
        private static bool loggedDrawError;

        private static string cachedMsText = "";

        /// <summary>
        /// 지금 판정 기록을 남길 상태인지 여부입니다.
        /// 판정바를 끄는 창구가 둘(config.txt의 '판정바표시', MelonPreferences의 EnableJudgmentBar)이라
        /// 둘 다 확인합니다.
        ///
        /// <para>노트를 칠 때마다 도는 Harmony 훅(<c>GameTouchPlay.TouchResult</c>)도 이 값을 먼저 봅니다.
        /// 그래서 <c>internal</c>입니다. 훅 쪽에서 써야 하니 접근 수준을 낮추지 마십시오.</para>
        /// </summary>
        internal static bool IsRecordingEnabled => ModConfig.EnableJudgmentBar && InputOverlay.showBar;

        /// <summary>
        /// 쌓여 있던 잔상 틱을 비웁니다. 판정바가 꺼진 것을 확인한 자리에서 부릅니다.
        /// 켜고 플레이하다 중간에 끈 경우, 목록을 줄이는 코드가 영영 실행되지 않는 것을 막습니다.
        /// </summary>
        internal static void DiscardHistory()
        {
            if (hitHistory.Count > 0) hitHistory.Clear();
            cachedMsText = "";
            lastHitTime = -999f;
        }

        /// <summary>
        /// 씬 전환 또는 스테이지 진입/재시작 시 이전 판의 잔상 틱과 텍스트/스타일 캐시를 완전히 초기화합니다.
        /// </summary>
        public static void ResetCache()
        {
            hitHistory.Clear();
            lastHitTime = -999f;
            lastHitColor = Color.white;
            cachedMsText = "";
            labelStyle = null;
            cachedLabelFontSize = -1;
            loggedDrawError = false;
        }

        /// <summary>
        /// 유효 시간이 지난 틱 및 최대 보유 상한(<see cref="MaxHitHistoryCount"/>)을 초과한 오래된 틱을 제거합니다.
        /// </summary>
        private static void TrimExpiredTicks(float now)
        {
            float duration = Mathf.Max(0.05f, InputOverlay.tickDuration);
            for (int i = hitHistory.Count - 1; i >= 0; i--)
            {
                float age = now - hitHistory[i].timeAdded;
                if (age > duration || age < -0.5f)
                {
                    hitHistory.RemoveAt(i);
                }
            }

            if (hitHistory.Count > MaxHitHistoryCount)
            {
                hitHistory.RemoveRange(0, hitHistory.Count - MaxHitHistoryCount);
            }
        }

        public static void RegisterHit(float gapInSeconds, byte result)
        {
            try
            {
                // 판정바가 꺼져 있으면 기록하지 않고, 그동안 쌓인 것도 한 번 비웁니다.
                if (!IsRecordingEnabled)
                {
                    DiscardHistory();
                    return;
                }

                // 초 단위를 밀리초 단위로 변환
                float offsetMs = gapInSeconds * 1000f;
                float absOffset = Math.Abs(offsetMs);

                // 일반 플레이에서는 게임이 실제로 판정한 등급(resultCode: 노트별 판정 범위·캐릭터 스킬 보정 반영)을
                // 그대로 따라가며, 강제 퍼펙트 활성 시에는 resultCode가 강제 승격되므로 실제 타이밍(±50/±130ms)을 표시합니다.
                bool useOffsetFallback = ModConfig.EnableForcePerfect && ForcePerfectState.Enabled;
                bool isPerfect;
                bool isGreat;
                if (useOffsetFallback)
                {
                    isPerfect = absOffset <= 50f;
                    isGreat = !isPerfect && absOffset <= 130f;
                }
                else
                {
                    isPerfect = result == (byte)TaskResult.Prefect;
                    isGreat = result == (byte)TaskResult.Great;
                }

                // 판정에 따른 마커 색상 지정
                Color tickColor;
                if (isPerfect)
                {
                    // Perfect: 눈에 띄는 화사한 황금색
                    tickColor = new Color(1f, 0.82f, 0f);
                }
                else if (isGreat)
                {
                    // Great: 산뜻한 연두/초록색
                    tickColor = new Color(0.25f, 0.85f, 0.3f);
                }
                else
                {
                    // 그 외 (Cool / Early·Late)
                    if (offsetMs < 0f)
                    {
                        // Early: 시원한 하늘색
                        tickColor = new Color(0.2f, 0.6f, 0.95f);
                    }
                    else
                    {
                        // Late: 강렬한 빨간색
                        tickColor = new Color(0.95f, 0.25f, 0.25f);
                    }
                }

                // 최근 기록 갱신
                lastHitTime = Time.time;
                lastHitColor = tickColor;

                // OnGUI 매 프레임 문자열 할당을 방지하기 위해 히트 등록 시점에 1회만 문자열 생성
                if (InputOverlay.barResponsive)
                {
                    if (isPerfect)
                    {
                        if (absOffset <= 5f) cachedMsText = "완벽해요! (0ms)";
                        else if (absOffset <= 25f) cachedMsText = "정말 최고에요!";
                        else cachedMsText = "퍼펙트!";
                    }
                    else if (isGreat)
                    {
                        cachedMsText = absOffset <= 90f ? "잘했어요!" : "좋아요!";
                    }
                    else if (offsetMs < 0f)
                    {
                        cachedMsText = "조금 빨라요!";
                    }
                    else
                    {
                        cachedMsText = "조금 느려요!";
                    }
                }
                else
                {
                    string sign = offsetMs >= 0f ? "+" : "";
                    cachedMsText = $"{sign}{offsetMs.ToString("F0", System.Globalization.CultureInfo.InvariantCulture)} ms";
                }

                // 역사 기록 추가 (잔상 틱용)
                hitHistory.Add(new HitTick
                {
                    offsetMs = offsetMs,
                    timeAdded = lastHitTime,
                    color = tickColor
                });

                // 정리를 그리기 쪽에만 맡기지 않습니다. 목록을 늘리는 곳이 여기뿐이므로
                // 여기서 함께 줄이면 그리기가 도는지와 무관하게 길이가 유지됩니다.
                TrimExpiredTicks(lastHitTime);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[JudgmentBar] 히트 데이터 등록 중 에러: {ex.Message}");
            }
        }

        public static void DrawJudgmentBar()
        {
            Color prevColor = GUI.color;
            try
            {
                if (!IsRecordingEnabled)
                {
                    DiscardHistory();
                    return;
                }

                // 1. 유효 시간이 지난 틱 제거.
                //    새 입력이 없어도 남은 잔상이 사라져야 하므로 그리기 쪽에도 그대로 둡니다.
                //    tickDuration <= 0 설정으로 0f/0f NaN 알파가 나오지 않도록 최소 0.05초로 보정합니다.
                float duration = Mathf.Max(0.05f, InputOverlay.tickDuration);
                float now = Time.time;
                TrimExpiredTicks(now);

                // 2. 화이트 텍스처 초기화 (유니티 내장 정적 싱글톤 활용으로 할당/메모리 제거)
                if (whiteTex == null)
                {
                    whiteTex = Texture2D.whiteTexture;
                }

                // 3. 레이아웃 크기 및 좌표 산정 (화면 하단 중앙)
                float screenWidth = Screen.width;
                float screenHeight = Screen.height;
                float barW = InputOverlay.barWidth;
                float barH = InputOverlay.barHeight;
                
                float centerX = screenWidth / 2f;
                float y = screenHeight - InputOverlay.barOffsetFromBottom - barH;

                // 키뷰어와 판정바가 동시에 활성화된 경우, 판정바를 키뷰어의 상단에 붙여서 연동 배치합니다.
                float overlayTopY = InputOverlay.GetOverlayTopY();
                if (overlayTopY > 0f)
                {
                    y = overlayTopY - barH - 10f; // 10px 마진 추가
                }

                // 4. 배율 설정 (가로 크기가 나타내는 최대 범위는 ±150ms)
                float maxMsRange = 150f;
                float scale = (barW / 2f) / maxMsRange;

                // 5. 판정바 트랙 배경 및 가이드라인 그리기
                // (1) 전체 배경 트랙 그리기 (±150ms 범위)
                DrawColorRect(new Rect(centerX - barW / 2f, y, barW, barH), new Color(0.08f, 0.08f, 0.08f, 0.6f));

                // (2) Great 범위 박스 시각화 (±130ms)
                float greatW = 130f * 2f * scale;
                DrawColorRect(new Rect(centerX - greatW / 2f, y + 1f, greatW, barH - 2f), new Color(0.6f, 0.55f, 0.15f, 0.15f));

                // (3) Perfect 범위 박스 시각화 (±50ms)
                float perfectW = 50f * 2f * scale;
                DrawColorRect(new Rect(centerX - perfectW / 2f, y + 1f, perfectW, barH - 2f), new Color(0.15f, 0.65f, 0.75f, 0.22f));

                // (4) 센터 Perfect 중심선 (0ms)
                DrawColorRect(new Rect(centerX - 1f, y - 3f, 2f, barH + 6f), Color.white);

                // 6. 히트 잔상 틱들 렌더링
                for (int i = 0; i < hitHistory.Count; i++)
                {
                    var tick = hitHistory[i];
                    float ms = Mathf.Clamp(tick.offsetMs, -maxMsRange, maxMsRange);
                    float tickX = centerX + (ms * scale);

                    // 남은 시간에 비례하여 알파(투명도) 페이드아웃 적용
                    float elapsed = now - tick.timeAdded;
                    float alpha = Mathf.Clamp01(1f - (elapsed / duration));

                    Color finalColor = new Color(tick.color.r, tick.color.g, tick.color.b, alpha * 0.9f);
                    
                    // 틱 라인 그리기 (약간 더 굵게 1.5px 정도로 정렬)
                    DrawColorRect(new Rect(tickX - 1f, y - 1f, 2f, barH + 2f), finalColor);
                }

                // 7. 실시간 ms 오차 텍스트 출력 (캐싱된 문자열 사용으로 GC 할당 0)
                float textElapsed = now - lastHitTime;
                if (textElapsed >= 0f && textElapsed < duration && !string.IsNullOrEmpty(cachedMsText))
                {
                    string msText = cachedMsText;

                    // 페이드아웃 효과 적용
                    float alpha = Mathf.Clamp01(1f - (textElapsed / duration));
                    
                    if (labelStyle == null)
                    {
                        labelStyle = new GUIStyle(GUI.skin.label);
                        labelStyle.fontStyle = FontStyle.Bold;
                        labelStyle.alignment = TextAnchor.MiddleCenter;
                        // 기본 텍스트 색상을 흰색으로 1회 고정하고 실제 색상은 GUI.color로 곱해
                        // 매 프레임 labelStyle.normal.textColor 접근에 따른 IL2CPP GUIStyleState 래퍼 할당을 제거합니다.
                        labelStyle.normal.textColor = Color.white;
                        cachedLabelFontSize = -1;
                    }
                    int targetFontSize = (int)InputOverlay.barFontSize;
                    if (cachedLabelFontSize != targetFontSize)
                    {
                        labelStyle.fontSize = targetFontSize;
                        cachedLabelFontSize = targetFontSize;
                    }
                    
                    // 섀도우 텍스트 효과 (가독성을 위한 검은 외곽선 역할)
                    float offset = 1.5f;
                    Rect labelRect = new Rect(centerX - 100f, y - 25f, 200f, 20f);
                    GUI.color = new Color(0f, 0f, 0f, alpha * 0.8f);
                    GUI.Label(new Rect(labelRect.x - offset, labelRect.y - offset, labelRect.width, labelRect.height), msText, labelStyle);
                    GUI.Label(new Rect(labelRect.x + offset, labelRect.y - offset, labelRect.width, labelRect.height), msText, labelStyle);
                    GUI.Label(new Rect(labelRect.x - offset, labelRect.y + offset, labelRect.width, labelRect.height), msText, labelStyle);
                    GUI.Label(new Rect(labelRect.x + offset, labelRect.y + offset, labelRect.width, labelRect.height), msText, labelStyle);

                    // 전면 메인 컬러 텍스트
                    GUI.color = new Color(lastHitColor.r, lastHitColor.g, lastHitColor.b, alpha);
                    GUI.Label(labelRect, msText, labelStyle);
                }
            }
            catch (Exception ex)
            {
                if (!loggedDrawError)
                {
                    loggedDrawError = true;
                    ModLogger.Error($"[JudgmentBar] OnGUI 드로우 에러 (이후 생략): {ex.Message}");
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        private static void DrawColorRect(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, whiteTex);
            GUI.color = Color.white;
        }
    }

    // ==========================================
    // 플레이어의 히트 판정 발생 시 오차ms 연동 훅
    // ==========================================

    [HarmonyPatch(typeof(GameTouchPlay), nameof(GameTouchPlay.TouchResult),
        new Type[] { typeof(int), typeof(byte), typeof(uint), typeof(TimeNodeOrder), typeof(bool), typeof(bool) })]
    public static class GameTouchPlay_TouchResult_JudgmentBar_Patch
    {
        private static bool loggedError;

        public static bool Prepare() => ModConfig.EnableJudgmentBar;
        public static void Postfix(GameTouchPlay __instance, int idx, byte resultCode, uint actionType, TimeNodeOrder tno, bool isSkill, bool isElfinSkill)
        {
            try
            {
                if (!JudgmentBar.IsRecordingEnabled)
                {
                    JudgmentBar.DiscardHistory();
                    return;
                }

                // 실제 타격 판정(Cool=2, Great=3, Prefect=4)만 판정바에 기록합니다.
                // TaskResult: None=0, Miss=1, Cool=2, Great=3, Prefect=4, JumpOver=5, Fever=6
                if (tno == null) return;
                if (resultCode != (byte)TaskResult.Prefect
                    && resultCode != (byte)TaskResult.Great
                    && resultCode != (byte)TaskResult.Cool)
                {
                    return;
                }

                // 롱노트 누르고 있는 도중(isLongPressing), 롱노트 뗄 때(isLongPressEnd), 연타 도중(isMuling) 틱은 제외 (버그 방지)
                if (tno.isLongPressing || tno.isLongPressEnd || tno.isMuling) return;

                var music = GameGlobal.gGameMusic;
                if (music == null) return;

                // tno.md는 값 타입(MusicData)이라 읽을 때마다 구조체 전체가 새 박스로 복사됩니다.
                // 타격마다 도는 훅이므로 한 번만 읽습니다. 박싱 getter는 null을 돌려주지 못해서,
                // 예전에 있던 `tno.md == null` 검사는 박스 하나를 더 만들 뿐 늘 거짓이었습니다(CHECKLIST 참고).
                var md = tno.md;

                // Il2CppSystem.Decimal의 명시적 float 캐스트를 우선 사용하여 매 노트 타격마다
                // md.tick.ToString() 문자열 할당이 발생하는 것을 방지합니다.
                float tickVal = (float)md.tick;

                // 게임이 실제 판정 칸 조회에 쓰는 시각은 키 입력 순간 캡처한 GameGlobal.gTouch.tickTime입니다.
                // 스킬/엘핀 자동 타격은 키 입력이 아니므로 이전 키 시각을 빌리지 않고,
                // 오토플레이 등 KeyHandler를 거치지 않는 경로는 0.25초 이내일 때만 우선 사용하고 아니면 m_LastMusicTick으로 폴백합니다.
                float lastMusicSec = music.m_LastMusicTick / 1000f;
                bool allowTouchTick = !isSkill && !isElfinSkill;
                var touch = allowTouchTick ? GameGlobal.gTouch : null;
                float touchTick = touch != null ? touch.tickTime : 0f;
                float inputTimeSec = JudgmentBarRules.ResolveInputTimeSeconds(
                    lastMusicSec, touchTick, touch != null, isSkill, isElfinSkill);

                // 오차(초 단위) 계산: inputTimeSec - tickVal
                float gap = inputTimeSec - tickVal;

                // 판정바 모듈에 등록
                JudgmentBar.RegisterHit(gap, resultCode);
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModLogger.Error($"[JudgmentBar.Hook] TouchResult Postfix 예외 (이후 생략): {ex}");
                }
            }
        }
    }
}
