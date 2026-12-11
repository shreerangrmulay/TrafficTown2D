using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TrafficTown2D.Core;
using TrafficTown2D.Player;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Responsive 2D top-down two-wheeler (motorcycle/scooter) controller for Level 11.
    /// Features a narrower collider, brisk acceleration, tight turning radius,
    /// CarIndicatorController integration (Q/E & Z/X), keyboard + GameInputHelper touch support,
    /// and helmet-gating hooks.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class BikeController : MonoBehaviour
    {
        [Header("Two-Wheeler Physics")]
        [SerializeField] private float maxSpeed = 12.2f;        // ~61 km/h (allows exceeding 40 km/h checkpoint)
        [SerializeField] private float acceleration = 8.4f;
        [SerializeField] private float brakingRate = 19.5f;
        [SerializeField] private float naturalDrag = 4.8f;
        [SerializeField] private float steeringSpeed = 195f;    // Tighter turning radius than a car
        [SerializeField] private float maxReverseSpeed = 2.6f;
        [SerializeField] private float speedLimitKmh = 40f;

        [Header("References")]
        [SerializeField] private CarIndicatorController indicatorController;
        [SerializeField] private SpriteRenderer brakeLight;

        private Rigidbody2D rb;
        private float forwardSpeed;
        private float throttleInput;
        private float steerInput;
        private bool isHandbraking;
        private bool isBraking;
        private bool isReversing;
        private bool isControlEnabled = true;
        private float collisionCooldown;
        private readonly VehicleReverseHelper reverseHelper = new VehicleReverseHelper();

        public float ForwardSpeed => forwardSpeed;
        public float CurrentSpeedKmh => Mathf.Abs(forwardSpeed) * 5f;
        public float SpeedLimitKmh => speedLimitKmh;
        public bool IsStopped => Mathf.Abs(forwardSpeed) < 0.5f;
        public bool IsFullyStopped => Mathf.Abs(forwardSpeed) < 0.3f;
        public bool IsControlEnabled => isControlEnabled;

        public CarIndicatorController IndicatorController => indicatorController;
        public bool LeftSignalActive => indicatorController != null && indicatorController.LeftSignalActive;
        public bool RightSignalActive => indicatorController != null && indicatorController.RightSignalActive;

        /// <summary>Optional custom corridor clamp override (e.g. Level 12 3-lane vertical road).</summary>
        public Func<Vector2, Vector2> CustomCorridorClamp;
        /// <summary>Optional pre-ride gate (e.g. blocks forward motion until rider equips helmet).</summary>
        public Func<bool> CanAccelerateForward;
        public event Action BlockedForwardAttempt;
        public event Action<float, float> SpeedChanged;
        public event Action<int> TurnSignalChanged;
        public event Action<Collision2D> BikeCollided;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }

            if (indicatorController == null) indicatorController = GetComponent<CarIndicatorController>();
            if (indicatorController == null) indicatorController = gameObject.AddComponent<CarIndicatorController>();

            if (indicatorController != null)
            {
                // Reserve H key exclusively for Helmet in Level 11 and disable legacy navy indicator card
                indicatorController.SetAllowHazardKeyH(false);
                indicatorController.SetAutoCreateLegacyIndicatorHud(false);
                indicatorController.TurnSignalChanged -= HandleIndicatorChanged;
                indicatorController.TurnSignalChanged += HandleIndicatorChanged;
            }
        }

        private void OnDestroy()
        {
            if (indicatorController != null)
            {
                indicatorController.TurnSignalChanged -= HandleIndicatorChanged;
            }
        }

        private void HandleIndicatorChanged(int signal) => TurnSignalChanged?.Invoke(signal);

        public void SetBrakeLight(SpriteRenderer sr) => brakeLight = sr;

        public void SetControlEnabled(bool enabled)
        {
            isControlEnabled = enabled;
            if (!enabled)
            {
                throttleInput = 0f;
                steerInput = 0f;
                isHandbraking = false;
            }
        }

        public void StopImmediate()
        {
            forwardSpeed = 0f;
            throttleInput = 0f;
            steerInput = 0f;
            isHandbraking = true;
            isBraking = false;
            isReversing = false;
            reverseHelper.Reset();
            if (rb != null) rb.linearVelocity = Vector2.zero;
            SpeedChanged?.Invoke(0f, speedLimitKmh);
        }

        private void OnDisable()
        {
            GameInputHelper.ClearActiveVehicleTelemetry();
        }

        public void CancelSignals() => indicatorController?.CancelSignals();
        public void ToggleLeftSignal() => indicatorController?.ToggleLeft();
        public void ToggleRightSignal() => indicatorController?.ToggleRight();

        private void Update()
        {
            bool paused = Time.timeScale <= 0.01f
                || (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing);

            if (!isControlEnabled || paused)
            {
                throttleInput = 0f;
                steerInput = 0f;
                isHandbraking = false;
                isBraking = false;
                isReversing = false;
                UpdateBrakeLightVisual();
                reverseHelper.UpdateReverseLights(transform, false, true);
                GameInputHelper.SetActiveVehicleTelemetry(false, CurrentSpeedKmh);
                SpeedChanged?.Invoke(CurrentSpeedKmh, speedLimitKmh);
                return;
            }

            ReadInputs();
            UpdateBrakeLightVisual();
            bool reverseLightsOn = isReversing || forwardSpeed < -0.05f;
            reverseHelper.UpdateReverseLights(transform, reverseLightsOn, true);
            GameInputHelper.SetActiveVehicleTelemetry(reverseLightsOn, CurrentSpeedKmh);
            if (collisionCooldown > 0f) collisionCooldown -= Time.deltaTime;
            SpeedChanged?.Invoke(CurrentSpeedKmh, speedLimitKmh);
        }

        private void FixedUpdate()
        {
            bool paused = Time.timeScale <= 0.01f
                || (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing);

            if (!isControlEnabled || paused)
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, brakingRate * 2f * Time.fixedDeltaTime);
                if (Mathf.Abs(forwardSpeed) < 0.05f) forwardSpeed = 0f;
                if (rb != null) rb.linearVelocity = (Vector2)transform.up * forwardSpeed;
                return;
            }

            ApplyBikePhysics();
            ClampToCorridor();
        }

        private void ReadInputs()
        {
            throttleInput = 0f;
            steerInput = 0f;
            isHandbraking = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttleInput += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttleInput -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steerInput += 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steerInput -= 1f;
                if (kb.spaceKey.isPressed) isHandbraking = true;
            }

            if (Mathf.Approximately(throttleInput, 0f) && Mathf.Approximately(steerInput, 0f))
            {
                try
                {
                    if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) throttleInput += 1f;
                    if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) throttleInput -= 1f;
                    if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steerInput += 1f;
                    if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steerInput -= 1f;
                    if (Input.GetKey(KeyCode.Space)) isHandbraking = true;
                }
                catch { }
            }

            // Touch / Mobile WebGL virtual inputs
            float vVert = GameInputHelper.GetVirtualVertical();
            float vHoriz = GameInputHelper.GetVirtualHorizontal();
            if (Mathf.Abs(vVert) > 0.01f) throttleInput = Mathf.Clamp(throttleInput + vVert, -1f, 1f);
            if (Mathf.Abs(vHoriz) > 0.01f) steerInput = Mathf.Clamp(steerInput - vHoriz, -1f, 1f);
            if (GameInputHelper.IsVirtualBrakeHeld())
            {
                throttleInput = -1f;
            }
        }

        private void ApplyBikePhysics()
        {
            float reverseCap = Mathf.Min(maxReverseSpeed, VehicleReverseHelper.BikeMaxReverseSpeedUnits);
            reverseHelper.StepPhysics(
                ref forwardSpeed,
                throttleInput > 0.05f,
                throttleInput < -0.05f,
                isHandbraking,
                maxSpeed,
                reverseCap,
                acceleration,
                brakingRate,
                naturalDrag,
                Time.fixedDeltaTime,
                out isBraking,
                out isReversing,
                CanAccelerateForward,
                () => BlockedForwardAttempt?.Invoke());

            float dir = reverseHelper.GetSteeringDirection(forwardSpeed);
            if (Mathf.Abs(steerInput) > 0.05f && Mathf.Abs(forwardSpeed) > 0.08f)
            {
                float speedFactor = Mathf.Clamp(Mathf.Abs(forwardSpeed) / 2.0f, 0.35f, 1f);
                rb.rotation += steerInput * steeringSpeed * speedFactor * dir * Time.fixedDeltaTime;
            }
            else if (Mathf.Abs(steerInput) > 0.05f && Mathf.Abs(throttleInput) > 0.05f)
            {
                rb.rotation += steerInput * (steeringSpeed * 0.35f) * dir * Time.fixedDeltaTime;
            }

            rb.linearVelocity = (Vector2)transform.up * forwardSpeed;
        }

        private void ClampToCorridor()
        {
            if (rb == null) return;
            Vector2 pos = rb.position;

            if (CustomCorridorClamp != null)
            {
                Vector2 customClamped = CustomCorridorClamp(pos);
                if (!Mathf.Approximately(customClamped.x, pos.x) || !Mathf.Approximately(customClamped.y, pos.y))
                {
                    rb.position = customClamped;
                    forwardSpeed *= 0.85f;
                }
                return;
            }

            float clampedX = Mathf.Clamp(pos.x, -30f, 146f);

            // Indian LHT: Allow entering the 3 top/left-curb bays seamlessly while keeping bike off sidewalks elsewhere
            bool inStartBay = clampedX >= -29f && clampedX <= -16f;
            bool inPillionBay = clampedX >= 15f && clampedX <= 29f;
            bool inDestBay = clampedX >= 123f && clampedX <= 139f;

            float minY = -3.25f;
            float maxY = (inStartBay || inPillionBay || inDestBay) ? 5.85f : 3.25f;
            float clampedY = Mathf.Clamp(pos.y, minY, maxY);

            if (!Mathf.Approximately(clampedX, pos.x) || !Mathf.Approximately(clampedY, pos.y))
            {
                rb.position = new Vector2(clampedX, clampedY);
                if (!Mathf.Approximately(clampedY, pos.y)) forwardSpeed *= 0.8f;
            }
        }

        private void UpdateBrakeLightVisual()
        {
            if (brakeLight == null) return;
            bool braking = isHandbraking || isBraking;
            brakeLight.color = braking ? new Color(1f, 0.16f, 0.16f, 1f) : new Color(0.45f, 0.08f, 0.08f, 0.7f);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            ApplySolidContactPushback(collision);
            if (collisionCooldown > 0f) return;
            collisionCooldown = 0.8f;
            forwardSpeed = -Mathf.Clamp(Mathf.Abs(forwardSpeed) * 0.35f, 0.8f, 2.5f);
            if (rb != null) rb.linearVelocity = (Vector2)transform.up * forwardSpeed;
            BikeCollided?.Invoke(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            ApplySolidContactPushback(collision);
        }

        private void ApplySolidContactPushback(Collision2D collision)
        {
            if (rb == null || collision == null || collision.contactCount == 0) return;
            Vector2 normal = collision.GetContact(0).normal;
            if (normal.sqrMagnitude < 0.001f) return;
            rb.position += normal * 0.06f;
            if (Vector2.Dot((Vector2)transform.up * forwardSpeed, normal) < 0f)
            {
                forwardSpeed = Mathf.Min(0f, forwardSpeed);
            }
        }
    }
}
