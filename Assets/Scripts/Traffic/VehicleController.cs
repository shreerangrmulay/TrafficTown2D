using UnityEngine;

namespace TrafficTown2D.Traffic
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class VehicleController : MonoBehaviour
    {
        [SerializeField] private float speed = 2.5f;
        [SerializeField] private TrafficLightController trafficLight;
        [SerializeField] private float stoppingPoint = 3.4f;
        [SerializeField] private float exitPoint = -8.1f;
        [SerializeField] private float direction = -1f;

        private Rigidbody2D body;
        private float currentSpeed;
        private SpriteRenderer[] spriteRenderers;
        private Color[] originalColors;

        private const float Acceleration = 3.5f;
        private const float Deceleration = 5.0f;
        private const float DecelerationDistance = 4.5f;
        private const float SafeFollowDistance = 2.4f;
        private const float MinStopGap = 0.2f;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;

            spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
            if (spriteRenderers != null && spriteRenderers.Length > 0)
            {
                originalColors = new Color[spriteRenderers.Length];
                for (int i = 0; i < spriteRenderers.Length; i++)
                {
                    originalColors[i] = spriteRenderers[i].color;
                }
            }
        }

        private void Start()
        {
            currentSpeed = speed;
        }

        private void Update()
        {
            UpdateVisualClipping();
        }

        private void FixedUpdate()
        {
            float posX = transform.position.x;

            // Despawn check when exiting road arena
            if (direction < 0f && posX <= exitPoint)
            {
                Destroy(gameObject);
                return;
            }
            if (direction > 0f && posX >= exitPoint)
            {
                Destroy(gameObject);
                return;
            }

            float targetSpeed = CalculateTargetSpeed(posX);

            // Smoothly accelerate or decelerate
            float rate = targetSpeed < currentSpeed ? Deceleration : Acceleration;
            currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);

            body.linearVelocity = new Vector2(currentSpeed * direction, 0f);
        }

        private float CalculateTargetSpeed(float posX)
        {
            float desired = speed;

            // 1. Traffic Light Stopping Check
            if (trafficLight != null && (trafficLight.CurrentState == TrafficLightState.Red || trafficLight.CurrentState == TrafficLightState.Yellow))
            {
                if (direction < 0f) // Westbound (moving right to left towards stoppingPoint)
                {
                    if (posX > stoppingPoint)
                    {
                        float distToStop = posX - stoppingPoint;
                        if (distToStop <= MinStopGap)
                        {
                            desired = 0f;
                        }
                        else if (distToStop < DecelerationDistance)
                        {
                            desired = Mathf.Lerp(0f, speed, distToStop / DecelerationDistance);
                        }
                    }
                    // If posX <= stoppingPoint, car is already past stop line; clear the intersection without stopping!
                }
                else // Eastbound (moving left to right towards stoppingPoint)
                {
                    if (posX < stoppingPoint)
                    {
                        float distToStop = stoppingPoint - posX;
                        if (distToStop <= MinStopGap)
                        {
                            desired = 0f;
                        }
                        else if (distToStop < DecelerationDistance)
                        {
                            desired = Mathf.Lerp(0f, speed, distToStop / DecelerationDistance);
                        }
                    }
                }
            }

            // 2. Queueing behind lead vehicle in the same lane
            VehicleController[] allVehicles = FindObjectsByType<VehicleController>(FindObjectsSortMode.None);
            for (int i = 0; i < allVehicles.Length; i++)
            {
                VehicleController other = allVehicles[i];
                if (other == null || other == this) continue;

                // Same direction and lane check
                if (Mathf.Sign(other.direction) != Mathf.Sign(direction)) continue;
                if (Mathf.Abs(other.transform.position.y - transform.position.y) > 0.8f) continue;

                float otherX = other.transform.position.x;
                bool isAhead = direction < 0f ? (otherX < posX) : (otherX > posX);
                if (isAhead)
                {
                    float gap = Mathf.Abs(otherX - posX);
                    if (gap < SafeFollowDistance)
                    {
                        float queuedTarget = gap <= 1.2f ? 0f : Mathf.Lerp(0f, other.currentSpeed, (gap - 1.2f) / (SafeFollowDistance - 1.2f));
                        desired = Mathf.Min(desired, queuedTarget);
                    }
                }
            }

            return desired;
        }

        private void UpdateVisualClipping()
        {
            float posX = transform.position.x;
            float alpha = 1f;

            // Fade vehicles near road edges (|X| in [7.0, 8.0]) so they never pop in the blue background
            if (posX > 7.0f)
            {
                alpha = Mathf.Clamp01((8.0f - posX) / 1.0f);
            }
            else if (posX < -7.0f)
            {
                alpha = Mathf.Clamp01((posX - (-8.0f)) / 1.0f);
            }

            if (spriteRenderers != null && originalColors != null)
            {
                for (int i = 0; i < spriteRenderers.Length; i++)
                {
                    if (spriteRenderers[i] != null)
                    {
                        Color c = originalColors[i];
                        c.a = originalColors[i].a * alpha;
                        spriteRenderers[i].color = c;
                    }
                }
            }
        }

        public void Configure(TrafficLightController light, float configuredSpeed, float configuredStoppingPoint, float configuredExitPoint, float configuredDirection = -1f)
        {
            trafficLight = light;
            speed = configuredSpeed;
            stoppingPoint = configuredStoppingPoint;
            exitPoint = configuredExitPoint;
            direction = configuredDirection;
            currentSpeed = configuredSpeed;
        }

        public void SyncInitialLaneSetup(float configuredStoppingPoint, float configuredDirection)
        {
            stoppingPoint = configuredStoppingPoint;
            direction = configuredDirection;
            Vector3 s = transform.localScale;
            float absX = Mathf.Abs(s.x);
            if (absX > 0.0001f)
            {
                s.x = configuredDirection < 0f ? -absX : absX;
                transform.localScale = s;
            }
        }
    }
}
