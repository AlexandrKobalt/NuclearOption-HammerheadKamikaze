using HarmonyLib;

namespace HammerheadKamikaze.OperatorView.Feed.Patches
{
    /// <summary>Enter opens the chat by default; while an operator screen is up, the key belongs to the screen.</summary>
    [HarmonyPatch(typeof(MessageUI), "CheckChatBox")]
    internal static class ChatOpenPatch
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            return !FeedOverlay.IsCovering;
        }
    }
}
