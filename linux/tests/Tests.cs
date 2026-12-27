// The same checks as on Windows, by the Linux program's own code.
using System;
using System.Collections.Generic;
using System.IO;

namespace PixelWeather
{
    static class Program
    {
        public static string Single = "";
        public static void Log(Exception e) { Console.WriteLine(e); }

        /// <summary>The letters against tests/out/letters.bin, which Windows wrote.</summary>
        static bool Letters(string file)
        {
            double ink = 0, off = 0, worst = 0; string worstAt = ""; int words = 0, sizes = 0;
            using (BinaryReader r = new BinaryReader(File.OpenRead(file)))
                while (r.BaseStream.Position < r.BaseStream.Length)
                {
                    string s = r.ReadString(); float size = r.ReadSingle(); int max = r.ReadInt32(), w = r.ReadInt32(), h = r.ReadInt32(), gw, gh;
                    byte[] want = r.ReadBytes(w * h), got = Lettering.Cover(s, size, max, 6, out gw, out gh);
                    words++;
                    if (gw != w || gh != h) { sizes++; if (sizes < 6) Console.WriteLine("  \"" + s + "\" at " + size + ", at most " + max + ": " + gw + " by " + gh + ", Windows " + w + " by " + h); continue; }
                    double i = 0, d = 0;
                    for (int k = 0; k < want.Length; k++) { i += want[k]; d += Math.Abs(want[k] - got[k]); }
                    ink += i; off += d;
                    if (d / i > worst) { worst = d / i; worstAt = "\"" + s + "\" at " + size + ", at most " + max; }
                    if (Environment.GetEnvironmentVariable("ALL") != null && d / i > 0.04) Console.WriteLine("  " + (d / i).ToString("P1") + " \"" + s + "\" at " + size + " max " + max);
                }
            Console.WriteLine("Letters (" + Path.GetFileName(file) + "): " + words + " drawn, " + sizes + " of another size, ink off by " + (off / ink).ToString("P2") + ", at worst " + worst.ToString("P1") + " for " + worstAt);
            return sizes == 0 && off / ink < 0.03;
        }
        /// <summary>Large letters, and those of the system's fonts, are there at all: this FreeType draws them.</summary>
        static bool Large()
        {
            string missing = "";
            foreach (string s in new string[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "\u00b0", ":", "\u0416" })
            {
                int w, h;
                Lettering.Cover("a", 15, 400, 6, out w, out h); // small words come before, as on the card
                if (Array.TrueForAll(Lettering.Cover(s, 92, 400, 6, out w, out h), delegate(byte b) { return b == 0; })) missing += " " + s;
            }
            Console.WriteLine("Large letters: " + (missing == "" ? "all drawn" : "not drawn:" + missing));
            return missing == "";
        }
        static int Main(string[] args)
        {
            string what = args.Length > 0 ? args[0] : "";
            bool ok = true;
            if (what == "" || what == "golden") ok &= Golden.Main() == 0;
            if (what == "" || what == "facts") ok &= FactsTest.Main() == 0;
            if (what == "" || what == "terminal") ok &= TerminalTest.Main(new string[0]) == 0;
            if (what == "" || what == "large") ok &= Large();
            if (what == "" || what == "letters") { ok &= Letters("tests/out/letters.bin"); ok &= Letters("tests/out/sizes.bin"); }
            if (what == "" || what == "cards") ok &= Cards.Compare();
            Console.WriteLine(ok ? "PASS" : "FAIL");
            return ok ? 0 : 1;
        }
    }
}
