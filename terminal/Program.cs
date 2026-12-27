// Pixel Weather in a terminal: the same picture as on the desktop, in characters.
using System;
using System.IO;
using System.Reflection;

[assembly: AssemblyTitle("Pixel Weather for the terminal")]
[assembly: AssemblyProduct("Pixel Weather")]
[assembly: AssemblyVersion(PixelWeather.Update.VERSION + ".0")]

namespace PixelWeather
{
    static class Program
    {
        static string logPath;
        /// <summary>Notes a fault beside the settings, and never grows large. Nothing is written on the picture.</summary>
        public static void Log(Exception e)
        {
            try
            {
                if (logPath == null) return;
                if (File.Exists(logPath) && new FileInfo(logPath).Length > 50000) File.Delete(logPath);
                File.AppendAllText(logPath, DateTime.Now.ToString("s") + " " + e + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        const string HELP = "Pixel Weather " + Update.VERSION + " for the terminal\n\n"
            + "  --once           draw one picture and leave it standing\n"
            + "  --city NAME      take the first city of that name\n"
            + "  --size 80x24     draw for a terminal of that size\n"
            + "  --data FOLDER    keep the settings in another folder\n\n"
            + "Press ? while it runs for its keys.";

        /// <summary>
        /// Its settings are a folder beside the widget's, as two running programs would overwrite each other's.
        /// The first time, it takes over the city and the units of the widget.
        /// </summary>
        static Settings Own(string folder)
        {
            if (folder != null) { Directory.CreateDirectory(folder); return new Settings(folder); }
            Settings theirs = new Settings(null);
            string own = Path.Combine(theirs.Folder, "terminal");
            bool first = !Directory.Exists(own);
            Directory.CreateDirectory(own);
            Settings s = new Settings(own);
            if (first && theirs.City.Length > 0)
            {
                s.City = theirs.City; s.Lat = theirs.Lat; s.Lon = theirs.Lon;
                s.Fahrenheit = theirs.Fahrenheit; s.Clock24 = theirs.Clock24; s.BigTime = theirs.BigTime; s.Updates = theirs.Updates;
                s.Save();
            }
            return s;
        }
        static int Wrong(string why) { Console.Error.WriteLine("Pixel Weather: " + why); return 1; }

        static int Main(string[] args)
        {
            int code;
            if (Term.Helps(args, out code)) return code;
            string folder = null, city = null; bool once = false; int w = 0, h = 0;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i], next = i + 1 < args.Length ? args[i + 1] : null;
                if (a == "--once") { once = true; continue; }
                if (a == "--help" || a == "-h" || a == "/?") { Console.WriteLine(HELP); return 0; }
                if (a != "--data" && a != "--city" && a != "--size") return Wrong("there is no \"" + a + "\". Try --help.");
                if (next == null) return Wrong(a + " needs something after it. Try --help.");
                i++;
                if (a == "--data") folder = Path.GetFullPath(next);
                else if (a == "--city") city = next;
                else
                {
                    string[] p = next.Split('x');
                    if (p.Length != 2 || !int.TryParse(p[0], out w) || !int.TryParse(p[1], out h) || w < 1 || h < 1 || w > 1000 || h > 1000) return Wrong("a size looks like 80x24.");
                }
            }
            if (!once && (Console.IsInputRedirected || Console.IsOutputRedirected)) return Wrong("this is not a terminal. With --once it draws a single picture.");
            Settings s;
            try { s = Own(folder); }
            catch (IOException e) { return Wrong(e.Message); }
            catch (UnauthorizedAccessException e) { return Wrong(e.Message); }
            logPath = Path.Combine(s.Folder, "PixelWeather.log");
            if (city != null)
            {
                try
                {
                    System.Collections.Generic.List<Place> found = Forecast.Find(city);
                    if (found.Count == 0) return Wrong("no place called \"" + city + "\". Check the spelling, or try a larger town nearby.");
                    s.City = Widget.Clean(found[0].Name); s.Lat = found[0].Lat; s.Lon = found[0].Lon;
                    s.Save();
                }
                catch (Exception e) { Log(e); return Wrong("the search did not work. Check your connection and try again."); }
            }
            if (!Term.Open()) { Term.Close(); return Wrong("this terminal cannot show colours."); }
            try { return once ? new Widget(s, w, h).Once() : new Widget(s, w, h).Run(); }
            catch (IOException) { return 1; } // the terminal was closed
            finally { Term.Close(); }
        }
    }
}
