using UnityEngine.UI;
using UnityEngine;
using TMPro;

namespace TrafficTown2D.UI
{
    public sealed class FeedbackController : MonoBehaviour
    {
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text iconText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float visibleSeconds = 2.4f;
        [SerializeField] private float fadeSeconds = 0.18f;

        private Coroutine feedbackRoutine;
        private GameObject targetPanel;
        private TMP_Text targetText;
        private string lastShownMessage;
        private float lastShownUnscaledTime = -10f;

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (message == lastShownMessage && (Time.unscaledTime - lastShownUnscaledTime) < 1.2f && targetPanel != null && targetPanel.activeSelf)
            {
                return;
            }

            ResolveReferences();
            if (targetText == null) return;
            if (!gameObject.activeInHierarchy) gameObject.SetActive(true);
            if (!gameObject.activeInHierarchy) return;

            lastShownMessage = message;
            lastShownUnscaledTime = Time.unscaledTime;

            targetPanel.SetActive(true);
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);

            bool warning = IsWarning(message);
            bool positive = !warning && IsPositive(message);
            Image bannerImg = targetPanel.GetComponent<Image>();
            if (bannerImg != null)
            {
                bannerImg.color = warning ? ThemeColors.LightCoral : (positive ? ThemeColors.LightMint : ThemeColors.LightSkyMist);
                StickerAssetFactory.ApplyPillOutline(targetPanel, warning ? ThemeColors.Crimson : (positive ? ThemeColors.Emerald : ThemeColors.SkyBlue));
            }
            Color fg = warning ? ThemeColors.LightTextDanger : (positive ? ThemeColors.LightTextPositive : ThemeColors.LightTextInk);
            if (iconText != null)
            {
                iconText.text = warning ? "!" : "OK";
                iconText.color = fg;
            }

            targetText.color = fg;
            targetText.text = message;
            feedbackRoutine = StartCoroutine(ShowRoutine());
        }

        public void Clear()
        {
            if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            if (targetPanel != null)
            {
                targetPanel.SetActive(false);
            }
        }

        private void Awake()
        {
            ResolveReferences();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }

            if (targetText != null)
            {
                targetPanel.SetActive(false);
            }
        }

        private void ResolveReferences()
        {
            targetPanel = bannerPanel != null ? bannerPanel : gameObject;
            targetText = messageText != null ? messageText : feedbackText;
            if (canvasGroup == null)
            {
                canvasGroup = targetPanel.GetComponent<CanvasGroup>();
            }
            RestyleFeedbackBanner();
        }

        private System.Collections.IEnumerator ShowRoutine()
        {
            yield return FadeTo(1f);
            yield return new WaitForSecondsRealtime(visibleSeconds);
            yield return FadeTo(0f);
            feedbackRoutine = null;
            targetPanel.SetActive(false);
        }

        private System.Collections.IEnumerator FadeTo(float targetAlpha)
        {
            if (canvasGroup == null) yield break;

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / fadeSeconds));
                yield return null;
            }

            canvasGroup.alpha = targetAlpha;
        }

        private static bool IsWarning(string message)
        {
            string normalized = message.ToUpperInvariant();
            return normalized.Contains("WAIT") || normalized.Contains("STOP") || normalized.Contains("USE")
                || normalized.Contains("CAREFUL") || normalized.Contains("RIGHT OF WAY")
                || normalized.Contains("VIOLATION") || normalized.Contains("ILLEGAL")
                || normalized.Contains("DANGEROUS") || normalized.Contains("BLIND SPOT")
                || normalized.Contains("SPEEDING") || normalized.Contains("COLLISION")
                || normalized.Contains("MISSED") || normalized.Contains("FAILURE")
                || normalized.Contains("WRONG LANE") || normalized.Contains("OFF-ROAD")
                || normalized.Contains("SKIDDING") || normalized.Contains("HELMET")
                || normalized.Contains("LANE-SPLITTING") || normalized.Contains("ENCROACHMENT")
                || normalized.Contains("(-");
        }

        private static bool IsPositive(string message)
        {
            string normalized = message.ToUpperInvariant();
            return normalized.Contains("(+") || normalized.Contains("CLEAN")
                || normalized.Contains("VERIFIED") || normalized.Contains("CLEARED")
                || normalized.Contains("SECURED") || normalized.Contains("SAFE ");
        }

        private void RestyleFeedbackBanner()
        {
            if (targetPanel == null) return;
            RectTransform tr = targetPanel.GetComponent<RectTransform>();
            if (tr != null)
            {
                tr.anchorMin = new Vector2(0.5f, 1f);
                tr.anchorMax = new Vector2(0.5f, 1f);
                tr.pivot = new Vector2(0.5f, 1f);
                tr.anchoredPosition = new Vector2(0f, -16f);
                tr.sizeDelta = new Vector2(460f, 44f);
            }

            Image bannerImg = targetPanel.GetComponent<Image>();
            if (bannerImg != null)
            {
                bannerImg.sprite = StickerAssetFactory.GetPill();
                bannerImg.type = Image.Type.Sliced;
                bannerImg.raycastTarget = false;
                StickerAssetFactory.ApplyPillOutline(targetPanel, ThemeColors.SkyBlue);
            }

            if (targetText != null)
            {
                targetText.color = ThemeColors.LightTextInk;
                targetText.fontStyle = FontStyles.Bold;
                targetText.fontSize = 14f;
                targetText.textWrappingMode = TextWrappingModes.Normal;
                targetText.raycastTarget = false;
            }

            if (iconText != null)
            {
                iconText.color = ThemeColors.LightTextInk;
                iconText.raycastTarget = false;
            }
        }
}
}
