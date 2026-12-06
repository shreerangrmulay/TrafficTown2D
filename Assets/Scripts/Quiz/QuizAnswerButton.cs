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
        private bool isPressed;

        private static readonly Color NormalBtnColor = ThemeColors.LightCardCream;
        private static readonly Color HoverBtnColor = ThemeColors.MenuBlushCream;
        private static readonly Color NormalBadgeColor = ThemeColors.MenuBabyPink;
        private static readonly Color NormalTextColor = ThemeColors.LightTextInk;

        private static readonly Color CorrectBtnColor = ThemeColors.LightMint;
        private static readonly Color CorrectBadgeColor = new Color32(0xA7, 0xF3, 0xD0, 0xFF);
        private static readonly Color CorrectTextColor = ThemeColors.LightTextPositive;

        private static readonly Color WrongBtnColor = new Color32(0xFE, 0xCA, 0xCA, 0xFF);
        private static readonly Color WrongBadgeColor = new Color32(0xFC, 0xA5, 0xA5, 0xFF);
        private static readonly Color WrongTextColor = ThemeColors.LightTextDanger;

        private static readonly Color DimBtnColor = new Color32(0xF1, 0xF5, 0xF9, 0xFF);
        private static readonly Color DimBadgeColor = new Color32(0xE2, 0xE8, 0xF0, 0xFF);
        private static readonly Color DimTextColor = ThemeColors.LightTextDisabled;

        private static readonly Color SoftRoseShadow = new Color(0.78f, 0.29f, 0.50f, 0.28f);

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
            StickerAssetFactory.ApplyCardOutline(gameObject, ThemeColors.MenuRoseOutline);

            // Clean up any legacy sibling shadows or conflicting objects
            if (transform.parent != null)
            {
                Transform oldS = transform.parent.Find(name + "_Shadow");
                if (oldS != null) Destroy(oldS.gameObject);
            }

            // Ensure native drop shadow on button
            Shadow shadow = GetComponent<Shadow>() ?? gameObject.AddComponent<Shadow>();
            shadow.effectColor = SoftRoseShadow;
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
                optionLabelText.color = NormalTextColor;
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
                optionLetterText.color = NormalTextColor;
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
            shadow.effectColor = SoftRoseShadow;
            shadow.effectDistance = new Vector2(0f, -4f);
        }

        public void SetCallback(Action<int> callback)
        {
            onClickCallback = callback;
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

            if (isPressed)
            {
                transform.localPosition -= new Vector3(0f, -2f, 0f);
                isPressed = false;
            }

            if (buttonImage != null)
            {
                buttonImage.color = NormalBtnColor;
                buttonImage.raycastTarget = true;
            }
            StickerAssetFactory.ApplyCardOutline(gameObject, ThemeColors.MenuRoseOutline);

            if (letterBadgeImage != null)
            {
                letterBadgeImage.color = NormalBadgeColor;
            }

            if (optionLetterText != null)
            {
                optionLetterText.text = cachedLetter;
                optionLetterText.color = NormalTextColor;
            }

            if (optionLabelText != null)
            {
                optionLabelText.color = NormalTextColor;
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
                    StickerAssetFactory.ApplyCardOutline(gameObject, ThemeColors.Emerald);
                    if (letterBadgeImage != null) letterBadgeImage.color = CorrectBadgeColor;
                    if (optionLetterText != null)
                    {
                        optionLetterText.text = cachedLetter;
                        optionLetterText.color = CorrectTextColor;
                    }
                    if (optionLabelText != null) optionLabelText.color = CorrectTextColor;
                }
                else
                {
                    buttonImage.color = WrongBtnColor;
                    StickerAssetFactory.ApplyCardOutline(gameObject, ThemeColors.Crimson);
                    if (letterBadgeImage != null) letterBadgeImage.color = WrongBadgeColor;
                    if (optionLetterText != null)
                    {
                        optionLetterText.text = cachedLetter;
                        optionLetterText.color = WrongTextColor;
                    }
                    if (optionLabelText != null) optionLabelText.color = WrongTextColor;
                }
            }
            else if (revealCorrect && isCorrect)
            {
                buttonImage.color = CorrectBtnColor;
                StickerAssetFactory.ApplyCardOutline(gameObject, ThemeColors.Emerald);
                if (letterBadgeImage != null) letterBadgeImage.color = CorrectBadgeColor;
                if (optionLetterText != null)
                {
                    optionLetterText.text = cachedLetter;
                    optionLetterText.color = CorrectTextColor;
                }
                if (optionLabelText != null) optionLabelText.color = CorrectTextColor;
            }
            else
            {
                buttonImage.color = DimBtnColor;
                StickerAssetFactory.ApplyCardOutline(gameObject, new Color32(0xCB, 0xD5, 0xE1, 0xFF));
                if (letterBadgeImage != null) letterBadgeImage.color = DimBadgeColor;
                if (optionLetterText != null)
                {
                    optionLetterText.text = cachedLetter;
                    optionLetterText.color = DimTextColor;
                }
                if (optionLabelText != null) optionLabelText.color = DimTextColor;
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
                buttonImage.color = HoverBtnColor;
                StickerAssetFactory.ApplyCardOutline(gameObject, ThemeColors.MenuBubblegumPink);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (button != null && button.interactable && buttonImage != null)
            {
                buttonImage.color = NormalBtnColor;
                StickerAssetFactory.ApplyCardOutline(gameObject, ThemeColors.MenuRoseOutline);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (button != null && button.interactable && !isPressed)
            {
                isPressed = true;
                transform.localPosition += new Vector3(0f, -2f, 0f);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (isPressed)
            {
                isPressed = false;
                transform.localPosition -= new Vector3(0f, -2f, 0f);
            }
        }
    }
}
