using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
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

        public static float LastDismissUnscaledTime { get; private set; } = -10f;
        public static int LastDismissFrame { get; private set; } = -1;

        public bool IsShowing => introPanel != null && introPanel.activeSelf && !hasDismissed;

        public static bool HasActiveShowingIntro()
        {
            LevelIntroController intro = UnityEngine.Object.FindAnyObjectByType<LevelIntroController>(FindObjectsInactive.Exclude);
            return intro != null && intro.IsShowing;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneLoadHeal()
        {
            SceneManager.sceneLoaded -= OnSceneLoadedHeal;
            SceneManager.sceneLoaded += OnSceneLoadedHeal;
        }

        private static void OnSceneLoadedHeal(Scene scene, LoadSceneMode mode)
        {
            try
            {
                HealActiveScene(scene.name);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoadHeal()
        {
            HealActiveScene(SceneManager.GetActiveScene().name);
        }

        private static void HealActiveScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            if (sceneName == "Quiz" || sceneName == "QuizScene")
            {
                Canvas qc = FindSceneCanvas(null);
                if (qc != null) StickerHUDHelper.ScrubYellowBoxes(qc.transform);
                return;
            }
            if (!sceneName.StartsWith("Level") || sceneName == "LevelSelect") return;

            bool isLevel10 = sceneName == "Level10";
            HealRuntimeCanvasAndInput(null, ensureIntro: !isLevel10);
        }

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

        /// <summary>
        /// Ensures an active InputSystem EventSystem, GraphicRaycaster, non-blocking FeedbackBanner,
        /// and LevelIntroController on already-baked scenes.
        /// </summary>
        public static void HealRuntimeCanvasAndInput(string canvasName, bool ensureIntro = true)
        {
            Canvas targetCanvas = FindSceneCanvas(canvasName);
            GameObject canvasGo = targetCanvas != null ? targetCanvas.gameObject : null;
            if (canvasGo != null && targetCanvas != null)
            {
                if (!canvasGo.activeSelf) canvasGo.SetActive(true);
                targetCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                if (targetCanvas.sortingOrder < 40) targetCanvas.sortingOrder = 40;

                CanvasGroup canvasCg = canvasGo.GetComponent<CanvasGroup>();
                if (canvasCg != null)
                {
                    canvasCg.alpha = 1f;
                    canvasCg.interactable = true;
                    canvasCg.blocksRaycasts = true;
                }

                GraphicRaycaster gr = GetOrAdd<GraphicRaycaster>(canvasGo);
                gr.enabled = true;
                gr.blockingObjects = GraphicRaycaster.BlockingObjects.None;

                DisableToastRaycasts(canvasGo.transform, "FeedbackBanner");
                DisableToastRaycasts(canvasGo.transform, "FeedbackToast");

                // Migrate LevelIntroController off the Canvas onto its introPanel if mis-attached (e.g. Level 9)
                LevelIntroController canvasIntro = canvasGo.GetComponent<LevelIntroController>();
                if (canvasIntro != null)
                {
                    GameObject panelTarget = canvasIntro.introPanel;
                    if (panelTarget == null)
                    {
                        Transform found = canvasGo.transform.Find("Level9_IntroPanel") ?? canvasGo.transform.Find("LevelIntroPanel") ?? canvasGo.transform.Find("IntroPanel");
                        if (found != null) panelTarget = found.gameObject;
                    }
                    if (panelTarget != null && panelTarget != canvasGo)
                    {
                        LevelIntroController panelIntro = GetOrAdd<LevelIntroController>(panelTarget);
                        panelIntro.introPanel = panelTarget;
                        if (panelIntro.gotItButton == null) panelIntro.gotItButton = canvasIntro.gotItButton;
                        if (panelIntro.titleText == null) panelIntro.titleText = canvasIntro.titleText;
                        if (panelIntro.messageText == null) panelIntro.messageText = canvasIntro.messageText;
                        panelIntro.hasDismissed = canvasIntro.hasDismissed;
                        Object.Destroy(canvasIntro);
                    }
                }

                if (ensureIntro)
                {
                    Ensure(canvasGo.transform);
                }

                StickerHUDHelper.ScrubYellowBoxes(canvasGo.transform);
            }

            EventSystem[] allEs = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            EventSystem es = null;
            for (int i = 0; i < allEs.Length; i++)
            {
                if (allEs[i] == null) continue;
                if (es == null)
                {
                    es = allEs[i];
                }
                else
                {
                    Object.Destroy(allEs[i].gameObject);
                }
            }
            if (es == null)
            {
                es = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            }
            if (!es.gameObject.activeInHierarchy) es.gameObject.SetActive(true);
            es.enabled = true;

            InputSystemUIInputModule inputModule = es.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
            inputModule.enabled = true;
            if (inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }
            StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
            if (legacy != null) legacy.enabled = false;
        }

        private static Canvas FindSceneCanvas(string preferredName)
        {
            if (!string.IsNullOrEmpty(preferredName))
            {
                GameObject named = GameObject.Find(preferredName);
                if (named != null)
                {
                    Canvas namedCanvas = named.GetComponent<Canvas>();
                    if (namedCanvas != null && named.GetComponent<MobileTouchControlsManager>() == null)
                    {
                        return namedCanvas;
                    }
                }
            }

            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Canvas fallback = null;
            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (c == null || c.GetComponent<MobileTouchControlsManager>() != null) continue;
                if (c.gameObject.scene == SceneManager.GetActiveScene())
                {
                    if (c.GetComponentInChildren<LevelIntroController>(true) != null ||
                        c.transform.Find("LevelIntroPanel") != null ||
                        c.transform.Find("Level9_IntroPanel") != null ||
                        c.transform.Find("Level10HowToPlayModal") != null)
                    {
                        return c;
                    }
                    if (fallback == null) fallback = c;
                }
            }
            return fallback;
        }

        private static void DisableToastRaycasts(Transform root, string childName)
        {
            if (root == null) return;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null || all[i].name != childName) continue;
                Graphic[] graphics = all[i].GetComponentsInChildren<Graphic>(true);
                for (int g = 0; g < graphics.Length; g++)
                {
                    if (graphics[g] != null) graphics[g].raycastTarget = false;
                }
                CanvasGroup cg = all[i].GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.blocksRaycasts = false;
                    cg.interactable = false;
                }
            }
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            if (go == null) return null;
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private void Awake()
        {
            EnsureGotItButton();
        }

        private void Start()
        {
            if (hasDismissed) return;

            EnsureEventSystemAndRaycaster();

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

            introPanel.SetActive(true);
            CanvasGroup cg = GetOrAdd<CanvasGroup>(introPanel);
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;
            introPanel.transform.SetAsLastSibling();

            ResolveReferences();
            SetIntroContent();
            RestyleIntroPanel();
            EnsureGotItButton();
            PauseForInstructions();
        }

        private void Update()
        {
            if (!IsShowing) return;

            if (introPanel != null && introPanel.transform.parent != null &&
                introPanel.transform.GetSiblingIndex() != introPanel.transform.parent.childCount - 1)
            {
                introPanel.transform.SetAsLastSibling();
            }

            bool submitPressed = false;
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            {
                submitPressed = true;
            }
            if (!submitPressed)
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
                    {
                        submitPressed = true;
                    }
                }
                catch { }
            }

            if (submitPressed)
            {
                DismissIntro();
            }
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

            CanvasGroup cg = panel.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = true;
            cg.blocksRaycasts = true;

            Image bg = panel.AddComponent<Image>();
            bg.sprite = null;
            bg.color = ThemeColors.LightModalBackdrop;
            bg.raycastTarget = true;

            TMP_FontAsset font = StickerHUDHelper.GetFont();

            GameObject card = new GameObject("Card", typeof(RectTransform));
            card.transform.SetParent(panel.transform, false);

            GameObject titleObj = new GameObject("Title", typeof(RectTransform));
            titleObj.transform.SetParent(card.transform, false);
            titleText = titleObj.AddComponent<TextMeshProUGUI>();
            if (font != null) titleText.font = font;

            GameObject bodyObj = new GameObject("Body", typeof(RectTransform));
            bodyObj.transform.SetParent(card.transform, false);
            messageText = bodyObj.AddComponent<TextMeshProUGUI>();
            if (font != null) messageText.font = font;

            GameObject btnObj = new GameObject("GotItButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(card.transform, false);
            gotItButton = btnObj.GetComponent<Button>();
            gotItButton.targetGraphic = btnObj.GetComponent<Image>();

            GameObject btnTextObj = new GameObject("Text", typeof(RectTransform));
            btnTextObj.transform.SetParent(btnObj.transform, false);
            TextMeshProUGUI btnTmp = btnTextObj.AddComponent<TextMeshProUGUI>();
            if (font != null) btnTmp.font = font;
            btnTmp.raycastTarget = false;

            return panel;
        }

        private void EnsureEventSystemAndRaycaster()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null && introPanel != null)
            {
                parentCanvas = introPanel.GetComponentInParent<Canvas>();
            }
            if (parentCanvas != null)
            {
                GraphicRaycaster gr = GetOrAdd<GraphicRaycaster>(parentCanvas.gameObject);
                gr.enabled = true;
            }

            HealRuntimeCanvasAndInput(null);
        }

        private void EnsureGotItButton()
        {
            if (gotItButton == null && introPanel != null)
            {
                gotItButton = introPanel.GetComponentInChildren<Button>(true);
            }

            if (gotItButton != null)
            {
                if (!gotItButton.gameObject.activeSelf) gotItButton.gameObject.SetActive(true);
                gotItButton.enabled = true;
                gotItButton.interactable = true;
                gotItButton.transform.localScale = Vector3.one;

                Transform cursor = gotItButton.transform;
                while (cursor != null)
                {
                    CanvasGroup cg = cursor.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        cg.alpha = 1f;
                        cg.interactable = true;
                        cg.blocksRaycasts = true;
                    }
                    if (cursor.GetComponent<Canvas>() != null) break;
                    cursor = cursor.parent;
                }

                Image btnImg = gotItButton.GetComponent<Image>();
                if (btnImg != null)
                {
                    btnImg.raycastTarget = true;
                    if (gotItButton.targetGraphic == null)
                    {
                        gotItButton.targetGraphic = btnImg;
                    }
                }

                Navigation nav = gotItButton.navigation;
                nav.mode = Navigation.Mode.None;
                gotItButton.navigation = nav;

                gotItButton.onClick.RemoveListener(DismissIntro);
                gotItButton.onClick.AddListener(DismissIntro);

                Graphic[] childGraphics = gotItButton.GetComponentsInChildren<Graphic>(true);
                for (int i = 0; i < childGraphics.Length; i++)
                {
                    if (childGraphics[i] != gotItButton.targetGraphic && childGraphics[i].gameObject != gotItButton.gameObject)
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
                        "• <b>Ambulance:</b> Pull over to the left and yield.\n" +
                        "• <b>Distraction:</b> Ignore incoming phone alerts while driving!");
                    break;
                case 4:
                    SetTexts("NIGHT DRIVING",
                        "<b>GOAL:</b> Master driving in darkness using vehicle lights correctly.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[L]</b> Headlights • <b>[F]</b> High Beams • <b>[H]</b> Hazard\n" +
                        "• Turn headlights <b>ON [L]</b> immediately when driving at night.\n" +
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
                        "<b>GOAL:</b> Overtake slow vehicles safely on two-lane Indian roads.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Q/E]</b> Turn Signals\n" +
                        "• <b>Keep Left:</b> Drive in the left lane; oncoming traffic uses the right lane.\n" +
                        "• <b>Dashed lines</b> allow passing; <b>solid lines</b> strictly forbid it.\n" +
                        "• Signal Right <b>[E]</b>, check oncoming traffic gap, overtake on the right, and signal Left <b>[Q]</b> to return.");
                    break;
                case 9:
                    SetTexts("ROUNDABOUT RULES",
                        "<b>GOAL:</b> Circulate multi-lane roundabouts correctly without crashes.\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Q/E]</b> Turn Signals\n" +
                        "• Keep left approaching the island and slow down below 25 km/h.\n" +
                        "• <b>Give Way</b>: Traffic circulating from the right has priority.\n" +
                        "• Circulate clockwise and indicate Left <b>[Q]</b> before taking your exit.");
                    break;
                case 10:
                    SetTexts("FINAL COMMUTE",
                        "<b>GOAL:</b> Put all your skills to the test in the ultimate city commute!\n" +
                        "<b>CONTROLS:</b> <b>[W/S]</b> Drive • <b>[A/D]</b> Steer • <b>[Space]</b> Brake\n" +
                        "• Obey all traffic lights, speed limits, crosswalks, and signs.\n" +
                        "• Pass all city checkpoints safely on your way to the terminal.\n" +
                        "• Watch out for cross traffic — 3 strikes and the commute is failed!");
                    break;
                case 11:
                    SetTexts("HELMET, PILLION & SPEED CHECKPOINT",
                        "<b>GOAL:</b> Ride safely by wearing helmets, picking up your pillion passenger, and obeying the 40 km/h checkpoint!\n" +
                        "<b>CONTROLS:</b> <b>[H]</b> Equip Helmet • <b>[Q/Z]</b> Left • <b>[E/X]</b> Right • <b>[W/S]</b> Ride/Brake\n" +
                        "• Press <b>[H]</b> to equip your helmet before riding out (Right indicator!).\n" +
                        "• Stop at the Pillion Bay, board your passenger, then press <b>[H]</b> for their helmet (Sec. 129 MVA).\n" +
                        "• Stay at or below <b>40 km/h</b> through the Police Checkpoint & signal Left to park.");
                    break;
                case 12:
                    SetTexts("NO LANE-SPLITTING & ZIG-ZAG DISCIPLINE",
                        "<b>GOAL:</b> Ride smoothly across 3 urban lanes without weaving, tailgating, or crossing solid white lines!\n" +
                        "<b>CONTROLS:</b> <b>[H]</b> Helmet • <b>[Q/Z]</b> Left • <b>[E/X]</b> Right • <b>[W/S/SPACE]</b> Ride/Brake\n" +
                        "• Equip Helmet <b>[H]</b> & signal Right before merging from the Start Bay into Lane 1.\n" +
                        "• Activate matching indicator for <b>0.8s</b> before crossing dashed lines (no zig-zagging!).\n" +
                        "• Keep a <b>2-second braking gap</b>, overtake the hazard van in Lane 2, and never cross solid lines!");
                    break;
                case 13:
                    SetTexts("ADVANCE STOP-BOX & FREE-LEFT SLIP LANE",
                        "<b>GOAL:</b> Position inside the Two-Wheeler Stop-Box on Red and navigate the Free-Left Slip Lane safely!\n" +
                        "<b>CONTROLS:</b> <b>[H]</b> Helmet • <b>[Q/Z]</b> Left • <b>[E/X]</b> Right • <b>[W/S/SPACE]</b> Ride/Brake\n" +
                        "• Equip Helmet <b>[H]</b> & signal Right to merge, then filter into the green <b>Advance Stop-Box</b> on RED (stay behind zebra!).\n" +
                        "• On GREEN, proceed to Junction 2, signal <b>LEFT [Q/Z]</b>, and enter the Free-Left Slip Lane.\n" +
                        "• Come to a full stop for crossing pedestrians, <b>Give Way</b> to cross traffic, then signal Right to park!");
                    break;
                case 14:
                    SetTexts("HEAVY VEHICLE BLIND-SPOT & RIGHT OVERTAKE",
                        "<b>GOAL:</b> Avoid heavy vehicle \"No-Zones\", sound your horn at the blind curve, and overtake safely on the right!\n" +
                        "<b>CONTROLS:</b> <b>[H]</b> Helmet • <b>[G/B]</b> Horn • <b>[Q/Z]</b> Left • <b>[E/X]</b> Right • <b>[W/S/SPACE]</b> Ride/Brake\n" +
                        "• Equip Helmet <b>[H]</b> & signal Right to merge; stay out of red/amber truck & bus <b>No-Zones</b>.\n" +
                        "• <b>Never overtake on the left</b> along the shoulder!\n" +
                        "• Hold lane at the solid-line <b>Blind Curve</b>, sound Horn <b>[G/B]</b>, then overtake on the right on the broken straightaway!");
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
            LastDismissFrame = Time.frameCount;
            LastDismissUnscaledTime = Time.unscaledTime;
            if (introPanel != null)
            {
                CanvasGroup cg = introPanel.GetComponent<CanvasGroup>();
                if (cg != null)
                {
                    cg.alpha = 0f;
                    cg.interactable = false;
                    cg.blocksRaycasts = false;
                }
                introPanel.SetActive(false);
            }

            // Clear EventSystem selection so SPACE key doesn't re-trigger buttons
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            GameInputHelper.ResetAllVirtualInputs();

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

            var playerControllers = UnityEngine.Object.FindObjectsByType<TrafficTown2D.Player.PlayerController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < playerControllers.Length; i++)
            {
                playerControllers[i].IsMovementLocked = false;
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
            var l10Cars = UnityEngine.Object.FindObjectsByType<TrafficTown2D.Level10.Level10PlayerCar>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < l10Cars.Length; i++)
            {
                l10Cars[i].SetControlEnabled(true);
            }
            var bikes = UnityEngine.Object.FindObjectsByType<TrafficTown2D.Level11.BikeController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < bikes.Length; i++)
            {
                bikes[i].SetControlEnabled(true);
            }

            if (introPanel != null && gameObject == introPanel)
            {
                gameObject.SetActive(false);
            }
            else if (GetComponent<Canvas>() == null && transform.childCount == 0)
            {
                gameObject.SetActive(false);
            }
            else
            {
                enabled = false;
            }
        }

        private static void PauseForInstructions()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Paused);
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
                    bg.color = ThemeColors.LightModalBackdrop;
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

            // Top Badge Pill: "HOW TO PLAY" (Elevated Slate with Warm Gold border & text)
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

            Image bImg = GetOrAdd<Image>(badgeT.gameObject);
            bImg.sprite = StickerAssetFactory.GetPill();
            bImg.color = ThemeColors.LightLavender;
            bImg.type = Image.Type.Sliced;
            bImg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(badgeT.gameObject, ThemeColors.LightLavenderBorder);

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
            bTxt.color = ThemeColors.LightTextViolet;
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
                titleText.color = ThemeColors.LightTextInk;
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

            // Pastel Sky Mist Instruction Container Card with crisp 2px Sky Blue border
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

            Image boxImg = GetOrAdd<Image>(boxT.gameObject);
            boxImg.sprite = StickerAssetFactory.GetCard();
            boxImg.color = ThemeColors.LightSkyMist;
            boxImg.type = Image.Type.Sliced;
            boxImg.raycastTarget = false;
            StickerAssetFactory.ApplyCardOutline(boxT.gameObject, ThemeColors.SkyBlue);

            // Message Text inside ContentBox
            if (messageText == null)
            {
                messageText = cardT.Find("Message")?.GetComponent<TMP_Text>() ?? 
                              cardT.Find("Body")?.GetComponent<TMP_Text>();
            }
            if (messageText != null)
            {
                messageText.transform.SetParent(boxT, false);
                messageText.color = ThemeColors.LightTextInk;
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

            // Style outer Card: Deep Slate Navy (~0.94 alpha) with 2px Warm Gold outline
            RectTransform cr = cardT.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f);
            cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = Vector2.zero;
            cr.sizeDelta = new Vector2(cardWidth, cardHeight);

            Image cardImg = GetOrAdd<Image>(cardT.gameObject);
            cardImg.sprite = StickerAssetFactory.GetCard();
            cardImg.color = ThemeColors.LightCardCream;
            cardImg.type = Image.Type.Sliced;
            cardImg.raycastTarget = true;
            StickerAssetFactory.ApplyCardOutline(cardT.gameObject, ThemeColors.MenuRoseOutline);

            Shadow cShadow = GetOrAdd<Shadow>(cardT.gameObject);
            cShadow.effectColor = ThemeColors.LightCardShadow;
            cShadow.effectDistance = new Vector2(0f, -6f);

            // Style GOT IT! Button (Pastel Lavender with crisp violet border & bold text)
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

                Image gImg = GetOrAdd<Image>(gotItButton.gameObject);
                gImg.sprite = StickerAssetFactory.GetButtonPrimary();
                gImg.color = ThemeColors.LightPrimaryLavender;
                gImg.type = Image.Type.Sliced;
                gImg.raycastTarget = true;
                StickerAssetFactory.ApplyButtonOutline(gotItButton.gameObject, ThemeColors.LightLavenderBorder, isPrimary: true);
                gotItButton.targetGraphic = gImg;
                gotItButton.interactable = true;
                gotItButton.transition = Selectable.Transition.ColorTint;
                ColorBlock cb = gotItButton.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f);
                cb.pressedColor = new Color(0.90f, 0.90f, 0.94f, 1f);
                cb.selectedColor = Color.white;
                gotItButton.colors = cb;

                AnimatedUIButton animBtn = gotItButton.GetComponent<AnimatedUIButton>();
                if (animBtn != null)
                {
                    animBtn.Configure(ThemeColors.LightPrimaryLavender, ThemeColors.LightPrimaryLavenderHover, ThemeColors.LightPrimaryLavenderPressed, 1.04f, 0.96f, gImg);
                }

                Shadow gShadow = GetOrAdd<Shadow>(gotItButton.gameObject);
                gShadow.effectColor = ThemeColors.LightCardShadow;
                gShadow.effectDistance = new Vector2(0f, -4f);

                TMP_Text gTmp = gotItButton.GetComponentInChildren<TMP_Text>();
                if (gTmp == null)
                {
                    GameObject txtObj = new GameObject("Text", typeof(RectTransform));
                    txtObj.transform.SetParent(gotItButton.transform, false);
                    gTmp = txtObj.AddComponent<TextMeshProUGUI>();
                }
                TMP_FontAsset font = StickerHUDHelper.GetFont();
                if (font != null) gTmp.font = font;
                if (string.IsNullOrWhiteSpace(gTmp.text)) gTmp.text = "GOT IT!";
                gTmp.color = ThemeColors.LightTextViolet;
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
