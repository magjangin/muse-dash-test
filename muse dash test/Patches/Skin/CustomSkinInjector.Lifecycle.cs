using System;
using System.Collections.Generic;
using Il2CppSpine.Unity;
using UnityEngine;

namespace muse_dash_test
{
    public static partial class CustomSkinInjector
    {
        /// <summary>
        /// 런타임에 생성한 커스텀 <see cref="SkeletonDataAsset"/>과 하위 <c>DontUnloadUnusedAsset</c> 리소스
        /// (<see cref="Material"/>, <see cref="Texture2D"/>, <see cref="SpineAtlasAsset"/>, <see cref="TextAsset"/>)를
        /// 누수 없이 함께 파괴합니다.
        /// </summary>
        public static void DestroyRuntimeAsset(SkeletonDataAsset asset)
        {
            if (asset == null) return;
            try
            {
                var destroyed = new HashSet<IntPtr>();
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
                        else if (destroyed.Add(atlasBase.Pointer))
                        {
                            UnityEngine.Object.Destroy(atlasBase);
                        }
                    }
                }

                var skelJson = asset.skeletonJSON;
                if (skelJson != null && destroyed.Add(skelJson.Pointer))
                {
                    UnityEngine.Object.Destroy(skelJson);
                }

                if (destroyed.Add(asset.Pointer))
                {
                    UnityEngine.Object.Destroy(asset);
                }
            }
            catch (Exception ex)
            {
                ModLogger.Warning($"[CustomSkinInjector] 런타임 에셋 해제 중 예외: {ex.Message}");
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
                    var tex = mat.mainTexture;
                    if (tex != null && destroyed.Add(tex.Pointer))
                    {
                        UnityEngine.Object.Destroy(tex);
                    }
                    if (destroyed.Add(mat.Pointer))
                    {
                        UnityEngine.Object.Destroy(mat);
                    }
                }
            }

            var atlasFile = spineAtlas.atlasFile;
            if (atlasFile != null && destroyed.Add(atlasFile.Pointer))
            {
                UnityEngine.Object.Destroy(atlasFile);
            }

            if (destroyed.Add(spineAtlas.Pointer))
            {
                UnityEngine.Object.Destroy(spineAtlas);
            }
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
                if (texture != null && destroyed.Add(texture.Pointer)) UnityEngine.Object.Destroy(texture);
                if (atlasTextAsset != null && destroyed.Add(atlasTextAsset.Pointer)) UnityEngine.Object.Destroy(atlasTextAsset);
                if (skeletonTextAsset != null && destroyed.Add(skeletonTextAsset.Pointer)) UnityEngine.Object.Destroy(skeletonTextAsset);
                if (skeletonDataAsset != null && destroyed.Add(skeletonDataAsset.Pointer)) UnityEngine.Object.Destroy(skeletonDataAsset);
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
                    DestroyRuntimeAsset(kvp.Value);
                }
                Cache.Clear();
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
