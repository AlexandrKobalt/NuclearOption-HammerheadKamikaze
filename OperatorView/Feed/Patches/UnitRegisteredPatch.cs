using System;
using HammerheadKamikaze.OperatorView.Feed.Model;
using HarmonyLib;

namespace HammerheadKamikaze.OperatorView.Feed.Patches
{
    /// <summary>
    /// Every unit passes here when it appears, on the host and on clients: its model is read ahead of the sortie report
    /// that may have to show it.
    /// </summary>
    [HarmonyPatch(typeof(UnitRegistry), nameof(UnitRegistry.RegisterUnit))]
    internal static class UnitRegisteredPatch
    {
        private static bool _failed;

        [HarmonyPostfix]
        private static void Postfix(Unit unit)
        {
            if (_failed)
            {
                return;
            }

            try
            {
                // The report lists neither missiles nor scenery.
                if (unit == null || unit is Missile || unit is Scenery || unit.definition == null
                    || !ModConfig.OperatorViewEnabled.Value || GameManager.IsHeadless || GameManager.gameState == GameState.Editor)
                {
                    return;
                }

                UnitShapes.Request(unit.definition);
            }
            catch (Exception ex)
            {
                // The report asks for what it needs itself.
                _failed = true;
                Plugin.Log.LogError($"Models of units are not read ahead any more: {ex}");
            }
        }
    }
}
