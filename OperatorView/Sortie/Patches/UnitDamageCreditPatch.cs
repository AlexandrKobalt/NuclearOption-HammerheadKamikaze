using System;
using HarmonyLib;

namespace HammerheadKamikaze.OperatorView.Sortie.Patches
{
    /// <summary>The server credits damage to whoever dealt it, just before applying it.</summary>
    [HarmonyPatch(typeof(Unit), nameof(Unit.RecordDamage))]
    internal static class UnitDamageCreditPatch
    {
        [HarmonyPrefix]
        private static void Prefix(Unit __instance, PersistentID lastDamagedBy)
        {
            try
            {
                if (SortieTracker.Current != null)
                {
                    SortieTracker.Current.DamageCredited(__instance, lastDamagedBy);
                }
            }
            catch (Exception ex)
            {
                OperatorViewSession.Fail(ex);
            }
        }
    }
}
