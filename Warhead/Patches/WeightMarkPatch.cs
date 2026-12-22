using HarmonyLib;

namespace HammerheadKamikaze.Warhead.Patches
{
    /// <summary>Loadout menu: the overweight mark follows the warhead's own weight limit.</summary>
    [HarmonyPatch(typeof(AircraftSelectionMenu), "Update")]
    internal static class WeightMarkPatch
    {
        [HarmonyPostfix]
        private static void Postfix(AircraftSelectionMenu __instance)
        {
            WarheadWeightLimit.CorrectMark(__instance);
        }
    }
}
