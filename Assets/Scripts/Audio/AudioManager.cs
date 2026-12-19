using UnityEngine;

namespace CanalKeeper
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Victory & Game Over Clips (Assign Custom or Use Procedural Defaults)")]
        public AudioClip levelCompletedClip;
        public AudioClip gameOverClip;

        private AudioClip coinClip;
        private AudioClip buildClip;
        private AudioClip upgradeClip;
        private AudioClip damClip;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
            }
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            coinClip = Resources.Load<AudioClip>("sfx_coin");
            buildClip = Resources.Load<AudioClip>("sfx_build");
            upgradeClip = Resources.Load<AudioClip>("sfx_upgrade");
            damClip = Resources.Load<AudioClip>("sfx_dam");

            if (levelCompletedClip == null) levelCompletedClip = GenerateLevelCompletedFanfare();
            if (gameOverClip == null) gameOverClip = GenerateGameOverSplash();

            AudioClip cozyAmbience = GenerateCozyRiversideLoop();
            if (cozyAmbience != null)
            {
                bgmSource.clip = cozyAmbience;
                bgmSource.Play();
            }

            ApplySavedVolumes();
        }

        /// <summary>
        /// Generates a warm, bright, seamless 8-second daytime riverside soundscape:
        /// soft flowing brook water + gentle major-chord sunlit pad + light acoustic plucks.
        /// </summary>
        private AudioClip GenerateCozyRiversideLoop()
        {
            const int sampleRate = 44100;
            const float durationSeconds = 8.0f;
            int totalSamples = Mathf.RoundToInt(sampleRate * durationSeconds);
            float[] samples = new float[totalSamples];

            // Warm C-major sunlit pad frequencies (C4, E4, G4, B4)
            float[] padFreqs = { 261.63f, 329.63f, 392.00f, 493.88f };

            // Gentle acoustic harp/kalimba major pentatonic plucks across 8 seconds
            float[] pluckTimes = { 0.0f, 1.0f, 2.0f, 3.0f, 4.0f, 5.0f, 6.0f, 7.0f };
            float[] pluckFreqs = { 523.25f, 659.25f, 783.99f, 587.33f, 659.25f, 783.99f, 880.00f, 783.99f };

            // Simple deterministic LCG + 2-pole low-pass filter for soft babbling river water
            uint rng = 241990u;
            float lp1 = 0f;
            float lp2 = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float loopPhase = (float)i / totalSamples;

                // 1. Soft flowing water stream (warm low-pass noise with gentle wave modulation)
                rng = rng * 1664525u + 1013904223u;
                float white = ((rng & 0xFFFF) / 32768f) - 1f;
                lp1 += 0.055f * (white - lp1);
                lp2 += 0.040f * (lp1 - lp2);
                float waterSwell = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * loopPhase * 2f);
                float water = lp2 * 0.42f * waterSwell;

                // 2. Warm major-7th daytime pad (breathing gently in loop)
                float padEnv = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * loopPhase);
                float pad = 0f;
                for (int p = 0; p < padFreqs.Length; p++)
                {
                    float freq = Mathf.Round(padFreqs[p] * durationSeconds) / durationSeconds;
                    pad += Mathf.Sin(2f * Mathf.PI * freq * t) * (p == 0 ? 0.30f : 0.22f);
                }
                pad *= 0.14f * padEnv;

                // 3. Light cozy major-chord plucks
                float pluck = 0f;
                for (int k = 0; k < pluckTimes.Length; k++)
                {
                    float dt = t - pluckTimes[k];
                    if (dt < 0f) dt += durationSeconds;
                    if (dt >= 0f && dt < 1.35f)
                    {
                        float attack = Mathf.Clamp01(dt / 0.015f);
                        float decay = Mathf.Exp(-dt * 3.4f);
                        float note = Mathf.Sin(2f * Mathf.PI * pluckFreqs[k] * dt) * 0.75f
                                   + Mathf.Sin(2f * Mathf.PI * pluckFreqs[k] * 2f * dt) * 0.20f;
                        pluck += note * attack * decay * 0.16f;
                    }
                }

                // Seamless loop edge crossfade (first/last 0.06s)
                float edgeFade = 1f;
                int fadeSamples = Mathf.RoundToInt(sampleRate * 0.06f);
                if (i < fadeSamples) edgeFade = (float)i / fadeSamples;
                else if (i > totalSamples - fadeSamples) edgeFade = (float)(totalSamples - i) / fadeSamples;

                samples[i] = Mathf.Clamp((water + pad + pluck) * edgeFade, -0.9f, 0.9f);
            }

            AudioClip clip = AudioClip.Create("CozyRiversideAmbience", totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public bool IsSfxMuted => SaveSystem.Data.sfxMuted;

        public void ApplySavedVolumes()
        {
            float master = SaveSystem.Data.masterVolume;
            float sfx = SaveSystem.Data.sfxVolume;
            bool muted = SaveSystem.Data.sfxMuted;
            AudioListener.volume = master;
            if (bgmSource != null) bgmSource.volume = 0.30f * master;
            if (sfxSource != null)
            {
                sfxSource.volume = sfx * master;
                sfxSource.mute = muted;
            }
        }

        public void SetMasterVolume(float val)
        {
            SaveSystem.Data.masterVolume = Mathf.Clamp01(val);
            ApplySavedVolumes();
            SaveSystem.Save();
        }

        public void SetSfxVolume(float val)
        {
            SaveSystem.Data.sfxVolume = Mathf.Clamp01(val);
            ApplySavedVolumes();
            SaveSystem.Save();
        }

        public void SetSfxMuted(bool muted)
        {
            SaveSystem.Data.sfxMuted = muted;
            ApplySavedVolumes();
            SaveSystem.Save();
        }

        public void PlayCoin() { if (coinClip != null && sfxSource != null && !sfxSource.mute) sfxSource.PlayOneShot(coinClip, 0.45f); }
        public void PlayBuild() { if (buildClip != null && sfxSource != null && !sfxSource.mute) sfxSource.PlayOneShot(buildClip, 0.85f); }
        public void PlayUpgrade() { if (upgradeClip != null && sfxSource != null && !sfxSource.mute) sfxSource.PlayOneShot(upgradeClip, 0.85f); }
        public void PlayDamToggle() { if (damClip != null && sfxSource != null && !sfxSource.mute) sfxSource.PlayOneShot(damClip, 0.9f); }
        public void PlayWin() { if (levelCompletedClip != null && sfxSource != null && !sfxSource.mute) sfxSource.PlayOneShot(levelCompletedClip, 0.95f); }
        public void PlayFail() { if (gameOverClip != null && sfxSource != null && !sfxSource.mute) sfxSource.PlayOneShot(gameOverClip, 0.95f); }

        /// <summary>
        /// Upbeat celebratory hydro/water chime fanfare (C5-E5-G5-C6 arpeggio + sparkle).
        /// </summary>
        private AudioClip GenerateLevelCompletedFanfare()
        {
            const int sampleRate = 44100;
            const float duration = 1.45f;
            int totalSamples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[totalSamples];

            float[] noteTimes = { 0.00f, 0.12f, 0.24f, 0.38f, 0.56f };
            float[] noteFreqs = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float sum = 0f;
                for (int n = 0; n < noteTimes.Length; n++)
                {
                    float dt = t - noteTimes[n];
                    if (dt >= 0f)
                    {
                        float attack = Mathf.Clamp01(dt / 0.01f);
                        float decay = Mathf.Exp(-dt * (n >= 3 ? 2.8f : 5.2f));
                        float chime = Mathf.Sin(2f * Mathf.PI * noteFreqs[n] * dt) * 0.65f
                                    + Mathf.Sin(2f * Mathf.PI * noteFreqs[n] * 2f * dt) * 0.25f
                                    + Mathf.Sin(2f * Mathf.PI * noteFreqs[n] * 3f * dt) * 0.10f;
                        sum += chime * attack * decay * 0.34f;
                    }
                }
                data[i] = Mathf.Clamp(sum, -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create("SFX_LevelCompleted_Fanfare", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Playful descending splash-down / water-fail sound.
        /// </summary>
        private AudioClip GenerateGameOverSplash()
        {
            const int sampleRate = 44100;
            const float duration = 1.15f;
            int totalSamples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[totalSamples];

            float[] noteTimes = { 0.00f, 0.18f, 0.36f, 0.55f };
            float[] noteFreqs = { 392.00f, 329.63f, 261.63f, 196.00f };
            uint rng = 987654u;
            float lp = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float sum = 0f;
                for (int n = 0; n < noteTimes.Length; n++)
                {
                    float dt = t - noteTimes[n];
                    if (dt >= 0f)
                    {
                        float attack = Mathf.Clamp01(dt / 0.012f);
                        float decay = Mathf.Exp(-dt * 4.5f);
                        float bend = 1f - Mathf.Clamp01(dt * 0.18f);
                        sum += Mathf.Sin(2f * Mathf.PI * noteFreqs[n] * bend * dt) * attack * decay * 0.32f;
                    }
                }

                // Soft playful splash-down burst around 0.55s
                if (t > 0.50f)
                {
                    rng = rng * 1664525u + 1013904223u;
                    float white = ((rng & 0xFFFF) / 32768f) - 1f;
                    lp += 0.12f * (white - lp);
                    float splashEnv = Mathf.Exp(-(t - 0.50f) * 6.5f);
                    sum += lp * splashEnv * 0.45f;
                }

                data[i] = Mathf.Clamp(sum, -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create("SFX_GameOver_SplashDown", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
