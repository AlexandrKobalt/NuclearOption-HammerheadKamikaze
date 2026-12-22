using System.Reflection;
using HammerheadKamikaze.Core;
using HarmonyLib;

namespace HammerheadKamikaze.OperatorView.Sortie.Patches
{
    /// <summary>A unit's damage arrives from the server, before it is applied.</summary>
    [HarmonyPatch]
    internal static class UnitDamageReceivedPatch
    {
        private static MethodBase TargetMethod()
        {
            return NetworkMethods.UserCode(typeof(Unit), "RpcDamage");
        }

        [HarmonyPrefix]
        private static void Prefix(Unit __instance)
        {
            if (SortieTracker.Current != null)
            {
                SortieTracker.Current.DamageSeen(__instance);
            }
        }
    }
}
