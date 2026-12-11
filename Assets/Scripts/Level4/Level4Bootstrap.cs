using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TrafficTown2D.Level3;
using TrafficTown2D.UI;

namespace TrafficTown2D.Level4
{
    /// <summary>
    /// Ensures Level 4 always initializes an active MainCamera (Display 1), AudioListener,
    /// camera follow target, and healthy runtime UI/EventSystem on scene load.
    /// </summary>
    public sealed class Level4Bootstrap : MonoBehaviour
    {
        private const string SceneName = "Level4";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            if (SceneManager.GetActiveScene().name == SceneName)
            {
                EnsureLevel4CameraAndInput();
            }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneName)
            {
                EnsureLevel4CameraAndInput();
            }
        }

        private void Awake()
        {
            if (SceneManager.GetActiveScene().name == SceneName)
            {
                EnsureLevel4CameraAndInput();
            }
        }

        public static void EnsureLevel4CameraAndInput()
        {
            Camera cam = EnsureCamera();
            EnsureNightDarknessOverlay(cam);
            PatchLevel4IndianLeftLaneAndIntersection();
            LevelIntroController.HealRuntimeCanvasAndInput(null);
        }

        private static SpriteRenderer nightDarknessOverlay;
        private static Sprite runtimeSquareSprite;

        private static Sprite GetOrCreateRuntimeSquareSprite()
        {
            if (runtimeSquareSprite != null) return runtimeSquareSprite;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            runtimeSquareSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            return runtimeSquareSprite;
        }

        private static void EnsureNightDarknessOverlay(Camera cam)
        {
            if (cam == null) return;
            Transform existing = cam.transform.Find("NightDarknessOverlay");
            GameObject overlayObj = existing != null ? existing.gameObject : new GameObject("NightDarknessOverlay");
            if (existing == null)
            {
                overlayObj.transform.SetParent(cam.transform, false);
            }
            overlayObj.transform.localPosition = new Vector3(0f, 0f, 5f);
            overlayObj.transform.localRotation = Quaternion.identity;
            overlayObj.transform.localScale = new Vector3(70f, 45f, 1f);

            SpriteRenderer sr = overlayObj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = overlayObj.AddComponent<SpriteRenderer>();
            if (sr.sprite == null) sr.sprite = GetOrCreateRuntimeSquareSprite();
            sr.sortingOrder = 6; // Above road/curbs/crosswalks (-10..-1), below headlight BeamCones (8) & PlayerCar (10)
            nightDarknessOverlay = sr;

            PlayerHeadlightController hl = Object.FindAnyObjectByType<PlayerHeadlightController>(FindObjectsInactive.Include);
            UpdateNightDarkness(hl != null ? hl.CurrentMode : HeadlightMode.Off);
        }

        public static void UpdateNightDarkness(HeadlightMode mode)
        {
            if (nightDarknessOverlay == null)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Transform t = cam.transform.Find("NightDarknessOverlay");
                    if (t != null) nightDarknessOverlay = t.GetComponent<SpriteRenderer>();
                }
            }
            if (nightDarknessOverlay == null) return;

            float alpha = mode switch
            {
                HeadlightMode.HighBeam => 0.24f,
                HeadlightMode.LowBeam => 0.36f,
                _ => 0.60f
            };
            nightDarknessOverlay.color = new Color(0.02f, 0.03f, 0.09f, alpha);
        }

        private static void PatchLevel4IndianLeftLaneAndIntersection()
        {
            GameObject player = GameObject.Find("PlayerCar");
            if (player != null && player.transform.position.x > 0f)
            {
                Vector3 p = player.transform.position;
                player.transform.position = new Vector3(-1.1f, p.y, p.z);
            }

            GameObject oncoming = GameObject.Find("OncomingCar");
            if (oncoming != null && oncoming.transform.position.x < 0f)
            {
                Vector3 p = oncoming.transform.position;
                oncoming.transform.position = new Vector3(1.2f, p.y, p.z);
            }

            GameObject ambulance = GameObject.Find("AmbulanceVehicle");
            if (ambulance != null && ambulance.transform.position.x > 0f == false)
            {
                Vector3 p = ambulance.transform.position;
                ambulance.transform.position = new Vector3(1.0f, p.y, p.z);
            }

            string[] leftSideObjects = { "Sign_SchoolZone", "Sign_Speed20", "IntersectionTrafficLight" };
            for (int i = 0; i < leftSideObjects.Length; i++)
            {
                GameObject go = GameObject.Find(leftSideObjects[i]);
                if (go != null && go.transform.position.x > 0f)
                {
                    Vector3 p = go.transform.position;
                    go.transform.position = new Vector3(-3.8f, p.y, p.z);
                }
            }

            // Fix CrossRoad sorting order (-11 -> -10) and split continuous Left/Right curbs around CrossRoad (Y: 122.9..129.1)
            GameObject crossRoad = GameObject.Find("CrossRoad");
            if (crossRoad != null)
            {
                SpriteRenderer crossSr = crossRoad.GetComponent<SpriteRenderer>();
                if (crossSr != null) crossSr.sortingOrder = -10;
            }

            SplitVerticalSegment("LeftCurb", "LeftCurb_Top", 122.9f, 129.1f, -25f, 215f, -3.3f);
            SplitVerticalSegment("RightCurb", "RightCurb_Top", 122.9f, 129.1f, -25f, 215f, 3.3f);
            SplitVerticalTrigger("LeftShoulderTrigger", "LeftShoulderTrigger_Top", 122.9f, 129.1f, -25f, 215f, -3.8f);
            SplitVerticalTrigger("RightShoulderTrigger", "RightShoulderTrigger_Top", 122.9f, 129.1f, -25f, 215f, 3.8f);

            GameObject m4 = GameObject.Find("Mission4_Elements");
            Transform m4Tr = m4 != null ? m4.transform : null;
            if (m4Tr != null && m4Tr.Find("PlayerStopLine") == null)
            {
                GameObject dashRef = GameObject.Find("Dash_0") ?? GameObject.Find("LeftCurb");
                Sprite sqSprite = dashRef != null ? dashRef.GetComponent<SpriteRenderer>()?.sprite : null;
                if (sqSprite != null)
                {
                    GameObject stopLine = new GameObject("PlayerStopLine");
                    stopLine.transform.SetParent(m4Tr, false);
                    stopLine.transform.position = new Vector3(-1.65f, 122.3f, 0f);
                    stopLine.transform.localScale = new Vector3(3.3f, 0.35f, 1f);
                    SpriteRenderer slSr = stopLine.AddComponent<SpriteRenderer>();
                    slSr.sprite = sqSprite;
                    slSr.color = Color.white;
                    slSr.sortingOrder = -7;

                    // CrossRoad split curbs
                    GameObject curbRef = GameObject.Find("LeftCurb");
                    Color curbCol = curbRef != null && curbRef.GetComponent<SpriteRenderer>() != null
                        ? curbRef.GetComponent<SpriteRenderer>().color
                        : new Color(0.80f, 0.84f, 0.88f, 1f);
                    CreateWorldLine(m4Tr, "CrossRoadCurbTop_L", sqSprite, new Vector3(-9.65f, 129.19f, 0f), new Vector3(12.7f, 0.18f, 1f), curbCol, -9);
                    CreateWorldLine(m4Tr, "CrossRoadCurbTop_R", sqSprite, new Vector3(9.65f, 129.19f, 0f), new Vector3(12.7f, 0.18f, 1f), curbCol, -9);
                    CreateWorldLine(m4Tr, "CrossRoadCurbBot_L", sqSprite, new Vector3(-9.65f, 122.81f, 0f), new Vector3(12.7f, 0.18f, 1f), curbCol, -9);
                    CreateWorldLine(m4Tr, "CrossRoadCurbBot_R", sqSprite, new Vector3(9.65f, 122.81f, 0f), new Vector3(12.7f, 0.18f, 1f), curbCol, -9);

                    Color markCol = dashRef != null && dashRef.GetComponent<SpriteRenderer>() != null
                        ? dashRef.GetComponent<SpriteRenderer>().color
                        : new Color(0.95f, 0.80f, 0.25f, 1f);
                    for (float x = -14f; x <= 14f; x += 4f)
                    {
                        if (x >= -4f && x <= 4f) continue;
                        CreateWorldLine(m4Tr, $"CrossDash_{x}", sqSprite, new Vector3(x, 126f, 0f), new Vector3(2.2f, 0.18f, 1f), markCol, -8);
                    }
                }
            }
        }

        private static void CreateWorldLine(Transform parent, string name, Sprite spr, Vector3 pos, Vector3 scale, Color col, int order)
        {
            if (parent.Find(name) != null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.color = col;
            sr.sortingOrder = order;
        }

        private static void SplitVerticalSegment(string origName, string topName, float gapMinY, float gapMaxY, float minY, float maxY, float xPos)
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

        public static Camera EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                Camera[] allCameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < allCameras.Length; i++)
                {
                    if (allCameras[i] != null)
                    {
                        cam = allCameras[i];
                        break;
                    }
                }
            }

            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                cam = camObj.AddComponent<Camera>();
            }

            if (!cam.gameObject.activeSelf)
            {
                cam.gameObject.SetActive(true);
            }

            cam.tag = "MainCamera";
            cam.enabled = true;
            cam.targetDisplay = 0;
            cam.targetTexture = null;
            cam.orthographic = true;
            if (cam.orthographicSize < 1f) cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            if (cam.transform.position.z > -1f)
            {
                Vector3 pos = cam.transform.position;
                cam.transform.position = new Vector3(pos.x, pos.y, -10f);
            }

            UniversalAdditionalCameraData urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null) urpCam = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.enabled = true;
            urpCam.renderType = CameraRenderType.Base;

            AudioListener listener = cam.GetComponent<AudioListener>();
            if (listener == null)
            {
                AudioListener[] existingListeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (existingListeners.Length == 0)
                {
                    cam.gameObject.AddComponent<AudioListener>();
                }
            }
            else
            {
                listener.enabled = true;
            }

            TopDownCameraFollow camFollow = cam.GetComponent<TopDownCameraFollow>();
            if (camFollow == null)
            {
                camFollow = cam.gameObject.AddComponent<TopDownCameraFollow>();
            }
            camFollow.enabled = true;

            Level3PlayerCar playerCar = Object.FindAnyObjectByType<Level3PlayerCar>(FindObjectsInactive.Include);
            if (playerCar != null)
            {
                camFollow.SetTarget(playerCar.transform);
                camFollow.SetBounds(-6f, 210f);
            }

            return cam;
        }
    }
}
