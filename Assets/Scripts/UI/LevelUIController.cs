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
        private bool isLevel11;
        private bool isLevel12;
        private bool isLevel13;
        private bool isLevel14;
        private int level10Checkpoints;
        private bool level10Completed;
        private bool l11RiderHelmet;
        private bool l11PillionHelmet;
        private bool l11CheckpointCleared;
        private bool l11DestinationParked;
        private bool l12HelmetMerged;
        private bool l12LaneDiscipline;
        private bool l12SafeGap;
        private bool l12HazardOvertake;
        private bool l12IntersectionStopped;
        private bool l13HelmetMerged;
        private bool l13AdvanceStopBox;
        private bool l13SlipPedestrian;
        private bool l13GiveWayAndBay;
        private bool l14HelmetMerged;
        private bool l14NoZoneCleared;
        private bool l14BlindCurveCleared;
        private bool l14RightOvertakeParked;
        private bool stoppedAtStopSign;
        private bool checkedBothDirections;
        private bool crossedSafely;
        private bool enteredCrosswalk;
        private bool waitedForWalk;
        private bool reachedDestination;

        private void Awake()
        {
            ResolveLevelFlagsFromScene();
            StickerHUDHelper.HideLegacyHUD(transform);
            RemoveStaleMissionCard();
            HideCompletion();
            if (Application.isPlaying)
            {
                EnsureStickerHUD();
            }
        }

        private void ResolveLevelFlagsFromScene()
        {
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            isLevel2 = sceneName == SceneLoader.SecondLevelSceneName;
            isLevel10 = sceneName == "Level10";
            isLevel11 = sceneName == "Level11";
            isLevel12 = sceneName == "Level12";
            isLevel13 = sceneName == "Level13";
            isLevel14 = sceneName == "Level14";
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
            ResolveLevelFlagsFromScene();
            StickerHUDHelper.HideLegacyHUD(transform);
            string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            bool isLevel3 = sceneName == SceneLoader.ThirdLevelSceneName;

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
            StickerHUDHelper.ScrubYellowBoxes(transform);
        }

        private void OnDisable()
        {
            if (scoreManager != null) scoreManager.ScoreChanged -= UpdateScore;
        }

        private GameObject pauseModalInstance;

        public void EnsureStickerHUD()
        {
            ResolveLevelFlagsFromScene();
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
            else if (isLevel11)
            {
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 11", "Helmet & Speed Checkpoint",
                    new string[]
                    {
                        "Equip Rider Helmet [H] & Signal Right",
                        "Pick up Pillion & Equip Helmet [H]",
                        "Pass 40 km/h Checkpoint Safely",
                        "Signal Left & Park in Destination Bay"
                    },
                    new bool[] { l11RiderHelmet, l11PillionHelmet, l11CheckpointCleared, l11DestinationParked }
                );
            }
            else if (isLevel12)
            {
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 12", "Lane & Gap Discipline",
                    new string[]
                    {
                        "Equip Helmet [H] & Signal Right Merge",
                        "Signal 0.8s on Dashed Lines (No Zig-Zag)",
                        "Maintain 2-Second Braking Gap",
                        "Overtake Hazard Van Cleanly in Lane 2",
                        "Stay Off Solid Lines & Stop at Junction"
                    },
                    new bool[] { l12HelmetMerged, l12LaneDiscipline, l12SafeGap, l12HazardOvertake, l12IntersectionStopped }
                );
            }
            else if (isLevel13)
            {
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 13", "Stop-Box & Slip Lane",
                    new string[]
                    {
                        "Equip Helmet [H] & Merge Right [E/X]",
                        "Stop in Green Advance Stop-Box on Red",
                        "Signal Left [Q/Z] & Yield to Pedestrian",
                        "Give Way Merge & Park in Destination Bay"
                    },
                    new bool[] { l13HelmetMerged, l13AdvanceStopBox, l13SlipPedestrian, l13GiveWayAndBay }
                );
            }
            else if (isLevel14)
            {
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 14", "No-Zone & Right Overtake",
                    new string[]
                    {
                        "Equip Helmet [H] & Merge Right [E/X]",
                        "Stay Clear of Blind Spots & No Left Pass",
                        "Hold Lane & Sound Horn [G/B] at Curve",
                        "Overtake Right [E] & Park in Rest Bay [Q]"
                    },
                    new bool[] { l14HelmetMerged, l14NoZoneCleared, l14BlindCurveCleared, l14RightOvertakeParked }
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

            if (isLevel14)
            {
                StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
                {
                    ("W / S", "Ride"),
                    ("A / D", "Steer"),
                    ("SPACE", "Brake"),
                    ("H", "Helmet"),
                    ("Q / E", "Signal"),
                    ("G", "Horn")
                });
                StickerHUDHelper.AlignBikeSideWidgets(transform);
            }
            else if (isLevel11 || isLevel12 || isLevel13)
            {
                StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
                {
                    ("W / S", "Ride"),
                    ("A / D", "Steer"),
                    ("SPACE", "Brake"),
                    ("H", "Helmet"),
                    ("Q / E", "Signal")
                });
                StickerHUDHelper.AlignBikeSideWidgets(transform);
            }
            else if (isLevel10)
            {
                StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
                {
                    ("W / S", "Drive"),
                    ("A / D", "Steer"),
                    ("SPACE", "Brake"),
                    ("Q / E", "Signal"),
                    ("R", "Engine"),
                    ("F", "Exit")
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
            else if (isLevel11)
            {
                completedMissions = (l11RiderHelmet ? 1 : 0) + (l11PillionHelmet ? 1 : 0) + (l11CheckpointCleared ? 1 : 0) + (l11DestinationParked ? 1 : 0);
                totalMissions = 4;
                int[] endStatuses = new int[] { l11RiderHelmet ? 1 : 2, l11PillionHelmet ? 1 : 2, l11CheckpointCleared ? 1 : 2, l11DestinationParked ? 1 : 2 };
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 11", "Helmet & Speed Checkpoint",
                    new string[]
                    {
                        "Equip Rider Helmet [H] & Signal Right",
                        "Pick up Pillion & Equip Helmet [H]",
                        "Pass 40 km/h Checkpoint Safely",
                        "Signal Left & Park in Destination Bay"
                    },
                    endStatuses
                );
            }
            else if (isLevel12)
            {
                completedMissions = (l12HelmetMerged ? 1 : 0) + (l12LaneDiscipline ? 1 : 0) + (l12SafeGap ? 1 : 0) + (l12HazardOvertake ? 1 : 0) + (l12IntersectionStopped ? 1 : 0);
                totalMissions = 5;
                int[] endStatuses = new int[] { l12HelmetMerged ? 1 : 2, l12LaneDiscipline ? 1 : 2, l12SafeGap ? 1 : 2, l12HazardOvertake ? 1 : 2, l12IntersectionStopped ? 1 : 2 };
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 12", "Lane & Gap Discipline",
                    new string[]
                    {
                        "Equip Helmet [H] & Signal Right Merge",
                        "Signal 0.8s on Dashed Lines (No Zig-Zag)",
                        "Maintain 2-Second Braking Gap",
                        "Overtake Hazard Van Cleanly in Lane 2",
                        "Stay Off Solid Lines & Stop at Junction"
                    },
                    endStatuses
                );
            }
            else if (isLevel13)
            {
                completedMissions = (l13HelmetMerged ? 1 : 0) + (l13AdvanceStopBox ? 1 : 0) + (l13SlipPedestrian ? 1 : 0) + (l13GiveWayAndBay ? 1 : 0);
                totalMissions = 4;
                int[] endStatuses = new int[] { l13HelmetMerged ? 1 : 2, l13AdvanceStopBox ? 1 : 2, l13SlipPedestrian ? 1 : 2, l13GiveWayAndBay ? 1 : 2 };
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 13", "Stop-Box & Slip Lane",
                    new string[]
                    {
                        "Equip Helmet [H] & Merge Right [E/X]",
                        "Stop in Green Advance Stop-Box on Red",
                        "Signal Left [Q/Z] & Yield to Pedestrian",
                        "Give Way Merge & Park in Destination Bay"
                    },
                    endStatuses
                );
            }
            else if (isLevel14)
            {
                completedMissions = (l14HelmetMerged ? 1 : 0) + (l14NoZoneCleared ? 1 : 0) + (l14BlindCurveCleared ? 1 : 0) + (l14RightOvertakeParked ? 1 : 0);
                totalMissions = 4;
                int[] endStatuses = new int[] { l14HelmetMerged ? 1 : 2, l14NoZoneCleared ? 1 : 2, l14BlindCurveCleared ? 1 : 2, l14RightOvertakeParked ? 1 : 2 };
                StickerHUDHelper.EnsureMissionCard(transform, "LEVEL 14", "No-Zone & Right Overtake",
                    new string[]
                    {
                        "Equip Helmet [H] & Merge Right [E/X]",
                        "Stay Clear of Blind Spots & No Left Pass",
                        "Hold Lane & Sound Horn [G/B] at Curve",
                        "Overtake Right [E] & Park in Rest Bay [Q]"
                    },
                    endStatuses
                );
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

            if ((isLevel11 || isLevel12 || isLevel13 || isLevel14) && finalScore < 60)
            {
                ShowFailure($"Score too low to pass ({finalScore} / 60 required). Follow all road safety rules, avoid crashes, and try again!");
                return;
            }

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
            GameManager.Instance?.SetState(GameState.LevelComplete);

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
            if (winModal != null)
            {
                if (currentLevel >= SceneLoader.TotalLevelCount)
                {
                    Transform nextBtnT = winModal.transform.Find("Face/NextLevelButton");
                    if (nextBtnT != null)
                    {
                        TMP_Text nextLabel = nextBtnT.GetComponentInChildren<TMP_Text>(true);
                        if (nextLabel != null) nextLabel.text = "REPLAY";
                    }
                }
                winModal.SetActive(true);
                winModal.transform.SetAsLastSibling();
            }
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

        public void UpdateLevel11Objectives(bool riderHelmet, bool pillionHelmet, bool speedCheckpoint, bool destinationParked)
        {
            if (!isLevel11) return;
            l11RiderHelmet = l11RiderHelmet || riderHelmet;
            l11PillionHelmet = l11PillionHelmet || pillionHelmet;
            l11CheckpointCleared = l11CheckpointCleared || speedCheckpoint;
            l11DestinationParked = l11DestinationParked || destinationParked;

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "LEVEL 11",
                "Helmet & Speed Checkpoint",
                new string[]
                {
                    "Equip Rider Helmet [H] & Signal Right",
                    "Pick up Pillion & Equip Helmet [H]",
                    "Pass 40 km/h Checkpoint Safely",
                    "Signal Left & Park in Destination Bay"
                },
                new bool[] { l11RiderHelmet, l11PillionHelmet, l11CheckpointCleared, l11DestinationParked }
            );
        }

        public void UpdateLevel12Objectives(bool helmetMerged, bool laneDiscipline, bool safeGap, bool hazardOvertake, bool intersectionStopped)
        {
            if (!isLevel12) return;
            l12HelmetMerged = helmetMerged;
            l12LaneDiscipline = laneDiscipline;
            l12SafeGap = safeGap;
            l12HazardOvertake = hazardOvertake;
            l12IntersectionStopped = intersectionStopped;

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "LEVEL 12",
                "Lane & Gap Discipline",
                new string[]
                {
                    "Equip Helmet [H] & Signal Right Merge",
                    "Signal 0.8s on Dashed Lines (No Zig-Zag)",
                    "Maintain 2-Second Braking Gap",
                    "Overtake Hazard Van Cleanly in Lane 2",
                    "Stay Off Solid Lines & Stop at Junction"
                },
                new bool[] { l12HelmetMerged, l12LaneDiscipline, l12SafeGap, l12HazardOvertake, l12IntersectionStopped }
            );
        }

        public void UpdateLevel13Objectives(bool helmetMerged, bool advanceStopBox, bool slipPedestrian, bool giveWayAndBay)
        {
            if (!isLevel13) return;
            l13HelmetMerged = helmetMerged;
            l13AdvanceStopBox = advanceStopBox;
            l13SlipPedestrian = slipPedestrian;
            l13GiveWayAndBay = giveWayAndBay;

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "LEVEL 13",
                "Stop-Box & Slip Lane",
                new string[]
                {
                    "Equip Helmet [H] & Merge Right [E/X]",
                    "Stop in Green Advance Stop-Box on Red",
                    "Signal Left [Q/Z] & Yield to Pedestrian",
                    "Give Way Merge & Park in Destination Bay"
                },
                new bool[] { l13HelmetMerged, l13AdvanceStopBox, l13SlipPedestrian, l13GiveWayAndBay }
            );
        }

        public void UpdateLevel14Objectives(bool helmetMerged, bool noZoneCleared, bool blindCurveCleared, bool rightOvertakeParked)
        {
            if (!isLevel14) return;
            l14HelmetMerged = helmetMerged;
            l14NoZoneCleared = noZoneCleared;
            l14BlindCurveCleared = blindCurveCleared;
            l14RightOvertakeParked = rightOvertakeParked;

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "LEVEL 14",
                "No-Zone & Right Overtake",
                new string[]
                {
                    "Equip Helmet [H] & Merge Right [E/X]",
                    "Stay Clear of Blind Spots & No Left Pass",
                    "Hold Lane & Sound Horn [G/B] at Curve",
                    "Overtake Right [E] & Park in Rest Bay [Q]"
                },
                new bool[] { l14HelmetMerged, l14NoZoneCleared, l14BlindCurveCleared, l14RightOvertakeParked }
            );
        }

        public void ReportRuleViolation(string message, int scorePenalty = 0)
        {
            if (scorePenalty > 0 && scoreManager != null)
            {
                scoreManager.PenalizeMistake(scorePenalty);
            }
            FeedbackController fb = Object.FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
            if (fb != null)
            {
                fb.Show(message);
            }
        }

        public void ReportSafeAction(string message, int bonusPoints = 0)
        {
            if (bonusPoints > 0 && scoreManager != null)
            {
                scoreManager.RewardSafeAction(bonusPoints);
            }
            FeedbackController fb = Object.FindAnyObjectByType<FeedbackController>(FindObjectsInactive.Include);
            if (fb != null)
            {
                fb.Show(message);
            }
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
            GameInputHelper.ResetAllVirtualInputs();
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Playing);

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
            if (objectiveText == null) return;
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
        [SerializeField] private Color normalColor = new Color32(0xDD, 0xD6, 0xFE, 0xFF);
        [SerializeField] private Color hoverColor = new Color32(0xED, 0xE9, 0xFE, 0xFF);
        [SerializeField] private Color pressedColor = new Color32(0xC4, 0xB5, 0xFD, 0xFF);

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
