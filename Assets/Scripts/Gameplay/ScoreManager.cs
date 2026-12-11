using System;
using UnityEngine;

namespace TrafficTown2D.Gameplay
{
    public sealed class ScoreManager : MonoBehaviour
    {
        public const int UnifiedStartingScore = 50;
        public const int UnifiedMaxScore = 100;
        public const int UnifiedPassScore = 90;

        public static int EvaluateStars(int score)
        {
            if (score >= UnifiedMaxScore) return 3;
            if (score >= UnifiedPassScore) return 2;
            return 0;
        }

        /// <summary>
        /// Evaluates 0–3 stars from mission completion count:
        /// 0 completed = 0 stars (Try Again from beginning),
        /// 1–2 completed (or 1 on 3-mission levels) = 1 star,
        /// 3+ completed (or 2 on 3-mission levels) = 2 stars,
        /// all missions completed = 3 stars.
        /// </summary>
        public static int EvaluateMissionStars(int completedMissions, int totalMissions)
        {
            if (totalMissions <= 0) return completedMissions > 0 ? 3 : 0;
            if (completedMissions <= 0) return 0;
            if (completedMissions >= totalMissions) return 3;
            int twoStarThreshold = totalMissions <= 3 ? 2 : 3;
            if (completedMissions >= twoStarThreshold) return 2;
            return 1;
        }

        public static bool IsPassingScore(int score) => score >= UnifiedPassScore;

        [SerializeField, Min(0)] private int startingScore = UnifiedStartingScore;
        [SerializeField] private int waitReward = 10;
        [SerializeField] private int crossingReward = 10;
        [SerializeField] private int completionReward = 10;
        [SerializeField] private int unsafePenalty = 10;
        [SerializeField] private int collisionPenalty = 10;

        public int CurrentScore { get; private set; }
        public int SafeActions { get; private set; }
        public int Mistakes { get; private set; }
        public event Action<int> ScoreChanged;

        private void Awake() => CurrentScore = UnifiedStartingScore;

        public void ResetScore(int score = UnifiedStartingScore)
        {
            CurrentScore = Mathf.Clamp(score > 0 ? score : UnifiedStartingScore, 0, UnifiedMaxScore);
            SafeActions = 0;
            Mistakes = 0;
            ScoreChanged?.Invoke(CurrentScore);
        }

        public void RewardWait() => ChangeScore(waitReward, true);
        public void RewardCrossing() => ChangeScore(crossingReward, true);
        public void RewardCompletion() => ChangeScore(completionReward, true);
        public void PenalizeUnsafe() => ChangeScore(-unsafePenalty, false);
        public void PenalizeCollision() => ChangeScore(-collisionPenalty, false);
        public void RewardSafeAction(int amount) => ChangeScore(Mathf.Max(0, amount), true);
        public void PenalizeMistake(int penalty) => ChangeScore(-Mathf.Max(0, penalty), false);

        private void ChangeScore(int amount, bool safe)
        {
            int previousScore = CurrentScore;
            CurrentScore = Mathf.Clamp(CurrentScore + amount, 0, UnifiedMaxScore);
            if (safe) SafeActions++; else Mistakes++;
            if (CurrentScore != previousScore)
            {
                ScoreChanged?.Invoke(CurrentScore);
            }
        }
    }

    /// <summary>
    /// Centralized persistent star, score, and level-unlock storage across all 14 levels.
    /// Always preserves the player's highest earned star count and best score.
    /// </summary>
    public static class LevelProgressManager
    {
        public static int GetLevelStars(int levelNumber)
        {
            if (levelNumber <= 0) return 0;
            return Mathf.Clamp(PlayerPrefs.GetInt($"Level_{levelNumber}_Stars", 0), 0, 3);
        }

        public static bool IsLevelCompleted(int levelNumber)
        {
            if (levelNumber <= 0) return false;
            return PlayerPrefs.GetInt($"Level_{levelNumber}_Completed", 0) == 1
                || PlayerPrefs.GetInt($"Level{levelNumber}_Completed", 0) == 1
                || GetLevelStars(levelNumber) >= 2;
        }

        public static string BuildFailSummaryMessage(int stars, int completedMissions, int totalMissions)
        {
            if (stars >= 1)
            {
                string starLabel = stars == 1 ? "1 Star" : $"{stars} Stars";
                return $"You completed {completedMissions} of {totalMissions} missions ({starLabel}).\nComplete at least 3 missions to earn 2 Stars and pass! Your {starLabel} progress has been saved.";
            }
            return $"You completed 0 of {totalMissions} missions (0 Stars).\nComplete at least 3 missions to earn 2 Stars and pass — please try again!";
        }

        public static void SaveLevelStars(int levelNumber, int stars, int score = -1)
        {
            if (levelNumber <= 0) return;

            int clampedStars = Mathf.Clamp(stars, 0, 3);
            if (clampedStars <= 0) return; // Never overwrite stars or mark completed on 0-star failure

            int existingStars = GetLevelStars(levelNumber);
            int bestStars = Mathf.Max(existingStars, clampedStars);
            PlayerPrefs.SetInt($"Level_{levelNumber}_Stars", bestStars);

            if (score >= 0)
            {
                int existingScore = PlayerPrefs.GetInt($"Level_{levelNumber}_Score", 0);
                if (score > existingScore)
                {
                    PlayerPrefs.SetInt($"Level_{levelNumber}_Score", score);
                }
            }

            if (bestStars >= 2)
            {
                PlayerPrefs.SetInt($"Level_{levelNumber}_Completed", 1);
                PlayerPrefs.SetInt($"Level{levelNumber}_Completed", 1);
                if (levelNumber < 14)
                {
                    PlayerPrefs.SetInt($"Level{levelNumber + 1}_Unlocked", 1);
                }
                PlayerPrefs.SetInt("LastCompletedLevel", levelNumber);
            }
            PlayerPrefs.Save();
        }
    }
}
