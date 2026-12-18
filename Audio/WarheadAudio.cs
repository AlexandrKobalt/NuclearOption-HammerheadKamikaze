using UnityEngine;

namespace HammerheadKamikaze.Audio
{
    /// <summary>
    /// Procedural cockpit tones for arming / safing the warhead (no audio assets are shipped with the mod).
    /// </summary>
    internal static class WarheadAudio
    {
        private const int SampleRate = 44100;

        private static AudioClip _armedClip;
        private static AudioClip _safeClip;

        public static void PlayArmed()
        {
            if (_armedClip == null)
            {
                // Urgent double beep, rising.
                _armedClip = BuildClip("HK_Armed", new[]
                {
                    new Tone(1100f, 0.10f, 0.35f),
                    new Tone(0f, 0.05f, 0f),
                    new Tone(1650f, 0.16f, 0.35f)
                });
            }

            Play(_armedClip);
        }

        public static void PlaySafe()
        {
            if (_safeClip == null)
            {
                // Short low confirmation tone.
                _safeClip = BuildClip("HK_Safe", new[] { new Tone(440f, 0.18f, 0.3f) });
            }

            Play(_safeClip);
        }

        private static void Play(AudioClip clip)
        {
            try
            {
                SoundManager.PlayInterfaceOneShot(clip);
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogWarning($"Could not play warhead tone: {ex.Message}");
            }
        }

        private readonly struct Tone
        {
            public readonly float Frequency;
            public readonly float Duration;
            public readonly float Volume;

            public Tone(float frequency, float duration, float volume)
            {
                Frequency = frequency;
                Duration = duration;
                Volume = volume;
            }
        }

        private static AudioClip BuildClip(string name, Tone[] tones)
        {
            int total = 0;
            foreach (Tone tone in tones)
            {
                total += Mathf.CeilToInt(tone.Duration * SampleRate);
            }

            float[] samples = new float[total];
            int offset = 0;
            foreach (Tone tone in tones)
            {
                int count = Mathf.CeilToInt(tone.Duration * SampleRate);
                for (int i = 0; i < count; i++)
                {
                    if (tone.Frequency <= 0f)
                    {
                        continue;
                    }

                    float t = (float)i / SampleRate;
                    // Short attack and release remove clicks at the tone edges.
                    float envelope = Mathf.Min(1f, Mathf.Min(i, count - i) / (0.01f * SampleRate));
                    samples[offset + i] = Mathf.Sin(2f * Mathf.PI * tone.Frequency * t) * tone.Volume * envelope;
                }

                offset += count;
            }

            AudioClip clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return clip;
        }
    }
}
