using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSpine.Unity;
using UnityEngine;

namespace muse_dash_test
{
    /// <summary>
    /// 노트 스켈레톤을 게임 루트 <c>skin test/note/{원본 스켈레톤 이름}/</c>의 세트로 바꿉니다(규칙은 <see cref="NoteSkinRules"/>).
    /// 폴더 고르기는 캐릭터 스킨과 같은 <see cref="SkinFolderRules"/>입니다(옛 배치 <c>skin test/{세트}/</c>도 읽습니다).
    ///
    /// <para><b>언제</b>: <c>SpineActionController.Init</c> Postfix에서만 합니다. 노트는 풀에서 다시 쓰지 않고
    /// 노트마다 인스턴스가 따로라 한 번 바꾸면 끝까지 그 스킨입니다. <c>OnControllerStart</c>에서 다시 하지 않는 이유는
    /// 그 시점에 <c>Initialize(true)</c>를 부르면 재생 중인 상태를 지우기 때문입니다.</para>
    ///
    /// <para><b>무엇을 지키나</b>
    /// <list type="bullet">
    /// <item><b>크리스마스 곡에만</b> 적용됩니다: info.txt에 '크리스마스 … = 활성화'(<see cref="HwaManifest.ChristmasScene"/>)를 둔 커스텀 곡,
    ///   또는 <see cref="ModConfig.ForceChristmas"/>를 켠 때. 판정은 <see cref="ChristmasFestival.ShouldApplyNoteSkinForCurrentSong"/>로, 배경·보스와 같되
    ///   config.txt '공식곡에서도 크리스마스 적용하기'는 보지 않습니다(그 옵션은 배경·보스만 바꿈).
    ///   그 밖의 곡(공식 곡 포함)은 원본 노트 그대로입니다. 세트 폴더가 없어도 아무것도 하지 않습니다.</item>
    /// <item>캐릭터 주입기가 이미 바꾼 스켈레톤은 건드리지 않습니다.</item>
    /// <item><c>scale</c>은 원본 에셋 값 × 2입니다(<see cref="NoteSkinRules.RuntimeScale"/>). 스킨 파일 좌표가 원본의 절반이라는
    ///   커스텀 캐릭터 스킨의 관행(0.005 원본에 0.01 고정)을 따릅니다.</item>
    /// <item>프리팹의 <c>actionData</c>·<c>m_FeverActionData</c>가 부르는 애니메이션이 새 스켈레톤에 하나라도 없으면
    ///   <b>주입을 건너뜁니다</b>. 멈추거나 안 보이는 노트보다 원본 노트가 낫습니다.</item>
    /// <item>주입 뒤 <c>InitSkField</c>를 다시 불러 <c>m_Bones</c>가 새 스켈레톤의 본을 가리키게 합니다.</item>
    /// </list></para>
    ///
    /// <para><b>비용</b>: <c>Init</c>은 곡 로딩 중 노트 수만큼 불립니다. 세트 파일 확인은 세트마다 몇 초에 한 번만 하고, 계약 검사 결과도 (에셋, 애니메이션 이름 목록)별로 보관합니다.
    /// 그래도 노트마다 <c>Initialize(true)</c>는 피할 수 없으니 바뀐 노트 수를 로그로 남겨 로딩 시간과 견줘 봅니다.</para>
    /// </summary>
    internal static class NoteSkinInjector
    {
        /// <summary>세트 파일을 다시 확인하기까지의 간격(초). 곡 로딩은 몇 초 안에 끝나므로 로딩 중에는 한 번만 봅니다.</summary>
        private const float RevalidateSeconds = 2f;

        private sealed class SetEntry
        {
            public SkeletonDataAsset Asset;
            public long Stamp;
            /// <summary>파일은 있었지만 만들지 못했음. 같은 파일로 다시 만들지 않습니다(노트마다 예외 로그가 쌓이지 않게).</summary>
            public bool Failed;
            public float CheckedAt;
        }

        // 키: 세트 이름 + scale. 파일이 없으면 Asset이 null인 항목으로 "없음"을 기억합니다.
        // 폴더(새 배치/옛 배치)는 다시 확인할 때만 고릅니다. 노트마다 File.Exists를 부르지 않으려는 것입니다.
        private static readonly Dictionary<string, SetEntry> Sets = new Dictionary<string, SetEntry>(StringComparer.OrdinalIgnoreCase);

        // 우리가 만든 에셋의 포인터. 이미 바꾼 노트를 다시 바꾸지 않으려고 씁니다.
        private static readonly HashSet<IntPtr> OwnAssets = new HashSet<IntPtr>();

        // 스킨 파일이 바뀌어 새 에셋으로 갈아 끼운 옛 에셋. 풀링된 노트(같은 배틀에서 재사용됨)가 아직 이 에셋의
        // 머티리얼·텍스처로 그리고 있을 수 있어 즉시 파괴하지 않고, 그 노트들이 씬과 함께 사라지는 씬 전환
        // (ResetSceneCache) 때 파괴합니다. 감사 17차에서 하위 머티리얼·텍스처까지 파괴하게 된 뒤로, 배틀 중에
        // 스킨 파일을 덮어쓰면 화면의 노트가 지워진 머티리얼로 그려질 수 있었습니다(OwnAssets에서도 그때까지 빼지 않음).
        private static readonly List<SkeletonDataAsset> RetiredAssets = new List<SkeletonDataAsset>();

        // 키: 에셋 포인터 + 요구 애니메이션 이름 목록. 값: 빠진 이름(없으면 빈 목록).
        private static readonly Dictionary<string, List<string>> ContractVerdicts = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        private static readonly HashSet<string> WarnedContracts = new HashSet<string>(StringComparer.Ordinal);
        private static readonly Dictionary<PointerContractKey, CachedContractVerdict> PointerContracts = new Dictionary<PointerContractKey, CachedContractVerdict>();
        // 원본 SkeletonDataAsset 포인터 → 해석된 커스텀 스킨(없으면 Asset=null). RevalidateSeconds 동안 노트별 이름·머티리얼 마샬링을 건너뜁니다.
        private static readonly Dictionary<IntPtr, (SkeletonDataAsset Asset, string BaseName, float CheckedAt)> PointerAssets =
            new Dictionary<IntPtr, (SkeletonDataAsset, string, float)>();

        private readonly struct PointerContractKey : IEquatable<PointerContractKey>
        {
            public readonly IntPtr CustomAsset;
            public readonly IntPtr OriginalAsset;
            public readonly IntPtr ActionData;
            public readonly IntPtr FeverActionData;

            public PointerContractKey(IntPtr customAsset, IntPtr originalAsset, IntPtr actionData, IntPtr feverActionData)
            {
                CustomAsset = customAsset;
                OriginalAsset = originalAsset;
                ActionData = actionData;
                FeverActionData = feverActionData;
            }

            public bool Equals(PointerContractKey other)
            {
                return CustomAsset == other.CustomAsset
                    && OriginalAsset == other.OriginalAsset
                    && ActionData == other.ActionData
                    && FeverActionData == other.FeverActionData;
            }

            public override bool Equals(object obj) => obj is PointerContractKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = CustomAsset.GetHashCode();
                    hash = hash * 397 ^ OriginalAsset.GetHashCode();
                    hash = hash * 397 ^ ActionData.GetHashCode();
                    hash = hash * 397 ^ FeverActionData.GetHashCode();
                    return hash;
                }
            }
        }

        private sealed class CachedContractVerdict
        {
            public string Key;
            public List<string> Missing;
        }

        private static int injectedCount;

        // 지금 곡이 크리스마스 곡인지. Init은 노트 수만큼 불리므로 같은 곡 내에서는 RevalidateSeconds 동안 판정을 재사용합니다.
        // 단, 곡(UID)이 달라진 경우에는 캐시를 즉시 무효화하여 다른 곡으로 판정이 누출되는 것을 방지합니다.
        private static string lastCheckedUid;
        private static bool lastShouldApplyExperimentChart;
        private static bool christmasGate;
        private static float christmasGateCheckedAt = float.NegativeInfinity;
        private static string lastGateLog;

        /// <summary>
        /// 씬 전환 시 파괴될 수 있는 원본 에셋·액션 데이터 포인터 캐시를 비워
        /// 포인터 누적과 네이티브 주소 재사용 오매칭을 방지합니다.
        /// </summary>
        public static void ResetSceneCache()
        {
            PointerAssets.Clear();
            PointerContracts.Clear();
            ContractVerdicts.Clear();
            WarnedContracts.Clear();
            injectedCount = 0;
            lastCheckedUid = null;
            lastShouldApplyExperimentChart = false;
            christmasGateCheckedAt = float.NegativeInfinity;
            DestroyRetiredAssets();
        }

        /// <summary>교체된 옛 에셋(<see cref="RetiredAssets"/>)을 하위 네이티브 리소스까지 파괴합니다. 씬 전환 때만 부릅니다.</summary>
        private static void DestroyRetiredAssets()
        {
            if (RetiredAssets.Count == 0) return;

            int count = RetiredAssets.Count;
            for (int i = 0; i < RetiredAssets.Count; i++)
            {
                var asset = RetiredAssets[i];
                if (asset is null) continue;
                OwnAssets.Remove(asset.Pointer);
                // 본체 SkeletonDataAsset이 이미 네이티브 파괴되었더라도 OwnedResources의 하위 리소스
                // (Texture2D·Material·TextAsset, HideFlags.DontUnloadUnusedAsset)를 회수하기 위해
                // Unity != null 가드 없이 DestroyRuntimeAsset을 호출합니다.
                CustomSkinInjector.DestroyRuntimeAsset(asset);
            }
            RetiredAssets.Clear();
            ModLogger.Verbose($"[NoteSkin] 교체된 옛 노트 스킨 에셋 {count}개를 씬 전환 때 해제했습니다.");
        }

        public static void TryInject(SpineActionController sac)
        {
            if (!ModConfig.EnableSpineSkin) return;
            if (sac is null) return;

            try
            {
                TryInjectCore(sac);
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("NoteSkin.Inject", $"[NoteSkin] 주입 예외: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryInjectCore(SpineActionController sac)
        {
            if (sac == null) return;
            if (!IsChristmasSong()) return;

            var ska = sac.skeletonAnimation;
            if (ska == null) return;

            var original = ska.skeletonDataAsset;
            if (original == null) return;
            IntPtr origPtr = original.Pointer;
            if (OwnAssets.Contains(origPtr)) return;
            if (CustomSkinInjector.IsCachedAsset(original)) return;
            if (InjectHelper.IsKnownCharacterObject(sac, original.name)) return;

            float now = Time.realtimeSinceStartup;
            SkeletonDataAsset custom;
            string baseName;
            if (PointerAssets.TryGetValue(origPtr, out var ptrHit)
                && now - ptrHit.CheckedAt < RevalidateSeconds
                && (ptrHit.Asset is null || ptrHit.Asset != null))
            {
                custom = ptrHit.Asset;
                baseName = ptrHit.BaseName;
            }
            else
            {
                baseName = NoteSkinRules.BaseNameFromAssetName(original.name);
                custom = baseName != null
                    ? GetOrBuild(baseName, NoteSkinRules.RuntimeScale(original.scale), CustomSkinInjector.PrimaryMaterialOf(original))
                    : null;
                PointerAssets[origPtr] = (custom, baseName, now);
            }

            if (custom == null) return;

            var skeletonData = custom.GetSkeletonData(true);
            if (skeletonData == null) return;

            var actionData = sac.actionData;
            var feverActionData = sac.m_FeverActionData;
            var pointerKey = new PointerContractKey(
                custom.Pointer,
                origPtr,
                actionData != null ? actionData.Pointer : IntPtr.Zero,
                feverActionData != null ? feverActionData.Pointer : IntPtr.Zero);

            string contractKey;
            List<string> missing;
            if (PointerContracts.TryGetValue(pointerKey, out var cachedVerdict))
            {
                contractKey = cachedVerdict.Key;
                missing = cachedVerdict.Missing;
            }
            else
            {
                var required = CollectRequiredAnimations(actionData, feverActionData);
                contractKey = custom.Pointer.ToInt64() + "|" + string.Join("\u0001", required);
                if (!ContractVerdicts.TryGetValue(contractKey, out missing))
                {
                    missing = NoteSkinRules.FindMissingAnimations(required, n => skeletonData.FindAnimation(n) != null);
                    ContractVerdicts[contractKey] = missing;
                }
                PointerContracts[pointerKey] = new CachedContractVerdict { Key = contractKey, Missing = missing };
            }

            if (missing.Count > 0)
            {
                if (WarnedContracts.Add(contractKey))
                {
                    ModLogger.Warning($"[NoteSkin] {baseName}: 프리팹 '{StripObjId(sac.gameObject.name)}'이(가) 부르는 애니메이션이 없어 원본 노트를 씁니다: {string.Join(", ", missing)}");
                }
                return;
            }

            ska.skeletonDataAsset = custom;
            ska.Initialize(true);
            sac.InitSkField(ska);

            injectedCount++;
            if (injectedCount == 1)
            {
                ModLogger.Msg($"[NoteSkin] 노트 스킨 주입 {injectedCount}개째 ({baseName}, {StripObjId(sac.gameObject.name)})");
            }
            else if (injectedCount % 200 == 0)
            {
                ModLogger.Verbose($"[NoteSkin] 노트 스킨 주입 {injectedCount}개째 ({baseName}, {StripObjId(sac.gameObject.name)})");
            }
        }

        /// <summary>노트 스킨을 씌울 곡인지(크리스마스 곡). 판정 결과가 바뀔 때만 로그를 남깁니다.</summary>
        private static bool IsChristmasSong()
        {
            float now = Time.realtimeSinceStartup;
            string currentUid = CustomPlaySession.Current.SelectedMusicUid;
            if (string.IsNullOrEmpty(currentUid))
            {
                currentUid = CustomPlaySession.Current.LastKnownMusicUid;
            }
            bool currentExperiment = CustomPlaySession.Current.ShouldApplyExperimentChart;

            if (string.Equals(currentUid, lastCheckedUid, StringComparison.Ordinal)
                && currentExperiment == lastShouldApplyExperimentChart
                && now - christmasGateCheckedAt < RevalidateSeconds)
            {
                return christmasGate;
            }

            lastCheckedUid = currentUid;
            lastShouldApplyExperimentChart = currentExperiment;
            christmasGate = ChristmasFestival.ShouldApplyNoteSkinForCurrentSong(out string reason);
            christmasGateCheckedAt = now;

            string log = christmasGate
                ? $"[NoteSkin] 크리스마스 곡이라 노트 스킨을 씌웁니다 ({reason})"
                : "[NoteSkin] 크리스마스 곡이 아니라 노트 스킨을 쓰지 않습니다";
            if (log != lastGateLog)
            {
                lastGateLog = log;
                if (christmasGate)
                {
                    ModLogger.Msg(log);
                }
                else
                {
                    ModLogger.Verbose(log);
                }
            }

            return christmasGate;
        }

        private static SkeletonDataAsset GetOrBuild(string baseName, float scale, Material materialSource)
        {
            // 같은 스켈레톤을 다른 머티리얼로 그리는 프리팹이 있을 수 있어 머티리얼 이름도 키에 넣습니다.
            string materialKey = materialSource != null ? materialSource.name : "(default)";
            string key = baseName + "|" + scale.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + materialKey;
            float now = Time.realtimeSinceStartup;

            if (Sets.TryGetValue(key, out var entry))
            {
                bool fresh = now - entry.CheckedAt < RevalidateSeconds;
                bool isKnownMissingOrFailed = entry.Stamp == 0 || entry.Failed;
                if (fresh && (isKnownMissingOrFailed || (entry.Asset != null && CustomSkinInjector.HasHealthyMaterials(entry.Asset))))
                {
                    return entry.Asset != null ? entry.Asset : null;
                }
            }

            string skinDir = CustomSkinInjector.GetSetDirectory(SkinKind.Note, baseName);
            NoteSkinRules.GetSetPaths(skinDir, baseName, out string png, out string atlas, out string json);

            // 폴더를 옮겨도 크기·수정시각은 그대로라 stamp가 같을 수 있습니다. 내용이 같으니 만든 에셋을 그대로 씁니다.
            // 단, 씬 전환으로 머티리얼 셰이더가 손상(Hidden/InternalErrorShader)된 경우에는 재빌드합니다.
            long stamp = ReadStamp(png, atlas, json);
            bool healthyExisting = entry?.Asset != null && CustomSkinInjector.HasHealthyMaterials(entry.Asset);
            if (entry != null && entry.Stamp == stamp && (stamp == 0 || entry.Failed || healthyExisting))
            {
                entry.CheckedAt = now;
                return entry.Asset;
            }
            if (entry?.Asset != null && !healthyExisting)
            {
                ModLogger.Verbose($"[NoteSkin] {baseName}: 씬 전환으로 캐시 머티리얼 셰이더 손상 감지({CustomSkinInjector.DescribeMaterial(CustomSkinInjector.PrimaryMaterialOf(entry.Asset))}) → 재빌드합니다.");
            }

            // 스킨 파일이 애초에 없는 노트 스켈레톤을 처음 확인한 경우(entry == null && stamp == 0)에는
            // 새 에셋을 만들거나 기존 포인터를 교체하지 않으므로, 다른 노트의 계약 판정·중복 경고 억제 캐시를 지우지 않고 바로 기록합니다.
            if (entry == null && stamp == 0)
            {
                Sets[key] = new SetEntry { Asset = null, Stamp = 0, CheckedAt = now, Failed = false };
                return null;
            }

            if (entry?.Asset is not null && entry.Asset != null)
            {
                // 지금 파괴하지 않습니다. 풀링된 노트가 아직 옛 에셋으로 그리는 중일 수 있습니다(RetiredAssets 주석).
                // OwnAssets에도 남겨 둬, 옛 에셋을 든 노트를 원본으로 오인해 이름을 다시 해석하지 않게 합니다.
                RetiredAssets.Add(entry.Asset);
            }
            else if (entry?.Asset is not null)
            {
                // 본체만 이미 파괴되었더라도 포인터와 OwnedResources 하위 리소스를 함께 정리합니다.
                OwnAssets.Remove(entry.Asset.Pointer);
                CustomSkinInjector.DestroyRuntimeAsset(entry.Asset);
            }

            // 계약 판정은 에셋 포인터로 묶여 있어, 에셋을 새로 만들면 같은 주소가 다시 쓰일 수 있습니다.
            ContractVerdicts.Clear();
            WarnedContracts.Clear();
            PointerContracts.Clear();
            PointerAssets.Clear();

            SkeletonDataAsset asset = null;
            if (stamp != 0)
            {
                asset = CustomSkinInjector.BuildAsset("note:" + baseName, png, atlas, json, scale, materialSource);
                if (asset != null) OwnAssets.Add(asset.Pointer);
            }

            Sets[key] = new SetEntry { Asset = asset, Stamp = stamp, CheckedAt = now, Failed = stamp != 0 && asset == null };
            return asset;
        }

        /// <summary>세 파일의 크기·수정시각을 합친 값입니다. 하나라도 없으면 0입니다.</summary>
        private static long ReadStamp(string png, string atlas, string json)
        {
            long stamp = 17;
            if (!AccumulateFileStamp(ref stamp, png)
                || !AccumulateFileStamp(ref stamp, atlas)
                || !AccumulateFileStamp(ref stamp, json))
            {
                return 0;
            }
            return stamp == 0 ? 1 : stamp;
        }

        private static bool AccumulateFileStamp(ref long stamp, string path)
        {
            var info = new FileInfo(path);
            if (!info.Exists) return false;
            stamp = unchecked(stamp * 31 + info.Length);
            stamp = unchecked(stamp * 31 + info.LastWriteTimeUtc.Ticks);
            return true;
        }

        private static List<string> CollectRequiredAnimations(
            Il2CppReferenceArray<SkeletActionData> actionData,
            Il2CppReferenceArray<SkeletActionData> feverActionData)
        {
            var names = new List<string>();
            AppendActionNames(names, actionData);
            AppendActionNames(names, feverActionData);
            return names;
        }

        private static void AppendActionNames(List<string> names, Il2CppReferenceArray<SkeletActionData> actions)
        {
            if (actions == null) return;
            for (int i = 0; i < actions.Length; i++)
            {
                var data = actions[i];
                if (data == null) continue;

                var idx = data.actionIdx;
                if (idx == null) continue;
                for (int j = 0; j < idx.Length; j++)
                {
                    string name = idx[j];
                    if (!string.IsNullOrEmpty(name)) names.Add(name);
                }
            }
        }

        /// <summary><c>051001_road_nor_1(Clone)123</c> → <c>051001_road_nor_1</c>. 로그용입니다.</summary>
        private static string StripObjId(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return objectName;
            int clone = objectName.IndexOf("(Clone)", StringComparison.Ordinal);
            return clone >= 0 ? objectName.Substring(0, clone) : objectName;
        }
    }
}
