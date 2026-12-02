import os

# 1. Update RoadBoundaryKeeper.cs
rbk_path = r'Assets/Scripts/Player/RoadBoundaryKeeper.cs'
with open(rbk_path, 'r', encoding='utf-8') as f:
    rbk = f.read()

old_clamp7 = """        private bool ClampLevel7(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)
        {
            // South Avenue (Y: -23.5 to -16.5, X: -38.5 to 38.5)
            if (pos.x >= -38.5f && pos.x <= 38.5f && pos.y >= -23.5f && pos.y <= -16.5f) { clamped = pos; return true; }
            // SafeStop 1 Bay (South Ave East)
            if (pos.x >= 12.0f && pos.x <= 23.0f && pos.y >= -26.5f && pos.y <= -16.5f) { clamped = pos; return true; }

            // East Boulevard (X: 31.5 to 38.5, Y: -23.5 to 23.5)
            if (pos.x >= 31.5f && pos.x <= 38.5f && pos.y >= -23.5f && pos.y <= 23.5f) { clamped = pos; return true; }
            // SafeStop 3 Bay (East Blvd)
            if (pos.x >= 31.5f && pos.x <= 42.0f && pos.y >= 5.5f && pos.y <= 14.5f) { clamped = pos; return true; }

            // North Avenue (Y: 16.5 to 23.5, X: -38.5 to 38.5)
            if (pos.x >= -38.5f && pos.x <= 38.5f && pos.y >= 16.5f && pos.y <= 23.5f) { clamped = pos; return true; }

            // West Avenue (X: -38.5 to -31.5, Y: -23.5 to 23.5)
            if (pos.x >= -38.5f && pos.x <= -31.5f && pos.y >= -23.5f && pos.y <= 23.5f) { clamped = pos; return true; }
            // SafeStop 2 Bay (West Ave)
            if (pos.x >= -42.0f && pos.x <= -31.5f && pos.y >= -4.5f && pos.y <= 4.5f) { clamped = pos; return true; }

            // Central Street (X: -3.5 to 3.5, Y: -23.5 to 23.5)
            if (pos.x >= -3.5f && pos.x <= 3.5f && pos.y >= -23.5f && pos.y <= 23.5f) { clamped = pos; return true; }

            // Side Road (Y: -3.5 to 3.5, X: -38.5 to 3.5)
            if (pos.x >= -38.5f && pos.x <= 3.5f && pos.y >= -3.5f && pos.y <= 3.5f) { clamped = pos; return true; }

            // Curved Park Way spline area
            if (pos.x >= -36f && pos.x <= -8f && pos.y >= 4f && pos.y <= 22f)
            {
                // Quadratic curve test from (-35, 5) to (-10, 20) with width ~7.2
                float t = Mathf.Clamp01((pos.x + 35f) / 25f);
                float curveCenterY = Mathf.Lerp(5f, 20f, t);
                if (Mathf.Abs(pos.y - curveCenterY) <= 4.2f)
                {
                    clamped = pos;
                    return true;
                }
            }

            return false;
        }"""

new_clamp7 = """        private bool ClampLevel7(Vector2 pos, ref Vector2 clamped, ref Vector2 vel)
        {
            // South Avenue (Y: -23.6 to -16.4, X: -38.6 to 38.6)
            if (pos.x >= -39.0f && pos.x <= 39.0f && pos.y >= -24.2f && pos.y <= -15.8f) { clamped = pos; return true; }

            // SafeStop 1 Bay (South Ave East: X: 10 to 20, Y: -26.6 to -20)
            if (pos.x >= 9.5f && pos.x <= 20.5f && pos.y >= -27.2f && pos.y <= -15.8f) { clamped = pos; return true; }

            // East Boulevard (X: 31.4 to 38.6, Y: -23.6 to 23.6)
            if (pos.x >= 31.0f && pos.x <= 39.0f && pos.y >= -24.2f && pos.y <= 24.2f) { clamped = pos; return true; }

            // North Avenue (Y: 16.4 to 23.6, X: -38.6 to 38.6)
            if (pos.x >= -39.0f && pos.x <= 39.0f && pos.y >= 15.8f && pos.y <= 24.2f) { clamped = pos; return true; }

            // West Avenue (X: -38.6 to -31.4, Y: -23.6 to 23.6)
            if (pos.x >= -39.0f && pos.x <= -31.0f && pos.y >= -24.2f && pos.y <= 24.2f) { clamped = pos; return true; }

            // SafeStop 2 Bay (West Ave: X: -41.6 to -35, Y: -15 to -5)
            if (pos.x >= -42.5f && pos.x <= -31.0f && pos.y >= -16.0f && pos.y <= -4.0f) { clamped = pos; return true; }

            // Central Street (X: -3.6 to 3.6, Y: -23.6 to 23.6)
            if (pos.x >= -4.2f && pos.x <= 4.2f && pos.y >= -24.2f && pos.y <= 24.2f) { clamped = pos; return true; }

            // Side Road (Y: -3.6 to 3.6, X: -38.6 to 3.6)
            if (pos.x >= -39.0f && pos.x <= 4.2f && pos.y >= -4.2f && pos.y <= 4.2f) { clamped = pos; return true; }

            // Curved Park Way corridor (from (-35, 5) to (-10, 20))
            if (pos.x >= -39.0f && pos.x <= -6.0f && pos.y >= 2.0f && pos.y <= 24.0f)
            {
                clamped = pos;
                return true;
            }

            return false;
        }"""

# Normalise newlines for replacement
is_crlf = '\r\n' in rbk
if is_crlf:
    old_target = old_clamp7.replace('\n', '\r\n')
    new_target = new_clamp7.replace('\n', '\r\n')
else:
    old_target = old_clamp7
    new_target = new_clamp7

if old_target in rbk:
    rbk = rbk.replace(old_target, new_target)
    with open(rbk_path, 'w', encoding='utf-8') as f:
        f.write(rbk)
    print("RoadBoundaryKeeper.cs updated successfully.")
else:
    print("Warning: old_clamp7 not found in RoadBoundaryKeeper.cs")


# 2. Update Level7DistractionUI.cs
ui_path = r'Assets/Scripts/Level7/Level7DistractionUI.cs'
with open(ui_path, 'r', encoding='utf-8') as f:
    ui = f.read()

old_ui_block = """        [Header("Animation Settings")]
        [SerializeField] private float slideDuration = 0.28f;
        [SerializeField] private Vector2 hiddenOffset = new Vector2(380f, 0f);
        [SerializeField] private Vector2 shownOffset = Vector2.zero;

        private DistractionEventData currentData;
        private Coroutine activeAnimRoutine;
        private bool isVisible = false;

        public bool IsVisible => isVisible && gameObject.activeInHierarchy;
        public DistractionEventData CurrentData => currentData;

        public event Action<DistractionEventData> ActionClicked;
        public event Action<DistractionEventData> IgnoreClicked;
        public event Action<DistractionEventData> TimeoutExpired;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (cardRect == null) cardRect = GetComponent<RectTransform>();

            if (actionButton != null)
            {
                actionButton.onClick.AddListener(HandleActionClicked);
            }
            if (ignoreButton != null)
            {
                ignoreButton.onClick.AddListener(HandleIgnoreClicked);
            }

            // Start hidden and deactivated
            SnapHidden();
            gameObject.SetActive(false);
        }"""

new_ui_block = """        [Header("Animation Settings")]
        [SerializeField] private float slideDuration = 0.28f;
        [SerializeField] private Vector2 hiddenOffset = new Vector2(450f, -145f);
        [SerializeField] private Vector2 shownOffset = new Vector2(-25f, -145f);

        private DistractionEventData currentData;
        private Coroutine activeAnimRoutine;
        private bool isVisible = false;

        public bool IsVisible => isVisible && gameObject.activeInHierarchy;
        public DistractionEventData CurrentData => currentData;

        public event Action<DistractionEventData> ActionClicked;
        public event Action<DistractionEventData> IgnoreClicked;
        public event Action<DistractionEventData> TimeoutExpired;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (cardRect == null) cardRect = GetComponent<RectTransform>();

            if (cardRect != null && shownOffset == Vector2.zero)
            {
                shownOffset = cardRect.anchoredPosition;
                hiddenOffset = new Vector2(Mathf.Abs(shownOffset.x) + 450f, shownOffset.y);
            }

            if (actionButton != null)
            {
                actionButton.onClick.AddListener(HandleActionClicked);
            }
            if (ignoreButton != null)
            {
                ignoreButton.onClick.AddListener(HandleIgnoreClicked);
            }

            // Start hidden and deactivated
            SnapHidden();
            gameObject.SetActive(false);
        }"""

is_crlf_ui = '\r\n' in ui
if is_crlf_ui:
    old_target_ui = old_ui_block.replace('\n', '\r\n')
    new_target_ui = new_ui_block.replace('\n', '\r\n')
else:
    old_target_ui = old_ui_block
    new_target_ui = new_ui_block

if old_target_ui in ui:
    ui = ui.replace(old_target_ui, new_target_ui)
    with open(ui_path, 'w', encoding='utf-8') as f:
        f.write(ui)
    print("Level7DistractionUI.cs updated successfully.")
else:
    print("Warning: old_ui_block not found in Level7DistractionUI.cs")
