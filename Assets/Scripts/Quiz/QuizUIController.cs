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

        private static readonly Color NextButtonNormalColor = ThemeColors.LightPrimaryLavender;
        private static readonly Color NextButtonDimColor = new Color32(0xF1, 0xF5, 0xF9, 0xFF);
        private static readonly Color QuizMutedBerryText = ThemeColors.LightTextMuted;
        private static readonly Color QuizSoftRoseShadow = new Color(0.58f, 0.64f, 0.72f, 0.45f);
        private static readonly Color QuizModalBackdrop = ThemeColors.LightModalBackdrop;

        private void Awake()
        {
            ResolveMissingReferences();
            EnsureStickerHUD();
            if (feedbackPanel != null) feedbackPanel.SetActive(false);
        }

        private void Start()
        {
            ResolveMissingReferences();
            EnsureStickerHUD();
        }

        private void ResolveMissingReferences()
        {
            if (questionCounterText == null) questionCounterText = transform.Find("Header/QuestionCounter")?.GetComponent<TMP_Text>();
            if (scoreText == null) scoreText = transform.Find("Header/ScoreText")?.GetComponent<TMP_Text>();
            if (progressBarFill == null) progressBarFill = transform.Find("ProgressBarBg/Fill")?.GetComponent<Image>();
            if (categoryText == null) categoryText = transform.Find("QuestionPanel/CategoryBadge/Category")?.GetComponent<TMP_Text>();
            if (questionText == null) questionText = transform.Find("QuestionPanel/QuestionText")?.GetComponent<TMP_Text>();
            if (feedbackPanel == null) feedbackPanel = transform.Find("FeedbackPanel")?.gameObject;
            if (feedbackIconText == null && feedbackPanel != null) feedbackIconText = feedbackPanel.transform.Find("FeedbackIcon")?.GetComponent<TMP_Text>();
            if (explanationText == null && feedbackPanel != null) explanationText = feedbackPanel.transform.Find("ExplanationText")?.GetComponent<TMP_Text>();
            if (nextButton == null) nextButton = transform.Find("NextButton")?.GetComponent<Button>();
            if (answerButtons == null || answerButtons.Length == 0)
            {
                Transform ansPanel = transform.Find("AnswerPanel");
                if (ansPanel != null) answerButtons = ansPanel.GetComponentsInChildren<QuizAnswerButton>(true);
            }
        }

        private void EnsureStickerHUD()
        {
            // 0. Clean legacy shadow sibling GameObjects to ensure clean Canvas and hierarchy
            CleanLegacyShadows(transform);
            Transform ansPanel = transform.Find("AnswerPanel");
            if (ansPanel != null) CleanLegacyShadows(ansPanel);

            // 1. Soft Blush-Cream background & camera backdrop (#FFEBF3)
            Transform bg = transform.Find("Background");
            if (bg != null)
            {
                Image bgImg = bg.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.color = ThemeColors.MenuBlushCream;
                    bgImg.sprite = null;
                }
            }
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.backgroundColor = ThemeColors.MenuBlushCream;
            }

            // 2. Light pastel road strip at the bottom with snowy white dashes (height 50px)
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
            rImg.sprite = StickerAssetFactory.GetLightPastelRoadStrip();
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
            bImg.color = ThemeColors.MenuSnowWhite;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = true;
            StickerAssetFactory.ApplyPillOutline(backBtn.gameObject, ThemeColors.MenuRoseOutline);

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
            txt.color = ThemeColors.MenuBerryText;
            txt.alignment = TextAlignmentOptions.Center;
            txt.raycastTarget = false;
            RectTransform trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = Vector2.zero;
            trt.anchoredPosition = Vector2.zero;

            // 4. Header Panel (Pastel Sky Mist card with Sky Blue border & Dark Ink text)
            Transform header = transform.Find("Header");
            if (header != null)
            {
                AddNativeShadow(header.gameObject, new Vector2(0f, -5f));

                Image hImg = header.GetComponent<Image>();
                if (hImg != null)
                {
                    hImg.sprite = StickerAssetFactory.GetCard();
                    hImg.type = Image.Type.Sliced;
                    hImg.color = ThemeColors.LightSkyMist;
                }
                StickerAssetFactory.ApplyCardOutline(header.gameObject, ThemeColors.SkyBlue);

                TMP_Text title = header.Find("QuizTitle")?.GetComponent<TMP_Text>();
                if (title != null)
                {
                    title.color = ThemeColors.LightTextInk;
                    title.fontStyle = FontStyles.Bold;
                }

                TMP_Text score = header.Find("ScoreText")?.GetComponent<TMP_Text>();
                if (score != null)
                {
                    score.color = ThemeColors.LightTextInk;
                    score.fontStyle = FontStyles.Bold;
                }

                if (questionCounterText != null)
                {
                    questionCounterText.color = ThemeColors.LightTextViolet;
                    questionCounterText.fontStyle = FontStyles.Bold;
                    Transform pill = questionCounterText.transform.parent;
                    if (pill != null && pill != header)
                    {
                        Image pImg = pill.GetComponent<Image>();
                        if (pImg != null)
                        {
                            pImg.sprite = StickerAssetFactory.GetPill();
                            pImg.type = Image.Type.Sliced;
                            pImg.color = ThemeColors.LightLavender;
                        }
                        StickerAssetFactory.ApplyPillOutline(pill.gameObject, ThemeColors.LightLavenderBorder);
                    }
                }
            }

            // 5. Progress Bar (Snowy White track with Candy Pink fill)
            Transform progBg = transform.Find("ProgressBarBg");
            if (progBg != null)
            {
                Image pbImg = progBg.GetComponent<Image>();
                if (pbImg != null)
                {
                    pbImg.sprite = StickerAssetFactory.GetProgressTrack();
                    pbImg.type = Image.Type.Sliced;
                    pbImg.color = ThemeColors.LightCardCream;
                }
            }
            if (progressBarFill != null)
            {
                progressBarFill.sprite = StickerAssetFactory.GetProgressFill();
                progressBarFill.type = Image.Type.Sliced;
                progressBarFill.color = ThemeColors.MenuCandyPink;
            }

            // 6. Question Panel (Snowy White card with Pastel Rose border & Deep Ink question text)
            Transform qPanel = transform.Find("QuestionPanel");
            if (qPanel != null)
            {
                RectTransform qrt = qPanel.GetComponent<RectTransform>();
                if (qrt != null)
                {
                    qrt.anchorMin = new Vector2(0.5f, 1f);
                    qrt.anchorMax = new Vector2(0.5f, 1f);
                    qrt.pivot = new Vector2(0.5f, 1f);
                    qrt.anchoredPosition = new Vector2(0f, -88f);
                    qrt.sizeDelta = new Vector2(880f, 152f);
                }
                AddNativeShadow(qPanel.gameObject, new Vector2(0f, -6f));

                Image qImg = qPanel.GetComponent<Image>();
                if (qImg != null)
                {
                    qImg.sprite = StickerAssetFactory.GetCard();
                    qImg.type = Image.Type.Sliced;
                    qImg.color = ThemeColors.LightCardCream;
                }
                StickerAssetFactory.ApplyCardOutline(qPanel.gameObject, ThemeColors.MenuRoseOutline);

                if (categoryText != null)
                {
                    categoryText.color = ThemeColors.LightTextViolet;
                    categoryText.fontStyle = FontStyles.Bold;
                    categoryText.enableAutoSizing = true;
                    categoryText.fontSizeMin = 9f;
                    categoryText.fontSizeMax = 12f;
                    categoryText.overflowMode = TextOverflowModes.Ellipsis;
                    Transform catBadge = categoryText.transform.parent;
                    if (catBadge != null && catBadge != qPanel)
                    {
                        RectTransform catRt = catBadge.GetComponent<RectTransform>();
                        if (catRt != null) catRt.sizeDelta = new Vector2(310f, 26f);
                        categoryText.rectTransform.sizeDelta = new Vector2(292f, 22f);
                        Image cImg = catBadge.GetComponent<Image>();
                        if (cImg != null)
                        {
                            cImg.sprite = StickerAssetFactory.GetPill();
                            cImg.type = Image.Type.Sliced;
                            cImg.color = ThemeColors.LightLavender;
                        }
                        StickerAssetFactory.ApplyPillOutline(catBadge.gameObject, ThemeColors.LightLavenderBorder);
                    }
                }

                if (questionText != null)
                {
                    questionText.color = ThemeColors.LightTextInk;
                    questionText.fontStyle = FontStyles.Bold;
                }

                if (signContainer != null)
                {
                    Image sImg = signContainer.GetComponent<Image>();
                    if (sImg != null)
                    {
                        sImg.sprite = StickerAssetFactory.GetCard();
                        sImg.type = Image.Type.Sliced;
                        sImg.color = ThemeColors.LightSkyMist;
                    }
                    StickerAssetFactory.ApplyCardOutline(signContainer, ThemeColors.SkyBlue);
                    if (signLabelText != null)
                    {
                        signLabelText.color = ThemeColors.LightTextInk;
                        signLabelText.fontStyle = FontStyles.Bold;
                    }
                }
            }

            // 7. Feedback Panel (Bottom-Left: 590 x 68, Snowy White card above 50px road)
            Transform ansPanelRtT = transform.Find("AnswerPanel");
            if (ansPanelRtT != null)
            {
                RectTransform art = ansPanelRtT.GetComponent<RectTransform>();
                if (art != null)
                {
                    art.anchorMin = new Vector2(0.5f, 1f);
                    art.anchorMax = new Vector2(0.5f, 1f);
                    art.pivot = new Vector2(0.5f, 1f);
                    art.anchoredPosition = new Vector2(0f, -250f);
                    art.sizeDelta = new Vector2(880f, 224f);
                }
            }
            if (feedbackPanel != null)
            {
                RectTransform fRt = feedbackPanel.GetComponent<RectTransform>();
                if (fRt != null)
                {
                    fRt.anchorMin = new Vector2(0.5f, 0f);
                    fRt.anchorMax = new Vector2(0.5f, 0f);
                    fRt.pivot = new Vector2(0.5f, 0f);
                    fRt.anchoredPosition = new Vector2(-155f, 60f);
                    fRt.sizeDelta = new Vector2(590f, 68f);
                }

                AddNativeShadow(feedbackPanel, new Vector2(0f, -5f));

                Image fImg = feedbackPanel.GetComponent<Image>();
                if (fImg != null)
                {
                    fImg.sprite = StickerAssetFactory.GetCard();
                    fImg.type = Image.Type.Sliced;
                    fImg.color = ThemeColors.MenuSnowWhite;
                }
                StickerAssetFactory.ApplyCardOutline(feedbackPanel, ThemeColors.MenuRoseOutline);

                if (explanationText != null)
                {
                    explanationText.color = ThemeColors.MenuBerryText;
                }
            }

            // 8. Next Question Button (Bottom-Right: 290 x 76, Bubblegum Pink primary pill)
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
                    nImg.color = nextButton.interactable ? NextButtonNormalColor : NextButtonDimColor;
                }
                StickerAssetFactory.ApplyButtonOutline(
                    nextButton.gameObject,
                    nextButton.interactable ? ThemeColors.LightLavenderBorder : new Color32(0xCB, 0xD5, 0xE1, 0xFF),
                    true);

                TMP_Text nTxt = nextButton.GetComponentInChildren<TMP_Text>();
                if (nTxt != null)
                {
                    nTxt.fontStyle = FontStyles.Bold;
                    nTxt.fontSize = 20f;
                    nTxt.color = nextButton.interactable ? ThemeColors.LightTextViolet : ThemeColors.LightTextDisabled;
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

            // 10. Completion Overlay (Snowy White card on soft berry scrim)
            if (completionOverlay != null)
            {
                Image compBg = completionOverlay.GetComponent<Image>();
                if (compBg != null) compBg.color = QuizModalBackdrop;

                Transform card = completionOverlay.transform.Find("CompletionCard");
                if (card != null)
                {
                    Image cImg = card.GetComponent<Image>();
                    if (cImg != null)
                    {
                        cImg.sprite = StickerAssetFactory.GetCard();
                        cImg.type = Image.Type.Sliced;
                        cImg.color = ThemeColors.MenuSnowWhite;
                    }
                    StickerAssetFactory.ApplyCardOutline(card.gameObject, ThemeColors.MenuRoseOutline);
                    AddNativeShadow(card.gameObject, new Vector2(0f, -8f));

                    SetChildTextColor(card, "Header", ThemeColors.MenuBerryText, FontStyles.Bold);
                    SetChildTextColor(card, "ScoreTitle", QuizMutedBerryText, FontStyles.Bold);
                    SetChildTextColor(card, "FinalScore", ThemeColors.MenuBubblegumPink, FontStyles.Bold);
                    SetChildTextColor(card, "PerformanceMessage", ThemeColors.MenuBerryText, FontStyles.Bold);

                    Transform statsRow = card.Find("StatisticsRow");
                    if (statsRow != null)
                    {
                        StyleCompletionStatCard(statsRow.Find("CorrectCard"), ThemeColors.Emerald, new Color32(0x04, 0x78, 0x57, 0xFF));
                        StyleCompletionStatCard(statsRow.Find("WrongCard"), ThemeColors.Crimson, new Color32(0xB9, 0x1C, 0x1C, 0xFF));
                    }

                    StyleQuizActionButton(reviewButton, ThemeColors.LightPrimaryLavender, ThemeColors.LightLavenderBorder, ThemeColors.LightTextViolet, isPrimary: true);
                    StyleQuizActionButton(retryButton, ThemeColors.LightSkyMist, ThemeColors.SkyBlue, ThemeColors.LightTextInk, isPrimary: false);
                    StyleQuizActionButton(mainMenuButton, ThemeColors.LightCardCream, ThemeColors.MenuRoseOutline, ThemeColors.LightTextInk, isPrimary: false);
                }
            }

            // 11. Review Overlay (Soft Blush Cream outer frame so Snowy White review cards pop cleanly)
            if (reviewOverlay != null)
            {
                Image revBg = reviewOverlay.GetComponent<Image>();
                if (revBg != null) revBg.color = QuizModalBackdrop;

                Transform card = reviewOverlay.transform.Find("ReviewCard");
                if (card != null)
                {
                    Image cImg = card.GetComponent<Image>();
                    if (cImg != null)
                    {
                        cImg.sprite = StickerAssetFactory.GetCard();
                        cImg.type = Image.Type.Sliced;
                        cImg.color = ThemeColors.MenuBlushCream;
                    }
                    StickerAssetFactory.ApplyCardOutline(card.gameObject, ThemeColors.MenuRoseOutline);
                    AddNativeShadow(card.gameObject, new Vector2(0f, -8f));

                    SetChildTextColor(card, "Title", ThemeColors.LightTextInk, FontStyles.Bold);
                    SetChildTextColor(card, "ScoreSummary", ThemeColors.LightTextInk, FontStyles.Bold);

                    StyleQuizActionButton(closeReviewButton, ThemeColors.LightPrimaryLavender, ThemeColors.LightLavenderBorder, ThemeColors.LightTextViolet, isPrimary: true);
                    StyleQuizActionButton(reviewMainMenuButton, ThemeColors.LightCardCream, ThemeColors.MenuRoseOutline, ThemeColors.LightTextInk, isPrimary: false);
                }
            }
        }

        private static void SetChildTextColor(Transform parent, string childName, Color color, FontStyles style)
        {
            if (parent == null) return;
            TMP_Text txt = parent.Find(childName)?.GetComponent<TMP_Text>();
            if (txt != null)
            {
                txt.color = color;
                txt.fontStyle = style;
            }
        }

        private static void StyleCompletionStatCard(Transform cardT, Color borderColor, Color valueColor)
        {
            if (cardT == null) return;
            Image cardImg = cardT.GetComponent<Image>();
            if (cardImg != null)
            {
                cardImg.sprite = StickerAssetFactory.GetCard();
                cardImg.type = Image.Type.Sliced;
                cardImg.color = ThemeColors.MenuBlushCream;
            }
            StickerAssetFactory.ApplyCardOutline(cardT.gameObject, borderColor);
            SetChildTextColor(cardT, "Label", ThemeColors.MenuBerryText, FontStyles.Bold);
            SetChildTextColor(cardT, "Value", valueColor, FontStyles.Bold);
        }

        private static void StyleQuizActionButton(Button btn, Color fillColor, Color outlineColor, Color textColor, bool isPrimary)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = isPrimary ? StickerAssetFactory.GetButtonPrimary() : StickerAssetFactory.GetButtonSecondary();
                img.type = Image.Type.Sliced;
                img.color = fillColor;
                img.raycastTarget = true;
            }
            StickerAssetFactory.ApplyButtonOutline(btn.gameObject, outlineColor, isPrimary);
            AddNativeShadow(btn.gameObject, new Vector2(0f, -4f));

            TMP_Text lbl = btn.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.color = textColor;
                lbl.fontStyle = FontStyles.Bold;
            }
        }

        private static void AddNativeShadow(GameObject go, Vector2 offset)
        {
            if (go == null) return;
            Shadow s = go.GetComponent<Shadow>() ?? go.AddComponent<Shadow>();
            s.effectColor = QuizSoftRoseShadow;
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

            // Configure Next Button in waiting state (soft light slate, disabled)
            if (nextButton != null)
            {
                nextButton.interactable = false;
                Image nextImg = nextButton.GetComponent<Image>();
                if (nextImg != null) nextImg.color = NextButtonDimColor;
                StickerAssetFactory.ApplyButtonOutline(nextButton.gameObject, new Color32(0xCB, 0xD5, 0xE1, 0xFF), true);

                TMP_Text nextLabel = nextButton.GetComponentInChildren<TMP_Text>();
                if (nextLabel != null)
                {
                    nextLabel.text = currentNumber == totalQuestions ? "FINISH QUIZ" : "NEXT QUESTION";
                    nextLabel.color = ThemeColors.LightTextDisabled;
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
                    answerButtons[i].SetCallback(onOptionSelected);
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
                StickerAssetFactory.ApplyCardOutline(feedbackPanel, isCorrect ? ThemeColors.Emerald : ThemeColors.Crimson);
            }
            // Feedback panel shadow handled natively

            if (feedbackIconText != null)
            {
                if (isCorrect)
                {
                    feedbackIconText.text = "<color=#047857><b>CORRECT! (+10 pts)</b></color>";
                }
                else
                {
                    feedbackIconText.text = "<color=#B91C1C><b>NOT QUITE.</b></color>";
                }
            }

            if (explanationText != null)
            {
                explanationText.text = explanation;
                explanationText.color = ThemeColors.MenuBerryText;
            }

            // Enable Next Question Button with active Pastel Lavender
            if (nextButton != null)
            {
                nextButton.interactable = true;
                Image nextImg = nextButton.GetComponent<Image>();
                if (nextImg != null) nextImg.color = NextButtonNormalColor;
                StickerAssetFactory.ApplyButtonOutline(nextButton.gameObject, ThemeColors.LightLavenderBorder, true);

                TMP_Text nextLabel = nextButton.GetComponentInChildren<TMP_Text>();
                if (nextLabel != null)
                {
                    nextLabel.color = ThemeColors.LightTextViolet;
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
            cardImg.color = ThemeColors.MenuSnowWhite;
            cardImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(cardObj, record.isCorrect ? ThemeColors.Emerald : ThemeColors.Crimson);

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
                ? "<color=#047857><b>CORRECT (+10)</b></color>"
                : "<color=#B91C1C><b>WRONG (0)</b></color>";
            string headerStr = $"<b>QUESTION {questionNum}</b>  •  <color=#C84B7F>{record.category.ToUpper()}</color>        {statusBadge}";
            CreateReviewText(cardObj.transform, "Header", headerStr, 14, FontStyles.Normal, QuizMutedBerryText);

            // Question Text
            CreateReviewText(cardObj.transform, "QuestionText", record.questionText, 16, FontStyles.Bold, ThemeColors.MenuBerryText);

            // User Answer line
            string userLetter = record.selectedOptionIndex >= 0 ? ((char)('A' + record.selectedOptionIndex)).ToString() : "-";
            string userAnsStr;
            if (record.isCorrect)
            {
                userAnsStr = $"<color=#047857><b>Your Answer:</b>  {userLetter}. {record.SelectedOptionText}</color>";
            }
            else
            {
                userAnsStr = $"<color=#B91C1C><b>Your Answer:</b>  {userLetter}. {record.SelectedOptionText}</color>";
            }
            CreateReviewText(cardObj.transform, "UserAnswer", userAnsStr, 15, FontStyles.Normal, ThemeColors.MenuBerryText);

            // Correct Answer line (if wrong)
            if (!record.isCorrect)
            {
                string correctLetter = ((char)('A' + record.correctOptionIndex)).ToString();
                string correctAnsStr = $"<color=#047857><b>Correct Answer:</b>  {correctLetter}. {record.CorrectOptionText}</color>";
                CreateReviewText(cardObj.transform, "CorrectAnswer", correctAnsStr, 15, FontStyles.Bold, ThemeColors.MenuBerryText);
            }

            // Explanation line
            if (!string.IsNullOrEmpty(record.explanation))
            {
                string explStr = $"<i>Tip: {record.explanation}</i>";
                CreateReviewText(cardObj.transform, "Explanation", explStr, 13, FontStyles.Italic, QuizMutedBerryText);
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
