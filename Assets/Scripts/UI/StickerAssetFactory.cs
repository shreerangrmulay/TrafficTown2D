using System;
using System.IO;
using UnityEngine;

namespace TrafficTown2D.UI
{
    /// <summary>
    /// Factory for procedural "sticker" style sprites matching the exact spec:
    /// - 4px solid Ink borders (3px for small chips/bars)
    /// - Hard drop shadows (0 blur, pure Ink)
    /// - Clean rounded corners (cards 24px, buttons 24-30px, pills fully round)
    /// - Flat, bold graphics: Traffic light logo, sound button, dipping skyline, cute cars, road strip.
    /// </summary>
    public static class StickerAssetFactory
    {
        private static string ArtDir => Application.isEditor ? "Assets/Art" : Path.Combine(Application.dataPath, "Art");

        private static Sprite cachedButtonPrimary;
        private static Sprite cachedButtonSecondary;
        private static Sprite cachedButtonShadow;
        private static Sprite cachedCard;
        private static Sprite cachedCardShadow;
        private static Sprite cachedPill;
        private static Sprite cachedChip;
        private static Sprite cachedCircle;
        private static Sprite cachedCircleShadow;
        private static Sprite cachedKeyCap;
        private static Sprite cachedKeyCapShadow;
        private static Sprite cachedProgressTrack;
        private static Sprite cachedProgressFill;
        private static Sprite cachedTrafficLight;
        private static Sprite cachedSoundIcon;
        private static Sprite cachedCitySkyline;
        private static Sprite cachedRoadStrip;
        private static Sprite cachedCuteCarPurple;
        private static Sprite cachedCuteCarWhite;
        private static Sprite cachedSpeechBubble;
        private static Sprite cachedSpeedLimitSign;
        private static Sprite cachedCheckIcon;
        private static Sprite cachedCrossIcon;
        private static Sprite cachedDoubleRing;

        public static Sprite GetDoubleRing()
        {
            if (cachedDoubleRing != null) return cachedDoubleRing;
            string path = Path.Combine(ArtDir, "sticker_double_ring.png");
            cachedDoubleRing = LoadOrCreate(path, GenerateDoubleRingTexture, Vector4.zero);
            return cachedDoubleRing;
        }

        public static Sprite GetButtonPrimary()
        {
            if (cachedButtonPrimary != null) return cachedButtonPrimary;
            string path = Path.Combine(ArtDir, "sticker_btn_primary.png");
            cachedButtonPrimary = LoadOrCreate(path, () => GenerateBorderedRoundedRect(128, 128, 30f, 5f, ThemeColors.Ink, Color.white), new Vector4(36, 36, 36, 36));
            return cachedButtonPrimary;
        }

        public static Sprite GetButtonSecondary()
        {
            if (cachedButtonSecondary != null) return cachedButtonSecondary;
            string path = Path.Combine(ArtDir, "sticker_btn_secondary.png");
            cachedButtonSecondary = LoadOrCreate(path, () => GenerateBorderedRoundedRect(128, 128, 24f, 5f, ThemeColors.Ink, Color.white), new Vector4(32, 32, 32, 32));
            return cachedButtonSecondary;
        }

        public static Sprite GetButtonShadow()
        {
            if (cachedButtonShadow != null) return cachedButtonShadow;
            string path = Path.Combine(ArtDir, "sticker_btn_shadow.png");
            cachedButtonShadow = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 128, 26f, ThemeColors.Ink), new Vector4(32, 32, 32, 32));
            return cachedButtonShadow;
        }

        public static Sprite GetCard()
        {
            if (cachedCard != null) return cachedCard;
            string path = Path.Combine(ArtDir, "sticker_card.png");
            cachedCard = LoadOrCreate(path, () => GenerateBorderedRoundedRect(128, 128, 24f, 5f, ThemeColors.Ink, Color.white), new Vector4(32, 32, 32, 32));
            return cachedCard;
        }

        public static Sprite GetCardShadow()
        {
            if (cachedCardShadow != null) return cachedCardShadow;
            string path = Path.Combine(ArtDir, "sticker_card_shadow.png");
            cachedCardShadow = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 128, 24f, ThemeColors.Ink), new Vector4(32, 32, 32, 32));
            return cachedCardShadow;
        }

        public static Sprite GetPill()
        {
            if (cachedPill != null) return cachedPill;
            string path = Path.Combine(ArtDir, "sticker_pill.png");
            cachedPill = LoadOrCreate(path, () => GenerateBorderedRoundedRect(128, 64, 30f, 4f, ThemeColors.Ink, Color.white), new Vector4(32, 28, 32, 28));
            return cachedPill;
        }

        public static Sprite GetChip()
        {
            if (cachedChip != null) return cachedChip;
            string path = Path.Combine(ArtDir, "sticker_chip.png");
            cachedChip = LoadOrCreate(path, () => GenerateBorderedRoundedRect(96, 64, 18f, 4f, ThemeColors.Ink, Color.white), new Vector4(24, 24, 24, 24));
            return cachedChip;
        }

        public static Sprite GetCircle()
        {
            if (cachedCircle != null) return cachedCircle;
            string path = Path.Combine(ArtDir, "sticker_circle.png");
            cachedCircle = LoadOrCreate(path, () => GenerateBorderedCircle(128, 5f, ThemeColors.Ink, Color.white), Vector4.zero);
            return cachedCircle;
        }

        public static Sprite GetCircleShadow()
        {
            if (cachedCircleShadow != null) return cachedCircleShadow;
            string path = Path.Combine(ArtDir, "sticker_circle_shadow.png");
            cachedCircleShadow = LoadOrCreate(path, () => GenerateSolidCircle(128, ThemeColors.Ink), Vector4.zero);
            return cachedCircleShadow;
        }

        public static Sprite GetKeyCap()
        {
            if (cachedKeyCap != null) return cachedKeyCap;
            string path = Path.Combine(ArtDir, "sticker_keycap.png");
            cachedKeyCap = LoadOrCreate(path, () => GenerateBorderedRoundedRect(64, 64, 12f, 4f, ThemeColors.Ink, Color.white), new Vector4(16, 16, 16, 16));
            return cachedKeyCap;
        }

        public static Sprite GetKeyCapShadow()
        {
            if (cachedKeyCapShadow != null) return cachedKeyCapShadow;
            string path = Path.Combine(ArtDir, "sticker_keycap_shadow.png");
            cachedKeyCapShadow = LoadOrCreate(path, () => GenerateSolidRoundedRect(64, 64, 12f, ThemeColors.Ink), new Vector4(16, 16, 16, 16));
            return cachedKeyCapShadow;
        }

        public static Sprite GetProgressTrack()
        {
            if (cachedProgressTrack != null) return cachedProgressTrack;
            string path = Path.Combine(ArtDir, "sticker_progress_track.png");
            cachedProgressTrack = LoadOrCreate(path, () => GenerateBorderedRoundedRect(128, 32, 14f, 4f, ThemeColors.Ink, Color.white), new Vector4(16, 12, 16, 12));
            return cachedProgressTrack;
        }

        public static Sprite GetProgressFill()
        {
            if (cachedProgressFill != null) return cachedProgressFill;
            string path = Path.Combine(ArtDir, "sticker_progress_fill.png");
            cachedProgressFill = LoadOrCreate(path, () => GenerateSolidRoundedRect(128, 32, 14f, Color.white), new Vector4(16, 12, 16, 12));
            return cachedProgressFill;
        }

        public static Sprite GetTrafficLightLogo()
        {
            if (cachedTrafficLight != null) return cachedTrafficLight;
            string path = Path.Combine(ArtDir, "sticker_traffic_light.png");
            cachedTrafficLight = LoadOrCreate(path, GenerateTrafficLightLogoTexture, Vector4.zero);
            return cachedTrafficLight;
        }

        public static Sprite GetSoundIcon()
        {
            if (cachedSoundIcon != null) return cachedSoundIcon;
            string path = Path.Combine(ArtDir, "sticker_sound_icon.png");
            cachedSoundIcon = LoadOrCreate(path, GenerateSoundIconTexture, Vector4.zero);
            return cachedSoundIcon;
        }

        public static Sprite GetCitySkyline()
        {
            if (cachedCitySkyline != null) return cachedCitySkyline;
            string path = Path.Combine(ArtDir, "sticker_city_skyline.png");
            cachedCitySkyline = LoadOrCreate(path, GenerateCitySkylineTexture, Vector4.zero);
            return cachedCitySkyline;
        }

        public static Sprite GetRoadStrip()
        {
            if (cachedRoadStrip != null) return cachedRoadStrip;
            string path = Path.Combine(ArtDir, "sticker_road_strip.png");
            cachedRoadStrip = LoadOrCreate(path, GenerateRoadStripTexture, Vector4.zero);
            return cachedRoadStrip;
        }

        public static Sprite GetCuteCarPurple()
        {
            if (cachedCuteCarPurple != null) return cachedCuteCarPurple;
            string path = Path.Combine(ArtDir, "sticker_car_purple.png");
            cachedCuteCarPurple = LoadOrCreate(path, () => GenerateCuteSideCar(ThemeColors.Purple), Vector4.zero);
            return cachedCuteCarPurple;
        }

        public static Sprite GetCuteCarWhite()
        {
            if (cachedCuteCarWhite != null) return cachedCuteCarWhite;
            string path = Path.Combine(ArtDir, "sticker_car_white.png");
            cachedCuteCarWhite = LoadOrCreate(path, () => GenerateCuteSideCar(Color.white), Vector4.zero);
            return cachedCuteCarWhite;
        }

        public static Sprite GetSpeechBubble()
        {
            if (cachedSpeechBubble != null) return cachedSpeechBubble;
            string path = Path.Combine(ArtDir, "sticker_speech_bubble.png");
            cachedSpeechBubble = LoadOrCreate(path, GenerateSpeechBubbleTexture, new Vector4(24, 24, 24, 24));
            return cachedSpeechBubble;
        }

        public static Sprite GetSpeedLimitSign()
        {
            if (cachedSpeedLimitSign != null) return cachedSpeedLimitSign;
            string path = Path.Combine(ArtDir, "sticker_speed_limit_sign.png");
            cachedSpeedLimitSign = LoadOrCreate(path, GenerateSpeedLimitSignTexture, Vector4.zero);
            return cachedSpeedLimitSign;
        }

        public static Sprite GetCheckIcon()
        {
            if (cachedCheckIcon != null) return cachedCheckIcon;
            string path = Path.Combine(ArtDir, "sticker_check_icon.png");
            cachedCheckIcon = LoadOrCreate(path, GenerateCheckIconTexture, Vector4.zero);
            return cachedCheckIcon;
        }

        public static Sprite GetCrossIcon()
        {
            if (cachedCrossIcon != null) return cachedCrossIcon;
            string path = Path.Combine(ArtDir, "sticker_cross_icon.png");
            cachedCrossIcon = LoadOrCreate(path, GenerateCrossIconTexture, Vector4.zero);
            return cachedCrossIcon;
        }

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
            // Vertical pill housing with 3 lights: Red, Amber, Green
            int w = 72, h = 180;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

            Color32 ink = ThemeColors.Ink;
            Color32 red = ThemeColors.StopRed;
            Color32 amber = ThemeColors.Amber;
            Color32 green = ThemeColors.GoGreen;

            // Draw rounded pill housing (Ink)
            float radius = 34f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = DistanceToRoundedRect(x, y, 2f, 2f, w - 4f, h - 4f, radius);
                    if (d <= 0f) px[y * w + x] = ink;
                    else if (d <= 1.2f) px[y * w + x] = new Color(ink.r / 255f, ink.g / 255f, ink.b / 255f, Mathf.Clamp01(1f - d / 1.2f));
                }
            }

            // Draw 3 circle lights
            float cx = w * 0.5f;
            float lightRadius = 18f;
            float[] lightY = { 135f, 90f, 45f }; // Top=Red, Middle=Amber, Bottom=Green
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
                            px[y * w + x] = Color.Lerp(ink, col, a);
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
            // Crisp speaker icon in Ink
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;
            Color32 ink = ThemeColors.Ink;

            // Speaker cone & sound waves
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Back box of speaker
                    if (x >= 14 && x <= 24 && y >= 22 && y <= 42)
                    {
                        px[y * size + x] = ink;
                    }
                    // Triangular cone
                    float coneX = x - 24;
                    if (coneX >= 0 && coneX <= 14)
                    {
                        float halfH = 10f + coneX * 1.2f;
                        if (Mathf.Abs(y - 32) <= halfH)
                        {
                            px[y * size + x] = ink;
                        }
                    }
                    // Sound waves
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(28, 32));
                    if ((dist >= 16 && dist <= 20 && Mathf.Abs(y - 32) <= 14 && x > 38) ||
                        (dist >= 24 && dist <= 28 && Mathf.Abs(y - 32) <= 20 && x > 44))
                    {
                        px[y * size + x] = ink;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateCitySkylineTexture()
        {
            // Black city skyline that dips in the center so it never touches buttons
            int w = 1920, h = 340;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;
            Color32 ink = ThemeColors.Ink;

            // Building blocks: (startX, width, height)
            var buildings = new (int x, int width, int height)[]
            {
                // Left side buildings (tall & medium)
                (0, 110, 200),
                (120, 95, 270),
                (225, 115, 180),
                (350, 90, 240),
                (450, 110, 140),
                (570, 90, 190),

                // Center dip (under 3 stacked buttons: X = 680 to 1240)
                (670, 85, 95),
                (765, 80, 85),
                (855, 95, 75),
                (960, 90, 70),
                (1060, 85, 80),
                (1155, 90, 95),

                // Right side buildings (rises back up to tall & medium)
                (1255, 90, 180),
                (1355, 100, 260),
                (1465, 90, 150),
                (1565, 110, 240),
                (1685, 95, 190),
                (1790, 130, 230)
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
                        px[y * w + x] = ink;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateRoadStripTexture()
        {
            // Black road strip with yellow dashes
            int w = 1920, h = 90;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            Color32 ink = ThemeColors.Ink;
            Color32 yellow = ThemeColors.SunYellow;

            // Fill black road
            for (int i = 0; i < px.Length; i++) px[i] = ink;

            // Dashed yellow centerline (dash length 60, gap 40, height 8)
            int dashLen = 60;
            int gap = 40;
            int period = dashLen + gap;
            int dashY0 = 41;
            int dashY1 = 49;

            for (int y = dashY0; y < dashY1; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int rem = x % period;
                    if (rem < dashLen)
                    {
                        px[y * w + x] = yellow;
                    }
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateCuteSideCar(Color32 bodyColor)
        {
            // Cute 2D side-view car (width 120, height 60)
            int w = 120, h = 60;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

            Color32 ink = ThemeColors.Ink;
            Color32 windowCol = Color.white;
            Color32 wheelCol = ThemeColors.Ink;
            Color32 rimCol = Color.white;

            // Body lower rect (x: 10 to 110, y: 15 to 35)
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Cabin roof (x: 35 to 85, y: 35 to 52, rounded)
                    float dCabin = DistanceToRoundedRect(x, y, 32f, 30f, 56f, 22f, 10f);
                    // Main body
                    float dBody = DistanceToRoundedRect(x, y, 10f, 14f, 100f, 24f, 10f);

                    if (dCabin <= 0f || dBody <= 0f)
                    {
                        px[y * w + x] = bodyColor;
                    }
                    else if (dCabin <= 3f || dBody <= 3f)
                    {
                        px[y * w + x] = ink;
                    }
                }
            }

            // Windows (cabin interior)
            for (int y = 35; y <= 48; y++)
            {
                for (int x = 40; x <= 56; x++) px[y * w + x] = windowCol; // left window
                for (int x = 62; x <= 78; x++) px[y * w + x] = windowCol; // right window
            }

            // Wheels (circles at x=32 and x=88, y=14, radius 13)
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
            int w = 128, h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

            Color32 ink = ThemeColors.Ink;
            Color32 purple = ThemeColors.Purple;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dOuter = DistanceToRoundedRect(x, y, 4f, 16f, w - 8f, h - 20f, 22f);
                    float dInner = DistanceToRoundedRect(x, y, 8f, 20f, w - 16f, h - 28f, 18f);

                    if (dInner <= 0f) px[y * w + x] = purple;
                    else if (dOuter <= 0f) px[y * w + x] = ink;
                }
            }

            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public static Texture2D GenerateSpeedLimitSignTexture()
        {
            // White circle with 8px red border
            int size = 96;
            return GenerateBorderedCircle(size, 9f, ThemeColors.StopRed, Color.white);
        }

        public static Texture2D GenerateDoubleRingTexture()
        {
            // Circular double ring: outer 4px Ink border, Sun Yellow ring, inner 4px Ink border
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            float cx = size * 0.5f;
            float cy = size * 0.5f;

            Color32 ink = ThemeColors.Ink;
            Color32 yellow = ThemeColors.SunYellow;

            float rOuterBorder = 60f;
            float rYellowOuter = 55f;
            float rYellowInner = 47f;
            float rInnerBorder = 42f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (dist > rOuterBorder + 1.2f || dist < rInnerBorder - 1.2f)
                    {
                        px[y * size + x] = Color.clear;
                    }
                    else if (dist >= rYellowInner && dist <= rYellowOuter)
                    {
                        px[y * size + x] = yellow;
                    }
                    else if (dist <= rOuterBorder && dist >= rInnerBorder)
                    {
                        px[y * size + x] = ink;
                    }
                    else if (dist > rOuterBorder)
                    {
                        float a = Mathf.Clamp01(1f - (dist - rOuterBorder) / 1.2f);
                        px[y * size + x] = new Color(ink.r / 255f, ink.g / 255f, ink.b / 255f, a);
                    }
                    else
                    {
                        float a = Mathf.Clamp01(1f - (rInnerBorder - dist) / 1.2f);
                        px[y * size + x] = new Color(ink.r / 255f, ink.g / 255f, ink.b / 255f, a);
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
            Color32 checkColor = ThemeColors.GoGreen;
            float radius = 4.8f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d1 = DistToSegment(x, y, 14f, 30f, 26f, 16f);
                    float d2 = DistToSegment(x, y, 26f, 16f, 50f, 48f);
                    float d = Mathf.Min(d1, d2);

                    if (d <= radius)
                    {
                        px[y * size + x] = checkColor;
                    }
                    else if (d <= radius + 1.2f)
                    {
                        float a = Mathf.Clamp01(1f - (d - radius) / 1.2f);
                        px[y * size + x] = new Color32(checkColor.r, checkColor.g, checkColor.b, (byte)(a * 255));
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

        private static Texture2D GenerateCrossIconTexture()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            Color32 crossColor = ThemeColors.StopRed;
            float radius = 4.8f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d1 = DistToSegment(x, y, 18f, 18f, 46f, 46f);
                    float d2 = DistToSegment(x, y, 18f, 46f, 46f, 18f);
                    float d = Mathf.Min(d1, d2);

                    if (d <= radius)
                    {
                        px[y * size + x] = crossColor;
                    }
                    else if (d <= radius + 1.2f)
                    {
                        float a = Mathf.Clamp01(1f - (d - radius) / 1.2f);
                        px[y * size + x] = new Color32(crossColor.r, crossColor.g, crossColor.b, (byte)(a * 255));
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
    }
}
