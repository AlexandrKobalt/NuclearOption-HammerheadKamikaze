using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>Left of the compass: which airframe this is, and the time of this connection.</summary>
    internal sealed class IdentPanel : HudPanel
    {
        private readonly FeedTelemetry _telemetry;
        private readonly HudText _time;

        public IdentPanel(Transform parent, Aircraft aircraft, FeedTelemetry telemetry)
        {
            _telemetry = telemetry;

            string name = aircraft.definition != null && !string.IsNullOrEmpty(aircraft.definition.unitName) ? aircraft.definition.unitName : "DRONE";
            new HudText(parent, HudBand.Top, 482f, 41f, 22f, TextAlignmentOptions.MidlineLeft, HudStyle.Ink).Set(name.Split(' ')[0].ToUpperInvariant());

            _time = new HudText(parent, HudBand.Top, 482f, 77f, 20f, TextAlignmentOptions.MidlineLeft, HudStyle.Ink);
        }

        public override void Refresh()
        {
            _time.Set("TIME " + TextFormat.MinutesSeconds(_telemetry != null ? _telemetry.FlightTime : 0f));
        }
    }
}
