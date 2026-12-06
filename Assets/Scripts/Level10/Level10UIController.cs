using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrafficTown2D.Core;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Complete HUD & Modal controller for Level 10: Railway Level Crossing Master.
    /// Matches Levels 6-9 Sticker visual style with non-overlapping Top-Left Mission Card,
    /// Top-Right Score & Safety Bar + Pause Button, Top-Center Status Pill & Feedback Toast,
    /// Bottom-Left Digital Speedometer + Warning Badge above it, Bottom-Center Key Hints,
    /// Bottom-Right Minimap, Mission 5 Scan Overlay, Mission 6 Emergency Stall Bar,
    /// one-time How To Play modal, Try Again modal, and Level Complete modal.
    /// </summary>
    public class Level10UIController : MonoBehaviour
    {
        public static Level10UIController Instance { get; private set; }

        [Header("HUD Elements")]
        public RectTransform missionCardRoot;
        public TMP_Text scoreText;
        public TMP_Text safetyPercentText;
        public Image safetyBarFill;

        public GameObject statusPillRoot;
        public Image statusPillBg;
        public TMP_Text statusPillTitle;
        public TMP_Text statusPillSub;

        public GameObject feedbackBanner;
        public Image feedbackBg;
        public TMP_Text feedbackText;

        public TMP_Text speedValueText;
        public TMP_Text speedGearText;
        public Image speedGearBg;
        public GameObject warningBadgeAboveSpeedo;
        public TMP_Text warningBadgeText;

        [Header("Mission Special Overlays")]
        public GameObject sightlineCalloutPanel;
        public TMP_Text sightlineCalloutText;
        public Image sightlineCalloutBg;

        public GameObject emergencyOverlay;
        public TMP_Text emergencyCountdownText;
        public Image ignitionBarFill;

        [Header("Minimap & Modals")]
        public Level10MiniMapController miniMap;
        public GameObject howToPlayModal;

        private GameObject pauseModalInstance;
        private GameObject failModalInstance;
        private GameObject winModalInstance;
        private Coroutine toastRoutine;
        private Coroutine warningRoutine;
        private Coroutine sightlineRoutine;

        private Level10MissionConfig activeConfig;
        private int[] activeGoalStatuses = new int[0];
        private bool introShownOnce;

        public bool IsIntroShowing => howToPlayModal != null && howToPlayModal.activeSelf;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (howToPlayModal == null)
            {
                howToPlayModal = transform.Find("Level10HowToPlayModal")?.gameObject;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnbindEvents();
        }

        private Image speedBarFill;

        private void Start()
        {
            TrafficTown2D.UI.LevelIntroController.HealRuntimeCanvasAndInput(gameObject.name, ensureIntro: false);
            Transform oldBar = transform.Find("ControlsBar");
            if (oldBar != null) oldBar.gameObject.SetActive(false);
            Transform oldBarS = transform.Find("ControlsBar_Shadow");
            if (oldBarS != null) oldBarS.gameObject.SetActive(false);
            StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("Q / E", "Signal"),
                ("R", "Engine"),
                ("F", "Exit")
            });
            speedBarFill = transform.Find("SpeedoCard/SpeedBar/Fill")?.GetComponent<Image>();
            if (statusPillRoot != null)
            {
                RectTransform prt = statusPillRoot.GetComponent<RectTransform>();
                if (prt != null) StickerHUDHelper.SetRect(prt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(330f, 44f));
            }
            if (feedbackBanner != null)
            {
                RectTransform fbrt = feedbackBanner.GetComponent<RectTransform>();
                if (fbrt != null) StickerHUDHelper.SetRect(fbrt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(440f, 42f));
            }
            if (warningBadgeAboveSpeedo != null) warningBadgeAboveSpeedo.SetActive(false);
            if (sightlineCalloutPanel != null) sightlineCalloutPanel.SetActive(false);
            BindEvents();
            BindPlayer(FindAnyObjectByType<Level10PlayerCar>());
            Transform speedoCardTr = transform.Find("SpeedoCard");
            if (speedoCardTr != null) StickerHUDHelper.RestyleCardNavy(speedoCardTr.gameObject, ThemeColors.SkyBlue);
            StickerHUDHelper.ScrubYellowBoxes(transform);
            RebindStaticButtons();
            ShowHowToPlayOnce();
        }

        private void Update()
        {
            if (howToPlayModal != null && howToPlayModal.activeSelf)
            {
                var kb = Keyboard.current;
                bool enterPressed = kb != null
                    ? (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    : (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter));
                if (enterPressed)
                {
                    DismissHowToPlay();
                }
            }
        }

        private void RebindStaticButtons()
        {
            if (howToPlayModal != null)
            {
                Button startBtn = howToPlayModal.transform.Find("Card/Face/StartLevel10Btn/Face")?.GetComponent<Button>()
                    ?? howToPlayModal.GetComponentInChildren<Button>(true);
                if (startBtn != null)
                {
                    if (!startBtn.gameObject.activeSelf) startBtn.gameObject.SetActive(true);
                    startBtn.enabled = true;
                    startBtn.interactable = true;

                    Image btnImg = startBtn.GetComponent<Image>();
                    if (btnImg != null)
                    {
                        btnImg.raycastTarget = true;
                        if (startBtn.targetGraphic == null) startBtn.targetGraphic = btnImg;
                    }

                    Graphic[] childGraphics = startBtn.GetComponentsInChildren<Graphic>(true);
                    for (int i = 0; i < childGraphics.Length; i++)
                    {
                        if (childGraphics[i] != startBtn.targetGraphic && childGraphics[i].gameObject != startBtn.gameObject)
                        {
                            childGraphics[i].raycastTarget = false;
                        }
                    }

                    Navigation nav = startBtn.navigation;
                    nav.mode = Navigation.Mode.None;
                    startBtn.navigation = nav;

                    startBtn.onClick.RemoveAllListeners();
                    startBtn.onClick.AddListener(DismissHowToPlay);
                }
            }

            Transform pauseRoot = transform.Find("StickerPauseButton");
            if (pauseRoot != null)
            {
                Button pauseBtn = pauseRoot.GetComponentInChildren<Button>(true);
                if (pauseBtn != null)
                {
                    pauseBtn.onClick.RemoveAllListeners();
                    pauseBtn.onClick.AddListener(TogglePause);
                }
            }
        }

        private void BindEvents()
        {
            if (Level10SafetyManager.Instance != null)
            {
                Level10SafetyManager.Instance.ScoreChanged -= UpdateScore;
                Level10SafetyManager.Instance.SafetyChanged -= UpdateSafety;
                Level10SafetyManager.Instance.FeedbackRaised -= ShowFeedbackToast;
                Level10SafetyManager.Instance.FatalRuleViolated -= ShowTryAgainModal;

                Level10SafetyManager.Instance.ScoreChanged += UpdateScore;
                Level10SafetyManager.Instance.SafetyChanged += UpdateSafety;
                Level10SafetyManager.Instance.FeedbackRaised += ShowFeedbackToast;
                Level10SafetyManager.Instance.FatalRuleViolated += ShowTryAgainModal;

                UpdateScore(Level10SafetyManager.Instance.Score);
                UpdateSafety(Level10SafetyManager.Instance.SafetyRating);
            }
        }

        private void UnbindEvents()
        {
            if (Level10SafetyManager.Instance != null)
            {
                Level10SafetyManager.Instance.ScoreChanged -= UpdateScore;
                Level10SafetyManager.Instance.SafetyChanged -= UpdateSafety;
                Level10SafetyManager.Instance.FeedbackRaised -= ShowFeedbackToast;
                Level10SafetyManager.Instance.FatalRuleViolated -= ShowTryAgainModal;
            }
        }

        public void BindPlayer(Level10PlayerCar player)
        {
            if (player == null) return;
            player.SpeedChanged -= UpdateSpeedometer;
            player.SpeedChanged += UpdateSpeedometer;
            player.StatusGearChanged -= UpdateGearStatus;
            player.StatusGearChanged += UpdateGearStatus;
        }

        /// <summary>Shows the How To Play modal once at Mission 1 start.</summary>
        public void ShowHowToPlayOnce()
        {
            if (introShownOnce || howToPlayModal == null) return;
            introShownOnce = true;

            howToPlayModal.SetActive(true);
            CanvasGroup cg = howToPlayModal.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 1f;
                cg.interactable = true;
                cg.blocksRaycasts = true;
            }
            howToPlayModal.transform.SetAsLastSibling();
            RebindStaticButtons();
            FindAnyObjectByType<Level10PlayerCar>()?.SetControlEnabled(false);
            Time.timeScale = 0f;
            GameManager.Instance?.SetState(GameState.Paused);
            ClearEventSelectionAndButtonNavigation();
        }

        public void DismissHowToPlay()
        {
            if (howToPlayModal != null)
            {
                CanvasGroup cg = howToPlayModal.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 0f;
                    cg.interactable = false;
                    cg.blocksRaycasts = false;
                }
                howToPlayModal.SetActive(false);
            }
            ClearEventSelectionAndButtonNavigation();
            GameInputHelper.ResetAllVirtualInputs();
            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.Playing);
            FindAnyObjectByType<Level10PlayerCar>()?.SetControlEnabled(true);
        }

        public void UpdateMissionHUD(Level10MissionConfig config, int[] goalStatuses)
        {
            activeConfig = config;
            activeGoalStatuses = goalStatuses ?? new int[0];
            if (config == null) return;

            missionCardRoot = StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {config.missionNumber} / 6",
                config.title,
                config.objectives,
                activeGoalStatuses);

            if (missionCardRoot != null)
            {
                missionCardRoot.sizeDelta = new Vector2(292f, missionCardRoot.sizeDelta.y + 22f);
                Transform faceTr = missionCardRoot.Find("Face");
                if (faceTr != null)
                {
                    Transform tipTr = faceTr.Find("RuleTipText");
                    TMP_Text tipTmp = tipTr != null ? tipTr.GetComponent<TMP_Text>() : null;
                    if (tipTmp == null)
                    {
                        GameObject tipGo = new GameObject("RuleTipText", typeof(RectTransform), typeof(TextMeshProUGUI));
                        tipGo.transform.SetParent(faceTr, false);
                        RectTransform rt = tipGo.GetComponent<RectTransform>();
                        StickerHUDHelper.SetRect(rt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 6f), new Vector2(-24f, 22f));
                        rt.pivot = new Vector2(0f, 0f);
                        tipTmp = tipGo.GetComponent<TMP_Text>();
                        tipTmp.fontSize = 10.5f;
                        tipTmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
                        tipTmp.alignment = TextAlignmentOptions.Left;
                        tipTmp.color = ThemeColors.LightTextViolet;
                        tipTmp.textWrappingMode = TextWrappingModes.Normal;
                        tipTmp.raycastTarget = false;
                        TMP_FontAsset font = StickerHUDHelper.GetFont();
                        if (font != null) tipTmp.font = font;
                    }
                    tipTmp.text = config.ruleTip;
                }
            }

            if (miniMap != null)
            {
                miniMap.SetWaypoint(new Vector2(config.roadCenterX, config.crossingY));
            }
        }

        public void UpdateScore(int score)
        {
            if (scoreText != null) scoreText.text = score.ToString();
        }

        public void UpdateSafety(float safety)
        {
            int pct = Mathf.RoundToInt(Mathf.Clamp(safety, 0f, 100f));
            if (safetyPercentText != null) safetyPercentText.text = $"SAFETY {pct}%";
            if (safetyBarFill != null)
            {
                float fill01 = Mathf.Clamp01(safety / 100f);
                RectTransform rt = safetyBarFill.rectTransform;
                rt.anchorMax = new Vector2(fill01, 1f);
                safetyBarFill.color = pct >= 70 ? ThemeColors.Emerald : (pct >= 40 ? ThemeColors.Amber : ThemeColors.Crimson);
            }
        }

        public void UpdateStatusPill(string title, string subtitle, Color pillColor)
        {
            bool isRed = pillColor.r > 0.75f && pillColor.g < 0.45f && pillColor.b < 0.45f;
            bool isAmberOrYellow = !isRed && pillColor.r > 0.75f && pillColor.g > 0.50f && pillColor.b < 0.45f;
            bool isGreen = !isRed && !isAmberOrYellow && pillColor.g > 0.60f && pillColor.b < 0.60f;
            Color bgCol = isRed ? ThemeColors.LightCoral : (isAmberOrYellow ? ThemeColors.LightButter : (isGreen ? ThemeColors.LightMint : ThemeColors.LightSkyMist));
            Color textCol = isRed ? ThemeColors.LightTextDanger : (isAmberOrYellow ? ThemeColors.LightTextWarning : (isGreen ? ThemeColors.LightTextPositive : ThemeColors.LightTextInk));
            Color outlineCol = isRed ? ThemeColors.Crimson : (isAmberOrYellow ? ThemeColors.Amber : (isGreen ? ThemeColors.Emerald : ThemeColors.SkyBlue));
            if (statusPillTitle != null)
            {
                statusPillTitle.text = title;
                statusPillTitle.color = textCol;
            }
            if (statusPillSub != null)
            {
                statusPillSub.text = subtitle;
                statusPillSub.color = textCol;
            }
            if (statusPillBg != null)
            {
                statusPillBg.color = bgCol;
                StickerAssetFactory.ApplyPillOutline(statusPillBg.gameObject, outlineCol);
            }
        }

        public void UpdateSpeedometer(float speedKmh, float limitKmh)
        {
            if (speedValueText != null)
            {
                int k = Mathf.RoundToInt(speedKmh);
                speedValueText.text = k.ToString();
                speedValueText.color = k > limitKmh ? ThemeColors.Crimson : ThemeColors.LightTextInk;
            }
            if (speedBarFill != null)
            {
                float maxRef = limitKmh > 0f ? limitKmh * 1.35f : 60f;
                float fill01 = Mathf.Clamp01(speedKmh / maxRef);
                speedBarFill.rectTransform.anchorMax = new Vector2(fill01, 1f);
                speedBarFill.color = speedKmh > limitKmh ? ThemeColors.Crimson : (speedKmh >= limitKmh * 0.85f ? ThemeColors.Amber : ThemeColors.Emerald);
            }
        }

        public void UpdateGearStatus(string gearLabel)
        {
            Color txtCol = ThemeColors.LightTextPositive;
            Color bgCol = ThemeColors.LightMint;
            if (gearLabel == "STALLED!")
            {
                bgCol = ThemeColors.LightCoral;
                txtCol = ThemeColors.LightTextDanger;
            }
            else if (gearLabel == "BRAKE")
            {
                bgCol = ThemeColors.LightButter;
                txtCol = ThemeColors.LightTextWarning;
            }
            else if (gearLabel == "EVACUATED")
            {
                bgCol = ThemeColors.LightLavender;
                txtCol = ThemeColors.LightTextViolet;
            }
            if (speedGearText != null)
            {
                speedGearText.text = gearLabel;
                speedGearText.color = txtCol;
            }
            if (speedGearBg != null)
            {
                speedGearBg.color = bgCol;
            }
        }

        public void ShowSpeedoWarningBadge(string text, float duration = 2.6f)
        {
            if (warningBadgeAboveSpeedo != null) warningBadgeAboveSpeedo.SetActive(false);
            ShowFeedbackToast(text, false);
        }

        public void HideSpeedoWarningBadge()
        {
            if (warningRoutine != null) StopCoroutine(warningRoutine);
            if (warningBadgeAboveSpeedo != null) warningBadgeAboveSpeedo.SetActive(false);
        }

        public void ShowFeedbackToast(string message, bool isPositive)
        {
            if (feedbackBanner == null || feedbackText == null) return;
            feedbackText.text = message;
            feedbackText.color = isPositive ? ThemeColors.LightTextPositive : ThemeColors.LightTextDanger;
            if (feedbackBg != null)
            {
                feedbackBg.color = isPositive ? ThemeColors.LightMint : ThemeColors.LightCoral;
                feedbackBg.raycastTarget = false;
                StickerAssetFactory.ApplyPillOutline(feedbackBanner, isPositive ? ThemeColors.Emerald : ThemeColors.Crimson);
            }
            feedbackBanner.SetActive(true);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(HideAfterRealtime(feedbackBanner, 3.2f));
        }

        public void ShowSightlineCallout(string message, Color bgColor)
        {
            if (sightlineCalloutPanel != null) sightlineCalloutPanel.SetActive(false);
            bool isPos = bgColor.g >= bgColor.r;
            ShowFeedbackToast(message, isPos);
        }

        public void SetEmergencyStallHUD(bool active, float secondsRemaining, float ignitionProgress01)
        {
            if (emergencyOverlay == null) return;
            emergencyOverlay.SetActive(active);
            if (!active) return;

            if (emergencyCountdownText != null)
            {
                emergencyCountdownText.text = $"TRAIN IMPACT IN: {Mathf.Max(0f, secondsRemaining):0.0}s\nTAP [R] REPEATEDLY TO RESTART ENGINE!   |   OR PRESS [F] TO EXIT CAR & RUN BEHIND BARRIER!";
            }
            if (ignitionBarFill != null)
            {
                ignitionBarFill.fillAmount = Mathf.Clamp01(ignitionProgress01);
            }
        }

        public void HideAllDynamicBanners()
        {
            StopAllCoroutines();
            toastRoutine = null;
            warningRoutine = null;
            sightlineRoutine = null;

            if (feedbackBanner != null) feedbackBanner.SetActive(false);
            if (warningBadgeAboveSpeedo != null) warningBadgeAboveSpeedo.SetActive(false);
            if (sightlineCalloutPanel != null) sightlineCalloutPanel.SetActive(false);
            if (emergencyOverlay != null) emergencyOverlay.SetActive(false);
            if (failModalInstance != null) failModalInstance.SetActive(false);
            if (winModalInstance != null) winModalInstance.SetActive(false);
            if (pauseModalInstance != null) pauseModalInstance.SetActive(false);
        }

        public void TogglePause()
        {
            if (failModalInstance != null && failModalInstance.activeSelf) return;
            if (winModalInstance != null && winModalInstance.activeSelf) return;
            if (howToPlayModal != null && howToPlayModal.activeSelf) return;

            bool currentlyPaused = GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused;
            if (currentlyPaused) ResumeGame();
            else PauseGame();
        }

        public void PauseGame()
        {
            Time.timeScale = 0f;
            GameManager.Instance?.SetState(GameState.Paused);
            pauseModalInstance = StickerHUDHelper.CreatePauseModal(transform, ResumeGame, OnRetryClicked, OnMenuClicked);
            pauseModalInstance.SetActive(true);
            pauseModalInstance.transform.SetAsLastSibling();
            ClearEventSelectionAndButtonNavigation();
        }

        public void ResumeGame()
        {
            if (pauseModalInstance != null) pauseModalInstance.SetActive(false);
            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.Playing);
            ClearEventSelectionAndButtonNavigation();
        }

        public void ShowTryAgainModal(string ruleExplanation)
        {
            Time.timeScale = 0f;
            GameManager.Instance?.SetState(GameState.GameOver);
            SetEmergencyStallHUD(false, 0f, 0f);

            failModalInstance = StickerHUDHelper.CreateFailModal(transform, ruleExplanation, OnRetryClicked, OnMenuClicked);
            failModalInstance.SetActive(true);
            failModalInstance.transform.SetAsLastSibling();
            ClearEventSelectionAndButtonNavigation();
        }

        public void ShowLevelCompleteModal()
        {
            int score = Level10SafetyManager.Instance != null ? Level10SafetyManager.Instance.Score : 100;
            int stars = Level10SafetyManager.Instance != null ? Level10SafetyManager.Instance.CalculateStarRating() : 3;
            int completed = Level10SafetyManager.Instance != null ? Level10SafetyManager.Instance.CompletedMissionsCount : 6;

            Time.timeScale = 0f;
            GameManager.Instance?.SetState(GameState.LevelComplete);
            SetEmergencyStallHUD(false, 0f, 0f);

            winModalInstance = StickerHUDHelper.CreateWinModal(
                transform,
                score,
                stars,
                completed,
                6,
                OnQuizOrMenuClicked,
                OnRetryClicked,
                OnMenuClicked);

            if (winModalInstance != null)
            {
                Transform cardFace = winModalInstance.transform.Find("Face");
                if (cardFace != null)
                {
                    Transform nextBtn = cardFace.Find("NextLevelButton");
                    if (nextBtn != null)
                    {
                        TMP_Text label = nextBtn.GetComponentInChildren<TMP_Text>(true);
                        if (label != null) label.text = "NEXT LEVEL";
                    }

                    Transform scoreChild = cardFace.Find("ScoreText");
                    TMP_Text scTmp = scoreChild != null ? scoreChild.GetComponent<TMP_Text>() : null;
                    if (scTmp != null)
                    {
                        int pct = Level10SafetyManager.Instance != null ? Mathf.RoundToInt(Level10SafetyManager.Instance.SafetyRating) : 100;
                        scTmp.fontSize = 14.5f;
                        scTmp.text = $"{completed} of 6 missions completed  •  SCORE: {score}  •  SAFETY: {pct}%";
                    }
                }

                winModalInstance.SetActive(true);
                winModalInstance.transform.SetAsLastSibling();
            }

            ClearEventSelectionAndButtonNavigation();
        }

        private void OnRetryClicked()
        {
            Time.timeScale = 1f;
            Level10Audio.Instance?.StopAllLoops();
            HideAllDynamicBanners();

            Level10MissionManager mgr = FindAnyObjectByType<Level10MissionManager>();
            if (mgr != null)
            {
                mgr.ResetLevel();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Level10");
            }
        }

        private void OnQuizOrMenuClicked()
        {
            Time.timeScale = 1f;
            Level10Audio.Instance?.StopAllLoops();
            SceneLoader sl = SceneLoader.Instance ?? FindAnyObjectByType<SceneLoader>();
            if (sl != null && Application.CanStreamedLevelBeLoaded(SceneLoader.EleventhLevelSceneName))
            {
                sl.LoadLevelByNumber(11);
            }
            else if (Application.CanStreamedLevelBeLoaded(SceneLoader.EleventhLevelSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(SceneLoader.EleventhLevelSceneName);
            }
            else if (Application.CanStreamedLevelBeLoaded(SceneLoader.QuizSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(SceneLoader.QuizSceneName);
            }
            else
            {
                OnMenuClicked();
            }
        }

        private void OnMenuClicked()
        {
            Time.timeScale = 1f;
            Level10Audio.Instance?.StopAllLoops();
            SceneLoader sl = SceneLoader.Instance ?? FindAnyObjectByType<SceneLoader>();
            if (sl != null) sl.LoadMainMenu();
            else UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        private static IEnumerator HideAfterRealtime(GameObject target, float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (target != null) target.SetActive(false);
        }

        private void ClearEventSelectionAndButtonNavigation()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                Navigation nav = buttons[i].navigation;
                nav.mode = Navigation.Mode.None;
                buttons[i].navigation = nav;
            }
        }
    }
}
