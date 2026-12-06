using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TrafficTown2D.Gameplay;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Coordinates Level 11 stage objectives, speedometer & indicator Sticker HUD,
    /// clickable Helmet [H] button, Traffic Police speed warning banner, camera follow,
    /// and the end-of-level 3-question quiz -> completion transition.
    /// </summary>
    public class Level11Manager : MonoBehaviour
    {
        [Header("Gameplay References")]
        [SerializeField] private BikeController bike;
        [SerializeField] private BikeHelmetController helmetController;
        [SerializeField] private PillionPickupZone startingExitZone;
        [SerializeField] private PillionPickupZone pillionPickupZone;
        [SerializeField] private SpeedCheckpointZone speedCheckpointZone;
        [SerializeField] private DestinationBayZone destinationBayZone;
        [SerializeField] private LevelUIController levelUI;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private Camera followCamera;

        [Header("Sticker HUD Widgets")]
        [SerializeField] private TMP_Text speedValueText;
        [SerializeField] private TMP_Text helmetStatusText;
        [SerializeField] private Image helmetButtonBg;
        [SerializeField] private Image leftSignalChipBg;
        [SerializeField] private Image rightSignalChipBg;
        [SerializeField] private GameObject policeWarningBadge;
        [SerializeField] private TMP_Text policeWarningText;
        [SerializeField] private Level11EndQuizModal endQuizModal;

        private bool lastRiderHelmet;
        private bool lastPillionReady;
        private bool lastCheckpointCleared;
        private bool lastDestinationParked;
        private bool finishingLevel;
        private Vector3 cameraOffset = new Vector3(4.5f, 0.4f, -10f);

        public void Configure(
            BikeController bikeCtrl,
            BikeHelmetController helmetCtrl,
            PillionPickupZone exitZone,
            PillionPickupZone pickupZone,
            SpeedCheckpointZone checkpointZone,
            DestinationBayZone destZone,
            LevelUIController uiCtrl,
            ScoreManager scoreMgr,
            Camera cam,
            TMP_Text speedTxt,
            TMP_Text helmetTxt,
            Image helmetBtnImg,
            Image leftChipImg,
            Image rightChipImg,
            GameObject policeWarnGo,
            TMP_Text policeWarnTxt,
            Level11EndQuizModal quizModal)
        {
            bike = bikeCtrl;
            helmetController = helmetCtrl;
            startingExitZone = exitZone;
            pillionPickupZone = pickupZone;
            speedCheckpointZone = checkpointZone;
            destinationBayZone = destZone;
            levelUI = uiCtrl;
            scoreManager = scoreMgr;
            followCamera = cam;
            speedValueText = speedTxt;
            helmetStatusText = helmetTxt;
            helmetButtonBg = helmetBtnImg;
            leftSignalChipBg = leftChipImg;
            rightSignalChipBg = rightChipImg;
            policeWarningBadge = policeWarnGo;
            policeWarningText = policeWarnTxt;
            endQuizModal = quizModal;
        }

        private void Awake()
        {
            ResolveIfMissing();
        }

        private void Start()
        {
            ResolveIfMissing();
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
            if (speedCheckpointZone == null) speedCheckpointZone = FindAnyObjectByType<SpeedCheckpointZone>();
            if (destinationBayZone == null) destinationBayZone = FindAnyObjectByType<DestinationBayZone>();
            if (levelUI == null) levelUI = FindAnyObjectByType<LevelUIController>();
            if (scoreManager == null) scoreManager = FindAnyObjectByType<ScoreManager>();
            if (followCamera == null) followCamera = Camera.main;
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
                helmetController.StateChanged -= OnHelmetStateChanged;
                helmetController.StateChanged += OnHelmetStateChanged;
            }

            if (speedCheckpointZone != null)
            {
                speedCheckpointZone.OfficerWarningChanged -= OnOfficerWarningChanged;
                speedCheckpointZone.OfficerWarningChanged += OnOfficerWarningChanged;
                speedCheckpointZone.CheckpointPassedSafely -= OnCheckpointCleared;
                speedCheckpointZone.CheckpointPassedSafely += OnCheckpointCleared;
            }

            if (pillionPickupZone != null)
            {
                pillionPickupZone.PillionBoarded -= OnPillionBoarded;
                pillionPickupZone.PillionBoarded += OnPillionBoarded;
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
            if (helmetController != null) helmetController.StateChanged -= OnHelmetStateChanged;
            if (speedCheckpointZone != null)
            {
                speedCheckpointZone.OfficerWarningChanged -= OnOfficerWarningChanged;
                speedCheckpointZone.CheckpointPassedSafely -= OnCheckpointCleared;
            }
            if (pillionPickupZone != null) pillionPickupZone.PillionBoarded -= OnPillionBoarded;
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
                    b.onClick.AddListener(OnHudHelmetClicked);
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

        public void OnHudHelmetClicked()
        {
            helmetController?.OnHelmetActionPressed();
        }

        private void LateUpdate()
        {
            if (followCamera == null || bike == null) return;
            Vector3 desired = new Vector3(
                Mathf.Clamp(bike.transform.position.x + cameraOffset.x, -20f, 134f),
                0f + cameraOffset.y,
                cameraOffset.z);
            followCamera.transform.position = Vector3.Lerp(followCamera.transform.position, desired, 6.5f * Time.deltaTime);
        }

        private void OnSpeedChanged(float kmh, float limitKmh)
        {
            StickerHUDHelper.SyncCompactBikeHud(speedValueText, kmh, limitKmh);
        }

        private void OnTurnSignalChanged(int _) => RefreshHelmetAndSignalsUI();
        private void OnHelmetStateChanged()
        {
            RefreshHelmetAndSignalsUI();
            SyncObjectivesToUI();
        }

        private void OnPillionBoarded()
        {
            RefreshHelmetAndSignalsUI();
            SyncObjectivesToUI();
        }

        private void OnCheckpointCleared() => SyncObjectivesToUI();

        private void OnBikeCollided(Collision2D _)
        {
            levelUI?.ReportRuleViolation("Vehicle collision! Keep safe spacing from road traffic (-20 pts).", 20);
        }

        private void OnOfficerWarningChanged(bool active)
        {
            // Keep secondary red badge disabled so warnings never stack behind FeedbackBanner
            if (policeWarningBadge != null && policeWarningBadge.activeSelf) policeWarningBadge.SetActive(false);
        }

        private void OnDestinationParked()
        {
            if (finishingLevel) return;
            finishingLevel = true;

            SyncObjectivesToUI(force: true);
            levelUI?.ShowCompletion();
        }

        private void RefreshHelmetAndSignalsUI()
        {
            if (helmetController != null)
            {
                bool rider = helmetController.RiderHelmetEquipped;
                bool boarded = helmetController.PillionBoarded;
                bool pillion = helmetController.PillionHelmetEquipped;

                bool allClear = rider && (!boarded || pillion);
                string label = !rider
                    ? "[H] EQUIP HELMET"
                    : (boarded && !pillion ? "[H] PILLION HELMET!" : "HELMET: ON");
                StickerHUDHelper.StyleBikeHelmetPill(helmetButtonBg, helmetStatusText, allClear, label);
            }

            bool leftOn = bike != null && bike.LeftSignalActive;
            bool rightOn = bike != null && bike.RightSignalActive;
            StickerHUDHelper.StyleBikeSignalChip(leftSignalChipBg, leftOn);
            StickerHUDHelper.StyleBikeSignalChip(rightSignalChipBg, rightOn);
        }

        private void SyncObjectivesToUI(bool force = false)
        {
            bool m1 = helmetController != null && helmetController.RiderHelmetEquipped;
            bool m2 = helmetController != null && helmetController.PillionBoarded && helmetController.PillionHelmetEquipped;
            bool m3 = speedCheckpointZone != null && speedCheckpointZone.ClearedCleanly;
            bool m4 = destinationBayZone != null && destinationBayZone.Completed;

            if (!force && m1 == lastRiderHelmet && m2 == lastPillionReady && m3 == lastCheckpointCleared && m4 == lastDestinationParked)
            {
                return;
            }

            lastRiderHelmet = m1;
            lastPillionReady = m2;
            lastCheckpointCleared = m3;
            lastDestinationParked = m4;

            levelUI?.UpdateLevel11Objectives(m1, m2, m3, m4);
        }
    }
}
