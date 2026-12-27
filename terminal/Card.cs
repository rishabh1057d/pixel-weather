// Puts the scene's cells into a terminal: a few of them in each character, and the words as real text.
// How the inks are chosen follows Presenter.cs, see NOTICE.md for the original.
using System;
using System.Text;

namespace PixelWeather
{
    /// <summary>One character of the terminal. A colour of -1 is the terminal's own.</summary>
    struct Glyph
    {
        public char C; public int F, B;
        public Glyph(char c, int f, int b) { C = c; F = f; B = b; }
        public bool Same(Glyph o) { return C == o.C && B == o.B && (F == o.F || C == ' '); }
    }

    /// <summary>All characters of the terminal, and what has to be sent to change them.</summary>
    sealed class Sheet
    {
        public readonly int W, H;
        public readonly Glyph[] Cells;
        public Sheet(int w, int h) { W = w; H = h; Cells = new Glyph[w * h]; Clear(); }
        public void Clear() { for (int i = 0; i < Cells.Length; i++) Cells[i] = new Glyph(' ', -1, -1); }
        public void Text(int x, int y, string s, int f, int b)
        {
            if (y < 0 || y >= H) return;
            for (int i = 0; i < s.Length; i++) if (x + i >= 0 && x + i < W) Cells[y * W + x + i] = new Glyph(s[i], f, b);
        }

        static int Level(int v) { return v < 48 ? 0 : v < 115 ? 1 : (v - 35) / 40; }
        /// <summary>The nearest of the 256 colours that older terminals have.</summary>
        public static int Nearest(int c)
        {
            int r = c >> 16 & 255, g = c >> 8 & 255, b = c & 255, lr = Level(r), lg = Level(g), lb = Level(b);
            int[] steps = { 0, 95, 135, 175, 215, 255 };
            int grey = M.Clamp(((r + g + b) / 3 - 3) / 10, 0, 23), v = 8 + grey * 10;
            int cube = Far(r, g, b, steps[lr], steps[lg], steps[lb]);
            return Far(r, g, b, v, v, v) < cube ? 232 + grey : 16 + 36 * lr + 6 * lg + lb;
        }
        static int Far(int r, int g, int b, int x, int y, int z) { return (r - x) * (r - x) + (g - y) * (g - y) + (b - z) * (b - z); }
        static void Colour(StringBuilder o, int c, bool back, bool full)
        {
            o.Append("\x1b[").Append(back ? '4' : '3');
            if (c < 0) o.Append('9');
            else if (full) o.Append("8;2;").Append(c >> 16 & 255).Append(';').Append(c >> 8 & 255).Append(';').Append(c & 255);
            else o.Append("8;5;").Append(Nearest(c));
            o.Append('m');
        }
        /// <summary>What turns `before` into this one. Without a `before`, everything.</summary>
        public string Changes(Sheet before, bool full)
        {
            StringBuilder o = new StringBuilder();
            int f = -2, b = -2;
            for (int y = 0; y < H; y++)
            {
                int at = -1; // where the cursor stands in this row
                for (int x = 0; x < W; x++)
                {
                    Glyph g = Cells[y * W + x];
                    if (before != null && g.Same(before.Cells[y * W + x])) continue;
                    if (at != x) o.Append("\x1b[").Append(y + 1).Append(';').Append(x + 1).Append('H');
                    Ink(o, g, ref f, ref b, full);
                    at = x + 1;
                }
            }
            if (o.Length > 0) o.Append("\x1b[0m");
            return o.ToString();
        }
        /// <summary>The same as plain lines, to be left standing among other output.</summary>
        public string Lines(bool full)
        {
            StringBuilder o = new StringBuilder();
            for (int y = 0; y < H; y++)
            {
                int f = -2, b = -2;
                for (int x = 0; x < W; x++) Ink(o, Cells[y * W + x], ref f, ref b, full);
                o.Append("\x1b[0m").Append(Environment.NewLine);
            }
            return o.ToString();
        }
        static void Ink(StringBuilder o, Glyph g, ref int f, ref int b, bool full)
        {
            if (g.B != b) { Colour(o, g.B, true, full); b = g.B; }
            if (g.F != f && g.C != ' ') { Colour(o, g.F, false, full); f = g.F; }
            o.Append(g.C);
        }
    }

    /// <summary>What the words on the card say.</summary>
    sealed class Sayings { public string Name, Line, Hour, Range, Date, ShortDate, Fact; public double HourCell; public bool Clock24, Dot, Wide; }

    sealed class Card
    {
        const int K = Scene.K, CW = Scene.CW, CH = Scene.CH;
        /// <summary>Below this the words no longer fit. At the most, a character is as wide as one cell of the original.</summary>
        public const int LEAST = 38, MOST = CW / K;

        public readonly int W, H;
        readonly bool fine;
        readonly int pw, ph, perX;
        readonly int[] fromX, fromY; readonly float[][] partX, partY;
        readonly int[] cells = new int[CW * CH];
        readonly float[] rows, dots;
        readonly bool[] outside;

        public static int HeightFor(int w) { return M.Round(w * (double)CH / CW / 2); }
        /// <summary>The widest card for a terminal of that size, or 0 when there is no room.</summary>
        public static int Fit(int w, int h)
        {
            int n = Math.Min(w, MOST);
            while (n >= LEAST && HeightFor(n) > h) n--;
            return n < LEAST ? 0 : n;
        }

        /// <summary>`fine`: four dots to a character instead of two, where the font has the signs for it.</summary>
        public Card(int w, bool fine)
        {
            W = w; H = HeightFor(w); this.fine = fine;
            perX = fine ? 2 : 1; pw = W * perX; ph = H * 2;
            Shares(pw, CW, out fromX, out partX);
            Shares(ph, CH, out fromY, out partY);
            rows = new float[pw * CH * 3]; dots = new float[pw * ph * 3];
            outside = new bool[pw * ph];
            // Round corners, as on the desktop.
            double r = W * 0.058, sx = W / (double)pw, sy = W * (double)CH / CW / ph;
            for (int y = 0; y < ph; y++)
                for (int x = 0; x < pw; x++)
                {
                    double dx = r - (Math.Min(x, pw - 1 - x) + 0.5) * sx, dy = r - (Math.Min(y, ph - 1 - y) + 0.5) * sy;
                    outside[y * pw + x] = dx > 0 && dy > 0 && M.Hypot(dx, dy) > r;
                }
        }
        /// <summary>For every dot: the first cell it lies on, and how much of the dot each cell from there takes.</summary>
        static void Shares(int n, int of, out int[] from, out float[][] part)
        {
            from = new int[n]; part = new float[n][];
            double step = of / (double)n;
            for (int i = 0; i < n; i++)
            {
                double a = i * step, b = a + step;
                int first = (int)Math.Floor(a + 1e-9), end = Math.Min(of, (int)Math.Ceiling(b - 1e-9));
                from[i] = first; part[i] = new float[end - first];
                for (int c = first; c < end; c++) part[i][c - first] = (float)((Math.Min(b, c + 1) - Math.Max(a, c)) / step);
            }
        }

        static int Pack(int[] c) { return c[0] << 16 | c[1] << 8 | c[2]; }
        static int Blend(int a, int b, double t)
        {
            int o = 0;
            for (int s = 16; s >= 0; s -= 8) o |= M.Round(M.Lerp(a >> s & 255, b >> s & 255, t)) << s;
            return o;
        }
        /// <summary>The scene's inks. The front of new ones rolls out from the light.</summary>
        void Colour(byte[] idx, Palette P, double solar, bool invert)
        {
            Body light = Light.LightAt(solar);
            double lx = light.X * K, ly = light.Y * K, reach = P.Wave * 1.4;
            int[] a = new int[4], b = new int[4];
            for (int k = 0; k < 4; k++) { a[k] = Pack(P.A[invert ? 3 - k : k]); b[k] = Pack(P.B[invert ? 3 - k : k]); }
            bool whole = P.Wave <= 0 || P.Wave >= 1;
            for (int y = 0, i = 0; y < CH; y++)
                for (int x = 0; x < CW; x++, i++)
                {
                    bool now = P.Wave >= 1;
                    if (!whole)
                    {
                        double dx = x - lx, dy = (y - ly) * 1.1;
                        now = reach - Math.Sqrt(dx * dx + dy * dy) / (170 * K) > M.Screen(x >> 1, y >> 1) * 0.4;
                    }
                    cells[i] = (now ? b : a)[idx[i]];
                }
        }
        void Shrink()
        {
            for (int y = 0; y < CH; y++)
                for (int x = 0; x < pw; x++)
                {
                    float r = 0, g = 0, b = 0; float[] part = partX[x];
                    for (int k = 0, i = y * CW + fromX[x]; k < part.Length; k++, i++)
                    {
                        int c = cells[i];
                        r += part[k] * (c >> 16 & 255); g += part[k] * (c >> 8 & 255); b += part[k] * (c & 255);
                    }
                    int o = (y * pw + x) * 3;
                    rows[o] = r; rows[o + 1] = g; rows[o + 2] = b;
                }
            for (int y = 0; y < ph; y++)
                for (int x = 0, o = y * pw * 3; x < pw * 3; x++, o++)
                {
                    float v = 0; float[] part = partY[y];
                    for (int k = 0, i = fromY[y] * pw * 3 + x; k < part.Length; k++, i += pw * 3) v += part[k] * rows[i];
                    dots[o] = v;
                }
        }

        // Which dots a sign fills: 1 top left, 2 top right, 4 bottom left, 8 bottom right.
        const string SIGNS = " \u2598\u259d\u2580\u2596\u258c\u259e\u259b\u2597\u259a\u2590\u259c\u2584\u2599\u259f\u2588";
        /// <summary>The colour in the middle of some of a character's dots, and how far they lie from it.</summary>
        int Middle(int cx, int cy, int mask, ref double off)
        {
            double r = 0, g = 0, b = 0, q = 0; int n = 0;
            for (int d = 0; d < 4; d++)
            {
                if ((mask >> d & 1) == 0) continue;
                int i = ((cy * 2 + (d >> 1)) * pw + cx * perX + (fine ? d & 1 : 0)) * 3;
                double x = dots[i], y = dots[i + 1], z = dots[i + 2];
                r += x; g += y; b += z; q += x * x + y * y + z * z; n++;
            }
            if (n == 0) return -1;
            off += q - (r * r + g * g + b * b) / n;
            return M.Round(r / n) << 16 | M.Round(g / n) << 8 | M.Round(b / n);
        }
        Glyph Sign(int cx, int cy)
        {
            double off = 0;
            int bare = 0;
            for (int d = 0; d < 4; d++) if (outside[(cy * 2 + (d >> 1)) * pw + cx * perX + (fine ? d & 1 : 0)]) bare |= 1 << d;
            if (bare == 15) return new Glyph(' ', -1, -1);
            if (bare != 0) return new Glyph(SIGNS[15 - bare], Middle(cx, cy, 15 - bare, ref off), -1);
            int best = 0, f = 0, b = 0; double least = double.MaxValue;
            // Every way to part the dots in two; the one that loses the least is taken.
            for (int mask = 0; mask < 8; mask++)
            {
                if (!fine && mask != 0 && mask != 3) continue;
                off = 0;
                int x = Middle(cx, cy, mask, ref off), y = Middle(cx, cy, 15 - mask, ref off);
                if (off < least - 0.5) { least = off; best = mask; f = x; b = y; }
            }
            return new Glyph(SIGNS[best], f < 0 ? b : f, b);
        }

        /// <summary>Draws the card onto the sheet with its corner at (left, top).</summary>
        public void Draw(Sheet to, int left, int top, byte[] idx, Palette P, double solar, bool invert, Sayings say)
        {
            Colour(idx, P, solar, invert);
            Shrink();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++) to.Cells[(top + y) * to.W + left + x] = Sign(x, y);
            int[] ink = new int[4];
            for (int k = 0; k < 4; k++) ink[k] = Pack(P.Mix[invert ? 3 - k : k]);
            // Words on the sky stand on a little of a darker ink, which is hardly seen until a cloud passes.
            int under = ink[P.Tone[0] < 0.5 ? 0 : 1];
            int edge = Math.Max(2, M.Round(W * 0.0704)), right = W - edge, high = Math.Max(1, M.Round(H * 0.06));
            int room = (int)(W * (say.Wide ? 0.86 : 0.36));
            Write(to, left, top, edge, high, Cut(say.Name, room), ink[3], under);
            Write(to, left, top, edge, high + 1, Cut(say.Line, room), ink[3], under);
            Write(to, left, top, right - Length(say.Range), (int)Math.Ceiling(H * 40.0 / 142), say.Range, ink[3], ink[0]);
            if (say.Dot) Write(to, left, top, W - 3, 1, "\u2022", ink[3], under);
            // Under the picture: the date to the left, what matters now to the right.
            int ground = (int)Math.Ceiling(H * 108.0 / 142);
            string date = say.Date;
            if (Length(date) + Length(say.Fact) + 2 > right - edge) date = say.ShortDate ?? date;
            Write(to, left, top, edge, ground, date, ink[3], -1);
            Write(to, left, top, right - Length(say.Fact), ground, say.Fact, ink[3], -1);
            if (say.Hour != null)
                Write(to, left, top, M.Clamp(M.Round(say.HourCell * W / CW - say.Hour.Length / 2.0), 1, W - 1 - say.Hour.Length), ground, say.Hour, ink[3], -1);
            for (int i = 0; i < 4; i++)
            {
                string t = i == 0 && !say.Clock24 ? "12 am" : Day.HourLabel(i * 6, say.Clock24);
                double at = Overlay.HourToCell(i * 6) * W / CW;
                Write(to, left, top, i == 0 ? edge : M.Round(at - t.Length / 2.0), H - 1, t, ink[2], -1);
            }
        }
        static int Length(string s) { return s == null ? 0 : s.Length; }
        /// <summary>As much of it as there is room for.</summary>
        public static string Cut(string s, int max)
        {
            return s == null || s.Length <= max ? s : s.Substring(0, Math.Max(0, max - 1)).TrimEnd() + "\u2026";
        }
        void Write(Sheet to, int left, int top, int x, int y, string s, int f, int under)
        {
            if (string.IsNullOrEmpty(s) || y < 0 || y >= H) return;
            for (int i = 0; i < s.Length; i++)
            {
                if (x + i < 0 || x + i >= W) continue;
                double off = 0;
                int b = Middle(x + i, y, 15, ref off);
                if (under >= 0) b = Blend(b, under, 0.6);
                to.Cells[(top + y) * to.W + left + x + i] = new Glyph(s[i], f, b);
            }
        }
    }
}
