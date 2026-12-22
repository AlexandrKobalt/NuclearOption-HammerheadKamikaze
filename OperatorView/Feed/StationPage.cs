using HammerheadKamikaze.OperatorView.Terminal;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// What the full-screen pages of the ground station share, after the boot screen in the game's cockpits: a title bar,
    /// a column of log lines on the left with the drone beside it, a quiet hint at the bottom.
    /// </summary>
    internal static class StationPage
    {
        public const int Margin = 12;
        /// <summary>First line of the log.</summary>
        public const int Top = 30;
        /// <summary>Height of a log line.</summary>
        public const int Line = PixelCanvas.GlyphHeight;
        /// <summary>Characters in a line beside the drone.</summary>
        public const int Columns = 38;
        /// <summary>Character at which results start.</summary>
        public const int ResultColumn = 23;

        private const int TitleHeight = 20;
        private const int FooterHeight = 20;

        public static void Draw(PixelCanvas canvas, string title, string hint)
        {
            canvas.Clear(TerminalPalette.Background);
            canvas.Fill(0, 0, canvas.Width, TitleHeight, TerminalPalette.StatusBar);
            canvas.Text(Margin, 4, "KRMKA_OS 0.35rc1 / " + title, TerminalPalette.Bright);
            canvas.TextRight(canvas.Width - Margin, canvas.Height - 16, hint, TerminalPalette.Dots);
        }

        /// <summary>The place of the drone, right of the log, down to <paramref name="bottom"/>.</summary>
        public static RectInt DroneArea(PixelCanvas canvas, int bottom)
        {
            int left = Margin + Columns * PixelCanvas.GlyphWidth + 4;
            return new RectInt(left, Top, canvas.Width - left - 4, bottom - Top);
        }

        /// <summary>The lowest a page may draw without touching the hint.</summary>
        public static int Bottom(int canvasHeight)
        {
            return canvasHeight - FooterHeight;
        }

        /// <summary>The line under a heading.</summary>
        public static void Rule(PixelCanvas canvas, int y, int columns)
        {
            canvas.Fill(Margin, y + Line / 2, columns * PixelCanvas.GlyphWidth, 1, TerminalPalette.Pointer);
        }

        /// <summary>The name of a value and the value.</summary>
        public static void Result(PixelCanvas canvas, int y, string name, string result, Color32 color)
        {
            canvas.Text(Margin, y, name, TerminalPalette.Label);
            canvas.Text(Margin + ResultColumn * PixelCanvas.GlyphWidth, y, result, color);
        }

        /// <summary>A unit's name the way the game's cockpit log writes file names.</summary>
        public static string FileName(string unit)
        {
            return unit.ToUpperInvariant().Replace(' ', '_').Replace('-', '_');
        }
    }
}
