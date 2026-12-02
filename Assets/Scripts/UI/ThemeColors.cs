using UnityEngine;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Centralized color palette and tokens for Traffic Town 2D children's road safety game.
    /// Strictly complies with the "sticker" visual language spec:
    /// - Flat, bright colors, solid Ink outlines (3-4px), hard drop shadows.
    /// - No gradients, no glows, no soft shadows, no translucent panels.
    /// - All navy/blue UI colors removed.
    /// </summary>
    public static class ThemeColors
    {
        // -------------------------------------------------------------
        // Core Palette (Exact Hex)
        // -------------------------------------------------------------
        /// <summary>Sun yellow used for main backgrounds and HUD cards (#FFF01F).</summary>
        public static readonly Color SunYellow = new Color32(0xFF, 0xF0, 0x1F, 0xFF);
        /// <summary>Backwards-compatibility alias for PrimaryYellow.</summary>
        public static readonly Color PrimaryYellow = SunYellow;

        /// <summary>Ink used for all text, outlines, roads, and hard shadows (#171717).</summary>
        public static readonly Color Ink = new Color32(0x17, 0x17, 0x17, 0xFF);
        /// <summary>Backwards-compatibility alias for InkBlack.</summary>
        public static readonly Color InkBlack = Ink;

        /// <summary>Vibrant purple used for buttons, pills, and number badges with white text (#8B4DFF).</summary>
        public static readonly Color Purple = new Color32(0x8B, 0x4D, 0xFF, 0xFF);
        /// <summary>Backwards-compatibility alias for AccentPurple.</summary>
        public static readonly Color AccentPurple = Purple;
        public static readonly Color AccentPurpleDark = new Color32(0x76, 0x39, 0xE8, 0xFF);
        public static readonly Color AccentPurpleLight = new Color32(0xA2, 0x6E, 0xFF, 0xFF);

        /// <summary>Lilac used for decoration, category tags, accents (ink text only) (#A96CFF).</summary>
        public static readonly Color Lilac = new Color32(0xA9, 0x6C, 0xFF, 0xFF);

        /// <summary>Pure white for secondary buttons, quiz cards, input chips (#FFFFFF).</summary>
        public static readonly Color White = new Color32(0xFF, 0xFF, 0xFF, 0xFF);

        /// <summary>Go green for success, safety bar, progress fill (#22C55E).</summary>
        public static readonly Color GoGreen = new Color32(0x22, 0xC5, 0x5E, 0xFF);
        public static readonly Color TrafficGreen = GoGreen;

        /// <summary>Stop red for danger, lights off, speed limit ring (#DC2626).</summary>
        public static readonly Color StopRed = new Color32(0xDC, 0x26, 0x26, 0xFF);
        public static readonly Color TrafficRed = StopRed;

        /// <summary>Amber for stars, visibility bar, amber traffic light (#FFB020).</summary>
        public static readonly Color Amber = new Color32(0xFF, 0xB0, 0x20, 0xFF);
        public static readonly Color TrafficAmber = Amber;
        public static readonly Color StarFilled = Amber;

        /// <summary>Locked tan for locked level nodes (#CFC9A0).</summary>
        public static readonly Color LockedTan = new Color32(0xCF, 0xC9, 0xA0, 0xFF);
        public static readonly Color LockedGrey = LockedTan;
        public static readonly Color LockedDark = new Color32(0x4A, 0x47, 0x38, 0xFF);

        /// <summary>Pale tan for empty stars inside level select white chips (#E6E1C0).</summary>
        public static readonly Color StarEmptyTan = new Color32(0xE6, 0xE1, 0xC0, 0xFF);
        public static readonly Color StarEmpty = StarEmptyTan;

        /// <summary>Night base background - dark purple-black (#0E0A1F).</summary>
        public static readonly Color NightBase = new Color32(0x0E, 0x0A, 0x1F, 0xFF);

        /// <summary>Night road surface (#0A0716).</summary>
        public static readonly Color NightRoad = new Color32(0x0A, 0x07, 0x16, 0xFF);

        /// <summary>Night sidewalk (#17112E).</summary>
        public static readonly Color NightSidewalk = new Color32(0x17, 0x11, 0x2E, 0xFF);

        /// <summary>Road dashed yellow lane marking color (#FFF01F).</summary>
        public static readonly Color RoadDashedYellow = SunYellow;

        /// <summary>Quiz correct answer state fill (#BBF7D0).</summary>
        public static readonly Color QuizCorrectFill = new Color32(0xBB, 0xF7, 0xD0, 0xFF);

        /// <summary>Quiz wrong answer state fill (#FECACA).</summary>
        public static readonly Color QuizWrongFill = new Color32(0xFE, 0xCA, 0xCA, 0xFF);
    }
}
