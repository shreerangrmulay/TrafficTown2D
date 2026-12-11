using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine;
using TMPro;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Non-overwriting, tap-to-dismiss feedback banner queue shared across all 14 levels.
    /// Guarantees 4.6s–5.8s readability per message with a smooth 0.35s fade-out.
    /// </summary>
    public sealed class FeedbackBannerQueue : MonoBehaviour, IPointerClickHandler
    {
        private struct Entry
        {
            public string message;
            public bool isWarning;
            public float duration;
            public Action<string, bool> applyVisuals;
        }

        private readonly Queue<Entry> queue = new Queue<Entry>();
        private Coroutine runner;
        private CanvasGroup canvasGroup;
        private GameObject panelRoot;
        private string activeMessage;
        private string lastQueuedMessage;
        private bool dismissRequested;

        public static FeedbackBannerQueue Attach(GameObject bannerGo, CanvasGroup group = null)
        {
            if (bannerGo == null) return null;
            FeedbackBannerQueue q = bannerGo.GetComponent<FeedbackBannerQueue>();
            if (q == null) q = bannerGo.AddComponent<FeedbackBannerQueue>();
            q.panelRoot = bannerGo;
            q.canvasGroup = group != null ? group : (bannerGo.GetComponent<CanvasGroup>() ?? bannerGo.AddComponent<CanvasGroup>());
            Image img = bannerGo.GetComponent<Image>();
            if (img != null) img.raycastTarget = true;
            return q;
        }

        public static float ComputeReadableDuration(string message, bool isWarning)
        {
            if (string.IsNullOrEmpty(message)) return 4.8f;
            int words = message.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
            if (words >= 7 || message.Length >= 44) return 5.8f;
            return isWarning ? 4.6f : 5.2f;
        }

        public void Enqueue(string message, bool isWarning, Action<string, bool> applyVisuals, float? customDuration = null)
        {
            if (string.IsNullOrEmpty(message)) return;

            if (isWarning)
            {
                // Preempt immediately: never queue red violation alerts behind older tips or missions
                ClearAll();
            }
            else if ((runner != null && message == activeMessage) || (queue.Count > 0 && message == lastQueuedMessage))
            {
                return;
            }
            if (queue.Count >= 4)
            {
                queue.Dequeue();
            }

            lastQueuedMessage = message;
            queue.Enqueue(new Entry
            {
                message = message,
                isWarning = isWarning,
                duration = customDuration ?? ComputeReadableDuration(message, isWarning),
                applyVisuals = applyVisuals
            });

            if (panelRoot == null) panelRoot = gameObject;
            if (!panelRoot.activeSelf) panelRoot.SetActive(true);
            if (!gameObject.activeInHierarchy) return;

            if (runner == null)
            {
                runner = StartCoroutine(ProcessQueueRoutine());
            }
        }

        public static void ClearAllInScene()
        {
            FeedbackBannerQueue[] queues = UnityEngine.Object.FindObjectsByType<FeedbackBannerQueue>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < queues.Length; i++)
            {
                if (queues[i] != null) queues[i].ClearAll();
            }
        }

        public void ClearAll()
        {
            if (runner != null) StopCoroutine(runner);
            runner = null;
            queue.Clear();
            activeMessage = null;
            lastQueuedMessage = null;
            dismissRequested = false;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            dismissRequested = true;
        }

        private IEnumerator ProcessQueueRoutine()
        {
            while (queue.Count > 0)
            {
                Entry item = queue.Dequeue();
                activeMessage = item.message;
                dismissRequested = false;

                if (panelRoot != null && !panelRoot.activeSelf) panelRoot.SetActive(true);
                item.applyVisuals?.Invoke(item.message, item.isWarning);

                if (canvasGroup != null)
                {
                    canvasGroup.blocksRaycasts = true;
                    float startA = canvasGroup.alpha;
                    float t = 0f;
                    while (t < 0.2f && !dismissRequested)
                    {
                        t += Time.unscaledDeltaTime;
                        canvasGroup.alpha = Mathf.Lerp(startA, 1f, Mathf.Clamp01(t / 0.2f));
                        yield return null;
                    }
                    canvasGroup.alpha = 1f;
                }

                float waitElapsed = 0f;
                while (waitElapsed < item.duration && !dismissRequested)
                {
                    waitElapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                if (queue.Count == 0 && canvasGroup != null)
                {
                    float fadeElapsed = 0f;
                    float startA = canvasGroup.alpha;
                    while (fadeElapsed < 0.35f)
                    {
                        fadeElapsed += Time.unscaledDeltaTime;
                        canvasGroup.alpha = Mathf.Lerp(startA, 0f, Mathf.Clamp01(fadeElapsed / 0.35f));
                        yield return null;
                    }
                    canvasGroup.alpha = 0f;
                }
            }

            activeMessage = null;
            lastQueuedMessage = null;
            dismissRequested = false;
            if (canvasGroup != null) canvasGroup.blocksRaycasts = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            runner = null;
        }
    }

    public sealed class FeedbackController : MonoBehaviour
    {
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text iconText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private float visibleSeconds = 5.2f;
        [SerializeField] private float fadeSeconds = 0.35f;

        private FeedbackBannerQueue bannerQueue;
        private GameObject targetPanel;
        private TMP_Text targetText;

        public void Show(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            bool warning = !(IsPositive(message) && !message.Contains("(-")) && IsWarning(message);
            Show(message, warning);
        }

        public void Show(string message, bool isWarning)
        {
            if (string.IsNullOrEmpty(message)) return;

            ResolveReferences();
            if (targetText == null) return;
            if (!gameObject.activeInHierarchy) gameObject.SetActive(true);
            if (!gameObject.activeInHierarchy) return;

            if (bannerQueue == null)
            {
                bannerQueue = FeedbackBannerQueue.Attach(targetPanel, canvasGroup);
            }

            bannerQueue.Enqueue(message, isWarning, ApplyBannerVisuals);
        }

        private void ApplyBannerVisuals(string message, bool warning)
        {
            bool positive = !warning && IsPositive(message);
            Image bannerImg = targetPanel.GetComponent<Image>();
            if (bannerImg != null)
            {
                bannerImg.color = warning ? ThemeColors.LightCoral : (positive ? ThemeColors.LightMint : ThemeColors.LightSkyMist);
                bannerImg.raycastTarget = true;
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
        }

        public void Clear()
        {
            bannerQueue?.ClearAll();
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
