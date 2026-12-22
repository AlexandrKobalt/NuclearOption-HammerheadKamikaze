using System.Reflection;
using HammerheadKamikaze.Core;
using HarmonyLib;

namespace HammerheadKamikaze.OperatorView.Sortie.Patches
{
    /// <summary>The same as <see cref="UnitDamageReceivedPatch"/> for aircraft, which override the message.</summary>
    [HarmonyPatch]
    internal static class AircraftDamageReceivedPatch
    {
        private static MethodBase TargetMethod()
        {
            return NetworkMethods.UserCode(typeof(Aircraft), "RpcDamage");
        }

        [HarmonyPrefix]
        private static void Prefix(Aircraft __instance)
        {
            if (SortieTracker.Current != null)
            {
                SortieTracker.Current.DamageSeen(__instance);
            }
        }
    }
}
