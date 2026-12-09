using HarmonyLib;
using Il2CppAssets.Scripts.PeroTools.Nice.Datas;
using Il2CppAssets.Scripts.PeroTools.Nice.Interface;
using Il2CppSystem.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// 세이브 파일 오염 방지를 위해 가상 앨범/곡 기록(1999-x, 1998-x)이 디스크에 물리적으로 저장되기 직전
    /// DataManager.Save() 시점에 인메모리 DB에서 모든 가상 데이터(필드, 최고점수 리스트, 최근플레이 리스트 등)를
    /// 정밀하게 제거하여 원본 세이브 파일의 순수성을 보장하는 하모니 패치 클래스입니다.
    /// </summary>
    [HarmonyPatch(typeof(DataManager), nameof(DataManager.Save), new System.Type[0])]
    public static class DataManager_Save_Patch
    {
        [HarmonyPrefix]
        public static void Prefix(DataManager __instance)
        {
            // 화면용으로 강제 true로 바꾼 IsUnlockAllMaster를 원래 값으로 되돌린 뒤 저장합니다.
            // 이걸 빼면 강제값이 세이브 파일에 그대로 남습니다(UnlockAllMasterGuard 참고).
            RestoreUnlockAllMasterForSave(__instance);

            // '마지막 선택'이 커스텀 태그·곡을 가리키면 바닐라 값으로 저장합니다. 모드를 뺀 뒤 곡 선택 화면이 멈추지 않게(SaveSelectionRules).
            SaveSelectionGuard.SanitizeForSave(__instance);

            try
            {
                if (__instance == null) return;

                ModLogger.Verbose($"[DataManager_Save_Patch] DataManager.Save() 호출 감지 - 오염 방지를 위한 정밀 클렌징을 개시합니다. (persistentDataPath={Application.persistentDataPath})");

                var datas = __instance.datas;
                if (datas == null)
                {
                    ModLogger.Warning("[DataManager_Save_Patch] DataManager.datas가 null입니다.");
                    return;
                }

                // 세 정화 단계는 서로 독립이라 하나씩 격리합니다. 예전에는 한 단계가 던지면(게임 업데이트로 한 컬렉션의 구조가
                // 바뀐 경우 등) 뒤 단계가 통째로 건너뛰어져, 멀쩡히 지울 수 있던 가상 곡 기록까지 세이브 파일에 남았습니다.
                int totalRemovedFields = 0;

                // 1. 제네릭 컬렉션 필드 클렌징 (Account, Task, IAP, StageAchievement 등)
                RunCleanStep("컬렉션 필드", () => totalRemovedFields = CleanCollectionFields(datas));

                // 2. Achievement 및 Account 컬렉션 내부 리스트 클렌징 (최고점수, 최근 플레이, 패스/풀콤보/실패 기록, 즐겨찾기/히스토리 등)
                RunCleanStep("Achievement 리스트", () => CleanAchievementLists(datas));
                RunCleanStep("Account 리스트", () => CleanAccountLists(datas));

                ModLogger.Verbose($"[DataManager_Save_Patch] 세이브 데이터 정밀 정화 완료(제거 필드 {totalRemovedFields}개). 깨끗한 상태로 안전하게 저장을 계속 진행합니다.");
            }
            catch (System.Exception ex)
            {
                ModLogger.Error($"[DataManager_Save_Patch] Save Prefix 정화 중 예외 발생: {ex}");
            }
        }

        private static void RunCleanStep(string stepName, System.Action step)
        {
            try
            {
                step();
            }
            catch (System.Exception ex)
            {
                ModLogger.Error($"[DataManager_Save_Patch] 세이브 정화 단계 '{stepName}' 실패(나머지 단계는 계속합니다): {ex}");
            }
        }

        private static int CleanCollectionFields(Il2CppSystem.Collections.Generic.Dictionary<string, IData> datas)
        {
            int totalRemovedFields = 0;
            foreach (var k in datas.Keys)
            {
                var subData = datas[k];
                var fields = subData?.fields;
                if (fields == null) continue;

                var keysToRemove = new System.Collections.Generic.List<string>();
                foreach (var key in fields.Keys)
                {
                    if (CustomContentIds.IsVirtualContent(key))
                    {
                        keysToRemove.Add(key);
                    }
                }

                if (keysToRemove.Count == 0) continue;

                ModLogger.Verbose($"[DataManager_Save_Patch] -> '{k}' 컬렉션에서 가상 필드 {keysToRemove.Count}개 제거 중: {string.Join(", ", keysToRemove)}");
                foreach (var key in keysToRemove)
                {
                    fields.Remove(key);
                }
                totalRemovedFields += keysToRemove.Count;
            }
            return totalRemovedFields;
        }

        private static void CleanAchievementLists(Il2CppSystem.Collections.Generic.Dictionary<string, IData> datas)
        {
            if (!datas.TryGetValue("Achievement", out IData achData)) return;

            var fields = achData?.fields;
            if (fields == null) return;

            // 2-1. highest 최고 기록 리스트 클렌징
            CleanAchievementDataList(fields, "highest", "가상 곡 플레이 결과");

            // 2-2. recentPassLevelData 최근 플레이 리스트 클렌징
            CleanAchievementDataList(fields, "recentPassLevelData", "가상 곡 기록");

            // 2-3. fail_count 실패 횟수 리스트 클렌징
            CleanAchievementDataList(fields, "fail_count", "가상 곡 실패 기록");

            // 2-4. easy_pass, hard_pass, master_pass, full_combo_music 문자열 리스트 클렌징
            CleanAchievementPassLists(fields);
        }

        private static readonly string[] AccountStringListKeys =
        {
            "History", "ForceSelectedHistory", "Collections", "Hides", "UnlockMasters", "UnlockAlbums"
        };

        private static readonly string[] AccountDataListKeys =
        {
            "Brightnesses", "LevelConfig", "UnlockStages"
        };

        private static void CleanAccountLists(Il2CppSystem.Collections.Generic.Dictionary<string, IData> datas)
        {
            if (!datas.TryGetValue("Account", out IData accountData)) return;

            var fields = accountData?.fields;
            if (fields == null) return;

            foreach (var sk in AccountStringListKeys)
            {
                if (!fields.TryGetValue(sk, out IVariable strVar) || strVar == null) continue;
                var strList = VariableUtils.GetResult<Il2CppSystem.Collections.Generic.List<string>>(strVar);
                if (strList == null) continue;

                int removed = CleanStringList(strList);
                if (removed > 0)
                {
                    ModLogger.Verbose($"[DataManager_Save_Patch] -> Account.{sk} 리스트에서 가상 항목 {removed}개 클렌징 완료.");
                }
            }

            foreach (var dk in AccountDataListKeys)
            {
                CleanNamedDataList(fields, "Account", dk, "가상 곡 설정");
            }
        }

        private static void CleanAchievementDataList(
            Il2CppSystem.Collections.Generic.Dictionary<string, IVariable> fields,
            string fieldKey,
            string logLabel)
        {
            CleanNamedDataList(fields, "Achievement", fieldKey, logLabel);
        }

        private static void CleanNamedDataList(
            Il2CppSystem.Collections.Generic.Dictionary<string, IVariable> fields,
            string sectionName,
            string fieldKey,
            string logLabel)
        {
            if (!fields.TryGetValue(fieldKey, out IVariable listVar) || listVar == null) return;

            var dataList = VariableUtils.GetResult<Il2CppSystem.Collections.Generic.List<IData>>(listVar);
            if (dataList == null) return;

            int removed = CleanIDataList(dataList);
            if (removed > 0)
            {
                ModLogger.Verbose($"[DataManager_Save_Patch] -> {sectionName}.{fieldKey} 리스트에서 {logLabel} {removed}개 클렌징 완료.");
            }
        }

        private static readonly string[] AchievementPassKeys = { "easy_pass", "hard_pass", "master_pass", "full_combo_music" };

        private static void CleanAchievementPassLists(Il2CppSystem.Collections.Generic.Dictionary<string, IVariable> fields)
        {
            foreach (var pk in AchievementPassKeys)
            {
                if (!fields.TryGetValue(pk, out IVariable passVar) || passVar == null) continue;

                var passList = VariableUtils.GetResult<Il2CppSystem.Collections.Generic.List<string>>(passVar);
                if (passList == null) continue;

                int passRemoved = CleanStringList(passList);
                if (passRemoved > 0)
                {
                    ModLogger.Verbose($"[DataManager_Save_Patch] -> Achievement.{pk} 리스트에서 가상 클리어 {passRemoved}개 클렌징 완료.");
                }
            }
        }

        /// <summary>
        /// 저장이 끝난 뒤 화면 표시를 위해 강제 설정을 다시 겁니다(Prefix에서 원래 값으로 되돌렸기 때문).
        /// 원본 Save가 예외를 던지면 이 Postfix는 건너뛰어지므로, 그때는 다음 곡 선택 진입 때 다시 걸립니다.
        /// </summary>
        [HarmonyPostfix]
        public static void Postfix(DataManager __instance)
        {
            try
            {
                ReapplyUnlockAllMasterAfterSave(__instance);
                SaveSelectionGuard.RestoreAfterSave();
            }
            catch (System.Exception ex)
            {
                ModLogger.Warning($"[DataManager_Save_Patch] Postfix 예외: {ex.Message}");
            }
        }

        /// <summary>
        /// 강제 설정했던 IsUnlockAllMaster를 저장 직전 원래 값으로 되돌립니다.
        /// 강제한 적이 없으면(캡처 전) 아무것도 건드리지 않습니다. 원본을 모르는 상태에서 덮으면 원본을 망가뜨리기 때문입니다.
        /// </summary>
        private static void RestoreUnlockAllMasterForSave(DataManager dataManager)
        {
            if (!UnlockAllMasterGuard.IsCaptured) return;
            SetUnlockAllMaster(dataManager, UnlockAllMasterGuard.GetRestoreValue(), "저장 직전 원복");
        }

        private static void ReapplyUnlockAllMasterAfterSave(DataManager dataManager)
        {
            if (!UnlockAllMasterGuard.IsCaptured) return;
            SetUnlockAllMaster(dataManager, true, "저장 후 재강제");
        }

        private static void SetUnlockAllMaster(DataManager dataManager, bool value, string reason)
        {
            try
            {
                if (dataManager == null) return;

                var account = dataManager["Account"]?.TryCast<DataObject>();
                if (account == null) return;

                IVariable val = account["IsUnlockAllMaster"];
                if (val == null) return;

                VariableUtils.SetResult(val, (Il2CppSystem.Object)value);
            }
            catch (System.Exception ex)
            {
                ModLogger.Error($"[DataManager_Save_Patch] IsUnlockAllMaster {reason} 실패: {ex}");
            }
        }

        /// <summary>
        /// IData 리스트 내부를 순회하며 가상 곡 관련 결과를 제거합니다.
        /// </summary>
        private static int CleanIDataList(Il2CppSystem.Collections.Generic.List<IData> list)
        {
            if (list == null) return 0;
            int removedCount = 0;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                var item = list[i];
                if (item == null) continue;

                // 1. SavedSongResult 형변환 시도 (NoInlining으로 격리해 게임 업데이트로 SavedSongResult가 바뀌어도 아래 2단계 폴백이 살게 함)
                if (!_savedSongResultUnavailable)
                {
                    try
                    {
                        if (TryGetSavedSongResultUid(item, out string fastUid))
                        {
                            if (CustomContentIds.IsVirtualContent(fastUid))
                            {
                                list.RemoveAt(i);
                                removedCount++;
                            }
                            continue;
                        }
                    }
                    catch (System.Exception ex)
                    {
                        _savedSongResultUnavailable = true;
                        ModLogger.Verbose($"[DataManager_Save_Patch] SavedSongResult 직접 조회 비활성화, fields 폴백 전환: {ex.GetType().Name}");
                    }
                }

                // 2. 제네릭 IData fields 기반 Fallback 대조
                var fields = item.fields;
                if (fields != null && fields.TryGetValue("uid", out IVariable uidVar) && uidVar != null)
                {
                    var valObj = VariableUtils.GetResult<Il2CppSystem.Object>(uidVar);
                    if (valObj != null)
                    {
                        string uid = valObj.ToString();
                        if (CustomContentIds.IsVirtualContent(uid))
                        {
                            list.RemoveAt(i);
                            removedCount++;
                        }
                    }
                }
            }
            return removedCount;
        }

        private static bool _savedSongResultUnavailable;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool TryGetSavedSongResultUid(IData item, out string uid)
        {
            var songResult = item.TryCast<Il2Cpp.SavedSongResult>();
            if (songResult != null)
            {
                uid = songResult.uid;
                return true;
            }
            uid = null;
            return false;
        }

        /// <summary>
        /// string 리스트 내부를 순회하며 가상 곡 UIDs를 제거합니다.
        /// </summary>
        private static int CleanStringList(Il2CppSystem.Collections.Generic.List<string> list)
        {
            if (list == null) return 0;
            int removedCount = 0;

            for (int i = list.Count - 1; i >= 0; i--)
            {
                string val = list[i];
                if (CustomContentIds.IsVirtualContent(val))
                {
                    list.RemoveAt(i);
                    removedCount++;
                }
            }
            return removedCount;
        }
    }
}
