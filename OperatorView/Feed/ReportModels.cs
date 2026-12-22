using System.Collections.Generic;
using HammerheadKamikaze.OperatorView.Feed.Model;
using HammerheadKamikaze.OperatorView.Sortie;
using HammerheadKamikaze.OperatorView.Terminal;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>
    /// The right side of the sortie report: every type of unit destroyed, turning, with how many there were. The enemy's
    /// units come first, the own ones follow from a new row in red.
    /// </summary>
    internal sealed class ReportModels
    {
        private const int CountScale = 2;
        private const int MaxColumns = 4;
        private const float TurnsPerSecond = 0.11f;
        // Of all pictures together, to keep the frame rate.
        private const int NewAnglesPerFrame = 2;

        // Null for a unit whose shape is not known: its count and name are shown without it.
        private readonly Dictionary<UnitDefinition, UnitPicture> _pictures = new Dictionary<UnitDefinition, UnitPicture>();

        private int _budget;

        /// <summary>Reads the shape of one more unit; one per call, since the first reading of a shape takes a moment.</summary>
        public void Load(SortieSummary summary)
        {
            if (!LoadNext(summary.Enemy))
            {
                LoadNext(summary.Friendly);
            }
        }

        /// <param name="scroll">0..1, for more units than fit.</param>
        public void Draw(PixelCanvas canvas, RectInt area, SortieSummary summary, float time, float scroll)
        {
            int enemy = CountDestroyed(summary.Enemy), friendly = CountDestroyed(summary.Friendly);
            int columns = 2, visible = 3;
            // Smaller pictures for more units; beyond 4 x 5 the names and shapes would no longer be readable.
            while (columns < MaxColumns && Rows(enemy, columns) + Rows(friendly, columns) > visible)
            {
                columns++;
                visible++;
            }

            _budget = NewAnglesPerFrame;
            int enemyRows = Rows(enemy, columns);
            int first = Mathf.RoundToInt(scroll * Mathf.Max(0, enemyRows + Rows(friendly, columns) - visible));
            var cell = new Vector2Int(area.width / columns, area.height / visible);
            DrawSide(canvas, area, cell, columns, visible, -first, summary.Enemy, enemy, TerminalPalette.Accent, TerminalPalette.Solid, time);
            DrawSide(canvas, area, cell, columns, visible, enemyRows - first, summary.Friendly, friendly, TerminalPalette.Alert, TerminalPalette.SolidAlert, time);
        }

        private bool LoadNext(List<SortieSummary.Line> lines)
        {
            foreach (SortieSummary.Line line in lines)
            {
                if (line.Destroyed && !_pictures.ContainsKey(line.Definition))
                {
                    UnitShape shape = UnitShapeReader.For(line.Definition);
                    _pictures[line.Definition] = shape != null ? new UnitPicture(shape) : null;
                    return true;
                }
            }

            return false;
        }

        // Destroyed units are at the head of a side's list.
        private static int CountDestroyed(List<SortieSummary.Line> lines)
        {
            int count = 0;
            while (count < lines.Count && lines[count].Destroyed)
            {
                count++;
            }

            return count;
        }

        private static int Rows(int units, int columns)
        {
            return (units + columns - 1) / columns;
        }

        private void DrawSide(PixelCanvas canvas, RectInt area, Vector2Int cell, int columns, int visible, int firstRow,
            List<SortieSummary.Line> units, int count, Color32 line, Color32 solid, float time)
        {
            for (int i = 0; i < count; i++)
            {
                int row = firstRow + i / columns;
                if (row < 0 || row >= visible)
                {
                    continue;
                }

                SortieSummary.Line unit = units[i];
                int x = area.x + i % columns * cell.x, y = area.y + row * cell.y;
                int name = y + cell.y - PixelCanvas.GlyphHeight - 4;
                if (_pictures.TryGetValue(unit.Definition, out UnitPicture picture) && picture != null)
                {
                    // Turned a little against each other, so that they do not all need a new angle at once.
                    int step = Mathf.FloorToInt((time * TurnsPerSecond + 0.09f) * UnitPicture.Steps + i * 0.37f) % UnitPicture.Steps;
                    picture.Draw(canvas, new RectInt(x + 2, y, cell.x - 4, name - y - 2), step, line, solid, ref _budget);
                }

                canvas.Text(x + 4, y, "x" + unit.Count, TerminalPalette.Bright, columns < MaxColumns ? CountScale : 1);
                string text = TextFormat.Truncate(unit.Name, cell.x / PixelCanvas.GlyphWidth - 1);
                canvas.Text(x + (cell.x - PixelCanvas.TextWidth(text)) / 2, name, text, TerminalPalette.Label);
            }
        }
    }
}
