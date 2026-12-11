using System;
using TrafficTown2D.Core;
using TrafficTown2D.Audio;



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



            float cardWidth = 348f;
            int count = (objectives != null && objectives.Length > 0) ? objectives.Length : 0;
            float listHeight = count <= 1 ? 56f : (count == 2 ? 78f : (count == 3 ? 98f : (count * 28f + 4f)));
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

            // 3b. Live In-Game Star Rating Chip (top-right of Mission Card)
            int completedMissions = 0;
            if (goalStatuses != null)
            {
                for (int i = 0; i < goalStatuses.Length; i++)
                {
                    if (goalStatuses[i] == 1) completedMissions++;
                }
            }
            int totalMissionsForStars = (goalStatuses != null && goalStatuses.Length > 0) ? goalStatuses.Length : Mathf.Max(1, count);
            int liveStars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedMissions, totalMissionsForStars);

            GameObject liveStarChip = FindOrCreate(faceGo.transform, "LiveStarChip");
            RectTransform lscr = liveStarChip.GetComponent<RectTransform>();
            SetRect(lscr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-12f, -10f), new Vector2(82f, 20f));
            lscr.pivot = new Vector2(1f, 1f);
            Image lscImg = liveStarChip.GetComponent<Image>() ?? liveStarChip.AddComponent<Image>();
            lscImg.sprite = StickerAssetFactory.GetChip();
            lscImg.color = ThemeColors.LightButter;
            lscImg.type = Image.Type.Sliced;
            lscImg.raycastTarget = false;
            StickerAssetFactory.ApplyChipOutline(liveStarChip, ThemeColors.Amber);

            float[] starOffsets = { -22f, 0f, 22f };
            for (int s = 0; s < 3; s++)
            {
                GameObject sGo = FindOrCreate(liveStarChip.transform, $"Star_{s}");
                RectTransform sRt = sGo.GetComponent<RectTransform>();
                SetRect(sRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(starOffsets[s], 0f), new Vector2(13f, 13f));
                Image starImg = sGo.GetComponent<Image>() ?? sGo.AddComponent<Image>();
                starImg.sprite = MenuAssetProvider.GetStarFilled();
                starImg.color = s < liveStars ? ThemeColors.WarmGold : new Color32(0xCB, 0xD5, 0xE1, 0xFF);
                starImg.raycastTarget = false;
            }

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
                    txtTmp.fontSizeMin = 9.5f;
                    txtTmp.fontSizeMax = 11.5f;
                    txtTmp.enableAutoSizing = true;
                    txtTmp.lineSpacing = 1.1f;
                    txtTmp.margin = Vector4.zero;
                    txtTmp.enableWordWrapping = true;
                    txtTmp.overflowMode = TextOverflowModes.Overflow;
                    txtTmp.fontStyle = FontStyles.Normal;
                    txtTmp.alignment = TextAlignmentOptions.TopLeft;
                    txtTmp.color = ThemeColors.LightTextInk;
                    txtTmp.raycastTarget = false;
                }
                else
                {
                    // 2 to 5 objectives: wrapped rows with generous height so text never clips mid-word
                    float itemHeight = count == 2 ? 36f : (count == 3 ? 30f : 26f);
                    float stepY = count == 2 ? -40f : (count == 3 ? -33f : -28f);
                    float boxSize = count <= 2 ? 18f : (count == 3 ? 16f : 14f);
                    float fontSize = count == 2 ? 12f : (count == 3 ? 11f : 10.5f);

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
                        txtTmp.fontSizeMin = 9f;
                        txtTmp.fontSizeMax = fontSize;
                        txtTmp.enableAutoSizing = true;
                        txtTmp.fontStyle = FontStyles.Normal;
                        txtTmp.margin = Vector4.zero;
                        txtTmp.enableWordWrapping = true;
                        txtTmp.overflowMode = TextOverflowModes.Overflow;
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

            string sig = $"{pillText}|{titleText}|{string.Join("|", objectives ?? System.Array.Empty<string>())}";
            MissionCardPulseHighlighter pulse = cardRoot.GetComponent<MissionCardPulseHighlighter>() ?? cardRoot.AddComponent<MissionCardPulseHighlighter>();
            pulse.NotifySignature(sig, cardRt, faceGo);

            return cardRt;
        }

        private sealed class MissionCardPulseHighlighter : MonoBehaviour
        {
            private string lastSignature;
            private Coroutine pulseRoutine;

            public void NotifySignature(string sig, RectTransform cardRt, GameObject faceGo)
            {
                if (string.IsNullOrEmpty(sig)) return;
                if (lastSignature == null)
                {
                    lastSignature = sig;
                    return;
                }
                if (lastSignature == sig) return;

                lastSignature = sig;
                if (!gameObject.activeInHierarchy || cardRt == null) return;
                if (pulseRoutine != null) StopCoroutine(pulseRoutine);
                pulseRoutine = StartCoroutine(PulseRoutine(cardRt, faceGo));
            }

            private System.Collections.IEnumerator PulseRoutine(RectTransform cardRt, GameObject faceGo)
            {
                const float duration = 1.2f;
                float elapsed = 0f;
                Color goldGlow = new Color32(0xFA, 0xCC, 0x15, 0xFF);
                Color pinkGlow = new Color32(0xEC, 0x48, 0x99, 0xFF);

                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float bounce = Mathf.Sin(t * Mathf.PI);
                    float s = 1f + 0.06f * bounce;
                    if (cardRt != null) cardRt.localScale = new Vector3(s, s, 1f);

                    if (faceGo != null)
                    {
                        Color glow = Color.Lerp(goldGlow, pinkGlow, 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 3f));
                        StickerAssetFactory.ApplyCardOutline(faceGo, glow);
                    }
                    yield return null;
                }

                if (cardRt != null) cardRt.localScale = Vector3.one;
                if (faceGo != null) StickerAssetFactory.ApplyCardOutline(faceGo, ThemeColors.SkyBlue);
                pulseRoutine = null;
            }
        }



        #endregion




        #region Top-Right Score & Safety Card



        public static RectTransform EnsureScoreAndMeterCard(Transform parent, int score, float meterFill01, bool isNightVisibility = false)



        {



            HideLegacyHUD(parent);







            GameObject cardRoot = FindOrCreate(parent, "StickerScoreCard");
            RectTransform cardRt = cardRoot.GetComponent<RectTransform>();
            SetRect(cardRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-96f, -16f), new Vector2(226f, 48f));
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
            if (parent != null)
            {
                Canvas parentCanvas = parent.GetComponentInParent<Canvas>();
                if (parentCanvas != null)
                {
                    GraphicRaycaster gr = parentCanvas.GetComponent<GraphicRaycaster>() ?? parentCanvas.gameObject.AddComponent<GraphicRaycaster>();
                    gr.enabled = true;
                }
            }

            RectTransform pr = pauseRoot.GetComponent<RectTransform>();
            SetRect(pr, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(72f, 72f));
            pr.pivot = new Vector2(1f, 1f);
            pauseRoot.transform.SetAsLastSibling();

            // Shadow
            GameObject shadowGo = FindOrCreate(pauseRoot.transform, "Shadow");
            RectTransform sr = shadowGo.GetComponent<RectTransform>();
            SetRect(sr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -5f), new Vector2(72f, 72f));
            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCircleShadow();
            sImg.color = ThemeColors.LightCardShadow;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            // Face (Creamy Pearl White with 2px Pastel Rose outline)
            GameObject faceGo = FindOrCreate(pauseRoot.transform, "Face");
            RectTransform fr = faceGo.GetComponent<RectTransform>();
            SetRect(fr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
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
            iconTmp.fontSize = 24;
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

            PauseButtonGuardian guardian = pauseRoot.GetComponent<PauseButtonGuardian>() ?? pauseRoot.AddComponent<PauseButtonGuardian>();
            guardian.Configure(onClick);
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

#if UNITY_ANDROID
            if (Application.isMobilePlatform || Application.platform == RuntimePlatform.Android)
            {
                Transform existingHints = parent != null ? parent.Find("KeyCapHintsRow") : null;
                if (existingHints != null) existingHints.gameObject.SetActive(false);
                return;
            }
#endif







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
            if (SemicircularSpeedometerUI.ShouldShowForScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
            {
                cardRoot.SetActive(false);
                return cardRt;
            }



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



            // Compact Night Status pill-card positioned cleanly above Bottom-Left Speedometer (y >= 100px, preserving mobile lift)
            GameObject cardRoot = FindOrCreate(parent, "StickerNightStatusCard");
            RectTransform cardRt = cardRoot.GetComponent<RectTransform>();
            float preservedY = cardRt.anchoredPosition.y > 100f ? cardRt.anchoredPosition.y : 100f;
            SetRect(cardRt, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, preservedY), new Vector2(212f, 44f));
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
            capTmp.text = "L";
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
            GameInputHelper.ResetAllVirtualInputs();
            var (modalRoot, cardFace) = CreateModalBase(parent, "StickerPauseModal", 395f, 360f);

            // Title: "PAUSED"
            GameObject titleGo = FindOrCreate(cardFace.transform, "Title");
            RectTransform tr = titleGo.GetComponent<RectTransform>();
            SetRect(tr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(300f, 28f));
            tr.pivot = new Vector2(0.5f, 0.5f);

            TMP_Text tTmp = titleGo.GetComponent<TMP_Text>() ?? titleGo.AddComponent<TextMeshProUGUI>();
            tTmp.text = "PAUSED";
            tTmp.fontSize = 22;
            tTmp.fontStyle = FontStyles.Bold;
            tTmp.alignment = TextAlignmentOptions.Center;
            tTmp.color = ThemeColors.LightTextInk;
            tTmp.raycastTarget = false;

            // Embedded Audio Controls (Music Volume slider + -/+ + Sound ON/OFF)
            BuildAudioSettingsSection(cardFace.transform, "PauseAudio", -52f, 300f);

            // Stacked compact buttons (280px wide) — always restore Time.timeScale & clear touch holds:
            Action safeResume = () => { Time.timeScale = 1f; GameInputHelper.ResetAllVirtualInputs(); onResume?.Invoke(); };
            Action safeRestart = () => { Time.timeScale = 1f; GameInputHelper.ResetAllVirtualInputs(); onRestart?.Invoke(); };
            Action safeMenu = () => { Time.timeScale = 1f; GameInputHelper.ResetAllVirtualInputs(); onMenu?.Invoke(); };

            CreatePrimaryButton(cardFace.transform, "ResumeButton", "RESUME", new Vector2(0f, -196f), safeResume, new Vector2(280f, 38f), 15f);
            CreateSecondaryButton(cardFace.transform, "SettingsButton", "SETTINGS", null, new Vector2(0f, -244f), () => ShowSettingsModal(parent), new Vector2(280f, 36f), 13.5f);
            CreateSecondaryButton(cardFace.transform, "RestartButton", "RESTART LEVEL", null, new Vector2(0f, -288f), safeRestart, new Vector2(280f, 36f), 13.5f);
            CreateSecondaryButton(cardFace.transform, "MenuButton", "BACK TO MENU", null, new Vector2(0f, -334f), safeMenu, new Vector2(280f, 36f), 13.5f);

            return modalRoot;
        }







        public static GameObject CreateWinModal(Transform parent, int score, int stars, Action onNext, Action onRetry, Action onMenu)

        {

            return CreateWinModal(parent, score, stars, 5, 5, onNext, onRetry, onMenu);

        }



        public static GameObject CreateWinModal(Transform parent, int score, int stars, int completedMissions, int totalMissions, Action onNext, Action onRetry, Action onMenu)

        {

            stars = TrafficTown2D.Gameplay.ScoreManager.EvaluateMissionStars(completedMissions, totalMissions);
            bool canAdvance = stars >= 2;

            if (!canAdvance)
            {
                int currentLevel = TrafficTown2D.Core.SceneLoader.GetCurrentLevelNumber();
                if (stars >= 1 && currentLevel > 0)
                {
                    TrafficTown2D.Gameplay.LevelProgressManager.SaveLevelStars(currentLevel, stars, score);
                }
                string failMsg = TrafficTown2D.Gameplay.LevelProgressManager.BuildFailSummaryMessage(stars, completedMissions, totalMissions);
                return CreateFailModal(parent, failMsg, onRetry, onMenu);
            }



            var (modalRoot, cardFace) = CreateModalBase(parent, "StickerWinModal", 240f, 360f);







            // Title: "LEVEL COMPLETE!"



            GameObject titleGo = FindOrCreate(cardFace.transform, "Title");



            RectTransform tr = titleGo.GetComponent<RectTransform>();



            SetRect(tr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(320f, 26f));



            tr.pivot = new Vector2(0.5f, 0.5f);



            TMP_Text tTmp = titleGo.GetComponent<TMP_Text>() ?? titleGo.AddComponent<TextMeshProUGUI>();



            tTmp.text = stars >= 3 ? "LEVEL COMPLETE!" : (stars == 2 ? "GOOD JOB! (2 STARS)" : "PASSED! (1 STAR)");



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
            const float cardWidth = 420f;
            const float tipWidth = 376f;
            const float tipTextWidth = 336f; // 376 - 20px left - 20px right padding
            const float tipTopOffset = 58f;
            const float minTipHeight = 108f;

            string safeHint = string.IsNullOrEmpty(hint) ? "Remember to follow road safety rules!" : hint;

            var (modalRoot, cardFace) = CreateModalBase(parent, "StickerFailModal", 290f, cardWidth);

            // 1. Stop Red Badge "TRY AGAIN"
            GameObject badgeGo = FindOrCreate(cardFace.transform, "FailBadge");
            RectTransform br = badgeGo.GetComponent<RectTransform>();
            SetRect(br, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(128f, 24f));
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
            SetRect(tr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -43f), new Vector2(360f, 22f));
            tr.pivot = new Vector2(0.5f, 0.5f);
            TMP_Text trTmp = titleGo.GetComponent<TMP_Text>() ?? titleGo.AddComponent<TextMeshProUGUI>();
            trTmp.text = "ROAD SAFETY TIP";
            trTmp.fontSize = 15f;
            trTmp.fontStyle = FontStyles.Bold;
            trTmp.alignment = TextAlignmentOptions.Center;
            trTmp.color = ThemeColors.LightTextDanger;
            trTmp.raycastTarget = false;

            // 3. Pastel Sky Tip Container Card with 2px Sky Blue outline & VerticalLayoutGroup padding
            GameObject tipCardGo = FindOrCreate(cardFace.transform, "TipCard");
            RectTransform tcr = tipCardGo.GetComponent<RectTransform>();
            SetRect(tcr, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -tipTopOffset), new Vector2(tipWidth, minTipHeight));
            tcr.pivot = new Vector2(0.5f, 1f);
            Image tcImg = tipCardGo.GetComponent<Image>() ?? tipCardGo.AddComponent<Image>();
            tcImg.sprite = StickerAssetFactory.GetCard();
            tcImg.color = ThemeColors.LightSkyMist;
            tcImg.type = Image.Type.Sliced;
            tcImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(tipCardGo, ThemeColors.SkyBlue);

            VerticalLayoutGroup tipVlg = tipCardGo.GetComponent<VerticalLayoutGroup>() ?? tipCardGo.AddComponent<VerticalLayoutGroup>();
            tipVlg.padding = new RectOffset(20, 20, 16, 16);
            tipVlg.spacing = 6f;
            tipVlg.childAlignment = TextAnchor.MiddleCenter;
            tipVlg.childControlWidth = true;
            tipVlg.childControlHeight = true;
            tipVlg.childForceExpandWidth = true;
            tipVlg.childForceExpandHeight = false;

            // Hint Text inside Tip Card with wrapping, auto-size safety net, and explicit margins
            GameObject hintGo = FindOrCreate(tipCardGo.transform, "HintText");
            RectTransform hr = hintGo.GetComponent<RectTransform>();
            SetRect(hr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(tipTextWidth, minTipHeight - 32f));
            hr.pivot = new Vector2(0.5f, 0.5f);
            TMP_Text hTmp = hintGo.GetComponent<TMP_Text>() ?? hintGo.AddComponent<TextMeshProUGUI>();
            hTmp.text = safeHint;
            hTmp.fontSize = 14.5f;
            hTmp.enableAutoSizing = true;
            hTmp.fontSizeMin = 12f;
            hTmp.fontSizeMax = 15.5f;
            hTmp.lineSpacing = 1.12f;
            hTmp.textWrappingMode = TextWrappingModes.Normal;
            hTmp.overflowMode = TextOverflowModes.Overflow;
            hTmp.fontStyle = FontStyles.Normal;
            hTmp.alignment = TextAlignmentOptions.Center;
            hTmp.color = ThemeColors.LightTextInk;
            hTmp.raycastTarget = false;

            // Compute exact wrapped text height so the sky-blue box and outer card grow cleanly to fit
            hTmp.ForceMeshUpdate();
            float preferredTextHeight = hTmp.GetPreferredValues(safeHint, tipTextWidth, 0f).y;
            float tipHeight = Mathf.Clamp(Mathf.Ceil(preferredTextHeight) + 34f, minTipHeight, 280f);
            tcr.sizeDelta = new Vector2(tipWidth, tipHeight);
            hr.sizeDelta = new Vector2(tipTextWidth, tipHeight - 32f);

            LayoutElement hintLe = hintGo.GetComponent<LayoutElement>() ?? hintGo.AddComponent<LayoutElement>();
            hintLe.minHeight = tipHeight - 32f;
            hintLe.preferredHeight = tipHeight - 32f;

            // Resize outer Card, Shadow, and Face to match dynamic tip height + bottom button row
            float buttonCenterY = -(tipTopOffset + tipHeight + 34f);
            float cardHeight = tipTopOffset + tipHeight + 74f;
            Transform cardTr = cardFace.parent;
            if (cardTr != null)
            {
                RectTransform cardRt = cardTr.GetComponent<RectTransform>();
                if (cardRt != null) cardRt.sizeDelta = new Vector2(cardWidth, cardHeight);
                Transform shadowTr = cardTr.Find("Shadow");
                if (shadowTr != null)
                {
                    RectTransform shadowRt = shadowTr.GetComponent<RectTransform>();
                    if (shadowRt != null) shadowRt.sizeDelta = new Vector2(cardWidth, cardHeight);
                }
            }
            cardFace.sizeDelta = new Vector2(cardWidth, cardHeight);

            // 4. Side-by-side RETRY (Purple) and BACK TO MENU (White) buttons cleanly below TipCard
            CreatePrimaryButton(cardFace.transform, "RetryButton", "RETRY", new Vector2(-88f, buttonCenterY), onRetry, new Vector2(162f, 40f), 14f);
            CreateSecondaryButton(cardFace.transform, "MenuButton", "BACK TO MENU", null, new Vector2(88f, buttonCenterY), onMenu, new Vector2(162f, 40f), 12.5f);

            return modalRoot;
        }







        #endregion


        #region Compact Two-Wheeler Side & Speedometer Alignment

        public static void AlignBikeSideWidgets(Transform parent)
        {
            if (parent == null) return;

            string[] legacyBikeWidgets =
            {
                "HudLeftIndicatorChip", "HudRightIndicatorChip", "HudHelmetButton", "HudHornButton",
                "BikeSpeedoShadow", "BikeSpeedoCard", "BikeLimitSign"
            };
            for (int i = 0; i < legacyBikeWidgets.Length; i++)
            {
                Transform t = parent.Find(legacyBikeWidgets[i]);
                if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false);
            }

            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int c = 0; c < canvases.Length; c++)
            {
                if (canvases[c] == null) continue;
                Transform cTr = canvases[c].transform;
                for (int i = 0; i < legacyBikeWidgets.Length; i++)
                {
                    Transform t = cTr.Find(legacyBikeWidgets[i]);
                    if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false);
                }
            }

            if (false)
            {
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

        #region Settings Modal (Main Menu & Pause Menu)

        public static GameObject ShowSettingsModal(Transform parent)
        {
            if (parent == null) return null;

            Color warmWhite = new Color32(0xFF, 0xF8, 0xFA, 0xFF);
            Color blushSub = new Color32(0xFF, 0xE4, 0xEC, 0xFF);
            Color roseMagenta = new Color32(0xEC, 0x48, 0x99, 0xFF);
            Color roseBorder = new Color32(0xF4, 0x72, 0xB6, 0xFF);
            Color deepPlum = new Color32(0x2A, 0x14, 0x38, 0xFF);
            Color textLight = Color.white;
            Color mutedPlum = new Color32(0x83, 0x4E, 0x67, 0xFF);

            GameObject modalRoot = FindOrCreate(parent, "StickerSettingsModal");
            SetFullScreen(modalRoot.GetComponent<RectTransform>());
            Image bg = modalRoot.GetComponent<Image>() ?? modalRoot.AddComponent<Image>();
            bg.sprite = null;
            bg.color = new Color32(0x2A, 0x14, 0x38, 0x5A);
            bg.raycastTarget = true;

            float cardW = 560f;
            float cardH = 690f;

            GameObject cardGo = FindOrCreate(modalRoot.transform, "Card");
            RectTransform cr = cardGo.GetComponent<RectTransform>();
            SetRect(cr, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardW, cardH));
            cr.pivot = new Vector2(0.5f, 0.5f);
            float availH = (parent is RectTransform prt && prt.rect.height > 100f) ? prt.rect.height : Screen.height;
            float uiScale = Mathf.Clamp((availH * 0.88f) / cardH, 0.95f, 1.45f);
            cr.localScale = new Vector3(uiScale, uiScale, 1f);

            GameObject shadowGo = FindOrCreate(cardGo.transform, "Shadow");
            SetRect(shadowGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(cardW, cardH));
            Image sImg = shadowGo.GetComponent<Image>() ?? shadowGo.AddComponent<Image>();
            sImg.sprite = StickerAssetFactory.GetCardShadow();
            sImg.color = new Color32(0xF4, 0x72, 0xB6, 0x66);
            sImg.type = Image.Type.Sliced;
            sImg.raycastTarget = false;
            shadowGo.transform.SetAsFirstSibling();

            GameObject faceGo = FindOrCreate(cardGo.transform, "Face");
            SetRect(faceGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cardW, cardH));
            Image fImg = faceGo.GetComponent<Image>() ?? faceGo.AddComponent<Image>();
            fImg.sprite = StickerAssetFactory.GetCard();
            fImg.color = warmWhite;
            fImg.type = Image.Type.Sliced;
            fImg.raycastTarget = true;
            StickerAssetFactory.ApplyCardOutline(faceGo, roseBorder);

            TMP_Text title = CreateSettingsText(faceGo.transform, "Title", "SETTINGS", 32f, FontStyles.Bold, roseMagenta, TextAlignmentOptions.Center, new Vector2(0f, -34f), new Vector2(490f, 42f));
            title.raycastTarget = false;

            // 1. HUD Control Type
            CreateSettingsText(faceGo.transform, "ModeLabel", "HUD CONTROL MODE", 15f, FontStyles.Bold, mutedPlum, TextAlignmentOptions.Left, new Vector2(-120f, -88f), new Vector2(260f, 26f));

            Button btnModeButtons = CreateSettingsButton(faceGo.transform, "BtnModeButtons", "DIRECTION BUTTONS", new Vector2(-125f, -132f), new Vector2(236f, 54f), 15.5f);
            Button btnModeWheel = CreateSettingsButton(faceGo.transform, "BtnModeWheel", "STEERING WHEEL", new Vector2(125f, -132f), new Vector2(236f, 54f), 15.5f);

            // 2. Control Side Swap
            CreateSettingsText(faceGo.transform, "SideLabel", "CONTROL SIDE LAYOUT", 15f, FontStyles.Bold, mutedPlum, TextAlignmentOptions.Left, new Vector2(-120f, -188f), new Vector2(260f, 26f));
            Button btnSwapSides = CreateSettingsButton(faceGo.transform, "BtnSwapSides", "STANDARD (STEER LEFT | PEDALS RIGHT)", new Vector2(0f, -232f), new Vector2(486f, 54f), 15.5f);

            // 3. Audio Controls (Game Sound ON/OFF + Music Volume Slider & -/+)
            BuildAudioSettingsSection(faceGo.transform, "SettingsAudio", -274f, 486f);

            // 4. Steering Sensitivity Slider
            CreateSettingsText(faceGo.transform, "SensLabel", "STEERING SENSITIVITY", 15f, FontStyles.Bold, mutedPlum, TextAlignmentOptions.Left, new Vector2(-120f, -432f), new Vector2(260f, 26f));
            TMP_Text sensValueText = CreateSettingsText(faceGo.transform, "SensValue", "1.0x", 18f, FontStyles.Bold, roseMagenta, TextAlignmentOptions.Right, new Vector2(180f, -432f), new Vector2(120f, 26f));

            Slider sensSlider = CreateSettingsSlider(faceGo.transform, "SensSlider", new Vector2(0f, -472f), new Vector2(480f, 32f), blushSub, roseMagenta);
            sensSlider.minValue = 0.5f;
            sensSlider.maxValue = 2.0f;
            sensSlider.SetValueWithoutNotify(GameSettingsManager.SteeringSensitivity);

            Action refreshVisuals = () =>
            {
                bool isButtons = GameSettingsManager.ControlMode == HUDControlMode.DirectionButtons;
                StyleSettingsToggle(btnModeButtons, isButtons, roseMagenta, textLight, blushSub, deepPlum);
                StyleSettingsToggle(btnModeWheel, !isButtons, roseMagenta, textLight, blushSub, deepPlum);

                bool swapped = GameSettingsManager.SwapControlSides;
                btnSwapSides.GetComponentInChildren<TMP_Text>(true).text = swapped
                    ? "SWAPPED (PEDALS LEFT | STEER RIGHT)"
                    : "STANDARD (STEER LEFT | PEDALS RIGHT)";
                StyleSettingsToggle(btnSwapSides, swapped, roseMagenta, textLight, blushSub, deepPlum);

                sensValueText.text = $"{GameSettingsManager.SteeringSensitivity:F1}x";
            };

            btnModeButtons.onClick.RemoveAllListeners();
            btnModeButtons.onClick.AddListener(() => { GameSettingsManager.ControlMode = HUDControlMode.DirectionButtons; refreshVisuals(); });

            btnModeWheel.onClick.RemoveAllListeners();
            btnModeWheel.onClick.AddListener(() => { GameSettingsManager.ControlMode = HUDControlMode.SteeringWheel; refreshVisuals(); });

            btnSwapSides.onClick.RemoveAllListeners();
            btnSwapSides.onClick.AddListener(() => { GameSettingsManager.SwapControlSides = !GameSettingsManager.SwapControlSides; refreshVisuals(); });

            sensSlider.onValueChanged.RemoveAllListeners();
            sensSlider.onValueChanged.AddListener(v =>
            {
                GameSettingsManager.SteeringSensitivity = v;
                sensValueText.text = $"{v:F1}x";
            });

            Button customizeHudBtn = CreateSettingsButton(faceGo.transform, "BtnCustomizeHud", "CUSTOMIZE HUD LAYOUT", new Vector2(0f, -542f), new Vector2(486f, 56f), 16.5f);
            StyleSettingsToggle(customizeHudBtn, true, new Color32(0xFF, 0xD1, 0xDC, 0xFF), deepPlum, blushSub, deepPlum);
            customizeHudBtn.onClick.RemoveAllListeners();
            customizeHudBtn.onClick.AddListener(() => HUDLayoutEditorOverlay.Open(parent));

            Button closeBtn = CreateSettingsButton(faceGo.transform, "BtnCloseSettings", "DONE", new Vector2(0f, -620f), new Vector2(240f, 56f), 17.5f);
            StyleSettingsToggle(closeBtn, true, roseMagenta, textLight, blushSub, deepPlum);
            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(() => modalRoot.SetActive(false));

            refreshVisuals();
            modalRoot.SetActive(true);
            modalRoot.transform.SetAsLastSibling();
            return modalRoot;
        }

        private static GameObject BuildAudioSettingsSection(Transform parent, string namePrefix, float topY, float width)
        {
            BackgroundMusicManager mgr = BackgroundMusicManager.EnsureInstance();

            Color blushCard = new Color32(0xFF, 0xF0, 0xF5, 0xFF);
            Color blushTrack = new Color32(0xFF, 0xD1, 0xDC, 0xFF);
            Color roseMagenta = new Color32(0xEC, 0x48, 0x99, 0xFF);
            Color roseBorder = new Color32(0xF4, 0x72, 0xB6, 0xFF);
            Color deepPlum = new Color32(0x2A, 0x14, 0x38, 0xFF);
            Color mutedPlum = new Color32(0x83, 0x4E, 0x67, 0xFF);

            const float sectionHeight = 108f;
            GameObject box = FindOrCreate(parent, namePrefix + "Section");
            RectTransform boxRt = box.GetComponent<RectTransform>();
            SetRect(boxRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, topY - sectionHeight * 0.5f), new Vector2(width, sectionHeight));
            boxRt.pivot = new Vector2(0.5f, 0.5f);

            Image boxImg = box.GetComponent<Image>() ?? box.AddComponent<Image>();
            boxImg.sprite = StickerAssetFactory.GetCard();
            boxImg.type = Image.Type.Sliced;
            boxImg.color = blushCard;
            boxImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(box, roseBorder);

            float halfW = width * 0.5f;
            float padX = 14f;

            // Row 1: GAME SOUND label + SOUND: ON / OFF button
            CreateSettingsText(box.transform, "SoundLabel", "GAME SOUND", 13.5f, FontStyles.Bold, mutedPlum, TextAlignmentOptions.Left,
                new Vector2(-halfW + padX + 75f, -22f), new Vector2(150f, 24f));

            float soundBtnW = Mathf.Min(160f, width * 0.44f);
            Button btnSound = CreateSettingsButton(box.transform, "BtnSoundToggle", "SOUND: ON",
                new Vector2(halfW - padX - soundBtnW * 0.5f, -22f), new Vector2(soundBtnW, 30f), 13f);

            // Row 2: MUSIC VOLUME label + percentage readout
            CreateSettingsText(box.transform, "MusicLabel", "MUSIC VOLUME", 13.5f, FontStyles.Bold, mutedPlum, TextAlignmentOptions.Left,
                new Vector2(-halfW + padX + 80f, -52f), new Vector2(160f, 22f));

            TMP_Text volPctText = CreateSettingsText(box.transform, "MusicPct", "35%", 15f, FontStyles.Bold, roseMagenta, TextAlignmentOptions.Right,
                new Vector2(halfW - padX - 40f, -52f), new Vector2(80f, 22f));

            // Row 3: [-] button, Slider, [+] button
            float stepBtnW = 36f;
            Button btnVolDown = CreateSettingsButton(box.transform, "BtnVolDown", "-",
                new Vector2(-halfW + padX + stepBtnW * 0.5f, -82f), new Vector2(stepBtnW, 28f), 17f);
            StyleSettingsToggle(btnVolDown, false, roseMagenta, Color.white, Color.white, deepPlum);

            Button btnVolUp = CreateSettingsButton(box.transform, "BtnVolUp", "+",
                new Vector2(halfW - padX - stepBtnW * 0.5f, -82f), new Vector2(stepBtnW, 28f), 17f);
            StyleSettingsToggle(btnVolUp, false, roseMagenta, Color.white, Color.white, deepPlum);

            float sliderW = Mathf.Max(100f, width - (padX * 2f) - (stepBtnW * 2f) - 20f);
            Slider volSlider = CreateSettingsSlider(box.transform, "MusicSlider", new Vector2(0f, -82f), new Vector2(sliderW, 26f), blushTrack, roseMagenta);
            volSlider.minValue = 0f;
            volSlider.maxValue = 1f;

            Action refreshAudioUI = () =>
            {
                BackgroundMusicManager active = BackgroundMusicManager.EnsureInstance();
                bool muted = active != null ? active.IsMuted : !GameSettingsManager.MasterAudioEnabled;
                float vol = active != null ? active.MusicVolume : BackgroundMusicManager.DefaultMusicVolume;

                TMP_Text sLbl = btnSound.GetComponentInChildren<TMP_Text>(true);
                if (sLbl != null) sLbl.text = muted ? "SOUND: OFF" : "SOUND: ON";
                StyleSettingsToggle(btnSound, !muted, ThemeColors.Emerald, Color.white, ThemeColors.Crimson, Color.white);

                volSlider.SetValueWithoutNotify(vol);
                volPctText.text = $"{Mathf.RoundToInt(vol * 100f)}%";
            };

            btnSound.onClick.RemoveAllListeners();
            btnSound.onClick.AddListener(() =>
            {
                BackgroundMusicManager.EnsureInstance()?.ToggleMuted();
                refreshAudioUI();
            });

            btnVolDown.onClick.RemoveAllListeners();
            btnVolDown.onClick.AddListener(() =>
            {
                BackgroundMusicManager active = BackgroundMusicManager.EnsureInstance();
                if (active != null) active.SetMusicVolume(active.MusicVolume - 0.10f);
                refreshAudioUI();
            });

            btnVolUp.onClick.RemoveAllListeners();
            btnVolUp.onClick.AddListener(() =>
            {
                BackgroundMusicManager active = BackgroundMusicManager.EnsureInstance();
                if (active != null) active.SetMusicVolume(active.MusicVolume + 0.10f);
                refreshAudioUI();
            });

            volSlider.onValueChanged.RemoveAllListeners();
            volSlider.onValueChanged.AddListener(v =>
            {
                BackgroundMusicManager.EnsureInstance()?.SetMusicVolume(v);
                volPctText.text = $"{Mathf.RoundToInt(v * 100f)}%";
            });

            AudioSettingsSectionSync sync = box.GetComponent<AudioSettingsSectionSync>() ?? box.AddComponent<AudioSettingsSectionSync>();
            sync.Bind(refreshAudioUI);
            refreshAudioUI();
            return box;
        }

        private sealed class AudioSettingsSectionSync : MonoBehaviour
        {
            private Action refreshAction;

            public void Bind(Action refresh)
            {
                refreshAction = refresh;
            }

            private void OnEnable()
            {
                BackgroundMusicManager.AudioSettingsChanged -= HandleChanged;
                BackgroundMusicManager.AudioSettingsChanged += HandleChanged;
                refreshAction?.Invoke();
            }

            private void OnDisable()
            {
                BackgroundMusicManager.AudioSettingsChanged -= HandleChanged;
            }

            private void HandleChanged()
            {
                refreshAction?.Invoke();
            }
        }

        private static TMP_Text CreateSettingsText(Transform parent, string name, string text, float size, FontStyles style, Color color, TextAlignmentOptions align, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = FindOrCreate(parent, name);
            RectTransform rt = go.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, sizeDelta);
            rt.pivot = new Vector2(0.5f, 0.5f);
            TMP_Text tmp = go.GetComponent<TMP_Text>() ?? go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            TMP_FontAsset font = GetFont();
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static Button CreateSettingsButton(Transform parent, string name, string label, Vector2 pos, Vector2 sizeDelta, float fontSize)
        {
            GameObject go = FindOrCreate(parent, name);
            RectTransform rt = go.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, sizeDelta);
            rt.pivot = new Vector2(0.5f, 0.5f);

            Image img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            img.sprite = StickerAssetFactory.GetPill();
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;

            Button btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;

            GameObject lblGo = FindOrCreate(go.transform, "Label");
            SetFullScreen(lblGo.GetComponent<RectTransform>());
            TMP_Text tmp = lblGo.GetComponent<TMP_Text>() ?? lblGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            TMP_FontAsset font = GetFont();
            if (font != null) tmp.font = font;

            return btn;
        }

        private static void StyleSettingsToggle(Button btn, bool active, Color activeBg, Color activeFg, Color idleBg, Color idleFg)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null) img.color = active ? activeBg : idleBg;
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt != null) txt.color = active ? activeFg : idleFg;
            StickerAssetFactory.ApplyPillOutline(btn.gameObject, active ? activeBg : new Color32(0x47, 0x55, 0x69, 0xFF));
        }

        private static Slider CreateSettingsSlider(Transform parent, string name, Vector2 pos, Vector2 sizeDelta, Color trackCol, Color accentCol)
        {
            GameObject go = FindOrCreate(parent, name);
            RectTransform rt = go.GetComponent<RectTransform>();
            SetRect(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), pos, sizeDelta);
            rt.pivot = new Vector2(0.5f, 0.5f);

            GameObject bgGo = FindOrCreate(go.transform, "Background");
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            SetRect(bgRt, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 10f));
            Image bgImg = bgGo.GetComponent<Image>() ?? bgGo.AddComponent<Image>();
            bgImg.sprite = StickerAssetFactory.GetPill();
            bgImg.type = Image.Type.Sliced;
            bgImg.color = trackCol;

            GameObject fillArea = FindOrCreate(go.transform, "Fill Area");
            SetFullScreen(fillArea.GetComponent<RectTransform>());
            GameObject fillGo = FindOrCreate(fillArea.transform, "Fill");
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            SetRect(fillRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 10f));
            Image fillImg = fillGo.GetComponent<Image>() ?? fillGo.AddComponent<Image>();
            fillImg.sprite = StickerAssetFactory.GetPill();
            fillImg.type = Image.Type.Sliced;
            fillImg.color = accentCol;

            GameObject handleArea = FindOrCreate(go.transform, "Handle Slide Area");
            SetFullScreen(handleArea.GetComponent<RectTransform>());
            GameObject handleGo = FindOrCreate(handleArea.transform, "Handle");
            RectTransform hRt = handleGo.GetComponent<RectTransform>();
            SetRect(hRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(26f, 26f));
            Image hImg = handleGo.GetComponent<Image>() ?? handleGo.AddComponent<Image>();
            hImg.sprite = StickerAssetFactory.GetCircle();
            hImg.color = accentCol;

            Slider slider = go.GetComponent<Slider>() ?? go.AddComponent<Slider>();
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.targetGraphic = hImg;
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        #endregion

    }

    /// <summary>
    /// Draggable, scalable preview item inside the interactive HUD Layout Editor.
    /// </summary>
    public sealed class HUDLayoutEditorItem : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IDragHandler
    {
        public HUDControlId ControlId { get; private set; }
        public RectTransform Rect { get; private set; }
        public GameObject SelectionRing { get; private set; }

        private RectTransform canvasRoot;
        private Canvas parentCanvas;
        private System.Action<HUDLayoutEditorItem> onSelected;
        private System.Func<bool> isSnapEnabled;
        private System.Action<HUDControlId, Vector2> onMoved;
        private Vector2 dragPointerOffset;

        public void Init(
            HUDControlId id,
            RectTransform rootCanvas,
            Canvas canvas,
            GameObject ring,
            System.Action<HUDLayoutEditorItem> selectCb,
            System.Func<bool> snapCb,
            System.Action<HUDControlId, Vector2> movedCb)
        {
            ControlId = id;
            Rect = GetComponent<RectTransform>();
            canvasRoot = rootCanvas;
            parentCanvas = canvas;
            SelectionRing = ring;
            onSelected = selectCb;
            isSnapEnabled = snapCb;
            onMoved = movedCb;
        }

        public void SetSelected(bool selected)
        {
            if (SelectionRing != null) SelectionRing.SetActive(selected);
        }

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData)
        {
            onSelected?.Invoke(this);
            if (Rect == null || canvasRoot == null) return;
            Camera cam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? parentCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRoot, eventData.position, cam, out Vector2 localPt))
            {
                Vector2 bottomLeftPt = localPt + new Vector2(canvasRoot.rect.width * canvasRoot.pivot.x, canvasRoot.rect.height * canvasRoot.pivot.y);
                dragPointerOffset = Rect.anchoredPosition - bottomLeftPt;
            }
        }

        public void OnDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (Rect == null || canvasRoot == null) return;
            Camera cam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? parentCanvas.worldCamera : null;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRoot, eventData.position, cam, out Vector2 localPt))
            {
                Vector2 bottomLeftPt = localPt + new Vector2(canvasRoot.rect.width * canvasRoot.pivot.x, canvasRoot.rect.height * canvasRoot.pivot.y);
                Vector2 target = bottomLeftPt + dragPointerOffset;

                if (isSnapEnabled != null && isSnapEnabled())
                {
                    target.x = Mathf.Round(target.x / 20f) * 20f;
                    target.y = Mathf.Round(target.y / 20f) * 20f;
                }

                Rect canvasRect = canvasRoot.rect;
                Vector2 baseSize = HUDLayoutManager.GetDefaultSize(ControlId);
                float sc = Rect.localScale.x;
                Vector2 clamped = HUDLayoutManager.ClampToSafeCanvasRect(target, baseSize, sc, canvasRect);
                Rect.anchoredPosition = clamped;

                Vector2 norm = new Vector2(
                    Mathf.Clamp01(clamped.x / Mathf.Max(1f, canvasRect.width)),
                    Mathf.Clamp01(clamped.y / Mathf.Max(1f, canvasRect.height)));
                onMoved?.Invoke(ControlId, norm);
            }
        }
    }

    /// <summary>
    /// Full-screen interactive HUD Layout Editor launched from Settings.
    /// Allows players to drag-to-reposition and scale (75%-150%) all driving controls
    /// independently for Arrow Buttons and Steering Wheel modes.
    /// </summary>
    public sealed class HUDLayoutEditorOverlay : MonoBehaviour
    {
        private static HUDLayoutEditorOverlay activeInstance;

        private Canvas editorCanvas;
        private RectTransform rootRt;
        private GameObject gridContainer;
        private GameObject confirmResetModal;

        private TMP_Text selectedLabel;
        private TMP_Text scaleValueText;
        private Slider scaleSlider;
        private Button btnSnapGrid;
        private Button btnModeArrows;
        private Button btnModeWheel;

        private HUDControlMode previewMode;
        private bool snapGridEnabled = true;
        private HUDControlId selectedControl = HUDControlId.Gas;

        private readonly Dictionary<HUDControlId, HUDLayoutEditorItem> items = new Dictionary<HUDControlId, HUDLayoutEditorItem>();
        private readonly Dictionary<HUDControlMode, Dictionary<HUDControlId, HUDControlLayoutData>> workingData =
            new Dictionary<HUDControlMode, Dictionary<HUDControlId, HUDControlLayoutData>>();

        public static void Open(Transform ignoredParent = null)
        {
            if (activeInstance != null)
            {
                activeInstance.gameObject.SetActive(true);
                activeInstance.LoadWorkingState();
                activeInstance.RebuildPreviewItems();
                return;
            }

            GameObject go = new GameObject("HUDLayoutEditorOverlay");
            activeInstance = go.AddComponent<HUDLayoutEditorOverlay>();
            activeInstance.BuildUI();
            activeInstance.LoadWorkingState();
            activeInstance.RebuildPreviewItems();
        }

        private void OnDestroy()
        {
            if (activeInstance == this) activeInstance = null;
        }

        private void LoadWorkingState()
        {
            bool swapped = GameSettingsManager.SwapControlSides;
            previewMode = GameSettingsManager.ControlMode;

            workingData[HUDControlMode.DirectionButtons] = new Dictionary<HUDControlId, HUDControlLayoutData>();
            workingData[HUDControlMode.SteeringWheel] = new Dictionary<HUDControlId, HUDControlLayoutData>();

            foreach (HUDControlId id in System.Enum.GetValues(typeof(HUDControlId)))
            {
                workingData[HUDControlMode.DirectionButtons][id] = HUDLayoutManager.LoadControl(HUDControlMode.DirectionButtons, id, swapped);
                workingData[HUDControlMode.SteeringWheel][id] = HUDLayoutManager.LoadControl(HUDControlMode.SteeringWheel, id, swapped);
            }
        }

        private void BuildUI()
        {
            editorCanvas = gameObject.AddComponent<Canvas>();
            editorCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            editorCanvas.sortingOrder = 600;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();
            rootRt = GetComponent<RectTransform>();

            // 1. Semi-transparent backdrop + Road Preview
            GameObject bg = CreatePanel(transform, "Backdrop", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color32(0x0A, 0x10, 0x1E, 0xEC), true);
            GameObject road = CreatePanel(bg.transform, "RoadPreview", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(540f, 0f), new Color32(0x1E, 0x29, 0x3B, 0xFF), false);
            CreatePanel(road.transform, "RoadEdgeL", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(8f, 0f), new Vector2(8f, 0f), new Color32(0x94, 0xA3, 0xB8, 0xAA), false);
            CreatePanel(road.transform, "RoadEdgeR", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-8f, 0f), new Vector2(8f, 0f), new Color32(0x94, 0xA3, 0xB8, 0xAA), false);
            for (float y = 60f; y <= 1020f; y += 110f)
            {
                GameObject dash = CreatePanel(road.transform, $"Dash_{y}", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(10f, 58f), new Color32(0xFA, 0xCC, 0x15, 0xCC), false);
                dash.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            }

            // 2. Alignment Snap Grid
            gridContainer = new GameObject("SnapGrid", typeof(RectTransform));
            gridContainer.transform.SetParent(transform, false);
            RectTransform gridRt = gridContainer.GetComponent<RectTransform>();
            gridRt.anchorMin = Vector2.zero;
            gridRt.anchorMax = Vector2.one;
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;
            for (int x = 160; x < 1920; x += 160)
            {
                GameObject line = CreatePanel(gridContainer.transform, $"VGrid_{x}", Vector2.zero, new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(1.5f, 0f), new Color(1f, 1f, 1f, 0.08f), false);
                line.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            }
            for (int y = 120; y < 1080; y += 120)
            {
                GameObject line = CreatePanel(gridContainer.transform, $"HGrid_{y}", Vector2.zero, new Vector2(1f, 0f), new Vector2(0f, y), new Vector2(0f, 1.5f), new Color(1f, 1f, 1f, 0.08f), false);
                line.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            }

            // 3. Bottom-Center Speedometer Reference Outline
            GameObject speedoRef = CreatePanel(transform, "SpeedoRefOutline", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(210f, 82f), new Color(0.12f, 0.16f, 0.28f, 0.45f), false);
            speedoRef.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            StickerAssetFactory.ApplyCardOutline(speedoRef, new Color32(0x94, 0xA3, 0xB8, 0xAA));
            TMP_Text speedoTxt = CreateLabel(speedoRef.transform, "SPEEDOMETER\n0 KM/H (REF)", 16f, new Color32(0xCB, 0xD5, 0xE1, 0xCC));
            speedoTxt.alignment = TextAlignmentOptions.Center;

            // 4. Draggable Preview Layer
            CreateAllPreviewItems();

            // 5. Top-Center Floating Toolbar
            BuildToolbar();

            // 6. Reset Confirmation Modal (hidden by default)
            BuildResetConfirmModal();
        }

        private void CreateAllPreviewItems()
        {
            Sprite gasSpr = RuntimeSpriteLoader.LoadSprite("Assets/Sprites/UI/AcceleratorPedal.png");
            Sprite brakeSpr = RuntimeSpriteLoader.LoadSprite("Assets/Sprites/UI/BrakePedal.png");
            Sprite wheelSpr = RuntimeSpriteLoader.LoadSprite("Assets/Sprites/UI/SteeringWheel.png");

            CreatePreviewItem(HUDControlId.SteerLeft, "<", 42f, null, new Color32(0xE2, 0xE8, 0xF0, 0xEE), new Color32(0x0F, 0x17, 0x2A, 0xFF));
            CreatePreviewItem(HUDControlId.SteerRight, ">", 42f, null, new Color32(0xE2, 0xE8, 0xF0, 0xEE), new Color32(0x0F, 0x17, 0x2A, 0xFF));
            CreatePreviewItem(HUDControlId.SteeringWheel, wheelSpr != null ? "" : "WHEEL", 22f, wheelSpr, Color.white, new Color32(0x0F, 0x17, 0x2A, 0xFF));
            CreatePreviewItem(HUDControlId.Gas, gasSpr != null ? "" : "GAS", 22f, gasSpr, gasSpr != null ? Color.white : new Color32(0x86, 0xEF, 0xAC, 0xEE), new Color32(0x0F, 0x17, 0x2A, 0xFF));
            CreatePreviewItem(HUDControlId.Brake, brakeSpr != null ? "" : "BRAKE\nREV", 17f, brakeSpr, brakeSpr != null ? Color.white : new Color32(0xFC, 0xA5, 0xA5, 0xEE), new Color32(0x0F, 0x17, 0x2A, 0xFF));
            CreatePreviewItem(HUDControlId.LeftIndicator, "LEFT\n(Q)", 16f, null, new Color32(0xBA, 0xE6, 0xFD, 0xEB), new Color32(0x0F, 0x17, 0x2A, 0xFF));
            CreatePreviewItem(HUDControlId.RightIndicator, "RIGHT\n(E)", 16f, null, new Color32(0xBA, 0xE6, 0xFD, 0xEB), new Color32(0x0F, 0x17, 0x2A, 0xFF));
            CreatePreviewItem(HUDControlId.HazardLights, "HAZARD\n(H/L)", 15f, null, new Color32(0xFE, 0xF0, 0x8A, 0xEB), new Color32(0x0F, 0x17, 0x2A, 0xFF));
            CreatePreviewItem(HUDControlId.Horn, "HORN\n(G/B)", 15f, null, new Color32(0xFE, 0xF0, 0x8A, 0xEB), new Color32(0x0F, 0x17, 0x2A, 0xFF));
        }

        private void CreatePreviewItem(HUDControlId id, string label, float fontSize, Sprite customSprite, Color bgCol, Color textCol)
        {
            Vector2 size = HUDLayoutManager.GetDefaultSize(id);
            GameObject go = new GameObject($"EditorItem_{id}", typeof(RectTransform), typeof(Image), typeof(HUDLayoutEditorItem));
            go.transform.SetParent(transform, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = customSprite != null ? customSprite : StickerAssetFactory.GetPill();
            img.type = customSprite != null ? Image.Type.Simple : Image.Type.Sliced;
            img.preserveAspect = customSprite != null;
            img.color = bgCol;
            img.raycastTarget = true;

            if (!string.IsNullOrEmpty(label))
            {
                TMP_Text lbl = CreateLabel(go.transform, label, fontSize, textCol);
                lbl.alignment = TextAlignmentOptions.Center;
            }

            // Glowing Gold Selection Ring
            GameObject ring = new GameObject("SelectionRing", typeof(RectTransform), typeof(Image));
            ring.transform.SetParent(go.transform, false);
            RectTransform ringRt = ring.GetComponent<RectTransform>();
            ringRt.anchorMin = Vector2.zero;
            ringRt.anchorMax = Vector2.one;
            ringRt.offsetMin = new Vector2(-8f, -8f);
            ringRt.offsetMax = new Vector2(8f, 8f);
            Image ringImg = ring.GetComponent<Image>();
            ringImg.sprite = StickerAssetFactory.GetPill();
            ringImg.type = Image.Type.Sliced;
            ringImg.color = new Color(0.98f, 0.80f, 0.08f, 0.22f);
            ringImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(ring, new Color32(0xFA, 0xCC, 0x15, 0xFF));
            ring.SetActive(false);

            HUDLayoutEditorItem item = go.GetComponent<HUDLayoutEditorItem>();
            item.Init(id, rootRt, editorCanvas, ring, SelectItem, () => snapGridEnabled, OnItemMoved);
            items[id] = item;
        }

        private void BuildToolbar()
        {
            Color warmWhite = new Color32(0xFF, 0xF8, 0xFA, 0xFA);
            Color blushSub = new Color32(0xFF, 0xE4, 0xEC, 0xFF);
            Color roseMagenta = new Color32(0xEC, 0x48, 0x99, 0xFF);
            Color roseBorder = new Color32(0xF4, 0x72, 0xB6, 0xFF);
            Color deepPlum = new Color32(0x2A, 0x14, 0x38, 0xFF);
            Color mutedPlum = new Color32(0x83, 0x4E, 0x67, 0xFF);

            GameObject bar = CreatePanel(transform, "FloatingToolbar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(880f, 166f), warmWhite, true);
            bar.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 1f);
            Image barImg = bar.GetComponent<Image>();
            barImg.sprite = StickerAssetFactory.GetCard();
            barImg.type = Image.Type.Sliced;
            StickerAssetFactory.ApplyCardOutline(bar, roseBorder);

            // Row 1: Selected Label + Size Slider + Snap Grid
            selectedLabel = CreateLabel(bar.transform, "Selected: Gas Pedal", 20f, roseMagenta, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -26f), new Vector2(320f, 32f));
            selectedLabel.alignment = TextAlignmentOptions.Left;
            selectedLabel.GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);

            TMP_Text sizeTitle = CreateLabel(bar.transform, "SIZE:", 16f, deepPlum, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-100f, -26f), new Vector2(64f, 28f));
            sizeTitle.alignment = TextAlignmentOptions.Right;

            scaleSlider = CreateToolbarSlider(bar.transform, new Vector2(36f, -26f), new Vector2(200f, 26f), blushSub, roseMagenta);
            scaleSlider.minValue = HUDLayoutManager.MinScale;
            scaleSlider.maxValue = HUDLayoutManager.MaxScale;
            scaleSlider.onValueChanged.AddListener(OnScaleSliderChanged);

            scaleValueText = CreateLabel(bar.transform, "100%", 18f, roseMagenta, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(180f, -26f), new Vector2(72f, 28f));
            scaleValueText.alignment = TextAlignmentOptions.Left;

            btnSnapGrid = CreateToolbarButton(bar.transform, "BtnSnapGrid", "GRID: ON", new Vector2(335f, -26f), new Vector2(150f, 36f), 15f, roseMagenta, Color.white);
            btnSnapGrid.onClick.AddListener(() =>
            {
                snapGridEnabled = !snapGridEnabled;
                RefreshToolbarStyle();
            });

            // Row 2: Mode Preview Toggle
            CreateLabel(bar.transform, "PREVIEW MODE:", 15f, mutedPlum, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -78f), new Vector2(150f, 28f)).GetComponent<RectTransform>().pivot = new Vector2(0f, 0.5f);
            btnModeArrows = CreateToolbarButton(bar.transform, "BtnPreviewArrows", "ARROW BUTTONS", new Vector2(-115f, -78f), new Vector2(210f, 38f), 15f, roseMagenta, Color.white);
            btnModeWheel = CreateToolbarButton(bar.transform, "BtnPreviewWheel", "STEERING WHEEL", new Vector2(115f, -78f), new Vector2(210f, 38f), 15f, blushSub, deepPlum);
            btnModeArrows.onClick.AddListener(() => SwitchPreviewMode(HUDControlMode.DirectionButtons));
            btnModeWheel.onClick.AddListener(() => SwitchPreviewMode(HUDControlMode.SteeringWheel));

            // Row 3: Save & Close, Reset Default, Cancel
            Button btnSave = CreateToolbarButton(bar.transform, "BtnSaveClose", "SAVE & CLOSE", new Vector2(-220f, -132f), new Vector2(210f, 42f), 16f, ThemeColors.Emerald, Color.white);
            Button btnReset = CreateToolbarButton(bar.transform, "BtnResetDef", "RESET DEFAULT", new Vector2(0f, -132f), new Vector2(200f, 42f), 16f, new Color32(0xFF, 0xD1, 0xDC, 0xFF), deepPlum);
            Button btnCancel = CreateToolbarButton(bar.transform, "BtnCancel", "CANCEL", new Vector2(220f, -132f), new Vector2(180f, 42f), 16f, blushSub, deepPlum);

            btnSave.onClick.AddListener(SaveAndClose);
            btnReset.onClick.AddListener(() => { if (confirmResetModal != null) confirmResetModal.SetActive(true); });
            btnCancel.onClick.AddListener(CancelAndClose);
        }

        private void BuildResetConfirmModal()
        {
            confirmResetModal = CreatePanel(transform, "ResetConfirmModal", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color32(0x2A, 0x14, 0x38, 0x66), true);
            GameObject card = CreatePanel(confirmResetModal.transform, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 210f), new Color32(0xFF, 0xF8, 0xFA, 0xFF), true);
            card.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            card.GetComponent<Image>().sprite = StickerAssetFactory.GetCard();
            card.GetComponent<Image>().type = Image.Type.Sliced;
            StickerAssetFactory.ApplyCardOutline(card, new Color32(0xF4, 0x72, 0xB6, 0xFF));

            TMP_Text msg = CreateLabel(card.transform, "Reset all controls in this mode\nback to default positions & 100% size?", 19f, new Color32(0x2A, 0x14, 0x38, 0xFF), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(420f, 76f));
            msg.alignment = TextAlignmentOptions.Center;

            Button yesBtn = CreateToolbarButton(card.transform, "BtnConfirmReset", "YES, RESET", new Vector2(-102f, -154f), new Vector2(175f, 44f), 16f, ThemeColors.Crimson, Color.white);
            Button noBtn = CreateToolbarButton(card.transform, "BtnCancelReset", "KEEP LAYOUT", new Vector2(102f, -154f), new Vector2(175f, 44f), 16f, new Color32(0xFF, 0xE4, 0xEC, 0xFF), new Color32(0x2A, 0x14, 0x38, 0xFF));

            yesBtn.onClick.AddListener(() =>
            {
                ResetCurrentModeToDefaults();
                confirmResetModal.SetActive(false);
            });
            noBtn.onClick.AddListener(() => confirmResetModal.SetActive(false));
            confirmResetModal.SetActive(false);
        }

        private void SwitchPreviewMode(HUDControlMode newMode)
        {
            if (previewMode == newMode) return;
            previewMode = newMode;
            RebuildPreviewItems();
        }

        private void RebuildPreviewItems()
        {
            Canvas.ForceUpdateCanvases();
            Rect canvasRect = rootRt != null ? rootRt.rect : new Rect(0f, 0f, 1920f, 1080f);
            if (canvasRect.width < 10f) canvasRect = new Rect(0f, 0f, 1920f, 1080f);

            bool useWheel = previewMode == HUDControlMode.SteeringWheel;
            var modeDict = workingData[previewMode];

            foreach (var kv in items)
            {
                HUDControlId id = kv.Key;
                HUDLayoutEditorItem item = kv.Value;
                bool visible = id switch
                {
                    HUDControlId.SteerLeft => !useWheel,
                    HUDControlId.SteerRight => !useWheel,
                    HUDControlId.SteeringWheel => useWheel,
                    _ => true
                };

                item.gameObject.SetActive(visible);
                if (!visible) continue;

                HUDControlLayoutData data = modeDict[id];
                item.Rect.localScale = Vector3.one * data.scale;
                Vector2 rawPos = new Vector2(data.position.x * canvasRect.width, data.position.y * canvasRect.height);
                item.Rect.anchoredPosition = HUDLayoutManager.ClampToSafeCanvasRect(rawPos, HUDLayoutManager.GetDefaultSize(id), data.scale, canvasRect);
            }

            if (!items[selectedControl].gameObject.activeSelf)
            {
                selectedControl = useWheel ? HUDControlId.SteeringWheel : HUDControlId.SteerLeft;
            }
            SelectItem(items[selectedControl]);
            RefreshToolbarStyle();
        }

        private void SelectItem(HUDLayoutEditorItem item)
        {
            if (item == null) return;
            selectedControl = item.ControlId;
            foreach (var kv in items)
            {
                kv.Value.SetSelected(kv.Key == selectedControl);
            }

            if (selectedLabel != null)
            {
                selectedLabel.text = $"Selected: {HUDLayoutManager.GetDisplayName(selectedControl)}";
            }

            float sc = workingData[previewMode][selectedControl].scale;
            if (scaleSlider != null) scaleSlider.SetValueWithoutNotify(sc);
            if (scaleValueText != null) scaleValueText.text = $"{Mathf.RoundToInt(sc * 100f)}%";
        }

        private void OnItemMoved(HUDControlId id, Vector2 normPos)
        {
            var dict = workingData[previewMode];
            HUDControlLayoutData d = dict[id];
            d.hasCustomPos = true;
            d.position = normPos;
            dict[id] = d;
        }

        private void OnScaleSliderChanged(float newScale)
        {
            newScale = Mathf.Clamp(newScale, HUDLayoutManager.MinScale, HUDLayoutManager.MaxScale);
            var dict = workingData[previewMode];
            HUDControlLayoutData d = dict[selectedControl];
            d.scale = newScale;
            dict[selectedControl] = d;

            if (items.TryGetValue(selectedControl, out HUDLayoutEditorItem item) && item != null)
            {
                item.Rect.localScale = Vector3.one * newScale;
                Rect canvasRect = rootRt != null ? rootRt.rect : new Rect(0f, 0f, 1920f, 1080f);
                item.Rect.anchoredPosition = HUDLayoutManager.ClampToSafeCanvasRect(item.Rect.anchoredPosition, HUDLayoutManager.GetDefaultSize(selectedControl), newScale, canvasRect);
            }

            if (scaleValueText != null) scaleValueText.text = $"{Mathf.RoundToInt(newScale * 100f)}%";
        }

        private void ResetCurrentModeToDefaults()
        {
            bool swapped = GameSettingsManager.SwapControlSides;
            HUDLayoutManager.ResetMode(previewMode);
            var dict = workingData[previewMode];
            foreach (HUDControlId id in System.Enum.GetValues(typeof(HUDControlId)))
            {
                dict[id] = new HUDControlLayoutData
                {
                    hasCustomPos = false,
                    position = HUDLayoutManager.GetDefaultPosition(id, swapped),
                    scale = HUDLayoutManager.DefaultScale
                };
            }
            RebuildPreviewItems();
            if (MobileTouchControlsManager.Instance != null)
            {
                MobileTouchControlsManager.Instance.RefreshCustomLayout();
            }
        }

        private void SaveAndClose()
        {
            foreach (var modeKv in workingData)
            {
                foreach (var ctrlKv in modeKv.Value)
                {
                    HUDLayoutManager.SaveControl(modeKv.Key, ctrlKv.Key, ctrlKv.Value);
                }
            }
            PlayerPrefs.Save();

            if (MobileTouchControlsManager.Instance != null)
            {
                MobileTouchControlsManager.Instance.RefreshCustomLayout();
            }
            gameObject.SetActive(false);
        }

        private void CancelAndClose()
        {
            gameObject.SetActive(false);
        }

        private void RefreshToolbarStyle()
        {
            Color roseMagenta = new Color32(0xEC, 0x48, 0x99, 0xFF);
            Color deepPlum = new Color32(0x2A, 0x14, 0x38, 0xFF);
            Color blushSub = new Color32(0xFF, 0xE4, 0xEC, 0xFF);

            if (gridContainer != null) gridContainer.SetActive(snapGridEnabled);
            if (btnSnapGrid != null)
            {
                btnSnapGrid.GetComponentInChildren<TMP_Text>(true).text = snapGridEnabled ? "GRID: ON" : "GRID: OFF";
                StyleSettingsToggle(btnSnapGrid, snapGridEnabled, roseMagenta, Color.white, blushSub, deepPlum);
            }

            bool isArrows = previewMode == HUDControlMode.DirectionButtons;
            StyleSettingsToggle(btnModeArrows, isArrows, roseMagenta, Color.white, blushSub, deepPlum);
            StyleSettingsToggle(btnModeWheel, !isArrows, roseMagenta, Color.white, blushSub, deepPlum);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color, bool raycast)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return go;
        }

        private static TMP_Text CreateLabel(Transform parent, string text, float fontSize, Color color, Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pos = null, Vector2? size = null)
        {
            GameObject go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (anchorMin.HasValue && anchorMax.HasValue)
            {
                rt.anchorMin = anchorMin.Value;
                rt.anchorMax = anchorMax.Value;
                rt.anchoredPosition = pos ?? Vector2.zero;
                rt.sizeDelta = size ?? new Vector2(180f, 30f);
            }
            else
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(4f, 4f);
                rt.offsetMax = new Vector2(-4f, -4f);
            }

            TMP_Text tmp = go.GetComponent<TMP_Text>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.raycastTarget = false;
            TMP_FontAsset font = StickerHUDHelper.GetFont();
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static Button CreateToolbarButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, float fontSize, Color bgCol, Color fgCol)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = StickerAssetFactory.GetPill();
            img.type = Image.Type.Sliced;
            img.color = bgCol;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            TMP_Text txt = CreateLabel(go.transform, label, fontSize, fgCol);
            txt.alignment = TextAlignmentOptions.Center;
            return btn;
        }

        private static Slider CreateToolbarSlider(Transform parent, Vector2 pos, Vector2 size, Color trackCol, Color accentCol)
        {
            GameObject go = new GameObject("ScaleSlider", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            GameObject bgGo = CreatePanel(go.transform, "Background", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 10f), trackCol, true);
            bgGo.GetComponent<Image>().sprite = StickerAssetFactory.GetPill();
            bgGo.GetComponent<Image>().type = Image.Type.Sliced;

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fillGo = CreatePanel(fillArea.transform, "Fill", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 10f), accentCol, false);
            fillGo.GetComponent<Image>().sprite = StickerAssetFactory.GetPill();
            fillGo.GetComponent<Image>().type = Image.Type.Sliced;

            GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = Vector2.zero;
            haRt.offsetMax = Vector2.zero;

            GameObject handleGo = CreatePanel(handleArea.transform, "Handle", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(26f, 26f), accentCol, true);
            handleGo.GetComponent<Image>().sprite = StickerAssetFactory.GetCircle();

            Slider slider = go.AddComponent<Slider>();
            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.handleRect = handleGo.GetComponent<RectTransform>();
            slider.targetGraphic = handleGo.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static void StyleSettingsToggle(Button btn, bool active, Color activeBg, Color activeFg, Color idleBg, Color idleFg)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null) img.color = active ? activeBg : idleBg;
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt != null) txt.color = active ? activeFg : idleFg;
            StickerAssetFactory.ApplyPillOutline(btn.gameObject, active ? activeBg : new Color32(0x47, 0x55, 0x69, 0xFF));
        }
    }
}



