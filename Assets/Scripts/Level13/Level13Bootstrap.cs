using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrafficTown2D.Core;
using TrafficTown2D.Gameplay;
using TrafficTown2D.Level3;
using TrafficTown2D.Level11;
using TrafficTown2D.Player;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// Self-bootstrapping builder for Level 13: Two-Wheeler Advance Stop-Box & Free-Left Slip Lane.
    /// Builds the 2-junction urban road network, painted green Two-Wheeler Advance Stop-Box (ASL),
    /// zebra crossings, triangular traffic island & Free-Left Slip Lane, Give Way inverted triangle,
    /// pedestrian crossing NPCs, queued & cross-street AI traffic, motorcycle + helmet, and Sticker HUD.
    /// </summary>
    public class Level13Bootstrap : MonoBehaviour
    {
        public const string SceneName = "Level13";
        public const string VersionMarkerName = "Level13_StopBoxSlipLane_v2";

        private static Sprite whiteQuadSprite;
        private static Sprite circleSprite;
        private static Sprite rightTriangleSprite;
        private static Sprite roundedBoxSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneName)
            {
                try { EnsureLevel13Scene(); }
                catch (System.Exception ex) { Debug.LogException(ex); }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.name == SceneName)
            {
                try { EnsureLevel13Scene(); }
                catch (System.Exception ex) { Debug.LogException(ex); }
            }
        }

        private static bool isEnsuringScene;

        public static void EnsureLevel13Scene()
        {
            if (isEnsuringScene) return;
            isEnsuringScene = true;
            try
            {
                EnsureLevel13SceneInternal();
            }
            finally
            {
                isEnsuringScene = false;
            }
        }

        private static void EnsureLevel13SceneInternal()
        {
            if (GameObject.Find(VersionMarkerName) != null)
            {
                LevelIntroController.HealRuntimeCanvasAndInput("Level13_Canvas");
                return;
            }

            ClearLegacySceneObjects();

            GameObject marker = new GameObject(VersionMarkerName);
            marker.transform.position = Vector3.zero;

            Camera cam = EnsureCamera();
            EnsureGlobalLight2D();
            EnsureEventSystem();

            // Shared persistent Services host (separate from Level13_Systems so DontDestroyOnLoad never destroys scene systems)
            GameObject services = GameObject.Find("Services") ?? new GameObject("Services");
            SceneLoader sceneLoader = SceneLoader.Instance ?? FindAnyObjectByType<SceneLoader>() ?? GetOrAdd<SceneLoader>(services);
            EnsureGameManager(services);

            // Scene-local systems host (always active so coroutines run reliably)
            GameObject systems = new GameObject("Level13_Systems");
            ScoreManager scoreManager = GetOrAdd<ScoreManager>(systems);

            // Canvas + Sticker HUD
            GameObject canvasGo = CreateCanvas("Level13_Canvas");
            LevelUIController levelUI = GetOrAdd<LevelUIController>(canvasGo);
            SetPrivateField(levelUI, "scoreManager", scoreManager);
            SetPrivateField(levelUI, "sceneLoader", sceneLoader);
            FeedbackController feedbackCtrl = BuildFeedbackBanner(canvasGo.transform, systems);
            SetPrivateField(levelUI, "feedbackController", feedbackCtrl);

            LevelIntroController.Ensure(canvasGo.transform);

            BuildCustomHudControls(
                canvasGo.transform,
                out TMP_Text speedTxt,
                out TMP_Text helmetTxt,
                out Image helmetBtnImg,
                out Image leftChipImg,
                out Image rightChipImg,
                out GameObject warnGo,
                out TMP_Text warnTxt);

            Level11EndQuizModal quizModal = null;

            // Road Network, Scenery, Signals & Zones
            Transform worldRoot = new GameObject("Level13_World").transform;
            BuildRoadAndScenery(worldRoot, out Level3TrafficLight j1Light, out Level3TrafficLight j2Light);

            Transform zonesRoot = new GameObject("Level13_Zones").transform;
            AdvanceStopBoxZone stopBoxZone = BuildJunction1Zones(zonesRoot, j1Light, levelUI);

            // AI Vehicles (Junction 1 Queue, Junction 2 Queue, Westbound Cross-Street)
            Transform trafficRoot = new GameObject("Level13_Traffic").transform;
            BuildTraffic(trafficRoot, j1Light, j2Light);

            // Slip-Lane Pedestrian NPCs & Slip-Lane / Give Way Triggers
            Level13SlipPedestrian[] slipPeds = BuildSlipLanePedestrians(worldRoot);
            SlipLaneYieldZone slipZone = BuildSlipLaneZones(zonesRoot, levelUI, slipPeds);
            DestinationBayZone destBay = BuildDestinationBayZone(worldRoot, zonesRoot, levelUI);

            // Player Motorcycle + Helmet Visuals
            BikeController bike = BuildPlayerBike(levelUI, out BikeHelmetController helmetCtrl);

            // Level 13 Coordinator
            Level13Manager mgr = GetOrAdd<Level13Manager>(systems);
            mgr.SetTrafficLights(j1Light, j2Light);
            mgr.Configure(
                bike,
                helmetCtrl,
                stopBoxZone,
                slipZone,
                destBay,
                levelUI,
                scoreManager,
                cam,
                speedTxt,
                helmetTxt,
                helmetBtnImg,
                leftChipImg,
                rightChipImg,
                warnGo,
                warnTxt,
                quizModal);

            levelUI.EnsureStickerHUD();
        }

        private static void ClearLegacySceneObjects()
        {
            string[] staleNames =
            {
                "Level13_World", "Level13_Zones", "Level13_Traffic",
                "Level13_Systems", "Level13_Canvas", "Bike", "Global Light 2D"
            };
            for (int i = 0; i < staleNames.Length; i++)
            {
                GameObject existing = GameObject.Find(staleNames[i]);
                if (existing != null)
                {
                    existing.name = "__Disposed_" + existing.name;
                    existing.SetActive(false);
                    if (Application.isPlaying) Destroy(existing);
                    else DestroyImmediate(existing);
                }
            }
        }

        private static Camera EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            GetOrAdd<UniversalAdditionalCameraData>(cam.gameObject);
            cam.orthographic = true;
            cam.orthographicSize = 9.8f;
            cam.backgroundColor = new Color(0.24f, 0.48f, 0.24f, 1f);
            cam.transform.position = new Vector3(0f, -4f, -10f);
            return cam;
        }

        private static void EnsureGlobalLight2D()
        {
            if (FindAnyObjectByType<Light2D>() != null) return;
            Light2D light2D = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1.0f;
            light2D.color = Color.white;
        }

        private static void EnsureEventSystem()
        {
            EventSystem es = FindAnyObjectByType<EventSystem>();
            if (es == null) es = new GameObject("EventSystem").AddComponent<EventSystem>();
            es.enabled = true;
            var inputModule = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
            inputModule.enabled = true;
            if (inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }
            StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
            if (legacy != null) legacy.enabled = false;
        }

        private static void EnsureGameManager(GameObject fallbackHost)
        {
            if (GameManager.Instance != null) return;
            if (FindAnyObjectByType<GameManager>() == null)
            {
                GameManager gm = GetOrAdd<GameManager>(fallbackHost);
                gm.SetState(GameState.Playing);
            }
        }

        private static GameObject CreateCanvas(string name)
        {
            GameObject canvasGo = new GameObject(name);
            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 40;

            CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1280f, 720f);
            cs.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo;
        }

        private static void BuildRoadAndScenery(Transform root, out Level3TrafficLight j1Light, out Level3TrafficLight j2Light)
        {
            Color grass = new Color(0.243f, 0.478f, 0.243f, 1f);      // #3E7A3E
            Color asphalt = new Color(0.149f, 0.169f, 0.188f, 1f);   // #262B30
            Color bayAsphalt = new Color(0.20f, 0.23f, 0.26f, 1f);
            Color curb = new Color(0.604f, 0.631f, 0.659f, 1f);      // #9AA1A8
            Color stopBoxGreen = new Color(0.11f, 0.46f, 0.25f, 0.92f);

            // Grass backdrop spanning both Northbound corridor and Westbound slip road
            CreateQuad(root, "GrassGround", new Vector3(-20f, 65f, 0f), new Vector2(130f, 195f), grass, -20);

            // Main Northbound Avenue Curbs (split cleanly for StartBay, Cross-Street 1 & Slip Lane)
            CreateQuad(root, "NorthLeftCurbBotBelow", new Vector3(-4.25f, -18.3f, 0f), new Vector2(0.9f, 3.4f), curb, -10);
            CreateQuad(root, "NorthLeftCurbBot", new Vector3(-4.25f, 24.075f, 0f), new Vector2(0.9f, 60.95f), curb, -10);
            CreateQuad(root, "NorthLeftCurbMid", new Vector3(-4.25f, 72.725f, 0f), new Vector2(0.9f, 18.55f), curb, -10);
            CreateQuad(root, "NorthRightCurbBot", new Vector3(4.25f, 17.275f, 0f), new Vector2(0.9f, 74.55f), curb, -10);
            CreateQuad(root, "NorthRightCurbTop", new Vector3(4.25f, 91.75f, 0f), new Vector2(0.9f, 56.6f), curb, -10);
            CreateQuad(root, "NorthLeftCurbHigh", new Vector3(-4.25f, 138f, 0f), new Vector2(0.9f, 16f), curb, -10);
            CreateQuad(root, "NorthRightCurbHigh", new Vector3(4.25f, 138f, 0f), new Vector2(0.9f, 16f), curb, -10);

            // Main Northbound Asphalt (X = -3.8..+3.8, Y = -20..145)
            CreateQuad(root, "NorthboundAsphalt", new Vector3(0f, 62.5f, 0f), new Vector2(7.6f, 165f), asphalt, -9);

            // Start Bay (X = -5.55, Y = -11.5; overlaps Northbound edge cleanly)
            CreateQuad(root, "StartBayCurb", new Vector3(-5.7f, -11.5f, 0f), new Vector2(3.8f, 10.2f), curb, -10);
            CreateQuad(root, "StartBayAsphalt", new Vector3(-5.55f, -11.5f, 0f), new Vector2(3.5f, 8.8f), bayAsphalt, -8);
            CreateQuad(root, "StartBayLineBot", new Vector3(-5.6f, -15.8f, 0f), new Vector2(3.2f, 0.16f), ThemeColors.SunYellow, -7);
            CreateQuad(root, "StartBayLineTop", new Vector3(-5.6f, -7.2f, 0f), new Vector2(3.2f, 0.16f), ThemeColors.SunYellow, -7);
            CreateWorldText(root, new Vector3(-5.6f, -14.2f, 0f), "BIKE START BAY\n[H] HELMET", 1.9f, ThemeColors.SunYellow, -5);

            // Dashed centerline on Northbound Avenue
            for (float y = -12f; y < 43f; y += 4.2f)
            {
                CreateQuad(root, $"Dash1_{y:F0}", new Vector3(0f, y, 0f), new Vector2(0.14f, 2.0f), Color.white, -6);
            }
            for (float y = 66f; y < 115f; y += 4.2f)
            {
                CreateQuad(root, $"Dash2_{y:F0}", new Vector3(0f, y, 0f), new Vector2(0.14f, 2.0f), Color.white, -6);
            }

            // Intersection 1 Cross-Street (Y = 55..63, X = -28..+28)
            CreateQuad(root, "Cross1CurbBot", new Vector3(-16.5f, 54.55f, 0f), new Vector2(24f, 0.9f), curb, -10);
            CreateQuad(root, "Cross1CurbBotR", new Vector3(16.5f, 54.55f, 0f), new Vector2(24f, 0.9f), curb, -10);
            CreateQuad(root, "Cross1CurbTop", new Vector3(-16.5f, 63.45f, 0f), new Vector2(24f, 0.9f), curb, -10);
            CreateQuad(root, "Cross1CurbTopR", new Vector3(16.5f, 63.45f, 0f), new Vector2(24f, 0.9f), curb, -10);
            CreateQuad(root, "Cross1Asphalt", new Vector3(0f, 59f, 0f), new Vector2(56f, 8.0f), asphalt, -9);
            for (float x = -24f; x <= 24f; x += 4.2f)
            {
                if (Mathf.Abs(x) < 4.5f) continue;
                CreateQuad(root, $"Cross1Dash_{x:F0}", new Vector3(x, 59f, 0f), new Vector2(2.0f, 0.14f), Color.white, -6);
            }

            // Junction 1: White Car Stop Line (Y = 44.5), Two-Wheeler Advance Stop-Box (Y = 44.5..50.5), Zebra Crosswalk (Y = 51.0..54.4)
            CreateQuad(root, "J1CarStopLine", new Vector3(0f, 44.45f, 0f), new Vector2(7.6f, 0.30f), Color.white, -5);
            CreateQuad(root, "AdvanceStopBoxFill", new Vector3(0f, 47.5f, 0f), new Vector2(7.3f, 5.7f), stopBoxGreen, -7);
            CreateQuad(root, "ASB_TopLine", new Vector3(0f, 50.45f, 0f), new Vector2(7.6f, 0.30f), Color.white, -5);
            CreateQuad(root, "ASB_LeftBorder", new Vector3(-3.65f, 47.5f, 0f), new Vector2(0.20f, 6.0f), Color.white, -5);
            CreateQuad(root, "ASB_RightBorder", new Vector3(3.65f, 47.5f, 0f), new Vector2(0.20f, 6.0f), Color.white, -5);
            CreateWorldText(root, new Vector3(0f, 47.6f, 0f), "TWO-WHEELER\nSTOP BOX", 2.2f, Color.white, -4);

            for (float x = -3.0f; x <= 3.1f; x += 1.5f)
            {
                CreateQuad(root, $"J1Zebra_{x:F1}", new Vector3(x, 52.7f, 0f), new Vector2(0.86f, 3.1f), Color.white, -6);
            }

            // Junction 1 Signal Post beside Advance Stop Box (clearly visible on approach & stop)
            j1Light = CreateTrafficLightPost(root, "Junction1Signal", new Vector3(5.15f, 50.8f, 0f), "SIGNAL 1");

            // Junction 2: Cross-Street 2 (Westbound Merge Avenue, Y = 120.5..130.0, X = -68..+28)
            CreateQuad(root, "Cross2CurbTopR", new Vector3(-4.0f, 130.45f, 0f), new Vector2(64f, 0.9f), curb, -10);
            CreateQuad(root, "Cross2CurbTopL", new Vector3(-58.5f, 130.45f, 0f), new Vector2(19f, 0.9f), curb, -10);
            CreateQuad(root, "Cross2CurbBotR", new Vector3(16.5f, 120.05f, 0f), new Vector2(24f, 0.9f), curb, -10);
            CreateQuad(root, "Cross2CurbBotL", new Vector3(-47.4f, 120.05f, 0f), new Vector2(41.2f, 0.9f), curb, -10);
            CreateQuad(root, "Cross2Asphalt", new Vector3(-20f, 125.25f, 0f), new Vector2(96f, 9.5f), asphalt, -9);
            for (float x = -64f; x <= 24f; x += 4.2f)
            {
                if (x > -4.5f && x < 4.5f) continue;
                CreateQuad(root, $"Cross2Dash_{x:F0}", new Vector3(x, 125.25f, 0f), new Vector2(2.0f, 0.14f), Color.white, -6);
            }

            // Directional Guidance Arrows along Westbound Cross-Street toward the Right-Hand Finish Bay
            for (float x = -23f; x >= -41f; x -= 6.0f)
            {
                CreateWestArrow(root, new Vector3(x, 123.0f, 0f));
                CreateWestArrow(root, new Vector3(x, 127.6f, 0f));
            }

            // Junction 2 Straight-Ahead Stop Line & Red Signal (Y = 115.5)
            CreateQuad(root, "J2StraightStopLine", new Vector3(0f, 115.8f, 0f), new Vector2(7.6f, 0.30f), Color.white, -5);
            j2Light = CreateTrafficLightPost(root, "Junction2StraightSignal", new Vector3(5.15f, 117.5f, 0f), "STRAIGHT");
            CreateCurbSign(root, new Vector3(-5.8f, 84.5f, 0f), "FREE LEFT\nSIGNAL [Q/Z]", ThemeColors.GoGreen);

            // Free-Left Slip Lane Geometry curving smoothly around Triangular Island with zero green gaps
            BuildFreeLeftSlipLaneGeometry(root, asphalt, curb, grass);

            // Solid Road/Curb Boundary Colliders (split cleanly around StartBay, Cross1, SlipLane & Cross2)
            CreateSolidBoundary(root, "BoundStartBayBack", new Vector2(-7.6f, -11.5f), new Vector2(0.9f, 10.2f));
            CreateSolidBoundary(root, "BoundStartBayBot", new Vector2(-5.7f, -16.25f), new Vector2(3.8f, 0.9f));
            CreateSolidBoundary(root, "BoundStartBayTop", new Vector2(-5.7f, -6.75f), new Vector2(3.8f, 0.9f));
            CreateSolidBoundary(root, "BoundLeftBelowBay", new Vector2(-4.25f, -18.3f), new Vector2(0.9f, 3.4f));
            CreateSolidBoundary(root, "BoundLeftBayToCross1", new Vector2(-4.25f, 23.9f), new Vector2(0.9f, 61.8f));
            CreateSolidBoundary(root, "BoundLeftCross1ToSlip", new Vector2(-4.25f, 72.5f), new Vector2(0.9f, 19.0f));
            CreateSolidBoundary(root, "BoundRightBelowCross1", new Vector2(4.25f, 17.5f), new Vector2(0.9f, 75.0f));
            CreateSolidBoundary(root, "BoundRightCross1ToCross2", new Vector2(4.25f, 91.75f), new Vector2(0.9f, 57.5f));
            CreateSolidBoundary(root, "BoundBottomEnd", new Vector2(-2f, -18.5f), new Vector2(14f, 1.0f));
            CreateSolidBoundary(root, "BoundWestEnd", new Vector2(-60f, 125f), new Vector2(1.2f, 18f));
            CreateSolidBoundary(root, "BoundCrossBotL", new Vector2(-47.4f, 119.8f), new Vector2(41.2f, 1.0f));
            CreateSolidBoundary(root, "BoundCrossTopR", new Vector2(-16f, 130.7f), new Vector2(44f, 1.0f));
            CreateSolidBoundary(root, "BoundCrossTopL", new Vector2(-55f, 130.7f), new Vector2(12f, 1.0f));

            // Urban Buildings & Trees surrounding corridor
            BuildUrbanScenery(root);
        }

        private static void BuildFreeLeftSlipLaneGeometry(Transform root, Color asphalt, Color curb, Color grass)
        {
            // G1 tangent-continuous cubic Bezier ribbon from Northbound (-1.15, 82) [North] to Cross2 (-24.5, 123) [West]
            Vector2 p0 = new Vector2(-1.15f, 82.0f);
            Vector2 p1 = new Vector2(-2.6f, 102.0f);
            Vector2 p2 = new Vector2(-10.0f, 123.0f);
            Vector2 p3 = new Vector2(-24.5f, 123.0f);

            const int steps = 48;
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

            // Left/Outer edge is +norm*3.1, Right/Inner edge is -norm*3.1
            CreateSmoothStripMesh(root, "SlipAsphaltMesh", pts, norms, -3.1f, 3.1f, asphalt, -8);

            // Outer curb (stop cleanly at Cross2 bottom edge y <= 120.2)
            List<Vector2> outPts = new List<Vector2>();
            List<Vector2> outNorms = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                Vector2 edge = pts[i] + norms[i] * 3.1f;
                if (edge.y <= 120.3f) { outPts.Add(pts[i]); outNorms.Add(norms[i]); }
            }
            if (outPts.Count >= 2)
            {
                GameObject outCurb = CreateSmoothStripMesh(root, "SlipOuterCurbMesh", outPts.ToArray(), outNorms.ToArray(), 3.1f, 3.75f, curb, -10);
                EdgeCollider2D ec = outCurb.AddComponent<EdgeCollider2D>();
                Vector2[] edgePts = new Vector2[outPts.Count];
                for (int i = 0; i < outPts.Count; i++) edgePts[i] = outPts[i] + outNorms[i] * 3.35f;
                ec.points = edgePts;
            }

            // Inner curb (stop clear of Cross2 & island edge)
            List<Vector2> inPts = new List<Vector2>();
            List<Vector2> inNorms = new List<Vector2>();
            for (int i = 0; i <= steps; i++)
            {
                Vector2 edge = pts[i] - norms[i] * 3.1f;
                if (edge.y <= 120.0f) { inPts.Add(pts[i]); inNorms.Add(norms[i]); }
            }
            if (inPts.Count >= 2)
            {
                GameObject inCurb = CreateSmoothStripMesh(root, "SlipInnerCurbMesh", inPts.ToArray(), inNorms.ToArray(), -3.75f, -3.1f, curb, -10);
                EdgeCollider2D ec = inCurb.AddComponent<EdgeCollider2D>();
                Vector2[] edgePts = new Vector2[inPts.Count];
                for (int i = 0; i < inPts.Count; i++) edgePts[i] = inPts[i] - inNorms[i] * 3.35f;
                ec.points = edgePts;
            }

            // Triangular Traffic Island neatly inside (-4.0, 108.5) - (-4.0, 119.9) - (-11.6, 119.9) with physical collider
            GameObject islandCurb = CreateRightTriangle(root, "SlipIslandCurb", new Vector3(-7.8f, 114.2f, 0f), new Vector2(7.6f, 11.4f), curb, -6);
            islandCurb.transform.localScale = new Vector3(-7.6f, -11.4f, 1f);
            PolygonCollider2D islandPoly = islandCurb.AddComponent<PolygonCollider2D>();
            islandPoly.SetPath(0, new Vector2[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(-0.5f, 0.5f) });

            GameObject islandGrass = CreateRightTriangle(root, "SlipIslandGrass", new Vector3(-7.5f, 114.6f, 0f), new Vector2(5.8f, 8.8f), grass, -5);
            islandGrass.transform.localScale = new Vector3(-5.8f, -8.8f, 1f);
            CreateCircle(root, "IslandShrub", new Vector3(-5.9f, 116.8f, 0f), 1.45f, new Color(0.20f, 0.46f, 0.21f, 1f), -4);

            // Slip-Lane Pedestrian Zebra Crosswalk centered cleanly on the Bezier road centerline (pts[23]), perpendicular to curve
            int zIdx = 23;
            Vector2 zCenter = pts[zIdx];
            Vector2 zNorm = norms[zIdx];
            float zAngleDeg = Mathf.Atan2(zNorm.y, zNorm.x) * Mathf.Rad2Deg;
            GameObject zebraGroup = new GameObject("SlipZebraGroup");
            zebraGroup.transform.SetParent(root, false);
            zebraGroup.transform.position = new Vector3(zCenter.x, zCenter.y, 0f);
            zebraGroup.transform.rotation = Quaternion.Euler(0f, 0f, zAngleDeg);
            for (float ox = -1.65f; ox <= 1.70f; ox += 0.825f)
            {
                CreateQuad(zebraGroup.transform, $"SlipStripe_{ox:F2}", new Vector3(ox, 0f, 0f), new Vector2(0.50f, 2.1f), Color.white, -6);
            }

            // Give Way Dashed Yield Line + Inverted Isosceles Yield Triangle inside asphalt at (-16.0, 118.4)
            GameObject yieldLine = CreateQuad(root, "GiveWayLine", new Vector3(-17.4f, 120.6f, 0f), new Vector2(4.0f, 0.24f), Color.white, -5);
            yieldLine.transform.rotation = Quaternion.Euler(0f, 0f, -12f);

            CreateInvertedIsoscelesTriangle(root, "GiveWayPaintedOuter", new Vector3(-16.0f, 118.4f, 0f), 1.25f, 1.30f, Color.white, -5);
            CreateCurbSign(root, new Vector3(-16.8f, 114.8f, 0f), "GIVE WAY\nYIELD TO CROSS", ThemeColors.StopRed);
        }

        private static GameObject CreateSmoothStripMesh(Transform parent, string name, Vector2[] pts, Vector2[] norms, float offsetInner, float offsetOuter, Color col, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = TrafficTown2D.Core.RuntimeSpriteLoader.CreateDefaultSpriteMaterial();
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
                verts[i * 2] = new Vector3(pts[i].x + norms[i].x * offsetInner, pts[i].y + norms[i].y * offsetInner, 0f);
                verts[i * 2 + 1] = new Vector3(pts[i].x + norms[i].x * offsetOuter, pts[i].y + norms[i].y * offsetOuter, 0f);
                normals[i * 2] = Vector3.back;
                normals[i * 2 + 1] = Vector3.back;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                cols[i * 2] = col;
                cols[i * 2 + 1] = col;
                if (i < steps)
                {
                    int b = i * 2;
                    tris[i * 6 + 0] = b; tris[i * 6 + 1] = b + 2; tris[i * 6 + 2] = b + 1;
                    tris[i * 6 + 3] = b + 1; tris[i * 6 + 4] = b + 2; tris[i * 6 + 5] = b + 3;
                }
            }
            mesh.vertices = verts; mesh.normals = normals; mesh.uv = uvs; mesh.colors = cols; mesh.triangles = tris;
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            return go;
        }

        private static GameObject CreateInvertedIsoscelesTriangle(Transform parent, string name, Vector3 pos, float width, float height, Color col, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            MeshFilter mf = go.AddComponent<MeshFilter>();
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            Material mat = TrafficTown2D.Core.RuntimeSpriteLoader.CreateDefaultSpriteMaterial();
            if (mat != null) mr.material = mat;
            mr.sortingOrder = sortingOrder;

            Mesh mesh = new Mesh();
            mesh.vertices = new Vector3[]
            {
                new Vector3(-width * 0.5f, height * 0.5f, 0f),
                new Vector3(width * 0.5f, height * 0.5f, 0f),
                new Vector3(0f, -height * 0.5f, 0f)
            };
            mesh.normals = new Vector3[] { Vector3.back, Vector3.back, Vector3.back };
            mesh.uv = new Vector2[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f) };
            mesh.colors = new Color[] { col, col, col };
            mesh.triangles = new int[] { 0, 1, 2 };
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            return go;
        }

        private static Level3TrafficLight CreateTrafficLightPost(Transform root, string name, Vector3 pos, string labelText)
        {
            GameObject post = new GameObject(name);
            post.transform.SetParent(root, false);
            post.transform.position = pos;

            CreateQuad(post.transform, "HousingBorder", Vector3.zero, new Vector2(1.45f, 3.25f), ThemeColors.White, 5);
            CreateQuad(post.transform, "HousingBody", Vector3.zero, new Vector2(1.25f, 3.05f), ThemeColors.Ink, 6);

            SpriteRenderer red = CreateCircle(post.transform, "RedLens", new Vector3(0f, 0.92f, 0f), 0.72f, Color.red, 7).GetComponent<SpriteRenderer>();
            SpriteRenderer yellow = CreateCircle(post.transform, "YellowLens", new Vector3(0f, 0.0f, 0f), 0.72f, Color.yellow, 7).GetComponent<SpriteRenderer>();
            SpriteRenderer green = CreateCircle(post.transform, "GreenLens", new Vector3(0f, -0.92f, 0f), 0.72f, Color.green, 7).GetComponent<SpriteRenderer>();

            CreateWorldText(post.transform, new Vector3(0f, 2.0f, 0f), labelText, 1.8f, ThemeColors.SunYellow, 8);

            Level3TrafficLight tl = post.AddComponent<Level3TrafficLight>();
            tl.SetAutonomous(false);
            SetPrivateField(tl, "redLens", red);
            SetPrivateField(tl, "yellowLens", yellow);
            SetPrivateField(tl, "greenLens", green);
            tl.SetState(SignalState.Red);
            return tl;
        }

        private static AdvanceStopBoxZone BuildJunction1Zones(Transform zonesRoot, Level3TrafficLight j1Light, LevelUIController levelUI)
        {
            // Stage 2: Two-Wheeler Advance Stop-Box (Y = 44.5 .. 50.5)
            GameObject boxGo = new GameObject("AdvanceStopBoxZone");
            boxGo.transform.SetParent(zonesRoot, false);
            boxGo.transform.position = new Vector3(0f, 47.5f, 0f);
            BoxCollider2D boxCol = boxGo.AddComponent<BoxCollider2D>();
            boxCol.isTrigger = true;
            boxCol.size = new Vector2(7.4f, 5.8f);

            AdvanceStopBoxZone stopBox = boxGo.AddComponent<AdvanceStopBoxZone>();
            stopBox.Configure(j1Light, levelUI, 2.2f);

            // Guidance trigger behind stopped car queue (Y = 28..44.0)
            GameObject guideGo = new GameObject("BehindCarsGuidanceZone");
            guideGo.transform.SetParent(boxGo.transform, false);
            guideGo.transform.position = new Vector3(0f, 36.0f, 0f);
            BoxCollider2D guideCol = guideGo.AddComponent<BoxCollider2D>();
            guideCol.isTrigger = true;
            guideCol.size = new Vector2(7.4f, 15.8f);
            guideGo.AddComponent<BehindQueueGuidanceRelay>().SetOwner(stopBox);

            // Stage 2 Rule B: Zebra Crosswalk Encroachment Zone (Y = 51.0 .. 54.4)
            GameObject zebraGo = new GameObject("ZebraEncroachmentZone");
            zebraGo.transform.SetParent(zonesRoot, false);
            zebraGo.transform.position = new Vector3(0f, 52.7f, 0f);
            BoxCollider2D zebraCol = zebraGo.AddComponent<BoxCollider2D>();
            zebraCol.isTrigger = true;
            zebraCol.size = new Vector2(7.6f, 3.2f);
            zebraGo.AddComponent<ZebraEncroachmentZone>().Configure(j1Light, levelUI);

            return stopBox;
        }

        private static void BuildTraffic(Transform root, Level3TrafficLight j1Light, Level3TrafficLight j2Light)
        {
            // Junction 1 Queued Vehicles (stopped behind Y = 44.5 car stop line, leaving central filter gap between X = -2.1 and +2.1!)
            SpawnNorthboundCar(root, "J1_Left_Front", -2.1f, 41.4f, j1Light, 41.6f, 4.4f, new Color(0.24f, 0.56f, 0.88f, 1f));
            SpawnNorthboundCar(root, "J1_Left_Rear", -2.1f, 35.4f, j1Light, 41.6f, 4.4f, new Color(0.84f, 0.28f, 0.24f, 1f));
            SpawnNorthboundCar(root, "J1_Right_Front", 2.1f, 41.4f, j1Light, 41.6f, 4.4f, new Color(0.94f, 0.76f, 0.20f, 1f));
            SpawnNorthboundCar(root, "J1_Right_Rear", 2.1f, 35.4f, j1Light, 41.6f, 4.4f, new Color(0.22f, 0.68f, 0.44f, 1f));

            // Junction 2 Straight-Ahead Queued Vehicles (waiting on Red at Y = 115.5)
            SpawnNorthboundCar(root, "J2_Straight_L", -1.6f, 112.2f, j2Light, 112.4f, 4.0f, new Color(0.70f, 0.36f, 0.78f, 1f));
            SpawnNorthboundCar(root, "J2_Straight_R", 1.9f, 111.5f, j2Light, 112.4f, 4.0f, new Color(0.28f, 0.48f, 0.76f, 1f));

            // Continuous Westbound (-X) Cross-Street Traffic on Y = 122.8 (merge lane) and Y = 127.6 (outer lane)
            SpawnWestboundCar(root, "Cross_Lower_1", 12f, 122.8f, 4.5f, new Color(0.86f, 0.34f, 0.28f, 1f));
            SpawnWestboundCar(root, "Cross_Lower_2", -14f, 122.8f, 4.5f, new Color(0.24f, 0.58f, 0.88f, 1f));
            SpawnWestboundCar(root, "Cross_Lower_3", -42f, 122.8f, 4.5f, new Color(0.94f, 0.74f, 0.18f, 1f));

            SpawnWestboundCar(root, "Cross_Upper_1", 20f, 127.6f, 5.4f, new Color(0.26f, 0.72f, 0.45f, 1f));
            SpawnWestboundCar(root, "Cross_Upper_2", -8f, 127.6f, 5.4f, new Color(0.66f, 0.38f, 0.76f, 1f));
            SpawnWestboundCar(root, "Cross_Upper_3", -36f, 127.6f, 5.4f, new Color(0.22f, 0.44f, 0.78f, 1f));
        }

        private static void SpawnNorthboundCar(
            Transform parent, string name, float x, float y, Level3TrafficLight light, float stopY, float speed, Color bodyColor)
        {
            GameObject go = CreateTopDownCarVisual(parent, name, new Vector3(x, y, 0f), 0f, bodyColor);
            Level13JunctionVehicle v = go.AddComponent<Level13JunctionVehicle>();
            v.ConfigureNorthbound(light, x, stopY, speed);
        }

        private static void SpawnWestboundCar(Transform parent, string name, float x, float y, float speed, Color bodyColor)
        {
            GameObject go = CreateTopDownCarVisual(parent, name, new Vector3(x, y, 0f), 90f, bodyColor);
            Level13JunctionVehicle v = go.AddComponent<Level13JunctionVehicle>();
            v.ConfigureWestboundCrossStreet(y, speed, 26f, -68f);
        }

        private static GameObject CreateTopDownCarVisual(Transform parent, string name, Vector3 pos, float zRot, Color bodyColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, zRot);

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(1.74f, 3.65f);

            string spritePath = "Assets/Resources/Sprites/Vehicles/CarBlueTopDown.png";
            if (name.Contains("Right_Front") || name.Contains("Lower_3"))
                spritePath = "Assets/Resources/Sprites/Vehicles/TaxiTopDown.png";
            else if (name.Contains("Left_Rear") || name.Contains("Lower_1") || bodyColor.r > 0.7f && bodyColor.g < 0.45f)
                spritePath = "Assets/Resources/Sprites/Vehicles/CarRedTopDown.png";
            else if (name.Contains("Upper_2"))
                spritePath = "Assets/Resources/Sprites/Vehicles/BusTopDown.png";

            Sprite vehicleSprite = RuntimeSpriteLoader.LoadSprite(spritePath);
            if (vehicleSprite != null)
            {
                CreateQuad(go.transform, "Shadow", new Vector3(0.08f, -0.08f, 0f), new Vector2(1.76f, 3.60f), new Color(0f, 0f, 0f, 0.28f), 0);
                GameObject bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(go.transform, false);
                bodyGo.transform.localScale = spritePath.Contains("BusTopDown") ? new Vector3(0.76f, 0.76f, 1f) : new Vector3(0.72f, 0.72f, 1f);
                SpriteRenderer sr = bodyGo.AddComponent<SpriteRenderer>();
                sr.sprite = vehicleSprite;
                sr.color = Color.white;
                sr.sortingOrder = 2;
            }
            else
            {
                CreateQuad(go.transform, "Shadow", new Vector3(0.08f, -0.08f, 0f), new Vector2(1.84f, 3.75f), new Color(0f, 0f, 0f, 0.30f), 0);
                CreateQuad(go.transform, "Body", Vector3.zero, new Vector2(1.72f, 3.60f), bodyColor, 1);
                CreateQuad(go.transform, "Roof", new Vector3(0f, -0.10f, 0f), new Vector2(1.34f, 1.75f), bodyColor * 0.85f, 2);
                CreateQuad(go.transform, "Windshield", new Vector3(0f, 0.85f, 0f), new Vector2(1.36f, 0.56f), new Color(0.18f, 0.28f, 0.38f, 1f), 2);
                CreateQuad(go.transform, "TailL", new Vector3(-0.56f, -1.70f, 0f), new Vector2(0.32f, 0.14f), ThemeColors.StopRed, 3);
                CreateQuad(go.transform, "TailR", new Vector3(0.56f, -1.70f, 0f), new Vector2(0.32f, 0.14f), ThemeColors.StopRed, 3);
            }
            return go;
        }

        private static Level13SlipPedestrian[] BuildSlipLanePedestrians(Transform worldRoot)
        {
            Level13SlipPedestrian ped1 = CreatePedestrian(
                worldRoot, "SlipPedestrian_1",
                new Vector3(-11.4f, 110.5f, 0f), new Vector3(-4.8f, 107.7f, 0f),
                1.65f, new Color(0.18f, 0.54f, 0.92f, 1f));
            return new[] { ped1 };
        }

        private static Level13SlipPedestrian CreatePedestrian(
            Transform parent, string name, Vector3 start, Vector3 end, float speed, Color shirtColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);

            CreateCircle(visual.transform, "Shadow", new Vector3(0.05f, -0.05f, 0f), 0.72f, new Color(0f, 0f, 0f, 0.28f), 4);
            CreateQuad(visual.transform, "Shoulders", Vector3.zero, new Vector2(0.74f, 0.36f), shirtColor, 5);
            CreateCircle(visual.transform, "Head", new Vector3(0f, 0.05f, 0f), 0.38f, new Color(0.88f, 0.70f, 0.54f, 1f), 6);
            CreateCircle(visual.transform, "Hair", new Vector3(0f, 0.02f, 0f), 0.30f, new Color(0.14f, 0.11f, 0.09f, 1f), 7);

            Level13SlipPedestrian ped = go.AddComponent<Level13SlipPedestrian>();
            ped.Configure(start, end, speed, visual.transform, 60f);
            return ped;
        }

        private static SlipLaneYieldZone BuildSlipLaneZones(Transform zonesRoot, LevelUIController levelUI, Level13SlipPedestrian[] peds)
        {
            GameObject host = new GameObject("SlipLaneYieldZone");
            host.transform.SetParent(zonesRoot, false);

            SlipLaneYieldZone slipZone = host.AddComponent<SlipLaneYieldZone>();
            slipZone.Configure(levelUI, peds, new Vector2(-11.5f, 122.5f), new Vector2(18f, 4.4f));

            // 1. Entry Signal Trigger
            CreateSlipRelay(host.transform, "EntrySignalTrigger", new Vector3(-5.6f, 91.5f, 0f), 34f, new Vector2(5.8f, 3.2f), slipZone, SlipRelayKind.SlipEntrySignal);

            // 2. Pedestrian Crosswalk Yield Trigger
            CreateSlipRelay(host.transform, "PedestrianYieldTrigger", new Vector3(-8.05f, 109.1f, 0f), 23f, new Vector2(5.8f, 5.2f), slipZone, SlipRelayKind.PedestrianCrosswalkYield);

            // 3. Give Way Approach Wait Zone
            CreateSlipRelay(host.transform, "GiveWayWaitTrigger", new Vector3(-14.6f, 118.2f, 0f), 54f, new Vector2(5.4f, 4.8f), slipZone, SlipRelayKind.GiveWayWaitZone);

            // 4. Give Way Merge Line Trigger
            CreateSlipRelay(host.transform, "GiveWayMergeLine", new Vector3(-18.5f, 122.5f, 0f), 0f, new Vector2(2.4f, 5.2f), slipZone, SlipRelayKind.GiveWayMergeLine);

            return slipZone;
        }

        private static void CreateSlipRelay(
            Transform parent, string name, Vector3 pos, float zRot, Vector2 size, SlipLaneYieldZone owner, SlipRelayKind kind)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, zRot);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;

            go.AddComponent<SlipLaneRelayTrigger>().Configure(owner, kind);
        }

        private static DestinationBayZone BuildDestinationBayZone(Transform worldRoot, Transform zonesRoot, LevelUIController levelUI)
        {
            Color curb = new Color(0.604f, 0.631f, 0.659f, 1f);
            Color bayFill = new Color(0.12f, 0.36f, 0.22f, 0.90f);

            // Destination Parking Bay on right-hand (north) curb of Westbound cross-street AFTER slip merge (-44, 132.2)
            CreateQuad(worldRoot, "DestBayCurb", new Vector3(-44f, 132.7f, 0f), new Vector2(9.2f, 4.4f), curb, -10);
            CreateQuad(worldRoot, "DestBayAsphalt", new Vector3(-44f, 132.1f, 0f), new Vector2(8.4f, 3.6f), bayFill, -8);
            CreateQuad(worldRoot, "DestBayLineL", new Vector3(-48.1f, 132.1f, 0f), new Vector2(0.16f, 3.6f), ThemeColors.SunYellow, -6);
            CreateQuad(worldRoot, "DestBayLineR", new Vector3(-39.9f, 132.1f, 0f), new Vector2(0.16f, 3.6f), ThemeColors.SunYellow, -6);
            CreateWorldText(worldRoot, new Vector3(-44f, 132.4f, 0f), "FINISH BAY\nSIGNAL RIGHT [E/X]", 1.85f, Color.white, -4);

            GameObject bayGo = new GameObject("DestinationBayZone");
            bayGo.transform.SetParent(zonesRoot, false);
            bayGo.transform.position = new Vector3(-44f, 132.1f, 0f);
            BoxCollider2D col = bayGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(8.4f, 3.8f);

            DestinationBayZone zone = bayGo.AddComponent<DestinationBayZone>();
            zone.Configure(levelUI, rightSideBay: true);
            return zone;
        }

        private static BikeController BuildPlayerBike(LevelUIController levelUI, out BikeHelmetController helmetCtrl)
        {
            GameObject bikeGo = new GameObject("Bike");
            bikeGo.tag = "Player";
            bikeGo.transform.position = new Vector3(-5.6f, -11.5f, 0f);
            bikeGo.transform.rotation = Quaternion.identity;

            Rigidbody2D rb = bikeGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D col = bikeGo.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(0.56f, 1.38f);

            CarIndicatorController indicatorCtrl = bikeGo.AddComponent<CarIndicatorController>();
            indicatorCtrl.SetAllowHazardKeyH(false);
            indicatorCtrl.SetAutoCreateLegacyIndicatorHud(false);

            BikeController bike = bikeGo.AddComponent<BikeController>();

            BikeVisualBuilder.BuildMotorcycleVisuals(
                bikeGo,
                bike,
                includePillion: false,
                out GameObject riderHelmet,
                out GameObject riderBare,
                out _,
                out _,
                out _);

            helmetCtrl = bikeGo.AddComponent<BikeHelmetController>();
            helmetCtrl.Configure(bike, levelUI, riderHelmet, riderBare, null, null, null);
            return bike;
        }

        private static void BuildUrbanScenery(Transform root)
        {
            Color[] roofs =
            {
                new Color(0.76f, 0.38f, 0.29f, 1f),
                new Color(0.42f, 0.48f, 0.56f, 1f),
                new Color(0.84f, 0.72f, 0.52f, 1f),
                new Color(0.55f, 0.62f, 0.68f, 1f)
            };

            // Northbound Avenue right-side buildings & trees
            for (int i = 0; i < 6; i++)
            {
                float y = 8f + i * 22f;
                if (Mathf.Abs(y - 59f) < 12f || Mathf.Abs(y - 125f) < 12f) continue;
                CreateQuad(root, $"BldgR_{i}", new Vector3(11.5f, y, 0f), new Vector2(7.5f, 11f), roofs[i % roofs.Length], -14);
                CreateCircle(root, $"TreeR_{i}", new Vector3(6.2f, y + 6.5f, 0f), 2.1f, new Color(0.20f, 0.46f, 0.22f, 1f), -12);
            }

            // Westbound avenue buildings along top curb (placed cleanly behind right-hand Finish Bay)
            for (int i = 0; i < 5; i++)
            {
                float x = -12f - i * 13f;
                CreateQuad(root, $"BldgW_{i}", new Vector3(x, 140.2f, 0f), new Vector2(8.5f, 7.2f), roofs[(i + 1) % roofs.Length], -14);
                if (x < -49f || x > -38f)
                {
                    CreateCircle(root, $"TreeW_{i}", new Vector3(x + 5.2f, 134.5f, 0f), 2.0f, new Color(0.22f, 0.48f, 0.23f, 1f), -12);
                }
            }
        }

        private static void CreateWestArrow(Transform root, Vector3 pos)
        {
            Color tint = new Color(1f, 1f, 1f, 0.28f);
            CreateQuad(root, "WArrowStem", pos + new Vector3(0.35f, 0f, 0f), new Vector2(1.0f, 0.16f), tint, -7);
            CreateQuad(root, "WArrowL", pos + new Vector3(-0.15f, -0.22f, 0f), new Vector2(0.65f, 0.16f), tint, -7).transform.rotation = Quaternion.Euler(0f, 0f, 40f);
            CreateQuad(root, "WArrowR", pos + new Vector3(-0.15f, 0.22f, 0f), new Vector2(0.65f, 0.16f), tint, -7).transform.rotation = Quaternion.Euler(0f, 0f, -40f);
        }

        private static Vector2 CubicBezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float u = 1f - t;
            return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
        }

        private static void CreateSolidBoundary(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = false;
        }

        private static FeedbackController BuildFeedbackBanner(Transform canvasTr, GameObject systemsHost)
        {
            GameObject fbObj = new GameObject("FeedbackBanner", typeof(RectTransform));
            fbObj.transform.SetParent(canvasTr, false);
            RectTransform rt = fbObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -16f);
            rt.sizeDelta = new Vector2(460f, 44f);

            Image img = fbObj.AddComponent<Image>();
            img.sprite = StickerAssetFactory.GetPill();
            img.type = Image.Type.Sliced;
            img.color = ThemeColors.LightSkyMist;
            img.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(fbObj, ThemeColors.SkyBlue);

            CanvasGroup cg = fbObj.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;
            TMP_Text txt = CreateUIText(fbObj.transform, "Message", "", 15f, TextAlignmentOptions.Center, ThemeColors.LightTextInk, FontStyles.Bold);
            SetStretchFull(txt.rectTransform, 16f, 6f);
            fbObj.SetActive(false);

            FeedbackController fc = GetOrAdd<FeedbackController>(systemsHost);
            SetPrivateField(fc, "bannerPanel", fbObj);
            SetPrivateField(fc, "canvasGroup", cg);
            SetPrivateField(fc, "messageText", txt);
            return fc;
        }

        private static void BuildCustomHudControls(
            Transform canvasTr,
            out TMP_Text speedTxt,
            out TMP_Text helmetTxt,
            out Image helmetBtnImg,
            out Image leftChipImg,
            out Image rightChipImg,
            out GameObject warnGo,
            out TMP_Text warnTxt)
        {
            Sprite cardSpr = StickerAssetFactory.GetCard();
            Sprite shadowSpr = StickerAssetFactory.GetCardShadow();
            Sprite pillSpr = StickerAssetFactory.GetPill();
            Sprite circleSpr = StickerAssetFactory.GetCircle();

            warnGo = CreatePanel(canvasTr, "PedestrianYieldWarningBadge", new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(490f, 42f), ThemeColors.LightCoral, pillSpr);
            StickerAssetFactory.ApplyPillOutline(warnGo, ThemeColors.Crimson);
            warnTxt = CreateUIText(warnGo.transform, "Label", "PEDESTRIAN ON SLIP-LANE CROSSWALK — STOP & YIELD!", 13f, TextAlignmentOptions.Center, ThemeColors.LightTextDanger, FontStyles.Bold);
            SetStretchFull(warnTxt.rectTransform, 10f, 4f);
            warnGo.SetActive(false);

            CreatePanel(canvasTr, "BikeSpeedoShadow", new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(150f, 76f), ThemeColors.LightCardShadow, shadowSpr)
                .GetComponent<Image>().raycastTarget = false;
            GameObject spCard = CreatePanel(canvasTr, "BikeSpeedoCard", new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(150f, 76f), ThemeColors.LightCardCream, cardSpr);
            StickerAssetFactory.ApplyCardOutline(spCard, ThemeColors.SkyBlue);

            speedTxt = CreateUIText(spCard.transform, "SpeedVal", "0", 30f, TextAlignmentOptions.MidlineLeft, ThemeColors.LightTextInk, FontStyles.Bold);
            SetRect(speedTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(76f, 34f));
            speedTxt.rectTransform.pivot = new Vector2(0f, 1f);

            TMP_Text kmhUnit = CreateUIText(spCard.transform, "Unit", "KM/H", 10.5f, TextAlignmentOptions.MidlineLeft, ThemeColors.LightTextMuted, FontStyles.Bold);
            SetRect(kmhUnit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -20f), new Vector2(48f, 18f));
            kmhUnit.rectTransform.pivot = new Vector2(0f, 1f);

            GameObject barBg = CreatePanel(spCard.transform, "SpeedBar", new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(126f, 9f), ThemeColors.LightSkyMist, StickerAssetFactory.GetProgressTrack());
            StickerAssetFactory.ApplyPillOutline(barBg, ThemeColors.SkyBlue);
            GameObject barFill = CreatePanel(barBg.transform, "Fill", new Vector2(0f, 0f), Vector2.zero, Vector2.zero, ThemeColors.Emerald, StickerAssetFactory.GetProgressFill());
            SetRect(barFill.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);

            GameObject limCircle = CreatePanel(spCard.transform, "Limit40Badge", new Vector2(1f, 0.5f), new Vector2(10f, 0f), new Vector2(46f, 46f), Color.white, StickerAssetFactory.GetSpeedLimitSign());
            limCircle.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            TMP_Text limNum = CreateUIText(limCircle.transform, "Num", "40", 19f, TextAlignmentOptions.Center, ThemeColors.Ink, FontStyles.Bold);
            SetStretchFull(limNum.rectTransform, 0f, 0f);

            GameObject helmetBtn = CreatePanel(canvasTr, "HudHelmetButton", new Vector2(1f, 0f), new Vector2(-16f, 56f), new Vector2(210f, 34f), ThemeColors.LightCoral, pillSpr);
            StickerAssetFactory.ApplyPillOutline(helmetBtn, ThemeColors.Crimson);
            helmetBtnImg = helmetBtn.GetComponent<Image>();
            helmetBtnImg.raycastTarget = true;
            Button hb = helmetBtn.AddComponent<Button>();
            Navigation hnav = hb.navigation; hnav.mode = Navigation.Mode.None; hb.navigation = hnav;
            helmetTxt = CreateUIText(helmetBtn.transform, "Label", "[H] EQUIP HELMET", 11.5f, TextAlignmentOptions.Center, ThemeColors.LightTextDanger, FontStyles.Bold);
            SetStretchFull(helmetTxt.rectTransform, 6f, 4f);

            GameObject leftChip = CreatePanel(canvasTr, "HudLeftIndicatorChip", new Vector2(1f, 0f), new Vector2(-124f, 16f), new Vector2(102f, 34f), ThemeColors.LightCardCream, pillSpr);
            StickerAssetFactory.ApplyPillOutline(leftChip, ThemeColors.SkyBlue);
            leftChipImg = leftChip.GetComponent<Image>();
            leftChipImg.raycastTarget = true;
            Button lb = leftChip.AddComponent<Button>();
            Navigation lnav = lb.navigation; lnav.mode = Navigation.Mode.None; lb.navigation = lnav;
            TMP_Text lTxt = CreateUIText(leftChip.transform, "Label", "< LEFT [Q]", 11f, TextAlignmentOptions.Center, ThemeColors.LightTextInk, FontStyles.Bold);
            SetStretchFull(lTxt.rectTransform, 4f, 2f);

            GameObject rightChip = CreatePanel(canvasTr, "HudRightIndicatorChip", new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(102f, 34f), ThemeColors.LightCardCream, pillSpr);
            StickerAssetFactory.ApplyPillOutline(rightChip, ThemeColors.SkyBlue);
            rightChipImg = rightChip.GetComponent<Image>();
            rightChipImg.raycastTarget = true;
            Button rb = rightChip.AddComponent<Button>();
            Navigation rnav = rb.navigation; rnav.mode = Navigation.Mode.None; rb.navigation = rnav;
            TMP_Text rTxt = CreateUIText(rightChip.transform, "Label", "RIGHT [E] >", 11f, TextAlignmentOptions.Center, ThemeColors.LightTextInk, FontStyles.Bold);
            SetStretchFull(rTxt.rectTransform, 4f, 2f);

            helmetBtn.SetActive(false);
            leftChip.SetActive(false);
            rightChip.SetActive(false);
        }

        private static GameObject CreateCurbSign(Transform root, Vector3 pos, string text, Color badgeColor)
        {
            GameObject sign = new GameObject("CurbSign");
            sign.transform.SetParent(root, false);
            sign.transform.position = pos;
            CreateQuad(sign.transform, "Border", Vector3.zero, new Vector2(2.8f, 1.45f), ThemeColors.Ink, 4);
            CreateQuad(sign.transform, "Face", Vector3.zero, new Vector2(2.6f, 1.25f), badgeColor, 5);
            CreateWorldText(sign.transform, Vector3.zero, text, 1.75f, Color.white, 6);
            return sign;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos, Vector2 size, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = go.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : GetRoundedBoxSprite();
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        private static TMP_Text CreateUIText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color, FontStyles style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = StickerHUDHelper.GetFont();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateQuad(Transform parent, string name, Vector3 localPos, Vector2 scale, Color color, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetWhiteQuadSprite();
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static GameObject CreateCircle(Transform parent, string name, Vector3 localPos, float diameter, Color color, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(diameter, diameter, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetCircleSprite();
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static GameObject CreateRightTriangle(Transform parent, string name, Vector3 localPos, Vector2 scale, Color color, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetRightTriangleSprite();
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static void CreateWorldText(Transform parent, Vector3 localPos, string text, float fontSize, Color color, int sortingOrder)
        {
            GameObject go = new GameObject("WorldText");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            TMP_FontAsset font = StickerHUDHelper.GetFont();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.sortingOrder = sortingOrder;
            RectTransform rt = tmp.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(12f, 4f);
        }

        private static Sprite GetWhiteQuadSprite()
        {
            if (whiteQuadSprite != null) return whiteQuadSprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            whiteQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return whiteQuadSprite;
        }

        private static Sprite GetCircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((r - d) * 1.5f)));
                }
            }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return circleSprite;
        }

        private static Sprite GetRightTriangleSprite()
        {
            if (rightTriangleSprite != null) return rightTriangleSprite;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Right triangle with hypotenuse from (0, size) to (size, 0), filled in bottom-left
                    bool inside = (x + y) < size;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            rightTriangleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return rightTriangleSprite;
        }

        private static Sprite GetRoundedBoxSprite()
        {
            if (roundedBoxSprite != null) return roundedBoxSprite;
            roundedBoxSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return roundedBoxSprite;
        }

        private static void SetRect(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void SetStretchFull(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            if (target == null) return;
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (fi != null) fi.SetValue(target, value);
        }
    }
}
