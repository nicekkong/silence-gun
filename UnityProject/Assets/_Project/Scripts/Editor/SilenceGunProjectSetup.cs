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
            PlayerSettings.bundleVersion = "0.1.0";

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.silencegunstudio.silencegun");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            EnsureLayers();
            EnsureUrpMobileQualityFeatures();
            AssetDatabase.SaveAssets();
            Debug.Log("[SILENCE GUN] Android 1st-target settings (IL2CPP / ARM64 / Vulkan+GLES3 / ASTC / Min API 26 / Landscape / Mobile SSAO + Decal) applied.");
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

            // 1. Mobile-tuned Screen Space Ambient Occlusion (crisp contact shadows under feet/walls/sandbags)
            ScreenSpaceAmbientOcclusion ssao = FindFeature<ScreenSpaceAmbientOcclusion>(rendererData);
            if (ssao == null)
            {
                ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                ssao.name = "SSAO_Mobile";
                AssetDatabase.AddObjectToAsset(ssao, rendererData);
                AppendRendererFeature(rendererData, ssao);
                dirty = true;
            }

            var ssaoSo = new SerializedObject(ssao);
            var settings = ssaoSo.FindProperty("m_Settings");
            if (settings != null)
            {
                SetBool(settings, "Downsample", true);
                SetBool(settings, "AfterOpaque", false);
                SetEnum(settings, "Source", 1);          // DepthNormals
                SetEnum(settings, "NormalSamples", 0);   // Low (60 FPS mobile)
                SetFloat(settings, "Intensity", 0.52f);
                SetFloat(settings, "DirectLightingStrength", 0.22f);
                SetFloat(settings, "Radius", 0.38f);
                SetEnum(settings, "Samples", 0);         // Low (fast mobile)
                if (ssaoSo.ApplyModifiedPropertiesWithoutUndo()) dirty = true;
            }

            // 2. Decal Projector Renderer Feature (ready for bullet holes, scorch marks & moss weathering)
            DecalRendererFeature decal = FindFeature<DecalRendererFeature>(rendererData);
            if (decal == null)
            {
                decal = ScriptableObject.CreateInstance<DecalRendererFeature>();
                decal.name = "Decal_Mobile";
                AssetDatabase.AddObjectToAsset(decal, rendererData);
                AppendRendererFeature(rendererData, decal);
                dirty = true;
            }

            if (dirty)
            {
                rendererData.SetDirty();
                EditorUtility.SetDirty(rendererData);
                AssetDatabase.SaveAssets();
                Debug.Log("[SILENCE GUN] Mobile URP Renderer upgraded: SSAO_Mobile + Decal_Mobile enabled.");
            }
        }

        private static T FindFeature<T>(ScriptableRendererData data) where T : ScriptableRendererFeature
        {
            if (data.rendererFeatures == null) return null;
            for (int i = 0; i < data.rendererFeatures.Count; i++)
            {
                if (data.rendererFeatures[i] is T found) return found;
            }
            return null;
        }

        private static void AppendRendererFeature(ScriptableRendererData data, ScriptableRendererFeature feature)
        {
            var so = new SerializedObject(data);
            var list = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            if (list != null)
            {
                int idx = list.arraySize;
                list.InsertArrayElementAtIndex(idx);
                list.GetArrayElementAtIndex(idx).objectReferenceValue = feature;
            }
            if (map != null)
            {
                if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId))
                {
                    int mIdx = map.arraySize;
                    map.InsertArrayElementAtIndex(mIdx);
                    map.GetArrayElementAtIndex(mIdx).longValue = localId;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetBool(SerializedProperty parent, string name, bool val)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.boolValue = val;
        }

        private static void SetEnum(SerializedProperty parent, string name, int val)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.enumValueIndex = val;
        }

        private static void SetFloat(SerializedProperty parent, string name, float val)
        {
            var p = parent.FindPropertyRelative(name);
            if (p != null) p.floatValue = val;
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
