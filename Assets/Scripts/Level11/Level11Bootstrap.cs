using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrafficTown2D.Core;
using TrafficTown2D.Gameplay;
using TrafficTown2D.Player;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Self-contained runtime & editor scene builder for Level 11: Helmet, Pillion & Urban Speed Checkpoint.
    /// Constructs the Eastbound urban boulevard, 3 roadside bays, 40 km/h speed checkpoint + traffic officer,
    /// ambient traffic, playable 2D motorcycle + rider/pillion helmet visuals, and Sticker HUD.
    /// </summary>
    public class Level11Bootstrap : MonoBehaviour
    {
        private const string VersionMarkerName = "Level11_BikeWorld_v2_LHT";

        private const string WorldSquarePath = "Assets/Sprites/Generated/WorldSquare.png";
        private const string WorldCirclePath = "Assets/Sprites/Generated/WorldCircle.png";
        private const string CarRedPath = "Assets/Sprites/Vehicles/CarRedTopDown.png";
        private const string TaxiPath = "Assets/Sprites/Vehicles/TaxiTopDown.png";
        private const string BusPath = "Assets/Sprites/Vehicles/BusTopDown.png";
        private const string PillionNpcPath = "Assets/Sprites/Characters/ChildGirlTopDown.png";
        private const string GuardNpcPath = "Assets/Sprites/Characters/CrossingGuardTopDown.png";
        private const string CheckeredPath = "Assets/Sprites/Environment/CheckeredFinish.png";

        private static Sprite fallbackSquare;
        private static Sprite fallbackCircle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Level11")
            {
                try { EnsureLevel11Scene(); }
                catch (System.Exception ex) { Debug.LogException(ex); }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.name == "Level11")
            {
                EnsureLevel11Scene();
            }
        }

        private void Awake()
        {
            EnsureLevel11Scene();
        }

        private static bool isEnsuringScene;

        /// <summary>Builds or ensures the complete Level 11 scene hierarchy.</summary>
        public static void EnsureLevel11Scene()
        {
            if (isEnsuringScene) return;
            isEnsuringScene = true;
            try
            {
                EnsureLevel11SceneInternal();
            }
            finally
            {
                isEnsuringScene = false;
            }
        }

        private static void EnsureLevel11SceneInternal()
        {
            GameObject existingEnv = GameObject.Find("Environment");
            bool alreadyBuilt = existingEnv != null
                && existingEnv.transform.Find(VersionMarkerName) != null
                && FindAnyObjectByType<BikeController>() != null
                && GameObject.Find("Level11_Canvas") != null;

            if (alreadyBuilt)
            {
                LevelIntroController.HealRuntimeCanvasAndInput("Level11_Canvas");
                return;
            }

            ClearLegacyObjects();

            Camera cam = EnsureCamera();
            EnsureGlobalLight();
            EnsureEventSystem();

            GameObject services = FindOrCreate("Services");
            SceneLoader sceneLoader = GetOrAdd<SceneLoader>(services);
            GetOrAdd<GameManager>(services);

            GameObject env = FindOrCreate("Environment");
            FindOrCreateChild(env.transform, VersionMarkerName);

            Sprite sq = LoadSpriteOrSquare(WorldSquarePath);
            Sprite ci = LoadSpriteOrCircle(WorldCirclePath);

            BuildUrbanRoadAndScenery(env.transform, sq, ci);
            BuildAmbientTraffic(env.transform, sq);

            GameObject systems = FindOrCreate("Level11_Systems");
            ScoreManager scoreMgr = GetOrAdd<ScoreManager>(systems);

            GameObject canvasGo = FindOrCreate("Level11_Canvas");
            Canvas canvas = GetOrAdd<Canvas>(canvasGo);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            GetOrAdd<GraphicRaycaster>(canvasGo);
            StickerHUDHelper.NormalizeCanvasScaler(canvasGo.transform);

            LevelUIController levelUI = BuildStandardLevelUI(canvasGo.transform, scoreMgr, sceneLoader);
            FeedbackController feedbackCtrl = BuildFeedbackBanner(canvasGo.transform, systems);
            LevelIntroController.Ensure(canvasGo.transform);

            BuildCustomLevel11Widgets(
                canvasGo.transform,
                out TMP_Text speedTxt,
                out TMP_Text helmetTxt,
                out Image helmetBg,
                out Image leftChipBg,
                out Image rightChipBg,
                out GameObject policeWarnGo,
                out TMP_Text policeWarnTxt,
                out Level11EndQuizModal endQuizModal);

            BikeController bike = BuildMotorcycle(
                env.transform,
                sq,
                ci,
                out GameObject riderHelmet,
                out GameObject riderBare,
                out GameObject pillionBody,
                out GameObject pillionHelmet,
                out GameObject pillionBare);

            BikeHelmetController helmetCtrl = GetOrAdd<BikeHelmetController>(bike.gameObject);
            helmetCtrl.Configure(bike, levelUI, riderHelmet, riderBare, pillionBody, pillionHelmet, pillionBare);

            BuildZones(
                env.transform,
                helmetCtrl,
                levelUI,
                sq,
                ci,
                out PillionPickupZone exitZone,
                out PillionPickupZone pickupZone,
                out SpeedCheckpointZone checkpointZone,
                out DestinationBayZone destZone);

            Level11Manager mgr = GetOrAdd<Level11Manager>(systems);
            mgr.Configure(
                bike,
                helmetCtrl,
                exitZone,
                pickupZone,
                checkpointZone,
                destZone,
                levelUI,
                scoreMgr,
                cam,
                speedTxt,
                helmetTxt,
                helmetBg,
                leftChipBg,
                rightChipBg,
                policeWarnGo,
                policeWarnTxt,
                endQuizModal);

            GetOrAdd<Level11Bootstrap>(FindOrCreate("Level11Bootstrap"));
            levelUI.EnsureStickerHUD();

            // Ensure SceneLoader/FeedbackController stay cleanly non-destroyed if needed
            if (feedbackCtrl != null) feedbackCtrl.Clear();
        }

        private static void ClearLegacyObjects()
        {
            string[] names =
            {
                "Environment", "Level11_Systems", "Level11_Canvas", "Level11Bootstrap", "Traffic"
            };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject go = GameObject.Find(names[i]);
                if (go != null)
                {
                    go.name = "__Disposed_" + names[i];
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
                GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                cam = go.GetComponent<Camera>();
            }
            else if (cam.GetComponent<AudioListener>() == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 7.4f;
            cam.backgroundColor = new Color32(0x3E, 0x7A, 0x3E, 0xFF);
            cam.transform.position = new Vector3(-19f, 0.4f, -10f);
            GetOrAdd<UniversalAdditionalCameraData>(cam.gameObject);
            return cam;
        }

        private static void EnsureGlobalLight()
        {
            if (FindAnyObjectByType<Light2D>() != null) return;
            Light2D l = new GameObject("Global Light 2D").AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Global;
            l.intensity = 1f;
            l.color = Color.white;
        }

        private static void EnsureEventSystem()
        {
            EventSystem es = FindAnyObjectByType<EventSystem>();
            if (es == null)
            {
                es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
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

        // ==================== ROAD, BAYS & SCENERY ====================
        private static void BuildUrbanRoadAndScenery(Transform env, Sprite sq, Sprite ci)
        {
            Color grass = new Color32(0x3E, 0x7A, 0x3E, 0xFF);
            Color curb = new Color32(0x9A, 0xA1, 0xA8, 0xFF);
            Color asphalt = new Color32(0x26, 0x2B, 0x30, 0xFF);
            Color bayAsphalt = new Color32(0x2E, 0x35, 0x3D, 0xFF);

            CreateWorldQuad(env, "GrassGround", new Vector3(58f, 0f, 5f), new Vector2(215f, 44f), grass, -20, sq);

            GameObject road = FindOrCreateChild(env, "RoadNetwork");
            CreateWorldQuad(road.transform, "MainCurb", new Vector3(58f, 0f, 0f), new Vector2(188f, 8.3f), curb, -10, sq);
            CreateWorldQuad(road.transform, "MainAsphalt", new Vector3(58f, 0f, 0f), new Vector2(188f, 7.4f), asphalt, -5, sq);

            // Road edge lines & dashed center divider
            CreateWorldQuad(road.transform, "TopWhiteEdge", new Vector3(58f, 3.45f, 0f), new Vector2(186f, 0.14f), Color.white, -2, sq);
            CreateWorldQuad(road.transform, "BotWhiteEdge", new Vector3(58f, -3.45f, 0f), new Vector2(186f, 0.14f), Color.white, -2, sq);
            for (float x = -32f; x <= 148f; x += 4.0f)
            {
                CreateWorldQuad(road.transform, "CenterDash", new Vector3(x, 0f, 0f), new Vector2(2.0f, 0.16f), Color.white, -2, sq);
            }

            // 3 Recessed Curbside Parking Bays along Top/North Left-Hand Edge (Indian LHT: Y = +4.6)
            BuildCurbsideBayVisual(road.transform, "StartParkingBay", new Vector2(-22.5f, 4.6f), new Vector2(10.5f, 2.5f), curb, bayAsphalt, new Color32(0xFF, 0xE8, 0x00, 0xFF), "START BAY", sq, isTopBay: true);
            BuildCurbsideBayVisual(road.transform, "PillionPickupBay", new Vector2(22f, 4.6f), new Vector2(11f, 2.5f), curb, bayAsphalt, new Color32(0x22, 0xC5, 0x5E, 0xFF), "PILLION PICKUP", sq, isTopBay: true);
            BuildCurbsideBayVisual(road.transform, "DestinationBay", new Vector2(129.0f, 4.6f), new Vector2(11.5f, 2.5f), curb, bayAsphalt, new Color32(0x8B, 0x4D, 0xFF, 0xFF), "FINISH BAY", sq, isTopBay: true);

            Sprite checkered = LoadSpriteOrSquare(CheckeredPath);
            CreateWorldQuad(road.transform, "FinishCheckered", new Vector3(134.35f, 4.6f, 0f), new Vector2(0.75f, 2.4f), Color.white, -1, checkered);

            // Solid Curb & Road End Boundary Colliders (keep bike on playable road + Top/Left bays)
            GameObject bounds = FindOrCreateChild(env, "RoadBoundaries");
            CreateSolidBoundary(bounds.transform, "BotCurbBound", new Vector2(58f, -4.15f), new Vector2(190f, 1.0f));
            CreateSolidBoundary(bounds.transform, "TopCurb_Gap0", new Vector2(-29.5f, 4.45f), new Vector2(3.5f, 1.4f));
            CreateSolidBoundary(bounds.transform, "TopCurb_Gap1", new Vector2(-0.375f, 4.45f), new Vector2(33.75f, 1.4f));
            CreateSolidBoundary(bounds.transform, "TopCurb_Gap2", new Vector2(75.375f, 4.45f), new Vector2(95.75f, 1.4f));
            CreateSolidBoundary(bounds.transform, "TopCurb_Gap3", new Vector2(141.0f, 4.45f), new Vector2(12.5f, 1.4f));
            CreateSolidBoundary(bounds.transform, "TopCurb_BehindBays", new Vector2(58f, 6.75f), new Vector2(190f, 1.0f));
            CreateSolidBoundary(bounds.transform, "LeftRoadEnd", new Vector2(-31.2f, 0f), new Vector2(1.2f, 16f));
            CreateSolidBoundary(bounds.transform, "RightRoadEnd", new Vector2(147.2f, 0f), new Vector2(1.2f, 16f));

            // Urban Buildings & Roadside Trees (positioned along South verge clear of Top LHT bays)
            GameObject scenery = FindOrCreateChild(env, "Scenery");
            Color[] bColors =
            {
                new Color32(0x6D, 0x8E, 0xA8, 0xFF),
                new Color32(0xC9, 0x6A, 0x52, 0xFF),
                new Color32(0xD8, 0xA9, 0x5D, 0xFF),
                new Color32(0x88, 0x7A, 0x9C, 0xFF)
            };

            for (float bx = -24f; bx <= 140f; bx += 22f)
            {
                Color c = bColors[Mathf.Abs(Mathf.RoundToInt(bx)) % bColors.Length];
                CreateWorldQuad(scenery.transform, "BuildingShadow", new Vector3(bx + 0.35f, -9.5f, 0f), new Vector2(9f, 6.2f), new Color(0f, 0f, 0f, 0.25f), 4, sq);
                CreateWorldQuad(scenery.transform, "Building", new Vector3(bx, -9.8f, 0f), new Vector2(9f, 6.2f), c, 5, sq);
                CreateWorldQuad(scenery.transform, "Roof", new Vector3(bx, -9.8f, 0f), new Vector2(6.5f, 4.4f), c * 0.8f, 6, sq);

                CreateWorldQuad(scenery.transform, "TreeDark", new Vector3(bx + 10f, -5.8f, 0f), new Vector2(2.3f, 2.3f), new Color32(0x28, 0x5E, 0x29, 0xFF), 6, ci);
                CreateWorldQuad(scenery.transform, "TreeLight", new Vector3(bx + 9.8f, -5.6f, 0f), new Vector2(1.3f, 1.3f), new Color32(0x3B, 0x82, 0x3A, 0xFF), 7, ci);
            }
        }

        private static void BuildCurbsideBayVisual(Transform parent, string name, Vector2 center, Vector2 size, Color curbCol, Color bayCol, Color accentCol, string label, Sprite sq, bool isTopBay = false)
        {
            GameObject go = FindOrCreateChild(parent, name);
            CreateWorldQuad(go.transform, "CurbOuter", center, size + new Vector2(0.8f, 0.6f), curbCol, -10, sq);
            CreateWorldQuad(go.transform, "BayAsphalt", center, size, bayCol, -4, sq);
            float backLineY = isTopBay ? (size.y * 0.5f - 0.1f) : (-size.y * 0.5f + 0.1f);
            float labelY = isTopBay ? (center.y + 1.9f) : (center.y - 2.0f);
            CreateWorldQuad(go.transform, isTopBay ? "AccentLineTop" : "AccentLineBottom", center + new Vector2(0f, backLineY), new Vector2(size.x, 0.18f), accentCol, -1, sq);
            CreateWorldQuad(go.transform, "AccentLineLeft", center + new Vector2(-size.x * 0.5f + 0.1f, 0f), new Vector2(0.18f, size.y), accentCol, -1, sq);
            CreateWorldQuad(go.transform, "AccentLineRight", center + new Vector2(size.x * 0.5f - 0.1f, 0f), new Vector2(0.18f, size.y), accentCol, -1, sq);
            CreateWorldText(go.transform, new Vector3(center.x, labelY, 0f), label, 2.4f, Color.white);
        }

        // ==================== MOTORCYCLE & HELMET VISUALS ====================
        private static BikeController BuildMotorcycle(
            Transform env,
            Sprite sq,
            Sprite ci,
            out GameObject riderHelmet,
            out GameObject riderBare,
            out GameObject pillionBody,
            out GameObject pillionHelmet,
            out GameObject pillionBare)
        {
            GameObject bikeGo = FindOrCreateChild(env, "PlayerMotorcycle");
            bikeGo.tag = "Player";
            bikeGo.transform.position = new Vector3(-23.5f, 4.6f, 0f);
            bikeGo.transform.rotation = Quaternion.Euler(0f, 0f, -90f); // Facing East (+X via transform.up)

            CapsuleCollider2D col = GetOrAdd<CapsuleCollider2D>(bikeGo);
            col.size = new Vector2(0.58f, 1.62f);
            col.direction = CapsuleDirection2D.Vertical;
            col.isTrigger = false;

            BikeController ctrl = GetOrAdd<BikeController>(bikeGo);
            BikeVisualBuilder.BuildMotorcycleVisuals(
                bikeGo,
                ctrl,
                includePillion: true,
                out riderHelmet,
                out riderBare,
                out pillionBody,
                out pillionHelmet,
                out pillionBare);
            return ctrl;
        }

        // ==================== ZONES, SIGNAGE & CHECKPOINT ====================
        private static void BuildZones(
            Transform env,
            BikeHelmetController helmetCtrl,
            LevelUIController levelUI,
            Sprite sq,
            Sprite ci,
            out PillionPickupZone exitZone,
            out PillionPickupZone pickupZone,
            out SpeedCheckpointZone checkpointZone,
            out DestinationBayZone destZone)
        {
            GameObject zonesRoot = FindOrCreateChild(env, "Zones");

            // 1. Starting Bay Exit Trigger (detects pulling right onto Eastbound left lane Y=+1.85 without Right Indicator)
            GameObject exitGo = FindOrCreateChild(zonesRoot.transform, "StartingBayExitZone");
            exitGo.transform.position = new Vector3(-20f, 2.5f, 0f);
            BoxCollider2D exitCol = GetOrAdd<BoxCollider2D>(exitGo);
            exitCol.size = new Vector2(12f, 2.2f);
            exitCol.isTrigger = true;
            exitZone = GetOrAdd<PillionPickupZone>(exitGo);
            exitZone.Configure(PillionPickupZone.ZoneRole.StartingBayExit, helmetCtrl, levelUI);

            // 2. Pillion Pickup Bay & Waiting NPC Passenger (North Left-hand bay Y=+4.6)
            GameObject npcGo = FindOrCreateChild(env, "WaitingPillionNPC");
            npcGo.transform.position = new Vector3(22f, 5.2f, 0f);
            npcGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            SpriteRenderer npcSr = GetOrAdd<SpriteRenderer>(npcGo);
            npcSr.sprite = LoadSpriteOrCircle(PillionNpcPath);
            npcSr.sortingOrder = 10;

            GameObject pickupGo = FindOrCreateChild(zonesRoot.transform, "PillionPickupZone");
            pickupGo.transform.position = new Vector3(22f, 4.4f, 0f);
            BoxCollider2D pickupCol = GetOrAdd<BoxCollider2D>(pickupGo);
            pickupCol.size = new Vector2(10.5f, 2.8f);
            pickupCol.isTrigger = true;
            pickupZone = GetOrAdd<PillionPickupZone>(pickupGo);
            pickupZone.Configure(PillionPickupZone.ZoneRole.PillionPickupBay, helmetCtrl, levelUI, npcGo);

            // 3. 40 km/h Speed Limit Sign + Traffic Police Checkpoint
            BuildSpeedSignAndCheckpoint(
                env,
                zonesRoot.transform,
                levelUI,
                sq,
                ci,
                out checkpointZone);

            // 4. Destination Parking Bay (North Left-hand bay Y=+4.4)
            GameObject destGo = FindOrCreateChild(zonesRoot.transform, "DestinationBayZone");
            destGo.transform.position = new Vector3(129.0f, 4.4f, 0f);
            BoxCollider2D destCol = GetOrAdd<BoxCollider2D>(destGo);
            destCol.size = new Vector2(11.0f, 2.8f);
            destCol.isTrigger = true;
            destZone = GetOrAdd<DestinationBayZone>(destGo);
            destZone.Configure(levelUI);
        }

        private static void BuildSpeedSignAndCheckpoint(
            Transform env,
            Transform zonesRoot,
            LevelUIController levelUI,
            Sprite sq,
            Sprite ci,
            out SpeedCheckpointZone checkpointZone)
        {
            // Roadside 40 km/h Speed Limit Sign at X = 60 (North Left verge for Indian LHT)
            GameObject signRoot = FindOrCreateChild(env, "SpeedLimit40Sign");
            signRoot.transform.position = new Vector3(60f, 5.2f, 0f);
            CreateWorldQuad(signRoot.transform, "Post", new Vector3(0f, -0.55f, 0f), new Vector2(0.14f, 1.1f), Color.gray, 4, sq);
            Sprite signSpr = Resources.Load<Sprite>("Signs/SPEED LIMIT");
            if (signSpr != null)
            {
                SpriteRenderer sr = signRoot.AddComponent<SpriteRenderer>();
                sr.sprite = signSpr;
                sr.sortingOrder = 6;
                signRoot.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            }
            else
            {
                CreateWorldQuad(signRoot.transform, "RedRing", Vector3.zero, new Vector2(1.4f, 1.4f), ThemeColors.StopRed, 5, ci);
                CreateWorldQuad(signRoot.transform, "WhiteInner", Vector3.zero, new Vector2(1.05f, 1.05f), Color.white, 6, ci);
            }
            CreateWorldText(signRoot.transform, new Vector3(0f, 1.2f, 0f), "MAX 40 KM/H", 2.3f, ThemeColors.SunYellow);

            // Traffic Police Checkpoint Zone (X = 74 to 98, North Left edge)
            GameObject cpVisuals = FindOrCreateChild(env, "PoliceCheckpointProps");
            for (float cx = 74f; cx <= 98f; cx += 6f)
            {
                CreateWorldQuad(cpVisuals.transform, "Cone", new Vector3(cx, 3.55f, 0f), new Vector2(0.42f, 0.42f), new Color32(0xFF, 0x6F, 0x00, 0xFF), 8, ci);
            }
            CreateWorldQuad(cpVisuals.transform, "PoliceBooth", new Vector3(86f, 5.8f, 0f), new Vector2(3.6f, 1.4f), new Color32(0x1E, 0x3A, 0x8A, 0xFF), 6, sq);
            CreateWorldText(cpVisuals.transform, new Vector3(86f, 5.8f, 0f), "TRAFFIC POLICE\n40 KM/H CHECKPOINT", 1.9f, Color.white);

            GameObject officerGo = FindOrCreateChild(cpVisuals.transform, "TrafficOfficer");
            officerGo.transform.position = new Vector3(86f, 4.35f, 0f);
            officerGo.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            officerGo.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            SpriteRenderer offSr = GetOrAdd<SpriteRenderer>(officerGo);
            offSr.sprite = LoadSpriteOrCircle(GuardNpcPath);
            offSr.sortingOrder = 10;

            GameObject cpZoneGo = FindOrCreateChild(zonesRoot, "SpeedCheckpointZone");
            cpZoneGo.transform.position = new Vector3(86f, 1.4f, 0f);
            BoxCollider2D cpCol = GetOrAdd<BoxCollider2D>(cpZoneGo);
            cpCol.size = new Vector2(24f, 6.2f);
            cpCol.isTrigger = true;
            checkpointZone = GetOrAdd<SpeedCheckpointZone>(cpZoneGo);
            checkpointZone.Configure(levelUI, officerGo.transform, 40f, 2f);
        }

        private static void BuildAmbientTraffic(Transform env, Sprite sq)
        {
            GameObject traffic = FindOrCreateChild(env, "AmbientTraffic");
            Sprite red = LoadSpriteOrSquare(CarRedPath);
            Sprite taxi = LoadSpriteOrSquare(TaxiPath);
            Sprite bus = LoadSpriteOrSquare(BusPath);

            // Indian LHT: Westbound oncoming traffic (Y = -1.85) & Eastbound lead car (Y = +1.85)
            SpawnAmbientCar(traffic.transform, "Oncoming_1", new Vector3(38f, -1.85f, 0f), 4.6f, -1f, 148f, -34f, red, sq);
            SpawnAmbientCar(traffic.transform, "Oncoming_2", new Vector3(92f, -1.85f, 0f), 4.6f, -1f, 148f, -34f, bus, sq);
            SpawnAmbientCar(traffic.transform, "Oncoming_3", new Vector3(134f, -1.85f, 0f), 4.6f, -1f, 148f, -34f, taxi, sq);
            SpawnAmbientCar(traffic.transform, "Eastbound_Lead", new Vector3(52f, 1.85f, 0f), 3.2f, 1f, -32f, 148f, taxi, sq);
        }

        private static void SpawnAmbientCar(Transform parent, string name, Vector3 pos, float speed, float dirX, float startX, float endX, Sprite carSpr, Sprite fallbackSq)
        {
            GameObject go = FindOrCreateChild(parent, name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, dirX > 0f ? -90f : 90f);
            go.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

            SpriteRenderer sr = GetOrAdd<SpriteRenderer>(go);
            sr.sprite = carSpr != null ? carSpr : fallbackSq;
            sr.sortingOrder = 9;

            CapsuleCollider2D col = GetOrAdd<CapsuleCollider2D>(go);
            col.size = new Vector2(1.4f, 2.95f);
            col.direction = CapsuleDirection2D.Vertical;

            Level11TrafficVehicle mover = GetOrAdd<Level11TrafficVehicle>(go);
            mover.Configure(speed, dirX, pos.y, startX, endX);
        }

        // ==================== UI & STICKER HUD ====================
        private static LevelUIController BuildStandardLevelUI(Transform canvasTr, ScoreManager scoreMgr, SceneLoader sceneLoader)
        {
            GameObject hudObj = FindOrCreateChild(canvasTr, "HUD");
            RectTransform hudRt = GetOrAdd<RectTransform>(hudObj);
            StickerHUDHelper.SetFullScreen(hudRt);
            LevelUIController ui = GetOrAdd<LevelUIController>(hudObj);

            SetPrivateField(ui, "scoreManager", scoreMgr);
            SetPrivateField(ui, "sceneLoader", sceneLoader);
            return ui;
        }

        private static void CreateSolidBoundary(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject go = FindOrCreateChild(parent, name);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D col = GetOrAdd<BoxCollider2D>(go);
            col.size = size;
            col.isTrigger = false;
        }

        private static FeedbackController BuildFeedbackBanner(Transform canvasTr, GameObject systemsHost)
        {
            GameObject fbObj = FindOrCreateChild(canvasTr, "FeedbackBanner");
            RectTransform rt = GetOrAdd<RectTransform>(fbObj);
            StickerHUDHelper.SetRect(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(460f, 44f));
            rt.pivot = new Vector2(0.5f, 1f);

            Image img = GetOrAdd<Image>(fbObj);
            img.sprite = StickerAssetFactory.GetPill();
            img.type = Image.Type.Sliced;
            img.color = ThemeColors.LightSkyMist;
            img.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(fbObj, ThemeColors.SkyBlue);

            CanvasGroup cg = GetOrAdd<CanvasGroup>(fbObj);
            cg.blocksRaycasts = false;
            cg.interactable = false;

            TMP_Text txt = CreateUIText(fbObj.transform, "Message", "", 15f, TextAlignmentOptions.Center, ThemeColors.LightTextInk, FontStyles.Bold);
            StickerHUDHelper.SetFullScreen(txt.rectTransform);
            txt.rectTransform.offsetMin = new Vector2(16f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-16f, -4f);

            FeedbackController fc = GetOrAdd<FeedbackController>(systemsHost);
            SetPrivateField(fc, "bannerPanel", fbObj);
            SetPrivateField(fc, "canvasGroup", cg);
            SetPrivateField(fc, "messageText", txt);
            fbObj.SetActive(false);
            return fc;
        }

        private static void BuildCustomLevel11Widgets(
            Transform canvasTr,
            out TMP_Text speedTxt,
            out TMP_Text helmetTxt,
            out Image helmetBg,
            out Image leftChipBg,
            out Image rightChipBg,
            out GameObject policeWarnGo,
            out TMP_Text policeWarnTxt,
            out Level11EndQuizModal endQuizModal)
        {
            Sprite cardSpr = StickerAssetFactory.GetCard();
            Sprite shadowSpr = StickerAssetFactory.GetCardShadow();
            Sprite pillSpr = StickerAssetFactory.GetPill();
            Sprite circleSpr = StickerAssetFactory.GetCircle();

            // 1. Traffic Officer Stop Warning Banner (Top-Center below Feedback)
            policeWarnGo = CreatePanel(canvasTr, "PoliceOfficerWarning", new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(460f, 42f), ThemeColors.LightCoral, pillSpr);
            StickerAssetFactory.ApplyPillOutline(policeWarnGo, ThemeColors.Crimson);
            policeWarnTxt = CreateUIText(policeWarnGo.transform, "Label", "OFFICER STOP WARNING: SLOW DOWN <= 40 KM/H!", 13.5f, TextAlignmentOptions.Center, ThemeColors.LightTextDanger, FontStyles.Bold);
            StickerHUDHelper.SetFullScreen(policeWarnTxt.rectTransform);
            policeWarnGo.SetActive(false);

            // 2. Compact Bottom-Left Digital Speedometer (150x76 px) & Circular 40 km/h Sign beside it
            CreatePanel(canvasTr, "BikeSpeedoShadow", new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(150f, 76f), ThemeColors.LightCardShadow, shadowSpr).GetComponent<Image>().raycastTarget = false;
            GameObject spCard = CreatePanel(canvasTr, "BikeSpeedoCard", new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(150f, 76f), ThemeColors.LightCardCream, cardSpr);
            StickerAssetFactory.ApplyCardOutline(spCard, ThemeColors.SkyBlue);

            speedTxt = CreateUIText(spCard.transform, "SpeedVal", "0", 30f, TextAlignmentOptions.MidlineLeft, ThemeColors.LightTextInk, FontStyles.Bold);
            StickerHUDHelper.SetRect(speedTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(76f, 34f));
            speedTxt.rectTransform.pivot = new Vector2(0f, 1f);

            TMP_Text kmhUnit = CreateUIText(spCard.transform, "Unit", "KM/H", 10.5f, TextAlignmentOptions.MidlineLeft, ThemeColors.LightTextMuted, FontStyles.Bold);
            StickerHUDHelper.SetRect(kmhUnit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -20f), new Vector2(48f, 18f));
            kmhUnit.rectTransform.pivot = new Vector2(0f, 1f);

            GameObject barBg = CreatePanel(spCard.transform, "SpeedBar", new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(126f, 9f), ThemeColors.LightSkyMist, StickerAssetFactory.GetProgressTrack());
            StickerAssetFactory.ApplyPillOutline(barBg, ThemeColors.SkyBlue);
            GameObject barFill = CreatePanel(barBg.transform, "Fill", new Vector2(0f, 0f), Vector2.zero, Vector2.zero, ThemeColors.Emerald, StickerAssetFactory.GetProgressFill());
            StickerHUDHelper.SetRect(barFill.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);

            GameObject limCircle = CreatePanel(spCard.transform, "Limit40Badge", new Vector2(1f, 0.5f), new Vector2(10f, 0f), new Vector2(46f, 46f), Color.white, StickerAssetFactory.GetSpeedLimitSign());
            limCircle.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            TMP_Text limNum = CreateUIText(limCircle.transform, "Num", "40", 19f, TextAlignmentOptions.Center, ThemeColors.Ink, FontStyles.Bold);
            StickerHUDHelper.SetFullScreen(limNum.rectTransform);

            // 3. Clickable Helmet [H] HUD Button & Left/Right Signal Chips docked cleanly Bottom-Right
            GameObject helmetBtn = CreatePanel(canvasTr, "HudHelmetButton", new Vector2(1f, 0f), new Vector2(-16f, 56f), new Vector2(210f, 34f), ThemeColors.LightCoral, pillSpr);
            StickerAssetFactory.ApplyPillOutline(helmetBtn, ThemeColors.Crimson);
            helmetBg = helmetBtn.GetComponent<Image>();
            helmetBg.raycastTarget = true;
            Button hb = GetOrAdd<Button>(helmetBtn);
            Navigation hnav = hb.navigation; hnav.mode = Navigation.Mode.None; hb.navigation = hnav;
            helmetTxt = CreateUIText(helmetBtn.transform, "Label", "[H] EQUIP RIDER HELMET", 11.5f, TextAlignmentOptions.Center, ThemeColors.LightTextDanger, FontStyles.Bold);
            StickerHUDHelper.SetFullScreen(helmetTxt.rectTransform);

            GameObject leftChip = CreatePanel(canvasTr, "HudLeftIndicatorChip", new Vector2(1f, 0f), new Vector2(-124f, 16f), new Vector2(102f, 34f), ThemeColors.LightCardCream, pillSpr);
            StickerAssetFactory.ApplyPillOutline(leftChip, ThemeColors.SkyBlue);
            leftChipBg = leftChip.GetComponent<Image>();
            leftChipBg.raycastTarget = true;
            Button lb = GetOrAdd<Button>(leftChip);
            Navigation lnav = lb.navigation; lnav.mode = Navigation.Mode.None; lb.navigation = lnav;
            TMP_Text lTxt = CreateUIText(leftChip.transform, "Label", "< LEFT [Q]", 11f, TextAlignmentOptions.Center, ThemeColors.LightTextInk, FontStyles.Bold);
            StickerHUDHelper.SetFullScreen(lTxt.rectTransform);

            GameObject rightChip = CreatePanel(canvasTr, "HudRightIndicatorChip", new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(102f, 34f), ThemeColors.LightCardCream, pillSpr);
            StickerAssetFactory.ApplyPillOutline(rightChip, ThemeColors.SkyBlue);
            rightChipBg = rightChip.GetComponent<Image>();
            rightChipBg.raycastTarget = true;
            Button rb = GetOrAdd<Button>(rightChip);
            Navigation rnav = rb.navigation; rnav.mode = Navigation.Mode.None; rb.navigation = rnav;
            TMP_Text rTxt = CreateUIText(rightChip.transform, "Label", "RIGHT [E] >", 11f, TextAlignmentOptions.Center, ThemeColors.LightTextInk, FontStyles.Bold);
            StickerHUDHelper.SetFullScreen(rTxt.rectTransform);

            helmetBtn.SetActive(false);
            leftChip.SetActive(false);
            rightChip.SetActive(false);

            endQuizModal = null;
        }

        // ==================== HELPERS ====================
        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color col, Sprite spr)
        {
            GameObject go = FindOrCreateChild(parent, name);
            RectTransform rt = GetOrAdd<RectTransform>(go);
            StickerHUDHelper.SetRect(rt, anchor, anchor, pos, size);
            rt.pivot = anchor;
            Image img = GetOrAdd<Image>(go);
            img.sprite = spr;
            img.type = spr != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = col;
            img.raycastTarget = false;
            return go;
        }

        private static TMP_Text CreateUIText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color col, FontStyles style)
        {
            GameObject go = FindOrCreateChild(parent, name);
            GetOrAdd<RectTransform>(go);
            TMP_Text tmp = GetOrAdd<TextMeshProUGUI>(go);
            TMP_FontAsset font = StickerHUDHelper.GetFont();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = col;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateWorldQuad(Transform parent, string name, Vector3 pos, Vector2 size, Color col, int sortOrder, Sprite spr)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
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
            tmp.sortingOrder = 7;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(10f, 3f);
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
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            if (field != null) field.SetValue(target, value);
        }
    }
}
