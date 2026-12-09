using System;
using UnityEngine;
using UnityEngine.UI;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.UI.Panels;

namespace muse_dash_test
{
    public static class CustomRecordUiPatchHelper
    {
        // 콤보 표시값: 실제 최대 콤보(record.maxCombo)를 씁니다. 풀콤보 기록은 콤보에 들어가는 노트 수를
        // 넘을 수 없으므로 그 값으로 자릅니다. 예전 저장 코드는 풀콤보면 하트·음표까지 센 전체 노트 수를
        // 최대 콤보로 저장했고(neon: 888, 실제 863), 기록 병합은 큰 값을 유지하므로 표시에서 바로잡습니다.
        public static string FormatCombo(CustomRecordStore.PlayRecord r)
        {
            if (!r.isFullCombo) return r.maxCombo.ToString(System.Globalization.CultureInfo.InvariantCulture);

            int comboNotes = CustomRecordStore.ComboNoteCount(r.noteCount, r.hearts, r.blueNotes);
            int combo = comboNotes > 0 ? Math.Min(r.maxCombo, comboNotes) : r.maxCombo;
            return combo.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        // 점수 표시값: 게임에서 읽어 저장한 실제 점수를 천 단위 구분으로 표시합니다.
        public static string FormatScore(CustomRecordStore.PlayRecord r)
            => r.score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

        // 정확도 표시값: 저장값은 0~1(GetAccuracy)이라 백분율(×100)로 변환해 표시합니다.
        public static string FormatAccuracy(CustomRecordStore.PlayRecord r)
            => (r.accuracy * 100f).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "%";

        public static void ApplyCustomRecordToPnlStage(PnlStage stage, MusicInfo musicInfo)
        {
            try
            {
                if (stage == null || stage.gameObject == null || !stage.gameObject.activeInHierarchy || musicInfo == null) return;
                if (!CustomContentIds.IsVirtualSong(musicInfo.uid)) return;

                int difficulty = CustomRecordStore.ResolveSelectedDifficulty();

                ModLogger.Verbose($"[CustomRecordUiPatchHelper.PnlStage] 적용 감지: uid={musicInfo.uid}, diff={difficulty}");

                var record = CustomRecordStore.LoadResult(musicInfo.uid, difficulty);
                if (record != null)
                {
                    if (stage.stageAchievementPercent != null)
                    {
                        var textComp = stage.stageAchievementPercent.GetComponentInChildren<Text>(true);
                        if (textComp != null)
                        {
                            textComp.text = FormatAccuracy(record);
                            stage.stageAchievementPercent.SetActive(true);
                            ModLogger.Verbose($"[CustomRecordUiPatchHelper.PnlStage] UI 갱신 성공 -> {FormatAccuracy(record)}");
                        }
                    }
                }
                else
                {
                    if (stage.stageAchievementPercent != null)
                    {
                        stage.stageAchievementPercent.SetActive(false);
                        ModLogger.Verbose("[CustomRecordUiPatchHelper.PnlStage] UI 갱신 성공 -> 기록 없음으로 비활성화");
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[CustomRecordUiPatchHelper.PnlStage] Custom record UI apply error", "[CustomRecordUiPatchHelper.PnlStage] Custom record UI apply error", ex);
            }
        }

        public static void ApplyCustomRecordToPnlPreparation(Il2Cpp.PnlPreparation prep)
        {
            try
            {
                if (prep == null || prep.gameObject == null || !prep.gameObject.activeInHierarchy) return;
                string uid = CustomPlaySession.Current.LastKnownMusicUid;
                if (!CustomContentIds.IsVirtualSong(uid)) return;

                int difficulty = CustomRecordStore.ResolveSelectedDifficulty();

                ModLogger.Verbose($"[CustomRecordUiPatchHelper.PnlPrep] 적용 감지: uid={uid}, diff={difficulty}");

                var record = CustomRecordStore.LoadResult(uid, difficulty);
                if (record != null)
                {
                    if (prep.btnDownloadReport != null)
                    {
                        prep.btnDownloadReport.gameObject.SetActive(true);
                        prep.btnDownloadReport.interactable = true;
                        ModLogger.Verbose("[CustomRecordUiPatchHelper.PnlPrep] btnDownloadReport 활성화");
                    }
                    if (prep.stageAchievementValue != null)
                    {
                        prep.stageAchievementValue.text = FormatAccuracy(record);
                        ModLogger.Verbose($"[CustomRecordUiPatchHelper.PnlPrep] UI 갱신 성공 -> {FormatAccuracy(record)}");
                    }
                }
                else
                {
                    if (prep.btnDownloadReport != null)
                    {
                        prep.btnDownloadReport.gameObject.SetActive(false);
                        prep.btnDownloadReport.interactable = false;
                        ModLogger.Verbose("[CustomRecordUiPatchHelper.PnlPrep] btnDownloadReport 비활성화 (기록 없음)");
                    }
                    if (prep.stageAchievementValue != null)
                    {
                        prep.stageAchievementValue.text = "";
                        ModLogger.Verbose("[CustomRecordUiPatchHelper.PnlPrep] UI 갱신 성공 -> 기록 없음 (빈 문자열)");
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[CustomRecordUiPatchHelper.PnlPrep] Custom record UI apply error", "[CustomRecordUiPatchHelper.PnlPrep] Custom record UI apply error", ex);
            }
        }

        public static System.Collections.IEnumerator DelayedApplyPrep(Il2Cpp.PnlPreparation prep, float delay, int generation = -1)
        {
            yield return new WaitForSeconds(delay);
            if (generation >= 0 && generation != DelayedPrepGeneration) yield break;
            if (prep == null || prep.gameObject == null || !prep.gameObject.activeInHierarchy) yield break;
            ApplyCustomRecordToPnlPreparation(prep);
        }

        private static int DelayedPrepGeneration;

        internal static int NextDelayedPrepGeneration() => System.Threading.Interlocked.Increment(ref DelayedPrepGeneration);

        public static void ApplyCustomRecordToPnlRecord(Il2Cpp.PnlRecord pnlRecord)
        {
            try
            {
                if (pnlRecord == null || pnlRecord.gameObject == null) return;
                string uid = CustomPlaySession.Current.LastKnownMusicUid;
                if (!CustomContentIds.IsVirtualSong(uid)) return;

                int difficulty = CustomRecordStore.ResolveSelectedDifficulty();

                ModLogger.Verbose($"[CustomRecordUiPatchHelper.PnlRecord] 적용 감지: uid={uid}, diff={difficulty}");

                var record = CustomRecordStore.LoadResult(uid, difficulty);
                if (record != null)
                {
                    if (pnlRecord.txtAccuracy != null)
                    {
                        pnlRecord.txtAccuracy.text = FormatAccuracy(record);
                    }
                    if (pnlRecord.txtClear != null)
                    {
                        int playCount = record.playCount > 0 ? record.playCount : 1;
                        pnlRecord.txtClear.text = playCount.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    }

                    if (pnlRecord.txtCombo != null)
                    {
                        pnlRecord.txtCombo.text = FormatCombo(record);
                    }

                    if (pnlRecord.imgIconFc != null)
                    {
                        pnlRecord.imgIconFc.SetActive(record.isFullCombo);
                    }

                    if (pnlRecord.txtScore != null)
                    {
                        pnlRecord.txtScore.text = FormatScore(record);
                    }

                    ModLogger.Verbose($"[CustomRecordUiPatchHelper.PnlRecord] UI 상세정보 갱신 성공 -> acc={FormatAccuracy(record)}, clear={record.playCount}, FC={record.isFullCombo}, AP={record.isAllPerfect}");
                }
                else
                {
                    if (pnlRecord.txtAccuracy != null) pnlRecord.txtAccuracy.text = "-";
                    if (pnlRecord.txtClear != null) pnlRecord.txtClear.text = "-";
                    if (pnlRecord.txtCombo != null) pnlRecord.txtCombo.text = "-";
                    if (pnlRecord.imgIconFc != null) pnlRecord.imgIconFc.SetActive(false);
                    if (pnlRecord.txtScore != null) pnlRecord.txtScore.text = "-";
                    ModLogger.Verbose("[CustomRecordUiPatchHelper.PnlRecord] UI 상세정보 갱신 성공 -> 기록 없음으로 초기화 (-)");
                }
            }
            catch (Exception ex)
            {
                ModLogger.ErrorOnce("[CustomRecordUiPatchHelper.PnlRecord] Custom record UI apply error", "[CustomRecordUiPatchHelper.PnlRecord] Custom record UI apply error", ex);
            }
        }
    }
}
