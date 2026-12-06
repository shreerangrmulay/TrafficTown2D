using UnityEngine;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Lightweight looping horizontal ambient traffic vehicle for Level 11.
    /// Maintains safe following distance behind ahead vehicles in the same lane
    /// and passes FindObjectsSortMode.None for strict Unity 6.0–6.5 compatibility.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Level11TrafficVehicle : MonoBehaviour
    {
        [SerializeField] private float cruiseSpeed = 4.2f;
        [SerializeField] private float directionX = -1f; // -1 = Westbound, +1 = Eastbound
        [SerializeField] private float laneY = 1.85f;
        [SerializeField] private float wrapStartX = 148f;
        [SerializeField] private float wrapEndX = -34f;
        [SerializeField] private float safeGapDistance = 5.5f;

        private Rigidbody2D rb;
        private float currentSpeed;

        public void Configure(float speed, float dirX, float y, float startX, float endX)
        {
            cruiseSpeed = speed;
            directionX = dirX >= 0f ? 1f : -1f;
            laneY = y;
            wrapStartX = startX;
            wrapEndX = endX;
            currentSpeed = cruiseSpeed;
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
            currentSpeed = cruiseSpeed;
        }

        private void FixedUpdate()
        {
            if (Time.timeScale <= 0.01f)
            {
                if (rb != null) rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector3 pos = transform.position;
            if (directionX < 0f && pos.x <= wrapEndX)
            {
                pos.x = wrapStartX;
                pos.y = laneY;
                transform.position = pos;
            }
            else if (directionX > 0f && pos.x >= wrapEndX)
            {
                pos.x = wrapStartX;
                pos.y = laneY;
                transform.position = pos;
            }

            float target = cruiseSpeed;
            Level11TrafficVehicle[] all = FindObjectsByType<Level11TrafficVehicle>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                Level11TrafficVehicle other = all[i];
                if (other == null || other == this) continue;
                if (Mathf.Abs(other.transform.position.y - laneY) > 0.9f) continue;

                float aheadDist = (other.transform.position.x - pos.x) * directionX;
                if (aheadDist > 0f && aheadDist < safeGapDistance)
                {
                    target = Mathf.Min(target, other.currentSpeed * Mathf.Clamp01((aheadDist - 2.6f) / safeGapDistance));
                }
            }

            BikeController bike = FindAnyObjectByType<BikeController>();
            if (bike != null && Mathf.Abs(bike.transform.position.y - laneY) < 1.15f)
            {
                float aheadBike = (bike.transform.position.x - pos.x) * directionX;
                if (aheadBike > 0f && aheadBike < safeGapDistance)
                {
                    target = Mathf.Min(target, aheadBike < 2.8f ? 0f : cruiseSpeed * Mathf.Clamp01((aheadBike - 2.6f) / safeGapDistance));
                }
            }

            currentSpeed = Mathf.MoveTowards(currentSpeed, target, 6.0f * Time.fixedDeltaTime);
            if (rb != null) rb.linearVelocity = new Vector2(currentSpeed * directionX, 0f);
        }
    }
}
