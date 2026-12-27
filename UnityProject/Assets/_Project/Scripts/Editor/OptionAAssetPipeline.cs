using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SilenceGun.Editor
{
    /// <summary>
    /// 1-click Option A (Free AAA) auto-import pipeline:
    /// Configures dropped-in Sketchfab WW2 Humanoid FBXs and Mixamo Rifle pack FBXs,
    /// builds WW2_Soldier_Humanoid.controller (BlendTrees + IK pass + Aim/Reload/Death),
    /// and prepares lightweight mobile Physics Ragdolls.
    /// </summary>
    public static class OptionAAssetPipeline
    {
        public const string OptionARoot = "Assets/ThirdParty/OptionA_FreeAAA";
        public const string AlliedCharsDir = OptionARoot + "/Characters/Allied";
        public const string GermanCharsDir = OptionARoot + "/Characters/German";
        public const string MixamoRifleDir = OptionARoot + "/Animations/Mixamo_Rifle";
        public const string SniperControllerPath = "Assets/_Project/Animations/WW2_Sniper_Humanoid.controller";
        public const string EnemyControllerPath = "Assets/_Project/Animations/WW2_Enemy_Humanoid.controller";
        public const string ControllerPath = SniperControllerPath;
        public const string ArmsMaskPath = "Assets/_Project/Animations/WW2_ArmsReload_Mask.mask";

        [MenuItem("SILENCE GUN/7. Auto-Build Option A Humanoid + Rifle IK + Stage 1")]
        public static void ConfigureAndRebuildStage1()
        {
            SilenceGunProjectSetup.ApplyAndroidProjectSettings();
            ConfigureFolderFbxsAsHumanoid(AlliedCharsDir, isAnimationOnly: false);
            ConfigureFolderFbxsAsHumanoid(GermanCharsDir, isAnimationOnly: false);
            ConfigureFolderFbxsAsHumanoid(MixamoRifleDir, isAnimationOnly: true);
            ThirdPartyAssetUtility.UpgradeThirdPartyToUrp();
            BuildOrUpdateControllerForRole(isPlayer: true, forceRebuild: true);
            BuildOrUpdateControllerForRole(isPlayer: false, forceRebuild: true);
            SilenceGunStage1SceneBuilder.BuildStage1();
            Debug.Log("[SILENCE GUN] Option A Humanoid + Rifle IK + Stage 1 auto-build complete!");
        }

        public static GameObject FindFirstHumanoidCharacterPrefab(string folder)
        {
            if (!Directory.Exists(folder)) return null;
            string[] files = Directory.GetFiles(folder);
            for (int i = 0; i < files.Length; i++)
            {
                string f = files[i].Replace('\\', '/');
                string lower = f.ToLowerInvariant();
                if (lower.EndsWith(".meta")) continue;
                if (!lower.EndsWith(".fbx") && !lower.EndsWith(".prefab") && !lower.EndsWith(".glb") && !lower.EndsWith(".gltf")) continue;

                if (lower.EndsWith(".fbx"))
                {
                    ConfigureSingleFbxAsHumanoid(f, isAnimationOnly: false);
                }

                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(f);
                if (go != null) return go;
            }
            return null;
        }

        private static void ConfigureFolderFbxsAsHumanoid(string folder, bool isAnimationOnly)
        {
            if (!Directory.Exists(folder)) return;
            string[] fbxs = Directory.GetFiles(folder, "*.fbx", SearchOption.AllDirectories);
            for (int i = 0; i < fbxs.Length; i++)
            {
                ConfigureSingleFbxAsHumanoid(fbxs[i].Replace('\\', '/'), isAnimationOnly);
            }
        }

        [System.Serializable]
        private class PbrManifest
        {
            public PbrMaterialEntry[] materials;
        }

        [System.Serializable]
        private class PbrMaterialEntry
        {
            public string name;
            public string baseColor;
            public string normal;
            public string metallicSmoothness;
            public string occlusion;
            public float[] baseColorFactor;
            public float metallicFactor;
            public float smoothnessFactor;
            public bool alphaClip;
            public float alphaCutoff;
            public bool doubleSided;
        }

        private static void ConfigureSingleFbxAsHumanoid(string assetPath, bool isAnimationOnly)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (imp == null) return;

            bool changed = false;
            if (imp.animationType != ModelImporterAnimationType.Human)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }

            if (!isAnimationOnly)
            {
                if (imp.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
                {
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    changed = true;
                }
                if (imp.materialLocation != ModelImporterMaterialLocation.InPrefab)
                {
                    imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    changed = true;
                }
            }
            else
            {
                string lower = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
                bool isLooping = lower.Contains("idle") || lower.Contains("walk") || lower.Contains("run") || lower.Contains("aim") || lower.Contains("prone") || lower.Contains("crawl");
                ModelImporterClipAnimation[] clips = imp.clipAnimations;
                if (clips == null || clips.Length == 0) clips = imp.defaultClipAnimations;

                if (clips != null && clips.Length > 0)
                {
                    for (int i = 0; i < clips.Length; i++)
                    {
                        clips[i].loopTime = isLooping;
                        clips[i].lockRootRotation = true;
                        clips[i].lockRootHeightY = true;
                        clips[i].lockRootPositionXZ = true;
                        clips[i].keepOriginalOrientation = true;
                        clips[i].keepOriginalPositionY = true;
                        clips[i].keepOriginalPositionXZ = true;
                    }
                    imp.clipAnimations = clips;
                    changed = true;
                }
            }

            if (changed)
            {
                imp.SaveAndReimport();
            }

            if (!isAnimationOnly)
            {
                CreateAndRemapUrpPbrMaterials(assetPath);
            }
        }

        private static string NormalizeMatKey(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            string n = s.Trim().ToLowerInvariant();
            int dotIdx = n.LastIndexOf('.');
            if (dotIdx > 0 && dotIdx < n.Length - 1)
            {
                bool allDigits = true;
                for (int i = dotIdx + 1; i < n.Length; i++)
                    if (!char.IsDigit(n[i])) { allDigits = false; break; }
                if (allDigits) n = n.Substring(0, dotIdx);
            }
            return n.Replace(" ", "_").Replace("-", "_");
        }

        private static void ConfigureCharacterTexture(string texPath, bool isNormal, bool isLinear)
        {
            if (string.IsNullOrEmpty(texPath) || !File.Exists(texPath)) return;
            var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
            if (ti == null) return;

            bool dirty = false;
            if (isNormal && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                dirty = true;
            }
            if (!isNormal && isLinear && ti.sRGBTexture)
            {
                ti.sRGBTexture = false;
                dirty = true;
            }

            var android = ti.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.maxTextureSize > 1024 || android.format != TextureImporterFormat.ASTC_6x6)
            {
                android.overridden = true;
                android.maxTextureSize = 1024;
                android.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(android);
                dirty = true;
            }

            if (dirty) ti.SaveAndReimport();
        }

        private static void CreateAndRemapUrpPbrMaterials(string fbxPath)
        {
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            string charDir = Path.GetDirectoryName(fbxPath).Replace('\\', '/');
            string texDir = charDir + "/Textures";
            string matDir = charDir + "/Materials";
            string manifestPath = texDir + "/pbr_manifest.json";

            PbrManifest manifest = null;
            if (File.Exists(manifestPath))
            {
                try { manifest = JsonUtility.FromJson<PbrManifest>(File.ReadAllText(manifestPath)); }
                catch (System.Exception ex) { Debug.LogWarning($"[SILENCE GUN] Failed parsing {manifestPath}: {ex.Message}"); }
            }

            // Ensure textures referenced in manifest are properly imported (NormalMap / Linear / ASTC)
            if (manifest != null && manifest.materials != null)
            {
                for (int i = 0; i < manifest.materials.Length; i++)
                {
                    var e = manifest.materials[i];
                    if (e == null) continue;
                    if (!string.IsNullOrEmpty(e.baseColor)) ConfigureCharacterTexture(texDir + "/" + e.baseColor, isNormal: false, isLinear: false);
                    if (!string.IsNullOrEmpty(e.normal)) ConfigureCharacterTexture(texDir + "/" + e.normal, isNormal: true, isLinear: true);
                    if (!string.IsNullOrEmpty(e.metallicSmoothness)) ConfigureCharacterTexture(texDir + "/" + e.metallicSmoothness, isNormal: false, isLinear: true);
                    if (!string.IsNullOrEmpty(e.occlusion)) ConfigureCharacterTexture(texDir + "/" + e.occlusion, isNormal: false, isLinear: true);
                }
            }

            if (!Directory.Exists(matDir)) Directory.CreateDirectory(matDir);

            // Collect embedded FBX material names (including previously remapped external object keys)
            var slotNames = new HashSet<string>();
            var embeddedMats = new Dictionary<string, Material>();
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            for (int i = 0; i < allAssets.Length; i++)
            {
                if (allAssets[i] is Material m && !string.IsNullOrEmpty(m.name))
                {
                    slotNames.Add(m.name);
                    embeddedMats[m.name] = m;
                }
            }
            foreach (var kv in imp.GetExternalObjectMap())
            {
                if (kv.Key.type == typeof(Material) && !string.IsNullOrEmpty(kv.Key.name))
                    slotNames.Add(kv.Key.name);
            }

            if (slotNames.Count == 0) return;

            int remapped = 0;
            foreach (string slotName in slotNames)
            {
                string safeName = slotName;
                foreach (char c in Path.GetInvalidFileNameChars()) safeName = safeName.Replace(c, '_');
                safeName = safeName.Replace('/', '_').Replace('\\', '_');
                string matPath = $"{matDir}/{safeName}.mat";

                Material urpMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (urpMat == null)
                {
                    urpMat = new Material(urpLit) { name = safeName };
                    AssetDatabase.CreateAsset(urpMat, matPath);
                }
                else if (urpMat.shader != urpLit)
                {
                    urpMat.shader = urpLit;
                }

                // Match manifest entry (exact -> normalized -> substring)
                PbrMaterialEntry matched = null;
                if (manifest != null && manifest.materials != null)
                {
                    string normSlot = NormalizeMatKey(slotName);
                    for (int i = 0; i < manifest.materials.Length; i++)
                    {
                        var e = manifest.materials[i];
                        if (e != null && string.Equals(e.name, slotName, System.StringComparison.OrdinalIgnoreCase))
                        { matched = e; break; }
                    }
                    if (matched == null)
                    {
                        for (int i = 0; i < manifest.materials.Length; i++)
                        {
                            var e = manifest.materials[i];
                            if (e != null && NormalizeMatKey(e.name) == normSlot)
                            { matched = e; break; }
                        }
                    }
                    if (matched == null)
                    {
                        for (int i = 0; i < manifest.materials.Length; i++)
                        {
                            var e = manifest.materials[i];
                            if (e == null) continue;
                            string ne = NormalizeMatKey(e.name);
                            if (ne.Length >= 3 && (normSlot.Contains(ne) || ne.Contains(normSlot)))
                            { matched = e; break; }
                        }
                    }
                }

                if (matched != null)
                {
                    if (!string.IsNullOrEmpty(matched.baseColor))
                    {
                        var baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/" + matched.baseColor);
                        if (baseTex != null) urpMat.SetTexture("_BaseMap", baseTex);
                        // When a BaseColor texture is linked, Blender's default 0.8 socket value must NOT darken albedo
                        urpMat.SetColor("_BaseColor", Color.white);
                    }
                    else if (matched.baseColorFactor != null && matched.baseColorFactor.Length >= 4)
                    {
                        urpMat.SetColor("_BaseColor", new Color(matched.baseColorFactor[0], matched.baseColorFactor[1], matched.baseColorFactor[2], matched.baseColorFactor[3]));
                    }
                    else
                    {
                        urpMat.SetColor("_BaseColor", Color.white);
                    }
                    if (!string.IsNullOrEmpty(matched.normal))
                    {
                        var normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/" + matched.normal);
                        if (normTex != null)
                        {
                            urpMat.SetTexture("_BumpMap", normTex);
                            urpMat.SetFloat("_BumpScale", 1f);
                            urpMat.EnableKeyword("_NORMALMAP");
                        }
                    }
                    if (!string.IsNullOrEmpty(matched.metallicSmoothness))
                    {
                        var msTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/" + matched.metallicSmoothness);
                        if (msTex != null)
                        {
                            urpMat.SetTexture("_MetallicGlossMap", msTex);
                            urpMat.SetFloat("_Metallic", 1f);
                            urpMat.SetFloat("_Smoothness", 1f);
                            urpMat.EnableKeyword("_METALLICSPECGLOSSMAP");
                        }
                    }
                    else
                    {
                        urpMat.SetFloat("_Metallic", Mathf.Clamp01(matched.metallicFactor));
                        urpMat.SetFloat("_Smoothness", Mathf.Clamp01(matched.smoothnessFactor));
                    }
                    if (!string.IsNullOrEmpty(matched.occlusion))
                    {
                        var aoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texDir + "/" + matched.occlusion);
                        if (aoTex != null)
                        {
                            urpMat.SetTexture("_OcclusionMap", aoTex);
                            urpMat.SetFloat("_OcclusionStrength", 1f);
                            urpMat.EnableKeyword("_OCCLUSIONMAP");
                        }
                    }
                    if (matched.alphaClip)
                    {
                        urpMat.SetFloat("_AlphaClip", 1f);
                        urpMat.SetFloat("_Cutoff", Mathf.Clamp01(matched.alphaCutoff > 0.01f ? matched.alphaCutoff : 0.5f));
                        urpMat.EnableKeyword("_ALPHATEST_ON");
                    }
                    if (matched.doubleSided)
                    {
                        urpMat.SetFloat("_Cull", 0f);
                    }
                }
                else if (embeddedMats.TryGetValue(slotName, out Material srcMat) && srcMat != null)
                {
                    if (srcMat.HasProperty("_MainTex") && srcMat.GetTexture("_MainTex") != null)
                        urpMat.SetTexture("_BaseMap", srcMat.GetTexture("_MainTex"));
                    if (srcMat.HasProperty("_Color"))
                        urpMat.SetColor("_BaseColor", srcMat.GetColor("_Color"));
                    if (srcMat.HasProperty("_BumpMap") && srcMat.GetTexture("_BumpMap") != null)
                    {
                        urpMat.SetTexture("_BumpMap", srcMat.GetTexture("_BumpMap"));
                        urpMat.EnableKeyword("_NORMALMAP");
                    }
                    urpMat.SetFloat("_Metallic", 0f);
                    urpMat.SetFloat("_Smoothness", 0.35f);
                }

                EditorUtility.SetDirty(urpMat);
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), slotName), urpMat);
                remapped++;
            }

            AssetDatabase.SaveAssets();
            imp.SaveAndReimport();
            Debug.Log($"[SILENCE GUN] Remapped {remapped} URP Lit PBR materials for {fbxPath} (manifest={(manifest != null ? manifest.materials.Length : 0)} entries).");
        }

        public static RuntimeAnimatorController BuildOrUpdateRifleAnimatorController(bool forceRebuild = false)
        {
            return BuildOrUpdateControllerForRole(isPlayer: true, forceRebuild: forceRebuild);
        }

        public static RuntimeAnimatorController BuildOrUpdateControllerForRole(bool isPlayer, bool forceRebuild = false)
        {
            string targetPath = isPlayer ? SniperControllerPath : EnemyControllerPath;
            if (!forceRebuild)
            {
                var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(targetPath);
                if (existing != null && existing.layers != null && existing.layers.Length >= 2 && existing.layers[0].iKPass)
                    return existing;
            }

            if (!Directory.Exists(MixamoRifleDir)) return null;
            string[] fbxs = Directory.GetFiles(MixamoRifleDir, "*.fbx", SearchOption.AllDirectories);
            if (fbxs.Length == 0) return null;

            AnimationClip idle = null, walk = null, sniperWalk = null, enemyPatrolWalk = null, run = null, tacticalRun = null;
            AnimationClip crouchIdle = null, crouchWalk = null, sniperCrouchWalk = null;
            AnimationClip proneIdle = null, proneCrawl = null, aim = null, reload = null, death = null, deathForward = null, hitTorso = null, hitHead = null, fire = null, assassinate = null;
            for (int i = 0; i < fbxs.Length; i++)
            {
                string path = fbxs[i].Replace('\\', '/');
                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                for (int a = 0; a < assets.Length; a++)
                {
                    if (!(assets[a] is AnimationClip clip) || clip.name.StartsWith("__preview__")) continue;
                    string fname = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    string key = (fname + "_" + clip.name).ToLowerInvariant();

                    if (key.Contains("prone") && (key.Contains("crawl") || key.Contains("forward") || key.Contains("walk"))) proneCrawl = clip;
                    else if (key.Contains("prone") && key.Contains("idle")) proneIdle = clip;
                    else if (key.Contains("crawl")) proneCrawl = clip;
                    else if (fname.Contains("sniper") && key.Contains("crouch")) sniperCrouchWalk = clip;
                    else if (key.Contains("crouch") && key.Contains("walk")) crouchWalk = clip;
                    else if (key.Contains("crouch") && key.Contains("idle")) crouchIdle = clip;
                    else if (key.Contains("hit") && key.Contains("head")) hitHead = clip;
                    else if (key.Contains("hit") && (key.Contains("torso") || key.Contains("reaction") || key.Contains("body"))) hitTorso = clip;
                    else if ((key.Contains("death") || key.Contains("dying")) && (key.Contains("forward") || key.Contains("front"))) deathForward = clip;
                    else if (key.Contains("death") || key.Contains("dying")) death = clip;
                    else if (fname.Contains("tactical") && key.Contains("run")) tacticalRun = clip;
                    else if (key.Contains("run") || key.Contains("sprint")) run = clip;
                    else if (fname.Contains("sniper") && key.Contains("walk")) sniperWalk = clip;
                    else if ((fname.Contains("enemy") || fname.Contains("patrol")) && key.Contains("walk")) enemyPatrolWalk = clip;
                    else if (key.Contains("walk")) walk = clip;
                    else if (key.Contains("aim")) aim = clip;
                    else if (key.Contains("reload")) reload = clip;
                    else if (key.Contains("fire") || key.Contains("shoot")) fire = clip;
                    else if (key.Contains("stab") || key.Contains("assass")) assassinate = clip;
                    else if (key.Contains("idle")) idle = clip;
                }
            }

            AnimationClip chosenWalk = isPlayer ? (sniperWalk ?? walk) : (enemyPatrolWalk ?? sniperWalk ?? walk);
            AnimationClip chosenRun = tacticalRun ?? run;
            AnimationClip chosenCrouchWalk = isPlayer ? (sniperCrouchWalk ?? crouchWalk ?? chosenWalk) : (crouchWalk ?? sniperCrouchWalk ?? chosenWalk);
            float walkThreshold = isPlayer ? 1.80f : 1.45f;
            float walkTimeScale = isPlayer ? 0.88f : 0.84f;
            float runThreshold = 4.15f;
            float runTimeScale = 0.80f;
            float crouchWalkScale = isPlayer ? 0.90f : 1.00f;

            if (idle == null) idle = aim ?? chosenWalk;
            if (idle == null) return null;

            string animDir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(animDir) && !Directory.Exists(animDir)) Directory.CreateDirectory(animDir);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(targetPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Crouching", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Prone", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Aiming", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Alerted", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Reload", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Assassinate", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("HitTorso", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("HitHead", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("HitLimb", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("DeathType", AnimatorControllerParameterType.Int);

            AnimatorControllerLayer[] layers = ctrl.layers;
            layers[0].iKPass = true; // Enable OnAnimatorIK for two-hand Rifle grips!
            ctrl.layers = layers;
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            // Standing 1D BlendTree (Biomechanically tuned per role: Sniper low tactical vs Enemy relaxed patrol)
            AnimatorState standState = ctrl.CreateBlendTreeInController("Standing", out BlendTree standTree, 0);
            standTree.blendParameter = "Speed";
            standTree.blendType = BlendTreeType.Simple1D;
            standTree.AddChild(idle, 0f);
            if (chosenWalk != null) standTree.AddChild(chosenWalk, walkThreshold);
            if (chosenRun != null) standTree.AddChild(chosenRun, runThreshold);
            ChildMotion[] standChildren = standTree.children;
            for (int i = 0; i < standChildren.Length; i++)
            {
                if (standChildren[i].motion == chosenWalk) standChildren[i].timeScale = walkTimeScale;
                else if (standChildren[i].motion == chosenRun) standChildren[i].timeScale = runTimeScale;
            }
            standTree.children = standChildren;
            sm.defaultState = standState;

            // Crouching 1D BlendTree (Sniper uses low-sway Sniper_Crouch_Walk!)
            AnimatorState crouchState = ctrl.CreateBlendTreeInController("Crouching", out BlendTree crouchTree, 0);
            crouchTree.blendParameter = "Speed";
            crouchTree.blendType = BlendTreeType.Simple1D;
            crouchTree.AddChild(crouchIdle ?? idle, 0f);
            if (chosenCrouchWalk != null) crouchTree.AddChild(chosenCrouchWalk, 1.45f);
            ChildMotion[] crouchChildren = crouchTree.children;
            for (int i = 0; i < crouchChildren.Length; i++)
            {
                if (crouchChildren[i].motion == chosenCrouchWalk) crouchChildren[i].timeScale = crouchWalkScale;
            }
            crouchTree.children = crouchChildren;

            var toCrouch = standState.AddTransition(crouchState);
            toCrouch.hasExitTime = false; toCrouch.duration = 0.20f;
            toCrouch.AddCondition(AnimatorConditionMode.If, 0, "Crouching");

            var toStand = crouchState.AddTransition(standState);
            toStand.hasExitTime = false; toStand.duration = 0.20f;
            toStand.AddCondition(AnimatorConditionMode.IfNot, 0, "Crouching");

            // Prone 1D BlendTree (uses native Mixamo Prone clips when present, else crouch fallback with smooth tilt)
            AnimatorState proneState = ctrl.CreateBlendTreeInController("Prone", out BlendTree proneTree, 0);
            proneTree.blendParameter = "Speed";
            proneTree.blendType = BlendTreeType.Simple1D;
            proneTree.AddChild(proneIdle ?? crouchIdle ?? idle, 0f);
            if (proneCrawl != null || crouchWalk != null || walk != null)
                proneTree.AddChild(proneCrawl ?? crouchWalk ?? walk, 0.85f);

            var standToProne = standState.AddTransition(proneState);
            standToProne.hasExitTime = false; standToProne.duration = 0.22f;
            standToProne.AddCondition(AnimatorConditionMode.If, 0, "Prone");

            var crouchToProne = crouchState.AddTransition(proneState);
            crouchToProne.hasExitTime = false; crouchToProne.duration = 0.22f;
            crouchToProne.AddCondition(AnimatorConditionMode.If, 0, "Prone");

            var proneToCrouch = proneState.AddTransition(crouchState);
            proneToCrouch.hasExitTime = false; proneToCrouch.duration = 0.22f;
            proneToCrouch.AddCondition(AnimatorConditionMode.IfNot, 0, "Prone");
            proneToCrouch.AddCondition(AnimatorConditionMode.If, 0, "Crouching");

            var proneToStand = proneState.AddTransition(standState);
            proneToStand.hasExitTime = false; proneToStand.duration = 0.22f;
            proneToStand.AddCondition(AnimatorConditionMode.IfNot, 0, "Prone");
            proneToStand.AddCondition(AnimatorConditionMode.IfNot, 0, "Crouching");

            // Aiming Idle State
            if (aim != null)
            {
                AnimatorState aimState = sm.AddState("Aiming");
                aimState.motion = aim;
                var toAim = standState.AddTransition(aimState);
                toAim.hasExitTime = false; toAim.duration = 0.15f;
                toAim.AddCondition(AnimatorConditionMode.If, 0, "Aiming");
                toAim.AddCondition(AnimatorConditionMode.Less, 0.25f, "Speed");

                var aimExit = aimState.AddTransition(standState);
                aimExit.hasExitTime = false; aimExit.duration = 0.15f;
                aimExit.AddCondition(AnimatorConditionMode.IfNot, 0, "Aiming");
                var aimMove = aimState.AddTransition(standState);
                aimMove.hasExitTime = false; aimMove.duration = 0.15f;
                aimMove.AddCondition(AnimatorConditionMode.Greater, 0.35f, "Speed");
            }

            // Reload runs strictly on Layer 1 ("UpperBody_Reload") with an arms-only AvatarMask
            // so Standing / Crouching / Prone spine, hips, and legs NEVER lift or change posture!
            if (reload != null)
            {
                AvatarMask armsMask = CreateOrUpdateArmsReloadMask();
                ctrl.AddLayer("UpperBody_Reload");
                AnimatorControllerLayer[] updatedLayers = ctrl.layers;
                updatedLayers[1].avatarMask = armsMask;
                updatedLayers[1].defaultWeight = 1f;
                updatedLayers[1].blendingMode = AnimatorLayerBlendingMode.Override;
                ctrl.layers = updatedLayers;

                AnimatorStateMachine rSm = ctrl.layers[1].stateMachine;
                AnimatorState emptyState = rSm.AddState("Empty");
                emptyState.motion = null;
                rSm.defaultState = emptyState;

                AnimatorState relState = rSm.AddState("Reload");
                relState.motion = reload;
                var anyRel = rSm.AddAnyStateTransition(relState);
                anyRel.hasExitTime = false; anyRel.duration = 0.12f;
                anyRel.canTransitionToSelf = false;
                anyRel.AddCondition(AnimatorConditionMode.If, 0, "Reload");
                var relExit = relState.AddTransition(emptyState);
                relExit.hasExitTime = true; relExit.exitTime = 0.92f; relExit.duration = 0.15f;
            }

            // Fire / Assassinate States
            if (fire != null)
            {
                AnimatorState fireState = sm.AddState("Fire");
                fireState.motion = fire;
                var anyFire = sm.AddAnyStateTransition(fireState);
                anyFire.hasExitTime = false; anyFire.duration = 0.06f;
                anyFire.AddCondition(AnimatorConditionMode.If, 0, "Fire");
                var fireExit = fireState.AddTransition(standState);
                fireExit.hasExitTime = true; fireExit.exitTime = 0.82f; fireExit.duration = 0.12f;
            }

            if (assassinate != null)
            {
                AnimatorState assState = sm.AddState("Assassinate");
                assState.motion = assassinate;
                var anyAss = sm.AddAnyStateTransition(assState);
                anyAss.hasExitTime = false; anyAss.duration = 0.08f;
                anyAss.AddCondition(AnimatorConditionMode.If, 0, "Assassinate");
                var assExit = assState.AddTransition(standState);
                assExit.hasExitTime = true; assExit.exitTime = 0.88f; assExit.duration = 0.16f;
            }

            // Hit Reaction States (Torso / Head / Limb) — returns smoothly to Standing if alive
            AddHitReactionState(sm, standState, "Hit_Torso", hitTorso ?? hitHead ?? idle, "HitTorso");
            AddHitReactionState(sm, standState, "Hit_Head", hitHead ?? hitTorso ?? idle, "HitHead");
            AddHitReactionState(sm, standState, "Hit_Limb", hitTorso ?? hitHead ?? crouchIdle ?? idle, "HitLimb");

            // Directional Death States: 0 = Death_Back (torso stagger), 1 = Death_Forward (leg knee-buckle)
            if (death != null)
            {
                AnimatorState deathBack = sm.AddState("Death_Back");
                deathBack.motion = death;
                var anyBack = sm.AddAnyStateTransition(deathBack);
                anyBack.hasExitTime = false; anyBack.duration = 0.08f;
                anyBack.canTransitionToSelf = false;
                anyBack.AddCondition(AnimatorConditionMode.If, 0, "Dead");
                anyBack.AddCondition(AnimatorConditionMode.Equals, 0, "DeathType");

                AnimatorState deathFwd = sm.AddState("Death_Forward");
                deathFwd.motion = deathForward ?? death;
                var anyFwd = sm.AddAnyStateTransition(deathFwd);
                anyFwd.hasExitTime = false; anyFwd.duration = 0.08f;
                anyFwd.canTransitionToSelf = false;
                anyFwd.AddCondition(AnimatorConditionMode.If, 0, "Dead");
                anyFwd.AddCondition(AnimatorConditionMode.Equals, 1, "DeathType");
            }

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SILENCE GUN] Built {Path.GetFileName(targetPath)} (role={(isPlayer ? "Sniper" : "Enemy")}) from {fbxs.Length} FBXs (iKPass=true). " +
                      $"Selected: walk={(chosenWalk != null ? Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(chosenWalk)) : "NONE")}@{walkThreshold:F2}({walkTimeScale:F2}x), " +
                      $"run={(chosenRun != null ? Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(chosenRun)) : "NONE")}@{runThreshold:F2}({runTimeScale:F2}x), " +
                      $"crouchWalk={(chosenCrouchWalk != null ? Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(chosenCrouchWalk)) : "NONE")}({crouchWalkScale:F2}x), " +
                      $"proneIdle={ClipLabel(proneIdle)}, proneCrawl={ClipLabel(proneCrawl)}, " +
                      $"hitTorso={ClipLabel(hitTorso)}, hitHead={ClipLabel(hitHead)}, " +
                      $"deathBack={ClipLabel(death)}, deathForward={ClipLabel(deathForward)}");
            return ctrl;
        }

        private static void AddHitReactionState(AnimatorStateMachine sm, AnimatorState returnState, string stateName, AnimationClip clip, string triggerName)
        {
            if (clip == null) return;
            AnimatorState st = sm.AddState(stateName);
            st.motion = clip;
            var any = sm.AddAnyStateTransition(st);
            any.hasExitTime = false;
            any.duration = 0.06f;
            any.canTransitionToSelf = true;
            any.AddCondition(AnimatorConditionMode.IfNot, 0, "Dead");
            any.AddCondition(AnimatorConditionMode.If, 0, triggerName);

            var exit = st.AddTransition(returnState);
            exit.hasExitTime = true;
            exit.exitTime = 0.85f;
            exit.duration = 0.16f;
        }

        private static string ClipLabel(AnimationClip c) => c != null ? c.name : "NONE";

        public static AvatarMask CreateOrUpdateArmsReloadMask()
        {
            string dir = Path.GetDirectoryName(ArmsMaskPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(ArmsMaskPath);
            if (mask == null)
            {
                mask = new AvatarMask { name = "WW2_ArmsReload_Mask" };
                AssetDatabase.CreateAsset(mask, ArmsMaskPath);
            }

            // Disable every body part first, then enable strictly arms, fingers & head (no Body/Root/Legs!)
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
            }
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);

            EditorUtility.SetDirty(mask);
            AssetDatabase.SaveAssets();
            return mask;
        }

        public static void BuildRagdollRig(Animator anim, out Rigidbody[] bodies, out Collider[] colliders, out Rigidbody impulseBody)
        {
            var bodyList = new List<Rigidbody>();
            var colList = new List<Collider>();
            impulseBody = null;

            if (anim == null || !anim.isHuman)
            {
                bodies = bodyList.ToArray();
                colliders = colList.ToArray();
                return;
            }

            Rigidbody hipsRb = AddRagdollBone(anim.GetBoneTransform(HumanBodyBones.Hips), null, 22f, 0.14f, 0.28f, bodyList, colList);
            Rigidbody spineRb = AddRagdollBone(anim.GetBoneTransform(HumanBodyBones.Spine), hipsRb, 18f, 0.13f, 0.34f, bodyList, colList);
            Rigidbody coreRb = spineRb != null ? spineRb : hipsRb;
            impulseBody = coreRb;

            AddRagdollBone(anim.GetBoneTransform(HumanBodyBones.Head), coreRb, 5f, 0.11f, 0.22f, bodyList, colList);
            AddRagdollBone(anim.GetBoneTransform(HumanBodyBones.LeftUpperArm), coreRb, 4f, 0.06f, 0.26f, bodyList, colList);
            AddRagdollBone(anim.GetBoneTransform(HumanBodyBones.RightUpperArm), coreRb, 4f, 0.06f, 0.26f, bodyList, colList);
            AddRagdollBone(anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg), hipsRb, 9f, 0.08f, 0.38f, bodyList, colList);
            AddRagdollBone(anim.GetBoneTransform(HumanBodyBones.RightUpperLeg), hipsRb, 9f, 0.08f, 0.38f, bodyList, colList);

            bodies = bodyList.ToArray();
            colliders = colList.ToArray();
        }

        private static Rigidbody AddRagdollBone(
            Transform bone, Rigidbody connectedParent,
            float mass, float radius, float height,
            List<Rigidbody> bodies, List<Collider> cols)
        {
            if (bone == null) return null;
            var col = bone.gameObject.GetComponent<CapsuleCollider>();
            if (col == null) col = bone.gameObject.AddComponent<CapsuleCollider>();
            col.radius = radius;
            col.height = height;
            col.enabled = false;

            var rb = bone.gameObject.GetComponent<Rigidbody>();
            if (rb == null) rb = bone.gameObject.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = true;

            if (connectedParent != null)
            {
                var joint = bone.gameObject.GetComponent<CharacterJoint>();
                if (joint == null) joint = bone.gameObject.AddComponent<CharacterJoint>();
                joint.connectedBody = connectedParent;
                joint.enableProjection = true;
            }

            bodies.Add(rb);
            cols.Add(col);
            return rb;
        }
    }
}
