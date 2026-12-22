using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>
    /// A text-mode screen of 96 x 30 cells, redrawn in full between <see cref="Begin"/> and <see cref="End"/>:
    /// characters go into a cell buffer (one text object per row), frames and bars are plain rectangles under them,
    /// so no font needs box-drawing glyphs. Sizes of rectangles are in design units, 20 x 36 to a cell (the units of
    /// the approved mock-up, <c>docs/assets/link-screens/</c>). Must sit on a canvas with no scaling.
    /// </summary>
    internal sealed class TerminalScreen
    {
        public const int Columns = 96;
        public const int Rows = 30;
        private const float CellWidth = 20f;
        private const float CellHeight = 36f;

        private readonly CanvasGroup _group;
        private readonly Transform _rects;
        private readonly List<Image> _pool = new List<Image>();
        private readonly TextMeshProUGUI[] _lines = new TextMeshProUGUI[Rows];
        private readonly string[] _shown = new string[Rows];
        private readonly char[] _chars = new char[Columns * Rows];
        private readonly Color32[] _colors = new Color32[Columns * Rows];
        private readonly StringBuilder _builder = new StringBuilder(512);

        private int _used;
        private int _screenWidth;
        private int _screenHeight;
        private int _cellX;
        private int _cellY;
        private int _originX;
        private int _originY;
        private string _spacing;

        public TerminalScreen(Transform parent)
        {
            _group = UiFactory.Group("Terminal", parent);
            _rects = UiFactory.Rect("Rects", _group.transform);
            UiFactory.Stretch((RectTransform)_rects);
            RectTransform texts = UiFactory.Rect("Texts", _group.transform);
            UiFactory.Stretch(texts);

            for (int row = 0; row < Rows; row++)
            {
                TextMeshProUGUI line = UiFactory.Text(texts, TextAlignmentOptions.BaselineLeft, 20f, Color.white);
                line.extraPadding = false;
                line.parseCtrlCharacters = false;
                _lines[row] = line;
            }
        }

        public float Alpha
        {
            set { _group.alpha = value; }
        }

        public void Begin()
        {
            UpdateLayout();
            _used = 0;
            for (int i = 0; i < _chars.Length; i++)
            {
                _chars[i] = ' ';
            }
        }

        public void End()
        {
            for (int i = _used; i < _pool.Count; i++)
            {
                _pool[i].enabled = false;
            }

            for (int row = 0; row < Rows; row++)
            {
                string line = Compose(row);
                if (line != _shown[row])
                {
                    _shown[row] = line;
                    _lines[row].text = line;
                }
            }
        }

        // ---- drawing ----

        /// <summary>Fills the whole screen, margins around the grid included.</summary>
        public void Clear(Color color)
        {
            Place(0, 0, _screenWidth, _screenHeight, color);
        }

        /// <summary>A bar across the whole screen width behind one row.</summary>
        public void Band(int row, Color color)
        {
            Place(0, _originY + row * _cellY, _screenWidth, _cellY, color);
        }

        public void Rect(float x, float y, float width, float height, Color color)
        {
            int left = _originX + Mathf.RoundToInt(x * _cellX / CellWidth);
            int top = _originY + Mathf.RoundToInt(y * _cellY / CellHeight);
            int w = Mathf.Max(1, Mathf.RoundToInt(width * _cellX / CellWidth));
            int h = Mathf.Max(1, Mathf.RoundToInt(height * _cellY / CellHeight));
            Place(left, top, w, h, color);
        }

        public void Put(int column, int row, string text, Color color)
        {
            if (row < 0 || row >= Rows || string.IsNullOrEmpty(text))
            {
                return;
            }

            for (int i = 0; i < text.Length; i++)
            {
                int c = column + i;
                if (c >= 0 && c < Columns)
                {
                    // '<' would start a rich-text tag.
                    _chars[row * Columns + c] = text[i] == '<' ? '(' : text[i];
                    _colors[row * Columns + c] = color;
                }
            }
        }

        /// <summary>Text that ends just before <paramref name="column"/>.</summary>
        public void Right(int column, int row, string text, Color color)
        {
            Put(column - text.Length, row, text, color);
        }

        public void Center(int row, string text, Color color)
        {
            Put((Columns - text.Length) / 2, row, text, color);
        }

        /// <summary>A frame through the middle of its border cells, optionally double, with a title on the top edge.</summary>
        public void Box(int column, int row, int width, int height, Color color, string title = null, bool twin = false)
        {
            float x1 = (column + 0.5f) * CellWidth, x2 = (column + width - 0.5f) * CellWidth;
            float y1 = (row + 0.5f) * CellHeight, y2 = (row + height - 0.5f) * CellHeight;
            if (twin)
            {
                Outline(x1, y1, x2, y2, 5f, color);
                Outline(x1, y1, x2, y2, -3f, color);
            }
            else
            {
                Outline(x1, y1, x2, y2, 0f, color);
            }

            if (!string.IsNullOrEmpty(title))
            {
                Rect((column + 2) * CellWidth, row * CellHeight, (title.Length + 2) * CellWidth, CellHeight, TerminalPalette.Background);
                Put(column + 3, row, title, TerminalPalette.Bright);
            }
        }

        /// <summary>A bar of <paramref name="length"/> cells: filled blocks, then a dotted rest.</summary>
        public void Meter(int column, int row, int length, float fraction, Color color)
        {
            int filled = Mathf.RoundToInt(Mathf.Clamp01(fraction) * length);
            for (int i = 0; i < length; i++)
            {
                float x = (column + i) * CellWidth, y = row * CellHeight;
                if (i < filled)
                {
                    Rect(x + 2f, y + 9f, CellWidth - 4f, 19f, color);
                }
                else
                {
                    Rect(x + 6f, y + 17f, 6f, 4f, TerminalPalette.Dim);
                }
            }
        }

        // ---- layout ----

        private void UpdateLayout()
        {
            if (_screenWidth == Screen.width && _screenHeight == Screen.height)
            {
                return;
            }

            _screenWidth = Screen.width;
            _screenHeight = Screen.height;

            // The grid is a base cell times a whole zoom factor (1 at 1080p, 2 at 4K); the text follows the cell.
            int zoom = Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(_screenHeight / 540f, _screenWidth / 960f)));
            int height = Mathf.Max(8, _screenHeight / Rows / zoom);
            int width = Mathf.Max(5, Mathf.Min(Mathf.RoundToInt(height * 0.555f), _screenWidth / Columns / zoom));
            int pointSize = Mathf.RoundToInt(height * 0.8f);

            _cellX = width * zoom;
            _cellY = height * zoom;
            _originX = (_screenWidth - _cellX * Columns) / 2;
            _originY = (_screenHeight - _cellY * Rows) / 2;
            _spacing = "<mspace=" + _cellX.ToString(CultureInfo.InvariantCulture) + ">";

            TMP_FontAsset font = TerminalFont.Get();
            int baseline = Mathf.RoundToInt(height * 0.74f) * zoom;
            for (int row = 0; row < Rows; row++)
            {
                TextMeshProUGUI line = _lines[row];
                if (font != null)
                {
                    line.font = font;
                }

                line.fontSize = pointSize * zoom;
                UiFactory.Place(line.rectTransform, Vector2.up, Vector2.up, new Vector2(_originX, -(_originY + row * _cellY + baseline)),
                    new Vector2(_cellX * Columns, 2f), new Vector2(0f, 0.5f));
                _shown[row] = null;
            }
        }

        private void Outline(float x1, float y1, float x2, float y2, float grow, Color color)
        {
            Rect(x1 - grow, y1 - grow, x2 - x1 + 2f * grow + 2f, 2f, color);
            Rect(x1 - grow, y2 + grow, x2 - x1 + 2f * grow + 2f, 2f, color);
            Rect(x1 - grow, y1 - grow, 2f, y2 - y1 + 2f * grow + 2f, color);
            Rect(x2 + grow, y1 - grow, 2f, y2 - y1 + 2f * grow + 2f, color);
        }

        private void Place(int left, int top, int width, int height, Color color)
        {
            if (_used == _pool.Count)
            {
                _pool.Add(UiFactory.Image("Rect", _rects, color));
            }

            Image image = _pool[_used++];
            image.enabled = true;
            image.color = color;
            UiFactory.Place(image.rectTransform, Vector2.up, Vector2.up, new Vector2(left, -top), new Vector2(width, height), Vector2.up);
        }

        private string Compose(int row)
        {
            int start = row * Columns;
            int end = start + Columns;
            while (end > start && _chars[end - 1] == ' ')
            {
                end--;
            }

            if (end == start)
            {
                return string.Empty;
            }

            _builder.Length = 0;
            _builder.Append(_spacing);
            Color32 current = default;
            bool open = false;
            for (int i = start; i < end; i++)
            {
                Color32 color = _colors[i];
                if (_chars[i] != ' ' && (!open || color.r != current.r || color.g != current.g || color.b != current.b || color.a != current.a))
                {
                    current = color;
                    open = true;
                    _builder.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(color)).Append('>');
                }

                _builder.Append(_chars[i]);
            }

            return _builder.ToString();
        }
    }
}
