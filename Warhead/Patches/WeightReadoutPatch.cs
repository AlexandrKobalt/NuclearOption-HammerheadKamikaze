using HarmonyLib;

namespace HammerheadKamikaze.Warhead.Patches
{
    /// <summary>Loadout menu: the gross weight line shows the warhead's own weight limit.</summary>
    [HarmonyPatch(typeof(AircraftSelectionMenu), "UpdateReadouts")]
    internal static class WeightReadoutPatch
    {
        [HarmonyPostfix]
        private static void Postfix(AircraftSelectionMenu __instance)
        {
            WarheadWeightLimit.CorrectReadout(__instance);
        }
    }
}
