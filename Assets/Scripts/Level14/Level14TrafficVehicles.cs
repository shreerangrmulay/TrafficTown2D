using UnityEngine;

namespace TrafficTown2D.Level14
{
    /// <summary>
    /// Shared highway curve centerline math for Level 14 so road visuals, solid/dashed markings,
    /// AI trucks/buses, oncoming traffic, blind-curve checks, and bike corridor bounds stay aligned.
    /// </summary>
    public static class Level14RoadMath
    {
        public const float CurveStartY = 98f;
        public const float CurveEndY = 154f;
        public const float CurveShiftX = 16f;

        public static float RoadCenterX(float y)
        {
            if (y <= CurveStartY) return 0f;
            if (y >= CurveEndY) return CurveShiftX;
            float t = (y - CurveStartY) / (CurveEndY - CurveStartY);
            return CurveShiftX * 0.5f * (1f - Mathf.Cos(Mathf.PI * t));
        }

        public static float RoadTangentAngleDeg(float y)
        {
            if (y <= CurveStartY || y >= CurveEndY) return 0f;
            float t = (y - CurveStartY) / (CurveEndY - CurveStartY);
            float dxdy = (CurveShiftX * 0.5f * Mathf.PI / (CurveEndY - CurveStartY)) * Mathf.Sin(Mathf.PI * t);
            return -Mathf.Atan2(dxdy, 1f) * Mathf.Rad2Deg;
        }
    }

    /// <summary>
    /// Path-following heavy truck/bus or oncoming car controller along Level 14's straight + blind-curve highway.
    /// Uses FindObjectsSortMode.None for strict Unity 6.0-6.5 compatibility.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class Level14TrafficVehicle : MonoBehaviour
    {
        [SerializeField] private bool isOncomingSouthbound;
        [SerializeField] private float laneOffsetX = -2.0f;
        [SerializeField] private float cruiseSpeed = 2.6f;
        [SerializeField] private float minY = -12f;
        [SerializeField] private float maxY = 232f;
        [SerializeField] private bool stopAtMaxY = true;
        [SerializeField] private float safeGap = 8.5f;

        private Rigidbody2D rb;
        private float currentSpeed;
        private float trackY;

        public bool IsOncoming => isOncomingSouthbound;

        public void Configure(
            bool oncoming,
            float offsetX,
            float speed,
            float minBoundY,
            float maxBoundY,
            bool haltAtMax)
        {
            isOncomingSouthbound = oncoming;
            laneOffsetX = offsetX;
            cruiseSpeed = speed;
            minY = minBoundY;
            maxY = maxBoundY;
            stopAtMaxY = haltAtMax;
            trackY = transform.position.y;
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
            trackY = transform.position.y;
            currentSpeed = cruiseSpeed;
        }

        private void FixedUpdate()
        {
            if (Time.timeScale <= 0.01f)
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                return;
            }

            float target = cruiseSpeed;

            if (!isOncomingSouthbound)
            {
                if (stopAtMaxY && maxY - trackY < 4f)
                {
                    target = maxY - trackY <= 0.25f ? 0f : Mathf.Lerp(0f, cruiseSpeed, (maxY - trackY) / 4f);
                }
                else if (!stopAtMaxY && trackY >= maxY)
                {
                    trackY = minY;
                }

                // Follow gap behind slower Northbound vehicles in same lane
                Level14TrafficVehicle[] all = FindObjectsByType<Level14TrafficVehicle>(FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    Level14TrafficVehicle other = all[i];
                    if (other == null || other == this || other.isOncomingSouthbound) continue;
                    if (Mathf.Abs(other.laneOffsetX - laneOffsetX) > 1.4f) continue;
                    float dy = other.trackY - trackY;
                    if (dy > 0f && dy < safeGap)
                    {
                        target = Mathf.Min(target, other.currentSpeed * Mathf.Clamp01((dy - 5.5f) / safeGap));
                    }
                }

                // Yield if player bike is directly ahead in the same lane (no ghost pass-through)
                TrafficTown2D.Level11.BikeController bike = FindAnyObjectByType<TrafficTown2D.Level11.BikeController>();
                if (bike != null)
                {
                    float bikeCenterOff = bike.transform.position.x - Level14RoadMath.RoadCenterX(bike.transform.position.y);
                    float dyBike = bike.transform.position.y - trackY;
                    if (Mathf.Abs(bikeCenterOff - laneOffsetX) < 1.35f && dyBike > 0f && dyBike < safeGap)
                    {
                        target = Mathf.Min(target, dyBike < 4.2f ? 0f : cruiseSpeed * Mathf.Clamp01((dyBike - 3.8f) / safeGap));
                    }
                }

                currentSpeed = Mathf.MoveTowards(currentSpeed, target, 4.5f * Time.fixedDeltaTime);
                trackY += currentSpeed * Time.fixedDeltaTime;

                float angle = Level14RoadMath.RoadTangentAngleDeg(trackY);
                float rad = angle * Mathf.Deg2Rad;
                Vector2 center = new Vector2(Level14RoadMath.RoadCenterX(trackY), trackY);
                Vector2 laneNormal = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Vector2 nextPos = center + laneNormal * laneOffsetX;
                if (rb != null)
                {
                    rb.MovePosition(nextPos);
                    rb.MoveRotation(angle);
                }
            }
            else
            {
                // Oncoming Southbound car in right lane
                if (trackY <= minY) trackY = maxY;
                currentSpeed = Mathf.MoveTowards(currentSpeed, target, 5.0f * Time.fixedDeltaTime);
                trackY -= currentSpeed * Time.fixedDeltaTime;

                float angle = Level14RoadMath.RoadTangentAngleDeg(trackY);
                float rad = angle * Mathf.Deg2Rad;
                Vector2 center = new Vector2(Level14RoadMath.RoadCenterX(trackY), trackY);
                Vector2 laneNormal = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Vector2 nextPos = center + laneNormal * laneOffsetX;
                if (rb != null)
                {
                    rb.MovePosition(nextPos);
                    rb.MoveRotation(angle + 180f);
                }
            }
        }
    }
}
