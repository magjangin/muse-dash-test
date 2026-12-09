using System;
using System.Collections.Generic;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// 실험차트에서 씬 로더가 누락하는 게임 원본 HitPoints 프리팹 인스턴스를 설치합니다.
    /// </summary>
    public static partial class ExperimentHitPointInstaller
    {
        private const float RetryInterval = 0.5f;

        /// <summary>이 횟수를 넘겨도 설치되지 않으면 이번 스테이지의 재시도를 포기합니다(≈20초).</summary>
        private const int MaxInstallAttempts = 40;

        private static bool installed;
        private static bool gaveUp;
        private static int installAttempts;
        private static float nextAttemptTime;
        private static string lastStatusLog;
        private static int lastLoadSceneOriginal = -1;
        private static int lastLoadSceneRedirected = -1;
        private static readonly Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private static List<SceneCandidate> cachedCandidates;

        public static void Reset()
        {
            installed = false;
            gaveUp = false;
            installAttempts = 0;
            nextAttemptTime = 0f;
            lastStatusLog = null;
            lastErrorText = null;
            lastLoadSceneOriginal = -1;
            lastLoadSceneRedirected = -1;
            prefabCache.Clear();
            cachedCandidates = null;
        }

        public static void RememberLoadSceneRedirect(string originalSceneName, string redirectedSceneName)
        {
            // 인게임 재시작(GameRestart)은 Unity 씬을 다시 로드하지 않고 LoadScene만 다시 호출하므로,
            // 이전 판의 설치 완료 플래그나 후보 캐시, 파괴된 프리팹 참조가 남지 않도록 함께 초기화합니다.
            installed = false;
            gaveUp = false;
            installAttempts = 0;
            nextAttemptTime = 0f;
            lastStatusLog = null;
            lastErrorText = null;
            cachedCandidates = null;
            PurgeDeadPrefabsFromCache();

            lastLoadSceneOriginal = TryParseSceneName(originalSceneName, out int originalScene)
                ? originalScene
                : -1;
            lastLoadSceneRedirected = TryParseSceneName(redirectedSceneName, out int redirectedScene)
                ? redirectedScene
                : -1;
        }

        private static void PurgeDeadPrefabsFromCache()
        {
            if (prefabCache.Count == 0) return;

            var deadKeys = new List<string>();
            foreach (var kv in prefabCache)
            {
                if (kv.Value == null)
                {
                    deadKeys.Add(kv.Key);
                }
            }

            for (int i = 0; i < deadKeys.Count; i++)
            {
                prefabCache.Remove(deadKeys[i]);
            }
        }

        public static void Update(bool isInStage)
        {
            if (installed
                || gaveUp
                || !isInStage
                || !CustomPlaySession.Current.ShouldApplyExperimentChart
                || Time.unscaledTime < nextAttemptTime)
            {
                return;
            }

            nextAttemptTime = Time.unscaledTime + RetryInterval;

            // 재시도 1회에는 GameObject.Find가 여러 번 들어갑니다(씬 전체 이름 스캔).
            // 설치가 끝내 실패하는 곡에서는 이게 곡 내내 초당 2회 반복되어 프레임을 갉아먹으므로,
            // 일정 횟수를 넘기면 이번 스테이지에서는 포기합니다. (스테이지 전환 시 Reset으로 복구)
            if (++installAttempts > MaxInstallAttempts)
            {
                gaveUp = true;
                ModLogger.Warning(
                    $"[ExperimentHitPoint] {MaxInstallAttempts}회({MaxInstallAttempts * RetryInterval:0.#}초) 시도했지만 HitPoints 설치에 실패해 " +
                    "이번 스테이지에서는 재시도를 중단합니다. (프레임 드랍 방지)");
                return;
            }

            try
            {
                string uid = CustomPlaySession.Current.LastKnownMusicUid;

                if (cachedCandidates == null || cachedCandidates.Count == 0)
                {
                    cachedCandidates = ResolveHitPointScenes(uid);
                }
                List<SceneCandidate> candidates = cachedCandidates;
                if (candidates.Count == 0)
                {
                    LogStatusOnce($"[ExperimentHitPoint] HitPoints 씬 번호를 아직 결정하지 못했습니다. uid={uid ?? "(null)"}");
                    return;
                }

                GameObject sceneObjectController = FindActiveGameObject("SceneObjectController");
                if (sceneObjectController == null)
                {
                    LogStatusOnce($"[ExperimentHitPoint] SceneObjectController 대기 중: candidates={DescribeCandidates(candidates)}");
                    return;
                }

                for (int i = 0; i < candidates.Count; i++)
                {
                    SceneCandidate candidate = candidates[i];
                    string prefabName = $"HitPoints_{candidate.Scene:00}";
                    string instanceName = prefabName + "(Clone)";

                    GameObject existingInstance = FindChildByName(sceneObjectController.transform, instanceName);
                    if (existingInstance != null)
                    {
                        CleanupStaleChildHitPoints(sceneObjectController.transform, existingInstance);
                        installed = true;
                        ModLogger.Verbose($"[ExperimentHitPoint] 기존 인스턴스 확인: {GetPath(existingInstance.transform)}, source={candidate.Source}");
                        return;
                    }

                    existingInstance = FindActiveHitPointInstance(prefabName);
                    if (existingInstance != null)
                    {
                        if (existingInstance.transform.parent != sceneObjectController.transform)
                        {
                            existingInstance.transform.SetParent(sceneObjectController.transform, false);
                        }

                        CleanupStaleChildHitPoints(sceneObjectController.transform, existingInstance);
                        installed = true;
                        ModLogger.Verbose($"[ExperimentHitPoint] 기존 전역 인스턴스 확인/연결: {GetPath(existingInstance.transform)}, source={candidate.Source}");
                        return;
                    }
                }

                bool scannedPrefabsThisRetry = false;
                for (int i = 0; i < candidates.Count; i++)
                {
                    SceneCandidate candidate = candidates[i];
                    string prefabName = $"HitPoints_{candidate.Scene:00}";
                    GameObject prefab = FindInactivePrefab(prefabName, ref scannedPrefabsThisRetry);
                    if (prefab == null)
                    {
                        continue;
                    }

                    GameObject instance = UnityEngine.Object.Instantiate(prefab);
                    try
                    {
                        instance.name = prefabName + "(Clone)";
                        instance.transform.SetParent(sceneObjectController.transform, false);
                        instance.SetActive(true);
                    }
                    catch
                    {
                        // 부모 연결 전에 실패하면 씬 루트에 고아 인스턴스가 남고, 다음 재시도(0.5초 뒤)가 또 하나를 만듭니다.
                        // 최대 40회 재시도 동안 HitPoints가 겹겹이 쌓이지 않도록 이번에 만든 것은 치웁니다.
                        if (instance != null) UnityEngine.Object.Destroy(instance);
                        throw;
                    }

                    CleanupStaleChildHitPoints(sceneObjectController.transform, instance);
                    installed = true;
                    ModLogger.Verbose(
                        $"[ExperimentHitPoint] 게임 원본 HitPoint 설치 완료: path={GetPath(instance.transform)}, source={candidate.Source}, candidates={DescribeCandidates(candidates)}, scene={instance.scene.name}, activeHierarchy={instance.activeInHierarchy}, localPos={instance.transform.localPosition}");
                    return;
                }

                if (ModLogger.IsLevelEnabled(ModLogLevel.Verbose))
                {
                    // lastStatusLog에는 반드시 '접미사를 붙이기 전' 문자열을 기억시킵니다.
                    // 접미사까지 포함해 저장하면 다음 비교가 영원히 불일치가 되어,
                    // DescribeLoadedHitPoints()의 Resources.FindObjectsOfTypeAll 전체 스캔이
                    // 재시도마다(초당 2회) 인게임 내내 돌게 됩니다.
                    string statusMsg = $"[ExperimentHitPoint] 프리팹 대기 중: candidates={DescribeCandidates(candidates)}";
                    if (!string.Equals(lastStatusLog, statusMsg, StringComparison.Ordinal))
                    {
                        lastStatusLog = statusMsg;
                        ModLogger.Verbose($"{statusMsg}, loaded={DescribeLoadedHitPoints()}");
                    }
                }
            }
            catch (Exception ex)
            {
                // 예외는 여기서 삼키므로 FeatureGuard의 로그 스로틀링이 닿지 않습니다. 재시도가 스테이지당 최대 40회라
                // 같은 예외의 스택 전체가 40번 찍히지 않도록, 내용이 바뀔 때만 전체를 남깁니다.
                string errorText = ex.ToString();
                if (!string.Equals(lastErrorText, errorText, StringComparison.Ordinal))
                {
                    lastErrorText = errorText;
                    ModLogger.Error($"[ExperimentHitPoint] 설치 중 예외 (같은 예외는 재시도마다 다시 남기지 않습니다): {ex}");
                }
            }
        }

        private static string lastErrorText;

        /// <summary>
        /// SceneObjectController 하위에 이전 씬/호스트 곡에서 남은 다른 HitPoints 인스턴스가 중복으로 쌓여 있으면 정리합니다.
        /// </summary>
        private static void CleanupStaleChildHitPoints(Transform parent, GameObject activeHitPoint)
        {
            if (parent == null || activeHitPoint == null) return;

            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child == null || child.gameObject == null || child.gameObject == activeHitPoint)
                {
                    continue;
                }

                if (TryParseHitPointScene(child.name, out _))
                {
                    ModLogger.Verbose($"[ExperimentHitPoint] 중복 판정선(HitPoints) 인스턴스 정리: {child.name}");
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
        }

        private static void LogStatusOnce(string message)
        {
            if (string.Equals(lastStatusLog, message, StringComparison.Ordinal))
            {
                return;
            }

            lastStatusLog = message;
            ModLogger.Verbose(message);
        }

        private static GameObject FindActiveGameObject(string name)
        {
            return GameObject.Find(name);
        }

        private static GameObject FindInactivePrefab(string prefabName, ref bool scannedThisRetry)
        {
            if (prefabCache.TryGetValue(prefabName, out GameObject cached))
            {
                if (cached != null)
                {
                    return cached;
                }
                prefabCache.Remove(prefabName);
            }

            if (scannedThisRetry)
            {
                return null;
            }
            scannedThisRetry = true;

            var gameObjects = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int i = 0; i < gameObjects.Count; i++)
            {
                GameObject gameObject = gameObjects[i];
                if (gameObject != null
                    && !gameObject.scene.IsValid()
                    && gameObject.name.StartsWith("HitPoints_", StringComparison.Ordinal))
                {
                    prefabCache[gameObject.name] = gameObject;
                }
            }

            if (prefabCache.TryGetValue(prefabName, out GameObject found) && found != null)
            {
                return found;
            }

            // 찾지 못한 결과는 캐시하지 않습니다. 프리팹이 나중에 로드될 수 있어 다음 시도에서 다시 찾아야 합니다.
            // 검색 횟수는 호출부(RetryInterval 0.5초, MaxInstallAttempts 40회)가 제한합니다.
            return null;
        }

        private static GameObject FindActiveHitPointInstance(string prefabName)
        {
            GameObject clone = GameObject.Find(prefabName + "(Clone)");
            if (clone != null) return clone;
            return GameObject.Find(prefabName);
        }

        private static GameObject FindChildByName(Transform parent, string name)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (string.Equals(child.name, name, StringComparison.Ordinal))
                {
                    return child.gameObject;
                }
            }

            return null;
        }

        private static string GetPath(Transform transform)
        {
            string path = transform.name;
            Transform parent = transform.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }

            return path;
        }
    }
}
