using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrafficTown2D.Gameplay;
using TrafficTown2D.Level3;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level13
{
    /// <summary>
    /// Coordinates all 4 sequential stages of Level 13:
    /// 1) Start Bay Helmet & Right-Signal Merge
    /// 2) Signalized Two-Wheeler Advance Stop-Box (ASL) & Zebra Crosswalk Protection
    /// 3) Free-Left Slip Lane (Left Indicator + Pedestrian Crosswalk Yield)
    /// 4) Give Way Merge & Left-Signal Destination Bay Park -> End Quiz -> Win
    /// </summary>
    public class Level13Manager : MonoBehaviour
    {
        [SerializeField] private BikeController bike;
        [SerializeField] private BikeHelmetController helmetController;
        [SerializeField] private AdvanceStopBoxZone advanceStopBoxZone;
        [SerializeField] private SlipLaneYieldZone slipLaneZone;
        [SerializeField] private DestinationBayZone destinationBayZone;
        [SerializeField] private Level3TrafficLight junction1Light;
        [SerializeField] private Level3TrafficLight junction2Light;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private Camera followCamera;

        [Header("HUD References")]
        [SerializeField] private TMP_Text speedValueText;
        [SerializeField] private TMP_Text helmetStatusText;
        [SerializeField] private Image helmetButtonBg;
        [SerializeField] private Image leftSignalChipBg;
        [SerializeField] private Image rightSignalChipBg;
        [SerializeField] private GameObject cautionWarningBadge;
        [SerializeField] private TMP_Text cautionWarningText;
        [SerializeField] private Level11EndQuizModal endQuizModal;

        private bool stage1MergedCleanly;
        private bool stage2StopBoxCleared;
        private bool stage3SlipYieldCleared;
        private bool stage4ParkedAtDestination;
        private bool finishingLevel;
        private bool lastS1, lastS2, lastS3, lastS4;

        public void Configure(
            BikeController bikeCtrl,
            BikeHelmetController helmetCtrl,
            AdvanceStopBoxZone stopBox,
            SlipLaneYieldZone slipZone,
            DestinationBayZone destBay,
            LevelUIController uiCtrl,
            ScoreManager scoreMgr,
            Camera cam,
            TMP_Text speedTxt,
            TMP_Text helmetTxt,
            Image helmetBtnImg,
            Image leftChipImg,
            Image rightChipImg,
            GameObject warnGo,
            TMP_Text warnTxt,
            Level11EndQuizModal quizModal)
        {
            bike = bikeCtrl;
            helmetController = helmetCtrl;
            advanceStopBoxZone = stopBox;
            slipLaneZone = slipZone;
            destinationBayZone = destBay;
            levelUI = uiCtrl;
            scoreManager = scoreMgr;
            followCamera = cam;
            speedValueText = speedTxt;
            helmetStatusText = helmetTxt;
            helmetButtonBg = helmetBtnImg;
            leftSignalChipBg = leftChipImg;
            rightSignalChipBg = rightChipImg;
            cautionWarningBadge = warnGo;
            cautionWarningText = warnTxt;
            endQuizModal = quizModal;
        }

        public void SetTrafficLights(Level3TrafficLight j1, Level3TrafficLight j2)
        {
            junction1Light = j1;
            junction2Light = j2;
        }

        private void Awake() => ResolveIfMissing();

        private void Start()
        {
            ResolveIfMissing();
            if (junction1Light != null)
            {
                junction1Light.SetAutonomous(false);
                junction1Light.SetState(SignalState.Red);
            }
            if (junction2Light != null)
            {
                junction2Light.SetAutonomous(false);
                junction2Light.SetState(SignalState.Red);
            }
            ApplyCorridorClampForLevel13();
            BindEvents();
            RefreshHelmetAndSignalsUI();
            SyncObjectivesToUI(force: true);
        }

        private void OnDestroy() => UnbindEvents();

        private void ResolveIfMissing()
        {
            if (bike == null) bike = FindAnyObjectByType<BikeController>();
            if (helmetController == null) helmetController = FindAnyObjectByType<BikeHelmetController>();
            if (advanceStopBoxZone == null) advanceStopBoxZone = FindAnyObjectByType<AdvanceStopBoxZone>();
            if (slipLaneZone == null) slipLaneZone = FindAnyObjectByType<SlipLaneYieldZone>();
            if (destinationBayZone == null) destinationBayZone = FindAnyObjectByType<DestinationBayZone>();
            if (levelUI == null) levelUI = FindAnyObjectByType<LevelUIController>();
            if (scoreManager == null) scoreManager = FindAnyObjectByType<ScoreManager>();
            if (followCamera == null) followCamera = Camera.main;
        }

        private void ApplyCorridorClampForLevel13()
        {
            if (bike == null) return;
            Vector2 p0 = new Vector2(-3.2f, 82.0f);
            Vector2 p1 = new Vector2(-3.2f, 102.0f);
            Vector2 p2 = new Vector2(-10.0f, 123.0f);
            Vector2 p3 = new Vector2(-24.5f, 123.0f);

            bike.CustomCorridorClamp = pos =>
            {
                float y = Mathf.Clamp(pos.y, -16.5f, 134.2f);
                float x = Mathf.Clamp(pos.x, -58f, 3.55f);

                if (y < 82f)
                {
                    bool inStartBay = y >= -15.5f && y <= -6.0f;
                    x = Mathf.Clamp(x, inStartBay ? -6.8f : -3.55f, 3.55f);
                }
                else if (y < 120.6f && x < -3.55f)
                {
                    // Sample cubic Bezier slip curve center X around this Y for smooth outer wall clamping
                    float bestDiff = float.MaxValue;
                    float slipCenterX = -3.2f;
                    for (int i = 0; i <= 32; i++)
                    {
                        float t = i / 32f;
                        float u = 1f - t;
                        Vector2 pt = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
                        float diff = Mathf.Abs(pt.y - y);
                        if (diff < bestDiff) { bestDiff = diff; slipCenterX = pt.x; }
                    }
                    x = Mathf.Clamp(x, slipCenterX - 3.0f, 3.55f);
                }

                if (x <= -21.5f)
                {
                    bool nearDestBay = x >= -48.5f && x <= -39.5f;
                    y = Mathf.Clamp(y, 120.6f, nearDestBay ? 133.6f : 129.6f);
                }

                return new Vector2(x, y);
            };
        }

        private void BindEvents()
        {
            if (bike != null)
            {
                bike.SpeedChanged -= OnSpeedChanged;
                bike.SpeedChanged += OnSpeedChanged;
                bike.TurnSignalChanged -= OnTurnSignalChanged;
                bike.TurnSignalChanged += OnTurnSignalChanged;
                bike.BikeCollided -= OnBikeCollided;
                bike.BikeCollided += OnBikeCollided;
            }
            if (helmetController != null)
            {
                helmetController.StateChanged -= OnHelmetChanged;
                helmetController.StateChanged += OnHelmetChanged;
            }
            if (advanceStopBoxZone != null)
            {
                advanceStopBoxZone.AdvanceStopBoxSecured -= OnStopBoxSecured;
                advanceStopBoxZone.AdvanceStopBoxSecured += OnStopBoxSecured;
            }
            if (slipLaneZone != null)
            {
                slipLaneZone.SlipPedestrianYielded -= OnSlipPedestrianYielded;
                slipLaneZone.SlipPedestrianYielded += OnSlipPedestrianYielded;
                slipLaneZone.WarningBannerChanged -= OnWarningBannerChanged;
                slipLaneZone.WarningBannerChanged += OnWarningBannerChanged;
            }
            if (destinationBayZone != null)
            {
                destinationBayZone.DestinationParked -= OnDestinationParked;
                destinationBayZone.DestinationParked += OnDestinationParked;
            }

            BindHudButtons();
        }

        private void UnbindEvents()
        {
            if (bike != null)
            {
                bike.SpeedChanged -= OnSpeedChanged;
                bike.TurnSignalChanged -= OnTurnSignalChanged;
                bike.BikeCollided -= OnBikeCollided;
            }
            if (helmetController != null) helmetController.StateChanged -= OnHelmetChanged;
            if (advanceStopBoxZone != null) advanceStopBoxZone.AdvanceStopBoxSecured -= OnStopBoxSecured;
            if (slipLaneZone != null)
            {
                slipLaneZone.SlipPedestrianYielded -= OnSlipPedestrianYielded;
                slipLaneZone.WarningBannerChanged -= OnWarningBannerChanged;
            }
            if (destinationBayZone != null) destinationBayZone.DestinationParked -= OnDestinationParked;
        }

        private void BindHudButtons()
        {
            if (helmetButtonBg != null)
            {
                Button b = helmetButtonBg.GetComponent<Button>();
                if (b != null)
                {
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(() => helmetController?.OnHelmetActionPressed());
                }
            }
            if (leftSignalChipBg != null)
            {
                Button lb = leftSignalChipBg.GetComponent<Button>();
                if (lb != null)
                {
                    lb.onClick.RemoveAllListeners();
                    lb.onClick.AddListener(() => bike?.ToggleLeftSignal());
                }
            }
            if (rightSignalChipBg != null)
            {
                Button rb = rightSignalChipBg.GetComponent<Button>();
                if (rb != null)
                {
                    rb.onClick.RemoveAllListeners();
                    rb.onClick.AddListener(() => bike?.ToggleRightSignal());
                }
            }
        }

        private void Update()
        {
            if (bike == null || finishingLevel) return;

            if (!stage1MergedCleanly && bike.transform.position.x >= -3.5f && helmetController != null && helmetController.RiderHelmetEquipped)
            {
                stage1MergedCleanly = true;
                if (!bike.RightSignalActive)
                {
                    levelUI?.ReportRuleViolation("Merge Violation: Activate RIGHT indicator [E/X] before pulling out of the Start Bay! (-10 pts)", 10);
                }
                else
                {
                    levelUI?.ReportSafeAction("Clean Helmet & Right-Signal Merge! Filter forward to the green Stop-Box (+10 pts).", 10);
                }
                SyncObjectivesToUI();
            }

            // Fallback progression check if rider enters Westbound cross-street after Junction 2
            if (!stage3SlipYieldCleared && slipLaneZone != null && slipLaneZone.CrosswalkYieldCleared)
            {
                stage3SlipYieldCleared = true;
                SyncObjectivesToUI();
            }
        }

        private void LateUpdate()
        {
            if (followCamera == null || bike == null) return;
            Vector3 p = bike.transform.position;
            float camX = Mathf.Lerp(p.x * 0.85f, Mathf.Clamp(p.x - 1.5f, -48f, 0f), p.x < -6f ? 1f : 0.25f);
            float camY = Mathf.Clamp(p.y + 3.2f, -4f, 124f);
            Vector3 desired = new Vector3(camX, camY, -10f);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, desired, 6.0f * Time.deltaTime);
        }

        private void OnSpeedChanged(float kmh, float limitKmh)
        {
            StickerHUDHelper.SyncCompactBikeHud(speedValueText, kmh, limitKmh);
        }

        private void OnTurnSignalChanged(int _) => RefreshHelmetAndSignalsUI();
        private void OnHelmetChanged() => RefreshHelmetAndSignalsUI();

        private void OnStopBoxSecured()
        {
            stage2StopBoxCleared = true;
            SyncObjectivesToUI();
        }

        private void OnSlipPedestrianYielded()
        {
            stage3SlipYieldCleared = true;
            SyncObjectivesToUI();
        }

        private void OnBikeCollided(Collision2D _)
        {
            levelUI?.ReportRuleViolation("Vehicle / Curb Collision! Stay inside safe riding lanes (-10 pts).", 10);
        }

        private bool lastPedBannerActive;

        private void OnWarningBannerChanged(bool active, string msg)
        {
            // Keep secondary red badge disabled so warnings never stack behind FeedbackBanner
            if (cautionWarningBadge != null && cautionWarningBadge.activeSelf) cautionWarningBadge.SetActive(false);
            if (active && !lastPedBannerActive && bike != null && bike.transform.position.y >= 78f && bike.transform.position.x > -24f)
            {
                FeedbackController fb = FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
                fb?.Show(msg);
            }
            lastPedBannerActive = active;
        }

        private void OnDestinationParked()
        {
            if (stage4ParkedAtDestination) return;
            stage4ParkedAtDestination = true;
            SyncObjectivesToUI(force: true);
            TriggerEndQuizAndComplete();
        }

        private void TriggerEndQuizAndComplete()
        {
            if (finishingLevel) return;
            finishingLevel = true;
            levelUI?.ShowCompletion();
        }

        private void RefreshHelmetAndSignalsUI()
        {
            if (helmetController != null)
            {
                bool equipped = helmetController.RiderHelmetEquipped;
                StickerHUDHelper.StyleBikeHelmetPill(helmetButtonBg, helmetStatusText, equipped, equipped ? "HELMET: ON" : "[H] EQUIP HELMET");
            }

            bool leftOn = bike != null && bike.LeftSignalActive;
            bool rightOn = bike != null && bike.RightSignalActive;
            StickerHUDHelper.StyleBikeSignalChip(leftSignalChipBg, leftOn);
            StickerHUDHelper.StyleBikeSignalChip(rightSignalChipBg, rightOn);
        }

        private void SyncObjectivesToUI(bool force = false)
        {
            if (!force && lastS1 == stage1MergedCleanly && lastS2 == stage2StopBoxCleared
                && lastS3 == stage3SlipYieldCleared && lastS4 == stage4ParkedAtDestination)
            {
                return;
            }

            lastS1 = stage1MergedCleanly;
            lastS2 = stage2StopBoxCleared;
            lastS3 = stage3SlipYieldCleared;
            lastS4 = stage4ParkedAtDestination;

            levelUI?.UpdateLevel13Objectives(stage1MergedCleanly, stage2StopBoxCleared, stage3SlipYieldCleared, stage4ParkedAtDestination);
        }
    }
}
