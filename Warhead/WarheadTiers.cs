using System.Collections.Generic;
using UnityEngine;

namespace HammerheadKamikaze.Warhead
{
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
                        // Roles: docs/decisions.md. Light slips through, medium takes groups and aircraft,
                        // nuclear flies like a vanilla drone and pays with its price.
                        //                  index  yield kg   mass kg  $M    armor  nuclear
                        new WarheadTier(0,   400f,      200f,   0.3f,  3f,   false,
                            rcsFactor: 0.25f, visibilityFactor: 0.7f, heatFactor: 0.5f, legacyMountKey: "ucav1_kamikaze_warhead"),
                        new WarheadTier(1,  2000f,      500f,   1.5f,  4f,   false,
                            rcsFactor: 0.5f, visibilityFactor: 0.85f, heatFactor: 0.7f),
                        // With full tanks it is 74 kg over the drone's limit; the extra silences the menu warning.
                        new WarheadTier(2, 1500000f,    600f,  12f,    5f,   true,
                            extraWeightLimitKg: 100f)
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
