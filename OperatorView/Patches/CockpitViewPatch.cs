using System;
using HarmonyLib;

namespace HammerheadKamikaze.OperatorView.Patches
{
    /// <summary>
    /// Starts and ends the drone operator view (<see cref="OperatorViewSession"/>) while the local
    /// player is in first-person cockpit view of any drone (<see cref="Pilot.Category.Mechanical"/>), not
    /// just the Q-4D Hammerhead: it mirrors the vanilla check that gates the cockpit pixel vignette
    /// (<c>FlightHud.SetAircraft</c>).
    /// </summary>
    [HarmonyPatch(typeof(CameraCockpitState))]
    internal static class CockpitViewPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(CameraCockpitState.EnterState))]
        private static void EnterPostfix(CameraStateManager cam)
        {
            try
            {
                Enter(cam);
            }
            catch (Exception ex)
            {
                OperatorViewSession.Fail(ex);
            }
        }

        private static void Enter(CameraStateManager cam)
        {
            if (!ModConfig.OperatorViewEnabled.Value || cam == null)
            {
                return;
            }

            if (!(cam.followingUnit is Aircraft aircraft) || aircraft.pilots == null || aircraft.pilots.Length == 0)
            {
                return;
            }

            if (aircraft.pilots[0].category != Pilot.Category.Mechanical || !GameManager.IsLocalAircraft(aircraft))
            {
                return;
            }

            OperatorViewSession.Begin(aircraft);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(CameraCockpitState.LeaveState))]
        private static void LeavePostfix(CameraStateManager cam)
        {
            try
            {
                OperatorViewSession.CockpitLeft();
            }
            catch (Exception ex)
            {
                OperatorViewSession.Fail(ex);
            }
        }
    }
}
