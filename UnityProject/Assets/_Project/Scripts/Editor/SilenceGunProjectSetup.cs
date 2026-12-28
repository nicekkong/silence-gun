using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SilenceGun.Editor
{
    public static class SilenceGunProjectSetup
    {
        public const int LayerCover = 8;
        public const int LayerEnemyHitbox = 9;
        public const int LayerStealthZone = 10;
        public const int LayerSabotageTarget = 11;
        public const int LayerPlayer = 12;

        [MenuItem("SILENCE GUN/1. Apply Android Project Settings")]
        public static void ApplyAndroidProjectSettings()
        {
            PlayerSettings.companyName = "SilenceGunStudio";
            PlayerSettings.productName = "SILENCE GUN";
            PlayerSettings.bundleVersion = "0.1.8";

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.silencegunstudio.silencegun");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode = 9;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });
            PlayerSettings.gpuSkinning = false;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            EnsureLayers();
            EnsureUrpMobileQualityFeatures();
            OptimizeAndroidAssetsForMemory();
            ConfigureAndroidAppIcons();
            AssetDatabase.SaveAssets();
            Debug.Log("[SILENCE GUN] Android 1st-target settings (v0.1.7 / code 8 / IL2CPP / ARM64 / Vulkan+GLES3 / CpuSkinning / ASTC / Min API 26 / Landscape / Custom Icon / Clean Mobile URP) applied.");
        }

        public static void ConfigureAndroidAppIcons()
        {
            const string srcPath = "Assets/_Project/Art/UI/AppIcon_SilenceGun.png";
            const string bgPath = "Assets/_Project/Art/UI/AppIcon_SilenceGun_AdaptiveBG.png";
            const string fgPath = "Assets/_Project/Art/UI/AppIcon_SilenceGun_AdaptiveFG.png";

            if (!File.Exists(srcPath))
            {
                Debug.LogWarning($"[SILENCE GUN] App icon source not found at {srcPath}");
                return;
            }

            AssetDatabase.ImportAsset(srcPath);
            ConfigureUncompressedIconImporter(srcPath, readable: true, alphaTransparent: false);
            Texture2D srcTex = AssetDatabase.LoadAssetAtPath<Texture2D>(srcPath);
            if (srcTex == null) return;

            // Generate Android Adaptive Icon background & safe-zone foreground layers when missing or outdated
            bool needGen = !File.Exists(bgPath) || !File.Exists(fgPath) ||
                           File.GetLastWriteTimeUtc(srcPath) > File.GetLastWriteTimeUtc(fgPath);
            if (needGen)
            {
                const int size = 1024;
                var bgTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var fgTex = new Texture2D(size, size, TextureFormat.RGBA32, false);

                // Sample rich dark olive camouflage corners for seamless full-bleed background
                Color c0 = srcTex.GetPixel(24, 24);
                Color c1 = srcTex.GetPixel(size - 25, 24);
                Color c2 = srcTex.GetPixel(24, size - 25);
                Color c3 = srcTex.GetPixel(size - 25, size - 25);
                Color avgBg = (c0 + c1 + c2 + c3) * 0.25f;
                avgBg.a = 1f;

                var bgPixels = new Color32[size * size];
                var fgPixels = new Color32[size * size];
                Color32 clear = new Color32(0, 0, 0, 0);

                // Scale scope bezel to 0.72 so 100% of brass rim sits inside Android Adaptive 66% safe zone
                const float fgScale = 0.72f;
                const float invScale = 1f / fgScale;

                for (int y = 0; y < size; y++)
                {
                    float v = (y + 0.5f) / size;
                    float dy = v - 0.5f;
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size;
                        float dx = u - 0.5f;
                        int idx = y * size + x;

                        // Seamless soft olive camo background gradient matching outer icon corners
                        float radial = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) * 1.35f);
                        Color corner = Color.Lerp(Color.Lerp(c0, c1, u), Color.Lerp(c2, c3, u), v);
                        Color bCol = Color.Lerp(avgBg * 1.15f, corner * 0.90f, radial);
                        bCol.a = 1f;
                        bgPixels[idx] = bCol;

                        // Centered scaled foreground with soft circular mask outside brass scope rim
                        float su = dx * invScale + 0.5f;
                        float sv = dy * invScale + 0.5f;
                        if (su < 0f || su > 1f || sv < 0f || sv > 1f)
                        {
                            fgPixels[idx] = clear;
                            continue;
                        }
                        float sr = Mathf.Sqrt((su - 0.5f) * (su - 0.5f) + (sv - 0.5f) * (sv - 0.5f));
                        if (sr >= 0.475f)
                        {
                            fgPixels[idx] = clear;
                            continue;
                        }
                        float alpha = sr <= 0.445f ? 1f : 1f - Mathf.SmoothStep(0.445f, 0.475f, sr);
                        Color fCol = srcTex.GetPixelBilinear(su, sv);
                        fCol.a = alpha;
                        fgPixels[idx] = fCol;
                    }
                }

                bgTex.SetPixels32(bgPixels);
                bgTex.Apply();
                File.WriteAllBytes(bgPath, bgTex.EncodeToPNG());
                Object.DestroyImmediate(bgTex);

                fgTex.SetPixels32(fgPixels);
                fgTex.Apply();
                File.WriteAllBytes(fgPath, fgTex.EncodeToPNG());
                Object.DestroyImmediate(fgTex);
            }

            AssetDatabase.ImportAsset(bgPath);
            AssetDatabase.ImportAsset(fgPath);
            ConfigureUncompressedIconImporter(bgPath, readable: false, alphaTransparent: false);
            ConfigureUncompressedIconImporter(fgPath, readable: false, alphaTransparent: true);

            Texture2D legacyIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(srcPath);
            Texture2D bgIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(bgPath);
            Texture2D fgIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(fgPath);

            // Default fallback icon
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacyIcon }, IconKind.Any);

            // Android Adaptive Icons ([0] = background, [1] = foreground; Unity 6.7 replaces Round/Legacy with Adaptive)
            PlatformIcon[] adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            if (adaptiveIcons != null && adaptiveIcons.Length > 0 && bgIcon != null && fgIcon != null)
            {
                for (int i = 0; i < adaptiveIcons.Length; i++)
                {
                    if (adaptiveIcons[i].maxLayerCount == 3)
                        adaptiveIcons[i].SetTextures(bgIcon, fgIcon, null);
                    else
                        adaptiveIcons[i].SetTextures(bgIcon, fgIcon);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptiveIcons);
            }

            Debug.Log("[SILENCE GUN] Custom WW2 sniper app icons configured (Default + Android Adaptive BG/FG).");
        }

        private static void ConfigureUncompressedIconImporter(string assetPath, bool readable, bool alphaTransparent)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return;
            bool changed = false;
            if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; changed = true; }
            if (imp.isReadable != readable) { imp.isReadable = readable; changed = true; }
            if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
            if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; changed = true; }
            if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; changed = true; }
            if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
            if (alphaTransparent && !imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
            if (changed) imp.SaveAndReimport();
        }

        public static void EnsureUrpMobileQualityFeatures()
        {
            const string rendererPath = "Assets/Settings/Mobile_Renderer.asset";
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (rendererData == null)
            {
                Debug.LogWarning($"[SILENCE GUN] Mobile_Renderer not found at {rendererPath}");
                return;
            }

            bool dirty = false;

            // Remove SSAO_Mobile (DepthNormals) and Decal_Mobile (DBuffer 3-MRT) to avoid Android GPU/driver crashes on startup
            var so = new SerializedObject(rendererData);
            var list = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            if (list != null && list.arraySize > 0)
            {
                list.ClearArray();
                dirty = true;
            }
            if (map != null && map.arraySize > 0)
            {
                map.ClearArray();
                dirty = true;
            }
            if (dirty)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(rendererPath);
            for (int i = 0; i < subAssets.Length; i++)
            {
                Object sub = subAssets[i];
                if (sub is ScreenSpaceAmbientOcclusion || sub is DecalRendererFeature)
                {
                    Object.DestroyImmediate(sub, true);
                    dirty = true;
                }
            }

            if (dirty)
            {
                rendererData.SetDirty();
                EditorUtility.SetDirty(rendererData);
                Debug.Log("[SILENCE GUN] Mobile URP Renderer hardened: removed SSAO_Mobile and Decal_Mobile features.");
            }

            // Disable AdaptivePerformance on Mobile_RPAsset for maximum Android compatibility
            const string rpPath = "Assets/Settings/Mobile_RPAsset.asset";
            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(rpPath);
            if (rpAsset != null)
            {
                var rpSo = new SerializedObject(rpAsset);
                var adaptProp = rpSo.FindProperty("m_UseAdaptivePerformance");
                if (adaptProp != null && adaptProp.boolValue)
                {
                    adaptProp.boolValue = false;
                    rpSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(rpAsset);
                    dirty = true;
                    Debug.Log("[SILENCE GUN] Mobile_RPAsset updated: m_UseAdaptivePerformance = false.");
                }
            }

            if (dirty)
            {
                AssetDatabase.SaveAssets();
            }
        }

        public static void OptimizeAndroidAssetsForMemory()
        {
            int reimportedCount = 0;

            // 1. Cap skybox HDRI to 1024px ASTC_6x6 on Android (was 2048px RGBAHalf ~16 MB uncompressed float)
            const string hdriPath = "Assets/ThirdParty/PolyHaven_CC0/HDRI/kloofendal_48d_partly_cloudy_puresky_2k.hdr";
            if (ApplyAndroidTextureOverride(hdriPath, 1024, TextureImporterFormat.ASTC_6x6, TextureImporterCompression.Compressed))
            {
                reimportedCount++;
            }

            // 2. Enable Medium mesh compression and disable blendshapes on heavy character FBXs
            string[] heroFbxs =
            {
                "Assets/ThirdParty/OptionA_FreeAAA/Characters/Allied/Allied_US_Ranger_Rigged.fbx",
                "Assets/ThirdParty/OptionA_FreeAAA/Characters/German/German_Panzergrenadier.fbx"
            };
            for (int i = 0; i < heroFbxs.Length; i++)
            {
                var modelImp = AssetImporter.GetAtPath(heroFbxs[i]) as ModelImporter;
                if (modelImp == null) continue;
                bool changed = false;
                if (modelImp.meshCompression != ModelImporterMeshCompression.Medium)
                {
                    modelImp.meshCompression = ModelImporterMeshCompression.Medium;
                    changed = true;
                }
                if (modelImp.importBlendShapes)
                {
                    modelImp.importBlendShapes = false;
                    changed = true;
                }
                if (changed)
                {
                    modelImp.SaveAndReimport();
                    reimportedCount++;
                }
            }

            // 3. Cap PolyHaven model/texture Android max size to 512px ASTC_6x6
            string[] polyFolders =
            {
                "Assets/ThirdParty/PolyHaven_CC0/Models",
                "Assets/ThirdParty/PolyHaven_CC0/Textures"
            };
            string[] polyTexGuids = AssetDatabase.FindAssets("t:Texture2D", polyFolders);
            for (int i = 0; i < polyTexGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(polyTexGuids[i]);
                if (ApplyAndroidTextureOverride(path, 512, TextureImporterFormat.ASTC_6x6, TextureImporterCompression.Compressed))
                {
                    reimportedCount++;
                }
            }

            // 4. Cap character auxiliary Occlusion / MetallicSmoothness maps to 512px ASTC_6x6 (keep BaseColor/Normal at 1024)
            string[] charTexGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/ThirdParty/OptionA_FreeAAA/Characters" });
            for (int i = 0; i < charTexGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(charTexGuids[i]);
                if (path.Contains("Occlusion") || path.Contains("MetallicSmoothness"))
                {
                    if (ApplyAndroidTextureOverride(path, 512, TextureImporterFormat.ASTC_6x6, TextureImporterCompression.Compressed))
                    {
                        reimportedCount++;
                    }
                }
            }

            Debug.Log($"[SILENCE GUN] OptimizeAndroidAssetsForMemory complete (reimported {reimportedCount} assets).");
        }

        private static bool ApplyAndroidTextureOverride(string assetPath, int maxSize, TextureImporterFormat format, TextureImporterCompression compression)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null) return false;

            TextureImporterPlatformSettings settings = imp.GetPlatformTextureSettings("Android");
            bool changed =
                !settings.overridden ||
                settings.maxTextureSize != maxSize ||
                settings.format != format ||
                settings.textureCompression != compression;

            if (!changed) return false;

            settings.name = "Android";
            settings.overridden = true;
            settings.maxTextureSize = maxSize;
            settings.format = format;
            settings.textureCompression = compression;
            imp.SetPlatformTextureSettings(settings);
            imp.SaveAndReimport();
            return true;
        }

        public static void EnsureLayers()
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            SetLayerName(layers, LayerCover, "Cover");
            SetLayerName(layers, LayerEnemyHitbox, "EnemyHitbox");
            SetLayerName(layers, LayerStealthZone, "StealthZone");
            SetLayerName(layers, LayerSabotageTarget, "SabotageTarget");
            SetLayerName(layers, LayerPlayer, "Player");

            tagManager.ApplyModifiedProperties();
        }

        private static void SetLayerName(SerializedProperty layersProp, int index, string name)
        {
            if (index >= layersProp.arraySize) return;
            SerializedProperty sp = layersProp.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(sp.stringValue) || sp.stringValue != name)
            {
                sp.stringValue = name;
            }
        }
    }
}
