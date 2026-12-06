using System;
using UnityEngine;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level12
{
    /// <summary>
    /// Forward-facing dynamic trigger sensor on the player bike that scales reach with speed
    /// to enforce the 2-second safe following gap and detect tailgating violations.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class SafeDistanceSensor : MonoBehaviour
    {
        [SerializeField] private float baseDistance = 1.6f;
        [SerializeField] private float reactionFactor = 0.14f;
        [SerializeField] private float maxTailgateSeconds = 2.5f;
        [SerializeField] private float violationCooldown = 3.5f;

        [SerializeField] private BikeController bike;
        [SerializeField] private LevelUIController levelUI;

        private BoxCollider2D sensorCol;
        private int overlappingVehiclesCount;
        private float tailgateTimer;
        private float cooldownTimer;
        private bool warningVisible;

        public bool HasTailgated { get; private set; }
        public event Action<bool> SafeGapWarningChanged;
        public event Action TailgatingViolated;

        public void Configure(BikeController bikeCtrl, LevelUIController uiCtrl)
        {
            bike = bikeCtrl;
            levelUI = uiCtrl;
        }

        private void Awake()
        {
            sensorCol = GetComponent<BoxCollider2D>();
            if (sensorCol != null) sensorCol.isTrigger = true;
            if (bike == null) bike = GetComponentInParent<BikeController>();
        }

        private void Start()
        {
            if (bike != null)
            {
                bike.BikeCollided -= OnBikeCollided;
                bike.BikeCollided += OnBikeCollided;
            }
        }

        private void OnDestroy()
        {
            if (bike != null) bike.BikeCollided -= OnBikeCollided;
        }

        private void Update()
        {
            if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
            if (bike == null || sensorCol == null) return;

            float speedKmh = bike.CurrentSpeedKmh;
            float reach = baseDistance + speedKmh * reactionFactor;
            sensorCol.size = new Vector2(0.82f, reach);
            sensorCol.offset = new Vector2(0f, 0.85f + reach * 0.5f);

            bool shouldWarn = overlappingVehiclesCount > 0 && speedKmh > 6f;
            if (shouldWarn != warningVisible)
            {
                warningVisible = shouldWarn;
                SafeGapWarningChanged?.Invoke(warningVisible);
            }

            if (shouldWarn)
            {
                tailgateTimer += Time.deltaTime;
                if (tailgateTimer > maxTailgateSeconds && cooldownTimer <= 0f)
                {
                    TriggerTailgatePenalty("Tailgating / Unsafe Following Distance! Maintain a 2-second braking gap! (-20 pts)");
                }
            }
            else
            {
                tailgateTimer = Mathf.Max(0f, tailgateTimer - Time.deltaTime * 2f);
            }
        }

        private void OnBikeCollided(Collision2D collision)
        {
            if (cooldownTimer > 0f) return;
            if (collision.gameObject.GetComponent<Level12ArterialTrafficVehicle>() != null
                || collision.gameObject.GetComponent<HazardObstacleVehicle>() != null)
            {
                TriggerTailgatePenalty("Rear-End / Proximity Violation! Brake early and maintain a 2-second gap! (-20 pts)");
            }
        }

        private void TriggerTailgatePenalty(string msg)
        {
            HasTailgated = true;
            cooldownTimer = violationCooldown;
            tailgateTimer = 0f;
            levelUI?.ReportRuleViolation(msg, 20);
            TailgatingViolated?.Invoke();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsTrafficVehicle(other)) overlappingVehiclesCount++;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsTrafficVehicle(other)) overlappingVehiclesCount = Mathf.Max(0, overlappingVehiclesCount - 1);
        }

        private static bool IsTrafficVehicle(Collider2D other)
        {
            return other.GetComponent<Level12ArterialTrafficVehicle>() != null
                || other.GetComponent<HazardObstacleVehicle>() != null;
        }
    }
}
