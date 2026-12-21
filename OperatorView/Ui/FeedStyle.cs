using System;
using System.Linq;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Ui
{
    /// <summary>
    /// Text style of the operator feed taken from the game's own active HUD theme (the same font the vanilla HUD uses),
    /// plus a monospace width measured from that font instead of a guessed value.
    /// </summary>
    internal static class FeedStyle
    {
        /// <summary>Layout units of the operator layer: 1920x1080 reference, width/height match 0.5.</summary>
        public static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        public const float MatchWidthOrHeight = 0.5f;

        /// <summary>
        /// Screen pixels per layout unit, the same value a <c>CanvasScaler</c> in ScaleWithScreenSize mode would give
        /// for <see cref="ReferenceResolution"/>; valid whether the layer is a root canvas or nested in the game HUD.
        /// </summary>
        public static float PixelsPerUnit()
        {
            float logWidth = Mathf.Log(Mathf.Max(Screen.width, 1) / ReferenceResolution.x, 2f);
            float logHeight = Mathf.Log(Mathf.Max(Screen.height, 1) / ReferenceResolution.y, 2f);
            return Mathf.Max(Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, MatchWidthOrHeight)), 0.0001f);
        }

        private static TMP_FontAsset _font;
        private static string _mono;
        private static bool _monoResolved;

        public static TMP_FontAsset Font
        {
            get
            {
                if (_font == null)
                {
                    _font = ResolveThemeFont() ?? TMP_Settings.defaultFontAsset ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
                    _monoResolved = false;
                    if (_font == null)
                    {
                        Plugin.Log.LogWarning("Operator feed: no TMP font asset found; text may not render.");
                    }
                }

                return _font;
            }
        }

        /// <summary>Wraps text in a monospace tag sized to the widest glyph of the font (leaves it proportional if unmeasurable).</summary>
        public static string Mono(string text)
        {
            if (!_monoResolved)
            {
                _monoResolved = true;
                _mono = MeasureMono(Font);
            }

            return _mono == null ? text : "<mspace=" + _mono + ">" + text + "</mspace>";
        }

        private static TMP_FontAsset ResolveThemeFont()
        {
            try
            {
                Theme hud = ThemeManager.Active != null ? ThemeManager.Active.HudTheme : null;
                if (hud == null || hud.TextStyles == null)
                {
                    return null;
                }

                foreach (Theme.TextStyleItem item in hud.TextStyles)
                {
                    if (item?.Style != null && item.Style.Font != null)
                    {
                        return item.Style.Font;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Operator feed: could not read the HUD theme font: {ex.Message}");
            }

            return null;
        }

        private static string MeasureMono(TMP_FontAsset font)
        {
            if (font == null || font.faceInfo.pointSize <= 0f)
            {
                return null;
            }

            float widest = 0f;
            foreach (char c in "MW0%")
            {
                font.HasCharacter(c, false, true);
                if (font.characterLookupTable.TryGetValue(c, out TMP_Character character) && character.glyph != null)
                {
                    widest = Mathf.Max(widest, character.glyph.metrics.horizontalAdvance);
                }
            }

            if (widest <= 0f)
            {
                return null;
            }

            // A little air on top of the widest glyph so neighbouring letters never touch.
            float em = widest / font.faceInfo.pointSize * 1.06f;
            return em.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) + "em";
        }
    }
}
