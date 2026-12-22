using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// One line of HUD text with a dark edge: a slightly thicker, translucent black copy behind the coloured one. A copy works
    /// with whatever TextMeshPro shader the game's HUD font uses. Do not use colour tags: they would repaint the edge.
    /// </summary>
    internal sealed class HudText
    {
        private const float BoxWidth = 420f;

        private static Material _edgeMaterial;
        private static Material _edgeSource;

        private readonly RectTransform _root;
        private readonly TextMeshProUGUI _edge;
        private readonly TextMeshProUGUI _ink;
        private string _value = string.Empty;

        /// <summary>Text at a concept position: <paramref name="x"/> is the side named by <paramref name="alignment"/>, <paramref name="baseline"/> the text's base line.</summary>
        public HudText(Transform parent, HudBand band, float x, float baseline, float size, TextAlignmentOptions alignment, Color color, bool bold = false)
            : this(parent, HudDraw.Anchor(band), HudDraw.Point(band, x, baseline - size * 0.35f), size, alignment, color, bold)
        {
        }

        /// <summary>Text centred vertically on a position relative to <paramref name="parent"/>'s centre.</summary>
        public HudText(Transform parent, Vector2 position, float size, TextAlignmentOptions alignment, Color color, bool bold = false)
            : this(parent, new Vector2(0.5f, 0.5f), position, size, alignment, color, bold)
        {
        }

        private HudText(Transform parent, Vector2 anchor, Vector2 position, float size, TextAlignmentOptions alignment, Color color, bool bold)
        {
            float pivot = alignment == TextAlignmentOptions.MidlineLeft ? 0f : alignment == TextAlignmentOptions.MidlineRight ? 1f : 0.5f;

            _root = UiFactory.Rect("HudText", parent);
            UiFactory.Place(_root, anchor, anchor, position, new Vector2(BoxWidth, size * 1.5f), new Vector2(pivot, 0.5f));

            _edge = Create(size, alignment, bold);
            _edge.rectTransform.anchoredPosition = new Vector2(0.8f, -0.8f);
            Material material = EdgeMaterial(_edge);
            if (material != null)
            {
                _edge.fontSharedMaterial = material;
                _edge.UpdateMeshPadding();
            }

            _ink = Create(size, alignment, bold);
            Color = color;
        }

        public RectTransform Root
        {
            get { return _root; }
        }

        public Color Color
        {
            set
            {
                _ink.color = value;
                _edge.color = new Color(0f, 0f, 0f, value.a * 0.65f);
            }
        }

        /// <summary>Width the current text takes.</summary>
        public float Width
        {
            get { return _ink.preferredWidth; }
        }

        public bool Visible
        {
            set
            {
                if (_root.gameObject.activeSelf != value)
                {
                    _root.gameObject.SetActive(value);
                }
            }
        }

        public void Set(string value)
        {
            if (value == _value)
            {
                return;
            }

            _value = value;
            _edge.text = value;
            _ink.text = value;
        }

        private TextMeshProUGUI Create(float size, TextAlignmentOptions alignment, bool bold)
        {
            TextMeshProUGUI text = UiFactory.Text(_root, alignment, size, HudStyle.Ink);
            UiFactory.Stretch(text.rectTransform);
            if (bold)
            {
                text.fontStyle = FontStyles.Bold;
            }

            return text;
        }

        private static Material EdgeMaterial(TextMeshProUGUI text)
        {
            Material source = text.font != null ? text.font.material : null;
            if (source == null || !source.HasProperty(ShaderUtilities.ID_FaceDilate))
            {
                return null;
            }

            if (_edgeMaterial == null || _edgeSource != source)
            {
                _edgeSource = source;
                _edgeMaterial = new Material(source) { name = "HK_HudTextEdge", hideFlags = HideFlags.HideAndDontSave };
                _edgeMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0.12f);
            }

            return _edgeMaterial;
        }
    }
}
