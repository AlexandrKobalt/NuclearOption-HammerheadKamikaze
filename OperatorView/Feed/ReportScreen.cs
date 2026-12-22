using System.Collections.Generic;
using HammerheadKamikaze.OperatorView.Sortie;
using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>What the sortie report prints, already formatted.</summary>
    internal struct ReportData
    {
        /// <summary>The unit as a file name.</summary>
        public string Profile;
        public string Outcome;
        /// <summary>The drone was lost, not detonated by its operator.</summary>
        public bool Failed;
        public string FlightTime;
        public string Distance;
        public string MaxSpeed;
        public string FuelLeft;
        public string Grid;
        public string Altitude;
        public SortieSummary Summary;
        public string CloseKey;
    }

    /// <summary>
    /// The sortie report, printed by the station like its boot log: the outcome and the figures of the flight, then what
    /// each side lost. The units destroyed turn on the right, see <see cref="ReportModels"/>.
    /// </summary>
    internal static class ReportScreen
    {
        /// <summary>Lines of the first block: heading, rule, seven figures.</summary>
        public const int FlightLines = 9;

        private const int ListTop = StationPage.Top + (FlightLines + 1) * StationPage.Line;
        // Characters: a unit's count ends before its name, its result ends the line.
        private const int NameColumn = 5;
        private const int NameLength = 23;

        /// <param name="age">Seconds the report has been on screen.</param>
        /// <param name="collect">Seconds until the losses come in.</param>
        /// <param name="lineStep">Seconds between lines appearing.</param>
        /// <param name="scroll">The first line of the losses shown, see <see cref="ScrollLimit"/>.</param>
        public static void Draw(PixelCanvas canvas, ReportModels models, in ReportData data, float age, float collect, float lineStep, int scroll)
        {
            StationPage.Draw(canvas, "SORTIE " + data.Profile + ".log", data.CloseKey + " to close");
            bool collected = age >= collect;
            DrawFlight(canvas, data, Mathf.FloorToInt(age / lineStep) + 1, collected);
            if (!collected)
            {
                if (age >= FlightLines * lineStep)
                {
                    canvas.Text(StationPage.Margin, ListTop, "> Collecting damage data", TerminalPalette.Accent);
                }

                return;
            }

            int limit = ScrollLimit(data.Summary, canvas.Height);
            scroll = Mathf.Clamp(scroll, 0, limit);
            DrawLosses(canvas, data.Summary, scroll, Mathf.FloorToInt((age - collect) / lineStep) + 1);
            models.Draw(canvas, StationPage.DroneArea(canvas, StationPage.Bottom(canvas.Height)), data.Summary, age, limit > 0 ? scroll / (float)limit : 0f);
            if (limit > 0)
            {
                canvas.Text(StationPage.Margin, canvas.Height - 16, "↑↓ to scroll", TerminalPalette.Dots);
            }
        }

        /// <summary>How many lines of the losses are on screen at once.</summary>
        public static int Shown(SortieSummary summary, int canvasHeight)
        {
            return Mathf.Min(LineCount(summary), Mathf.Max(1, (StationPage.Bottom(canvasHeight) - ListTop) / StationPage.Line));
        }

        /// <summary>The furthest the losses can be scrolled, 0 if they fit.</summary>
        public static int ScrollLimit(SortieSummary summary, int canvasHeight)
        {
            return LineCount(summary) - Shown(summary, canvasHeight);
        }

        // Heading, rule and units of each side; the own side only if it lost something, after an empty line.
        private static int LineCount(SortieSummary summary)
        {
            return 2 + Mathf.Max(1, summary.Enemy.Count) + (summary.Friendly.Count > 0 ? 3 + summary.Friendly.Count : 0);
        }

        private static void DrawFlight(PixelCanvas canvas, in ReportData data, int printed, bool collected)
        {
            canvas.Text(StationPage.Margin, StationPage.Top, "> " + data.Outcome, data.Failed ? TerminalPalette.Alert : TerminalPalette.Accent);
            if (printed > 1)
            {
                StationPage.Rule(canvas, StationPage.Top + StationPage.Line, StationPage.Columns);
            }

            float net = data.Summary.Net;
            Figure(canvas, 2, printed, "  NET DAMAGE", collected ? Money(net) : "...", collected && net < 0f ? TerminalPalette.Alert : TerminalPalette.Bright);
            Figure(canvas, 3, printed, "  FLIGHT TIME", data.FlightTime, TerminalPalette.Label);
            Figure(canvas, 4, printed, "  DISTANCE", data.Distance, TerminalPalette.Label);
            Figure(canvas, 5, printed, "  TOP SPEED", data.MaxSpeed, TerminalPalette.Label);
            Figure(canvas, 6, printed, "  FUEL LEFT", data.FuelLeft, TerminalPalette.Label);
            Figure(canvas, 7, printed, "  IMPACT GRID", data.Grid, TerminalPalette.Label);
            Figure(canvas, 8, printed, "  IMPACT ALTITUDE", data.Altitude, TerminalPalette.Label);
        }

        private static void Figure(PixelCanvas canvas, int line, int printed, string name, string value, Color32 color)
        {
            if (printed > line)
            {
                StationPage.Result(canvas, StationPage.Top + line * StationPage.Line, name, value, color);
            }
        }

        private static void DrawLosses(PixelCanvas canvas, SortieSummary summary, int scroll, int printed)
        {
            int shown = Mathf.Min(printed, Shown(summary, canvas.Height));
            int line = -scroll;
            DrawSide(canvas, "Enemy losses", Money(summary.EnemyLosses), summary.Enemy, TerminalPalette.Accent, ref line, shown);
            if (summary.Friendly.Count > 0)
            {
                line++;
                DrawSide(canvas, "Friendly losses", Money(-summary.FriendlyLosses), summary.Friendly, TerminalPalette.Alert, ref line, shown);
            }
        }

        private static void DrawSide(PixelCanvas canvas, string title, string sum, List<SortieSummary.Line> units, Color32 color, ref int line, int shown)
        {
            const int right = StationPage.Margin + StationPage.Columns * PixelCanvas.GlyphWidth;
            if (Place(line++, shown, out int y))
            {
                canvas.Text(StationPage.Margin, y, "> " + title, color);
                canvas.TextRight(right, y, sum, color);
            }

            if (Place(line++, shown, out y))
            {
                StationPage.Rule(canvas, y, StationPage.Columns);
            }

            if (units.Count == 0 && Place(line++, shown, out y))
            {
                canvas.Text(StationPage.Margin, y, "  None", TerminalPalette.Label);
            }

            foreach (SortieSummary.Line unit in units)
            {
                if (!Place(line++, shown, out y))
                {
                    continue;
                }

                string result = unit.Destroyed ? "DESTROYED" : unit.Damage < 0f ? "HIT" : Mathf.RoundToInt(unit.Damage * 100f) + " %";
                canvas.TextRight(StationPage.Margin + (NameColumn - 1) * PixelCanvas.GlyphWidth, y, unit.Count.ToString(), TerminalPalette.Label);
                canvas.Text(StationPage.Margin + NameColumn * PixelCanvas.GlyphWidth, y, TextFormat.Truncate(unit.Name, NameLength), TerminalPalette.Label);
                canvas.TextRight(right, y, result, unit.Destroyed ? color : TerminalPalette.Warn);
            }
        }

        private static bool Place(int line, int shown, out int y)
        {
            y = ListTop + line * StationPage.Line;
            return line >= 0 && line < shown;
        }

        private static string Money(float millions)
        {
            return (millions < 0f ? "-" : string.Empty) + UnitConverter.ValueReading(Mathf.Abs(millions));
        }
    }
}
