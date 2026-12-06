using UnityEngine;

namespace TrafficTown2D.Level12
{
    /// <summary>
    /// Northbound lane-locked AI traffic vehicle for Level 12's 3-lane arterial road.
    /// Maintains realistic car-following gaps, slows near the hazard/intersection queue,
    /// and cleanly loops behind the road horizon so moving traffic feels continuous.
    /// Passes FindObjectsSortMode.None to FindObjectsByType for strict Unity 6.0-6.5 compatibility.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Level12ArterialTrafficVehicle : MonoBehaviour
    {
        [SerializeField] private float cruiseSpeed = 4.6f;
        [SerializeField] private float laneX;
        [SerializeField] private float stopLineY = 171f;
        [SerializeField] private float wrapStartY = -20f;
        [SerializeField] private float wrapEndY = 192f;
        [SerializeField] private bool isStationaryQueueCar;
        [SerializeField] private float safeGap = 5.2f;

        private Rigidbody2D rb;
        private float currentSpeed;

        public void Configure(float speed, float fixedLaneX, float stopY, bool stationaryQueue = false)
        {
            cruiseSpeed = speed;
            laneX = fixedLaneX;
            stopLineY = stopY;
            isStationaryQueueCar = stationaryQueue;
            currentSpeed = stationaryQueue ? 0f : speed;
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
            currentSpeed = isStationaryQueueCar ? 0f : cruiseSpeed;
        }

        private void FixedUpdate()
        {
            if (Time.timeScale <= 0.01f || isStationaryQueueCar)
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector3 pos = transform.position;
            pos.x = laneX;

            if (pos.y >= wrapEndY)
            {
                pos.y = wrapStartY;
                transform.position = pos;
            }

            float target = cruiseSpeed;

            // Stop smoothly before junction queue stop line
            float distToStop = stopLineY - pos.y;
            if (distToStop >= 0f && distToStop < 7.5f)
            {
                target = distToStop <= 0.4f ? 0f : Mathf.Lerp(0f, cruiseSpeed, distToStop / 7.5f);
            }

            // Follow distance behind same-lane vehicles
            Level12ArterialTrafficVehicle[] all = FindObjectsByType<Level12ArterialTrafficVehicle>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Level12ArterialTrafficVehicle other = all[i];
                if (other == null || other == this) continue;
                if (Mathf.Abs(other.transform.position.x - laneX) > 1.2f) continue;

                float dy = other.transform.position.y - pos.y;
                if (dy > 0f && dy < safeGap)
                {
                    target = Mathf.Min(target, other.currentSpeed * Mathf.Clamp01((dy - 3.0f) / safeGap));
                }
            }

            // Yield to player bike if directly ahead in the same lane (no ghost pass-through)
            TrafficTown2D.Level11.BikeController bike = FindAnyObjectByType<TrafficTown2D.Level11.BikeController>();
            if (bike != null && Mathf.Abs(bike.transform.position.x - laneX) < 1.15f)
            {
                float dyBike = bike.transform.position.y - pos.y;
                if (dyBike > 0f && dyBike < safeGap)
                {
                    target = Mathf.Min(target, dyBike < 2.8f ? 0f : cruiseSpeed * Mathf.Clamp01((dyBike - 2.6f) / safeGap));
                }
            }

            // Also yield gently for stationary hazard van in Lane 1 (Y = 82)
            if (Mathf.Abs(laneX - (-3.7f)) < 1.0f && pos.y < 82f && 82f - pos.y < 8f)
            {
                target = 0f;
            }

            currentSpeed = Mathf.MoveTowards(currentSpeed, target, 6.2f * Time.fixedDeltaTime);
            if (rb != null) rb.linearVelocity = new Vector2(0f, currentSpeed);
        }
    }
}
