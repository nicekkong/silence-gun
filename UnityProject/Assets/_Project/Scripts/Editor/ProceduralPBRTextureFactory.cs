using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SilenceGun.Editor
{
    public static class ProceduralPBRTextureFactory
    {
        public const string TexturesDir = "Assets/_Project/Art/Textures";
        public const string PhotoTexturesDir = "Assets/_Project/Art/Textures/Photo";
        public const string MaterialsDir = "Assets/_Project/Art/Materials";

        public static void GenerateAllMaterials()
        {
            EnsureDir(TexturesDir);
            EnsureDir(PhotoTexturesDir);
            EnsureDir(MaterialsDir);

            // Prefer photorealistic Photo_*.png textures when present (bright Sniper Elite sunlit Normandy albedos!)
            if (HasPhoto("Photo_NormandyGround.png"))
                BuildFromPhoto("Mat_Ground", "Photo_NormandyGround.png", "NormandyGround_Photo", 1.35f, 0.0f, 0.14f, new Vector2(18f, 22f), tint: new Color(1.18f, 1.24f, 1.10f));
            else
                BuildFallbackGround();

            if (HasPhoto("Photo_NormandyGround.png"))
                BuildFromPhoto("Mat_DirtRoad", "Photo_NormandyGround.png", "NormandyGround_Photo", 1.55f, 0.0f, 0.12f, new Vector2(2f, 26f), reuseDerived: true, tint: new Color(1.16f, 1.12f, 1.02f));

            if (HasPhoto("Photo_BunkerConcrete.png"))
            {
                BuildFromPhoto("Mat_BunkerWall", "Photo_BunkerConcrete.png", "BunkerConcrete_Photo", 1.25f, 0.0f, 0.16f, new Vector2(3f, 2f), tint: new Color(1.16f, 1.15f, 1.10f));
                BuildFromPhoto("Mat_CoverConcrete", "Photo_BunkerConcrete.png", "BunkerConcrete_Photo", 1.15f, 0.0f, 0.15f, new Vector2(2f, 1.5f), reuseDerived: true, tint: new Color(1.22f, 1.20f, 1.14f));
            }

            if (HasPhoto("Photo_SandbagBurlap.png"))
                BuildFromPhoto("Mat_Sandbag", "Photo_SandbagBurlap.png", "SandbagBurlap_Photo", 1.35f, 0.0f, 0.08f, new Vector2(2f, 2f), tint: new Color(1.20f, 1.16f, 1.06f));

            if (HasPhoto("Photo_WeatheredWood.png"))
                BuildFromPhoto("Mat_CargoWood", "Photo_WeatheredWood.png", "WeatheredWood_Photo", 1.20f, 0.0f, 0.18f, new Vector2(1.5f, 1.5f), tint: new Color(1.18f, 1.14f, 1.08f));

            if (HasPhoto("Photo_RustedSteel.png"))
            {
                BuildFromPhoto("Mat_CraneIron", "Photo_RustedSteel.png", "RustedSteel_Photo", 1.15f, 0.80f, 0.48f, new Vector2(2f, 2f));
                BuildFromPhoto("Mat_RifleMetal", "Photo_RustedSteel.png", "RustedSteel_Photo", 0.75f, 0.90f, 0.64f, Vector2.one, reuseDerived: true, tint: new Color(0.65f, 0.68f, 0.72f));
                BuildFromPhoto("Mat_HelmetSteel", "Photo_RustedSteel.png", "RustedSteel_Photo", 0.65f, 0.84f, 0.56f, Vector2.one, reuseDerived: true, tint: new Color(0.60f, 0.66f, 0.58f));
            }

            // WW2 Period Uniform & Gear PBR Materials (Allied Covert Sniper vs German Wehrmacht)
            if (!HasPhoto("Photo_WW2_AlliedCamo.png"))
            {
                GenerateAlliedDenisonCamoTexture($"{PhotoTexturesDir}/Photo_WW2_GermanFeldgrau.png", $"{PhotoTexturesDir}/Photo_WW2_AlliedCamo.png");
            }
            if (HasPhoto("Photo_WW2_AlliedCamo.png"))
            {
                BuildFromPhoto("Mat_WW2_AlliedSniper_Uniform", "Photo_WW2_AlliedCamo.png", "WW2_AlliedCamo", 0.90f, 0.0f, 0.14f, new Vector2(3f, 3f), tint: new Color(1.14f, 1.18f, 1.06f));
                BuildFromPhoto("Mat_WW2_AlliedSniper_Cape", "Photo_WW2_AlliedCamo.png", "WW2_AlliedCamo", 1.05f, 0.0f, 0.12f, new Vector2(2.4f, 2.4f), reuseDerived: true, tint: new Color(0.90f, 0.96f, 0.78f));
            }
            else
            {
                BuildSimpleLit("Mat_WW2_AlliedSniper_Uniform", new Color(0.36f, 0.42f, 0.25f), 0.14f, 0.0f);
                BuildSimpleLit("Mat_WW2_AlliedSniper_Cape", new Color(0.28f, 0.35f, 0.20f), 0.12f, 0.0f);
            }
            BuildSimpleLit("Mat_WW2_AlliedSniper_Helmet", new Color(0.32f, 0.40f, 0.25f), 0.18f, 0.15f);
            BuildSimpleLit("Mat_WW2_AlliedSniper_Face", new Color(0.34f, 0.35f, 0.28f), 0.14f, 0.0f);

            if (HasPhoto("Photo_WW2_GermanFeldgrau.png"))
            {
                BuildFromPhoto("Mat_WW2_GermanInfantry_Uniform", "Photo_WW2_GermanFeldgrau.png", "WW2_GermanFeldgrau", 0.90f, 0.0f, 0.13f, new Vector2(3f, 3f), tint: new Color(1.20f, 1.24f, 1.20f));
                BuildFromPhoto("Mat_WW2_GermanRadio_Uniform", "Photo_WW2_GermanFeldgrau.png", "WW2_GermanFeldgrau", 0.90f, 0.0f, 0.14f, new Vector2(3f, 3f), reuseDerived: true, tint: new Color(0.95f, 1.04f, 1.12f));
            }
            else
            {
                BuildSimpleLit("Mat_WW2_GermanInfantry_Uniform", new Color(0.46f, 0.50f, 0.45f), 0.13f, 0.0f);
                BuildSimpleLit("Mat_WW2_GermanRadio_Uniform", new Color(0.36f, 0.44f, 0.48f), 0.14f, 0.0f);
            }

            if (HasPhoto("Photo_WW2_OfficerCoat.png"))
                BuildFromPhoto("Mat_WW2_GermanOfficer_Uniform", "Photo_WW2_OfficerCoat.png", "WW2_OfficerCoat", 0.85f, 0.0f, 0.15f, new Vector2(3f, 3f), tint: new Color(1.22f, 1.22f, 1.26f));
            else
                BuildSimpleLit("Mat_WW2_GermanOfficer_Uniform", new Color(0.24f, 0.25f, 0.28f), 0.15f, 0.0f);

            BuildSimpleLit("Mat_WW2_German_Face", new Color(0.78f, 0.62f, 0.50f), 0.16f, 0.0f);
            BuildSimpleLit("Mat_WW2_Stahlhelm", new Color(0.36f, 0.40f, 0.38f), 0.22f, 0.22f);
            BuildSimpleLit("Mat_WW2_OfficerVisor", new Color(0.08f, 0.08f, 0.09f), 0.72f, 0.10f);
            BuildSimpleLit("Mat_WW2_OfficerRed", new Color(0.58f, 0.12f, 0.10f), 0.18f, 0.0f);

            // Grounded WW2 Hero Sniper Layered Materials (matte muted Normandy palette)
            if (HasPhoto("Photo_WW2_AlliedCamo.png"))
                BuildFromPhoto("Mat_SniperScrimCape", "Photo_WW2_AlliedCamo.png", "WW2_AlliedCamo", 1.1f, 0.0f, 0.10f, new Vector2(2.6f, 2.6f), reuseDerived: true, tint: new Color(0.76f, 0.84f, 0.68f));
            else
                BuildSimpleLit("Mat_SniperScrimCape", new Color(0.26f, 0.32f, 0.20f), 0.10f, 0.0f);
            BuildSimpleLit("Mat_SniperScarf", new Color(0.20f, 0.24f, 0.19f), 0.12f, 0.0f);
            BuildSimpleLit("Mat_SniperWebbing", new Color(0.22f, 0.16f, 0.11f), 0.20f, 0.0f);

            // WW2 German Tactical Vehicle PBR Materials
            if (HasPhoto("Photo_RustedSteel.png"))
            {
                BuildFromPhoto("Mat_VehicleDunkelgelb", "Photo_RustedSteel.png", "RustedSteel_Photo", 0.90f, 0.38f, 0.34f, new Vector2(2f, 2f), reuseDerived: true, tint: new Color(0.84f, 0.76f, 0.56f));
                BuildFromPhoto("Mat_VehiclePanzergrau", "Photo_RustedSteel.png", "RustedSteel_Photo", 0.85f, 0.52f, 0.38f, new Vector2(2f, 2f), reuseDerived: true, tint: new Color(0.46f, 0.50f, 0.54f));
            }
            else
            {
                BuildSimpleLit("Mat_VehicleDunkelgelb", new Color(0.64f, 0.58f, 0.42f), 0.34f, 0.38f);
                BuildSimpleLit("Mat_VehiclePanzergrau", new Color(0.32f, 0.35f, 0.38f), 0.38f, 0.52f);
            }
            BuildSimpleLit("Mat_VehicleTireRubber", new Color(0.11f, 0.11f, 0.12f), 0.16f, 0.05f);
            BuildSimpleLit("Mat_VehicleWeakpoint", new Color(0.68f, 0.18f, 0.13f), 0.38f, 0.35f);
            BuildSimpleLit("Mat_VehicleViewport", new Color(0.06f, 0.12f, 0.14f), 0.85f, 0.20f);
            BuildSimpleLit("Mat_VehicleScorched", new Color(0.10f, 0.10f, 0.10f), 0.12f, 0.25f);

            // Procedural fallback for remaining specialized surfaces
            BuildSimpleLit("Mat_HookYellow", new Color(0.94f, 0.72f, 0.18f), 0.55f, 0.48f);
            BuildSimpleLit("Mat_LeatherWebbing", new Color(0.24f, 0.15f, 0.09f), 0.28f, 0.0f);
            BuildSimpleLit("Mat_SkinTone", new Color(0.72f, 0.56f, 0.44f), 0.22f, 0.0f);
            BuildSimpleLit("Mat_DarkRecess", new Color(0.04f, 0.05f, 0.05f), 0.05f, 0.0f);
            BuildSimpleLit("Mat_ExtractBeacon", new Color(0.20f, 0.96f, 0.42f, 0.48f), 0.3f, 0.0f, transparent: true);
            BuildSimpleLit("Mat_EmissiveWarm", new Color(1.0f, 0.78f, 0.42f), 0.5f, 0.0f, emission: new Color(2.4f, 1.5f, 0.65f));

            EnsureProceduralIfMissing("Mat_PlayerOlive", "MilitaryFabric", new Color(0.24f, 0.31f, 0.21f), 0.15f, 0.0f);
            EnsureProceduralIfMissing("Mat_EnemyGrey", "MilitaryFabric", new Color(0.56f, 0.58f, 0.62f), 0.16f, 0.0f);
            EnsureProceduralIfMissing("Mat_RadioOperator", "MilitaryFabric", new Color(0.32f, 0.48f, 0.64f), 0.18f, 0.0f);
            EnsureProceduralIfMissing("Mat_OfficerCrimson", "MilitaryFabric", new Color(0.68f, 0.22f, 0.18f), 0.20f, 0.0f);
            EnsureProceduralIfMissing("Mat_FuelBarrelRed", "HazardBarrel", new Color(0.78f, 0.20f, 0.14f), 0.44f, 0.42f);
            EnsureProceduralIfMissing("Mat_FoliageStealth", "FoliageCanopy", new Color(0.16f, 0.28f, 0.13f), 0.18f, 0.0f);

            // Real 2K Panoramic Dawn HDRI Skybox (with Procedural fallback)
            BuildNormandySkyMaterial();

            // Mobile-optimized Normandy Conifer Tree Materials (Poly Haven CC0 bark + alpha-cutout boughs)
            BuildNormandyTreeMaterials();

            // Guarantee URP Particles/Unlit, Unlit, Lit, and RouteGuide shaders are included in Android APK via Resources assets
            BuildImpactParticleResourceMaterial();
            BuildFallbackResourceMaterial("Mat_UnlitFallback", "Universal Render Pipeline/Unlit", "Sprites/Default");
            BuildFallbackResourceMaterial("Mat_LitFallback", "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit");
            BuildRouteGuideResourceMaterial();

            AssetDatabase.SaveAssets();
        }

        public static void BuildRouteGuideResourceMaterial()
        {
            const string resDir = "Assets/_Project/Resources";
            EnsureDir(resDir);
            const string matPath = resDir + "/Mat_RouteGuide.mat";
            const string texPath = "Assets/_Project/Art/UI/UI_RouteChevron.png";

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) return;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.SetFloat("_Cull", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            Texture2D chevTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (chevTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", chevTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", chevTex);
            }
            EditorUtility.SetDirty(mat);
        }

        private static void BuildFallbackResourceMaterial(string assetName, string primaryShaderName, string fallbackShaderName)
        {
            const string resDir = "Assets/_Project/Resources";
            EnsureDir(resDir);
            string matPath = $"{resDir}/{assetName}.mat";

            Shader shader = Shader.Find(primaryShaderName);
            if (shader == null && !string.IsNullOrEmpty(fallbackShaderName))
            {
                shader = Shader.Find(fallbackShaderName);
            }
            if (shader == null) return;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(mat);
        }

        private static void BuildImpactParticleResourceMaterial()
        {
            const string resDir = "Assets/_Project/Resources";
            EnsureDir(resDir);
            const string matPath = resDir + "/Mat_ImpactParticle.mat";

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (particleShader == null) return;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(particleShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = particleShader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            EditorUtility.SetDirty(mat);
        }

        private static void BuildNormandyTreeMaterials()
        {
            const string treeTexDir = "Assets/ThirdParty/PolyHaven_CC0/Textures/Trees";
            BuildExternalBarkMat("Mat_Tree_FirBark", $"{treeTexDir}/fir_tree_01_trunk_a_diff_1k.jpg", $"{treeTexDir}/fir_tree_01_trunk_a_nor_gl_1k.jpg", new Vector2(1.5f, 4f));
            BuildExternalBarkMat("Mat_Tree_PineBark", $"{treeTexDir}/pine_tree_01_bark_diff_1k.jpg", $"{treeTexDir}/pine_tree_01_bark_nor_gl_1k.jpg", new Vector2(1.5f, 4f));

            BuildCutoutFoliageMat(
                "Mat_Tree_FirFoliage",
                $"{treeTexDir}/fir_tree_01_twig_diff_1k.jpg",
                $"{treeTexDir}/fir_tree_01_twig_nor_gl_1k.jpg",
                $"{TexturesDir}/Normandy_FirBough_Cutout.png",
                new Color(0.18f, 0.34f, 0.16f),
                new Color(0.32f, 0.48f, 0.22f),
                frondPairs: 7);

            BuildCutoutFoliageMat(
                "Mat_Tree_PineFoliage",
                $"{treeTexDir}/pine_tree_01_twig_diff_1k.jpg",
                $"{treeTexDir}/pine_tree_01_twig_nor_gl_1k.jpg",
                $"{TexturesDir}/Normandy_PineBough_Cutout.png",
                new Color(0.21f, 0.36f, 0.17f),
                new Color(0.36f, 0.50f, 0.23f),
                frondPairs: 5);
        }

        private static void BuildExternalBarkMat(string matName, string diffPath, string normPath, Vector2 tiling)
        {
            Texture2D diff = null;
            Texture2D norm = null;
            if (File.Exists(diffPath))
            {
                AssetDatabase.ImportAsset(diffPath);
                ConfigureTextureImporter(diffPath, isNormal: false, maxSize: 1024);
                diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            }
            if (File.Exists(normPath))
            {
                AssetDatabase.ImportAsset(normPath);
                ConfigureTextureImporter(normPath, isNormal: true, maxSize: 512);
                norm = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
            }

            string matPath = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = urpLit;
            mat.SetColor("_BaseColor", diff != null ? Color.white : new Color(0.26f, 0.20f, 0.14f));
            if (diff != null) { mat.SetTexture("_BaseMap", diff); mat.SetTextureScale("_BaseMap", tiling); }
            if (norm != null) { mat.SetTexture("_BumpMap", norm); mat.SetTextureScale("_BumpMap", tiling); mat.SetFloat("_BumpScale", 1.25f); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.12f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        private static void BuildCutoutFoliageMat(string matName, string twigDiffPath, string twigNormPath, string outCutoutPng, Color deepNeedle, Color tipNeedle, int frondPairs)
        {
            const int size = 512;
            Texture2D src = null;
            if (File.Exists(twigDiffPath))
            {
                byte[] bytes = File.ReadAllBytes(twigDiffPath);
                src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!src.LoadImage(bytes)) { Object.DestroyImmediate(src); src = null; }
            }

            var outTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Color woodyStem = new Color(0.24f, 0.17f, 0.11f);

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1); // 0 = branch base, 1 = tip
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float cx = (u - 0.5f) * 2f; // -1..1
                    float ax = Mathf.Abs(cx);

                    // Central woody branch stem
                    float stemHalfW = Mathf.Lerp(0.055f, 0.012f, v);
                    bool inStem = v >= 0.02f && v <= 0.94f && ax <= stemHalfW;

                    // Multi-frond feathered conifer bough silhouette
                    float taper = Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI * 0.92f) * Mathf.Lerp(1.0f, 0.42f, v * v);
                    float needleAlpha = 0f;
                    float needleTone = v;
                    for (int p = 0; p < frondPairs; p++)
                    {
                        float baseV = Mathf.Lerp(0.10f, 0.80f, p / (float)Mathf.Max(1, frondPairs - 1));
                        float dv = v - baseV;
                        if (dv < -0.02f || dv > 0.24f) continue;

                        float subLen = taper * Mathf.Lerp(0.88f, 0.42f, p / (float)Mathf.Max(1, frondPairs - 1));
                        float sweepY = ax * 0.22f; // fronds angle forward toward tip
                        float distFromRib = Mathf.Abs(dv - sweepY);
                        if (ax <= subLen && distFromRib <= 0.088f)
                        {
                            float feather = Mathf.Sin(ax * 78f + p * 3.1f + v * 34f) * 0.5f + 0.5f;
                            float edge = 1f - Mathf.Clamp01(distFromRib / (0.048f + feather * 0.044f));
                            float tipFade = 1f - Mathf.Clamp01((ax - subLen * 0.65f) / Mathf.Max(0.05f, subLen * 0.35f));
                            float a = edge * tipFade;
                            if (a > needleAlpha)
                            {
                                needleAlpha = a;
                                needleTone = Mathf.Clamp01(ax / Mathf.Max(0.1f, subLen) * 0.65f + v * 0.35f);
                            }
                        }
                    }

                    // Fill crown tip needles
                    if (v > 0.72f && v < 0.98f)
                    {
                        float crownW = (1f - (v - 0.72f) / 0.26f) * 0.32f;
                        float fine = Mathf.Sin(u * 95f + v * 40f) * 0.5f + 0.5f;
                        if (ax < crownW * (0.65f + fine * 0.55f))
                        {
                            needleAlpha = Mathf.Max(needleAlpha, 0.85f);
                            needleTone = Mathf.Max(needleTone, 0.8f);
                        }
                    }

                    float finalAlpha = inStem ? 1f : Mathf.Clamp01(needleAlpha * 1.45f);
                    Color col;
                    if (inStem)
                    {
                        col = woodyStem;
                    }
                    else
                    {
                        col = Color.Lerp(deepNeedle, tipNeedle, needleTone);
                        if (src != null)
                        {
                            Color sc = src.GetPixelBilinear(u, v);
                            float lum = Mathf.Clamp(sc.grayscale * 1.35f, 0.55f, 1.35f);
                            col = new Color(Mathf.Clamp01(col.r * lum), Mathf.Clamp01(col.g * lum), Mathf.Clamp01(col.b * lum), finalAlpha);
                        }
                    }
                    col.a = finalAlpha;
                    pixels[y * size + x] = col;
                }
            }

            if (src != null) Object.DestroyImmediate(src);
            outTex.SetPixels32(pixels);
            outTex.Apply();
            File.WriteAllBytes(outCutoutPng, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);

            AssetDatabase.ImportAsset(outCutoutPng);
            var cImp = AssetImporter.GetAtPath(outCutoutPng) as TextureImporter;
            if (cImp != null)
            {
                cImp.alphaIsTransparency = true;
                cImp.wrapMode = TextureWrapMode.Clamp;
                cImp.maxTextureSize = 512;
                var android = cImp.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 512;
                android.format = TextureImporterFormat.ASTC_6x6;
                cImp.SetPlatformTextureSettings(android);
                cImp.SaveAndReimport();
            }

            Texture2D cutoutTex = AssetDatabase.LoadAssetAtPath<Texture2D>(outCutoutPng);
            Texture2D twigNorm = null;
            if (File.Exists(twigNormPath))
            {
                AssetDatabase.ImportAsset(twigNormPath);
                ConfigureTextureImporter(twigNormPath, isNormal: true, maxSize: 512);
                twigNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(twigNormPath);
            }

            string matPath = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = urpLit;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", cutoutTex);
            if (twigNorm != null) { mat.SetTexture("_BumpMap", twigNorm); mat.SetFloat("_BumpScale", 1.1f); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.42f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Cull", 0f); // Double-sided foliage cards
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.18f);
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        private static void BuildNormandySkyMaterial()
        {
            const string hdrPath = "Assets/ThirdParty/PolyHaven_CC0/HDRI/kloofendal_48d_partly_cloudy_puresky_2k.hdr";
            string skyPath = $"{MaterialsDir}/Mat_NormandyDawnSky.mat";
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(skyPath);

            if (File.Exists(hdrPath))
            {
                AssetDatabase.ImportAsset(hdrPath);
                var imp = AssetImporter.GetAtPath(hdrPath) as TextureImporter;
                if (imp != null)
                {
                    bool changed = false;
                    if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; changed = true; }
                    if (imp.textureShape != TextureImporterShape.Texture2D) { imp.textureShape = TextureImporterShape.Texture2D; changed = true; }
                    if (imp.sRGBTexture) { imp.sRGBTexture = false; changed = true; }
                    if (imp.wrapModeU != TextureWrapMode.Repeat) { imp.wrapModeU = TextureWrapMode.Repeat; changed = true; }
                    if (imp.wrapModeV != TextureWrapMode.Clamp) { imp.wrapModeV = TextureWrapMode.Clamp; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; changed = true; }

                    var android = imp.GetPlatformTextureSettings("Android");
                    if (!android.overridden ||
                        android.maxTextureSize != 1024 ||
                        android.format != TextureImporterFormat.ASTC_6x6 ||
                        android.textureCompression != TextureImporterCompression.Compressed)
                    {
                        android.name = "Android";
                        android.overridden = true;
                        android.maxTextureSize = 1024;
                        android.format = TextureImporterFormat.ASTC_6x6;
                        android.textureCompression = TextureImporterCompression.Compressed;
                        imp.SetPlatformTextureSettings(android);
                        changed = true;
                    }
                    if (changed) imp.SaveAndReimport();
                }

                Texture2D hdrTex = AssetDatabase.LoadAssetAtPath<Texture2D>(hdrPath);
                Shader panoShader = Shader.Find("Skybox/Panoramic");
                if (hdrTex != null && panoShader != null)
                {
                    if (skyMat == null)
                    {
                        skyMat = new Material(panoShader);
                        AssetDatabase.CreateAsset(skyMat, skyPath);
                    }
                    skyMat.shader = panoShader;
                    skyMat.SetTexture("_MainTex", hdrTex);
                    skyMat.SetFloat("_Mapping", 1f); // Latitude Longitude Layout
                    skyMat.SetFloat("_ImageType", 0f); // 360 Degrees
                    skyMat.SetFloat("_Exposure", 1.15f);
                    skyMat.SetFloat("_Rotation", 115f);
                    skyMat.SetColor("_Tint", new Color(0.56f, 0.59f, 0.64f, 1f));
                    EditorUtility.SetDirty(skyMat);
                    return;
                }
            }

            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader != null)
            {
                if (skyMat == null)
                {
                    skyMat = new Material(skyShader);
                    AssetDatabase.CreateAsset(skyMat, skyPath);
                }
                skyMat.shader = skyShader;
                skyMat.SetFloat("_SunSize", 0.045f);
                skyMat.SetFloat("_AtmosphereThickness", 1.38f);
                skyMat.SetColor("_SkyTint", new Color(0.36f, 0.44f, 0.58f));
                skyMat.SetColor("_GroundColor", new Color(0.20f, 0.21f, 0.19f));
                skyMat.SetFloat("_Exposure", 1.18f);
                EditorUtility.SetDirty(skyMat);
            }
        }

        private static void GenerateAlliedDenisonCamoTexture(string weaveSrcPath, string outPngPath)
        {
            const int size = 512;
            Texture2D weaveTex = null;
            if (File.Exists(weaveSrcPath))
            {
                byte[] bytes = File.ReadAllBytes(weaveSrcPath);
                weaveTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!weaveTex.LoadImage(bytes))
                {
                    Object.DestroyImmediate(weaveTex);
                    weaveTex = null;
                }
            }

            // Authentic 1944 British/Allied Denison Smock brushstroke camouflage palette
            Color khakiBase = new Color(0.56f, 0.49f, 0.34f);
            Color oliveBrush = new Color(0.24f, 0.33f, 0.17f);
            Color darkBrown = new Color(0.22f, 0.16f, 0.11f);
            Color deepMoss = new Color(0.14f, 0.21f, 0.11f);

            var outTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                float av = v * Mathf.PI * 2f;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float au = u * Mathf.PI * 2f;

                    // Tileable periodic domain-warped brushstroke noise (zero seams!)
                    float warpX = Mathf.Sin(au * 2f + Mathf.Cos(av * 3f)) * 0.14f + Mathf.Cos(av * 4f) * 0.08f;
                    float warpY = Mathf.Cos(av * 2f - Mathf.Sin(au * 3f)) * 0.14f + Mathf.Sin(au * 3f) * 0.07f;

                    float n1 = Mathf.Sin((u + warpX) * Mathf.PI * 6f) * 0.5f + Mathf.Cos((v - warpY) * Mathf.PI * 4f) * 0.5f;
                    float n2 = Mathf.Sin((u * 2f - v + warpY) * Mathf.PI * 4f) * 0.5f + Mathf.Cos((u + v * 2f + warpX) * Mathf.PI * 6f) * 0.5f;
                    float n3 = Mathf.Sin((u * 3f + v * 2f - warpX * 1.4f) * Mathf.PI * 4f);

                    Color camo = khakiBase;
                    if (n1 > 0.12f) camo = Color.Lerp(camo, oliveBrush, Mathf.Clamp01((n1 - 0.12f) * 3.8f));
                    if (n2 > 0.18f) camo = Color.Lerp(camo, darkBrown, Mathf.Clamp01((n2 - 0.18f) * 4.2f));
                    if (n3 > 0.62f && n1 < 0.0f) camo = Color.Lerp(camo, deepMoss, Mathf.Clamp01((n3 - 0.62f) * 3.2f));

                    // Modulate with real woven cotton/wool fabric micro-detail
                    float weaveShade = 1.0f;
                    if (weaveTex != null)
                    {
                        Color wc = weaveTex.GetPixelBilinear(u, v);
                        float lum = wc.grayscale;
                        weaveShade = Mathf.Lerp(0.76f, 1.24f, Mathf.Clamp01((lum - 0.25f) * 2.1f));
                    }
                    else
                    {
                        float fine = ((x + y) & 1) == 0 ? 0.94f : 1.06f;
                        weaveShade = fine;
                    }

                    camo = new Color(
                        Mathf.Clamp01(camo.r * weaveShade),
                        Mathf.Clamp01(camo.g * weaveShade),
                        Mathf.Clamp01(camo.b * weaveShade),
                        1f);
                    pixels[y * size + x] = camo;
                }
            }

            if (weaveTex != null) Object.DestroyImmediate(weaveTex);
            outTex.SetPixels32(pixels);
            outTex.Apply();
            File.WriteAllBytes(outPngPath, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
        }

        private static bool HasPhoto(string fileName) => File.Exists($"{PhotoTexturesDir}/{fileName}");

        private static void BuildFromPhoto(
            string matName, string photoFile, string normalPrefix,
            float bumpScale, float metallic, float smoothness, Vector2 tiling,
            bool reuseDerived = false, Color? tint = null)
        {
            string photoPath = $"{PhotoTexturesDir}/{photoFile}";
            string normalPath = $"{TexturesDir}/{normalPrefix}_Normal.png";

            if (!reuseDerived || !File.Exists(normalPath))
            {
                AssetDatabase.ImportAsset(photoPath);
                ConfigureTextureImporter(photoPath, isNormal: false, maxSize: 1024);
                DeriveNormalMapFromFile(photoPath, normalPath, strength: 3.4f);
                AssetDatabase.ImportAsset(normalPath);
                ConfigureTextureImporter(normalPath, isNormal: true, maxSize: 512);
            }

            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(photoPath);
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

            string matPath = $"{MaterialsDir}/{matName}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = urpLit;
            mat.SetColor("_BaseColor", tint ?? Color.white);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTextureScale("_BaseMap", tiling);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
        }

        private static void DeriveNormalMapFromFile(string srcPngPath, string outNormalPath, float strength)
        {
            byte[] bytes = File.ReadAllBytes(srcPngPath);
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!srcTex.LoadImage(bytes))
            {
                Object.DestroyImmediate(srcTex);
                return;
            }

            int targetSize = 512;
            var heights = new float[targetSize * targetSize];
            for (int y = 0; y < targetSize; y++)
            {
                float v = y / (float)targetSize;
                for (int x = 0; x < targetSize; x++)
                {
                    float u = x / (float)targetSize;
                    Color c = srcTex.GetPixelBilinear(u, v);
                    heights[y * targetSize + x] = c.grayscale;
                }
            }
            Object.DestroyImmediate(srcTex);

            var normalTex = new Texture2D(targetSize, targetSize, TextureFormat.RGBA32, false);
            var nPixels = new Color32[targetSize * targetSize];
            for (int y = 0; y < targetSize; y++)
            {
                int ym = (y - 1 + targetSize) % targetSize;
                int yp = (y + 1) % targetSize;
                for (int x = 0; x < targetSize; x++)
                {
                    int xm = (x - 1 + targetSize) % targetSize;
                    int xp = (x + 1) % targetSize;
                    float dx = (heights[y * targetSize + xp] - heights[y * targetSize + xm]) * strength;
                    float dy = (heights[yp * targetSize + x] - heights[ym * targetSize + x]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    nPixels[y * targetSize + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }
            normalTex.SetPixels32(nPixels);
            normalTex.Apply();
            File.WriteAllBytes(outNormalPath, normalTex.EncodeToPNG());
            Object.DestroyImmediate(normalTex);
        }

        private static void EnsureProceduralIfMissing(string matName, string texPrefix, Color fallbackCol, float smoothness, float metallic)
        {
            string matPath = $"{MaterialsDir}/{matName}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(matPath) != null) return;
            BuildSimpleLit(matName, fallbackCol, smoothness, metallic);
        }

        private static void BuildFallbackGround()
        {
            BuildSimpleLit("Mat_Ground", new Color(0.24f, 0.27f, 0.20f), 0.14f, 0.0f);
        }

        private static void BuildSimpleLit(string name, Color color, float smoothness, float metallic, bool transparent = false, Color? emission = null)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = urpLit;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
        }

        private static void ConfigureTextureImporter(string path, bool isNormal, int maxSize)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.filterMode = FilterMode.Bilinear;
            imp.anisoLevel = 4;
            imp.maxTextureSize = maxSize;

            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = maxSize;
            android.format = TextureImporterFormat.ASTC_6x6;
            imp.SetPlatformTextureSettings(android);
            imp.SaveAndReimport();
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
