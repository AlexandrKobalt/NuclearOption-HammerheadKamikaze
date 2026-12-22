using System;
using System.Reflection;
using HammerheadKamikaze.Core;
using HarmonyLib;

namespace HammerheadKamikaze.OperatorView.Sortie.Patches
{
    /// <summary>The "X destroyed Y" message every player receives.</summary>
    [HarmonyPatch]
    internal static class KillMessagePatch
    {
        private static MethodBase TargetMethod()
        {
            return NetworkMethods.UserCode(typeof(MessageManager), "RpcKillMessage");
        }

        [HarmonyPostfix]
        private static void Postfix(PersistentID killerID, PersistentID killedID)
        {
            try
            {
                if (SortieTracker.Current != null)
                {
                    SortieTracker.Current.UnitKilled(killerID, killedID);
                }
            }
            catch (Exception ex)
            {
                OperatorViewSession.Fail(ex);
            }
        }
    }
}
