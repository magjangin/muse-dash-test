using HarmonyLib;
using System;

namespace muse_dash_test
{
    // Il2CppGameLogic.GameMusicScene.PreLoadEnemy() 후킹 — 노트 오브젝트 풀(preloads/objCtrls) 빌드 전후 상태 진단.
    // StageBattleComponent.IsIgnoreCurrentNoteChecking 및 GameMusicScene.IsIgnoreCurrentNoteChecking 패치를 통해
    // musicList와 런타임 오브젝트가 처음부터 BMS 원본 정체 그대로 생성되므로, 인플레이스 변형/복구 루프 없이 상태만 검증합니다.
    [HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), nameof(Il2CppGameLogic.GameMusicScene.PreLoadEnemy), new Type[0])]
    public class GameMusicScene_PreLoadEnemy_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomChart;

        // 배틀 로드마다 최대 6,000~9,000회 noteData 박싱·문자열 할당이 발생하는 진단 스캔이므로 Verbose일 때만 실행합니다.
        private static bool EnableDebugLogs => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

        public static void Prefix(Il2CppGameLogic.GameMusicScene __instance)
        {
            try
            {
                Boss_InitBossObject_Patch.ResetPrewarmedScenes();

                if (!CustomPlaySession.Current.ShouldApplyExperimentChart) return;
                if (!EnableDebugLogs || !SceneDiagnosticLogger.ShouldLog("GameMusicScene.PreLoadEnemy.Prefix", 20)) return;

                LogPreLoadEnemyState();
            }
            catch (Exception ex) { ModLogger.ErrorOnce("GameMusicScene.PreLoadEnemy.Prefix", "[PreLoadEnemy] Prefix 예외", ex); }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void LogPreLoadEnemyState()
        {
            int frame = SafeAccess.Get(() => UnityEngine.Time.frameCount, 0, "PreLoadEnemy.PRE.frame");

            var db = Il2CppAssets.Scripts.Database.GlobalDataBase.s_StageInfo;
            int musicCount = -1, oriCount = -1;
            string musicHead = "?", oriHead = "?";
            if (db != null)
            {
                musicCount = SafeAccess.Get(() => db.musicList != null ? db.musicList.Count : -1, -1, "PreLoadEnemy.musicList.Count");
                oriCount = SafeAccess.Get(() => db.oriMusicList != null ? db.oriMusicList.Count : -1, -1, "PreLoadEnemy.oriMusicList.Count");
                musicHead = DescribeCompact(db.musicList);
                oriHead = DescribeCompact(db.oriMusicList);
            }

            ModLogger.Verbose($"[PreLoadEnemy] PRE frame={frame}: musicList.Count={musicCount}, oriMusicList.Count={oriCount}\n[PreLoadEnemy]   musicList    {musicHead}\n[PreLoadEnemy]   oriMusicList {oriHead}");
        }

        public static void Postfix(Il2CppGameLogic.GameMusicScene __instance)
        {
            try
            {
                if (!CustomPlaySession.Current.ShouldApplyExperimentChart) return;

                if (EnableDebugLogs && ModLogger.IsLevelEnabled(ModLogLevel.Verbose) && SceneDiagnosticLogger.ShouldLog("GameMusicScene.PreLoadEnemy.Postfix", 20))
                {
                    LogPreLoadEnemyPostfix(__instance);
                }
            }
            catch (Exception ex) { ModLogger.ErrorOnce("GameMusicScene.PreLoadEnemy.Postfix", "[PreLoadEnemy] Postfix 예외", ex); }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void LogPreLoadEnemyPostfix(Il2CppGameLogic.GameMusicScene instance)
        {
            int preloadCount = SafeAccess.Get(() => instance.preloads != null ? instance.preloads.Count : -1, -1, "PreLoadEnemy.preloads.Count");
            int objCtrlCount = SafeAccess.Get(() => instance.objCtrls != null ? instance.objCtrls.Count : -1, -1, "PreLoadEnemy.objCtrls.Count");
            int preloads1Count = SafeAccess.Get(() => instance.preloads1 != null ? instance.preloads1.Count : -1, -1, "PreLoadEnemy.preloads1.Count");

            var db = Il2CppAssets.Scripts.Database.GlobalDataBase.s_StageInfo;
            ModLogger.Verbose($"[PreLoadEnemy] POST 풀 크기: preloads={preloadCount}, objCtrls={objCtrlCount}, preloads1={preloads1Count}\n[PreLoadEnemy] POST 무변형 musicList 유지 확인: {DescribeCompact(db != null ? db.musicList : null)}");
        }

        // 리스트 전체를 스캔: uid zz(앞2자리) 프리픽스 분포 + 첫 non-null uid 몇 개.
        // 람다(SafeAccess.Get) 대신 직접 접근하여 2,000노트 기준 수천 개의 클로저·박싱 할당을 막습니다.
        internal static string DescribeCompact(Il2CppSystem.Collections.Generic.List<Il2CppGameLogic.MusicData> list)
        {
            try
            {
                if (list == null) return "(null)";
                var hist = new System.Collections.Generic.SortedDictionary<string, int>(StringComparer.Ordinal);
                var firstNonNull = new System.Collections.Generic.List<string>(4);
                int nullCount = 0;
                for (int i = 0; i < list.Count; i++)
                {
                    var note = list[i];
                    var noteData = note?.noteData;
                    string uid = noteData?.uid;
                    if (string.IsNullOrEmpty(uid)) { nullCount++; continue; }
                    string zz = uid.Length >= 2 ? uid.Substring(0, 2) : uid;
                    hist[zz] = hist.TryGetValue(zz, out int c) ? c + 1 : 1;
                    if (firstNonNull.Count < 4) firstNonNull.Add(uid);
                }
                var sb = new System.Text.StringBuilder();
                sb.Append($"nullUid={nullCount}, zz분포={{");
                bool first = true;
                foreach (var kv in hist) { if (!first) sb.Append(", "); sb.Append($"{kv.Key}:{kv.Value}"); first = false; }
                sb.Append($"}}, 첫non-null=[{string.Join(", ", firstNonNull)}]");
                return sb.ToString();
            }
            catch (Exception ex) { return $"(예외:{ex.GetType().Name})"; }
        }
    }
}
