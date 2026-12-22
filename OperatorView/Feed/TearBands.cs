using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Feed
{
    /// <summary>A picture breaking up: random horizontal bands of it, shifted sideways, drawn over it.</summary>
    internal sealed class TearBands
    {
        private const int Count = 9;

        private readonly RawImage[] _bands = new RawImage[Count];

        /// <param name="parent">The rectangle the whole picture is shown in.</param>
        public TearBands(Transform parent)
        {
            for (int i = 0; i < Count; i++)
            {
                _bands[i] = UiFactory.RawImage("Band", parent, Color.white);
                _bands[i].enabled = false;
            }
        }

        /// <param name="flipped">The texture is stored upside down.</param>
        public void Show(Texture texture, bool flipped, float strength, float time)
        {
            var random = new System.Random(Mathf.FloorToInt(time * 18f) + 3);
            foreach (RawImage band in _bands)
            {
                float height = 0.008f + (float)random.NextDouble() * 0.055f;
                float bottom = (float)random.NextDouble() * (1f - height);
                float shift = ((float)random.NextDouble() - 0.5f) * 0.14f * strength;

                band.enabled = texture != null;
                band.texture = texture;
                band.uvRect = flipped ? new Rect(0f, 1f - bottom, 1f, -height) : new Rect(0f, bottom, 1f, height);
                RectTransform rect = band.rectTransform;
                rect.anchorMin = new Vector2(shift, bottom);
                rect.anchorMax = new Vector2(1f + shift, bottom + height);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
        }

        public void Hide()
        {
            foreach (RawImage band in _bands)
            {
                band.enabled = false;
            }
        }
    }
}
