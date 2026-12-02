using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level6
{
    /// <summary>
    /// Autonomous AI traffic vehicle for Level 6 (Extreme Weather & Hazard Driving).
    /// Follows dense single-lane waypoints strictly in its designated lane, yields to vehicles ahead
    /// in the same lane, and provides vehicle-to-vehicle collision interaction.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class Level6TrafficVehicle : MonoBehaviour
    {
        [Header("Vehicle Identity")]
        [SerializeField] private string vehicleLabel = "Traffic Vehicle";
        [SerializeField] private float cruiseSpeed = 4.5f;
        [SerializeField] private float turnSpeed = 320f;
        [SerializeField] private bool loopPath = true;
        [SerializeField] private bool teleportOnLoop = false;

        [Header("Path")]
        [SerializeField] private List<Vector2> waypoints = new List<Vector2>();
        [SerializeField] private int startWaypointIndex = 0;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer[] brakeLights;

        private Rigidbody2D rb;
        private int currentWaypointIndex = 0;
        private float currentSpeed = 0f;
        private bool isBraking = false;

        private static readonly List<Level6TrafficVehicle> activeVehicles = new List<Level6TrafficVehicle>();
        private static Level6PlayerCar cachedPlayer;

        public string VehicleLabel => vehicleLabel;
        public float CurrentSpeed => currentSpeed;
        public bool IsStopped => currentSpeed < 0.15f;

        private void OnEnable()
        {
            if (!activeVehicles.Contains(this)) activeVehicles.Add(this);
        }

        private void OnDisable()
        {
            activeVehicles.Remove(this);
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
            }
            currentSpeed = cruiseSpeed;
        }

        public void Configure(string label, IEnumerable<Vector2> pathPoints, float speed, bool loop, bool teleportLoop, int startIndex = 0, SpriteRenderer[] brakes = null)
        {
            vehicleLabel = label;
            waypoints = new List<Vector2>(pathPoints);
            cruiseSpeed = speed;
            loopPath = loop;
            teleportOnLoop = teleportLoop;
            startWaypointIndex = waypoints.Count > 0 ? Mathf.Clamp(startIndex, 0, waypoints.Count - 1) : 0;
            if (brakes != null) brakeLights = brakes;
            ResetToSpawn(Vector2.zero, 0f);
        }

        /// <summary>
        /// Resets vehicle to its starting waypoint, advancing forward if too close to player spawn.
        /// </summary>
        public void ResetToSpawn(Vector2 avoidPos, float minClearance)
        {
            if (waypoints == null || waypoints.Count == 0) return;

            int chosenIdx = startWaypointIndex;
            if (minClearance > 0.1f)
            {
                for (int offset = 0; offset < waypoints.Count; offset++)
                {
                    int idx = (startWaypointIndex + offset) % waypoints.Count;
                    if (Vector2.Distance(waypoints[idx], avoidPos) >= minClearance)
                    {
                        chosenIdx = idx;
                        break;
                    }
                }
            }

            currentWaypointIndex = (chosenIdx + 1) % waypoints.Count;
            Vector2 spawnPt = waypoints[chosenIdx];
            Vector2 nextPt = waypoints[currentWaypointIndex];
            transform.position = new Vector3(spawnPt.x, spawnPt.y, 0f);

            Vector2 dir = (nextPt - spawnPt).normalized;
            if (dir.sqrMagnitude > 0.001f)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (rb != null)
            {
                rb.position = spawnPt;
                rb.rotation = transform.eulerAngles.z;
            }

            currentSpeed = cruiseSpeed * 0.7f;
            isBraking = false;
            UpdateBrakeVisuals();
        }

        public static void ResetAllForMission(Vector2 playerSpawnPos, float minClearance = 10f)
        {
            for (int i = 0; i < activeVehicles.Count; i++)
            {
                if (activeVehicles[i] != null)
                {
                    activeVehicles[i].ResetToSpawn(playerSpawnPos, minClearance);
                }
            }
        }

        private void FixedUpdate()
        {
            if (waypoints == null || waypoints.Count < 2) return;
            if (Core.GameManager.Instance != null && Core.GameManager.Instance.CurrentState != Core.GameState.Playing)
            {
                return;
            }

            bool yieldAhead = CheckSameLaneObstacleAhead();
            float targetSpeed = yieldAhead ? 0f : cruiseSpeed;
            float rate = yieldAhead ? 16f : 5.5f;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);
            isBraking = yieldAhead && currentSpeed < cruiseSpeed * 0.85f;
            UpdateBrakeVisuals();

            Vector2 currentPos = rb != null ? rb.position : (Vector2)transform.position;
            Vector2 targetWp = waypoints[currentWaypointIndex];
            Vector2 toTarget = targetWp - currentPos;

            if (toTarget.sqrMagnitude < 0.25f)
            {
                currentWaypointIndex++;
                if (currentWaypointIndex >= waypoints.Count)
                {
                    if (loopPath)
                    {
                        currentWaypointIndex = 0;
                        if (teleportOnLoop)
                        {
                            Vector2 p0 = waypoints[0];
                            Vector2 p1 = waypoints[1];
                            Vector2 d0 = (p1 - p0).normalized;
                            float a0 = Mathf.Atan2(d0.y, d0.x) * Mathf.Rad2Deg - 90f;
                            transform.position = new Vector3(p0.x, p0.y, 0f);
                            transform.rotation = Quaternion.Euler(0f, 0f, a0);
                            if (rb != null)
                            {
                                rb.position = p0;
                                rb.rotation = a0;
                            }
                            currentWaypointIndex = 1;
                            return;
                        }
                    }
                    else
                    {
                        currentWaypointIndex = waypoints.Count - 1;
                        currentSpeed = 0f;
                        return;
                    }
                }
                targetWp = waypoints[currentWaypointIndex];
                toTarget = targetWp - currentPos;
            }

            if (toTarget.sqrMagnitude > 0.0001f)
            {
                float targetAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg - 90f;
                float newAngle = Mathf.MoveTowardsAngle(transform.eulerAngles.z, targetAngle, turnSpeed * Time.fixedDeltaTime);
                if (rb != null) rb.MoveRotation(newAngle);
                else transform.rotation = Quaternion.Euler(0f, 0f, newAngle);
            }

            // Strictly move along lane centerline toward target waypoint
            Vector2 nextPos = Vector2.MoveTowards(currentPos, targetWp, currentSpeed * Time.fixedDeltaTime);
            if (rb != null) rb.MovePosition(nextPos);
            else transform.position = new Vector3(nextPos.x, nextPos.y, 0f);
        }

        private bool CheckSameLaneObstacleAhead()
        {
            Vector2 pos = transform.position;
            Vector2 fwd = transform.up;
            Vector2 right = transform.right;

            // 1. Check AI vehicles in front within the same lane
            for (int i = 0; i < activeVehicles.Count; i++)
            {
                Level6TrafficVehicle other = activeVehicles[i];
                if (other == null || other == this) continue;

                Vector2 toOther = (Vector2)other.transform.position - pos;
                float dist = toOther.magnitude;
                if (dist > 5.5f) continue;

                float fwdProj = Vector2.Dot(toOther, fwd);
                float latOffset = Mathf.Abs(Vector2.Dot(toOther, right));
                if (fwdProj > 0.4f && fwdProj < 5.0f && latOffset < 1.35f)
                {
                    return true;
                }
            }

            // 2. Yield politely to player car ONLY if player is moving slowly/stopped in the SAME lane direction
            // (so slow AI doesn't rear-end stopped player, while player driving wrong-way head-on triggers collision!)
            if (cachedPlayer == null)
            {
                cachedPlayer = FindAnyObjectByType<Level6PlayerCar>();
            }
            if (cachedPlayer != null && cachedPlayer.gameObject.activeInHierarchy)
            {
                Vector2 toPlayer = (Vector2)cachedPlayer.transform.position - pos;
                float dist = toPlayer.magnitude;
                if (dist < 5.5f)
                {
                    float fwdProj = Vector2.Dot(toPlayer, fwd);
                    float latOffset = Mathf.Abs(Vector2.Dot(toPlayer, right));
                    float sameHeading = Vector2.Dot(fwd, cachedPlayer.transform.up);
                    if (fwdProj > 0.5f && fwdProj < 4.8f && latOffset < 1.45f && sameHeading > 0.25f)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void UpdateBrakeVisuals()
        {
            if (brakeLights == null) return;
            Color col = isBraking ? new Color(1f, 0.14f, 0.10f, 1f) : new Color(0.55f, 0.10f, 0.10f, 0.65f);
            for (int i = 0; i < brakeLights.Length; i++)
            {
                if (brakeLights[i] != null) brakeLights[i].color = col;
            }
        }
    }
}
