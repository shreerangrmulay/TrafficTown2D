using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrafficTown2D.Audio
{
    /// <summary>
    /// Persistent singleton managing background music (BGM) across MainMenu, Quiz, and Levels 1-10.
    /// Features dual-AudioSource 1.0s smooth crossfading, low non-intrusive baseline volume (0.25f),
    /// and automatic non-invasive SFX ducking (drops to 0.07f over 0.15s, restores over 0.5s).
    /// </summary>
    public class BackgroundMusicManager : MonoBehaviour
    {
        public static BackgroundMusicManager Instance { get; private set; }

        private const float BaselineVolume = 0.25f;
        private const float DuckedVolume = 0.07f;
        private const float DuckDownDuration = 0.15f;
        private const float RestoreDuration = 0.50f;
        private const float CrossfadeDuration = 1.0f;
        private const float SfxPollInterval = 0.10f;

        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private bool usingSourceA = true;

        private BgmTrackId? currentTrackId;
        private float currentMasterVolume = BaselineVolume;
        private float crossfadeAlpha = 1f;
        private bool isCrossfading;
        private float pollTimer;
        private bool anySfxPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitialize()
        {
            if (Instance != null) return;
            GameObject go = new GameObject("BackgroundMusicManager");
            go.AddComponent<BackgroundMusicManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            SetupAudioSources();

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Start()
        {
            UpdateTrackForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void SetupAudioSources()
        {
            bgmSourceA = CreateBgmSource("BGM_SourceA");
            bgmSourceB = CreateBgmSource("BGM_SourceB");
        }

        private AudioSource CreateBgmSource(string childName)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0f;
            src.volume = 0f;
            src.priority = 200; // Leave high-priority channels cleanly available for SFX
            return src;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UpdateTrackForScene(scene.name);
        }

        /// <summary>Switches to the designated BGM track for a scene name (no-op if already playing that track).</summary>
        public void UpdateTrackForScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            if (sceneName == "SplashScreen") return;

            BgmTrackId target = ResolveTrackForSceneName(sceneName);
            PlayTrack(target);
        }

        /// <summary>Allows dynamic level-switchers inside a single scene to trigger the appropriate track.</summary>
        public void SetTrackForLevel(int levelNumber)
        {
            if (levelNumber <= 0)
            {
                PlayTrack(BgmTrackId.MenuAndQuiz);
                return;
            }

            int clamped = Mathf.Clamp(levelNumber, 1, 14);
            PlayTrack((BgmTrackId)clamped);
        }

        public static BgmTrackId ResolveTrackForSceneName(string sceneName)
        {
            if (sceneName == "MainMenu" || sceneName == "Quiz")
            {
                return BgmTrackId.MenuAndQuiz;
            }

            if (sceneName.StartsWith("Level14")) return BgmTrackId.Level14;
            if (sceneName.StartsWith("Level13")) return BgmTrackId.Level13;
            if (sceneName.StartsWith("Level12")) return BgmTrackId.Level12;
            if (sceneName.StartsWith("Level11")) return BgmTrackId.Level11;
            if (sceneName.StartsWith("Level10")) return BgmTrackId.Level10;
            if (sceneName.StartsWith("Level9")) return BgmTrackId.Level9;
            if (sceneName.StartsWith("Level8")) return BgmTrackId.Level8;
            if (sceneName.StartsWith("Level7")) return BgmTrackId.Level7;
            if (sceneName.StartsWith("Level6")) return BgmTrackId.Level6;
            if (sceneName.StartsWith("Level5")) return BgmTrackId.Level5;
            if (sceneName.StartsWith("Level4")) return BgmTrackId.Level4;
            if (sceneName.StartsWith("Level3")) return BgmTrackId.Level3;
            if (sceneName.StartsWith("Level2")) return BgmTrackId.Level2;
            if (sceneName.StartsWith("Level1")) return BgmTrackId.Level1;

            return BgmTrackId.MenuAndQuiz;
        }

        private void PlayTrack(BgmTrackId targetId)
        {
            AudioSource currentActive = usingSourceA ? bgmSourceA : bgmSourceB;
            if (currentTrackId.HasValue && currentTrackId.Value == targetId && currentActive != null && currentActive.isPlaying)
            {
                return;
            }

            currentTrackId = targetId;
            AudioClip clip = BackgroundMusicSynth.GetOrCreateTrack(targetId);
            if (clip == null) return;

            // First track starts immediately from smooth fade-in; subsequent scene transitions crossfade over 1.0s
            bool hasPlayingTrack = currentActive != null && currentActive.isPlaying;
            if (!hasPlayingTrack)
            {
                usingSourceA = true;
                bgmSourceA.clip = clip;
                bgmSourceA.loop = true;
                bgmSourceA.time = 0f;
                bgmSourceA.volume = currentMasterVolume;
                bgmSourceA.Play();
                bgmSourceB.Stop();
                bgmSourceB.volume = 0f;
                crossfadeAlpha = 1f;
                isCrossfading = false;
                return;
            }

            usingSourceA = !usingSourceA;
            AudioSource incoming = usingSourceA ? bgmSourceA : bgmSourceB;
            incoming.clip = clip;
            incoming.loop = true;
            incoming.time = 0f;
            incoming.volume = 0f;
            incoming.Play();

            crossfadeAlpha = 0f;
            isCrossfading = true;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            pollTimer += dt;
            if (pollTimer >= SfxPollInterval)
            {
                pollTimer = 0f;
                anySfxPlaying = DetectActiveNonBgmSfx();
            }

            float targetGain = anySfxPlaying ? DuckedVolume : BaselineVolume;
            float speed = anySfxPlaying
                ? (BaselineVolume - DuckedVolume) / DuckDownDuration
                : (BaselineVolume - DuckedVolume) / RestoreDuration;

            currentMasterVolume = Mathf.MoveTowards(currentMasterVolume, targetGain, speed * dt);

            if (isCrossfading)
            {
                crossfadeAlpha = Mathf.MoveTowards(crossfadeAlpha, 1f, dt / CrossfadeDuration);
                ApplyVolumes(crossfadeAlpha);

                if (crossfadeAlpha >= 0.999f)
                {
                    isCrossfading = false;
                    AudioSource outgoing = usingSourceA ? bgmSourceB : bgmSourceA;
                    if (outgoing != null && outgoing.isPlaying)
                    {
                        outgoing.Stop();
                        outgoing.volume = 0f;
                    }
                }
            }
            else
            {
                ApplyVolumes(1f);
            }
        }

        private void ApplyVolumes(float incomingAlpha)
        {
            AudioSource incoming = usingSourceA ? bgmSourceA : bgmSourceB;
            AudioSource outgoing = usingSourceA ? bgmSourceB : bgmSourceA;

            if (incoming != null) incoming.volume = currentMasterVolume * incomingAlpha;
            if (outgoing != null) outgoing.volume = currentMasterVolume * (1f - incomingAlpha);
        }

        /// <summary>
        /// Non-invasively inspects active scene AudioSources without altering any SFX properties.
        /// </summary>
        private bool DetectActiveNonBgmSfx()
        {
            AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allSources.Length; i++)
            {
                AudioSource src = allSources[i];
                if (src == null || src == bgmSourceA || src == bgmSourceB) continue;
                if (src.isActiveAndEnabled && src.isPlaying && !src.mute && src.volume > 0.015f)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
