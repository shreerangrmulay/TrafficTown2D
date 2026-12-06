using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Runtime bootstrapper for MainMenu scene. Enforces responsive 1920x1080 Canvas Scaler,
    /// constructs or polishes the flat yellow children's theme, and ensures the horizontal
    /// Winding Road Map Level Select is fully initialized and operational.
    /// </summary>
    public static class MainMenuBootstrap
    {
        private static readonly string[] LevelTitles = new string[]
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

        private static readonly Vector2[] AnchorPositions = new Vector2[]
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

        private static Canvas FindMainMenuCanvas()
        {
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Canvas fallback = null;
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (c == null || c.GetComponent<TrafficTown2D.Core.MobileTouchControlsManager>() != null) continue;
                if (c.transform.Find("MainMenuContent") != null || c.transform.Find("LevelSelectPanel") != null)
                {
                    return c;
                }
                if (fallback == null && c.gameObject.scene == SceneManager.GetActiveScene())
                {
                    fallback = c;
                }
            }
            return fallback;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.name == "MainMenu")
            {
                ConfigureRuntimeMenu();
            }
        }

        public static void ConfigureRuntimeMenu()
        {
            Canvas canvas = FindMainMenuCanvas();
            if (canvas == null) return;

            // 1. Responsive Canvas Scaler (1920x1080, match 0.5)
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // 2. GraphicRaycaster
            GraphicRaycaster gr = canvas.GetComponent<GraphicRaycaster>();
            if (gr == null) gr = canvas.gameObject.AddComponent<GraphicRaycaster>();
            gr.enabled = true;

            // 3. EventSystem
            var es = UnityEngine.Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (es == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                es = esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            }
            es.pixelDragThreshold = Mathf.Max(es.pixelDragThreshold, 16);
            var inputModule = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
            if (inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }

            // 4. Remove dark overlays
            Transform oldOverlay = canvas.transform.Find("BackgroundOverlay");
            if (oldOverlay != null) oldOverlay.gameObject.SetActive(false);

            // 5. Background (Soft Baby Pink #FFD6E8)
            Transform bgT = canvas.transform.Find("Background");
            if (bgT != null)
            {
                Image bgImg = bgT.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.sprite = null;
                    bgImg.color = ThemeColors.MenuBabyPink;
                }
            }
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.backgroundColor = ThemeColors.MenuBabyPink;
            }

            // 6. Controller
            MainMenuController controller = canvas.GetComponent<MainMenuController>() ?? UnityEngine.Object.FindAnyObjectByType<MainMenuController>();

            // 7. Polish Main Menu Content
            Transform content = canvas.transform.Find("MainMenuContent");
            if (content != null)
            {
                PolishMainMenuContent(content, controller);
            }

            // 8. Ensure Winding Road Map in LevelSelectPanel
            Transform panel = canvas.transform.Find("LevelSelectPanel");
            if (panel != null)
            {
                EnsureWindingRoadMap(panel, controller);
            }

            // 9. Ensure button raycast targets remain clickable
            UnblockRaycasts(canvas);
        }

        private static void PolishMainMenuContent(Transform content, MainMenuController controller)
        {
            Canvas canvas = content.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                // 1. Soft Baby Pink Background (#FFD6E8)
                Transform bgT = canvas.transform.Find("Background");
                if (bgT != null)
                {
                    Image bgImg = bgT.GetComponent<Image>();
                    if (bgImg != null)
                    {
                        bgImg.sprite = null;
                        bgImg.color = ThemeColors.MenuBabyPink;
                    }
                }
            }

            // 2. City Skyline dipping in the center so it never touches buttons
            Transform skylineT = content.Find("CitySkyline");
            GameObject skylineGo;
            if (skylineT == null)
            {
                skylineGo = new GameObject("CitySkyline", typeof(RectTransform), typeof(Image));
                skylineGo.transform.SetParent(content, false);
            }
            else
            {
                skylineGo = skylineT.gameObject;
            }
            RectTransform skylineRt = skylineGo.GetComponent<RectTransform>();
            SetRect(skylineRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 90f), new Vector2(0f, 300f));
            skylineRt.pivot = new Vector2(0.5f, 0f);
            Image skylineImg = skylineGo.GetComponent<Image>();
            skylineImg.sprite = StickerAssetFactory.GetMenuPinkSkyline();
            skylineImg.color = Color.white;
            skylineImg.raycastTarget = false;
            skylineGo.transform.SetSiblingIndex(0); // Under buttons

            // 3. Cute Pastel Road Strip at the bottom with snowy white dashed centerline
            Transform roadT = content.Find("BottomRoadStrip");
            GameObject roadGo;
            if (roadT == null)
            {
                roadGo = new GameObject("BottomRoadStrip", typeof(RectTransform), typeof(Image));
                roadGo.transform.SetParent(content, false);
            }
            else
            {
                roadGo = roadT.gameObject;
            }
            RectTransform roadRt = roadGo.GetComponent<RectTransform>();
            SetRect(roadRt, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 90f));
            roadRt.pivot = new Vector2(0.5f, 0f);
            Image roadImg = roadGo.GetComponent<Image>();
            roadImg.sprite = StickerAssetFactory.GetMenuPinkRoadStrip();
            roadImg.color = Color.white;
            roadImg.raycastTarget = false;
            roadGo.transform.SetSiblingIndex(1);

            // 4. Two cute side-view cars on the road strip (pink on left, white on right)
            Transform carPurpleT = content.Find("CuteCar_Purple");
            GameObject carPurpleGo = carPurpleT != null ? carPurpleT.gameObject : new GameObject("CuteCar_Purple", typeof(RectTransform), typeof(Image));
            carPurpleGo.transform.SetParent(content, false);
            RectTransform carPurpleRt = carPurpleGo.GetComponent<RectTransform>();
            SetRect(carPurpleRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(230f, 38f), new Vector2(100f, 50f));
            carPurpleRt.pivot = new Vector2(0.5f, 0.5f);
            Image carPurpleImg = carPurpleGo.GetComponent<Image>();
            carPurpleImg.sprite = StickerAssetFactory.GetMenuCarPink();
            carPurpleImg.color = Color.white;
            carPurpleImg.raycastTarget = false;
            carPurpleGo.transform.SetSiblingIndex(2);

            Transform carWhiteT = content.Find("CuteCar_White");
            GameObject carWhiteGo = carWhiteT != null ? carWhiteT.gameObject : new GameObject("CuteCar_White", typeof(RectTransform), typeof(Image));
            carWhiteGo.transform.SetParent(content, false);
            RectTransform carWhiteRt = carWhiteGo.GetComponent<RectTransform>();
            SetRect(carWhiteRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-280f, 38f), new Vector2(100f, 50f));
            carWhiteRt.pivot = new Vector2(0.5f, 0.5f);
            Image carWhiteImg = carWhiteGo.GetComponent<Image>();
            carWhiteImg.sprite = StickerAssetFactory.GetCuteCarWhite();
            carWhiteImg.color = Color.white;
            carWhiteImg.raycastTarget = false;
            carWhiteGo.transform.SetSiblingIndex(3);

            // 5. Traffic light logo top-left
            Transform tlT = content.Find("TrafficLightLogo") ?? content.Find("TrafficLightDecoration") ?? content.Find("Decorations");
            GameObject tlGo;
            if (tlT == null)
            {
                tlGo = new GameObject("TrafficLightLogo", typeof(RectTransform), typeof(Image));
                tlGo.transform.SetParent(content, false);
            }
            else
            {
                tlGo = tlT.gameObject;
            }
            RectTransform tlRt = tlGo.GetComponent<RectTransform>();
            SetRect(tlRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(65f, -80f), new Vector2(50f, 125f));
            tlRt.pivot = new Vector2(0.5f, 0.5f);
            Image tlImg = tlGo.GetComponent<Image>();
            tlImg.sprite = StickerAssetFactory.GetTrafficLightLogo();
            tlImg.color = Color.white;
            tlImg.raycastTarget = false;

            // 6. Sound Button top-right (56px snowy white circle, pastel rose border, 5px rose shadow)
            Transform sndT = content.Find("SoundButton");
            GameObject sndGo = sndT != null ? sndT.gameObject : new GameObject("SoundButton", typeof(RectTransform), typeof(Button), typeof(StickerButton));
            sndGo.transform.SetParent(content, false);
            RectTransform sndRt = sndGo.GetComponent<RectTransform>();
            SetRect(sndRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-65f, -65f), new Vector2(56f, 56f));
            sndRt.pivot = new Vector2(0.5f, 0.5f);

            Transform sndShadow = sndGo.transform.Find("Shadow");
            GameObject sndShadowGo = sndShadow != null ? sndShadow.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            sndShadowGo.transform.SetParent(sndGo.transform, false);
            RectTransform sndShadowRt = sndShadowGo.GetComponent<RectTransform>();
            SetRect(sndShadowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(56f, 56f));
            Image sndShadowImg = sndShadowGo.GetComponent<Image>();
            sndShadowImg.sprite = StickerAssetFactory.GetCircleShadow();
            sndShadowImg.color = ThemeColors.MenuRoseShadow;
            sndShadowImg.raycastTarget = false;

            Transform sndFace = sndGo.transform.Find("Face");
            GameObject sndFaceGo = sndFace != null ? sndFace.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            sndFaceGo.transform.SetParent(sndGo.transform, false);
            RectTransform sndFaceRt = sndFaceGo.GetComponent<RectTransform>();
            SetRect(sndFaceRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            Image sndFaceImg = sndFaceGo.GetComponent<Image>();
            sndFaceImg.sprite = StickerAssetFactory.GetCircle();
            sndFaceImg.color = ThemeColors.MenuSnowWhite;
            sndFaceImg.raycastTarget = true;
            StickerAssetFactory.ApplyCircleOutline(sndFaceGo, ThemeColors.MenuRoseOutline);

            Transform sndIcon = sndFaceGo.transform.Find("Icon");
            GameObject sndIconGo = sndIcon != null ? sndIcon.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(Image));
            sndIconGo.transform.SetParent(sndFaceGo.transform, false);
            RectTransform sndIconRt = sndIconGo.GetComponent<RectTransform>();
            SetRect(sndIconRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            Image sndIconImg = sndIconGo.GetComponent<Image>();
            sndIconImg.sprite = StickerAssetFactory.GetSoundIcon();
            sndIconImg.color = ThemeColors.MenuBerryText;
            sndIconImg.raycastTarget = false;

            Button sndBtn = sndGo.GetComponent<Button>();
            sndBtn.targetGraphic = sndFaceImg;
            sndBtn.onClick.RemoveAllListeners();
            sndBtn.onClick.AddListener(() => controller?.ToggleSound());

            StickerButton sndSticker = sndGo.GetComponent<StickerButton>();
            sndSticker.Configure(sndFaceRt, sndShadowGo, sndFaceImg, null, 5f, ThemeColors.MenuSnowWhite, ThemeColors.MenuBerryText);

            // 7. Centered Title treatment: Snowy White text with Rose depth shadow, rotated -4° Bubblegum Pink 2D badge
            Transform titleContainer = content.Find("TitleContainer");
            if (titleContainer == null)
            {
                GameObject tcGo = new GameObject("TitleContainer", typeof(RectTransform));
                tcGo.transform.SetParent(content, false);
                titleContainer = tcGo.transform;
            }
            RectTransform tcRt = titleContainer.GetComponent<RectTransform>();
            SetRect(tcRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1100f, 160f));
            tcRt.pivot = new Vector2(0.5f, 1f);

            // Shadow label
            Transform titleShadowT = titleContainer.Find("TitleShadow");
            GameObject titleShadowGo = titleShadowT != null ? titleShadowT.gameObject : new GameObject("TitleShadow", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleShadowGo.transform.SetParent(titleContainer, false);
            RectTransform tsRt = titleShadowGo.GetComponent<RectTransform>();
            SetRect(tsRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-65f, 15f), new Vector2(760f, 120f));
            TMP_Text tsText = titleShadowGo.GetComponent<TMP_Text>();
            tsText.text = "Traffic Town";
            tsText.fontSize = 96;
            tsText.fontStyle = FontStyles.Bold;
            tsText.alignment = TextAlignmentOptions.Right;
            tsText.color = ThemeColors.MenuRoseShadow;
            tsText.raycastTarget = false;

            // Face label
            Transform titleFaceT = titleContainer.Find("Title") ?? titleContainer.Find("TitleFace");
            GameObject titleFaceGo = titleFaceT != null ? titleFaceT.gameObject : new GameObject("TitleFace", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleFaceGo.transform.SetParent(titleContainer, false);
            RectTransform tfRt = titleFaceGo.GetComponent<RectTransform>();
            SetRect(tfRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-70f, 20f), new Vector2(760f, 120f));
            TMP_Text tfText = titleFaceGo.GetComponent<TMP_Text>();
            tfText.text = "Traffic Town";
            tfText.fontSize = 96;
            tfText.fontStyle = FontStyles.Bold;
            tfText.alignment = TextAlignmentOptions.Right;
            tfText.color = ThemeColors.MenuSnowWhite;
            tfText.raycastTarget = false;

            // "2D" Rotated Tag (-4 degrees, Bubblegum Pink pill with Snowy White 2px outline and Snowy White text)
            Transform tag2DT = titleContainer.Find("Tag2D");
            GameObject tag2DGo = tag2DT != null ? tag2DT.gameObject : new GameObject("Tag2D", typeof(RectTransform), typeof(Image));
            tag2DGo.transform.SetParent(titleContainer, false);
            RectTransform tagRt = tag2DGo.GetComponent<RectTransform>();
            SetRect(tagRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(365f, 20f), new Vector2(140f, 90f));
            tagRt.localRotation = Quaternion.Euler(0f, 0f, -4f);
            Image tagImg = tag2DGo.GetComponent<Image>();
            tagImg.sprite = StickerAssetFactory.GetButtonPrimary();
            tagImg.type = Image.Type.Sliced;
            tagImg.color = ThemeColors.MenuBubblegumPink;
            tagImg.raycastTarget = false;
            StickerAssetFactory.ApplyButtonOutline(tag2DGo, ThemeColors.MenuSnowWhite, isPrimary: true);

            Transform tagTextT = tag2DGo.transform.Find("Text");
            GameObject tagTextGo = tagTextT != null ? tagTextT.gameObject : new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            tagTextGo.transform.SetParent(tag2DGo.transform, false);
            TMP_Text tagText = tagTextGo.GetComponent<TMP_Text>();
            SetFullScreen(tagText.rectTransform);
            tagText.text = "2D";
            tagText.fontSize = 72;
            tagText.fontStyle = FontStyles.Bold;
            tagText.alignment = TextAlignmentOptions.Center;
            tagText.color = ThemeColors.MenuSnowWhite;
            tagText.raycastTarget = false;

            // Subtitle (Berry Plum Text #5B1F3A)
            Transform subT = titleContainer.Find("Subtitle");
            GameObject subGo = subT != null ? subT.gameObject : new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            subGo.transform.SetParent(titleContainer, false);
            RectTransform subRt = subGo.GetComponent<RectTransform>();
            SetRect(subRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(800f, 36f));
            TMP_Text subText = subGo.GetComponent<TMP_Text>();
            subText.text = "Learn traffic rules. Stay safe.";
            subText.fontSize = 24;
            subText.fontStyle = FontStyles.Bold;
            subText.alignment = TextAlignmentOptions.Center;
            subText.color = ThemeColors.MenuBerryText;
            subText.raycastTarget = false;

            Transform oldPill = titleContainer.Find("CategoryPill");
            if (oldPill != null) oldPill.gameObject.SetActive(false);

            // 8. Four Stacked Buttons: PLAY (primary), LEARN, ROAD SAFETY QUIZ, and EXIT (secondary)
            Transform btnContainer = content.Find("ButtonStack") ?? content.Find("ButtonContainer");
            if (btnContainer == null)
            {
                GameObject bcGo = new GameObject("ButtonStack", typeof(RectTransform));
                bcGo.transform.SetParent(content, false);
                btnContainer = bcGo.transform;
            }
            RectTransform bcRt = btnContainer.GetComponent<RectTransform>();
            SetRect(bcRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(420f, 380f));

            // Primary PLAY Button (420w x 96h, Purple, 8px shadow)
            CreateStickerPrimaryButton(
                btnContainer,
                "PlayButton",
                new Vector2(0f, 132f),
                new Vector2(420f, 96f),
                "PLAY",
                36f,
                () => controller?.Play()
            );

            // Secondary LEARN Button (420w x 72h, White, 6px shadow, 40px lilac circle icon)
            CreateStickerSecondaryButton(
                btnContainer,
                "LearnButton",
                new Vector2(0f, 32f),
                new Vector2(420f, 72f),
                "LEARN",
                26f,
                "i",
                () => controller?.Learn()
            );

            // Secondary ROAD SAFETY QUIZ Button (420w x 72h, White, 6px shadow, 40px lilac circle icon)
            CreateStickerSecondaryButton(
                btnContainer,
                "QuizButton",
                new Vector2(0f, -56f),
                new Vector2(420f, 72f),
                "ROAD SAFETY QUIZ",
                23f,
                "?",
                () => controller?.Quiz()
            );

            // Secondary EXIT Button (420w x 72h, White, 6px shadow, 40px lilac circle icon)
            CreateStickerSecondaryButton(
                btnContainer,
                "ExitButton",
                new Vector2(0f, -144f),
                new Vector2(420f, 72f),
                "EXIT",
                24f,
                "X",
                () => controller?.Exit()
            );
        }

        private static void CreateStickerPrimaryButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, float fontSize, Action onClick)
        {
            Transform btnT = parent.Find(name);
            GameObject btnGo = btnT != null ? btnT.gameObject : new GameObject(name, typeof(RectTransform), typeof(Button), typeof(StickerButton));
            btnGo.transform.SetParent(parent, false);
            btnGo.SetActive(true);

            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            SetRect(btnRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

            // Hard drop shadow (Dark Slate, 8px offset)
            Transform shadowT = btnGo.transform.Find("Shadow");
            GameObject shadowGo = shadowT != null ? shadowT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(btnGo.transform, false);
            RectTransform shadowRt = shadowGo.GetComponent<RectTransform>();
            SetRect(shadowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), size);
            Image shadowImg = shadowGo.GetComponent<Image>();
            shadowImg.sprite = StickerAssetFactory.GetButtonShadow();
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = ThemeColors.MenuRoseShadow;
            shadowImg.raycastTarget = false;

            // Face (Bubblegum Pink #FF5C9E fill, 2px Snowy White outline)
            Transform faceT = btnGo.transform.Find("Face");
            GameObject faceGo = faceT != null ? faceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.transform.SetParent(btnGo.transform, false);
            RectTransform faceRt = faceGo.GetComponent<RectTransform>();
            SetRect(faceRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image faceImg = faceGo.GetComponent<Image>();
            faceImg.sprite = StickerAssetFactory.GetButtonPrimary();
            faceImg.type = Image.Type.Sliced;
            faceImg.color = ThemeColors.MenuBubblegumPink;
            faceImg.raycastTarget = true;
            StickerAssetFactory.ApplyButtonOutline(faceGo, ThemeColors.MenuSnowWhite, isPrimary: true);

            // Label
            Transform lblT = faceGo.transform.Find("Label");
            GameObject lblGo = lblT != null ? lblT.gameObject : new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(faceGo.transform, false);
            TMP_Text lbl = lblGo.GetComponent<TMP_Text>();
            SetFullScreen(lbl.rectTransform);
            lbl.text = label;
            lbl.fontSize = fontSize;
            lbl.fontStyle = FontStyles.Bold;
            lbl.alignment = TextAlignmentOptions.Center;
            lbl.color = ThemeColors.MenuSnowWhite;
            lbl.raycastTarget = false;

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = faceImg;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            btn.onClick.RemoveAllListeners();
            if (onClick != null) btn.onClick.AddListener(() => {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });

            StickerButton sticker = btnGo.GetComponent<StickerButton>();
            sticker.Configure(faceRt, shadowGo, faceImg, lbl, 8f, ThemeColors.MenuBubblegumPink, ThemeColors.MenuSnowWhite);
        }

        private static void CreateStickerSecondaryButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, float fontSize, string iconChar, Action onClick)
        {
            Transform btnT = parent.Find(name);
            GameObject btnGo = btnT != null ? btnT.gameObject : new GameObject(name, typeof(RectTransform), typeof(Button), typeof(StickerButton));
            btnGo.transform.SetParent(parent, false);
            btnGo.SetActive(true);

            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            SetRect(btnRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

            // Hard drop shadow (Rose Shadow, 6px offset)
            Transform shadowT = btnGo.transform.Find("Shadow");
            GameObject shadowGo = shadowT != null ? shadowT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(btnGo.transform, false);
            RectTransform shadowRt = shadowGo.GetComponent<RectTransform>();
            SetRect(shadowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), size);
            Image shadowImg = shadowGo.GetComponent<Image>();
            shadowImg.sprite = StickerAssetFactory.GetButtonShadow();
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = ThemeColors.MenuRoseShadow;
            shadowImg.raycastTarget = false;

            // Face (Snowy White #FFFDFD fill, 2px Pastel Rose outline)
            Transform faceT = btnGo.transform.Find("Face");
            GameObject faceGo = faceT != null ? faceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.transform.SetParent(btnGo.transform, false);
            RectTransform faceRt = faceGo.GetComponent<RectTransform>();
            SetRect(faceRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image faceImg = faceGo.GetComponent<Image>();
            faceImg.sprite = StickerAssetFactory.GetButtonSecondary();
            faceImg.type = Image.Type.Sliced;
            faceImg.color = ThemeColors.MenuSnowWhite;
            faceImg.raycastTarget = true;
            StickerAssetFactory.ApplyButtonOutline(faceGo, ThemeColors.MenuRoseOutline, isPrimary: false);

            // 40px Baby Pink circle icon on the left with Berry Plum symbol
            Transform icoCircleT = faceGo.transform.Find("IconCircle");
            GameObject icoCircleGo = icoCircleT != null ? icoCircleT.gameObject : new GameObject("IconCircle", typeof(RectTransform), typeof(Image));
            icoCircleGo.transform.SetParent(faceGo.transform, false);
            RectTransform icoCircleRt = icoCircleGo.GetComponent<RectTransform>();
            SetRect(icoCircleRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(40f, 40f));
            Image icoCircleImg = icoCircleGo.GetComponent<Image>();
            icoCircleImg.sprite = StickerAssetFactory.GetCircle();
            icoCircleImg.color = ThemeColors.MenuBabyPink;
            icoCircleImg.raycastTarget = false;

            Transform icoCharT = icoCircleGo.transform.Find("Char");
            GameObject icoCharGo = icoCharT != null ? icoCharT.gameObject : new GameObject("Char", typeof(RectTransform), typeof(TextMeshProUGUI));
            icoCharGo.transform.SetParent(icoCircleGo.transform, false);
            TMP_Text icoCharText = icoCharGo.GetComponent<TMP_Text>();
            SetFullScreen(icoCharText.rectTransform);
            icoCharText.text = iconChar;
            icoCharText.fontSize = 22;
            icoCharText.fontStyle = FontStyles.Bold;
            icoCharText.alignment = TextAlignmentOptions.Center;
            icoCharText.color = ThemeColors.MenuBerryText;
            icoCharText.raycastTarget = false;

            // Label (Berry Plum Text)
            Transform lblT = faceGo.transform.Find("Label");
            GameObject lblGo = lblT != null ? lblT.gameObject : new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(faceGo.transform, false);
            TMP_Text lbl = lblGo.GetComponent<TMP_Text>();
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(25f, 0f), Vector2.zero);
            lbl.text = label;
            lbl.fontSize = fontSize;
            lbl.fontStyle = FontStyles.Bold;
            lbl.alignment = TextAlignmentOptions.Center;
            lbl.color = ThemeColors.MenuBerryText;
            lbl.raycastTarget = false;

            Button btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = faceImg;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
            btn.onClick.RemoveAllListeners();
            if (onClick != null) btn.onClick.AddListener(() => {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });

            StickerButton sticker = btnGo.GetComponent<StickerButton>();
            sticker.Configure(faceRt, shadowGo, faceImg, lbl, 6f, ThemeColors.MenuSnowWhite, ThemeColors.MenuBerryText);
        }

        private static void EnsureWindingRoadMap(Transform panel, MainMenuController controller)
        {
            // Hide any legacy 5x2 grid
            Transform legacyGrid = panel.Find("GridContainer");
            if (legacyGrid != null) legacyGrid.gameObject.SetActive(false);

            // Check if HorizontalScrollRect already exists
            Transform scrollObj = panel.Find("HorizontalScrollRect");
            if (scrollObj != null)
            {
                SanitizeExistingScrollMap(panel, scrollObj, controller);
                return;
            }

            // Build HorizontalScrollRect at runtime
            GameObject scrollGo = new GameObject("HorizontalScrollRect", typeof(RectTransform), typeof(ScrollRect));
            scrollGo.transform.SetParent(panel, false);
            SetFullScreen(scrollGo.GetComponent<RectTransform>());

            ScrollRect scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.horizontal = true;
            scrollRect.vertical = false;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.elasticity = 0.1f;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;

            // Viewport - MUST use RectMask2D AND keep transparent raycast Image so dragging/wheel works anywhere on the map
            GameObject vpObj = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            vpObj.transform.SetParent(scrollGo.transform, false);
            SetFullScreen(vpObj.GetComponent<RectTransform>());
            RectTransform vpRect = vpObj.GetComponent<RectTransform>();
            Image vpImg = vpObj.GetComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0f);
            vpImg.raycastTarget = true;
            vpImg.maskable = false;

            // Content
            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(vpObj.transform, false);
            RectTransform contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.pivot = new Vector2(0f, 0.5f);
            contentRect.anchorMin = new Vector2(0f, 0.5f);
            contentRect.anchorMax = new Vector2(0f, 0.5f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(5260f, 1080f);

            scrollRect.viewport = vpRect;
            scrollRect.content = contentRect;

            // Anchors
            GameObject anchorsRoot = new GameObject("RoadAnchors", typeof(RectTransform));
            anchorsRoot.transform.SetParent(contentGo.transform, false);
            RectTransform arRoot = anchorsRoot.GetComponent<RectTransform>();
            SetRect(arRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5260f, 1080f));
            arRoot.pivot = new Vector2(0f, 0.5f);

            List<RectTransform> anchorList = new List<RectTransform>();
            for (int i = 0; i < AnchorPositions.Length; i++)
            {
                GameObject aObj = new GameObject($"Anchor_Level_{i + 1}", typeof(RectTransform));
                aObj.transform.SetParent(anchorsRoot.transform, false);
                RectTransform ar = aObj.GetComponent<RectTransform>();
                SetRect(ar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[i], new Vector2(20f, 20f));
                ar.pivot = new Vector2(0.5f, 0.5f);
                anchorList.Add(ar);
            }

            // Road Renderer
            GameObject roadGo = new GameObject("WindingRoad", typeof(RectTransform), typeof(RoadMapCurveRenderer));
            roadGo.transform.SetParent(contentGo.transform, false);
            RectTransform roadRt = roadGo.GetComponent<RectTransform>();
            SetRect(roadRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5260f, 1080f));
            roadRt.pivot = new Vector2(0f, 0.5f);
            roadGo.transform.SetAsFirstSibling();

            RoadMapCurveRenderer roadCurve = roadGo.GetComponent<RoadMapCurveRenderer>();
            roadCurve.SetAnchors(anchorList);
            roadCurve.EnsureSubRenderers();
            roadCurve.RebuildRoad();

            // Nodes
            GameObject nodesRoot = new GameObject("LevelNodes", typeof(RectTransform));
            nodesRoot.transform.SetParent(contentGo.transform, false);
            RectTransform nrRoot = nodesRoot.GetComponent<RectTransform>();
            SetRect(nrRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5260f, 1080f));
            nrRoot.pivot = new Vector2(0f, 0.5f);

            List<LevelNode> nodeList = new List<LevelNode>();
            for (int i = 0; i < AnchorPositions.Length; i++)
            {
                int levelNum = i + 1;
                GameObject nodeObj = new GameObject($"LevelNode_{levelNum}", typeof(RectTransform));
                nodeObj.transform.SetParent(nodesRoot.transform, false);
                RectTransform nr = nodeObj.GetComponent<RectTransform>();
                nr.anchoredPosition = AnchorPositions[i];
                nr.pivot = new Vector2(0.5f, 0.5f);
                RestyleNode(nodeObj.transform, levelNum, LevelTitles[i], controller);
                nodeList.Add(nodeObj.GetComponent<LevelNode>());
            }

            // Finish Flag
            GameObject flagGo = new GameObject("CheckeredFinishFlag", typeof(RectTransform), typeof(Image));
            flagGo.transform.SetParent(contentGo.transform, false);
            RectTransform flagRect = flagGo.GetComponent<RectTransform>();
            SetRect(flagRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[AnchorPositions.Length - 1] + new Vector2(75f, 25f), new Vector2(64f, 64f));
            Image flagImg = flagGo.GetComponent<Image>();
            flagImg.sprite = MenuAssetProvider.GetFlagSprite();
            flagImg.color = Color.white;
            flagImg.raycastTarget = false;

            // Player Car
            GameObject carGo = new GameObject("PlayerCarOnMap", typeof(RectTransform), typeof(Image));
            carGo.transform.SetParent(contentGo.transform, false);
            RectTransform carRect = carGo.GetComponent<RectTransform>();
            SetRect(carRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[0] + new Vector2(0f, 15f), new Vector2(48f, 76f));
            Image carImg = carGo.GetComponent<Image>();
            carImg.sprite = MenuAssetProvider.GetCarSprite();
            carImg.color = Color.white;
            carImg.raycastTarget = false;
            carGo.transform.SetAsLastSibling();

            // Controller
            LevelMapController mapController = panel.gameObject.AddComponent<LevelMapController>();
            SetField(mapController, "scrollRect", scrollRect);
            SetField(mapController, "viewportRect", vpRect);
            SetField(mapController, "contentRect", contentRect);
            SetField(mapController, "roadCurveRenderer", roadCurve);
            SetField(mapController, "playerCarRect", carRect);
            SetField(mapController, "playerCarImage", carImg);
            SetField(mapController, "checkeredFlagRect", flagRect);
            SetField(mapController, "levelAnchors", anchorList);

            RestyleLevelSelectHeaderAndControls(panel, controller, mapController);

            if (panel.gameObject.activeInHierarchy)
            {
                mapController.RefreshMap();
            }
        }

        private static void SanitizeExistingScrollMap(Transform panel, Transform scrollObj, MainMenuController controller)
        {
            ScrollRect scrollRect = scrollObj.GetComponent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.horizontal = true;
                scrollRect.vertical = false;
                scrollRect.movementType = ScrollRect.MovementType.Elastic;
                scrollRect.elasticity = 0.1f;
                scrollRect.inertia = true;
                scrollRect.decelerationRate = 0.135f;
                scrollRect.scrollSensitivity = 35f;
            }

            // Viewport sanitization: strip legacy Mask, keep RectMask2D AND keep transparent raycast Image so dragging/wheel works anywhere
            Transform vpT = scrollObj.Find("Viewport");
            if (vpT != null)
            {
                Mask mask = vpT.GetComponent<Mask>();
                if (mask != null) UnityEngine.Object.Destroy(mask);

                RectMask2D rmask = vpT.GetComponent<RectMask2D>();
                if (rmask == null) rmask = vpT.gameObject.AddComponent<RectMask2D>();
                rmask.enabled = true;

                Image vpImg = vpT.GetComponent<Image>() ?? vpT.gameObject.AddComponent<Image>();
                vpImg.sprite = null;
                vpImg.color = new Color(0f, 0f, 0f, 0f);
                vpImg.raycastTarget = true;
                vpImg.maskable = false;

                RectTransform vpRt = vpT.GetComponent<RectTransform>();
                SetFullScreen(vpRt);
                if (scrollRect != null) scrollRect.viewport = vpRt;
            }

            // Content sanitization: ensure left-anchored (0, 0.5) and 5260 width for 14 levels
            Transform contentT = vpT != null ? vpT.Find("Content") : scrollObj.Find("Content");
            if (contentT != null)
            {
                RectTransform contentRt = contentT.GetComponent<RectTransform>();
                contentRt.pivot = new Vector2(0f, 0.5f);
                contentRt.anchorMin = new Vector2(0f, 0.5f);
                contentRt.anchorMax = new Vector2(0f, 0.5f);
                contentRt.anchoredPosition = Vector2.zero;
                contentRt.sizeDelta = new Vector2(5260f, 1080f);
                if (scrollRect != null) scrollRect.content = contentRt;

                // RoadAnchors
                Transform anchorsRoot = contentT.Find("RoadAnchors");
                List<RectTransform> anchorList = new List<RectTransform>();
                if (anchorsRoot != null)
                {
                    RectTransform arRt = anchorsRoot.GetComponent<RectTransform>();
                    arRt.pivot = new Vector2(0f, 0.5f);
                    arRt.anchorMin = new Vector2(0f, 0.5f);
                    arRt.anchorMax = new Vector2(0f, 0.5f);
                    arRt.anchoredPosition = Vector2.zero;
                    arRt.sizeDelta = new Vector2(5260f, 1080f);

                    for (int i = 0; i < AnchorPositions.Length; i++)
                    {
                        Transform a = anchorsRoot.Find($"Anchor_Level_{i + 1}");
                        if (a == null)
                        {
                            GameObject aObj = new GameObject($"Anchor_Level_{i + 1}", typeof(RectTransform));
                            aObj.transform.SetParent(anchorsRoot, false);
                            a = aObj.transform;
                        }
                        RectTransform art = a.GetComponent<RectTransform>();
                        SetRect(art, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[i], new Vector2(20f, 20f));
                        art.pivot = new Vector2(0.5f, 0.5f);
                        anchorList.Add(art);
                    }
                }

                // WindingRoad
                Transform roadT = contentT.Find("WindingRoad");
                if (roadT != null)
                {
                    RectTransform roadRt = roadT.GetComponent<RectTransform>();
                    roadRt.pivot = new Vector2(0f, 0.5f);
                    roadRt.anchorMin = new Vector2(0f, 0.5f);
                    roadRt.anchorMax = new Vector2(0f, 0.5f);
                    roadRt.anchoredPosition = Vector2.zero;
                    roadRt.sizeDelta = new Vector2(5260f, 1080f);
                    roadT.SetAsFirstSibling();

                    RoadMapCurveRenderer roadCurve = roadT.GetComponent<RoadMapCurveRenderer>();
                    if (roadCurve != null)
                    {
                        if (anchorList.Count > 0) roadCurve.SetAnchors(anchorList);
                        roadCurve.EnsureSubRenderers();
                        roadCurve.RebuildRoad();
                    }
                }

                // LevelNodes
                Transform nodesRoot = contentT.Find("LevelNodes");
                if (nodesRoot != null)
                {
                    RectTransform nrRt = nodesRoot.GetComponent<RectTransform>();
                    nrRt.pivot = new Vector2(0f, 0.5f);
                    nrRt.anchorMin = new Vector2(0f, 0.5f);
                    nrRt.anchorMax = new Vector2(0f, 0.5f);
                    nrRt.anchoredPosition = Vector2.zero;
                    nrRt.sizeDelta = new Vector2(5260f, 1080f);

                    for (int i = 0; i < AnchorPositions.Length; i++)
                    {
                        int levelNum = i + 1;
                        Transform n = nodesRoot.Find($"LevelNode_{levelNum}");
                        if (n == null)
                        {
                            GameObject nObj = new GameObject($"LevelNode_{levelNum}", typeof(RectTransform));
                            nObj.transform.SetParent(nodesRoot, false);
                            n = nObj.transform;
                        }
                        RectTransform nrt = n.GetComponent<RectTransform>();
                        SetRect(nrt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[i], new Vector2(86f, 86f));
                        nrt.pivot = new Vector2(0.5f, 0.5f);
                        RestyleNode(n, levelNum, LevelTitles[i], controller);
                    }
                }

                // Finish Flag
                Transform flagT = contentT.Find("CheckeredFinishFlag");
                if (flagT != null)
                {
                    RectTransform flagRt = flagT.GetComponent<RectTransform>();
                    SetRect(flagRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[AnchorPositions.Length - 1] + new Vector2(92f, 22f), new Vector2(64f, 64f));
                    flagRt.pivot = new Vector2(0.5f, 0.5f);
                }

                // Player Car
                Transform carT = contentT.Find("PlayerCarOnMap");
                if (carT != null)
                {
                    RectTransform carRt = carT.GetComponent<RectTransform>();
                    SetRect(carRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[0] + new Vector2(0f, 15f), new Vector2(48f, 76f));
                    carRt.pivot = new Vector2(0.5f, 0.5f);
                    carT.SetAsLastSibling();
                }

                LevelMapController mc = panel.GetComponent<LevelMapController>();
                if (mc != null && anchorList.Count > 0)
                {
                    SetField(mc, "levelAnchors", anchorList);
                    List<LevelNode> rebuiltNodes = new List<LevelNode>(panel.GetComponentsInChildren<LevelNode>(true));
                    rebuiltNodes.Sort((a, b) => a.LevelNumber.CompareTo(b.LevelNumber));
                    SetField(mc, "levelNodes", rebuiltNodes);
                }
            }

            LevelMapController mapController = panel.GetComponent<LevelMapController>();
            if (mapController != null)
            {
                mapController.AutoFindReferences();
            }

            RestyleLevelSelectHeaderAndControls(panel, controller, mapController);

            if (mapController != null && panel.gameObject.activeInHierarchy)
            {
                mapController.RefreshMap();
            }
        }

        private static void RestyleLevelSelectHeaderAndControls(Transform panel, MainMenuController controller, LevelMapController mapController)
        {
            if (panel == null) return;

            // 1. Panel Background: Blush Cream (#FFEBF3)
            Image panelBg = panel.GetComponent<Image>();
            if (panelBg != null)
            {
                panelBg.sprite = null;
                panelBg.color = ThemeColors.MenuBlushCream;
            }

            // 2. Title Treatment: "Level select" (64px bold Snowy White with Rose shadow)
            Transform headerT = panel.Find("Header");
            GameObject headerGo = headerT != null ? headerT.gameObject : new GameObject("Header", typeof(RectTransform));
            headerGo.transform.SetParent(panel, false);
            RectTransform headerRt = headerGo.GetComponent<RectTransform>();
            SetRect(headerRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -65f), new Vector2(500f, 75f));

            // Shadow
            Transform shadowT = headerGo.transform.Find("TitleShadow");
            TMP_Text shadowTmp = shadowT != null ? shadowT.GetComponent<TMP_Text>() : new GameObject("TitleShadow", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            shadowTmp.transform.SetParent(headerGo.transform, false);
            SetRect(shadowTmp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(500f, 75f));
            shadowTmp.text = "Level select";
            shadowTmp.fontSize = 64;
            shadowTmp.fontStyle = FontStyles.Bold;
            shadowTmp.alignment = TextAlignmentOptions.Center;
            shadowTmp.color = ThemeColors.MenuRoseShadow;
            shadowTmp.raycastTarget = false;

            // Face
            Transform faceT = headerGo.transform.Find("TitleFace");
            TMP_Text faceTmp = faceT != null ? faceT.GetComponent<TMP_Text>() : new GameObject("TitleFace", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            faceTmp.transform.SetParent(headerGo.transform, false);
            SetRect(faceTmp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 75f));
            faceTmp.text = "Level select";
            faceTmp.fontSize = 64;
            faceTmp.fontStyle = FontStyles.Bold;
            faceTmp.alignment = TextAlignmentOptions.Center;
            faceTmp.color = ThemeColors.MenuSnowWhite;
            faceTmp.raycastTarget = false;

            Transform oldT = headerGo.transform.Find("Title");
            if (oldT != null && oldT != faceT && oldT != shadowT) oldT.gameObject.SetActive(false);
            Transform oldSub = headerGo.transform.Find("Subtitle");
            if (oldSub != null) oldSub.gameObject.SetActive(false);

            // 3. Top-Left Back Button: Snowy White pill, 56px tall, 2px Pastel Rose border, Berry Plum text
            Transform backT = panel.Find("BackToMenuButton");
            GameObject backGo = backT != null ? backT.gameObject : new GameObject("BackToMenuButton", typeof(RectTransform));
            backGo.transform.SetParent(panel, false);
            RectTransform backRt = backGo.GetComponent<RectTransform>();
            SetRect(backRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(115f, -60f), new Vector2(170f, 56f));

            // Shadow child
            Transform backShadowT = backGo.transform.Find("Shadow");
            GameObject backShadowGo = backShadowT != null ? backShadowT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            backShadowGo.transform.SetParent(backGo.transform, false);
            RectTransform bsr = backShadowGo.GetComponent<RectTransform>();
            SetRect(bsr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(170f, 56f));
            Image bsImg = backShadowGo.GetComponent<Image>();
            bsImg.sprite = StickerAssetFactory.GetPill();
            bsImg.color = ThemeColors.MenuRoseShadow;
            bsImg.raycastTarget = false;

            // Face child
            Transform backFaceT = backGo.transform.Find("Face");
            GameObject backFaceGo = backFaceT != null ? backFaceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(Button));
            backFaceGo.transform.SetParent(backGo.transform, false);
            RectTransform bfr = backFaceGo.GetComponent<RectTransform>();
            SetRect(bfr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 56f));
            Image bfImg = backFaceGo.GetComponent<Image>();
            bfImg.sprite = StickerAssetFactory.GetPill();
            bfImg.color = ThemeColors.MenuSnowWhite;
            bfImg.raycastTarget = true;
            StickerAssetFactory.ApplyPillOutline(backFaceGo, ThemeColors.MenuRoseOutline);

            Transform backLblT = backFaceGo.transform.Find("Label");
            TMP_Text backLbl = backLblT != null ? backLblT.GetComponent<TMP_Text>() : new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            backLbl.transform.SetParent(backFaceGo.transform, false);
            SetFullScreen(backLbl.rectTransform);
            backLbl.text = "← Menu";
            backLbl.fontSize = 22;
            backLbl.fontStyle = FontStyles.Bold;
            backLbl.alignment = TextAlignmentOptions.Center;
            backLbl.color = ThemeColors.MenuBerryText;
            backLbl.raycastTarget = false;

            Button backBtn = backFaceGo.GetComponent<Button>();
            backBtn.transition = Selectable.Transition.None;
            backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(() => controller?.CloseLevelSelect());

            StickerButton backSticker = backFaceGo.GetComponent<StickerButton>() ?? backFaceGo.AddComponent<StickerButton>();
            backSticker.Configure(bfr, backShadowGo, bfImg, backLbl, 5f, ThemeColors.MenuSnowWhite, ThemeColors.MenuBerryText);

            // Hide old non-sticker graphic on parent if present
            Image oldBackImg = backGo.GetComponent<Image>();
            if (oldBackImg != null) oldBackImg.enabled = false;
            Button oldBackBtn = backGo.GetComponent<Button>();
            if (oldBackBtn != null) oldBackBtn.enabled = false;

            // 4. Top-Right Star Counter Chip: Snowy White pill, 56px tall, 2px Pastel Rose border, Berry Plum text
            Transform chipT = panel.Find("StarCounterChip");
            GameObject chipGo = chipT != null ? chipT.gameObject : new GameObject("StarCounterChip", typeof(RectTransform));
            chipGo.transform.SetParent(panel, false);
            RectTransform chipRt = chipGo.GetComponent<RectTransform>();
            SetRect(chipRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-125f, -60f), new Vector2(180f, 56f));

            // Shadow
            Transform chipShadowT = chipGo.transform.Find("Shadow");
            GameObject chipShadowGo = chipShadowT != null ? chipShadowT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            chipShadowGo.transform.SetParent(chipGo.transform, false);
            SetRect(chipShadowGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(180f, 56f));
            Image csImg = chipShadowGo.GetComponent<Image>();
            csImg.sprite = StickerAssetFactory.GetPill();
            csImg.color = ThemeColors.MenuRoseShadow;
            csImg.raycastTarget = false;

            // Face
            Transform chipFaceT = chipGo.transform.Find("Face");
            GameObject chipFaceGo = chipFaceT != null ? chipFaceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            chipFaceGo.transform.SetParent(chipGo.transform, false);
            SetRect(chipFaceGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 56f));
            Image cfImg = chipFaceGo.GetComponent<Image>();
            cfImg.sprite = StickerAssetFactory.GetPill();
            cfImg.color = ThemeColors.MenuSnowWhite;
            cfImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(chipFaceGo, ThemeColors.MenuRoseOutline);

            // Star icon inside chip face
            Transform starIconT = chipFaceGo.transform.Find("StarIcon");
            GameObject starIconGo = starIconT != null ? starIconT.gameObject : new GameObject("StarIcon", typeof(RectTransform), typeof(Image));
            starIconGo.transform.SetParent(chipFaceGo.transform, false);
            SetRect(starIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-46f, 0f), new Vector2(28f, 28f));
            Image starIconImg = starIconGo.GetComponent<Image>();
            starIconImg.sprite = MenuAssetProvider.GetStarFilled();
            starIconImg.color = ThemeColors.WarmGold;
            starIconImg.raycastTarget = false;

            // Star counter text
            Transform chipTextT = chipFaceGo.transform.Find("Text");
            TMP_Text chipTmp = chipTextT != null ? chipTextT.GetComponent<TMP_Text>() : new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            chipTmp.transform.SetParent(chipFaceGo.transform, false);
            SetRect(chipTmp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 0f), new Vector2(110f, 40f));
            chipTmp.text = "10 / 18";
            chipTmp.fontSize = 22;
            chipTmp.fontStyle = FontStyles.Bold;
            chipTmp.alignment = TextAlignmentOptions.Left;
            chipTmp.color = ThemeColors.MenuBerryText;
            chipTmp.raycastTarget = false;

            if (mapController != null)
            {
                SetField(mapController, "starCounterText", chipTmp);
                SetField(mapController, "backToMenuButton", backBtn);
            }

            // 5. Ensure Navigation Buttons (Left & Right)
            EnsureNavigationButtons(panel, mapController);
        }

        private static void RestyleNode(Transform nodeT, int levelNum, string title, MainMenuController controller)
        {
            if (nodeT == null) return;
            RectTransform nr = nodeT.GetComponent<RectTransform>();
            nr.sizeDelta = new Vector2(86f, 86f);

            // 1. Drop shadow behind node
            Transform shadowT = nodeT.Find("Shadow");
            GameObject shadowGo = shadowT != null ? shadowT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(nodeT, false);
            shadowGo.transform.SetAsFirstSibling();
            RectTransform sr = shadowGo.GetComponent<RectTransform>();
            SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(86f, 86f));
            Image sImg = shadowGo.GetComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCircleShadow();
            sImg.color = ThemeColors.MenuRoseShadow;
            sImg.raycastTarget = false;

            // 2. Face (the 86px circular Candy Pink button with 2px Snowy White outline)
            Transform faceT = nodeT.Find("Face");
            GameObject faceGo = faceT != null ? faceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.transform.SetParent(nodeT, false);
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86f, 86f));
            Image fImg = faceGo.GetComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCircle();
            fImg.color = ThemeColors.MenuCandyPink;
            fImg.raycastTarget = true;
            StickerAssetFactory.ApplyCircleOutline(faceGo, ThemeColors.MenuSnowWhite);

            // Disable legacy MenuButtonBounce if present so it does not fight StickerButton / LevelNode pulse
            MenuButtonBounce oldBounce = nodeT.GetComponent<MenuButtonBounce>();
            if (oldBounce != null) oldBounce.enabled = false;
            nodeT.localScale = Vector3.one;

            // If nodeT previously had Image, disable it to prevent double-draw
            Image oldNodeImg = nodeT.GetComponent<Image>();
            if (oldNodeImg != null) oldNodeImg.enabled = false;

            Button btn = nodeT.GetComponent<Button>();
            if (btn == null) btn = nodeT.gameObject.AddComponent<Button>();
            btn.targetGraphic = fImg;
            btn.transition = Selectable.Transition.None;
            btn.interactable = true;
            btn.onClick.RemoveAllListeners();
            int capturedNum = levelNum;
            btn.onClick.AddListener(() => controller?.PlayLevel(capturedNum));

            StickerButton sticker = nodeT.GetComponent<StickerButton>() ?? nodeT.gameObject.AddComponent<StickerButton>();
            sticker.Configure(sr, fr, 5f, ThemeColors.MenuCandyPink, ThemeColors.MenuSnowWhite);

            // 3. Number Text (inside face)
            Transform numT = faceGo.transform.Find("NumberText") ?? nodeT.Find("NumberText");
            TMP_Text numTmp = numT != null ? numT.GetComponent<TMP_Text>() : new GameObject("NumberText", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            numTmp.transform.SetParent(faceGo.transform, false);
            SetFullScreen(numTmp.rectTransform);
            numTmp.text = levelNum.ToString();
            numTmp.alignment = TextAlignmentOptions.Center;
            numTmp.fontSize = 38;
            numTmp.fontStyle = FontStyles.Bold;
            numTmp.color = ThemeColors.MenuSnowWhite;
            numTmp.raycastTarget = false;

            // 4. Lock Overlay (inside face)
            Transform lockT = faceGo.transform.Find("LockOverlay") ?? nodeT.Find("LockOverlay");
            GameObject lockGo = lockT != null ? lockT.gameObject : new GameObject("LockOverlay", typeof(RectTransform), typeof(Image));
            lockGo.transform.SetParent(faceGo.transform, false);
            SetRect(lockGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
            Image lockImg = lockGo.GetComponent<Image>();
            lockImg.sprite = MenuAssetProvider.GetLockSprite();
            lockImg.color = ThemeColors.MenuMutedRose;
            lockImg.raycastTarget = false;
            lockGo.SetActive(false);

            // 5. Double Ring (for Current level)
            Transform dRingT = nodeT.Find("DoubleRing");
            GameObject dRingGo = dRingT != null ? dRingT.gameObject : new GameObject("DoubleRing", typeof(RectTransform), typeof(Image));
            dRingGo.transform.SetParent(nodeT, false);
            SetRect(dRingGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(108f, 108f));
            Image dRingImg = dRingGo.GetComponent<Image>();
            dRingImg.sprite = StickerAssetFactory.GetDoubleRing();
            dRingImg.color = Color.white;
            dRingImg.raycastTarget = false;
            dRingGo.SetActive(false);

            // 6. Next Tag ("NEXT" Snowy White tag badge with Bubblegum Pink border and Berry Plum text)
            Transform nextT = nodeT.Find("NextTag");
            GameObject nextGo = nextT != null ? nextT.gameObject : new GameObject("NextTag", typeof(RectTransform), typeof(Image));
            nextGo.transform.SetParent(nodeT, false);
            SetRect(nextGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(64f, 26f));
            Image nextImg = nextGo.GetComponent<Image>();
            nextImg.sprite = StickerAssetFactory.GetChip();
            nextImg.type = Image.Type.Sliced;
            nextImg.color = ThemeColors.MenuSnowWhite;
            nextImg.raycastTarget = false;
            StickerAssetFactory.ApplyChipOutline(nextGo, ThemeColors.MenuBubblegumPink);
            Transform nextTxtT = nextGo.transform.Find("Text");
            TMP_Text nextTxt = nextTxtT != null ? nextTxtT.GetComponent<TMP_Text>() : new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            nextTxt.transform.SetParent(nextGo.transform, false);
            SetFullScreen(nextTxt.rectTransform);
            nextTxt.text = "NEXT";
            nextTxt.fontSize = 13;
            nextTxt.fontStyle = FontStyles.Bold;
            nextTxt.alignment = TextAlignmentOptions.Center;
            nextTxt.color = ThemeColors.MenuBerryText;
            nextTxt.raycastTarget = false;
            nextGo.SetActive(false);

            // 7. Info Chip underneath node (Snowy White with 2px Pastel Rose border, Berry Plum title, Warm Gold stars)
            Transform chipT = nodeT.Find("WhiteChip");
            GameObject chipGo = chipT != null ? chipT.gameObject : new GameObject("WhiteChip", typeof(RectTransform), typeof(Image));
            chipGo.transform.SetParent(nodeT, false);
            SetRect(chipGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -68f), new Vector2(164f, 48f));
            Image chipImg = chipGo.GetComponent<Image>();
            chipImg.sprite = StickerAssetFactory.GetChip();
            chipImg.type = Image.Type.Sliced;
            chipImg.color = ThemeColors.MenuSnowWhite;
            chipImg.raycastTarget = false;
            StickerAssetFactory.ApplyChipOutline(chipGo, ThemeColors.MenuRoseOutline);

            // Title inside chip
            Transform nameT = chipGo.transform.Find("NameLabel");
            TMP_Text nameTmp = nameT != null ? nameT.GetComponent<TMP_Text>() : new GameObject("NameLabel", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            nameTmp.transform.SetParent(chipGo.transform, false);
            SetRect(nameTmp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(154f, 20f));
            nameTmp.text = title;
            nameTmp.alignment = TextAlignmentOptions.Center;
            nameTmp.fontSize = 15;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.color = ThemeColors.MenuBerryText;
            nameTmp.raycastTarget = false;

            // StarsRow inside white chip
            Transform starsT = chipGo.transform.Find("StarsRow");
            GameObject starsGo = starsT != null ? starsT.gameObject : new GameObject("StarsRow", typeof(RectTransform));
            starsGo.transform.SetParent(chipGo.transform, false);
            SetRect(starsGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -11f), new Vector2(80f, 18f));

            Image[] starImgs = new Image[3];
            float[] sx = { -22f, 0f, 22f };
            Sprite starF = MenuAssetProvider.GetStarFilled();
            Sprite starE = MenuAssetProvider.GetStarEmpty();
            for (int s = 0; s < 3; s++)
            {
                Transform sT = starsGo.transform.Find($"Star_{s}");
                GameObject sGo = sT != null ? sT.gameObject : new GameObject($"Star_{s}", typeof(RectTransform), typeof(Image));
                sGo.transform.SetParent(starsGo.transform, false);
                SetRect(sGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(sx[s], 0f), new Vector2(16f, 16f));
                Image starImg = sGo.GetComponent<Image>();
                starImg.sprite = starF;
                starImg.color = ThemeColors.WarmGold;
                starImg.raycastTarget = false;
                starImgs[s] = starImg;
            }

            // Hide legacy un-chipped NameLabel / StarsRow directly on nodeT if they exist
            Transform oldName = nodeT.Find("NameLabel");
            if (oldName != null && oldName != nameTmp.transform && oldName != chipGo.transform) oldName.gameObject.SetActive(false);
            Transform oldStars = nodeT.Find("StarsRow");
            if (oldStars != null && oldStars != starsGo.transform && oldStars != chipGo.transform) oldStars.gameObject.SetActive(false);

            LevelNode ln = nodeT.GetComponent<LevelNode>() ?? nodeT.gameObject.AddComponent<LevelNode>();
            SetField(ln, "levelNumber", levelNum);
            SetField(ln, "levelTitle", title);
            SetField(ln, "button", btn);
            SetField(ln, "buttonBgImage", fImg);
            SetField(ln, "numberText", numTmp);
            SetField(ln, "titleLabelText", nameTmp);
            SetField(ln, "lockOverlayObject", lockGo);
            SetField(ln, "doubleRingObject", dRingGo);
            SetField(ln, "nextTagObject", nextGo);
            SetField(ln, "whiteChipObject", chipGo);
            SetField(ln, "starFilledSprite", starF);
            SetField(ln, "starEmptySprite", starE);
            SetField(ln, "lockSprite", MenuAssetProvider.GetLockSprite());
            SetField(ln, "starImages", starImgs);
        }

        private static void EnsureNavigationButtons(Transform panel, LevelMapController mapController)
        {
            if (panel == null) return;

            // 1. Left Navigation Button (IconButton: 56px white circle, 4px border, 5px shadow)
            Transform leftT = panel.Find("LeftNavButton");
            GameObject leftGo = leftT != null ? leftT.gameObject : new GameObject("LeftNavButton", typeof(RectTransform));
            leftGo.transform.SetParent(panel, false);
            DisableLegacyRootNavButton(leftGo);

            RectTransform leftRt = leftGo.GetComponent<RectTransform>();
            SetRect(leftRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(56f, 56f));
            leftRt.pivot = new Vector2(0.5f, 0.5f);
            leftGo.transform.SetAsLastSibling();

            // Shadow
            Transform lsT = leftGo.transform.Find("Shadow");
            GameObject lsGo = lsT != null ? lsT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            lsGo.transform.SetParent(leftGo.transform, false);
            lsGo.transform.SetAsFirstSibling();
            RectTransform lsr = lsGo.GetComponent<RectTransform>();
            SetRect(lsr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(56f, 56f));
            Image lsImg = lsGo.GetComponent<Image>();
            lsImg.sprite = StickerAssetFactory.GetCircleShadow();
            lsImg.color = ThemeColors.MenuRoseShadow;
            lsImg.raycastTarget = false;

            // Face
            Transform lfT = leftGo.transform.Find("Face");
            GameObject lfGo = lfT != null ? lfT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(Button));
            lfGo.transform.SetParent(leftGo.transform, false);
            lfGo.transform.SetAsLastSibling();
            RectTransform lfr = lfGo.GetComponent<RectTransform>();
            SetRect(lfr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            Image lfImg = lfGo.GetComponent<Image>() ?? lfGo.AddComponent<Image>();
            lfImg.sprite = StickerAssetFactory.GetCircle();
            lfImg.color = ThemeColors.MenuSnowWhite;
            lfImg.raycastTarget = true;
            StickerAssetFactory.ApplyCircleOutline(lfGo, ThemeColors.MenuRoseOutline);

            Transform staleLeftIcon = leftGo.transform.Find("Icon");
            Transform liT = lfGo.transform.Find("Icon") ?? staleLeftIcon;
            TMP_Text leftTxt = liT != null ? liT.GetComponent<TMP_Text>() : new GameObject("Icon", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            leftTxt.transform.SetParent(lfGo.transform, false);
            SetFullScreen(leftTxt.rectTransform);
            leftTxt.text = "←";
            leftTxt.fontSize = 28;
            leftTxt.fontStyle = FontStyles.Bold;
            leftTxt.alignment = TextAlignmentOptions.Center;
            leftTxt.color = ThemeColors.MenuBerryText;
            leftTxt.raycastTarget = false;

            Button leftBtn = lfGo.GetComponent<Button>() ?? lfGo.AddComponent<Button>();
            leftBtn.targetGraphic = lfImg;
            leftBtn.transition = Selectable.Transition.None;
            leftBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            leftBtn.onClick.RemoveAllListeners();
            leftBtn.onClick.AddListener(() => mapController?.OnLeftArrowClicked());

            StickerButton leftSticker = lfGo.GetComponent<StickerButton>() ?? lfGo.AddComponent<StickerButton>();
            leftSticker.Configure(lfr, lsGo, lfImg, leftTxt, 5f, ThemeColors.MenuSnowWhite, ThemeColors.MenuBerryText);
            leftSticker.ConfigureDisabledColors(new Color32(0xFF, 0xF5, 0xF9, 175), ThemeColors.MenuMutedRose);

            // 2. Right Navigation Button
            Transform rightT = panel.Find("RightNavButton");
            GameObject rightGo = rightT != null ? rightT.gameObject : new GameObject("RightNavButton", typeof(RectTransform));
            rightGo.transform.SetParent(panel, false);
            DisableLegacyRootNavButton(rightGo);

            RectTransform rightRt = rightGo.GetComponent<RectTransform>();
            SetRect(rightRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(56f, 56f));
            rightRt.pivot = new Vector2(0.5f, 0.5f);
            rightGo.transform.SetAsLastSibling();

            // Shadow
            Transform rsT = rightGo.transform.Find("Shadow");
            GameObject rsGo = rsT != null ? rsT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            rsGo.transform.SetParent(rightGo.transform, false);
            rsGo.transform.SetAsFirstSibling();
            RectTransform rsr = rsGo.GetComponent<RectTransform>();
            SetRect(rsr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(56f, 56f));
            Image rsImg = rsGo.GetComponent<Image>();
            rsImg.sprite = StickerAssetFactory.GetCircleShadow();
            rsImg.color = ThemeColors.MenuRoseShadow;
            rsImg.raycastTarget = false;

            // Face
            Transform rfT = rightGo.transform.Find("Face");
            GameObject rfGo = rfT != null ? rfT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(Button));
            rfGo.transform.SetParent(rightGo.transform, false);
            rfGo.transform.SetAsLastSibling();
            RectTransform rfr = rfGo.GetComponent<RectTransform>();
            SetRect(rfr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            Image rfImg = rfGo.GetComponent<Image>() ?? rfGo.AddComponent<Image>();
            rfImg.sprite = StickerAssetFactory.GetCircle();
            rfImg.color = ThemeColors.MenuSnowWhite;
            rfImg.raycastTarget = true;
            StickerAssetFactory.ApplyCircleOutline(rfGo, ThemeColors.MenuRoseOutline);

            Transform staleRightIcon = rightGo.transform.Find("Icon");
            Transform riT = rfGo.transform.Find("Icon") ?? staleRightIcon;
            TMP_Text rightTxt = riT != null ? riT.GetComponent<TMP_Text>() : new GameObject("Icon", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            rightTxt.transform.SetParent(rfGo.transform, false);
            SetFullScreen(rightTxt.rectTransform);
            rightTxt.text = "→";
            rightTxt.fontSize = 28;
            rightTxt.fontStyle = FontStyles.Bold;
            rightTxt.alignment = TextAlignmentOptions.Center;
            rightTxt.color = ThemeColors.MenuBerryText;
            rightTxt.raycastTarget = false;

            Button rightBtn = rfGo.GetComponent<Button>() ?? rfGo.AddComponent<Button>();
            rightBtn.targetGraphic = rfImg;
            rightBtn.transition = Selectable.Transition.None;
            rightBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            rightBtn.onClick.RemoveAllListeners();
            rightBtn.onClick.AddListener(() => mapController?.OnRightArrowClicked());

            StickerButton rightSticker = rfGo.GetComponent<StickerButton>() ?? rfGo.AddComponent<StickerButton>();
            rightSticker.Configure(rfr, rsGo, rfImg, rightTxt, 5f, ThemeColors.MenuSnowWhite, ThemeColors.MenuBerryText);
            rightSticker.ConfigureDisabledColors(new Color32(0xFF, 0xF5, 0xF9, 175), ThemeColors.MenuMutedRose);

            if (mapController != null)
            {
                SetField(mapController, "leftNavButton", leftBtn);
                SetField(mapController, "rightNavButton", rightBtn);
                SetField(mapController, "leftNavImage", lfImg);
                SetField(mapController, "rightNavImage", rfImg);
                SetField(mapController, "leftNavText", leftTxt);
                SetField(mapController, "rightNavText", rightTxt);
                mapController.UpdateNavigationButtons();
            }
        }

        private static void DisableLegacyRootNavButton(GameObject navRoot)
        {
            if (navRoot == null) return;
            MenuButtonBounce bounce = navRoot.GetComponent<MenuButtonBounce>();
            if (bounce != null) bounce.enabled = false;
            navRoot.transform.localScale = Vector3.one;

            Button rootBtn = navRoot.GetComponent<Button>();
            if (rootBtn != null)
            {
                rootBtn.onClick.RemoveAllListeners();
                rootBtn.interactable = false;
                rootBtn.enabled = false;
            }

            Image rootImg = navRoot.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.raycastTarget = false;
                rootImg.enabled = false;
            }
        }
        private static void UnblockRaycasts(Canvas canvas)
        {
            Button[] allButtons = canvas.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < allButtons.Length; i++)
            {
                Button btn = allButtons[i];
                if (!btn.enabled) continue;

                if (btn.targetGraphic != null)
                {
                    btn.targetGraphic.raycastTarget = true;
                }

                Graphic rootGraphic = btn.GetComponent<Graphic>();
                if (rootGraphic != null && rootGraphic.enabled)
                {
                    rootGraphic.raycastTarget = true;
                }

                Transform face = btn.transform.Find("Face");
                if (face != null)
                {
                    Graphic faceGraphic = face.GetComponent<Graphic>();
                    if (faceGraphic != null)
                    {
                        faceGraphic.raycastTarget = true;
                    }
                }

                Graphic[] childGraphics = btn.GetComponentsInChildren<Graphic>(true);
                for (int c = 0; c < childGraphics.Length; c++)
                {
                    Graphic cg = childGraphics[c];
                    if (cg == rootGraphic || (btn.targetGraphic != null && cg == btn.targetGraphic))
                        continue;
                    if (face != null && cg.transform == face)
                        continue;

                    cg.raycastTarget = false;
                }
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            if (target == null) return;
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(target, value);
            }
        }

        private static void SetFullScreen(RectTransform rt)
        {
            SetRect(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
