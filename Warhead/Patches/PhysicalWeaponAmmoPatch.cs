using HarmonyLib;
using NuclearOption.PhysicalHUD;
using TMPro;

namespace HammerheadKamikaze.Warhead.Patches
{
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
            if (WarheadStatusDisplay.TryGetWarhead(station, out KamikazeWarheadWeapon warhead) && !warhead.HasDetonated)
            {
                AmmoText(__instance).SetText(warhead.IsArmed ? WarheadStatusDisplay.ArmedText : WarheadStatusDisplay.SafeText);
            }
        }
    }
}
