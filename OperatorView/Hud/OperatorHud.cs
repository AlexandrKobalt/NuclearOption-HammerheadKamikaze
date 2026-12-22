using System;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// The operator HUD that replaces the vanilla flight instruments; exists only with
    /// <see cref="ModConfig.CustomFlightHud"/> on (with it off the drone has the plain vanilla HUD and nothing of ours).
    /// <see cref="DroneFlightHud"/> lives in the vanilla HUD canvas over the vanilla HUD elements
    /// (<see cref="GameHudLayer.Placement.Above"/>), so it has the same draw order and is shown and hidden by the game;
    /// <see cref="VanillaHud"/> hides the instruments it replaces and <see cref="VanillaTargetScreen"/> moves the game's
    /// target camera window out of the way of the panels. If any of them ever throws, all are undone and the
    /// vanilla HUD comes back, so a bug can never leave the pilot without instruments.
    /// </summary>
    internal sealed class OperatorHud
    {
        private readonly GameHudLayer _layer;
        private DroneFlightHud _flightHud;
        private VanillaHud _vanillaHud;
        private VanillaTargetScreen _targetScreen;

        public OperatorHud(Aircraft aircraft, FeedTelemetry telemetry, FeedInterference interference)
        {
            _layer = GameHudLayer.Create("HK_OperatorHud", GameHudLayer.Placement.Above);
            _layer.Group.alpha = 0f;

            try
            {
                _flightHud = new DroneFlightHud(_layer.Root, aircraft, telemetry, interference);
                _vanillaHud = new VanillaHud();
                _vanillaHud.Apply();
                _targetScreen = new VanillaTargetScreen(aircraft);
            }
            catch (Exception ex)
            {
                FallBackToVanilla(ex);
            }
        }

        /// <param name="reveal">Fade-in after the intro, 0..1.</param>
        public void Update(float dt, float reveal)
        {
            _layer.Refresh();
            _layer.Group.alpha = reveal;

            if (_flightHud == null)
            {
                return;
            }

            try
            {
                _flightHud.Update(dt);
            }
            catch (Exception ex)
            {
                FallBackToVanilla(ex);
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
                _targetScreen?.Maintain();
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
            RestoreVanilla();
            _layer.Destroy();
        }

        private void FallBackToVanilla(Exception ex)
        {
            Plugin.Log.LogError($"Drone flight HUD failed and was switched off, the vanilla HUD is restored: {ex}");
            RestoreVanilla();
            _flightHud?.Destroy();
            _flightHud = null;
        }

        private void RestoreVanilla()
        {
            _targetScreen?.Restore();
            _targetScreen = null;
            _vanillaHud?.Restore();
            _vanillaHud = null;
        }
    }
}
