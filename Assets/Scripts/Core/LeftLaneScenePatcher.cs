using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrafficTown2D.Core
{
    /// <summary>
    /// Ensures baked Levels 1, 2, and 3 apply Indian Left-Hand Traffic (LHT)
    /// lane alignments and clean junction/sidewalk seams immediately on load.
    /// </summary>
    public static class LeftLaneScenePatcher
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterFirstSceneLoad()
        {
            ApplyForScene(SceneManager.GetActiveScene().name);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ApplyForScene(scene.name);
        }

        private static void ApplyForScene(string sceneName)
        {
            if (sceneName == "Level1")
            {
                PatchPedestrianSignalAndSignsForFootpath(trafficLightX: 4.65f, crossingSignX: -2.55f, roadsideSignX: 6.4f, stopSignPos: new Vector3(3.55f, -2.65f, 0f));
            }
            else if (sceneName == "Level2")
            {
                PatchLevel2Sidewalks();
                PatchPedestrianSignalAndSignsForFootpath(trafficLightX: 3.6f, crossingSignX: -1.2f, roadsideSignX: float.NaN, stopSignPos: null);
            }
            else if (sceneName == "Level3")
            {
                PatchLevel3IndianLHTAndJunction();
            }
        }

        private static void PatchPedestrianSignalAndSignsForFootpath(float trafficLightX, float crossingSignX, float roadsideSignX, Vector3? stopSignPos)
        {
            GameObject tl = GameObject.Find("TrafficLight");
            if (tl != null)
            {
                tl.transform.position = new Vector3(trafficLightX, 4.10f, tl.transform.position.z);
                Transform post = tl.transform.Find("TrafficLightPost");
                if (post != null)
                {
                    post.localPosition = new Vector3(0f, -1.45f, 0f);
                    post.localScale = new Vector3(0.13f, 0.75f, 1f);
                }
                Transform tlBase = tl.transform.Find("TrafficLightBase");
                if (tlBase != null)
                {
                    tlBase.localPosition = new Vector3(0f, -1.85f, 0f);
                }
            }

            GameObject ps = GameObject.Find("PedestrianSignal");
            if (ps != null)
            {
                ps.transform.position = new Vector3(-3.05f, 3.70f, ps.transform.position.z);
                Transform post = ps.transform.Find("Post");
                if (post != null)
                {
                    post.localPosition = new Vector3(0f, -1.05f, 0f);
                    post.localScale = new Vector3(0.12f, 0.70f, 1f);
                }
                Transform psBase = ps.transform.Find("Base");
                if (psBase != null)
                {
                    psBase.localPosition = new Vector3(0f, -1.42f, 0f);
                }
            }

            GameObject crossingSign = GameObject.Find("CrossingSign");
            if (crossingSign != null)
            {
                crossingSign.transform.localPosition = new Vector3(crossingSignX, 3.18f, 0f);
            }

            if (!float.IsNaN(roadsideSignX))
            {
                GameObject roadside = GameObject.Find("RoadsideCrossingSign");
                if (roadside != null)
                {
                    roadside.transform.localPosition = new Vector3(roadsideSignX, 3.18f, 0f);
                }
            }

            if (stopSignPos.HasValue)
            {
                GameObject stopSign = GameObject.Find("StopSign");
                if (stopSign != null)
                {
                    stopSign.transform.localPosition = stopSignPos.Value;
                }
            }
        }

        private static void PatchLevel2Sidewalks()
        {
            string[] names = { "SidewalkTop", "SidewalkBottom" };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject sw = GameObject.Find(names[i]);
                if (sw == null) continue;
                Transform baseT = sw.transform.Find("Base");
                if (baseT != null && baseT.localScale.y < 2.05f)
                {
                    baseT.localScale = new Vector3(baseT.localScale.x, 2.1f, baseT.localScale.z);
                }
                for (int c = 0; c < sw.transform.childCount; c++)
                {
                    Transform child = sw.transform.GetChild(c);
                    if (child.name.StartsWith("Tile_") && child.localScale.y < 1.95f)
                    {
                        child.localScale = new Vector3(child.localScale.x, 2.0f, child.localScale.z);
                    }
                }
            }
        }

        private static void PatchLevel3IndianLHTAndJunction()
        {
            // 1. Move PlayerCar to Left Lane (X = -1.1f)
            GameObject player = GameObject.Find("PlayerCar");
            if (player != null && player.transform.position.x > 0f)
            {
                Vector3 p = player.transform.position;
                player.transform.position = new Vector3(-1.1f, p.y, p.z);
            }

            // 2. Move Stop Lines to Left Lane (X = -1.5f)
            string[] stopLines = { "StopLine", "PlayerStopLine", "FinalStopLine" };
            for (int i = 0; i < stopLines.Length; i++)
            {
                GameObject sl = GameObject.Find(stopLines[i]);
                if (sl != null && sl.transform.position.x > 0f)
                {
                    Vector3 p = sl.transform.position;
                    sl.transform.position = new Vector3(-1.5f, p.y, p.z);
                }
            }

            // 3. Move Intersection Traffic Light to Left roadside (-3.8f)
            GameObject tl = GameObject.Find("IntersectionTrafficLight");
            if (tl != null && tl.transform.position.x > 0f)
            {
                Vector3 p = tl.transform.position;
                tl.transform.position = new Vector3(-3.8f, p.y, p.z);
            }

            // 4. Swap Cross-Street AI cars to Indian LHT (Eastbound Top Y=53.5, Westbound Bottom Y=50.5)
            GameObject c1 = GameObject.Find("CrossCar1");
            if (c1 != null && c1.transform.position.y < 52f)
            {
                Vector3 p = c1.transform.position;
                c1.transform.position = new Vector3(p.x, 53.5f, p.z);
            }
            GameObject c2 = GameObject.Find("CrossCar2");
            if (c2 != null && c2.transform.position.y > 52f)
            {
                Vector3 p = c2.transform.position;
                c2.transform.position = new Vector3(p.x, 50.5f, p.z);
            }

            // 5. Move AmbulanceVehicle default lane to Right passing lane (+1.0f)
            GameObject amb = GameObject.Find("AmbulanceVehicle");
            if (amb != null && amb.transform.position.x < 0f)
            {
                Vector3 p = amb.transform.position;
                amb.transform.position = new Vector3(1.0f, p.y, p.z);
            }

            // 6. Split continuous vertical curbs & shoulder triggers around CrossStreet (Y = 49..55)
            SplitVerticalCurb("LeftCurb", "LeftCurb_Top", 49f, 55f, -20f, 190f, -3.1f);
            SplitVerticalCurb("RightCurb", "RightCurb_Top", 49f, 55f, -20f, 190f, 3.1f);
            SplitVerticalTrigger("LeftShoulderTrigger", "LeftShoulderTrigger_Top", 49f, 55f, -20f, 190f, -3.5f);
            SplitVerticalTrigger("RightShoulderTrigger", "RightShoulderTrigger_Top", 49f, 55f, -20f, 190f, 3.5f);

            // 7. Split CrossStreet horizontal curbs around MainRoad (X = -3.1..+3.1)
            SplitHorizontalCurb("CrossStreetCurbsTop", "CrossStreetCurbsTop_R", -3.1f, 3.1f, -20f, 20f, 55.1f);
            SplitHorizontalCurb("CrossStreetCurbsBottom", "CrossStreetCurbsBottom_R", -3.1f, 3.1f, -20f, 20f, 48.9f);

            // 8. Add dashed yellow centerlines on CrossStreet arms
            GameObject m2 = GameObject.Find("Mission2_Intersection");
            if (m2 != null && m2.transform.Find("CrossDash_-18") == null)
            {
                GameObject dashRef = GameObject.Find("Dash_-8");
                Sprite spr = dashRef != null ? dashRef.GetComponent<SpriteRenderer>()?.sprite : null;
                Color col = dashRef != null && dashRef.GetComponent<SpriteRenderer>() != null
                    ? dashRef.GetComponent<SpriteRenderer>().color
                    : new Color(0.95f, 0.80f, 0.25f, 1f);
                if (spr != null)
                {
                    for (float x = -18f; x <= 18f; x += 4f)
                    {
                        if (x >= -4f && x <= 4f) continue;
                        GameObject d = new GameObject($"CrossDash_{x}");
                        d.transform.SetParent(m2.transform, false);
                        d.transform.position = new Vector3(x, 52f, 0f);
                        d.transform.localScale = new Vector3(2.2f, 0.18f, 1f);
                        SpriteRenderer sr = d.AddComponent<SpriteRenderer>();
                        sr.sprite = spr;
                        sr.color = col;
                        sr.sortingOrder = -8;
                    }
                }
            }
        }

        private static void SplitVerticalCurb(string origName, string topName, float gapMinY, float gapMaxY, float minY, float maxY, float xPos)
        {
            GameObject orig = GameObject.Find(origName);
            if (orig == null || orig.transform.parent == null || orig.transform.parent.Find(topName) != null) return;

            float botLen = gapMinY - minY;
            float botCenterY = (minY + gapMinY) * 0.5f;
            Vector3 s = orig.transform.localScale;
            orig.transform.position = new Vector3(xPos, botCenterY, orig.transform.position.z);
            orig.transform.localScale = new Vector3(s.x, botLen, s.z);
            BoxCollider2D bc = orig.GetComponent<BoxCollider2D>();
            if (bc != null) bc.size = new Vector2(bc.size.x, 1f);

            float topLen = maxY - gapMaxY;
            float topCenterY = (gapMaxY + maxY) * 0.5f;
            GameObject top = Object.Instantiate(orig, orig.transform.parent);
            top.name = topName;
            top.transform.position = new Vector3(xPos, topCenterY, orig.transform.position.z);
            top.transform.localScale = new Vector3(s.x, topLen, s.z);
            BoxCollider2D topBc = top.GetComponent<BoxCollider2D>();
            if (topBc != null) topBc.size = new Vector2(topBc.size.x, 1f);
        }

        private static void SplitVerticalTrigger(string origName, string topName, float gapMinY, float gapMaxY, float minY, float maxY, float xPos)
        {
            GameObject orig = GameObject.Find(origName);
            if (orig == null || orig.transform.parent == null || orig.transform.parent.Find(topName) != null) return;

            BoxCollider2D bc = orig.GetComponent<BoxCollider2D>();
            if (bc == null) return;

            float botLen = gapMinY - minY;
            float botCenterY = (minY + gapMinY) * 0.5f;
            orig.transform.position = new Vector3(xPos, botCenterY, orig.transform.position.z);
            bc.size = new Vector2(bc.size.x, botLen);

            float topLen = maxY - gapMaxY;
            float topCenterY = (gapMaxY + maxY) * 0.5f;
            GameObject top = Object.Instantiate(orig, orig.transform.parent);
            top.name = topName;
            top.transform.position = new Vector3(xPos, topCenterY, orig.transform.position.z);
            BoxCollider2D topBc = top.GetComponent<BoxCollider2D>();
            if (topBc != null) topBc.size = new Vector2(topBc.size.x, topLen);
        }

        private static void SplitHorizontalCurb(string origName, string rightName, float gapMinX, float gapMaxX, float minX, float maxX, float yPos)
        {
            GameObject orig = GameObject.Find(origName);
            if (orig == null || orig.transform.parent == null || orig.transform.parent.Find(rightName) != null) return;

            float leftLen = gapMinX - minX;
            float leftCenterX = (minX + gapMinX) * 0.5f;
            Vector3 s = orig.transform.localScale;
            orig.transform.position = new Vector3(leftCenterX, yPos, orig.transform.position.z);
            orig.transform.localScale = new Vector3(leftLen, s.y, s.z);

            float rightLen = maxX - gapMaxX;
            float rightCenterX = (gapMaxX + maxX) * 0.5f;
            GameObject right = Object.Instantiate(orig, orig.transform.parent);
            right.name = rightName;
            right.transform.position = new Vector3(rightCenterX, yPos, orig.transform.position.z);
            right.transform.localScale = new Vector3(rightLen, s.y, s.z);
        }
    }
}
