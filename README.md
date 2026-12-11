# TrafficTown 2D

**TrafficTown 2D** is an interactive 2D traffic simulation and road-safety educational game built with **Unity 6 (`6000.5.8f1`)**. Across **14 progressive levels** and an interactive **Road Safety Quiz**, players practice pedestrian awareness, urban and night driving, traffic signal management, extreme-weather hazard handling, overtaking, roundabouts, railway crossings, and two-wheeler riding discipline.

---

## Features

- **14 Progressive Gameplay Levels**: Covers pedestrian crossings, car driving (left-hand traffic), traffic-controller operations, and two-wheeler safety (`Level 1`–`Level 14`).
- **Interactive Road Safety Quiz**: Dedicated `Quiz` scene drawing 10 randomized questions per run from a **48-question** database (`Assets/Resources/QuizQuestions.json`), complete with road-sign visuals and answer explanations.
- **Cross-Platform Controls (Desktop, WebGL & Android)**:
  - Keyboard controls (`WASD` / Arrow keys, turn signals, headlights, horn, hazard lights, handbrake).
  - Adaptive on-screen touch controls (`MobileTouchControlsManager`) automatically activated on Android, touch-enabled WebGL browsers, and narrow viewports, with an in-level `TOUCH: ON/OFF` toggle.
- **Unified High-Contrast UI**: Deep Slate Navy & Warm Gold visual system documented in [`UI_STYLE_GUIDE.md`](UI_STYLE_GUIDE.md).
- **Automated CI/CD**: GitHub Actions workflow builds and deploys **WebGL (PWA)** to GitHub Pages and publishes **Android APK** builds to GitHub Releases.

---

## Levels Overview

| Level | Title | Focus & Mechanics |
| :---: | :--- | :--- |
| **1** | **Safe Crossing** | Pedestrian zebra crossing basics — locate the crosswalk and wait for the `WALK` signal. |
| **2** | **Smart Crossing** | Uncontrolled crossings — look both ways (`Q` / `E`) and wait for a safe gap in traffic. |
| **3** | **Safe City Driver** | School zones (`20 km/h` limit), pedestrian yielding, and signalized intersections. |
| **4** | **Night Driving** | Low-visibility & rain driving — toggle headlights (`H`) and high beams (`F`), and spot pedestrians in dark clothing. |
| **5** | **Traffic Controller** | Operate 4-way intersection signal phases (`Space` / `P`), manage clearance intervals, emergency vehicles, and tow-truck dispatch (`C`). |
| **6** | **Extreme Roads** | Multi-mission weather driving across heavy rain, flooded detours, fog/wind roundabouts, and storm blockages with hazard lights (`H`). |
| **7** | **School Zone** | Distracted-driving awareness — ignore phone alerts, follow construction detours, yield to ambulances, and use safe stop zones. |
| **8** | **The Overtake** | Safe overtaking decisions, turn-signal discipline (`Q` / `E`), and patient waiting. |
| **9** | **Roundabout Rules** | Navigate three interconnected roundabouts — slow down, give way to circulating traffic, and take the right exit. |
| **10** | **Final Commute** | Long city-to-rural commute across 6 sequential railway crossings with stop lines, no-overtaking zones, warning lights, and gates. |
| **11** | **Helmet & Speed** | Two-wheeler fundamentals — secure helmet (`H`), pillion pickup, speed checkpoints, destination parking, and end-of-level quiz. |
| **12** | **Lane Discipline** | Two-wheeler merging, dashed lane keeping, 2-second safe following gap, hazard van overtake, and solid-line junction stops. |
| **13** | **Stop-Box & Slip** | Two-wheeler Advance Stop Box (ASL), zebra crosswalk protection, free-left slip lane yielding, and give-way merges. |
| **14** | **Blind-Spot Pass** | Heavy-vehicle blind-spot ("No-Zone") avoidance, no left-side undertaking, blind-curve horn check (`G` / `B`), and legal right-side overtaking. |

---

## Controls

### Keyboard (Desktop / WebGL)

| Key(s) | Action |
| :--- | :--- |
| `W` / `A` / `S` / `D` or `Arrow Keys` | Move / Steer, Accelerate & Reverse |
| `Space` | Brake / Handbrake (or Switch Signal Phase in Level 5) |
| `Q` / `Z` | Left Turn Signal (or Look Left in Level 2) |
| `E` / `X` | Right Turn Signal (or Look Right in Level 2) |
| `H` | Hazard Lights (Cars) · Headlights (Level 4) · Helmet Toggle (Levels 11–14) |
| `F` | High Beam Toggle (Level 4) · Exit / Action |
| `G` / `B` | Horn (Level 14) |
| `P` / `C` | Pedestrian Crossing Phase / Tow Truck Dispatch (Level 5) |
| `R` | Restart / Reset Vehicle (supported levels such as Level 10) |

### Touch (Android / Mobile WebGL)

- On-screen D-pad, gas/brake pedals, and context-sensitive action buttons (`Q`, `E`, `H`, `F`, `G`, `R`, `C`) adapt automatically to screen size and safe areas.

---

## Requirements

### Software

- **Unity Hub** with **Unity `6000.5.8f1`** (see [`ProjectSettings/ProjectVersion.txt`](ProjectSettings/ProjectVersion.txt))
- **Git** (with Git LFS enabled if pulling large binary assets)
- **Visual Studio Code** or **Visual Studio** (optional, for editing C# scripts)
- **Android Build Support** module (IL2CPP & Android SDK/NDK, if building APKs locally)
- **WebGL Build Support** module (if building WebGL locally)

### Hardware

- **Processor**: Intel Core i3 or equivalent
- **RAM**: Minimum 4 GB (8 GB+ recommended for Unity Editor)
- **Storage**: Minimum 2 GB free space
- **Display**: 1280 × 720 or higher

### Unity Packages

Configured in [`Packages/manifest.json`](Packages/manifest.json):

- Universal Render Pipeline (`com.unity.render-pipelines.universal` `17.0.3`) & 2D Renderer
- Input System (`com.unity.inputsystem` `1.11.2`)
- Unity UI (`com.unity.ugui` `2.0.0`) & TextMeshPro
- Unity 2D Suite (`2d.sprite`, `2d.tilemap`, `2d.tilemap.extras`, `2d.animation`, `2d.spriteshape`, `2d.aseprite`, `2d.psdimporter`)

---

## How to Run the Project

1. **Clone the repository**:

   ```bash
   git clone https://github.com/shreerangrmulay/TrafficTown2D.git
   cd TrafficTown2D
   ```

2. **Open in Unity**:
   - Launch **Unity Hub** and click **Add > Add project from disk**.
   - Select the cloned `TrafficTown2D` folder and open it with **Unity `6000.5.8f1`**.

3. **Play in the Editor**:
   - Open `Assets/Scenes/SplashScreen.unity` (or `Assets/Scenes/MainMenu.unity`) from the Project window.
   - Press **Play** (`Ctrl + P` / `Cmd + P`) to start from the menu and select any level or the Road Safety Quiz.

4. **Configure Platform Settings (Optional)**:
   - In the Unity top menu, run **`TrafficTown > Configure WebGL & Android Settings`** (`PlatformBuildConfigurator`) to sync all scenes in Build Settings and apply WebGL (`TrafficTownPWA` template, Gzip) and Android (`com.vitpune.traffictown2d`, IL2CPP ARM64, API 26+) settings.

---

## Project Structure

```text
TrafficTown2D/
├── .github/workflows/deploy.yml   # CI/CD: WebGL (GitHub Pages) & Android APK (Releases)
├── Assets/
│   ├── JSON/                      # Level configs, mission definitions & QuizQuestions.json
│   ├── Resources/                 # Runtime-loaded QuizQuestions.json
│   ├── Scenes/                    # SplashScreen, MainMenu, Quiz, and Level1–Level14
│   ├── Scripts/
│   │   ├── Audio/                 # Background music manager & synth
│   │   ├── Core/                  # GameManager, SceneLoader, GameInputHelper, MobileTouchControlsManager
│   │   ├── Data/                  # Shared traffic data models
│   │   ├── Editor/                # Scene setup utilities, build settings & CI configurator
│   │   ├── Gameplay/              # Shared crossing, stop sign, speed zone & scoring logic
│   │   ├── Level3/ – Level14/     # Level-specific managers, AI, hazards & HUD controllers
│   │   ├── Player/                # Player movement, indicators & road boundary keeping
│   │   ├── Quiz/                  # QuizManager, database loader & QuizUIController
│   │   ├── Traffic/               # Vehicle, pedestrian, cyclist, emergency & signal AI
│   │   ├── UI/                    # MainMenu, LevelMapController, ThemeColors & StickerButton
│   │   └── Visuals/               # Vehicle wheels, signal visuals & animators
│   └── WebGLTemplates/
│       └── TrafficTownPWA/        # Custom Progressive Web App template & manifest
├── Packages/manifest.json         # Unity package dependencies
├── ProjectSettings/               # Unity 6000.5.8f1 project & build settings
└── UI_STYLE_GUIDE.md              # Unified color palette, typography & component spec
```

---

## CI/CD & Builds

The workflow in [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml) runs automatically on pushes to `main` (and via `workflow_dispatch`):

- **WebGL (`build-and-deploy-webgl`)**: Uses `game-ci/unity-builder@v4` with Unity `6000.5.8f1` and deploys `./build/WebGL` to GitHub Pages via `peaceiris/actions-gh-pages@v4`.
- **Android (`build-and-release-android`)**: Builds `build/Android/*.apk` (`com.vitpune.traffictown2d`, IL2CPP ARM64) and attaches it to the `latest-build` GitHub Release.
