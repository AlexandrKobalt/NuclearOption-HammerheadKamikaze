using System;
using UnityEngine;

namespace HammerheadKamikaze.Core
{
    /// <summary>
    /// Sounds generated in code: the mod ships no audio files. A clip is built once from a sample function
    /// and played through the game's interface channel, so it follows the game's own volume settings.
    /// </summary>
    internal static class ProceduralAudio
    {
        public const int SampleRate = 44100;

        /// <summary>
        /// Builds a mono clip. <paramref name="sample"/> gets the time in seconds, the sample index and the
        /// sample count, and returns the value in [-1, 1].
        /// </summary>
        public static AudioClip Build(string name, float duration, Func<float, int, int, float> sample)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(duration * SampleRate));
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                data[i] = sample((float)i / SampleRate, i, count);
            }

            return Create(name, data);
        }

        public static AudioClip Create(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return clip;
        }

        /// <summary>Linear fade-in and fade-out over the given fraction of the clip, against clicks at the edges.</summary>
        public static float EdgeFade(int index, int count, float fraction)
        {
            int edge = Mathf.Max(1, Mathf.RoundToInt(count * fraction));
            return Mathf.Clamp01(Mathf.Min(index, count - index) / (float)edge);
        }

        public static void Play(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            try
            {
                SoundManager.PlayInterfaceOneShot(clip);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Could not play sound '{clip.name}': {ex.Message}");
            }
        }
    }
}
