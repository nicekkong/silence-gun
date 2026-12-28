using UnityEditor;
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
            PlayerSettings.bundleVersion = "0.1.5";

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.silencegunstudio.silencegun");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.bundleVersionCode = 6;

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
            AssetDatabase.SaveAssets();
            Debug.Log("[SILENCE GUN] Android 1st-target settings (v0.1.5 / code 6 / IL2CPP / ARM64 / Vulkan+GLES3 / CpuSkinning / ASTC / Min API 26 / Landscape / Clean Mobile URP) applied.");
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
