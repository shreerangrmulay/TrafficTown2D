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

namespace TrafficTown2D.Level8
{
    /// <summary>
    /// Self-contained runtime bootstrapper and builder for Level 8 — THE OVERTAKE.
    /// Runs automatically upon scene load or editor bake, constructing roads,
    /// signs, traffic, player car, HUD, and mission architecture.
    /// </summary>
    public class Level8Bootstrap : MonoBehaviour
    {
        private const string WorldSquareSpritePath = "Assets/Sprites/Generated/WorldSquare.png";
        private const string WorldCircleSpritePath = "Assets/Sprites/Generated/WorldCircle.png";
        private const string CarBlueTopDownPath = "Assets/Sprites/Vehicles/CarBlueTopDown.png";
        private const string CheckeredFinishPath = "Assets/Sprites/Environment/CheckeredFinish.png";
        private const string ZebraCrossingPath = "Assets/Sprites/Environment/ZebraCrossingStripes.png";
        private const string SignPostBasePath = "Assets/Sprites/Environment/SignPostBase.png";
        private const string RoundedPanelPath = "Assets/UI/RoundedPanel.png";

        private const string ChildBoyTopDownPath = "Assets/Sprites/Characters/ChildBoyTopDown.png";
        private const string ChildGirlTopDownPath = "Assets/Sprites/Characters/ChildGirlTopDown.png";
        private const string AdultPedestrianTopDownPath = "Assets/Sprites/Characters/AdultPedestrianDarkTopDown.png";
        private const string CrossingGuardTopDownPath = "Assets/Sprites/Characters/CrossingGuardTopDown.png";
        private static int lastBootstrapFrame = -1;
        private static Scene lastBootstrapScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoadedEvent;
            SceneManager.sceneLoaded += OnSceneLoadedEvent;
        }

        private static void OnSceneLoadedEvent(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Level8")
            {
                EnsureLevel8Scene();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.name == "Level8")
            {
                EnsureLevel8Scene();
            }
        }

        private void Awake()
        {
            EnsureLevel8Scene();
        }

        public static void EnsureLevel8Scene()
        {
            try
            {
                EnsureLevel8SceneInternal();
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        private static void EnsureLevel8SceneInternal()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (Application.isPlaying && lastBootstrapFrame == Time.frameCount && lastBootstrapScene == activeScene)
            {
                return;
            }
            lastBootstrapFrame = Time.frameCount;
            lastBootstrapScene = activeScene;

            Camera cam = EnsureCamera();
            EnsureGlobalLight();
            EnsureEventSystem();

            // Clean any legacy placeholder objects (old emergency vehicles, old traffic spawners)
            CleanLegacyElements();

            GameObject services = FindOrCreate("Services");
            SceneLoader sceneLoader = GetOrAdd<SceneLoader>(services);
            GetOrAdd<GameManager>(services);

            // 1. Environment & Route Construction
            GameObject env = FindOrCreate("Environment");
            if (env.transform.Find("Level8_4Lane_v4") == null || env.transform.Find("CrossingPedestrian_5") == null)
            {
                for (int i = env.transform.childCount - 1; i >= 0; i--)
                {
                    Transform ch = env.transform.GetChild(i);
                    if (ch.name != "PlayerCar")
                    {
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    }
                }
                BuildCompleteRoadEnvironment(env.transform);
                FindOrCreateChild(env.transform, "Level8_4Lane_v4");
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
            TopDownCameraFollow camFollow = cam.GetComponent<TopDownCameraFollow>();
            if (camFollow == null) camFollow = cam.gameObject.AddComponent<TopDownCameraFollow>();
            camFollow.SetTarget(playerCar.transform);
            camFollow.SetBounds(-8f, 310f);

            // 3. Gameplay Managers
            GameObject gameplay = FindOrCreate("Gameplay");
            Level8OvertakeManager mgr = GetOrAdd<Level8OvertakeManager>(gameplay);
            OvertakeSafetyEvaluator evaluator = GetOrAdd<OvertakeSafetyEvaluator>(gameplay);
            OvertakeScenarioController scenario = GetOrAdd<OvertakeScenarioController>(gameplay);
            OvertakeMissionController missionCtrl = GetOrAdd<OvertakeMissionController>(gameplay);

            evaluator.BindPlayer(playerCar);
            missionCtrl.BindDependencies(playerCar, evaluator, scenario);

            // 4. UI Hierarchy
            Level8UIController uiCtrl = EnsureUI();

            // 5. Educational Tutorial / Intro Panel for The Overtake
            EnsureIntroPanel(playerCar);

            // 6. Turn Indicator HUD
            CarIndicatorHUD.EnsureHUD(indCtrl);

            Canvas sceneCanvas = FindSceneCanvas();
            LevelIntroController.HealRuntimeCanvasAndInput(sceneCanvas != null ? sceneCanvas.name : null);

            Debug.Log("[Level8Bootstrap] Level 8 — THE OVERTAKE initialized successfully.");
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

        #region Infrastructure Helpers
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
            cam.orthographicSize = 8.4f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = new Color(0.24f, 0.58f, 0.28f, 1f); // Lush Grass Green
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
        #endregion

        #region Environment Construction
        private static void BuildCompleteRoadEnvironment(Transform env)
        {
            Sprite square = LoadSpriteAsset(WorldSquareSpritePath);
            Sprite circle = LoadSpriteAsset(WorldCircleSpritePath);

            // 1. Grass Ground
            CreateSprite(env, "GrassGround", new Vector3(0f, 150f, 5f), new Vector3(70f, 360f, 1f), new Color(0.24f, 0.58f, 0.28f, 1f), -20, square);

            // 2. Main 4-Lane Divided Asphalt Road (Width: 12.8, Length: 350, covers X = -6.4..+6.4, Y = -20..330)
            GameObject road = CreateSprite(env, "RoadCorridor", new Vector3(0f, 150f, 0f), new Vector3(12.8f, 350f, 1f), new Color(0.14f, 0.16f, 0.20f, 1f), -10, square);

            // 3. Sidewalks with paved tile lines (clear across cross-street Y = 201.9..208.1)
            Color sidewalkCol = new Color(0.68f, 0.71f, 0.72f, 1f);
            Color tileLineCol = new Color(0.78f, 0.81f, 0.80f, 1f);
            Color curbCol = new Color(0.88f, 0.90f, 0.92f, 1f);

            CreateSprite(env, "LeftSidewalk_S", new Vector3(-7.7f, 90.95f, 0f), new Vector3(2.6f, 221.9f, 1f), sidewalkCol, -12, square);
            CreateSprite(env, "LeftSidewalk_N", new Vector3(-7.7f, 269.05f, 0f), new Vector3(2.6f, 121.9f, 1f), sidewalkCol, -12, square);
            CreateSprite(env, "RightSidewalk_S", new Vector3(7.7f, 90.95f, 0f), new Vector3(2.6f, 221.9f, 1f), sidewalkCol, -12, square);
            CreateSprite(env, "RightSidewalk_N", new Vector3(7.7f, 269.05f, 0f), new Vector3(2.6f, 121.9f, 1f), sidewalkCol, -12, square);

            // Sidewalk paver seams
            GameObject sidewalkDetails = FindOrCreateChild(env, "SidewalkTiles");
            for (float y = -18f; y <= 326f; y += 4.0f)
            {
                if (y >= 201.5f && y <= 208.5f) continue;
                CreateSprite(sidewalkDetails.transform, $"TileL_{y:F0}", new Vector3(-7.7f, y, 0f), new Vector3(2.4f, 0.05f, 1f), tileLineCol, -11, square);
                CreateSprite(sidewalkDetails.transform, $"TileR_{y:F0}", new Vector3(7.7f, y, 0f), new Vector3(2.4f, 0.05f, 1f), tileLineCol, -11, square);
            }

            // 4. Split Curbs cleanly around the intersection at Y = 205 (no grey lines slicing across CrossStreet)
            void AddCurbWall(string name, Vector3 pos, Vector2 size, bool visible = true)
            {
                GameObject cObj = visible
                    ? CreateSprite(env, name, pos, new Vector3(size.x, size.y, 1f), curbCol, -9, square)
                    : FindOrCreateChild(env, name);
                if (!visible) cObj.transform.position = pos;
                BoxCollider2D col = GetOrAdd<BoxCollider2D>(cObj);
                col.size = visible ? Vector2.one : size;
            }

            AddCurbWall("LeftCurb_S", new Vector3(-6.4f, 90.95f, 0f), new Vector2(0.18f, 221.9f));
            AddCurbWall("LeftCurb_N", new Vector3(-6.4f, 269.05f, 0f), new Vector2(0.18f, 121.9f));
            AddCurbWall("RightCurb_S", new Vector3(6.4f, 90.95f, 0f), new Vector2(0.18f, 221.9f));
            AddCurbWall("RightCurb_N", new Vector3(6.4f, 269.05f, 0f), new Vector2(0.18f, 121.9f));
            AddCurbWall("CrossMouthCol_L", new Vector3(-6.5f, 205f, 0f), new Vector2(0.35f, 6.2f), false);
            AddCurbWall("CrossMouthCol_R", new Vector3(6.5f, 205f, 0f), new Vector2(0.35f, 6.2f), false);
            AddCurbWall("CrossCurb_SW", new Vector3(-13.3f, 201.9f, 0f), new Vector2(13.8f, 0.18f));
            AddCurbWall("CrossCurb_SE", new Vector3(13.3f, 201.9f, 0f), new Vector2(13.8f, 0.18f));
            AddCurbWall("CrossCurb_NW", new Vector3(-13.3f, 208.1f, 0f), new Vector2(13.8f, 0.18f));
            AddCurbWall("CrossCurb_NE", new Vector3(13.3f, 208.1f, 0f), new Vector2(13.8f, 0.18f));

            GameObject bottomWall = new GameObject("BottomBoundaryWall");
            bottomWall.transform.SetParent(env, false);
            bottomWall.transform.position = new Vector3(0f, -20.5f, 0f);
            BoxCollider2D bCol = bottomWall.AddComponent<BoxCollider2D>();
            bCol.size = new Vector2(16f, 1f);

            GameObject topWall = new GameObject("TopBoundaryWall");
            topWall.transform.SetParent(env, false);
            topWall.transform.position = new Vector3(0f, 330.5f, 0f);
            BoxCollider2D tCol = topWall.AddComponent<BoxCollider2D>();
            tCol.size = new Vector2(16f, 1f);

            // 5. Road Markings: Continuous Double Solid Yellow Median (X = 0) + White Lane Dividers (X = +/-3.0)
            GameObject markings = FindOrCreateChild(env, "RoadMarkings");
            Color medianYellow = new Color(0.98f, 0.82f, 0.15f, 1f);
            Color laneWhite = new Color(0.95f, 0.96f, 0.98f, 0.92f);

            // Continuous Double Solid Yellow Center Median (never cross into oncoming lanes X > 0)
            CreateSprite(markings.transform, "DoubleSolid_L_S", new Vector3(-0.12f, 90.95f, 0f), new Vector3(0.11f, 221.9f, 1f), medianYellow, -8, square);
            CreateSprite(markings.transform, "DoubleSolid_R_S", new Vector3(0.12f, 90.95f, 0f), new Vector3(0.11f, 221.9f, 1f), medianYellow, -8, square);
            CreateSprite(markings.transform, "DoubleSolid_L_N", new Vector3(-0.12f, 269.05f, 0f), new Vector3(0.11f, 121.9f, 1f), medianYellow, -8, square);
            CreateSprite(markings.transform, "DoubleSolid_R_N", new Vector3(0.12f, 269.05f, 0f), new Vector3(0.11f, 121.9f, 1f), medianYellow, -8, square);

            // Zone 1: Dashed White Lane Divider between Lane 1 (-4.5) & Lane 2 (-1.5) (Y = -15 to 55)
            for (float y = -12f; y <= 52f; y += 4f)
            {
                CreateSprite(markings.transform, $"Dash_L_Z1_{y}", new Vector3(-3.0f, y, 0f), new Vector3(0.15f, 2.2f, 1f), laneWhite, -8, square);
            }

            // Zone 2 & 3: Solid White Line between Lane 1 & Lane 2 (Y = 55 to 180) - NO OVERTAKING / BLIND BEND
            CreateSprite(markings.transform, "Solid_L_Z23", new Vector3(-3.0f, 117.5f, 0f), new Vector3(0.15f, 125f, 1f), laneWhite, -8, square);

            // Oncoming Side (X = +3.0) Dashed White Lane Divider along entire corridor (skipping intersection)
            for (float y = -12f; y <= 322f; y += 4f)
            {
                if (y >= 191f && y <= 212f) continue;
                CreateSprite(markings.transform, $"Dash_R_{y:F0}", new Vector3(3.0f, y, 0f), new Vector3(0.15f, 2.2f, 1f), laneWhite, -8, square);
            }

            // Zone 4: Intersection & Zebra Pedestrian Crossing (Y = 180 to 235)
            // Cross Street with matching dashed centerlines
            CreateSprite(env, "CrossStreet", new Vector3(0f, 205f, 0f), new Vector3(40f, 6.2f, 1f), new Color(0.14f, 0.16f, 0.20f, 1f), -11, square);
            for (float cx = -18f; cx <= 18f; cx += 4f)
            {
                if (Mathf.Abs(cx) < 7.0f) continue;
                CreateSprite(markings.transform, $"CrossDash_{cx:F0}", new Vector3(cx, 205f, 0f), new Vector3(2.0f, 0.18f, 1f), new Color(0.96f, 0.88f, 0.35f, 0.9f), -8, square);
            }

            // Zebra Crossing (South approach Y = 196) + Sidewalk Crossing Ramps & North/Side Intersection Crosswalks
            GameObject zebra = FindOrCreateChild(env, "ZebraCrossing");
            zebra.transform.position = new Vector3(0f, 196f, 0f);
            Color rampCol = new Color(0.84f, 0.88f, 0.85f, 1f);
            CreateSprite(zebra.transform, "RampLeft", new Vector3(-7.0f, 0f, 0f), new Vector3(1.3f, 3.6f, 1f), rampCol, -10, square);
            CreateSprite(zebra.transform, "RampRight", new Vector3(7.0f, 0f, 0f), new Vector3(1.3f, 3.6f, 1f), rampCol, -10, square);
            for (float x = -5.8f; x <= 5.81f; x += 0.86f)
            {
                CreateSprite(zebra.transform, $"Stripe_{x:F1}", new Vector3(x, 0f, 0f), new Vector3(0.46f, 3.0f, 1f), new Color(0.96f, 0.96f, 0.94f, 0.96f), -7, square);
                CreateSprite(zebra.transform, $"StripeN_{x:F1}", new Vector3(x, 14.0f, 0f), new Vector3(0.42f, 2.4f, 1f), new Color(0.96f, 0.96f, 0.94f, 0.92f), -7, square);
            }
            for (float cy = -2.2f; cy <= 2.21f; cy += 0.88f)
            {
                CreateSprite(zebra.transform, $"StripeW_{cy:F1}", new Vector3(-8.2f, 9.0f + cy, 0f), new Vector3(2.2f, 0.42f, 1f), new Color(0.96f, 0.96f, 0.94f, 0.92f), -7, square);
                CreateSprite(zebra.transform, $"StripeE_{cy:F1}", new Vector3(8.2f, 9.0f + cy, 0f), new Vector3(2.2f, 0.42f, 1f), new Color(0.96f, 0.96f, 0.94f, 0.92f), -7, square);
            }

            // Crisp White Stop Line before crosswalk at Y = 193.5f across both northbound lanes (Indian LHT)
            CreateSprite(zebra.transform, "StopLine", new Vector3(-3.2f, -2.5f, 0f), new Vector3(5.9f, 0.38f, 1f), new Color(0.98f, 0.98f, 0.95f, 1f), -7, square);

            // Crossing Signal Post at SW corner of crossing (left-hand driver side)
            GameObject sigPost = FindOrCreateChild(zebra.transform, "CrossingSignalPost");
            sigPost.transform.position = new Vector3(-7.2f, 194.2f, 0f);
            CreateSprite(sigPost.transform, "Pole", new Vector3(0f, -0.35f, 0f), new Vector3(0.16f, 1.0f, 1f), new Color(0.25f, 0.28f, 0.32f, 1f), 6, square);
            CreateSprite(sigPost.transform, "Box", new Vector3(0f, 0.25f, 0f), new Vector3(0.65f, 1.15f, 1f), new Color(0.12f, 0.14f, 0.16f, 1f), 7, square);
            CreateSprite(sigPost.transform, "WalkGlow", new Vector3(0f, 0.42f, 0f), new Vector3(0.32f, 0.32f, 1f), ThemeColors.GoGreen, 8, circle);
            CreateSprite(sigPost.transform, "AmberGlow", new Vector3(0f, 0.05f, 0f), new Vector3(0.32f, 0.32f, 1f), ThemeColors.Amber, 8, circle);

            // Crossing Pedestrians using top-down character sprites from Level 5/3 (Left->Right & Right->Left)
            CreateCrossingPedestrian(env, "CrossingPedestrian_1", new Vector3(-7.3f, 194.9f, 0f), new Vector3(7.3f, 194.9f, 0f), 1.45f, LoadPedestrianSprite("Level5/ChildBoyTopDown", ChildBoyTopDownPath), square, circle);
            CreateCrossingPedestrian(env, "CrossingPedestrian_2", new Vector3(7.3f, 196.7f, 0f), new Vector3(-7.3f, 196.7f, 0f), 1.55f, LoadPedestrianSprite("Level5/ChildGirlTopDown", ChildGirlTopDownPath), square, circle);
            CreateCrossingPedestrian(env, "CrossingPedestrian_3", new Vector3(-7.9f, 195.8f, 0f), new Vector3(7.3f, 195.8f, 0f), 1.35f, LoadPedestrianSprite("Level5/AdultPedestrianDarkTopDown", AdultPedestrianTopDownPath), square, circle);
            CreateCrossingPedestrian(env, "CrossingPedestrian_4", new Vector3(7.9f, 195.3f, 0f), new Vector3(-7.3f, 195.3f, 0f), 1.50f, LoadPedestrianSprite("Level5/CrossingGuardTopDown", CrossingGuardTopDownPath), square, circle);
            CreateCrossingPedestrian(env, "CrossingPedestrian_5", new Vector3(-8.3f, 197.0f, 0f), new Vector3(7.3f, 197.0f, 0f), 1.40f, LoadPedestrianSprite("Level5/ChildGirlTopDown", ChildGirlTopDownPath), square, circle);

            // Zone 5: Final Dashed White Line between Lane 1 & Lane 2 (Y = 235 to 300)
            for (float y = 236f; y <= 298f; y += 4f)
            {
                CreateSprite(markings.transform, $"Dash_L_Z5_{y}", new Vector3(-3.0f, y, 0f), new Vector3(0.15f, 2.2f, 1f), laneWhite, -8, square);
            }

            // Finish Line Checkered Banner at Y = 300 (with gantry pillars)
            Sprite finishSprite = LoadSpriteAsset(CheckeredFinishPath);
            GameObject finishBanner = CreateSprite(env, "FinishBanner", new Vector3(0f, 300f, 0f), new Vector3(12.8f, 1.4f, 1f), Color.white, -6, finishSprite ?? square);
            CreateSprite(env, "FinishPillarL", new Vector3(-6.6f, 300f, 0f), new Vector3(0.35f, 2.2f, 1f), new Color(0.2f, 0.22f, 0.26f, 1f), 14, square);
            CreateSprite(env, "FinishPillarR", new Vector3(6.6f, 300f, 0f), new Vector3(0.35f, 2.2f, 1f), new Color(0.2f, 0.22f, 0.26f, 1f), 14, square);

            // 6. Road Signs
            CreateRoadSigns(env);

            // 7. Scenery (Buildings near crossing & route, Streetlamps, Layered Trees, Rock Berms)
            CreateScenery(env, square, circle);
        }

        private static void CreateRoadSigns(Transform env)
        {
            GameObject signs = FindOrCreateChild(env, "RoadSigns");

            // Sign 1 (Y = 0): Overtaking Permitted (Left grass verge for Indian LHT)
            CreateSignPost(signs.transform, "Sign_Permitted_M1", new Vector3(-7.0f, 0f, 0f), "[OVERTAKE PERMITTED]", new Color(0.15f, 0.55f, 0.90f, 1f));

            // Sign 2 (Y = 56): No Overtaking (Red Prohibition)
            CreateSignPost(signs.transform, "Sign_NoOvertake_M2", new Vector3(-7.0f, 56f, 0f), "[NO OVERTAKING]", new Color(0.85f, 0.20f, 0.20f, 1f));

            // Sign 3 (Y = 116): Blind Bend Ahead
            CreateSignPost(signs.transform, "Sign_BlindBend_M3", new Vector3(-7.0f, 116f, 0f), "[! BLIND BEND]", new Color(0.95f, 0.65f, 0.10f, 1f));

            // Sign 4 (Y = 142): Hill Crest
            CreateSignPost(signs.transform, "Sign_HillCrest_M3", new Vector3(-7.0f, 142f, 0f), "[! HILL CREST]", new Color(0.95f, 0.65f, 0.10f, 1f));

            // Sign 5 (Y = 188 & 192): Pedestrian Crossing Warning Signs with graphic sign icons (Both Sides)
            CreateRoadSignIcon(signs.transform, "Sign_Crossing_M4_Right", new Vector3(7.2f, 188f, 0f), "PEDESTRIAN CROSSING", 0.65f);
            CreateRoadSignIcon(signs.transform, "Sign_Crossing_M4_Left", new Vector3(-7.2f, 188f, 0f), "ZEBRA CROSSING", 0.65f);
            CreateRoadSignIcon(signs.transform, "Sign_StopLine_M4", new Vector3(-7.2f, 192.2f, 0f), "STOP", 0.55f);

            // Sign 6 (Y = 236): Overtaking Permitted
            CreateSignPost(signs.transform, "Sign_Permitted_M5", new Vector3(-7.0f, 236f, 0f), "[OVERTAKE PERMITTED]", new Color(0.15f, 0.55f, 0.90f, 1f));

            // Finish Arch Sign on left verge (Y = 300.5)
            CreateSignPost(signs.transform, "Sign_Finish", new Vector3(-7.2f, 300.5f, 0f), "FINISH LINE", new Color(0.18f, 0.75f, 0.35f, 1f));
        }

        private static void CreateSignPost(Transform parent, string name, Vector3 pos, string text, Color badgeColor)
        {
            GameObject signObj = FindOrCreateChild(parent, name);
            signObj.transform.position = pos;

            // Post
            CreateSprite(signObj.transform, "Post", new Vector3(0f, -0.4f, 0f), new Vector3(0.12f, 0.9f, 1f), new Color(0.4f, 0.45f, 0.5f, 1f), 11, null);

            // Badge
            CreateSprite(signObj.transform, "Badge", new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.85f, 1f), badgeColor, 12, null);

            // Text parented to signObj so badge aspect scale never distorts typography
            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(signObj.transform, false);
            txtObj.transform.localPosition = new Vector3(0f, 0.4f, -0.05f);
            TextMeshPro tmp = txtObj.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 2.1f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            if (txtObj.TryGetComponent<MeshRenderer>(out var mr)) mr.sortingOrder = 14;
            tmp.rectTransform.sizeDelta = new Vector2(1.75f, 0.8f);
        }

        private static Level8Pedestrian CreateCrossingPedestrian(Transform parent, string name, Vector3 start, Vector3 target, float speed, Sprite pedSprite, Sprite square, Sprite circle)
        {
            GameObject pedObj = FindOrCreateChild(parent, name);
            pedObj.transform.position = start;
            Level8Pedestrian ped = GetOrAdd<Level8Pedestrian>(pedObj);

            for (int i = pedObj.transform.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(pedObj.transform.GetChild(i).gameObject);
            }

            // Soft ground shadow beneath pedestrian
            CreateSprite(pedObj.transform, "Shadow", Vector3.zero + new Vector3(0.06f, -0.06f, 0f), new Vector3(0.65f, 0.65f, 1f), new Color(0f, 0f, 0f, 0.30f), 11, circle);

            // Visual root animated during walk bob (matching Level 3 & Level 5)
            GameObject visualRoot = new GameObject("Visual");
            visualRoot.transform.SetParent(pedObj.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localScale = new Vector3(0.54f, 0.54f, 1f);

            SpriteRenderer sr = visualRoot.AddComponent<SpriteRenderer>();
            sr.sprite = pedSprite ?? circle;
            sr.color = Color.white;
            sr.sortingOrder = 12;

            CircleCollider2D col = GetOrAdd<CircleCollider2D>(pedObj);
            col.radius = 0.35f;
            col.isTrigger = true;

            ped.SetVisualRoot(visualRoot.transform);
            SetField(ped, "bodyRenderer", sr);
            ped.Configure(start, target, speed);
            ped.ResetPedestrian();
            return ped;
        }

        private static Sprite LoadPedestrianSprite(string resourcePath, string assetPath)
        {
            Sprite spr = Resources.Load<Sprite>(resourcePath);
            if (spr != null) return spr;
            return LoadSpriteAsset(assetPath);
        }

        private static void CreateRoadSignIcon(Transform parent, string name, Vector3 pos, string signResourceName, float faceScale)
        {
            GameObject signObj = FindOrCreateChild(parent, name);
            signObj.transform.position = pos;
            Sprite square = LoadSpriteAsset(WorldSquareSpritePath);
            CreateSprite(signObj.transform, "Post", new Vector3(0f, -0.45f, 0f), new Vector3(0.12f, 0.85f, 1f), new Color(0.35f, 0.38f, 0.42f, 1f), 11, square);
            CreateSprite(signObj.transform, "Base", new Vector3(0f, -0.88f, 0f), new Vector3(0.45f, 0.14f, 1f), new Color(0.28f, 0.30f, 0.32f, 1f), 11, square);

            GameObject face = FindOrCreateChild(signObj.transform, "Face");
            face.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            face.transform.localScale = new Vector3(faceScale, faceScale, 1f);
            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(face);
            sr.sprite = Resources.Load<Sprite>($"Signs/{signResourceName}");
            sr.sortingOrder = 12;
        }

        private static void CreateBuilding(Transform parent, string name, Vector3 pos, Vector2 size, Color bodyColor, Color roofColor, Sprite square)
        {
            GameObject bldg = FindOrCreateChild(parent, name);
            bldg.transform.position = pos;

            // Ground shadow
            CreateSprite(bldg.transform, "Shadow", new Vector3(0.25f, -0.25f, 0f), new Vector3(size.x + 0.2f, size.y + 0.2f, 1f), new Color(0f, 0f, 0f, 0.24f), -8, square);
            // Main wall body
            CreateSprite(bldg.transform, "Body", Vector3.zero, new Vector3(size.x, size.y, 1f), bodyColor, -7, square);
            // Pitched roof
            CreateSprite(bldg.transform, "Roof", new Vector3(0f, size.y * 0.18f, 0f), new Vector3(size.x + 0.35f, size.y * 0.65f, 1f), roofColor, -6, square);
            // Windows
            Color winCol = new Color(0.84f, 0.95f, 1.0f, 1f);
            for (int i = -1; i <= 1; i++)
            {
                CreateSprite(bldg.transform, $"Window_{i}", new Vector3(i * (size.x * 0.28f), -size.y * 0.22f, 0f), new Vector3(0.45f, 0.45f, 1f), winCol, -5, square);
            }
            // Entrance door facing road
            CreateSprite(bldg.transform, "Door", new Vector3(0f, -size.y * 0.38f, 0f), new Vector3(0.65f, 0.55f, 1f), new Color(0.38f, 0.24f, 0.14f, 1f), -5, square);
        }

        private static void CreateTree(Transform parent, string name, Vector3 pos, Sprite square, Sprite circle)
        {
            GameObject tree = FindOrCreateChild(parent, name);
            tree.transform.position = pos;
            CreateSprite(tree.transform, "Shadow", new Vector3(0.18f, -0.18f, 0f), new Vector3(1.9f, 1.9f, 1f), new Color(0.08f, 0.20f, 0.08f, 0.30f), 3, circle);
            CreateSprite(tree.transform, "Trunk", new Vector3(0f, -0.45f, 0f), new Vector3(0.32f, 0.7f, 1f), new Color(0.45f, 0.28f, 0.14f, 1f), 4, square);
            CreateSprite(tree.transform, "LeavesOuter", Vector3.zero, new Vector3(1.85f, 1.85f, 1f), new Color(0.18f, 0.48f, 0.22f, 1f), 5, circle);
            CreateSprite(tree.transform, "LeavesInner", new Vector3(-0.12f, 0.12f, 0f), new Vector3(1.3f, 1.3f, 1f), new Color(0.28f, 0.62f, 0.32f, 1f), 6, circle);
        }

        private static void CreateStreetLamp(Transform parent, string name, Vector3 pos, Sprite square, Sprite circle)
        {
            GameObject lamp = FindOrCreateChild(parent, name);
            lamp.transform.position = pos;
            CreateSprite(lamp.transform, "Pole", Vector3.zero, new Vector3(0.18f, 1.2f, 1f), new Color(0.28f, 0.32f, 0.38f, 1f), 7, square);
            CreateSprite(lamp.transform, "Head", new Vector3(0f, 0.65f, 0f), new Vector3(0.55f, 0.55f, 1f), new Color(1.0f, 0.94f, 0.68f, 0.95f), 8, circle);
        }

        private static void CreateScenery(Transform env, Sprite square, Sprite circle)
        {
            GameObject scenery = FindOrCreateChild(env, "Scenery");

            // Featured Town Buildings surrounding the Zebra Crossing & Intersection (Y = 182 to 224)
            CreateBuilding(scenery.transform, "Building_School", new Vector3(-12.8f, 191f, 0f), new Vector2(4.8f, 3.6f), new Color(0.96f, 0.74f, 0.44f, 1f), new Color(0.62f, 0.28f, 0.24f, 1f), square);
            CreateBuilding(scenery.transform, "Building_Cafe", new Vector3(12.8f, 191f, 0f), new Vector2(4.4f, 3.4f), new Color(0.90f, 0.54f, 0.64f, 1f), new Color(0.45f, 0.26f, 0.32f, 1f), square);
            CreateBuilding(scenery.transform, "Building_Market", new Vector3(-12.8f, 214f, 0f), new Vector2(4.6f, 3.6f), new Color(0.50f, 0.72f, 0.90f, 1f), new Color(0.24f, 0.38f, 0.56f, 1f), square);
            CreateBuilding(scenery.transform, "Building_Clinic", new Vector3(12.8f, 214f, 0f), new Vector2(4.8f, 3.6f), new Color(0.82f, 0.92f, 0.80f, 1f), new Color(0.28f, 0.52f, 0.44f, 1f), square);

            // Intersection Street Lamps around crosswalk corners
            CreateStreetLamp(scenery.transform, "Lamp_Cross_SW", new Vector3(-7.4f, 193f, 0f), square, circle);
            CreateStreetLamp(scenery.transform, "Lamp_Cross_SE", new Vector3(7.4f, 193f, 0f), square, circle);
            CreateStreetLamp(scenery.transform, "Lamp_Cross_NW", new Vector3(-7.4f, 210f, 0f), square, circle);
            CreateStreetLamp(scenery.transform, "Lamp_Cross_NE", new Vector3(7.4f, 210f, 0f), square, circle);

            // Roadside Buildings & Layered Trees along the corridor
            Color[] wallPalette = new Color[]
            {
                new Color(0.90f, 0.84f, 0.72f, 1f),
                new Color(0.76f, 0.84f, 0.92f, 1f),
                new Color(0.94f, 0.78f, 0.62f, 1f),
                new Color(0.84f, 0.88f, 0.76f, 1f)
            };
            Color[] roofPalette = new Color[]
            {
                new Color(0.68f, 0.32f, 0.26f, 1f),
                new Color(0.32f, 0.42f, 0.56f, 1f),
                new Color(0.55f, 0.34f, 0.24f, 1f),
                new Color(0.38f, 0.46f, 0.34f, 1f)
            };

            int bIdx = 0;
            for (float y = -6f; y <= 310f; y += 14f)
            {
                // Keep intersection & blind-bend berms clear
                if (y >= 184f && y <= 224f) continue;

                CreateTree(scenery.transform, $"Tree_L_{y:F0}", new Vector3(-9.8f, y, 0f), square, circle);
                CreateTree(scenery.transform, $"Tree_R_{y:F0}", new Vector3(9.8f, y + 5f, 0f), square, circle);

                if (y < 118f || y > 168f)
                {
                    int pi = bIdx % wallPalette.Length;
                    int pj = (bIdx + 1) % wallPalette.Length;
                    CreateBuilding(scenery.transform, $"TownHouse_L_{y:F0}", new Vector3(-13.4f, y + 4f, 0f), new Vector2(4.0f, 3.2f), wallPalette[pi], roofPalette[pi], square);
                    CreateBuilding(scenery.transform, $"TownHouse_R_{y:F0}", new Vector3(13.4f, y + 9f, 0f), new Vector2(4.0f, 3.2f), wallPalette[pj], roofPalette[pj], square);
                    bIdx++;
                }
            }

            // Rock Berms along the blind bend (Y = 120 to 165)
            for (float y = 120f; y <= 165f; y += 8f)
            {
                CreateSprite(scenery.transform, $"Rock_L_{y}", new Vector3(-8.8f, y, 0f), new Vector3(1.5f, 2.2f, 1f), new Color(0.45f, 0.45f, 0.48f, 1f), 4, square);
                CreateSprite(scenery.transform, $"Rock_R_{y}", new Vector3(8.8f, y, 0f), new Vector3(1.5f, 2.2f, 1f), new Color(0.45f, 0.45f, 0.48f, 1f), 4, square);
            }
        }
        #endregion

        #region Player Car Construction
        private static GameObject BuildPlayerCar(Transform env)
        {
            GameObject car = new GameObject("PlayerCar");
            car.transform.SetParent(env, false);
            car.transform.position = new Vector3(-4.5f, -5f, 0f); // Far-left cruising lane (4-lane Indian LHT)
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

            BoxCollider2D col = car.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.6f, 3.2f);

            Level3PlayerCar playerCar = car.AddComponent<Level3PlayerCar>();
            CarIndicatorController ind = car.AddComponent<CarIndicatorController>();

            return car;
        }
        #endregion

        #region UI Construction
                private static Level8UIController EnsureUI()
        {
            Canvas canvas = FindSceneCanvas();
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("Level8_Canvas");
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
                UnityEngine.Object.DestroyImmediate(oldHUD.gameObject);
            }

            Level8UIController existingUi = canvas.GetComponent<Level8UIController>();
            if (canvas.transform.Find("Level8_HUD_v2") != null && existingUi != null)
            {
                return existingUi;
            }

            // Clean legacy UI children (except LevelIntroPanel if already created)
            for (int i = canvas.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = canvas.transform.GetChild(i);
                if (child.name != "Environment" && child.name != "EventSystem" && child.name != "LevelIntroPanel")
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            Level8UIController ui = canvas.GetComponent<Level8UIController>();
            if (ui == null)
                ui = canvas.gameObject.AddComponent<Level8UIController>();
            FindOrCreateChild(canvas.transform, "Level8_HUD_v2");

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

            // 1. Compact Mission Card (Top-Left, max-width 292px <= 300px)
            GameObject mShadow = CreateUIPanel(canvas.transform, "MissionCard_Shadow", new Vector2(0f, 1f), new Vector2(16f, -20f), new Vector2(292f, 122f), ThemeColors.LightCardShadow);
            mShadow.GetComponent<Image>().sprite = cardShadowSpr;
            mShadow.GetComponent<Image>().raycastTarget = false;

            GameObject mCard = CreateUIPanel(canvas.transform, "MissionCard", new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(292f, 122f), ThemeColors.LightCardCream);
            mCard.GetComponent<Image>().sprite = cardSpr;
            StickerAssetFactory.ApplyCardOutline(mCard, ThemeColors.SkyBlue);

            GameObject mBadgeObj = CreateUIPanel(mCard.transform, "BadgePill", new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(114f, 20f), ThemeColors.LightLavender);
            mBadgeObj.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(mBadgeObj, ThemeColors.LightLavenderBorder);
            TMP_Text mBadge = CreateUIText(mBadgeObj.transform, "Badge", "MISSION 1 / 5", 10.5f, TextAlignmentOptions.Center, new Vector2(108f, 18f), Vector2.zero, new Vector2(0.5f, 0.5f));
            mBadge.color = ThemeColors.LightTextViolet;
            mBadge.fontStyle = FontStyles.Bold;

            TMP_Text mTitle = CreateUIText(mCard.transform, "Title", "KNOW YOUR ROAD", 14.5f, TextAlignmentOptions.Left, new Vector2(268f, 20f), new Vector2(12f, -34f), new Vector2(0f, 1f));
            mTitle.fontStyle = FontStyles.Bold;
            mTitle.color = ThemeColors.LightTextInk;

            TMP_Text mObj = CreateUIText(mCard.transform, "Objective", "Maintain safe distance and follow road rules.", 11.5f, TextAlignmentOptions.Left, new Vector2(268f, 38f), new Vector2(12f, -56f), new Vector2(0f, 1f));
            mObj.color = ThemeColors.LightTextInk;

            TMP_Text mChecklist = CreateUIText(mCard.transform, "Checklist", "", 10.5f, TextAlignmentOptions.Left, new Vector2(268f, 20f), new Vector2(12f, -96f), new Vector2(0f, 1f));
            mChecklist.color = ThemeColors.LightTextPositive;

            // 2. Slim Score & Safety Strip (Top-Right beside PauseButton)
            GameObject sCard = CreateUIPanel(canvas.transform, "ScoreCard", new Vector2(1f, 1f), new Vector2(-72f, -16f), new Vector2(246f, 48f), ThemeColors.LightCardCream, cardSpr, true, -4f);
            StickerAssetFactory.ApplyCardOutline(sCard, ThemeColors.SkyBlue);

            TMP_Text sVal = CreateUIText(sCard.transform, "ScoreText", "SCORE: 100", 13f, TextAlignmentOptions.Left, new Vector2(96f, 20f), new Vector2(10f, -6f), new Vector2(0f, 1f));
            sVal.fontStyle = FontStyles.Bold;
            sVal.color = ThemeColors.LightTextInk;

            TMP_Text sfVal = CreateUIText(sCard.transform, "SafetyText", "SAFETY: 100%", 9.5f, TextAlignmentOptions.Left, new Vector2(118f, 14f), new Vector2(112f, -6f), new Vector2(0f, 1f));
            sfVal.fontStyle = FontStyles.Bold;
            sfVal.color = ThemeColors.LightTextMuted;

            GameObject barTrough = CreateUIPanel(sCard.transform, "BarTrough", new Vector2(0f, 1f), new Vector2(112f, -24f), new Vector2(122f, 10f), ThemeColors.LightSkyMist, trackSpr);

            GameObject barFillObj = FindOrCreateChild(barTrough.transform, "BarFill");
            StickerHUDHelper.SetFullScreen(GetOrAdd<RectTransform>(barFillObj));
            Image barFill = GetOrAdd<Image>(barFillObj);
            barFill.sprite = fillSpr;
            barFill.color = ThemeColors.Emerald;
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;
            barFill.fillAmount = 1f;

            TMP_Text statsVal = CreateUIText(sCard.transform, "StatsText", "Overtakes: 0 | Waits: 0", 9f, TextAlignmentOptions.Left, new Vector2(130f, 14f), new Vector2(10f, -28f), new Vector2(0f, 1f));
            statsVal.fontStyle = FontStyles.Bold;
            statsVal.color = ThemeColors.LightTextMuted;
            statsVal.gameObject.SetActive(false);

            // Pause Button cleanly anchored at Top-Right corner
            StickerHUDHelper.EnsurePauseButton(canvas.transform, ui.TogglePause);

            // 3. Compact Status Pill (Top-Center)
            GameObject pill = CreateUIPanel(canvas.transform, "StatusPill", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(320f, 44f), ThemeColors.LightMint, pillSpr, true, -4f);
            StickerAssetFactory.ApplyPillOutline(pill, ThemeColors.Emerald);
            Image pillBg = pill.GetComponent<Image>();
            TMP_Text pTitle = CreateUIText(pill.transform, "PillTitle", "[SAFE TO OVERTAKE]", 13.5f, TextAlignmentOptions.Center, new Vector2(300f, 18f), new Vector2(0f, -5f), new Vector2(0.5f, 1f));
            pTitle.fontStyle = FontStyles.Bold;
            pTitle.color = ThemeColors.LightTextPositive;
            TMP_Text pReason = CreateUIText(pill.transform, "PillReason", "Road Clear Ahead", 10.5f, TextAlignmentOptions.Center, new Vector2(300f, 16f), new Vector2(0f, -24f), new Vector2(0.5f, 1f));
            pReason.color = ThemeColors.LightTextPositive;

            // 4. Standardized KeyCap Controls Hints (Bottom-Center, y = 10px below CarIndicatorHUD at y = 54px)
            StickerHUDHelper.EnsureKeyCapHints(canvas.transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("Q / E", "Signal")
            });
            GameObject ctrlCard = canvas.transform.Find("KeyCapHintsRow")?.gameObject;

            // 5. Single Unified Feedback Banner (Top-Center cleanly below StatusPill)
            GameObject fBanner = CreateUIPanel(canvas.transform, "FeedbackBanner", new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(440f, 42f), ThemeColors.LightSkyMist, pillSpr, true, -4f);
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

            TMP_Text cTitle = CreateUIText(compModal.transform, "Title", "LEVEL 8 COMPLETED!", 30f, TextAlignmentOptions.Center, new Vector2(580f, 40f), new Vector2(0f, -24f), new Vector2(0.5f, 1f));
            cTitle.fontStyle = FontStyles.Bold;
            cTitle.color = ThemeColors.LightTextInk;

            GameObject subPill = CreateUIPanel(compModal.transform, "SubPill", new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(360f, 32f), ThemeColors.LightLavender);
            subPill.GetComponent<Image>().sprite = pillSpr;
            StickerAssetFactory.ApplyPillOutline(subPill, ThemeColors.LightLavenderBorder);
            TMP_Text cSub = CreateUIText(subPill.transform, "Sub", "Master of Safe Overtaking", 14f, TextAlignmentOptions.Center, new Vector2(340f, 26f), Vector2.zero, new Vector2(0.5f, 0.5f));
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

            Transform introT = canvas.transform.Find("LevelIntroPanel") ?? canvas.transform.Find("IntroPanel");
            GameObject introPanel = introT != null ? introT.gameObject : null;

            if (introPanel != null)
            {
                var ctrl = introPanel.GetComponent<LevelIntroController>();
                if (ctrl != null && ctrl.hasDismissed)
                {
                    introPanel.SetActive(false);
                    return;
                }
            }

            if (introPanel == null)
            {
                introPanel = CreateUIPanel(canvas.transform, "LevelIntroPanel", Vector2.zero, Vector2.zero, Vector2.zero, ThemeColors.LightModalBackdrop);
                SetFullScreen(introPanel.GetComponent<RectTransform>());
            }
            else
            {
                Image backdropImg = introPanel.GetComponent<Image>();
                if (backdropImg != null) backdropImg.color = ThemeColors.LightModalBackdrop;
            }

            Transform cardT = introPanel.transform.Find("IntroCard");
            GameObject cardObj = cardT != null ? cardT.gameObject : null;
            if (cardObj == null)
            {
                cardObj = CreateUIPanel(introPanel.transform, "IntroCard", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 400f), ThemeColors.LightCardCream);
            }
            else
            {
                RectTransform crt = cardObj.GetComponent<RectTransform>();
                crt.sizeDelta = new Vector2(500f, 400f);
                crt.anchoredPosition = Vector2.zero;
            }
            Image cardImg = cardObj.GetComponent<Image>();
            if (cardImg != null)
            {
                cardImg.sprite = StickerAssetFactory.GetCard();
                cardImg.type = Image.Type.Sliced;
                cardImg.color = ThemeColors.LightCardCream;
            }
            StickerAssetFactory.ApplyCardOutline(cardObj, ThemeColors.MenuRoseOutline);

            // Title Text
            Transform titleT = cardObj.transform.Find("Title");
            TMP_Text titleText = titleT != null ? titleT.GetComponent<TMP_Text>() : null;
            if (titleText == null)
            {
                titleText = CreateUIText(cardObj.transform, "Title", "", 24f, TextAlignmentOptions.Center, new Vector2(460f, 36f), new Vector2(0f, 155f), new Vector2(0.5f, 0.5f));
            }
            else
            {
                RectTransform trt = titleText.rectTransform;
                trt.anchoredPosition = new Vector2(0f, 155f);
                trt.sizeDelta = new Vector2(460f, 36f);
            }
            titleText.text = "THE OVERTAKE";
            titleText.color = ThemeColors.LightTextInk;
            titleText.fontStyle = FontStyles.Bold;
            titleText.raycastTarget = false;

            // Message Text
            Transform msgT = cardObj.transform.Find("Message") ?? cardObj.transform.Find("Body");
            TMP_Text msgText = msgT != null ? msgT.GetComponent<TMP_Text>() : null;
            if (msgText == null)
            {
                msgText = CreateUIText(cardObj.transform, "Message", "", 13f, TextAlignmentOptions.Left, new Vector2(440f, 220f), new Vector2(0f, 20f), new Vector2(0.5f, 0.5f));
            }
            else
            {
                RectTransform mrt = msgText.rectTransform;
                mrt.anchoredPosition = new Vector2(0f, 20f);
                mrt.sizeDelta = new Vector2(440f, 220f);
            }
            msgText.text = "Don't just overtake. Overtake safely.\n\n" +
                           "1. Check Road Markings: Dashed lines allow passing; solid lines strictly prohibit it.\n" +
                           "2. Judge Oncoming Traffic: Wait behind lead vehicles until oncoming lanes are completely clear.\n" +
                           "3. Prohibited Zones: NEVER overtake on blind bends, crests, or crossings.\n" +
                           "4. Signal Your Intentions: Press Q before pulling out, and E before returning.\n" +
                           "5. Patience Saves Lives: Waiting safely behind a slower vehicle is often the smartest move!";
            msgText.color = ThemeColors.LightTextInk;
            msgText.raycastTarget = false;

            // GotItButton
            Transform btnT = cardObj.transform.Find("GotItButton");
            Button gotItBtn = btnT != null ? btnT.GetComponent<Button>() : null;
            if (gotItBtn == null)
            {
                gotItBtn = CreateUIButton(cardObj.transform, "GotItButton", "GOT IT!", new Vector2(0f, -150f), new Vector2(200f, 48f), ThemeColors.LightPrimaryLavender);
            }
            else
            {
                RectTransform brt = gotItBtn.GetComponent<RectTransform>();
                brt.anchoredPosition = new Vector2(0f, -150f);
                brt.sizeDelta = new Vector2(200f, 48f);
                Image btnImg = gotItBtn.GetComponent<Image>();
                if (btnImg != null) btnImg.color = ThemeColors.LightPrimaryLavender;
            }
            StickerAssetFactory.ApplyButtonOutline(gotItBtn.gameObject, ThemeColors.LightLavenderBorder, true);
            TMP_Text gotItLbl = gotItBtn.GetComponentInChildren<TMP_Text>(true);
            if (gotItLbl != null) gotItLbl.color = ThemeColors.LightTextViolet;
            gotItBtn.interactable = true;
            gotItBtn.navigation = new Navigation { mode = Navigation.Mode.None };

            // Crucial: ensure GotItButton's own graphic receives raycasts and child labels do NOT block them!
            Graphic btnGraphic = gotItBtn.GetComponent<Graphic>();
            if (btnGraphic != null) btnGraphic.raycastTarget = true;

            Graphic[] childGraphics = gotItBtn.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < childGraphics.Length; i++)
            {
                if (childGraphics[i].gameObject != gotItBtn.gameObject)
                {
                    childGraphics[i].raycastTarget = false;
                }
            }

            // Attach / configure LevelIntroController
            LevelIntroController introCtrl = GetOrAdd<LevelIntroController>(introPanel);
            SetField(introCtrl, "introPanel", introPanel);
            SetField(introCtrl, "gotItButton", gotItBtn);
            SetField(introCtrl, "titleText", titleText);
            SetField(introCtrl, "messageText", msgText);

            gotItBtn.onClick.RemoveAllListeners();
            gotItBtn.onClick.AddListener(() =>
            {
                EventSystem.current?.SetSelectedGameObject(null);
                if (introCtrl != null)
                {
                    introCtrl.hasDismissed = true;
                    introCtrl.DismissIntro();
                }
                introPanel.SetActive(false);
                Time.timeScale = 1f;
                GameManager.Instance?.SetState(GameState.Playing);
                if (playerCar != null) playerCar.SetControlEnabled(true);
            });

            introPanel.SetActive(true);
            introPanel.transform.SetAsLastSibling();
            if (playerCar != null) playerCar.SetControlEnabled(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Paused);
            }
            else
            {
                Time.timeScale = 0f;
            }
        }

        private static void CleanLegacyElements()
        {
            // Clean old placeholder traffic spawner
            GameObject oldTraffic = GameObject.Find("Traffic");
            if (oldTraffic != null && oldTraffic.transform.Find("TopLane") != null)
            {
                UnityEngine.Object.DestroyImmediate(oldTraffic);
            }

            // Clean old emergency vehicle controller if present
            var allMBs = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allMBs.Length; i++)
            {
                if (allMBs[i] != null && allMBs[i].GetType().Name == "EmergencyVehicleController")
                {
                    UnityEngine.Object.DestroyImmediate(allMBs[i].gameObject);
                }
            }
        }

        private static void SetFullScreen(RectTransform rt)
        {
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }
        #endregion

        #region Helpers
        private static GameObject FindOrCreate(string name)
        {
            GameObject obj = GameObject.Find(name);
            return obj != null ? obj : new GameObject(name);
        }

        private static GameObject FindOrCreateChild(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) return t.gameObject;
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            if (!go.TryGetComponent<T>(out var comp)) comp = go.AddComponent<T>();
            return comp;
        }

        private static GameObject CreateSprite(Transform parent, string name, Vector3 pos, Vector3 scale, Color color, int sortingOrder, Sprite sprite)
        {
            GameObject obj = FindOrCreateChild(parent, name);
            obj.transform.localPosition = pos;
            obj.transform.localScale = scale;

            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite ?? LoadSpriteAsset(WorldSquareSpritePath);
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            return obj;
        }

        private static Sprite LoadSpriteAsset(string path)
        {
            return TrafficTown2D.Core.RuntimeSpriteLoader.LoadSprite(path);
        }

        private static void SetField(object target, string fieldName, object val)
        {
            var f = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            if (f != null) f.SetValue(target, val);
        }
        #endregion

        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Sprite spr = null, bool addShadow = false, float shadowOffset = -6f)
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
            if (spr != null)
            {
                img.sprite = spr;
                img.type = Image.Type.Sliced;
            }
            if (addShadow)
            {
                Shadow sh = GetOrAdd<Shadow>(obj);
                sh.effectColor = ThemeColors.Ink;
                sh.effectDistance = new Vector2(0f, shadowOffset);
                sh.useGraphicAlpha = true;
            }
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
            TMP_Text txt = CreateUIText(btnObj.transform, "Label", label, 13.5f, TextAlignmentOptions.Center, size, Vector2.zero, new Vector2(0.5f, 0.5f));
            txt.fontStyle = FontStyles.Bold;
            return btnObj;
        }

        private static Button CreateUIButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgCol)
        {
            GameObject btnObj = CreateUIPanel(parent, name, new Vector2(0.5f, 0.5f), pos, size, bgCol);
            Button btn = GetOrAdd<Button>(btnObj);
            TMP_Text txt = CreateUIText(btnObj.transform, "Label", label, 16f, TextAlignmentOptions.Center, size, Vector2.zero, new Vector2(0.5f, 0.5f));
            txt.fontStyle = FontStyles.Bold;
            txt.color = Color.white;
            return btn;
        }
    }
}
