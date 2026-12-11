using TrafficTown2D.UI;

using System;
using System.Collections.Generic;

using System.Reflection;

using UnityEngine;

using UnityEngine.SceneManagement;

using UnityEngine.EventSystems;

using UnityEngine.UI;

using UnityEngine.Rendering.Universal;

using TMPro;

using TrafficTown2D.Core;



namespace TrafficTown2D.Level6

{

    /// <summary>

    /// Runtime safety bootstrap for Level 6 (Extreme Road Conditions).

    /// Self-heals the entire Level 6 scene upon load if any components, roads, hazards,

    /// or UI elements are missing, ensuring 100% playable reliability in all environments.

    /// </summary>

    public class Level6Bootstrap : MonoBehaviour

    {

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]

        private static void OnSceneLoaded()

        {

            Scene activeScene = SceneManager.GetActiveScene();

            if (activeScene.name == "Level6")

            {

                EnsureLevel6Scene();

            }

        }



        private void Awake()

        {

            EnsureLevel6Scene();

        }



        public static void EnsureLevel6Scene()

        {

            // 1. Camera

            Camera cam = EnsureCamera();



            // Check if scene is already populated

            GameObject env = GameObject.Find("Environment");

            Level6PlayerCar existingCar = UnityEngine.Object.FindFirstObjectByType<Level6PlayerCar>();



            // 1. Clean up duplicate cars if any exist in the scene

            Level6PlayerCar[] allCars = UnityEngine.Object.FindObjectsByType<Level6PlayerCar>(FindObjectsSortMode.None);

            if (allCars.Length > 1)

            {

                Debug.LogWarning($"[Level6Bootstrap] Duplicate cars detected ({allCars.Length}). Removing duplicates...");

                for (int i = 1; i < allCars.Length; i++)

                {

                    UnityEngine.Object.DestroyImmediate(allCars[i].gameObject);

                }

                existingCar = allCars[0];

            }



            // 2. If Environment exists, rebuild cleanly when version marker or updated HUD elements are missing

            bool needsRebuild = env == null || env.transform.Find("Level6_Scene_v6_LHT") == null;
            GameObject existingCanvas = GameObject.Find("Level6_Canvas");
            if (!needsRebuild && (existingCanvas == null || existingCanvas.transform.Find("Speedo/WrongLane") == null || existingCanvas.transform.Find("Telemetry/Shadow") != null || existingCanvas.transform.Find("Speedo/Shadow") != null))
            {
                needsRebuild = true;
            }

            if (!needsRebuild)
            {
                if (existingCar != null)
                {
                    Level6CameraFollow cf = cam.GetComponent<Level6CameraFollow>();
                    if (cf == null) cf = cam.gameObject.AddComponent<Level6CameraFollow>();
                    cf.SetTarget(existingCar.transform);
                }
                return;
            }

            if (env != null)
            {
                UnityEngine.Object.DestroyImmediate(env);
                env = null;
            }
            if (existingCanvas != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCanvas);
            }
            GameObject existingCtrl = GameObject.Find("Controllers");
            if (existingCtrl != null)
            {
                UnityEngine.Object.DestroyImmediate(existingCtrl);
            }
            foreach (string camChild in new[] { "RainParticles", "FogAtmosphereOverlay", "CloudyFogRig" })
            {
                Transform child = cam.transform.Find(camChild);
                if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
            }



            Debug.Log("[Level6Bootstrap] Bootstrapping Level 6 runtime scene...");



            // 2. Global Light & Event System

            Light2D globalLight = EnsureGlobalLight();

            EnsureEventSystem();



            // 3. Environment Root

            if (env == null)

            {

                env = new GameObject("Environment");

                env.transform.position = Vector3.zero;

            }

            if (env.transform.Find("Level6_Scene_v6_LHT") == null)
            {
                GameObject marker = new GameObject("Level6_Scene_v6_LHT");
                marker.transform.SetParent(env.transform, false);
            }



            // 4. Construct Road Network

            BuildRoadNetwork(env.transform);



            // 5. Detection Zones

            BuildDetectionZones(env.transform);



            // 6. Hazards

            EnvironmentalHazardController hazardCtrl = BuildHazards(env.transform);



            // 7. Weather

            WeatherController weatherCtrl = BuildWeather(env.transform, globalLight, cam);

            // 7b. AI Traffic
            BuildAITraffic(env.transform);



            // 8. Destination

            Level6Destination destination = BuildDestination(env.transform);



            // 9. Player Car

            GameObject playerObj = BuildPlayerCar(env.transform);

            Level6PlayerCar playerCar = playerObj.GetComponent<Level6PlayerCar>();

            weatherCtrl.SetPlayerCar(playerCar);



            Level6CameraFollow camFollow = cam.GetComponent<Level6CameraFollow>();

            if (camFollow == null) camFollow = cam.gameObject.AddComponent<Level6CameraFollow>();

            camFollow.SetTarget(playerCar.transform);



            // 10. Controllers

            GameObject ctrlObj = GameObject.Find("Controllers");

            if (ctrlObj == null) ctrlObj = new GameObject("Controllers");

            ctrlObj.transform.position = Vector3.zero;



            Level6SafetyManager safetyMgr = ctrlObj.GetComponent<Level6SafetyManager>();

            if (safetyMgr == null) safetyMgr = ctrlObj.AddComponent<Level6SafetyManager>();



            Level6RoadNetwork roadNetwork = ctrlObj.GetComponent<Level6RoadNetwork>();

            if (roadNetwork == null) roadNetwork = ctrlObj.AddComponent<Level6RoadNetwork>();



            Level6GPSCompass gpsCompass = ctrlObj.GetComponent<Level6GPSCompass>();

            if (gpsCompass == null) gpsCompass = ctrlObj.AddComponent<Level6GPSCompass>();



            // 11. UI

            Level6UIController uiCtrl = BuildUI(playerCar, destination);

            gpsCompass.BindReferences(playerCar, destination, null, null);



            // 12. Mission Manager

            Level6MissionManager missionMgr = ctrlObj.GetComponent<Level6MissionManager>();

            if (missionMgr == null) missionMgr = ctrlObj.AddComponent<Level6MissionManager>();



            SetRef(missionMgr, "playerCar", playerCar);

            SetRef(missionMgr, "destinationGoal", destination);

            SetRef(missionMgr, "weatherController", weatherCtrl);

            SetRef(missionMgr, "hazardController", hazardCtrl);

            SetRef(missionMgr, "uiController", uiCtrl);



            Debug.Log("[Level6Bootstrap] Level 6 scene bootstrap complete!");

        }



        #region Camera & Lighting

        private static Camera EnsureCamera()

        {

            Camera cam = Camera.main;

            if (cam == null)

            {

                GameObject camObj = new GameObject("Main Camera");

                cam = camObj.AddComponent<Camera>();

                camObj.AddComponent<AudioListener>();

                camObj.tag = "MainCamera";

            }



            cam.orthographic = true;

            cam.orthographicSize = 9.5f;

            cam.clearFlags = CameraClearFlags.SolidColor;

            cam.backgroundColor = new Color(0.22f, 0.36f, 0.22f, 1f);



            UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();

            if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();

            camData.renderType = CameraRenderType.Base;

            camData.renderPostProcessing = false;



            return cam;

        }



        private static Light2D EnsureGlobalLight()

        {

            Light2D[] lights = UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            Light2D globalLight = null;

            foreach (var l in lights)

            {

                if (l.lightType == Light2D.LightType.Global)

                {

                    globalLight = l;

                    break;

                }

            }



            if (globalLight == null)

            {

                GameObject lightGO = new GameObject("Global Daylight");

                globalLight = lightGO.AddComponent<Light2D>();

                globalLight.lightType = Light2D.LightType.Global;

            }



            globalLight.color = new Color(0.85f, 0.90f, 0.95f, 1f);

            globalLight.intensity = 0.85f;

            return globalLight;

        }



        private static void EnsureEventSystem()

        {

            EventSystem es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();

            if (es == null)

            {

                GameObject esObj = new GameObject("EventSystem");

                es = esObj.AddComponent<EventSystem>();

            }



            if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null &&

                es.GetComponent<StandaloneInputModule>() == null)

            {

                es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            }

        }

        #endregion



        #region Road Network Generation

        private static void BuildRoadNetwork(Transform world)

        {

            Color roadCol = new Color(0.149f, 0.169f, 0.188f, 1f);

            Color curbCol = new Color(0.72f, 0.74f, 0.78f, 1f);

            Color yellowLineCol = new Color(1f, 0.88f, 0.18f, 0.95f);

            Color whiteLineCol = new Color(0.95f, 0.95f, 0.95f, 0.90f);

            Color grassCol = new Color(0.18f, 0.32f, 0.18f, 1f);

            Color shoulderCol = new Color(0.38f, 0.40f, 0.44f, 1f);



            // Ground Grass

            CreateSprite(world, "GroundGrass", Vector3.zero, new Vector3(180f, 130f, 1f), grassCol, -10);



            GameObject roads = new GameObject("RoadNetwork");

            roads.transform.SetParent(world, false);



            // Structure 1: South-West Avenue (Mission 1 & 5 Spawn) - runs from Y=-48.0 up to curved turn at Y=-22.2
            CreateRoadSegment(roads.transform, "Road_SW_Avenue", new Vector3(-45f, -35.1f, 0f), new Vector2(7.2f, 25.8f), 0f, roadCol, curbCol, yellowLineCol, whiteLineCol, false, true, true);
            CreateSprite(roads.transform, "Road_SW_EndCurb", new Vector3(-45f, -48.18f, 0f), new Vector3(7.9f, 0.35f, 1f), curbCol, 0);

            // Structure 2: Smooth 90-Degree Curved Corner from SW Avenue (-45, -22.2) to South Connector (-37.8, -15)
            BuildCurvedRoadCorridor(roads.transform, "Corner_SW_Curved", new Vector2(-37.8f, -22.2f), 7.2f, 7.2f, 180f, 90f, roadCol, shoulderCol, curbCol, whiteLineCol);

            // Structure 2b: South Connector from (-37.8, -15) to (-18.6, -15) (length 19.2, width 7.2)
            CreateRoadSegment(roads.transform, "Road_South_Connector", new Vector3(-28.2f, -15f, 0f), new Vector2(19.2f, 7.2f), 0f, roadCol, curbCol, yellowLineCol, whiteLineCol, true, true, true);

            // Structure 3: T-Junction Box at (-15, -15)
            CreateSprite(roads.transform, "TJunction_Shoulder", new Vector3(-15f, -15f, 0f), new Vector3(8.6f, 8.6f, 1f), shoulderCol, 0);
            CreateSprite(roads.transform, "TJunction_Box", new Vector3(-15f, -15f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 1);
            CreateSprite(roads.transform, "TJunction_BottomCurb", new Vector3(-15f, -18.78f, 0f), new Vector3(7.4f, 0.35f, 1f), curbCol, 0);

            // Structure 3b: T-Junction Leg N connecting north to roundabout: Y = -11.4 .. +12.6 (asphalt overlap into R=11.5 at Y=14.4)
            CreateRoadSegment(roads.transform, "Road_TJunction_Leg_N", new Vector3(-15f, 0.6f, 0f), new Vector2(7.2f, 24.0f), 0f, roadCol, curbCol, yellowLineCol, whiteLineCol, false, true, true);
            CreateSprite(roads.transform, "Road_TJunction_Leg_N_AsphaltCap", new Vector3(-15f, 13.5f, 0f), new Vector3(7.2f, 2.2f, 1f), roadCol, 1);

            // Structure 4: Curved Road (G1 horizontal-tangent S-curve) across southern valley
            BuildCurvedRoad(roads.transform, new Vector2(-11.4f, -15f), new Vector2(20f, -15f), 7.2f, roadCol, curbCol, whiteLineCol);

            // Continuous east bend connecting S-curve end (20, -15) cleanly into Road_Fork_Approach (25, -15)
            // Keep curbs/markings trimmed clear of the (25, -15) bend and East Depot entrance
            CreateSprite(roads.transform, "EastConn_Shoulder", new Vector3(24.3f, -15f, 0f), new Vector3(8.6f, 8.4f, 1f), shoulderCol, -1);
            CreateSprite(roads.transform, "EastConn_Asphalt", new Vector3(24.3f, -15f, 0f), new Vector3(8.6f, 7.2f, 1f), roadCol, 1);
            CreateSprite(roads.transform, "EastConn_Curb_Bottom", new Vector3(24.3f, -18.78f, 0f), new Vector3(8.6f, 0.35f, 1f), curbCol, 0);
            CreateSprite(roads.transform, "EastConn_Curb_Top", new Vector3(20.7f, -11.22f, 0f), new Vector3(1.4f, 0.35f, 1f), curbCol, 0);
            CreateSprite(roads.transform, "EastConn_YellowLine1", new Vector3(20.7f, -14.90f, 0f), new Vector3(1.4f, 0.10f, 1f), yellowLineCol, 2);
            CreateSprite(roads.transform, "EastConn_YellowLine2", new Vector3(20.7f, -15.10f, 0f), new Vector3(1.4f, 0.10f, 1f), yellowLineCol, 2);

            // 4. Approach to Fork & Decision Fork (extends from Y=-11.4 north to Fork at Y=-2, asphalt overlaps to -15)
            CreateRoadSegment(roads.transform, "Road_Fork_Approach", new Vector3(25f, -6.7f, 0f), new Vector2(7.2f, 9.4f), 0f, roadCol, curbCol, yellowLineCol, whiteLineCol, false, true, true);
            CreateSprite(roads.transform, "Road_Fork_Approach_BaseCap", new Vector3(25f, -13.2f, 0f), new Vector3(7.2f, 4.0f, 1f), roadCol, 1);

            // Structure 5: Decision Fork Junction at (25, -2) -> smooth diverging curves without boxy overlaps
            CreateSprite(roads.transform, "Fork_Junction_Shoulder", new Vector3(24.5f, 0.5f, 0f), new Vector3(10.0f, 7.5f, 1f), shoulderCol, -1);
            CreateSprite(roads.transform, "Fork_Junction_Pad", new Vector3(24.5f, 0.5f, 0f), new Vector3(8.2f, 6.2f, 1f), roadCol, 1);

            // Traffic Splitter Island positioned cleanly in the Y-fork triangle between Branch A and Branch B
            CreateSprite(roads.transform, "Fork_Splitter_Shoulder", new Vector3(26.4f, 6.2f, 0f), new Vector3(2.8f, 3.4f, 1f), shoulderCol, 0);
            CreateSprite(roads.transform, "Fork_Splitter_Curb", new Vector3(26.4f, 6.2f, 0f), new Vector3(2.4f, 3.0f, 1f), curbCol, 1);
            CreateSprite(roads.transform, "Fork_Splitter_Center", new Vector3(26.4f, 6.2f, 0f), new Vector3(1.8f, 2.3f, 1f), grassCol, 2);

            // Branch A: Direct Hazardous / Flooded Route from (25, 0) diagonally to (0, 25) (trimmed cleanly clear of pads)
            CreateRoadSegment(roads.transform, "Road_Fork_HazardBranch", new Vector3(12.5f, 12.5f, 0f), new Vector2(7.2f, 35.35f), 45f, roadCol, curbCol, yellowLineCol, whiteLineCol, false, false, false);
            Transform branchAT = roads.transform.Find("Road_Fork_HazardBranch");
            if (branchAT != null)
            {
                CreateSprite(branchAT, "Curb_Left_Clean", new Vector3(-3.78f, 0f, 0f), new Vector3(0.35f, 26f, 1f), curbCol, 0);
                CreateSprite(branchAT, "Curb_Right_Clean", new Vector3(3.78f, 0f, 0f), new Vector3(0.35f, 22f, 1f), curbCol, 0);
            }

            // Branch B Detour: G1 tangent-continuous cubic Bezier from (25, -2) [North] to (35, 10) [North]
            BuildCubicCurvedRoad(roads.transform, "Road_Detour_CurveIn", new Vector2(25f, -2f), new Vector2(25f, 4f), new Vector2(35f, 4f), new Vector2(35f, 10f), 7.2f, roadCol, shoulderCol, curbCol, whiteLineCol);

            CreateRoadSegment(roads.transform, "Road_Detour_East", new Vector3(35f, 13.9f, 0f), new Vector2(7.2f, 7.8f), 0f, roadCol, curbCol, yellowLineCol, whiteLineCol, false, true, true);

            // Smooth 90-Degree Curved Corner from Detour East (35, 17.8) to Detour North Arm (27.8, 25)
            BuildCurvedRoadCorridor(roads.transform, "Corner_NE_Curved", new Vector2(27.8f, 17.8f), 7.2f, 7.2f, 0f, 90f, roadCol, shoulderCol, curbCol, whiteLineCol);

            CreateRoadSegment(roads.transform, "Road_Detour_NorthArm", new Vector3(14.5f, 25f, 0f), new Vector2(26.6f, 7.2f), 0f, roadCol, curbCol, yellowLineCol, whiteLineCol, true, true, true);

            // Smooth circular Merge Junction at (0, 25) where Branch A and Branch B meet before Roundabout:
            CreateSprite(roads.transform, "Merge_Junction_Shoulder", new Vector3(0f, 25f, 0f), new Vector3(11.6f, 11.6f, 1f), shoulderCol, -1, true);
            CreateSprite(roads.transform, "Merge_Junction_Pad", new Vector3(0f, 25f, 0f), new Vector3(9.6f, 9.6f, 1f), roadCol, 1, true);

            // 5. Roundabout at (-15, 25)
            BuildRoundabout(roads.transform, new Vector2(-15f, 25f), 11.5f, 5.5f, roadCol, curbCol, grassCol, whiteLineCol);

            CreateSprite(roads.transform, "Road_Roundabout_EastArm_Shoulder", new Vector3(-2.0f, 25f, 0f), new Vector3(5.6f, 8.4f, 1f), shoulderCol, -1);
            CreateSprite(roads.transform, "Road_Roundabout_EastArm_Asphalt", new Vector3(-2.0f, 25f, 0f), new Vector3(5.6f, 7.2f, 1f), roadCol, 1);

            CreateRoadSegment(roads.transform, "Road_Roundabout_WestArm", new Vector3(-37.8f, 25f, 0f), new Vector2(20.4f, 7.2f), 0f, roadCol, curbCol, yellowLineCol, whiteLineCol, true, true, true);
            CreateSprite(roads.transform, "Road_Roundabout_WestArm_AsphaltCap", new Vector3(-26.5f, 25f, 0f), new Vector3(2.4f, 7.2f, 1f), roadCol, 1);
            CreateSprite(roads.transform, "WestArm_EndCurb", new Vector3(-48.18f, 25f, 0f), new Vector3(0.35f, 7.9f, 1f), curbCol, 0);

            // Structure 7a: Roundabout North Leg connecting north towards expressway cleanly from Y = 35.4 to Y = 37.8
            CreateSprite(roads.transform, "Road_Roundabout_NorthArm_Shoulder", new Vector3(-15f, 36.8f, 0f), new Vector3(8.4f, 2.4f, 1f), shoulderCol, -1);
            CreateSprite(roads.transform, "Road_Roundabout_NorthArm_Asphalt", new Vector3(-15f, 36.6f, 0f), new Vector3(7.2f, 2.6f, 1f), roadCol, 1);

            // Structure 7b: Smooth 90-Degree Curved Corner from North Arm (-15, 37.8) to Northern Expressway (-7.8, 45)
            BuildCurvedRoadCorridor(roads.transform, "Corner_NW_Curved", new Vector2(-7.8f, 37.8f), 7.2f, 7.2f, 180f, 90f, roadCol, shoulderCol, curbCol, whiteLineCol);

            // 6. Northern Expressway from X = -7.8 to X = 52.0 (length 59.8, width 7.2, center X = 22.1)
            CreateRoadSegment(roads.transform, "Road_Northern_Expressway", new Vector3(22.1f, 45f, 0f), new Vector2(59.8f, 7.2f), 0f, roadCol, curbCol, yellowLineCol, whiteLineCol, true, true, true);
            CreateSprite(roads.transform, "Expressway_EastEndCurb", new Vector3(52.18f, 45f, 0f), new Vector3(0.35f, 7.9f, 1f), curbCol, 0);

            BuildUTurnLoop(roads.transform, new Vector2(30f, 45f), 7.5f, roadCol, curbCol, whiteLineCol);

            // 7. Side Parking Bays for all 5 Mission Destinations (cleanly attached outside main road curbs)
            BuildSideParkingBay(roads.transform, "Bay_EastDepot", new Vector2(31.0f, -15.0f), new Vector2(4.8f, 8.0f), SideBayOpenDir.West, roadCol, shoulderCol, curbCol, ThemeColors.GoGreen, false);
            BuildSideParkingBay(roads.transform, "Bay_WestLogistics", new Vector2(-41.0f, 30.8f), new Vector2(9.0f, 4.4f), SideBayOpenDir.South, roadCol, shoulderCol, curbCol, ThemeColors.SunYellow, false);
            BuildSideParkingBay(roads.transform, "Bay_WeatherStation", new Vector2(0f, 50.8f), new Vector2(9.0f, 4.4f), SideBayOpenDir.South, roadCol, shoulderCol, curbCol, new Color(0.22f, 0.78f, 0.92f, 1f), false);
            BuildSideParkingBay(roads.transform, "Bay_ValleyShelter", new Vector2(-33.0f, -9.2f), new Vector2(9.0f, 4.4f), SideBayOpenDir.South, roadCol, shoulderCol, curbCol, ThemeColors.Purple, false);
            BuildSideParkingBay(roads.transform, "Bay_CommandCenter", new Vector2(46.0f, 39.2f), new Vector2(9.0f, 4.4f), SideBayOpenDir.North, roadCol, shoulderCol, curbCol, ThemeColors.StopRed, true);



            // Direction Signs & Road Arrows

            BuildRoadsideSignsAndArrows(world);



            // Boundaries

            BuildWorldBounds(world);

        }



        private static void CreateRoadSegment(Transform parent, string name, Vector3 pos, Vector2 size, float rotZ, Color roadCol, Color curbCol, Color yellowCol, Color whiteCol, bool isHorizontal = false, bool hasCurb1 = true, bool hasCurb2 = true)
        {
            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            seg.transform.position = pos;
            seg.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

            Color shoulderCol = new Color(0.38f, 0.40f, 0.44f, 1f);
            // Layer -1: Shoulder bed (underneath curbs on Layer 0 and asphalt on Layer 1 so joints never z-fight)
            CreateSprite(seg.transform, "ShoulderBed", Vector3.zero, new Vector3(size.x + (isHorizontal ? 0f : 1.2f), size.y + (isHorizontal ? 1.2f : 0f), 1f), shoulderCol, -1);
            // Layer 1: Seamless dark asphalt surface (#262B30)
            CreateSprite(seg.transform, "Asphalt", Vector3.zero, new Vector3(size.x, size.y, 1f), roadCol, 1);

            if (isHorizontal)
            {
                CreateSprite(seg.transform, "YellowLine1", new Vector3(0f, 0.10f, 0f), new Vector3(size.x, 0.10f, 1f), yellowCol, 2);
                CreateSprite(seg.transform, "YellowLine2", new Vector3(0f, -0.10f, 0f), new Vector3(size.x, 0.10f, 1f), yellowCol, 2);
                if (hasCurb1) CreateSprite(seg.transform, "Curb_Top", new Vector3(0f, (size.y * 0.5f) + 0.18f, 0f), new Vector3(size.x, 0.35f, 1f), curbCol, 0);
                if (hasCurb2) CreateSprite(seg.transform, "Curb_Bottom", new Vector3(0f, -(size.y * 0.5f) - 0.18f, 0f), new Vector3(size.x, 0.35f, 1f), curbCol, 0);
            }
            else
            {
                CreateSprite(seg.transform, "YellowLine1", new Vector3(0.10f, 0f, 0f), new Vector3(0.10f, size.y, 1f), yellowCol, 2);
                CreateSprite(seg.transform, "YellowLine2", new Vector3(-0.10f, 0f, 0f), new Vector3(0.10f, size.y, 1f), yellowCol, 2);
                if (hasCurb1) CreateSprite(seg.transform, "Curb_Left", new Vector3(-(size.x * 0.5f) - 0.18f, 0f, 0f), new Vector3(0.35f, size.y, 1f), curbCol, 0);
                if (hasCurb2) CreateSprite(seg.transform, "Curb_Right", new Vector3((size.x * 0.5f) + 0.18f, 0f, 0f), new Vector3(0.35f, size.y, 1f), curbCol, 0);
            }
        }



        private static GameObject CreateCurvedMesh(Transform parent, string name, Vector2 center, float rInner, float rOuter, float startAngleDeg, float endAngleDeg, int steps, Color col, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = GetSpriteLitMaterial();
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

        private static void BuildCurvedRoadCorridor(Transform parent, string name, Vector2 center, float radius, float width, float startAngleDeg, float endAngleDeg, Color roadCol, Color shoulderCol, Color curbCol, Color lineCol)
        {
            GameObject rd = new GameObject(name);
            rd.transform.SetParent(parent, false);
            rd.transform.localPosition = Vector3.zero;

            float halfW = width * 0.5f;
            float absAngle = Mathf.Abs(endAngleDeg - startAngleDeg);
            int steps = Mathf.Max(36, Mathf.CeilToInt(absAngle / 2f));

            CreateCurvedMesh(rd.transform, "Shoulder", center, radius - halfW - 1.2f, radius + halfW + 1.2f, startAngleDeg, endAngleDeg, steps, shoulderCol, -1);
            CreateCurvedMesh(rd.transform, "Asphalt", center, radius - halfW, radius + halfW, startAngleDeg, endAngleDeg, steps, roadCol, 1);
            CreateCurvedMesh(rd.transform, "CurbInner", center, radius - halfW - 0.35f, radius - halfW, startAngleDeg, endAngleDeg, steps, curbCol, 0);
            CreateCurvedMesh(rd.transform, "CurbOuter", center, radius + halfW, radius + halfW + 0.35f, startAngleDeg, endAngleDeg, steps, curbCol, 0);

            float totalArcLen = radius * (absAngle * Mathf.Deg2Rad);
            float dashStep = 3.2f;
            float dashLen = 1.6f;
            for (float s = 1.6f; s <= totalArcLen - 1.2f; s += dashStep)
            {
                float t = s / totalArcLen;
                float a = Mathf.Lerp(startAngleDeg, endAngleDeg, t);
                float rad = a * Mathf.Deg2Rad;
                Vector3 dashPos = new Vector3(center.x + Mathf.Cos(rad) * radius, center.y + Mathf.Sin(rad) * radius, 0f);
                float tangentAngle = a + ((endAngleDeg >= startAngleDeg) ? 90f : -90f);
                GameObject dash = CreateSprite(rd.transform, $"Dash_{s:F1}", dashPos, new Vector3(dashLen, 0.18f, 1f), lineCol, 2);
                dash.transform.rotation = Quaternion.Euler(0f, 0f, tangentAngle);
            }
        }

        private static GameObject CreatePolylineStrip(Transform parent, string name, Vector2[] pts, Vector2[] norms, float offsetInner, float offsetOuter, Color col, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = GetSpriteLitMaterial();
            if (mat != null) mr.material = mat;
            mr.sortingOrder = sortingOrder;

            int steps = pts.Length - 1;
            Mesh mesh = new Mesh();
            Vector3[] verts = new Vector3[pts.Length * 2];
            Vector3[] normals = new Vector3[verts.Length];
            Vector2[] uvs = new Vector2[verts.Length];
            Color[] cols = new Color[verts.Length];
            int[] tris = new int[steps * 6];

            for (int i = 0; i < pts.Length; i++)
            {
                float u = i / (float)steps;
                Vector2 pt = pts[i];
                Vector2 norm = norms[i];

                verts[i * 2] = new Vector3(pt.x + norm.x * offsetInner, pt.y + norm.y * offsetInner, 0f);
                verts[i * 2 + 1] = new Vector3(pt.x + norm.x * offsetOuter, pt.y + norm.y * offsetOuter, 0f);
                normals[i * 2] = Vector3.back;
                normals[i * 2 + 1] = Vector3.back;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                cols[i * 2] = col;
                cols[i * 2 + 1] = col;

                if (i < steps)
                {
                    int b = i * 2;
                    tris[i * 6 + 0] = b;
                    tris[i * 6 + 1] = b + 2;
                    tris[i * 6 + 2] = b + 1;
                    tris[i * 6 + 3] = b + 1;
                    tris[i * 6 + 4] = b + 2;
                    tris[i * 6 + 5] = b + 3;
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

        private static void PopulateSplineDashes(Transform parent, Vector2[] pts, Color lineCol)
        {
            float totalLen = 0f;
            float[] dists = new float[pts.Length];
            dists[0] = 0f;
            for (int i = 1; i < pts.Length; i++)
            {
                totalLen += (pts[i] - pts[i - 1]).magnitude;
                dists[i] = totalLen;
            }

            for (float s = 1.6f; s <= totalLen - 1.2f; s += 3.2f)
            {
                int idx = 0;
                for (int k = 0; k < dists.Length - 1; k++)
                {
                    if (s >= dists[k] && s <= dists[k + 1]) { idx = k; break; }
                }
                float segT = (s - dists[idx]) / Mathf.Max(0.001f, dists[idx + 1] - dists[idx]);
                Vector2 dPos = Vector2.Lerp(pts[idx], pts[idx + 1], segT);
                Vector2 dDir = (pts[idx + 1] - pts[idx]).normalized;
                float rotZ = Mathf.Atan2(dDir.y, dDir.x) * Mathf.Rad2Deg;

                GameObject dash = CreateSprite(parent, $"Dash_{s:F1}", new Vector3(dPos.x, dPos.y, 0f), new Vector3(1.6f, 0.18f, 1f), lineCol, 2);
                dash.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
            }
        }

        private static void BuildCubicCurvedRoad(Transform parent, string name, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float width, Color roadCol, Color shoulderCol, Color curbCol, Color lineCol)
        {
            GameObject curve = new GameObject(name);
            curve.transform.SetParent(parent, false);
            curve.transform.localPosition = Vector3.zero;

            int steps = 48;
            Vector2[] pts = new Vector2[steps + 1];
            Vector2[] norms = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                pts[i] = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
                Vector2 tan = (3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2)).normalized;
                norms[i] = new Vector2(-tan.y, tan.x);
            }

            float halfW = width * 0.5f;
            CreatePolylineStrip(curve.transform, "Shoulder", pts, norms, -halfW - 1.2f, halfW + 1.2f, shoulderCol, -1);
            CreatePolylineStrip(curve.transform, "Asphalt", pts, norms, -halfW, halfW, roadCol, 1);
            CreatePolylineStrip(curve.transform, "CurbInner", pts, norms, halfW, halfW + 0.35f, curbCol, 0);
            CreatePolylineStrip(curve.transform, "CurbOuter", pts, norms, -halfW - 0.35f, -halfW, curbCol, 0);
            PopulateSplineDashes(curve.transform, pts, lineCol);
        }

        private static void BuildCurvedRoad(Transform parent, Vector2 start, Vector2 end, float width, Color roadCol, Color curbCol, Color lineCol)
        {
            GameObject curve = new GameObject("Curved_Road_Spline");
            curve.transform.SetParent(parent, false);
            curve.transform.localPosition = Vector3.zero;

            float halfW = width * 0.5f;
            int steps = 72;
            Color shoulderCol = new Color(0.38f, 0.40f, 0.44f, 1f);
            float dx = end.x - start.x;

            Vector2[] pts = new Vector2[steps + 1];
            Vector2[] norms = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float x = Mathf.Lerp(start.x, end.x, t);
                float y = start.y - 8f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * t));
                pts[i] = new Vector2(x, y);
                float dydt = -8f * Mathf.PI * Mathf.Sin(2f * Mathf.PI * t);
                Vector2 tan = new Vector2(dx, dydt).normalized;
                norms[i] = new Vector2(-tan.y, tan.x);
            }

            CreatePolylineStrip(curve.transform, "ShoulderBed", pts, norms, -halfW - 1.2f, halfW + 1.2f, shoulderCol, -1);
            CreatePolylineStrip(curve.transform, "Asphalt", pts, norms, -halfW, halfW, roadCol, 1);
            CreatePolylineStrip(curve.transform, "Curb_Top", pts, norms, halfW, halfW + 0.35f, curbCol, 0);
            CreatePolylineStrip(curve.transform, "Curb_Bottom", pts, norms, -halfW - 0.35f, -halfW, curbCol, 0);
            PopulateSplineDashes(curve.transform, pts, lineCol);
        }

        private static void BuildRoundabout(Transform parent, Vector2 center, float outerRadius, float innerRadius, Color roadCol, Color curbCol, Color grassCol, Color lineCol)
        {
            GameObject rb = new GameObject("Roundabout_Geometry");
            rb.transform.SetParent(parent, false);
            rb.transform.position = new Vector3(center.x, center.y, 0f);

            Color shoulderCol = new Color(0.38f, 0.40f, 0.44f, 1f);
            // Smooth high-resolution procedural meshes (no pixel stair-stepping on 32x32 circles)
            CreateCurvedMesh(rb.transform, "Outer_Shoulder_Ring", Vector2.zero, outerRadius, outerRadius + 1.2f, 0f, 360f, 96, shoulderCol, -1);
            CreateCurvedMesh(rb.transform, "Outer_Curb_Ring", Vector2.zero, outerRadius, outerRadius + 0.35f, 0f, 360f, 96, curbCol, 0);
            CreateCurvedMesh(rb.transform, "Outer_Road_Circle", Vector2.zero, innerRadius - 0.1f, outerRadius, 0f, 360f, 96, roadCol, 1);

            // Layer 2: Dashed lane markings
            float midRadius = (outerRadius + innerRadius) * 0.5f;
            for (int i = 0; i < 16; i++)
            {
                float ang = i * (360f / 16f) * Mathf.Deg2Rad;
                Vector3 dashPos = new Vector3(Mathf.Cos(ang) * midRadius, Mathf.Sin(ang) * midRadius, 0f);
                GameObject dash = CreateSprite(rb.transform, $"Dash_{i}", dashPos, new Vector3(1.3f, 0.18f, 1f), lineCol, 2);
                dash.transform.rotation = Quaternion.Euler(0f, 0f, (i * (360f / 16f)) + 90f);
            }

            // Layer 2: Directional arrows indicating Indian LHT clockwise flow
            CreateRoundaboutDirectionArrows(rb.transform, midRadius, lineCol);

            // Layer 2: Inner curb & grass island
            CreateCurvedMesh(rb.transform, "Inner_Curb_Ring", Vector2.zero, innerRadius, innerRadius + 0.35f, 0f, 360f, 72, curbCol, 2);
            CreateCurvedMesh(rb.transform, "Inner_Grass_Island", Vector2.zero, 0f, innerRadius, 0f, 360f, 72, grassCol, 2);
            // Layer 3: Island monument
            CreateSprite(rb.transform, "Island_Monument", Vector3.zero, new Vector3(3.0f, 3.0f, 1f), new Color(0.68f, 0.72f, 0.78f, 1f), 3, true);

            // Add smooth G1-tangent concave corner fillets to the 4 connection arms
            CreateRoundaboutFillets(parent, center, outerRadius, 7.2f, roadCol, shoulderCol, curbCol);

            CircleCollider2D islandCol = rb.AddComponent<CircleCollider2D>();
            islandCol.radius = 2.5f;
            islandCol.isTrigger = false;
        }

        private static void BuildUTurnLoop(Transform parent, Vector2 rootPos, float radius, Color roadCol, Color curbCol, Color lineCol)
        {
            GameObject ut = new GameObject("UTurn_Loop_Geometry");
            ut.transform.SetParent(parent, false);
            ut.transform.position = Vector3.zero;

            Vector2 loopCenter = new Vector2(rootPos.x, 41.4f);
            Color shoulderCol = new Color(0.38f, 0.40f, 0.44f, 1f);
            int steps = 48;

            CreateCurvedMesh(ut.transform, "Shoulder", loopCenter, radius - 3.6f - 1.2f, radius + 3.6f + 1.2f, 0f, -180f, steps, shoulderCol, -1);
            CreateCurvedMesh(ut.transform, "Asphalt", loopCenter, radius - 3.6f, radius + 3.6f, 0f, -180f, steps, roadCol, 1);
            CreateCurvedMesh(ut.transform, "InnerCurb", loopCenter, radius - 3.6f - 0.35f, radius - 3.6f, 0f, -180f, steps, curbCol, 0);
            CreateCurvedMesh(ut.transform, "OuterCurb", loopCenter, radius + 3.6f, radius + 3.6f + 0.35f, 0f, -180f, steps, curbCol, 0);

            float totalArcLen = radius * Mathf.PI;
            for (float s = 1.6f; s <= totalArcLen - 1.2f; s += 3.2f)
            {
                float t = s / totalArcLen;
                float ang = Mathf.Lerp(0f, -180f, t);
                float rad = ang * Mathf.Deg2Rad;
                Vector3 dashPos = new Vector3(loopCenter.x + Mathf.Cos(rad) * radius, loopCenter.y + Mathf.Sin(rad) * radius, 0f);
                GameObject dash = CreateSprite(ut.transform, $"Dash_{s:F1}", dashPos, new Vector3(1.6f, 0.18f, 1f), lineCol, 2);
                dash.transform.rotation = Quaternion.Euler(0f, 0f, ang - 90f);
            }
        }

        private enum SideBayOpenDir { North, South, East, West }

        private static void BuildSideParkingBay(Transform parent, string name, Vector2 center, Vector2 size, SideBayOpenDir openDir, Color roadCol, Color shoulderCol, Color curbCol, Color accentCol, bool isEmergencyBay)
        {
            GameObject bay = new GameObject(name);
            bay.transform.SetParent(parent, false);
            bay.transform.position = Vector3.zero;

            // Extend asphalt slightly toward the adjacent road curb so Layer 1 seamlessly covers main-road curb (Layer 0) at bay entrance
            Vector2 overlapOffset = Vector2.zero;
            Vector2 extraSize = Vector2.zero;
            switch (openDir)
            {
                case SideBayOpenDir.South: overlapOffset = new Vector2(0f, -0.35f); extraSize = new Vector2(0f, 0.7f); break;
                case SideBayOpenDir.North: overlapOffset = new Vector2(0f, 0.35f); extraSize = new Vector2(0f, 0.7f); break;
                case SideBayOpenDir.West: overlapOffset = new Vector2(-0.35f, 0f); extraSize = new Vector2(0.7f, 0f); break;
                case SideBayOpenDir.East: overlapOffset = new Vector2(0.35f, 0f); extraSize = new Vector2(0.7f, 0f); break;
            }

            CreateSprite(bay.transform, "Shoulder", new Vector3(center.x, center.y, 0f), new Vector3(size.x + 1.2f, size.y + 1.2f, 1f), shoulderCol, 0);
            CreateSprite(bay.transform, "Asphalt", new Vector3(center.x + overlapOffset.x, center.y + overlapOffset.y, 0f), new Vector3(size.x + extraSize.x, size.y + extraSize.y, 1f), roadCol, 1);

            float hw = size.x * 0.5f;
            float hh = size.y * 0.5f;

            if (openDir != SideBayOpenDir.North)
                CreateSprite(bay.transform, "Curb_N", new Vector3(center.x, center.y + hh + 0.18f, 0f), new Vector3(size.x + 0.7f, 0.35f, 1f), curbCol, 0);
            if (openDir != SideBayOpenDir.South)
                CreateSprite(bay.transform, "Curb_S", new Vector3(center.x, center.y - hh - 0.18f, 0f), new Vector3(size.x + 0.7f, 0.35f, 1f), curbCol, 0);
            if (openDir != SideBayOpenDir.West)
                CreateSprite(bay.transform, "Curb_W", new Vector3(center.x - hw - 0.18f, center.y, 0f), new Vector3(0.35f, size.y + 0.7f, 1f), curbCol, 0);
            if (openDir != SideBayOpenDir.East)
                CreateSprite(bay.transform, "Curb_E", new Vector3(center.x + hw + 0.18f, center.y, 0f), new Vector3(0.35f, size.y + 0.7f, 1f), curbCol, 0);

            // Clean inner bay tint + outline stripes on Layer 2
            CreateSprite(bay.transform, "BayFloorTint", new Vector3(center.x, center.y, 0f), new Vector3(size.x - 0.6f, size.y - 0.6f, 1f), new Color(accentCol.r, accentCol.g, accentCol.b, 0.14f), 2);
            if (openDir != SideBayOpenDir.North)
                CreateSprite(bay.transform, "Stripe_N", new Vector3(center.x, center.y + hh - 0.25f, 0f), new Vector3(size.x - 0.5f, 0.14f, 1f), accentCol, 2);
            if (openDir != SideBayOpenDir.South)
                CreateSprite(bay.transform, "Stripe_S", new Vector3(center.x, center.y - hh + 0.25f, 0f), new Vector3(size.x - 0.5f, 0.14f, 1f), accentCol, 2);
            if (openDir != SideBayOpenDir.West)
                CreateSprite(bay.transform, "Stripe_W", new Vector3(center.x - hw + 0.25f, center.y, 0f), new Vector3(0.14f, size.y - 0.5f, 1f), accentCol, 2);
            if (openDir != SideBayOpenDir.East)
                CreateSprite(bay.transform, "Stripe_E", new Vector3(center.x + hw - 0.25f, center.y, 0f), new Vector3(0.14f, size.y - 0.5f, 1f), accentCol, 2);

            if (isEmergencyBay)
            {
                CreateSprite(bay.transform, "Cross_H", new Vector3(center.x, center.y, 0f), new Vector3(2.4f, 0.7f, 1f), ThemeColors.StopRed, 2);
                CreateSprite(bay.transform, "Cross_V", new Vector3(center.x, center.y, 0f), new Vector3(0.7f, 2.4f, 1f), ThemeColors.StopRed, 2);
            }
        }

        private static void BuildRoadsideSignsAndArrows(Transform world)

        {

            GameObject signsContainer = new GameObject("RoadsideSigns");

            signsContainer.transform.SetParent(world, false);



            // Roadside signs safely positioned on grass verges (>1.5m clear of road curbs)
            CreateSignboard(signsContainer.transform, "Sign_SpeedLimit_40", new Vector3(-38.0f, -38f, 0f), "SPEED LIMIT");
            CreateSignboard(signsContainer.transform, "Sign_RainRoad", new Vector3(-38.0f, -34f, 0f), "RAIN ROAD");
            CreateSignboard(signsContainer.transform, "Sign_SharpCurve_90", new Vector3(-38.0f, -22f, 0f), "SHARP CURVE");

            CreateAsphaltArrow(signsContainer.transform, "Arrow_SW_Ahead", new Vector3(-45f, -36f, 0f), 0f);
            CreateAsphaltArrow(signsContainer.transform, "Arrow_SW_TurnRight", new Vector3(-45f, -22f, 0f), 0f, true);

            CreateAsphaltArrow(signsContainer.transform, "Arrow_Connector_E1", new Vector3(-34f, -15f, 0f), -90f);
            CreateAsphaltArrow(signsContainer.transform, "Arrow_Connector_E2", new Vector3(-24f, -15f, 0f), -90f);

            CreateSignboard(signsContainer.transform, "Sign_Fork_Caution", new Vector3(31.5f, -6f, 0f), "RAIN ROAD");
            CreateSignboard(signsContainer.transform, "Sign_BranchA_Flood", new Vector3(13.0f, 5.0f, 0f), "RAIN ROAD");
            CreateSignboard(signsContainer.transform, "Sign_BranchB_Detour", new Vector3(40.5f, 15f, 0f), "SPEED LIMIT");

            CreateAsphaltArrow(signsContainer.transform, "Arrow_Approach_ForkL", new Vector3(23.5f, -5.5f, 0f), 25f);
            CreateAsphaltArrow(signsContainer.transform, "Arrow_Approach_ForkR", new Vector3(26.5f, -5.5f, 0f), -25f);

            CreateSignboard(signsContainer.transform, "Sign_Expressway_SpeedLimit", new Vector3(-8f, 51.2f, 0f), "SPEED LIMIT");
            CreateSignboard(signsContainer.transform, "Sign_Blockage_NoEntry", new Vector3(34.5f, 51.5f, 0f), "NO ENTRY");
            CreateSignboard(signsContainer.transform, "Sign_Blockage_Stop", new Vector3(37.0f, 51.5f, 0f), "STOP");



            CreateAsphaltArrow(signsContainer.transform, "Arrow_UTurn_Entrance", new Vector3(37.5f, 42.6f, 0f), 180f);

            CreateAsphaltArrow(signsContainer.transform, "Arrow_UTurn_Exit", new Vector3(22.5f, 42.6f, 0f), 0f);

        }



        private static void CreateSignboard(Transform parent, string name, Vector3 pos, string signResourceName)

        {

            GameObject signObj = new GameObject(name);

            signObj.transform.SetParent(parent, false);

            signObj.transform.position = pos;



            CreateSprite(signObj.transform, "Post", new Vector3(0f, -0.45f, 0f), new Vector3(0.12f, 0.85f, 1f), new Color(0.35f, 0.38f, 0.42f, 1f), 12);

            CreateSprite(signObj.transform, "Base", new Vector3(0f, -0.88f, 0f), new Vector3(0.5f, 0.16f, 1f), new Color(0.28f, 0.30f, 0.32f, 1f), 12);



            Sprite signSprite = Resources.Load<Sprite>($"Signs/{signResourceName}");

            GameObject face = new GameObject("Face");

            face.transform.SetParent(signObj.transform, false);

            face.transform.localPosition = new Vector3(0f, 0.2f, 0f);

            face.transform.localScale = new Vector3(0.68f, 0.68f, 1f);

            SpriteRenderer sr = face.AddComponent<SpriteRenderer>();

            sr.sortingOrder = 14;

            if (signSprite != null)

            {

                sr.sprite = signSprite;

                sr.color = Color.white;

            }

            else

            {

                sr.sprite = GetOrCreateSquare();

                sr.color = new Color(0.95f, 0.85f, 0.15f, 1f);

            }

        }



        private static void CreateAsphaltArrow(Transform parent, string name, Vector3 pos, float rotationZ, bool isTurnRight = false)

        {

            GameObject arrowObj = new GameObject(name);

            arrowObj.transform.SetParent(parent, false);

            arrowObj.transform.position = pos;

            arrowObj.transform.rotation = Quaternion.Euler(0f, 0f, rotationZ);



            Color arrowCol = new Color(0.92f, 0.94f, 0.96f, 0.88f);



            if (!isTurnRight)

            {

                CreateSprite(arrowObj.transform, "Shaft", new Vector3(0f, -0.35f, 0f), new Vector3(0.28f, 1.3f, 1f), arrowCol, 3);

                GameObject leftBarb = CreateSprite(arrowObj.transform, "LeftBarb", new Vector3(-0.24f, 0.28f, 0f), new Vector3(0.24f, 0.75f, 1f), arrowCol, 3);

                leftBarb.transform.localRotation = Quaternion.Euler(0f, 0f, 36f);

                GameObject rightBarb = CreateSprite(arrowObj.transform, "RightBarb", new Vector3(0.24f, 0.28f, 0f), new Vector3(0.24f, 0.75f, 1f), arrowCol, 3);

                rightBarb.transform.localRotation = Quaternion.Euler(0f, 0f, -36f);

                CreateSprite(arrowObj.transform, "Tip", new Vector3(0f, 0.58f, 0f), new Vector3(0.32f, 0.35f, 1f), arrowCol, 3);

            }

            else

            {

                CreateSprite(arrowObj.transform, "ShaftV", new Vector3(-0.35f, -0.3f, 0f), new Vector3(0.28f, 1.1f, 1f), arrowCol, 3);

                CreateSprite(arrowObj.transform, "ShaftCorner", new Vector3(-0.1f, 0.25f, 0f), new Vector3(0.6f, 0.28f, 1f), arrowCol, 3);

                CreateSprite(arrowObj.transform, "ShaftH", new Vector3(0.35f, 0.25f, 0f), new Vector3(0.8f, 0.28f, 1f), arrowCol, 3);

                GameObject topBarb = CreateSprite(arrowObj.transform, "TopBarb", new Vector3(0.62f, 0.45f, 0f), new Vector3(0.24f, 0.65f, 1f), arrowCol, 3);

                topBarb.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

                GameObject bottomBarb = CreateSprite(arrowObj.transform, "BottomBarb", new Vector3(0.62f, 0.05f, 0f), new Vector3(0.24f, 0.65f, 1f), arrowCol, 3);

                bottomBarb.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);

                CreateSprite(arrowObj.transform, "Tip", new Vector3(0.85f, 0.25f, 0f), new Vector3(0.32f, 0.35f, 1f), arrowCol, 3);

            }

        }



        private static void BuildWorldBounds(Transform world)

        {

            GameObject bounds = new GameObject("WorldBounds");

            bounds.transform.SetParent(world, false);



            CreateWall(bounds.transform, "Wall_N", new Vector3(0f, 60f, 0f), new Vector2(170f, 4f));

            CreateWall(bounds.transform, "Wall_S", new Vector3(0f, -60f, 0f), new Vector2(170f, 4f));

            CreateWall(bounds.transform, "Wall_E", new Vector3(80f, 0f, 0f), new Vector2(4f, 130f));

            CreateWall(bounds.transform, "Wall_W", new Vector3(-80f, 0f, 0f), new Vector2(4f, 130f));



            // Roadside Containment Colliders along curbs

            CreateWall(bounds.transform, "CurbCol_SW_Left", new Vector3(-49.1f, -31.8f, 0f), new Vector2(0.8f, 34f));
            CreateWall(bounds.transform, "CurbCol_SW_Right", new Vector3(-40.9f, -35.1f, 0f), new Vector2(0.8f, 25.8f));
            CreateWall(bounds.transform, "CurbCol_SW_Bottom", new Vector3(-45f, -48.5f, 0f), new Vector2(8.8f, 0.8f));

            CreateWall(bounds.transform, "CurbCol_SW_Corner_Top", new Vector3(-41.5f, -11.0f, 0f), new Vector2(8.0f, 0.8f));

            CreateWall(bounds.transform, "CurbCol_Connector_Bottom", new Vector3(-30f, -19.1f, 0f), new Vector2(24f, 0.8f));

            // Top connector curb split cleanly around Valley Shelter side bay (-37.5 .. -28.5)
            CreateWall(bounds.transform, "CurbCol_Connector_TopEast", new Vector3(-23.55f, -11.0f, 0f), new Vector2(9.9f, 0.8f));
            CreateWall(bounds.transform, "BayCol_ValleyShelter_W", new Vector3(-37.9f, -9.0f, 0f), new Vector2(0.8f, 4.8f));
            CreateWall(bounds.transform, "BayCol_ValleyShelter_E", new Vector3(-28.1f, -9.0f, 0f), new Vector2(0.8f, 4.8f));
            CreateWall(bounds.transform, "BayCol_ValleyShelter_N", new Vector3(-33.0f, -6.6f, 0f), new Vector2(9.8f, 0.8f));

            CreateWall(bounds.transform, "CurbCol_TJunction_Bottom", new Vector3(-15f, -19.1f, 0f), new Vector2(8.5f, 0.8f));

            CreateWall(bounds.transform, "CurbCol_TJunction_LegN_Left", new Vector3(-19.1f, 1.05f, 0f), new Vector2(0.8f, 25f));

            CreateWall(bounds.transform, "CurbCol_TJunction_LegN_Right", new Vector3(-10.9f, 1.05f, 0f), new Vector2(0.8f, 25f));



            // Fork Approach, East Depot Side Bay (-19 .. -11 open West), & Detour Outer Colliders

            CreateWall(bounds.transform, "CurbCol_ForkApproach_Left", new Vector3(20.9f, -6.0f, 0f), new Vector2(0.8f, 9.6f));
            CreateWall(bounds.transform, "CurbCol_EastConn_Bottom", new Vector3(24.5f, -19.1f, 0f), new Vector2(9.0f, 0.8f));
            CreateWall(bounds.transform, "CurbCol_ForkApproach_Right", new Vector3(29.1f, -6.0f, 0f), new Vector2(0.8f, 9.6f));
            CreateWall(bounds.transform, "BayCol_EastDepot_N", new Vector3(31.2f, -10.6f, 0f), new Vector2(5.2f, 0.8f));
            CreateWall(bounds.transform, "BayCol_EastDepot_S", new Vector3(31.2f, -19.4f, 0f), new Vector2(5.2f, 0.8f));
            CreateWall(bounds.transform, "BayCol_EastDepot_E", new Vector3(33.8f, -15.0f, 0f), new Vector2(0.8f, 8.8f));

            CreateWall(bounds.transform, "CurbCol_Detour_East", new Vector3(39.1f, 15f, 0f), new Vector2(0.8f, 22f));

            CreateWall(bounds.transform, "CurbCol_Detour_North", new Vector3(19f, 29.1f, 0f), new Vector2(40f, 0.8f));

            // Roundabout West Arm + West Logistics Side Bay (-45.5 .. -36.5 open South)
            CreateWall(bounds.transform, "CurbCol_WestArm_South", new Vector3(-37.25f, 20.9f, 0f), new Vector2(22.3f, 0.8f));
            CreateWall(bounds.transform, "CurbCol_WestArm_End", new Vector3(-48.5f, 25f, 0f), new Vector2(0.8f, 8.8f));
            CreateWall(bounds.transform, "CurbCol_WestArm_NorthW", new Vector3(-46.8f, 29.1f, 0f), new Vector2(2.6f, 0.8f));
            CreateWall(bounds.transform, "CurbCol_WestArm_NorthE", new Vector3(-31.5f, 29.1f, 0f), new Vector2(10.0f, 0.8f));
            CreateWall(bounds.transform, "BayCol_WestLogistics_W", new Vector3(-45.9f, 31.0f, 0f), new Vector2(0.8f, 4.8f));
            CreateWall(bounds.transform, "BayCol_WestLogistics_E", new Vector3(-36.1f, 31.0f, 0f), new Vector2(0.8f, 4.8f));
            CreateWall(bounds.transform, "BayCol_WestLogistics_N", new Vector3(-41.0f, 33.4f, 0f), new Vector2(9.8f, 0.8f));

            // Northern Expressway North curb split around Weather Station Bay (-4.5 .. 4.5 open South)
            CreateWall(bounds.transform, "CurbCol_Expressway_NorthW", new Vector3(-11.8f, 49.1f, 0f), new Vector2(14.6f, 0.8f));
            CreateWall(bounds.transform, "CurbCol_Expressway_NorthE", new Vector3(28.5f, 49.1f, 0f), new Vector2(48.0f, 0.8f));
            CreateWall(bounds.transform, "CurbCol_Expressway_EastEnd", new Vector3(52.5f, 45.0f, 0f), new Vector2(0.8f, 8.8f));
            CreateWall(bounds.transform, "BayCol_WeatherStation_W", new Vector3(-4.9f, 51.0f, 0f), new Vector2(0.8f, 4.8f));
            CreateWall(bounds.transform, "BayCol_WeatherStation_E", new Vector3(4.9f, 51.0f, 0f), new Vector2(0.8f, 4.8f));
            CreateWall(bounds.transform, "BayCol_WeatherStation_N", new Vector3(0.0f, 53.4f, 0f), new Vector2(9.8f, 0.8f));

            // Northern Expressway South curb split around U-Turn Loop (22.5 .. 37.5) & Command Center Bay (41.5 .. 50.5)
            CreateWall(bounds.transform, "CurbCol_Expressway_SouthWest", new Vector3(5.55f, 40.9f, 0f), new Vector2(33.9f, 0.8f));
            CreateWall(bounds.transform, "CurbCol_Expressway_SouthMid", new Vector3(39.5f, 40.9f, 0f), new Vector2(4.0f, 0.8f));
            CreateWall(bounds.transform, "CurbCol_Expressway_SouthEastEnd", new Vector3(51.5f, 40.9f, 0f), new Vector2(2.0f, 0.8f));

            CreateWall(bounds.transform, "CurbCol_NorthArm_Corner_Left", new Vector3(-19.1f, 42.8f, 0f), new Vector2(0.8f, 12.6f));

            // U-Turn Loop outer perimeter & Command Center side bay outer walls
            CreateWall(bounds.transform, "CurbCol_UTurn_OuterApex", new Vector3(30f, 29.8f, 0f), new Vector2(22f, 0.8f));
            CreateWall(bounds.transform, "CurbCol_UTurn_OuterLeft", new Vector3(18.5f, 35.5f, 0f), new Vector2(0.8f, 11.4f));
            CreateWall(bounds.transform, "CurbCol_UTurn_OuterRight", new Vector3(41.1f, 35.5f, 0f), new Vector2(0.8f, 11.4f));
            CreateWall(bounds.transform, "BayCol_CommandCenter_W", new Vector3(41.1f, 39.0f, 0f), new Vector2(0.8f, 4.8f));
            CreateWall(bounds.transform, "BayCol_CommandCenter_E", new Vector3(50.9f, 39.0f, 0f), new Vector2(0.8f, 4.8f));
            CreateWall(bounds.transform, "BayCol_CommandCenter_S", new Vector3(46.0f, 36.6f, 0f), new Vector2(9.8f, 0.8f));

        }



        private static void CreateWall(Transform parent, string name, Vector3 pos, Vector2 size)

        {

            GameObject w = new GameObject(name);

            w.transform.SetParent(parent, false);

            w.transform.position = pos;

            BoxCollider2D col = w.AddComponent<BoxCollider2D>();

            col.size = size;

        }

        #endregion



        #region Detection Zones

        private static void BuildDetectionZones(Transform world)

        {

            GameObject zones = new GameObject("DetectionZones");

            zones.transform.SetParent(world, false);



            // U-Turn zone

            GameObject utObj = new GameObject("UTurn_DetectionZone");

            utObj.transform.SetParent(zones.transform, false);

            utObj.transform.position = new Vector3(30f, 37.5f, 0f);

            CircleCollider2D utCol = utObj.AddComponent<CircleCollider2D>();

            utCol.radius = 8.5f;

            utCol.isTrigger = true;

            utObj.AddComponent<UTurnDetectionZone>();



            // Roundabout zone

            GameObject rbObj = new GameObject("Roundabout_DetectionZone");

            rbObj.transform.SetParent(zones.transform, false);

            rbObj.transform.position = new Vector3(-15f, 25f, 0f);

            CircleCollider2D rbCol = rbObj.AddComponent<CircleCollider2D>();

            rbCol.radius = 12.5f;

            rbCol.isTrigger = true;

            RoundaboutDetectionZone rbZone = rbObj.AddComponent<RoundaboutDetectionZone>();

            SetRef(rbZone, "roundaboutCenter", new Vector2(-15f, 25f));



            // Fork zone

            GameObject forkObj = new GameObject("Fork_DetectionZone");

            forkObj.transform.SetParent(zones.transform, false);

            forkObj.transform.position = new Vector3(25f, -3f, 0f);

            BoxCollider2D forkCol = forkObj.AddComponent<BoxCollider2D>();

            forkCol.size = new Vector2(9f, 6f);

            forkCol.isTrigger = true;

            JunctionDetectionZone forkZone = forkObj.AddComponent<JunctionDetectionZone>();

            SetRef(forkZone, "junctionName", "Decision Fork");

            SetRef(forkZone, "approachAdvice", "FORK AHEAD: Left route flooded. Detour via Right elevated route!");



            // T-Junction zone

            GameObject tjObj = new GameObject("TJunction_DetectionZone");

            tjObj.transform.SetParent(zones.transform, false);

            tjObj.transform.position = new Vector3(-15f, -9f, 0f);

            BoxCollider2D tjCol = tjObj.AddComponent<BoxCollider2D>();

            tjCol.size = new Vector2(8f, 6f);

            tjCol.isTrigger = true;

            JunctionDetectionZone tjZone = tjObj.AddComponent<JunctionDetectionZone>();

            SetRef(tjZone, "junctionName", "South-Central T-Junction");

            SetRef(tjZone, "approachAdvice", "[T-JUNCTION] T-Junction ahead: Yield to cross traffic & slow down in rain!");

        }

        #endregion



        #region Hazards

        private static EnvironmentalHazardController BuildHazards(Transform world)

        {

            GameObject hazardObj = new GameObject("Hazards");

            hazardObj.transform.SetParent(world, false);

            EnvironmentalHazardController ctrl = hazardObj.AddComponent<EnvironmentalHazardController>();



            // Flood

            GameObject flood = new GameObject("FloodZone_BranchA");

            flood.transform.SetParent(hazardObj.transform, false);

            flood.transform.position = new Vector3(12.5f, 12.5f, 0f);

            flood.transform.rotation = Quaternion.Euler(0f, 0f, 45f);

            BoxCollider2D fCol = flood.AddComponent<BoxCollider2D>();

            fCol.size = new Vector2(7.2f, 14f);

            fCol.isTrigger = true;



            // Organic smooth flooded road water surface

            GameObject waterVis = new GameObject("WaterVisual");

            waterVis.transform.SetParent(flood.transform, false);

            Color waterBaseCol = new Color(0.12f, 0.42f, 0.68f, 0.72f);

            Color waterDeepCol = new Color(0.08f, 0.30f, 0.52f, 0.88f);

            Color waterCrestCol = new Color(0.65f, 0.88f, 1.0f, 0.40f);



            CreateSprite(waterVis.transform, "WaterSheet_Base", Vector3.zero, new Vector3(7.2f, 14.5f, 1f), waterBaseCol, 4);

            CreateSprite(waterVis.transform, "WaterSheet_Deep", Vector3.zero, new Vector3(5.6f, 11.5f, 1f), waterDeepCol, 5);

            CreateSprite(waterVis.transform, "Ripple_1", new Vector3(0f, 3.5f, 0f), new Vector3(4.8f, 0.45f, 1f), waterCrestCol, 6);

            CreateSprite(waterVis.transform, "Ripple_2", new Vector3(0f, 0f, 0f), new Vector3(5.2f, 0.50f, 1f), waterCrestCol, 6);

            CreateSprite(waterVis.transform, "Ripple_3", new Vector3(0f, -3.5f, 0f), new Vector3(4.5f, 0.45f, 1f), waterCrestCol, 6);

            FloodHazardZone fZone = flood.AddComponent<FloodHazardZone>();



            // Mud 1: strictly inside Eastbound (left-hand) lane of the cosine dip at (4.3, -21.2)
            GameObject mud1 = new GameObject("MudZone_1");
            mud1.transform.SetParent(hazardObj.transform, false);
            mud1.transform.position = new Vector3(4.3f, -21.2f, 0f);
            BoxCollider2D mCol1 = mud1.AddComponent<BoxCollider2D>();
            mCol1.size = new Vector2(4.6f, 2.4f);
            mCol1.isTrigger = true;
            GameObject mudVis1 = new GameObject("MudVisual");
            mudVis1.transform.SetParent(mud1.transform, false);
            BuildOrganicMudPuddle(mudVis1.transform, new Vector2(4.6f, 2.4f), true);
            MudHazardZone mZone1 = mud1.AddComponent<MudHazardZone>();

            // Mud 2: strictly inside Northbound (left-hand) lane of Detour East at (33.2, 13.8)
            GameObject mud2 = new GameObject("MudZone_2");
            mud2.transform.SetParent(hazardObj.transform, false);
            mud2.transform.position = new Vector3(33.2f, 13.8f, 0f);
            BoxCollider2D mCol2 = mud2.AddComponent<BoxCollider2D>();
            mCol2.size = new Vector2(2.4f, 4.4f);
            mCol2.isTrigger = true;
            GameObject mudVis2 = new GameObject("MudVisual");
            mudVis2.transform.SetParent(mud2.transform, false);
            BuildOrganicMudPuddle(mudVis2.transform, new Vector2(2.4f, 4.4f), false);
            MudHazardZone mZone2 = mud2.AddComponent<MudHazardZone>();

            // Fallen Tree Blockage: fully spanning across 7.2m expressway at (40.0, 45.0)
            GameObject tree = new GameObject("FallenTree_NorthernBlockage");
            tree.transform.SetParent(hazardObj.transform, false);
            tree.transform.position = new Vector3(40.0f, 45.0f, 0f);
            BoxCollider2D tCol = tree.AddComponent<BoxCollider2D>();
            tCol.size = new Vector2(4.0f, 7.8f);
            tCol.isTrigger = false;
            CreateSprite(tree.transform, "Trunk", Vector3.zero, new Vector3(3.5f, 7.8f, 1f), new Color(0.35f, 0.22f, 0.12f, 1f), 5);
            CreateSprite(tree.transform, "Leaves", new Vector3(0.5f, 0.5f, 0f), new Vector3(5.0f, 7.0f, 1f), new Color(0.18f, 0.38f, 0.18f, 0.9f), 6, true);
            FallenTreeBlockage tBlock = tree.AddComponent<FallenTreeBlockage>();

            // Barricade
            GameObject barrier = new GameObject("Barricade_NorthernExpressway");
            barrier.transform.SetParent(hazardObj.transform, false);
            barrier.transform.position = new Vector3(38.0f, 45.0f, 0f);
            BoxCollider2D bCol = barrier.AddComponent<BoxCollider2D>();
            bCol.size = new Vector2(1.5f, 7.2f);
            bCol.isTrigger = false;
            CreateSprite(barrier.transform, "BarWood", Vector3.zero, new Vector3(1.2f, 7.2f, 1f), new Color(0.85f, 0.45f, 0.1f, 1f), 5);
            RoadClosureBarrier bBarrier = barrier.AddComponent<RoadClosureBarrier>();

            // Debris: safely inside Eastbound (left-hand) expressway lane at (10.0, 46.8) & WestArm EB lane at (-32.0, 26.8)
            GameObject debris = new GameObject("Debris_Highway");
            debris.transform.SetParent(hazardObj.transform, false);
            debris.transform.position = new Vector3(10.0f, 46.8f, 0f);
            CircleCollider2D debCol = debris.AddComponent<CircleCollider2D>();
            debCol.radius = 1.0f;

            debCol.isTrigger = true;

            CreateSprite(debris.transform, "DebrisVisual", Vector3.zero, new Vector3(1.8f, 1.0f, 1f), new Color(0.32f, 0.30f, 0.28f, 0.92f), 5);

            DebrisHazard debHazard = debris.AddComponent<DebrisHazard>();

            GameObject debris2 = new GameObject("Debris_WestArm");
            debris2.transform.SetParent(hazardObj.transform, false);
            debris2.transform.position = new Vector3(-32.0f, 26.8f, 0f);
            CircleCollider2D debCol2 = debris2.AddComponent<CircleCollider2D>();
            debCol2.radius = 1.0f;
            debCol2.isTrigger = true;
            CreateSprite(debris2.transform, "DebrisVisual", Vector3.zero, new Vector3(1.8f, 1.0f, 1f), new Color(0.34f, 0.31f, 0.28f, 0.92f), 5);
            DebrisHazard debHazard2 = debris2.AddComponent<DebrisHazard>();



            ctrl.BindHazards(

                new FloodHazardZone[] { fZone },

                new MudHazardZone[] { mZone1, mZone2 },

                new FallenTreeBlockage[] { tBlock },

                new RoadClosureBarrier[] { bBarrier },

                new DebrisHazard[] { debHazard, debHazard2 }

            );



            return ctrl;

        }



        private static void BuildOrganicMudPuddle(Transform parent, Vector2 size, bool isHorizontal)

        {

            Color mudDark = new Color(0.24f, 0.15f, 0.08f, 0.88f);

            Color mudMedium = new Color(0.35f, 0.23f, 0.13f, 0.78f);

            Color mudLight = new Color(0.44f, 0.30f, 0.18f, 0.60f);



            int count = Mathf.Clamp(isHorizontal ? Mathf.RoundToInt(size.x / 1.5f) : Mathf.RoundToInt(size.y / 1.5f), 2, 4);

            for (int i = 0; i < count; i++)

            {

                float t = (i / (float)Mathf.Max(1, count - 1)) - 0.5f;

                float primaryPos = t * (isHorizontal ? (size.x - 1.4f) : (size.y - 1.4f));

                float jitter = Mathf.Sin(i * 1.7f) * 0.28f;

                Vector3 pos = isHorizontal ? new Vector3(primaryPos, jitter, 0f) : new Vector3(jitter, primaryPos, 0f);

                float radius = 1.35f + Mathf.Sin(i * 1.3f) * 0.25f;



                CreateSprite(parent, $"MudDisc_{i}", pos, new Vector3(radius, radius, 1f), mudMedium, 4, true);

                CreateSprite(parent, $"MudCore_{i}", pos + new Vector3(0.08f, -0.06f, 0f), new Vector3(radius * 0.6f, radius * 0.6f, 1f), mudDark, 5, true);



                Vector3 spPos1 = pos + new Vector3(Mathf.Cos(i) * 0.45f, Mathf.Sin(i) * 0.45f, 0f);

                CreateSprite(parent, $"MudSplatA_{i}", spPos1, new Vector3(0.35f, 0.35f, 1f), mudLight, 4, true);

                Vector3 spPos2 = pos + new Vector3(Mathf.Sin(i * 2) * 0.4f, -Mathf.Cos(i * 2) * 0.4f, 0f);

                CreateSprite(parent, $"MudSplatB_{i}", spPos2, new Vector3(0.28f, 0.28f, 1f), mudDark, 5, true);

            }

        }

        #endregion



        #region Weather & Destination

        private static WeatherController BuildWeather(Transform world, Light2D light, Camera cam)

        {

            GameObject weather = new GameObject("WeatherSystem");

            weather.transform.SetParent(world, false);

            WeatherController wc = weather.AddComponent<WeatherController>();

            wc.BindGlobalLight(light);



            Shader rainShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");

            Material rainMat = new Material(rainShader);

            rainMat.color = new Color(0.72f, 0.82f, 0.94f, 0.75f);



            GameObject rainObj = new GameObject("RainParticles");

            rainObj.transform.SetParent(cam.transform, false);

            rainObj.transform.localPosition = new Vector3(0f, 0f, 5f);

            ParticleSystem ps = rainObj.AddComponent<ParticleSystem>();

            var main = ps.main;

            main.loop = true;

            main.playOnAwake = false;

            main.startLifetime = 1.2f;

            main.startSpeed = 18f;

            main.startSize = 0.35f;

            main.simulationSpace = ParticleSystemSimulationSpace.World;

            main.maxParticles = 350;

            main.startColor = new ParticleSystem.MinMaxGradient(

                new Color(0.65f, 0.76f, 0.88f, 0.60f),

                new Color(0.78f, 0.86f, 0.95f, 0.80f)

            );



            var emission = ps.emission;

            emission.rateOverTime = 140f;

            emission.enabled = true;



            var shape = ps.shape;

            shape.shapeType = ParticleSystemShapeType.Box;

            shape.scale = new Vector3(25f, 2f, 1f);

            shape.position = new Vector3(0f, 12f, 0f);



            var vel = ps.velocityOverLifetime;

            vel.enabled = true;

            vel.x = new ParticleSystem.MinMaxCurve(-3f);

            vel.y = new ParticleSystem.MinMaxCurve(-18f);



            var psRenderer = rainObj.GetComponent<ParticleSystemRenderer>();

            if (psRenderer != null)

            {

                psRenderer.sharedMaterial = rainMat;

                psRenderer.renderMode = ParticleSystemRenderMode.Stretch;

                psRenderer.velocityScale = 0.05f;

                psRenderer.lengthScale = 1.8f;

                psRenderer.sortingOrder = 15;

            }



            wc.BindRainParticles(ps);



            // Layered Cloudy Fog Rig (soft radial perimeter haze around car + drifting cloud wisps)
            GameObject cloudyRig = new GameObject("CloudyFogRig");
            cloudyRig.transform.SetParent(cam.transform, false);
            cloudyRig.transform.localPosition = new Vector3(0f, 0f, 2f);

            GameObject vignetteObj = new GameObject("RadialFogVignette");
            vignetteObj.transform.SetParent(cloudyRig.transform, false);
            vignetteObj.transform.localPosition = Vector3.zero;
            vignetteObj.transform.localScale = new Vector3(44f, 28f, 1f);
            SpriteRenderer vignetteSr = vignetteObj.AddComponent<SpriteRenderer>();
            vignetteSr.sprite = GenerateRadialFogVignetteSprite();
            vignetteSr.color = new Color(0.76f, 0.82f, 0.88f, 0f);
            vignetteSr.sortingOrder = 13;

            Sprite cloudSprite = GenerateSoftCloudSprite();
            SpriteRenderer[] cloudRenderers = new SpriteRenderer[10];
            Vector2[] cloudOffsets = new Vector2[]
            {
                new Vector2(-13f, 6.5f), new Vector2(-4f, 7.5f), new Vector2(6f, 7f), new Vector2(14f, 5.5f),
                new Vector2(-15f, -1f), new Vector2(15f, -1.5f),
                new Vector2(-11f, -6.5f), new Vector2(-2f, -7.5f), new Vector2(7f, -7f), new Vector2(13f, -5.5f)
            };
            for (int i = 0; i < cloudRenderers.Length; i++)
            {
                GameObject cObj = new GameObject($"FogCloud_{i}");
                cObj.transform.SetParent(cloudyRig.transform, false);
                cObj.transform.localPosition = new Vector3(cloudOffsets[i].x, cloudOffsets[i].y, 0f);
                float sx = 12f + (i % 3) * 2.8f;
                float sy = 6.5f + ((i + 1) % 3) * 1.4f;
                cObj.transform.localScale = new Vector3(sx, sy, 1f);
                SpriteRenderer csr = cObj.AddComponent<SpriteRenderer>();
                csr.sprite = cloudSprite;
                csr.color = new Color(0.84f, 0.88f, 0.93f, 0f);
                csr.sortingOrder = 14;
                cloudRenderers[i] = csr;
            }

            wc.BindCloudyFogRig(vignetteSr, cloudRenderers);
            return wc;
        }

        private static Sprite GenerateRadialFogVignetteSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    // Clear inner circle around player car, thick fog ring mid-distance, soft feather at corners
                    float inner = Mathf.SmoothStep(0.18f, 0.65f, dist);
                    float alpha = Mathf.Clamp01(inner * 0.92f);
                    pixels[y * size + x] = new Color32(235, 242, 248, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite GenerateSoftCloudSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];

            Vector2[] puffs = new Vector2[]
            {
                new Vector2(0f, 0f),
                new Vector2(-0.28f, -0.04f),
                new Vector2(0.28f, 0.04f),
                new Vector2(-0.12f, 0.18f),
                new Vector2(0.14f, -0.16f)
            };
            float[] radii = new float[] { 0.42f, 0.34f, 0.34f, 0.28f, 0.28f };

            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float dEdge = Mathf.Clamp01(1f - Mathf.SmoothStep(0.68f, 0.98f, Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny))));
                    float density = 0f;
                    for (int p = 0; p < puffs.Length; p++)
                    {
                        Vector2 delta = new Vector2(nx, ny) - puffs[p];
                        float n = delta.magnitude / radii[p];
                        if (n < 1f)
                        {
                            density = Mathf.Max(density, Mathf.Pow(1f - n * n, 1.8f));
                        }
                    }
                    float alpha = Mathf.Clamp01(density * dEdge * 0.85f);
                    pixels[y * size + x] = new Color32(236, 242, 248, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static void BuildAITraffic(Transform world)
        {
            GameObject trafficRoot = new GameObject("AITraffic");
            trafficRoot.transform.SetParent(world, false);

            // 1. Oncoming Westbound Route (Indian LHT: Fork SB East X=26.8 -> Valley WB Y-1.8 -> SouthConn WB Y=-16.8 -> SW Curve inner r=5.4 -> SW Ave SB X=-43.2)
            List<Vector2> oncomingRoute = new List<Vector2>();
            oncomingRoute.Add(new Vector2(26.8f, -2.0f));
            oncomingRoute.Add(new Vector2(26.8f, -13.2f));
            AddValleyCosineOffsetWaypoints(oncomingRoute, -11.4f, 20f, -15f, -1.8f, 16, true);
            oncomingRoute.Add(new Vector2(-15.0f, -16.8f));
            oncomingRoute.Add(new Vector2(-37.8f, -16.8f));
            AddArcWaypoints(oncomingRoute, new Vector2(-37.8f, -22.2f), 5.4f, 90f, 180f, 8);
            oncomingRoute.Add(new Vector2(-43.2f, -25.0f));
            oncomingRoute.Add(new Vector2(-43.2f, -45.0f));

            SpawnAITrafficCar(trafficRoot.transform, "Traffic_Oncoming_1", "Level6/CarRedTopDown", oncomingRoute.ToArray(), 4.6f, 0, true);
            SpawnAITrafficCar(trafficRoot.transform, "Traffic_Oncoming_2", "Level6/TaxiTopDown", oncomingRoute.ToArray(), 4.4f, oncomingRoute.Count / 2, true);

            // 2. Slow Same-Lane Route (Indian LHT: SW Ave NB X=-46.8 -> SW Curve outer r=9.0 -> SouthConn EB Y=-13.2 -> Valley EB Y+1.8 -> Fork Approach NB X=23.2)
            List<Vector2> slowSameRoute = new List<Vector2>();
            slowSameRoute.Add(new Vector2(-46.8f, -25.0f));
            slowSameRoute.Add(new Vector2(-46.8f, -22.2f));
            AddArcWaypoints(slowSameRoute, new Vector2(-37.8f, -22.2f), 9.0f, 180f, 90f, 8);
            slowSameRoute.Add(new Vector2(-32.0f, -13.2f));
            slowSameRoute.Add(new Vector2(-15.0f, -13.2f));
            AddValleyCosineOffsetWaypoints(slowSameRoute, -11.4f, 20f, -15f, 1.8f, 16, false);
            slowSameRoute.Add(new Vector2(23.2f, -13.2f));
            slowSameRoute.Add(new Vector2(23.2f, -2.0f));

            SpawnAITrafficCar(trafficRoot.transform, "Traffic_Slow_Bus", "Level6/BusTopDown", slowSameRoute.ToArray(), 3.0f, 4, true);

            // 3. Roundabout Circulating Traffic (2 continuous clockwise vehicles for Indian LHT at 180 deg offset)
            List<Vector2> rbRoute = new List<Vector2>();
            AddArcWaypoints(rbRoute, new Vector2(-15f, 25f), 8.5f, 0f, -345f, 24);
            SpawnAITrafficCar(trafficRoot.transform, "Traffic_Roundabout_1", "Level6/AmbulanceTopDown", rbRoute.ToArray(), 4.2f, 0, false);
            SpawnAITrafficCar(trafficRoot.transform, "Traffic_Roundabout_2", "Level6/CarRedTopDown", rbRoute.ToArray(), 4.2f, 12, false);

            // 4. Expressway Oncoming Westbound (Indian LHT: Westbound uses South lane Y=43.2, stops West of FallenTree at X=36)
            Vector2[] expresswayOncoming = new Vector2[]
            {
                new Vector2(36.0f, 43.2f),
                new Vector2(20.0f, 43.2f),
                new Vector2(4.0f, 43.2f),
                new Vector2(-7.8f, 43.2f)
            };
            SpawnAITrafficCar(trafficRoot.transform, "Traffic_Expressway_WB", "Level6/TaxiTopDown", expresswayOncoming, 4.5f, 1, true);
        }

        private static void AddValleyCosineOffsetWaypoints(List<Vector2> list, float x0, float x1, float y0, float normalOffset, int samples, bool reverse)
        {
            float dx = x1 - x0;
            for (int s = 0; s <= samples; s++)
            {
                float t = reverse ? 1f - (s / (float)samples) : (s / (float)samples);
                float x = Mathf.Lerp(x0, x1, t);
                float y = y0 - 8f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * t));
                float dydt = -8f * Mathf.PI * Mathf.Sin(2f * Mathf.PI * t);
                Vector2 tan = new Vector2(dx, dydt).normalized;
                Vector2 norm = new Vector2(-tan.y, tan.x);
                list.Add(new Vector2(x, y) + norm * normalOffset);
            }
        }

        private static void AddArcWaypoints(List<Vector2> list, Vector2 center, float radius, float startDeg, float endDeg, int samples)
        {
            for (int i = 0; i <= samples; i++)
            {
                float t = i / (float)samples;
                float rad = Mathf.Lerp(startDeg, endDeg, t) * Mathf.Deg2Rad;
                list.Add(center + new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius));
            }
        }

        private static void SpawnAITrafficCar(Transform parent, string name, string spriteResPath, Vector2[] waypoints, float speed, int startIndex, bool teleportOnLoop)
        {
            if (waypoints == null || waypoints.Length < 2) return;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            int clamped = Mathf.Clamp(startIndex, 0, waypoints.Length - 1);
            go.transform.position = new Vector3(waypoints[clamped].x, waypoints[clamped].y, 0f);
            go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(spriteResPath) ?? GetOrCreateCarSprite();
            sr.sortingOrder = 10;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.55f, 3.1f);
            col.isTrigger = false;

            // Headlights & brake lights
            CreateSprite(go.transform, "Headlight_L", new Vector3(-0.6f, 2.3f, 0f), new Vector3(0.32f, 0.18f, 1f), new Color(1f, 0.96f, 0.72f, 0.95f), 11);
            CreateSprite(go.transform, "Headlight_R", new Vector3(0.6f, 2.3f, 0f), new Vector3(0.32f, 0.18f, 1f), new Color(1f, 0.96f, 0.72f, 0.95f), 11);
            GameObject brkL = CreateSprite(go.transform, "Brake_L", new Vector3(-0.6f, -2.3f, 0f), new Vector3(0.32f, 0.18f, 1f), new Color(0.95f, 0.15f, 0.15f, 0.95f), 11);
            GameObject brkR = CreateSprite(go.transform, "Brake_R", new Vector3(0.6f, -2.3f, 0f), new Vector3(0.32f, 0.18f, 1f), new Color(0.95f, 0.15f, 0.15f, 0.95f), 11);
            brkL.SetActive(false);
            brkR.SetActive(false);

            SpriteRenderer[] brakeRenderers = new SpriteRenderer[]
            {
                brkL.GetComponent<SpriteRenderer>(),
                brkR.GetComponent<SpriteRenderer>()
            };
            Level6TrafficVehicle tv = go.AddComponent<Level6TrafficVehicle>();
            tv.Configure(name, waypoints, speed, true, teleportOnLoop, clamped, brakeRenderers);
        }



        private static Level6Destination BuildDestination(Transform world)

        {

            GameObject dest = new GameObject("DestinationGoal");

            dest.transform.SetParent(world, false);

            dest.transform.position = new Vector3(25f, -15f, 0f);



            CircleCollider2D col = dest.AddComponent<CircleCollider2D>();

            col.radius = 3.5f;

            col.isTrigger = true;



            GameObject halo = CreateSprite(dest.transform, "Halo", Vector3.zero, new Vector3(2.4f, 2.4f, 1f), new Color(0.2f, 0.8f, 1f, 0.45f), 3, true);

            CreateSprite(dest.transform, "Pin", Vector3.zero, new Vector3(1.2f, 1.2f, 1f), new Color(1f, 0.90f, 0.2f, 0.9f), 3, true);



            Level6Destination ld = dest.AddComponent<Level6Destination>();

            ld.BindVisual(halo.transform);

            return ld;

        }

        #endregion



        #region Player Car

        private static GameObject BuildPlayerCar(Transform world)

        {

            Level6PlayerCar existing = UnityEngine.Object.FindFirstObjectByType<Level6PlayerCar>();

            if (existing != null) return existing.gameObject;



            GameObject car = new GameObject("PlayerCar");

            car.transform.SetParent(world, false);

            car.transform.position = new Vector3(-45f, -35f, 0f);

            car.tag = "Player";



            SpriteRenderer sr = car.AddComponent<SpriteRenderer>();

            sr.sprite = LoadSprite("Vehicles/CarBlueTopDown") ?? GetOrCreateCarSprite();

            sr.sortingOrder = 10;

            car.transform.localScale = new Vector3(0.65f, 0.65f, 1f);



            Rigidbody2D rb = car.AddComponent<Rigidbody2D>();

            rb.gravityScale = 0f;

            rb.freezeRotation = true;

            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;



            BoxCollider2D col = car.AddComponent<BoxCollider2D>();

            col.size = new Vector2(1.6f, 3.2f);



            Level6PlayerCar pc = car.AddComponent<Level6PlayerCar>();



            // Headlights

            CreateHeadlight(car.transform, "HL_L", new Vector3(-0.45f, 1.4f, 0f));

            CreateHeadlight(car.transform, "HL_R", new Vector3(0.45f, 1.4f, 0f));



            SpriteRenderer bl1 = CreateBrakeLight(car.transform, "BL_L", new Vector3(-0.65f, -1.6f, 0f));

            SpriteRenderer bl2 = CreateBrakeLight(car.transform, "BL_R", new Vector3(0.65f, -1.6f, 0f));

            SetObjectArray(pc, "brakeLights", new[] { bl1, bl2 });



            car.AddComponent<TrafficTown2D.Player.CarIndicatorController>();



            return car;

        }



        private static void CreateHeadlight(Transform parent, string name, Vector3 pos)

        {

            GameObject hl = new GameObject(name);

            hl.transform.SetParent(parent, false);

            hl.transform.localPosition = pos;

            hl.transform.localScale = new Vector3(1.2f, 2.5f, 1f);

            SpriteRenderer sr = hl.AddComponent<SpriteRenderer>();

            sr.sprite = LoadSprite("Environment/HeadlightBeamCone") ?? GetOrCreateSquare();

            sr.color = new Color(1f, 1f, 0.85f, 0.09f);

            sr.sortingOrder = 11;

        }



        private static SpriteRenderer CreateBrakeLight(Transform parent, string name, Vector3 pos)

        {

            GameObject bl = new GameObject(name);

            bl.transform.SetParent(parent, false);

            bl.transform.localPosition = pos;

            bl.transform.localScale = new Vector3(0.35f, 0.35f, 1f);

            SpriteRenderer sr = bl.AddComponent<SpriteRenderer>();

            Material mat = GetSpriteLitMaterial();

            if (mat != null) sr.material = mat;

            sr.sprite = GetOrCreateCircle();

            sr.color = new Color(0.6f, 0.1f, 0.1f, 0.6f);

            sr.sortingOrder = 12;

            return sr;

        }

        #endregion



        #region UI

        private static Level6UIController BuildUI(Level6PlayerCar car, Level6Destination dest)

        {

            GameObject canvasObj = new GameObject("Level6_Canvas");

            Canvas canvas = canvasObj.AddComponent<Canvas>();

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;



            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            scaler.referenceResolution = new Vector2(1280, 720);

            scaler.matchWidthOrHeight = 0.5f;



            canvasObj.AddComponent<GraphicRaycaster>();



            Sprite cardSpr = StickerAssetFactory.GetCard();

            Sprite pillSpr = StickerAssetFactory.GetPill();

            Sprite trackSpr = StickerAssetFactory.GetProgressTrack();

            Sprite fillSpr = StickerAssetFactory.GetProgressFill();



            // 1. Compact Mission Card (Top-Left, max-width 292px <= 300px)
            GameObject mCard = CreateUIPanel(canvasObj.transform, "MissionCard", new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(292f, 128f), ThemeColors.LightCardCream, cardSpr, true, -4f);
            StickerAssetFactory.ApplyCardOutline(mCard, ThemeColors.SkyBlue);

            GameObject mBadgePill = CreateUIPanel(mCard.transform, "BadgePill", new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(114f, 20f), ThemeColors.LightLavender, pillSpr);
            StickerAssetFactory.ApplyPillOutline(mBadgePill, ThemeColors.LightLavenderBorder);
            TMP_Text mBadge = CreateUIText(mBadgePill.transform, "Badge", "MISSION 1 / 5", 10.5f, TextAlignmentOptions.Center, new Vector2(108f, 18f), Vector2.zero, new Vector2(0.5f, 0.5f));
            mBadge.color = ThemeColors.LightTextViolet;
            mBadge.fontStyle = FontStyles.Bold;

            TMP_Text mTimer = CreateUIText(mCard.transform, "Timer", "TIME: 01:30", 11.5f, TextAlignmentOptions.Right, new Vector2(110f, 20f), new Vector2(-12f, -10f), new Vector2(1f, 1f));
            mTimer.fontStyle = FontStyles.Bold;
            mTimer.color = ThemeColors.LightTextMuted;

            TMP_Text mTitle = CreateUIText(mCard.transform, "Title", "RAIN SLICK ROADS", 14.5f, TextAlignmentOptions.Left, new Vector2(268f, 20f), new Vector2(12f, -34f), new Vector2(0f, 1f));
            mTitle.fontStyle = FontStyles.Bold;
            mTitle.color = ThemeColors.LightTextInk;

            TMP_Text mObj = CreateUIText(mCard.transform, "Objective", "Control speed through the 90-degree turn and curved road.", 11.5f, TextAlignmentOptions.TopLeft, new Vector2(268f, 38f), new Vector2(12f, -56f), new Vector2(0f, 1f));
            mObj.color = ThemeColors.LightTextInk;

            TMP_Text mGps = CreateUIText(mCard.transform, "GPSGuidance", "GPS: [^] EAST DEPOT (85m)", 11f, TextAlignmentOptions.Left, new Vector2(268f, 18f), new Vector2(12f, -100f), new Vector2(0f, 1f));
            mGps.fontStyle = FontStyles.Bold;
            mGps.color = ThemeColors.LightTextViolet;

            // 2. Compact Telemetry Status (Top-Center: Deep Slate Navy #16213E)
            GameObject tel = CreateUIPanel(canvasObj.transform, "Telemetry", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(300f, 48f), ThemeColors.LightCardCream, cardSpr, true, -4f);
            StickerAssetFactory.ApplyCardOutline(tel, ThemeColors.SkyBlue);

            GameObject wPill = CreateUIPanel(tel.transform, "WPill", new Vector2(0f, 1f), new Vector2(10f, -6f), new Vector2(124f, 20f), ThemeColors.LightSkyMist, pillSpr);
            StickerAssetFactory.ApplyPillOutline(wPill, ThemeColors.SkyBlue);
            TMP_Text wStatus = CreateUIText(wPill.transform, "WStatus", "HEAVY RAIN", 10.5f, TextAlignmentOptions.Center, new Vector2(118f, 18f), Vector2.zero, new Vector2(0.5f, 0.5f));
            wStatus.fontStyle = FontStyles.Bold;
            wStatus.color = ThemeColors.LightTextInk;

            TMP_Text wWind = CreateUIText(tel.transform, "Wind", "WIND: 14 km/h E", 10f, TextAlignmentOptions.Left, new Vector2(132f, 16f), new Vector2(12f, -28f), new Vector2(0f, 1f));
            wWind.color = ThemeColors.LightTextMuted;
            wWind.fontStyle = FontStyles.Bold;

            TMP_Text gVal = CreateUIText(tel.transform, "GripVal", "Grip: 45%", 10.5f, TextAlignmentOptions.Right, new Vector2(138f, 16f), new Vector2(-12f, -7f), new Vector2(1f, 1f));
            gVal.color = ThemeColors.LightTextInk;
            gVal.fontStyle = FontStyles.Bold;

            GameObject gBarBg = CreateUIPanel(tel.transform, "GripBg", new Vector2(1f, 1f), new Vector2(-12f, -27f), new Vector2(140f, 10f), ThemeColors.LightSkyMist, trackSpr);
            GameObject gFillObj = CreateUIPanel(gBarBg.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, ThemeColors.Amber, fillSpr);
            SetFull(gFillObj.GetComponent<RectTransform>());
            Image gFill = gFillObj.GetComponent<Image>();
            gFill.type = Image.Type.Filled;
            gFill.fillMethod = Image.FillMethod.Horizontal;
            gFill.fillAmount = 0.45f;

            TMP_Text hNotice = CreateUIText(tel.transform, "HNotice", "", 9.5f, TextAlignmentOptions.Center, new Vector2(10f, 10f), new Vector2(0f, -40f), new Vector2(0.5f, 1f));
            hNotice.gameObject.SetActive(false);

            // Hazard Lights indicator badge (Bottom-Center cleanly above KeyCapHintsRow at y = 54)
            GameObject hazardBadge = CreateUIPanel(canvasObj.transform, "HazardLightsBadge", new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(168f, 28f), ThemeColors.Amber, pillSpr, false);
            StickerAssetFactory.ApplyPillOutline(hazardBadge, ThemeColors.Amber);
            TMP_Text hazardBadgeTxt = CreateUIText(hazardBadge.transform, "Label", "HAZARDS ON [H]", 11.5f, TextAlignmentOptions.Center, new Vector2(158f, 22f), Vector2.zero, new Vector2(0.5f, 0.5f));
            hazardBadgeTxt.fontStyle = FontStyles.Bold;
            hazardBadgeTxt.color = ThemeColors.LightTextInk;
            hazardBadge.SetActive(false);

            // 3. Slim Safety & Score Strip (Top-Right beside Pause button)
            GameObject sCard = CreateUIPanel(canvasObj.transform, "ScoreFocusCard", new Vector2(1f, 1f), new Vector2(-72f, -16f), new Vector2(268f, 48f), ThemeColors.LightCardCream, cardSpr, true, -4f);
            StickerAssetFactory.ApplyCardOutline(sCard, ThemeColors.SkyBlue);

            TMP_Text sVal = CreateUIText(sCard.transform, "ScoreVal", "Score: 0", 13.5f, TextAlignmentOptions.Left, new Vector2(82f, 36f), new Vector2(10f, -6f), new Vector2(0f, 1f));
            sVal.fontStyle = FontStyles.Bold;
            sVal.color = ThemeColors.LightTextInk;

            TMP_Text sfVal = CreateUIText(sCard.transform, "SafeVal", "Safe 100%", 9.5f, TextAlignmentOptions.Left, new Vector2(80f, 12f), new Vector2(96f, -6f), new Vector2(0f, 1f));
            sfVal.color = ThemeColors.LightTextMuted;
            sfVal.fontStyle = FontStyles.Bold;

            GameObject sfBg = CreateUIPanel(sCard.transform, "SafeBg", new Vector2(0f, 1f), new Vector2(96f, -24f), new Vector2(78f, 10f), ThemeColors.LightSkyMist, trackSpr);
            GameObject sfFillObj = CreateUIPanel(sfBg.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, ThemeColors.Emerald, fillSpr);
            SetFull(sfFillObj.GetComponent<RectTransform>());
            Image sfFill = sfFillObj.GetComponent<Image>();
            sfFill.type = Image.Type.Filled;
            sfFill.fillMethod = Image.FillMethod.Horizontal;
            sfFill.fillAmount = 1f;

            TMP_Text rsVal = CreateUIText(sCard.transform, "RouteVal", "Route 100%", 9.5f, TextAlignmentOptions.Left, new Vector2(80f, 12f), new Vector2(180f, -6f), new Vector2(0f, 1f));
            rsVal.color = ThemeColors.LightTextMuted;
            rsVal.fontStyle = FontStyles.Bold;

            GameObject rsBg = CreateUIPanel(sCard.transform, "RouteBg", new Vector2(0f, 1f), new Vector2(180f, -24f), new Vector2(78f, 10f), ThemeColors.LightSkyMist, trackSpr);
            GameObject rsFillObj = CreateUIPanel(rsBg.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, ThemeColors.LightLavenderBorder, fillSpr);
            SetFull(rsFillObj.GetComponent<RectTransform>());
            Image rsFill = rsFillObj.GetComponent<Image>();
            rsFill.type = Image.Type.Filled;
            rsFill.fillMethod = Image.FillMethod.Horizontal;
            rsFill.fillAmount = 1f;

            // 4. Pause IconButton (Top-Right corner)
            Button pauseBtn = BuildIconButton(canvasObj.transform, "PauseBtn", "||", new Vector2(-16f, -16f));

            // 5. Compact Bottom-Left Speedometer (150x76 px) with SpeedBar + circular Limit Sign beside it
            GameObject spPanel = CreateUIPanel(canvasObj.transform, "Speedo", new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(150f, 76f), ThemeColors.LightCardCream, cardSpr, true, -4f);
            StickerAssetFactory.ApplyCardOutline(spPanel, ThemeColors.SkyBlue);

            TMP_Text cSpeed = CreateUIText(spPanel.transform, "Speed", "0", 30f, TextAlignmentOptions.MidlineLeft, new Vector2(76f, 34f), new Vector2(12f, 32f), new Vector2(0f, 0f));
            cSpeed.fontStyle = FontStyles.Bold;
            cSpeed.color = ThemeColors.LightTextInk;

            TMP_Text spKmh = CreateUIText(spPanel.transform, "KmhUnit", "KM/H", 10.5f, TextAlignmentOptions.MidlineLeft, new Vector2(48f, 18f), new Vector2(90f, 38f), new Vector2(0f, 0f));
            spKmh.color = ThemeColors.LightTextMuted;
            spKmh.fontStyle = FontStyles.Bold;

            GameObject spBarBg = CreateUIPanel(spPanel.transform, "SpeedBar", new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(126f, 9f), ThemeColors.LightSkyMist, trackSpr);
            StickerAssetFactory.ApplyPillOutline(spBarBg, ThemeColors.SkyBlue);
            GameObject spBarFillObj = CreateUIPanel(spBarBg.transform, "Fill", Vector2.zero, Vector2.zero, Vector2.zero, ThemeColors.Emerald, fillSpr);
            SetFull(spBarFillObj.GetComponent<RectTransform>());
            Image spBarFill = spBarFillObj.GetComponent<Image>();
            spBarFill.type = Image.Type.Filled;
            spBarFill.fillMethod = Image.FillMethod.Horizontal;
            spBarFill.fillAmount = 0f;

            GameObject spSign = CreateUIPanel(spPanel.transform, "SpeedLimitSign", new Vector2(1f, 0.5f), new Vector2(10f, 0f), new Vector2(46f, 46f), Color.white, StickerAssetFactory.GetSpeedLimitSign());
            spSign.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            TMP_Text spBadge = CreateUIText(spSign.transform, "Badge", "40", 19f, TextAlignmentOptions.Center, new Vector2(42f, 42f), Vector2.zero, new Vector2(0.5f, 0.5f));
            spBadge.fontStyle = FontStyles.Bold;
            spBadge.color = ThemeColors.LightCardCream;

            // Keep disabled legacy warning text placeholders (warnings now route cleanly through unified FeedbackBanner)
            TMP_Text skWarning = CreateUIText(spPanel.transform, "Skid", "", 11f, TextAlignmentOptions.Center, new Vector2(10f, 10f), Vector2.zero, new Vector2(0.5f, 0f));
            skWarning.gameObject.SetActive(false);

            TMP_Text offRoadWarn = CreateUIText(spPanel.transform, "OffRoad", "", 11f, TextAlignmentOptions.Center, new Vector2(10f, 10f), Vector2.zero, new Vector2(0.5f, 0f));
            offRoadWarn.gameObject.SetActive(false);

            TMP_Text wrongLaneWarn = CreateUIText(spPanel.transform, "WrongLane", "", 11f, TextAlignmentOptions.Center, new Vector2(10f, 10f), Vector2.zero, new Vector2(0.5f, 0f));
            wrongLaneWarn.gameObject.SetActive(false);

            // 6. Compact Mini-Map (Bottom-Right: 150x110 px Deep Slate Navy #16213E)
            GameObject mmPanel = CreateUIPanel(canvasObj.transform, "MiniMapPanel", new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(150f, 110f), ThemeColors.LightMinimapBg, cardSpr, false);
            StickerAssetFactory.ApplyCardOutline(mmPanel, ThemeColors.SkyBlue);
            mmPanel.AddComponent<RectMask2D>();

            Level6MiniMapController miniMapCtrl = mmPanel.AddComponent<Level6MiniMapController>();
            miniMapCtrl.BindReferences(car, dest, mmPanel.GetComponent<RectTransform>(), null, null);

            // 7. Driving Control Hint Bar (Unified KeyCapHintsRow at y = 10px)
            EnsureDrivingControlsHint(canvasObj.transform);

            // 8. Single Unified Feedback Banner (Top-Center cleanly below Telemetry)
            GameObject fBanner = CreateUIPanel(canvasObj.transform, "FeedbackBanner", new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(440f, 42f), ThemeColors.LightSkyMist, pillSpr, true, -4f);
            StickerAssetFactory.ApplyPillOutline(fBanner, ThemeColors.SkyBlue);
            CanvasGroup fGroup = fBanner.AddComponent<CanvasGroup>();
            TMP_Text fMsg = CreateUIText(fBanner.transform, "Msg", "Drive cautiously under rain.", 14f, TextAlignmentOptions.Center, new Vector2(416f, 32f), Vector2.zero, new Vector2(0.5f, 0.5f));
            fMsg.color = ThemeColors.LightTextInk;
            fMsg.fontStyle = FontStyles.Bold;



            // 9. Modals

            GameObject failModal = CreateFailModal(canvasObj.transform, out TMP_Text fReason, out Button fRetry, out Button fMenu);

            GameObject compModal = CreateCompletionModal(canvasObj.transform,

                out TMP_Text cTitle, out TMP_Text cSub, out TMP_Text cStars, out TMP_Text cScore,

                out TMP_Text cSafety, out TMP_Text cRoute, out TMP_Text cCollisions,

                out TMP_Text cHazards, out TMP_Text cUTurns, out Button cReplay, out Button cMenu2);



            Level6UIController uiCtrl = canvasObj.AddComponent<Level6UIController>();

            pauseBtn.onClick.AddListener(uiCtrl.TogglePause);



            uiCtrl.BindDynamicReferences(

                mBadge, mTitle, mObj, mTimer,

                wStatus, gFill, gVal, wWind, hNotice,

                sVal, sfVal, sfFill, rsVal, rsFill,

                cSpeed, spBadge, skWarning,

                fBanner, fGroup, fMsg,

                failModal, fReason, fRetry, fMenu,

                compModal, cTitle, cSub, cStars, cScore,

                cSafety, cRoute, cCollisions, cHazards, cUTurns,

                cReplay, cMenu2,

                mGps, offRoadWarn,

                wrongLaneWarn, hazardBadge, hazardBadgeTxt

            );



            return uiCtrl;

        }



        private static GameObject CreateFailModal(Transform canvas, out TMP_Text fReason, out Button fRetry, out Button fMenu)
        {
            GameObject backdrop = CreateUIPanel(canvas, "MissionFailModal", new Vector2(0f, 0f), Vector2.zero, Vector2.zero, ThemeColors.LightModalBackdrop);
            SetFull(backdrop.GetComponent<RectTransform>());

            GameObject card = CreateUIPanel(backdrop.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 480f), ThemeColors.LightCardCream, StickerAssetFactory.GetCard(), true, -8f);
            StickerAssetFactory.ApplyCardOutline(card, ThemeColors.Crimson);

            TMP_Text title = CreateUIText(card.transform, "Title", "ROAD SAFETY TIP", 24f, TextAlignmentOptions.Center, new Vector2(460f, 36f), new Vector2(0f, -28f), new Vector2(0.5f, 1f));
            title.color = ThemeColors.LightTextDanger;
            title.fontStyle = FontStyles.Bold;

            GameObject tipCard = CreateUIPanel(card.transform, "TipCard", new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(440f, 185f), ThemeColors.LightCoral, StickerAssetFactory.GetCard(), false);
            StickerAssetFactory.ApplyCardOutline(tipCard, ThemeColors.Crimson);
            VerticalLayoutGroup tipVlg = tipCard.AddComponent<VerticalLayoutGroup>();
            tipVlg.padding = new RectOffset(22, 22, 18, 18);
            tipVlg.childAlignment = TextAnchor.MiddleCenter;
            tipVlg.childControlWidth = true;
            tipVlg.childControlHeight = true;
            tipVlg.childForceExpandWidth = true;
            tipVlg.childForceExpandHeight = false;

            fReason = CreateUIText(tipCard.transform, "Reason", "Extreme conditions overwhelmed the journey.", 15.5f, TextAlignmentOptions.Center, new Vector2(396f, 149f), Vector2.zero, new Vector2(0.5f, 0.5f));
            fReason.color = ThemeColors.LightTextDanger;
            fReason.fontStyle = FontStyles.Normal;
            fReason.textWrappingMode = TextWrappingModes.Normal;
            fReason.enableAutoSizing = true;
            fReason.fontSizeMin = 12.5f;
            fReason.fontSizeMax = 16.5f;
            fReason.overflowMode = TextOverflowModes.Overflow;

            fRetry = CreateUIButton(card.transform, "RetryBtn", "RETRY", new Vector2(0f, -285f), new Vector2(420f, 70f), ThemeColors.LightPrimaryLavender, true);
            fMenu = CreateUIButton(card.transform, "MenuBtn", "BACK TO MAIN MENU", new Vector2(0f, -370f), new Vector2(420f, 60f), ThemeColors.LightSkyMist, false);

            backdrop.SetActive(false);
            return backdrop;
        }

        private static GameObject CreateCompletionModal(Transform canvas,
            out TMP_Text cTitle, out TMP_Text cSub, out TMP_Text cStars, out TMP_Text cScore,
            out TMP_Text cSafety, out TMP_Text cRoute, out TMP_Text cCollisions,
            out TMP_Text cHazards, out TMP_Text cUTurns, out Button cReplay, out Button cMenu)
        {
            GameObject backdrop = CreateUIPanel(canvas, "CompletionCertificateModal", new Vector2(0f, 0f), Vector2.zero, Vector2.zero, ThemeColors.LightModalBackdrop);
            SetFull(backdrop.GetComponent<RectTransform>());

            GameObject card = CreateUIPanel(backdrop.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(660f, 560f), ThemeColors.LightCardCream, StickerAssetFactory.GetCard(), true, -8f);
            StickerAssetFactory.ApplyCardOutline(card, ThemeColors.MenuRoseOutline);

            cTitle = CreateUIText(card.transform, "Title", "LEVEL 6 COMPLETED", 30f, TextAlignmentOptions.Center, new Vector2(580f, 38f), new Vector2(0f, -24f), new Vector2(0.5f, 1f));
            cTitle.color = ThemeColors.LightTextInk;
            cTitle.fontStyle = FontStyles.Bold;

            cSub = CreateUIText(card.transform, "Sub", "EXTREME ROAD CONDITIONS MASTER CERTIFICATE", 14f, TextAlignmentOptions.Center, new Vector2(580f, 25f), new Vector2(0f, -64f), new Vector2(0.5f, 1f));
            cSub.color = ThemeColors.LightTextMuted;

            cStars = CreateUIText(card.transform, "Stars", "* * *", 36f, TextAlignmentOptions.Center, new Vector2(560f, 44f), new Vector2(0f, -95f), new Vector2(0.5f, 1f));
            cStars.color = ThemeColors.Amber;

            // Stats sub-card
            GameObject statsCard = CreateUIPanel(card.transform, "StatsCard", new Vector2(0.5f, 1f), new Vector2(0f, -145f), new Vector2(580f, 270f), ThemeColors.LightSkyMist, StickerAssetFactory.GetCard(), true, -5f);
            StickerAssetFactory.ApplyCardOutline(statsCard, ThemeColors.SkyBlue);

            cScore = CreateUIText(statsCard.transform, "FinalScore", "Final Score: 450", 20f, TextAlignmentOptions.Center, new Vector2(540f, 32f), new Vector2(0f, -16f), new Vector2(0.5f, 1f));
            cScore.fontStyle = FontStyles.Bold;
            cScore.color = ThemeColors.LightTextViolet;

            cSafety = CreateUIText(statsCard.transform, "FinalSafety", "Overall Safety: 95%", 15f, TextAlignmentOptions.Left, new Vector2(250f, 25f), new Vector2(30f, -60f), new Vector2(0f, 1f));
            cSafety.color = ThemeColors.LightTextInk;

            cRoute = CreateUIText(statsCard.transform, "FinalRoute", "Route Selection: 100%", 15f, TextAlignmentOptions.Left, new Vector2(250f, 25f), new Vector2(310f, -60f), new Vector2(0f, 1f));
            cRoute.color = ThemeColors.LightTextInk;

            cCollisions = CreateUIText(statsCard.transform, "FinalCollisions", "Collisions: 0", 15f, TextAlignmentOptions.Left, new Vector2(250f, 25f), new Vector2(30f, -100f), new Vector2(0f, 1f));
            cCollisions.color = ThemeColors.LightTextInk;

            cHazards = CreateUIText(statsCard.transform, "FinalHazards", "Hazards Avoided: 5", 15f, TextAlignmentOptions.Left, new Vector2(250f, 25f), new Vector2(310f, -100f), new Vector2(0f, 1f));
            cHazards.color = ThemeColors.LightTextInk;

            cUTurns = CreateUIText(statsCard.transform, "FinalUTurns", "Safe U-Turns: 1", 15f, TextAlignmentOptions.Center, new Vector2(500f, 25f), new Vector2(0f, -140f), new Vector2(0.5f, 1f));
            cUTurns.color = ThemeColors.LightTextMuted;

            cReplay = CreateUIButton(card.transform, "ReplayBtn", "REPLAY LEVEL", new Vector2(-150f, -460f), new Vector2(260f, 54f), ThemeColors.LightPrimaryLavender, true);
            cMenu = CreateUIButton(card.transform, "MenuBtn", "MAIN MENU", new Vector2(150f, -460f), new Vector2(260f, 54f), ThemeColors.LightSkyMist, false);

            backdrop.SetActive(false);
            return backdrop;
        }

        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color col, Sprite spr = null, bool addShadow = false, float shadowOffset = -8f)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = panel.AddComponent<Image>();
            img.color = col;
            if (spr != null)
            {
                img.sprite = spr;
                img.type = Image.Type.Sliced;
            }

            if (addShadow)
            {
                // Render drop shadow via UI Shadow effect so child overlay never covers the card face
                Shadow dropShadow = panel.AddComponent<Shadow>();
                dropShadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
                dropShadow.effectDistance = new Vector2(0f, shadowOffset);
                dropShadow.useGraphicAlpha = true;
            }

            return panel;
        }

        private static Button BuildIconButton(Transform parent, string name, string label, Vector2 pos)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(56f, 56f);

            GameObject sObj = new GameObject("Shadow", typeof(RectTransform));
            sObj.transform.SetParent(btnObj.transform, false);
            RectTransform srt = sObj.GetComponent<RectTransform>();
            SetFull(srt);
            srt.anchoredPosition = new Vector2(0f, -5f);
            Image sImg = sObj.AddComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCircleShadow();
            sImg.color = ThemeColors.LightCardShadow;
            sImg.raycastTarget = false;

            GameObject faceObj = new GameObject("Face", typeof(RectTransform));
            faceObj.transform.SetParent(btnObj.transform, false);
            RectTransform faceRt = faceObj.GetComponent<RectTransform>();
            SetFull(faceRt);
            Image img = faceObj.AddComponent<Image>();
            img.sprite = StickerAssetFactory.GetCircle();
            img.color = ThemeColors.LightSkyMist;
            img.raycastTarget = true;
            StickerAssetFactory.ApplyCircleOutline(faceObj, ThemeColors.SkyBlue);

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text txt = CreateUIText(faceObj.transform, "Icon", label, 20f, TextAlignmentOptions.Center, new Vector2(40f, 40f), Vector2.zero, new Vector2(0.5f, 0.5f));
            txt.color = ThemeColors.LightTextInk;
            txt.fontStyle = FontStyles.Bold;

            StickerButton sb = btnObj.AddComponent<StickerButton>();
            sb.Configure(faceRt, sObj, img, txt, 5f, ThemeColors.LightSkyMist, ThemeColors.LightTextInk);

            return btn;
        }

        private static Button CreateUIButton(Transform parent, string name, string text, Vector2 pos, Vector2 size, Color col, bool isPrimary = true)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform));
            btnObj.transform.SetParent(parent, false);
            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            float shadowOff = isPrimary ? 8f : 6f;

            GameObject sObj = new GameObject("Shadow", typeof(RectTransform));
            sObj.transform.SetParent(btnObj.transform, false);
            RectTransform srt = sObj.GetComponent<RectTransform>();
            SetFull(srt);
            srt.anchoredPosition = new Vector2(0f, -shadowOff);
            Image simg = sObj.AddComponent<Image>();
            simg.sprite = StickerAssetFactory.GetButtonShadow();
            simg.color = ThemeColors.LightCardShadow;
            simg.type = Image.Type.Sliced;
            simg.raycastTarget = false;

            GameObject faceObj = new GameObject("Face", typeof(RectTransform));
            faceObj.transform.SetParent(btnObj.transform, false);
            RectTransform faceRt = faceObj.GetComponent<RectTransform>();
            SetFull(faceRt);
            Image img = faceObj.AddComponent<Image>();
            img.sprite = isPrimary ? StickerAssetFactory.GetButtonPrimary() : StickerAssetFactory.GetButtonSecondary();
            img.color = col;
            img.type = Image.Type.Sliced;
            StickerAssetFactory.ApplyButtonOutline(faceObj, isPrimary ? ThemeColors.LightLavenderBorder : ThemeColors.SkyBlue, isPrimary);

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = img;

            Color txtCol = (col == ThemeColors.LightPrimaryLavender) ? ThemeColors.LightTextViolet : ThemeColors.LightTextInk;
            TMP_Text txt = CreateUIText(faceObj.transform, "Text", text, isPrimary ? 16f : 14f, TextAlignmentOptions.Center, size, Vector2.zero, new Vector2(0.5f, 0.5f));
            txt.fontStyle = FontStyles.Bold;
            txt.color = txtCol;

            StickerButton sb = btnObj.AddComponent<StickerButton>();
            sb.Configure(faceRt, sObj, img, txt, shadowOff, col, txtCol);

            return btn;

        }



        private static TMP_Text CreateUIText(Transform parent, string name, string text, float fontSize, TextAlignmentOptions align, Vector2 size, Vector2 anchoredPos, Vector2 pivot)

        {

            GameObject go = new GameObject(name, typeof(RectTransform));

            go.transform.SetParent(parent, false);

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();

            tmp.text = text;

            tmp.fontSize = fontSize;

            tmp.alignment = align;

            tmp.textWrappingMode = TextWrappingModes.Normal;



            RectTransform rt = tmp.rectTransform;

            rt.anchorMin = pivot;

            rt.anchorMax = pivot;

            rt.pivot = pivot;

            rt.sizeDelta = size;

            rt.anchoredPosition = anchoredPos;



            return tmp;

        }



        private static void SetFull(RectTransform rt)

        {

            rt.anchorMin = Vector2.zero;

            rt.anchorMax = Vector2.one;

            rt.offsetMin = Vector2.zero;

            rt.offsetMax = Vector2.zero;

            rt.pivot = new Vector2(0.5f, 0.5f);

        }

        #endregion



        #region Helpers & Texture Synthesis

        private static Material spriteLitMaterialCache;

        private static Material GetSpriteLitMaterial()

        {

            if (spriteLitMaterialCache == null)

            {

                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");

                if (shader != null)

                {

                    spriteLitMaterialCache = new Material(shader);

                }

            }

            return spriteLitMaterialCache;

        }



        private static GameObject CreateSprite(Transform parent, string name, Vector3 pos, Vector3 scale, Color col, int sortingOrder, bool isCircle = false)

        {

            GameObject go = new GameObject(name);

            go.transform.SetParent(parent, false);

            go.transform.localPosition = pos;

            go.transform.localScale = scale;



            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();

            Material mat = GetSpriteLitMaterial();

            if (mat != null) sr.material = mat;

            sr.sprite = isCircle ? GetOrCreateCircle() : GetOrCreateSquare();

            sr.color = col;

            sr.sortingOrder = sortingOrder;



            return go;

        }



        private static Sprite squareCache;

        private static Sprite circleCache;

        private static Sprite carCache;



        private static Sprite GetOrCreateSquare()

        {

            if (squareCache == null)

            {

                squareCache = Resources.Load<Sprite>("Level6/WorldSquare");

                if (squareCache == null)

                {

                    squareCache = Resources.Load<Sprite>("Generated/WorldSquare");

                }

                if (squareCache == null)

                {

                    Texture2D tex = new Texture2D(2, 2);

                    tex.SetPixels(new Color[] { Color.white, Color.white, Color.white, Color.white });

                    tex.Apply();

                    // 2 pixels / 2 pixelsPerUnit = 1.0 world units

                    squareCache = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);

                }

            }

            return squareCache;

        }



        private static Sprite GetOrCreateCircle()

        {

            if (circleCache == null)

            {

                circleCache = Resources.Load<Sprite>("Level6/WorldCircle");

                if (circleCache == null)

                {

                    circleCache = Resources.Load<Sprite>("Generated/WorldCircle");

                }

                if (circleCache == null)

                {

                    int res = 256;

                    Texture2D tex = new Texture2D(res, res);

                    for (int y = 0; y < res; y++)

                    {

                        for (int x = 0; x < res; x++)

                        {

                            float dist = Vector2.Distance(new Vector2(x, y), new Vector2(res / 2f, res / 2f));

                            tex.SetPixel(x, y, dist <= (res / 2f) ? Color.white : Color.clear);

                        }

                    }

                    tex.Apply();

                    // res pixels / res pixelsPerUnit = 1.0 world units

                    circleCache = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), (float)res);

                }

            }

            return circleCache;

        }



        private static Sprite GetOrCreateCarSprite()

        {

            if (carCache == null)

            {

                carCache = Resources.Load<Sprite>("Vehicles/CarBlueTopDown");

                if (carCache == null)

                {

                    carCache = Resources.Load<Sprite>("Level6/CarBlueTopDown");

                }

                if (carCache == null)

                {

                    int w = 24, h = 48;

                    Texture2D tex = new Texture2D(w, h);

                    for (int y = 0; y < h; y++)

                    {

                        for (int x = 0; x < w; x++)

                        {

                            Color c = new Color(0.2f, 0.5f, 0.9f, 1f); // Blue car

                            // Windshield

                            if (y >= 26 && y <= 34 && x >= 4 && x <= 19) c = new Color(0.1f, 0.15f, 0.25f, 1f);

                            // Rear window

                            if (y >= 10 && y <= 16 && x >= 4 && x <= 19) c = new Color(0.1f, 0.15f, 0.25f, 1f);

                            tex.SetPixel(x, y, c);

                        }

                    }

                    tex.Apply();

                    carCache = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f);

                }

            }

            return carCache;

        }



        private static Sprite LoadSprite(string path)
        {
            return TrafficTown2D.Core.RuntimeSpriteLoader.LoadSprite(path);
        }



        private static void SetRef(object target, string fieldName, object value)

        {

            if (target == null) return;

            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            if (fi != null) fi.SetValue(target, value);

        }



        private static void SetObjectArray(object target, string fieldName, object[] value)

        {

            if (target == null) return;

            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            if (fi != null)

            {

                System.Array dest = System.Array.CreateInstance(fi.FieldType.GetElementType(), value.Length);

                for (int i = 0; i < value.Length; i++) dest.SetValue(value[i], i);

                fi.SetValue(target, dest);

            }

        }

        #endregion

        private static void CreateRoundaboutDirectionArrows(Transform rbTransform, float radius, Color arrowCol)
        {
            float[] anglesDeg = new float[] { 45f, 135f, 225f, 315f };
            for (int i = 0; i < anglesDeg.Length; i++)
            {
                float ang = anglesDeg[i] * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(ang) * radius, Mathf.Sin(ang) * radius, 0f);
                // Indian LHT: clockwise tangential direction (+180 deg from CCW)
                float rotZ = anglesDeg[i] + 180f;
                GameObject arrow = new GameObject($"Roundabout_Arrow_{i}");
                arrow.transform.SetParent(rbTransform, false);
                arrow.transform.localPosition = pos;
                arrow.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

                Color col = new Color(arrowCol.r, arrowCol.g, arrowCol.b, 0.75f);
                CreateSprite(arrow.transform, "Shaft", new Vector3(0f, -0.3f, 0f), new Vector3(0.24f, 1.1f, 1f), col, 2);
                GameObject lb = CreateSprite(arrow.transform, "LeftBarb", new Vector3(-0.2f, 0.25f, 0f), new Vector3(0.2f, 0.6f, 1f), col, 2);
                lb.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
                GameObject rb = CreateSprite(arrow.transform, "RightBarb", new Vector3(0.2f, 0.25f, 0f), new Vector3(0.2f, 0.6f, 1f), col, 2);
                rb.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
                CreateSprite(arrow.transform, "Tip", new Vector3(0f, 0.5f, 0f), new Vector3(0.28f, 0.3f, 1f), col, 2);
            }
        }

        private static void CreateRoundaboutFillets(Transform parent, Vector2 center, float outerRadius, float roadWidth, Color roadCol, Color shoulderCol, Color curbCol)
        {
            GameObject fillets = new GameObject("Roundabout_Fillets");
            fillets.transform.SetParent(parent, false);
            fillets.transform.position = Vector3.zero;

            float halfW = roadWidth * 0.5f;
            float rf = 2.5f;
            float axisDist = Mathf.Sqrt((outerRadius + rf) * (outerRadius + rf) - (halfW + rf) * (halfW + rf)); // ~12.60m
            float perpDist = halfW + rf; // 6.1m

            Vector2[] dirs = { Vector2.down, Vector2.up, Vector2.right, Vector2.left };
            int idx = 0;
            foreach (Vector2 d in dirs)
            {
                Vector2 perpBase = new Vector2(-d.y, d.x);
                foreach (float sign in new float[] { -1f, 1f })
                {
                    Vector2 p = perpBase * sign;
                    Vector2 filletCenter = center + d * axisDist + p * perpDist;
                    Vector2 pStraight = center + d * axisDist + p * halfW;
                    Vector2 pCircle = center + (d * axisDist + p * perpDist).normalized * outerRadius;
                    Vector2 interiorAnchor = center + d * (outerRadius - 1.2f) + p * (halfW - 0.5f);

                    float a0 = Mathf.Atan2(pStraight.y - filletCenter.y, pStraight.x - filletCenter.x) * Mathf.Rad2Deg;
                    float a1 = Mathf.Atan2(pCircle.y - filletCenter.y, pCircle.x - filletCenter.x) * Mathf.Rad2Deg;
                    float delta = Mathf.DeltaAngle(a0, a1);
                    float startA = a0;
                    float endA = a0 + delta;

                    CreateConcaveFilletWedge(fillets.transform, $"FilletAsphalt_{idx}", filletCenter, rf, startA, endA, interiorAnchor, roadCol, 1);
                    CreateCurvedMesh(fillets.transform, $"FilletCurb_{idx}", filletCenter, rf - 0.35f, rf, startA, endA, 14, curbCol, 0);
                    CreateCurvedMesh(fillets.transform, $"FilletShoulder_{idx}", filletCenter, rf - 1.2f, rf, startA, endA, 14, shoulderCol, -1);
                    idx++;
                }
            }
        }

        private static void CreateConcaveFilletWedge(Transform parent, string name, Vector2 circleCenter, float radius, float startAngleDeg, float endAngleDeg, Vector2 anchor, Color col, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = GetSpriteLitMaterial();
            if (mat != null) mr.material = mat;
            mr.sortingOrder = sortingOrder;

            int steps = 14;
            Mesh mesh = new Mesh();
            Vector3[] verts = new Vector3[steps + 2];
            Vector3[] normals = new Vector3[verts.Length];
            Vector2[] uvs = new Vector2[verts.Length];
            Color[] cols = new Color[verts.Length];
            int[] tris = new int[steps * 3];

            verts[0] = new Vector3(anchor.x, anchor.y, 0f);
            normals[0] = Vector3.back;
            uvs[0] = new Vector2(0.5f, 0.5f);
            cols[0] = col;

            bool ccw = endAngleDeg >= startAngleDeg;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float ang = Mathf.Lerp(startAngleDeg, endAngleDeg, t) * Mathf.Deg2Rad;
                verts[i + 1] = new Vector3(circleCenter.x + Mathf.Cos(ang) * radius, circleCenter.y + Mathf.Sin(ang) * radius, 0f);
                normals[i + 1] = Vector3.back;
                uvs[i + 1] = new Vector2(t, 1f);
                cols[i + 1] = col;
                if (i < steps)
                {
                    if (ccw)
                    {
                        tris[i * 3 + 0] = 0;
                        tris[i * 3 + 1] = i + 2;
                        tris[i * 3 + 2] = i + 1;
                    }
                    else
                    {
                        tris[i * 3 + 0] = 0;
                        tris[i * 3 + 1] = i + 1;
                        tris[i * 3 + 2] = i + 2;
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
        }

        private static void EnsureDrivingControlsHint(Transform canvasTransform)
        {
            // Deactivate any legacy or car indicator HUD
            CarIndicatorHUD indHUD = UnityEngine.Object.FindAnyObjectByType<CarIndicatorHUD>();
            if (indHUD != null) indHUD.gameObject.SetActive(false);

            Transform existingBar = canvasTransform.Find("DrivingControlHintBar");
            if (existingBar != null) existingBar.gameObject.SetActive(false);

            StickerHUDHelper.EnsureKeyCapHints(canvasTransform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("H", "Hazards")
            });
        }

        private static void EnforceRoadLayeringAndColors(Transform roads, Transform env)
        {
            Color darkSlateAsphalt = new Color(0.149f, 0.169f, 0.188f, 1f); // #262B30
            Color curbCol = new Color(0.72f, 0.74f, 0.78f, 1f);

            // 1. Update all road segments and meshes
            if (roads != null)
            {
                foreach (SpriteRenderer sr in roads.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    string n = sr.gameObject.name;
                    if (n.Contains("Asphalt") || n.Contains("Outer_Road_Circle") || n.Contains("Pad") || n.Contains("Box") || n.Contains("Driveway"))
                    {
                        sr.sortingOrder = 1;
                        sr.color = darkSlateAsphalt;
                    }
                    else if (n.Contains("Shoulder"))
                    {
                        sr.sortingOrder = -1;
                    }
                    else if (n.Contains("Curb") || n.Contains("Outer_Curb_Ring"))
                    {
                        sr.sortingOrder = 0;
                    }
                    else if (n.Contains("YellowLine") || n.Contains("Dash") || n.Contains("Inner_Curb_Ring") || n.Contains("Inner_Grass_Island") || n.Contains("Arrow") || n.Contains("StagingBay"))
                    {
                        sr.sortingOrder = 2;
                    }
                    else if (n.Contains("Monument"))
                    {
                        sr.sortingOrder = 3;
                    }
                }

                foreach (MeshRenderer mr in roads.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string n = mr.gameObject.name;
                    if (n.Contains("Asphalt") || n.Contains("Outer_Road_Circle")) mr.sortingOrder = 1;
                    else if (n.Contains("Shoulder")) mr.sortingOrder = -1;
                    else if (n.Contains("Curb")) mr.sortingOrder = 0;
                    else if (n.Contains("Inner_Curb_Ring") || n.Contains("Inner_Grass_Island")) mr.sortingOrder = 2;
                }

                // Ensure roundabout direction arrows and fillets
                Transform rb = roads.Find("Roundabout_Geometry");
                if (rb != null)
                {
                    if (rb.Find("Roundabout_Arrow_0") == null)
                    {
                        CreateRoundaboutDirectionArrows(rb, 8.5f, new Color(0.95f, 0.95f, 0.95f, 0.90f));
                    }
                    if (roads.Find("Roundabout_Fillets") == null)
                    {
                        Color shoulderCol = new Color(0.38f, 0.40f, 0.44f, 1f);
                        CreateRoundaboutFillets(roads, new Vector2(-15f, 25f), 11.5f, 7.2f, darkSlateAsphalt, shoulderCol, curbCol);
                    }
                }
            }

            // 2. Reposition Hazards inside drivable Indian LHT asphalt lanes
            Transform hazards = env.Find("Hazards");
            if (hazards != null)
            {
                Transform mud1 = hazards.Find("MudZone_1");
                if (mud1 != null)
                {
                    mud1.position = new Vector3(4.3f, -21.2f, 0f);
                    BoxCollider2D bc = mud1.GetComponent<BoxCollider2D>();
                    if (bc != null) bc.size = new Vector2(4.6f, 2.4f);
                }

                Transform mud2 = hazards.Find("MudZone_2");
                if (mud2 != null)
                {
                    mud2.position = new Vector3(33.2f, 13.8f, 0f);
                    BoxCollider2D bc = mud2.GetComponent<BoxCollider2D>();
                    if (bc != null) bc.size = new Vector2(2.4f, 4.4f);
                }

                Transform tree = hazards.Find("FallenTree_NorthernBlockage");
                if (tree != null)
                {
                    tree.position = new Vector3(40.0f, 45.0f, 0f);
                    BoxCollider2D bc = tree.GetComponent<BoxCollider2D>();
                    if (bc != null) bc.size = new Vector2(4.0f, 7.8f);
                }

                Transform debris = hazards.Find("Debris_Highway");
                if (debris != null)
                {
                    debris.position = new Vector3(10.0f, 46.8f, 0f);
                }

                Transform debris2 = hazards.Find("Debris_WestArm");
                if (debris2 != null)
                {
                    debris2.position = new Vector3(-32.0f, 26.8f, 0f);
                }
            }

            // 3. Move roadside signs to grass verge
            Transform signs = GameObject.Find("RoadsideSigns")?.transform;
            if (signs != null)
            {
                Transform s40 = signs.Find("Sign_SpeedLimit_40");
                if (s40 != null) s40.position = new Vector3(-38.0f, -38f, 0f);
                Transform sRain = signs.Find("Sign_RainRoad");
                if (sRain != null) sRain.position = new Vector3(-38.0f, -34f, 0f);
                Transform sCurve = signs.Find("Sign_SharpCurve_90");
                if (sCurve != null) sCurve.position = new Vector3(-38.0f, -22f, 0f);
                Transform sExp = signs.Find("Sign_Expressway_SpeedLimit");
                if (sExp != null) sExp.position = new Vector3(0f, 50.8f, 0f);
                Transform sNoEnt = signs.Find("Sign_Blockage_NoEntry");
                if (sNoEnt != null) sNoEnt.position = new Vector3(36f, 50.8f, 0f);
                Transform sStop = signs.Find("Sign_Blockage_Stop");
                if (sStop != null) sStop.position = new Vector3(38f, 50.8f, 0f);
                Transform sBranchA = signs.Find("Sign_BranchA_Flood");
                if (sBranchA != null) sBranchA.position = new Vector3(13.0f, 5.0f, 0f);
                Transform sBranchB = signs.Find("Sign_BranchB_Detour");
                if (sBranchB != null) sBranchB.position = new Vector3(40.5f, 15f, 0f);
            }

            // 4. Update UI: ScoreFocusCard, Warnings position, Control bar
            Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            if (canvas != null)
            {
                Transform oldScoreCard = canvas.transform.Find("ScoreCard");
                if (oldScoreCard != null) oldScoreCard.name = "ScoreFocusCard";
                Transform oldShadow = canvas.transform.Find("ScoreCard_Shadow");
                if (oldShadow != null) oldShadow.name = "ScoreFocusCard_Shadow";

                Transform speedo = canvas.transform.Find("Speedo") ?? canvas.transform.Find("SpeedometerPanel");
                if (speedo != null)
                {
                    Transform skid = speedo.Find("Skid") ?? speedo.Find("SkidWarning");
                    if (skid != null)
                    {
                        RectTransform rt = skid.GetComponent<RectTransform>();
                        if (rt != null) rt.anchoredPosition = new Vector2(0f, 155f);
                    }
                    Transform offroad = speedo.Find("OffRoad");
                    if (offroad != null)
                    {
                        RectTransform rt = offroad.GetComponent<RectTransform>();
                        if (rt != null) rt.anchoredPosition = new Vector2(0f, 155f);
                    }
                }

                EnsureDrivingControlsHint(canvas.transform);
            }
        }

    }
}
