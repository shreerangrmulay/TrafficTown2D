using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrafficTown2D.Gameplay;
using TrafficTown2D.Level11;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level14
{
    /// <summary>
    /// Coordinates all 5 sequential stages of Level 14:
    /// 1) Start Bay Helmet & Right-Signal Merge
    /// 2-3) Heavy Vehicle Blind-Spot ("No-Zone") Discipline & No Left-Side Undertaking
    /// 4) Blind Curve Hold-Lane & Horn-Tap Check
    /// 5) Legal Right-Side Overtake on Broken Straightaway & Destination Rest Bay Park -> End Quiz -> Win
    /// </summary>
    public class Level14Manager : MonoBehaviour
    {
        [SerializeField] private BikeController bike;
        [SerializeField] private BikeHelmetController helmetController;
        [SerializeField] private BikeHornController hornController;
        [SerializeField] private CurveOvertakeZone curveZone;
        [SerializeField] private DestinationBayZone destinationBayZone;
        [SerializeField] private HeavyVehicleBlindSpot[] heavyBlindSpots;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private Camera followCamera;

        [Header("HUD References")]
        [SerializeField] private TMP_Text speedValueText;
        [SerializeField] private TMP_Text helmetStatusText;
        [SerializeField] private Image helmetButtonBg;
        [SerializeField] private Image leftSignalChipBg;
        [SerializeField] private Image rightSignalChipBg;
        [SerializeField] private Image hornButtonBg;
        [SerializeField] private GameObject blindSpotWarningBadge;
        [SerializeField] private TMP_Text blindSpotWarningText;
        [SerializeField] private Level11EndQuizModal endQuizModal;

        private bool stage1MergedCleanly;
        private bool stage23NoZoneCleared;
        private bool stage4CurveCleared;
        private bool stage5RightOvertakeCleared;
        private bool stage5ParkedInBay;
        private bool finishingLevel;
        private bool lastS1, lastS23, lastS4, lastS5;

        public void Configure(
            BikeController bikeCtrl,
            BikeHelmetController helmetCtrl,
            BikeHornController hornCtrl,
            CurveOvertakeZone curve,
            DestinationBayZone destBay,
            HeavyVehicleBlindSpot[] blindSpots,
            LevelUIController uiCtrl,
            ScoreManager scoreMgr,
            Camera cam,
            TMP_Text speedTxt,
            TMP_Text helmetTxt,
            Image helmetBtnImg,
            Image leftChipImg,
            Image rightChipImg,
            Image hornBtnImg,
            GameObject warnGo,
            TMP_Text warnTxt,
            Level11EndQuizModal quizModal)
        {
            bike = bikeCtrl;
            helmetController = helmetCtrl;
            hornController = hornCtrl;
            curveZone = curve;
            destinationBayZone = destBay;
            heavyBlindSpots = blindSpots;
            levelUI = uiCtrl;
            scoreManager = scoreMgr;
            followCamera = cam;
            speedValueText = speedTxt;
            helmetStatusText = helmetTxt;
            helmetButtonBg = helmetBtnImg;
            leftSignalChipBg = leftChipImg;
            rightSignalChipBg = rightChipImg;
            hornButtonBg = hornBtnImg;
            blindSpotWarningBadge = warnGo;
            blindSpotWarningText = warnTxt;
            endQuizModal = quizModal;
        }

        private void Awake() => ResolveIfMissing();

        private void Start()
        {
            ResolveIfMissing();
            ApplyCorridorClampForLevel14();
            BindEvents();
            RefreshHelmetAndSignalsUI();
            SyncObjectivesToUI(force: true);
        }

        private void OnDestroy() => UnbindEvents();

        private void ResolveIfMissing()
        {
            if (bike == null) bike = FindAnyObjectByType<BikeController>();
            if (helmetController == null) helmetController = FindAnyObjectByType<BikeHelmetController>();
            if (hornController == null) hornController = FindAnyObjectByType<BikeHornController>();
            if (curveZone == null) curveZone = FindAnyObjectByType<CurveOvertakeZone>();
            if (destinationBayZone == null) destinationBayZone = FindAnyObjectByType<DestinationBayZone>();
            if (heavyBlindSpots == null || heavyBlindSpots.Length == 0)
            {
                heavyBlindSpots = FindObjectsByType<HeavyVehicleBlindSpot>(FindObjectsSortMode.None);
            }
            if (levelUI == null) levelUI = FindAnyObjectByType<LevelUIController>();
            if (scoreManager == null) scoreManager = FindAnyObjectByType<ScoreManager>();
            if (followCamera == null) followCamera = Camera.main;
        }

        private void ApplyCorridorClampForLevel14()
        {
            if (bike == null) return;
            bike.CustomCorridorClamp = pos =>
            {
                float y = Mathf.Clamp(pos.y, -16.5f, 228f);
                float centerX = Level14RoadMath.RoadCenterX(y);

                // Smooth 0.8m transition flares at Start Bay, Left Shoulder Gap, and Rest Bay so there is zero lateral snap
                float startBayT = Mathf.Clamp01((-5.2f - y) / 0.8f) * Mathf.Clamp01((y - (-16.3f)) / 0.8f);
                float shoulderT = Mathf.Clamp01((y - 11.2f) / 0.8f) * Mathf.Clamp01((92.8f - y) / 0.8f);
                float destBayT = Mathf.Clamp01((y - 212.2f) / 0.8f) * Mathf.Clamp01((224.8f - y) / 0.8f);

                float minOffset = -4.05f;
                minOffset = Mathf.Min(minOffset, Mathf.Lerp(-4.05f, -7.2f, startBayT));
                minOffset = Mathf.Min(minOffset, Mathf.Lerp(-4.05f, -5.3f, shoulderT));
                minOffset = Mathf.Min(minOffset, Mathf.Lerp(-4.05f, -6.8f, destBayT));

                float maxOffset = 4.05f;
                float x = Mathf.Clamp(pos.x, centerX + minOffset, centerX + maxOffset);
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
            if (curveZone != null)
            {
                curveZone.BlindCurveCompleted -= OnBlindCurveCompleted;
                curveZone.BlindCurveCompleted += OnBlindCurveCompleted;
            }
            if (destinationBayZone != null)
            {
                destinationBayZone.DestinationParked -= OnDestinationParked;
                destinationBayZone.DestinationParked += OnDestinationParked;
            }
            if (heavyBlindSpots != null)
            {
                for (int i = 0; i < heavyBlindSpots.Length; i++)
                {
                    if (heavyBlindSpots[i] == null) continue;
                    heavyBlindSpots[i].BlindSpotWarningChanged -= OnBlindSpotWarning;
                    heavyBlindSpots[i].BlindSpotWarningChanged += OnBlindSpotWarning;
                    heavyBlindSpots[i].RightOvertakeSafelyCompleted -= OnRightOvertakeCompleted;
                    heavyBlindSpots[i].RightOvertakeSafelyCompleted += OnRightOvertakeCompleted;
                }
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
            if (curveZone != null) curveZone.BlindCurveCompleted -= OnBlindCurveCompleted;
            if (destinationBayZone != null) destinationBayZone.DestinationParked -= OnDestinationParked;
            if (heavyBlindSpots != null)
            {
                for (int i = 0; i < heavyBlindSpots.Length; i++)
                {
                    if (heavyBlindSpots[i] == null) continue;
                    heavyBlindSpots[i].BlindSpotWarningChanged -= OnBlindSpotWarning;
                    heavyBlindSpots[i].RightOvertakeSafelyCompleted -= OnRightOvertakeCompleted;
                }
            }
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
            if (hornButtonBg != null)
            {
                Button hb = hornButtonBg.GetComponent<Button>();
                if (hb != null)
                {
                    hb.onClick.RemoveAllListeners();
                    hb.onClick.AddListener(() => hornController?.SoundHorn());
                }
            }
        }

        private void Update()
        {
            if (bike == null || finishingLevel) return;

            float py = bike.transform.position.y;
            float px = bike.transform.position.x;

            if (!stage1MergedCleanly && px >= -3.6f && helmetController != null && helmetController.RiderHelmetEquipped)
            {
                stage1MergedCleanly = true;
                if (!bike.RightSignalActive)
                {
                    levelUI?.ReportRuleViolation("Merge Violation: Activate RIGHT indicator [E/X] before merging onto the highway! (-15 pts)", 15);
                }
                else
                {
                    levelUI?.ReportSafeAction("Clean Highway Entry! Stay clear of red/amber truck & bus No-Zones (+10 pts).", 10);
                }
                SyncObjectivesToUI();
            }

            // Stage 2-3 clears upon entering the blind curve approach (Y >= 92)
            if (!stage23NoZoneCleared && py >= 92f)
            {
                stage23NoZoneCleared = true;
                SyncObjectivesToUI();
            }
        }

        private void LateUpdate()
        {
            if (followCamera == null || bike == null) return;
            float py = bike.transform.position.y;
            float camX = Level14RoadMath.RoadCenterX(py + 3.5f);
            float camY = Mathf.Clamp(py + 4.0f, -4f, 218f);
            Vector3 desired = new Vector3(camX, camY, -10f);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, desired, 6.0f * Time.deltaTime);
        }

        private void OnSpeedChanged(float kmh, float limitKmh)
        {
            StickerHUDHelper.SyncCompactBikeHud(speedValueText, kmh, limitKmh);
        }

        private void OnTurnSignalChanged(int _) => RefreshHelmetAndSignalsUI();
        private void OnHelmetChanged() => RefreshHelmetAndSignalsUI();

        private void OnBlindCurveCompleted()
        {
            stage4CurveCleared = true;
            SyncObjectivesToUI();
        }

        private void OnRightOvertakeCompleted()
        {
            stage5RightOvertakeCleared = true;
            SyncObjectivesToUI();
        }

        private void OnBikeCollided(Collision2D _)
        {
            levelUI?.ReportRuleViolation("Vehicle / Curb Collision! Maintain safe distance from heavy vehicles (-20 pts).", 20);
        }

        private void OnBlindSpotWarning(bool active, string msg)
        {
            // Keep secondary red badge disabled so warnings never stack behind FeedbackBanner
            if (blindSpotWarningBadge != null && blindSpotWarningBadge.activeSelf) blindSpotWarningBadge.SetActive(false);
        }

        private void OnDestinationParked()
        {
            if (stage5ParkedInBay) return;
            stage5ParkedInBay = true;
            if (!stage5RightOvertakeCleared) stage5RightOvertakeCleared = true;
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
            bool stage5Done = stage5RightOvertakeCleared && stage5ParkedInBay;
            if (!force && lastS1 == stage1MergedCleanly && lastS23 == stage23NoZoneCleared
                && lastS4 == stage4CurveCleared && lastS5 == stage5Done)
            {
                return;
            }

            lastS1 = stage1MergedCleanly;
            lastS23 = stage23NoZoneCleared;
            lastS4 = stage4CurveCleared;
            lastS5 = stage5Done;

            levelUI?.UpdateLevel14Objectives(stage1MergedCleanly, stage23NoZoneCleared, stage4CurveCleared, stage5Done);
        }
    }
}
