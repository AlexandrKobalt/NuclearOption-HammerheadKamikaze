using HammerheadKamikaze.Warhead;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>Bottom centre: the warhead and its SAFE / ARMED state. Absent on a drone without the mod's warhead.</summary>
    internal sealed class WarheadPanel : HudPanel
    {
        private readonly Aircraft _aircraft;
        private readonly GameObject _root;
        private readonly HudText _title;
        private readonly Image _fill;
        private readonly HudFrame _frame;
        private readonly HudText _state;
        private WarheadTier _tier;

        public WarheadPanel(Transform parent, Aircraft aircraft)
        {
            _aircraft = aircraft;

            RectTransform root = Ui.UiFactory.Rect("WarheadPanel", parent);
            Ui.UiFactory.Stretch(root);
            _root = root.gameObject;

            _title = new HudText(root, HudBand.Bottom, 960f, 926f, HudStyle.LabelSize, TextAlignmentOptions.Midline, HudStyle.Label);
            _fill = HudDraw.Fill(root, HudBand.Bottom, 850f, 940f, 220f, 62f, HudStyle.Alert);
            _frame = HudDraw.Frame(root, HudBand.Bottom, 850f, 940f, 220f, 62f, HudStyle.Ink);
            _state = new HudText(root, HudBand.Bottom, 960f, 984f, 40f, TextAlignmentOptions.Midline, HudStyle.Ink, true);
            _root.SetActive(false);
        }

        /// <summary>Every frame: the toggle must show at once.</summary>
        public override void Update()
        {
            bool present = KamikazeWarheadWeapon.TryGet(_aircraft, out KamikazeWarheadWeapon warhead) && !warhead.HasDetonated;
            if (_root.activeSelf != present)
            {
                _root.SetActive(present);
            }

            if (!present)
            {
                return;
            }

            bool armed = warhead.IsArmed;
            if (warhead.Tier != _tier)
            {
                _tier = warhead.Tier;
                _title.Set("WARHEAD " + _tier.YieldNumber + " " + _tier.YieldUnit);
            }

            _fill.enabled = armed;
            _state.Set(armed ? WarheadStatusDisplay.ArmedText : WarheadStatusDisplay.SafeText);
            _state.Color = armed ? Color.white : HudStyle.Ink;
            _frame.Color = armed ? HudStyle.Alert : HudStyle.Ink;
        }
    }
}
