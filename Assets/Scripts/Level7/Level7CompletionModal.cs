using TrafficTown2D.UI;
using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrafficTown2D.Core;
using UnityEngine.SceneManagement;

namespace TrafficTown2D.Level7
{
    public class Level7CompletionModal : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text starsText;
        [SerializeField] private TMP_Text scoreValueText;
        [SerializeField] private TMP_Text safetyValueText;
        [SerializeField] private TMP_Text focusValueText;
        [SerializeField] private TMP_Text ignoredValueText;
        [SerializeField] private TMP_Text unsafeValueText;
        [SerializeField] private TMP_Text safeStopsValueText;
        [SerializeField] private TMP_Text educationalText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button mainMenuButton;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            Transform modalCard = transform.Find("ModalCard");
            if (modalCard != null) StickerHUDHelper.RestyleCardNavy(modalCard.gameObject, ThemeColors.MenuRoseOutline);
            StickerHUDHelper.ScrubYellowBoxes(transform);
            WireButtons();
            gameObject.SetActive(false);
        }

        public void WireButtons()
        {
            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.RemoveAllListeners();
                nextLevelButton.onClick.AddListener(OnNextLevelClicked);
            }
            if (playAgainButton != null)
            {
                playAgainButton.onClick.RemoveAllListeners();
                playAgainButton.onClick.AddListener(PlayAgain);
            }
            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(BackToMainMenu);
            }
        }

        public void OnNextLevelClicked()
        {
            Time.timeScale = 1f;
            SceneLoader sl = SceneLoader.Instance ?? UnityEngine.Object.FindAnyObjectByType<SceneLoader>();
            if (sl != null) sl.LoadLevelByNumber(8);
            else SceneManager.LoadScene(SceneLoader.EighthLevelSceneName);
        }

        public void Show(int score, float safety, float focus, int ignored, int unsafeCount, int safeStops, int completedMissions = 5, int totalMissions = 5)
        {
            Time.timeScale = 0f;
            int stars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedMissions, totalMissions);
            if (stars >= 1)
            {
                TrafficTown2D.Gameplay.LevelProgressManager.SaveLevelStars(7, stars, score);
            }
            bool canAdvance = stars >= 2;

            if (!canAdvance)
            {
                GameObject failModal = StickerHUDHelper.CreateFailModal(
                    transform.parent ?? transform,
                    TrafficTown2D.Gameplay.LevelProgressManager.BuildFailSummaryMessage(stars, completedMissions, totalMissions),
                    PlayAgain,
                    BackToMainMenu
                );
                failModal.SetActive(true);
                failModal.transform.SetAsLastSibling();
                return;
            }

            if (canAdvance)
            {
                if (stars > PlayerPrefs.GetInt("Level_7_Stars", 0)) PlayerPrefs.SetInt("Level_7_Stars", stars);
                if (score > PlayerPrefs.GetInt("Level_7_Score", 0)) PlayerPrefs.SetInt("Level_7_Score", score);
                PlayerPrefs.SetInt("Level_7_Completed", 1);
                PlayerPrefs.SetInt("Level7_Completed", 1);
                PlayerPrefs.SetInt("Level8_Unlocked", 1);
                PlayerPrefs.SetInt("LastCompletedLevel", 7);
                PlayerPrefs.Save();
            }

            GameObject winModal = StickerHUDHelper.CreateWinModal(
                transform.parent ?? transform,
                score,
                stars,
                completedMissions,
                totalMissions,
                () => {
                    Time.timeScale = 1f;
                    SceneLoader sl = SceneLoader.Instance ?? UnityEngine.Object.FindAnyObjectByType<SceneLoader>();
                    if (sl != null) sl.LoadLevelByNumber(8);
                    else SceneManager.LoadScene(SceneLoader.EighthLevelSceneName);
                },
                PlayAgain,
                BackToMainMenu
            );
            winModal.SetActive(true);
            winModal.transform.SetAsLastSibling();

            Debug.Log($"[Level7CompletionModal] Show called -- Score: {score}, Safety: {safety}%, Focus: {focus}%");
        }

        public void PlayAgain()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Level7");
        }

        public void BackToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
