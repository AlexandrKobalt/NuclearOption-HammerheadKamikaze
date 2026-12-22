using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>The green of the operator HUD, as a text-mode palette.</summary>
    internal static class TerminalPalette
    {
        public static readonly Color Background = Rgb(0x04, 0x10, 0x0a);
        public static readonly Color Text = Rgb(0xb4, 0xf5, 0xc0);
        public static readonly Color Dim = Rgb(0x5f, 0x9c, 0x6d);
        public static readonly Color Frame = Rgb(0x79, 0xc9, 0x8a);
        public static readonly Color Bright = Rgb(0xea, 0xff, 0xf0);
        public static readonly Color Warn = Rgb(0xff, 0xb0, 0x30);
        public static readonly Color Alert = Rgb(0xff, 0x5a, 0x5a);

        private static Color Rgb(int r, int g, int b)
        {
            return new Color32((byte)r, (byte)g, (byte)b, 255);
        }
    }
}
