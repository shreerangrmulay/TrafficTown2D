# Traffic Town 2D — UI Style Guide & Sticker Design System

This document specifies the single source of truth for the visual language and UI components of **Traffic Town 2D**.
All screens (Main Menu, Level Select, In-Level HUDs for Levels 1–6, Road Safety Quiz, and universal Modals) strictly adhere to this "Sticker" visual language designed for kids: bold ink outlines, bright sun yellow backgrounds, hard drop shadows with zero blur, rounded corners, and tactile button physics.

---

## 1. Single Source of Truth

All styling tokens are defined in code in two central locations:
- [`ThemeColors.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/ThemeColors.cs): Exact compile-time `Color` and `Color32` constants and hex tokens.
- [`UIStyle.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/UIStyle.cs): Shared `ScriptableObject` containing tokens for colors, typography sizes, corner radii, borders, and shadows.

No UI screen or script is permitted to hardcode arbitrary colors or soft shadows. All legacy `TrafficTownTheme` calls route directly into `ThemeColors`.

---

## 2. Color Palette (Exact Hex Tokens)

| Role | Name | Hex Code | Visual Preview / Notes |
| :--- | :--- | :--- | :--- |
| **Main Background & HUD Cards** | **Sun Yellow** | `#FFF01F` | High-energy background, day scenes, HUD card face fill |
| **Outlines, Text & Shadows** | **Ink** | `#171717` | Solid 4px borders, all standard text, hard drop shadows |
| **Primary Buttons & Badges** | **Purple** | `#8B4DFF` | Primary action buttons, number badges, level pills (white text) |
| **Decorations & Accents** | **Lilac** | `#A96CFF` | Category tags, title offset shadows, button icon circles (ink text) |
| **Secondary Cards & Inputs** | **White** | `#FFFFFF` | Secondary buttons, quiz cards, progress tracks, chip containers |
| **Success & Progress** | **Go Green** | `#22C55E` | Safety meters, completed checkmarks, correct answer feedback |
| **Danger & Speed Limit** | **Stop Red** | `#DC2626` | Level failure, speed limit rings, hazard warnings, lights off |
| **Ratings & Visibility** | **Amber** | `#FFB020` | Star ratings, night visibility meter, caution indicators |
| **Locked Level Nodes** | **Locked Tan**| `#CFC9A0` | Unearned level nodes on Level Select map |
| **Empty Stars** | **Star Tan** | `#E6E1C0` | Unearned star slots inside white chips |
| **Night Sky Background** | **Night Base** | `#0E0A1F` | Deep dark purple-black night background (**NOT navy**) |
| **Night Road Surface** | **Night Road** | `#0A0716` | Pitch black road surface in night scenes |
| **Night Sidewalk** | **Night Walk** | `#17112E` | Dark indigo-tinted sidewalk in night scenes |

> **RESTRICTION**: All legacy navy and blue UI colors (`#141B33`, `#1E3A5F`, `#2563EB`, `#1E8CD6`) have been completely removed from all UI screens. Blue is permitted strictly for in-world vehicles and pedestrian clothing.

---

## 3. Sticker Component Rules

Every card, button, pill, bar, and chip conforms to the sticker construction:
1. **Solid Ink Border**: 4px solid Ink outline (`#171717`) for cards, buttons, and badges; 3px for small chips and meter tracks.
2. **Hard Drop Shadow**: Pure Ink (`#171717`), 0px horizontal X offset, +5px to +8px vertical Y offset, **0 blur, 0 softness**.
3. **Rounded Corners**: 22–26px for cards, 24–30px for buttons, fully rounded (capsule) for pills and chips.
4. **No Translucency**: Flat opaque fills only. No gradients, glassmorphism, or outer glows.

### Interactive Physics (`StickerButton.cs`)
- **Default State**: Elevated with full hard drop shadow visible underneath.
- **Hover State**: Slight upward lift of 2px (`Vector2(0, +2)`).
- **Pressed State**: Button face moves downward by the exact shadow offset (e.g., 8px for Primary, 6px for Secondary, 5px for IconButton), and the drop shadow is completely hidden to simulate physical depressing.
- **Disabled State**: Face filled with 10% Ink, text filled with 55% Ink, drop shadow hidden.

---

## 4. Reusable UI Components

### Buttons
- **PrimaryButton**:
  - Fill: Purple (`#8B4DFF`)
  - Text: White bold Fredoka, 30–32px
  - Dimensions: 96px tall, 420px wide (or stacked shared width)
  - Radius: 30px
  - Shadow: 8px Ink hard shadow
- **SecondaryButton**:
  - Fill: White (`#FFFFFF`)
  - Text: Ink (`#171717`) bold Fredoka, 24px
  - Dimensions: 72px tall, 420px wide
  - Radius: 24px
  - Shadow: 6px Ink hard shadow
  - Icon: 40px Lilac (`#A96CFF`) circular badge on left with Ink symbol
- **IconButton** (Pause, Sound):
  - Fill: White circle (56px × 56px)
  - Border: 4px solid Ink
  - Shadow: 5px Ink hard shadow
  - Symbol: Ink (`#171717`) centered
- **BackButton**:
  - Fill: White pill (140px × 56px)
  - Border: 4px solid Ink
  - Shadow: 5px Ink hard shadow
  - Label: `← Menu` in Ink bold Fredoka

### Pills & Tags
- **Level / Mission Pill**: Purple fill (`#8B4DFF`), White text, fully rounded capsule, 4px Ink border.
- **Category Tag**: Lilac fill (`#A96CFF`), Ink text, 3px Ink border.

### Meters & Progress Bars
- **Track**: White (`#FFFFFF`) fill, 3px solid Ink border, fully rounded capsule, 16–22px tall.
- **Fill**: Green (`#22C55E`) for Safety/Progress, Amber (`#FFB020`) for Visibility, Purple (`#8B4DFF`) for Traffic Flow.

### KeyCap Hints
- **Dimensions**: 40px × 40px white rounded square
- **Border**: 3px solid Ink
- **Shadow**: 3px Ink hard shadow
- **Font**: Fredoka 600 Ink, paired with Nunito uppercase label beside it.

### Speed Limit Sign
- **Dimensions**: 64px–90px circular badge
- **Border**: 3px solid Ink
- **Outer Ring**: 6px Stop Red (`#DC2626`)
- **Center**: Pure White fill with bold Fredoka Ink speed number.

---

## 5. Typography Scale

- **Headings, Numbers, and Button Labels**: Fredoka (Bold 700 for titles, SemiBold 600 for labels)
- **Body & Explanations**: Nunito (ExtraBold 800 for emphasis, 700 for descriptions)
- **Scale**:
  - Game Title: 108px
  - Screen Titles: 64px
  - Modal Headers: 32–36px
  - Card Titles: 24–28px
  - Primary Buttons: 30–32px
  - Secondary Buttons: 22–24px
  - Body Text: 16–20px
  - Small Labels: 13–15px (UPPERCASE with +1.5 character spacing)
- **Color Rules**:
  - Ink text on Sun Yellow, White, or Lilac.
  - White text strictly on Purple, Go Green, or Stop Red.
  - White text is **never** placed on Sun Yellow or Lilac.

---

## 6. Screen Specifications

### 1. Main Menu
- **Background**: Solid Sun Yellow (`#FFF01F`).
- **Logo & Controls**: Top-left traffic light sticker logo; top-right 56px white sound button.
- **Title Block**: Centered "Traffic Town" with 5px Lilac shadow, subtitle "Learn traffic rules. Stay safe.", and rotated `-4°` Ink "2D" badge with yellow text.
- **Button Stack**: Three 420px wide buttons:
  1. `PLAY` (PrimaryButton, 96px, Purple)
  2. `LEARN` (SecondaryButton, 72px, White with Lilac book icon)
  3. `ROAD SAFETY QUIZ` (SecondaryButton, 72px, White with Lilac `?` icon)
- **Environment**: Dipping black city skyline (never overlaps buttons) and bottom black road strip with yellow dashed centerline and cute sticker cars.

### 2. Level Select
- **Background**: Solid Sun Yellow (`#FFF01F`).
- **Header**: Top-left White pill Back button (`← Menu`), center title "Level select" (64px Fredoka Ink with 5px Lilac shadow), top-right White pill Star Counter (`⭐ 10 / 18` or `$"{totalStars} / 30"`).
- **Road Map**: 88px wide Ink curved road with dashed yellow centerline.
- **Level Nodes**: 86px circular buttons:
  - *Completed / Unlocked*: Purple circle, 4px Ink border, 5px shadow, White number.
  - *Current Level*: Purple circle with yellow+ink double ring and Lilac "NEXT" tag badge.
  - *Locked*: Locked Tan (`#CFC9A0`) with Ink lock icon.
  - *Info Chip*: White chip under each node containing the level name and 3 stars (Amber filled, Star Tan empty, 1px Ink outline).

### 3. In-Level HUD (Day: Levels 1 & 2)
- **Top-Left**: Sun Yellow Card with Purple "LEVEL n" pill, 24–28px Fredoka title, and checklist items with 3px Ink border checkmark boxes.
- **Top-Right**: 56px circular Pause IconButton (`||`), and to its left a Sun Yellow Card with SCORE (38–40px number) and green SAFETY bar.
- **Bottom-Center**: Sun Yellow Card with KeyCap hints (`[←] [→] Move | [SPACE] Cross`).
- **Toast**: Purple pill with White text.

### 4. In-Level HUD (Night: Levels 3 & 4)
- **Palette**: Dark purple-black Night Base (`#0E0A1F`), Night Road (`#0A0716`), Night Sidewalk (`#17112E`).
- **Top-Left**: Sun Yellow Card with Purple "MISSION n / m" pill and objective checklist.
- **Top-Right**: Pause IconButton, Score & Visibility/Safety Card.
- **Bottom-Right**: Sun Yellow Card with Speedometer (speed number, "km/h", round red speed limit sign).
- **Bottom-Left**: Sun Yellow Card with Night Status:
  - Lights toggle badge: `[LIGHTS OFF]` in Stop Red or `[LIGHTS ON]` in Go Green with `[H]` KeyCap.
  - VISIBILITY meter in Amber fill.
- **Bottom-Center**: KeyCap hints (`[Q] Left [H] Lights [E] Right`).

### 5. In-Level HUD (Levels 5 & 6)
- **Level 5 (Traffic Controller)**:
  - Top-Left Mission Card with Purple pill and mission timer.
  - Top-Right Score & dual Safety / Traffic Flow meters + Pause button.
  - Bottom-Right Traffic Control Panel: Sun Yellow card with Purple PrimaryButton "CHANGE VEHICLE PHASE [Space]", White SecondaryButton "PEDESTRIAN CROSSING [P]", and status indicators.
  - Bottom-Center KeyCap hints (`[SPACE] Phase | [P] Pedestrians | [C] Tow Truck`).
- **Level 6 (Extreme Roads)**:
  - Top-Left Mission Card with GPS guidance.
  - Top-Center Telemetry Card: White card with Lilac weather pill, Grip bar (Go Green to Amber), and wind readout.
  - Top-Right Score & Safety / Route Rating Card + Pause button.
  - Bottom-Right Speedometer Card with speed limit badge.
  - Bottom-Left MiniMap in White card.
  - Bottom-Center KeyCap hints (`[A] [D] Steer | [W] Accelerate | [S] Brake`).

### 6. In-Level HUD (Levels 7, 8 & 9)
- **Level 7 (Distracted Driving Challenge)**:
  - Top-Left Mission Card: Sun Yellow card with Purple `MISSION 1 / 5` pill, bold Ink title, and objective lines.
  - Top-Right Score & Focus Card: Sun Yellow card with 32px Score in Ink, Safety bar (Go Green), Focus bar (Go Green to Amber), and Ignored/Unsafe alert counters.
  - Top-Right Pause Button: 56px circular white button with 4px solid Ink border and 5px shadow.
  - Top-Center Safe Stop Banner: Go Green pill with white text `[SAFE BAY] VEHICLE IN BAY`.
  - Right Distraction Card (`Level7DistractionUI`): Sun Yellow card with 4px Ink border and 6px shadow, Lilac `[MESSAGE] NEW TEXT` pill, Amber countdown bar, Stop Red `OPEN` button, and Go Green `IGNORE` button.
  - Bottom-Left Controls Card: Sun Yellow card with KeyCaps (`[W] [A] [S] [D]` Drive | `[SPACE]` Brake).
  - Bottom-Right MiniMap: White card with 4px Ink border and 5px shadow.
  - Completion Modal: 60% Ink backdrop, Sun Yellow sticker card (620w x 560h), 3 Amber stars, stats grid, and stacked action buttons.

- **Level 8 (The Overtake Challenge)**:
  - Top-Left Mission Card: Sun Yellow card with Purple `MISSION 1 / 5` pill, bold Ink title, and checklist.
  - Top-Right Score Card: Sun Yellow card with 32px Score, Go Green Safety meter, and safe wait counters.
  - Top-Center Overtake Status Pill: Dynamic capsule pill with 4px Ink border (Go Green `[SAFE TO OVERTAKE]`, Amber `[WAIT FOR SAFE GAP]`, Stop Red `[NO OVERTAKING]`).
  - Bottom-Left Controls Card: Sun Yellow card with KeyCaps (`[W] [S] [A] [D]` Drive | `[Q] [E]` Turn Indicators).
  - Completion Modal: Sun Yellow sticker card, 3 Amber stars in white inner card, Purple PrimaryButton `NEXT LEVEL`, and White SecondaryButtons.

- **Level 9 (Roundabout Rules)**:
  - Top-Left Mission Card: Sun Yellow card with Purple `MISSION 1 / 5` pill, bold Ink title, and checklist.
  - Top-Right Score Card: Sun Yellow card with 32px Score, Go Green Safety meter, and roundabout stats.
  - Top-Center Roundabout Status Pill: Dynamic capsule pill with 4px Ink border (Go Green `[ROAD CLEAR]`, Amber `[GIVE WAY TO RIGHT]`, Stop Red `[WRONG WAY]`, Lilac `[INDICATE BEFORE EXIT]` - no navy/blue!).
  - Bottom-Left Controls Card: Sun Yellow card with KeyCaps (`[W] [S] [A] [D]` Drive | `[SPACE]` Brake).
  - Completion Modal: Sun Yellow sticker card, 3 Amber stars in white inner card, Purple PrimaryButton `NEXT LEVEL`, and White SecondaryButtons.

### 7. Road Safety Quiz
- **Background**: Solid Sun Yellow (`#FFF01F`) with bottom road strip.
- **Top-Left**: White pill Back button (`← Menu`, 56px).
- **Top Header Card**: White card with "ROAD SAFETY QUIZ", Purple "QUESTION n / 10" pill, Score, and green progress bar.
- **Question Card**: White card with Lilac category pill, 24–28px Fredoka Ink question, and traffic sign illustration.
- **4 Answer Buttons**: White cards with Purple circular letter badges (A, B, C, D) and Ink text.
  - *Correct Answer*: Tint `#BBF7D0` + Go Green badge with white checkmark `✓`.
  - *Wrong Answer*: Tint `#FECACA` + Stop Red badge with white cross `✗`.
  - *Unselected*: Dimmed to 10% fill and 40% text.
- **Next Question**: 96px Purple PrimaryButton (420px wide, 8px shadow).

### 8. Universal Modals (Pause, Win, Fail, Completion)
- **Backdrop**: Full-screen 60% Ink dim (`rgba(23, 23, 23, 0.60)`).
- **Card**: Centered Sun Yellow Card (500px wide, 4px Ink border, 8px hard shadow).
- **Header**: 32–36px bold Fredoka Ink (or Stop Red for Fail) with 5px offset shadow.
- **Buttons**: Uniform 420px width stacked vertically:
  - Primary button (96px, Purple) for the default action (`RESUME`, `NEXT LEVEL`, `RETRY`).
  - Secondary buttons (72px, White with Lilac icon) for secondary options (`RESTART`, `MAIN MENU`).

---

## 7. Modified Codebase Files Summary

| File Path | Description of Changes |
| :--- | :--- |
| [`Assets/Scripts/UI/ThemeColors.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/ThemeColors.cs) | Defines exact hex codes for all tokens (Sun Yellow, Ink, Purple, Lilac, Go Green, Stop Red, Amber, Locked Tan, Night Base, etc.). |
| [`Assets/Scripts/UI/UIStyle.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/UIStyle.cs) | ScriptableObject defining shared design system tokens, typography scales, radii, and shadows. |
| [`Assets/Scripts/UI/TrafficTownTheme.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/TrafficTownTheme.cs) | Updated all legacy property accessors and inspector defaults to map directly to `ThemeColors`. |
| [`Assets/Scripts/UI/StickerButton.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/StickerButton.cs) | Button component implementing sticker physics (hover lift, pressed depression, disabled state). |
| [`Assets/Scripts/UI/StickerAssetFactory.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/StickerAssetFactory.cs) | Procedural sprite generator for sticker cards, shadows, buttons, pills, chips, keycaps, progress bars, logos, and road strips. |
| [`Assets/Scripts/UI/StickerHUDHelper.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/StickerHUDHelper.cs) | Reusable factory for in-level HUD cards, meters, keycaps, speedometer, night status, and universal modals (Win, Fail, Pause). |
| [`Assets/Scripts/UI/MainMenuBootstrap.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/MainMenuBootstrap.cs) | Restyled Main Menu: Sun Yellow bg, 3 stacked buttons (PLAY, LEARN, QUIZ), dipping skyline, bottom road strip, traffic light logo. |
| [`Assets/Scripts/UI/LevelMapController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/LevelMapController.cs) | Restyled Level Select: Back button pill, star counter pill, 56px circular nav buttons, and sticker card layout. |
| [`Assets/Scripts/UI/LevelNode.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/LevelNode.cs) | Restyled level map nodes: 86px Purple circles, yellow+ink double ring with "NEXT" tag, Locked Tan nodes, and white name/star chips. |
| [`Assets/Scripts/UI/LevelUIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/LevelUIController.cs) | Added `EnsureStickerHUD()` for Levels 1 & 2 Day HUDs and standardized Win/Fail/Pause modals. |
| [`Assets/Scripts/UI/LevelIntroController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/LevelIntroController.cs) | Restyled intro dialogs with 60% Ink backdrop, Sun Yellow card, and 96px Purple PrimaryButton. |
| [`Assets/Scripts/UI/FeedbackController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/UI/FeedbackController.cs) | Restyled in-game banners into Purple pills with white bold text and amber/green icons. |
| [`Assets/Scripts/Level3/Level3UIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level3/Level3UIController.cs) | Applied sticker HUD, Speedometer Card, pause button, and standardized modals for Level 3. |
| [`Assets/Scripts/Level4/Level4UIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level4/Level4UIController.cs) | Applied sticker HUD, Speedometer Card, Night Status Card, and standardized modals for Level 4. |
| [`Assets/Scripts/Editor/Level4Setup.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Editor/Level4Setup.cs) | Updated Night palette constants to exact Night Base, Night Road, and Night Sidewalk tokens. |
| [`Assets/Scripts/Level5/Level5Bootstrap.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level5/Level5Bootstrap.cs) | Restyled procedural Level 5 HUD: Sun Yellow cards, Purple pills, Traffic Control Panel, and Grand Finale Certificate modal. |
| [`Assets/Scripts/Level5/Level5UIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level5/Level5UIController.cs) | Bound status indicators, meters, and completion screens to `ThemeColors`. |
| [`Assets/Scripts/Level6/Level6Bootstrap.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level6/Level6Bootstrap.cs) | Restyled Level 6 HUD: Mission Card, Telemetry Status, Score/Safety Card, Speedometer, MiniMap, and Completion Modal. |
| [`Assets/Scripts/Level6/Level6UIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level6/Level6UIController.cs) | Bound weather, grip, safety, route rating meters, and pause functionality to sticker tokens. |
| [`Assets/Scripts/Quiz/QuizAnswerButton.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Quiz/QuizAnswerButton.cs) | Restyled quiz answer buttons with 4px Ink border, 5px shadow, Purple letter badges, and sticker feedback colors. |
| [`Assets/Scripts/Quiz/QuizUIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Quiz/QuizUIController.cs) | Added `EnsureStickerHUD()`: Sun Yellow bg, road strip, Back button pill, White header/question cards, 96px Next button, and modals. |
| [`Assets/Scripts/Editor/QuizSetup.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Editor/QuizSetup.cs) | Updated Quiz scene builder to generate sticker cards, buttons, badges, and modals. |
- [`Assets/Scripts/Level7/Level7Bootstrap.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level7/Level7Bootstrap.cs)
- [`Assets/Scripts/Level7/Level7UIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level7/Level7UIController.cs)
- [`Assets/Scripts/Level8/Level8Bootstrap.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level8/Level8Bootstrap.cs)
- [`Assets/Scripts/Level8/Level8UIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level8/Level8UIController.cs)
- [`Assets/Scripts/Level9/Level9Bootstrap.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level9/Level9Bootstrap.cs)
- [`Assets/Scripts/Level9/Level9UIController.cs`](file:///c:/College/T.Y/TrafficTown2D/Assets/Scripts/Level9/Level9UIController.cs)
- [`ProjectSettings/ProjectSettings.asset`](file:///c:/College/T.Y/TrafficTown2D/ProjectSettings/ProjectSettings.asset)
