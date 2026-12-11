using System;
using UnityEngine;

namespace TrafficTown2D.Level10
{
    /// <summary>
    /// Procedural Web/Runtime SFX synthesizer for Level 10 Railway Crossings.
    /// Generates cached AudioClips for crossing bells, Doppler train horns,
    /// rhythmic rail clatter, engine sputter/crank, warning buzzers, and success chimes.
    /// </summary>
    public class Level10Audio : MonoBehaviour
    {
        public static Level10Audio Instance { get; private set; }

        private const int SampleRate = 22050;

        private AudioSource bellSource;
        private AudioSource clatterSource;
        private AudioSource hornSource;
        private AudioSource sfxSource;

        private AudioClip bellClip;
        private AudioClip clatterClip;
        private AudioClip hornClip;
        private AudioClip sputterClip;
        private AudioClip crankClip;
        private AudioClip chimeClip;
        private AudioClip buzzerClip;

        private bool bellActive;
        private float clatterIntensity;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeSources();
            GenerateClips();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void InitializeSources()
        {
            bellSource = CreateSource("BellSource", true, 0.32f);
            clatterSource = CreateSource("ClatterSource", true, 0f);
            hornSource = CreateSource("HornSource", false, 0.45f);
            sfxSource = CreateSource("SfxSource", false, 0.55f);
        }

        private AudioSource CreateSource(string childName, bool loop, float volume)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.volume = volume;
            src.spatialBlend = 0f;
            return src;
        }

        private void GenerateClips()
        {
            bellClip = BuildBellClip();
            clatterClip = BuildRailClatterClip();
            hornClip = BuildTrainHornClip();
            sputterClip = BuildEngineSputterClip();
            crankClip = BuildStarterCrankClip();
            chimeClip = BuildPositiveChimeClip();
            buzzerClip = BuildWarningBuzzerClip();

            if (bellSource != null) bellSource.clip = bellClip;
            if (clatterSource != null) clatterSource.clip = clatterClip;
        }

        /// <summary>Starts or stops the clanging metallic crossing bell.</summary>
        public void SetCrossingBellActive(bool active)
        {
            bellActive = active;
            if (bellSource == null || bellClip == null) return;

            if (active)
            {
                if (!bellSource.isPlaying) bellSource.Play();
            }
            else if (bellSource.isPlaying)
            {
                bellSource.Stop();
            }
        }

        /// <summary>Updates rhythmic rail clatter volume and pitch from train proximity.</summary>
        public void SetRailClatter(float proximity01, float speedNorm)
        {
            clatterIntensity = Mathf.Clamp01(proximity01);
            if (clatterSource == null || clatterClip == null) return;

            if (clatterIntensity > 0.02f && Time.timeScale > 0.01f)
            {
                if (!clatterSource.isPlaying) clatterSource.Play();
                clatterSource.volume = 0.38f * clatterIntensity;
                clatterSource.pitch = Mathf.Lerp(0.85f, 1.35f, Mathf.Clamp01(speedNorm));
            }
            else if (clatterSource.isPlaying)
            {
                clatterSource.Stop();
            }
        }

        /// <summary>Plays a distant-to-loud train horn with Doppler pitch shift.</summary>
        public void PlayTrainHorn(float proximity01, bool approaching)
        {
            if (hornSource == null || hornClip == null) return;
            float clamped = Mathf.Clamp01(proximity01);
            hornSource.pitch = approaching
                ? Mathf.Lerp(1.06f, 1.14f, clamped)
                : Mathf.Lerp(0.92f, 0.84f, 1f - clamped);
            hornSource.volume = Mathf.Lerp(0.18f, 0.62f, clamped);
            hornSource.PlayOneShot(hornClip, 1f);
            TrafficTown2D.Audio.BackgroundMusicManager.Instance?.NotifySfxPlaying(1.4f);
        }

        public void PlayEngineSputter()
        {
            if (sfxSource != null && sputterClip != null)
            {
                sfxSource.PlayOneShot(sputterClip, 0.75f);
                TrafficTown2D.Audio.BackgroundMusicManager.Instance?.NotifySfxPlaying(0.8f);
            }
        }

        public void PlayStarterCrank(float progress01)
        {
            if (sfxSource == null || crankClip == null) return;
            sfxSource.pitch = Mathf.Lerp(0.92f, 1.25f, Mathf.Clamp01(progress01));
            sfxSource.PlayOneShot(crankClip, 0.6f);
            sfxSource.pitch = 1f;
            TrafficTown2D.Audio.BackgroundMusicManager.Instance?.NotifySfxPlaying(0.6f);
        }

        public void PlayPositiveChime()
        {
            if (sfxSource != null && chimeClip != null)
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(chimeClip, 0.55f);
                TrafficTown2D.Audio.BackgroundMusicManager.Instance?.NotifySfxPlaying(0.9f);
            }
        }

        public void PlayWarningBuzzer()
        {
            if (sfxSource != null && buzzerClip != null)
            {
                sfxSource.pitch = 1f;
                sfxSource.PlayOneShot(buzzerClip, 0.5f);
                TrafficTown2D.Audio.BackgroundMusicManager.Instance?.NotifySfxPlaying(1.1f);
            }
        }

        public void StopAllLoops()
        {
            SetCrossingBellActive(false);
            SetRailClatter(0f, 0f);
            if (hornSource != null) hornSource.Stop();
        }

        private void Update()
        {
            if (Time.timeScale <= 0.01f)
            {
                if (bellSource != null && bellSource.isPlaying) bellSource.Pause();
                if (clatterSource != null && clatterSource.isPlaying) clatterSource.Pause();
            }
            else
            {
                if (bellActive && bellSource != null && !bellSource.isPlaying && bellClip != null)
                    bellSource.UnPause();
                if (clatterIntensity > 0.02f && clatterSource != null && !clatterSource.isPlaying && clatterClip != null)
                    clatterSource.UnPause();
            }
        }

        private static AudioClip BuildBellClip()
        {
            float duration = 0.55f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 9.5f);
                float strike = Mathf.Sin(2f * Mathf.PI * 980f * t) * 0.55f
                             + Mathf.Sin(2f * Mathf.PI * 1470f * t) * 0.35f
                             + Mathf.Sin(2f * Mathf.PI * 2420f * t) * 0.18f;
                data[i] = Mathf.Clamp(strike * env * 0.6f, -1f, 1f);
            }
            return CreateClip("L10_Bell", data);
        }

        private static AudioClip BuildTrainHornClip()
        {
            float duration = 1.05f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float fadeIn = Mathf.Clamp01(t / 0.08f);
                float fadeOut = Mathf.Clamp01((duration - t) / 0.2f);
                float env = fadeIn * fadeOut;
                float chord = Mathf.Sin(2f * Mathf.PI * 277.18f * t) * 0.45f
                            + Mathf.Sin(2f * Mathf.PI * 349.23f * t) * 0.38f
                            + Mathf.Sin(2f * Mathf.PI * 440.00f * t) * 0.30f;
                float grit = Mathf.Sin(2f * Mathf.PI * 554.36f * t) * 0.12f;
                data[i] = Mathf.Clamp((float)Math.Tanh((chord + grit) * 1.4f) * env * 0.55f, -1f, 1f);
            }
            return CreateClip("L10_TrainHorn", data);
        }

        private static AudioClip BuildRailClatterClip()
        {
            float duration = 0.65f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(1007);
            float[] beatTimes = { 0.05f, 0.17f, 0.38f, 0.50f };
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float rumble = Mathf.Sin(2f * Mathf.PI * 58f * t) * 0.14f;
                float click = 0f;
                for (int b = 0; b < beatTimes.Length; b++)
                {
                    float dt = t - beatTimes[b];
                    if (dt >= 0f && dt < 0.045f)
                    {
                        float pulse = Mathf.Exp(-dt * 95f);
                        float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                        click += (noise * 0.55f + Mathf.Sin(2f * Mathf.PI * 165f * dt) * 0.45f) * pulse;
                    }
                }
                data[i] = Mathf.Clamp((rumble + click) * 0.65f, -1f, 1f);
            }
            return CreateClip("L10_RailClatter", data);
        }

        private static AudioClip BuildEngineSputterClip()
        {
            float duration = 0.85f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(420);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float chug = Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 7.5f * t));
                float decay = 1f - (t / duration);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f;
                float tone = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 38f, t / duration) * t);
                data[i] = Mathf.Clamp((tone * 0.65f + noise) * chug * decay * 0.65f, -1f, 1f);
            }
            return CreateClip("L10_EngineSputter", data);
        }

        private static AudioClip BuildStarterCrankClip()
        {
            float duration = 0.16f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.PI * (t / duration));
                float crank = Mathf.Sin(2f * Mathf.PI * 145f * t) * 0.55f
                            + Mathf.Sin(2f * Mathf.PI * 290f * t) * 0.28f;
                data[i] = Mathf.Clamp(crank * env * 0.6f, -1f, 1f);
            }
            return CreateClip("L10_StarterCrank", data);
        }

        private static AudioClip BuildPositiveChimeClip()
        {
            float duration = 0.42f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float freq = t < 0.14f ? 523.25f : (t < 0.28f ? 659.25f : 783.99f);
                float segT = t % 0.14f;
                float env = Mathf.Exp(-segT * 10f);
                data[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f, -1f, 1f);
            }
            return CreateClip("L10_PositiveChime", data);
        }

        private static AudioClip BuildWarningBuzzerClip()
        {
            float duration = 0.28f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float env = 1f - (t / duration);
                float wave = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 185f * t)) * 0.35f;
                data[i] = Mathf.Clamp(wave * env, -1f, 1f);
            }
            return CreateClip("L10_WarningBuzzer", data);
        }

        private static AudioClip CreateClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
