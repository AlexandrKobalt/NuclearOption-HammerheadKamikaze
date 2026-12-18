using System;
using HammerheadKamikaze.Content;
using HarmonyLib;
using UnityEngine;

namespace HammerheadKamikaze.Patches
{
    /// <summary>
    /// Registers the kamikaze weapon mounts once the Encyclopedia has been (re)built.
    /// The empty Type[] selects the instance AfterLoad(); a static AfterLoad(Encyclopedia) overload also exists.
    /// </summary>
    [HarmonyPatch(typeof(Encyclopedia), "AfterLoad", new Type[0])]
    internal static class EncyclopediaPatch
    {
        [HarmonyPostfix]
        private static void Postfix(Encyclopedia __instance)
        {
            // Encyclopedia.i is still null here (the loader assigns it after AfterLoad), so use __instance.
            KamikazeContentRegistry.Register(__instance);
        }

        /// <summary>
        /// Covers the case where the plugin is patched after the Encyclopedia has already loaded.
        /// </summary>
        public static void RegisterIfAlreadyLoaded()
        {
            if (Encyclopedia.WeaponLookup == null)
            {
                return;
            }

            Encyclopedia[] loaded = Resources.FindObjectsOfTypeAll<Encyclopedia>();
            if (loaded.Length > 0)
            {
                Plugin.Log.LogInfo("Encyclopedia was already loaded; registering kamikaze content now.");
                KamikazeContentRegistry.Register(loaded[0]);
            }
        }
    }
}
