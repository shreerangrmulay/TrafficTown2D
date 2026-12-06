using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TrafficTown2D.Gameplay;
using TrafficTown2D.Quiz;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Sticker-styled End-of-Level 3-Question Quiz overlay for Level 11.
    /// Presents the 3 Section 129 Helmet, Pull-Out Indicator & 40 km/h Checkpoint questions
    /// from QuizQuestionDatabase before transitioning into the Level Complete celebration modal.
    /// </summary>
    public class Level11EndQuizModal : MonoBehaviour
    {
        private GameObject modalRoot;
        private TMP_Text pillLabel;
        private TMP_Text questionText;
        private TMP_Text explanationText;
        private Button nextButton;
        private TMP_Text nextButtonLabel;
        private readonly Button[] optionButtons = new Button[4];
        private readonly Image[] optionImages = new Image[4];
        private readonly TMP_Text[] optionLabels = new TMP_Text[4];

        private List<QuizQuestionData> questions;
        private int currentIndex;
        private bool answeredCurrent;
        private Action onQuizFinished;
        private ScoreManager scoreManager;

        private int activeLevelNumber = 11;

        public void OpenQuiz(Transform canvasParent, ScoreManager scoreMgr, Action onFinished, int levelNumber = 11)
        {
            activeLevelNumber = levelNumber;
            scoreManager = scoreMgr;
            onQuizFinished = onFinished;
            questions = levelNumber == 14
                ? QuizQuestionDatabase.GetLevel14Questions()
                : (levelNumber == 13
                    ? QuizQuestionDatabase.GetLevel13Questions()
                    : (levelNumber == 12
                        ? QuizQuestionDatabase.GetLevel12Questions()
                        : QuizQuestionDatabase.GetLevel11Questions()));
            currentIndex = 0;

            if (modalRoot == null)
            {
                BuildStickerModal(canvasParent);
            }

            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            Time.timeScale = 0f;
            DisplayQuestion();
        }

        private void BuildStickerModal(Transform parent)
        {
            var (root, cardFace) = StickerHUDHelper.CreateModalBase(parent, "Level11EndQuizModal", 510f, 680f);
            modalRoot = root;

            TMP_FontAsset font = StickerHUDHelper.GetFont();

            // Header Pill
            GameObject pill = new GameObject("QuizPill", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(cardFace, false);
            RectTransform pr = pill.GetComponent<RectTransform>();
            StickerHUDHelper.SetRect(pr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(320f, 28f));
            Image pImg = pill.GetComponent<Image>();
            pImg.sprite = StickerAssetFactory.GetPill();
            pImg.type = Image.Type.Sliced;
            pImg.color = ThemeColors.LightLavender;
            pImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(pill, ThemeColors.LightLavenderBorder);

            pillLabel = CreateText(pill.transform, "PillText", "LEVEL 11 SAFETY QUIZ • 1 / 3", 13f, TextAlignmentOptions.Center, ThemeColors.LightTextViolet, FontStyles.Bold, font);
            StickerHUDHelper.SetFullScreen(pillLabel.rectTransform);

            // Question Body
            questionText = CreateText(cardFace, "QuestionText", "", 17f, TextAlignmentOptions.TopLeft, ThemeColors.LightTextInk, FontStyles.Bold, font);
            StickerHUDHelper.SetRect(questionText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(620f, 68f));
            questionText.rectTransform.pivot = new Vector2(0.5f, 1f);

            // 4 Option Buttons (A-D)
            string[] letters = { "A", "B", "C", "D" };
            for (int i = 0; i < 4; i++)
            {
                int captured = i;
                Button btn = StickerHUDHelper.CreateSecondaryButton(
                    cardFace,
                    $"OptionBtn_{i}",
                    $"{letters[i]}) Option",
                    letters[i],
                    new Vector2(0f, -158f - i * 54f),
                    () => OnOptionChosen(captured),
                    new Vector2(620f, 46f),
                    13.5f);

                Navigation nav = btn.navigation;
                nav.mode = Navigation.Mode.None;
                btn.navigation = nav;

                optionButtons[i] = btn;
                optionImages[i] = btn.GetComponent<Image>();
                TMP_Text label = FindMainButtonLabel(btn.transform);
                if (label != null)
                {
                    label.alignment = TextAlignmentOptions.Left;
                    label.textWrappingMode = TextWrappingModes.Normal;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                }
                optionLabels[i] = label;
            }

            // Feedback Explanation
            explanationText = CreateText(cardFace, "ExplanationText", "", 13f, TextAlignmentOptions.Center, ThemeColors.LightTextMuted, FontStyles.Bold, font);
            StickerHUDHelper.SetRect(explanationText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -384f), new Vector2(620f, 44f));
            explanationText.rectTransform.pivot = new Vector2(0.5f, 1f);

            // Next / Finish Button
            nextButton = StickerHUDHelper.CreatePrimaryButton(
                cardFace,
                "NextQuizBtn",
                "NEXT QUESTION",
                new Vector2(0f, -464f),
                OnNextClicked,
                new Vector2(310f, 44f),
                15f);
            nextButtonLabel = nextButton.GetComponentInChildren<TMP_Text>(true);
        }

        private void DisplayQuestion()
        {
            if (questions == null || currentIndex >= questions.Count)
            {
                modalRoot.SetActive(false);
                onQuizFinished?.Invoke();
                return;
            }

            answeredCurrent = false;
            QuizQuestionData q = questions[currentIndex];
            string[] letters = { "A", "B", "C", "D" };

            if (pillLabel != null) pillLabel.text = $"LEVEL {activeLevelNumber} SAFETY QUIZ • {currentIndex + 1} / {questions.Count}";
            if (questionText != null) questionText.text = q.question;
            if (explanationText != null)
            {
                explanationText.color = ThemeColors.LightTextMuted;
                explanationText.text = "Select the safest legal option above.";
            }

            for (int i = 0; i < 4; i++)
            {
                if (optionImages[i] != null) optionImages[i].color = ThemeColors.LightSkyMist;
                if (optionButtons[i] != null) optionButtons[i].interactable = true;
                if (optionLabels[i] != null)
                {
                    string opt = (q.options != null && i < q.options.Length) ? q.options[i] : "";
                    optionLabels[i].text = $"{letters[i]}) {opt}";
                    optionLabels[i].color = ThemeColors.LightTextInk;
                }
            }

            if (nextButton != null) nextButton.interactable = false;
            if (nextButtonLabel != null)
            {
                nextButtonLabel.text = currentIndex == questions.Count - 1 ? $"COMPLETE LEVEL {activeLevelNumber}" : "NEXT QUESTION";
            }

            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void OnOptionChosen(int index)
        {
            if (answeredCurrent || questions == null || currentIndex >= questions.Count) return;
            answeredCurrent = true;

            QuizQuestionData q = questions[currentIndex];
            bool correct = index == q.correctAnswer;

            if (correct && scoreManager != null)
            {
                scoreManager.RewardSafeAction(10);
            }

            for (int i = 0; i < 4; i++)
            {
                if (optionButtons[i] != null) optionButtons[i].interactable = false;
                if (optionImages[i] == null) continue;

                if (i == q.correctAnswer)
                {
                    optionImages[i].color = ThemeColors.LightMint;
                    if (optionLabels[i] != null) optionLabels[i].color = ThemeColors.LightTextPositive;
                }
                else if (i == index)
                {
                    optionImages[i].color = ThemeColors.LightCoral;
                    if (optionLabels[i] != null) optionLabels[i].color = ThemeColors.LightTextDanger;
                }
            }

            if (explanationText != null)
            {
                explanationText.color = correct ? ThemeColors.LightTextPositive : ThemeColors.LightTextDanger;
                explanationText.text = (correct ? "[CORRECT +10 pts] " : "[REVIEW RULE] ") + q.explanation;
            }

            if (nextButton != null) nextButton.interactable = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void OnNextClicked()
        {
            if (!answeredCurrent) return;
            currentIndex++;
            DisplayQuestion();
        }

        private static TMP_Text FindMainButtonLabel(Transform faceTr)
        {
            TMP_Text[] all = faceTr.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "Label" || all[i].name == "Text") return all[i];
            }
            return all.Length > 0 ? all[all.Length - 1] : null;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color, FontStyles style, TMP_FontAsset font)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TMP_Text tmp = go.GetComponent<TMP_Text>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
