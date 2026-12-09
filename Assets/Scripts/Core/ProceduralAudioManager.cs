using UnityEngine;

namespace BastionCore.Core
{
    // Procedural WebGL-compatible audio synthesizer unified in a Dark-Fantasy Orchestral & Sanctuary theme
    // (warm string pads, harp/piano arpeggios, crystalline chimes, deep stone/bronze bells, and cinematic brass).
    public class ProceduralAudioManager : MonoBehaviour
    {
        private const int SampleRate = 22050;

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
        public float BgmVolume { get; private set; } = 0.36f;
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

            // Unified Dark-Fantasy Orchestral / Sanctuary SFX Palette
            towerShotClip = SynthesizePluckedWhoosh(0.11f, 320f, 180f, 0.18f, 0.25f);
            archerShotClip = SynthesizePluckedWhoosh(0.09f, 520f, 240f, 0.16f, 0.35f);
            mageExplosionClip = SynthesizeArcaneBoom(0.28f, 0.30f);
            lightningClip = SynthesizeArcaneThunder(0.19f, 0.24f);
            frostClip = SynthesizeCrystalChime(0.24f, 1174.66f, 0.20f);
            coinClip = SynthesizeMetallicClink(0.16f, 1318.51f, 1975.53f, 0.18f);
            upgradeClip = SynthesizeHarpArpeggio(0.42f, new[] { 587.33f, 739.99f, 880.00f, 1174.66f }, 0.24f); // D major sanctuary chime
            towerHitClip = SynthesizeStoneImpact(0.26f, 0.36f);
            bossWarningClip = SynthesizeWarHorn(0.95f, 0.36f);
            gameOverClip = SynthesizeSomberChord(0.85f, 0.30f);
            heroDeathClip = SynthesizeHeroDeathToll();
            countdownTickClip = SynthesizeSanctuaryBell(0.18f, 440.00f, 0.24f);
            countdownGoClip = SynthesizeHarpArpeggio(0.45f, new[] { 587.33f, 880.00f, 1174.66f }, 0.30f);
            sellHeroClip = SynthesizeMetallicClink(0.22f, 1046.50f, 1567.98f, 0.22f);

            // 24-second Dark-Fantasy Sanctuary BGM (Warm Cello Pad + Piano/Harp Arpeggio + Forest Breeze)
            bgmLoopClip = SynthesizeSanctuaryBGM();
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
        public void PlayArcherShot() => PlayRateLimited(archerShotClip, 0.60f, 0.05f);
        public void PlayMageExplosion() => PlayRateLimited(mageExplosionClip, 0.75f, 0.07f);
        public void PlayLightning() => PlayRateLimited(lightningClip, 0.68f, 0.06f);
        public void PlayFrost() => PlayRateLimited(frostClip, 0.65f, 0.06f);
        public void PlayCoin() => PlayRateLimited(coinClip, 0.52f, 0.05f);
        public void PlayUpgrade() => PlayImmediate(upgradeClip, 0.88f);
        public void PlayTowerHit() => PlayRateLimited(towerHitClip, 0.92f, 0.09f);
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
            sfxSource.pitch = Random.Range(0.95f, 1.05f);
            sfxSource.PlayOneShot(clip, SfxVolume * scale);
        }

        private void PlayImmediate(AudioClip clip, float scale)
        {
            if (clip == null || SfxVolume <= 0.001f) return;
            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(clip, SfxVolume * scale);
        }

        // Crisp bowstring / blade whoosh: warm plucked string + soft filtered air rush
        private static AudioClip SynthesizePluckedWhoosh(float duration, float startFreq, float endFreq, float amplitude, float airMix)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];
            System.Random rng = new System.Random(17);
            float phase = 0f;
            float lpNoise = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float freq = Mathf.Lerp(startFreq, endFreq, t * t);
                phase += freq * Mathf.PI * 2f / SampleRate;

                float pluckEnv = Mathf.Exp(-t * 6.5f) * Mathf.Clamp01(t * 60f);
                float tone = Mathf.Sin(phase) * 0.70f + Mathf.Sin(phase * 2f) * 0.25f;

                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpNoise = lpNoise * 0.72f + rawNoise * 0.28f;
                float airEnv = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.4f);

                data[i] = (tone * pluckEnv * (1f - airMix) + lpNoise * airEnv * airMix) * amplitude;
            }

            AudioClip clip = AudioClip.Create("SFX_PluckedWhoosh", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Warm deep arcane fireball boom: sub-bass thump + low-passed ember crackle
        private static AudioClip SynthesizeArcaneBoom(float duration, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];
            System.Random rng = new System.Random(42);
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                float subFreq = Mathf.Lerp(135f, 44f, t);
                phase += subFreq * Mathf.PI * 2f / SampleRate;

                float sub = Mathf.Sin(phase) * Mathf.Exp(-t * 4.5f) * 0.65f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.84f + noise * 0.16f;
                float ember = lp * Mathf.Exp(-t * 5.2f) * 0.55f;

                data[i] = Mathf.Clamp((sub + ember) * amplitude, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_ArcaneBoom", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Ethereal crystalline thunder-arc (no harsh square wave)
        private static AudioClip SynthesizeArcaneThunder(float duration, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];
            System.Random rng = new System.Random(99);
            float lp = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / length;
                float env = Mathf.Exp(-norm * 5.5f) * Mathf.Clamp01(norm * 55f);

                float chime = Mathf.Sin(2f * Mathf.PI * 880f * t) * 0.45f
                            + Mathf.Sin(2f * Mathf.PI * 1318.51f * t) * 0.30f
                            + Mathf.Sin(2f * Mathf.PI * 2217.46f * t) * 0.15f * Mathf.Exp(-norm * 8f);

                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.65f + n * 0.35f;
                float crackle = lp * Mathf.Exp(-norm * 7.5f) * 0.42f;

                data[i] = Mathf.Clamp((chime + crackle) * env * amplitude, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_ArcaneThunder", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Crystalline ice bell shimmer for Frostblade & Frost Nova
        private static AudioClip SynthesizeCrystalChime(float duration, float baseFreq, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / length;
                float env = Mathf.Exp(-norm * 4.8f) * Mathf.Clamp01(norm * 70f);

                float bell = Mathf.Sin(2f * Mathf.PI * baseFreq * t) * 0.55f
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 1.50f * t) * 0.25f * Mathf.Exp(-norm * 3f)
                           + Mathf.Sin(2f * Mathf.PI * baseFreq * 2.76f * t) * 0.18f * Mathf.Exp(-norm * 6f);

                data[i] = bell * env * amplitude;
            }

            AudioClip clip = AudioClip.Create("SFX_CrystalChime", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Antique metallic gold coin clink
        private static AudioClip SynthesizeMetallicClink(float duration, float freqA, float freqB, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / length;

                float envA = Mathf.Exp(-norm * 7.0f) * Mathf.Clamp01(norm * 80f);
                float tB = Mathf.Max(0f, norm - 0.30f) / 0.70f;
                float envB = norm >= 0.30f ? Mathf.Exp(-tB * 5.5f) * Mathf.Clamp01(tB * 60f) : 0f;

                float sigA = (Mathf.Sin(2f * Mathf.PI * freqA * t) * 0.70f + Mathf.Sin(2f * Mathf.PI * freqA * 2.41f * t) * 0.22f) * envA;
                float sigB = (Mathf.Sin(2f * Mathf.PI * freqB * t) * 0.70f + Mathf.Sin(2f * Mathf.PI * freqB * 2.41f * t) * 0.22f) * envB;

                data[i] = (sigA + sigB) * amplitude;
            }

            AudioClip clip = AudioClip.Create("SFX_MetallicClink", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Ascending gilded harp arpeggio for Upgrades & Countdown GO
        private static AudioClip SynthesizeHarpArpeggio(float duration, float[] notes, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];
            float stepTime = duration * 0.55f / Mathf.Max(1, notes.Length);

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float mix = 0f;

                for (int n = 0; n < notes.Length; n++)
                {
                    float localT = t - n * stepTime;
                    if (localT < 0f) continue;

                    float env = Mathf.Exp(-localT * 5.2f) * Mathf.Clamp01(localT * 90f);
                    float f = notes[n];
                    float harp = Mathf.Sin(2f * Mathf.PI * f * localT) * 0.65f
                               + Mathf.Sin(2f * Mathf.PI * f * 2f * localT) * 0.22f * Mathf.Exp(-localT * 8f)
                               + Mathf.Sin(2f * Mathf.PI * f * 3f * localT) * 0.08f * Mathf.Exp(-localT * 12f);
                    mix += harp * env;
                }

                data[i] = Mathf.Clamp(mix * amplitude, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_HarpArpeggio", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Deep resonant stone monolith thud + subtle bronze bell ring
        private static AudioClip SynthesizeStoneImpact(float duration, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];
            System.Random rng = new System.Random(73);
            float phase = 0f;
            float lp = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / length;
                float freq = Mathf.Lerp(115f, 52f, norm);
                phase += freq * Mathf.PI * 2f / SampleRate;

                float thud = Mathf.Sin(phase) * Mathf.Exp(-norm * 6.0f) * 0.72f;
                float bronze = Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.22f * Mathf.Exp(-norm * 4.2f);
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp * 0.88f + n * 0.12f;
                float grit = lp * Mathf.Exp(-norm * 8.0f) * 0.35f;

                data[i] = Mathf.Clamp((thud + bronze + grit) * amplitude, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_StoneImpact", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Cinematic dark-fantasy war horn swell (D2 + A2 + F2) for Boss Wave
        private static AudioClip SynthesizeWarHorn(float duration, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];
            float lp = 0f;

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / length;
                float env = Mathf.Sin(Mathf.Clamp01(norm * 1.1f) * Mathf.PI) * Mathf.Clamp01(norm * 8f);

                // Warm low brass harmonics (D2 = 73.42 Hz, A2 = 110 Hz)
                float brass = Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.55f
                            + Mathf.Sin(2f * Mathf.PI * 146.83f * t) * 0.35f
                            + Mathf.Sin(2f * Mathf.PI * 220.00f * t) * 0.22f
                            + Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.12f;

                lp = lp * 0.78f + brass * 0.22f;
                data[i] = Mathf.Clamp(lp * env * amplitude * 1.35f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_WarHorn", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Soft resonant sanctuary bell for countdown ticks
        private static AudioClip SynthesizeSanctuaryBell(float duration, float freq, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / length;
                float env = Mathf.Exp(-norm * 5.0f) * Mathf.Clamp01(norm * 65f);

                float bell = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.68f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2.0f * t) * 0.22f * Mathf.Exp(-norm * 6f)
                           + Mathf.Sin(2f * Mathf.PI * freq * 3.01f * t) * 0.10f * Mathf.Exp(-norm * 9f);

                data[i] = bell * env * amplitude;
            }

            AudioClip clip = AudioClip.Create("SFX_SanctuaryBell", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Somber descending orchestral bell + low cello chord for Game Over
        private static AudioClip SynthesizeSomberChord(float duration, float amplitude)
        {
            int length = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[length];
            float[] notes = { 293.66f, 233.08f, 220.00f, 146.83f }; // D4 -> Bb3 -> A3 -> D3

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / length;
                float mix = 0f;

                for (int n = 0; n < notes.Length; n++)
                {
                    float localT = t - n * 0.15f;
                    if (localT < 0f) continue;
                    float env = Mathf.Exp(-localT * 3.2f) * Mathf.Clamp01(localT * 50f);
                    float f = notes[n];
                    mix += (Mathf.Sin(2f * Mathf.PI * f * localT) * 0.65f + Mathf.Sin(2f * Mathf.PI * f * 0.5f * localT) * 0.30f) * env;
                }

                data[i] = Mathf.Clamp(mix * amplitude * (1f - norm * 0.15f), -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_SomberChord", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Mournful dark-bell + low cello descent (E4 -> C4 -> A3) when a Hero falls in combat
        private static AudioClip SynthesizeHeroDeathToll()
        {
            const float duration = 0.68f;
            int length = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[length];
            float[] notes = { 329.63f, 261.63f, 220.00f }; // E4 -> C4 -> A3

            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / length;
                int seg = Mathf.Clamp(Mathf.FloorToInt(norm * 3f), 0, 2);
                float segT = (norm * 3f) - seg;
                float freq = notes[seg];

                float env = Mathf.Exp(-segT * 3.6f) * Mathf.Clamp01(segT * 45f) * (1f - norm * 0.20f);
                float bell = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.62f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2.01f * t) * 0.24f * Mathf.Exp(-segT * 5f)
                           + Mathf.Sin(2f * Mathf.PI * freq * 0.5f * t) * 0.38f;
                data[i] = Mathf.Clamp(bell * env * 0.42f, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("SFX_HeroDeathToll", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 24-second Dark-Fantasy Sanctuary BGM Loop (D Minor / Dorian):
        // Warm Cello & String Pad + Piano/Harp Arpeggios + Sparse Celestial Bell + Gentle Forest Breeze.
        private static AudioClip SynthesizeSanctuaryBGM()
        {
            const float duration = 24f;
            int length = Mathf.RoundToInt(duration * SampleRate);
            float[] data = new float[length];
            System.Random rng = new System.Random(2026);

            // 6-bar emotional progression (4 seconds per bar): Dm9 -> Bbmaj7 -> Gm9 -> Asus4 -> Dm9 -> C6/A
            float[][] chords =
            {
                new[] { 146.83f, 220.00f, 293.66f, 349.23f, 329.63f, 440.00f }, // Dm9
                new[] { 116.54f, 174.61f, 233.08f, 293.66f, 349.23f, 440.00f }, // Bbmaj7
                new[] { 98.00f,  196.00f, 233.08f, 293.66f, 349.23f, 440.00f }, // Gm9
                new[] { 110.00f, 164.81f, 220.00f, 293.66f, 329.63f, 440.00f }, // Asus4
                new[] { 146.83f, 220.00f, 261.63f, 349.23f, 440.00f, 523.25f }, // Dm7
                new[] { 110.00f, 164.81f, 220.00f, 261.63f, 329.63f, 392.00f }, // Am7
            };

            float windLp = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / SampleRate;
                int bar = Mathf.Clamp(Mathf.FloorToInt(t / 4f), 0, chords.Length - 1);
                float barT = t - bar * 4f;
                float[] ch = chords[bar];

                // 1. Warm Cello & String Ensemble Pad (soft breathing crossfade per bar)
                float padEnv = Mathf.Sin(Mathf.Clamp01(barT / 4f) * Mathf.PI) * 0.50f + 0.50f;
                float cello = (Mathf.Sin(2f * Mathf.PI * ch[0] * t) * 0.42f
                             + Mathf.Sin(2f * Mathf.PI * ch[0] * 1.003f * t) * 0.18f // subtle string chorus detune
                             + Mathf.Sin(2f * Mathf.PI * ch[1] * t) * 0.24f
                             + Mathf.Sin(2f * Mathf.PI * ch[2] * t) * 0.18f) * padEnv * 0.17f;

                // 2. Delicate Piano / Harp Arpeggio (8 notes per 4-second bar = 0.5s per note)
                float arpStep = barT / 0.5f;
                int noteIdx = Mathf.FloorToInt(arpStep) % ch.Length;
                float noteT = (arpStep - Mathf.Floor(arpStep)) * 0.5f;
                float arpFreq = ch[noteIdx] * 2f;
                float arpEnv = Mathf.Exp(-noteT * 5.0f) * Mathf.Clamp01(noteT * 60f);
                float harp = (Mathf.Sin(2f * Mathf.PI * arpFreq * noteT) * 0.68f
                            + Mathf.Sin(2f * Mathf.PI * arpFreq * 2f * noteT) * 0.22f * Mathf.Exp(-noteT * 8f)) * arpEnv * 0.11f;

                // 3. Sparse High Sanctuary Bell on beat 1 of even bars
                float bell = 0f;
                if (bar % 2 == 0 && barT < 2.2f)
                {
                    float bellFreq = ch[5] * 2f;
                    float bellEnv = Mathf.Exp(-barT * 2.2f) * Mathf.Clamp01(barT * 35f);
                    bell = (Mathf.Sin(2f * Mathf.PI * bellFreq * barT) * 0.7f
                          + Mathf.Sin(2f * Mathf.PI * bellFreq * 2.01f * barT) * 0.2f * Mathf.Exp(-barT * 4f)) * bellEnv * 0.055f;
                }

                // 4. Soft Forest Wind Ambience (slowly swelling low-passed breeze)
                float rawNoise = (float)(rng.NextDouble() * 2.0 - 1.0);
                windLp = windLp * 0.965f + rawNoise * 0.035f;
                float windSwell = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * t / 8f);
                float wind = windLp * windSwell * 0.09f;

                // Seamless loop edge fade (first/last 0.15s)
                float loopFade = Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((duration - t) / 0.15f);
                data[i] = Mathf.Clamp((cello + harp + bell + wind) * loopFade, -0.92f, 0.92f);
            }

            AudioClip clip = AudioClip.Create("BGM_SanctuaryOrchestral", length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
