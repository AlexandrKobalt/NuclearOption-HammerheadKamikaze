using HammerheadKamikaze.Audio;
using HammerheadKamikaze.Components;
using HammerheadKamikaze.Networking;
using HarmonyLib;

namespace HammerheadKamikaze.Patches
{
    /// <summary>
    /// With the warhead station selected, the fire button never launches anything: a single press toggles
    /// SAFE / ARMED. Holding the button does not repeat (GetButtonDown fires once per press).
    /// AI pilots are simply blocked here; the kamikaze AI arms the warhead directly.
    /// </summary>
    [HarmonyPatch(typeof(Pilot), nameof(Pilot.Fire))]
    internal static class PilotFirePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Pilot __instance)
        {
            Aircraft aircraft = __instance.aircraft;
            if (aircraft == null || !KamikazeWarheadWeapon.TryGet(aircraft, out KamikazeWarheadWeapon warhead))
            {
                return true;
            }

            WeaponStation station = aircraft.weaponManager != null ? aircraft.weaponManager.currentWeaponStation : null;
            if (station == null || !station.Weapons.Contains(warhead))
            {
                // Another station is selected: the warhead stays out of it.
                return true;
            }

            if (aircraft.disabled || warhead.HasDetonated)
            {
                return false;
            }

            if (GameManager.IsLocalAircraft(aircraft)
                && GameManager.playerInput != null
                && GameManager.playerInput.GetButtonDown("Fire")
                && !station.SafetyIsOn(aircraft))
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

                SceneSingleton<AircraftActionsReport>.i.ReportText(
                    warhead.IsArmed ? "Warhead <b>ARMED</b>" : "Warhead <b>SAFE</b>", 3f);

                // Refreshes the right-hand panel and the 3D HUD.
                station.Updated();
            }

            return false;
        }
    }
}
