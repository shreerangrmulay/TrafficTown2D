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
            "Final Commute"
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
            new Vector2(3480f, -80f)    // 10. Final Commute
        };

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
            Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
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

            // 5. Background (#FFF21A or custom title_scene)
            Transform bgT = canvas.transform.Find("Background");
            if (bgT != null)
            {
                Image bgImg = bgT.GetComponent<Image>();
                if (bgImg != null)
                {
                    Sprite s = MenuAssetProvider.GetTitleSceneBackground();
                    if (s != null)
                    {
                        bgImg.sprite = s;
                        bgImg.color = Color.white;
                    }
                    else
                    {
                        bgImg.sprite = null;
                        bgImg.color = ThemeColors.PrimaryYellow;
                    }
                }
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

            // 9. Unblock raycast targets
            UnblockRaycasts(canvas);
        }

        private static void PolishMainMenuContent(Transform content, MainMenuController controller)
        {
            Canvas canvas = content.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                // 1. Sun Yellow Background (#FFF01F)
                Transform bgT = canvas.transform.Find("Background");
                if (bgT != null)
                {
                    Image bgImg = bgT.GetComponent<Image>();
                    if (bgImg != null)
                    {
                        bgImg.sprite = null;
                        bgImg.color = ThemeColors.SunYellow;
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
            skylineImg.sprite = StickerAssetFactory.GetCitySkyline();
            skylineImg.color = Color.white;
            skylineImg.raycastTarget = false;
            skylineGo.transform.SetSiblingIndex(0); // Under buttons

            // 3. Black Road Strip at the bottom with yellow dashed centerline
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
            roadImg.sprite = StickerAssetFactory.GetRoadStrip();
            roadImg.color = Color.white;
            roadImg.raycastTarget = false;
            roadGo.transform.SetSiblingIndex(1);

            // 4. Two cute side-view cars on the road strip (purple on left, white on right)
            Transform carPurpleT = content.Find("CuteCar_Purple");
            GameObject carPurpleGo = carPurpleT != null ? carPurpleT.gameObject : new GameObject("CuteCar_Purple", typeof(RectTransform), typeof(Image));
            carPurpleGo.transform.SetParent(content, false);
            RectTransform carPurpleRt = carPurpleGo.GetComponent<RectTransform>();
            SetRect(carPurpleRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(230f, 38f), new Vector2(100f, 50f));
            carPurpleRt.pivot = new Vector2(0.5f, 0.5f);
            Image carPurpleImg = carPurpleGo.GetComponent<Image>();
            carPurpleImg.sprite = StickerAssetFactory.GetCuteCarPurple();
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

            // 6. Sound Button top-right (56px white circle, 4px Ink border, 5px shadow)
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
            sndShadowImg.color = ThemeColors.Ink;
            sndShadowImg.raycastTarget = false;

            Transform sndFace = sndGo.transform.Find("Face");
            GameObject sndFaceGo = sndFace != null ? sndFace.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            sndFaceGo.transform.SetParent(sndGo.transform, false);
            RectTransform sndFaceRt = sndFaceGo.GetComponent<RectTransform>();
            SetRect(sndFaceRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            Image sndFaceImg = sndFaceGo.GetComponent<Image>();
            sndFaceImg.sprite = StickerAssetFactory.GetCircle();
            sndFaceImg.color = ThemeColors.White;
            sndFaceImg.raycastTarget = true;

            Transform sndIcon = sndFaceGo.transform.Find("Icon");
            GameObject sndIconGo = sndIcon != null ? sndIcon.gameObject : new GameObject("Icon", typeof(RectTransform), typeof(Image));
            sndIconGo.transform.SetParent(sndFaceGo.transform, false);
            RectTransform sndIconRt = sndIconGo.GetComponent<RectTransform>();
            SetRect(sndIconRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            Image sndIconImg = sndIconGo.GetComponent<Image>();
            sndIconImg.sprite = StickerAssetFactory.GetSoundIcon();
            sndIconImg.color = ThemeColors.Ink;
            sndIconImg.raycastTarget = false;

            Button sndBtn = sndGo.GetComponent<Button>();
            sndBtn.targetGraphic = sndFaceImg;
            sndBtn.onClick.RemoveAllListeners();
            sndBtn.onClick.AddListener(() => controller?.ToggleSound());

            StickerButton sndSticker = sndGo.GetComponent<StickerButton>();
            sndSticker.Configure(sndFaceRt, sndShadowGo, sndFaceImg, null, 5f, ThemeColors.White, ThemeColors.Ink);

            // 7. Centered Title treatment: Ink text with 5px lilac offset shadow, rotated -4° 2D tag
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
            tsText.color = ThemeColors.Lilac;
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
            tfText.color = ThemeColors.Ink;
            tfText.raycastTarget = false;

            // "2D" Rotated Tag (-4 degrees)
            Transform tag2DT = titleContainer.Find("Tag2D");
            GameObject tag2DGo = tag2DT != null ? tag2DT.gameObject : new GameObject("Tag2D", typeof(RectTransform), typeof(Image));
            tag2DGo.transform.SetParent(titleContainer, false);
            RectTransform tagRt = tag2DGo.GetComponent<RectTransform>();
            SetRect(tagRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(365f, 20f), new Vector2(140f, 90f));
            tagRt.localRotation = Quaternion.Euler(0f, 0f, -4f);
            Image tagImg = tag2DGo.GetComponent<Image>();
            tagImg.sprite = StickerAssetFactory.GetButtonShadow();
            tagImg.type = Image.Type.Sliced;
            tagImg.color = ThemeColors.Ink;
            tagImg.raycastTarget = false;

            Transform tagTextT = tag2DGo.transform.Find("Text");
            GameObject tagTextGo = tagTextT != null ? tagTextT.gameObject : new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            tagTextGo.transform.SetParent(tag2DGo.transform, false);
            TMP_Text tagText = tagTextGo.GetComponent<TMP_Text>();
            SetFullScreen(tagText.rectTransform);
            tagText.text = "2D";
            tagText.fontSize = 72;
            tagText.fontStyle = FontStyles.Bold;
            tagText.alignment = TextAlignmentOptions.Center;
            tagText.color = ThemeColors.SunYellow;
            tagText.raycastTarget = false;

            // Subtitle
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
            subText.color = ThemeColors.Ink;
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
                "✕",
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

            // Hard drop shadow (Ink, 8px offset)
            Transform shadowT = btnGo.transform.Find("Shadow");
            GameObject shadowGo = shadowT != null ? shadowT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(btnGo.transform, false);
            RectTransform shadowRt = shadowGo.GetComponent<RectTransform>();
            SetRect(shadowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), size);
            Image shadowImg = shadowGo.GetComponent<Image>();
            shadowImg.sprite = StickerAssetFactory.GetButtonShadow();
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = ThemeColors.Ink;
            shadowImg.raycastTarget = false;

            // Face (Purple fill, 4px Ink border)
            Transform faceT = btnGo.transform.Find("Face");
            GameObject faceGo = faceT != null ? faceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.transform.SetParent(btnGo.transform, false);
            RectTransform faceRt = faceGo.GetComponent<RectTransform>();
            SetRect(faceRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image faceImg = faceGo.GetComponent<Image>();
            faceImg.sprite = StickerAssetFactory.GetButtonPrimary();
            faceImg.type = Image.Type.Sliced;
            faceImg.color = ThemeColors.Purple;
            faceImg.raycastTarget = true;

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
            lbl.color = ThemeColors.White;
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
            sticker.Configure(faceRt, shadowGo, faceImg, lbl, 8f, ThemeColors.Purple, ThemeColors.White);
        }

        private static void CreateStickerSecondaryButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, float fontSize, string iconChar, Action onClick)
        {
            Transform btnT = parent.Find(name);
            GameObject btnGo = btnT != null ? btnT.gameObject : new GameObject(name, typeof(RectTransform), typeof(Button), typeof(StickerButton));
            btnGo.transform.SetParent(parent, false);
            btnGo.SetActive(true);

            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            SetRect(btnRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

            // Hard drop shadow (Ink, 6px offset)
            Transform shadowT = btnGo.transform.Find("Shadow");
            GameObject shadowGo = shadowT != null ? shadowT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            shadowGo.transform.SetParent(btnGo.transform, false);
            RectTransform shadowRt = shadowGo.GetComponent<RectTransform>();
            SetRect(shadowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), size);
            Image shadowImg = shadowGo.GetComponent<Image>();
            shadowImg.sprite = StickerAssetFactory.GetButtonShadow();
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = ThemeColors.Ink;
            shadowImg.raycastTarget = false;

            // Face (White fill, 4px Ink border)
            Transform faceT = btnGo.transform.Find("Face");
            GameObject faceGo = faceT != null ? faceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.transform.SetParent(btnGo.transform, false);
            RectTransform faceRt = faceGo.GetComponent<RectTransform>();
            SetRect(faceRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image faceImg = faceGo.GetComponent<Image>();
            faceImg.sprite = StickerAssetFactory.GetButtonSecondary();
            faceImg.type = Image.Type.Sliced;
            faceImg.color = ThemeColors.White;
            faceImg.raycastTarget = true;

            // 40px Lilac circle icon on the left (Ink 3px border)
            Transform icoCircleT = faceGo.transform.Find("IconCircle");
            GameObject icoCircleGo = icoCircleT != null ? icoCircleT.gameObject : new GameObject("IconCircle", typeof(RectTransform), typeof(Image));
            icoCircleGo.transform.SetParent(faceGo.transform, false);
            RectTransform icoCircleRt = icoCircleGo.GetComponent<RectTransform>();
            SetRect(icoCircleRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(40f, 40f));
            Image icoCircleImg = icoCircleGo.GetComponent<Image>();
            icoCircleImg.sprite = StickerAssetFactory.GetCircle();
            icoCircleImg.color = ThemeColors.Lilac;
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
            icoCharText.color = ThemeColors.Ink;
            icoCharText.raycastTarget = false;

            // Label
            Transform lblT = faceGo.transform.Find("Label");
            GameObject lblGo = lblT != null ? lblT.gameObject : new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            lblGo.transform.SetParent(faceGo.transform, false);
            TMP_Text lbl = lblGo.GetComponent<TMP_Text>();
            SetRect(lbl.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(25f, 0f), Vector2.zero);
            lbl.text = label;
            lbl.fontSize = fontSize;
            lbl.fontStyle = FontStyles.Bold;
            lbl.alignment = TextAlignmentOptions.Center;
            lbl.color = ThemeColors.Ink;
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
            sticker.Configure(faceRt, shadowGo, faceImg, lbl, 6f, ThemeColors.White, ThemeColors.Ink);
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

            // Viewport - MUST use RectMask2D
            GameObject vpObj = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            vpObj.transform.SetParent(scrollGo.transform, false);
            SetFullScreen(vpObj.GetComponent<RectTransform>());
            RectTransform vpRect = vpObj.GetComponent<RectTransform>();

            // Content
            GameObject contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(vpObj.transform, false);
            RectTransform contentRect = contentGo.GetComponent<RectTransform>();
            contentRect.pivot = new Vector2(0f, 0.5f);
            contentRect.anchorMin = new Vector2(0f, 0.5f);
            contentRect.anchorMax = new Vector2(0f, 0.5f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(3800f, 1080f);

            scrollRect.viewport = vpRect;
            scrollRect.content = contentRect;

            // Anchors
            GameObject anchorsRoot = new GameObject("RoadAnchors", typeof(RectTransform));
            anchorsRoot.transform.SetParent(contentGo.transform, false);
            RectTransform arRoot = anchorsRoot.GetComponent<RectTransform>();
            SetRect(arRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3800f, 1080f));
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
            SetRect(roadRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3800f, 1080f));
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
            SetRect(nrRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3800f, 1080f));
            nrRoot.pivot = new Vector2(0f, 0.5f);

            List<LevelNode> nodeList = new List<LevelNode>();
            for (int i = 0; i < 10; i++)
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
            SetRect(flagRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[9] + new Vector2(75f, 25f), new Vector2(64f, 64f));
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
            }

            // Viewport sanitization: remove legacy Mask and 0-alpha Image, replace with RectMask2D
            Transform vpT = scrollObj.Find("Viewport");
            if (vpT != null)
            {
                Mask mask = vpT.GetComponent<Mask>();
                if (mask != null) UnityEngine.Object.Destroy(mask);

                Image img = vpT.GetComponent<Image>();
                if (img != null) UnityEngine.Object.Destroy(img);

                RectMask2D rmask = vpT.GetComponent<RectMask2D>();
                if (rmask == null) rmask = vpT.gameObject.AddComponent<RectMask2D>();
                rmask.enabled = true;

                SetFullScreen(vpT.GetComponent<RectTransform>());
            }

            // Content sanitization: ensure left-anchored (0, 0.5) and 3800 width
            Transform contentT = vpT != null ? vpT.Find("Content") : scrollObj.Find("Content");
            if (contentT != null)
            {
                RectTransform contentRt = contentT.GetComponent<RectTransform>();
                contentRt.pivot = new Vector2(0f, 0.5f);
                contentRt.anchorMin = new Vector2(0f, 0.5f);
                contentRt.anchorMax = new Vector2(0f, 0.5f);
                contentRt.anchoredPosition = Vector2.zero;
                contentRt.sizeDelta = new Vector2(3800f, 1080f);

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
                    arRt.sizeDelta = new Vector2(3800f, 1080f);

                    for (int i = 0; i < AnchorPositions.Length; i++)
                    {
                        Transform a = anchorsRoot.Find($"Anchor_Level_{i + 1}");
                        if (a != null)
                        {
                            RectTransform art = a.GetComponent<RectTransform>();
                            SetRect(art, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[i], new Vector2(20f, 20f));
                            art.pivot = new Vector2(0.5f, 0.5f);
                            anchorList.Add(art);
                        }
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
                    roadRt.sizeDelta = new Vector2(3800f, 1080f);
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
                    nrRt.sizeDelta = new Vector2(3800f, 1080f);

                    for (int i = 0; i < 10; i++)
                    {
                        int levelNum = i + 1;
                        Transform n = nodesRoot.Find($"LevelNode_{levelNum}");
                        if (n != null)
                        {
                            RectTransform nrt = n.GetComponent<RectTransform>();
                            SetRect(nrt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[i], new Vector2(86f, 86f));
                            nrt.pivot = new Vector2(0.5f, 0.5f);
                            RestyleNode(n, levelNum, LevelTitles[i], controller);
                        }
                    }
                }

                // Finish Flag
                Transform flagT = contentT.Find("CheckeredFinishFlag");
                if (flagT != null)
                {
                    RectTransform flagRt = flagT.GetComponent<RectTransform>();
                    SetRect(flagRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), AnchorPositions[9] + new Vector2(75f, 25f), new Vector2(64f, 64f));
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

            // 1. Panel Background: Solid Sun Yellow
            Image panelBg = panel.GetComponent<Image>();
            if (panelBg != null)
            {
                panelBg.sprite = null;
                panelBg.color = ThemeColors.SunYellow;
            }

            // 2. Title Treatment: "Level select" (64px bold Ink with 5px Lilac shadow)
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
            shadowTmp.color = ThemeColors.Lilac;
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
            faceTmp.color = ThemeColors.Ink;
            faceTmp.raycastTarget = false;

            Transform oldT = headerGo.transform.Find("Title");
            if (oldT != null && oldT != faceT && oldT != shadowT) oldT.gameObject.SetActive(false);
            Transform oldSub = headerGo.transform.Find("Subtitle");
            if (oldSub != null) oldSub.gameObject.SetActive(false);

            // 3. Top-Left Back Button: white pill, 56px tall, 4px border, 5px shadow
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
            bsImg.color = ThemeColors.Ink;
            bsImg.raycastTarget = false;

            // Face child
            Transform backFaceT = backGo.transform.Find("Face");
            GameObject backFaceGo = backFaceT != null ? backFaceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(Button));
            backFaceGo.transform.SetParent(backGo.transform, false);
            RectTransform bfr = backFaceGo.GetComponent<RectTransform>();
            SetRect(bfr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 56f));
            Image bfImg = backFaceGo.GetComponent<Image>();
            bfImg.sprite = StickerAssetFactory.GetPill();
            bfImg.color = ThemeColors.White;
            bfImg.raycastTarget = true;

            Transform backLblT = backFaceGo.transform.Find("Label");
            TMP_Text backLbl = backLblT != null ? backLblT.GetComponent<TMP_Text>() : new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            backLbl.transform.SetParent(backFaceGo.transform, false);
            SetFullScreen(backLbl.rectTransform);
            backLbl.text = "← Menu";
            backLbl.fontSize = 22;
            backLbl.fontStyle = FontStyles.Bold;
            backLbl.alignment = TextAlignmentOptions.Center;
            backLbl.color = ThemeColors.Ink;
            backLbl.raycastTarget = false;

            Button backBtn = backFaceGo.GetComponent<Button>();
            backBtn.transition = Selectable.Transition.None;
            backBtn.onClick.RemoveAllListeners();
            backBtn.onClick.AddListener(() => controller?.CloseLevelSelect());

            StickerButton backSticker = backFaceGo.GetComponent<StickerButton>() ?? backFaceGo.AddComponent<StickerButton>();
            backSticker.Configure(bsr, bfr, 5f);

            // Hide old non-sticker graphic on parent if present
            Image oldBackImg = backGo.GetComponent<Image>();
            if (oldBackImg != null) oldBackImg.enabled = false;
            Button oldBackBtn = backGo.GetComponent<Button>();
            if (oldBackBtn != null) oldBackBtn.enabled = false;

            // 4. Top-Right Star Counter Chip: white pill, 56px tall, 4px border, 5px shadow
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
            csImg.color = ThemeColors.Ink;
            csImg.raycastTarget = false;

            // Face
            Transform chipFaceT = chipGo.transform.Find("Face");
            GameObject chipFaceGo = chipFaceT != null ? chipFaceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            chipFaceGo.transform.SetParent(chipGo.transform, false);
            SetRect(chipFaceGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180f, 56f));
            Image cfImg = chipFaceGo.GetComponent<Image>();
            cfImg.sprite = StickerAssetFactory.GetPill();
            cfImg.color = ThemeColors.White;
            cfImg.raycastTarget = false;

            // Star icon inside chip face
            Transform starIconT = chipFaceGo.transform.Find("StarIcon");
            GameObject starIconGo = starIconT != null ? starIconT.gameObject : new GameObject("StarIcon", typeof(RectTransform), typeof(Image));
            starIconGo.transform.SetParent(chipFaceGo.transform, false);
            SetRect(starIconGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-46f, 0f), new Vector2(28f, 28f));
            Image starIconImg = starIconGo.GetComponent<Image>();
            starIconImg.sprite = MenuAssetProvider.GetStarFilled();
            starIconImg.color = ThemeColors.Amber;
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
            chipTmp.color = ThemeColors.Ink;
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
            sImg.color = ThemeColors.Ink;
            sImg.raycastTarget = false;

            // 2. Face (the 86px circular button)
            Transform faceT = nodeT.Find("Face");
            GameObject faceGo = faceT != null ? faceT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image));
            faceGo.transform.SetParent(nodeT, false);
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86f, 86f));
            Image fImg = faceGo.GetComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCircle();
            fImg.color = ThemeColors.Purple;
            fImg.raycastTarget = true;

            // If nodeT previously had Image, disable it to prevent double-draw
            Image oldNodeImg = nodeT.GetComponent<Image>();
            if (oldNodeImg != null) oldNodeImg.enabled = false;

            Button btn = nodeT.GetComponent<Button>();
            if (btn == null) btn = nodeT.gameObject.AddComponent<Button>();
            btn.targetGraphic = fImg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.RemoveAllListeners();
            int capturedNum = levelNum;
            btn.onClick.AddListener(() => controller?.PlayLevel(capturedNum));

            StickerButton sticker = nodeT.GetComponent<StickerButton>() ?? nodeT.gameObject.AddComponent<StickerButton>();
            sticker.Configure(sr, fr, 5f);

            // 3. Number Text (inside face)
            Transform numT = faceGo.transform.Find("NumberText") ?? nodeT.Find("NumberText");
            TMP_Text numTmp = numT != null ? numT.GetComponent<TMP_Text>() : new GameObject("NumberText", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            numTmp.transform.SetParent(faceGo.transform, false);
            SetFullScreen(numTmp.rectTransform);
            numTmp.text = levelNum.ToString();
            numTmp.alignment = TextAlignmentOptions.Center;
            numTmp.fontSize = 38;
            numTmp.fontStyle = FontStyles.Bold;
            numTmp.color = ThemeColors.White;
            numTmp.raycastTarget = false;

            // 4. Lock Overlay (inside face)
            Transform lockT = faceGo.transform.Find("LockOverlay") ?? nodeT.Find("LockOverlay");
            GameObject lockGo = lockT != null ? lockT.gameObject : new GameObject("LockOverlay", typeof(RectTransform), typeof(Image));
            lockGo.transform.SetParent(faceGo.transform, false);
            SetRect(lockGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 38f));
            Image lockImg = lockGo.GetComponent<Image>();
            lockImg.sprite = MenuAssetProvider.GetLockSprite();
            lockImg.color = ThemeColors.Ink;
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

            // 6. Next Tag ("NEXT" tag badge for Current level)
            Transform nextT = nodeT.Find("NextTag");
            GameObject nextGo = nextT != null ? nextT.gameObject : new GameObject("NextTag", typeof(RectTransform), typeof(Image));
            nextGo.transform.SetParent(nodeT, false);
            SetRect(nextGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(64f, 26f));
            Image nextImg = nextGo.GetComponent<Image>();
            nextImg.sprite = StickerAssetFactory.GetChip();
            nextImg.color = ThemeColors.Ink;
            nextImg.raycastTarget = false;
            Transform nextTxtT = nextGo.transform.Find("Text");
            TMP_Text nextTxt = nextTxtT != null ? nextTxtT.GetComponent<TMP_Text>() : new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            nextTxt.transform.SetParent(nextGo.transform, false);
            SetFullScreen(nextTxt.rectTransform);
            nextTxt.text = "NEXT";
            nextTxt.fontSize = 13;
            nextTxt.fontStyle = FontStyles.Bold;
            nextTxt.alignment = TextAlignmentOptions.Center;
            nextTxt.color = ThemeColors.SunYellow;
            nextTxt.raycastTarget = false;
            nextGo.SetActive(false);

            // 7. White Chip underneath the node (holding Level Name and 3 Stars)
            Transform chipT = nodeT.Find("WhiteChip");
            GameObject chipGo = chipT != null ? chipT.gameObject : new GameObject("WhiteChip", typeof(RectTransform), typeof(Image));
            chipGo.transform.SetParent(nodeT, false);
            SetRect(chipGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -68f), new Vector2(164f, 48f));
            Image chipImg = chipGo.GetComponent<Image>();
            chipImg.sprite = StickerAssetFactory.GetChip();
            chipImg.color = ThemeColors.White;
            chipImg.raycastTarget = false;

            // Title inside white chip
            Transform nameT = chipGo.transform.Find("NameLabel");
            TMP_Text nameTmp = nameT != null ? nameT.GetComponent<TMP_Text>() : new GameObject("NameLabel", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            nameTmp.transform.SetParent(chipGo.transform, false);
            SetRect(nameTmp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(154f, 20f));
            nameTmp.text = title;
            nameTmp.alignment = TextAlignmentOptions.Center;
            nameTmp.fontSize = 15;
            nameTmp.fontStyle = FontStyles.Bold;
            nameTmp.color = ThemeColors.Ink;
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
                starImg.color = ThemeColors.Amber;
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

            RectTransform leftRt = leftGo.GetComponent<RectTransform>();
            SetRect(leftRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(56f, 56f));
            leftRt.pivot = new Vector2(0.5f, 0.5f);
            leftGo.transform.SetAsLastSibling();

            // Shadow
            Transform lsT = leftGo.transform.Find("Shadow");
            GameObject lsGo = lsT != null ? lsT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            lsGo.transform.SetParent(leftGo.transform, false);
            RectTransform lsr = lsGo.GetComponent<RectTransform>();
            SetRect(lsr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(56f, 56f));
            Image lsImg = lsGo.GetComponent<Image>();
            lsImg.sprite = StickerAssetFactory.GetCircleShadow();
            lsImg.color = ThemeColors.Ink;
            lsImg.raycastTarget = false;

            // Face
            Transform lfT = leftGo.transform.Find("Face");
            GameObject lfGo = lfT != null ? lfT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(Button));
            lfGo.transform.SetParent(leftGo.transform, false);
            RectTransform lfr = lfGo.GetComponent<RectTransform>();
            SetRect(lfr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            Image lfImg = lfGo.GetComponent<Image>();
            lfImg.sprite = StickerAssetFactory.GetCircle();
            lfImg.color = ThemeColors.White;
            lfImg.raycastTarget = true;

            Transform liT = lfGo.transform.Find("Icon");
            TMP_Text leftTxt = liT != null ? liT.GetComponent<TMP_Text>() : new GameObject("Icon", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            leftTxt.transform.SetParent(lfGo.transform, false);
            SetFullScreen(leftTxt.rectTransform);
            leftTxt.text = "←";
            leftTxt.fontSize = 28;
            leftTxt.fontStyle = FontStyles.Bold;
            leftTxt.alignment = TextAlignmentOptions.Center;
            leftTxt.color = ThemeColors.Ink;
            leftTxt.raycastTarget = false;

            Button leftBtn = lfGo.GetComponent<Button>();
            leftBtn.transition = Selectable.Transition.None;
            leftBtn.onClick.RemoveAllListeners();
            leftBtn.onClick.AddListener(() => mapController?.OnLeftArrowClicked());

            StickerButton leftSticker = lfGo.GetComponent<StickerButton>() ?? lfGo.AddComponent<StickerButton>();
            leftSticker.Configure(lsr, lfr, 5f);

            // 2. Right Navigation Button
            Transform rightT = panel.Find("RightNavButton");
            GameObject rightGo = rightT != null ? rightT.gameObject : new GameObject("RightNavButton", typeof(RectTransform));
            rightGo.transform.SetParent(panel, false);

            RectTransform rightRt = rightGo.GetComponent<RectTransform>();
            SetRect(rightRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-56f, 0f), new Vector2(56f, 56f));
            rightRt.pivot = new Vector2(0.5f, 0.5f);
            rightGo.transform.SetAsLastSibling();

            // Shadow
            Transform rsT = rightGo.transform.Find("Shadow");
            GameObject rsGo = rsT != null ? rsT.gameObject : new GameObject("Shadow", typeof(RectTransform), typeof(Image));
            rsGo.transform.SetParent(rightGo.transform, false);
            RectTransform rsr = rsGo.GetComponent<RectTransform>();
            SetRect(rsr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(56f, 56f));
            Image rsImg = rsGo.GetComponent<Image>();
            rsImg.sprite = StickerAssetFactory.GetCircleShadow();
            rsImg.color = ThemeColors.Ink;
            rsImg.raycastTarget = false;

            // Face
            Transform rfT = rightGo.transform.Find("Face");
            GameObject rfGo = rfT != null ? rfT.gameObject : new GameObject("Face", typeof(RectTransform), typeof(Image), typeof(Button));
            rfGo.transform.SetParent(rightGo.transform, false);
            RectTransform rfr = rfGo.GetComponent<RectTransform>();
            SetRect(rfr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            Image rfImg = rfGo.GetComponent<Image>();
            rfImg.sprite = StickerAssetFactory.GetCircle();
            rfImg.color = ThemeColors.White;
            rfImg.raycastTarget = true;

            Transform riT = rfGo.transform.Find("Icon");
            TMP_Text rightTxt = riT != null ? riT.GetComponent<TMP_Text>() : new GameObject("Icon", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            rightTxt.transform.SetParent(rfGo.transform, false);
            SetFullScreen(rightTxt.rectTransform);
            rightTxt.text = "→";
            rightTxt.fontSize = 28;
            rightTxt.fontStyle = FontStyles.Bold;
            rightTxt.alignment = TextAlignmentOptions.Center;
            rightTxt.color = ThemeColors.Ink;
            rightTxt.raycastTarget = false;

            Button rightBtn = rfGo.GetComponent<Button>();
            rightBtn.transition = Selectable.Transition.None;
            rightBtn.onClick.RemoveAllListeners();
            rightBtn.onClick.AddListener(() => mapController?.OnRightArrowClicked());

            StickerButton rightSticker = rfGo.GetComponent<StickerButton>() ?? rfGo.AddComponent<StickerButton>();
            rightSticker.Configure(rsr, rfr, 5f);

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
        private static void UnblockRaycasts(Canvas canvas)
        {
            Button[] allButtons = canvas.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < allButtons.Length; i++)
            {
                Button btn = allButtons[i];
                if (btn.targetGraphic != null)
                {
                    btn.targetGraphic.raycastTarget = true;
                }

                Graphic rootGraphic = btn.GetComponent<Graphic>();
                if (rootGraphic != null)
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
