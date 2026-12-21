using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HammerheadKamikaze.Content
{
    /// <summary>
    /// One selectable kamikaze warhead. It is plain data: yield, mass, price and the game's own "nuclear" flag.
    /// Everything shown to the player (name, icon, description, mount key) is derived from the yield, so a new
    /// warhead is one more row in <see cref="WarheadTiers"/>, with no names to fit and no code to change.
    /// </summary>
    internal sealed class WarheadTier
    {
        public int Index { get; }
        public float YieldKg { get; }
        public float MassKg { get; }
        /// <summary>Price in millions of dollars.</summary>
        public float Cost { get; }
        public float ArmorTierEffectiveness { get; }
        /// <summary>Sets <c>WeaponInfo.nuclear</c>: the game then applies its own tactical-weapon rules (mission permission, airbase warhead stock, AI budget).</summary>
        public bool Nuclear { get; }

        public string YieldNumber { get; }
        public string YieldUnit { get; }
        public string MountKey { get; }
        public string Name { get; }
        public string ShortName { get; }
        public string Description { get; }

        public WeaponMount Mount { get; set; }
        public WeaponInfo Info { get; set; }

        public WarheadTier(int index, float yieldKg, float massKg, float cost, float armorTierEffectiveness, bool nuclear, string legacyMountKey = null)
        {
            Index = index;
            YieldKg = yieldKg;
            MassKg = massKg;
            Cost = cost;
            ArmorTierEffectiveness = armorTierEffectiveness;
            Nuclear = nuclear;

            FormatYield(yieldKg, out string number, out string unit);
            YieldNumber = number;
            YieldUnit = unit;

            string label = number + " " + unit;
            MountKey = legacyMountKey ?? "ucav1_kamikaze_warhead_" + number + unit;
            Name = "Kamikaze Warhead " + label;
            ShortName = "WARHEAD " + number + unit.ToUpperInvariant();
            Description =
                "Integrated " + label + (nuclear ? " tactical nuclear" : " high-explosive") + " warhead: turns the Q-4D into a one-way attack drone. " +
                "Fire to toggle SAFE / ARMED, then crash into the target." +
                (nuclear ? " Needs tactical weapons to be allowed in the mission and warheads in the airbase stock." : string.Empty);
        }

        /// <summary>400 kg -> "400" + "kg"; 1 000 000 kg -> "1" + "kt".</summary>
        public static void FormatYield(float kg, out string number, out string unit)
        {
            if (kg >= 1000000f)
            {
                float kt = kg * 1E-06f;
                number = (kt >= 100f ? kt.ToString("F0", CultureInfo.InvariantCulture) : kt.ToString("0.##", CultureInfo.InvariantCulture));
                unit = "kt";
                return;
            }

            number = Mathf.RoundToInt(kg).ToString(CultureInfo.InvariantCulture);
            unit = "kg";
        }
    }

    /// <summary>The warheads, ordered from the weakest to the most powerful. Index 0 is the original one (kept under its old mount key).</summary>
    internal static class WarheadTiers
    {
        private static WarheadTier[] _all;

        public static IReadOnlyList<WarheadTier> All
        {
            get
            {
                if (_all == null)
                {
                    _all = new[]
                    {
                        //                  index  yield kg   mass kg  $M    armor  nuclear
                        new WarheadTier(0,   400f,      350f,   0.4f,  3f,   false, "ucav1_kamikaze_warhead"),
                        new WarheadTier(1,  2000f,      900f,   1.5f,  4f,   false),
                        new WarheadTier(2, 1500000f,    600f,  12f,    5f,   true)
                    };
                }

                return _all;
            }
        }

        public static WarheadTier Get(int index)
        {
            IReadOnlyList<WarheadTier> all = All;
            return all[Mathf.Clamp(index, 0, all.Count - 1)];
        }

        /// <summary>The original warhead; the C-75 cassette carries this one.</summary>
        public static WarheadTier Original { get { return All[0]; } }

        public static bool IsWarheadMount(WeaponMount mount)
        {
            if (mount == null)
            {
                return false;
            }

            foreach (WarheadTier tier in All)
            {
                if (tier.Mount == mount)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
