// Draws the terminal's card as PNG files to look at, and checks that what is sent to the terminal gives that picture.
using System;
using System.IO;
#if !LINUX
using System.Drawing;
using System.Drawing.Imaging;
#endif

namespace PixelWeather
{
    static class TerminalTest
    {
        static int bad;
        static void Check(bool ok, string what) { if (!ok) { bad++; Console.WriteLine("FAIL " + what); } }

        /// <summary>Just enough of a terminal: moves, colours and letters.</summary>
        static void Play(string s, Sheet on)
        {
            int x = 0, y = 0, f = -1, b = -1;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\x1b') { on.Cells[y * on.W + x++] = new Glyph(s[i], f, b); continue; }
                int from = i += 2;
                while (!char.IsLetter(s[i])) i++;
                string[] p = s.Substring(from, i - from).Split(';');
                if (s[i] == 'H') { y = int.Parse(p[0]) - 1; x = int.Parse(p[1]) - 1; }
                else if (p[0] == "0") f = b = -1;
                else
                {
                    int c = p.Length < 5 ? -1 : int.Parse(p[2]) << 16 | int.Parse(p[3]) << 8 | int.Parse(p[4]);
                    if (p[0][0] == '3') f = c; else b = c;
                }
            }
        }
#if LINUX
        static void Save(Sheet s, string file) { }
#else
        const string SIGNS = " \u2598\u259d\u2580\u2596\u258c\u259e\u259b\u2597\u259a\u2590\u259c\u2584\u2599\u259f\u2588";
        static void Save(Sheet s, string file)
        {
            const int CW = 10, CH = 20; // a character
            using (Bitmap o = new Bitmap(s.W * CW, s.H * CH, PixelFormat.Format24bppRgb))
            using (Font font = new Font("Consolas", 13, GraphicsUnit.Pixel))
            using (Graphics g = Graphics.FromImage(o))
            {
                g.Clear(Color.FromArgb(12, 12, 12));
                for (int i = 0; i < s.Cells.Length; i++)
                {
                    Glyph c = s.Cells[i]; int x = i % s.W * CW, y = i / s.W * CH, sign = SIGNS.IndexOf(c.C);
                    if (c.B >= 0) using (Brush q = new SolidBrush(Color.FromArgb(c.B >> 16 & 255, c.B >> 8 & 255, c.B & 255))) g.FillRectangle(q, x, y, CW, CH);
                    if (c.F < 0) continue;
                    using (Brush q = new SolidBrush(Color.FromArgb(c.F >> 16 & 255, c.F >> 8 & 255, c.F & 255)))
                        if (sign < 0) g.DrawString(c.C.ToString(), font, q, x - 2, y + 1);
                        else for (int d = 0; d < 4; d++) if ((sign >> d & 1) != 0) g.FillRectangle(q, x + (d & 1) * CW / 2, y + (d >> 1) * CH / 2, CW / 2, CH / 2);
                }
                Directory.CreateDirectory("tests/out");
                o.Save("tests/out/terminal-" + file + ".png", ImageFormat.Png);
            }
        }

#endif
        static Day MakeDay(Sky c, double lo, double hi)
        {
            HourEntry[] e = new HourEntry[25];
            for (int i = 0; i < 25; i++) e[i] = new HourEntry(lo + (hi - lo) * (0.5 - 0.5 * Math.Cos((i - 4) / 24.0 * 2 * Math.PI)), c, -1);
            return new Day(e, 6.2, 18.4, false);
        }
        static readonly Scene scene = new Scene();
        static Sheet Shot(string name, Sky sky, double lo, double hi, double h, int w, bool fine, bool time, double t)
        {
            Day d = MakeDay(sky, lo, hi); Palette P = d.PaletteAt(h);
            int hh = (int)h, mm = (int)((h - hh) * 60);
            scene.Moon = 125; scene.MoonX = (time ? 108 : 128) / 2.0;
            scene.Render(d, P, h, t, t, 0, false, time ? Overlay.TimeLeft(hh, false) : Overlay.TempLeft);
            if (time) Overlay.Time(scene.Idx, hh, mm, false); else Overlay.Temperature(scene.Idx, M.Round(d.Temp(h)));
            Overlay.Strip(scene.Idx, d, h, 0, 1e9, false);
            Sayings s = new Sayings();
            s.Name = name; s.Line = d.ConditionLabel(h, false); s.HourCell = Overlay.HourToCell(h); s.Dot = true;
            s.Range = (time ? (hh < 12 ? "am  " : "pm  ") + M.Round(d.Temp(h)) + "\u00b0  " : "") + "\u2191" + M.Round(hi) + "\u00b0 \u2193" + M.Round(lo) + "\u00b0";
            s.ShortDate = "Thu 24 Dec"; s.Date = s.ShortDate + (time ? "" : ", " + Day.TimeLabel(h, false)); s.Fact = "Storm till midnight";
            Card c = new Card(w, fine);
            Sheet o = new Sheet(c.W, c.H);
            c.Draw(o, 0, 0, scene.Idx, P, d.Solar(h), false, s);
            string all = "";
            for (int i = 0; i < o.Cells.Length; i++) all += o.Cells[i].C;
            string at = name + " at " + w;
            Check(all.Contains(s.Fact) && all.Contains(s.ShortDate) && all.Contains(s.Range), at + ": words are missing");
            foreach (string label in new string[] { "12 am", "6 am", "Noon", "6 pm" }) Check(all.Contains(label), at + ": no " + label);
            for (int y = 0; y < o.H; y++) for (int x = 3; x < o.W - 3; x++) Check(o.Cells[y * o.W + x].B >= 0 || y == 0 || y == o.H - 1, at + ": a hole at " + x + ", " + y);
            return o;
        }
        static void Same(Sheet want, Sheet got, string what)
        {
            bool ok = true;
            for (int i = 0; i < want.Cells.Length; i++) ok &= want.Cells[i].Same(got.Cells[i]);
            Check(ok, what);
        }
        public static int Main(string[] args)
        {
            bool save = args.Length > 0 && args[0] == "png";
            foreach (int w in new int[] { Card.LEAST, 46, 58, 80, Card.MOST })
                foreach (bool fine in new bool[] { true, false })
                {
                    Sheet a = Shot("Jaipur", Sky.PartlyCloudy, 14, 27, 18, w, fine, false, 5), b = Shot("Jaipur", Sky.PartlyCloudy, 14, 27, 18, w, fine, false, 6), seen = new Sheet(a.W, a.H);
                    Play(a.Changes(null, true), seen); Same(a, seen, "the first picture at " + w);
                    string change = b.Changes(a, true);
                    Play(change, seen); Same(b, seen, "the second picture at " + w);
                    Check(change.Length < b.Changes(null, true).Length / 2, "a step sends too much at " + w);
                    Check(b.Changes(b, true).Length == 0, "nothing new, and yet something is sent");
                    if (save) Save(a, "size-" + w + (fine ? "" : "-half"));
                }
            foreach (int w in new int[] { 38, 46, 80 })
            {
                Sheet[] s = { Shot("Chennai", Sky.Clear, 25, 30, 4.1, w, true, false, 5), Shot("Thiruvananthapuram", Sky.PartlyCloudy, 25, 30, 15.6, w, true, true, 5), Shot("Troms\u00f8", Sky.Snow, -14, -3, 10.5, w, true, false, 5),
                    Shot("Bergen", Sky.Rain, 8, 14, 15.2, w, true, false, 5), Shot("New Delhi", Sky.Clear, 11, 24, 22.3, w, true, true, 5), Shot("Glen Orrin", Sky.Clear, 90, 104, 12.7, w, true, false, 5) };
                if (save) for (int i = 0; i < s.Length; i++) Save(s[i], new string[] { "night", "clock-day", "snow", "rain", "clock-night", "hot" }[i] + "-" + w);
            }
            Check(Card.HeightFor(Card.Fit(80, 24)) == 24 && Card.Fit(30, 24) == 0 && Card.Fit(500, 200) == Card.MOST, "the size for a terminal");
            for (int w = Card.LEAST; w <= Card.MOST; w++) Check(Card.HeightFor(w) >= Card.HeightFor(Card.LEAST), "heights");
            Check(Sheet.Nearest(0xff0000) == 196 && Sheet.Nearest(0) == 16 && Sheet.Nearest(0x808080) == 244, "the 256 colours");
            Console.WriteLine(bad == 0 ? "PASS" : bad + " FAILED");
            return bad == 0 ? 0 : 1;
        }
    }
}
