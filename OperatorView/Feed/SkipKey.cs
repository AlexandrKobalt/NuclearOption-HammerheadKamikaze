using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>The key that skips the intro and closes the sortie report (<see cref="ModConfig.IntroSkipKey"/>, Enter).</summary>
    internal static class SkipKey
    {
        public static string Label
        {
            get
            {
                KeyCode key = ModConfig.IntroSkipKey.Value.MainKey;
                return key == KeyCode.Return ? "ENTER" : key.ToString().ToUpperInvariant();
            }
        }

        /// <summary>
        /// Unlike <c>KeyboardShortcut.IsDown</c> this ignores other keys being held: the pilot is often holding
        /// throttle or stick keys while pressing it.
        /// </summary>
        public static bool Pressed()
        {
            KeyCode key = ModConfig.IntroSkipKey.Value.MainKey;
            if (key == KeyCode.None)
            {
                return false;
            }

            foreach (KeyCode modifier in ModConfig.IntroSkipKey.Value.Modifiers)
            {
                if (!Input.GetKey(modifier))
                {
                    return false;
                }
            }

            return Input.GetKeyDown(key) || (key == KeyCode.Return && Input.GetKeyDown(KeyCode.KeypadEnter));
        }
    }
}
