using System.Globalization;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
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

        // How the drone carrying it compares with a vanilla one; 1 leaves the vanilla figure.
        /// <summary>Radar cross-section factor. Detection range goes with its fourth root.</summary>
        public float RcsFactor { get; }
        /// <summary>Optical visibility factor; visual detection range is proportional to it.</summary>
        public float VisibilityFactor { get; }
        /// <summary>Engine heat factor: the weaker the source, the fewer flares pull an IR missile off.</summary>
        public float HeatFactor { get; }
        /// <summary>Added to the take-off weight limit the loadout menu checks, kg.</summary>
        public float ExtraWeightLimitKg { get; }

        public string YieldNumber { get; }
        public string YieldUnit { get; }
        public string MountKey { get; }
        public string Name { get; }
        public string ShortName { get; }
        public string Description { get; }

        /// <summary>The game objects built for this warhead by <c>Content.WarheadMountFactory</c>; null until the Encyclopedia is loaded.</summary>
        public WeaponMount Mount { get; set; }
        public WeaponInfo Info { get; set; }
        /// <summary>The info of the DETONATE selector entry.</summary>
        public WeaponInfo DetonateInfo { get; set; }

        public WarheadTier(int index, float yieldKg, float massKg, float cost, float armorTierEffectiveness, bool nuclear,
            float rcsFactor = 1f, float visibilityFactor = 1f, float heatFactor = 1f, float extraWeightLimitKg = 0f, string legacyMountKey = null)
        {
            RcsFactor = rcsFactor;
            VisibilityFactor = visibilityFactor;
            HeatFactor = heatFactor;
            ExtraWeightLimitKg = extraWeightLimitKg;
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
                "Fire to toggle SAFE / ARMED, then crash into the target or select DETONATE and fire." +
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
}
