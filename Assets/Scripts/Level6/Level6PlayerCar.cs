using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TrafficTown2D.Core;
using TrafficTown2D.Player;

namespace TrafficTown2D.Level6
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class Level6PlayerCar : MonoBehaviour
    {
        [Header("Driving Physics")]
        [SerializeField, Min(1f)] private float maxSpeed = 8.5f;          // 8.5 units/s ~= 42 km/h
        [SerializeField, Min(1f)] private float acceleration = 5.2f;      // Base acceleration
        [SerializeField, Min(1f)] private float brakingRate = 8.5f;       // Base braking rate
        [SerializeField, Min(1f)] private float naturalDrag = 3.2f;       // Natural rolling resistance
        [SerializeField, Min(10f)] private float steeringSpeed = 125f;    // Base degrees per second
        [SerializeField, Min(1f)] private float maxReverseSpeed = 2.8f;   // Max reverse speed

        [Header("Environmental Adaptation")]
        [SerializeField, Range(0.1f, 1f)] private float currentGrip = 1.0f;
        [SerializeField] private Vector2 windVelocity = Vector2.zero;
        [SerializeField] private bool isFlooded = false;
        [SerializeField] private bool isMuddy = false;
        [SerializeField] private bool isOffRoad = false;
        private bool isWrongLane = false;
        private float mudRecoveryTimer = 0f;
        private float lastReportedEffectiveGrip = 1f;

        [Header("Visuals & Lighting")]
        [SerializeField] private SpriteRenderer[] brakeLights;
        [SerializeField] private SpriteRenderer[] headlights;
        [SerializeField] private Color brakeNormalColor = new Color(0.5f, 0.1f, 0.1f, 0.7f);
        [SerializeField] private Color brakeActiveColor = new Color(1f, 0.12f, 0.10f, 1f);

        [Header("Audio")]
        [SerializeField] private AudioSource engineAudio;
        private AudioSource sfxAudio;
        private static AudioClip crashClipCache;
        private static Sprite sparkSpriteCache;

        // Internal State
        private Rigidbody2D rb;
        private float forwardSpeed = 0f;
        private float throttleInput = 0f;
        private float steerInput = 0f;
        private bool isBraking = false;
        private bool isControlEnabled = true;
        private float collisionCooldown = 0f;
        private bool wasSkidding = false;

        // Public Telemetry & Properties
        public float CurrentSpeedKmh => Mathf.Abs(forwardSpeed) * 5f;
        public float ForwardSpeed => forwardSpeed;
        public bool IsStopped => Mathf.Abs(forwardSpeed) < 0.1f;
        public bool IsBraking => isBraking;
        public float CurrentGripRatio => Mathf.Clamp01(CalculateEffectiveGrip());
        public bool IsFlooded => isFlooded;
        public bool IsMuddy => isMuddy;
        public bool IsOffRoad => isOffRoad;
        public bool IsWrongLane => isWrongLane;
        public bool HazardLightsActive => indicatorController != null && indicatorController.HazardActive;
        public Rigidbody2D Body => rb;

        // Events
        public event Action<float, float> SpeedChanged;
        public event Action<float> GripChanged;
        public event Action<bool> SkidStateChanged;
        public event Action<Collision2D> CarCollided;
        public event Action<bool> BrakeChanged;
        public event Action<bool> OffRoadChanged;
        public event Action<bool> WrongLaneChanged;
        public event Action<bool> HazardLightsChanged;

        [Header("Indicators & Signals")]
        [SerializeField] private CarIndicatorController indicatorController;
        public CarIndicatorController IndicatorController => indicatorController;
        public bool LeftSignalActive => indicatorController != null && indicatorController.LeftSignalActive;
        public bool RightSignalActive => indicatorController != null && indicatorController.RightSignalActive;
        public event Action<int> TurnSignalChanged;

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
                indicatorController.TurnSignalChanged += OnIndicatorTurnSignalChanged;
            }

            sfxAudio = gameObject.AddComponent<AudioSource>();
            sfxAudio.playOnAwake = false;
            sfxAudio.loop = false;
            sfxAudio.spatialBlend = 0f;

            RoadBoundaryKeeper.AttachActivePlayerCar(gameObject);
        }

        private void OnDestroy()
        {
            if (indicatorController != null)
            {
                indicatorController.TurnSignalChanged -= OnIndicatorTurnSignalChanged;
            }
        }

        private void OnIndicatorTurnSignalChanged(int signal)
        {
            TurnSignalChanged?.Invoke(signal);
            HazardLightsChanged?.Invoke(HazardLightsActive);
        }

        public void CancelSignals()
        {
            if (indicatorController != null) indicatorController.CancelSignals();
        }

        private void Start()
        {
            isControlEnabled = true;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }
        }

        private void Update()
        {
            bool isPaused = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused;
            if (!isControlEnabled || isPaused)
            {
                throttleInput = 0f;
                steerInput = 0f;
                UpdateBrakeLights();
                SpeedChanged?.Invoke(CurrentSpeedKmh, 40f);
                if (wasSkidding)
                {
                    wasSkidding = false;
                    SkidStateChanged?.Invoke(false);
                }
                return;
            }

            ReadInput();
            UpdateBrakeLights();
            UpdateEngineAudio();

            if (collisionCooldown > 0f)
            {
                collisionCooldown -= Time.deltaTime;
            }

            SpeedChanged?.Invoke(CurrentSpeedKmh, 40f);
        }

        private void FixedUpdate()
        {
            bool isPaused = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused;
            if (!isControlEnabled || isPaused)
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, brakingRate * 2f * Time.fixedDeltaTime);
                if (Mathf.Abs(forwardSpeed) < 0.05f) forwardSpeed = 0f;
                if (rb != null) rb.linearVelocity = (Vector2)transform.up * forwardSpeed;
                return;
            }

            // Road containment & lane discipline checks
            if (Level6RoadNetwork.Instance != null)
            {
                bool onRoad = Level6RoadNetwork.Instance.IsPointOnRoad(transform.position);
                bool newlyOffRoad = !onRoad;
                if (newlyOffRoad != isOffRoad)
                {
                    isOffRoad = newlyOffRoad;
                    OffRoadChanged?.Invoke(isOffRoad);
                }

                if (isOffRoad && Level6SafetyManager.Instance != null)
                {
                    Level6SafetyManager.Instance.RegisterOffRoadTick(Time.fixedDeltaTime);
                }

                bool newlyWrongLane = !isOffRoad && forwardSpeed > 0.6f &&
                    Level6RoadNetwork.Instance.IsPointInWrongLane(transform.position, transform.up);

                if (newlyWrongLane != isWrongLane)
                {
                    isWrongLane = newlyWrongLane;
                    WrongLaneChanged?.Invoke(isWrongLane);
                    if (!isWrongLane)
                    {
                        Level6SafetyManager.Instance?.ResetWrongLaneTimer();
                    }
                }

                if (isWrongLane && Level6SafetyManager.Instance != null)
                {
                    Level6SafetyManager.Instance.RegisterWrongLaneTick(Time.fixedDeltaTime);
                }
            }

            if (!isMuddy && mudRecoveryTimer > 0f)
            {
                mudRecoveryTimer = Mathf.Max(0f, mudRecoveryTimer - Time.fixedDeltaTime);
            }

            ApplyDrivingPhysics();
            NotifyEffectiveGripIfChanged();
        }

        private float CalculateEffectiveGrip()
        {
            float effectiveGrip = currentGrip;
            if (isMuddy)
            {
                effectiveGrip = Mathf.Min(effectiveGrip, 0.35f);
            }
            else if (mudRecoveryTimer > 0f)
            {
                float mudResidueGrip = Mathf.Lerp(currentGrip, 0.35f, mudRecoveryTimer / 1.1f);
                effectiveGrip = Mathf.Min(effectiveGrip, mudResidueGrip);
            }
            if (isFlooded) effectiveGrip = Mathf.Min(effectiveGrip, 0.30f);
            if (isOffRoad) effectiveGrip = Mathf.Min(effectiveGrip, 0.35f);
            return effectiveGrip;
        }

        private void NotifyEffectiveGripIfChanged()
        {
            float eff = CalculateEffectiveGrip();
            if (Mathf.Abs(eff - lastReportedEffectiveGrip) > 0.01f)
            {
                lastReportedEffectiveGrip = eff;
                GripChanged?.Invoke(eff);
            }
        }

        private void ReadInput()
        {
            throttleInput = 0f;
            steerInput = 0f;

            // 1. Modern Input System
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttleInput += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttleInput -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steerInput += 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steerInput -= 1f;
            }

            // 2. Fallback Classic Input
            if (Mathf.Approximately(throttleInput, 0f) && Mathf.Approximately(steerInput, 0f))
            {
                try
                {
                    float v = Input.GetAxisRaw("Vertical");
                    float h = Input.GetAxisRaw("Horizontal");
                    if (Mathf.Abs(v) > 0.1f) throttleInput = Mathf.Sign(v);
                    if (Mathf.Abs(h) > 0.1f) steerInput = -Mathf.Sign(h);
                }
                catch { }
            }

            float vVert = TrafficTown2D.Core.GameInputHelper.GetVirtualVertical();
            float vHoriz = TrafficTown2D.Core.GameInputHelper.GetVirtualHorizontal();
            if (Mathf.Abs(vVert) > 0.01f) throttleInput = Mathf.Clamp(throttleInput + vVert, -1f, 1f);
            if (Mathf.Abs(vHoriz) > 0.01f) steerInput = Mathf.Clamp(steerInput - vHoriz, -1f, 1f);
            if (TrafficTown2D.Core.GameInputHelper.IsVirtualBrakeHeld())
            {
                throttleInput = forwardSpeed > 0.15f ? -1f : 0f;
            }
        }

        private void ApplyDrivingPhysics()
        {
            float effectiveGrip = CalculateEffectiveGrip();

            // Speed ceilings based on terrain (mud & flood visibly bog down and slow the vehicle)
            float effectiveMaxSpeed = maxSpeed;
            if (isFlooded) effectiveMaxSpeed = Mathf.Min(effectiveMaxSpeed, 2.8f);
            else if (isMuddy) effectiveMaxSpeed = Mathf.Min(effectiveMaxSpeed, 2.7f);
            else if (isOffRoad) effectiveMaxSpeed = Mathf.Min(effectiveMaxSpeed, 2.4f);

            // Acceleration & Braking with grip scaling
            float effectiveAccel = acceleration * (0.38f + 0.62f * effectiveGrip);
            float effectiveBraking = brakingRate * (0.35f + 0.65f * effectiveGrip);

            if (throttleInput > 0.05f)
            {
                isBraking = false;
                if (isMuddy && forwardSpeed > effectiveMaxSpeed)
                {
                    // Mud drags the car speed down immediately instead of letting it keep full speed
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, effectiveMaxSpeed, naturalDrag * 5.0f * Time.fixedDeltaTime);
                }
                else
                {
                    forwardSpeed += effectiveAccel * throttleInput * Time.fixedDeltaTime;
                    if (forwardSpeed > effectiveMaxSpeed)
                    {
                        float excessDrag = (isOffRoad || isFlooded) ? naturalDrag * 4.2f : naturalDrag * 1.5f;
                        forwardSpeed = Mathf.MoveTowards(forwardSpeed, effectiveMaxSpeed, excessDrag * Time.fixedDeltaTime);
                    }
                }
            }
            else if (throttleInput < -0.05f)
            {
                if (forwardSpeed > 0.1f)
                {
                    // Braking (increased stopping distance when grip is low!)
                    isBraking = true;
                    forwardSpeed -= effectiveBraking * Mathf.Abs(throttleInput) * Time.fixedDeltaTime;
                    if (forwardSpeed < 0f) forwardSpeed = 0f;
                }
                else
                {
                    // Reversing
                    isBraking = false;
                    forwardSpeed -= (effectiveAccel * 0.6f) * Mathf.Abs(throttleInput) * Time.fixedDeltaTime;
                    forwardSpeed = Mathf.Max(forwardSpeed, -maxReverseSpeed);
                }
            }
            else
            {
                // Coasting with surface drag
                isBraking = false;
                float drag = naturalDrag;
                if (isFlooded) drag *= 3.8f;
                else if (isMuddy) drag *= 4.0f;
                else if (isOffRoad) drag *= 3.8f;

                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, drag * Time.fixedDeltaTime);
            }

            // Steering: scales smoothly with speed, with reduced traction in mud/flood
            if (Mathf.Abs(steerInput) > 0.05f && Mathf.Abs(forwardSpeed) > 0.08f)
            {
                float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / 2.8f);
                float direction = forwardSpeed >= 0f ? 1f : -1f;
                float steerGrip = (0.48f + 0.52f * effectiveGrip);
                float rotationChange = steerInput * steeringSpeed * speedFactor * direction * steerGrip * Time.fixedDeltaTime;
                rb.rotation += rotationChange;
            }

            // Apply forward velocity + environmental lateral wind force
            Vector2 forwardDir = transform.up;
            Vector2 velocity = forwardDir * forwardSpeed;

            if (windVelocity.sqrMagnitude > 0.01f)
            {
                velocity += windVelocity * Time.fixedDeltaTime;
            }

            rb.linearVelocity = velocity;

            // Skid detection: active when hard steering at speed with reduced grip or heavy braking while turning
            bool isSkiddingNow = (effectiveGrip < 0.72f && Mathf.Abs(steerInput) > 0.45f && Mathf.Abs(forwardSpeed) > 3.6f) ||
                                 (isBraking && Mathf.Abs(steerInput) > 0.35f && Mathf.Abs(forwardSpeed) > 3.0f) ||
                                 (isMuddy && Mathf.Abs(forwardSpeed) > 3.2f);
            if (isSkiddingNow != wasSkidding)
            {
                wasSkidding = isSkiddingNow;
                SkidStateChanged?.Invoke(wasSkidding);
            }
        }

        private void UpdateBrakeLights()
        {
            if (brakeLights == null || brakeLights.Length == 0) return;

            Color targetColor = isBraking ? brakeActiveColor : brakeNormalColor;
            for (int i = 0; i < brakeLights.Length; i++)
            {
                if (brakeLights[i] != null)
                {
                    brakeLights[i].color = targetColor;
                }
            }

            BrakeChanged?.Invoke(isBraking);
        }

        private void UpdateEngineAudio()
        {
            if (engineAudio == null) return;

            if (!engineAudio.isPlaying)
            {
                engineAudio.loop = true;
                engineAudio.Play();
            }

            float normalizedSpeed = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / maxSpeed);
            engineAudio.pitch = Mathf.Lerp(0.8f, 1.6f, normalizedSpeed);
            engineAudio.volume = Mathf.Lerp(0.2f, 0.6f, normalizedSpeed + (Mathf.Abs(throttleInput) * 0.2f));
        }

        public void SetControlEnabled(bool enabled)
        {
            isControlEnabled = enabled;
            if (!enabled)
            {
                throttleInput = 0f;
                steerInput = 0f;
            }
        }

        public void StopCar()
        {
            forwardSpeed = 0f;
            throttleInput = 0f;
            steerInput = 0f;
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }

        public void Teleport(Vector2 position, float headingDeg)
        {
            StopCar();
            isFlooded = false;
            isMuddy = false;
            isOffRoad = false;
            mudRecoveryTimer = 0f;
            if (isWrongLane)
            {
                isWrongLane = false;
                WrongLaneChanged?.Invoke(false);
            }
            OffRoadChanged?.Invoke(false);

            transform.position = new Vector3(position.x, position.y, transform.position.z);
            transform.rotation = Quaternion.Euler(0f, 0f, headingDeg);
            if (rb != null)
            {
                rb.position = position;
                rb.rotation = headingDeg;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            NotifyEffectiveGripIfChanged();
        }

        public void SetGripModifier(float grip)
        {
            currentGrip = Mathf.Clamp(grip, 0.2f, 1.0f);
            float eff = CalculateEffectiveGrip();
            lastReportedEffectiveGrip = eff;
            GripChanged?.Invoke(eff);
        }

        public void SetWindVelocity(Vector2 wind)
        {
            windVelocity = wind;
        }

        public void SetTerrainConditions(bool flooded, bool muddy, bool offRoad)
        {
            isFlooded = flooded;
            if (muddy)
            {
                mudRecoveryTimer = 1.1f;
            }
            isMuddy = muddy;
            isOffRoad = offRoad;
            NotifyEffectiveGripIfChanged();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collisionCooldown > 0f) return;

            Level6TrafficVehicle aiVehicle = collision.gameObject.GetComponent<Level6TrafficVehicle>()
                ?? collision.gameObject.GetComponentInParent<Level6TrafficVehicle>();

            if (aiVehicle != null)
            {
                collisionCooldown = 1.6f;
                Vector2 contactPt = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position;
                bool isHeadOn = Vector2.Dot(transform.up, aiVehicle.transform.up) < -0.40f &&
                                (Mathf.Abs(forwardSpeed) > 2.5f || aiVehicle.CurrentSpeed > 2.0f);

                forwardSpeed *= 0.15f;
                PlayCrashSound();
                SpawnCollisionSparks(contactPt);
                Camera.main?.GetComponent<Level6CameraFollow>()?.TriggerShake(0.42f, 0.45f);

                Level6SafetyManager.Instance?.RegisterTrafficCollision(aiVehicle.VehicleLabel, isHeadOn);
                CarCollided?.Invoke(collision);
                return;
            }

            collisionCooldown = 1.4f;
            forwardSpeed *= 0.25f;
            if (collision.relativeVelocity.magnitude > 2.5f)
            {
                Vector2 contactPt = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position;
                PlayCrashSound();
                SpawnCollisionSparks(contactPt);
                Camera.main?.GetComponent<Level6CameraFollow>()?.TriggerShake(0.22f, 0.25f);
            }

            CarCollided?.Invoke(collision);
        }

        private void PlayCrashSound()
        {
            if (sfxAudio == null) return;
            if (crashClipCache == null)
            {
                int sr = 44100;
                int samples = (int)(sr * 0.28f);
                float[] data = new float[samples];
                System.Random rng = new System.Random(1337);
                for (int i = 0; i < samples; i++)
                {
                    float t = (float)i / sr;
                    float env = Mathf.Exp(-t * 14f);
                    float noise = ((float)rng.NextDouble() * 2f - 1f);
                    float thud = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.6f;
                    data[i] = (noise * 0.55f + thud) * env * 0.7f;
                }
                crashClipCache = AudioClip.Create("Level6CrashSFX", samples, 1, sr, false);
                crashClipCache.SetData(data, 0);
            }
            sfxAudio.PlayOneShot(crashClipCache, 0.85f);
        }

        private void SpawnCollisionSparks(Vector2 worldPos)
        {
            if (sparkSpriteCache == null)
            {
                Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
                Color32[] px = new Color32[64];
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(3.5f, 3.5f));
                        px[y * 8 + x] = d <= 3.5f ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                    }
                tex.SetPixels32(px);
                tex.Apply();
                sparkSpriteCache = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
            }

            for (int i = 0; i < 8; i++)
            {
                GameObject spark = new GameObject("CrashSpark");
                spark.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
                float sz = UnityEngine.Random.Range(0.20f, 0.38f);
                spark.transform.localScale = new Vector3(sz, sz, 1f);
                SpriteRenderer sr = spark.AddComponent<SpriteRenderer>();
                sr.sprite = sparkSpriteCache;
                sr.color = i % 2 == 0 ? new Color(1f, 0.85f, 0.15f, 1f) : new Color(1f, 0.42f, 0.08f, 1f);
                sr.sortingOrder = 22;

                Rigidbody2D srb = spark.AddComponent<Rigidbody2D>();
                srb.gravityScale = 0f;
                srb.linearVelocity = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(3.5f, 7.5f);
                Destroy(spark, 0.35f);
            }
        }
    }
}
