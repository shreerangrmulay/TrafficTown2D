using System;
using UnityEngine;
using TrafficTown2D.Level3;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// BoxCollider2D (Is Trigger) covering the painted green Two-Wheeler Advance Stop-Box (ASL).
    /// Verifies the motorcycle filters cleanly past the queued cars and stops inside the box
    /// before Junction 1 turns green. Also provides a non-penalizing guidance relay behind cars.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class AdvanceStopBoxZone : MonoBehaviour
    {
        [SerializeField] private Level3TrafficLight junction1Light;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private float greenReleaseDelay = 2.2f;

        private bool stopBoxCompleted;
        private bool greenTimerStarted;
        private float greenCountdown;
        private float guidanceCooldown;

        public bool StopBoxCompleted => stopBoxCompleted;
        public event Action AdvanceStopBoxSecured;

        public void Configure(Level3TrafficLight lightCtrl, LevelUIController uiCtrl, float releaseDelay = 2.2f)
        {
            junction1Light = lightCtrl;
            levelUI = uiCtrl;
            greenReleaseDelay = releaseDelay;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Update()
        {
            if (guidanceCooldown > 0f) guidanceCooldown -= Time.deltaTime;

            if (greenTimerStarted && junction1Light != null && junction1Light.CurrentState != SignalState.Green)
            {
                greenCountdown -= Time.deltaTime;
                if (greenCountdown <= 0f)
                {
                    greenTimerStarted = false;
                    junction1Light.SetState(SignalState.Green);
                    ShowGuidance("GREEN SIGNAL! Proceed straight toward Junction 2.");
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (stopBoxCompleted) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (junction1Light == null || junction1Light.CurrentState == SignalState.Red || junction1Light.CurrentState == SignalState.Yellow)
            {
                if (Mathf.Abs(bike.ForwardSpeed) < 0.3f)
                {
                    stopBoxCompleted = true;
                    greenTimerStarted = true;
                    greenCountdown = greenReleaseDelay;
                    levelUI?.ReportSafeAction("Stopped cleanly inside the Two-Wheeler Advance Stop-Box! Wait for GREEN (+15 pts).", 15);
                    AdvanceStopBoxSecured?.Invoke();
                }
            }
        }

        /// <summary>Called by the behind-cars trigger if player stops behind queued cars on Red.</summary>
        public void HandleBehindQueueStay(BikeController bike)
        {
            if (bike == null || stopBoxCompleted) return;
            if (junction1Light != null && junction1Light.CurrentState == SignalState.Red)
            {
                if (Mathf.Abs(bike.ForwardSpeed) < 0.3f && guidanceCooldown <= 0f)
                {
                    guidanceCooldown = 4.2f;
                    ShowGuidance("Move forward into the green Two-Wheeler Stop-Box");
                }
            }
        }

        private static void ShowGuidance(string msg)
        {
            FeedbackController fb = FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
            if (fb != null) fb.Show(msg);
        }
    }

    /// <summary>
    /// Child trigger behind the primary car stop line that prompts the rider
    /// (without penalty) to advance into the green Two-Wheeler Stop-Box.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class BehindQueueGuidanceRelay : MonoBehaviour
    {
        [SerializeField] private AdvanceStopBoxZone owner;

        public void SetOwner(AdvanceStopBoxZone stopBoxZone) => owner = stopBoxZone;

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandleBehindQueueStay(bike);
        }
    }
}
