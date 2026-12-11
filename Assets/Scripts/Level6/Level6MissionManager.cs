using System;
using System.Collections;
using UnityEngine;
using TrafficTown2D.Core;

namespace TrafficTown2D.Level6
{
    public class Level6MissionManager : MonoBehaviour
    {
        public static Level6MissionManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private Level6PlayerCar playerCar;
        [SerializeField] private Level6Destination destinationGoal;
        [SerializeField] private WeatherController weatherController;
        [SerializeField] private EnvironmentalHazardController hazardController;
        [SerializeField] private Level6UIController uiController;

        // Mission State
        private Level6MissionConfig[] missions;
        private int currentMissionIndex = 1; // 1 to 5
        private Level6MissionConfig currentConfig;
        private float timeRemaining = 0f;
        private float missionElapsedTime = 0f;
        private bool isMissionRunning = false;
        private bool isLevelCompleted = false;
        private bool mission4UTurnDone = false;
        private bool hazardBonusAwardedThisMission = false;
        private UTurnDetectionZone uTurnZone;
        private RoundaboutDetectionZone roundaboutZone;

        public int CurrentMissionIndex => currentMissionIndex;
        public Level6MissionConfig CurrentConfig => currentConfig;
        public float TimeRemaining => Mathf.Max(0f, timeRemaining);
        public bool IsLevelCompleted => isLevelCompleted;
        public Level6PlayerCar PlayerCar => playerCar;
        public bool NeedsHazardLights => currentConfig != null && (currentConfig.weather == WeatherType.Fog || currentConfig.weather == WeatherType.Storm);

        // Events
        public event Action<Level6MissionConfig> MissionStarted;
        public event Action<Level6MissionConfig, int> MissionCompleted;
        public event Action<string> MissionFailed;
        public event Action LevelCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (playerCar == null)
            {
                playerCar = FindFirstObjectByType<Level6PlayerCar>();
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }
            Time.timeScale = 1f;

            missions = Level6MissionDatabase.GetMissions();

            if (destinationGoal != null)
            {
                destinationGoal.PlayerArrived += OnDestinationReached;
            }
            uTurnZone = FindAnyObjectByType<UTurnDetectionZone>();
            if (uTurnZone != null)
            {
                uTurnZone.UTurnCompleted += OnUTurnCompleted;
            }
            roundaboutZone = FindAnyObjectByType<RoundaboutDetectionZone>();

            if (playerCar != null)
            {
                playerCar.HazardLightsChanged += OnPlayerHazardLightsChanged;
            }

            StartCoroutine(InitializeFirstMission());
        }

        private void OnDestroy()
        {
            if (destinationGoal != null)
            {
                destinationGoal.PlayerArrived -= OnDestinationReached;
            }
            if (uTurnZone != null)
            {
                uTurnZone.UTurnCompleted -= OnUTurnCompleted;
            }
            if (playerCar != null)
            {
                playerCar.HazardLightsChanged -= OnPlayerHazardLightsChanged;
            }
        }

        private IEnumerator InitializeFirstMission()
        {
            yield return null; // Wait 1 frame for all Singletons to initialize
            StartMission(1);
        }

        private void Update()
        {
            if (!isMissionRunning || isLevelCompleted) return;

            missionElapsedTime += Time.deltaTime;
            timeRemaining -= Time.deltaTime;
            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                FailMission("Time expired! Extreme conditions delayed the journey too long.");
                return;
            }

            // Enforce Hazard Lights in Dense Fog / Severe Storm after a brief 5s grace window
            if (NeedsHazardLights && playerCar != null && !playerCar.HazardLightsActive)
            {
                if (missionElapsedTime > 5.0f && playerCar.CurrentSpeedKmh > 10f)
                {
                    Level6SafetyManager.Instance?.RegisterNoHazardLightsInFogTick(Time.deltaTime);
                }
            }
        }

        private void OnPlayerHazardLightsChanged(bool active)
        {
            if (!isMissionRunning || isLevelCompleted) return;
            if (active && NeedsHazardLights && !hazardBonusAwardedThisMission)
            {
                hazardBonusAwardedThisMission = true;
                Level6SafetyManager.Instance?.RegisterHazardLightsActivated();
            }
        }

        public void StartMission(int missionNumber)
        {
            if (missionNumber < 1 || missionNumber > missions.Length) return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }
            Time.timeScale = 1f;

            currentMissionIndex = missionNumber;
            currentConfig = missions[missionNumber - 1];
            timeRemaining = currentConfig.timeLimitSeconds;
            missionElapsedTime = 0f;
            hazardBonusAwardedThisMission = false;
            isMissionRunning = true;

            Level6SafetyManager.Instance?.ResetMissionScores();
            roundaboutZone?.ResetZone();
            uTurnZone?.ResetZone();

            // 1. Position player car inside its proper lane & direction
            if (playerCar != null)
            {
                playerCar.CancelSignals();
                playerCar.Teleport(currentConfig.playerSpawnPosition, currentConfig.playerSpawnHeading);
                playerCar.SetControlEnabled(true);
            }

            // Reset AI traffic safely clear of player spawn
            Level6TrafficVehicle.ResetAllForMission(currentConfig.playerSpawnPosition, 11f);

            // 2. Position Destination
            if (destinationGoal != null)
            {
                destinationGoal.ResetDestination();
                destinationGoal.SetDestination(currentConfig.destinationPosition, currentConfig.destinationLabel);
                destinationGoal.gameObject.SetActive(true);
            }

            UpdateLevel6RoadGuidance(missionNumber, uTurnDone: false);

            // 3. Set Weather
            if (weatherController != null)
            {
                weatherController.SetWeather(currentConfig.weather);
            }
            else if (WeatherController.Instance != null)
            {
                WeatherController.Instance.SetWeather(currentConfig.weather);
            }

            // 4. Configure Hazards
            if (hazardController != null)
            {
                hazardController.ConfigureForMission(currentMissionIndex);
            }
            else if (EnvironmentalHazardController.Instance != null)
            {
                EnvironmentalHazardController.Instance.ConfigureForMission(currentMissionIndex);
            }

            if (currentMissionIndex == 4)
            {
                mission4UTurnDone = false;
                var blockage = GameObject.Find("FallenTree_NorthernBlockage");
                if (blockage != null) blockage.SetActive(true);
                var barricade = GameObject.Find("Barricade_NorthernExpressway");
                if (barricade != null) barricade.SetActive(true);

                // Phase 1 of Mission 4: Direct to U-Turn loop checkpoint
                if (destinationGoal != null)
                {
                    destinationGoal.SetDestination(new Vector2(30f, 34.0f), "U-Turn Loop Checkpoint");
                }
            }
            else if (currentMissionIndex == 5)
            {
                var blockage = GameObject.Find("FallenTree_NorthernBlockage");
                if (blockage != null) blockage.SetActive(false);
                var barricade = GameObject.Find("Barricade_NorthernExpressway");
                if (barricade != null) barricade.SetActive(false);
            }

            MissionStarted?.Invoke(currentConfig);

            if (Level6SafetyManager.Instance != null)
            {
                string prompt = NeedsHazardLights
                    ? $"[LOW VISIBILITY] {currentConfig.title}: Turn ON Hazard Lights [H] for Fog/Storm safety!"
                    : $"[MISSION] {currentConfig.title} initiated. Stay in your lane & drive safely!";
                Level6SafetyManager.Instance.TriggerGeneralFeedback(prompt);
            }
        }

        private void OnUTurnCompleted(string id, bool isClean)
        {
            if (currentMissionIndex == 4 && !mission4UTurnDone)
            {
                mission4UTurnDone = true;
                if (destinationGoal != null)
                {
                    destinationGoal.SetDestination(new Vector2(-33.0f, -9.4f), "Valley Relief Shelter");
                    destinationGoal.gameObject.SetActive(true);
                    UpdateLevel6RoadGuidance(4, uTurnDone: true);
                }
                if (Level6SafetyManager.Instance != null)
                {
                    Level6SafetyManager.Instance.TriggerGeneralFeedback("[OK] U-Turn completed! Reroute westbound to Valley Relief Shelter bay.");
                }
            }
        }

        private void OnDestinationReached()
        {
            if (!isMissionRunning || isLevelCompleted) return;

            // Enforce Mission 4 sequence: must complete U-turn before destination is reachable
            if (currentMissionIndex == 4 && !mission4UTurnDone)
            {
                mission4UTurnDone = true;
                if (destinationGoal != null)
                {
                    destinationGoal.SetDestination(new Vector2(-33.0f, -9.4f), "Valley Relief Shelter");
                    destinationGoal.gameObject.SetActive(true);
                    UpdateLevel6RoadGuidance(4, uTurnDone: true);
                }
                if (Level6SafetyManager.Instance != null)
                {
                    Level6SafetyManager.Instance.TriggerGeneralFeedback("[OK] U-Turn reached! Reroute westbound to Valley Relief Shelter bay.");
                }
                return;
            }

            isMissionRunning = false;
            int reward = currentConfig.reward;

            // Award reward
            if (Level6SafetyManager.Instance != null)
            {
                Level6SafetyManager.Instance.RegisterSafeAction(reward, $"{currentConfig.title} Completed!");
            }

            MissionCompleted?.Invoke(currentConfig, reward);

            if (currentMissionIndex < missions.Length)
            {
                StartCoroutine(NextMissionTransitionRoutine());
            }
            else
            {
                CompleteFullLevel();
            }
        }

        private IEnumerator NextMissionTransitionRoutine()
        {
            if (Level6SafetyManager.Instance != null)
            {
                Level6SafetyManager.Instance.TriggerGeneralFeedback($"[SUCCESS] {currentConfig.title} SUCCESSFUL! Moving to next mission...");
            }

            yield return new WaitForSeconds(3.0f);
            StartMission(currentMissionIndex + 1);
        }

        private void CompleteFullLevel()
        {
            isLevelCompleted = true;
            isMissionRunning = false;

            if (destinationGoal != null)
            {
                destinationGoal.gameObject.SetActive(false);
            }
            TrafficTown2D.Core.RoadDirectionGuide.GetOrCreate("Level6_RoadDirectionGuide").HideAll();

            if (Level6SafetyManager.Instance != null)
            {
                Level6SafetyManager.Instance.EnsureUnifiedCompletionCeiling(5, 5);
            }
            int score = (Level6SafetyManager.Instance != null) ? Level6SafetyManager.Instance.TotalScore : TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
            int stars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(5, 5);

            if (stars >= 1)
            {
                if (stars > PlayerPrefs.GetInt("Level_6_Stars", 0)) PlayerPrefs.SetInt("Level_6_Stars", stars);
                if (score > PlayerPrefs.GetInt("Level_6_Score", 0)) PlayerPrefs.SetInt("Level_6_Score", score);
                PlayerPrefs.SetInt("Level_6_Completed", 1);
                PlayerPrefs.SetInt("Level6_Completed", 1);
                PlayerPrefs.SetInt("Level7_Unlocked", 1);
                PlayerPrefs.SetInt("LastCompletedLevel", 6);
                PlayerPrefs.Save();
            }

            if (TrafficTown2D.Core.GameManager.Instance != null)
            {
                TrafficTown2D.Core.GameManager.Instance.SetState(TrafficTown2D.Core.GameState.LevelComplete);
            }

            LevelCompleted?.Invoke();

            if (Level6SafetyManager.Instance != null)
            {
                Level6SafetyManager.Instance.TriggerGeneralFeedback("[COMPLETED] ALL EXTREME ROAD MISSIONS COMPLETED! You mastered extreme conditions!");
            }
        }

        public void FailMission(string reason)
        {
            if (!isMissionRunning || isLevelCompleted) return;

            isMissionRunning = false;
            if (playerCar != null)
            {
                playerCar.StopCar();
                playerCar.SetControlEnabled(false);
            }
            MissionFailed?.Invoke(reason);

            if (Level6SafetyManager.Instance != null)
            {
                Level6SafetyManager.Instance.TriggerGeneralFeedback($"[FAILED] MISSION FAILED: {reason}");
            }
        }

        public void RestartCurrentMission()
        {
            Time.timeScale = 1f;
            StartMission(currentMissionIndex);
        }

        private static void UpdateLevel6RoadGuidance(int missionNumber, bool uTurnDone)
        {
            var guide = TrafficTown2D.Core.RoadDirectionGuide.GetOrCreate("Level6_RoadDirectionGuide");
            var pts = new System.Collections.Generic.List<Vector2>();

            switch (missionNumber)
            {
                case 1:
                    // SW Avenue -> Corner_SW_Curved -> South Connector -> Valley S-Curve -> East Depot
                    pts.Add(new Vector2(-45f, -35f));
                    AppendArc(pts, new Vector2(-37.8f, -22.2f), 7.2f, 180f, 90f, 8);
                    pts.Add(new Vector2(-15f, -15f));
                    AppendValleyCurve(pts, new Vector2(-11.4f, -15f), new Vector2(20f, -15f), 16);
                    pts.Add(new Vector2(30.8f, -15f));
                    break;

                case 2:
                    // East Depot -> Detour Cubic Bezier -> Detour East -> Corner_NE_Curved -> North Arm -> Roundabout -> West Logistics
                    pts.Add(new Vector2(25f, -15f));
                    AppendCubicBezier(pts, new Vector2(25f, -2f), new Vector2(25f, 4f), new Vector2(35f, 4f), new Vector2(35f, 10f), 8);
                    pts.Add(new Vector2(35f, 17.8f));
                    AppendArc(pts, new Vector2(27.8f, 17.8f), 7.2f, 0f, 90f, 8);
                    pts.Add(new Vector2(0f, 25f));
                    // Roundabout center (-15, 25), radius 8.5, clockwise (Indian LHT): East (0) -> South (-90) -> West (-180)
                    AppendArc(pts, new Vector2(-15f, 25f), 8.5f, 0f, -180f, 12);
                    pts.Add(new Vector2(-41f, 25f));
                    pts.Add(new Vector2(-41f, 30.6f));
                    break;

                case 3:
                    // West Logistics -> Roundabout clockwise (-180 -> -270 = North) -> Corner_NW_Curved -> Weather Station
                    pts.Add(new Vector2(-41f, 25f));
                    pts.Add(new Vector2(-23.5f, 25f));
                    AppendArc(pts, new Vector2(-15f, 25f), 8.5f, -180f, -270f, 8);
                    pts.Add(new Vector2(-15f, 37.8f));
                    AppendArc(pts, new Vector2(-7.8f, 37.8f), 7.2f, 180f, 90f, 8);
                    pts.Add(new Vector2(0f, 45f));
                    pts.Add(new Vector2(0f, 50.6f));
                    break;

                case 4:
                    if (uTurnDone)
                    {
                        // Return from U-Turn Loop -> Corner_NW_Curved -> Roundabout -> T-Junction North Leg -> South Connector -> West Bay
                        pts.Add(new Vector2(30f, 45f));
                        pts.Add(new Vector2(-7.8f, 45f));
                        AppendArc(pts, new Vector2(-7.8f, 37.8f), 7.2f, 90f, 180f, 8);
                        pts.Add(new Vector2(-15f, 33.5f));
                        AppendArc(pts, new Vector2(-15f, 25f), 8.5f, 90f, -90f, 12);
                        pts.Add(new Vector2(-15f, -15f));
                        pts.Add(new Vector2(-33f, -15f));
                        pts.Add(new Vector2(-33f, -9.4f));
                    }
                    else
                    {
                        pts.Add(new Vector2(0f, 45f));
                        pts.Add(new Vector2(30f, 45f));
                        pts.Add(new Vector2(30f, 34f));
                    }
                    break;

                default:
                    // Mission 5: West Bay -> Valley S-Curve -> Detour Cubic Bezier -> Corner_NE_Curved -> East Finish Bay
                    pts.Add(new Vector2(-33f, -15f));
                    pts.Add(new Vector2(-15f, -15f));
                    AppendValleyCurve(pts, new Vector2(-11.4f, -15f), new Vector2(20f, -15f), 16);
                    pts.Add(new Vector2(25f, -15f));
                    AppendCubicBezier(pts, new Vector2(25f, -2f), new Vector2(25f, 4f), new Vector2(35f, 4f), new Vector2(35f, 10f), 8);
                    pts.Add(new Vector2(35f, 17.8f));
                    AppendArc(pts, new Vector2(27.8f, 17.8f), 7.2f, 0f, 90f, 8);
                    pts.Add(new Vector2(27.8f, 25f));
                    pts.Add(new Vector2(46f, 25f));
                    pts.Add(new Vector2(46f, 39.4f));
                    break;
            }

            guide.SetActiveRoute(pts.ToArray(), spacing: 6.5f, sortingOrder: 3);
        }

        private static void AppendArc(System.Collections.Generic.List<Vector2> pts, Vector2 center, float radius, float startDeg, float endDeg, int steps)
        {
            for (int i = 0; i <= steps; i++)
            {
                float rad = Mathf.Lerp(startDeg, endDeg, i / (float)steps) * Mathf.Deg2Rad;
                pts.Add(center + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius);
            }
        }

        private static void AppendValleyCurve(System.Collections.Generic.List<Vector2> pts, Vector2 start, Vector2 end, int steps)
        {
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float x = Mathf.Lerp(start.x, end.x, t);
                float y = start.y - 4f * (1f - Mathf.Cos(2f * Mathf.PI * t));
                pts.Add(new Vector2(x, y));
            }
        }

        private static void AppendCubicBezier(System.Collections.Generic.List<Vector2> pts, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int steps)
        {
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                Vector2 p = (u * u * u) * p0 + (3f * u * u * t) * p1 + (3f * u * t * t) * p2 + (t * t * t) * p3;
                pts.Add(p);
            }
        }

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            isLevelCompleted = false;
            Level6SafetyManager.Instance?.ResetAllScores();
            StartMission(1);
        }
    }
}
