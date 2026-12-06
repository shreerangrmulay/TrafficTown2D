using System;
using UnityEngine;
using UnityEngine.UI;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level6
{
    /// <summary>
    /// UI Mini-Map that tracks the player car current position in vivid GREEN
    /// and the checkpoint / destination position in vivid pulsing YELLOW dot.
    /// Strictly contained and framed inside the minimap container box.
    /// </summary>
    public class Level6MiniMapController : MonoBehaviour
    {
        [Header("UI Rectangles")]
        [SerializeField] private RectTransform mapRect;
        [SerializeField] private RectTransform contentContainer;
        [SerializeField] private RectTransform playerBlip;
        [SerializeField] private RectTransform destinationBlip;

        [Header("World Space Bounds")]
        [SerializeField] private Vector2 mapMinWorld = new Vector2(-54f, -46f);
        [SerializeField] private Vector2 mapMaxWorld = new Vector2(52f, 52f);

        [Header("References")]
        [SerializeField] private Level6PlayerCar playerCar;
        [SerializeField] private Level6Destination destination;

        private static Sprite _cachedCircleSprite;

        private void Awake()
        {
            EnsureHierarchyAndBlips();
        }

        private void Start()
        {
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
            Transform contentTr = mapRect.Find("MiniMapContent");
            if (contentTr == null)
            {
                GameObject cObj = new GameObject("MiniMapContent");
                cObj.transform.SetParent(mapRect, false);
                contentContainer = cObj.AddComponent<RectTransform>();
            }
            else
            {
                contentContainer = contentTr.GetComponent<RectTransform>();
            }

            contentContainer.anchorMin = Vector2.zero;
            contentContainer.anchorMax = Vector2.one;
            contentContainer.offsetMin = Vector2.zero;
            contentContainer.offsetMax = Vector2.zero;
            contentContainer.pivot = Vector2.zero;

            Sprite circleSpr = GetCircleSprite();

            // 1. Destination Blip (Checkpoint / Target - Vivid Yellow Dot)
            if (destinationBlip == null)
            {
                Transform existingD = mapRect.Find("DestinationBlip") ?? contentContainer.Find("DestinationBlip");
                if (existingD != null) destinationBlip = existingD.GetComponent<RectTransform>();
            }

            if (destinationBlip == null)
            {
                GameObject dObj = new GameObject("DestinationBlip");
                destinationBlip = dObj.AddComponent<RectTransform>();
            }

            destinationBlip.SetParent(contentContainer, false);
            destinationBlip.anchorMin = Vector2.zero;
            destinationBlip.anchorMax = Vector2.zero;
            destinationBlip.pivot = new Vector2(0.5f, 0.5f);
            destinationBlip.sizeDelta = new Vector2(16f, 16f);

            Image dImg = destinationBlip.GetComponent<Image>();
            if (dImg == null) dImg = destinationBlip.gameObject.AddComponent<Image>();
            dImg.sprite = circleSpr;
            dImg.color = new Color(1f, 0.88f, 0.05f, 1f); // Vibrant Yellow
            dImg.raycastTarget = false;

            // Optional inner target pin for clear checkpoint look
            Transform innerPinTr = destinationBlip.Find("PinCenter");
            if (innerPinTr == null)
            {
                GameObject pinObj = new GameObject("PinCenter");
                pinObj.transform.SetParent(destinationBlip, false);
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

            // 2. Player Blip (Car Current Position - Vivid Green Dot)
            if (playerBlip == null)
            {
                Transform existingP = mapRect.Find("PlayerBlip") ?? contentContainer.Find("PlayerBlip");
                if (existingP != null) playerBlip = existingP.GetComponent<RectTransform>();
            }

            if (playerBlip == null)
            {
                GameObject pObj = new GameObject("PlayerBlip");
                playerBlip = pObj.AddComponent<RectTransform>();
            }

            playerBlip.SetParent(contentContainer, false);
            playerBlip.anchorMin = Vector2.zero;
            playerBlip.anchorMax = Vector2.zero;
            playerBlip.pivot = new Vector2(0.5f, 0.5f);
            playerBlip.sizeDelta = new Vector2(14f, 14f);

            Image pImg = playerBlip.GetComponent<Image>();
            if (pImg == null) pImg = playerBlip.gameObject.AddComponent<Image>();
            pImg.sprite = circleSpr;
            pImg.color = new Color(0.0f, 0.95f, 0.35f, 1f); // Vibrant Green
            pImg.raycastTarget = false;

            // Direction arrow on player blip
            Transform arrowTr = playerBlip.Find("HeadingArrow");
            if (arrowTr == null)
            {
                GameObject arrowObj = new GameObject("HeadingArrow");
                arrowObj.transform.SetParent(playerBlip, false);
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

            if (playerCar == null)
            {
                playerCar = FindFirstObjectByType<Level6PlayerCar>();
            }

            if (destination == null)
            {
                destination = Level6Destination.Instance ?? FindFirstObjectByType<Level6Destination>();
            }
        }

        public void BuildRoadsGraphic()
        {
            if (contentContainer == null) return;

            Transform existing = contentContainer.Find("RoadLinesContainer");
            if (existing != null) Destroy(existing.gameObject);

            GameObject roadsObj = new GameObject("RoadLinesContainer");
            roadsObj.transform.SetParent(contentContainer, false);
            roadsObj.transform.SetAsFirstSibling();

            RectTransform roadsRt = roadsObj.AddComponent<RectTransform>();
            roadsRt.anchorMin = Vector2.zero;
            roadsRt.anchorMax = Vector2.one;
            roadsRt.offsetMin = Vector2.zero;
            roadsRt.offsetMax = Vector2.zero;
            roadsRt.pivot = Vector2.zero;

            Color roadCol = new Color(0.45f, 0.54f, 0.66f, 0.95f); // Crisp slate road line on light pastel minimap
            Color floodCol = new Color(0.20f, 0.55f, 0.90f, 0.95f); // Flooded branch
            Color blockedCol = new Color(0.92f, 0.25f, 0.20f, 0.95f); // Blocked highway

            // 1. South-West Avenue
            DrawMapLine(roadsObj.transform, new Vector2(-45f, -48f), new Vector2(-45f, -22.2f), roadCol, 4.5f);
            DrawMapArc(roadsObj.transform, new Vector2(-37.8f, -22.2f), 7.2f, 180f, 90f, roadCol, 4.5f);
            // 2. South Connector
            DrawMapLine(roadsObj.transform, new Vector2(-37.8f, -15f), new Vector2(-15f, -15f), roadCol, 4.5f);
            // 3. T-Junction North to Roundabout (meets roundabout ring r=8.5 cleanly at Y=16.5)
            DrawMapLine(roadsObj.transform, new Vector2(-15f, -15f), new Vector2(-15f, 16.5f), roadCol, 4.5f);

            // 4. Curved Road (smooth horizontal-tangent cosine valley dip)
            Vector2 p0 = new Vector2(-11.4f, -15f);
            Vector2 p2 = new Vector2(20f, -15f);
            Vector2 prev = p0;
            for (int i = 1; i <= 18; i++)
            {
                float t = i / 18f;
                float dipY = -15f - 8f * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * t));
                Vector2 curr = new Vector2(Mathf.Lerp(p0.x, p2.x, t), dipY);
                DrawMapLine(roadsObj.transform, prev, curr, roadCol, 4.5f);
                prev = curr;
            }
            DrawMapLine(roadsObj.transform, new Vector2(20f, -15f), new Vector2(25f, -15f), roadCol, 4.5f);

            // 5. East Depot approach & Decision Fork
            DrawMapLine(roadsObj.transform, new Vector2(25f, -15f), new Vector2(25f, -2f), roadCol, 4.5f);

            // 6. Branch A (Flooded route from Fork to Roundabout entry)
            DrawMapLine(roadsObj.transform, new Vector2(25f, -2f), new Vector2(25f, 0f), floodCol, 4.5f);
            DrawMapLine(roadsObj.transform, new Vector2(25f, 0f), new Vector2(0f, 25f), floodCol, 4.5f);

            // 7. Branch B (Elevated safe detour route from Fork around hazard) with smooth G1 cubic Bezier
            Vector2 d0 = new Vector2(25f, -2f);
            Vector2 d1 = new Vector2(25f, 4f);
            Vector2 d2 = new Vector2(35f, 4f);
            Vector2 d3 = new Vector2(35f, 10f);
            Vector2 prevD = d0;
            for (int i = 1; i <= 12; i++)
            {
                float t = i / 12f;
                float u = 1f - t;
                Vector2 currD = u * u * u * d0 + 3f * u * u * t * d1 + 3f * u * t * t * d2 + t * t * t * d3;
                DrawMapLine(roadsObj.transform, prevD, currD, roadCol, 4.5f);
                prevD = currD;
            }
            DrawMapLine(roadsObj.transform, new Vector2(35f, 10f), new Vector2(35f, 17.8f), roadCol, 4.5f);
            DrawMapArc(roadsObj.transform, new Vector2(27.8f, 17.8f), 7.2f, 0f, 90f, roadCol, 4.5f);
            DrawMapLine(roadsObj.transform, new Vector2(27.8f, 25f), new Vector2(-6.5f, 25f), roadCol, 4.5f);

            // 8. 2-Lane Roundabout Circle at (-15, 25)
            DrawMapCircle(roadsObj.transform, new Vector2(-15f, 25f), 8.5f, roadCol, 3.5f);

            // West Arm to Logistics Hub bay
            DrawMapLine(roadsObj.transform, new Vector2(-23.5f, 25f), new Vector2(-48f, 25f), roadCol, 4.5f);

            // North Arm curved into Northern Expressway
            DrawMapLine(roadsObj.transform, new Vector2(-15f, 33.5f), new Vector2(-15f, 37.8f), roadCol, 4.5f);
            DrawMapArc(roadsObj.transform, new Vector2(-7.8f, 37.8f), 7.2f, 180f, 90f, roadCol, 4.5f);

            // 9. Northern Expressway (extended cleanly past blockade to Command Center bay)
            DrawMapLine(roadsObj.transform, new Vector2(-7.8f, 45f), new Vector2(36f, 45f), roadCol, 4.5f);
            DrawMapLine(roadsObj.transform, new Vector2(36f, 45f), new Vector2(43f, 45f), blockedCol, 4.5f);
            DrawMapLine(roadsObj.transform, new Vector2(43f, 45f), new Vector2(52f, 45f), roadCol, 4.5f);

            // 10. Dedicated U-Turn Loop at (30, 41.4)
            DrawMapArc(roadsObj.transform, new Vector2(30f, 41.4f), 7.5f, 0f, -180f, roadCol, 4.5f);

            // 11. Side Parking Bays (clean rectangles attached to road curbs)
            Color bayCol = new Color(0.55f, 0.65f, 0.75f, 0.85f);
            DrawMapLine(roadsObj.transform, new Vector2(28.6f, -15f), new Vector2(32.5f, -15f), bayCol, 5.0f);
            DrawMapLine(roadsObj.transform, new Vector2(-41f, 28.6f), new Vector2(-41f, 32f), bayCol, 5.0f);
            DrawMapLine(roadsObj.transform, new Vector2(0f, 48.6f), new Vector2(0f, 52f), bayCol, 5.0f);
            DrawMapLine(roadsObj.transform, new Vector2(-33f, -11.4f), new Vector2(-33f, -8f), bayCol, 5.0f);
            DrawMapLine(roadsObj.transform, new Vector2(46f, 41.4f), new Vector2(46f, 38f), bayCol, 5.0f);
        }

        private Vector2 NormalizedToUIPosition(Vector2 norm)
        {
            if (contentContainer == null && mapRect != null) EnsureHierarchyAndBlips();
            if (contentContainer == null) return Vector2.zero;

            float w = contentContainer.rect.width > 0f ? contentContainer.rect.width : (mapRect != null ? mapRect.rect.width : 150f);
            float h = contentContainer.rect.height > 0f ? contentContainer.rect.height : (mapRect != null ? mapRect.rect.height : 110f);

            float padX = 10f;
            float padY = 8f;

            float x = Mathf.Lerp(padX, w - padX, norm.x);
            float y = Mathf.Lerp(padY, h - padY, norm.y);

            return new Vector2(x, y);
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

        private void DrawMapCircle(Transform parent, Vector2 center, float radius, Color col, float thickness)
        {
            int segments = 24;
            for (int i = 0; i < segments; i++)
            {
                float a1 = i * (360f / segments) * Mathf.Deg2Rad;
                float a2 = (i + 1) * (360f / segments) * Mathf.Deg2Rad;
                Vector2 p1 = center + new Vector2(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius);
                Vector2 p2 = center + new Vector2(Mathf.Cos(a2) * radius, Mathf.Sin(a2) * radius);
                DrawMapLine(parent, p1, p2, col, thickness);
            }
        }

        private void DrawMapArc(Transform parent, Vector2 center, float radius, float startDeg, float endDeg, Color col, float thickness)
        {
            int steps = 14;
            for (int i = 0; i < steps; i++)
            {
                float a1 = Mathf.Lerp(startDeg, endDeg, i / (float)steps) * Mathf.Deg2Rad;
                float a2 = Mathf.Lerp(startDeg, endDeg, (i + 1) / (float)steps) * Mathf.Deg2Rad;
                Vector2 p1 = center + new Vector2(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius);
                Vector2 p2 = center + new Vector2(Mathf.Cos(a2) * radius, Mathf.Sin(a2) * radius);
                DrawMapLine(parent, p1, p2, col, thickness);
            }
        }

        private void LateUpdate()
        {
            if (playerCar == null)
            {
                playerCar = FindFirstObjectByType<Level6PlayerCar>();
            }

            if (destination == null)
            {
                destination = Level6Destination.Instance ?? FindFirstObjectByType<Level6Destination>();
            }

            // 1. Update Player Blip (Car Current Position - Green Dot)
            if (playerBlip != null)
            {
                if (playerCar != null && playerCar.gameObject.activeInHierarchy)
                {
                    if (!playerBlip.gameObject.activeSelf) playerBlip.gameObject.SetActive(true);

                    Vector2 playerPos = playerCar.transform.position;
                    Vector2 normPos = WorldToNormalized(playerPos);
                    playerBlip.anchoredPosition = NormalizedToUIPosition(normPos);

                    // Rotate player blip to match car heading
                    playerBlip.localRotation = Quaternion.Euler(0f, 0f, playerCar.transform.eulerAngles.z);
                    playerBlip.SetAsLastSibling();
                }
                else
                {
                    if (playerBlip.gameObject.activeSelf) playerBlip.gameObject.SetActive(false);
                }
            }

            // 2. Update Destination Blip (Checkpoint / Target - Pulsing Yellow Dot)
            if (destinationBlip != null)
            {
                if (destination != null && destination.gameObject.activeInHierarchy && !destination.IsReached)
                {
                    if (!destinationBlip.gameObject.activeSelf) destinationBlip.gameObject.SetActive(true);

                    Vector2 destPos = destination.transform.position;
                    Vector2 normDest = WorldToNormalized(destPos);
                    destinationBlip.anchoredPosition = NormalizedToUIPosition(normDest);

                    // Smooth pulsing scale animation for target checkpoint
                    float pulse = 1f + 0.20f * Mathf.Sin(Time.time * 5f);
                    destinationBlip.localScale = new Vector3(pulse, pulse, 1f);

                    if (playerBlip != null)
                    {
                        destinationBlip.SetSiblingIndex(contentContainer.childCount - 2);
                    }
                }
                else
                {
                    if (destinationBlip.gameObject.activeSelf) destinationBlip.gameObject.SetActive(false);
                }
            }
        }

        private Vector2 WorldToNormalized(Vector2 worldPos)
        {
            float normX = Mathf.InverseLerp(mapMinWorld.x, mapMaxWorld.x, worldPos.x);
            float normY = Mathf.InverseLerp(mapMinWorld.y, mapMaxWorld.y, worldPos.y);
            return new Vector2(Mathf.Clamp01(normX), Mathf.Clamp01(normY));
        }

        public void BindReferences(Level6PlayerCar car, Level6Destination dest, RectTransform mRect, RectTransform pBlip, RectTransform dBlip)
        {
            playerCar = car;
            destination = dest;
            mapRect = mRect;
            playerBlip = pBlip;
            destinationBlip = dBlip;

            EnsureHierarchyAndBlips();
        }
    }
}
