using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace TrafficTown2D.Level7
{
    public class Level7MissionManager : MonoBehaviour
    {
        public static Level7MissionManager Instance { get; private set; }
        [Header("Scene References")]
        [SerializeField] private Level7PlayerCar playerCar;
        [SerializeField] private Level7DistractionManager distractionManager;
        [SerializeField] private Level7UIController uiController;
        [SerializeField] private Level7Ambulance ambulance;
        [SerializeField] private Level7Pedestrian pedestrian;
        [SerializeField] private Transform destinationMarker;
        private List<MissionDefinition> missions;
        private int currentMissionIndex = 0;
        private int[] missionStatus = new int[5];
        private bool isTransitioning = false;
        private int safeStopsAtMissionStart = 0;
        private int unsafeAtMissionStart = 0;
        public bool HasCompletedSafeStopInCurrentMission { get; set; } = false;

        public void OnSafeStopCompleted()
        {
            HasCompletedSafeStopInCurrentMission = true;
            if (currentMissionIndex == 3)
            {
                uiController?.SetMissionSubGoalStatus(0, 1);
                uiController?.SetMissionGoalStatus(1);
            }
        }
        public MissionDefinition CurrentMission => (missions != null && currentMissionIndex < missions.Count) ? missions[currentMissionIndex] : null;
        public int CurrentMissionNumber => currentMissionIndex + 1;
        public int TotalMissions => missions != null ? missions.Count : 5;
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }
        private void Start()
        {
            missions = Level7MissionData.GetMissions();
            if (playerCar == null) playerCar = FindAnyObjectByType<Level7PlayerCar>();
            if (distractionManager == null) distractionManager = FindAnyObjectByType<Level7DistractionManager>();
            if (uiController == null) uiController = FindAnyObjectByType<Level7UIController>();
            if (ambulance == null) ambulance = FindAnyObjectByType<Level7Ambulance>();
            if (pedestrian == null) pedestrian = FindAnyObjectByType<Level7Pedestrian>();
            if (playerCar != null)
            {
                playerCar.CarCollided += OnPlayerCarCollided;
            }
            if (Level7FocusManager.Instance != null)
            {
                Level7FocusManager.Instance.FocusCriticalTriggered += OnFocusCritical;
            }
            StartMission(0);
        }
        private void OnDestroy()
        {
            if (playerCar != null)
            {
                playerCar.CarCollided -= OnPlayerCarCollided;
            }
            if (Level7FocusManager.Instance != null)
            {
                Level7FocusManager.Instance.FocusCriticalTriggered -= OnFocusCritical;
            }
        }
        private void OnPlayerCarCollided(Collision2D collision)
        {
            if (isTransitioning) return;
            if (collision.collider.GetComponent<Level7Pedestrian>() != null ||
                collision.collider.GetComponentInParent<Level7Pedestrian>() != null)
            {
                FailCurrentMission("Pedestrian collision! You struck a pedestrian while driving distracted.\n\nAlways maintain full visual attention on roadways and crosswalks.");
            }
            else if (collision.collider.GetComponent<Level7Ambulance>() != null ||
                     collision.collider.GetComponentInParent<Level7Ambulance>() != null)
            {
                // Level7Ambulance halts cleanly on contact, applies a single -10 penalty, and waits for player to pull aside
                return;
            }
            else if (collision.collider.GetComponentInParent<Level7TrafficVehicle>() != null)
            {
                if (Time.unscaledTime >= nextTrafficCollisionTime)
                {
                    nextTrafficCollisionTime = Time.unscaledTime + 2.0f;
                    Level7FocusManager.Instance?.RecordViolation("Vehicle Collision! Keep your eyes on the road and maintain safe distance.", 10, 10f);
                }
            }
        }
        private float nextTrafficCollisionTime;
        private void OnFocusCritical()
        {
            if (isTransitioning) return;
            FailCurrentMission("Critical focus loss! Avoid distractions and maintain continuous attention on driving.");
        }
        public void StartMission(int index)
        {
            if (missions == null || index < 0 || index >= missions.Count) return;
            currentMissionIndex = index;
            MissionDefinition mission = missions[currentMissionIndex];
            Level7SafeStopZone.ResetAllZones();
            if (Level7FocusManager.Instance != null)
            {
                safeStopsAtMissionStart = Level7FocusManager.Instance.SafeStopsCount;
                unsafeAtMissionStart = Level7FocusManager.Instance.UnsafeInteractions;
                HasCompletedSafeStopInCurrentMission = false;
                Level7FocusManager.Instance.ResetMissionMetrics();
            }
            // Reposition player
            if (playerCar != null)
            {
                playerCar.transform.position = mission.playerSpawnPosition;
                playerCar.transform.rotation = Quaternion.Euler(0f, 0f, mission.playerSpawnRotationZ);
                playerCar.StopCar();
                playerCar.SetControlEnabled(true);
            }
            // Update destination marker
            if (destinationMarker != null)
            {
                destinationMarker.position = mission.destinationPosition;
                destinationMarker.gameObject.SetActive(true);
            }
            UpdateLevel7RoadGuidance(index, mission.destinationPosition);
            // Update Minimap
            if (uiController != null && uiController.MiniMap != null)
            {
                uiController.MiniMap.SetDestination(mission.destinationPosition);
            }
            // Configure distractions
            if (distractionManager != null)
            {
                distractionManager.ConfigureMission(mission.allowedDistractionTypes, mission.minSpawnInterval, mission.maxSpawnInterval);
            }
            // Reset pedestrian
            if (pedestrian != null)
            {
                pedestrian.ResetPedestrian();
            }
            // Deactivate ambulance until needed
            if (ambulance != null && !mission.spawnAmbulance)
            {
                ambulance.DeactivateAmbulance();
            }
            // Update UI
            if (uiController != null)
            {
                if (mission.subObjectives != null && mission.subObjectives.Length > 0)
                {
                    int[] subStatuses = new int[mission.subObjectives.Length];
                    for (int s = 0; s < subStatuses.Length; s++) subStatuses[s] = missionStatus[currentMissionIndex];
                    uiController.SetMission(mission.missionNumber, missions.Count, mission.title, mission.subObjectives, subStatuses);
                }
                else
                {
                    uiController.SetMission(mission.missionNumber, missions.Count, mission.title, mission.shortObjective, missionStatus[currentMissionIndex]);
                }
                uiController.ShowFeedback($"MISSION {mission.missionNumber}: {mission.title}", true);
            }
            m2DetourObserved = false;
            isTransitioning = false;
        }
        private bool m2DetourObserved = false;
        private void Update()
        {
            if (isTransitioning || missions == null || currentMissionIndex >= missions.Count) return;
            MissionDefinition mission = missions[currentMissionIndex];
            if (playerCar == null) return;
            // Track Mission 2 sub-tasks
            if (currentMissionIndex == 1)
            {
                if (!m2DetourObserved && playerCar.transform.position.x > -30f && playerCar.transform.position.y > 2.5f && playerCar.transform.position.y < 17.5f)
                {
                    m2DetourObserved = true;
                    uiController?.SetMissionSubGoalStatus(0, 1);
                    uiController?.ShowFeedback("[OK] Following Curved Parkway Detour!", true);
                }
            }
            // Check smart trigger
            if (mission.hasSmartTrigger && distractionManager != null)
            {
                float distToTrigger = Vector2.Distance(playerCar.transform.position, mission.smartTriggerLocation);
                if (distToTrigger <= mission.smartTriggerRadius)
                {
                    distractionManager.TriggerSmartDistraction(mission.smartTriggerId, mission.smartDistractionType);
                    // If Mission 5, activate ambulance when trigger reached
                    if (mission.spawnAmbulance && ambulance != null && !ambulance.IsActive)
                    {
                        ambulance.ActivateAmbulance(mission.ambulanceRoute);
                    }
                }
            }
            // Check destination arrival
            float distToDest = Vector2.Distance(playerCar.transform.position, mission.destinationPosition);
            bool reachedDest = (distToDest <= mission.destinationRadius && (playerCar.IsStopped || playerCar.CurrentSpeedKmh < 12f))
                            || (distToDest <= 3.2f);
            if (reachedDest)
            {
                // Check if special safe stop required
                if (mission.requireSafeStopInteraction)
                {
                    bool safeStopDone = HasCompletedSafeStopInCurrentMission
                        || (Level7FocusManager.Instance != null && Level7FocusManager.Instance.SafeStopsCount > safeStopsAtMissionStart);
                    if (!safeStopDone)
                    {
                        if (uiController != null)
                        {
                            uiController.ShowFeedback("[WARNING] Pull into the green Safe Stop Bay and stop before proceeding to the terminal!", false);
                        }
                        return;
                    }
                }
                // Check Mission 5 ambulance yield requirement
                if (mission.spawnAmbulance && ambulance != null)
                {
                    if (!ambulance.HasYielded)
                    {
                        if (uiController != null)
                        {
                            uiController.ShowFeedback("[WARNING] You must pull over and yield to the approaching emergency vehicle before finishing!", false);
                        }
                        return;
                    }
                }
                if (currentMissionIndex == 1)
                {
                    uiController?.SetMissionSubGoalStatus(1, 1);
                }
                else if (currentMissionIndex == 3)
                {
                    uiController?.SetMissionSubGoalStatus(1, 1);
                }
                OnMissionCompleted();
            }
        }
        public void FailCurrentMission(string reason)
        {
            if (isTransitioning) return;
            isTransitioning = true;
            if (currentMissionIndex >= 0 && currentMissionIndex < 5)
            {
                missionStatus[currentMissionIndex] = 2;
                uiController?.SetMissionGoalStatus(2);
            }
            if (playerCar != null) playerCar.SetControlEnabled(false);
            if (uiController != null)
            {
                uiController.ShowFailModal(reason);
            }
            else
            {
                Level7CompletionModal fallbackModal = FindAnyObjectByType<Level7CompletionModal>(FindObjectsInactive.Include);
                if (fallbackModal != null)
                {
                    fallbackModal.Show(0, 0f, 0f, 0, 1, 0, 0, 5);
                }
            }
            if (TrafficTown2D.Core.GameManager.Instance != null)
            {
                TrafficTown2D.Core.GameManager.Instance.SetState(TrafficTown2D.Core.GameState.GameOver);
            }
        }
        private void OnMissionCompleted()
        {
            isTransitioning = true;
            int currentUnsafe = Level7FocusManager.Instance != null ? Level7FocusManager.Instance.UnsafeInteractions : 0;
            bool missionHadUnsafe = (currentUnsafe > unsafeAtMissionStart);
            if (missionHadUnsafe)
            {
                if (currentMissionIndex >= 0 && currentMissionIndex < 5)
                {
                    missionStatus[currentMissionIndex] = 2;
                    uiController?.SetMissionGoalStatus(2);
                }
                FailCurrentMission($"Mission {CurrentMissionNumber} failed! You engaged with distractions while driving.\n\nPull over safely before interacting with your mobile device.");
                return;
            }
            if (currentMissionIndex >= 0 && currentMissionIndex < 5)
            {
                missionStatus[currentMissionIndex] = 1;
                uiController?.SetMissionGoalStatus(1);
                if (currentMissionIndex < missions.Count && missions[currentMissionIndex].subObjectives != null)
                {
                    for (int s = 0; s < missions[currentMissionIndex].subObjectives.Length; s++)
                    {
                        uiController?.SetMissionSubGoalStatus(s, 1);
                    }
                }
            }
            if (playerCar != null) playerCar.SetControlEnabled(false);
            if (Level7FocusManager.Instance != null)
            {
                Level7FocusManager.Instance.RecordSafeAction($"Mission {CurrentMissionNumber} Completed!", 50);
            }
            StartCoroutine(TransitionRoutine());
        }
        private IEnumerator TransitionRoutine()
        {
            yield return new WaitForSeconds(1.8f);
            int nextIndex = currentMissionIndex + 1;
            if (nextIndex < missions.Count)
            {
                StartMission(nextIndex);
            }
            else
            {
                // Level 7 complete!
                Debug.Log("[Level7MissionManager] ALL MISSIONS EVALUATION! Displaying Level 7 completion modal.");
                if (destinationMarker != null) destinationMarker.gameObject.SetActive(false);
                int score = Level7FocusManager.Instance != null ? Level7FocusManager.Instance.Score : 500;
                float safety = Level7FocusManager.Instance != null ? Level7FocusManager.Instance.SafetyScore : 100f;
                float focus = Level7FocusManager.Instance != null ? Level7FocusManager.Instance.Focus : 100f;
                int ignored = Level7FocusManager.Instance != null ? Level7FocusManager.Instance.DistractionsIgnored : 12;
                int unsafeCount = Level7FocusManager.Instance != null ? Level7FocusManager.Instance.UnsafeInteractions : 0;
                int safeStops = Level7FocusManager.Instance != null ? Level7FocusManager.Instance.SafeStopsCount : 2;
                int completedCount = 0;
                for (int i = 0; i < 5; i++)
                {
                    if (missionStatus[i] == 1) completedCount++;
                }
                if (completedCount >= TotalMissions && Level7FocusManager.Instance != null)
                {
                    int totalViolations = Level7FocusManager.Instance.TotalViolations;
                    int expectedCeiling = Mathf.Clamp(TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore - (totalViolations * 10), 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
                    if (score < expectedCeiling)
                    {
                        Level7FocusManager.Instance.RecordSafeAction("All Level 7 missions completed!", expectedCeiling - score);
                    }
                    score = expectedCeiling;
                }
                score = Mathf.Clamp(score, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
                int stars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedCount, TotalMissions);
                bool canAdvance = stars >= 1;
                if (canAdvance)
                {
                    if (stars > PlayerPrefs.GetInt("Level_7_Stars", 0)) PlayerPrefs.SetInt("Level_7_Stars", stars);
                    if (score > PlayerPrefs.GetInt("Level_7_Score", 0)) PlayerPrefs.SetInt("Level_7_Score", score);
                    PlayerPrefs.SetInt("Level_7_Completed", 1);
                    PlayerPrefs.SetInt("Level7_Completed", 1);
                    PlayerPrefs.SetInt("Level8_Unlocked", 1);
                    PlayerPrefs.SetInt("LastCompletedLevel", 7);
                    PlayerPrefs.Save();
                    if (TrafficTown2D.Core.GameManager.Instance != null)
                    {
                        TrafficTown2D.Core.GameManager.Instance.SetState(TrafficTown2D.Core.GameState.LevelComplete);
                    }
                }
                else
                {
                    if (TrafficTown2D.Core.GameManager.Instance != null)
                    {
                        TrafficTown2D.Core.GameManager.Instance.SetState(TrafficTown2D.Core.GameState.GameOver);
                    }
                }
                if (uiController == null) uiController = FindAnyObjectByType<Level7UIController>();
                if (uiController != null)
                {
                    uiController.ShowCompletionModal(score, safety, focus, ignored, unsafeCount, safeStops, completedCount, TotalMissions);
                }
                else
                {
                    Level7CompletionModal fallbackModal = FindAnyObjectByType<Level7CompletionModal>(FindObjectsInactive.Include);
                    if (fallbackModal != null)
                    {
                        fallbackModal.Show(score, safety, focus, ignored, unsafeCount, safeStops, completedCount, TotalMissions);
                    }
                    else
                    {
                        Debug.LogError("[Level7MissionManager] Completion modal could not be found!");
                    }
                }
            }
        }

        private static void UpdateLevel7RoadGuidance(int missionIndex, Vector3 destPos)
        {
            var guide = TrafficTown2D.Core.RoadDirectionGuide.GetOrCreate("Level7_RoadDirectionGuide");
            Vector2[] route = missionIndex switch
            {
                0 => new[] { new Vector2(-32f, -20f), new Vector2(0f, -20f), new Vector2(destPos.x, destPos.y) },
                1 => new[] { new Vector2(-10f, -20f), new Vector2(35f, -20f), new Vector2(35f, 20f), new Vector2(destPos.x, destPos.y) },
                2 => new[] { new Vector2(20f, 20f), new Vector2(0f, 20f), new Vector2(destPos.x, destPos.y) },
                3 => new[] { new Vector2(0f, 0f), new Vector2(-26f, 0f), new Vector2(-24f, 10f), new Vector2(-18f, 17f), new Vector2(-10f, 20f), new Vector2(destPos.x, destPos.y) },
                _ => new[] { new Vector2(-35f, 20f), new Vector2(-35f, -20f), new Vector2(0f, -20f), new Vector2(destPos.x, destPos.y) }
            };
            guide.SetActiveRoute(route, spacing: 6.0f, sortingOrder: 3);
        }
    }
}
