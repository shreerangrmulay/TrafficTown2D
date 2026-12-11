using TrafficTown2D.UI;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace TrafficTown2D.Level7
{
    public class Level7UIController : MonoBehaviour
    {
        public static Level7UIController Instance { get; private set; }

        [Header("Top Left - Mission Info")]
        [SerializeField] private TMP_Text missionNumberText;
        [SerializeField] private TMP_Text missionTitleText;
        [SerializeField] private TMP_Text missionObjectiveText;

        [Header("Top Right - Performance & Focus HUD")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text safetyText;
        [SerializeField] private TMP_Text focusText;
        [SerializeField] private Image focusMeterFill;
        [SerializeField] private TMP_Text ignoredCountText;
        [SerializeField] private TMP_Text unsafeCountText;

        [Header("Top Center - Feedback & Safe Stop Banners")]
        [SerializeField] private GameObject safeStopBanner;
        [SerializeField] private TMP_Text safeStopBannerText;
        [SerializeField] private GameObject feedbackBanner;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private Image feedbackBg;

        [Header("Bottom UI")]
        [SerializeField] private Level7MiniMapController miniMap;
        [SerializeField] private Level7DistractionUI distractionUI;
        [SerializeField] private Level7CompletionModal completionModal;

        [Header("Colors")]
        [SerializeField] private Color goodFeedbackColor = ThemeColors.LightMint;
        [SerializeField] private Color badFeedbackColor = ThemeColors.LightCoral;
        [SerializeField] private Color focusHighColor = ThemeColors.Emerald;
        [SerializeField] private Color focusMidColor = ThemeColors.Amber;
        [SerializeField] private Color focusLowColor = ThemeColors.Crimson;

        private Coroutine activeFeedbackRoutine;
        private int currentMissionIndex = 1;
        private int totalMissionsCount = 5;
        private string currentMissionTitle = "";
        private string currentMissionObjective = "";
        private int currentGoalStatus = 0;
        private string[] currentSubObjectives = null;
        private int[] currentSubStatuses = null;

        public Level7DistractionUI DistractionUI => distractionUI;
        public Level7MiniMapController MiniMap => miniMap;
        public Level7CompletionModal CompletionModal => completionModal;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (safeStopBanner != null) safeStopBanner.SetActive(false);
            if (feedbackBanner != null) feedbackBanner.SetActive(false);
        }

        private void Start()
        {
            LevelIntroController.Ensure(transform);
            if (safeStopBanner != null) safeStopBanner.SetActive(false);
            if (feedbackBanner != null)
            {
                feedbackBanner.SetActive(false);
                RectTransform fbrt = feedbackBanner.GetComponent<RectTransform>();
                if (fbrt != null)
                {
                    fbrt.anchorMin = new Vector2(0.5f, 1f);
                    fbrt.anchorMax = new Vector2(0.5f, 1f);
                    fbrt.pivot = new Vector2(0.5f, 1f);
                    fbrt.anchoredPosition = new Vector2(0f, -16f);
                    fbrt.sizeDelta = new Vector2(460f, 44f);
                }
            }

            // Hide legacy cards & standardize bottom control strip
            Transform legM = transform.Find("MissionCard");
            if (legM != null) legM.gameObject.SetActive(false);
            Transform legMS = transform.Find("MissionCard_Shadow");
            if (legMS != null) legMS.gameObject.SetActive(false);
            Transform legC = transform.Find("ControlsCard");
            if (legC != null) legC.gameObject.SetActive(false);
            Transform legCS = transform.Find("ControlsCard_Shadow");
            if (legCS != null) legCS.gameObject.SetActive(false);

            StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake")
            });

            // Restyle MiniMapPanel cleanly in bottom-right (150x110 px Deep Slate Navy #16213E)
            Transform mmS = transform.Find("MiniMapPanel_Shadow");
            if (mmS is RectTransform mmSRt)
            {
                mmSRt.anchorMin = new Vector2(1f, 0f);
                mmSRt.anchorMax = new Vector2(1f, 0f);
                mmSRt.pivot = new Vector2(1f, 0f);
                mmSRt.anchoredPosition = new Vector2(-16f, 12f);
                mmSRt.sizeDelta = new Vector2(150f, 110f);
            }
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
                mmTr.GetComponent<Level7MiniMapController>()?.BuildRoadsGraphic();
            }

            if (Level7FocusManager.Instance != null)
            {
                Level7FocusManager.Instance.FocusChanged += UpdateFocusDisplay;
                Level7FocusManager.Instance.SafetyChanged += UpdateSafetyDisplay;
                Level7FocusManager.Instance.ScoreChanged += UpdateScoreDisplay;
                Level7FocusManager.Instance.FeedbackTriggered += ShowFeedback;

                UpdateFocusDisplay(Level7FocusManager.Instance.Focus);
                UpdateSafetyDisplay(Level7FocusManager.Instance.SafetyScore);
                UpdateScoreDisplay(Level7FocusManager.Instance.Score);
            }

            Level7SafeStopZone.AnySafeStopChanged += OnSafeStopChanged;

            Transform scoreFocusTr = transform.Find("ScoreFocusCard");
            if (scoreFocusTr != null) StickerHUDHelper.RestyleCardNavy(scoreFocusTr.gameObject, ThemeColors.LightLavenderBorder);
            StickerHUDHelper.ScrubYellowBoxes(transform);
            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);
        }

        private GameObject pauseModalInstance;

        private void Update()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool escDown = (kb != null && kb.escapeKey.wasPressedThisFrame);
            if (!escDown)
            {
                try { if (Input.GetKeyDown(KeyCode.Escape)) escDown = true; } catch { }
            }
            if (escDown)
            {
                TogglePause();
            }
        }

        public void TogglePause()
        {
            if (TrafficTown2D.Core.GameManager.Instance != null &&
                TrafficTown2D.Core.GameManager.Instance.CurrentState == TrafficTown2D.Core.GameState.Paused)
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
            TrafficTown2D.Core.GameManager.Instance?.SetState(TrafficTown2D.Core.GameState.Paused);
            if (pauseModalInstance == null)
            {
                pauseModalInstance = StickerHUDHelper.CreatePauseModal(
                    transform.parent ?? transform,
                    ResumeGame,
                    RestartGame,
                    BackToMenu
                );
            }
            if (pauseModalInstance != null)
            {
                pauseModalInstance.SetActive(true);
                pauseModalInstance.transform.SetAsLastSibling();
            }
        }

        public void ResumeGame()
        {
            Time.timeScale = 1f;
            TrafficTown2D.Core.GameManager.Instance?.SetState(TrafficTown2D.Core.GameState.Playing);
            if (pauseModalInstance != null) pauseModalInstance.SetActive(false);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            if (pauseModalInstance != null) pauseModalInstance.SetActive(false);
            TrafficTown2D.Core.SceneLoader.LoadSceneSafe("Level7");
        }

        public void BackToMenu()
        {
            Time.timeScale = 1f;
            if (pauseModalInstance != null) pauseModalInstance.SetActive(false);
            TrafficTown2D.Core.SceneLoader.LoadSceneSafe(TrafficTown2D.Core.SceneLoader.MainMenuSceneName);
        }

        private void OnDestroy()
        {
            if (Level7FocusManager.Instance != null)
            {
                Level7FocusManager.Instance.FocusChanged -= UpdateFocusDisplay;
                Level7FocusManager.Instance.SafetyChanged -= UpdateSafetyDisplay;
                Level7FocusManager.Instance.ScoreChanged -= UpdateScoreDisplay;
                Level7FocusManager.Instance.FeedbackTriggered -= ShowFeedback;
            }

            Level7SafeStopZone.AnySafeStopChanged -= OnSafeStopChanged;
        }

        public void SetMission(int index, int totalMissions, string title, string[] objectives, int[] goalStatuses)
        {
            currentMissionIndex = index;
            totalMissionsCount = totalMissions;
            currentMissionTitle = title;
            currentSubObjectives = objectives;
            currentSubStatuses = goalStatuses;
            currentMissionObjective = (objectives != null && objectives.Length > 0) ? objectives[0] : "";
            currentGoalStatus = (goalStatuses != null && goalStatuses.Length > 0) ? goalStatuses[0] : 0;

            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {index} / {totalMissions}",
                title,
                objectives,
                goalStatuses
            );

            if (missionNumberText != null) missionNumberText.text = $"MISSION {index} / {totalMissions}";
            if (missionTitleText != null) missionTitleText.text = title.ToUpper();
            if (missionObjectiveText != null) missionObjectiveText.text = currentMissionObjective;
        }

        public void SetMission(int index, int totalMissions, string title, string objective, int goalStatus = 0)
        {
            SetMission(index, totalMissions, title, new string[] { objective }, new int[] { goalStatus });
        }

        public void SetMissionSubGoalStatus(int goalIndex, int status)
        {
            if (currentSubStatuses != null && goalIndex >= 0 && goalIndex < currentSubStatuses.Length)
            {
                currentSubStatuses[goalIndex] = status;
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    $"MISSION {currentMissionIndex} / {totalMissionsCount}",
                    currentMissionTitle,
                    currentSubObjectives,
                    currentSubStatuses
                );
            }
        }

        public void SetMissionGoalStatus(int status)
        {
            currentGoalStatus = status;
            if (currentSubObjectives != null && currentSubObjectives.Length > 1)
            {
                if (currentSubStatuses != null && currentSubStatuses.Length > 0)
                {
                    for (int i = 0; i < currentSubStatuses.Length; i++) currentSubStatuses[i] = status;
                }
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    $"MISSION {currentMissionIndex} / {totalMissionsCount}",
                    currentMissionTitle,
                    currentSubObjectives,
                    currentSubStatuses
                );
            }
            else
            {
                StickerHUDHelper.EnsureMissionCard(
                    transform,
                    $"MISSION {currentMissionIndex} / {totalMissionsCount}",
                    currentMissionTitle,
                    new string[] { currentMissionObjective },
                    new int[] { currentGoalStatus }
                );
            }
        }

        public void ShowFeedback(string message, bool isPositive)
        {
            if (feedbackBanner == null || feedbackText == null || string.IsNullOrEmpty(message)) return;

            FeedbackBannerQueue q = FeedbackBannerQueue.Attach(feedbackBanner);
            q.Enqueue(message, !isPositive, (msg, warn) =>
            {
                bool pos = !warn;
                feedbackText.text = msg;
                feedbackText.color = pos ? ThemeColors.LightTextPositive : ThemeColors.LightTextDanger;
                if (feedbackBg != null) feedbackBg.color = pos ? ThemeColors.LightMint : ThemeColors.LightCoral;
                StickerAssetFactory.ApplyPillOutline(feedbackBanner, pos ? ThemeColors.Emerald : ThemeColors.Crimson);
            });
        }

        private IEnumerator FeedbackRoutine(string message, bool isPositive)
        {
            feedbackBanner.SetActive(true);
            feedbackText.text = message;
            feedbackText.color = isPositive ? ThemeColors.LightTextPositive : ThemeColors.LightTextDanger;
            if (feedbackBg != null) feedbackBg.color = isPositive ? ThemeColors.LightMint : ThemeColors.LightCoral;
            StickerAssetFactory.ApplyPillOutline(feedbackBanner, isPositive ? ThemeColors.Emerald : ThemeColors.Crimson);

            yield return new WaitForSeconds(3.5f);

            feedbackBanner.SetActive(false);
            activeFeedbackRoutine = null;
        }

        private void OnSafeStopChanged(bool isSafe, string zoneName)
        {
            if (safeStopBanner != null) safeStopBanner.SetActive(false);
            if (isSafe)
            {
                ShowFeedback("[SAFE BAY] Safe to check phone — Vehicle stopped in bay", true);
            }
        }

        public void ShowCompletionModal(int score, float safety, float focus, int ignored, int unsafeCount, int safeStops, int completedMissions = 5, int totalMissions = 5)
        {
            if (safeStopBanner != null) safeStopBanner.SetActive(false);
            if (feedbackBanner != null) feedbackBanner.SetActive(false);
            if (distractionUI != null) distractionUI.HideDistraction();

            if (completionModal == null)
            {
                completionModal = FindAnyObjectByType<Level7CompletionModal>(FindObjectsInactive.Include);
            }

            if (completionModal != null)
            {
                completionModal.Show(score, safety, focus, ignored, unsafeCount, safeStops, completedMissions, totalMissions);
            }
            else
            {
                Debug.LogError("[Level7UIController] CompletionModal not found!");
            }
        }

        public void UpdateCounters(int ignored, int unsafeCount)
        {
            if (ignoredCountText != null) ignoredCountText.text = ignored.ToString();
            if (unsafeCountText != null) unsafeCountText.text = unsafeCount.ToString();
        }

        private void UpdateScoreDisplay(int score)
        {
            if (scoreText != null) scoreText.text = $"SCORE: {score}";
            if (Level7FocusManager.Instance != null)
            {
                UpdateCounters(Level7FocusManager.Instance.DistractionsIgnored, Level7FocusManager.Instance.UnsafeInteractions);
            }
        }

        private void UpdateSafetyDisplay(float safety)
        {
            if (safetyText != null) safetyText.text = $"SAFETY: {Mathf.RoundToInt(safety)}%";
        }

        private void UpdateFocusDisplay(float focus)
        {
            if (focusText != null) focusText.text = $"FOCUS: {Mathf.RoundToInt(focus)}%";
            if (focusMeterFill != null)
            {
                float fill = Mathf.Clamp01(focus / 100f);
                focusMeterFill.fillAmount = fill;
                if (fill > 0.6f) focusMeterFill.color = focusHighColor;
                else if (fill > 0.3f) focusMeterFill.color = focusMidColor;
                else focusMeterFill.color = focusLowColor;
            }
        }

        private GameObject failModalInstance;

        public void ShowFailModal(string reason)
        {
            Time.timeScale = 0f;
            if (safeStopBanner != null) safeStopBanner.SetActive(false);
            if (feedbackBanner != null) feedbackBanner.SetActive(false);
            if (distractionUI != null) distractionUI.HideDistraction();

            if (failModalInstance != null) Destroy(failModalInstance);
            Transform parentCanvas = transform.parent != null ? transform.parent : transform;
            failModalInstance = StickerHUDHelper.CreateFailModal(
                parentCanvas,
                string.IsNullOrEmpty(reason) ? "Distracted driving violation! Keep your eyes on the road and pull over to use your device." : reason,
                () => {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                },
                () => {
                    Time.timeScale = 1f;
                    SceneManager.LoadScene("MainMenu");
                }
            );
            failModalInstance.SetActive(true);
            failModalInstance.transform.SetAsLastSibling();
        }
    }
}
