using TrafficTown2D.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using TrafficTown2D.Core;
using TrafficTown2D.Level3;

namespace TrafficTown2D.Level4
{
    public class Level4UIController : MonoBehaviour
    {
        [Header("Mission Card (Top-Left)")]
        [SerializeField] private TMP_Text missionBadgeText;
        [SerializeField] private TMP_Text missionTitleText;
        [SerializeField] private TMP_Text missionObjectiveText;

        [Header("Score & Safety (Top-Right)")]
        [SerializeField] private TMP_Text scoreValueText;
        [SerializeField] private TMP_Text safetyValueText;
        [SerializeField] private Image safetyMeterFill;

        [Header("Speedometer (Bottom-Right)")]
        [SerializeField] private TMP_Text currentSpeedText;
        [SerializeField] private TMP_Text speedLimitText;
        [SerializeField] private Image speedometerBadge;

        [Header("Night Status (Bottom-Left)")]
        [SerializeField] private TMP_Text headlightBadgeText;
        [SerializeField] private Image headlightBadgeBackground;
        [SerializeField] private TMP_Text visibilityText;
        [SerializeField] private Image visibilityMeterFill;

        [Header("Feedback Banner")]
        [SerializeField] private GameObject feedbackBanner;
        [SerializeField] private CanvasGroup feedbackGroup;
        [SerializeField] private TMP_Text feedbackIconText;
        [SerializeField] private TMP_Text feedbackMessageText;

        [Header("Completion Screen")]
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private CanvasGroup completionGroup;
        [SerializeField] private TMP_Text completionTitleText;
        [SerializeField] private TMP_Text completionSubtitleText;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text safetyScoreText;
        [SerializeField] private TMP_Text safeActionsText;
        [SerializeField] private TMP_Text violationsText;
        [SerializeField] private TMP_Text starRatingText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button backToMenuButton;

        [Header("Dependencies")]
        [SerializeField] private Level3PlayerCar playerCar;
        [SerializeField] private PlayerHeadlightController playerHeadlights;
        [SerializeField] private NightVisibilityController visibilityController;

        private Coroutine feedbackRoutine;

        private void Awake()
        {
            StickerHUDHelper.HideLegacyHUD(transform);
            if (completionPanel != null) completionPanel.SetActive(false);
            if (feedbackBanner != null) feedbackBanner.SetActive(false);

            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.AddListener(OnNextLevelClicked);
            }
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryClicked);
            }
            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.AddListener(OnBackToMenuClicked);
            }
        }

        private GameObject pauseModalInstance;
        private bool currentLightsOn = false;
        private float currentVis01 = 0.45f;
        private int currentSpeedLimit = 40;
        private int currentMissionIndex = 1;
        private int totalMissionsCount = 5;
        private string currentTitle = "Learn The Night";
        private string currentObjective = "";
        private int currentGoalStatus = 0;

        private void Start()
        {
            StickerHUDHelper.HideLegacyHUD(transform);
            EnsureStickerHUD();
            LevelIntroController.Ensure(transform);
            if (playerCar != null)
            {
                playerCar.SpeedChanged += OnPlayerSpeedChanged;
            }
            if (playerHeadlights != null)
            {
                playerHeadlights.HeadlightModeChanged += UpdateHeadlightBadge;
                UpdateHeadlightBadge(playerHeadlights.CurrentMode);
            }
            else
            {
                UpdateHeadlightBadge(HeadlightMode.Off);
            }
            if (visibilityController != null)
            {
                visibilityController.VisibilityChanged += UpdateVisibilityUI;
                UpdateVisibilityUI(visibilityController.CurrentVisibilityPercent);
            }
        }

        private void EnsureStickerHUD()
        {
            StickerHUDHelper.HideLegacyHUD(transform);
            if (completionPanel != null) completionPanel.SetActive(false);

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "MISSION 1 / 4",
                "Night Driving",
                new string[] { "Turn headlights ON [H]", "Stay centred in your lane", "Keep speed under 40 km/h" },
                new bool[] { false, false, false }
            );

            StickerHUDHelper.EnsureScoreAndMeterCard(transform, 100, currentVis01, isNightVisibility: true);
            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);
            StickerHUDHelper.EnsureNightStatusCard(transform, currentLightsOn, currentVis01);
            StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
            {
                ("Q", "Left"),
                ("H", "Lights"),
                ("E", "Right")
            });
            StickerHUDHelper.EnsureSpeedometerCard(transform, 0, currentSpeedLimit);
        }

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
                    OnRetryClicked,
                    OnBackToMenuClicked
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
        private void OnDestroy()
        {
            if (playerCar != null)
            {
                playerCar.SpeedChanged -= OnPlayerSpeedChanged;
            }
            if (playerHeadlights != null)
            {
                playerHeadlights.HeadlightModeChanged -= UpdateHeadlightBadge;
            }
            if (visibilityController != null)
            {
                visibilityController.VisibilityChanged -= UpdateVisibilityUI;
            }
        }

        public void SetDependencies(Level3PlayerCar car, PlayerHeadlightController headlights, NightVisibilityController vis)
        {
            playerCar = car;
            playerHeadlights = headlights;
            visibilityController = vis;

            if (playerCar != null)
            {
                playerCar.SpeedChanged += OnPlayerSpeedChanged;
            }
            if (playerHeadlights != null)
            {
                playerHeadlights.HeadlightModeChanged += UpdateHeadlightBadge;
                UpdateHeadlightBadge(playerHeadlights.CurrentMode);
            }
            if (visibilityController != null)
            {
                visibilityController.VisibilityChanged += UpdateVisibilityUI;
                UpdateVisibilityUI(visibilityController.CurrentVisibilityPercent);
            }
        }

        public void SetMissionInfo(int missionIndex, int totalMissions, string title, string subtitle, string objective, float speedLimit, int goalStatus = 0)
        {
            currentSpeedLimit = Mathf.RoundToInt(speedLimit);
            currentMissionIndex = missionIndex;
            totalMissionsCount = totalMissions;
            currentTitle = title;
            currentObjective = objective;
            currentGoalStatus = goalStatus;

            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {missionIndex} / {totalMissions}",
                title,
                new string[] { objective },
                new int[] { goalStatus }
            );

            if (missionBadgeText != null) missionBadgeText.text = $"MISSION {missionIndex} / {totalMissions}";
            if (missionTitleText != null) missionTitleText.text = title;
            if (missionObjectiveText != null) missionObjectiveText.text = objective;
            if (speedLimitText != null) speedLimitText.text = $"LIMIT: {currentSpeedLimit} KM/H";
        }

        public void SetMissionGoalStatus(int status)
        {
            currentGoalStatus = status;
            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {currentMissionIndex} / {totalMissionsCount}",
                currentTitle,
                new string[] { currentObjective },
                new int[] { currentGoalStatus }
            );
        }

        public void UpdateScores(int score, int safety)
        {
            StickerHUDHelper.EnsureScoreAndMeterCard(transform, score, currentVis01, isNightVisibility: true);

            if (scoreValueText != null) scoreValueText.text = $"{score}";
            if (safetyValueText != null) safetyValueText.text = $"{Mathf.Clamp(safety, 0, 100)}%";
            if (safetyMeterFill != null)
            {
                safetyMeterFill.fillAmount = Mathf.Clamp01(safety / 100f);
                safetyMeterFill.color = safety >= 70 ? ThemeColors.GoGreen : safety >= 40 ? ThemeColors.Amber : ThemeColors.StopRed;
            }
        }

        private void OnPlayerSpeedChanged(float speedKmh, float limitKmh)
        {
            int spd = Mathf.RoundToInt(speedKmh);
            int lim = Mathf.RoundToInt(limitKmh);
            currentSpeedLimit = lim;
            StickerHUDHelper.EnsureSpeedometerCard(transform, spd, lim);

            if (currentSpeedText != null) currentSpeedText.text = $"{spd}";
            if (speedometerBadge != null)
            {
                bool isSpeeding = speedKmh > limitKmh + 2f;
                speedometerBadge.color = isSpeeding ? ThemeColors.StopRed : ThemeColors.Purple;
            }
        }

        public void UpdateHeadlightBadge(HeadlightMode mode)
        {
            currentLightsOn = mode != HeadlightMode.Off;
            StickerHUDHelper.EnsureNightStatusCard(transform, currentLightsOn, currentVis01);

            if (headlightBadgeText == null) return;
            switch (mode)
            {
                case HeadlightMode.Off:
                    headlightBadgeText.text = "LIGHTS OFF [H]";
                    if (headlightBadgeBackground != null) headlightBadgeBackground.color = ThemeColors.StopRed;
                    break;
                case HeadlightMode.LowBeam:
                    headlightBadgeText.text = "LOW BEAM [H]";
                    if (headlightBadgeBackground != null) headlightBadgeBackground.color = ThemeColors.GoGreen;
                    break;
                case HeadlightMode.HighBeam:
                    headlightBadgeText.text = "HIGH BEAM [H]";
                    if (headlightBadgeBackground != null) headlightBadgeBackground.color = ThemeColors.Purple;
                    break;
            }
        }

        public void UpdateVisibilityUI(float visPercent)
        {
            currentVis01 = Mathf.Clamp01(visPercent / 100f);
            StickerHUDHelper.EnsureNightStatusCard(transform, currentLightsOn, currentVis01);
            int score = 100;
            if (scoreValueText != null && int.TryParse(scoreValueText.text, out int parsed)) score = parsed;
            StickerHUDHelper.EnsureScoreAndMeterCard(transform, score, currentVis01, isNightVisibility: true);

            if (visibilityText != null) visibilityText.text = $"VISIBILITY: {Mathf.RoundToInt(visPercent)}%";
            if (visibilityMeterFill != null)
            {
                visibilityMeterFill.fillAmount = currentVis01;
                visibilityMeterFill.color = ThemeColors.Amber;
            }
        }

        public void ShowFeedback(string message, bool isPositive)
        {
            if (!gameObject.activeInHierarchy) gameObject.SetActive(true);
            if (!gameObject.activeInHierarchy) return;
            if (feedbackRoutine != null)
            {
                StopCoroutine(feedbackRoutine);
            }
            feedbackRoutine = StartCoroutine(ShowFeedbackRoutine(message, isPositive));
        }

        private IEnumerator ShowFeedbackRoutine(string message, bool isPositive)
        {
            if (feedbackBanner == null) yield break;

            feedbackBanner.SetActive(true);
            if (feedbackIconText != null)
            {
                feedbackIconText.text = isPositive ? "✓" : "⚠️";
                feedbackIconText.color = isPositive ? new Color(0.2f, 0.9f, 0.4f) : new Color(1f, 0.75f, 0.1f);
            }
            if (feedbackMessageText != null)
            {
                feedbackMessageText.text = message;
            }

            if (feedbackGroup != null)
            {
                feedbackGroup.alpha = 0f;
                float elapsed = 0f;
                while (elapsed < 0.25f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    feedbackGroup.alpha = Mathf.Clamp01(elapsed / 0.25f);
                    yield return null;
                }
                feedbackGroup.alpha = 1f;
            }

            yield return new WaitForSecondsRealtime(2.2f);

            if (feedbackGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < 0.35f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    feedbackGroup.alpha = Mathf.Clamp01(1f - (elapsed / 0.35f));
                    yield return null;
                }
                feedbackGroup.alpha = 0f;
            }

            feedbackBanner.SetActive(false);
            feedbackRoutine = null;
        }

        public void ShowCompletionPanel(int totalScore, int safetyScore, int safeActions, int violations, int completedMissions = 5, int totalMissions = 5)
        {
            Time.timeScale = 0f;
            if (completionPanel != null) completionPanel.SetActive(false);

            int starCount = safetyScore >= 85 ? 3 : safetyScore >= 60 ? 2 : 1;
            GameObject winModal = StickerHUDHelper.CreateWinModal(
                transform.parent ?? transform,
                totalScore,
                starCount,
                completedMissions,
                totalMissions,
                OnNextLevelClicked,
                OnRetryClicked,
                OnBackToMenuClicked
            );
            winModal.SetActive(true);
            winModal.transform.SetAsLastSibling();
        }

        private IEnumerator FadeInCompletionPanel()
        {
            if (completionGroup != null)
            {
                completionGroup.alpha = 0f;
                float elapsed = 0f;
                while (elapsed < 0.4f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    completionGroup.alpha = Mathf.Clamp01(elapsed / 0.4f);
                    yield return null;
                }
                completionGroup.alpha = 1f;
            }
        }

        private void OnNextLevelClicked()
        {
            Time.timeScale = 1f;
            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadNextLevel();
            }
            else
            {
                SceneManager.LoadScene(SceneLoader.FifthLevelSceneName);
            }
        }

        private void OnRetryClicked()
        {
            Time.timeScale = 1f;
            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.ReloadCurrentLevel();
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void OnBackToMenuClicked()
        {
            Time.timeScale = 1f;
            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadMainMenu();
            }
            else
            {
                SceneManager.LoadScene(SceneLoader.MainMenuSceneName);
            }
        }
    }
}
