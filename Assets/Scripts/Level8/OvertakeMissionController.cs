using System;
using System.Collections.Generic;
using UnityEngine;
using TrafficTown2D.Level3;
using TrafficTown2D.Player;

namespace TrafficTown2D.Level8
{
    [System.Serializable]
    public class OvertakeMissionData
    {
        public int missionNumber;
        public string title;
        public string subtitle;
        public string objective;
        public float startY;
        public float targetY;
        public bool requiresWaitDecision;
    }

    /// <summary>
    /// Manages the 5 distinct educational overtaking missions for Level 8.
    /// Tracks objectives, steps, waypoints, and completion criteria.
    /// </summary>
    public class OvertakeMissionController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Level3PlayerCar playerCar;
        [SerializeField] private OvertakeSafetyEvaluator evaluator;
        [SerializeField] private OvertakeScenarioController scenarioController;

        [Header("Active Mission State")]
        [SerializeField] private int currentMissionIndex = 0; // 0 to 4 (Missions 1 to 5)
        [SerializeField] private bool isMissionActive = false;

        // Mission 4 Step Checklist Tracking
        private bool m4StoppedAtStopLine = false;
        private bool m4PedestriansCleared = false;
        private bool m4SafeDistanceConfirmed = false;
        private bool m4SignaledLeft = false;
        private bool m4MovedIntoPassingLane = false;
        private bool m4PassedVehicle = false;
        private bool m4ClearanceConfirmed = false;
        private bool m4SignaledRight = false;
        private bool m4ReturnedSafely = false;

        // Mission 2 & 3 Patient Waiting Tracking
        private bool patientWaitAwarded = false;
        private float patientWaitTimer = 0f;
        private bool hadCollisionInCurrentMission = false;

        // Mission Definitions
        private readonly List<OvertakeMissionData> missions = new List<OvertakeMissionData>
        {
            new OvertakeMissionData
            {
                missionNumber = 1,
                title = "KNOW YOUR ROAD",
                subtitle = "Observe road markings and restrictions",
                objective = "Follow the slow delivery vehicle. Maintain a safe following distance and overtake only in the permitted dashed-line section.",
                startY = -5f,
                targetY = 50f,
                requiresWaitDecision = false
            },
            new OvertakeMissionData
            {
                missionNumber = 2,
                title = "FIND THE SAFE GAP",
                subtitle = "Judge oncoming traffic speed and distance",
                objective = "The first oncoming car is too close! Hold position, wait for the oncoming vehicle to pass, then overtake during the clear gap.",
                startY = 50f,
                targetY = 110f,
                requiresWaitDecision = true
            },
            new OvertakeMissionData
            {
                missionNumber = 3,
                title = "KNOW WHEN NOT TO OVERTAKE",
                subtitle = "Waiting is often the safest decision",
                objective = "The road enters a blind bend with a solid line. Maintain safe following distance behind the truck and DO NOT attempt to overtake.",
                startY = 110f,
                targetY = 175f,
                requiresWaitDecision = true
            },
            new OvertakeMissionData
            {
                missionNumber = 4,
                title = "PEDESTRIAN CROSSING & OVERTAKE",
                subtitle = "Yield to crossing pedestrians and obey crosswalk overtaking restrictions",
                objective = "Approach the zebra crossing. STOP behind the white stop line while pedestrians cross from left and right. DO NOT overtake near the crosswalk. Proceed once all pedestrians clear!",
                startY = 175f,
                targetY = 230f,
                requiresWaitDecision = true
            },
            new OvertakeMissionData
            {
                missionNumber = 5,
                title = "THE OVERTAKING TEST",
                subtitle = "The final comprehensive challenge",
                objective = "Combine all skills: Wait behind traffic when unsafe, avoid passing on bends/crossings, and complete safe passes to reach the finish line!",
                startY = 235f,
                targetY = 300f,
                requiresWaitDecision = true
            }
        };

        // Events
        public event Action<OvertakeMissionData> MissionStarted;
        public event Action<int, int> MissionCompleted; // (missionNumber, scoreEarned)
        public event Action<string> StepProgressUpdated;

        public OvertakeMissionData CurrentMission => (currentMissionIndex >= 0 && currentMissionIndex < missions.Count) ? missions[currentMissionIndex] : missions[0];
        public int CurrentMissionNumber => currentMissionIndex + 1;
        public int TotalMissions => missions.Count;
        public bool M4StoppedAtStopLine => m4StoppedAtStopLine;
        public bool M4ReturnedSafely => m4ReturnedSafely;

        private void OnEnable()
        {
            Level8Pedestrian.PedestrianCleared += HandlePedestrianCleared;
        }

        private void OnDisable()
        {
            Level8Pedestrian.PedestrianCleared -= HandlePedestrianCleared;
        }

        private void HandlePedestrianCleared()
        {
            if (currentMissionIndex == 3)
            {
                int cleared = Level8Pedestrian.GetClearedPedestrianCount();
                int total = Mathf.Max(5, Level8Pedestrian.GetTotalPedestrianCount());
                StepProgressUpdated?.Invoke($"Pedestrians crossing: {cleared}/{total} cleared.");
            }
        }

        public void BindDependencies(Level3PlayerCar car, OvertakeSafetyEvaluator eval, OvertakeScenarioController scen)
        {
            if (playerCar != null)
            {
                playerCar.CarCollided -= HandleCarCollision;
            }
            playerCar = car;
            evaluator = eval;
            scenarioController = scen;
            if (playerCar != null)
            {
                playerCar.CarCollided += HandleCarCollision;
            }
        }

        private void OnDestroy()
        {
            if (playerCar != null)
            {
                playerCar.CarCollided -= HandleCarCollision;
            }
        }

        private void HandleCarCollision(Collision2D col)
        {
            hadCollisionInCurrentMission = true;
            if (currentMissionIndex == 2)
            {
                StepProgressUpdated?.Invoke("[!] COLLISION! Do not tailgate or hit vehicles in blind bends.");
            }
        }

        private void Start()
        {
            StartMission(0, true);
        }

        public void StartMission(int index, bool resetPlayerPose = true)
        {
            if (index < 0 || index >= missions.Count) return;

            currentMissionIndex = index;
            isMissionActive = true;
            patientWaitAwarded = false;
            patientWaitTimer = 0f;
            hadCollisionInCurrentMission = false;
            ResetMission4Checklist();

            var intro = UnityEngine.Object.FindAnyObjectByType<TrafficTown2D.UI.LevelIntroController>();
            if (intro == null || !intro.IsShowing)
            {
                Time.timeScale = 1f;
                TrafficTown2D.Core.GameManager.Instance?.SetState(TrafficTown2D.Core.GameState.Playing);
                if (playerCar != null) playerCar.SetControlEnabled(true);
            }

            OvertakeMissionData mission = missions[currentMissionIndex];

            // Configure scenario traffic for this mission
            if (scenarioController != null)
            {
                scenarioController.ConfigureForMission(mission.missionNumber);
                if (evaluator != null)
                {
                    evaluator.SetActiveVehicles(scenarioController.CurrentLeadVehicle, scenarioController.CurrentOncomingVehicle);
                }
            }

            // Only reposition and halt the car on initial start or explicit retry/restart — never interrupt driving between missions
            if (resetPlayerPose && playerCar != null)
            {
                playerCar.transform.position = new Vector3(-1.5f, mission.startY, 0f);
                playerCar.transform.rotation = Quaternion.identity;
                playerCar.StopCar();
            }

            MissionStarted?.Invoke(mission);
        }

        public void RetryCurrentMission()
        {
            Level8OvertakeManager.Instance?.ResetMissionStatusForRetry(currentMissionIndex);
            StartMission(currentMissionIndex, true);
        }

        private void Update()
        {
            if (!isMissionActive || playerCar == null) return;

            float playerY = playerCar.transform.position.y;
            OvertakeMissionData mission = CurrentMission;

            // Mission 4 Step Checklist Processing
            if (currentMissionIndex == 3)
            {
                ProcessMission4Steps();
            }

            // Patience / Safe Waiting detection (Missions 2, 3, 5)
            if (mission.requiresWaitDecision && !patientWaitAwarded && evaluator != null)
            {
                ProcessPatientWaiting();
            }

            // Check if player reached the target Y position for this mission
            if (playerY >= mission.targetY)
            {
                if (currentMissionIndex == 2 && hadCollisionInCurrentMission)
                {
                    // Collided in blind bend - do not complete mission!
                    return;
                }
                if (currentMissionIndex == 3)
                {
                    if (Level8Pedestrian.AreAnyPedestriansCrossing())
                    {
                        // Must wait for all pedestrians to clear crosswalk
                        return;
                    }
                }
                CompleteCurrentMission();
            }
        }

        private void ProcessPatientWaiting()
        {
            // If player is in right lane and held safe following distance behind lead vehicle while conditions were Wait or Prohibited
            if (evaluator.IsPlayerInRightLane && evaluator.DistanceToLead < 14f && evaluator.DistanceToLead >= 3.0f)
            {
                if (evaluator.CurrentState == OvertakeSafetyState.Wait || evaluator.CurrentState == OvertakeSafetyState.Prohibited)
                {
                    patientWaitTimer += Time.deltaTime;
                    if (patientWaitTimer >= 7.0f)
                    {
                        patientWaitAwarded = true;
                        if (Level8OvertakeManager.Instance != null)
                        {
                            Level8OvertakeManager.Instance.RecordSafeWaitDecision();
                        }
                        if (currentMissionIndex == 2)
                        {
                            if (!hadCollisionInCurrentMission)
                            {
                                StepProgressUpdated?.Invoke("[OK] Excellent Patience! Safely waited behind the truck in the blind bend.");
                                CompleteCurrentMission();
                            }
                        }
                    }
                }
            }
            else
            {
                patientWaitTimer = Mathf.Max(0f, patientWaitTimer - Time.deltaTime);
            }
        }

        private void ProcessMission4Steps()
        {
            if (evaluator == null || playerCar == null) return;

            float playerY = playerCar.transform.position.y;
            var ind = playerCar.GetComponent<CarIndicatorController>();

            // Phase 1: Crosswalk Yield
            // Step A: Stop behind white stop line (Y in [180, 194.5])
            if (!m4StoppedAtStopLine && playerY >= 180f && playerY <= 194.5f)
            {
                if (playerCar.IsStopped || playerCar.ForwardSpeed < 0.6f)
                {
                    m4StoppedAtStopLine = true;
                    StepProgressUpdated?.Invoke("[OK] Safely stopped behind white stop line for pedestrians!");
                }
            }

            // Step B: Pedestrians clearing
            bool pedsCleared = Level8Pedestrian.HaveAllPedestriansCleared();
            if (m4StoppedAtStopLine && !m4PedestriansCleared && pedsCleared)
            {
                m4PedestriansCleared = true;
                StepProgressUpdated?.Invoke("[OK] All 5 pedestrians cleared the crosswalk! Safe to proceed across.");
            }

            // Phase 2: Overtake Sequence Beyond Crossing (playerY > 198)
            if (playerY > 198f)
            {
                // Step 1: Safe Distance behind lead
                if (!m4SafeDistanceConfirmed && evaluator.IsPlayerInRightLane && evaluator.DistanceToLead < 14f && evaluator.DistanceToLead >= 3.0f)
                {
                    m4SafeDistanceConfirmed = true;
                    StepProgressUpdated?.Invoke("[1/5] Safe following distance confirmed.");
                }

                // Step 2: Signal Right (E) to overtake on right in Indian LHT
                if (m4SafeDistanceConfirmed && !m4SignaledLeft && ind != null && ind.RightSignalActive)
                {
                    m4SignaledLeft = true;
                    StepProgressUpdated?.Invoke("[2/5] Right signal engaged with [E]!");
                }

                // Step 3: Move to passing lane
                if (m4SignaledLeft && !m4MovedIntoPassingLane && evaluator.IsPlayerInPassingLane)
                {
                    m4MovedIntoPassingLane = true;
                    StepProgressUpdated?.Invoke("[3/5] Moved into passing lane safely.");
                }

                // Step 4: Pass vehicle & Signal Left (Q) to merge back left
                if (m4MovedIntoPassingLane && !m4PassedVehicle && scenarioController.CurrentLeadVehicle != null)
                {
                    if (playerCar.transform.position.y > scenarioController.CurrentLeadVehicle.position.y + 0.5f)
                    {
                        m4PassedVehicle = true;
                        StepProgressUpdated?.Invoke("[4/5] Vehicle passed! Check clearance & signal [Q] to return left.");
                    }
                }

                if (m4PassedVehicle && !m4SignaledRight && ind != null && ind.LeftSignalActive)
                {
                    m4SignaledRight = true;
                }

                // Step 5: Return safely to lane
                if (m4PassedVehicle && !m4ReturnedSafely && evaluator.IsPlayerInRightLane)
                {
                    m4ReturnedSafely = true;
                    StepProgressUpdated?.Invoke("[5/5] Safe return completed! Crosswalk & overtake mastered.");
                    if (Level8OvertakeManager.Instance != null)
                    {
                        Level8OvertakeManager.Instance.RecordSafeOvertake();
                    }
                }
            }
        }

        private void ResetMission4Checklist()
        {
            m4StoppedAtStopLine = false;
            m4PedestriansCleared = false;
            m4SafeDistanceConfirmed = false;
            m4SignaledLeft = false;
            m4MovedIntoPassingLane = false;
            m4PassedVehicle = false;
            m4ClearanceConfirmed = false;
            m4SignaledRight = false;
            m4ReturnedSafely = false;
        }

        public string GetMission4ChecklistStatus()
        {
            int clearedPeds = Level8Pedestrian.GetClearedPedestrianCount();
            int totalPeds = Mathf.Max(5, Level8Pedestrian.GetTotalPedestrianCount());
            bool pedsDone = Level8Pedestrian.HaveAllPedestriansCleared();

            return $"1. Stop at Line: {(m4StoppedAtStopLine ? "[OK]" : "..")}  " +
                   $"2. Pedestrians: {clearedPeds}/{totalPeds} {(pedsDone ? "[CLEAR]" : "[WAIT]")}\n" +
                   $"3. Signal [E]: {(m4SignaledLeft ? "[OK]" : "..")}  " +
                   $"4. Pass: {(m4PassedVehicle ? "[OK]" : "..")}  " +
                   $"5. Return [Q]: {(m4ReturnedSafely ? "[OK]" : "..")}";
        }

        private void CompleteCurrentMission()
        {
            isMissionActive = false;
            int completedMissionNum = CurrentMissionNumber;

            // Reward completion points
            int scoreBonus = 25;
            if (Level8OvertakeManager.Instance != null)
            {
                Level8OvertakeManager.Instance.AddScore(scoreBonus, $"Mission {completedMissionNum} Completed!");
            }

            MissionCompleted?.Invoke(completedMissionNum, scoreBonus);

            // Auto-advance seamlessly to next mission (preserving player momentum) or trigger Level Complete if Mission 5
            if (currentMissionIndex < missions.Count - 1)
            {
                StartMission(currentMissionIndex + 1, false);
            }
            else
            {
                // Level 8 Finished!
                if (Level8OvertakeManager.Instance != null)
                {
                    Level8OvertakeManager.Instance.TriggerLevelCompletion();
                }
            }
        }
    }
}
