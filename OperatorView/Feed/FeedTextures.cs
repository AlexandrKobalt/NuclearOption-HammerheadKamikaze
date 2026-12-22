using System;
using System.IO;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// Procedurally generated textures for the operator feed: colour bars, TV static, scanlines.
    /// Everything is drawn in code, so the mod needs no asset bundle. A picture to show instead of the bars can be
    /// dropped next to the mod DLL as <c>testcard.png</c>.
    /// </summary>
    internal static class FeedTextures
    {
        private const int CardWidth = 640;
        private const int CardHeight = 360;
        private const string CustomCardFile = "testcard.png";

        private static Texture2D _testCard;
        private static bool _customCard;
        private static Texture2D _noise;
        private static Texture2D _scanlines;

        // SMPTE colour bars at 75 %: the bars, the strip of reversed bars under them, the bottom row.
        private static readonly Color32[] Bars = { Rgb(0xb4b4b4), Rgb(0xb4b400), Rgb(0x00b4b4), Rgb(0x00b400), Rgb(0xb400b4), Rgb(0xb40000), Rgb(0x0000b4) };
        private static readonly Color32[] Castellations = { Rgb(0x0000b4), Rgb(0x101010), Rgb(0xb400b4), Rgb(0x101010), Rgb(0x00b4b4), Rgb(0x101010), Rgb(0xb4b4b4) };
        private static readonly Color32[] Levels = { Rgb(0x00214c), Rgb(0xffffff), Rgb(0x32006a), Rgb(0x101010) };
        // Darker than black, black, lighter than black: for setting the brightness of the display.
        private static readonly Color32[] Pluge = { Rgb(0x090909), Rgb(0x101010), Rgb(0x1d1d1d) };

        public static Texture2D GetScanlines()
        {
            if (_scanlines == null)
            {
                _scanlines = new Texture2D(1, 2, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Repeat
                };
                _scanlines.SetPixels(new[] { new Color(0f, 0f, 0f, 0f), new Color(0f, 0f, 0f, 0.35f) });
                _scanlines.Apply(false, true);
            }

            return _scanlines;
        }

        /// <summary>128x128 tiling noise; scroll its uvRect randomly every frame to get TV static.</summary>
        public static Texture2D GetNoise()
        {
            if (_noise == null)
            {
                const int size = 128;
                System.Random rng = new System.Random(4711);
                Color[] pixels = new Color[size * size];
                for (int i = 0; i < pixels.Length; i++)
                {
                    float v = (float)rng.NextDouble();
                    pixels[i] = new Color(v, v, v, 0.25f + 0.75f * (float)rng.NextDouble());
                }

                _noise = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Repeat
                };
                _noise.SetPixels(pixels);
                _noise.Apply(false, true);
            }

            return _noise;
        }

        /// <summary>A random window into the noise texture; each noise texel covers 3x3 screen pixels.</summary>
        public static Rect RandomNoiseRect()
        {
            float w = Mathf.Max(1f, Screen.width / 384f);
            float h = Mathf.Max(1f, Screen.height / 384f);
            return new Rect(UnityEngine.Random.value, UnityEngine.Random.value, w, h);
        }

        /// <summary>What the video channel shows without a picture.</summary>
        /// <param name="custom">It is the player's own picture, not the colour bars.</param>
        public static Texture2D GetTestCard(out bool custom)
        {
            if (_testCard == null)
            {
                _testCard = TryLoadCustomCard();
                _customCard = _testCard != null;
                if (!_customCard)
                {
                    _testCard = BuildBars();
                }
            }

            custom = _customCard;
            return _testCard;
        }

        private static Texture2D TryLoadCustomCard()
        {
            try
            {
                string dir = Path.GetDirectoryName(Plugin.Instance.Info.Location);
                string path = dir == null ? null : Path.Combine(dir, CustomCardFile);
                if (path == null || !File.Exists(path))
                {
                    return null;
                }

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear
                };
                if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(path)))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }

                Plugin.Log.LogInfo($"Operator feed: using custom test card '{path}'.");
                return tex;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Operator feed: could not load custom test card: {ex.Message}");
                return null;
            }
        }

        private static Texture2D BuildBars()
        {
            var pixels = new Color32[CardWidth * CardHeight];
            for (int y = 0; y < CardHeight; y++)
            {
                for (int x = 0; x < CardWidth; x++)
                {
                    // Texture rows run from the bottom.
                    pixels[(CardHeight - 1 - y) * CardWidth + x] = BarPixel((x + 0.5f) / CardWidth, (y + 0.5f) / CardHeight);
                }
            }

            Texture2D tex = new Texture2D(CardWidth, CardHeight, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        /// <param name="u">0..1 from the left.</param>
        /// <param name="v">0..1 from the top.</param>
        private static Color32 BarPixel(float u, float v)
        {
            int bar = (int)(u * 7f);
            if (v < 2f / 3f)
            {
                return Bars[bar];
            }

            if (v < 0.75f)
            {
                return Castellations[bar];
            }

            // Four blocks take the width of five bars, the brightness steps take the sixth.
            float block = u * 7f / 1.25f;
            return block < 4f ? Levels[(int)block] : bar == 5 ? Pluge[(int)((u * 7f - 5f) * 3f)] : Pluge[1];
        }

        private static Color32 Rgb(int rgb)
        {
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }
    }
}
