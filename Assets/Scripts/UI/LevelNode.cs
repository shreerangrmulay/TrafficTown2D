using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TrafficTown2D.UI
{
    public enum LevelNodeState
    {
        Locked,
        Current,
        Completed,
        Unlocked
    }

    /// <summary>
    /// Visual and interactive representation of a single level on the Winding Road Map.
    /// Strictly adheres to the sticker spec:
    /// - 86px circular button with 4px Ink border and hard Ink drop shadow.
    /// - Completed: Purple circle (#8B4DFF), white number.
    /// - Current: Yellow+Ink double ring with a "NEXT" tag badge above it.
    /// - Locked: Locked tan circle (#CFC9A0) with Ink lock icon.
    /// - White chip underneath containing level title and 3 stars (amber filled, pale tan empty).
    /// </summary>
    public class LevelNode : MonoBehaviour
    {
        [Header("Level Information")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private string levelTitle = "Safe Crossing";

        [Header("UI Elements")]
        [SerializeField] private Button button;
        [SerializeField] private Image buttonBgImage;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private GameObject lockOverlayObject;
        [SerializeField] private GameObject barrierObject;
        [SerializeField] private GameObject doubleRingObject;
        [SerializeField] private GameObject nextTagObject;
        [SerializeField] private GameObject whiteChipObject;
        [SerializeField] private TMP_Text titleLabelText;
        [SerializeField] private Image[] starImages = new Image[3];

        [Header("Sprites")]
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;
        [SerializeField] private Sprite lockSprite;

        private LevelNodeState currentState = LevelNodeState.Locked;
        private Coroutine pulseCoroutine;
        private Vector3 baseScale = Vector3.one;
        private RectTransform rectTransform;

        public int LevelNumber => levelNumber;
        public string LevelTitle => levelTitle;
        public LevelNodeState CurrentState => currentState;
        public Button Button => button;
        public RectTransform RectTransform => rectTransform != null ? rectTransform : (rectTransform = GetComponent<RectTransform>());

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            baseScale = rectTransform.localScale;
            if (baseScale == Vector3.zero) baseScale = Vector3.one;

            ResolveComponents();
        }

        private void OnEnable()
        {
            ResolveComponents();
            if (currentState == LevelNodeState.Current && pulseCoroutine == null && gameObject.activeInHierarchy)
            {
                pulseCoroutine = StartCoroutine(AnimateCurrentPulse());
            }
        }

        public void ResolveComponents()
        {
            if (button == null) button = GetComponent<Button>();
            if (buttonBgImage == null)
            {
                Transform face = transform.Find("Face");
                if (face != null) buttonBgImage = face.GetComponent<Image>();
                else buttonBgImage = GetComponent<Image>();
            }

            if (numberText == null)
            {
                numberText = transform.Find("Face/NumberText")?.GetComponent<TMP_Text>() ??
                             transform.Find("NumberText")?.GetComponent<TMP_Text>();
            }

            if (lockOverlayObject == null)
            {
                lockOverlayObject = transform.Find("Face/LockOverlay")?.gameObject ??
                                    transform.Find("LockOverlay")?.gameObject;
            }

            if (barrierObject == null) barrierObject = transform.Find("RoadBarrier")?.gameObject;
            if (doubleRingObject == null) doubleRingObject = transform.Find("DoubleRing")?.gameObject;
            if (nextTagObject == null) nextTagObject = transform.Find("NextTag")?.gameObject;
            if (whiteChipObject == null) whiteChipObject = transform.Find("WhiteChip")?.gameObject;

            if (whiteChipObject != null)
            {
                if (titleLabelText == null) titleLabelText = whiteChipObject.transform.Find("NameLabel")?.GetComponent<TMP_Text>();
                Transform starsRow = whiteChipObject.transform.Find("StarsRow");
                if (starsRow != null && (starImages == null || starImages.Length == 0 || starImages[0] == null))
                {
                    starImages = new Image[3];
                    for (int s = 0; s < 3; s++)
                    {
                        starImages[s] = starsRow.Find($"Star_{s}")?.GetComponent<Image>();
                    }
                }
            }
            else
            {
                if (titleLabelText == null) titleLabelText = transform.Find("NameLabel")?.GetComponent<TMP_Text>();
                Transform starsRow = transform.Find("StarsRow");
                if (starsRow != null && (starImages == null || starImages.Length == 0 || starImages[0] == null))
                {
                    starImages = new Image[3];
                    for (int s = 0; s < 3; s++)
                    {
                        starImages[s] = starsRow.Find($"Star_{s}")?.GetComponent<Image>();
                    }
                }
            }

            if (starFilledSprite == null) starFilledSprite = MenuAssetProvider.GetStarFilled();
            if (starEmptySprite == null) starEmptySprite = MenuAssetProvider.GetStarEmpty();
            if (lockSprite == null) lockSprite = MenuAssetProvider.GetLockSprite();
        }

        public void Initialize(int num, string title)
        {
            levelNumber = num;
            levelTitle = title;

            if (numberText != null)
            {
                numberText.text = num.ToString();
                numberText.color = ThemeColors.White;
            }

            if (titleLabelText != null)
            {
                titleLabelText.text = title;
                titleLabelText.color = ThemeColors.Ink;
            }
        }

        public void SetState(LevelNodeState state, int earnedStars)
        {
            currentState = state;
            ResolveComponents();

            if (pulseCoroutine != null)
            {
                StopCoroutine(pulseCoroutine);
                pulseCoroutine = null;
            }

            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            rectTransform.localScale = baseScale;

            switch (state)
            {
                case LevelNodeState.Completed:
                    ApplyCompletedState(earnedStars);
                    break;

                case LevelNodeState.Current:
                    ApplyCurrentState(earnedStars);
                    break;

                case LevelNodeState.Locked:
                    ApplyLockedState();
                    break;

                case LevelNodeState.Unlocked:
                    ApplyUnlockedState(earnedStars);
                    break;
            }
        }

        private void ApplyCompletedState(int earnedStars)
        {
            if (button != null) button.interactable = true;

            if (buttonBgImage != null)
            {
                buttonBgImage.color = ThemeColors.Purple;
            }

            if (numberText != null)
            {
                numberText.gameObject.SetActive(true);
                numberText.color = ThemeColors.White;
            }

            if (doubleRingObject != null) doubleRingObject.SetActive(false);
            if (nextTagObject != null) nextTagObject.SetActive(false);
            if (lockOverlayObject != null) lockOverlayObject.SetActive(false);
            if (barrierObject != null) barrierObject.SetActive(false);

            UpdateStarsInChip(earnedStars, isLocked: false);
        }

        private void ApplyCurrentState(int earnedStars)
        {
            if (button != null) button.interactable = true;

            if (buttonBgImage != null)
            {
                buttonBgImage.color = ThemeColors.Purple;
            }

            if (numberText != null)
            {
                numberText.gameObject.SetActive(true);
                numberText.color = ThemeColors.White;
            }

            // Current level shows yellow+ink double ring and "NEXT" ink tag
            if (doubleRingObject != null) doubleRingObject.SetActive(true);
            if (nextTagObject != null) nextTagObject.SetActive(true);
            if (lockOverlayObject != null) lockOverlayObject.SetActive(false);
            if (barrierObject != null) barrierObject.SetActive(false);

            UpdateStarsInChip(earnedStars, isLocked: false);

            if (gameObject.activeInHierarchy)
            {
                pulseCoroutine = StartCoroutine(AnimateCurrentPulse());
            }
        }

        private void ApplyUnlockedState(int earnedStars)
        {
            if (button != null) button.interactable = true;

            if (buttonBgImage != null)
            {
                buttonBgImage.color = ThemeColors.Purple;
            }

            if (numberText != null)
            {
                numberText.gameObject.SetActive(true);
                numberText.color = ThemeColors.White;
            }

            if (doubleRingObject != null) doubleRingObject.SetActive(false);
            if (nextTagObject != null) nextTagObject.SetActive(false);
            if (lockOverlayObject != null) lockOverlayObject.SetActive(false);
            if (barrierObject != null) barrierObject.SetActive(false);

            UpdateStarsInChip(earnedStars, isLocked: false);
        }

        private void ApplyLockedState()
        {
            if (button != null) button.interactable = false;

            if (buttonBgImage != null)
            {
                buttonBgImage.color = ThemeColors.LockedTan; // #CFC9A0 Locked Tan
            }

            if (numberText != null)
            {
                numberText.gameObject.SetActive(false);
            }

            if (doubleRingObject != null) doubleRingObject.SetActive(false);
            if (nextTagObject != null) nextTagObject.SetActive(false);

            if (lockOverlayObject != null)
            {
                lockOverlayObject.SetActive(true);
                Image lockImg = lockOverlayObject.GetComponent<Image>();
                if (lockImg != null)
                {
                    lockImg.sprite = lockSprite != null ? lockSprite : MenuAssetProvider.GetLockSprite();
                    lockImg.color = ThemeColors.Ink;
                }
            }

            if (barrierObject != null)
            {
                barrierObject.SetActive(false); // Clean look matching mockup (lock icon on tan node)
            }

            UpdateStarsInChip(0, isLocked: true);
        }

        private void UpdateStarsInChip(int earnedStars, bool isLocked)
        {
            if (whiteChipObject != null)
            {
                whiteChipObject.SetActive(true);
            }

            if (titleLabelText != null)
            {
                titleLabelText.color = isLocked ? new Color32(0x17, 0x17, 0x17, 140) : ThemeColors.Ink;
            }

            int starsToShow = Mathf.Clamp(earnedStars, 0, 3);
            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] == null) continue;
                starImages[i].gameObject.SetActive(true);

                if (!isLocked && i < starsToShow)
                {
                    starImages[i].color = ThemeColors.Amber; // #FFB020
                    if (starFilledSprite != null) starImages[i].sprite = starFilledSprite;
                }
                else
                {
                    starImages[i].color = ThemeColors.StarEmptyTan; // #E6E1C0 Pale Tan
                    if (starEmptySprite != null) starImages[i].sprite = starEmptySprite;
                }
            }
        }

        private IEnumerator AnimateCurrentPulse()
        {
            float timer = 0f;
            while (true)
            {
                timer += Time.unscaledDeltaTime * 2.8f;
                float scaleFactor = 1.08f + Mathf.Sin(timer) * 0.05f;
                if (rectTransform != null)
                {
                    rectTransform.localScale = baseScale * scaleFactor;
                }
                yield return null;
            }
        }

        private void OnDisable()
        {
            if (pulseCoroutine != null)
            {
                StopCoroutine(pulseCoroutine);
                pulseCoroutine = null;
            }
            if (rectTransform != null)
            {
                rectTransform.localScale = baseScale;
            }
        }
    }
}
