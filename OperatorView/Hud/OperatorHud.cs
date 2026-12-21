using System;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// Everything the operator reads in the live feed. It lives in the vanilla HUD canvas over the vanilla HUD
    /// elements (<see cref="GameHudLayer.Placement.Above"/>), so it behaves like the HUD it replaces: same draw order,
    /// shown and hidden by the game.
    /// <list type="bullet">
    /// <item>With <see cref="ModConfig.CustomFlightHud"/>: <see cref="DroneFlightHud"/> replaces the vanilla flight
    /// instruments, which <see cref="VanillaHud"/> hides. If it ever throws, it is switched off and the vanilla HUD
    /// comes back, so a bug can never leave the pilot without instruments.</item>
    /// <item>Otherwise the vanilla HUD stays and <see cref="TelemetryStrip"/> adds the data it lacks.</item>
    /// <item>Always: <see cref="AlertLine"/>.</item>
    /// </list>
    /// </summary>
    internal sealed class OperatorHud
    {
        private readonly GameHudLayer _layer;
        private readonly TelemetryStrip _strip;
        private readonly AlertLine _alerts;
        private DroneFlightHud _flightHud;
        private VanillaHud _vanillaHud;

        public OperatorHud(Aircraft aircraft, FeedTelemetry telemetry, FeedInterference interference, string unitLabel)
        {
            _layer = GameHudLayer.Create("HK_OperatorHud", GameHudLayer.Placement.Above);
            _layer.Group.alpha = 0f;

            if (ModConfig.CustomFlightHud.Value)
            {
                _vanillaHud = new VanillaHud();
                _vanillaHud.Apply();
                _flightHud = new DroneFlightHud(_layer.Root, aircraft, telemetry);
            }

            _strip = new TelemetryStrip(_layer.Root, telemetry, unitLabel);
            _strip.Visible = _flightHud == null;
            _alerts = new AlertLine(_layer.Root, telemetry, interference);
        }

        /// <param name="reveal">Fade-in after the intro, 0..1.</param>
        /// <param name="live">The intro is over: the text readouts start updating.</param>
        public void Update(float dt, float reveal, bool live)
        {
            _layer.Refresh();
            _layer.Group.alpha = reveal;

            if (_flightHud != null)
            {
                try
                {
                    _flightHud.Update(dt);
                }
                catch (Exception ex)
                {
                    FallBackToVanilla(ex);
                }
            }

            if (live)
            {
                _strip.Update(dt);
                _alerts.Update(dt);
            }
        }

        /// <summary>Run after the game's HUD scripts: they re-enable their instruments while refreshing.</summary>
        public void LateUpdate(float dt)
        {
            if (_vanillaHud == null)
            {
                return;
            }

            try
            {
                _vanillaHud.Maintain(dt);
            }
            catch (Exception ex)
            {
                FallBackToVanilla(ex);
            }
        }

        public void Hide()
        {
            _layer.Group.alpha = 0f;
        }

        public void Destroy()
        {
            _vanillaHud?.Restore();
            _vanillaHud = null;
            _layer.Destroy();
        }

        private void FallBackToVanilla(Exception ex)
        {
            Plugin.Log.LogError($"Drone flight HUD failed and was switched off, the vanilla HUD is restored: {ex}");
            _vanillaHud?.Restore();
            _vanillaHud = null;
            _flightHud?.Destroy();
            _flightHud = null;
            _strip.Visible = true;
        }
    }
}
