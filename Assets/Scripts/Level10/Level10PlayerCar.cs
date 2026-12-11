using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TrafficTown2D.Core;
using TrafficTown2D.Player;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Player vehicle controller for Level 10: Railway Level Crossing Master.
    /// Supports WASD/Arrow driving, Space braking, Q/E Look Left/Right + Signals,
    /// R rapid ignition restart during engine stall, and F abandon-vehicle evacuation.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Level10PlayerCar : MonoBehaviour
    {
        [Header("Driving Tuning")]
        [SerializeField] private float maxSpeed = 8.4f;        // ~42 km/h
        [SerializeField] private float acceleration = 6.2f;
        [SerializeField] private float brakingRate = 10.5f;
        [SerializeField] private float naturalDrag = 3.6f;
        [SerializeField] private float steeringSpeed = 135f;
        [SerializeField] private float maxReverseSpeed = 3.2f;
        [SerializeField] private float speedLimitKmh = 40f;

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer[] brakeLights;
        [SerializeField] private Transform evacuatedDriverTransform;
        [SerializeField] private CarIndicatorController indicatorController;

        private Rigidbody2D rb;
        private float forwardSpeed;
        private float throttleInput;
        private float steerInput;
        private bool isHandbraking;
        private bool isBraking;
        private bool isReversing;
        private bool isControlEnabled = true;
        private readonly VehicleReverseHelper reverseHelper = new VehicleReverseHelper();
        private bool isStalled;
        private bool hasEvacuated;
        private float lookPanOffsetX;
        private float lookPanResetTimer;

        private bool evacuateRunning;
        private Vector3 evacuateTarget;

        public float ForwardSpeed => forwardSpeed;
        public float CurrentSpeedKmh => Mathf.Abs(forwardSpeed) * 5f;
        public float SpeedLimitKmh => speedLimitKmh;
        public bool IsStopped => Mathf.Abs(forwardSpeed) * 5f <= 0.65f;
        public bool IsStalled => isStalled;
        public bool HasEvacuated => hasEvacuated;
        public float LookPanOffsetX => lookPanOffsetX;
        public Transform EvacuatedDriverTransform => evacuatedDriverTransform;

        public event Action<float, float> SpeedChanged;
        public event Action<string> StatusGearChanged;
        public event Action LookLeftPressed;
        public event Action LookRightPressed;
        public event Action RestartKeyTapped;
        public event Action EvacuateKeyPressed;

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
        }

        public void SetBrakeLights(SpriteRenderer[] lights)
        {
            brakeLights = lights;
        }

        public void SetEvacuatedDriver(Transform driverTr)
        {
            evacuatedDriverTransform = driverTr;
            if (evacuatedDriverTransform != null)
            {
                evacuatedDriverTransform.gameObject.SetActive(false);
            }
        }

        /// <summary>Resets player car position, speed, stall state, and driver evacuation for Retry.</summary>
        public void ResetToStart(Vector3 spawnPos)
        {
            isControlEnabled = true;
            isStalled = false;
            hasEvacuated = false;
            evacuateRunning = false;
            forwardSpeed = 0f;
            throttleInput = 0f;
            steerInput = 0f;
            isHandbraking = false;
            lookPanOffsetX = 0f;
            lookPanResetTimer = 0f;

            transform.position = spawnPos;
            transform.rotation = Quaternion.identity;
            if (rb != null)
            {
                rb.position = spawnPos;
                rb.rotation = 0f;
                rb.linearVelocity = Vector2.zero;
            }

            if (evacuatedDriverTransform != null)
            {
                evacuatedDriverTransform.gameObject.SetActive(false);
            }

            indicatorController?.CancelSignals();
            UpdateBrakeLights(false);
            SpeedChanged?.Invoke(0f, speedLimitKmh);
            StatusGearChanged?.Invoke("PARKED");
        }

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

        public void StopCarImmediate()
        {
            forwardSpeed = 0f;
            throttleInput = 0f;
            steerInput = 0f;
            isHandbraking = true;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            SpeedChanged?.Invoke(0f, speedLimitKmh);
        }

        /// <summary>Triggers the scripted engine stall for Mission 6.</summary>
        public void TriggerEngineStall()
        {
            isStalled = true;
            forwardSpeed = 0f;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            StatusGearChanged?.Invoke("STALLED!");
        }

        /// <summary>Restores ignition after rapid [R] taps in Mission 6.</summary>
        public void RecoverFromStall()
        {
            isStalled = false;
            isControlEnabled = true;
            StatusGearChanged?.Invoke("DRIVE");
        }

        /// <summary>Abandons vehicle in Mission 6 and runs the driver behind the safety barrier.</summary>
        public void ExecuteDriverEvacuation(Vector3 safeTargetWorldPos)
        {
            if (hasEvacuated) return;
            hasEvacuated = true;
            isStalled = true;
            isControlEnabled = false;
            forwardSpeed = 0f;
            if (rb != null) rb.linearVelocity = Vector2.zero;

            if (evacuatedDriverTransform != null)
            {
                evacuatedDriverTransform.position = transform.position + new Vector3(-0.9f, -0.4f, 0f);
                evacuatedDriverTransform.rotation = Quaternion.Euler(0f, 0f, 180f);
                evacuatedDriverTransform.gameObject.SetActive(true);
            }
            evacuateTarget = safeTargetWorldPos;
            evacuateRunning = true;
            StatusGearChanged?.Invoke("EVACUATED");
        }

        private void Update()
        {
            if (evacuateRunning && evacuatedDriverTransform != null)
            {
                evacuatedDriverTransform.position = Vector3.MoveTowards(
                    evacuatedDriverTransform.position,
                    evacuateTarget,
                    5.2f * Time.deltaTime);
                if (Vector3.Distance(evacuatedDriverTransform.position, evacuateTarget) < 0.08f)
                {
                    evacuateRunning = false;
                }
            }

            if (lookPanResetTimer > 0f)
            {
                lookPanResetTimer -= Time.deltaTime;
                if (lookPanResetTimer <= 0f)
                {
                    lookPanOffsetX = 0f;
                }
            }

            bool isPaused = GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing;
            if (isPaused)
            {
                throttleInput = 0f;
                steerInput = 0f;
                return;
            }

            ReadSpecialActionKeys();

            if (!isControlEnabled || isStalled || hasEvacuated)
            {
                throttleInput = 0f;
                steerInput = 0f;
                isBraking = false;
                isReversing = false;
                UpdateBrakeLights(true);
                reverseHelper.UpdateReverseLights(transform, false, false);
                GameInputHelper.SetActiveVehicleTelemetry(false, CurrentSpeedKmh);
                SpeedChanged?.Invoke(CurrentSpeedKmh, speedLimitKmh);
                StatusGearChanged?.Invoke(hasEvacuated ? "EVACUATED" : (isStalled ? "STALLED!" : "HOLD"));
                return;
            }

            ReadDriveInputs();
            bool reverseLightsOn = isReversing || forwardSpeed < -0.05f;
            UpdateBrakeLights(isHandbraking || isBraking);
            reverseHelper.UpdateReverseLights(transform, reverseLightsOn, false);
            GameInputHelper.SetActiveVehicleTelemetry(reverseLightsOn, CurrentSpeedKmh);
            SpeedChanged?.Invoke(CurrentSpeedKmh, speedLimitKmh);

            string gear = isHandbraking
                ? "BRAKE"
                : (reverseLightsOn ? "REVERSE" : (CurrentSpeedKmh < 0.8f ? "PARKED" : "DRIVE"));
            StatusGearChanged?.Invoke(gear);
        }

        private void OnDisable()
        {
            GameInputHelper.ClearActiveVehicleTelemetry();
        }

        private void FixedUpdate()
        {
            bool isPaused = GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing;
            if (isPaused || !isControlEnabled || isStalled || hasEvacuated)
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, brakingRate * 2f * Time.fixedDeltaTime);
                if (Mathf.Abs(forwardSpeed) < 0.05f) forwardSpeed = 0f;
                if (rb != null) rb.linearVelocity = (Vector2)transform.up * forwardSpeed;
                return;
            }

            ApplyDrivingPhysics();
            ClampToRoadCorridor();
            CheckWrongLaneDriving();
        }

        private float nextWrongLanePenaltyTime;
        private float signaledOvertakeTimer;

        private void CheckWrongLaneDriving()
        {
            if (rb == null || Mathf.Abs(forwardSpeed) < 0.35f)
            {
                signaledOvertakeTimer = 0f;
                return;
            }

            float centerX = Level10Layout.GetRoadCenterXAtY(rb.position.y);
            if (rb.position.x > centerX + 0.45f)
            {
                var ind = GetComponent<TrafficTown2D.Player.CarIndicatorController>();
                if (ind != null && ind.RightSignalActive)
                {
                    signaledOvertakeTimer += Time.fixedDeltaTime;
                    if (signaledOvertakeTimer < 3.0f) return;
                }

                if (Time.unscaledTime >= nextWrongLanePenaltyTime)
                {
                    nextWrongLanePenaltyTime = Time.unscaledTime + 2.5f;
                    const string msg = "Wrong Lane! Keep to your designated lane.";
                    var levelUI = UnityEngine.Object.FindAnyObjectByType<TrafficTown2D.UI.LevelUIController>();
                    if (levelUI != null)
                    {
                        levelUI.ReportRuleViolation(msg, 10);
                    }
                    else if (Level10SafetyManager.Instance != null)
                    {
                        Level10SafetyManager.Instance.TryApplyPenalty("wrong_lane", 2.5f, 10, 8f, msg);
                    }
                }
            }
            else
            {
                signaledOvertakeTimer = 0f;
            }
        }

        private void ReadSpecialActionKeys()
        {
            var kb = Keyboard.current;
            bool qDown = (kb != null ? kb.qKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.Q)) || GameInputHelper.WasVirtualQDown();
            bool eDown = (kb != null ? kb.eKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.E)) || GameInputHelper.WasVirtualEDown();
            bool rDown = (kb != null ? kb.rKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.R)) || GameInputHelper.WasVirtualRDown();
            bool fDown = (kb != null ? kb.fKey.wasPressedThisFrame : Input.GetKeyDown(KeyCode.F)) || GameInputHelper.WasVirtualFDown();

            if (qDown)
            {
                lookPanOffsetX = -6.2f;
                lookPanResetTimer = 1.5f;
                LookLeftPressed?.Invoke();
            }
            if (eDown)
            {
                lookPanOffsetX = 6.2f;
                lookPanResetTimer = 1.5f;
                LookRightPressed?.Invoke();
            }
            if (rDown)
            {
                RestartKeyTapped?.Invoke();
            }
            if (fDown)
            {
                EvacuateKeyPressed?.Invoke();
            }
        }

        private void ReadDriveInputs()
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
            else
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) throttleInput += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) throttleInput -= 1f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) steerInput += 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) steerInput -= 1f;
                if (Input.GetKey(KeyCode.Space)) isHandbraking = true;
            }

            float vVert = GameInputHelper.GetVirtualVertical();
            float vHoriz = GameInputHelper.GetVirtualHorizontal();
            if (Mathf.Abs(vVert) > 0.01f) throttleInput = Mathf.Clamp(throttleInput + vVert, -1f, 1f);
            if (Mathf.Abs(vHoriz) > 0.01f) steerInput = Mathf.Clamp(steerInput - vHoriz, -1f, 1f);
            if (GameInputHelper.IsVirtualBrakeHeld())
            {
                throttleInput = -1f;
            }
        }

        private void ApplyDrivingPhysics()
        {
            float reverseCap = Mathf.Min(maxReverseSpeed, VehicleReverseHelper.CarMaxReverseSpeedUnits);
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
                out isReversing);

            if (Mathf.Abs(steerInput) > 0.05f)
            {
                float speedFactor = Mathf.Clamp(Mathf.Abs(forwardSpeed) / 2.2f, 0.25f, 1f);
                float dir = reverseHelper.GetSteeringDirection(forwardSpeed);
                rb.rotation += steerInput * steeringSpeed * speedFactor * dir * Time.fixedDeltaTime;
            }

            rb.linearVelocity = (Vector2)transform.up * forwardSpeed;
        }

        private void ClampToRoadCorridor()
        {
            if (rb == null) return;
            Vector2 pos = rb.position;
            float clampedY = Mathf.Clamp(pos.y, -18f, 398f);
            float centerX = Level10Layout.GetRoadCenterXAtY(clampedY);
            float minX = centerX - 3.25f;
            float maxX = centerX + 3.25f;
            float clampedX = Mathf.Clamp(pos.x, minX, maxX);

            if (!Mathf.Approximately(clampedX, pos.x) || !Mathf.Approximately(clampedY, pos.y))
            {
                rb.position = new Vector2(clampedX, clampedY);
                if (!Mathf.Approximately(clampedX, pos.x))
                {
                    forwardSpeed *= 0.85f;
                }
            }
        }

        private void UpdateBrakeLights(bool active)
        {
            if (brakeLights == null) return;
            Color c = active ? new Color(1f, 0.16f, 0.16f, 1f) : new Color(0.5f, 0.1f, 0.1f, 0.7f);
            for (int i = 0; i < brakeLights.Length; i++)
            {
                if (brakeLights[i] != null) brakeLights[i].color = c;
            }
        }
    }
}
