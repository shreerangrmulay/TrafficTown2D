using System;
using UnityEngine;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level14
{
    public enum BlindZoneKind
    {
        LeftSide,
        RightSide,
        RearTailgate,
        FrontBumper,
        LeftUndertakePass
    }

    /// <summary>
    /// Attached to heavy trucks & buses in Level 14.
    /// Monitors four visual No-Zone blind spots (Left, Right, Rear, Front) plus illegal Left-Side Undertaking.
    /// Shows warning at > 2.0s dwell time and logs Blind-Spot Lingering violation at > 3.5s.
    /// </summary>
    public class HeavyVehicleBlindSpot : MonoBehaviour
    {
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private float warnSeconds = 2.0f;
        [SerializeField] private float violationSeconds = 3.5f;
        [SerializeField] private float violationCooldown = 4.0f;
        [SerializeField] private bool isStage5OvertakeTarget;

        private float dwellTimer;
        private int activeZoneOverlapCount;
        private float lingerCooldown;
        private float undertakeCooldown;
        private bool warningActive;
        private bool warnedThisDwell;
        private bool overtakeRightStarted;
        private bool overtakeRightSignaled;
        private bool overtakeRightCompleted;

        public bool HasCommittedViolation { get; private set; }
        public bool RightOvertakeCompleted => overtakeRightCompleted;

        public event Action<bool, string> BlindSpotWarningChanged;
        public event Action RightOvertakeSafelyCompleted;

        public void Configure(LevelUIController uiCtrl, bool stage5Target = false)
        {
            levelUI = uiCtrl;
            isStage5OvertakeTarget = stage5Target;
        }

        private void Update()
        {
            if (Time.timeScale <= 0.01f) return;
            if (lingerCooldown > 0f) lingerCooldown -= Time.deltaTime;
            if (undertakeCooldown > 0f) undertakeCooldown -= Time.deltaTime;

            if (activeZoneOverlapCount > 0)
            {
                dwellTimer += Time.deltaTime;
                if (dwellTimer > warnSeconds && !warningActive)
                {
                    warningActive = true;
                    BlindSpotWarningChanged?.Invoke(true, "EXIT TRUCK BLIND SPOT!");
                    if (!warnedThisDwell)
                    {
                        warnedThisDwell = true;
                        FeedbackController fb = FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
                        if (fb != null) fb.Show("Exit Truck Blind Spot!");
                    }
                }
                if (dwellTimer > violationSeconds && lingerCooldown <= 0f)
                {
                    lingerCooldown = violationCooldown;
                    HasCommittedViolation = true;
                    levelUI?.ReportRuleViolation(
                        "Blind-Spot Lingering! Never linger inside a truck or bus No-Zone (> 3.5s)! (-20 pts)",
                        20);
                }
            }
            else
            {
                if (dwellTimer > 0f) dwellTimer = Mathf.Max(0f, dwellTimer - Time.deltaTime * 2.5f);
                if (warningActive && dwellTimer <= 0.1f)
                {
                    warningActive = false;
                    warnedThisDwell = false;
                    BlindSpotWarningChanged?.Invoke(false, "");
                }
            }

            if (isStage5OvertakeTarget && !overtakeRightCompleted)
            {
                TrackStage5RightOvertake();
            }
        }

        private void TrackStage5RightOvertake()
        {
            BikeController bike = FindAnyObjectByType<BikeController>();
            if (bike == null) return;

            float by = bike.transform.position.y;
            float bx = bike.transform.position.x;
            float ty = transform.position.y;
            float centerX = Level14RoadMath.RoadCenterX(by);

            // Detect pulling out right to pass on the broken-line straightaway (Y >= 155)
            if (by >= 155f && Mathf.Abs(by - ty) < 8f && bx > centerX + 0.35f)
            {
                if (!overtakeRightStarted)
                {
                    overtakeRightStarted = true;
                    overtakeRightSignaled = bike.RightSignalActive;
                    if (!overtakeRightSignaled)
                    {
                        levelUI?.ReportRuleViolation(
                            "Overtake Signal Missing: Activate RIGHT indicator [E/X] before overtaking the truck! (-15 pts)",
                            15);
                    }
                }
            }

            // Detect cleanly completing overtake ahead of truck and returning left into cruising lane
            if (overtakeRightStarted && by > ty + 4.4f && bx < centerX - 0.35f)
            {
                overtakeRightCompleted = true;
                if (overtakeRightSignaled)
                {
                    levelUI?.ReportSafeAction(
                        "Clean Right-Side Overtake! Signal LEFT [Q/Z] and park in the Rest Bay (+20 pts).",
                        20);
                }
                RightOvertakeSafelyCompleted?.Invoke();
            }
        }

        public void HandleZoneEnter(BlindZoneKind kind, BikeController bike)
        {
            if (bike == null) return;

            if (kind == BlindZoneKind.LeftUndertakePass)
            {
                if (undertakeCooldown <= 0f && Mathf.Abs(bike.ForwardSpeed) >= 0.35f)
                {
                    undertakeCooldown = 4.0f;
                    HasCommittedViolation = true;
                    levelUI?.ReportRuleViolation(
                        "Illegal Left-Side Overtaking! Heavy vehicles turning left cannot see riders beside their left rear wheels! (-25 pts)",
                        25);
                }
                return;
            }

            activeZoneOverlapCount++;
        }

        public void HandleZoneExit(BlindZoneKind kind, BikeController bike)
        {
            if (bike == null || kind == BlindZoneKind.LeftUndertakePass) return;
            activeZoneOverlapCount = Mathf.Max(0, activeZoneOverlapCount - 1);
        }
    }

    /// <summary>Child trigger attached to each blind-spot overlay or LeftUndertakeZone on heavy vehicles.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class HeavyBlindZoneRelay : MonoBehaviour
    {
        [SerializeField] private HeavyVehicleBlindSpot owner;
        [SerializeField] private BlindZoneKind zoneKind;

        public void Configure(HeavyVehicleBlindSpot blindSpotOwner, BlindZoneKind kind)
        {
            owner = blindSpotOwner;
            zoneKind = kind;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandleZoneEnter(zoneKind, bike);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            BikeController bike = other.GetComponent<BikeController>();
            if (bike != null && owner != null) owner.HandleZoneExit(zoneKind, bike);
        }
    }
}
