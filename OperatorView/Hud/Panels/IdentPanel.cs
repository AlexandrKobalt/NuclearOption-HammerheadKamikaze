using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>Left of the compass: which airframe this is, and the recording lamp with the time of this connection.</summary>
    internal sealed class IdentPanel : HudPanel
    {
        private readonly FeedTelemetry _telemetry;
        private readonly RawImage _lamp;
        private readonly HudText _recording;

        public IdentPanel(Transform parent, Aircraft aircraft, FeedTelemetry telemetry)
        {
            _telemetry = telemetry;

            string name = aircraft.definition != null && !string.IsNullOrEmpty(aircraft.definition.unitName) ? aircraft.definition.unitName : "DRONE";
            new HudText(parent, HudBand.Top, 482f, 41f, 22f, TextAlignmentOptions.MidlineLeft, HudStyle.Ink).Set(name.Split(' ')[0].ToUpperInvariant());

            _lamp = UiFactory.RawImage("RecordingLamp", parent, HudStyle.Alert);
            _lamp.texture = HudDraw.Disc;
            UiFactory.Place(_lamp.rectTransform, HudDraw.Anchor(HudBand.Top), HudDraw.Anchor(HudBand.Top), HudDraw.Point(HudBand.Top, 490f, 70f), new Vector2(18f, 18f));

            _recording = new HudText(parent, HudBand.Top, 504f, 77f, 20f, TextAlignmentOptions.MidlineLeft, HudStyle.Ink);
        }

        public override void Update()
        {
            _lamp.enabled = Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.7f;
        }

        public override void Refresh()
        {
            _recording.Set("REC " + TextFormat.MinutesSeconds(_telemetry != null ? _telemetry.FlightTime : 0f));
        }
    }
}
