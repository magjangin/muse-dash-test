using System;
using System.Collections.Generic;
using Il2CppSpine.Unity;
using UnityEngine;

namespace muse_dash_test
{
    public static partial class CustomSkinInjector
    {
        private sealed class OwnedAssetResources
        {
            public Texture2D Texture;
            public TextAsset AtlasText;
            public SpineAtlasAsset AtlasAsset;
            public Material[] Materials;
            public TextAsset SkeletonText;
        }

        // Hidden/InternalErrorShader로 손상된 머티리얼은 mat.mainTexture가 null을 반환하므로,
        // BuildAsset 시점에 생성한 모든 DontUnloadUnusedAsset 리소스 참조를 별도로 보관해 누수 없이 파괴합니다.
        private static readonly Dictionary<IntPtr, OwnedAssetResources> OwnedResources = new Dictionary<IntPtr, OwnedAssetResources>();

        private static void RegisterOwnedResources(
            SkeletonDataAsset skeletonDataAsset,
            Texture2D texture,
            TextAsset atlasTextAsset,
            SpineAtlasAsset atlasAsset,
            TextAsset skeletonTextAsset)
        {
            if (skeletonDataAsset == null) return;

            Material[] materialsCopy = null;
            var atlasMats = atlasAsset != null ? atlasAsset.materials : null;
            if (atlasMats != null && atlasMats.Length > 0)
            {
                materialsCopy = new Material[atlasMats.Length];
                for (int i = 0; i < atlasMats.Length; i++)
                {
                    materialsCopy[i] = atlasMats[i];
                }
            }

            OwnedResources[skeletonDataAsset.Pointer] = new OwnedAssetResources
            {
                Texture = texture,
                AtlasText = atlasTextAsset,
                AtlasAsset = atlasAsset,
                Materials = materialsCopy,
                SkeletonText = skeletonTextAsset
            };
        }

        /// <summary>
        /// 런타임에 생성한 커스텀 <see cref="SkeletonDataAsset"/>과 하위 <c>DontUnloadUnusedAsset</c> 리소스
        /// (<see cref="Material"/>, <see cref="Texture2D"/>, <see cref="SpineAtlasAsset"/>, <see cref="TextAsset"/>)를
        /// 누수 없이 함께 파괴합니다.
        /// </summary>
        public static void DestroyRuntimeAsset(SkeletonDataAsset asset)
        {
            if (asset is null) return;
            try
            {
                IntPtr ptr = asset.Pointer;
                CachedAssetPointers.Remove(ptr);
                var destroyed = new HashSet<IntPtr>();

                if (OwnedResources.TryGetValue(ptr, out var owned))
                {
                    OwnedResources.Remove(ptr);
                    DestroyIfAlive(owned.Texture, destroyed);
                    if (owned.Materials != null)
                    {
                        for (int i = 0; i < owned.Materials.Length; i++)
                        {
                            DestroyIfAlive(owned.Materials[i], destroyed);
                        }
                    }
                    if (owned.AtlasAsset != null)
                    {
                        DestroyAtlasResources(owned.AtlasAsset, destroyed);
                    }
                    DestroyIfAlive(owned.AtlasText, destroyed);
                    DestroyIfAlive(owned.SkeletonText, destroyed);
                }

                if (asset != null)
                {
                    var atlases = asset.atlasAssets;
                    if (atlases != null)
                    {
                        for (int i = 0; i < atlases.Length; i++)
                        {
                            var atlasBase = atlases[i];
                            if (atlasBase == null) continue;
                            var spineAtlas = atlasBase.TryCast<SpineAtlasAsset>();
                            if (spineAtlas != null)
                            {
                                DestroyAtlasResources(spineAtlas, destroyed);
                            }
                            else
                            {
                                DestroyIfAlive(atlasBase, destroyed);
                            }
                        }
                    }

                    DestroyIfAlive(asset.skeletonJSON, destroyed);
                    DestroyIfAlive(asset, destroyed);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[CustomSkinInjector] 런타임 에셋 해제 중 예외: {ex.Message}");
            }
        }

        private static void DestroyIfAlive(UnityEngine.Object obj, HashSet<IntPtr> destroyed)
        {
            if (obj == null) return;
            if (destroyed.Add(obj.Pointer))
            {
                UnityEngine.Object.Destroy(obj);
            }
        }

        private static void DestroyAtlasResources(SpineAtlasAsset spineAtlas, HashSet<IntPtr> destroyed)
        {
            if (spineAtlas == null) return;
            var materials = spineAtlas.materials;
            if (materials != null)
            {
                for (int i = 0; i < materials.Length; i++)
                {
                    var mat = materials[i];
                    if (mat == null) continue;
                    // Hidden/InternalErrorShader에서는 mat.mainTexture getter가 null+에러를 내므로 셰이더가 유효할 때만 조회합니다.
                    if (HasHealthyShader(mat))
                    {
                        DestroyIfAlive(mat.mainTexture, destroyed);
                    }
                    DestroyIfAlive(mat, destroyed);
                }
            }

            DestroyIfAlive(spineAtlas.atlasFile, destroyed);
            DestroyIfAlive(spineAtlas, destroyed);
        }

        private static void DestroyPartialResources(
            Texture2D texture,
            TextAsset atlasTextAsset,
            SpineAtlasAsset atlasAsset,
            TextAsset skeletonTextAsset,
            SkeletonDataAsset skeletonDataAsset)
        {
            try
            {
                var destroyed = new HashSet<IntPtr>();
                if (atlasAsset != null) DestroyAtlasResources(atlasAsset, destroyed);
                DestroyIfAlive(texture, destroyed);
                DestroyIfAlive(atlasTextAsset, destroyed);
                DestroyIfAlive(skeletonTextAsset, destroyed);
                DestroyIfAlive(skeletonDataAsset, destroyed);
            }
            catch (Exception ex)
            {
                ModLogger.Verbose($"[CustomSkinInjector] 부분 리소스 정리 예외: {ex.Message}");
            }
        }

        /// <summary>
        /// 캐시된 모든 Spine SkeletonDataAsset 및 관련 네이티브 리소스를 파괴하고 캐시를 초기화합니다.
        /// </summary>
        public static void ClearCache()
        {
            try
            {
                foreach (var kvp in Cache)
                {
                    // DestroyRuntimeAsset이 각 캐릭터 에셋의 OwnedResources 항목도 개별 제거합니다.
                    // NoteSkinInjector가 공유 등록한 노트 스킨 리소스 추적을 지우지 않도록 OwnedResources.Clear()는 호출하지 않습니다.
                    DestroyRuntimeAsset(kvp.Value);
                }
                Cache.Clear();
                CachedAssetPointers.Clear();
                SourceMaterials.Clear();
                OriginalPrimaryMaterials.Clear();
                MissingCheckedAt.Clear();
                LoggedMissingSets.Clear();
                ModLogger.Verbose("[CustomSkinInjector] Spine 스킨 캐시 및 네이티브 에셋을 전면 초기화했습니다.");
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[CustomSkinInjector] 스킨 캐시 초기화 중 예외: {ex.Message}");
            }
        }
    }
}
