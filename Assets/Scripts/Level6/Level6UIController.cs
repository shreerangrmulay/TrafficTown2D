using TrafficTown2D.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using TrafficTown2D.Core;

namespace TrafficTown2D.Level6
{
    public class Level6UIController : MonoBehaviour
    {
        public static Level6UIController Instance { get; private set; }

        [Header("Mission Card (Top-Left)")]
        [SerializeField] private TMP_Text missionBadgeText;
        [SerializeField] private TMP_Text missionTitleText;
        [SerializeField] private TMP_Text missionObjectiveText;
        [SerializeField] private TMP_Text missionTimerText;
        [SerializeField] private TMP_Text gpsNavigationText;

        [Header("Environmental Status (Top-Center)")]
        [SerializeField] private TMP_Text weatherStatusText;
        [SerializeField] private Image gripBarFill;
        [SerializeField] private TMP_Text gripValueText;
        [SerializeField] private TMP_Text windStatusText;
        [SerializeField] private TMP_Text hazardNoticeText;

        [Header("Safety & Score (Top-Right)")]
        [SerializeField] private TMP_Text scoreValueText;
        [SerializeField] private TMP_Text safetyValueText;
        [SerializeField] private Image safetyMeterFill;
        [SerializeField] private TMP_Text routeSafetyValueText;
        [SerializeField] private Image routeSafetyMeterFill;

        [Header("Speedometer (Bottom-Left)")]
        [SerializeField] private TMP_Text currentSpeedText;
        [SerializeField] private TMP_Text speedLimitBadgeText;
        [SerializeField] private TMP_Text skidWarningText;
        [SerializeField] private TMP_Text offRoadWarningText;
        [SerializeField] private TMP_Text wrongLaneWarningText;
        [SerializeField] private GameObject hazardLightsBadge;
        [SerializeField] private TMP_Text hazardLightsBadgeText;

        [Header("Feedback Banner (Bottom-Center)")]
        [SerializeField] private GameObject feedbackBanner;
        [SerializeField] private CanvasGroup feedbackGroup;
        [SerializeField] private TMP_Text feedbackMessageText;

        [Header("Mission Failed Modal")]
        [SerializeField] private GameObject failModal;
        [SerializeField] private TMP_Text failReasonText;
        [SerializeField] private Button failRetryButton;
        [SerializeField] private Button failMenuButton;

        [Header("Level 6 Completion Certificate Modal")]
        [SerializeField] private GameObject completionModal;
        [SerializeField] private TMP_Text certificateTitleText;
        [SerializeField] private TMP_Text certificateSubtitleText;
        [SerializeField] private TMP_Text starRatingText;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text finalSafetyText;
        [SerializeField] private TMP_Text finalRouteSafetyText;
        [SerializeField] private TMP_Text finalCollisionsText;
        [SerializeField] private TMP_Text finalHazardsAvoidedText;
        [SerializeField] private TMP_Text finalUTurnsText;
        [SerializeField] private Button certificateReplayButton;
        [SerializeField] private Button certificateMenuButton;

        [Header("References")]
        [SerializeField] private Level6PlayerCar playerCar;

        private Coroutine feedbackRoutine;
        private GameObject pauseModalInstance;
        private GameObject dynamicFailModal;
        private bool failTriggeredLevelRestart = false;
        private int[] missionStatus = new int[5];
        private Level6MissionConfig currentMissionConfig;
        private int currentGoalStatus = 0;

        public void TogglePause()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
            {
                ResumeGame();
            }
            else
            {
                PauseGame();
            }
        }

        public void PauseGame()
        {
            Time.timeScale = 0f;
            GameManager.Instance?.SetState(GameState.Paused);

            if (pauseModalInstance == null)
            {
                pauseModalInstance = StickerHUDHelper.CreatePauseModal(
                    transform.parent ?? transform,
                    ResumeGame,
                    OnFailRetryClicked,
                    OnReturnToMenuClicked
                );
            }
            pauseModalInstance.SetActive(true);
            pauseModalInstance.transform.SetAsLastSibling();
        }

        public void ResumeGame()
        {
            Time.timeScale = 1f;
            GameManager.Instance?.SetState(GameState.Playing);
            if (pauseModalInstance != null) pauseModalInstance.SetActive(false);
        }

        private Image speedBarFill;
        private bool wasWrongLane;
        private bool wasOffRoad;
        private bool wasSkidding;
        private bool wasLowVisPrompted;
        private float lastStateAlertTime = -10f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (failModal != null) failModal.SetActive(false);
            if (completionModal != null) completionModal.SetActive(false);
            if (feedbackBanner != null) feedbackBanner.SetActive(false);
            if (skidWarningText != null) skidWarningText.gameObject.SetActive(false);
            if (offRoadWarningText != null) offRoadWarningText.gameObject.SetActive(false);
            if (wrongLaneWarningText != null) wrongLaneWarningText.gameObject.SetActive(false);
            if (hazardLightsBadge != null) hazardLightsBadge.SetActive(false);

            if (failRetryButton != null)
            {
                failRetryButton.onClick.AddListener(OnFailRetryClicked);
            }
            if (failMenuButton != null)
            {
                failMenuButton.onClick.AddListener(OnReturnToMenuClicked);
            }
            if (certificateReplayButton != null)
            {
                certificateReplayButton.onClick.AddListener(OnCertificateReplayClicked);
            }
            if (certificateMenuButton != null)
            {
                certificateMenuButton.onClick.AddListener(OnReturnToMenuClicked);
            }
        }

        private void Start()
        {
            LevelIntroController.Ensure(transform);
            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);
            if (skidWarningText != null) skidWarningText.gameObject.SetActive(false);
            if (offRoadWarningText != null) offRoadWarningText.gameObject.SetActive(false);
            if (wrongLaneWarningText != null) wrongLaneWarningText.gameObject.SetActive(false);
            if (hazardLightsBadge != null) hazardLightsBadge.SetActive(false);

            // Runtime HUD normalization so saved scenes also match compact layout & single banner
            Transform dupSticker = transform.Find("StickerMissionCard");
            if (dupSticker != null) dupSticker.gameObject.SetActive(false);
            Transform oldHint = transform.Find("DrivingControlHintBar");
            if (oldHint != null) oldHint.gameObject.SetActive(false);
            StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("H", "Hazards")
            });
            speedBarFill = transform.Find("Speedo/SpeedBar/Fill")?.GetComponent<Image>();
            if (hazardLightsBadge != null)
            {
                RectTransform hrt = hazardLightsBadge.GetComponent<RectTransform>();
                if (hrt != null)
                {
                    hrt.anchorMin = new Vector2(0.5f, 0f);
                    hrt.anchorMax = new Vector2(0.5f, 0f);
                    hrt.pivot = new Vector2(0.5f, 0f);
                    hrt.anchoredPosition = new Vector2(0f, 54f);
                    hrt.sizeDelta = new Vector2(168f, 28f);
                }
            }
            Transform telTr = transform.Find("Telemetry");
            if (telTr is RectTransform telRt)
            {
                telRt.anchorMin = new Vector2(0.5f, 1f);
                telRt.anchorMax = new Vector2(0.5f, 1f);
                telRt.pivot = new Vector2(0.5f, 1f);
                telRt.anchoredPosition = new Vector2(0f, -16f);
                telRt.sizeDelta = new Vector2(300f, 48f);
                Image telImg = telTr.GetComponent<Image>();
                if (telImg != null)
                {
                    telImg.sprite = StickerAssetFactory.GetCard();
                    telImg.type = Image.Type.Sliced;
                    telImg.color = ThemeColors.LightCardCream;
                }
                StickerAssetFactory.ApplyCardOutline(telTr.gameObject, ThemeColors.SkyBlue);
            }
            if (hazardNoticeText != null) hazardNoticeText.gameObject.SetActive(false);

            Transform mmTr = transform.Find("MiniMapPanel");
            if (mmTr is RectTransform mmRt)
            {
                mmRt.anchorMin = new Vector2(1f, 0f);
                mmRt.anchorMax = new Vector2(1f, 0f);
                mmRt.pivot = new Vector2(1f, 0f);
                mmRt.anchoredPosition = new Vector2(-16f, 16f);
                mmRt.sizeDelta = new Vector2(150f, 110f);
                Image mmImg = mmTr.GetComponent<Image>();
                if (mmImg != null)
                {
                    mmImg.sprite = StickerAssetFactory.GetCard();
                    mmImg.type = Image.Type.Sliced;
                    mmImg.color = ThemeColors.LightMinimapBg;
                }
                StickerAssetFactory.ApplyCardOutline(mmTr.gameObject, ThemeColors.SkyBlue);
                LayoutRebuilder.ForceRebuildLayoutImmediate(mmRt);
                mmTr.GetComponent<Level6MiniMapController>()?.BuildRoadsGraphic();
            }

            Transform missionCardTr = transform.Find("MissionCard");
            if (missionCardTr != null) StickerHUDHelper.RestyleCardNavy(missionCardTr.gameObject, ThemeColors.SkyBlue);
            Transform scoreCardTr = transform.Find("ScoreFocusCard");
            if (scoreCardTr != null) StickerHUDHelper.RestyleCardNavy(scoreCardTr.gameObject, ThemeColors.LightLavenderBorder);
            Transform speedoTr = transform.Find("Speedo");
            if (speedoTr != null) StickerHUDHelper.RestyleCardNavy(speedoTr.gameObject, ThemeColors.SkyBlue);
            StickerHUDHelper.ScrubYellowBoxes(transform);

            if (feedbackBanner != null)
            {
                RectTransform fbrt = feedbackBanner.GetComponent<RectTransform>();
                if (fbrt != null)
                {
                    fbrt.anchorMin = new Vector2(0.5f, 1f);
                    fbrt.anchorMax = new Vector2(0.5f, 1f);
                    fbrt.pivot = new Vector2(0.5f, 1f);
                    fbrt.anchoredPosition = new Vector2(0f, -72f);
                    fbrt.sizeDelta = new Vector2(440f, 42f);
                }
            }

            if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<Level6PlayerCar>();
            }

            if (playerCar != null)
            {
                playerCar.SpeedChanged += OnSpeedChanged;
                playerCar.GripChanged += OnGripChanged;
                playerCar.SkidStateChanged += OnSkidStateChanged;
                playerCar.OffRoadChanged += OnOffRoadChanged;
                playerCar.WrongLaneChanged += OnWrongLaneChanged;
                playerCar.HazardLightsChanged += OnHazardLightsChanged;
            }

            if (Level6SafetyManager.Instance != null)
            {
                Level6SafetyManager.Instance.ScoreChanged += OnScoreChanged;
                Level6SafetyManager.Instance.SafetyScoreChanged += OnSafetyScoreChanged;
                Level6SafetyManager.Instance.RouteSafetyChanged += OnRouteSafetyChanged;
                Level6SafetyManager.Instance.FeedbackTriggered += ShowFeedback;

                // Initial values
                OnScoreChanged(Level6SafetyManager.Instance.TotalScore);
                OnSafetyScoreChanged(Level6SafetyManager.Instance.SafetyScore);
                OnRouteSafetyChanged(Level6SafetyManager.Instance.RouteSafetyScore);
            }

            if (Level6MissionManager.Instance != null)
            {
                Level6MissionManager.Instance.MissionStarted += OnMissionStarted;
                Level6MissionManager.Instance.MissionCompleted += OnMissionCompleted;
                Level6MissionManager.Instance.MissionFailed += OnMissionFailed;
                Level6MissionManager.Instance.LevelCompleted += OnLevelCompleted;
            }

            if (WeatherController.Instance != null)
            {
                WeatherController.Instance.WeatherChanged += OnWeatherChanged;
            }
        }

        private void OnDestroy()
        {
            if (playerCar != null)
            {
                playerCar.SpeedChanged -= OnSpeedChanged;
                playerCar.GripChanged -= OnGripChanged;
                playerCar.SkidStateChanged -= OnSkidStateChanged;
                playerCar.OffRoadChanged -= OnOffRoadChanged;
                playerCar.WrongLaneChanged -= OnWrongLaneChanged;
                playerCar.HazardLightsChanged -= OnHazardLightsChanged;
            }

            if (Level6SafetyManager.Instance != null)
            {
                Level6SafetyManager.Instance.ScoreChanged -= OnScoreChanged;
                Level6SafetyManager.Instance.SafetyScoreChanged -= OnSafetyScoreChanged;
                Level6SafetyManager.Instance.RouteSafetyChanged -= OnRouteSafetyChanged;
                Level6SafetyManager.Instance.FeedbackTriggered -= ShowFeedback;
            }

            if (Level6MissionManager.Instance != null)
            {
                Level6MissionManager.Instance.MissionStarted -= OnMissionStarted;
                Level6MissionManager.Instance.MissionCompleted -= OnMissionCompleted;
                Level6MissionManager.Instance.MissionFailed -= OnMissionFailed;
                Level6MissionManager.Instance.LevelCompleted -= OnLevelCompleted;
            }

            if (WeatherController.Instance != null)
            {
                WeatherController.Instance.WeatherChanged -= OnWeatherChanged;
            }
        }

        private void Update()
        {
            // Update Mission Timer
            if (Level6MissionManager.Instance != null && missionTimerText != null)
            {
                float t = Level6MissionManager.Instance.TimeRemaining;
                int mins = Mathf.FloorToInt(t / 60f);
                int secs = Mathf.FloorToInt(t % 60f);
                missionTimerText.text = $"TIME: {mins:00}:{secs:00}";
                missionTimerText.color = (t < 15f) ? ThemeColors.Crimson : ThemeColors.LightTextInk;
            }

            // Update GPS Navigation Guidance
            if (Level6GPSCompass.Instance != null && gpsNavigationText != null)
            {
                gpsNavigationText.text = Level6GPSCompass.Instance.GetFormattedGuidance();
                float dist = Level6GPSCompass.Instance.DistanceToTarget;
                gpsNavigationText.color = dist < 20f ? ThemeColors.LightTextPositive : ThemeColors.LightTextViolet;
            }

            // Update Wind vector telemetry
            if (WeatherController.Instance != null && windStatusText != null)
            {
                Vector2 wind = WeatherController.Instance.CurrentWind;
                if (wind.magnitude > 0.05f)
                {
                    string dir = wind.x > 0 ? "East" : "West";
                    windStatusText.text = $"Wind: {wind.magnitude * 10f:0} km/h {dir}";
                }
                else
                {
                    windStatusText.text = "Wind: Calm";
                }
            }

            // Route low-visibility Hazard Lights prompt cleanly into unified FeedbackBanner (never raw red text)
            if (hazardNoticeText != null) hazardNoticeText.gameObject.SetActive(false);
            bool needsHazards = Level6MissionManager.Instance != null && Level6MissionManager.Instance.NeedsHazardLights;
            bool hazardsOn = playerCar != null && playerCar.HazardLightsActive;
            if (needsHazards && !hazardsOn)
            {
                if (!wasLowVisPrompted)
                {
                    wasLowVisPrompted = true;
                    ShowFeedback("LOW VISIBILITY: Press [H] for Hazard Lights!");
                }
            }
            else
            {
                wasLowVisPrompted = false;
            }

            if (hazardLightsBadge != null && playerCar != null && playerCar.HazardLightsActive)
            {
                bool blink = Mathf.Sin(Time.time * 9f) > 0f;
                Image img = hazardLightsBadge.GetComponent<Image>();
                if (img != null)
                {
                    img.color = blink ? ThemeColors.Amber : new Color32(0xD9, 0x77, 0x06, 0xEB);
                }
            }
        }

        private void OnHazardLightsChanged(bool active)
        {
            if (hazardLightsBadge != null)
            {
                hazardLightsBadge.SetActive(active);
                if (hazardLightsBadgeText != null)
                {
                    hazardLightsBadgeText.text = "HAZARDS ON";
                }
            }
        }

        private void OnWrongLaneChanged(bool wrongLane)
        {
            if (wrongLaneWarningText != null) wrongLaneWarningText.gameObject.SetActive(false);
            if (wrongLane && !wasWrongLane && Time.unscaledTime - lastStateAlertTime > 1.8f)
            {
                lastStateAlertTime = Time.unscaledTime;
                ShowFeedback("WRONG LANE! Return to the left lane!");
            }
            wasWrongLane = wrongLane;
        }

        private void OnOffRoadChanged(bool isOffRoad)
        {
            if (offRoadWarningText != null) offRoadWarningText.gameObject.SetActive(false);
            if (isOffRoad && !wasOffRoad && Time.unscaledTime - lastStateAlertTime > 1.8f)
            {
                lastStateAlertTime = Time.unscaledTime;
                ShowFeedback("OFF-ROAD! Return to paved roadway!");
            }
            wasOffRoad = isOffRoad;
        }

        private void OnSpeedChanged(float speedKmh, float forwardSpeed)
        {
            int spd = Mathf.RoundToInt(speedKmh);
            float limit = currentMissionConfig != null ? currentMissionConfig.speedLimitKmh : 40f;
            if (currentSpeedText != null)
            {
                currentSpeedText.text = $"{spd}";
                currentSpeedText.color = spd > limit ? ThemeColors.Crimson : ThemeColors.LightTextInk;
            }
            if (speedBarFill != null)
            {
                float maxRef = Mathf.Max(20f, limit * 1.35f);
                speedBarFill.fillAmount = Mathf.Clamp01(speedKmh / maxRef);
                speedBarFill.color = speedKmh > limit ? ThemeColors.Crimson : (speedKmh >= limit * 0.85f ? ThemeColors.Amber : ThemeColors.Emerald);
            }
        }

        private void OnGripChanged(float grip)
        {
            if (gripBarFill != null)
            {
                gripBarFill.fillAmount = Mathf.Clamp01(grip);
                gripBarFill.color = grip >= 0.6f ? ThemeColors.Emerald : (grip >= 0.35f ? ThemeColors.Amber : ThemeColors.Crimson);
            }
            if (gripValueText != null)
            {
                gripValueText.text = $"Grip: {Mathf.RoundToInt(grip * 100f)}%";
            }
        }

        private void OnSkidStateChanged(bool isSkidding)
        {
            if (skidWarningText != null) skidWarningText.gameObject.SetActive(false);
            if (isSkidding && !wasSkidding && Time.unscaledTime - lastStateAlertTime > 1.8f)
            {
                lastStateAlertTime = Time.unscaledTime;
                ShowFeedback("SKIDDING! Ease off throttle and steer smoothly!");
            }
            wasSkidding = isSkidding;
        }

        private void OnScoreChanged(int score)
        {
            if (scoreValueText != null)
            {
                scoreValueText.text = $"Score: {score}";
            }
        }

        private void OnSafetyScoreChanged(float safety)
        {
            if (safetyValueText != null)
            {
                safetyValueText.text = $"Safety: {Mathf.RoundToInt(safety)}%";
            }
            if (safetyMeterFill != null)
            {
                safetyMeterFill.fillAmount = safety / 100f;
                safetyMeterFill.color = safety >= 70f ? ThemeColors.Emerald : (safety >= 40f ? ThemeColors.Amber : ThemeColors.Crimson);
            }
        }

        private void OnRouteSafetyChanged(float routeSafety)
        {
            if (routeSafetyValueText != null)
            {
                routeSafetyValueText.text = $"Route Rating: {Mathf.RoundToInt(routeSafety)}%";
            }
            if (routeSafetyMeterFill != null)
            {
                routeSafetyMeterFill.fillAmount = routeSafety / 100f;
                routeSafetyMeterFill.color = routeSafety >= 70f ? ThemeColors.LightLavenderBorder : (routeSafety >= 40f ? ThemeColors.Amber : ThemeColors.Crimson);
            }
        }

        private void OnWeatherChanged(WeatherType weather)
        {
            if (weatherStatusText != null)
            {
                string label = "CLEAR";
                switch (weather)
                {
                    case WeatherType.Rain: label = "RAIN"; break;
                    case WeatherType.HeavyRain: label = "HEAVY RAIN"; break;
                    case WeatherType.Fog: label = "DENSE FOG"; break;
                    case WeatherType.Wind: label = "STRONG WIND"; break;
                    case WeatherType.Storm: label = "SEVERE STORM"; break;
                    default: label = "CLEAR"; break;
                }
                weatherStatusText.text = label;
            }
        }

        private void OnMissionStarted(Level6MissionConfig config)
        {
            currentMissionConfig = config;
            currentGoalStatus = 0;

            if (missionBadgeText != null) missionBadgeText.text = $"MISSION {config.index} / 5";
            if (missionTitleText != null) missionTitleText.text = config.title;
            if (missionObjectiveText != null) missionObjectiveText.text = config.objective;
            if (speedLimitBadgeText != null) speedLimitBadgeText.text = $"{Mathf.RoundToInt(config.speedLimitKmh)}";

            if (failModal != null) failModal.SetActive(false);
            if (dynamicFailModal != null)
            {
                Destroy(dynamicFailModal);
                dynamicFailModal = null;
            }
            failTriggeredLevelRestart = false;
            if (completionModal != null) completionModal.SetActive(false);
            if (wrongLaneWarningText != null) wrongLaneWarningText.gameObject.SetActive(false);
            if (hazardLightsBadge != null) hazardLightsBadge.SetActive(false);
        }

        private void OnMissionCompleted(Level6MissionConfig config, int reward)
        {
            if (config != null && config.index >= 1 && config.index <= 5)
            {
                missionStatus[config.index - 1] = 1;
                currentGoalStatus = 1;
                if (missionObjectiveText != null) missionObjectiveText.text = $"[OK] {config.objective}";
            }
        }

        private void OnMissionFailed(string reason)
        {
            if (currentMissionConfig != null && currentMissionConfig.index >= 1 && currentMissionConfig.index <= 5)
            {
                missionStatus[currentMissionConfig.index - 1] = 2;
                currentGoalStatus = 2;
            }

            bool safetyExhausted = Level6SafetyManager.Instance != null && Level6SafetyManager.Instance.SafetyScore <= 0.5f;
            failTriggeredLevelRestart = safetyExhausted || (!string.IsNullOrEmpty(reason) && reason.IndexOf("Head-on", System.StringComparison.OrdinalIgnoreCase) >= 0);

            if (failModal != null) failModal.SetActive(false);
            if (dynamicFailModal != null)
            {
                Destroy(dynamicFailModal);
                dynamicFailModal = null;
            }

            Time.timeScale = 0f;
            dynamicFailModal = StickerHUDHelper.CreateFailModal(
                transform.parent ?? transform,
                string.IsNullOrEmpty(reason) ? "Hazard condition violated. Slow down and maintain vehicle control." : reason,
                OnFailRetryClicked,
                OnReturnToMenuClicked
            );
            dynamicFailModal.SetActive(true);
            dynamicFailModal.transform.SetAsLastSibling();
        }

        private void OnLevelCompleted()
        {
            if (completionModal != null) completionModal.SetActive(false);
            Time.timeScale = 0f;

            Level6SafetyManager sm = Level6SafetyManager.Instance;
            int completedMissions = 0;
            for (int i = 0; i < 5; i++)
            {
                if (missionStatus[i] == 1) completedMissions++;
            }
            int requiredMissions = 5;
            if (sm != null) sm.EnsureUnifiedCompletionCeiling(completedMissions, requiredMissions);
            int score = (sm != null) ? sm.TotalScore : TrafficTown2D.Gameplay.ScoreManager.UnifiedStartingScore;
            int stars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedMissions, requiredMissions);
            if (stars >= 1)
            {
                TrafficTown2D.Gameplay.LevelProgressManager.SaveLevelStars(6, stars, score);
            }
            bool canAdvance = stars >= 2;

            if (!canAdvance)
            {
                GameObject failModal = StickerHUDHelper.CreateFailModal(
                    transform.parent ?? transform,
                    TrafficTown2D.Gameplay.LevelProgressManager.BuildFailSummaryMessage(stars, completedMissions, requiredMissions),
                    OnCertificateReplayClicked,
                    OnReturnToMenuClicked
                );
                failModal.SetActive(true);
                failModal.transform.SetAsLastSibling();
                return;
            }

            if (canAdvance)
            {
                if (stars > PlayerPrefs.GetInt("Level_6_Stars", 0)) PlayerPrefs.SetInt("Level_6_Stars", stars);
                if (score > PlayerPrefs.GetInt("Level_6_Score", 0)) PlayerPrefs.SetInt("Level_6_Score", score);
                PlayerPrefs.SetInt("Level_6_Completed", 1);
                PlayerPrefs.SetInt("Level6_Completed", 1);
                PlayerPrefs.SetInt("Level7_Unlocked", 1);
                PlayerPrefs.SetInt("LastCompletedLevel", 6);
                PlayerPrefs.Save();
            }

            GameObject winModal = StickerHUDHelper.CreateWinModal(
                transform.parent ?? transform,
                score,
                stars,
                completedMissions,
                5,
                () => {
                    Time.timeScale = 1f;
                    SceneLoader sl = SceneLoader.Instance ?? UnityEngine.Object.FindAnyObjectByType<SceneLoader>();
                    if (sl != null) sl.LoadLevelByNumber(7);
                    else SceneManager.LoadScene(SceneLoader.SeventhLevelSceneName);
                },
                OnCertificateReplayClicked,
                OnReturnToMenuClicked
            );
            winModal.SetActive(true);
            winModal.transform.SetAsLastSibling();
        }

        public void ShowFeedback(string message)
        {
            if (feedbackBanner == null || feedbackMessageText == null || string.IsNullOrEmpty(message)) return;

            string up = message.ToUpperInvariant();
            bool isWarn = up.Contains("WRONG LANE") || up.Contains("OFF-ROAD") || up.Contains("SKIDDING") || up.Contains("SLOW") || up.Contains("PENALTY") || up.Contains("COLLISION") || up.Contains("DANGER") || up.Contains("WAIT") || up.Contains("(-");
            FeedbackBannerQueue q = FeedbackBannerQueue.Attach(feedbackBanner, feedbackGroup);
            q.Enqueue(message, isWarn, (msg, warn) =>
            {
                feedbackMessageText.text = msg;
                Image fbImg = feedbackBanner.GetComponent<Image>();
                if (fbImg != null)
                {
                    string u = msg.ToUpperInvariant();
                    bool isPos = !warn && (u.Contains("SAFE") || u.Contains("CLEAN") || u.Contains("COMPLETE") || u.Contains("[OK]") || u.Contains("✓") || u.Contains("(+"));
                    fbImg.color = warn ? ThemeColors.LightCoral : (isPos ? ThemeColors.LightMint : ThemeColors.LightSkyMist);
                    feedbackMessageText.color = warn ? ThemeColors.LightTextDanger : (isPos ? ThemeColors.LightTextPositive : ThemeColors.LightTextInk);
                    StickerAssetFactory.ApplyPillOutline(feedbackBanner, warn ? ThemeColors.Crimson : (isPos ? ThemeColors.Emerald : ThemeColors.SkyBlue));
                }
            });
        }

        private IEnumerator FeedbackBannerRoutine()
        {
            feedbackBanner.SetActive(true);
            if (feedbackGroup != null) feedbackGroup.alpha = 1f;

            yield return new WaitForSeconds(3.5f);

            if (feedbackGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < 0.5f)
                {
                    elapsed += Time.deltaTime;
                    feedbackGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / 0.5f);
                    yield return null;
                }
            }

            feedbackBanner.SetActive(false);
        }

        private void OnFailRetryClicked()
        {
            if (failModal != null) failModal.SetActive(false);
            if (dynamicFailModal != null)
            {
                Destroy(dynamicFailModal);
                dynamicFailModal = null;
            }

            Time.timeScale = 1f;
            bool fullRestart = failTriggeredLevelRestart;
            failTriggeredLevelRestart = false;

            if (Level6MissionManager.Instance != null)
            {
                if (fullRestart)
                {
                    for (int i = 0; i < missionStatus.Length; i++) missionStatus[i] = 0;
                    Level6MissionManager.Instance.RestartLevel();
                }
                else
                {
                    Level6MissionManager.Instance.RestartCurrentMission();
                }
            }
        }

        private void OnCertificateReplayClicked()
        {
            if (completionModal != null) completionModal.SetActive(false);
            if (Level6MissionManager.Instance != null)
            {
                Level6MissionManager.Instance.RestartLevel();
            }
        }

        private void OnReturnToMenuClicked()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }

        public void BindDynamicReferences(
            TMP_Text mBadge, TMP_Text mTitle, TMP_Text mObj, TMP_Text mTimer,
            TMP_Text wStatus, Image gFill, TMP_Text gVal, TMP_Text wWind, TMP_Text hNotice,
            TMP_Text sVal, TMP_Text sfVal, Image sfFill, TMP_Text rsVal, Image rsFill,
            TMP_Text cSpeed, TMP_Text spBadge, TMP_Text skWarning,
            GameObject fBanner, CanvasGroup fGroup, TMP_Text fMsg,
            GameObject fModal, TMP_Text fReason, Button fRetry, Button fMenu,
            GameObject cModal, TMP_Text cTitle, TMP_Text cSub, TMP_Text cStars,
            TMP_Text cScore, TMP_Text cSafety, TMP_Text cRoute, TMP_Text cCollisions,
            TMP_Text cHazards, TMP_Text cUTurns, Button cReplay, Button cMenu,
            TMP_Text mGps = null, TMP_Text offRoadWarn = null,
            TMP_Text wrongLaneWarn = null, GameObject hazardBadge = null, TMP_Text hazardBadgeText = null)
        {
            missionBadgeText = mBadge;
            missionTitleText = mTitle;
            missionObjectiveText = mObj;
            missionTimerText = mTimer;
            gpsNavigationText = mGps;
            offRoadWarningText = offRoadWarn;
            wrongLaneWarningText = wrongLaneWarn;
            hazardLightsBadge = hazardBadge;
            hazardLightsBadgeText = hazardBadgeText;

            weatherStatusText = wStatus;
            gripBarFill = gFill;
            gripValueText = gVal;
            windStatusText = wWind;
            hazardNoticeText = hNotice;

            scoreValueText = sVal;
            safetyValueText = sfVal;
            safetyMeterFill = sfFill;
            routeSafetyValueText = rsVal;
            routeSafetyMeterFill = rsFill;

            currentSpeedText = cSpeed;
            speedLimitBadgeText = spBadge;
            skidWarningText = skWarning;

            feedbackBanner = fBanner;
            feedbackGroup = fGroup;
            feedbackMessageText = fMsg;

            failModal = fModal;
            failReasonText = fReason;
            failRetryButton = fRetry;
            failMenuButton = fMenu;

            completionModal = cModal;
            certificateTitleText = cTitle;
            certificateSubtitleText = cSub;
            starRatingText = cStars;
            finalScoreText = cScore;
            finalSafetyText = cSafety;
            finalRouteSafetyText = cRoute;
            finalCollisionsText = cCollisions;
            finalHazardsAvoidedText = cHazards;
            finalUTurnsText = cUTurns;
            certificateReplayButton = cReplay;
            certificateMenuButton = cMenu;
        }
    }
}
