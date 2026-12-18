using System;
using UnityEngine;

namespace HammerheadKamikaze.Audio
{
    /// <summary>
    /// Procedural sounds for the operator video-link feed (test-card tone, console blips,
    /// CRT power-on thump, interference crackle). Generated in code, no audio files are shipped.
    /// </summary>
    internal static class FeedAudio
    {
        private const int SampleRate = 44100;

        private static AudioClip _testTone;
        private static AudioClip _blip;
        private static AudioClip _powerOn;
        private static AudioClip _crackle;
        private static AudioClip _linkUp;

        /// <summary>Classic 1 kHz test-card tone.</summary>
        public static void PlayTestTone()
        {
            if (_testTone == null)
            {
                _testTone = Build("HK_TestTone", 2.5f, (t, i, n) =>
                    Mathf.Sin(2f * Mathf.PI * 1000f * t) * 0.16f * Fade(i, n, 0.02f));
            }

            Play(_testTone);
        }

        /// <summary>Short console "tick" printed with each boot line.</summary>
        public static void PlayBlip()
        {
            if (_blip == null)
            {
                _blip = Build("HK_Blip", 0.035f, (t, i, n) =>
                    Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.14f * Fade(i, n, 0.15f));
            }

            Play(_blip);
        }

        /// <summary>Low thump plus a short high whine, like a CRT warming up.</summary>
        public static void PlayPowerOn()
        {
            if (_powerOn == null)
            {
                _powerOn = Build("HK_PowerOn", 0.45f, (t, i, n) =>
                {
                    float decay = Mathf.Exp(-t * 9f);
                    float thump = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.45f * decay;
                    float whine = Mathf.Sin(2f * Mathf.PI * (4000f + 9000f * t) * t) * 0.05f * decay;
                    return (thump + whine) * Fade(i, n, 0.05f);
                });
            }

            Play(_powerOn);
        }

        /// <summary>Burst of noise for interference.</summary>
        public static void PlayCrackle()
        {
            if (_crackle == null)
            {
                System.Random rng = new System.Random(1234);
                _crackle = Build("HK_Crackle", 0.22f, (t, i, n) =>
                {
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    float gate = ((i / 600) % 3 == 0) ? 0.3f : 1f;
                    return noise * 0.18f * gate * Mathf.Exp(-t * 6f) * Fade(i, n, 0.05f);
                });
            }

            Play(_crackle);
        }

        /// <summary>Rising two-tone chirp for "link established".</summary>
        public static void PlayLinkUp()
        {
            if (_linkUp == null)
            {
                _linkUp = Build("HK_LinkUp", 0.3f, (t, i, n) =>
                {
                    float freq = t < 0.12f ? 900f : 1350f;
                    bool gap = t >= 0.12f && t < 0.15f;
                    return gap ? 0f : Mathf.Sin(2f * Mathf.PI * freq * t) * 0.22f * Fade(i, n, 0.08f);
                });
            }

            Play(_linkUp);
        }

        private static float Fade(int i, int count, float fraction)
        {
            int edge = Mathf.Max(1, Mathf.RoundToInt(count * fraction));
            return Mathf.Clamp01(Mathf.Min(i, count - i) / (float)edge);
        }

        private static AudioClip Build(string name, float duration, Func<float, int, int, float> sample)
        {
            int count = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                data[i] = sample((float)i / SampleRate, i, count);
            }

            AudioClip clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return clip;
        }

        private static void Play(AudioClip clip)
        {
            if (!ModConfig.FeedSounds.Value)
            {
                return;
            }

            try
            {
                SoundManager.PlayInterfaceOneShot(clip);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Could not play operator feed sound: {ex.Message}");
            }
        }
    }
}
