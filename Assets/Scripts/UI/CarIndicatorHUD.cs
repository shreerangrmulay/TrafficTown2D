using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TrafficTown2D.Player;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Interactive On-Screen Turn Indicator HUD widget.
    /// Provides clickable buttons for Left (Q), Hazard (H), and Right (E) signals,
    /// and flashes synchronously with the player car's physical indicator lights.
    /// </summary>
    public sealed class CarIndicatorHUD : MonoBehaviour
    {
        [Header("Target Controller")]
        [SerializeField] private CarIndicatorController carIndicator;

        [Header("Buttons & Images")]
        [SerializeField] private Button leftButton;
        [SerializeField] private Image leftButtonBg;
        [SerializeField] private TMP_Text leftButtonText;

        [SerializeField] private Button hazardButton;
        [SerializeField] private Image hazardButtonBg;
        [SerializeField] private TMP_Text hazardButtonText;

        [SerializeField] private Button rightButton;
        [SerializeField] private Image rightButtonBg;
        [SerializeField] private TMP_Text rightButtonText;

        [SerializeField] private TMP_Text hintLabel;

        // Styling Colors (Unified Light Pastel Theme)
        private static readonly Color ContainerBgColor = ThemeColors.LightCardCream;
        private static readonly Color ButtonIdleBgColor = ThemeColors.LightSkyMist;
        private static readonly Color ButtonAmberActiveColor = ThemeColors.LightButter;
        private static readonly Color ButtonAmberDimColor = new Color32(0xFE, 0xF9, 0xC3, 0xFF);
        private static readonly Color ButtonHazardActiveColor = ThemeColors.LightCoral;
        private static readonly Color ButtonHazardDimColor = new Color32(0xFF, 0xED, 0xED, 0xFF);

        private static readonly Color TextIdleColor = ThemeColors.LightTextInk;
        private static readonly Color TextDarkColor = ThemeColors.LightTextWarning;
        private static readonly Color TextWarmColor = ThemeColors.LightTextWarning;

        private void Awake()
        {
            EnsureButtonListeners();
        }

        private void Start()
        {
            if (carIndicator == null)
            {
                carIndicator = FindAnyObjectByType<CarIndicatorController>();
            }
        }

        private void Update()
        {
            if (carIndicator == null)
            {
                carIndicator = FindAnyObjectByType<CarIndicatorController>();
                if (carIndicator == null) return;
            }

            UpdateVisualFeedback();
        }

        public void BindCar(CarIndicatorController controller)
        {
            carIndicator = controller;
            EnsureButtonListeners();
        }

        private void EnsureButtonListeners()
        {
            if (leftButton != null)
            {
                leftButton.onClick.RemoveListener(OnLeftClicked);
                leftButton.onClick.AddListener(OnLeftClicked);
            }
            if (hazardButton != null)
            {
                hazardButton.onClick.RemoveListener(OnHazardClicked);
                hazardButton.onClick.AddListener(OnHazardClicked);
            }
            if (rightButton != null)
            {
                rightButton.onClick.RemoveListener(OnRightClicked);
                rightButton.onClick.AddListener(OnRightClicked);
            }
        }

        private void OnLeftClicked()
        {
            if (carIndicator != null) carIndicator.ToggleLeft();
        }

        private void OnHazardClicked()
        {
            if (carIndicator != null) carIndicator.ToggleHazard();
        }

        private void OnRightClicked()
        {
            if (carIndicator != null) carIndicator.ToggleRight();
        }

        private void UpdateVisualFeedback()
        {
            if (carIndicator == null) return;

            bool isBlink = carIndicator.BlinkState;
            IndicatorState state = carIndicator.State;

            // 1. Left Indicator Button
            bool leftActive = (state == IndicatorState.Left || state == IndicatorState.Hazard);
            if (leftButtonBg != null && leftButtonText != null)
            {
                if (leftActive)
                {
                    leftButtonBg.color = isBlink ? ButtonAmberActiveColor : ButtonAmberDimColor;
                    leftButtonText.color = isBlink ? TextDarkColor : TextWarmColor;
                }
                else
                {
                    leftButtonBg.color = ButtonIdleBgColor;
                    leftButtonText.color = TextIdleColor;
                }
            }

            // 2. Right Indicator Button
            bool rightActive = (state == IndicatorState.Right || state == IndicatorState.Hazard);
            if (rightButtonBg != null && rightButtonText != null)
            {
                if (rightActive)
                {
                    rightButtonBg.color = isBlink ? ButtonAmberActiveColor : ButtonAmberDimColor;
                    rightButtonText.color = isBlink ? TextDarkColor : TextWarmColor;
                }
                else
                {
                    rightButtonBg.color = ButtonIdleBgColor;
                    rightButtonText.color = TextIdleColor;
                }
            }

            // 3. Hazard Button
            bool hazardActive = (state == IndicatorState.Hazard);
            if (hazardButtonBg != null && hazardButtonText != null)
            {
                if (hazardActive)
                {
                    hazardButtonBg.color = isBlink ? ButtonHazardActiveColor : ButtonHazardDimColor;
                    hazardButtonText.color = ThemeColors.LightTextDanger;
                }
                else
                {
                    hazardButtonBg.color = ButtonIdleBgColor;
                    hazardButtonText.color = TextIdleColor;
                }
            }
        }

        /// <summary>
        /// Automatically ensures that a CarIndicatorHUD exists on the active Canvas.
        /// </summary>
        public static CarIndicatorHUD EnsureHUD(CarIndicatorController controller)
        {
            string activeSc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (SemicircularSpeedometerUI.ShouldShowForScene(activeSc))
            {
                SemicircularSpeedometerUI.EnsureInstance();
                CarIndicatorHUD legacy = FindAnyObjectByType<CarIndicatorHUD>();
                if (legacy != null) legacy.gameObject.SetActive(false);
                return null;
            }

            CarIndicatorHUD existing = FindAnyObjectByType<CarIndicatorHUD>();
            if (existing != null)
            {
                existing.BindCar(controller);
                return existing;
            }

            Canvas canvas = null;
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allCanvases.Length; i++)
            {
                if (allCanvases[i] != null && allCanvases[i].GetComponent<TrafficTown2D.Core.MobileTouchControlsManager>() == null)
                {
                    canvas = allCanvases[i];
                    break;
                }
            }
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("IndicatorCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasObj.AddComponent<CanvasScaler>();
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            // Create HUD container
            GameObject hudObj = new GameObject("CarIndicatorHUD");
            hudObj.transform.SetParent(canvas.transform, false);

            RectTransform hudRect = hudObj.AddComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0.5f, 0f);
            hudRect.anchorMax = new Vector2(0.5f, 0f);
            hudRect.pivot = new Vector2(0.5f, 0f);
            hudRect.anchoredPosition = new Vector2(0f, 54f);
            hudRect.sizeDelta = new Vector2(236f, 38f);

            Image hudBg = hudObj.AddComponent<Image>();
            hudBg.sprite = StickerAssetFactory.GetPill();
            hudBg.type = Image.Type.Sliced;
            hudBg.color = ContainerBgColor;
            hudBg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(hudObj, ThemeColors.SkyBlue);

            CarIndicatorHUD hud = hudObj.AddComponent<CarIndicatorHUD>();

            // Create Left Button: [Q] ◄
            hud.leftButton = CreateButton(hudObj.transform, "Btn_Left", new Vector2(-74f, 0f), new Vector2(68f, 28f), "◄  Q", out hud.leftButtonBg, out hud.leftButtonText);

            // Create Hazard Button: [!] H
            hud.hazardButton = CreateButton(hudObj.transform, "Btn_Hazard", new Vector2(0f, 0f), new Vector2(58f, 28f), "[!] H", out hud.hazardButtonBg, out hud.hazardButtonText);

            // Create Right Button: E ►
            hud.rightButton = CreateButton(hudObj.transform, "Btn_Right", new Vector2(74f, 0f), new Vector2(68f, 28f), "E  ►", out hud.rightButtonBg, out hud.rightButtonText);

            hud.BindCar(controller);
            return hud;
        }

        private static Button CreateButton(Transform parent, string name, Vector2 pos, Vector2 size, string label, out Image bgImage, out TMP_Text labelText)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            bgImage = btnObj.AddComponent<Image>();
            bgImage.sprite = StickerAssetFactory.GetPill();
            bgImage.type = Image.Type.Sliced;
            bgImage.color = ButtonIdleBgColor;

            Button btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(0.24f, 0.32f, 0.45f, 1f);
            cb.pressedColor = new Color(0.18f, 0.24f, 0.36f, 1f);
            btn.colors = cb;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);

            labelText = txtObj.AddComponent<TextMeshProUGUI>();
            labelText.text = label;
            labelText.fontSize = 13.5f;
            labelText.fontStyle = FontStyles.Bold;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.color = TextIdleColor;
            labelText.raycastTarget = false;

            RectTransform txtRt = labelText.rectTransform;
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;
            txtRt.anchoredPosition = Vector2.zero;

            return btn;
        }
    }

    /// <summary>
    /// Sleek bottom-center 180-degree Semicircular Speedometer Gauge with dynamic needle,
    /// speed-zone color feedback, D/R gear badge, and built-in Left/Right turn-signal dots
    /// synchronized with CarIndicatorController.
    /// </summary>
    public sealed class SemicircularSpeedometerUI : MonoBehaviour
    {
        public static SemicircularSpeedometerUI Instance { get; private set; }

        private const float GaugeMaxKmh = 80f;

        private Canvas gaugeCanvas;
        private GameObject gaugeRoot;
        private Image arcFillImage;
        private RectTransform needleRt;
        private TMP_Text speedValueText;
        private TMP_Text gearBadgeText;
        private Image gearBadgeBg;
        private GameObject limitBadgeGo;

        private Image leftDotBg;
        private Image leftDotHalo;
        private TMP_Text leftDotGlyph;
        private Image rightDotBg;
        private Image rightDotHalo;
        private TMP_Text rightDotGlyph;

        private float displaySpeedKmh;
        private float activeLimitKmh = 40f;
        private string activeSceneName = "";

        private TrafficTown2D.Level3.Level3PlayerCar cachedL3Car;
        private TrafficTown2D.Level6.Level6PlayerCar cachedL6Car;
        private TrafficTown2D.Level7.Level7PlayerCar cachedL7Car;
        private TrafficTown2D.Level10.Level10PlayerCar cachedL10Car;
        private TrafficTown2D.Level11.BikeController cachedBike;
        private CarIndicatorController cachedIndicator;

        private static Sprite semiBgSprite;
        private static Sprite semiArcSprite;
        private static Sprite circleSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInit()
        {
            string sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (ShouldShowForScene(sc))
            {
                EnsureInstance();
            }
        }

        public static bool ShouldShowForScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith("Level")) return false;
            return sceneName != "Level1" && sceneName != "Level2" && sceneName != "Level5";
        }

        public static SemicircularSpeedometerUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("SemicircularSpeedometerCanvas");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SemicircularSpeedometerUI>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildGaugeUI();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            activeSceneName = scene.name ?? "";
            displaySpeedKmh = 0f;
            cachedL3Car = null;
            cachedL6Car = null;
            cachedL7Car = null;
            cachedL10Car = null;
            cachedBike = null;
            cachedIndicator = null;
            RefreshVisibility();
        }

        private void Update()
        {
            bool visible = RefreshVisibility();
            if (!visible) return;

            ResolveVehicleReferences();
            ReadSpeedAndLimit(out float targetSpeedKmh, out float limitKmh);
            activeLimitKmh = Mathf.Max(10f, limitKmh);

            HideLegacyBottomCenterPills();

            displaySpeedKmh = Mathf.Lerp(displaySpeedKmh, targetSpeedKmh, Time.unscaledDeltaTime * 12f);
            if (Mathf.Abs(displaySpeedKmh) < 0.25f && targetSpeedKmh < 0.25f) displaySpeedKmh = 0f;

            float ratio = Mathf.Clamp01(displaySpeedKmh / GaugeMaxKmh);
            if (arcFillImage != null)
            {
                arcFillImage.fillAmount = ratio;
                arcFillImage.color = GetSpeedZoneColor(displaySpeedKmh, activeLimitKmh, out bool isOverspeed);
                if (limitBadgeGo != null)
                {
                    limitBadgeGo.SetActive(isOverspeed && (Mathf.Sin(Time.unscaledTime * 10f) > -0.25f));
                }
            }

            if (needleRt != null)
            {
                float angle = Mathf.Lerp(90f, -90f, ratio);
                needleRt.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            if (speedValueText != null)
            {
                speedValueText.text = Mathf.RoundToInt(Mathf.Abs(targetSpeedKmh)).ToString();
            }

            bool inRev = TrafficTown2D.Core.GameInputHelper.ActiveVehicleInReverse;
            if (gearBadgeText != null) gearBadgeText.text = inRev ? "R" : "D";
            if (gearBadgeBg != null) gearBadgeBg.color = inRev ? new Color32(0xF5, 0x9E, 0x0B, 0xFF) : new Color32(0x10, 0xB9, 0x81, 0xFF);

            UpdateIndicatorDots();
        }

        private bool RefreshVisibility()
        {
            if (gaugeRoot == null) return false;
            bool showScene = ShouldShowForScene(activeSceneName);
            if (!showScene)
            {
                gaugeRoot.SetActive(false);
                return false;
            }

            var intro = FindAnyObjectByType<LevelIntroController>(FindObjectsInactive.Exclude);
            bool introShowing = intro != null && intro.IsShowing;
            bool paused = Time.timeScale <= 0.01f
                || (TrafficTown2D.Core.GameManager.Instance != null && TrafficTown2D.Core.GameManager.Instance.CurrentState != TrafficTown2D.Core.GameState.Playing);

            bool shouldShow = !introShowing && !paused;
            if (gaugeRoot.activeSelf != shouldShow) gaugeRoot.SetActive(shouldShow);
            return shouldShow;
        }

        private void ResolveVehicleReferences()
        {
            if (cachedL3Car == null && cachedL6Car == null && cachedL7Car == null && cachedL10Car == null && cachedBike == null)
            {
                cachedL3Car = FindAnyObjectByType<TrafficTown2D.Level3.Level3PlayerCar>();
                if (cachedL3Car == null) cachedL6Car = FindAnyObjectByType<TrafficTown2D.Level6.Level6PlayerCar>();
                if (cachedL6Car == null) cachedL7Car = FindAnyObjectByType<TrafficTown2D.Level7.Level7PlayerCar>();
                if (cachedL7Car == null) cachedL10Car = FindAnyObjectByType<TrafficTown2D.Level10.Level10PlayerCar>();
                if (cachedL10Car == null) cachedBike = FindAnyObjectByType<TrafficTown2D.Level11.BikeController>();
            }

            if (cachedIndicator == null)
            {
                if (cachedL3Car != null) cachedIndicator = cachedL3Car.IndicatorController;
                else if (cachedL6Car != null) cachedIndicator = cachedL6Car.IndicatorController;
                else if (cachedL7Car != null) cachedIndicator = cachedL7Car.IndicatorController;
                else if (cachedL10Car != null) cachedIndicator = cachedL10Car.GetComponent<CarIndicatorController>();
                else if (cachedBike != null) cachedIndicator = cachedBike.IndicatorController;
                if (cachedIndicator == null) cachedIndicator = FindAnyObjectByType<CarIndicatorController>();
            }
        }

        private void ReadSpeedAndLimit(out float speedKmh, out float limitKmh)
        {
            if (cachedL3Car != null)
            {
                speedKmh = cachedL3Car.CurrentSpeedKmh;
                limitKmh = cachedL3Car.CurrentSpeedLimitKmh;
                return;
            }
            if (cachedL6Car != null)
            {
                speedKmh = cachedL6Car.CurrentSpeedKmh;
                limitKmh = 40f;
                return;
            }
            if (cachedL7Car != null)
            {
                speedKmh = cachedL7Car.CurrentSpeedKmh;
                limitKmh = cachedL7Car.SpeedLimitKmh;
                return;
            }
            if (cachedL10Car != null)
            {
                speedKmh = cachedL10Car.CurrentSpeedKmh;
                limitKmh = cachedL10Car.SpeedLimitKmh;
                return;
            }
            if (cachedBike != null)
            {
                speedKmh = cachedBike.CurrentSpeedKmh;
                limitKmh = cachedBike.SpeedLimitKmh;
                return;
            }
            speedKmh = TrafficTown2D.Core.GameInputHelper.ActiveVehicleSpeedKmh;
            limitKmh = 40f;
        }

        private static Color GetSpeedZoneColor(float speed, float limit, out bool isOverspeed)
        {
            if (speed > limit + 0.5f)
            {
                isOverspeed = true;
                return new Color32(0xEF, 0x44, 0x44, 0xFF);
            }
            isOverspeed = false;
            if (speed > limit - 3f)
            {
                return new Color32(0xF5, 0x9E, 0x0B, 0xFF);
            }
            return new Color32(0x10, 0xB9, 0x81, 0xFF);
        }

        private void UpdateIndicatorDots()
        {
            bool hasCtrl = cachedIndicator != null;
            bool blinkOn = hasCtrl && cachedIndicator.BlinkState;
            bool isHazard = hasCtrl && cachedIndicator.HazardActive;
            bool leftOn = hasCtrl && cachedIndicator.LeftSignalActive && blinkOn;
            bool rightOn = hasCtrl && cachedIndicator.RightSignalActive && blinkOn;

            Color activeCol = isHazard ? new Color32(0xF5, 0x9E, 0x0B, 0xFF) : new Color32(0x22, 0xC5, 0x5E, 0xFF);
            Color dimBg = new Color32(0xFF, 0xE4, 0xEC, 0xFF);
            Color dimGlyph = new Color32(0x83, 0x4E, 0x67, 0xFF);

            if (leftDotBg != null) leftDotBg.color = leftOn ? activeCol : dimBg;
            if (leftDotGlyph != null) leftDotGlyph.color = leftOn ? Color.white : dimGlyph;
            if (leftDotHalo != null)
            {
                leftDotHalo.enabled = leftOn;
                leftDotHalo.color = new Color(activeCol.r, activeCol.g, activeCol.b, 0.35f);
            }

            if (rightDotBg != null) rightDotBg.color = rightOn ? activeCol : dimBg;
            if (rightDotGlyph != null) rightDotGlyph.color = rightOn ? Color.white : dimGlyph;
            if (rightDotHalo != null)
            {
                rightDotHalo.enabled = rightOn;
                rightDotHalo.color = new Color(activeCol.r, activeCol.g, activeCol.b, 0.35f);
            }
        }

        private static readonly string[] LegacyBottomLeftSpeedoNames =
        {
            "Speedo",
            "StickerSpeedometerCard",
            "SpeedoCard",
            "Speedo_Shadow",
            "BikeSpeedoCard",
            "BikeSpeedoShadow",
            "SpeedometerCard"
        };

        private static void HideLegacyBottomCenterPills()
        {
            CarIndicatorHUD legacyInd = FindAnyObjectByType<CarIndicatorHUD>();
            if (legacyInd != null && legacyInd.gameObject.activeSelf)
            {
                legacyInd.gameObject.SetActive(false);
            }

            GameObject hints = GameObject.Find("KeyCapHintsRow");
            if (hints != null && hints.activeSelf)
            {
                hints.SetActive(false);
            }

            for (int i = 0; i < LegacyBottomLeftSpeedoNames.Length; i++)
            {
                GameObject legacySpeedo = GameObject.Find(LegacyBottomLeftSpeedoNames[i]);
                if (legacySpeedo != null && legacySpeedo.activeSelf)
                {
                    legacySpeedo.SetActive(false);
                }
            }
        }

        private void BuildGaugeUI()
        {
            gaugeCanvas = gameObject.AddComponent<Canvas>();
            gaugeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            gaugeCanvas.sortingOrder = 140;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            gaugeRoot = new GameObject("SemicircularGaugeRoot", typeof(RectTransform));
            gaugeRoot.transform.SetParent(transform, false);
            RectTransform rootRt = gaugeRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0f);
            rootRt.anchorMax = new Vector2(0.5f, 0f);
            rootRt.pivot = new Vector2(0.5f, 0f);
            rootRt.anchoredPosition = new Vector2(0f, 10f);
            rootRt.sizeDelta = new Vector2(244f, 126f);

            EnsureSprites();
            TMP_FontAsset font = StickerHUDHelper.GetFont();

            Image bgImg = CreateImg(gaugeRoot.transform, "DialBackdrop", Vector2.zero, new Vector2(240f, 120f), semiBgSprite, new Color32(0xFF, 0xF8, 0xFA, 0xF5));
            SetBottomCenter(bgImg.GetComponent<RectTransform>(), Vector2.zero);

            Image trackImg = CreateImg(gaugeRoot.transform, "DialTrackArc", Vector2.zero, new Vector2(220f, 110f), semiArcSprite, new Color32(0xFF, 0xD1, 0xDC, 0xFF));
            SetBottomCenter(trackImg.GetComponent<RectTransform>(), new Vector2(0f, 4f));

            arcFillImage = CreateImg(gaugeRoot.transform, "DialFillArc", Vector2.zero, new Vector2(220f, 110f), semiArcSprite, new Color32(0x10, 0xB9, 0x81, 0xFF));
            SetBottomCenter(arcFillImage.GetComponent<RectTransform>(), new Vector2(0f, 4f));
            arcFillImage.type = Image.Type.Filled;
            arcFillImage.fillMethod = Image.FillMethod.Radial180;
            arcFillImage.fillOrigin = (int)Image.Origin180.Bottom;
            arcFillImage.fillClockwise = true;
            arcFillImage.fillAmount = 0f;

            int[] tickValues = { 0, 20, 40, 60, 80 };
            for (int i = 0; i < tickValues.Length; i++)
            {
                float t = tickValues[i] / GaugeMaxKmh;
                float rad = Mathf.Lerp(Mathf.PI, 0f, t);
                Vector2 tickPos = new Vector2(Mathf.Cos(rad) * 86f, 6f + Mathf.Sin(rad) * 86f);
                Image tick = CreateImg(gaugeRoot.transform, $"Tick_{tickValues[i]}", tickPos, new Vector2(3f, 9f), null, new Color32(0x2A, 0x14, 0x38, 0xB0));
                tick.GetComponent<RectTransform>().localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(90f, -90f, t));

                Vector2 lblPos = new Vector2(Mathf.Cos(rad) * 70f, 10f + Mathf.Sin(rad) * 68f);
                TMP_Text tLbl = CreateTxt(gaugeRoot.transform, $"TickLbl_{tickValues[i]}", tickValues[i].ToString(), 8.5f, new Color32(0x2A, 0x14, 0x38, 0xFF), lblPos, new Vector2(24f, 14f), font);
                tLbl.alignment = TextAlignmentOptions.Center;
            }

            GameObject needleGo = new GameObject("Needle", typeof(RectTransform), typeof(Image));
            needleGo.transform.SetParent(gaugeRoot.transform, false);
            needleRt = needleGo.GetComponent<RectTransform>();
            needleRt.anchorMin = new Vector2(0.5f, 0f);
            needleRt.anchorMax = new Vector2(0.5f, 0f);
            needleRt.pivot = new Vector2(0.5f, 0.1f);
            needleRt.anchoredPosition = new Vector2(0f, 10f);
            needleRt.sizeDelta = new Vector2(4f, 74f);
            Image nImg = needleGo.GetComponent<Image>();
            nImg.color = new Color32(0xEC, 0x48, 0x99, 0xFF);
            nImg.raycastTarget = false;
            needleRt.localRotation = Quaternion.Euler(0f, 0f, 90f);

            Image hub = CreateImg(gaugeRoot.transform, "NeedleHub", Vector2.zero, new Vector2(14f, 14f), circleSprite, new Color32(0xEC, 0x48, 0x99, 0xFF));
            SetBottomCenter(hub.GetComponent<RectTransform>(), new Vector2(0f, 3f));

            speedValueText = CreateTxt(gaugeRoot.transform, "SpeedNum", "0", 26f, new Color32(0x2A, 0x14, 0x38, 0xFF), new Vector2(0f, 44f), new Vector2(88f, 30f), font);
            speedValueText.alignment = TextAlignmentOptions.Center;

            TMP_Text unitTxt = CreateTxt(gaugeRoot.transform, "UnitTxt", "KM/H", 8.5f, new Color32(0x83, 0x4E, 0x67, 0xFF), new Vector2(0f, 26f), new Vector2(60f, 14f), font);
            unitTxt.alignment = TextAlignmentOptions.Center;

            gearBadgeBg = CreateImg(gaugeRoot.transform, "GearBadge", new Vector2(46f, 20f), new Vector2(24f, 20f), StickerAssetFactory.GetPill(), new Color32(0x10, 0xB9, 0x81, 0xFF));
            gearBadgeBg.type = Image.Type.Sliced;
            gearBadgeText = CreateTxt(gearBadgeBg.transform, "GearTxt", "D", 12f, Color.white, Vector2.zero, new Vector2(24f, 20f), font);
            gearBadgeText.alignment = TextAlignmentOptions.Center;

            Image limImg = CreateImg(gaugeRoot.transform, "LimitBadge", new Vector2(0f, 114f), new Vector2(58f, 18f), StickerAssetFactory.GetPill(), new Color32(0xEF, 0x44, 0x44, 0xFF));
            limImg.type = Image.Type.Sliced;
            TMP_Text limTxt = CreateTxt(limImg.transform, "Txt", "LIMIT!", 9.5f, Color.white, Vector2.zero, new Vector2(56f, 16f), font);
            limTxt.alignment = TextAlignmentOptions.Center;
            limitBadgeGo = limImg.gameObject;
            limitBadgeGo.SetActive(false);

            CreateIndicatorDot(gaugeRoot.transform, "LeftIndicatorDot", new Vector2(-96f, 24f), "◀", font, out leftDotHalo, out leftDotBg, out leftDotGlyph);
            CreateIndicatorDot(gaugeRoot.transform, "RightIndicatorDot", new Vector2(96f, 24f), "▶", font, out rightDotHalo, out rightDotBg, out rightDotGlyph);
        }

        private static void CreateIndicatorDot(Transform parent, string name, Vector2 pos, string glyph, TMP_FontAsset font, out Image halo, out Image dotBg, out TMP_Text glyphTxt)
        {
            halo = CreateImg(parent, name + "_Halo", pos, new Vector2(36f, 36f), circleSprite, new Color(0.13f, 0.77f, 0.37f, 0.35f));
            halo.enabled = false;

            dotBg = CreateImg(parent, name, pos, new Vector2(26f, 26f), circleSprite, new Color32(0xFF, 0xE4, 0xEC, 0xFF));
            glyphTxt = CreateTxt(dotBg.transform, "Glyph", glyph, 13f, new Color32(0x83, 0x4E, 0x67, 0xFF), Vector2.zero, new Vector2(24f, 24f), font);
            glyphTxt.alignment = TextAlignmentOptions.Center;
        }

        private static void SetBottomCenter(RectTransform rt, Vector2 pos)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
        }

        private static Image CreateImg(Transform parent, string name, Vector2 pos, Vector2 size, Sprite sprite, Color col)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateTxt(Transform parent, string name, string text, float size, Color col, Vector2 pos, Vector2 sizeDelta, TMP_FontAsset font)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            if (parent.name == "SemicircularGaugeRoot")
            {
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
            }
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            TMP_Text tmp = go.GetComponent<TMP_Text>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = col;
            tmp.raycastTarget = false;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static void EnsureSprites()
        {
            if (semiBgSprite != null && semiArcSprite != null && circleSprite != null) return;

            const int w = 256;
            const int h = 128;
            Texture2D bgTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            bgTex.wrapMode = TextureWrapMode.Clamp;
            Color[] bgPx = new Color[w * h];

            Texture2D arcTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            arcTex.wrapMode = TextureWrapMode.Clamp;
            Color[] arcPx = new Color[w * h];

            float cx = (w - 1) * 0.5f;
            float maxR = h - 2f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float normR = dist / maxR;

                    float bgAlpha = Mathf.Clamp01((maxR - dist) * 0.8f);
                    bgPx[y * w + x] = new Color(1f, 1f, 1f, bgAlpha);

                    float arcAlpha = (normR >= 0.78f && normR <= 0.96f)
                        ? Mathf.Clamp01(Mathf.Min((normR - 0.78f) * 24f, (0.96f - normR) * 24f))
                        : 0f;
                    arcPx[y * w + x] = new Color(1f, 1f, 1f, arcAlpha);
                }
            }
            bgTex.SetPixels(bgPx);
            bgTex.Apply();
            semiBgSprite = Sprite.Create(bgTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);

            arcTex.SetPixels(arcPx);
            arcTex.Apply();
            semiArcSprite = Sprite.Create(arcTex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 100f);

            circleSprite = StickerAssetFactory.GetCircle();
        }
    }
}
