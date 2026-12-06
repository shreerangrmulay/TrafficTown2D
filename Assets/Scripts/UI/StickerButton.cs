using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Implements the "Sticker" button interaction physics from the spec:
    /// - Pressed: Button face moves down by shadowOffset and shadow disappears.
    /// - Hover: Slight lift of 2px.
    /// - Disabled: Ink at 10% fill, Ink at 55% text, shadow disabled.
    /// - Supports PrimaryButton (shadow 8px), SecondaryButton (shadow 6px), IconButton (shadow 5px), KeyCap (shadow 3px).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class StickerButton : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler,
        ISelectHandler, IDeselectHandler
    {
        [Header("References")]
        [SerializeField] private RectTransform faceTransform;
        [SerializeField] private GameObject shadowObject;
        [SerializeField] private Image faceImage;
        [SerializeField] private TMP_Text labelText;

        [Header("Sticker Physics")]
        [SerializeField] private float shadowOffset = 8f;
        [SerializeField] private float hoverLift = 2f;

        [Header("Normal Colors")]
        [SerializeField] private Color normalFillColor = new Color32(0xFF, 0xFD, 0xFC, 0xF5);
        [SerializeField] private Color normalTextColor = new Color32(0x1E, 0x29, 0x3B, 0xFF);
        [SerializeField] private Color disabledFillColor = new Color32(0xF1, 0xF5, 0xF9, 0xCC);
        [SerializeField] private Color disabledTextColor = new Color32(0x64, 0x74, 0x8B, 0xFF);

        private Vector2 baseFacePosition = Vector2.zero;
        private bool isPointerOver = false;
        private bool isPressed = false;
        private bool isSelected = false;
        private Button button;

        public float ShadowOffset
        {
            get => shadowOffset;
            set => shadowOffset = value;
        }

        public RectTransform FaceTransform => faceTransform;
        public GameObject ShadowObject => shadowObject;

        private void Awake()
        {
            button = GetComponent<Button>();
            ResolveHierarchyReferences();
        }

        private void OnEnable()
        {
            ResolveHierarchyReferences();
            isPointerOver = false;
            isPressed = false;
            isSelected = false;
            UpdateVisualState();
        }

        public void Configure(RectTransform face, GameObject shadow, Image faceImg, TMP_Text text, float offset, Color fill, Color txtColor)
        {
            faceTransform = face;
            shadowObject = shadow;
            faceImage = faceImg;
            labelText = text;
            shadowOffset = offset;
            normalFillColor = fill;
            normalTextColor = txtColor;
            if (faceTransform != null) baseFacePosition = Vector2.zero;
            UpdateVisualState();
        }

        public void ConfigureDisabledColors(Color disabledFill, Color disabledTxt)
        {
            disabledFillColor = disabledFill;
            disabledTextColor = disabledTxt;
            UpdateVisualState();
        }

        public void Configure(RectTransform shadow, RectTransform face, float offset)
        {
            faceTransform = face;
            shadowObject = shadow != null ? shadow.gameObject : null;
            shadowOffset = offset;
            if (face != null)
            {
                faceImage = face.GetComponent<Image>();
                labelText = face.GetComponentInChildren<TMP_Text>();
                if (faceImage != null) normalFillColor = faceImage.color;
                if (labelText != null) normalTextColor = labelText.color;
            }
            if (faceTransform != null) baseFacePosition = Vector2.zero;
            UpdateVisualState();
        }

        public void Configure(RectTransform shadow, RectTransform face, float offset, Color fill, Color txtColor)
        {
            faceTransform = face;
            shadowObject = shadow != null ? shadow.gameObject : null;
            shadowOffset = offset;
            faceImage = face != null ? face.GetComponent<Image>() : null;
            labelText = face != null ? face.GetComponentInChildren<TMP_Text>() : null;
            normalFillColor = fill;
            normalTextColor = txtColor;
            if (faceTransform != null) baseFacePosition = Vector2.zero;
            UpdateVisualState();
        }

        private void ResolveHierarchyReferences()
        {
            if (faceTransform == null)
            {
                Transform face = transform.Find("Face");
                if (face != null) faceTransform = face.GetComponent<RectTransform>();
                else faceTransform = GetComponent<RectTransform>();
            }

            if (shadowObject == null)
            {
                Transform shadow = transform.Find("Shadow");
                if (shadow != null) shadowObject = shadow.gameObject;
            }

            if (faceImage == null && faceTransform != null)
            {
                faceImage = faceTransform.GetComponent<Image>();
            }

            if (labelText == null && faceTransform != null)
            {
                labelText = faceTransform.GetComponentInChildren<TMP_Text>(true);
            }

            if (faceTransform != null && faceTransform != transform)
            {
                baseFacePosition = Vector2.zero;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (button != null && !button.interactable) return;
            isPointerOver = true;
            UpdateVisualState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isPointerOver = false;
            UpdateVisualState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (button != null && !button.interactable) return;
            isPressed = true;
            UpdateVisualState();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            UpdateVisualState();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (button != null && !button.interactable) return;
            isSelected = true;
            UpdateVisualState();
        }

        public void OnDeselect(BaseEventData eventData)
        {
            isSelected = false;
            UpdateVisualState();
        }

        public void UpdateVisualState()
        {
            if (faceTransform == null) return;

            bool interactable = button == null || button.interactable;

            if (!interactable)
            {
                // Disabled: Muted Slate fill, Muted Slate text, no shadow
                if (faceTransform != transform)
                {
                    faceTransform.anchoredPosition = baseFacePosition;
                }
                if (shadowObject != null) shadowObject.SetActive(false);
                if (faceImage != null)
                {
                    faceImage.color = disabledFillColor;
                }
                if (labelText != null)
                {
                    labelText.color = disabledTextColor;
                }
                return;
            }

            // Restore normal colors if interactable
            if (faceImage != null) faceImage.color = normalFillColor;
            if (labelText != null) labelText.color = normalTextColor;

            if (isPressed)
            {
                // Pressed: moves down by shadowOffset and shadow disappears
                if (faceTransform != transform)
                {
                    faceTransform.anchoredPosition = baseFacePosition + new Vector2(0f, -shadowOffset);
                }
                if (shadowObject != null) shadowObject.SetActive(false);
            }
            else if (isPointerOver || isSelected)
            {
                // Hover: slight lift of 2px
                if (faceTransform != transform)
                {
                    faceTransform.anchoredPosition = baseFacePosition + new Vector2(0f, hoverLift);
                }
                if (shadowObject != null) shadowObject.SetActive(true);
            }
            else
            {
                // Normal
                if (faceTransform != transform)
                {
                    faceTransform.anchoredPosition = baseFacePosition;
                }
                if (shadowObject != null) shadowObject.SetActive(true);
            }
        }
    }
}
