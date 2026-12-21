using HammerheadKamikaze.Warhead.Network;
using HarmonyLib;
using NuclearOption.Networking;

namespace HammerheadKamikaze.Warhead.Patches
{
    /// <summary>
    /// Hooks the warhead messages into the game's network manager as soon as it exists
    /// (the manager is loaded asynchronously, after the plugin starts).
    /// </summary>
    [HarmonyPatch(typeof(NetworkManagerNuclearOption), nameof(NetworkManagerNuclearOption.Awake))]
    internal static class NetworkHookPatch
    {
        [HarmonyPostfix]
        private static void Postfix(NetworkManagerNuclearOption __instance)
        {
            WarheadNetwork.Hook(__instance);
        }
    }
}
