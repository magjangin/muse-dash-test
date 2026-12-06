using Il2Cpp;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.Database.DataClass;
using System;

using static Il2CppAssets.Scripts.Database.DBConfigCustomTags;

namespace muse_dash_test
{
    /// <summary>
    /// 게임 내부의 커스텀 태그(실험 모드 카테고리) 및 가상 곡, 가상 앨범 주입을 전담하는 도메인 매니저 레지스트리 서비스 클래스입니다.
    /// </summary>
    public static class CustomTagRegistry
    {
        public const int TagUid = CustomContentIds.TagIndex;
        public const string TagUidString = CustomContentIds.TagUid;
        public const string AlbumUidString = CustomContentIds.AlbumUid;
        public const string AlbumTitle = "실험 앨범";
        public const string AlbumCoverPrefabName = "album_0";

        public static DBConfigAlbums.AlbumsInfo CustomAlbumInfo { get; internal set; }

        /// <summary>
        /// MusicTagManager가 앨범 태그 정보를 초기화할 때 진입하여 커스텀 태그 및 가상 앨범/가상 곡 정보를 일괄 등록합니다.
        /// </summary>
        public static void RegisterAll(MusicTagManager musicTagManager)
        {
            if (musicTagManager == null) return;
            CustomTagPatches.DBConfigLocalALBUM_GetLocalAlbumInfoByIndex_Patch.ResetListIndexCache();

            // 실행 시점에 게임 내 UID 및 태그 최대값을 수집하고 안전 범위를 계산하여 로그에 출력합니다.
            AnalyzeMaxUids();

            try
            {
                // 1. 태그 탭 다국어 명칭 정의 및 인스턴스 생성
                var il2CppLanguages = CustomTagRegistrySupport.CreateTagLanguages(out string defaultName);
                var info = new AlbumTagInfo
                {
                    name = defaultName,
                    tagUid = TagUidString,
                    iconName = "IconCustomAlbums"
                };

                // 2. 가상 곡 생성 및 주입 (등록할 곡이 없으면 빈 태그·앨범을 만들지 않습니다)
                var musicList = CustomTagRegistrySupport.BuildAndInjectVirtualSongs();
                if (musicList.Count == 0)
                {
                    ModLogger.Verbose("[CustomTagRegistry] 등록된 커스텀 곡이 0곡이므로 '실험 모드' 태그·가상 앨범 등록을 건너뜁니다.");
                    return;
                }

                var customInfoMusicList = CustomTagRegistrySupport.ToIl2CppStringList(musicList);

                // 3. CustomTagInfo 설정
                var customInfo = new CustomTagInfo
                {
                    tag_name = il2CppLanguages,
                    tag_picture = System.IO.Path.Combine(MelonLoader.Utils.MelonEnvironment.GameRootDirectory, "hwa tag image", "tag_icon.png"),
                    music_list = customInfoMusicList
                };

                info.InitCustomTagInfo(customInfo);

                var tagMusicList = CustomTagRegistrySupport.ToIl2CppStringList(musicList);
                var displayMusicList = CustomTagRegistrySupport.ToIl2CppStringList(musicList);
                info.SetTagUids(displayMusicList);

                // 4. 가상 앨범 생성 및 주입
                var albumInfo = CustomTagRegistrySupport.CreateAndInjectAlbumInfo(musicList.Count);

                // 5. 앨범 정보 맵에 바인딩
                var albumInfos = new Il2CppSystem.Collections.Generic.List<DBConfigAlbums.AlbumsInfo>(1);
                albumInfos.Add(albumInfo);
                info.m_AlbumsInfos = albumInfos;

                var displayAlbum = new AlbumDisplayMusic(albumInfo);
                displayAlbum.AddRangeMusicUid(displayMusicList);

                var displayAlbums = new Il2CppSystem.Collections.Generic.List<AlbumDisplayMusic>(1);
                displayAlbums.Add(displayAlbum);
                info.m_DisplayMusicUids = displayAlbums;
                info.m_MusicUids = tagMusicList;

                // 6. 글로벌 데이터베이스의 커스텀 태그 정렬 목록 및 태그 데이터 등록
                var db = GlobalDataBase.dbMusicTag;
                if (db == null)
                {
                    ModLogger.Warning("[CustomTagRegistry] GlobalDataBase.dbMusicTag가 null이라 커스텀 태그 등록을 건너뜁니다.");
                    return;
                }

                if (!db.AllAlbumTagsSortContains(TagUid))
                {
                    db.AddCustomAlbumTagsSort(TagUid);
                }

                // 7. 글로벌 데이터베이스에 태그 데이터 최종 등록
                db.AddAlbumTagData(TagUid, info);
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[CustomTagRegistry] 커스텀 태그 주입 중 치명적인 예외가 발생했습니다: {ex}");
            }
        }


        /// <summary>
        /// 현재 설정된 커스텀 태그·앨범·곡 UID 패턴이 안전한 범위 안에 있는지 Verbose 로그로 출력합니다.
        /// </summary>
        public static void AnalyzeMaxUids()
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose)) return;

            try
            {
                // 4. 커스텀 허용 임계 한계값 분석 (Maximum Safety Threshold Analysis)
                ModLogger.Verbose("[UidAnalysis] === 게임 내부 커스텀 입력 최대 한계 분석 리포트 ===");
                
                // (1) 태그 UID 한계
                int tagLimitTheoretical = int.MaxValue;
                int tagLimitRecommended = 999;
                string tagStatus = (TagUid <= tagLimitRecommended) ? "SAFE" : (TagUid <= 2000 ? "WARN (UI lag might occur)" : "DANGER (High risk of crash)");
                ModLogger.Verbose(string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    "[UidAnalysis] - 태그 UID (tagIndex): 이론상 최대 {0:N0} | 실질적 권장 최대 {1} (현재 설정값: {2} -> {3})",
                    tagLimitTheoretical, tagLimitRecommended, TagUid, tagStatus));

                // (2) 앨범 UID 한계
                int albumLimitTheoretical = int.MaxValue;
                int albumLimitRecommended = 999;
                int currentAlbumIdx = TagUid; // 앨범 UID의 인덱스로 TagUid를 씀
                string albumStatus = (currentAlbumIdx <= albumLimitRecommended) ? "SAFE" : "WARN (UI performance hit)";
                ModLogger.Verbose(string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    "[UidAnalysis] - 앨범 UID (albumIndex): 이론상 최대 {0:N0} | 실질적 권장 최대 {1} (현재 설정값: {2} -> {3})",
                    albumLimitTheoretical, albumLimitRecommended, currentAlbumIdx, albumStatus));

                // (3) 곡 UID 한계
                int currentSongAlbumPart = TagUid;
                string songStatus = (currentSongAlbumPart >= 999 && currentSongAlbumPart <= 9999) ? "SAFE" : "WARN (Extremely high index)";
                ModLogger.Verbose($"[UidAnalysis] - 곡 UID (songUid): 이론상 최대 2147483647-2147483647 | 실질적 권장 최대 9999-99 (현재 설정 패턴: {currentSongAlbumPart}-* -> {songStatus})");
                
                ModLogger.Verbose("[UidAnalysis] === 게임 내부 커스텀 입력 최대 한계 분석 완료 ===");
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[UidAnalysis] UID 및 태그 최대값 분석 중 예외 발생: {ex}");
            }
        }
    }
}
