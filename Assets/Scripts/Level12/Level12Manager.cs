using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrafficTown2D.Gameplay;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level12
{
    /// <summary>
    /// Coordinates all 5 sequential stages of Level 12 (Helmet/Start Merge -> Dashed Lane Discipline
    /// -> 2-Second Safe Gap -> Hazard Van Overtake -> Solid-Line Junction Stop -> End Quiz -> Win).
    /// </summary>
    public class Level12Manager : MonoBehaviour
    {
        [SerializeField] private BikeController bike;
        [SerializeField] private BikeHelmetController helmetController;
        [SerializeField] private Level12DisciplineTracker tracker;
        [SerializeField] private SafeDistanceSensor distanceSensor;
        [SerializeField] private HazardObstacleVehicle hazardVehicle;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private Camera followCamera;

        [Header("HUD References")]
        [SerializeField] private TMP_Text speedValueText;
        [SerializeField] private TMP_Text helmetStatusText;
        [SerializeField] private Image helmetButtonBg;
        [SerializeField] private Image leftSignalChipBg;
        [SerializeField] private Image rightSignalChipBg;
        [SerializeField] private GameObject safeGapWarningBadge;
        [SerializeField] private TMP_Text safeGapWarningText;
        [SerializeField] private Level11EndQuizModal endQuizModal;

        private bool stage1MergedCleanly;
        private bool stage2DashedCleared;
        private bool stage3SafeGapCleared;
        private bool stage4HazardCleared;
        private bool stage5StoppedAtJunction;
        private bool finishingLevel;
        private bool lastS1, lastS2, lastS3, lastS4, lastS5;
        private float safeRidingStreak;

        public void Configure(
            BikeController bikeCtrl,
            BikeHelmetController helmetCtrl,
            Level12DisciplineTracker disciplineTracker,
            SafeDistanceSensor sensor,
            HazardObstacleVehicle hazard,
            LevelUIController uiCtrl,
            ScoreManager scoreMgr,
            Camera cam,
            TMP_Text speedTxt,
            TMP_Text helmetTxt,
            Image helmetBtnImg,
            Image leftChipImg,
            Image rightChipImg,
            GameObject gapWarnGo,
            TMP_Text gapWarnTxt,
            Level11EndQuizModal quizModal)
        {
            bike = bikeCtrl;
            helmetController = helmetCtrl;
            tracker = disciplineTracker;
            distanceSensor = sensor;
            hazardVehicle = hazard;
            levelUI = uiCtrl;
            scoreManager = scoreMgr;
            followCamera = cam;
            speedValueText = speedTxt;
            helmetStatusText = helmetTxt;
            helmetButtonBg = helmetBtnImg;
            leftSignalChipBg = leftChipImg;
            rightSignalChipBg = rightChipImg;
            safeGapWarningBadge = gapWarnGo;
            safeGapWarningText = gapWarnTxt;
            endQuizModal = quizModal;
        }

        private void Awake()
        {
            ResolveIfMissing();
        }

        private void Start()
        {
            ResolveIfMissing();
            ApplyBikeCorridorForLevel12();
            BindEvents();
            RefreshHelmetAndSignalsUI();
            SyncObjectivesToUI(force: true);
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        private void ResolveIfMissing()
        {
            if (bike == null) bike = FindAnyObjectByType<BikeController>();
            if (helmetController == null) helmetController = FindAnyObjectByType<BikeHelmetController>();
            if (tracker == null) tracker = FindAnyObjectByType<Level12DisciplineTracker>();
            if (distanceSensor == null) distanceSensor = FindAnyObjectByType<SafeDistanceSensor>();
            if (hazardVehicle == null) hazardVehicle = FindAnyObjectByType<HazardObstacleVehicle>();
            if (levelUI == null) levelUI = FindAnyObjectByType<LevelUIController>();
            if (scoreManager == null) scoreManager = FindAnyObjectByType<ScoreManager>();
            if (followCamera == null) followCamera = Camera.main;
        }

        private void ApplyBikeCorridorForLevel12()
        {
            if (bike == null) return;
            bike.CustomCorridorClamp = pos =>
            {
                float y = Mathf.Clamp(pos.y, -18f, 173.5f);
                bool inStartBayY = y >= -16.5f && y <= -5.5f;
                float minX = inStartBayY ? -8.4f : -5.1f;
                float maxX = 5.1f;
                float x = Mathf.Clamp(pos.x, minX, maxX);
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
            if (distanceSensor != null)
            {
                distanceSensor.SafeGapWarningChanged -= OnSafeGapWarningChanged;
                distanceSensor.SafeGapWarningChanged += OnSafeGapWarningChanged;
            }
            if (hazardVehicle != null)
            {
                hazardVehicle.HazardOvertakenSafely -= OnHazardOvertaken;
                hazardVehicle.HazardOvertakenSafely += OnHazardOvertaken;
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
            if (distanceSensor != null) distanceSensor.SafeGapWarningChanged -= OnSafeGapWarningChanged;
            if (hazardVehicle != null) hazardVehicle.HazardOvertakenSafely -= OnHazardOvertaken;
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

            float py = bike.transform.position.y;
            float px = bike.transform.position.x;

            // Stage 1: Merge from Start Bay into Lane 1 cleanly
            if (!stage1MergedCleanly && px >= -4.8f && helmetController != null && helmetController.RiderHelmetEquipped)
            {
                stage1MergedCleanly = true;
                bool signaled = bike.RightSignalActive;
                bool cutOff = IsCuttingOffLane1Traffic(py);
                if (!signaled)
                {
                    levelUI?.ReportRuleViolation("Merge Violation: Activate RIGHT indicator [E/X] before merging into Lane 1! (-15 pts)", 15);
                }
                else if (cutOff)
                {
                    levelUI?.ReportRuleViolation("Unsafe Merge! Yield to approaching Lane 1 vehicles before pulling out! (-15 pts)", 15);
                }
                else
                {
                    levelUI?.ReportSafeAction("Clean Helmet & Right-Signal Merge into Lane 1! (+10 pts)", 10);
                }
                SyncObjectivesToUI();
            }

            // Stage 3: Accumulate safe gap discipline across dashed road stretch
            if (stage1MergedCleanly && !stage3SafeGapCleared && bike.CurrentSpeedKmh > 8f)
            {
                safeRidingStreak += Time.deltaTime;
                if (py >= 72f && (distanceSensor == null || !distanceSensor.HasTailgated) && safeRidingStreak >= 4f)
                {
                    stage3SafeGapCleared = true;
                    levelUI?.ReportSafeAction("Safe 2-Second Following Gap Maintained! (+10 pts)", 10);
                    SyncObjectivesToUI();
                }
            }

            // Stage 2: Passing dashed zone (Y >= 124) completes dashed-line discipline check if clean
            if (!stage2DashedCleared && py >= 124f)
            {
                if (tracker == null || (!tracker.HasCommittedUnsignaledOrSolidViolation && !tracker.HasCommittedZigZag))
                {
                    stage2DashedCleared = true;
                    levelUI?.ReportSafeAction("Dashed-Line Discipline Verified! Now STAY IN LANE along solid white lines.", 10);
                }
                else
                {
                    stage2DashedCleared = true; // Progressed past zone; score/mistakes reflect any infraction
                }
                SyncObjectivesToUI();
            }

            // Stage 5 Trigger Zone (Y = 156..166.5 inside Stop Box before red/amber junction queue)
            if (!stage5StoppedAtJunction && py >= 156f && py <= 166.8f && Mathf.Abs(bike.ForwardSpeed) < 0.35f)
            {
                stage5StoppedAtJunction = true;
                levelUI?.ReportSafeAction("Clean Stop at Junction Stop Box! (+10 pts)", 10);
                if (!stage3SafeGapCleared && (distanceSensor == null || !distanceSensor.HasTailgated)) stage3SafeGapCleared = true;
                bike.StopImmediate();
                bike.SetControlEnabled(false);
                bike.CancelSignals();
                SyncObjectivesToUI(force: true);
                TriggerEndQuizAndComplete();
            }
        }

        private bool IsCuttingOffLane1Traffic(float bikeY)
        {
            Level12ArterialTrafficVehicle[] cars = FindObjectsByType<Level12ArterialTrafficVehicle>(FindObjectsSortMode.None);
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] == null) continue;
                Vector3 cp = cars[i].transform.position;
                if (Mathf.Abs(cp.x - (-3.7f)) < 1.2f && cp.y < bikeY && bikeY - cp.y < 6.5f)
                {
                    return true;
                }
            }
            return false;
        }

        private void LateUpdate()
        {
            if (followCamera == null || bike == null) return;
            Vector3 desired = new Vector3(0f, Mathf.Clamp(bike.transform.position.y + 4.2f, -6f, 168f), -10f);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, desired, 6.5f * Time.deltaTime);
        }

        private void OnSpeedChanged(float kmh, float limitKmh)
        {
            StickerHUDHelper.SyncCompactBikeHud(speedValueText, kmh, limitKmh);
        }

        private void OnTurnSignalChanged(int _) => RefreshHelmetAndSignalsUI();
        private void OnHelmetChanged() => RefreshHelmetAndSignalsUI();

        private void OnHazardOvertaken()
        {
            stage4HazardCleared = true;
            SyncObjectivesToUI();
        }

        private void OnBikeCollided(Collision2D _)
        {
            levelUI?.ReportRuleViolation("Vehicle Collision! Keep safe lane clearance (-20 pts).", 20);
        }

        private void OnSafeGapWarningChanged(bool warn)
        {
            // Keep secondary red badge disabled so warnings never stack behind FeedbackBanner
            if (safeGapWarningBadge != null && safeGapWarningBadge.activeSelf) safeGapWarningBadge.SetActive(false);
            if (warn)
            {
                FeedbackController fb = FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
                fb?.Show("Maintain 2-Second Braking Gap!");
            }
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
            if (!force && lastS1 == stage1MergedCleanly && lastS2 == stage2DashedCleared
                && lastS3 == stage3SafeGapCleared && lastS4 == stage4HazardCleared && lastS5 == stage5StoppedAtJunction)
            {
                return;
            }

            lastS1 = stage1MergedCleanly;
            lastS2 = stage2DashedCleared;
            lastS3 = stage3SafeGapCleared;
            lastS4 = stage4HazardCleared;
            lastS5 = stage5StoppedAtJunction;

            levelUI?.UpdateLevel12Objectives(stage1MergedCleanly, stage2DashedCleared, stage3SafeGapCleared, stage4HazardCleared, stage5StoppedAtJunction);
        }
    }
}
