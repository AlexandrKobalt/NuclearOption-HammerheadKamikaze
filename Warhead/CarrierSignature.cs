using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>
    /// How visible the drone carrying a warhead is, to the eye and to heat seekers. Only this drone is changed; the
    /// radar cross-section needs no code here, the game takes it from the mount (<c>WeaponMount.emptyRCS</c>).
    /// It lives on the aircraft, not on the warhead: on a loadout change the game attaches the new warhead before
    /// the old one is destroyed, so the vanilla figures must be remembered in one place and only once.
    /// </summary>
    internal sealed class CarrierSignature : MonoBehaviour
    {
        private static readonly AccessTools.FieldRef<JetNozzle, float> IrMinField =
            AccessTools.FieldRefAccess<JetNozzle, float>("IRMin");

        private static readonly AccessTools.FieldRef<JetNozzle, float> IrMaxField =
            AccessTools.FieldRefAccess<JetNozzle, float>("IRMax");

        private static readonly AccessTools.FieldRef<Aircraft, JetNozzle[]> AircraftNozzles =
            AccessTools.FieldRefAccess<Aircraft, JetNozzle[]>("nozzles");

        private static readonly AccessTools.FieldRef<Turbofan, JetNozzle[]> TurbofanNozzles =
            AccessTools.FieldRefAccess<Turbofan, JetNozzle[]>("nozzles");

        private static readonly AccessTools.FieldRef<Turbojet, JetNozzle[]> TurbojetNozzles =
            AccessTools.FieldRefAccess<Turbojet, JetNozzle[]>("nozzles");

        private Aircraft _aircraft;
        private KamikazeWarheadWeapon _owner;
        private JetNozzle[] _nozzles;
        private float[] _vanillaIrMin;
        private float[] _vanillaIrMax;
        private float _visibilityChange;

        public static void Apply(Aircraft aircraft, KamikazeWarheadWeapon warhead)
        {
            if (!aircraft.TryGetComponent(out CarrierSignature signature))
            {
                signature = aircraft.gameObject.AddComponent<CarrierSignature>();
                signature.Remember(aircraft);
            }

            signature._owner = warhead;
            signature.Set(warhead.Tier.VisibilityFactor, warhead.Tier.HeatFactor);
        }

        /// <summary>Back to the vanilla figures, unless another warhead has taken over since.</summary>
        public static void Release(Unit unit, KamikazeWarheadWeapon warhead)
        {
            if (unit != null && unit.TryGetComponent(out CarrierSignature signature) && ReferenceEquals(signature._owner, warhead))
            {
                signature.Set(1f, 1f);
            }
        }

        private void Remember(Aircraft aircraft)
        {
            _aircraft = aircraft;
            _nozzles = FindNozzles(aircraft);
            _vanillaIrMin = new float[_nozzles.Length];
            _vanillaIrMax = new float[_nozzles.Length];
            for (int i = 0; i < _nozzles.Length; i++)
            {
                _vanillaIrMin[i] = IrMinField(_nozzles[i]);
                _vanillaIrMax[i] = IrMaxField(_nozzles[i]);
            }

            if (_nozzles.Length == 0)
            {
                Plugin.Log.LogWarning($"No jet nozzle on {aircraft.definition.jsonKey}: the warhead does not change its heat signature.");
            }
            else
            {
                Plugin.Log.LogInfo($"Heat signature of {aircraft.definition.jsonKey}: {_nozzles.Length} jet nozzle(s), IR {_vanillaIrMin[0]}..{_vanillaIrMax[0]}.");
            }
        }

        /// <summary>
        /// By the references the aircraft and its engines hold: a search through the aircraft's child objects
        /// finds no nozzle on the Q-4D.
        /// </summary>
        private static JetNozzle[] FindNozzles(Aircraft aircraft)
        {
            var found = new HashSet<JetNozzle>();
            Add(found, AircraftNozzles(aircraft));
            foreach (IEngine engine in aircraft.engineStates)
            {
                if (engine is Turbofan fan)
                {
                    Add(found, TurbofanNozzles(fan));
                }
                else if (engine is Turbojet jet)
                {
                    Add(found, TurbojetNozzles(jet));
                }
            }

            return found.ToArray();
        }

        private static void Add(HashSet<JetNozzle> found, JetNozzle[] nozzles)
        {
            if (nozzles == null)
            {
                return;
            }

            foreach (JetNozzle nozzle in nozzles)
            {
                if (nozzle != null)
                {
                    found.Add(nozzle);
                }
            }
        }

        private void Set(float visibilityFactor, float heatFactor)
        {
            float visibilityChange = _aircraft.definition.visibleRange * (visibilityFactor - 1f);
            _aircraft.ModifyVisibility(visibilityChange - _visibilityChange);
            _visibilityChange = visibilityChange;

            for (int i = 0; i < _nozzles.Length; i++)
            {
                if (_nozzles[i] != null)
                {
                    IrMinField(_nozzles[i]) = _vanillaIrMin[i] * heatFactor;
                    IrMaxField(_nozzles[i]) = _vanillaIrMax[i] * heatFactor;
                }
            }
        }
    }
}
