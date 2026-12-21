using System.Text;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// A compact backed strip on one screen edge (<see cref="ModConfig.TelemetryStripPosition"/>) with the telemetry the
    /// vanilla HUD does not show. Used when the vanilla flight HUD is kept (<see cref="ModConfig.CustomFlightHud"/> off);
    /// the operator HUD (<see cref="DroneFlightHud"/>) carries the same data in its corner blocks.
    /// </summary>
    internal sealed class TelemetryStrip
    {
        private const float RefreshInterval = 0.2f;

        private readonly FeedTelemetry _telemetry;
        private readonly string _unitLabel;
        private readonly GameObject _root;
        private readonly TextMeshProUGUI _text;
        private float _timer = RefreshInterval;

        public TelemetryStrip(Transform parent, FeedTelemetry telemetry, string unitLabel)
        {
            _telemetry = telemetry;
            _unitLabel = unitLabel;

            bool top = ModConfig.TelemetryStripPosition.Value == ScreenEdge.Top;
            float edgeY = top ? 1f : 0f;
            float sign = top ? -1f : 1f;

            RectTransform panel = UiFactory.Rect("TelemetryStrip", parent);
            _root = panel.gameObject;
            UiFactory.Place(panel, new Vector2(0.5f, edgeY), new Vector2(0.5f, edgeY), new Vector2(0f, sign * 10f), new Vector2(900f, 62f), new Vector2(0.5f, edgeY));

            Image background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.01f, 0.06f, 0.02f, 0.55f);
            background.raycastTarget = false;

            // Accent line on the panel edge that faces the screen centre.
            Image accent = UiFactory.Image("Accent", panel, new Color(0.45f, 1f, 0.55f, 0.7f));
            UiFactory.Place(accent.rectTransform, new Vector2(0f, top ? 0f : 1f), new Vector2(1f, top ? 0f : 1f), Vector2.zero, new Vector2(0f, 2f), new Vector2(0.5f, top ? 0f : 1f));

            _text = UiFactory.Text(panel, TextAlignmentOptions.Center, 20f, new Color(0.6f, 1f, 0.65f, 0.92f));
            UiFactory.Stretch(_text.rectTransform);
            _text.rectTransform.offsetMin = new Vector2(10f, 4f);
            _text.rectTransform.offsetMax = new Vector2(-10f, -6f);
        }

        public bool Visible
        {
            set { _root.SetActive(value); }
        }

        public void Update(float dt)
        {
            _timer += dt;
            if (_timer < RefreshInterval)
            {
                return;
            }

            _timer = 0f;
            _text.text = BuildText();
        }

        /// <summary>Two lines: REC / airframe / distance / endurance, then relay / structure / wind.</summary>
        private string BuildText()
        {
            FeedTelemetry t = _telemetry;
            const string sep = "  |  ";

            bool blink = Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.7f;
            StringBuilder line1 = new StringBuilder(128);
            line1.Append(blink ? "<color=#ff3030>REC</color>" : "<color=#ff303040>REC</color>")
                 .Append(' ').Append(TextFormat.MinutesSeconds(t.FlightTime));

            if (!ModConfig.TelemetryStripDetails.Value)
            {
                return FeedStyle.Mono(line1.ToString());
            }

            line1.Append(sep).Append(TextFormat.Truncate(_unitLabel.ToUpperInvariant(), 20));
            line1.Append(sep).Append("DIST ").Append(UnitConverter.DistanceReading(t.DistanceFlown));

            string endurance = t.EnduranceSeconds >= 0f ? TextFormat.MinutesSeconds(t.EnduranceSeconds) : "--:--";
            string range = t.RangeMeters >= 0f ? UnitConverter.DistanceReading(t.RangeMeters) : "---";
            line1.Append(sep).Append("ENDR ").Append(endurance).Append("  RNG ").Append(range);

            StringBuilder line2 = new StringBuilder(128);
            if (t.HasBase)
            {
                string los = t.HasLineOfSight ? "LOS" : "<color=#ffb030>OBSTR</color>";
                line2.Append("RELAY ").Append(TextFormat.Truncate(TextFormat.Clean(t.BaseName).ToUpperInvariant(), 16)).Append(' ')
                     .Append(UnitConverter.DistanceReading(t.BaseDistance)).Append(' ').Append(los);
            }
            else
            {
                line2.Append("RELAY NONE");
            }

            line2.Append(sep).Append("STRUC ").Append(Mathf.RoundToInt(t.Structure * 100f)).Append('%');
            if (t.WindSpeed > 0.5f)
            {
                line2.Append(sep).Append("WIND ").Append(Mathf.RoundToInt(t.WindFrom).ToString("000")).Append("°/").Append(UnitConverter.SpeedReading(t.WindSpeed));
            }

            return FeedStyle.Mono(line1 + "\n" + line2);
        }
    }
}
