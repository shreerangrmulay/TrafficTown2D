using UnityEngine;
using UnityEngine.SceneManagement;
using TrafficTown2D.Core;

namespace TrafficTown2D.Audio
{
    /// <summary>
    /// Persistent singleton managing background music (BGM) across MainMenu, Quiz, DidYouKnow, and Levels 1-14.
    /// Features dual-AudioSource 1.0s smooth crossfading, user-configurable baseline volume (default 0.35f),
    /// single-AudioListener enforcement, and automatic SFX ducking with an audible minimum floor.
    /// </summary>
    public class BackgroundMusicManager : MonoBehaviour
    {
        public static BackgroundMusicManager Instance { get; private set; }

        public const string MusicVolumePrefKey = "TT2D_MusicVolume";
        public const string MasterSoundMutedPrefKey = "TT2D_MasterSoundMuted";
        public const float DefaultMusicVolume = 0.35f;

        private const float MinAudibleDuckFloor = 0.05f;
        private const float DuckMultiplier = 0.25f;
        private const float DuckDownDuration = 0.12f;
        private const float RestoreDuration = 0.45f;
        private const float CrossfadeDuration = 1.0f;
        private const float SfxPollInterval = 0.10f;

        public static event System.Action AudioSettingsChanged;

        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private bool usingSourceA = true;

        private BgmTrackId? currentTrackId;
        private float currentMasterVolume = DefaultMusicVolume;
        private float crossfadeAlpha = 1f;
        private bool isCrossfading;
        private float pollTimer;
        private float explicitDuckTimer;
        private bool anySfxPlaying;

        public float MusicVolume { get; private set; } = DefaultMusicVolume;
        public bool IsMuted { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInitializeBeforeScene()
        {
            EnsureInstance();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitializeAfterScene()
        {
            BackgroundMusicManager mgr = EnsureInstance();
            if (mgr != null)
            {
                mgr.EnsureSingleAudioListener();
                mgr.UpdateTrackForScene(SceneManager.GetActiveScene().name);
            }
        }

        public static BackgroundMusicManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("BackgroundMusicManager");
            return go.AddComponent<BackgroundMusicManager>();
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
            LoadAudioPreferences();
            SetupAudioSources();
            EnsureSingleAudioListener();

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            GameSettingsManager.SettingsChanged -= OnGameSettingsChanged;
            GameSettingsManager.SettingsChanged += OnGameSettingsChanged;
        }

        private void Start()
        {
            EnsureSingleAudioListener();
            UpdateTrackForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                GameSettingsManager.SettingsChanged -= OnGameSettingsChanged;
                Instance = null;
            }
        }

        private void LoadAudioPreferences()
        {
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, DefaultMusicVolume));
            if (PlayerPrefs.HasKey(MasterSoundMutedPrefKey))
            {
                IsMuted = PlayerPrefs.GetInt(MasterSoundMutedPrefKey, 0) == 1;
            }
            else
            {
                IsMuted = !GameSettingsManager.MasterAudioEnabled;
                PlayerPrefs.SetInt(MasterSoundMutedPrefKey, IsMuted ? 1 : 0);
                PlayerPrefs.Save();
            }

            currentMasterVolume = IsMuted ? 0f : MusicVolume;
            ApplyListenerMuteState();
        }

        private void OnGameSettingsChanged()
        {
            bool shouldBeMuted = !GameSettingsManager.MasterAudioEnabled;
            if (IsMuted != shouldBeMuted)
            {
                IsMuted = shouldBeMuted;
                PlayerPrefs.SetInt(MasterSoundMutedPrefKey, IsMuted ? 1 : 0);
                PlayerPrefs.Save();
                ApplyListenerMuteState();
                AudioSettingsChanged?.Invoke();
            }
        }

        public void SetMusicVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (Mathf.Approximately(MusicVolume, clamped)) return;
            MusicVolume = clamped;
            PlayerPrefs.SetFloat(MusicVolumePrefKey, clamped);
            PlayerPrefs.Save();
            AudioSettingsChanged?.Invoke();
        }

        public void SetMuted(bool muted)
        {
            if (IsMuted == muted && GameSettingsManager.MasterAudioEnabled == !muted) return;
            IsMuted = muted;
            PlayerPrefs.SetInt(MasterSoundMutedPrefKey, muted ? 1 : 0);
            PlayerPrefs.Save();

            if (GameSettingsManager.MasterAudioEnabled != !muted)
            {
                GameSettingsManager.MasterAudioEnabled = !muted;
            }
            else
            {
                ApplyListenerMuteState();
            }

            AudioSettingsChanged?.Invoke();
        }

        public void ToggleMuted()
        {
            SetMuted(!IsMuted);
        }

        /// <summary>Notifies the manager that a gameplay SFX is playing so music ducks smoothly without cutting out.</summary>
        public void NotifySfxPlaying(float durationSeconds = 1.0f)
        {
            explicitDuckTimer = Mathf.Max(explicitDuckTimer, Mathf.Clamp(durationSeconds, 0.2f, 8.0f));
            anySfxPlaying = true;
        }

        private void ApplyListenerMuteState()
        {
            AudioListener.pause = IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        public void EnsureSingleAudioListener()
        {
            AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (listeners == null || listeners.Length == 0)
            {
                Camera mainCam = Camera.main;
                GameObject host = mainCam != null ? mainCam.gameObject : gameObject;
                if (host.GetComponent<AudioListener>() == null)
                {
                    host.AddComponent<AudioListener>();
                }
                return;
            }

            if (listeners.Length > 1)
            {
                AudioListener keep = null;
                Camera mainCam = Camera.main;
                if (mainCam != null) keep = mainCam.GetComponent<AudioListener>();
                if (keep == null) keep = listeners[0];

                for (int i = 0; i < listeners.Length; i++)
                {
                    if (listeners[i] != null && listeners[i] != keep)
                    {
                        Destroy(listeners[i]);
                    }
                }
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
            try
            {
                EnsureSingleAudioListener();
                ApplyListenerMuteState();
                UpdateTrackForScene(scene.name);
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
            }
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

            if (explicitDuckTimer > 0f)
            {
                explicitDuckTimer = Mathf.Max(0f, explicitDuckTimer - dt);
            }

            pollTimer += dt;
            if (pollTimer >= SfxPollInterval)
            {
                pollTimer = 0f;
                anySfxPlaying = explicitDuckTimer > 0f || DetectActiveNonBgmSfx();
            }
            else if (explicitDuckTimer > 0f)
            {
                anySfxPlaying = true;
            }

            float baselineTarget = IsMuted ? 0f : MusicVolume;
            float duckedTarget = (IsMuted || MusicVolume <= 0.001f)
                ? 0f
                : Mathf.Min(MusicVolume, Mathf.Max(MinAudibleDuckFloor, MusicVolume * DuckMultiplier));

            float targetGain = anySfxPlaying ? duckedTarget : baselineTarget;
            float delta = Mathf.Abs(baselineTarget - duckedTarget);
            float duration = anySfxPlaying ? DuckDownDuration : RestoreDuration;
            float speed = Mathf.Max(0.25f, delta / Mathf.Max(0.05f, duration));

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
