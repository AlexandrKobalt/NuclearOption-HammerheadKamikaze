using HammerheadKamikaze.Core;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// Procedural sounds for the operator video-link feed (test-card tone, console blips,
    /// CRT power-on thump, interference crackle). Generated in code, no audio files are shipped.
    /// </summary>
    internal static class FeedAudio
    {
        private static AudioClip _testTone;
        private static AudioClip _shortTestTone;
        private static AudioClip _blip;
        private static AudioClip _powerOn;
        private static AudioClip _crackle;
        private static AudioClip _linkUp;

        /// <summary>Classic 1 kHz test-card tone, as long as the bars are up.</summary>
        public static void PlayTestTone()
        {
            if (_testTone == null)
            {
                _testTone = ProceduralAudio.Build("HK_TestTone", 1.2f, (t, i, n) =>
                    Mathf.Sin(2f * Mathf.PI * 1000f * t) * 0.16f * ProceduralAudio.EdgeFade(i, n, 0.02f));
            }

            Play(_testTone);
        }

        /// <summary>The same tone, cut short: bars that are up only for a moment, or appear when the signal is gone.</summary>
        public static void PlayShortTestTone()
        {
            if (_shortTestTone == null)
            {
                _shortTestTone = ProceduralAudio.Build("HK_ShortTestTone", 0.7f, (t, i, n) =>
                    Mathf.Sin(2f * Mathf.PI * 1000f * t) * 0.14f * ProceduralAudio.EdgeFade(i, n, 0.03f));
            }

            Play(_shortTestTone);
        }

        /// <summary>Short console "tick" printed with each boot line.</summary>
        public static void PlayBlip()
        {
            if (_blip == null)
            {
                _blip = ProceduralAudio.Build("HK_Blip", 0.035f, (t, i, n) =>
                    Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.14f * ProceduralAudio.EdgeFade(i, n, 0.15f));
            }

            Play(_blip);
        }

        /// <summary>Low thump plus a short high whine, like a CRT warming up.</summary>
        public static void PlayPowerOn()
        {
            if (_powerOn == null)
            {
                _powerOn = ProceduralAudio.Build("HK_PowerOn", 0.45f, (t, i, n) =>
                {
                    float decay = Mathf.Exp(-t * 9f);
                    float thump = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.45f * decay;
                    float whine = Mathf.Sin(2f * Mathf.PI * (4000f + 9000f * t) * t) * 0.05f * decay;
                    return (thump + whine) * ProceduralAudio.EdgeFade(i, n, 0.05f);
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
                _crackle = ProceduralAudio.Build("HK_Crackle", 0.22f, (t, i, n) =>
                {
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    float gate = ((i / 600) % 3 == 0) ? 0.3f : 1f;
                    return noise * 0.18f * gate * Mathf.Exp(-t * 6f) * ProceduralAudio.EdgeFade(i, n, 0.05f);
                });
            }

            Play(_crackle);
        }

        /// <summary>Rising two-tone chirp for "link established".</summary>
        public static void PlayLinkUp()
        {
            if (_linkUp == null)
            {
                _linkUp = ProceduralAudio.Build("HK_LinkUp", 0.3f, (t, i, n) =>
                {
                    float freq = t < 0.12f ? 900f : 1350f;
                    bool gap = t >= 0.12f && t < 0.15f;
                    return gap ? 0f : Mathf.Sin(2f * Mathf.PI * freq * t) * 0.22f * ProceduralAudio.EdgeFade(i, n, 0.08f);
                });
            }

            Play(_linkUp);
        }

        private static void Play(AudioClip clip)
        {
            if (ModConfig.Sounds.Value)
            {
                ProceduralAudio.Play(clip);
            }
        }
    }
}
