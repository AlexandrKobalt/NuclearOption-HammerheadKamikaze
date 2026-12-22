using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>Colours of the ground station program: black, two dark greens as surfaces, bright green for what lives.</summary>
    internal static class TerminalPalette
    {
        public static readonly Color32 Background = Rgb(0x00, 0x00, 0x00);
        public static readonly Color32 Surface = Rgb(0x00, 0x2c, 0x12);
        public static readonly Color32 StatusBar = Rgb(0x00, 0x70, 0x2f);
        public static readonly Color32 Label = Rgb(0x8f, 0xd6, 0xa4);
        public static readonly Color32 Dots = Rgb(0x2f, 0x7a, 0x4a);
        public static readonly Color32 Bright = Rgb(0xff, 0xff, 0xff);
        public static readonly Color32 Accent = Rgb(0x55, 0xff, 0x55);
        public static readonly Color32 Pointer = Rgb(0x00, 0xaa, 0x00);
        public static readonly Color32 Solid = Rgb(0x00, 0x3a, 0x00);
        public static readonly Color32 SolidAlert = Rgb(0x44, 0x0c, 0x0c);
        public static readonly Color32 Warn = Rgb(0xff, 0xff, 0x55);
        public static readonly Color32 Alert = Rgb(0xff, 0x55, 0x55);

        private static Color32 Rgb(byte r, byte g, byte b)
        {
            return new Color32(r, g, b, 255);
        }
    }
}
