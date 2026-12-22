using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>Bottom left: fuel and throttle bars, endurance and range at the measured burn rate.</summary>
    internal sealed class FuelPanel : HudPanel
    {
        private readonly Aircraft _aircraft;
        private readonly FeedTelemetry _telemetry;
        private readonly HudGauge _fuel;
        private readonly HudGauge _throttle;
        private readonly HudRow _endurance;
        private readonly HudRow _range;

        public FuelPanel(Transform parent, Aircraft aircraft, FeedTelemetry telemetry)
        {
            _aircraft = aircraft;
            _telemetry = telemetry;

            _fuel = new HudGauge(parent, 418f, 926f, "FUEL");
            _throttle = new HudGauge(parent, 418f, 958f, "THR");
            _endurance = new HudRow(parent, HudBand.Bottom, 418f, 758f, 994f, "ENDURANCE");
            _range = new HudRow(parent, HudBand.Bottom, 418f, 758f, 1026f, "RANGE");
        }

        public override void Refresh()
        {
            float fuel = _telemetry != null ? _telemetry.FuelFraction : _aircraft.GetFuelLevel();
            bool bingo = _telemetry != null && _telemetry.Bingo;
            Color color = fuel < 0.1f ? HudStyle.Alert : fuel < 0.25f || bingo ? HudStyle.Warn : HudStyle.Ink;
            _fuel.Set(fuel, color);

            ControlInputs inputs = _aircraft.GetInputs();
            _throttle.Set(inputs != null ? inputs.throttle : 0f, HudStyle.Ink);

            bool known = _telemetry != null && _telemetry.EnduranceSeconds >= 0f;
            _endurance.Set(known ? TextFormat.MinutesSeconds(_telemetry.EnduranceSeconds) : "--:--", color);
            _range.Set(known && _telemetry.RangeMeters >= 0f ? UnitConverter.DistanceReading(_telemetry.RangeMeters) : "---", color);
        }
    }
}
