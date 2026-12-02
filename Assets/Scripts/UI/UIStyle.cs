using UnityEngine;
using TMPro;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Single Source of Truth ScriptableObject defining all UI styling tokens for Traffic Town 2D.
    /// Strictly complies with the "sticker" style specification:
    /// - Flat, bright colors (Sun Yellow, Ink, Purple, Lilac, Go Green, Stop Red, Amber, Locked Tan, Night Base).
    /// - Solid Ink borders (3-4px), hard drop shadows (0 blur, 5-8px Y offset).
    /// - Standardized corner radii, button heights, typography sizes, and component dimensions.
    /// </summary>
    [CreateAssetMenu(fileName = "UIStyle", menuName = "TrafficTown/UI Style", order = 1)]
    public class UIStyle : ScriptableObject
    {
        private static UIStyle instance;

        public static UIStyle Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Resources.Load<UIStyle>("UIStyle");
                    if (instance == null)
                    {
                        instance = CreateInstance<UIStyle>();
                    }
                }
                return instance;
            }
        }

        [Header("1. Color Palette (Exact Hex)")]
        [Tooltip("Main background and HUD cards (#FFF01F)")]
        public Color sunYellow = new Color32(0xFF, 0xF0, 0x1F, 0xFF);

        [Tooltip("All text, outlines, roads, and shadows (#171717)")]
        public Color ink = new Color32(0x17, 0x17, 0x17, 0xFF);

        [Tooltip("Primary buttons, pills, number badges (#8B4DFF)")]
        public Color purple = new Color32(0x8B, 0x4D, 0xFF, 0xFF);

        [Tooltip("Decoration, category tags, accents (#A96CFF)")]
        public Color lilac = new Color32(0xA9, 0x6C, 0xFF, 0xFF);

        [Tooltip("Secondary buttons, quiz cards, input chips (#FFFFFF)")]
        public Color white = new Color32(0xFF, 0xFF, 0xFF, 0xFF);

        [Tooltip("Success, safety bar, progress fill (#22C55E)")]
        public Color goGreen = new Color32(0x22, 0xC5, 0x5E, 0xFF);

        [Tooltip("Danger, lights off, speed limit ring (#DC2626)")]
        public Color stopRed = new Color32(0xDC, 0x26, 0x26, 0xFF);

        [Tooltip("Stars, visibility bar, amber traffic light (#FFB020)")]
        public Color amber = new Color32(0xFF, 0xB0, 0x20, 0xFF);

        [Tooltip("Locked level nodes (#CFC9A0)")]
        public Color lockedTan = new Color32(0xCF, 0xC9, 0xA0, 0xFF);

        [Tooltip("Empty star outline tint (#E6E1C0)")]
        public Color starEmptyTan = new Color32(0xE6, 0xE1, 0xC0, 0xFF);

        [Tooltip("Night scene background - dark purple-black (#0E0A1F)")]
        public Color nightBase = new Color32(0x0E, 0x0A, 0x1F, 0xFF);

        [Tooltip("Night road (#0A0716)")]
        public Color nightRoad = new Color32(0x0A, 0x07, 0x16, 0xFF);

        [Tooltip("Night sidewalk (#17112E)")]
        public Color nightSidewalk = new Color32(0x17, 0x11, 0x2E, 0xFF);

        [Tooltip("Quiz answer correct fill (#BBF7D0)")]
        public Color quizCorrectFill = new Color32(0xBB, 0xF7, 0xD0, 0xFF);

        [Tooltip("Quiz answer wrong fill (#FECACA)")]
        public Color quizWrongFill = new Color32(0xFE, 0xCA, 0xCA, 0xFF);

        [Header("2. Component Rules - Borders & Shadows")]
        public float defaultBorderWidth = 4f;
        public float chipBorderWidth = 3f;
        public float primaryShadowOffset = 8f;
        public float secondaryShadowOffset = 6f;
        public float iconShadowOffset = 5f;
        public float keycapShadowOffset = 3f;
        public float cardShadowOffset = 6f;

        [Header("3. Corner Radii")]
        public float cardRadius = 24f;
        public float primaryButtonRadius = 30f;
        public float secondaryButtonRadius = 24f;
        public float keycapRadius = 10f;

        [Header("4. Dimensions")]
        public float primaryButtonHeight = 96f;
        public float secondaryButtonHeight = 72f;
        public float iconButtonSize = 56f;
        public float backButtonHeight = 56f;
        public float buttonStackWidth = 420f;
        public float keycapSize = 40f;
        public float levelNodeSize = 86f;
        public float progressBarHeight = 18f;

        [Header("5. Typography Sizes")]
        public float fontSizeGameTitle = 108f;
        public float fontSizeScreenTitle = 64f;
        public float fontSizeQuestion = 32f;
        public float fontSizeCardTitle = 28f;
        public float fontSizeButtonPrimary = 36f;
        public float fontSizeButtonSecondary = 26f;
        public float fontSizeBody = 18f;
        public float fontSizeSmallLabel = 14f;

        [Header("6. Fonts")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;

        public TMP_FontAsset HeadingFont
        {
            get => headingFont != null ? headingFont : FallbackFont;
            set => headingFont = value;
        }

        public TMP_FontAsset BodyFont
        {
            get => bodyFont != null ? bodyFont : FallbackFont;
            set => bodyFont = value;
        }

        public static TMP_FontAsset FallbackFont =>
            Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ??
            TMP_Settings.defaultFontAsset;
    }
}
