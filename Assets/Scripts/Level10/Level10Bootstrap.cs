using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrafficTown2D.Core;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Self-contained runtime & editor scene builder for Level 10 — Railway Level Crossing Master.
    /// Constructs the continuous Town-to-Rural road network, 6 layered railway crossings,
    /// trains, lane-locked AI entities, player vehicle, and Sticker HUD/Minimap.
    /// </summary>
    public class Level10Bootstrap : MonoBehaviour
    {
        private const string VersionMarkerName = "Level10_RailwayWorld_v3_LHT";

        private const string WorldSquarePath = "Assets/Sprites/Generated/WorldSquare.png";
        private const string WorldCirclePath = "Assets/Sprites/Generated/WorldCircle.png";
        private const string CarBluePath = "Assets/Sprites/Vehicles/CarBlueTopDown.png";
        private const string CarRedPath = "Assets/Sprites/Vehicles/CarRedTopDown.png";
        private const string TaxiPath = "Assets/Sprites/Vehicles/TaxiTopDown.png";
        private const string BusPath = "Assets/Sprites/Vehicles/BusTopDown.png";
        private const string DriverPath = "Assets/Sprites/Characters/AdultPedestrianDarkTopDown.png";
        private const string PedBoyPath = "Assets/Sprites/Characters/ChildBoyTopDown.png";
        private const string HeadlightBeamPath = "Assets/Sprites/Environment/HeadlightBeamCone.png";
        private const string ZebraPath = "Assets/Sprites/Environment/ZebraCrossingStripes.png";

        private static Sprite fallbackSquare;
        private static Sprite fallbackCircle;
        private static bool isEnsuringScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Level10")
            {
                EnsureLevel10Scene();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.name == "Level10")
            {
                EnsureLevel10Scene();
            }
        }

        private void Awake()
        {
            EnsureLevel10Scene();
        }

        /// <summary>Ensures the active Level 10 scene is built with all railway crossings and HUD.</summary>
        public static void EnsureLevel10Scene()
        {
            if (isEnsuringScene) return;
            isEnsuringScene = true;
            try
            {
                GameObject existingWorld = GameObject.Find("Environment");
                bool alreadyBuilt = existingWorld != null
                    && existingWorld.transform.Find(VersionMarkerName) != null
                    && FindAnyObjectByType<Level10PlayerCar>() != null
                    && GameObject.Find("Level10_Canvas") != null;

                if (alreadyBuilt)
                {
                    TrafficTown2D.UI.LevelIntroController.HealRuntimeCanvasAndInput("Level10_Canvas", ensureIntro: false);
                    return;
                }

                // Clear legacy prototype Level 10 objects cleanly if healing an older scene
                ClearLegacyLevel10Objects();

                Camera cam = EnsureCamera();
                EnsureGlobalLight();
                EnsureEventSystem();

                GameObject services = FindOrCreate("Services");
                GetOrAdd<SceneLoader>(services);
                GetOrAdd<GameManager>(services);

                // Keep Level 10 systems on a dedicated GameObject so DontDestroyOnLoad Services never destroys them
                GameObject levelSystems = FindOrCreate("Level10_Systems");
                GetOrAdd<Level10Audio>(levelSystems);
                GetOrAdd<Level10SafetyManager>(levelSystems);

                GameObject env = FindOrCreate("Environment");
                GameObject marker = FindOrCreateChild(env.transform, VersionMarkerName);
                marker.transform.SetParent(env.transform, false);

                Sprite sq = LoadSpriteOrSquare(WorldSquarePath);
                Sprite ci = LoadSpriteOrCircle(WorldCirclePath);

                BuildRoadAndScenery(env.transform, sq, ci);
                RailwayCrossingController[] crossings = BuildAllSixCrossings(env.transform, sq, ci);

                Level10PlayerCar playerCar = BuildPlayerCar(env.transform, sq, ci);
                Level10CameraFollow camFollow = GetOrAdd<Level10CameraFollow>(cam.gameObject);
                camFollow.SetPlayer(playerCar);

                Level10Train[] trains = BuildTrains(env.transform, sq, ci);
                BuildAIEntities(
                    env.transform,
                    out CrossingAIEntity[] m1Queue,
                    out CrossingAIEntity[] m2Jam,
                    out CrossingAIEntity m3Scooter,
                    out CrossingAIEntity m4Ped,
                    out CrossingAIEntity m4Bike,
                    out CrossingAIEntity[] oncoming);

                BuildSightlineCones(playerCar.transform, sq, out GameObject leftCone, out GameObject rightCone);
                Transform waypointArrow = BuildWorldGuideArrow(env.transform, sq);

                BuildHUDAndModals(playerCar);

                GameObject gameplay = FindOrCreate("Gameplay");
                Level10MissionManager missionMgr = GetOrAdd<Level10MissionManager>(gameplay);
                missionMgr.ConfigureSceneReferences(
                    playerCar,
                    crossings,
                    trains,
                    m1Queue,
                    m2Jam,
                    m3Scooter,
                    m4Ped,
                    m4Bike,
                    oncoming,
                    leftCone,
                    rightCone,
                    waypointArrow);

                // Attach bootstrap only after VersionMarkerName, player, and HUD exist (and guarded by isEnsuringScene)
                GetOrAdd<Level10Bootstrap>(FindOrCreate("Level10Bootstrap"));
            }
            finally
            {
                isEnsuringScene = false;
            }
        }

        private static void ClearLegacyLevel10Objects()
        {
            string[] legacyNames =
            {
                "Environment", "Traffic", "Checkpoints", "PlayerCar", "Gameplay",
                "LevelCanvas", "Level10_Canvas", "IntroPanel", "Bootstrap", "Level10Bootstrap", "Level10_Systems"
            };
            for (int i = 0; i < legacyNames.Length; i++)
            {
                GameObject go = GameObject.Find(legacyNames[i]);
                if (go != null)
                {
                    // Rename and deactivate immediately so Find/FindAnyObjectByType in this same frame ignores doomed objects.
                    go.name = "__Disposed_" + legacyNames[i];
                    go.SetActive(false);
                    if (Application.isPlaying) Destroy(go);
                    else DestroyImmediate(go);
                }
            }
        }

        private static Camera EnsureCamera()
        {
            Camera cam = Camera.main ?? FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                cam = camGo.GetComponent<Camera>();
            }
            else if (cam.GetComponent<AudioListener>() == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 7.6f;
            cam.backgroundColor = new Color32(0x3E, 0x7A, 0x3E, 0xFF);
            cam.transform.position = new Vector3(0f, -9f, -10f);
            GetOrAdd<UniversalAdditionalCameraData>(cam.gameObject);
            return cam;
        }

        private static void EnsureGlobalLight()
        {
            Light2D existing = FindAnyObjectByType<Light2D>();
            if (existing != null) return;
            GameObject lightGo = FindOrCreate("Global Light 2D");
            Light2D l = lightGo.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Global;
            l.intensity = 1f;
            l.color = Color.white;
        }

        private static void EnsureEventSystem()
        {
            EventSystem es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem", typeof(EventSystem));
                es = esObj.GetComponent<EventSystem>();
            }
            if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null
                && es.GetComponent<StandaloneInputModule>() == null)
            {
                es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }

        // ==================== ROAD NETWORK & SCENERY ====================
        private static void BuildRoadAndScenery(Transform env, Sprite sq, Sprite ci)
        {
            Color grassTown = new Color32(0x3E, 0x7A, 0x3E, 0xFF);
            Color grassRural = new Color32(0x47, 0x87, 0x42, 0xFF);
            Color asphalt = new Color32(0x26, 0x2B, 0x30, 0xFF);
            Color curbCol = new Color32(0x9A, 0xA1, 0xA8, 0xFF);
            Color whiteLine = new Color(0.95f, 0.96f, 0.98f, 0.92f);

            // Base terrain patches
            CreateWorldQuad(env, "Terrain_Town", new Vector3(0f, 110f, 5f), new Vector2(180f, 290f), grassTown, -20, sq);
            CreateWorldQuad(env, "Terrain_Rural", new Vector3(28f, 325f, 5f), new Vector2(180f, 220f), grassRural, -20, sq);

            GameObject roadsParent = FindOrCreateChild(env, "RoadNetwork");

            // Straight Town Road (Y: -24 to CurveStartY=230 at X = 0)
            CreateWorldQuad(roadsParent.transform, "TownCurb", new Vector3(Level10Layout.TownRoadX, 103f, 0f), new Vector2(Level10Layout.RoadWidth + 0.9f, 254f), curbCol, -10, sq);
            CreateWorldQuad(roadsParent.transform, "TownAsphalt", new Vector3(Level10Layout.TownRoadX, 103f, 0f), new Vector2(Level10Layout.RoadWidth, 254f), asphalt, -5, sq);

            // Straight Rural Road (Y: CurveEndY=278 to 406 at X = 28)
            CreateWorldQuad(roadsParent.transform, "RuralCurb", new Vector3(Level10Layout.RuralRoadX, 342f, 0f), new Vector2(Level10Layout.RoadWidth + 0.9f, 128f), curbCol, -10, sq);
            CreateWorldQuad(roadsParent.transform, "RuralAsphalt", new Vector3(Level10Layout.RuralRoadX, 342f, 0f), new Vector2(Level10Layout.RoadWidth, 128f), asphalt, -5, sq);

            // Scenic G1-Smooth S-Curve Connector (Y: 230 to 278)
            BuildCurvedConnectorSegments(roadsParent.transform, sq, curbCol, asphalt, whiteLine);

            // White road edge strips & dashed dividers on Town & Rural corridors
            BuildRoadMarkings(roadsParent.transform, sq, whiteLine);

            // Scenery: Town buildings & trees, Rural trees & fences
            BuildTownAndRuralScenery(env, sq, ci);
        }

        private static void BuildCurvedConnectorSegments(Transform parent, Sprite sq, Color curbCol, Color asphalt, Color whiteLine)
        {
            const int segs = 64;
            float y0 = Level10Layout.CurveStartY;
            float y1 = Level10Layout.CurveEndY;
            Vector2[] pts = new Vector2[segs + 1];
            Vector2[] norms = new Vector2[segs + 1];

            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                float y = Mathf.Lerp(y0, y1, t);
                float x = Level10Layout.GetRoadCenterXAtY(y);
                pts[i] = new Vector2(x, y);
                float dy = 0.25f;
                float dx = Level10Layout.GetRoadCenterXAtY(y + dy) - Level10Layout.GetRoadCenterXAtY(y - dy);
                Vector2 tan = new Vector2(dx, dy * 2f).normalized;
                norms[i] = new Vector2(-tan.y, tan.x);
            }

            float halfW = Level10Layout.RoadWidth * 0.5f;
            CreateLevel10CurveStrip(parent, "CurveCurb", pts, norms, -(halfW + 0.45f), halfW + 0.45f, curbCol, -10);
            CreateLevel10CurveStrip(parent, "CurveAsphalt", pts, norms, -halfW, halfW, asphalt, -5);
            CreateLevel10CurveStrip(parent, "CurveEdgeL", pts, norms, 3.38f, 3.52f, whiteLine, -2);
            CreateLevel10CurveStrip(parent, "CurveEdgeR", pts, norms, -3.52f, -3.38f, whiteLine, -2);

            float totalLen = 0f;
            float[] dists = new float[pts.Length];
            for (int i = 1; i < pts.Length; i++)
            {
                totalLen += (pts[i] - pts[i - 1]).magnitude;
                dists[i] = totalLen;
            }
            for (float s = 1.8f; s <= totalLen - 1.5f; s += 3.6f)
            {
                int idx = 0;
                for (int k = 0; k < dists.Length - 1; k++)
                {
                    if (s >= dists[k] && s <= dists[k + 1]) { idx = k; break; }
                }
                float segT = (s - dists[idx]) / Mathf.Max(0.001f, dists[idx + 1] - dists[idx]);
                Vector2 dPos = Vector2.Lerp(pts[idx], pts[idx + 1], segT);
                Vector2 dDir = (pts[idx + 1] - pts[idx]).normalized;
                float angle = -Mathf.Atan2(dDir.x, dDir.y) * Mathf.Rad2Deg;
                GameObject dSeg = CreateWorldQuad(parent, $"CurveDash_{s:F1}", dPos, new Vector2(0.16f, 1.7f), whiteLine, -2, sq);
                dSeg.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private static void CreateLevel10CurveStrip(Transform parent, string name, Vector2[] pts, Vector2[] norms, float offsetInner, float offsetOuter, Color col, int sortingOrder)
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
        }

        private static void BuildRoadMarkings(Transform parent, Sprite sq, Color whiteLine)
        {
            // White edge lines trimmed cleanly at CurveStartY=230 & CurveEndY=278
            CreateWorldQuad(parent, "TownEdgeL", new Vector3(Level10Layout.TownRoadX - 3.45f, 103f, 0f), new Vector2(0.14f, 254f), whiteLine, -2, sq);
            CreateWorldQuad(parent, "TownEdgeR", new Vector3(Level10Layout.TownRoadX + 3.45f, 103f, 0f), new Vector2(0.14f, 254f), whiteLine, -2, sq);

            CreateWorldQuad(parent, "RuralEdgeL", new Vector3(Level10Layout.RuralRoadX - 3.45f, 342f, 0f), new Vector2(0.14f, 128f), whiteLine, -2, sq);
            CreateWorldQuad(parent, "RuralEdgeR", new Vector3(Level10Layout.RuralRoadX + 3.45f, 342f, 0f), new Vector2(0.14f, 128f), whiteLine, -2, sq);

            // Dashed center lines (skipping crossings and double-yellow zones)
            float[] crossingYs =
            {
                Level10Layout.Crossing1Y,
                Level10Layout.Crossing2Y,
                Level10Layout.Crossing3Y,
                Level10Layout.Crossing4Y
            };

            for (float y = -20f; y < 228f; y += 3.6f)
            {
                bool skip = false;
                for (int c = 0; c < crossingYs.Length; c++)
                {
                    if (y >= crossingYs[c] - 24f && y <= crossingYs[c] + 5.5f) { skip = true; break; }
                }
                if (!skip)
                {
                    CreateWorldQuad(parent, "TownDash", new Vector3(Level10Layout.TownRoadX, y, 0f), new Vector2(0.16f, 1.7f), whiteLine, -2, sq);
                }
            }

            for (float y = 278f; y < 402f; y += 3.6f)
            {
                bool skip = (y >= Level10Layout.Crossing5Y - 22f && y <= Level10Layout.Crossing5Y + 5.5f)
                         || (y >= Level10Layout.Crossing6Y - 22f && y <= Level10Layout.Crossing6Y + 6.5f);
                if (!skip)
                {
                    CreateWorldQuad(parent, "RuralDash", new Vector3(Level10Layout.RuralRoadX, y, 0f), new Vector2(0.16f, 1.7f), whiteLine, -2, sq);
                }
            }
        }

        private static void BuildTownAndRuralScenery(Transform env, Sprite sq, Sprite ci)
        {
            GameObject scenery = FindOrCreateChild(env, "Scenery");
            Color[] buildingColors =
            {
                new Color32(0xC9, 0x6A, 0x52, 0xFF),
                new Color32(0x6D, 0x8E, 0xA8, 0xFF),
                new Color32(0xD8, 0xA9, 0x5D, 0xFF),
                new Color32(0x88, 0x7A, 0x9C, 0xFF)
            };

            float[] blockYs = { -10f, 8f, 46f, 68f, 110f, 134f, 174f, 194f };
            for (int i = 0; i < blockYs.Length; i++)
            {
                float y = blockYs[i];
                CreateStyledBuilding(scenery.transform, new Vector2(-10.8f, y), new Vector2(6.5f, 7.2f), buildingColors[i % buildingColors.Length], sq);
                CreateStyledBuilding(scenery.transform, new Vector2(10.8f, y + 3f), new Vector2(6.8f, 6.8f), buildingColors[(i + 2) % buildingColors.Length], sq);
            }

            // Trees bordering Town & Curve & Rural roads (kept completely away from track corridors!)
            Color foliageDark = new Color32(0x28, 0x5E, 0x29, 0xFF);
            Color foliageBright = new Color32(0x3B, 0x82, 0x3A, 0xFF);
            for (float y = -16f; y <= 398f; y += 11f)
            {
                if (IsNearAnyTrackY(y, 5.8f)) continue;
                float cx = Level10Layout.GetRoadCenterXAtY(y);
                CreateTree(scenery.transform, new Vector2(cx - 6.8f, y), foliageDark, foliageBright, ci);
                CreateTree(scenery.transform, new Vector2(cx + 6.8f, y + 2.5f), foliageDark, foliageBright, ci);
            }
        }

        private static bool IsNearAnyTrackY(float y, float buffer)
        {
            float[] tracks =
            {
                Level10Layout.Crossing1Y,
                Level10Layout.Crossing2Y,
                Level10Layout.Crossing3Y,
                Level10Layout.Crossing4Y,
                Level10Layout.Crossing5Y,
                Level10Layout.Crossing6Y
            };
            for (int i = 0; i < tracks.Length; i++)
            {
                if (Mathf.Abs(y - tracks[i]) <= buffer) return true;
            }
            return false;
        }

        private static void CreateStyledBuilding(Transform parent, Vector2 pos, Vector2 size, Color col, Sprite sq)
        {
            CreateWorldQuad(parent, "BuildingShadow", pos + new Vector2(0.35f, -0.35f), size, new Color(0f, 0f, 0f, 0.25f), 4, sq);
            CreateWorldQuad(parent, "BuildingBody", pos, size, col, 5, sq);
            CreateWorldQuad(parent, "BuildingRoof", pos, size * 0.72f, col * 0.78f, 6, sq);
        }

        private static void CreateTree(Transform parent, Vector2 pos, Color dark, Color light, Sprite ci)
        {
            CreateWorldQuad(parent, "TreeShadow", pos + new Vector2(0.25f, -0.25f), new Vector2(2.6f, 2.6f), new Color(0f, 0f, 0f, 0.22f), 4, ci);
            CreateWorldQuad(parent, "TreeCanopy", pos, new Vector2(2.4f, 2.4f), dark, 6, ci);
            CreateWorldQuad(parent, "TreeHighlight", pos + new Vector2(-0.22f, 0.22f), new Vector2(1.45f, 1.45f), light, 7, ci);
        }

        // ==================== ALL 6 RAILWAY CROSSINGS ====================
        private static RailwayCrossingController[] BuildAllSixCrossings(Transform env, Sprite sq, Sprite ci)
        {
            GameObject crossingsParent = FindOrCreateChild(env, "RailwayCrossings");
            RailwayCrossingController[] result = new RailwayCrossingController[6];

            result[0] = BuildSingleCrossing(crossingsParent.transform, 1, "10-A", Level10Layout.TownRoadX, Level10Layout.Crossing1Y, isManned: true, isDoubleTrack: false, hasCrosswalk: false, hasDoubleYellow: true, sq, ci);
            result[1] = BuildSingleCrossing(crossingsParent.transform, 2, "10-B", Level10Layout.TownRoadX, Level10Layout.Crossing2Y, isManned: true, isDoubleTrack: false, hasCrosswalk: false, hasDoubleYellow: true, sq, ci);
            result[2] = BuildSingleCrossing(crossingsParent.transform, 3, "10-C", Level10Layout.TownRoadX, Level10Layout.Crossing3Y, isManned: true, isDoubleTrack: true, hasCrosswalk: false, hasDoubleYellow: true, sq, ci);
            result[3] = BuildSingleCrossing(crossingsParent.transform, 4, "10-D", Level10Layout.TownRoadX, Level10Layout.Crossing4Y, isManned: true, isDoubleTrack: false, hasCrosswalk: true, hasDoubleYellow: true, sq, ci);
            result[4] = BuildSingleCrossing(crossingsParent.transform, 5, "10-E", Level10Layout.RuralRoadX, Level10Layout.Crossing5Y, isManned: false, isDoubleTrack: false, hasCrosswalk: false, hasDoubleYellow: true, sq, ci);
            result[5] = BuildSingleCrossing(crossingsParent.transform, 6, "10-F", Level10Layout.RuralRoadX, Level10Layout.Crossing6Y, isManned: true, isDoubleTrack: true, hasCrosswalk: false, hasDoubleYellow: true, sq, ci);

            return result;
        }

        private static RailwayCrossingController BuildSingleCrossing(
            Transform parent,
            int index,
            string gateCode,
            float roadX,
            float cy,
            bool isManned,
            bool isDoubleTrack,
            bool hasCrosswalk,
            bool hasDoubleYellow,
            Sprite sq,
            Sprite ci)
        {
            GameObject root = FindOrCreateChild(parent, $"Crossing_{index}_{gateCode}");
            RailwayCrossingController ctrl = root.AddComponent<RailwayCrossingController>();
            ctrl.crossingIndex = index;
            ctrl.gateCode = gateCode;
            ctrl.isManned = isManned;
            ctrl.isDoubleTrack = isDoubleTrack;
            ctrl.roadCenterX = roadX;
            ctrl.crossingCenterY = cy;

            float trackHalfHeight = isDoubleTrack ? (Level10Layout.TrackSpacingDouble * 0.5f + 1.4f) : 1.4f;
            float boxMinY = cy - trackHalfHeight;
            float boxMaxY = cy + trackHalfHeight;
            float nearGateOffsetY = boxMinY - 1.3f;
            float farGateOffsetY = boxMaxY + 1.3f;
            float stopY = hasCrosswalk ? (nearGateOffsetY - 3.6f) : (nearGateOffsetY - 1.7f);

            ctrl.stopLineY = stopY;
            ctrl.keepClearMinY = boxMinY;
            ctrl.keepClearMaxY = boxMaxY;
            ctrl.nearGateY = nearGateOffsetY;
            ctrl.farGateY = farGateOffsetY;
            ctrl.doubleYellowStartY = hasDoubleYellow ? (stopY - 18f) : 0f;
            ctrl.doubleYellowEndY = hasDoubleYellow ? stopY : 0f;
            ctrl.crosswalkMinY = hasCrosswalk ? (stopY + 0.5f) : 0f;
            ctrl.crosswalkMaxY = hasCrosswalk ? (nearGateOffsetY - 0.3f) : 0f;

            // 1. Solid Double-Yellow No-Overtaking Line (~50m zone leading up to stop line)
            if (hasDoubleYellow)
            {
                Color dyYellow = new Color32(0xF6, 0xC3, 0x24, 0xFF);
                float dyLen = ctrl.doubleYellowEndY - ctrl.doubleYellowStartY;
                float dyMidY = (ctrl.doubleYellowStartY + ctrl.doubleYellowEndY) * 0.5f;
                CreateWorldQuad(root.transform, "DoubleYellow_L", new Vector3(roadX - 0.12f, dyMidY, 0f), new Vector2(0.11f, dyLen), dyYellow, -2, sq);
                CreateWorldQuad(root.transform, "DoubleYellow_R", new Vector3(roadX + 0.12f, dyMidY, 0f), new Vector2(0.11f, dyLen), dyYellow, -2, sq);
            }

            // 2. White Stop Line ("8m" ahead of crossing across Indian LHT Left Lane)
            CreateWorldQuad(root.transform, "WhiteStopLine", new Vector3(roadX - Level10Layout.LaneHalfOffset, stopY, 0f), new Vector2(3.45f, 0.34f), Color.white, -2, sq);

            // 3. Optional Zebra Crosswalk Buffer (Mission 4)
            if (hasCrosswalk)
            {
                float cwMidY = (ctrl.crosswalkMinY + ctrl.crosswalkMaxY) * 0.5f;
                Sprite zebra = LoadSpriteOrSquare(ZebraPath);
                if (zebra != null && zebra != sq)
                {
                    CreateWorldQuad(root.transform, "CrosswalkBuffer", new Vector3(roadX, cwMidY, 0f), new Vector2(6.9f, 2.3f), Color.white, -2, zebra);
                }
                else
                {
                    for (float sx = roadX - 2.9f; sx <= roadX + 2.9f; sx += 0.95f)
                    {
                        CreateWorldQuad(root.transform, "ZebraBar", new Vector3(sx, cwMidY, 0f), new Vector2(0.45f, 2.1f), Color.white, -2, sq);
                    }
                }
            }

            // 4. Yellow Cross-Hatched "KEEP CLEAR" Box over the tracks
            BuildKeepClearBox(root.transform, roadX, cy, boxMaxY - boxMinY, sq);

            // 5. Detailed Layered Railway Track(s): Ballast + Sleepers + Parallel Steel Rails
            if (isDoubleTrack)
            {
                BuildTrackBedAndRails(root.transform, roadX, cy - Level10Layout.TrackSpacingDouble * 0.5f, sq);
                BuildTrackBedAndRails(root.transform, roadX, cy + Level10Layout.TrackSpacingDouble * 0.5f, sq);
            }
            else
            {
                BuildTrackBedAndRails(root.transform, roadX, cy, sq);
            }

            // 6. Trackside Countdown Markers (200m / 100m), Diamond Ahead Sign, Helpline Board & Crossbucks
            BuildTracksideSignage(root.transform, index, gateCode, roadX, cy, stopY, isManned, isDoubleTrack, sq);

            // 7. Hardware: Wig-Wag Flashing Signals & Boom Gates (for Manned crossings)
            if (isManned)
            {
                BuildGateAndSignalPost(root.transform, true, roadX - 4.25f, nearGateOffsetY, ctrl, sq, ci);
                BuildGateAndSignalPost(root.transform, false, roadX + 4.25f, farGateOffsetY, ctrl, sq, ci);
            }

            return ctrl;
        }

        private static void BuildKeepClearBox(Transform parent, float roadX, float cy, float height, Sprite sq)
        {
            Color yellowBox = new Color32(0xF6, 0xB8, 0x18, 0xD8);
            float w = 7.0f;

            // Perimeter borders
            CreateWorldQuad(parent, "KeepClearTop", new Vector3(roadX, cy + height * 0.5f, 0f), new Vector2(w, 0.18f), yellowBox, -2, sq);
            CreateWorldQuad(parent, "KeepClearBottom", new Vector3(roadX, cy - height * 0.5f, 0f), new Vector2(w, 0.18f), yellowBox, -2, sq);
            CreateWorldQuad(parent, "KeepClearLeft", new Vector3(roadX - w * 0.5f, cy, 0f), new Vector2(0.18f, height), yellowBox, -2, sq);
            CreateWorldQuad(parent, "KeepClearRight", new Vector3(roadX + w * 0.5f, cy, 0f), new Vector2(0.18f, height), yellowBox, -2, sq);

            // Diagonal Criss-Cross hatching inside box
            float diagLen = Mathf.Sqrt(w * w + height * height) * 0.65f;
            float angleDeg = Mathf.Atan2(height, w) * Mathf.Rad2Deg;
            float[] xOffsets = { -1.6f, 0f, 1.6f };
            for (int i = 0; i < xOffsets.Length; i++)
            {
                GameObject d1 = CreateWorldQuad(parent, $"CrossHatchA_{i}", new Vector3(roadX + xOffsets[i], cy, 0f), new Vector2(diagLen * 0.55f, 0.12f), yellowBox, -2, sq);
                d1.transform.rotation = Quaternion.Euler(0f, 0f, angleDeg);
                GameObject d2 = CreateWorldQuad(parent, $"CrossHatchB_{i}", new Vector3(roadX + xOffsets[i], cy, 0f), new Vector2(diagLen * 0.55f, 0.12f), yellowBox, -2, sq);
                d2.transform.rotation = Quaternion.Euler(0f, 0f, -angleDeg);
            }
        }

        private static void BuildTrackBedAndRails(Transform parent, float roadX, float trackY, Sprite sq)
        {
            Color ballast = new Color32(0x63, 0x5D, 0x55, 0xFF);
            Color sleeper = new Color32(0x4F, 0x3B, 0x2B, 0xFF);
            Color railShadow = new Color32(0x2B, 0x30, 0x36, 0xFF);
            Color steelRail = new Color32(0xD2, 0xD8, 0xE0, 0xFF);

            // Gravel ballast bed outside asphalt shoulders (asphalt sits flush on -5, ballast on -6 left & right, and rail groove -1/0 across road!)
            float trackSpan = 160f;
            CreateWorldQuad(parent, "BallastBed", new Vector3(roadX, trackY, 0f), new Vector2(trackSpan, 2.35f), ballast, -6, sq);

            // Sleepers across entire track
            for (float sx = roadX - 74f; sx <= roadX + 74f; sx += 1.05f)
            {
                CreateWorldQuad(parent, "Sleeper", new Vector3(sx, trackY, 0f), new Vector2(0.32f, 1.92f), sleeper, -1, sq);
            }

            // Parallel steel rails + recessed dark groove
            CreateWorldQuad(parent, "RailGrooveTop", new Vector3(roadX, trackY + 0.54f, 0f), new Vector2(trackSpan, 0.24f), railShadow, 0, sq);
            CreateWorldQuad(parent, "RailSteelTop", new Vector3(roadX, trackY + 0.54f, 0f), new Vector2(trackSpan, 0.11f), steelRail, 1, sq);

            CreateWorldQuad(parent, "RailGrooveBot", new Vector3(roadX, trackY - 0.54f, 0f), new Vector2(trackSpan, 0.24f), railShadow, 0, sq);
            CreateWorldQuad(parent, "RailSteelBot", new Vector3(roadX, trackY - 0.54f, 0f), new Vector2(trackSpan, 0.11f), steelRail, 1, sq);
        }

        private static void BuildTracksideSignage(
            Transform parent,
            int index,
            string gateCode,
            float roadX,
            float cy,
            float stopY,
            bool isManned,
            bool isDoubleTrack,
            Sprite sq)
        {
            float leftEdgeX = roadX - 4.75f;

            // Countdown Distance Posts: 200m (two stripes) and 100m (one stripe) on left verge (Indian LHT)
            CreateCountdownMarker(parent, new Vector2(leftEdgeX, cy - 17f), 2, "200m", sq);
            CreateCountdownMarker(parent, new Vector2(leftEdgeX, cy - 10f), 1, "100m", sq);

            // Yellow Diamond "Railway Crossing Ahead" Sign
            GameObject diamondGo = FindOrCreateChild(parent, "RailAheadDiamond");
            diamondGo.transform.position = new Vector3(leftEdgeX - 0.2f, cy - 13.5f, 0f);
            CreateWorldQuad(diamondGo.transform, "Post", new Vector3(0f, -0.6f, 0f), new Vector2(0.14f, 1.2f), new Color32(0x55, 0x5D, 0x65, 0xFF), 2, sq);
            GameObject plate = CreateWorldQuad(diamondGo.transform, "DiamondPlate", Vector3.zero, new Vector2(1.25f, 1.25f), new Color32(0xFF, 0xC8, 0x00, 0xFF), 3, sq);
            plate.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            CreateWorldQuad(diamondGo.transform, "RailIcon", Vector3.zero, new Vector2(0.14f, 0.72f), Color.black, 4, sq);
            CreateWorldText(diamondGo.transform, new Vector3(0f, -1.15f, 0f), isManned ? "GATE AHEAD" : "UNMANNED\nCROSSING", 2.1f, Color.white);

            // Red-and-White St. Andrew's Crossbuck Sign
            GameObject crossbuck = FindOrCreateChild(parent, "CrossbuckSign");
            crossbuck.transform.position = new Vector3(leftEdgeX, stopY + 1.4f, 0f);
            CreateWorldQuad(crossbuck.transform, "Post", new Vector3(0f, -0.7f, 0f), new Vector2(0.14f, 1.4f), Color.gray, 2, sq);
            GameObject bladeA = CreateWorldQuad(crossbuck.transform, "BladeA", new Vector3(0f, 0.2f, 0f), new Vector2(1.55f, 0.24f), Color.white, 3, sq);
            bladeA.transform.rotation = Quaternion.Euler(0f, 0f, 36f);
            CreateWorldQuad(bladeA.transform, "TipAL", new Vector3(-0.62f, 0f, 0f), new Vector2(0.32f, 0.24f), new Color32(0xD6, 0x28, 0x28, 0xFF), 4, sq);
            CreateWorldQuad(bladeA.transform, "TipAR", new Vector3(0.62f, 0f, 0f), new Vector2(0.32f, 0.24f), new Color32(0xD6, 0x28, 0x28, 0xFF), 4, sq);

            GameObject bladeB = CreateWorldQuad(crossbuck.transform, "BladeB", new Vector3(0f, 0.2f, 0f), new Vector2(1.55f, 0.24f), Color.white, 3, sq);
            bladeB.transform.rotation = Quaternion.Euler(0f, 0f, -36f);
            CreateWorldQuad(bladeB.transform, "TipBL", new Vector3(-0.62f, 0f, 0f), new Vector2(0.32f, 0.24f), new Color32(0xD6, 0x28, 0x28, 0xFF), 4, sq);
            CreateWorldQuad(bladeB.transform, "TipBR", new Vector3(0.62f, 0f, 0f), new Vector2(0.32f, 0.24f), new Color32(0xD6, 0x28, 0x28, 0xFF), 4, sq);

            if (isDoubleTrack)
            {
                CreateWorldText(crossbuck.transform, new Vector3(0f, -0.65f, 0f), "2 TRACKS", 2.2f, new Color32(0xFF, 0xE8, 0x00, 0xFF));
            }

            // Emergency Railway Helpline / Gate Number Signboard (blue railway info board)
            GameObject helpBoard = FindOrCreateChild(parent, $"HelplineBoard_{gateCode}");
            helpBoard.transform.position = new Vector3(roadX + 5.6f, stopY + 0.5f, 0f);
            CreateWorldQuad(helpBoard.transform, "BoardBg", Vector3.zero, new Vector2(3.15f, 1.05f), new Color32(0x13, 0x38, 0x70, 0xFF), 3, sq);
            CreateWorldText(helpBoard.transform, Vector3.zero, $"EMERGENCY HELPLINE: 139\nGATE NO. {gateCode}", 1.85f, Color.white);

            // Unmanned Crossing (Mission 5) adds crisp Red Octagonal STOP Sign
            if (!isManned)
            {
                GameObject stopObj = FindOrCreateChild(parent, "StopSign_M5");
                stopObj.transform.position = new Vector3(leftEdgeX - 0.4f, stopY, 0f);
                Sprite stopSpr = Resources.Load<Sprite>("Signs/STOP");
                if (stopSpr != null)
                {
                    SpriteRenderer sr = GetOrAdd<SpriteRenderer>(stopObj);
                    sr.sprite = stopSpr;
                    sr.sortingOrder = 5;
                    stopObj.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
                }
                else
                {
                    CreateWorldQuad(stopObj.transform, "StopOctagon", Vector3.zero, new Vector2(1.25f, 1.25f), new Color32(0xD6, 0x22, 0x22, 0xFF), 4, sq);
                    CreateWorldText(stopObj.transform, Vector3.zero, "STOP", 2.6f, Color.white);
                }
            }
        }

        private static void CreateCountdownMarker(Transform parent, Vector2 pos, int stripeCount, string label, Sprite sq)
        {
            GameObject marker = FindOrCreateChild(parent, $"Countdown_{label}");
            marker.transform.position = new Vector3(pos.x, pos.y, 0f);
            CreateWorldQuad(marker.transform, "Board", Vector3.zero, new Vector2(0.55f, 1.35f), Color.white, 3, sq);
            for (int i = 0; i < stripeCount; i++)
            {
                GameObject stripe = CreateWorldQuad(marker.transform, $"Stripe_{i}", new Vector3(0f, 0.25f - i * 0.45f, 0f), new Vector2(0.62f, 0.16f), new Color32(0xD6, 0x22, 0x22, 0xFF), 4, sq);
                stripe.transform.rotation = Quaternion.Euler(0f, 0f, -26f);
            }
            CreateWorldText(marker.transform, new Vector3(0f, -0.95f, 0f), label, 2.0f, Color.white);
        }

        private static void BuildGateAndSignalPost(
            Transform parent,
            bool isNearGate,
            float postX,
            float gateY,
            RailwayCrossingController ctrl,
            Sprite sq,
            Sprite ci)
        {
            GameObject postGo = FindOrCreateChild(parent, isNearGate ? "NearGateAssembly" : "FarGateAssembly");
            postGo.transform.position = new Vector3(postX, gateY, 0f);

            // Pedestal
            CreateWorldQuad(postGo.transform, "Pedestal", Vector3.zero, new Vector2(0.65f, 0.65f), new Color32(0x2D, 0x33, 0x3B, 0xFF), 5, ci);

            // Alternating Wig-Wag Lamp Heads + Halos
            GameObject housing = CreateWorldQuad(postGo.transform, "SignalHousing", new Vector3(0f, 0.45f, 0f), new Vector2(1.05f, 0.46f), Color.black, 6, sq);
            SpriteRenderer lampL = CreateWorldQuad(housing.transform, "LampL", new Vector3(-0.26f, 0f, 0f), new Vector2(0.32f, 0.32f), Color.red, 7, ci).GetComponent<SpriteRenderer>();
            SpriteRenderer lampR = CreateWorldQuad(housing.transform, "LampR", new Vector3(0.26f, 0f, 0f), new Vector2(0.32f, 0.32f), Color.red, 7, ci).GetComponent<SpriteRenderer>();

            // Boom Gate Pivot & Red/White Striped Arm
            GameObject pivot = FindOrCreateChild(postGo.transform, "BoomPivot");
            pivot.transform.localPosition = Vector3.zero;

            float dir = isNearGate ? 1f : -1f;
            float armLen = 8.4f;
            const int stripeSegments = 10;
            float segW = armLen / stripeSegments;
            for (int s = 0; s < stripeSegments; s++)
            {
                Color c = (s % 2 == 0) ? new Color32(0xE0, 0x24, 0x24, 0xFF) : Color.white;
                float cx = dir * (0.25f + s * segW + segW * 0.5f);
                CreateWorldQuad(pivot.transform, $"ArmSeg_{s}", new Vector3(cx, 0f, 0f), new Vector2(segW + 0.02f, 0.24f), c, 8, sq);
            }

            if (isNearGate)
            {
                ctrl.nearArmPivot = pivot.transform;
                ctrl.nearLampLeft = lampL;
                ctrl.nearLampRight = lampR;
                ctrl.nearHaloLeft = CreateWorldQuad(housing.transform, "HaloL", new Vector3(-0.26f, 0f, 0f), new Vector2(0.95f, 0.95f), Color.red, 6, ci).GetComponent<SpriteRenderer>();
                ctrl.nearHaloRight = CreateWorldQuad(housing.transform, "HaloR", new Vector3(0.26f, 0f, 0f), new Vector2(0.95f, 0.95f), Color.red, 6, ci).GetComponent<SpriteRenderer>();
            }
            else
            {
                ctrl.farArmPivot = pivot.transform;
                ctrl.farLampLeft = lampL;
                ctrl.farLampRight = lampR;
            }
        }

        // ==================== PLAYER, TRAINS & AI ====================
        private static Level10PlayerCar BuildPlayerCar(Transform env, Sprite sq, Sprite ci)
        {
            GameObject carObj = FindOrCreateChild(env, "Level10PlayerCar");
            carObj.transform.position = new Vector3(Level10Layout.TownRoadX - Level10Layout.LaneHalfOffset, -12f, 0f);
            carObj.transform.localScale = new Vector3(0.68f, 0.68f, 1f);

            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(carObj);
            sr.sprite = LoadSpriteOrSquare(CarBluePath);
            sr.sortingOrder = 10;

            CapsuleCollider2D col = GetOrAdd<CapsuleCollider2D>(carObj);
            col.size = new Vector2(1.45f, 3.05f);
            col.direction = CapsuleDirection2D.Vertical;
            col.isTrigger = false;

            SpriteRenderer blL = CreateWorldQuad(carObj.transform, "BrakeLightL", new Vector3(-0.48f, -1.55f, 0f), new Vector2(0.32f, 0.18f), Color.red, 11, ci).GetComponent<SpriteRenderer>();
            SpriteRenderer blR = CreateWorldQuad(carObj.transform, "BrakeLightR", new Vector3(0.48f, -1.55f, 0f), new Vector2(0.32f, 0.18f), Color.red, 11, ci).GetComponent<SpriteRenderer>();

            // Pre-built evacuated driver character for Mission 6 Option B
            GameObject driverGo = FindOrCreateChild(env, "EvacuatedDriver");
            driverGo.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
            SpriteRenderer dsr = GetOrAdd<SpriteRenderer>(driverGo);
            dsr.sprite = LoadSpriteOrCircle(DriverPath);
            dsr.sortingOrder = 11;
            driverGo.SetActive(false);

            Level10PlayerCar player = GetOrAdd<Level10PlayerCar>(carObj);
            player.SetBrakeLights(new[] { blL, blR });
            player.SetEvacuatedDriver(driverGo.transform);
            return player;
        }

        private static Level10Train[] BuildTrains(Transform env, Sprite sq, Sprite ci)
        {
            GameObject trainsParent = FindOrCreateChild(env, "Trains");
            Level10Train[] trains = new Level10Train[6];

            Color[] trainBodyColors =
            {
                new Color32(0x1E, 0x56, 0xA0, 0xFF), // Express passenger blue
                new Color32(0xC0, 0x39, 0x2B, 0xFF), // Express red
                new Color32(0xE6, 0x7E, 0x22, 0xFF), // High-speed second train orange
                new Color32(0x1E, 0x56, 0xA0, 0xFF), // Town express
                new Color32(0x5B, 0x4A, 0x3E, 0xFF), // Rural freight train brown
                new Color32(0xC0, 0x39, 0x2B, 0xFF)  // Final fast train crimson
            };

            for (int i = 0; i < 6; i++)
            {
                GameObject trainGo = FindOrCreateChild(trainsParent.transform, $"Train_{i + 1}");
                Level10Train train = trainGo.AddComponent<Level10Train>();

                GameObject visualRoot = FindOrCreateChild(trainGo.transform, "VisualRoot");
                Color bodyCol = trainBodyColors[i];

                // Locomotive Engine (front +X) + 3 Coaches trailing -X
                CreateWorldQuad(visualRoot.transform, "LocoBody", new Vector3(8.5f, 0f, 0f), new Vector2(8.5f, 2.05f), bodyCol, 12, sq);
                CreateWorldQuad(visualRoot.transform, "LocoStripe", new Vector3(8.5f, 0f, 0f), new Vector2(8.5f, 0.36f), new Color32(0xFF, 0xD4, 0x26, 0xFF), 13, sq);
                CreateWorldQuad(visualRoot.transform, "LocoWindshield", new Vector3(11.6f, 0f, 0f), new Vector2(0.8f, 1.55f), new Color32(0x1C, 0x27, 0x33, 0xFF), 13, sq);
                CreateWorldQuad(visualRoot.transform, "HeadlightDot", new Vector3(12.8f, 0f, 0f), new Vector2(0.35f, 0.65f), new Color(1f, 0.96f, 0.72f, 1f), 14, ci);

                // Headlight beam cone pointing +X
                Sprite beamSpr = LoadSpriteOrSquare(HeadlightBeamPath);
                GameObject beamGo = CreateWorldQuad(visualRoot.transform, "HeadlightCone", new Vector3(18.5f, 0f, 0f), new Vector2(6f, 11.5f), new Color(1f, 0.95f, 0.65f, 0.28f), 11, beamSpr);
                beamGo.transform.rotation = Quaternion.Euler(0f, 0f, -90f);

                for (int w = 0; w < 3; w++)
                {
                    float wx = 0f - w * 8.6f;
                    CreateWorldQuad(visualRoot.transform, $"Coach_{w}", new Vector3(wx, 0f, 0f), new Vector2(7.8f, 1.95f), bodyCol * 0.92f, 12, sq);
                    CreateWorldQuad(visualRoot.transform, $"CoachStripe_{w}", new Vector3(wx, 0f, 0f), new Vector2(7.8f, 0.28f), Color.white, 13, sq);
                }

                train.ConfigureVisualRoot(visualRoot.transform, beamGo.transform);
                train.ResetTrain();
                trains[i] = train;
            }

            return trains;
        }

        private static void BuildAIEntities(
            Transform env,
            out CrossingAIEntity[] m1Queue,
            out CrossingAIEntity[] m2Jam,
            out CrossingAIEntity m3Scooter,
            out CrossingAIEntity m4Ped,
            out CrossingAIEntity m4Bike,
            out CrossingAIEntity[] oncoming)
        {
            GameObject aiParent = FindOrCreateChild(env, "AI_Entities");
            Sprite redCar = LoadSpriteOrSquare(CarRedPath);
            Sprite taxi = LoadSpriteOrSquare(TaxiPath);
            Sprite bus = LoadSpriteOrSquare(BusPath);
            Sprite pedSpr = LoadSpriteOrCircle(PedBoyPath);
            Sprite sq = LoadSpriteOrSquare(WorldSquarePath);
            Sprite ci = LoadSpriteOrCircle(WorldCirclePath);

            float leftLaneX = Level10Layout.TownRoadX - Level10Layout.LaneHalfOffset;

            // Mission 1: 2 queued AI cars stopped behind Crossing 1 stop line (Indian LHT Left Lane)
            m1Queue = new[]
            {
                SpawnVehicleEntity(aiParent.transform, "M1_QueueCar_Front", new Vector3(leftLaneX, Level10Layout.Crossing1Y - 6.1f, 0f), redCar, 0.66f, true, false),
                SpawnVehicleEntity(aiParent.transform, "M1_QueueCar_Rear", new Vector3(leftLaneX, Level10Layout.Crossing1Y - 9.8f, 0f), taxi, 0.66f, true, false)
            };

            // Mission 2: 3 jammed AI cars backed up right past Crossing 2 tracks (Indian LHT Left Lane)
            m2Jam = new[]
            {
                SpawnVehicleEntity(aiParent.transform, "M2_JamCar_Lead", new Vector3(leftLaneX, Level10Layout.Crossing2Y + 8.5f, 0f), bus, 0.72f, true, false),
                SpawnVehicleEntity(aiParent.transform, "M2_JamCar_Mid", new Vector3(leftLaneX, Level10Layout.Crossing2Y + 4.4f, 0f), redCar, 0.66f, true, false),
                SpawnVehicleEntity(aiParent.transform, "M2_JamCar_Tail", new Vector3(leftLaneX, Level10Layout.Crossing2Y + 2.6f, 0f), taxi, 0.66f, true, false)
            };

            // Mission 3: Impatient AI scooter in adjacent edge
            m3Scooter = SpawnScooterEntity(aiParent.transform, "M3_ImpatientScooter", new Vector3(Level10Layout.TownRoadX - 0.62f, Level10Layout.Crossing3Y - 9.2f, 0f), sq, ci);

            // Mission 4: Reckless Pedestrian & Cyclist ducking across gate
            GameObject pedGo = FindOrCreateChild(aiParent.transform, "M4_RecklessPedestrian");
            pedGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            SpriteRenderer psr = GetOrAdd<SpriteRenderer>(pedGo);
            psr.sprite = pedSpr;
            psr.sortingOrder = 11;
            m4Ped = GetOrAdd<CrossingAIEntity>(pedGo);
            m4Ped.ConfigureRecklessCrosser(
                CrossingEntityMode.RecklessPedestrian,
                new Vector3(-5.8f, Level10Layout.Crossing4Y - 2.1f, 0f),
                new Vector3(5.8f, Level10Layout.Crossing4Y + 1.4f, 0f),
                3.6f);

            m4Bike = SpawnCyclistEntity(
                aiParent.transform,
                "M4_RecklessCyclist",
                new Vector3(5.8f, Level10Layout.Crossing4Y - 1.4f, 0f),
                new Vector3(-5.8f, Level10Layout.Crossing4Y + 1.8f, 0f),
                sq,
                ci);

            // Oncoming two-way lane traffic (Indian LHT: strictly lane-locked on Right Southbound lane)
            oncoming = new CrossingAIEntity[4];
            float[] spawnYs = { 75f, 145f, 208f, 368f };
            Sprite[] sprites = { taxi, redCar, bus, redCar };
            for (int i = 0; i < oncoming.Length; i++)
            {
                float oncomingX = Level10Layout.GetRoadCenterXAtY(spawnYs[i]) + Level10Layout.LaneHalfOffset;
                CrossingAIEntity ent = SpawnVehicleEntity(
                    aiParent.transform,
                    $"OncomingAI_{i}",
                    new Vector3(oncomingX, spawnYs[i], 0f),
                    sprites[i],
                    i == 2 ? 0.72f : 0.65f,
                    false,
                    true);
                ent.ConfigureOncoming(oncomingX, spawnYs[i], -22f, 5.2f);
                oncoming[i] = ent;
            }
        }

        private static CrossingAIEntity SpawnVehicleEntity(Transform parent, string name, Vector3 pos, Sprite spr, float scale, bool configureQueued, bool isOncoming)
        {
            GameObject go = FindOrCreateChild(parent, name);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);

            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(go);
            sr.sprite = spr;
            sr.sortingOrder = 9;

            CapsuleCollider2D col = GetOrAdd<CapsuleCollider2D>(go);
            col.size = new Vector2(1.4f, 2.95f);
            col.direction = CapsuleDirection2D.Vertical;
            col.isTrigger = false;

            CrossingAIEntity ent = GetOrAdd<CrossingAIEntity>(go);
            if (configureQueued && !isOncoming) ent.ConfigureQueuedCar(pos, pos.x);
            return ent;
        }

        private static CrossingAIEntity SpawnScooterEntity(Transform parent, string name, Vector3 pos, Sprite sq, Sprite ci)
        {
            GameObject go = FindOrCreateChild(parent, name);
            go.transform.position = pos;
            CreateWorldQuad(go.transform, "WheelFront", new Vector3(0f, 0.45f, 0f), new Vector2(0.18f, 0.38f), Color.black, 9, ci);
            CreateWorldQuad(go.transform, "ScooterBody", Vector3.zero, new Vector2(0.45f, 1.05f), new Color32(0xFF, 0x6F, 0x00, 0xFF), 10, sq);
            CreateWorldQuad(go.transform, "RiderHelmet", new Vector3(0f, -0.05f, 0f), new Vector2(0.38f, 0.38f), Color.white, 11, ci);

            CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.55f, 1.25f);
            col.direction = CapsuleDirection2D.Vertical;

            CrossingAIEntity ent = go.AddComponent<CrossingAIEntity>();
            ent.ConfigureImpatientScooter(pos);
            return ent;
        }

        private static CrossingAIEntity SpawnCyclistEntity(Transform parent, string name, Vector3 from, Vector3 to, Sprite sq, Sprite ci)
        {
            GameObject go = FindOrCreateChild(parent, name);
            CreateWorldQuad(go.transform, "Frame", Vector3.zero, new Vector2(0.24f, 1.15f), new Color32(0x00, 0xA8, 0xE8, 0xFF), 10, sq);
            CreateWorldQuad(go.transform, "Handlebars", new Vector3(0f, 0.42f, 0f), new Vector2(0.62f, 0.12f), Color.gray, 11, sq);
            CreateWorldQuad(go.transform, "RiderHelmet", new Vector3(0f, -0.04f, 0f), new Vector2(0.40f, 0.40f), new Color32(0xFF, 0xE8, 0x00, 0xFF), 12, ci);

            CrossingAIEntity ent = go.AddComponent<CrossingAIEntity>();
            ent.ConfigureRecklessCrosser(CrossingEntityMode.RecklessCyclist, from, to, 4.9f);
            return ent;
        }

        private static void BuildSightlineCones(Transform playerTr, Sprite sq, out GameObject leftCone, out GameObject rightCone)
        {
            Color coneGreen = new Color(0.25f, 0.95f, 0.45f, 0.28f);
            Color coneAmber = new Color(1f, 0.35f, 0.25f, 0.32f);

            leftCone = CreateWorldQuad(playerTr, "SightlineLeftCone", new Vector3(-7.2f, 1.8f, 0f), new Vector2(12f, 3.6f), coneGreen, 11, sq);
            leftCone.SetActive(false);

            rightCone = CreateWorldQuad(playerTr, "SightlineRightCone", new Vector3(7.2f, 1.8f, 0f), new Vector2(12f, 3.6f), coneAmber, 11, sq);
            rightCone.SetActive(false);
        }

        private static Transform BuildWorldGuideArrow(Transform env, Sprite sq)
        {
            GameObject marker = FindOrCreateChild(env, "ActiveStopWaypointMarker");
            CreateWorldQuad(marker.transform, "GlowStrip", Vector3.zero, new Vector2(2.6f, 0.22f), new Color(1f, 0.92f, 0.2f, 0.8f), -1, sq);
            return marker.transform;
        }

        // ==================== STICKER HUD & MODALS ====================
        private static void BuildHUDAndModals(Level10PlayerCar playerCar)
        {
            GameObject canvasGo = FindOrCreate("Level10_Canvas");
            Canvas canvas = GetOrAdd<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            GetOrAdd<GraphicRaycaster>(canvasGo);
            StickerHUDHelper.NormalizeCanvasScaler(canvasGo.transform);

            Level10UIController ui = GetOrAdd<Level10UIController>(canvasGo);
            ui.BindPlayer(playerCar);

            Sprite cardSpr = StickerAssetFactory.GetCard();
            Sprite cardShadowSpr = StickerAssetFactory.GetCardShadow();
            Sprite pillSpr = StickerAssetFactory.GetPill();
            Sprite fillSpr = StickerAssetFactory.GetProgressFill();
            Sprite trackSpr = StickerAssetFactory.GetProgressTrack();
            Sprite circleSpr = StickerAssetFactory.GetCircle();

            // 1. Top-Left Mission Card & Top-Right Score/Safety + Pause Button (Matching Levels 6-9)
            Level10MissionConfig first = Level10MissionDatabase.CreateDefaultMissions()[0];
            ui.missionCardRoot = StickerHUDHelper.EnsureMissionCard(canvas.transform, "MISSION 1 / 6", first.title, first.objectives, new[] { 0, 0, 0 });

            RectTransform scoreCardRt = StickerHUDHelper.EnsureScoreAndMeterCard(canvas.transform, 100, 1f);
            ui.scoreText = scoreCardRt.Find("Face/ScoreValue")?.GetComponent<TMP_Text>();
            ui.safetyPercentText = scoreCardRt.Find("Face/MeterLabel")?.GetComponent<TMP_Text>();
            ui.safetyBarFill = scoreCardRt.Find("Face/MeterBar/Fill")?.GetComponent<Image>();

            StickerHUDHelper.EnsurePauseButton(canvas.transform, ui.TogglePause);

            // 2. Compact Top-Center Status Pill + Single Feedback Toast
            GameObject pill = CreateUIPanel(canvas.transform, "StatusPill", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(330f, 44f), ThemeColors.LightMint, pillSpr);
            StickerAssetFactory.ApplyPillOutline(pill, ThemeColors.Emerald);
            ui.statusPillRoot = pill;
            ui.statusPillBg = pill.GetComponent<Image>();
            ui.statusPillTitle = CreateUIText(pill.transform, "Title", "[ROAD CLEAR]", 13.5f, TextAlignmentOptions.Center, new Vector2(310f, 18f), new Vector2(0f, -5f), new Vector2(0.5f, 1f), ThemeColors.LightTextPositive, FontStyles.Bold);
            ui.statusPillSub = CreateUIText(pill.transform, "Sub", "Drive North toward Crossing 10-A", 10.5f, TextAlignmentOptions.Center, new Vector2(310f, 16f), new Vector2(0f, -24f), new Vector2(0.5f, 1f), ThemeColors.LightTextPositive, FontStyles.Normal);

            GameObject fb = CreateUIPanel(canvas.transform, "FeedbackToast", new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(440f, 42f), ThemeColors.LightSkyMist, pillSpr);
            StickerAssetFactory.ApplyPillOutline(fb, ThemeColors.SkyBlue);
            ui.feedbackBanner = fb;
            ui.feedbackBg = fb.GetComponent<Image>();
            ui.feedbackText = CreateUIText(fb.transform, "Label", "", 14f, TextAlignmentOptions.Center, new Vector2(416f, 32f), Vector2.zero, new Vector2(0.5f, 0.5f), ThemeColors.LightTextInk, FontStyles.Bold);
            fb.SetActive(false);

            // Hidden Sightline Callout placeholder (routed cleanly through single FeedbackToast)
            GameObject sightPanel = CreateUIPanel(canvas.transform, "SightlineCallout", new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(440f, 42f), ThemeColors.LightMint, pillSpr);
            ui.sightlineCalloutPanel = sightPanel;
            ui.sightlineCalloutBg = sightPanel.GetComponent<Image>();
            ui.sightlineCalloutText = CreateUIText(sightPanel.transform, "Label", "Left Track Clear", 14f, TextAlignmentOptions.Center, new Vector2(416f, 32f), Vector2.zero, new Vector2(0.5f, 0.5f), ThemeColors.LightTextPositive, FontStyles.Bold);
            sightPanel.SetActive(false);

            // Emergency Stall Overlay (Mission 6)
            GameObject emerg = CreateUIPanel(canvas.transform, "EmergencyStallOverlay", new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(560f, 70f), ThemeColors.LightCoral, cardSpr);
            StickerAssetFactory.ApplyCardOutline(emerg, ThemeColors.Crimson);
            ui.emergencyOverlay = emerg;
            ui.emergencyCountdownText = CreateUIText(emerg.transform, "PromptText", "TRAIN IMPACT IN: 6.0s\nTAP [R] TO RESTART! | PRESS [F] TO EXIT CAR!", 12.5f, TextAlignmentOptions.Center, new Vector2(540f, 38f), new Vector2(0f, -6f), new Vector2(0.5f, 1f), ThemeColors.LightTextDanger, FontStyles.Bold);

            GameObject ignTrack = CreateUIPanel(emerg.transform, "IgnitionTrack", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(480f, 12f), ThemeColors.LightSkyMist, trackSpr);
            GameObject ignFill = CreateUIPanel(ignTrack.transform, "Fill", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(480f, 12f), ThemeColors.Emerald, fillSpr);
            Image ignImg = ignFill.GetComponent<Image>();
            ignImg.type = Image.Type.Filled;
            ignImg.fillMethod = Image.FillMethod.Horizontal;
            ignImg.fillAmount = 0f;
            ui.ignitionBarFill = ignImg;
            emerg.SetActive(false);

            // 3. Compact Bottom-Left Speedometer (150x76 px)
            BuildBottomLeftSpeedometer(canvas.transform, ui, cardSpr, cardShadowSpr, pillSpr, circleSpr);

            // 4. Standardized KeyCap Control Hint Bar (Bottom-Center, y = 10px below CarIndicatorHUD)
            StickerHUDHelper.EnsureKeyCapHints(canvas.transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("Q / E", "Signal"),
                ("R", "Engine"),
                ("F", "Exit")
            });

            // 5. Compact Bottom-Right Real-Time Minimap
            GameObject mapShadow = CreateUIPanel(canvas.transform, "MiniMap_Shadow", new Vector2(1f, 0f), new Vector2(-16f, 12f), new Vector2(196f, 140f), ThemeColors.LightCardShadow, cardShadowSpr);
            mapShadow.GetComponent<Image>().raycastTarget = false;
            GameObject mapPanel = CreateUIPanel(canvas.transform, "MiniMapPanel", new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(196f, 140f), ThemeColors.LightMinimapBg, cardSpr);
            StickerAssetFactory.ApplyCardOutline(mapPanel, ThemeColors.SkyBlue);
            Level10MiniMapController mm = GetOrAdd<Level10MiniMapController>(mapPanel);
            mm.Initialize(mapPanel.GetComponent<RectTransform>(), playerCar);
            ui.miniMap = mm;

            // 6. One-Time How To Play Modal
            ui.howToPlayModal = BuildHowToPlayModal(canvas.transform, ui);
        }

        private static void BuildBottomLeftSpeedometer(Transform canvasTr, Level10UIController ui, Sprite cardSpr, Sprite shadowSpr, Sprite pillSpr, Sprite circleSpr)
        {
            GameObject warnBadge = CreateUIPanel(canvasTr, "WarningAboveSpeedo", new Vector2(0f, 0f), new Vector2(16f, 128f), new Vector2(180f, 24f), ThemeColors.LightCoral, pillSpr);
            StickerAssetFactory.ApplyPillOutline(warnBadge, ThemeColors.Crimson);
            ui.warningBadgeAboveSpeedo = warnBadge;
            ui.warningBadgeText = CreateUIText(warnBadge.transform, "Label", "WARNING!", 10.5f, TextAlignmentOptions.Center, new Vector2(168f, 20f), Vector2.zero, new Vector2(0.5f, 0.5f), ThemeColors.LightTextDanger, FontStyles.Bold);
            warnBadge.SetActive(false);

            GameObject spShadow = CreateUIPanel(canvasTr, "Speedo_Shadow", new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(150f, 76f), ThemeColors.LightCardShadow, shadowSpr);
            spShadow.GetComponent<Image>().raycastTarget = false;
            GameObject spCard = CreateUIPanel(canvasTr, "SpeedoCard", new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(150f, 76f), ThemeColors.LightCardCream, cardSpr);
            StickerAssetFactory.ApplyCardOutline(spCard, ThemeColors.SkyBlue);

            ui.speedValueText = CreateUIText(spCard.transform, "SpeedVal", "0", 30f, TextAlignmentOptions.MidlineLeft, new Vector2(76f, 34f), new Vector2(12f, -10f), new Vector2(0f, 1f), ThemeColors.LightTextInk, FontStyles.Bold);
            CreateUIText(spCard.transform, "KmhUnit", "KM/H", 10.5f, TextAlignmentOptions.MidlineLeft, new Vector2(48f, 18f), new Vector2(90f, -20f), new Vector2(0f, 1f), ThemeColors.LightTextMuted, FontStyles.Bold);

            GameObject barBg = CreateUIPanel(spCard.transform, "SpeedBar", new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(126f, 9f), ThemeColors.LightSkyMist, StickerAssetFactory.GetProgressTrack());
            StickerAssetFactory.ApplyPillOutline(barBg, ThemeColors.SkyBlue);
            GameObject barFill = CreateUIPanel(barBg.transform, "Fill", new Vector2(0f, 0f), Vector2.zero, Vector2.zero, ThemeColors.Emerald, StickerAssetFactory.GetProgressFill());
            StickerHUDHelper.SetRect(barFill.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);

            GameObject gearPill = CreateUIPanel(canvasTr, "GearPill", new Vector2(0f, 0f), new Vector2(16f, 98f), new Vector2(150f, 24f), ThemeColors.LightMint, pillSpr);
            StickerAssetFactory.ApplyPillOutline(gearPill, ThemeColors.Emerald);
            ui.speedGearBg = gearPill.GetComponent<Image>();
            ui.speedGearText = CreateUIText(gearPill.transform, "GearText", "PARKED", 10.5f, TextAlignmentOptions.Center, new Vector2(140f, 20f), Vector2.zero, new Vector2(0.5f, 0.5f), ThemeColors.LightTextPositive, FontStyles.Bold);

            // Speed limit 40 circular badge cleanly aligned beside the 150x76 speedometer
            GameObject limitCircle = CreateUIPanel(spCard.transform, "SpeedLimitCircle", new Vector2(1f, 0.5f), new Vector2(10f, 0f), new Vector2(46f, 46f), Color.white, StickerAssetFactory.GetSpeedLimitSign());
            limitCircle.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            CreateUIText(limitCircle.transform, "Num", "40", 19f, TextAlignmentOptions.Center, new Vector2(42f, 42f), Vector2.zero, new Vector2(0.5f, 0.5f), ThemeColors.Ink, FontStyles.Bold);
        }

        private static GameObject BuildHowToPlayModal(Transform parent, Level10UIController ui)
        {
            var (modalRoot, cardFace) = StickerHUDHelper.CreateModalBase(parent, "Level10HowToPlayModal", 380f, 520f);

            CreateUIText(cardFace, "Title", "HOW TO PLAY: RAILWAY LEVEL CROSSING", 19.5f, TextAlignmentOptions.Center, new Vector2(480f, 32f), new Vector2(0f, -24f), new Vector2(0.5f, 1f), ThemeColors.LightTextInk, FontStyles.Bold);

            string body =
                "<b>MASTER ALL 6 RAILWAY CROSSING SCENARIOS:</b>\n\n" +
                "• <b>No Overtaking:</b> Never cross double-yellow center lines near a crossing.\n" +
                "• <b>Don't Block the Box:</b> Wait before the white stop line until exit space is clear.\n" +
                "• <b>Double-Track Trap:</b> Wait for <b>BOTH</b> lights to turn OFF and gates to rise fully.\n" +
                "• <b>Unmanned Crossing:</b> Stop to <b>0 KM/H</b>, then press <b>[Q]</b> (Left) & <b>[E]</b> (Right).\n" +
                "• <b>Engine Stall Emergency:</b> Rapidly tap <b>[R]</b> to restart OR press <b>[F]</b> to abandon car!";

            CreateUIText(cardFace, "Body", body, 13.8f, TextAlignmentOptions.TopLeft, new Vector2(470f, 215f), new Vector2(0f, -66f), new Vector2(0.5f, 1f), ThemeColors.LightTextInk, FontStyles.Normal);

            StickerHUDHelper.CreatePrimaryButton(cardFace, "StartLevel10Btn", "GOT IT - START!", new Vector2(0f, -316f), ui.DismissHowToPlay, new Vector2(280f, 44f), 16f);
            return modalRoot;
        }

        // ==================== HELPERS ====================
        private static GameObject CreateWorldQuad(Transform parent, string name, Vector3 pos, Vector2 size, Color col, int sortOrder, Sprite spr)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr != null ? spr : GetFallbackSquare();
            sr.color = col;
            sr.sortingOrder = sortOrder;
            return go;
        }

        private static void CreateWorldText(Transform parent, Vector3 localPos, string text, float size, Color color)
        {
            GameObject go = new GameObject("WorldLabel");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.sortingOrder = 6;
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(8f, 3f);
        }

        private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Sprite spr)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            StickerHUDHelper.SetRect(rt, anchor, anchor, pos, size);
            rt.pivot = anchor;
            Image img = go.GetComponent<Image>();
            img.sprite = spr;
            img.type = spr != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            return go;
        }

        private static TMP_Text CreateUIText(Transform parent, string name, string text, float fontSize, TextAlignmentOptions align, Vector2 size, Vector2 pos, Vector2 anchor, Color col, FontStyles style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            StickerHUDHelper.SetRect(rt, anchor, anchor, pos, size);
            rt.pivot = anchor;
            TMP_Text tmp = go.GetComponent<TMP_Text>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.color = col;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            TMP_FontAsset font = StickerHUDHelper.GetFont();
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static Sprite LoadSpriteOrSquare(string path)
        {
            return TrafficTown2D.Core.RuntimeSpriteLoader.LoadSprite(path, GetFallbackSquare());
        }

        private static Sprite LoadSpriteOrCircle(string path)
        {
            return TrafficTown2D.Core.RuntimeSpriteLoader.LoadSprite(path, GetFallbackCircle());
        }

        private static Sprite GetFallbackSquare()
        {
            if (fallbackSquare != null) return fallbackSquare;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            tex.SetPixels32(px);
            tex.Apply();
            fallbackSquare = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return fallbackSquare;
        }

        private static Sprite GetFallbackCircle()
        {
            if (fallbackCircle != null) return fallbackCircle;
            const int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[s * s];
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float a = Mathf.Clamp01(c - Vector2.Distance(new Vector2(x, y), new Vector2(c, c)));
                    px[y * s + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            fallbackCircle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return fallbackCircle;
        }

        private static GameObject FindOrCreate(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go : new GameObject(name);
        }

        private static GameObject FindOrCreateChild(Transform parent, string name)
        {
            Transform ch = parent.Find(name);
            if (ch != null) return ch.gameObject;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            return comp != null ? comp : go.AddComponent<T>();
        }
    }
}
