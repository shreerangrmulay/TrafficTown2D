using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrafficTown2D.Level9
{
    /// <summary>
    /// Autonomous traffic vehicle navigating roundabouts and approach corridors.
    /// Handles waypoint traversal, circular movement, gap yielding, obstacle avoidance,
    /// and pedestrian detection.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RoundaboutTrafficVehicle : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float cruiseSpeed = 6.2f;
        [SerializeField] private float turnSpeed = 240f;
        [SerializeField] private float safeFollowDistance = 3.8f;

        [Header("Path Following")]
        [SerializeField] private List<Vector2> waypoints = new List<Vector2>();
        [SerializeField] private bool loopPath = true;
        [SerializeField] private bool teleportOnLoop = false;
        [SerializeField] private int currentWaypointIndex = 0;

        [Header("Obstacle & Yielding")]
        [SerializeField] private bool isStopped;
        [SerializeField] private LayerMask obstacleLayers;

        private Rigidbody2D rb;
        private float currentSpeed;
        private SpriteRenderer spriteRenderer;

        private static readonly List<RoundaboutTrafficVehicle> activeTraffic = new List<RoundaboutTrafficVehicle>();
        private static Level3.Level3PlayerCar cachedPlayerCar;

        public float CurrentSpeed => currentSpeed;
        public bool IsStopped => isStopped;
        public Vector2 ForwardVector => transform.up;

        private void OnEnable()
        {
            if (!activeTraffic.Contains(this))
                activeTraffic.Add(this);
        }

        private void OnDisable()
        {
            activeTraffic.Remove(this);
        }

        public void SetupPath(IEnumerable<Vector2> points, bool loop, float speed = 4.2f, bool teleport = false)
        {
            waypoints = new List<Vector2>(points);
            loopPath = loop;
            teleportOnLoop = teleport;
            cruiseSpeed = speed;
            currentWaypointIndex = 0;
            if (waypoints.Count > 0)
            {
                transform.position = waypoints[0];
            }
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.isKinematic = true;
            }
            spriteRenderer = GetComponent<SpriteRenderer>();
            currentSpeed = cruiseSpeed;
            obstacleLayers = LayerMask.GetMask("Default");
        }

        private void Update()
        {
            if (waypoints == null || waypoints.Count < 2) return;

            // 1. Detect obstacles ahead (player car, other traffic, pedestrians)
            bool obstacleAhead = CheckObstacleAhead();

            // Quick braking when obstacle detected, smooth acceleration when clear
            float targetSpeed = obstacleAhead ? 0f : cruiseSpeed;
            float accelDecel = obstacleAhead ? 25f : 9f;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, accelDecel * Time.deltaTime);
            isStopped = currentSpeed < 0.1f;

            // 2. Waypoint traversal
            Vector2 currentPos = transform.position;
            Vector2 targetWp = waypoints[currentWaypointIndex];
            Vector2 toTarget = targetWp - currentPos;

            if (toTarget.sqrMagnitude < 0.8f)
            {
                currentWaypointIndex++;
                if (currentWaypointIndex >= waypoints.Count)
                {
                    if (loopPath)
                    {
                        currentWaypointIndex = 0;
                        if (teleportOnLoop && waypoints.Count > 0)
                        {
                            transform.position = waypoints[0];
                            currentPos = waypoints[0];
                        }
                    }
                    else
                    {
                        // Path completed, despawn or disable
                        Destroy(gameObject);
                        return;
                    }
                }
                targetWp = waypoints[currentWaypointIndex];
                toTarget = targetWp - currentPos;
            }

            // 3. Steering & Rotation (car faces up in 2D sprites)
            if (toTarget.sqrMagnitude > 0.001f)
            {
                float targetAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg - 90f;
                float currentAngle = transform.eulerAngles.z;
                float newAngle = Mathf.MoveTowardsAngle(currentAngle, targetAngle, turnSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Euler(0f, 0f, newAngle);
            }

            // 4. Movement forward
            Vector2 forward = transform.up;
            Vector2 newPos = currentPos + forward * (currentSpeed * Time.deltaTime);
            if (rb != null)
            {
                rb.MovePosition(newPos);
            }
            else
            {
                transform.position = newPos;
            }
        }

        private bool CheckObstacleAhead()
        {
            Vector2 currentPos = transform.position;
            Vector2 forwardDir = transform.up;

            // 1. Curve-aware proximity check to Player Car
            if (cachedPlayerCar == null)
            {
                cachedPlayerCar = UnityEngine.Object.FindAnyObjectByType<Level3.Level3PlayerCar>();
            }

            if (cachedPlayerCar != null)
            {
                Vector2 toPlayer = (Vector2)cachedPlayerCar.transform.position - currentPos;
                float distToPlayer = toPlayer.magnitude;
                if (distToPlayer < 5.5f)
                {
                    float forwardDot = Vector2.Dot(forwardDir, toPlayer / Mathf.Max(0.001f, distToPlayer));
                    // If player is ahead in the forward sector (curve-tolerant)
                    if (forwardDot > 0.35f)
                    {
                        if (distToPlayer < 2.2f)
                        {
                            currentSpeed = 0f;
                            isStopped = true;
                            return true;
                        }
                        return true;
                    }
                }
            }

            // 2. Curve-aware proximity check to other AI Traffic
            for (int i = 0; i < activeTraffic.Count; i++)
            {
                var other = activeTraffic[i];
                if (other == null || other == this) continue;

                Vector2 toOther = (Vector2)other.transform.position - currentPos;
                float distToOther = toOther.magnitude;
                if (distToOther < 4.8f)
                {
                    float forwardDot = Vector2.Dot(forwardDir, toOther / Mathf.Max(0.001f, distToOther));
                    if (forwardDot > 0.45f)
                    {
                        if (distToOther < 2.0f)
                        {
                            currentSpeed = 0f;
                            isStopped = true;
                            return true;
                        }
                        return true;
                    }
                }
            }

            // 3. Forward CircleCast for obstacles directly ahead
            Vector2 origin = currentPos + forwardDir * 1.2f;
            RaycastHit2D[] hits = Physics2D.CircleCastAll(origin, 0.75f, forwardDir, safeFollowDistance, obstacleLayers);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.gameObject == gameObject) continue;

                if (col.name.Contains("Island") || col.name.Contains("Roundabout") || col.name.Contains("Road") || col.name.Contains("Curb"))
                {
                    continue;
                }

                if (col.isTrigger)
                {
                    RoundaboutPedestrian ped = col.GetComponent<RoundaboutPedestrian>();
                    if (ped != null && ped.IsCrossing) return true;
                    continue;
                }

                if (col.CompareTag("Player") ||
                    col.GetComponent<Level3.Level3PlayerCar>() != null ||
                    col.GetComponent<RoundaboutTrafficVehicle>() != null)
                {
                    return true;
                }
            }

            // 4. Nearby crossing pedestrians within close radius
            Collider2D[] nearby = Physics2D.OverlapCircleAll(origin, 3.0f);
            foreach (var col in nearby)
            {
                if (col == null || col.gameObject == gameObject) continue;
                RoundaboutPedestrian ped = col.GetComponent<RoundaboutPedestrian>();
                if (ped != null && ped.IsCrossing)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            // Collisions involving the player are handled centrally by Level9RoundaboutManager
            // to correctly verify collision direction and prevent penalizing the player when rear-ended.
        }
    }
}
