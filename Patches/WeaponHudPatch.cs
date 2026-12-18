using HammerheadKamikaze.Components;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.Patches
{
    internal static class WarheadHud
    {
        public const string ArmedText = "ARMED";
        public const string SafeText = "SAFE";

        public static bool TryGetWarhead(WeaponStation station, out KamikazeWarheadWeapon warhead)
        {
            warhead = null;
            if (station == null || station.Cargo)
            {
                return false;
            }

            foreach (Weapon weapon in station.Weapons)
            {
                if (weapon is KamikazeWarheadWeapon candidate && candidate.IsPrimary)
                {
                    warhead = candidate;
                    return true;
                }
            }

            return false;
        }

        public static Color StatusColor(bool armed)
        {
            return armed ? ThemeManager.Active.ColorTheme.Alert : Color.gray;
        }
    }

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
            if (!WarheadHud.TryGetWarhead(weaponStation, out KamikazeWarheadWeapon warhead) || warhead.HasDetonated)
            {
                return;
            }

            Color color = WarheadHud.StatusColor(warhead.IsArmed);
            AmmoText(__instance).text = warhead.IsArmed ? WarheadHud.ArmedText : WarheadHud.SafeText;
            AmmoText(__instance).color = color;
            NameText(__instance).color = color;
            WeaponImage(__instance).color = color;
        }
    }

    /// <summary>
    /// 3D cockpit HUD (used when the right-hand panel is off): same SAFE / ARMED readout.
    /// </summary>
    [HarmonyPatch(typeof(PhysicalWeaponIndicator), "RefreshAmmoOrCharge")]
    internal static class PhysicalWeaponAmmoPatch
    {
        private static readonly AccessTools.FieldRef<PhysicalWeaponIndicator, TextMeshPro> AmmoText =
            AccessTools.FieldRefAccess<PhysicalWeaponIndicator, TextMeshPro>("weaponAmmoText");

        [HarmonyPostfix]
        private static void Postfix(PhysicalWeaponIndicator __instance, WeaponStation station)
        {
            if (WarheadHud.TryGetWarhead(station, out KamikazeWarheadWeapon warhead) && !warhead.HasDetonated)
            {
                AmmoText(__instance).SetText(warhead.IsArmed ? WarheadHud.ArmedText : WarheadHud.SafeText);
            }
        }
    }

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
            if (!WarheadHud.TryGetWarhead(station, out KamikazeWarheadWeapon warhead) || warhead.HasDetonated)
            {
                return;
            }

            Color color = WarheadHud.StatusColor(warhead.IsArmed);
            NameText(__instance).color = color;
            AmmoText(__instance).color = color;
            WeaponImage(__instance).SetColor(PhysicalHUDApp.BaseColorId, color);
        }
    }
}
