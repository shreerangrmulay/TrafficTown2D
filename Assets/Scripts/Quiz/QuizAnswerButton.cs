using TrafficTown2D.UI;
using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace TrafficTown2D.Quiz
{
    [RequireComponent(typeof(Button))]
    public sealed class QuizAnswerButton : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Image buttonImage;
        [SerializeField] private Image letterBadgeImage;
        [SerializeField] private TMP_Text optionLabelText;
        [SerializeField] private TMP_Text optionLetterText;

        private Button button;
        private int optionIndex;
        private Action<int> onClickCallback;
        private string cachedLetter = "A";

        private static readonly Color NormalBtnColor = ThemeColors.White;
        private static readonly Color NormalBadgeColor = ThemeColors.Purple;
        private static readonly Color CorrectBtnColor = new Color32(0xDC, 0xFC, 0xE7, 0xFF);
        private static readonly Color CorrectBadgeColor = ThemeColors.GoGreen;
        private static readonly Color WrongBtnColor = new Color32(0xFE, 0xE2, 0xE2, 0xFF);
        private static readonly Color WrongBadgeColor = ThemeColors.StopRed;
        private static readonly Color DimBtnColor = new Color(0.93f, 0.93f, 0.93f, 1f);
        private static readonly Color DimBadgeColor = new Color(0.75f, 0.70f, 0.85f, 1f);

        private void Awake()
        {
            button = GetComponent<Button>();
            if (button != null)
            {
                button.transition = Selectable.Transition.None;
            }

            // Remove conflicting StickerButton if attached
            StickerButton oldSb = GetComponent<StickerButton>();
            if (oldSb != null) Destroy(oldSb);

            // Destroy any legacy child shadow that would render over the button face
            Transform childShadow = transform.Find("Shadow");
            if (childShadow != null) Destroy(childShadow.gameObject);

            if (buttonImage == null) buttonImage = GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.sprite = StickerAssetFactory.GetCard();
                buttonImage.type = Image.Type.Sliced;
                buttonImage.raycastTarget = true;
                buttonImage.color = NormalBtnColor;
            }

            // Clean up any legacy sibling shadows or conflicting objects
            if (transform.parent != null)
            {
                Transform oldS = transform.parent.Find(name + "_Shadow");
                if (oldS != null) Destroy(oldS.gameObject);
            }

            // Ensure native drop shadow on button
            Shadow shadow = GetComponent<Shadow>() ?? gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.09f, 0.09f, 0.09f, 0.75f);
            shadow.effectDistance = new Vector2(0f, -4f);

            if (letterBadgeImage == null)
            {
                Transform badgeT = transform.Find("LetterBadge");
                if (badgeT != null) letterBadgeImage = badgeT.GetComponent<Image>();
            }
            if (letterBadgeImage != null)
            {
                letterBadgeImage.sprite = StickerAssetFactory.GetCircle();
                letterBadgeImage.raycastTarget = false;
                letterBadgeImage.color = NormalBadgeColor;
            }

            if (optionLabelText == null)
            {
                Transform labelT = transform.Find("OptionText");
                if (labelT != null) optionLabelText = labelT.GetComponent<TMP_Text>();
            }
            if (optionLabelText != null)
            {
                optionLabelText.raycastTarget = false;
                optionLabelText.color = ThemeColors.Ink;
                optionLabelText.fontStyle = FontStyles.Bold;
            }

            if (optionLetterText == null)
            {
                Transform letterT = transform.Find("LetterBadge/LetterPrefix");
                if (letterT == null) letterT = transform.Find("LetterPrefix");
                if (letterT != null) optionLetterText = letterT.GetComponent<TMP_Text>();
            }
            if (optionLetterText != null)
            {
                optionLetterText.raycastTarget = false;
                optionLetterText.color = Color.white;
                optionLetterText.fontStyle = FontStyles.Bold;
            }

            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnButtonClicked);
        }

        public void EnsureSiblingShadow()
        {
            // Clean up any legacy sibling shadow so no dangling objects exist
            if (transform.parent != null)
            {
                Transform oldS = transform.parent.Find(name + "_Shadow");
                if (oldS != null) Destroy(oldS.gameObject);
            }

            Shadow shadow = GetComponent<Shadow>() ?? gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.09f, 0.09f, 0.09f, 0.75f);
            shadow.effectDistance = new Vector2(0f, -4f);
        }

        public void Setup(int index, string text, Action<int> callback)
        {
            optionIndex = index;
            onClickCallback = callback;
            cachedLetter = ((char)('A' + index)).ToString();

            if (optionLabelText != null)
            {
                optionLabelText.text = text;
            }

            ResetState();
        }

        public void ResetState()
        {
            if (button != null)
            {
                button.interactable = true;
            }

            if (buttonImage != null)
            {
                buttonImage.color = NormalBtnColor;
                buttonImage.raycastTarget = true;
            }

            if (letterBadgeImage != null)
            {
                letterBadgeImage.color = NormalBadgeColor;
            }

            if (optionLetterText != null)
            {
                optionLetterText.text = cachedLetter;
                optionLetterText.color = Color.white;
            }

            if (optionLabelText != null)
            {
                optionLabelText.color = ThemeColors.Ink;
            }
        }

        public void SetState(bool isSelected, bool isCorrect, bool revealCorrect)
        {
            if (button != null)
            {
                button.interactable = false;
            }

            if (buttonImage == null) return;

            if (isSelected)
            {
                if (isCorrect)
                {
                    buttonImage.color = CorrectBtnColor;
                    if (letterBadgeImage != null) letterBadgeImage.color = CorrectBadgeColor;
                    if (optionLetterText != null)
                    {
                        optionLetterText.text = cachedLetter;
                        optionLetterText.color = Color.white;
                    }
                    if (optionLabelText != null) optionLabelText.color = ThemeColors.Ink;
                }
                else
                {
                    buttonImage.color = WrongBtnColor;
                    if (letterBadgeImage != null) letterBadgeImage.color = WrongBadgeColor;
                    if (optionLetterText != null)
                    {
                        optionLetterText.text = cachedLetter;
                        optionLetterText.color = Color.white;
                    }
                    if (optionLabelText != null) optionLabelText.color = ThemeColors.Ink;
                }
            }
            else if (revealCorrect && isCorrect)
            {
                buttonImage.color = CorrectBtnColor;
                if (letterBadgeImage != null) letterBadgeImage.color = CorrectBadgeColor;
                if (optionLetterText != null)
                {
                    optionLetterText.text = cachedLetter;
                    optionLetterText.color = Color.white;
                }
                if (optionLabelText != null) optionLabelText.color = ThemeColors.Ink;
            }
            else
            {
                buttonImage.color = DimBtnColor;
                if (letterBadgeImage != null) letterBadgeImage.color = DimBadgeColor;
                if (optionLetterText != null)
                {
                    optionLetterText.text = cachedLetter;
                    optionLetterText.color = Color.white;
                }
                if (optionLabelText != null) optionLabelText.color = new Color(0.40f, 0.40f, 0.40f, 1f);
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null) button.interactable = interactable;
        }

        private void OnButtonClicked()
        {
            onClickCallback?.Invoke(optionIndex);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && button.interactable && buttonImage != null)
            {
                buttonImage.color = new Color(0.95f, 0.94f, 1f, 1f);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (button != null && button.interactable && buttonImage != null)
            {
                buttonImage.color = NormalBtnColor;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (button != null && button.interactable)
            {
                transform.localPosition += new Vector3(0f, -2f, 0f);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (button != null && button.interactable)
            {
                transform.localPosition -= new Vector3(0f, -2f, 0f);
            }
        }
    }
}
