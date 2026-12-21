using System.Text;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>Warnings above the bottom of the screen: interference cause, missile warning, time to ground, bingo fuel.</summary>
    internal sealed class AlertLine
    {
        private const float RefreshInterval = 0.2f;

        private readonly FeedTelemetry _telemetry;
        private readonly FeedInterference _interference;
        private readonly TextMeshProUGUI _text;
        private float _timer = RefreshInterval;

        public AlertLine(Transform parent, FeedTelemetry telemetry, FeedInterference interference)
        {
            _telemetry = telemetry;
            _interference = interference;

            _text = UiFactory.Text(parent, TextAlignmentOptions.Bottom, 30f, Color.white, singleLine: false);
            UiFactory.Place(_text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 215f), new Vector2(1200f, 120f), new Vector2(0.5f, 0f));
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

        private string BuildText()
        {
            StringBuilder alert = new StringBuilder(128);
            FeedTelemetry t = _telemetry;
            if (_interference.IsStrong)
            {
                alert.Append("<color=#ff4040>SIGNAL INTERFERENCE: ").Append(FeedInterference.Label(_interference.Dominant)).Append("</color>\n");
            }

            if (t.IncomingMissile)
            {
                alert.Append("<color=#ff4040>THREAT MSL WARNING</color>\n");
            }

            if (t.TimeToGround > 0f && t.TimeToGround < 15f)
            {
                string color = t.TimeToGround < 5f ? "#ff4040" : "#ffb030";
                alert.Append("<color=").Append(color).Append(">TTG ").Append(t.TimeToGround.ToString("0.0")).Append(" s</color>\n");
            }

            if (t.Bingo && Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f)
            {
                alert.Append("<color=#ffb030>BINGO FUEL - RETURN TO RELAY</color>\n");
            }

            return alert.ToString().TrimEnd('\n');
        }
    }
}
