using System;
using System.Linq;
using NuclearOption.UIStyleSystem;
using TMPro;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Ui
{
    /// <summary>
    /// Text style of the operator feed taken from the game's own active HUD theme (the same font the vanilla HUD uses).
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

        public static TMP_FontAsset Font
        {
            get
            {
                if (_font == null)
                {
                    _font = ResolveThemeFont() ?? TMP_Settings.defaultFontAsset ?? Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault();
                    if (_font == null)
                    {
                        Plugin.Log.LogWarning("Operator feed: no TMP font asset found; text may not render.");
                    }
                }

                return _font;
            }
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
    }
}
