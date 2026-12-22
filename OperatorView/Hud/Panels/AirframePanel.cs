using HammerheadKamikaze.OperatorView.Telemetry;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>Bottom right: hull integrity, wind, distance flown.</summary>
    internal sealed class AirframePanel : HudPanel
    {
        private readonly FeedTelemetry _telemetry;
        private readonly HudGauge _hull;
        private readonly HudRow _wind;
        private readonly HudRow _flown;

        public AirframePanel(Transform parent, FeedTelemetry telemetry)
        {
            _telemetry = telemetry;

            _hull = new HudGauge(parent, 1194f, 926f, "HULL");
            _wind = new HudRow(parent, HudBand.Bottom, 1194f, 1534f, 962f, "WIND");
            _flown = new HudRow(parent, HudBand.Bottom, 1194f, 1534f, 994f, "FLOWN");
        }

        public override void Refresh()
        {
            float structure = _telemetry != null ? _telemetry.Structure : 1f;
            _hull.Set(structure, structure < 0.5f ? HudStyle.Warn : HudStyle.Ink);

            bool windy = _telemetry != null && _telemetry.WindSpeed > 0.5f;
            _wind.Set(windy ? Mathf.RoundToInt(_telemetry.WindFrom).ToString("000") + "° " + UnitConverter.SpeedReading(_telemetry.WindSpeed) : "CALM");
            _flown.Set(UnitConverter.DistanceReading(_telemetry != null ? _telemetry.DistanceFlown : 0f));
        }
    }
}
