using System;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>
    /// The picture of the ground station's low-resolution display: a pixel buffer, top row first, with the few drawing
    /// operations its screens need. Knows nothing about how it gets on screen, see <see cref="PixelScreen"/>.
    /// </summary>
    internal sealed class PixelCanvas
    {
        public const int GlyphWidth = 8;
        public const int GlyphHeight = 12;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public Color32[] Pixels { get; private set; } = Array.Empty<Color32>();
        /// <summary>False while nothing has been drawn since <see cref="Begin"/>.</summary>
        public bool Drawn { get; private set; }

        /// <summary>Empties the canvas (fully transparent), at the given size.</summary>
        public void Begin(int width, int height)
        {
            if (width != Width || height != Height)
            {
                Width = width;
                Height = height;
                Pixels = new Color32[width * height];
            }
            else if (Drawn)
            {
                Array.Clear(Pixels, 0, Pixels.Length);
            }

            Drawn = false;
        }

        public void Clear(Color32 color)
        {
            Fill(0, 0, Width, Height, color);
        }

        public void Fill(int x, int y, int width, int height, Color32 color)
        {
            Drawn = true;
            int right = Math.Min(Width, x + width), bottom = Math.Min(Height, y + height);
            for (int row = Math.Max(0, y); row < bottom; row++)
            {
                for (int i = Math.Max(0, x); i < right; i++)
                {
                    Pixels[row * Width + i] = color;
                }
            }
        }

        /// <summary>A horizontal or vertical line, both ends included.</summary>
        public void Line(int x0, int y0, int x1, int y1, Color32 color)
        {
            Fill(Math.Min(x0, x1), Math.Min(y0, y1), Math.Abs(x1 - x0) + 1, Math.Abs(y1 - y0) + 1, color);
        }

        public static int TextWidth(string text, int scale = 1)
        {
            return text.Length * GlyphWidth * scale;
        }

        public void Text(int x, int y, string text, Color32 color, int scale = 1)
        {
            for (int i = 0; i < text.Length; i++)
            {
                byte[] glyph = PixelFont.Glyph(text[i]);
                for (int row = 0; row < GlyphHeight; row++)
                {
                    for (int column = 0; column < GlyphWidth; column++)
                    {
                        if ((glyph[row] & (0x80 >> column)) != 0)
                        {
                            Fill(x + (i * GlyphWidth + column) * scale, y + row * scale, scale, scale, color);
                        }
                    }
                }
            }
        }

        /// <summary>Text that ends at <paramref name="right"/>.</summary>
        public void TextRight(int right, int y, string text, Color32 color, int scale = 1)
        {
            Text(right - TextWidth(text, scale), y, text, color, scale);
        }

        /// <summary>Name on the left, value on the right, dots between them.</summary>
        public void Row(int left, int right, int y, string name, string value, Color32 nameColor, Color32 valueColor)
        {
            Text(left, y, name, nameColor);
            TextRight(right, y, value, valueColor);
            int dots = (right - left) / GlyphWidth - name.Length - value.Length - 2;
            if (dots > 0)
            {
                Text(left + (name.Length + 1) * GlyphWidth, y, new string('.', dots), TerminalPalette.Dots);
            }
        }
    }
}
