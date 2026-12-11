using UnityEngine;

namespace TrafficTown2D.Core
{
    /// <summary>
    /// Unified input helper merging non-intrusive virtual touch button states with existing keyboard controls.
    /// Virtual triggers track Time.frameCount so multiple scripts polling the same tap within a frame all receive it.
    /// </summary>
    public static class GameInputHelper
    {
        public static bool VirtualLeftHeld { get; set; }
        public static bool VirtualRightHeld { get; set; }
        public static bool VirtualUpHeld { get; set; }
        public static bool VirtualDownHeld { get; set; }
        public static bool VirtualGasHeld { get; set; }
        public static bool VirtualBrakeHeld { get; set; }
        public static float VirtualSteerAxis { get; set; }
        public static bool ActiveVehicleInReverse { get; private set; }
        public static float ActiveVehicleSpeedKmh { get; private set; }

        public static void SetActiveVehicleTelemetry(bool inReverse, float speedKmh)
        {
            ActiveVehicleInReverse = inReverse;
            ActiveVehicleSpeedKmh = speedKmh;
        }

        public static void ClearActiveVehicleTelemetry()
        {
            ActiveVehicleInReverse = false;
            ActiveVehicleSpeedKmh = 0f;
        }

        private static int spaceDownFrame = -1;
        private static int qDownFrame = -1;
        private static int eDownFrame = -1;
        private static int hDownFrame = -1;
        private static int rDownFrame = -1;
        private static int fDownFrame = -1;
        private static int pDownFrame = -1;
        private static int gDownFrame = -1;
        private static int cDownFrame = -1;
        private static int lDownFrame = -1;

        public static void TriggerSpaceDown() => spaceDownFrame = Time.frameCount;
        public static void TriggerQDown() => qDownFrame = Time.frameCount;
        public static void TriggerEDown() => eDownFrame = Time.frameCount;
        public static void TriggerHDown() => hDownFrame = Time.frameCount;
        public static void TriggerRDown() => rDownFrame = Time.frameCount;
        public static void TriggerFDown() => fDownFrame = Time.frameCount;
        public static void TriggerPDown() => pDownFrame = Time.frameCount;
        public static void TriggerGDown() => gDownFrame = Time.frameCount;
        public static void TriggerCDown() => cDownFrame = Time.frameCount;
        public static void TriggerLDown() => lDownFrame = Time.frameCount;

        public static float GetVirtualHorizontal()
        {
            float h = VirtualSteerAxis;
            if (VirtualLeftHeld) h -= 1f;
            if (VirtualRightHeld) h += 1f;
            return Mathf.Clamp(h * GameSettingsManager.SteeringSensitivity, -1f, 1f);
        }

        public static float GetVirtualVertical()
        {
            float v = 0f;
            if (VirtualUpHeld || VirtualGasHeld) v += 1f;
            if (VirtualDownHeld) v -= 1f;
            return v;
        }

        public static bool IsVirtualBrakeHeld() => VirtualBrakeHeld;
        public static bool WasVirtualSpaceDown() => spaceDownFrame == Time.frameCount;
        public static bool WasVirtualQDown() => qDownFrame == Time.frameCount;
        public static bool WasVirtualEDown() => eDownFrame == Time.frameCount;
        public static bool WasVirtualHDown() => hDownFrame == Time.frameCount;
        public static bool WasVirtualRDown() => rDownFrame == Time.frameCount;
        public static bool WasVirtualFDown() => fDownFrame == Time.frameCount;
        public static bool WasVirtualPDown() => pDownFrame == Time.frameCount;
        public static bool WasVirtualGDown() => gDownFrame == Time.frameCount;
        public static bool WasVirtualCDown() => cDownFrame == Time.frameCount;
        public static bool WasVirtualLDown() => lDownFrame == Time.frameCount;

        public static void ResetAllVirtualInputs()
        {
            VirtualLeftHeld = false;
            VirtualRightHeld = false;
            VirtualUpHeld = false;
            VirtualDownHeld = false;
            VirtualGasHeld = false;
            VirtualBrakeHeld = false;
            VirtualSteerAxis = 0f;
        }
    }

    /// <summary>
    /// Shared realistic reverse-gear state machine and white reverse tail-light visual helper
    /// used across all Car and Bike player controllers in TrafficTown2D.
    /// </summary>
    public sealed class VehicleReverseHelper
    {
        public const float ReverseEngageHoldSeconds = 0.2f;
        public const float ReverseAccelMultiplier = 0.45f;
        public const float ReverseCoastDragMultiplier = 1.65f;
        public const float CarMaxReverseSpeedUnits = 3.0f;   // 3.0 * 5 = 15 km/h
        public const float BikeMaxReverseSpeedUnits = 2.2f;  // 2.2 * 5 = 11 km/h

        private float stoppedHoldTimer;
        private bool inReverseGear;

        private SpriteRenderer[] reverseLights;
        private bool lightsInitialized;
        private static Sprite cachedReverseSprite;

        public bool IsInReverseGear => inReverseGear;

        public void Reset()
        {
            stoppedHoldTimer = 0f;
            inReverseGear = false;
            SetLightsActive(false);
        }

        public void StepPhysics(
            ref float forwardSpeed,
            bool gasHeld,
            bool brakeOrReverseHeld,
            bool handbrakeHeld,
            float effectiveMaxSpeed,
            float maxReverseSpeed,
            float effectiveAccel,
            float effectiveBraking,
            float naturalDrag,
            float dt,
            out bool isBraking,
            out bool isReversing,
            System.Func<bool> canAccelerateForward = null,
            System.Action onBlockedForwardAttempt = null)
        {
            if (handbrakeHeld)
            {
                isBraking = true;
                isReversing = false;
                stoppedHoldTimer = 0f;
                inReverseGear = false;
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, effectiveBraking * 2.2f * dt);
                if (Mathf.Abs(forwardSpeed) < 0.03f) forwardSpeed = 0f;
                return;
            }

            if (gasHeld)
            {
                stoppedHoldTimer = 0f;
                inReverseGear = false;

                if (forwardSpeed < -0.1f)
                {
                    isBraking = true;
                    isReversing = false;
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, effectiveBraking * dt);
                    if (forwardSpeed > -0.05f) forwardSpeed = 0f;
                    return;
                }

                if (canAccelerateForward != null && !canAccelerateForward())
                {
                    forwardSpeed = 0f;
                    isBraking = false;
                    isReversing = false;
                    onBlockedForwardAttempt?.Invoke();
                    return;
                }

                isBraking = false;
                isReversing = false;
                forwardSpeed += effectiveAccel * dt;
                if (forwardSpeed > effectiveMaxSpeed)
                {
                    forwardSpeed = Mathf.MoveTowards(forwardSpeed, effectiveMaxSpeed, naturalDrag * 1.5f * dt);
                }
                return;
            }

            if (brakeOrReverseHeld)
            {
                if (forwardSpeed > 0.1f)
                {
                    isBraking = true;
                    isReversing = false;
                    stoppedHoldTimer = 0f;
                    inReverseGear = false;
                    forwardSpeed = Mathf.Max(0f, forwardSpeed - effectiveBraking * dt);
                    return;
                }

                if (!inReverseGear)
                {
                    forwardSpeed = 0f;
                    stoppedHoldTimer += dt;
                    if (stoppedHoldTimer < ReverseEngageHoldSeconds)
                    {
                        isBraking = true;
                        isReversing = false;
                        return;
                    }

                    inReverseGear = true;
                }

                isBraking = false;
                isReversing = true;
                float reverseAccel = effectiveAccel * ReverseAccelMultiplier;
                forwardSpeed = Mathf.Max(-maxReverseSpeed, forwardSpeed - reverseAccel * dt);
                return;
            }

            stoppedHoldTimer = 0f;
            isBraking = false;

            if (forwardSpeed < -0.05f)
            {
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, naturalDrag * ReverseCoastDragMultiplier * dt);
                if (Mathf.Abs(forwardSpeed) < 0.04f)
                {
                    forwardSpeed = 0f;
                    inReverseGear = false;
                }
                isReversing = forwardSpeed < -0.05f;
            }
            else
            {
                inReverseGear = false;
                isReversing = false;
                forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, naturalDrag * dt);
                if (Mathf.Abs(forwardSpeed) < 0.03f) forwardSpeed = 0f;
            }
        }

        public float GetSteeringDirection(float forwardSpeed)
        {
            return (forwardSpeed < -0.04f || (inReverseGear && forwardSpeed <= 0f)) ? -1f : 1f;
        }

        public void UpdateReverseLights(Transform vehicleTransform, bool active, bool isBike = false)
        {
            if (vehicleTransform == null) return;
            if (!lightsInitialized)
            {
                InitializeLights(vehicleTransform, isBike);
            }
            SetLightsActive(active);
        }

        private void SetLightsActive(bool active)
        {
            if (reverseLights == null) return;
            for (int i = 0; i < reverseLights.Length; i++)
            {
                if (reverseLights[i] != null && reverseLights[i].enabled != active)
                {
                    reverseLights[i].enabled = active;
                }
            }
        }

        private void InitializeLights(Transform parent, bool isBike)
        {
            lightsInitialized = true;
            Sprite spr = GetReverseLightSprite();
            Color col = new Color(0.97f, 0.99f, 1f, 0.96f);

            if (isBike)
            {
                reverseLights = new[]
                {
                    CreateLightChild(parent, "ReverseLight_C", new Vector3(0f, -0.78f, -0.02f), new Vector3(0.18f, 0.10f, 1f), col, spr)
                };
            }
            else
            {
                reverseLights = new[]
                {
                    CreateLightChild(parent, "ReverseLight_L", new Vector3(-0.36f, -1.56f, -0.02f), new Vector3(0.24f, 0.14f, 1f), col, spr),
                    CreateLightChild(parent, "ReverseLight_R", new Vector3(0.36f, -1.56f, -0.02f), new Vector3(0.24f, 0.14f, 1f), col, spr)
                };
            }
        }

        private static SpriteRenderer CreateLightChild(Transform parent, string name, Vector3 localPos, Vector3 localScale, Color color, Sprite sprite)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            if (existing == null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 12;
            sr.enabled = false;
            return sr;
        }

        private static Sprite GetReverseLightSprite()
        {
            if (cachedReverseSprite != null) return cachedReverseSprite;
            Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[64];
            for (int y = 0; y < 8; y++)
            {
                for (int x = 0; x < 8; x++)
                {
                    float dx = (x - 3.5f) / 3.5f;
                    float dy = (y - 3.5f) / 3.5f;
                    float alpha = Mathf.Clamp01(1.15f - Mathf.Sqrt(dx * dx + dy * dy));
                    pixels[y * 8 + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            cachedReverseSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
            return cachedReverseSprite;
        }
    }

    public enum HUDControlId
    {
        SteerLeft = 0,
        SteerRight = 1,
        SteeringWheel = 2,
        Gas = 3,
        Brake = 4,
        LeftIndicator = 5,
        RightIndicator = 6,
        Horn = 7,
        HazardLights = 8
    }

    public struct HUDControlLayoutData
    {
        public bool hasCustomPos;
        public Vector2 position; // Normalized [0..1] canvas coordinates from bottom-left (0,0), center-pivoted
        public float scale;      // 0.75f to 1.50f
    }

    /// <summary>
    /// Persists and retrieves per-control HUD positions and scales independently for
    /// DirectionButtons and SteeringWheel control modes via PlayerPrefs.
    /// </summary>
    public static class HUDLayoutManager
    {
        public const float MinScale = 0.75f;
        public const float MaxScale = 1.50f;
        public const float DefaultScale = 1.0f;

        private static string Prefix(HUDControlMode mode, HUDControlId id)
        {
            return $"TT_HUDLayout_{(int)mode}_{(int)id}_";
        }

        public static string GetDisplayName(HUDControlId id)
        {
            return id switch
            {
                HUDControlId.SteerLeft => "Left Arrow",
                HUDControlId.SteerRight => "Right Arrow",
                HUDControlId.SteeringWheel => "Steering Wheel",
                HUDControlId.Gas => "Gas Pedal",
                HUDControlId.Brake => "Brake / Rev Pedal",
                HUDControlId.LeftIndicator => "Left Indicator (Q)",
                HUDControlId.RightIndicator => "Right Indicator (E)",
                HUDControlId.Horn => "Horn (G/B)",
                HUDControlId.HazardLights => "Hazard / Lights",
                _ => id.ToString()
            };
        }

        public static Vector2 GetDefaultSize(HUDControlId id)
        {
            return id switch
            {
                HUDControlId.SteerLeft => new Vector2(104f, 104f),
                HUDControlId.SteerRight => new Vector2(104f, 104f),
                HUDControlId.SteeringWheel => new Vector2(204f, 204f),
                HUDControlId.Gas => new Vector2(116f, 146f),
                HUDControlId.Brake => new Vector2(122f, 122f),
                _ => new Vector2(112f, 58f)
            };
        }

        public static Vector2 GetDefaultPosition(HUDControlId id, bool swapped = false)
        {
            Vector2 p = id switch
            {
                HUDControlId.SteerLeft => new Vector2(0.055f, 0.095f),
                HUDControlId.SteerRight => new Vector2(0.135f, 0.095f),
                HUDControlId.SteeringWheel => new Vector2(0.085f, 0.145f),
                HUDControlId.Gas => new Vector2(0.935f, 0.125f),
                HUDControlId.Brake => new Vector2(0.855f, 0.110f),
                HUDControlId.LeftIndicator => new Vector2(0.855f, 0.255f),
                HUDControlId.RightIndicator => new Vector2(0.935f, 0.255f),
                HUDControlId.HazardLights => new Vector2(0.775f, 0.255f),
                HUDControlId.Horn => new Vector2(0.935f, 0.345f),
                _ => new Vector2(0.50f, 0.15f)
            };
            if (swapped) p.x = 1f - p.x;
            return p;
        }

        public static HUDControlLayoutData LoadControl(HUDControlMode mode, HUDControlId id, bool swapped = false)
        {
            string p = Prefix(mode, id);
            bool hasPos = PlayerPrefs.GetInt(p + "HasPos", 0) == 1;
            Vector2 def = GetDefaultPosition(id, swapped);
            float x = hasPos ? Mathf.Clamp01(PlayerPrefs.GetFloat(p + "X", def.x)) : def.x;
            float y = hasPos ? Mathf.Clamp01(PlayerPrefs.GetFloat(p + "Y", def.y)) : def.y;
            float scale = Mathf.Clamp(PlayerPrefs.GetFloat(p + "Scale", DefaultScale), MinScale, MaxScale);
            return new HUDControlLayoutData
            {
                hasCustomPos = hasPos,
                position = new Vector2(x, y),
                scale = scale
            };
        }

        public static void SaveControl(HUDControlMode mode, HUDControlId id, HUDControlLayoutData data)
        {
            string p = Prefix(mode, id);
            PlayerPrefs.SetInt(p + "HasPos", data.hasCustomPos ? 1 : 0);
            if (data.hasCustomPos)
            {
                PlayerPrefs.SetFloat(p + "X", data.position.x);
                PlayerPrefs.SetFloat(p + "Y", data.position.y);
            }
            PlayerPrefs.SetFloat(p + "Scale", Mathf.Clamp(data.scale, MinScale, MaxScale));
        }

        public static void ResetMode(HUDControlMode mode)
        {
            foreach (HUDControlId id in System.Enum.GetValues(typeof(HUDControlId)))
            {
                string p = Prefix(mode, id);
                PlayerPrefs.DeleteKey(p + "HasPos");
                PlayerPrefs.DeleteKey(p + "X");
                PlayerPrefs.DeleteKey(p + "Y");
                PlayerPrefs.DeleteKey(p + "Scale");
            }
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            ResetMode(HUDControlMode.DirectionButtons);
            ResetMode(HUDControlMode.SteeringWheel);
        }

        public static Vector2 ClampToSafeCanvasRect(Vector2 centerPos, Vector2 baseSize, float scale, Rect canvasRect)
        {
            float halfW = (baseSize.x * scale) * 0.5f;
            float halfH = (baseSize.y * scale) * 0.5f;

            Rect safe = Screen.safeArea;
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);

            float minX = (safe.xMin / sw) * canvasRect.width + halfW + 8f;
            float maxX = (safe.xMax / sw) * canvasRect.width - halfW - 8f;
            float minY = (safe.yMin / sh) * canvasRect.height + halfH + 8f;
            float maxY = (safe.yMax / sh) * canvasRect.height - halfH - 8f;

            if (maxX < minX) minX = maxX = canvasRect.width * 0.5f;
            if (maxY < minY) minY = maxY = canvasRect.height * 0.5f;

            return new Vector2(Mathf.Clamp(centerPos.x, minX, maxX), Mathf.Clamp(centerPos.y, minY, maxY));
        }
    }

    /// <summary>
    /// Reusable component attached to the gameplay HUD root across all vehicle levels
    /// that automatically loads and applies saved custom button positions and scales.
    /// </summary>
    public sealed class HUDLayoutApplier : MonoBehaviour
    {
        private readonly System.Collections.Generic.Dictionary<HUDControlId, RectTransform> targets =
            new System.Collections.Generic.Dictionary<HUDControlId, RectTransform>();
        private RectTransform canvasRoot;

        public void Configure(RectTransform rootCanvas)
        {
            canvasRoot = rootCanvas;
        }

        public void RegisterControl(HUDControlId id, GameObject go)
        {
            if (go != null && go.transform is RectTransform rt)
            {
                targets[id] = rt;
            }
        }

        private void Awake()
        {
            ApplySavedLayout();
        }

        private void OnEnable()
        {
            ApplySavedLayout();
        }

        public void ApplySavedLayout()
        {
            if (canvasRoot == null || targets.Count == 0) return;

            HUDControlMode mode = GameSettingsManager.ControlMode;
            bool swapped = GameSettingsManager.SwapControlSides;
            Rect canvasRect = canvasRoot.rect;
            if (canvasRect.width < 10f || canvasRect.height < 10f)
            {
                canvasRect = new Rect(0f, 0f, 1920f, 1080f);
            }

            foreach (var kv in targets)
            {
                RectTransform rt = kv.Value;
                if (rt == null || !rt.gameObject.activeSelf) continue;

                HUDControlLayoutData data = HUDLayoutManager.LoadControl(mode, kv.Key, swapped);
                rt.localScale = Vector3.one * data.scale;

                if (data.hasCustomPos && rt.parent is RectTransform parentRt)
                {
                    Vector2 rawCanvasPos = new Vector2(data.position.x * canvasRect.width, data.position.y * canvasRect.height);
                    Vector2 clampedCanvasPos = HUDLayoutManager.ClampToSafeCanvasRect(
                        rawCanvasPos,
                        HUDLayoutManager.GetDefaultSize(kv.Key),
                        data.scale,
                        canvasRect);

                    // Convert bottom-left canvas coordinate into parent cluster local coordinate
                    Vector2 parentOriginInCanvas = GetBottomLeftInCanvas(parentRt, canvasRect);
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.zero;
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = clampedCanvasPos - parentOriginInCanvas;
                }
            }
        }

        private static Vector2 GetBottomLeftInCanvas(RectTransform rt, Rect canvasRect)
        {
            Vector2 anchorCenter = new Vector2(
                ((rt.anchorMin.x + rt.anchorMax.x) * 0.5f) * canvasRect.width,
                ((rt.anchorMin.y + rt.anchorMax.y) * 0.5f) * canvasRect.height);
            Vector2 pivotPos = anchorCenter + rt.anchoredPosition;
            Vector2 size = rt.rect.size;
            return new Vector2(pivotPos.x - rt.pivot.x * size.x, pivotPos.y - rt.pivot.y * size.y);
        }
    }
}
