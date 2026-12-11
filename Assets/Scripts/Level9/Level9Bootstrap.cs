using System;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.SceneManagement;

using UnityEngine.EventSystems;

using UnityEngine.UI;

using UnityEngine.Rendering.Universal;

using TMPro;

using TrafficTown2D.Core;

using TrafficTown2D.Level3;

using TrafficTown2D.Player;

using TrafficTown2D.UI;



namespace TrafficTown2D.Level9

{

    /// <summary>

    /// Self-contained runtime bootstrapper and builder for Level 9 — ROUNDABOUT RULES.

    /// Builds the interconnected 3-roundabout road network, AI circulating traffic,

    /// pedestrian crossings, player car, HUD, and mission architecture.

    /// </summary>

    public class Level9Bootstrap : MonoBehaviour

    {

        private const string WorldSquareSpritePath = "Assets/Sprites/Generated/WorldSquare.png";

        private const string WorldCircleSpritePath = "Assets/Sprites/Generated/WorldCircle.png";

        private const string CarBlueTopDownPath = "Assets/Sprites/Vehicles/CarBlueTopDown.png";

        private const string CarRedTopDownPath = "Assets/Sprites/Vehicles/CarRedTopDown.png";

        private const string TaxiTopDownPath = "Assets/Sprites/Vehicles/TaxiTopDown.png";

        private const string BusTopDownPath = "Assets/Sprites/Vehicles/BusTopDown.png";

        private const string PedestrianBoyPath = "Assets/Sprites/Characters/ChildBoyTopDown.png";

        private const string PedestrianDarkPath = "Assets/Sprites/Characters/AdultPedestrianDarkTopDown.png";

        private const string CheckeredFinishPath = "Assets/Sprites/Environment/CheckeredFinish.png";

        private const string ZebraCrossingPath = "Assets/Sprites/Environment/ZebraCrossingStripes.png";

        private const string RoundedPanelPath = "Assets/UI/RoundedPanel.png";



        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]

        private static void InitSceneListener()

        {

            SceneManager.sceneLoaded -= OnSceneLoaded;

            SceneManager.sceneLoaded += OnSceneLoaded;

        }



        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)

        {

            if (scene.name == "Level9" || scene.name == "Level9_Roundabout")

            {

                try
                {
                    EnsureLevel9Scene();
                }
                catch (System.Exception ex)
                {
                    Debug.LogException(ex);
                }

            }

        }



        private void Awake()

        {

            EnsureLevel9Scene();

        }



        public static void EnsureLevel9Scene()

        {

            Camera cam = EnsureCamera();

            EnsureGlobalLight();

            EnsureEventSystem();

            CleanLegacyElements();



            GameObject services = FindOrCreate("Services");

            GetOrAdd<SceneLoader>(services);

            GetOrAdd<GameManager>(services);



            // 1. Environment & 3-Roundabout Road Network

            GameObject env = FindOrCreate("Environment");

            Transform existingRoad = env.transform.Find("RoadNetwork");
            bool isRoadOutdated = existingRoad == null ||
                existingRoad.Find("ConnRoad1_Curved/Shoulder_0") != null ||
                existingRoad.Find("Trigger_R2_Approach") == null ||
                existingRoad.Find("Trigger_FinishLine_v3") == null ||
                existingRoad.Find("Level9_Layout_v4_LHT") == null ||
                existingRoad.Find("Scenery/TownBuilding_1") == null;

            if (isRoadOutdated)
            {
                if (existingRoad != null) SafeDestroy(existingRoad.gameObject);
                BuildCompleteRoadNetwork(env.transform);
            }



            // 2. Player Car

            GameObject playerCarObj = GameObject.Find("PlayerCar");

            if (playerCarObj == null)

            {

                playerCarObj = BuildPlayerCar(env.transform);

            }

            Level3PlayerCar playerCar = GetOrAdd<Level3PlayerCar>(playerCarObj);

            CarIndicatorController indCtrl = GetOrAdd<CarIndicatorController>(playerCarObj);



            // Connect Camera Follow

            Level9CameraFollow camFollow = cam.GetComponent<Level9CameraFollow>();

            if (camFollow == null) camFollow = cam.gameObject.AddComponent<Level9CameraFollow>();

            camFollow.SetTarget(playerCar.transform);

            camFollow.SetBounds(-22f, 62f, -25f, 105f);



            // 3. Gameplay Managers

            GameObject gameplay = FindOrCreate("Gameplay");

            Level9RoundaboutManager mgr = GetOrAdd<Level9RoundaboutManager>(gameplay);

            RoundaboutSafetyEvaluator evaluator = GetOrAdd<RoundaboutSafetyEvaluator>(gameplay);

            RoundaboutMissionController missionCtrl = GetOrAdd<RoundaboutMissionController>(gameplay);



            evaluator.BindPlayer(playerCar);

            missionCtrl.BindDependencies(playerCar, evaluator);



            // 4. Connect All Zone Triggers to Evaluator and Mission Controller

            ConnectZoneTriggers(evaluator, missionCtrl);



            // 5. Spawn AI Traffic & Pedestrians

            SpawnTrafficAndPedestrians(env.transform, evaluator);



            // 6. UI Hierarchy

            Level9UIController uiCtrl = EnsureUI();



            // 7. Educational Tutorial Intro Panel

            EnsureIntroPanel(playerCar);



            // 8. Turn Indicator HUD

            CarIndicatorHUD.EnsureHUD(indCtrl);



            // 9. Bootstrap Component

            GameObject bsObj = FindOrCreate("Level9Bootstrap");

            GetOrAdd<Level9Bootstrap>(bsObj);

            Canvas sceneCanvas = FindSceneCanvas();
            LevelIntroController.HealRuntimeCanvasAndInput(sceneCanvas != null ? sceneCanvas.name : null);

            Debug.Log("[Level9Bootstrap] Level 9 — ROUNDABOUT RULES initialized successfully.");

        }

        private static Canvas FindSceneCanvas()
        {
            Canvas[] all = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].GetComponent<MobileTouchControlsManager>() == null)
                {
                    return all[i];
                }
            }
            return null;
        }



        #region Setup Helpers

        private static Camera EnsureCamera()

        {

            Camera cam = Camera.main;

            if (cam == null)

            {

                GameObject camObj = new GameObject("Main Camera");

                cam = camObj.AddComponent<Camera>();

                camObj.tag = "MainCamera";

            }



            cam.orthographic = true;

            cam.orthographicSize = 8.5f;

            cam.transform.position = new Vector3(0f, -10f, -10f);

            cam.backgroundColor = new Color(0.20f, 0.48f, 0.24f, 1f); // Rich grass green

            cam.clearFlags = CameraClearFlags.SolidColor;



            if (cam.GetComponent<AudioListener>() == null)

                cam.gameObject.AddComponent<AudioListener>();



            UniversalAdditionalCameraData urp = cam.GetComponent<UniversalAdditionalCameraData>();

            if (urp == null) cam.gameObject.AddComponent<UniversalAdditionalCameraData>();



            return cam;

        }



        private static void EnsureGlobalLight()

        {

            Light2D light = UnityEngine.Object.FindAnyObjectByType<Light2D>();

            if (light == null)

            {

                GameObject lObj = new GameObject("Global Light 2D");

                light = lObj.AddComponent<Light2D>();

            }

            light.lightType = Light2D.LightType.Global;

            light.intensity = 1.0f;

            light.color = Color.white;

        }



        private static void EnsureEventSystem()

        {

            EventSystem es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();

            if (es == null)

            {

                GameObject esObj = new GameObject("EventSystem");

                esObj.AddComponent<EventSystem>();

                esObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            }

        }



        private static void CleanLegacyElements()

        {

            string[] legacyNames = new string[] { "Traffic", "RoundaboutZones", "Ground", "LeftRoad", "RightRoad", "RoundaboutOuter", "RoundaboutInner", "CenterIsland", "CircleLane", "YieldSign", "SidewalkTop", "SidewalkBottom", "UI" };

            foreach (var n in legacyNames)

            {

                GameObject g = GameObject.Find(n);

                if (g != null && g.transform.parent == null)

                {

                    SafeDestroy(g);

                }

            }



            GameObject oldEnv = GameObject.Find("Environment");

            if (oldEnv != null)

            {

                Transform rn = oldEnv.transform.Find("RoadNetwork");

                if (rn != null && (rn.Find("ConnRoad1_Corner") != null || rn.Find("ConnRoad1_Curved") == null))

                {

                    SafeDestroy(rn.gameObject);

                }

            }



            GameObject oldCanvas = GameObject.Find("Level9_Canvas");

            if (oldCanvas != null)

            {

                Transform sc = oldCanvas.transform.Find("ScoreCard");

                if (sc != null) SafeDestroy(sc.gameObject);

                Transform scShadow = oldCanvas.transform.Find("ScoreCard_Shadow");

                if (scShadow != null) SafeDestroy(scShadow.gameObject);

                Transform pb = oldCanvas.transform.Find("PauseButton");

                if (pb != null && pb.GetComponent<RectTransform>() != null && pb.GetComponent<RectTransform>().anchoredPosition.x < -200f)

                {

                    SafeDestroy(pb.gameObject);

                }

            }



            GameObject oldGameplay = GameObject.Find("Gameplay");

            if (oldGameplay != null && oldGameplay.GetComponent<Level9RoundaboutManager>() == null)

            {

                SafeDestroy(oldGameplay);

            }



            GameObject oldPlayer = GameObject.Find("PlayerCar");

            if (oldPlayer != null && oldPlayer.GetComponent<Level3PlayerCar>() == null)

            {

                SafeDestroy(oldPlayer);

            }

        }

        #endregion



        #region Road Network Construction

        private static void BuildCompleteRoadNetwork(Transform env)

        {

            GameObject network = new GameObject("RoadNetwork");

            network.transform.SetParent(env, false);



            Sprite square = LoadSpriteAsset(WorldSquareSpritePath);

            Sprite circle = LoadSpriteAsset(WorldCircleSpritePath);

            Sprite zebra = LoadSpriteAsset(ZebraCrossingPath);

            Sprite finish = LoadSpriteAsset(CheckeredFinishPath);



            Color roadCol = new Color(0.15f, 0.17f, 0.19f, 1f);

            Color shoulderCol = new Color(0.36f, 0.38f, 0.40f, 1f);

            Color curbCol = new Color(0.78f, 0.80f, 0.82f, 1f);

            Color islandCol = new Color(0.25f, 0.60f, 0.30f, 1f);

            Color lineCol = new Color(0.92f, 0.90f, 0.85f, 0.95f);

            Color giveWayCol = new Color(1f, 0.85f, 0.15f, 1f);



            // ==========================================

            // 1. ROUNDABOUT 1 — LEARN THE BASICS (Center: 0, 0)

            // ==========================================

            // ==========================================
            // 1. ROUNDABOUT 1 (Center: 0, 0)
            // ==========================================
            BuildRoundaboutGeometry(network.transform, "Roundabout_1", new Vector2(0f, 0f), 8.5f, 3.8f, roadCol, shoulderCol, curbCol, islandCol, lineCol, circle, square);

            // South Approach Road (Player Spawn Corridor: Y = -24 to -8.66, asphalt extends inside ring to -7.6)
            BuildRoadCorridor(network.transform, "R1_SouthApproach", new Vector2(0f, -16.33f), new Vector2(7.2f, 15.34f), roadCol, shoulderCol, curbCol, lineCol, square, true);
            CreateSprite(network.transform, "R1_South_AsphaltCap", new Vector3(0f, -8.2f, 0f), new Vector3(7.2f, 1.6f, 1f), roadCol, 1, square);
            BuildRoundaboutArmFillets(network.transform, "R1_SouthFillets", new Vector2(0f, 0f), Vector2.down, 8.5f, 7.2f, 1.6f, roadCol, shoulderCol, curbCol);

            // Give-Way Line across South Left entry lane (Indian LHT: X = -1.8, Y = -8.5)
            CreateGiveWayLine(network.transform, "R1_GiveWayLine", new Vector2(-1.8f, -8.5f), 3.4f, giveWayCol, square);

            // Triggers for Roundabout 1
            CreateZoneTrigger(network.transform, "R1_ApproachZone", new Vector2(0f, -13f), new Vector2(7.2f, 8f), RoundaboutID.Roundabout1_Basics, RoundaboutZoneType.Approach, 1, 25f);
            CreateZoneTrigger(network.transform, "R1_GiveWayZone", new Vector2(0f, -8.5f), new Vector2(7.2f, 2.5f), RoundaboutID.Roundabout1_Basics, RoundaboutZoneType.GiveWayLine, 1, 25f);
            CreateCirculationTrigger(network.transform, "R1_CirculationZone", new Vector2(0f, 0f), 8.5f, RoundaboutID.Roundabout1_Basics);
            CreateZoneTrigger(network.transform, "R1_ExitEastZone", new Vector2(9.5f, 0f), new Vector2(3f, 7.2f), RoundaboutID.Roundabout1_Basics, RoundaboutZoneType.ExitArm, 1, 35f);
            CreateCheckpointTrigger(network.transform, "Trigger_R1_ExitEast", new Vector2(10.5f, 0f), new Vector2(4.5f, 10.0f), "R1_ExitEast");

            // Road signs around R1 (Left grass verge for Indian LHT)
            CreateSignPost(network.transform, "Sign_R1_Ahead", new Vector3(-4.5f, -18f, 0f), "ROUNDABOUT\nAHEAD", new Color(0.9f, 0.45f, 0.1f, 1f));
            CreateSignPost(network.transform, "Sign_R1_GiveWay", new Vector3(-4.5f, -9f, 0f), "GIVE WAY\nTO RIGHT", new Color(0.85f, 0.15f, 0.15f, 1f));

            // ==========================================
            // 2. CONNECTING ROAD 1 (R1 East Exit to R2 South Approach)
            // Starts at (8.66, 0), runs East to (32, 0), then curves North to (42, 10)
            // ==========================================
            BuildRoadCorridor(network.transform, "ConnRoad1_Straight", new Vector2(20.33f, 0f), new Vector2(23.34f, 7.2f), roadCol, shoulderCol, curbCol, lineCol, square, false);
            CreateSprite(network.transform, "R1_East_AsphaltCap", new Vector3(8.2f, 0f, 0f), new Vector3(1.6f, 7.2f, 1f), roadCol, 1, square);
            BuildRoundaboutArmFillets(network.transform, "R1_EastFillets", new Vector2(0f, 0f), Vector2.right, 8.5f, 7.2f, 1.6f, roadCol, shoulderCol, curbCol);

            // Smooth curved 90-degree bend from (32, 0) curving North to (42, 10)
            BuildCurvedRoadCorridor(network.transform, "ConnRoad1_Curved", new Vector2(32f, 10f), 10f, 7.2f, 270f, 360f, roadCol, shoulderCol, curbCol, lineCol, square);
            BuildRoadCorridor(network.transform, "ConnRoad1_ToR2", new Vector2(42f, 11.035f), new Vector2(7.2f, 2.07f), roadCol, shoulderCol, curbCol, lineCol, square, true);
            CreateSprite(network.transform, "R2_South_AsphaltCap", new Vector3(42f, 12.6f, 0f), new Vector3(7.2f, 1.6f, 1f), roadCol, 1, square);
            BuildRoundaboutArmFillets(network.transform, "R2_SouthFillets", new Vector2(42f, 22f), Vector2.down, 9.5f, 7.2f, 1.8f, roadCol, shoulderCol, curbCol);
            CreateCheckpointTrigger(network.transform, "Trigger_R2_Approach", new Vector2(42f, 9.5f), new Vector2(10.0f, 4.5f), "R2_Approach");

            // ==========================================
            // 3. ROUNDABOUT 2 — BUSY TRAFFIC (Center: 42, 22)
            // ==========================================
            BuildRoundaboutGeometry(network.transform, "Roundabout_2", new Vector2(42f, 22f), 9.5f, 4.4f, roadCol, shoulderCol, curbCol, islandCol, lineCol, circle, square);

            // Give-Way Line at R2 South Left entry lane (Indian LHT: X = 40.2, Y = 12.5)
            CreateGiveWayLine(network.transform, "R2_GiveWayLine", new Vector2(40.2f, 12.5f), 3.4f, giveWayCol, square);

            // R2 Triggers
            CreateZoneTrigger(network.transform, "R2_ApproachZone", new Vector2(42f, 10f), new Vector2(7.2f, 4.5f), RoundaboutID.Roundabout2_BusyTraffic, RoundaboutZoneType.Approach, 1, 25f);
            CreateZoneTrigger(network.transform, "R2_GiveWayZone", new Vector2(42f, 12.5f), new Vector2(7.2f, 2.5f), RoundaboutID.Roundabout2_BusyTraffic, RoundaboutZoneType.GiveWayLine, 1, 25f);
            CreateCirculationTrigger(network.transform, "R2_CirculationZone", new Vector2(42f, 22f), 9.5f, RoundaboutID.Roundabout2_BusyTraffic);
            CreateCheckpointTrigger(network.transform, "Trigger_R2_Entered", new Vector2(42f, 15f), new Vector2(7.2f, 2f), "R2_Entered");

            // R2 North Exit Road (Y = 31.93 to 45, X = 42, asphalt extends inside ring to 30.8)
            BuildRoadCorridor(network.transform, "R2_NorthExit", new Vector2(42f, 38.465f), new Vector2(7.2f, 13.07f), roadCol, shoulderCol, curbCol, lineCol, square, true);
            CreateSprite(network.transform, "R2_North_AsphaltCap", new Vector3(42f, 31.4f, 0f), new Vector3(7.2f, 1.6f, 1f), roadCol, 1, square);
            BuildRoundaboutArmFillets(network.transform, "R2_NorthFillets", new Vector2(42f, 22f), Vector2.up, 9.5f, 7.2f, 1.8f, roadCol, shoulderCol, curbCol);

            // Zebra Crossing on R2 North Exit (Y = 36.5)
            CreateZebraCrossing(network.transform, "R2_ZebraCrossing", new Vector2(42f, 36.5f), new Vector2(7.2f, 2.6f), zebra);
            CreateZoneTrigger(network.transform, "R2_ZebraZone", new Vector2(42f, 36.5f), new Vector2(7.2f, 4.0f), RoundaboutID.Roundabout2_BusyTraffic, RoundaboutZoneType.ZebraCrossing, 1, 15f);
            CreateZoneTrigger(network.transform, "R2_ExitZone", new Vector2(42f, 33f), new Vector2(7.2f, 3.0f), RoundaboutID.Roundabout2_BusyTraffic, RoundaboutZoneType.ExitArm, 1, 30f);
            CreateCheckpointTrigger(network.transform, "Trigger_R2_PedestrianCleared", new Vector2(42f, 40f), new Vector2(10.0f, 4.5f), "R2_PedestrianCleared");

            CreateSignPost(network.transform, "Sign_R2_Pedestrian", new Vector3(37.5f, 35f, 0f), "PEDESTRIAN\nCROSSING", new Color(0.15f, 0.45f, 0.85f, 1f));

            // ==========================================
            // 4. CONNECTING ROAD 2 (R2 North Exit to R3 South Approach)
            // From (42, 45) curving West to (0, 61)
            // ==========================================
            BuildCurvedRoadCorridor(network.transform, "ConnRoad2_Curved1", new Vector2(34f, 45f), 8f, 7.2f, 0f, 90f, roadCol, shoulderCol, curbCol, lineCol, square);
            BuildRoadCorridor(network.transform, "ConnRoad2_StraightWest", new Vector2(21f, 53f), new Vector2(26f, 7.2f), roadCol, shoulderCol, curbCol, lineCol, square, false);
            BuildCurvedRoadCorridor(network.transform, "ConnRoad2_Curved2", new Vector2(8f, 61f), 8f, 7.2f, 270f, 180f, roadCol, shoulderCol, curbCol, lineCol, square);

            CreateSignPost(network.transform, "Sign_R3_Route", new Vector3(18f, 48.2f, 0f), "TOWN CENTER\n(NORTH EXIT) ↑", new Color(0.12f, 0.65f, 0.35f, 1f));

            // ==========================================
            // 5. ROUNDABOUT 3 — FINAL CHALLENGE (Center: 0, 72)
            // ==========================================
            BuildRoundaboutGeometry(network.transform, "Roundabout_3", new Vector2(0f, 72f), 11.0f, 5.0f, roadCol, shoulderCol, curbCol, islandCol, lineCol, circle, square);
            CreateSprite(network.transform, "R3_South_AsphaltCap", new Vector3(0f, 61.5f, 0f), new Vector3(7.2f, 1.8f, 1f), roadCol, 1, square);
            BuildRoundaboutArmFillets(network.transform, "R3_SouthFillets", new Vector2(0f, 72f), Vector2.down, 11.0f, 7.2f, 0.8f, roadCol, shoulderCol, curbCol);

            // Give-Way Line at R3 South Left entry lane (Indian LHT: X = -1.8, Y = 61.0)
            CreateGiveWayLine(network.transform, "R3_GiveWayLine", new Vector2(-1.8f, 61.0f), 3.4f, giveWayCol, square);

            // R3 Triggers
            CreateZoneTrigger(network.transform, "R3_ApproachZone", new Vector2(0.5f, 59.0f), new Vector2(9.0f, 4.5f), RoundaboutID.Roundabout3_FinalChallenge, RoundaboutZoneType.Approach, 2, 25f);
            CreateZoneTrigger(network.transform, "R3_GiveWayZone", new Vector2(0f, 61.0f), new Vector2(7.2f, 2.5f), RoundaboutID.Roundabout3_FinalChallenge, RoundaboutZoneType.GiveWayLine, 2, 25f);
            CreateCirculationTrigger(network.transform, "R3_CirculationZone", new Vector2(0f, 72f), 11.0f, RoundaboutID.Roundabout3_FinalChallenge);
            CreateCheckpointTrigger(network.transform, "Trigger_R3_Approach", new Vector2(0.5f, 59.0f), new Vector2(12.0f, 5.0f), "R3_Approach");

            // North Exit towards Town Center / Finish (starts at Y = 83.48 outside fillets, asphalt extends to 82.0)
            BuildRoadCorridor(network.transform, "R3_Exit3_North", new Vector2(0f, 90.74f), new Vector2(7.2f, 14.52f), roadCol, shoulderCol, curbCol, lineCol, square, true);
            CreateSprite(network.transform, "R3_North_AsphaltCap", new Vector3(0f, 82.9f, 0f), new Vector3(7.2f, 2.2f, 1f), roadCol, 1, square);
            BuildRoundaboutArmFillets(network.transform, "R3_NorthFillets", new Vector2(0f, 72f), Vector2.up, 11.0f, 7.2f, 1.4f, roadCol, shoulderCol, curbCol);
            CreateZoneTrigger(network.transform, "R3_ExitZone", new Vector2(0f, 84f), new Vector2(7.2f, 3.5f), RoundaboutID.Roundabout3_FinalChallenge, RoundaboutZoneType.ExitArm, 2, 30f);

            // Zebra Crossing on Final Stretch (Y = 88)
            CreateZebraCrossing(network.transform, "R3_ZebraCrossing", new Vector2(0f, 88f), new Vector2(7.2f, 2.6f), zebra);
            CreateZoneTrigger(network.transform, "R3_ZebraZone", new Vector2(0f, 88f), new Vector2(7.2f, 4.0f), RoundaboutID.Roundabout3_FinalChallenge, RoundaboutZoneType.ZebraCrossing, 2, 15f);

            FindOrCreateChild(network.transform, "Level9_Layout_v4_LHT");



            // Checkered Finish Line (Y = 96) - scaled to fit 7.2m road exactly (native sprite is 5.12m x 1.28m)

            Vector3 finishScale = finish != null ? new Vector3(7.2f / 5.12f, 1.4f / 1.28f, 1f) : new Vector3(7.2f, 1.4f, 1f);

            GameObject finObj = CreateSprite(network.transform, "FinishLineVisual", new Vector3(0f, 96f, 0f), finishScale, Color.white, 5, finish);

            CreateCheckpointTrigger(network.transform, "Trigger_FinishLine_v3", new Vector2(0f, 96f), new Vector2(10.0f, 5.0f), "FinishLine");



            // Road Closing Terminus at Y = 98 (properly caps the road end so it is not open into grass)

            CreateSprite(network.transform, "FinishEndCurb", new Vector3(0f, 98.15f, 0f), new Vector3(7.8f, 0.35f, 1f), curbCol, 1, square);

            CreateSprite(network.transform, "FinishEndShoulder", new Vector3(0f, 98.45f, 0f), new Vector3(8.4f, 0.6f, 1f), shoulderCol, -2, square);



            // Finish Gantry Structure

            CreateSprite(network.transform, "FinishPillarL", new Vector3(-3.85f, 96f, 0f), new Vector3(0.35f, 2.4f, 1f), new Color(0.2f, 0.2f, 0.25f, 1f), 15, square);

            CreateSprite(network.transform, "FinishPillarR", new Vector3(3.85f, 96f, 0f), new Vector3(0.35f, 2.4f, 1f), new Color(0.2f, 0.2f, 0.25f, 1f), 15, square);

            CreateSprite(network.transform, "FinishTopBeam", new Vector3(0f, 97.2f, 0f), new Vector3(8.0f, 0.5f, 1f), ThemeColors.SunYellow, 16, square);



            // Roadside Scenery (Trees, Street Lamps)

            CreateEnvironmentScenery(network.transform, square, circle);

        }



        private static void BuildRoundaboutGeometry(Transform parent, string name, Vector2 center, float outerRadius, float innerRadius, Color roadCol, Color shoulderCol, Color curbCol, Color grassCol, Color lineCol, Sprite circle, Sprite square)

        {

            GameObject rb = new GameObject(name);

            rb.transform.SetParent(parent, false);

            rb.transform.position = new Vector3(center.x, center.y, 0f);



            // Smooth procedural rings (crisp edges, zero pixel stair-stepping)
            CreateCurvedMesh(rb.transform, "OuterShoulder", Vector2.zero, outerRadius, outerRadius + 0.9f, 0f, 360f, 96, shoulderCol, -2);
            CreateCurvedMesh(rb.transform, "OuterCurb", Vector2.zero, outerRadius, outerRadius + 0.3f, 0f, 360f, 96, curbCol, 0);
            CreateCurvedMesh(rb.transform, "RoadCircle", Vector2.zero, innerRadius - 0.1f, outerRadius, 0f, 360f, 96, roadCol, 1);

            // Center dash ring & clockwise arrows (Indian LHT)
            float midRadius = (outerRadius + innerRadius) * 0.5f;
            int dashes = 16;
            for (int i = 0; i < dashes; i++)
            {
                float ang = i * (360f / dashes) * Mathf.Deg2Rad;
                Vector3 dPos = new Vector3(Mathf.Cos(ang) * midRadius, Mathf.Sin(ang) * midRadius, 0f);
                GameObject dash = CreateSprite(rb.transform, $"Dash_{i}", dPos, new Vector3(1.2f, 0.16f, 1f), lineCol, 2, square);
                dash.transform.rotation = Quaternion.Euler(0f, 0f, (i * (360f / dashes)) + 90f);
            }

            // Central island curb and grass
            CreateCurvedMesh(rb.transform, "InnerCurb", Vector2.zero, innerRadius, innerRadius + 0.35f, 0f, 360f, 72, curbCol, 2);
            CreateCurvedMesh(rb.transform, "CenterIslandGrass", Vector2.zero, 0f, innerRadius, 0f, 360f, 72, grassCol, 3);

            // Central Monument / Flowerbed
            CreateSprite(rb.transform, "IslandMonument", Vector3.zero, new Vector3(innerRadius * 0.7f, innerRadius * 0.7f, 1f), new Color(0.85f, 0.78f, 0.65f, 1f), 4, circle);
            CreateSprite(rb.transform, "MonumentStatue", Vector3.zero, new Vector3(innerRadius * 0.35f, innerRadius * 0.35f, 1f), new Color(0.45f, 0.50f, 0.55f, 1f), 5, square);



            // Central Island Solid Collider (sized to monument so grass & inner curb do not snag car)

            CircleCollider2D col = rb.AddComponent<CircleCollider2D>();

            col.radius = innerRadius * 0.45f;

            col.isTrigger = false;

        }



        private static void BuildRoadCorridor(Transform parent, string name, Vector2 center, Vector2 size, Color roadCol, Color shoulderCol, Color curbCol, Color lineCol, Sprite square, bool isVertical)

        {

            GameObject rd = new GameObject(name);

            rd.transform.SetParent(parent, false);

            rd.transform.position = new Vector3(center.x, center.y, 0f);



            // Shoulder
            CreateSprite(rd.transform, "Shoulder", Vector3.zero, new Vector3(size.x + 1.2f, size.y + (isVertical ? 0f : 1.2f), 1f), shoulderCol, -2, square);

            // Asphalt (Layer 1 dark slate asphalt #262B30)
            CreateSprite(rd.transform, "Asphalt", Vector3.zero, new Vector3(size.x, size.y, 1f), roadCol, 1, square);

            if (isVertical)
            {
                // Curbs on left and right (visual only, Layer 0 base)
                float halfW = size.x * 0.5f;
                CreateSprite(rd.transform, "CurbLeft", new Vector3(-halfW - 0.15f, 0f, 0f), new Vector3(0.3f, size.y, 1f), curbCol, 0, square);
                CreateSprite(rd.transform, "CurbRight", new Vector3(halfW + 0.15f, 0f, 0f), new Vector3(0.3f, size.y, 1f), curbCol, 0, square);

                // Dashed Centerline (Layer 2)
                for (float y = -size.y * 0.45f; y <= size.y * 0.45f; y += 3.2f)
                {
                    CreateSprite(rd.transform, $"Dash_{y:F0}", new Vector3(0f, y, 0f), new Vector3(0.18f, 1.6f, 1f), lineCol, 2, square);
                }
            }
            else
            {
                // Curbs on top and bottom (visual only, Layer 0 base)
                float halfH = size.y * 0.5f;
                CreateSprite(rd.transform, "CurbTop", new Vector3(0f, halfH + 0.15f, 0f), new Vector3(size.x, 0.3f, 1f), curbCol, 0, square);
                CreateSprite(rd.transform, "CurbBottom", new Vector3(0f, -halfH - 0.15f, 0f), new Vector3(size.x, 0.3f, 1f), curbCol, 0, square);

                // Dashed Centerline (Layer 2)
                for (float x = -size.x * 0.45f; x <= size.x * 0.45f; x += 3.2f)
                {
                    CreateSprite(rd.transform, $"Dash_{x:F0}", new Vector3(x, 0f, 0f), new Vector3(1.6f, 0.18f, 1f), lineCol, 2, square);
                }
            }

        }



        private static GameObject CreateCurvedMesh(Transform parent, string name, Vector2 center, float rInner, float rOuter, float startAngleDeg, float endAngleDeg, int steps, Color col, int sortingOrder)

        {

            GameObject go = new GameObject(name);

            go.transform.SetParent(parent, false);

            go.transform.localPosition = Vector3.zero;



            MeshFilter mf = go.AddComponent<MeshFilter>();

            MeshRenderer mr = go.AddComponent<MeshRenderer>();

            Material mat = TrafficTown2D.Core.RuntimeSpriteLoader.CreateDefaultSpriteMaterial();

            if (mat != null) mr.material = mat;

            mr.sortingOrder = sortingOrder;



            Mesh mesh = new Mesh();

            Vector3[] verts = new Vector3[(steps + 1) * 2];

            Vector3[] normals = new Vector3[verts.Length];

            Vector2[] uvs = new Vector2[verts.Length];

            Color[] cols = new Color[verts.Length];

            int[] tris = new int[steps * 6];

            bool ccw = endAngleDeg >= startAngleDeg;



            for (int i = 0; i <= steps; i++)

            {

                float t = i / (float)steps;

                float ang = Mathf.Lerp(startAngleDeg, endAngleDeg, t) * Mathf.Deg2Rad;

                float cos = Mathf.Cos(ang);

                float sin = Mathf.Sin(ang);



                verts[i * 2] = new Vector3(center.x + cos * rInner, center.y + sin * rInner, 0f);

                verts[i * 2 + 1] = new Vector3(center.x + cos * rOuter, center.y + sin * rOuter, 0f);

                normals[i * 2] = Vector3.back;

                normals[i * 2 + 1] = Vector3.back;

                uvs[i * 2] = new Vector2(t, 0f);

                uvs[i * 2 + 1] = new Vector2(t, 1f);

                cols[i * 2] = col;

                cols[i * 2 + 1] = col;



                if (i < steps)

                {

                    int b = i * 2;

                    if (ccw)

                    {

                        tris[i * 6 + 0] = b;

                        tris[i * 6 + 1] = b + 2;

                        tris[i * 6 + 2] = b + 1;

                        tris[i * 6 + 3] = b + 1;

                        tris[i * 6 + 4] = b + 2;

                        tris[i * 6 + 5] = b + 3;

                    }

                    else

                    {

                        tris[i * 6 + 0] = b;

                        tris[i * 6 + 1] = b + 1;

                        tris[i * 6 + 2] = b + 2;

                        tris[i * 6 + 3] = b + 1;

                        tris[i * 6 + 4] = b + 3;

                        tris[i * 6 + 5] = b + 2;

                    }

                }

            }



            mesh.vertices = verts;

            mesh.normals = normals;

            mesh.uv = uvs;

            mesh.colors = cols;

            mesh.triangles = tris;

            mesh.RecalculateBounds();

            mf.sharedMesh = mesh;

            return go;

        }

        private static void BuildRoundaboutArmFillets(Transform parent, string name, Vector2 center, Vector2 armDir, float outerRadius, float roadWidth, float filletRadius, Color roadCol, Color shoulderCol, Color curbCol)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);

            float halfW = roadWidth * 0.5f;
            float rf = filletRadius;
            float axisDist = Mathf.Sqrt((outerRadius + rf) * (outerRadius + rf) - (halfW + rf) * (halfW + rf));
            float perpDist = halfW + rf;
            Vector2 perpBase = new Vector2(-armDir.y, armDir.x);

            for (int s = 0; s < 2; s++)
            {
                Vector2 p = perpBase * (s == 0 ? -1f : 1f);
                Vector2 filletCenter = center + armDir * axisDist + p * perpDist;
                Vector2 pStraight = center + armDir * axisDist + p * halfW;
                Vector2 pCircle = center + (armDir * axisDist + p * perpDist).normalized * outerRadius;
                Vector2 interiorAnchor = center + armDir * (outerRadius - 1.0f) + p * (halfW - 0.5f);

                float a0 = Mathf.Atan2(pStraight.y - filletCenter.y, pStraight.x - filletCenter.x) * Mathf.Rad2Deg;
                float a1 = Mathf.Atan2(pCircle.y - filletCenter.y, pCircle.x - filletCenter.x) * Mathf.Rad2Deg;
                float delta = Mathf.DeltaAngle(a0, a1);
                float endA = a0 + delta;

                GameObject go = new GameObject($"FilletAsphalt_{s}");
                go.transform.SetParent(group.transform, false);
                MeshFilter mf = go.AddComponent<MeshFilter>();
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                Material mat = TrafficTown2D.Core.RuntimeSpriteLoader.CreateDefaultSpriteMaterial();
                if (mat != null) mr.material = mat;
                mr.sortingOrder = 1;

                const int steps = 14;
                Mesh mesh = new Mesh();
                Vector3[] verts = new Vector3[steps + 2];
                Vector3[] normals = new Vector3[verts.Length];
                Vector2[] uvs = new Vector2[verts.Length];
                Color[] cols = new Color[verts.Length];
                int[] tris = new int[steps * 3];

                verts[0] = new Vector3(interiorAnchor.x, interiorAnchor.y, 0f);
                normals[0] = Vector3.back;
                uvs[0] = new Vector2(0.5f, 0.5f);
                cols[0] = roadCol;

                bool ccw = endA >= a0;
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float ang = Mathf.Lerp(a0, endA, t) * Mathf.Deg2Rad;
                    verts[i + 1] = new Vector3(filletCenter.x + Mathf.Cos(ang) * rf, filletCenter.y + Mathf.Sin(ang) * rf, 0f);
                    normals[i + 1] = Vector3.back;
                    uvs[i + 1] = new Vector2(t, 1f);
                    cols[i + 1] = roadCol;
                    if (i < steps)
                    {
                        tris[i * 3 + 0] = 0;
                        tris[i * 3 + 1] = ccw ? i + 2 : i + 1;
                        tris[i * 3 + 2] = ccw ? i + 1 : i + 2;
                    }
                }
                mesh.vertices = verts;
                mesh.normals = normals;
                mesh.uv = uvs;
                mesh.colors = cols;
                mesh.triangles = tris;
                mesh.RecalculateBounds();
                mf.sharedMesh = mesh;

                CreateCurvedMesh(group.transform, $"FilletCurb_{s}", filletCenter, rf - 0.3f, rf, a0, endA, steps, curbCol, 0);
                CreateCurvedMesh(group.transform, $"FilletShoulder_{s}", filletCenter, rf - 0.9f, rf, a0, endA, steps, shoulderCol, -2);
            }
        }



        private static void BuildCurvedRoadCorridor(Transform parent, string name, Vector2 center, float radius, float width, float startAngleDeg, float endAngleDeg, Color roadCol, Color shoulderCol, Color curbCol, Color lineCol, Sprite square)

        {

            GameObject rd = new GameObject(name);

            rd.transform.SetParent(parent, false);

            rd.transform.localPosition = Vector3.zero;

            rd.transform.localRotation = Quaternion.identity;



            float totalAngle = endAngleDeg - startAngleDeg;

            float absAngle = Mathf.Abs(totalAngle);

            int steps = Mathf.Max(36, Mathf.CeilToInt(absAngle / 2f));

            float halfW = width * 0.5f;



            // 1. Continuous smooth shoulder mesh (Layer -2)
            CreateCurvedMesh(rd.transform, "Shoulder", center, radius - halfW - 1.2f, radius + halfW + 1.2f, startAngleDeg, endAngleDeg, steps, shoulderCol, -2);

            // 2. Inner & Outer Curb meshes (Layer 0 base)
            CreateCurvedMesh(rd.transform, "CurbInner", center, radius - halfW - 0.35f, radius - halfW, startAngleDeg, endAngleDeg, steps, curbCol, 0);
            CreateCurvedMesh(rd.transform, "CurbOuter", center, radius + halfW, radius + halfW + 0.35f, startAngleDeg, endAngleDeg, steps, curbCol, 0);

            // 3. Continuous smooth asphalt mesh (Layer 1 dark slate asphalt #262B30)
            CreateCurvedMesh(rd.transform, "Asphalt", center, radius - halfW, radius + halfW, startAngleDeg, endAngleDeg, steps, roadCol, 1);



            // 5. Dashed Centerline (Layer 2)

            float totalArcLen = radius * (absAngle * Mathf.Deg2Rad);

            float dashStep = 3.2f;

            float dashLen = 1.6f;

            for (float s = 1.6f; s <= totalArcLen - 1.2f; s += dashStep)

            {

                float t = s / totalArcLen;

                float a = startAngleDeg + t * totalAngle;

                float rad = a * Mathf.Deg2Rad;

                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                float tangentAngle = a + (totalAngle >= 0 ? 90f : -90f);

                Vector3 dashPos = center + dir * radius;

                CreateSprite(rd.transform, $"Dash_{s:F1}", dashPos, new Vector3(dashLen, 0.18f, 1f), lineCol, 2, square, Quaternion.Euler(0f, 0f, tangentAngle));

            }

        }



        private static void BuildRoadCorner(Transform parent, string name, Vector2 from, Vector2 to, float width, Color roadCol, Color shoulderCol, Color curbCol, Color lineCol, Sprite square)

        {

            // Simple connector patch between two road segments

            GameObject corner = new GameObject(name);

            corner.transform.SetParent(parent, false);

            Vector2 mid = (from + to) * 0.5f;

            corner.transform.position = new Vector3(mid.x, mid.y, 0f);



            Vector2 dir = to - from;

            float len = dir.magnitude;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            corner.transform.rotation = Quaternion.Euler(0f, 0f, angle);



            CreateSprite(corner.transform, "Shoulder", Vector3.zero, new Vector3(len + 1.2f, width + 1.2f, 1f), shoulderCol, -2, square);

            CreateSprite(corner.transform, "Asphalt", Vector3.zero, new Vector3(len + 0.5f, width, 1f), roadCol, 0, square);

            CreateSprite(corner.transform, "Dash", Vector3.zero, new Vector3(len * 0.7f, 0.18f, 1f), lineCol, 2, square);

        }



        private static void CreateGiveWayLine(Transform parent, string name, Vector2 pos, float width, Color col, Sprite square)

        {

            GameObject gw = new GameObject(name);

            gw.transform.SetParent(parent, false);

            gw.transform.position = new Vector3(pos.x, pos.y, 0f);



            // Double dashed line indicating Give-Way

            for (float x = -width * 0.4f; x <= width * 0.4f; x += 1.2f)

            {

                CreateSprite(gw.transform, $"D1_{x:F1}", new Vector3(x, 0.15f, 0f), new Vector3(0.7f, 0.18f, 1f), col, 3, square);

                CreateSprite(gw.transform, $"D2_{x:F1}", new Vector3(x, -0.15f, 0f), new Vector3(0.7f, 0.18f, 1f), col, 3, square);

            }

        }



        private static void CreateZebraCrossing(Transform parent, string name, Vector2 pos, Vector2 size, Sprite zebra)

        {

            GameObject z = new GameObject(name);

            z.transform.SetParent(parent, false);

            z.transform.position = new Vector3(pos.x, pos.y, 0f);



            if (zebra != null)

            {

                CreateSprite(z.transform, "ZebraStripes", Vector3.zero, new Vector3(size.x, size.y, 1f), Color.white, 3, zebra);

            }

            else

            {

                // Procedural fallback

                Sprite sq = LoadSpriteAsset(WorldSquareSpritePath);

                int stripes = 6;

                float step = size.x / stripes;

                for (int i = 0; i < stripes; i++)

                {

                    float x = -size.x * 0.5f + step * (i + 0.5f);

                    CreateSprite(z.transform, $"Stripe_{i}", new Vector3(x, 0f, 0f), new Vector3(step * 0.6f, size.y, 1f), Color.white, 3, sq);

                }

            }

        }



        private static void CreateEnvironmentScenery(Transform parent, Sprite square, Sprite circle)

        {

            GameObject scenery = new GameObject("Scenery");

            scenery.transform.SetParent(parent, false);



            // Roadside Trees

            Vector2[] treeSpots = new Vector2[]

            {

                new Vector2(-6f, -14f), new Vector2(6f, -14f),

                new Vector2(-6f, -6f),  new Vector2(6f, -6f),

                new Vector2(-12f, 2f),  new Vector2(-12f, -4f),

                new Vector2(18f, 4f),   new Vector2(26f, 4f),

                new Vector2(18f, -4f),  new Vector2(26f, -4f),

                new Vector2(34f, -4f),  new Vector2(34f, 6f),

                new Vector2(36f, 14f),  new Vector2(48f, 14f),

                new Vector2(54f, 22f),  new Vector2(54f, 28f),

                new Vector2(48f, 42f),  new Vector2(36f, 42f),

                new Vector2(26f, 50f),  new Vector2(12f, 50f),

                new Vector2(-8f, 64f),  new Vector2(8f, 64f),

                new Vector2(-14f, 80f), new Vector2(14f, 80f),

                new Vector2(-6f, 92f),  new Vector2(6f, 92f)

            };



            foreach (var spot in treeSpots)
            {
                CreateSprite(scenery.transform, $"Tree_{spot.x:F0}_{spot.y:F0}", new Vector3(spot.x, spot.y, 0f), new Vector3(2.2f, 2.2f, 1f), new Color(0.16f, 0.42f, 0.20f, 1f), 6, circle);
            }

            // Roadside Town Buildings around the final pedestrian crossing stretch (Y = 82 to 98)
            CreateStyledBuilding(scenery.transform, "TownBuilding_1", new Vector3(-8.2f, 85f, 0f), new Vector2(5.2f, 4.0f), new Color(0.72f, 0.32f, 0.28f, 1f), new Color(0.20f, 0.22f, 0.25f, 1f), square);
            CreateStyledBuilding(scenery.transform, "TownBuilding_2", new Vector3(-8.5f, 90f, 0f), new Vector2(5.5f, 4.2f), new Color(0.32f, 0.46f, 0.58f, 1f), new Color(0.18f, 0.20f, 0.24f, 1f), square);
            CreateStyledBuilding(scenery.transform, "TownBuilding_3", new Vector3(-8.2f, 95f, 0f), new Vector2(5.2f, 4.0f), new Color(0.82f, 0.75f, 0.60f, 1f), new Color(0.35f, 0.28f, 0.22f, 1f), square);

            CreateStyledBuilding(scenery.transform, "TownBuilding_4", new Vector3(8.2f, 85f, 0f), new Vector2(5.2f, 4.0f), new Color(0.80f, 0.70f, 0.58f, 1f), new Color(0.28f, 0.22f, 0.18f, 1f), square);
            CreateStyledBuilding(scenery.transform, "TownBuilding_5", new Vector3(8.5f, 90f, 0f), new Vector2(5.5f, 4.2f), new Color(0.65f, 0.35f, 0.30f, 1f), new Color(0.18f, 0.20f, 0.24f, 1f), square);
            CreateStyledBuilding(scenery.transform, "TownBuilding_6", new Vector3(8.2f, 95f, 0f), new Vector2(5.2f, 4.0f), new Color(0.42f, 0.55f, 0.46f, 1f), new Color(0.22f, 0.28f, 0.24f, 1f), square);
        }

        private static void CreateStyledBuilding(Transform parent, string name, Vector3 pos, Vector2 size, Color wallCol, Color roofCol, Sprite square)
        {
            GameObject bld = new GameObject(name);
            bld.transform.SetParent(parent, false);
            bld.transform.position = pos;

            // Base Wall
            CreateSprite(bld.transform, "Base", Vector3.zero, new Vector3(size.x, size.y, 1f), wallCol, 4, square);

            // Roof / Trim
            CreateSprite(bld.transform, "RoofTrim", new Vector3(0f, size.y * 0.42f, 0f), new Vector3(size.x * 1.05f, size.y * 0.16f, 1f), roofCol, 6, square);

            // Door / Entrance
            CreateSprite(bld.transform, "Door", new Vector3(0f, -size.y * 0.35f, 0f), new Vector3(size.x * 0.22f, size.y * 0.28f, 1f), new Color(0.25f, 0.20f, 0.18f, 1f), 5, square);

            // Windows
            Color winCol = new Color(0.68f, 0.85f, 0.95f, 0.9f);
            float wOffset = size.x * 0.28f;
            CreateSprite(bld.transform, "WindowL", new Vector3(-wOffset, size.y * 0.08f, 0f), new Vector3(size.x * 0.2f, size.y * 0.22f, 1f), winCol, 5, square);
            CreateSprite(bld.transform, "WindowR", new Vector3(wOffset, size.y * 0.08f, 0f), new Vector3(size.x * 0.2f, size.y * 0.22f, 1f), winCol, 5, square);
        }

        #endregion



        #region Trigger Helpers

        private static RoundaboutZoneTrigger CreateZoneTrigger(Transform parent, string name, Vector2 pos, Vector2 size, RoundaboutID rId, RoundaboutZoneType zType, int exitNum, float limit)

        {

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);

            obj.transform.position = new Vector3(pos.x, pos.y, 0f);



            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();

            col.size = size;

            col.isTrigger = true;



            RoundaboutZoneTrigger trigger = obj.AddComponent<RoundaboutZoneTrigger>();

            trigger.roundaboutId = rId;

            trigger.zoneType = zType;

            trigger.exitNumber = exitNum;

            trigger.zoneName = name;

            trigger.approachSpeedLimitKmh = limit;



            return trigger;

        }



        private static RoundaboutZoneTrigger CreateCirculationTrigger(Transform parent, string name, Vector2 center, float radius, RoundaboutID rId)

        {

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);

            obj.transform.position = new Vector3(center.x, center.y, 0f);



            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();

            col.radius = radius;

            col.isTrigger = true;



            RoundaboutZoneTrigger trigger = obj.AddComponent<RoundaboutZoneTrigger>();

            trigger.roundaboutId = rId;

            trigger.zoneType = RoundaboutZoneType.Circulation;

            trigger.centerPoint = center;

            trigger.zoneName = name;



            return trigger;

        }



        private static void CreateCheckpointTrigger(Transform parent, string name, Vector2 pos, Vector2 size, string checkpointId)

        {

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);

            obj.transform.position = new Vector3(pos.x, pos.y, 0f);



            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();

            col.size = size;

            col.isTrigger = true;



            RoundaboutCheckpointTrigger cp = obj.AddComponent<RoundaboutCheckpointTrigger>();

            cp.checkpointId = checkpointId;

        }



        private static void ConnectZoneTriggers(RoundaboutSafetyEvaluator evaluator, RoundaboutMissionController missionCtrl)

        {

            RoundaboutZoneTrigger[] triggers = UnityEngine.Object.FindObjectsByType<RoundaboutZoneTrigger>(FindObjectsSortMode.None);

            foreach (var t in triggers)

            {

                t.PlayerEntered += (zone, col) => evaluator.OnZoneEntered(zone);

                t.PlayerExited += (zone, col) => evaluator.OnZoneExited(zone);

            }



            RoundaboutCheckpointTrigger[] cps = UnityEngine.Object.FindObjectsByType<RoundaboutCheckpointTrigger>(FindObjectsSortMode.None);

            foreach (var cp in cps)

            {

                cp.CheckpointReached += (id) => missionCtrl.OnCheckpointReached(id);

            }

        }

        #endregion



        #region Player Car Construction

        private static GameObject BuildPlayerCar(Transform env)

        {

            GameObject car = new GameObject("PlayerCar");

            car.transform.SetParent(env, false);

            // Spawn at South approach of Roundabout 1, in the Indian LHT left-hand driving lane (X = -1.6, Y = -18)

            car.transform.position = new Vector3(-1.6f, -18f, 0f);

            car.transform.rotation = Quaternion.identity;

            car.tag = "Player";



            SpriteRenderer sr = car.AddComponent<SpriteRenderer>();

            sr.sprite = LoadSpriteAsset(CarBlueTopDownPath);

            sr.color = Color.white;

            sr.sortingOrder = 10;

            car.transform.localScale = new Vector3(0.65f, 0.65f, 1f);



            Rigidbody2D rb = car.AddComponent<Rigidbody2D>();

            rb.gravityScale = 0f;

            rb.freezeRotation = true;

            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;



            CapsuleCollider2D col = car.AddComponent<CapsuleCollider2D>();

            col.size = new Vector2(1.2f, 2.5f);

            col.direction = CapsuleDirection2D.Vertical;



            car.AddComponent<Level3PlayerCar>();

            car.AddComponent<CarIndicatorController>();



            return car;

        }

        #endregion



        #region Traffic & Pedestrian Spawning

        private static void SpawnTrafficAndPedestrians(Transform env, RoundaboutSafetyEvaluator evaluator)

        {

            Transform existingTraffic = env.Find("TrafficAndPedestrians");
            if (existingTraffic != null)
            {
                RoundaboutTrafficVehicle[] existingVehicles = existingTraffic.GetComponentsInChildren<RoundaboutTrafficVehicle>();
                if (existingVehicles.Length < 16 || existingTraffic.Find("R1_TrafficCar_2") == null || existingTraffic.Find("R2_TrafficCar_5") == null)
                {
                    SafeDestroy(existingTraffic.gameObject);
                }
                else
                {
                    foreach (var v in existingVehicles) evaluator.RegisterTraffic(v);
                    RoundaboutPedestrian[] existingPeds = existingTraffic.GetComponentsInChildren<RoundaboutPedestrian>();
                    foreach (var p in existingPeds) evaluator.RegisterPedestrian(p);
                    return;
                }
            }

            GameObject trafficRoot = new GameObject("TrafficAndPedestrians");
            trafficRoot.transform.SetParent(env, false);

            Sprite redCar = LoadSpriteAsset(CarRedTopDownPath);
            Sprite taxiCar = LoadSpriteAsset(TaxiTopDownPath);
            Sprite bus = LoadSpriteAsset(BusTopDownPath);
            Sprite boyPed = LoadSpriteAsset(PedestrianBoyPath);
            Sprite darkPed = LoadSpriteAsset(PedestrianDarkPath);

            // ==========================================
            // Roundabout 1 Traffic (2 circulating vehicles, brisk roundabout speed)
            // ==========================================
            List<Vector2> r1Path = GenerateCircularPath(new Vector2(0f, 0f), 6.15f, 16, true);
            RoundaboutTrafficVehicle r1Car1 = SpawnAIPlaneVehicle(trafficRoot.transform, "R1_TrafficCar_1", r1Path, redCar, 6.2f);
            evaluator.RegisterTraffic(r1Car1);

            List<Vector2> r1PathShifted = ShiftPath(r1Path, 8);
            RoundaboutTrafficVehicle r1Car2 = SpawnAIPlaneVehicle(trafficRoot.transform, "R1_TrafficCar_2", r1PathShifted, taxiCar, 6.2f);
            evaluator.RegisterTraffic(r1Car2);

            // ==========================================
            // Roundabout 2 Traffic (5 circulating vehicles spaced out, dynamic speed)
            // ==========================================
            List<Vector2> r2Path = GenerateCircularPath(new Vector2(42f, 22f), 7.0f, 18, true);
            RoundaboutTrafficVehicle r2Car1 = SpawnAIPlaneVehicle(trafficRoot.transform, "R2_TrafficCar_1", r2Path, taxiCar, 6.5f);
            evaluator.RegisterTraffic(r2Car1);

            List<Vector2> r2PathShifted1 = ShiftPath(r2Path, 4);
            RoundaboutTrafficVehicle r2Car2 = SpawnAIPlaneVehicle(trafficRoot.transform, "R2_TrafficCar_2", r2PathShifted1, redCar, 6.5f);
            evaluator.RegisterTraffic(r2Car2);

            List<Vector2> r2PathShifted2 = ShiftPath(r2Path, 8);
            RoundaboutTrafficVehicle r2Car3 = SpawnAIPlaneVehicle(trafficRoot.transform, "R2_TrafficCar_3", r2PathShifted2, bus, 6.2f);
            evaluator.RegisterTraffic(r2Car3);

            List<Vector2> r2PathShifted3 = ShiftPath(r2Path, 12);
            RoundaboutTrafficVehicle r2Car4 = SpawnAIPlaneVehicle(trafficRoot.transform, "R2_TrafficCar_4", r2PathShifted3, taxiCar, 6.5f);
            evaluator.RegisterTraffic(r2Car4);

            List<Vector2> r2PathShifted4 = ShiftPath(r2Path, 16);
            RoundaboutTrafficVehicle r2Car5 = SpawnAIPlaneVehicle(trafficRoot.transform, "R2_TrafficCar_5", r2PathShifted4, redCar, 6.3f);
            evaluator.RegisterTraffic(r2Car5);

            // ==========================================
            // Connecting Road 1 Oncoming Traffic (Indian LHT: Westbound oncoming uses South lane Y = -1.8f)
            // ==========================================
            List<Vector2> conn1Path1 = new List<Vector2> { new Vector2(34f, -1.8f), new Vector2(12f, -1.8f) };
            RoundaboutTrafficVehicle conn1Car1 = SpawnAIPlaneVehicle(trafficRoot.transform, "ConnRoad1_OncomingCar_1", conn1Path1, redCar, 6.5f, true);
            evaluator.RegisterTraffic(conn1Car1);

            List<Vector2> conn1Path2 = new List<Vector2> { new Vector2(22f, -1.8f), new Vector2(10f, -1.8f) };
            RoundaboutTrafficVehicle conn1Car2 = SpawnAIPlaneVehicle(trafficRoot.transform, "ConnRoad1_OncomingCar_2", conn1Path2, taxiCar, 6.5f, true);
            evaluator.RegisterTraffic(conn1Car2);

            // ==========================================
            // Roundabout 2 Pedestrian (Zebra Crossing at Y = 36.5)
            // ==========================================
            RoundaboutPedestrian r2Ped = SpawnPedestrian(trafficRoot.transform, "R2_CrossingPedestrian", new Vector2(38.8f, 36.5f), new Vector2(45.2f, 36.5f), boyPed, 1.4f);
            evaluator.RegisterPedestrian(r2Ped);

            // ==========================================
            // Connecting Road 2 Oncoming Traffic (Indian LHT: Eastbound oncoming uses North lane Y = 54.8f)
            // ==========================================
            List<Vector2> conn2Path1 = new List<Vector2> { new Vector2(10f, 54.8f), new Vector2(24f, 54.8f) };
            RoundaboutTrafficVehicle conn2Car1 = SpawnAIPlaneVehicle(trafficRoot.transform, "ConnRoad2_OncomingCar_1", conn2Path1, taxiCar, 6.5f, true);
            evaluator.RegisterTraffic(conn2Car1);

            List<Vector2> conn2Path2 = new List<Vector2> { new Vector2(22f, 54.8f), new Vector2(34f, 54.8f) };
            RoundaboutTrafficVehicle conn2Car2 = SpawnAIPlaneVehicle(trafficRoot.transform, "ConnRoad2_OncomingCar_2", conn2Path2, redCar, 6.5f, true);
            evaluator.RegisterTraffic(conn2Car2);

            // ==========================================
            // Roundabout 3 Traffic (5 circulating vehicles, brisk roundabout flow)
            // ==========================================
            List<Vector2> r3Path = GenerateCircularPath(new Vector2(0f, 72f), 8.1f, 20, true);
            RoundaboutTrafficVehicle r3Car1 = SpawnAIPlaneVehicle(trafficRoot.transform, "R3_TrafficCar_1", r3Path, bus, 6.6f);
            evaluator.RegisterTraffic(r3Car1);

            List<Vector2> r3PathShifted1 = ShiftPath(r3Path, 4);
            RoundaboutTrafficVehicle r3Car2 = SpawnAIPlaneVehicle(trafficRoot.transform, "R3_TrafficCar_2", r3PathShifted1, taxiCar, 6.8f);
            evaluator.RegisterTraffic(r3Car2);

            List<Vector2> r3PathShifted2 = ShiftPath(r3Path, 8);
            RoundaboutTrafficVehicle r3Car3 = SpawnAIPlaneVehicle(trafficRoot.transform, "R3_TrafficCar_3", r3PathShifted2, redCar, 6.6f);
            evaluator.RegisterTraffic(r3Car3);

            List<Vector2> r3PathShifted3 = ShiftPath(r3Path, 13);
            RoundaboutTrafficVehicle r3Car4 = SpawnAIPlaneVehicle(trafficRoot.transform, "R3_TrafficCar_4", r3PathShifted3, taxiCar, 6.8f);
            evaluator.RegisterTraffic(r3Car4);

            List<Vector2> r3PathShifted4 = ShiftPath(r3Path, 17);
            RoundaboutTrafficVehicle r3Car5 = SpawnAIPlaneVehicle(trafficRoot.transform, "R3_TrafficCar_5", r3PathShifted4, bus, 6.6f);
            evaluator.RegisterTraffic(r3Car5);

            // ==========================================
            // Roundabout 3 Pedestrian (Zebra Crossing at Y = 88.0)
            // ==========================================
            RoundaboutPedestrian r3Ped = SpawnPedestrian(trafficRoot.transform, "R3_CrossingPedestrian", new Vector2(-3.4f, 88.0f), new Vector2(3.4f, 88.0f), darkPed, 1.3f);
            evaluator.RegisterPedestrian(r3Ped);

        }



        private static List<Vector2> GenerateCircularPath(Vector2 center, float radius, int steps, bool clockwise)

        {

            List<Vector2> pts = new List<Vector2>();

            for (int i = 0; i < steps; i++)

            {

                // In clockwise circulation, angle decreases as t increases

                float t = (float)i / steps;

                float angle = (clockwise ? (1f - t) : t) * Mathf.PI * 2f;

                pts.Add(center + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius));

            }

            return pts;

        }



        private static List<Vector2> ShiftPath(List<Vector2> path, int shift)

        {

            List<Vector2> shifted = new List<Vector2>();

            for (int i = 0; i < path.Count; i++)

            {

                shifted.Add(path[(i + shift) % path.Count]);

            }

            return shifted;

        }



        private static RoundaboutTrafficVehicle SpawnAIPlaneVehicle(Transform parent, string name, List<Vector2> path, Sprite sprite, float speed, bool teleport = false)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 9;
            obj.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

            CapsuleCollider2D col = obj.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(1.2f, 2.5f);
            col.direction = CapsuleDirection2D.Vertical;
            col.isTrigger = false;

            RoundaboutTrafficVehicle vehicle = obj.AddComponent<RoundaboutTrafficVehicle>();
            vehicle.SetupPath(path, true, speed, teleport);

            return vehicle;

        }



        private static RoundaboutPedestrian SpawnPedestrian(Transform parent, string name, Vector2 a, Vector2 b, Sprite sprite, float speed)

        {

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);

            obj.transform.position = new Vector3(a.x, a.y, 0f);



            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();

            sr.sprite = sprite;

            sr.sortingOrder = 8;

            obj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);



            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();

            col.radius = 0.65f;

            col.isTrigger = true;



            RoundaboutPedestrian ped = obj.AddComponent<RoundaboutPedestrian>();

            ped.Setup(a, b, speed);



            return ped;

        }

        #endregion



        #region UI Construction

                private static Level9UIController EnsureUI()

        {

            Canvas canvas = FindSceneCanvas();

            if (canvas == null)

            {

                GameObject canvasObj = new GameObject("Level9_Canvas");

                canvas = canvasObj.AddComponent<Canvas>();

                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                canvasObj.AddComponent<CanvasScaler>();

                canvasObj.AddComponent<GraphicRaycaster>();

            }



            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            scaler.referenceResolution = new Vector2(1280, 720);

            scaler.matchWidthOrHeight = 0.5f;



            // Remove legacy placeholder HUD to avoid duplicate HUD cards

            Transform oldHUD = canvas.transform.Find("HUD");

            if (oldHUD != null)

            {

                SafeDestroy(oldHUD.gameObject);

            }



            // Clean legacy UI children

            for (int i = canvas.transform.childCount - 1; i >= 0; i--)

            {

                Transform child = canvas.transform.GetChild(i);

                if (child.name != "Environment" && child.name != "EventSystem")

                    SafeDestroy(child.gameObject);

            }



            Level9UIController ui = canvas.GetComponent<Level9UIController>();

            if (ui == null)

                ui = canvas.gameObject.AddComponent<Level9UIController>();



            Sprite cardSpr = StickerAssetFactory.GetCard();

            Sprite cardShadowSpr = StickerAssetFactory.GetCardShadow();

            Sprite pillSpr = StickerAssetFactory.GetPill();

            Sprite btnPrimarySpr = StickerAssetFactory.GetButtonPrimary();

            Sprite btnSecondarySpr = StickerAssetFactory.GetButtonSecondary();

            Sprite btnShadowSpr = StickerAssetFactory.GetButtonShadow();

            Sprite circleSpr = StickerAssetFactory.GetCircle();

            Sprite circleShadowSpr = StickerAssetFactory.GetCircleShadow();

            Sprite trackSpr = StickerAssetFactory.GetProgressTrack();

            Sprite fillSpr = StickerAssetFactory.GetProgressFill();



            // 1. Mission Card (Top-Left: Standard Sticker Mission Card)

            RectTransform mCardRt = StickerHUDHelper.EnsureMissionCard(canvas.transform, "MISSION 1 / 5", "ROUNDABOUT BASICS", new string[] { "Approach Roundabout 1, slow down (< 25 km/h), yield to circulating traffic, and take 1st exit East." }, new int[] { 0 });

            GameObject mCard = mCardRt.gameObject;

            TMP_Text mBadge = mCard.transform.Find("Face/Pill/Text")?.GetComponent<TMP_Text>();

            TMP_Text mTitle = mCard.transform.Find("Face/Title")?.GetComponent<TMP_Text>();

            TMP_Text mObj = mCard.transform.Find("Face/ObjectivesList/Objective_0/Label")?.GetComponent<TMP_Text>();

            TMP_Text mChecklist = mObj;



            // 2. Score Card & Pause Button (Unified Clean Sticker Style)

            RectTransform scoreCardRt = StickerHUDHelper.EnsureScoreAndMeterCard(canvas.transform, 100, 1f);

            StickerHUDHelper.EnsurePauseButton(canvas.transform, () =>

            {

                Time.timeScale = Time.timeScale > 0.01f ? 0f : 1f;

            });



            TMP_Text sVal = scoreCardRt.Find("Face/ScoreValue")?.GetComponent<TMP_Text>();

            TMP_Text sfVal = null;

            Image barFill = scoreCardRt.Find("Face/MeterBar/Fill")?.GetComponent<Image>();

            TMP_Text statsVal = null;



            // 3. Compact Status Pill (Top-Center)
            GameObject pill = CreateUIPanel(canvas.transform, "StatusPill", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(320f, 44f), ThemeColors.LightMint);
            pill.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(pill, ThemeColors.Emerald);
            Image pillBg = pill.GetComponent<Image>();
            TMP_Text pTitle = CreateUIText(pill.transform, "PillTitle", "[ROAD CLEAR]", 13.5f, TextAlignmentOptions.Center, new Vector2(300f, 18f), new Vector2(0f, -5f), new Vector2(0.5f, 1f));
            pTitle.fontStyle = FontStyles.Bold;
            pTitle.color = ThemeColors.LightTextPositive;
            TMP_Text pReason = CreateUIText(pill.transform, "PillReason", "Navigating Safely", 10.5f, TextAlignmentOptions.Center, new Vector2(300f, 16f), new Vector2(0f, -24f), new Vector2(0.5f, 1f));
            pReason.color = ThemeColors.LightTextPositive;

            // 4. Standardized KeyCap Hints Bar (Bottom-Center, y = 10px below CarIndicatorHUD at y = 54px)
            StickerHUDHelper.EnsureKeyCapHints(canvas.transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("Q / E", "Signal")
            });
            GameObject ctrlCard = canvas.transform.Find("KeyCapHintsRow")?.gameObject;

            // 5. Single Unified Feedback Banner (Top-Center cleanly below StatusPill)
            GameObject fBanner = CreateUIPanel(canvas.transform, "FeedbackBanner", new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(440f, 42f), ThemeColors.LightSkyMist);
            fBanner.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(fBanner, ThemeColors.SkyBlue);
            CanvasGroup fGroup = fBanner.AddComponent<CanvasGroup>();
            TMP_Text fText = CreateUIText(fBanner.transform, "Text", "Drive safely.", 14f, TextAlignmentOptions.Center, new Vector2(416f, 32f), Vector2.zero, new Vector2(0.5f, 0.5f));
            fText.fontStyle = FontStyles.Bold;
            fText.color = ThemeColors.LightTextInk;
            fBanner.SetActive(false);

            // 6. Completion Modal (Centered overlay)
            GameObject overlayObj = FindOrCreateChild(canvas.transform, "CompletionModalOverlay");
            RectTransform overlayRt = GetOrAdd<RectTransform>(overlayObj);
            StickerHUDHelper.SetFullScreen(overlayRt);
            Image overlayImg = GetOrAdd<Image>(overlayObj);
            overlayImg.color = ThemeColors.LightModalBackdrop;
            overlayImg.raycastTarget = true;

            GameObject modalShadow = CreateUIPanel(overlayObj.transform, "ModalCard_Shadow", new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(620f, 540f), ThemeColors.LightCardShadow);
            modalShadow.GetComponent<Image>().sprite = cardShadowSpr;
            modalShadow.GetComponent<Image>().raycastTarget = false;

            GameObject compModal = CreateUIPanel(overlayObj.transform, "CompletionModal", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 540f), ThemeColors.LightCardCream);
            compModal.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(compModal, ThemeColors.MenuRoseOutline);
            CanvasGroup compGroup = compModal.AddComponent<CanvasGroup>();

            TMP_Text cTitle = CreateUIText(compModal.transform, "Title", "LEVEL 9 COMPLETED!", 30f, TextAlignmentOptions.Center, new Vector2(580f, 40f), new Vector2(0f, -24f), new Vector2(0.5f, 1f));
            cTitle.fontStyle = FontStyles.Bold;
            cTitle.color = ThemeColors.LightTextInk;

            GameObject subPill = CreateUIPanel(compModal.transform, "SubPill", new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(360f, 32f), ThemeColors.LightLavender);
            subPill.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(subPill, ThemeColors.LightLavenderBorder);
            TMP_Text cSub = CreateUIText(subPill.transform, "Sub", "Master of Roundabout Rules", 14f, TextAlignmentOptions.Center, new Vector2(340f, 26f), Vector2.zero, new Vector2(0.5f, 0.5f));
            cSub.fontStyle = FontStyles.Bold;
            cSub.color = ThemeColors.LightTextViolet;

            // Elevated Slate Star & Score Card
            GameObject innerCard = CreateUIPanel(compModal.transform, "InnerCard", new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(560f, 110f), ThemeColors.LightSkyMist);
            innerCard.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(innerCard, ThemeColors.SkyBlue);

            TMP_Text cStars = CreateUIText(innerCard.transform, "Stars", "*** 3 / 3 STARS ***", 30f, TextAlignmentOptions.Center, new Vector2(520f, 40f), new Vector2(0f, -10f), new Vector2(0.5f, 1f));
            cStars.fontStyle = FontStyles.Bold;
            cStars.color = ThemeColors.Amber;

            TMP_Text cScore = CreateUIText(innerCard.transform, "Score", "FINAL SCORE: 150", 24f, TextAlignmentOptions.Center, new Vector2(520f, 36f), new Vector2(0f, -55f), new Vector2(0.5f, 1f));
            cScore.fontStyle = FontStyles.Bold;
            cScore.color = ThemeColors.LightTextInk;

            TMP_Text cStats = CreateUIText(compModal.transform, "Stats", "Safety Rating: 100% | Well Done!", 16f, TextAlignmentOptions.Center, new Vector2(560f, 60f), new Vector2(0f, -230f), new Vector2(0.5f, 1f));
            cStats.fontStyle = FontStyles.Bold;
            cStats.color = ThemeColors.LightTextMuted;

            // Buttons: Stacked Primary & Secondary
            Button nextBtn = CreateStickerBtn(compModal.transform, "NextBtn", "NEXT LEVEL", new Vector2(0f, -320f), new Vector2(420f, 76f), ThemeColors.LightPrimaryLavender, ThemeColors.LightTextViolet, 8f);
            Button replayBtn = CreateStickerBtn(compModal.transform, "ReplayBtn", "REPLAY", new Vector2(-115f, -415f), new Vector2(200f, 64f), ThemeColors.LightSkyMist, ThemeColors.LightTextInk, 6f);
            Button menuBtn = CreateStickerBtn(compModal.transform, "MenuBtn", "MAIN MENU", new Vector2(115f, -415f), new Vector2(200f, 64f), ThemeColors.LightSkyMist, ThemeColors.LightTextInk, 6f);



            overlayObj.SetActive(false);



            // Bind Fields via Reflection

            SetField(ui, "missionBadge", mBadge);

            SetField(ui, "missionTitle", mTitle);

            SetField(ui, "missionObjective", mObj);

            SetField(ui, "missionChecklistText", mChecklist);

            SetField(ui, "scoreText", sVal);

            SetField(ui, "safetyText", sfVal);

            SetField(ui, "statsText", statsVal);

            SetField(ui, "safetyBarFill", barFill);

            SetField(ui, "statusPillRoot", pill);

            SetField(ui, "statusPillBg", pillBg);

            SetField(ui, "statusTitleText", pTitle);

            SetField(ui, "statusReasonText", pReason);

            SetField(ui, "feedbackBanner", fBanner);

            SetField(ui, "feedbackGroup", fGroup);

            SetField(ui, "feedbackText", fText);

            SetField(ui, "controlsCard", ctrlCard);

            SetField(ui, "completionModal", overlayObj);

            SetField(ui, "completionGroup", compGroup);

            SetField(ui, "completionTitle", cTitle);

            SetField(ui, "completionSubtitle", cSub);

            SetField(ui, "completionStars", cStars);

            SetField(ui, "completionScore", cScore);

            SetField(ui, "completionStats", cStats);

            SetField(ui, "replayButton", replayBtn);

            SetField(ui, "nextLevelButton", nextBtn);

            SetField(ui, "menuButton", menuBtn);



            return ui;

        }



        private static Button CreateStickerBtn(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color fillCol, Color textCol, float shadowOffset)

        {

            GameObject root = new GameObject(name, typeof(RectTransform));

            root.transform.SetParent(parent, false);

            RectTransform rootRt = root.GetComponent<RectTransform>();

            rootRt.anchorMin = new Vector2(0.5f, 1f);

            rootRt.anchorMax = new Vector2(0.5f, 1f);

            rootRt.pivot = new Vector2(0.5f, 0.5f);

            rootRt.anchoredPosition = pos;

            rootRt.sizeDelta = size;



            GameObject shadow = new GameObject("Shadow", typeof(RectTransform), typeof(Image));

            shadow.transform.SetParent(root.transform, false);

            StickerHUDHelper.SetRect(shadow.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -shadowOffset), size);

            Image sImg = shadow.GetComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetButtonShadow();
            sImg.color = ThemeColors.LightCardShadow;
            sImg.raycastTarget = false;

            GameObject face = new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(Button), typeof(StickerButton));
            face.transform.SetParent(root.transform, false);
            StickerHUDHelper.SetRect(face.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image fImg = face.GetComponent<Image>();
            bool isPrimary = fillCol == ThemeColors.LightPrimaryLavender || fillCol == ThemeColors.Purple;
            fImg.sprite = isPrimary ? StickerAssetFactory.GetButtonPrimary() : StickerAssetFactory.GetButtonSecondary();
            fImg.color = fillCol;
            fImg.raycastTarget = true;
            StickerAssetFactory.ApplyButtonOutline(face, isPrimary ? ThemeColors.LightLavenderBorder : ThemeColors.SkyBlue, isPrimary);



            TMP_Text lbl = CreateUIText(face.transform, "Label", label, size.y > 70f ? 26f : 20f, TextAlignmentOptions.Center, size, Vector2.zero, new Vector2(0.5f, 0.5f));

            lbl.fontStyle = FontStyles.Bold;

            lbl.color = textCol;



            StickerButton sticker = face.GetComponent<StickerButton>();

            sticker.Configure(shadow.GetComponent<RectTransform>(), face.GetComponent<RectTransform>(), shadowOffset);



            return face.GetComponent<Button>();

        }

private static void EnsureIntroPanel(Level3PlayerCar playerCar)

        {

            Canvas canvas = FindSceneCanvas();

            if (canvas == null) return;

            LevelIntroController strayCanvasIntro = canvas.GetComponent<LevelIntroController>();
            if (strayCanvasIntro != null)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(strayCanvasIntro);
                else UnityEngine.Object.DestroyImmediate(strayCanvasIntro);
            }

            Transform existingIntro = canvas.transform.Find("Level9_IntroPanel");

            GameObject modal = existingIntro != null ? existingIntro.gameObject : null;

            Button gotItBtn = null;

            TMP_Text title = null;

            TMP_Text bodyText = null;

            if (modal == null)
            {
                modal = CreateUIPanel(canvas.transform, "Level9_IntroPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 440f), ThemeColors.LightCardCream);
                Image modalImg = modal.GetComponent<Image>();
                if (modalImg != null)
                {
                    modalImg.sprite = StickerAssetFactory.GetCard();
                    modalImg.type = Image.Type.Sliced;
                }
                StickerAssetFactory.ApplyCardOutline(modal, ThemeColors.MenuRoseOutline);

                title = CreateUIText(modal.transform, "Title", "ROUNDABOUT RULES", 22f, TextAlignmentOptions.Center, new Vector2(520f, 32f), new Vector2(0f, -22f), new Vector2(0.5f, 1f));
                title.fontStyle = FontStyles.Bold;
                title.color = ThemeColors.LightTextInk;

                TMP_Text sub = CreateUIText(modal.transform, "Sub", "Slow Down. Give Way. Choose Your Exit.", 13.5f, TextAlignmentOptions.Center, new Vector2(520f, 22f), new Vector2(0f, -54f), new Vector2(0.5f, 1f));
                sub.color = ThemeColors.LightTextViolet;

                string body = "<b>HOW TO NAVIGATE ROUNDABOUTS SAFELY:</b>\n\n" +
                              "1. <b>REDUCE SPEED:</b> Slow down before entering (< 25 km/h).\n" +
                              "2. <b>GIVE WAY TO RIGHT:</b> Vehicles already circulating have priority. Wait for a safe opening.\n" +
                              "3. <b>CIRCULATE CLOCKWISE:</b> Follow traffic around the central island.\n" +
                              "4. <b>SIGNAL BEFORE EXITING:</b> Press <b>Q</b> or <b>E</b> to indicate before turning off.\n" +
                              "5. <b>YIELD TO PEDESTRIANS:</b> Stop at zebra crossings on entry and exit arms.";

                bodyText = CreateUIText(modal.transform, "Body", body, 13f, TextAlignmentOptions.Left, new Vector2(520f, 230f), new Vector2(30f, -85f), new Vector2(0f, 1f));
                bodyText.color = ThemeColors.LightTextInk;

                gotItBtn = CreateUIButton(modal.transform, "GotItBtn", "LET'S DRIVE!", new Vector2(0f, 35f), new Vector2(170f, 44f), ThemeColors.LightPrimaryLavender);
                StickerAssetFactory.ApplyButtonOutline(gotItBtn.gameObject, ThemeColors.LightLavenderBorder, true);
                TMP_Text gotItLbl = gotItBtn.GetComponentInChildren<TMP_Text>(true);
                if (gotItLbl != null) gotItLbl.color = ThemeColors.LightTextViolet;
            }
            else
            {
                gotItBtn = modal.GetComponentInChildren<Button>(true);
                title = modal.transform.Find("Title")?.GetComponent<TMP_Text>();
                bodyText = modal.transform.Find("Body")?.GetComponent<TMP_Text>() ?? modal.transform.Find("ContentBox")?.GetComponentInChildren<TMP_Text>(true);
                Image modalImg = modal.GetComponent<Image>();
                if (modalImg != null)
                {
                    modalImg.sprite = StickerAssetFactory.GetCard();
                    modalImg.type = Image.Type.Sliced;
                    modalImg.color = ThemeColors.LightCardCream;
                }
                StickerAssetFactory.ApplyCardOutline(modal, ThemeColors.MenuRoseOutline);
                if (title != null) title.color = ThemeColors.LightTextInk;
                if (bodyText != null) bodyText.color = ThemeColors.LightTextInk;
            }

            LevelIntroController introCtrl = modal.GetComponent<LevelIntroController>();
            if (introCtrl == null) introCtrl = modal.AddComponent<LevelIntroController>();
            SetField(introCtrl, "introPanel", modal);
            if (gotItBtn != null) SetField(introCtrl, "gotItButton", gotItBtn);
            if (title != null) SetField(introCtrl, "titleText", title);
            if (bodyText != null) SetField(introCtrl, "messageText", bodyText);

            if (introCtrl.hasDismissed)
            {
                modal.SetActive(false);
                return;
            }

            modal.SetActive(true);
            modal.transform.SetAsLastSibling();

            if (gotItBtn != null)

            {

                gotItBtn.gameObject.SetActive(true);
                gotItBtn.enabled = true;
                gotItBtn.interactable = true;
                Image btnImg = gotItBtn.GetComponent<Image>();
                if (btnImg != null)
                {
                    btnImg.raycastTarget = true;
                    if (gotItBtn.targetGraphic == null) gotItBtn.targetGraphic = btnImg;
                }
                Navigation nav = gotItBtn.navigation;
                nav.mode = Navigation.Mode.None;
                gotItBtn.navigation = nav;

                Graphic[] childGraphics = gotItBtn.GetComponentsInChildren<Graphic>(true);

                for (int i = 0; i < childGraphics.Length; i++)

                {

                    if (childGraphics[i] != gotItBtn.targetGraphic && childGraphics[i].gameObject != gotItBtn.gameObject)

                    {

                        childGraphics[i].raycastTarget = false;

                    }

                }

                gotItBtn.onClick.RemoveAllListeners();

                gotItBtn.onClick.AddListener(() =>

                {

                    EventSystem.current?.SetSelectedGameObject(null);
                    introCtrl.DismissIntro();
                    modal.SetActive(false);

                    Time.timeScale = 1f;

                    if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Playing);

                    if (playerCar != null)

                    {

                        playerCar.SetControlEnabled(true);

                    }

                });

            }



            if (playerCar != null)

            {

                playerCar.SetControlEnabled(false);

            }

        }

        #endregion



        #region UI Component Helpers

        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)

        {

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);



            RectTransform rt = obj.AddComponent<RectTransform>();

            rt.anchorMin = anchor;

            rt.anchorMax = anchor;

            rt.pivot = anchor;

            rt.anchoredPosition = pos;

            rt.sizeDelta = size;



            Image img = obj.AddComponent<Image>();

            img.color = color;



            Sprite rounded = LoadSpriteAsset(RoundedPanelPath);

            if (rounded != null)

            {

                img.sprite = rounded;

                img.type = Image.Type.Sliced;

            }



            return obj;

        }



        private static TMP_Text CreateUIText(Transform parent, string name, string text, float fontSize, TextAlignmentOptions align, Vector2 size, Vector2 pos, Vector2 pivot)

        {

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);



            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();

            tmp.text = text;

            tmp.fontSize = fontSize;

            tmp.alignment = align;

            tmp.color = Color.white;

            tmp.textWrappingMode = TextWrappingModes.Normal;

            tmp.raycastTarget = false;



            RectTransform rt = tmp.rectTransform;

            rt.pivot = pivot;

            rt.anchorMin = pivot;

            rt.anchorMax = pivot;

            rt.anchoredPosition = pos;

            rt.sizeDelta = size;



            return tmp;

        }



        private static Button CreateUIButton(Transform parent, string name, string text, Vector2 pos, Vector2 size, Color color)

        {

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);



            RectTransform rt = obj.AddComponent<RectTransform>();

            rt.anchorMin = new Vector2(0.5f, 0f);

            rt.anchorMax = new Vector2(0.5f, 0f);

            rt.pivot = new Vector2(0.5f, 0.5f);

            rt.anchoredPosition = pos;

            rt.sizeDelta = size;



            Image img = obj.AddComponent<Image>();

            img.color = color;

            img.raycastTarget = true;

            Sprite rounded = LoadSpriteAsset(RoundedPanelPath);

            if (rounded != null)

            {

                img.sprite = rounded;

                img.type = Image.Type.Sliced;

            }



            Button btn = obj.AddComponent<Button>();



            TMP_Text txt = CreateUIText(obj.transform, "Label", text, 14f, TextAlignmentOptions.Center, size, Vector2.zero, new Vector2(0.5f, 0.5f));

            txt.fontStyle = FontStyles.Bold;

            txt.raycastTarget = false;



            return btn;

        }



        private static void CreateSignPost(Transform parent, string name, Vector3 pos, string text, Color badgeColor)

        {

            GameObject signObj = new GameObject(name);

            signObj.transform.SetParent(parent, false);

            signObj.transform.position = pos;



            Sprite square = LoadSpriteAsset(WorldSquareSpritePath);



            // Post
            CreateSprite(signObj.transform, "Post", new Vector3(0f, -0.6f, 0f), new Vector3(0.18f, 1.4f, 1f), new Color(0.4f, 0.45f, 0.5f, 1f), 11, square);

            // Dark border for badge
            CreateSprite(signObj.transform, "BadgeBorder", new Vector3(0f, 0.6f, 0f), new Vector3(2.96f, 1.5f, 1f), new Color(0.12f, 0.14f, 0.16f, 1f), 12, square);

            // Badge
            GameObject badge = CreateSprite(signObj.transform, "Badge", new Vector3(0f, 0.6f, 0f), new Vector3(2.8f, 1.35f, 1f), badgeColor, 13, square);

            // Text
            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(badge.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 3.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            if (txtObj.TryGetComponent<MeshRenderer>(out var mr)) mr.sortingOrder = 14;
            tmp.rectTransform.sizeDelta = new Vector2(2.8f, 1.35f);

        }

        #endregion



        #region General Helpers

        public static GameObject CreateSprite(Transform parent, string name, Vector3 localPos, Vector3 localScale, Color color, int sortingOrder, Sprite sprite)

        {

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);

            obj.transform.localPosition = localPos;

            obj.transform.localScale = localScale;



            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();

            sr.sprite = sprite;

            sr.color = color;

            sr.sortingOrder = sortingOrder;



            return obj;

        }



        public static GameObject CreateSprite(Transform parent, string name, Vector3 localPos, Vector3 localScale, Color color, int sortingOrder, Sprite sprite, Quaternion rotation)

        {

            GameObject obj = CreateSprite(parent, name, localPos, localScale, color, sortingOrder, sprite);

            obj.transform.localRotation = rotation;

            return obj;

        }



        public static Sprite LoadSpriteAsset(string path)
        {
            return TrafficTown2D.Core.RuntimeSpriteLoader.LoadSprite(path);
        }



        public static GameObject FindOrCreate(string name)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) go = new GameObject(name);
            return go;
        }

        private static void SafeDestroy(GameObject go)
        {
            if (go == null) return;
            go.name = "__Disposed_" + go.name;
            go.SetActive(false);
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else SafeDestroy(go);
        }



        public static T GetOrAdd<T>(GameObject go) where T : Component

        {

            T comp = go.GetComponent<T>();

            if (comp == null) comp = go.AddComponent<T>();

            return comp;

        }



        private static void SetField(object target, string fieldName, object value)

        {

            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);

            if (field != null)

            {

                field.SetValue(target, value);

            }

        }

        #endregion



        private static GameObject FindOrCreateChild(Transform parent, string name)

        {

            Transform t = parent.Find(name);

            if (t != null) return t.gameObject;

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);

            return obj;

        }

    }



    /// <summary>

    /// Simple trigger component for mission progression checkpoints.

    /// </summary>

    public class RoundaboutCheckpointTrigger : MonoBehaviour

    {

        public string checkpointId;

        public event Action<string> CheckpointReached;



        private void OnTriggerEnter2D(Collider2D other)

        {

            if (other.CompareTag("Player") || other.GetComponent<Level3PlayerCar>() != null)

            {

                if (CheckpointReached != null)
                {
                    CheckpointReached.Invoke(checkpointId);
                }
                else
                {
                    RoundaboutMissionController missionCtrl = UnityEngine.Object.FindAnyObjectByType<RoundaboutMissionController>();
                    if (missionCtrl != null)
                    {
                        missionCtrl.OnCheckpointReached(checkpointId);
                    }
                    else if (checkpointId == "FinishLine" && Level9RoundaboutManager.Instance != null)
                    {
                        Level9RoundaboutManager.Instance.TriggerLevelCompletion();
                    }
                }

            }

        }

    }

}

