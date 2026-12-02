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

        private void Start()
        {
            BindEvents();
            BindPlayer(FindAnyObjectByType<Level10PlayerCar>());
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
                Button startBtn = howToPlayModal.GetComponentInChildren<Button>(true);
                if (startBtn != null)
                {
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
            howToPlayModal.transform.SetAsLastSibling();
            Time.timeScale = 0f;
            GameManager.Instance?.SetState(GameState.Paused);
            ClearEventSelectionAndButtonNavigation();
        }

        public void DismissHowToPlay()
        {
            if (howToPlayModal != null)
            {
                howToPlayModal.SetActive(false);
            }
            ClearEventSelectionAndButtonNavigation();
            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.Playing);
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
                missionCardRoot.sizeDelta = new Vector2(440f, 174f);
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
                        StickerHUDHelper.SetRect(rt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(14f, 8f), new Vector2(-28f, 26f));
                        rt.pivot = new Vector2(0f, 0f);
                        tipTmp = tipGo.GetComponent<TMP_Text>();
                        tipTmp.fontSize = 11.2f;
                        tipTmp.fontStyle = FontStyles.Bold | FontStyles.Italic;
                        tipTmp.alignment = TextAlignmentOptions.Left;
                        tipTmp.color = ThemeColors.Purple;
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
            if (safetyPercentText != null) safetyPercentText.text = $"SAFETY RATING: {pct}%";
            if (safetyBarFill != null)
            {
                float fill01 = Mathf.Clamp01(safety / 100f);
                RectTransform rt = safetyBarFill.rectTransform;
                rt.anchorMax = new Vector2(fill01, 1f);
                safetyBarFill.color = pct >= 70 ? ThemeColors.GoGreen : (pct >= 40 ? ThemeColors.Amber : ThemeColors.StopRed);
            }
        }

        public void UpdateStatusPill(string title, string subtitle, Color pillColor)
        {
            if (statusPillTitle != null) statusPillTitle.text = title;
            if (statusPillSub != null) statusPillSub.text = subtitle;
            if (statusPillBg != null) statusPillBg.color = pillColor;
        }

        public void UpdateSpeedometer(float speedKmh, float limitKmh)
        {
            if (speedValueText != null)
            {
                int k = Mathf.RoundToInt(speedKmh);
                speedValueText.text = k.ToString();
                speedValueText.color = k > limitKmh + 5 ? ThemeColors.StopRed : ThemeColors.Ink;
            }
        }

        public void UpdateGearStatus(string gearLabel)
        {
            if (speedGearText != null) speedGearText.text = gearLabel;
            if (speedGearBg != null)
            {
                if (gearLabel == "STALLED!") speedGearBg.color = ThemeColors.StopRed;
                else if (gearLabel == "BRAKE") speedGearBg.color = ThemeColors.Amber;
                else if (gearLabel == "EVACUATED") speedGearBg.color = ThemeColors.Purple;
                else speedGearBg.color = ThemeColors.GoGreen;
            }
        }

        public void ShowSpeedoWarningBadge(string text, float duration = 2.6f)
        {
            if (warningBadgeAboveSpeedo == null || warningBadgeText == null) return;
            warningBadgeText.text = text;
            warningBadgeAboveSpeedo.SetActive(true);
            if (warningRoutine != null) StopCoroutine(warningRoutine);
            warningRoutine = StartCoroutine(HideAfterRealtime(warningBadgeAboveSpeedo, duration));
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
            if (feedbackBg != null)
            {
                feedbackBg.color = isPositive ? ThemeColors.GoGreen : ThemeColors.StopRed;
            }
            feedbackBanner.SetActive(true);
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(HideAfterRealtime(feedbackBanner, 3.6f));
        }

        public void ShowSightlineCallout(string message, Color bgColor)
        {
            if (sightlineCalloutPanel == null || sightlineCalloutText == null) return;
            sightlineCalloutText.text = message;
            if (sightlineCalloutBg != null) sightlineCalloutBg.color = bgColor;
            sightlineCalloutPanel.SetActive(true);
            if (sightlineRoutine != null) StopCoroutine(sightlineRoutine);
            sightlineRoutine = StartCoroutine(HideAfterRealtime(sightlineCalloutPanel, 2.2f));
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
                        if (label != null) label.text = "ROAD SAFETY QUIZ";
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
            if (Application.CanStreamedLevelBeLoaded(SceneLoader.QuizSceneName))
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
