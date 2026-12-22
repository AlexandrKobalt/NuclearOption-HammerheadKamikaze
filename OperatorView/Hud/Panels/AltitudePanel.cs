using System.Globalization;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>
    /// Altitude on the right, laid out as on a fighter's HUD: a tape of the altitude above sea level with the current
    /// value in a pointed box, the radio altitude boxed under the tape ("R"), and a small vertical speed scale with a
    /// moving caret on the inner side.
    /// </summary>
    internal sealed class AltitudePanel : HudPanel
    {
        private const float LineX = 1360f;
        private const float LowAltitude = 150f;
        private const float ClimbX = LineX - 40f;
        private const float ClimbHalf = 60f;
        // The end of the vertical speed scale, m/s; the number under it is not limited.
        private const float ClimbRange = 50f;

        private readonly Aircraft _aircraft;
        private readonly float _factor;
        private readonly HudTape _tape;
        private readonly HudText _value;
        private readonly RectTransform _radarFrame;
        private readonly HudText _radar;
        private readonly RectTransform _caret;
        private readonly HudText _climb;

        public AltitudePanel(Transform parent, Aircraft aircraft)
        {
            _aircraft = aircraft;

            bool metric = PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric;
            _factor = metric ? 1f : 3.28084f;
            _tape = HudTape.Vertical(parent, LineX, 170f, metric ? 0.6f : 0.2f, metric ? 100f : 200f, metric ? 20f : 50f, -1, float.MinValue, Format);

            new HudText(parent, HudBand.Middle, LineX + 10f, 354f, 20f, TextAlignmentOptions.MidlineLeft, HudStyle.Ink).Set(metric ? "ASL m" : "ASL ft");
            HudDraw.PointerBox(parent, HudBand.Middle, LineX + 2f, 540f, 120f, 48f, 1, HudStyle.Ink);
            _value = new HudText(parent, HudBand.Middle, LineX + 112f, 550f, 30f, TextAlignmentOptions.MidlineRight, HudStyle.Ink, true);

            _radarFrame = HudDraw.Frame(parent, HudBand.Middle, LineX + 8f, 724f, 114f, 44f, HudStyle.Ink);
            new HudText(parent, HudBand.Middle, LineX - 2f, 754f, HudStyle.ValueSize, TextAlignmentOptions.MidlineRight, HudStyle.Label).Set("R");
            _radar = new HudText(parent, HudBand.Middle, LineX + 112f, 756f, 30f, TextAlignmentOptions.MidlineRight, HudStyle.Ink, true);

            // The vertical speed scale: ticks at zero, half and full range.
            RectTransform scale = HudDraw.Node("ClimbScale", parent, HudBand.Middle, ClimbX, 540f);
            HudDraw.Bar(scale, Vector2.zero, new Vector2(HudStyle.LineWidth, ClimbHalf * 2f), HudStyle.Ink);
            for (int i = -2; i <= 2; i++)
            {
                float length = i == 0 ? 12f : 7f;
                HudDraw.Bar(scale, new Vector2(length / 2f, i * ClimbHalf / 2f), new Vector2(length, HudStyle.LineWidth), HudStyle.Ink);
            }

            // The caret points at the scale from the outer side of the view.
            _caret = HudDraw.Node("ClimbCaret", parent, HudBand.Middle, ClimbX - 3f, 540f);
            HudDraw.Segment(_caret, new Vector2(-13f, 7f), Vector2.zero, HudStyle.Ink);
            HudDraw.Segment(_caret, Vector2.zero, new Vector2(-13f, -7f), HudStyle.Ink);
            HudDraw.Segment(_caret, new Vector2(-13f, -7f), new Vector2(-13f, 7f), HudStyle.Ink);

            _climb = new HudText(parent, HudBand.Middle, ClimbX - 12f, 628f, HudStyle.LabelSize, TextAlignmentOptions.Midline, HudStyle.Ink);
        }

        public override void Update()
        {
            _tape.Update(_aircraft.transform.position.GlobalY() * _factor);

            float fraction = Mathf.Clamp(ClimbRate() / ClimbRange, -1f, 1f);
            _caret.anchoredPosition = HudDraw.Point(HudBand.Middle, ClimbX - 3f, 540f - fraction * ClimbHalf);
        }

        public override void Refresh()
        {
            _value.Set(Format(_aircraft.GlobalPosition().y * _factor));

            float climb = ClimbRate();
            float radar = _aircraft.radarAlt;
            Color color = radar < LowAltitude && climb < -1f ? HudStyle.Warn : HudStyle.Ink;
            _radar.Color = color;
            _radar.Set(radar > 0f ? Format(radar * _factor) : "--");
            HudDraw.SetFrameColor(_radarFrame, color);
            _climb.Set(UnitConverter.ClimbRateReading(climb));
        }

        private float ClimbRate()
        {
            Rigidbody body = _aircraft.CockpitRB();
            return body != null ? body.linearVelocity.y : 0f;
        }

        private static string Format(float value)
        {
            return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
        }
    }
}
