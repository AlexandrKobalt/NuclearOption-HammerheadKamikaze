using System.Collections.Generic;
using HammerheadKamikaze.Warhead;
using HarmonyLib;
using NuclearOption.SavedMission;

namespace HammerheadKamikaze.Content.Patches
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
            if (__result || KamikazeContentRegistry.WarheadMount == null || __instance.weaponOptions.Contains(KamikazeContentRegistry.WarheadMount))
            {
                // Already blocked, mod not ready, or this is the set that carries the warheads.
                return;
            }

            List<Loadout.Mount> mounts = loadout.mounts;
            for (int i = 0; i < mounts.Count; i++)
            {
                if (mounts[i].MountType != MountType.Empty && WarheadTiers.IsWarheadMount(mounts[i].WeaponMount))
                {
                    __result = true;
                    return;
                }
            }
        }
    }
}
