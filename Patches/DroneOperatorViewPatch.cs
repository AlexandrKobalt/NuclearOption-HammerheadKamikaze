using HammerheadKamikaze.Presentation;
using HarmonyLib;

namespace HammerheadKamikaze.Patches
{
    /// <summary>
    /// Drives the simulated operator video-link overlay (<see cref="DroneOperatorFeed"/>) while the local
    /// player is in first-person cockpit view of any drone (<see cref="Pilot.Category.Mechanical"/>), not
    /// just the Q-4D Hammerhead: it mirrors the vanilla check that gates the cockpit pixel vignette
    /// (<c>FlightHud.SetAircraft</c>).
    /// </summary>
    [HarmonyPatch(typeof(CameraCockpitState))]
    internal static class DroneOperatorViewPatch
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(CameraCockpitState.EnterState))]
        private static void EnterPostfix(CameraStateManager cam)
        {
            if (!ModConfig.EnableOperatorFeedFx.Value || cam == null)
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

            DroneOperatorFeed.Attach(cam, aircraft);
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(CameraCockpitState.LeaveState))]
        private static void LeavePostfix(CameraStateManager cam)
        {
            DroneOperatorFeed.Detach(cam);
        }
    }
}
