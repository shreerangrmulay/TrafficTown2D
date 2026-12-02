using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TrafficTown2D.UI;

namespace TrafficTown2D.Core
{
    public enum VirtualButtonKind
    {
        Left,
        Right,
        Up,
        Down,
        Gas,
        BrakeSpace,
        LookQ,
        LookE,
        HazardH,
        RestartR,
        ExitF
    }

    /// <summary>
    /// Pointer-down/up handler for zero-lag virtual touch controls.
    /// Automatically clears held state on disable so modals/pause never leave stuck pedals.
    /// </summary>
    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public VirtualButtonKind kind;
        public Image backgroundImage;
        public float idleAlpha = 0.65f;
        public float pressedAlpha = 0.95f;

        private bool isHeld;

        public void OnPointerDown(PointerEventData eventData)
        {
            isHeld = true;
            SetPressedState(true);
            ApplyKindState(true, triggerDown: true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (isHeld) Release();
        }

        private void OnDisable()
        {
            if (isHeld) Release();
        }

        private void Release()
        {
            isHeld = false;
            SetPressedState(false);
            ApplyKindState(false, triggerDown: false);
        }

        private void SetPressedState(bool pressed)
        {
            if (backgroundImage == null) return;
            Color c = backgroundImage.color;
            c.a = pressed ? pressedAlpha : idleAlpha;
            backgroundImage.color = c;
            transform.localScale = pressed ? new Vector3(0.93f, 0.93f, 1f) : Vector3.one;
        }

        private void ApplyKindState(bool held, bool triggerDown)
        {
            switch (kind)
            {
                case VirtualButtonKind.Left: GameInputHelper.VirtualLeftHeld = held; break;
                case VirtualButtonKind.Right: GameInputHelper.VirtualRightHeld = held; break;
                case VirtualButtonKind.Up: GameInputHelper.VirtualUpHeld = held; break;
                case VirtualButtonKind.Down: GameInputHelper.VirtualDownHeld = held; break;
                case VirtualButtonKind.Gas: GameInputHelper.VirtualGasHeld = held; break;
                case VirtualButtonKind.BrakeSpace:
                    GameInputHelper.VirtualBrakeHeld = held;
                    if (triggerDown) GameInputHelper.TriggerSpaceDown();
                    break;
                case VirtualButtonKind.LookQ:
                    if (triggerDown) GameInputHelper.TriggerQDown();
                    break;
                case VirtualButtonKind.LookE:
                    if (triggerDown) GameInputHelper.TriggerEDown();
                    break;
                case VirtualButtonKind.HazardH:
                    if (triggerDown) GameInputHelper.TriggerHDown();
                    break;
                case VirtualButtonKind.RestartR:
                    if (triggerDown) GameInputHelper.TriggerRDown();
                    break;
                case VirtualButtonKind.ExitF:
                    if (triggerDown) GameInputHelper.TriggerFDown();
                    break;
            }
        }
    }

    /// <summary>
    /// Persistent overlay displaying responsive, non-intrusive on-screen touch controls
    /// on mobile platforms, touch-enabled WebGL browsers, narrow screens, or via the corner Editor toggle.
    /// </summary>
    public class MobileTouchControlsManager : MonoBehaviour
    {
        public static MobileTouchControlsManager Instance { get; private set; }

        private Canvas overlayCanvas;
        private GameObject controlsRoot;
        private GameObject toggleButtonRoot;
        private TMP_Text toggleLabel;
        private GameObject restartBtnGo;
        private GameObject exitBtnGo;
        private GameObject hazardBtnGo;

        private bool touchEnabled;
        private string activeSceneName = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("MobileTouchControlsManager");
            go.AddComponent<MobileTouchControlsManager>();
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

            touchEnabled = ShouldEnableTouchByDefault();
            BuildOverlayHierarchy();

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private static bool ShouldEnableTouchByDefault()
        {
            if (Application.isMobilePlatform) return true;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Input.touchSupported || Screen.width <= 1024) return true;
#endif
            return Input.touchSupported && Screen.width <= 1024;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            activeSceneName = scene.name ?? "";
            GameInputHelper.ResetAllVirtualInputs();
            RefreshVisibility();
        }

        private void Update()
        {
            RefreshVisibility();
        }

        public void ToggleTouchOverlay()
        {
            touchEnabled = !touchEnabled;
            if (!touchEnabled) GameInputHelper.ResetAllVirtualInputs();
            RefreshVisibility();
        }

        private bool IsGameplayLevelScene()
        {
            if (string.IsNullOrEmpty(activeSceneName)) return false;
            return activeSceneName.StartsWith("Level");
        }

        private void RefreshVisibility()
        {
            if (controlsRoot == null || toggleButtonRoot == null) return;

            bool isLevel = IsGameplayLevelScene();
            bool showToggle = isLevel && (Application.isEditor || Application.isMobilePlatform || Input.touchSupported || Screen.width <= 1024);
            toggleButtonRoot.SetActive(showToggle);

            if (toggleLabel != null)
            {
                toggleLabel.text = touchEnabled ? "TOUCH: ON" : "TOUCH: OFF";
            }

            bool unpausedPlay = Time.timeScale > 0.01f
                && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing || GameManager.Instance.CurrentState == GameState.MainMenu);

            bool shouldShowPad = isLevel && touchEnabled && unpausedPlay;
            if (controlsRoot.activeSelf != shouldShowPad)
            {
                controlsRoot.SetActive(shouldShowPad);
                if (!shouldShowPad) GameInputHelper.ResetAllVirtualInputs();
            }

            if (shouldShowPad)
            {
                bool isLevel10 = activeSceneName == "Level10";
                bool isLevel4 = activeSceneName == "Level4";
                bool isLevel6 = activeSceneName == "Level6";
                if (restartBtnGo != null) restartBtnGo.SetActive(isLevel10);
                if (exitBtnGo != null) exitBtnGo.SetActive(isLevel10 || isLevel4);
                if (hazardBtnGo != null) hazardBtnGo.SetActive(isLevel6 || isLevel4 || activeSceneName.StartsWith("Level"));
            }
        }

        private void BuildOverlayHierarchy()
        {
            overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 150;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();

            controlsRoot = new GameObject("TouchControlsRoot", typeof(RectTransform));
            controlsRoot.transform.SetParent(transform, false);
            RectTransform rootRt = controlsRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Corner Touch Toggle Pill (top-left safe margin above Mission Card)
            toggleButtonRoot = new GameObject("TouchToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            toggleButtonRoot.transform.SetParent(transform, false);
            RectTransform tRt = toggleButtonRoot.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(0f, 1f);
            tRt.pivot = new Vector2(0f, 1f);
            tRt.anchoredPosition = new Vector2(25f, -3f);
            tRt.sizeDelta = new Vector2(96f, 20f);
            Image tImg = toggleButtonRoot.GetComponent<Image>();
            tImg.sprite = StickerAssetFactory.GetPill();
            tImg.type = Image.Type.Sliced;
            tImg.color = new Color(0.09f, 0.09f, 0.09f, 0.62f);

            Button tBtn = toggleButtonRoot.GetComponent<Button>();
            Navigation nav = tBtn.navigation;
            nav.mode = Navigation.Mode.None;
            tBtn.navigation = nav;
            tBtn.onClick.AddListener(ToggleTouchOverlay);

            toggleLabel = CreateBtnText(toggleButtonRoot.transform, "TOUCH: OFF", 10f);

            // 1. Bottom-Left Steering / Movement Cluster (above Speedo/Controls card)
            BuildLeftCluster();

            // 2. Bottom-Right Pedals & Contextual Actions
            BuildRightCluster();
        }

        private void BuildLeftCluster()
        {
            GameObject cluster = new GameObject("BottomLeftCluster", typeof(RectTransform));
            cluster.transform.SetParent(controlsRoot.transform, false);
            RectTransform rt = cluster.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(28f, 154f);
            rt.sizeDelta = new Vector2(236f, 220f);

            Color dpadCol = new Color(0.10f, 0.13f, 0.17f, 0.65f);
            CreateTouchButton(cluster.transform, "BtnLeft", "<", 28f, new Vector2(0f, 70f), new Vector2(74f, 74f), dpadCol, VirtualButtonKind.Left);
            CreateTouchButton(cluster.transform, "BtnRight", ">", 28f, new Vector2(152f, 70f), new Vector2(74f, 74f), dpadCol, VirtualButtonKind.Right);
            CreateTouchButton(cluster.transform, "BtnUp", "^", 28f, new Vector2(76f, 140f), new Vector2(74f, 70f), dpadCol, VirtualButtonKind.Up);
            CreateTouchButton(cluster.transform, "BtnDown", "v", 24f, new Vector2(76f, 2f), new Vector2(74f, 70f), dpadCol, VirtualButtonKind.Down);
        }

        private void BuildRightCluster()
        {
            GameObject cluster = new GameObject("BottomRightCluster", typeof(RectTransform));
            cluster.transform.SetParent(controlsRoot.transform, false);
            RectTransform rt = cluster.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-24f, 24f);
            rt.sizeDelta = new Vector2(460f, 340f);

            // Pedals positioned cleanly to the left of the Bottom-Right Minimap (width 220)
            Color gasCol = new Color(0.11f, 0.62f, 0.28f, 0.65f);
            Color brakeCol = new Color(0.80f, 0.18f, 0.18f, 0.65f);
            CreateTouchButton(cluster.transform, "BtnGas", "GAS", 18f, new Vector2(-240f, 8f), new Vector2(96f, 114f), gasCol, VirtualButtonKind.Gas, isRightAnchored: true);
            CreateTouchButton(cluster.transform, "BtnBrake", "BRAKE /\nCROSS", 13.5f, new Vector2(-348f, 8f), new Vector2(96f, 96f), brakeCol, VirtualButtonKind.BrakeSpace, isRightAnchored: true);

            // Semi-transparent contextual buttons cleanly above minimap / pedals
            Color actionCol = new Color(0.14f, 0.24f, 0.42f, 0.65f);
            Color warnCol = new Color(0.78f, 0.48f, 0.08f, 0.65f);
            Color emergCol = new Color(0.75f, 0.15f, 0.15f, 0.65f);

            CreateTouchButton(cluster.transform, "BtnLookQ", "LOOK L\n(Q)", 12f, new Vector2(-116f, 182f), new Vector2(96f, 54f), actionCol, VirtualButtonKind.LookQ, isRightAnchored: true);
            CreateTouchButton(cluster.transform, "BtnLookE", "LOOK R\n(E)", 12f, new Vector2(-8f, 182f), new Vector2(96f, 54f), actionCol, VirtualButtonKind.LookE, isRightAnchored: true);
            hazardBtnGo = CreateTouchButton(cluster.transform, "BtnHazardH", "HAZARD\n(H)", 11.5f, new Vector2(-224f, 182f), new Vector2(96f, 54f), warnCol, VirtualButtonKind.HazardH, isRightAnchored: true);

            restartBtnGo = CreateTouchButton(cluster.transform, "BtnRestartR", "RESTART\n(R)", 11.5f, new Vector2(-116f, 246f), new Vector2(102f, 52f), gasCol, VirtualButtonKind.RestartR, isRightAnchored: true);
            exitBtnGo = CreateTouchButton(cluster.transform, "BtnExitF", "EXIT\n(F)", 11.5f, new Vector2(-8f, 246f), new Vector2(96f, 52f), emergCol, VirtualButtonKind.ExitF, isRightAnchored: true);
        }

        private GameObject CreateTouchButton(
            Transform parent,
            string name,
            string label,
            float fontSize,
            Vector2 pos,
            Vector2 size,
            Color baseColor,
            VirtualButtonKind kind,
            bool isRightAnchored = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TouchHoldButton));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Vector2 anchor = isRightAnchored ? new Vector2(1f, 0f) : Vector2.zero;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = StickerAssetFactory.GetCard();
            img.type = Image.Type.Sliced;
            img.color = baseColor;
            img.raycastTarget = true;

            TouchHoldButton thb = go.GetComponent<TouchHoldButton>();
            thb.kind = kind;
            thb.backgroundImage = img;
            thb.idleAlpha = baseColor.a;

            CreateBtnText(go.transform, label, fontSize);
            return go;
        }

        private static TMP_Text CreateBtnText(Transform parent, string text, float fontSize)
        {
            GameObject tGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGo.transform.SetParent(parent, false);
            RectTransform tr = tGo.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(4f, 4f);
            tr.offsetMax = new Vector2(-4f, -4f);

            TMP_Text tmp = tGo.GetComponent<TMP_Text>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            TMP_FontAsset font = StickerHUDHelper.GetFont();
            if (font != null) tmp.font = font;
            return tmp;
        }
    }
}
