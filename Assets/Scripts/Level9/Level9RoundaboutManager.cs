using System;
using UnityEngine;
using TrafficTown2D.Core;
using TrafficTown2D.Level3;

namespace TrafficTown2D.Level9
{
    /// <summary>
    /// Master coordinator for Level 9 — ROUNDABOUT RULES.
    /// Manages scoring, safety metrics, mission advancement, and level completion.
    /// </summary>
    public class Level9RoundaboutManager : MonoBehaviour
    {
        public static Level9RoundaboutManager Instance { get; private set; }

        [Header("System References")]
        [SerializeField] private Level3PlayerCar playerCar;
        [SerializeField] private RoundaboutSafetyEvaluator evaluator;
        [SerializeField] private RoundaboutMissionController missionController;
        [SerializeField] private Level9UIController uiController;

        [Header("Telemetry")]
        [SerializeField] private int currentScore = TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
        [SerializeField] private int safetyPercentage = 100;
        [SerializeField] private int roundaboutsCleared = 0;
        [SerializeField] private int safeYieldsCount = 0;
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

            // Explicitly sync current mission to UI immediately on Start
            if (missionController != null)
            {
                RoundaboutMissionData current = missionController.CurrentMission;
                if (current != null)
                {
                    OnMissionStarted(current);
                }
            }

            UpdateUI();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (collisionCooldown > 0f)
                collisionCooldown -= Time.deltaTime;
        }

        private void FindDependencies()
        {
            if (playerCar == null) playerCar = FindAnyObjectByType<Level3PlayerCar>();
            if (evaluator == null) evaluator = FindAnyObjectByType<RoundaboutSafetyEvaluator>();
            if (missionController == null) missionController = FindAnyObjectByType<RoundaboutMissionController>();
            if (uiController == null) uiController = FindAnyObjectByType<Level9UIController>();

            if (evaluator != null && playerCar != null)
            {
                evaluator.BindPlayer(playerCar);
            }

            if (missionController != null && playerCar != null && evaluator != null)
            {
                missionController.BindDependencies(playerCar, evaluator);
            }
        }

        private void SubscribeEvents()
        {
            if (evaluator != null)
            {
                evaluator.PillStatusChanged += OnPillStatusChanged;
                evaluator.OnSafetyViolation += OnSafetyViolation;
                evaluator.OnSafeActionReward += OnSafeReward;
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
                evaluator.PillStatusChanged -= OnPillStatusChanged;
                evaluator.OnSafetyViolation -= OnSafetyViolation;
                evaluator.OnSafeActionReward -= OnSafeReward;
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

        #region Scoring & Evaluation Methods
        public void AddScore(int points, string reason)
        {
            currentScore = Mathf.Clamp(currentScore + 10, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            UpdateUI();
            if (!string.IsNullOrEmpty(reason) && uiController != null)
            {
                uiController.ShowFeedback($"+10 {reason}", false);
            }
        }

        public void RecordSafeYield()
        {
            safeYieldsCount++;
            AddScore(15, "Yielded to circulating traffic!");
        }

        public void RecordSafeExitSignal()
        {
            AddScore(15, "Signaled exit in advance!");
        }

        public void RecordRoundaboutCleared(int num)
        {
            if (num > roundaboutsCleared)
            {
                roundaboutsCleared = num;
                AddScore(20, $"Roundabout {num} Cleared!");
            }
        }

        public void RecordMistake(int penalty, string reason)
        {
            mistakesCount++;
            currentScore = Mathf.Clamp(currentScore - 10, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            safetyPercentage = Mathf.Max(15, safetyPercentage - 15);
            UpdateUI();

            if (uiController != null)
            {
                uiController.ShowFeedback($"[-10] {reason}", true);
            }
        }

        public void RecordCollisionWithCar()
        {
            if (collisionCooldown > 0f) return;
            collisionCooldown = 2.0f;

            RecordMistake(25, "COLLISION! Maintain safe distance inside roundabouts.");

            Level9CameraFollow camFollow = FindAnyObjectByType<Level9CameraFollow>();
            if (camFollow != null) camFollow.TriggerShake(0.35f, 0.4f);
        }

        private void OnCarCollided(Collision2D col)
        {
            if (collisionCooldown > 0f) return;

            if (col != null && col.collider != null)
            {
                if (col.collider.isTrigger) return;

                if (col.collider.name.Contains("Oncoming"))
                {
                    RecordMistake(50, "HEAD-ON COLLISION! Stay in your lane on connecting roads.");
                    TriggerFail("Mission Failed!\n\nHead-on collision with oncoming traffic! Always stay on your side of the road and do not cross into oncoming traffic.");
                    return;
                }

                // Ignore if an AI traffic car rear-ended the player from behind
                RoundaboutTrafficVehicle aiCar = col.collider.GetComponent<RoundaboutTrafficVehicle>() ?? col.gameObject.GetComponent<RoundaboutTrafficVehicle>();
                if (aiCar != null && playerCar != null)
                {
                    Vector2 toOther = (Vector2)(col.transform.position - playerCar.transform.position).normalized;
                    float forwardDot = Vector2.Dot(playerCar.transform.up, toOther);
                    if (forwardDot < -0.1f)
                    {
                        // Player was rear-ended by AI; do not penalize player
                        return;
                    }
                }
            }

            collisionCooldown = 2.0f;

            RecordMistake(20, "COLLISION! Watch road curbs and surrounding vehicles.");

            Level9CameraFollow camFollow = FindAnyObjectByType<Level9CameraFollow>();
            if (camFollow != null) camFollow.TriggerShake(0.3f, 0.35f);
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
                    SceneLoader sl = SceneLoader.Instance ?? FindAnyObjectByType<SceneLoader>();
                    if (sl != null) sl.LoadLevelByNumber(9);
                    else UnityEngine.SceneManagement.SceneManager.LoadScene("Level9");
                }, () => {
                    Time.timeScale = 1f;
                    SceneLoader sl = SceneLoader.Instance ?? FindAnyObjectByType<SceneLoader>();
                    if (sl != null) sl.LoadMainMenu();
                    else UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                });
            }
        }

        public void MarkMissionSuccess(int index)
        {
            if (index >= 0 && index < 5)
            {
                missionStatus[index] = 1;
                uiController?.SetMissionGoalStatus(1);
            }
        }

        private void OnSafetyViolation(string message)
        {
            // Already reported with penalty
        }

        private void OnSafeReward(string message)
        {
            // Already awarded
        }

        private void OnPillStatusChanged(RoundaboutPillStatus status, string message)
        {
            if (uiController != null)
            {
                uiController.UpdateStatusPill(status, message);
            }
        }

        private void OnMissionStarted(RoundaboutMissionData mission)
        {
            int idx = Mathf.Clamp(mission.missionNumber - 1, 0, 4);
            if (uiController != null)
            {
                uiController.UpdateMissionInfo(mission.missionNumber, missionController.TotalMissions, mission.title, mission.objective, missionStatus[idx]);
                uiController.ShowFeedback($"Mission {mission.missionNumber}: {mission.title}", false);
            }
        }

        private void OnMissionCompleted(int missionNum, string title)
        {
            if (missionNum >= 1 && missionNum <= 5)
            {
                missionStatus[missionNum - 1] = 1;
                uiController?.SetMissionGoalStatus(1);
            }
            if (missionNum <= 3)
            {
                RecordRoundaboutCleared(missionNum);
            }
        }

        private void OnStepProgress(string message)
        {
            if (uiController != null)
            {
                uiController.ShowFeedback(message, false);
            }
        }

        private void UpdateUI()
        {
            if (uiController != null)
            {
                uiController.UpdateScoreAndSafety(currentScore, safetyPercentage, roundaboutsCleared, safeYieldsCount);
            }
        }
        #endregion

        #region Level Progression
        public void TriggerLevelCompletion()
        {
            roundaboutsCleared = 3;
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
                TrafficTown2D.Gameplay.LevelProgressManager.SaveLevelStars(9, stars, currentScore);
                PlayerPrefs.SetInt("Level_9_Completed", 1);
                PlayerPrefs.SetInt("Level9_Completed", 1);
                PlayerPrefs.SetInt("Level10_Unlocked", 1);
                PlayerPrefs.SetInt("LastCompletedLevel", 9);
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
                uiController.ShowCompletionModal(currentScore, safetyPercentage, roundaboutsCleared, safeYieldsCount, completedMissions, totalMissions);
            }
        }
        #endregion
    }
}
