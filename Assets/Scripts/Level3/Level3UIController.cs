using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using TrafficTown2D.Core;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level3
{
    public class Level3UIController : MonoBehaviour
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

        [Header("Feedback Banner (Bottom-Center)")]
        [SerializeField] private GameObject feedbackBanner;
        [SerializeField] private CanvasGroup feedbackGroup;
        [SerializeField] private TMP_Text feedbackIconText;
        [SerializeField] private TMP_Text feedbackMessageText;

        [Header("Distraction Modal")]
        [SerializeField] private GameObject distractionModal;
        [SerializeField] private Button ignoreButton;
        [SerializeField] private Button openButton;

        [Header("Completion Screen")]
        [SerializeField] private GameObject completionPanel;
        [SerializeField] private CanvasGroup completionGroup;
        [SerializeField] private TMP_Text completionTitleText;
        [SerializeField] private TMP_Text completionSubtitleText;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text safetyScoreText;
        [SerializeField] private TMP_Text safeActionsText;
        [SerializeField] private TMP_Text violationsText;
        [SerializeField] private TMP_Text missionsCompletedText;
        [SerializeField] private TMP_Text starRatingText;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button backToMenuButton;

        [Header("Dependencies")]
        [SerializeField] private Level3PlayerCar playerCar;

        private Coroutine feedbackRoutine;
        private Action<bool> distractionCallback;

        private void Awake()
        {
            StickerHUDHelper.HideLegacyHUD(transform);
            if (completionPanel != null) completionPanel.SetActive(false);
            if (distractionModal != null) distractionModal.SetActive(false);
            if (feedbackBanner != null) feedbackBanner.SetActive(false);

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(OnRetryClicked);
            }
            if (backToMenuButton != null)
            {
                backToMenuButton.onClick.AddListener(OnBackToMenuClicked);
            }

            if (ignoreButton != null)
            {
                ignoreButton.onClick.AddListener(() => OnDistractionButtonPressed(true));
            }
            if (openButton != null)
            {
                openButton.onClick.AddListener(() => OnDistractionButtonPressed(false));
            }
        }

        private void Start()
        {
            StickerHUDHelper.HideLegacyHUD(transform);
            EnsureStickerHUD();
            if (playerCar != null)
            {
                playerCar.SpeedChanged += OnPlayerSpeedChanged;
            }
        }
        private GameObject pauseModalInstance;
        private int currentMissionNum = 1;
        private int totalMissionsNum = 5;
        private string currentTitle = "SCHOOL ZONE";
        private string currentObjective = "Control your speed (20 km/h)";
        private int currentGoalStatus = 0;

        private void EnsureStickerHUD()
        {
            StickerHUDHelper.HideLegacyHUD(transform);
            if (completionPanel != null) completionPanel.SetActive(false);

            StickerHUDHelper.EnsureMissionCard(
                transform,
                "MISSION 1 / 5",
                "SCHOOL ZONE",
                new string[] { "Control your speed (20 km/h)", "Stop for crossing pedestrians" },
                new bool[] { false, false }
            );

            StickerHUDHelper.EnsureScoreAndMeterCard(transform, 100, 1f);
            StickerHUDHelper.EnsurePauseButton(transform, TogglePause);
            StickerHUDHelper.EnsureSpeedometerCard(transform, 0, 40);
            LevelIntroController.Ensure(transform);
            StickerHUDHelper.EnsureKeyCapHints(transform, new (string, string)[]
            {
                ("W / S", "Drive"),
                ("A / D", "Steer"),
                ("SPACE", "Brake"),
                ("Q / E", "Signal")
            });
            RestyleFeedbackBanner(false);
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
        }

        private void OnPlayerSpeedChanged(float currentKmh, float limitKmh)
        {
            int spd = Mathf.RoundToInt(currentKmh);
            int lim = Mathf.RoundToInt(limitKmh);
            StickerHUDHelper.EnsureSpeedometerCard(transform, spd, lim);

            if (currentSpeedText != null)
            {
                currentSpeedText.text = $"{spd} <size=14>km/h</size>";
                currentSpeedText.color = currentKmh > (limitKmh + 2f) ? ThemeColors.Crimson : ThemeColors.LightTextInk;
            }

            if (speedLimitText != null)
            {
                speedLimitText.text = $"LIMIT: {lim}";
            }

            if (speedometerBadge != null)
            {
                speedometerBadge.color = currentKmh > (limitKmh + 2f) ? ThemeColors.LightCoral : ThemeColors.LightPrimaryLavender;
            }
        }

        public void UpdateMissionDisplay(int missionNumber, int totalMissions, string title, string objective, int goalStatus = 0)
        {
            currentMissionNum = missionNumber;
            totalMissionsNum = totalMissions;
            currentTitle = title;
            currentObjective = objective;
            currentGoalStatus = goalStatus;

            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {missionNumber} / {totalMissions}",
                title,
                new string[] { objective },
                new int[] { goalStatus }
            );

            if (missionBadgeText != null) missionBadgeText.text = $"MISSION {missionNumber} / {totalMissions}";
            if (missionTitleText != null) missionTitleText.text = title;
            if (missionObjectiveText != null) missionObjectiveText.text = objective;
        }

        public void SetMissionGoalStatus(int status)
        {
            currentGoalStatus = status;
            StickerHUDHelper.EnsureMissionCard(
                transform,
                $"MISSION {currentMissionNum} / {totalMissionsNum}",
                currentTitle,
                new string[] { currentObjective },
                new int[] { currentGoalStatus }
            );
        }

        public void UpdateScoreAndSafety(int score, int safety)
        {
            float fill = Mathf.Clamp01(safety / 100f);
            StickerHUDHelper.EnsureScoreAndMeterCard(transform, score, fill);

            if (scoreValueText != null) scoreValueText.text = $"{score}";
            if (safetyValueText != null) safetyValueText.text = $"{safety}%";
            if (safetyMeterFill != null)
            {
                safetyMeterFill.fillAmount = fill;
                safetyMeterFill.color = fill >= 0.70f ? ThemeColors.GoGreen : fill >= 0.40f ? ThemeColors.Amber : ThemeColors.StopRed;
            }
        }

        public void ShowFeedback(string message, bool isWarning)
        {
            if (feedbackBanner == null || string.IsNullOrEmpty(message)) return;
            if (!gameObject.activeInHierarchy) gameObject.SetActive(true);
            if (!gameObject.activeInHierarchy) return;

            FeedbackBannerQueue q = FeedbackBannerQueue.Attach(feedbackBanner, feedbackGroup);
            q.Enqueue(message, isWarning, (msg, warn) =>
            {
                RestyleFeedbackBanner(warn);
                if (feedbackIconText != null)
                {
                    feedbackIconText.text = warn ? "!" : "OK";
                    feedbackIconText.color = warn ? ThemeColors.LightTextDanger : ThemeColors.LightTextPositive;
                }
                if (feedbackMessageText != null) feedbackMessageText.text = msg;
            });
        }

        private IEnumerator ShowFeedbackRoutine(string message, bool isWarning)
        {
            feedbackBanner.SetActive(true);
            RestyleFeedbackBanner(isWarning);

            if (feedbackIconText != null)
            {
                // Note: using ASCII-safe characters to avoid TMP missing glyph warnings
                feedbackIconText.text = isWarning ? "!" : "OK";
                feedbackIconText.color = isWarning ? ThemeColors.LightTextDanger : ThemeColors.LightTextPositive;
            }

            if (feedbackMessageText != null)
            {
                feedbackMessageText.text = message;
            }

            // Fade in
            if (feedbackGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < 0.15f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    feedbackGroup.alpha = Mathf.Clamp01(elapsed / 0.15f);
                    yield return null;
                }
                feedbackGroup.alpha = 1f;
            }

            yield return new WaitForSeconds(2.2f);

            // Fade out
            if (feedbackGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < 0.2f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    feedbackGroup.alpha = 1f - Mathf.Clamp01(elapsed / 0.2f);
                    yield return null;
                }
                feedbackGroup.alpha = 0f;
            }

            feedbackBanner.SetActive(false);
            feedbackRoutine = null;
        }

        private void RestyleFeedbackBanner(bool isWarning)
        {
            if (feedbackBanner == null) return;
            RectTransform rt = feedbackBanner.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -16f);
                rt.sizeDelta = new Vector2(460f, 44f);
            }

            Image img = feedbackBanner.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = StickerAssetFactory.GetPill();
                img.type = Image.Type.Sliced;
                img.color = isWarning ? ThemeColors.LightCoral : ThemeColors.LightMint;
                img.raycastTarget = false;
                StickerAssetFactory.ApplyPillOutline(feedbackBanner, isWarning ? ThemeColors.Crimson : ThemeColors.Emerald);
            }

            if (feedbackMessageText != null)
            {
                feedbackMessageText.color = isWarning ? ThemeColors.LightTextDanger : ThemeColors.LightTextPositive;
                feedbackMessageText.fontSize = 14f;
                feedbackMessageText.fontStyle = FontStyles.Bold;
                feedbackMessageText.raycastTarget = false;
            }

            if (feedbackIconText != null)
            {
                feedbackIconText.color = isWarning ? ThemeColors.LightTextDanger : ThemeColors.LightTextPositive;
                feedbackIconText.raycastTarget = false;
            }
        }

        public void ShowDistractionPopup(Action<bool> callback)
        {
            distractionCallback = callback;
            RestyleDistractionModal();
            if (distractionModal != null)
            {
                distractionModal.SetActive(true);
                distractionModal.transform.SetAsLastSibling();
            }
            Time.timeScale = 0f;
        }

        private void OnDistractionButtonPressed(bool choseIgnore)
        {
            Time.timeScale = 1f;
            if (distractionModal != null)
            {
                distractionModal.SetActive(false);
            }

            distractionCallback?.Invoke(choseIgnore);
            distractionCallback = null;
        }

        private void RestyleDistractionModal()
        {
            if (distractionModal == null)
            {
                distractionModal = transform.Find("DistractionModal")?.gameObject ?? GameObject.Find("DistractionModal");
            }
            if (distractionModal == null) return;

            // 1. Full-screen light pastel backdrop
            StickerHUDHelper.SetFullScreen(distractionModal.GetComponent<RectTransform>());
            Image bg = distractionModal.GetComponent<Image>() ?? distractionModal.AddComponent<Image>();
            bg.sprite = null;
            bg.color = ThemeColors.LightModalBackdrop;
            bg.raycastTarget = true;

            // 2. Find and activate Card
            Transform cardT = distractionModal.transform.Find("ModalCard") ?? 
                              distractionModal.transform.Find("Card");
            if (cardT == null) cardT = distractionModal.transform;

            cardT.gameObject.SetActive(true);

            // Re-enable all graphics that might have been disabled
            Graphic[] allG = cardT.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < allG.Length; i++)
            {
                if (allG[i] != null) allG[i].enabled = true;
            }

            // Remove any old dark shadow objects inside card
            for (int i = cardT.childCount - 1; i >= 0; i--)
            {
                Transform child = cardT.GetChild(i);
                if (child.name == "Shadow" || child.name.EndsWith("_Shadow"))
                {
                    child.gameObject.SetActive(false);
                    child.SetParent(null);
                    Destroy(child.gameObject);
                }
            }

            // 3. Style Card to Deep Slate Navy with Warm Gold border
            RectTransform cr = cardT.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f);
            cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = Vector2.zero;
            cr.sizeDelta = new Vector2(540f, 380f);

            Image cardImg = cardT.GetComponent<Image>() ?? cardT.gameObject.AddComponent<Image>();
            cardImg.sprite = StickerAssetFactory.GetCard();
            cardImg.color = ThemeColors.LightCardCream;
            cardImg.type = Image.Type.Sliced;
            cardImg.raycastTarget = true;
            StickerAssetFactory.ApplyCardOutline(cardT.gameObject, ThemeColors.MenuRoseOutline);

            Shadow cShadow = cardT.GetComponent<Shadow>() ?? cardT.gameObject.AddComponent<Shadow>();
            cShadow.effectColor = ThemeColors.LightCardShadow;
            cShadow.effectDistance = new Vector2(0f, -8f);

            // 4. Top Pill Badge: "IN-CAR NOTIFICATION" (Dedicated pill container + child text)
            Transform badgePill = cardT.Find("BadgePill");
            if (badgePill == null)
            {
                GameObject pillGo = new GameObject("BadgePill", typeof(RectTransform));
                pillGo.transform.SetParent(cardT, false);
                badgePill = pillGo.transform;
            }
            RectTransform br = badgePill.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0.5f, 1f);
            br.anchorMax = new Vector2(0.5f, 1f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = new Vector2(0f, -24f);
            br.sizeDelta = new Vector2(220f, 32f);

            Image bImg = badgePill.GetComponent<Image>();
            if (bImg == null) bImg = badgePill.gameObject.AddComponent<Image>();
            bImg.sprite = StickerAssetFactory.GetPill();
            bImg.color = ThemeColors.LightLavender;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(badgePill.gameObject, ThemeColors.LightLavenderBorder);

            Transform badgeTextT = cardT.Find("ModalBadge") ?? badgePill.Find("Text");
            if (badgeTextT != null)
            {
                badgeTextT.SetParent(badgePill, false);
            }
            else
            {
                GameObject textGo = new GameObject("Text", typeof(RectTransform));
                textGo.transform.SetParent(badgePill, false);
                badgeTextT = textGo.transform;
            }
            TMP_Text bTxt = badgeTextT.GetComponent<TMP_Text>();
            if (bTxt == null) bTxt = badgeTextT.gameObject.AddComponent<TextMeshProUGUI>();
            bTxt.text = "IN-CAR NOTIFICATION";
            bTxt.fontSize = 13.5f;
            bTxt.fontStyle = FontStyles.Bold;
            bTxt.color = ThemeColors.LightTextViolet;
            bTxt.alignment = TextAlignmentOptions.Center;
            bTxt.raycastTarget = false;
            StickerHUDHelper.SetFullScreen(bTxt.rectTransform);

            // 5. Title Text
            Transform titleT = cardT.Find("ModalTitle") ?? cardT.Find("Title");
            TMP_Text tTmp = titleT != null ? titleT.GetComponent<TMP_Text>() : null;
            if (tTmp != null)
            {
                tTmp.text = "Incoming Phone Alert!";
                tTmp.color = ThemeColors.LightTextInk;
                tTmp.fontStyle = FontStyles.Bold;
                tTmp.fontSize = 24f;
                tTmp.alignment = TextAlignmentOptions.Center;
                tTmp.raycastTarget = false;
                RectTransform tr = tTmp.rectTransform;
                tr.anchorMin = new Vector2(0.5f, 1f);
                tr.anchorMax = new Vector2(0.5f, 1f);
                tr.pivot = new Vector2(0.5f, 0.5f);
                tr.anchoredPosition = new Vector2(0f, -60f);
                tr.sizeDelta = new Vector2(480f, 32f);
            }

            // 6. Tip / Prompt Box
            Transform promptBox = cardT.Find("PromptBox");
            if (promptBox == null)
            {
                GameObject pObj = new GameObject("PromptBox", typeof(RectTransform));
                pObj.transform.SetParent(cardT, false);
                promptBox = pObj.transform;
            }
            RectTransform pr = promptBox.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0.5f, 1f);
            pr.anchorMax = new Vector2(0.5f, 1f);
            pr.pivot = new Vector2(0.5f, 1f);
            pr.anchoredPosition = new Vector2(0f, -86f);
            pr.sizeDelta = new Vector2(480f, 120f);

            Image prImg = promptBox.GetComponent<Image>() ?? promptBox.gameObject.AddComponent<Image>();
            prImg.sprite = StickerAssetFactory.GetCard();
            prImg.color = ThemeColors.LightSkyMist;
            prImg.type = Image.Type.Sliced;
            prImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(promptBox.gameObject, ThemeColors.SkyBlue);

            Transform promptT = cardT.Find("ModalPrompt") ?? cardT.Find("Prompt");
            TMP_Text pTmp = promptT != null ? promptT.GetComponent<TMP_Text>() : null;
            if (pTmp != null)
            {
                pTmp.transform.SetParent(promptBox, false);
                pTmp.text = "A new text message just arrived on your phone!\nWhat is the safest choice while driving on the road?";
                pTmp.color = ThemeColors.LightTextInk;
                pTmp.fontStyle = FontStyles.Bold;
                pTmp.fontSize = 16f;
                pTmp.lineSpacing = 1.15f;
                pTmp.alignment = TextAlignmentOptions.Center;
                pTmp.raycastTarget = false;
                RectTransform ptr = pTmp.rectTransform;
                ptr.anchorMin = Vector2.zero;
                ptr.anchorMax = Vector2.one;
                ptr.pivot = new Vector2(0.5f, 0.5f);
                ptr.anchoredPosition = Vector2.zero;
                ptr.sizeDelta = new Vector2(-28f, -20f);
            }

            // 7. Ignore Button (Safe choice: Pastel Mint button with Emerald outline)
            if (ignoreButton == null)
            {
                ignoreButton = cardT.Find("BtnIgnore")?.GetComponent<Button>() ?? cardT.Find("IgnoreButton")?.GetComponent<Button>();
            }
            if (ignoreButton != null)
            {
                ignoreButton.transform.SetParent(cardT, false);
                ignoreButton.transform.SetAsLastSibling();

                RectTransform ir = ignoreButton.GetComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.5f, 0f);
                ir.anchorMax = new Vector2(0.5f, 0f);
                ir.pivot = new Vector2(0.5f, 0f);
                ir.anchoredPosition = new Vector2(-120f, 26f);
                ir.sizeDelta = new Vector2(220f, 76f);

                Image iImg = ignoreButton.GetComponent<Image>() ?? ignoreButton.gameObject.AddComponent<Image>();
                iImg.sprite = StickerAssetFactory.GetButtonPrimary();
                iImg.color = ThemeColors.LightMint;
                iImg.type = Image.Type.Sliced;
                iImg.raycastTarget = true;
                StickerAssetFactory.ApplyButtonOutline(ignoreButton.gameObject, ThemeColors.Emerald, true);

                Shadow iShadow = ignoreButton.GetComponent<Shadow>() ?? ignoreButton.gameObject.AddComponent<Shadow>();
                iShadow.effectColor = ThemeColors.LightCardShadow;
                iShadow.effectDistance = new Vector2(0f, -5f);

                TMP_Text iTmp = ignoreButton.GetComponentInChildren<TMP_Text>();
                if (iTmp != null)
                {
                    iTmp.text = "IGNORE MESSAGE\n<size=12><color=#047857><b>(+30 Safe Action)</b></color></size>";
                    iTmp.color = ThemeColors.LightTextPositive;
                    iTmp.fontSize = 15f;
                    iTmp.fontStyle = FontStyles.Bold;
                    iTmp.alignment = TextAlignmentOptions.Center;
                    iTmp.raycastTarget = false;
                    StickerHUDHelper.SetFullScreen(iTmp.rectTransform);
                }

                ignoreButton.onClick.RemoveAllListeners();
                ignoreButton.onClick.AddListener(() => OnDistractionButtonPressed(true));
            }

            // 8. Open Button (Dangerous choice: Pastel Coral button with Crimson outline & dark danger text)
            if (openButton == null)
            {
                openButton = cardT.Find("BtnOpen")?.GetComponent<Button>() ?? cardT.Find("OpenButton")?.GetComponent<Button>();
            }
            if (openButton != null)
            {
                openButton.transform.SetParent(cardT, false);
                openButton.transform.SetAsLastSibling();

                RectTransform or = openButton.GetComponent<RectTransform>();
                or.anchorMin = new Vector2(0.5f, 0f);
                or.anchorMax = new Vector2(0.5f, 0f);
                or.pivot = new Vector2(0.5f, 0f);
                or.anchoredPosition = new Vector2(120f, 26f);
                or.sizeDelta = new Vector2(220f, 76f);

                Image oImg = openButton.GetComponent<Image>() ?? openButton.gameObject.AddComponent<Image>();
                oImg.sprite = StickerAssetFactory.GetButtonSecondary();
                oImg.color = ThemeColors.LightCoral;
                oImg.type = Image.Type.Sliced;
                oImg.raycastTarget = true;
                StickerAssetFactory.ApplyButtonOutline(openButton.gameObject, ThemeColors.Crimson, false);

                Shadow oShadow = openButton.GetComponent<Shadow>() ?? openButton.gameObject.AddComponent<Shadow>();
                oShadow.effectColor = ThemeColors.LightCardShadow;
                oShadow.effectDistance = new Vector2(0f, -5f);

                TMP_Text oTmp = openButton.GetComponentInChildren<TMP_Text>();
                if (oTmp != null)
                {
                    oTmp.text = "OPEN MESSAGE\n<size=12><color=#991B1B><b>(-25 Distraction)</b></color></size>";
                    oTmp.color = ThemeColors.LightTextDanger;
                    oTmp.fontSize = 15f;
                    oTmp.fontStyle = FontStyles.Bold;
                    oTmp.alignment = TextAlignmentOptions.Center;
                    oTmp.raycastTarget = false;
                    StickerHUDHelper.SetFullScreen(oTmp.rectTransform);
                }

                openButton.onClick.RemoveAllListeners();
                openButton.onClick.AddListener(() => OnDistractionButtonPressed(false));
            }
        }

        public void ShowCompletionDialog(int totalScore, int safetyScore, int safeActions, int violations, int missionsCompleted)
        {
            Time.timeScale = 0f;
            if (completionPanel != null) completionPanel.SetActive(false);

            int starCount = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(missionsCompleted, 5);
            if (starCount >= 1)
            {
                TrafficTown2D.Gameplay.LevelProgressManager.SaveLevelStars(3, starCount, totalScore);
            }
            if (starCount < 2)
            {
                GameObject failModal = StickerHUDHelper.CreateFailModal(
                    transform.parent ?? transform,
                    TrafficTown2D.Gameplay.LevelProgressManager.BuildFailSummaryMessage(starCount, missionsCompleted, 5),
                    OnRetryClicked,
                    OnBackToMenuClicked
                );
                failModal.SetActive(true);
                failModal.transform.SetAsLastSibling();
                return;
            }

            GameObject winModal = StickerHUDHelper.CreateWinModal(
                transform.parent ?? transform,
                totalScore,
                starCount,
                missionsCompleted,
                5,
                () => {
                    Time.timeScale = 1f;
                    SceneLoader sl = SceneLoader.Instance ?? UnityEngine.Object.FindAnyObjectByType<SceneLoader>();
                    if (sl != null) sl.LoadLevelByNumber(4);
                    else SceneManager.LoadScene(SceneLoader.FourthLevelSceneName);
                },
                OnRetryClicked,
                OnBackToMenuClicked
            );
            winModal.SetActive(true);
            winModal.transform.SetAsLastSibling();
        }

        private IEnumerator AnimateCompletionIn()
        {
            if (completionGroup != null)
            {
                completionGroup.alpha = 0f;
                float elapsed = 0f;
                while (elapsed < 0.35f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    completionGroup.alpha = Mathf.Clamp01(elapsed / 0.35f);
                    yield return null;
                }
                completionGroup.alpha = 1f;
            }
        }

        public void OnRetryClicked()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void OnBackToMenuClicked()
        {
            Time.timeScale = 1f;
            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadMainMenu();
            }
            else
            {
                SceneManager.LoadScene("MainMenu");
            }
        }
    }
}
