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
    /// units come first, the own ones follow from a new row in red. A unit whose picture is not ready, or whose model
    /// cannot be read, is shown without it.
    /// </summary>
    internal sealed class ReportModels
    {
        private const int CountScale = 2;
        private const int MaxColumns = 4;
        private const float TurnsPerSecond = 0.11f;

        private struct Slot
        {
            public SortieSummary.Line Unit;
            public bool Friendly;
            /// <summary>Top left corner.</summary>
            public Vector2Int Position;
            /// <summary>The line of the name, under the picture.</summary>
            public int NameY;
            public Vector2Int PictureSize;
            public int Step;
        }

        private readonly List<Slot> _slots = new List<Slot>();
        private int _columns;
        private int _cellWidth;

        /// <summary>Has the pictures drawn that the report will begin with; call while the report is not up yet.</summary>
        /// <param name="time">When the units come up, on the clock of <see cref="Draw"/>.</param>
        public void Prepare(RectInt area, SortieSummary summary, float time)
        {
            Arrange(area, summary, time, 0f);
            foreach (Slot slot in _slots)
            {
                UnitPictures.Get(slot.Unit.Definition, slot.PictureSize, slot.Step);
            }
        }

        /// <param name="scroll">0..1, for more units than fit.</param>
        public void Draw(PixelCanvas canvas, RectInt area, SortieSummary summary, float time, float scroll)
        {
            Arrange(area, summary, time, scroll);
            foreach (Slot slot in _slots)
            {
                UnitPicture picture = UnitPictures.Get(slot.Unit.Definition, slot.PictureSize, slot.Step);
                picture?.Draw(canvas, new Vector2Int(slot.Position.x + 2, slot.Position.y), slot.Step,
                    slot.Friendly ? TerminalPalette.Alert : TerminalPalette.Accent, slot.Friendly ? TerminalPalette.SolidAlert : TerminalPalette.Solid);

                canvas.Text(slot.Position.x + 4, slot.Position.y, "x" + slot.Unit.Count, TerminalPalette.Bright, _columns < MaxColumns ? CountScale : 1);
                string text = TextFormat.Truncate(slot.Unit.Name, _cellWidth / PixelCanvas.GlyphWidth - 1);
                canvas.Text(slot.Position.x + (_cellWidth - PixelCanvas.TextWidth(text)) / 2, slot.NameY, text, TerminalPalette.Label);
            }
        }

        // Finds the place of every unit on screen.
        private void Arrange(RectInt area, SortieSummary summary, float time, float scroll)
        {
            int enemy = CountDestroyed(summary.Enemy), friendly = CountDestroyed(summary.Friendly);
            int visible = 3;
            _columns = 2;
            // Smaller pictures for more units; beyond 4 x 5 the names and shapes would no longer be readable.
            while (_columns < MaxColumns && Rows(enemy) + Rows(friendly) > visible)
            {
                _columns++;
                visible++;
            }

            _slots.Clear();
            _cellWidth = area.width / _columns;
            int first = Mathf.RoundToInt(scroll * Mathf.Max(0, Rows(enemy) + Rows(friendly) - visible));
            Place(area, visible, -first, summary.Enemy, enemy, false, time);
            Place(area, visible, Rows(enemy) - first, summary.Friendly, friendly, true, time);
        }

        private void Place(RectInt area, int visible, int firstRow, List<SortieSummary.Line> units, int count, bool friendly, float time)
        {
            int cellHeight = area.height / visible;
            for (int i = 0; i < count; i++)
            {
                int row = firstRow + i / _columns;
                if (row < 0 || row >= visible)
                {
                    continue;
                }

                int y = area.y + row * cellHeight, name = y + cellHeight - PixelCanvas.GlyphHeight - 4;
                _slots.Add(new Slot
                {
                    Unit = units[i],
                    Friendly = friendly,
                    Position = new Vector2Int(area.x + i % _columns * _cellWidth, y),
                    NameY = name,
                    PictureSize = new Vector2Int(_cellWidth - 4, name - y - 2),
                    // Turned a little against each other.
                    Step = Mathf.FloorToInt((time * TurnsPerSecond + 0.09f) * UnitPicture.Steps + i * 0.37f) % UnitPicture.Steps
                });
            }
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

        private int Rows(int units)
        {
            return (units + _columns - 1) / _columns;
        }
    }
}
