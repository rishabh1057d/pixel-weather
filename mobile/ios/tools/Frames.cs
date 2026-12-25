// Draws the loop of the iPhone test: a clear night in Chennai, five seconds at eight pictures a second.
// Frames.exe OUTPUT-FOLDER
using System; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Runtime.InteropServices;
namespace PixelWeather
{
    static class Frames
    {
        const int RATE = 8, COUNT = 5 * RATE, BLEND = RATE + RATE / 2;
        static byte[] At(Scene s, Day d, double h, double t)
        {
            s.Render(d, d.PaletteAt(h), h, t, 0, 0, false, Overlay.TempLeft);
            Overlay.Strip(s.Idx, d, h, 0, 1e9, false);
            return (byte[])s.Idx.Clone();
        }
        static void Main(string[] a)
        {
            HourEntry[] e = new HourEntry[25];
            for (int i = 0; i < 25; i++) e[i] = new HourEntry(25 + 5 * (0.5 - 0.5 * Math.Cos((i - 4) / 24.0 * 2 * Math.PI)), Sky.Clear, -1);
            Day d = new Day(e, 6.47, 17.8, false); const double H = 22.4;
            Scene s = new Scene(); s.Moon = 180; s.MoonX = 64;
            int[][] ink = d.PaletteAt(H).Wave >= 1 ? d.PaletteAt(H).B : d.PaletteAt(H).A;
            byte[][] all = new byte[COUNT + BLEND][];
            for (int i = 0; i < all.Length; i++) all[i] = At(s, d, H, 100 + i / (double)RATE);
            // A scatter of cells changes over, a few with each picture, so that the end meets the start.
            Random r = new Random(5); double[] when = new double[Scene.CW * Scene.CH];
            for (int c = 0; c < when.Length; c++) when[c] = r.NextDouble();
            for (int i = 0; i < COUNT; i++)
            {
                byte[] f = (byte[])all[i].Clone();
                if (i < BLEND) for (int c = 0; c < f.Length; c++) if (when[c] >= i / (double)BLEND) f[c] = all[COUNT + i][c];
                using (Bitmap b = new Bitmap(Scene.CW, Scene.CH, PixelFormat.Format8bppIndexed))
                {
                    ColorPalette p = b.Palette;
                    for (int k = 0; k < p.Entries.Length; k++) p.Entries[k] = k < 4 ? Color.FromArgb(ink[k][0], ink[k][1], ink[k][2]) : Color.Black;
                    b.Palette = p;
                    BitmapData m = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, b.PixelFormat);
                    for (int y = 0; y < b.Height; y++) Marshal.Copy(f, y * Scene.CW, new IntPtr(m.Scan0.ToInt64() + y * m.Stride), Scene.CW);
                    b.UnlockBits(m);
                    b.Save(Path.Combine(a[0], "frame" + i.ToString("00") + ".png"), ImageFormat.Png);
                }
            }
        }
    }
}
