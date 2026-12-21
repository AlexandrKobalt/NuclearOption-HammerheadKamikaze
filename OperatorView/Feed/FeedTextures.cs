using System;
using System.IO;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// Procedurally generated textures for the operator feed: a CRT test card, TV static, scanlines.
    /// Everything is drawn in code, so the mod needs no asset bundle. A custom test card can be dropped
    /// next to the mod DLL as <c>testcard.png</c>.
    /// </summary>
    internal static class FeedTextures
    {
        public const float TestCardAspect = 16f / 9f;

        private const int CardWidth = 640;
        private const int CardHeight = 360;
        private const string CustomCardFile = "testcard.png";

        private static Texture2D _testCard;
        private static Texture2D _noise;
        private static Texture2D _scanlines;

        private static readonly Color[] Bars =
        {
            new Color(0.92f, 0.90f, 0.12f), // yellow
            new Color(0.10f, 0.85f, 0.82f), // cyan
            new Color(0.18f, 0.86f, 0.20f), // green
            new Color(0.86f, 0.20f, 0.82f), // magenta
            new Color(0.88f, 0.16f, 0.14f), // red
            new Color(0.14f, 0.20f, 0.88f), // blue
        };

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

        public static Texture2D GetTestCard()
        {
            if (_testCard == null)
            {
                _testCard = TryLoadCustomCard() ?? BuildTestCard();
            }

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

        private static Texture2D BuildTestCard()
        {
            Color[] pixels = new Color[CardWidth * CardHeight];
            for (int y = 0; y < CardHeight; y++)
            {
                for (int x = 0; x < CardWidth; x++)
                {
                    pixels[y * CardWidth + x] = CardPixel(x, y);
                }
            }

            Texture2D tex = new Texture2D(CardWidth, CardHeight, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // y = 0 is the bottom row of the texture.
        private static Color CardPixel(int x, int y)
        {
            float u = (x + 0.5f) / CardWidth;
            float v = (y + 0.5f) / CardHeight;

            // Background: mid grey with a fine grid, thicker every fourth line.
            Color c = new Color(0.46f, 0.47f, 0.45f);
            bool fineLine = x % 20 == 0 || y % 20 == 0;
            bool boldLine = x % 80 == 0 || y % 80 == 0;
            if (boldLine)
            {
                c = new Color(0.88f, 0.88f, 0.86f);
            }
            else if (fineLine)
            {
                c = new Color(0.66f, 0.67f, 0.65f);
            }

            // Colour bars, top and bottom.
            if (v >= 0.70f && v < 0.84f)
            {
                c = Bars[BarIndex(u)];
            }
            else if (v >= 0.16f && v < 0.30f)
            {
                c = Bars[BarIndex(u)];
            }

            // Grey staircase.
            if (v >= 0.62f && v < 0.70f)
            {
                float g = Mathf.Floor(u * 10f) / 9f;
                c = new Color(g, g, g);
            }

            // Frequency burst: stripes get thinner from left to right.
            if (v >= 0.46f && v < 0.58f)
            {
                float freq = Mathf.Lerp(6f, 90f, u * u);
                bool on = Mathf.Repeat(u * freq, 1f) < 0.5f;
                c = on ? Color.white : Color.black;
            }

            // Green to magenta gradient strip.
            if (v >= 0.40f && v < 0.46f)
            {
                c = Color.Lerp(new Color(0.15f, 0.85f, 0.2f), new Color(0.9f, 0.15f, 0.8f), u);
            }

            // Black and white blocks.
            if (v >= 0.34f && v < 0.40f)
            {
                c = (Mathf.FloorToInt(u * 16f) % 2 == 0) ? Color.black : Color.white;
            }

            // Bottom ruler.
            if (v < 0.12f)
            {
                c = new Color(0.04f, 0.04f, 0.04f);
                if (x % 40 == 0 && y < 36)
                {
                    c = Color.white;
                }
                else if (x % 8 == 0 && y < 16)
                {
                    c = new Color(0.7f, 0.7f, 0.7f);
                }
            }

            // Central ring with a cross, and four corner rings.
            float aspectX = (u - 0.5f) * TestCardAspect;
            float aspectY = v - 0.5f;
            float centerDist = Mathf.Sqrt(aspectX * aspectX + aspectY * aspectY);
            if (Mathf.Abs(centerDist - 0.34f) < 0.004f || Mathf.Abs(centerDist - 0.30f) < 0.002f)
            {
                c = Color.white;
            }

            if (Mathf.Abs(u - 0.5f) < 0.0012f || Mathf.Abs(v - 0.5f) < 0.002f)
            {
                c = Color.white;
            }

            for (int i = 0; i < 4; i++)
            {
                float cx = (i % 2 == 0 ? 0.075f : 0.925f);
                float cy = (i / 2 == 0 ? 0.20f : 0.80f);
                float dx = (u - cx) * TestCardAspect;
                float dy = v - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (Mathf.Abs(d - 0.09f) < 0.004f || (d < 0.09f && (Mathf.Abs(dx) < 0.002f || Mathf.Abs(dy) < 0.003f)))
                {
                    c = Color.white;
                }
            }

            // Outer frame.
            if (x < 3 || y < 3 || x >= CardWidth - 3 || y >= CardHeight - 3)
            {
                c = Color.white;
            }

            c.a = 1f;
            return c;
        }

        private static int BarIndex(float u)
        {
            return Mathf.Clamp(Mathf.FloorToInt(u * Bars.Length), 0, Bars.Length - 1);
        }
    }
}
