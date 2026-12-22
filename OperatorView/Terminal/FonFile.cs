using System;
using System.IO;
using System.Text;

namespace HammerheadKamikaze.OperatorView.Terminal
{
    /// <summary>
    /// Reads the glyphs of an 8 x 12 Windows bitmap font (<c>.fon</c>: a 16-bit executable with FNT resources).
    /// A glyph is 12 bytes, one per row, the leftmost pixel in the highest bit.
    /// </summary>
    internal sealed class FonFile
    {
        private const int FontResource = 0x8008;

        private readonly byte[][] _glyphs = new byte[256][];

        private FonFile()
        {
        }

        public byte[] this[int code]
        {
            get { return code >= 0 && code < 256 ? _glyphs[code] : null; }
        }

        /// <summary>The first 8 x 12 font of the file; throws if there is none.</summary>
        public static FonFile Read(string path)
        {
            byte[] file = File.ReadAllBytes(path);
            int header = BitConverter.ToInt32(file, 0x3c);
            if (Encoding.ASCII.GetString(file, header, 2) != "NE")
            {
                throw new InvalidDataException("not a 16-bit font file");
            }

            int at = header + BitConverter.ToUInt16(file, header + 0x24);
            int shift = BitConverter.ToUInt16(file, at);
            at += 2;
            while (BitConverter.ToUInt16(file, at) != 0)
            {
                int type = BitConverter.ToUInt16(file, at);
                int count = BitConverter.ToUInt16(file, at + 2);
                at += 8;
                for (int i = 0; i < count; i++, at += 12)
                {
                    int font = BitConverter.ToUInt16(file, at) << shift;
                    if (type == FontResource && BitConverter.ToUInt16(file, font + 88) == PixelCanvas.GlyphHeight)
                    {
                        FonFile result = ReadFont(file, font);
                        if (result != null)
                        {
                            return result;
                        }
                    }
                }
            }

            throw new InvalidDataException("no 8 x 12 font in the file");
        }

        private static FonFile ReadFont(byte[] file, int font)
        {
            bool wide = BitConverter.ToUInt16(file, font) >= 0x300;
            int table = font + (wide ? 148 : 118);
            int entry = wide ? 6 : 4;
            int first = file[font + 95], last = file[font + 96];

            var result = new FonFile();
            for (int code = first; code <= last; code++)
            {
                int at = table + (code - first) * entry;
                if (BitConverter.ToUInt16(file, at) != PixelCanvas.GlyphWidth)
                {
                    return null;
                }

                int bits = font + (wide ? BitConverter.ToInt32(file, at + 2) : BitConverter.ToUInt16(file, at + 2));
                var glyph = new byte[PixelCanvas.GlyphHeight];
                Array.Copy(file, bits, glyph, 0, glyph.Length);
                result._glyphs[code] = glyph;
            }

            return result;
        }
    }
}
