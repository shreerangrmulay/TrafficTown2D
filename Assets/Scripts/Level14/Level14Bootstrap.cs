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

namespace TrafficTown2D.Level14
{
    /// <summary>
    /// Self-bootstrapping builder for Level 14: Heavy Vehicle Blind-Spot ("No-Zone") & Right-Side Overtake.
    /// Builds the 2-lane highway connector road with Start Bay, left-shoulder gap section,
    /// sweeping blind curve with solid center line + horn signage, broken-line overtake straightaway,
    /// heavy trucks & buses with 4-sided translucent No-Zone overlays, oncoming traffic,
    /// Rest Bay destination, motorcycle + helmet + horn, and Sticker HUD.
    /// </summary>
    public class Level14Bootstrap : MonoBehaviour
    {
        public const string SceneName = "Level14";
        public const string VersionMarkerName = "Level14_BlindSpotHighway_v2";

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
                try { EnsureLevel14Scene(); }
                catch (System.Exception ex) { Debug.LogException(ex); }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.name == SceneName)
            {
                try { EnsureLevel14Scene(); }
                catch (System.Exception ex) { Debug.LogException(ex); }
            }
        }

        private static bool isEnsuringScene;

        public static void EnsureLevel14Scene()
        {
            if (isEnsuringScene) return;
            isEnsuringScene = true;
            try
            {
                EnsureLevel14SceneInternal();
            }
            finally
            {
                isEnsuringScene = false;
            }
        }

        private static void EnsureLevel14SceneInternal()
        {
            if (GameObject.Find(VersionMarkerName) != null)
            {
                LevelIntroController.HealRuntimeCanvasAndInput("Level14_Canvas");
                return;
            }

            ClearLegacySceneObjects();

            GameObject marker = new GameObject(VersionMarkerName);
            marker.transform.position = Vector3.zero;

            Camera cam = EnsureCamera();
            EnsureGlobalLight2D();
            EnsureEventSystem();

            // Shared persistent Services host (separate from Level14_Systems so DontDestroyOnLoad never destroys scene systems)
            GameObject services = GameObject.Find("Services") ?? new GameObject("Services");
            SceneLoader sceneLoader = SceneLoader.Instance ?? FindAnyObjectByType<SceneLoader>() ?? GetOrAdd<SceneLoader>(services);
            EnsureGameManager(services);

            // Scene-local systems host (always active so coroutines run reliably)
            GameObject systems = new GameObject("Level14_Systems");
            ScoreManager scoreManager = GetOrAdd<ScoreManager>(systems);

            // Canvas + Sticker HUD
            GameObject canvasGo = CreateCanvas("Level14_Canvas");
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
                out Image hornBtnImg,
                out GameObject warnGo,
                out TMP_Text warnTxt);

            Level11EndQuizModal quizModal = null;

            // Highway World Geometry & Rest Bay
            Transform worldRoot = new GameObject("Level14_World").transform;
            BuildHighwayAndCurveScenery(worldRoot);
            DestinationBayZone destBay = BuildRestBayZone(worldRoot, levelUI);

            // Heavy Trucks / Buses (with 4 No-Zones + LeftUndertakeZone) & Oncoming Traffic
            Transform trafficRoot = new GameObject("Level14_Traffic").transform;
            HeavyVehicleBlindSpot[] blindSpots = BuildHighwayTraffic(trafficRoot, levelUI);

            // Player Motorcycle + Helmet + Horn
            BikeController bike = BuildPlayerBike(levelUI, out BikeHelmetController helmetCtrl, out BikeHornController hornCtrl);

            // Blind Curve & Horn Zone
            CurveOvertakeZone curveZone = systems.AddComponent<CurveOvertakeZone>();
            curveZone.Configure(bike, hornCtrl, levelUI);
            curveZone.BindHorn(hornCtrl);

            // Level 14 Coordinator
            Level14Manager mgr = GetOrAdd<Level14Manager>(systems);
            mgr.Configure(
                bike,
                helmetCtrl,
                hornCtrl,
                curveZone,
                destBay,
                blindSpots,
                levelUI,
                scoreManager,
                cam,
                speedTxt,
                helmetTxt,
                helmetBtnImg,
                leftChipImg,
                rightChipImg,
                hornBtnImg,
                warnGo,
                warnTxt,
                quizModal);

            levelUI.EnsureStickerHUD();
        }

        private static void ClearLegacySceneObjects()
        {
            string[] staleNames =
            {
                "Level14_World", "Level14_Traffic",
                "Level14_Systems", "Level14_Canvas", "Bike", "Global Light 2D"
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
            cam.transform.position = new Vector3(0f, -5f, -10f);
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

        private static void BuildHighwayAndCurveScenery(Transform root)
        {
            Color grass = new Color(0.243f, 0.478f, 0.243f, 1f);     // #3E7A3E
            Color asphalt = new Color(0.149f, 0.169f, 0.188f, 1f);  // #262B30
            Color shoulder = new Color(0.21f, 0.24f, 0.27f, 1f);
            Color curb = new Color(0.604f, 0.631f, 0.659f, 1f);     // #9AA1A8

            // Wide Grass Terrain
            CreateQuad(root, "GrassGround", new Vector3(8f, 108f, 0f), new Vector2(90f, 290f), grass, -20);

            // Lower Highway Straight (Y = -20 .. 98, X = 0)
            CreateQuad(root, "LowerLeftCurb", new Vector3(-4.85f, 39f, 0f), new Vector2(0.9f, 118f), curb, -10);
            CreateQuad(root, "LowerRightCurb", new Vector3(4.85f, 39f, 0f), new Vector2(0.9f, 118f), curb, -10);
            CreateQuad(root, "LowerHighwayAsphalt", new Vector3(0f, 39f, 0f), new Vector2(8.8f, 118f), asphalt, -9);

            // Inviting Paved Left Shoulder Gap (Y = 12 .. 92) beside slow Truck 1 (tests Rule B: No Left Undertaking!)
            CreateQuad(root, "LeftShoulderPaved", new Vector3(-4.95f, 52f, 0f), new Vector2(2.2f, 80f), shoulder, -8);
            CreateQuad(root, "LeftEdgeLine", new Vector3(-3.95f, 52f, 0f), new Vector2(0.14f, 80f), new Color(1f, 0.85f, 0.25f, 0.9f), -6);

            // Start Bay (X = -6.1, Y = -11.5; overlaps lower highway edge cleanly)
            CreateQuad(root, "StartBayCurb", new Vector3(-6.3f, -11.5f, 0f), new Vector2(3.8f, 10.2f), curb, -10);
            CreateQuad(root, "StartBayAsphalt", new Vector3(-6.1f, -11.5f, 0f), new Vector2(3.6f, 8.8f), shoulder, -8);
            CreateQuad(root, "StartBayLineBot", new Vector3(-6.2f, -15.8f, 0f), new Vector2(3.2f, 0.16f), ThemeColors.SunYellow, -7);
            CreateQuad(root, "StartBayLineTop", new Vector3(-6.2f, -7.2f, 0f), new Vector2(3.2f, 0.16f), ThemeColors.SunYellow, -7);
            CreateWorldText(root, new Vector3(-6.2f, -14.2f, 0f), "BIKE START BAY\n[H] HELMET", 1.85f, ThemeColors.SunYellow, -5);

            // Broken/Dashed White Centerline on Lower Straight (Y = -12 .. 96)
            for (float y = -12f; y < 96f; y += 4.4f)
            {
                CreateQuad(root, $"DashLower_{y:F0}", new Vector3(0f, y, 0f), new Vector2(0.16f, 2.2f), Color.white, -6);
            }

            // Smooth Normal-Extruded Sweeping Blind Curve (Y = 98 .. 154, width 8.8m matching Lower & Upper)
            BuildSmoothHighwayCurveMesh(root, asphalt, curb);

            // Curve Sightline Obstruction (Rocky Cliff + Dense Pine Trees on inside apex) & Horn Signs
            CreateCurbSign(root, new Vector3(-5.8f, 92f, 0f), "BLIND CURVE\nSOUND HORN [G/B]", ThemeColors.Amber, ThemeColors.Ink);
            CreateCurbSign(root, new Vector3(Level14RoadMath.RoadCenterX(104f) + 6.4f, 104f, 0f), "SOLID LINE\nNO OVERTAKING", ThemeColors.StopRed, Color.white);

            // Solid Road/Curb Boundary Colliders along Lower & Upper Highway (no gaps around Start Bay / Shoulder / Curve)
            CreateSolidBoundary(root, "BoundStartBayL", new Vector2(-8.3f, -11.5f), new Vector2(1.0f, 10.6f));
            CreateSolidBoundary(root, "BoundStartBayBot", new Vector2(-6.3f, -16.25f), new Vector2(4.0f, 1.0f));
            CreateSolidBoundary(root, "BoundStartBayTop", new Vector2(-6.3f, -6.75f), new Vector2(4.0f, 1.0f));
            CreateSolidBoundary(root, "BoundLowerL_BelowBay", new Vector2(-4.85f, -17.9f), new Vector2(0.9f, 4.2f));
            CreateSolidBoundary(root, "BoundLowerL_BayToShoulder", new Vector2(-4.85f, 2.4f), new Vector2(0.9f, 19.2f));
            CreateSolidBoundary(root, "BoundLowerL", new Vector2(-6.35f, 52f), new Vector2(1.0f, 80f));
            CreateSolidBoundary(root, "BoundLowerL_ShoulderToCurve", new Vector2(-4.85f, 95.0f), new Vector2(0.9f, 6.0f));
            CreateSolidBoundary(root, "BoundLowerR", new Vector2(4.85f, 39f), new Vector2(1.0f, 118f));
            CreateSolidBoundary(root, "BoundBottomEnd", new Vector2(-1.5f, -18.5f), new Vector2(16f, 1.0f));

            float upperC = Level14RoadMath.CurveShiftX;
            CreateSolidBoundary(root, "BoundUpperL", new Vector2(upperC - 4.85f, 183.5f), new Vector2(1.0f, 59f));
            CreateSolidBoundary(root, "BoundUpperL_Top", new Vector2(upperC - 4.85f, 227f), new Vector2(1.0f, 6f));
            CreateSolidBoundary(root, "BoundUpperR", new Vector2(upperC + 4.85f, 195f), new Vector2(1.0f, 82f));
            CreateSolidBoundary(root, "BoundUpperTop", new Vector2(upperC, 229.5f), new Vector2(14f, 1.0f));

            for (float y = 104f; y <= 148f; y += 6.2f)
            {
                float cx = Level14RoadMath.RoadCenterX(y);
                CreateCircle(root, $"BlindTree_{y:F0}", new Vector3(cx + 7.0f, y, 0f), 3.4f, new Color(0.14f, 0.36f, 0.16f, 1f), -4);
                CreateCircle(root, $"BlindTreeInner_{y:F0}", new Vector3(cx + 6.8f, y + 0.3f, 0f), 2.3f, new Color(0.22f, 0.50f, 0.24f, 1f), -3);
            }

            // Upper Straightaway (Y = 154 .. 236, X_center = 16) with Broken/Dashed Center Line
            float uc = Level14RoadMath.CurveShiftX;
            CreateQuad(root, "UpperLeftCurb", new Vector3(uc - 4.85f, 195f, 0f), new Vector2(0.9f, 82f), curb, -10);
            CreateQuad(root, "UpperRightCurb", new Vector3(uc + 4.85f, 195f, 0f), new Vector2(0.9f, 82f), curb, -10);
            CreateQuad(root, "UpperHighwayAsphalt", new Vector3(uc, 195f, 0f), new Vector2(8.8f, 82f), asphalt, -9);

            for (float y = 156f; y < 228f; y += 4.4f)
            {
                CreateQuad(root, $"DashUpper_{y:F0}", new Vector3(uc, y, 0f), new Vector2(0.16f, 2.2f), Color.white, -6);
            }
            CreateCurbSign(root, new Vector3(uc - 6.0f, 158f, 0f), "RIGHT OVERTAKE\nSIGNAL [E/X]", ThemeColors.GoGreen, Color.white);

            // Roadside Buildings & Trees along Lower & Upper Straights
            Color[] roofs =
            {
                new Color(0.76f, 0.38f, 0.29f, 1f),
                new Color(0.42f, 0.48f, 0.56f, 1f),
                new Color(0.84f, 0.72f, 0.52f, 1f)
            };
            for (int i = 0; i < 4; i++)
            {
                float yLow = 14f + i * 22f;
                CreateQuad(root, $"BldgLowR_{i}", new Vector3(11.5f, yLow, 0f), new Vector2(7.0f, 10.5f), roofs[i % roofs.Length], -14);
                CreateCircle(root, $"TreeLowL_{i}", new Vector3(-7.4f, yLow + 5f, 0f), 2.1f, new Color(0.19f, 0.45f, 0.20f, 1f), -12);

                float yHi = 166f + i * 18f;
                CreateQuad(root, $"BldgHiR_{i}", new Vector3(uc + 11.5f, yHi, 0f), new Vector2(7.0f, 10.0f), roofs[(i + 1) % roofs.Length], -14);
            }
        }

        private static void BuildSmoothHighwayCurveMesh(Transform root, Color asphalt, Color curb)
        {
            const int steps = 64;
            Vector2[] pts = new Vector2[steps + 1];
            Vector2[] rightNorms = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float y = Mathf.Lerp(Level14RoadMath.CurveStartY, Level14RoadMath.CurveEndY, t);
                float cx = Level14RoadMath.RoadCenterX(y);
                float angRad = Level14RoadMath.RoadTangentAngleDeg(y) * Mathf.Deg2Rad;
                pts[i] = new Vector2(cx, y);
                // Local +X right normal for rotation (0,0,ang): (cos(ang), sin(ang))
                rightNorms[i] = new Vector2(Mathf.Cos(angRad), Mathf.Sin(angRad));
            }

            CreateHighwayCurveStrip(root, "CurveAsphaltMesh", pts, rightNorms, -4.4f, 4.4f, asphalt, -9);
            GameObject curbL = CreateHighwayCurveStrip(root, "CurveCurbLMesh", pts, rightNorms, -5.30f, -4.40f, curb, -10);
            GameObject curbR = CreateHighwayCurveStrip(root, "CurveCurbRMesh", pts, rightNorms, 4.40f, 5.30f, curb, -10);
            CreateHighwayCurveStrip(root, "CurveSolidCenterMesh", pts, rightNorms, -0.11f, 0.11f, Color.white, -5);

            EdgeCollider2D ecL = curbL.AddComponent<EdgeCollider2D>();
            EdgeCollider2D ecR = curbR.AddComponent<EdgeCollider2D>();
            Vector2[] leftEdge = new Vector2[pts.Length];
            Vector2[] rightEdge = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                leftEdge[i] = pts[i] - rightNorms[i] * 4.85f;
                rightEdge[i] = pts[i] + rightNorms[i] * 4.85f;
            }
            ecL.points = leftEdge;
            ecR.points = rightEdge;
        }

        private static GameObject CreateHighwayCurveStrip(Transform parent, string name, Vector2[] pts, Vector2[] rightNorms, float offLeft, float offRight, Color col, int sortingOrder)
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
                verts[i * 2] = new Vector3(pts[i].x + rightNorms[i].x * offLeft, pts[i].y + rightNorms[i].y * offLeft, 0f);
                verts[i * 2 + 1] = new Vector3(pts[i].x + rightNorms[i].x * offRight, pts[i].y + rightNorms[i].y * offRight, 0f);
                normals[i * 2] = Vector3.back;
                normals[i * 2 + 1] = Vector3.back;
                uvs[i * 2] = new Vector2(u, 0f);
                uvs[i * 2 + 1] = new Vector2(u, 1f);
                cols[i * 2] = col;
                cols[i * 2 + 1] = col;
                if (i < steps)
                {
                    int b = i * 2;
                    tris[i * 6 + 0] = b; tris[i * 6 + 1] = b + 1; tris[i * 6 + 2] = b + 2;
                    tris[i * 6 + 3] = b + 1; tris[i * 6 + 4] = b + 3; tris[i * 6 + 5] = b + 2;
                }
            }
            mesh.vertices = verts; mesh.normals = normals; mesh.uv = uvs; mesh.colors = cols; mesh.triangles = tris;
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            return go;
        }

        private static DestinationBayZone BuildRestBayZone(Transform worldRoot, LevelUIController levelUI)
        {
            float uc = Level14RoadMath.CurveShiftX; // 16f
            Vector3 bayPos = new Vector3(uc - 5.6f, 218f, 0f);
            Color curb = new Color(0.604f, 0.631f, 0.659f, 1f);
            Color bayFill = new Color(0.12f, 0.36f, 0.22f, 0.90f);

            CreateQuad(worldRoot, "RestBayCurb", bayPos + new Vector3(-0.2f, 0f, 0f), new Vector2(4.2f, 10.2f), curb, -10);
            CreateQuad(worldRoot, "RestBayAsphalt", bayPos, new Vector2(3.6f, 8.8f), bayFill, -8);
            CreateQuad(worldRoot, "RestBayLineBot", bayPos + new Vector3(0f, -4.3f, 0f), new Vector2(3.4f, 0.16f), ThemeColors.SunYellow, -6);
            CreateQuad(worldRoot, "RestBayLineTop", bayPos + new Vector3(0f, 4.3f, 0f), new Vector2(3.4f, 0.16f), ThemeColors.SunYellow, -6);
            CreateWorldText(worldRoot, bayPos, "REST BAY\nSIGNAL [Q/Z]", 1.85f, Color.white, -4);

            GameObject bayGo = new GameObject("DestinationRestBayZone");
            bayGo.transform.SetParent(worldRoot, false);
            bayGo.transform.position = bayPos;
            BoxCollider2D col = bayGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(3.8f, 8.6f);

            DestinationBayZone zone = bayGo.AddComponent<DestinationBayZone>();
            zone.Configure(levelUI);
            return zone;
        }

        private static HeavyVehicleBlindSpot[] BuildHighwayTraffic(Transform trafficRoot, LevelUIController levelUI)
        {
            List<HeavyVehicleBlindSpot> list = new List<HeavyVehicleBlindSpot>();

            // 1. Slow Cargo Truck 1 (centered cleanly in left cruising lane, continuous smooth movement)
            list.Add(SpawnHeavyVehicleWithNoZones(
                trafficRoot, "HeavyTruck_Stage2_Shoulder",
                laneOffsetX: -2.05f, startY: 20f, speed: 3.4f, maxY: 232f, haltAtMax: false,
                isBus: false, stage5Target: false, bodyColor: new Color(0.84f, 0.30f, 0.22f, 1f), levelUI));

            // 2. City Bus rounding the Blind Curve ahead (centered in left cruising lane, continuous smooth movement)
            list.Add(SpawnHeavyVehicleWithNoZones(
                trafficRoot, "CityBus_Stage4_Curve",
                laneOffsetX: -2.05f, startY: 60f, speed: 3.6f, maxY: 232f, haltAtMax: false,
                isBus: true, stage5Target: false, bodyColor: new Color(0.20f, 0.54f, 0.88f, 1f), levelUI));

            // 3. Stage 5 Freight Truck on Straightaway (Legal Right-Side Overtake target)
            list.Add(SpawnHeavyVehicleWithNoZones(
                trafficRoot, "FreightTruck_Stage5_Overtake",
                laneOffsetX: -2.05f, startY: 168f, speed: 3.2f, maxY: 232f, haltAtMax: false,
                isBus: false, stage5Target: true, bodyColor: new Color(0.88f, 0.56f, 0.16f, 1f), levelUI));

            // Oncoming Southbound Cars in Right Lane (+2.25f)
            SpawnOncomingCar(trafficRoot, "OncomingCar_1", 2.25f, 76f, 4.8f, new Color(0.24f, 0.70f, 0.44f, 1f));
            SpawnOncomingCar(trafficRoot, "OncomingCar_2", 2.25f, 206f, 4.8f, new Color(0.70f, 0.35f, 0.78f, 1f));

            return list.ToArray();
        }

        private static HeavyVehicleBlindSpot SpawnHeavyVehicleWithNoZones(
            Transform parent,
            string name,
            float laneOffsetX,
            float startY,
            float speed,
            float maxY,
            bool haltAtMax,
            bool isBus,
            bool stage5Target,
            Color bodyColor,
            LevelUIController levelUI)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(Level14RoadMath.RoadCenterX(startY) + laneOffsetX, startY, 0f);

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            float width = 2.15f;
            float length = isBus ? 5.9f : 6.4f;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(width, length);

            // Top-Down Truck / Bus Visuals
            CreateQuad(go.transform, "Shadow", new Vector3(0.10f, -0.10f, 0f), new Vector2(width + 0.14f, length + 0.14f), new Color(0f, 0f, 0f, 0.34f), 0);
            if (isBus)
            {
                CreateQuad(go.transform, "BusBody", Vector3.zero, new Vector2(width, length), bodyColor, 1);
                CreateQuad(go.transform, "BusStripe", Vector3.zero, new Vector2(width * 0.84f, length * 0.88f), ThemeColors.White, 2);
                CreateQuad(go.transform, "BusRoof", new Vector3(0f, -0.15f, 0f), new Vector2(width * 0.74f, length * 0.72f), bodyColor, 3);
                CreateQuad(go.transform, "Windshield", new Vector3(0f, length * 0.43f, 0f), new Vector2(width * 0.82f, 0.58f), new Color(0.18f, 0.28f, 0.38f, 1f), 3);
            }
            else
            {
                CreateQuad(go.transform, "Trailer", new Vector3(0f, -0.82f, 0f), new Vector2(width, length * 0.72f), new Color(0.92f, 0.93f, 0.95f, 1f), 1);
                CreateQuad(go.transform, "TrailerStripe", new Vector3(0f, -0.82f, 0f), new Vector2(width * 0.76f, length * 0.64f), bodyColor * 0.9f, 2);
                CreateQuad(go.transform, "Cab", new Vector3(0f, 2.25f, 0f), new Vector2(width * 0.94f, 1.85f), bodyColor, 2);
                CreateQuad(go.transform, "Windshield", new Vector3(0f, 2.75f, 0f), new Vector2(width * 0.78f, 0.54f), new Color(0.18f, 0.28f, 0.38f, 1f), 3);
            }

            // Side Mirrors + Taillights
            CreateQuad(go.transform, "MirrorL", new Vector3(-width * 0.56f, length * 0.38f, 0f), new Vector2(0.22f, 0.32f), ThemeColors.Ink, 4);
            CreateQuad(go.transform, "MirrorR", new Vector3(width * 0.56f, length * 0.38f, 0f), new Vector2(0.22f, 0.32f), ThemeColors.Ink, 4);
            CreateQuad(go.transform, "TailL", new Vector3(-width * 0.34f, -length * 0.48f, 0f), new Vector2(0.36f, 0.16f), ThemeColors.StopRed, 4);
            CreateQuad(go.transform, "TailR", new Vector3(width * 0.34f, -length * 0.48f, 0f), new Vector2(0.36f, 0.16f), ThemeColors.StopRed, 4);

            Level14TrafficVehicle tv = go.AddComponent<Level14TrafficVehicle>();
            tv.Configure(oncoming: false, laneOffsetX, speed, -12f, maxY, haltAtMax);

            HeavyVehicleBlindSpot bs = go.AddComponent<HeavyVehicleBlindSpot>();
            bs.Configure(levelUI, stage5Target);

            // Four translucent Red/Amber No-Zone Child Overlays + LeftUndertakeZone
            Color redNoZone = new Color(0.95f, 0.20f, 0.18f, 0.28f);
            Color amberNoZone = new Color(0.98f, 0.62f, 0.12f, 0.25f);

            CreateBlindZoneChild(go.transform, "NoZone_Left", new Vector3(-1.90f, -0.3f, 0f), new Vector2(1.55f, length - 0.2f), redNoZone, bs, BlindZoneKind.LeftSide);
            CreateBlindZoneChild(go.transform, "NoZone_Right", new Vector3(1.90f, -0.3f, 0f), new Vector2(1.55f, length - 0.2f), amberNoZone, bs, BlindZoneKind.RightSide);
            CreateBlindZoneChild(go.transform, "NoZone_Rear", new Vector3(0f, -length * 0.5f - 1.55f, 0f), new Vector2(width + 0.3f, 2.8f), redNoZone, bs, BlindZoneKind.RearTailgate);
            CreateBlindZoneChild(go.transform, "NoZone_Front", new Vector3(0f, length * 0.5f + 1.25f, 0f), new Vector2(width + 0.3f, 2.2f), amberNoZone, bs, BlindZoneKind.FrontBumper);

            // Rule B: Left-Side Undertaking Zone extending onto left shoulder
            CreateLeftUndertakeZone(go.transform, new Vector3(-2.45f, 0f, 0f), new Vector2(2.4f, length), bs);

            return bs;
        }

        private static void CreateBlindZoneChild(
            Transform parent,
            string name,
            Vector3 localPos,
            Vector2 size,
            Color overlayColor,
            HeavyVehicleBlindSpot owner,
            BlindZoneKind kind)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;

            // Road-surface translucent No-Zone indicator overlay
            CreateQuad(go.transform, "Overlay", Vector3.zero, size, overlayColor, -2);
            go.AddComponent<HeavyBlindZoneRelay>().Configure(owner, kind);
        }

        private static void CreateLeftUndertakeZone(
            Transform parent, Vector3 localPos, Vector2 size, HeavyVehicleBlindSpot owner)
        {
            GameObject go = new GameObject("LeftUndertakeZone");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;

            go.AddComponent<HeavyBlindZoneRelay>().Configure(owner, BlindZoneKind.LeftUndertakePass);
        }

        private static void SpawnOncomingCar(Transform parent, string name, float laneOffsetX, float startY, float speed, Color bodyColor)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(Level14RoadMath.RoadCenterX(startY) + laneOffsetX, startY, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, 180f);

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(1.74f, 3.65f);

            CreateQuad(go.transform, "Shadow", new Vector3(0.08f, -0.08f, 0f), new Vector2(1.84f, 3.75f), new Color(0f, 0f, 0f, 0.30f), 0);
            CreateQuad(go.transform, "Body", Vector3.zero, new Vector2(1.72f, 3.60f), bodyColor, 1);
            CreateQuad(go.transform, "Roof", new Vector3(0f, -0.10f, 0f), new Vector2(1.34f, 1.75f), bodyColor * 0.85f, 2);
            CreateQuad(go.transform, "Windshield", new Vector3(0f, 0.85f, 0f), new Vector2(1.36f, 0.56f), new Color(0.18f, 0.28f, 0.38f, 1f), 2);
            CreateQuad(go.transform, "HeadL", new Vector3(-0.56f, 1.72f, 0f), new Vector2(0.32f, 0.14f), ThemeColors.SunYellow, 3);
            CreateQuad(go.transform, "HeadR", new Vector3(0.56f, 1.72f, 0f), new Vector2(0.32f, 0.14f), ThemeColors.SunYellow, 3);

            Level14TrafficVehicle tv = go.AddComponent<Level14TrafficVehicle>();
            tv.Configure(oncoming: true, laneOffsetX, speed, -18f, 234f, haltAtMax: false);
        }

        private static BikeController BuildPlayerBike(
            LevelUIController levelUI,
            out BikeHelmetController helmetCtrl,
            out BikeHornController hornCtrl)
        {
            GameObject bikeGo = new GameObject("Bike");
            bikeGo.tag = "Player";
            bikeGo.transform.position = new Vector3(-6.2f, -11.5f, 0f);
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

            hornCtrl = bikeGo.AddComponent<BikeHornController>();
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
            out Image hornBtnImg,
            out GameObject warnGo,
            out TMP_Text warnTxt)
        {
            Sprite cardSpr = StickerAssetFactory.GetCard();
            Sprite shadowSpr = StickerAssetFactory.GetCardShadow();
            Sprite pillSpr = StickerAssetFactory.GetPill();
            Sprite circleSpr = StickerAssetFactory.GetCircle();

            warnGo = CreatePanel(canvasTr, "BlindSpotWarningBadge", new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(440f, 42f), ThemeColors.LightCoral, pillSpr);
            StickerAssetFactory.ApplyPillOutline(warnGo, ThemeColors.Crimson);
            warnTxt = CreateUIText(warnGo.transform, "Label", "EXIT TRUCK BLIND SPOT!", 13.5f, TextAlignmentOptions.Center, ThemeColors.LightTextDanger, FontStyles.Bold);
            SetStretchFull(warnTxt.rectTransform, 10f, 4f);
            warnGo.SetActive(false);

            CreatePanel(canvasTr, "BikeSpeedoShadow", new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(196f, 76f), ThemeColors.LightCardShadow, shadowSpr)
                .GetComponent<Image>().raycastTarget = false;
            GameObject spCard = CreatePanel(canvasTr, "BikeSpeedoCard", new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(196f, 76f), ThemeColors.LightCardCream, cardSpr);
            StickerAssetFactory.ApplyCardOutline(spCard, ThemeColors.SkyBlue);

            speedTxt = CreateUIText(spCard.transform, "SpeedVal", "0", 28f, TextAlignmentOptions.MidlineLeft, ThemeColors.LightTextInk, FontStyles.Bold);
            SetRect(speedTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(66f, 34f));
            speedTxt.rectTransform.pivot = new Vector2(0f, 1f);

            TMP_Text kmhUnit = CreateUIText(spCard.transform, "Unit", "KM/H", 10.5f, TextAlignmentOptions.MidlineLeft, ThemeColors.LightTextMuted, FontStyles.Bold);
            SetRect(kmhUnit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -18f), new Vector2(50f, 18f));
            kmhUnit.rectTransform.pivot = new Vector2(0f, 1f);

            GameObject barBg = CreatePanel(spCard.transform, "SpeedBar", new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(118f, 9f), ThemeColors.LightSkyMist, StickerAssetFactory.GetProgressTrack());
            StickerAssetFactory.ApplyPillOutline(barBg, ThemeColors.SkyBlue);
            GameObject barFill = CreatePanel(barBg.transform, "Fill", new Vector2(0f, 0f), Vector2.zero, Vector2.zero, ThemeColors.Emerald, StickerAssetFactory.GetProgressFill());
            SetRect(barFill.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);

            GameObject limCircle = CreatePanel(spCard.transform, "Limit40Badge", new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(44f, 44f), Color.white, StickerAssetFactory.GetSpeedLimitSign());
            limCircle.GetComponent<RectTransform>().pivot = new Vector2(1f, 0.5f);
            TMP_Text limNum = CreateUIText(limCircle.transform, "Num", "40", 18f, TextAlignmentOptions.Center, ThemeColors.Ink, FontStyles.Bold);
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

            GameObject hornBtn = CreatePanel(canvasTr, "HudHornButton", new Vector2(1f, 0f), new Vector2(-16f, 96f), new Vector2(210f, 34f), ThemeColors.LightButter, pillSpr);
            StickerAssetFactory.ApplyPillOutline(hornBtn, ThemeColors.Amber);
            hornBtnImg = hornBtn.GetComponent<Image>();
            hornBtnImg.raycastTarget = true;
            Button hnb = hornBtn.AddComponent<Button>();
            Navigation hnnav = hnb.navigation; hnnav.mode = Navigation.Mode.None; hnb.navigation = hnnav;
            TMP_Text hTxt = CreateUIText(hornBtn.transform, "Label", "[G] HORN", 11.5f, TextAlignmentOptions.Center, ThemeColors.LightTextWarning, FontStyles.Bold);
            SetStretchFull(hTxt.rectTransform, 6f, 4f);

            helmetBtn.SetActive(false);
            leftChip.SetActive(false);
            rightChip.SetActive(false);
            hornBtn.SetActive(false);
        }

        private static void CreateSolidBoundary(Transform parent, string name, Vector2 center, Vector2 size, float zRot = 0f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, zRot);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = false;
        }

        private static GameObject CreateCurbSign(Transform root, Vector3 pos, string text, Color badgeColor, Color textColor)
        {
            GameObject sign = new GameObject("CurbSign");
            sign.transform.SetParent(root, false);
            sign.transform.position = pos;
            CreateQuad(sign.transform, "Border", Vector3.zero, new Vector2(3.0f, 1.50f), ThemeColors.Ink, 4);
            CreateQuad(sign.transform, "Face", Vector3.zero, new Vector2(2.8f, 1.30f), badgeColor, 5);
            CreateWorldText(sign.transform, Vector3.zero, text, 1.75f, textColor, 6);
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
