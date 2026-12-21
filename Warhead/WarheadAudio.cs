using HammerheadKamikaze.Core;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>Cockpit tones for arming and safing the warhead.</summary>
    internal static class WarheadAudio
    {
        private static AudioClip _armedClip;
        private static AudioClip _safeClip;

        public static void PlayArmed()
        {
            if (_armedClip == null)
            {
                // Urgent double beep, rising.
                _armedClip = BuildTones("HK_Armed", new[]
                {
                    new Tone(1100f, 0.10f, 0.35f),
                    new Tone(0f, 0.05f, 0f),
                    new Tone(1650f, 0.16f, 0.35f)
                });
            }

            ProceduralAudio.Play(_armedClip);
        }

        public static void PlaySafe()
        {
            if (_safeClip == null)
            {
                // Short low confirmation tone.
                _safeClip = BuildTones("HK_Safe", new[] { new Tone(440f, 0.18f, 0.3f) });
            }

            ProceduralAudio.Play(_safeClip);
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

        /// <summary>A sequence of sine tones; a zero frequency is a pause.</summary>
        private static AudioClip BuildTones(string name, Tone[] tones)
        {
            int total = 0;
            foreach (Tone tone in tones)
            {
                total += Mathf.CeilToInt(tone.Duration * ProceduralAudio.SampleRate);
            }

            float[] samples = new float[total];
            int offset = 0;
            foreach (Tone tone in tones)
            {
                int count = Mathf.CeilToInt(tone.Duration * ProceduralAudio.SampleRate);
                for (int i = 0; i < count && tone.Frequency > 0f; i++)
                {
                    float t = (float)i / ProceduralAudio.SampleRate;
                    // Short attack and release remove clicks at the tone edges.
                    float envelope = Mathf.Min(1f, Mathf.Min(i, count - i) / (0.01f * ProceduralAudio.SampleRate));
                    samples[offset + i] = Mathf.Sin(2f * Mathf.PI * tone.Frequency * t) * tone.Volume * envelope;
                }

                offset += count;
            }

            return ProceduralAudio.Create(name, samples);
        }
    }
}
