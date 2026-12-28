using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SilenceGun.AI;
using SilenceGun.Cinematics;
using SilenceGun.Core;
using SilenceGun.Environment;
using SilenceGun.Player;
using SilenceGun.UI;
using SilenceGun.Weapons;

namespace SilenceGun.Editor
{
    public static class SilenceGunStage1SceneBuilder
    {
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string WeaponsDir = "Assets/_Project/Data/Weapons";
        private const string BriefingsDir = "Assets/_Project/Data/Briefings";
        private const string SettingsDir = "Assets/_Project/Settings";
        private const string Stage1ScenePath = "Assets/_Project/Scenes/Stage01_NormandyOutpost.unity";
        private const string Phase1ScenePath = "Assets/_Project/Scenes/Phase1_GreyboxPrototype.unity";

        public static void BuildStage1AndConfigure()
        {
            SilenceGunProjectSetup.ApplyAndroidProjectSettings();
            AssetDatabase.ImportAsset("Assets/ThirdParty/FreeModels/Soldier.glb", ImportAssetOptions.ForceUpdate);
            ThirdPartyAssetUtility.UpgradeThirdPartyToUrp();
            BuildStage1();
        }

        [MenuItem("SILENCE GUN/3. Build Phase 2 Stage 1 (Normandy Outpost)")]
        public static void BuildStage1()
        {
            SilenceGunProjectSetup.EnsureLayers();
            EnsureDirectory(MaterialsDir);
            EnsureDirectory(WeaponsDir);
            EnsureDirectory(BriefingsDir);
            EnsureDirectory(SettingsDir);
            EnsureDirectory("Assets/_Project/Scenes");
            BootSceneBuilder.BuildBootScene();

            // 1. Generate Seamless PBR Textures/Materials, Sculpted WW2 Meshes & 9-Slice Tactical UI Sprites
            // Generate UI sprites BEFORE materials so UI_RouteChevron.png exists when Mat_RouteGuide.mat binds it
            TacticalUISpriteFactory.GenerateAllSprites();
            ProceduralPBRTextureFactory.GenerateAllMaterials();
            WW2EquipmentMeshFactory.GenerateAllMeshes();
            AssetDatabase.Refresh();

            Material groundMat = LoadMat("Mat_Ground");
            Material roadMat = LoadMat("Mat_DirtRoad");
            Material concreteMat = LoadMat("Mat_CoverConcrete");
            Material bunkerMat = LoadMat("Mat_BunkerWall");
            Material sandbagMat = LoadMat("Mat_Sandbag");
            Material woodMat = LoadMat("Mat_CargoWood");
            Material foliageMat = LoadMat("Mat_FoliageStealth");
            Material playerMat = LoadMat("Mat_PlayerOlive");
            Material enemyMat = LoadMat("Mat_EnemyGrey");
            Material radioMat = LoadMat("Mat_RadioOperator");
            Material officerMat = LoadMat("Mat_OfficerCrimson");
            Material helmetMat = LoadMat("Mat_HelmetSteel");
            Material rifleMat = LoadMat("Mat_RifleMetal");
            Material barrelMat = LoadMat("Mat_FuelBarrelRed");
            Material craneMat = LoadMat("Mat_CraneIron");
            Material hookMat = LoadMat("Mat_HookYellow");
            Material leatherMat = LoadMat("Mat_LeatherWebbing");
            Material skinMat = LoadMat("Mat_SkinTone");
            Material darkMat = LoadMat("Mat_DarkRecess");
            Material extractMat = LoadMat("Mat_ExtractBeacon");
            Material emissiveWarm = LoadMat("Mat_EmissiveWarm");
            Material skyMat = LoadMat("Mat_NormandyDawnSky");

            // 2. Ensure Weapon SOs exist
            WeaponDefinitionSO deLisle = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>($"{WeaponsDir}/DeLisle_Carbine.asset");
            WeaponDefinitionSO kar98k = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>($"{WeaponsDir}/Kar98k_Schalldaempfer.asset");
            WeaponPartSO opticsPart = AssetDatabase.LoadAssetAtPath<WeaponPartSO>($"{WeaponsDir}/Part_Optics_ZF39.asset");
            WeaponPartSO suppressorPart = AssetDatabase.LoadAssetAtPath<WeaponPartSO>($"{WeaponsDir}/Part_Suppressor_Std.asset");
            WeaponPartSO barrelPart = AssetDatabase.LoadAssetAtPath<WeaponPartSO>($"{WeaponsDir}/Part_Barrel_Std.asset");
            WeaponPartSO stockPart = AssetDatabase.LoadAssetAtPath<WeaponPartSO>($"{WeaponsDir}/Part_Stock_Wood.asset");

            if (deLisle == null || kar98k == null)
            {
                SilenceGunGreyboxSceneBuilder.BuildAll();
                deLisle = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>($"{WeaponsDir}/DeLisle_Carbine.asset");
                kar98k = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>($"{WeaponsDir}/Kar98k_Schalldaempfer.asset");
                opticsPart = AssetDatabase.LoadAssetAtPath<WeaponPartSO>($"{WeaponsDir}/Part_Optics_ZF39.asset");
                suppressorPart = AssetDatabase.LoadAssetAtPath<WeaponPartSO>($"{WeaponsDir}/Part_Suppressor_Std.asset");
                barrelPart = AssetDatabase.LoadAssetAtPath<WeaponPartSO>($"{WeaponsDir}/Part_Barrel_Std.asset");
                stockPart = AssetDatabase.LoadAssetAtPath<WeaponPartSO>($"{WeaponsDir}/Part_Stock_Wood.asset");
            }

            MissionBriefingSO briefing = CreateOrUpdateStage1Briefing();
            VolumeProfile postProfile = CreateOrUpdateDawnPostProcessProfile();

            // 3. Create Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Sniper Elite sunlit Normandy daytime lighting (bright blue sky + crisp daylight, flicker-free Trilight ambient)
            if (skyMat != null) RenderSettings.skybox = skyMat;
            var lightGo = new GameObject("Directional Light_Dawn");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 2.25f;
            light.color = new Color(1.0f, 0.96f, 0.89f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.62f;
            lightGo.transform.rotation = Quaternion.Euler(46f, -35f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.84f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.68f, 0.72f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.45f, 0.38f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.74f, 0.82f, 0.90f);
            RenderSettings.fogDensity = 0.0018f;

            // Gentle, flicker-free ReflectionProbe (defer cubemap bake via scripting so frame 0 activation never stalls Android GPU)
            var probeGo = new GameObject("ReflectionProbe_Outpost");
            probeGo.transform.position = new Vector3(0f, 8f, 38f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.boxProjection = false;
            probe.resolution = 128;
            probe.size = new Vector3(110f, 40f, 130f);
            probe.intensity = 0.40f;

            // Global Post-Processing Volume (ACES Filmic + Bloom + Color Grading + Split Toning + Vignette)
            var volGo = new GameObject("Global Volume_PostProcess");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = postProfile;

            // Core Managers
            new GameObject("[TimeScaleManager]").AddComponent<TimeScaleManager>();
            new GameObject("[ImpactVfxSpawner]").AddComponent<ImpactVfxSpawner>();
            new GameObject("[TacticalAudioManager]").AddComponent<TacticalAudioManager>();
            new GameObject("[StealthAlertManager]").AddComponent<StealthAlertManager>();
            new GameObject("[SoundMaskingManager]").AddComponent<SoundMaskingManager>();
            var stageMgr = new GameObject("[MissionStageManager]").AddComponent<MissionStageManager>();
            stageMgr.Configure(1, "지휘 장교 제거");

            int coverMask = 1 << SilenceGunProjectSetup.LayerCover;
            int enemyMask = 1 << SilenceGunProjectSetup.LayerEnemyHitbox;
            int sabotageMask = 1 << SilenceGunProjectSetup.LayerSabotageTarget;
            int clipMask = (1 << 0) | coverMask;
            int obstacleMask = (1 << 0) | coverMask;
            int bulletHitMask = (1 << 0) | coverMask | enemyMask | sabotageMask;

            // 4. Photorealistic 3D Normandy Outpost Environment (Unity Terrain + Poly Haven CC0 Models)
            var envRoot = new GameObject("Environment_NormandyOutpost");
            Terrain terrain = BuildNormandyTerrain(envRoot.transform);
            CreateStaticBox(envRoot.transform, "Rail_BallastBed", new Vector3(0f, 0.04f, 40f), new Vector3(6.8f, 0.08f, 130f), roadMat);

            // Twin steel rails & wooden sleepers
            CreateStaticBox(envRoot.transform, "Rail_Steel_L", new Vector3(-1.35f, 0.16f, 40f), new Vector3(0.16f, 0.14f, 128f), craneMat);
            CreateStaticBox(envRoot.transform, "Rail_Steel_R", new Vector3(1.35f, 0.16f, 40f), new Vector3(0.16f, 0.14f, 128f), craneMat);
            var sleepersRoot = new GameObject("Rail_Sleepers");
            sleepersRoot.transform.SetParent(envRoot.transform, false);
            for (float z = -16f; z <= 92f; z += 2.6f)
            {
                CreateStaticBox(sleepersRoot.transform, $"Sleeper_{z:F0}", new Vector3(0f, 0.09f, z), new Vector3(3.8f, 0.08f, 0.36f), woodMat);
            }

            // Detailed Concrete Pillbox Command Bunker (+ real 3D sandbags & barriers + Static GI flags)
            BuildCommandBunker(envRoot.transform, bunkerMat, concreteMat, darkMat, craneMat, emissiveWarm, sandbagMat);

            // Real 3D Trees, Boulders, Fences, Ferns & Grass (Poly Haven CC0)
            ScatterNormandyLandscape(envRoot.transform, terrain, sandbagMat, concreteMat);

            // Light Probe Grid across playable Normandy valley so soldiers receive smooth bounce GI
            BuildOutpostLightProbes(envRoot.transform);

            // Stacked Real 3D Sandbag & Concrete Barrier Covers (shifted slightly outward to keep Recon Car loop clear!)
            BuildSandbagWall(envRoot.transform, "Cover_WestLowWall", new Vector3(-13f, 0f, 14f), 5.6f, sandbagMat, addBarrierFlank: true);
            BuildSandbagWall(envRoot.transform, "Cover_MidSandbags_L", new Vector3(-10.8f, 0f, 32f), 4.6f, sandbagMat);
            BuildSandbagWall(envRoot.transform, "Cover_MidSandbags_R", new Vector3(11.2f, 0f, 28f), 5.0f, sandbagMat);
            BuildSandbagWall(envRoot.transform, "Cover_DockWall", new Vector3(13.5f, 0f, 48f), 5.6f, sandbagMat, addBarrierFlank: true);
            BuildSandbagWall(envRoot.transform, "Cover_EastCulvert", new Vector3(14f, 0f, 12f), 5.2f, sandbagMat);

            // Cross-braced Watchtower with downward warm spotlight & rooftop crate cover
            BuildWatchtower(envRoot.transform, new Vector3(20f, 0f, 52f), craneMat, woodMat, emissiveWarm);

            // Real 3D Multi-Species Stealth Foliage Clusters (shrub_01 + fern_02 + grass_medium_01)
            BuildFoliageCluster(envRoot.transform, "Bush_WestInsertion", new Vector3(-16f, 0f, 4f), 2.7f, foliageMat);
            BuildFoliageCluster(envRoot.transform, "Bush_WestFlank", new Vector3(-14f, 0f, 24f), 2.6f, foliageMat);
            BuildFoliageCluster(envRoot.transform, "Bush_MidLeft", new Vector3(-11f, 0f, 44f), 2.5f, foliageMat);
            BuildFoliageCluster(envRoot.transform, "Bush_EastApproach", new Vector3(11f, 0f, 19f), 2.3f, foliageMat);

            // Real 3D Supply Crate Stacks (old_military_crate) around yard + early West insertion ammo box
            BuildSupplyStack(envRoot.transform, "SupplyCrates_Left", new Vector3(-14.5f, 0f, 52f), woodMat, concreteMat);
            BuildSupplyStack(envRoot.transform, "SupplyCrates_Right", new Vector3(12f, 0f, 45.2f), woodMat, concreteMat);
            var westAmmo = PlacePolyHavenProp(envRoot.transform, "ammo_box", "InsertionAmmo_West", new Vector3(-12.2f, 0f, 12.2f), 28f, 0.28f, null, false);
            if (westAmmo != null) westAmmo.AddComponent<AmmoResupplyCrate>().Configure(10, 1, 2.4f);

            // --- Sabotage Gimmick 1: Industrial Crane Gantry + Suspended Real 3D Military Crate ---
            var craneRoot = new GameObject("Gimmick_CraneCargo");
            craneRoot.transform.SetParent(envRoot.transform);
            craneRoot.transform.position = new Vector3(-3f, 0f, 42f);
            CreateStaticBox(craneRoot.transform, "Crane_BasePlinth", new Vector3(-5.2f, 0.35f, 0f), new Vector3(1.8f, 0.7f, 1.8f), concreteMat);
            CreateStaticBox(craneRoot.transform, "Crane_Pillar", new Vector3(-5.2f, 4.9f, 0f), new Vector3(0.62f, 9.6f, 0.62f), craneMat);
            CreateStaticBox(craneRoot.transform, "Crane_Beam", new Vector3(-2.4f, 9.4f, 0f), new Vector3(6.6f, 0.55f, 0.55f), craneMat);
            CreateStaticBox(craneRoot.transform, "Crane_Counterweight", new Vector3(-6.2f, 9.1f, 0f), new Vector3(1.4f, 1.1f, 1.2f), concreteMat);
            var brace = CreateStaticBox(craneRoot.transform, "Crane_Brace", new Vector3(-3.8f, 7.8f, 0f), new Vector3(0.28f, 3.8f, 0.28f), craneMat);
            brace.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);

            var ropeGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ropeGo.name = "Crane_Rope";
            Object.DestroyImmediate(ropeGo.GetComponent<Collider>());
            ropeGo.transform.SetParent(craneRoot.transform, false);
            ropeGo.transform.localPosition = new Vector3(0f, 7.2f, 0f);
            ropeGo.transform.localScale = new Vector3(0.08f, 1.8f, 0.08f);
            ropeGo.GetComponent<Renderer>().sharedMaterial = craneMat;

            var cargoGo = new GameObject("Suspended_CargoCrate");
            cargoGo.transform.SetParent(craneRoot.transform, false);
            cargoGo.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            cargoGo.transform.localScale = Vector3.one;
            var cargoCol = cargoGo.AddComponent<BoxCollider>();
            cargoCol.size = new Vector3(2.6f, 1.1f, 1.9f);
            var cargoVisual = PlacePolyHavenProp(cargoGo.transform, "old_military_crate", "CargoCrate_3D", cargoGo.transform.position, 0f, 0.68f, null, false);
            if (cargoVisual != null)
            {
                cargoVisual.transform.SetParent(cargoGo.transform, false);
                cargoVisual.transform.localPosition = new Vector3(0f, -0.34f, 0f);
            }
            else
            {
                var primCargo = CreateStaticBox(cargoGo.transform, "FallbackCrate", Vector3.zero, new Vector3(2.6f, 1.1f, 1.9f), woodMat);
                Object.DestroyImmediate(primCargo.GetComponent<Collider>());
                CreateStaticBox(primCargo.transform, "Strap_L", new Vector3(-0.36f, 0f, 0f), new Vector3(0.06f, 1.04f, 1.04f), craneMat);
                CreateStaticBox(primCargo.transform, "Strap_R", new Vector3(0.36f, 0f, 0f), new Vector3(0.06f, 1.04f, 1.04f), craneMat);
            }
            var cargoRb = cargoGo.AddComponent<Rigidbody>();
            cargoRb.mass = 1200f;
            cargoRb.isKinematic = true;

            var hookGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hookGo.name = "Crane_CargoHook";
            hookGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            hookGo.transform.SetParent(craneRoot.transform, false);
            hookGo.transform.localPosition = new Vector3(0f, 8.75f, 0f);
            hookGo.transform.localScale = Vector3.one * 0.72f;
            hookGo.GetComponent<Renderer>().sharedMaterial = hookMat;
            hookGo.AddComponent<CargoHookGimmick>().Configure(cargoRb, ropeGo.transform, enemyMask, 4.8f);

            // --- Sabotage Gimmick 2: Bunker Alarm Fuse Box + Conduit Pipe ---
            var alarmRoot = new GameObject("Gimmick_AlarmBox");
            alarmRoot.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            alarmRoot.transform.SetParent(envRoot.transform);
            alarmRoot.transform.position = new Vector3(5.2f, 2.1f, 63.6f);
            alarmRoot.AddComponent<BoxCollider>().size = new Vector3(1.2f, 1.35f, 0.7f);
            var alarmBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            alarmBody.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            alarmBody.transform.SetParent(alarmRoot.transform, false);
            alarmBody.transform.localScale = new Vector3(0.95f, 1.05f, 0.42f);
            alarmBody.GetComponent<Renderer>().sharedMaterial = craneMat;
            var conduit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(conduit.GetComponent<Collider>());
            conduit.transform.SetParent(alarmRoot.transform, false);
            conduit.transform.localPosition = new Vector3(0f, 1.35f, 0.1f);
            conduit.transform.localScale = new Vector3(0.10f, 0.9f, 0.10f);
            conduit.GetComponent<Renderer>().sharedMaterial = craneMat;
            var alarmLamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            alarmLamp.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            alarmLamp.transform.SetParent(alarmRoot.transform, false);
            alarmLamp.transform.localPosition = new Vector3(0f, 0.68f, -0.18f);
            alarmLamp.transform.localScale = Vector3.one * 0.36f;
            alarmLamp.GetComponent<Renderer>().sharedMaterial = hookMat;
            alarmRoot.AddComponent<AlarmBoxGimmick>().Configure(alarmLamp.GetComponent<Renderer>());

            // --- Sabotage Gimmick 3: Chain-Reaction Fuel & Ammo Depot Cluster (3 Barrels + 1 Ammo Crate) ---
            Material scorchMat = LoadMat("Mat_VehicleScorched");
            BuildExplosiveProp(envRoot.transform, "Gimmick_FuelBarrel", new Vector3(9.0f, 0f, 45.5f), 25f, "barrel_03", 0.98f, barrelMat, scorchMat, enemyMask, isAmmoCrate: false, groupId: "FuelDepot", scale: 1.25f);
            BuildExplosiveProp(envRoot.transform, "Gimmick_FuelBarrel_B", new Vector3(10.05f, 0f, 46.15f), 110f, "barrel_03", 0.95f, barrelMat, scorchMat, enemyMask, isAmmoCrate: false, groupId: "FuelDepot", scale: 1.15f);
            BuildExplosiveProp(envRoot.transform, "Gimmick_FuelBarrel_C", new Vector3(9.65f, 0f, 47.05f), 45f, "barrel_03", 0.95f, barrelMat, scorchMat, enemyMask, isAmmoCrate: false, groupId: "FuelDepot", scale: 1.15f);
            BuildExplosiveProp(envRoot.transform, "Gimmick_AmmoCrate_Depot", new Vector3(8.55f, 0f, 46.65f), 18f, "old_military_crate", 0.56f, woodMat, scorchMat, enemyMask, isAmmoCrate: true, groupId: "FuelDepot", scale: 1.35f);
            PlacePolyHavenProp(envRoot.transform, "barrel_03", "FuelBarrel_Prop_C", new Vector3(-12.2f, 0f, 51.6f), 185f, 0.95f, null, false, addBoxCollider: true);
            PlacePolyHavenProp(envRoot.transform, "metal_jerrycan_green", "FuelJerrycan_A", new Vector3(8.35f, 0f, 45.8f), 32f, 0.48f, null, false);
            PlacePolyHavenProp(envRoot.transform, "metal_jerrycan_green", "FuelJerrycan_B", new Vector3(8.62f, 0f, 46.2f), -18f, 0.48f, null, false);

            // --- Sabotage Gimmick 4: Field Radio Generator (Active 15s Sound Masking) ---
            var genRoot = new GameObject("Gimmick_Generator");
            genRoot.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            genRoot.transform.SetParent(envRoot.transform, false);
            genRoot.transform.position = new Vector3(14.2f, 0f, 55.5f);
            genRoot.AddComponent<BoxCollider>().size = new Vector3(1.45f, 1.25f, 1.05f);
            genRoot.AddComponent<SurfaceMaterialTag>().Configure(SurfaceMaterialType.Metal);
            CreateStaticNoCol(genRoot.transform, PrimitiveType.Cube, "Gen_Body", new Vector3(0f, 0.60f, 0f), new Vector3(1.38f, 1.12f, 0.92f), craneMat);
            CreateStaticNoCol(genRoot.transform, PrimitiveType.Cylinder, "Gen_Exhaust", new Vector3(0.45f, 1.35f, 0.2f), new Vector3(0.14f, 0.50f, 0.14f), rifleMat);
            var genLamp = CreateStaticNoCol(genRoot.transform, PrimitiveType.Sphere, "Gen_StatusLamp", new Vector3(-0.35f, 1.22f, -0.35f), Vector3.one * 0.24f, hookMat);
            var genSmoke = new GameObject("Gen_SmokeAnchor").transform;
            genSmoke.SetParent(genRoot.transform, false);
            genSmoke.localPosition = new Vector3(0.45f, 1.65f, 0.2f);
            genRoot.AddComponent<GeneratorSabotageGimmick>().Configure(genLamp.GetComponent<Renderer>(), genSmoke, alarmRoot.GetComponent<AlarmBoxGimmick>());

            // Extraction Zone
            var extractGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            extractGo.name = "ExtractionZone";
            extractGo.transform.SetParent(envRoot.transform);
            extractGo.transform.position = new Vector3(-20f, 0.05f, 2f);
            extractGo.transform.localScale = new Vector3(5.6f, 0.12f, 5.6f);
            extractGo.GetComponent<Renderer>().sharedMaterial = extractMat;
            extractGo.GetComponent<Collider>().isTrigger = true;
            extractGo.AddComponent<ExtractionZone>().Configure(extractGo.GetComponent<Renderer>());

            // 5. Detailed Tactical Enemies (7 active + 2 Recon Crew + 1 Tank Commander)
            var enemiesRoot = new GameObject("Enemies_Stage1");
            var wpRoot = new GameObject("PatrolWaypoints");

            CreateTacticalEnemy(enemiesRoot.transform, "배수로 보초병", EnemyRole.Infantry,
                new Vector3(14f, 0f, 15.5f), 0f, false, false,
                new[] { MakeWp(wpRoot.transform, "Wp_CulvertA", new Vector3(14f, 0f, 15.5f)), MakeWp(wpRoot.transform, "Wp_CulvertB", new Vector3(14f, 0f, 22f)) },
                obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat);

            CreateTacticalEnemy(enemiesRoot.transform, "화물 순찰병 A", EnemyRole.Infantry,
                new Vector3(-3.8f, 0f, 42f), 90f, false, false,
                new[] { MakeWp(wpRoot.transform, "Wp_DockA1", new Vector3(-4.5f, 0f, 42f)), MakeWp(wpRoot.transform, "Wp_DockA2", new Vector3(8.0f, 0f, 44.5f)) },
                obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat);

            CreateTacticalEnemy(enemiesRoot.transform, "화물 순찰병 B", EnemyRole.Infantry,
                new Vector3(-2.0f, 0f, 41.2f), -90f, false, false,
                new[] { MakeWp(wpRoot.transform, "Wp_DockB1", new Vector3(-1.8f, 0f, 41.2f)), MakeWp(wpRoot.transform, "Wp_DockB2", new Vector3(7.4f, 0f, 46.2f)) },
                obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat);

            CreateTacticalEnemy(enemiesRoot.transform, "보급고 경비병", EnemyRole.Infantry,
                new Vector3(8.2f, 0f, 44.4f), 200f, false, false,
                new[] { MakeWp(wpRoot.transform, "Wp_DepotA", new Vector3(8.2f, 0f, 44.4f)), MakeWp(wpRoot.transform, "Wp_DepotB", new Vector3(11.0f, 0f, 47.6f)) },
                obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat);

            CreateTacticalEnemy(enemiesRoot.transform, "무전병", EnemyRole.RadioOperator,
                new Vector3(7.2f, 0f, 48f), 180f, false, false,
                new[] { MakeWp(wpRoot.transform, "Wp_RadioA", new Vector3(7.2f, 0f, 48f)), MakeWp(wpRoot.transform, "Wp_RadioB", new Vector3(4.2f, 0f, 52.5f)) },
                obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat);

            CreateTacticalEnemy(enemiesRoot.transform, "망루 초소병", EnemyRole.WatchtowerSniper,
                new Vector3(20f, 6.3f, 52f), 195f, false, false,
                null, obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat, midVision: 46f);

            CreateTacticalEnemy(enemiesRoot.transform, "지휘 장교 · 철모", EnemyRole.HeavyHelmetGuard,
                new Vector3(0f, 4.4f, 66.8f), 180f, true, true,
                new[] { MakeWp(wpRoot.transform, "Wp_OfficerA", new Vector3(-6.5f, 4.4f, 66.8f)), MakeWp(wpRoot.transform, "Wp_OfficerB", new Vector3(6.5f, 4.4f, 66.8f)) },
                obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat, midVision: 32f);

            // Dismounting Crew & Tank Commander (start inactive inside vehicles)
            EnemyDamageReceiver reconCrewA = CreateTacticalEnemy(enemiesRoot.transform, "정찰차 탑승병 A", EnemyRole.Infantry,
                new Vector3(-4.8f, 0f, 22f), 0f, false, false,
                null, obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat);
            EnemyDamageReceiver reconCrewB = CreateTacticalEnemy(enemiesRoot.transform, "정찰차 탑승병 B", EnemyRole.Infantry,
                new Vector3(-4.8f, 0f, 22f), 0f, false, false,
                null, obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat);
            EnemyDamageReceiver tankCommander = CreateTacticalEnemy(enemiesRoot.transform, "전차장", EnemyRole.HeavyHelmetGuard,
                new Vector3(-9.0f, 2.2f, 56.5f), 180f, false, true,
                null, obstacleMask, enemyMat, radioMat, officerMat, helmetMat, leatherMat, skinMat, rifleMat, woodMat);

            // --- Tactical WW2 Vehicles (Destructible Weak Points!) ---
            BuildReconCar(envRoot.transform, wpRoot.transform, new[] { reconCrewA.gameObject, reconCrewB.gameObject }, enemyMask, scorchMat);
            BuildPanzerTank(envRoot.transform, wpRoot.transform, tankCommander.gameObject, enemyMask, scorchMat);

            // 6. Player Rig (Option A WW2 Humanoid FBX + Rifle IK if present, else verified Soldier.glb WW2 Allied Sniper)
            var playerGo = new GameObject("Player_Agent");
            playerGo.layer = SilenceGunProjectSetup.LayerPlayer;
            playerGo.transform.position = new Vector3(-16f, 0f, 2f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.36f; cc.center = new Vector3(0f, 0.9f, 0f);

            var playerVisual = new GameObject("VisualRoot");
            playerVisual.transform.SetParent(playerGo.transform, false);
            Transform muzzleTransform = null;
            GameObject optionAPlayerPrefab = OptionAAssetPipeline.FindFirstHumanoidCharacterPrefab(OptionAAssetPipeline.AlliedCharsDir);
            RuntimeAnimatorController optionACtrl = optionAPlayerPrefab != null ? OptionAAssetPipeline.BuildOrUpdateControllerForRole(isPlayer: true) : null;
            GameObject soldierPrefab = LoadSoldierGlbPrefab();
            if (optionAPlayerPrefab != null && optionACtrl != null)
            {
                InstantiateOptionAHumanoid(playerGo, playerVisual.transform, optionAPlayerPrefab, optionACtrl, isPlayer: true, isOfficer: false, isRadio: false, woodMat, rifleMat, out muzzleTransform, out _, out _, out _);
            }
            else if (soldierPrefab != null)
            {
                InstantiateRealSoldier(
                    playerGo, playerVisual.transform, soldierPrefab,
                    isPlayer: true, isOfficer: false, isRadio: false,
                    out Transform pHead, out Transform pSpine, out Transform pHandR, out _);

                EquipWW2AlliedSniperGear(playerGo.transform, pHead, pSpine, woodMat, rifleMat, leatherMat, out muzzleTransform);
            }
            else
            {
                var playerAnim = playerGo.AddComponent<ProceduralHumanoidAnimator>();
                muzzleTransform = BuildArticulatedPlayer(playerVisual.transform, playerAnim, playerMat, leatherMat, skinMat, rifleMat, helmetMat, woodMat);
            }

            var eyeAnchor = new GameObject("ScopeEyeAnchor");
            eyeAnchor.transform.SetParent(playerGo.transform, false);
            eyeAnchor.transform.localPosition = new Vector3(0.05f, 1.56f, 0.25f);

            // Main Camera (with URP Post-Processing + FXAA enabled!)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f; cam.farClipPlane = 450f; cam.fieldOfView = 60f;
            var urpCamData = cam.GetUniversalAdditionalCameraData();
            urpCamData.renderPostProcessing = true;
            urpCamData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camGo.AddComponent<AudioListener>();

            var camController = playerGo.AddComponent<TacticalCameraController>();
            camController.Configure(cam, playerGo.transform, eyeAnchor.transform, clipMask);
            var bulletCamDirector = playerGo.AddComponent<BulletCamDirector>();
            bulletCamDirector.Configure(camController);
            var ballistics = playerGo.AddComponent<BallisticsSimulator>();
            var scopeController = playerGo.AddComponent<OpticalScopeController>();
            scopeController.Configure(camController, bulletHitMask);
            var weaponController = playerGo.AddComponent<WeaponController>();
            weaponController.Configure(camController, scopeController, ballistics, bulletCamDirector, muzzleTransform,
                new[] { deLisle, kar98k }, new[] { opticsPart, suppressorPart, barrelPart, stockPart }, bulletHitMask);
            var locomotion = playerGo.AddComponent<SmartStealthLocomotion>();
            locomotion.Configure(camController, playerVisual.transform, coverMask, enemyMask);
            var inputBridge = playerGo.AddComponent<PlayerInputBridge>();
            inputBridge.Configure(locomotion, camController, scopeController, weaponController, bulletCamDirector);

            // 7. Briefing Camera Anchors & Director
            var anchorsRoot = new GameObject("BriefingAnchors");
            Transform ovAnchor = MakeCamAnchor(anchorsRoot.transform, "Cam_Overview", new Vector3(-24f, 24f, -8f), new Vector3(0f, 3.2f, 48f));
            Transform targetAnchor = MakeCamAnchor(anchorsRoot.transform, "Cam_Officer", new Vector3(-6.5f, 9.2f, 52f), new Vector3(0f, 5.2f, 67f));
            Transform alarmAnchor = MakeCamAnchor(anchorsRoot.transform, "Cam_Alarm", new Vector3(10.5f, 5.8f, 51f), new Vector3(5.2f, 2.2f, 63.6f));
            Transform craneAnchor = MakeCamAnchor(anchorsRoot.transform, "Cam_Crane", new Vector3(-11.5f, 9.2f, 31f), new Vector3(-3f, 4.6f, 42f));
            Transform barrelAnchor = MakeCamAnchor(anchorsRoot.transform, "Cam_Barrel", new Vector3(16f, 5.2f, 36f), new Vector3(8.5f, 1.4f, 46f));

            Transform spawnWest = MakeSpawnAnchor(anchorsRoot.transform, "Spawn_West", new Vector3(-16f, 0f, 4f), 22f);
            Transform spawnEast = MakeSpawnAnchor(anchorsRoot.transform, "Spawn_East", new Vector3(14f, 0f, 8f), 0f);

            var briefingDirector = new GameObject("[BriefingDirector]").AddComponent<BriefingDirector>();
            briefingDirector.Configure(briefing, camController, ovAnchor,
                new[]
                {
                    new BriefingCameraAnchor { anchorName = "Cam_Officer", anchorTransform = targetAnchor },
                    new BriefingCameraAnchor { anchorName = "Cam_Alarm", anchorTransform = alarmAnchor },
                    new BriefingCameraAnchor { anchorName = "Cam_Crane", anchorTransform = craneAnchor },
                    new BriefingCameraAnchor { anchorName = "Cam_Barrel", anchorTransform = barrelAnchor }
                },
                new[]
                {
                    new BriefingCameraAnchor { anchorName = "Spawn_West", anchorTransform = spawnWest },
                    new BriefingCameraAnchor { anchorName = "Spawn_East", anchorTransform = spawnEast }
                });

            // EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // In-world 3D Sniper Tactical Route Guide (amber-gold infiltration -> emerald extraction)
            new GameObject("[TacticalRouteGuide]").AddComponent<TacticalRouteGuide>();

            // 8. Play Store Top-Tier Tactical Military UI
            BuildAAATacticalUI(inputBridge, briefingDirector);

            EditorSceneManager.SaveScene(scene, Stage1ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootSceneBuilder.BootScenePath, true),
                new EditorBuildSettingsScene(Stage1ScenePath, true),
                new EditorBuildSettingsScene(Phase1ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            VerifyStage1Quality();
            Debug.Log($"[SILENCE GUN] Stage 1 WW2 Photorealistic Normandy Outpost built at {Stage1ScenePath}");
        }

        private static VolumeProfile CreateOrUpdateDawnPostProcessProfile()
        {
            string path = $"{SettingsDir}/Stage01_DawnPostProcess.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            AddOrGetOverride<Tonemapping>(profile, t => { t.mode.Override(TonemappingMode.ACES); });
            AddOrGetOverride<Bloom>(profile, b =>
            {
                b.threshold.Override(1.65f);
                b.intensity.Override(0.10f);
                b.scatter.Override(0.50f);
                b.clamp.Override(2.5f);
                b.highQualityFiltering.Override(true);
            });
            AddOrGetOverride<ColorAdjustments>(profile, c => { c.postExposure.Override(0.42f); c.contrast.Override(10f); c.saturation.Override(8f); });
            AddOrGetOverride<SplitToning>(profile, s =>
            {
                s.shadows.Override(new Color(0.52f, 0.58f, 0.68f, 1f));
                s.highlights.Override(new Color(0.66f, 0.62f, 0.52f, 1f));
                s.balance.Override(18f);
            });
            AddOrGetOverride<Vignette>(profile, v => { v.intensity.Override(0.10f); v.smoothness.Override(0.45f); });

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void AddOrGetOverride<T>(VolumeProfile profile, System.Action<T> configure) where T : VolumeComponent
        {
            if (!profile.TryGet(out T comp))
            {
                comp = profile.Add<T>(true);
                comp.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(comp, profile);
            }
            comp.active = true;
            configure(comp);
            EditorUtility.SetDirty(comp);
        }

        private static void BuildCommandBunker(Transform parent, Material bunkerMat, Material concreteMat, Material darkMat, Material ironMat, Material warmEmissive, Material sandbagMat)
        {
            var root = new GameObject("Structure_CommandBunker");
            root.transform.SetParent(parent, false);
            CreateCoverBox(root.transform, "Bunker_MainBase", new Vector3(0f, 2.2f, 70f), new Vector3(26f, 4.4f, 12f), bunkerMat);
            CreateCoverBox(root.transform, "Bunker_RoofParapet", new Vector3(0f, 4.9f, 64.4f), new Vector3(26f, 1.0f, 0.8f), concreteMat);
            CreateStaticBox(root.transform, "Bunker_RoofOverhang", new Vector3(0f, 4.35f, 63.7f), new Vector3(26.8f, 0.35f, 1.1f), concreteMat);

            // Recessed dark firing embrasures + angled buttresses
            CreateStaticBox(root.transform, "Embrasure_Left", new Vector3(-7.2f, 2.7f, 63.92f), new Vector3(4.6f, 0.72f, 0.35f), darkMat);
            CreateStaticBox(root.transform, "Embrasure_Right", new Vector3(7.2f, 2.7f, 63.92f), new Vector3(4.6f, 0.72f, 0.35f), darkMat);
            // Real 3D Blast Door (rollershutter_door) + Caged Military Wall Lamps (industrial_wall_lamp)
            var shutter = PlacePolyHavenProp(root.transform, "rollershutter_door", "Bunker_BlastShutter", new Vector3(0f, 0f, 63.84f), 0f, 3.20f, null, false, isolateExactNode: "rollershutter_door");
            if (shutter != null)
            {
                shutter.transform.localScale = new Vector3(2.2f, 1.33f, 1.15f); // ~2.4m wide x 3.2m tall steel blast door
            }
            else
            {
                CreateStaticBox(root.transform, "BlastDoor_Center", new Vector3(0f, 1.6f, 63.90f), new Vector3(2.8f, 3.2f, 0.3f), ironMat);
            }

            if (PlacePolyHavenProp(root.transform, "industrial_wall_lamp", "Bunker_WallLamp_L", new Vector3(-1.85f, 2.55f, 63.80f), 180f, 0.48f, null, false) == null)
                CreateStaticBox(root.transform, "DoorLamp", new Vector3(0f, 3.45f, 63.68f), new Vector3(0.55f, 0.22f, 0.25f), warmEmissive);
            PlacePolyHavenProp(root.transform, "industrial_wall_lamp", "Bunker_WallLamp_R", new Vector3(1.85f, 2.55f, 63.80f), 180f, 0.48f, null, false);

            // Real 3D European industrial facade panels cladding the flat concrete front wall
            string[] facadePanels =
            {
                "wall_window_centered_large_02",
                "wall_window_centered_medium_01",
                "wall_standard_standard_01",
                "wall_door_recessed_large_01",
                "wall_standard_standard_01",
                "wall_window_centered_medium_01",
                "wall_window_centered_large_02"
            };
            for (int i = 0; i < facadePanels.Length; i++)
            {
                float fx = -11.4f + i * 3.8f;
                // Keep central blast door clear on index 3
                if (i == 3) continue;
                PlacePolyHavenProp(root.transform, "modular_factory_facade", $"BunkerFacade_{i}", new Vector3(fx, 0f, 63.88f), 0f, 4.40f, null, false,
                    nonUniformScaleOverride: new Vector3(1.28f, 1.46f, 1.25f), isolateExactNode: facadePanels[i]);
            }

            // Heavy stone/concrete bastion wings anchoring West & East flanks (modular_fort_01)
            PlacePolyHavenProp(root.transform, "modular_fort_01", "BunkerBastion_West", new Vector3(-16.2f, 0f, 69.5f), 0f, 5.40f, null, false,
                nonUniformScaleOverride: new Vector3(0.85f, 0.76f, 0.85f), isolateExactNode: "modular_fort_01_wall_thin_straight_04");
            PlacePolyHavenProp(root.transform, "modular_fort_01", "BunkerBastion_East", new Vector3(16.2f, 0f, 69.5f), 0f, 5.40f, null, false,
                nonUniformScaleOverride: new Vector3(0.85f, 0.76f, 0.85f), isolateExactNode: "modular_fort_01_wall_thin_straight_04");

            // Hide the flat primitive embrasure blocks since real 3D window/door facade now clads the bunker
            var embL = root.transform.Find("Embrasure_Left");
            var embR = root.transform.Find("Embrasure_Right");
            var blastOld = root.transform.Find("BlastDoor_Center");
            if (embL != null) embL.gameObject.SetActive(false);
            if (embR != null) embR.gameObject.SetActive(false);
            if (blastOld != null) blastOld.gameObject.SetActive(false);

            var bunkerLight = new GameObject("Bunker_WarmLight").AddComponent<Light>();
            bunkerLight.transform.SetParent(root.transform, false);
            bunkerLight.transform.position = new Vector3(0f, 3.3f, 62.6f);
            bunkerLight.type = LightType.Point;
            bunkerLight.color = new Color(1f, 0.76f, 0.42f);
            bunkerLight.intensity = 6.5f;
            bunkerLight.range = 14f;

            for (float x = -11f; x <= 11f; x += 22f)
            {
                var butt = CreateStaticBox(root.transform, $"Buttress_{x:F0}", new Vector3(x, 2.1f, 63.4f), new Vector3(1.2f, 4.2f, 1.6f), concreteMat);
                butt.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            }

            // Rooftop Rotating Radar Dish
            var radarBase = new GameObject("Radar_Mount");
            radarBase.transform.SetParent(root.transform, false);
            radarBase.transform.position = new Vector3(-9.5f, 4.4f, 70f);
            CreateStaticBox(radarBase.transform, "Radar_Pedestal", new Vector3(0f, 1.4f, 0f), new Vector3(1.2f, 2.8f, 1.2f), ironMat);
            var spinner = new GameObject("Radar_Spinner");
            spinner.transform.SetParent(radarBase.transform, false);
            spinner.transform.localPosition = new Vector3(0f, 3.1f, 0f);
            spinner.AddComponent<SlowRotator>();
            CreateStaticBox(spinner.transform, "Radar_Bar", new Vector3(0f, 0f, 0.2f), new Vector3(4.8f, 1.1f, 0.22f), ironMat);
            CreateStaticBox(spinner.transform, "Radar_TopFrame", new Vector3(0f, 0.6f, 0.2f), new Vector3(5.0f, 0.16f, 0.35f), concreteMat);

            // Real 3D rooftop sandbag parapet & crates (isolated flat stacks ~0.42m / crates ~0.46m)
            bool placedBags = false;
            for (float x = -6.0f; x <= 6.0f; x += 2.0f)
            {
                if (PlacePolyHavenProp(root.transform, "compost_bags", $"RoofBag_{x:F0}", new Vector3(x, 4.4f, 64.45f), (x * 13f) % 16f - 8f, 0.42f, null, false, overrideMat: sandbagMat) != null)
                    placedBags = true;
            }
            if (!placedBags)
            {
                for (float x = -4.5f; x <= 4.5f; x += 1.5f)
                {
                    var bag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    Object.DestroyImmediate(bag.GetComponent<Collider>());
                    bag.transform.SetParent(root.transform, false);
                    bag.transform.position = new Vector3(x, 5.5f, 64.4f);
                    bag.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                    bag.transform.localScale = new Vector3(0.45f, 0.72f, 0.55f);
                    bag.GetComponent<Renderer>().sharedMaterial = sandbagMat;
                }
            }

            // Bunker concrete road barrier wing walls (~0.95–1.05m) & ammo/wooden military crate props
            PlacePolyHavenProp(root.transform, "concrete_road_barrier", "BunkerBarrier_L", new Vector3(-15.5f, 0f, 63.0f), 12f, 0.95f, null, false, addBoxCollider: true, layer: SilenceGunProjectSetup.LayerCover, isCover: true);
            PlacePolyHavenProp(root.transform, "concrete_road_barrier_02", "BunkerBarrier_R", new Vector3(15.5f, 0f, 63.0f), -12f, 1.05f, null, false, addBoxCollider: true, layer: SilenceGunProjectSetup.LayerCover, isCover: true);
            PlacePolyHavenProp(root.transform, "wooden_military_crate", "BunkerRoofCrate_L", new Vector3(-8.8f, 4.4f, 66.2f), 18f, 0.50f, null, false, addBoxCollider: true);
            PlacePolyHavenProp(root.transform, "old_military_crate", "BunkerRoofCrate_R", new Vector3(9.4f, 4.4f, 66.4f), -12f, 0.46f, null, false, addBoxCollider: true);
            var bunkerAmmoA = PlacePolyHavenProp(root.transform, "ammo_box", "BunkerDoor_AmmoA", new Vector3(-2.6f, 0f, 63.2f), 15f, 0.26f, null, false);
            if (bunkerAmmoA != null) bunkerAmmoA.AddComponent<AmmoResupplyCrate>().Configure(10, 1, 2.4f);
            PlacePolyHavenProp(root.transform, "ammo_box", "BunkerDoor_AmmoB", new Vector3(-2.3f, 0f, 63.0f), -22f, 0.26f, null, false);
            PlacePolyHavenProp(root.transform, "metal_jerrycan_green", "BunkerDoor_Jerrycan", new Vector3(2.4f, 0f, 63.1f), -14f, 0.48f, null, false);
        }

        private static void BuildSandbagWall(Transform parent, string name, Vector3 baseCenter, float width, Material sandbagMat, bool addBarrierFlank = false)
        {
            var root = new GameObject(name);
            root.layer = SilenceGunProjectSetup.LayerCover;
            root.transform.SetParent(parent, false);
            root.transform.position = baseCenter;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.58f, 0f);
            col.size = new Vector3(width, 1.16f, 0.85f);
            root.AddComponent<CoverSurface>();

            int segs = Mathf.Max(3, Mathf.RoundToInt(width / 1.15f));
            bool usedRealBags = false;
            for (int r = 0; r < 2; r++)
            {
                float y = r * 0.42f;
                for (int c = 0; c < segs; c++)
                {
                    float x = Mathf.Lerp(-width * 0.40f, width * 0.40f, segs > 1 ? c / (float)(segs - 1) : 0.5f);
                    Vector3 wp = baseCenter + new Vector3(x, y, (r % 2 == 0 ? 0.04f : -0.04f));
                    if (PlacePolyHavenProp(root.transform, "compost_bags", $"Sandbag_{r}_{c}", wp, (c * 17 + r * 9) % 14 - 7f, 0.42f, null, false, overrideMat: sandbagMat) != null)
                        usedRealBags = true;
                }
            }

            if (addBarrierFlank)
            {
                PlacePolyHavenProp(root.transform, "concrete_road_barrier", $"{name}_Barrier", baseCenter + new Vector3(width * 0.52f, 0f, -0.35f), 8f, 0.95f, null, false);
            }

            if (!usedRealBags)
            {
                int rows = 3;
                int cols = Mathf.Max(3, Mathf.RoundToInt(width / 0.95f));
                for (int r = 0; r < rows; r++)
                {
                    float y = 0.22f + r * 0.40f;
                    float rowOffset = (r % 2 == 1) ? 0.42f : 0f;
                    for (int c = 0; c < cols; c++)
                    {
                        float x = -width * 0.5f + 0.5f + c * (width / cols) + rowOffset * 0.22f;
                        var bag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                        Object.DestroyImmediate(bag.GetComponent<Collider>());
                        bag.transform.SetParent(root.transform, false);
                        bag.transform.localPosition = new Vector3(Mathf.Clamp(x, -width * 0.45f, width * 0.45f), y, (r % 2 == 0 ? 0.04f : -0.04f));
                        bag.transform.localRotation = Quaternion.Euler(0f, (c * 11 + r * 7) % 10 - 5f, 90f);
                        bag.transform.localScale = new Vector3(0.46f, 0.56f, 0.62f);
                        bag.GetComponent<Renderer>().sharedMaterial = sandbagMat;
                    }
                }
            }
        }

        private static void BuildWatchtower(Transform parent, Vector3 pos, Material ironMat, Material woodMat, Material warmEmissive)
        {
            var t = new GameObject("Watchtower_East").transform;
            t.SetParent(parent, false);
            t.position = pos;
            CreateStaticBox(t, "Leg_1", new Vector3(-2.1f, 3.0f, -2.1f), new Vector3(0.40f, 6.2f, 0.40f), woodMat);
            CreateStaticBox(t, "Leg_2", new Vector3(2.1f, 3.0f, -2.1f), new Vector3(0.40f, 6.2f, 0.40f), woodMat);
            CreateStaticBox(t, "Leg_3", new Vector3(-2.1f, 3.0f, 2.1f), new Vector3(0.40f, 6.2f, 0.40f), woodMat);
            CreateStaticBox(t, "Leg_4", new Vector3(2.1f, 3.0f, 2.1f), new Vector3(0.40f, 6.2f, 0.40f), woodMat);
            CreateStaticBox(t, "CrossBeam_F", new Vector3(0f, 3.0f, -2.1f), new Vector3(4.5f, 0.24f, 0.22f), woodMat);
            CreateStaticBox(t, "CrossBeam_B", new Vector3(0f, 3.0f, 2.1f), new Vector3(4.5f, 0.24f, 0.22f), woodMat);
            CreateCoverBox(t, "Tower_Platform", new Vector3(0f, 6.1f, 0f), new Vector3(5.2f, 0.42f, 5.2f), woodMat);
            CreateCoverBox(t, "Tower_RailFront", new Vector3(0f, 6.85f, -2.4f), new Vector3(5.2f, 1.1f, 0.3f), woodMat);
            // Roof canopy
            CreateStaticBox(t, "Roof_Post_L", new Vector3(-2.2f, 7.9f, -2.2f), new Vector3(0.24f, 3.4f, 0.24f), woodMat);
            CreateStaticBox(t, "Roof_Post_R", new Vector3(2.2f, 7.9f, -2.2f), new Vector3(0.24f, 3.4f, 0.24f), woodMat);
            CreateStaticBox(t, "Roof_Post_BL", new Vector3(-2.2f, 7.9f, 2.2f), new Vector3(0.24f, 3.4f, 0.24f), woodMat);
            CreateStaticBox(t, "Roof_Post_BR", new Vector3(2.2f, 7.9f, 2.2f), new Vector3(0.24f, 3.4f, 0.24f), woodMat);
            CreateStaticBox(t, "Roof_Slab", new Vector3(0f, 9.6f, 0f), new Vector3(6.2f, 0.28f, 6.2f), ironMat);
            CreateStaticBox(t, "Searchlight_Housing", new Vector3(-1.4f, 7.5f, -2.5f), new Vector3(0.55f, 0.48f, 0.55f), warmEmissive);

            // Diagonal structural X-bracing & rooftop ammo crate
            var xBraceA = CreateStaticBox(t, "XBrace_F1", new Vector3(0f, 3.0f, -2.1f), new Vector3(0.18f, 6.4f, 0.16f), woodMat);
            xBraceA.transform.localRotation = Quaternion.Euler(0f, 0f, 36f);
            var xBraceB = CreateStaticBox(t, "XBrace_F2", new Vector3(0f, 3.0f, -2.1f), new Vector3(0.18f, 6.4f, 0.16f), woodMat);
            xBraceB.transform.localRotation = Quaternion.Euler(0f, 0f, -36f);
            PlacePolyHavenProp(t, "old_military_crate", "TowerCrate", pos + new Vector3(1.5f, 6.31f, -1.2f), 14f, 0.46f, null, false);

            // Climbable Wooden Ladder on West face of Watchtower
            var ladRoot = new GameObject("Watchtower_Ladder");
            ladRoot.transform.SetParent(t, false);
            ladRoot.transform.localPosition = new Vector3(-2.55f, 0f, 0f);
            CreateStaticNoCol(ladRoot.transform, PrimitiveType.Cube, "Rail_L", new Vector3(0f, 3.16f, -0.32f), new Vector3(0.10f, 6.4f, 0.10f), woodMat);
            CreateStaticNoCol(ladRoot.transform, PrimitiveType.Cube, "Rail_R", new Vector3(0f, 3.16f,  0.32f), new Vector3(0.10f, 6.4f, 0.10f), woodMat);
            for (int r = 0; r < 14; r++)
            {
                float ry = 0.42f + r * 0.44f;
                CreateStaticNoCol(ladRoot.transform, PrimitiveType.Cube, $"Rung_{r:00}", new Vector3(0f, ry, 0f), new Vector3(0.08f, 0.06f, 0.62f), woodMat);
            }
            Vector3 wBot = pos + new Vector3(-3.35f, 0f, 0f);
            Vector3 wTop = pos + new Vector3(-1.35f, 6.32f, 0f);
            var botTrig = new GameObject("Ladder_BottomTrigger");
            botTrig.transform.SetParent(ladRoot.transform, false);
            botTrig.transform.position = wBot + Vector3.up * 0.9f;
            var bc = botTrig.AddComponent<SphereCollider>(); bc.isTrigger = true; bc.radius = 2.1f;
            botTrig.AddComponent<LadderClimbZone>().Configure(wBot, wTop, topExit: false, radius: 2.6f);

            var topTrig = new GameObject("Ladder_TopTrigger");
            topTrig.transform.SetParent(ladRoot.transform, false);
            topTrig.transform.position = wTop + Vector3.up * 0.9f;
            var tc = topTrig.AddComponent<SphereCollider>(); tc.isTrigger = true; tc.radius = 2.0f;
            topTrig.AddComponent<LadderClimbZone>().Configure(wBot, wTop, topExit: true, radius: 2.5f);

            var spot = new GameObject("Tower_Searchlight").AddComponent<Light>();
            spot.transform.SetParent(t, false);
            spot.transform.localPosition = new Vector3(-1.4f, 7.4f, -2.6f);
            spot.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, 38f) - (pos + new Vector3(-1.4f, 7.4f, -2.6f)));
            spot.type = LightType.Spot;
            spot.spotAngle = 46f;
            spot.range = 36f;
            spot.intensity = 10f;
            spot.color = new Color(1.0f, 0.88f, 0.64f);
        }

        private static void BuildFoliageCluster(Transform parent, string name, Vector3 pos, float radius, Material foliageMat)
        {
            var root = new GameObject(name);
            root.layer = SilenceGunProjectSetup.LayerStealthZone;
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            var trig = root.AddComponent<SphereCollider>();
            trig.isTrigger = true;
            trig.center = new Vector3(0f, 0.85f, 0f);
            trig.radius = radius;
            root.AddComponent<StealthFoliageZone>();

            bool placedReal = false;
            // shrub_01 native size is (2.59m x 0.40m x 0.22m); scale (0.85, 2.25, 2.6) => ~2.2m wide x 0.90m waist-high x 0.57m thick!
            Vector3[] shrubOffsets =
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(-radius * 0.34f, 0f, 0.22f),
                new Vector3(radius * 0.32f, 0f, -0.26f)
            };
            Vector3 shrubScale = new Vector3(0.85f, 2.25f, 2.60f);
            for (int i = 0; i < shrubOffsets.Length; i++)
            {
                if (PlacePolyHavenProp(root.transform, "shrub_01", $"Shrub_{i}", pos + shrubOffsets[i], i * 62f + pos.z * 7f, 0.90f, null, false, nonUniformScaleOverride: shrubScale) != null)
                    placedReal = true;
            }
            for (int f = 0; f < 3; f++)
            {
                float ang = f * 120f * Mathf.Deg2Rad + 0.4f;
                Vector3 fp = pos + new Vector3(Mathf.Cos(ang) * radius * 0.56f, 0f, Mathf.Sin(ang) * radius * 0.56f);
                PlacePolyHavenProp(root.transform, "fern_02", $"Fern_{f}", fp, f * 73f + 22f, 0.48f + (f % 2) * 0.10f, null, false);
            }
            for (int g = 0; g < 3; g++)
            {
                float ang = g * 120f * Mathf.Deg2Rad;
                Vector3 gp = pos + new Vector3(Mathf.Cos(ang) * radius * 0.72f, 0f, Mathf.Sin(ang) * radius * 0.72f);
                PlacePolyHavenProp(root.transform, "grass_medium_01", $"Grass_{g}", gp, g * 61f, 0.32f, null, false);
            }

            if (!placedReal)
            {
                Vector3[] offsets =
                {
                    new Vector3(0f, 0.85f, 0f),
                    new Vector3(-radius * 0.42f, 0.65f, 0.25f),
                    new Vector3(radius * 0.45f, 0.72f, -0.2f),
                    new Vector3(0.1f, 0.68f, radius * 0.44f)
                };
                float[] scales = { 2.0f, 1.55f, 1.65f, 1.50f };
                for (int i = 0; i < offsets.Length; i++)
                {
                    var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.DestroyImmediate(puff.GetComponent<Collider>());
                    puff.transform.SetParent(root.transform, false);
                    puff.transform.localPosition = offsets[i];
                    puff.transform.localScale = new Vector3(scales[i], scales[i] * 0.72f, scales[i] * 0.94f);
                    puff.GetComponent<Renderer>().sharedMaterial = foliageMat;
                }
            }
        }

        private static void BuildSupplyStack(Transform parent, string name, Vector3 pos, Material woodMat, Material concreteMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            var cA = PlacePolyHavenProp(root, "wooden_military_crate", "Crate_A", pos, 6f, 0.54f, null, false, addBoxCollider: true, layer: SilenceGunProjectSetup.LayerCover, isCover: true);
            var cB = PlacePolyHavenProp(root, "old_military_crate", "Crate_B", pos + new Vector3(1.55f, 0f, 0.24f), -18f, 0.46f, null, false, addBoxCollider: true, layer: SilenceGunProjectSetup.LayerCover, isCover: true);
            var cC = PlacePolyHavenProp(root, "old_military_crate", "Crate_Top", pos + new Vector3(0.10f, 0.54f, 0.04f), 28f, 0.44f, null, false, addBoxCollider: true);
            var stackAmmoA = PlacePolyHavenProp(root, "ammo_box", "StackAmmo_A", pos + new Vector3(0.85f, 0f, -0.55f), 22f, 0.26f, null, false);
            if (stackAmmoA != null) stackAmmoA.AddComponent<AmmoResupplyCrate>().Configure(10, 1, 2.4f);
            PlacePolyHavenProp(root, "metal_jerrycan_green", "StackJerrycan_A", pos + new Vector3(-0.92f, 0f, 0.18f), 12f, 0.48f, null, false);

            if (cA == null && cB == null && cC == null)
            {
                CreateCoverBox(root, "Crate_A", new Vector3(0f, 0.65f, 0f), new Vector3(1.8f, 1.3f, 1.4f), woodMat);
                CreateCoverBox(root, "Crate_B", new Vector3(1.9f, 0.55f, 0.25f), new Vector3(1.3f, 1.1f, 1.2f), woodMat);
                CreateStaticBox(root, "Pallet_Top", new Vector3(0.1f, 1.65f, 0.05f), new Vector3(1.1f, 0.7f, 1.0f), concreteMat);
            }
        }

        private static Transform BuildBoltActionRifle(Transform parent, Material woodMat, Material metalMat)
        {
            CreateStaticBox(parent, "WoodStock", new Vector3(0f, -0.02f, 0.04f), new Vector3(0.06f, 0.085f, 0.62f), woodMat);
            CreateStaticBox(parent, "Receiver", new Vector3(0f, 0.025f, 0.12f), new Vector3(0.055f, 0.055f, 0.22f), metalMat);
            var barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(barrel.GetComponent<Collider>());
            barrel.transform.SetParent(parent, false);
            barrel.transform.localPosition = new Vector3(0f, 0.03f, 0.44f);
            barrel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            barrel.transform.localScale = new Vector3(0.032f, 0.26f, 0.032f);
            barrel.GetComponent<Renderer>().sharedMaterial = metalMat;

            var suppressor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(suppressor.GetComponent<Collider>());
            suppressor.transform.SetParent(parent, false);
            suppressor.transform.localPosition = new Vector3(0f, 0.03f, 0.72f);
            suppressor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            suppressor.transform.localScale = new Vector3(0.062f, 0.18f, 0.062f);
            suppressor.GetComponent<Renderer>().sharedMaterial = metalMat;

            var scope = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(scope.GetComponent<Collider>());
            scope.transform.SetParent(parent, false);
            scope.transform.localPosition = new Vector3(0f, 0.095f, 0.08f);
            scope.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            scope.transform.localScale = new Vector3(0.042f, 0.16f, 0.042f);
            scope.GetComponent<Renderer>().sharedMaterial = metalMat;

            var muzzle = new GameObject("MuzzleSocket").transform;
            muzzle.SetParent(parent, false);
            muzzle.localPosition = new Vector3(0f, 0.03f, 0.90f);
            return muzzle;
        }

        private static Transform BuildArticulatedPlayer(Transform visRoot, ProceduralHumanoidAnimator anim, Material uniformMat, Material leatherMat, Material skinMat, Material rifleMat, Material helmetMat, Material woodMat)
        {
            var pelvis = new GameObject("PelvisPivot").transform;
            pelvis.SetParent(visRoot, false);
            pelvis.localPosition = new Vector3(0f, 0.88f, 0f);
            CreateStaticNoCol(pelvis, PrimitiveType.Cube, "PelvisMesh", new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.16f, 0.24f), uniformMat);

            var spine = new GameObject("SpinePivot").transform;
            spine.SetParent(pelvis, false);
            spine.localPosition = new Vector3(0f, 0.06f, 0f);

            var torso = CreateStaticNoCol(spine, PrimitiveType.Cube, "Tunic", new Vector3(0f, 0.28f, 0f), new Vector3(0.42f, 0.52f, 0.26f), uniformMat);
            CreateStaticNoCol(torso.transform, PrimitiveType.Cube, "Belt", new Vector3(0f, -0.34f, 0f), new Vector3(1.06f, 0.16f, 1.10f), leatherMat);
            CreateStaticNoCol(torso.transform, PrimitiveType.Cube, "Pouch_L", new Vector3(-0.28f, -0.30f, 0.56f), new Vector3(0.28f, 0.24f, 0.22f), leatherMat);
            CreateStaticNoCol(torso.transform, PrimitiveType.Cube, "Pouch_R", new Vector3(0.28f, -0.30f, 0.56f), new Vector3(0.28f, 0.24f, 0.22f), leatherMat);
            CreateStaticNoCol(torso.transform, PrimitiveType.Cube, "Pack", new Vector3(0f, 0.04f, -0.68f), new Vector3(0.68f, 0.72f, 0.42f), leatherMat);

            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(spine, false);
            headPivot.localPosition = new Vector3(0f, 0.56f, 0f);
            var head = CreateStaticNoCol(headPivot, PrimitiveType.Sphere, "Head", new Vector3(0f, 0.14f, 0f), new Vector3(0.24f, 0.27f, 0.24f), skinMat);
            var dome = CreateStaticNoCol(head.transform, PrimitiveType.Sphere, "Helmet", new Vector3(0f, 0.26f, 0f), new Vector3(1.18f, 0.74f, 1.18f), helmetMat);
            dome.transform.localRotation = Quaternion.identity;

            // Articulated Arms (Shoulder -> UpperArm -> Elbow -> Forearm)
            Transform shL = CreateArmChainNoCol(spine, "L", new Vector3(-0.27f, 0.46f, 0f), uniformMat, skinMat, out Transform elL);
            Transform shR = CreateArmChainNoCol(spine, "R", new Vector3(0.27f, 0.46f, 0f), uniformMat, skinMat, out Transform elR);

            // Rifle mounted on Spine so it breathes and moves naturally with upper body
            var riflePivot = new GameObject("SuppressedRifle_Mount").transform;
            riflePivot.SetParent(spine, false);
            riflePivot.localPosition = new Vector3(0.20f, 0.26f, 0.28f);
            Transform muzzle = BuildBoltActionRifle(riflePivot, woodMat, rifleMat);

            // Articulated Legs (Hip -> Thigh -> Knee -> Shin + Leather Boot)
            Transform hipL = CreateLegChainNoCol(pelvis, "L", new Vector3(-0.11f, -0.02f, 0f), uniformMat, leatherMat, out Transform kneeL);
            Transform hipR = CreateLegChainNoCol(pelvis, "R", new Vector3(0.11f, -0.02f, 0f), uniformMat, leatherMat, out Transform kneeR);

            anim.Configure(pelvis, spine, headPivot, hipL, kneeL, hipR, kneeR, shL, elL, shR, elR, riflePivot, player: true);
            return muzzle;
        }

        private static GameObject CreateStaticNoCol(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Transform CreateArmChainNoCol(Transform spine, string side, Vector3 localPos, Material uniformMat, Material skinMat, out Transform elbow)
        {
            var shoulder = new GameObject($"Shoulder_{side}").transform;
            shoulder.SetParent(spine, false);
            shoulder.localPosition = localPos;
            CreateStaticNoCol(shoulder, PrimitiveType.Capsule, $"UpperArm_{side}", new Vector3(0f, -0.15f, 0f), new Vector3(0.12f, 0.17f, 0.12f), uniformMat);

            elbow = new GameObject($"Elbow_{side}").transform;
            elbow.SetParent(shoulder, false);
            elbow.localPosition = new Vector3(0f, -0.29f, 0f);
            CreateStaticNoCol(elbow, PrimitiveType.Capsule, $"Forearm_{side}", new Vector3(0f, -0.13f, 0f), new Vector3(0.10f, 0.15f, 0.10f), uniformMat);
            CreateStaticNoCol(elbow, PrimitiveType.Sphere, $"Hand_{side}", new Vector3(0f, -0.27f, 0f), new Vector3(0.09f, 0.09f, 0.09f), skinMat);
            return shoulder;
        }

        private static Transform CreateLegChainNoCol(Transform pelvis, string side, Vector3 localPos, Material uniformMat, Material bootMat, out Transform knee)
        {
            var hip = new GameObject($"Hip_{side}").transform;
            hip.SetParent(pelvis, false);
            hip.localPosition = localPos;
            CreateStaticNoCol(hip, PrimitiveType.Capsule, $"Thigh_{side}", new Vector3(0f, -0.21f, 0f), new Vector3(0.16f, 0.23f, 0.16f), uniformMat);

            knee = new GameObject($"Knee_{side}").transform;
            knee.SetParent(hip, false);
            knee.localPosition = new Vector3(0f, -0.43f, 0f);
            CreateStaticNoCol(knee, PrimitiveType.Capsule, $"Shin_{side}", new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.21f, 0.13f), uniformMat);
            CreateStaticNoCol(knee, PrimitiveType.Cube, $"Boot_{side}", new Vector3(0f, -0.39f, 0.06f), new Vector3(0.13f, 0.11f, 0.24f), bootMat);
            return hip;
        }

        private static void BuildAAATacticalUI(PlayerInputBridge bridge, BriefingDirector briefingDirector)
        {
            Sprite panelChamfered = TacticalUISpriteFactory.LoadSprite("UI_PanelChamfered.png");
            Sprite panelGold = TacticalUISpriteFactory.LoadSprite("UI_PanelGoldHeader.png");
            Sprite pillSprite = TacticalUISpriteFactory.LoadSprite("UI_PillBadge.png");
            Sprite circleBtn = TacticalUISpriteFactory.LoadSprite("UI_CircleActionBtn.png");
            Sprite ringGauge = TacticalUISpriteFactory.LoadSprite("UI_CircleRingGauge.png");
            Sprite iconScope = TacticalUISpriteFactory.LoadSprite("UI_Icon_Scope.png");
            Sprite iconBullet = TacticalUISpriteFactory.LoadSprite("UI_Icon_Bullet.png");
            Sprite iconBreath = TacticalUISpriteFactory.LoadSprite("UI_Icon_Breath.png");
            Sprite iconDagger = TacticalUISpriteFactory.LoadSprite("UI_Icon_Dagger.png");
            Sprite iconSwap = TacticalUISpriteFactory.LoadSprite("UI_Icon_Swap.png");
            Sprite hitMarkerSpr = TacticalUISpriteFactory.LoadSprite("UI_HitMarker.png");
            Sprite dmgVignetteSpr = TacticalUISpriteFactory.LoadSprite("UI_DamageVignette.png");
            Sprite detectArcSpr = TacticalUISpriteFactory.LoadSprite("UI_DetectionArc.png");
            Sprite mapBlueprint = TacticalUISpriteFactory.LoadSprite("UI_BriefingMap_Normandy.png");
            Sprite stampSprite = TacticalUISpriteFactory.LoadSprite("UI_SecretStamp.png");

            var canvasGo = new GameObject("HUD_Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var safeArea = CreateRect("SafeArea", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            Font font = UIFontHelper.GetDefaultFont();

            // Fullscreen Combat Feedback Layer (Hit Marker / Red Damage Vignette / Stealth Threat Arc)
            var dmgVigImg = CreateRect("DamageVignette", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            dmgVigImg.sprite = dmgVignetteSpr; dmgVigImg.raycastTarget = false; dmgVigImg.transform.SetAsFirstSibling();

            var arcPivot = CreateRect("ThreatArcPivot", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 360f));
            var arcImg = arcPivot.gameObject.AddComponent<Image>();
            arcImg.sprite = detectArcSpr; arcImg.raycastTarget = false;

            var hitMarkerImg = CreateRect("HitMarker", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76f, 76f)).gameObject.AddComponent<Image>();
            hitMarkerImg.sprite = hitMarkerSpr; hitMarkerImg.raycastTarget = false;

            canvasGo.AddComponent<CombatFeedbackUI>().WireReferences(hitMarkerImg, dmgVigImg, arcPivot, arcImg);

            // --- TPS Panel ---
            var tpsPanel = CreateRect("TPS_Panel", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var joyZone = CreateRect("JoystickZone", tpsPanel.transform, new Vector2(0f, 0f), new Vector2(0.45f, 0.78f), Vector2.zero, Vector2.zero);
            joyZone.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            var joyBase = CreateRect("JoyBase", joyZone, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 180f));
            var jbImg = joyBase.gameObject.AddComponent<Image>(); jbImg.sprite = ringGauge; jbImg.color = new Color(0.95f, 0.90f, 0.72f, 0.48f); jbImg.raycastTarget = false;
            var joyHandle = CreateRect("JoyHandle", joyBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 82f));
            var jhImg = joyHandle.gameObject.AddComponent<Image>(); jhImg.sprite = circleBtn; jhImg.color = new Color(0.98f, 0.85f, 0.42f, 0.86f); jhImg.raycastTarget = false;
            joyZone.gameObject.AddComponent<VirtualJoystickUI>().Configure(bridge, joyBase, joyHandle);

            var tpsLook = CreateRect("TPS_LookPad", tpsPanel.transform, new Vector2(0.45f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            tpsLook.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            tpsLook.gameObject.AddComponent<TouchLookPadUI>().Configure(bridge);

            // Top-Left Tactical Radar Minimap (184x184 circular heading-up radar with vision cones)
            var radarRt = CreateRect("TacticalRadar", tpsPanel.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(114f, -112f), new Vector2(184f, 184f));
            var radarBg = radarRt.gameObject.AddComponent<Image>(); radarBg.raycastTarget = false;
            radarRt.gameObject.AddComponent<TacticalRadarUI>();

            // Stealth Posture Pill neatly right of Radar
            var posturePill = CreateSlicedPanel("PosturePill", tpsPanel.transform, pillSprite, new Color(0.08f, 0.11f, 0.09f, 0.88f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(332f, -44f), new Vector2(220f, 46f));
            Text postureTxt = CreateText("PostureText", posturePill, font, "○ 노출 상태", 21, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);

            // Top-Right Weapon Card (with bullet pips & reserve)
            var weaponCard = CreateSlicedPanel("WeaponCard", tpsPanel.transform, panelChamfered, Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-242f, -46f), new Vector2(440f, 58f));
            Text weaponBadge = CreateText("WeaponBadge", weaponCard, font, "De Lisle  ▮▮▮▮▮  5/20", 20, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.98f, 0.88f, 0.56f));

            // Top-Right Compact Utility Row: Camera Wide/Standard, Shoulder Swap, Weapon Switch
            Button camPresetBtn = CreateSlicedButton("CamPresetBtn", tpsPanel.transform, pillSprite, font, "표준", 18,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-345f, -114f), new Vector2(106f, 46f), new Color(0.18f, 0.24f, 0.26f, 0.90f));
            Text camPresetTxt = camPresetBtn.GetComponentInChildren<Text>();
            Button shoulderBtn = CreateSlicedButton("ShoulderSwapBtn", tpsPanel.transform, pillSprite, font, "시점 전환", 18,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-224f, -114f), new Vector2(118f, 46f), new Color(0.18f, 0.24f, 0.26f, 0.90f));
            Button switchBtn = CreateCircleIconButton("SwitchWeaponBtn", tpsPanel.transform, circleBtn, iconSwap, font, "교체",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-88f, -124f), 92f, new Color(0.20f, 0.24f, 0.26f, 0.90f));

            // Bottom-Right Tactical Action Arc (zero overlap!)
            Button scopeBtn = CreateCircleIconButton("ScopeButton", tpsPanel.transform, circleBtn, iconScope, font, "조준",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-132f, 134f), 152f, new Color(0.24f, 0.42f, 0.28f, 0.96f));
            Button reloadBtn = CreateSlicedButton("ReloadButton", tpsPanel.transform, pillSprite, font, "재장전", 19,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-132f, 252f), new Vector2(138f, 52f), new Color(0.32f, 0.30f, 0.18f, 0.94f));
            Button crouchBtn = CreateSlicedButton("CrouchButton", tpsPanel.transform, pillSprite, font, "웅크리기", 19,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-312f, 76f), new Vector2(142f, 54f), new Color(0.20f, 0.28f, 0.24f, 0.92f));
            Text crouchTxt = crouchBtn.GetComponentInChildren<Text>();
            Button proneBtn = CreateSlicedButton("ProneButton", tpsPanel.transform, pillSprite, font, "포복", 19,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-468f, 76f), new Vector2(138f, 54f), new Color(0.18f, 0.26f, 0.20f, 0.92f));
            Text proneTxt = proneBtn.GetComponentInChildren<Text>();
            Button stoneBtn = CreateSlicedButton("StoneButton", tpsPanel.transform, pillSprite, font, "돌멩이", 19,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-312f, 148f), new Vector2(142f, 52f), new Color(0.28f, 0.26f, 0.22f, 0.92f));
            Text stoneTxt = stoneBtn.GetComponentInChildren<Text>();
            Button bandageBtn = CreateSlicedButton("BandageButton", tpsPanel.transform, pillSprite, font, "붕대 2", 19,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-468f, 148f), new Vector2(138f, 52f), new Color(0.20f, 0.34f, 0.30f, 0.92f));
            Text bandageTxt = bandageBtn.GetComponentInChildren<Text>();
            Button assassinateBtn = CreateCircleIconButton("AssassinateButton", tpsPanel.transform, circleBtn, iconDagger, font, "암살",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-312f, 258f), 124f, new Color(0.76f, 0.18f, 0.14f, 0.96f));
            Text assassinateTxt = assassinateBtn.GetComponentInChildren<Text>();

            Button contextBtn = CreateSlicedButton("ContextActionBtn", tpsPanel.transform, pillSprite, font, "[행동]", 20,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 248f), new Vector2(310f, 58f), new Color(0.76f, 0.56f, 0.14f, 0.95f));
            Text contextTxt = contextBtn.GetComponentInChildren<Text>();
            contextBtn.gameObject.SetActive(false);

            Button routeToggleBtn = CreateSlicedButton("RouteToggleBtn", tpsPanel.transform, pillSprite, font, "▸ 경로 ON", 18,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(332f, -98f), new Vector2(156f, 42f), new Color(0.28f, 0.30f, 0.14f, 0.92f));
            Text routeToggleTxt = routeToggleBtn.GetComponentInChildren<Text>();
            Image routeToggleImg = routeToggleBtn.GetComponent<Image>();

            Button resetBtn = CreateSlicedButton("ResetDummiesBtn", tpsPanel.transform, pillSprite, font, "재시작", 19,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(332f, -152f), new Vector2(138f, 42f), new Color(0.18f, 0.20f, 0.20f, 0.85f));
            resetBtn.onClick.AddListener(() => MissionStageManager.Instance?.RestartCurrentStage());

            // Shared Reload Progress Bar (bottom-center, visible while reloading)
            var reloadBarRoot = CreateSlicedPanel("ReloadBarRoot", safeArea, pillSprite, new Color(0.06f, 0.08f, 0.07f, 0.90f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 198f), new Vector2(340f, 38f)).gameObject;
            var reloadBarFill = CreateRect("ReloadFill", reloadBarRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-10f, -8f)).gameObject.AddComponent<Image>();
            reloadBarFill.color = new Color(0.98f, 0.78f, 0.24f); reloadBarFill.type = Image.Type.Filled; reloadBarFill.fillMethod = Image.FillMethod.Horizontal; reloadBarFill.raycastTarget = false;
            Text reloadBarTxt = CreateText("ReloadText", reloadBarRoot.transform, font, "재장전 중...", 18, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            reloadBarTxt.raycastTarget = false;

            // Shared Sound Masking Banner (top-center during bomber flyover!)
            var maskBannerRoot = CreateSlicedPanel("SoundMaskBanner", safeArea, pillSprite, new Color(0.18f, 0.34f, 0.16f, 0.92f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(560f, 44f)).gameObject;
            Text maskBannerTxt = CreateText("SoundMaskText", maskBannerRoot.transform, font, "✈ 폭격기 굉음 마스킹!", 20, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.95f, 1f, 0.72f));
            maskBannerTxt.raycastTarget = false;

            // --- Optical Scope Panel (Perfect 1:1 Circular Lens + Pinch-to-Zoom + +/- Zoom Buttons + Angle Gauge!) ---
            var scopePanel = CreateRect("Scope_Panel", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var scopeLook = CreateRect("ScopeLookPad", scopePanel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            scopeLook.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            scopeLook.gameObject.AddComponent<TouchLookPadUI>().Configure(bridge, allowPinchZoom: true);

            // 1:1 Square Lens Housing (never stretched to oval on 16:9 / 20:9 phones!)
            var lensSquare = CreateRect("ScopeLensSquare", scopePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            lensSquare.anchorMin = new Vector2(0.5f, 0f);
            lensSquare.anchorMax = new Vector2(0.5f, 1f);
            lensSquare.sizeDelta = Vector2.zero;
            var lensFitter = lensSquare.gameObject.AddComponent<AspectRatioFitter>();
            lensFitter.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            lensFitter.aspectRatio = 1f;

            var maskImg = CreateRect("ScopeMask", lensSquare, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            maskImg.preserveAspect = true; maskImg.raycastTarget = false;
            var retImg = CreateRect("Reticle", lensSquare, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
            retImg.preserveAspect = true; retImg.raycastTarget = false;

            // Red Predicted Ballistic Drop Diamond (visible while holding breath!)
            var dropDiamondRt = CreateRect("BallisticDropDiamond", lensSquare, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
            dropDiamondRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var dropImg = dropDiamondRt.gameObject.AddComponent<Image>();
            dropImg.color = new Color(1f, 0.22f, 0.18f, 0.92f);
            dropImg.raycastTarget = false;
            dropDiamondRt.gameObject.SetActive(false);

            // Seamless matte-black side blinders anchored outside the 1:1 lens square
            var leftBlinder = CreateRect("LeftBlinder", lensSquare, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(2000f, 200f));
            leftBlinder.pivot = new Vector2(1f, 0.5f);
            var lbImg = leftBlinder.gameObject.AddComponent<Image>(); lbImg.color = new Color(0.015f, 0.02f, 0.02f, 1f); lbImg.raycastTarget = false;

            var rightBlinder = CreateRect("RightBlinder", lensSquare, new Vector2(1f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(2000f, 200f));
            rightBlinder.pivot = new Vector2(0f, 0.5f);
            var rbImg = rightBlinder.gameObject.AddComponent<Image>(); rbImg.color = new Color(0.015f, 0.02f, 0.02f, 1f); rbImg.raycastTarget = false;

            // Top-center Scope Traverse Angle Limit Gauge (-60° to +60°)
            var angleBarBg = CreateSlicedPanel("ScopeAngleBar", scopePanel.transform, pillSprite, new Color(0.05f, 0.07f, 0.06f, 0.72f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(320f, 14f));
            angleBarBg.GetComponent<Image>().raycastTarget = false;
            var angleMarker = CreateRect("AngleMarker", angleBarBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 22f));
            var amImg = angleMarker.gameObject.AddComponent<Image>(); amImg.color = new Color(0.98f, 0.82f, 0.30f); amImg.raycastTarget = false;
            Text angleTxt = CreateText("ScopeAngleText", scopePanel.transform, font, "▲ 0°", 19, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -198f), new Vector2(280f, 30f), new Color(0.88f, 0.94f, 0.88f));
            angleTxt.raycastTarget = false;
            AddDropShadow(angleTxt);

            var rangePill = CreateSlicedPanel("RangeCard", scopePanel.transform, panelChamfered, new Color(1f, 1f, 1f, 0.65f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(265f, 55f), new Vector2(240f, 70f));
            rangePill.GetComponent<Image>().raycastTarget = false;
            Text rangeTxt = CreateText("RangefinderText", rangePill, font, "--- m", 24, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.94f, 0.98f, 0.90f));
            rangeTxt.raycastTarget = false;
            AddDropShadow(rangeTxt);

            // Left-side Sniper Elite Zoom Stack (ZOOM Badge + [+] Button + Wide Gold Slider + [-] Button)
            var zoomBadge = CreateSlicedPanel("ZoomBadge", scopePanel.transform, pillSprite, new Color(0.08f, 0.11f, 0.09f, 0.90f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, 290f), new Vector2(154f, 46f));
            zoomBadge.GetComponent<Image>().raycastTarget = false;
            Text zoomTxt = CreateText("ZoomValueText", zoomBadge, font, "ZOOM 4.0x", 21, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.99f, 0.86f, 0.36f));
            zoomTxt.raycastTarget = false;
            AddDropShadow(zoomTxt);

            Button zoomInBtn = CreatePlainCircleButton("ZoomInBtn", scopePanel.transform, circleBtn, font, "+", 38,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, 212f), 82f, new Color(0.28f, 0.44f, 0.24f, 0.94f));
            Slider zoomSlider = CreateVerticalSlider("ZoomSlider", scopePanel.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, 52f), new Vector2(64f, 215f));
            Button zoomOutBtn = CreatePlainCircleButton("ZoomOutBtn", scopePanel.transform, circleBtn, font, "−", 42,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(104f, -108f), 82f, new Color(0.22f, 0.30f, 0.26f, 0.94f));

            // Hold-Breath Circular Button + Radial 360 Stamina Ring (spaced cleanly below ZoomOutBtn)
            Button breathBtn = CreateCircleIconButton("HoldBreathBtn", scopePanel.transform, circleBtn, iconBreath, font, "호흡",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 128f), 128f, new Color(0.14f, 0.28f, 0.38f, 0.92f));
            Text breathTxt = breathBtn.GetComponentInChildren<Text>();
            var breathFillRt = CreateRect("BreathRadialRing", breathBtn.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(154f, 154f));
            var breathFillImg = breathFillRt.gameObject.AddComponent<Image>();
            breathFillImg.sprite = ringGauge;
            breathFillImg.color = new Color(0.35f, 0.86f, 1f);
            breathFillImg.type = Image.Type.Filled;
            breathFillImg.fillMethod = Image.FillMethod.Radial360;
            breathFillImg.raycastTarget = false;

            Button fireBtn = CreateCircleIconButton("FireButton", scopePanel.transform, circleBtn, iconBullet, font, "격발",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 148f), 168f, new Color(0.82f, 0.20f, 0.14f, 0.95f));
            Button exitBtn = CreateSlicedButton("ExitScopeBtn", scopePanel.transform, pillSprite, font, "조준 해제", 22,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-128f, -54f), new Vector2(175f, 52f), new Color(0.18f, 0.20f, 0.20f, 0.90f));
            Text scopeWeaponTxt = CreateText("ScopeWeaponStatus", scopePanel.transform, font, "De Lisle   5 / 5", 22, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(680f, 44f), new Color(0.95f, 0.92f, 0.80f));
            scopeWeaponTxt.raycastTarget = false;
            AddDropShadow(scopeWeaponTxt);
            Toggle releaseToggle = CreateToggle("ReleaseToFireToggle", scopePanel.transform, font, "뗄 때 격발",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 266f), new Vector2(200f, 40f));
            Button scopeReloadBtn = CreateSlicedButton("ScopeReloadBtn", scopePanel.transform, pillSprite, font, "재장전", 20,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 326f), new Vector2(150f, 48f), new Color(0.32f, 0.30f, 0.18f, 0.92f));
            var scMaskRoot = CreateSlicedPanel("ScopeMaskBadge", scopePanel.transform, pillSprite, new Color(0.18f, 0.38f, 0.16f, 0.92f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(280f, 42f)).gameObject;
            Text scMaskTxt = CreateText("ScopeMaskText", scMaskRoot.transform, font, "무소음 기회", 20, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.95f, 1f, 0.72f));
            scMaskTxt.raycastTarget = false;

            var supportedBadgeRoot = CreateSlicedPanel("SupportedAimBadge", scopePanel.transform, pillSprite, new Color(0.12f, 0.36f, 0.22f, 0.90f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(220f, 38f)).gameObject;
            Text supportedTxt = CreateText("SupportedAimText", supportedBadgeRoot.transform, font, "◎ 거치 안정화", 18, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.68f, 1f, 0.76f));
            supportedTxt.raycastTarget = false;
            supportedBadgeRoot.SetActive(false);

            // Ensure ReloadBarRoot & SoundMaskBanner draw cleanly ON TOP of Scope_Panel when reloading in scope!
            reloadBarRoot.transform.SetAsLastSibling();
            maskBannerRoot.transform.SetAsLastSibling();

            // Bullet Cam Panel
            var bcamPanel = CreateRect("BulletCam_Panel", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            CreateRect("TopLetterbox", bcamPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -45f), new Vector2(0f, 90f)).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.88f);
            CreateRect("BottomLetterbox", bcamPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 45f), new Vector2(0f, 90f)).gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.88f);
            Text bcamCallout = CreateText("BulletCamCallout", bcamPanel.transform, font, "", 32, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(780f, 68f), new Color(1f, 0.84f, 0.36f));
            Button bcamSkip = CreateSlicedButton("BulletCamSkipOverlay", bcamPanel.transform, pillSprite, font, "탭하여 스킵", 20,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-130f, -45f), new Vector2(180f, 44f), new Color(0.18f, 0.20f, 0.20f, 0.72f));

            Text toastTxt = CreateText("FeedbackToast", safeArea, font, "", 26, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -162f), new Vector2(960f, 52f), new Color(1f, 0.90f, 0.50f));
            toastTxt.raycastTarget = false;

            var hudComp = canvasGo.AddComponent<Phase1HUDController>();
            hudComp.WireReferences(
                bridge, tpsPanel, scopePanel, bcamPanel,
                postureTxt, weaponBadge, assassinateBtn, assassinateTxt, scopeBtn, switchBtn, resetBtn,
                maskImg, retImg, rangeTxt, zoomTxt, zoomSlider, breathFillImg, breathTxt, breathBtn, fireBtn, exitBtn, releaseToggle, scopeWeaponTxt,
                bcamCallout, bcamSkip, toastTxt);
            hudComp.WireScopeAngleBar(angleMarker, angleTxt);
            hudComp.WireZoomButtons(zoomInBtn, zoomOutBtn);
            hudComp.WireRouteToggle(routeToggleBtn, routeToggleTxt, routeToggleImg);
            hudComp.WireInteractionControls(contextBtn, contextTxt, supportedBadgeRoot);
            hudComp.WireTacticalControls(
                crouchBtn, crouchTxt, proneBtn, proneTxt, reloadBtn, scopeReloadBtn,
                stoneBtn, stoneTxt, bandageBtn, bandageTxt, camPresetBtn, camPresetTxt, shoulderBtn,
                reloadBarRoot, reloadBarFill, reloadBarTxt,
                maskBannerRoot, maskBannerTxt, scMaskRoot, scMaskTxt,
                dropDiamondRt, lensSquare);

            // Sniper Elite Tactical Compass Bar (top-center, non-blocking)
            var compassBar = CreateSlicedPanel("TacticalCompassBar", safeArea, pillSprite, new Color(0.05f, 0.08f, 0.07f, 0.72f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -128f), new Vector2(390f, 34f));
            compassBar.GetComponent<Image>().raycastTarget = false;
            Text compassTxt = CreateText("CompassHeadingText", compassBar, font, "N  ·  000°", 17, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.95f, 0.94f, 0.84f));
            compassTxt.raycastTarget = false;
            AddDropShadow(compassTxt);
            var objMarkerRt = CreateRect("ObjectiveDiamond", compassBar, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));
            objMarkerRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var objMarkerImg = objMarkerRt.gameObject.AddComponent<Image>();
            objMarkerImg.color = new Color(1f, 0.30f, 0.24f, 0.95f);
            objMarkerImg.raycastTarget = false;
            compassBar.gameObject.AddComponent<TacticalCompassUI>().WireReferences(compassTxt, objMarkerRt, objMarkerImg);

            // --- Mission Overlay UI ---
            var missionRoot = CreateRect("MissionOverlay_Root", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var alertPillRt = CreateSlicedPanel("AlertPill", missionRoot.transform, pillSprite, new Color(0.14f, 0.26f, 0.16f, 0.90f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(280f, 46f));
            Image alertPillImg = alertPillRt.GetComponent<Image>(); alertPillImg.raycastTarget = false;
            Text alertTxt = CreateText("AlertText", alertPillRt, font, "● 평시 (은신)", 21, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            alertTxt.raycastTarget = false; AddDropShadow(alertTxt);
            Text objTxt = CreateText("ObjectiveText", missionRoot.transform, font, "지휘 장교 제거 (0/1)", 22, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(720f, 36f), new Color(0.98f, 0.95f, 0.84f));
            objTxt.raycastTarget = false; AddDropShadow(objTxt);
            Text subTxt = CreateText("ObjectiveHint", missionRoot.transform, font, "화물 고리·경보기 배전반을 활용하세요", 17, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(720f, 30f), new Color(0.84f, 0.88f, 0.82f));
            subTxt.raycastTarget = false; AddDropShadow(subTxt);

            var radioPanelRt = CreateSlicedPanel("RadioWarningPanel", missionRoot.transform, panelChamfered, new Color(0.76f, 0.12f, 0.10f, 0.94f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(680f, 56f));
            Text radioTxt = CreateText("RadioWarningText", radioPanelRt, font, "무전 경보 호출 중!", 23, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);

            var hpRoot = CreateSlicedPanel("PlayerHealthBar", missionRoot.transform, pillSprite, new Color(0.08f, 0.08f, 0.08f, 0.78f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(332f, -96f), new Vector2(220f, 24f));
            var hpFill = CreateRect("HPFill", hpRoot, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -6f)).gameObject.AddComponent<Image>();
            hpFill.color = new Color(0.92f, 0.24f, 0.20f); hpFill.type = Image.Type.Filled; hpFill.fillMethod = Image.FillMethod.Horizontal;

            var endPanel = CreateRect("MissionEndModal", missionRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            endPanel.gameObject.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.04f, 0.86f);
            var endBox = CreateSlicedPanel("ModalCard", endPanel, panelGold, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 480f));
            Text endTitle = CreateText("EndTitle", endBox, font, "작전 완수", 48, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(600f, 70f), Color.white);
            Text endStars = CreateText("EndStars", endBox, font, "★★★", 56, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(600f, 74f), new Color(1f, 0.84f, 0.24f));
            Text endSummary = CreateText("EndSummary", endBox, font, "", 23, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -16f), new Vector2(680f, 170f), new Color(0.92f, 0.94f, 0.90f));
            Button retryBtn = CreateSlicedButton("RetryButton", endBox, panelChamfered, font, "다시 플레이", 26,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(280f, 74f), new Color(0.22f, 0.44f, 0.26f, 0.96f));

            canvasGo.AddComponent<MissionOverlayUI>().WireReferences(missionRoot, alertPillImg, alertTxt, objTxt, subTxt, radioPanelRt.gameObject, radioTxt, hpRoot.gameObject, hpFill, endPanel.gameObject, endTitle, endStars, endSummary, retryBtn);

            // --- Interactive Classified Dossier Briefing UI (AAA Military Blueprint Styling) ---
            var briefRoot = CreateRect("Briefing_Root", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            briefRoot.gameObject.AddComponent<Image>().color = new Color(0.04f, 0.05f, 0.04f, 0.34f);

            var leftCard = CreateSlicedPanel("Dossier_LeftCard", briefRoot, panelGold, Color.white,
                new Vector2(0f, 0f), new Vector2(0.36f, 1f), new Vector2(18f, 0f), new Vector2(-36f, -48f));
            Text eraTxt = CreateText("EraLocation", leftCard, font, "", 19, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -26f), new Vector2(-48f, 34f), new Color(0.95f, 0.78f, 0.36f));
            Text codeTxt = CreateText("MissionCode", leftCard, font, "", 30, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -66f), new Vector2(-48f, 48f), Color.white);
            Text cmdTxt = CreateText("CommanderLog", leftCard, font, "", 21, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -200f), new Vector2(-48f, 190f), new Color(0.88f, 0.90f, 0.86f));
            var insertRoot = CreateRect("InsertionList", leftCard, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -412f), new Vector2(-48f, 130f));
            Text insertNote = CreateText("InsertionNote", leftCard, font, "", 19, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -556f), new Vector2(-48f, 82f), new Color(0.76f, 0.94f, 0.80f));

            Button acceptBtn = CreateSlicedButton("AcceptStampBtn", leftCard, stampSprite, font, "1급 기밀 · 임무 수락 및 투입", 24,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(460f, 86f), Color.white);

            // Vintage Contour Tactical Map Board
            var mapBoard = CreateRect("TacticalMapBoard", briefRoot, new Vector2(0.40f, 0.10f), new Vector2(0.96f, 0.86f), Vector2.zero, Vector2.zero);
            var mapImg = mapBoard.gameObject.AddComponent<Image>();
            mapImg.sprite = mapBlueprint;
            mapImg.color = new Color(1f, 1f, 1f, 0.84f);
            CreateText("MapTitle", mapBoard, font, "LIVE RECON · 전술 정찰 지도 (핀 탭 → 3D 현장 Flyover)", 20, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -20f), new Vector2(-36f, 36f), new Color(0.98f, 0.88f, 0.56f));

            var intelCard = CreateSlicedPanel("IntelCard", mapBoard, panelChamfered, Color.white,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 92f), new Vector2(-28f, 162f));
            var photoFrame = CreateRect("ReconPhotoFrame", intelCard, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(126f, 0f), new Vector2(218f, 132f));
            photoFrame.gameObject.AddComponent<Image>().color = new Color(0.88f, 0.82f, 0.68f, 0.85f);
            var reconPhotoImg = CreateRect("ReconPhoto", photoFrame, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -8f)).gameObject.AddComponent<Image>();
            reconPhotoImg.preserveAspect = true;
            Text intelCat = CreateText("IntelCat", intelCard, font, "", 18, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(122f, -18f), new Vector2(-272f, 28f), new Color(1f, 0.82f, 0.34f));
            Text intelTitle = CreateText("IntelTitle", intelCard, font, "", 24, TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(122f, -48f), new Vector2(-272f, 34f), Color.white);
            Text intelStory = CreateText("IntelStory", intelCard, font, "", 18, TextAnchor.UpperLeft, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(122f, 44f), new Vector2(-272f, 76f), new Color(0.88f, 0.90f, 0.88f));

            Button overviewBtn = CreateSlicedButton("OverviewBtn", briefRoot, pillSprite, font, "전장 전체 보기", 20,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-320f, -46f), new Vector2(190f, 48f), new Color(0.18f, 0.22f, 0.20f, 0.90f));
            Button skipBtn = CreateSlicedButton("SkipBriefingBtn", briefRoot, pillSprite, font, "브리핑 스킵", 20,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -46f), new Vector2(175f, 48f), new Color(0.24f, 0.24f, 0.24f, 0.90f));

            var briefUi = canvasGo.AddComponent<BriefingUIController>();
            briefUi.WireReferences(briefingDirector, briefRoot.gameObject, eraTxt, codeTxt, cmdTxt, mapBoard, intelCard.gameObject, intelTitle, intelCat, intelStory, insertRoot, insertNote, acceptBtn, skipBtn, overviewBtn);
            briefUi.WireReconPhoto(reconPhotoImg);
        }

        private static MissionBriefingSO CreateOrUpdateStage1Briefing()
        {
            string path = $"{BriefingsDir}/Stage01_NormandyBriefing.asset";
            var so = AssetDatabase.LoadAssetAtPath<MissionBriefingSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<MissionBriefingSO>();
                AssetDatabase.CreateAsset(so, path);
            }

            so.missionCodeName = "작전명: 사일런트 던 (Silent Dawn)";
            so.eraDateLocation = "1944.06.03 09:30 · 노르망디 후방 철도 보급 기지 (맑음)";
            so.commanderBriefingText =
                "요원, 상륙 작전까지 72시간 남았다.\n" +
                "노르망디 후방 철도 기지의 지휘 장교를 흔적 없이 제거하라.\n" +
                "지도 핀을 눌러 정찰 정보와 환경 기믹을 확인한 뒤, 침투 거점을 선택해 임무 명령서에 날인하라.";

            so.hotspots = new[]
            {
                new IntelHotspotData { id = "officer", title = "지휘 장교 · 철모", pinCategory = "Target", storyNote = "중앙 벙커 상부에서 순찰 중. 강화 철모를 착용하고 있어 저속 아음속탄(De Lisle)으로는 도탄될 수 있습니다. Kar98k 관통 사격을 권장합니다.", mapNormalizedPos = new Vector2(0.50f, 0.80f), cameraAnchorName = "Cam_Officer", pinColor = new Color(0.84f, 0.18f, 0.16f, 0.95f), reconPhoto = TacticalUISpriteFactory.LoadSprite("UI_Recon_Officer.png") },
                new IntelHotspotData { id = "alarm", title = "경보기 배전반", pinCategory = "Alarm", storyNote = "중앙 벙커 전면 벽면의 사이렌 배전반입니다. 사전에 저격으로 파괴하면 수색 중인 보초병이 경보를 울리지 못합니다.", mapNormalizedPos = new Vector2(0.68f, 0.72f), cameraAnchorName = "Cam_Alarm", pinColor = new Color(0.85f, 0.64f, 0.12f, 0.95f), reconPhoto = TacticalUISpriteFactory.LoadSprite("UI_Recon_Alarm.png") },
                new IntelHotspotData { id = "crane", title = "매달린 화물 고리", pinCategory = "Sabotage", storyNote = "보초병 2명이 교차 순찰하는 철도 하역장 상부입니다. 고리를 끊으면 사고사로 판정되어 시체를 들켜도 저격수가 발각되지 않습니다.", mapNormalizedPos = new Vector2(0.36f, 0.52f), cameraAnchorName = "Cam_Crane", pinColor = new Color(0.18f, 0.52f, 0.82f, 0.95f), reconPhoto = TacticalUISpriteFactory.LoadSprite("UI_Recon_Crane.png") },
                new IntelHotspotData { id = "barrel", title = "연료·탄약 보급고", pinCategory = "Sabotage", storyNote = "드럼통 3개와 탄약 상자가 밀집되어 있습니다. 한 발로 연쇄 대폭발을 일으켜 순찰 분대를 일괄 제압하세요!", mapNormalizedPos = new Vector2(0.76f, 0.54f), cameraAnchorName = "Cam_Barrel", pinColor = new Color(0.86f, 0.36f, 0.12f, 0.95f), reconPhoto = TacticalUISpriteFactory.LoadSprite("UI_Recon_Barrel.png") },
                new IntelHotspotData { id = "recon", title = "순찰 정찰차", pinCategory = "Sabotage", storyNote = "기지 도로를 순찰하는 독일군 정찰차. 타이어를 쏴 기동 불능으로 만들거나 후면 연료통으로 완파하세요.", mapNormalizedPos = new Vector2(0.46f, 0.36f), cameraAnchorName = "Cam_Overview", pinColor = new Color(0.92f, 0.58f, 0.14f, 0.95f), reconPhoto = TacticalUISpriteFactory.LoadSprite("UI_Recon_Crane.png") },
                new IntelHotspotData { id = "panzer", title = "4호 전차", pinCategory = "Target", storyNote = "전면 장갑은 도탄됩니다. 조종석 관측창 관통 또는 후면 연료통 유폭으로 무력화하세요!", mapNormalizedPos = new Vector2(0.50f, 0.66f), cameraAnchorName = "Cam_Officer", pinColor = new Color(0.88f, 0.24f, 0.16f, 0.95f), reconPhoto = TacticalUISpriteFactory.LoadSprite("UI_Recon_Officer.png") }
            };

            so.insertionPoints = new[]
            {
                new InsertionPointData { id = "west", label = "서측 수풀 우회로 (은신 권장)", tacticalNote = "화물 크레인과 지휘 장교 시야각을 잡기 유리한 안전한 은신 시작점입니다.", mapNormalizedPos = new Vector2(0.18f, 0.18f), spawnAnchorName = "Spawn_West" },
                new InsertionPointData { id = "east", label = "동측 철도 배수로 (암살 접근)", tacticalNote = "배수로 보초병 배후로 즉시 진입해 무소음 암살 후 우회할 수 있습니다.", mapNormalizedPos = new Vector2(0.82f, 0.18f), spawnAnchorName = "Spawn_East" }
            };
            EditorUtility.SetDirty(so);
            return so;
        }

        private static GameObject CreateStaticBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateCoverBox(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = CreateStaticBox(parent, name, pos, scale, mat);
            go.layer = SilenceGunProjectSetup.LayerCover;
            go.AddComponent<CoverSurface>();
            return go;
        }

        private static Transform MakeWp(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        private static Transform MakeCamAnchor(Transform parent, string name, Vector3 pos, Vector3 lookAt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(lookAt - pos);
            return go.transform;
        }

        private static Transform MakeSpawnAnchor(Transform parent, string name, Vector3 pos, float yawDeg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            return go.transform;
        }

        private static EnemyDamageReceiver CreateTacticalEnemy(
            Transform parent, string displayName, EnemyRole role,
            Vector3 pos, float yawDeg, bool critical, bool withHelmet,
            Transform[] waypoints, LayerMask obstacleMask,
            Material stdMat, Material radioMat, Material officerMat, Material helmetMat,
            Material leatherMat, Material skinMat, Material rifleMat, Material woodMat,
            float midVision = 28f)
        {
            var root = new GameObject($"Enemy_{displayName}");
            root.layer = SilenceGunProjectSetup.LayerEnemyHitbox;
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var visRoot = new GameObject("VisualRoot");
            visRoot.transform.SetParent(root.transform, false);
            var receiver = root.AddComponent<EnemyDamageReceiver>();

            GameObject optionAEnemyPrefab = OptionAAssetPipeline.FindFirstHumanoidCharacterPrefab(OptionAAssetPipeline.GermanCharsDir);
            RuntimeAnimatorController optionAEnemyCtrl = optionAEnemyPrefab != null ? OptionAAssetPipeline.BuildOrUpdateControllerForRole(isPlayer: false) : null;
            if (optionAEnemyPrefab != null && optionAEnemyCtrl != null)
            {
                InstantiateOptionAHumanoid(root, visRoot.transform, optionAEnemyPrefab, optionAEnemyCtrl, isPlayer: false, isOfficer: critical, isRadio: role == EnemyRole.RadioOperator, woodMat, rifleMat, out _, out Rigidbody[] ragBodies, out _, out _);
                Animator optAAnim = visRoot.GetComponentInChildren<Animator>(true);
                Transform hBone = (optAAnim != null && optAAnim.isHuman) ? optAAnim.GetBoneTransform(HumanBodyBones.Head) : null;
                Transform sBone = (optAAnim != null && optAAnim.isHuman) ? (optAAnim.GetBoneTransform(HumanBodyBones.Chest) ?? optAAnim.GetBoneTransform(HumanBodyBones.Spine)) : null;
                Transform hipBone = (optAAnim != null && optAAnim.isHuman) ? optAAnim.GetBoneTransform(HumanBodyBones.Hips) : null;
                Transform hMount = hBone != null ? CreateMeterMount(hBone, "HB_Head_Mount") : visRoot.transform;
                Transform sMount = sBone != null ? CreateMeterMount(sBone, "HB_Torso_Mount") : visRoot.transform;
                Transform hipMount = hipBone != null ? CreateMeterMount(hipBone, "HB_Legs_Mount") : visRoot.transform;
                AddBoneHitbox(hMount, "HB_Head", hBone != null ? new Vector3(0f, 0.08f, 0f) : new Vector3(0f, 1.62f, 0f), 0.19f, receiver, HitZone.Head, 2.5f);
                AddBoneHitbox(sMount, "HB_Torso", sBone != null ? new Vector3(0f, 0.04f, 0f) : new Vector3(0f, 1.16f, 0f), 0.28f, receiver, HitZone.Torso, 0.95f);
                AddBoneHitbox(hipMount, "HB_Legs", hipBone != null ? new Vector3(0f, -0.35f, 0f) : new Vector3(0f, 0.52f, 0f), 0.26f, receiver, HitZone.Limb, 0.5f);
                receiver.Configure(displayName, critical, withHelmet, 0.72f, null, null, null, ragBodies, visRoot.transform);
                var badgeOptA = root.AddComponent<EnemyStatusBadge3D>();
                root.AddComponent<EnemyStealthAgent>().Configure(role, receiver, badgeOptA, waypoints, obstacleMask, midVision);
                return receiver;
            }

            GameObject soldierPrefab = LoadSoldierGlbPrefab();
            if (soldierPrefab != null)
            {
                InstantiateRealSoldier(
                    root, visRoot.transform, soldierPrefab,
                    isPlayer: false, isOfficer: critical, isRadio: role == EnemyRole.RadioOperator,
                    out Transform headBone, out Transform spineBone, out Transform handRBone, out Transform hipsBone);

                // Scale-compensated 1:1 meter mounts fixing Mixamo's 0.01 bone lossyScale!
                Transform headMount = CreateMeterMount(headBone != null ? headBone : visRoot.transform, "HeadGear_Mount");
                Transform spineMount = CreateMeterMount(spineBone != null ? spineBone : visRoot.transform, "SpineGear_Mount");
                Transform hipsMount = CreateMeterMount(hipsBone != null ? hipsBone : visRoot.transform, "HipsGear_Mount");

                AddBoneHitbox(headMount, "HB_Head", headBone != null ? new Vector3(0f, 0.12f, 0f) : new Vector3(0f, 1.62f, 0f), 0.19f, receiver, HitZone.Head, 2.5f);
                AddBoneHitbox(spineMount, "HB_Torso", spineBone != null ? new Vector3(0f, 0.04f, 0f) : new Vector3(0f, 1.16f, 0f), 0.28f, receiver, HitZone.Torso, 0.95f);
                AddBoneHitbox(hipsMount, "HB_Legs", hipsBone != null ? new Vector3(0f, -0.35f, 0f) : new Vector3(0f, 0.52f, 0f), 0.26f, receiver, HitZone.Limb, 0.5f);

                EquipWW2GermanGear(
                    root.transform, headBone, spineBone, handRBone, hipsBone,
                    role, critical, withHelmet,
                    leatherMat, helmetMat, rifleMat, woodMat,
                    out Transform helmetTf, out Rigidbody helmetRb, out Collider helmetCol);

                receiver.Configure(displayName, critical, withHelmet, 0.72f, helmetTf, helmetRb, helmetCol, System.Array.Empty<Rigidbody>(), visRoot.transform);

                var badgeGlb = root.AddComponent<EnemyStatusBadge3D>();
                root.AddComponent<EnemyStealthAgent>().Configure(role, receiver, badgeGlb, waypoints, obstacleMask, midVision);
                return receiver;
            }

            Material bodyMat = critical ? officerMat : role == EnemyRole.RadioOperator ? radioMat : stdMat;

            // Articulated 2-Bone Skeleton Pivots
            var pelvis = new GameObject("PelvisPivot").transform;
            pelvis.SetParent(visRoot.transform, false);
            pelvis.localPosition = new Vector3(0f, 0.88f, 0f);
            CreateStaticNoCol(pelvis, PrimitiveType.Cube, "PelvisMesh", new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.16f, 0.24f), bodyMat);

            var spine = new GameObject("SpinePivot").transform;
            spine.SetParent(pelvis, false);
            spine.localPosition = new Vector3(0f, 0.06f, 0f);

            GameObject torso = CreateLimb(spine, "Torso", PrimitiveType.Cube, new Vector3(0f, 0.28f, 0f), new Vector3(0.42f, 0.52f, 0.26f), bodyMat, receiver, HitZone.Torso, 0.85f, 28f);
            CreateStaticNoCol(torso.transform, PrimitiveType.Cube, "WebbingBelt", new Vector3(0f, -0.34f, 0f), new Vector3(1.06f, 0.16f, 1.10f), leatherMat);
            if (role == EnemyRole.RadioOperator)
            {
                var rPack = CreateStaticNoCol(torso.transform, PrimitiveType.Cube, "RadioPack", new Vector3(0f, 0.06f, -0.68f), new Vector3(0.68f, 0.74f, 0.44f), rifleMat);
                CreateStaticNoCol(rPack.transform, PrimitiveType.Cube, "WhipAntenna", new Vector3(0.32f, 1.1f, 0f), new Vector3(0.06f, 1.75f, 0.06f), helmetMat);
            }
            else
            {
                CreateStaticNoCol(torso.transform, PrimitiveType.Cube, "FieldPack", new Vector3(0f, 0.04f, -0.64f), new Vector3(0.62f, 0.60f, 0.34f), leatherMat);
            }
            Rigidbody torsoRb = torso.GetComponent<Rigidbody>();

            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(spine, false);
            headPivot.localPosition = new Vector3(0f, 0.56f, 0f);
            GameObject head = CreateLimb(headPivot, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.14f, 0f), new Vector3(0.25f, 0.28f, 0.25f), skinMat, receiver, HitZone.Head, 2.5f, 5f);
            AttachJoint(head, torsoRb);

            // Legs: Hip -> Thigh (hitbox+ragdoll) -> Knee -> Shin + Boot
            var hipL = new GameObject("Hip_L").transform; hipL.SetParent(pelvis, false); hipL.localPosition = new Vector3(-0.11f, -0.02f, 0f);
            GameObject leftLeg = CreateLimb(hipL, "Leg_L", PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f), new Vector3(0.16f, 0.23f, 0.16f), bodyMat, receiver, HitZone.Limb, 0.45f, 12f);
            var kneeL = new GameObject("Knee_L").transform; kneeL.SetParent(hipL, false); kneeL.localPosition = new Vector3(0f, -0.43f, 0f);
            CreateStaticNoCol(kneeL, PrimitiveType.Capsule, "Shin_L", new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.21f, 0.13f), bodyMat);
            CreateStaticNoCol(kneeL, PrimitiveType.Cube, "Boot_L", new Vector3(0f, -0.39f, 0.06f), new Vector3(0.13f, 0.11f, 0.24f), leatherMat);
            AttachJoint(leftLeg, torsoRb);

            var hipR = new GameObject("Hip_R").transform; hipR.SetParent(pelvis, false); hipR.localPosition = new Vector3(0.11f, -0.02f, 0f);
            GameObject rightLeg = CreateLimb(hipR, "Leg_R", PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f), new Vector3(0.16f, 0.23f, 0.16f), bodyMat, receiver, HitZone.Limb, 0.45f, 12f);
            var kneeR = new GameObject("Knee_R").transform; kneeR.SetParent(hipR, false); kneeR.localPosition = new Vector3(0f, -0.43f, 0f);
            CreateStaticNoCol(kneeR, PrimitiveType.Capsule, "Shin_R", new Vector3(0f, -0.19f, 0f), new Vector3(0.13f, 0.21f, 0.13f), bodyMat);
            CreateStaticNoCol(kneeR, PrimitiveType.Cube, "Boot_R", new Vector3(0f, -0.39f, 0.06f), new Vector3(0.13f, 0.11f, 0.24f), leatherMat);
            AttachJoint(rightLeg, torsoRb);

            // Arms: Shoulder -> UpperArm (hitbox+ragdoll) -> Elbow -> Forearm + Hand
            var shL = new GameObject("Shoulder_L").transform; shL.SetParent(spine, false); shL.localPosition = new Vector3(-0.27f, 0.46f, 0f);
            GameObject leftArm = CreateLimb(shL, "Arm_L", PrimitiveType.Capsule, new Vector3(0f, -0.15f, 0f), new Vector3(0.12f, 0.17f, 0.12f), bodyMat, receiver, HitZone.Limb, 0.45f, 6f);
            var elL = new GameObject("Elbow_L").transform; elL.SetParent(shL, false); elL.localPosition = new Vector3(0f, -0.29f, 0f);
            CreateStaticNoCol(elL, PrimitiveType.Capsule, "Forearm_L", new Vector3(0f, -0.13f, 0f), new Vector3(0.10f, 0.15f, 0.10f), bodyMat);
            CreateStaticNoCol(elL, PrimitiveType.Sphere, "Hand_L", new Vector3(0f, -0.27f, 0f), new Vector3(0.09f, 0.09f, 0.09f), skinMat);
            AttachJoint(leftArm, torsoRb);

            var shR = new GameObject("Shoulder_R").transform; shR.SetParent(spine, false); shR.localPosition = new Vector3(0.27f, 0.46f, 0f);
            GameObject rightArm = CreateLimb(shR, "Arm_R", PrimitiveType.Capsule, new Vector3(0f, -0.15f, 0f), new Vector3(0.12f, 0.17f, 0.12f), bodyMat, receiver, HitZone.Limb, 0.45f, 6f);
            var elR = new GameObject("Elbow_R").transform; elR.SetParent(shR, false); elR.localPosition = new Vector3(0f, -0.29f, 0f);
            CreateStaticNoCol(elR, PrimitiveType.Capsule, "Forearm_R", new Vector3(0f, -0.13f, 0f), new Vector3(0.10f, 0.15f, 0.10f), bodyMat);
            CreateStaticNoCol(elR, PrimitiveType.Sphere, "Hand_R", new Vector3(0f, -0.27f, 0f), new Vector3(0.09f, 0.09f, 0.09f), skinMat);
            AttachJoint(rightArm, torsoRb);

            // Rifle carried on Spine
            var eRifle = new GameObject("ServiceRifle").transform;
            eRifle.SetParent(spine, false);
            eRifle.localPosition = new Vector3(0.20f, 0.24f, 0.26f);
            BuildBoltActionRifle(eRifle, woodMat, rifleMat);

            // Sculpted Heavy Helmet Dome
            GameObject helmet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            helmet.name = "HeavyHelmet";
            helmet.transform.SetParent(head.transform, false);
            helmet.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            helmet.transform.localScale = new Vector3(1.22f, 0.78f, 1.22f);
            helmet.GetComponent<Renderer>().sharedMaterial = helmetMat;
            var hCol = helmet.GetComponent<Collider>(); hCol.enabled = false;
            var hRb = helmet.AddComponent<Rigidbody>(); hRb.mass = 1.6f; hRb.isKinematic = true;
            helmet.SetActive(withHelmet);

            Rigidbody[] ragdolls = { torsoRb, head.GetComponent<Rigidbody>(), leftLeg.GetComponent<Rigidbody>(), rightLeg.GetComponent<Rigidbody>(), leftArm.GetComponent<Rigidbody>(), rightArm.GetComponent<Rigidbody>() };
            receiver.Configure(displayName, critical, withHelmet, 0.72f, helmet.transform, hRb, hCol, ragdolls, visRoot.transform);

            var procAnim = root.AddComponent<ProceduralHumanoidAnimator>();
            procAnim.Configure(pelvis, spine, headPivot, hipL, kneeL, hipR, kneeR, shL, elL, shR, elR, eRifle, player: false);

            var badge = root.AddComponent<EnemyStatusBadge3D>();
            root.AddComponent<EnemyStealthAgent>().Configure(role, receiver, badge, waypoints, obstacleMask, midVision);
            return receiver;
        }

        private static GameObject CreateLimb(Transform parent, string name, PrimitiveType primitive, Vector3 localPos, Vector3 localScale, Material mat, EnemyDamageReceiver receiver, HitZone zone, float dmgMult, float mass)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.layer = SilenceGunProjectSetup.LayerEnemyHitbox;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.isKinematic = true;
            go.AddComponent<HitboxPart>().Configure(receiver, zone, dmgMult);
            return go;
        }

        private static void AttachJoint(GameObject child, Rigidbody connected)
        {
            var joint = child.AddComponent<CharacterJoint>();
            joint.connectedBody = connected;
            joint.enableProjection = true;
        }

        private static Material LoadMat(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/{name}.mat");

        private static RectTransform CreateRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform CreateSlicedPanel(string name, Transform parent, Sprite sprite, Color tint, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.type = Image.Type.Sliced; img.color = tint;
            return rt;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, TextAnchor align, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color color)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, size);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = font; txt.text = content; txt.fontSize = fontSize; txt.alignment = align; txt.color = color;
            return txt;
        }

        private static Button CreateSlicedButton(string name, Transform parent, Sprite sprite, Font font, string label, int fontSize, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color bgColor)
        {
            var rt = CreateSlicedPanel(name, parent, sprite, bgColor, aMin, aMax, pos, size);
            var btn = rt.gameObject.AddComponent<Button>(); btn.targetGraphic = rt.GetComponent<Image>();
            CreateText("Label", rt, font, label, fontSize, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white).raycastTarget = false;
            return btn;
        }

        private static Button CreatePlainCircleButton(string name, Transform parent, Sprite circleBg, Font font, string label, int fontSize, Vector2 aMin, Vector2 aMax, Vector2 pos, float diameter, Color tint)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, new Vector2(diameter, diameter));
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = circleBg; img.color = tint;
            var btn = rt.gameObject.AddComponent<Button>(); btn.targetGraphic = img;
            var txt = CreateText("Label", rt, font, label, fontSize, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            txt.raycastTarget = false;
            AddDropShadow(txt);
            return btn;
        }

        private static Button CreateCircleIconButton(string name, Transform parent, Sprite circleBg, Sprite icon, Font font, string label, Vector2 aMin, Vector2 aMax, Vector2 pos, float diameter, Color tint)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, new Vector2(diameter, diameter));
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = circleBg; img.color = tint;
            var btn = rt.gameObject.AddComponent<Button>(); btn.targetGraphic = img;

            var iconRt = CreateRect("Icon", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, diameter * 0.10f), new Vector2(diameter * 0.46f, diameter * 0.46f));
            var iconImg = iconRt.gameObject.AddComponent<Image>(); iconImg.sprite = icon; iconImg.color = Color.white; iconImg.raycastTarget = false;

            CreateText("Label", rt, font, label, Mathf.RoundToInt(diameter * 0.145f), TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0.34f), new Vector2(0f, 4f), Vector2.zero, new Color(0.95f, 0.95f, 0.92f)).raycastTarget = false;
            return btn;
        }

        private static Slider CreateVerticalSlider(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, size);
            CreateRect("Background", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.09f, 0.78f);
            var fillArea = CreateRect("Fill Area", rt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-16f, -16f));
            var fill = CreateRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = new Color(0.96f, 0.78f, 0.28f, 0.90f);
            var handleArea = CreateRect("Handle Slide Area", rt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -16f));
            var handle = CreateRect("Handle", handleArea, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 34f));
            var handleImg = handle.gameObject.AddComponent<Image>(); handleImg.color = Color.white;
            var slider = rt.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.BottomToTop;
            slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = handleImg;
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.35f;
            return slider;
        }

        private static Toggle CreateToggle(string name, Transform parent, Font font, string label, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, size);
            var bg = CreateRect("Background", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(30f, 30f));
            bg.gameObject.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.85f);
            var check = CreateRect("Checkmark", bg, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -8f));
            var checkImg = check.gameObject.AddComponent<Image>(); checkImg.color = new Color(0.95f, 0.82f, 0.32f);
            CreateText("Label", rt, font, label, 22, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 0f), new Vector2(-44f, 0f), Color.white).raycastTarget = false;
            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.graphic = checkImg; toggle.isOn = false;
            return toggle;
        }

        private static GameObject LoadSoldierGlbPrefab()
        {
            const string path = "Assets/ThirdParty/FreeModels/Soldier.glb";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"[SILENCE GUN] Real 3D model not found at {path}. Falling back to procedural proxy.");
            }
            return prefab;
        }

        private static void InstantiateRealSoldier(
            GameObject root,
            Transform visRoot,
            GameObject soldierPrefab,
            bool isPlayer,
            bool isOfficer,
            bool isRadio,
            out Transform headBone,
            out Transform spineBone,
            out Transform rightHandBone,
            out Transform hipsBone)
        {
            // glTF faces -Z forward; rotating 180° around Y aligns Soldier.glb with Unity +Z forward!
            var modelPivot = new GameObject("SoldierModelPivot").transform;
            modelPivot.SetParent(visRoot, false);
            modelPivot.localPosition = Vector3.zero;
            modelPivot.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(soldierPrefab, modelPivot);
            instance.name = "Soldier_GLB";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            // Replace sci-fi Vanguard materials completely with matte WW2 period wool/camo PBR materials
            Material uniformMat = isPlayer
                ? LoadMat("Mat_WW2_AlliedSniper_Uniform")
                : isOfficer
                    ? LoadMat("Mat_WW2_GermanOfficer_Uniform")
                    : isRadio
                        ? LoadMat("Mat_WW2_GermanRadio_Uniform")
                        : LoadMat("Mat_WW2_GermanInfantry_Uniform");
            Material faceMat = isPlayer
                ? LoadMat("Mat_WW2_AlliedSniper_Face")
                : LoadMat("Mat_WW2_German_Face");

            var smrs = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < smrs.Length; i++)
            {
                smrs[i].updateWhenOffscreen = true;
                Material[] mats = smrs[i].sharedMaterials;
                if (mats == null) continue;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string lower = mats[m].name.ToLowerInvariant();
                    bool isVisorOrFace = lower.Contains("visor") || lower.Contains("head") || lower.Contains("eye") || smrs[i].name.ToLowerInvariant().Contains("visor");
                    Material targetMat = isVisorOrFace ? faceMat : uniformMat;
                    if (targetMat != null) mats[m] = targetMat;
                }
                smrs[i].sharedMaterials = mats;
            }

            // Use the Animation component NATIVELY generated by glTFast (animationMethod: 1 = Legacy)
            // Do NOT add a duplicate Animation component or mutate read-only imported clips!
            Animation anim = instance.GetComponentInChildren<Animation>(true);
            if (anim != null)
            {
                anim.enabled = true;
                anim.cullingType = AnimationCullingType.AlwaysAnimate;
                anim.playAutomatically = true;

                AnimationClip idleClip = null;
                int validClips = 0;
                foreach (AnimationState state in anim)
                {
                    if (state == null || state.clip == null) continue;
                    string lower = state.name.ToLowerInvariant();
                    if (lower.Contains("tpose") || lower.Contains("t-pose") || lower.Contains("t_pose")) continue;
                    state.wrapMode = WrapMode.Loop;
                    validClips++;
                    if (lower.Contains("idle")) idleClip = state.clip;
                }
                if (idleClip != null)
                {
                    anim.clip = idleClip;
                    anim.Play(idleClip.name);
                    anim.Sample();
                }
                Debug.Log($"[SILENCE GUN] Native glTFast Legacy Animation bound ({(isPlayer ? "AlliedSniper" : isOfficer ? "GermanOfficer" : isRadio ? "GermanRadio" : "GermanInfantry")}) — activeClips:{validClips}, idle:{(idleClip != null ? idleClip.name : "NONE")}, legacy:{(idleClip != null && idleClip.legacy)}");
            }
            else
            {
                Debug.LogError($"[SILENCE GUN] Soldier.glb missing native Animation component! Check Soldier.glb.meta animationMethod: 1 (Legacy).");
            }

            headBone = FindBoneByPartialName(instance.transform, "head");
            spineBone = FindBoneByPartialName(instance.transform, "spine2") ?? FindBoneByPartialName(instance.transform, "spine");
            rightHandBone = FindBoneByPartialName(instance.transform, "righthand");
            hipsBone = FindBoneByPartialName(instance.transform, "hips");

            var skinnedAnim = root.AddComponent<SoldierSkinnedAnimator>();
            skinnedAnim.Configure(modelPivot, anim, isPlayer);
        }

        /// <summary>
        /// Creates a child transform on a Mixamo bone with exact inverse lossyScale so
        /// child meshes/colliders operate in true 1:1 real-world meters (fixing Mixamo's 0.01 scale!).
        /// </summary>
        private static Transform CreateMeterMount(Transform bone, string name)
        {
            var mount = new GameObject(name).transform;
            mount.SetParent(bone, false);
            float sx = Mathf.Max(0.0001f, Mathf.Abs(bone.lossyScale.x));
            float sy = Mathf.Max(0.0001f, Mathf.Abs(bone.lossyScale.y));
            float sz = Mathf.Max(0.0001f, Mathf.Abs(bone.lossyScale.z));
            mount.localScale = new Vector3(1f / sx, 1f / sy, 1f / sz);
            return mount;
        }

        private static GameObject CreateMeshPart(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Vector3 localEuler, Vector3 localScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(localEuler);
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static void EquipWW2AlliedSniperGear(
            Transform playerRoot, Transform headBone, Transform spineBone,
            Material woodMat, Material rifleMat, Material leatherMat,
            out Transform muzzleTransform)
        {
            Material m1Mat = LoadMat("Mat_WW2_AlliedSniper_Helmet");
            Material capeMat = LoadMat("Mat_WW2_AlliedSniper_Cape");

            if (headBone != null)
            {
                Transform hm = CreateMeterMount(headBone, "AlliedHeadGear_1m");
                Mesh m1Mesh = WW2EquipmentMeshFactory.LoadMesh("WW2_AlliedM1Helmet");
                if (m1Mesh != null)
                    CreateMeshPart(hm, "Allied_M1Helmet", m1Mesh, m1Mat, new Vector3(0f, 0.12f, -0.01f), new Vector3(-4f, 0f, 0f), Vector3.one * 0.94f);

                Mesh hoodMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_SniperHood");
                if (hoodMesh != null)
                    CreateMeshPart(hm, "Allied_SniperHood", hoodMesh, capeMat, new Vector3(0f, 0.10f, -0.02f), Vector3.zero, Vector3.one * 0.95f);
            }

            Transform sm = CreateMeterMount(spineBone != null ? spineBone : headBone, "AlliedSpineGear_1m");
            if (sm != null)
            {
                Mesh capeMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_SniperGhillieCape");
                if (capeMesh != null)
                    CreateMeshPart(sm, "Allied_GhillieCape", capeMesh, capeMat, new Vector3(0f, 0.08f, -0.02f), Vector3.zero, Vector3.one * 0.86f);

                // Olive canvas field pack & canteen
                CreateStaticNoCol(sm, PrimitiveType.Cube, "Allied_FieldPack", new Vector3(0f, -0.02f, -0.17f), new Vector3(0.24f, 0.26f, 0.12f), leatherMat);
                CreateStaticNoCol(sm, PrimitiveType.Cube, "Allied_Canteen", new Vector3(0.16f, -0.20f, -0.09f), new Vector3(0.08f, 0.12f, 0.06f), m1Mat);

                // Suppressed 1.02m Bolt-Action Rifle cleanly slung diagonally across back (Sniper Elite carry)
                Transform rifleMount = new GameObject("AlliedRifle_Slung").transform;
                rifleMount.SetParent(sm, false);
                rifleMount.localPosition = new Vector3(0.06f, 0.04f, -0.22f);
                rifleMount.localRotation = Quaternion.Euler(48f, 180f, -14f);
                BuildRealBoltActionRifle(rifleMount, woodMat, rifleMat, withSuppressor: true, withScope: true, targetLength: 1.02f);
            }

            // Forward firing socket on player root so ballistics & Bullet Cam launch cleanly straight ahead
            var muzzle = new GameObject("MuzzleSocket").transform;
            muzzle.SetParent(playerRoot, false);
            muzzle.localPosition = new Vector3(0.16f, 1.48f, 0.68f);
            muzzleTransform = muzzle;
        }

        private static void EquipWW2GermanGear(
            Transform enemyRoot, Transform headBone, Transform spineBone, Transform rightHandBone, Transform hipsBone,
            EnemyRole role, bool isOfficer, bool withHeavyHelmet,
            Material leatherMat, Material helmetMat, Material rifleMat, Material woodMat,
            out Transform helmetTf, out Rigidbody helmetRb, out Collider helmetCol)
        {
            Material stahlMat = LoadMat("Mat_WW2_Stahlhelm") ?? helmetMat;
            Material visorMat = LoadMat("Mat_WW2_OfficerVisor") ?? leatherMat;
            Material redMat = LoadMat("Mat_WW2_OfficerRed");
            Material officerCoatMat = LoadMat("Mat_WW2_GermanOfficer_Uniform");

            helmetTf = null;
            helmetRb = null;
            helmetCol = null;

            if (headBone != null)
            {
                Transform hm = CreateMeterMount(headBone, "GermanHeadGear_1m");
                Mesh stahlMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_GermanStahlhelm");
                Mesh capMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_GermanOfficerCap");

                if (isOfficer && capMesh != null)
                {
                    CreateMeshPart(hm, "German_OfficerCap", capMesh, officerCoatMat ?? stahlMat, new Vector3(0f, 0.13f, 0f), new Vector3(-6f, 0f, 0f), Vector3.one * 0.95f);
                    CreateStaticNoCol(hm, PrimitiveType.Cylinder, "CapBand", new Vector3(0f, 0.155f, 0.01f), new Vector3(0.21f, 0.022f, 0.22f), visorMat);
                }

                if (stahlMesh != null)
                {
                    var stahlGo = CreateMeshPart(
                        hm,
                        withHeavyHelmet ? "HeavyHelmet" : "German_Stahlhelm",
                        stahlMesh,
                        stahlMat,
                        new Vector3(0f, isOfficer ? 0.135f : 0.125f, -0.01f),
                        new Vector3(-4f, 0f, 0f),
                        Vector3.one * (isOfficer ? 1.02f : 0.96f));

                    if (withHeavyHelmet)
                    {
                        var sc = stahlGo.AddComponent<SphereCollider>();
                        sc.radius = 0.14f;
                        sc.center = new Vector3(0f, 0.05f, 0f);
                        sc.enabled = false;
                        var rb = stahlGo.AddComponent<Rigidbody>();
                        rb.mass = 1.6f;
                        rb.isKinematic = true;
                        helmetTf = stahlGo.transform;
                        helmetRb = rb;
                        helmetCol = sc;
                    }
                }
            }

            if (withHeavyHelmet && helmetTf == null)
            {
                GameObject fallbackH = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                fallbackH.name = "HeavyHelmet";
                fallbackH.transform.SetParent(enemyRoot, false);
                fallbackH.transform.localPosition = new Vector3(0f, 1.72f, 0f);
                fallbackH.transform.localScale = new Vector3(0.26f, 0.18f, 0.28f);
                fallbackH.GetComponent<Renderer>().sharedMaterial = stahlMat;
                helmetCol = fallbackH.GetComponent<Collider>(); helmetCol.enabled = false;
                helmetRb = fallbackH.AddComponent<Rigidbody>(); helmetRb.mass = 1.6f; helmetRb.isKinematic = true;
                helmetTf = fallbackH.transform;
            }

            if (spineBone != null)
            {
                Transform sm = CreateMeterMount(spineBone, "GermanSpineGear_1m");
                CreateStaticNoCol(sm, PrimitiveType.Cube, "YStrap_L", new Vector3(-0.08f, 0.08f, -0.11f), new Vector3(0.032f, 0.36f, 0.02f), leatherMat);
                CreateStaticNoCol(sm, PrimitiveType.Cube, "YStrap_R", new Vector3(0.08f, 0.08f, -0.11f), new Vector3(0.032f, 0.36f, 0.02f), leatherMat);

                if (isOfficer)
                {
                    CreateStaticNoCol(sm, PrimitiveType.Cube, "Officer_Binoculars", new Vector3(0f, 0.04f, 0.15f), new Vector3(0.13f, 0.065f, 0.09f), visorMat);
                    if (redMat != null)
                    {
                        CreateStaticNoCol(sm, PrimitiveType.Cube, "Officer_CollarInsignia", new Vector3(0f, 0.20f, 0.12f), new Vector3(0.14f, 0.04f, 0.045f), redMat);
                        CreateStaticNoCol(sm, PrimitiveType.Cylinder, "Officer_Armband", new Vector3(-0.23f, 0.08f, 0f), new Vector3(0.12f, 0.055f, 0.12f), redMat);
                    }
                }
                else if (role == EnemyRole.RadioOperator)
                {
                    // Real 3D Poly Haven vintage_radio_transceiver right-sized to 0.36m tall on back
                    GameObject radioModel = PlacePolyHavenProp(sm, "vintage_radio_transceiver", "German_RadioPack_3D", sm.position, 0f, 0.36f, null, false);
                    if (radioModel != null)
                    {
                        radioModel.transform.SetParent(sm, false);
                        radioModel.transform.localPosition = new Vector3(0f, -0.14f, -0.22f);
                        radioModel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    }
                    else
                    {
                        CreateStaticNoCol(sm, PrimitiveType.Cube, "RadioPack", new Vector3(0f, 0.04f, -0.20f), new Vector3(0.28f, 0.34f, 0.16f), rifleMat);
                    }
                    CreateStaticNoCol(sm, PrimitiveType.Cylinder, "WhipAntenna", new Vector3(0.10f, 0.56f, -0.20f), new Vector3(0.014f, 0.52f, 0.014f), stahlMat);
                }

                // Real 3D 1.00m Bolt-Action Rifle slung cleanly diagonally on back
                Transform rifleMount = new GameObject("GermanRifle_Slung").transform;
                rifleMount.SetParent(sm, false);
                rifleMount.localPosition = new Vector3(-0.04f, 0.04f, -0.19f);
                rifleMount.localRotation = Quaternion.Euler(48f, 180f, 14f);
                BuildRealBoltActionRifle(rifleMount, woodMat, rifleMat, withSuppressor: false, withScope: role == EnemyRole.WatchtowerSniper, targetLength: 1.00f);
            }

            if (hipsBone != null)
            {
                Transform hpm = CreateMeterMount(hipsBone, "GermanHipsGear_1m");
                Mesh gasMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_GasMaskCanister");
                if (gasMesh != null && role != EnemyRole.RadioOperator)
                    CreateMeshPart(hpm, "German_GasMaskCanister", gasMesh, stahlMat, new Vector3(-0.10f, 0.04f, -0.16f), new Vector3(0f, 0f, 72f), Vector3.one * 0.92f);

                CreateStaticNoCol(hpm, PrimitiveType.Cube, "BeltPouch_L", new Vector3(-0.13f, 0.03f, 0.12f), new Vector3(0.08f, 0.09f, 0.055f), leatherMat);
                CreateStaticNoCol(hpm, PrimitiveType.Cube, "BeltPouch_R", new Vector3(0.13f, 0.03f, 0.12f), new Vector3(0.08f, 0.09f, 0.055f), leatherMat);
            }
        }

        private static Transform BuildRealBoltActionRifle(Transform parent, Material woodMat, Material metalMat, bool withSuppressor, bool withScope, float targetLength = 1.02f)
        {
            GameObject riflePrefab = LoadPolyHavenModel("bolt_action_rifle_7_62");
            if (riflePrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(riflePrefab, parent);
                inst.name = "BoltActionRifle_3D";
                // Verified native bolt_action_rifle_7_62 length from .gltf JSON is 1.276m along local X
                const float nativeLength = 1.276f;
                float scale = targetLength / nativeLength;
                inst.transform.localScale = Vector3.one * scale;
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                // Verify live orientation so buttstock/wrap sits at -Z, scope at +Z/+Y, and trigger at (0,0,0)
                Transform wrapTf = FindBoneByPartialName(inst.transform, "wrap");
                Transform scopeTf = FindBoneByPartialName(inst.transform, "scope");
                if (wrapTf != null && scopeTf != null)
                {
                    Vector3 wLoc = parent.InverseTransformPoint(wrapTf.position);
                    Vector3 sLoc = parent.InverseTransformPoint(scopeTf.position);
                    if (sLoc.z < wLoc.z)
                    {
                        inst.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                        wLoc = parent.InverseTransformPoint(wrapTf.position);
                        sLoc = parent.InverseTransformPoint(scopeTf.position);
                    }
                    // From .gltf JSON: trigger center lies 68.1% from wrap (-0.477) toward scope (-0.201)
                    Vector3 triggerEst = Vector3.Lerp(wLoc, sLoc, 0.681f);
                    // Keep barrel vertically centered around y=0 near grip height
                    inst.transform.localPosition -= new Vector3(triggerEst.x, triggerEst.y - 0.055f, triggerEst.z);
                }
                else
                {
                    inst.transform.localPosition = new Vector3(0f, -0.02f, 0.15f);
                }

                // Real muzzle distance ahead of trigger (0.885m native from .gltf JSON)
                float muzzleZ = 0.885f * scale;
                if (withSuppressor)
                {
                    var supp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    supp.name = "Suppressor";
                    Object.DestroyImmediate(supp.GetComponent<Collider>());
                    supp.transform.SetParent(parent, false);
                    supp.transform.localPosition = new Vector3(0f, 0.015f, muzzleZ + 0.06f);
                    supp.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    supp.transform.localScale = new Vector3(0.034f, 0.10f, 0.034f);
                    supp.GetComponent<Renderer>().sharedMaterial = metalMat;
                }

                // NOTE: bolt_action_rifle_7_62 already includes a sculpted 3D scope — do NOT spawn a duplicate primitive cylinder!
                var muzzle = new GameObject("MuzzleSocket").transform;
                muzzle.SetParent(parent, false);
                muzzle.localPosition = new Vector3(0f, 0.015f, muzzleZ + (withSuppressor ? 0.17f : 0.02f));
                return muzzle;
            }

            return BuildBoltActionRifle(parent, woodMat, metalMat);
        }

        private static Terrain BuildNormandyTerrain(Transform parent)
        {
            const string terrainDir = "Assets/_Project/Art/Terrain";
            EnsureDirectory(terrainDir);
            string dataPath = $"{terrainDir}/Stage01_NormandyTerrain.asset";

            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, dataPath);
            }

            const int hmRes = 257;
            const int amRes = 256;
            const float width = 240f;
            const float height = 30f;
            const float length = 240f;

            data.heightmapResolution = hmRes;
            data.alphamapResolution = amRes;
            data.size = new Vector3(width, height, length);

            Vector3 origin = new Vector3(-120f, 0f, -60f);

            // Sculpt flat playable Normandy valley with rolling hills surrounding all horizons
            float[,] heights = new float[hmRes, hmRes];
            for (int y = 0; y < hmRes; y++)
            {
                float wz = origin.z + (y / (float)(hmRes - 1)) * length;
                for (int x = 0; x < hmRes; x++)
                {
                    float wx = origin.x + (x / (float)(hmRes - 1)) * width;

                    // Playable flat rectangle: x in [-28, 28], z in [-12, 80]
                    float dx = Mathf.Max(0f, Mathf.Abs(wx) - 28f);
                    float dz = 0f;
                    if (wz < -12f) dz = -12f - wz;
                    else if (wz > 80f) dz = wz - 80f;

                    float distOutside = Mathf.Sqrt(dx * dx + dz * dz);
                    float mask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distOutside / 36f));

                    float fbm =
                        Mathf.PerlinNoise(wx * 0.022f + 13.7f, wz * 0.022f + 4.1f) * 0.60f +
                        Mathf.PerlinNoise(wx * 0.055f + 2.3f, wz * 0.055f + 19.4f) * 0.28f +
                        Mathf.PerlinNoise(wx * 0.110f + 7.9f, wz * 0.110f + 8.2f) * 0.12f;

                    float ridgeLift = mask * (0.28f + fbm * 0.62f);
                    heights[y, x] = Mathf.Clamp01(ridgeLift);
                }
            }
            data.SetHeights(0, 0, heights);

            // 3 TerrainLayers (Grass/Mud, Gravel Road, Concrete/Rock)
            string photoDir = ProceduralPBRTextureFactory.PhotoTexturesDir;
            string texDir = ProceduralPBRTextureFactory.TexturesDir;
            Texture2D groundTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{photoDir}/Photo_NormandyGround.png");
            Texture2D groundNorm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/NormandyGround_Photo_Normal.png");
            Texture2D concTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{photoDir}/Photo_BunkerConcrete.png");
            Texture2D concNorm = AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/BunkerConcrete_Photo_Normal.png");

            TerrainLayer lGrass = CreateOrUpdateTerrainLayer($"{terrainDir}/Layer_NormandyGrass.terrainlayer", groundTex, groundNorm, new Vector2(10f, 10f), new Color(1.22f, 1.28f, 1.12f));
            TerrainLayer lGravel = CreateOrUpdateTerrainLayer($"{terrainDir}/Layer_GravelPath.terrainlayer", groundTex, groundNorm, new Vector2(6f, 6f), new Color(1.25f, 1.20f, 1.10f));
            TerrainLayer lRock = CreateOrUpdateTerrainLayer($"{terrainDir}/Layer_ConcreteRock.terrainlayer", concTex, concNorm, new Vector2(8f, 8f), new Color(1.18f, 1.18f, 1.14f));
            data.terrainLayers = new[] { lGrass, lGravel, lRock };

            // Paint smooth blended splatmaps
            float[,,] alpha = new float[amRes, amRes, 3];
            for (int y = 0; y < amRes; y++)
            {
                float wz = origin.z + (y / (float)(amRes - 1)) * length;
                for (int x = 0; x < amRes; x++)
                {
                    float wx = origin.x + (x / (float)(amRes - 1)) * width;
                    float slope = data.GetSteepness(x / (float)(amRes - 1), y / (float)(amRes - 1));

                    float wRoad = Mathf.Clamp01(1f - (Mathf.Abs(wx) - 3.6f) / 4.2f) * (wz > -18f && wz < 84f ? 1f : 0f);
                    float wPad = (Mathf.Abs(wx) < 17f && wz > 58f && wz < 77f) ? 0.82f : 0f;
                    float wSlope = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((slope - 14f) / 18f));
                    float wNoise = Mathf.PerlinNoise(wx * 0.08f + 5f, wz * 0.08f + 11f) * 0.25f;

                    float gravel = Mathf.Clamp01(wRoad + wNoise * 0.4f);
                    float rock = Mathf.Clamp01(Mathf.Max(wPad, wSlope));
                    float grass = Mathf.Clamp01(1f - Mathf.Max(gravel * 0.8f, rock));

                    float sum = Mathf.Max(0.0001f, grass + gravel + rock);
                    alpha[y, x, 0] = grass / sum;
                    alpha[y, x, 1] = gravel / sum;
                    alpha[y, x, 2] = rock / sum;
                }
            }
            data.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(data);

            GameObject terrainGo = Terrain.CreateTerrainGameObject(data);
            terrainGo.name = "Terrain_Normandy";
            terrainGo.transform.SetParent(parent, false);
            terrainGo.transform.position = origin;
            var terrain = terrainGo.GetComponent<Terrain>();
            Shader urpTerrain = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (urpTerrain != null)
            {
                string tMatPath = $"{MaterialsDir}/Mat_NormandyTerrain.mat";
                Material tMat = AssetDatabase.LoadAssetAtPath<Material>(tMatPath);
                if (tMat == null)
                {
                    tMat = new Material(urpTerrain);
                    AssetDatabase.CreateAsset(tMat, tMatPath);
                }
                terrain.materialTemplate = tMat;
            }
            terrain.shadowCastingMode = ShadowCastingMode.On;
            terrain.heightmapPixelError = 4f;
            return terrain;
        }

        private static TerrainLayer CreateOrUpdateTerrainLayer(string path, Texture2D diffuse, Texture2D normal, Vector2 tileSize, Color specularTint)
        {
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = diffuse;
            layer.normalMapTexture = normal;
            layer.normalScale = 1.15f;
            layer.tileSize = tileSize;
            layer.smoothness = 0.14f;
            layer.metallic = 0.0f;
            layer.diffuseRemapMax = specularTint;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static void ScatterNormandyLandscape(Transform parent, Terrain terrain, Material sandbagMat, Material concreteMat)
        {
            var treesRoot = new GameObject("Foliage_Trees3D").transform;
            treesRoot.SetParent(parent, false);

            // 34 real 3D conifer trees framing the perimeter ridges (zero obstruction to sniper sightlines!)
            Vector2[] treeCoords =
            {
                // North ridge behind bunker
                new(-34, 88), new(-22, 92), new(-10, 96), new(4, 94), new(18, 92), new(32, 88), new(46, 84),
                new(-42, 82), new(-16, 106), new(12, 108), new(26, 104), new(42, 98),
                // West woods
                new(-32, 4), new(-35, 18), new(-31, 32), new(-36, 46), new(-32, 60), new(-38, 72),
                new(-46, 12), new(-48, 28), new(-45, 48), new(-50, 64), new(-28, -10),
                // East woods
                new(32, 6), new(36, 20), new(33, 34), new(38, 48), new(34, 62), new(40, 74),
                new(46, 14), new(48, 30), new(46, 54), new(50, 68), new(29, -8)
            };
            for (int i = 0; i < treeCoords.Length; i++)
            {
                bool isFir = (i % 2 == 0);
                float h = 7.5f + (i % 5) * 1.25f;
                Vector3 wp = new Vector3(treeCoords[i].x, 0f, treeCoords[i].y);
                PlaceNormandyTree(treesRoot, isFir, $"Tree_{i:00}", wp, i * 47f, h, terrain);
            }

            // 14 mossy boulders along slopes & yard outskirts (~0.90m–1.50m)
            Vector2[] rockCoords =
            {
                new(-24, 16), new(-26, 36), new(-22, 56), new(-28, 70), new(-18, 82),
                new(24, 14), new(26, 28), new(28, 44), new(27, 62), new(19, 80),
                new(-9, 84), new(8, 86), new(-19, -4), new(20, -2)
            };
            for (int i = 0; i < rockCoords.Length; i++)
            {
                float h = 0.90f + (i % 4) * 0.20f;
                if (i % 2 == 0)
                    PlacePolyHavenProp(parent, "boulder_01", $"Boulder_{i:00}", new Vector3(rockCoords[i].x, 0f, rockCoords[i].y), i * 63f, h, terrain, true, addBoxCollider: true);
                else
                    PlacePolyHavenProp(parent, "rock_moss_set_01", $"MossRock_{i:00}", new Vector3(rockCoords[i].x, 0f, rockCoords[i].y), i * 51f, h * 1.15f, terrain, true, addBoxCollider: true);
            }

            // Perimeter chainlink fence runs on West & East boundaries (2.35m realistic height)
            for (float z = 8f; z <= 56f; z += 4.2f)
            {
                PlacePolyHavenProp(parent, "modular_chainlink_fence", $"Fence_W_{z:F0}", new Vector3(-25.5f, 0f, z), 90f, 2.35f, terrain, true);
                PlacePolyHavenProp(parent, "modular_chainlink_fence", $"Fence_E_{z:F0}", new Vector3(26.0f, 0f, z), 90f, 2.35f, terrain, true);
            }

            // Ground ferns (0.45–0.62m knee-high) & grass tufts (0.28–0.38m ankle/shin-high)
            var scatterRoot = new GameObject("GroundScatter_3D").transform;
            scatterRoot.SetParent(parent, false);
            for (int i = 0; i < 38; i++)
            {
                float ang = i * 2.39996f;
                float side = (i % 2 == 0) ? -1f : 1f;
                float wx = side * (4.6f + (i % 7) * 3.1f);
                float wz = 2f + (i * 1.95f) % 68f;
                // Keep Recon Car loop (x in [-6.8,6.8], z in [20,38]) & Panzer lane (x in [-11,11], z in [53,60]) clear!
                if (Mathf.Abs(wx) < 7.2f && wz > 19.5f && wz < 38.5f) continue;
                if (Mathf.Abs(wx) < 11.5f && wz > 52.5f && wz < 60.5f) continue;
                string slug = (i % 3 == 0) ? "fern_02" : "grass_medium_01";
                float h = (slug == "fern_02") ? (0.45f + (i % 3) * 0.08f) : (0.28f + (i % 4) * 0.03f);
                string tag = (slug == "fern_02") ? $"ScatterFern_{i:00}" : $"ScatterGrass_{i:00}";
                PlacePolyHavenProp(scatterRoot, slug, tag, new Vector3(wx, 0f, wz), ang * Mathf.Rad2Deg, h, terrain, true);
            }
        }

        private static GameObject PlaceNormandyTree(Transform parent, bool isFir, string name, Vector3 worldPos, float yawDeg, float height, Terrain terrain)
        {
            Mesh trunkMesh = WW2EquipmentMeshFactory.LoadMesh(isFir ? "WW2_NormandyFir_Trunk" : "WW2_NormandyPine_Trunk");
            Mesh foliageMesh = WW2EquipmentMeshFactory.LoadMesh(isFir ? "WW2_NormandyFir_Foliage" : "WW2_NormandyPine_Foliage");
            Material barkMat = LoadMat(isFir ? "Mat_Tree_FirBark" : "Mat_Tree_PineBark");
            Material folMat = LoadMat(isFir ? "Mat_Tree_FirFoliage" : "Mat_Tree_PineFoliage");

            if (trunkMesh == null || foliageMesh == null) return null;

            float groundY = terrain != null ? terrain.transform.position.y + terrain.SampleHeight(worldPos) : worldPos.y;
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(worldPos.x, groundY - 0.15f, worldPos.z);
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            float widthVar = height * (isFir ? 0.94f : 1.06f);
            root.transform.localScale = new Vector3(widthVar, height, widthVar);

            var trunkGo = new GameObject("Trunk");
            trunkGo.transform.SetParent(root.transform, false);
            trunkGo.AddComponent<MeshFilter>().sharedMesh = trunkMesh;
            var tMr = trunkGo.AddComponent<MeshRenderer>();
            tMr.sharedMaterial = barkMat;

            var folGo = new GameObject("Foliage");
            folGo.transform.SetParent(root.transform, false);
            folGo.AddComponent<MeshFilter>().sharedMesh = foliageMesh;
            var fMr = folGo.AddComponent<MeshRenderer>();
            fMr.sharedMaterial = folMat;

            return root;
        }

        private static GameObject LoadPolyHavenModel(string slug)
        {
            string dir = $"Assets/ThirdParty/PolyHaven_CC0/Models/{slug}";
            if (!Directory.Exists(dir)) return null;
            string[] files = Directory.GetFiles(dir, "*.gltf");
            if (files.Length == 0) files = Directory.GetFiles(dir, "*.glb");
            if (files.Length == 0) return null;
            string assetPath = files[0].Replace('\\', '/');
            return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        }

        /// <summary>
        /// Verified real-world dimensions measured directly from each Poly Haven .gltf JSON accessor min/max.
        /// Required because glTFast 6.10.0 imports with DontRecalculateBounds leaving sharedMesh.bounds == (0,0,0).
        /// </summary>
        private static void GetPolyHavenNativeSize(string slug, out Vector3 nativeSize, out float nativeMinY)
        {
            switch (slug)
            {
                case "barrel_03":                 nativeSize = new Vector3(0.634f, 0.930f, 0.639f); nativeMinY =  0.000f; return;
                case "boulder_01":                nativeSize = new Vector3(1.272f, 1.004f, 1.830f); nativeMinY = -0.074f; return;
                case "concrete_road_barrier":     nativeSize = new Vector3(1.545f, 0.831f, 0.639f); nativeMinY = -0.008f; return;
                case "bolt_action_rifle_7_62":    nativeSize = new Vector3(1.276f, 0.203f, 0.062f); nativeMinY = -0.070f; return;
                case "vintage_radio_transceiver": nativeSize = new Vector3(0.488f, 0.442f, 0.401f); nativeMinY = -0.111f; return;
                case "shrub_01":                  nativeSize = new Vector3(2.587f, 0.396f, 0.219f); nativeMinY = -0.009f; return;
                case "grass_medium_01":           nativeSize = new Vector3(0.240f, 0.280f, 0.240f); nativeMinY = -0.010f; return; // isolated single tuft
                case "fern_02":                   nativeSize = new Vector3(0.880f, 0.380f, 0.820f); nativeMinY = -0.020f; return; // isolated single fern
                case "compost_bags":              nativeSize = new Vector3(0.680f, 0.260f, 0.880f); nativeMinY =  0.000f; return; // isolated flat stacked bags
                case "old_military_crate":        nativeSize = new Vector3(0.810f, 0.280f, 0.490f); nativeMinY =  0.000f; return; // isolated _a crate
                case "modular_chainlink_fence":   nativeSize = new Vector3(3.906f, 2.523f, 1.115f); nativeMinY =  0.000f; return;
                case "modular_fort_01":           nativeSize = new Vector3(2.550f, 7.074f, 7.410f); nativeMinY =  0.000f; return; // wall_thin_straight_04
                case "modular_factory_facade":    nativeSize = new Vector3(3.000f, 3.000f, 0.250f); nativeMinY =  0.000f; return; // 3x3 wall panel
                case "rollershutter_door":        nativeSize = new Vector3(1.080f, 2.400f, 0.300f); nativeMinY =  0.000f; return;
                case "industrial_wall_lamp":      nativeSize = new Vector3(0.273f, 0.430f, 0.140f); nativeMinY = -0.215f; return;
                case "ammo_box":                  nativeSize = new Vector3(0.087f, 0.178f, 0.258f); nativeMinY =  0.000f; return;
                case "metal_jerrycan_green":      nativeSize = new Vector3(0.350f, 0.483f, 0.171f); nativeMinY =  0.000f; return;
                case "wooden_military_crate":     nativeSize = new Vector3(1.242f, 0.460f, 0.520f); nativeMinY =  0.000f; return;
                case "concrete_road_barrier_02":  nativeSize = new Vector3(1.565f, 1.112f, 0.442f); nativeMinY = -0.003f; return;
                case "rock_moss_set_01":          nativeSize = new Vector3(2.200f, 1.260f, 2.500f); nativeMinY = -0.500f; return; // isolated single rock
                default:                          nativeSize = Vector3.one; nativeMinY = 0f; return;
            }
        }

        private static readonly string[] GrassTuftVariants =
        {
            "grass_medium_01_tall_a_LOD0",
            "grass_medium_01_tall_b_LOD0",
            "grass_medium_01_tall_c_LOD0",
            "grass_medium_01_large_b_LOD0",
            "grass_medium_01_mid_b_LOD0",
            "grass_medium_01_mid_c_LOD0"
        };

        private static readonly string[] FernVariants = { "fern_02_a", "fern_02_b", "fern_02_c", "fern_02_d" };

        /// <summary>
        /// Isolates a single centered prop from multi-variant Poly Haven catalog .gltf sheets.
        /// </summary>
        private static void IsolateCatalogVariant(GameObject inst, string slug, int variantSeed, string isolateExactNode = null)
        {
            if (inst.transform.childCount == 0) return;

            if (!string.IsNullOrEmpty(isolateExactNode))
            {
                for (int i = 0; i < inst.transform.childCount; i++)
                {
                    Transform ch = inst.transform.GetChild(i);
                    bool keep = ch.name == isolateExactNode;
                    ch.gameObject.SetActive(keep);
                    if (keep) ch.localPosition = new Vector3(0f, 0f, 0f);
                }
                return;
            }

            if (slug == "rock_moss_set_01")
            {
                string keepName = $"rock_moss_set_01_rock0{(variantSeed % 6) + 1}";
                Transform kept = null;
                for (int i = 0; i < inst.transform.childCount; i++)
                {
                    Transform ch = inst.transform.GetChild(i);
                    bool match = ch.name == keepName;
                    if (!match && kept == null && i == inst.transform.childCount - 1) match = true;
                    ch.gameObject.SetActive(match);
                    if (match)
                    {
                        kept = ch;
                        ch.localPosition = new Vector3(0f, 0f, 0f);
                    }
                }
                return;
            }

            if (slug == "grass_medium_01")
            {
                string keepName = GrassTuftVariants[variantSeed % GrassTuftVariants.Length];
                Transform kept = null;
                for (int i = 0; i < inst.transform.childCount; i++)
                {
                    Transform ch = inst.transform.GetChild(i);
                    bool match = ch.name == keepName;
                    if (!match && kept == null && i == inst.transform.childCount - 1) match = true;
                    ch.gameObject.SetActive(match);
                    if (match)
                    {
                        kept = ch;
                        ch.localPosition = new Vector3(0f, ch.localPosition.y, 0f);
                    }
                }
            }
            else if (slug == "fern_02")
            {
                string keepName = FernVariants[variantSeed % FernVariants.Length];
                Transform kept = null;
                for (int i = 0; i < inst.transform.childCount; i++)
                {
                    Transform ch = inst.transform.GetChild(i);
                    bool match = ch.name == keepName;
                    if (!match && kept == null && i == inst.transform.childCount - 1) match = true;
                    ch.gameObject.SetActive(match);
                    if (match)
                    {
                        kept = ch;
                        ch.localPosition = new Vector3(0f, ch.localPosition.y, 0f);
                    }
                }
            }
            else if (slug == "old_military_crate")
            {
                for (int i = 0; i < inst.transform.childCount; i++)
                {
                    Transform ch = inst.transform.GetChild(i);
                    bool keep = ch.name.EndsWith("_a");
                    ch.gameObject.SetActive(keep);
                    if (keep) ch.localPosition += new Vector3(0.5f, 0f, 0f);
                }
            }
            else if (slug == "compost_bags")
            {
                for (int i = 0; i < inst.transform.childCount; i++)
                {
                    Transform ch = inst.transform.GetChild(i);
                    bool keep = ch.name == "compost_bags_floorstacked" || ch.name == "compost_bags_floor";
                    ch.gameObject.SetActive(keep);
                    if (keep) ch.localPosition += new Vector3(0.4f, 0f, 0f);
                }
            }
        }

        private static GameObject PlacePolyHavenProp(
            Transform parent, string slug, string instanceName,
            Vector3 worldPos, float yawDeg, float targetHeight,
            Terrain terrain, bool snapToTerrain,
            Material overrideMat = null, bool addBoxCollider = false,
            int layer = 0, bool isCover = false,
            Vector3? nonUniformScaleOverride = null,
            string isolateExactNode = null)
        {
            GameObject prefab = LoadPolyHavenModel(slug);
            if (prefab == null) return null;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = instanceName;
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one;

            // Isolate single prop from multi-variant catalog sheets
            int seed = Mathf.Abs(Mathf.RoundToInt(worldPos.x * 13f + worldPos.z * 7f));
            IsolateCatalogVariant(inst, slug, seed, isolateExactNode);

            var renderers = inst.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0)
            {
                Object.DestroyImmediate(inst);
                return null;
            }

            if (slug == "grass_medium_01" || slug == "fern_02")
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            if (overrideMat != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    var mats = new Material[renderers[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++) mats[m] = overrideMat;
                    renderers[i].sharedMaterials = mats;
                }
            }

            // Use verified native .gltf JSON dimensions (immune to glTFast DontRecalculateBounds zero bounds!)
            GetPolyHavenNativeSize(slug, out Vector3 nativeSize, out float nativeMinY);
            Vector3 finalScale;
            if (nonUniformScaleOverride.HasValue)
            {
                finalScale = nonUniformScaleOverride.Value;
            }
            else
            {
                float s = Mathf.Clamp(targetHeight / Mathf.Max(0.10f, nativeSize.y), 0.20f, 2.60f);
                finalScale = Vector3.one * s;
            }
            inst.transform.localScale = finalScale;

            float groundY = (snapToTerrain && terrain != null)
                ? terrain.transform.position.y + terrain.SampleHeight(worldPos)
                : worldPos.y;
            float minYWorld = nativeMinY * finalScale.y;
            inst.transform.position = new Vector3(worldPos.x, groundY - minYWorld, worldPos.z);

            if (layer != 0)
            {
                foreach (var tf in inst.GetComponentsInChildren<Transform>(true))
                    tf.gameObject.layer = layer;
            }

            if (addBoxCollider)
            {
                var bc = inst.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, nativeSize.y * 0.5f + nativeMinY, 0f);
                bc.size = nativeSize;
            }
            if (isCover) inst.AddComponent<CoverSurface>();
            return inst;
        }

        private static Bounds CalculateMeshBoundsInRootSpace(Transform root)
        {
            var mfs = root.GetComponentsInChildren<MeshFilter>(true);
            bool hasBounds = false;
            Bounds total = new Bounds(Vector3.zero, Vector3.zero);
            Matrix4x4 worldToRoot = root.worldToLocalMatrix;

            for (int i = 0; i < mfs.Length; i++)
            {
                Mesh mesh = mfs[i].sharedMesh;
                if (mesh == null) continue;
                Bounds mb = mesh.bounds;
                Matrix4x4 m = worldToRoot * mfs[i].transform.localToWorldMatrix;

                Vector3 c = mb.center;
                Vector3 e = mb.extents;
                for (int ix = -1; ix <= 1; ix += 2)
                for (int iy = -1; iy <= 1; iy += 2)
                for (int iz = -1; iz <= 1; iz += 2)
                {
                    Vector3 corner = m.MultiplyPoint3x4(c + new Vector3(e.x * ix, e.y * iy, e.z * iz));
                    if (!hasBounds) { total = new Bounds(corner, Vector3.zero); hasBounds = true; }
                    else total.Encapsulate(corner);
                }
            }

            if (!hasBounds) return new Bounds(Vector3.zero, Vector3.one * 0.5f);
            return total;
        }

        private static Vector3 CalculateApproxWorldBoundsSize(Transform root)
        {
            Bounds localB = CalculateMeshBoundsInRootSpace(root);
            Vector3 ls = root.lossyScale;
            return new Vector3(
                Mathf.Abs(localB.size.x * ls.x),
                Mathf.Abs(localB.size.y * ls.y),
                Mathf.Abs(localB.size.z * ls.z));
        }

        [MenuItem("SILENCE GUN/Verify Stage 1 Quality")]
        public static void VerifyStage1Quality()
        {
            int errors = 0;

            // 1. Check HumanoidRifleAnimator (Option A) OR legacy SoldierSkinnedAnimator units
            var humAnimators = Object.FindObjectsByType<HumanoidRifleAnimator>();
            if (humAnimators.Length > 0)
            {
                Debug.Log($"[VERIFY] Checking {humAnimators.Length} HumanoidRifleAnimator (Option A) units...");
                if (humAnimators.Length != 11)
                {
                    Debug.LogError($"[VERIFY FAIL] Expected 11 HumanoidRifleAnimator units (1 player + 7 base enemies + 2 recon crew + 1 tank commander), got {humAnimators.Length}!");
                    errors++;
                }

                foreach (var ha in humAnimators)
                {
                    bool isPlayerUnit = ha.gameObject.name == "Player_Agent";
                    var anim = ha.GetComponentInChildren<Animator>(true);
                    if (anim == null || !anim.isHuman || anim.avatar == null || !anim.avatar.isValid || anim.runtimeAnimatorController == null)
                    {
                        Debug.LogError($"[VERIFY FAIL] {ha.name}: Invalid Humanoid Animator! anim={(anim != null)}, isHuman={(anim != null && anim.isHuman)}, avatarValid={(anim != null && anim.avatar != null && anim.avatar.isValid)}, ctrl={(anim != null && anim.runtimeAnimatorController != null)}");
                        errors++;
                        continue;
                    }

                    if (anim.gameObject != ha.gameObject && anim.GetComponent<AnimatorIkRelay>() == null)
                    {
                        Debug.LogError($"[VERIFY FAIL] {ha.name}: Missing AnimatorIkRelay on child Animator '{anim.gameObject.name}'!");
                        errors++;
                    }

                    // Measure live Humanoid height
                    float height = 0f;
                    Transform headT = anim.GetBoneTransform(HumanBodyBones.Head);
                    Transform lFootT = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    Transform rFootT = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                    if (headT != null && (lFootT != null || rFootT != null))
                    {
                        float footY = (lFootT != null && rFootT != null) ? Mathf.Min(lFootT.position.y, rFootT.position.y) : (lFootT != null ? lFootT.position.y : rFootT.position.y);
                        height = (headT.position.y - footY) + 0.22f;
                    }
                    else
                    {
                        var smrsH = ha.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                        if (smrsH.Length > 0)
                        {
                            Bounds b = smrsH[0].bounds;
                            for (int bi = 1; bi < smrsH.Length; bi++) b.Encapsulate(smrsH[bi].bounds);
                            height = b.size.y;
                        }
                    }
                    Debug.Log($"[VERIFY] {ha.name}: Humanoid height={height:F2}m, avatar='{anim.avatar.name}', ctrl='{anim.runtimeAnimatorController.name}'");
                    if (height < 1.55f || height > 2.05f)
                    {
                        Debug.LogError($"[VERIFY FAIL] {ha.name}: Abnormal Humanoid height {height:F2}m (expected 1.55..2.05m)!");
                        errors++;
                    }

                    // Check URP Lit shaders & _BaseMap textures on all SkinnedMeshRenderers
                    var smrs = ha.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    bool anyBaseMap = false;
                    int badShaders = 0;
                    foreach (var smr in smrs)
                    {
                        foreach (var mat in smr.sharedMaterials)
                        {
                            if (mat == null || mat.shader == null) { badShaders++; continue; }
                            string sn = mat.shader.name;
                            if (sn == "Standard" || sn.Contains("InternalErrorShader"))
                            {
                                Debug.LogError($"[VERIFY FAIL] {ha.name}: Bad shader '{sn}' on material '{mat.name}'!");
                                badShaders++;
                            }
                            if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null) anyBaseMap = true;
                            else if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null) anyBaseMap = true;
                        }
                    }
                    errors += badShaders;
                    if (!anyBaseMap)
                    {
                        Debug.LogError($"[VERIFY FAIL] {ha.name}: No _BaseMap texture found on any SkinnedMeshRenderer material!");
                        errors++;
                    }

                    // Check ragdoll rigidbodies on enemies
                    if (!isPlayerUnit)
                    {
                        int rbCount = ha.GetComponentsInChildren<Rigidbody>(true).Length;
                        if (rbCount < 5)
                        {
                            Debug.LogError($"[VERIFY FAIL] {ha.name}: Expected >=5 ragdoll Rigidbodies, got {rbCount}!");
                            errors++;
                        }
                    }
                }
            }
            else
            {
                var animators = Object.FindObjectsByType<SoldierSkinnedAnimator>();
                Debug.Log($"[VERIFY] Checking {animators.Length} SoldierSkinnedAnimator units...");
                foreach (var sa in animators)
                {
                    var anim = sa.GetComponentInChildren<Animation>(true);
                    if (anim == null)
                    {
                        Debug.LogError($"[VERIFY FAIL] {sa.name}: Missing Animation component!");
                        errors++;
                        continue;
                    }
                    AnimationClip walkClip = null;
                    AnimationClip idleClip = null;
                    foreach (AnimationState st in anim)
                    {
                        if (st == null || st.clip == null) continue;
                        string n = st.name.ToLowerInvariant();
                        if (n.Contains("walk")) walkClip = st.clip;
                        if (n.Contains("idle")) idleClip = st.clip;
                    }
                    if (idleClip == null || walkClip == null || !idleClip.legacy || !walkClip.legacy)
                    {
                        Debug.LogError($"[VERIFY FAIL] {sa.name}: Invalid clips! idle={(idleClip != null ? idleClip.name : "NULL")} legacy={(idleClip != null && idleClip.legacy)}, walk={(walkClip != null ? walkClip.name : "NULL")} legacy={(walkClip != null && walkClip.legacy)}");
                        errors++;
                    }
                }
            }

            // 2. Live sample Walk clip on Player_Agent to prove limbs genuinely rotate (ZERO T-Pose!)
            GameObject player = GameObject.Find("Player_Agent");
            if (player != null)
            {
                // 2a. Verify Player layer isolation from enemy LOS raycasts
                Debug.Log($"[VERIFY] Player_Agent layer={player.layer} (expected {SilenceGunProjectSetup.LayerPlayer} 'Player')");
                if (player.layer != SilenceGunProjectSetup.LayerPlayer)
                {
                    Debug.LogError($"[VERIFY FAIL] Player_Agent is on layer {player.layer}, expected {SilenceGunProjectSetup.LayerPlayer} ('Player')!");
                    errors++;
                }
                int playerLayerBit = 1 << SilenceGunProjectSetup.LayerPlayer;
                foreach (var enemyAgent in Object.FindObjectsByType<EnemyStealthAgent>())
                {
                    var eso = new SerializedObject(enemyAgent);
                    var maskProp = eso.FindProperty("visionObstacleMask");
                    if (maskProp != null && (maskProp.intValue & playerLayerBit) != 0)
                    {
                        Debug.LogError($"[VERIFY FAIL] Enemy '{enemyAgent.name}' visionObstacleMask includes Player layer!");
                        errors++;
                    }
                }

                // 2b. Verify rifle orientation & trigger centering inside Rifle_IK_Mount
                Transform rMount = FindBoneByPartialName(player.transform, "rifle_ik_mount");
                if (rMount != null)
                {
                    Transform wrapTf = FindBoneByPartialName(rMount, "wrap");
                    Transform scopeTf = FindBoneByPartialName(rMount, "scope");
                    Transform muzzleTf = FindBoneByPartialName(rMount, "muzzlesocket");
                    Vector3 wLoc = wrapTf != null ? rMount.InverseTransformPoint(wrapTf.position) : Vector3.zero;
                    Vector3 sLoc = scopeTf != null ? rMount.InverseTransformPoint(scopeTf.position) : Vector3.zero;
                    Vector3 trigEst = (wrapTf != null && scopeTf != null) ? Vector3.Lerp(wLoc, sLoc, 0.681f) : Vector3.zero;
                    Vector3 mLoc = muzzleTf != null ? rMount.InverseTransformPoint(muzzleTf.position) : Vector3.zero;
                    Debug.Log($"[VERIFY] Rifle Geometry (Rifle_IK_Mount local): wrap={wLoc}, triggerEst={trigEst}, scope={sLoc}, muzzle={mLoc}");
                    if (wrapTf != null && wLoc.z >= -0.08f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Rifle wrap/buttstock Z={wLoc.z:F2}m (expected < -0.08m)!");
                        errors++;
                    }
                    if (wrapTf != null && scopeTf != null && Mathf.Abs(trigEst.z) > 0.12f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Rifle trigger Z={trigEst.z:F2}m is not centered at grip!");
                        errors++;
                    }
                    if (scopeTf != null && sLoc.y <= 0.01f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Rifle scope Y={sLoc.y:F2}m is not on top (+Y)!");
                        errors++;
                    }
                    if (muzzleTf != null && mLoc.z <= 0.40f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Rifle MuzzleSocket Z={mLoc.z:F2}m (expected > 0.40m)!");
                        errors++;
                    }
                }

                Animation pAnim = player.GetComponentInChildren<Animation>(true);
                Transform lLeg = FindBoneByPartialName(player.transform, "leftupleg");
                Transform rLeg = FindBoneByPartialName(player.transform, "rightupleg");
                Transform lArm = FindBoneByPartialName(player.transform, "leftarm");
                Transform rArm = FindBoneByPartialName(player.transform, "rightarm");

                if (pAnim != null && lLeg != null && rLeg != null && lArm != null && rArm != null)
                {
                    AnimationState walkState = pAnim["Walk"];
                    if (walkState != null)
                    {
                        pAnim.Stop();
                        walkState.enabled = true;
                        walkState.weight = 1f;
                        walkState.time = 0f;
                        pAnim.Sample();
                        Quaternion ll0 = lLeg.localRotation, rl0 = rLeg.localRotation, la0 = lArm.localRotation, ra0 = rArm.localRotation;

                        walkState.time = 0.35f;
                        pAnim.Sample();
                        float dLL = Quaternion.Angle(ll0, lLeg.localRotation);
                        float dRL = Quaternion.Angle(rl0, rLeg.localRotation);
                        float dLA = Quaternion.Angle(la0, lArm.localRotation);
                        float dRA = Quaternion.Angle(ra0, rArm.localRotation);
                        float maxDelta = Mathf.Max(Mathf.Max(dLL, dRL), Mathf.Max(dLA, dRA));
                        Debug.Log($"[VERIFY] Walk Clip Limb Rotation Deltas (t=0 -> 0.35s): LeftLeg={dLL:F1}°, RightLeg={dRL:F1}°, LeftArm={dLA:F1}°, RightArm={dRA:F1}° (max={maxDelta:F1}°)");
                        if (maxDelta < 10f)
                        {
                            Debug.LogError($"[VERIFY FAIL] Max limb rotation delta is only {maxDelta:F1}° (< 10°) — character may still be stuck in T-Pose!");
                            errors++;
                        }
                        // Restore Idle pose for clean scene start
                        walkState.enabled = false;
                        if (pAnim["Idle"] != null) { pAnim.Play("Idle"); pAnim.Sample(); }
                    }
                }

                // 3. Verify Head bone lossyScale & attached gear bounds (no 0.01x/100x Mixamo scale bug!)
                Transform headBone = FindBoneByPartialName(player.transform, "head");
                if (headBone != null)
                    Debug.Log($"[VERIFY] Player Head bone lossyScale={headBone.lossyScale}");
                foreach (string gearName in new[] { "Allied_M1Helmet", "Allied_GhillieCape", "BoltActionRifle_3D" })
                {
                    Transform g = FindBoneByPartialName(player.transform, gearName.ToLowerInvariant());
                    if (g != null)
                    {
                        Vector3 sz;
                        if (gearName == "BoltActionRifle_3D")
                        {
                            GetPolyHavenNativeSize("bolt_action_rifle_7_62", out Vector3 ns, out _);
                            Vector3 ls = g.lossyScale;
                            sz = new Vector3(Mathf.Abs(ns.x * ls.x), Mathf.Abs(ns.y * ls.y), Mathf.Abs(ns.z * ls.z));
                        }
                        else
                        {
                            sz = CalculateApproxWorldBoundsSize(g);
                        }
                        Debug.Log($"[VERIFY] Player Gear '{gearName}' world size={sz} (localScale={g.localScale})");
                        if (gearName == "BoltActionRifle_3D")
                        {
                            float maxDim = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
                            if (maxDim < 0.90f || maxDim > 1.12f || g.localScale.x > 1.0f)
                            {
                                Debug.LogError($"[VERIFY FAIL] Rifle '{gearName}' max dim={maxDim:F2}m, scale={g.localScale}");
                                errors++;
                            }
                        }
                        else if (sz.magnitude < 0.08f || sz.magnitude > 1.8f)
                        {
                            Debug.LogError($"[VERIFY FAIL] Player Gear '{gearName}' abnormal world size {sz}!");
                            errors++;
                        }
                    }
                }
            }

            // 3b. Strict Environment Prop Scale Guardrails (using verified native .gltf dimensions!)
            int checkedGrass = 0, checkedFern = 0, checkedShrub = 0, checkedBarrel = 0, checkedBarrier = 0, checkedRifle = 0, checkedRadio = 0;
            Vector3 sampleGrass = Vector3.zero, sampleFern = Vector3.zero, sampleShrub = Vector3.zero, sampleBarrel = Vector3.zero, sampleBarrier = Vector3.zero, sampleRadio = Vector3.zero;
            foreach (Transform tf in Object.FindObjectsByType<Transform>())
            {
                string n = tf.name;
                Vector3 ls = new Vector3(Mathf.Abs(tf.lossyScale.x), Mathf.Abs(tf.lossyScale.y), Mathf.Abs(tf.lossyScale.z));
                if (n.StartsWith("Grass_") || n.StartsWith("ScatterGrass_"))
                {
                    GetPolyHavenNativeSize("grass_medium_01", out Vector3 ns, out _);
                    Vector3 sz = Vector3.Scale(ns, ls);
                    sampleGrass = sz; checkedGrass++;
                    if (sz.y > 0.55f || tf.localScale.x > 1.6f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Giant Grass '{n}' size={sz}, scale={tf.localScale}");
                        errors++;
                    }
                }
                else if (n.StartsWith("Fern_") || n.StartsWith("ScatterFern_"))
                {
                    GetPolyHavenNativeSize("fern_02", out Vector3 ns, out _);
                    Vector3 sz = Vector3.Scale(ns, ls);
                    sampleFern = sz; checkedFern++;
                    if (sz.y > 0.75f || tf.localScale.x > 1.9f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Giant Fern '{n}' size={sz}, scale={tf.localScale}");
                        errors++;
                    }
                }
                else if (n.StartsWith("Shrub_"))
                {
                    GetPolyHavenNativeSize("shrub_01", out Vector3 ns, out _);
                    Vector3 sz = Vector3.Scale(ns, ls);
                    sampleShrub = sz; checkedShrub++;
                    float maxW = Mathf.Max(sz.x, sz.z);
                    if (sz.y > 1.15f || maxW > 2.6f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Giant Shrub '{n}' size={sz}, scale={tf.localScale}");
                        errors++;
                    }
                }
                else if (n == "FuelBarrel_3D")
                {
                    GetPolyHavenNativeSize("barrel_03", out Vector3 ns, out _);
                    Vector3 sz = Vector3.Scale(ns, ls);
                    sampleBarrel = sz; checkedBarrel++;
                    if (sz.y < 0.80f || sz.y > 1.15f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Abnormal FuelBarrel_3D size={sz}, scale={tf.localScale}");
                        errors++;
                    }
                }
                else if (n == "BunkerBarrier_L")
                {
                    GetPolyHavenNativeSize("concrete_road_barrier", out Vector3 ns, out _);
                    Vector3 sz = Vector3.Scale(ns, ls);
                    sampleBarrier = sz; checkedBarrier++;
                    if (sz.y < 0.80f || sz.y > 1.15f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Abnormal BunkerBarrier_L size={sz}, scale={tf.localScale}");
                        errors++;
                    }
                }
                else if (n == "BoltActionRifle_3D")
                {
                    GetPolyHavenNativeSize("bolt_action_rifle_7_62", out Vector3 ns, out _);
                    Vector3 sz = Vector3.Scale(ns, ls);
                    checkedRifle++;
                    float maxDim = Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
                    if (maxDim < 0.90f || maxDim > 1.12f || tf.localScale.x > 1.0f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Abnormal Rifle '{tf.parent?.name}/{n}' maxDim={maxDim:F2}m, scale={tf.localScale}");
                        errors++;
                    }
                }
                else if (n == "German_RadioPack_3D")
                {
                    GetPolyHavenNativeSize("vintage_radio_transceiver", out Vector3 ns, out _);
                    Vector3 sz = Vector3.Scale(ns, ls);
                    sampleRadio = sz; checkedRadio++;
                    if (sz.y < 0.25f || sz.y > 0.50f)
                    {
                        Debug.LogError($"[VERIFY FAIL] Abnormal Radio '{n}' size={sz}, scale={tf.localScale}");
                        errors++;
                    }
                }
            }
            Debug.Log($"[VERIFY] Scale Guardrails: Grass({checkedGrass})={sampleGrass}, Fern({checkedFern})={sampleFern}, Shrub({checkedShrub})={sampleShrub}, Barrel({checkedBarrel})={sampleBarrel}, Barrier({checkedBarrier})={sampleBarrier}, Rifles={checkedRifle}, Radio({checkedRadio})={sampleRadio}");

            // 3c. Verify Anti-Flicker Bloom Settings
            Volume postVol = Object.FindAnyObjectByType<Volume>();
            if (postVol != null && postVol.sharedProfile != null && postVol.sharedProfile.TryGet(out Bloom bloom))
            {
                Debug.Log($"[VERIFY] Bloom: threshold={bloom.threshold.value:F2}, intensity={bloom.intensity.value:F2}, clamp={bloom.clamp.value:F2}, highQualityFiltering={bloom.highQualityFiltering.value}");
                if (bloom.clamp.value > 5f || !bloom.highQualityFiltering.value)
                {
                    Debug.LogError($"[VERIFY FAIL] Bloom anti-flicker NOT active! clamp={bloom.clamp.value}, hq={bloom.highQualityFiltering.value}");
                    errors++;
                }
            }
            else
            {
                Debug.LogError("[VERIFY FAIL] Post-process Volume/Bloom missing!");
                errors++;
            }

            // 4. Verify Terrain, HDRI Skybox, ReflectionProbe & Poly Haven prop count
            Terrain ter = Object.FindAnyObjectByType<Terrain>();
            ReflectionProbe rp = Object.FindAnyObjectByType<ReflectionProbe>();
            string skyShader = RenderSettings.skybox != null && RenderSettings.skybox.shader != null ? RenderSettings.skybox.shader.name : "NONE";
            bool hasSkyTex = RenderSettings.skybox != null && RenderSettings.skybox.HasProperty("_MainTex") && RenderSettings.skybox.GetTexture("_MainTex") != null;
            int realProps = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>())
            {
                string rn = r.gameObject.name;
                if (r.transform.root != null && (r.gameObject.name.Contains("Tree") || r.gameObject.name.Contains("Shrub") || r.gameObject.name.Contains("Fern") || r.gameObject.name.Contains("Grass") || r.gameObject.name.Contains("Boulder") || r.gameObject.name.Contains("Fence") || r.gameObject.name.Contains("Crate") || r.gameObject.name.Contains("Barrel") || r.gameObject.name.Contains("Sandbag") || r.gameObject.name.Contains("Barrier") || r.gameObject.name.Contains("Rifle")))
                    realProps++;
            }

            Debug.Log($"[VERIFY] Environment: Terrain={(ter != null ? "OK" : "MISSING")}, Skybox={skyShader} (HDRI Tex={hasSkyTex}), ReflectionProbe={(rp != null ? "OK" : "MISSING")}, EnvNamedRenderers={realProps}");
            if (ter == null) { Debug.LogError("[VERIFY FAIL] Missing Unity Terrain!"); errors++; }
            if (rp == null) { Debug.LogError("[VERIFY FAIL] Missing ReflectionProbe!"); errors++; }
            if (skyShader != "Skybox/Panoramic" || !hasSkyTex) { Debug.LogError($"[VERIFY FAIL] Expected Skybox/Panoramic with HDRI texture, got {skyShader} (tex={hasSkyTex})!"); errors++; }

            // 5. Verify all 34 Normandy 3D trees & all 11 Poly Haven CC0 models
            GameObject treesRoot = GameObject.Find("Foliage_Trees3D");
            int treeCount = treesRoot != null ? treesRoot.transform.childCount : 0;
            Debug.Log($"[VERIFY] Normandy 3D Conifer Trees count={treeCount}");
            if (treeCount < 30) { Debug.LogError($"[VERIFY FAIL] Expected >=30 Normandy trees, got {treeCount}"); errors++; }

            string[] requiredModels =
            {
                "shrub_01", "fern_02", "grass_medium_01", "concrete_road_barrier",
                "compost_bags", "boulder_01", "modular_chainlink_fence",
                "old_military_crate", "barrel_03", "bolt_action_rifle_7_62",
                "vintage_radio_transceiver",
                "modular_fort_01", "modular_factory_facade", "rollershutter_door",
                "industrial_wall_lamp", "ammo_box", "metal_jerrycan_green",
                "wooden_military_crate", "concrete_road_barrier_02", "rock_moss_set_01"
            };
            int okModels = 0;
            foreach (string slug in requiredModels)
            {
                GameObject mp = LoadPolyHavenModel(slug);
                int meshCount = mp != null ? mp.GetComponentsInChildren<MeshFilter>(true).Length : 0;
                if (mp != null && meshCount > 0) okModels++;
                else { Debug.LogError($"[VERIFY FAIL] Poly Haven model '{slug}' missing or has 0 meshes!"); errors++; }
            }
            Debug.Log($"[VERIFY] Poly Haven CC0 models imported cleanly: {okModels}/{requiredModels.Length}");

            // 6. Verify Modern Mobile URP Features (SSAO + Decal + LightProbeGroup + TacticalCompassUI)
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/Mobile_Renderer.asset");
            bool hasSsao = false, hasDecal = false;
            if (rendererData != null && rendererData.rendererFeatures != null)
            {
                for (int i = 0; i < rendererData.rendererFeatures.Count; i++)
                {
                    if (rendererData.rendererFeatures[i] is ScreenSpaceAmbientOcclusion) hasSsao = true;
                    if (rendererData.rendererFeatures[i] is DecalRendererFeature) hasDecal = true;
                }
            }
            LightProbeGroup lpg = Object.FindAnyObjectByType<LightProbeGroup>();
            TacticalCompassUI compass = Object.FindAnyObjectByType<TacticalCompassUI>();
            Debug.Log($"[VERIFY] Modern Rendering & HUD: SSAO={hasSsao}, Decal={hasDecal}, LightProbes={(lpg != null ? lpg.probePositions.Length : 0)}, Compass={(compass != null ? "OK" : "MISSING")}");
            if (!hasSsao) { Debug.Log("[VERIFY] SSAO_Mobile intentionally disabled on Mobile_Renderer.asset for Android stability."); }
            if (!hasDecal) { Debug.Log("[VERIFY] Decal_Mobile intentionally disabled on Mobile_Renderer.asset for Android stability."); }
            if (lpg == null || lpg.probePositions.Length == 0) { Debug.LogError("[VERIFY FAIL] Missing LightProbeGroup!"); errors++; }
            if (compass == null) { Debug.LogError("[VERIFY FAIL] Missing TacticalCompassUI!"); errors++; }

            // 7. Verify Phase 1+2 Gameplay Systems (Radar, SoundMasking, AmmoResupply, Prone State, Zoomed-Out TPS Camera)
            var radar = Object.FindAnyObjectByType<TacticalRadarUI>();
            var masking = Object.FindAnyObjectByType<SoundMaskingManager>();
            int resupplyCount = Object.FindObjectsByType<AmmoResupplyCrate>().Length;
            var camCtrl = Object.FindAnyObjectByType<TacticalCameraController>();
            float camDist = 0f;
            if (camCtrl != null)
            {
                var cso = new SerializedObject(camCtrl);
                var dp = cso.FindProperty("tpsDistance");
                if (dp != null) camDist = dp.floatValue;
            }
            bool hasProneParam = false;
            bool hasReloadLayerMask = false;
            bool baseHasReload = false;
            bool enemyCtrlOk = false;
            var humCtrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(OptionAAssetPipeline.SniperControllerPath);
            if (humCtrl != null)
            {
                foreach (var p in humCtrl.parameters)
                    if (p.name == "Prone") hasProneParam = true;

                if (humCtrl.layers != null && humCtrl.layers.Length >= 2)
                {
                    AvatarMask mask = humCtrl.layers[1].avatarMask;
                    if (mask != null
                        && !mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body)
                        && !mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg)
                        && !mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg)
                        && mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm)
                        && mask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm))
                    {
                        hasReloadLayerMask = true;
                    }
                    foreach (var st in humCtrl.layers[0].stateMachine.states)
                    {
                        if (st.state != null && st.state.name == "Reload") baseHasReload = true;
                    }
                }
            }
            var enemyCtrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(OptionAAssetPipeline.EnemyControllerPath);
            if (enemyCtrl != null && enemyCtrl.layers != null && enemyCtrl.layers.Length >= 2 && enemyCtrl.layers[1].avatarMask != null)
            {
                bool eBaseReload = false;
                foreach (var st in enemyCtrl.layers[0].stateMachine.states)
                    if (st.state != null && st.state.name == "Reload") eBaseReload = true;
                enemyCtrlOk = !eBaseReload;
            }
            bool hasProneFbx = File.Exists("Assets/ThirdParty/OptionA_FreeAAA/Animations/Mixamo_Rifle/Prone_Idle.fbx");
            Debug.Log($"[VERIFY] Phase 1+2 Gameplay: Radar={(radar != null)}, SoundMasking={(masking != null)}, AmmoCrates={resupplyCount}, CamDist={camDist:F1}m, ProneParam={hasProneParam}, ProneFBX={hasProneFbx}, ArmsReloadMask={hasReloadLayerMask}, BaseHasReload={baseHasReload}, EnemyCtrlOK={enemyCtrlOk}");
            if (radar == null) { Debug.LogError("[VERIFY FAIL] Missing TacticalRadarUI!"); errors++; }
            if (masking == null) { Debug.LogError("[VERIFY FAIL] Missing SoundMaskingManager!"); errors++; }
            if (resupplyCount < 2) { Debug.LogError($"[VERIFY FAIL] Expected >=2 AmmoResupplyCrate, got {resupplyCount}!"); errors++; }
            if (camDist < 4.8f) { Debug.LogError($"[VERIFY FAIL] TacticalCameraController tpsDistance={camDist:F2}m (expected >= 4.8m zoomed-out)!"); errors++; }
            if (!hasProneParam) { Debug.LogError("[VERIFY FAIL] WW2_Sniper_Humanoid.controller missing 'Prone' parameter!"); errors++; }
            if (!hasReloadLayerMask || baseHasReload) { Debug.LogError($"[VERIFY FAIL] Posture-safe Reload Layer invalid! ArmsReloadMask={hasReloadLayerMask}, BaseHasReload={baseHasReload}"); errors++; }
            if (!enemyCtrlOk) { Debug.LogError("[VERIFY FAIL] WW2_Enemy_Humanoid.controller missing or invalid!"); errors++; }

            if (errors == 0)
                Debug.Log("[VERIFY PASS] ALL Stage 1 quality checks PASSED (0 errors)!");
            else
                Debug.LogError($"[VERIFY DONE] {errors} verification issue(s) found!");
        }

        private static void BuildOutpostLightProbes(Transform parent)
        {
            var lpgGo = new GameObject("LightProbes_Outpost");
            lpgGo.transform.SetParent(parent, false);
            var lpg = lpgGo.AddComponent<LightProbeGroup>();
            var positions = new System.Collections.Generic.List<Vector3>();
            for (float x = -22f; x <= 22f; x += 11f)
            for (float z = 0f; z <= 72f; z += 12f)
            {
                positions.Add(new Vector3(x, 0.9f, z));
                positions.Add(new Vector3(x, 4.2f, z));
            }
            lpg.probePositions = positions.ToArray();

            GameObject bunker = GameObject.Find("Structure_CommandBunker");
            if (bunker != null) GameObjectUtility.SetStaticEditorFlags(bunker, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
            GameObject tower = GameObject.Find("Watchtower_East");
            if (tower != null) GameObjectUtility.SetStaticEditorFlags(tower, StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
        }

        private static void InstantiateOptionAHumanoid(
            GameObject root, Transform visRoot, GameObject charPrefab, RuntimeAnimatorController ctrl,
            bool isPlayer, bool isOfficer, bool isRadio, Material woodMat, Material rifleMat,
            out Transform muzzleTransform, out Rigidbody[] ragdollBodies, out Collider[] ragdollColliders, out Rigidbody impulseBody)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab, visRoot);
            inst.name = isPlayer ? "WW2_AlliedSniper_Humanoid" : (isOfficer ? "WW2_GermanOfficer_Humanoid" : isRadio ? "WW2_GermanRadio_Humanoid" : "WW2_GermanInfantry_Humanoid");
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            Animator anim = inst.GetComponentInChildren<Animator>(true);
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Measure live character height & normalize uniformly (Allied=1.78m, German=1.80m), feet resting on y=0
            float targetHeight = isPlayer ? 1.78f : 1.80f;
            float measuredHeight = 0f;
            float footWorldY = inst.transform.position.y;
            if (anim.isHuman)
            {
                Transform headT = anim.GetBoneTransform(HumanBodyBones.Head);
                Transform lFootT = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform rFootT = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                if (headT != null && (lFootT != null || rFootT != null))
                {
                    footWorldY = (lFootT != null && rFootT != null)
                        ? Mathf.Min(lFootT.position.y, rFootT.position.y)
                        : (lFootT != null ? lFootT.position.y : rFootT.position.y);
                    measuredHeight = (headT.position.y - footWorldY) + 0.22f;
                }
            }
            if (measuredHeight < 0.05f)
            {
                var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                if (smrs.Length > 0)
                {
                    Bounds b = smrs[0].bounds;
                    for (int bi = 1; bi < smrs.Length; bi++) b.Encapsulate(smrs[bi].bounds);
                    measuredHeight = b.size.y;
                    footWorldY = b.min.y;
                }
            }
            if (measuredHeight > 0.05f)
            {
                float normScale = targetHeight / measuredHeight;
                inst.transform.localScale = Vector3.one * normScale;
                // Re-measure foot Y relative to visRoot to ground character precisely
                float postFootY = inst.transform.position.y;
                if (anim.isHuman)
                {
                    Transform lFootT = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                    Transform rFootT = anim.GetBoneTransform(HumanBodyBones.RightFoot);
                    if (lFootT != null || rFootT != null)
                        postFootY = (lFootT != null && rFootT != null) ? Mathf.Min(lFootT.position.y, rFootT.position.y) : (lFootT != null ? lFootT.position.y : rFootT.position.y);
                }
                else
                {
                    var smrs = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    if (smrs.Length > 0)
                    {
                        Bounds b = smrs[0].bounds;
                        for (int bi = 1; bi < smrs.Length; bi++) b.Encapsulate(smrs[bi].bounds);
                        postFootY = b.min.y;
                    }
                }
                float deltaY = visRoot.position.y - postFootY;
                if (Mathf.Abs(deltaY) < 2.5f)
                    inst.transform.localPosition += new Vector3(0f, deltaY, 0f);
            }

            // Ensure every SkinnedMeshRenderer updates reliably when animated
            foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;

            // Parent Rifle_IK_Mount directly under visRoot (clean 1:1 meter scale; LateUpdate locks it to RightHand->LeftHand palms!)
            var riflePivot = new GameObject("Rifle_IK_Mount").transform;
            riflePivot.SetParent(visRoot, false);
            riflePivot.localPosition = new Vector3(0.15f, 1.25f, 0.30f);
            riflePivot.localRotation = Quaternion.identity;
            muzzleTransform = BuildRealBoltActionRifle(riflePivot, woodMat, rifleMat, withSuppressor: isPlayer, withScope: isPlayer, targetLength: isPlayer ? 1.02f : 1.00f);

            // Attach layered grounded WW2 Hero Sniper costume (scrim hood, scarf, ghillie cape, webbing, pack & camo rifle wrap)
            if (isPlayer && anim.isHuman)
            {
                Material scrimCapeMat = LoadMat("Mat_SniperScrimCape") ?? LoadMat("Mat_WW2_AlliedSniper_Cape");
                Material scarfMat = LoadMat("Mat_SniperScarf") ?? LoadMat("Mat_WW2_AlliedSniper_Cape");
                Material webMat = LoadMat("Mat_SniperWebbing") ?? LoadMat("Mat_LeatherWebbing");
                Material helmetPaintMat = LoadMat("Mat_WW2_AlliedSniper_Helmet") ?? rifleMat;

                Transform headBoneP = anim.GetBoneTransform(HumanBodyBones.Head);
                Transform chestBoneP = anim.GetBoneTransform(HumanBodyBones.UpperChest)
                    ?? anim.GetBoneTransform(HumanBodyBones.Chest)
                    ?? anim.GetBoneTransform(HumanBodyBones.Spine);
                Transform hipsBoneP = anim.GetBoneTransform(HumanBodyBones.Hips);

                if (headBoneP != null)
                {
                    Transform hm = CreateMeterMount(headBoneP, "HeroSniperHeadGear_1m");
                    Mesh hoodMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_SniperHood");
                    if (hoodMesh != null)
                        CreateMeshPart(hm, "Hero_SniperHood", hoodMesh, scrimCapeMat, new Vector3(0f, 0.11f, -0.02f), Vector3.zero, Vector3.one * 0.96f);
                    Mesh scarfMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_SniperScarf");
                    if (scarfMesh != null)
                        CreateMeshPart(hm, "Hero_SniperScarf", scarfMesh, scarfMat, new Vector3(0f, -0.03f, 0.0f), Vector3.zero, Vector3.one * 0.96f);
                }

                if (chestBoneP != null)
                {
                    Transform cm = CreateMeterMount(chestBoneP, "HeroSniperChestGear_1m");
                    Mesh capeMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_SniperGhillieCape");
                    if (capeMesh != null)
                        CreateMeshPart(cm, "Hero_GhillieCape", capeMesh, scrimCapeMat, new Vector3(0f, 0.14f, -0.03f), new Vector3(4f, 0f, 0f), Vector3.one * 0.92f);

                    // Cross-body leather bandolier + 3 rifle ammo pouches + olive rucksack & rolled groundsheet
                    var strap = CreateStaticNoCol(cm, PrimitiveType.Cube, "Hero_BandolierStrap", new Vector3(0f, 0.02f, 0.13f), new Vector3(0.055f, 0.42f, 0.035f), webMat);
                    strap.transform.localRotation = Quaternion.Euler(0f, 0f, 34f);
                    CreateStaticNoCol(cm, PrimitiveType.Cube, "Hero_Pouch_L", new Vector3(-0.11f, -0.10f, 0.14f), new Vector3(0.07f, 0.11f, 0.05f), webMat);
                    CreateStaticNoCol(cm, PrimitiveType.Cube, "Hero_Pouch_C", new Vector3( 0.00f, -0.11f, 0.15f), new Vector3(0.07f, 0.11f, 0.05f), webMat);
                    CreateStaticNoCol(cm, PrimitiveType.Cube, "Hero_Pouch_R", new Vector3( 0.11f, -0.10f, 0.14f), new Vector3(0.07f, 0.11f, 0.05f), webMat);

                    // Back canvas field rucksack + rolled sleeping mat
                    CreateStaticNoCol(cm, PrimitiveType.Cube, "Hero_Rucksack", new Vector3(0f, -0.04f, -0.19f), new Vector3(0.28f, 0.30f, 0.13f), scarfMat);
                    var bedroll = CreateStaticNoCol(cm, PrimitiveType.Cylinder, "Hero_Bedroll", new Vector3(0f, 0.14f, -0.20f), new Vector3(0.09f, 0.18f, 0.09f), scrimCapeMat);
                    bedroll.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                }

                if (hipsBoneP != null)
                {
                    Transform hpm = CreateMeterMount(hipsBoneP, "HeroSniperHipGear_1m");
                    CreateStaticNoCol(hpm, PrimitiveType.Cube, "Hero_Canteen", new Vector3(0.18f, -0.02f, -0.05f), new Vector3(0.08f, 0.13f, 0.06f), helmetPaintMat);
                    CreateStaticNoCol(hpm, PrimitiveType.Cube, "Hero_BinocPouch", new Vector3(-0.18f, 0.00f, 0.04f), new Vector3(0.10f, 0.12f, 0.08f), webMat);
                }

                // Subtle burlap camo scrim wraps along sniper rifle barrel & optical scope
                CreateStaticNoCol(riflePivot, PrimitiveType.Cylinder, "Rifle_ScrimCloth_A", new Vector3(0f, 0.02f, 0.38f), new Vector3(0.052f, 0.09f, 0.052f), scrimCapeMat).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                CreateStaticNoCol(riflePivot, PrimitiveType.Cylinder, "Rifle_ScrimCloth_B", new Vector3(0f, 0.02f, 0.62f), new Vector3(0.048f, 0.07f, 0.048f), scarfMat).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // Attach vintage radio transceiver backpack on German Radio Operator
            if (isRadio && !isPlayer && anim.isHuman)
            {
                Transform chestBone = anim.GetBoneTransform(HumanBodyBones.UpperChest)
                    ?? anim.GetBoneTransform(HumanBodyBones.Chest)
                    ?? anim.GetBoneTransform(HumanBodyBones.Spine);
                if (chestBone != null)
                {
                    Transform backMount = CreateMeterMount(chestBone, "GermanRadioPack_1m");
                    GameObject radioModel = PlacePolyHavenProp(backMount, "vintage_radio_transceiver", "German_RadioPack_3D", backMount.position, 0f, 0.36f, null, false);
                    if (radioModel != null)
                    {
                        radioModel.transform.SetParent(backMount, false);
                        radioModel.transform.localPosition = new Vector3(0f, -0.08f, -0.22f);
                        radioModel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    }
                    CreateStaticNoCol(backMount, PrimitiveType.Cylinder, "WhipAntenna", new Vector3(0.10f, 0.56f, -0.20f), new Vector3(0.014f, 0.52f, 0.014f), rifleMat);
                }
            }

            var lookTarget = new GameObject("AimLookTarget").transform;
            lookTarget.SetParent(root.transform, false);
            lookTarget.localPosition = new Vector3(0f, 1.55f, 8f);

            OptionAAssetPipeline.BuildRagdollRig(anim, out ragdollBodies, out ragdollColliders, out impulseBody);

            var humAnim = root.AddComponent<HumanoidRifleAnimator>();
            // Leave hand IK grips null so arms animate cleanly from Mixamo clips while LateUpdate locks rifle onto RightHand->LeftHand palms!
            humAnim.Configure(anim, null, null, lookTarget, isPlayer, ragdollBodies, ragdollColliders, impulseBody, riflePivot);
            humAnim.SetHasNativeProneClip(File.Exists("Assets/ThirdParty/OptionA_FreeAAA/Animations/Mixamo_Rifle/Prone_Idle.fbx"));
        }

        private static Transform FindBoneByPartialName(Transform root, string partialLower)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                string n = all[i].name.ToLowerInvariant();
                if (n == partialLower || n.EndsWith(":" + partialLower) || n.EndsWith("_" + partialLower))
                    return all[i];
            }
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name.ToLowerInvariant().Contains(partialLower))
                    return all[i];
            }
            return null;
        }

        private static void AddBoneHitbox(Transform bone, string name, Vector3 localOffset, float radius, EnemyDamageReceiver receiver, HitZone zone, float mult)
        {
            var go = new GameObject(name);
            go.layer = SilenceGunProjectSetup.LayerEnemyHitbox;
            go.transform.SetParent(bone, false);
            go.transform.localPosition = localOffset;
            var col = go.AddComponent<SphereCollider>();
            col.radius = radius;
            go.AddComponent<HitboxPart>().Configure(receiver, zone, mult);
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        private static void AddDropShadow(Text txt)
        {
            if (txt == null) return;
            var sh = txt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.78f);
            sh.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static void BuildExplosiveProp(
            Transform parent, string name, Vector3 pos, float yaw,
            string polySlug, float targetHeight, Material overrideMat, Material scorchMat,
            LayerMask enemyMask, bool isAmmoCrate, string groupId, float scale)
        {
            var go = new GameObject(name);
            go.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            Collider col;
            if (isAmmoCrate)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, targetHeight * 0.5f, 0f);
                bc.size = new Vector3(1.1f, targetHeight, 0.72f);
                col = bc;
            }
            else
            {
                var cc = go.AddComponent<CapsuleCollider>();
                cc.center = new Vector3(0f, targetHeight * 0.5f, 0f);
                cc.height = targetHeight;
                cc.radius = 0.36f;
                col = cc;
            }

            Renderer[] renderers;
            GameObject realProp = PlacePolyHavenProp(go.transform, polySlug, $"{name}_3D", pos, yaw, targetHeight, null, false, overrideMat: overrideMat);
            if (realProp != null)
            {
                renderers = realProp.GetComponentsInChildren<Renderer>();
            }
            else
            {
                var prim = GameObject.CreatePrimitive(isAmmoCrate ? PrimitiveType.Cube : PrimitiveType.Cylinder);
                Object.DestroyImmediate(prim.GetComponent<Collider>());
                prim.transform.SetParent(go.transform, false);
                prim.transform.localPosition = new Vector3(0f, targetHeight * 0.5f, 0f);
                prim.transform.localScale = isAmmoCrate ? new Vector3(1.05f, targetHeight, 0.68f) : new Vector3(0.64f, targetHeight * 0.5f, 0.64f);
                if (overrideMat != null) prim.GetComponent<Renderer>().sharedMaterial = overrideMat;
                renderers = new[] { prim.GetComponent<Renderer>() };
            }

            go.AddComponent<ExplosiveBarrelGimmick>().Configure(enemyMask, renderers, col, isAmmoCrate, groupId, scale, scorchMat);
        }

        private static void BuildReconCar(
            Transform envRoot, Transform wpRoot, GameObject[] crew,
            LayerMask enemyMask, Material scorchMat)
        {
            Material hullMat = LoadMat("Mat_VehicleDunkelgelb") ?? LoadMat("Mat_CoverConcrete");
            Material tireMat = LoadMat("Mat_VehicleTireRubber") ?? LoadMat("Mat_DarkRecess");
            Material weakMat = LoadMat("Mat_VehicleWeakpoint") ?? LoadMat("Mat_FuelBarrelRed");
            Material glassMat = LoadMat("Mat_VehicleViewport") ?? LoadMat("Mat_DarkRecess");

            Mesh hullMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_ReconCar_Hull");
            Mesh wheelMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_Vehicle_Wheel");

            var carRoot = new GameObject("Vehicle_ReconCar");
            carRoot.transform.SetParent(envRoot, false);
            carRoot.transform.position = new Vector3(-4.8f, 0f, 22f);
            carRoot.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            var hullTf = new GameObject("Recon_HullVisual").transform;
            hullTf.SetParent(carRoot.transform, false);
            var hullObj = new GameObject("Recon_HullMesh");
            hullObj.transform.SetParent(hullTf, false);
            hullObj.AddComponent<MeshFilter>().sharedMesh = hullMesh;
            var hullMr = hullObj.AddComponent<MeshRenderer>();
            hullMr.sharedMaterial = hullMat;
            var hullCol = hullObj.AddComponent<BoxCollider>();
            hullCol.center = new Vector3(0f, 0.78f, 0f);
            hullCol.size = new Vector3(1.85f, 1.05f, 4.05f);
            hullObj.AddComponent<SurfaceMaterialTag>().Configure(SurfaceMaterialType.Metal);

            // Windshield glass panel
            CreateStaticNoCol(hullTf, PrimitiveType.Cube, "Recon_Windshield", new Vector3(0f, 1.32f, 0.36f), new Vector3(1.26f, 0.28f, 0.08f), glassMat).transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);

            // 4 individually destructible Tires!
            Vector3[] wOffsets =
            {
                new Vector3(-0.92f, 0.42f,  1.22f),
                new Vector3( 0.92f, 0.42f,  1.22f),
                new Vector3(-0.92f, 0.42f, -1.16f),
                new Vector3( 0.92f, 0.42f, -1.16f)
            };
            string[] wNames = { "Tire_FL", "Tire_FR", "Tire_RL", "Tire_RR" };
            var wheelTfs = new Transform[4];
            var reconComp = carRoot.AddComponent<TacticalReconVehicle>();

            for (int i = 0; i < 4; i++)
            {
                var wGo = new GameObject(wNames[i]);
                wGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
                wGo.transform.SetParent(hullTf, false);
                wGo.transform.localPosition = wOffsets[i];
                wGo.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                var wMr = wGo.AddComponent<MeshRenderer>();
                wMr.sharedMaterial = tireMat;
                var wCol = wGo.AddComponent<SphereCollider>();
                wCol.radius = 0.46f;
                wGo.AddComponent<VehicleWeakPoint>().Configure(
                    VehiclePartType.Tire, "정찰차 타이어", 40f, 0.0f, true,
                    "타이어 파열 · 기동 불능!", wGo.transform, recon: reconComp);
                wheelTfs[i] = wGo.transform;
            }

            // Front Engine Grille weak point
            var engGo = new GameObject("Recon_EngineGrille");
            engGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            engGo.transform.SetParent(hullTf, false);
            engGo.transform.localPosition = new Vector3(0f, 0.78f, 1.98f);
            var engVis = CreateStaticNoCol(engGo.transform, PrimitiveType.Cube, "GrilleMesh", Vector3.zero, new Vector3(0.96f, 0.42f, 0.14f), glassMat);
            engGo.AddComponent<BoxCollider>().size = new Vector3(1.05f, 0.50f, 0.25f);
            engGo.AddComponent<VehicleWeakPoint>().Configure(
                VehiclePartType.EngineGrille, "엔진 그릴", 55f, 0.0f, true,
                "엔진 과열 · 정지!", engVis.transform, recon: reconComp);

            // Rear External Fuel Jerrycan weak point (explodes vehicle!)
            var fuelGo = new GameObject("Recon_FuelJerrycan");
            fuelGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            fuelGo.transform.SetParent(hullTf, false);
            fuelGo.transform.localPosition = new Vector3(0f, 0.94f, -2.02f);
            var fuelVis = CreateStaticNoCol(fuelGo.transform, PrimitiveType.Cube, "JerrycanMesh", Vector3.zero, new Vector3(0.56f, 0.54f, 0.28f), weakMat);
            fuelGo.AddComponent<BoxCollider>().size = new Vector3(0.66f, 0.62f, 0.36f);
            fuelGo.AddComponent<VehicleWeakPoint>().Configure(
                VehiclePartType.ExternalFuelTank, "외부 연료통", 45f, 0.0f, true,
                "정찰차 연료통 대폭발!", fuelVis.transform, recon: reconComp);

            var smokeAnchor = new GameObject("Recon_SmokeAnchor").transform;
            smokeAnchor.SetParent(hullTf, false);
            smokeAnchor.localPosition = new Vector3(0f, 1.15f, 1.55f);

            Transform[] wps =
            {
                MakeWp(wpRoot, "Wp_Recon_1", new Vector3(-4.8f, 0f, 22f)),
                MakeWp(wpRoot, "Wp_Recon_2", new Vector3( 5.2f, 0f, 22f)),
                MakeWp(wpRoot, "Wp_Recon_3", new Vector3( 5.2f, 0f, 36f)),
                MakeWp(wpRoot, "Wp_Recon_4", new Vector3(-4.8f, 0f, 36f))
            };
            reconComp.Configure(wps, hullTf, wheelTfs, smokeAnchor, new[] { hullMr }, scorchMat, crew, enemyMask);
        }

        private static void BuildPanzerTank(
            Transform envRoot, Transform wpRoot, GameObject commander,
            LayerMask enemyMask, Material scorchMat)
        {
            Material hullMat = LoadMat("Mat_VehiclePanzergrau") ?? LoadMat("Mat_CraneIron");
            Material weakMat = LoadMat("Mat_VehicleWeakpoint") ?? LoadMat("Mat_FuelBarrelRed");
            Material glassMat = LoadMat("Mat_VehicleViewport") ?? LoadMat("Mat_DarkRecess");

            Mesh hullMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_Panzer_Hull");
            Mesh turretMesh = WW2EquipmentMeshFactory.LoadMesh("WW2_Panzer_Turret");

            var tankRoot = new GameObject("Vehicle_PanzerIV");
            tankRoot.transform.SetParent(envRoot, false);
            tankRoot.transform.position = new Vector3(-9.0f, 0f, 56.5f);
            tankRoot.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            var tankComp = tankRoot.AddComponent<TacticalPanzerTank>();

            // Armored Hull (deflects shots with ricochet!)
            var hullGo = new GameObject("Panzer_HullArmor");
            hullGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            hullGo.transform.SetParent(tankRoot.transform, false);
            hullGo.AddComponent<MeshFilter>().sharedMesh = hullMesh;
            var hullMr = hullGo.AddComponent<MeshRenderer>();
            hullMr.sharedMaterial = hullMat;
            var hullCol = hullGo.AddComponent<BoxCollider>();
            hullCol.center = new Vector3(0f, 0.96f, 0.1f);
            hullCol.size = new Vector3(2.90f, 1.48f, 5.45f);
            hullGo.AddComponent<SurfaceMaterialTag>().Configure(SurfaceMaterialType.HeavyArmor);
            hullGo.AddComponent<VehicleWeakPoint>().Configure(
                VehiclePartType.HeavyArmorHull, "중장갑 차체", 999f, 99f, false,
                "장갑 도탄", hullGo.transform, tank: tankComp);

            // Turret (rotates slowly scanning approach)
            var turretTf = new GameObject("Panzer_Turret").transform;
            turretTf.SetParent(tankRoot.transform, false);
            turretTf.localPosition = new Vector3(0f, 1.56f, 0.25f);
            var turretMeshGo = new GameObject("Panzer_TurretMesh");
            turretMeshGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            turretMeshGo.transform.SetParent(turretTf, false);
            turretMeshGo.AddComponent<MeshFilter>().sharedMesh = turretMesh;
            var turretMr = turretMeshGo.AddComponent<MeshRenderer>();
            turretMr.sharedMaterial = hullMat;
            var turretCol = turretMeshGo.AddComponent<BoxCollider>();
            turretCol.center = new Vector3(0f, 0.44f, 0f);
            turretCol.size = new Vector3(1.80f, 0.80f, 2.25f);
            turretMeshGo.AddComponent<VehicleWeakPoint>().Configure(
                VehiclePartType.HeavyArmorHull, "전차 포탑 장갑", 999f, 99f, false,
                "장갑 도탄", turretMeshGo.transform, tank: tankComp);

            // Weak Point 1: Front Driver Vision Slit (kills driver & opens commander hatch!)
            var slitGo = new GameObject("Panzer_DriverViewport");
            slitGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            slitGo.transform.SetParent(tankRoot.transform, false);
            slitGo.transform.localPosition = new Vector3(0.56f, 1.46f, 2.34f);
            var slitVis = CreateStaticNoCol(slitGo.transform, PrimitiveType.Cube, "ViewportGlass", Vector3.zero, new Vector3(0.46f, 0.16f, 0.10f), glassMat);
            slitGo.AddComponent<BoxCollider>().size = new Vector3(0.58f, 0.26f, 0.28f);
            slitGo.AddComponent<VehicleWeakPoint>().Configure(
                VehiclePartType.DriverViewport, "조종석 관측창", 50f, 0.0f, true,
                "조종수 관통 · 전차 정지!", slitVis.transform, tank: tankComp);

            // Weak Point 2: Pivoting Commander Hatch
            var hatchPivot = new GameObject("Panzer_CommanderHatchPivot").transform;
            hatchPivot.SetParent(turretTf, false);
            hatchPivot.localPosition = new Vector3(0f, 1.12f, -0.62f);
            var hatchGo = new GameObject("Panzer_CommanderHatch");
            hatchGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            hatchGo.transform.SetParent(hatchPivot, false);
            hatchGo.transform.localPosition = new Vector3(0f, 0.04f, 0.28f);
            var hatchVis = CreateStaticNoCol(hatchGo.transform, PrimitiveType.Cylinder, "HatchLid", Vector3.zero, new Vector3(0.58f, 0.06f, 0.58f), weakMat);
            hatchGo.AddComponent<BoxCollider>().size = new Vector3(0.68f, 0.22f, 0.68f);
            hatchGo.AddComponent<VehicleWeakPoint>().Configure(
                VehiclePartType.CommanderHatch, "전차장 해치", 50f, 0.0f, true,
                "전차장 해치 무력화!", hatchVis.transform, tank: tankComp);

            // Weak Point 3: Rear External Fuel Drums (triggers engine fire -> 2s secondary ammo-rack explosion!)
            var fuelGo = new GameObject("Panzer_RearFuelDrums");
            fuelGo.layer = SilenceGunProjectSetup.LayerSabotageTarget;
            fuelGo.transform.SetParent(tankRoot.transform, false);
            fuelGo.transform.localPosition = new Vector3(0f, 1.48f, -2.76f);
            var drumL = CreateStaticNoCol(fuelGo.transform, PrimitiveType.Cylinder, "FuelDrum_L", new Vector3(-0.62f, 0f, 0f), new Vector3(0.46f, 0.48f, 0.46f), weakMat);
            drumL.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var drumR = CreateStaticNoCol(fuelGo.transform, PrimitiveType.Cylinder, "FuelDrum_R", new Vector3( 0.62f, 0f, 0f), new Vector3(0.46f, 0.48f, 0.46f), weakMat);
            drumR.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            fuelGo.AddComponent<BoxCollider>().size = new Vector3(2.15f, 0.58f, 0.62f);
            fuelGo.AddComponent<VehicleWeakPoint>().Configure(
                VehiclePartType.ExternalFuelTank, "후면 연료통", 55f, 0.0f, true,
                "연료통 관통 · 탄약고 유폭 임박!", fuelGo.transform, tank: tankComp);

            var smokeAnchor = new GameObject("Panzer_SmokeAnchor").transform;
            smokeAnchor.SetParent(tankRoot.transform, false);
            smokeAnchor.localPosition = new Vector3(0f, 1.72f, -2.1f);

            Transform[] wps =
            {
                MakeWp(wpRoot, "Wp_Panzer_1", new Vector3(-9.0f, 0f, 56.5f)),
                MakeWp(wpRoot, "Wp_Panzer_2", new Vector3( 9.0f, 0f, 56.5f))
            };
            tankComp.Configure(wps, turretTf, hatchPivot, commander, smokeAnchor, new[] { hullMr, turretMr }, scorchMat, enemyMask);
        }
    }
}
