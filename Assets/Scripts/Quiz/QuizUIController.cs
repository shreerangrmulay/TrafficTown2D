using TrafficTown2D.Core;
using TrafficTown2D.UI;
using UnityEngine.SceneManagement;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TrafficTown2D.Quiz
{
    public sealed class QuizUIController : MonoBehaviour
    {
        [Header("Header Elements")]
        [SerializeField] private TMP_Text questionCounterText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private Image progressBarFill;

        [Header("Question Card")]
        [SerializeField] private TMP_Text categoryText;
        [SerializeField] private TMP_Text questionText;
        [SerializeField] private GameObject signContainer;
        [SerializeField] private Image signImage;
        [SerializeField] private TMP_Text signLabelText;

        [Header("Answer Buttons")]
        [SerializeField] private QuizAnswerButton[] answerButtons;

        [Header("Feedback & Explanation")]
        [SerializeField] private GameObject feedbackPanel;
        [SerializeField] private TMP_Text feedbackIconText;
        [SerializeField] private TMP_Text explanationText;
        [SerializeField] private Button nextButton;

        [Header("Completion Modal")]
        [SerializeField] private GameObject completionOverlay;
        [SerializeField] private TMP_Text finalScoreText;
        [SerializeField] private TMP_Text correctCountText;
        [SerializeField] private TMP_Text wrongCountText;
        [SerializeField] private TMP_Text performanceMessageText;
        [SerializeField] private Button reviewButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Review Modal")]
        [SerializeField] private GameObject reviewOverlay;
        [SerializeField] private TMP_Text reviewScoreSummaryText;
        [SerializeField] private Transform reviewContentContainer;
        [SerializeField] private Button closeReviewButton;
        [SerializeField] private Button reviewRetryButton;
        [SerializeField] private Button reviewMainMenuButton;

        private List<QuizAnswerRecord> currentAnswerRecords;
        private Action cachedRetryAction;
        private Action cachedMainMenuAction;

        private static readonly Color NextButtonNormalColor = ThemeColors.Purple;
        private static readonly Color NextButtonDimColor = new Color(0.55f, 0.40f, 0.85f, 0.50f);

        private void Awake()
        {
            EnsureStickerHUD();
        }

        private void Start()
        {
            EnsureStickerHUD();
        }

        private void EnsureStickerHUD()
        {
            // 0. Clean legacy shadow sibling GameObjects to ensure clean Canvas and hierarchy
            CleanLegacyShadows(transform);
            Transform ansPanel = transform.Find("AnswerPanel");
            if (ansPanel != null) CleanLegacyShadows(ansPanel);

            // 1. Solid Sun Yellow background
            Transform bg = transform.Find("Background");
            if (bg != null)
            {
                Image bgImg = bg.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.color = ThemeColors.SunYellow;
                    bgImg.sprite = null;
                }
            }

            // 2. Bottom black road strip with yellow dashes (height 50px)
            Transform road = transform.Find("BottomRoadStrip");
            if (road != null && road.GetComponent<RectTransform>() == null)
            {
                road.gameObject.SetActive(false);
                road.SetParent(null);
                Destroy(road.gameObject);
                road = null;
            }
            if (road == null)
            {
                GameObject roadObj = new GameObject("BottomRoadStrip", typeof(RectTransform));
                roadObj.transform.SetParent(transform, false);
                roadObj.transform.SetSiblingIndex(1);
                road = roadObj.transform;
            }
            RectTransform rrt = road.GetComponent<RectTransform>();
            if (rrt != null)
            {
                rrt.anchorMin = new Vector2(0f, 0f);
                rrt.anchorMax = new Vector2(1f, 0f);
                rrt.pivot = new Vector2(0.5f, 0f);
                rrt.anchoredPosition = Vector2.zero;
                rrt.sizeDelta = new Vector2(0f, 50f);
            }

            Image rImg = road.GetComponent<Image>() ?? road.gameObject.AddComponent<Image>();
            rImg.sprite = StickerAssetFactory.GetRoadStrip();
            rImg.color = Color.white;
            rImg.raycastTarget = false;

            // 3. Top-left White pill Back button (← MENU)
            Transform backBtn = transform.Find("BackButton");
            if (backBtn != null && backBtn.GetComponent<RectTransform>() == null)
            {
                backBtn.gameObject.SetActive(false);
                backBtn.SetParent(null);
                Destroy(backBtn.gameObject);
                backBtn = null;
            }
            if (backBtn == null)
            {
                GameObject backObj = new GameObject("BackButton", typeof(RectTransform));
                backObj.transform.SetParent(transform, false);
                backBtn = backObj.transform;
            }

            RectTransform brt = backBtn.GetComponent<RectTransform>();
            if (brt != null)
            {
                brt.anchorMin = new Vector2(0f, 1f);
                brt.anchorMax = new Vector2(0f, 1f);
                brt.pivot = new Vector2(0f, 1f);
                brt.anchoredPosition = new Vector2(30f, -20f);
                brt.sizeDelta = new Vector2(140f, 52f);
            }

            // Remove any legacy child shadow or StickerButton that would cover the button face
            Transform oldBackShadow = backBtn.Find("Shadow");
            if (oldBackShadow != null) Destroy(oldBackShadow.gameObject);
            StickerButton oldBackSb = backBtn.GetComponent<StickerButton>();
            if (oldBackSb != null) Destroy(oldBackSb);

            Image bImg = backBtn.GetComponent<Image>() ?? backBtn.gameObject.AddComponent<Image>();
            bImg.sprite = StickerAssetFactory.GetPill();
            bImg.color = ThemeColors.White;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = true;

            AddNativeShadow(backBtn.gameObject, new Vector2(0f, -4f));

            Button btn = backBtn.GetComponent<Button>() ?? backBtn.gameObject.AddComponent<Button>();
            btn.targetGraphic = bImg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (SceneLoader.Instance != null) SceneLoader.Instance.LoadMainMenu();
                else SceneManager.LoadScene("MainMenu");
            });

            Transform txtT = backBtn.Find("Text");
            TMP_Text txt = txtT != null ? txtT.GetComponent<TMP_Text>() : null;
            if (txt == null)
            {
                GameObject txtObj = new GameObject("Text", typeof(RectTransform));
                txtObj.transform.SetParent(backBtn, false);
                txt = txtObj.AddComponent<TextMeshProUGUI>();
            }
            txt.text = "← MENU";
            txt.fontSize = 18f;
            txt.fontStyle = FontStyles.Bold;
            txt.color = ThemeColors.Ink;
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = Vector2.zero;
            trt.anchoredPosition = Vector2.zero;

            // 4. Header Panel (White card with 4px Ink border)
            Transform header = transform.Find("Header");
            if (header != null)
            {
                AddNativeShadow(header.gameObject, new Vector2(0f, -5f));

                Image hImg = header.GetComponent<Image>();
                if (hImg != null)
                {
                    hImg.sprite = StickerAssetFactory.GetCard();
                    hImg.type = Image.Type.Sliced;
                    hImg.color = ThemeColors.White;
                }

                TMP_Text title = header.Find("QuizTitle")?.GetComponent<TMP_Text>();
                if (title != null)
                {
                    title.color = ThemeColors.Ink;
                    title.fontStyle = FontStyles.Bold;
                }

                TMP_Text score = header.Find("ScoreText")?.GetComponent<TMP_Text>();
                if (score != null)
                {
                    score.color = ThemeColors.Ink;
                    score.fontStyle = FontStyles.Bold;
                }

                if (questionCounterText != null)
                {
                    questionCounterText.color = Color.white;
                    questionCounterText.fontStyle = FontStyles.Bold;
                    Transform pill = questionCounterText.transform.parent;
                    if (pill != null && pill != header)
                    {
                        Image pImg = pill.GetComponent<Image>();
                        if (pImg != null)
                        {
                            pImg.sprite = StickerAssetFactory.GetPill();
                            pImg.type = Image.Type.Sliced;
                            pImg.color = ThemeColors.Purple;
                        }
                    }
                }
            }

            // 5. Progress Bar
            Transform progBg = transform.Find("ProgressBarBg");
            if (progBg != null)
            {
                Image pbImg = progBg.GetComponent<Image>();
                if (pbImg != null)
                {
                    pbImg.sprite = StickerAssetFactory.GetProgressTrack();
                    pbImg.type = Image.Type.Sliced;
                    pbImg.color = ThemeColors.White;
                }
            }
            if (progressBarFill != null)
            {
                progressBarFill.sprite = StickerAssetFactory.GetProgressFill();
                progressBarFill.type = Image.Type.Sliced;
                progressBarFill.color = ThemeColors.GoGreen;
            }

            // 6. Question Panel (White card with 4px Ink border)
            Transform qPanel = transform.Find("QuestionPanel");
            if (qPanel != null)
            {
                AddNativeShadow(qPanel.gameObject, new Vector2(0f, -6f));

                Image qImg = qPanel.GetComponent<Image>();
                if (qImg != null)
                {
                    qImg.sprite = StickerAssetFactory.GetCard();
                    qImg.type = Image.Type.Sliced;
                    qImg.color = ThemeColors.White;
                }

                if (categoryText != null)
                {
                    categoryText.color = ThemeColors.Ink;
                    categoryText.fontStyle = FontStyles.Bold;
                    Transform catBadge = categoryText.transform.parent;
                    if (catBadge != null && catBadge != qPanel)
                    {
                        Image cImg = catBadge.GetComponent<Image>();
                        if (cImg != null)
                        {
                            cImg.sprite = StickerAssetFactory.GetPill();
                            cImg.type = Image.Type.Sliced;
                            cImg.color = ThemeColors.Lilac;
                        }
                    }
                }

                if (questionText != null)
                {
                    questionText.color = ThemeColors.Ink;
                    questionText.fontStyle = FontStyles.Bold;
                }

                if (signContainer != null)
                {
                    Image sImg = signContainer.GetComponent<Image>();
                    if (sImg != null)
                    {
                        sImg.sprite = StickerAssetFactory.GetCard();
                        sImg.type = Image.Type.Sliced;
                        sImg.color = ThemeColors.White;
                    }
                    if (signLabelText != null)
                    {
                        signLabelText.color = ThemeColors.Ink;
                        signLabelText.fontStyle = FontStyles.Bold;
                    }
                }
            }

            // 7. Feedback Panel (Bottom-Left: 590 x 76, positioned above 50px road)
            if (feedbackPanel != null)
            {
                RectTransform fRt = feedbackPanel.GetComponent<RectTransform>();
                if (fRt != null)
                {
                    fRt.anchorMin = new Vector2(0.5f, 0f);
                    fRt.anchorMax = new Vector2(0.5f, 0f);
                    fRt.pivot = new Vector2(0.5f, 0f);
                    fRt.anchoredPosition = new Vector2(-155f, 65f);
                    fRt.sizeDelta = new Vector2(590f, 76f);
                }

                AddNativeShadow(feedbackPanel, new Vector2(0f, -5f));

                Image fImg = feedbackPanel.GetComponent<Image>();
                if (fImg != null)
                {
                    fImg.sprite = StickerAssetFactory.GetCard();
                    fImg.type = Image.Type.Sliced;
                    fImg.color = ThemeColors.White;
                }

                if (explanationText != null)
                {
                    explanationText.color = ThemeColors.Ink;
                }
            }

            // 8. Next Question Button (Bottom-Right: 290 x 76, positioned above 50px road)
            if (nextButton != null)
            {
                RectTransform nrt = nextButton.GetComponent<RectTransform>();
                if (nrt != null)
                {
                    nrt.anchorMin = new Vector2(0.5f, 0f);
                    nrt.anchorMax = new Vector2(0.5f, 0f);
                    nrt.pivot = new Vector2(0.5f, 0f);
                    nrt.anchoredPosition = new Vector2(295f, 65f);
                    nrt.sizeDelta = new Vector2(290f, 76f);
                }

                // Remove conflicting StickerButton if attached
                StickerButton oldNextSb = nextButton.GetComponent<StickerButton>();
                if (oldNextSb != null) Destroy(oldNextSb);

                AddNativeShadow(nextButton.gameObject, new Vector2(0f, -6f));

                Image nImg = nextButton.GetComponent<Image>();
                if (nImg != null)
                {
                    nImg.sprite = StickerAssetFactory.GetButtonPrimary();
                    nImg.type = Image.Type.Sliced;
                    nImg.color = NextButtonNormalColor;
                }

                TMP_Text nTxt = nextButton.GetComponentInChildren<TMP_Text>();
                if (nTxt != null)
                {
                    nTxt.fontStyle = FontStyles.Bold;
                    nTxt.fontSize = 20f;
                    nTxt.color = Color.white;
                    nTxt.alignment = TextAlignmentOptions.Center;
                    nTxt.rectTransform.anchorMin = Vector2.zero;
                    nTxt.rectTransform.anchorMax = Vector2.one;
                    nTxt.rectTransform.sizeDelta = Vector2.zero;
                    nTxt.rectTransform.anchoredPosition = Vector2.zero;
                }
            }

            // 9. Answer Buttons - Ensure clean shadows and default state
            if (answerButtons != null)
            {
                for (int i = 0; i < answerButtons.Length; i++)
                {
                    if (answerButtons[i] != null)
                    {
                        answerButtons[i].EnsureSiblingShadow();
                    }
                }
            }

            // 10. Completion Overlay
            if (completionOverlay != null)
            {
                Image compBg = completionOverlay.GetComponent<Image>();
                if (compBg != null) compBg.color = new Color(0.09f, 0.09f, 0.09f, 0.65f);

                Transform card = completionOverlay.transform.Find("CompletionCard");
                if (card != null)
                {
                    Image cImg = card.GetComponent<Image>();
                    if (cImg != null)
                    {
                        cImg.sprite = StickerAssetFactory.GetCard();
                        cImg.type = Image.Type.Sliced;
                        cImg.color = ThemeColors.SunYellow;
                    }
                    AddNativeShadow(card.gameObject, new Vector2(0f, -8f));

                    TMP_Text compHeader = card.Find("Header")?.GetComponent<TMP_Text>();
                    if (compHeader != null)
                    {
                        compHeader.color = ThemeColors.Ink;
                        compHeader.fontStyle = FontStyles.Bold;
                    }
                }
            }

            // 11. Review Overlay
            if (reviewOverlay != null)
            {
                Image revBg = reviewOverlay.GetComponent<Image>();
                if (revBg != null) revBg.color = new Color(0.09f, 0.09f, 0.09f, 0.65f);

                Transform card = reviewOverlay.transform.Find("ReviewCard");
                if (card != null)
                {
                    Image cImg = card.GetComponent<Image>();
                    if (cImg != null)
                    {
                        cImg.sprite = StickerAssetFactory.GetCard();
                        cImg.type = Image.Type.Sliced;
                        cImg.color = ThemeColors.SunYellow;
                    }
                    AddNativeShadow(card.gameObject, new Vector2(0f, -8f));
                }
            }
        }

        private static void AddNativeShadow(GameObject go, Vector2 offset)
        {
            if (go == null) return;
            Shadow s = go.GetComponent<Shadow>() ?? go.AddComponent<Shadow>();
            s.effectColor = new Color(0.09f, 0.09f, 0.09f, 0.75f);
            s.effectDistance = offset;
        }

        private static void CleanLegacyShadows(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name.EndsWith("_Shadow") || child.name == "Shadow")
                {
                    child.gameObject.SetActive(false);
                    child.SetParent(null);
                    Destroy(child.gameObject);
                }
            }
        }

        private static Transform EnsureSiblingShadow(Transform target, Vector2 offset, Sprite shadowSprite)
        {
            if (target != null)
            {
                AddNativeShadow(target.gameObject, offset);
            }
            return null;
        }

        public void DisplayQuestion(QuizQuestionData questionData, int currentNumber, int totalQuestions, int currentScore)
        {
            if (completionOverlay != null) completionOverlay.SetActive(false);
            if (reviewOverlay != null) reviewOverlay.SetActive(false);

            if (questionCounterText != null)
            {
                questionCounterText.text = $"QUESTION {currentNumber} / {totalQuestions}";
            }

            if (scoreText != null)
            {
                scoreText.text = $"SCORE: {currentScore}";
            }

            if (progressBarFill != null)
            {
                progressBarFill.fillAmount = (float)currentNumber / totalQuestions;
            }

            if (categoryText != null)
            {
                categoryText.text = questionData.category.ToUpper();
            }

            if (questionText != null)
            {
                questionText.text = questionData.question;
            }

            // Setup Sign Container
            bool hasSign = !string.IsNullOrEmpty(questionData.signSprite);
            if (signContainer != null)
            {
                signContainer.SetActive(hasSign);
                if (hasSign && signImage != null)
                {
                    Sprite loadedSprite = Resources.Load<Sprite>($"Signs/{questionData.signSprite}");
                    if (loadedSprite != null)
                    {
                        signImage.sprite = loadedSprite;
                        signImage.enabled = true;
                    }
                    else
                    {
                        signImage.enabled = false;
                    }
                }

                if (signLabelText != null)
                {
                    signLabelText.text = questionData.signSprite;
                }
            }

            // Hide feedback panel and its shadow initially
            if (feedbackPanel != null) feedbackPanel.SetActive(false);
            // Feedback panel shadow handled natively

            // Configure Next Button in waiting state (dimmed purple, disabled)
            if (nextButton != null)
            {
                nextButton.interactable = false;
                Image nextImg = nextButton.GetComponent<Image>();
                if (nextImg != null) nextImg.color = NextButtonDimColor;

                TMP_Text nextLabel = nextButton.GetComponentInChildren<TMP_Text>();
                if (nextLabel != null)
                {
                    nextLabel.text = currentNumber == totalQuestions ? "FINISH QUIZ" : "NEXT QUESTION";
                    nextLabel.color = new Color(1f, 1f, 1f, 0.60f);
                }
            }

            // Setup Answer Buttons
            if (answerButtons != null && questionData.options != null)
            {
                for (int i = 0; i < answerButtons.Length; i++)
                {
                    if (i < questionData.options.Length && answerButtons[i] != null)
                    {
                        answerButtons[i].gameObject.SetActive(true);
                        int optionIdx = i;
                        answerButtons[i].Setup(optionIdx, questionData.options[i], null);
                    }
                    else if (answerButtons[i] != null)
                    {
                        answerButtons[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        public void BindAnswerCallbacks(Action<int> onOptionSelected)
        {
            if (answerButtons == null) return;
            for (int i = 0; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] != null)
                {
                    int idx = i;
                    Transform optTextT = answerButtons[i].transform.Find("OptionText");
                    string currentText = optTextT != null ? optTextT.GetComponent<TMP_Text>()?.text : "";
                    answerButtons[i].Setup(idx, currentText, onOptionSelected);
                }
            }
        }

        public void DisplayFeedback(int selectedIndex, int correctIndex, bool isCorrect, string explanation, int updatedScore)
        {
            if (scoreText != null)
            {
                scoreText.text = $"SCORE: {updatedScore}";
            }

            // Update Answer Buttons visual state with immediate color change
            if (answerButtons != null)
            {
                for (int i = 0; i < answerButtons.Length; i++)
                {
                    if (answerButtons[i] != null && answerButtons[i].gameObject.activeSelf)
                    {
                        answerButtons[i].SetState(i == selectedIndex, i == correctIndex, true);
                    }
                }
            }

            // Display Feedback & Explanation text
            if (feedbackPanel != null)
            {
                feedbackPanel.SetActive(true);
            }
            // Feedback panel shadow handled natively

            if (feedbackIconText != null)
            {
                if (isCorrect)
                {
                    feedbackIconText.text = "<color=#15803D><b>CORRECT! (+10 pts)</b></color>";
                }
                else
                {
                    feedbackIconText.text = "<color=#DC2626><b>NOT QUITE.</b></color>";
                }
            }

            if (explanationText != null)
            {
                explanationText.text = explanation;
                explanationText.color = ThemeColors.Ink;
            }

            // Enable Next Question Button with active vibrant purple
            if (nextButton != null)
            {
                nextButton.interactable = true;
                Image nextImg = nextButton.GetComponent<Image>();
                if (nextImg != null) nextImg.color = NextButtonNormalColor;

                TMP_Text nextLabel = nextButton.GetComponentInChildren<TMP_Text>();
                if (nextLabel != null)
                {
                    nextLabel.color = Color.white;
                }
            }
        }

        public void DisplayCompletion(int finalScore, int correctCount, int wrongCount, List<QuizAnswerRecord> records, Action onRetry, Action onMainMenu)
        {
            currentAnswerRecords = records;
            cachedRetryAction = onRetry;
            cachedMainMenuAction = onMainMenu;

            if (reviewOverlay != null) reviewOverlay.SetActive(false);

            if (completionOverlay != null)
            {
                completionOverlay.SetActive(true);
                completionOverlay.transform.SetAsLastSibling();
            }

            if (finalScoreText != null)
            {
                finalScoreText.text = $"{finalScore} / 100";
            }

            if (correctCountText != null)
            {
                correctCountText.text = correctCount.ToString();
            }

            if (wrongCountText != null)
            {
                wrongCountText.text = wrongCount.ToString();
            }

            if (performanceMessageText != null)
            {
                performanceMessageText.text = GetPerformanceMessage(finalScore);
            }

            if (reviewButton != null)
            {
                reviewButton.onClick.RemoveAllListeners();
                reviewButton.onClick.AddListener(OpenReviewPanel);
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveAllListeners();
                retryButton.onClick.AddListener(() => onRetry?.Invoke());
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(() => onMainMenu?.Invoke());
            }
        }

        public void OpenReviewPanel()
        {
            if (reviewOverlay == null) return;

            reviewOverlay.SetActive(true);
            reviewOverlay.transform.SetAsLastSibling();

            if (reviewScoreSummaryText != null)
            {
                int correct = 0;
                int total = currentAnswerRecords != null ? currentAnswerRecords.Count : 0;
                if (currentAnswerRecords != null)
                {
                    foreach (var r in currentAnswerRecords)
                    {
                        if (r.isCorrect) correct++;
                    }
                }
                reviewScoreSummaryText.text = $"Score: {correct * 10} / {total * 10}   ({correct} Correct, {total - correct} Wrong)";
            }

            if (closeReviewButton != null)
            {
                closeReviewButton.onClick.RemoveAllListeners();
                closeReviewButton.onClick.AddListener(() =>
                {
                    reviewOverlay.SetActive(false);
                });
            }

            if (reviewRetryButton != null)
            {
                reviewRetryButton.onClick.RemoveAllListeners();
                reviewRetryButton.onClick.AddListener(() =>
                {
                    reviewOverlay.SetActive(false);
                    cachedRetryAction?.Invoke();
                });
            }

            if (reviewMainMenuButton != null)
            {
                reviewMainMenuButton.onClick.RemoveAllListeners();
                reviewMainMenuButton.onClick.AddListener(() =>
                {
                    reviewOverlay.SetActive(false);
                    cachedMainMenuAction?.Invoke();
                });
            }

            PopulateReviewCards();
        }

        private void PopulateReviewCards()
        {
            if (reviewContentContainer == null || currentAnswerRecords == null) return;

            // Clear old children
            for (int i = reviewContentContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(reviewContentContainer.GetChild(i).gameObject);
            }

            Sprite cardSprite = StickerAssetFactory.GetCard();

            for (int i = 0; i < currentAnswerRecords.Count; i++)
            {
                QuizAnswerRecord record = currentAnswerRecords[i];
                CreateReviewCardItem(reviewContentContainer, record, i + 1, cardSprite);
            }
        }

        private void CreateReviewCardItem(Transform parent, QuizAnswerRecord record, int questionNum, Sprite sprite)
        {
            GameObject cardObj = new GameObject($"ReviewCard_{questionNum}", typeof(RectTransform));
            cardObj.transform.SetParent(parent, false);

            Image cardImg = cardObj.AddComponent<Image>();
            cardImg.sprite = sprite;
            cardImg.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            cardImg.color = ThemeColors.White;
            cardImg.raycastTarget = false;

            VerticalLayoutGroup vlg = cardObj.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 14, 14);
            vlg.spacing = 6;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = cardObj.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            LayoutElement cardLe = cardObj.AddComponent<LayoutElement>();
            cardLe.preferredWidth = 840f;

            // Header line: Question number + Category + Status Badge
            string statusBadge = record.isCorrect 
                ? "<color=#15803D><b>CORRECT (+10)</b></color>" 
                : "<color=#DC2626><b>WRONG (0)</b></color>";
            string headerStr = $"<b>QUESTION {questionNum}</b>  •  <color=#8C52FF>{record.category.ToUpper()}</color>        {statusBadge}";
            CreateReviewText(cardObj.transform, "Header", headerStr, 14, FontStyles.Normal, ThemeColors.Ink);

            // Question Text
            CreateReviewText(cardObj.transform, "QuestionText", record.questionText, 16, FontStyles.Bold, ThemeColors.Ink);

            // User Answer line
            string userLetter = record.selectedOptionIndex >= 0 ? ((char)('A' + record.selectedOptionIndex)).ToString() : "-";
            string userAnsStr;
            if (record.isCorrect)
            {
                userAnsStr = $"<color=#15803D><b>Your Answer:</b>  {userLetter}. {record.SelectedOptionText}</color>";
            }
            else
            {
                userAnsStr = $"<color=#DC2626><b>Your Answer:</b>  {userLetter}. {record.SelectedOptionText}</color>";
            }
            CreateReviewText(cardObj.transform, "UserAnswer", userAnsStr, 15, FontStyles.Normal, ThemeColors.Ink);

            // Correct Answer line (if wrong)
            if (!record.isCorrect)
            {
                string correctLetter = ((char)('A' + record.correctOptionIndex)).ToString();
                string correctAnsStr = $"<color=#15803D><b>Correct Answer:</b>  {correctLetter}. {record.CorrectOptionText}</color>";
                CreateReviewText(cardObj.transform, "CorrectAnswer", correctAnsStr, 15, FontStyles.Bold, ThemeColors.Ink);
            }

            // Explanation line
            if (!string.IsNullOrEmpty(record.explanation))
            {
                string explStr = $"<i>💡 Tip: {record.explanation}</i>";
                CreateReviewText(cardObj.transform, "Explanation", explStr, 13, FontStyles.Italic, ThemeColors.Ink);
            }
        }

        private TMP_Text CreateReviewText(Transform parent, string name, string content, float size, FontStyles style, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);

            TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.enableWordWrapping = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;

            LayoutElement le = obj.AddComponent<LayoutElement>();
            le.preferredWidth = 800f;

            return text;
        }

        public void BindNextButtonCallback(Action onNextClicked)
        {
            if (nextButton != null)
            {
                nextButton.onClick.RemoveAllListeners();
                nextButton.onClick.AddListener(() => onNextClicked?.Invoke());
            }
        }

        private static string GetPerformanceMessage(int score)
        {
            if (score >= 90)
                return "Excellent! You understand road safety very well!";
            if (score >= 70)
                return "Great job! Keep practicing your traffic rules.";
            if (score >= 50)
                return "Good effort! Review the road safety rules and try again.";
            return "Keep learning! Practice the traffic rules and try again.";
        }
    }
}
