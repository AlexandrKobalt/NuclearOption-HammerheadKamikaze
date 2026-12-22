using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>A named level bar with its percentage: label, bar, number in one row.</summary>
    internal sealed class HudGauge
    {
        private const float BarOffset = 66f;
        private const float BarWidth = 200f;
        private const float BarHeight = 12f;
        private const float RowWidth = 340f;

        private readonly HudText _value;
        private readonly RectTransform _frame;
        private readonly Image _fill;
        private int _percent = -1;

        public HudGauge(Transform parent, float x, float baseline, string name)
        {
            new HudText(parent, HudBand.Bottom, x, baseline, HudStyle.LabelSize, TextAlignmentOptions.MidlineLeft, HudStyle.Label).Set(name);
            _frame = HudDraw.Frame(parent, HudBand.Bottom, x + BarOffset, baseline - 13f, BarWidth, BarHeight, HudStyle.Ink);
            _fill = HudDraw.Fill(parent, HudBand.Bottom, x + BarOffset + 3f, baseline - 10f, BarWidth - 6f, BarHeight - 6f, HudStyle.Ink);
            _value = new HudText(parent, HudBand.Bottom, x + RowWidth, baseline + 1f, HudStyle.ValueSize, TextAlignmentOptions.MidlineRight, HudStyle.Ink);
        }

        public void Set(float fraction, Color color)
        {
            int percent = Mathf.RoundToInt(Mathf.Clamp01(fraction) * 100f);
            if (percent != _percent)
            {
                _percent = percent;
                _value.Set(percent + "%");
                _fill.rectTransform.sizeDelta = new Vector2((BarWidth - 6f) * percent / 100f, BarHeight - 6f);
            }

            _value.Color = color;
            _fill.color = color;
            HudDraw.SetFrameColor(_frame, color);
        }
    }
}
