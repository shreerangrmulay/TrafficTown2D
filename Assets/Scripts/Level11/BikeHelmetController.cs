using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TrafficTown2D.Core;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Manages Rider Helmet (Stage 1), Pillion Passenger Boarding & Section 129 Pillion Helmet (Stage 2),
    /// H key + HUD Helmet button toggle, bike visual helmet sprites, and violation notifications to LevelUIController.
    /// </summary>
    public class BikeHelmetController : MonoBehaviour
    {
        [Header("Helmet & Pillion State")]
        [SerializeField] private bool riderHelmetEquipped;
        [SerializeField] private bool pillionBoarded;
        [SerializeField] private bool pillionHelmetEquipped;

        [Header("Bike Visual References")]
        [SerializeField] private GameObject riderHelmetVisual;
        [SerializeField] private GameObject riderBareHeadVisual;
        [SerializeField] private GameObject pillionBodyVisual;
        [SerializeField] private GameObject pillionHelmetVisual;
        [SerializeField] private GameObject pillionBareHeadVisual;

        [Header("Scene References")]
        [SerializeField] private BikeController bike;
        [SerializeField] private LevelUIController levelUI;

        private float riderViolationCooldown;
        private float pillionViolationCooldown;

        public bool RiderHelmetEquipped => riderHelmetEquipped;
        public bool PillionBoarded => pillionBoarded;
        public bool PillionHelmetEquipped => pillionHelmetEquipped;

        public event Action StateChanged;

        public void Configure(
            BikeController bikeController,
            LevelUIController uiController,
            GameObject riderHelmet,
            GameObject riderBare,
            GameObject pillionBody,
            GameObject pillionHelmet,
            GameObject pillionBare)
        {
            bike = bikeController;
            levelUI = uiController;
            riderHelmetVisual = riderHelmet;
            riderBareHeadVisual = riderBare;
            pillionBodyVisual = pillionBody;
            pillionHelmetVisual = pillionHelmet;
            pillionBareHeadVisual = pillionBare;

            BindBikeHooks();
            ApplyVisuals();
        }

        private void Awake()
        {
            if (bike == null) bike = GetComponent<BikeController>();
            if (levelUI == null) levelUI = FindAnyObjectByType<LevelUIController>();
            BindBikeHooks();
        }

        private void Start()
        {
            ApplyVisuals();
            StateChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (bike != null)
            {
                bike.CanAccelerateForward = null;
                bike.BlockedForwardAttempt -= HandleBlockedForwardAttempt;
            }
        }

        private void BindBikeHooks()
        {
            if (bike == null) return;
            bike.CanAccelerateForward = () => riderHelmetEquipped;
            bike.BlockedForwardAttempt -= HandleBlockedForwardAttempt;
            bike.BlockedForwardAttempt += HandleBlockedForwardAttempt;
        }

        private void Update()
        {
            if (riderViolationCooldown > 0f) riderViolationCooldown -= Time.deltaTime;
            if (pillionViolationCooldown > 0f) pillionViolationCooldown -= Time.deltaTime;

            bool paused = Time.timeScale <= 0.01f
                || (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Playing);
            if (paused) return;

            bool hPressed = false;
            var kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame) hPressed = true;
            if (!hPressed)
            {
                try { if (Input.GetKeyDown(KeyCode.H)) hPressed = true; } catch { }
            }
            if (GameInputHelper.WasVirtualHDown()) hPressed = true;

            if (hPressed)
            {
                OnHelmetActionPressed();
            }

            // Stage 2: Check Section 129 Motor Vehicles Act violation if accelerating with unhelmeted pillion
            if (pillionBoarded && !pillionHelmetEquipped && bike != null && bike.CurrentSpeedKmh > 6f)
            {
                if (pillionViolationCooldown <= 0f)
                {
                    pillionViolationCooldown = 3.5f;
                    levelUI?.ReportRuleViolation(
                        "Section 129 Motor Vehicles Act Violation: No Pillion Helmet! Press [H] or tap HELMET now! (-20 pts)",
                        20);
                }
            }
        }

        /// <summary>Invoked by [H] key or the on-screen HUD Helmet button.</summary>
        public void OnHelmetActionPressed()
        {
            if (!riderHelmetEquipped)
            {
                riderHelmetEquipped = true;
                ApplyVisuals();
                levelUI?.ReportSafeAction("Rider Helmet Equipped! Activate RIGHT indicator [E/X] to merge safely (+10 pts)", 10);
                StateChanged?.Invoke();
                return;
            }

            if (pillionBoarded && !pillionHelmetEquipped)
            {
                pillionHelmetEquipped = true;
                ApplyVisuals();
                levelUI?.ReportSafeAction("Pillion Helmet Equipped (Section 129 MVA Compliant)! (+15 pts)", 15);
                StateChanged?.Invoke();
                return;
            }

            if (!pillionBoarded)
            {
                levelUI?.ReportSafeAction("Rider Helmet ON! Proceed to Pillion Pickup Bay.", 0);
            }
            else
            {
                levelUI?.ReportSafeAction("Both Rider & Pillion Helmets Secured!", 0);
            }
        }

        public void BoardPillionPassenger()
        {
            if (pillionBoarded) return;
            pillionBoarded = true;
            pillionHelmetEquipped = false;
            ApplyVisuals();
            StateChanged?.Invoke();
        }

        private void HandleBlockedForwardAttempt()
        {
            if (riderHelmetEquipped || riderViolationCooldown > 0f) return;
            riderViolationCooldown = 2.5f;
            levelUI?.ReportRuleViolation("Equip rider helmet before riding! Press [H] or tap HELMET.", 10);
        }

        private void ApplyVisuals()
        {
            if (riderHelmetVisual != null) riderHelmetVisual.SetActive(riderHelmetEquipped);
            if (riderBareHeadVisual != null) riderBareHeadVisual.SetActive(!riderHelmetEquipped);
            if (pillionBodyVisual != null) pillionBodyVisual.SetActive(pillionBoarded);
            if (pillionHelmetVisual != null) pillionHelmetVisual.SetActive(pillionBoarded && pillionHelmetEquipped);
            if (pillionBareHeadVisual != null) pillionBareHeadVisual.SetActive(pillionBoarded && !pillionHelmetEquipped);
        }
    }
}
