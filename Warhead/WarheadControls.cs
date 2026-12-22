using HammerheadKamikaze.Core;
using HammerheadKamikaze.Warhead.Network;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>
    /// What the fire button does on the two warhead stations: the warhead itself toggles SAFE / ARMED,
    /// DETONATE sets an armed warhead off where the drone is. Only the local player's presses do anything.
    /// </summary>
    internal static class WarheadControls
    {
        /// <summary>
        /// Handles a press (or a held button) of fire. Returns false when the selected station is not one of the
        /// warhead's, so the game fires it as usual.
        /// </summary>
        public static bool HandleFire(Aircraft aircraft)
        {
            if (!KamikazeWarheadWeapon.TryGet(aircraft, out KamikazeWarheadWeapon warhead))
            {
                return false;
            }

            WeaponStation station = aircraft.weaponManager != null ? aircraft.weaponManager.currentWeaponStation : null;
            if (station == null)
            {
                return false;
            }

            bool toggle = station.Weapons.Contains(warhead);
            if (!toggle && !WarheadStatusDisplay.HasDetonateSwitch(station))
            {
                return false;
            }

            if (!aircraft.disabled
                && !warhead.HasDetonated
                && GameManager.IsLocalAircraft(aircraft)
                && GameManager.playerInput != null
                && GameManager.playerInput.GetButtonDown("Fire")
                && !station.SafetyIsOn(aircraft))
            {
                if (toggle)
                {
                    Toggle(warhead);
                }
                else
                {
                    Detonate(warhead);
                }

                // Refreshes the right-hand panel and the 3D HUD.
                station.Updated();
            }

            return true;
        }

        private static void Toggle(KamikazeWarheadWeapon warhead)
        {
            warhead.ToggleArmed();

            // The server needs the switch too: it decides on hits it sees itself (fragmentation, water)
            // and validates the pilot's impact reports. No-op for the host and in single player.
            WarheadNetwork.SendArmState(warhead.IsArmed);

            if (warhead.IsArmed)
            {
                WarheadAudio.PlayArmed();
            }
            else
            {
                WarheadAudio.PlaySafe();
            }

            Report(warhead.IsArmed ? "Warhead <b>ARMED</b>" : "Warhead <b>SAFE</b>");
        }

        private static void Detonate(KamikazeWarheadWeapon warhead)
        {
            if (!warhead.IsArmed)
            {
                WarheadAudio.PlaySafe();
                Report("Warhead <b>SAFE</b>: arm it first");
                return;
            }

            UnitPart part = warhead.AttachedPart;
            if (part == null)
            {
                return;
            }

            Vector3 position = part.xform.position;
            if (NetworkRole.IsServer)
            {
                WarheadDetonator.Detonate(warhead, position, Vector3.up, hitArmor: false, hitTerrain: false);
            }
            else if (WarheadNetwork.RequestDetonation(position, Vector3.up, hitArmor: false, hitTerrain: false))
            {
                // The same report an impact sends: the server checks the arm state and the distance itself.
                warhead.MarkDetonationRequested();
            }
        }

        private static void Report(string text)
        {
            SceneSingleton<AircraftActionsReport>.i.ReportText(text, 3f);
        }
    }
}
