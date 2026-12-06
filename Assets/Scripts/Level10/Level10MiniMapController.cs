using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Real-time scrolling Minimap for Level 10 inside Bottom-Right Sticker Card.
    /// Shows road geometry (town -> curve -> rural), 6 horizontal railway tracks,
    /// live moving red train blips, green player dot + heading arrow, and pulsing yellow target crossing.
    /// </summary>
    public class Level10MiniMapController : MonoBehaviour
    {
        [SerializeField] private RectTransform mapRect;
        [SerializeField] private Level10PlayerCar playerCar;

        private RectTransform worldContent;
        private RectTransform playerMarker;
        private RectTransform waypointMarker;
        private readonly List<RectTransform> trainBlips = new List<RectTransform>();

        private const float WorldMinX = -26f;
        private const float WorldMaxX = 54f;
        private const float WorldMinY = -24f;
        private const float WorldMaxY = 408f;

        private const float MapScaleX = 2.65f;   // (80u * 2.65 = 212px inside 220px panel)
        private const float MapScaleY = 1.15f;   // 432u * 1.15 = 496px tall scrollable corridor

        private Vector2 activeWaypointWorld = new Vector2(0f, Level10Layout.Crossing1Y);
        private static Sprite cachedCircle;

        private void Awake()
        {
            BuildMiniMapContents();
        }

        public void Initialize(RectTransform rect, Level10PlayerCar car)
        {
            mapRect = rect;
            playerCar = car;
            BuildMiniMapContents();
        }

        public void SetWaypoint(Vector2 worldPos)
        {
            activeWaypointWorld = worldPos;
        }

        private void BuildMiniMapContents()
        {
            if (mapRect == null) mapRect = GetComponent<RectTransform>();
            if (mapRect == null) return;

            if (mapRect.GetComponent<RectMask2D>() == null)
            {
                mapRect.gameObject.AddComponent<RectMask2D>();
            }

            Transform existing = mapRect.Find("MiniMapWorld");
            if (existing != null) DestroyImmediate(existing.gameObject);
            trainBlips.Clear();

            GameObject contentGo = new GameObject("MiniMapWorld", typeof(RectTransform));
            contentGo.transform.SetParent(mapRect, false);
            worldContent = contentGo.GetComponent<RectTransform>();
            worldContent.anchorMin = Vector2.zero;
            worldContent.anchorMax = Vector2.zero;
            worldContent.pivot = Vector2.zero;
            worldContent.sizeDelta = new Vector2(
                (WorldMaxX - WorldMinX) * MapScaleX,
                (WorldMaxY - WorldMinY) * MapScaleY);
            worldContent.anchoredPosition = Vector2.zero;

            Color roadCol = new Color(0.45f, 0.54f, 0.66f, 0.95f);
            Color railCol = new Color(0.42f, 0.34f, 0.48f, 0.95f);

            // Sample continuous road segments from bottom to top
            float step = 6f;
            for (float y = -18f; y < 396f; y += step)
            {
                float yNext = Mathf.Min(396f, y + step);
                Vector2 p0 = WorldToMap(new Vector2(Level10Layout.GetRoadCenterXAtY(y), y));
                Vector2 p1 = WorldToMap(new Vector2(Level10Layout.GetRoadCenterXAtY(yNext), yNext));
                CreateSegment(worldContent, "RoadSeg", p0, p1, 18f, roadCol);
            }

            // 6 Horizontal Railway Track Lines
            float[] crossingYs =
            {
                Level10Layout.Crossing1Y,
                Level10Layout.Crossing2Y,
                Level10Layout.Crossing3Y,
                Level10Layout.Crossing4Y,
                Level10Layout.Crossing5Y,
                Level10Layout.Crossing6Y
            };

            for (int i = 0; i < crossingYs.Length; i++)
            {
                Vector2 a = WorldToMap(new Vector2(WorldMinX, crossingYs[i]));
                Vector2 b = WorldToMap(new Vector2(WorldMaxX, crossingYs[i]));
                CreateSegment(worldContent, $"Track_{i + 1}", a, b, 3.2f, railCol);
            }

            Sprite dotSpr = GetCircleSprite();

            // Waypoint pulsing yellow ring
            GameObject wpGo = new GameObject("WaypointMarker", typeof(RectTransform), typeof(Image));
            wpGo.transform.SetParent(worldContent, false);
            waypointMarker = wpGo.GetComponent<RectTransform>();
            waypointMarker.sizeDelta = new Vector2(14f, 14f);
            Image wpImg = wpGo.GetComponent<Image>();
            wpImg.sprite = dotSpr;
            wpImg.color = new Color(1f, 0.86f, 0.1f, 1f);
            wpImg.raycastTarget = false;

            // Player green marker + heading indicator
            GameObject pGo = new GameObject("PlayerMarker", typeof(RectTransform), typeof(Image));
            pGo.transform.SetParent(worldContent, false);
            playerMarker = pGo.GetComponent<RectTransform>();
            playerMarker.sizeDelta = new Vector2(12f, 12f);
            Image pImg = pGo.GetComponent<Image>();
            pImg.sprite = dotSpr;
            pImg.color = new Color(0.18f, 0.92f, 0.36f, 1f);
            pImg.raycastTarget = false;

            GameObject noseGo = new GameObject("Heading", typeof(RectTransform), typeof(Image));
            noseGo.transform.SetParent(playerMarker, false);
            RectTransform noseRt = noseGo.GetComponent<RectTransform>();
            noseRt.anchoredPosition = new Vector2(0f, 6f);
            noseRt.sizeDelta = new Vector2(4f, 6f);
            Image noseImg = noseGo.GetComponent<Image>();
            noseImg.color = ThemeColors.LightTextInk;
            noseImg.raycastTarget = false;
        }

        private void Update()
        {
            if (worldContent == null || mapRect == null) return;
            if (playerCar == null) playerCar = FindAnyObjectByType<Level10PlayerCar>();
            if (playerCar == null) return;

            Vector2 pWorld = playerCar.transform.position;
            Vector2 pMap = WorldToMap(pWorld);

            if (playerMarker != null)
            {
                playerMarker.anchoredPosition = pMap;
                playerMarker.localRotation = playerCar.transform.rotation;
            }

            if (waypointMarker != null)
            {
                waypointMarker.anchoredPosition = WorldToMap(activeWaypointWorld);
                float pulse = 0.85f + 0.35f * Mathf.Sin(Time.unscaledTime * 5.5f);
                waypointMarker.localScale = new Vector3(pulse, pulse, 1f);
            }

            // Center vertical viewport cleanly on player (slightly below center so ahead tracks show)
            float mapH = mapRect.rect.height > 10f ? mapRect.rect.height : 165f;
            float contentH = worldContent.sizeDelta.y;
            float targetOffsetY = -(pMap.y - mapH * 0.30f);
            targetOffsetY = Mathf.Clamp(targetOffsetY, -(contentH - mapH), 0f);
            worldContent.anchoredPosition = new Vector2(4f, targetOffsetY);

            SyncTrainBlips();
        }

        private void SyncTrainBlips()
        {
            var trains = Level10Train.ActiveTrains;
            int activeCount = 0;
            Sprite dotSpr = GetCircleSprite();

            for (int i = 0; i < trains.Count; i++)
            {
                Level10Train t = trains[i];
                if (t == null || !t.IsMoving) continue;

                while (trainBlips.Count <= activeCount)
                {
                    GameObject bGo = new GameObject($"TrainBlip_{trainBlips.Count}", typeof(RectTransform), typeof(Image));
                    bGo.transform.SetParent(worldContent, false);
                    RectTransform brt = bGo.GetComponent<RectTransform>();
                    brt.sizeDelta = new Vector2(22f, 6f);
                    Image bImg = bGo.GetComponent<Image>();
                    bImg.sprite = dotSpr;
                    bImg.color = new Color(1f, 0.20f, 0.16f, 1f);
                    bImg.raycastTarget = false;
                    trainBlips.Add(brt);
                }

                RectTransform blip = trainBlips[activeCount];
                blip.gameObject.SetActive(true);
                blip.anchoredPosition = WorldToMap(t.transform.position);
                activeCount++;
            }

            for (int i = activeCount; i < trainBlips.Count; i++)
            {
                if (trainBlips[i] != null) trainBlips[i].gameObject.SetActive(false);
            }
        }

        private static Vector2 WorldToMap(Vector2 worldPos)
        {
            float x = (worldPos.x - WorldMinX) * MapScaleX;
            float y = (worldPos.y - WorldMinY) * MapScaleY;
            return new Vector2(x, y);
        }

        private static void CreateSegment(Transform parent, string name, Vector2 a, Vector2 b, float thickness, Color col)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Vector2 delta = b - a;
            float len = delta.magnitude;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = (a + b) * 0.5f;
            rt.sizeDelta = new Vector2(len + thickness * 0.35f, thickness);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);

            Image img = go.GetComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
        }

        private static Sprite GetCircleSprite()
        {
            if (cachedCircle != null) return cachedCircle;
            try
            {
                cachedCircle = StickerAssetFactory.GetCircle();
            }
            catch { }
            return cachedCircle;
        }
    }
}
