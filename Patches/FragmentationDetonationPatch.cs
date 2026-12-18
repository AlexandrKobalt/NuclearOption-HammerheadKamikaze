using HammerheadKamikaze.Combat;
using HammerheadKamikaze.Components;
using HarmonyLib;

namespace HammerheadKamikaze.Patches
{
    /// <summary>
    /// If a direct hit shatters the fuselage part carrying an armed warhead (or the cockpit) in the air,
    /// the warhead goes off on the spot. AeroPart.SpawnFragments calls the base implementation patched here.
    /// </summary>
    [HarmonyPatch(typeof(UnitPart), nameof(UnitPart.SpawnFragments))]
    internal static class FragmentationDetonationPatch
    {
        [HarmonyPostfix]
        private static void Postfix(UnitPart __instance)
        {
            Unit parent = __instance.parentUnit;
            if (!KamikazeWarheadWeapon.TryGet(parent, out KamikazeWarheadWeapon warhead) || !warhead.IsArmed || warhead.HasDetonated)
            {
                return;
            }

            if (!WarheadDetonator.IsServer)
            {
                return;
            }

            Aircraft aircraft = parent as Aircraft;
            if (__instance != warhead.AttachedPart && (aircraft == null || __instance != aircraft.cockpit))
            {
                return;
            }

            WarheadDetonator.Detonate(warhead, __instance.xform.position, UnityEngine.Vector3.up, hitArmor: false, hitTerrain: false);
        }
    }
}
