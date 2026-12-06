#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using TrafficTown2D.Core;
using TrafficTown2D.Quiz;
using TrafficTown2D.UI;

namespace TrafficTown2D.Editor
{
    public static class QuizSetup
    {
        private const string QuizScenePath = "Assets/Scenes/Quiz.unity";
        private const string RoundedPanelSpritePath = "Assets/UI/RoundedPanel.png";
        private const string SignsFolderPath = "Assets/Resources/Signs";

        [MenuItem("TrafficTown/Setup Quiz")]
        public static void SetupQuiz()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play Mode before running TrafficTown -> Setup Quiz.");
                return;
            }

            EnsureAssetFolders();
            ConfigureSignSpriteImporters();

            Scene quizScene;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(QuizScenePath) == null)
            {
                quizScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(quizScene, QuizScenePath);
            }
            else
            {
                quizScene = EditorSceneManager.OpenScene(QuizScenePath, OpenSceneMode.Single);
            }

            if (!quizScene.IsValid())
            {
                Debug.LogError("Could not open Quiz scene at " + QuizScenePath);
                return;
            }

            EnsureCamera();
            EnsureEventSystem();
            SceneLoader sceneLoader = FindOrCreateSceneLoader();
            FindOrCreateGameManager();

            Canvas canvas = FindOrCreateCanvas();
            ClearChildren(canvas.transform);

            Sprite roundedPanelSprite = StickerAssetFactory.GetCard() ?? AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPanelSpritePath);

            // 1. Background
            GameObject bg = CreateUIPanel(canvas.transform, "Background", ThemeColors.MenuBlushCream);
            SetFullScreen(bg.GetComponent<RectTransform>());

            // 2. Header Panel
            GameObject headerPanel = CreateUIPanel(canvas.transform, "Header", ThemeColors.LightSkyMist, roundedPanelSprite);
            SetRect(headerPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(880f, 54f));
            StickerAssetFactory.ApplyCardOutline(headerPanel, ThemeColors.SkyBlue);
            AddShadow(headerPanel);

            TMP_Text titleText = CreateUIText(headerPanel.transform, "QuizTitle", "ROAD SAFETY QUIZ", 18, TextAlignmentOptions.MidlineLeft, new Vector2(260f, 36f), new Vector2(24f, 0f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            titleText.color = ThemeColors.LightTextInk;
            titleText.fontStyle = FontStyles.Bold;

            TMP_Text counterText = CreateUIText(headerPanel.transform, "QuestionCounter", "QUESTION 1 / 10", 18, TextAlignmentOptions.Center, new Vector2(260f, 36f), Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            counterText.color = ThemeColors.LightTextViolet;
            counterText.fontStyle = FontStyles.Bold;

            TMP_Text scoreText = CreateUIText(headerPanel.transform, "ScoreText", "SCORE: 0", 18, TextAlignmentOptions.MidlineRight, new Vector2(200f, 36f), new Vector2(-24f, 0f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            scoreText.color = ThemeColors.LightTextInk;
            scoreText.fontStyle = FontStyles.Bold;

            // 3. Progress Bar
            GameObject progressBg = CreateUIPanel(canvas.transform, "ProgressBarBg", ThemeColors.LightCardCream, StickerAssetFactory.GetProgressTrack() ?? roundedPanelSprite);
            SetRect(progressBg.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(880f, 10f));
            GetOrAdd<RectMask2D>(progressBg);

            GameObject progressFillObj = CreateUIPanel(progressBg.transform, "Fill", ThemeColors.MenuCandyPink, null);
            Image progressFillImage = progressFillObj.GetComponent<Image>();
            progressFillImage.sprite = null;
            progressFillImage.type = Image.Type.Filled;
            progressFillImage.fillMethod = Image.FillMethod.Horizontal;
            progressFillImage.fillAmount = 0.1f;
            SetFullScreen(progressFillObj.GetComponent<RectTransform>());

            // 4. Question Panel
            GameObject questionCard = CreateUIPanel(canvas.transform, "QuestionPanel", ThemeColors.LightCardCream, roundedPanelSprite);
            SetRect(questionCard.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(880f, 152f));
            StickerAssetFactory.ApplyCardOutline(questionCard, ThemeColors.MenuRoseOutline);
            AddShadow(questionCard);

            // Category tag badge
            GameObject categoryBadge = CreateUIPanel(questionCard.transform, "CategoryBadge", ThemeColors.LightLavender, StickerAssetFactory.GetPill() ?? roundedPanelSprite);
            SetRect(categoryBadge.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(310f, 26f));
            StickerAssetFactory.ApplyPillOutline(categoryBadge, ThemeColors.LightLavenderBorder);

            TMP_Text categoryText = CreateUIText(categoryBadge.transform, "Category", "TRAFFIC SIGNALS", 12, TextAlignmentOptions.Center, new Vector2(292f, 22f), Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            categoryText.color = ThemeColors.LightTextViolet;
            categoryText.fontStyle = FontStyles.Bold;
            categoryText.enableAutoSizing = true;
            categoryText.fontSizeMin = 9f;
            categoryText.fontSizeMax = 12f;

            // Sign container — top-right corner of question card
            GameObject signContainer = CreateUIPanel(questionCard.transform, "SignContainer", ThemeColors.LightSkyMist, roundedPanelSprite);
            SetRect(signContainer.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -14f), new Vector2(120f, 120f));
            StickerAssetFactory.ApplyCardOutline(signContainer, ThemeColors.SkyBlue);

            GameObject signImgObj = FindOrCreateChild(signContainer.transform, "SignImage");
            Image signImage = GetOrAdd<Image>(signImgObj);
            signImage.preserveAspect = true;
            signImage.raycastTarget = false;
            SetRect(signImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(82f, 82f));

            TMP_Text signLabel = CreateUIText(signContainer.transform, "SignLabel", "", 10, TextAlignmentOptions.Center, new Vector2(110f, 18f), new Vector2(0f, 6f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            signLabel.color = ThemeColors.MenuBerryText;
            signLabel.fontStyle = FontStyles.Bold;

            // Question text
            TMP_Text questionText = CreateUIText(questionCard.transform, "QuestionText", "What should you do when approaching a red traffic signal?", 20, TextAlignmentOptions.TopLeft, new Vector2(700f, 120f), new Vector2(24f, -48f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            questionText.color = ThemeColors.MenuBerryText;
            questionText.fontStyle = FontStyles.Bold;

            // 5. Answer Panel (4 Option Buttons stacked vertically)
            GameObject answerPanel = FindOrCreateChild(canvas.transform, "AnswerPanel");
            SetRect(answerPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(880f, 224f));

            QuizAnswerButton[] answerButtons = new QuizAnswerButton[4];
            float buttonHeight = 48f;
            float buttonSpacing = 8f;

            for (int i = 0; i < 4; i++)
            {
                float yPos = -i * (buttonHeight + buttonSpacing);
                GameObject btnObj = CreateUIPanel(answerPanel.transform, "AnswerButton" + (i + 1), ThemeColors.MenuSnowWhite, roundedPanelSprite);
                SetRect(btnObj.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, yPos), new Vector2(880f, buttonHeight));
                StickerAssetFactory.ApplyCardOutline(btnObj, ThemeColors.MenuRoseOutline);

                Image btnImg = btnObj.GetComponent<Image>();
                btnImg.raycastTarget = true;

                Button btn = GetOrAdd<Button>(btnObj);
                btn.targetGraphic = btnImg;
                btn.transition = Selectable.Transition.None;
                AddShadow(btnObj);

                // Letter Badge pill on left
                GameObject letterBadge = CreateUIPanel(btnObj.transform, "LetterBadge", ThemeColors.MenuBabyPink, StickerAssetFactory.GetCircle() ?? roundedPanelSprite);
                SetRect(letterBadge.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(36f, 36f));

                TMP_Text letterText = CreateUIText(letterBadge.transform, "LetterPrefix", ((char)('A' + i)).ToString(), 18, TextAlignmentOptions.Center, new Vector2(36f, 36f), Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                letterText.color = ThemeColors.MenuBerryText;
                letterText.fontStyle = FontStyles.Bold;

                // Option text inside the button
                TMP_Text optText = CreateUIText(btnObj.transform, "OptionText", "Option " + (i + 1), 16, TextAlignmentOptions.MidlineLeft, new Vector2(810f, 44f), new Vector2(58f, 0f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
                optText.color = ThemeColors.MenuBerryText;

                QuizAnswerButton answerBtnComponent = GetOrAdd<QuizAnswerButton>(btnObj);
                SetReference(answerBtnComponent, "buttonImage", btnImg);
                SetReference(answerBtnComponent, "letterBadgeImage", letterBadge.GetComponent<Image>());
                SetReference(answerBtnComponent, "optionLabelText", optText);
                SetReference(answerBtnComponent, "optionLetterText", letterText);
                answerButtons[i] = answerBtnComponent;
            }

            // 6. Feedback & Explanation Panel (hidden until answer selected)
            GameObject feedbackPanel = CreateUIPanel(canvas.transform, "FeedbackPanel", ThemeColors.MenuSnowWhite, roundedPanelSprite);
            SetRect(feedbackPanel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-150f, 60f), new Vector2(600f, 68f));
            StickerAssetFactory.ApplyCardOutline(feedbackPanel, ThemeColors.MenuRoseOutline);
            AddShadow(feedbackPanel);

            TMP_Text feedbackIcon = CreateUIText(feedbackPanel.transform, "FeedbackIcon", "OK Correct!", 16, TextAlignmentOptions.MidlineLeft, new Vector2(576f, 24f), new Vector2(18f, -10f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            feedbackIcon.color = ThemeColors.MenuBerryText;

            TMP_Text explanationText = CreateUIText(feedbackPanel.transform, "ExplanationText", "Explanation text goes here.", 13, TextAlignmentOptions.TopLeft, new Vector2(576f, 36f), new Vector2(18f, -36f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            explanationText.color = ThemeColors.MenuBerryText;
            feedbackPanel.SetActive(false);

            // 7. Next Question Button
            GameObject nextBtnObj = CreateUIPanel(canvas.transform, "NextButton", ThemeColors.LightPrimaryLavender, StickerAssetFactory.GetButtonPrimary() ?? roundedPanelSprite);
            SetRect(nextBtnObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(310f, 60f), new Vector2(280f, 68f));
            StickerAssetFactory.ApplyButtonOutline(nextBtnObj, ThemeColors.LightLavenderBorder, true);
            
            Image nextBtnImg = nextBtnObj.GetComponent<Image>();
            nextBtnImg.raycastTarget = true;

            Button nextButton = GetOrAdd<Button>(nextBtnObj);
            nextButton.targetGraphic = nextBtnImg;
            nextButton.transition = Selectable.Transition.None;
            AddShadow(nextBtnObj);

            TMP_Text nextBtnLabel = CreateUIText(nextBtnObj.transform, "Label", "NEXT QUESTION", 20, TextAlignmentOptions.Center, new Vector2(260f, 44f), Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            nextBtnLabel.color = ThemeColors.LightTextViolet;
            nextBtnLabel.fontStyle = FontStyles.Bold;

            // 8. Completion Panel Modal Overlay
            Color32 quizBackdrop = new Color32(0x3B, 0x10, 0x26, 0xBF);
            GameObject completionOverlay = CreateUIPanel(canvas.transform, "CompletionPanel", quizBackdrop);
            SetFullScreen(completionOverlay.GetComponent<RectTransform>());

            GameObject completionCard = CreateUIPanel(completionOverlay.transform, "CompletionCard", ThemeColors.MenuSnowWhite, roundedPanelSprite);
            SetRect(completionCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 510f));
            StickerAssetFactory.ApplyCardOutline(completionCard, ThemeColors.MenuRoseOutline);
            AddShadow(completionCard);

            TMP_Text completeHeader = CreateUIText(completionCard.transform, "Header", "QUIZ COMPLETE!", 28, TextAlignmentOptions.Center, new Vector2(480f, 40f), new Vector2(0f, 195f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            completeHeader.color = ThemeColors.MenuBerryText;
            completeHeader.fontStyle = FontStyles.Bold;

            TMP_Text finalScoreLabel = CreateUIText(completionCard.transform, "ScoreTitle", "YOUR FINAL SCORE", 13, TextAlignmentOptions.Center, new Vector2(260f, 20f), new Vector2(0f, 150f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            finalScoreLabel.color = new Color32(0x7D, 0x4A, 0x62, 0xFF);

            TMP_Text finalScoreText = CreateUIText(completionCard.transform, "FinalScore", "80 / 100", 42, TextAlignmentOptions.Center, new Vector2(300f, 50f), new Vector2(0f, 105f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            finalScoreText.color = ThemeColors.MenuBubblegumPink;
            finalScoreText.fontStyle = FontStyles.Bold;

            GameObject statsRow = CreateUIPanel(completionCard.transform, "StatisticsRow", Color.clear);
            SetRect(statsRow.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(430f, 75f));

            TMP_Text correctCountText = CreateStatCard(statsRow.transform, "CorrectCard", "CORRECT ANSWERS", "8", new Vector2(-110f, 0f), new Color32(0x04, 0x78, 0x57, 0xFF), ThemeColors.Emerald, roundedPanelSprite);
            TMP_Text wrongCountText = CreateStatCard(statsRow.transform, "WrongCard", "WRONG ANSWERS", "2", new Vector2(110f, 0f), new Color32(0xB9, 0x1C, 0x1C, 0xFF), ThemeColors.Crimson, roundedPanelSprite);

            TMP_Text perfMsgText = CreateUIText(completionCard.transform, "PerformanceMessage", "Great job! Keep practicing your traffic rules.", 15, TextAlignmentOptions.Center, new Vector2(460f, 45f), new Vector2(0f, -45f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            perfMsgText.color = ThemeColors.MenuBerryText;
            perfMsgText.fontStyle = FontStyles.Bold;

            // Prominent "Review Answers / Question List" button
            Button reviewBtn = GetOrAddChildButton(completionCard.transform, "ReviewButton", "REVIEW ALL ANSWERS", new Vector2(0f, -125f), roundedPanelSprite, ThemeColors.MenuBubblegumPink, ThemeColors.MenuSnowWhite, ThemeColors.MenuSnowWhite, true);
            RectTransform reviewR = reviewBtn.GetComponent<RectTransform>();
            reviewR.sizeDelta = new Vector2(340f, 46f);

            Button retryBtn = GetOrAddChildButton(completionCard.transform, "RetryButton", "RETRY QUIZ", new Vector2(-115f, -190f), roundedPanelSprite, ThemeColors.MenuBlushCream, ThemeColors.MenuRoseOutline, ThemeColors.MenuBerryText, false);
            RectTransform retryR = retryBtn.GetComponent<RectTransform>();
            retryR.sizeDelta = new Vector2(200f, 46f);

            Button menuBtn = GetOrAddChildButton(completionCard.transform, "MainMenuButton", "MAIN MENU", new Vector2(115f, -190f), roundedPanelSprite, ThemeColors.MenuSnowWhite, ThemeColors.MenuRoseOutline, ThemeColors.MenuBerryText, false);
            RectTransform menuR = menuBtn.GetComponent<RectTransform>();
            menuR.sizeDelta = new Vector2(200f, 46f);

            // 9. Review Panel Modal Overlay
            GameObject reviewOverlay = CreateUIPanel(canvas.transform, "ReviewPanel", quizBackdrop);
            SetFullScreen(reviewOverlay.GetComponent<RectTransform>());

            GameObject reviewCard = CreateUIPanel(reviewOverlay.transform, "ReviewCard", ThemeColors.MenuBabyPink, roundedPanelSprite);
            SetRect(reviewCard.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 640f));
            StickerAssetFactory.ApplyCardOutline(reviewCard, ThemeColors.MenuRoseOutline);
            AddShadow(reviewCard);

            TMP_Text reviewTitle = CreateUIText(reviewCard.transform, "Title", "QUESTION LIST & REVIEW", 22, TextAlignmentOptions.Center, new Vector2(500f, 32f), new Vector2(0f, 285f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            reviewTitle.color = ThemeColors.MenuBerryText;
            reviewTitle.fontStyle = FontStyles.Bold;

            TMP_Text reviewScoreSummary = CreateUIText(reviewCard.transform, "ScoreSummary", "Score: 0 / 100", 15, TextAlignmentOptions.Center, new Vector2(500f, 24f), new Vector2(0f, 255f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            reviewScoreSummary.color = ThemeColors.MenuBerryText;

            // Scroll View for question cards
            GameObject scrollView = FindOrCreateChild(reviewCard.transform, "ScrollView");
            SetRect(scrollView.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 5f), new Vector2(900f, 460f));
            ScrollRect scrollRect = GetOrAdd<ScrollRect>(scrollView);
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;

            // Viewport
            GameObject viewport = CreateUIPanel(scrollView.transform, "Viewport", Color.clear);
            SetFullScreen(viewport.GetComponent<RectTransform>());
            GetOrAdd<RectMask2D>(viewport);
            scrollRect.viewport = viewport.GetComponent<RectTransform>();

            // Content
            GameObject content = FindOrCreateChild(viewport.transform, "Content");
            RectTransform contentRT = content.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0f, 1f);
            contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.anchoredPosition = Vector2.zero;
            contentRT.sizeDelta = new Vector2(0f, 100f);

            VerticalLayoutGroup contentVLG = GetOrAdd<VerticalLayoutGroup>(content);
            contentVLG.padding = new RectOffset(12, 12, 12, 12);
            contentVLG.spacing = 10;
            contentVLG.childControlWidth = true;
            contentVLG.childControlHeight = false;
            contentVLG.childForceExpandWidth = true;
            contentVLG.childForceExpandHeight = false;

            ContentSizeFitter contentCSF = GetOrAdd<ContentSizeFitter>(content);
            contentCSF.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.content = contentRT;

            // Bottom action buttons in review
            Button closeReviewBtn = GetOrAddChildButton(reviewCard.transform, "CloseReviewButton", "← BACK TO RESULTS", new Vector2(-130f, -285f), roundedPanelSprite, ThemeColors.MenuBubblegumPink, ThemeColors.MenuSnowWhite, ThemeColors.MenuSnowWhite, true);
            closeReviewBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 44f);

            Button revMenuBtn = GetOrAddChildButton(reviewCard.transform, "ReviewMenuButton", "MAIN MENU", new Vector2(130f, -285f), roundedPanelSprite, ThemeColors.MenuSnowWhite, ThemeColors.MenuRoseOutline, ThemeColors.MenuBerryText, false);
            revMenuBtn.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 44f);

            reviewOverlay.SetActive(false);

            // 10. Wire Components on UI Controller and Quiz Manager
            QuizUIController uiController = GetOrAdd<QuizUIController>(canvas.gameObject);

            SetReference(uiController, "questionCounterText", counterText);
            SetReference(uiController, "scoreText", scoreText);
            SetReference(uiController, "progressBarFill", progressFillImage);
            SetReference(uiController, "categoryText", categoryText);
            SetReference(uiController, "questionText", questionText);
            SetReference(uiController, "signContainer", signContainer);
            SetReference(uiController, "signImage", signImage);
            SetReference(uiController, "signLabelText", signLabel);
            SetObjectArray(uiController, "answerButtons", answerButtons);
            SetReference(uiController, "feedbackPanel", feedbackPanel);
            SetReference(uiController, "feedbackIconText", feedbackIcon);
            SetReference(uiController, "explanationText", explanationText);
            SetReference(uiController, "nextButton", nextButton);
            SetReference(uiController, "completionOverlay", completionOverlay);
            SetReference(uiController, "finalScoreText", finalScoreText);
            SetReference(uiController, "correctCountText", correctCountText);
            SetReference(uiController, "wrongCountText", wrongCountText);
            SetReference(uiController, "performanceMessageText", perfMsgText);
            SetReference(uiController, "reviewButton", reviewBtn);
            SetReference(uiController, "retryButton", retryBtn);
            SetReference(uiController, "mainMenuButton", menuBtn);

            SetReference(uiController, "reviewOverlay", reviewOverlay);
            SetReference(uiController, "reviewScoreSummaryText", reviewScoreSummary);
            SetReference(uiController, "reviewContentContainer", content.transform);
            SetReference(uiController, "closeReviewButton", closeReviewBtn);
            SetReference(uiController, "reviewRetryButton", retryBtn);
            SetReference(uiController, "reviewMainMenuButton", revMenuBtn);

            QuizManager quizManager = GetOrAdd<QuizManager>(FindOrCreate("QuizManager"));
            SetReference(quizManager, "uiController", uiController);
            SetReference(quizManager, "sceneLoader", sceneLoader);

            completionOverlay.SetActive(false);
            reviewOverlay.SetActive(false);

            EnsureBuildSettingsScenes();

            EditorSceneManager.MarkSceneDirty(quizScene);
            EditorSceneManager.SaveScene(quizScene);
            Selection.activeGameObject = canvas.gameObject;
            Debug.Log("TrafficTown Quiz setup completed successfully!");
        }

        private static void EnsureCamera()
        {
            Camera camera = Object.FindAnyObjectByType<Camera>();
            if (camera == null) camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.backgroundColor = ThemeColors.MenuBabyPink;
            camera.tag = "MainCamera";
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject("EventSystem");
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
            }

            var inputSystemModule = eventSystem.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            var standaloneModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (inputSystemModule == null && standaloneModule == null)
            {
                eventSystem.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }

        private static Canvas FindOrCreateCanvas()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObject = new GameObject("Canvas");
                canvas = canvasObject.AddComponent<Canvas>();
                canvasObject.AddComponent<CanvasScaler>();
                canvasObject.AddComponent<GraphicRaycaster>();
            }

            canvas.name = "Canvas";
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            if (canvas.GetComponent<GraphicRaycaster>() == null)
            {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            return canvas;
        }

        private static SceneLoader FindOrCreateSceneLoader()
        {
            SceneLoader sceneLoader = Object.FindAnyObjectByType<SceneLoader>();
            if (sceneLoader != null) return sceneLoader;

            GameObject services = GameObject.Find("MainMenu Services");
            if (services == null) services = new GameObject("MainMenu Services");
            return services.AddComponent<SceneLoader>();
        }

        private static GameManager FindOrCreateGameManager()
        {
            GameManager gameManager = Object.FindAnyObjectByType<GameManager>();
            if (gameManager != null) return gameManager;

            GameObject services = GameObject.Find("MainMenu Services");
            if (services == null) services = new GameObject("MainMenu Services");
            return services.AddComponent<GameManager>();
        }

        private static void EnsureBuildSettingsScenes()
        {
            BuildSettingsUtility.EnsureAllScenesInBuildSettings();
        }

        private static GameObject FindOrCreateChild(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null) return child.gameObject;

            GameObject childObject = new GameObject(childName, typeof(RectTransform));
            childObject.transform.SetParent(parent, false);
            return childObject;
        }

        private static GameObject FindOrCreate(string name)
        {
            GameObject found = GameObject.Find(name);
            return found != null ? found : new GameObject(name);
        }

        private static GameObject CreateUIPanel(Transform parent, string name, Color color, Sprite sprite = null)
        {
            GameObject panel = FindOrCreateChild(parent, name);
            Image image = GetOrAdd<Image>(panel);
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return panel;
        }

        private static TextMeshProUGUI CreateUIText(Transform parent, string name, string value, int size, TextAlignmentOptions alignment, Vector2 dimensions, Vector2 position, Vector2 anchor, Vector2 pivot)
        {
            GameObject textObject = FindOrCreateChild(parent, name);
            TextMeshProUGUI text = GetOrAdd<TextMeshProUGUI>(textObject);
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.enableWordWrapping = true;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            SetRect(text.rectTransform, anchor, anchor, pivot, position, dimensions);
            return text;
        }

        private static TextMeshProUGUI CreateUIText(Transform parent, string name, string value, int size, TextAlignmentOptions alignment, Vector2 dimensions, Vector2 position, Vector2 anchor)
        {
            return CreateUIText(parent, name, value, size, alignment, dimensions, position, anchor, anchor);
        }

        private static TMP_Text CreateStatCard(Transform parent, string name, string label, string value, Vector2 position, Color accentColor, Color borderColor, Sprite sprite)
        {
            GameObject card = CreateUIPanel(parent, name, ThemeColors.MenuBlushCream, sprite);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(190f, 75f));
            StickerAssetFactory.ApplyCardOutline(card, borderColor);

            TMP_Text labelText = CreateUIText(card.transform, "Label", label, 12, TextAlignmentOptions.Center, new Vector2(170f, 20f), new Vector2(0f, 15f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            labelText.color = ThemeColors.MenuBerryText;
            labelText.fontStyle = FontStyles.Bold;

            TMP_Text valueText = CreateUIText(card.transform, "Value", value, 28, TextAlignmentOptions.Center, new Vector2(120f, 32f), new Vector2(0f, -14f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            valueText.color = accentColor;
            valueText.fontStyle = FontStyles.Bold;
            return valueText;
        }

        private static Button GetOrAddChildButton(Transform parent, string name, string label, Vector2 position, Sprite sprite, Color fillColor, Color outlineColor, Color textColor, bool isPrimary)
        {
            GameObject btnObj = CreateUIPanel(parent, name, fillColor, sprite);
            SetRect(btnObj.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(200f, 48f));
            StickerAssetFactory.ApplyButtonOutline(btnObj, outlineColor, isPrimary);
            
            Image btnImg = btnObj.GetComponent<Image>();
            btnImg.raycastTarget = true;

            Button button = GetOrAdd<Button>(btnObj);
            button.targetGraphic = btnImg;
            button.transition = Selectable.Transition.None;
            AddShadow(btnObj);

            TMP_Text labelText = CreateUIText(btnObj.transform, "Text", label, 15, TextAlignmentOptions.Center, new Vector2(180f, 36f), Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            labelText.color = textColor;
            labelText.fontStyle = FontStyles.Bold;
            return button;
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        private static void SetFullScreen(RectTransform rectTransform)
        {
            SetRect(rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private static void SetRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.pivot = pivot;
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = size;
            rectTransform.localScale = Vector3.one;
        }

        private static void SetRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            SetRect(rectTransform, anchorMin, anchorMax, new Vector2(anchorMin.x, anchorMin.y), position, size);
        }

        private static void AddShadow(GameObject objectRoot)
        {
            Shadow shadow = GetOrAdd<Shadow>(objectRoot);
            shadow.effectColor = new Color(0.78f, 0.29f, 0.50f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -4f);
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        private static void EnsureAssetFolders()
        {
            string[] folders = { "Assets/Scenes", "Assets/JSON", "Assets/Resources", "Assets/Resources/Signs", "Assets/UI" };
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }
        }

        private static void ConfigureSignSpriteImporters()
        {
            if (!Directory.Exists(SignsFolderPath)) return;
            string[] signFiles = Directory.GetFiles(SignsFolderPath, "*.png");
            bool modified = false;
            foreach (string file in signFiles)
            {
                string assetPath = file.Replace('\\', '/');
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single))
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                    modified = true;
                }
            }
            if (modified)
            {
                AssetDatabase.Refresh();
            }
        }

        private static void SetReference(Object target, string fieldName, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty prop = serialized.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetObjectArray(Object target, string fieldName, Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty prop = serialized.FindProperty(fieldName);
            if (prop != null)
            {
                prop.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
#endif
