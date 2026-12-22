using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>A label on the left and its value on the right.</summary>
    internal sealed class HudRow
    {
        private readonly HudText _value;

        public HudRow(Transform parent, HudBand band, float left, float right, float baseline, string label)
        {
            new HudText(parent, band, left, baseline, HudStyle.LabelSize, TextAlignmentOptions.MidlineLeft, HudStyle.Label).Set(label);
            _value = new HudText(parent, band, right, baseline, HudStyle.ValueSize, TextAlignmentOptions.MidlineRight, HudStyle.Ink);
        }

        public void Set(string value)
        {
            _value.Set(value);
        }

        public void Set(string value, Color color)
        {
            _value.Set(value);
            _value.Color = color;
        }
    }
}
