using System;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>A scrolling scale: ticks and labels move past a fixed index.</summary>
    internal sealed class HudTape
    {
        private readonly bool _horizontal;
        private readonly float _length;
        private readonly float _pixelsPerUnit;
        private readonly float _major;
        private readonly float _minor;
        private readonly Image[] _ticks;
        private readonly TextMeshProUGUI[] _labels;
        private readonly int[] _labelValues;
        private readonly int _side;

        public RectTransform Root { get; }

        /// <param name="side">Vertical tape: +1 ticks on the right edge (labels to the left), -1 the opposite. Horizontal: ignored.</param>
        public HudTape(Transform parent, string name, bool horizontal, float length, float thickness, float pixelsPerUnit, float major, float minor, int side)
        {
            _horizontal = horizontal;
            _length = length;
            _pixelsPerUnit = pixelsPerUnit;
            _major = major;
            _minor = minor;
            _side = side;

            Root = UiFactory.Rect(name, parent);
            Root.anchorMin = Root.anchorMax = new Vector2(0.5f, 0.5f);
            Root.sizeDelta = horizontal ? new Vector2(length, thickness) : new Vector2(thickness, length);
            Root.gameObject.AddComponent<RectMask2D>();

            _ticks = new Image[Mathf.CeilToInt(length / pixelsPerUnit / minor) + 3];
            for (int i = 0; i < _ticks.Length; i++)
            {
                _ticks[i] = UiFactory.Image("Tick", Root, HudStyle.Ink);
                RectTransform rt = _ticks[i].rectTransform;
                if (horizontal)
                {
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                }
                else
                {
                    float edge = side > 0 ? 1f : 0f;
                    rt.anchorMin = rt.anchorMax = new Vector2(edge, 0.5f);
                    rt.pivot = new Vector2(edge, 0.5f);
                }
            }

            _labels = new TextMeshProUGUI[Mathf.CeilToInt(length / pixelsPerUnit / major) + 3];
            _labelValues = new int[_labels.Length];
            for (int i = 0; i < _labels.Length; i++)
            {
                _labels[i] = UiFactory.Text(Root, horizontal ? TextAlignmentOptions.Top : (side > 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Left), 20f, HudStyle.Ink);
                RectTransform rt = _labels[i].rectTransform;
                rt.sizeDelta = new Vector2(80f, 24f);
                if (horizontal)
                {
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                }
                else
                {
                    float edge = side > 0 ? 1f : 0f;
                    rt.anchorMin = rt.anchorMax = new Vector2(edge, 0.5f);
                    rt.pivot = new Vector2(edge, 0.5f);
                }

                _labelValues[i] = int.MinValue;
            }
        }

        public void Update(float value, Func<float, string> format)
        {
            float half = _length * 0.5f / _pixelsPerUnit;
            float first = Mathf.Ceil((value - half - _minor) / _minor) * _minor;
            int labelIndex = 0;

            for (int i = 0; i < _ticks.Length; i++)
            {
                float mark = first + i * _minor;
                float position = (mark - value) * _pixelsPerUnit;
                bool inside = Mathf.Abs(position) <= _length * 0.5f + 2f;
                bool major = Mathf.Abs(Mathf.Repeat(mark + _major * 0.5f, _major) - _major * 0.5f) < _minor * 0.01f;

                RectTransform rt = _ticks[i].rectTransform;
                if (!inside)
                {
                    rt.anchoredPosition = new Vector2(100000f, 0f);
                    continue;
                }

                float tickLength = major ? 16f : 8f;
                if (_horizontal)
                {
                    rt.anchoredPosition = new Vector2(position, 0f);
                    rt.sizeDelta = new Vector2(HudStyle.LineWidth, tickLength);
                }
                else
                {
                    rt.anchoredPosition = new Vector2(0f, position);
                    rt.sizeDelta = new Vector2(tickLength, HudStyle.LineWidth);
                }

                if (!major || labelIndex >= _labels.Length)
                {
                    continue;
                }

                TextMeshProUGUI label = _labels[labelIndex];
                label.rectTransform.anchoredPosition = _horizontal
                    ? new Vector2(position, -22f)
                    : new Vector2(_side > 0 ? -24f : 24f, position);

                int rounded = Mathf.RoundToInt(mark);
                if (_labelValues[labelIndex] != rounded)
                {
                    _labelValues[labelIndex] = rounded;
                    label.text = format(mark);
                }

                labelIndex++;
            }

            for (; labelIndex < _labels.Length; labelIndex++)
            {
                _labels[labelIndex].rectTransform.anchoredPosition = new Vector2(100000f, 0f);
            }
        }
    }
}
