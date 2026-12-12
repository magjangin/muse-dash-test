using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace muse_dash_test
{
    // config.txt의 '표준 형식' 정의와 파일 쓰기 담당.
    // 이 파일 하나가 설정 파일의 레이아웃(구분선/설명/항목 순서)과 표준 여부 판정을 모두 쥡니다.
    // 값을 읽고 해석하는 쪽은 InputOverlay.Config.cs 입니다.
    public static partial class InputOverlay
    {
        /// <summary>고스트 노트 항목이 파일에 적히는 문구. 띄어쓰기는 사람이 읽기 좋으라고 넣은 것입니다.</summary>
        private const string GhostNotesKeyText = "공식곡에서도 고스트 노트 보이기";

        /// <summary>
        /// 위 문구에서 공백을 지운 비교용 키. 파일에는 띄어 적고 코드에서는 이 이름 하나로 봅니다.
        /// <b>이 둘이 어긋나면</b> 존재 검사가 영원히 실패해 파일을 매번 다시 쓰게 되므로,
        /// 문구를 바꿀 때는 반드시 두 상수를 같이 고치세요. (실제로 그 사고가 있었습니다)
        /// </summary>
        private const string GhostNotesKey = "공식곡에서도고스트노트보이기";

        /// <summary>공식곡 크리스마스 항목의 파일 문구와 비교용 키. 고스트 노트와 같이 두 상수를 함께 고치세요.</summary>
        private const string ChristmasOfficialKeyText = "공식곡에서도 크리스마스 적용하기";
        private const string ChristmasOfficialKey = "공식곡에서도크리스마스적용하기";

        /// <summary>캐릭터 스킨 항목의 파일 문구와 비교용 키. 고스트 노트와 같이 두 상수를 함께 고치세요.</summary>
        private const string CharacterSkinKeyText = "캐릭터 커스텀 스킨";
        private const string CharacterSkinKey = "캐릭터커스텀스킨";

        /// <summary>BGA 영상 소리 항목의 파일 문구이자 비교용 키(공백 없음).</summary>
        private const string CinemaAudioKey = "시네마소리";

        /// <summary>에이징 커브 진단 재미 모드 항목의 파일 문구와 비교용 키.</summary>
        private const string AgingCurveKeyText = "에이징커브진단";
        private const string AgingCurveKey = "에이징커브진단";

        /// <summary>굵은 구분선. 섹션의 시작과 끝을 나눕니다.</summary>
        private const string Rule = "# ============================================================================";

        /// <summary>얇은 구분선. 섹션 설명과 실제 설정값 사이를 나눕니다.</summary>
        private const string ThinRule = "# ----------------------------------------------------------------------------";

        /// <summary>
        /// config.txt 레이아웃 버전. 주석/구분선 배치를 바꿀 때마다 올립니다.
        /// 파일에 적힌 값이 이 값보다 낮으면 <see cref="EnsureCanonicalConfigFile"/>이
        /// 설정값은 그대로 둔 채 파일 전체를 새 레이아웃으로 다시 씁니다.
        /// (레이아웃만 바뀌면 키 목록은 그대로라 '누락/중복' 검사만으로는 갱신되지 않기 때문입니다.)
        /// </summary>
        // v5는 잠깐 넣었다 뺀 '어린 악마 마리쟈 체력 감소 속도' 항목이 있던 레이아웃입니다.
        // v6으로 올려 그 판으로 저장된 config.txt에서 남은 줄을 지웁니다.
        // v7은 [5] 연출에 '공식곡에서도 크리스마스 적용하기' 설명을 넣은 레이아웃입니다. 항목을 손으로 먼저 적어 둔
        // 파일도 설명이 채워지게 올렸습니다.
        // v8은 [8] 커스텀 캐릭터 스킨 섹션('캐릭터 커스텀 스킨' 한 줄)을 넣은 레이아웃입니다.
        // v9는 [9] 재미 모드 섹션('에이징커브진단')을 넣은 레이아웃입니다.
        // v10은 [5] 연출에 '시네마소리'(BGA 영상 소리, 기본 끔)를 넣은 레이아웃입니다.
        private const int ConfigFormatVersion = 10;

        /// <summary>레이아웃 버전을 기록하는 주석 줄의 앞부분.</summary>
        private const string ConfigFormatMarkerPrefix = "config-format:";

        /// <summary>
        /// config.txt에 들어가는 설정 키 전체 목록(공백 제거·소문자 형태).
        /// <see cref="WriteConfigFile"/>이 실제로 쓰는 키와 반드시 일치해야 합니다.
        /// 새 설정을 추가할 때는 이 배열과 WriteConfigFile 두 곳만 고치면 됩니다.
        /// </summary>
        private static readonly string[] CanonicalKeys =
        {
            "키가로크기", "키세로크기", "키간격", "하단여백", "오버레이표시", "글자크기",
            "공중색상", "공중투명도", "지상색상", "지상투명도", "대기색상", "대기투명도",
            "판정바표시", "판정바가로크기", "판정바세로크기", "판정바하단여백",
            "판정바글자크기", "판정바틱유지시간", "판정바반응형",
            "오토플레이", "피버충전금지", "시네마", CinemaAudioKey, "강제퍼펙트",
            GhostNotesKey,
            ChristmasOfficialKey,
            "모바일터치조작",
            "히든해금표시",
            CharacterSkinKey,
            AgingCurveKey,
        };

        /// <summary>
        /// 기존 config.txt가 표준 형식이 아니면(항목 누락 / 같은 키 중복 / 옛 키 이름) 전체를 다시 씁니다.
        ///
        /// <para>예전에는 부족한 항목만 파일 끝에 append 하는 방식이었는데, 존재 검사가 한 번 어긋나자
        /// 폴링마다 같은 줄이 덧붙어 파일이 무한히 커졌습니다. 그래서 부분 수정(append)을 아예 없애고,
        /// "파일을 만들 때 쓰는 그 함수"로 항상 전체를 다시 쓰는 방식으로 통일했습니다.
        /// 쓰는 경로가 <see cref="WriteConfigFile"/> 하나뿐이라 형식이 갈라질 여지가 없습니다.</para>
        ///
        /// <para>다시 쓰기 전에 <see cref="ParseConfigFile"/>로 현재 값을 필드에 먼저 실어 둡니다.
        /// WriteConfigFile은 필드 값을 그대로 출력하므로 사용자가 적어 둔 값이 보존되고,
        /// 옛 키 이름(<see cref="GhostNotesLegacyKey"/>)도 파싱 단계에서 흡수되어 새 이름으로 옮겨집니다.</para>
        /// </summary>
        private static bool EnsureCanonicalConfigFile()
        {
            string text = ReadConfigTextRobust();
            if (string.IsNullOrEmpty(text))
            {
                // 기존 파일이 잠겼거나 저장 중 0바이트로 읽힌 경우 기본값으로 덮어쓰지 않고 다음 폴링에 재시도합니다.
                return false;
            }

            // 이미 읽은 텍스트를 바로 파싱해 이중 I/O를 없애고, 파싱 실패 시 기본값으로 기존 config.txt를 덮어쓰지 않도록 즉시 중단합니다.
            if (!ParseConfigText(text))
            {
                return false;
            }

            if (!IsCanonicalConfigText(text, out string reason))
            {
                WriteConfigFile($"config.txt를 표준 형식으로 다시 썼습니다 (사유: {reason}, 설정값은 그대로 유지)");
            }

            // 바로 이어지는 LoadConfigIfNeeded의 타임스탬프 검사에서 같은 파일을 즉시 한 번 더 파싱하지 않도록 기록합니다.
            if (File.Exists(configPath))
            {
                lastWriteTime = File.GetLastWriteTime(configPath);
            }
            return true;
        }

        /// <summary>
        /// 파일이 표준 형식인지 판정합니다. 표준이 아니면 <paramref name="reason"/>에 사유를 채웁니다.
        /// 모르는 키가 섞여 있는 것만으로는 다시 쓰지 않습니다(사용자가 직접 적어 둔 줄일 수 있으므로).
        /// </summary>
        private static bool IsCanonicalConfigText(string text, out string reason)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int formatVersion = 0;

            foreach (string line in text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None))
            {
                string trimmed = line.Trim();
                if (trimmed.Length == 0) continue;

                if (trimmed.StartsWith("#", StringComparison.Ordinal))
                {
                    // 레이아웃 버전 표시는 주석 줄에 숨겨 둡니다(파싱에는 영향 없음).
                    int markerIdx = trimmed.IndexOf(ConfigFormatMarkerPrefix, StringComparison.Ordinal);
                    if (markerIdx >= 0)
                    {
                        string rest = trimmed.Substring(markerIdx + ConfigFormatMarkerPrefix.Length).Trim();
                        int digits = 0;
                        while (digits < rest.Length && rest[digits] >= '0' && rest[digits] <= '9') digits++;
                        if (digits > 0) int.TryParse(rest.Substring(0, digits), NumberStyles.None, CultureInfo.InvariantCulture, out formatVersion);
                    }
                    continue;
                }

                int idx = trimmed.IndexOf('=');
                if (idx <= 0) continue;

                // 파일에는 '공식곡에서도 고스트 노트 보이기'처럼 띄어 적으므로 공백을 지우고 비교합니다.
                string key = StripSpaces(trimmed.Substring(0, idx)).ToLowerInvariant();
                if (key.Length == 0) continue;

                if (!seen.Add(key))
                {
                    reason = $"'{key}' 항목이 중복됨";
                    return false;
                }
            }

            foreach (string key in CanonicalKeys)
            {
                if (!seen.Contains(key))
                {
                    reason = $"'{key}' 항목이 없음";
                    return false;
                }
            }

            // 버전이 더 높으면(= 옛 모드로 되돌린 경우) 건드리지 않습니다. 낮을 때만 새 레이아웃으로 올립니다.
            if (formatVersion < ConfigFormatVersion)
            {
                reason = $"설명/구분선 레이아웃이 옛 버전(v{formatVersion} → v{ConfigFormatVersion})";
                return false;
            }

            reason = null;
            return true;
        }

        private static string Fmt(float value) => value.ToString(CultureInfo.InvariantCulture);

        /// <summary>
        /// 현재 설정값 전체를 config.txt에 씁니다. 생성·정규화 모두 이 함수 하나만 씁니다.
        /// (부분 추가/수정 경로를 두지 않는 것이 핵심입니다. 아래 <see cref="CanonicalKeys"/>와 짝을 맞추세요.)
        /// </summary>
        private static void WriteConfigFile(string reasonLog)
        {
            try
            {
                string onOff = "true / false  (on/off, 켜짐/끔, 1/0 도 됩니다)";

                StringBuilder sb = new StringBuilder();
                sb.AppendLine(Rule);
                sb.AppendLine("#  뮤즈 대시 커스텀 차트 모드 - 키 뷰어 / 판정바 설정");
                sb.AppendLine(Rule);
                sb.AppendLine("#  이 파일을 메모장 등으로 고쳐 저장하면 약 1초 안에 인게임에 반영됩니다.");
                sb.AppendLine("#  '#'으로 시작하는 줄은 설명이며 읽을 때 무시됩니다.");
                sb.AppendLine("#  값을 지우거나 항목을 통째로 없애도, 다음 실행에서 기본값으로 다시 채워집니다.");
                sb.AppendLine($"#  {ConfigFormatMarkerPrefix} {ConfigFormatVersion}   <- 이 줄은 지우지 마세요 (설정 파일 형식 버전)");
                sb.AppendLine(Rule);
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [1] 키 입력 오버레이 - 화면 아래쪽에 눌린 키를 보여줍니다");
                sb.AppendLine(Rule);
                sb.AppendLine("#  키가로크기 / 키세로크기 : 키 한 칸의 크기(픽셀)");
                sb.AppendLine("#  키간격                  : 키 칸 사이 여백(픽셀)");
                sb.AppendLine("#  하단여백                : 화면 아래에서 얼마나 띄울지(픽셀)");
                sb.AppendLine($"#  오버레이표시            : {onOff}");
                sb.AppendLine("#  글자크기                : 키 이름 글자 크기");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"키가로크기={Fmt(keyWidth)}");
                sb.AppendLine($"키세로크기={Fmt(keyHeight)}");
                sb.AppendLine($"키간격={Fmt(spacing)}");
                sb.AppendLine($"하단여백={Fmt(offsetFromBottom)}");
                sb.AppendLine($"오버레이표시={BoolStr(showOverlay)}");
                sb.AppendLine($"글자크기={Fmt(fontSize)}");
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [2] 오버레이 색상");
                sb.AppendLine(Rule);
                sb.AppendLine("#  쓸 수 있는 색상 : 파랑, 빨강, 노랑, 초록, 보라, 핑크, 하양, 검정, 회색, 어두운회색");
                sb.AppendLine("#  투명도 범위     : 0(완전 투명) ~ 100(불투명)");
                sb.AppendLine("#  공중 = 위쪽 줄, 지상 = 아래쪽 줄, 대기 = 안 눌린 상태");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"공중색상={airColorName}");
                sb.AppendLine($"공중투명도={Fmt(airAlpha)}");
                sb.AppendLine($"지상색상={groundColorName}");
                sb.AppendLine($"지상투명도={Fmt(groundAlpha)}");
                sb.AppendLine($"대기색상={inactiveColorName}");
                sb.AppendLine($"대기투명도={Fmt(inactiveAlpha)}");
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [3] 판정바 (Hit Error Bar) - 판정이 얼마나 빠르고 느렸는지 보여줍니다");
                sb.AppendLine(Rule);
                sb.AppendLine($"#  판정바표시     : {onOff}");
                sb.AppendLine("#  판정바가로크기 : 바 전체 너비(픽셀). 좌우 끝이 각각 -150ms / +150ms 입니다");
                sb.AppendLine("#  판정바하단여백 : 화면 아래에서 띄울 거리. 키 오버레이가 켜져 있으면 그 위에 자동으로 붙습니다");
                sb.AppendLine("#  판정바틱유지시간 : 지나간 판정 눈금이 남아 있는 시간(초)");
                sb.AppendLine("#  판정바반응형   : true면 ms 숫자 대신 '퍼펙트!', '조금 빨라요!' 같은 말로 표시합니다");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"판정바표시={BoolStr(showBar)}");
                sb.AppendLine($"판정바가로크기={Fmt(barWidth)}");
                sb.AppendLine($"판정바세로크기={Fmt(barHeight)}");
                sb.AppendLine($"판정바하단여백={Fmt(barOffsetFromBottom)}");
                sb.AppendLine($"판정바글자크기={Fmt(barFontSize)}");
                sb.AppendLine($"판정바틱유지시간={Fmt(tickDuration)}");
                sb.AppendLine($"판정바반응형={BoolStr(barResponsive)}");
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [4] 플레이 보조");
                sb.AppendLine(Rule);
                sb.AppendLine("#  오토플레이   : 차트를 자동으로 연주합니다.");
                sb.AppendLine("#                 (true로 저장해 두면 게임 시작 직후 첫 판부터 적용됩니다)");
                sb.AppendLine("#  피버충전금지 : 피버 게이지가 차지 않게 막습니다.");
                sb.AppendLine("#  강제퍼펙트   : 오토플레이가 아닙니다. 입력은 직접 하되 '기록되는 판정'만 Perfect로 올립니다.");
                sb.AppendLine($"#  값 형식      : {onOff}");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"오토플레이={BoolStr(forceAutoPlay)}");
                sb.AppendLine($"피버충전금지={BoolStr(blockFever)}");
                sb.AppendLine($"강제퍼펙트={BoolStr(forcePerfect)}");
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [5] 연출");
                sb.AppendLine(Rule);
                sb.AppendLine("#  시네마 : 커스텀 곡의 BGA 동영상을 재생합니다.");
                sb.AppendLine($"#  {CinemaAudioKey} : BGA 동영상에 든 소리도 함께 냅니다. 기본은 끔입니다.");
                sb.AppendLine("#           영상에 곡 소리가 들어 있으면 BGM과 살짝 어긋난 채 겹쳐 두 번 들리므로,");
                sb.AppendLine("#           싱크를 귀로 맞춰 볼 때만 켜세요. 곡을 새로 시작할 때 반영됩니다.");
                sb.AppendLine("#");
                sb.AppendLine($"#  {GhostNotesKeyText}");
                sb.AppendLine("#         : 고스트 노트가 판정선 근처에서 사라지지 않도록 투명도를 유지합니다.");
                sb.AppendLine("#           생김새는 고스트 그대로이고, 보이기만 합니다.");
                sb.AppendLine("#           이 값은 '공식 곡'에만 적용됩니다. 커스텀 곡은 각 곡 폴더의 'hwa info.txt'에 적은");
                sb.AppendLine("#           '커스텀 곡 고스트 노트 보이기' 값을 따릅니다.");
                sb.AppendLine("#");
                sb.AppendLine($"#  {ChristmasOfficialKeyText}");
                sb.AppendLine("#         : 날짜와 상관없이 5번 씬 배경·보스를 크리스마스판으로 바꿉니다.");
                sb.AppendLine("#           노트 스킨('skin test/note')은 바뀌지 않습니다.");
                sb.AppendLine("#           이 값은 '공식 곡'에만 적용됩니다. 커스텀 곡은 각 곡 폴더의 info.txt에 적은");
                sb.AppendLine("#           '크리스마스' 값을 따릅니다. 곡을 새로 시작할 때 반영됩니다.");
                sb.AppendLine($"#  값 형식 : {onOff}");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"시네마={BoolStr(enableCinema)}");
                sb.AppendLine($"{CinemaAudioKey}={BoolStr(enableCinemaAudio)}");
                sb.AppendLine($"{GhostNotesKeyText}={BoolStr(showGhostNotes)}");
                sb.AppendLine($"{ChristmasOfficialKeyText}={BoolStr(christmasOnOfficialSongs)}");
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [6] 모바일 터치 조작 (Mobile Touch & Mouse Bridge)");
                sb.AppendLine(Rule);
                sb.AppendLine("#  모바일터치조작 : true면 인게임 '입력 설정'이 모바일 UI(PnlInputMobile)로 열리고,");
                sb.AppendLine("#                   마우스 클릭 및 터치스크린 입력을 모바일 터치(공중/지상)로 인식합니다.");
                sb.AppendLine("#                   (좌우/상하 분할 모드, 되돌리기 반전 설정은 인게임 설정창에서 직접 조절 가능)");
                sb.AppendLine($"#  값 형식        : {onOff}");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"모바일터치조작={BoolStr(enableMobileTouch)}");
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [7] 곡 선택창");
                sb.AppendLine(Rule);
                sb.AppendLine("#  히든해금표시 : 히든이 있는 곡을 고르면, 위쪽 '기본 패키지 / 음악 팩' 탭 아래에");
                sb.AppendLine("#                 해금 조건을 한 줄로 보여줍니다. 예) 히든 해금: Master 버튼 여러 번 연타");
                sb.AppendLine("#                 (게임 데이터에 적힌 방식만 보여줍니다. 누를 횟수나 '특수 조건'의 내용은 나오지 않습니다)");
                sb.AppendLine($"#  값 형식      : {onOff}");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"히든해금표시={BoolStr(showHiddenGuide)}");
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [8] 커스텀 캐릭터 스킨");
                sb.AppendLine(Rule);
                sb.AppendLine($"#  {CharacterSkinKeyText} : 'skin test/character' 폴더의 캐릭터 스킨을 한꺼번에 켜고 끕니다.");
                sb.AppendLine("#                       끄면 모든 캐릭터가 게임 원래 모습으로 나옵니다. 노트 스킨은 바뀌지 않습니다.");
                sb.AppendLine("#                       배틀 중에는 이 파일을 읽지 않으므로 다음 판부터 반영됩니다.");
                sb.AppendLine($"#  값 형식            : {onOff}");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"{CharacterSkinKeyText}={BoolStr(enableCharacterSkin)}");
                sb.AppendLine();
                sb.AppendLine();

                sb.AppendLine(Rule);
                sb.AppendLine("#  [9] 재미 모드 (Fun Mode)");
                sb.AppendLine(Rule);
                sb.AppendLine($"#  {AgingCurveKeyText} : 곡을 클리어하면 플레이 중 타격 오차·후반 지구력·연타 처리력을 분석해");
                sb.AppendLine("#                   결과 화면(PnlVictory)에 병원 진단서 컨셉의 '게임 피지컬 나이' 카드를 띄웁니다.");
                sb.AppendLine("#                   (기본 꺼짐, 현재 6성 이하 난이도에서만 동작, 카드의 [접기] / [×] 버튼으로 접거나 닫기)");
                sb.AppendLine($"#  값 형식      : {onOff}");
                sb.AppendLine(ThinRule);
                sb.AppendLine($"{AgingCurveKeyText}={BoolStr(enableAgingCurve)}");

                AtomicFile.WriteAllText(configPath, sb.ToString(), new UTF8Encoding(true));
                ModLogger.Msg($"[InputOverlay] {reasonLog}: {configPath}");
            }
            catch (Exception ex)
            {
                hasFailedToWrite = true;
                ModLogger.Error($"[InputOverlay] 설정 파일 저장 중 실패 (쓰기 시도가 중단됩니다): {ex.Message}");
            }
        }

        private static string BoolStr(bool value) => value ? "true" : "false";
    }
}
