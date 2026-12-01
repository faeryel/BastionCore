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

        public float SfxVolume { get; private set; } = 0.7f;
        private float lastShotSoundTime;

        private void Awake()
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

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
        }

        public void SetSfxVolume(float volume)
        {
            SfxVolume = Mathf.Clamp01(volume);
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
    }
}
