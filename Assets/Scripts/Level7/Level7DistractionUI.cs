using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level7
{
    public class Level7DistractionUI : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text actionButtonText;
        [SerializeField] private Button ignoreButton;
        [SerializeField] private TMP_Text ignoreButtonText;
        [SerializeField] private Image countdownBar;
        [SerializeField] private Image iconImage;

        [Header("Animation Settings")]
        [SerializeField] private float slideDuration = 0.28f;
        [SerializeField] private Vector2 hiddenOffset = new Vector2(300f, 138f);
        [SerializeField] private Vector2 shownOffset = new Vector2(-16f, 138f);

        private DistractionEventData currentData;
        private Coroutine activeAnimRoutine;
        private bool isVisible = false;

        public bool IsVisible => isVisible && gameObject.activeInHierarchy;
        public DistractionEventData CurrentData => currentData;

        public event Action<DistractionEventData> ActionClicked;
        public event Action<DistractionEventData> IgnoreClicked;
        public event Action<DistractionEventData> TimeoutExpired;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (cardRect == null) cardRect = GetComponent<RectTransform>();

            ApplyCompactTheme();
            WireButtons();

            // Start hidden and deactivated
            SnapHidden();
            gameObject.SetActive(false);
        }

        private void Start()
        {
            ApplyCompactTheme();
            WireButtons();
        }

        private void ApplyCompactTheme()
        {
            if (cardRect == null) cardRect = GetComponent<RectTransform>();
            if (cardRect != null)
            {
                // Dock Top-Center below header so [ALERT] NOTIFICATION never overlaps the right-side vertical road lane
                cardRect.anchorMin = new Vector2(0.5f, 1f);
                cardRect.anchorMax = new Vector2(0.5f, 1f);
                cardRect.pivot = new Vector2(0.5f, 1f);
                cardRect.sizeDelta = new Vector2(360f, 128f);
            }
            shownOffset = new Vector2(0f, -68f);
            hiddenOffset = new Vector2(0f, 180f);

            Image bg = GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = StickerAssetFactory.GetCard();
                bg.type = Image.Type.Sliced;
                bg.color = ThemeColors.LightCardCream;
            }
            StickerAssetFactory.ApplyCardOutline(gameObject, ThemeColors.SkyBlue);

            Transform content = transform.Find("Content");
            if (content != null)
            {
                RectTransform contentRt = content.GetComponent<RectTransform>();
                if (contentRt != null)
                {
                    contentRt.anchorMin = Vector2.zero;
                    contentRt.anchorMax = Vector2.one;
                    contentRt.offsetMin = Vector2.zero;
                    contentRt.offsetMax = Vector2.zero;
                }

                VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.padding = new RectOffset(12, 12, 10, 10);
                    vlg.spacing = 6f;
                    vlg.childAlignment = TextAnchor.UpperLeft;
                    vlg.childControlWidth = true;
                    vlg.childControlHeight = true;
                    vlg.childForceExpandWidth = true;
                    vlg.childForceExpandHeight = false;
                }

                Transform timerBar = content.Find("CountdownBar");
                if (timerBar != null)
                {
                    LayoutElement le = timerBar.GetComponent<LayoutElement>() ?? timerBar.gameObject.AddComponent<LayoutElement>();
                    le.minHeight = 4f;
                    le.preferredHeight = 4f;
                    le.flexibleHeight = 0f;
                }

                Transform pill = content.Find("Pill");
                if (pill != null)
                {
                    LayoutElement le = pill.GetComponent<LayoutElement>() ?? pill.gameObject.AddComponent<LayoutElement>();
                    le.minHeight = 24f;
                    le.preferredHeight = 24f;
                    le.flexibleHeight = 0f;
                    Image pImg = pill.GetComponent<Image>();
                    if (pImg != null) pImg.color = ThemeColors.LightLavender;
                    StickerAssetFactory.ApplyPillOutline(pill.gameObject, ThemeColors.LightLavenderBorder);
                }

                Transform row = content.Find("ButtonRow");
                if (row != null)
                {
                    LayoutElement le = row.GetComponent<LayoutElement>() ?? row.gameObject.AddComponent<LayoutElement>();
                    le.minHeight = 32f;
                    le.preferredHeight = 32f;
                    le.flexibleHeight = 0f;
                    HorizontalLayoutGroup hlg = row.GetComponent<HorizontalLayoutGroup>();
                    if (hlg != null)
                    {
                        hlg.padding = new RectOffset(0, 0, 0, 0);
                        hlg.spacing = 8f;
                        hlg.childAlignment = TextAnchor.MiddleCenter;
                        hlg.childControlWidth = true;
                        hlg.childControlHeight = true;
                        hlg.childForceExpandWidth = true;
                        hlg.childForceExpandHeight = true;
                    }
                }
            }

            if (titleText != null)
            {
                titleText.color = ThemeColors.LightTextViolet;
                titleText.fontSizeMin = 8.5f;
                titleText.fontSizeMax = 11.5f;
                titleText.alignment = TextAlignmentOptions.Center;
            }
            if (messageText != null)
            {
                messageText.color = ThemeColors.LightTextInk;
                messageText.fontSize = 11.5f;
                messageText.alignment = TextAlignmentOptions.TopLeft;
                LayoutElement le = messageText.GetComponent<LayoutElement>() ?? messageText.gameObject.AddComponent<LayoutElement>();
                le.minHeight = 36f;
                le.preferredHeight = 44f;
                le.flexibleHeight = 1f;
            }

            void StyleCardButton(Button btn, TMP_Text explicitTxt, Color fillColor, Color? outlineColor)
            {
                if (btn == null) return;
                RectTransform brt = btn.GetComponent<RectTransform>();
                if (brt != null) brt.sizeDelta = new Vector2(108f, 32f);
                LayoutElement ble = btn.GetComponent<LayoutElement>() ?? btn.gameObject.AddComponent<LayoutElement>();
                ble.minHeight = 32f;
                ble.preferredHeight = 32f;
                ble.flexibleHeight = 0f;
                ble.flexibleWidth = 1f;

                Image bImg = btn.GetComponent<Image>();
                if (bImg != null)
                {
                    bImg.sprite = StickerAssetFactory.GetPill();
                    bImg.type = Image.Type.Sliced;
                    bImg.color = fillColor;
                }
                if (outlineColor.HasValue)
                {
                    StickerAssetFactory.ApplyPillOutline(btn.gameObject, outlineColor.Value);
                }
                else
                {
                    Transform existingOutline = btn.transform.Find("Outline");
                    if (existingOutline != null) existingOutline.gameObject.SetActive(false);
                }

                TMP_Text bTxt = explicitTxt ?? btn.GetComponentInChildren<TMP_Text>(true);
                if (bTxt != null)
                {
                    bTxt.color = fillColor == ThemeColors.LightCoral ? ThemeColors.LightTextDanger : (fillColor == ThemeColors.LightMint ? ThemeColors.LightTextPositive : ThemeColors.LightTextInk);
                    bTxt.fontSize = 11f;
                    bTxt.alignment = TextAlignmentOptions.Center;
                    bTxt.raycastTarget = false;
                    RectTransform trt = bTxt.rectTransform;
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.offsetMin = new Vector2(4f, 2f);
                    trt.offsetMax = new Vector2(-4f, -2f);
                }
            }

            StyleCardButton(actionButton, actionButtonText, ThemeColors.LightCoral, ThemeColors.Crimson);
            StyleCardButton(ignoreButton, ignoreButtonText, ThemeColors.LightMint, ThemeColors.Emerald);

            if (cardRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
            }
        }

        public void WireButtons()
        {
            if (actionButton == null && transform != null)
            {
                actionButton = (transform.Find("Content/ButtonRow/ActionButton") ?? transform.Find("ActionButton"))?.GetComponent<Button>();
            }
            if (ignoreButton == null && transform != null)
            {
                ignoreButton = (transform.Find("Content/ButtonRow/IgnoreButton") ?? transform.Find("IgnoreButton"))?.GetComponent<Button>();
            }

            if (actionButton != null)
            {
                actionButton.onClick.RemoveListener(HandleActionClicked);
                actionButton.onClick.AddListener(HandleActionClicked);
            }
            if (ignoreButton != null)
            {
                ignoreButton.onClick.RemoveListener(HandleIgnoreClicked);
                ignoreButton.onClick.AddListener(HandleIgnoreClicked);
            }
        }

        public void SnapHidden()
        {
            isVisible = false;
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (cardRect != null) cardRect.anchoredPosition = hiddenOffset;
        }

        public void SetupCard(DistractionEventData data)
        {
            currentData = data;
            ApplyCompactTheme();
            WireButtons();
            if (data == null) return;

            if (titleText != null) titleText.text = data.headerTitle;
            if (messageText != null) messageText.text = data.messageText;
            if (actionButtonText != null) actionButtonText.text = data.actionButtonLabel;
            if (ignoreButtonText != null) ignoreButtonText.text = data.ignoreButtonLabel;
            if (countdownBar != null) countdownBar.fillAmount = 1f;
        }

        public void UpdateCountdownBar(float fillAmount)
        {
            if (countdownBar != null)
            {
                countdownBar.fillAmount = Mathf.Clamp01(fillAmount);
            }
        }

        public IEnumerator AnimateSlideRoutine(bool show)
        {
            isVisible = show;
            float elapsed = 0f;
            Vector2 startPos = cardRect != null ? cardRect.anchoredPosition : Vector2.zero;
            Vector2 endPos = show ? shownOffset : hiddenOffset;
            float startAlpha = canvasGroup != null ? canvasGroup.alpha : (show ? 0f : 1f);
            float endAlpha = show ? 1f : 0f;

            while (elapsed < slideDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / slideDuration);
                // Ease out cubic
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                if (cardRect != null) cardRect.anchoredPosition = Vector2.Lerp(startPos, endPos, ease);
                if (canvasGroup != null) canvasGroup.alpha = Mathf.Lerp(startAlpha, endAlpha, ease);
                yield return null;
            }

            if (cardRect != null) cardRect.anchoredPosition = endPos;
            if (canvasGroup != null) canvasGroup.alpha = endAlpha;
            isVisible = show;
            activeAnimRoutine = null;
        }

        public void ShowDistraction(DistractionEventData data)
        {
            // Delegate directly to the persistent Level7DistractionManager if present
            if (Level7DistractionManager.Instance != null)
            {
                Level7DistractionManager.Instance.TriggerDistractionDirect(data);
                return;
            }

            // Standalone fallback: only start routine if strictly active in hierarchy
            currentData = data;
            if (data == null) return;

            gameObject.SetActive(true);
            SetupCard(data);

            if (gameObject.activeInHierarchy)
            {
                if (activeAnimRoutine != null) StopCoroutine(activeAnimRoutine);
                activeAnimRoutine = StartCoroutine(AnimateSlideRoutine(true));
            }
        }

        public void HideDistraction()
        {
            if (Level7DistractionManager.Instance != null && Level7DistractionManager.Instance.IsDistractionActive)
            {
                Level7DistractionManager.Instance.DismissDistraction(false);
                return;
            }

            if (activeAnimRoutine != null)
            {
                StopCoroutine(activeAnimRoutine);
                activeAnimRoutine = null;
            }

            SnapHidden();
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        public void TriggerTimeoutExpired(DistractionEventData data)
        {
            TimeoutExpired?.Invoke(data);
        }

        private void HandleActionClicked()
        {
            if (!isVisible && !gameObject.activeInHierarchy) return;
            ActionClicked?.Invoke(currentData);
            HideDistraction();
        }

        private void HandleIgnoreClicked()
        {
            if (!isVisible && !gameObject.activeInHierarchy) return;
            IgnoreClicked?.Invoke(currentData);
            HideDistraction();
        }
    }
}
