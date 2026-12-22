using HammerheadKamikaze.OperatorView.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Hud
{
    /// <summary>
    /// Which screen edge an element keeps its distance to. Positions are written as in the HUD concept: pixels of a
    /// 1920x1080 picture, origin top left; horizontally everything stays relative to the screen centre.
    /// </summary>
    internal enum HudBand
    {
        Top,
        Middle,
        Bottom
    }

    /// <summary>Lines, frames and markers of the operator HUD, each with a dark edge.</summary>
    internal static class HudDraw
    {
        private static Texture2D _ring;
        private static Texture2D _disc;

        public static Vector2 Anchor(HudBand band)
        {
            return new Vector2(0.5f, band == HudBand.Top ? 1f : band == HudBand.Middle ? 0.5f : 0f);
        }

        public static Vector2 Point(HudBand band, float x, float y)
        {
            float height = band == HudBand.Top ? -y : band == HudBand.Middle ? 540f - y : 1080f - y;
            return new Vector2(x - 960f, height);
        }

        /// <summary>An empty point at a concept position, to hang moving or grouped elements on.</summary>
        public static RectTransform Node(string name, Transform parent, HudBand band, float x, float y)
        {
            RectTransform node = UiFactory.Rect(name, parent);
            UiFactory.Place(node, Anchor(band), Anchor(band), Point(band, x, y), Vector2.zero);
            return node;
        }

        /// <summary>A line centred on a position relative to <paramref name="parent"/>'s centre.</summary>
        public static RectTransform Bar(Transform parent, Vector2 position, Vector2 size, Color color)
        {
            float edge = HudStyle.EdgeWidth;
            Color edgeColor = HudStyle.Edge;
            edgeColor.a *= color.a;

            Image outline = UiFactory.Image("Bar", parent, edgeColor);
            RectTransform root = outline.rectTransform;
            UiFactory.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size + new Vector2(edge * 2f, edge * 2f));

            Image ink = UiFactory.Image("Ink", root, color);
            UiFactory.Stretch(ink.rectTransform);
            ink.rectTransform.offsetMin = new Vector2(edge, edge);
            ink.rectTransform.offsetMax = new Vector2(-edge, -edge);
            return root;
        }

        public static void SetBarSize(RectTransform bar, Vector2 size)
        {
            bar.sizeDelta = size + new Vector2(HudStyle.EdgeWidth * 2f, HudStyle.EdgeWidth * 2f);
        }

        public static void SetBarColor(RectTransform bar, Color color)
        {
            bar.GetChild(0).GetComponent<Image>().color = color;
        }

        /// <summary>A frame of four lines; <see cref="SetFrameColor"/> repaints it.</summary>
        public static RectTransform Frame(Transform parent, HudBand band, float x, float y, float width, float height, Color color)
        {
            RectTransform frame = Node("Frame", parent, band, x + width / 2f, y + height / 2f);
            float w = HudStyle.LineWidth;
            Bar(frame, new Vector2(0f, height / 2f), new Vector2(width + w, w), color);
            Bar(frame, new Vector2(0f, -height / 2f), new Vector2(width + w, w), color);
            Bar(frame, new Vector2(-width / 2f, 0f), new Vector2(w, height - w), color);
            Bar(frame, new Vector2(width / 2f, 0f), new Vector2(w, height - w), color);
            return frame;
        }

        /// <summary>A line between two positions relative to <paramref name="parent"/>'s centre.</summary>
        public static RectTransform Segment(Transform parent, Vector2 from, Vector2 to, Color color)
        {
            Vector2 along = to - from;
            RectTransform bar = Bar(parent, (from + to) / 2f, new Vector2(along.magnitude + HudStyle.LineWidth, HudStyle.LineWidth), color);
            bar.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            return bar;
        }

        /// <summary>
        /// The box of a tape's current value: pointed towards the scale. The point is at (<paramref name="x"/>,
        /// <paramref name="y"/>), the box opens to the right (<paramref name="direction"/> +1) or to the left (-1).
        /// </summary>
        public static void PointerBox(Transform parent, HudBand band, float x, float y, float width, float height, int direction, Color color)
        {
            RectTransform box = Node("PointerBox", parent, band, x, y);
            float shoulder = direction * 16f;
            float end = direction * width;
            float half = height / 2f;
            Segment(box, Vector2.zero, new Vector2(shoulder, half), color);
            Segment(box, new Vector2(shoulder, half), new Vector2(end, half), color);
            Segment(box, new Vector2(end, half), new Vector2(end, -half), color);
            Segment(box, new Vector2(end, -half), new Vector2(shoulder, -half), color);
            Segment(box, new Vector2(shoulder, -half), Vector2.zero, color);
        }

        public static void SetFrameColor(RectTransform frame, Color color)
        {
            for (int i = 0; i < frame.childCount; i++)
            {
                SetBarColor((RectTransform)frame.GetChild(i), color);
            }
        }

        /// <summary>A flat filled rectangle given by its top left corner.</summary>
        public static Image Fill(Transform parent, HudBand band, float x, float y, float width, float height, Color color)
        {
            Image image = UiFactory.Image("Fill", parent, color);
            UiFactory.Place(image.rectTransform, Anchor(band), Anchor(band), Point(band, x, y), new Vector2(width, height), new Vector2(0f, 1f));
            return image;
        }

        /// <summary>The ring of the flight-path marker.</summary>
        public static Texture2D Ring
        {
            get { return _ring != null ? _ring : (_ring = Circle("HK_HudRing", 11f, 1.6f)); }
        }

        /// <summary>The recording lamp.</summary>
        public static Texture2D Disc
        {
            get { return _disc != null ? _disc : (_disc = Circle("HK_HudDisc", 11f, 22f)); }
        }

        /// <summary>A white circle line with a black edge baked in (64 px for a 28-unit image), so tinting keeps the edge dark.</summary>
        private static Texture2D Circle(string name, float radius, float thickness)
        {
            const int size = 64;
            const float imageUnits = 28f;
            float scale = size / imageUnits;
            float half = thickness / 2f * scale;
            float middle = radius * scale;
            float edge = HudStyle.EdgeWidth * scale;
            bool filled = thickness / 2f >= radius;

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                    float off = filled ? distance - middle : Mathf.Abs(distance - middle) - half;
                    float white = Mathf.Clamp01(0.5f - off);
                    float alpha = Mathf.Max(white, Mathf.Clamp01(0.5f - (off - edge)) * HudStyle.Edge.a);
                    byte shade = (byte)(alpha > 0f ? white / alpha * 255f : 0f);
                    pixels[y * size + x] = new Color32(shade, shade, shade, (byte)(alpha * 255f));
                }
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
