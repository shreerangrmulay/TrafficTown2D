using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using TrafficTown2D.Core;
using TrafficTown2D.Gameplay;

namespace TrafficTown2D.UI
{
    public sealed class LevelUIController : MonoBehaviour
    {
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private CanvasGroup completionGroup;
        [SerializeField] private RectTransform completionCard;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text safeActionsText;
        [SerializeField] private TMP_Text mistakesText;
        [SerializeField] private TMP_Text ratingStarsText;
        [SerializeField] private TMP_Text ratingText;
        [SerializeField] private Button backButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private ScoreManager scoreManager;
        [SerializeField] private SceneLoader sceneLoader;

        private Coroutine completionRoutine;
        private bool isLevel2;
        private bool isLevel10;
        private int level10Checkpoints;
        private bool level10Completed;
        private bool stoppedAtStopSign;
        private bool checkedBothDirections;
        private bool crossedSafely;
        private bool enteredCrosswalk;
        private bool waitedForWalk;
        private bool reachedDestination;

        private void Awake()
        {
            StickerHUDHelper.HideLegacyHUD(transform);
            RemoveStaleMissionCard();
            HideCompletion();
        }

        private void RemoveStaleMissionCard()
        {
            GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allObjects.Length; i++)
            {
                if (allObjects[i] != null && allObjects[i].name == "MissionCard")
                {
                    Destroy(allObjects[i]);
                }
            }
        }

        private void OnEnable()
        {
            if (scoreManager != null) scoreManager.ScoreChanged += UpdateScore;
        }

        private void Start()
        {
            StickerHUDHelper.HideLegacyHUD(transform);
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            isLevel2 = sceneName == SceneLoader.SecondLevelSceneName;
            bool isLevel3 = sceneName == SceneLoader.ThirdLevelSceneName;
            isLevel10 = sceneName == "Level10";

            LevelIntroController intro = FindAnyObjectByType<LevelIntroController>(FindObjectsInactive.Include);
            if (intro == null || !intro.IsShowing)
            {
                GameManager.Instance?.SetState(GameState.Playing);
            }

            EnsureStickerHUD();

            if (objectiveText != null)
            {
                if (isLevel2)
                {
                    PrepareLevel2MissionCard();
                    UpdateLevel2Objectives(false, false, false);
                }
                else if (isLevel3)
                {
                }
                else
                {
                    PrepareLevel1MissionCard();
                    UpdateLevel1Objectives(false, false, false);
                }
            }

            if (backButton != null)
            {
                backButton.onClick.RemoveListener(BackToMenu);
                backButton.onClick.AddListener(BackToMenu);
                RenameBackButton();
            }

            ResolveNextButton();
            if (nextButton != null)
            {
                nextButton.interactable = true;
                nextButton.onClick.RemoveListener(LoadNextOrReplay);
                nextButton.onClick.AddListener(LoadNextOrReplay);
                RenameNextButton();
            }

            ResolveRetryButton();
            if (retryButton != null)
            {
                retryButton.interactable = true;
                retryButton.onClick.RemoveListener(RestartCurrentLevel);
                retryButton.onClick.AddListener(RestartCurrentLevel);
            }

            HideCompletion();
            UpdateScore(scoreManager != null ? scoreManager.CurrentScore : 100);
        }

        private void OnDisable()
        {
            if (scoreManager != null) scoreManager.ScoreChanged -= UpdateScore;
        }

        private GameObject pauseModalInstance;

        public void EnsureStickerHUD()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (sceneName == SceneLoader.ThirdLevelSceneName) return;

            StickerHUDHelper.HideLegacyHUD(transform);

            if (completionPanel != null) completionPanel.SetActive(false);

            if (isLevel2)
            {
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    "LEVEL 2",
                    "Smart Crossing",
                    new string[] { "Stop at STOP sign", "Look both ways", "Cross safely" },
                    new bool[] { stoppedAtStopSign, checkedBothDirections, crossedSafely }
                );
            }
            else if (isLevel10)
            {
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    "LEVEL 10",
                    "The Ultimate Commute",
                    new string[] { "Respect pedestrian crossings", "Watch your speed", "Yield to traffic", "Reach destination safely" },
                    new bool[] { level10Checkpoints >= 1, level10Checkpoints >= 2, level10Checkpoints >= 3, level10Completed }
                );
            }
            else
            {
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    "LEVEL 1",
                    "Safe Crossing",
                    new string[] { "Use the crosswalk", "Wait for WALK", "Reach the sidewalk" },
                    new bool[] { enteredCrosswalk, waitedForWalk, reachedDestination }
                );
            }

            int currentScore = scoreManager != null ? scoreManager.CurrentScore : 100;
            float safety = scoreManager != null ? Mathf.Clamp01(1f - (scoreManager.Mistakes * 0.25f)) : 1f;
            StickerHUDHelper.EnsureScoreAndMeterCard(transform, currentScore, safety);

            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);

            if (isLevel10)
            {
                StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
                {
                    ("W / S", "Drive"),
                    ("A / D", "Steer"),
                    ("SPACE", "Brake")
                });
            }
            else
            {
                StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
                {
                    ("← / →", "Move"),
                    ("SPACE", "Cross")
                });
            }

            LevelIntroController.Ensure(transform);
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
                    RestartCurrentLevel,
                    BackToMenu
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

        public void ShowCompletion()
        {
            if (completionRoutine != null) StopCoroutine(completionRoutine);
            if (completionPanel != null) completionPanel.SetActive(false);

            // Completely dismiss and deactivate any LevelIntroController so modals never stack visibly behind each other
            LevelIntroController[] intros = Object.FindObjectsByType<LevelIntroController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < intros.Length; i++)
            {
                if (intros[i] != null)
                {
                    intros[i].hasDismissed = true;
                    intros[i].gameObject.SetActive(false);
                }
            }

            // Clear EventSystem selection and disable navigation on all buttons
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            Button[] allButtons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allButtons.Length; i++)
            {
                if (allButtons[i] != null)
                {
                    Navigation nav = allButtons[i].navigation;
                    nav.mode = Navigation.Mode.None;
                    allButtons[i].navigation = nav;
                }
            }

            int finalScore = scoreManager != null ? scoreManager.CurrentScore : 100;
            int starCount = 3;
            if (scoreManager != null)
            {
                starCount = scoreManager.Mistakes == 0 ? 3 : scoreManager.Mistakes < 3 ? 2 : 1;
            }

            int completedMissions = 3;
            int totalMissions = 3;
            if (isLevel2)
            {
                completedMissions = (stoppedAtStopSign ? 1 : 0) + (checkedBothDirections ? 1 : 0) + (crossedSafely ? 1 : 0);
                totalMissions = 3;
                int[] endStatuses = new int[] { stoppedAtStopSign ? 1 : 2, checkedBothDirections ? 1 : 2, crossedSafely ? 1 : 2 };
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 2", "Smart Crossing", new string[] { "Stop at STOP sign", "Look both ways", "Cross safely" }, endStatuses);
            }
            else if (isLevel10)
            {
                completedMissions = (this.level10Checkpoints >= 1 ? 1 : 0) + (this.level10Checkpoints >= 2 ? 1 : 0) + (this.level10Checkpoints >= 3 ? 1 : 0) + (this.level10Completed ? 1 : 0);
                totalMissions = 4;
                int[] endStatuses = new int[] { this.level10Checkpoints >= 1 ? 1 : 2, this.level10Checkpoints >= 2 ? 1 : 2, this.level10Checkpoints >= 3 ? 1 : 2, this.level10Completed ? 1 : 2 };
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 10", "The Ultimate Commute", new string[] { "Respect pedestrian crossings", "Watch your speed", "Yield to traffic", "Reach destination safely" }, endStatuses);
            }
            else
            {
                completedMissions = (this.enteredCrosswalk ? 1 : 0) + (this.waitedForWalk ? 1 : 0) + (this.reachedDestination ? 1 : 0);
                totalMissions = 3;
                int[] endStatuses = new int[] { this.enteredCrosswalk ? 1 : 2, this.waitedForWalk ? 1 : 2, this.reachedDestination ? 1 : 2 };
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 1", "Safe Crossing", new string[] { "Use the crosswalk", "Wait for WALK", "Reach the sidewalk" }, endStatuses);
            }

            int requiredMissions = totalMissions;
            bool canAdvance = completedMissions >= requiredMissions;

            int currentLevel = SceneLoader.GetCurrentLevelNumber();
            if (currentLevel <= 0)
            {
                string sName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                var match = System.Text.RegularExpressions.Regex.Match(sName, @"\d+");
                if (match.Success && int.TryParse(match.Value, out int parsed)) currentLevel = parsed;
            }

            if (canAdvance && currentLevel > 0)
            {
                if (starCount > PlayerPrefs.GetInt($"Level_{currentLevel}_Stars", 0)) PlayerPrefs.SetInt($"Level_{currentLevel}_Stars", starCount);
                if (finalScore > PlayerPrefs.GetInt($"Level_{currentLevel}_Score", 0)) PlayerPrefs.SetInt($"Level_{currentLevel}_Score", finalScore);
                PlayerPrefs.SetInt($"Level_{currentLevel}_Completed", 1);
                PlayerPrefs.SetInt($"Level{currentLevel}_Completed", 1);
                PlayerPrefs.SetInt($"Level{currentLevel + 1}_Unlocked", 1);
                PlayerPrefs.SetInt("LastCompletedLevel", currentLevel);
                PlayerPrefs.Save();
            }

            Time.timeScale = 0f;

            GameObject winModal = StickerHUDHelper.CreateWinModal(
                transform.parent ?? transform,
                finalScore,
                starCount,
                completedMissions,
                totalMissions,
                LoadNextOrReplay,
                RestartCurrentLevel,
                BackToMenu
            );
            winModal.SetActive(true);
            winModal.transform.SetAsLastSibling();
        }

        public void ShowFailure(string instructions)
        {
            if (completionRoutine != null) StopCoroutine(completionRoutine);
            if (completionPanel != null) completionPanel.SetActive(false);

            // Completely dismiss and deactivate any LevelIntroController so modals never stack visibly behind each other
            LevelIntroController[] intros = Object.FindObjectsByType<LevelIntroController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < intros.Length; i++)
            {
                if (intros[i] != null)
                {
                    intros[i].hasDismissed = true;
                    intros[i].gameObject.SetActive(false);
                }
            }

            // Clear EventSystem selection and disable navigation on all buttons
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            Button[] allButtons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allButtons.Length; i++)
            {
                if (allButtons[i] != null)
                {
                    Navigation nav = allButtons[i].navigation;
                    nav.mode = Navigation.Mode.None;
                    allButtons[i].navigation = nav;
                }
            }

            GameObject failModal = StickerHUDHelper.CreateFailModal(
                transform.parent ?? transform,
                instructions,
                RestartCurrentLevel,
                BackToMenu
            );
            failModal.SetActive(true);
            failModal.transform.SetAsLastSibling();
        }

        public void UpdateLevel2Objectives(bool stopped, bool lookedBothWays, bool crossed)
        {
            if (!isLevel2) return;

            stoppedAtStopSign = stoppedAtStopSign || stopped;
            checkedBothDirections = checkedBothDirections || lookedBothWays;
            crossedSafely = crossedSafely || crossed;

            if (objectiveText != null)
            {
                objectiveText.text = "Smart Crossing\n" +
                    FormatObjective(stoppedAtStopSign, "Stop at STOP sign") + "\n" +
                    FormatObjective(checkedBothDirections, "Look both ways") + "\n" +
                    FormatObjective(crossedSafely, "Cross safely");
            }

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "LEVEL 2",
                "Smart Crossing",
                new string[] { "Stop at STOP sign", "Look both ways", "Cross safely" },
                new bool[] { stoppedAtStopSign, checkedBothDirections, crossedSafely }
            );
        }

        public void UpdateLevel10Objectives(int checkpointsReached, bool destinationReached)
        {
            if (!isLevel10) return;
            this.level10Checkpoints = Mathf.Max(this.level10Checkpoints, checkpointsReached);
            this.level10Completed = this.level10Completed || destinationReached;

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "LEVEL 10",
                "The Ultimate Commute",
                new string[] { "Respect pedestrian crossings", "Watch your speed", "Yield to traffic", "Reach destination safely" },
                new bool[] { this.level10Checkpoints >= 1, this.level10Checkpoints >= 2, this.level10Checkpoints >= 3, this.level10Completed }
            );
        }

        public void UpdateLevel1Objectives(bool enteredCrosswalk, bool waitedForWalk, bool reachedDestination)
        {
            if (isLevel2 || isLevel10) return;

            this.enteredCrosswalk = this.enteredCrosswalk || enteredCrosswalk;
            this.waitedForWalk = this.waitedForWalk || waitedForWalk;
            this.reachedDestination = this.reachedDestination || reachedDestination;

            if (objectiveText != null)
            {
                objectiveText.text = "Safe Crossing\n" +
                    FormatObjective(this.enteredCrosswalk, "Use the crosswalk") + "\n" +
                    FormatObjective(this.waitedForWalk, "Wait for WALK") + "\n" +
                    FormatObjective(this.reachedDestination, "Reach the sidewalk");
            }

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "LEVEL 1",
                "Safe Crossing",
                new string[] { "Use the crosswalk", "Wait for WALK", "Reach the sidewalk" },
                new bool[] { this.enteredCrosswalk, this.waitedForWalk, this.reachedDestination }
            );
        }
        public void BackToMenu()
        {
            Time.timeScale = 1f;
            if (sceneLoader != null)
            {
                sceneLoader.LoadMainMenu();
                return;
            }

            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadMainMenu();
                return;
            }

            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        public void LoadNextOrReplay()
        {
            Time.timeScale = 1f;

            int currentLevel = SceneLoader.GetCurrentLevelNumber();
            if (currentLevel <= 0)
            {
                string sName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                var match = System.Text.RegularExpressions.Regex.Match(sName, @"\d+");
                if (match.Success && int.TryParse(match.Value, out int parsed)) currentLevel = parsed;
                else currentLevel = 1;
            }

            // Last level: replay or menu
            if (currentLevel >= SceneLoader.TotalLevelCount)
            {
                if (sceneLoader != null) { sceneLoader.ReloadCurrentLevel(); return; }
                if (SceneLoader.Instance != null) { SceneLoader.Instance.ReloadCurrentLevel(); return; }
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
                return;
            }

            // Not the last level: load the next one
            int nextLevel = currentLevel + 1;
            if (sceneLoader != null) { sceneLoader.LoadLevelByNumber(nextLevel); return; }
            if (SceneLoader.Instance != null) { SceneLoader.Instance.LoadLevelByNumber(nextLevel); return; }

            string nextSceneName = SceneLoader.GetLevelSceneName(nextLevel) ?? $"Level{nextLevel}";
            if (UnityEngine.Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.LogWarning($"[LevelUIController] Next level scene '{nextSceneName}' cannot be loaded. Loading MainMenu.");
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            }
        }

        public void RestartCurrentLevel()
        {
            Time.timeScale = 1f;

            // Cleanly reset scores, mission checkboxes, and banners
            if (scoreManager != null) scoreManager.ResetScore(100);
            stoppedAtStopSign = false;
            checkedBothDirections = false;
            crossedSafely = false;
            enteredCrosswalk = false;
            waitedForWalk = false;
            reachedDestination = false;

            FeedbackController fb = Object.FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
            if (fb != null) fb.Clear();

            if (sceneLoader != null)
            {
                sceneLoader.ReloadCurrentLevel();
                return;
            }

            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.ReloadCurrentLevel();
                return;
            }

            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        private void UpdateScore(int score)
        {
            if (scoreText != null) scoreText.text = score.ToString();
            float safety = scoreManager != null ? Mathf.Clamp01(1f - (scoreManager.Mistakes * 0.25f)) : 1f;
            StickerHUDHelper.EnsureScoreAndMeterCard(transform, score, safety);
        }

        private void PrepareLevel2MissionCard()
        {
            RectTransform objectiveRect = objectiveText.GetComponent<RectTransform>();
            RectTransform missionCard = objectiveText.transform.parent as RectTransform;
            if (missionCard != null)
            {
                missionCard.anchorMin = new Vector2(0f, 1f);
                missionCard.anchorMax = new Vector2(0f, 1f);
                missionCard.anchoredPosition = new Vector2(25f, -25f);
                missionCard.sizeDelta = new Vector2(320f, 145f);
            }

            if (objectiveRect != null)
            {
                objectiveRect.anchorMin = new Vector2(0f, 0.5f);
                objectiveRect.anchorMax = new Vector2(0f, 0.5f);
                objectiveRect.anchoredPosition = new Vector2(12f, -18f);
                objectiveRect.sizeDelta = new Vector2(292f, 86f);
            }

            objectiveText.fontSize = 12.5f;
            objectiveText.alignment = TextAlignmentOptions.Left;
            objectiveText.textWrappingMode = TextWrappingModes.Normal;
        }

        private void PrepareLevel1MissionCard()
        {
            RectTransform objectiveRect = objectiveText.GetComponent<RectTransform>();
            RectTransform missionCard = objectiveText.transform.parent as RectTransform;
            if (missionCard != null)
            {
                missionCard.anchoredPosition = new Vector2(25f, -25f);
                missionCard.sizeDelta = new Vector2(320f, 145f);
            }

            if (objectiveRect != null)
            {
                objectiveRect.anchoredPosition = new Vector2(82f, -62f);
                objectiveRect.sizeDelta = new Vector2(250f, 90f);
            }

            objectiveText.fontSize = 14f;
            objectiveText.alignment = TextAlignmentOptions.Left;
            objectiveText.textWrappingMode = TextWrappingModes.Normal;
        }

        private void RenameBackButton()
        {
            TMP_Text[] labels = backButton.GetComponentsInChildren<TMP_Text>(true);
            for (int index = 0; index < labels.Length; index++)
            {
                labels[index].text = "BACK TO MAIN MENU";
                labels[index].fontSize = Mathf.Min(labels[index].fontSize, 15f);
            }
        }

        private void RenameNextButton()
        {
            int currentLevel = SceneLoader.GetCurrentLevelNumber();
            string buttonLabel = currentLevel >= SceneLoader.TotalLevelCount ? "REPLAY" : "NEXT LEVEL";
            SetButtonLabel(nextButton, buttonLabel);
        }

        private static void SetButtonLabel(Button button, string label)
        {
            if (button == null) return;

            TMP_Text[] labels = button.GetComponentsInChildren<TMP_Text>(true);
            for (int index = 0; index < labels.Length; index++)
            {
                labels[index].text = label;
                labels[index].fontSize = Mathf.Min(labels[index].fontSize, 15f);
            }
        }

        private void UpdateFailureCard(string instructions)
        {
            SetCompletionText("Title", "CROSSING FAILED");
            SetCompletionText("Header", "CROSSING FAILED");
            TMP_Text subtitle = FindCompletionText("Subtitle");
            if (subtitle != null)
            {
                subtitle.text = instructions;
                subtitle.fontSize = 17f;
                subtitle.alignment = TextAlignmentOptions.Center;
                RectTransform subtitleRect = subtitle.GetComponent<RectTransform>();
                if (subtitleRect != null)
                {
                    subtitleRect.anchoredPosition = new Vector2(0f, 34f);
                    subtitleRect.sizeDelta = new Vector2(420f, 190f);
                }
            }

            SetCompletionText("FinalScore", string.Empty);
            SetCompletionText("FinalScoreLabel", string.Empty);
            SetCompletionText("Rating", string.Empty);
            SetCompletionText("RatingText", string.Empty);
            SetCompletionObjectActive("StatisticsRow", false);
        }

        private void SetCompletionText(string objectName, string value)
        {
            TMP_Text text = FindCompletionText(objectName);
            if (text != null) text.text = value;
        }

        private TMP_Text FindCompletionText(string objectName)
        {
            TMP_Text[] textElements = completionCard.GetComponentsInChildren<TMP_Text>(true);
            for (int index = 0; index < textElements.Length; index++)
            {
                if (textElements[index].name == objectName) return textElements[index];
            }

            return null;
        }

        private void SetCompletionObjectActive(string objectName, bool active)
        {
            Transform[] transforms = completionCard.GetComponentsInChildren<Transform>(true);
            for (int index = 0; index < transforms.Length; index++)
            {
                if (transforms[index].name == objectName)
                {
                    transforms[index].gameObject.SetActive(active);
                    return;
                }
            }
        }

        private void ResolveNextButton()
        {
            if (nextButton == null)
            {
                Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int index = 0; index < buttons.Length; index++)
                {
                    if (buttons[index].gameObject.scene == gameObject.scene && buttons[index].name == "NextLevelButton")
                    {
                        nextButton = buttons[index];
                        break;
                    }
                }
            }

            if (nextButton != null || backButton == null) return;

            nextButton = Instantiate(backButton, backButton.transform.parent);
            nextButton.name = "NextLevelButton";
            nextButton.onClick = new Button.ButtonClickedEvent();

            RectTransform backRect = backButton.GetComponent<RectTransform>();
            RectTransform nextRect = nextButton.GetComponent<RectTransform>();
            if (backRect != null && nextRect != null)
            {
                backRect.anchoredPosition = new Vector2(-132f, backRect.anchoredPosition.y);
                nextRect.anchoredPosition = new Vector2(132f, nextRect.anchoredPosition.y);
                nextRect.sizeDelta = backRect.sizeDelta;
            }
        }

        private void ResolveRetryButton()
        {
            if (retryButton == null)
            {
                Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int index = 0; index < buttons.Length; index++)
                {
                    if (buttons[index].gameObject.scene == gameObject.scene && (buttons[index].name == "RetryButton" || buttons[index].name == "ReplayButton"))
                    {
                        retryButton = buttons[index];
                        break;
                    }
                }
            }

            if (retryButton == null && backButton != null)
            {
                retryButton = Instantiate(backButton, backButton.transform.parent);
                retryButton.name = "RetryButton";
                retryButton.onClick = new Button.ButtonClickedEvent();

                RectTransform backRect = backButton.GetComponent<RectTransform>();
                RectTransform nextRect = nextButton != null ? nextButton.GetComponent<RectTransform>() : null;
                RectTransform retryRect = retryButton.GetComponent<RectTransform>();

                if (backRect != null && retryRect != null)
                {
                    float buttonY = backRect.anchoredPosition.y;
                    float btnWidth = 130f;
                    float btnHeight = 46f;

                    retryRect.anchoredPosition = new Vector2(-145f, buttonY);
                    retryRect.sizeDelta = new Vector2(btnWidth, btnHeight);

                    if (nextRect != null)
                    {
                        nextRect.anchoredPosition = new Vector2(0f, buttonY);
                        nextRect.sizeDelta = new Vector2(btnWidth, btnHeight);
                    }

                    backRect.anchoredPosition = new Vector2(145f, buttonY);
                    backRect.sizeDelta = new Vector2(btnWidth, btnHeight);
                }

                SetButtonLabel(retryButton, "RETRY");
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(RestartCurrentLevel);
                retryButton.onClick.AddListener(RestartCurrentLevel);
                SetButtonLabel(retryButton, "RETRY");
            }
        }

        private static string FormatObjective(bool done, string label)
        {
            return (done ? "[x] " : "[ ] ") + label;
        }

        private void HideCompletion()
        {
            if (completionRoutine != null)
            {
                StopCoroutine(completionRoutine);
                completionRoutine = null;
            }

            if (completionGroup != null)
            {
                completionGroup.alpha = 0f;
                completionGroup.interactable = false;
                completionGroup.blocksRaycasts = false;
            }

            if (completionCard != null) completionCard.localScale = Vector3.one * 0.9f;
            if (backButton != null) backButton.interactable = false;
            if (nextButton != null) nextButton.interactable = false;
            if (retryButton != null) retryButton.interactable = false;
            if (completionPanel != null) completionPanel.SetActive(false);
        }

        private System.Collections.IEnumerator AnimateCompletion()
        {
            const float duration = 0.35f;
            float elapsed = 0f;

            if (completionGroup != null)
            {
                completionGroup.alpha = 0f;
                completionGroup.interactable = false;
                completionGroup.blocksRaycasts = true;
            }

            if (completionCard != null) completionCard.localScale = Vector3.one * 0.9f;
            if (backButton != null) backButton.interactable = false;
            if (nextButton != null) nextButton.interactable = false;
            if (retryButton != null) retryButton.interactable = false;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - progress, 3f);

                if (completionGroup != null) completionGroup.alpha = eased;
                if (completionCard != null) completionCard.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, eased);
                yield return null;
            }

            if (completionGroup != null)
            {
                completionGroup.alpha = 1f;
                completionGroup.interactable = true;
            }

            if (completionCard != null) completionCard.localScale = Vector3.one;
            if (backButton != null) backButton.interactable = true;
            if (nextButton != null) nextButton.interactable = true;
            if (retryButton != null) retryButton.interactable = true;
            completionRoutine = null;
        }
    }

    [RequireComponent(typeof(RectTransform))]
    public sealed class AnimatedUIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.04f;
        [SerializeField] private float pressedScale = 0.96f;
        [SerializeField] private float animationSeconds = 0.08f;
        [SerializeField] private Image targetImage;
        [SerializeField] private Color normalColor = new Color(0.12f, 0.55f, 0.84f, 1f);
        [SerializeField] private Color hoverColor = new Color(0.16f, 0.64f, 0.94f, 1f);
        [SerializeField] private Color pressedColor = new Color(0.08f, 0.44f, 0.72f, 1f);

        private RectTransform rectTransform;
        private Coroutine animationRoutine;
        private bool hovering;

        private void Awake()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (targetImage == null) targetImage = GetComponent<Image>();
            Apply(1f, normalColor);
        }

        public void Configure(Color normal, Color hover, Color pressed, float hScale = 1.04f, float pScale = 0.96f, Image img = null)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            normalColor = normal;
            hoverColor = hover;
            pressedColor = pressed;
            hoverScale = hScale;
            pressedScale = pScale;
            if (img != null) targetImage = img;
            else if (targetImage == null) targetImage = GetComponent<Image>();
            Apply(1f, normalColor);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovering = true;
            AnimateTo(hoverScale, hoverColor);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovering = false;
            AnimateTo(1f, normalColor);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            AnimateTo(pressedScale, pressedColor);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            AnimateTo(hovering ? hoverScale : 1f, hovering ? hoverColor : normalColor);
        }

        private void AnimateTo(float scale, Color color)
        {
            if (!gameObject.activeInHierarchy) return;
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(Animate(scale, color));
        }

        private System.Collections.IEnumerator Animate(float targetScale, Color targetColor)
        {
            Vector3 startScale = rectTransform.localScale;
            Color startColor = targetImage != null ? targetImage.color : targetColor;
            float elapsed = 0f;

            while (elapsed < animationSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / animationSeconds);
                Apply(Mathf.Lerp(startScale.x, targetScale, progress), Color.Lerp(startColor, targetColor, progress));
                yield return null;
            }

            Apply(targetScale, targetColor);
            animationRoutine = null;
        }

        private void Apply(float scale, Color color)
        {
            rectTransform.localScale = Vector3.one * scale;
            if (targetImage != null) targetImage.color = color;
        }
    }
}
