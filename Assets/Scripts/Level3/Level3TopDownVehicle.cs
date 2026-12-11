using UnityEngine;

namespace TrafficTown2D.Level3
{
    public enum VehicleCategory
    {
        Sedan,
        Taxi,
        Bus,
        Ambulance
    }

    [RequireComponent(typeof(Rigidbody2D))]
    public class Level3TopDownVehicle : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private VehicleCategory category = VehicleCategory.Sedan;
        [SerializeField] private float speed = 4f;
        [SerializeField] private Vector2 moveDirection = Vector2.up;
        [SerializeField] private float frontSensorDistance = 2.4f;
        [SerializeField] private LayerMask obstacleLayers;

        [Header("Emergency Vehicle Visuals")]
        [SerializeField] private SpriteRenderer beaconBlue;
        [SerializeField] private SpriteRenderer beaconRed;
        [SerializeField] private float beaconFlashRate = 8f;

        private Rigidbody2D rb;
        private bool isBlocked;
        private bool isStoppedBySignal;
        private bool isCollidingWithPlayer;
        private Transform blockedPlayerTransform;
        private Rigidbody2D blockedPlayerRb;
        private float savedPlayerDamping = -1f;
        private float savedOwnDamping;
        private float nextAmbulancePenaltyTime;
        private float currentRuntimeSpeed;
        private bool wasPausedForPlayerYield;
        private float beaconTimer;
        private Vector3 spawnPosition;
        private float travelDistanceMax = 120f;
        private Level3TrafficLight cachedTrafficLight;
        private bool hasExplicitSignalOverride;

        public VehicleCategory Category => category;
        public float Speed => speed;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            savedOwnDamping = rb.linearDamping;
            spawnPosition = transform.position;
        }

        private void Start()
        {
            if (moveDirection.sqrMagnitude > 0.01f)
            {
                // Align visual rotation to movement direction
                float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg - 90f;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void Update()
        {
            UpdateCrossTrafficSignalStop();
            CheckFrontObstacle();
            UpdateEmergencyBeacons();

            // Wrap cross-traffic smoothly or recycle non-cross vehicles if travelled too far
            bool isCrossTraffic = category != VehicleCategory.Ambulance && Mathf.Abs(moveDirection.x) > 0.5f;
            if (isCrossTraffic)
            {
                if (moveDirection.x > 0f && transform.position.x > 18f)
                {
                    transform.position = new Vector3(-16f, transform.position.y, transform.position.z);
                }
                else if (moveDirection.x < 0f && transform.position.x < -18f)
                {
                    transform.position = new Vector3(16f, transform.position.y, transform.position.z);
                }
            }
            else if (Vector3.Distance(transform.position, spawnPosition) > travelDistanceMax)
            {
                gameObject.SetActive(false);
            }
        }

        private void UpdateCrossTrafficSignalStop()
        {
            if (hasExplicitSignalOverride || category == VehicleCategory.Ambulance) return;
            if (Mathf.Abs(moveDirection.x) <= 0.5f) return;

            if (cachedTrafficLight == null)
            {
                cachedTrafficLight = Object.FindAnyObjectByType<Level3TrafficLight>();
                if (cachedTrafficLight == null) return;
            }

            // Cross-traffic moves along X: Eastbound (+X) stops before X = -4.2, Westbound (-X) stops before X = +4.2
            float dirX = Mathf.Sign(moveDirection.x);
            float stopX = dirX > 0f ? -4.2f : 4.2f;
            float frontX = transform.position.x + dirX * 1.35f;
            float signedDistToStop = (stopX - frontX) * dirX;

            if (cachedTrafficLight.CrossTrafficState != SignalState.Green)
            {
                // Stop if approaching stop line and not yet inside the intersection box
                isStoppedBySignal = signedDistToStop >= -0.25f && signedDistToStop <= 9.5f;
            }
            else
            {
                isStoppedBySignal = false;
            }
        }

        private void FixedUpdate()
        {
            UpdatePlayerYieldClearance();

            if (isBlocked || isStoppedBySignal || isCollidingWithPlayer)
            {
                currentRuntimeSpeed = 0f;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            else
            {
                currentRuntimeSpeed = Mathf.MoveTowards(currentRuntimeSpeed, speed, Mathf.Max(speed * 1.4f, 6f) * Time.fixedDeltaTime);
                rb.linearVelocity = moveDirection.normalized * currentRuntimeSpeed;
            }
        }

        private void UpdatePlayerYieldClearance()
        {
            if (!isCollidingWithPlayer) return;

            if (blockedPlayerTransform == null)
            {
                ReleasePlayerBlock();
                return;
            }

            float lateralGap = Mathf.Abs(blockedPlayerTransform.position.x - transform.position.x);
            float dist = Vector2.Distance(blockedPlayerTransform.position, transform.position);
            bool pulledAside = lateralGap > 1.55f || dist > 3.6f || blockedPlayerTransform.position.y < transform.position.y - 2.6f;
            if (pulledAside)
            {
                ReleasePlayerBlock();
            }
        }

        private void ReleasePlayerBlock()
        {
            isCollidingWithPlayer = false;
            rb.linearDamping = savedOwnDamping;
            if (blockedPlayerRb != null && savedPlayerDamping >= 0f)
            {
                blockedPlayerRb.linearDamping = savedPlayerDamping;
            }
            blockedPlayerTransform = null;
            blockedPlayerRb = null;
            savedPlayerDamping = -1f;

            if (category == VehicleCategory.Ambulance && wasPausedForPlayerYield)
            {
                wasPausedForPlayerYield = false;
                ReportAmbulanceYieldCleared();
            }
        }

        private static void ReportAmbulanceYieldCleared()
        {
            const string msg = "Good! You pulled aside—ambulance passing cleanly.";
            var l3UI = Object.FindAnyObjectByType<Level3UIController>();
            if (l3UI != null) { l3UI.ShowFeedback(msg, false); return; }

            var l4UI = Object.FindAnyObjectByType<TrafficTown2D.Level4.Level4UIController>();
            if (l4UI != null) { l4UI.ShowFeedback(msg, true); return; }

            var fb = Object.FindAnyObjectByType<TrafficTown2D.UI.FeedbackController>();
            if (fb != null) fb.Show(msg);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandlePlayerImpact(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandlePlayerImpact(collision.collider);
        }

        private void HandlePlayerImpact(Collider2D other)
        {
            if (other == null) return;
            Level3PlayerCar playerCar = other.GetComponentInParent<Level3PlayerCar>();
            if (playerCar == null && !other.CompareTag("Player")) return;

            Transform playerTr = playerCar != null ? playerCar.transform : other.transform;
            Rigidbody2D playerRb = playerCar != null ? playerCar.GetComponent<Rigidbody2D>() : other.attachedRigidbody;

            // Halt forward push on both vehicles immediately
            isCollidingWithPlayer = true;
            wasPausedForPlayerYield = true;
            blockedPlayerTransform = playerTr;
            currentRuntimeSpeed = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.linearDamping = 25f;

            if (playerRb != null)
            {
                if (blockedPlayerRb != playerRb)
                {
                    blockedPlayerRb = playerRb;
                    savedPlayerDamping = playerRb.linearDamping;
                }
                playerRb.linearVelocity = Vector2.zero;
                playerRb.angularVelocity = 0f;
                playerRb.linearDamping = Mathf.Max(playerRb.linearDamping, 20f);
            }

            if (category == VehicleCategory.Ambulance && Time.unscaledTime >= nextAmbulancePenaltyTime)
            {
                nextAmbulancePenaltyTime = Time.unscaledTime + 2.5f;
                ReportAmbulanceCollisionPenalty();
            }
        }

        private static void ReportAmbulanceCollisionPenalty()
        {
            const string msg = "Emergency Vehicle! Pull over to the left shoulder and stop to let the ambulance pass.";

            var levelUI = Object.FindAnyObjectByType<TrafficTown2D.UI.LevelUIController>();
            if (levelUI != null)
            {
                levelUI.ReportRuleViolation(msg, 10);
                return;
            }

            var l3Mgr = Object.FindAnyObjectByType<Level3MissionManager>();
            if (l3Mgr != null)
            {
                l3Mgr.DeductSafety(10, msg);
                return;
            }

            var l4Mgr = Object.FindAnyObjectByType<TrafficTown2D.Level4.NightMissionManager>();
            if (l4Mgr != null)
            {
                l4Mgr.DeductScore(10, msg);
                return;
            }

            var l3UI = Object.FindAnyObjectByType<Level3UIController>();
            if (l3UI != null) { l3UI.ShowFeedback(msg, true); return; }

            var l4UI = Object.FindAnyObjectByType<TrafficTown2D.Level4.Level4UIController>();
            if (l4UI != null) { l4UI.ShowFeedback(msg, false); }
        }

        private void CheckFrontObstacle()
        {
            Vector2 dir = moveDirection.sqrMagnitude > 0.001f ? moveDirection.normalized : Vector2.up;
            Vector2 origin = (Vector2)transform.position + dir * 1.15f;
            float castDist = Mathf.Max(frontSensorDistance, 2.2f);
            Vector2 boxSize = new Vector2(1.3f, 0.75f);
            float boxAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;

            RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, boxSize, boxAngle, dir, castDist);
            bool blockedAhead = false;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger || col.gameObject == gameObject) continue;
                if (col.transform.IsChildOf(transform)) continue;

                Level3PlayerCar player = col.GetComponentInParent<Level3PlayerCar>();
                if (player != null || col.CompareTag("Player"))
                {
                    float lateralGap = Mathf.Abs(player != null ? player.transform.position.x - transform.position.x : col.transform.position.x - transform.position.x);
                    if (lateralGap < 1.50f)
                    {
                        blockedAhead = true;
                        break;
                    }
                    continue;
                }

                if (col.GetComponentInParent<Level3TopDownVehicle>() != null)
                {
                    blockedAhead = true;
                    break;
                }

                if (obstacleLayers != 0 && ((1 << col.gameObject.layer) & obstacleLayers) != 0)
                {
                    blockedAhead = true;
                    break;
                }
            }

            isBlocked = blockedAhead;
        }

        private void UpdateEmergencyBeacons()
        {
            if (category != VehicleCategory.Ambulance) return;

            beaconTimer += Time.deltaTime * beaconFlashRate;
            bool state = Mathf.FloorToInt(beaconTimer) % 2 == 0;

            if (beaconRed != null)
            {
                beaconRed.color = state ? new Color(1f, 0.1f, 0.1f, 1f) : new Color(0.3f, 0f, 0f, 0.4f);
            }
            if (beaconBlue != null)
            {
                beaconBlue.color = !state ? new Color(0.1f, 0.5f, 1f, 1f) : new Color(0f, 0.1f, 0.3f, 0.4f);
            }
        }

        public void SetMovement(Vector2 direction, float targetSpeed)
        {
            moveDirection = direction.normalized;
            speed = targetSpeed;
            float angle = Mathf.Atan2(moveDirection.y, moveDirection.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        public void SetStoppedBySignal(bool stop)
        {
            hasExplicitSignalOverride = stop;
            isStoppedBySignal = stop;
        }

        public void SetBeacons(SpriteRenderer red, SpriteRenderer blue)
        {
            beaconRed = red;
            beaconBlue = blue;
        }
    }
}
