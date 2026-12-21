using HammerheadKamikaze.Warhead;
using HarmonyLib;
using TMPro;

namespace HammerheadKamikaze.Content.Patches
{
    /// <summary>
    /// The aircraft selection menu would label the warhead as a "Gun" with no cost: show the real values.
    /// </summary>
    [HarmonyPatch(typeof(AircraftSelectionMenu), nameof(AircraftSelectionMenu.DisplayInfo), new[] { typeof(WeaponMount) })]
    internal static class WarheadInfoDisplayPatch
    {
        private static readonly AccessTools.FieldRef<AircraftSelectionMenu, TMP_Text> SeekerText =
            AccessTools.FieldRefAccess<AircraftSelectionMenu, TMP_Text>("weaponSeeker");

        private static readonly AccessTools.FieldRef<AircraftSelectionMenu, TMP_Text> CostText =
            AccessTools.FieldRefAccess<AircraftSelectionMenu, TMP_Text>("weaponCost");

        [HarmonyPrefix]
        private static void Prefix()
        {
            // The icon needs GameAssets, which is loaded by the time the menu is shown.
            WarheadIcons.EnsureAssigned();
        }

        [HarmonyPostfix]
        private static void Postfix(AircraftSelectionMenu __instance, WeaponMount mount)
        {
            if (!WarheadTiers.IsWarheadMount(mount) || mount.info == null || mount.info.weaponIcon == null)
            {
                return;
            }

            SeekerText(__instance).text = "Warhead";
            CostText(__instance).text = "C: " + UnitConverter.ValueReading(mount.emptyCost * KamikazeContentRegistry.WarheadHardpointCount);
        }
    }
}
