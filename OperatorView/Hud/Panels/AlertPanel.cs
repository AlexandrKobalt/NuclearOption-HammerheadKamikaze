using System.Globalization;
using HammerheadKamikaze.OperatorView.Telemetry;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud.Panels
{
    /// <summary>
    /// Warnings above the bottom panels, each in its own box, stacked upwards: bingo fuel, time to ground,
    /// missile warning, interference cause.
    /// </summary>
    internal sealed class AlertPanel : HudPanel
    {
        private const float BoxHeight = 37f;
        private const float Spacing = 42f;
        /// <summary>Centre of the lowest box, in concept coordinates.</summary>
        private const float LowestY = 850f;

        private sealed class Box
        {
            public RectTransform Root;
            public Image[] Edges;
            public HudText Text;
        }

        private readonly FeedTelemetry _telemetry;
        private readonly FeedInterference _interference;
        private readonly Box[] _boxes = new Box[4];
        private int _count;

        public AlertPanel(Transform parent, FeedTelemetry telemetry, FeedInterference interference)
        {
            _telemetry = telemetry;
            _interference = interference;

            for (int i = 0; i < _boxes.Length; i++)
            {
                _boxes[i] = BuildBox(parent);
            }
        }

        /// <summary>Alerts are added from the lowest one up.</summary>
        public override void Refresh()
        {
            _count = 0;
            FeedTelemetry t = _telemetry;

            if (t.Bingo && Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f)
            {
                Show("BINGO FUEL - RETURN TO RELAY", HudStyle.Warn);
            }

            if (t.TimeToGround > 0f && t.TimeToGround < 15f)
            {
                Show("TTG " + t.TimeToGround.ToString("0.0", CultureInfo.InvariantCulture) + " s", t.TimeToGround < 5f ? HudStyle.Alert : HudStyle.Warn);
            }

            if (t.IncomingMissile)
            {
                Show("MISSILE WARNING", HudStyle.Alert);
            }

            if (_interference.IsStrong)
            {
                Show("SIGNAL INTERFERENCE: " + FeedInterference.Label(_interference.Dominant), HudStyle.Alert);
            }

            for (int i = _count; i < _boxes.Length; i++)
            {
                _boxes[i].Root.gameObject.SetActive(false);
            }
        }

        private void Show(string message, Color color)
        {
            Box box = _boxes[_count++];
            box.Root.gameObject.SetActive(true);
            box.Text.Set(message);
            box.Text.Color = color;
            box.Root.sizeDelta = new Vector2(box.Text.Width + 34f, BoxHeight);
            box.Root.anchoredPosition = HudDraw.Point(HudBand.Bottom, 960f, LowestY - (_count - 1) * Spacing);
            foreach (Image edge in box.Edges)
            {
                edge.color = color;
            }
        }

        private static Box BuildBox(Transform parent)
        {
            Box box = new Box { Root = UiFactory.Rect("Alert", parent) };
            UiFactory.Place(box.Root, HudDraw.Anchor(HudBand.Bottom), HudDraw.Anchor(HudBand.Bottom), Vector2.zero, new Vector2(0f, BoxHeight));

            Image fill = UiFactory.Image("Fill", box.Root, new Color(0f, 0f, 0f, 0.6f));
            UiFactory.Stretch(fill.rectTransform);

            box.Edges = new Image[4];
            for (int i = 0; i < box.Edges.Length; i++)
            {
                box.Edges[i] = UiFactory.Image("Edge", box.Root, HudStyle.Alert);
            }

            const float t = 1.5f;
            UiFactory.Place(box.Edges[0].rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, t), new Vector2(0.5f, 1f));
            UiFactory.Place(box.Edges[1].rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, t), new Vector2(0.5f, 0f));
            UiFactory.Place(box.Edges[2].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(t, 0f), new Vector2(0f, 0.5f));
            UiFactory.Place(box.Edges[3].rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(t, 0f), new Vector2(1f, 0.5f));

            box.Text = new HudText(box.Root, Vector2.zero, 26f, TextAlignmentOptions.Midline, HudStyle.Alert, true);
            box.Root.gameObject.SetActive(false);
            return box;
        }
    }
}
