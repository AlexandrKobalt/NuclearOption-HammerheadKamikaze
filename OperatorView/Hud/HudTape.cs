using System;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>A scrolling scale: ticks and labels move past a fixed index in the middle.</summary>
    internal sealed class HudTape
    {
        private const float MajorTick = 16f;
        private const float MinorTick = 8f;

        private readonly bool _horizontal;
        private readonly float _halfLength;
        private readonly float _pixelsPerUnit;
        private readonly float _major;
        private readonly float _minor;
        private readonly int _tickDirection;
        private readonly float _labelGap;
        private readonly float _lowest;
        private readonly Func<float, string> _format;
        private readonly RectTransform[] _ticks;
        private readonly HudText[] _labels;
        // The mark each label was written for.
        private readonly float[] _labelMarks;

        /// <summary>A vertical tape with its line at (<paramref name="x"/>, screen middle).</summary>
        /// <param name="tickDirection">+1: ticks point right, labels are on the left; -1: the opposite.</param>
        /// <param name="lowest">Marks below this value are not drawn.</param>
        public static HudTape Vertical(Transform parent, float x, float halfLength, float pixelsPerUnit, float major, float minor, int tickDirection, float lowest, Func<float, string> format)
        {
            // The labels next to the index give way to the box of the current value.
            return new HudTape(parent, HudBand.Middle, x, 540f, false, halfLength, pixelsPerUnit, major, minor, tickDirection, 40f, lowest, format);
        }

        /// <summary>A horizontal scale centred on the screen near the top edge, ticks standing on <paramref name="y"/> with labels under them.</summary>
        public static HudTape Horizontal(Transform parent, float y, float halfLength, float pixelsPerUnit, float major, float minor, Func<float, string> format)
        {
            return new HudTape(parent, HudBand.Top, 960f, y, true, halfLength, pixelsPerUnit, major, minor, 1, 40f, float.MinValue, format);
        }

        private HudTape(Transform parent, HudBand band, float x, float y, bool horizontal, float halfLength, float pixelsPerUnit, float major, float minor, int tickDirection, float labelGap, float lowest, Func<float, string> format)
        {
            _horizontal = horizontal;
            _halfLength = halfLength;
            _pixelsPerUnit = pixelsPerUnit;
            _major = major;
            _minor = minor;
            _tickDirection = tickDirection;
            _labelGap = labelGap;
            _lowest = lowest;
            _format = format;

            RectTransform root = HudDraw.Node("Tape", parent, band, x, y);
            if (!horizontal)
            {
                HudDraw.Bar(root, Vector2.zero, new Vector2(HudStyle.LineWidth, halfLength * 2f), HudStyle.Ink);
            }

            _ticks = new RectTransform[Mathf.CeilToInt(halfLength * 2f / pixelsPerUnit / minor) + 2];
            for (int i = 0; i < _ticks.Length; i++)
            {
                _ticks[i] = HudDraw.Bar(root, Vector2.zero, Vector2.one, HudStyle.Ink);
            }

            TextAlignmentOptions alignment = horizontal ? TextAlignmentOptions.Midline
                : tickDirection > 0 ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            _labels = new HudText[Mathf.CeilToInt(halfLength * 2f / pixelsPerUnit / major) + 2];
            _labelMarks = new float[_labels.Length];
            for (int i = 0; i < _labels.Length; i++)
            {
                _labelMarks[i] = float.NaN;
                _labels[i] = new HudText(root, Vector2.zero, horizontal ? 20f : HudStyle.LabelSize, alignment, HudStyle.Ink);
            }
        }

        public void Update(float value)
        {
            float half = _halfLength / _pixelsPerUnit;
            float first = Mathf.Ceil((value - half) / _minor) * _minor;
            int labelIndex = 0;

            for (int i = 0; i < _ticks.Length; i++)
            {
                float mark = first + i * _minor;
                float offset = (mark - value) * _pixelsPerUnit;
                bool inside = Mathf.Abs(offset) <= _halfLength && mark >= _lowest;
                if (_ticks[i].gameObject.activeSelf != inside)
                {
                    _ticks[i].gameObject.SetActive(inside);
                }

                if (!inside)
                {
                    continue;
                }

                bool major = Mathf.Abs(Mathf.Repeat(mark + _major * 0.5f, _major) - _major * 0.5f) < _minor * 0.01f;
                float length = major ? MajorTick : MinorTick;
                if (_horizontal)
                {
                    _ticks[i].anchoredPosition = new Vector2(offset, length / 2f);
                    HudDraw.SetBarSize(_ticks[i], new Vector2(HudStyle.LineWidth, length));
                }
                else
                {
                    _ticks[i].anchoredPosition = new Vector2(_tickDirection * length / 2f, offset);
                    HudDraw.SetBarSize(_ticks[i], new Vector2(length, HudStyle.LineWidth));
                }

                // The middle of the scale is taken by the current value.
                if (!major || Mathf.Abs(offset) < _labelGap || labelIndex >= _labels.Length)
                {
                    continue;
                }

                HudText label = _labels[labelIndex];
                label.Visible = true;
                label.Root.anchoredPosition = _horizontal ? new Vector2(offset, -17f) : new Vector2(-_tickDirection * 10f, offset);
                if (_labelMarks[labelIndex] != mark)
                {
                    _labelMarks[labelIndex] = mark;
                    label.Set(_format(mark));
                }

                labelIndex++;
            }

            for (; labelIndex < _labels.Length; labelIndex++)
            {
                _labels[labelIndex].Visible = false;
            }
        }
    }
}
