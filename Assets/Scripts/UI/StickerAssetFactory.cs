using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Factory for high-contrast Deep Slate Navy & Warm Gold UI sprites:
    /// - Pure-white 9-sliced fills tinted at runtime (CardNavy #16213E ~0.94 alpha, ElectricIndigo #4F46E5, CardSlate #1E293B).
    /// - Matching crisp 2px 9-sliced outline sprites tinted to Warm Gold (#FACC15) or Sky Blue (#38BDF8).
    /// - Unified road strips, skyline, icons, and double rings matched to ThemeColors.
    /// </summary>
    public static class StickerAssetFactory
    {
        private static string ArtDir => Application.isEditor ? "Assets/Art" : Path.Combine(Application.dataPath, "Art");

        private static Sprite cachedButtonPrimary;
        private static Sprite cachedButtonPrimaryOutline;
        private static Sprite cachedButtonSecondary;
        private static Sprite cachedButtonSecondaryOutline;
        private static Sprite cachedButtonShadow;
        private static Sprite cachedCard;
        private static Sprite cachedCardOutline;
        private static Sprite cachedCardShadow;
        private static Sprite cachedPill;
        private static Sprite cachedPillOutline;
        private static Sprite cachedChip;
        private static Sprite cachedChipOutline;
        private static Sprite cachedCircle;
        private static Sprite cachedCircleOutline;
        private static Sprite cachedCircleShadow;
        private static Sprite cachedKeyCap;
        private static Sprite cachedKeyCapOutline;
        private static Sprite cachedKeyCapShadow;
        private static Sprite cachedProgressTrack;
        private static Sprite cachedProgressFill;
        private static Sprite cachedTrafficLight;
        private static Sprite cachedSoundIcon;
        private static Sprite cachedCitySkyline;
        private static Sprite cachedMenuPinkSkyline;
        private static Sprite cachedRoadStrip;
        private static Sprite cachedMenuPinkRoadStrip;
        private static Sprite cachedCuteCarPurple;
        private static Sprite cachedMenuCarPink;
        private static Sprite cachedLightRoadStrip;
        private static Sprite cachedCuteCarWhite;
        private static Sprite cachedSpeechBubble;
        private static Sprite cachedSpeedLimitSign;
        private static Sprite cachedCheckIcon;
        private static Sprite cachedCrossIcon;
        private static Sprite cachedDoubleRing;

        public static Sprite GetDoubleRing()
        {
            if (cachedDoubleRing != null) return cachedDoubleRing;
            string path = Path.Combine(ArtDir, "ui_v2_double_ring.png");
            cachedDoubleRing = LoadOrCreate(path, GenerateDoubleRingTexture, Vector4.zero);
            return cachedDoubleRing;
        }

        public static Sprite GetButtonPrimary()
        {
            if (cachedButtonPrimary != null) return cachedButtonPrimary;
            string path = Path.Combine(ArtDir, "ui_v2_btn_primary.png");
            cachedButtonPrimary = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 128, 26f, Color.white), new Vector4(36, 36, 36, 36));
            return cachedButtonPrimary;
        }

        public static Sprite GetButtonPrimaryOutline()
        {
            if (cachedButtonPrimaryOutline != null) return cachedButtonPrimaryOutline;
            string path = Path.Combine(ArtDir, "ui_v2_btn_primary_outline.png");
            cachedButtonPrimaryOutline = LoadOrCreate(path, () => GenerateRoundedOutline(128, 128, 26f, 2.5f, Color.white), new Vector4(36, 36, 36, 36));
            return cachedButtonPrimaryOutline;
        }

        public static Sprite GetButtonSecondary()
        {
            if (cachedButtonSecondary != null) return cachedButtonSecondary;
            string path = Path.Combine(ArtDir, "ui_v2_btn_secondary.png");
            cachedButtonSecondary = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 128, 22f, Color.white), new Vector4(32, 32, 32, 32));
            return cachedButtonSecondary;
        }

        public static Sprite GetButtonSecondaryOutline()
        {
            if (cachedButtonSecondaryOutline != null) return cachedButtonSecondaryOutline;
            string path = Path.Combine(ArtDir, "ui_v2_btn_secondary_outline.png");
            cachedButtonSecondaryOutline = LoadOrCreate(path, () => GenerateRoundedOutline(128, 128, 22f, 2.5f, Color.white), new Vector4(32, 32, 32, 32));
            return cachedButtonSecondaryOutline;
        }

        public static Sprite GetButtonShadow()
        {
            if (cachedButtonShadow != null) return cachedButtonShadow;
            string path = Path.Combine(ArtDir, "ui_v2_btn_shadow.png");
            cachedButtonShadow = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 128, 24f, Color.white), new Vector4(32, 32, 32, 32));
            return cachedButtonShadow;
        }

        public static Sprite GetCard()
        {
            if (cachedCard != null) return cachedCard;
            string path = Path.Combine(ArtDir, "ui_v2_card.png");
            cachedCard = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 128, 22f, Color.white), new Vector4(32, 32, 32, 32));
            return cachedCard;
        }

        public static Sprite GetCardOutline()
        {
            if (cachedCardOutline != null) return cachedCardOutline;
            string path = Path.Combine(ArtDir, "ui_v2_card_outline.png");
            cachedCardOutline = LoadOrCreate(path, () => GenerateRoundedOutline(128, 128, 22f, 2.5f, Color.white), new Vector4(32, 32, 32, 32));
            return cachedCardOutline;
        }

        public static Sprite GetCardShadow()
        {
            if (cachedCardShadow != null) return cachedCardShadow;
            string path = Path.Combine(ArtDir, "ui_v2_card_shadow.png");
            cachedCardShadow = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 128, 22f, Color.white), new Vector4(32, 32, 32, 32));
            return cachedCardShadow;
        }

        public static Sprite GetPill()
        {
            if (cachedPill != null) return cachedPill;
            string path = Path.Combine(ArtDir, "ui_v2_pill.png");
            cachedPill = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 64, 30f, Color.white), new Vector4(32, 28, 32, 28));
            return cachedPill;
        }

        public static Sprite GetPillOutline()
        {
            if (cachedPillOutline != null) return cachedPillOutline;
            string path = Path.Combine(ArtDir, "ui_v2_pill_outline.png");
            cachedPillOutline = LoadOrCreate(path, () => GenerateRoundedOutline(128, 64, 30f, 2.2f, Color.white), new Vector4(32, 28, 32, 28));
            return cachedPillOutline;
        }

        public static Sprite GetChip()
        {
            if (cachedChip != null) return cachedChip;
            string path = Path.Combine(ArtDir, "ui_v2_chip.png");
            cachedChip = LoadOrCreate(path, () => GenerateSolidRoundedRect(96, 64, 18f, Color.white), new Vector4(24, 24, 24, 24));
            return cachedChip;
        }

        public static Sprite GetChipOutline()
        {
            if (cachedChipOutline != null) return cachedChipOutline;
            string path = Path.Combine(ArtDir, "ui_v2_chip_outline.png");
            cachedChipOutline = LoadOrCreate(path, () => GenerateRoundedOutline(96, 64, 18f, 2.2f, Color.white), new Vector4(24, 24, 24, 24));
            return cachedChipOutline;
        }

        public static Sprite GetCircle()
        {
            if (cachedCircle != null) return cachedCircle;
            string path = Path.Combine(ArtDir, "ui_v2_circle.png");
            cachedCircle = LoadOrCreate(path, () => GenerateSolidCircle(128, Color.white), Vector4.zero);
            return cachedCircle;
        }

        public static Sprite GetCircleOutline()
        {
            if (cachedCircleOutline != null) return cachedCircleOutline;
            string path = Path.Combine(ArtDir, "ui_v2_circle_outline.png");
            cachedCircleOutline = LoadOrCreate(path, () => GenerateCircleOutline(128, 4.5f, Color.white), Vector4.zero);
            return cachedCircleOutline;
        }

        public static Sprite GetCircleShadow()
        {
            if (cachedCircleShadow != null) return cachedCircleShadow;
            string path = Path.Combine(ArtDir, "ui_v2_circle_shadow.png");
            cachedCircleShadow = LoadOrCreate(path, () => GenerateSolidCircle(128, Color.white), Vector4.zero);
            return cachedCircleShadow;
        }

        public static Sprite GetKeyCap()
        {
            if (cachedKeyCap != null) return cachedKeyCap;
            string path = Path.Combine(ArtDir, "ui_v2_keycap.png");
            cachedKeyCap = LoadOrCreate(path, () => GenerateSolidRoundedRect(64, 64, 10f, Color.white), new Vector4(16, 16, 16, 16));
            return cachedKeyCap;
        }

        public static Sprite GetKeyCapOutline()
        {
            if (cachedKeyCapOutline != null) return cachedKeyCapOutline;
            string path = Path.Combine(ArtDir, "ui_v2_keycap_outline.png");
            cachedKeyCapOutline = LoadOrCreate(path, () => GenerateRoundedOutline(64, 64, 10f, 2.2f, Color.white), new Vector4(16, 16, 16, 16));
            return cachedKeyCapOutline;
        }

        public static Sprite GetKeyCapShadow()
        {
            if (cachedKeyCapShadow != null) return cachedKeyCapShadow;
            string path = Path.Combine(ArtDir, "ui_v2_keycap_shadow.png");
            cachedKeyCapShadow = LoadOrCreate(path, () => GenerateSolidRoundedRect(64, 64, 10f, Color.white), new Vector4(16, 16, 16, 16));
            return cachedKeyCapShadow;
        }

        public static Sprite GetProgressTrack()
        {
            if (cachedProgressTrack != null) return cachedProgressTrack;
            string path = Path.Combine(ArtDir, "ui_v2_progress_track.png");
            cachedProgressTrack = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 32, 14f, Color.white), new Vector4(16, 12, 16, 12));
            return cachedProgressTrack;
        }

        public static Sprite GetProgressFill()
        {
            if (cachedProgressFill != null) return cachedProgressFill;
            string path = Path.Combine(ArtDir, "ui_v2_progress_fill.png");
            cachedProgressFill = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 32, 14f, Color.white), new Vector4(16, 12, 16, 12));
            return cachedProgressFill;
        }

        public static Sprite GetTrafficLightLogo()
        {
            if (cachedTrafficLight != null) return cachedTrafficLight;
            string path = Path.Combine(ArtDir, "ui_v2_traffic_light.png");
            cachedTrafficLight = LoadOrCreate(path, GenerateTrafficLightLogoTexture, Vector4.zero);
            return cachedTrafficLight;
        }

        public static Sprite GetSoundIcon()
        {
            if (cachedSoundIcon != null) return cachedSoundIcon;
            string path = Path.Combine(ArtDir, "ui_v2_sound_icon.png");
            cachedSoundIcon = LoadOrCreate(path, GenerateSoundIconTexture, Vector4.zero);
            return cachedSoundIcon;
        }

        public static Sprite GetCitySkyline()
        {
            if (cachedCitySkyline != null) return cachedCitySkyline;
            string path = Path.Combine(ArtDir, "ui_v2_city_skyline.png");
            cachedCitySkyline = LoadOrCreate(path, GenerateCitySkylineTexture, Vector4.zero);
            return cachedCitySkyline;
        }

        public static Sprite GetMenuPinkSkyline()
        {
            if (cachedMenuPinkSkyline != null) return cachedMenuPinkSkyline;
            string path = Path.Combine(ArtDir, "ui_v3_pink_skyline.png");
            cachedMenuPinkSkyline = LoadOrCreate(path, GeneratePinkSkylineTexture, Vector4.zero);
            return cachedMenuPinkSkyline;
        }

        public static Sprite GetRoadStrip()
        {
            if (cachedRoadStrip != null) return cachedRoadStrip;
            string path = Path.Combine(ArtDir, "ui_v2_road_strip.png");
            cachedRoadStrip = LoadOrCreate(path, GenerateRoadStripTexture, Vector4.zero);
            return cachedRoadStrip;
        }

        public static Sprite GetMenuPinkRoadStrip()
        {
            if (cachedMenuPinkRoadStrip != null) return cachedMenuPinkRoadStrip;
            string path = Path.Combine(ArtDir, "ui_v3_pink_road_strip.png");
            cachedMenuPinkRoadStrip = LoadOrCreate(path, GeneratePinkRoadStripTexture, Vector4.zero);
            return cachedMenuPinkRoadStrip;
        }

        public static Sprite GetLightPastelRoadStrip()
        {
            if (cachedLightRoadStrip != null) return cachedLightRoadStrip;
            string path = Path.Combine(ArtDir, "ui_v4_light_road_strip.png");
            cachedLightRoadStrip = LoadOrCreate(path, GenerateLightPastelRoadStripTexture, Vector4.zero);
            return cachedLightRoadStrip;
        }

        public static Sprite GetCuteCarPurple()
        {
            if (cachedCuteCarPurple != null) return cachedCuteCarPurple;
            string path = Path.Combine(ArtDir, "ui_v2_car_indigo.png");
            cachedCuteCarPurple = LoadOrCreate(path, () => GenerateCuteSideCar(ThemeColors.ElectricIndigo), Vector4.zero);
            return cachedCuteCarPurple;
        }

        public static Sprite GetMenuCarPink()
        {
            if (cachedMenuCarPink != null) return cachedMenuCarPink;
            string path = Path.Combine(ArtDir, "ui_v3_car_pink.png");
            cachedMenuCarPink = LoadOrCreate(path, () => GenerateCuteSideCar(ThemeColors.MenuBubblegumPink), Vector4.zero);
            return cachedMenuCarPink;
        }

        public static Sprite GetCuteCarWhite()
        {
            if (cachedCuteCarWhite != null) return cachedCuteCarWhite;
            string path = Path.Combine(ArtDir, "ui_v2_car_gold.png");
            cachedCuteCarWhite = LoadOrCreate(path, () => GenerateCuteSideCar(ThemeColors.WarmGold), Vector4.zero);
            return cachedCuteCarWhite;
        }

        public static Sprite GetSpeechBubble()
        {
            if (cachedSpeechBubble != null) return cachedSpeechBubble;
            string path = Path.Combine(ArtDir, "ui_v2_speech_bubble.png");
            cachedSpeechBubble = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 96, 22f, Color.white), new Vector4(24, 24, 24, 24));
            return cachedSpeechBubble;
        }

        public static Sprite GetSpeedLimitSign()
        {
            if (cachedSpeedLimitSign != null) return cachedSpeedLimitSign;
            string path = Path.Combine(ArtDir, "ui_v2_speed_limit_sign.png");
            cachedSpeedLimitSign = LoadOrCreate(path, GenerateSpeedLimitSignTexture, Vector4.zero);
            return cachedSpeedLimitSign;
        }

        public static Sprite GetCheckIcon()
        {
            if (cachedCheckIcon != null) return cachedCheckIcon;
            string path = Path.Combine(ArtDir, "ui_v2_check_icon.png");
            cachedCheckIcon = LoadOrCreate(path, GenerateCheckIconTexture, Vector4.zero);
            return cachedCheckIcon;
        }

        public static Sprite GetCrossIcon()
        {
            if (cachedCrossIcon != null) return cachedCrossIcon;
            string path = Path.Combine(ArtDir, "ui_v2_cross_icon.png");
            cachedCrossIcon = LoadOrCreate(path, GenerateCrossIconTexture, Vector4.zero);
            return cachedCrossIcon;
        }

        // =====================================================================
        // Crisp 2px Outline Helper
        // =====================================================================

        /// <summary>
        /// Attaches or updates a crisp, non-raycast-blocking 2px rounded outline overlay child ("BorderOutline")
        /// on a UI Image container without multiplying against the panel's Dark Navy background color.
        /// </summary>
        public static Image ApplyOutline(GameObject host, Sprite outlineSprite, Color outlineColor, bool sliced = true)
        {
            if (host == null || outlineSprite == null) return null;

            Transform existing = host.transform.Find("BorderOutline");
            GameObject outlineGo;
            if (existing != null)
            {
                outlineGo = existing.gameObject;
            }
            else
            {
                outlineGo = new GameObject("BorderOutline", typeof(RectTransform), typeof(Image));
                outlineGo.transform.SetParent(host.transform, false);
            }

            RectTransform rt = outlineGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);

            Image img = outlineGo.GetComponent<Image>();
            img.sprite = outlineSprite;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.color = outlineColor;
            img.raycastTarget = false;
            outlineGo.transform.SetAsLastSibling();
            return img;
        }

        public static Image ApplyCardOutline(GameObject host, Color outlineColor) =>
            ApplyOutline(host, GetCardOutline(), outlineColor, sliced: true);

        public static Image ApplyPillOutline(GameObject host, Color outlineColor) =>
            ApplyOutline(host, GetPillOutline(), outlineColor, sliced: true);

        public static Image ApplyChipOutline(GameObject host, Color outlineColor) =>
            ApplyOutline(host, GetChipOutline(), outlineColor, sliced: true);

        public static Image ApplyCircleOutline(GameObject host, Color outlineColor) =>
            ApplyOutline(host, GetCircleOutline(), outlineColor, sliced: false);

        public static Image ApplyKeyCapOutline(GameObject host, Color outlineColor) =>
            ApplyOutline(host, GetKeyCapOutline(), outlineColor, sliced: true);

        public static Image ApplyButtonOutline(GameObject host, Color outlineColor, bool isPrimary = false) =>
            ApplyOutline(host, isPrimary ? GetButtonPrimaryOutline() : GetButtonSecondaryOutline(), outlineColor, sliced: true);

        // =====================================================================
        // Procedural Texture Generators
        // =====================================================================

        private static Sprite LoadOrCreate(string filePath, Func<Texture2D> generator, Vector4 border)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    byte[] data = File.ReadAllBytes(filePath);
                    Texture2D diskTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (diskTex.LoadImage(data))
                    {
                        diskTex.filterMode = FilterMode.Bilinear;
                        diskTex.wrapMode = TextureWrapMode.Clamp;
                        return Sprite.Create(diskTex, new Rect(0, 0, diskTex.width, diskTex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StickerAssetFactory] Could not load '{filePath}': {ex.Message}");
            }

            Texture2D genTex = generator();
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllBytes(filePath, genTex.EncodeToPNG());
            }
            catch { }

            return Sprite.Create(genTex, new Rect(0, 0, genTex.width, genTex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        public static Texture2D GenerateBorderedRoundedRect(int w, int h, float radius, float stroke, Color32 borderColor, Color32 fillColor)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            float margin = 2f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dOuter = DistanceToRoundedRect(x, y, margin, margin, w - margin * 2f, h - margin * 2f, radius);
                    float dInner = DistanceToRoundedRect(x, y, margin + stroke, margin + stroke, w - (margin + stroke) * 2f, h - (margin + stroke) * 2f, Mathf.Max(2f, radius - stroke));

                    if (dOuter > 1.2f)
                    {
                        px[y * w + x] = Color.clear;
                    }
                    else if (dInner <= 0f)
                    {
                        px[y * w + x] = fillColor;
                    }
                    else if (dOuter <= 0f)
                    {
                        px[y * w + x] = borderColor;
                    }
                    else
                    {
                        float a = Mathf.Clamp01(1f - dOuter / 1.2f);
                        px[y * w + x] = new Color(borderColor.r / 255f, borderColor.g / 255f, borderColor.b / 255f, a);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateRoundedOutline(int w, int h, float radius, float stroke, Color32 borderColor)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            float margin = 2f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dOuter = DistanceToRoundedRect(x, y, margin, margin, w - margin * 2f, h - margin * 2f, radius);
                    float dInner = DistanceToRoundedRect(x, y, margin + stroke, margin + stroke, w - (margin + stroke) * 2f, h - (margin + stroke) * 2f, Mathf.Max(2f, radius - stroke));

                    if (dOuter > 1.2f || dInner < -1.2f)
                    {
                        px[y * w + x] = Color.clear;
                    }
                    else if (dOuter <= 0f && dInner >= 0f)
                    {
                        px[y * w + x] = borderColor;
                    }
                    else if (dOuter > 0f)
                    {
                        float a = Mathf.Clamp01(1f - dOuter / 1.2f);
                        px[y * w + x] = new Color(borderColor.r / 255f, borderColor.g / 255f, borderColor.b / 255f, a);
                    }
                    else
                    {
                        float a = Mathf.Clamp01(1f - (-dInner) / 1.2f);
                        px[y * w + x] = new Color(borderColor.r / 255f, borderColor.g / 255f, borderColor.b / 255f, a);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateSolidRoundedRect(int w, int h, float radius, Color32 color)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            float margin = 2f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = DistanceToRoundedRect(x, y, margin, margin, w - margin * 2f, h - margin * 2f, radius);
                    if (d <= 0f)
                    {
                        px[y * w + x] = color;
                    }
                    else if (d <= 1.2f)
                    {
                        float a = Mathf.Clamp01(1f - d / 1.2f);
                        px[y * w + x] = new Color(color.r / 255f, color.g / 255f, color.b / 255f, a);
                    }
                    else
                    {
                        px[y * w + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateBorderedCircle(int size, float stroke, Color32 borderColor, Color32 fillColor)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = cx - 2f;
            float rInner = rOuter - stroke;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (dist > rOuter + 1.2f)
                    {
                        px[y * size + x] = Color.clear;
                    }
                    else if (dist <= rInner)
                    {
                        px[y * size + x] = fillColor;
                    }
                    else if (dist <= rOuter)
                    {
                        px[y * size + x] = borderColor;
                    }
                    else
                    {
                        float a = Mathf.Clamp01(1f - (dist - rOuter) / 1.2f);
                        px[y * size + x] = new Color(borderColor.r / 255f, borderColor.g / 255f, borderColor.b / 255f, a);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateCircleOutline(int size, float stroke, Color32 borderColor)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float rOuter = cx - 2f;
            float rInner = rOuter - stroke;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (dist > rOuter + 1.2f || dist < rInner - 1.2f)
                    {
                        px[y * size + x] = Color.clear;
                    }
                    else if (dist <= rOuter && dist >= rInner)
                    {
                        px[y * size + x] = borderColor;
                    }
                    else if (dist > rOuter)
                    {
                        float a = Mathf.Clamp01(1f - (dist - rOuter) / 1.2f);
                        px[y * size + x] = new Color(borderColor.r / 255f, borderColor.g / 255f, borderColor.b / 255f, a);
                    }
                    else
                    {
                        float a = Mathf.Clamp01(1f - (rInner - dist) / 1.2f);
                        px[y * size + x] = new Color(borderColor.r / 255f, borderColor.g / 255f, borderColor.b / 255f, a);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateSolidCircle(int size, Color32 color)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            float r = cx - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (dist <= r)
                    {
                        px[y * size + x] = color;
                    }
                    else if (dist <= r + 1.2f)
                    {
                        float a = Mathf.Clamp01(1f - (dist - r) / 1.2f);
                        px[y * size + x] = new Color(color.r / 255f, color.g / 255f, color.b / 255f, a);
                    }
                    else
                    {
                        px[y * size + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateTrafficLightLogoTexture()
        {
            int w = 72, h = 180;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

            Color32 housing = ThemeColors.DarkSlate;
            Color32 border = ThemeColors.WarmGold;
            Color32 red = ThemeColors.Crimson;
            Color32 amber = ThemeColors.Amber;
            Color32 green = ThemeColors.Emerald;

            float radius = 34f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dOuter = DistanceToRoundedRect(x, y, 2f, 2f, w - 4f, h - 4f, radius);
                    float dInner = DistanceToRoundedRect(x, y, 5f, 5f, w - 10f, h - 10f, Mathf.Max(2f, radius - 3f));
                    if (dInner <= 0f) px[y * w + x] = housing;
                    else if (dOuter <= 0f) px[y * w + x] = border;
                    else if (dOuter <= 1.2f) px[y * w + x] = new Color(border.r / 255f, border.g / 255f, border.b / 255f, Mathf.Clamp01(1f - dOuter / 1.2f));
                }
            }

            float cx = w * 0.5f;
            float lightRadius = 18f;
            float[] lightY = { 135f, 90f, 45f };
            Color32[] lightColors = { red, amber, green };

            for (int l = 0; l < 3; l++)
            {
                float ly = lightY[l];
                Color32 col = lightColors[l];
                for (int y = Mathf.FloorToInt(ly - lightRadius - 2f); y <= Mathf.CeilToInt(ly + lightRadius + 2f); y++)
                {
                    for (int x = Mathf.FloorToInt(cx - lightRadius - 2f); x <= Mathf.CeilToInt(cx + lightRadius + 2f); x++)
                    {
                        if (x < 0 || x >= w || y < 0 || y >= h) continue;
                        float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, ly));
                        if (dist <= lightRadius)
                        {
                            px[y * w + x] = col;
                        }
                        else if (dist <= lightRadius + 1.2f)
                        {
                            float a = Mathf.Clamp01(1f - (dist - lightRadius) / 1.2f);
                            px[y * w + x] = Color.Lerp(housing, col, a);
                        }
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateSoundIconTexture()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;
            Color32 fill = Color.white;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (x >= 14 && x <= 24 && y >= 22 && y <= 42)
                    {
                        px[y * size + x] = fill;
                    }
                    float coneX = x - 24;
                    if (coneX >= 0 && coneX <= 14)
                    {
                        float halfH = 10f + coneX * 1.2f;
                        if (Mathf.Abs(y - 32) <= halfH)
                        {
                            px[y * size + x] = fill;
                        }
                    }
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(28, 32));
                    if ((dist >= 16 && dist <= 20 && Mathf.Abs(y - 32) <= 14 && x > 38) ||
                        (dist >= 24 && dist <= 28 && Mathf.Abs(y - 32) <= 20 && x > 44))
                    {
                        px[y * size + x] = fill;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateCitySkylineTexture() =>
            GenerateCitySkylineTexture(ThemeColors.DarkSlate, new Color32(0xFA, 0xCC, 0x15, 0x45));

        public static Texture2D GeneratePinkSkylineTexture() =>
            GenerateCitySkylineTexture(new Color32(0xF5, 0x9E, 0xC2, 0xFF), new Color32(0xFF, 0xFD, 0xFD, 0xC8));

        public static Texture2D GenerateCitySkylineTexture(Color32 buildingCol, Color32 windowCol)
        {
            int w = 1920, h = 340;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

            var buildings = new (int x, int width, int height)[]
            {
                (0, 110, 200), (120, 95, 270), (225, 115, 180), (350, 90, 240), (450, 110, 140), (570, 90, 190),
                (670, 85, 95), (765, 80, 85), (855, 95, 75), (960, 90, 70), (1060, 85, 80), (1155, 90, 95),
                (1255, 90, 180), (1355, 100, 260), (1465, 90, 150), (1565, 110, 240), (1685, 95, 190), (1790, 130, 230)
            };

            foreach (var b in buildings)
            {
                int x0 = Mathf.Clamp(b.x, 0, w - 1);
                int x1 = Mathf.Clamp(b.x + b.width, 0, w);
                int yMax = Mathf.Clamp(b.height, 0, h);

                for (int y = 0; y < yMax; y++)
                {
                    for (int x = x0; x < x1; x++)
                    {
                        bool isWindow = (x > x0 + 14 && x < x1 - 14 && y > 18 && y < yMax - 18) &&
                                        ((x - x0) % 24 >= 8 && (x - x0) % 24 <= 16) &&
                                        (y % 28 >= 10 && y % 28 <= 20) &&
                                        (((x / 24) + (y / 28)) % 3 != 0);
                        px[y * w + x] = isWindow ? windowCol : buildingCol;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateRoadStripTexture() =>
            GenerateRoadStripTexture(ThemeColors.DarkSlate, ThemeColors.WarmGold, new Color32(0x38, 0xBD, 0xF8, 0xAA));

        public static Texture2D GeneratePinkRoadStripTexture() =>
            GenerateRoadStripTexture(ThemeColors.MenuRoadPlum, ThemeColors.MenuSnowWhite, ThemeColors.MenuCandyPink);

        public static Texture2D GenerateLightPastelRoadStripTexture() =>
            GenerateRoadStripTexture(new Color32(0xE2, 0xE8, 0xF0, 0xFF), ThemeColors.MenuSnowWhite, ThemeColors.MenuRoseOutline);

        public static Texture2D GenerateRoadStripTexture(Color32 roadCol, Color32 dashCol, Color32 curbCol)
        {
            int w = 1920, h = 90;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];

            for (int i = 0; i < px.Length; i++) px[i] = roadCol;

            // Crisp top curb accent line
            for (int y = h - 3; y < h; y++)
            {
                for (int x = 0; x < w; x++) px[y * w + x] = curbCol;
            }

            // Dashed centerline
            int dashLen = 60;
            int gap = 40;
            int period = dashLen + gap;
            for (int y = 41; y < 49; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((x % period) < dashLen)
                    {
                        px[y * w + x] = dashCol;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateCuteSideCar(Color32 bodyColor)
        {
            int w = 120, h = 60;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

            Color32 outline = ThemeColors.DarkSlate;
            Color32 windowCol = ThemeColors.SkyBlue;
            Color32 wheelCol = ThemeColors.DarkSlate;
            Color32 rimCol = ThemeColors.PureWhite;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dCabin = DistanceToRoundedRect(x, y, 32f, 30f, 56f, 22f, 10f);
                    float dBody = DistanceToRoundedRect(x, y, 10f, 14f, 100f, 24f, 10f);

                    if (dCabin <= 0f || dBody <= 0f)
                    {
                        px[y * w + x] = bodyColor;
                    }
                    else if (dCabin <= 3f || dBody <= 3f)
                    {
                        px[y * w + x] = outline;
                    }
                }
            }

            for (int y = 35; y <= 48; y++)
            {
                for (int x = 40; x <= 56; x++) px[y * w + x] = windowCol;
                for (int x = 62; x <= 78; x++) px[y * w + x] = windowCol;
            }

            float[] wheelX = { 32f, 88f };
            for (int wh = 0; wh < 2; wh++)
            {
                float cx = wheelX[wh];
                float cy = 14f;
                for (int y = 0; y < 28; y++)
                {
                    for (int x = Mathf.FloorToInt(cx - 15); x <= Mathf.CeilToInt(cx + 15); x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                        if (dist <= 6f) px[y * w + x] = rimCol;
                        else if (dist <= 12f) px[y * w + x] = wheelCol;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateSpeechBubbleTexture()
        {
            return GenerateSolidRoundedRect(128, 96, 22f, Color.white);
        }

        public static Texture2D GenerateSpeedLimitSignTexture()
        {
            int size = 96;
            return GenerateBorderedCircle(size, 9f, ThemeColors.Crimson, Color.white);
        }

        public static Texture2D GenerateDoubleRingTexture()
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            float cx = size * 0.5f;
            float cy = size * 0.5f;

            Color32 dark = ThemeColors.DarkSlate;
            Color32 gold = ThemeColors.WarmGold;

            float rOuterBorder = 60f;
            float rGoldOuter = 57f;
            float rGoldInner = 46f;
            float rInnerBorder = 43f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (dist > rOuterBorder + 1.2f || dist < rInnerBorder - 1.2f)
                    {
                        px[y * size + x] = Color.clear;
                    }
                    else if (dist >= rGoldInner && dist <= rGoldOuter)
                    {
                        px[y * size + x] = gold;
                    }
                    else if (dist <= rOuterBorder && dist >= rInnerBorder)
                    {
                        px[y * size + x] = dark;
                    }
                    else if (dist > rOuterBorder)
                    {
                        float a = Mathf.Clamp01(1f - (dist - rOuterBorder) / 1.2f);
                        px[y * size + x] = new Color(gold.r / 255f, gold.g / 255f, gold.b / 255f, a);
                    }
                    else
                    {
                        float a = Mathf.Clamp01(1f - (rInnerBorder - dist) / 1.2f);
                        px[y * size + x] = new Color(dark.r / 255f, dark.g / 255f, dark.b / 255f, a);
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static float DistanceToRoundedRect(float px, float py, float rx, float ry, float rw, float rh, float radius)
        {
            float cx = Mathf.Clamp(px, rx + radius, rx + rw - radius);
            float cy = Mathf.Clamp(py, ry + radius, ry + rh - radius);
            float dx = px - cx;
            float dy = py - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - radius;
        }

        private static float DistToSegment(float px, float py, float x1, float y1, float x2, float y2)
        {
            float dx = x2 - x1;
            float dy = y2 - y1;
            float l2 = dx * dx + dy * dy;
            if (l2 <= 0.0001f)
            {
                float sx = px - x1;
                float sy = py - y1;
                return Mathf.Sqrt(sx * sx + sy * sy);
            }
            float t = Mathf.Clamp01(((px - x1) * dx + (py - y1) * dy) / l2);
            float projx = x1 + t * dx;
            float projy = y1 + t * dy;
            float ex = px - projx;
            float ey = py - projy;
            return Mathf.Sqrt(ex * ex + ey * ey);
        }

        private static Texture2D GenerateCheckIconTexture()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Color32 fill = Color.white;
            float radius = 4.8f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d1 = DistToSegment(x, y, 14f, 30f, 26f, 16f);
                    float d2 = DistToSegment(x, y, 26f, 16f, 50f, 48f);
                    float d = Mathf.Min(d1, d2);

                    if (d <= radius) px[y * size + x] = fill;
                    else if (d <= radius + 1.2f) px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - (d - radius) / 1.2f) * 255));
                    else px[y * size + x] = Color.clear;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCrossIconTexture()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Color32 fill = Color.white;
            float radius = 4.8f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d1 = DistToSegment(x, y, 18f, 18f, 46f, 46f);
                    float d2 = DistToSegment(x, y, 18f, 46f, 46f, 18f);
                    float d = Mathf.Min(d1, d2);

                    if (d <= radius) px[y * size + x] = fill;
                    else if (d <= radius + 1.2f) px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - (d - radius) / 1.2f) * 255));
                    else px[y * size + x] = Color.clear;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
