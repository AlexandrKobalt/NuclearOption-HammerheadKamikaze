using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>
    /// The 8 x 12 font of the station screens. Latin text comes from the DOS font every Windows has; it is read where
    /// it is, not shipped. Any other character (names in other alphabets), and everything where that file is missing
    /// (e.g. under Proton), is drawn small with a system font.
    /// </summary>
    internal static class PixelFont
    {
        private const string FontFile = "vgaoem.fon";
        private const int SystemSize = 11;
        private const int Baseline = 9;

        private static readonly string[] SystemFonts = { "Consolas", "DejaVu Sans Mono", "Liberation Mono", "Courier New" };
        private static readonly byte[] Blank = new byte[PixelCanvas.GlyphHeight];
        private static readonly Dictionary<char, byte[]> Glyphs = new Dictionary<char, byte[]>();

        private static bool _loaded;
        private static FonFile _dos;
        private static Font _system;

        public static byte[] Glyph(char character)
        {
            if (!Glyphs.TryGetValue(character, out byte[] glyph))
            {
                glyph = Find(character);
                Glyphs[character] = glyph;
            }

            return glyph;
        }

        private static byte[] Find(char character)
        {
            if (character == ' ')
            {
                return Blank;
            }

            if (!_loaded)
            {
                _loaded = true;
                try
                {
                    _dos = FonFile.Read(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), FontFile));
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogWarning($"Station font: '{FontFile}' is not available, using a system font: {ex.Message}");
                }
            }

            int code = character > ' ' && character < 127 ? character
                : character == '↑' ? 24
                : character == '↓' ? 25
                : character == '°' ? 248
                : -1;
            byte[] glyph = _dos?[code];
            if (glyph != null)
            {
                return glyph;
            }

            try
            {
                return Rasterize(character);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Station font: could not draw U+{(int)character:X4}: {ex.Message}");
                return Blank;
            }
        }

        private static byte[] Rasterize(char character)
        {
            if (_system == null)
            {
                _system = Font.CreateDynamicFontFromOSFont(SystemFonts, SystemSize);
                _system.hideFlags = HideFlags.HideAndDontSave;
            }

            _system.RequestCharactersInTexture(character.ToString(), SystemSize);
            if (!_system.GetCharacterInfo(character, out CharacterInfo info, SystemSize) || info.glyphWidth <= 0)
            {
                return Blank;
            }

            // The font atlas stays on the GPU, so it is copied out through a render texture.
            Texture atlas = _system.material.mainTexture;
            RenderTexture target = RenderTexture.GetTemporary(atlas.width, atlas.height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Texture2D copy = null;
            try
            {
                Graphics.Blit(atlas, target);
                RenderTexture.active = target;
                copy = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0f, 0f, atlas.width, atlas.height), 0, 0);
                copy.Apply();

                var glyph = new byte[PixelCanvas.GlyphHeight];
                int left = Mathf.Max(0, (PixelCanvas.GlyphWidth - info.glyphWidth) / 2);
                for (int y = 0; y < info.glyphHeight; y++)
                {
                    int row = Baseline - info.maxY + y;
                    if (row < 0 || row >= glyph.Length)
                    {
                        continue;
                    }

                    for (int x = 0; x < info.glyphWidth && left + x < PixelCanvas.GlyphWidth; x++)
                    {
                        // The glyph may lie rotated in the atlas; the corners tell how.
                        Vector2 uv = info.uvTopLeft + (info.uvTopRight - info.uvTopLeft) * ((x + 0.5f) / info.glyphWidth)
                            + (info.uvBottomLeft - info.uvTopLeft) * ((y + 0.5f) / info.glyphHeight);
                        if (copy.GetPixel(Mathf.FloorToInt(uv.x * copy.width), Mathf.FloorToInt(uv.y * copy.height)).a > 0.45f)
                        {
                            glyph[row] |= (byte)(0x80 >> (left + x));
                        }
                    }
                }

                return glyph;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                if (copy != null)
                {
                    UnityEngine.Object.Destroy(copy);
                }
            }
        }
    }
}
