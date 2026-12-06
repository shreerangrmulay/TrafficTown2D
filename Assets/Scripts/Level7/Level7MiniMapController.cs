using System;
using UnityEngine;
using UnityEngine.UI;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level7
{
    /// <summary>
    /// UI Mini-Map for Level 7 that displays the city road structure with Level 6 color styling:
    /// Dark background, crisp bluish-slate road lines, vibrant GREEN player dot with heading arrow,
    /// and vibrant pulsing YELLOW destination checkpoint dot.
    /// Strictly contained and framed inside the minimap container box with RectMask2D.
    /// </summary>
    public class Level7MiniMapController : MonoBehaviour
    {
        [Header("Map Rectangles")]
        [SerializeField] private RectTransform mapRect;
        [SerializeField] private RectTransform contentContainer;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private RectTransform destinationMarker;

        [Header("World Coordinates Bounds")]
        [SerializeField] private Vector2 worldMin = new Vector2(-46f, -30f);
        [SerializeField] private Vector2 worldMax = new Vector2(46f, 30f);

        [Header("References")]
        [SerializeField] private Level7PlayerCar playerCar;

        private Vector3 currentDestination = new Vector3(25f, -20f, 0f);
        private static Sprite _cachedCircleSprite;

        private void Awake()
        {
            EnsureHierarchyAndBlips();
        }

        private void Start()
        {
            if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<Level7PlayerCar>();
            }

            EnsureHierarchyAndBlips();
            BuildRoadsGraphic();
        }

        private static Sprite GetCircleSprite()
        {
            if (_cachedCircleSprite != null) return _cachedCircleSprite;

            try
            {
                Sprite s = StickerAssetFactory.GetCircle();
                if (s != null)
                {
                    _cachedCircleSprite = s;
                    return _cachedCircleSprite;
                }
            }
            catch { }

            // Procedural fallback: 64x64 smooth anti-aliased circle
            int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color32[] px = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            float radius = center - 1.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius + 1f - d);
                    px[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _cachedCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return _cachedCircleSprite;
        }

        public void EnsureHierarchyAndBlips()
        {
            if (mapRect == null)
            {
                mapRect = GetComponent<RectTransform>();
            }

            // Guarantee strict clipping inside the minimap container box
            if (mapRect != null && mapRect.GetComponent<RectMask2D>() == null)
            {
                mapRect.gameObject.AddComponent<RectMask2D>();
            }

            // Find or create stretch Content Container with bottom-left (0, 0) pivot
            Transform contentTr = mapRect != null ? mapRect.Find("MiniMapContent") : null;
            if (contentTr == null && mapRect != null)
            {
                GameObject cObj = new GameObject("MiniMapContent");
                cObj.transform.SetParent(mapRect, false);
                contentContainer = cObj.AddComponent<RectTransform>();
            }
            else if (contentTr != null)
            {
                contentContainer = contentTr.GetComponent<RectTransform>();
            }

            if (contentContainer != null)
            {
                contentContainer.anchorMin = Vector2.zero;
                contentContainer.anchorMax = Vector2.one;
                contentContainer.offsetMin = Vector2.zero;
                contentContainer.offsetMax = Vector2.zero;
                contentContainer.pivot = Vector2.zero;
            }

            Sprite circleSpr = GetCircleSprite();
            Transform parentContainer = contentContainer != null ? contentContainer : (mapRect != null ? mapRect : transform);

            // 1. Destination Blip (Checkpoint / Target - Vivid Yellow Dot matching Level 6)
            if (destinationMarker == null)
            {
                Transform existingD = parentContainer.Find("DestMarker") ?? parentContainer.Find("DestinationBlip");
                if (existingD != null) destinationMarker = existingD.GetComponent<RectTransform>();
            }

            if (destinationMarker == null)
            {
                GameObject dObj = new GameObject("DestMarker");
                destinationMarker = dObj.AddComponent<RectTransform>();
            }

            destinationMarker.SetParent(parentContainer, false);
            destinationMarker.anchorMin = Vector2.zero;
            destinationMarker.anchorMax = Vector2.zero;
            destinationMarker.pivot = new Vector2(0.5f, 0.5f);
            destinationMarker.sizeDelta = new Vector2(16f, 16f);

            Image dImg = destinationMarker.GetComponent<Image>();
            if (dImg == null) dImg = destinationMarker.gameObject.AddComponent<Image>();
            dImg.sprite = circleSpr;
            dImg.color = new Color(1f, 0.88f, 0.05f, 1f); // Vibrant Yellow
            dImg.raycastTarget = false;

            // Inner target pin for clear checkpoint look (Level 6 style)
            Transform innerPinTr = destinationMarker.Find("PinCenter");
            if (innerPinTr == null)
            {
                GameObject pinObj = new GameObject("PinCenter");
                pinObj.transform.SetParent(destinationMarker, false);
                RectTransform pinRt = pinObj.AddComponent<RectTransform>();
                pinRt.anchorMin = new Vector2(0.5f, 0.5f);
                pinRt.anchorMax = new Vector2(0.5f, 0.5f);
                pinRt.pivot = new Vector2(0.5f, 0.5f);
                pinRt.sizeDelta = new Vector2(5f, 5f);
                pinRt.anchoredPosition = Vector2.zero;
                Image pinImg = pinObj.AddComponent<Image>();
                pinImg.sprite = circleSpr;
                pinImg.color = new Color(0.18f, 0.14f, 0.02f, 0.9f);
                pinImg.raycastTarget = false;
            }

            // 2. Player Blip (Car Current Position - Vivid Green Dot matching Level 6)
            if (playerMarker == null)
            {
                Transform existingP = parentContainer.Find("PlayerMarker") ?? parentContainer.Find("PlayerBlip");
                if (existingP != null) playerMarker = existingP.GetComponent<RectTransform>();
            }

            if (playerMarker == null)
            {
                GameObject pObj = new GameObject("PlayerMarker");
                playerMarker = pObj.AddComponent<RectTransform>();
            }

            playerMarker.SetParent(parentContainer, false);
            playerMarker.anchorMin = Vector2.zero;
            playerMarker.anchorMax = Vector2.zero;
            playerMarker.pivot = new Vector2(0.5f, 0.5f);
            playerMarker.sizeDelta = new Vector2(14f, 14f);

            Image pImg = playerMarker.GetComponent<Image>();
            if (pImg == null) pImg = playerMarker.gameObject.AddComponent<Image>();
            pImg.sprite = circleSpr;
            pImg.color = new Color(0.0f, 0.95f, 0.35f, 1f); // Vibrant Green
            pImg.raycastTarget = false;

            // Direction arrow on player blip (Level 6 style)
            Transform arrowTr = playerMarker.Find("HeadingArrow");
            if (arrowTr == null)
            {
                GameObject arrowObj = new GameObject("HeadingArrow");
                arrowObj.transform.SetParent(playerMarker, false);
                RectTransform arrowRt = arrowObj.AddComponent<RectTransform>();
                arrowRt.anchorMin = new Vector2(0.5f, 0.5f);
                arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
                arrowRt.pivot = new Vector2(0.5f, 0.5f);
                arrowRt.sizeDelta = new Vector2(4f, 5f);
                arrowRt.anchoredPosition = new Vector2(0f, 5f);
                Image arrowImg = arrowObj.AddComponent<Image>();
                arrowImg.sprite = circleSpr;
                arrowImg.color = ThemeColors.LightTextInk;
                arrowImg.raycastTarget = false;
            }
        }

        public void BuildRoadsGraphic()
        {
            Transform parentContainer = contentContainer != null ? contentContainer : (mapRect != null ? mapRect : transform);

            Transform existing = parentContainer.Find("RoadLinesContainer");
            if (existing != null) Destroy(existing.gameObject);

            GameObject roadsObj = new GameObject("RoadLinesContainer");
            roadsObj.transform.SetParent(parentContainer, false);
            roadsObj.transform.SetAsFirstSibling();

            RectTransform roadsRt = roadsObj.AddComponent<RectTransform>();
            roadsRt.anchorMin = Vector2.zero;
            roadsRt.anchorMax = Vector2.one;
            roadsRt.offsetMin = Vector2.zero;
            roadsRt.offsetMax = Vector2.zero;
            roadsRt.pivot = Vector2.zero;

            // Exact Level 6 color palette
            Color roadCol = new Color(0.45f, 0.54f, 0.66f, 0.95f);      // Crisp slate road line on light pastel minimap
            Color safeStopCol = new Color(0.18f, 0.75f, 0.35f, 0.90f);  // Vivid green for safe stop bays

            // 1. South Avenue (Horizontal: X=-35 to X=+35 at Y=-20)
            DrawMapLine(roadsObj.transform, new Vector2(-35f, -20f), new Vector2(35f, -20f), roadCol, 4.5f);

            // 2. North Avenue (Horizontal: X=-35 to X=+35 at Y=+20), plus construction blockage east of (-10, 20)
            DrawMapLine(roadsObj.transform, new Vector2(-35f, 20f), new Vector2(-6.5f, 20f), roadCol, 4.5f);
            DrawMapLine(roadsObj.transform, new Vector2(-3.5f, 20f), new Vector2(35f, 20f), roadCol, 4.5f);
            DrawMapLine(roadsObj.transform, new Vector2(-6.5f, 20f), new Vector2(-3.5f, 20f), new Color(0.95f, 0.35f, 0.12f, 1f), 5.5f);

            // 3. West Avenue (Vertical: Y=-20 to Y=+20 at X=-35)
            DrawMapLine(roadsObj.transform, new Vector2(-35f, -20f), new Vector2(-35f, 20f), roadCol, 4.5f);

            // 4. East Boulevard (Vertical: Y=-20 to Y=+20 at X=+35)
            DrawMapLine(roadsObj.transform, new Vector2(35f, -20f), new Vector2(35f, 20f), roadCol, 4.5f);

            // 5. Central Street (Vertical: Y=-20 to Y=+20 at X=0)
            DrawMapLine(roadsObj.transform, new Vector2(0f, -20f), new Vector2(0f, 20f), roadCol, 4.5f);

            // 6. Side Road (Horizontal: X=-35 to X=0 at Y=0)
            DrawMapLine(roadsObj.transform, new Vector2(-35f, 0f), new Vector2(0f, 0f), roadCol, 4.5f);

            // 7. Curved Park Way (smooth G1 cubic Bezier from SideRoad (-26, 0) [North] to NorthAve (-10, 20) [East])
            Vector2 p0 = new Vector2(-26f, 0f);
            Vector2 p1 = new Vector2(-26f, 12f);
            Vector2 p2 = new Vector2(-18f, 18f);
            Vector2 p3 = new Vector2(-10f, 20f);
            Vector2 prev = p0;
            for (int i = 1; i <= 16; i++)
            {
                float t = i / 16f;
                float u = 1f - t;
                Vector2 curr = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
                DrawMapLine(roadsObj.transform, prev, curr, roadCol, 4.5f);
                prev = curr;
            }

            // 8. Safe Stop Zone 1 Bay (Indian LHT: Left/North verge of Eastbound South Ave at (15, -14.2))
            DrawMapLine(roadsObj.transform, new Vector2(10f, -14.2f), new Vector2(20f, -14.2f), safeStopCol, 4.0f);
            DrawMapLine(roadsObj.transform, new Vector2(10f, -20f), new Vector2(10f, -14.2f), safeStopCol, 3.0f);
            DrawMapLine(roadsObj.transform, new Vector2(20f, -20f), new Vector2(20f, -14.2f), safeStopCol, 3.0f);

            // 9. Safe Stop Zone 2 Bay (West Ave at (-39.5, -10))
            DrawMapLine(roadsObj.transform, new Vector2(-39.5f, -15f), new Vector2(-39.5f, -5f), safeStopCol, 4.0f);
            DrawMapLine(roadsObj.transform, new Vector2(-35f, -15f), new Vector2(-39.5f, -15f), safeStopCol, 3.0f);
            DrawMapLine(roadsObj.transform, new Vector2(-35f, -5f), new Vector2(-39.5f, -5f), safeStopCol, 3.0f);
        }

        private void DrawMapLine(Transform parent, Vector2 pA, Vector2 pB, Color col, float thickness)
        {
            Vector2 normA = WorldToNormalized(pA);
            Vector2 normB = WorldToNormalized(pB);

            Vector2 uiA = NormalizedToUIPosition(normA);
            Vector2 uiB = NormalizedToUIPosition(normB);

            Vector2 dir = uiB - uiA;
            float len = dir.magnitude;
            if (len < 0.5f) return;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            GameObject lineObj = new GameObject("MapLine");
            lineObj.transform.SetParent(parent, false);

            RectTransform rt = lineObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(len, thickness);
            rt.anchoredPosition = (uiA + uiB) * 0.5f;
            rt.localRotation = Quaternion.Euler(0f, 0f, angle);

            Image img = lineObj.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }

        private Vector2 WorldToNormalized(Vector2 worldPos)
        {
            float normX = Mathf.InverseLerp(worldMin.x, worldMax.x, worldPos.x);
            float normY = Mathf.InverseLerp(worldMin.y, worldMax.y, worldPos.y);
            return new Vector2(Mathf.Clamp01(normX), Mathf.Clamp01(normY));
        }

        private Vector2 NormalizedToUIPosition(Vector2 norm)
        {
            if (contentContainer == null && mapRect != null) EnsureHierarchyAndBlips();
            Transform container = contentContainer != null ? contentContainer : (mapRect != null ? mapRect : transform);
            RectTransform crt = container.GetComponent<RectTransform>();

            float w = crt != null && crt.rect.width > 0f ? crt.rect.width : 150f;
            float h = crt != null && crt.rect.height > 0f ? crt.rect.height : 110f;

            float padX = 10f;
            float padY = 8f;

            float x = Mathf.Lerp(padX, w - padX, norm.x);
            float y = Mathf.Lerp(padY, h - padY, norm.y);

            return new Vector2(x, y);
        }

        public void SetDestination(Vector3 destWorldPos)
        {
            currentDestination = destWorldPos;
            if (destinationMarker != null)
            {
                destinationMarker.gameObject.SetActive(true);
                Vector2 normDest = WorldToNormalized(destWorldPos);
                destinationMarker.anchoredPosition = NormalizedToUIPosition(normDest);
            }
        }

        private void LateUpdate()
        {
            if (playerCar == null)
            {
                playerCar = FindAnyObjectByType<Level7PlayerCar>();
            }

            // 1. Update Player Blip (Car Current Position - Green Dot)
            if (playerMarker != null)
            {
                if (playerCar != null && playerCar.gameObject.activeInHierarchy)
                {
                    if (!playerMarker.gameObject.activeSelf) playerMarker.gameObject.SetActive(true);

                    Vector2 playerPos = playerCar.transform.position;
                    Vector2 normPos = WorldToNormalized(playerPos);
                    playerMarker.anchoredPosition = NormalizedToUIPosition(normPos);

                    // Rotate player blip to match car heading
                    playerMarker.localRotation = Quaternion.Euler(0f, 0f, playerCar.transform.eulerAngles.z);
                    playerMarker.SetAsLastSibling();
                }
                else
                {
                    if (playerMarker.gameObject.activeSelf) playerMarker.gameObject.SetActive(false);
                }
            }

            // 2. Update Destination Blip (Checkpoint / Target - Pulsing Yellow Dot)
            if (destinationMarker != null && destinationMarker.gameObject.activeSelf)
            {
                Vector2 normDest = WorldToNormalized(currentDestination);
                destinationMarker.anchoredPosition = NormalizedToUIPosition(normDest);

                float pulse = 1f + 0.15f * Mathf.Sin(Time.time * 4.0f);
                destinationMarker.localScale = new Vector3(pulse, pulse, 1f);
            }
        }
    }
}
