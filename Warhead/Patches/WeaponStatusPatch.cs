using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.Warhead.Patches
{
    /// <summary>
    /// Right-hand weapon panel: the ammo counter of the warhead station reads SAFE / ARMED.
    /// </summary>
    [HarmonyPatch(typeof(WeaponStatus), nameof(WeaponStatus.UpdateDisplay), new[] { typeof(WeaponStation) })]
    internal static class WeaponStatusPatch
    {
        private static readonly AccessTools.FieldRef<WeaponStatus, Image> WeaponImage =
            AccessTools.FieldRefAccess<WeaponStatus, Image>("weaponImage");

        private static readonly AccessTools.FieldRef<WeaponStatus, TextMeshProUGUI> NameText =
            AccessTools.FieldRefAccess<WeaponStatus, TextMeshProUGUI>("nameText");

        private static readonly AccessTools.FieldRef<WeaponStatus, TextMeshProUGUI> AmmoText =
            AccessTools.FieldRefAccess<WeaponStatus, TextMeshProUGUI>("ammoText");

        [HarmonyPostfix]
        private static void Postfix(WeaponStatus __instance, WeaponStation weaponStation)
        {
            if (!WarheadStatusDisplay.TryGetWarhead(weaponStation, out KamikazeWarheadWeapon warhead) || warhead.HasDetonated)
            {
                return;
            }

            Color color = WarheadStatusDisplay.StatusColor(warhead.IsArmed);
            AmmoText(__instance).text = warhead.IsArmed ? WarheadStatusDisplay.ArmedText : WarheadStatusDisplay.SafeText;
            AmmoText(__instance).color = color;
            NameText(__instance).color = color;
            WeaponImage(__instance).color = color;
        }
    }
}
