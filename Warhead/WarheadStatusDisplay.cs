using NuclearOption.UIStyleSystem;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
    /// <summary>How the warhead station reads on the game's weapon displays: SAFE / ARMED instead of an ammo count.</summary>
    internal static class WarheadStatusDisplay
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
}
