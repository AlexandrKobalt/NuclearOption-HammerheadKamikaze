using HammerheadKamikaze.OperatorView.Feed.Model;
using HammerheadKamikaze.OperatorView.Terminal;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The ground station while the drone boots: the log on the left and the airframe on the right, which shows what the
    /// log is checking. First it waits for the throttle.
    /// </summary>
    internal static class StationScreen
    {
        /// <param name="caret">Whether the blinking caret is on.</param>
        public static void DrawWaiting(PixelCanvas canvas, in BootData data, bool caret)
        {
            Page(canvas, data);
            const string prompt = "> WAITING FOR THROTTLE INPUT";
            canvas.Text(StationPage.Margin, StationPage.Top, prompt, TerminalPalette.Accent);
            if (caret)
            {
                canvas.Fill(StationPage.Margin + PixelCanvas.TextWidth(prompt) + 4, StationPage.Top + 1, 7, 10, TerminalPalette.Accent);
            }
        }

        /// <param name="drone">Null if the shape of the drone is not known.</param>
        /// <param name="time">Seconds since the boot started.</param>
        public static void Draw(PixelCanvas canvas, DroneDrawing drone, StationLog log, in BootData data, float time)
        {
            Page(canvas, data);
            // The hint is on the right, so the log may use the whole height.
            log.Draw(canvas, StationPage.Top, canvas.Height - 4, log.Printed(time));
            drone?.Draw(canvas, StationPage.DroneArea(canvas, StationPage.Bottom(canvas.Height)), log.Pose(time), TerminalPalette.Accent, TerminalPalette.Solid);
        }

        private static void Page(PixelCanvas canvas, in BootData data)
        {
            StationPage.Draw(canvas, "LOADING " + data.Profile + ".kprfl", data.SkipKey + " to skip");
        }
    }
}
