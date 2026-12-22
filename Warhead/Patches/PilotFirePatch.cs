using HarmonyLib;

namespace HammerheadKamikaze.Warhead.Patches
{
    /// <summary>
    /// With a warhead station selected, the fire button never launches anything: <see cref="WarheadControls"/>
    /// takes the press. AI pilots are simply blocked here; the kamikaze AI works the warhead directly.
    /// </summary>
    [HarmonyPatch(typeof(Pilot), nameof(Pilot.Fire))]
    internal static class PilotFirePatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Pilot __instance)
        {
            Aircraft aircraft = __instance.aircraft;
            return aircraft == null || !WarheadControls.HandleFire(aircraft);
        }
    }
}
