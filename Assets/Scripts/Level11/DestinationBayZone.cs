using System;
using UnityEngine;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Destination Curbside Parking Bay trigger for Stage 4.
    /// Verifies Left Indicator [Q/Z] before entering the bay and completes the level
    /// when the motorcycle comes to a full stop (speed < 0.3) inside the bounds.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class DestinationBayZone : MonoBehaviour
    {
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private bool isRightSideBay;
        private bool entryChecked;
        private bool completed;

        public bool Completed => completed;
        public event Action DestinationParked;

        public void Configure(LevelUIController uiCtrl, bool rightSideBay = false)
        {
            levelUI = uiCtrl;
            isRightSideBay = rightSideBay;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (completed) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (!entryChecked)
            {
                entryChecked = true;
                bool correctSignal = isRightSideBay ? bike.RightSignalActive : bike.LeftSignalActive;
                if (!correctSignal)
                {
                    string sigLabel = isRightSideBay ? "RIGHT indicator [E/X]" : "LEFT indicator [Q/Z]";
                    levelUI?.ReportRuleViolation(
                        $"Indicator Violation: Activate {sigLabel} before pulling into the curbside parking bay! (-15 pts)",
                        15);
                }
                else
                {
                    string dirName = isRightSideBay ? "Right" : "Left";
                    levelUI?.ReportSafeAction($"Good {dirName} Indicator! Bring the bike to a full stop inside the bay (+10 pts).", 10);
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (completed) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (Mathf.Abs(bike.ForwardSpeed) < 0.3f)
            {
                completed = true;
                bike.StopImmediate();
                bike.SetControlEnabled(false);
                bike.CancelSignals();
                DestinationParked?.Invoke();
            }
        }
    }
}
