using System;
using UnityEngine;
using TrafficTown2D.Level3;
using TrafficTown2D.Player;

namespace TrafficTown2D.Level8
{
    public enum OvertakeSafetyState
    {
        SafeToOvertake,   // Green: Permitted section, gap is clear, good visibility
        Wait,             // Amber: Oncoming traffic approaching or waiting for clear gap
        Prohibited        // Red: Solid line, blind bend, pedestrian crossing, or extreme risk
    }

    public enum RoadZoneType
    {
        PermittedDashed,
        SolidLineProhibited,
        BlindBend,
        PedestrianCrossing,
        Intersection
    }

    public enum OvertakePhase
    {
        Following,            // Phase 1: Stay in left lane behind lead vehicle at safe distance
        CanOvertake,          // Phase 2: Permitted dashed center line, oncoming car clear
        OvertakingInLeftLane, // Phase 3: Signaled Right [E], moved to right passing lane (x > 0.2f), passing vehicle, no left shoulder passing
        ReturningToRightLane  // Phase 4: Signaled Left [Q], smoothly merge back into left lane (x <= 0.2f) ahead of lead vehicle (+30 pts)
    }

    /// <summary>
    /// Evaluates real-time road conditions, overtaking restrictions, following distance,
    /// oncoming traffic gaps, and safe lane return clearances for Level 8.
    /// Manages the 4-phase overtaking state machine.
    /// </summary>
    public class OvertakeSafetyEvaluator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Level3PlayerCar playerCar;
        [SerializeField] private CarIndicatorController indicatorController;

        [Header("Active Vehicles")]
        [SerializeField] private Transform currentLeadVehicle;
        [SerializeField] private Transform currentOncomingVehicle;

        [Header("Zone Boundaries (Y Coordinates)")]
        [SerializeField] private float zone1End = 55f;   // Permitted dashed line
        [SerializeField] private float zone2End = 115f;  // Solid line prohibited (initial 6s in M2)
        [SerializeField] private float zone3End = 180f;  // Blind bend & hill crest
        [SerializeField] private float zone4End = 235f;  // Pedestrian crossing & intersection

        [Header("Safety Thresholds")]
        [SerializeField] private float minFollowingDistance = 3.2f;
        [SerializeField] private float minOncomingDistanceSafe = 34f;
        [SerializeField] private float minTimeToCloseSafe = 5.2f;
        [SerializeField] private float minReturnClearance = 2.6f;

        // Dynamic State
        private OvertakeSafetyState currentState = OvertakeSafetyState.SafeToOvertake;
        private RoadZoneType currentZone = RoadZoneType.PermittedDashed;
        private OvertakePhase currentPhase = OvertakePhase.Following;
        private string statusReason = "Road Clear — Permitted to Overtake";
        private float distanceToLead = 999f;
        private float distanceToOncoming = 999f;
        private float closingSpeed = 0f;
        private bool wasInPassingLane = false;
        private bool wasFollowingTooClose = false;
        private float tailgatingTimer = 0f;
        private float zoneTime = 0f;
        private RoadZoneType lastZone = RoadZoneType.PermittedDashed;
        private float shoulderViolationCooldown = 0f;

        // Public Accessors
        public OvertakeSafetyState CurrentState => currentState;
        public RoadZoneType CurrentZone => currentZone;
        public OvertakePhase CurrentPhase => currentPhase;
        public string StatusReason => statusReason;
        public float DistanceToLead => distanceToLead;
        public float DistanceToOncoming => distanceToOncoming;
        public bool IsPlayerInPassingLane => playerCar != null && playerCar.transform.position.x > 0.2f;
        public bool IsPlayerInRightLane => playerCar != null && playerCar.transform.position.x <= 0.2f && playerCar.transform.position.x >= -2.8f;
        public bool IsPlayerOnRightShoulder => playerCar != null && playerCar.transform.position.x < -2.8f;
        public bool IsFollowingDistanceSafe => distanceToLead >= minFollowingDistance || !IsPlayerInRightLane;

        // Events
        public event Action<OvertakeSafetyState, string> SafetyStateChanged;
        public event Action<string> UnsafeActionDetected;
        public event Action<string> SafeActionCompleted;
        public event Action<OvertakePhase> PhaseChanged;

        public void BindPlayer(Level3PlayerCar car)
        {
            playerCar = car;
            if (playerCar != null)
            {
                indicatorController = playerCar.GetComponent<CarIndicatorController>();
            }
        }

        public void SetActiveVehicles(Transform lead, Transform oncoming)
        {
            currentLeadVehicle = lead;
            currentOncomingVehicle = oncoming;
            ResetEvaluatorState();
        }

        public void ResetEvaluatorState()
        {
            zoneTime = 0f;
            tailgatingTimer = 0f;
            shoulderViolationCooldown = 0f;
            wasInPassingLane = false;
            wasFollowingTooClose = false;
            currentPhase = OvertakePhase.Following;
            distanceToLead = 999f;
            distanceToOncoming = 999f;
            closingSpeed = 0f;
        }

        private void Update()
        {
            if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<Level3PlayerCar>();
                if (playerCar != null && indicatorController == null)
                    indicatorController = playerCar.GetComponent<CarIndicatorController>();
                if (playerCar == null) return;
            }

            zoneTime += Time.deltaTime;
            if (shoulderViolationCooldown > 0f) shoulderViolationCooldown -= Time.deltaTime;

            UpdateZone();
            UpdateDistanceCalculations();
            EvaluateSafetyConditions();
            MonitorRightShoulderViolation();
            MonitorLaneTransitions();
            MonitorFollowingDistance();
            UpdateStateMachinePhase();
        }

        private void UpdateZone()
        {
            float y = playerCar.transform.position.y;
            RoadZoneType newZone = RoadZoneType.PermittedDashed;

            if (y < zone1End)
            {
                newZone = RoadZoneType.PermittedDashed;
            }
            else if (y < zone2End)
            {
                // In Mission 2, give 6.5s in waiting zone before opening dashed passing zone
                if (zoneTime < 6.5f && distanceToOncoming < 45f)
                {
                    newZone = RoadZoneType.SolidLineProhibited;
                }
                else
                {
                    newZone = RoadZoneType.PermittedDashed; // Open passing zone after tight oncoming car passes
                }
            }
            else if (y < zone3End)
            {
                newZone = RoadZoneType.BlindBend;
            }
            else if (y < zone4End)
            {
                newZone = RoadZoneType.PedestrianCrossing;
            }
            else
            {
                newZone = RoadZoneType.PermittedDashed;
            }

            if (newZone != lastZone)
            {
                lastZone = newZone;
                zoneTime = 0f;
            }
            currentZone = newZone;
        }

        private void UpdateDistanceCalculations()
        {
            float playerY = playerCar.transform.position.y;

            // 1. Distance to Lead Vehicle
            if (currentLeadVehicle != null && currentLeadVehicle.gameObject.activeInHierarchy)
            {
                float leadY = currentLeadVehicle.position.y;
                distanceToLead = (leadY > playerY) ? (leadY - playerY) : 999f;
            }
            else
            {
                distanceToLead = 999f;
            }

            // 2. Distance to Oncoming Vehicle
            if (currentOncomingVehicle != null && currentOncomingVehicle.gameObject.activeInHierarchy)
            {
                float oncomingY = currentOncomingVehicle.position.y;
                if (oncomingY > playerY - 3f)
                {
                    distanceToOncoming = oncomingY - playerY;

                    float pSpeed = playerCar.ForwardSpeed;
                    float oSpeed = 5.0f; // Average oncoming speed
                    var oncomingComp = currentOncomingVehicle.GetComponent<Level3TopDownVehicle>();
                    if (oncomingComp != null) oSpeed = oncomingComp.Speed;

                    closingSpeed = Mathf.Max(1f, pSpeed + oSpeed);
                }
                else
                {
                    distanceToOncoming = 999f;
                    closingSpeed = 0f;
                }
            }
            else
            {
                distanceToOncoming = 999f;
                closingSpeed = 0f;
            }
        }

        private void EvaluateSafetyConditions()
        {
            OvertakeSafetyState newState = OvertakeSafetyState.SafeToOvertake;
            string newReason = "Path Clear — Permitted to Overtake";

            // 1. Prohibited by Road Markings or Infrastructure
            if (currentZone == RoadZoneType.SolidLineProhibited)
            {
                newState = OvertakeSafetyState.Prohibited;
                newReason = "NO OVERTAKING — Solid Line Restriction";
            }
            else if (currentZone == RoadZoneType.BlindBend)
            {
                newState = OvertakeSafetyState.Prohibited;
                newReason = "NO OVERTAKING — Blind Bend / Low Visibility";
            }
            else if (currentZone == RoadZoneType.PedestrianCrossing)
            {
                newState = OvertakeSafetyState.Prohibited;
                newReason = "NO OVERTAKING — Pedestrian Crossing Zone";
            }
            else
            {
                // 2. Permitted Section: Check Oncoming Traffic Gap
                if (distanceToOncoming < 900f)
                {
                    float timeToClose = (closingSpeed > 0.1f) ? (distanceToOncoming / closingSpeed) : 99f;

                    if (distanceToOncoming < 16f || timeToClose < 3.2f)
                    {
                        newState = OvertakeSafetyState.Prohibited;
                        newReason = $"DANGER — Oncoming Car Imminent ({distanceToOncoming:F0}m)";
                    }
                    else if (distanceToOncoming < minOncomingDistanceSafe || timeToClose < minTimeToCloseSafe)
                    {
                        newState = OvertakeSafetyState.Wait;
                        newReason = $"WAIT FOR GAP — Oncoming Traffic Close ({distanceToOncoming:F0}m)";
                    }
                    else
                    {
                        newState = OvertakeSafetyState.SafeToOvertake;
                        newReason = "SAFE TO OVERTAKE — Sufficient Gap Ahead";
                    }
                }
                else
                {
                    newState = OvertakeSafetyState.SafeToOvertake;
                    newReason = "SAFE TO OVERTAKE — Road Clear Ahead";
                }
            }

            if (newState != currentState || newReason != statusReason)
            {
                currentState = newState;
                statusReason = newReason;
                SafetyStateChanged?.Invoke(currentState, statusReason);
            }
        }

        private void MonitorRightShoulderViolation()
        {
            // Indian LHT: Strictly forbid undertaking on the left shoulder (x < -2.8f)
            if (IsPlayerOnRightShoulder && shoulderViolationCooldown <= 0f)
            {
                shoulderViolationCooldown = 2.5f;
                UnsafeActionDetected?.Invoke("ILLEGAL PASS! Never overtake on the left shoulder!");
            }
        }

        private void UpdateStateMachinePhase()
        {
            OvertakePhase prevPhase = currentPhase;

            switch (currentPhase)
            {
                case OvertakePhase.Following:
                    if (IsPlayerInPassingLane)
                    {
                        currentPhase = OvertakePhase.OvertakingInLeftLane;
                    }
                    else if (currentState == OvertakeSafetyState.SafeToOvertake && IsPlayerInRightLane)
                    {
                        currentPhase = OvertakePhase.CanOvertake;
                    }
                    break;

                case OvertakePhase.CanOvertake:
                    if (IsPlayerInPassingLane)
                    {
                        currentPhase = OvertakePhase.OvertakingInLeftLane;
                    }
                    else if (currentState != OvertakeSafetyState.SafeToOvertake)
                    {
                        currentPhase = OvertakePhase.Following;
                    }
                    break;

                case OvertakePhase.OvertakingInLeftLane:
                    // Stay in left lane phase while x < -0.2f
                    // Handled in MonitorLaneTransitions when merging back to right lane
                    break;

                case OvertakePhase.ReturningToRightLane:
                    currentPhase = OvertakePhase.Following;
                    break;
            }

            if (currentPhase != prevPhase)
            {
                PhaseChanged?.Invoke(currentPhase);
            }
        }

        private void MonitorLaneTransitions()
        {
            bool inPassing = IsPlayerInPassingLane;
            bool inRight = IsPlayerInRightLane;

            // Transition: Right Lane -> Passing Lane (Beginning of overtake)
            if (inPassing && !wasInPassingLane)
            {
                wasInPassingLane = true;
                currentPhase = OvertakePhase.OvertakingInLeftLane;
                OnPlayerEnteredPassingLane();
            }
            // Transition: Passing Lane -> Right Lane (Returning from overtake)
            else if (inRight && wasInPassingLane)
            {
                wasInPassingLane = false;
                currentPhase = OvertakePhase.ReturningToRightLane;
                OnPlayerReturnedToRightLane();
            }
        }

        private void OnPlayerEnteredPassingLane()
        {
            // Check if overtaking was prohibited
            if (currentState == OvertakeSafetyState.Prohibited)
            {
                string reason = currentZone switch
                {
                    RoadZoneType.SolidLineProhibited => "Never cross solid center lines to overtake! Road markings must be obeyed even if the road appears empty.",
                    RoadZoneType.BlindBend => "Extreme hazard! Never overtake on blind bends where forward visibility is blocked.",
                    RoadZoneType.PedestrianCrossing => "Prohibited! Overtaking near pedestrian crossings or intersections is illegal and dangerous.",
                    _ => "Dangerous manoeuvre! Overtaking was strictly prohibited in this section."
                };
                UnsafeActionDetected?.Invoke(reason);
                return;
            }

            // Check if oncoming traffic gap was insufficient
            if (currentState == OvertakeSafetyState.Wait)
            {
                UnsafeActionDetected?.Invoke("Insufficient gap! The oncoming vehicle was too close for a safe overtake. Always wait for a clear gap.");
                return;
            }

            // Check indicator usage (E key to pull out right in Indian LHT)
            if (indicatorController != null && !indicatorController.RightSignalActive)
            {
                SafeActionCompleted?.Invoke("Overtake initiated. (Tip: Always signal Right with [E] before pulling out!)");
            }
            else
            {
                SafeActionCompleted?.Invoke("Excellent! Signaled Right with [E] and moved out into the passing lane.");
            }
        }

        private void OnPlayerReturnedToRightLane()
        {
            // Check clearance ahead of the passed vehicle
            if (currentLeadVehicle != null && currentLeadVehicle.gameObject.activeInHierarchy)
            {
                float clearance = playerCar.transform.position.y - currentLeadVehicle.position.y;
                if (clearance < 0.2f)
                {
                    UnsafeActionDetected?.Invoke("Aborted overtake or returned behind the vehicle. Hold position until a safe opportunity appears.");
                }
                else if (clearance < minReturnClearance)
                {
                    UnsafeActionDetected?.Invoke("Cut off! You returned to the lane too close to the passed vehicle. Allow more forward clearance.");
                }
                else
                {
                    bool signaledLeft = indicatorController != null && indicatorController.LeftSignalActive;
                    if (Level8OvertakeManager.Instance != null)
                    {
                        Level8OvertakeManager.Instance.AddScore(30, "Safe Overtake Completed! (+30)");
                    }

                    if (signaledLeft)
                    {
                        SafeActionCompleted?.Invoke("Perfect overtake! Maintained clearance, signaled Left with [Q], and returned safely. (+30)");
                    }
                    else
                    {
                        SafeActionCompleted?.Invoke("Safe return! Completed pass with good clearance. (Tip: Signal Left with [Q] when returning.) (+30)");
                    }
                }
            }
            else
            {
                if (Level8OvertakeManager.Instance != null)
                {
                    Level8OvertakeManager.Instance.AddScore(30, "Safe Overtake Completed! (+30)");
                }
                SafeActionCompleted?.Invoke("Safe overtake completed! Returned safely to the driving lane. (+30)");
            }
        }

        private void MonitorFollowingDistance()
        {
            if (IsPlayerInRightLane && distanceToLead < minFollowingDistance)
            {
                tailgatingTimer += Time.deltaTime;
                if (tailgatingTimer > 2.5f && !wasFollowingTooClose)
                {
                    wasFollowingTooClose = true;
                    UnsafeActionDetected?.Invoke("Too close! Drop back to maintain a safe following distance so you have full visibility of the road ahead.");
                }
            }
            else
            {
                tailgatingTimer = 0f;
                wasFollowingTooClose = false;
            }
        }
    }
}
