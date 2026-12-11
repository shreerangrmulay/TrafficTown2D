using System;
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
using TrafficTown2D.Level11;
using TrafficTown2D.Player;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level12
{
    /// <summary>
    /// Self-bootstrapping builder for Level 12: No Lane-Splitting & Zig-Zag Discipline.
    /// Builds the 3-lane one-way Northbound (+Y) urban arterial road, roadside Start Bay,
    /// dashed & solid white lane-divider triggers, 2-second safe-gap sensor, stationary hazard van,
    /// lane-locked moving/queued traffic, top-down motorcycle, sticker HUD, and Level12Manager wiring.
    /// Safe to run both at runtime (AfterSceneLoad) and via Editor baker (Level12Setup).
    /// </summary>
    public class Level12Bootstrap : MonoBehaviour
    {
        public const string SceneName = "Level12";
        public const string VersionMarkerName = "Level12_BikeArterial_v2";

        private static Sprite whiteQuadSprite;
        private static Sprite circleSprite;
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
                try { EnsureLevel12Scene(); }
                catch (System.Exception ex) { Debug.LogException(ex); }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.name == SceneName)
            {
                try { EnsureLevel12Scene(); }
                catch (System.Exception ex) { Debug.LogException(ex); }
            }
        }

        private static bool isEnsuringScene;

        public static void EnsureLevel12Scene()
        {
            if (isEnsuringScene) return;
            isEnsuringScene = true;
            try
            {
                EnsureLevel12SceneInternal();
            }
            finally
            {
                isEnsuringScene = false;
            }
        }

        private static void EnsureLevel12SceneInternal()
        {
            if (GameObject.Find(VersionMarkerName) != null)
            {
                LevelIntroController.HealRuntimeCanvasAndInput("Level12_Canvas");
                return;
            }

            ClearLegacySceneObjects();

            GameObject marker = new GameObject(VersionMarkerName);
            marker.transform.position = Vector3.zero;

            Camera cam = EnsureCamera();
            EnsureGlobalLight2D();
            EnsureEventSystem();

            // Shared persistent Services host (kept separate from Level12_Systems so DontDestroyOnLoad never destroys scene systems)
            GameObject services = GameObject.Find("Services") ?? new GameObject("Services");
            SceneLoader sceneLoader = SceneLoader.Instance ?? FindAnyObjectByType<SceneLoader>() ?? GetOrAdd<SceneLoader>(services);
            EnsureGameManager(services);

            // Shared Core Systems Host (scene-local, always active so coroutines run reliably)
            GameObject systems = new GameObject("Level12_Systems");
            ScoreManager scoreManager = GetOrAdd<ScoreManager>(systems);
            Level12DisciplineTracker tracker = GetOrAdd<Level12DisciplineTracker>(systems);

            // Canvas + Sticker HUD
            GameObject canvasGo = CreateCanvas("Level12_Canvas");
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
                out GameObject gapWarnGo,
                out TMP_Text gapWarnTxt);

            Level11EndQuizModal quizModal = null;

            // World Geometry & Props
            Transform worldRoot = new GameObject("Level12_World").transform;
            BuildRoadAndScenery(worldRoot);

            // Lane Divider Triggers
            Transform dividersRoot = new GameObject("Level12_Dividers").transform;
            BuildLaneDividerTriggers(dividersRoot, levelUI, tracker);

            // Stage 4 Stationary Breakdown Van + Pass Zone
            HazardObstacleVehicle hazardVehicle = BuildHazardVanObstacle(worldRoot, levelUI);

            // Arterial AI Traffic + Intersection Queue
            Transform trafficRoot = new GameObject("Level12_Traffic").transform;
            BuildArterialTraffic(trafficRoot);

            // Player Motorcycle + Helmet + SafeDistanceSensor
            BikeController bike = BuildPlayerBike(
                levelUI,
                out BikeHelmetController helmetCtrl,
                out SafeDistanceSensor distanceSensor);

            tracker.BindBike(bike);

            // Level12 Coordinator
            Level12Manager mgr = GetOrAdd<Level12Manager>(systems);
            mgr.Configure(
                bike,
                helmetCtrl,
                tracker,
                distanceSensor,
                hazardVehicle,
                levelUI,
                scoreManager,
                cam,
                speedTxt,
                helmetTxt,
                helmetBtnImg,
                leftChipImg,
                rightChipImg,
                gapWarnGo,
                gapWarnTxt,
                quizModal);

            levelUI.EnsureStickerHUD();
        }

        private static void ClearLegacySceneObjects()
        {
            string[] staleNames =
            {
                "Level12_World", "Level12_Dividers", "Level12_Traffic",
                "Level12_Systems", "Level12_Canvas", "Bike", "Global Light 2D"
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
            cam.orthographicSize = 9.5f;
            cam.backgroundColor = new Color(0.24f, 0.48f, 0.24f, 1f);
            cam.transform.position = new Vector3(0f, -6f, -10f);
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
            if (es == null)
            {
                es = new GameObject("EventSystem").AddComponent<EventSystem>();
            }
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
            GameManager existing = FindAnyObjectByType<GameManager>();
            if (existing == null)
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

        private static void BuildRoadAndScenery(Transform root)
        {
            Color grass = new Color(0.243f, 0.478f, 0.243f, 1f);       // #3E7A3E
            Color asphalt = new Color(0.149f, 0.169f, 0.188f, 1f);    // #262B30
            Color bayAsphalt = new Color(0.20f, 0.23f, 0.26f, 1f);
            Color curb = new Color(0.604f, 0.631f, 0.659f, 1f);       // #9AA1A8
            Color stopZoneFill = new Color(0.12f, 0.34f, 0.21f, 0.85f);

            // Grass backdrop
            CreateQuad(root, "GrassGround", new Vector3(0f, 90f, 0f), new Vector2(70f, 250f), grass, -20);

            // Sidewalk Curbs
            CreateQuad(root, "LeftCurb", new Vector3(-6.05f, 86.5f, 0f), new Vector2(1.0f, 217f), curb, -10);
            CreateQuad(root, "RightCurb", new Vector3(6.05f, 86.5f, 0f), new Vector2(1.0f, 217f), curb, -10);

            // Main 3-Lane Northbound Asphalt (X = -5.55 .. +5.55, Y = -22 .. 195)
            CreateQuad(root, "ArterialAsphalt", new Vector3(0f, 86.5f, 0f), new Vector2(11.1f, 217f), asphalt, -9);

            // Left Roadside Bike Start Bay (X = -7.25, Y = -11.5; overlaps arterial edge seamlessly)
            CreateQuad(root, "StartBayCurb", new Vector3(-7.4f, -11.5f, 0f), new Vector2(3.8f, 11.4f), curb, -10);
            CreateQuad(root, "StartBayAsphalt", new Vector3(-7.25f, -11.5f, 0f), new Vector2(3.5f, 10.2f), bayAsphalt, -8);
            CreateQuad(root, "StartBayBorder", new Vector3(-7.3f, -16.4f, 0f), new Vector2(3.2f, 0.16f), ThemeColors.SunYellow, -7);
            CreateQuad(root, "StartBayBorderTop", new Vector3(-7.3f, -6.6f, 0f), new Vector2(3.2f, 0.16f), ThemeColors.SunYellow, -7);
            CreateWorldText(root, new Vector3(-7.3f, -14.8f, 0f), "BIKE START BAY\n[H] HELMET", 2.0f, ThemeColors.SunYellow, -5);

            // Directional Northbound Lane Arrows
            float[] arrowYs = { 6f, 34f, 64f, 108f, 140f };
            float[] laneXs = { -3.7f, 0.0f, 3.7f };
            for (int i = 0; i < arrowYs.Length; i++)
            {
                for (int l = 0; l < laneXs.Length; l++)
                {
                    CreateNorthArrow(root, new Vector3(laneXs[l], arrowYs[i], 0f));
                }
            }

            // Stage 2 Dashed White Lane Dividers (Y = 0 .. 124) at X = -1.85 and +1.85
            for (float y = 1.5f; y < 123f; y += 4.4f)
            {
                CreateQuad(root, $"DashL_{y:F0}", new Vector3(-1.85f, y, 0f), new Vector2(0.14f, 2.2f), Color.white, -6);
                CreateQuad(root, $"DashR_{y:F0}", new Vector3(1.85f, y, 0f), new Vector2(0.14f, 2.2f), Color.white, -6);
            }

            // Stage 5 Continuous Solid White Lines (Y = 124 .. 173.8) trimmed cleanly before Stop Line
            CreateQuad(root, "SolidDividerLeft", new Vector3(-1.85f, 148.9f, 0f), new Vector2(0.22f, 49.8f), Color.white, -5);
            CreateQuad(root, "SolidDividerRight", new Vector3(1.85f, 148.9f, 0f), new Vector2(0.22f, 49.8f), Color.white, -5);

            // Solid Curb Boundary Colliders (keep bike on road + Start Bay with zero vertical exit gap)
            CreateSolidBoundary(root, "BoundLeftLower", new Vector2(-9.1f, -11.5f), new Vector2(1.0f, 12.5f));
            CreateSolidBoundary(root, "BoundStartBayTop", new Vector2(-7.4f, -5.8f), new Vector2(3.8f, 1.0f));
            CreateSolidBoundary(root, "BoundLeftMain", new Vector2(-6.05f, 94.3f), new Vector2(1.0f, 201.4f));
            CreateSolidBoundary(root, "BoundRightMain", new Vector2(6.05f, 86.5f), new Vector2(1.0f, 217f));
            CreateSolidBoundary(root, "BoundBottom", new Vector2(-2f, -19.0f), new Vector2(18f, 1.2f));
            CreateSolidBoundary(root, "BoundTop", new Vector2(0f, 175.0f), new Vector2(14f, 1.2f));

            // Road Stencil & Curb Warning Signboards at Y = 124 (no thick red road bar)
            CreateWorldText(root, new Vector3(-3.7f, 128.0f, 0f), "NO LANE\nCHANGE", 1.75f, new Color(1f, 1f, 1f, 0.72f), -5);
            CreateWorldText(root, new Vector3(0.0f, 128.0f, 0f), "SOLID\nLINE", 1.75f, new Color(1f, 1f, 1f, 0.72f), -5);
            CreateWorldText(root, new Vector3(3.7f, 128.0f, 0f), "STAY IN\nLANE", 1.75f, new Color(1f, 1f, 1f, 0.72f), -5);
            CreateCurbSignboard(root, new Vector3(-7.8f, 124f, 0f), "NO LANE CHANGE\nSOLID LINE", ThemeColors.StopRed);
            CreateCurbSignboard(root, new Vector3(7.8f, 124f, 0f), "NO LANE CHANGE\nSOLID LINE", ThemeColors.StopRed);

            // Speed Limit 40 Signs
            CreateSpeedLimitSign(root, new Vector3(7.4f, 16f, 0f), "40");
            CreateSpeedLimitSign(root, new Vector3(7.4f, 108f, 0f), "40");

            // Zebra Crosswalk ahead of Hazard Van at Y = 98
            for (float x = -4.5f; x <= 4.6f; x += 1.5f)
            {
                CreateQuad(root, $"MidCrosswalk_{x:F1}", new Vector3(x, 98f, 0f), new Vector2(0.85f, 2.8f), new Color(0.95f, 0.95f, 0.95f, 0.92f), -6);
            }

            // Stage 5 Destination Stop Zone (Y = 156 .. 166.8) behind queue cars
            CreateQuad(root, "JunctionStopZone", new Vector3(0f, 161.4f, 0f), new Vector2(10.4f, 10.8f), stopZoneFill, -7);
            CreateQuad(root, "StopZoneLineBot", new Vector3(0f, 156.0f, 0f), new Vector2(10.4f, 0.18f), ThemeColors.GoGreen, -5);
            CreateQuad(root, "StopZoneLineTop", new Vector3(0f, 166.8f, 0f), new Vector2(10.4f, 0.18f), ThemeColors.GoGreen, -5);
            CreateWorldText(root, new Vector3(0f, 160.5f, 0f), "STOP SAFELY HERE\n(RED/AMBER SIGNAL)", 2.3f, Color.white, -4);

            // Intersection Stop Line, Crosswalk & Signal Gantry (Y = 174 .. 181)
            CreateQuad(root, "IntersectionStopLine", new Vector3(0f, 174f, 0f), new Vector2(11.1f, 0.36f), Color.white, -5);
            for (float x = -4.5f; x <= 4.6f; x += 1.5f)
            {
                CreateQuad(root, $"EndCrosswalk_{x:F1}", new Vector3(x, 176.8f, 0f), new Vector2(0.85f, 3.0f), Color.white, -6);
            }
            BuildSignalGantry(root, 180.5f);

            // Urban Buildings & Trees along both sides
            BuildUrbanBuildingsAndTrees(root);
        }

        private static void CreateNorthArrow(Transform root, Vector3 pos)
        {
            Color tint = new Color(1f, 1f, 1f, 0.25f);
            CreateQuad(root, "ArrowStem", pos + new Vector3(0f, -0.35f, 0f), new Vector2(0.18f, 1.0f), tint, -7);
            CreateQuad(root, "ArrowHeadL", pos + new Vector3(-0.22f, 0.15f, 0f), new Vector2(0.18f, 0.65f), tint, -7).transform.rotation = Quaternion.Euler(0f, 0f, -40f);
            CreateQuad(root, "ArrowHeadR", pos + new Vector3(0.22f, 0.15f, 0f), new Vector2(0.18f, 0.65f), tint, -7).transform.rotation = Quaternion.Euler(0f, 0f, 40f);
        }

        private static void CreateCurbSignboard(Transform root, Vector3 pos, string text, Color badgeColor)
        {
            GameObject sign = new GameObject("CurbSign");
            sign.transform.SetParent(root, false);
            sign.transform.position = pos;
            CreateQuad(sign.transform, "BoardBorder", Vector3.zero, new Vector2(2.6f, 1.35f), ThemeColors.Ink, 4);
            CreateQuad(sign.transform, "BoardFace", Vector3.zero, new Vector2(2.4f, 1.15f), badgeColor, 5);
            CreateWorldText(sign.transform, Vector3.zero, text, 1.75f, Color.white, 6);
        }

        private static void CreateSpeedLimitSign(Transform root, Vector3 pos, string limit)
        {
            GameObject sign = new GameObject("SpeedLimit40");
            sign.transform.SetParent(root, false);
            sign.transform.position = pos;
            CreateCircle(sign.transform, "InkRing", Vector3.zero, 1.55f, ThemeColors.Ink, 4);
            CreateCircle(sign.transform, "RedRing", Vector3.zero, 1.42f, ThemeColors.StopRed, 5);
            CreateCircle(sign.transform, "WhiteFace", Vector3.zero, 1.08f, Color.white, 6);
            CreateWorldText(sign.transform, Vector3.zero, limit, 3.0f, ThemeColors.Ink, 7);
        }

        private static void BuildSignalGantry(Transform root, float y)
        {
            GameObject gantry = new GameObject("SignalGantry");
            gantry.transform.SetParent(root, false);
            gantry.transform.position = new Vector3(0f, y, 0f);

            CreateQuad(gantry.transform, "PostL", new Vector3(-6.1f, 0f, 0f), new Vector2(0.35f, 0.8f), new Color(0.25f, 0.28f, 0.32f, 1f), 6);
            CreateQuad(gantry.transform, "PostR", new Vector3(6.1f, 0f, 0f), new Vector2(0.35f, 0.8f), new Color(0.25f, 0.28f, 0.32f, 1f), 6);
            CreateQuad(gantry.transform, "CrossBar", Vector3.zero, new Vector2(12.4f, 0.45f), new Color(0.22f, 0.25f, 0.28f, 1f), 6);

            float[] headXs = { -3.7f, 0f, 3.7f };
            for (int i = 0; i < headXs.Length; i++)
            {
                Vector3 c = new Vector3(headXs[i], 0f, 0f);
                CreateQuad(gantry.transform, $"SignalBox_{i}", c, new Vector2(1.4f, 0.85f), ThemeColors.Ink, 7);
                CreateCircle(gantry.transform, $"RedLight_{i}", c + new Vector3(-0.38f, 0f, 0f), 0.38f, ThemeColors.StopRed, 8);
                CreateCircle(gantry.transform, $"AmberLight_{i}", c + new Vector3(0.0f, 0f, 0f), 0.38f, ThemeColors.Amber, 8);
                CreateCircle(gantry.transform, $"GreenOff_{i}", c + new Vector3(0.38f, 0f, 0f), 0.34f, new Color(0.15f, 0.22f, 0.15f, 1f), 8);
            }
        }

        private static void BuildUrbanBuildingsAndTrees(Transform root)
        {
            Color[] roofColors =
            {
                new Color(0.76f, 0.38f, 0.29f, 1f),
                new Color(0.42f, 0.48f, 0.56f, 1f),
                new Color(0.84f, 0.72f, 0.52f, 1f),
                new Color(0.55f, 0.62f, 0.68f, 1f)
            };

            int idx = 0;
            for (float y = -6f; y <= 178f; y += 18f)
            {
                // Left Buildings (skip right at Start Bay Y = -14..0)
                if (y > 4f)
                {
                    Color rcL = roofColors[idx % roofColors.Length];
                    CreateQuad(root, $"BldgL_{idx}", new Vector3(-13.2f, y, 0f), new Vector2(7.6f, 11.5f), rcL, -14);
                    CreateQuad(root, $"BldgLAc_{idx}", new Vector3(-13.2f, y + 1.2f, 0f), new Vector2(2.6f, 2.2f), new Color(0.28f, 0.32f, 0.36f, 1f), -13);
                }

                // Right Buildings
                Color rcR = roofColors[(idx + 1) % roofColors.Length];
                CreateQuad(root, $"BldgR_{idx}", new Vector3(13.2f, y, 0f), new Vector2(7.6f, 11.5f), rcR, -14);
                CreateQuad(root, $"BldgRAc_{idx}", new Vector3(13.2f, y - 1.0f, 0f), new Vector2(2.6f, 2.2f), new Color(0.28f, 0.32f, 0.36f, 1f), -13);

                // Trees along grass edge
                if (y > 2f)
                {
                    CreateCircle(root, $"TreeL_{idx}", new Vector3(-7.7f, y + 7f, 0f), 2.2f, new Color(0.18f, 0.42f, 0.19f, 1f), -12);
                    CreateCircle(root, $"TreeLIn_{idx}", new Vector3(-7.5f, y + 7.2f, 0f), 1.45f, new Color(0.28f, 0.58f, 0.29f, 1f), -11);
                }
                CreateCircle(root, $"TreeR_{idx}", new Vector3(7.7f, y + 7f, 0f), 2.2f, new Color(0.18f, 0.42f, 0.19f, 1f), -12);
                CreateCircle(root, $"TreeRIn_{idx}", new Vector3(7.5f, y + 7.2f, 0f), 1.45f, new Color(0.28f, 0.58f, 0.29f, 1f), -11);

                idx++;
            }
        }

        private static void BuildLaneDividerTriggers(Transform root, LevelUIController levelUI, Level12DisciplineTracker tracker)
        {
            // Dashed dividers (Y = 0 .. 124)
            CreateDividerTrigger(root, "DashedDivider_1_2", -1.85f, 62f, 124f, false, 1, 2, levelUI, tracker);
            CreateDividerTrigger(root, "DashedDivider_2_3", 1.85f, 62f, 124f, false, 2, 3, levelUI, tracker);

            // Solid white dividers (Y = 124 .. 176)
            CreateDividerTrigger(root, "SolidDivider_1_2", -1.85f, 150f, 52f, true, 1, 2, levelUI, tracker);
            CreateDividerTrigger(root, "SolidDivider_2_3", 1.85f, 150f, 52f, true, 2, 3, levelUI, tracker);
        }

        private static void CreateDividerTrigger(
            Transform parent,
            string name,
            float x,
            float centerY,
            float height,
            bool isSolid,
            int fromLane,
            int toLane,
            LevelUIController levelUI,
            Level12DisciplineTracker tracker)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, centerY, 0f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.14f, height);

            LaneDividerTrigger trigger = go.AddComponent<LaneDividerTrigger>();
            trigger.Configure(isSolid, fromLane, toLane, levelUI, tracker);
        }

        private static HazardObstacleVehicle BuildHazardVanObstacle(Transform worldRoot, LevelUIController levelUI)
        {
            GameObject vanGo = new GameObject("HazardDeliveryVan");
            vanGo.transform.SetParent(worldRoot, false);
            vanGo.transform.position = new Vector3(-3.7f, 82f, 0f);

            Rigidbody2D rb = vanGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            BoxCollider2D col = vanGo.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(2.0f, 4.3f);

            // Breakdown Van Top-Down Art
            CreateQuad(vanGo.transform, "Shadow", new Vector3(0.08f, -0.08f, 0f), new Vector2(2.1f, 4.4f), new Color(0f, 0f, 0f, 0.35f), 0);
            CreateQuad(vanGo.transform, "VanBody", Vector3.zero, new Vector2(1.96f, 4.2f), new Color(0.94f, 0.94f, 0.96f, 1f), 1);
            CreateQuad(vanGo.transform, "Stripe", Vector3.zero, new Vector2(1.98f, 0.45f), new Color(0.95f, 0.46f, 0.12f, 1f), 2);
            CreateQuad(vanGo.transform, "Windshield", new Vector3(0f, 1.35f, 0f), new Vector2(1.58f, 0.65f), new Color(0.22f, 0.35f, 0.48f, 1f), 2);
            CreateQuad(vanGo.transform, "RoofRack", new Vector3(0f, -0.45f, 0f), new Vector2(1.45f, 2.2f), new Color(0.82f, 0.85f, 0.88f, 1f), 2);

            SpriteRenderer[] lamps = new SpriteRenderer[4];
            Vector3[] lampOffsets =
            {
                new Vector3(-0.82f, 1.98f, 0f),
                new Vector3(0.82f, 1.98f, 0f),
                new Vector3(-0.82f, -1.98f, 0f),
                new Vector3(0.82f, -1.98f, 0f)
            };
            for (int i = 0; i < 4; i++)
            {
                lamps[i] = CreateCircle(vanGo.transform, $"HazardLamp_{i}", lampOffsets[i], 0.34f, ThemeColors.Amber, 4).GetComponent<SpriteRenderer>();
            }

            // Warning Triangle placed on Lane 1 behind the broken-down van
            GameObject tri = new GameObject("WarningTriangle");
            tri.transform.SetParent(worldRoot, false);
            tri.transform.position = new Vector3(-3.7f, 75.5f, 0f);
            CreateQuad(tri.transform, "TriBase", Vector3.zero, new Vector2(1.1f, 0.9f), ThemeColors.StopRed, 1);
            CreateWorldText(tri.transform, Vector3.zero, "!", 2.5f, Color.white, 2);

            HazardObstacleVehicle hazard = vanGo.AddComponent<HazardObstacleVehicle>();
            hazard.Configure(lamps, levelUI);

            // Overtake Monitoring Pass Zone spanning Lane 2 & Lane 3 beside the hazard van (X = -2.25..+5.25, Y = 74..94)
            GameObject passZone = new GameObject("HazardPassZone");
            passZone.transform.SetParent(vanGo.transform, false);
            passZone.transform.localPosition = new Vector3(5.2f, 2.0f, 0f); // World X = +1.5, Y = 84
            BoxCollider2D passCol = passZone.AddComponent<BoxCollider2D>();
            passCol.isTrigger = true;
            passCol.size = new Vector2(7.5f, 20f);
            HazardPassZoneRelay relay = passZone.AddComponent<HazardPassZoneRelay>();
            relay.SetOwner(hazard);

            return hazard;
        }

        private static void BuildArterialTraffic(Transform root)
        {
            // Lane 1 (-3.7f)
            SpawnTrafficVehicle(root, "Traffic_L1_AutoStart", -3.7f, -24f, 4.4f, 166f, false, isAuto: true, new Color(0.18f, 0.72f, 0.42f, 1f));
            SpawnTrafficVehicle(root, "Traffic_L1_Ahead", -3.7f, 108f, 4.4f, 166f, false, isAuto: false, new Color(0.24f, 0.56f, 0.86f, 1f));
            SpawnTrafficVehicle(root, "Queue_L1", -3.7f, 171.2f, 0f, 171.2f, true, isAuto: false, new Color(0.84f, 0.28f, 0.24f, 1f));

            // Lane 2 (0.0f)
            SpawnTrafficVehicle(root, "Traffic_L2_Mid", 0.0f, 18f, 4.7f, 166f, false, isAuto: false, new Color(0.92f, 0.72f, 0.22f, 1f));
            SpawnTrafficVehicle(root, "Traffic_L2_Upper", 0.0f, 112f, 4.7f, 166f, false, isAuto: true, new Color(0.18f, 0.72f, 0.42f, 1f));
            SpawnTrafficVehicle(root, "Queue_L2", 0.0f, 171.2f, 0f, 171.2f, true, isAuto: false, new Color(0.32f, 0.62f, 0.88f, 1f));

            // Lane 3 (+3.7f - Fast outer lane)
            SpawnTrafficVehicle(root, "Traffic_L3_Fast1", 3.7f, 8f, 5.6f, 166f, false, isAuto: false, new Color(0.75f, 0.35f, 0.78f, 1f));
            SpawnTrafficVehicle(root, "Traffic_L3_Fast2", 3.7f, 56f, 5.6f, 166f, false, isAuto: false, new Color(0.26f, 0.44f, 0.78f, 1f));
            SpawnTrafficVehicle(root, "Traffic_L3_OvertakeBlock", 3.7f, 90f, 5.6f, 166f, false, isAuto: false, new Color(0.86f, 0.42f, 0.22f, 1f));
            SpawnTrafficVehicle(root, "Queue_L3", 3.7f, 171.2f, 0f, 171.2f, true, isAuto: false, new Color(0.95f, 0.68f, 0.16f, 1f));
        }

        private static void SpawnTrafficVehicle(
            Transform parent,
            string name,
            float laneX,
            float y,
            float speed,
            float stopY,
            bool stationary,
            bool isAuto,
            Color bodyColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(laneX, y, 0f);

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            float width = isAuto ? 1.48f : 1.76f;
            float length = isAuto ? 2.75f : 3.7f;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(width, length);

            CreateQuad(go.transform, "Shadow", new Vector3(0.08f, -0.08f, 0f), new Vector2(width + 0.1f, length + 0.1f), new Color(0f, 0f, 0f, 0.32f), 0);
            CreateQuad(go.transform, "Body", Vector3.zero, new Vector2(width, length), bodyColor, 1);

            if (isAuto)
            {
                // Auto-rickshaw yellow canopy + black top
                CreateQuad(go.transform, "Canopy", new Vector3(0f, -0.15f, 0f), new Vector2(width * 0.88f, length * 0.68f), ThemeColors.SunYellow, 2);
                CreateQuad(go.transform, "Windshield", new Vector3(0f, length * 0.28f, 0f), new Vector2(width * 0.72f, 0.42f), new Color(0.18f, 0.28f, 0.36f, 1f), 2);
            }
            else
            {
                CreateQuad(go.transform, "Roof", new Vector3(0f, -0.12f, 0f), new Vector2(width * 0.78f, length * 0.48f), bodyColor * 0.85f, 2);
                CreateQuad(go.transform, "Windshield", new Vector3(0f, length * 0.22f, 0f), new Vector2(width * 0.78f, 0.56f), new Color(0.18f, 0.28f, 0.38f, 1f), 2);
            }

            // Taillights
            CreateQuad(go.transform, "TailL", new Vector3(-width * 0.32f, -length * 0.47f, 0f), new Vector2(0.32f, 0.14f), ThemeColors.StopRed, 3);
            CreateQuad(go.transform, "TailR", new Vector3(width * 0.32f, -length * 0.47f, 0f), new Vector2(0.32f, 0.14f), ThemeColors.StopRed, 3);

            Level12ArterialTrafficVehicle vehicle = go.AddComponent<Level12ArterialTrafficVehicle>();
            vehicle.Configure(speed, laneX, stopY, stationary);
        }

        private static BikeController BuildPlayerBike(
            LevelUIController levelUI,
            out BikeHelmetController helmetCtrl,
            out SafeDistanceSensor distanceSensor)
        {
            GameObject bikeGo = new GameObject("Bike");
            bikeGo.tag = "Player";
            bikeGo.transform.position = new Vector3(-7.3f, -12f, 0f);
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

            // Child SafeDistanceSensor (2-Second Forward Gap Trigger)
            GameObject sensorGo = new GameObject("SafeDistanceSensor");
            sensorGo.transform.SetParent(bikeGo.transform, false);
            sensorGo.transform.localPosition = Vector3.zero;
            sensorGo.AddComponent<BoxCollider2D>().isTrigger = true;
            distanceSensor = sensorGo.AddComponent<SafeDistanceSensor>();
            distanceSensor.Configure(bike, levelUI);

            return bike;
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
            out GameObject gapWarnGo,
            out TMP_Text gapWarnTxt)
        {
            Sprite cardSpr = StickerAssetFactory.GetCard();
            Sprite shadowSpr = StickerAssetFactory.GetCardShadow();
            Sprite pillSpr = StickerAssetFactory.GetPill();
            Sprite circleSpr = StickerAssetFactory.GetCircle();

            // Top-center 2-second safe gap warning pill (inactive by default)
            gapWarnGo = CreatePanel(canvasTr, "SafeGapWarningBadge", new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(460f, 42f), ThemeColors.Crimson, pillSpr);
            StickerAssetFactory.ApplyPillOutline(gapWarnGo, ThemeColors.Crimson);
            gapWarnTxt = CreateUIText(gapWarnGo.transform, "Label", "MAINTAIN 2-SECOND BRAKING GAP!", 13.5f, TextAlignmentOptions.Center, ThemeColors.LightTextDanger, FontStyles.Bold);
            SetStretchFull(gapWarnTxt.rectTransform, 10f, 4f);
            gapWarnGo.SetActive(false);

            // Compact Bottom-Left Sticker Speedometer Card (150x76 px)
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

            // Bottom-right Helmet toggle pill + Left/Right Indicator chips cleanly outside road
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

        private static void CreateSolidBoundary(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = false;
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
                    float alpha = Mathf.Clamp01((r - d) * 1.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return circleSprite;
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
