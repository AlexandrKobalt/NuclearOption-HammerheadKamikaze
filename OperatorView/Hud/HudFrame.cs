using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>A frame of four lines that can be repainted, see <see cref="HudDraw.Frame"/>.</summary>
    internal sealed class HudFrame
    {
        private readonly Image[] _lines;
        private Color _color;

        /// <param name="lines">The coloured part of every line, without its dark edge.</param>
        public HudFrame(Image[] lines, Color color)
        {
            _lines = lines;
            _color = color;
        }

        public Color Color
        {
            set
            {
                if (value == _color)
                {
                    return;
                }

                _color = value;
                foreach (Image line in _lines)
                {
                    line.color = value;
                }
            }
        }
    }
}
