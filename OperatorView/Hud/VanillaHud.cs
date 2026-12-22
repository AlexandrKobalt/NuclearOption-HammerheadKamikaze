using System;
using System.Collections.Generic;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// Hides the vanilla flight instruments (heading tape, pitch ladder, speed, altitude, G, fuel, throttle, clocks...)
    /// while the drone operator HUD replaces them, and puts them back afterwards.
    /// The instruments are <c>HUDApp</c> components. They are made invisible with a zero-alpha CanvasGroup instead of
    /// being deactivated, so their logic keeps running: the stall horn and the overspeed voice still work.
    /// Weapon, countermeasure, gear, warning and map widgets are left alone.
    /// The game has two HUDs: the 2D canvas one (<c>HUDApp</c>, <c>FlightHud</c>) and, by default, the 3D "physical" one
    /// (<c>PhysicalHUDApp</c>, <c>PhysicalHUDCenter</c>) drawn by its own overlay camera. Both are hidden here.
    /// </summary>
    internal sealed class VanillaHud
    {
        // Flight-instrument HUDApp types, by class name (the game's own classes are global, not namespaced).
        private static readonly HashSet<string> InstrumentTypes = new HashSet<string>
        {
            "Bearing", "SpeedGauge", "Altitude", "Climbrate", "FuelGauge", "ThrottleGauge", "GIndicators",
            "MachIndicator", "AoADisplay", "AoAIndexer", "AoABracket", "ArtificialHorizon", "BasicFlightInstruments",
            "GameTime", "otherTime", "RPMGauge", "NozzleGauge", "PropGauge", "ReverseThrustGauge", "WingAngleGauge",
            "CustomAxis1Gauge", "HoverIndicator"
        };

        private sealed class Hidden
        {
            public CanvasGroup Group;
            public bool Added;
            public float OriginalAlpha;
        }

        // The game builds its HUD anew for every aircraft, which is noticed at once; this is for anything added to it later.
        private const float RescanInterval = 5f;

        private readonly List<Hidden> _hidden = new List<Hidden>();

        // Physical (3D) HUD: renderers that are switched off every frame; the ones that were on are switched back on at the end.
        private readonly List<Renderer> _physical = new List<Renderer>();
        private readonly HashSet<Renderer> _physicalWasOn = new HashSet<Renderer>();
        private HUDAppManager _manager;
        private PhysicalHUDAppManager _physicalManager;
        private PhysicalHUDApp[] _physicalApps;
        private PhysicalHUDCenter _physicalCenter;
        private bool _hasLegacyState;
        private bool _legacyWasVisible;
        private float _rescanTimer;
        private bool _active;

        public void Apply()
        {
            _active = true;
            Rescan();
            HideLegacy();
        }

        /// <summary>Call every frame: keeps the instruments hidden if the game re-enables them, and finds late-created ones.</summary>
        public void Maintain(float dt)
        {
            if (!_active)
            {
                return;
            }

            _rescanTimer += dt;
            if (_rescanTimer >= RescanInterval || HudReplaced())
            {
                Rescan();
            }

            HidePhysical();

            for (int i = 0; i < _hidden.Count; i++)
            {
                if (_hidden[i].Group != null && _hidden[i].Group.alpha != 0f)
                {
                    _hidden[i].Group.alpha = 0f;
                }
            }

            HideLegacy();
        }

        public void Restore()
        {
            _active = false;

            foreach (Hidden hidden in _hidden)
            {
                if (hidden.Group == null)
                {
                    continue;
                }

                if (hidden.Added)
                {
                    UnityEngine.Object.Destroy(hidden.Group);
                }
                else
                {
                    hidden.Group.alpha = hidden.OriginalAlpha;
                }
            }

            _hidden.Clear();

            foreach (Renderer renderer in _physicalWasOn)
            {
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }

            _physicalWasOn.Clear();
            _physical.Clear();

            try
            {
                FlightHud flightHud = SceneSingleton<FlightHud>.i;
                if (flightHud != null && _hasLegacyState)
                {
                    flightHud.SetLegacyHUDVisible(_legacyWasVisible);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Drone HUD: could not restore the vanilla HUD elements: {ex.Message}");
            }
        }

        private bool HudReplaced()
        {
            PhysicalHUDAppManager physical = SceneSingleton<PhysicalHUDAppManager>.i;
            return SceneSingleton<HUDAppManager>.i != _manager || physical != _physicalManager
                || (physical != null && physical.Apps != _physicalApps) || SceneSingleton<PhysicalHUDCenter>.i != _physicalCenter;
        }

        private void Rescan()
        {
            _rescanTimer = 0f;
            RescanPhysical();

            _manager = SceneSingleton<HUDAppManager>.i;
            if (_manager == null)
            {
                return;
            }

            foreach (HUDApp app in _manager.GetComponentsInChildren<HUDApp>(true))
            {
                if (app == null || !InstrumentTypes.Contains(app.GetType().Name) || IsHidden(app.gameObject))
                {
                    continue;
                }

                CanvasGroup group = app.GetComponent<CanvasGroup>();
                bool added = group == null;
                if (added)
                {
                    group = app.gameObject.AddComponent<CanvasGroup>();
                }

                _hidden.Add(new Hidden { Group = group, Added = added, OriginalAlpha = group.alpha });
                group.alpha = 0f;
            }
        }

        private void RescanPhysical()
        {
            _physicalManager = SceneSingleton<PhysicalHUDAppManager>.i;
            _physicalApps = _physicalManager != null ? _physicalManager.Apps : null;
            _physicalCenter = SceneSingleton<PhysicalHUDCenter>.i;

            _physical.Clear();
            if (_physicalCenter != null)
            {
                AddRenderer(_physicalCenter.CompassTapeRenderer);
                AddRenderer(_physicalCenter.CompassInRenderer);
                AddRenderer(_physicalCenter.PitchLadderRenderer);
                AddRenderer(_physicalCenter.WaterlineRenderer);
                AddRenderer(_physicalCenter.FlightPathRenderer);
            }

            if (_physicalApps != null)
            {
                foreach (PhysicalHUDApp app in _physicalApps)
                {
                    if (app == null || app.LegacyAppType == null || !InstrumentTypes.Contains(app.LegacyAppType.Name))
                    {
                        continue;
                    }

                    foreach (Renderer renderer in app.GetComponentsInChildren<Renderer>(true))
                    {
                        AddRenderer(renderer);
                    }
                }
            }
        }

        private void AddRenderer(Renderer renderer)
        {
            if (renderer != null && !_physical.Contains(renderer))
            {
                _physical.Add(renderer);
            }
        }

        private void HidePhysical()
        {
            for (int i = 0; i < _physical.Count; i++)
            {
                Renderer renderer = _physical[i];
                if (renderer != null && renderer.enabled)
                {
                    _physicalWasOn.Add(renderer);
                    renderer.enabled = false;
                }
            }
        }

        private bool IsHidden(GameObject target)
        {
            foreach (Hidden hidden in _hidden)
            {
                if (hidden.Group != null && hidden.Group.gameObject == target)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Compass strip, pitch ladder, waterline, velocity vector and the virtual joystick of <c>FlightHud</c>.</summary>
        private void HideLegacy()
        {
            FlightHud flightHud = SceneSingleton<FlightHud>.i;
            if (flightHud == null)
            {
                return;
            }

            if (!_hasLegacyState)
            {
                _hasLegacyState = true;
                _legacyWasVisible = flightHud.LegacyHUDVisible;
            }

            if (flightHud.LegacyHUDVisible)
            {
                flightHud.SetLegacyHUDVisible(false);
            }
        }
    }
}
