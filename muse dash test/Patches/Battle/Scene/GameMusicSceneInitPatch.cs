using HarmonyLib;
using System;
using System.Collections.Generic;

namespace muse_dash_test
{
    // 노트 uid/prefab_name 덮어쓰기 차단(IsIgnoreCurrentNoteChecking)은 NoteIdentityGuardPatch.cs에 있습니다.
    // 이 파일은 같은 씬 초기화 흐름 중 InitTimer(총 시간 확장)와 InitSceneEvents(진단 로그)를 다룹니다.
    [HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), nameof(Il2CppGameLogic.GameMusicScene.InitTimer),
        new Type[] { typeof(Il2CppSystem.Decimal) })]
    public class GameMusicScene_InitTimer_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart;
        private static readonly HashSet<string> loggedGhostUids = new HashSet<string>(StringComparer.Ordinal);

        private static void LogDebug(string message)
        {
            SceneDiagnosticLogger.Log("GameMusicScene.InitTimer", message, 20);
        }

        public static void Prefix(Il2CppGameLogic.GameMusicScene __instance, ref Il2CppSystem.Decimal total)
        {
            try
            {
                if (!CustomPlaySession.Current.ShouldApplyExperimentChart)
                {
                    return;
                }

                // FixUpdateTimer는 total에서 카운트다운하며 (total - md.showTick) 시점에 노트를 스폰합니다.
                // 커스텀 채보나 음원이 기본 total(360초)보다 길면 후반 노트의 (total - showTick)이 음수가 되어 잘리므로 확장합니다.
                float requiredTotal = ProgressBarPatch.GetEffectiveDuration() + 30f;
                float currentTotal = (float)total;
                if (requiredTotal > currentTotal)
                {
                    total = (Il2CppSystem.Decimal)requiredTotal;
                    ModLogger.Msg($"[GameMusicScene.InitTimer] 장시간 커스텀 곡 타이머 한도 확장: {currentTotal:F1}s -> {requiredTotal:F1}s");
                }

                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    if (SceneDiagnosticLogger.ShouldLog("GameMusicScene.InitTimer.Prefix", 20))
                    {
                        int frame = SafeAccess.Get(() => UnityEngine.Time.frameCount, 0, "GameMusicScene.InitTimer.frame");
                        ModLogger.Verbose($"[GameMusicScene.InitTimer] PRE frame={frame}, total={total}");
                    }

                    InspectPureSceneSegmentsFromStageInfo();
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("GameMusicScene.InitTimer", "[GameMusicScene.InitTimer] Prefix 예외", ex);
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void InspectPureSceneSegmentsFromStageInfo()
        {
            var db = Il2CppAssets.Scripts.Database.GlobalDataBase.s_StageInfo;
            InspectPureSceneSegments(db != null ? db.musicList : null);
        }

        /// <summary>
        /// 변형 없이 보존된 BMS 원본 노트들의 zz 분포와 고스트 노트 상태를 관찰 로깅합니다.
        /// </summary>
        private static void InspectPureSceneSegments(Il2CppSystem.Collections.Generic.List<Il2CppGameLogic.MusicData> list)
        {
            if (!ModLogger.IsLevelEnabled(ModLogLevel.Verbose) || list == null) return;

            var zzCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            loggedGhostUids.Clear();

            for (int i = 0; i < list.Count; i++)
            {
                try
                {
                    var note = list[i];
                    var noteData = note?.noteData;
                    if (noteData == null) continue;

                    string uid = noteData.uid;
                    ScenePatchHelpers.CountZz(zzCounts, uid);
                    LogGhostNoteIfNeeded(note, noteData, uid);
                }
                catch (Exception ex) { ModLogger.Verbose($"[GameMusicScene.GhostLog] 무시된 예외: {ex.Message}"); }
            }

            LogDebug($"[GameMusicScene.InitTimer] 무변형 순수 BMS zz 분포: {ScenePatchHelpers.FormatZzCounts(zzCounts)}");
        }

        private static void LogGhostNoteIfNeeded(Il2CppGameLogic.MusicData note, Il2CppGameLogic.NoteConfigData nd, string uid)
        {
            try
            {
                if (!ScenePatchHelpers.IsGhostNoteUid(uid)) return;
                if (!loggedGhostUids.Add(uid)) return;

                if (nd == null) return;

                ModLogger.Verbose($"[GameMusicScene.InitTimer.Ghost] uid={uid}, prefab={nd.prefab_name ?? "(null)"}, scene={nd.scene ?? "(null)"}, " +
                                  $"type={nd.type}, pathway={nd.pathway}, tick={note.tick}, showTick={note.showTick}, dt={note.dt}");
            }
            catch (Exception ex) { ModLogger.Verbose($"[GameMusicScene.GhostLog] 무시된 예외: {ex.Message}"); }
        }
    }

    [HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), nameof(Il2CppGameLogic.GameMusicScene.InitSceneEvents), new System.Type[0])]
    public class GameMusicScene_InitSceneEvents_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart && ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(Il2CppGameLogic.GameMusicScene __instance)
        {
            try
            {
                if (!CustomPlaySession.Current.ShouldApplyExperimentChart) return;
                if (!SceneDiagnosticLogger.ShouldLog("GameMusicScene.InitSceneEvents.PRE", 20)) return;

                int frame = SafeAccess.Get(() => UnityEngine.Time.frameCount, 0, "GameMusicScene.InitSceneEvents.PRE.frame");
                ModLogger.Verbose($"[GameMusicScene.InitSceneEvents] PRE frame={frame}, curSceneName={SafeCurSceneName(__instance)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("GameMusicScene.InitSceneEvents.Prefix", "[GameMusicScene.InitSceneEvents] Prefix 예외", ex); }
        }

        public static void Postfix(Il2CppGameLogic.GameMusicScene __instance)
        {
            try
            {
                if (!CustomPlaySession.Current.ShouldApplyExperimentChart) return;
                if (!SceneDiagnosticLogger.ShouldLog("GameMusicScene.InitSceneEvents.POST", 20)) return;

                int sceneCount = SafeAccess.Get(() => __instance != null && __instance.scenes != null ? __instance.scenes.Count : -1, -1, "GameMusicScene.InitSceneEvents.POST.scenes");
                ModLogger.Verbose($"[GameMusicScene.InitSceneEvents] POST scenes.Count={sceneCount}, curSceneName={SafeCurSceneName(__instance)}");
            }
            catch (Exception ex) { ModLogger.ErrorOnce("GameMusicScene.InitSceneEvents.Postfix", "[GameMusicScene.InitSceneEvents] Postfix 예외", ex); }
        }

        private static string SafeCurSceneName(Il2CppGameLogic.GameMusicScene scene)
        {
            try { return scene != null ? (scene.curSceneName ?? "(null)") : "(null)"; }
            catch { return "(예외)"; }
        }
    }
}
