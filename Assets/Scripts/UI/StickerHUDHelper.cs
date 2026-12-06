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



                "ControlsCard_Shadow",



                "ControlsBar",



                "ControlsBar_Shadow",



                "DrivingControlHintBar"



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







                // Never deactivate components using active theme colors (unless it is a known legacy box like old MissionCard)
                Image tImg = t.GetComponent<Image>();
                if (!string.Equals(t.name, "MissionCard", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(t.name, "ScoreCard", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(t.name, "ScoreCard_Shadow", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(t.name, "MissionCard_Shadow", StringComparison.OrdinalIgnoreCase))
                {
                    if (tImg != null && (tImg.color == ThemeColors.LightCardCream || tImg.color == ThemeColors.LightSkyMist ||
                                         tImg.color == ThemeColors.LightLavender || tImg.color == ThemeColors.LightPrimaryLavender ||
                                         tImg.color == ThemeColors.CardNavy || tImg.color == ThemeColors.CardSlate ||
                                         tImg.color == ThemeColors.ElectricIndigo || tImg.color == ThemeColors.SkyBlue ||
                                         tImg.color == ThemeColors.WarmGold || tImg.color == ThemeColors.SunYellow ||
                                         tImg.color == ThemeColors.Lilac || tImg.color == ThemeColors.Purple))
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



            float cardWidth = 292f;
            int count = (objectives != null && objectives.Length > 0) ? objectives.Length : 0;
            float listHeight = count <= 1 ? 42f : (count == 2 ? 48f : (count == 3 ? 63f : (count * 17f)));
            float cardHeight = 66f + listHeight;
            TMP_FontAsset font = GetFont();

            GameObject cardRoot = FindOrCreate(parent, "StickerMissionCard");
            RectTransform cardRt = cardRoot.GetComponent<RectTransform>();
            SetRect(cardRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(cardWidth, cardHeight));
            cardRt.pivot = new Vector2(0f, 1f);

            // 1. Card Shadow
            GameObject shadowGo = FindOrCreate(cardRoot.transform, "Shadow");
            RectTransform sr = shadowGo.GetComponent<RectTransform>();
            SetRect(sr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -4f), Vector2.zero);
            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCardShadow();
            sImg.color = ThemeColors.LightCardShadow;
            sImg.type = Image.Type.Sliced;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // 2. Card Face (Creamy Pearl White #FFFDFC with 2px Pastel Rose outline)
            GameObject faceGo = FindOrCreate(cardRoot.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCard();
            fImg.color = ThemeColors.LightCardCream;
            fImg.type = Image.Type.Sliced;
            fImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(faceGo, ThemeColors.MenuRoseOutline);

            // 3. Level/Mission Pill (Pastel Lavender fill, Lavender outline, Deep Violet text)
            float pillWidth = Mathf.Clamp((pillText != null ? pillText.Length : 8) * 7.2f + 16f, 84f, 160f);
            GameObject pillGo = FindOrCreate(faceGo.transform, "Pill");
            RectTransform pr = pillGo.GetComponent<RectTransform>();
            SetRect(pr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(pillWidth, 20f));
            pr.pivot = new Vector2(0f, 1f);
            Image pImg = pillGo.GetComponent<Image>() ?? pillGo.AddComponent<Image>();
            pImg.sprite = StickerAssetFactory.GetPill();
            pImg.color = ThemeColors.LightLavender;
            pImg.type = Image.Type.Sliced;
            pImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(pillGo, ThemeColors.LightLavenderBorder);

            TMP_Text pillTmp = pillGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            pillTmp.transform.SetParent(pillGo.transform, false);
            SetFullScreen(pillTmp.rectTransform);
            if (font != null) pillTmp.font = font;
            pillTmp.text = pillText != null ? pillText.ToUpper() : "";
            pillTmp.fontSize = 10.5f;
            pillTmp.fontStyle = FontStyles.Bold;
            pillTmp.alignment = TextAlignmentOptions.Center;
            pillTmp.color = ThemeColors.LightTextViolet;
            pillTmp.raycastTarget = false;

            // 4. Title (compact 14.5px bold Deep Slate Ink #1E293B)
            GameObject titleGo = FindOrCreate(faceGo.transform, "Title");
            RectTransform tr = titleGo.GetComponent<RectTransform>();
            SetRect(tr, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -34f), new Vector2(-24f, 20f));
            tr.pivot = new Vector2(0f, 1f);
            tr.offsetMin = new Vector2(12f, tr.offsetMin.y);
            tr.offsetMax = new Vector2(-12f, tr.offsetMax.y);
            TMP_Text titleTmp = titleGo.GetComponent<TMP_Text>() ?? titleGo.AddComponent<TextMeshProUGUI>();
            if (font != null) titleTmp.font = font;
            titleTmp.text = titleText;
            titleTmp.fontSize = 14.5f;
            titleTmp.fontSizeMin = 11.5f;
            titleTmp.fontSizeMax = 14.5f;
            titleTmp.enableAutoSizing = true;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Left;
            titleTmp.color = ThemeColors.LightTextInk;
            titleTmp.enableWordWrapping = true;
            titleTmp.overflowMode = TextOverflowModes.Ellipsis;
            titleTmp.raycastTarget = false;

            // 5. Checklist Container (Top-anchored beneath Title)
            GameObject listGo = FindOrCreate(faceGo.transform, "ObjectivesList");
            RectTransform lr = listGo.GetComponent<RectTransform>();
            SetRect(lr, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -58f), new Vector2(-24f, listHeight));
            lr.pivot = new Vector2(0f, 1f);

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

                    // Pastel Sky circle with crisp 2px outline
                    GameObject boxGo = FindOrCreate(itemGo.transform, "Box");
                    RectTransform br = boxGo.GetComponent<RectTransform>();
                    SetRect(br, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(20f, 20f));
                    br.pivot = new Vector2(0.5f, 0.5f);
                    Image bImg = boxGo.GetComponent<Image>() ?? boxGo.AddComponent<Image>();
                    bImg.sprite = StickerAssetFactory.GetCircle();
                    bImg.color = status == 1 ? ThemeColors.LightMint : (status == 2 ? ThemeColors.LightCoral : ThemeColors.LightSkyMist);
                    bImg.type = Image.Type.Simple;
                    bImg.raycastTarget = false;
                    StickerAssetFactory.ApplyCircleOutline(boxGo, status == 1 ? ThemeColors.Emerald : (status == 2 ? ThemeColors.Crimson : ThemeColors.SkyBlue));

                    // Procedural Icon inside circle: Tick (Emerald) or Cross (Crimson)
                    GameObject markGo = FindOrCreate(boxGo.transform, "Mark");
                    RectTransform mr = markGo.GetComponent<RectTransform>();
                    SetRect(mr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));
                    mr.pivot = new Vector2(0.5f, 0.5f);
                    Image markImg = markGo.GetComponent<Image>() ?? markGo.AddComponent<Image>();
                    markImg.raycastTarget = false;

                    TMP_Text checkTmp = boxGo.GetComponentInChildren<TMP_Text>();
                    if (checkTmp != null) checkTmp.text = "";

                    if (status == 1)
                    {
                        markImg.gameObject.SetActive(true);
                        markImg.sprite = StickerAssetFactory.GetCheckIcon();
                        markImg.color = ThemeColors.Emerald;
                    }
                    else if (status == 2)
                    {
                        markImg.gameObject.SetActive(true);
                        markImg.sprite = StickerAssetFactory.GetCrossIcon();
                        markImg.color = ThemeColors.Crimson;
                    }
                    else
                    {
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
                    txtTmp.color = ThemeColors.LightTextInk;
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

                        // Pastel circle with 2px outline
                        GameObject boxGo = FindOrCreate(itemGo.transform, "Box");
                        RectTransform br = boxGo.GetComponent<RectTransform>();
                        SetRect(br, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(boxSize * 0.5f, 0f), new Vector2(boxSize, boxSize));
                        br.pivot = new Vector2(0.5f, 0.5f);
                        Image bImg = boxGo.GetComponent<Image>() ?? boxGo.AddComponent<Image>();
                        bImg.sprite = StickerAssetFactory.GetCircle();
                        bImg.color = status == 1 ? ThemeColors.LightMint : (status == 2 ? ThemeColors.LightCoral : ThemeColors.LightSkyMist);
                        bImg.type = Image.Type.Simple;
                        bImg.raycastTarget = false;
                        StickerAssetFactory.ApplyCircleOutline(boxGo, status == 1 ? ThemeColors.Emerald : (status == 2 ? ThemeColors.Crimson : ThemeColors.SkyBlue));

                        // Procedural Icon inside circle
                        GameObject markGo = FindOrCreate(boxGo.transform, "Mark");
                        RectTransform mr = markGo.GetComponent<RectTransform>();
                        SetRect(mr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(boxSize * 0.78f, boxSize * 0.78f));
                        mr.pivot = new Vector2(0.5f, 0.5f);
                        Image markImg = markGo.GetComponent<Image>() ?? markGo.AddComponent<Image>();
                        markImg.raycastTarget = false;

                        TMP_Text checkTmp = boxGo.GetComponentInChildren<TMP_Text>();
                        if (checkTmp != null) checkTmp.text = "";

                        if (status == 1)
                        {
                            markImg.gameObject.SetActive(true);
                            markImg.sprite = StickerAssetFactory.GetCheckIcon();
                            markImg.color = ThemeColors.Emerald;
                        }
                        else if (status == 2)
                        {
                            markImg.gameObject.SetActive(true);
                            markImg.sprite = StickerAssetFactory.GetCrossIcon();
                            markImg.color = ThemeColors.Crimson;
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
                        txtTmp.color = ThemeColors.LightTextInk;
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
            SetRect(cardRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-72f, -16f), new Vector2(226f, 48f));
            cardRt.pivot = new Vector2(1f, 1f);

            // 1. Shadow
            GameObject shadowGo = FindOrCreate(cardRoot.transform, "Shadow");
            RectTransform sr = shadowGo.GetComponent<RectTransform>();
            SetRect(sr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -4f), Vector2.zero);
            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCardShadow();
            sImg.color = ThemeColors.LightCardShadow;
            sImg.type = Image.Type.Sliced;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // 2. Face (Creamy Pearl White with 2px Sky Blue outline)
            GameObject faceGo = FindOrCreate(cardRoot.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCard();
            fImg.color = ThemeColors.LightCardCream;
            fImg.type = Image.Type.Sliced;
            fImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(faceGo, ThemeColors.SkyBlue);

            // 3. SCORE label ("SCORE" 9.5px, uppercase, Cool Slate — Left half)
            GameObject scoreLabelGo = FindOrCreate(faceGo.transform, "ScoreLabel");
            RectTransform slr = scoreLabelGo.GetComponent<RectTransform>();
            SetRect(slr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -12f), new Vector2(92f, 12f));
            slr.pivot = new Vector2(0f, 0.5f);
            TMP_Text slTmp = scoreLabelGo.GetComponent<TMP_Text>() ?? scoreLabelGo.AddComponent<TextMeshProUGUI>();
            slTmp.text = "SCORE";
            slTmp.fontSize = 9.5f;
            slTmp.characterSpacing = 1.2f;
            slTmp.fontStyle = FontStyles.Bold;
            slTmp.alignment = TextAlignmentOptions.Left;
            slTmp.color = ThemeColors.LightTextMuted;
            slTmp.raycastTarget = false;

            // 4. Score Value (20px bold Deep Slate Ink — Left half)
            GameObject scoreValGo = FindOrCreate(faceGo.transform, "ScoreValue");
            RectTransform svr = scoreValGo.GetComponent<RectTransform>();
            SetRect(svr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -31f), new Vector2(94f, 22f));
            svr.pivot = new Vector2(0f, 0.5f);
            TMP_Text svTmp = scoreValGo.GetComponent<TMP_Text>() ?? scoreValGo.AddComponent<TextMeshProUGUI>();
            svTmp.text = score.ToString();
            svTmp.fontSize = 20f;
            svTmp.fontStyle = FontStyles.Bold;
            svTmp.alignment = TextAlignmentOptions.Left;
            svTmp.color = ThemeColors.LightTextInk;
            svTmp.raycastTarget = false;

            // 5. Safety / Visibility Label — Right half
            int meterPct = Mathf.RoundToInt(Mathf.Clamp01(meterFill01) * 100f);
            GameObject meterLabelGo = FindOrCreate(faceGo.transform, "MeterLabel");
            RectTransform mlr = meterLabelGo.GetComponent<RectTransform>();
            SetRect(mlr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -12f), new Vector2(104f, 12f));
            mlr.pivot = new Vector2(0f, 0.5f);
            TMP_Text mlTmp = meterLabelGo.GetComponent<TMP_Text>() ?? meterLabelGo.AddComponent<TextMeshProUGUI>();
            mlTmp.text = isNightVisibility ? $"VISIBILITY {meterPct}%" : $"SAFETY {meterPct}%";
            mlTmp.fontSize = 9.5f;
            mlTmp.characterSpacing = 0.8f;
            mlTmp.fontStyle = FontStyles.Bold;
            mlTmp.alignment = TextAlignmentOptions.Left;
            mlTmp.color = ThemeColors.LightTextMuted;
            mlTmp.raycastTarget = false;

            // 6. Safety or Visibility Meter Bar (10px tall, Right half)
            GameObject meterGo = FindOrCreate(faceGo.transform, "MeterBar");
            RectTransform mr = meterGo.GetComponent<RectTransform>();
            SetRect(mr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, -32f), new Vector2(104f, 10f));
            mr.pivot = new Vector2(0f, 0.5f);
            Image mTrackImg = meterGo.GetComponent<Image>() ?? meterGo.AddComponent<Image>();
            mTrackImg.sprite = StickerAssetFactory.GetProgressTrack();
            mTrackImg.color = ThemeColors.LightSkyMist;
            mTrackImg.type = Image.Type.Sliced;
            mTrackImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(meterGo, ThemeColors.SkyBlue);

            // Fill
            GameObject fillGo = FindOrCreate(meterGo.transform, "Fill");
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            float clampedFill = Mathf.Clamp01(meterFill01);
            SetRect(fillRt, new Vector2(0f, 0f), new Vector2(clampedFill, 1f), Vector2.zero, Vector2.zero);
            fillRt.pivot = new Vector2(0f, 0.5f);
            Image fillImg = fillGo.GetComponent<Image>() ?? fillGo.AddComponent<Image>();
            fillImg.sprite = StickerAssetFactory.GetProgressFill();
            fillImg.color = isNightVisibility ? ThemeColors.Amber : ThemeColors.Emerald;
            fillImg.type = Image.Type.Sliced;
            fillImg.raycastTarget = false;

            return cardRt;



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



            SetRect(pr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(48f, 48f));



            pr.pivot = new Vector2(1f, 1f);







            // Shadow
            GameObject shadowGo = FindOrCreate(pauseRoot.transform, "Shadow");
            RectTransform sr = shadowGo.GetComponent<RectTransform>();
            SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(48f, 48f));
            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCircleShadow();
            sImg.color = ThemeColors.LightCardShadow;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // Face (Creamy Pearl White with 2px Pastel Rose outline)
            GameObject faceGo = FindOrCreate(pauseRoot.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCircle();
            fImg.color = ThemeColors.LightCardCream;
            fImg.raycastTarget = true;
            StickerAssetFactory.ApplyCircleOutline(faceGo, ThemeColors.MenuRoseOutline);

            // Icon "II" (ASCII-safe pause bars supported by LiberationSans SDF)
            GameObject iconGo = FindOrCreate(faceGo.transform, "Icon");
            TMP_Text iconTmp = iconGo.GetComponent<TMP_Text>() ?? iconGo.AddComponent<TextMeshProUGUI>();
            SetFullScreen(iconTmp.rectTransform);
            iconTmp.text = "II";
            iconTmp.fontSize = 18;
            iconTmp.fontStyle = FontStyles.Bold;
            iconTmp.alignment = TextAlignmentOptions.Center;
            iconTmp.color = ThemeColors.LightTextInk;
            iconTmp.raycastTarget = false;

            Button btn = faceGo.GetComponent<Button>() ?? faceGo.AddComponent<Button>();
            btn.targetGraphic = fImg;
            btn.interactable = true;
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
            sticker.Configure(sr, fr, 5f, ThemeColors.LightCardCream, ThemeColors.LightTextInk);
            return btn;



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
            SetRect(cr, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(680f, 34f));
            cr.pivot = new Vector2(0.5f, 0f);

            Image barBg = container.GetComponent<Image>() ?? container.AddComponent<Image>();
            barBg.sprite = StickerAssetFactory.GetPill();
            barBg.type = Image.Type.Sliced;
            barBg.color = ThemeColors.LightCardCream;
            barBg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(container, ThemeColors.SkyBlue);

            HorizontalLayoutGroup hlg = container.GetComponent<HorizontalLayoutGroup>() ?? container.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.padding = new RectOffset(14, 14, 3, 3);
            hlg.spacing = 10f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            ContentSizeFitter csf = container.GetComponent<ContentSizeFitter>() ?? container.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            for (int i = 0; i < hints.Length; i++)
            {
                var h = hints[i];
                string trimmedKey = h.key != null ? h.key.Trim() : "";

                float capWidth = 28f;
                if (trimmedKey.Length >= 5 || trimmedKey.ToUpper().Contains("SPACE"))
                {
                    capWidth = 62f;
                }
                else if (trimmedKey.Length >= 3 || trimmedKey.Contains("/"))
                {
                    capWidth = 50f;
                }

                float labelLeft = capWidth + 6f;
                float labelWidth = Mathf.Max(36f, (h.label != null ? h.label.Length : 4) * 7.2f + 6f);
                float itemWidth = labelLeft + labelWidth;

                GameObject itemGo = FindOrCreate(container.transform, $"Hint_{i}");
                RectTransform ir = itemGo.GetComponent<RectTransform>();
                ir.sizeDelta = new Vector2(itemWidth, 26f);

                // KeyCap container
                GameObject capGo = FindOrCreate(itemGo.transform, "KeyCap");
                RectTransform capRt = capGo.GetComponent<RectTransform>();
                SetRect(capRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(capWidth, 24f));
                capRt.pivot = new Vector2(0f, 0.5f);

                // Shadow
                GameObject capShadow = FindOrCreate(capGo.transform, "Shadow");
                RectTransform csr = capShadow.GetComponent<RectTransform>();
                SetRect(csr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -2f), Vector2.zero);
                csr.pivot = new Vector2(0.5f, 0.5f);
                Image csImg = capShadow.GetComponent<Image>() ?? capShadow.AddComponent<Image>();
                csImg.sprite = StickerAssetFactory.GetKeyCapShadow();
                csImg.color = ThemeColors.LightCardShadow;
                csImg.type = Image.Type.Sliced;
                csImg.raycastTarget = false;
                capShadow.transform.SetAsFirstSibling();

                // Face (Pastel Butter KeyCap with 2px Amber outline and Deep Ink text)
                GameObject capFace = FindOrCreate(capGo.transform, "Face");
                RectTransform cfr = capFace.GetComponent<RectTransform>();
                SetRect(cfr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
                cfr.pivot = new Vector2(0.5f, 0.5f);
                Image cfImg = capFace.GetComponent<Image>() ?? faceGoComponent(capFace);
                cfImg.sprite = StickerAssetFactory.GetKeyCap();
                cfImg.color = ThemeColors.LightButter;
                cfImg.type = Image.Type.Sliced;
                cfImg.raycastTarget = false;
                StickerAssetFactory.ApplyKeyCapOutline(capFace, ThemeColors.Amber);

                TMP_Text capTmp = capFace.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                capTmp.transform.SetParent(capFace.transform, false);
                SetFullScreen(capTmp.rectTransform);
                capTmp.enableWordWrapping = false;
                capTmp.overflowMode = TextOverflowModes.Ellipsis;
                capTmp.text = trimmedKey;
                capTmp.fontSize = (trimmedKey.Length >= 5) ? 10.5f : 11.5f;
                capTmp.fontStyle = FontStyles.Bold;
                capTmp.alignment = TextAlignmentOptions.Center;
                capTmp.color = ThemeColors.LightTextInk;
                capTmp.raycastTarget = false;

                // Label
                GameObject labelGo = FindOrCreate(itemGo.transform, "Label");
                RectTransform lr = labelGo.GetComponent<RectTransform>();
                SetRect(lr, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(labelLeft, 0f), new Vector2(labelWidth, 24f));
                lr.pivot = new Vector2(0f, 0.5f);
                TMP_Text lTmp = labelGo.GetComponent<TMP_Text>() ?? labelGo.AddComponent<TextMeshProUGUI>();
                lTmp.enableWordWrapping = false;
                lTmp.overflowMode = TextOverflowModes.Ellipsis;
                lTmp.text = h.label;
                lTmp.fontSize = 11.5f;
                lTmp.fontStyle = FontStyles.Bold;
                lTmp.alignment = TextAlignmentOptions.MidlineLeft;
                lTmp.color = ThemeColors.LightTextInk;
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
            bImg.color = ThemeColors.CardNavy;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(bubbleGo, ThemeColors.SkyBlue);

            TMP_Text msgTmp = bubbleGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            msgTmp.transform.SetParent(bubbleGo.transform, false);
            SetRect(msgTmp.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 12f), new Vector2(-24f, -20f));
            msgTmp.text = message;
            msgTmp.fontSize = 15;
            msgTmp.fontStyle = FontStyles.Bold;
            msgTmp.alignment = TextAlignmentOptions.Center;
            msgTmp.color = ThemeColors.PureWhite;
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



            // Compact Speedometer (150x76 px) anchored Bottom-Left (16px padding)
            SetRect(cardRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(150f, 76f));
            cardRt.pivot = new Vector2(0f, 0f);

            // Shadow
            GameObject shadowGo = FindOrCreate(cardRoot.transform, "Shadow");
            RectTransform sr = shadowGo.GetComponent<RectTransform>();
            SetRect(sr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -4f), Vector2.zero);
            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCardShadow();
            sImg.color = ThemeColors.LightCardShadow;
            sImg.type = Image.Type.Sliced;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // Face (Creamy Pearl White with 2px Sky Blue outline)
            GameObject faceGo = FindOrCreate(cardRoot.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCard();
            fImg.color = ThemeColors.LightCardCream;
            fImg.type = Image.Type.Sliced;
            fImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(faceGo, ThemeColors.SkyBlue);

            bool hasLimit = speedLimit > 0;
            bool overLimit = hasLimit && speed > speedLimit;
            bool nearLimit = hasLimit && !overLimit && speed >= Mathf.RoundToInt(speedLimit * 0.85f);

            // Speed number (bold Deep Ink KM/H digits)
            GameObject speedNumGo = FindOrCreate(faceGo.transform, "SpeedNumber");
            RectTransform snRt = speedNumGo.GetComponent<RectTransform>();
            SetRect(snRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(76f, 34f));
            snRt.pivot = new Vector2(0f, 1f);
            TMP_Text snTmp = speedNumGo.GetComponent<TMP_Text>() ?? speedNumGo.AddComponent<TextMeshProUGUI>();
            snTmp.text = speed.ToString();
            snTmp.fontSize = 30f;
            snTmp.fontStyle = FontStyles.Bold;
            snTmp.alignment = TextAlignmentOptions.MidlineLeft;
            snTmp.color = overLimit ? ThemeColors.Crimson : ThemeColors.LightTextInk;
            snTmp.raycastTarget = false;

            // "KM/H" label beside digits
            GameObject unitGo = FindOrCreate(faceGo.transform, "UnitLabel");
            RectTransform uRt = unitGo.GetComponent<RectTransform>();
            SetRect(uRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(90f, -20f), new Vector2(48f, 18f));
            uRt.pivot = new Vector2(0f, 1f);
            TMP_Text uTmp = unitGo.GetComponent<TMP_Text>() ?? unitGo.AddComponent<TextMeshProUGUI>();
            uTmp.text = "KM/H";
            uTmp.fontSize = 10.5f;
            uTmp.fontStyle = FontStyles.Bold;
            uTmp.alignment = TextAlignmentOptions.MidlineLeft;
            uTmp.color = ThemeColors.LightTextMuted;
            uTmp.raycastTarget = false;

            // Color-coded horizontal speed bar inside bottom of card
            GameObject barGo = FindOrCreate(faceGo.transform, "SpeedBar");
            RectTransform barRt = barGo.GetComponent<RectTransform>();
            SetRect(barRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(126f, 9f));
            barRt.pivot = new Vector2(0f, 0f);
            Image barTrackImg = barGo.GetComponent<Image>() ?? barGo.AddComponent<Image>();
            barTrackImg.sprite = StickerAssetFactory.GetProgressTrack();
            barTrackImg.color = ThemeColors.LightSkyMist;
            barTrackImg.type = Image.Type.Sliced;
            barTrackImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(barGo, ThemeColors.SkyBlue);

            GameObject barFillGo = FindOrCreate(barGo.transform, "Fill");
            RectTransform bfRt = barFillGo.GetComponent<RectTransform>();
            float refMax = hasLimit ? Mathf.Max(20f, speedLimit * 1.35f) : 80f;
            float fill01 = Mathf.Clamp01(speed / refMax);
            SetRect(bfRt, new Vector2(0f, 0f), new Vector2(fill01, 1f), Vector2.zero, Vector2.zero);
            bfRt.pivot = new Vector2(0f, 0.5f);
            Image bfImg = barFillGo.GetComponent<Image>() ?? barFillGo.AddComponent<Image>();
            bfImg.sprite = StickerAssetFactory.GetProgressFill();
            bfImg.color = overLimit ? ThemeColors.Crimson : (nearLimit ? ThemeColors.Amber : ThemeColors.Emerald);
            bfImg.type = Image.Type.Sliced;
            bfImg.raycastTarget = false;

            // Circular speed-limit sign badge cleanly aligned beside the 150x76 card
            GameObject signGo = FindOrCreate(faceGo.transform, "SpeedLimitSign");
            signGo.SetActive(hasLimit);
            if (hasLimit)
            {
                RectTransform signRt = signGo.GetComponent<RectTransform>();
                SetRect(signRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(10f, 0f), new Vector2(46f, 46f));
                signRt.pivot = new Vector2(0f, 0.5f);
                Image signImg = signGo.GetComponent<Image>() ?? signGo.AddComponent<Image>();
                signImg.sprite = StickerAssetFactory.GetSpeedLimitSign();
                signImg.color = Color.white;
                signImg.raycastTarget = false;

                TMP_Text signNum = signGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Number", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                signNum.transform.SetParent(signGo.transform, false);
                SetFullScreen(signNum.rectTransform);
                signNum.text = speedLimit.ToString();
                signNum.fontSize = 19f;
                signNum.fontStyle = FontStyles.Bold;
                signNum.alignment = TextAlignmentOptions.Center;
                signNum.color = ThemeColors.Ink;
                signNum.raycastTarget = false;
            }
            return cardRt;



        }







        #endregion







        #region Bottom-Left Night Status Card







        /// <summary>



        /// Creates or updates the bottom-left night status card (Lights toggle badge + VISIBILITY meter).



        /// </summary>



        public static RectTransform EnsureNightStatusCard(Transform parent, bool lightsOn, float visibility01)



        {



            // Compact Night Status pill-card positioned cleanly above Bottom-Left Speedometer (y = 100px)
            GameObject cardRoot = FindOrCreate(parent, "StickerNightStatusCard");
            RectTransform cardRt = cardRoot.GetComponent<RectTransform>();
            SetRect(cardRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 100f), new Vector2(212f, 44f));
            cardRt.pivot = new Vector2(0f, 0f);

            // Shadow
            GameObject shadowGo = FindOrCreate(cardRoot.transform, "Shadow");
            RectTransform sr = shadowGo.GetComponent<RectTransform>();
            SetRect(sr, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, -4f), Vector2.zero);
            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCardShadow();
            sImg.color = ThemeColors.LightCardShadow;
            sImg.type = Image.Type.Sliced;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // Face (Creamy Pearl White with 2px Sky Blue outline)
            GameObject faceGo = FindOrCreate(cardRoot.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCard();
            fImg.color = ThemeColors.LightCardCream;
            fImg.type = Image.Type.Sliced;
            fImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(faceGo, ThemeColors.SkyBlue);

            // Lights Toggle Badge: [LIGHTS OFF] / [LIGHTS ON] (Left half)
            GameObject badgeGo = FindOrCreate(faceGo.transform, "LightsBadge");
            RectTransform br = badgeGo.GetComponent<RectTransform>();
            SetRect(br, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8f, 0f), new Vector2(82f, 22f));
            br.pivot = new Vector2(0f, 0.5f);
            Image bImg = badgeGo.GetComponent<Image>() ?? badgeGo.AddComponent<Image>();
            bImg.sprite = StickerAssetFactory.GetPill();
            bImg.color = lightsOn ? ThemeColors.LightMint : ThemeColors.LightCoral;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(badgeGo, lightsOn ? ThemeColors.Emerald : ThemeColors.Crimson);

            TMP_Text bTmp = badgeGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            bTmp.transform.SetParent(badgeGo.transform, false);
            SetFullScreen(bTmp.rectTransform);
            bTmp.text = lightsOn ? "LIGHTS ON" : "LIGHTS OFF";
            bTmp.fontSize = 9.5f;
            bTmp.fontStyle = FontStyles.Bold;
            bTmp.alignment = TextAlignmentOptions.Center;
            bTmp.color = lightsOn ? ThemeColors.LightTextPositive : ThemeColors.LightTextDanger;
            bTmp.raycastTarget = false;

            // [H] KeyCap next to badge
            GameObject capGo = FindOrCreate(faceGo.transform, "KeyCapH");
            RectTransform capRt = capGo.GetComponent<RectTransform>();
            SetRect(capRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(94f, 0f), new Vector2(20f, 20f));
            capRt.pivot = new Vector2(0f, 0.5f);
            Image capImg = capGo.GetComponent<Image>() ?? capGo.AddComponent<Image>();
            capImg.sprite = StickerAssetFactory.GetKeyCap();
            capImg.color = ThemeColors.LightButter;
            capImg.type = Image.Type.Sliced;
            capImg.raycastTarget = false;
            StickerAssetFactory.ApplyKeyCapOutline(capGo, ThemeColors.Amber);

            TMP_Text capTmp = capGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            capTmp.transform.SetParent(capGo.transform, false);
            SetFullScreen(capTmp.rectTransform);
            capTmp.text = "H";
            capTmp.fontSize = 11f;
            capTmp.fontStyle = FontStyles.Bold;
            capTmp.alignment = TextAlignmentOptions.Center;
            capTmp.color = ThemeColors.LightTextInk;
            capTmp.raycastTarget = false;

            // VISIBILITY label & bar (Right half)
            GameObject visLabelGo = FindOrCreate(faceGo.transform, "VisLabel");
            RectTransform vlr = visLabelGo.GetComponent<RectTransform>();
            SetRect(vlr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -12f), new Vector2(84f, 12f));
            vlr.pivot = new Vector2(0f, 0.5f);
            TMP_Text vlTmp = visLabelGo.GetComponent<TMP_Text>() ?? visLabelGo.AddComponent<TextMeshProUGUI>();
            int visPercent = Mathf.RoundToInt(Mathf.Clamp01(visibility01) * 100f);
            vlTmp.text = $"VIS {visPercent}%";
            vlTmp.fontSize = 9.5f;
            vlTmp.characterSpacing = 0.8f;
            vlTmp.fontStyle = FontStyles.Bold;
            vlTmp.alignment = TextAlignmentOptions.Left;
            vlTmp.color = ThemeColors.LightTextMuted;
            vlTmp.raycastTarget = false;

            // Visibility Meter Bar
            GameObject meterGo = FindOrCreate(faceGo.transform, "VisMeter");
            RectTransform mr = meterGo.GetComponent<RectTransform>();
            SetRect(mr, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, -29f), new Vector2(84f, 9f));
            mr.pivot = new Vector2(0f, 0.5f);
            Image mTrackImg = meterGo.GetComponent<Image>() ?? meterGo.AddComponent<Image>();
            mTrackImg.sprite = StickerAssetFactory.GetProgressTrack();
            mTrackImg.color = ThemeColors.LightSkyMist;
            mTrackImg.type = Image.Type.Sliced;
            mTrackImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(meterGo, ThemeColors.SkyBlue);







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
            sImg.color = ThemeColors.LightCardShadow;
            sImg.type = Image.Type.Sliced;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // Face (Pastel Periwinkle-Lavender with crisp Lavender outline & Deep Violet bold text)
            GameObject faceGo = FindOrCreate(btnGo.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetButtonPrimary();
            fImg.color = ThemeColors.LightPrimaryLavender;
            fImg.type = Image.Type.Sliced;
            fImg.raycastTarget = true;
            StickerAssetFactory.ApplyButtonOutline(faceGo, ThemeColors.LightLavenderBorder, isPrimary: true);

            TMP_Text txtTmp = faceGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            txtTmp.transform.SetParent(faceGo.transform, false);
            SetFullScreen(txtTmp.rectTransform);
            txtTmp.text = label;
            txtTmp.fontSize = fontSize;
            txtTmp.fontStyle = FontStyles.Bold;
            txtTmp.alignment = TextAlignmentOptions.Center;
            txtTmp.color = ThemeColors.LightTextViolet;
            txtTmp.raycastTarget = false;

            Button btn = faceGo.GetComponent<Button>() ?? faceGo.AddComponent<Button>();
            btn.targetGraphic = fImg;
            btn.interactable = true;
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
            sticker.Configure(sr, fr, shadowDist, ThemeColors.LightPrimaryLavender, ThemeColors.LightTextViolet);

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
            sImg.color = ThemeColors.LightCardShadow;
            sImg.type = Image.Type.Sliced;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // Face (Pastel Sky Mist with 2px Sky Blue outline & Deep Ink text)
            GameObject faceGo = FindOrCreate(btnGo.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetButtonSecondary();
            fImg.color = ThemeColors.LightSkyMist;
            fImg.type = Image.Type.Sliced;
            fImg.raycastTarget = true;
            StickerAssetFactory.ApplyButtonOutline(faceGo, ThemeColors.SkyBlue, isPrimary: false);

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
                iImg.color = ThemeColors.MenuBabyPink;
                iImg.raycastTarget = false;

                TMP_Text iTmp = iconGo.GetComponentInChildren<TMP_Text>() ?? new GameObject("Symbol", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                iTmp.transform.SetParent(iconGo.transform, false);
                SetFullScreen(iTmp.rectTransform);
                iTmp.text = iconSymbol;
                iTmp.fontSize = fontSize;
                iTmp.fontStyle = FontStyles.Bold;
                iTmp.alignment = TextAlignmentOptions.Center;
                iTmp.color = ThemeColors.MenuBerryText;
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
            txtTmp.color = ThemeColors.LightTextInk;
            txtTmp.raycastTarget = false;

            Button btn = faceGo.GetComponent<Button>() ?? faceGo.AddComponent<Button>();
            btn.targetGraphic = fImg;
            btn.interactable = true;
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
            sticker.Configure(sr, fr, shadowDist, ThemeColors.LightSkyMist, ThemeColors.LightTextInk);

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

            // Soft frosted slate modal backdrop
            Image bg = modalRoot.GetComponent<Image>() ?? modalRoot.AddComponent<Image>();
            bg.sprite = null;
            bg.color = ThemeColors.LightModalBackdrop;
            bg.raycastTarget = true;

            // Centered Card container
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
            sImg.color = ThemeColors.LightCardShadow;
            sImg.type = Image.Type.Sliced;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // Card Face (Creamy Pearl White with 2px Pastel Rose outline)
            GameObject faceGo = FindOrCreate(cardGo.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardWidth, cardHeight));
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCard();
            fImg.color = ThemeColors.LightCardCream;
            fImg.type = Image.Type.Sliced;
            fImg.raycastTarget = true;
            StickerAssetFactory.ApplyCardOutline(faceGo, ThemeColors.MenuRoseOutline);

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
            tTmp.color = ThemeColors.LightTextInk;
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
            tTmp.color = ThemeColors.LightTextInk;
            tTmp.raycastTarget = false;







            // Star Row inside Pastel Butter Chip with 2px Amber outline
            GameObject chipGo = FindOrCreate(cardFace.transform, "StarChip");
            RectTransform cr = chipGo.GetComponent<RectTransform>();
            SetRect(cr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(124f, 30f));
            cr.pivot = new Vector2(0.5f, 0.5f);
            Image chipImg = chipGo.GetComponent<Image>() ?? chipGo.AddComponent<Image>();
            chipImg.sprite = StickerAssetFactory.GetChip();
            chipImg.color = ThemeColors.LightButter;
            chipImg.type = Image.Type.Sliced;
            chipImg.raycastTarget = false;
            StickerAssetFactory.ApplyChipOutline(chipGo, ThemeColors.Amber);

            // 3 stars
            float[] sx = { -34f, 0f, 34f };
            for (int s = 0; s < 3; s++)
            {
                GameObject sGo = FindOrCreate(chipGo.transform, $"Star_{s}");
                RectTransform sr = sGo.GetComponent<RectTransform>();
                SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(sx[s], 0f), new Vector2(20f, 20f));
                Image sImg = sGo.GetComponent<Image>() ?? sGo.AddComponent<Image>();
                sImg.sprite = MenuAssetProvider.GetStarFilled();
                sImg.color = s < stars ? ThemeColors.WarmGold : new Color32(0xCB, 0xD5, 0xE1, 0xFF);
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
            scTmp.color = ThemeColors.LightTextViolet;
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
            trTmp.color = ThemeColors.LightTextDanger;
            trTmp.raycastTarget = false;

            // 3. Pastel Sky Tip Container Card with 2px Sky Blue outline
            GameObject tipCardGo = FindOrCreate(cardFace.transform, "TipCard");
            RectTransform tcr = tipCardGo.GetComponent<RectTransform>();
            SetRect(tcr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(320f, 78f));
            tcr.pivot = new Vector2(0.5f, 1f);
            Image tcImg = tipCardGo.GetComponent<Image>() ?? tipCardGo.AddComponent<Image>();
            tcImg.sprite = StickerAssetFactory.GetCard();
            tcImg.color = ThemeColors.LightSkyMist;
            tcImg.type = Image.Type.Sliced;
            tcImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(tipCardGo, ThemeColors.SkyBlue);

            // Hint Text inside Tip Card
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
            hTmp.color = ThemeColors.LightTextInk;
            hTmp.raycastTarget = false;







            // 4. Side-by-side RETRY (Purple) and BACK TO MENU (White) buttons



            CreatePrimaryButton(cardFace.transform, "RetryButton", "RETRY", new Vector2(-78f, -180f), onRetry, new Vector2(146f, 38f), 14f);



            CreateSecondaryButton(cardFace.transform, "MenuButton", "BACK TO MENU", null, new Vector2(78f, -180f), onMenu, new Vector2(146f, 38f), 12.5f);







            return modalRoot;



        }







        #endregion

        #region Compact Two-Wheeler Side & Speedometer Alignment

        public static void AlignBikeSideWidgets(Transform parent)
        {
            if (parent == null) return;

            void PlaceBottomRight(string name, Vector2 pos, Vector2 size, float fontSize, Color bgColor, Color outlineColor, Color textColor)
            {
                Transform t = parent.Find(name);
                if (t == null) return;
                if (t is RectTransform rt)
                {
                    SetRect(rt, new Vector2(1f, 0f), new Vector2(1f, 0f), pos, size);
                    rt.pivot = new Vector2(1f, 0f);
                }
                Image img = t.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = StickerAssetFactory.GetPill();
                    img.type = Image.Type.Sliced;
                    img.color = bgColor;
                }
                StickerAssetFactory.ApplyPillOutline(t.gameObject, outlineColor);
                TMP_Text lbl = t.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null)
                {
                    lbl.fontSize = fontSize;
                    lbl.color = textColor;
                }
            }

            PlaceBottomRight("HudLeftIndicatorChip", new Vector2(-124f, 16f), new Vector2(102f, 34f), 11f, ThemeColors.LightCardCream, ThemeColors.SkyBlue, ThemeColors.LightTextInk);
            PlaceBottomRight("HudRightIndicatorChip", new Vector2(-16f, 16f), new Vector2(102f, 34f), 11f, ThemeColors.LightCardCream, ThemeColors.SkyBlue, ThemeColors.LightTextInk);
            Transform helmetT = parent.Find("HudHelmetButton");
            TMP_Text helmetLbl = helmetT != null ? helmetT.GetComponentInChildren<TMP_Text>(true) : null;
            bool helmetAlreadyOn = helmetLbl != null && helmetLbl.text != null && helmetLbl.text.Contains("ON");
            if (helmetAlreadyOn)
                PlaceBottomRight("HudHelmetButton", new Vector2(-16f, 56f), new Vector2(128f, 26f), 10.5f, ThemeColors.LightMint, ThemeColors.Emerald, ThemeColors.LightTextPositive);
            else
                PlaceBottomRight("HudHelmetButton", new Vector2(-16f, 56f), new Vector2(210f, 34f), 11.5f, ThemeColors.LightCoral, ThemeColors.Crimson, ThemeColors.LightTextDanger);
            PlaceBottomRight("HudHornButton", new Vector2(-16f, 96f), new Vector2(210f, 34f), 11.5f, ThemeColors.LightButter, ThemeColors.Amber, ThemeColors.LightTextWarning);

            Transform spShadow = parent.Find("BikeSpeedoShadow");
            if (spShadow is RectTransform spsRt)
            {
                SetRect(spsRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 12f), new Vector2(196f, 76f));
                spsRt.pivot = new Vector2(0f, 0f);
                Image shImg = spShadow.GetComponent<Image>();
                if (shImg != null) shImg.color = ThemeColors.LightCardShadow;
            }

            Transform spCard = parent.Find("BikeSpeedoCard");
            if (spCard is RectTransform spRt)
            {
                SetRect(spRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 16f), new Vector2(196f, 76f));
                spRt.pivot = new Vector2(0f, 0f);

                Image spImg = spCard.GetComponent<Image>();
                if (spImg != null)
                {
                    spImg.sprite = StickerAssetFactory.GetCard();
                    spImg.type = Image.Type.Sliced;
                    spImg.color = ThemeColors.LightCardCream;
                }
                StickerAssetFactory.ApplyCardOutline(spCard.gameObject, ThemeColors.SkyBlue);

                Transform valT = spCard.Find("SpeedVal");
                if (valT is RectTransform valRt)
                {
                    SetRect(valRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -8f), new Vector2(66f, 34f));
                    valRt.pivot = new Vector2(0f, 1f);
                    TMP_Text vt = valT.GetComponent<TMP_Text>();
                    if (vt != null)
                    {
                        vt.fontSize = 28f;
                        vt.alignment = TextAlignmentOptions.MidlineLeft;
                        vt.color = ThemeColors.LightTextInk;
                    }
                }

                Transform unitT = spCard.Find("Unit");
                if (unitT is RectTransform unitRt)
                {
                    SetRect(unitRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -18f), new Vector2(50f, 18f));
                    unitRt.pivot = new Vector2(0f, 1f);
                    TMP_Text ut = unitT.GetComponent<TMP_Text>();
                    if (ut != null)
                    {
                        ut.fontSize = 10.5f;
                        ut.alignment = TextAlignmentOptions.MidlineLeft;
                        ut.color = ThemeColors.LightTextMuted;
                    }
                }

                GameObject barGo = FindOrCreate(spCard, "SpeedBar");
                RectTransform barRt = barGo.GetComponent<RectTransform>();
                SetRect(barRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(118f, 9f));
                barRt.pivot = new Vector2(0f, 0f);
                Image barTrack = barGo.GetComponent<Image>() ?? barGo.AddComponent<Image>();
                barTrack.sprite = StickerAssetFactory.GetProgressTrack();
                barTrack.color = ThemeColors.LightSkyMist;
                barTrack.type = Image.Type.Sliced;
                barTrack.raycastTarget = false;
                StickerAssetFactory.ApplyPillOutline(barGo, ThemeColors.SkyBlue);

                GameObject fillGo = FindOrCreate(barGo.transform, "Fill");
                RectTransform fillRt = fillGo.GetComponent<RectTransform>();
                if (fillRt.anchorMax.x <= 0f && fillRt.anchorMin.x <= 0f)
                {
                    SetRect(fillRt, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
                }
                fillRt.pivot = new Vector2(0f, 0.5f);
                Image fillImg = fillGo.GetComponent<Image>() ?? fillGo.AddComponent<Image>();
                fillImg.sprite = StickerAssetFactory.GetProgressFill();
                if (fillImg.color == Color.white) fillImg.color = ThemeColors.Emerald;
                fillImg.type = Image.Type.Sliced;
                fillImg.raycastTarget = false;

                Transform limT = spCard.Find("Limit40Badge");
                if (limT is RectTransform limRt)
                {
                    SetRect(limRt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(44f, 44f));
                    limRt.pivot = new Vector2(1f, 0.5f);
                    Image limImg = limT.GetComponent<Image>();
                    if (limImg != null) { limImg.sprite = StickerAssetFactory.GetSpeedLimitSign(); limImg.color = Color.white; }
                    TMP_Text limTxt = limT.GetComponentInChildren<TMP_Text>(true);
                    if (limTxt != null) { limTxt.fontSize = 18f; limTxt.color = ThemeColors.Ink; }
                }
            }

            ScrubYellowBoxes(parent);
        }

        public static void StyleBikeHelmetPill(Image helmetBg, TMP_Text helmetTxt, bool equippedCompact, string text)
        {
            if (helmetBg != null)
            {
                helmetBg.color = equippedCompact ? ThemeColors.LightMint : ThemeColors.LightCoral;
                StickerAssetFactory.ApplyPillOutline(helmetBg.gameObject, equippedCompact ? ThemeColors.Emerald : ThemeColors.Crimson);
                if (helmetBg.rectTransform != null)
                {
                    helmetBg.rectTransform.anchorMin = new Vector2(1f, 0f);
                    helmetBg.rectTransform.anchorMax = new Vector2(1f, 0f);
                    helmetBg.rectTransform.pivot = new Vector2(1f, 0f);
                    helmetBg.rectTransform.anchoredPosition = new Vector2(-16f, 56f);
                    helmetBg.rectTransform.sizeDelta = equippedCompact ? new Vector2(128f, 26f) : new Vector2(210f, 34f);
                }
            }
            if (helmetTxt != null)
            {
                helmetTxt.text = text;
                helmetTxt.fontSize = equippedCompact ? 10.5f : 11.5f;
                helmetTxt.color = equippedCompact ? ThemeColors.LightTextPositive : ThemeColors.LightTextDanger;
            }
        }

        public static void StyleBikeSignalChip(Image chipBg, bool active)
        {
            if (chipBg == null) return;
            chipBg.color = active ? ThemeColors.LightButter : ThemeColors.LightCardCream;
            StickerAssetFactory.ApplyPillOutline(chipBg.gameObject, active ? ThemeColors.Amber : ThemeColors.SkyBlue);
            TMP_Text lbl = chipBg.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.color = active ? ThemeColors.LightTextWarning : ThemeColors.LightTextInk;
            }
        }

        public static void SyncCompactBikeHud(TMP_Text speedTxt, float kmh, float limitKmh)
        {
            if (speedTxt == null) return;
            int rounded = Mathf.RoundToInt(kmh);
            bool hasLimit = limitKmh > 0f;
            bool overLimit = hasLimit && kmh > limitKmh;
            bool nearLimit = hasLimit && !overLimit && kmh >= limitKmh * 0.85f;

            speedTxt.text = rounded.ToString();
            speedTxt.color = overLimit ? ThemeColors.Crimson : ThemeColors.LightTextInk;

            Transform card = speedTxt.transform.parent;
            if (card == null) return;
            Transform fillTr = card.Find("SpeedBar/Fill");
            if (fillTr == null)
            {
                AlignBikeSideWidgets(card.parent);
                fillTr = card.Find("SpeedBar/Fill");
            }
            if (fillTr is RectTransform fillRt)
            {
                float maxRef = hasLimit ? Mathf.Max(20f, limitKmh * 1.35f) : 80f;
                fillRt.anchorMax = new Vector2(Mathf.Clamp01(kmh / maxRef), 1f);
                Image fillImg = fillTr.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.color = overLimit ? ThemeColors.Crimson : (nearLimit ? ThemeColors.Amber : ThemeColors.Emerald);
                }
            }
        }

        #endregion

        #region Consistent Theme Scrubbing

        public static bool IsLegacyYellowColor(Color c)
        {
            return c.a > 0.1f && c.r > 0.85f && c.g > 0.78f && c.b < 0.35f;
        }

        public static bool IsLegacyDarkUIColor(Color c)
        {
            return c.a > 0.25f && c.r < 0.25f && c.g < 0.28f && c.b < 0.36f;
        }

        public static void RestyleCardNavy(GameObject host, Color? outlineColor = null)
        {
            if (host == null) return;
            Image img = host.GetComponent<Image>();
            if (img != null)
            {
                if (img.sprite == null) img.sprite = StickerAssetFactory.GetCard();
                img.type = Image.Type.Sliced;
                img.color = ThemeColors.LightCardCream;
            }
            Color effectiveOutline = (outlineColor.HasValue && outlineColor.Value != ThemeColors.WarmGold)
                ? outlineColor.Value
                : ThemeColors.SkyBlue;
            StickerAssetFactory.ApplyCardOutline(host, effectiveOutline);

            // Convert child dark sub-panels/tracks and shadows to light pastel surfaces
            Image[] childImgs = host.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < childImgs.Length; i++)
            {
                Image ci = childImgs[i];
                if (ci == null || ci == img) continue;
                string cl = ci.gameObject.name.ToLowerInvariant();
                if (cl.Contains("outline") || cl.Contains("border") || cl.Contains("fill") ||
                    cl.Contains("star") || cl.Contains("sign") || cl.Contains("blip") || cl.Contains("marker"))
                    continue;
                if (cl.Contains("shadow"))
                {
                    ci.color = ThemeColors.LightCardShadow;
                    continue;
                }
                if (IsLegacyDarkUIColor(ci.color) || IsLegacyYellowColor(ci.color))
                {
                    ci.color = cl.Contains("pill") || cl.Contains("badge") ? ThemeColors.LightLavender : ThemeColors.LightSkyMist;
                }
            }

            UpgradeLightCardTextToInk(host.transform);
        }

        public static void UpgradeDarkTextToLight(Transform root)
        {
            UpgradeLightCardTextToInk(root);
        }

        public static void UpgradeLightCardTextToInk(Transform root)
        {
            if (root == null) return;
            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text t = texts[i];
                if (t == null) continue;
                string n = t.gameObject.name.ToLowerInvariant();
                if (n.Contains("limit")) continue;

                // Keep semantic vivid/dark text intact on colored semantic badges/status pills
                Transform p = t.transform.parent;
                if (p != null)
                {
                    Image pImg = p.GetComponent<Image>();
                    if (pImg != null && pImg.color.a > 0.4f)
                    {
                        Color pc = pImg.color;
                        bool isSolidDarkBadge = pc.r < 0.30f && pc.g < 0.35f && pc.b < 0.45f;
                        bool isSemanticSolid = (pc == ThemeColors.Emerald || pc == ThemeColors.Crimson || pc == ThemeColors.ElectricIndigo);
                        if (isSolidDarkBadge || isSemanticSolid) continue;
                    }
                }

                Color col = t.color;
                // Convert pale white / cool grey / bright yellow text to crisp dark ink on light cards
                bool isPaleOrYellow = (col.r > 0.72f && col.g > 0.72f && col.b > 0.75f) ||
                                      (col.r > 0.85f && col.g > 0.70f && col.b < 0.30f);
                if (isPaleOrYellow)
                {
                    t.color = (n.Contains("sub") || n.Contains("lbl") || n.Contains("label") || n.Contains("unit") || n.Contains("wind") || n.Contains("wait"))
                        ? ThemeColors.LightTextMuted
                        : ThemeColors.LightTextInk;
                }
            }
        }

        /// <summary>
        /// Sweeps a UI Canvas/HUD hierarchy and replaces any legacy bright-yellow or dark-navy UI boxes
        /// with the unified Light Pastel Theme (Creamy Pearl White / Sky Mist / Lavender / Soft Rose)
        /// while preserving semantic status accents, stars, and world/sign indicators.
        /// </summary>
        public static void ScrubYellowBoxes(Transform root)
        {
            if (root == null) return;
            Canvas canvas = root.GetComponentInParent<Canvas>() ?? root.GetComponent<Canvas>();
            Transform searchRoot = canvas != null ? canvas.transform : root;

            Image[] images = searchRoot.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Image img = images[i];
                if (img == null) continue;
                bool isLegacyYellow = IsLegacyYellowColor(img.color);
                bool isLegacyDark = IsLegacyDarkUIColor(img.color);
                if (!isLegacyYellow && !isLegacyDark) continue;

                string name = img.gameObject.name;
                string lower = name.ToLowerInvariant();

                // Skip intentional shadows/backdrops/outlines/fills/signs/minimap lines/blips
                if (lower.Contains("star") || lower.Contains("nexttag") || lower.Contains("outline") ||
                    lower.Contains("border") || lower.Contains("fill") || lower.Contains("blip") ||
                    lower.Contains("marker") || lower.Contains("waypoint") || lower.Contains("countdown") ||
                    lower.Contains("road") || lower.Contains("track_") || lower.Contains("heading") ||
                    lower.Contains("pin") || lower.Contains("mark") || lower.Contains("sign") ||
                    lower.Contains("backdrop") || lower.Contains("overlay") || lower.Contains("ribbon"))
                {
                    continue;
                }

                if (lower.Contains("shadow"))
                {
                    img.color = ThemeColors.LightCardShadow;
                    continue;
                }

                RectTransform rt = img.rectTransform;
                float w = rt != null ? Mathf.Abs(rt.rect.width) : 0f;
                float h = rt != null ? Mathf.Abs(rt.rect.height) : 0f;
                if (w < 1f && rt != null) w = Mathf.Abs(rt.sizeDelta.x);
                if (h < 1f && rt != null) h = Mathf.Abs(rt.sizeDelta.y);

                // Check full-screen modal backdrop vs actual full-screen backgrounds
                bool isFullScreenBg = lower == "background" || (rt != null && rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && w < 1f);
                if (isFullScreenBg)
                {
                    if (lower.Contains("modal") || lower.Contains("panel"))
                    {
                        img.color = ThemeColors.LightModalBackdrop;
                    }
                    else
                    {
                        img.sprite = null;
                        img.color = ThemeColors.LightSkyMist;
                    }
                    continue;
                }

                // Skip tiny decorative icons unless explicitly named as a card/box/panel/speedo/pill/track
                bool explicitBox = lower.Contains("card") || lower.Contains("panel") || lower.Contains("modal") ||
                                   lower.Contains("speedo") || lower.Contains("banner") || lower.Contains("controls") ||
                                   lower.Contains("face") || lower.Contains("telemetry") || lower.Contains("box") ||
                                   lower.Contains("pill") || lower.Contains("chip") || lower.Contains("trough") ||
                                   lower.Contains("barbg") || lower.Contains("gripbg") || lower.Contains("safebg") ||
                                   lower.Contains("routebg") || lower.Contains("focusbarbg") || lower.Contains("minimap");
                if (!explicitBox && w < 70f && h < 45f) continue;

                // Determine whether this is an inner surface ("Face") or primary card/panel
                bool isFace = lower == "face" && img.transform.parent != null;
                Transform targetHost = isFace ? img.transform.parent : img.transform;
                string hostLower = targetHost.name.ToLowerInvariant();
                if (hostLower.Contains("nexttag") || hostLower.Contains("star"))
                {
                    continue;
                }

                if (lower.Contains("minimap"))
                {
                    img.color = ThemeColors.LightMinimapBg;
                    StickerAssetFactory.ApplyCardOutline(img.gameObject, ThemeColors.SkyBlue);
                    continue;
                }

                if (lower.Contains("trough") || lower.Contains("barbg") || lower.Contains("gripbg") ||
                    lower.Contains("safebg") || lower.Contains("routebg") || lower.Contains("focusbarbg") ||
                    lower.Contains("speedbar"))
                {
                    img.color = ThemeColors.LightSkyMist;
                    continue;
                }

                if (lower.Contains("pill") || hostLower.Contains("pill"))
                {
                    img.color = ThemeColors.LightLavender;
                    StickerAssetFactory.ApplyPillOutline(img.gameObject, ThemeColors.LightLavenderBorder);
                    UpgradeLightCardTextToInk(img.transform);
                    continue;
                }

                // If button face, style as LightPrimaryLavender (primary) or LightSkyMist (secondary); otherwise LightCardCream
                Button btn = img.GetComponent<Button>() ?? (isFace ? img.transform.parent.GetComponent<Button>() : null);
                if (btn != null)
                {
                    bool isSecondary = hostLower.Contains("retry") || hostLower.Contains("replay") ||
                                       hostLower.Contains("menu") || hostLower.Contains("restart") ||
                                       hostLower.Contains("ignore") || hostLower.Contains("ped") ||
                                       hostLower.Contains("chip") || hostLower.Contains("pause");
                    img.color = isSecondary ? ThemeColors.LightSkyMist : ThemeColors.LightPrimaryLavender;
                    if (w > 56f && h > 26f)
                    {
                        StickerAssetFactory.ApplyButtonOutline(
                            img.gameObject,
                            isSecondary ? ThemeColors.SkyBlue : ThemeColors.LightLavenderBorder,
                            isPrimary: !isSecondary);
                    }
                }
                else
                {
                    img.color = ThemeColors.LightCardCream;
                    if (w >= 95f && h >= 40f)
                    {
                        Color borderCol = hostLower.Contains("telemetry") || hostLower.Contains("control") || hostLower.Contains("speedo") || hostLower.Contains("score")
                            ? ThemeColors.SkyBlue
                            : ThemeColors.MenuRoseOutline;
                        StickerAssetFactory.ApplyCardOutline(img.gameObject, borderCol);
                    }
                }

                UpgradeLightCardTextToInk(targetHost);
            }
        }

        #endregion

    }



}



