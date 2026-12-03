using HarmonyLib;
using System;

namespace muse_dash_test
{
    /// <summary>
    /// 커스텀 차트 플레이 시 씬 전환(`m_IsSceneChange`)이 활성화되더라도 게임 엔진(`StageBattleComponent.LoadMusicData` 및
    /// `GameMusicScene.PreLoad`)이 노트의 `uid`/`prefab_name`/`configData.note_uid`를 씬 번호(`zz`)로 덮어쓰지 못하도록
    /// `IsIgnoreCurrentNoteChecking`에서 차단하고, `InitTimer`의 총 시간(`total`)을 커스텀 채보 길이에 맞게 확장합니다.
    ///
    /// [결합도 분리 (Decoupled Design)]
    /// 기존에는 `StageBattleComponent.LoadMusicData()`가 씬 전환 구간 이후 노트들의 `noteData`를 인플레이스로 덮어썼기 때문에
    /// `InitTimer`에서 `TransformSceneSegments`로 변형하고 `PreLoadEnemy` 직후 `RestoreIdentities`/`RestoreRuntimeObjects`로
    /// 복구하는 2단 우회 구조를 썼습니다.
    /// Cpp2IL/ISIL 역공학 결과, `StageBattleComponent.IsIgnoreCurrentNoteChecking(string)`과
    /// `GameMusicScene.IsIgnoreCurrentNoteChecking(int, string)`이 `true`를 반환하면:
    ///   1) `StageBattleComponent.LoadMusicData()`가 배경 씬 목록(`curSceneChangeType`/`m_Scenes`)과 `isSceneChangeType`은 그대로 등록하되,
    ///      개별 노트의 `noteData`(`uid`, `prefab_name` 등) 및 `configData.note_uid` 덮어쓰기와 `configData.scenes` 생성을 건너뜁니다.
    ///   2) `GameMusicScene.PreLoad`가 각 노트를 BMS 원본 `prefab_name` 그대로 단일 프리팹으로 인스턴스화합니다.
    /// 따라서 `musicList`를 인플레이스로 변형·복구할 필요가 완전히 사라집니다.
    /// </summary>
    [HarmonyPatch(typeof(Il2CppFormulaBase.StageBattleComponent), nameof(Il2CppFormulaBase.StageBattleComponent.IsIgnoreCurrentNoteChecking),
        new Type[] { typeof(string) })]
    public class StageBattleComponent_IsIgnoreCurrentNoteChecking_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart;
        private static bool loggedError;

        public static bool Prefix(string prefabName, ref bool __result)
        {
            try
            {
                if (!CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    return true;
                }

                __result = true;
                return false;
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModLogger.Error($"[StageBattleComponent.IsIgnoreCurrentNoteChecking] Prefix 예외: {ex}");
                }
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), nameof(Il2CppGameLogic.GameMusicScene.IsIgnoreCurrentNoteChecking),
        new Type[] { typeof(int), typeof(string) })]
    public class GameMusicScene_IsIgnoreCurrentNoteChecking_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart;
        private static bool loggedError;

        public static bool Prefix(int curScene, string notePrefabName, ref bool __result)
        {
            try
            {
                if (!CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    return true;
                }

                __result = true;
                return false;
            }
            catch (Exception ex)
            {
                if (!loggedError)
                {
                    loggedError = true;
                    ModLogger.Error($"[GameMusicScene.IsIgnoreCurrentNoteChecking] Prefix 예외: {ex}");
                }
                return true;
            }
        }
    }
}
