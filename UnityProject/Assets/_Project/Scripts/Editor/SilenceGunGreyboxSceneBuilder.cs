using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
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
    public static class SilenceGunGreyboxSceneBuilder
    {
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string WeaponsDir = "Assets/_Project/Data/Weapons";
        private const string ScenePath = "Assets/_Project/Scenes/Phase1_GreyboxPrototype.unity";

        public static void BuildAllAndConfigure()
        {
            SilenceGunProjectSetup.ApplyAndroidProjectSettings();
            BuildAll();
        }

        [MenuItem("SILENCE GUN/2. Build Phase 1 Greybox Scene & Assets")]
        public static void BuildAll()
        {
            SilenceGunProjectSetup.EnsureLayers();
            EnsureDirectory(MaterialsDir);
            EnsureDirectory(WeaponsDir);
            EnsureDirectory("Assets/_Project/Scenes");

            // 1. Materials (URP Lit)
            Material groundMat = CreateOrUpdateLitMaterial("Mat_Ground", new Color(0.28f, 0.31f, 0.25f), 0.1f, 0.0f);
            Material coverMat = CreateOrUpdateLitMaterial("Mat_CoverConcrete", new Color(0.46f, 0.46f, 0.44f), 0.12f, 0.0f);
            Material foliageMat = CreateOrUpdateLitMaterial("Mat_FoliageStealth", new Color(0.13f, 0.28f, 0.14f, 0.72f), 0.08f, 0.0f, transparent: true);
            Material playerMat = CreateOrUpdateLitMaterial("Mat_PlayerOlive", new Color(0.24f, 0.33f, 0.22f), 0.2f, 0.0f);
            Material enemyMat = CreateOrUpdateLitMaterial("Mat_EnemyGrey", new Color(0.36f, 0.37f, 0.40f), 0.2f, 0.0f);
            Material officerMat = CreateOrUpdateLitMaterial("Mat_OfficerCrimson", new Color(0.48f, 0.20f, 0.18f), 0.25f, 0.0f);
            Material helmetMat = CreateOrUpdateLitMaterial("Mat_HelmetSteel", new Color(0.20f, 0.22f, 0.24f), 0.65f, 0.78f);
            Material rifleMat = CreateOrUpdateLitMaterial("Mat_RifleMetal", new Color(0.14f, 0.14f, 0.16f), 0.55f, 0.7f);
            Material markerMat = CreateOrUpdateLitMaterial("Mat_RangeMarker", new Color(0.82f, 0.68f, 0.22f), 0.2f, 0.0f);

            // 2. Weapon ScriptableObjects
            WeaponDefinitionSO deLisle = CreateOrUpdateWeapon(
                "DeLisle_Carbine.asset",
                "De Lisle Commando Carbine",
                "1943 / 영국",
                semiAuto: false,
                damage: 115f,
                muzzleVel: 260f,
                gravityScale: 1.8f,
                penetration: 0.45f,
                noiseRadius: 4f,
                sway: 0.50f,
                breathDur: 5.0f,
                boltCycle: 1.15f,
                magSize: 5,
                impulse: 14f,
                minZoom: 2.5f,
                maxZoom: 6.0f);

            WeaponDefinitionSO kar98k = CreateOrUpdateWeapon(
                "Kar98k_Schalldaempfer.asset",
                "Kar98k Custom \"Schalldämpfer\"",
                "1944 / 독일",
                semiAuto: false,
                damage: 135f,
                muzzleVel: 580f,
                gravityScale: 1.1f,
                penetration: 1.0f,
                noiseRadius: 9f,
                sway: 0.58f,
                breathDur: 4.5f,
                boltCycle: 1.25f,
                magSize: 5,
                impulse: 22f,
                minZoom: 3.0f,
                maxZoom: 8.0f);

            WeaponPartSO opticsPart = CreateOrUpdatePart("Part_Optics_ZF39.asset", "ZF39 광학 조준경 (3x-8x)", PartSlot.Optics, minZoom: 3f, maxZoom: 8f);
            WeaponPartSO suppressorPart = CreateOrUpdatePart("Part_Suppressor_Std.asset", "표준 소음 챔버", PartSlot.Suppressor, noiseDelta: -1f, velDelta: -10f);
            WeaponPartSO barrelPart = CreateOrUpdatePart("Part_Barrel_Std.asset", "표준 정밀 총열", PartSlot.Barrel, velDelta: 15f, penDelta: 0.05f);
            WeaponPartSO stockPart = CreateOrUpdatePart("Part_Stock_Wood.asset", "전술 우드 개머리판", PartSlot.StockTrigger, swayMult: 0.92f, breathDelta: 0.5f, boltMult: 0.95f);

            // 3. Create New Scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lighting & Sky
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.25f;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.68f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.39f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.21f, 0.19f);

            // Managers
            new GameObject("[TimeScaleManager]").AddComponent<TimeScaleManager>();
            new GameObject("[ImpactVfxSpawner]").AddComponent<ImpactVfxSpawner>();

            // Ground Range (220m long)
            var envRoot = new GameObject("Environment_Range");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground_220m";
            ground.transform.SetParent(envRoot.transform);
            ground.transform.position = new Vector3(0f, -0.5f, 95f);
            ground.transform.localScale = new Vector3(70f, 1f, 220f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            // Cover Walls (Layer 8: Cover)
            CreateCoverWall(envRoot.transform, "Cover_StartWall_L", new Vector3(-2.6f, 0.6f, 5.5f), new Vector3(3.6f, 1.2f, 0.6f), coverMat);
            CreateCoverWall(envRoot.transform, "Cover_StartWall_R", new Vector3(3.4f, 0.6f, 7.5f), new Vector3(4.0f, 1.2f, 0.6f), coverMat);
            CreateCoverWall(envRoot.transform, "Cover_MidWall", new Vector3(-5.0f, 0.8f, 16f), new Vector3(4.5f, 1.6f, 0.8f), coverMat);
            CreateCoverWall(envRoot.transform, "Backstop_Wall", new Vector3(0f, 6f, 168f), new Vector3(55f, 12f, 2f), coverMat);

            // Foliage Stealth Zones (Layer 10: StealthZone)
            CreateFoliageBush(envRoot.transform, "StealthBush_Start", new Vector3(-4.2f, 0.8f, 3.2f), new Vector3(3.2f, 1.6f, 3.2f), foliageMat);
            CreateFoliageBush(envRoot.transform, "StealthBush_Approach", new Vector3(0.4f, 0.8f, 10.5f), new Vector3(2.8f, 1.6f, 3.0f), foliageMat);

            // Distance Markers
            CreateRangeMarker(envRoot.transform, "Marker_40m", 40f, markerMat);
            CreateRangeMarker(envRoot.transform, "Marker_75m", 75f, markerMat);
            CreateRangeMarker(envRoot.transform, "Marker_110m", 110f, markerMat);
            CreateRangeMarker(envRoot.transform, "Marker_145m", 145f, markerMat);

            // Player Rig
            var playerGo = new GameObject("Player_Agent");
            playerGo.transform.position = new Vector3(0f, 0f, 0f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0.9f, 0f);

            var playerVisual = new GameObject("VisualRoot");
            playerVisual.transform.SetParent(playerGo.transform, false);

            var pBody = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            pBody.name = "Body";
            Object.DestroyImmediate(pBody.GetComponent<Collider>());
            pBody.transform.SetParent(playerVisual.transform, false);
            pBody.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            pBody.transform.localScale = new Vector3(0.55f, 0.9f, 0.45f);
            pBody.GetComponent<Renderer>().sharedMaterial = playerMat;

            var pRifle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pRifle.name = "SuppressedRifle_Proxy";
            Object.DestroyImmediate(pRifle.GetComponent<Collider>());
            pRifle.transform.SetParent(playerVisual.transform, false);
            pRifle.transform.localPosition = new Vector3(0.28f, 1.18f, 0.48f);
            pRifle.transform.localScale = new Vector3(0.08f, 0.12f, 1.15f);
            pRifle.GetComponent<Renderer>().sharedMaterial = rifleMat;

            var muzzleGo = new GameObject("MuzzleSocket");
            muzzleGo.transform.SetParent(pRifle.transform, false);
            muzzleGo.transform.localPosition = new Vector3(0f, 0.1f, 0.56f);

            var eyeAnchor = new GameObject("ScopeEyeAnchor");
            eyeAnchor.transform.SetParent(playerGo.transform, false);
            eyeAnchor.transform.localPosition = new Vector3(0.05f, 1.56f, 0.25f);

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 450f;
            cam.fieldOfView = 62f;
            camGo.AddComponent<AudioListener>();

            // Layer Masks
            int coverMask = 1 << SilenceGunProjectSetup.LayerCover;
            int enemyMask = 1 << SilenceGunProjectSetup.LayerEnemyHitbox;
            int clipMask = (1 << 0) | coverMask;
            int bulletHitMask = (1 << 0) | coverMask | enemyMask | (1 << SilenceGunProjectSetup.LayerSabotageTarget);

            // Player Components
            var camController = playerGo.AddComponent<TacticalCameraController>();
            camController.Configure(cam, playerGo.transform, eyeAnchor.transform, clipMask);

            var bulletCamDirector = playerGo.AddComponent<BulletCamDirector>();
            bulletCamDirector.Configure(camController);

            var ballistics = playerGo.AddComponent<BallisticsSimulator>();

            var scopeController = playerGo.AddComponent<OpticalScopeController>();
            scopeController.Configure(camController, bulletHitMask);

            var weaponController = playerGo.AddComponent<WeaponController>();
            weaponController.Configure(
                camController,
                scopeController,
                ballistics,
                bulletCamDirector,
                muzzleGo.transform,
                new[] { deLisle, kar98k },
                new[] { opticsPart, suppressorPart, barrelPart, stockPart },
                bulletHitMask);

            var locomotion = playerGo.AddComponent<SmartStealthLocomotion>();
            locomotion.Configure(camController, playerVisual.transform, coverMask, enemyMask);

            var inputBridge = playerGo.AddComponent<PlayerInputBridge>();
            inputBridge.Configure(locomotion, camController, scopeController, weaponController, bulletCamDirector);

            // Articulated Enemy Dummies (5 total)
            var enemiesRoot = new GameObject("Enemies_RangeDummies");
            // 1. Back-turned close guard behind cover for one-tap silent assassination
            CreateEnemyDummy(enemiesRoot.transform, "보초병 (배후 암살용)", new Vector3(3.2f, 0f, 9.2f), yawDeg: 0f, critical: false, withHelmet: false, enemyMat, officerMat, helmetMat);
            // 2. 40m Standard target
            CreateEnemyDummy(enemiesRoot.transform, "보초병 (40m)", new Vector3(-3.5f, 0f, 40f), yawDeg: 180f, critical: false, withHelmet: false, enemyMat, officerMat, helmetMat);
            // 3. 75m Heavy Helmet (Deflects De Lisle, Penetrated by Kar98k!)
            CreateEnemyDummy(enemiesRoot.transform, "중장갑 헬멧병 (75m)", new Vector3(2.8f, 0f, 75f), yawDeg: 180f, critical: false, withHelmet: true, enemyMat, officerMat, helmetMat);
            // 4. 110m Critical Officer (Triggers Bullet Cam even on torso!)
            CreateEnemyDummy(enemiesRoot.transform, "무전 장교 (110m)", new Vector3(-1.8f, 0f, 110f), yawDeg: 180f, critical: true, withHelmet: false, enemyMat, officerMat, helmetMat);
            // 5. 145m Heavy Helmet Officer
            CreateEnemyDummy(enemiesRoot.transform, "지휘 장교 · 철모 (145m)", new Vector3(4.5f, 0f, 145f), yawDeg: 180f, critical: true, withHelmet: true, enemyMat, officerMat, helmetMat);

            // EventSystem (New Input System UI module!)
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Build Complete 2-Mode Mobile HUD Canvas
            BuildHUDCanvas(inputBridge);

            // Save Scene & Register in Build Settings
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[SILENCE GUN] Phase 1 Greybox Scene built successfully at {ScenePath}");
        }

        private static void CreateCoverWall(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = SilenceGunProjectSetup.LayerCover;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.AddComponent<CoverSurface>();
        }

        private static void CreateFoliageBush(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = SilenceGunProjectSetup.LayerStealthZone;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            var col = go.GetComponent<BoxCollider>();
            col.isTrigger = true;
            go.AddComponent<StealthFoliageZone>();
        }

        private static void CreateRangeMarker(Transform parent, string name, float zDist, Material mat)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = name;
            Object.DestroyImmediate(post.GetComponent<Collider>());
            post.transform.SetParent(parent);
            post.transform.position = new Vector3(-9.5f, 1.2f, zDist);
            post.transform.localScale = new Vector3(0.5f, 2.4f, 0.25f);
            post.GetComponent<Renderer>().sharedMaterial = mat;

            var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = name + "_Line";
            Object.DestroyImmediate(line.GetComponent<Collider>());
            line.transform.SetParent(parent);
            line.transform.position = new Vector3(0f, 0.02f, zDist);
            line.transform.localScale = new Vector3(19f, 0.03f, 0.16f);
            line.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateEnemyDummy(
            Transform parent,
            string displayName,
            Vector3 pos,
            float yawDeg,
            bool critical,
            bool withHelmet,
            Material stdMat,
            Material officerMat,
            Material helmetMat)
        {
            var root = new GameObject($"Enemy_{displayName}");
            root.layer = SilenceGunProjectSetup.LayerEnemyHitbox;
            root.transform.SetParent(parent);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var visRoot = new GameObject("VisualRoot");
            visRoot.transform.SetParent(root.transform, false);

            var receiver = root.AddComponent<EnemyDamageReceiver>();
            Material bodyMat = critical ? officerMat : stdMat;

            // Torso (core ragdoll root)
            GameObject torso = CreateLimb(visRoot.transform, "Torso", PrimitiveType.Cube, new Vector3(0f, 1.15f, 0f), new Vector3(0.46f, 0.62f, 0.28f), bodyMat, receiver, HitZone.Torso, 0.85f, mass: 28f);
            Rigidbody torsoRb = torso.GetComponent<Rigidbody>();

            // Head
            GameObject head = CreateLimb(visRoot.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.66f, 0f), new Vector3(0.28f, 0.30f, 0.28f), bodyMat, receiver, HitZone.Head, 2.5f, mass: 5f);
            AttachHingeOrFixedJoint(head, torsoRb);

            // Legs
            GameObject leftLeg = CreateLimb(visRoot.transform, "Leg_L", PrimitiveType.Capsule, new Vector3(-0.13f, 0.42f, 0f), new Vector3(0.18f, 0.42f, 0.18f), bodyMat, receiver, HitZone.Limb, 0.45f, mass: 12f);
            GameObject rightLeg = CreateLimb(visRoot.transform, "Leg_R", PrimitiveType.Capsule, new Vector3(0.13f, 0.42f, 0f), new Vector3(0.18f, 0.42f, 0.18f), bodyMat, receiver, HitZone.Limb, 0.45f, mass: 12f);
            AttachHingeOrFixedJoint(leftLeg, torsoRb);
            AttachHingeOrFixedJoint(rightLeg, torsoRb);

            // Arms
            GameObject leftArm = CreateLimb(visRoot.transform, "Arm_L", PrimitiveType.Capsule, new Vector3(-0.33f, 1.12f, 0f), new Vector3(0.14f, 0.36f, 0.14f), bodyMat, receiver, HitZone.Limb, 0.45f, mass: 6f);
            GameObject rightArm = CreateLimb(visRoot.transform, "Arm_R", PrimitiveType.Capsule, new Vector3(0.33f, 1.12f, 0f), new Vector3(0.14f, 0.36f, 0.14f), bodyMat, receiver, HitZone.Limb, 0.45f, mass: 6f);
            AttachHingeOrFixedJoint(leftArm, torsoRb);
            AttachHingeOrFixedJoint(rightArm, torsoRb);

            // Detachable Heavy Helmet
            GameObject helmet = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            helmet.name = "HeavyHelmet";
            helmet.transform.SetParent(head.transform, false);
            helmet.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            helmet.transform.localScale = new Vector3(1.18f, 0.45f, 1.18f);
            helmet.GetComponent<Renderer>().sharedMaterial = helmetMat;
            var hCol = helmet.GetComponent<Collider>();
            hCol.enabled = false;
            var hRb = helmet.AddComponent<Rigidbody>();
            hRb.mass = 1.6f;
            hRb.isKinematic = true;
            helmet.SetActive(withHelmet);

            Rigidbody[] ragdolls =
            {
                torsoRb,
                head.GetComponent<Rigidbody>(),
                leftLeg.GetComponent<Rigidbody>(),
                rightLeg.GetComponent<Rigidbody>(),
                leftArm.GetComponent<Rigidbody>(),
                rightArm.GetComponent<Rigidbody>()
            };

            receiver.Configure(displayName, critical, withHelmet, armorThreshold: 0.72f, helmet.transform, hRb, hCol, ragdolls, visRoot.transform);
        }

        private static GameObject CreateLimb(
            Transform parent,
            string name,
            PrimitiveType primitive,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            EnemyDamageReceiver receiver,
            HitZone zone,
            float dmgMult,
            float mass)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.layer = SilenceGunProjectSetup.LayerEnemyHitbox;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.isKinematic = true;

            var hb = go.AddComponent<HitboxPart>();
            hb.Configure(receiver, zone, dmgMult);
            return go;
        }

        private static void AttachHingeOrFixedJoint(GameObject child, Rigidbody connectedBody)
        {
            var joint = child.AddComponent<CharacterJoint>();
            joint.connectedBody = connectedBody;
            joint.enableProjection = true;
        }

        private static void BuildHUDCanvas(PlayerInputBridge bridge)
        {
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

            // --- TPS Panel ---
            var tpsPanel = CreateRect("TPS_Panel", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            // Left floating joystick zone
            var joyZone = CreateRect("JoystickZone", tpsPanel.transform, new Vector2(0f, 0f), new Vector2(0.45f, 0.78f), Vector2.zero, Vector2.zero);
            var joyZoneImg = joyZone.gameObject.AddComponent<Image>();
            joyZoneImg.color = new Color(0f, 0f, 0f, 0f);
            var joyBase = CreateRect("JoyBase", joyZone, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));
            var joyBaseImg = joyBase.gameObject.AddComponent<Image>();
            joyBaseImg.color = new Color(1f, 1f, 1f, 0.16f);
            joyBaseImg.raycastTarget = false;
            var joyHandle = CreateRect("JoyHandle", joyBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(74f, 74f));
            var joyHandleImg = joyHandle.gameObject.AddComponent<Image>();
            joyHandleImg.color = new Color(0.95f, 0.9f, 0.75f, 0.58f);
            joyHandleImg.raycastTarget = false;
            joyZone.gameObject.AddComponent<VirtualJoystickUI>().Configure(bridge, joyBase, joyHandle);

            // Right look drag pad
            var tpsLookZone = CreateRect("TPS_LookPad", tpsPanel.transform, new Vector2(0.45f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            tpsLookZone.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            tpsLookZone.gameObject.AddComponent<TouchLookPadUI>().Configure(bridge);

            Text postureTxt = CreateText("PostureText", tpsPanel.transform, font, "○ 노출 상태", 28, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -32f), new Vector2(360f, 54f), Color.white);
            Text weaponBadge = CreateText("WeaponBadge", tpsPanel.transform, font, "De Lisle   5 / 5", 24, TextAnchor.UpperRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -32f), new Vector2(560f, 50f), new Color(0.95f, 0.88f, 0.65f));

            Button scopeBtn = CreateButton("ScopeButton", tpsPanel.transform, font, "스코프 조준", 30,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 145f), new Vector2(220f, 130f), new Color(0.18f, 0.28f, 0.20f, 0.88f));
            Button assassinateBtn = CreateButton("AssassinateButton", tpsPanel.transform, font, "무소음 암살", 28,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-170f, 320f), new Vector2(250f, 105f), new Color(0.68f, 0.16f, 0.14f, 0.92f));
            Text assassinateTxt = assassinateBtn.GetComponentInChildren<Text>();
            Button switchBtn = CreateButton("SwitchWeaponBtn", tpsPanel.transform, font, "총기 전환", 24,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-130f, -110f), new Vector2(190f, 64f), new Color(0.22f, 0.24f, 0.26f, 0.82f));
            Button resetBtn = CreateButton("ResetDummiesBtn", tpsPanel.transform, font, "더미 초기화", 22,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, -110f), new Vector2(190f, 58f), new Color(0.22f, 0.24f, 0.26f, 0.80f));

            // --- Optical Scope Panel ---
            var scopePanel = CreateRect("Scope_Panel", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

            var maskRt = CreateRect("ScopeMask", scopePanel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var maskImg = maskRt.gameObject.AddComponent<Image>();
            maskImg.preserveAspect = false;
            maskImg.raycastTarget = false;

            var retRt = CreateRect("Reticle", scopePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 960f));
            var retImg = retRt.gameObject.AddComponent<Image>();
            retImg.preserveAspect = true;
            retImg.raycastTarget = false;

            // Fine aim drag surface across whole scope view (behind controls)
            var scopeLookPad = CreateRect("ScopeLookPad", scopePanel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            scopeLookPad.SetAsFirstSibling();
            scopeLookPad.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            scopeLookPad.gameObject.AddComponent<TouchLookPadUI>().Configure(bridge);

            Text rangeTxt = CreateText("RangefinderText", scopePanel.transform, font, "--- m", 32, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(210f, 45f), new Vector2(360f, 90f), new Color(0.9f, 0.96f, 0.88f));
            rangeTxt.raycastTarget = false;

            Text zoomTxt = CreateText("ZoomValueText", scopePanel.transform, font, "4.0x", 28, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(95f, 225f), new Vector2(120f, 48f), new Color(0.96f, 0.85f, 0.52f));
            Slider zoomSlider = CreateVerticalSlider("ZoomSlider", scopePanel.transform,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(95f, 35f), new Vector2(56f, 320f));

            // Hold-breath button + stamina gauge
            Button breathBtn = CreateButton("HoldBreathBtn", scopePanel.transform, font, "숨참기", 26,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 130f), new Vector2(200f, 100f), new Color(0.16f, 0.25f, 0.34f, 0.86f));
            Text breathTxt = breathBtn.GetComponentInChildren<Text>();
            var breathBg = CreateRect("BreathBarBg", scopePanel.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(150f, 198f), new Vector2(200f, 18f));
            breathBg.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            var breathFillRt = CreateRect("BreathFill", breathBg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var breathFillImg = breathFillRt.gameObject.AddComponent<Image>();
            breathFillImg.color = new Color(0.35f, 0.85f, 1f);
            breathFillImg.type = Image.Type.Filled;
            breathFillImg.fillMethod = Image.FillMethod.Horizontal;

            Button fireBtn = CreateButton("FireButton", scopePanel.transform, font, "격발", 34,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 145f), new Vector2(190f, 145f), new Color(0.75f, 0.20f, 0.16f, 0.90f));
            Button exitBtn = CreateButton("ExitScopeBtn", scopePanel.transform, font, "조준 해제", 26,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-130f, -68f), new Vector2(190f, 68f), new Color(0.20f, 0.22f, 0.24f, 0.86f));

            Text scopeWeaponTxt = CreateText("ScopeWeaponStatus", scopePanel.transform, font, "De Lisle   5 / 5", 24, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(680f, 46f), new Color(0.95f, 0.92f, 0.80f));

            Toggle releaseToggle = CreateToggle("ReleaseToFireToggle", scopePanel.transform, font, "뗄 때 격발",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-150f, 255f), new Vector2(210f, 42f));

            scopePanel.SetActive(false);

            // --- Bullet Cam Panel ---
            var bcamPanel = CreateRect("BulletCam_Panel", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var topBar = CreateRect("TopLetterbox", bcamPanel.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -45f), new Vector2(0f, 90f));
            topBar.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.86f);
            var bottomBar = CreateRect("BottomLetterbox", bcamPanel.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 45f), new Vector2(0f, 90f));
            bottomBar.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.86f);
            Text bcamCallout = CreateText("BulletCamCallout", bcamPanel.transform, font, "", 32, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 45f), new Vector2(780f, 68f), new Color(1f, 0.84f, 0.36f));
            Button bcamSkip = CreateButton("BulletCamSkipOverlay", bcamPanel.transform, font, "화면 탭하여 스킵", 22,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -45f), new Vector2(250f, 54f), new Color(0f, 0f, 0f, 0f));
            bcamPanel.SetActive(false);

            // Feedback Toast (always visible layer)
            Text toastTxt = CreateText("FeedbackToast", safeArea, font, "", 28, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(880f, 56f), new Color(1f, 0.90f, 0.55f));
            toastTxt.raycastTarget = false;

            var hud = canvasGo.AddComponent<Phase1HUDController>();
            hud.WireReferences(
                bridge, tpsPanel, scopePanel, bcamPanel,
                postureTxt, weaponBadge, assassinateBtn, assassinateTxt, scopeBtn, switchBtn, resetBtn,
                maskImg, retImg, rangeTxt, zoomTxt, zoomSlider, breathFillImg, breathTxt, breathBtn, fireBtn, exitBtn, releaseToggle, scopeWeaponTxt,
                bcamCallout, bcamSkip, toastTxt);
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, TextAnchor align,
            Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color color)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, size);
            var txt = rt.gameObject.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            return txt;
        }

        private static Button CreateButton(string name, Transform parent, Font font, string label, int fontSize,
            Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color bgColor)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = bgColor;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateText("Label", rt, font, label, fontSize, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white);
            txt.raycastTarget = false;
            return btn;
        }

        private static Slider CreateVerticalSlider(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, size);
            var bg = CreateRect("Background", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bg.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.12f, 0.11f, 0.72f);

            var fillArea = CreateRect("Fill Area", rt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-16f, -16f));
            var fill = CreateRect("Fill", fillArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.gameObject.AddComponent<Image>().color = new Color(0.92f, 0.76f, 0.32f, 0.85f);

            var handleArea = CreateRect("Handle Slide Area", rt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -16f));
            var handle = CreateRect("Handle", handleArea, Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 34f));
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Color.white;

            var slider = rt.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.BottomToTop;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.35f;
            return slider;
        }

        private static Toggle CreateToggle(string name, Transform parent, Font font, string label, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            var rt = CreateRect(name, parent, aMin, aMax, pos, size);
            var bg = CreateRect("Background", rt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(30f, 30f));
            bg.gameObject.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.85f);

            var check = CreateRect("Checkmark", bg, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -8f));
            var checkImg = check.gameObject.AddComponent<Image>();
            checkImg.color = new Color(0.95f, 0.82f, 0.32f);

            CreateText("Label", rt, font, label, 22, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 0f), new Vector2(-44f, 0f), Color.white).raycastTarget = false;

            var toggle = rt.gameObject.AddComponent<Toggle>();
            toggle.graphic = checkImg;
            toggle.isOn = false;
            return toggle;
        }

        private static Material CreateOrUpdateLitMaterial(string name, Color color, float smoothness, float metallic, bool transparent = false)
        {
            string path = $"{MaterialsDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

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

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static WeaponDefinitionSO CreateOrUpdateWeapon(
            string fileName, string wName, string era, bool semiAuto,
            float damage, float muzzleVel, float gravityScale, float penetration,
            float noiseRadius, float sway, float breathDur, float boltCycle,
            int magSize, float impulse, float minZoom, float maxZoom)
        {
            string path = $"{WeaponsDir}/{fileName}";
            var so = AssetDatabase.LoadAssetAtPath<WeaponDefinitionSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<WeaponDefinitionSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.weaponName = wName;
            so.eraLabel = era;
            so.isSemiAuto = semiAuto;
            so.baseDamage = damage;
            so.baseMuzzleVelocity = muzzleVel;
            so.gravityScale = gravityScale;
            so.basePenetration = penetration;
            so.baseNoiseRadius = noiseRadius;
            so.baseSwayAmplitude = sway;
            so.baseBreathDuration = breathDur;
            so.baseBoltCycleTime = boltCycle;
            so.magazineSize = magSize;
            so.impactImpulse = impulse;
            so.defaultMinZoom = minZoom;
            so.defaultMaxZoom = maxZoom;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static WeaponPartSO CreateOrUpdatePart(
            string fileName, string pName, PartSlot slot,
            float velDelta = 0f, float penDelta = 0f, float noiseDelta = 0f,
            float swayMult = 1f, float breathDelta = 0f, float boltMult = 1f,
            float minZoom = 2.5f, float maxZoom = 8f)
        {
            string path = $"{WeaponsDir}/{fileName}";
            var so = AssetDatabase.LoadAssetAtPath<WeaponPartSO>(path);
            if (so == null)
            {
                so = ScriptableObject.CreateInstance<WeaponPartSO>();
                AssetDatabase.CreateAsset(so, path);
            }
            so.partName = pName;
            so.slot = slot;
            so.muzzleVelocityDelta = velDelta;
            so.penetrationDelta = penDelta;
            so.noiseRadiusDelta = noiseDelta;
            so.swayMultiplier = swayMult;
            so.breathDurationDelta = breathDelta;
            so.boltCycleMultiplier = boltMult;
            so.minZoom = minZoom;
            so.maxZoom = maxZoom;
            EditorUtility.SetDirty(so);
            return so;
        }

        private static void EnsureDirectory(string assetPath)
        {
            if (!Directory.Exists(assetPath))
            {
                Directory.CreateDirectory(assetPath);
            }
        }
    }
}
