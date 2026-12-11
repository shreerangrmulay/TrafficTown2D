using System;
using UnityEngine;
using TrafficTown2D.Core;
using TrafficTown2D.Level3;

namespace TrafficTown2D.Level8
{
    /// <summary>
    /// Master coordinator for Level 8 — THE OVERTAKE.
    /// Integrates mission flow, safety evaluations, scoring, feedback,
    /// and level completion/progression.
    /// </summary>
    public class Level8OvertakeManager : MonoBehaviour
    {
        public static Level8OvertakeManager Instance { get; private set; }

        [Header("System References")]
        [SerializeField] private Level3PlayerCar playerCar;
        [SerializeField] private OvertakeSafetyEvaluator evaluator;
        [SerializeField] private OvertakeScenarioController scenarioController;
        [SerializeField] private OvertakeMissionController missionController;
        [SerializeField] private Level8UIController uiController;

        [Header("Scoring & Telemetry")]
        [SerializeField] private int currentScore = TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
        [SerializeField] private int safetyPercentage = 100;
        [SerializeField] private int completedOvertakes = 0;
        [SerializeField] private int safeWaitDecisions = 0;
        [SerializeField] private int mistakesCount = 0;
        private int[] missionStatus = new int[5];

        private float collisionCooldown = 0f;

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
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }

            FindDependencies();
            SubscribeEvents();

            UpdateUI();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (collisionCooldown > 0f) collisionCooldown -= Time.deltaTime;
        }

        private void FindDependencies()
        {
            if (playerCar == null) playerCar = FindAnyObjectByType<Level3PlayerCar>();
            if (evaluator == null) evaluator = FindAnyObjectByType<OvertakeSafetyEvaluator>();
            if (scenarioController == null) scenarioController = FindAnyObjectByType<OvertakeScenarioController>();
            if (missionController == null) missionController = FindAnyObjectByType<OvertakeMissionController>();
            if (uiController == null) uiController = FindAnyObjectByType<Level8UIController>();

            if (evaluator != null && playerCar != null)
            {
                evaluator.BindPlayer(playerCar);
            }
            if (missionController != null && playerCar != null && evaluator != null && scenarioController != null)
            {
                missionController.BindDependencies(playerCar, evaluator, scenarioController);
            }
        }

        private void SubscribeEvents()
        {
            if (evaluator != null)
            {
                evaluator.SafetyStateChanged += OnSafetyStateChanged;
                evaluator.UnsafeActionDetected += OnUnsafeAction;
                evaluator.SafeActionCompleted += OnSafeAction;
            }

            if (missionController != null)
            {
                missionController.MissionStarted += OnMissionStarted;
                missionController.MissionCompleted += OnMissionCompleted;
                missionController.StepProgressUpdated += OnStepProgress;
            }

            if (playerCar != null)
            {
                playerCar.CarCollided += OnCarCollided;
            }
        }

        private void UnsubscribeEvents()
        {
            if (evaluator != null)
            {
                evaluator.SafetyStateChanged -= OnSafetyStateChanged;
                evaluator.UnsafeActionDetected -= OnUnsafeAction;
                evaluator.SafeActionCompleted -= OnSafeAction;
            }

            if (missionController != null)
            {
                missionController.MissionStarted -= OnMissionStarted;
                missionController.MissionCompleted -= OnMissionCompleted;
                missionController.StepProgressUpdated -= OnStepProgress;
            }

            if (playerCar != null)
            {
                playerCar.CarCollided -= OnCarCollided;
            }
        }

        #region Scoring & Decisions
        public void AddScore(int points, string reason)
        {
            currentScore = Mathf.Clamp(currentScore + 10, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            UpdateUI();
            if (!string.IsNullOrEmpty(reason) && uiController != null)
            {
                uiController.ShowFeedback($"+10 {reason}", false);
            }
        }

        public void RecordSafeOvertake()
        {
            completedOvertakes++;
            AddScore(25, "Safe Overtake Completed!");
        }

        public void RecordSafeWaitDecision()
        {
            safeWaitDecisions++;
            AddScore(15, "Patience Rewarded! Waited for safe conditions.");
        }

        public void RecordMistake(int penalty, string reason)
        {
            mistakesCount++;
            currentScore = Mathf.Clamp(currentScore - 10, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            safetyPercentage = Mathf.Max(20, safetyPercentage - 15);
            UpdateUI();

            if (uiController != null)
            {
                uiController.ShowFeedback($"[-10] {reason}", true);
            }
        }

        private void OnCarCollided(Collision2D collision)
        {
            if (collisionCooldown > 0f) return;
            collisionCooldown = 2.0f;

            int currentNum = missionController != null ? missionController.CurrentMissionNumber : 1;
            if (currentNum >= 1 && currentNum <= 5)
            {
                missionStatus[currentNum - 1] = 2;
                uiController?.SetMissionGoalStatus(2);
            }

            if (collision != null && collision.collider != null)
            {
                if (collision.collider.name.Contains("Curb") || collision.collider.name.Contains("Wall"))
                {
                    RecordMistake(10, "CURB CONTACT! Keep your vehicle centered in the road.");
                    return;
                }
                if (collision.collider.name.Contains("Oncoming"))
                {
                    RecordMistake(50, "HEAD-ON COLLISION! Never pull out in front of oncoming traffic.");
                    TriggerFail($"Mission {currentNum} Failed!\n\nHead-on collision with oncoming traffic! Only overtake when there is a guaranteed safe passing gap.");
                    return;
                }
            }

            if (currentNum == 3)
            {
                RecordMistake(25, "[!] COLLISION! Do not tailgate or hit vehicles in blind bends. Maintain safe distance.");
                TriggerFail("Mission 3 Failed!\n\nYou collided with a vehicle in the blind bend! Maintain safe following distance and never tailgate or crash into vehicles.");
            }
            else
            {
                RecordMistake(25, "COLLISION! Always keep a safe distance from other vehicles.");
            }
        }

        public void ResetMissionStatusForRetry(int missionIndex)
        {
            if (missionIndex >= 0 && missionIndex < missionStatus.Length)
            {
                missionStatus[missionIndex] = 0;
            }
        }

        public void TriggerFail(string reason)
        {
            Time.timeScale = 0f;
            int currentNum = missionController != null ? missionController.CurrentMissionNumber : 1;
            if (currentNum >= 1 && currentNum <= 5)
            {
                missionStatus[currentNum - 1] = 2;
                uiController?.SetMissionGoalStatus(2);
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.GameOver);
            }
            if (uiController != null)
            {
                uiController.ShowFailModal(reason, () => {
                    Time.timeScale = 1f;
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.SetState(GameState.Playing);
                    }
                    if (missionController != null)
                    {
                        missionController.RetryCurrentMission();
                    }
                    else
                    {
                        RestartLevel();
                    }
                }, () => {
                    Time.timeScale = 1f;
                    if (SceneLoader.Instance != null)
                        SceneLoader.Instance.LoadScene("MainMenu");
                    else
                        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                });
            }
        }

        private void OnUnsafeAction(string reason)
        {
            RecordMistake(15, reason);
            int currentNum = missionController != null ? missionController.CurrentMissionNumber : 1;
            if (currentNum == 3 && reason.Contains("blind bend"))
            {
                TriggerFail("Mission 3 Failed!\n\nYou crossed into the oncoming lane in a blind bend! Overtaking is strictly prohibited on solid lines and blind bends.");
            }
        }

        private void OnSafeAction(string feedback)
        {
            AddScore(10, feedback);
        }

        private void OnSafetyStateChanged(OvertakeSafetyState state, string reason)
        {
            if (uiController != null)
            {
                uiController.UpdateOvertakeIndicator(state, reason);
            }
        }

        private void OnMissionStarted(OvertakeMissionData mission)
        {
            int idx = Mathf.Clamp(mission.missionNumber - 1, 0, 4);
            if (uiController != null)
            {
                uiController.UpdateMissionInfo(mission.missionNumber, missionController.TotalMissions, mission.title, mission.objective, missionStatus[idx]);
                uiController.ShowFeedback($"Mission {mission.missionNumber}: {mission.title}", false);
            }
        }

        private void OnMissionCompleted(int missionNum, int scoreBonus)
        {
            if (missionNum >= 1 && missionNum <= 5)
            {
                missionStatus[missionNum - 1] = 1;
                uiController?.SetMissionGoalStatus(1);
            }
        }

        private void OnStepProgress(string stepInfo)
        {
            if (uiController != null)
            {
                uiController.UpdateChecklist(missionController.GetMission4ChecklistStatus());
                uiController.ShowFeedback(stepInfo, false);
            }
        }

        private void UpdateUI()
        {
            if (uiController != null)
            {
                uiController.UpdateScoreAndSafety(currentScore, safetyPercentage, completedOvertakes, safeWaitDecisions);
            }
        }
        #endregion

        #region Level Progression & Completion
        public void TriggerLevelCompletion()
        {
            Time.timeScale = 0f;

            int completedMissions = 0;
            for (int i = 0; i < 5; i++)
            {
                if (missionStatus[i] == 1) completedMissions++;
            }
            int totalMissions = missionController != null ? missionController.TotalMissions : 5;
            int requiredMissions = totalMissions;
            if (completedMissions >= requiredMissions)
            {
                int expectedCeiling = Mathf.Clamp(TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore - (mistakesCount * 10), 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
                currentScore = expectedCeiling;
            }
            currentScore = Mathf.Clamp(currentScore, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            int stars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedMissions, totalMissions);
            bool canAdvance = stars >= 1;

            if (canAdvance)
            {
                // Save Level 8 completion and unlock Level 9
                PlayerPrefs.SetInt("Level_8_Completed", 1);
                PlayerPrefs.SetInt("Level8_Completed", 1);
                PlayerPrefs.SetInt("Level9_Unlocked", 1);
                PlayerPrefs.SetInt("LastCompletedLevel", 8);
                PlayerPrefs.Save();

                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SetState(GameState.LevelComplete);
                }
            }
            else
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SetState(GameState.GameOver);
                }
            }

            if (uiController != null)
            {
                uiController.ShowCompletionModal(currentScore, safetyPercentage, completedOvertakes, safeWaitDecisions, completedMissions, totalMissions);
            }
        }

        public void RestartLevel()
        {
            currentScore = TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
            safetyPercentage = 100;
            completedOvertakes = 0;
            safeWaitDecisions = 0;
            mistakesCount = 0;
            Array.Clear(missionStatus, 0, missionStatus.Length);

            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }

            if (missionController != null)
            {
                missionController.StartMission(0, true);
            }
            UpdateUI();
        }
        #endregion
    }
}
