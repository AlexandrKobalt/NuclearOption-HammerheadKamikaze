using HammerheadKamikaze.OperatorView.Sortie;
using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>The sortie report: how the link was lost, the flight and the battle damage. Full screen.</summary>
    internal static class ReportScreen
    {
        // The box holds this many table rows; a longer table scrolls and gives its last row to the position line.
        private const int TableRows = 12;
        private const int ScrolledRows = TableRows - 1;

        private const int Left = 2;
        private const int RightEdge = 93;

        /// <param name="age">Seconds the report has been on screen.</param>
        /// <param name="collect">Seconds "collecting damage data" is shown before the table.</param>
        /// <param name="lineStep">Seconds between table lines appearing.</param>
        /// <param name="scroll">The first table line shown, see <see cref="ScrollLimit"/>.</param>
        public static void Draw(TerminalScreen screen, SortieTracker sortie, SortieSummary summary, string operatorName,
            float age, float collect, float lineStep, int scroll)
        {
            screen.Clear(TerminalPalette.Background);
            screen.Band(0, TerminalPalette.Text);
            screen.Put(1, 0, "SORTIE REPORT", TerminalPalette.Background);
            screen.Right(95, 0, sortie.DroneName + "  " + operatorName, TerminalPalette.Background);

            var typer = new Typer(age, Mathf.Max(140f, 300f / collect));
            screen.Put(Left + 1, 2, typer.Next("LINK LOST  " + Outcome(sortie, out Color color)), color);

            DrawFlight(screen, sortie, ref typer);
            scroll = Mathf.Clamp(scroll, 0, ScrollLimit(summary));
            DrawDamage(screen, summary, age, collect, lineStep, scroll);

            screen.Band(TerminalScreen.Rows - 1, TerminalPalette.Text);
            screen.Put(1, TerminalScreen.Rows - 1, (ScrollLimit(summary) > 0 ? "UP/DOWN  SCROLL    " : string.Empty) + SkipKey.Label + "  CLOSE", TerminalPalette.Background);
        }

        private static string Outcome(SortieTracker sortie, out Color color)
        {
            if (sortie.Detonated && !sortie.DetonatedAfterLoss)
            {
                color = TerminalPalette.Warn;
                return "WARHEAD DETONATED  " + sortie.Yield;
            }

            color = TerminalPalette.Alert;
            string lost = sortie.Killer != null ? "SHOT DOWN BY " + sortie.Killer.ToUpperInvariant() : "AIRFRAME LOST";
            return sortie.Detonated ? lost + ", WARHEAD DETONATED" : lost;
        }

        private static void DrawFlight(TerminalScreen screen, SortieTracker sortie, ref Typer typer)
        {
            screen.Box(Left - 1, 3, 94, 5, TerminalPalette.Frame, "FLIGHT");

            Pair(screen, ref typer, 2, 4, "FLIGHT TIME", TextFormat.MinutesSeconds(sortie.FlightTime));
            Pair(screen, ref typer, 49, 4, "MAX SPEED", UnitConverter.SpeedReading(sortie.MaxSpeed));
            Pair(screen, ref typer, 2, 5, "DISTANCE", UnitConverter.DistanceReading(sortie.Distance));
            Pair(screen, ref typer, 49, 5, "FUEL LEFT", Mathf.RoundToInt(sortie.Fuel * 100f) + " %");
            Pair(screen, ref typer, 2, 6, "IMPACT GRID", sortie.Grid);
            Pair(screen, ref typer, 49, 6, "IMPACT ALT AGL", UnitConverter.AltitudeReading(sortie.AltitudeAboveGround));
        }

        private static void Pair(TerminalScreen screen, ref Typer typer, int column, int row, string name, string value)
        {
            screen.Put(column + 1, row, typer.Next(name), TerminalPalette.Text);
            screen.Right(column + 43, row, typer.Next(value), TerminalPalette.Bright);
        }

        private static void DrawDamage(TerminalScreen screen, SortieSummary summary, float age, float collect, float lineStep, int scroll)
        {
            screen.Box(Left - 1, 8, 94, 15, TerminalPalette.Frame, "BATTLE DAMAGE");

            if (age < collect)
            {
                screen.Put(Left + 1, 10, "COLLECTING DAMAGE DATA" + new string('.', 1 + Mathf.FloorToInt(Time.unscaledTime * 4f) % 3), TerminalPalette.Text);
                screen.Meter(Left + 1, 12, 88, age / collect, TerminalPalette.Frame);
                return;
            }

            if (summary.Lines.Count == 0)
            {
                screen.Put(Left + 1, 10, "NO TARGETS HIT", TerminalPalette.Dim);
            }
            else
            {
                DrawTable(screen, summary, age - collect, lineStep, scroll);
            }

            if (age < collect + Shown(summary) * lineStep)
            {
                return;
            }

            screen.Put(Left + 1, 23, "DESTROYED", TerminalPalette.Dim);
            screen.Put(Left + 11, 23, summary.Destroyed.ToString(), TerminalPalette.Bright);
            screen.Put(Left + 17, 23, "DAMAGED", TerminalPalette.Dim);
            screen.Put(Left + 25, 23, summary.Damaged.ToString(), TerminalPalette.Bright);
            screen.Put(Left + 31, 23, "ENEMY LOSSES", TerminalPalette.Dim);
            screen.Put(Left + 44, 23, UnitConverter.ValueReading(summary.EnemyLosses), TerminalPalette.Bright);
        }

        /// <summary>How many rows of the box the table takes.</summary>
        public static int Shown(SortieSummary summary)
        {
            return Mathf.Min(summary.Lines.Count, TableRows);
        }

        /// <summary>The furthest the table can be scrolled, 0 if it fits.</summary>
        public static int ScrollLimit(SortieSummary summary)
        {
            return summary.Lines.Count > TableRows ? summary.Lines.Count - ScrolledRows : 0;
        }

        private static void DrawTable(TerminalScreen screen, SortieSummary summary, float age, float lineStep, int scroll)
        {
            const int barColumn = 60;
            const int barLength = 20;

            screen.Put(Left + 1, 9, "UNIT", TerminalPalette.Dim);
            screen.Put(barColumn, 9, "DAMAGE", TerminalPalette.Dim);

            bool scrolls = summary.Lines.Count > TableRows;
            int lines = scrolls ? ScrolledRows : summary.Lines.Count;
            for (int i = 0; i < lines && age >= i * lineStep; i++)
            {
                SortieSummary.Line line = summary.Lines[scroll + i];
                int row = 10 + i;
                Color color = line.Friendly ? TerminalPalette.Alert : line.Destroyed ? TerminalPalette.Bright : TerminalPalette.Text;

                screen.Put(Left + 1, row, line.Count > 1 ? line.Name + " x" + line.Count : line.Name, color);
                if (line.Friendly)
                {
                    screen.Put(Left + 34, row, "FRIENDLY", TerminalPalette.Alert);
                }

                screen.Meter(barColumn, row, barLength, line.Damage,
                    line.Friendly ? TerminalPalette.Alert : line.Destroyed ? TerminalPalette.Warn : TerminalPalette.Text);
                screen.Right(RightEdge - 1, row, line.Destroyed ? "DESTROYED" : line.Damage < 0f ? "HIT" : Mathf.RoundToInt(line.Damage * 100f) + " %", color);
            }

            if (scrolls && age >= lines * lineStep)
            {
                screen.Put(Left + 1, 10 + lines, "LINES " + (scroll + 1) + "-" + (scroll + lines) + " OF " + summary.Lines.Count, TerminalPalette.Warn);
            }
        }
    }
}
