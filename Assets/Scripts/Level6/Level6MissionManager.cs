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

            int score = (Level6SafetyManager.Instance != null) ? Level6SafetyManager.Instance.TotalScore : 500;
            int stars = (Level6SafetyManager.Instance != null) ? Level6SafetyManager.Instance.CalculateStars() : 3;

            if (stars > PlayerPrefs.GetInt("Level_6_Stars", 0)) PlayerPrefs.SetInt("Level_6_Stars", stars);
            if (score > PlayerPrefs.GetInt("Level_6_Score", 0)) PlayerPrefs.SetInt("Level_6_Score", score);
            PlayerPrefs.SetInt("Level_6_Completed", 1);
            PlayerPrefs.SetInt("Level6_Completed", 1);
            PlayerPrefs.SetInt("Level7_Unlocked", 1);
            PlayerPrefs.SetInt("LastCompletedLevel", 6);
            PlayerPrefs.Save();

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

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            isLevelCompleted = false;
            Level6SafetyManager.Instance?.ResetAllScores();
            StartMission(1);
        }
    }
}
