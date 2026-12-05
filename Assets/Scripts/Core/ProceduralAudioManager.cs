using UnityEngine;

namespace BastionCore.Core
{
    /// <summary>
    /// Procedural WebGL-compatible audio synthesizer that generates clean mono SFX clips at runtime
    /// with no external audio asset dependencies, plus volume control for the Settings panel.
    /// </summary>
    public class ProceduralAudioManager : MonoBehaviour
    {
        private AudioSource sfxSource;
        private AudioSource bgmSource;
        private AudioClip towerShotClip;
        private AudioClip archerShotClip;
        private AudioClip mageExplosionClip;
        private AudioClip lightningClip;
        private AudioClip frostClip;
        private AudioClip coinClip;
        private AudioClip upgradeClip;
        private AudioClip towerHitClip;
        private AudioClip bossWarningClip;
        private AudioClip gameOverClip;
        private AudioClip heroDeathClip;
        private AudioClip countdownTickClip;
        private AudioClip countdownGoClip;
        private AudioClip sellHeroClip;
        private AudioClip bgmLoopClip;

        public float SfxVolume { get; private set; } = 0.72f;
        public float BgmVolume { get; private set; } = 0.34f;
        public bool IsBgmEnabled { get; private set; } = true;
        private float lastShotSoundTime;

        private void Awake()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;
            bgmSource.volume = BgmVolume;

            towerShotClip = SynthesizeSweep(0.08f, 680f, 340f, 0.16f, WaveForm.Triangle);
            archerShotClip = SynthesizeSweep(0.06f, 920f, 520f, 0.13f, WaveForm.Sine);
            mageExplosionClip = SynthesizeNoiseBurst(0.18f, 0.24f, 180f);
            lightningClip = SynthesizeSweep(0.11f, 1450f, 420f, 0.16f, WaveForm.Square);
            frostClip = SynthesizeSweep(0.10f, 1180f, 1520f, 0.14f, WaveForm.Sine);
            coinClip = SynthesizeTwoTone(0.12f, 880f, 1320f, 0.16f);
            upgradeClip = SynthesizeTwoTone(0.22f, 523.25f, 783.99f, 0.24f);
            towerHitClip = SynthesizeSweep(0.16f, 170f, 65f, 0.30f, WaveForm.Square);
            bossWarningClip = SynthesizeSweep(0.55f, 140f, 92f, 0.32f, WaveForm.Square);
            gameOverClip = SynthesizeTwoTone(0.45f, 330f, 196f, 0.28f);

            // Distinct unmistakable Hero Fallen mournful bell + horn descent
            heroDeathClip = SynthesizeHeroDeathToll();
            countdownTickClip = SynthesizeTwoTone(0.11f, 587.33f, 659.25f, 0.24f);
            countdownGoClip = SynthesizeTwoTone(0.28f, 587.33f, 880f, 0.30f);
            sellHeroClip = SynthesizeTwoTone(0.18f, 1046.5f, 1568f, 0.22f);

            // Atmospheric Dark-Fantasy Forest Clearing BGM + subtle breeze ambience
            bgmLoopClip = SynthesizeForestAmbienceBGM();
            bgmSource.clip = bgmLoopClip;
            bgmSource.Play();
        }

        public void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
        }

        public void ToggleBgm()
        {
            IsBgmEnabled = !IsBgmEnabled;
            if (bgmSource != null)
            {
                bgmSource.mute = !IsBgmEnabled;
                if (IsBgmEnabled && !bgmSource.isPlaying) bgmSource.Play();
            }
        }

        public void EnsureBgmPlaying()
        {
            if (IsBgmEnabled && bgmSource != null && !bgmSource.isPlaying)
            {
                bgmSource.Play();
            }
        }

        public void PlayTowerShot() => PlayRateLimited(towerShotClip, 0.65f, 0.05f);
        public void PlayArcherShot() => PlayRateLimited(archerShotClip, 0.55f, 0.05f);
        public void PlayMageExplosion() => PlayRateLimited(mageExplosionClip, 0.7f, 0.06f);
        public void PlayLightning() => PlayRateLimited(lightningClip, 0.65f, 0.06f);
        public void PlayFrost() => PlayRateLimited(frostClip, 0.6f, 0.06f);
        public void PlayCoin() => PlayRateLimited(coinClip, 0.55f, 0.05f);
        public void PlayUpgrade() => PlayImmediate(upgradeClip, 0.85f);
        public void PlayTowerHit() => PlayRateLimited(towerHitClip, 0.9f, 0.08f);
        public void PlayBossWarning() => PlayImmediate(bossWarningClip, 1.0f);
        public void PlayGameOver() => PlayImmediate(gameOverClip, 0.95f);
        public void PlayHeroDeath() => PlayImmediate(heroDeathClip, 1.0f);
        public void PlayCountdownTick(bool finalGo = false) => PlayImmediate(finalGo ? countdownGoClip : countdownTickClip, 0.85f);
        public void PlaySellHero() => PlayImmediate(sellHeroClip, 0.82f);

        private void PlayRateLimited(AudioClip clip, float scale, float minGap)
        {
            if (clip == null || SfxVolume <= 0.001f) return;
            if (Time.unscaledTime - lastShotSoundTime < minGap) return;
            lastShotSoundTime = Time.unscaledTime;
            sfxSource.pitch = Random.Range(0.94f, 1.06f);
            sfxSource.PlayOneShot(clip, SfxVolume * scale);
        }

        private void PlayImmediate(AudioClip clip, float scale)
        {
            if (clip == null || SfxVolume <= 0.001f) return;
            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(clip, SfxVolume * scale);
        }

        private enum WaveForm { Sine, Triangle, Square }

        private static AudioClip SynthesizeSweep(float duration, float startFreq, float endFreq, float amplitude, WaveForm form)
        {
            const int sampleRate = 22050;
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[length];
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += freq * Mathf.PI * 2f / sampleRate;
                float env = (1f - t) * Mathf.Clamp01(t * 25f);
                float sample = form switch
                {
                    WaveForm.Square => Mathf.Sign(Mathf.Sin(phase)) * 0.5f,
                    WaveForm.Triangle => Mathf.Asin(Mathf.Sin(phase)) * (2f / Mathf.PI),
                    _ => Mathf.Sin(phase)
                };
                data[i] = sample * env * amplitude;
            }

            AudioClip clip = AudioClip.Create("SFX_Sweep", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeTwoTone(float duration, float freqA, float freqB, float amplitude)
        {
            const int sampleRate = 22050;
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[length];
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float freq = t < 0.45f ? freqA : freqB;
                phase += freq * Mathf.PI * 2f / sampleRate;
                float env = (1f - t) * Mathf.Clamp01(t * 30f);
                data[i] = Mathf.Sin(phase) * env * amplitude;
            }

            AudioClip clip = AudioClip.Create("SFX_TwoTone", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeNoiseBurst(float duration, float amplitude, float toneFreq)
        {
            const int sampleRate = 22050;
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * sampleRate));
            float[] data = new float[length];
            System.Random rng = new System.Random(42);
            float phase = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                phase += toneFreq * (1f - t * 0.5f) * Mathf.PI * 2f / sampleRate;
                float env = (1f - t) * (1f - t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.55f;
                data[i] = (noise + Mathf.Sin(phase) * 0.45f) * env * amplitude;
            }

            AudioClip clip = AudioClip.Create("SFX_Explosion", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Unmistakable mournful dark-bell + low brass descent (E4 -> C4 -> A3) when a Hero falls in combat.
        /// </summary>
        private static AudioClip SynthesizeHeroDeathToll()
        {
            const int sampleRate = 22050;
            const float duration = 0.62f;
            int length = Mathf.RoundToInt(duration * sampleRate);
            float[] data = new float[length];
            float[] notes = { 329.63f, 261.63f, 196.00f }; // E4 -> C4 -> G3 mournful toll

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float norm = (float)i / length;
                int seg = Mathf.Clamp(Mathf.FloorToInt(norm * 3f), 0, 2);
                float segT = (norm * 3f) - seg;
                float freq = notes[seg];

                float env = Mathf.Exp(-segT * 3.8f) * Mathf.Clamp01(segT * 45f) * (1f - norm * 0.25f);
                float bell = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2.01f * t) * 0.25f * Mathf.Exp(-segT * 5f)
                           + Mathf.Sin(2f * Mathf.PI * freq * 0.5f * t) * 0.35f; // Low horn body
                data[i] = Mathf.Clamp(bell * env * 0.42f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_HeroDeathToll", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Seamless 16-second procedural Dark-Fantasy Forest BGM & Ambient Breeze loop:
        /// Warm D-minor/Dorian pad drone + gentle harp arpeggios + soft filtered forest wind.
        /// </summary>
        private static AudioClip SynthesizeForestAmbienceBGM()
        {
            const int sampleRate = 22050;
            const float duration = 16f;
            int length = Mathf.RoundToInt(duration * sampleRate);
            float[] data = new float[length];
            System.Random rng = new System.Random(2026);

            // 4-bar dark fantasy chord progression: Dm -> Bb -> Gm -> A7sus4 (4 seconds per chord)
            float[][] chords =
            {
                new[] { 146.83f, 220.00f, 293.66f, 349.23f, 440.00f }, // Dm
                new[] { 116.54f, 174.61f, 233.08f, 293.66f, 349.23f }, // Bb
                new[] { 98.00f,  196.00f, 233.08f, 293.66f, 392.00f }, // Gm
                new[] { 110.00f, 164.81f, 220.00f, 293.66f, 329.63f }, // A7sus4
            };

            float windLp = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                int bar = Mathf.Clamp(Mathf.FloorToInt(t / 4f), 0, 3);
                float barT = t - bar * 4f;
                float[] ch = chords[bar];

                // Soft breathing pad envelope per bar (crossfades smoothly)
                float padEnv = Mathf.Sin(Mathf.Clamp01(barT / 4f) * Mathf.PI) * 0.55f + 0.45f;
                float pad = (Mathf.Sin(2f * Mathf.PI * ch[0] * t) * 0.40f
                           + Mathf.Sin(2f * Mathf.PI * ch[1] * t) * 0.25f
                           + Mathf.Sin(2f * Mathf.PI * ch[2] * t) * 0.20f) * padEnv * 0.16f;

                // Gentle plucked harp arpeggio (8 notes per 4s bar = 0.5s per pluck)
                int noteIdx = Mathf.FloorToInt(barT / 0.5f) % ch.Length;
                float noteT = barT % 0.5f;
                float pluckFreq = ch[(noteIdx + (bar % 2)) % ch.Length] * 2f;
                float pluckEnv = Mathf.Exp(-noteT * 7.5f) * Mathf.Clamp01(noteT * 60f);
                float harp = (Mathf.Sin(2f * Mathf.PI * pluckFreq * t) * 0.72f
                            + Mathf.Sin(2f * Mathf.PI * pluckFreq * 2f * t) * 0.22f) * pluckEnv * 0.12f;

                // Soft low-pass filtered forest wind ambience (breathing LFO)
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                windLp = windLp * 0.965f + white * 0.035f;
                float windLfo = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (t / 8f));
                float wind = windLp * windLfo * 0.14f;

                // Seamless loop fade at extreme edges (0.15s)
                float loopFade = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((duration - t) / 0.15f);
                data[i] = Mathf.Clamp((pad + harp + wind) * loopFade, -0.8f, 0.8f);
            }

            AudioClip clip = AudioClip.Create("BGM_ForestSanctuary", length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
