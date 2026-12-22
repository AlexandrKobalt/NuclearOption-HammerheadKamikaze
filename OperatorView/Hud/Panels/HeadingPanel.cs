using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>The compass scale at the top with the current heading boxed under it.</summary>
    internal sealed class HeadingPanel : HudPanel
    {
        private readonly Aircraft _aircraft;
        private readonly HudTape _scale;
        private readonly HudText _value;

        public HeadingPanel(Transform parent, Aircraft aircraft)
        {
            _aircraft = aircraft;
            _scale = HudTape.Horizontal(parent, 28f, 300f, 8f, 15f, 5f, ScaleLabel);

            // Caret pointing up at the middle of the scale.
            for (int side = -1; side <= 1; side += 2)
            {
                RectTransform leg = HudDraw.Bar(HudDraw.Node("Caret", parent, HudBand.Top, 960f + side * 4f, 47f), Vector2.zero, new Vector2(HudStyle.LineWidth, 31f), HudStyle.Ink);
                leg.localEulerAngles = new Vector3(0f, 0f, side * 14.9f);
            }

            HudDraw.Frame(parent, HudBand.Top, 914f, 64f, 92f, 32f, HudStyle.Ink);
            _value = new HudText(parent, HudBand.Top, 960f, 89f, 24f, TextAlignmentOptions.Midline, HudStyle.Ink, true);
        }

        public override void Update()
        {
            _scale.Update(_aircraft.transform.eulerAngles.y);
        }

        public override void Refresh()
        {
            _value.Set((Mathf.RoundToInt(Mathf.Repeat(_aircraft.transform.eulerAngles.y, 360f)) % 360).ToString("000") + "°");
        }

        private static string ScaleLabel(float degrees)
        {
            int wrapped = Mathf.RoundToInt(Mathf.Repeat(degrees, 360f)) % 360;
            switch (wrapped)
            {
                case 0: return "N";
                case 90: return "E";
                case 180: return "S";
                case 270: return "W";
                default: return wrapped.ToString("000");
            }
        }
    }
}
