using UnityEngine;
using TrafficTown2D.Level3;
using TrafficTown2D.Level11;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// Handles both Junction 1 / Junction 2 Northbound queued AI traffic (respecting Level3TrafficLight)
    /// and continuous Westbound (-X) cross-street oncoming vehicles for the Give Way merge zone.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class Level13JunctionVehicle : MonoBehaviour
    {
        [SerializeField] private bool isCrossStreetVehicle;
        [SerializeField] private Level3TrafficLight controlledLight;
        [SerializeField] private float stopLineCoord = 41.8f;
        [SerializeField] private float laneCoordinate;
        [SerializeField] private float cruiseSpeed = 4.8f;
        [SerializeField] private float loopStartX = 24f;
        [SerializeField] private float loopEndX = -68f;
        [SerializeField] private float safeGap = 5.4f;

        private Rigidbody2D rb;
        private float currentSpeed;
        private bool clearedSignal;

        public bool IsCrossStreetVehicle => isCrossStreetVehicle;

        public void ConfigureNorthbound(Level3TrafficLight lightCtrl, float laneX, float stopY, float speed = 4.4f)
        {
            isCrossStreetVehicle = false;
            controlledLight = lightCtrl;
            laneCoordinate = laneX;
            stopLineCoord = stopY;
            cruiseSpeed = speed;
        }

        public void ConfigureWestboundCrossStreet(float laneY, float speed, float startX = 24f, float endX = -68f)
        {
            isCrossStreetVehicle = true;
            controlledLight = null;
            laneCoordinate = laneY;
            cruiseSpeed = speed;
            loopStartX = startX;
            loopEndX = endX;
            currentSpeed = speed;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.useFullKinematicContacts = true;
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
            }
            currentSpeed = isCrossStreetVehicle ? cruiseSpeed : 0f;
        }

        private void FixedUpdate()
        {
            if (Time.timeScale <= 0.01f)
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                return;
            }

            if (isCrossStreetVehicle) UpdateWestboundCrossStreet();
            else UpdateNorthboundQueued();
        }

        private void UpdateNorthboundQueued()
        {
            Vector3 pos = transform.position;
            pos.x = laneCoordinate;

            if (pos.y > 142f)
            {
                Destroy(gameObject);
                return;
            }

            float target = cruiseSpeed;

            if (pos.y > stopLineCoord + 0.5f) clearedSignal = true;

            if (!clearedSignal && controlledLight != null && controlledLight.CurrentState != SignalState.Green)
            {
                float dist = stopLineCoord - pos.y;
                if (dist <= 0.35f) target = 0f;
                else if (dist < 6.5f) target = Mathf.Lerp(0f, cruiseSpeed, dist / 6.5f);
            }

            // Maintain safe gap behind ahead vehicle in same lane
            Level13JunctionVehicle[] all = FindObjectsByType<Level13JunctionVehicle>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Level13JunctionVehicle other = all[i];
                if (other == null || other == this || other.isCrossStreetVehicle) continue;
                if (Mathf.Abs(other.transform.position.x - laneCoordinate) > 1.0f) continue;

                float dy = other.transform.position.y - pos.y;
                if (dy > 0f && dy < safeGap)
                {
                    target = Mathf.Min(target, other.currentSpeed * Mathf.Clamp01((dy - 3.6f) / safeGap));
                }
            }

            // Yield to player bike if directly ahead in the same Northbound lane
            BikeController bike = FindAnyObjectByType<BikeController>();
            if (bike != null && Mathf.Abs(bike.transform.position.x - laneCoordinate) < 1.15f)
            {
                float dyBike = bike.transform.position.y - pos.y;
                if (dyBike > 0f && dyBike < safeGap)
                {
                    target = Mathf.Min(target, dyBike < 2.8f ? 0f : cruiseSpeed * Mathf.Clamp01((dyBike - 2.6f) / safeGap));
                }
            }

            currentSpeed = Mathf.MoveTowards(currentSpeed, target, 6.5f * Time.fixedDeltaTime);
            if (rb != null) rb.linearVelocity = new Vector2(0f, currentSpeed);
        }

        private void UpdateWestboundCrossStreet()
        {
            Vector3 pos = transform.position;
            pos.y = laneCoordinate;

            if (pos.x <= loopEndX)
            {
                pos.x = loopStartX;
                transform.position = pos;
            }

            float target = cruiseSpeed;
            Level13JunctionVehicle[] all = FindObjectsByType<Level13JunctionVehicle>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Level13JunctionVehicle other = all[i];
                if (other == null || other == this || !other.isCrossStreetVehicle) continue;
                if (Mathf.Abs(other.transform.position.y - laneCoordinate) > 1.1f) continue;

                float dx = pos.x - other.transform.position.x; // positive when other is ahead to the west (-X)
                if (dx > 0f && dx < safeGap)
                {
                    target = Mathf.Min(target, other.currentSpeed * Mathf.Clamp01((dx - 3.6f) / safeGap));
                }
            }

            // Gentle courtesy slow if player bike already merged directly ahead
            BikeController bike = FindAnyObjectByType<BikeController>();
            if (bike != null && Mathf.Abs(bike.transform.position.y - laneCoordinate) < 1.6f)
            {
                float dxBike = pos.x - bike.transform.position.x;
                if (dxBike > 0f && dxBike < 5.5f)
                {
                    target = Mathf.Min(target, 1.5f);
                }
            }

            currentSpeed = Mathf.MoveTowards(currentSpeed, target, 6.0f * Time.fixedDeltaTime);
            if (rb != null) rb.linearVelocity = new Vector2(-currentSpeed, 0f);
        }
    }

    /// <summary>
    /// Pedestrian NPC walking across the Level 13 Free-Left Slip Lane crosswalk with bobbing animation
    /// and curb pauses. Triggers reliable crossing once the player bike approaches Junction 2.
    /// </summary>
    public class Level13SlipPedestrian : MonoBehaviour
    {
        [SerializeField] private Vector3 curbStart = new Vector3(-13.4f, 110.2f, 0f);
        [SerializeField] private Vector3 islandEnd = new Vector3(-5.8f, 105.6f, 0f);
        [SerializeField] private float walkSpeed = 1.65f;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float activationMinY = 62f;

        private bool activatedByApproach;
        private bool walkingToIsland = true;
        private float pauseTimer = 0.2f;
        private float stepTimer;

        public bool IsBlockingCrosswalk
        {
            get
            {
                if (!activatedByApproach || pauseTimer > 0f) return false;
                // Blocking whenever inside or stepping directly onto the slip-lane roadway
                float t = InverseLerpVector(curbStart, islandEnd, transform.position);
                return t >= 0.08f && t <= 0.92f;
            }
        }

        public void Configure(Vector3 start, Vector3 end, float speed, Transform visual, float triggerBikeY = 62f)
        {
            curbStart = start;
            islandEnd = end;
            walkSpeed = speed;
            visualRoot = visual;
            activationMinY = triggerBikeY;
            transform.position = curbStart;
            OrientTowards(islandEnd);
        }

        private void Update()
        {
            if (Time.timeScale <= 0.01f) return;

            if (!activatedByApproach)
            {
                BikeController bike = FindAnyObjectByType<BikeController>();
                if (bike != null && bike.transform.position.y >= activationMinY)
                {
                    activatedByApproach = true;
                    pauseTimer = 0f;
                    walkingToIsland = true;
                    transform.position = curbStart;
                }
                else
                {
                    return;
                }
            }

            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
                return;
            }

            Vector3 target = walkingToIsland ? islandEnd : curbStart;
            OrientTowards(target);
            transform.position = Vector3.MoveTowards(transform.position, target, walkSpeed * Time.deltaTime);

            stepTimer += Time.deltaTime * 8.5f;
            if (visualRoot != null)
            {
                visualRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(stepTimer)) * 0.07f, 0f);
            }

            if (Vector3.Distance(transform.position, target) < 0.12f)
            {
                walkingToIsland = !walkingToIsland;
                pauseTimer = 2.6f;
                if (visualRoot != null) visualRoot.localPosition = Vector3.zero;
            }
        }

        private void OrientTowards(Vector3 target)
        {
            Vector3 d = target - transform.position;
            if (d.sqrMagnitude > 0.001f)
            {
                float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.Euler(0f, 0f, deg);
            }
        }

        private static float InverseLerpVector(Vector3 a, Vector3 b, Vector3 value)
        {
            Vector3 ab = b - a;
            float sqr = ab.sqrMagnitude;
            if (sqr < 0.0001f) return 0f;
            return Mathf.Clamp01(Vector3.Dot(value - a, ab) / sqr);
        }
    }
}
