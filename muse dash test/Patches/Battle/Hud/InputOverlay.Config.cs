using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MelonLoader;
using UnityEngine;

namespace muse_dash_test
{
    // 설정 파일(config.txt) 생성/감시/파싱 및 오버레이 색상 텍스처 캐시.
    public static partial class InputOverlay
    {
        // 설정 파일 경로 설정
        private static readonly string configFolder = Path.Combine(MelonLoader.Utils.MelonEnvironment.GameRootDirectory, "save custom key");
        private static readonly string configPath = Path.Combine(configFolder, "config.txt");
        private static DateTime lastWriteTime = DateTime.MinValue;

        /// <summary>
        /// 같은 수정 시각에서 읽기·파싱이 실패한 횟수입니다. 메모장 등이 파일을 비우고 다시 쓰는 도중이거나 잠가 둔 순간에 읽으면
        /// 실패하는데, 예전에는 실패해도 수정 시각을 먼저 기록해 그 변경을 다음 수정 때까지 다시 읽지 않았습니다(설정이 조용히 안 바뀜).
        /// 이제 성공했을 때만 시각을 기록하고, 같은 시각에서는 <see cref="MaxParseRetriesPerWrite"/>번까지 1초 간격으로 다시 읽습니다.
        /// </summary>
        private static int failedParseCount;
        private static DateTime failedParseWriteTime = DateTime.MinValue;
        private const int MaxParseRetriesPerWrite = 5;
        // OnInitializeMelon 시점에는 Time.unscaledTime이 0이므로, 0으로 두면 첫 호출이 간격 제한에 막혀 건너뛰어집니다.
        private static float lastConfigCheckTime = float.NegativeInfinity;
        private const float ConfigCheckInterval = 1.0f; // 1초마다 실시간 변경 감지 (디스크 I/O 최적화)
        private static bool hasFailedToWrite = false;   // 쓰기/생성 실패 시 반복적인 시도 및 로그 스패밍 방지
        private static bool canonicalizeDone = false;   // 표준 형식 정규화는 세션당 1회만 (무한 재작성 방지)

        // 실제 런타임에 사용할 설정 필드 (기본값 제공)
        private static float keyWidth = 55f;
        private static float keyHeight = 55f;
        private static float spacing = 8f;
        private static float offsetFromBottom = 80f;
        private static bool showOverlay = false;
        private static float fontSize = 17f;

        // 판정바 설정 필드
        public static bool showBar = true;
        public static float barWidth = 300f;
        public static float barHeight = 10f;
        public static float barOffsetFromBottom = 130f;
        public static float barFontSize = 16f;
        public static float tickDuration = 1.2f;
        public static bool barResponsive = false;

        // 추가 설정 필드 (오토플레이 & 피버 차단 & 시네마)
        public static bool blockFever = false;
        // 오토플레이 강제 여부. config.txt의 '오토플레이' 값이 시작 직후 첫 로드부터 반영됩니다.
        public static bool forceAutoPlay = false;
        public static bool enableCinema = true;
        // BGA 영상(mp4)에 든 소리를 낼지. 기본은 켬입니다(config.txt '시네마소리=false'로 끌 수 있습니다).
        // VideoPlayer는 준비(Prepare) 때 출력 방식이 정해지므로 곡을 새로 시작할 때 반영됩니다.
        public static bool enableCinemaAudio = true;

        public static bool ToggleCinemaAudio()
        {
            enableCinemaAudio = !enableCinemaAudio;
            HwaBattleMediaController.ApplyCinemaAudioSetting(enableCinemaAudio);
            WriteConfigFile($"인게임 단축키로 시네마소리를 {(enableCinemaAudio ? "켬" : "끔")}으로 변경했습니다");
            if (File.Exists(configPath))
            {
                lastWriteTime = File.GetLastWriteTime(configPath);
            }
            return enableCinemaAudio;
        }

        // 판정 강제(올 퍼펙트) 설정. 오토플레이와 무관하게, 입력은 사람이 그대로 하고
        // 게임에 "기록되는 판정"만 Perfect로 승격시킵니다. (<see cref="ForcePerfectState"/>)
        public static bool forcePerfect = false;

        // 공식곡의 고스트 노트(UID xx=17)가 판정선 근처에서 사라지지 않도록 알파를 되돌립니다.
        // 커스텀 곡은 이 값 대신 각자의 `hwa info.txt`에 적은 '커스텀 곡 고스트 노트 보이기'를 따릅니다.
        public static bool showGhostNotes = true;

        // 공식곡에서도 5번 씬 배경·보스를 크리스마스판으로 바꿉니다(ChristmasFestival.ShouldForceForCurrentSong).
        // 노트 스킨은 이 값을 보지 않습니다(ShouldApplyNoteSkinForCurrentSong).
        // 커스텀 곡은 이 값 대신 각자의 info.txt '크리스마스' 값을 따릅니다. MelonPreferences ForceChristmas와 달리
        // BattleHelper.isChristmas(아이템·로딩 화면)는 건드리지 않습니다.
        public static bool christmasOnOfficialSongs = false;

        // 모바일 터치 및 마우스-터치 브릿지 설정 필드 (세부 좌우/반전 설정은 인게임 PnlInputMobile UI에서 직접 제어)
        public static bool enableMobileTouch = false;

        // 곡 선택창 히든 해금 조건 표시(HiddenUnlockGuide). MelonPreferences의 EnableHiddenGuide는 기능 전체의
        // 스위치이고, 이쪽은 게임 중 저장하면 바로 반영되는 사용자용 스위치입니다. 둘 다 켜져 있어야 보입니다.
        public static bool showHiddenGuide = true;

        // 'skin test/character' 캐릭터 스킨 전체를 켜고 끕니다(InjectHelper.TryInject). 노트 스킨은 보지 않습니다.
        // MelonPreferences의 EnableSpineSkin은 캐릭터·노트 스킨 기능 전체의 스위치이고, 둘 다 켜져 있어야 씌웁니다.
        // 배틀 중에는 이 파일을 다시 읽지 않으므로 다음 판부터 반영됩니다.
        public static bool enableCharacterSkin = true;

        // 재미 모드: 플레이 중 타격 오차를 분석해 결과 화면에 '에이징 커브 진단서' 카드를 표시합니다(기본 꺼짐).
        public static bool enableAgingCurve = false;

        /// <summary>
        /// 설정 파일이 변경되었거나 아직 로드되지 않았다면 실시간으로 다시 읽어옵니다. (1초 주기 스캔)
        /// </summary>
        public static void LoadConfigIfNeeded()
        {
            // 인게임 플레이 배틀 중에는 디스크 I/O 스캔을 건너뛰어 프레임 드랍을 원천 차단합니다.
            if (HywStageManager.IsInStageStatic) return;

            float currentTime = Time.unscaledTime;
            if (currentTime - lastConfigCheckTime < ConfigCheckInterval)
            {
                return;
            }
            lastConfigCheckTime = currentTime;

            try
            {
                if (!hasFailedToWrite)
                {
                    if (!Directory.Exists(configFolder))
                    {
                        Directory.CreateDirectory(configFolder);
                    }

                    if (!File.Exists(configPath))
                    {
                        WriteConfigFile("기본 설정 파일(config.txt)을 새로 생성했습니다");
                        canonicalizeDone = true;
                    }
                    else if (!canonicalizeDone)
                    {
                        // 파일을 '쓰는' 작업은 LastWriteTime을 바꿔 아래 감시 로직의 재파싱을 부릅니다.
                        // 그래서 쓰기 판정이 한 번이라도 어긋나면 "쓰기 → 재파싱 → 쓰기"가 매 폴링마다
                        // 무한 반복됩니다(실제로 그 사고가 있었습니다). 성공한 뒤에만 세션 1회 잠금을 겁니다.
                        if (EnsureCanonicalConfigFile())
                        {
                            canonicalizeDone = true;
                        }
                    }
                }

                if (File.Exists(configPath))
                {
                    DateTime currentWriteTime = File.GetLastWriteTime(configPath);
                    if (currentWriteTime != lastWriteTime)
                    {
                        if (currentWriteTime != failedParseWriteTime)
                        {
                            failedParseWriteTime = currentWriteTime;
                            failedParseCount = 0;
                        }

                        if (failedParseCount < MaxParseRetriesPerWrite)
                        {
                            if (ParseConfigFile())
                            {
                                // 읽기에 성공한 뒤에만 기록합니다(실패한 변경을 놓치지 않게).
                                lastWriteTime = currentWriteTime;
                                failedParseCount = 0;
                            }
                            else if (++failedParseCount >= MaxParseRetriesPerWrite)
                            {
                                ModLogger.Warning($"[InputOverlay] config.txt를 {MaxParseRetriesPerWrite}번 연속 읽지 못했습니다. 파일을 다시 저장하면 다시 시도합니다.");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // 1초마다 도는 폴링이라, 권한 문제처럼 계속 나는 예외는 같은 줄이 초마다 쌓였습니다. 내용이 바뀔 때만 남깁니다.
                string message = ex.Message;
                if (!string.Equals(lastConfigPollError, message, StringComparison.Ordinal))
                {
                    lastConfigPollError = message;
                    ModLogger.Error($"[InputOverlay] 설정 감지 중 예외 발생 (같은 오류는 다시 남기지 않습니다): {message}");
                }
                return;
            }

            lastConfigPollError = null;
        }

        private static string lastConfigPollError;

        /// <summary>
        /// 고스트 노트 항목의 옛 키 이름. 파일에는 더 이상 이 이름으로 쓰지 않지만
        /// (표준 이름은 <see cref="GhostNotesKey"/>), 옛 파일을 읽을 때는 계속 받아 줍니다.
        /// 표준 형식으로 다시 쓰는 순간 새 이름으로 옮겨집니다.
        /// </summary>
        private const string GhostNotesLegacyKey = "고스트노트보이기";

        private static string ReadConfigTextRobust()
        {
            if (!File.Exists(configPath)) return "";

            try
            {
                System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
            }
            catch (Exception ex) { ModLogger.Verbose($"[InputOverlay.Config] 무시된 예외: {ex.Message}"); }

            byte[] bytes = AtomicFile.ReadAllBytesShared(configPath);

            // UTF-8 BOM은 Encoding.UTF8.GetString이 걷어내지 않아 첫 글자로 남습니다(U+FEFF).
            // 이 텍스트를 다시 UTF8Encoding(true)로 쓰는 경로(이름 이관/중복 정리)가 있으므로,
            // 그대로 두면 BOM이 파일 안에 두 번 들어갑니다. 읽는 쪽에서 한 번만 걷어냅니다.
            int offset = (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) ? 3 : 0;

            // 1. UTF-8 디코딩 시도
            string utf8Text = Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset);
            if (utf8Text.Contains("오토플레이") || utf8Text.Contains("키가로크기") || utf8Text.Contains("판정바"))
            {
                return utf8Text;
            }

            // 2. CP949 (EUC-KR) 디코딩 시도 (윈도우 메모장 ANSI 저장 폴백)
            try
            {
                var cp949 = Encoding.GetEncoding(949);
                string cp949Text = cp949.GetString(bytes, offset, bytes.Length - offset);
                if (cp949Text.Contains("오토플레이") || cp949Text.Contains("키가로크기") || cp949Text.Contains("판정바"))
                {
                    ModLogger.Msg("[InputOverlay] config.txt를 CP949(EUC-KR) 인코딩으로 인식하여 로드했습니다.");
                    return cp949Text;
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[InputOverlay] CP949 디코딩 중 예외: {ex.Message}");
            }

            // 3. 위 세 대표 키워드가 없는 축약형/수동 작성 파일(UTF-16 BOM, CP949 등)은 바이트 유효성 판별기로 디코딩합니다.
            string decoded = TextFileDecoder.Decode(bytes, out string encodingName);
            if (TextFileDecoder.IsLegacyEncoding(encodingName))
            {
                ModLogger.Msg($"[InputOverlay] config.txt를 {encodingName} 인코딩으로 인식하여 로드했습니다.");
            }
            return decoded;
        }

        /// <summary>키 비교용. 설정 파일에서는 띄어쓰기를 자유롭게 쓰게 두고, 코드에서는 붙여 쓴 이름 하나로 봅니다.</summary>
        private static string StripSpaces(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (!char.IsWhiteSpace(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        private static void TryParseFloat(string val, ref float target)
        {
            if (float.TryParse(val, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsed)
                && float.IsFinite(parsed))
            {
                target = parsed;
            }
        }

        /// <summary>config.txt를 읽어 설정에 반영합니다. 파일이 없거나 비어 있거나(저장 도중) 읽기에 실패하면 false입니다.</summary>
        private static bool ParseConfigFile()
        {
            try
            {
                if (!File.Exists(configPath)) return false;

                string text = ReadConfigTextRobust();
                if (string.IsNullOrEmpty(text)) return false;

                return ParseConfigText(text);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[InputOverlay] config.txt 읽기 중 에러 발생: {ex.Message}");
                return false;
            }
        }

        /// <summary>이미 읽은 config.txt 본문을 파싱해 설정 필드에 반영합니다.</summary>
        private static bool ParseConfigText(string text)
        {
            try
            {
                if (string.IsNullOrEmpty(text)) return false;

                ModConfig.VerboseLog($"[InputOverlay] ParseConfigFile 시작. 총 문자 수={text.Length}, configPath={configPath}");

                string[] lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
                ModConfig.VerboseLog($"[InputOverlay] 분리된 줄 수={lines.Length}");

                foreach (string line in lines)
                {
                    string trimmed = line.Trim();
                    if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
                        continue;

                    int idx = trimmed.IndexOf('=');
                    if (idx <= 0) continue;

                    string key = trimmed.Substring(0, idx).Trim();
                    string val = trimmed.Substring(idx + 1).Trim();

                    // 키의 띄어쓰기는 무시합니다. '공식곡에서도 고스트 노트 보이기'처럼 읽기 좋게 적어도 되게.
                    switch (StripSpaces(key).ToLowerInvariant())
                    {
                        case "키가로크기":
                            TryParseFloat(val, ref keyWidth);
                            break;
                        case "키세로크기":
                            TryParseFloat(val, ref keyHeight);
                            break;
                        case "키간격":
                            TryParseFloat(val, ref spacing);
                            break;
                        case "하단여백":
                            TryParseFloat(val, ref offsetFromBottom);
                            break;
                        case "오버레이표시":
                            showOverlay = ParseBool(val, key, showOverlay);
                            break;
                        case "글자크기":
                            TryParseFloat(val, ref fontSize);
                            break;
                        case "공중색상":
                            airColorName = val;
                            break;
                        case "공중투명도":
                            TryParseFloat(val, ref airAlpha);
                            break;
                        case "지상색상":
                            groundColorName = val;
                            break;
                        case "지상투명도":
                            TryParseFloat(val, ref groundAlpha);
                            break;
                        case "대기색상":
                            inactiveColorName = val;
                            break;
                        case "대기투명도":
                            TryParseFloat(val, ref inactiveAlpha);
                            break;
                        case "판정바표시":
                            showBar = ParseBool(val, key, showBar);
                            break;
                        case "판정바가로크기":
                            TryParseFloat(val, ref barWidth);
                            break;
                        case "판정바세로크기":
                            TryParseFloat(val, ref barHeight);
                            break;
                        case "판정바하단여백":
                            TryParseFloat(val, ref barOffsetFromBottom);
                            break;
                        case "판정바글자크기":
                            TryParseFloat(val, ref barFontSize);
                            break;
                        case "판정바틱유지시간":
                            TryParseFloat(val, ref tickDuration);
                            break;
                        case "판정바반응형":
                            barResponsive = ParseBool(val, key, barResponsive);
                            break;
                        case "오토플레이":
                        {
                            forceAutoPlay = ParseBool(val, key, forceAutoPlay);
                            break;
                        }
                        case "피버충전금지":
                            blockFever = ParseBool(val, key, blockFever);
                            break;
                        case "시네마":
                            enableCinema = ParseBool(val, key, enableCinema);
                            break;
                        case CinemaAudioKey:
                            enableCinemaAudio = ParseBool(val, key, enableCinemaAudio);
                            HwaBattleMediaController.ApplyCinemaAudioSetting(enableCinemaAudio);
                            break;
                        case GhostNotesKey:
                        case GhostNotesLegacyKey:
                            showGhostNotes = ParseBool(val, key, showGhostNotes);
                            break;
                        case ChristmasOfficialKey:
                            christmasOnOfficialSongs = ParseBool(val, key, christmasOnOfficialSongs);
                            break;
                        case "강제퍼펙트":
                        case "올퍼펙트":
                        case "allperfect":
                        {
                            bool previous = forcePerfect;
                            forcePerfect = ParseBool(val, key, forcePerfect);
                            if (previous != forcePerfect)
                            {
                                ForcePerfectState.OnSettingChanged(forcePerfect);
                            }
                            break;
                        }
                        case "모바일터치조작":
                        case "모바일터치":
                            enableMobileTouch = ParseBool(val, key, enableMobileTouch);
                            break;
                        case "히든해금표시":
                        {
                            bool previous = showHiddenGuide;
                            showHiddenGuide = ParseBool(val, key, showHiddenGuide);
                            if (previous != showHiddenGuide)
                            {
                                // 곡을 다시 고르지 않아도 선택창에 떠 있는 문구를 바로 켜고 끕니다(파일 머리말의 "약 1초 안에 반영").
                                // 실패해도 설정 파싱을 끊지 않도록 가이드와 같은 FeatureGuard 이름으로 격리합니다.
                                FeatureGuard.Run("UI.HiddenGuide", HiddenUnlockGuide.OnToggleChanged);
                            }
                            break;
                        }
                        case CharacterSkinKey:
                            enableCharacterSkin = ParseBool(val, key, enableCharacterSkin);
                            break;
                        case AgingCurveKey:
                        case "에이징커브":
                        case "agingcurve":
                        {
                            bool previous = enableAgingCurve;
                            enableAgingCurve = ParseBool(val, key, enableAgingCurve);
                            if (previous && !enableAgingCurve)
                            {
                                AgingCurveSession.ResetSession();
                            }
                            break;
                        }
                    }
                }

                keyWidth = Math.Max(8f, keyWidth);
                keyHeight = Math.Max(8f, keyHeight);
                fontSize = Math.Clamp(fontSize, 8f, 200f);
                airAlpha = Math.Clamp(airAlpha, 0f, 100f);
                groundAlpha = Math.Clamp(groundAlpha, 0f, 100f);
                inactiveAlpha = Math.Clamp(inactiveAlpha, 0f, 100f);
                barWidth = Math.Max(20f, barWidth);
                barHeight = Math.Max(4f, barHeight);
                barFontSize = Math.Clamp(barFontSize, 8f, 200f);
                tickDuration = Math.Max(0.05f, tickDuration);

                string active = LogFormatRules.FormatActiveOptions(
                    ("오버레이", showOverlay),
                    ("판정바", showBar),
                    ("오토플레이", forceAutoPlay),
                    ("피버금지", blockFever),
                    ("시네마", enableCinema),
                    ("시네마소리", enableCinemaAudio),
                    ("강제퍼펙트", forcePerfect),
                    ("고스트노트", showGhostNotes),
                    ("공식크리스마스", christmasOnOfficialSongs),
                    ("모바일터치", enableMobileTouch),
                    ("히든해금", showHiddenGuide),
                    ("캐릭터스킨", enableCharacterSkin),
                    ("에이징커브", enableAgingCurve));
                ModLogger.Msg($"[Config] 설정 적용 | 활성 옵션: {active}");
                ModLogger.Verbose($"[InputOverlay] 세부 설정 값 (키크기={keyWidth}x{keyHeight}, 하단여백={offsetFromBottom}, 판정바={showBar}, 오토플레이={forceAutoPlay}, 피버충전금지={blockFever}, 시네마={enableCinema}, 시네마소리={enableCinemaAudio}, 강제퍼펙트={forcePerfect}, 고스트노트={showGhostNotes}, 공식곡크리스마스={christmasOnOfficialSongs}, 모바일터치={enableMobileTouch}, 히든해금표시={showHiddenGuide}, 캐릭터커스텀스킨={enableCharacterSkin}, 에이징커브진단={enableAgingCurve})");
                UpdateTextures();
                return true;
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[InputOverlay] 설정 파일 파싱 중 에러 발생: {ex.Message}");
                return false;
            }
        }
        /// <summary>
        /// true/false, on/off, 켜짐/끔, 1/0 형식을 모두 인식하는 bool 파싱 헬퍼.
        /// 파싱 실패 시 경고 로그를 남기고 기존 값(fallback)을 유지합니다.
        /// </summary>
        private static bool ParseBool(string val, string key, bool fallback)
        {
            if (string.IsNullOrWhiteSpace(val))
            {
                ModLogger.Warning($"[InputOverlay] '{key}' 값이 비어 있습니다. 기존 값({fallback}) 유지.");
                return fallback;
            }

            string trimmed = val.Trim();
            if (string.Equals(trimmed, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, "on", StringComparison.OrdinalIgnoreCase)
                || trimmed == "켜짐"
                || trimmed == "1")
            {
                ModConfig.VerboseLog($"[InputOverlay] '{key}' → true (입력값: '{val}')");
                return true;
            }
            if (string.Equals(trimmed, "false", StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, "off", StringComparison.OrdinalIgnoreCase)
                || trimmed == "끔"
                || trimmed == "0")
            {
                ModConfig.VerboseLog($"[InputOverlay] '{key}' → false (입력값: '{val}')");
                return false;
            }

            ModLogger.Warning($"[InputOverlay] '{key}' 파싱 실패: '{val}'은 인식할 수 없는 값입니다. (true/false/on/off/켜짐/끔/1/0 중 하나를 사용하세요) 기존 값({fallback}) 유지.");
            return fallback;
        }
    }
}
