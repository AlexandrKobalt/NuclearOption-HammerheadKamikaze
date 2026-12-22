using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace HammerheadKamikaze.Core
{
    /// <summary>
    /// Finds the receiving side of a game RPC. The network weaver names it <c>UserCode_{Rpc}_{hash}</c>, the hash can
    /// be negative and changes with the signature, so the method is looked up by the part before it.
    /// </summary>
    internal static class NetworkMethods
    {
        public static MethodBase UserCode(Type type, string rpcName)
        {
            string prefix = "UserCode_" + rpcName + "_";
            return AccessTools.GetDeclaredMethods(type).FirstOrDefault(method => method.Name.StartsWith(prefix, StringComparison.Ordinal));
        }
    }
}
