using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TrafficTown2D.Core
{
    public sealed class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        public const string SplashScreenSceneName = "SplashScreen";
        public const string MainMenuSceneName = "MainMenu";
        public const string QuizSceneName = "Quiz";
        public const string FirstLevelSceneName = "Level1";
        public const string SecondLevelSceneName = "Level2";
        public const string ThirdLevelSceneName = "Level3";
        public const string FourthLevelSceneName = "Level4";
        public const string FifthLevelSceneName = "Level5";
        public const string SixthLevelSceneName = "Level6";
        public const string SeventhLevelSceneName = "Level7";
        public const string EighthLevelSceneName = "Level8";
        public const string NinthLevelSceneName = "Level9";
        public const string TenthLevelSceneName = "Level10";
        public const string EleventhLevelSceneName = "Level11";
        public const string TwelfthLevelSceneName = "Level12";
        public const string ThirteenthLevelSceneName = "Level13";
        public const string FourteenthLevelSceneName = "Level14";

        public const int TotalLevelCount = 14;

        private static readonly string[] LevelSceneNames =
        {
            FirstLevelSceneName, SecondLevelSceneName, ThirdLevelSceneName,
            FourthLevelSceneName, FifthLevelSceneName, SixthLevelSceneName,
            SeventhLevelSceneName, EighthLevelSceneName, NinthLevelSceneName,
            TenthLevelSceneName, EleventhLevelSceneName, TwelfthLevelSceneName,
            ThirteenthLevelSceneName, FourteenthLevelSceneName
        };

        private void Awake()
        {
            if (gameObject.name.EndsWith("_Systems"))
            {
                if (Instance == null)
                {
                    GameObject services = GameObject.Find("Services") ?? new GameObject("Services");
                    if (services.GetComponent<SceneLoader>() == null)
                    {
                        services.AddComponent<SceneLoader>();
                    }
                }
                Destroy(this);
                return;
            }

            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>Returns the scene name for a 1-based level number, or null if out of range.</summary>
        public static string GetLevelSceneName(int levelNumber)
        {
            int index = levelNumber - 1;
            if (index >= 0 && index < LevelSceneNames.Length)
                return LevelSceneNames[index];
            return null;
        }

        /// <summary>Returns the 1-based level number for the currently active scene, or 0 if not a level scene.</summary>
        public static int GetCurrentLevelNumber()
        {
            string activeName = SceneManager.GetActiveScene().name;
            for (int i = 0; i < LevelSceneNames.Length; i++)
            {
                if (LevelSceneNames[i] == activeName)
                    return i + 1;
            }

            var match = System.Text.RegularExpressions.Regex.Match(activeName, @"\d+");
            if (match.Success && int.TryParse(match.Value, out int parsed))
            {
                return parsed;
            }

            return 0;
        }

        public void LoadMainMenu()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.MainMenu);
            }
            LoadScene(MainMenuSceneName);
        }

        public void LoadQuiz()
        {
            Time.timeScale = 1f;
            LoadScene(QuizSceneName);
        }

        private int lastLoadFrame = -1;
        internal static bool isLoadingScene;

        /// <summary>Load a level by its 1-based number (1–14).</summary>
        public void LoadLevelByNumber(int levelNumber)
        {
            if (lastLoadFrame == Time.frameCount) return;
            lastLoadFrame = Time.frameCount;

            string sceneName = GetLevelSceneName(levelNumber);
            if (sceneName == null)
            {
                Debug.LogWarning($"[SceneLoader] Invalid level number {levelNumber}; returning to MainMenu.");
                LoadMainMenu();
                return;
            }

            Time.timeScale = 1f;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Playing);
            }
            LoadScene(sceneName);
        }

        public void LoadLevel()
        {
            LoadLevelByNumber(1);
        }

        public void LoadNextLevel()
        {
            int currentLevel = GetCurrentLevelNumber();
            if (currentLevel > 0 && currentLevel < TotalLevelCount)
            {
                LoadLevelByNumber(currentLevel + 1);
            }
            else
            {
                LoadMainMenu();
            }
        }

        public void LoadLevel2() => LoadLevelByNumber(2);
        public void LoadLevel3() => LoadLevelByNumber(3);
        public void LoadLevel4() => LoadLevelByNumber(4);

        public void ReloadCurrentLevel()
        {
            string activeName = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(activeName))
            {
                LoadSceneSafe(activeName);
            }
            else
            {
                Time.timeScale = 1f;
                GameInputHelper.ResetAllVirtualInputs();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        public void LoadScene(string sceneName)
        {
            LoadSceneSafe(sceneName);
        }

        /// <summary>
        /// Centralized, validated scene loader safe for Android/IL2CPP builds.
        /// Verifies CanStreamedLevelBeLoaded, restores timeScale, resets virtual inputs,
        /// and prevents duplicate loads before calling SceneManager.LoadSceneAsync.
        /// </summary>
        public static void LoadSceneSafe(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[SceneLoader] LoadSceneSafe called with empty scene name.");
                return;
            }

            Time.timeScale = 1f;
            GameInputHelper.ResetAllVirtualInputs();

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[SceneLoader] Scene '{sceneName}' is not in Build Settings / cannot be loaded! Falling back to MainMenu.");
                if (sceneName != MainMenuSceneName && Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
                {
                    SceneManager.LoadScene(MainMenuSceneName);
                }
                return;
            }

            if (isLoadingScene) return;
            isLoadingScene = true;

            try
            {
                AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                if (op == null)
                {
                    isLoadingScene = false;
                    SceneManager.LoadScene(sceneName);
                    return;
                }
                op.completed += _ => isLoadingScene = false;
            }
            catch (System.Exception ex)
            {
                isLoadingScene = false;
                Debug.LogException(ex);
                SceneManager.LoadScene(sceneName);
            }
        }
    }

    /// <summary>
    /// Resolves sprites consistently in both the Unity Editor and standalone builds
    /// (Windows, Android, WebGL) without failing on "Assets/..." paths at runtime.
    /// </summary>
    public static class RuntimeSpriteLoader
    {
        public static Sprite LoadSprite(string path, Sprite fallback = null)
        {
            if (string.IsNullOrEmpty(path)) return fallback;

#if UNITY_EDITOR
            if (path.StartsWith("Assets/"))
            {
                Sprite editorSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (editorSprite != null) return editorSprite;
            }
#endif

            string normalized = path.Replace('\\', '/');
            int dotIndex = normalized.LastIndexOf('.');
            if (dotIndex > normalized.LastIndexOf('/'))
            {
                normalized = normalized.Substring(0, dotIndex);
            }

            Sprite s = Resources.Load<Sprite>(normalized);
            if (s != null) return s;

            const string assetsResourcesPrefix = "Assets/Resources/";
            if (normalized.StartsWith(assetsResourcesPrefix))
            {
                s = Resources.Load<Sprite>(normalized.Substring(assetsResourcesPrefix.Length));
                if (s != null) return s;
            }

            const string assetsPrefix = "Assets/";
            if (normalized.StartsWith(assetsPrefix))
            {
                string withoutAssets = normalized.Substring(assetsPrefix.Length);
                s = Resources.Load<Sprite>(withoutAssets);
                if (s != null) return s;
            }
            else if (!normalized.StartsWith("Sprites/"))
            {
                s = Resources.Load<Sprite>("Sprites/" + normalized);
                if (s != null) return s;
            }

            string fileName = System.IO.Path.GetFileName(normalized);
            if (!string.IsNullOrEmpty(fileName))
            {
                s = Resources.Load<Sprite>("Level6/" + fileName);
                if (s != null) return s;

                s = Resources.Load<Sprite>("Level5/" + fileName);
                if (s != null) return s;
            }

            return fallback;
        }

        private static Material cachedDefaultSpriteMaterial;

        /// <summary>
        /// Returns a valid Sprite material even when Shader.Find strips shaders in Android IL2CPP builds.
        /// </summary>
        public static Material CreateDefaultSpriteMaterial()
        {
            Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("UI/Default");
            if (sh != null)
            {
                return new Material(sh);
            }

            if (cachedDefaultSpriteMaterial == null)
            {
                GameObject temp = new GameObject("__TempSpriteMatProbe");
                SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
                if (sr != null && sr.sharedMaterial != null)
                {
                    cachedDefaultSpriteMaterial = new Material(sr.sharedMaterial);
                }
                Object.Destroy(temp);
            }

            return cachedDefaultSpriteMaterial != null ? new Material(cachedDefaultSpriteMaterial) : null;
        }
    }

    /// <summary>
    /// Ensures every loaded Level scene (especially baked Levels 1 and 2) has a valid URP 2D Camera,
    /// AudioListener, and single InputSystem EventSystem on Android/IL2CPP builds.
    /// </summary>
    public static class LevelSceneRuntimeGuard
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterGuard()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            SceneLoader.isLoadingScene = false;
            if (string.IsNullOrEmpty(scene.name) || !scene.name.StartsWith("Level")) return;

            try
            {
                Camera cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
                if (cam == null)
                {
                    GameObject camGo = new GameObject("Main Camera");
                    camGo.tag = "MainCamera";
                    cam = camGo.AddComponent<Camera>();
                    cam.orthographic = true;
                    cam.orthographicSize = 5.4f;
                }
                if (cam.GetComponent<UniversalAdditionalCameraData>() == null)
                {
                    cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                }
                if (Object.FindAnyObjectByType<AudioListener>() == null && cam.GetComponent<AudioListener>() == null)
                {
                    cam.gameObject.AddComponent<AudioListener>();
                }
                if (Object.FindAnyObjectByType<Light2D>() == null)
                {
                    Light2D globalLight = new GameObject("Global Light 2D").AddComponent<Light2D>();
                    globalLight.lightType = Light2D.LightType.Global;
                    globalLight.intensity = 1f;
                    globalLight.color = Color.white;
                }

                if (scene.name == SceneLoader.FirstLevelSceneName || scene.name == SceneLoader.SecondLevelSceneName)
                {
                    GameObject rz = GameObject.Find("RoadZone");
                    if (rz != null && rz.GetComponent<TrafficTown2D.Gameplay.RoadZone>() == null)
                    {
                        rz.AddComponent<TrafficTown2D.Gameplay.RoadZone>();
                    }
                    GameObject sz = GameObject.Find("SafeZone");
                    if (sz != null && sz.GetComponent<TrafficTown2D.Gameplay.SafeZone>() == null)
                    {
                        sz.AddComponent<TrafficTown2D.Gameplay.SafeZone>();
                    }
                }

                EventSystem[] allEs = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                EventSystem primaryEs = null;
                for (int i = 0; i < allEs.Length; i++)
                {
                    if (allEs[i] == null) continue;
                    if (primaryEs == null)
                    {
                        primaryEs = allEs[i];
                    }
                    else
                    {
                        Object.Destroy(allEs[i].gameObject);
                    }
                }
                if (primaryEs == null)
                {
                    primaryEs = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
                }
                if (!primaryEs.gameObject.activeSelf) primaryEs.gameObject.SetActive(true);
                primaryEs.enabled = true;

                InputSystemUIInputModule uiMod = primaryEs.GetComponent<InputSystemUIInputModule>();
                if (uiMod == null) uiMod = primaryEs.gameObject.AddComponent<InputSystemUIInputModule>();
                uiMod.enabled = true;
                if (uiMod.actionsAsset == null) uiMod.AssignDefaultActions();

                StandaloneInputModule legacyMod = primaryEs.GetComponent<StandaloneInputModule>();
                if (legacyMod != null) legacyMod.enabled = false;
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }
        }
    }

    /// <summary>
    /// Renders dynamic, pulsing painted road arrows/chevrons directly on the asphalt along the
    /// active mission route (including detour routes) on map-based levels (Level 6 & Level 7).
    /// </summary>
    public sealed class RoadDirectionGuide : MonoBehaviour
    {
        private readonly System.Collections.Generic.List<SpriteRenderer> arrowPool = new System.Collections.Generic.List<SpriteRenderer>();
        private int activeCount;
        private static Sprite arrowSprite;

        public static RoadDirectionGuide GetOrCreate(string name = "RoadDirectionGuide")
        {
            RoadDirectionGuide existing = Object.FindAnyObjectByType<RoadDirectionGuide>();
            if (existing != null) return existing;
            GameObject go = new GameObject(name);
            return go.AddComponent<RoadDirectionGuide>();
        }

        public void SetActiveRoute(Vector2[] waypoints, float spacing = 5.5f, int sortingOrder = 1)
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                HideAll();
                return;
            }

            Sprite spr = GetOrCreateArrowSprite();
            int idx = 0;

            for (int seg = 0; seg < waypoints.Length - 1; seg++)
            {
                Vector2 a = waypoints[seg];
                Vector2 b = waypoints[seg + 1];
                Vector2 delta = b - a;
                float len = delta.magnitude;
                if (len < 0.5f) continue;

                Vector2 dir = delta / len;
                float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                int steps = Mathf.Max(1, Mathf.FloorToInt(len / spacing));
                for (int s = 0; s < steps; s++)
                {
                    float t = (s + 0.5f) / steps;
                    Vector2 pos = Vector2.Lerp(a, b, t);

                    // At the final step before a turn, angle slightly toward the next segment for clear turn cues
                    float finalAngle = angleDeg;
                    if (s == steps - 1 && seg < waypoints.Length - 2)
                    {
                        Vector2 nextDir = (waypoints[seg + 2] - b).normalized;
                        Vector2 blended = (dir + nextDir * 0.55f).normalized;
                        finalAngle = Mathf.Atan2(blended.y, blended.x) * Mathf.Rad2Deg - 90f;
                    }

                    SpriteRenderer sr = GetArrow(idx++, spr, sortingOrder);
                    sr.transform.position = new Vector3(pos.x, pos.y, 0f);
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, finalAngle);
                    sr.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
                    sr.gameObject.SetActive(true);
                }
            }

            activeCount = idx;
            for (int i = activeCount; i < arrowPool.Count; i++)
            {
                if (arrowPool[i] != null) arrowPool[i].gameObject.SetActive(false);
            }
        }

        public void HideAll()
        {
            activeCount = 0;
            for (int i = 0; i < arrowPool.Count; i++)
            {
                if (arrowPool[i] != null) arrowPool[i].gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (activeCount <= 0) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.0f);
            Color baseCol = Color.Lerp(new Color(0.15f, 0.88f, 0.98f, 0.72f), new Color(1.0f, 0.78f, 0.15f, 0.95f), pulse);
            for (int i = 0; i < activeCount && i < arrowPool.Count; i++)
            {
                if (arrowPool[i] != null)
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.0f - i * 0.45f);
                    Color c = baseCol;
                    c.a = Mathf.Lerp(0.42f, 0.92f, wave);
                    arrowPool[i].color = c;
                }
            }
        }

        private SpriteRenderer GetArrow(int index, Sprite spr, int sortingOrder)
        {
            while (arrowPool.Count <= index)
            {
                GameObject go = new GameObject($"RoadArrow_{arrowPool.Count}");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.sortingOrder = sortingOrder;
                arrowPool.Add(sr);
            }
            SpriteRenderer existing = arrowPool[index];
            existing.sprite = spr;
            existing.sortingOrder = sortingOrder;
            return existing;
        }

        private static Sprite GetOrCreateArrowSprite()
        {
            if (arrowSprite != null) return arrowSprite;
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - size * 0.5f) / (size * 0.5f);
                    float ny = (y - size * 0.5f) / (size * 0.5f);
                    // Crisp upward chevron + stem
                    bool inChevron = ny >= -0.05f && ny <= 0.78f && Mathf.Abs(nx) <= (0.78f - ny) * 1.05f && (ny >= 0.45f - Mathf.Abs(nx) * 0.95f);
                    bool inSecondChevron = ny >= -0.62f && ny <= 0.22f && Mathf.Abs(nx) <= (0.22f - ny) * 1.05f && (ny >= -0.10f - Mathf.Abs(nx) * 0.95f);
                    px[y * size + x] = (inChevron || inSecondChevron) ? Color.white : Color.clear;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
            return arrowSprite;
        }
    }
}