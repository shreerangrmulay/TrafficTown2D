using System;
using System.Collections.Generic;
using UnityEngine;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level12
{
    /// <summary>
     /// Thin BoxCollider2D lane-divider trigger enforcing Level 12 lane discipline:
    /// - Solid white lines prohibit crossing/lane-splitting at all times.
    /// - Dashed lines require matching L/R indicator held >= 0.8s prior to crossing and <= 2 changes in 6s.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class LaneDividerTrigger : MonoBehaviour
    {
        [Header("Divider Configuration")]
        public bool isSolidLine;
        public int laneIndexFrom = 1;
        public int laneIndexTo = 2;

        [SerializeField] private float requiredIndicatorSeconds = 0.8f;
        [SerializeField] private float zigZagWindowSeconds = 6.0f;
        [SerializeField] private int maxChangesInWindow = 2;
        [SerializeField] private float perDividerCooldown = 1.6f;

        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private Level12DisciplineTracker tracker;

        private float lastPenaltyTime = -10f;
        private float entrySideX;
        private bool trackingCross;

        public event Action SolidLineViolated;
        public event Action UnsignaledChangeViolated;
        public event Action ZigZagViolated;
        public event Action ValidLaneChangeLogged;

        public void Configure(bool solid, int fromLane, int toLane, LevelUIController uiCtrl, Level12DisciplineTracker disciplineTracker)
        {
            isSolidLine = solid;
            laneIndexFrom = fromLane;
            laneIndexTo = toLane;
            levelUI = uiCtrl;
            tracker = disciplineTracker;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (isSolidLine)
            {
                ReportSolidLinePenalty();
                return;
            }

            entrySideX = Mathf.Sign(bike.transform.position.x - transform.position.x);
            if (Mathf.Approximately(entrySideX, 0f)) entrySideX = -1f;
            trackingCross = true;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!isSolidLine) return;
            if (other.GetComponent<BikeController>() != null)
            {
                ReportSolidLinePenalty();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (isSolidLine || !trackingCross) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            trackingCross = false;
            float deltaX = bike.transform.position.x - transform.position.x;
            if (Mathf.Abs(deltaX) < 0.16f) return;

            float exitSideX = Mathf.Sign(deltaX);
            if (Mathf.Approximately(exitSideX, entrySideX))
            {
                return; // Dipped onto line without actually changing lanes
            }

            if (Time.time - lastPenaltyTime < perDividerCooldown) return;
            if (tracker != null && !tracker.TryConsumeGlobalCrossingDebounce(0.55f)) return;

            bool movingRight = exitSideX > entrySideX; // Lane 1 -> 2 or Lane 2 -> 3
            float held = tracker != null
                ? (movingRight ? tracker.RightSignalHeldSeconds : tracker.LeftSignalHeldSeconds)
                : 0f;
            bool signalOn = movingRight ? bike.RightSignalActive : bike.LeftSignalActive;

            if (!signalOn || held < requiredIndicatorSeconds)
            {
                lastPenaltyTime = Time.time;
                tracker?.MarkViolation(isZigZag: false);
                string dirName = movingRight ? "RIGHT [E/X]" : "LEFT [Q/Z]";
                levelUI?.ReportRuleViolation(
                    $"Unsignaled Lane Change! Hold {dirName} indicator for {requiredIndicatorSeconds:0.0}s before changing lanes. (-15 pts)",
                    15);
                UnsignaledChangeViolated?.Invoke();
                return;
            }

            ValidLaneChangeLogged?.Invoke();
            if (tracker != null && tracker.RegisterLaneChangeAndCheckZigZag(zigZagWindowSeconds, maxChangesInWindow))
            {
                lastPenaltyTime = Time.time;
                levelUI?.ReportRuleViolation(
                    "Rash Riding / Zig-Zagging! More than 2 lane changes within 6 seconds is prohibited. (-25 pts)",
                    25);
                ZigZagViolated?.Invoke();
            }
            else
            {
                levelUI?.ReportSafeAction($"Clean Signaled Lane Change (Lane {(movingRight ? laneIndexTo : laneIndexFrom)}).", 5);
            }
        }

        private void ReportSolidLinePenalty()
        {
            if (Time.time - lastPenaltyTime < perDividerCooldown) return;
            lastPenaltyTime = Time.time;
            tracker?.MarkViolation(isZigZag: false);
            levelUI?.ReportRuleViolation(
                "Solid Line / Illegal Lane-Splitting Violation! Stay inside your lane near the junction! (-25 pts)",
                25);
            SolidLineViolated?.Invoke();
        }
    }
}
