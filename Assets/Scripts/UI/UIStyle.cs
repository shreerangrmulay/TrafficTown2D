using UnityEngine;
using TMPro;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Single Source of Truth ScriptableObject defining all UI styling tokens for Traffic Town 2D.
    /// Unified High-Contrast Theme:
    /// - Deep Slate Navy (#16213E, ~0.94 alpha) cards & modals with crisp 2px Warm Gold (#FACC15) or Sky Blue (#38BDF8) outlines.
    /// - Pure White (#F8FAFC) titles/rules, Soft Cool Grey (#CBD5E1) descriptions, Warm Gold (#FACC15) badges/keycaps.
    /// - Electric Indigo (#4F46E5) primary buttons, Emerald (#10B981) positive, Amber (#F59E0B + #0F172A text) cautions, Crimson (#EF4444) violations.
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

        [Header("1. Unified Light Pastel Color Palette (Exact Hex)")]
        [Tooltip("Soft Sky Mist backdrop (#E6F4FE)")]
        public Color deepSlateNavy = new Color32(0xE6, 0xF4, 0xFE, 0xFF);

        [Tooltip("Creamy Pearl White card/modal fill (#FFFDFC)")]
        public Color cardNavy = new Color32(0xFF, 0xFD, 0xFC, 0xF5);

        [Tooltip("Pastel Sky Mist surface for secondary buttons and sub-cards (#E6F4FE)")]
        public Color cardSlate = new Color32(0xE6, 0xF4, 0xFE, 0xFA);

        [Tooltip("Deep Slate Ink for crisp dark text on light cards (#1E293B)")]
        public Color darkSlate = new Color32(0x1E, 0x29, 0x3B, 0xFF);

        [Tooltip("Warm Gold stars and accents (#FACC15)")]
        public Color warmGold = new Color32(0xFA, 0xCC, 0x15, 0xFF);

        [Tooltip("Sky Blue secondary outline and info accents (#38BDF8)")]
        public Color skyBlue = new Color32(0x38, 0xBD, 0xF8, 0xFF);

        [Tooltip("Deep Slate Ink titles and mission/rule text (#1E293B)")]
        public Color pureWhite = new Color32(0x1E, 0x29, 0x3B, 0xFF);

        [Tooltip("Cool Slate subtitles and descriptions (#475569)")]
        public Color softCoolGrey = new Color32(0x47, 0x55, 0x69, 0xFF);

        [Tooltip("Pastel Periwinkle-Lavender primary action buttons (#DDD6FE)")]
        public Color electricIndigo = new Color32(0xDD, 0xD6, 0xFE, 0xFF);

        [Tooltip("Emerald positive/safe state (#10B981)")]
        public Color emerald = new Color32(0x10, 0xB9, 0x81, 0xFF);

        [Tooltip("Amber caution state — pair with #0F172A text (#F59E0B)")]
        public Color amber = new Color32(0xF5, 0x9E, 0x0B, 0xFF);

        [Tooltip("Crimson violation/danger state with white text (#EF4444)")]
        public Color crimson = new Color32(0xEF, 0x44, 0x44, 0xFF);

        [Tooltip("Locked level nodes (#334155)")]
        public Color lockedSlate = new Color32(0x33, 0x41, 0x55, 0xFF);

        [Tooltip("Empty star tint (#475569)")]
        public Color starEmptySlate = new Color32(0x47, 0x55, 0x69, 0xFF);

        [Tooltip("Night scene background (#0E0A1F)")]
        public Color nightBase = new Color32(0x0E, 0x0A, 0x1F, 0xFF);

        [Tooltip("Night road (#0A0716)")]
        public Color nightRoad = new Color32(0x0A, 0x07, 0x16, 0xFF);

        [Tooltip("Night sidewalk (#17112E)")]
        public Color nightSidewalk = new Color32(0x17, 0x11, 0x2E, 0xFF);

        [Tooltip("Quiz answer correct fill (#064E3B)")]
        public Color quizCorrectFill = new Color32(0x06, 0x4E, 0x3B, 0xFA);

        [Tooltip("Quiz answer wrong fill (#7F1D1D)")]
        public Color quizWrongFill = new Color32(0x7F, 0x1D, 0x1D, 0xFA);

        // Compatibility property aliases
        public Color sunYellow => warmGold;
        public Color ink => darkSlate;
        public Color purple => electricIndigo;
        public Color lilac => skyBlue;
        public Color white => pureWhite;
        public Color goGreen => emerald;
        public Color stopRed => crimson;
        public Color lockedTan => lockedSlate;
        public Color starEmptyTan => starEmptySlate;

        [Header("2. Component Rules - Borders & Shadows")]
        public float defaultBorderWidth = 2f;
        public float chipBorderWidth = 2f;
        public float primaryShadowOffset = 6f;
        public float secondaryShadowOffset = 4f;
        public float iconShadowOffset = 4f;
        public float keycapShadowOffset = 2f;
        public float cardShadowOffset = 5f;

        [Header("3. Corner Radii")]
        public float cardRadius = 20f;
        public float primaryButtonRadius = 24f;
        public float secondaryButtonRadius = 20f;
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
