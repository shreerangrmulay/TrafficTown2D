using TrafficTown2D.UI;

using System;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.SceneManagement;

using UnityEngine.EventSystems;

using UnityEngine.UI;

using UnityEngine.Rendering.Universal;

using TMPro;

using TrafficTown2D.Core;

using TrafficTown2D.Gameplay;



namespace TrafficTown2D.Level7

{

    public class Level7Bootstrap : MonoBehaviour

    {

        private const string WorldSquareSpritePath = "Assets/Sprites/Generated/WorldSquare.png";

        private const string WorldCircleSpritePath = "Assets/Sprites/Generated/WorldCircle.png";

        private const string CarBlueTopDownPath = "Assets/Sprites/Vehicles/CarBlueTopDown.png";



        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoadedEvent;
            SceneManager.sceneLoaded += OnSceneLoadedEvent;
        }

        private static void OnSceneLoadedEvent(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Level7")
            {
                EnsureLevel7Scene();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.name == "Level7")
            {
                EnsureLevel7Scene();
            }
        }



        private void Awake()

        {

            EnsureLevel7Scene();

        }



        public static void EnsureLevel7Scene()

        {

            Camera cam = EnsureCamera();

            EnsureGlobalLight();

            EnsureEventSystem();



            GameObject env = GameObject.Find("Environment");

            Level7PlayerCar existingCar = UnityEngine.Object.FindFirstObjectByType<Level7PlayerCar>();



            // Detect legacy scene objects and self-heal automatically
            bool isOutdated = false;
            GameObject existingCanvas = GameObject.Find("Level7_Canvas");
            if (env != null)
            {
                if (env.transform.Find("CityBuildingsAndTrees") != null 
                    || env.transform.Find("RoadNetwork/Corner_NW_Pad") == null
                    || env.transform.Find("RoadNetwork/Curbs_v9") == null
                    || env.transform.Find("RoadNetwork/Curbs_v8") != null
                    || env.transform.Find("RoadNetwork/Curbs_v7") != null
                    || env.transform.Find("RoadNetwork/Curbs_v6") != null
                    || env.transform.Find("RoadNetwork/Level7_Layout_v12") == null
                    || env.transform.Find("RoadNetwork/RoadConstructionZone") == null
                    || GameObject.Find("Curb_NorthAve_Bottom_West1") != null
                    || GameObject.Find("Curb_WestAve_East_North") != null
                    || GameObject.Find("DistractionCard/Shadow") != null
                    || (existingCanvas != null && existingCanvas.transform.Find("DistractionCard_Shadow") != null))
                {
                    isOutdated = true;
                }
            }
            if (existingCanvas != null && (existingCanvas.transform.Find("CompletionOverlay") == null 
                || existingCanvas.transform.Find("CompletionOverlay/ModalCard/NextBtn") == null
                || existingCanvas.transform.Find("DistractionCard_Shadow") != null 
                || existingCanvas.transform.Find("DistractionCard/Shadow") != null
                || existingCanvas.transform.Find("DistractionCard") == null
                || existingCanvas.transform.Find("DistractionCard/Content") == null
                || (existingCanvas.transform.Find("DistractionCard") != null && existingCanvas.transform.Find("DistractionCard").GetComponent<RectTransform>().anchorMin != new Vector2(1f, 0f))
                || existingCanvas.transform.Find("MiniMapPanel/MiniMapContent") == null))
            {
                isOutdated = true;
            }

            if (isOutdated)

            {

                Debug.Log("[Level7Bootstrap] Outdated Level 7 environment detected. Purging and rebuilding with clean road network and scenery...");

                if (env != null) UnityEngine.Object.DestroyImmediate(env);

                GameObject oldCtrl = GameObject.Find("GameplayControllers");

                if (oldCtrl != null) UnityEngine.Object.DestroyImmediate(oldCtrl);

                GameObject oldCanvas = GameObject.Find("Level7_Canvas");

                if (oldCanvas != null) UnityEngine.Object.DestroyImmediate(oldCanvas);

                GameObject oldCar = GameObject.Find("PlayerCar");

                if (oldCar != null) UnityEngine.Object.DestroyImmediate(oldCar);

                env = null;

                existingCar = null;

            }

            // Explicit cleanup of any obsolete curbs that might remain in scene hierarchy
            string[] obsoleteCurbs = new string[] {
                "Curb_WestAve_East_North",
                "Curb_NorthAve_Bottom_West",
                "Curb_NorthAve_Bottom_West1",
                "Curb_NorthAve_Bottom_West2"
            };
            var activeScene = SceneManager.GetActiveScene();
            if (activeScene.isLoaded)
            {
                foreach (var root in activeScene.GetRootGameObjects())
                {
                    var allT = root.GetComponentsInChildren<Transform>(true);
                    foreach (var t in allT)
                    {
                        foreach (string obName in obsoleteCurbs)
                        {
                            if (t.name.Contains(obName))
                            {
                                DestroyImmediate(t.gameObject);
                                break;
                            }
                        }
                    }
                }
            }



            if (env != null && existingCar != null && Level7MissionManager.Instance != null)

            {

                Level7CameraFollow cf = cam.GetComponent<Level7CameraFollow>();

                if (cf == null) cf = cam.gameObject.AddComponent<Level7CameraFollow>();

                cf.SetTarget(existingCar.transform);

                return;

            }



            Debug.Log("[Level7Bootstrap] Bootstrapping Level 7 environment, road network, and systems...");



            // 1. Core Services

            GameObject services = FindOrCreate("Services");

            GetOrAdd<SceneLoader>(services);

            GameManager gm = GetOrAdd<GameManager>(services);

            SetField(gm, "startingState", GameState.Playing);

            gm.SetState(GameState.Playing);

            GetOrAdd<ScoreManager>(services);

            Time.timeScale = 1f;



            // 2. Environment

            if (env == null) env = new GameObject("Environment");

            CreateRoadNetwork(env.transform);

            CreateEnvironmentDecorations(env.transform);



            // 3. Traffic Lights & Pedestrian

            CreateTrafficLightsAndCrossings(env.transform);



            // 4. Safe Stop Zones

            CreateSafeStopZones(env.transform);



            // 5. Destination Marker

            GameObject destMarker = CreateDestinationMarker(env.transform);



            // 6. Player Car

            GameObject playerCarObj = CreatePlayerCar(env.transform);

            Level7PlayerCar playerCar = playerCarObj.GetComponent<Level7PlayerCar>();



            // 7. Ambient Traffic & Ambulance

            CreateTrafficAndAmbulance(env.transform, playerCar);



            // 8. Bind Camera Follow

            Level7CameraFollow camFollow = cam.GetComponent<Level7CameraFollow>();

            if (camFollow == null) camFollow = cam.gameObject.AddComponent<Level7CameraFollow>();

            camFollow.SetTarget(playerCar.transform);



            // 9. Controllers & Managers

            GameObject controllers = FindOrCreate("GameplayControllers");

            Level7FocusManager focusMgr = GetOrAdd<Level7FocusManager>(controllers);

            Level7DistractionManager distMgr = GetOrAdd<Level7DistractionManager>(controllers);



            // 10. UI Canvas

            Level7UIController uiCtrl = CreateUIHierarchy(playerCar);



            // Set references on DistractionManager

            SetField(distMgr, "distractionUI", uiCtrl.DistractionUI);

            SetField(distMgr, "playerCar", playerCar);



            // 11. Mission Manager

            Level7MissionManager missionMgr = GetOrAdd<Level7MissionManager>(controllers);

            SetField(missionMgr, "playerCar", playerCar);

            SetField(missionMgr, "distractionManager", distMgr);

            SetField(missionMgr, "uiController", uiCtrl);

            SetField(missionMgr, "destinationMarker", destMarker.transform);



            Level7Ambulance amb = UnityEngine.Object.FindFirstObjectByType<Level7Ambulance>();

            if (amb != null) SetField(missionMgr, "ambulance", amb);



            Level7Pedestrian ped = UnityEngine.Object.FindFirstObjectByType<Level7Pedestrian>();

            if (ped != null) SetField(missionMgr, "pedestrian", ped);



            Debug.Log("[Level7Bootstrap] Level 7 Bootstrap completed successfully.");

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

            cam.orthographicSize = 8.5f;

            cam.transform.position = new Vector3(-25f, -20f, -10f);

            cam.clearFlags = CameraClearFlags.SolidColor;

            cam.backgroundColor = new Color(0.24f, 0.42f, 0.28f, 1f); // Pleasant city park ground green



            UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();

            if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();

            camData.renderType = CameraRenderType.Base;

            camData.renderPostProcessing = false;



            return cam;

        }



        private static void EnsureGlobalLight()

        {

            Light2D light = UnityEngine.Object.FindFirstObjectByType<Light2D>();

            if (light == null)

            {

                GameObject lightObj = new GameObject("GlobalLight2D");

                light = lightObj.AddComponent<Light2D>();

            }

            light.lightType = Light2D.LightType.Global;

            light.color = new Color(1f, 0.98f, 0.95f, 1f);

            light.intensity = 1.0f;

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



        #region Road Network Construction

        private static void CreateRoadNetwork(Transform env)
        {
            Color roadCol = new Color(0.15f, 0.16f, 0.18f, 1f); // Rich dark asphalt
            Color curbCol = new Color(0.72f, 0.75f, 0.78f, 1f); // Raised concrete curbs
            Color yellowLineCol = new Color(1f, 0.88f, 0.20f, 0.95f); // Double yellow centerline
            Color grassCol = new Color(0.24f, 0.44f, 0.28f, 1f); // Park lawn

            // Ground base
            CreateWorldSprite(env, "GroundTerrain", Vector3.zero, new Vector3(180f, 130f, 1f), grassCol, -10);

            GameObject roads = FindOrCreateChild(env, "RoadNetwork");

            // 1. South Avenue (Horizontal: X=-35 to X=+35, Y=-20, width 7.2)
            CreateRoadSection(roads.transform, "Road_SouthAve_West", new Vector3(-17.5f, -20f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);
            CreateRoadSection(roads.transform, "Road_SouthAve_East", new Vector3(17.5f, -20f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);

            // 2. East Boulevard (Vertical: Y=-20 to Y=+20, X=+35, width 7.2)
            CreateRoadSection(roads.transform, "Road_EastBlvd", new Vector3(35f, 0f, 0f), new Vector2(7.2f, 40f), roadCol, yellowLineCol, false);

            // 3. North Avenue (Horizontal: X=-35 to X=+35, Y=+20, width 7.2)
            CreateRoadSection(roads.transform, "Road_NorthAve_West", new Vector3(-17.5f, 20f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);
            CreateRoadSection(roads.transform, "Road_NorthAve_East", new Vector3(17.5f, 20f, 0f), new Vector2(35f, 7.2f), roadCol, yellowLineCol, true);

            // 4. Central Street (Vertical: Y=-20 to Y=+20, X=0, width 7.2)
            CreateRoadSection(roads.transform, "Road_CentralSt_South", new Vector3(0f, -10f, 0f), new Vector2(7.2f, 20f), roadCol, yellowLineCol, false);
            CreateRoadSection(roads.transform, "Road_CentralSt_North", new Vector3(0f, 10f, 0f), new Vector2(7.2f, 20f), roadCol, yellowLineCol, false);

            // 5. West Avenue (Vertical: Y=-20 to Y=+20, X=-35, width 7.2, length 40)
            CreateRoadSection(roads.transform, "Road_WestAve", new Vector3(-35f, 0f, 0f), new Vector2(7.2f, 40f), roadCol, yellowLineCol, false);

            // 6. Side Road (Horizontal: X=-31.4 to X=0, Y=0, width 7.2)
            CreateRoadSection(roads.transform, "Road_SideRoad", new Vector3(-15.7f, 0f, 0f), new Vector2(31.4f, 7.2f), roadCol, yellowLineCol, true);

            // 7. Curved Park Way (G1 tangent-continuous cubic Bezier from SideRoad (-26, 0) [North] to NorthAve (-10, 20) [East])
            CreateCurvedConnector(roads.transform, new Vector2(-26f, 0f), new Vector2(-10f, 20f), 7.2f, roadCol, curbCol, yellowLineCol);

            // 8. Junction Pads (Seamless asphalt junction squares with zero slicing curbs)
            CreateWorldSprite(roads.transform, "Junction_CentralS_Pad", new Vector3(0f, -20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_CentralN_Pad", new Vector3(0f, 20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_Center_Pad", new Vector3(0f, 0f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_WestSide_Pad", new Vector3(-35f, 0f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_CurveWest_Pad", new Vector3(-26f, 0f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Junction_CurveNorth_Pad", new Vector3(-10f, 20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Corner_SE_Pad", new Vector3(35f, -20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Corner_NE_Pad", new Vector3(35f, 20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Corner_SW_Pad", new Vector3(-35f, -20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);
            CreateWorldSprite(roads.transform, "Corner_NW_Pad", new Vector3(-35f, 20f, 0f), new Vector3(7.4f, 7.4f, 1f), roadCol, 2);

            // 9. All Road Curbs with zero overlap across intersections
            CreateAllCurbs(roads.transform, curbCol);

            // 10. Single Road Construction Zone blocking ONLY the top straight horizontal road east of (-10, 20)
            CreateConstructionZone(roads.transform);

            FindOrCreateChild(roads.transform, "Level7_Layout_v12");
        }

        private static void CreateConstructionZone(Transform roads)
        {
            GameObject zoneObj = FindOrCreateChild(roads, "RoadConstructionZone");
            zoneObj.transform.position = new Vector3(-5.0f, 20.0f, 0f);
            zoneObj.transform.localScale = Vector3.one;

            Color orange = new Color(1.0f, 0.45f, 0.05f, 1f);
            Color darkCol = new Color(0.12f, 0.12f, 0.12f, 1f);

            // 1. Single Striped Heavy Barricade blocking ONLY the top straight road across full 7.0m width along Y
            GameObject barricade = CreateWorldSprite(zoneObj.transform, "Barricade_Body", Vector3.zero, new Vector3(1.2f, 7.0f, 1f), orange, 10);
            BoxCollider2D barCol = barricade.AddComponent<BoxCollider2D>();
            barCol.size = Vector2.one; // Scaled by (1.2, 7.0) on Barricade_Body so world collider matches 1.2m x 7.0m
            barCol.isTrigger = false;
            barricade.AddComponent<Level7ConstructionBarricade>();

            // Parent stripes & lights directly to zoneObj (scale 1,1,1) so local coordinates are in true world meters
            for (int i = 0; i < 7; i++)
            {
                float yOffset = -3.0f + i * 1.0f;
                CreateWorldSprite(zoneObj.transform, $"Stripe_{i}", new Vector3(0f, yOffset, 0f), new Vector3(1.22f, 0.42f, 1f), Color.white, 11);
            }

            CreateWorldSprite(zoneObj.transform, "WarnLight_Top", new Vector3(0f, 3.2f, 0f), new Vector3(0.4f, 0.4f, 1f), new Color(1f, 0.85f, 0.1f, 1f), 12, isCircle: true);
            CreateWorldSprite(zoneObj.transform, "WarnLight_Bottom", new Vector3(0f, -3.2f, 0f), new Vector3(0.4f, 0.4f, 1f), new Color(1f, 0.85f, 0.1f, 1f), 12, isCircle: true);

            // 2. Traffic Cones just west of barricade facing incoming eastbound traffic
            float[] coneY = new float[] { -2.7f, -0.9f, 0.9f, 2.7f };
            for (int c = 0; c < coneY.Length; c++)
            {
                GameObject cone = CreateWorldSprite(zoneObj.transform, $"Cone_{c}", new Vector3(-2.0f, coneY[c], 0f), new Vector3(0.6f, 0.6f, 1f), orange, 10);
                CreateWorldSprite(cone.transform, "Stripe", Vector3.zero, new Vector3(0.55f, 0.2f, 1f), Color.white, 11);
            }

            // 3. Roadside Signs on the north grass verge above Y = 23.8 (completely clear of Curved Park Way)
            GameObject closedSign = CreateWorldSprite(zoneObj.transform, "Sign_RoadClosed", new Vector3(-1.5f, 5.2f, 0f), new Vector3(3.2f, 1.4f, 1f), orange, 12);
            CreateWorldSprite(closedSign.transform, "Border", Vector3.zero, new Vector3(3.05f, 1.25f, 1f), darkCol, 13);
            GameObject textClosedObj = new GameObject("Text");
            textClosedObj.transform.SetParent(closedSign.transform, false);
            TMP_Text tc = textClosedObj.AddComponent<TextMeshPro>();
            tc.text = "ROAD CLOSED\nDETOUR ONLY";
            tc.fontSize = 2.6f;
            tc.fontStyle = FontStyles.Bold;
            tc.alignment = TextAlignmentOptions.Center;
            tc.color = Color.white;
            if (textClosedObj.TryGetComponent<MeshRenderer>(out var mr1)) mr1.sortingOrder = 14;

            GameObject detourSign = CreateWorldSprite(zoneObj.transform, "Sign_DetourArrow", new Vector3(-5.2f, 5.2f, 0f), new Vector3(3.4f, 1.4f, 1f), new Color(0.1f, 0.6f, 0.3f, 1f), 12);
            CreateWorldSprite(detourSign.transform, "Border", Vector3.zero, new Vector3(3.25f, 1.25f, 1f), darkCol, 13);
            GameObject textDetourObj = new GameObject("Text");
            textDetourObj.transform.SetParent(detourSign.transform, false);
            TMP_Text td = textDetourObj.AddComponent<TextMeshPro>();
            td.text = "DETOUR\nDOWN CURVE";
            td.fontSize = 2.5f;
            td.fontStyle = FontStyles.Bold;
            td.alignment = TextAlignmentOptions.Center;
            td.color = Color.white;
            if (textDetourObj.TryGetComponent<MeshRenderer>(out var mr2)) mr2.sortingOrder = 14;
        }

        private static void AddCurbCollider(GameObject obj, Vector2 size)
        {
            if (obj == null) return;
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
        }

        private static void CreateRoadSection(Transform parent, string name, Vector3 pos, Vector2 size, Color roadCol, Color lineCol, bool isHorizontal)
        {
            GameObject seg = FindOrCreateChild(parent, name);
            seg.transform.position = pos;

            // Road surface
            CreateWorldSprite(seg.transform, "Asphalt", Vector3.zero, new Vector3(size.x, size.y, 1f), roadCol, 0);

            // Centerline dashes
            if (isHorizontal)
            {
                int dashes = Mathf.FloorToInt(size.x / 4.0f);
                for (int i = 0; i < dashes; i++)
                {
                    float x = -size.x * 0.5f + (i + 0.5f) * 4.0f;
                    CreateWorldSprite(seg.transform, $"Dash_{i}", new Vector3(x, 0f, 0f), new Vector3(1.8f, 0.22f, 1f), lineCol, 1);
                }
            }
            else
            {
                int dashes = Mathf.FloorToInt(size.y / 4.0f);
                for (int i = 0; i < dashes; i++)
                {
                    float y = -size.y * 0.5f + (i + 0.5f) * 4.0f;
                    CreateWorldSprite(seg.transform, $"Dash_{i}", new Vector3(0f, y, 0f), new Vector3(0.22f, 1.8f, 1f), lineCol, 1);
                }
            }
        }

        private static void CreateAllCurbs(Transform roads, Color curbCol)
        {
            GameObject curbsParent = FindOrCreateChild(roads, "Curbs_v9");

            void MakeCurb(string name, Vector3 pos, Vector2 size)
            {
                GameObject curb = CreateWorldSprite(curbsParent.transform, name, pos, new Vector3(size.x, size.y, 1f), curbCol, 3);
                AddCurbCollider(curb, size);
            }

            // 1. South Avenue Curbs (Y = -20) - North curb split cleanly around Safe Stop 1 bay (X=10..20)
            MakeCurb("Curb_SouthAve_Top_West", new Vector3(-17.5f, -16.23f, 0f), new Vector2(27.8f, 0.35f));
            MakeCurb("Curb_SouthAve_Top_East1", new Vector3(6.7f, -16.23f, 0f), new Vector2(6.2f, 0.35f));
            MakeCurb("Curb_SouthAve_Top_East2", new Vector3(25.8f, -16.23f, 0f), new Vector2(11.2f, 0.35f));

            MakeCurb("Curb_SouthAve_Bottom_West", new Vector3(-17.5f, -23.77f, 0f), new Vector2(27.8f, 0.35f));
            MakeCurb("Curb_SouthAve_Bottom_East", new Vector3(17.5f, -23.77f, 0f), new Vector2(27.8f, 0.35f));

            // 2. North Avenue Curbs (Y = 20)
            MakeCurb("Curb_NorthAve_Top_West", new Vector3(-17.5f, 23.77f, 0f), new Vector2(27.8f, 0.35f));
            MakeCurb("Curb_NorthAve_Top_East", new Vector3(17.5f, 23.77f, 0f), new Vector2(27.8f, 0.35f));

            // Bottom West NorthAve curbs between Curved Park Way merge and Central St / West Ave are built seamlessly in CreateCurvedConnector
            MakeCurb("Curb_NorthAve_Bottom_East", new Vector3(17.5f, 16.23f, 0f), new Vector2(27.8f, 0.35f));

            // 3. Central Street Curbs (X = 0)
            MakeCurb("Curb_CentralSt_Left_South", new Vector3(-3.77f, -10.0f, 0f), new Vector2(0.35f, 12.8f));
            MakeCurb("Curb_CentralSt_Right_South", new Vector3(3.77f, -10.0f, 0f), new Vector2(0.35f, 12.8f));
            MakeCurb("Curb_CentralSt_Left_North", new Vector3(-3.77f, 10.0f, 0f), new Vector2(0.35f, 12.8f));
            MakeCurb("Curb_CentralSt_Right_North", new Vector3(3.77f, 10.0f, 0f), new Vector2(0.35f, 12.8f));

            // 4. Side Road Curbs (Y = 0) - Top curb segments around Curved Park Way are built seamlessly in CreateCurvedConnector
            MakeCurb("Curb_SideRoad_Bottom", new Vector3(-17.5f, -3.77f, 0f), new Vector2(27.46f, 0.35f));

            // 5. West Avenue Curbs (X = -35) - Complete East & West curbs (split cleanly for Safe Stop 2 on West)
            MakeCurb("Curb_WestAve_West_South", new Vector3(-38.77f, -15.7f, 0f), new Vector2(0.35f, 1.4f));
            MakeCurb("Curb_WestAve_West_North", new Vector3(-38.77f, 5.7f, 0f), new Vector2(0.35f, 21.4f));
            MakeCurb("Curb_WestAve_East_South", new Vector3(-31.23f, -10.0f, 0f), new Vector2(0.35f, 12.46f));
            MakeCurb("Curb_WestAve_East_North_Clean", new Vector3(-31.23f, 10.0f, 0f), new Vector2(0.35f, 12.46f));

            // 6. East Boulevard Curbs (X = 35)
            MakeCurb("Curb_EastBlvd_Left", new Vector3(31.23f, 0f, 0f), new Vector2(0.35f, 32.8f));
            MakeCurb("Curb_EastBlvd_Right", new Vector3(38.77f, 0f, 0f), new Vector2(0.35f, 32.8f));

            // 7. Outer Corner Perimeter Curbs
            MakeCurb("Corner_SE_CurbS", new Vector3(35f, -23.78f, 0f), new Vector2(7.4f, 0.35f));
            MakeCurb("Corner_SE_CurbE", new Vector3(38.78f, -20f, 0f), new Vector2(0.35f, 7.4f));

            MakeCurb("Corner_NE_CurbN", new Vector3(35f, 23.78f, 0f), new Vector2(7.4f, 0.35f));
            MakeCurb("Corner_NE_CurbE", new Vector3(38.78f, 20f, 0f), new Vector2(0.35f, 7.4f));

            MakeCurb("Corner_SW_CurbS", new Vector3(-35f, -23.78f, 0f), new Vector2(7.4f, 0.35f));
            MakeCurb("Corner_SW_CurbW", new Vector3(-38.78f, -20f, 0f), new Vector2(0.35f, 7.4f));

            MakeCurb("Corner_NW_CurbN", new Vector3(-35f, 23.78f, 0f), new Vector2(7.4f, 0.35f));
            MakeCurb("Corner_NW_CurbW", new Vector3(-38.78f, 20f, 0f), new Vector2(0.35f, 7.4f));
        }

        private static void CreateCurvedConnector(Transform parent, Vector2 start, Vector2 end, float width, Color roadCol, Color curbCol, Color lineCol)
        {
            GameObject curveObj = FindOrCreateChild(parent, "Curved_Park_Way");
            curveObj.transform.position = Vector3.zero;

            int steps = 48;
            Vector2 p0 = start;                       // (-26, 0) perpendicular North from SideRoad
            Vector2 p1 = new Vector2(start.x, 12f);   // (-26, 12)
            Vector2 p2 = new Vector2(-18f, end.y - 2f);
            Vector2 p3 = end;                         // (-10, 20) tangent East into NorthAve
            float halfW = width * 0.5f;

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

            CreateCurvedStripMesh(curveObj.transform, "Asphalt", pts, norms, -halfW, halfW, roadCol, 0);

            // Clipped continuous Outer Curb (left side: y in [3.60..16.23]) & Inner Curb (right side: y >= 3.60)
            List<Vector2> outerCenter = new List<Vector2>();
            List<Vector2> outerNorm = new List<Vector2>();
            List<Vector2> innerCenter = new List<Vector2>();
            List<Vector2> innerNorm = new List<Vector2>();

            for (int i = 0; i <= steps; i++)
            {
                Vector2 outPt = pts[i] + norms[i] * (halfW + 0.175f);
                if (outPt.y >= 3.55f && outPt.y <= 16.28f)
                {
                    outerCenter.Add(pts[i]);
                    outerNorm.Add(norms[i]);
                }

                Vector2 inPt = pts[i] - norms[i] * (halfW + 0.175f);
                if (inPt.y >= 3.55f && inPt.y <= 16.45f)
                {
                    innerCenter.Add(pts[i]);
                    innerNorm.Add(norms[i]);
                }
            }

            if (outerCenter.Count >= 2)
            {
                GameObject outCurb = CreateCurvedStripMesh(curveObj.transform, "Curb_Outer", outerCenter.ToArray(), outerNorm.ToArray(), halfW, halfW + 0.35f, curbCol, 3);
                EdgeCollider2D ec = outCurb.AddComponent<EdgeCollider2D>();
                Vector2[] edgePts = new Vector2[outerCenter.Count];
                for (int i = 0; i < outerCenter.Count; i++) edgePts[i] = outerCenter[i] + outerNorm[i] * (halfW + 0.175f);
                ec.points = edgePts;

                // Connect WestAve East curb (-31.23) cleanly to OuterCurb top & bottom endpoints
                float bottomMeetX = edgePts[0].x;
                float topMeetX = edgePts[edgePts.Length - 1].x;
                if (bottomMeetX > -31.1f)
                {
                    float w = bottomMeetX - (-31.23f);
                    GameObject c = CreateWorldSprite(curveObj.transform, "Curb_SideRoad_Top_W", new Vector3(-31.23f + w * 0.5f, 3.77f, 0f), new Vector3(w, 0.35f, 1f), curbCol, 3);
                    AddCurbCollider(c, new Vector2(w, 0.35f));
                }
                if (topMeetX > -31.1f)
                {
                    float w = topMeetX - (-31.23f);
                    GameObject c = CreateWorldSprite(curveObj.transform, "Curb_NorthAve_Bottom_West_Clean", new Vector3(-31.23f + w * 0.5f, 16.23f, 0f), new Vector3(w, 0.35f, 1f), curbCol, 3);
                    AddCurbCollider(c, new Vector2(w, 0.35f));
                }
            }

            if (innerCenter.Count >= 2)
            {
                GameObject inCurb = CreateCurvedStripMesh(curveObj.transform, "Curb_Inner", innerCenter.ToArray(), innerNorm.ToArray(), -halfW - 0.35f, -halfW, curbCol, 3);
                EdgeCollider2D ec = inCurb.AddComponent<EdgeCollider2D>();
                Vector2[] edgePts = new Vector2[innerCenter.Count];
                for (int i = 0; i < innerCenter.Count; i++) edgePts[i] = innerCenter[i] - innerNorm[i] * (halfW + 0.175f);
                ec.points = edgePts;

                // Connect InnerCurb bottom endpoint to Central St (-3.77) and top endpoint (-10) to Central St (-3.77)
                float sideStart = edgePts[0].x;
                if (-3.77f - sideStart > 0.2f)
                {
                    float w = -3.77f - sideStart;
                    GameObject c = CreateWorldSprite(curveObj.transform, "Curb_SideRoad_Top_E", new Vector3(sideStart + w * 0.5f, 3.77f, 0f), new Vector3(w, 0.35f, 1f), curbCol, 3);
                    AddCurbCollider(c, new Vector2(w, 0.35f));
                }
                float northStart = edgePts[edgePts.Length - 1].x;
                if (-3.77f - northStart > 0.2f)
                {
                    float w = -3.77f - northStart;
                    GameObject c = CreateWorldSprite(curveObj.transform, "Curb_NorthAve_Bottom_West_Mid", new Vector3(northStart + w * 0.5f, 16.23f, 0f), new Vector3(w, 0.35f, 1f), curbCol, 3);
                    AddCurbCollider(c, new Vector2(w, 0.35f));
                }
            }

            // Smooth center dashes along the cubic spline (trimmed inside SideRoad y>2 and before NorthAve merge)
            float totalLen = 0f;
            float[] dists = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++)
            {
                totalLen += (pts[i] - pts[i - 1]).magnitude;
                dists[i] = totalLen;
            }
            for (float s = 2.5f; s <= totalLen - 2.0f; s += 3.6f)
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
                GameObject dash = CreateWorldSprite(curveObj.transform, $"CenterDash_{s:F1}", new Vector3(dPos.x, dPos.y, 0f), new Vector3(1.6f, 0.20f, 1f), lineCol, 1);
                dash.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);
            }
        }

        private static GameObject CreateCurvedStripMesh(Transform parent, string name, Vector2[] pts, Vector2[] norms, float offsetInner, float offsetOuter, Color col, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;

            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default") ?? Shader.Find("Sprites/Default");
            if (sh != null) mr.material = new Material(sh);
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

        #endregion



        #region Safe Stop Zones

        private static void CreateSafeStopZones(Transform env)

        {

            GameObject zones = FindOrCreateChild(env, "SafeStopZones");

            Color bayGreen = new Color(0.18f, 0.65f, 0.32f, 0.65f);

            Color borderGreen = new Color(0.12f, 0.85f, 0.36f, 0.95f);



            // Safe Stop Zone 1: Indian LHT Left/North pull-over on South Ave at (15, -14.2), size 10m x 4.2m

            GameObject zone1 = FindOrCreateChild(zones.transform, "SafeStopZone_1_SouthAve");

            zone1.transform.position = new Vector3(15f, -14.2f, 0f);



            BoxCollider2D col1 = GetOrAdd<BoxCollider2D>(zone1);

            col1.size = new Vector2(10f, 4.2f);

            col1.isTrigger = true;



            Level7SafeStopZone ss1 = GetOrAdd<Level7SafeStopZone>(zone1);

            SetField(ss1, "zoneName", "South Avenue Pull-Over Bay");



            // Bay paint

            GameObject bay1Visual = CreateWorldSprite(zone1.transform, "BayVisual", Vector3.zero, new Vector3(10f, 4.2f, 1f), bayGreen, 1);

            SetField(ss1, "bayRenderer", bay1Visual.GetComponent<SpriteRenderer>());



            // Markings & Sign

            CreateWorldSprite(zone1.transform, "BorderN", new Vector3(0f, 2.05f, 0f), new Vector3(10f, 0.25f, 1f), borderGreen, 2);

            CreateWorldSprite(zone1.transform, "BorderS", new Vector3(0f, -2.05f, 0f), new Vector3(10f, 0.25f, 1f), borderGreen, 2);

            CreateWorldSprite(zone1.transform, "BorderE", new Vector3(4.9f, 0f, 0f), new Vector3(0.25f, 4.2f, 1f), borderGreen, 2);

            CreateWorldSprite(zone1.transform, "BorderW", new Vector3(-4.9f, 0f, 0f), new Vector3(0.25f, 4.2f, 1f), borderGreen, 2);



            // Safe Stop Zone 2: Pull-over on West Ave at (-39.5, -10), size 4.2m x 10m

            GameObject zone2 = FindOrCreateChild(zones.transform, "SafeStopZone_2_WestAve");

            zone2.transform.position = new Vector3(-39.5f, -10f, 0f);



            BoxCollider2D col2 = GetOrAdd<BoxCollider2D>(zone2);

            col2.size = new Vector2(4.2f, 10f);

            col2.isTrigger = true;



            Level7SafeStopZone ss2 = GetOrAdd<Level7SafeStopZone>(zone2);

            SetField(ss2, "zoneName", "West Avenue Pull-Over Bay");



            GameObject bay2Visual = CreateWorldSprite(zone2.transform, "BayVisual", Vector3.zero, new Vector3(4.2f, 10f, 1f), bayGreen, 1);

            SetField(ss2, "bayRenderer", bay2Visual.GetComponent<SpriteRenderer>());



            CreateWorldSprite(zone2.transform, "BorderW", new Vector3(-2.05f, 0f, 0f), new Vector3(0.25f, 10f, 1f), borderGreen, 2);

            CreateWorldSprite(zone2.transform, "BorderE", new Vector3(2.05f, 0f, 0f), new Vector3(0.25f, 10f, 1f), borderGreen, 2);

            CreateWorldSprite(zone2.transform, "BorderN", new Vector3(0f, 4.9f, 0f), new Vector3(4.2f, 0.25f, 1f), borderGreen, 2);

            CreateWorldSprite(zone2.transform, "BorderS", new Vector3(0f, -4.9f, 0f), new Vector3(4.2f, 0.25f, 1f), borderGreen, 2);

        }

        #endregion



        #region Traffic Signals & Pedestrian Crossings

        private static void CreateTrafficLightsAndCrossings(Transform env)

        {

            GameObject container = FindOrCreateChild(env, "TrafficSignalsAndCrossings");



            // Signal 1 at Intersection 1: (-4.8, -16) Left driver side controlling South Ave / Central St

            CreateSignalPost(container.transform, "TrafficSignal_1", new Vector3(-4.8f, -16f, 0f), new Vector3(-1.8f, -16f, 0f));



            // Signal 2 at Intersection 2: (-4.8, 24) Left driver side controlling North Ave / Central St

            CreateSignalPost(container.transform, "TrafficSignal_2", new Vector3(-4.8f, 24f, 0f), new Vector3(-1.8f, 20f, 0f));



            // Zebra Crossing on Central Street at (0, -8)

            GameObject crossing = FindOrCreateChild(container.transform, "ZebraCrossing");

            crossing.transform.position = new Vector3(0f, -8f, 0f);



            Color stripeCol = new Color(0.95f, 0.95f, 0.95f, 0.92f);

            for (int i = -3; i <= 3; i++)

            {

                CreateWorldSprite(crossing.transform, $"Stripe_{i}", new Vector3(i * 0.95f, 0f, 0f), new Vector3(0.55f, 2.8f, 1f), stripeCol, 2);

            }



            // Stop lines (Indian LHT: NB left lane X=-1.8, SB left lane X=+1.8)

            CreateWorldSprite(crossing.transform, "StopLine_S", new Vector3(-1.8f, -1.8f, 0f), new Vector3(3.2f, 0.35f, 1f), Color.white, 2);

            CreateWorldSprite(crossing.transform, "StopLine_N", new Vector3(1.8f, 1.8f, 0f), new Vector3(3.2f, 0.35f, 1f), Color.white, 2);



            // Pedestrian object

            GameObject pedObj = FindOrCreateChild(container.transform, "Pedestrian_CentralSt");

            pedObj.transform.position = new Vector3(-4.5f, -8f, 0f);



            Level7Pedestrian ped = GetOrAdd<Level7Pedestrian>(pedObj);

            SetField(ped, "startPosition", new Vector3(-4.5f, -8f, 0f));

            SetField(ped, "targetPosition", new Vector3(4.5f, -8f, 0f));



            GameObject visualRoot = FindOrCreateChild(pedObj.transform, "Visual");

            SetField(ped, "visualRoot", visualRoot.transform);



            // Pedestrian body (shirt + head)

            CreateWorldSprite(visualRoot.transform, "Body", Vector3.zero, new Vector3(0.55f, 0.7f, 1f), new Color(0.22f, 0.55f, 0.85f, 1f), 8);

            CreateWorldSprite(visualRoot.transform, "Head", new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.45f, 1f), new Color(0.95f, 0.82f, 0.70f, 1f), 9, isCircle: true);

        }



        private static GameObject CreateSignalPost(Transform parent, string name, Vector3 pos, Vector3 stopLinePos)

        {

            GameObject post = FindOrCreateChild(parent, name);

            post.transform.position = pos;



            // Pole

            CreateWorldSprite(post.transform, "Pole", new Vector3(0f, -0.6f, 0f), new Vector3(0.18f, 1.2f, 1f), new Color(0.25f, 0.28f, 0.32f, 1f), 5);

            // Housing

            CreateWorldSprite(post.transform, "Housing", Vector3.zero, new Vector3(0.85f, 1.9f, 1f), new Color(0.12f, 0.14f, 0.16f, 1f), 6);



            // Red, Yellow, Green Lenses

            GameObject red = CreateWorldSprite(post.transform, "RedLens", new Vector3(0f, 0.55f, 0f), new Vector3(0.42f, 0.42f, 1f), Color.red, 7, isCircle: true);

            GameObject yellow = CreateWorldSprite(post.transform, "YellowLens", new Vector3(0f, 0f, 0f), new Vector3(0.42f, 0.42f, 1f), Color.yellow, 7, isCircle: true);

            GameObject green = CreateWorldSprite(post.transform, "GreenLens", new Vector3(0f, -0.55f, 0f), new Vector3(0.42f, 0.42f, 1f), Color.green, 7, isCircle: true);



            // Stop line detector

            GameObject stopObj = FindOrCreateChild(post.transform, "StopLineDetector");

            stopObj.transform.position = stopLinePos;



            Level7TrafficLight light = GetOrAdd<Level7TrafficLight>(post);

            SetField(light, "redLens", red.GetComponent<SpriteRenderer>());

            SetField(light, "yellowLens", yellow.GetComponent<SpriteRenderer>());

            SetField(light, "greenLens", green.GetComponent<SpriteRenderer>());

            SetField(light, "stopLineTransform", stopObj.transform);



            return post;

        }

        #endregion



        #region Player Car & Vehicles

        private static GameObject CreatePlayerCar(Transform env)

        {

            GameObject car = FindOrCreateChild(env, "PlayerCar");

            car.transform.position = new Vector3(-25f, -18.2f, 0f);

            car.transform.rotation = Quaternion.Euler(0f, 0f, -90f); // Facing East on South Ave

            car.tag = "Player";



            Sprite carSprite = LoadSprite(CarBlueTopDownPath);

            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(car);

            sr.sprite = carSprite;

            sr.sortingOrder = 10;

            car.transform.localScale = new Vector3(0.65f, 0.65f, 1f);



            Rigidbody2D rb = GetOrAdd<Rigidbody2D>(car);

            rb.gravityScale = 0f;

            rb.freezeRotation = true;

            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;



            BoxCollider2D col = GetOrAdd<BoxCollider2D>(car);

            col.size = new Vector2(1.6f, 3.2f);

            col.offset = Vector2.zero;



            Level7PlayerCar playerCar = GetOrAdd<Level7PlayerCar>(car);



            // Brake lights

            SpriteRenderer blL = CreateBrakeLight(car.transform, "Brake_L", new Vector3(-0.65f, -1.6f, 0f));

            SpriteRenderer blR = CreateBrakeLight(car.transform, "Brake_R", new Vector3(0.65f, -1.6f, 0f));

            SetField(playerCar, "brakeLights", new[] { blL, blR });



            GetOrAdd<TrafficTown2D.Player.CarIndicatorController>(car);



            return car;

        }



        private static SpriteRenderer CreateBrakeLight(Transform parent, string name, Vector3 pos)

        {

            GameObject bl = FindOrCreateChild(parent, name);

            bl.transform.localPosition = pos;

            bl.transform.localScale = new Vector3(0.35f, 0.35f, 1f);

            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(bl);

            sr.sprite = LoadSprite(WorldCircleSpritePath);

            sr.color = new Color(0.6f, 0.1f, 0.1f, 0.6f);

            sr.sortingOrder = 12;

            return sr;

        }



        private static void CreateTrafficAndAmbulance(Transform env, Level7PlayerCar player)

        {

            GameObject trafficRoot = FindOrCreateChild(env, "TrafficVehicles");



            // Ambient Car 1 on East Blvd (Indian LHT loop: NB X=33.2 -> SB X=36.8)

            GameObject car1 = FindOrCreateChild(trafficRoot.transform, "TrafficCar_1");

            car1.transform.position = new Vector3(33.2f, -18f, 0f);

            CreateWorldSprite(car1.transform, "Body", Vector3.zero, new Vector3(1.1f, 2.2f, 1f), new Color(0.85f, 0.35f, 0.25f, 1f), 8);

            Level7TrafficVehicle tv1 = GetOrAdd<Level7TrafficVehicle>(car1);

            tv1.SetWaypoints(new Vector3[] {

                new Vector3(33.2f, 18f, 0f),

                new Vector3(36.8f, 18f, 0f),

                new Vector3(36.8f, -18f, 0f),

                new Vector3(33.2f, -18f, 0f)

            }, loop: true);



            // Ambient Car 2 on North Ave (Indian LHT loop: WB Y=18.2 -> EB Y=21.8; Body matches transform.up forward axis)

            GameObject car2 = FindOrCreateChild(trafficRoot.transform, "TrafficCar_2");

            car2.transform.position = new Vector3(30f, 18.2f, 0f);

            CreateWorldSprite(car2.transform, "Body", Vector3.zero, new Vector3(1.1f, 2.2f, 1f), new Color(0.25f, 0.65f, 0.45f, 1f), 8);

            Level7TrafficVehicle tv2 = GetOrAdd<Level7TrafficVehicle>(car2);

            tv2.SetWaypoints(new Vector3[] {

                new Vector3(0f, 18.2f, 0f),

                new Vector3(0f, 21.8f, 0f),

                new Vector3(30f, 21.8f, 0f),

                new Vector3(30f, 18.2f, 0f)

            }, loop: true);



            // Ambulance (starts inactive, enabled in Mission 5; Indian LHT Southbound X=36.8)

            GameObject ambObj = FindOrCreateChild(trafficRoot.transform, "Ambulance");

            ambObj.transform.position = new Vector3(36.8f, 25f, 0f);



            CreateWorldSprite(ambObj.transform, "Body", Vector3.zero, new Vector3(1.3f, 2.6f, 1f), Color.white, 9);

            CreateWorldSprite(ambObj.transform, "StripeRed", Vector3.zero, new Vector3(1.35f, 0.5f, 1f), new Color(0.9f, 0.15f, 0.15f, 1f), 10);

            CreateWorldSprite(ambObj.transform, "CrossH", Vector3.zero, new Vector3(0.6f, 0.18f, 1f), Color.red, 11);

            CreateWorldSprite(ambObj.transform, "CrossV", Vector3.zero, new Vector3(0.18f, 0.6f, 1f), Color.red, 11);



            GameObject rStrobe = CreateWorldSprite(ambObj.transform, "RedStrobe", new Vector3(-0.35f, 0.8f, 0f), new Vector3(0.35f, 0.35f, 1f), Color.red, 12, isCircle: true);

            GameObject bStrobe = CreateWorldSprite(ambObj.transform, "BlueStrobe", new Vector3(0.35f, 0.8f, 0f), new Vector3(0.35f, 0.35f, 1f), Color.cyan, 12, isCircle: true);



            Level7Ambulance amb = GetOrAdd<Level7Ambulance>(ambObj);

            SetField(amb, "redStrobe", rStrobe.GetComponent<SpriteRenderer>());

            SetField(amb, "blueStrobe", bStrobe.GetComponent<SpriteRenderer>());

            ambObj.SetActive(false);

        }

        #endregion



        #region Destination Marker & Environment Props

        private static GameObject CreateDestinationMarker(Transform env)

        {

            GameObject dest = FindOrCreateChild(env, "DestinationMarker");

            dest.transform.position = new Vector3(25f, -20f, 0f);



            CreateWorldSprite(dest.transform, "HaloOuter", Vector3.zero, new Vector3(5.0f, 5.0f, 1f), new Color(0.18f, 0.72f, 0.95f, 0.45f), 4, isCircle: true);

            CreateWorldSprite(dest.transform, "HaloInner", Vector3.zero, new Vector3(2.8f, 2.8f, 1f), new Color(1f, 0.88f, 0.20f, 0.90f), 5, isCircle: true);

            GetOrAdd<Level7DestinationBeacon>(dest);



            return dest;

        }



        private static void CreateEnvironmentDecorations(Transform env)

        {

            GameObject dec = FindOrCreateChild(env, "CityParksAndDecorations");



            // Central Park Walking Paths & Fountain Plaza centered cleanly inside grassy park quad (-13.5, 9.5)
            Color pathCol = new Color(0.76f, 0.72f, 0.60f, 0.85f);

            CreateWorldSprite(dec.transform, "ParkPath_Main", new Vector3(-13.5f, 9.5f, 0f), new Vector3(14f, 1.8f, 1f), pathCol, -1);

            CreateWorldSprite(dec.transform, "ParkPath_Cross", new Vector3(-13.5f, 9.5f, 0f), new Vector3(1.8f, 9.5f, 1f), pathCol, -1);



            // Park Plaza Circle

            Color plazaCol = new Color(0.70f, 0.68f, 0.62f, 0.95f);

            CreateWorldSprite(dec.transform, "PlazaCircle", new Vector3(-13.5f, 9.5f, 0f), new Vector3(5.6f, 5.6f, 1f), plazaCol, 0, isCircle: true);

            CreateWorldSprite(dec.transform, "FountainRing", new Vector3(-13.5f, 9.5f, 0f), new Vector3(3.0f, 3.0f, 1f), new Color(0.20f, 0.60f, 0.85f, 0.90f), 1, isCircle: true);



            // South Park Plaza (between West Ave and Central St, south of Side Road)

            CreateWorldSprite(dec.transform, "SouthParkPath", new Vector3(-17.5f, -10f, 0f), new Vector3(18f, 1.8f, 1f), pathCol, -1);

            CreateWorldSprite(dec.transform, "SouthPlazaCircle", new Vector3(-17.5f, -10f, 0f), new Vector3(5f, 5f, 1f), plazaCol, 0, isCircle: true);



            // East Commercial Plazas (between Central St and East Blvd; south plaza trimmed clear of SafeStopZone 1 at Y=-14.2)

            CreateWorldSprite(dec.transform, "EastPlazaNorth", new Vector3(17.5f, 10f, 0f), new Vector3(16f, 10f, 1f), new Color(0.68f, 0.66f, 0.62f, 0.75f), -1);

            CreateWorldSprite(dec.transform, "EastPlazaSouth", new Vector3(17.5f, -8.5f, 0f), new Vector3(16f, 7.0f, 1f), new Color(0.68f, 0.66f, 0.62f, 0.75f), -1);



            // Park Trees placed strictly inside park grass verges (>= 1.8m clear of all curbs & Curved_Park_Way)
            Vector2[] treePositions = new Vector2[]
            {
                // North Park inner grass border (strictly inside X=[-20..-5.8], Y=[5.8..14.0])
                new Vector2(-6.0f, 6.0f), new Vector2(-6.0f, 13.8f), new Vector2(-19.5f, 6.0f),
                new Vector2(-41.5f, 12.0f), new Vector2(-41.5f, 22.0f),

                // South Park grove
                new Vector2(-26.0f, -6.0f), new Vector2(-25.5f, -14.0f), new Vector2(-11.0f, -6.0f), new Vector2(-11.0f, -14.0f),
                new Vector2(-26.0f, -10.0f), new Vector2(-8.5f, -10.0f),

                // East Avenue border trees (clear of SafeStopZone 1 at X=10..20, Y=-16.3..-12.1)
                new Vector2(8.0f, 14.0f), new Vector2(26.5f, 14.0f), new Vector2(8.0f, 6.0f), new Vector2(26.5f, 6.0f),
                new Vector2(8.0f, -6.0f), new Vector2(26.5f, -6.0f), new Vector2(7.5f, -12.5f), new Vector2(27.5f, -12.5f),

                // Outer perimeter boundary trees
                new Vector2(-28.0f, -26.5f), new Vector2(-15.0f, -26.5f), new Vector2(25.0f, -26.5f),
                new Vector2(41.5f, -10.0f), new Vector2(41.5f, 0.0f), new Vector2(41.5f, 10.0f),
                new Vector2(25.0f, 26.5f), new Vector2(15.0f, 26.5f), new Vector2(-6.5f, 26.5f), new Vector2(-25.0f, 26.5f)
            };



            for (int i = 0; i < treePositions.Length; i++)

            {

                Vector2 pos = treePositions[i];

                GameObject tree = FindOrCreateChild(dec.transform, $"Tree_{i}");

                tree.transform.position = (Vector3)pos;

                CreateWorldSprite(tree.transform, "Shadow", new Vector3(0.2f, -0.2f, 0f), new Vector3(2.6f, 2.6f, 1f), new Color(0f, 0f, 0f, 0.22f), 5, isCircle: true);

                CreateWorldSprite(tree.transform, "Canopy", Vector3.zero, new Vector3(2.5f, 2.5f, 1f), new Color(0.18f, 0.52f, 0.22f, 1f), 6, isCircle: true);

                CreateWorldSprite(tree.transform, "Core", new Vector3(-0.2f, 0.2f, 0f), new Vector3(1.5f, 1.5f, 1f), new Color(0.25f, 0.65f, 0.28f, 1f), 7, isCircle: true);

            }



            // Distant Skyline Buildings (positioned far outside the road network perimeter, never blocking driving view)

            CreateSkylineBuilding(dec.transform, "Skyline_North_1", new Vector3(-15f, 35f, 0f), new Vector2(22f, 10f), new Color(0.38f, 0.42f, 0.48f, 1f));

            CreateSkylineBuilding(dec.transform, "Skyline_North_2", new Vector3(15f, 35f, 0f), new Vector2(24f, 10f), new Color(0.42f, 0.45f, 0.52f, 1f));

            CreateSkylineBuilding(dec.transform, "Skyline_South_1", new Vector3(-15f, -35f, 0f), new Vector2(22f, 10f), new Color(0.40f, 0.44f, 0.50f, 1f));

            CreateSkylineBuilding(dec.transform, "Skyline_South_2", new Vector3(15f, -35f, 0f), new Vector2(24f, 10f), new Color(0.38f, 0.40f, 0.46f, 1f));

            CreateSkylineBuilding(dec.transform, "Skyline_East_1", new Vector3(52f, 0f, 0f), new Vector2(12f, 30f), new Color(0.35f, 0.38f, 0.44f, 1f));

            CreateSkylineBuilding(dec.transform, "Skyline_West_1", new Vector3(-52f, 0f, 0f), new Vector2(12f, 30f), new Color(0.35f, 0.38f, 0.44f, 1f));

        }



        private static void CreateSkylineBuilding(Transform parent, string name, Vector3 pos, Vector2 size, Color color)

        {

            GameObject bldg = FindOrCreateChild(parent, name);

            bldg.transform.position = pos;

            CreateWorldSprite(bldg.transform, "Roof", Vector3.zero, new Vector3(size.x, size.y, 1f), color, 4);

            CreateWorldSprite(bldg.transform, "Trim", Vector3.zero, new Vector3(size.x + 0.5f, size.y + 0.5f, 1f), new Color(0.24f, 0.26f, 0.30f, 1f), 3);

        }

        #endregion



        #region UI Construction

        private static Level7UIController CreateUIHierarchy(Level7PlayerCar playerCar)

        {

            GameObject canvasObj = FindOrCreate("Level7_Canvas");

            Canvas canvas = GetOrAdd<Canvas>(canvasObj);

            canvas.renderMode = RenderMode.ScreenSpaceOverlay;



            CanvasScaler scaler = GetOrAdd<CanvasScaler>(canvasObj);

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

            scaler.referenceResolution = new Vector2(1280, 720);

            scaler.matchWidthOrHeight = 0.5f;



            GetOrAdd<GraphicRaycaster>(canvasObj);



            // Clean legacy children to guarantee fresh sticker build

            for (int i = canvasObj.transform.childCount - 1; i >= 0; i--)

            {

                UnityEngine.Object.DestroyImmediate(canvasObj.transform.GetChild(i).gameObject);

            }



            Sprite cardSpr = StickerAssetFactory.GetCard();

            Sprite cardShadowSpr = StickerAssetFactory.GetCardShadow();

            Sprite pillSpr = StickerAssetFactory.GetPill();

            Sprite pillShadowSpr = StickerAssetFactory.GetButtonShadow();

            Sprite btnPrimarySpr = StickerAssetFactory.GetButtonPrimary();

            Sprite btnSecondarySpr = StickerAssetFactory.GetButtonSecondary();

            Sprite btnShadowSpr = StickerAssetFactory.GetButtonShadow();

            Sprite circleSpr = StickerAssetFactory.GetCircle();

            Sprite circleShadowSpr = StickerAssetFactory.GetCircleShadow();

            Sprite trackSpr = StickerAssetFactory.GetProgressTrack();

            Sprite fillSpr = StickerAssetFactory.GetProgressFill();

            Sprite keycapSpr = StickerAssetFactory.GetKeyCap();



            // 1. Compact Mission Card (Top-Left, max-width 292px <= 300px)
            GameObject mShadow = CreateUIPanel(canvasObj.transform, "MissionCard_Shadow", new Vector2(0f, 1f), new Vector2(16f, -20f), new Vector2(292f, 122f), ThemeColors.LightCardShadow);
            mShadow.GetComponent<Image>().sprite = cardShadowSpr;
            mShadow.GetComponent<Image>().raycastTarget = false;

            GameObject missionCard = CreateUIPanel(canvasObj.transform, "MissionCard", new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(292f, 122f), ThemeColors.LightCardCream);
            missionCard.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(missionCard, ThemeColors.SkyBlue);

            // Mission Badge Pill
            GameObject mBadgeObj = CreateUIPanel(missionCard.transform, "BadgePill", new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(114f, 20f), ThemeColors.LightLavender);
            mBadgeObj.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(mBadgeObj, ThemeColors.LightLavenderBorder);
            TMP_Text mNum = CreateUIText(mBadgeObj.transform, "MissionNumber", "MISSION 1 / 5", 10.5f, TextAlignmentOptions.Center, new Vector2(108f, 18f), Vector2.zero, new Vector2(0.5f, 0.5f));
            mNum.color = ThemeColors.LightTextViolet;
            mNum.fontStyle = FontStyles.Bold;

            TMP_Text mTitle = CreateUIText(missionCard.transform, "MissionTitle", "LEARN TO IGNORE", 14.5f, TextAlignmentOptions.Left, new Vector2(268f, 20f), new Vector2(12f, -34f), new Vector2(0f, 1f));
            mTitle.fontStyle = FontStyles.Bold;
            mTitle.color = ThemeColors.LightTextInk;

            TMP_Text mObj = CreateUIText(missionCard.transform, "MissionObjective", "Drive to South Avenue Depot. Ignore phone alerts.", 11.5f, TextAlignmentOptions.Left, new Vector2(268f, 54f), new Vector2(12f, -58f), new Vector2(0f, 1f));
            mObj.color = ThemeColors.LightTextInk;

            // 2. Slim Score & Focus Strip (Top-Right beside Pause button)
            GameObject sShadow = CreateUIPanel(canvasObj.transform, "ScoreFocusCard_Shadow", new Vector2(1f, 1f), new Vector2(-72f, -20f), new Vector2(258f, 48f), ThemeColors.LightCardShadow);
            sShadow.GetComponent<Image>().sprite = cardShadowSpr;
            sShadow.GetComponent<Image>().raycastTarget = false;

            GameObject scoreCard = CreateUIPanel(canvasObj.transform, "ScoreFocusCard", new Vector2(1f, 1f), new Vector2(-72f, -16f), new Vector2(258f, 48f), ThemeColors.LightCardCream);
            scoreCard.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(scoreCard, ThemeColors.LightLavenderBorder);

            TMP_Text sVal = CreateUIText(scoreCard.transform, "ScoreText", "SCORE: 100", 12.5f, TextAlignmentOptions.Left, new Vector2(90f, 18f), new Vector2(10f, -6f), new Vector2(0f, 1f));
            sVal.fontStyle = FontStyles.Bold;
            sVal.color = ThemeColors.LightTextInk;

            TMP_Text sfVal = CreateUIText(scoreCard.transform, "SafetyText", "SAFETY: 100%", 9.5f, TextAlignmentOptions.Left, new Vector2(90f, 14f), new Vector2(10f, -26f), new Vector2(0f, 1f));
            sfVal.fontStyle = FontStyles.Bold;
            sfVal.color = ThemeColors.LightTextMuted;

            TMP_Text fcVal = CreateUIText(scoreCard.transform, "FocusText", "FOCUS: 100%", 9.5f, TextAlignmentOptions.Left, new Vector2(88f, 14f), new Vector2(106f, -6f), new Vector2(0f, 1f));
            fcVal.fontStyle = FontStyles.Bold;
            fcVal.color = ThemeColors.LightTextMuted;

            // Focus meter bar (Elevated Slate track, Emerald fill)
            GameObject focusBarBg = CreateUIPanel(scoreCard.transform, "FocusBarBg", new Vector2(0f, 1f), new Vector2(106f, -24f), new Vector2(140f, 9f), ThemeColors.LightSkyMist);
            focusBarBg.GetComponent<Image>().sprite = trackSpr;

            GameObject focusFillObj = FindOrCreateChild(focusBarBg.transform, "Fill");
            SetFullScreen(GetOrAdd<RectTransform>(focusFillObj));
            Image fcFill = GetOrAdd<Image>(focusFillObj);
            fcFill.sprite = fillSpr;
            fcFill.color = ThemeColors.Emerald;
            fcFill.type = Image.Type.Filled;
            fcFill.fillMethod = Image.FillMethod.Horizontal;

            TMP_Text ignVal = CreateUIText(scoreCard.transform, "IgnoredCounter", "Ignored: 0", 9f, TextAlignmentOptions.Left, new Vector2(72f, 12f), new Vector2(106f, -34f), new Vector2(0f, 1f));
            ignVal.fontStyle = FontStyles.Bold;
            ignVal.color = ThemeColors.Emerald;

            TMP_Text unsVal = CreateUIText(scoreCard.transform, "UnsafeCounter", "Unsafe: 0", 9f, TextAlignmentOptions.Right, new Vector2(68f, 12f), new Vector2(-12f, -34f), new Vector2(1f, 1f));
            unsVal.fontStyle = FontStyles.Bold;
            unsVal.color = ThemeColors.Crimson;

            // Pause IconButton at Top-Right corner
            GameObject pauseBtn = new GameObject("PauseButton", typeof(RectTransform));
            pauseBtn.transform.SetParent(canvasObj.transform, false);
            RectTransform pbRt = pauseBtn.GetComponent<RectTransform>();
            pbRt.anchorMin = new Vector2(1f, 1f);
            pbRt.anchorMax = new Vector2(1f, 1f);
            pbRt.pivot = new Vector2(1f, 1f);
            pbRt.anchoredPosition = new Vector2(-16f, -16f);
            pbRt.sizeDelta = new Vector2(48f, 48f);

            GameObject pbShadow = new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            pbShadow.transform.SetParent(pauseBtn.transform, false);
            StickerHUDHelper.SetRect(pbShadow.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(48f, 48f));
            Image pbsImg = pbShadow.GetComponent<Image>();
            pbsImg.sprite = circleShadowSpr;
            pbsImg.color = ThemeColors.LightCardShadow;
            pbsImg.raycastTarget = false;

            GameObject pbFace = new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(Button), typeof(StickerButton));
            pbFace.transform.SetParent(pauseBtn.transform, false);
            StickerHUDHelper.SetRect(pbFace.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            Image pbfImg = pbFace.GetComponent<Image>();
            pbfImg.sprite = circleSpr;
            pbfImg.color = ThemeColors.LightCardCream;
            pbfImg.raycastTarget = true;
            StickerAssetFactory.ApplyCircleOutline(pbFace, ThemeColors.SkyBlue);

            TMP_Text pbIcon = CreateUIText(pbFace.transform, "Icon", "||", 18f, TextAlignmentOptions.Center, new Vector2(48f, 48f), Vector2.zero, new Vector2(0.5f, 0.5f));
            pbIcon.fontStyle = FontStyles.Bold;
            pbIcon.color = ThemeColors.LightTextInk;



            StickerButton pbSticker = pbFace.GetComponent<StickerButton>();

            pbSticker.Configure(pbShadow.GetComponent<RectTransform>(), pbFace.GetComponent<RectTransform>(), 5f);



            Button pbBtn = pbFace.GetComponent<Button>();

            pbBtn.onClick.AddListener(() =>

            {

                Time.timeScale = Time.timeScale > 0.01f ? 0f : 1f;

            });



            // 3. Hidden Safe Stop Banner placeholder (routed into single FeedbackToast)
            GameObject safeStopBanner = CreateUIPanel(canvasObj.transform, "SafeStopBanner", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(460f, 44f), ThemeColors.LightMint);
            safeStopBanner.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(safeStopBanner, ThemeColors.Emerald);
            TMP_Text safeStopTxt = CreateUIText(safeStopBanner.transform, "Label", "[SAFE BAY] VEHICLE IN BAY", 14f, TextAlignmentOptions.Center, new Vector2(436f, 32f), Vector2.zero, new Vector2(0.5f, 0.5f));
            safeStopTxt.fontStyle = FontStyles.Bold;
            safeStopTxt.color = ThemeColors.LightTextPositive;
            safeStopBanner.SetActive(false);

            // 4. Single Unified Feedback Toast (Top-Center)
            GameObject feedbackBanner = CreateUIPanel(canvasObj.transform, "FeedbackToast", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(460f, 44f), ThemeColors.LightSkyMist);
            feedbackBanner.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(feedbackBanner, ThemeColors.SkyBlue);
            Image feedbackBg = feedbackBanner.GetComponent<Image>();
            TMP_Text feedbackTxt = CreateUIText(feedbackBanner.transform, "Label", "", 14f, TextAlignmentOptions.Center, new Vector2(436f, 34f), Vector2.zero, new Vector2(0.5f, 0.5f));
            feedbackTxt.fontStyle = FontStyles.Bold;
            feedbackTxt.color = ThemeColors.LightTextInk;
            feedbackBanner.SetActive(false);

            // 5. Standardized KeyCap Hints Bar (Bottom-Center, y = 10px)
            StickerHUDHelper.EnsureKeyCapHints(canvasObj.transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake")
            });

            // 6. Compact Mini-Map (Bottom-Right: 150x110 px Deep Slate Navy #16213E)
            GameObject mapShadow = CreateUIPanel(canvasObj.transform, "MiniMapPanel_Shadow", new Vector2(1f, 0f), new Vector2(-16f, 12f), new Vector2(150f, 110f), ThemeColors.LightCardShadow);
            mapShadow.GetComponent<Image>().sprite = cardShadowSpr;
            mapShadow.GetComponent<Image>().raycastTarget = false;

            GameObject mapObj = CreateUIPanel(canvasObj.transform, "MiniMapPanel", new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(150f, 110f), ThemeColors.LightMinimapBg);
            mapObj.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(mapObj, ThemeColors.SkyBlue);
            mapObj.AddComponent<RectMask2D>();

            Level7MiniMapController miniMap = mapObj.AddComponent<Level7MiniMapController>();
            SetField(miniMap, "mapRect", mapObj.GetComponent<RectTransform>());
            SetField(miniMap, "playerCar", playerCar);
            miniMap.EnsureHierarchyAndBlips();
            miniMap.BuildRoadsGraphic();


            // 7. Compact Distraction Card (Right grass margin above 150x110 minimap, max-width <= 260px)
            GameObject distCard = CreateUIPanel(canvasObj.transform, "DistractionCard", new Vector2(1f, 0f), new Vector2(-16f, 138f), new Vector2(256f, 152f), ThemeColors.LightCardCream);
            Image distCardImg = distCard.GetComponent<Image>();
            distCardImg.sprite = cardSpr;
            distCardImg.type = Image.Type.Sliced;
            StickerAssetFactory.ApplyCardOutline(distCard, ThemeColors.SkyBlue);
            Shadow distCardShadow = GetOrAdd<Shadow>(distCard);
            distCardShadow.effectColor = ThemeColors.LightCardShadow;
            distCardShadow.effectDistance = new Vector2(-4f, -6f);

            Level7DistractionUI distUI = distCard.AddComponent<Level7DistractionUI>();

            // Padded internal container keeping countdown, header pill, message, and buttons strictly inside card borders
            GameObject contentObj = FindOrCreateChild(distCard.transform, "Content");
            RectTransform contentRt = GetOrAdd<RectTransform>(contentObj);
            SetFullScreen(contentRt);
            VerticalLayoutGroup contentLayout = GetOrAdd<VerticalLayoutGroup>(contentObj);
            contentLayout.padding = new RectOffset(12, 12, 10, 10);
            contentLayout.spacing = 6f;
            contentLayout.childAlignment = TextAnchor.UpperLeft;
            contentLayout.childControlWidth = true;
            contentLayout.childControlHeight = true;
            contentLayout.childForceExpandWidth = true;
            contentLayout.childForceExpandHeight = false;

            // Countdown bar along top inside padded content
            GameObject timerBar = CreateUIPanel(contentObj.transform, "CountdownBar", new Vector2(0f, 1f), Vector2.zero, new Vector2(232f, 4f), ThemeColors.Amber);
            LayoutElement timerLe = GetOrAdd<LayoutElement>(timerBar);
            timerLe.minHeight = 4f;
            timerLe.preferredHeight = 4f;
            timerLe.flexibleHeight = 0f;
            Image timerBarImg = timerBar.GetComponent<Image>();
            timerBarImg.sprite = fillSpr;
            timerBarImg.type = Image.Type.Filled;
            timerBarImg.fillMethod = Image.FillMethod.Horizontal;

            // Colored pill header
            GameObject dPill = CreateUIPanel(contentObj.transform, "Pill", new Vector2(0f, 1f), Vector2.zero, new Vector2(232f, 24f), ThemeColors.LightLavender);
            LayoutElement pillLe = GetOrAdd<LayoutElement>(dPill);
            pillLe.minHeight = 24f;
            pillLe.preferredHeight = 24f;
            pillLe.flexibleHeight = 0f;
            Image dPillImg = dPill.GetComponent<Image>();
            dPillImg.sprite = pillSpr;
            dPillImg.type = Image.Type.Sliced;
            StickerAssetFactory.ApplyPillOutline(dPill, ThemeColors.LightLavenderBorder);

            TMP_Text dTitle = CreateUIText(dPill.transform, "Title", "[MESSAGE] NEW TEXT", 10.5f, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            RectTransform dTitleRt = dTitle.GetComponent<RectTransform>();
            SetFullScreen(dTitleRt);
            dTitleRt.offsetMin = new Vector2(8f, 2f);
            dTitleRt.offsetMax = new Vector2(-8f, -2f);
            dTitle.fontStyle = FontStyles.Bold;
            dTitle.color = ThemeColors.LightTextViolet;
            dTitle.enableAutoSizing = true;
            dTitle.fontSizeMin = 8.5f;
            dTitle.fontSizeMax = 11.5f;

            // Body text strictly inside padded card container
            TMP_Text dMsg = CreateUIText(contentObj.transform, "Message", "\"Hey! Are you on your way?\"", 11.5f, TextAlignmentOptions.TopLeft, new Vector2(232f, 44f), Vector2.zero, new Vector2(0f, 1f));
            LayoutElement msgLe = GetOrAdd<LayoutElement>(dMsg.gameObject);
            msgLe.minHeight = 36f;
            msgLe.preferredHeight = 44f;
            msgLe.flexibleHeight = 1f;
            dMsg.fontStyle = FontStyles.Bold;
            dMsg.color = ThemeColors.LightTextInk;
            dMsg.textWrappingMode = TextWrappingModes.Normal;
            dMsg.overflowMode = TextOverflowModes.Ellipsis;
            dMsg.margin = new Vector4(2f, 2f, 2f, 2f);

            // Action & Ignore Sticker Buttons row
            GameObject buttonRow = FindOrCreateChild(contentObj.transform, "ButtonRow");
            GetOrAdd<RectTransform>(buttonRow);
            LayoutElement rowLe = GetOrAdd<LayoutElement>(buttonRow);
            rowLe.minHeight = 32f;
            rowLe.preferredHeight = 32f;
            rowLe.flexibleHeight = 0f;
            HorizontalLayoutGroup rowLayout = GetOrAdd<HorizontalLayoutGroup>(buttonRow);
            rowLayout.padding = new RectOffset(0, 0, 0, 0);
            rowLayout.spacing = 8f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandWidth = true;
            rowLayout.childForceExpandHeight = true;

            GameObject actBtnObj = CreateUIButton(buttonRow.transform, "ActionButton", "OPEN", new Vector2(0f, 0f), Vector2.zero, new Vector2(108f, 32f), ThemeColors.LightCoral);
            LayoutElement actLe = GetOrAdd<LayoutElement>(actBtnObj);
            actLe.minHeight = 32f;
            actLe.preferredHeight = 32f;
            actLe.flexibleHeight = 0f;
            actLe.flexibleWidth = 1f;
            Image actImg = actBtnObj.GetComponent<Image>();
            actImg.sprite = pillSpr;
            actImg.type = Image.Type.Sliced;
            StickerAssetFactory.ApplyPillOutline(actBtnObj, ThemeColors.Crimson);
            TMP_Text actTxt = actBtnObj.GetComponentInChildren<TMP_Text>();
            actTxt.color = ThemeColors.LightTextDanger;
            actTxt.fontStyle = FontStyles.Bold;
            actTxt.fontSize = 11f;

            GameObject ignBtnObj = CreateUIButton(buttonRow.transform, "IgnoreButton", "IGNORE", new Vector2(1f, 0f), Vector2.zero, new Vector2(108f, 32f), ThemeColors.LightMint);
            LayoutElement ignLe = GetOrAdd<LayoutElement>(ignBtnObj);
            ignLe.minHeight = 32f;
            ignLe.preferredHeight = 32f;
            ignLe.flexibleHeight = 0f;
            ignLe.flexibleWidth = 1f;
            Image ignImg = ignBtnObj.GetComponent<Image>();
            ignImg.sprite = pillSpr;
            ignImg.type = Image.Type.Sliced;
            StickerAssetFactory.ApplyPillOutline(ignBtnObj, ThemeColors.Emerald);
            TMP_Text ignTxt = ignBtnObj.GetComponentInChildren<TMP_Text>();
            ignTxt.color = ThemeColors.LightTextPositive;
            ignTxt.fontStyle = FontStyles.Bold;
            ignTxt.fontSize = 11f;

            SetField(distUI, "canvasGroup", GetOrAdd<CanvasGroup>(distCard));
            SetField(distUI, "cardRect", distCard.GetComponent<RectTransform>());
            SetField(distUI, "titleText", dTitle);
            SetField(distUI, "messageText", dMsg);
            SetField(distUI, "actionButton", actBtnObj.GetComponent<Button>());
            SetField(distUI, "actionButtonText", actTxt);
            SetField(distUI, "ignoreButton", ignBtnObj.GetComponent<Button>());
            SetField(distUI, "ignoreButtonText", ignTxt);
            SetField(distUI, "countdownBar", timerBarImg);
            SetField(distUI, "shownOffset", new Vector2(-16f, 138f));
            SetField(distUI, "hiddenOffset", new Vector2(300f, 138f));
            distUI.WireButtons();



            // 8. Completion Modal (Centered overlay)

            GameObject overlayObj = FindOrCreateChild(canvasObj.transform, "CompletionOverlay");

            RectTransform overlayRt = GetOrAdd<RectTransform>(overlayObj);

            SetFullScreen(overlayRt);

            Image overlayImg = GetOrAdd<Image>(overlayObj);

            overlayImg.color = ThemeColors.LightModalBackdrop;
            overlayImg.raycastTarget = true;

            GameObject modalShadow = CreateUIPanel(overlayObj.transform, "ModalCard_Shadow", new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(640f, 560f), ThemeColors.LightCardShadow);
            modalShadow.GetComponent<Image>().sprite = cardShadowSpr;
            modalShadow.GetComponent<Image>().raycastTarget = false;

            GameObject modalObj = CreateUIPanel(overlayObj.transform, "ModalCard", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 560f), ThemeColors.LightCardCream);
            modalObj.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(modalObj, ThemeColors.MenuRoseOutline);
            Level7CompletionModal modal = overlayObj.AddComponent<Level7CompletionModal>();

            TMP_Text cTitle = CreateUIText(modalObj.transform, "Title", "LEVEL 7 COMPLETED!", 30f, TextAlignmentOptions.Center, new Vector2(600f, 40f), new Vector2(0f, -22f), new Vector2(0.5f, 1f));
            cTitle.fontStyle = FontStyles.Bold;
            cTitle.color = ThemeColors.LightTextInk;

            GameObject subPill = CreateUIPanel(modalObj.transform, "SubPill", new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(380f, 32f), ThemeColors.LightLavender);
            subPill.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(subPill, ThemeColors.LightLavenderBorder);
            TMP_Text cSub = CreateUIText(subPill.transform, "Subtitle", "DISTRACTED DRIVING CHALLENGE", 14f, TextAlignmentOptions.Center, new Vector2(360f, 26f), Vector2.zero, new Vector2(0.5f, 0.5f));
            cSub.fontStyle = FontStyles.Bold;
            cSub.color = ThemeColors.LightTextViolet;

            // Elevated Pastel Sky Star & Score Card
            GameObject innerCard = CreateUIPanel(modalObj.transform, "InnerCard", new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(580f, 110f), ThemeColors.LightSkyMist);
            innerCard.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(innerCard, ThemeColors.SkyBlue);

            TMP_Text cStars = CreateUIText(innerCard.transform, "Stars", "*** 3 / 3 STARS ***", 30f, TextAlignmentOptions.Center, new Vector2(540f, 40f), new Vector2(0f, -10f), new Vector2(0.5f, 1f));
            cStars.fontStyle = FontStyles.Bold;
            cStars.color = ThemeColors.Amber;

            TMP_Text cScore = CreateUIText(innerCard.transform, "ScoreVal", "FINAL SCORE: 500", 24f, TextAlignmentOptions.Center, new Vector2(540f, 36f), new Vector2(0f, -55f), new Vector2(0.5f, 1f));
            cScore.fontStyle = FontStyles.Bold;
            cScore.color = ThemeColors.LightTextInk;

            // Stats grid in high-contrast typography
            TMP_Text cSafety = CreateUIText(modalObj.transform, "SafetyVal", "95%", 20f, TextAlignmentOptions.Center, new Vector2(170f, 26f), new Vector2(-180f, -228f), new Vector2(0.5f, 1f));
            cSafety.fontStyle = FontStyles.Bold;
            cSafety.color = ThemeColors.LightTextInk;
            CreateUIText(modalObj.transform, "SafetyLbl", "Safety Score", 13f, TextAlignmentOptions.Center, new Vector2(170f, 18f), new Vector2(-180f, -252f), new Vector2(0.5f, 1f)).color = ThemeColors.LightTextMuted;

            TMP_Text cFocus = CreateUIText(modalObj.transform, "FocusValue", "92%", 20f, TextAlignmentOptions.Center, new Vector2(170f, 26f), new Vector2(0f, -228f), new Vector2(0.5f, 1f));
            cFocus.fontStyle = FontStyles.Bold;
            cFocus.color = ThemeColors.LightTextInk;
            CreateUIText(modalObj.transform, "FocusLbl", "Focus Rating", 13f, TextAlignmentOptions.Center, new Vector2(170f, 18f), new Vector2(0f, -252f), new Vector2(0.5f, 1f)).color = ThemeColors.LightTextMuted;

            TMP_Text cIgnored = CreateUIText(modalObj.transform, "IgnoredVal", "10", 20f, TextAlignmentOptions.Center, new Vector2(170f, 26f), new Vector2(180f, -228f), new Vector2(0.5f, 1f));
            cIgnored.fontStyle = FontStyles.Bold;
            cIgnored.color = ThemeColors.LightTextInk;
            CreateUIText(modalObj.transform, "IgnoredLbl", "Ignored Alerts", 13f, TextAlignmentOptions.Center, new Vector2(170f, 18f), new Vector2(180f, -252f), new Vector2(0.5f, 1f)).color = ThemeColors.LightTextMuted;

            TMP_Text cUnsafe = CreateUIText(modalObj.transform, "UnsafeVal", "0", 20f, TextAlignmentOptions.Center, new Vector2(170f, 26f), new Vector2(-110f, -282f), new Vector2(0.5f, 1f));
            cUnsafe.fontStyle = FontStyles.Bold;
            cUnsafe.color = ThemeColors.LightTextDanger;
            CreateUIText(modalObj.transform, "UnsafeLbl", "Unsafe Alerts", 13f, TextAlignmentOptions.Center, new Vector2(170f, 18f), new Vector2(-110f, -306f), new Vector2(0.5f, 1f)).color = ThemeColors.LightTextMuted;

            TMP_Text cSafeStops = CreateUIText(modalObj.transform, "SafeStopsVal", "2", 20f, TextAlignmentOptions.Center, new Vector2(170f, 26f), new Vector2(110f, -282f), new Vector2(0.5f, 1f));
            cSafeStops.fontStyle = FontStyles.Bold;
            cSafeStops.color = ThemeColors.LightTextPositive;
            CreateUIText(modalObj.transform, "SafeStopsLbl", "Safe Bay Stops", 13f, TextAlignmentOptions.Center, new Vector2(170f, 18f), new Vector2(110f, -306f), new Vector2(0.5f, 1f)).color = ThemeColors.LightTextMuted;

            // Educational box (Light Sky Mist Card)
            GameObject eduBox = CreateUIPanel(modalObj.transform, "EduBox", new Vector2(0.5f, 1f), new Vector2(0f, -338f), new Vector2(580f, 72f), ThemeColors.LightSkyMist);
            eduBox.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(eduBox, ThemeColors.SkyBlue);
            TMP_Text cEdu = CreateUIText(eduBox.transform, "EduText", "<b>ROAD FIRST.</b>\nYour attention belongs on the road. If a distraction needs your attention, pull over somewhere safe before interacting with it.", 14f, TextAlignmentOptions.Center, new Vector2(550f, 60f), Vector2.zero, new Vector2(0.5f, 0.5f));
            cEdu.color = ThemeColors.LightTextInk;

            // Buttons: Stacked Primary & Secondary
            GameObject nextBtn = CreateUIButton(modalObj.transform, "NextBtn", "NEXT LEVEL", new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(300f, 54f), ThemeColors.LightPrimaryLavender);
            nextBtn.GetComponent<Image>().sprite = btnPrimarySpr;
            StickerAssetFactory.ApplyButtonOutline(nextBtn, ThemeColors.LightLavenderBorder, true);
            TMP_Text nextTxt = nextBtn.GetComponentInChildren<TMP_Text>();
            nextTxt.color = ThemeColors.LightTextViolet;
            nextTxt.fontStyle = FontStyles.Bold;

            GameObject retryBtn = CreateUIButton(modalObj.transform, "PlayAgainBtn", "PLAY AGAIN", new Vector2(0.5f, 0f), new Vector2(-140f, 32f), new Vector2(230f, 50f), ThemeColors.LightSkyMist);
            retryBtn.GetComponent<Image>().sprite = btnSecondarySpr;
            StickerAssetFactory.ApplyButtonOutline(retryBtn, ThemeColors.SkyBlue, false);
            TMP_Text retryTxt = retryBtn.GetComponentInChildren<TMP_Text>();
            retryTxt.color = ThemeColors.LightTextInk;
            retryTxt.fontStyle = FontStyles.Bold;

            GameObject menuBtn = CreateUIButton(modalObj.transform, "MenuBtn", "MAIN MENU", new Vector2(0.5f, 0f), new Vector2(140f, 32f), new Vector2(230f, 50f), ThemeColors.LightSkyMist);
            menuBtn.GetComponent<Image>().sprite = btnSecondarySpr;
            StickerAssetFactory.ApplyButtonOutline(menuBtn, ThemeColors.SkyBlue, false);
            TMP_Text menuTxt = menuBtn.GetComponentInChildren<TMP_Text>();
            menuTxt.color = ThemeColors.LightTextInk;
            menuTxt.fontStyle = FontStyles.Bold;

            SetField(modal, "canvasGroup", GetOrAdd<CanvasGroup>(overlayObj));
            SetField(modal, "titleText", cTitle);
            SetField(modal, "subtitleText", cSub);
            SetField(modal, "starsText", cStars);
            SetField(modal, "scoreValueText", cScore);
            SetField(modal, "safetyValueText", cSafety);
            SetField(modal, "focusValueText", cFocus);
            SetField(modal, "ignoredValueText", cIgnored);
            SetField(modal, "unsafeValueText", cUnsafe);
            SetField(modal, "safeStopsValueText", cSafeStops);
            SetField(modal, "educationalText", cEdu);
            SetField(modal, "nextLevelButton", nextBtn.GetComponent<Button>());
            SetField(modal, "playAgainButton", retryBtn.GetComponent<Button>());
            SetField(modal, "mainMenuButton", menuBtn.GetComponent<Button>());
            modal.WireButtons();

            overlayObj.SetActive(false);



            // Wire UI Controller

            Level7UIController uiCtrl = GetOrAdd<Level7UIController>(canvasObj);

            SetField(uiCtrl, "missionNumberText", mNum);

            SetField(uiCtrl, "missionTitleText", mTitle);

            SetField(uiCtrl, "missionObjectiveText", mObj);

            SetField(uiCtrl, "scoreText", sVal);

            SetField(uiCtrl, "safetyText", sfVal);

            SetField(uiCtrl, "focusText", fcVal);

            SetField(uiCtrl, "focusMeterFill", fcFill);

            SetField(uiCtrl, "ignoredCountText", ignVal);

            SetField(uiCtrl, "unsafeCountText", unsVal);

            SetField(uiCtrl, "safeStopBanner", safeStopBanner);

            SetField(uiCtrl, "safeStopBannerText", safeStopTxt);

            SetField(uiCtrl, "feedbackBanner", feedbackBanner);

            SetField(uiCtrl, "feedbackText", feedbackTxt);

            SetField(uiCtrl, "feedbackBg", feedbackBg);

            SetField(uiCtrl, "miniMap", miniMap);

            SetField(uiCtrl, "distractionUI", distUI);

            SetField(uiCtrl, "completionModal", modal);



            return uiCtrl;

        }

        #endregion



        #region Helpers & Visual Builders

        private static GameObject FindOrCreate(string name)

        {

            GameObject obj = GameObject.Find(name);

            return obj != null ? obj : new GameObject(name);

        }



        private static GameObject FindOrCreateChild(Transform parent, string name)

        {

            Transform child = parent.Find(name);

            if (child != null) return child.gameObject;

            GameObject obj = new GameObject(name);

            obj.transform.SetParent(parent, false);

            return obj;

        }



        private static T GetOrAdd<T>(GameObject obj) where T : Component

        {

            T comp = obj.GetComponent<T>();

            return comp != null ? comp : obj.AddComponent<T>();

        }



        private static GameObject CreateWorldSprite(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, int sortingOrder, bool isCircle = false)

        {

            GameObject obj = FindOrCreateChild(parent, name);

            obj.transform.localPosition = pos;

            obj.transform.localScale = scale;

            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(obj);

            sr.sprite = LoadSprite(isCircle ? WorldCircleSpritePath : WorldSquareSpritePath, isCircle);

            sr.color = color;

            sr.sortingOrder = sortingOrder;

            return obj;

        }



        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)

        {

            GameObject obj = FindOrCreateChild(parent, name);

            RectTransform rt = GetOrAdd<RectTransform>(obj);

            rt.anchorMin = anchor;

            rt.anchorMax = anchor;

            rt.pivot = anchor;

            rt.anchoredPosition = pos;

            rt.sizeDelta = size;



            Image img = GetOrAdd<Image>(obj);

            img.color = color;

            return obj;

        }



        private static TMP_Text CreateUIText(Transform parent, string name, string text, float fontSize, TextAlignmentOptions align, Vector2 size, Vector2 pos, Vector2 anchor)

        {

            GameObject obj = FindOrCreateChild(parent, name);

            RectTransform rt = GetOrAdd<RectTransform>(obj);

            rt.anchorMin = anchor;

            rt.anchorMax = anchor;

            rt.pivot = anchor;

            rt.anchoredPosition = pos;

            rt.sizeDelta = size;



            TMP_Text tmp = GetOrAdd<TextMeshProUGUI>(obj);

            tmp.text = text;

            tmp.fontSize = fontSize;

            tmp.alignment = align;

            tmp.color = Color.white;

            tmp.raycastTarget = false;

            return tmp;

        }



        private static GameObject CreateUIButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color bgCol)

        {

            GameObject btnObj = CreateUIPanel(parent, name, anchor, pos, size, bgCol);

            Button btn = GetOrAdd<Button>(btnObj);

            TMP_Text lbl = CreateUIText(btnObj.transform, "Label", label, 14f, TextAlignmentOptions.Center, size, Vector2.zero, new Vector2(0.5f, 0.5f));

            lbl.fontStyle = FontStyles.Bold;

            return btnObj;

        }



        private static void SetFullScreen(RectTransform rt)

        {

            rt.anchorMin = Vector2.zero;

            rt.anchorMax = Vector2.one;

            rt.anchoredPosition = Vector2.zero;

            rt.sizeDelta = Vector2.zero;

        }



        private static Sprite fallbackSquare;

        private static Sprite fallbackCircle;



        private static Sprite LoadSprite(string path, bool isCircle = false)
        {
            Sprite loaded = TrafficTown2D.Core.RuntimeSpriteLoader.LoadSprite(path);
            if (loaded != null) return loaded;

            if (isCircle)

            {

                if (fallbackCircle == null)

                {

                    Texture2D tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);

                    for (int y = 0; y < 128; y++)

                    {

                        for (int x = 0; x < 128; x++)

                        {

                            float dx = (x - 63.5f) / 63.5f;

                            float dy = (y - 63.5f) / 63.5f;

                            tex.SetPixel(x, y, (dx * dx + dy * dy <= 1f) ? Color.white : Color.clear);

                        }

                    }

                    tex.Apply();

                    fallbackCircle = Sprite.Create(tex, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 128);

                }

                return fallbackCircle;

            }

            else

            {

                if (fallbackSquare == null)

                {

                    Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);

                    for (int y = 0; y < 4; y++)

                        for (int x = 0; x < 4; x++)

                            tex.SetPixel(x, y, Color.white);

                    tex.Apply();

                    fallbackSquare = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);

                }

                return fallbackSquare;

            }

        }



        private static void SetField(object target, string fieldName, object value)

        {

            if (target == null) return;

            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);

            if (field != null)

            {

                field.SetValue(target, value);

            }

        }

        #endregion

    }



    public class Level7DestinationBeacon : MonoBehaviour

    {

        private Vector3 initialScale;



        private void Start()

        {

            initialScale = transform.localScale;

            if (initialScale == Vector3.zero) initialScale = Vector3.one;

        }



        private void Update()

        {

            float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 3.5f);

            transform.localScale = initialScale * pulse;

        }

    }

}

