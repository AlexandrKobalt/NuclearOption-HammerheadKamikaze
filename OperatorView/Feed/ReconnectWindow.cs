using HammerheadKamikaze.OperatorView.Feed.Model;
using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>The short start-up of a drone already in the air: a small station window over the live picture.</summary>
    internal static class ReconnectWindow
    {
        private const int Width = 416;
        private const int Height = 132;
        private const int PanelAt = 200;
        private const float FoundAt = 0.5f;

        /// <param name="progress">0..1 of the time the window is up.</param>
        public static void Draw(PixelCanvas canvas, DroneDrawing drone, in BootData data, float progress)
        {
            int x = (canvas.Width - Width) / 2, y = (canvas.Height - Height) / 2;
            canvas.Fill(x, y, Width, Height, TerminalPalette.Background);
            canvas.Fill(x + PanelAt, y + 26, Width - PanelAt, Height - 46, TerminalPalette.Surface);
            canvas.Fill(x, y + Height - 20, Width, 20, TerminalPalette.StatusBar);
            canvas.Text(x + 12, y + 8, data.Unit, TerminalPalette.Bright);
            canvas.Text(x + 12, y + Height - 16, progress < FoundAt ? "Waiting for video" : "Video signal found", TerminalPalette.Bright);
            drone?.Draw(canvas, new RectInt(x + 2, y + 27, PanelAt - 4, Height - 50), DronePose.Finished, TerminalPalette.Accent, TerminalPalette.Solid);

            int left = x + PanelAt + 12, right = x + Width - 12;
            canvas.Text(left, y + 34, data.HasRelay ? TextFormat.Truncate(data.Relay, (right - left) / PixelCanvas.GlyphWidth) : "No friendly base",
                data.HasRelay ? TerminalPalette.Bright : TerminalPalette.Warn);
            if (data.HasRelay)
            {
                canvas.Row(left, right, y + 52, "Distance", data.RelayDistance, TerminalPalette.Label, TerminalPalette.Bright);
            }

            canvas.Row(left, right, y + 66, "Warhead", data.Warhead ?? "none", TerminalPalette.Label, TerminalPalette.Bright);
            if (data.Warhead != null)
            {
                canvas.Row(left, right, y + 80, "Fuze", data.Armed ? "armed" : "safe", TerminalPalette.Label, data.Armed ? TerminalPalette.Alert : TerminalPalette.Warn);
            }
        }
    }
}
