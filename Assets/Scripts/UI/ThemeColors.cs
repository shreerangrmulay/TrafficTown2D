using UnityEngine;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Centralized color palette and tokens for Traffic Town 2D.
    /// Unified high-contrast Deep Slate Navy theme:
    /// - Deep Slate Navy (#16213E) backdrop & cards (~0.94 alpha) with crisp 2px Warm Gold (#FACC15) or Sky Blue (#38BDF8) outlines.
    /// - Pure White (#F8FAFC) titles/rule text, Soft Cool Grey (#CBD5E1) subtitles/descriptions, Warm Gold (#FACC15) badges/keycaps.
    /// - Electric Indigo (#4F46E5) primary buttons, Emerald (#10B981) positive, Amber (#F59E0B) + Dark Slate (#0F172A) cautions, Crimson (#EF4444) violations.
    /// </summary>
    public static class ThemeColors
    {
        // -------------------------------------------------------------
        // Unified High-Contrast Palette (Exact Hex)
        // -------------------------------------------------------------
        /// <summary>Deep Slate Navy for screen backdrops, sky, and opaque modal bases (#16213E).</summary>
        public static readonly Color DeepSlateNavy = new Color32(0x16, 0x21, 0x3E, 0xFF);
        /// <summary>Warm White for HUD cards & modals (#FFF8FA, a=245).</summary>
        public static readonly Color CardNavy = new Color32(0xFF, 0xF8, 0xFA, 0xF5);
        /// <summary>Baby Pink / Blush White elevated surface for inner boxes & secondary buttons (#FFD1DC, a=245).</summary>
        public static readonly Color CardSlate = new Color32(0xFF, 0xD1, 0xDC, 0xF5);
        /// <summary>Dark Plum / Slate used for high-contrast text on Baby Pink / Warm White (#2A1438).</summary>
        public static readonly Color DarkSlate = new Color32(0x2A, 0x14, 0x38, 0xFF);
        /// <summary>Translucent blush-plum modal dim overlay (rgba(42,20,56,0.35)).</summary>
        public static readonly Color ModalBackdrop = new Color32(0x2A, 0x14, 0x38, 0x5A);

        /// <summary>Warm Gold for crisp 2px primary outlines, badges, keycaps, title accents, stars, and road markings (#FACC15).</summary>
        public static readonly Color WarmGold = new Color32(0xFA, 0xCC, 0x15, 0xFF);
        /// <summary>Sky Blue for secondary 2px outlines, telemetry cards, and info highlights (#38BDF8).</summary>
        public static readonly Color SkyBlue = new Color32(0x38, 0xBD, 0xF8, 0xFF);

        /// <summary>Pure White for titles, mission/rule text, and bold button labels (#F8FAFC).</summary>
        public static readonly Color PureWhite = new Color32(0xF8, 0xFA, 0xFC, 0xFF);
        /// <summary>Soft Cool Grey for subtitles, descriptions, and secondary captions (#CBD5E1).</summary>
        public static readonly Color SoftCoolGrey = new Color32(0xCB, 0xD5, 0xE1, 0xFF);
        /// <summary>Muted slate grey for disabled labels and placeholders (#94A3B8).</summary>
        public static readonly Color MutedSlate = new Color32(0x94, 0xA3, 0xB8, 0xFF);

        /// <summary>Electric Indigo for primary buttons (PLAY, GOT IT, NEXT, RETRY) and active pills (#4F46E5).</summary>
        public static readonly Color ElectricIndigo = new Color32(0x4F, 0x46, 0xE5, 0xFF);
        public static readonly Color ElectricIndigoHover = new Color32(0x63, 0x66, 0xF1, 0xFF);
        public static readonly Color ElectricIndigoPressed = new Color32(0x43, 0x38, 0xCA, 0xFF);

        /// <summary>Emerald for positive/safe states, safety meters, and correct quiz answers (#10B981).</summary>
        public static readonly Color Emerald = new Color32(0x10, 0xB9, 0x81, 0xFF);
        /// <summary>Dark translucent Emerald fill for correct quiz options (#064E3B).</summary>
        public static readonly Color QuizCorrectFill = new Color32(0x06, 0x4E, 0x3B, 0xFA);

        /// <summary>Amber for caution states and ratings — pair strictly with DarkSlate (#0F172A) text (#F59E0B).</summary>
        public static readonly Color Amber = new Color32(0xF5, 0x9E, 0x0B, 0xFF);

        /// <summary>Crimson for violations, speeding, hazards, and wrong answers with PureWhite text (#EF4444).</summary>
        public static readonly Color Crimson = new Color32(0xEF, 0x44, 0x44, 0xFF);
        /// <summary>Dark translucent Crimson fill for wrong quiz options (#7F1D1D).</summary>
        public static readonly Color QuizWrongFill = new Color32(0x7F, 0x1D, 0x1D, 0xFA);

        // -------------------------------------------------------------
        // Semantic & Backwards-Compatibility Aliases
        // -------------------------------------------------------------
        /// <summary>Warm Gold alias retained for in-world markings/helmets; UI cards must use CardNavy.</summary>
        public static readonly Color SunYellow = WarmGold;
        public static readonly Color PrimaryYellow = WarmGold;

        /// <summary>Dark Ink (#0F172A) for world tires/roads/visors and dark text on white/amber badges.</summary>
        public static readonly Color Ink = DarkSlate;
        public static readonly Color InkBlack = DarkSlate;

        /// <summary>Maps legacy Purple references to Electric Indigo (#4F46E5).</summary>
        public static readonly Color Purple = ElectricIndigo;
        public static readonly Color AccentPurple = ElectricIndigo;
        public static readonly Color AccentPurpleDark = ElectricIndigoPressed;
        public static readonly Color AccentPurpleLight = ElectricIndigoHover;

        /// <summary>Maps legacy Lilac references to Sky Blue (#38BDF8) for cohesive cool highlights.</summary>
        public static readonly Color Lilac = SkyBlue;

        public static readonly Color White = PureWhite;

        public static readonly Color GoGreen = Emerald;
        public static readonly Color TrafficGreen = Emerald;

        public static readonly Color StopRed = Crimson;
        public static readonly Color TrafficRed = Crimson;

        public static readonly Color TrafficAmber = Amber;
        public static readonly Color StarFilled = WarmGold;

        /// <summary>Soft Blush White for locked level nodes (#FFF0F5).</summary>
        public static readonly Color LockedTan = new Color32(0xFF, 0xF0, 0xF5, 0xFF);
        public static readonly Color LockedGrey = LockedTan;
        public static readonly Color LockedDark = new Color32(0xFF, 0xE4, 0xEC, 0xFF);

        /// <summary>Muted slate for empty stars inside chips (#475569).</summary>
        public static readonly Color StarEmptyTan = new Color32(0x47, 0x55, 0x69, 0xFF);
        public static readonly Color StarEmpty = StarEmptyTan;

        /// <summary>Night base background (#0E0A1F).</summary>
        public static readonly Color NightBase = new Color32(0x0E, 0x0A, 0x1F, 0xFF);
        /// <summary>Night road surface (#0A0716).</summary>
        public static readonly Color NightRoad = new Color32(0x0A, 0x07, 0x16, 0xFF);
        /// <summary>Night sidewalk (#17112E).</summary>
        public static readonly Color NightSidewalk = new Color32(0x17, 0x11, 0x2E, 0xFF);

        /// <summary>Road dashed Warm Gold lane marking color (#FACC15).</summary>
        public static readonly Color RoadDashedYellow = WarmGold;

        // -------------------------------------------------------------
        // Kid-Friendly Baby Pink & Creamy White Theme (Main Menu & Level Select ONLY)
        // -------------------------------------------------------------
        /// <summary>Soft pastel baby pink canvas background for Main Menu (#FFD6E8).</summary>
        public static readonly Color MenuBabyPink = new Color32(0xFF, 0xD6, 0xE8, 0xFF);
        /// <summary>Soft blush-cream map background for Level Select (#FFEBF3).</summary>
        public static readonly Color MenuBlushCream = new Color32(0xFF, 0xEB, 0xF3, 0xFF);
        /// <summary>Crisp snowy white surface for secondary cards, chips, and buttons (#FFFDFD).</summary>
        public static readonly Color MenuSnowWhite = new Color32(0xFF, 0xFD, 0xFD, 0xFF);
        /// <summary>Playful bubblegum pink for primary PLAY button and current node (#FF5C9E).</summary>
        public static readonly Color MenuBubblegumPink = new Color32(0xFF, 0x5C, 0x9E, 0xFF);
        /// <summary>Candy strawberry pink for unlocked/completed level nodes & accents (#FF7FB3).</summary>
        public static readonly Color MenuCandyPink = new Color32(0xFF, 0x7F, 0xB3, 0xFF);
        /// <summary>Pastel rose border for snowy white cards/buttons (#FF8FBC).</summary>
        public static readonly Color MenuRoseOutline = new Color32(0xFF, 0x8F, 0xBC, 0xFF);
        /// <summary>Soft rose shadow for tactile sticker depth (#C84B7F).</summary>
        public static readonly Color MenuRoseShadow = new Color32(0xC8, 0x4B, 0x7F, 0xFF);
        /// <summary>Deep berry-plum text for high-contrast kid-friendly readability on white/pink (#5B1F3A).</summary>
        public static readonly Color MenuBerryText = new Color32(0x5B, 0x1F, 0x3A, 0xFF);
        /// <summary>Gentle dusty-blush locked node surface (#F2D2E1).</summary>
        public static readonly Color MenuLockedBlush = new Color32(0xF2, 0xD2, 0xE1, 0xFF);
        /// <summary>Muted dusty-rose for locked icons & disabled nav arrows (#B97C98).</summary>
        public static readonly Color MenuMutedRose = new Color32(0xB9, 0x7C, 0x98, 0xFF);
        /// <summary>Soft plum-slate road color for kid-friendly Level Select map (#664B60).</summary>
        public static readonly Color MenuRoadPlum = new Color32(0x66, 0x4B, 0x60, 0xFF);

        // -------------------------------------------------------------
        // Unified Light Pastel In-Game UI Theme (Levels 1-14 & Quiz)
        // Airy pearl/sky/lavender/mint/butter surfaces harmonizing with Baby Pink menu
        // -------------------------------------------------------------
        /// <summary>Creamy Pearl White for primary in-game HUD cards & modals (#FFFDFC, ~96% alpha).</summary>
        public static readonly Color LightCardCream = new Color32(0xFF, 0xFD, 0xFC, 0xF5);
        /// <summary>Soft Pastel Sky Mist for inner boxes, secondary buttons, tracks, and telemetry (#E6F4FE).</summary>
        public static readonly Color LightSkyMist = new Color32(0xE6, 0xF4, 0xFE, 0xFA);
        /// <summary>Soft Pastel Lavender for mission badges, category pills, and gentle highlights (#F3E8FF).</summary>
        public static readonly Color LightLavender = new Color32(0xF3, 0xE8, 0xFF, 0xFA);
        /// <summary>Pastel Periwinkle-Lavender for primary CTA buttons (GOT IT, NEXT, RESUME, RETRY) (#DDD6FE).</summary>
        public static readonly Color LightPrimaryLavender = new Color32(0xDD, 0xD6, 0xFE, 0xFF);
        public static readonly Color LightPrimaryLavenderHover = new Color32(0xED, 0xE9, 0xFE, 0xFF);
        public static readonly Color LightPrimaryLavenderPressed = new Color32(0xC4, 0xB5, 0xFD, 0xFF);
        /// <summary>Soft Violet border for primary lavender buttons (#8B5CF6).</summary>
        public static readonly Color LightLavenderBorder = new Color32(0x8B, 0x5C, 0xF6, 0xFF);
        /// <summary>Pastel Mint Cream for safe/positive banners, active helmets, and correct answers (#DCFCE7).</summary>
        public static readonly Color LightMint = new Color32(0xDC, 0xFC, 0xE7, 0xFA);
        /// <summary>Pastel Butter Cream for cautions, blinking turn indicators, and keycaps (#FEF3C7).</summary>
        public static readonly Color LightButter = new Color32(0xFE, 0xF3, 0xC7, 0xFA);
        /// <summary>Light Coral-Red for danger/violation banners, unequipped alerts, and wrong highlights (#FEE2E2).</summary>
        public static readonly Color LightCoral = new Color32(0xFE, 0xE2, 0xE2, 0xFA);
        /// <summary>Light Soft Sky-Cream backdrop for level minimaps (#F0F9FF).</summary>
        public static readonly Color LightMinimapBg = new Color32(0xF0, 0xF9, 0xFF, 0xF8);
        /// <summary>Light cool periwinkle-slate drop shadow for tactile sticker cards (#94A3B8, 60% alpha).</summary>
        public static readonly Color LightCardShadow = new Color32(0x94, 0xA3, 0xB8, 0x99);
        /// <summary>Light frosted slate scrim behind modals (#475569, 50% alpha).</summary>
        public static readonly Color LightModalBackdrop = new Color32(0x47, 0x55, 0x69, 0x80);

        /// <summary>Deep Slate Ink text for crisp high contrast on all light pastel surfaces (#1E293B).</summary>
        public static readonly Color LightTextInk = new Color32(0x1E, 0x29, 0x3B, 0xFF);
        /// <summary>Cool Slate text for subtitles, units, and secondary labels on light cards (#475569).</summary>
        public static readonly Color LightTextMuted = new Color32(0x47, 0x55, 0x69, 0xFF);
        /// <summary>Soft Slate disabled/placeholder text on light backgrounds (#64748B).</summary>
        public static readonly Color LightTextDisabled = new Color32(0x64, 0x74, 0x8B, 0xFF);
        /// <summary>Deep Forest Emerald text paired with LightMint (#065F46).</summary>
        public static readonly Color LightTextPositive = new Color32(0x06, 0x5F, 0x46, 0xFF);
        /// <summary>Deep Amber-Brown text paired with LightButter (#78350F).</summary>
        public static readonly Color LightTextWarning = new Color32(0x78, 0x35, 0x0F, 0xFF);
        /// <summary>Deep Crimson text paired with LightCoral (#991B1B).</summary>
        public static readonly Color LightTextDanger = new Color32(0x99, 0x1B, 0x1B, 0xFF);
        /// <summary>Deep Violet text paired with LightLavender (#4C1D95).</summary>
        public static readonly Color LightTextViolet = new Color32(0x4C, 0x1D, 0x95, 0xFF);
    }
}
