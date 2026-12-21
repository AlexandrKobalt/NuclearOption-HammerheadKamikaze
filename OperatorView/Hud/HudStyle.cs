using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>Colours and sizes of the operator HUD: thin lines and small monospaced text, like a real sensor-feed overlay.</summary>
    internal static class HudStyle
    {
        public static readonly Color Ink = new Color(0.78f, 1f, 0.82f, 0.95f);
        public static readonly Color Faint = new Color(0.78f, 1f, 0.82f, 0.5f);

        // Rich-text colour tags for labels, warnings and alerts.
        public const string Dim = "<color=#8fb596>";
        public const string WarnTag = "<color=#ffb030>";
        public const string AlertTag = "<color=#ff4040>";

        public const float LineWidth = 2f;
        public const float FontSize = 22f;
    }
}
