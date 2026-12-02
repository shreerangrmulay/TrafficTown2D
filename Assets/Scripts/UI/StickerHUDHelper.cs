using System;



using System.Collections.Generic;



using UnityEngine;



using UnityEngine.UI;



using TMPro;







namespace TrafficTown2D.UI



{



    /// <summary>



    /// Reusable factory and layout builder for in-level sticker HUDs and Modals across all levels (Day and Night).



    /// Enforces exact sticker visual language:



    /// - Top-left: Sun Yellow card with Purple pill badge, 28px title, checklist items with 3px border.



    /// - Top-right: Pause IconButton (56px white circle), SCORE card with SAFETY / VISIBILITY meter.



    /// - Bottom-center: KeyCap hints (40x40 white rounded squares, 3px border, 3px shadow).



    /// - Speech bubble toast: Purple pill with white text.



    /// - Speed limit sign: White circle, 6px Stop Red ring, 3px Ink border, 44px number.



    /// - Modals: 60% Ink backdrop dim, centered Sun Yellow card, stacked 420px buttons (84px primary, 68px secondary).



    /// </summary>



    public static class StickerHUDHelper



    {



        /// <summary>



        /// Enforces uniform reference resolution (1280x720, Match 0.5) on the canvas across ALL levels



        /// so all UI cards, text, and modals render at the exact same physical size everywhere.



        /// </summary>



        public static void NormalizeCanvasScaler(Transform root)



        {



            if (root == null) return;



            Canvas canvas = root.GetComponentInParent<Canvas>() ?? root.GetComponent<Canvas>() ?? root.GetComponentInChildren<Canvas>(true);



            if (canvas == null && root.root != null)



            {



                canvas = root.root.GetComponentInChildren<Canvas>(true);



            }



            if (canvas != null)



            {



                CanvasScaler scaler = canvas.GetComponent<CanvasScaler>() ?? canvas.gameObject.AddComponent<CanvasScaler>();



                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;



                scaler.referenceResolution = new Vector2(1280f, 720f);



                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;



                scaler.matchWidthOrHeight = 0.5f;



            }



        }



        private static TMP_FontAsset cachedFont;







        public static TMP_FontAsset GetFont()



        {



            if (cachedFont != null) return cachedFont;



            TMP_Text existing = UnityEngine.Object.FindAnyObjectByType<TMP_Text>();



            if (existing != null && existing.font != null) cachedFont = existing.font;



            return cachedFont;



        }







        #region Helpers







        public static void SetRect(RectTransform rt, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)



        {



            rt.anchorMin = min;



            rt.anchorMax = max;



            rt.anchoredPosition = pos;



            rt.sizeDelta = size;



        }







        public static void SetFullScreen(RectTransform rt)



        {



            rt.anchorMin = Vector2.zero;



            rt.anchorMax = Vector2.one;



            rt.offsetMin = Vector2.zero;



            rt.offsetMax = Vector2.zero;



        }







        public static GameObject FindOrCreate(Transform parent, string name)



        {



            Transform t = parent.Find(name);



            if (t != null) return t.gameObject;



            GameObject go = new GameObject(name, typeof(RectTransform));



            go.transform.SetParent(parent, false);



            return go;



        }







        #endregion







        #region Legacy HUD Suppression







        /// <summary>



        /// Recursively searches the canvas hierarchy and deactivates any legacy pre-baked HUD boxes



        /// (e.g. old dark navy ScoreCard, MissionCard, HUD, GameplayHUD) to ensure zero old boxes render.



        /// </summary>



        public static void HideLegacyHUD(Transform root)



        {



            if (root == null) return;



            NormalizeCanvasScaler(root);



            Canvas canvas = root.GetComponentInParent<Canvas>() ?? root.GetComponent<Canvas>() ?? root.GetComponentInChildren<Canvas>(true);



            Transform searchRoot = canvas != null ? canvas.transform : (root.root != null ? root.root : root);







            // Container objects (HUD, GameplayHUD) often host active UIControllers (e.g. Level3UIController, FeedbackBanner).



            // Keep them ACTIVE as GameObjects so coroutines can run, but disable any solid background Image directly on them.



            string[] containerNames = new string[] { "HUD", "GameplayHUD" };



            for (int c = 0; c < containerNames.Length; c++)



            {



                Transform container = searchRoot.Find(containerNames[c]);



                if (container != null)



                {



                    container.gameObject.SetActive(true);



                    Image cImg = container.GetComponent<Image>();



                    if (cImg != null) cImg.enabled = false;



                }



            }







            string[] legacyNames = new string[]



            {



                "ScoreCard",



                "ScoreCard_Shadow",



                "MissionCard",



                "SpeedometerCard",



                "NightStatusCard",



                "SafeActionsCard",



                "MistakesCard",



                "ScoreBox",



                "SafetyScoreBox",



                "FinalScoreBox",



                                "CompletionCard",



                "SpeedLimitSign",



                "SpeedLimit20Sign",



                "SpeedLimit30Sign",



                "TopRightCard",



                "NightHUD",



                "PauseBtn",



                "PauseButtonLegacy",



                "ControlsCard",



                "ControlsCard_Shadow"



            };







            Transform[] allChildren = searchRoot.GetComponentsInChildren<Transform>(true);



            for (int i = 0; i < allChildren.Length; i++)



            {



                Transform t = allChildren[i];



                if (t == null) continue;







                // Container objects must stay active for their attached scripts



                if (t.name == "HUD" || t.name == "GameplayHUD")



                {



                    t.gameObject.SetActive(true);



                    Image cImg = t.GetComponent<Image>();



                    if (cImg != null) cImg.enabled = false;



                    continue;



                }







                // Never touch any sticker components or their children



                Transform cur = t;



                bool isUnderSticker = false;



                while (cur != null && cur != searchRoot)



                {



                    if (cur.name.StartsWith("Sticker") || cur.name == "PauseButton" || cur.name == "KeyCapHintsRow" || cur.name.Contains("Distraction"))



                    {



                        isUnderSticker = true;



                        break;



                    }



                    cur = cur.parent;



                }



                if (isUnderSticker) continue;







                // Never deactivate components using new sticker theme colors (unless it is a known legacy box like old MissionCard)
                Image tImg = t.GetComponent<Image>();
                if (!string.Equals(t.name, "MissionCard", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(t.name, "ScoreCard", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(t.name, "ScoreCard_Shadow", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(t.name, "MissionCard_Shadow", StringComparison.OrdinalIgnoreCase))
                {
                    if (tImg != null && (tImg.color == ThemeColors.SunYellow || tImg.color == ThemeColors.Lilac || tImg.color == ThemeColors.Purple))
                        continue;
                }







                // Never deactivate an object that hosts an active UIController or Manager



                MonoBehaviour[] mbs = t.GetComponents<MonoBehaviour>();



                bool hasController = false;



                for (int m = 0; m < mbs.Length; m++)



                {



                    if (mbs[m] != null)



                    {



                        string typeName = mbs[m].GetType().Name;



                        if (typeName.EndsWith("UIController") || typeName.EndsWith("Manager") || typeName.EndsWith("Controller"))



                        {



                            hasController = true;



                            break;



                        }



                    }



                }



                if (hasController)



                {



                    t.gameObject.SetActive(true);



                    continue;



                }







                for (int k = 0; k < legacyNames.Length; k++)



                {



                    if (string.Equals(t.name, legacyNames[k], StringComparison.OrdinalIgnoreCase))



                    {



                        t.gameObject.SetActive(false);



                        DisableAllGraphics(t);



                        break;



                    }



                }



            }



        }







        private static void DisableAllGraphics(Transform root)



        {



            if (root == null) return;



            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);



            for (int i = 0; i < graphics.Length; i++)



            {



                if (graphics[i] != null) graphics[i].enabled = false;



            }



        }







        #endregion







        #region Top-Left Mission / Objective Card







        /// <summary>



        /// Creates or updates the standardized Top-Left Mission Card.



        /// </summary>



        public static RectTransform EnsureMissionCard(Transform parent, string pillText, string titleText, string[] objectives, bool[] checkedStates)

        {

            int[] statuses = null;

            if (checkedStates != null)

            {

                statuses = new int[checkedStates.Length];

                for (int i = 0; i < checkedStates.Length; i++)

                {

                    statuses[i] = checkedStates[i] ? 1 : 0;

                }

            }

            return EnsureMissionCard(parent, pillText, titleText, objectives, statuses);

        }



        public static RectTransform EnsureMissionCard(Transform parent, string pillText, string titleText, string[] objectives, bool?[] goalStates)

        {

            int[] statuses = null;

            if (goalStates != null)

            {

                statuses = new int[goalStates.Length];

                for (int i = 0; i < goalStates.Length; i++)

                {

                    if (!goalStates[i].HasValue) statuses[i] = 0;

                    else statuses[i] = goalStates[i].Value ? 1 : 2;

                }

            }

            return EnsureMissionCard(parent, pillText, titleText, objectives, statuses);

        }



        /// <summary>

        /// Creates or updates the standardized Top-Left Mission Card with white circle indicators.

        /// goalStatuses: 0 = Pending (empty circle), 1 = Completed (right tick mark), 2 = Failed (cross mark).

        /// </summary>

        public static RectTransform EnsureMissionCard(Transform parent, string pillText, string titleText, string[] objectives, int[] goalStatuses)

        {

            HideLegacyHUD(parent);



            if (string.IsNullOrEmpty(titleText))

            {

                titleText = "MISSION OBJECTIVES";

            }

            if (objectives == null || objectives.Length == 0 || string.IsNullOrEmpty(objectives[0]))

            {

                objectives = new string[] { "Follow road rules and navigate safely." };

                if (goalStatuses == null || goalStatuses.Length == 0) goalStatuses = new int[] { 0 };

            }



            float cardWidth = 440f;
            float cardHeight = 145f;
            TMP_FontAsset font = GetFont();



            GameObject cardRoot = FindOrCreate(parent, "StickerMissionCard");

            RectTransform cardRt = cardRoot.GetComponent<RectTransform>();

            SetRect(cardRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(25f, -25f), new Vector2(cardWidth, cardHeight));

            cardRt.pivot = new Vector2(0f, 1f);



            // 1. Card Shadow

            GameObject shadowGo = FindOrCreate(cardRoot.transform, "Shadow");

            RectTransform sr = shadowGo.GetComponent<RectTransform>();

            SetRect(sr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -6f), Vector2.zero);

            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();

            sImg.sprite = StickerAssetFactory.GetCardShadow();

            sImg.color = ThemeColors.Ink;

            sImg.type = Image.Type.Sliced;

            sImg.raycastTarget = false;

            shadowGo.transform.SetAsFirstSibling();



            // 2. Card Face (Sun Yellow #FFF01F)

            GameObject faceGo = FindOrCreate(cardRoot.transform, "Face");

            RectTransform fr = faceGo.GetComponent<RectTransform>();

            SetRect(fr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();

            fImg.sprite = StickerAssetFactory.GetCard();

            fImg.color = ThemeColors.SunYellow;

            fImg.type = Image.Type.Sliced;

            fImg.raycastTarget = true;



            // 3. Level/Mission Pill (Purple fill, white text)

            float pillWidth = Mathf.Max(100f, (pillText != null ? pillText.Length : 8) * 8.5f + 18f);

            GameObject pillGo = FindOrCreate(faceGo.transform, "Pill");

            RectTransform pr = pillGo.GetComponent<RectTransform>();

            SetRect(pr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -12f), new Vector2(pillWidth, 22f));

            pr.pivot = new Vector2(0f, 1f);

            Image pImg = pillGo.GetComponent<Image>() ?? pillGo.AddComponent<Image>();

            pImg.sprite = StickerAssetFactory.GetPill();

            pImg.color = ThemeColors.Purple;

            pImg.type = Image.Type.Sliced;

            pImg.raycastTarget = false;



            TMP_Text pillTmp = pillGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            pillTmp.transform.SetParent(pillGo.transform, false);
            SetFullScreen(pillTmp.rectTransform);
            if (font != null) pillTmp.font = font;
            pillTmp.text = pillText != null ? pillText.ToUpper() : "";

            pillTmp.fontSize = 11.5f;

            pillTmp.fontStyle = FontStyles.Bold;

            pillTmp.alignment = TextAlignmentOptions.Center;

            pillTmp.color = ThemeColors.White;

            pillTmp.raycastTarget = false;



            // 4. Title (16px Fredoka, Ink text)

            GameObject titleGo = FindOrCreate(faceGo.transform, "Title");
            RectTransform tr = titleGo.GetComponent<RectTransform>();
            SetRect(tr, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -38f), new Vector2(-28f, 22f));
            tr.pivot = new Vector2(0f, 1f);
            tr.offsetMin = new Vector2(14f, tr.offsetMin.y);
            tr.offsetMax = new Vector2(-14f, tr.offsetMax.y);
            TMP_Text titleTmp = titleGo.GetComponent<TMP_Text>() ?? titleGo.AddComponent<TextMeshProUGUI>();
            if (font != null) titleTmp.font = font;
            titleTmp.text = titleText;
            titleTmp.fontSize = 16f;
            titleTmp.fontSizeMin = 13f;
            titleTmp.fontSizeMax = 16f;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Left;
            titleTmp.color = ThemeColors.Ink;
            titleTmp.enableWordWrapping = true;
            titleTmp.overflowMode = TextOverflowModes.Overflow;
            titleTmp.raycastTarget = false;



            // 5. Checklist Container (Top-anchored beneath Title)

            GameObject listGo = FindOrCreate(faceGo.transform, "ObjectivesList");

            RectTransform lr = listGo.GetComponent<RectTransform>();

            SetRect(lr, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -64f), new Vector2(-28f, 70f));

            lr.pivot = new Vector2(0f, 1f);



            int count = (objectives != null && objectives.Length > 0) ? objectives.Length : 0;
            if (count > 0)
            {
                if (count == 1)
                {
                    // Single objective: allow wrapping into 2-3 lines
                    int status = (goalStatuses != null && goalStatuses.Length > 0) ? goalStatuses[0] : 0;
                    GameObject itemGo = FindOrCreate(listGo.transform, "Objective_0");
                    itemGo.SetActive(true);
                    RectTransform ir = itemGo.GetComponent<RectTransform>();
                    SetRect(ir, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                    ir.pivot = new Vector2(0f, 1f);

                    // White circle with dark outline
                    GameObject boxGo = FindOrCreate(itemGo.transform, "Box");
                    RectTransform br = boxGo.GetComponent<RectTransform>();
                    SetRect(br, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(20f, 20f));
                    br.pivot = new Vector2(0.5f, 0.5f);
                    Image bImg = boxGo.GetComponent<Image>() ?? boxGo.AddComponent<Image>();
                    bImg.sprite = StickerAssetFactory.GetCircle();
                    bImg.color = Color.white;
                    bImg.type = Image.Type.Simple;
                    bImg.raycastTarget = false;

                    // Procedural Icon inside the white circle: Tick (green) or Cross (red)
                    GameObject markGo = FindOrCreate(boxGo.transform, "Mark");
                    RectTransform mr = markGo.GetComponent<RectTransform>();
                    SetRect(mr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));
                    mr.pivot = new Vector2(0.5f, 0.5f);
                    Image markImg = markGo.GetComponent<Image>() ?? markGo.AddComponent<Image>();
                    markImg.raycastTarget = false;

                    TMP_Text checkTmp = boxGo.GetComponentInChildren<TMP_Text>();
                    if (checkTmp != null) checkTmp.text = "";

                    if (status == 1)
                    {
                        // Completed: Right tick mark in green
                        markImg.gameObject.SetActive(true);
                        markImg.sprite = StickerAssetFactory.GetCheckIcon();
                        markImg.color = ThemeColors.GoGreen;
                    }
                    else if (status == 2)
                    {
                        // Failed / Not completed: Cross mark in red
                        markImg.gameObject.SetActive(true);
                        markImg.sprite = StickerAssetFactory.GetCrossIcon();
                        markImg.color = ThemeColors.StopRed;
                    }
                    else
                    {
                        // Pending / Active: empty white circle
                        markImg.gameObject.SetActive(false);
                    }

                    GameObject textGo = FindOrCreate(itemGo.transform, "Label");
                    RectTransform txtRt = textGo.GetComponent<RectTransform>();
                    txtRt.anchorMin = new Vector2(0f, 0f);
                    txtRt.anchorMax = new Vector2(1f, 1f);
                    txtRt.pivot = new Vector2(0f, 1f);
                    // 32px left margin completely clears the 20px circle (X=0..20); -12px right margin stays within card
                    txtRt.offsetMin = new Vector2(32f, 0f);
                    txtRt.offsetMax = new Vector2(-12f, 0f);
                    TMP_Text txtTmp = textGo.GetComponent<TMP_Text>() ?? textGo.AddComponent<TextMeshProUGUI>();
                    if (font != null) txtTmp.font = font;
                    txtTmp.text = objectives[0];
                    txtTmp.fontSize = 11.5f;
                    txtTmp.lineSpacing = 1.1f;
                    txtTmp.margin = Vector4.zero;
                    txtTmp.enableWordWrapping = true;
                    txtTmp.overflowMode = TextOverflowModes.Truncate;
                    txtTmp.fontStyle = FontStyles.Normal;
                    txtTmp.alignment = TextAlignmentOptions.TopLeft;
                    txtTmp.color = ThemeColors.Ink;
                    txtTmp.raycastTarget = false;
                }
                else
                {
                    // 2 to 4 objectives: compact stacked rows
                    float itemHeight = count == 2 ? 26f : (count == 3 ? 21f : 17f);
                    float stepY = count == 2 ? -32f : (count == 3 ? -23f : -18f);
                    float boxSize = count <= 2 ? 18f : (count == 3 ? 16f : 14f);
                    float fontSize = count == 2 ? 12.5f : (count == 3 ? 11.5f : 10.5f);

                    for (int i = 0; i < count; i++)
                    {
                        int status = (goalStatuses != null && i < goalStatuses.Length) ? goalStatuses[i] : 0;
                        GameObject itemGo = FindOrCreate(listGo.transform, $"Objective_{i}");
                        itemGo.SetActive(true);
                        RectTransform ir = itemGo.GetComponent<RectTransform>();
                        SetRect(ir, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, i * stepY), new Vector2(0f, itemHeight));
                        ir.pivot = new Vector2(0f, 1f);

                        // White circle with dark outline
                        GameObject boxGo = FindOrCreate(itemGo.transform, "Box");
                        RectTransform br = boxGo.GetComponent<RectTransform>();
                        SetRect(br, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(boxSize * 0.5f, 0f), new Vector2(boxSize, boxSize));
                        br.pivot = new Vector2(0.5f, 0.5f);
                        Image bImg = boxGo.GetComponent<Image>() ?? boxGo.AddComponent<Image>();
                        bImg.sprite = StickerAssetFactory.GetCircle();
                        bImg.color = Color.white;
                        bImg.type = Image.Type.Simple;
                        bImg.raycastTarget = false;

                        // Procedural Icon inside white circle
                        GameObject markGo = FindOrCreate(boxGo.transform, "Mark");
                        RectTransform mr = markGo.GetComponent<RectTransform>();
                        SetRect(mr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(boxSize * 0.85f, boxSize * 0.85f));
                        mr.pivot = new Vector2(0.5f, 0.5f);
                        Image markImg = markGo.GetComponent<Image>() ?? markGo.AddComponent<Image>();
                        markImg.raycastTarget = false;

                        TMP_Text checkTmp = boxGo.GetComponentInChildren<TMP_Text>();
                        if (checkTmp != null) checkTmp.text = "";

                        if (status == 1)
                        {
                            markImg.gameObject.SetActive(true);
                            markImg.sprite = StickerAssetFactory.GetCheckIcon();
                            markImg.color = ThemeColors.GoGreen;
                        }
                        else if (status == 2)
                        {
                            markImg.gameObject.SetActive(true);
                            markImg.sprite = StickerAssetFactory.GetCrossIcon();
                            markImg.color = ThemeColors.StopRed;
                        }
                        else
                        {
                            markImg.gameObject.SetActive(false);
                        }

                        GameObject textGo = FindOrCreate(itemGo.transform, "Label");
                        RectTransform txtRt = textGo.GetComponent<RectTransform>();
                        txtRt.anchorMin = new Vector2(0f, 0f);
                        txtRt.anchorMax = new Vector2(1f, 1f);
                        txtRt.pivot = new Vector2(0f, 0.5f);
                        txtRt.offsetMin = new Vector2(boxSize + 12f, 0f);
                        txtRt.offsetMax = new Vector2(-12f, 0f);
                        TMP_Text txtTmp = textGo.GetComponent<TMP_Text>() ?? textGo.AddComponent<TextMeshProUGUI>();
                        if (font != null) txtTmp.font = font;
                        txtTmp.text = objectives[i];
                        txtTmp.fontSize = fontSize;
                        txtTmp.fontStyle = FontStyles.Normal;
                        txtTmp.margin = Vector4.zero;
                        txtTmp.enableWordWrapping = true;
                        txtTmp.overflowMode = TextOverflowModes.Truncate;
                        txtTmp.alignment = TextAlignmentOptions.MidlineLeft;
                        txtTmp.color = ThemeColors.Ink;
                        txtTmp.raycastTarget = false;
                    }
                }

                // Deactivate any extra objective items from previous calls
                for (int k = count; ; k++)
                {
                    Transform extra = listGo.transform.Find($"Objective_{k}");
                    if (extra == null) break;
                    extra.gameObject.SetActive(false);
                }
            }

            return cardRt;
        }



        #endregion



        #region Top-Right Score & Safety Card



        public static RectTransform EnsureScoreAndMeterCard(Transform parent, int score, float meterFill01, bool isNightVisibility = false)



        {



            HideLegacyHUD(parent);







            GameObject cardRoot = FindOrCreate(parent, "StickerScoreCard");



            RectTransform cardRt = cardRoot.GetComponent<RectTransform>();



            SetRect(cardRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-85f, -25f), new Vector2(200f, 105f));



            cardRt.pivot = new Vector2(1f, 1f);







            // 1. Shadow



            GameObject shadowGo = FindOrCreate(cardRoot.transform, "Shadow");



            RectTransform sr = shadowGo.GetComponent<RectTransform>();



            SetRect(sr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -6f), Vector2.zero);



            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();



            sImg.sprite = StickerAssetFactory.GetCardShadow();



            sImg.color = ThemeColors.Ink;



            sImg.type = Image.Type.Sliced;



            sImg.raycastTarget = false;



            shadowGo.transform.SetAsFirstSibling();







            // 2. Face (Sun Yellow)



            GameObject faceGo = FindOrCreate(cardRoot.transform, "Face");



            RectTransform fr = faceGo.GetComponent<RectTransform>();



            SetRect(fr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);



            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();



            fImg.sprite = StickerAssetFactory.GetCard();



            fImg.color = ThemeColors.SunYellow;



            fImg.type = Image.Type.Sliced;



            fImg.raycastTarget = true;







            // 3. SCORE label ("SCORE" 11px, uppercase, +1.5 letter spacing)



            GameObject scoreLabelGo = FindOrCreate(faceGo.transform, "ScoreLabel");



            RectTransform slr = scoreLabelGo.GetComponent<RectTransform>();



            SetRect(slr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(180f, 14f));



            TMP_Text slTmp = scoreLabelGo.GetComponent<TMP_Text>() ?? scoreLabelGo.AddComponent<TextMeshProUGUI>();



            slTmp.text = "SCORE";



            slTmp.fontSize = 11f;



            slTmp.characterSpacing = 1.5f;



            slTmp.fontStyle = FontStyles.Bold;



            slTmp.alignment = TextAlignmentOptions.Center;



            slTmp.color = ThemeColors.Ink;



            slTmp.raycastTarget = false;







            // 4. Score Value (26px bold number, perfectly spaced between label and meter)



            GameObject scoreValGo = FindOrCreate(faceGo.transform, "ScoreValue");



            RectTransform svr = scoreValGo.GetComponent<RectTransform>();



            SetRect(svr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(180f, 30f));



            TMP_Text svTmp = scoreValGo.GetComponent<TMP_Text>() ?? scoreValGo.AddComponent<TextMeshProUGUI>();



            svTmp.text = score.ToString();



            svTmp.fontSize = 26f;



            svTmp.fontStyle = FontStyles.Bold;



            svTmp.alignment = TextAlignmentOptions.Center;



            svTmp.color = ThemeColors.Ink;



            svTmp.raycastTarget = false;







            // 5. Safety or Visibility Meter Bar (14px tall, centered with 20px padding from bottom border)



            GameObject meterGo = FindOrCreate(faceGo.transform, "MeterBar");



            RectTransform mr = meterGo.GetComponent<RectTransform>();



            SetRect(mr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(160f, 14f));



            Image mTrackImg = meterGo.GetComponent<Image>() ?? meterGo.AddComponent<Image>();



            mTrackImg.sprite = StickerAssetFactory.GetProgressTrack();



            mTrackImg.color = ThemeColors.White;



            mTrackImg.type = Image.Type.Sliced;



            mTrackImg.raycastTarget = false;







            // Fill



            GameObject fillGo = FindOrCreate(meterGo.transform, "Fill");



            RectTransform fillRt = fillGo.GetComponent<RectTransform>();



            float clampedFill = Mathf.Clamp01(meterFill01);



            SetRect(fillRt, new Vector2(0f, 0f), new Vector2(clampedFill, 1f), Vector2.zero, Vector2.zero);



            fillRt.pivot = new Vector2(0f, 0.5f);



            Image fillImg = fillGo.GetComponent<Image>() ?? fillGo.AddComponent<Image>();



            fillImg.sprite = StickerAssetFactory.GetProgressFill();



            fillImg.color = isNightVisibility ? ThemeColors.Amber : ThemeColors.GoGreen;



            fillImg.type = Image.Type.Sliced;



            fillImg.raycastTarget = false;            return cardRt;



        }







        #endregion







        #region Pause Button







        /// <summary>



        /// Creates or updates the standardized Top-Right 56px Pause IconButton.



        /// </summary>



        public static Button EnsurePauseButton(Transform parent, Action onClick)



        {



            GameObject pauseRoot = FindOrCreate(parent, "PauseButton");



            RectTransform pr = pauseRoot.GetComponent<RectTransform>();



            SetRect(pr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-25f, -25f), new Vector2(48f, 48f));



            pr.pivot = new Vector2(1f, 1f);







            // Shadow



            GameObject shadowGo = FindOrCreate(pauseRoot.transform, "Shadow");



            RectTransform sr = shadowGo.GetComponent<RectTransform>();



            SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(48f, 48f));



            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();



            sImg.sprite = StickerAssetFactory.GetCircleShadow();



            sImg.color = ThemeColors.Ink;



            sImg.raycastTarget = false;



            shadowGo.transform.SetAsFirstSibling();







            // Face



            GameObject faceGo = FindOrCreate(pauseRoot.transform, "Face");



            RectTransform fr = faceGo.GetComponent<RectTransform>();



            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));



            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();



            fImg.sprite = StickerAssetFactory.GetCircle();



            fImg.color = ThemeColors.White;



            fImg.raycastTarget = true;







            // Icon "❚❚"



            GameObject iconGo = FindOrCreate(faceGo.transform, "Icon");



            TMP_Text iconTmp = iconGo.GetComponent<TMP_Text>() ?? iconGo.AddComponent<TextMeshProUGUI>();



            SetFullScreen(iconTmp.rectTransform);



            iconTmp.text = "❚❚";



            iconTmp.fontSize = 18;



            iconTmp.fontStyle = FontStyles.Bold;



            iconTmp.alignment = TextAlignmentOptions.Center;



            iconTmp.color = ThemeColors.Ink;



            iconTmp.raycastTarget = false;







            Button btn = faceGo.GetComponent<Button>() ?? faceGo.AddComponent<Button>();

            btn.transition = Selectable.Transition.None;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            btn.onClick.RemoveAllListeners();

            if (onClick != null) btn.onClick.AddListener(() => {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });







            StickerButton sticker = faceGo.GetComponent<StickerButton>() ?? faceGo.AddComponent<StickerButton>();



            sticker.Configure(sr, fr, 5f);            return btn;



        }







        #endregion







        #region Bottom-Center KeyCap Hints







        /// <summary>



        /// Creates or updates standardized Bottom-Center KeyCap hints with dynamic sizing and zero text wrapping.



        /// </summary>



        public static void EnsureKeyCapHints(Transform parent, (string key, string label)[] hints)



        {



            if (hints == null || hints.Length == 0) return;







            GameObject container = FindOrCreate(parent, "KeyCapHintsRow");



            RectTransform cr = container.GetComponent<RectTransform>();



            SetRect(cr, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 35f), new Vector2(850f, 48f));



            cr.pivot = new Vector2(0.5f, 0.5f);







            HorizontalLayoutGroup hlg = container.GetComponent<HorizontalLayoutGroup>() ?? container.AddComponent<HorizontalLayoutGroup>();



            hlg.childAlignment = TextAnchor.MiddleCenter;



            hlg.spacing = 28f;



            hlg.childControlWidth = false;



            hlg.childControlHeight = false;



            hlg.childForceExpandWidth = false;



            hlg.childForceExpandHeight = false;







            for (int i = 0; i < hints.Length; i++)



            {



                var h = hints[i];



                string trimmedKey = h.key != null ? h.key.Trim() : "";







                // Generous keycap width calculation:



                // "SPACE" -> 88px wide spacebar keycap



                // "← / →" or "A / D" or "W / S" -> 74px wide combo keycap



                // Single letter ("W", "H") -> 44px standard square keycap



                float capWidth = 44f;



                if (trimmedKey.Length >= 5 || trimmedKey.ToUpper().Contains("SPACE"))



                {



                    capWidth = 88f;



                }



                else if (trimmedKey.Length >= 3 || trimmedKey.Contains("/"))



                {



                    capWidth = 74f;



                }







                float labelLeft = capWidth + 10f;



                float labelWidth = Mathf.Max(60f, (h.label != null ? h.label.Length : 4) * 11.5f + 16f);



                float itemWidth = labelLeft + labelWidth;







                GameObject itemGo = FindOrCreate(container.transform, $"Hint_{i}");



                RectTransform ir = itemGo.GetComponent<RectTransform>();



                ir.sizeDelta = new Vector2(itemWidth, 44f);







                // KeyCap container



                GameObject capGo = FindOrCreate(itemGo.transform, "KeyCap");



                RectTransform capRt = capGo.GetComponent<RectTransform>();



                SetRect(capRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(capWidth, 42f));



                capRt.pivot = new Vector2(0f, 0.5f);







                // Shadow



                GameObject capShadow = FindOrCreate(capGo.transform, "Shadow");



                RectTransform csr = capShadow.GetComponent<RectTransform>();



                SetRect(csr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -3f), Vector2.zero);



                csr.pivot = new Vector2(0.5f, 0.5f);



                Image csImg = capShadow.GetComponent<Image>() ?? capShadow.AddComponent<Image>();



                csImg.sprite = StickerAssetFactory.GetKeyCapShadow();



                csImg.color = ThemeColors.Ink;



                csImg.type = Image.Type.Sliced;



                csImg.raycastTarget = false;



                capShadow.transform.SetAsFirstSibling();







                // Face



                GameObject capFace = FindOrCreate(capGo.transform, "Face");



                RectTransform cfr = capFace.GetComponent<RectTransform>();



                SetRect(cfr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);



                cfr.pivot = new Vector2(0.5f, 0.5f);



                Image cfImg = capFace.GetComponent<Image>() ?? faceGoComponent(capFace);



                cfImg.sprite = StickerAssetFactory.GetKeyCap();



                cfImg.color = ThemeColors.White;



                cfImg.type = Image.Type.Sliced;



                cfImg.raycastTarget = false;







                TMP_Text capTmp = capFace.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



                capTmp.transform.SetParent(capFace.transform, false);



                SetFullScreen(capTmp.rectTransform);



                capTmp.enableWordWrapping = false;



                capTmp.overflowMode = TextOverflowModes.Ellipsis;



                capTmp.text = trimmedKey;



                capTmp.fontSize = (trimmedKey.Length >= 5) ? 14f : 15.5f;



                capTmp.fontStyle = FontStyles.Bold;



                capTmp.alignment = TextAlignmentOptions.Center;



                capTmp.color = ThemeColors.Ink;



                capTmp.raycastTarget = false;







                // Label



                GameObject labelGo = FindOrCreate(itemGo.transform, "Label");



                RectTransform lr = labelGo.GetComponent<RectTransform>();



                SetRect(lr, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(labelLeft, 0f), new Vector2(labelWidth, 32f));



                lr.pivot = new Vector2(0f, 0.5f);



                TMP_Text lTmp = labelGo.GetComponent<TMP_Text>() ?? labelGo.AddComponent<TextMeshProUGUI>();



                lTmp.enableWordWrapping = false;



                lTmp.overflowMode = TextOverflowModes.Ellipsis;



                lTmp.text = h.label;



                lTmp.fontSize = 15;



                lTmp.fontStyle = FontStyles.Bold;



                lTmp.alignment = TextAlignmentOptions.MidlineLeft;



                lTmp.color = ThemeColors.Ink;



                lTmp.raycastTarget = false;



            }







            // Deactivate any extra hint items from previous calls



            for (int k = hints.Length; ; k++)



            {



                Transform extra = container.transform.Find($"Hint_{k}");



                if (extra == null) break;



                extra.gameObject.SetActive(false);



            }



        }







        private static Image faceGoComponent(GameObject go) => go.GetComponent<Image>() ?? go.AddComponent<Image>();







        #endregion







        #region Speech Bubble / Toast







        /// <summary>



        /// Creates or updates a floating speech bubble toast near the player.



        /// </summary>



        public static GameObject EnsureSpeechBubble(Transform parent, string message, Vector2 screenPos)



        {



            GameObject bubbleGo = FindOrCreate(parent, "StickerSpeechBubble");



            RectTransform br = bubbleGo.GetComponent<RectTransform>();



            SetRect(br, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), screenPos, new Vector2(240f, 60f));



            br.pivot = new Vector2(0.5f, 0f);







            Image bImg = bubbleGo.GetComponent<Image>() ?? bubbleGo.AddComponent<Image>();



            bImg.sprite = StickerAssetFactory.GetSpeechBubble();



            bImg.color = ThemeColors.Purple;



            bImg.type = Image.Type.Sliced;



            bImg.raycastTarget = false;







            TMP_Text msgTmp = bubbleGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



            msgTmp.transform.SetParent(bubbleGo.transform, false);



            SetRect(msgTmp.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 12f), new Vector2(-24f, -20f));



            msgTmp.text = message;



            msgTmp.fontSize = 15;



            msgTmp.fontStyle = FontStyles.Bold;



            msgTmp.alignment = TextAlignmentOptions.Center;



            msgTmp.color = ThemeColors.White;



            msgTmp.raycastTarget = false;







            return bubbleGo;



        }







        #endregion







        #region Round Sign (Speed Limit 30)







        /// <summary>



        /// Creates or updates the bottom-right speed limit round sign.



        /// </summary>



        public static GameObject EnsureSpeedLimitSign(Transform parent, int speedLimit)



        {



            GameObject signGo = FindOrCreate(parent, "SpeedLimitSign");



            RectTransform sr = signGo.GetComponent<RectTransform>();



            SetRect(sr, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-80f, 80f), new Vector2(90f, 90f));



            sr.pivot = new Vector2(0.5f, 0.5f);







            Image sImg = signGo.GetComponent<Image>() ?? signGo.AddComponent<Image>();



            sImg.sprite = StickerAssetFactory.GetSpeedLimitSign();



            sImg.color = Color.white;



            sImg.raycastTarget = false;







            TMP_Text numTmp = signGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Number", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



            numTmp.transform.SetParent(signGo.transform, false);



            SetFullScreen(numTmp.rectTransform);



            numTmp.text = speedLimit.ToString();



            numTmp.fontSize = 44;



            numTmp.fontStyle = FontStyles.Bold;



            numTmp.alignment = TextAlignmentOptions.Center;



            numTmp.color = ThemeColors.Ink;



            numTmp.raycastTarget = false;







            return signGo;



        }







        #endregion







        #region Bottom-Right Speedometer Card







        /// <summary>



        /// Creates or updates the bottom-right speedometer card with speed number, "km/h", and round speed limit sign.



        /// </summary>



        public static RectTransform EnsureSpeedometerCard(Transform parent, int speed, int speedLimit)



        {



            GameObject cardRoot = FindOrCreate(parent, "StickerSpeedometerCard");



            RectTransform cardRt = cardRoot.GetComponent<RectTransform>();



            SetRect(cardRt, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-25f, 25f), new Vector2(200f, 105f));



            cardRt.pivot = new Vector2(1f, 0f);







            // Shadow



            GameObject shadowGo = FindOrCreate(cardRoot.transform, "Shadow");



            RectTransform sr = shadowGo.GetComponent<RectTransform>();



            SetRect(sr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -6f), Vector2.zero);



            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();



            sImg.sprite = StickerAssetFactory.GetCardShadow();



            sImg.color = ThemeColors.Ink;



            sImg.type = Image.Type.Sliced;



            sImg.raycastTarget = false;



            shadowGo.transform.SetAsFirstSibling();







            // Face (Sun Yellow)



            GameObject faceGo = FindOrCreate(cardRoot.transform, "Face");



            RectTransform fr = faceGo.GetComponent<RectTransform>();



            SetRect(fr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);



            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();



            fImg.sprite = StickerAssetFactory.GetCard();



            fImg.color = ThemeColors.SunYellow;



            fImg.type = Image.Type.Sliced;



            fImg.raycastTarget = false;







            bool hasLimit = speedLimit > 0;







            // Speed number



            GameObject speedNumGo = FindOrCreate(faceGo.transform, "SpeedNumber");



            RectTransform snRt = speedNumGo.GetComponent<RectTransform>();



            Vector2 numPos = hasLimit ? new Vector2(46f, 10f) : new Vector2(0f, 10f);



            Vector2 numAnchor = hasLimit ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f);



            SetRect(snRt, numAnchor, numAnchor, numPos, new Vector2(80f, 38f));



            TMP_Text snTmp = speedNumGo.GetComponent<TMP_Text>() ?? speedNumGo.AddComponent<TextMeshProUGUI>();



            snTmp.text = speed.ToString();



            snTmp.fontSize = 38;



            snTmp.fontStyle = FontStyles.Bold;



            snTmp.alignment = TextAlignmentOptions.Center;



            snTmp.color = (hasLimit && speed > speedLimit) ? ThemeColors.StopRed : ThemeColors.Ink;



            snTmp.raycastTarget = false;







            // "km/h" label



            GameObject unitGo = FindOrCreate(faceGo.transform, "UnitLabel");



            RectTransform uRt = unitGo.GetComponent<RectTransform>();



            Vector2 unitPos = hasLimit ? new Vector2(46f, -18f) : new Vector2(0f, -18f);



            Vector2 unitAnchor = hasLimit ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0.5f);



            SetRect(uRt, unitAnchor, unitAnchor, unitPos, new Vector2(80f, 18f));



            TMP_Text uTmp = unitGo.GetComponent<TMP_Text>() ?? unitGo.AddComponent<TextMeshProUGUI>();



            uTmp.text = "km/h";



            uTmp.fontSize = 13;



            uTmp.fontStyle = FontStyles.Bold;



            uTmp.alignment = TextAlignmentOptions.Center;



            uTmp.color = ThemeColors.Ink;



            uTmp.raycastTarget = false;







            // Speed limit round sign on the right



            GameObject signGo = FindOrCreate(faceGo.transform, "SpeedLimitSign");



            signGo.SetActive(hasLimit);



            if (hasLimit)



            {



                RectTransform signRt = signGo.GetComponent<RectTransform>();



                SetRect(signRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(56f, 56f));



                Image signImg = signGo.GetComponent<Image>() ?? signGo.AddComponent<Image>();



                signImg.sprite = StickerAssetFactory.GetSpeedLimitSign();



                signImg.color = Color.white;



                signImg.raycastTarget = false;







                TMP_Text signNum = signGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Number", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



                signNum.transform.SetParent(signGo.transform, false);



                SetFullScreen(signNum.rectTransform);



                signNum.text = speedLimit.ToString();



                signNum.fontSize = 24;



                signNum.fontStyle = FontStyles.Bold;



                signNum.alignment = TextAlignmentOptions.Center;



                signNum.color = ThemeColors.Ink;



                signNum.raycastTarget = false;



            }            return cardRt;



        }







        #endregion







        #region Bottom-Left Night Status Card







        /// <summary>



        /// Creates or updates the bottom-left night status card (Lights toggle badge + VISIBILITY meter).



        /// </summary>



        public static RectTransform EnsureNightStatusCard(Transform parent, bool lightsOn, float visibility01)



        {



            GameObject cardRoot = FindOrCreate(parent, "StickerNightStatusCard");



            RectTransform cardRt = cardRoot.GetComponent<RectTransform>();



            SetRect(cardRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(25f, 25f), new Vector2(200f, 105f));



            cardRt.pivot = new Vector2(0f, 0f);







            // Shadow



            GameObject shadowGo = FindOrCreate(cardRoot.transform, "Shadow");



            RectTransform sr = shadowGo.GetComponent<RectTransform>();



            SetRect(sr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -6f), Vector2.zero);



            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();



            sImg.sprite = StickerAssetFactory.GetCardShadow();



            sImg.color = ThemeColors.Ink;



            sImg.type = Image.Type.Sliced;



            sImg.raycastTarget = false;



            shadowGo.transform.SetAsFirstSibling();







            // Face (Sun Yellow)



            GameObject faceGo = FindOrCreate(cardRoot.transform, "Face");



            RectTransform fr = faceGo.GetComponent<RectTransform>();



            SetRect(fr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);



            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();



            fImg.sprite = StickerAssetFactory.GetCard();



            fImg.color = ThemeColors.SunYellow;



            fImg.type = Image.Type.Sliced;



            fImg.raycastTarget = false;







            // Lights Toggle Badge: [LIGHTS OFF] / [LIGHTS ON] (centered at Y = -24f, 12px safe margin inside top border)



            GameObject badgeGo = FindOrCreate(faceGo.transform, "LightsBadge");



            RectTransform br = badgeGo.GetComponent<RectTransform>();



            SetRect(br, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-16f, -24f), new Vector2(124f, 24f));



            Image bImg = badgeGo.GetComponent<Image>() ?? badgeGo.AddComponent<Image>();



            bImg.sprite = StickerAssetFactory.GetPill();



            bImg.color = lightsOn ? ThemeColors.GoGreen : ThemeColors.StopRed;



            bImg.type = Image.Type.Sliced;



            bImg.raycastTarget = false;







            TMP_Text bTmp = badgeGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



            bTmp.transform.SetParent(badgeGo.transform, false);



            SetFullScreen(bTmp.rectTransform);



            bTmp.text = lightsOn ? "LIGHTS ON" : "LIGHTS OFF";



            bTmp.fontSize = 11;



            bTmp.fontStyle = FontStyles.Bold;



            bTmp.alignment = TextAlignmentOptions.Center;



            bTmp.color = ThemeColors.White;



            bTmp.raycastTarget = false;







            // [H] KeyCap next to badge (centered at Y = -24f, 12px safe margin inside top border)



            GameObject capGo = FindOrCreate(faceGo.transform, "KeyCapH");



            RectTransform capRt = capGo.GetComponent<RectTransform>();



            SetRect(capRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -24f), new Vector2(24f, 24f));



            Image capImg = capGo.GetComponent<Image>() ?? capGo.AddComponent<Image>();



            capImg.sprite = StickerAssetFactory.GetKeyCap();



            capImg.color = ThemeColors.White;



            capImg.type = Image.Type.Sliced;



            capImg.raycastTarget = false;







            TMP_Text capTmp = capGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



            capTmp.transform.SetParent(capGo.transform, false);



            SetFullScreen(capTmp.rectTransform);



            capTmp.text = "H";



            capTmp.fontSize = 13;



            capTmp.fontStyle = FontStyles.Bold;



            capTmp.alignment = TextAlignmentOptions.Center;



            capTmp.color = ThemeColors.Ink;



            capTmp.raycastTarget = false;







            // VISIBILITY label & percent (top-anchored at Y = -54f, perfectly centered between badge and meter)



            GameObject visLabelGo = FindOrCreate(faceGo.transform, "VisLabel");



            RectTransform vlr = visLabelGo.GetComponent<RectTransform>();



            SetRect(vlr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(160f, 14f));



            TMP_Text vlTmp = visLabelGo.GetComponent<TMP_Text>() ?? visLabelGo.AddComponent<TextMeshProUGUI>();



            int visPercent = Mathf.RoundToInt(Mathf.Clamp01(visibility01) * 100f);



            vlTmp.text = $"VISIBILITY  {visPercent}%";



            vlTmp.fontSize = 11f;



            vlTmp.characterSpacing = 1f;



            vlTmp.fontStyle = FontStyles.Bold;



            vlTmp.alignment = TextAlignmentOptions.Left;



            vlTmp.color = ThemeColors.Ink;



            vlTmp.raycastTarget = false;







            // Visibility Meter Bar (amber fill, top-anchored at Y = -78f, leaving 20px padding from bottom border)



            GameObject meterGo = FindOrCreate(faceGo.transform, "VisMeter");



            RectTransform mr = meterGo.GetComponent<RectTransform>();



            SetRect(mr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(160f, 14f));



            Image mTrackImg = meterGo.GetComponent<Image>() ?? meterGo.AddComponent<Image>();



            mTrackImg.sprite = StickerAssetFactory.GetProgressTrack();



            mTrackImg.color = ThemeColors.White;



            mTrackImg.type = Image.Type.Sliced;



            mTrackImg.raycastTarget = false;







            GameObject fillGo = FindOrCreate(meterGo.transform, "Fill");



            RectTransform fillRt = fillGo.GetComponent<RectTransform>();



            float clampedFill = Mathf.Clamp01(visibility01);



            SetRect(fillRt, new Vector2(0f, 0f), new Vector2(clampedFill, 1f), Vector2.zero, Vector2.zero);



            fillRt.pivot = new Vector2(0f, 0.5f);



            Image fillImg = fillGo.GetComponent<Image>() ?? fillGo.AddComponent<Image>();



            fillImg.sprite = StickerAssetFactory.GetProgressFill();



            fillImg.color = ThemeColors.Amber;



            fillImg.type = Image.Type.Sliced;



            fillImg.raycastTarget = false;            return cardRt;



        }







        #endregion







        #region Modals (Win, Fail, Pause)







        /// <summary>



        /// Creates a standardized Primary button (Purple, white text, 8px shadow).



        /// Anchored to top-center of card face with pos.y extending downwards.



        /// </summary>



        public static Button CreatePrimaryButton(Transform parent, string name, string label, Vector2 pos, Action onClick, Vector2? customSize = null, float fontSize = 24f)



        {



            Vector2 size = customSize ?? new Vector2(430f, 76f);



            GameObject btnGo = FindOrCreate(parent, name);



            RectTransform br = btnGo.GetComponent<RectTransform>();



            SetRect(br, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, size);



            br.pivot = new Vector2(0.5f, 0.5f);







            float shadowDist = size.y > 50f ? 8f : 5f;







            // Shadow



            GameObject shadowGo = FindOrCreate(btnGo.transform, "Shadow");



            RectTransform sr = shadowGo.GetComponent<RectTransform>();



            SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -shadowDist), size);



            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();



            sImg.sprite = StickerAssetFactory.GetButtonShadow();



            sImg.color = ThemeColors.Ink;



            sImg.type = Image.Type.Sliced;



            sImg.raycastTarget = false;



            shadowGo.transform.SetAsFirstSibling();







            // Face



            GameObject faceGo = FindOrCreate(btnGo.transform, "Face");



            RectTransform fr = faceGo.GetComponent<RectTransform>();



            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);



            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();



            fImg.sprite = StickerAssetFactory.GetButtonPrimary();



            fImg.color = ThemeColors.Purple;



            fImg.type = Image.Type.Sliced;



            fImg.raycastTarget = true;







            TMP_Text txtTmp = faceGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



            txtTmp.transform.SetParent(faceGo.transform, false);



            SetFullScreen(txtTmp.rectTransform);



            txtTmp.text = label;



            txtTmp.fontSize = fontSize;



            txtTmp.fontStyle = FontStyles.Bold;



            txtTmp.alignment = TextAlignmentOptions.Center;



            txtTmp.color = ThemeColors.White;



            txtTmp.raycastTarget = false;







            Button btn = faceGo.GetComponent<Button>() ?? faceGo.AddComponent<Button>();

            btn.transition = Selectable.Transition.None;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            btn.onClick.RemoveAllListeners();

            if (onClick != null) btn.onClick.AddListener(() => {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });







            StickerButton sticker = faceGo.GetComponent<StickerButton>() ?? faceGo.AddComponent<StickerButton>();



            sticker.Configure(sr, fr, shadowDist, ThemeColors.Purple, Color.white);







            return btn;



        }







        /// <summary>



        /// Creates a standardized Secondary button (White, Ink text, 6px shadow).



        /// Anchored to top-center of card face with pos.y extending downwards.



        /// </summary>



        public static Button CreateSecondaryButton(Transform parent, string name, string label, string iconSymbol, Vector2 pos, Action onClick, Vector2? customSize = null, float fontSize = 18f)



        {



            Vector2 size = customSize ?? new Vector2(430f, 64f);



            GameObject btnGo = FindOrCreate(parent, name);



            RectTransform br = btnGo.GetComponent<RectTransform>();



            SetRect(br, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, size);



            br.pivot = new Vector2(0.5f, 0.5f);







            float shadowDist = size.y > 50f ? 6f : 4f;







            // Shadow



            GameObject shadowGo = FindOrCreate(btnGo.transform, "Shadow");



            RectTransform sr = shadowGo.GetComponent<RectTransform>();



            SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -shadowDist), size);



            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();



            sImg.sprite = StickerAssetFactory.GetButtonShadow();



            sImg.color = ThemeColors.Ink;



            sImg.type = Image.Type.Sliced;



            sImg.raycastTarget = false;



            shadowGo.transform.SetAsFirstSibling();







            // Face



            GameObject faceGo = FindOrCreate(btnGo.transform, "Face");



            RectTransform fr = faceGo.GetComponent<RectTransform>();



            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);



            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();



            fImg.sprite = StickerAssetFactory.GetButtonSecondary();



            fImg.color = ThemeColors.White;



            fImg.type = Image.Type.Sliced;



            fImg.raycastTarget = true;







            // Optional circle icon on left (only created if iconSymbol is non-empty)



            Transform existingIcon = faceGo.transform.Find("IconCircle");



            if (!string.IsNullOrEmpty(iconSymbol))



            {



                GameObject iconGo = existingIcon != null ? existingIcon.gameObject : FindOrCreate(faceGo.transform, "IconCircle");



                RectTransform ir = iconGo.GetComponent<RectTransform>();



                float iconSize = Mathf.Min(34f, size.y - 8f);



                SetRect(ir, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(iconSize * 0.75f, 0f), new Vector2(iconSize, iconSize));



                Image iImg = iconGo.GetComponent<Image>() ?? iconGo.AddComponent<Image>();



                iImg.sprite = StickerAssetFactory.GetCircle();



                iImg.color = ThemeColors.Lilac;



                iImg.raycastTarget = false;







                TMP_Text iTmp = iconGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Symbol", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



                iTmp.transform.SetParent(iconGo.transform, false);



                SetFullScreen(iTmp.rectTransform);



                iTmp.text = iconSymbol;



                iTmp.fontSize = fontSize;



                iTmp.fontStyle = FontStyles.Bold;



                iTmp.alignment = TextAlignmentOptions.Center;



                iTmp.color = ThemeColors.Ink;



                iTmp.raycastTarget = false;



            }



            else if (existingIcon != null)



            {



                UnityEngine.Object.Destroy(existingIcon.gameObject);



            }







            TMP_Text txtTmp = faceGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



            txtTmp.transform.SetParent(faceGo.transform, false);



            SetFullScreen(txtTmp.rectTransform);



            txtTmp.text = label;



            txtTmp.fontSize = fontSize;



            txtTmp.fontStyle = FontStyles.Bold;



            txtTmp.alignment = TextAlignmentOptions.Center;



            txtTmp.color = ThemeColors.Ink;



            txtTmp.raycastTarget = false;







            Button btn = faceGo.GetComponent<Button>() ?? faceGo.AddComponent<Button>();

            btn.transition = Selectable.Transition.None;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            btn.onClick.RemoveAllListeners();

            if (onClick != null) btn.onClick.AddListener(() => {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });







            StickerButton sticker = faceGo.GetComponent<StickerButton>() ?? faceGo.AddComponent<StickerButton>();



            sticker.Configure(sr, fr, shadowDist, ThemeColors.White, ThemeColors.Ink);







            return btn;



        }







        /// <summary>



        /// Creates a standardized modal container with 60% Ink backdrop and a centered Sun Yellow Card.



        /// Defaults to compact dimensions.



        /// </summary>



        public static (GameObject modalRoot, RectTransform cardFace) CreateModalBase(Transform parent, string modalName, float cardHeight = 240f, float cardWidth = 360f)



        {



            GameObject modalRoot = FindOrCreate(parent, modalName);

            SetFullScreen(modalRoot.GetComponent<RectTransform>());

            // Ensure intro / how to play panels are deactivated so they never overlap modals
            if (parent != null)
            {
                for (int i = 0; i < parent.childCount; i++)
                {
                    Transform ch = parent.GetChild(i);
                    if (ch != null && ch.gameObject != modalRoot && (ch.name.Contains("Intro") || ch.name.Contains("HowToPlay")))
                    {
                        ch.gameObject.SetActive(false);
                    }
                }
            }

            // 60% Ink backdrop



            Image bg = modalRoot.GetComponent<Image>() ?? modalRoot.AddComponent<Image>();



            bg.sprite = null;



            bg.color = new Color32(0x17, 0x17, 0x17, 153); // Ink at 60%



            bg.raycastTarget = true;







            // Centered Sun Yellow Card



            GameObject cardGo = FindOrCreate(modalRoot.transform, "Card");



            RectTransform cr = cardGo.GetComponent<RectTransform>();



            SetRect(cr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardWidth, cardHeight));



            cr.pivot = new Vector2(0.5f, 0.5f);







            // Card Shadow



            GameObject shadowGo = FindOrCreate(cardGo.transform, "Shadow");



            RectTransform sr = shadowGo.GetComponent<RectTransform>();



            SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -6f), new Vector2(cardWidth, cardHeight));



            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();



            sImg.sprite = StickerAssetFactory.GetCardShadow();



            sImg.color = ThemeColors.Ink;



            sImg.type = Image.Type.Sliced;



            sImg.raycastTarget = false;



            shadowGo.transform.SetAsFirstSibling();







            // Card Face (Sun Yellow)



            GameObject faceGo = FindOrCreate(cardGo.transform, "Face");



            RectTransform fr = faceGo.GetComponent<RectTransform>();



            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardWidth, cardHeight));



            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();



            fImg.sprite = StickerAssetFactory.GetCard();



            fImg.color = ThemeColors.SunYellow;



            fImg.type = Image.Type.Sliced;



            fImg.raycastTarget = true;







            return (modalRoot, fr);



        }







        public static GameObject CreatePauseModal(Transform parent, Action onResume, Action onRestart, Action onMenu)



        {



            var (modalRoot, cardFace) = CreateModalBase(parent, "StickerPauseModal", 215f, 320f);







            // Title: "PAUSED"



            GameObject titleGo = FindOrCreate(cardFace.transform, "Title");



            RectTransform tr = titleGo.GetComponent<RectTransform>();



            SetRect(tr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(280f, 26f));



            tr.pivot = new Vector2(0.5f, 0.5f);



            TMP_Text tTmp = titleGo.GetComponent<TMP_Text>() ?? titleGo.AddComponent<TextMeshProUGUI>();



            tTmp.text = "PAUSED";



            tTmp.fontSize = 22;



            tTmp.fontStyle = FontStyles.Bold;



            tTmp.alignment = TextAlignmentOptions.Center;



            tTmp.color = ThemeColors.Ink;



            tTmp.raycastTarget = false;







            // Stacked compact buttons (260px wide):



            CreatePrimaryButton(cardFace.transform, "ResumeButton", "RESUME", new Vector2(0f, -66f), onResume, new Vector2(260f, 38f), 15f);



            CreateSecondaryButton(cardFace.transform, "RestartButton", "RESTART LEVEL", null, new Vector2(0f, -112f), onRestart, new Vector2(260f, 36f), 13.5f);



            CreateSecondaryButton(cardFace.transform, "MenuButton", "BACK TO MENU", null, new Vector2(0f, -156f), onMenu, new Vector2(260f, 36f), 13.5f);







            return modalRoot;



        }







        public static GameObject CreateWinModal(Transform parent, int score, int stars, Action onNext, Action onRetry, Action onMenu)

        {

            return CreateWinModal(parent, score, stars, 5, 5, onNext, onRetry, onMenu);

        }



        public static GameObject CreateWinModal(Transform parent, int score, int stars, int completedMissions, int totalMissions, Action onNext, Action onRetry, Action onMenu)

        {

            int requiredMissions = totalMissions;
            bool canAdvance = completedMissions >= requiredMissions;

            if (!canAdvance)
            {
                string failMsg = $"You completed {completedMissions} of {totalMissions} missions.\nAll {totalMissions} missions must be completed to advance to the next level!\nPlease try again.";
                return CreateFailModal(parent, failMsg, onRetry, onMenu);
            }



            var (modalRoot, cardFace) = CreateModalBase(parent, "StickerWinModal", 240f, 360f);







            // Title: "LEVEL COMPLETE!"



            GameObject titleGo = FindOrCreate(cardFace.transform, "Title");



            RectTransform tr = titleGo.GetComponent<RectTransform>();



            SetRect(tr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(320f, 26f));



            tr.pivot = new Vector2(0.5f, 0.5f);



            TMP_Text tTmp = titleGo.GetComponent<TMP_Text>() ?? titleGo.AddComponent<TextMeshProUGUI>();



            tTmp.text = "LEVEL COMPLETE!";



            tTmp.fontSize = 20;



            tTmp.fontStyle = FontStyles.Bold;



            tTmp.alignment = TextAlignmentOptions.Center;



            tTmp.color = ThemeColors.Ink;



            tTmp.raycastTarget = false;







            // Star Row inside a White Chip



            GameObject chipGo = FindOrCreate(cardFace.transform, "StarChip");



            RectTransform cr = chipGo.GetComponent<RectTransform>();



            SetRect(cr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(124f, 30f));



            cr.pivot = new Vector2(0.5f, 0.5f);



            Image chipImg = chipGo.GetComponent<Image>() ?? chipGo.AddComponent<Image>();



            chipImg.sprite = StickerAssetFactory.GetChip();



            chipImg.color = ThemeColors.White;



            chipImg.type = Image.Type.Sliced;



            chipImg.raycastTarget = false;







            // 3 stars



            float[] sx = { -34f, 0f, 34f };



            for (int s = 0; s < 3; s++)



            {



                GameObject sGo = FindOrCreate(chipGo.transform, $"Star_{s}");



                RectTransform sr = sGo.GetComponent<RectTransform>();



                SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(sx[s], 0f), new Vector2(20f, 20f));



                Image sImg = sGo.GetComponent<Image>() ?? sGo.AddComponent<Image>();



                sImg.sprite = MenuAssetProvider.GetStarFilled();



                sImg.color = s < stars ? ThemeColors.Amber : ThemeColors.StarEmptyTan;



                sImg.raycastTarget = false;



            }







            // Score label & number



            GameObject scoreGo = FindOrCreate(cardFace.transform, "ScoreText");



            RectTransform scr = scoreGo.GetComponent<RectTransform>();



            SetRect(scr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(260f, 24f));



            scr.pivot = new Vector2(0.5f, 0.5f);



            TMP_Text scTmp = scoreGo.GetComponent<TMP_Text>() ?? scoreGo.AddComponent<TextMeshProUGUI>();



            scTmp.text = $"SCORE: {score}";



            scTmp.fontSize = 17;



            scTmp.fontStyle = FontStyles.Bold;



            scTmp.alignment = TextAlignmentOptions.Center;



            scTmp.color = ThemeColors.Ink;



            scTmp.raycastTarget = false;







            // Primary NEXT LEVEL Button: 310x40px



            CreatePrimaryButton(cardFace.transform, "NextLevelButton", "NEXT LEVEL", new Vector2(0f, -132f), onNext, new Vector2(310f, 40f), 16f);







            // Side-by-side RETRY and BACK TO MENU buttons: 150x36px each



            CreateSecondaryButton(cardFace.transform, "RetryButton", "RETRY", null, new Vector2(-80f, -184f), onRetry, new Vector2(150f, 36f), 14f);



            CreateSecondaryButton(cardFace.transform, "MenuButton", "BACK TO MENU", null, new Vector2(80f, -184f), onMenu, new Vector2(150f, 36f), 13f);







            return modalRoot;



        }







        public static GameObject CreateFailModal(Transform parent, string hint, Action onRetry, Action onMenu)



        {



            var (modalRoot, cardFace) = CreateModalBase(parent, "StickerFailModal", 245f, 360f);







            // 1. Stop Red Badge "TRY AGAIN"



            GameObject badgeGo = FindOrCreate(cardFace.transform, "FailBadge");



            RectTransform br = badgeGo.GetComponent<RectTransform>();



            SetRect(br, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(120f, 24f));



            br.pivot = new Vector2(0.5f, 0.5f);



            Image bImg = badgeGo.GetComponent<Image>() ?? badgeGo.AddComponent<Image>();



            bImg.sprite = StickerAssetFactory.GetPill();



            bImg.color = ThemeColors.StopRed;



            bImg.type = Image.Type.Sliced;



            bImg.raycastTarget = false;







            TMP_Text bTmp = badgeGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();



            bTmp.transform.SetParent(badgeGo.transform, false);



            SetFullScreen(bTmp.rectTransform);



            bTmp.text = "TRY AGAIN";



            bTmp.fontSize = 12.5f;



            bTmp.fontStyle = FontStyles.Bold;



            bTmp.alignment = TextAlignmentOptions.Center;



            bTmp.color = ThemeColors.White;



            bTmp.raycastTarget = false;







            // 2. Subtitle Header: "ROAD SAFETY TIP"



            GameObject titleGo = FindOrCreate(cardFace.transform, "FailTitle");



            RectTransform tr = titleGo.GetComponent<RectTransform>();



            SetRect(tr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(320f, 20f));



            tr.pivot = new Vector2(0.5f, 0.5f);



            TMP_Text trTmp = titleGo.GetComponent<TMP_Text>() ?? titleGo.AddComponent<TextMeshProUGUI>();



            trTmp.text = "ROAD SAFETY TIP";



            trTmp.fontSize = 14.5f;



            trTmp.fontStyle = FontStyles.Bold;



            trTmp.alignment = TextAlignmentOptions.Center;



            trTmp.color = ThemeColors.Ink;



            trTmp.raycastTarget = false;







            // 3. White Sticker Tip Container Card



            GameObject tipCardGo = FindOrCreate(cardFace.transform, "TipCard");



            RectTransform tcr = tipCardGo.GetComponent<RectTransform>();



            SetRect(tcr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(320f, 78f));



            tcr.pivot = new Vector2(0.5f, 1f);



            Image tcImg = tipCardGo.GetComponent<Image>() ?? tipCardGo.AddComponent<Image>();



            tcImg.sprite = StickerAssetFactory.GetCard();



            tcImg.color = ThemeColors.White;



            tcImg.type = Image.Type.Sliced;



            tcImg.raycastTarget = false;







            // Hint Text inside the White Tip Card with comfortable margins



            GameObject hintGo = FindOrCreate(tipCardGo.transform, "HintText");



            RectTransform hr = hintGo.GetComponent<RectTransform>();



            SetRect(hr, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -14f));



            hr.pivot = new Vector2(0.5f, 0.5f);



            TMP_Text hTmp = hintGo.GetComponent<TMP_Text>() ?? hintGo.AddComponent<TextMeshProUGUI>();



            hTmp.text = string.IsNullOrEmpty(hint) ? "Remember to follow road safety rules!" : hint;



            hTmp.fontSize = 12.5f;



            hTmp.lineSpacing = 1.1f;



            hTmp.fontStyle = FontStyles.Normal;



            hTmp.enableWordWrapping = true;



            hTmp.alignment = TextAlignmentOptions.Center;



            hTmp.color = ThemeColors.Ink;



            hTmp.raycastTarget = false;







            // 4. Side-by-side RETRY (Purple) and BACK TO MENU (White) buttons



            CreatePrimaryButton(cardFace.transform, "RetryButton", "RETRY", new Vector2(-78f, -180f), onRetry, new Vector2(146f, 38f), 14f);



            CreateSecondaryButton(cardFace.transform, "MenuButton", "BACK TO MENU", null, new Vector2(78f, -180f), onMenu, new Vector2(146f, 38f), 12.5f);







            return modalRoot;



        }







        #endregion



    }



}



