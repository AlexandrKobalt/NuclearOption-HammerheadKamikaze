using HammerheadKamikaze.OperatorView.Hud.Panels;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// The operator's own flight HUD, drawn instead of the vanilla one (see <see cref="VanillaHud"/>), in the style of a
    /// sensor-feed overlay. This class only owns the panels; each one in <c>Panels/</c> builds and updates its own part.
    /// The layout keeps out of the corners, where the game's event feed, countermeasures, minimap and damage
    /// silhouette stay on screen. Numbers follow the player's unit setting.
    /// </summary>
    internal sealed class DroneFlightHud
    {
        private const float RefreshInterval = 0.1f;

        private readonly Aircraft _aircraft;
        private readonly RectTransform _root;
        private readonly HudPanel[] _panels;
        private float _refreshTimer;

        public DroneFlightHud(Transform parent, Aircraft aircraft, FeedTelemetry telemetry, FeedInterference interference)
        {
            _aircraft = aircraft;

            _root = UiFactory.Rect("FlightHud", parent);
            UiFactory.Stretch(_root);

            try
            {
                _panels = new HudPanel[]
                {
                    new AimSymbology(_root, aircraft),
                    new HeadingPanel(_root, aircraft),
                    new SpeedPanel(_root, aircraft, telemetry),
                    new AltitudePanel(_root, aircraft),
                    new IdentPanel(_root, aircraft, telemetry),
                    new LinkPanel(_root, telemetry, interference),
                    new FuelPanel(_root, aircraft, telemetry),
                    new WarheadPanel(_root, aircraft),
                    new AirframePanel(_root, telemetry),
                    new PositionPanel(_root, aircraft),
                    new AlertPanel(_root, telemetry, interference)
                };

                RefreshPanels();
            }
            catch
            {
                // Leave nothing half-built on screen; the caller brings the vanilla HUD back.
                Destroy();
                throw;
            }
        }

        public void Destroy()
        {
            if (_root != null)
            {
                UnityEngine.Object.Destroy(_root.gameObject);
            }
        }

        public void Update(float dt)
        {
            if (_aircraft == null || _root == null)
            {
                return;
            }

            foreach (HudPanel panel in _panels)
            {
                panel.Update();
            }

            _refreshTimer += dt;
            if (_refreshTimer >= RefreshInterval)
            {
                _refreshTimer = 0f;
                RefreshPanels();
            }
        }

        private void RefreshPanels()
        {
            foreach (HudPanel panel in _panels)
            {
                panel.Refresh();
            }
        }
    }
}
