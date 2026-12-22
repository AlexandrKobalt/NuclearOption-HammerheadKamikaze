using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The ground station program of the connect sequence: AIRFRAME and DATALINK boxes and the boot log. The script is
    /// <see cref="Length"/> script seconds long; <see cref="IntroSequence"/> decides how fast they pass.
    /// </summary>
    internal static class BootScreen
    {
        public const float Length = 5f;

        // The log is complete here; what is left of the script is the "link established" line standing on screen.
        private const float LogEnd = 4.5f;

        private static readonly string[] Steps =
        {
            "VIDEO RECEIVER", "KEY EXCHANGE", "FLIGHT CONTROL LINK", "SENSOR TURRET", "FUEL AND ENGINE", "WARHEAD FUZE", "VIDEO CARRIER"
        };

        private static readonly float[] DoneAt = { 1.2f, 1.7f, 2.3f, 2.8f, 3.2f, 3.7f, 4.2f };
        private const int FuzeStep = 5;

        /// <summary>How many lines of the log are finished at this point of the script.</summary>
        public static int StepsDone(float progress)
        {
            int done = 0;
            while (done < DoneAt.Length && progress >= DoneAt[done])
            {
                done++;
            }

            return done;
        }

        public static void Draw(TerminalScreen screen, in BootData data, float progress, float time)
        {
            screen.Clear(TerminalPalette.Background);
            screen.Band(0, TerminalPalette.Text);
            screen.Put(1, 0, "UAV GROUND STATION 3.2", TerminalPalette.Background);
            screen.Right(95, 0, "LOCAL " + data.LocalTime, TerminalPalette.Background);

            DrawAirframe(screen, data, progress);
            DrawDatalink(screen, data, progress, time);
            DrawLog(screen, data, progress, time);

            float fraction = Mathf.Clamp01(progress / LogEnd);
            screen.Put(2, 27, "LINK", TerminalPalette.Dim);
            screen.Meter(8, 27, 80, fraction, TerminalPalette.Text);
            screen.Right(94, 27, Mathf.RoundToInt(fraction * 100f) + " %", TerminalPalette.Bright);

            screen.Band(TerminalScreen.Rows - 1, TerminalPalette.Text);
            screen.Put(1, TerminalScreen.Rows - 1, data.SkipKey + "  SKIP", TerminalPalette.Background);
        }

        private static void DrawAirframe(TerminalScreen screen, in BootData data, float progress)
        {
            screen.Box(1, 2, 46, 9, TerminalPalette.Frame, "AIRFRAME");
            var typer = new Typer(progress - 0.1f, 110f);

            Field(screen, ref typer, 3, 4, 11, "TYPE", data.Unit, TerminalPalette.Bright);
            Field(screen, ref typer, 3, 5, 11, "OPERATOR", data.Operator, TerminalPalette.Bright);
            Field(screen, ref typer, 3, 6, 11, "WARHEAD", data.Warhead == null ? "NONE" : data.Warhead + (data.Armed ? "  ARMED" : "  SAFE"),
                data.Warhead == null ? TerminalPalette.Bright : data.Armed ? TerminalPalette.Alert : TerminalPalette.Warn);
            Field(screen, ref typer, 3, 7, 11, "FUEL", string.Empty, TerminalPalette.Bright);
            Field(screen, ref typer, 3, 8, 11, "WIND", data.Wind, TerminalPalette.Bright);
            Field(screen, ref typer, 3, 9, 11, "THROTTLE", string.Empty, TerminalPalette.Bright);

            if (progress > 0.9f)
            {
                float grown = Mathf.Clamp01((progress - 0.9f) * 2f);
                screen.Meter(14, 7, 20, grown * data.Fuel, TerminalPalette.Text);
                screen.Put(35, 7, Mathf.RoundToInt(data.Fuel * 100f) + " %", TerminalPalette.Bright);
                screen.Meter(14, 9, 20, data.Throttle, TerminalPalette.Text);
                screen.Put(35, 9, Mathf.RoundToInt(data.Throttle * 100f) + " %", TerminalPalette.Bright);
            }
        }

        private static void DrawDatalink(TerminalScreen screen, in BootData data, float progress, float time)
        {
            screen.Box(49, 2, 46, 9, TerminalPalette.Frame, "DATALINK");
            var typer = new Typer(progress - 0.5f, 110f);

            Field(screen, ref typer, 51, 4, 12, "CARRIER", "14.225 MHz", TerminalPalette.Bright);
            Field(screen, ref typer, 51, 5, 12, "CIPHER", "AES-256", TerminalPalette.Bright);
            Field(screen, ref typer, 51, 6, 12, "RELAY", data.HasRelay ? data.Relay : "NO FRIENDLY BASE",
                data.HasRelay ? TerminalPalette.Bright : TerminalPalette.Warn);
            Field(screen, ref typer, 51, 7, 12, "DISTANCE",
                data.HasRelay ? data.RelayDistance + (data.LineOfSight ? "  LOS CLEAR" : "  LOS BLOCKED") : "--",
                data.LineOfSight ? TerminalPalette.Bright : TerminalPalette.Warn);

            if (progress <= 1.6f)
            {
                return;
            }

            // The link line: a packet runs from the base to the drone until the carrier locks.
            bool locked = progress > DoneAt[DoneAt.Length - 1];
            screen.Put(51, 9, "BASE", TerminalPalette.Frame);
            screen.Right(92, 9, TextFormat.Truncate(data.Unit.Split(' ')[0], 8), locked ? TerminalPalette.Text : TerminalPalette.Dim);
            int head = Mathf.FloorToInt(time * 18f) % 28;
            for (int i = 0; i < 28; i++)
            {
                bool lit = locked || (i >= head - 3 && i <= head);
                screen.Rect((57 + i) * 20f + 3f, 9 * 36f + 17f, 14f, lit ? 4f : 2f, lit ? TerminalPalette.Text : TerminalPalette.Dim);
            }
        }

        private static void DrawLog(TerminalScreen screen, in BootData data, float progress, float time)
        {
            screen.Box(1, 12, 94, 14, TerminalPalette.Frame, "BOOT LOG");

            int row = 14;
            for (int i = 0; i < Steps.Length; i++)
            {
                if ((i == FuzeStep && data.Warhead == null) || progress < DoneAt[i] - 0.45f)
                {
                    continue;
                }

                bool ready = progress >= DoneAt[i];
                string result = !ready ? "|/-\\"[Mathf.FloorToInt(time * 12f) % 4].ToString()
                    : i == FuzeStep ? (data.Armed ? "ARMED" : "SAFE")
                    : i == Steps.Length - 1 ? "LOCKED"
                    : "OK";

                screen.Put(3, row, "C:\\>", TerminalPalette.Dim);
                screen.Put(8, row, (Steps[i] + " ").PadRight(68, '.'), TerminalPalette.Text);
                screen.Put(78, row, "[" + result.PadLeft((8 + result.Length) / 2).PadRight(8) + "]",
                    !ready ? TerminalPalette.Dim : i == FuzeStep ? (data.Armed ? TerminalPalette.Alert : TerminalPalette.Warn) : TerminalPalette.Text);
                row++;
            }

            if (progress > LogEnd)
            {
                screen.Put(3, 23, "LINK ESTABLISHED. HANDING OVER CONTROL", TerminalPalette.Bright);
                if (Mathf.FloorToInt(time * 3f) % 2 == 1)
                {
                    screen.Put(42, 23, "_", TerminalPalette.Bright);
                }
            }
        }

        private static void Field(TerminalScreen screen, ref Typer typer, int column, int row, int indent, string name, string value, Color color)
        {
            screen.Put(column, row, typer.Next(name), TerminalPalette.Dim);
            screen.Put(column + indent, row, typer.Next(value), color);
        }
    }
}
