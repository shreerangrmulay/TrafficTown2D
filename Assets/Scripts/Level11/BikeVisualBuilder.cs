using UnityEngine;
using TrafficTown2D.Player;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level11
{
    /// <summary>
    /// Shared procedural builder for a detailed top-down 2D motorcycle/scooter visual assembly
    /// with anchored handlebar/tail indicator emitters, rider/pillion silhouettes, and helmet toggles.
    /// Used across Levels 11, 12, 13, and 14 for consistent crisp visuals.
    /// </summary>
    public static class BikeVisualBuilder
    {
        private static Sprite whiteQuadSprite;
        private static Sprite circleSprite;

        public static void BuildMotorcycleVisuals(
            GameObject bikeGo,
            BikeController bikeController,
            bool includePillion,
            out GameObject riderHelmet,
            out GameObject riderBare,
            out GameObject pillionBody,
            out GameObject pillionHelmet,
            out GameObject pillionBare)
        {
            Sprite sq = GetWhiteQuadSprite();
            Sprite ci = GetCircleSprite();

            // Ground shadow
            CreatePart(bikeGo.transform, "Shadow", new Vector3(0.06f, -0.06f, 0f), new Vector2(0.64f, 1.56f), new Color(0f, 0f, 0f, 0.34f), 2, sq);

            // Front & Rear Black Rubber Tires with subtle grey tread bars
            CreatePart(bikeGo.transform, "FrontTire", new Vector3(0f, 0.62f, 0f), new Vector2(0.21f, 0.44f), new Color32(0x16, 0x16, 0x16, 0xFF), 3, sq);
            CreatePart(bikeGo.transform, "FrontTread1", new Vector3(0f, 0.68f, 0f), new Vector2(0.18f, 0.05f), new Color32(0x3E, 0x43, 0x4A, 0xFF), 4, sq);
            CreatePart(bikeGo.transform, "FrontTread2", new Vector3(0f, 0.56f, 0f), new Vector2(0.18f, 0.05f), new Color32(0x3E, 0x43, 0x4A, 0xFF), 4, sq);

            CreatePart(bikeGo.transform, "RearTire", new Vector3(0f, -0.60f, 0f), new Vector2(0.24f, 0.46f), new Color32(0x16, 0x16, 0x16, 0xFF), 3, sq);
            CreatePart(bikeGo.transform, "RearTread1", new Vector3(0f, -0.54f, 0f), new Vector2(0.20f, 0.05f), new Color32(0x3E, 0x43, 0x4A, 0xFF), 4, sq);
            CreatePart(bikeGo.transform, "RearTread2", new Vector3(0f, -0.66f, 0f), new Vector2(0.20f, 0.05f), new Color32(0x3E, 0x43, 0x4A, 0xFF), 4, sq);

            // Metallic Front Fork & Mudguard Fender
            CreatePart(bikeGo.transform, "FrontForkL", new Vector3(-0.12f, 0.52f, 0f), new Vector2(0.06f, 0.28f), new Color32(0xC0, 0xC6, 0xCF, 0xFF), 5, sq);
            CreatePart(bikeGo.transform, "FrontForkR", new Vector3(0.12f, 0.52f, 0f), new Vector2(0.06f, 0.28f), new Color32(0xC0, 0xC6, 0xCF, 0xFF), 5, sq);
            CreatePart(bikeGo.transform, "FrontFender", new Vector3(0f, 0.56f, 0f), new Vector2(0.24f, 0.20f), new Color32(0x28, 0x5C, 0xC4, 0xFF), 5, sq);

            // Side Chrome Exhaust Pipe & Heat Shield
            CreatePart(bikeGo.transform, "ExhaustPipe", new Vector3(0.25f, -0.44f, 0f), new Vector2(0.09f, 0.62f), new Color32(0xB8, 0xBE, 0xC7, 0xFF), 4, sq);
            CreatePart(bikeGo.transform, "ExhaustTip", new Vector3(0.25f, -0.74f, 0f), new Vector2(0.08f, 0.10f), new Color32(0x24, 0x26, 0x2B, 0xFF), 5, sq);

            // Main Dark Chassis Frame
            CreatePart(bikeGo.transform, "ChassisFrame", new Vector3(0f, -0.02f, 0f), new Vector2(0.38f, 1.12f), new Color32(0x22, 0x26, 0x2E, 0xFF), 5, sq);

            // Sculpted Fuel Tank with Racing Accent & Chrome Cap
            CreatePart(bikeGo.transform, "FuelTank", new Vector3(0f, 0.22f, 0f), new Vector2(0.46f, 0.42f), new Color32(0x25, 0x63, 0xEB, 0xFF), 6, ci);
            CreatePart(bikeGo.transform, "TankStripe", new Vector3(0f, 0.22f, 0f), new Vector2(0.12f, 0.36f), ThemeColors.SunYellow, 7, sq);
            CreatePart(bikeGo.transform, "TankCap", new Vector3(0f, 0.26f, 0f), new Vector2(0.10f, 0.10f), new Color32(0xE2, 0xE6, 0xED, 0xFF), 8, ci);

            // Contoured Two-Up Matte Black Seat
            CreatePart(bikeGo.transform, "Seat", new Vector3(0f, -0.22f, 0f), new Vector2(0.36f, 0.66f), new Color32(0x1B, 0x1D, 0x22, 0xFF), 7, sq);

            // Wide Handlebars, Black Grips, & Angled Side Mirrors
            CreatePart(bikeGo.transform, "HandlebarStem", new Vector3(0f, 0.43f, 0f), new Vector2(0.76f, 0.08f), new Color32(0xD2, 0xD6, 0xDE, 0xFF), 8, sq);
            CreatePart(bikeGo.transform, "GripLeft", new Vector3(-0.34f, 0.43f, 0f), new Vector2(0.16f, 0.10f), ThemeColors.Ink, 9, sq);
            CreatePart(bikeGo.transform, "GripRight", new Vector3(0.34f, 0.43f, 0f), new Vector2(0.16f, 0.10f), ThemeColors.Ink, 9, sq);
            CreatePart(bikeGo.transform, "MirrorArmL", new Vector3(-0.30f, 0.48f, 0f), new Vector2(0.12f, 0.04f), new Color32(0x8A, 0x90, 0x99, 0xFF), 8, sq).transform.localRotation = Quaternion.Euler(0f, 0f, -25f);
            CreatePart(bikeGo.transform, "MirrorArmR", new Vector3(0.30f, 0.48f, 0f), new Vector2(0.12f, 0.04f), new Color32(0x8A, 0x90, 0x99, 0xFF), 8, sq).transform.localRotation = Quaternion.Euler(0f, 0f, 25f);
            CreatePart(bikeGo.transform, "MirrorL", new Vector3(-0.35f, 0.52f, 0f), new Vector2(0.13f, 0.08f), new Color32(0x1F, 0x24, 0x2C, 0xFF), 9, sq);
            CreatePart(bikeGo.transform, "MirrorR", new Vector3(0.35f, 0.52f, 0f), new Vector2(0.13f, 0.08f), new Color32(0x1F, 0x24, 0x2C, 0xFF), 9, sq);

            // Bright Headlight Lens + Subtle Forward Beam + Red Tail/Brake Light
            CreatePart(bikeGo.transform, "HeadlightBeam", new Vector3(0f, 1.10f, 0f), new Vector2(0.48f, 0.72f), new Color(1f, 0.96f, 0.70f, 0.18f), 2, ci);
            CreatePart(bikeGo.transform, "HeadlightLens", new Vector3(0f, 0.72f, 0f), new Vector2(0.22f, 0.16f), new Color(1f, 0.98f, 0.78f, 1f), 9, ci);
            SpriteRenderer brakeLightSr = CreatePart(bikeGo.transform, "TailBrakeLight", new Vector3(0f, -0.74f, 0f), new Vector2(0.24f, 0.12f), new Color(0.55f, 0.08f, 0.08f, 1f), 9, sq).GetComponent<SpriteRenderer>();
            if (bikeController != null) bikeController.SetBrakeLight(brakeLightSr);

            // Anchored Amber Indicator Lights on Handlebar Corners & Tail Corners
            CreateIndicatorAnchor(bikeGo.transform, "IndicatorLight_FL", new Vector3(-0.42f, 0.43f, -0.05f), ci);
            CreateIndicatorAnchor(bikeGo.transform, "IndicatorLight_FR", new Vector3(0.42f, 0.43f, -0.05f), ci);
            CreateIndicatorAnchor(bikeGo.transform, "IndicatorLight_RL", new Vector3(-0.24f, -0.70f, -0.05f), ci);
            CreateIndicatorAnchor(bikeGo.transform, "IndicatorLight_RR", new Vector3(0.24f, -0.70f, -0.05f), ci);

            // Rider Silhouette (Shoulders, Forward Arms, Bare Head + Hair / Yellow Helmet + Visor)
            GameObject rider = new GameObject("Rider");
            rider.transform.SetParent(bikeGo.transform, false);
            CreatePart(rider.transform, "ArmLeft", new Vector3(-0.26f, 0.24f, 0f), new Vector2(0.11f, 0.34f), new Color32(0x1E, 0x3A, 0x5F, 0xFF), 10, sq).transform.localRotation = Quaternion.Euler(0f, 0f, -18f);
            CreatePart(rider.transform, "ArmRight", new Vector3(0.26f, 0.24f, 0f), new Vector2(0.11f, 0.34f), new Color32(0x1E, 0x3A, 0x5F, 0xFF), 10, sq).transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            CreatePart(rider.transform, "RiderShoulders", new Vector3(0f, 0.02f, 0f), new Vector2(0.52f, 0.30f), new Color32(0x25, 0x4B, 0x73, 0xFF), 11, sq);

            riderBare = CreatePart(rider.transform, "RiderBareHead", new Vector3(0f, 0.08f, 0f), new Vector2(0.31f, 0.31f), new Color32(0xE0, 0xAD, 0x84, 0xFF), 12, ci);
            CreatePart(riderBare.transform, "Hair", new Vector3(0f, -0.04f, 0f), new Vector2(0.28f, 0.24f), new Color32(0x22, 0x19, 0x14, 0xFF), 13, ci);

            riderHelmet = new GameObject("RiderHelmet");
            riderHelmet.transform.SetParent(rider.transform, false);
            CreatePart(riderHelmet.transform, "Shell", new Vector3(0f, 0.08f, 0f), new Vector2(0.40f, 0.42f), ThemeColors.SunYellow, 12, ci);
            CreatePart(riderHelmet.transform, "Stripe", new Vector3(0f, 0.06f, 0f), new Vector2(0.08f, 0.32f), ThemeColors.Purple, 13, sq);
            CreatePart(riderHelmet.transform, "Visor", new Vector3(0f, 0.23f, 0f), new Vector2(0.28f, 0.11f), ThemeColors.Ink, 14, sq);
            riderHelmet.SetActive(false);

            // Optional Pillion Passenger Silhouette (Level 11)
            if (includePillion)
            {
                pillionBody = new GameObject("Pillion");
                pillionBody.transform.SetParent(bikeGo.transform, false);
                CreatePart(pillionBody.transform, "PillionShoulders", new Vector3(0f, -0.34f, 0f), new Vector2(0.46f, 0.28f), new Color32(0x16, 0xA3, 0x4A, 0xFF), 11, sq);
                pillionBare = CreatePart(pillionBody.transform, "PillionBareHead", new Vector3(0f, -0.32f, 0f), new Vector2(0.29f, 0.29f), new Color32(0xE0, 0xAD, 0x84, 0xFF), 12, ci);
                CreatePart(pillionBare.transform, "Hair", new Vector3(0f, -0.04f, 0f), new Vector2(0.26f, 0.22f), new Color32(0x2B, 0x1C, 0x14, 0xFF), 13, ci);

                pillionHelmet = new GameObject("PillionHelmet");
                pillionHelmet.transform.SetParent(pillionBody.transform, false);
                CreatePart(pillionHelmet.transform, "Shell", new Vector3(0f, -0.32f, 0f), new Vector2(0.38f, 0.40f), ThemeColors.Purple, 12, ci);
                CreatePart(pillionHelmet.transform, "Visor", new Vector3(0f, -0.18f, 0f), new Vector2(0.26f, 0.10f), ThemeColors.Ink, 14, sq);
                pillionHelmet.SetActive(false);
            }
            else
            {
                pillionBody = null;
                pillionHelmet = null;
                pillionBare = null;
            }
        }

        private static void CreateIndicatorAnchor(Transform parent, string name, Vector3 localPos, Sprite sprite)
        {
            if (parent.Find(name) != null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(0.16f, 0.16f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.85f, 0.45f, 0.05f, 0.15f);
            sr.sortingOrder = 16;
        }

        private static GameObject CreatePart(Transform parent, string name, Vector3 localPos, Vector2 scale, Color color, int sortingOrder, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static Sprite GetWhiteQuadSprite()
        {
            if (whiteQuadSprite != null) return whiteQuadSprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            whiteQuadSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return whiteQuadSprite;
        }

        private static Sprite GetCircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            const int s = 48;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(c, c));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((c - d) * 1.6f)));
                }
            }
            tex.Apply();
            circleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return circleSprite;
        }
    }
}
