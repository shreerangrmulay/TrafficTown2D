using System;
using UnityEngine;

namespace TrafficTown2D.Level6
{
    /// <summary>
    /// Manages scoring, general safety score, route selection score, hazard avoidance,
    /// and final report metrics for Level 6 (Extreme Road Conditions).
    /// </summary>
    public class Level6SafetyManager : MonoBehaviour
    {
        public static Level6SafetyManager Instance { get; private set; }

        [Header("Scores")]
        private int totalScore = TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
        private float safetyScore = 100f;
        private float routeSafetyScore = 100f;

        [Header("Statistics")]
        private int collisionCount = 0;
        private int hazardsAvoided = 0;
        private int uTurnsCompleted = 0;
        private int safeActionsCount = 0;
        private int mistakesCount = 0;

        private float collisionCooldown = 0f;

        // Caps
        public float MaxSafetyCap => Mathf.Max(0f, 100f - (collisionCount * 25f));
        public int TotalScore => totalScore;
        public float SafetyScore => Mathf.Clamp(safetyScore, 0f, MaxSafetyCap);
        public float RouteSafetyScore => Mathf.Clamp(routeSafetyScore, 0f, 100f);
        public int CollisionCount => collisionCount;
        public int HazardsAvoided => hazardsAvoided;
        public int UTurnsCompleted => uTurnsCompleted;
        public int SafeActionsCount => safeActionsCount;
        public int MistakesCount => mistakesCount;

        // Events
        public event Action<int> ScoreChanged;
        public event Action<float> SafetyScoreChanged;
        public event Action<float> RouteSafetyChanged;
        public event Action<string> FeedbackTriggered;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (collisionCooldown > 0f)
            {
                collisionCooldown -= Time.deltaTime;
            }
        }

        public void AddScore(int delta)
        {
            int step = delta > 0 ? 10 : (delta < 0 ? -10 : 0);
            totalScore = Mathf.Clamp(totalScore + step, 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
            ScoreChanged?.Invoke(totalScore);
        }

        public void EnsureUnifiedCompletionCeiling(int completedMissions, int totalMissions)
        {
            if (completedMissions >= totalMissions)
            {
                int expectedCeiling = Mathf.Clamp(TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore - (mistakesCount * 10), 0, TrafficTown2D.Gameplay.ScoreManager.UnifiedMaxScore);
                if (totalScore < expectedCeiling)
                {
                    totalScore = expectedCeiling;
                    ScoreChanged?.Invoke(totalScore);
                }
            }
        }

        public void RegisterSafeAction(int scoreBonus, string description)
        {
            AddScore(scoreBonus);
            safeActionsCount++;
            // Gradual safe driving recovery capped by collisions
            safetyScore = Mathf.Min(MaxSafetyCap, safetyScore + 1f);
            SafetyScoreChanged?.Invoke(SafetyScore);
            if (!string.IsNullOrEmpty(description))
            {
                FeedbackTriggered?.Invoke($"[+] {description} (+{scoreBonus} pts)");
            }
        }

        public void RegisterHazardAvoided(string hazardName)
        {
            hazardsAvoided++;
            AddScore(25);
            routeSafetyScore = Mathf.Min(100f, routeSafetyScore + 5f);
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
            FeedbackTriggered?.Invoke($"[SAFE] Hazard bypassed: {hazardName} safely navigated! (+25 pts)");
        }

        public void RegisterUTurnCompleted(bool clean)
        {
            uTurnsCompleted++;
            if (clean)
            {
                routeSafetyScore = Mathf.Min(100f, routeSafetyScore + 10f);
            }
            else
            {
                routeSafetyScore = Mathf.Max(0f, routeSafetyScore - 5f);
            }
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
        }

        public void RegisterWrongWay(string reason)
        {
            mistakesCount++;
            routeSafetyScore = Mathf.Max(0f, routeSafetyScore - 15f);
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
            safetyScore = Mathf.Max(0f, safetyScore - 10f);
            SafetyScoreChanged?.Invoke(SafetyScore);
            AddScore(-10);
            FeedbackTriggered?.Invoke($"[!] {reason} (-10 pts)");
        }

        public void RegisterMinorInfraction(string reason)
        {
            mistakesCount++;
            safetyScore = Mathf.Max(0f, safetyScore - 5f);
            SafetyScoreChanged?.Invoke(SafetyScore);
            AddScore(-10);
            FeedbackTriggered?.Invoke($"[!] {reason} (-10 pts)");
        }

        public void RegisterHazardMistake(string reason)
        {
            mistakesCount++;
            safetyScore = Mathf.Max(0f, safetyScore - 15f);
            routeSafetyScore = Mathf.Max(0f, routeSafetyScore - 12f);
            SafetyScoreChanged?.Invoke(SafetyScore);
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
            AddScore(-15);
            FeedbackTriggered?.Invoke($"[!] {reason} (-15 pts)");
        }

        public void RegisterMinorHazardContact(string reason)
        {
            mistakesCount++;
            safetyScore = Mathf.Max(0f, safetyScore - 6f);
            SafetyScoreChanged?.Invoke(SafetyScore);
            AddScore(-10);
            FeedbackTriggered?.Invoke($"[!] {reason} (-10 pts)");
        }

        private float offRoadAccTimer = 0f;
        private float wrongLaneAccTimer = 0f;
        private float noHazardLightsAccTimer = 0f;

        public void RegisterOffRoadTick(float dt)
        {
            offRoadAccTimer += dt;
            if (offRoadAccTimer >= 1.2f)
            {
                offRoadAccTimer = 0f;
                mistakesCount++;
                safetyScore = Mathf.Max(0f, safetyScore - 4f);
                SafetyScoreChanged?.Invoke(SafetyScore);
                AddScore(-5);
                FeedbackTriggered?.Invoke("[!] OFF-ROAD! Steered off marked roadway onto grass. (-5 pts)");
                CheckSafetyFail("Safety Rating dropped to 0% from driving off-road!");
            }
        }

        public void RegisterWrongLaneTick(float dt)
        {
            wrongLaneAccTimer += dt;
            if (wrongLaneAccTimer >= 2.5f)
            {
                wrongLaneAccTimer = 0f;
                mistakesCount++;
                safetyScore = Mathf.Max(0f, safetyScore - 5f);
                routeSafetyScore = Mathf.Max(0f, routeSafetyScore - 4f);
                SafetyScoreChanged?.Invoke(SafetyScore);
                RouteSafetyChanged?.Invoke(RouteSafetyScore);
                AddScore(-10);
                FeedbackTriggered?.Invoke("Wrong Lane! Keep to your designated lane. (-10 pts)");
                CheckSafetyFail("Safety Rating dropped to 0% from driving in the oncoming lane!");
            }
        }

        public void ResetWrongLaneTimer()
        {
            wrongLaneAccTimer = 2.25f; // Warn quickly when drifting across centerline, then 2.5s cooldown
        }

        public void RegisterHazardLightsActivated()
        {
            safeActionsCount++;
            AddScore(15);
            safetyScore = Mathf.Min(MaxSafetyCap, safetyScore + 5f);
            routeSafetyScore = Mathf.Min(100f, routeSafetyScore + 5f);
            SafetyScoreChanged?.Invoke(SafetyScore);
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
            FeedbackTriggered?.Invoke("[+] Hazard lights activated in low visibility! (+15 pts)");
        }

        public void RegisterNoHazardLightsInFogTick(float dt)
        {
            noHazardLightsAccTimer += dt;
            if (noHazardLightsAccTimer >= 5.0f)
            {
                noHazardLightsAccTimer = 0f;
                mistakesCount++;
                safetyScore = Mathf.Max(0f, safetyScore - 5f);
                SafetyScoreChanged?.Invoke(SafetyScore);
                AddScore(-10);
                FeedbackTriggered?.Invoke("[!] Low visibility! Press [H] to turn ON Hazard Lights! (-10 pts)");
                CheckSafetyFail("Safety Rating dropped to 0% from driving in low visibility without hazard lights!");
            }
        }

        public void ResetNoHazardLightsTimer()
        {
            noHazardLightsAccTimer = 0f;
        }

        public void RegisterSevereHazardImpact(string hazardType, float penalty)
        {
            mistakesCount++;
            safetyScore = Mathf.Max(0f, safetyScore - penalty);
            routeSafetyScore = Mathf.Max(0f, routeSafetyScore - (penalty * 0.8f));
            SafetyScoreChanged?.Invoke(SafetyScore);
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
            AddScore(-15);
            FeedbackTriggered?.Invoke($"[DANGER] Drove into severe {hazardType}!");
            CheckSafetyFail($"Safety Rating dropped to 0% after severe {hazardType} impact!");
        }

        public void RegisterTrafficCollision(string vehicleName, bool isHeadOn)
        {
            if (collisionCooldown > 0f) return;
            collisionCooldown = 1.6f;

            collisionCount++;
            mistakesCount++;
            AddScore(-40);

            safetyScore = Mathf.Clamp(safetyScore - 35f, 0f, MaxSafetyCap);
            routeSafetyScore = Mathf.Max(0f, routeSafetyScore - 20f);

            SafetyScoreChanged?.Invoke(SafetyScore);
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
            FeedbackTriggered?.Invoke($"[CRASH] Collided with {vehicleName}! (-40 pts, -35% Safety)");

            if (isHeadOn)
            {
                if (Level6MissionManager.Instance != null)
                {
                    Level6MissionManager.Instance.FailMission(
                        $"Severe head-on collision with {vehicleName}! Keep inside your left-hand lane and watch for oncoming traffic in extreme weather."
                    );
                }
                return;
            }

            CheckSafetyFail("Safety Rating dropped to 0% after vehicle collision! Maintain safe following distance and lane discipline.");
        }

        public void RegisterCollision(string obstacleName)
        {
            if (collisionCooldown > 0f) return;
            collisionCooldown = 2.0f;

            collisionCount++;
            mistakesCount++;
            AddScore(-40);

            // Collisions permanently reduce attainable safety
            safetyScore = Mathf.Clamp(safetyScore - 25f, 0f, MaxSafetyCap);
            routeSafetyScore = Mathf.Max(0f, routeSafetyScore - 15f);

            SafetyScoreChanged?.Invoke(SafetyScore);
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
            FeedbackTriggered?.Invoke($"[CRASH] Impact with {obstacleName}! Severe safety deduction.");

            CheckSafetyFail("Safety Rating dropped to 0%! Vehicle disabled by collisions.");
        }

        private void CheckSafetyFail(string reason)
        {
            if (safetyScore <= 0f && Level6MissionManager.Instance != null)
            {
                Level6MissionManager.Instance.FailMission(reason);
            }
        }

        public void TriggerGeneralFeedback(string message)
        {
            FeedbackTriggered?.Invoke(message);
        }

        public int CalculateStars()
        {
            return TrafficTown2D.Gameplay.ScoreManager.EvaluateStars(totalScore);
        }

        public void ResetMissionScores()
        {
            wrongLaneAccTimer = 0.7f;
            noHazardLightsAccTimer = 0f;
            offRoadAccTimer = 0f;
            if (safetyScore <= 0f)
            {
                safetyScore = 60f;
                SafetyScoreChanged?.Invoke(SafetyScore);
            }
        }

        public void ResetAllScores()
        {
            totalScore = TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
            safetyScore = 100f;
            routeSafetyScore = 100f;
            collisionCount = 0;
            hazardsAvoided = 0;
            uTurnsCompleted = 0;
            safeActionsCount = 0;
            mistakesCount = 0;
            collisionCooldown = 0f;
            offRoadAccTimer = 0f;
            wrongLaneAccTimer = 0.7f;
            noHazardLightsAccTimer = 0f;

            ScoreChanged?.Invoke(totalScore);
            SafetyScoreChanged?.Invoke(SafetyScore);
            RouteSafetyChanged?.Invoke(RouteSafetyScore);
        }
    }
}
