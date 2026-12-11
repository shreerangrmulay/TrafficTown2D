using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TrafficTown2D.Core;

namespace TrafficTown2D.Level14
{
    /// <summary>
    /// Lightweight two-wheeler horn handler triggered via G / B keys, HUD Horn button,
    /// or MobileTouchControlsManager virtual G button. Synthesizes a crisp 2-tone horn clip
    /// and notifies nearby CurveOvertakeZone triggers.
    /// </summary>
    public class BikeHornController : MonoBehaviour
    {
        [SerializeField] private float cooldownSeconds = 0.45f;
        [SerializeField] private float hornVolume = 0.65f;

        private AudioSource audioSource;
        private static AudioClip cachedHornClip;
        private float lastHornTime = -10f;

        public float LastHornTime => lastHornTime;
        public event Action HornSounded;

        private void Awake()
        {
            EnsureAudio();
        }

        private void Update()
        {
            if (Time.timeScale <= 0.01f) return;

            bool pressed = false;
            var kb = Keyboard.current;
            if (kb != null && (kb.gKey.wasPressedThisFrame || kb.bKey.wasPressedThisFrame))
            {
                pressed = true;
            }
            if (!pressed)
            {
                try
                {
                    if (Input.GetKeyDown(KeyCode.G) || Input.GetKeyDown(KeyCode.B)) pressed = true;
                }
                catch { }
            }
            if (!pressed && GameInputHelper.WasVirtualGDown()) pressed = true;

            if (pressed) SoundHorn();
        }

        public void SoundHorn()
        {
            if (Time.timeScale <= 0.01f) return;
            if (Time.time - lastHornTime < cooldownSeconds) return;

            lastHornTime = Time.time;
            EnsureAudio();
            if (audioSource != null && cachedHornClip != null)
            {
                audioSource.PlayOneShot(cachedHornClip, hornVolume);
                TrafficTown2D.Audio.BackgroundMusicManager.Instance?.NotifySfxPlaying(0.9f);
            }
            HornSounded?.Invoke();
        }

        private void EnsureAudio()
        {
            if (audioSource == null)
            {
                audioSource = gameObject.GetComponent<AudioSource>();
                if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
                audioSource.priority = 64;
            }
            if (cachedHornClip == null)
            {
                cachedHornClip = BuildHornClip();
            }
        }

        private static AudioClip BuildHornClip()
        {
            const int sr = 22050;
            const float dur = 0.26f;
            int samples = Mathf.RoundToInt(sr * dur);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((dur - t) / 0.03f);
                // Dual-tone scooter/motorcycle horn (420 Hz + 528 Hz)
                float s = 0.55f * Mathf.Sin(2f * Mathf.PI * 420f * t)
                        + 0.45f * Mathf.Sin(2f * Mathf.PI * 528f * t);
                data[i] = Mathf.Clamp(s * 0.45f * env, -0.95f, 0.95f);
            }
            AudioClip clip = AudioClip.Create("BikeHornSFX", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
