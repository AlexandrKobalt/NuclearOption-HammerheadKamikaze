using System.Globalization;
using HammerheadKamikaze.OperatorView.Telemetry;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>Speed tape on the left with the current value in a pointed box, G and angle of attack under it.</summary>
    internal sealed class SpeedPanel : HudPanel
    {
        private const float LineX = 560f;

        private readonly Aircraft _aircraft;
        private readonly FeedTelemetry _telemetry;
        private readonly float _factor;
        private readonly HudTape _tape;
        private readonly HudText _value;
        private readonly HudRow _g;
        private readonly HudRow _aoa;

        public SpeedPanel(Transform parent, Aircraft aircraft, FeedTelemetry telemetry)
        {
            _aircraft = aircraft;
            _telemetry = telemetry;

            bool metric = PlayerSettings.unitSystem == PlayerSettings.UnitSystem.Metric;
            _factor = metric ? 3.6f : 1.94384f;
            _tape = HudTape.Vertical(parent, LineX, 170f, metric ? 1.2f : 2f, metric ? 50f : 20f, metric ? 10f : 5f, 1, 0f, Format);

            new HudText(parent, HudBand.Middle, LineX - 10f, 354f, 20f, TextAlignmentOptions.MidlineRight, HudStyle.Ink).Set(metric ? "SPD km/h" : "SPD kt");
            HudDraw.PointerBox(parent, HudBand.Middle, LineX - 2f, 540f, 120f, 48f, -1, HudStyle.Ink);
            _value = new HudText(parent, HudBand.Middle, LineX - 30f, 550f, 30f, TextAlignmentOptions.MidlineRight, HudStyle.Ink, true);

            _g = new HudRow(parent, HudBand.Middle, 400f, LineX, 750f, "G");
            _aoa = new HudRow(parent, HudBand.Middle, 400f, LineX, 782f, "AOA");
        }

        public override void Update()
        {
            _tape.Update(_aircraft.speed * _factor);
        }

        public override void Refresh()
        {
            _value.Set(Format(_aircraft.speed * _factor));
            _g.Set((_telemetry != null ? _telemetry.GLoad : 1f).ToString("0.0", CultureInfo.InvariantCulture));

            if (_aircraft.speed <= 10f || _aircraft.cockpit == null || _aircraft.cockpit.rb == null)
            {
                _aoa.Set("--", HudStyle.Ink);
                return;
            }

            Vector3 local = _aircraft.cockpit.transform.InverseTransformDirection(_aircraft.cockpit.rb.linearVelocity);
            float aoa = Mathf.Atan2(local.y, local.z) * -Mathf.Rad2Deg;
            _aoa.Set(aoa.ToString("0.0", CultureInfo.InvariantCulture) + "°", Mathf.Abs(aoa) > 20f ? HudStyle.Warn : HudStyle.Ink);
        }

        private static string Format(float value)
        {
            return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
        }
    }
}
