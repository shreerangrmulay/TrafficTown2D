using UnityEngine;

namespace TrafficTown2D.UI
{
    [CreateAssetMenu(fileName = "TrafficTownTheme", menuName = "TrafficTown/Theme", order = 1)]
    public class TrafficTownTheme : ScriptableObject
    {
        private static TrafficTownTheme instance;

        public static TrafficTownTheme Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = Resources.Load<TrafficTownTheme>("TrafficTownTheme");
                    if (instance == null)
                    {
                        instance = CreateInstance<TrafficTownTheme>();
                    }
                }
                return instance;
            }
        }

        [Header("Brand & Primary Colors")]
        [SerializeField] private Color primaryColor = new Color32(0x4F, 0x46, 0xE5, 0xFF);      // Electric Indigo (#4F46E5)
        [SerializeField] private Color secondaryColor = new Color32(0x38, 0xBD, 0xF8, 0xFF);    // Sky Blue (#38BDF8)
        [SerializeField] private Color accentColor = new Color32(0xFA, 0xCC, 0x15, 0xFF);       // Warm Gold (#FACC15)
        [SerializeField] private Color backgroundColor = new Color32(0x16, 0x21, 0x3E, 0xFF);   // Deep Slate Navy (#16213E)

        [Header("Cards & Panels")]
        [SerializeField] private Color cardDarkColor = new Color32(0x16, 0x21, 0x3E, 0xF0);     // Deep Slate Navy (~0.94 alpha)
        [SerializeField] private Color cardLightColor = new Color32(0x1E, 0x29, 0x3B, 0xF5);    // Elevated Slate (#1E293B)
        [SerializeField] private Color cardBorderColor = new Color32(0xFA, 0xCC, 0x15, 0xFF);   // Warm Gold 2px outline

        [Header("Typography")]
        [SerializeField] private Color textPrimaryColor = new Color32(0xF8, 0xFA, 0xFC, 0xFF);  // Pure White (#F8FAFC)
        [SerializeField] private Color textDarkColor = new Color32(0x0F, 0x17, 0x2A, 0xFF);     // Dark Slate (#0F172A)
        [SerializeField] private Color textSecondaryColor = new Color32(0xCB, 0xD5, 0xE1, 0xFF);// Soft Cool Grey (#CBD5E1)

        [Header("Status & Feedback")]
        [SerializeField] private Color successColor = new Color32(0x10, 0xB9, 0x81, 0xFF);      // Emerald (#10B981)
        [SerializeField] private Color warningColor = new Color32(0xF5, 0x9E, 0x0B, 0xFF);      // Amber (#F59E0B)
        [SerializeField] private Color dangerColor = new Color32(0xEF, 0x44, 0x44, 0xFF);       // Crimson (#EF4444)

        [Header("Environment")]
        [SerializeField] private Color roadColor = new Color32(0x0F, 0x17, 0x2A, 0xFF);         // Dark Slate Asphalt
        [SerializeField] private Color roadMarkingColor = new Color32(0xFA, 0xCC, 0x15, 0xFF);  // Warm Gold Marking
        [SerializeField] private Color roadStripeColor = new Color32(0xF8, 0xFA, 0xFC, 0xFF);   // Pure White Stripe
        [SerializeField] private Color sidewalkColor = new Color(0.72f, 0.76f, 0.74f, 1f);
        [SerializeField] private Color sidewalkCurbColor = new Color32(0x0F, 0x17, 0x2A, 0xFF);
        [SerializeField] private Color grassColor = new Color(0.40f, 0.72f, 0.38f, 1f);

        [Header("Buttons")]
        [SerializeField] private Color buttonPrimaryColor = new Color32(0x4F, 0x46, 0xE5, 0xFF);
        [SerializeField] private Color buttonHoverColor = new Color32(0x63, 0x66, 0xF1, 0xFF);
        [SerializeField] private Color buttonPressedColor = new Color32(0x43, 0x38, 0xCA, 0xFF);
        [SerializeField] private Color buttonSuccessColor = new Color32(0x10, 0xB9, 0x81, 0xFF);
        [SerializeField] private Color buttonDangerColor = new Color32(0xEF, 0x44, 0x44, 0xFF);

        [Header("Metrics")]
        [SerializeField] private float cardCornerRadius = 20f;
        [SerializeField] private float buttonCornerRadius = 18f;
        [SerializeField] private int headerFontSize = 24;
        [SerializeField] private int subheaderFontSize = 18;
        [SerializeField] private int bodyFontSize = 14;

        // Static Property Accessors - light pastel UI theme harmonizing with baby pink menu
        public static Color PrimaryColor => ThemeColors.LightPrimaryLavender;
        public static Color SecondaryColor => ThemeColors.SkyBlue;
        public static Color AccentColor => ThemeColors.LightTextViolet;
        public static Color BackgroundColor => ThemeColors.LightSkyMist;

        public static Color CardDarkColor => ThemeColors.LightCardCream;
        public static Color CardLightColor => ThemeColors.LightSkyMist;
        public static Color CardBorderColor => ThemeColors.SkyBlue;

        public static Color TextPrimaryColor => ThemeColors.LightTextInk;
        public static Color TextDarkColor => ThemeColors.LightTextInk;
        public static Color TextSecondaryColor => ThemeColors.LightTextMuted;

        public static Color SuccessColor => ThemeColors.Emerald;
        public static Color WarningColor => ThemeColors.Amber;
        public static Color DangerColor => ThemeColors.Crimson;

        public static Color RoadColor => ThemeColors.DarkSlate;
        public static Color RoadMarkingColor => ThemeColors.WarmGold;
        public static Color RoadStripeColor => ThemeColors.PureWhite;
        public static Color SidewalkColor => new Color(0.88f, 0.88f, 0.88f, 1f);
        public static Color SidewalkCurbColor => ThemeColors.DarkSlate;
        public static Color GrassColor => new Color(0.40f, 0.72f, 0.38f, 1f);

        public static Color ButtonPrimaryColor => ThemeColors.LightPrimaryLavender;
        public static Color ButtonHoverColor => ThemeColors.LightPrimaryLavenderHover;
        public static Color ButtonPressedColor => ThemeColors.LightPrimaryLavenderPressed;
        public static Color ButtonSuccessColor => ThemeColors.LightMint;
        public static Color ButtonDangerColor => ThemeColors.LightCoral;

        public static float CardCornerRadius => Instance.cardCornerRadius;
        public static float ButtonCornerRadius => Instance.buttonCornerRadius;
        public static int HeaderFontSize => Instance.headerFontSize;
        public static int SubheaderFontSize => Instance.subheaderFontSize;
        public static int BodyFontSize => Instance.bodyFontSize;
    }
}
