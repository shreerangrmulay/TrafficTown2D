#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using TrafficTown2D.Core;
using TrafficTown2D.UI;

namespace TrafficTown2D.Editor
{
    /// <summary>
    /// Editor baker for the TrafficTown 2D Main Menu and Winding Road Level Select scene.
    /// Strictly complies with the children's road safety theme (ages 5-10):
    /// - Flat, bright colors reading exclusively from ThemeColors (Primary Yellow, Ink Black, Accent Purple).
    /// - 1920x1080 responsive Canvas Scaler (match 0.5).
    /// - 4 vertically stacked buttons (min height 120px) with scale bounce.
    /// - Winding road map inside horizontal ScrollRect with S-curve road and 10 draggable level anchors.
    /// - Player car navigation, star ratings, barrier lock states, checkered flag, and back button.
    /// </summary>
    public static class MainMenuSetup
    {
        private const string CanvasName = "Canvas";
        private const string EventSystemName = "EventSystem";
        private const string ServicesName = "MainMenu Services";

        private const string AutoRunPrefKey = "TrafficTown_MainMenu_Redesign_v3";

        [InitializeOnLoadMethod]
        private static void RegisterEditorExitHandler()
        {
            MainMenuController.ExitRequested -= StopPlayMode;
            MainMenuController.ExitRequested += StopPlayMode;
        }

        private static void StopPlayMode()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }
        }

        [MenuItem("TrafficTown/Setup Main Menu")]
        [MenuItem("TrafficTown/Setup Main Menu (Redesign)")]
        public static void SetupMainMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[MainMenuSetup] Cannot run SetupMainMenu while in Play Mode. Stop Play Mode first.");
                return;
            }

            const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) == null)
            {
                Debug.LogError("Main Menu scene was not found at " + MainMenuScenePath);
                return;
            }

            Scene mainMenuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            if (!mainMenuScene.IsValid())
            {
                Debug.LogError("Could not open Main Menu scene at " + MainMenuScenePath);
                return;
            }

            // 1. Ensure all procedural / art assets are generated & imported
            MainMenuAssetGenerator.GenerateAllSprites();

            // 2. Ensure camera, services & EventSystem
            EnsureCamera();
            EnsureEventSystem();
            SceneLoader sceneLoader = FindOrCreateSceneLoader();
            FindOrCreateGameManager();

            // Clean any stray gameplay objects
            string[] strayObjects = { "Environment", "Traffic", "Gameplay", "Player", "Pedestrians", "PlayerCar" };
            foreach (GameObject rootObj in mainMenuScene.GetRootGameObjects())
            {
                for (int i = 0; i < strayObjects.Length; i++)
                {
                    if (rootObj.name == strayObjects[i])
                    {
                        Object.DestroyImmediate(rootObj);
                        break;
                    }
                }
            }

            // 3. Canvas Setup (1920x1080, match 0.5)
            Canvas canvas = FindOrCreateCanvas();
            ClearChildren(canvas.transform);

            // 4. Main Menu Background (Assets/Art/title_scene.png or flat #FFF21A)
            CreateMainMenuBackground(canvas.transform);

            // 5. Main Menu Content (Title, Subtitle, Traffic Light, 4 Stacked Buttons)
            GameObject mainMenuContent = CreateMainMenuContent(canvas.transform);

            // 6. Level Select Modal (Winding Road Map with horizontal ScrollRect)
            MainMenuController controller = FindOrCreateController(canvas.gameObject);
            GameObject levelSelectPanel = CreateLevelSelectMap(canvas.transform, controller);
            LevelMapController mapController = levelSelectPanel.GetComponent<LevelMapController>();

            // 7. Wire Buttons in MainMenuContent
            WireMainMenuButtons(mainMenuContent.transform, controller);

            // 8. Splash screen preservation
            GameObject splash = CreateMadeWithUnitySplashScreen(canvas.transform);
            splash.transform.SetAsLastSibling();

            // 9. Assign Controller references
            AssignControllerReferences(controller, sceneLoader, levelSelectPanel, mainMenuContent, mapController);
            EnsureBuildSettingsScenes();

            EditorSceneManager.MarkSceneDirty(mainMenuScene);
            EditorSceneManager.SaveScene(mainMenuScene);
            Selection.activeGameObject = canvas.gameObject;
            Debug.Log("[MainMenuSetup] TrafficTown 2D Menu & Level Select redesign successfully baked into MainMenu.unity!");
        }

        private static Canvas FindOrCreateCanvas()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasObject = new GameObject(CanvasName);
                canvas = canvasObject.AddComponent<Canvas>();
                canvasObject.AddComponent<CanvasScaler>();
                canvasObject.AddComponent<GraphicRaycaster>();
            }

            canvas.name = CanvasName;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GraphicRaycaster gr = canvas.GetComponent<GraphicRaycaster>();
            if (gr == null) gr = canvas.gameObject.AddComponent<GraphicRaycaster>();
            gr.enabled = true;

            return canvas;
        }

        private static void CreateMainMenuBackground(Transform canvasTransform)
        {
            GameObject background = FindOrCreateChild(canvasTransform, "Background");
            Image image = GetOrAdd<Image>(background);

            image.sprite = null;
            image.color = ThemeColors.DeepSlateNavy;

            SetFullScreen(background.GetComponent<RectTransform>());
            background.transform.SetAsFirstSibling();
        }

        private static GameObject CreateMainMenuContent(Transform canvasTransform)
        {
            GameObject content = FindOrCreateChild(canvasTransform, "MainMenuContent");
            SetFullScreen(content.GetComponent<RectTransform>());

            // 1. City Skyline (dipping in the center so it never touches buttons)
            GameObject skylineObj = FindOrCreateChild(content.transform, "CitySkyline");
            RectTransform skylineRt = GetOrAdd<RectTransform>(skylineObj);
            SetRect(skylineRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 90f), new Vector2(0f, 300f));
            skylineRt.pivot = new Vector2(0.5f, 0f);
            Image skylineImg = GetOrAdd<Image>(skylineObj);
            skylineImg.sprite = StickerAssetFactory.GetCitySkyline();
            skylineImg.color = Color.white;
            skylineImg.raycastTarget = false;
            skylineObj.transform.SetSiblingIndex(0);

            // 2. Black Road Strip at the bottom with yellow dashed centerline
            GameObject roadObj = FindOrCreateChild(content.transform, "BottomRoadStrip");
            RectTransform roadRt = GetOrAdd<RectTransform>(roadObj);
            SetRect(roadRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 90f));
            roadRt.pivot = new Vector2(0.5f, 0f);
            Image roadImg = GetOrAdd<Image>(roadObj);
            roadImg.sprite = StickerAssetFactory.GetRoadStrip();
            roadImg.color = Color.white;
            roadImg.raycastTarget = false;
            roadObj.transform.SetSiblingIndex(1);

            // 3. Two cute side-view cars on the road strip (purple on left, white on right)
            GameObject carPurpleObj = FindOrCreateChild(content.transform, "CuteCar_Purple");
            RectTransform carPurpleRt = GetOrAdd<RectTransform>(carPurpleObj);
            SetRect(carPurpleRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(230f, 38f), new Vector2(100f, 50f));
            carPurpleRt.pivot = new Vector2(0.5f, 0.5f);
            Image carPurpleImg = GetOrAdd<Image>(carPurpleObj);
            carPurpleImg.sprite = StickerAssetFactory.GetCuteCarPurple();
            carPurpleImg.color = Color.white;
            carPurpleImg.raycastTarget = false;
            carPurpleObj.transform.SetSiblingIndex(2);

            GameObject carWhiteObj = FindOrCreateChild(content.transform, "CuteCar_White");
            RectTransform carWhiteRt = GetOrAdd<RectTransform>(carWhiteObj);
            SetRect(carWhiteRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-280f, 38f), new Vector2(100f, 50f));
            carWhiteRt.pivot = new Vector2(0.5f, 0.5f);
            Image carWhiteImg = GetOrAdd<Image>(carWhiteObj);
            carWhiteImg.sprite = StickerAssetFactory.GetCuteCarWhite();
            carWhiteImg.color = Color.white;
            carWhiteImg.raycastTarget = false;
            carWhiteObj.transform.SetSiblingIndex(3);

            // 4. Traffic Light Decoration (Top-Left corner)
            CreateTrafficLightDecoration(content.transform);

            // 5. Sound Button (Top-Right corner: 56px white circle, 4px border, 5px shadow)
            CreateSoundButton(content.transform);

            // 6. Title & Subtitle (Large centered with lilac offset shadow, rotated -4° 2D tag)
            CreateTitleAndSubtitle(content.transform);

            // 7. Three Vertically Stacked Centered Buttons (Play, Learn, Quiz)
            CreateThreeMenuButtons(content.transform);

            return content;
        }

        private static void CreateTrafficLightDecoration(Transform parent)
        {
            GameObject tlObj = FindOrCreateChild(parent, "TrafficLightLogo");
            RectTransform r = GetOrAdd<RectTransform>(tlObj);
            SetRect(r, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(65f, -80f), new Vector2(50f, 125f));
            r.pivot = new Vector2(0.5f, 0.5f);

            Image img = GetOrAdd<Image>(tlObj);
            img.sprite = StickerAssetFactory.GetTrafficLightLogo();
            img.color = Color.white;
            img.raycastTarget = false;
        }

        private static void CreateSoundButton(Transform parent)
        {
            GameObject sndObj = FindOrCreateChild(parent, "SoundButton");
            RectTransform sndRt = GetOrAdd<RectTransform>(sndObj);
            SetRect(sndRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-65f, -65f), new Vector2(56f, 56f));
            sndRt.pivot = new Vector2(0.5f, 0.5f);

            GameObject shadowObj = FindOrCreateChild(sndObj.transform, "Shadow");
            RectTransform shadowRt = GetOrAdd<RectTransform>(shadowObj);
            SetRect(shadowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(56f, 56f));
            Image shadowImg = GetOrAdd<Image>(shadowObj);
            shadowImg.sprite = StickerAssetFactory.GetCircleShadow();
            shadowImg.color = ThemeColors.DarkSlate;
            shadowImg.raycastTarget = false;

            GameObject faceObj = FindOrCreateChild(sndObj.transform, "Face");
            RectTransform faceRt = GetOrAdd<RectTransform>(faceObj);
            SetRect(faceRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            Image faceImg = GetOrAdd<Image>(faceObj);
            faceImg.sprite = StickerAssetFactory.GetCircle();
            faceImg.color = ThemeColors.CardSlate;
            faceImg.raycastTarget = true;
            StickerAssetFactory.ApplyCircleOutline(faceObj, ThemeColors.WarmGold);

            GameObject iconObj = FindOrCreateChild(faceObj.transform, "Icon");
            RectTransform iconRt = GetOrAdd<RectTransform>(iconObj);
            SetRect(iconRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            Image iconImg = GetOrAdd<Image>(iconObj);
            iconImg.sprite = StickerAssetFactory.GetSoundIcon();
            iconImg.color = ThemeColors.WarmGold;
            iconImg.raycastTarget = false;

            Button btn = GetOrAdd<Button>(sndObj);
            btn.targetGraphic = faceImg;

            StickerButton sticker = GetOrAdd<StickerButton>(sndObj);
            sticker.Configure(faceRt, shadowObj, faceImg, null, 5f, ThemeColors.CardSlate, ThemeColors.WarmGold);
        }

        private static void CreateTitleAndSubtitle(Transform parent)
        {
            GameObject titleContainer = FindOrCreateChild(parent, "TitleContainer");
            RectTransform tcRect = GetOrAdd<RectTransform>(titleContainer);
            SetRect(tcRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1100f, 160f));
            tcRect.pivot = new Vector2(0.5f, 1f);

            // Shadow label ("Traffic Town" with Dark Slate offset shadow)
            TMP_Text titleShadow = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(titleContainer.transform, "TitleShadow"));
            SetRect(titleShadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-65f, 15f), new Vector2(760f, 120f));
            titleShadow.text = "Traffic Town";
            titleShadow.alignment = TextAlignmentOptions.Right;
            titleShadow.font = GetTMPFont();
            titleShadow.fontSize = 96;
            titleShadow.fontStyle = FontStyles.Bold;
            titleShadow.color = ThemeColors.DarkSlate;
            titleShadow.raycastTarget = false;

            // Main Face Title: "Traffic Town" (Warm Gold)
            TMP_Text titleFace = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(titleContainer.transform, "TitleFace"));
            SetRect(titleFace.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-70f, 20f), new Vector2(760f, 120f));
            titleFace.text = "Traffic Town";
            titleFace.alignment = TextAlignmentOptions.Right;
            titleFace.font = GetTMPFont();
            titleFace.fontSize = 96;
            titleFace.fontStyle = FontStyles.Bold;
            titleFace.color = ThemeColors.WarmGold;
            titleFace.raycastTarget = false;

            // "2D" rotated tag (-4 degrees, Electric Indigo badge with Warm Gold outline)
            GameObject tag2D = FindOrCreateChild(titleContainer.transform, "Tag2D");
            RectTransform tagRt = GetOrAdd<RectTransform>(tag2D);
            SetRect(tagRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(365f, 20f), new Vector2(140f, 90f));
            tagRt.localRotation = Quaternion.Euler(0f, 0f, -4f);
            Image tagImg = GetOrAdd<Image>(tag2D);
            tagImg.sprite = StickerAssetFactory.GetButtonPrimary();
            tagImg.type = Image.Type.Sliced;
            tagImg.color = ThemeColors.ElectricIndigo;
            tagImg.raycastTarget = false;
            StickerAssetFactory.ApplyButtonOutline(tag2D, ThemeColors.WarmGold, isPrimary: true);

            TMP_Text tagText = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(tag2D.transform, "Text"));
            SetFullScreen(tagText.rectTransform);
            tagText.text = "2D";
            tagText.alignment = TextAlignmentOptions.Center;
            tagText.font = GetTMPFont();
            tagText.fontSize = 72;
            tagText.fontStyle = FontStyles.Bold;
            tagText.color = ThemeColors.WarmGold;
            tagText.raycastTarget = false;

            // Subtitle: "Learn traffic rules. Stay safe." (Soft Cool Grey)
            TMP_Text subtitle = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(titleContainer.transform, "Subtitle"));
            subtitle.text = "Learn traffic rules. Stay safe.";
            subtitle.alignment = TextAlignmentOptions.Center;
            subtitle.font = GetTMPFont();
            subtitle.fontSize = 24;
            subtitle.fontStyle = FontStyles.Bold;
            subtitle.color = ThemeColors.SoftCoolGrey;
            subtitle.raycastTarget = false;
            SetRect(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(800f, 36f));
        }

        private static void CreateThreeMenuButtons(Transform parent)
        {
            GameObject container = FindOrCreateChild(parent, "ButtonStack");
            RectTransform stackRect = GetOrAdd<RectTransform>(container);
            SetRect(stackRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(420f, 380f));

            // 1. Play (Electric Indigo primary button)
            BuildStickerButton(container.transform, "PlayButton", new Vector2(0f, 132f), new Vector2(420f, 96f), "PLAY", 36f, ThemeColors.ElectricIndigo, ThemeColors.PureWhite, 8f, isPrimary: true, iconChar: null);

            // 2. Learn (Elevated Slate secondary button with Sky Blue border)
            BuildStickerButton(container.transform, "LearnButton", new Vector2(0f, 32f), new Vector2(420f, 72f), "LEARN", 26f, ThemeColors.CardSlate, ThemeColors.PureWhite, 6f, isPrimary: false, iconChar: "i");

            // 3. Road Safety Quiz
            BuildStickerButton(container.transform, "QuizButton", new Vector2(0f, -56f), new Vector2(420f, 72f), "ROAD SAFETY QUIZ", 23f, ThemeColors.CardSlate, ThemeColors.PureWhite, 6f, isPrimary: false, iconChar: "?");

            // 4. Exit
            BuildStickerButton(container.transform, "ExitButton", new Vector2(0f, -144f), new Vector2(420f, 72f), "EXIT", 24f, ThemeColors.CardSlate, ThemeColors.PureWhite, 6f, isPrimary: false, iconChar: "X");
        }

        private static void BuildStickerButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, float fontSize, Color fillColor, Color textColor, float shadowOffset, bool isPrimary, string iconChar)
        {
            GameObject btnObj = FindOrCreateChild(parent, name);
            RectTransform br = GetOrAdd<RectTransform>(btnObj);
            SetRect(br, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            btnObj.SetActive(true);

            // Shadow
            GameObject shadowObj = FindOrCreateChild(btnObj.transform, "Shadow");
            RectTransform shadowRt = GetOrAdd<RectTransform>(shadowObj);
            SetRect(shadowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -shadowOffset), size);
            Image shadowImg = GetOrAdd<Image>(shadowObj);
            shadowImg.sprite = StickerAssetFactory.GetButtonShadow();
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = ThemeColors.DarkSlate;
            shadowImg.raycastTarget = false;

            // Face
            GameObject faceObj = FindOrCreateChild(btnObj.transform, "Face");
            RectTransform faceRt = GetOrAdd<RectTransform>(faceObj);
            SetRect(faceRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image faceImg = GetOrAdd<Image>(faceObj);
            faceImg.sprite = isPrimary ? StickerAssetFactory.GetButtonPrimary() : StickerAssetFactory.GetButtonSecondary();
            faceImg.type = Image.Type.Sliced;
            faceImg.color = fillColor;
            faceImg.raycastTarget = true;
            StickerAssetFactory.ApplyButtonOutline(faceObj, isPrimary ? ThemeColors.WarmGold : ThemeColors.SkyBlue, isPrimary);

            // Optional Icon for secondary buttons
            if (!string.IsNullOrEmpty(iconChar))
            {
                GameObject icoObj = FindOrCreateChild(faceObj.transform, "IconCircle");
                RectTransform icoRt = GetOrAdd<RectTransform>(icoObj);
                SetRect(icoRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(40f, 40f));
                Image icoImg = GetOrAdd<Image>(icoObj);
                icoImg.sprite = StickerAssetFactory.GetCircle();
                icoImg.color = ThemeColors.WarmGold;
                icoImg.raycastTarget = false;

                TMP_Text icoTxt = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(icoObj.transform, "Char"));
                SetFullScreen(icoTxt.rectTransform);
                icoTxt.text = iconChar;
                icoTxt.fontSize = 22;
                icoTxt.fontStyle = FontStyles.Bold;
                icoTxt.alignment = TextAlignmentOptions.Center;
                icoTxt.color = ThemeColors.DarkSlate;
                icoTxt.raycastTarget = false;
            }

            // Label
            TMP_Text labelTmp = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(faceObj.transform, "Label"));
            labelTmp.text = label;
            labelTmp.alignment = TextAlignmentOptions.Center;
            labelTmp.font = GetTMPFont();
            labelTmp.fontSize = fontSize;
            labelTmp.fontStyle = FontStyles.Bold;
            labelTmp.color = textColor;
            labelTmp.raycastTarget = false;

            if (string.IsNullOrEmpty(iconChar))
            {
                SetFullScreen(labelTmp.rectTransform);
            }
            else
            {
                SetRect(labelTmp.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(25f, 0f), Vector2.zero);
            }

            Button button = GetOrAdd<Button>(btnObj);
            button.targetGraphic = faceImg;

            StickerButton sticker = GetOrAdd<StickerButton>(btnObj);
            sticker.Configure(faceRt, shadowObj, faceImg, labelTmp, shadowOffset, fillColor, textColor);
        }

        private static void WireMainMenuButtons(Transform contentTransform, MainMenuController controller)
        {
            Transform stack = contentTransform.Find("ButtonStack");
            if (stack == null) return;

            Transform playBtn = stack.Find("PlayButton");
            if (playBtn != null)
            {
                Button btn = playBtn.GetComponent<Button>();
                btn.onClick.RemoveAllListeners();
                UnityEventTools.AddPersistentListener(btn.onClick, controller.Play);
            }

            Transform learnBtn = stack.Find("LearnButton");
            if (learnBtn != null)
            {
                Button btn = learnBtn.GetComponent<Button>();
                btn.onClick.RemoveAllListeners();
                UnityEventTools.AddPersistentListener(btn.onClick, controller.Learn);
            }

            Transform quizBtn = stack.Find("QuizButton");
            if (quizBtn != null)
            {
                Button btn = quizBtn.GetComponent<Button>();
                btn.onClick.RemoveAllListeners();
                UnityEventTools.AddPersistentListener(btn.onClick, controller.Quiz);
            }

            Transform exitBtn = stack.Find("ExitButton");
            if (exitBtn != null)
            {
                Button btn = exitBtn.GetComponent<Button>();
                btn.onClick.RemoveAllListeners();
                UnityEventTools.AddPersistentListener(btn.onClick, controller.Exit);
            }

            Transform soundBtn = contentTransform.Find("SoundButton");
            if (soundBtn != null)
            {
                Button btn = soundBtn.GetComponent<Button>();
                btn.onClick.RemoveAllListeners();
                UnityEventTools.AddPersistentListener(btn.onClick, controller.ToggleSound);
            }
        }

        private static GameObject CreateLevelSelectMap(Transform canvasTransform, MainMenuController controller)
        {
            GameObject panel = FindOrCreateChild(canvasTransform, "LevelSelectPanel");
            SetFullScreen(panel.GetComponent<RectTransform>());

            Image bg = GetOrAdd<Image>(panel);
            // TODO: User may provide custom road map illustration at Assets/Art/road_map_bg.png
            Sprite mapBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.RoadMapBgPath);
            if (mapBgSprite != null)
            {
                bg.sprite = mapBgSprite;
                bg.color = Color.white;
            }
            else
            {
                bg.sprite = null;
                bg.color = ThemeColors.DeepSlateNavy;
            }
            bg.raycastTarget = true;

            // 1. Header (Title: "CHOOSE YOUR MISSION" or "LEVEL SELECT")
            GameObject header = FindOrCreateChild(panel.transform, "Header");
            RectTransform hr = GetOrAdd<RectTransform>(header);
            SetRect(hr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(800f, 90f));

            TMP_Text headerTitle = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(header.transform, "Title"));
            headerTitle.text = "LEVEL SELECT";
            headerTitle.alignment = TextAlignmentOptions.Center;
            headerTitle.font = GetTMPFont();
            headerTitle.fontSize = 54;
            headerTitle.fontStyle = FontStyles.Bold;
            headerTitle.color = ThemeColors.WarmGold;
            headerTitle.raycastTarget = false;
            SetFullScreen(headerTitle.rectTransform);

            // 2. Horizontal ScrollRect
            GameObject scrollObj = FindOrCreateChild(panel.transform, "HorizontalScrollRect");
            SetFullScreen(scrollObj.GetComponent<RectTransform>());
            ScrollRect scrollRect = GetOrAdd<ScrollRect>(scrollObj);
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.elasticity = 0.1f;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;

            // Viewport
            GameObject viewportObj = FindOrCreateChild(scrollObj.transform, "Viewport");
            SetFullScreen(viewportObj.GetComponent<RectTransform>());
            RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();

            Mask oldMask = viewportObj.GetComponent<Mask>();
            if (oldMask != null) Object.DestroyImmediate(oldMask);
            Image oldImg = viewportObj.GetComponent<Image>();
            if (oldImg != null) Object.DestroyImmediate(oldImg);

            GetOrAdd<RectMask2D>(viewportObj);

            // Content Container (Wide horizontal canvas for winding levels)
            const float contentWidth = 5260f;
            const float contentHeight = 1080f;
            GameObject contentObj = FindOrCreateChild(viewportObj.transform, "Content");
            RectTransform contentRect = GetOrAdd<RectTransform>(contentObj);
            SetRect(contentRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(contentWidth, contentHeight));
            contentRect.pivot = new Vector2(0f, 0.5f);

            scrollRect.viewport = viewportRect;
            scrollRect.content = contentRect;

            // 3. Draggable RectTransform Anchors for S-shaped curve
            Vector2[] anchorPositions = new Vector2[]
            {
                new Vector2(320f, -120f),   // 1. Safe Crossing
                new Vector2(660f, 80f),     // 2. Smart Crossing
                new Vector2(1000f, 180f),   // 3. Safe City Driver
                new Vector2(1350f, 40f),    // 4. Night Driving
                new Vector2(1700f, -140f),  // 5. Traffic Controller
                new Vector2(2060f, -100f),  // 6. Extreme Roads
                new Vector2(2420f, 90f),    // 7. School Zone
                new Vector2(2780f, 190f),   // 8. The Overtake
                new Vector2(3140f, 60f),    // 9. Roundabout Rules
                new Vector2(3480f, -80f),   // 10. Final Commute
                new Vector2(3840f, 75f),    // 11. Helmet & Speed
                new Vector2(4200f, -65f),   // 12. Lane Discipline
                new Vector2(4560f, 70f),    // 13. Stop-Box & Slip
                new Vector2(4920f, -60f)    // 14. Blind-Spot Pass
            };

            string[] levelTitles = new string[]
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

            GameObject anchorsRoot = FindOrCreateChild(contentObj.transform, "RoadAnchors");
            RectTransform arRoot = GetOrAdd<RectTransform>(anchorsRoot);
            SetRect(arRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(contentWidth, contentHeight));
            arRoot.pivot = new Vector2(0f, 0.5f);

            List<RectTransform> anchorList = new List<RectTransform>();
            for (int i = 0; i < anchorPositions.Length; i++)
            {
                GameObject aObj = FindOrCreateChild(anchorsRoot.transform, $"Anchor_Level_{i + 1}");
                RectTransform ar = GetOrAdd<RectTransform>(aObj);
                SetRect(ar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), anchorPositions[i], new Vector2(20f, 20f));
                ar.pivot = new Vector2(0.5f, 0.5f);
                anchorList.Add(ar);
            }

            // 4. Winding Road Renderer (draws black road + dashed yellow line)
            GameObject roadObj = FindOrCreateChild(contentObj.transform, "WindingRoad");
            RectTransform roadRect = GetOrAdd<RectTransform>(roadObj);
            SetRect(roadRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(contentWidth, contentHeight));
            roadRect.pivot = new Vector2(0f, 0.5f);
            roadObj.transform.SetAsFirstSibling(); // Draw under the nodes

            RoadMapCurveRenderer roadCurve = GetOrAdd<RoadMapCurveRenderer>(roadObj);
            roadCurve.SetAnchors(anchorList);
            roadCurve.EnsureSubRenderers();
            roadCurve.RebuildRoad();

            // 5. Create 10 Level Nodes
            GameObject nodesRoot = FindOrCreateChild(contentObj.transform, "LevelNodes");
            RectTransform nrRoot = GetOrAdd<RectTransform>(nodesRoot);
            SetRect(nrRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(contentWidth, contentHeight));
            nrRoot.pivot = new Vector2(0f, 0.5f);

            List<LevelNode> nodeList = new List<LevelNode>();
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.NodeCirclePath);
            Sprite starFilled = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.StarFilledPath);
            Sprite starEmpty = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.StarEmptyPath);
            Sprite lockSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.LockSpritePath);
            Sprite barrierSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.BarrierSpritePath);

            for (int i = 0; i < anchorPositions.Length; i++)
            {
                int levelNum = i + 1;
                GameObject nodeObj = FindOrCreateChild(nodesRoot.transform, $"LevelNode_{levelNum}");
                RectTransform nr = GetOrAdd<RectTransform>(nodeObj);
                SetRect(nr, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), anchorPositions[i], new Vector2(140f, 140f));
                nr.pivot = new Vector2(0.5f, 0.5f);

                // Round purple button
                Button nodeBtn = GetOrAdd<Button>(nodeObj);
                Image btnImg = GetOrAdd<Image>(nodeObj);
                btnImg.sprite = circleSprite;
                btnImg.color = ThemeColors.AccentPurple;
                btnImg.raycastTarget = true;

                // Level Number
                TMP_Text numTmp = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(nodeObj.transform, "NumberText"));
                numTmp.text = levelNum.ToString();
                numTmp.alignment = TextAlignmentOptions.Center;
                numTmp.font = GetTMPFont();
                numTmp.fontSize = 42;
                numTmp.fontStyle = FontStyles.Bold;
                numTmp.color = ThemeColors.White;
                numTmp.raycastTarget = false;
                SetRect(numTmp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 60f));

                // Optional icon inside node
                GameObject icoObj = FindOrCreateChild(nodeObj.transform, "Icon");
                RectTransform ir = GetOrAdd<RectTransform>(icoObj);
                SetRect(ir, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(36f, 36f));
                Image icoImg = GetOrAdd<Image>(icoObj);
                string iconPath = $"{MainMenuAssetGenerator.ArtIconsDir}/Icon_Level{levelNum}.png";
                Sprite icoSpr = AssetDatabase.LoadAssetAtPath<Sprite>(iconPath);
                if (icoSpr != null)
                {
                    icoImg.sprite = icoSpr;
                    icoImg.color = ThemeColors.White;
                }
                icoImg.raycastTarget = false;
                icoObj.SetActive(false); // keep uncluttered, number is large and legible

                // Lock Overlay (shown when locked)
                GameObject lockObj = FindOrCreateChild(nodeObj.transform, "LockOverlay");
                RectTransform lr = GetOrAdd<RectTransform>(lockObj);
                SetRect(lr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
                Image lockImg = GetOrAdd<Image>(lockObj);
                lockImg.sprite = lockSprite;
                lockImg.color = ThemeColors.LockedDark;
                lockImg.raycastTarget = false;
                lockObj.SetActive(false);

                // Road Barrier Sprite (across the road on locked levels)
                GameObject barObj = FindOrCreateChild(nodeObj.transform, "RoadBarrier");
                RectTransform br = GetOrAdd<RectTransform>(barObj);
                SetRect(br, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 65f), new Vector2(90f, 36f));
                Image barImg = GetOrAdd<Image>(barObj);
                barImg.sprite = barrierSprite;
                barImg.color = Color.white;
                barImg.raycastTarget = false;
                barObj.SetActive(false);

                // Level Name Label below button
                TMP_Text labelTmp = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(nodeObj.transform, "NameLabel"));
                labelTmp.text = levelTitles[i];
                labelTmp.alignment = TextAlignmentOptions.Center;
                labelTmp.font = GetTMPFont();
                labelTmp.fontSize = 20;
                labelTmp.fontStyle = FontStyles.Bold;
                labelTmp.color = ThemeColors.InkBlack;
                labelTmp.raycastTarget = false;
                SetRect(labelTmp.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -32f), new Vector2(260f, 34f));

                // 3 Stars Row below label
                GameObject starsContainer = FindOrCreateChild(nodeObj.transform, "StarsRow");
                RectTransform scr = GetOrAdd<RectTransform>(starsContainer);
                SetRect(scr, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -62f), new Vector2(100f, 26f));

                Image[] starImgs = new Image[3];
                float[] sx = { -28f, 0f, 28f };
                for (int s = 0; s < 3; s++)
                {
                    GameObject sObj = FindOrCreateChild(starsContainer.transform, $"Star_{s}");
                    RectTransform sr = GetOrAdd<RectTransform>(sObj);
                    SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(sx[s], 0f), new Vector2(24f, 24f));
                    Image sImg = GetOrAdd<Image>(sObj);
                    sImg.sprite = starFilled;
                    sImg.color = ThemeColors.StarFilled;
                    sImg.raycastTarget = false;
                    starImgs[s] = sImg;
                }

                // Attach LevelNode and Bounce components
                LevelNode levelNode = GetOrAdd<LevelNode>(nodeObj);
                SerializedObject serializedNode = new SerializedObject(levelNode);
                serializedNode.FindProperty("levelNumber").intValue = levelNum;
                serializedNode.FindProperty("levelTitle").stringValue = levelTitles[i];
                serializedNode.FindProperty("button").objectReferenceValue = nodeBtn;
                serializedNode.FindProperty("buttonBgImage").objectReferenceValue = btnImg;
                serializedNode.FindProperty("numberText").objectReferenceValue = numTmp;
                SerializedProperty iconProp = serializedNode.FindProperty("iconImage");
                if (iconProp != null) iconProp.objectReferenceValue = icoImg;
                serializedNode.FindProperty("titleLabelText").objectReferenceValue = labelTmp;
                serializedNode.FindProperty("lockOverlayObject").objectReferenceValue = lockObj;
                serializedNode.FindProperty("barrierObject").objectReferenceValue = barObj;
                serializedNode.FindProperty("starFilledSprite").objectReferenceValue = starFilled;
                serializedNode.FindProperty("starEmptySprite").objectReferenceValue = starEmpty;
                serializedNode.FindProperty("lockSprite").objectReferenceValue = lockSprite;

                SerializedProperty starsProp = serializedNode.FindProperty("starImages");
                for (int s = 0; s < 3; s++)
                {
                    starsProp.GetArrayElementAtIndex(s).objectReferenceValue = starImgs[s];
                }
                serializedNode.ApplyModifiedPropertiesWithoutUndo();

                GetOrAdd<MenuButtonBounce>(nodeObj);

                // Wire button click
                nodeBtn.onClick.RemoveAllListeners();
                switch (levelNum)
                {
                    case 1: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel1); break;
                    case 2: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel2); break;
                    case 3: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel3); break;
                    case 4: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel4); break;
                    case 5: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel5); break;
                    case 6: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel6); break;
                    case 7: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel7); break;
                    case 8: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel8); break;
                    case 9: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel9); break;
                    case 10: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel10); break;
                    case 11: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel11); break;
                    case 12: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel12); break;
                    case 13: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel13); break;
                    case 14: UnityEventTools.AddPersistentListener(nodeBtn.onClick, controller.PlayLevel14); break;
                }

                nodeList.Add(levelNode);
            }

            // 6. Checkered Finish Flag at final level
            GameObject flagObj = FindOrCreateChild(contentObj.transform, "CheckeredFinishFlag");
            RectTransform flagRect = GetOrAdd<RectTransform>(flagObj);
            SetRect(flagRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), anchorPositions[anchorPositions.Length - 1] + new Vector2(75f, 25f), new Vector2(64f, 64f));
            Image flagImg = GetOrAdd<Image>(flagObj);
            Sprite flagSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.FlagSpritePath);
            flagImg.sprite = flagSprite;
            flagImg.color = Color.white;
            flagImg.raycastTarget = false;

            // 7. Player Car Sprite (Assets/Art/car.png) sitting on current node
            GameObject carObj = FindOrCreateChild(contentObj.transform, "PlayerCarOnMap");
            RectTransform carRect = GetOrAdd<RectTransform>(carObj);
            SetRect(carRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), anchorPositions[0] + new Vector2(0f, 15f), new Vector2(48f, 76f));
            Image carImg = GetOrAdd<Image>(carObj);
            Sprite carSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.CarSpritePath);
            carImg.sprite = carSprite;
            carImg.color = Color.white;
            carImg.raycastTarget = false;
            carObj.transform.SetAsLastSibling();

            // 8. "Back to Menu" button in bottom-left corner (black outline style)
            GameObject backObj = FindOrCreateChild(panel.transform, "BackToMenuButton");
            RectTransform backRect = GetOrAdd<RectTransform>(backObj);
            // Bottom-left corner
            SetRect(backRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(170f, 75f), new Vector2(250f, 75f));

            Button backBtn = GetOrAdd<Button>(backObj);
            Image backImg = GetOrAdd<Image>(backObj);
            backImg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuAssetGenerator.ButtonOutline9SlicePath);
            backImg.type = Image.Type.Sliced;
            backImg.color = Color.white;
            backImg.raycastTarget = true;

            TMP_Text backLabel = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(backObj.transform, "Label"));
            backLabel.text = "BACK TO MENU";
            backLabel.alignment = TextAlignmentOptions.Center;
            backLabel.font = GetTMPFont();
            backLabel.fontSize = 22;
            backLabel.fontStyle = FontStyles.Bold;
            backLabel.color = ThemeColors.InkBlack;
            backLabel.raycastTarget = false;
            SetFullScreen(backLabel.rectTransform);

            GetOrAdd<MenuButtonBounce>(backObj);

            backBtn.onClick.RemoveAllListeners();
            UnityEventTools.AddPersistentListener(backBtn.onClick, controller.CloseLevelSelect);

            // 9. Left & Right Navigation Buttons (screen edges, vertically centered)
            GameObject leftObj = FindOrCreateChild(panel.transform, "LeftNavButton");
            RectTransform leftRect = GetOrAdd<RectTransform>(leftObj);
            SetRect(leftRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(65f, 0f), new Vector2(72f, 72f));
            leftRect.pivot = new Vector2(0.5f, 0.5f);

            Button leftBtn = GetOrAdd<Button>(leftObj);
            Image leftImg = GetOrAdd<Image>(leftObj);
            leftImg.sprite = circleSprite;
            leftImg.color = ThemeColors.AccentPurple;
            leftImg.raycastTarget = true;

            TMP_Text leftLabel = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(leftObj.transform, "Icon"));
            leftLabel.text = "←";
            leftLabel.alignment = TextAlignmentOptions.Center;
            leftLabel.font = GetTMPFont();
            leftLabel.fontSize = 36;
            leftLabel.fontStyle = FontStyles.Bold;
            leftLabel.color = ThemeColors.White;
            leftLabel.raycastTarget = false;
            SetFullScreen(leftLabel.rectTransform);

            GetOrAdd<MenuButtonBounce>(leftObj);

            GameObject rightObj = FindOrCreateChild(panel.transform, "RightNavButton");
            RectTransform rightRect = GetOrAdd<RectTransform>(rightObj);
            SetRect(rightRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-65f, 0f), new Vector2(72f, 72f));
            rightRect.pivot = new Vector2(0.5f, 0.5f);

            Button rightBtn = GetOrAdd<Button>(rightObj);
            Image rightImg = GetOrAdd<Image>(rightObj);
            rightImg.sprite = circleSprite;
            rightImg.color = ThemeColors.AccentPurple;
            rightImg.raycastTarget = true;

            TMP_Text rightLabel = GetOrAdd<TextMeshProUGUI>(FindOrCreateChild(rightObj.transform, "Icon"));
            rightLabel.text = "→";
            rightLabel.alignment = TextAlignmentOptions.Center;
            rightLabel.font = GetTMPFont();
            rightLabel.fontSize = 36;
            rightLabel.fontStyle = FontStyles.Bold;
            rightLabel.color = ThemeColors.White;
            rightLabel.raycastTarget = false;
            SetFullScreen(rightLabel.rectTransform);

            GetOrAdd<MenuButtonBounce>(rightObj);

            // Ensure overlay controls sit above scrolling map viewport
            leftObj.transform.SetAsLastSibling();
            rightObj.transform.SetAsLastSibling();
            backObj.transform.SetAsLastSibling();

            // 10. Attach and serialize LevelMapController
            LevelMapController mapController = GetOrAdd<LevelMapController>(panel);
            SerializedObject serializedMap = new SerializedObject(mapController);
            serializedMap.FindProperty("scrollRect").objectReferenceValue = scrollRect;
            serializedMap.FindProperty("viewportRect").objectReferenceValue = viewportRect;
            serializedMap.FindProperty("contentRect").objectReferenceValue = contentRect;
            serializedMap.FindProperty("roadCurveRenderer").objectReferenceValue = roadCurve;
            serializedMap.FindProperty("playerCarRect").objectReferenceValue = carRect;
            serializedMap.FindProperty("playerCarImage").objectReferenceValue = carImg;
            serializedMap.FindProperty("checkeredFlagRect").objectReferenceValue = flagRect;
            serializedMap.FindProperty("backToMenuButton").objectReferenceValue = backBtn;
            serializedMap.FindProperty("leftNavButton").objectReferenceValue = leftBtn;
            serializedMap.FindProperty("rightNavButton").objectReferenceValue = rightBtn;
            serializedMap.FindProperty("leftNavImage").objectReferenceValue = leftImg;
            serializedMap.FindProperty("rightNavImage").objectReferenceValue = rightImg;
            serializedMap.FindProperty("leftNavText").objectReferenceValue = leftLabel;
            serializedMap.FindProperty("rightNavText").objectReferenceValue = rightLabel;
            serializedMap.FindProperty("unlockAllLevelsForTesting").boolValue = true;

            leftBtn.onClick.RemoveAllListeners();
            UnityEventTools.AddPersistentListener(leftBtn.onClick, mapController.OnLeftArrowClicked);

            rightBtn.onClick.RemoveAllListeners();
            UnityEventTools.AddPersistentListener(rightBtn.onClick, mapController.OnRightArrowClicked);

            SerializedProperty anchorsProp = serializedMap.FindProperty("levelAnchors");
            anchorsProp.ClearArray();
            for (int a = 0; a < anchorList.Count; a++)
            {
                anchorsProp.InsertArrayElementAtIndex(a);
                anchorsProp.GetArrayElementAtIndex(a).objectReferenceValue = anchorList[a];
            }

            SerializedProperty nodesProp = serializedMap.FindProperty("levelNodes");
            nodesProp.ClearArray();
            for (int n = 0; n < nodeList.Count; n++)
            {
                nodesProp.InsertArrayElementAtIndex(n);
                nodesProp.GetArrayElementAtIndex(n).objectReferenceValue = nodeList[n];
            }

            serializedMap.ApplyModifiedPropertiesWithoutUndo();

            panel.SetActive(false);
            return panel;
        }

        private static void AssignControllerReferences(MainMenuController controller, SceneLoader sceneLoader, GameObject levelSelect, GameObject mainMenuContent, LevelMapController mapController)
        {
            SerializedObject serializedController = new SerializedObject(controller);
            serializedController.FindProperty("sceneLoader").objectReferenceValue = sceneLoader;
            serializedController.FindProperty("levelSelectPanel").objectReferenceValue = levelSelect;
            serializedController.FindProperty("mainMenuContent").objectReferenceValue = mainMenuContent;
            SerializedProperty mapProp = serializedController.FindProperty("levelMapController");
            if (mapProp != null) mapProp.objectReferenceValue = mapController;
            serializedController.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TMP_FontAsset GetTMPFont()
        {
            return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF") ??
                   TMP_Settings.defaultFontAsset;
        }

        private static void EnsureCamera()
        {
            Camera camera = Object.FindAnyObjectByType<Camera>();
            if (camera == null) camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.backgroundColor = ThemeColors.DeepSlateNavy;
            camera.tag = "MainCamera";
            if (camera.GetComponent<AudioListener>() == null)
            {
                camera.gameObject.AddComponent<AudioListener>();
            }
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventSystemObject = new GameObject(EventSystemName);
                eventSystem = eventSystemObject.AddComponent<EventSystem>();
            }

            if (eventSystem.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null &&
                eventSystem.GetComponent<StandaloneInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
        }

        private static void EnsureBuildSettingsScenes()
        {
            BuildSettingsUtility.EnsureAllScenesInBuildSettings();
        }

        private static SceneLoader FindOrCreateSceneLoader()
        {
            SceneLoader sceneLoader = Object.FindAnyObjectByType<SceneLoader>();
            if (sceneLoader != null) return sceneLoader;

            GameObject services = FindOrCreateServicesObject();
            return services.AddComponent<SceneLoader>();
        }

        private static GameManager FindOrCreateGameManager()
        {
            GameManager gameManager = Object.FindAnyObjectByType<GameManager>();
            if (gameManager != null) return gameManager;

            GameObject services = FindOrCreateServicesObject();
            return services.AddComponent<GameManager>();
        }

        private static GameObject FindOrCreateServicesObject()
        {
            GameObject services = GameObject.Find(ServicesName);
            if (services == null) services = new GameObject(ServicesName);
            return services;
        }

        private static MainMenuController FindOrCreateController(GameObject canvasObject)
        {
            MainMenuController controller = Object.FindAnyObjectByType<MainMenuController>();
            if (controller != null) return controller;
            return canvasObject.AddComponent<MainMenuController>();
        }

        private static GameObject FindOrCreateChild(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null) return child.gameObject;

            GameObject childObject = new GameObject(childName, typeof(RectTransform));
            childObject.transform.SetParent(parent, false);
            return childObject;
        }

        private static T GetOrAdd<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }

        private static void SetFullScreen(RectTransform rectTransform)
        {
            SetRect(rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        private static void SetRect(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = size;
        }

        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        private static GameObject CreateMadeWithUnitySplashScreen(Transform parent)
        {
            if (!File.Exists(UnityLogoAssetCreator.UnityLogoPath))
            {
                UnityLogoAssetCreator.GenerateLogoPng();
            }

            GameObject splashObj = FindOrCreateChild(parent, "MadeWithUnitySplashScreen");
            RectTransform splashRect = GetOrAdd<RectTransform>(splashObj);
            SetFullScreen(splashRect);

            Image bg = GetOrAdd<Image>(splashObj);
            bg.color = new Color(0.04f, 0.05f, 0.07f, 1f);
            bg.raycastTarget = true;

            CanvasGroup cg = GetOrAdd<CanvasGroup>(splashObj);
            cg.alpha = 0f;
            cg.blocksRaycasts = true;

            GameObject content = FindOrCreateChild(splashObj.transform, "Content");
            RectTransform contentRect = GetOrAdd<RectTransform>(content);
            SetRect(contentRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 320f));

            GameObject logoObj = FindOrCreateChild(content.transform, "UnityLogo");
            RectTransform logoRect = GetOrAdd<RectTransform>(logoObj);
            SetRect(logoRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(160f, 160f));

            Image logoImg = GetOrAdd<Image>(logoObj);
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(UnityLogoAssetCreator.UnityLogoPath);
            if (logoSprite != null)
            {
                logoImg.sprite = logoSprite;
            }
            logoImg.color = Color.white;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;

            GameObject textObj = FindOrCreateChild(content.transform, "MadeWithText");
            RectTransform textRect = GetOrAdd<RectTransform>(textObj);
            SetRect(textRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), new Vector2(480f, 50f));

            Text txt = GetOrAdd<Text>(textObj);
            txt.text = "Made with Unity";
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 32;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.96f, 0.96f, 0.96f, 1f);
            txt.raycastTarget = false;

            UnitySplashScreen splashComp = GetOrAdd<UnitySplashScreen>(splashObj);
            splashComp.Configure(cg, contentRect, logoImg, txt, 0.2f, 0.8f, 1.8f, 0.7f, true, true, false, "MainMenu");

            return splashObj;
        }
    }
}
#endif
