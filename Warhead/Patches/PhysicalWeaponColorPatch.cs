using HarmonyLib;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.Warhead.Patches
{
    [HarmonyPatch(typeof(PhysicalWeaponIndicator), "RefreshColors")]
    internal static class PhysicalWeaponColorPatch
    {
        private static readonly AccessTools.FieldRef<PhysicalWeaponIndicator, TextMeshPro> NameText =
            AccessTools.FieldRefAccess<PhysicalWeaponIndicator, TextMeshPro>("weaponNameText");

        private static readonly AccessTools.FieldRef<PhysicalWeaponIndicator, TextMeshPro> AmmoText =
            AccessTools.FieldRefAccess<PhysicalWeaponIndicator, TextMeshPro>("weaponAmmoText");

        private static readonly AccessTools.FieldRef<PhysicalWeaponIndicator, MeshRenderer> WeaponImage =
            AccessTools.FieldRefAccess<PhysicalWeaponIndicator, MeshRenderer>("weaponImageRenderer");

        [HarmonyPostfix]
        private static void Postfix(PhysicalWeaponIndicator __instance, WeaponStation station)
        {
            if (!WarheadStatusDisplay.TryGetWarhead(station, out KamikazeWarheadWeapon warhead) || warhead.HasDetonated)
            {
                return;
            }

            Color color = WarheadStatusDisplay.StatusColor(warhead.IsArmed);
            NameText(__instance).color = color;
            AmmoText(__instance).color = color;
            WeaponImage(__instance).SetColor(PhysicalHUDApp.BaseColorId, color);
        }
    }
}
