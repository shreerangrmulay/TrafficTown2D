using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.EnhancedTouch;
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
        ExitF,
        HornG,
        TowTruckC,
        LightsL
    }

    /// <summary>
    /// Multi-touch pointer-down/up handler for zero-lag virtual touch controls and custom pedal sprites.
    /// Automatically clears held state on disable so modals/pause never leave stuck pedals.
    /// </summary>
    public class TouchHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public VirtualButtonKind kind;
        public Image backgroundImage;
        public Sprite normalSprite;
        public Sprite pressedSprite;
        public float idleAlpha = 0.85f;
        public float pressedAlpha = 1f;

        private bool isHeld;
        private int activePointerId = int.MinValue;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isHeld && activePointerId != eventData.pointerId) return;
            activePointerId = eventData.pointerId;
            isHeld = true;
            SetPressedState(true);
            ApplyKindState(true, triggerDown: true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (isHeld && eventData.pointerId == activePointerId)
            {
                Release();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (isHeld && eventData.pointerId == activePointerId)
            {
                Release();
            }
        }

        private void OnDisable()
        {
            if (isHeld) Release();
        }

        private void Release()
        {
            isHeld = false;
            activePointerId = int.MinValue;
            SetPressedState(false);
            ApplyKindState(false, triggerDown: false);
        }

        private void SetPressedState(bool pressed)
        {
            if (backgroundImage != null)
            {
                if (pressed && pressedSprite != null) backgroundImage.sprite = pressedSprite;
                else if (!pressed && normalSprite != null) backgroundImage.sprite = normalSprite;

                Color c = backgroundImage.color;
                c.a = pressed ? pressedAlpha : idleAlpha;
                backgroundImage.color = c;
            }
            transform.localScale = pressed ? new Vector3(0.92f, 0.92f, 1f) : Vector3.one;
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
                case VirtualButtonKind.HornG:
                    if (triggerDown) GameInputHelper.TriggerGDown();
                    break;
                case VirtualButtonKind.TowTruckC:
                    if (triggerDown) GameInputHelper.TriggerCDown();
                    break;
                case VirtualButtonKind.LightsL:
                    if (triggerDown) GameInputHelper.TriggerLDown();
                    break;
            }
        }
    }

    /// <summary>
    /// Interactive multi-touch Steering Wheel control that maps horizontal drag to [-1, +1]
    /// steering, rotates up to +-135 degrees, and springs smoothly back to center on release.
    /// </summary>
    public class TouchSteeringWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform wheelVisual;
        private RectTransform hitRect;
        private Canvas parentCanvas;
        private bool isDragging;
        private int activePointerId = int.MinValue;
        private float currentSteer;

        private void Awake()
        {
            hitRect = GetComponent<RectTransform>();
            parentCanvas = GetComponentInParent<Canvas>();
            if (wheelVisual == null)
            {
                Transform child = transform.Find("WheelVisual");
                wheelVisual = child != null ? child.GetComponent<RectTransform>() : hitRect;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isDragging && activePointerId != eventData.pointerId) return;
            activePointerId = eventData.pointerId;
            isDragging = true;
            UpdateSteerFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || eventData.pointerId != activePointerId) return;
            UpdateSteerFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (isDragging && eventData.pointerId == activePointerId)
            {
                Release();
            }
        }

        private void OnDisable()
        {
            Release();
        }

        private void Update()
        {
            if (!isDragging && wheelVisual != null && Mathf.Abs(currentSteer) > 0.001f)
            {
                currentSteer = Mathf.MoveTowards(currentSteer, 0f, Time.unscaledDeltaTime * 6f);
                wheelVisual.localRotation = Quaternion.Euler(0f, 0f, -currentSteer * 135f);
            }
        }

        private void UpdateSteerFromPointer(PointerEventData eventData)
        {
            if (hitRect == null) return;
            if (parentCanvas == null) parentCanvas = GetComponentInParent<Canvas>();
            Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? (eventData.pressEventCamera != null ? eventData.pressEventCamera : parentCanvas.worldCamera)
                : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(hitRect, eventData.position, uiCam, out Vector2 local))
            {
                if (float.IsNaN(local.x) || float.IsNaN(local.y)) return;

                // Ensure center-relative offset even if hitRect pivot is ever non-centered
                float centerOffsetX = (0.5f - hitRect.pivot.x) * hitRect.rect.width;
                float localFromCenterX = local.x - centerOffsetX;
                float halfSpan = Mathf.Max(40f, hitRect.rect.width * 0.36f);
                float nextSteer = Mathf.Clamp(localFromCenterX / halfSpan, -1f, 1f);
                if (float.IsNaN(nextSteer)) return;

                currentSteer = nextSteer;
                GameInputHelper.VirtualSteerAxis = currentSteer;
                if (wheelVisual != null)
                {
                    wheelVisual.localRotation = Quaternion.Euler(0f, 0f, -currentSteer * 135f);
                }
            }
        }

        private void Release()
        {
            isDragging = false;
            activePointerId = int.MinValue;
            currentSteer = 0f;
            GameInputHelper.VirtualSteerAxis = 0f;
            if (wheelVisual != null)
            {
                wheelVisual.localRotation = Quaternion.identity;
            }
        }
    }

    /// <summary>
    /// Persistent overlay displaying responsive, non-intrusive on-screen touch controls
    /// on mobile platforms, touch-enabled WebGL browsers, narrow screens, or via the corner Editor toggle.
    /// Supports Dual HUD Control Modes (Direction Buttons / Steering Wheel) and Left/Right side swap.
    /// </summary>
    public class MobileTouchControlsManager : MonoBehaviour
    {
        public static MobileTouchControlsManager Instance { get; private set; }

        private Canvas overlayCanvas;
        private GameObject controlsRoot;
        private GameObject toggleButtonRoot;
        private TMP_Text toggleLabel;
        private RectTransform toggleRect;

        // Clusters: steeringClusterRt (Left/Right or Wheel) & actionClusterRt (Brake, Gas, Contextual Actions)
        private RectTransform steeringClusterRt;
        private RectTransform actionClusterRt;

        private GameObject leftBtnGo;
        private GameObject rightBtnGo;
        private GameObject wheelGo;
        private GameObject gasBtnGo;
        private GameObject brakeBtnGo;
        private GameObject walkUpBtnGo;
        private GameObject reverseGearBadgeGo;
        private GameObject lookQBtnGo;
        private GameObject lookEBtnGo;
        private GameObject restartBtnGo;
        private GameObject exitBtnGo;
        private GameObject hazardBtnGo;
        private GameObject lightsBtnGo;
        private GameObject hornBtnGo;
        private GameObject towTruckBtnGo;
        private HUDLayoutApplier layoutApplier;

        private Sprite gasNormalSprite;
        private Sprite gasPressedSprite;
        private Sprite brakeNormalSprite;
        private Sprite brakePressedSprite;
        private Sprite wheelSprite;

        private int lastLayoutScreenW = -1;
        private int lastLayoutScreenH = -1;
        private Rect lastLayoutSafeArea;
        private string lastLayoutScene = "";
        private HUDControlMode lastControlMode;
        private bool lastSwapSides;

        private bool touchEnabled;
        private string activeSceneName = "";

        private static bool IsAndroidTouchMode()
        {
#if UNITY_ANDROID
            return Application.isMobilePlatform || Application.platform == RuntimePlatform.Android;
#else
            return false;
#endif
        }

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

            EnforceAndroidLandscape();
            EnableMultiTouchIfSupported();
            LoadCustomSprites();
            touchEnabled = ShouldEnableTouchByDefault();
            BuildOverlayHierarchy();

            GameSettingsManager.SettingsChanged -= OnSettingsChanged;
            GameSettingsManager.SettingsChanged += OnSettingsChanged;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                GameSettingsManager.SettingsChanged -= OnSettingsChanged;
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void OnSettingsChanged()
        {
            lastLayoutScene = ""; // force immediate layout refresh
            RefreshVisibility();
        }

        private static void EnableMultiTouchIfSupported()
        {
            try
            {
                if (!EnhancedTouchSupport.enabled && (Application.isMobilePlatform || Input.touchSupported))
                {
                    EnhancedTouchSupport.Enable();
                }
            }
            catch { }
        }

        private static void EnforceAndroidLandscape()
        {
#if UNITY_ANDROID
            if (Application.isMobilePlatform || Application.platform == RuntimePlatform.Android)
            {
                Screen.autorotateToPortrait = false;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = true;
                Screen.autorotateToLandscapeRight = true;
                if (Screen.orientation == ScreenOrientation.Portrait || Screen.orientation == ScreenOrientation.PortraitUpsideDown)
                {
                    Screen.orientation = ScreenOrientation.LandscapeLeft;
                }
                Screen.orientation = ScreenOrientation.AutoRotation;
            }
#endif
        }

        private void LoadCustomSprites()
        {
            gasNormalSprite = RuntimeSpriteLoader.LoadSprite("Assets/Sprites/UI/AcceleratorPedal.png");
            gasPressedSprite = RuntimeSpriteLoader.LoadSprite("Assets/Sprites/UI/AcceleratorPedalPressed.png") ?? gasNormalSprite;
            brakeNormalSprite = RuntimeSpriteLoader.LoadSprite("Assets/Sprites/UI/BrakePedal.png");
            brakePressedSprite = RuntimeSpriteLoader.LoadSprite("Assets/Sprites/UI/BrakePedalPressed.png") ?? brakeNormalSprite;
            wheelSprite = RuntimeSpriteLoader.LoadSprite("Assets/Sprites/UI/SteeringWheel.png");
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
            lastLayoutScene = "";
            cachedBikeCtrl = null;
            cachedHelmetCtrl = null;
            GameInputHelper.ResetAllVirtualInputs();
            GameInputHelper.ClearActiveVehicleTelemetry();
            RefreshVisibility();
        }

        private void Update()
        {
            RefreshVisibility();
            if (reverseGearBadgeGo != null)
            {
                bool showRev = GameInputHelper.ActiveVehicleInReverse && activeSceneName != "Level1" && activeSceneName != "Level2" && activeSceneName != "Level5";
                if (reverseGearBadgeGo.activeSelf != showRev)
                {
                    reverseGearBadgeGo.SetActive(showRev);
                }
            }

            if (activeSceneName == "Level11" || activeSceneName == "Level12" || activeSceneName == "Level13" || activeSceneName == "Level14")
            {
                UpdateBikeButtonHighlights();
            }
        }

        private TrafficTown2D.Level11.BikeController cachedBikeCtrl;
        private TrafficTown2D.Level11.BikeHelmetController cachedHelmetCtrl;

        private void UpdateBikeButtonHighlights()
        {
            if (cachedBikeCtrl == null) cachedBikeCtrl = UnityEngine.Object.FindAnyObjectByType<TrafficTown2D.Level11.BikeController>();
            if (cachedHelmetCtrl == null) cachedHelmetCtrl = UnityEngine.Object.FindAnyObjectByType<TrafficTown2D.Level11.BikeHelmetController>();

            if (hazardBtnGo != null && hazardBtnGo.activeSelf && cachedHelmetCtrl != null)
            {
                bool on = cachedHelmetCtrl.RiderHelmetEquipped;
                StyleBikeTouchPill(hazardBtnGo, on ? ThemeColors.LightMint : ThemeColors.LightCardCream, on ? ThemeColors.Emerald : ThemeColors.MenuRoseOutline, on ? ThemeColors.LightTextPositive : ThemeColors.LightTextInk, on ? "HELMET\nON" : "HELMET\n(H)");
            }

            if (cachedBikeCtrl != null)
            {
                bool leftOn = cachedBikeCtrl.LeftSignalActive;
                bool rightOn = cachedBikeCtrl.RightSignalActive;
                if (lookQBtnGo != null && lookQBtnGo.activeSelf)
                {
                    StyleBikeTouchPill(lookQBtnGo, leftOn ? ThemeColors.LightButter : ThemeColors.LightCardCream, leftOn ? ThemeColors.Amber : ThemeColors.MenuRoseOutline, leftOn ? ThemeColors.LightTextWarning : ThemeColors.LightTextInk, "LEFT\n(Q)");
                }
                if (lookEBtnGo != null && lookEBtnGo.activeSelf)
                {
                    StyleBikeTouchPill(lookEBtnGo, rightOn ? ThemeColors.LightButter : ThemeColors.LightCardCream, rightOn ? ThemeColors.Amber : ThemeColors.MenuRoseOutline, rightOn ? ThemeColors.LightTextWarning : ThemeColors.LightTextInk, "RIGHT\n(E)");
                }
            }
        }

        private static void StyleBikeTouchPill(GameObject go, Color bgCol, Color outlineCol, Color textCol, string text)
        {
            if (go == null) return;
            Image img = go.GetComponent<Image>();
            if (img != null) img.color = bgCol;
            StickerAssetFactory.ApplyCardOutline(go, outlineCol);
            TMP_Text lbl = go.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                if (lbl.text != text) lbl.text = text;
                lbl.color = textCol;
            }
        }

        public void ToggleTouchOverlay()
        {
            touchEnabled = !touchEnabled;
            lastLayoutScene = "";
            if (!touchEnabled) GameInputHelper.ResetAllVirtualInputs();
            RefreshVisibility();
        }

        public void RefreshCustomLayout()
        {
            lastLayoutScene = "";
            if (controlsRoot != null && controlsRoot.activeInHierarchy)
            {
                ApplyResponsiveLayout();
            }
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

            LevelIntroController intro = UnityEngine.Object.FindAnyObjectByType<LevelIntroController>(FindObjectsInactive.Exclude);
            bool introShowing = intro != null && intro.IsShowing;
            if (!introShowing && activeSceneName == "Level10")
            {
                GameObject htp = GameObject.Find("Level10HowToPlayModal");
                if (htp != null && htp.activeInHierarchy) introShowing = true;
            }

            bool unpausedPlay = !introShowing && Time.timeScale > 0.01f
                && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing || GameManager.Instance.CurrentState == GameState.MainMenu);

            bool shouldShowPad = isLevel && touchEnabled && unpausedPlay;
            if (controlsRoot.activeSelf != shouldShowPad)
            {
                controlsRoot.SetActive(shouldShowPad);
                lastLayoutScene = "";
                if (!shouldShowPad) GameInputHelper.ResetAllVirtualInputs();
            }

            if (shouldShowPad)
            {
                ApplyResponsiveLayout();
            }
        }

        private void ApplyResponsiveLayout()
        {
            Rect safe = Screen.safeArea;
            HUDControlMode mode = GameSettingsManager.ControlMode;
            bool swapped = GameSettingsManager.SwapControlSides;

            if (lastLayoutScene == activeSceneName
                && lastLayoutScreenW == Screen.width
                && lastLayoutScreenH == Screen.height
                && lastLayoutSafeArea == safe
                && lastControlMode == mode
                && lastSwapSides == swapped)
            {
                return;
            }

            lastLayoutScene = activeSceneName;
            lastLayoutScreenW = Screen.width;
            lastLayoutScreenH = Screen.height;
            lastLayoutSafeArea = safe;
            lastControlMode = mode;
            lastSwapSides = swapped;

            Rect canvasRect = overlayCanvas != null ? overlayCanvas.GetComponent<RectTransform>().rect : new Rect(0f, 0f, 1920f, 1080f);
            float scaleX = Screen.width > 0 && canvasRect.width > 0f ? canvasRect.width / Screen.width : 1f;
            float scaleY = Screen.height > 0 && canvasRect.height > 0f ? canvasRect.height / Screen.height : 1f;

            float safeLeft = Mathf.Max(0f, safe.xMin * scaleX);
            float safeRight = Mathf.Max(0f, (Screen.width - safe.xMax) * scaleX);
            float safeBottom = Mathf.Max(0f, safe.yMin * scaleY);
            float safeTop = Mathf.Max(0f, (Screen.height - safe.yMax) * scaleY);

            if (toggleRect != null)
            {
                toggleRect.anchoredPosition = new Vector2(25f + safeLeft, -3f - safeTop);
            }

            bool isLevel1 = activeSceneName == "Level1";
            bool isLevel2 = activeSceneName == "Level2";
            bool isLevel3 = activeSceneName == "Level3";
            bool isLevel4 = activeSceneName == "Level4";
            bool isLevel5 = activeSceneName == "Level5";
            bool isLevel6 = activeSceneName == "Level6";
            bool isLevel7 = activeSceneName == "Level7";
            bool isLevel8 = activeSceneName == "Level8";
            bool isLevel9 = activeSceneName == "Level9";
            bool isLevel10 = activeSceneName == "Level10";
            bool isBikeLevel = activeSceneName == "Level11" || activeSceneName == "Level12" || activeSceneName == "Level13" || activeSceneName == "Level14";
            bool isLevel14 = activeSceneName == "Level14";
            bool isWalkingLevel = isLevel1 || isLevel2;

            bool androidOrWideTouch = IsAndroidTouchMode() || touchEnabled;
            float bottomY = 20f + safeBottom;

            // Right-edge clearance so touch controls never overlap Minimap / DistractionCard / TrafficControlPanel / Bike Buttons
            float rightClearX = 24f;
            if (isLevel5) rightClearX = 256f;
            else if (isLevel7) rightClearX = 284f;
            else if (isBikeLevel) rightClearX = 24f;
            else if (isLevel10) rightClearX = 224f;
            else if (isLevel3 || isLevel4) rightClearX = 224f;
            else if (isLevel6) rightClearX = 178f;

            // Mirror cluster anchors if SwapControlSides == true
            if (steeringClusterRt != null)
            {
                steeringClusterRt.gameObject.SetActive(!isLevel5);
                if (!isLevel5)
                {
                    if (!swapped)
                    {
                        steeringClusterRt.anchorMin = Vector2.zero;
                        steeringClusterRt.anchorMax = Vector2.zero;
                        steeringClusterRt.pivot = Vector2.zero;
                        steeringClusterRt.anchoredPosition = new Vector2(24f + safeLeft, bottomY);
                    }
                    else
                    {
                        steeringClusterRt.anchorMin = new Vector2(1f, 0f);
                        steeringClusterRt.anchorMax = new Vector2(1f, 0f);
                        steeringClusterRt.pivot = new Vector2(1f, 0f);
                        steeringClusterRt.anchoredPosition = new Vector2(-rightClearX - safeRight, bottomY);
                    }

                    bool useWheel = mode == HUDControlMode.SteeringWheel;
                    if (leftBtnGo != null) leftBtnGo.SetActive(!useWheel);
                    if (rightBtnGo != null) rightBtnGo.SetActive(!useWheel);
                    if (wheelGo != null) wheelGo.SetActive(useWheel);

                    if (!useWheel)
                    {
                        steeringClusterRt.sizeDelta = new Vector2(226f, 108f);
                        SetChildAnchor(leftBtnGo, Vector2.zero);
                        SetChildAnchor(rightBtnGo, Vector2.zero);
                        SetTouchButtonRect(leftBtnGo, new Vector2(0f, 0f), new Vector2(104f, 104f), 36f);
                        SetTouchButtonRect(rightBtnGo, new Vector2(122f, 0f), new Vector2(104f, 104f), 36f);
                    }
                    else
                    {
                        steeringClusterRt.sizeDelta = new Vector2(204f, 204f);
                        SetChildAnchor(wheelGo, Vector2.zero);
                        SetTouchButtonRect(wheelGo, Vector2.zero, new Vector2(204f, 204f));
                    }
                }
            }

            if (actionClusterRt != null)
            {
                if (!swapped || isLevel5)
                {
                    actionClusterRt.anchorMin = new Vector2(1f, 0f);
                    actionClusterRt.anchorMax = new Vector2(1f, 0f);
                    actionClusterRt.pivot = new Vector2(1f, 0f);
                    actionClusterRt.anchoredPosition = new Vector2(-rightClearX - safeRight, bottomY);
                }
                else
                {
                    actionClusterRt.anchorMin = Vector2.zero;
                    actionClusterRt.anchorMax = Vector2.zero;
                    actionClusterRt.pivot = Vector2.zero;
                    actionClusterRt.anchoredPosition = new Vector2(24f + safeLeft, bottomY);
                }
            }

            // Direction sign (+1 left-anchored, -1 right-anchored) so pedals & contextual rows mirror cleanly
            float dir = (!swapped || isLevel5) ? -1f : 1f;
            Vector2 childAnchor = (!swapped || isLevel5) ? new Vector2(1f, 0f) : Vector2.zero;

            if (towTruckBtnGo != null)
            {
                towTruckBtnGo.SetActive(isLevel5);
                if (isLevel5)
                {
                    SetChildAnchor(towTruckBtnGo, childAnchor);
                    // Dock cleanly to the left of the bottom-right TrafficControlPanel (252px wide) so it never overlaps PED CROSSING [P]
                    SetTouchButtonRect(towTruckBtnGo, new Vector2(-264f, 0f), new Vector2(168f, 58f), 14f);
                }
            }

            // Pedals: Brake on inner-left, taller Accelerator (Gas) on outer-right (or mirrored when swapped)
            if (gasBtnGo != null)
            {
                bool showGas = !isLevel5 && !isWalkingLevel;
                gasBtnGo.SetActive(showGas);
                if (showGas)
                {
                    SetChildAnchor(gasBtnGo, childAnchor);
                    float gx = dir < 0f ? 0f : 136f;
                    SetTouchButtonRect(gasBtnGo, new Vector2(gx, 0f), new Vector2(116f, 146f), 18f);
                    SetTouchButtonLabel(gasBtnGo, gasNormalSprite != null ? "" : "GAS");
                }
            }

            if (brakeBtnGo != null)
            {
                bool showBrake = !isLevel5 && !isWalkingLevel;
                brakeBtnGo.SetActive(showBrake);
                if (showBrake)
                {
                    SetChildAnchor(brakeBtnGo, childAnchor);
                    float bx = dir < 0f ? -130f : 0f;
                    SetTouchButtonRect(brakeBtnGo, new Vector2(bx, 0f), new Vector2(122f, 122f), 14f);
                    SetTouchButtonLabel(brakeBtnGo, brakeNormalSprite != null ? "" : "BRAKE\nREV");
                }
            }

            if (walkUpBtnGo != null)
            {
                walkUpBtnGo.SetActive(isWalkingLevel);
                if (isWalkingLevel)
                {
                    SetChildAnchor(walkUpBtnGo, childAnchor);
                    SetTouchButtonRect(walkUpBtnGo, Vector2.zero, new Vector2(104f, 104f), 40f);
                    SetTouchButtonLabel(walkUpBtnGo, "↑");
                }
            }

            // Contextual row above pedals (y = 158f) & upper row (y = 228f)
            bool showLookQE = isLevel2 || isLevel8 || isLevel9 || isLevel10 || isBikeLevel;
            if (lookQBtnGo != null)
            {
                lookQBtnGo.SetActive(showLookQE);
                if (showLookQE)
                {
                    SetChildAnchor(lookQBtnGo, childAnchor);
                    float qx = dir < 0f ? -124f : 0f;
                    SetTouchButtonRect(lookQBtnGo, new Vector2(qx, 158f), new Vector2(112f, 58f), 14f);
                    SetTouchButtonLabel(lookQBtnGo, (isLevel8 || isLevel9 || isBikeLevel) ? "LEFT\n(Q)" : "LOOK L\n(Q)");
                }
            }

            if (lookEBtnGo != null)
            {
                lookEBtnGo.SetActive(showLookQE);
                if (showLookQE)
                {
                    SetChildAnchor(lookEBtnGo, childAnchor);
                    float ex = dir < 0f ? 0f : 124f;
                    SetTouchButtonRect(lookEBtnGo, new Vector2(ex, 158f), new Vector2(112f, 58f), 14f);
                    SetTouchButtonLabel(lookEBtnGo, (isLevel8 || isLevel9 || isBikeLevel) ? "RIGHT\n(E)" : "LOOK R\n(E)");
                }
            }

            if (lightsBtnGo != null)
            {
                lightsBtnGo.SetActive(isLevel4);
                if (isLevel4)
                {
                    SetChildAnchor(lightsBtnGo, childAnchor);
                    SetTouchButtonRect(lightsBtnGo, new Vector2(0f, 158f), new Vector2(112f, 58f), 14f);
                    SetTouchButtonLabel(lightsBtnGo, "LIGHTS\n(L)");
                }
            }

            bool showHazardOrLights = isLevel4 || isLevel6 || isLevel8 || isLevel9 || isBikeLevel;
            if (hazardBtnGo != null)
            {
                hazardBtnGo.SetActive(showHazardOrLights);
                if (showHazardOrLights)
                {
                    SetChildAnchor(hazardBtnGo, childAnchor);
                    float hx = isLevel4 ? (dir < 0f ? -124f : 124f) : (isLevel6 ? 0f : (dir < 0f ? -248f : 248f));
                    SetTouchButtonRect(hazardBtnGo, new Vector2(hx, 158f), new Vector2(112f, 58f), 14f);
                    SetTouchButtonLabel(hazardBtnGo, isBikeLevel ? "HELMET\n(H)" : "HAZARD\n(H)");
                }
            }

            if (restartBtnGo != null)
            {
                restartBtnGo.SetActive(isLevel10);
                if (isLevel10)
                {
                    SetChildAnchor(restartBtnGo, childAnchor);
                    float rx = dir < 0f ? -124f : 0f;
                    SetTouchButtonRect(restartBtnGo, new Vector2(rx, 228f), new Vector2(112f, 58f), 14f);
                }
            }

            if (exitBtnGo != null)
            {
                bool showExitF = isLevel4 || isLevel10;
                exitBtnGo.SetActive(showExitF);
                if (showExitF)
                {
                    SetChildAnchor(exitBtnGo, childAnchor);
                    Vector2 fPos = isLevel4
                        ? new Vector2(dir < 0f ? -124f : 124f, 158f)
                        : new Vector2(dir < 0f ? 0f : 124f, 228f);
                    SetTouchButtonRect(exitBtnGo, fPos, new Vector2(112f, 58f), 14f);
                    SetTouchButtonLabel(exitBtnGo, isLevel4 ? "BEAM\n(F)" : "EXIT\n(F)");
                }
            }

            if (hornBtnGo != null)
            {
                hornBtnGo.SetActive(isLevel14);
                if (isLevel14)
                {
                    SetChildAnchor(hornBtnGo, childAnchor);
                    float gx = dir < 0f ? 0f : 248f;
                    SetTouchButtonRect(hornBtnGo, new Vector2(gx, 228f), new Vector2(112f, 58f), 14f);
                    StyleBikeTouchPill(hornBtnGo, ThemeColors.LightCardCream, ThemeColors.MenuRoseOutline, ThemeColors.LightTextInk, "HORN\n(G)");
                }
            }

            if (layoutApplier != null)
            {
                layoutApplier.RegisterControl(HUDControlId.HazardLights, isLevel4 ? lightsBtnGo : hazardBtnGo);
                layoutApplier.ApplySavedLayout();
            }

            // Lift bottom-left Speedometer stack cleanly above left touch controls so they never overlap
            if (androidOrWideTouch && !isLevel5)
            {
                float leftControlHeight = !swapped
                    ? (mode == HUDControlMode.SteeringWheel ? 204f : 104f)
                    : 158f;
                float minSpeedoY = bottomY + leftControlHeight + 18f;
                RepositionSpeedometersAboveTouchControls(minSpeedoY);
            }
        }

        private static void RepositionSpeedometersAboveTouchControls(float minSpeedoY)
        {
            Canvas[] canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int c = 0; c < canvases.Length; c++)
            {
                Canvas cv = canvases[c];
                if (cv == null || cv.GetComponent<MobileTouchControlsManager>() != null) continue;
                Transform tr = cv.transform;

                string[] legacySpeedoNames = { "Speedo", "StickerSpeedometerCard", "SpeedoCard", "Speedo_Shadow", "BikeSpeedoCard", "BikeSpeedoShadow", "SpeedometerCard" };
                for (int i = 0; i < legacySpeedoNames.Length; i++)
                {
                    Transform leg = tr.Find(legacySpeedoNames[i]);
                    if (leg != null && leg.gameObject.activeSelf) leg.gameObject.SetActive(false);
                }

                LiftIfBelow(tr.Find("BikeLimitSign"), minSpeedoY + 12f);
                LiftIfBelow(tr.Find("StickerNightStatusCard"), minSpeedoY + 90f);
                LiftIfBelow(tr.Find("GearPill"), minSpeedoY + 82f);
                LiftIfBelow(tr.Find("WarningAboveSpeedo"), minSpeedoY + 112f);
            }
        }

        private static void LiftIfBelow(Transform t, float targetY)
        {
            if (t is RectTransform rt && rt.anchorMin.y < 0.1f && rt.anchorMax.y < 0.1f)
            {
                if (rt.anchoredPosition.y < targetY)
                {
                    rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, targetY);
                }
            }
        }

        private static void SetChildAnchor(GameObject go, Vector2 anchor)
        {
            if (go != null && go.transform is RectTransform rt)
            {
                rt.anchorMin = anchor;
                rt.anchorMax = anchor;
                rt.pivot = anchor;
            }
        }

        private static void SetTouchButtonRect(GameObject go, Vector2 anchoredPos, Vector2 sizeDelta, float fontSize = -1f)
        {
            if (go != null && go.transform is RectTransform rt)
            {
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = sizeDelta;
            }
            if (fontSize > 0f && go != null)
            {
                TMP_Text lbl = go.GetComponentInChildren<TMP_Text>(true);
                if (lbl != null) lbl.fontSize = fontSize;
            }
        }

        private static void SetTouchButtonLabel(GameObject go, string text)
        {
            TMP_Text lbl = go != null ? go.GetComponentInChildren<TMP_Text>(true) : null;
            if (lbl != null) lbl.text = text;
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

            // Corner Touch Toggle Pill
            toggleButtonRoot = new GameObject("TouchToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            toggleButtonRoot.transform.SetParent(transform, false);
            RectTransform tRt = toggleButtonRoot.GetComponent<RectTransform>();
            toggleRect = tRt;
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(0f, 1f);
            tRt.pivot = new Vector2(0f, 1f);
            tRt.anchoredPosition = new Vector2(25f, -3f);
            tRt.sizeDelta = new Vector2(96f, 20f);
            Image tImg = toggleButtonRoot.GetComponent<Image>();
            tImg.sprite = StickerAssetFactory.GetPill();
            tImg.type = Image.Type.Sliced;
            tImg.color = ThemeColors.LightCardCream;
            StickerAssetFactory.ApplyPillOutline(toggleButtonRoot, ThemeColors.SkyBlue);

            Button tBtn = toggleButtonRoot.GetComponent<Button>();
            Navigation nav = tBtn.navigation;
            nav.mode = Navigation.Mode.None;
            tBtn.navigation = nav;
            tBtn.onClick.AddListener(ToggleTouchOverlay);

            toggleLabel = CreateBtnText(toggleButtonRoot.transform, "TOUCH: OFF", 10f);
            toggleLabel.color = ThemeColors.LightTextInk;

            BuildSteeringCluster();
            BuildActionCluster();

            layoutApplier = controlsRoot.AddComponent<HUDLayoutApplier>();
            layoutApplier.Configure(rootRt);
            layoutApplier.RegisterControl(HUDControlId.SteerLeft, leftBtnGo);
            layoutApplier.RegisterControl(HUDControlId.SteerRight, rightBtnGo);
            layoutApplier.RegisterControl(HUDControlId.SteeringWheel, wheelGo);
            layoutApplier.RegisterControl(HUDControlId.Gas, gasBtnGo);
            layoutApplier.RegisterControl(HUDControlId.Brake, brakeBtnGo);
            layoutApplier.RegisterControl(HUDControlId.LeftIndicator, lookQBtnGo);
            layoutApplier.RegisterControl(HUDControlId.RightIndicator, lookEBtnGo);
            layoutApplier.RegisterControl(HUDControlId.Horn, hornBtnGo);
            layoutApplier.RegisterControl(HUDControlId.HazardLights, hazardBtnGo);
        }

        private void BuildSteeringCluster()
        {
            GameObject cluster = new GameObject("SteeringCluster", typeof(RectTransform));
            cluster.transform.SetParent(controlsRoot.transform, false);
            steeringClusterRt = cluster.GetComponent<RectTransform>();
            steeringClusterRt.anchorMin = Vector2.zero;
            steeringClusterRt.anchorMax = Vector2.zero;
            steeringClusterRt.pivot = Vector2.zero;
            steeringClusterRt.anchoredPosition = new Vector2(24f, 20f);
            steeringClusterRt.sizeDelta = new Vector2(226f, 108f);

            Color steerCol = new Color(0.90f, 0.96f, 1.00f, 0.85f);
            leftBtnGo = CreateTouchButton(cluster.transform, "BtnLeft", "<", 36f, new Vector2(0f, 0f), new Vector2(104f, 104f), steerCol, VirtualButtonKind.Left, isRightAnchored: false);
            rightBtnGo = CreateTouchButton(cluster.transform, "BtnRight", ">", 36f, new Vector2(122f, 0f), new Vector2(104f, 104f), steerCol, VirtualButtonKind.Right, isRightAnchored: false);

            // Interactive Steering Wheel (shown when HUDControlMode == SteeringWheel)
            // Keep hit-rect unrotated and center-anchored; rotate only the WheelVisual child around (0.5, 0.5)
            wheelGo = new GameObject("SteeringWheelControl", typeof(RectTransform), typeof(Image), typeof(TouchSteeringWheel));
            wheelGo.transform.SetParent(cluster.transform, false);
            RectTransform wrt = wheelGo.GetComponent<RectTransform>();
            wrt.anchorMin = new Vector2(0.5f, 0.5f);
            wrt.anchorMax = new Vector2(0.5f, 0.5f);
            wrt.pivot = new Vector2(0.5f, 0.5f);
            wrt.anchoredPosition = Vector2.zero;
            wrt.sizeDelta = new Vector2(204f, 204f);

            Image hitImg = wheelGo.GetComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);
            hitImg.raycastTarget = true;

            GameObject visualGo = new GameObject("WheelVisual", typeof(RectTransform), typeof(Image));
            visualGo.transform.SetParent(wheelGo.transform, false);
            RectTransform vrt = visualGo.GetComponent<RectTransform>();
            vrt.anchorMin = Vector2.zero;
            vrt.anchorMax = Vector2.one;
            vrt.pivot = new Vector2(0.5f, 0.5f);
            vrt.offsetMin = Vector2.zero;
            vrt.offsetMax = Vector2.zero;

            Image wImg = visualGo.GetComponent<Image>();
            wImg.sprite = wheelSprite ?? StickerAssetFactory.GetCircle();
            wImg.preserveAspect = true;
            wImg.color = new Color(1f, 1f, 1f, 0.92f);
            wImg.raycastTarget = false;

            TouchSteeringWheel tsw = wheelGo.GetComponent<TouchSteeringWheel>();
            tsw.wheelVisual = vrt;
            wheelGo.SetActive(false);
        }

        private void BuildActionCluster()
        {
            GameObject cluster = new GameObject("ActionCluster", typeof(RectTransform));
            cluster.transform.SetParent(controlsRoot.transform, false);
            actionClusterRt = cluster.GetComponent<RectTransform>();
            actionClusterRt.anchorMin = new Vector2(1f, 0f);
            actionClusterRt.anchorMax = new Vector2(1f, 0f);
            actionClusterRt.pivot = new Vector2(1f, 0f);
            actionClusterRt.anchoredPosition = new Vector2(-24f, 20f);
            actionClusterRt.sizeDelta = new Vector2(380f, 300f);

            Color gasCol = gasNormalSprite != null ? new Color(1f, 1f, 1f, 0.94f) : new Color(0.86f, 0.99f, 0.91f, 0.90f);
            Color brakeCol = brakeNormalSprite != null ? new Color(1f, 1f, 1f, 0.94f) : new Color(0.99f, 0.89f, 0.89f, 0.90f);

            gasBtnGo = CreateTouchButton(cluster.transform, "BtnGas", gasNormalSprite != null ? "" : "GAS", 18f, Vector2.zero, new Vector2(116f, 146f), gasCol, VirtualButtonKind.Gas, isRightAnchored: true, gasNormalSprite, gasPressedSprite);
            brakeBtnGo = CreateTouchButton(cluster.transform, "BtnBrake", brakeNormalSprite != null ? "" : "BRAKE\nREV", 14f, new Vector2(-130f, 0f), new Vector2(122f, 122f), brakeCol, VirtualButtonKind.BrakeSpace, isRightAnchored: true, brakeNormalSprite, brakePressedSprite);
            walkUpBtnGo = CreateTouchButton(cluster.transform, "BtnWalkUp", "↑", 40f, Vector2.zero, new Vector2(104f, 104f), ThemeColors.LightCardCream, VirtualButtonKind.Up, isRightAnchored: true);
            StickerAssetFactory.ApplyCardOutline(walkUpBtnGo, ThemeColors.MenuRoseOutline);
            walkUpBtnGo.SetActive(false);
            reverseGearBadgeGo = CreateReverseGearBadge(brakeBtnGo.transform);

            Color actionCol = new Color(0.90f, 0.96f, 1.00f, 0.86f);
            Color warnCol = new Color(0.99f, 0.95f, 0.78f, 0.88f);
            Color emergCol = new Color(0.99f, 0.89f, 0.89f, 0.88f);

            lookQBtnGo = CreateTouchButton(cluster.transform, "BtnLookQ", "LOOK L\n(Q)", 14f, new Vector2(-124f, 158f), new Vector2(112f, 58f), actionCol, VirtualButtonKind.LookQ, isRightAnchored: true);
            lookEBtnGo = CreateTouchButton(cluster.transform, "BtnLookE", "LOOK R\n(E)", 14f, new Vector2(0f, 158f), new Vector2(112f, 58f), actionCol, VirtualButtonKind.LookE, isRightAnchored: true);
            hazardBtnGo = CreateTouchButton(cluster.transform, "BtnHazardH", "HAZARD\n(H)", 14f, new Vector2(-248f, 158f), new Vector2(112f, 58f), warnCol, VirtualButtonKind.HazardH, isRightAnchored: true);
            lightsBtnGo = CreateTouchButton(cluster.transform, "BtnLightsL", "LIGHTS\n(L)", 14f, new Vector2(0f, 158f), new Vector2(112f, 58f), warnCol, VirtualButtonKind.LightsL, isRightAnchored: true);

            restartBtnGo = CreateTouchButton(cluster.transform, "BtnRestartR", "RESTART\n(R)", 14f, new Vector2(-124f, 228f), new Vector2(112f, 58f), new Color(0.86f, 0.99f, 0.91f, 0.88f), VirtualButtonKind.RestartR, isRightAnchored: true);
            exitBtnGo = CreateTouchButton(cluster.transform, "BtnExitF", "EXIT\n(F)", 14f, new Vector2(0f, 228f), new Vector2(112f, 58f), emergCol, VirtualButtonKind.ExitF, isRightAnchored: true);
            hornBtnGo = CreateTouchButton(cluster.transform, "BtnHornG", "HORN\n(G/B)", 14f, new Vector2(0f, 228f), new Vector2(112f, 58f), warnCol, VirtualButtonKind.HornG, isRightAnchored: true);
            towTruckBtnGo = CreateTouchButton(cluster.transform, "BtnTowTruckC", "TOW TRUCK\n(C)", 15f, Vector2.zero, new Vector2(176f, 64f), warnCol, VirtualButtonKind.TowTruckC, isRightAnchored: true);
            towTruckBtnGo.SetActive(false);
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
            bool isRightAnchored = false,
            Sprite customNormal = null,
            Sprite customPressed = null)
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
            img.sprite = customNormal != null ? customNormal : StickerAssetFactory.GetCard();
            if (customNormal != null)
            {
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
            }
            else
            {
                img.type = Image.Type.Sliced;
            }
            img.color = baseColor;
            img.raycastTarget = true;

            TouchHoldButton thb = go.GetComponent<TouchHoldButton>();
            thb.kind = kind;
            thb.backgroundImage = img;
            thb.normalSprite = img.sprite;
            thb.pressedSprite = customPressed;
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
            tmp.color = ThemeColors.LightTextInk;
            tmp.raycastTarget = false;
            TMP_FontAsset font = StickerHUDHelper.GetFont();
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static GameObject CreateReverseGearBadge(Transform parent)
        {
            GameObject badge = new GameObject("RevGearBadge", typeof(RectTransform), typeof(Image));
            badge.transform.SetParent(parent, false);
            RectTransform rt = badge.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 6f);
            rt.sizeDelta = new Vector2(78f, 26f);

            Image bg = badge.GetComponent<Image>();
            bg.sprite = StickerAssetFactory.GetPill();
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.96f, 0.62f, 0.04f, 0.96f);
            bg.raycastTarget = false;
            StickerAssetFactory.ApplyPillOutline(badge, new Color(0.11f, 0.16f, 0.28f, 1f));

            TMP_Text lbl = CreateBtnText(badge.transform, "R  REV", 13f);
            lbl.color = Color.white;
            badge.SetActive(false);
            return badge;
        }
    }
}
