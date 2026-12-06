# Traffic Town 2D — UI Style Guide & High-Contrast Design System

This document specifies the single source of truth for the visual language, color palette, typography, and UI components of **Traffic Town 2D**.
All screens (**Main Menu**, **Level Select**, **In-Level HUDs for Levels 1–14**, **Road Safety Quiz**, and **Universal Modals**) share one cohesive, high-contrast **Deep Slate Navy & Warm Gold** theme with crisp `2px` outlines and readable typography.

---

## 1. Single Source of Truth

All styling tokens are defined in code in two central locations:
- [`ThemeColors.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/ThemeColors.cs): Exact compile-time `Color` and `Color32` constants and hex tokens.
- [`UIStyle.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/UIStyle.cs): Shared `ScriptableObject` containing tokens for colors, typography sizes, corner radii, borders, and shadows.

All legacy `TrafficTownTheme` calls route directly into `ThemeColors`.

---

## 2. Unified Color Palette (Exact Hex Tokens)

| Role | Name | Hex Code | Usage Notes |
| :--- | :--- | :--- | :--- |
| **Backdrops, Cards & Modals** | **Deep Slate Navy** | `#16213E` | Menu/Quiz/Level Select backdrops (100% alpha); HUD cards & modals (`alpha ~0.94`) |
| **Elevated Surfaces & Sub-Cards** | **Elevated Slate** | `#1E293B` | Secondary buttons, inner content boxes, quiz cards inside modals |
| **Primary Outlines, Badges & Accents** | **Warm Gold** | `#FACC15` | Crisp `2px` card/modal outlines, badges, keycaps, title accents, dashed road markings |
| **Secondary Outlines & Info** | **Sky Blue** | `#38BDF8` | Crisp `2px` secondary outlines, telemetry borders, info pills, hover highlights |
| **Titles & Mission / Rule Text** | **Pure White** | `#F8FAFC` | Primary headings, mission checklist text, rule instructions, button labels |
| **Subtitles & Descriptions** | **Soft Cool Grey** | `#CBD5E1` | Subtitles, explanatory captions, secondary telemetry labels |
| **Primary Action Buttons** | **Electric Indigo** | `#4F46E5` | `PLAY`, `GOT IT`, `NEXT`, `RETRY`, `NEXT LEVEL`, `RESUME`, `NEXT QUESTION` + bold white text |
| **Positive / Safe States** | **Emerald** | `#10B981` | Safety bars, safe action banners, correct quiz answers, helmets secured |
| **Caution States** | **Amber** | `#F59E0B` | Caution pills, turn signal active, speed/yield warnings (**pair strictly with Dark Slate `#0F172A` text**) |
| **Violation / Danger States** | **Crimson** | `#EF4444` | Rule violations, speeding, hazards, wrong answers (**pair with Pure White `#F8FAFC` text**) |
| **Dark Contrast & Roads** | **Dark Slate** | `#0F172A` | Text on Amber caution pills (`#F59E0B`) and White speed signs, road strips, modal scrims |
| **Locked Level Nodes** | **Muted Slate** | `#334155` | Unearned level nodes on Level Select map |
| **Empty Stars** | **Star Slate** | `#475569` | Unearned star slots inside level node chips |
| **Night Sky / Road / Walk** | **Night Base / Road / Walk** | `#0E0A1F` / `#0A0716` / `#17112E` | Dark night environment surfaces for Levels 3 & 4 |

> **CONTRAST RULE**: Neon-yellow (`#FFF000` / `#FFF01F`) card fills are completely eliminated. White or pale-grey text must **never** be placed on yellow/gold or amber surfaces. All Amber (`#F59E0B`) caution surfaces use dark `#0F172A` text; all Warm Gold (`#FACC15`) and Sky Blue (`#38BDF8`) highlights either sit as borders/badges/text on Deep Slate Navy (`#16213E`) or pair with Dark Slate (`#0F172A`) text when filled.

---

## 3. Component Construction & Outlines

Every card, modal, button, pill, chip, and keycap conforms to the unified Deep Slate Navy component style:
1. **Crisp 2px Outline**: Solid `2px` **Warm Gold (`#FACC15`)** outline on primary HUD cards, modals, and primary buttons; solid `2px` **Sky Blue (`#38BDF8`)** outline on secondary cards, telemetry panels, quiz options, and secondary buttons.
2. **Subtle Drop Shadow**: Clean dark shadow (`#0F172A`, `5–6px` vertical Y offset) separating cards from the road/game canvas.
3. **Rounded Corners**: `20–24px` for cards and modals, `18–24px` for buttons, full capsules for pills and chips, `10px` for keycaps.
4. **Translucent HUD / Modal Cards**: `#16213E` at `alpha ~0.94` (`240/255`) so gameplay remains subtly framed while preserving high contrast for `#F8FAFC` and `#CBD5E1` text.

### Interactive Physics (`StickerButton.cs`)
- **Default State**: Elevated with drop shadow visible underneath and `2px` outline intact.
- **Hover State**: Slight upward lift of `2px` (`Vector2(0, +2)`).
- **Pressed State**: Button face depresses downward by the shadow offset and shadow hides.
- **Disabled State**: Dark muted slate fill (`#1E293B` at 55% alpha), muted grey text (`#94A3B8`), shadow hidden.

---

## 4. Reusable UI Components

### Buttons
- **PrimaryButton**: Electric Indigo (`#4F46E5`) fill, `2px` Warm Gold (`#FACC15`) or Sky Blue (`#38BDF8`) accent outline, Pure White (`#F8FAFC`) bold text.
- **SecondaryButton**: Elevated Slate (`#1E293B`, alpha ~0.96) fill, `2px` Sky Blue (`#38BDF8`) outline, Pure White (`#F8FAFC`) bold text, optional Warm Gold (`#FACC15`) circular icon badge with Dark Slate (`#0F172A`) symbol.
- **IconButton** (Pause, Sound, Map Nav): Elevated Slate (`#1E293B`) or Deep Slate Navy (`#16213E`) circle (`48–56px`), `2px` Warm Gold (`#FACC15`) outline, Pure White (`#F8FAFC`) / Warm Gold symbol.
- **BackButton**: Elevated Slate (`#1E293B`) pill, `2px` Sky Blue (`#38BDF8`) outline, Pure White (`#F8FAFC`) bold text (`← MENU`).

### Badges, Pills & KeyCaps
- **Level / Mission Pill**: Electric Indigo (`#4F46E5`) fill with Pure White (`#F8FAFC`) text or Warm Gold (`#FACC15`) fill with Dark Slate (`#0F172A`) text.
- **Category / Subtitle Badge**: Warm Gold (`#FACC15`) fill with Dark Slate (`#0F172A`) text, or Electric Indigo (`#4F46E5`) / Sky Blue (`#38BDF8`) accented pill.
- **KeyCap Hints**: Deep Slate Navy (`#16213E`) pill bar with `2px` Sky Blue (`#38BDF8`) outline; KeyCap tiles use `#1E293B` fill with `2px` Warm Gold (`#FACC15`) outline and **Warm Gold (`#FACC15`)** key label paired with **Pure White (`#F8FAFC`)** or **Soft Cool Grey (`#CBD5E1`)** action text.

### Status Pills & Meters
- **Positive / Safe**: Emerald (`#10B981`) fill, Pure White (`#F8FAFC`) text.
- **Caution / Wait / Signal Active**: Amber (`#F59E0B`) fill, **Dark Slate (`#0F172A`)** text.
- **Violation / Hazard**: Crimson (`#EF4444`) fill, Pure White (`#F8FAFC`) text.
- **Speed Limit Sign**: Traditional circular white sign face with Crimson (`#EF4444`) outer ring and Dark Slate (`#0F172A`) number.

---

## 5. Typography Scale & Hierarchy

- **Titles & Mission / Rule Text**: Pure White (`#F8FAFC`), Bold (`16–36px` in HUD/Modals, `64–96px` on Menu/Level Select).
- **Subtitles & Descriptions**: Soft Cool Grey (`#CBD5E1`), Regular/SemiBold (`12–24px`).
- **Badges & KeyCaps**: Warm Gold (`#FACC15`) bold text on dark slate, or Dark Slate (`#0F172A`) bold text on Warm Gold / Amber fills.

---

## 6. Unified Screen Specifications

- **Main Menu**: Deep Slate Navy (`#16213E`) backdrop, dark road & dipping skyline accented with Warm Gold (`#FACC15`) dashed markings, bold Warm Gold (`#FACC15`) / Pure White (`#F8FAFC`) "Traffic Town" title with Sky Blue (`#38BDF8`) depth shadow and rotated Warm Gold "2D" badge, Soft Cool Grey (`#CBD5E1`) subtitle, Electric Indigo (`#4F46E5`) `PLAY` button, Elevated Slate (`#1E293B`) + Sky Blue border secondary buttons.
- **Level Select**: Deep Slate Navy (`#16213E`) backdrop, Warm Gold (`#FACC15`) `"Level select"` header, dark road path with Warm Gold (`#FACC15`) dashed centerline, Electric Indigo (`#4F46E5`) level nodes with Warm Gold double-ring for the active level, Deep Slate Navy (`#16213E`) info chips with Pure White (`#F8FAFC`) names and Warm Gold stars.
- **Road Safety Quiz**: Deep Slate Navy (`#16213E`) backdrop with Warm Gold dashed road strip, Deep Slate Navy (`#16213E`, alpha ~0.94) Header/Question/Feedback/Modal cards with `2px` Warm Gold (`#FACC15`) or Sky Blue (`#38BDF8`) outlines, Pure White (`#F8FAFC`) question & option text, Electric Indigo (`#4F46E5`) `NEXT QUESTION` button, Emerald (`#10B981`) correct & Crimson (`#EF4444`) wrong feedback states.
- **In-Level HUDs & Modals (Levels 1–14)**: Uniform Deep Slate Navy (`#16213E`, alpha ~0.94) cards and modals with `2px` Warm Gold (`#FACC15`) / Sky Blue (`#38BDF8`) borders, Pure White (`#F8FAFC`) titles & mission/rule text, Soft Cool Grey (`#CBD5E1`) descriptions, Electric Indigo (`#4F46E5`) primary action buttons (`GOT IT`, `NEXT LEVEL`, `RETRY`, `RESUME`), and standardized Emerald / Amber (`#0F172A` text) / Crimson status pills.
