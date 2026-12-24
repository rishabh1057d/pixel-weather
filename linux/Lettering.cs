// Words drawn as Windows draws them, with FreeType. src/Lettering.cs is its twin.
//
// Windows prints small letters on a grid four times as fine as the screen, hinted up and down only and
// at a whole size, and counts the points in each pixel. Large ones are filled as outlines, not hinted.
// tests/Letters.cs writes how Windows does it; linux/tests compares.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PixelWeather
{
    static unsafe class Lettering
    {
        const string FT = "libfreetype.so.6", FC = "libfontconfig.so.1";
        [DllImport(FT)] static extern int FT_Init_FreeType(out IntPtr lib);
        [DllImport(FT)] static extern int FT_New_Memory_Face(IntPtr lib, byte* data, nint n, nint index, out byte* face);
        [DllImport(FT)] static extern int FT_New_Face(IntPtr lib, string path, nint index, out byte* face);
        [DllImport(FT)] static extern int FT_Done_Face(byte* face);
        [DllImport(FT)] static extern int FT_Set_Char_Size(byte* face, nint w, nint h, uint dx, uint dy);
        [DllImport(FT)] static extern int FT_Set_Pixel_Sizes(byte* face, uint w, uint h);
        [DllImport(FT)] static extern uint FT_Get_Char_Index(byte* face, ulong c);
        [DllImport(FT)] static extern int FT_Load_Glyph(byte* face, uint glyph, int flags);
        [DllImport(FT)] static extern int FT_Render_Glyph(byte* slot, int mode);
        [DllImport(FC)] static extern IntPtr FcPatternCreate();
        [DllImport(FC)] static extern IntPtr FcCharSetCreate();
        [DllImport(FC)] static extern int FcCharSetAddChar(IntPtr set, uint c);
        [DllImport(FC)] static extern int FcPatternAddCharSet(IntPtr p, string what, IntPtr set);
        [DllImport(FC)] static extern int FcPatternAddString(IntPtr p, string what, string value);
        [DllImport(FC)] static extern int FcPatternAddBool(IntPtr p, string what, int value);
        [DllImport(FC)] static extern int FcConfigSubstitute(IntPtr config, IntPtr p, int kind);
        [DllImport(FC)] static extern void FcDefaultSubstitute(IntPtr p);
        [DllImport(FC)] static extern IntPtr FcFontMatch(IntPtr config, IntPtr p, out int result);
        [DllImport(FC)] static extern int FcPatternGetString(IntPtr p, string what, int n, out IntPtr value);
        [DllImport(FC)] static extern int FcPatternGetInteger(IntPtr p, string what, int n, out int value);
        [DllImport(FC)] static extern void FcPatternDestroy(IntPtr p);
        [DllImport(FC)] static extern void FcCharSetDestroy(IntPtr p);

        // Where things are in FreeType's structures, which have been so for twenty years.
        static short Units(byte* face) { return *(short*)(face + 136); }
        static byte* Slot(byte* face) { return *(byte**)(face + 152); }
        static int Points(byte* slot) { return *(ushort*)(slot + 202); }
        static nint* Point(byte* slot) { return *(nint**)(slot + 208); }

        const int NO_SCALE = 1, NO_HINTING = 2, NO_BITMAP = 8, MONO = 2;
        static readonly IntPtr lib = Library();
        static readonly byte* own = LoadFont();
        /// <summary>What Windows makes of 0 to 16 points in a pixel.</summary>
        static readonly byte[] Grey = { 0, 12, 25, 38, 51, 64, 78, 92, 107, 122, 139, 156, 174, 195, 218, 255, 255 };
        static IntPtr Library() { IntPtr l; if (FT_Init_FreeType(out l) != 0) throw new IOException("FreeType did not start"); return l; }
        static byte* LoadFont()
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("font.ttf"))
            {
                int n = (int)s.Length;
                // FreeType reads from this memory for as long as the program runs.
                byte* p = (byte*)NativeMemory.Alloc((nuint)n);
                s.ReadExactly(new Span<byte>(p, n));
                // The font asks what draws it, and gives strokes whole pixels for an answer like Windows'.
                // Here it is told so (in this memory only): three times "3, 0" becomes "3, 100".
                for (int i = 0; i < n - 5; i++) if (p[i] == 0xb9 && p[i + 1] == 0 && p[i + 2] == 3 && p[i + 3] == 0 && p[i + 4] == 0) p[i + 4] = 100;
                // And not to round its scale, for the hair's breadth below.
                int tables = p[4] << 8 | p[5];
                for (int t = 0; t < tables; t++)
                {
                    byte* e = p + 12 + t * 16;
                    if (e[0] == 'h' && e[1] == 'e' && e[2] == 'a' && e[3] == 'd') p[(e[8] << 24 | e[9] << 16 | e[10] << 8 | e[11]) + 17] &= 0xf7;
                }
                font = p;
                byte* face;
                if (FT_New_Memory_Face(lib, p, n, 0, out face) != 0) throw new IOException("The font could not be read");
                return face;
            }
        }
        /// <summary>One of the system's fonts that has these letters.</summary>
        static byte* Other(string text)
        {
            IntPtr p = FcPatternCreate(), set = FcCharSetCreate(), found = IntPtr.Zero;
            byte* face = null;
            try
            {
                foreach (System.Text.Rune r in text.EnumerateRunes()) FcCharSetAddChar(set, (uint)r.Value);
                FcPatternAddCharSet(p, "charset", set);
                FcPatternAddString(p, "family", "sans-serif");
                FcPatternAddBool(p, "outline", 1);
                FcConfigSubstitute(IntPtr.Zero, p, 0);
                FcDefaultSubstitute(p);
                int result, index = 0; IntPtr path;
                found = FcFontMatch(IntPtr.Zero, p, out result);
                if (found == IntPtr.Zero || FcPatternGetString(found, "file", 0, out path) != 0) return null;
                FcPatternGetInteger(found, "index", 0, out index);
                return FT_New_Face(lib, Marshal.PtrToStringUTF8(path), index, out face) == 0 ? face : null;
            }
            finally
            {
                if (found != IntPtr.Zero) FcPatternDestroy(found);
                FcCharSetDestroy(set);
                FcPatternDestroy(p);
            }
        }

        static double Advance(byte* face, uint glyph, float size)
        {
            FT_Load_Glyph(face, glyph, NO_SCALE);
            return *(nint*)(Slot(face) + 128) * (double)size / Units(face);
        }
        static double Width(byte* face, string text, float size, bool kerned)
        {
            double w = 0; uint before = 0;
            foreach (System.Text.Rune r in text.EnumerateRunes())
            {
                uint g = FT_Get_Char_Index(face, (ulong)r.Value);
                w += Advance(face, g, size);
                if (kerned && face == own) w += Kern(before, g) * size / Units(face);
                before = g;
            }
            return w;
        }

        /// <summary>How much of every pixel the words cover, with `pad` pixels around them, and cut short past `max`.</summary>
        public static byte[] Cover(string text, float size, int max, int pad, out int wide, out int tall)
        {
            // The card's font has Latin letters only. Other scripts get the system's.
            byte* face = own;
            foreach (char ch in text) if (ch > 0x24f && ch != 0x2026 && ch != 0x2019 && ch != 0x2191 && ch != 0x2193) { face = Other(text); break; }
            if (face == null) face = own;
            try
            {
                double units = Units(face), ascent, height;
                if (face == own) { ascent = 1.02; height = 1.34; }
                else { ascent = *(short*)(face + 138) / units; height = *(short*)(face + 142) / units; }
                double full = Width(face, text, size, false);
                int w = Math.Min(max, (int)Math.Ceiling(full) + 1), h = (int)Math.Ceiling((float)(height * size));
                wide = w + 2 * pad; tall = h + 2 * pad;
                bool cut = full > w;
                if (cut)
                {
                    int n = text.Length;
                    while (n > 0 && Width(face, text.Substring(0, n) + "\u2026", size, true) > w) n--;
                    if (n > 0 && char.IsHighSurrogate(text[n - 1])) n--;
                    text = text.Substring(0, n).TrimEnd() + "\u2026";
                }
                byte[] cover = new byte[wide * tall];
                bool large = size > 53.5f || face != own;
                double baseline = pad + ascent * size, pen = pad;
                int across = large ? 8 : 4;
                // FreeType 2.14.2 and newer do not draw what is over ten times the size they were told.
                if (large) FT_Set_Pixel_Sizes(face, (uint)Math.Ceiling(size * across), (uint)Math.Ceiling(size * 4));
                int[] count = new int[cover.Length];
                uint before = 0;
                foreach (System.Text.Rune r in text.EnumerateRunes())
                {
                    uint glyph = FT_Get_Char_Index(face, (ulong)r.Value);
                    double step = Advance(face, glyph, size);
                    if ((large || cut) && face == own) pen += Kern(before, glyph) * size / units;
                    before = glyph;
                    byte* slot = Slot(face);
                    int points = Points(slot), left, line;
                    nint* p = Point(slot);
                    if (large)
                    {
                        double x = pen * 8 + 4.5, y = baseline * 4 + 3;
                        left = M.Floor(x); line = M.Floor(y);
                        for (int i = 0; i < points; i++)
                        {
                            p[i * 2] = (nint)Math.Round(p[i * 2] * size * 512 / units + (x - left) * 64);
                            p[i * 2 + 1] = (nint)Math.Round(p[i * 2 + 1] * size * 256 / units - 16);
                        }
                        *(uint*)(slot + 144) = 0x6f75746c; // it is still an outline
                    }
                    else
                    {
                        // As wide as designed, as high as the font's own hints make it at the nearest whole size.
                        double whole = Math.Ceiling(size - 0.5);
                        double[] x = new double[points];
                        for (int i = 0; i < points; i++) x[i] = p[i * 2];
                        FT_Set_Char_Size(face, (nint)whole * 64 + 1, (nint)whole * 64 + 1, 72, 72);
                        FT_Load_Glyph(face, glyph, NO_BITMAP);
                        slot = Slot(face); p = Point(slot);
                        for (int i = 0; i < points && i < Points(slot); i++) { p[i * 2] = (nint)Math.Round(x[i] * whole * 256 / units); p[i * 2 + 1] *= 4; }
                        left = M.Floor(pen * 4 + 0.5);
                        line = cut ? M.Round(baseline * 4) : (int)Math.Ceiling(baseline - 0.5) * 4;
                    }
                    pen += step;
                    if (points == 0 || FT_Render_Glyph(slot, MONO) != 0) continue;
                    int rows = *(int*)(slot + 152), columns = *(int*)(slot + 156), pitch = *(int*)(slot + 160);
                    byte* bits = *(byte**)(slot + 168);
                    left += *(int*)(slot + 192); line -= *(int*)(slot + 196);
                    for (int y = 0; y < rows; y++)
                    {
                        int py = (y + line) >> 2;
                        if (py < 0 || py >= tall) continue;
                        for (int x = 0; x < columns; x++)
                        {
                            if ((bits[y * pitch + (x >> 3)] >> (7 - (x & 7)) & 1) == 0) continue;
                            int px = M.Floor((x + left) / (double)across);
                            if (px >= 0 && px < wide) count[py * wide + px]++;
                        }
                    }
                }
                for (int i = 0; i < cover.Length; i++) cover[i] = large ? (byte)Math.Min(255, count[i] * 8) : Grey[Math.Min(16, count[i])];
                return cover;
            }
            finally { if (face != own) FT_Done_Face(face); }
        }

        // ---- kerning, which Windows minds in large letters and in words that it cuts short ----
        static byte* font;
        static int U16(byte* p) { return p[0] << 8 | p[1]; }
        static int S16(byte* p) { return (short)(p[0] << 8 | p[1]); }
        static int Covered(byte* c, uint g)
        {
            int n = U16(c + 2);
            for (int i = 0; i < n; i++)
                if (U16(c) == 1) { if (U16(c + 4 + i * 2) == g) return i; }
                else if (g >= U16(c + 4 + i * 6) && g <= U16(c + 6 + i * 6)) return U16(c + 8 + i * 6) + (int)g - U16(c + 4 + i * 6);
            return -1;
        }
        static int ClassOf(byte* c, uint g)
        {
            if (U16(c) == 1) { int k = (int)g - U16(c + 2); return k >= 0 && k < U16(c + 4) ? U16(c + 6 + k * 2) : 0; }
            for (int i = 0; i < U16(c + 2); i++) if (g >= U16(c + 4 + i * 6) && g <= U16(c + 6 + i * 6)) return U16(c + 8 + i * 6);
            return 0;
        }
        /// <summary>What the font's own table of pairs (its GPOS) says of these two, in its units.</summary>
        static int Kern(uint a, uint b)
        {
            byte* table = null;
            for (int t = 0; t < U16(font + 4); t++) { byte* e = font + 12 + t * 16; if (e[0] == 'G' && e[1] == 'P' && e[2] == 'O' && e[3] == 'S') table = font + (U16(e + 8) << 16 | U16(e + 10)); }
            if (table == null || a == 0) return 0;
            byte* list = table + U16(table + 8); int sum = 0;
            for (int l = 0; l < U16(list); l++)
            {
                byte* look = list + U16(list + 2 + l * 2);
                for (int k = 0; k < U16(look + 4); k++)
                {
                    byte* s = look + U16(look + 6 + k * 2); int kind = U16(look);
                    if (kind == 9) { kind = U16(s + 2); s += U16(s + 4) << 16 | U16(s + 6); }
                    // Pairs that move the second letter by the first one's advance, which is all this font has.
                    if (kind != 2 || U16(s + 4) != 4 || U16(s + 6) != 0) continue;
                    int at = Covered(s + U16(s + 2), a);
                    if (at < 0) continue;
                    if (U16(s) == 1)
                    {
                        byte* set = s + U16(s + 10 + at * 2); bool hit = false;
                        for (int i = 0; i < U16(set) && !hit; i++) if (U16(set + 2 + i * 4) == b) { sum += S16(set + 4 + i * 4); hit = true; }
                        if (hit) break;
                    }
                    else { sum += S16(s + 16 + (ClassOf(s + U16(s + 8), a) * U16(s + 14) + ClassOf(s + U16(s + 10), b)) * 2); break; }
                }
            }
            return sum;
        }
    }
}
