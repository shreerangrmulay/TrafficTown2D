using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace TrafficTown2D.Level4
{
    public enum HeadlightMode
    {
        Off,
        LowBeam,
        HighBeam
    }

    public class PlayerHeadlightController : MonoBehaviour
    {
        [Header("Headlight Mode")]
        [SerializeField] private HeadlightMode currentMode = HeadlightMode.Off;

        [Header("Light2D Sources")]
        [SerializeField] private Light2D leftSpotLight;
        [SerializeField] private Light2D rightSpotLight;
        [SerializeField] private Light2D forwardBeamLight;

        [Header("Beam Sprite Renderers")]
        [SerializeField] private SpriteRenderer leftBeamCone;
        [SerializeField] private SpriteRenderer rightBeamCone;

        [Header("Bulb Sprites")]
        [SerializeField] private SpriteRenderer[] bulbRenderers;

        [Header("Low Beam Settings")]
        [SerializeField] private float lowBeamRange = 11f;
        [SerializeField] private float lowBeamOuterAngle = 55f;
        [SerializeField] private float lowBeamIntensity = 1.3f;
        [SerializeField] private Vector3 lowBeamConeScale = new Vector3(1.5f, 9.5f, 1f);
        [SerializeField] private float lowBeamConeAlpha = 0.35f;

        [Header("High Beam Settings")]
        [SerializeField] private float highBeamRange = 22f;
        [SerializeField] private float highBeamOuterAngle = 42f;
        [SerializeField] private float highBeamIntensity = 2.2f;
        [SerializeField] private Vector3 highBeamConeScale = new Vector3(2.2f, 20f, 1f);
        [SerializeField] private float highBeamConeAlpha = 0.55f;

        [Header("Colors")]
        [SerializeField] private Color beamWarmColor = new Color(1f, 0.96f, 0.82f, 1f);
        [SerializeField] private Color bulbOffColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
        [SerializeField] private Color bulbOnColor = new Color(1f, 1f, 0.85f, 1f);

        public HeadlightMode CurrentMode => currentMode;
        public bool IsOn => currentMode != HeadlightMode.Off;
        public bool IsHighBeam => currentMode == HeadlightMode.HighBeam;
        public bool IsLowBeam => currentMode == HeadlightMode.LowBeam;

        public event Action<HeadlightMode> HeadlightModeChanged;

        private void Start()
        {
            ApplyModeVisuals();
        }

        private void Update()
        {
            HandleInputs();
        }

        private void HandleInputs()
        {
            bool toggleHeadlights = false;
            bool toggleBeam = false;

            // 1. Modern Input System (L = Headlights, F = High/Low Beam; decoupled from H = Hazard)
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.lKey.wasPressedThisFrame) toggleHeadlights = true;
                if (kb.fKey.wasPressedThisFrame) toggleBeam = true;
            }

            // 2. Classic Input System fallback
            if (!toggleHeadlights && !toggleBeam)
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.L)) toggleHeadlights = true;
                    if (Input.GetKeyDown(KeyCode.F)) toggleBeam = true;
                }
                catch
                {
                    // Ignore if classic input is unavailable
                }
            }

            if (TrafficTown2D.Core.GameInputHelper.WasVirtualLDown()) toggleHeadlights = true;
            if (TrafficTown2D.Core.GameInputHelper.WasVirtualFDown()) toggleBeam = true;

            if (toggleHeadlights)
            {
                ToggleHeadlights();
            }
            else if (toggleBeam)
            {
                ToggleBeamMode();
            }
        }

        public void ToggleHeadlights()
        {
            if (currentMode == HeadlightMode.Off)
            {
                SetMode(HeadlightMode.LowBeam);
            }
            else
            {
                SetMode(HeadlightMode.Off);
            }
        }

        public void ToggleBeamMode()
        {
            if (currentMode == HeadlightMode.Off)
            {
                // Turning on directly to Low Beam
                SetMode(HeadlightMode.LowBeam);
            }
            else if (currentMode == HeadlightMode.LowBeam)
            {
                SetMode(HeadlightMode.HighBeam);
            }
            else
            {
                SetMode(HeadlightMode.LowBeam);
            }
        }

        public void SetMode(HeadlightMode newMode)
        {
            if (currentMode == newMode) return;
            currentMode = newMode;
            ApplyModeVisuals();
            HeadlightModeChanged?.Invoke(currentMode);
        }

        private void ApplyModeVisuals()
        {
            switch (currentMode)
            {
                case HeadlightMode.Off:
                    SetLightsActive(false, 0f, 0f);
                    SetBeamConesActive(false, 0f, 0f, 0f);
                    SetBulbsColor(bulbOffColor);
                    break;

                case HeadlightMode.LowBeam:
                    SetLightsActive(true, lowBeamRange, lowBeamIntensity, lowBeamOuterAngle);
                    SetBeamConesActive(true, 2.5f, 10.0f, Mathf.Max(lowBeamConeAlpha, 0.58f));
                    SetBulbsColor(bulbOnColor);
                    break;

                case HeadlightMode.HighBeam:
                    SetLightsActive(true, highBeamRange, highBeamIntensity, highBeamOuterAngle);
                    SetBeamConesActive(true, 3.8f, 19.0f, Mathf.Max(highBeamConeAlpha, 0.78f));
                    SetBulbsColor(new Color(1f, 1f, 1f, 1f));
                    break;
            }

            Level4Bootstrap.UpdateNightDarkness(currentMode);
        }

        private void SetLightsActive(bool active, float range, float intensity, float outerAngle = 50f)
        {
            if (leftSpotLight != null)
            {
                leftSpotLight.enabled = active;
                if (active)
                {
                    leftSpotLight.pointLightOuterRadius = range;
                    leftSpotLight.pointLightOuterAngle = outerAngle;
                    leftSpotLight.intensity = intensity;
                    leftSpotLight.color = beamWarmColor;
                }
            }

            if (rightSpotLight != null)
            {
                rightSpotLight.enabled = active;
                if (active)
                {
                    rightSpotLight.pointLightOuterRadius = range;
                    rightSpotLight.pointLightOuterAngle = outerAngle;
                    rightSpotLight.intensity = intensity;
                    rightSpotLight.color = beamWarmColor;
                }
            }

            if (forwardBeamLight != null)
            {
                forwardBeamLight.enabled = active;
                if (active)
                {
                    forwardBeamLight.pointLightOuterRadius = range * 1.1f;
                    forwardBeamLight.pointLightOuterAngle = outerAngle * 0.9f;
                    forwardBeamLight.intensity = intensity;
                    forwardBeamLight.color = beamWarmColor;
                }
            }
        }

        private void SetBeamConesActive(bool active, float worldWidth, float worldLength, float alpha)
        {
            ConfigureSingleBeamCone(leftBeamCone, -0.62f, active, worldWidth, worldLength, alpha);
            ConfigureSingleBeamCone(rightBeamCone, 0.62f, active, worldWidth, worldLength, alpha);
        }

        private void ConfigureSingleBeamCone(SpriteRenderer cone, float xOffset, bool active, float worldWidth, float worldLength, float alpha)
        {
            if (cone == null) return;
            cone.enabled = active;
            if (!active) return;

            cone.sortingOrder = 8; // Above NightDarknessOverlay (6) & road (-10..-1), below PlayerCar (10)
            float spriteW = cone.sprite != null ? Mathf.Max(0.01f, cone.sprite.bounds.size.x) : 1f;
            float spriteH = cone.sprite != null ? Mathf.Max(0.01f, cone.sprite.bounds.size.y) : 1f;

            cone.transform.localRotation = Quaternion.identity;
            cone.transform.localScale = new Vector3(worldWidth / spriteW, worldLength / spriteH, 1f);
            // Narrow tip starts right at the front bumper (y = 1.55f) and projects strictly forward (+Y)
            cone.transform.localPosition = new Vector3(xOffset, 1.55f + (worldLength * 0.5f), -0.01f);

            Color c = beamWarmColor;
            c.a = alpha;
            cone.color = c;
        }

        private void SetBulbsColor(Color color)
        {
            if (bulbRenderers == null) return;
            for (int i = 0; i < bulbRenderers.Length; i++)
            {
                if (bulbRenderers[i] != null)
                {
                    bulbRenderers[i].color = color;
                }
            }
        }

        /// <summary>
        /// Checks if a world position ahead is within the cone of illumination.
        /// </summary>
        public bool IsIlluminating(Vector2 targetPos)
        {
            if (!IsOn) return false;

            Vector2 carPos = transform.position;
            Vector2 forward = transform.up;
            Vector2 toTarget = targetPos - carPos;
            float distance = toTarget.magnitude;

            float maxRange = IsHighBeam ? highBeamRange : lowBeamRange;
            if (distance > maxRange) return false;

            float dot = Vector2.Dot(forward, toTarget.normalized);
            // Low beam angle ~60 deg (cos 30 = 0.86), High beam ~45 deg (cos 22.5 = 0.92)
            float threshold = IsHighBeam ? 0.90f : 0.84f;
            return dot >= threshold;
        }

        public float GetEffectiveRange()
        {
            if (!IsOn) return 0f;
            return IsHighBeam ? highBeamRange : lowBeamRange;
        }
    }
}
