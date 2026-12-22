using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>
    /// Right of the compass: the relay link. The bars are cosmetic, like the whole link: they drop with the picture
    /// interference, and to one bar when terrain blocks the line of sight to the relay base.
    /// </summary>
    internal sealed class LinkPanel : HudPanel
    {
        private const int Bars = 4;

        private readonly FeedTelemetry _telemetry;
        private readonly FeedInterference _interference;
        private readonly RectTransform[] _frames = new RectTransform[Bars];
        private readonly Image[] _fills = new Image[Bars];
        private readonly HudText _distance;
        private readonly HudText _relay;

        public LinkPanel(Transform parent, FeedTelemetry telemetry, FeedInterference interference)
        {
            _telemetry = telemetry;
            _interference = interference;

            new HudText(parent, HudBand.Top, 1296f, 40f, HudStyle.LabelSize, TextAlignmentOptions.MidlineLeft, HudStyle.Label).Set("LINK");
            for (int i = 0; i < Bars; i++)
            {
                float x = 1354f + i * 13f;
                float height = 6f + i * 5f;
                _frames[i] = HudDraw.Frame(parent, HudBand.Top, x, 40f - height, 9f, height, HudStyle.Ink);
                _fills[i] = HudDraw.Fill(parent, HudBand.Top, x, 40f - height, 9f, height, HudStyle.Ink);
            }

            _distance = new HudText(parent, HudBand.Top, 1414f, 41f, 22f, TextAlignmentOptions.MidlineLeft, HudStyle.Ink);
            _relay = new HudText(parent, HudBand.Top, 1296f, 77f, HudStyle.LabelSize, TextAlignmentOptions.MidlineLeft, HudStyle.Label);
        }

        public override void Refresh()
        {
            bool hasBase = _telemetry != null && _telemetry.HasBase;
            bool sight = !hasBase || _telemetry.HasLineOfSight;
            float interference = _interference != null ? _interference.Level : 0f;
            int strength = !hasBase ? 0 : !sight ? 1 : Mathf.Clamp(Bars - (int)(interference * Bars), 1, Bars);
            Color color = strength > 1 ? HudStyle.Ink : HudStyle.Warn;

            for (int i = 0; i < Bars; i++)
            {
                HudDraw.SetFrameColor(_frames[i], color);
                _fills[i].color = color;
                _fills[i].enabled = i < strength;
            }

            _distance.Color = color;
            _distance.Set(hasBase ? UnitConverter.DistanceReading(_telemetry.BaseDistance) : "--");

            _relay.Color = hasBase && sight ? HudStyle.Label : HudStyle.Warn;
            if (!hasBase)
            {
                _relay.Set("NO RELAY");
            }
            else if (!sight)
            {
                _relay.Set("NO LINE OF SIGHT");
            }
            else
            {
                string name = TextFormat.Clean(_telemetry.BaseName).ToUpperInvariant().Replace('\n', ' ');
                _relay.Set("RELAY " + TextFormat.Truncate(name, 18));
            }
        }
    }
}
