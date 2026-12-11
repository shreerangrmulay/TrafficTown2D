using TrafficTown2D.UI;

using System;

using System.Collections;

using UnityEngine;

using UnityEngine.UI;

using UnityEngine.SceneManagement;

using TMPro;

using TrafficTown2D.Core;



namespace TrafficTown2D.Level9

{

    /// <summary>

    /// UI Controller for Level 9 — ROUNDABOUT RULES.

    /// Manages Mission HUD, Score/Safety telemetry, Roundabout Status Pill,

    /// Feedback Banners, and Level Completion Modal.

    /// </summary>

    public class Level9UIController : MonoBehaviour

    {

        [Header("Mission Card")]

        [SerializeField] private TMP_Text missionBadge;

        [SerializeField] private TMP_Text missionTitle;

        [SerializeField] private TMP_Text missionObjective;

        [SerializeField] private TMP_Text missionChecklistText;



        [Header("Score & Telemetry Card")]

        [SerializeField] private TMP_Text scoreText;

        [SerializeField] private TMP_Text safetyText;

        [SerializeField] private TMP_Text statsText;

        [SerializeField] private Image safetyBarFill;



        [Header("Roundabout Status Pill")]

        [SerializeField] private GameObject statusPillRoot;

        [SerializeField] private Image statusPillBg;

        [SerializeField] private TMP_Text statusTitleText;

        [SerializeField] private TMP_Text statusReasonText;



        [Header("Controls Card")]

        [SerializeField] private GameObject controlsCard;



        [Header("Feedback Banner")]

        [SerializeField] private GameObject feedbackBanner;

        [SerializeField] private CanvasGroup feedbackGroup;

        [SerializeField] private TMP_Text feedbackText;



        [Header("Completion Modal")]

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



        private Coroutine feedbackRoutine;

        private int currentMissionNumber = 1;

        private int totalMissionsCount = 5;

        private string currentMissionTitle = "ROUNDABOUT BASICS";

        private string currentMissionObjective = "Approach Roundabout 1, slow down (< 25 km/h), yield to circulating traffic, and take 1st exit East.";

        private int currentGoalStatus = 0;



        private readonly Color safeGreen = ThemeColors.LightMint;

        private readonly Color cautionAmber = ThemeColors.LightButter;

        private readonly Color dangerRed = ThemeColors.LightCoral;

        private readonly Color infoBlue = ThemeColors.LightSkyMist;



        private void Awake()

        {

            BindButtons();



            if (completionModal != null)

                completionModal.SetActive(false);



            if (feedbackGroup != null)

                feedbackGroup.alpha = 0f;

        }



        private void Start()
        {
            BindButtons();

            StickerHUDHelper.EnsureScoreAndMeterCard(transform, 100, 1f);
            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);
            if (statsText != null) statsText.gameObject.SetActive(false);

            Transform legCtrl = transform.Find("ControlsCard");
            if (legCtrl != null) legCtrl.gameObject.SetActive(false);
            Transform legCtrlS = transform.Find("ControlsCard_Shadow");
            if (legCtrlS != null) legCtrlS.gameObject.SetActive(false);

            StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("Q / E", "Signal")
            });

            if (statusPillRoot != null)
            {
                RectTransform prt = statusPillRoot.GetComponent<RectTransform>();
                if (prt != null)
                {
                    prt.anchorMin = new Vector2(0.5f, 1f);
                    prt.anchorMax = new Vector2(0.5f, 1f);
                    prt.pivot = new Vector2(0.5f, 1f);
                    prt.anchoredPosition = new Vector2(0f, -16f);
                    prt.sizeDelta = new Vector2(320f, 44f);
                }
            }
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

            UpdateMissionInfo(currentMissionNumber, totalMissionsCount, currentMissionTitle, currentMissionObjective, currentGoalStatus);
            StickerHUDHelper.ScrubYellowBoxes(transform);
        }



        private void TogglePause()

        {

            Time.timeScale = Time.timeScale > 0.01f ? 0f : 1f;

        }



        public void BindButtons()

        {

            if (replayButton != null)

            {

                replayButton.onClick.RemoveListener(OnReplayClicked);

                replayButton.onClick.AddListener(OnReplayClicked);

            }



            if (nextLevelButton != null)

            {

                nextLevelButton.onClick.RemoveListener(OnNextLevelClicked);

                nextLevelButton.onClick.AddListener(OnNextLevelClicked);

            }



            if (menuButton != null)

            {

                menuButton.onClick.RemoveListener(OnMenuClicked);

                menuButton.onClick.AddListener(OnMenuClicked);

            }

        }



        public void UpdateMissionInfo(int current, int total, string title, string objective, int goalStatus = 0)

        {

            currentMissionNumber = current;

            totalMissionsCount = total;

            currentMissionTitle = title;

            currentMissionObjective = objective;

            currentGoalStatus = goalStatus;



            StickerHUDHelper.EnsureMissionCard(

                transform,

                $"MISSION {current} / {total}",

                title,

                new string[] { objective },

                new int[] { goalStatus }

            );



            if (missionBadge != null)

                missionBadge.text = $"MISSION {current} / {total}";



            if (missionTitle != null)

                missionTitle.text = title.ToUpper();



            if (missionObjective != null)

                missionObjective.text = objective;

        }



        public void SetMissionGoalStatus(int status)

        {

            currentGoalStatus = status;



            // Fetch mission details if somehow empty so card never renders blank

            if (string.IsNullOrEmpty(currentMissionTitle))

            {

                var mc = UnityEngine.Object.FindAnyObjectByType<RoundaboutMissionController>();

                if (mc != null && mc.CurrentMission != null)

                {

                    currentMissionTitle = mc.CurrentMission.title;

                    currentMissionObjective = mc.CurrentMission.objective;

                    currentMissionNumber = mc.CurrentMissionNumber;

                    totalMissionsCount = mc.TotalMissions;

                }

                else

                {

                    currentMissionTitle = "ROUNDABOUT BASICS";

                    currentMissionObjective = "Approach Roundabout 1, slow down (< 25 km/h), yield to circulating traffic, and take 1st exit East.";

                }

            }

            if (string.IsNullOrEmpty(currentMissionObjective))

            {

                currentMissionObjective = "Approach Roundabout 1, slow down (< 25 km/h), yield to circulating traffic, and take 1st exit East.";

            }



            StickerHUDHelper.EnsureMissionCard(

                transform,

                $"MISSION {currentMissionNumber} / {totalMissionsCount}",

                currentMissionTitle,

                new string[] { currentMissionObjective },

                new int[] { currentGoalStatus }

            );

        }



        public void UpdateChecklist(string text)

        {

            if (missionChecklistText != null)

                missionChecklistText.text = text;

        }



        public void UpdateScoreAndSafety(int score, int safetyPercent, int roundaboutsCleared, int safeYields)

        {

            float fill = Mathf.Clamp01(safetyPercent / 100f);

            StickerHUDHelper.EnsureScoreAndMeterCard(transform, score, fill);

            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);



            if (scoreText != null)

                scoreText.text = $"SCORE: {score}";



            if (safetyText != null)

                safetyText.text = $"SAFETY: {safetyPercent}%";



            if (safetyBarFill != null)

            {

                safetyBarFill.fillAmount = fill;

                safetyBarFill.color = safetyPercent > 70 ? ThemeColors.Emerald : (safetyPercent > 40 ? ThemeColors.Amber : ThemeColors.Crimson);

            }



            if (statsText != null)
            {
                statsText.text = $"Roundabouts: {roundaboutsCleared}/3  |  Safe Yields: {safeYields}";
                statsText.gameObject.SetActive(false);
            }

        }



        public void UpdateStatusPill(RoundaboutPillStatus status, string message)

        {

            if (statusPillRoot == null) return;



            switch (status)

            {

                case RoundaboutPillStatus.Clear:

                    if (statusPillBg != null) statusPillBg.color = safeGreen;

                    if (statusTitleText != null) statusTitleText.text = "[ROAD CLEAR]";

                    break;



                case RoundaboutPillStatus.SlowDownApproach:

                    if (statusPillBg != null) statusPillBg.color = cautionAmber;

                    if (statusTitleText != null) statusTitleText.text = "[REDUCE SPEED]";

                    break;



                case RoundaboutPillStatus.GiveWayTraffic:

                    if (statusPillBg != null) statusPillBg.color = cautionAmber;

                    if (statusTitleText != null) statusTitleText.text = "[GIVE WAY TO RIGHT]";

                    break;



                case RoundaboutPillStatus.SafeGapMerge:

                    if (statusPillBg != null) statusPillBg.color = safeGreen;

                    if (statusTitleText != null) statusTitleText.text = "[SAFE GAP — MERGE NOW]";

                    break;



                case RoundaboutPillStatus.WrongWay:

                    if (statusPillBg != null) statusPillBg.color = dangerRed;

                    if (statusTitleText != null) statusTitleText.text = "[WRONG WAY! CIRCULATE CLOCKWISE]";

                    break;



                case RoundaboutPillStatus.IndicateExit:

                    if (statusPillBg != null) statusPillBg.color = infoBlue;

                    if (statusTitleText != null) statusTitleText.text = "[INDICATE BEFORE EXIT]";

                    break;



                case RoundaboutPillStatus.YieldPedestrian:

                    if (statusPillBg != null) statusPillBg.color = cautionAmber;

                    if (statusTitleText != null) statusTitleText.text = "[YIELD TO PEDESTRIAN]";

                    break;

            }



            Color pillTextCol = ThemeColors.LightTextInk;
            Color pillOutlineCol = ThemeColors.SkyBlue;
            if (status == RoundaboutPillStatus.Clear || status == RoundaboutPillStatus.SafeGapMerge)
            {
                pillTextCol = ThemeColors.LightTextPositive;
                pillOutlineCol = ThemeColors.Emerald;
            }
            else if (status == RoundaboutPillStatus.WrongWay)
            {
                pillTextCol = ThemeColors.LightTextDanger;
                pillOutlineCol = ThemeColors.Crimson;
            }
            else if (status != RoundaboutPillStatus.IndicateExit)
            {
                pillTextCol = ThemeColors.LightTextWarning;
                pillOutlineCol = ThemeColors.Amber;
            }
            if (statusPillBg != null) StickerAssetFactory.ApplyPillOutline(statusPillBg.gameObject, pillOutlineCol);
            if (statusTitleText != null) statusTitleText.color = pillTextCol;
            if (statusReasonText != null)
            {
                statusReasonText.color = pillTextCol;
                statusReasonText.text = message;
            }

        }



        public void ShowFeedback(string text, bool isWarning = false)
        {
            if (feedbackBanner == null || string.IsNullOrEmpty(text)) return;

            FeedbackBannerQueue q = FeedbackBannerQueue.Attach(feedbackBanner, feedbackGroup);
            q.Enqueue(text, isWarning, (msg, warn) =>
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



        private IEnumerator AnimateFeedbackBanner()

        {

            if (feedbackGroup == null) yield break;



            feedbackBanner.SetActive(true);

            float elapsed = 0f;

            while (elapsed < 0.2f)

            {

                elapsed += Time.unscaledDeltaTime;

                feedbackGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / 0.2f);

                yield return null;

            }

            feedbackGroup.alpha = 1f;



            yield return new WaitForSecondsRealtime(2.5f);



            elapsed = 0f;

            while (elapsed < 0.3f)

            {

                elapsed += Time.unscaledDeltaTime;

                feedbackGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / 0.3f);

                yield return null;

            }

            feedbackGroup.alpha = 0f;

        }



        public void ShowCompletionModal(int finalScore, int safetyPercent, int roundaboutsCleared, int safeYields, int completedMissions = 5, int totalMissions = 5)

        {

            Time.timeScale = 0f;

            if (completionModal != null) completionModal.SetActive(false);



            int requiredMissions = totalMissions;

            bool canAdvance = completedMissions >= requiredMissions;



            int stars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedMissions, totalMissions);
            if (stars >= 1)
            {
                TrafficTown2D.Gameplay.LevelProgressManager.SaveLevelStars(9, stars, finalScore);
            }
            canAdvance = stars >= 2;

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

                if (stars > PlayerPrefs.GetInt("Level_9_Stars", 0)) PlayerPrefs.SetInt("Level_9_Stars", stars);

                if (finalScore > PlayerPrefs.GetInt("Level_9_Score", 0)) PlayerPrefs.SetInt("Level_9_Score", finalScore);

                PlayerPrefs.SetInt("Level_9_Completed", 1);

                PlayerPrefs.SetInt("Level9_Completed", 1);

                PlayerPrefs.SetInt("Level10_Unlocked", 1);

                PlayerPrefs.SetInt("LastCompletedLevel", 9);

                PlayerPrefs.Save();

            }



            GameObject winModal = StickerHUDHelper.CreateWinModal(

                transform.parent ?? transform,

                finalScore,

                stars,

                completedMissions,

                totalMissions,

                OnNextLevelClicked,

                OnReplayClicked,

                OnMenuClicked

            );

            winModal.SetActive(true);

            winModal.transform.SetAsLastSibling();

        }



        private IEnumerator FadeInModal(CanvasGroup group)

        {

            group.alpha = 0f;

            float elapsed = 0f;

            while (elapsed < 0.3f)

            {

                elapsed += Time.unscaledDeltaTime;

                group.alpha = Mathf.Lerp(0f, 1f, elapsed / 0.3f);

                yield return null;

            }

            group.alpha = 1f;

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

        private void OnReplayClicked()
        {
            Time.timeScale = 1f;
            SceneLoader sl = SceneLoader.Instance ?? FindAnyObjectByType<SceneLoader>();
            if (sl != null) sl.LoadLevelByNumber(9);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void OnNextLevelClicked()
        {
            SceneLoader.LoadSceneSafe(SceneLoader.TenthLevelSceneName);
        }

        private void OnMenuClicked()
        {
            SceneLoader.LoadSceneSafe(SceneLoader.MainMenuSceneName);
        }

    }

}

