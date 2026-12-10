using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.TouhouLogic;
using Il2CppSpine.Unity;
using UnityEngine;

namespace muse_dash_test
{
    // 스테이지에서 특정 GameObject 이름의 캐릭터/고스트를 커스텀 스킨으로 교체한다.
    // 그림자는 대상에서 제외한다(사용자 요청으로 원래대로 유지).
    // (원래 spine skin 모드에서 이식: 주입 기능만 가져옴)
    internal static class InjectHelper
    {
        // GameObject 이름 -> skin test/character 폴더의 파일 베이스 이름({baseName}.png/.atlas/.json)
        private static readonly Dictionary<string, string> TargetToBaseName = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "black_girl_battle(Clone)", "char_3_black" },
            { "black_girl_battle_ghost(Clone)", "char_3_black" },
            { "sleepy_girl_battle(Clone)", "char_1_sleepy" },
            { "sleepy_girl_battle_ghost(Clone)", "char_1_sleepy" },
            { "rock_girl_battle(Clone)", "char_1_rock" },
            { "rock_girl_battle_ghost(Clone)", "char_1_rock" },
            { "rampage_girl_battle(Clone)", "char_1_rampage" },
            { "rampage_girl_battle_ghost(Clone)", "char_1_rampage" },
            { "violin_girl_battle(Clone)", "char_3_violin" },
            { "violin_girl_battle_ghost(Clone)", "char_3_violin" },
        };

        // Init에서 캐릭터 대상이 아님이 확인된 SpineActionController(대부분 노트·적 오브젝트) 포인터 집합입니다.
        // OnControllerStart는 실시간 배틀 도중 각 노트가 출발할 때마다 호출되므로, 여기서 포인터로 바로 걸러내어
        // 매 노트 스폰마다 gameObject 래퍼 + go.name 문자열 마샬링이 일어나는 것을 막습니다. 씬 전환 시 비웁니다.
        private static readonly HashSet<IntPtr> NonCharacterControllers = new HashSet<IntPtr>();
        private static readonly HashSet<string> LoggedInjections = new HashSet<string>(StringComparer.Ordinal);

        public static void ResetSceneCache()
        {
            NonCharacterControllers.Clear();
        }

        internal static bool IsKnownCharacterObject(SpineActionController instance, string skeletonAssetName)
        {
            try
            {
                if (instance == null) return false;
                if (!NonCharacterControllers.Contains(instance.Pointer))
                {
                    string objName = instance.gameObject?.name;
                    if (!string.IsNullOrEmpty(objName) && TargetToBaseName.ContainsKey(objName))
                    {
                        return true;
                    }
                }

                return !string.IsNullOrEmpty(skeletonAssetName)
                    && skeletonAssetName.StartsWith("char_", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[Inject] IsKnownCharacterObject 조회 예외(무시): {ex.GetType().Name}: {ex.Message}");
                return false;
            }
        }

        public static void TryInject(SpineActionController instance)
        {
            // EnableSpineSkin의 유일한 집행 지점입니다. 주입 훅이 Init/OnControllerStart 두 곳이라
            // 각 훅에 검사를 흩어 두면 하나를 빠뜨리기 쉬우므로, 두 훅이 공유하는 여기서 한 번만 봅니다.
            // (예전에는 MainMod의 'skin test' 폴더 생성만 이 설정에 묶여 있어서, 설정을 꺼도
            //  스킨 주입은 그대로 돌았습니다.)
            if (!ModConfig.EnableSpineSkin) return;
            // config.txt [8] '캐릭터 커스텀 스킨=false'면 모든 캐릭터를 원래 모습으로 둡니다.
            // 배틀 중에는 config.txt를 다시 읽지 않으므로 판 도중에 바뀌지 않습니다(LoadConfigIfNeeded).
            // 이 함수는 노트가 생길 때마다(SpineActionController.Init) 불리므로, 이름(IL2CPP 문자열 마샬링)을 읽기 전에 봅니다.
            if (!InputOverlay.enableCharacterSkin) return;
            if (instance is null) return;
            if (NonCharacterControllers.Contains(instance.Pointer)) return;

            try
            {
                TryInjectCore(instance);
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("Inject.Character", $"[Inject] 캐릭터 스킨 주입 예외: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TryInjectCore(SpineActionController instance)
        {
            if (instance == null) return;
            var go = instance.gameObject;
            if (go == null) return;
            string objName = go.name;
            if (objName == null || !TargetToBaseName.TryGetValue(objName, out var baseName))
            {
                NonCharacterControllers.Add(instance.Pointer);
                return;
            }

            var ska = instance.skeletonAnimation;
            if (ska == null)
            {
                ModLogger.Verbose("[Inject] skeletonAnimation이 null이라 주입 스킵");
                return;
            }

            // 원본 아틀라스 머티리얼과 SkeletonAnimation.CustomMaterialOverride(*_touhou_black 등)를 반영해
            // 실효 머티리얼을 복사하고 텍스처만 바꿉니다. 분신(_ghost)은 전용 셰이더로 반투명 하늘색(또는 동방 블랙)으로
            // 그려지며, OnControllerStart·ReplaceBadApple에서 다시 불릴 때도 동일 변형 캐시 키를 유지합니다.
            string role = SkinFolderRules.CharacterRole(objName);
            var current = ska.skeletonDataAsset;
            if (current != null && !CustomSkinInjector.IsCachedAsset(current))
            {
                var origPrimary = CustomSkinInjector.PrimaryMaterialOf(current);
                if (origPrimary != null) CustomSkinInjector.RememberOriginalPrimary(baseName, role, origPrimary);
            }

            var rememberedPrimary = CustomSkinInjector.GetRememberedOriginalPrimary(baseName, role);
            Material source = CustomSkinInjector.ResolveEffectiveMaterial(ska, current, rememberedPrimary, out string materialVariant);

            var customAsset = CustomSkinInjector.GetOrBuild(baseName, role, source, materialVariant);
            if (customAsset == null)
            {
                return;
            }

            // Init 직후 OnControllerStart에서 동일 인스턴스에 이미 주입된 에셋이 다시 들어오면
            // 메쉬·애니메이션 상태를 불필요하게 재초기화하지 않고 건너뜁니다.
            if (current != null && current.Pointer == customAsset.Pointer) return;

            ska.skeletonDataAsset = customAsset;
            ska.Initialize(true);
            string roleTag = string.IsNullOrEmpty(materialVariant) ? role : role + "/" + materialVariant;
            string logKey = $"{objName}|{baseName}|{roleTag}";
            if (LoggedInjections.Add(logKey))
            {
                ModLogger.Msg($"[Inject] {objName}에 {baseName} 스킨 주입 완료 ({roleTag}, {CustomSkinInjector.DescribeMaterial(CustomSkinInjector.PrimaryMaterialOf(customAsset))})");
            }
            else
            {
                ModLogger.Verbose($"[Inject] {objName}에 {baseName} 스킨 주입 완료 ({roleTag}, {CustomSkinInjector.DescribeMaterial(CustomSkinInjector.PrimaryMaterialOf(customAsset))})");
            }
        }
    }

    // 오브젝트가 처음 생성될 때(Init).
    [HarmonyPatch(typeof(SpineActionController), nameof(SpineActionController.Init), typeof(int), typeof(int))]
    internal static class SpineActionController_Init_SkinInject_Patch
    {
        // 수면 린 zzz 색(SleepyZzzTint)도 여기에 얹으므로 오토플레이 기능이 켜져 있어도 설치합니다. 스킨 주입은 TryInject 안에서 EnableSpineSkin을 따로 봅니다.
        static bool Prepare() => ModConfig.EnableSpineSkin || SpineActionContract.IsDumpEnabled || ModConfig.EnableAutoPlay;

        static void Postfix(SpineActionController __instance, int idx, int curScene)
        {
            try
            {
                InjectHelper.TryInject(__instance);

                // 커스텀 곡의 노트 스킨(skin test/note/{스켈레톤}/). 같은 메서드에 패치 클래스를 따로 붙이지 않고 여기에 얹습니다.
                // OnControllerStart 쪽에는 넣지 않습니다(재생 중 Initialize가 상태를 지움). NoteSkinInjector 주석 참고.
                NoteSkinInjector.TryInject(__instance);

                // 액션 계약서 프로브(읽기 전용). 주입 직후라 커스텀 스켈레톤의 애니메이션 목록이 잡힙니다.
                // 아래 OnControllerStart 쪽에도 같은 호출이 있지만, 이름 단위로 1회만 덤프하므로 중복되지 않습니다.
                SpineActionContract.DumpSupply(__instance);

                // 수면 린 강제 오토를 해제한 판이면 캐릭터 zzz를 빨간색으로(표시가 꺼진 판은 즉시 반환).
                SleepyZzzTint.OnSpineController(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("SpineActionController.Init", $"[SpineActionController.Init] Postfix 예외: {ex.Message}");
            }
        }
    }

    // 스테이지 (재)시작마다 불릴 것으로 추정되는 지점. 재시도/재진입 시에도 주입되도록 커버.
    [HarmonyPatch(typeof(SpineActionController), nameof(SpineActionController.OnControllerStart), new Type[0])]
    internal static class SpineActionController_OnControllerStart_SkinInject_Patch
    {
        // 수면 린 zzz 색(SleepyZzzTint)도 여기에 얹으므로 오토플레이 기능이 켜져 있어도 설치합니다. 스킨 주입은 TryInject 안에서 EnableSpineSkin을 따로 봅니다.
        static bool Prepare() => ModConfig.EnableSpineSkin || SpineActionContract.IsDumpEnabled || ModConfig.EnableAutoPlay;
        static void Postfix(SpineActionController __instance)
        {
            try
            {
                InjectHelper.TryInject(__instance);

                // 액션 계약서 프로브(읽기 전용). 같은 메서드에 별도 패치 클래스를 붙이면 그쪽 Postfix가
                // 실행되지 않아서, 이미 도는 이 지점에 얹었습니다. 자세한 내용은 SpineActionContract 주석 참고.
                // 주입 이후에 호출해야 커스텀 스켈레톤의 애니메이션 목록이 잡힙니다.
                SpineActionContract.DumpSupply(__instance);

                SleepyZzzTint.OnSpineController(__instance);
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("SpineActionController.OnControllerStart", $"[SpineActionController.OnControllerStart] Postfix 예외: {ex.Message}");
            }
        }
    }

    // TouhouLogic.ReplaceBadApple이 Init 이후에 불려 CustomMaterialOverride가 뒤늦게 채워지는 경로도 커버합니다.
    [HarmonyPatch(typeof(TouhouLogic), nameof(TouhouLogic.ReplaceBadApple), new Type[] { typeof(GameObject) })]
    internal static class TouhouLogic_ReplaceBadApple_SkinInject_Patch
    {
        static bool Prepare() => ModConfig.EnableSpineSkin;

        static void Postfix(GameObject go)
        {
            try
            {
                if (!ModConfig.EnableSpineSkin || !InputOverlay.enableCharacterSkin) return;
                ApplyCore(go);
            }
            catch (Exception ex)
            {
                ModLogger.WarningOnce("TouhouLogic.ReplaceBadApple", $"[TouhouLogic.ReplaceBadApple] Postfix 예외: {ex.Message}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ApplyCore(GameObject go)
        {
            if (go == null) return;
            var sacs = go.GetComponentsInChildren<SpineActionController>(true);
            if (sacs == null || sacs.Length == 0) return;

            for (int i = 0; i < sacs.Length; i++)
            {
                var sac = sacs[i];
                if (sac != null)
                {
                    InjectHelper.TryInject(sac);
                }
            }
        }
    }
}
