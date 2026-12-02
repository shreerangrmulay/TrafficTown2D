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
            if (skidWarningText != null) skidWarningText.gameObject.SetActive(false);
            if (offRoadWarningText != null) offRoadWarningText.gameObject.SetActive(false);
            if (wrongLaneWarningText != null) wrongLaneWarningText.gameObject.SetActive(false);
            if (hazardLightsBadge != null) hazardLightsBadge.SetActive(false);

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
                missionTimerText.color = (t < 15f) ? ThemeColors.StopRed : ThemeColors.Ink;
            }

            // Update GPS Navigation Guidance
            if (Level6GPSCompass.Instance != null && gpsNavigationText != null)
            {
                gpsNavigationText.text = Level6GPSCompass.Instance.GetFormattedGuidance();
                float dist = Level6GPSCompass.Instance.DistanceToTarget;
                gpsNavigationText.color = dist < 20f ? new Color(0.15f, 0.55f, 0.22f, 1f) : ThemeColors.Ink;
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

            // Update Hazard Lights notice / pulse in Fog & Storm
            if (hazardNoticeText != null)
            {
                bool needsHazards = Level6MissionManager.Instance != null && Level6MissionManager.Instance.NeedsHazardLights;
                bool hazardsOn = playerCar != null && playerCar.HazardLightsActive;
                if (needsHazards && !hazardsOn)
                {
                    hazardNoticeText.text = "LOW VISIBILITY: PRESS [H] FOR HAZARD LIGHTS!";
                    hazardNoticeText.color = ThemeColors.StopRed;
                }
                else if (hazardsOn)
                {
                    hazardNoticeText.text = "HAZARD LIGHTS ACTIVE (LOW VISIBILITY)";
                    hazardNoticeText.color = new Color(0.82f, 0.45f, 0.0f, 1f);
                }
                else
                {
                    hazardNoticeText.text = string.Empty;
                }
            }

            if (hazardLightsBadge != null && playerCar != null && playerCar.HazardLightsActive)
            {
                bool blink = Mathf.Sin(Time.time * 9f) > 0f;
                Image img = hazardLightsBadge.GetComponent<Image>();
                if (img != null)
                {
                    img.color = blink ? new Color(1.0f, 0.72f, 0.08f, 1f) : new Color(0.75f, 0.48f, 0.04f, 0.9f);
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
            if (wrongLaneWarningText != null)
            {
                wrongLaneWarningText.gameObject.SetActive(wrongLane);
                if (wrongLane)
                {
                    wrongLaneWarningText.text = "[!] WRONG LANE! STAY IN YOUR LANE!";
                }
            }
        }

        private void OnOffRoadChanged(bool isOffRoad)
        {
            if (offRoadWarningText != null)
            {
                offRoadWarningText.gameObject.SetActive(isOffRoad);
                if (isOffRoad)
                {
                    offRoadWarningText.text = "[!] OFF-ROAD! RETURN TO ROADWAY";
                }
            }
        }

        private void OnSpeedChanged(float speedKmh, float forwardSpeed)
        {
            if (currentSpeedText != null)
            {
                currentSpeedText.text = $"{Mathf.RoundToInt(speedKmh)}";
            }
        }

        private void OnGripChanged(float grip)
        {
            if (gripBarFill != null)
            {
                gripBarFill.fillAmount = Mathf.Clamp01(grip);
                gripBarFill.color = grip >= 0.6f ? ThemeColors.GoGreen : (grip >= 0.35f ? ThemeColors.Amber : ThemeColors.StopRed);
            }
            if (gripValueText != null)
            {
                gripValueText.text = $"Grip: {Mathf.RoundToInt(grip * 100f)}%";
            }
        }

        private void OnSkidStateChanged(bool isSkidding)
        {
            if (skidWarningText != null)
            {
                skidWarningText.text = "SKIDDING! SLOW DOWN";
                skidWarningText.gameObject.SetActive(isSkidding);
            }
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
                safetyMeterFill.color = safety >= 70f ? ThemeColors.GoGreen : (safety >= 40f ? ThemeColors.Amber : ThemeColors.StopRed);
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
                routeSafetyMeterFill.color = routeSafety >= 70f ? ThemeColors.Purple : (routeSafety >= 40f ? ThemeColors.Amber : ThemeColors.StopRed);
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
            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {config.index} / 5",
                config.title,
                new string[] { config.objective },
                new int[] { 0 }
            );

            if (missionBadgeText != null) missionBadgeText.text = $"MISSION {config.index} / 5";
            if (missionTitleText != null) missionTitleText.text = config.title;
            if (missionObjectiveText != null) missionObjectiveText.text = config.objective;
            if (speedLimitBadgeText != null) speedLimitBadgeText.text = $"MAX {Mathf.RoundToInt(config.speedLimitKmh)}";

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
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    $"MISSION {config.index} / 5",
                    config.title,
                    new string[] { config.objective },
                    new int[] { 1 }
                );
            }
        }

        private void OnMissionFailed(string reason)
        {
            if (currentMissionConfig != null && currentMissionConfig.index >= 1 && currentMissionConfig.index <= 5)
            {
                missionStatus[currentMissionConfig.index - 1] = 2;
                currentGoalStatus = 2;
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    $"MISSION {currentMissionConfig.index} / 5",
                    currentMissionConfig.title,
                    new string[] { currentMissionConfig.objective },
                    new int[] { 2 }
                );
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
            int stars = (sm != null) ? sm.CalculateStars() : 3;
            int score = (sm != null) ? sm.TotalScore : 500;

            int completedMissions = 0;
            for (int i = 0; i < 5; i++)
            {
                if (missionStatus[i] == 1) completedMissions++;
            }
            int requiredMissions = 5;
            bool canAdvance = completedMissions >= requiredMissions;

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
            if (feedbackBanner == null || feedbackMessageText == null) return;

            feedbackMessageText.text = message;
            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
            }
            feedbackRoutine = StartCoroutine(FeedbackBannerRoutine());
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
