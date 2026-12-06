using System;
using System.Collections.Generic;
using UnityEngine;
using TrafficTown2D.Level3;

namespace TrafficTown2D.Level9
{
    [Serializable]
    public class RoundaboutMissionData
    {
        public int missionNumber;
        public string title;
        public string objective;
        public string ruleTitle;
        public string ruleDetail;
        public int rewardPoints;

        public RoundaboutMissionData(int num, string t, string obj, string rTitle, string rDetail, int pts)
        {
            missionNumber = num;
            title = t;
            objective = obj;
            ruleTitle = rTitle;
            ruleDetail = rDetail;
            rewardPoints = pts;
        }
    }

    /// <summary>
    /// Coordinates the 5 mission stages of Level 9 across the 3 roundabouts,
    /// tracking progress checkpoints and advancing objectives.
    /// </summary>
    public class RoundaboutMissionController : MonoBehaviour
    {
        [Header("Mission Data")]
        [SerializeField] private int currentMissionIndex = 0;
        private List<RoundaboutMissionData> missions = new List<RoundaboutMissionData>();

        [Header("References")]
        private Level3PlayerCar playerCar;
        private RoundaboutSafetyEvaluator evaluator;

        public int CurrentMissionNumber => currentMissionIndex + 1;
        public int TotalMissions => missions.Count;
        public RoundaboutMissionData CurrentMission => (currentMissionIndex >= 0 && currentMissionIndex < missions.Count) ? missions[currentMissionIndex] : null;

        public event Action<RoundaboutMissionData> MissionStarted;
        public event Action<int, string> MissionCompleted;
        public event Action<string> StepProgressUpdated;

        private void Awake()
        {
            InitializeMissions();
        }

        private void Start()
        {
            StartMission(0);
        }

        public void BindDependencies(Level3PlayerCar car, RoundaboutSafetyEvaluator eval)
        {
            playerCar = car;
            evaluator = eval;
        }

        private void InitializeMissions()
        {
            missions.Clear();
            missions.Add(new RoundaboutMissionData(
                1,
                "ROUNDABOUT BASICS",
                "Approach Roundabout 1 on the left, slow down (< 25 km/h), give way to right-side traffic, and exit East.",
                "Yield to Right",
                "Vehicles inside the roundabout have priority. Slow down and check for a safe gap before entering.",
                20
            ));

            missions.Add(new RoundaboutMissionData(
                2,
                "CONNECTING ROAD & APPROACH",
                "Navigate Connecting Road 1 safely in your lane, avoiding oncoming traffic, to reach Roundabout 2 approach.",
                "Stay In Single Lane",
                "Keep to your side of the road. Do not cross the centerline into oncoming traffic.",
                20
            ));

            missions.Add(new RoundaboutMissionData(
                3,
                "MULTI-VEHICLE YIELD & EXIT",
                "Stop at Roundabout 2 give-way line, wait for gap in circulating traffic, enter clockwise, signal, and exit North past zebra crossing.",
                "Safe Multi-Vehicle Gap",
                "Yield to multiple circulating cars. Enter only when a clear gap appears, and yield to pedestrians at the exit crossing.",
                25
            ));

            missions.Add(new RoundaboutMissionData(
                4,
                "CHOOSE YOUR EXIT",
                "Navigate Connecting Road 2 to Roundabout 3. Follow signposts: prepare to take the North Exit towards Town Center.",
                "Lane and Exit Selection",
                "Plan ahead, maintain single lane driving, and prepare to enter Roundabout 3.",
                20
            ));

            missions.Add(new RoundaboutMissionData(
                5,
                "ROUNDABOUT MASTER",
                "Circulate Roundabout 3, signal exit with turn indicators [Q]/[E], yield to final pedestrian, and cross Town Center Finish Line!",
                "Indicate Before Exiting",
                "Signal your exit clearly to inform oncoming drivers, cyclists, and pedestrians.",
                30
            ));
        }

        public void StartMission(int index)
        {
            if (index < 0 || index >= missions.Count) return;
            currentMissionIndex = index;
            MissionStarted?.Invoke(missions[currentMissionIndex]);
        }

        public void CompleteCurrentMission()
        {
            if (currentMissionIndex < 0 || currentMissionIndex >= missions.Count) return;

            RoundaboutMissionData finished = missions[currentMissionIndex];
            MissionCompleted?.Invoke(finished.missionNumber, finished.title);

            if (Level9RoundaboutManager.Instance != null)
            {
                Level9RoundaboutManager.Instance.AddScore(finished.rewardPoints, $"Mission {finished.missionNumber} Complete!");
            }

            int next = currentMissionIndex + 1;
            if (next < missions.Count)
            {
                StartMission(next);
            }
            else
            {
                // All 5 missions finished! Trigger level completion
                if (Level9RoundaboutManager.Instance != null)
                {
                    Level9RoundaboutManager.Instance.TriggerLevelCompletion();
                }
            }
        }

        public void OnCheckpointReached(string checkpointId)
        {
            switch (checkpointId)
            {
                case "R1_ExitEast":
                    if (currentMissionIndex <= 0)
                    {
                        StepProgressUpdated?.Invoke("Roundabout 1 Cleared! Drive along Connecting Road 1.");
                        CompleteCurrentMission();
                    }
                    break;

                case "R2_Approach":
                    if (currentMissionIndex <= 1)
                    {
                        while (currentMissionIndex < 1) CompleteCurrentMission();
                        StepProgressUpdated?.Invoke("Approaching Roundabout 2! Stop at give-way line and yield to traffic.");
                        CompleteCurrentMission();
                    }
                    break;

                case "R2_PedestrianCleared":
                    if (currentMissionIndex <= 2)
                    {
                        while (currentMissionIndex < 2) CompleteCurrentMission();
                        StepProgressUpdated?.Invoke("Roundabout 2 Cleared! Proceed along Connecting Road 2.");
                        CompleteCurrentMission();
                    }
                    break;

                case "R3_Approach":
                    if (currentMissionIndex <= 3)
                    {
                        while (currentMissionIndex < 3) CompleteCurrentMission();
                        StepProgressUpdated?.Invoke("Approaching Roundabout 3: Take 3rd Exit North to Town Center!");
                        CompleteCurrentMission();
                    }
                    break;

                case "FinishLine":
                    while (currentMissionIndex < 4)
                    {
                        CompleteCurrentMission();
                    }
                    StepProgressUpdated?.Invoke("Congratulations! Town Center Reached!");
                    CompleteCurrentMission();
                    break;
            }
        }
    }
}
