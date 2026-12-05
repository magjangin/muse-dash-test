using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.IO;
using Il2CppAssets.Scripts.PeroTools.Commons;

namespace muse_dash_test
{
    /// <summary>
    /// AlbumTagToggle의 수명 주기를 제어하여, 우리의 가상 태그가 표시될 때 
    /// 모드 어셈블리에 내장된 리소스 이미지(tag_icon.png)를 실시간 로드 및 주입하는 패치 클래스입니다.
    /// </summary>
    [HarmonyPatch(typeof(Il2Cpp.AlbumTagToggle), nameof(Il2Cpp.AlbumTagToggle.Init), new System.Type[0])]
    public class AlbumTagToggle_Init_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;
        private static Texture2D cachedCustomTexture;
        private static bool hasFailedLoading = false;

        public static Texture2D GetCustomTexture()
        {
            if (cachedCustomTexture != null)
            {
                return cachedCustomTexture;
            }

            if (hasFailedLoading)
            {
                return null;
            }

            Texture2D texture = null;
            try
            {
                string gameDir = MelonLoader.Utils.MelonEnvironment.GameRootDirectory;
                string pngPath = Path.Combine(gameDir, "hwa tag image", "tag_icon.png");

                // 1. hwa tag image/tag_icon.png 가 없으면 내장 리소스에서 추출
                //    (추출 경로는 EmbeddedResource 한 곳뿐입니다. 예전에는 이 블록과
                //     MainMod.EnsureTagIconExtracted에 같은 코드가 복사돼 있었고,
                //     양쪽 다 Stream.Read 반환값을 버려 잘린 PNG를 쓸 수 있었습니다.)
                EmbeddedResource.EnsureExtracted(EmbeddedResource.TagIconResourceName, pngPath);

                // 2. 물리 파일이 존재하면 로드 진행
                if (File.Exists(pngPath))
                {
                    byte[] fileData = AtomicFile.ReadAllBytesShared(pngPath);
                    texture = new Texture2D(2, 2);
                    
                    if (UnityEngine.ImageConversion.LoadImage(texture, fileData))
                    {
                        texture.name = "CustomTagIconTexture";
                        texture.hideFlags |= HideFlags.DontUnloadUnusedAsset; // 유니티 GC 방지
                        cachedCustomTexture = texture;
                        ModLogger.Verbose($"[APMod.TagIcon] 물리 파일 '{pngPath}' 로드 및 텍스처 디코딩 성공! 해상도: {texture.width}x{texture.height}");
                        return texture;
                    }
                    else
                    {
                        // 디코딩에 실패해도 Texture2D 객체 자체는 이미 만들어져 있으므로 즉시 해제합니다.
                        // 실패하면 cachedCustomTexture가 null로 남아 다음 호출에서 이 경로를 다시 타므로,
                        // 해제하지 않으면 GetCustomTexture()를 부를 때마다 텍스처가 하나씩 샙니다.
                        // (MusicButtonCellPatch의 cover.png 로딩과 같은 처리입니다.)
                        UnityEngine.Object.Destroy(texture);
                        texture = null;
                        hasFailedLoading = true;
                        ModLogger.Error($"[APMod.TagIcon] 물리 파일 '{pngPath}'를 Texture2D로 디코딩하는 데 실패했습니다.");
                    }
                }
                else
                {
                    hasFailedLoading = true;
                    ModLogger.Error($"[APMod.TagIcon] 로드할 파일 '{pngPath}'가 존재하지 않습니다.");
                }
            }
            catch (IOException ex)
            {
                if (cachedCustomTexture == null && texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
                ModLogger.Warning($"[APMod.TagIcon] 일시적 I/O 실패(재시도 허용): {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                if (cachedCustomTexture == null && texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
                ModLogger.Warning($"[APMod.TagIcon] 접근 거부(재시도 허용): {ex.Message}");
            }
            catch (Exception ex)
            {
                if (cachedCustomTexture == null && texture != null)
                {
                    UnityEngine.Object.Destroy(texture);
                }
                hasFailedLoading = true;
                ModLogger.Error($"[APMod.TagIcon] 물리 텍스처 로딩 및 생성 중 예외 발생: {ex}");
            }

            return null;
        }

        /// <summary>
        /// AlbumTagToggle이 초기화된 후 실행됩니다.
        /// </summary>
        public static void Postfix(Il2Cpp.AlbumTagToggle __instance)
        {
            try
            {
                if (__instance == null) return;
                // 1. 해당 탭이 우리의 가상 탭인지 타입 안전(Type-Safe)하게 검증
                var tagInfo = __instance.tagInfo;
                if (tagInfo == null || !string.Equals(tagInfo.tagUid, CustomTagRegistry.TagUidString, StringComparison.Ordinal))
                {
                    return;
                }

                ModLogger.Verbose("[APMod.TagIcon] 가상 태그 AlbumTagToggle 초기화 감지. 내장 텍스처 교체를 시작합니다.");

                // 2. tag_icon.png 텍스처 확보
                Texture2D customTexture = GetCustomTexture();
                if (customTexture == null)
                {
                    return;
                }

                // 3. UI 내부의 m_IconImg(RawImage) 속성에 직접 텍스처 오버라이딩 적용
                var iconImgComp = __instance.m_IconImg;
                if (iconImgComp != null)
                {
                    iconImgComp.texture = customTexture;
                    ModLogger.Verbose("[APMod.TagIcon] AlbumTagToggle m_IconImg(RawImage)의 텍스처를 커스텀 이미지로 오버라이드 완료!");
                }
                else
                {
                    ModLogger.Warning("[APMod.TagIcon] AlbumTagToggle 인스턴스에서 m_IconImg 컴포넌트를 찾지 못했습니다.");
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod.TagIcon] AlbumTagToggle Postfix 패치 처리 중 오류: {ex}");
            }
        }

    }

    /// <summary>
    /// 비동기적으로 아이콘 텍스처가 로드되어 지정될 때, 커스텀 텍스처로 대체해 주는 패치입니다.
    /// </summary>
    [HarmonyPatch(typeof(Il2Cpp.AlbumTagToggle), nameof(Il2Cpp.AlbumTagToggle.SetIconAsync), new Type[] { typeof(Texture2D) })]
    public class AlbumTagToggle_SetIconAsync_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;
        public static bool Prefix(Il2Cpp.AlbumTagToggle __instance, ref Texture2D tex)
        {
            try
            {
                if (__instance == null) return true;
                var tagInfo = __instance.tagInfo;
                if (tagInfo != null && string.Equals(tagInfo.tagUid, CustomTagRegistry.TagUidString, StringComparison.Ordinal))
                {
                    Texture2D customTexture = AlbumTagToggle_Init_Patch.GetCustomTexture();
                    if (customTexture != null)
                    {
                        tex = customTexture;
                        ModLogger.Verbose("[APMod.TagIcon] SetIconAsync 호출 감지 - 가상 태그의 아이콘 텍스처를 커스텀 이미지로 오버라이드합니다.");
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod.TagIcon] SetIconAsync 패치 처리 중 예외 발생: {ex}");
            }
            return true;
        }
    }

    /// <summary>
    /// 토글 상태 변경(선택/비선택) 시 아이콘 텍스처 및 연출이 덮어쓰이는 문제를 방지하기 위한 패치입니다.
    /// </summary>
    [HarmonyPatch(typeof(Il2Cpp.AlbumTagToggle), nameof(Il2Cpp.AlbumTagToggle.SetStateIcon), new Type[] { typeof(bool), typeof(bool) })]
    public class AlbumTagToggle_SetStateIcon_Patch
    {
        public static bool Prepare() => ModConfig.EnableCustomTag;
        public static void Postfix(Il2Cpp.AlbumTagToggle __instance, bool weekFree, bool newAlbum)
        {
            try
            {
                if (__instance == null) return;
                var tagInfo = __instance.tagInfo;
                if (tagInfo != null && string.Equals(tagInfo.tagUid, CustomTagRegistry.TagUidString, StringComparison.Ordinal))
                {
                    Texture2D customTexture = AlbumTagToggle_Init_Patch.GetCustomTexture();
                    if (customTexture != null && __instance.m_IconImg != null && __instance.m_IconImg.texture != customTexture)
                    {
                        __instance.m_IconImg.texture = customTexture;
                    }
                }
            }
            catch (Exception ex)
            {
                ModLogger.Error($"[APMod.TagIcon] SetStateIcon 패치 처리 중 예외 발생: {ex}");
            }
        }
    }

}
