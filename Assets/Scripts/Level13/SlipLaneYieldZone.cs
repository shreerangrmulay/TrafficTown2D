using System;
using UnityEngine;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// Coordinates all Free-Left Slip Lane and Give Way safety checks in Level 13:
    /// 1) Verifies Left Indicator [Q/Z] on slip-lane entry (Unsignaled Turn check).
    /// 2) Verifies stopping (speed < 0.3) for pedestrians on the slip-lane zebra crosswalk.
    /// 3) Verifies yielding at the Give Way inverted triangle before merging into cross-street traffic.
    /// </summary>
    public class SlipLaneYieldZone : MonoBehaviour
    {
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private Level13SlipPedestrian[] pedestrians;
        [SerializeField] private Vector2 giveWayConflictCenter = new Vector2(-11.5f, 122.5f);
        [SerializeField] private Vector2 giveWayConflictSize = new Vector2(18f, 4.4f);

        private bool entryChecked;
        private bool crosswalkYielded;
        private bool giveWayMerged;
        private float entryCooldown;
        private float pedViolationCooldown;
        private float giveWayViolationCooldown;
        private float yieldHintCooldown;

        public bool CrosswalkYieldCleared => crosswalkYielded;
        public bool GiveWayMergeCleared => giveWayMerged;

        public event Action SlipPedestrianYielded;
        public event Action GiveWayMergedSafely;
        public event Action<bool, string> WarningBannerChanged;

        public void Configure(
            LevelUIController uiCtrl,
            Level13SlipPedestrian[] pedList,
            Vector2 conflictCenter,
            Vector2 conflictSize)
        {
            levelUI = uiCtrl;
            pedestrians = pedList;
            giveWayConflictCenter = conflictCenter;
            giveWayConflictSize = conflictSize;
        }

        private void Update()
        {
            if (entryCooldown > 0f) entryCooldown -= Time.deltaTime;
            if (pedViolationCooldown > 0f) pedViolationCooldown -= Time.deltaTime;
            if (giveWayViolationCooldown > 0f) giveWayViolationCooldown -= Time.deltaTime;
            if (yieldHintCooldown > 0f) yieldHintCooldown -= Time.deltaTime;

            bool pedBlocking = IsAnyPedestrianBlocking();
            WarningBannerChanged?.Invoke(pedBlocking, pedBlocking ? "PEDESTRIAN ON SLIP-LANE CROSSWALK — STOP & YIELD!" : "");
        }

        public void HandleSlipEntry(BikeController bike)
        {
            if (bike == null || entryChecked || entryCooldown > 0f) return;
            entryChecked = true;
            entryCooldown = 2.0f;

            if (!bike.LeftSignalActive)
            {
                levelUI?.ReportRuleViolation(
                    "Unsignaled Turn! Activate LEFT indicator [Q/Z] before entering the Free-Left Slip Lane! (-15 pts)",
                    15);
            }
            else
            {
                levelUI?.ReportSafeAction(
                    "Left Signal Verified! Slow down and watch for pedestrians on the slip-lane crosswalk (+10 pts).",
                    10);
            }
        }

        public void HandleSlipCrosswalkStay(BikeController bike)
        {
            if (bike == null) return;

            bool pedBlocking = IsAnyPedestrianBlocking();
            bool stopped = Mathf.Abs(bike.ForwardSpeed) < 0.3f;

            if (pedBlocking)
            {
                if (stopped && !crosswalkYielded)
                {
                    crosswalkYielded = true;
                    levelUI?.ReportSafeAction(
                        "Safe Pedestrian Yield! Wait for the pedestrian to clear the slip-lane crosswalk (+15 pts).",
                        15);
                    SlipPedestrianYielded?.Invoke();
                }
                else if (!stopped && !crosswalkYielded && pedViolationCooldown <= 0f)
                {
                    pedViolationCooldown = 3.0f;
                    levelUI?.ReportRuleViolation(
                        "Failure to Yield to Pedestrian! Come to a full stop before the slip-lane crosswalk! (-25 pts)",
                        25);
                }
            }
            else if (!crosswalkYielded)
            {
                // Crosswalk is completely clear
                crosswalkYielded = true;
                SlipPedestrianYielded?.Invoke();
            }
        }

        public void HandleGiveWayWaitStay(BikeController bike)
        {
            if (bike == null || giveWayMerged) return;
            if (IsCrossStreetVehicleInConflictZone() && Mathf.Abs(bike.ForwardSpeed) < 0.3f && yieldHintCooldown <= 0f)
            {
                yieldHintCooldown = 3.5f;
                FeedbackController fb = FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
                if (fb != null) fb.Show("GIVE WAY: Wait for oncoming cross-street traffic to pass before merging!");
            }
        }

        public void HandleGiveWayMergeEnter(BikeController bike)
        {
            if (bike == null || giveWayMerged || giveWayViolationCooldown > 0f) return;

            if (IsCrossStreetVehicleInConflictZone())
            {
                giveWayViolationCooldown = 3.0f;
                levelUI?.ReportRuleViolation(
                    "Failure to Give Way! Yield to oncoming cross-street traffic before merging! (-20 pts)",
                    20);
                return;
            }

            giveWayMerged = true;
            levelUI?.ReportSafeAction(
                "Clean Give Way Merge! Follow the arrows & signal RIGHT [E/X] into the Finish Bay (+15 pts).",
                15);
            GiveWayMergedSafely?.Invoke();
        }

        private bool IsAnyPedestrianBlocking()
        {
            if (pedestrians == null) return false;
            for (int i = 0; i < pedestrians.Length; i++)
            {
                if (pedestrians[i] != null && pedestrians[i].IsBlockingCrosswalk)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsCrossStreetVehicleInConflictZone()
        {
            Level13JunctionVehicle[] vehicles = FindObjectsByType<Level13JunctionVehicle>(FindObjectsSortMode.None);
            float halfW = giveWayConflictSize.x * 0.5f;
            float halfH = giveWayConflictSize.y * 0.5f;

            for (int i = 0; i < vehicles.Length; i++)
            {
                if (vehicles[i] == null || !vehicles[i].IsCrossStreetVehicle) continue;
                Vector3 p = vehicles[i].transform.position;
                if (Mathf.Abs(p.x - giveWayConflictCenter.x) <= halfW &&
                    Mathf.Abs(p.y - giveWayConflictCenter.y) <= halfH)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public enum SlipRelayKind
    {
        SlipEntrySignal,
        PedestrianCrosswalkYield,
        GiveWayWaitZone,
        GiveWayMergeLine
    }

    /// <summary>
    /// Child BoxCollider2D trigger forwarding specific slip-lane sub-zone events to SlipLaneYieldZone.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class SlipLaneRelayTrigger : MonoBehaviour
    {
        [SerializeField] private SlipLaneYieldZone owner;
        [SerializeField] private SlipRelayKind kind;

        public void Configure(SlipLaneYieldZone zone, SlipRelayKind relayKind)
        {
            owner = zone;
            kind = relayKind;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (owner == null) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (kind == SlipRelayKind.SlipEntrySignal) owner.HandleSlipEntry(bike);
            else if (kind == SlipRelayKind.GiveWayMergeLine) owner.HandleGiveWayMergeEnter(bike);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (owner == null) return;
            BikeController bike = other.GetComponent<BikeController>();
            if (bike == null) return;

            if (kind == SlipRelayKind.PedestrianCrosswalkYield) owner.HandleSlipCrosswalkStay(bike);
            else if (kind == SlipRelayKind.GiveWayWaitZone) owner.HandleGiveWayWaitStay(bike);
        }
    }
}
