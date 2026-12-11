using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TrafficTown2D.UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class AnimatedUIButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.04f;
        [SerializeField] private float pressedScale = 0.96f;
        [SerializeField] private float animationSeconds = 0.08f;
        [SerializeField] private Image targetImage;
        [SerializeField] private Color normalColor = new Color32(0xDD, 0xD6, 0xFE, 0xFF);
        [SerializeField] private Color hoverColor = new Color32(0xED, 0xE9, 0xFE, 0xFF);
        [SerializeField] private Color pressedColor = new Color32(0xC4, 0xB5, 0xFD, 0xFF);

        private RectTransform rectTransform;
        private Coroutine animationRoutine;
        private bool hovering;

        private void Awake()
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (targetImage == null) targetImage = GetComponent<Image>();
            Apply(1f, normalColor);
        }

        public void Configure(Color normal, Color hover, Color pressed, float hScale = 1.04f, float pScale = 0.96f, Image img = null)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            normalColor = normal;
            hoverColor = hover;
            pressedColor = pressed;
            hoverScale = hScale;
            pressedScale = pScale;
            if (img != null) targetImage = img;
            else if (targetImage == null) targetImage = GetComponent<Image>();
            Apply(1f, normalColor);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovering = true;
            AnimateTo(hoverScale, hoverColor);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovering = false;
            AnimateTo(1f, normalColor);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            AnimateTo(pressedScale, pressedColor);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            AnimateTo(hovering ? hoverScale : 1f, hovering ? hoverColor : normalColor);
        }

        private void AnimateTo(float scale, Color color)
        {
            if (!gameObject.activeInHierarchy) return;
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(Animate(scale, color));
        }

        private System.Collections.IEnumerator Animate(float targetScale, Color targetColor)
        {
            Vector3 startScale = rectTransform.localScale;
            Color startColor = targetImage != null ? targetImage.color : targetColor;
            float elapsed = 0f;

            while (elapsed < animationSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / animationSeconds);
                Apply(Mathf.Lerp(startScale.x, targetScale, progress), Color.Lerp(startColor, targetColor, progress));
                yield return null;
            }

            Apply(targetScale, targetColor);
            animationRoutine = null;
        }

        private void Apply(float scale, Color color)
        {
            rectTransform.localScale = Vector3.one * scale;
            if (targetImage != null) targetImage.color = color;
        }
    }
}
