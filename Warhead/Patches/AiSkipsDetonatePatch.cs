using HarmonyLib;

namespace HammerheadKamikaze.Warhead.Patches
{
    /// <summary>
    /// The AI never picks the DETONATE entry as a weapon against a target. The local player's HUD asks the same
    /// question for target selection, and gets the game's own answer.
    /// </summary>
    [HarmonyPatch(typeof(CombatAI), nameof(CombatAI.AnalyzeTarget))]
    internal static class AiSkipsDetonatePatch
    {
        [HarmonyPostfix]
        private static void Postfix(WeaponStation weaponStation, Unit analyzer, ref OpportunityThreat __result)
        {
            if (WarheadStatusDisplay.HasDetonateSwitch(weaponStation) && !GameManager.IsLocalAircraft(analyzer))
            {
                __result = new OpportunityThreat(float.MinValue, __result.threat);
            }
        }
    }
}
