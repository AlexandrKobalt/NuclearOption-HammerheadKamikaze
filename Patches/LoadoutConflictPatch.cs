using System.Collections.Generic;
using HammerheadKamikaze.Content;
using HarmonyLib;
using NuclearOption.SavedMission;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.Patches
{
    /// <summary>
    /// Once the warhead mount is selected on a Q-4D, every other hardpoint set is blocked.
    /// Used by both the loadout UI (WeaponSelector.SetInteractable) and the server-side loadout vetting.
    /// </summary>
    [HarmonyPatch(typeof(HardpointSet), nameof(HardpointSet.BlockedByOtherHardpoint))]
    internal static class WarheadBlocksOtherHardpointsPatch
    {
        [HarmonyPostfix]
        private static void Postfix(HardpointSet __instance, Loadout loadout, ref bool __result)
        {
            WeaponMount warhead = KamikazeContentRegistry.WarheadMount;
            if (__result || warhead == null || __instance.weaponOptions.Contains(warhead))
            {
                // Already blocked, mod not ready, or this is the set that carries the warhead.
                return;
            }

            List<Loadout.Mount> mounts = loadout.mounts;
            for (int i = 0; i < mounts.Count; i++)
            {
                if (mounts[i].MountType != MountType.Empty && mounts[i].WeaponMount == warhead)
                {
                    __result = true;
                    return;
                }
            }
        }
    }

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
                else if (picked.WeaponMount == KamikazeContentRegistry.WarheadMount)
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
            KamikazeContentRegistry.TryAssignIcon();
        }

        [HarmonyPostfix]
        private static void Postfix(AircraftSelectionMenu __instance, WeaponMount mount)
        {
            if (mount == null || mount != KamikazeContentRegistry.WarheadMount || mount.info == null || mount.info.weaponIcon == null)
            {
                return;
            }

            SeekerText(__instance).text = "Warhead";
            CostText(__instance).text = "C: " + UnitConverter.ValueReading(mount.emptyCost * KamikazeContentRegistry.WarheadHardpointCount);
        }
    }
}
