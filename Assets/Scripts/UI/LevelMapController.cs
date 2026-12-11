using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;
using TrafficTown2D.Core;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Controls the winding road level map inside a horizontal ScrollRect.
    /// Handles save data loading, node state visualization, player car positioning & drive animation,
    /// left/right arrow navigation, viewport auto-centering, and gamepad/keyboard navigation.
    /// Supports development mode with all 10 levels unlocked for testing.
    /// </summary>
    public class LevelMapController : MonoBehaviour
    {
        [Header("Scroll Container")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform viewportRect;
        [SerializeField] private RectTransform contentRect;

        [Header("Road & Anchors")]
        [SerializeField] private RoadMapCurveRenderer roadCurveRenderer;
        [SerializeField] private List<RectTransform> levelAnchors = new List<RectTransform>();
        [SerializeField] private List<LevelNode> levelNodes = new List<LevelNode>();

        [Header("Car & Destination Elements")]
        [SerializeField] private RectTransform playerCarRect;
        [SerializeField] private Image playerCarImage;
        [SerializeField] private RectTransform checkeredFlagRect;
        [SerializeField] private Button backToMenuButton;

        [Header("Header Elements")]
        [SerializeField] private TMP_Text starCounterText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text titleShadowText;

        [Header("Navigation Buttons")]
        [SerializeField] private Button leftNavButton;
        [SerializeField] private Button rightNavButton;
        [SerializeField] private Image leftNavImage;
        [SerializeField] private Image rightNavImage;
        [SerializeField] private TMP_Text leftNavText;
        [SerializeField] private TMP_Text rightNavText;

        [Header("Navigation Settings")]
        [SerializeField] private float scrollStep = 0.22f;
        [SerializeField] private float scrollDuration = 0.28f;

        [Header("Level Configuration")]
        [SerializeField] private float carDriveDuration = 1.5f;

        [Header("Development Mode")]
        [SerializeField] private bool unlockAllLevelsForTesting = true;

        private static readonly string[] LevelTitles = new[]
        {
            "Safe Crossing",
            "Smart Crossing",
            "Safe City Driver",
            "Night Driving",
            "Traffic Controller",
            "Extreme Roads",
            "School Zone",
            "The Overtake",
            "Roundabout Rules",
            "Final Commute",
            "Helmet & Speed",
            "Lane Discipline",
            "Stop-Box & Slip",
            "Blind-Spot Pass"
        };

        private int currentLevelIndex = 0; // 0-indexed (0 = Level 1)
        private float targetNormalized = 0f;
        private Coroutine carAnimationCoroutine;
        private Coroutine autoScrollCoroutine;
        private Coroutine layoutSyncCoroutine;
        private float lastKeyNavTime = -10f;

        public int CurrentLevelIndex => currentLevelIndex;
        public List<LevelNode> LevelNodes => levelNodes;
        public bool UnlockAllLevelsForTesting
        {
            get => unlockAllLevelsForTesting;
            set
            {
                unlockAllLevelsForTesting = value;
                RefreshMap();
            }
        }

        private void Awake()
        {
            AutoFindReferences();
        }

        private void Start()
        {
            RefreshMap();
        }

        public void AutoFindReferences()
        {
            if (scrollRect == null) scrollRect = GetComponentInChildren<ScrollRect>(true);
            if (scrollRect != null)
            {
                if (viewportRect == null) viewportRect = scrollRect.viewport;
                if (contentRect == null) contentRect = scrollRect.content;
                scrollRect.horizontal = true;
                scrollRect.vertical = false;
                scrollRect.movementType = ScrollRect.MovementType.Elastic;
                scrollRect.scrollSensitivity = 35f;
                scrollRect.onValueChanged.RemoveListener(OnScrollValueChanged);
                scrollRect.onValueChanged.AddListener(OnScrollValueChanged);

                if (viewportRect != null)
                {
                    Image vpImg = viewportRect.GetComponent<Image>() ?? viewportRect.gameObject.AddComponent<Image>();
                    vpImg.color = new Color(0f, 0f, 0f, 0f);
                    vpImg.raycastTarget = true;
                    vpImg.maskable = false;
                }
            }

            if (roadCurveRenderer == null) roadCurveRenderer = GetComponentInChildren<RoadMapCurveRenderer>(true);

            bool needsNodes = levelNodes == null || levelNodes.Count < LevelTitles.Length;
            if (!needsNodes)
            {
                for (int i = 0; i < levelNodes.Count; i++)
                {
                    if (levelNodes[i] == null) { needsNodes = true; break; }
                }
            }
            if (needsNodes)
            {
                levelNodes = new List<LevelNode>(GetComponentsInChildren<LevelNode>(true));
                levelNodes.Sort((a, b) => a.LevelNumber.CompareTo(b.LevelNumber));
            }

            for (int i = 0; i < levelNodes.Count; i++)
            {
                if (levelNodes[i] != null && levelNodes[i].Button != null)
                {
                    int capturedNum = levelNodes[i].LevelNumber;
                    levelNodes[i].Button.onClick.RemoveAllListeners();
                    levelNodes[i].Button.onClick.AddListener(() => OnLevelNodeClicked(capturedNum));
                }
            }

            if (levelAnchors == null || levelAnchors.Count < levelNodes.Count)
            {
                levelAnchors = new List<RectTransform>();
                for (int i = 0; i < levelNodes.Count; i++)
                {
                    if (levelNodes[i] != null) levelAnchors.Add(levelNodes[i].GetComponent<RectTransform>());
                }
            }

            if (roadCurveRenderer != null && (roadCurveRenderer.Anchors == null || roadCurveRenderer.Anchors.Count < levelAnchors.Count))
            {
                roadCurveRenderer.SetAnchors(levelAnchors);
            }

            if (playerCarRect == null && contentRect != null)
            {
                Transform carT = contentRect.Find("PlayerCarOnMap");
                if (carT != null) playerCarRect = carT.GetComponent<RectTransform>();
            }

            if (checkeredFlagRect == null && contentRect != null)
            {
                Transform flagT = contentRect.Find("CheckeredFinishFlag");
                if (flagT != null) checkeredFlagRect = flagT.GetComponent<RectTransform>();
            }

            if (backToMenuButton == null)
            {
                Transform backT = transform.Find("BackToMenuButton") ?? transform.Find("BackButton");
                if (backT != null) backToMenuButton = backT.GetComponent<Button>();
            }

            if (starCounterText == null)
            {
                Transform chipTxt = transform.Find("StarCounterChip/Face/Text") ?? transform.Find("StarCounter/Text");
                if (chipTxt != null) starCounterText = chipTxt.GetComponent<TMP_Text>();
            }

            if (titleText == null)
            {
                Transform t = transform.Find("Header/TitleFace") ?? transform.Find("Header/Title");
                if (t != null) titleText = t.GetComponent<TMP_Text>();
            }

            if (titleShadowText == null)
            {
                Transform ts = transform.Find("Header/TitleShadow");
                if (ts != null) titleShadowText = ts.GetComponent<TMP_Text>();
            }

            // Left Navigation Button (prefer StickerButton Face child if present)
            Transform leftFaceT = transform.Find("LeftNavButton/Face");
            if (leftFaceT != null && leftFaceT.GetComponent<Button>() != null)
            {
                leftNavButton = leftFaceT.GetComponent<Button>();
                leftNavImage = leftFaceT.GetComponent<Image>();
                leftNavText = leftFaceT.Find("Icon")?.GetComponent<TMP_Text>();
                DisableLegacyNavParent(transform.Find("LeftNavButton"));
            }
            else if (leftNavButton == null)
            {
                Transform leftT = transform.Find("LeftNavButton");
                if (leftT != null)
                {
                    leftNavButton = leftT.GetComponent<Button>();
                    leftNavImage = leftT.GetComponent<Image>();
                    leftNavText = leftT.Find("Icon")?.GetComponent<TMP_Text>();
                }
            }
            if (leftNavButton != null)
            {
                leftNavButton.navigation = new Navigation { mode = Navigation.Mode.None };
                leftNavButton.onClick.RemoveAllListeners();
                leftNavButton.onClick.AddListener(OnLeftArrowClicked);
            }

            // Right Navigation Button (prefer StickerButton Face child if present)
            Transform rightFaceT = transform.Find("RightNavButton/Face");
            if (rightFaceT != null && rightFaceT.GetComponent<Button>() != null)
            {
                rightNavButton = rightFaceT.GetComponent<Button>();
                rightNavImage = rightFaceT.GetComponent<Image>();
                rightNavText = rightFaceT.Find("Icon")?.GetComponent<TMP_Text>();
                DisableLegacyNavParent(transform.Find("RightNavButton"));
            }
            else if (rightNavButton == null)
            {
                Transform rightT = transform.Find("RightNavButton");
                if (rightT != null)
                {
                    rightNavButton = rightT.GetComponent<Button>();
                    rightNavImage = rightT.GetComponent<Image>();
                    rightNavText = rightT.Find("Icon")?.GetComponent<TMP_Text>();
                }
            }
            if (rightNavButton != null)
            {
                rightNavButton.navigation = new Navigation { mode = Navigation.Mode.None };
                rightNavButton.onClick.RemoveAllListeners();
                rightNavButton.onClick.AddListener(OnRightArrowClicked);
            }
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy || scrollRect == null) return;

            var kb = Keyboard.current;
            if (kb != null)
            {
                bool leftDown = kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame;
                bool rightDown = kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame;
                bool leftHeld = kb.leftArrowKey.isPressed || kb.aKey.isPressed;
                bool rightHeld = kb.rightArrowKey.isPressed || kb.dKey.isPressed;

                if (leftDown || (leftHeld && Time.unscaledTime - lastKeyNavTime >= 0.22f))
                {
                    lastKeyNavTime = Time.unscaledTime;
                    OnLeftArrowClicked();
                }
                else if (rightDown || (rightHeld && Time.unscaledTime - lastKeyNavTime >= 0.22f))
                {
                    lastKeyNavTime = Time.unscaledTime;
                    OnRightArrowClicked();
                }
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                float wheelY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheelY) > 0.01f)
                {
                    float delta = -Mathf.Sign(wheelY) * 0.14f;
                    NavigateByStep(delta);
                }
            }
        }

        private static void DisableLegacyNavParent(Transform navParent)
        {
            if (navParent == null) return;
            MenuButtonBounce bounce = navParent.GetComponent<MenuButtonBounce>();
            if (bounce != null) bounce.enabled = false;
            Button parentBtn = navParent.GetComponent<Button>();
            if (parentBtn != null)
            {
                parentBtn.onClick.RemoveAllListeners();
                parentBtn.interactable = false;
                parentBtn.enabled = false;
            }
            Image parentImg = navParent.GetComponent<Image>();
            if (parentImg != null)
            {
                parentImg.raycastTarget = false;
                parentImg.enabled = false;
            }
        }

        private void OnEnable()
        {
            RefreshMap();
        }

        /// <summary>
        /// Reads save data, updates all nodes (unlocking all in dev mode),
        /// positions or animates the car, sets the map to start at Level 1,
        /// and updates left/right navigation button states.
        /// </summary>
        public void RefreshMap()
        {
            AutoFindReferences();
            Canvas.ForceUpdateCanvases();

            // 1. Read Save Data & Determine Level Progression
            int highestCompleted = 0;
            int lastCompletedLevel = PlayerPrefs.GetInt("LastCompletedLevel", 0);

            int totalLevelCount = Mathf.Max(14, levelNodes.Count);
            for (int i = 1; i <= totalLevelCount; i++)
            {
                bool isCompleted = TrafficTown2D.Gameplay.LevelProgressManager.IsLevelCompleted(i);
                int stars = TrafficTown2D.Gameplay.LevelProgressManager.GetLevelStars(i);
                if (isCompleted || stars > 0)
                {
                    highestCompleted = Mathf.Max(highestCompleted, i);
                }
            }

            // Determine current level index (highest reached next level or Level 1)
            currentLevelIndex = Mathf.Clamp(highestCompleted, 0, Mathf.Max(0, totalLevelCount - 1));

            // Update Star Counter Chip
            int totalStars = 0;
            for (int i = 1; i <= totalLevelCount; i++)
            {
                totalStars += TrafficTown2D.Gameplay.LevelProgressManager.GetLevelStars(i);
            }
            if (starCounterText != null)
            {
                starCounterText.text = $"{totalStars} / {totalLevelCount * 3}";
            }

            bool isDevUnlock = unlockAllLevelsForTesting || GameManager.UnlockAllLevelsForTesting;

            // 2. Configure Nodes
            for (int i = 0; i < levelNodes.Count; i++)
            {
                if (levelNodes[i] == null) continue;

                int levelNum = i + 1;
                string title = i < LevelTitles.Length ? LevelTitles[i] : $"Level {levelNum}";
                levelNodes[i].Initialize(levelNum, title);

                bool isCompleted = TrafficTown2D.Gameplay.LevelProgressManager.IsLevelCompleted(levelNum);
                int stars = TrafficTown2D.Gameplay.LevelProgressManager.GetLevelStars(levelNum);

                if (isDevUnlock)
                {
                    // DEVELOPMENT / TESTING MODE: ALL 10 LEVELS UNLOCKED
                    if (isCompleted)
                    {
                        levelNodes[i].SetState(LevelNodeState.Completed, stars);
                    }
                    else if (i == currentLevelIndex)
                    {
                        levelNodes[i].SetState(LevelNodeState.Current, stars);
                    }
                    else
                    {
                        levelNodes[i].SetState(LevelNodeState.Unlocked, stars);
                    }
                }
                else
                {
                    // STANDARD PROGRESSION MODE
                    if (i == currentLevelIndex)
                    {
                        levelNodes[i].SetState(LevelNodeState.Current, stars);
                    }
                    else if (i < currentLevelIndex || isCompleted)
                    {
                        levelNodes[i].SetState(LevelNodeState.Completed, stars);
                    }
                    else
                    {
                        levelNodes[i].SetState(LevelNodeState.Locked, 0);
                    }
                }
            }

            // 3. Setup Explicit Gamepad / Keyboard Navigation
            SetupGamepadNavigation();

            // 4. Position or Animate Player Car
            int prevLevelIndex = lastCompletedLevel - 1;
            bool shouldAnimateCar = lastCompletedLevel > 0 &&
                                    prevLevelIndex >= 0 &&
                                    prevLevelIndex < currentLevelIndex &&
                                    prevLevelIndex < levelAnchors.Count;

            if (shouldAnimateCar)
            {
                // Clear LastCompletedLevel flag so it doesn't replay next time
                PlayerPrefs.SetInt("LastCompletedLevel", 0);
                PlayerPrefs.Save();

                if (carAnimationCoroutine != null) StopCoroutine(carAnimationCoroutine);
                if (gameObject.activeInHierarchy)
                {
                    carAnimationCoroutine = StartCoroutine(AnimateCarDrive(prevLevelIndex, currentLevelIndex));
                }
                else
                {
                    SnapCarToNode(currentLevelIndex);
                }
            }
            else
            {
                SnapCarToNode(currentLevelIndex);
            }

            // 5. Position Checkered Flag cleanly past the final level node (never overlapping Level 10)
            int lastIdx = levelAnchors.Count - 1;
            if (checkeredFlagRect != null && lastIdx >= 0 && levelAnchors[lastIdx] != null)
            {
                Vector2 finishPos = levelAnchors[lastIdx].anchoredPosition + new Vector2(92f, 22f);
                checkeredFlagRect.anchoredPosition = finishPos;
            }

            if (viewportRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(viewportRect);
            if (contentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            Canvas.ForceUpdateCanvases();

            // 6. Ensure Level 1 is fully visible immediately on fresh entry
            if (!shouldAnimateCar)
            {
                StopScrollAnimation();
                targetNormalized = 0f;
                if (scrollRect != null)
                {
                    scrollRect.velocity = Vector2.zero;
                    scrollRect.horizontalNormalizedPosition = 0f;
                }
                UpdateNavigationButtons();
            }

            if (gameObject.activeInHierarchy)
            {
                if (layoutSyncCoroutine != null) StopCoroutine(layoutSyncCoroutine);
                layoutSyncCoroutine = StartCoroutine(RefreshLayoutAfterFrame());
            }
        }

        private IEnumerator RefreshLayoutAfterFrame()
        {
            yield return null;
            if (viewportRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(viewportRect);
            if (contentRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            Canvas.ForceUpdateCanvases();
            if (scrollRect != null && autoScrollCoroutine == null)
            {
                scrollRect.horizontalNormalizedPosition = Mathf.Clamp01(targetNormalized);
            }
            UpdateNavigationButtons();
            layoutSyncCoroutine = null;
        }

        public void OnLeftArrowClicked()
        {
            float step = Mathf.Clamp(scrollStep, 0.15f, 0.35f);
            NavigateByStep(-step);
        }

        public void OnRightArrowClicked()
        {
            float step = Mathf.Clamp(scrollStep, 0.15f, 0.35f);
            NavigateByStep(step);
        }

        public void NavigateByStep(float delta)
        {
            if (scrollRect == null) return;
            float currentPos = scrollRect.horizontalNormalizedPosition;
            if (autoScrollCoroutine == null)
            {
                targetNormalized = currentPos;
            }
            targetNormalized = Mathf.Clamp01(targetNormalized + delta);
            if (targetNormalized < 0.05f) targetNormalized = 0f;
            if (targetNormalized > 0.95f) targetNormalized = 1f;

            if (autoScrollCoroutine != null) StopCoroutine(autoScrollCoroutine);
            if (gameObject.activeInHierarchy)
            {
                autoScrollCoroutine = StartCoroutine(SmoothScrollTo(targetNormalized, scrollDuration));
            }
            else
            {
                scrollRect.horizontalNormalizedPosition = targetNormalized;
                UpdateNavigationButtons();
            }
        }

        public void StopScrollAnimation()
        {
            if (autoScrollCoroutine != null)
            {
                StopCoroutine(autoScrollCoroutine);
                autoScrollCoroutine = null;
            }
        }

        public void OnLevelNodeClicked(int levelNum)
        {
            StopScrollAnimation();
            MainMenuController mmc = GetComponentInParent<MainMenuController>() ?? Object.FindAnyObjectByType<MainMenuController>();
            if (mmc != null)
            {
                mmc.PlayLevel(levelNum);
            }
            else
            {
                SceneLoader sl = SceneLoader.Instance ?? Object.FindAnyObjectByType<SceneLoader>();
                if (sl != null) sl.LoadLevelByNumber(levelNum);
                else SceneLoader.LoadSceneSafe(SceneLoader.GetLevelSceneName(levelNum) ?? $"Level{levelNum}");
            }
        }

        private void OnScrollValueChanged(Vector2 pos)
        {
            if (autoScrollCoroutine == null)
            {
                targetNormalized = pos.x;
            }
            UpdateNavigationButtons();
        }

        public void UpdateNavigationButtons()
        {
            if (scrollRect == null) return;
            float currentPos = scrollRect.horizontalNormalizedPosition;
            float viewportW = viewportRect != null ? viewportRect.rect.width : 0f;
            float contentW = contentRect != null ? contentRect.rect.width : 5260f;
            bool hasScrollableContent = viewportW < 1f ? levelNodes.Count > 3 : (contentW - viewportW) > 10f;

            bool canGoLeft = hasScrollableContent && currentPos > 0.015f;
            bool canGoRight = hasScrollableContent && currentPos < 0.985f;

            SetNavButtonState(leftNavButton, leftNavImage, leftNavText, canGoLeft);
            SetNavButtonState(rightNavButton, rightNavImage, rightNavText, canGoRight);
        }

        private void SetNavButtonState(Button btn, Image img, TMP_Text txt, bool enabled)
        {
            if (btn == null) return;
            btn.interactable = enabled;
            StickerButton sticker = btn.GetComponent<StickerButton>();
            if (sticker != null)
            {
                sticker.UpdateVisualState();
            }
            if (img != null)
            {
                img.color = enabled ? ThemeColors.MenuSnowWhite : new Color32(0xFF, 0xF5, 0xF9, 175);
                img.raycastTarget = true;
            }
            if (txt != null)
            {
                txt.color = enabled ? ThemeColors.MenuBerryText : ThemeColors.MenuMutedRose;
            }
        }

        private void SnapCarToNode(int nodeIndex)
        {
            if (playerCarRect == null || nodeIndex < 0 || nodeIndex >= levelAnchors.Count || levelAnchors[nodeIndex] == null)
            {
                return;
            }

            Vector2 nodePos = levelAnchors[nodeIndex].anchoredPosition;
            playerCarRect.anchoredPosition = nodePos + new Vector2(0f, 15f);
            playerCarRect.localRotation = Quaternion.Euler(0f, 0f, 0f);
            playerCarRect.SetAsLastSibling();
        }

        private IEnumerator AnimateCarDrive(int fromIndex, int toIndex)
        {
            if (playerCarRect == null || roadCurveRenderer == null)
            {
                SnapCarToNode(toIndex);
                yield break;
            }

            List<Vector2> path = roadCurveRenderer.GetRoadPathBetweenNodes(fromIndex, toIndex, samples: 36);
            if (path == null || path.Count < 2)
            {
                SnapCarToNode(toIndex);
                yield break;
            }

            playerCarRect.SetAsLastSibling();
            SnapCarToNode(fromIndex);

            float elapsed = 0f;
            int count = path.Count;

            while (elapsed < carDriveDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(elapsed / carDriveDuration);
                // Ease In-Out Sine
                float t = -(Mathf.Cos(Mathf.PI * rawT) - 1f) / 2f;

                float indexFloat = t * (count - 1);
                int seg = Mathf.FloorToInt(indexFloat);
                seg = Mathf.Clamp(seg, 0, count - 2);
                float segT = indexFloat - seg;

                Vector2 currentPos = Vector2.Lerp(path[seg], path[seg + 1], segT);
                Vector2 forward = (path[seg + 1] - path[seg]).normalized;

                playerCarRect.anchoredPosition = currentPos;

                if (forward.sqrMagnitude > 0.001f)
                {
                    float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
                    playerCarRect.localRotation = Quaternion.Euler(0f, 0f, angle - 90f);
                }

                yield return null;
            }

            SnapCarToNode(toIndex);
        }

        private IEnumerator SmoothScrollTo(float target, float duration)
        {
            float start = scrollRect.horizontalNormalizedPosition;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                scrollRect.horizontalNormalizedPosition = Mathf.Lerp(start, target, t);
                UpdateNavigationButtons();
                yield return null;
            }

            scrollRect.horizontalNormalizedPosition = target;
            UpdateNavigationButtons();
            autoScrollCoroutine = null;
        }

        /// <summary>
        /// Centers the horizontal ScrollRect on the specified level node.
        /// </summary>
        public void CenterOnLevel(int nodeIndex)
        {
            if (scrollRect == null || contentRect == null || viewportRect == null) return;
            if (nodeIndex < 0 || nodeIndex >= levelAnchors.Count || levelAnchors[nodeIndex] == null) return;

            float contentWidth = contentRect.rect.width;
            float viewportWidth = viewportRect.rect.width;
            float scrollableWidth = contentWidth - viewportWidth;

            if (scrollableWidth <= 0.01f)
            {
                scrollRect.horizontalNormalizedPosition = 0f;
                UpdateNavigationButtons();
                return;
            }

            float nodeX = levelAnchors[nodeIndex].anchoredPosition.x;
            if (contentRect.pivot.x > 0.1f)
            {
                nodeX += contentWidth * contentRect.pivot.x;
            }

            float targetX = nodeX - (viewportWidth * 0.5f);
            float normalized = Mathf.Clamp01(targetX / scrollableWidth);

            if (autoScrollCoroutine != null) StopCoroutine(autoScrollCoroutine);
            if (gameObject.activeInHierarchy)
            {
                autoScrollCoroutine = StartCoroutine(SmoothScrollTo(normalized, scrollDuration));
            }
            else
            {
                scrollRect.horizontalNormalizedPosition = normalized;
                UpdateNavigationButtons();
            }
        }

        private void SetupGamepadNavigation()
        {
            for (int i = 0; i < levelNodes.Count; i++)
            {
                if (levelNodes[i] == null || levelNodes[i].Button == null) continue;

                Navigation nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit
                };

                if (i > 0 && levelNodes[i - 1] != null && levelNodes[i - 1].Button != null)
                {
                    nav.selectOnLeft = levelNodes[i - 1].Button;
                }
                else if (leftNavButton != null)
                {
                    nav.selectOnLeft = leftNavButton;
                }

                if (i < levelNodes.Count - 1 && levelNodes[i + 1] != null && levelNodes[i + 1].Button != null)
                {
                    nav.selectOnRight = levelNodes[i + 1].Button;
                }
                else if (rightNavButton != null)
                {
                    nav.selectOnRight = rightNavButton;
                }

                if (backToMenuButton != null)
                {
                    nav.selectOnDown = backToMenuButton;
                }

                levelNodes[i].Button.navigation = nav;
            }

            if (backToMenuButton != null && levelNodes.Count > 0 && levelNodes[0] != null)
            {
                Navigation backNav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = levelNodes[currentLevelIndex].Button
                };
                backToMenuButton.navigation = backNav;
            }

            if (EventSystem.current != null && currentLevelIndex < levelNodes.Count && levelNodes[currentLevelIndex] != null)
            {
                EventSystem.current.SetSelectedGameObject(levelNodes[currentLevelIndex].Button.gameObject);
            }
        }
    }
}
