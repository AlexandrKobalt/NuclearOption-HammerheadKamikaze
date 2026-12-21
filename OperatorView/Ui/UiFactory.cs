using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HammerheadKamikaze.OperatorView.Ui
{
    /// <summary>
    /// Building blocks for UI made in code (the mod has no prefabs or asset bundles). Nothing here takes
    /// raycasts: the operator view is display-only and must never steal clicks from the game's own UI.
    /// </summary>
    internal static class UiFactory
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            return obj.AddComponent<RectTransform>();
        }

        public static Image Image(string name, Transform parent, Color color)
        {
            Image image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static RawImage RawImage(string name, Transform parent, Color color)
        {
            RawImage image = Rect(name, parent).gameObject.AddComponent<RawImage>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A graphic covering its whole parent.</summary>
        public static T Fullscreen<T>(string name, Transform parent) where T : Graphic
        {
            T graphic = Rect(name, parent).gameObject.AddComponent<T>();
            graphic.raycastTarget = false;
            Stretch(graphic.rectTransform);
            return graphic;
        }

        /// <summary>
        /// Text in the HUD theme font (<see cref="FeedStyle.Font"/>). <paramref name="singleLine"/> turns off wrapping,
        /// so a line wider than its box overflows instead of breaking.
        /// </summary>
        public static TextMeshProUGUI Text(Transform parent, TextAlignmentOptions alignment, float size, Color color, bool singleLine = true)
        {
            TextMeshProUGUI text = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = FeedStyle.Font;
            if (font != null)
            {
                text.font = font;
            }

            text.alignment = alignment;
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            text.richText = true;
            if (singleLine)
            {
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Overflow;
            }

            text.text = string.Empty;
            return text;
        }

        /// <summary>A layer covering its parent that can be faded as a whole.</summary>
        public static CanvasGroup Group(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent);
            Stretch(rect);
            CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        public static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>A full-width horizontal band from <paramref name="y"/> to <paramref name="y"/> + <paramref name="height"/>, in screen fractions.</summary>
        public static void SetBand(Image bar, float y, float height, Color color)
        {
            RectTransform rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0f, y);
            rt.anchorMax = new Vector2(1f, y + height);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            bar.color = color;
        }
    }
}
