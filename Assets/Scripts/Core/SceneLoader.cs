using UnityEngine;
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

        /// <summary>Load a level by its 1-based number (1–14).</summary>
        public void LoadLevelByNumber(int levelNumber)
        {
            if (lastLoadFrame == Time.frameCount) return;
            lastLoadFrame = Time.frameCount;

            string sceneName = GetLevelSceneName(levelNumber);
            if (sceneName == null)
            {
                Debug.LogWarning($"SceneLoader: Invalid level number {levelNumber}");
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
        }

        public void LoadLevel2()
        {
            LoadLevelByNumber(2);
        }

        public void LoadLevel3()
        {
            LoadLevelByNumber(3);
        }

        public void LoadLevel4()
        {
            LoadLevelByNumber(4);
        }

        public void ReloadCurrentLevel()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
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
    }
}