using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Tracks Score (initial 100), Safety Rating (initial 100%), mission completion count,
    /// penalty deduplication cooldowns, and fatal rule failure callbacks for Level 10.
    /// </summary>
    public class Level10SafetyManager : MonoBehaviour
    {
        public static Level10SafetyManager Instance { get; private set; }

        public int Score { get; private set; } = TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
        public float SafetyRating { get; private set; } = 100f;
        public int CompletedMissionsCount { get; private set; }
        public int ViolationsCount { get; private set; }
        public bool HasFailedFatal { get; private set; }

        private readonly Dictionary<string, float> cooldowns = new Dictionary<string, float>();

        public event Action<int> ScoreChanged;
        public event Action<float> SafetyChanged;
        public event Action<string, bool> FeedbackRaised;
        public event Action<string> FatalRuleViolated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResetState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Restores all score, safety, and failure metrics to fresh starting values.</summary>
        public void ResetState()
        {
            Score = TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
            SafetyRating = 100f;
            CompletedMissionsCount = 0;
            ViolationsCount = 0;
            HasFailedFatal = false;
            cooldowns.Clear();

            ScoreChanged?.Invoke(Score);
            SafetyChanged?.Invoke(SafetyRating);
        }

        public void SetCompletedMissionsCount(int count)
        {
            CompletedMissionsCount = Mathf.Clamp(count, 0, 6);
        }

        public void AddReward(int points, string message)
        {
            if (HasFailedFatal) return;
            Score = Mathf.Clamp(Score + (points > 0 ? 10 : 0), 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            SafetyRating = Mathf.Clamp(SafetyRating + 2f, 0f, 100f);
            ScoreChanged?.Invoke(Score);
            SafetyChanged?.Invoke(SafetyRating);
            Level10Audio.Instance?.PlayPositiveChime();
            if (!string.IsNullOrEmpty(message))
            {
                FeedbackRaised?.Invoke(message, true);
            }
        }

        public void RaiseInfoToast(string message, bool positive = true)
        {
            if (!string.IsNullOrEmpty(message))
            {
                FeedbackRaised?.Invoke(message, positive);
            }
        }

        /// <summary>Applies a non-fatal rule penalty with per-key cooldown to prevent repeated frame hits.</summary>
        public bool TryApplyPenalty(string cooldownKey, float cooldownSeconds, int scorePenalty, float safetyPenalty, string warningMessage)
        {
            if (HasFailedFatal) return false;

            float now = Time.time;
            if (cooldowns.TryGetValue(cooldownKey, out float nextAllowed) && now < nextAllowed)
            {
                return false;
            }
            cooldowns[cooldownKey] = now + cooldownSeconds;

            ViolationsCount++;
            Score = Mathf.Clamp(Score - 10, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            SafetyRating = Mathf.Clamp(SafetyRating - Mathf.Abs(safetyPenalty), 0f, 100f);

            ScoreChanged?.Invoke(Score);
            SafetyChanged?.Invoke(SafetyRating);
            Level10Audio.Instance?.PlayWarningBuzzer();
            FeedbackRaised?.Invoke(warningMessage, false);
            return true;
        }

        /// <summary>Marks a fatal rule violation or collision and triggers the Try Again modal.</summary>
        public void TriggerFatalFailure(string ruleExplanation, int scorePenalty = 35, float safetyPenalty = 30f)
        {
            if (HasFailedFatal) return;
            HasFailedFatal = true;

            ViolationsCount++;
            Score = Mathf.Clamp(Score - 10, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            SafetyRating = Mathf.Clamp(SafetyRating - Mathf.Abs(safetyPenalty), 0f, 100f);

            ScoreChanged?.Invoke(Score);
            SafetyChanged?.Invoke(SafetyRating);
            Level10Audio.Instance?.StopAllLoops();
            Level10Audio.Instance?.PlayWarningBuzzer();
            FatalRuleViolated?.Invoke(ruleExplanation);
        }

        public void EnsureUnifiedCompletionCeiling()
        {
            if (CompletedMissionsCount >= 6)
            {
                int expectedCeiling = Mathf.Clamp(TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore - (ViolationsCount * 10), 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
                if (Score != expectedCeiling)
                {
                    Score = expectedCeiling;
                    ScoreChanged?.Invoke(Score);
                }
            }
        }

        public int CalculateStarRating()
        {
            return TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(CompletedMissionsCount, 6);
        }
    }
}
