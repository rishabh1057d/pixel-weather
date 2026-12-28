// Writes what the Windows widget draws, for compare.cpp. Reference.exe OUTPUT-FILE
using System; using System.IO;
namespace PixelWeather
{
    static class Reference
    {
        static void Main(string[] a)
        {
            Scene s = new Scene(); int n = 0;
            using (FileStream f = File.Create(a[0]))
                for (int c = 0; c < 8; c++)
                    for (int k = 0; k < 12; k++, n++)
                    {
                        HourEntry[] e = new HourEntry[25];
                        for (int i = 0; i < 25; i++) e[i] = new HourEntry(15 + (i * 7 + c) % 11, i % 5 == 4 ? Sky.Clear : (Sky)c, i % 3 == 0 ? 0.5 : -1);
                        Day d = new Day(e, 5.5 + c * 0.2, 17.5 + c * 0.3, false);
                        double h = k * 2 + 0.37, t = 3 + n * 0.75; Palette p = d.PaletteAt(h);
                        s.Moon = n * 41 % 360; s.South = c % 2 == 1; s.MoonX = 64; s.WordsEnd = 35;
                        s.Render(d, p, h, t, t, k == 5 ? 0.5 : 0, k == 5, 150);
                        Overlay.Strip(s.Idx, d, h, 0, 1e9, false);
                        f.Write(s.Idx, 0, s.Idx.Length);
                        foreach (int[][] set in new int[][][] { p.A, p.B, p.Mix }) for (int q = 0; q < 4; q++) for (int z = 0; z < 3; z++) f.WriteByte((byte)set[q][z]);
                    }
        }
    }
}
