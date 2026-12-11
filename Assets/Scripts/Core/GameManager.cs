using System;
using UnityEngine;

namespace TrafficTown2D.Core
{
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Quiz,
        LevelComplete,
        GameOver
    }

    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>
        /// Development setting: When true, all 10 levels are accessible regardless of progression.
        /// </summary>
        public static bool UnlockAllLevelsForTesting { get; set; } = true;

        [SerializeField] private GameState startingState = GameState.MainMenu;

        public GameState CurrentState { get; private set; }

        public event Action<GameState> StateChanged;

        private void Awake()
        {
            if (gameObject.name.EndsWith("_Systems"))
            {
                if (Instance == null)
                {
                    GameObject services = GameObject.Find("Services") ?? new GameObject("Services");
                    if (services.GetComponent<GameManager>() == null)
                    {
                        services.AddComponent<GameManager>();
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
            SetState(startingState);
        }

        public void SetState(GameState newState)
        {
            if (CurrentState == newState)
            {
                return;
            }

            CurrentState = newState;
            Time.timeScale = newState == GameState.Paused ? 0f : 1f;
            StateChanged?.Invoke(CurrentState);
        }

        public void TogglePause()
        {
            SetState(CurrentState == GameState.Paused ? GameState.Playing : GameState.Paused);
        }
    }

    public enum HUDControlMode
    {
        DirectionButtons = 0,
        SteeringWheel = 1
    }

    /// <summary>
    /// Persists player-facing HUD, audio, and steering preferences via PlayerPrefs.
    /// </summary>
    public static class GameSettingsManager
    {
        private const string ControlModeKey = "TT_HUDControlMode";
        private const string SwapSidesKey = "TT_SwapControlSides";
        private const string MasterAudioKey = "TT_MasterAudioEnabled";
        private const string SensitivityKey = "TT_SteeringSensitivity";

        public static event Action SettingsChanged;

        public static HUDControlMode ControlMode
        {
            get => (HUDControlMode)Mathf.Clamp(PlayerPrefs.GetInt(ControlModeKey, 0), 0, 1);
            set
            {
                int clamped = Mathf.Clamp((int)value, 0, 1);
                if (PlayerPrefs.GetInt(ControlModeKey, 0) == clamped) return;
                PlayerPrefs.SetInt(ControlModeKey, clamped);
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        public static bool SwapControlSides
        {
            get => PlayerPrefs.GetInt(SwapSidesKey, 0) == 1;
            set
            {
                int v = value ? 1 : 0;
                if (PlayerPrefs.GetInt(SwapSidesKey, 0) == v) return;
                PlayerPrefs.SetInt(SwapSidesKey, v);
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        public static bool MasterAudioEnabled
        {
            get => PlayerPrefs.GetInt(MasterAudioKey, 1) == 1;
            set
            {
                int v = value ? 1 : 0;
                PlayerPrefs.SetInt(MasterAudioKey, v);
                PlayerPrefs.Save();
                ApplyAudioState();
                SettingsChanged?.Invoke();
            }
        }

        public static float SteeringSensitivity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey, 1f), 0.5f, 2.0f);
            set
            {
                float clamped = Mathf.Clamp(value, 0.5f, 2.0f);
                if (Mathf.Approximately(PlayerPrefs.GetFloat(SensitivityKey, 1f), clamped)) return;
                PlayerPrefs.SetFloat(SensitivityKey, clamped);
                PlayerPrefs.Save();
                SettingsChanged?.Invoke();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitOnLoad()
        {
            ApplyAudioState();
        }

        public static void ApplyAudioState()
        {
            bool enabled = MasterAudioEnabled;
            AudioListener.pause = !enabled;
            AudioListener.volume = enabled ? 1f : 0f;
        }
    }
}
