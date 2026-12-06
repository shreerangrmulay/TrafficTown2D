using System;
using UnityEngine;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Detects pulling out of the starting parking bay into moving traffic without Right Indicator,
    /// and manages stopping inside the curbside Pillion Pickup Zone to board the passenger.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class PillionPickupZone : MonoBehaviour
    {
        public enum ZoneRole
        {
            StartingBayExit,
            PillionPickupBay
        }

        [SerializeField] private ZoneRole role = ZoneRole.PillionPickupBay;
        [SerializeField] private BikeHelmetController helmetController;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private GameObject waitingPillionNpc;

        private bool exitChecked;
        private bool pickupCompleted;
        private bool warnedMoveWithoutPickup;

        public bool ExitChecked => exitChecked;
        public bool PickupCompleted => pickupCompleted;

        public event Action StartingBayExitedCleanly;
        public event Action PillionBoarded;

        public void Configure(
            ZoneRole zoneRole,
            BikeHelmetController helmetCtrl,
            LevelUIController uiCtrl,
            GameObject waitingNpc = null)
        {
            role = zoneRole;
            helmetController = helmetCtrl;
            levelUI = uiCtrl;
            waitingPillionNpc = waitingNpc;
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

            if (role == ZoneRole.StartingBayExit && !exitChecked)
            {
                exitChecked = true;
                if (!bike.RightSignalActive)
                {
                    levelUI?.ReportRuleViolation(
                        "Indicator Violation: Activate RIGHT indicator [E/X] before pulling out of the parking bay! (-15 pts)",
                        15);
                }
                else
                {
                    levelUI?.ReportSafeAction("Good Right Indicator! Merge smoothly toward the Pillion Pickup Bay (+10 pts).", 10);
                    StartingBayExitedCleanly?.Invoke();
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (role != ZoneRole.PillionPickupBay || pickupCompleted) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (Mathf.Abs(bike.ForwardSpeed) < 0.5f)
            {
                pickupCompleted = true;
                if (waitingPillionNpc != null) waitingPillionNpc.SetActive(false);

                if (helmetController == null) helmetController = bike.GetComponent<BikeHelmetController>();
                helmetController?.BoardPillionPassenger();

                levelUI?.ReportSafeAction("Pillion passenger boarded! Press H to equip Pillion Helmet.", 10);
                PillionBoarded?.Invoke();
            }
            else if (!warnedMoveWithoutPickup)
            {
                warnedMoveWithoutPickup = true;
                levelUI?.ReportSafeAction("Stop inside the Pillion Pickup Bay (speed < 0.5) to pick up passenger!", 0);
            }
        }
    }
}
