using HammerheadKamikaze.OperatorView.Terminal;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>The short start-up of a drone already in the air: a small window over the live picture.</summary>
    internal static class ReconnectWindow
    {
        public const float Length = 2.2f;

        private const int Column = 24;
        private const int Row = 11;
        private const int Width = 48;

        public static void Draw(TerminalScreen screen, in BootData data, float progress)
        {
            screen.Rect(Column * 20f, Row * 36f, Width * 20f, 8 * 36f, TerminalPalette.Background);
            screen.Box(Column, Row, Width, 8, TerminalPalette.Frame, "RECONNECT  " + data.Unit, twin: true);

            var typer = new Typer(progress - 0.1f, 130f);
            screen.Put(Column + 3, Row + 2, typer.Next("RELAY    " + (data.HasRelay ? data.Relay + "  " + data.RelayDistance : "NO FRIENDLY BASE")), TerminalPalette.Text);
            screen.Put(Column + 3, Row + 3, typer.Next("CIPHER   AES-256  OK"), TerminalPalette.Text);
            screen.Put(Column + 3, Row + 4, typer.Next("WARHEAD  " + (data.Warhead == null ? "NONE" : data.Warhead + (data.Armed ? "   ARMED" : "   SAFE"))),
                data.Armed ? TerminalPalette.Alert : TerminalPalette.Warn);
            screen.Meter(Column + 3, Row + 6, 42, Mathf.Clamp01(progress / 1.7f), TerminalPalette.Text);
        }
    }
}
