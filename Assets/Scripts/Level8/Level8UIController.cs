using TrafficTown2D.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrafficTown2D.Core;

namespace TrafficTown2D.Level8
{
    /// <summary>
    /// Manages the visual UI for Level 8 (Mission Card, Safety Meter,
    /// Overtaking Status Pill, Feedback Banner, Controls Card, and Completion Modal).
    /// </summary>
    public class Level8UIController : MonoBehaviour
    {
        [Header("Mission Card (Top-Left)")]
        [SerializeField] private TMP_Text missionBadge;
        [SerializeField] private TMP_Text missionTitle;
        [SerializeField] private TMP_Text missionObjective;
        [SerializeField] private TMP_Text missionChecklistText;

        [Header("Score Card (Top-Right)")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text safetyText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private Image safetyBarFill;

        [Header("Overtake Status Pill (Top-Center)")]
        [SerializeField] private GameObject statusPillRoot;
        [SerializeField] private Image statusPillBg;
        [SerializeField] private TMP_Text statusTitleText;
        [SerializeField] private TMP_Text statusReasonText;

        [Header("Feedback Banner (Bottom-Center)")]
        [SerializeField] private GameObject feedbackBanner;
        [SerializeField] private CanvasGroup feedbackGroup;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Controls Card (Bottom-Left)")]
        [SerializeField] private GameObject controlsCard;

        [Header("Completion Modal (Overlay)")]
        [SerializeField] private GameObject completionModal;
        [SerializeField] private CanvasGroup completionGroup;
        [SerializeField] private TMP_Text completionTitle;
        [SerializeField] private TMP_Text completionSubtitle;
        [SerializeField] private TMP_Text completionStars;
        [SerializeField] private TMP_Text completionScore;
        [SerializeField] private TMP_Text completionStats;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button menuButton;

        // Styling Colors (Light Pastel)
        private static readonly Color StatusGreen = ThemeColors.LightMint;
        private static readonly Color StatusAmber = ThemeColors.LightButter;
        private static readonly Color StatusRed = ThemeColors.LightCoral;

        private Coroutine feedbackRoutine;
        private GameObject pauseModalInstance;
        private int currentMissionNumber = 1;
        private int totalMissionsCount = 5;
        private string currentMissionTitle = "";
        private string currentMissionObjective = "";
        private int currentGoalStatus = 0;

        private void Awake()
        {
            if (completionModal != null) completionModal.SetActive(false);
            if (feedbackGroup != null) feedbackGroup.alpha = 0f;
            EnsureButtonListeners();
        }

        private void Start()
        {
            if (scoreText != null && scoreText.transform.parent != null)
            {
                StickerHUDHelper.RestyleCardNavy(scoreText.transform.parent.gameObject, ThemeColors.LightLavenderBorder);
            }
            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);
            StickerHUDHelper.ScrubYellowBoxes(transform);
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
                Transform parentCanvas = transform.parent != null ? transform.parent : transform;
                pauseModalInstance = StickerHUDHelper.CreatePauseModal(
                    parentCanvas,
                    ResumeGame,
                    OnReplayClicked,
                    OnMenuClicked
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

        private void EnsureButtonListeners()
        {
            if (replayButton != null)
            {
                replayButton.onClick.RemoveListener(OnReplayClicked);
                replayButton.onClick.AddListener(OnReplayClicked);
            }
            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.RemoveListener(OnNextClicked);
                nextLevelButton.onClick.AddListener(OnNextClicked);
            }
            if (menuButton != null)
            {
                menuButton.onClick.RemoveListener(OnMenuClicked);
                menuButton.onClick.AddListener(OnMenuClicked);
            }
        }

        #region UI Updates
        public void UpdateMissionInfo(int number, int total, string title, string objective, int goalStatus = 0)
        {
            currentMissionNumber = number;
            totalMissionsCount = total;
            currentMissionTitle = title;
            currentMissionObjective = objective;
            currentGoalStatus = goalStatus;

            RefreshStickerMissionCard();

            if (missionBadge != null) missionBadge.text = $"MISSION {number} / {total}";
            if (missionTitle != null) missionTitle.text = title;
            if (missionObjective != null) missionObjective.text = objective;
            if (missionChecklistText != null) missionChecklistText.text = string.Empty;
        }

        public void SetMissionGoalStatus(int status)
        {
            currentGoalStatus = status;
            RefreshStickerMissionCard();
        }

        public void UpdateChecklist(string text)
        {
            if (missionChecklistText != null)
            {
                missionChecklistText.text = text;
            }
            RefreshStickerMissionCard();
        }

        private void RefreshStickerMissionCard()
        {
            Transform legM = transform.Find("MissionCard");
            if (legM != null) legM.gameObject.SetActive(false);
            Transform legMS = transform.Find("MissionCard_Shadow");
            if (legMS != null) legMS.gameObject.SetActive(false);
            StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("Q / E", "Signal")
            });
            if (feedbackBanner != null)
            {
                RectTransform fbrt = feedbackBanner.GetComponent<RectTransform>();
                if (fbrt != null)
                {
                    fbrt.anchorMin = new Vector2(0.5f, 1f);
                    fbrt.anchorMax = new Vector2(0.5f, 1f);
                    fbrt.pivot = new Vector2(0.5f, 1f);
                    fbrt.anchoredPosition = new Vector2(0f, -68f);
                    fbrt.sizeDelta = new Vector2(440f, 42f);
                }
            }
            if (currentMissionNumber == 4)
            {
                int clearedPeds = Level8Pedestrian.GetClearedPedestrianCount();
                int totalPeds = Mathf.Max(5, Level8Pedestrian.GetTotalPedestrianCount());
                bool pedsDone = Level8Pedestrian.HaveAllPedestriansCleared() && clearedPeds > 0;
                var ctrl = UnityEngine.Object.FindAnyObjectByType<OvertakeMissionController>();
                bool stopped = ctrl != null && ctrl.M4StoppedAtStopLine;
                bool passed = ctrl != null && ctrl.M4ReturnedSafely;

                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    $"MISSION {currentMissionNumber} / {totalMissionsCount}",
                    currentMissionTitle,
                    new string[]
                    {
                        "Stop behind white stop line",
                        $"Wait for pedestrians ({clearedPeds}/{totalPeds})",
                        "Signal & overtake safely after crossing"
                    },
                    new int[]
                    {
                        stopped ? 1 : currentGoalStatus,
                        pedsDone ? 1 : currentGoalStatus,
                        passed ? 1 : currentGoalStatus
                    }
                );
                return;
            }

            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {currentMissionNumber} / {totalMissionsCount}",
                currentMissionTitle,
                new string[] { currentMissionObjective },
                new int[] { currentGoalStatus }
            );
        }

        public void UpdateScoreAndSafety(int score, int safetyPercent, int overtakes, int safeWaits)
        {
            if (scoreText != null) scoreText.text = $"SCORE: {score}";
            if (safetyText != null) safetyText.text = $"SAFETY: {safetyPercent}%";
            if (statsText != null) statsText.text = $"Overtakes: {overtakes}  |  Safe Waits: {safeWaits}";
            if (safetyBarFill != null) safetyBarFill.fillAmount = Mathf.Clamp01(safetyPercent / 100f);
        }

        public void UpdateOvertakeIndicator(OvertakeSafetyState state, string reason)
        {
            if (statusPillBg == null) return;

            Color textCol = ThemeColors.LightTextPositive;
            Color outlineCol = ThemeColors.Emerald;
            switch (state)
            {
                case OvertakeSafetyState.SafeToOvertake:
                    statusPillBg.color = StatusGreen;
                    outlineCol = ThemeColors.Emerald;
                    textCol = ThemeColors.LightTextPositive;
                    if (statusTitleText != null) statusTitleText.text = "[SAFE TO OVERTAKE]";
                    break;
                case OvertakeSafetyState.Wait:
                    statusPillBg.color = StatusAmber;
                    outlineCol = ThemeColors.Amber;
                    textCol = ThemeColors.LightTextWarning;
                    if (statusTitleText != null) statusTitleText.text = "[WAIT FOR SAFE GAP]";
                    break;
                case OvertakeSafetyState.Prohibited:
                    statusPillBg.color = StatusRed;
                    outlineCol = ThemeColors.Crimson;
                    textCol = ThemeColors.LightTextDanger;
                    if (statusTitleText != null) statusTitleText.text = "[NO OVERTAKING]";
                    break;
            }
            StickerAssetFactory.ApplyPillOutline(statusPillBg.gameObject, outlineCol);

            if (statusTitleText != null) statusTitleText.color = textCol;
            if (statusReasonText != null)
            {
                statusReasonText.color = textCol;
                statusReasonText.text = reason;
            }
        }

        public void ShowFeedback(string message, bool isWarning = false)
        {
            if (feedbackBanner == null || string.IsNullOrEmpty(message)) return;

            FeedbackBannerQueue q = FeedbackBannerQueue.Attach(feedbackBanner, feedbackGroup);
            q.Enqueue(message, isWarning, (msg, warn) =>
            {
                Image fbImg = feedbackBanner.GetComponent<Image>();
                if (fbImg != null)
                {
                    fbImg.color = warn ? ThemeColors.LightCoral : ThemeColors.LightMint;
                    StickerAssetFactory.ApplyPillOutline(feedbackBanner, warn ? ThemeColors.Crimson : ThemeColors.Emerald);
                }
                if (feedbackText != null)
                {
                    feedbackText.text = msg;
                    feedbackText.color = warn ? ThemeColors.LightTextDanger : ThemeColors.LightTextPositive;
                }
            });
        }

        private IEnumerator FeedbackBannerRoutine(string message, bool isWarning)
        {
            if (feedbackBanner != null)
            {
                feedbackBanner.SetActive(true);
                Image fbImg = feedbackBanner.GetComponent<Image>();
                if (fbImg != null)
                {
                    fbImg.color = isWarning ? ThemeColors.LightCoral : ThemeColors.LightMint;
                    fbImg.raycastTarget = false;
                    StickerAssetFactory.ApplyPillOutline(feedbackBanner, isWarning ? ThemeColors.Crimson : ThemeColors.Emerald);
                }
            }
            if (feedbackText != null)
            {
                feedbackText.text = message;
                feedbackText.color = isWarning ? ThemeColors.LightTextDanger : ThemeColors.LightTextPositive;
            }

            // Fade In
            float t = 0f;
            while (t < 0.2f)
            {
                t += Time.deltaTime;
                if (feedbackGroup != null) feedbackGroup.alpha = t / 0.2f;
                yield return null;
            }
            if (feedbackGroup != null) feedbackGroup.alpha = 1f;

            yield return new WaitForSeconds(3.2f);

            // Fade Out
            t = 0f;
            while (t < 0.3f)
            {
                t += Time.deltaTime;
                if (feedbackGroup != null) feedbackGroup.alpha = 1f - (t / 0.3f);
                yield return null;
            }
            if (feedbackGroup != null) feedbackGroup.alpha = 0f;
        }

        public void ShowCompletionModal(int finalScore, int safetyPercent, int overtakes, int safeWaits, int completedMissions = 5, int totalMissions = 5)
        {
            Time.timeScale = 0f;
            if (completionModal != null) completionModal.SetActive(false);

            int stars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedMissions, totalMissions);
            if (stars >= 1)
            {
                TrafficTown2D.Gameplay.LevelProgressManager.SaveLevelStars(8, stars, finalScore);
            }
            bool canAdvance = stars >= 2;
            if (!canAdvance)
            {
                GameObject failModal = StickerHUDHelper.CreateFailModal(
                    transform.parent ?? transform,
                    TrafficTown2D.Gameplay.LevelProgressManager.BuildFailSummaryMessage(stars, completedMissions, totalMissions),
                    OnReplayClicked,
                    OnMenuClicked
                );
                failModal.SetActive(true);
                failModal.transform.SetAsLastSibling();
                return;
            }
            if (canAdvance)
            {
                if (stars > PlayerPrefs.GetInt("Level_8_Stars", 0)) PlayerPrefs.SetInt("Level_8_Stars", stars);
                if (finalScore > PlayerPrefs.GetInt("Level_8_Score", 0)) PlayerPrefs.SetInt("Level_8_Score", finalScore);
                PlayerPrefs.SetInt("Level8_Completed", 1);
                PlayerPrefs.SetInt("Level9_Unlocked", 1);
                PlayerPrefs.SetInt("LastCompletedLevel", 8);
                PlayerPrefs.Save();
            }

            GameObject winModal = StickerHUDHelper.CreateWinModal(
                transform.parent ?? transform,
                finalScore,
                stars,
                completedMissions,
                totalMissions,
                OnNextClicked,
                OnReplayClicked,
                OnMenuClicked
            );
            winModal.SetActive(true);
            winModal.transform.SetAsLastSibling();
        }

        private GameObject failModalInstance;

        public void ShowFailModal(string reason, Action onRetry = null, Action onMenu = null)
        {
            Time.timeScale = 0f;
            if (completionModal != null) completionModal.SetActive(false);
            if (failModalInstance != null) Destroy(failModalInstance);

            Transform parentCanvas = transform.parent != null ? transform.parent : transform;
            failModalInstance = StickerHUDHelper.CreateFailModal(
                parentCanvas,
                reason,
                () => {
                    Time.timeScale = 1f;
                    if (failModalInstance != null) Destroy(failModalInstance);
                    if (onRetry != null) onRetry();
                    else OnReplayClicked();
                },
                () => {
                    Time.timeScale = 1f;
                    if (failModalInstance != null) Destroy(failModalInstance);
                    if (onMenu != null) onMenu();
                    else OnMenuClicked();
                }
            );
            failModalInstance.SetActive(true);
            failModalInstance.transform.SetAsLastSibling();
        }

        private IEnumerator FadeInGroup(CanvasGroup cg, float dur)
        {
            if (cg == null) yield break;
            cg.alpha = 0f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                cg.alpha = t / dur;
                yield return null;
            }
            cg.alpha = 1f;
        }
        #endregion

        #region Button Actions
        private void OnReplayClicked()
        {
            Time.timeScale = 1f;
            if (Level8OvertakeManager.Instance != null)
            {
                Level8OvertakeManager.Instance.RestartLevel();
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("Level8");
            }
        }

        private void OnNextClicked()
        {
            SceneLoader.LoadSceneSafe(SceneLoader.NinthLevelSceneName);
        }

        private void OnMenuClicked()
        {
            SceneLoader.LoadSceneSafe(SceneLoader.MainMenuSceneName);
        }
        #endregion
    }
}
