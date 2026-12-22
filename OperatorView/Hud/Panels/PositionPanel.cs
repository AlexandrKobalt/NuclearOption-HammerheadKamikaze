using System.Globalization;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>The line at the very bottom: coordinates, time of day, mission time.</summary>
    internal sealed class PositionPanel : HudPanel
    {
        private readonly Aircraft _aircraft;
        private readonly HudText _text;

        public PositionPanel(Transform parent, Aircraft aircraft)
        {
            _aircraft = aircraft;
            _text = new HudText(parent, HudBand.Bottom, 960f, 1064f, 18f, TextAlignmentOptions.Midline, HudStyle.Faint);
        }

        public override void Refresh()
        {
            string clock = "--:--";
            if (NetworkSceneSingleton<LevelInfo>.i != null)
            {
                clock = UnitConverter.TimeOfDay(NetworkSceneSingleton<LevelInfo>.i.timeOfDay, includeSeconds: false);
            }

            string mission = "--:--:--";
            if (NetworkSceneSingleton<MissionManager>.i != null)
            {
                mission = UnitConverter.TimeOfDay(NetworkSceneSingleton<MissionManager>.i.MissionTime / 3600f, includeSeconds: true);
            }

            GlobalPosition position = _aircraft.GlobalPosition();
            (float lat, float lon) geodetic = ACMITelemetryManager.CartesianToGeodetic(position.x, position.z);
            _text.Set(Coordinate(geodetic.lat, 'N', 'S', 2) + "   " + Coordinate(geodetic.lon, 'E', 'W', 3) + "     LOCAL " + clock + "     MSN " + mission);
        }

        private static string Coordinate(float degrees, char positive, char negative, int degreeDigits)
        {
            char hemisphere = degrees >= 0f ? positive : negative;
            degrees = Mathf.Abs(degrees);
            int whole = (int)degrees;
            float minutes = (degrees - whole) * 60f;
            return hemisphere + " " + whole.ToString(CultureInfo.InvariantCulture).PadLeft(degreeDigits, '0') + "°" + minutes.ToString("00.000", CultureInfo.InvariantCulture) + "'";
        }
    }
}
