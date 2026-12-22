using System;
using System.IO;
using HammerheadKamikaze.OperatorView.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>
    /// The font of the terminal screens: the system's Consolas, or the game's HUD font where Consolas is missing
    /// (e.g. under Proton).
    /// </summary>
    internal static class TerminalFont
    {
        private const string FontFile = "consolab.ttf";
        private const int SamplingSize = 60;
        private const int Padding = 6;
        private const int AtlasSize = 1024;
        private const string Preload = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~°";

        private static TMP_FontAsset _consolas;
        private static bool _unavailable;

        public static TMP_FontAsset Get()
        {
            if (_consolas == null && !_unavailable)
            {
                _consolas = TryCreate();
                _unavailable = _consolas == null;
                if (_unavailable)
                {
                    Plugin.Log.LogWarning("Terminal font: Consolas is not available, using the game's HUD font.");
                }
            }

            return _consolas != null ? _consolas : FeedStyle.Font;
        }

        private static TMP_FontAsset TryCreate()
        {
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), FontFile);
                if (!File.Exists(path))
                {
                    return null;
                }

                TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(path, 0, SamplingSize, Padding, GlyphRenderMode.SDFAA, AtlasSize, AtlasSize);
                if (font == null)
                {
                    return null;
                }

                // Built by the mod, so Unity must not unload it with a scene.
                font.hideFlags = HideFlags.HideAndDontSave;
                font.material.hideFlags = HideFlags.HideAndDontSave;
                font.TryAddCharacters(Preload);
                foreach (Texture2D atlas in font.atlasTextures)
                {
                    if (atlas != null)
                    {
                        atlas.hideFlags = HideFlags.HideAndDontSave;
                    }
                }

                return font;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Terminal font: could not build it from Consolas: {ex.Message}");
                return null;
            }
        }
    }
}
