using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// Colours and sizes of the operator HUD: thin lines and small text with a faint dark edge, no backing plates. What sits
    /// in the middle of the view (reticle, ladder, flight-path marker) is the thinnest; bold is kept for the key values.
    /// Only warnings (the alert boxes and ARMED) are filled. Approved concept: <c>docs/assets/hud-concept/</c>.
    /// </summary>
    internal static class HudStyle
    {
        public static readonly Color Ink = new Color(0.835f, 1f, 0.863f, 1f);
        public static readonly Color Faint = new Color(0.835f, 1f, 0.863f, 0.65f);
        public static readonly Color Label = new Color(0.835f, 1f, 0.863f, 0.82f);
        /// <summary>Reticle and flight-path marker: see-through, so they do not hide what is being aimed at.</summary>
        public static readonly Color Sight = new Color(0.835f, 1f, 0.863f, 0.75f);
        public static readonly Color Warn = new Color(1f, 0.69f, 0.19f, 1f);
        public static readonly Color Alert = new Color(1f, 0.29f, 0.29f, 1f);

        /// <summary>The dark edge around lines and text that keeps them readable over snow and bright sky.</summary>
        public static readonly Color Edge = new Color(0f, 0f, 0f, 0.45f);

        public const float LineWidth = 1.5f;
        /// <summary>Lines in the middle of the view.</summary>
        public const float FineWidth = 1.2f;
        public const float EdgeWidth = 0.7f;

        public const float ValueSize = 24f;
        public const float LabelSize = 19f;
    }
}
