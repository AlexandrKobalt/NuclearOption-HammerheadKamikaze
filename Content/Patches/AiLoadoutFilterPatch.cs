using System.Collections.Generic;
using HammerheadKamikaze.Warhead;
using HarmonyLib;
using NuclearOption.SavedMission;
using UnityEngine;

namespace HammerheadKamikaze.Content.Patches
{
    /// <summary>
    /// Keeps airbase-spawned AI aircraft from randomly picking kamikaze mounts unless the config allows it.
    /// When allowed, a warhead pick clears the other hardpoint sets, mirroring the player-side restriction.
    /// </summary>
    [HarmonyPatch(typeof(WeaponManager), nameof(WeaponManager.SelectAIAircraftWeapons))]
    internal static class AiLoadoutFilterPatch
    {
        [HarmonyPostfix]
        private static void Postfix(WeaponManager __instance, Airbase parentAirbase, ref Loadout __result)
        {
            if (__result == null || KamikazeContentRegistry.WarheadMount == null)
            {
                return;
            }

            List<Loadout.Mount> mounts = __result.mounts;
            HardpointSet[] sets = __instance.hardpointSets;
            bool allowed = ModConfig.AllowRandomAiLoadout.Value;

            for (int i = 0; i < mounts.Count && i < sets.Length; i++)
            {
                Loadout.Mount picked = mounts[i];
                if (picked.MountType == MountType.Empty || !KamikazeContentRegistry.IsKamikazeMount(picked.WeaponMount))
                {
                    continue;
                }

                if (!allowed)
                {
                    mounts[i] = Reroll(sets[i], parentAirbase);
                }
                else if (WarheadTiers.IsWarheadMount(picked.WeaponMount))
                {
                    for (int j = 0; j < mounts.Count; j++)
                    {
                        if (j != i)
                        {
                            mounts[j] = Loadout.Mount.Empty;
                        }
                    }

                    return;
                }
            }
        }

        private static Loadout.Mount Reroll(HardpointSet set, Airbase airbase)
        {
            List<WeaponMount> candidates = new List<WeaponMount>();
            if (airbase != null && airbase.CurrentHQ != null)
            {
                WeaponChecker.GetAvailableWeaponsNonAlloc(null, set, airbase, airbase.CurrentHQ, allowEmpty: false, candidates);
            }
            else
            {
                candidates.AddRange(set.weaponOptions);
            }

            candidates.RemoveAll(m => m == null || m.Cargo || KamikazeContentRegistry.IsKamikazeMount(m));
            if (candidates.Count == 0)
            {
                return Loadout.Mount.Empty;
            }

            return new Loadout.Mount(candidates[Random.Range(0, candidates.Count)]);
        }
    }
}
