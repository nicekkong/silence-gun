using UnityEditor;
using UnityEngine;

namespace SilenceGun.Editor
{
    public static class ThirdPartyAssetUtility
    {
        private const string ThirdPartyRoot = "Assets/ThirdParty";

        [MenuItem("SILENCE GUN/4. Upgrade ThirdParty Materials to URP (Android ASTC)")]
        public static void UpgradeThirdPartyToUrp()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Shader urpParticle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            int matCount = 0;

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { ThirdPartyRoot });
            for (int i = 0; i < matGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;

                string sName = mat.shader.name;
                // Never overwrite glTFast Shader Graphs (preserves Poly Haven & glTF PBR graphs)
                if (sName.Contains("glTF") || sName.Contains("Shader Graphs")) continue;

                if (sName == "Standard" && urpLit != null)
                {
                    Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    Color col = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                    Texture bump = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
                    mat.shader = urpLit;
                    if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);
                    mat.SetColor("_BaseColor", col);
                    if (bump != null) { mat.SetTexture("_BumpMap", bump); mat.EnableKeyword("_NORMALMAP"); }
                    EditorUtility.SetDirty(mat);
                    matCount++;
                }
                else if (sName.Contains("Particles/") && !sName.Contains("Universal") && urpParticle != null)
                {
                    Texture mainTex = mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null;
                    mat.shader = urpParticle;
                    if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);
                    EditorUtility.SetDirty(mat);
                    matCount++;
                }
            }

            int texCount = 0;
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ThirdPartyRoot });
            for (int i = 0; i < texGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(texGuids[i]);
                string lower = path.ToLowerInvariant();
                // Preserve HDR precision for equirectangular skybox HDRIs
                if (lower.EndsWith(".hdr") || lower.EndsWith(".exr")) continue;
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                var android = imp.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = Mathf.Min(imp.maxTextureSize, 1024);
                android.format = TextureImporterFormat.ASTC_6x6;
                imp.SetPlatformTextureSettings(android);
                imp.SaveAndReimport();
                texCount++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[SILENCE GUN] ThirdParty URP/ASTC 업그레이드 완료 — 머티리얼 {matCount}개, 텍스처 {texCount}개");
        }

        [MenuItem("SILENCE GUN/5. Auto-Configure ThirdParty Humanoid FBXs")]
        public static void ConfigureThirdPartyHumanoidFbxs()
        {
            int count = 0;
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { ThirdPartyRoot });
            for (int i = 0; i < modelGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(modelGuids[i]);
                if (!path.ToLowerInvariant().EndsWith(".fbx")) continue;
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null || imp.animationType == ModelImporterAnimationType.Human) continue;
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.SaveAndReimport();
                count++;
            }
            Debug.Log($"[SILENCE GUN] ThirdParty Humanoid Rig 자동 변환 완료 — {count}개 FBX");
        }
    }
}
