using MelonLoader;
using muse_dash_test;
using System;

// Il2CppGameLogic.GameMusicScene.Run() 후킹 — 씬 슬롯 컬렉션과 musicList 상태를 관찰용으로 덤프한다.
[HarmonyLib.HarmonyPatch(typeof(Il2CppGameLogic.GameMusicScene), nameof(Il2CppGameLogic.GameMusicScene.Run), new System.Type[0])]
public class GameMusicScene_Run_Patch
{
    public static bool Prepare() => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);

    // 배틀 중 30프레임마다 반복되는 관찰용 덤프입니다. 여기가 하드코딩 true라
    // 릴리스 플레이 내내 돌고 있었습니다. 사용자가 끄고 켤 수 있게 로그 레벨에 묶습니다.
    private static bool EnableVerboseSceneDump => ModLogger.IsLevelEnabled(ModLogLevel.Verbose);
    private static int _dumpCount;
    private static bool _musicDumped;
    private static int _lastDumpFrame;
    private const int DumpIntervalFrames = 30;

    /// <summary>씬 전환 시 덤프 카운터와 1회성 플래그를 초기화해 다음 배틀에서도 Verbose 덤프가 동작하도록 합니다.</summary>
    public static void ResetCache()
    {
        _dumpCount = 0;
        _musicDumped = false;
        _lastDumpFrame = 0;
    }

    public static void Postfix(Il2CppGameLogic.GameMusicScene __instance)
    {
        if (!EnableVerboseSceneDump) return;
        try
        {
            if (__instance == null) return;

            int frame = SafeAccess.Get(() => UnityEngine.Time.frameCount, 0, "GameMusicScene.Run.frame");
            if (_dumpCount > 0 && frame - _lastDumpFrame < DumpIntervalFrames)
            {
                return;
            }

            _lastDumpFrame = frame;
            _dumpCount++;
            SceneDiagnosticLogger.Log("GameMusicScene.Run", $"[GameMusicScene.Run] === dump #{_dumpCount}, frame={frame} ===", DumpIntervalFrames);

            // 핵심 컬렉션 내용 덤프 ─ 현재 로드된 씬 슬롯의 실체를 본다.
            DumpKeyCollections(__instance);

            // Run 시점의 뮤직리스트 상태를 1회 덤프 (zz 분포).
            if (!_musicDumped)
            {
                _musicDumped = true;
                DumpMusicList();
            }
        }
        catch (Exception ex)
        {
            ModLogger.Error($"[GameMusicScene.Run] 덤프 예외: {ex}");
        }
    }

    // Run 시점의 DBStageInfo.musicList를 uid zz 분포로 1회 덤프.
    private static void DumpMusicList()
    {
        try
        {
            var db = Il2CppAssets.Scripts.Database.GlobalDataBase.s_StageInfo;
            var list = db != null ? db.musicList : null;
            if (list == null) { ModLogger.Verbose("[GameMusicScene.Run]   >> musicList = (null)"); return; }

            var hist = new System.Collections.Generic.SortedDictionary<string, int>(StringComparer.Ordinal);
            var firstNonNull = new System.Collections.Generic.List<string>(6);
            int nullCount = 0;
            for (int i = 0; i < list.Count; i++)
            {
                var note = list[i];
                var noteData = note?.noteData;
                string uid = noteData?.uid;
                if (string.IsNullOrEmpty(uid)) { nullCount++; continue; }
                string zz = uid.Length >= 2 ? uid.Substring(0, 2) : uid;
                hist[zz] = hist.TryGetValue(zz, out int c) ? c + 1 : 1;
                if (firstNonNull.Count < 6) firstNonNull.Add(uid);
            }
            var sb = new System.Text.StringBuilder();
            sb.Append($"Count={list.Count}, nullUid={nullCount}, zz분포={{");
            bool first = true;
            foreach (var kv in hist) { if (!first) sb.Append(", "); sb.Append($"{kv.Key}:{kv.Value}"); first = false; }
            sb.Append($"}}, 첫non-null=[{string.Join(", ", firstNonNull)}]");
            ModLogger.Verbose($"[GameMusicScene.Run]   >> musicList {sb}");
        }
        catch (Exception ex) { ModLogger.Error($"[GameMusicScene.Run] musicList 덤프 예외: {ex}"); }
    }

    // 씬 슬롯 관련 핵심 컬렉션의 실제 내용(이름/키)을 풀어서 찍는다.
    private static void DumpKeyCollections(Il2CppGameLogic.GameMusicScene scene)
    {
        // scenes: 현재 로드된 씬 GameObject들의 이름
        try
        {
            var scenes = scene.scenes;
            if (scenes != null)
            {
                int sampleCount = Math.Min(scenes.Count, 8);
                ModLogger.Verbose($"[GameMusicScene.Run]   >> scenes (Count={scenes.Count}, sample={sampleCount}):");
                for (int i = 0; i < sampleCount; i++)
                {
                    string name = "(null)";
                    try { name = scenes[i] != null ? scenes[i].name : "(null)"; } catch (Exception ex) { name = $"(예외:{ex.GetType().Name})"; }
                    ModLogger.Verbose($"[GameMusicScene.Run]        [{i}] {name}");
                }
            }
        }
        catch (Exception ex) { ModLogger.Error($"[GameMusicScene.Run] scenes 덤프 예외: {ex}"); }

        // scenesAnimas: 씬 이름(키) → 애니메이터 배열
        try
        {
            var sa = scene.scenesAnimas;
            if (sa != null)
            {
                int sampleCount = Math.Min(sa.Count, 8);
                ModLogger.Verbose($"[GameMusicScene.Run]   >> scenesAnimas keys (Count={sa.Count}, sample={sampleCount}):");
                var e = sa.Keys.GetEnumerator();
                int logged = 0;
                while (e.MoveNext() && logged < sampleCount)
                {
                    ModLogger.Verbose($"[GameMusicScene.Run]        key='{e.Current}'");
                    logged++;
                }
            }
        }
        catch (Exception ex) { ModLogger.Error($"[GameMusicScene.Run] scenesAnimas 덤프 예외: {ex}"); }

        // SceneSubCtrls: 씬 인덱스(키) → SceneSubControl
        try
        {
            var subs = scene.SceneSubCtrls;
            if (subs != null)
            {
                int sampleCount = Math.Min(subs.Count, 8);
                ModLogger.Verbose($"[GameMusicScene.Run]   >> SceneSubCtrls keys (Count={subs.Count}, sample={sampleCount}):");
                var e = subs.Keys.GetEnumerator();
                int logged = 0;
                while (e.MoveNext() && logged < sampleCount)
                {
                    ModLogger.Verbose($"[GameMusicScene.Run]        key={e.Current}");
                    logged++;
                }
            }
        }
        catch (Exception ex) { ModLogger.Error($"[GameMusicScene.Run] SceneSubCtrls 덤프 예외: {ex}"); }
    }
}
