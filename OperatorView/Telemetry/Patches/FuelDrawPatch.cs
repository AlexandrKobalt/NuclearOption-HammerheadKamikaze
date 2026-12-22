using System;
using HarmonyLib;

namespace HammerheadKamikaze.OperatorView.Telemetry.Patches
{
    /// <summary>An engine takes fuel from the tanks: the exact amount, for the operator's fuel flow.</summary>
    [HarmonyPatch(typeof(Aircraft), nameof(Aircraft.UseFuel))]
    internal static class FuelDrawPatch
    {
        [HarmonyPrefix]
        private static void Prefix(Aircraft __instance, float fuelDrawn)
        {
            try
            {
                FuelFlowMeter.Watched?.Record(__instance, fuelDrawn);
            }
            catch (Exception ex)
            {
                OperatorViewSession.Fail(ex);
            }
        }
    }
}
