using TrafficTown2D.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using TrafficTown2D.Core;

namespace TrafficTown2D.Level5
{
    public class Level5UIController : MonoBehaviour
    {
        [Header("Mission Card (Top-Left)")]
        [SerializeField] private TMP_Text missionBadgeText;
        [SerializeField] private TMP_Text missionTitleText;
        [SerializeField] private TMP_Text missionObjectiveText;
        [SerializeField] private TMP_Text missionTimerText;

        [Header("Score & Status (Top-Right)")]
        [SerializeField] private TMP_Text scoreValueText;
        [SerializeField] private TMP_Text safetyValueText;
        [SerializeField] private Image safetyMeterFill;
        [SerializeField] private TMP_Text trafficFlowValueText;
        [SerializeField] private Image trafficFlowMeterFill;

        [Header("Feedback Toast (Top-Center)")]
        [SerializeField] private GameObject feedbackBanner;
        [SerializeField] private CanvasGroup feedbackGroup;
        [SerializeField] private TMP_Text feedbackMessageText;

        [Header("Control Panel (Bottom-Right)")]
        [SerializeField] private TMP_Text northSouthStatusText;
        [SerializeField] private TMP_Text eastWestStatusText;
        [SerializeField] private TMP_Text pedestrianStatusText;
        [SerializeField] private TMP_Text emergencyStatusText;
        [SerializeField] private TMP_Text phaseTimerText;
        [SerializeField] private TMP_Text vehiclesWaitingText;
        [SerializeField] private TMP_Text pedestriansWaitingText;
        [SerializeField] private Button changePhaseButton;
        [SerializeField] private Button pedestrianWalkButton;

        [Header("Pause Panel")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button pauseMenuButton;

        [Header("Grand Finale Certificate Panel")]
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private CanvasGroup completionGroup;
        [SerializeField] private TMP_Text completionTitleText;
        [SerializeField] private TMP_Text completionSubtitleText;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text safetyScoreText;
        [SerializeField] private TMP_Text flowScoreText;
        [SerializeField] private TMP_Text pedestriansCrossedText;
        [SerializeField] private TMP_Text emergenciesClearedText;
        [SerializeField] private TMP_Text collisionsText;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button backToMenuButton;

        private Coroutine feedbackRoutine;
        private bool isPaused = false;

        private void Awake()
        {
            if (completionPanel != null) completionPanel.SetActive(false);
            if (feedbackBanner != null) feedbackBanner.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);

            SanitizeLayout();
            InitializeButtons();
            LevelIntroController.Ensure(transform);
        }

        public void SanitizeLayout()
        {
            // 1. Compact Mission Card (Top-Left, max-width 292px)
            if (missionTitleText != null)
            {
                RectTransform rt = missionTitleText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(12f, -34f);
                rt.sizeDelta = new Vector2(268f, 22f);
                missionTitleText.fontSize = 14.5f;
                missionTitleText.color = ThemeColors.LightTextInk;

                RectTransform parentRt = rt.parent as RectTransform;
                if (parentRt != null && parentRt.name == "MissionCard")
                {
                    parentRt.anchoredPosition = new Vector2(16f, -16f);
                    parentRt.sizeDelta = new Vector2(292f, 122f);
                    StickerHUDHelper.RestyleCardNavy(parentRt.gameObject, ThemeColors.SkyBlue);
                }
            }

            if (missionObjectiveText != null)
            {
                RectTransform rt = missionObjectiveText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(12f, -58f);
                rt.sizeDelta = new Vector2(268f, 56f);
                missionObjectiveText.fontSize = 11.5f;
                missionObjectiveText.color = ThemeColors.LightTextInk;
            }

            if (missionTimerText != null)
            {
                RectTransform rt = missionTimerText.rectTransform;
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-12f, -10f);
                rt.sizeDelta = new Vector2(96f, 20f);
                missionTimerText.fontSize = 11.5f;
            }

            if (missionBadgeText != null && missionBadgeText.transform.parent != null)
            {
                RectTransform badgePillRt = missionBadgeText.transform.parent as RectTransform;
                if (badgePillRt != null && badgePillRt.name == "BadgePill")
                {
                    badgePillRt.anchorMin = new Vector2(0f, 1f);
                    badgePillRt.anchorMax = new Vector2(0f, 1f);
                    badgePillRt.pivot = new Vector2(0f, 1f);
                    badgePillRt.anchoredPosition = new Vector2(12f, -10f);
                    badgePillRt.sizeDelta = new Vector2(118f, 20f);
                    missionBadgeText.fontSize = 10.5f;
                }
            }

            // Ensure single unified Top-Center Feedback Toast
            if (feedbackBanner != null)
            {
                RectTransform fbrt = feedbackBanner.GetComponent<RectTransform>();
                if (fbrt != null)
                {
                    fbrt.anchorMin = new Vector2(0.5f, 1f);
                    fbrt.anchorMax = new Vector2(0.5f, 1f);
                    fbrt.pivot = new Vector2(0.5f, 1f);
                    fbrt.anchoredPosition = new Vector2(0f, -16f);
                    fbrt.sizeDelta = new Vector2(460f, 44f);
                }
                Image fbImg = feedbackBanner.GetComponent<Image>();
                if (fbImg != null) fbImg.raycastTarget = false;
            }

            // Ensure slim Top-Right ScoreCard & 64x64 PauseButton aligned cleanly without overlapping Flow meter
            if (scoreValueText != null && scoreValueText.transform.parent is RectTransform sCardRt && sCardRt.name == "ScoreCard")
            {
                sCardRt.anchorMin = new Vector2(1f, 1f);
                sCardRt.anchorMax = new Vector2(1f, 1f);
                sCardRt.pivot = new Vector2(1f, 1f);
                sCardRt.anchoredPosition = new Vector2(-92f, -16f);
                sCardRt.sizeDelta = new Vector2(284f, 56f);
                StickerHUDHelper.RestyleCardNavy(sCardRt.gameObject, ThemeColors.LightLavenderBorder);

                void PositionMeter(string labelName, string valName, string troughName, float startX)
                {
                    if (sCardRt.Find(labelName) is RectTransform lRt)
                    {
                        lRt.anchorMin = new Vector2(0f, 1f);
                        lRt.anchorMax = new Vector2(0f, 1f);
                        lRt.pivot = new Vector2(0f, 1f);
                        lRt.anchoredPosition = new Vector2(startX, -7f);
                        lRt.sizeDelta = new Vector2(54f, 14f);
                    }
                    if (sCardRt.Find(valName) is RectTransform vRt)
                    {
                        vRt.anchorMin = new Vector2(0f, 1f);
                        vRt.anchorMax = new Vector2(0f, 1f);
                        vRt.pivot = new Vector2(1f, 1f);
                        vRt.anchoredPosition = new Vector2(startX + 86f, -7f);
                        vRt.sizeDelta = new Vector2(36f, 14f);
                    }
                    if (sCardRt.Find(troughName) is RectTransform tRt)
                    {
                        tRt.anchorMin = new Vector2(0f, 1f);
                        tRt.anchorMax = new Vector2(0f, 1f);
                        tRt.pivot = new Vector2(0f, 1f);
                        tRt.anchoredPosition = new Vector2(startX, -30f);
                        tRt.sizeDelta = new Vector2(86f, 10f);
                    }
                }
                PositionMeter("SafLabel", "SafVal", "SafTrough", 88f);
                PositionMeter("FlowLabel", "FlowVal", "FlowTrough", 186f);
            }
            StickerHUDHelper.ScrubYellowBoxes(transform);
            Transform legacyPauseTr = transform.Find("PauseBtn");
            if (legacyPauseTr != null) legacyPauseTr.gameObject.SetActive(false);
            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);

            // Deactivate any overlapping StickerMissionCard so only MissionCard (with timer) renders
            Transform dupSticker = transform.Find("StickerMissionCard");
            if (dupSticker != null) dupSticker.gameObject.SetActive(false);

            // 2. Narrow Traffic Control Panel (width: 240px docked flush against right screen edge, Deep Slate Navy #16213E)
            if (northSouthStatusText != null)
            {
                RectTransform rt = northSouthStatusText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(12f, -38f);
                rt.sizeDelta = new Vector2(228f, 20f);
                northSouthStatusText.fontSize = 11.5f;
                northSouthStatusText.fontStyle = FontStyles.Bold;
                northSouthStatusText.richText = true;
                northSouthStatusText.color = ThemeColors.LightTextInk;

                RectTransform ctrlPanelRt = rt.parent as RectTransform;
                if (ctrlPanelRt != null && ctrlPanelRt.name == "TrafficControlPanel")
                {
                    ctrlPanelRt.anchorMin = new Vector2(1f, 0f);
                    ctrlPanelRt.anchorMax = new Vector2(1f, 0f);
                    ctrlPanelRt.pivot = new Vector2(1f, 0f);
                    ctrlPanelRt.anchoredPosition = new Vector2(-12f, 16f);
                    ctrlPanelRt.sizeDelta = new Vector2(252f, 304f);

                    Image panelImg = ctrlPanelRt.GetComponent<Image>();
                    if (panelImg != null)
                    {
                        panelImg.sprite = StickerAssetFactory.GetCard();
                        panelImg.type = Image.Type.Sliced;
                        panelImg.color = ThemeColors.LightCardCream;
                    }
                    StickerAssetFactory.ApplyCardOutline(ctrlPanelRt.gameObject, ThemeColors.SkyBlue);

                    TMP_Text pTitle = ctrlPanelRt.Find("Title")?.GetComponent<TMP_Text>();
                    if (pTitle != null)
                    {
                        pTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
                        pTitle.rectTransform.anchorMax = new Vector2(0f, 1f);
                        pTitle.rectTransform.pivot = new Vector2(0f, 1f);
                        pTitle.rectTransform.anchoredPosition = new Vector2(12f, -10f);
                        pTitle.rectTransform.sizeDelta = new Vector2(138f, 20f);
                        pTitle.fontSize = 12.5f;
                        pTitle.enableWordWrapping = false;
                        pTitle.color = ThemeColors.LightTextInk;
                    }
                }
            }

            if (eastWestStatusText != null)
            {
                RectTransform rt = eastWestStatusText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(12f, -60f);
                rt.sizeDelta = new Vector2(228f, 20f);
                eastWestStatusText.fontSize = 11.5f;
                eastWestStatusText.fontStyle = FontStyles.Bold;
                eastWestStatusText.richText = true;
                eastWestStatusText.color = ThemeColors.LightTextInk;
            }

            if (pedestrianStatusText != null)
            {
                RectTransform rt = pedestrianStatusText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(12f, -82f);
                rt.sizeDelta = new Vector2(228f, 20f);
                pedestrianStatusText.fontSize = 11.5f;
                pedestrianStatusText.fontStyle = FontStyles.Bold;
                pedestrianStatusText.richText = true;
                pedestrianStatusText.color = ThemeColors.LightTextInk;
            }

            if (emergencyStatusText != null)
            {
                RectTransform rt = emergencyStatusText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(12f, -104f);
                rt.sizeDelta = new Vector2(228f, 20f);
                emergencyStatusText.fontSize = 11f;
                emergencyStatusText.fontStyle = FontStyles.Bold;
                emergencyStatusText.color = ThemeColors.LightTextInk;
            }

            if (phaseTimerText != null)
            {
                RectTransform rt = phaseTimerText.rectTransform;
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-12f, -10f);
                rt.sizeDelta = new Vector2(88f, 20f);
                phaseTimerText.fontSize = 10f;
                phaseTimerText.enableWordWrapping = false;
                phaseTimerText.alignment = TextAlignmentOptions.Right;
                phaseTimerText.color = ThemeColors.LightTextInk;
            }

            if (vehiclesWaitingText != null)
            {
                RectTransform rt = vehiclesWaitingText.rectTransform;
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(12f, -130f);
                rt.sizeDelta = new Vector2(110f, 18f);
                vehiclesWaitingText.fontSize = 10.5f;
                vehiclesWaitingText.color = ThemeColors.LightTextInk;
            }

            if (pedestriansWaitingText != null)
            {
                RectTransform rt = pedestriansWaitingText.rectTransform;
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-12f, -130f);
                rt.sizeDelta = new Vector2(110f, 18f);
                pedestriansWaitingText.fontSize = 10.5f;
                pedestriansWaitingText.alignment = TextAlignmentOptions.Right;
                pedestriansWaitingText.color = ThemeColors.LightTextInk;
            }

            if (changePhaseButton != null)
            {
                RectTransform rt = changePhaseButton.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 64f);
                rt.sizeDelta = new Vector2(228f, 42f);
                Image bImg = changePhaseButton.GetComponent<Image>();
                if (bImg != null) bImg.color = ThemeColors.LightPrimaryLavender;
                TMP_Text bt = changePhaseButton.GetComponentInChildren<TMP_Text>(true);
                if (bt != null) { bt.text = "CHANGE PHASE [Space]"; bt.fontSize = 11.5f; bt.color = ThemeColors.LightTextViolet; }
            }

            if (pedestrianWalkButton != null)
            {
                RectTransform rt = pedestrianWalkButton.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 12f);
                rt.sizeDelta = new Vector2(228f, 42f);
                Image bImg = pedestrianWalkButton.GetComponent<Image>();
                if (bImg != null) bImg.color = ThemeColors.LightSkyMist;
                TMP_Text bt = pedestrianWalkButton.GetComponentInChildren<TMP_Text>(true);
                if (bt != null) { bt.text = "PED CROSSING [P]"; bt.fontSize = 11.5f; bt.color = ThemeColors.LightTextInk; }
            }

            // 3. Stats Column in Grand Finale Certificate Panel
            if (completionPanel != null)
            {
                Transform certCard = completionPanel.transform.Find("CertCard");
                if (certCard != null)
                {
                    Transform statsCol = certCard.Find("StatsCol");
                    if (statsCol != null)
                    {
                        RectTransform statsRt = statsCol as RectTransform;
                        if (statsRt != null)
                        {
                            statsRt.sizeDelta = new Vector2(330f, 280f);
                        }

                        Transform scoreRow = statsCol.Find("ScoreRow");
                        if (scoreRow != null) ((RectTransform)scoreRow).anchoredPosition = new Vector2(0f, -40f);

                        Transform safetyRow = statsCol.Find("SafetyRow");
                        if (safetyRow != null) ((RectTransform)safetyRow).anchoredPosition = new Vector2(0f, -76f);

                        Transform flowRow = statsCol.Find("FlowRow");
                        if (flowRow != null) ((RectTransform)flowRow).anchoredPosition = new Vector2(0f, -112f);

                        Transform pedRow = statsCol.Find("PedRow");
                        if (pedRow != null) ((RectTransform)pedRow).anchoredPosition = new Vector2(0f, -148f);

                        Transform emgRow = statsCol.Find("EmgRow");
                        if (emgRow != null) ((RectTransform)emgRow).anchoredPosition = new Vector2(0f, -184f);

                        Transform colRow = statsCol.Find("CollisionRow");
                        if (colRow == null)
                        {
                            GameObject newRow = new GameObject("CollisionRow");
                            newRow.transform.SetParent(statsCol, false);
                            RectTransform rowRt = newRow.AddComponent<RectTransform>();
                            rowRt.anchorMin = new Vector2(0f, 1f);
                            rowRt.anchorMax = new Vector2(1f, 1f);
                            rowRt.pivot = new Vector2(0.5f, 1f);
                            rowRt.anchoredPosition = new Vector2(0f, -220f);
                            rowRt.sizeDelta = new Vector2(0f, 26f);

                            GameObject lblObj = new GameObject("Label");
                            lblObj.transform.SetParent(newRow.transform, false);
                            RectTransform lblRt = lblObj.AddComponent<RectTransform>();
                            lblRt.anchorMin = new Vector2(0f, 0.5f);
                            lblRt.anchorMax = new Vector2(0f, 0.5f);
                            lblRt.pivot = new Vector2(0f, 0.5f);
                            lblRt.anchoredPosition = new Vector2(16f, 0f);
                            lblRt.sizeDelta = new Vector2(200f, 24f);
                            TMP_Text lbl = lblObj.AddComponent<TextMeshProUGUI>();
                            lbl.text = "Traffic Collisions";
                            lbl.fontSize = 12f;
                            lbl.color = new Color(0.6f, 0.7f, 0.85f, 1f);

                            GameObject valObj = new GameObject("Val");
                            valObj.transform.SetParent(newRow.transform, false);
                            RectTransform valRt = valObj.AddComponent<RectTransform>();
                            valRt.anchorMin = new Vector2(1f, 0.5f);
                            valRt.anchorMax = new Vector2(1f, 0.5f);
                            valRt.pivot = new Vector2(1f, 0.5f);
                            valRt.anchoredPosition = new Vector2(-16f, 0f);
                            valRt.sizeDelta = new Vector2(100f, 24f);
                            TMP_Text val = valObj.AddComponent<TextMeshProUGUI>();
                            val.text = "0";
                            val.fontSize = 13f;
                            val.alignment = TextAlignmentOptions.Right;
                            val.fontStyle = FontStyles.Bold;
                            val.color = Color.white;

                            collisionsText = val;
                        }
                        else
                        {
                            ((RectTransform)colRow).anchoredPosition = new Vector2(0f, -220f);
                            if (collisionsText == null)
                            {
                                collisionsText = colRow.Find("Val")?.GetComponent<TMP_Text>();
                            }
                        }
                    }
                }
            }
        }

        public void InitializeButtons()
        {
            if (changePhaseButton != null)
            {
                changePhaseButton.onClick.RemoveAllListeners();
                changePhaseButton.onClick.AddListener(() =>
                {
                    if (TrafficPhaseController.Instance != null)
                        TrafficPhaseController.Instance.RequestPhaseChange();
                });
            }

            if (pedestrianWalkButton != null)
            {
                pedestrianWalkButton.onClick.RemoveAllListeners();
                pedestrianWalkButton.onClick.AddListener(() =>
                {
                    if (TrafficPhaseController.Instance != null)
                        TrafficPhaseController.Instance.RequestPedestrianPhase();
                });
            }

            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            }

            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.RemoveAllListeners();
                backToMenuButton.onClick.AddListener(OnBackToMenuClicked);
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(ResumeGame);
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(RestartGame);
            }

            if (pauseMenuButton != null)
            {
                pauseMenuButton.onClick.RemoveAllListeners();
                pauseMenuButton.onClick.AddListener(OnBackToMenuClicked);
            }
        }

        private void Start()
        {
            SanitizeLayout();
            InitializeButtons();

            if (Level5MissionManager.Instance != null)
            {
                Level5MissionManager.Instance.MissionStarted += UpdateMissionUI;
                Level5MissionManager.Instance.MissionCompleted += OnMissionCompleted;
                Level5MissionManager.Instance.MissionFailed += ShowMissionFailedPanel;
                Level5MissionManager.Instance.LevelCompleted += ShowGrandFinaleCertificate;
            }

            if (Level5SafetyManager.Instance != null)
            {
                Level5SafetyManager.Instance.ScoreChanged += UpdateScoreUI;
                Level5SafetyManager.Instance.SafetyScoreChanged += UpdateSafetyUI;
                Level5SafetyManager.Instance.TrafficFlowChanged += UpdateTrafficFlowUI;
                Level5SafetyManager.Instance.FeedbackTriggered += ShowFeedback;

                UpdateScoreUI(Level5SafetyManager.Instance.Score);
                UpdateSafetyUI(Level5SafetyManager.Instance.SafetyScore);
                UpdateTrafficFlowUI(Level5SafetyManager.Instance.TrafficFlowScore);
            }
        }

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;

            // Toggle pause on Escape (New Input System with fallback)
            bool escPressed = false;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame) escPressed = true;
            }
            if (!escPressed)
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true;
                }
                catch {}
            }

            if (escPressed)
            {
                TogglePause();
            }

            // Tow Truck quick clear on 'C'
            bool cPressed = false;
            if (kb != null)
            {
                if (kb.cKey.wasPressedThisFrame) cPressed = true;
            }
            if (!cPressed)
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.C)) cPressed = true;
                }
                catch {}
            }
#if UNITY_ANDROID
            if (!cPressed && TrafficTown2D.Core.GameInputHelper.WasVirtualCDown())
            {
                cPressed = true;
            }
#endif
            if (cPressed)
            {
                DispatchTowTruck();
            }

            // Update mission timer
            if (Level5MissionManager.Instance != null && Level5MissionManager.Instance.IsMissionRunning)
            {
                float left = Level5MissionManager.Instance.TimeRemaining;
                if (missionTimerText != null)
                {
                    missionTimerText.text = $"Time: {Mathf.CeilToInt(left)}s";
                }
            }

            UpdateControlPanel();
        }

        private void UpdateControlPanel()
        {
            if (TrafficPhaseController.Instance == null) return;

            IntersectionPhase phase = TrafficPhaseController.Instance.CurrentPhase;
            bool transitioning = TrafficPhaseController.Instance.IsTransitioning;

            // North/South status (white label + color-coded status badge)
            if (northSouthStatusText != null)
            {
                string badge = "<color=#B91C1C>[RED]</color>";
                if (phase == IntersectionPhase.NorthSouthGreen)
                    badge = "<color=#047857>[GREEN]</color>";
                else if (phase == IntersectionPhase.NorthSouthYellow)
                    badge = "<color=#B45309>[YELLOW]</color>";

                northSouthStatusText.richText = true;
                northSouthStatusText.text = $"NORTH / SOUTH:  {badge}";
                northSouthStatusText.color = ThemeColors.LightTextInk;
            }

            // East/West status
            if (eastWestStatusText != null)
            {
                string badge = "<color=#B91C1C>[RED]</color>";
                if (phase == IntersectionPhase.EastWestGreen)
                    badge = "<color=#047857>[GREEN]</color>";
                else if (phase == IntersectionPhase.EastWestYellow)
                    badge = "<color=#B45309>[YELLOW]</color>";

                eastWestStatusText.richText = true;
                eastWestStatusText.text = $"EAST / WEST:       {badge}";
                eastWestStatusText.color = ThemeColors.LightTextInk;
            }

            // Pedestrian status
            if (pedestrianStatusText != null)
            {
                string badge = "<color=#B91C1C>[DON'T WALK]</color>";
                if (phase == IntersectionPhase.PedestrianWalk)
                    badge = "<color=#047857>[WALK]</color>";
                else if (phase == IntersectionPhase.PedestrianClearance)
                    badge = "<color=#B45309>[CLEARING]</color>";

                pedestrianStatusText.richText = true;
                pedestrianStatusText.text = $"PEDESTRIANS:    {badge}";
                pedestrianStatusText.color = ThemeColors.LightTextInk;
            }

            // Waiting counters
            if (vehiclesWaitingText != null)
            {
                int totalWaiting = TrafficQueueManager.Instance != null ? TrafficQueueManager.Instance.TotalWaiting : 0;
                vehiclesWaitingText.text = $"Cars Waiting: {totalWaiting}";
            }

            if (pedestriansWaitingText != null)
            {
                int pedWaiting = PedestrianIntersectionManager.Instance != null ? PedestrianIntersectionManager.Instance.WaitingCount : 0;
                pedestriansWaitingText.text = $"Peds Waiting: {pedWaiting}";
            }

            // Emergency status & Accident alert
            if (emergencyStatusText != null)
            {
                if (TrafficQueueManager.Instance != null && TrafficQueueManager.Instance.HasCrashedVehicles())
                {
                    emergencyStatusText.text = "ACCIDENT: [!] TOW TRUCK [Press C]";
                    emergencyStatusText.color = new Color(1f, 0.45f, 0.2f, 1f);
                }
                else if (EmergencyVehicleManager.Instance != null && EmergencyVehicleManager.Instance.IsEmergencyActive)
                {
                    emergencyStatusText.text = $"EMERGENCY: AMBULANCE [{EmergencyVehicleManager.Instance.ActiveDirection.ToString().ToUpper()}]";
                    emergencyStatusText.color = ThemeColors.StopRed;
                }
                else
                {
                    emergencyStatusText.text = "EMERGENCY: None";
                    emergencyStatusText.color = ThemeColors.LightTextInk;
                }
            }

            // Phase timer text
            if (phaseTimerText != null)
            {
                if (transitioning)
                {
                    phaseTimerText.text = "TRANSITION...";
                    phaseTimerText.color = ThemeColors.Amber;
                }
                else
                {
                    int elapsed = Mathf.FloorToInt(TrafficPhaseController.Instance.PhaseElapsedTime);
                    phaseTimerText.text = $"ACTIVE ({elapsed}s)";
                    phaseTimerText.color = Color.white;
                }
            }
        }

        private void UpdateMissionUI(Level5MissionConfig config)
        {
            currentMissionConfig = config;
            currentGoalStatus = 0;
            if (missionBadgeText != null) missionBadgeText.text = $"MISSION {config.index} OF 5";
            if (missionTitleText != null) missionTitleText.text = config.name;
            if (missionObjectiveText != null) missionObjectiveText.text = config.objective;
            ShowFeedback($"Starting Mission {config.index}: {config.name}");
        }

        private void OnMissionCompleted(Level5MissionConfig config)
        {
            if (config != null && config.index >= 1 && config.index <= 5)
            {
                missionStatus[config.index - 1] = 1;
                currentGoalStatus = 1;
                if (missionObjectiveText != null) missionObjectiveText.text = $"[OK] {config.objective}";
            }
            ShowFeedback($"Mission {config.index} Complete! +{config.reward} PTS");
        }

        private void UpdateScoreUI(int score)
        {
            if (scoreValueText != null) scoreValueText.text = score.ToString("N0");
        }

        private void UpdateSafetyUI(float safety)
        {
            if (safetyValueText != null) safetyValueText.text = $"{Mathf.RoundToInt(safety)}%";
            if (safetyMeterFill != null)
            {
                safetyMeterFill.fillAmount = safety / 100f;
                safetyMeterFill.color = (safety >= 70f) 
                    ? ThemeColors.Emerald 
                    : (safety >= 40f ? ThemeColors.Amber : ThemeColors.Crimson);
            }
        }

        private void UpdateTrafficFlowUI(float flow)
        {
            if (trafficFlowValueText != null) trafficFlowValueText.text = $"{Mathf.RoundToInt(flow)}%";
            if (trafficFlowMeterFill != null)
            {
                trafficFlowMeterFill.fillAmount = flow / 100f;
                trafficFlowMeterFill.color = (flow >= 60f) 
                    ? ThemeColors.LightLavenderBorder 
                    : (flow >= 35f ? ThemeColors.Amber : ThemeColors.Crimson);
            }
        }

        public void ShowFeedback(string message)
        {
            if (feedbackBanner == null || feedbackMessageText == null || string.IsNullOrEmpty(message)) return;

            string up = message.ToUpperInvariant();
            bool isWarn = up.Contains("VIOLATION") || up.Contains("COLLISION") || up.Contains("CRASH") || up.Contains("FAIL") || up.Contains("PENALTY") || up.Contains("WAIT") || up.Contains("RED") || up.Contains("DANGER") || up.Contains("(-");
            FeedbackBannerQueue q = FeedbackBannerQueue.Attach(feedbackBanner, feedbackGroup);
            q.Enqueue(message, isWarn, (msg, warn) =>
            {
                feedbackMessageText.text = msg;
                Image fbImg = feedbackBanner.GetComponent<Image>();
                if (fbImg != null)
                {
                    string u = msg.ToUpperInvariant();
                    bool isPos = !warn && (u.Contains("COMPLETE") || u.Contains("SAFE") || u.Contains("CLEARED") || u.Contains("(+") || u.Contains("[OK]") || u.Contains("✓"));
                    fbImg.color = warn ? ThemeColors.LightCoral : (isPos ? ThemeColors.LightMint : ThemeColors.LightSkyMist);
                    feedbackMessageText.color = warn ? ThemeColors.LightTextDanger : (isPos ? ThemeColors.LightTextPositive : ThemeColors.LightTextInk);
                    StickerAssetFactory.ApplyPillOutline(feedbackBanner, warn ? ThemeColors.Crimson : (isPos ? ThemeColors.Emerald : ThemeColors.SkyBlue));
                }
            });
        }

        private IEnumerator FeedbackAnimationRoutine(string message)
        {
            feedbackMessageText.text = message;
            Image fbImg = feedbackBanner.GetComponent<Image>();
            if (fbImg != null)
            {
                string up = message != null ? message.ToUpperInvariant() : "";
                bool isWarn = up.Contains("VIOLATION") || up.Contains("COLLISION") || up.Contains("CRASH") || up.Contains("FAIL") || up.Contains("PENALTY") || up.Contains("WAIT") || up.Contains("RED") || up.Contains("DANGER") || up.Contains("(-");
                bool isPos = !isWarn && (up.Contains("COMPLETE") || up.Contains("SAFE") || up.Contains("CLEARED") || up.Contains("(+") || up.Contains("[OK]") || up.Contains("✓"));
                fbImg.color = isWarn ? ThemeColors.LightCoral : (isPos ? ThemeColors.LightMint : ThemeColors.LightSkyMist);
                feedbackMessageText.color = isWarn ? ThemeColors.LightTextDanger : (isPos ? ThemeColors.LightTextPositive : ThemeColors.LightTextInk);
                StickerAssetFactory.ApplyPillOutline(feedbackBanner, isWarn ? ThemeColors.Crimson : (isPos ? ThemeColors.Emerald : ThemeColors.SkyBlue));
            }
            feedbackBanner.SetActive(true);

            if (feedbackGroup != null)
            {
                feedbackGroup.alpha = 0f;
                float t = 0f;
                while (t < 0.25f)
                {
                    t += Time.unscaledDeltaTime;
                    feedbackGroup.alpha = Mathf.Lerp(0f, 1f, t / 0.25f);
                    yield return null;
                }
                feedbackGroup.alpha = 1f;

                yield return new WaitForSecondsRealtime(2.8f);

                t = 0f;
                while (t < 0.3f)
                {
                    t += Time.unscaledDeltaTime;
                    feedbackGroup.alpha = Mathf.Lerp(1f, 0f, t / 0.3f);
                    yield return null;
                }
                feedbackGroup.alpha = 0f;
            }
            else
            {
                yield return new WaitForSecondsRealtime(2.8f);
            }

            feedbackBanner.SetActive(false);
            feedbackRoutine = null;
        }

        public void ShowGrandFinaleCertificate()
        {
            if (completionPanel != null) completionPanel.SetActive(false);
            Time.timeScale = 0f;

            int completedMissions = 0;
            for (int i = 0; i < 5; i++)
            {
                if (missionStatus[i] == 1) completedMissions++;
            }
            int requiredMissions = 5;

            if (Level5SafetyManager.Instance != null)
            {
                Level5SafetyManager.Instance.SetFinalMissionCompletionScore(completedMissions, requiredMissions);
            }
            int score = Level5SafetyManager.Instance != null ? Level5SafetyManager.Instance.Score : TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
            int starCount = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedMissions, requiredMissions);
            if (starCount >= 1)
            {
                TrafficTown2D.Gameplay.LevelProgressManager.SaveLevelStars(5, starCount, score);
            }
            bool canAdvance = starCount >= 2;

            if (!canAdvance)
            {
                GameObject failModal = StickerHUDHelper.CreateFailModal(
                    transform.parent ?? transform,
                    TrafficTown2D.Gameplay.LevelProgressManager.BuildFailSummaryMessage(starCount, completedMissions, requiredMissions),
                    RestartGame,
                    OnBackToMenuClicked
                );
                failModal.SetActive(true);
                failModal.transform.SetAsLastSibling();
                return;
            }

            if (canAdvance)
            {
                if (starCount > PlayerPrefs.GetInt("Level_5_Stars", 0)) PlayerPrefs.SetInt("Level_5_Stars", starCount);
                if (score > PlayerPrefs.GetInt("Level_5_Score", 0)) PlayerPrefs.SetInt("Level_5_Score", score);
                PlayerPrefs.SetInt("Level_5_Completed", 1);
                PlayerPrefs.SetInt("Level5_Completed", 1);
                PlayerPrefs.SetInt("Level6_Unlocked", 1);
                PlayerPrefs.SetInt("LastCompletedLevel", 5);
                PlayerPrefs.Save();
            }

            GameObject winModal = StickerHUDHelper.CreateWinModal(
                transform.parent ?? transform,
                score,
                starCount,
                completedMissions,
                5,
                () => {
                    Time.timeScale = 1f;
                    SceneLoader sl = SceneLoader.Instance ?? UnityEngine.Object.FindAnyObjectByType<SceneLoader>();
                    if (sl != null) sl.LoadLevelByNumber(6);
                    else SceneManager.LoadScene(SceneLoader.SixthLevelSceneName);
                },
                RestartGame,
                OnBackToMenuClicked
            );
            winModal.SetActive(true);
            winModal.transform.SetAsLastSibling();
        }

        public void DispatchTowTruck()
        {
            if (TrafficQueueManager.Instance != null && TrafficQueueManager.Instance.HasCrashedVehicles())
            {
                int cleared = TrafficQueueManager.Instance.ClearAllCrashedVehicles();
                if (cleared > 0)
                {
                    if (Level5SafetyManager.Instance != null)
                    {
                        Level5SafetyManager.Instance.AddScore(15);
                    }
                    ShowFeedback($"[OK] Tow truck cleared {cleared} accident vehicle(s)! (+15 PTS)");
                }
            }
        }

        private GameObject failModalInstance;
        private int[] missionStatus = new int[5];
        private Level5MissionConfig currentMissionConfig;
        private int currentGoalStatus = 0;

        public void ShowMissionFailedPanel(string reason)
        {
            Time.timeScale = 0f;
            if (currentMissionConfig != null && currentMissionConfig.index >= 1 && currentMissionConfig.index <= 5)
            {
                missionStatus[currentMissionConfig.index - 1] = 2;
                currentGoalStatus = 2;
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    $"MISSION {currentMissionConfig.index} / 5",
                    currentMissionConfig.name,
                    new string[] { currentMissionConfig.objective },
                    new int[] { 2 }
                );
            }
            string hint = string.IsNullOrEmpty(reason) ? "Ensure safe signal intervals and clear intersections before changing phases." : reason;
            Transform parentCanvas = transform.parent != null ? transform.parent : transform;
            if (failModalInstance != null) Destroy(failModalInstance);
            failModalInstance = StickerHUDHelper.CreateFailModal(
                parentCanvas,
                hint,
                RestartGame,
                OnBackToMenuClicked
            );
            failModalInstance.SetActive(true);
            failModalInstance.transform.SetAsLastSibling();
        }

        private GameObject stickerPauseModal;

        public void TogglePause()
        {
            if (completionPanel != null && completionPanel.activeSelf) return;

            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
            if (pausePanel != null) pausePanel.SetActive(false);

            if (isPaused)
            {
                if (stickerPauseModal == null)
                {
                    stickerPauseModal = StickerHUDHelper.CreatePauseModal(
                        transform.parent ?? transform,
                        ResumeGame,
                        RestartGame,
                        OnBackToMenuClicked
                    );
                }
                if (stickerPauseModal != null)
                {
                    stickerPauseModal.SetActive(true);
                    stickerPauseModal.transform.SetAsLastSibling();
                }
            }
            else if (stickerPauseModal != null)
            {
                stickerPauseModal.SetActive(false);
            }
        }

        public void ResumeGame()
        {
            isPaused = false;
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (stickerPauseModal != null) stickerPauseModal.SetActive(false);
        }

        public void RestartGame()
        {
            isPaused = false;
            Time.timeScale = 1f;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (stickerPauseModal != null) stickerPauseModal.SetActive(false);
            if (Level5MissionManager.Instance != null)
            {
                Level5MissionManager.Instance.RestartLevel();
            }
        }

        private void OnPlayAgainClicked()
        {
            Time.timeScale = 1f;
            if (completionPanel != null) completionPanel.SetActive(false);
            if (Level5MissionManager.Instance != null)
            {
                Level5MissionManager.Instance.RestartLevel();
            }
        }

        private void OnBackToMenuClicked()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
