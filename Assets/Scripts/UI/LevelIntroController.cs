using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using TrafficTown2D.Core;

namespace TrafficTown2D.UI
{
    public sealed class LevelIntroController : MonoBehaviour
    {
        [SerializeField] private GameObject introPanel;
        [SerializeField] private Button gotItButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;

        public bool hasDismissed = false;

        public bool IsShowing => introPanel != null && introPanel.activeSelf && !hasDismissed;

        public static LevelIntroController Ensure(Transform canvas)
        {
            if (canvas == null) return null;
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "MainMenu" || sceneName == "QuizScene" || sceneName == "Quiz" || sceneName == "LevelSelect") return null;

            LevelIntroController intro = UnityEngine.Object.FindAnyObjectByType<LevelIntroController>(FindObjectsInactive.Include);
            if (intro == null)
            {
                Transform canvasRoot = canvas;
                while (canvasRoot.parent != null && canvasRoot.GetComponent<Canvas>() == null)
                {
                    canvasRoot = canvasRoot.parent;
                }

                GameObject introGo = new GameObject("LevelIntroController", typeof(RectTransform));
                introGo.transform.SetParent(canvasRoot, false);
                intro = introGo.AddComponent<LevelIntroController>();
            }
            return intro;
        }

        private void Awake()
        {
            EnsureGotItButton();
        }

        private void Start()
        {
            if (hasDismissed) return;

            if (introPanel == null)
            {
                Transform found = transform.Find("LevelIntroPanel") ?? 
                                  transform.Find("IntroPanel") ?? 
                                  transform.Find("Level9_IntroPanel");
                if (found != null)
                {
                    introPanel = found.gameObject;
                }
                else
                {
                    introPanel = BuildDynamicIntroPanel();
                }
            }

            if (introPanel == null)
            {
                Time.timeScale = 1f;
                GameManager.Instance?.SetState(GameState.Playing);
                return;
            }

            EnsureGotItButton();
            introPanel.SetActive(true);
            introPanel.transform.SetAsLastSibling();

            ResolveReferences();
            SetIntroContent();
            RestyleIntroPanel();
            PauseForInstructions();
        }

        private void ResolveReferences()
        {
            if (introPanel == null) return;
            Transform cardT = introPanel.transform.Find("Card") ?? 
                              introPanel.transform.Find("IntroCard") ?? 
                              introPanel.transform.Find("ModalCard");

            if (cardT == null)
            {
                for (int i = 0; i < introPanel.transform.childCount; i++)
                {
                    Transform ch = introPanel.transform.GetChild(i);
                    if (ch.GetComponent<Image>() != null && !ch.name.Contains("Shadow"))
                    {
                        cardT = ch;
                        break;
                    }
                }
                if (cardT == null) cardT = introPanel.transform;
            }

            if (titleText == null)
            {
                titleText = cardT.Find("Title")?.GetComponent<TMP_Text>();
                if (titleText == null)
                {
                    TMP_Text[] texts = cardT.GetComponentsInChildren<TMP_Text>(true);
                    for (int i = 0; i < texts.Length; i++)
                    {
                        if (texts[i].gameObject.name.ToLower().Contains("title"))
                        {
                            titleText = texts[i];
                            break;
                        }
                    }
                }
            }

            if (messageText == null)
            {
                messageText = cardT.Find("Message")?.GetComponent<TMP_Text>() ?? 
                              cardT.Find("Body")?.GetComponent<TMP_Text>() ??
                              cardT.Find("ContentBox")?.GetComponentInChildren<TMP_Text>(true);
                if (messageText == null)
                {
                    TMP_Text[] texts = cardT.GetComponentsInChildren<TMP_Text>(true);
                    for (int i = 0; i < texts.Length; i++)
                    {
                        string n = texts[i].gameObject.name.ToLower();
                        if (n.Contains("message") || n.Contains("body") || n.Contains("desc") || n.Contains("instruction") || n.Contains("content"))
                        {
                            messageText = texts[i];
                            break;
                        }
                    }
                }
            }

            if (gotItButton == null)
            {
                gotItButton = cardT.GetComponentInChildren<Button>(true);
            }
        }

        private GameObject BuildDynamicIntroPanel()
        {
            Transform canvas = transform;
            while (canvas.parent != null && canvas.GetComponent<Canvas>() == null)
            {
                canvas = canvas.parent;
            }

            GameObject panel = new GameObject("LevelIntroPanel", typeof(RectTransform));
            panel.transform.SetParent(canvas, false);
            StickerHUDHelper.SetFullScreen(panel.GetComponent<RectTransform>());

            Image bg = panel.AddComponent<Image>();
            bg.sprite = null;
            bg.color = new Color32(0x17, 0x17, 0x17, 153);
            bg.raycastTarget = true;

            GameObject card = new GameObject("Card", typeof(RectTransform));
            card.transform.SetParent(panel.transform, false);

            GameObject titleObj = new GameObject("Title", typeof(RectTransform));
            titleObj.transform.SetParent(card.transform, false);
            titleText = titleObj.AddComponent<TextMeshProUGUI>();

            GameObject bodyObj = new GameObject("Body", typeof(RectTransform));
            bodyObj.transform.SetParent(card.transform, false);
            messageText = bodyObj.AddComponent<TextMeshProUGUI>();

            GameObject btnObj = new GameObject("GotItButton", typeof(RectTransform), typeof(Button));
            btnObj.transform.SetParent(card.transform, false);
            gotItButton = btnObj.GetComponent<Button>();

            GameObject btnTextObj = new GameObject("Text", typeof(RectTransform));
            btnTextObj.transform.SetParent(btnObj.transform, false);
            btnTextObj.AddComponent<TextMeshProUGUI>();

            return panel;
        }

        private void EnsureGotItButton()
        {
            if (gotItButton == null && introPanel != null)
            {
                gotItButton = introPanel.GetComponentInChildren<Button>(true);
            }

            if (gotItButton != null)
            {
                Navigation nav = gotItButton.navigation;
                nav.mode = Navigation.Mode.None;
                gotItButton.navigation = nav;

                gotItButton.onClick.RemoveListener(DismissIntro);
                gotItButton.onClick.AddListener(DismissIntro);

                Graphic[] childGraphics = gotItButton.GetComponentsInChildren<Graphic>(true);
                for (int i = 0; i < childGraphics.Length; i++)
                {
                    if (childGraphics[i].gameObject != gotItButton.gameObject)
                    {
                        childGraphics[i].raycastTarget = false;
                    }
                }
            }
        }

        private void SetIntroContent()
        {
            int levelNum = SceneLoader.GetCurrentLevelNumber();
            if (levelNum <= 0)
            {
                string sName = SceneManager.GetActiveScene().name;
                var match = System.Text.RegularExpressions.Regex.Match(sName, @"\d+");
                if (match.Success && int.TryParse(match.Value, out int parsed))
                {
                    levelNum = parsed;
                }
            }

            switch (levelNum)
            {
                case 1:
                    SetTexts("SAFE CROSSING",
                        "<b>GOAL:</b> Cross the street safely to the opposite sidewalk.\n" +
                        "<b>CONTROLS:</b> <b>[WASD]</b> or <b>[Arrow Keys]</b> to Walk\n" +
                        "• Use the designated zebra crossing — do not cross off-path.\n" +
                        "• Stop and wait for the pedestrian signal to turn <b>WALK</b> (Green).\n" +
                        "• Keep watching for traffic while walking at a steady pace.");
                    break;
                case 2:
                    SetTexts("SMART CROSSING",
                        "<b>GOAL:</b> Stop at the STOP sign and look both ways before crossing.\n" +
                        "<b>CONTROLS:</b> <b>[A/D]</b> Walk • <b>[Q]</b> Look Left • <b>[E]</b> Look Right\n" +
                        "• Come to a complete stop beside the <b>STOP</b> sign.\n" +
                        "• Press <b>[Q]</b> and <b>[E]</b> to scan both directions for oncoming cars.\n" +
                        "• Wait for a safe gap and cross safely when <b>WALK</b> appears!");
                    break;
                case 3:
                    SetTexts("SAFE CITY DRIVER",
                        "<b>GOAL:</b> Complete all 5 city driving missions to reach the finish.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Space]</b> Handbrake\n" +
                        "• <b>School Zone:</b> Slow down to 20 km/h and stop for children.\n" +
                        "• <b>Traffic Light:</b> Stop on RED; proceed smoothly on GREEN.\n" +
                        "• <b>Ambulance:</b> Pull over to the right and yield.\n" +
                        "• <b>Distraction:</b> Ignore incoming phone alerts while driving!");
                    break;
                case 4:
                    SetTexts("NIGHT DRIVING",
                        "<b>GOAL:</b> Master driving in darkness using vehicle lights correctly.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[H]</b> Headlights • <b>[F]</b> High Beams\n" +
                        "• Turn headlights <b>ON [H]</b> immediately when driving at night.\n" +
                        "• Dip high beams to low with <b>[F]</b> when oncoming traffic nears.\n" +
                        "• Watch closely for dark pedestrians and pull over for sirens!");
                    break;
                case 5:
                    SetTexts("TRAFFIC CONTROLLER",
                        "<b>GOAL:</b> Manage a 4-way intersection and keep traffic flowing safely.\n" +
                        "<b>CONTROLS:</b> Tap on-screen buttons to cycle phases & walk signals\n" +
                        "• Cycle traffic lights smoothly to prevent dangerous jams.\n" +
                        "• Press Walk to let pedestrian groups cross safely on All-Red.\n" +
                        "• Clear emergency routes and dispatch tow trucks for crashes.");
                    break;
                case 6:
                    SetTexts("EXTREME ROADS",
                        "<b>GOAL:</b> Deliver aid safely through rain, fog, and storm hazards.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Space]</b> Brake\n" +
                        "• Slippery asphalt reduces grip — brake early and steer gently.\n" +
                        "• Watch for flooded road sections, debris, and fallen trees.\n" +
                        "• Navigate detours and perform safe U-turns only at designated loops.");
                    break;
                case 7:
                    SetTexts("SCHOOL ZONE & FOCUS",
                        "<b>GOAL:</b> Navigate city routes while resisting phone distractions.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Space]</b> Brake\n" +
                        "• Obey the 20 km/h school zone limit and stay alert for kids.\n" +
                        "• <b>NEVER</b> tap phone or navigation popups while moving!\n" +
                        "• Pull into a green <b>Safe Stop Bay</b> before checking notifications.");
                    break;
                case 8:
                    SetTexts("THE OVERTAKE",
                        "<b>GOAL:</b> Overtake slow vehicles safely on two-lane rural roads.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Q/E]</b> Turn Signals\n" +
                        "• <b>Dashed lines</b> allow passing; <b>solid lines</b> strictly forbid it.\n" +
                        "• Signal Left <b>[Q]</b>, check oncoming traffic gap, and accelerate past.\n" +
                        "• Maintain clearance and signal Right <b>[E]</b> to return safely.");
                    break;
                case 9:
                    SetTexts("ROUNDABOUT RULES",
                        "<b>GOAL:</b> Circulate multi-lane roundabouts correctly without crashes.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Q/E]</b> Turn Signals\n" +
                        "• Slow down below 25 km/h before entering the roundabout.\n" +
                        "• <b>Give Way</b>: Traffic circulating from the right has priority.\n" +
                        "• Circulate clockwise and indicate with <b>[E]</b> before taking your exit.");
                    break;
                case 10:
                    SetTexts("FINAL COMMUTE",
                        "<b>GOAL:</b> Put all your skills to the test in the ultimate city commute!\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Space]</b> Brake\n" +
                        "• Obey all traffic lights, speed limits, crosswalks, and signs.\n" +
                        "• Pass all city checkpoints safely on your way to the terminal.\n" +
                        "• Watch out for cross traffic — 3 strikes and the commute is failed!");
                    break;
                default:
                    SetTexts("TRAFFIC TOWN",
                        "<b>GOAL:</b> Follow the road safety rules to complete the mission safely!\n" +
                        "<b>CONTROLS:</b> Use arrow keys or WASD to navigate.\n" +
                        "• Obey traffic signs, signals, and pedestrian markings.\n" +
                        "• Stay alert and drive safely!");
                    break;
            }
        }

        private void SetTexts(string title, string message)
        {
            if (titleText != null) titleText.text = title;
            if (messageText != null) messageText.text = message;
        }

        public void DismissIntro()
        {
            hasDismissed = true;
            if (introPanel != null)
            {
                introPanel.SetActive(false);
            }

            // Clear EventSystem selection so SPACE key doesn't re-trigger buttons
            if (UnityEngine.EventSystems.EventSystem.current != null)
            {
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            }

            // Disable Navigation on all UI buttons in scene
            Button[] allButtons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allButtons.Length; i++)
            {
                if (allButtons[i] != null)
                {
                    Navigation nav = allButtons[i].navigation;
                    nav.mode = Navigation.Mode.None;
                    allButtons[i].navigation = nav;
                }
            }

            Time.timeScale = 1f;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }

            var playerCars = UnityEngine.Object.FindObjectsByType<TrafficTown2D.Level3.Level3PlayerCar>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < playerCars.Length; i++)
            {
                playerCars[i].SetControlEnabled(true);
            }
            var l6Cars = UnityEngine.Object.FindObjectsByType<TrafficTown2D.Level6.Level6PlayerCar>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < l6Cars.Length; i++)
            {
                l6Cars[i].SetControlEnabled(true);
            }
            var l7Cars = UnityEngine.Object.FindObjectsByType<TrafficTown2D.Level7.Level7PlayerCar>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < l7Cars.Length; i++)
            {
                l7Cars[i].SetControlEnabled(true);
            }

            gameObject.SetActive(false);
        }

        private static void PauseForInstructions()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Paused);
                return;
            }

            Time.timeScale = 0f;
        }

        private void RestyleIntroPanel()
        {
            if (introPanel == null) return;

            RectTransform ipRt = introPanel.GetComponent<RectTransform>();
            Image bg = introPanel.GetComponent<Image>();

            // Identify Card vs full-screen Backdrop
            Transform cardT = introPanel.transform.Find("Card") ?? 
                              introPanel.transform.Find("IntroCard") ?? 
                              introPanel.transform.Find("ModalCard");

            if (cardT == null && ipRt != null && ipRt.sizeDelta.x < 700f && ipRt.sizeDelta.x > 300f)
            {
                cardT = introPanel.transform;
            }
            else if (cardT == null)
            {
                for (int i = 0; i < introPanel.transform.childCount; i++)
                {
                    Transform ch = introPanel.transform.GetChild(i);
                    if (ch.GetComponent<Image>() != null && !ch.name.Contains("Shadow"))
                    {
                        cardT = ch;
                        break;
                    }
                }
                if (cardT == null) cardT = introPanel.transform;
            }

            // If introPanel is a full-screen backdrop containing the card
            if (cardT != introPanel.transform)
            {
                StickerHUDHelper.SetFullScreen(ipRt);
                if (bg != null)
                {
                    bg.sprite = null;
                    bg.color = new Color32(0x17, 0x17, 0x17, 153); // 60% dark ink backdrop
                    bg.raycastTarget = true;
                }
            }

            // Clean up loose black shadow children
            for (int i = cardT.childCount - 1; i >= 0; i--)
            {
                Transform child = cardT.GetChild(i);
                if (child.name == "Shadow" || child.name.EndsWith("_Shadow"))
                {
                    child.gameObject.SetActive(false);
                    child.SetParent(null);
                    Destroy(child.gameObject);
                }
            }
            if (cardT.parent != null)
            {
                Transform sibShadow = cardT.parent.Find(cardT.name + "_Shadow") ?? cardT.parent.Find("Card_Shadow");
                if (sibShadow != null)
                {
                    Destroy(sibShadow.gameObject);
                }
            }

            // Top Lilac Pill Badge: "HOW TO PLAY"
            Transform badgeT = cardT.Find("BadgePill");
            if (badgeT == null)
            {
                GameObject bObj = new GameObject("BadgePill", typeof(RectTransform));
                bObj.transform.SetParent(cardT, false);
                badgeT = bObj.transform;
            }
            RectTransform br = badgeT.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(0.5f, 1f);
            br.anchorMax = new Vector2(0.5f, 1f);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.anchoredPosition = new Vector2(0f, -16f);
            br.sizeDelta = new Vector2(140f, 26f);

            Image bImg = badgeT.GetComponent<Image>() ?? badgeT.gameObject.AddComponent<Image>();
            bImg.sprite = StickerAssetFactory.GetPill();
            bImg.color = ThemeColors.Lilac;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = false;

            TMP_Text bTxt = badgeT.GetComponentInChildren<TMP_Text>();
            if (bTxt == null)
            {
                GameObject tObj = new GameObject("Text", typeof(RectTransform));
                tObj.transform.SetParent(badgeT, false);
                bTxt = tObj.AddComponent<TextMeshProUGUI>();
            }
            bTxt.text = "HOW TO PLAY";
            bTxt.fontSize = 12.5f;
            bTxt.fontStyle = FontStyles.Bold;
            bTxt.color = ThemeColors.Ink;
            bTxt.alignment = TextAlignmentOptions.Center;
            bTxt.raycastTarget = false;
            StickerHUDHelper.SetFullScreen(bTxt.rectTransform);

            // Title Text
            if (titleText == null)
            {
                titleText = cardT.Find("Title")?.GetComponent<TMP_Text>();
            }
            if (titleText != null)
            {
                titleText.transform.SetParent(cardT, false);
                titleText.color = ThemeColors.Ink;
                titleText.fontStyle = FontStyles.Bold;
                titleText.fontSize = 21f;
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.raycastTarget = false;
                RectTransform tr = titleText.rectTransform;
                tr.anchorMin = new Vector2(0.5f, 1f);
                tr.anchorMax = new Vector2(0.5f, 1f);
                tr.pivot = new Vector2(0.5f, 0.5f);
                tr.anchoredPosition = new Vector2(0f, -44f);
                tr.sizeDelta = new Vector2(440f, 28f);
            }

            // White Instruction Container Card
            Transform boxT = cardT.Find("ContentBox");
            if (boxT == null)
            {
                GameObject boxObj = new GameObject("ContentBox", typeof(RectTransform));
                boxObj.transform.SetParent(cardT, false);
                boxT = boxObj.transform;
            }
            RectTransform boxRt = boxT.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 1f);
            boxRt.anchorMax = new Vector2(0.5f, 1f);
            boxRt.pivot = new Vector2(0.5f, 1f);

            float boxTopY = -66f;
            float boxWidth = 436f;
            boxRt.anchoredPosition = new Vector2(0f, boxTopY);

            Image boxImg = boxT.GetComponent<Image>() ?? boxT.gameObject.AddComponent<Image>();
            boxImg.sprite = StickerAssetFactory.GetCard();
            boxImg.color = ThemeColors.White;
            boxImg.type = Image.Type.Sliced;
            boxImg.raycastTarget = false;

            // Message Text inside the White Container
            if (messageText == null)
            {
                messageText = cardT.Find("Message")?.GetComponent<TMP_Text>() ?? 
                              cardT.Find("Body")?.GetComponent<TMP_Text>();
            }
            if (messageText != null)
            {
                messageText.transform.SetParent(boxT, false);
                messageText.color = ThemeColors.Ink;
                messageText.fontStyle = FontStyles.Normal;
                messageText.enableWordWrapping = true;
                messageText.enableAutoSizing = false;
                messageText.fontSize = 13.5f;
                messageText.lineSpacing = 10f;
                messageText.paragraphSpacing = 6f;
                messageText.richText = true;
                messageText.alignment = TextAlignmentOptions.TopLeft;
                messageText.raycastTarget = false;

                RectTransform mr = messageText.rectTransform;
                mr.anchorMin = Vector2.zero;
                mr.anchorMax = Vector2.one;
                mr.pivot = new Vector2(0.5f, 0.5f);
                mr.offsetMin = new Vector2(16f, 12f);
                mr.offsetMax = new Vector2(-16f, -12f);
            }

            // Calculate exact wrapped text height to fit ContentBox with zero wasted space
            float textWidth = boxWidth - 32f;
            float textHeight = 90f;
            if (messageText != null && !string.IsNullOrEmpty(messageText.text))
            {
                Vector2 pref = messageText.GetPreferredValues(messageText.text, textWidth, 0f);
                textHeight = Mathf.Max(pref.y, 60f);
            }
            float boxHeight = Mathf.Ceil(textHeight + 24f);
            boxRt.sizeDelta = new Vector2(boxWidth, boxHeight);

            // Compute tightly fitted Card Height so it never overwhelms the game window
            float btnHeight = 48f;
            float btnWidth = 300f;
            float gapBoxToBtn = 12f;
            float bottomMargin = 16f;
            float cardHeight = Mathf.Abs(boxTopY) + boxHeight + gapBoxToBtn + btnHeight + bottomMargin;
            float cardWidth = 480f;

            // Style outer Card
            RectTransform cr = cardT.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f);
            cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = Vector2.zero;
            cr.sizeDelta = new Vector2(cardWidth, cardHeight);

            Image cardImg = cardT.GetComponent<Image>() ?? cardT.gameObject.AddComponent<Image>();
            cardImg.sprite = StickerAssetFactory.GetCard();
            cardImg.color = ThemeColors.SunYellow;
            cardImg.type = Image.Type.Sliced;
            cardImg.raycastTarget = true;

            Shadow cShadow = cardT.GetComponent<Shadow>() ?? cardT.gameObject.AddComponent<Shadow>();
            cShadow.effectColor = new Color(0.09f, 0.09f, 0.09f, 0.75f);
            cShadow.effectDistance = new Vector2(0f, -8f);

            // Style GOT IT! Button
            if (gotItButton == null)
            {
                gotItButton = cardT.GetComponentInChildren<Button>(true);
            }
            if (gotItButton != null)
            {
                gotItButton.transform.SetParent(cardT, false);
                gotItButton.transform.SetAsLastSibling();

                RectTransform gr = gotItButton.GetComponent<RectTransform>();
                gr.anchorMin = new Vector2(0.5f, 0f);
                gr.anchorMax = new Vector2(0.5f, 0f);
                gr.pivot = new Vector2(0.5f, 0.5f);
                gr.sizeDelta = new Vector2(btnWidth, btnHeight);
                gr.anchoredPosition = new Vector2(0f, bottomMargin + (btnHeight * 0.5f));

                Image gImg = gotItButton.GetComponent<Image>() ?? gotItButton.gameObject.AddComponent<Image>();
                gImg.sprite = StickerAssetFactory.GetButtonPrimary();
                gImg.color = ThemeColors.Purple;
                gImg.type = Image.Type.Sliced;
                gImg.raycastTarget = true;

                Shadow gShadow = gotItButton.GetComponent<Shadow>() ?? gotItButton.gameObject.AddComponent<Shadow>();
                gShadow.effectColor = new Color(0.09f, 0.09f, 0.09f, 0.75f);
                gShadow.effectDistance = new Vector2(0f, -5f);

                TMP_Text gTmp = gotItButton.GetComponentInChildren<TMP_Text>();
                if (gTmp == null)
                {
                    GameObject txtObj = new GameObject("Text", typeof(RectTransform));
                    txtObj.transform.SetParent(gotItButton.transform, false);
                    gTmp = txtObj.AddComponent<TextMeshProUGUI>();
                }
                gTmp.text = "GOT IT!";
                gTmp.color = Color.white;
                gTmp.fontSize = 20f;
                gTmp.fontStyle = FontStyles.Bold;
                gTmp.alignment = TextAlignmentOptions.Center;
                gTmp.raycastTarget = false;
                StickerHUDHelper.SetFullScreen(gTmp.rectTransform);

                Navigation nav = gotItButton.navigation;
                nav.mode = Navigation.Mode.None;
                gotItButton.navigation = nav;

                gotItButton.onClick.RemoveListener(DismissIntro);
                gotItButton.onClick.AddListener(DismissIntro);
            }
        }
    }
}
