using System.Collections.Generic;
using HammerheadKamikaze.Warhead;
using UnityEngine;

namespace HammerheadKamikaze.Content
{
    /// <summary>
    /// The warhead has no artwork: its icon is a white plate with the yield written on it ("2000" over "KG").
    /// The game tints weapon icons itself (SAFE / ARMED colours), so the sprite is white on transparent.
    /// The plate is drawn with a tiny built-in bitmap font, so no font asset and no image file is needed.
    /// The size is the most common vanilla weapon icon size, so the UI does not stretch it.
    /// </summary>
    internal static class WarheadIcons
    {
        private const int GlyphWidth = 5;
        private const int GlyphHeight = 7;
        private const int FallbackWidth = 128;
        private const int FallbackHeight = 64;

        private static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            { '0', new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" } },
            { '1', new[] { "00100", "01100", "00100", "00100", "00100", "00100", "01110" } },
            { '2', new[] { "01110", "10001", "00001", "00010", "00100", "01000", "11111" } },
            { '3', new[] { "11110", "00001", "00001", "01110", "00001", "00001", "11110" } },
            { '4', new[] { "00010", "00110", "01010", "10010", "11111", "00010", "00010" } },
            { '5', new[] { "11111", "10000", "11110", "00001", "00001", "10001", "01110" } },
            { '6', new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" } },
            { '7', new[] { "11111", "00001", "00010", "00100", "01000", "01000", "01000" } },
            { '8', new[] { "01110", "10001", "10001", "01110", "10001", "10001", "01110" } },
            { '9', new[] { "01110", "10001", "10001", "01111", "00001", "00010", "01100" } },
            { '.', new[] { "00000", "00000", "00000", "00000", "00000", "01100", "01100" } },
            { 'K', new[] { "10001", "10010", "10100", "11000", "10100", "10010", "10001" } },
            { 'G', new[] { "01110", "10001", "10000", "10111", "10001", "10001", "01111" } },
            { 'T', new[] { "11111", "00100", "00100", "00100", "00100", "00100", "00100" } },
            { 'C', new[] { "01110", "10001", "10000", "10000", "10000", "10001", "01110" } },
            { 'D', new[] { "11110", "10001", "10001", "10001", "10001", "10001", "11110" } },
            { 'E', new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" } },
            { 'M', new[] { "10001", "11011", "10101", "10101", "10001", "10001", "10001" } }
        };

        private const int DetonateKey = -1;

        private static readonly Dictionary<int, Sprite> Cache = new Dictionary<int, Sprite>();
        private static int _width = FallbackWidth;
        private static int _height = FallbackHeight;

        /// <summary>Takes the size of the most common vanilla weapon icon. Call before the first <see cref="Get"/>.</summary>
        public static void MatchVanillaSize(Encyclopedia encyclopedia)
        {
            if (encyclopedia?.weaponMounts == null)
            {
                return;
            }

            Dictionary<long, int> counts = new Dictionary<long, int>();
            long best = 0;
            int bestCount = 0;
            foreach (WeaponMount mount in encyclopedia.weaponMounts)
            {
                Sprite icon = mount != null && mount.info != null ? mount.info.weaponIcon : null;
                if (icon == null || icon.name.StartsWith("HK_"))
                {
                    continue;
                }

                long key = ((long)Mathf.RoundToInt(icon.rect.width) << 32) | (uint)Mathf.RoundToInt(icon.rect.height);
                counts.TryGetValue(key, out int count);
                counts[key] = ++count;
                if (count > bestCount)
                {
                    best = key;
                    bestCount = count;
                }
            }

            if (bestCount == 0)
            {
                return;
            }

            int width = (int)(best >> 32);
            int height = (int)(best & 0xFFFFFFFF);
            if (width < 16 || height < 16 || width > 1024 || height > 1024 || (width == _width && height == _height))
            {
                return;
            }

            _width = width;
            _height = height;
            Cache.Clear();
            Plugin.Log.LogInfo($"Warhead icons are drawn at {_width}x{_height}, the most common vanilla weapon icon size ({bestCount} icons).");
        }

        /// <summary>
        /// Gives every registered warhead its icon. Safe to call repeatedly; called again when the icon is first needed
        /// (a weapon is mounted, the loadout menu shows it), because the size reference may load after registration.
        /// </summary>
        public static void EnsureAssigned()
        {
            foreach (WarheadTier tier in WarheadTiers.All)
            {
                if (tier.Info != null)
                {
                    tier.Info.weaponIcon = Get(tier);
                }

                if (tier.DetonateInfo != null)
                {
                    tier.DetonateInfo.weaponIcon = GetDetonate();
                }
            }
        }

        /// <summary>Icon of the DETONATE selector entry, the same for every tier ("DET" over "CMD").</summary>
        private static Sprite GetDetonate()
        {
            if (!Cache.TryGetValue(DetonateKey, out Sprite sprite) || sprite == null)
            {
                sprite = Draw("DET", "CMD", "HK_Icon_Detonate");
                Cache[DetonateKey] = sprite;
            }

            return sprite;
        }

        /// <summary>Icon of one warhead tier: its yield as text on a plate ("400" over "KG", "1" over "KT").</summary>
        public static Sprite Get(WarheadTier tier)
        {
            if (!Cache.TryGetValue(tier.Index, out Sprite sprite) || sprite == null)
            {
                sprite = Draw(tier.YieldNumber, tier.YieldUnit.ToUpperInvariant(), "HK_Icon_" + tier.Index);
                Cache[tier.Index] = sprite;
            }

            return sprite;
        }

        /// <summary>
        /// The HUD panel stretches the icon over the whole panel and writes the weapon name over its bottom edge and
        /// the SAFE / ARMED text over its top-left corner. The plate therefore only takes the middle of the texture:
        /// the sides and the bottom quarter stay transparent.
        /// </summary>
        private static Sprite Draw(string number, string unit, string name)
        {
            int w = _width;
            int h = _height;
            int plateW = Mathf.RoundToInt(w * 0.40f);
            int plateH = Mathf.RoundToInt(h * 0.62f);
            Color32[] plate = DrawPlate(number, unit, plateW, plateH);

            Color32[] pixels = new Color32[w * h];
            int offsetX = (w - plateW) / 2;
            int offsetY = Mathf.RoundToInt(h * 0.28f); // rows count from the bottom, so this leaves the bottom 28% free
            for (int y = 0; y < plateH; y++)
            {
                for (int x = 0; x < plateW; x++)
                {
                    pixels[(offsetY + y) * w + offsetX + x] = plate[y * plateW + x];
                }
            }

            Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Color32[] DrawPlate(string number, string unit, int w, int h)
        {
            Color32[] pixels = new Color32[w * h];

            // Plate outline.
            int border = Mathf.Max(2, h / 24);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x < border || y < border || x >= w - border || y >= h - border)
                    {
                        pixels[y * w + x] = new Color32(255, 255, 255, 255);
                    }
                }
            }

            // Number on top, unit below. Cell sizes are whole pixels so the glyphs stay crisp.
            int inner = border * 3;
            int availableW = w - inner * 2;
            int numberCell = Mathf.Max(1, Mathf.Min(Mathf.FloorToInt(h * 0.46f / GlyphHeight), availableW / TextCells(number)));
            int unitCell = Mathf.Max(1, Mathf.Min(Mathf.FloorToInt(h * 0.26f / GlyphHeight), availableW / TextCells(unit)));
            int gap = Mathf.Max(2, h / 12);
            int total = GlyphHeight * numberCell + gap + GlyphHeight * unitCell;
            int top = h - (h - total) / 2; // y of the top edge of the number (Texture2D rows count from the bottom)

            DrawText(pixels, w, h, number, numberCell, top);
            DrawText(pixels, w, h, unit, unitCell, top - GlyphHeight * numberCell - gap);
            return pixels;
        }

        private static int TextCells(string text)
        {
            return Mathf.Max(1, text.Length * (GlyphWidth + 1) - 1);
        }

        private static void DrawText(Color32[] pixels, int w, int h, string text, int cell, int top)
        {
            int width = TextCells(text) * cell;
            int x0 = (w - width) / 2;
            Color32 white = new Color32(255, 255, 255, 255);

            for (int i = 0; i < text.Length; i++)
            {
                if (!Font.TryGetValue(text[i], out string[] rows))
                {
                    continue;
                }

                int glyphX = x0 + i * (GlyphWidth + 1) * cell;
                for (int row = 0; row < GlyphHeight; row++)
                {
                    for (int col = 0; col < GlyphWidth; col++)
                    {
                        if (rows[row][col] != '1')
                        {
                            continue;
                        }

                        for (int dy = 0; dy < cell; dy++)
                        {
                            for (int dx = 0; dx < cell; dx++)
                            {
                                int px = glyphX + col * cell + dx;
                                int py = top - (row + 1) * cell + dy;
                                if (px >= 0 && px < w && py >= 0 && py < h)
                                {
                                    pixels[py * w + px] = white;
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}
