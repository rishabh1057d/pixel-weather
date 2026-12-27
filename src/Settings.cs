using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace PixelWeather
{
    /// <summary>Plain text beside the program, so the folder can be moved or thrown away whole.</summary>
    sealed partial class Settings
    {
        public string City = "";
        public double Lat, Lon;
        public bool Fahrenheit, Clock24, BigTime, OnTop, Locked, Animate = true, Match = true, Updates = true;
        /// <summary>The latest version GitHub named, and when, in seconds since 1970.</summary>
        public string Latest = ""; public double Checked;
        public int X = int.MinValue, Y, Size = 414;
        public readonly string Folder;

        string FilePath { get { return Path.Combine(Folder, "PixelWeather.ini"); } }
        public string CachePath { get { return Path.Combine(Folder, "forecast.json"); } }

        public Settings(string folder)
        {
            Folder = folder ?? Pick();
            Defaults();
            Load();
        }
        void Load()
        {
            if (!File.Exists(FilePath)) return;
            foreach (string line in File.ReadAllLines(FilePath))
            {
                int q = line.IndexOf('=');
                if (q < 0) continue;
                string k = line.Substring(0, q).Trim(), v = line.Substring(q + 1).Trim();
                double n;
                double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out n);
                switch (k)
                {
                    case "city": City = v; break;
                    case "lat": Lat = n; break;
                    case "lon": Lon = n; break;
                    case "fahrenheit": Fahrenheit = n != 0; break;
                    case "clock24": Clock24 = n != 0; break;
                    case "bigtime": BigTime = n != 0; break;
                    case "ontop": OnTop = n != 0; break;
                    case "locked": Locked = n != 0; break;
                    case "animate": Animate = n != 0; break;
                    case "wallpaper": Match = n != 0; break;
                    case "updates": Updates = n != 0; break;
                    case "latest": Latest = v; break;
                    case "checked": Checked = n; break;
                    case "x": X = (int)n; break;
                    case "y": Y = (int)n; break;
                    case "size": Size = M.Clamp((int)n, Scene.CW, 4000); break;
                }
            }
        }
        static string B(bool v) { return v ? "1" : "0"; }
        public void Save()
        {
            StringBuilder s = new StringBuilder();
            s.AppendLine("city=" + City);
            s.AppendLine("lat=" + Lat.ToString("0.####", CultureInfo.InvariantCulture));
            s.AppendLine("lon=" + Lon.ToString("0.####", CultureInfo.InvariantCulture));
            s.AppendLine("fahrenheit=" + B(Fahrenheit)).AppendLine("clock24=" + B(Clock24)).AppendLine("bigtime=" + B(BigTime));
            s.AppendLine("ontop=" + B(OnTop)).AppendLine("locked=" + B(Locked)).AppendLine("animate=" + B(Animate)).AppendLine("wallpaper=" + B(Match));
            s.AppendLine("updates=" + B(Updates)).AppendLine("latest=" + Latest).AppendLine("checked=" + Checked.ToString("0", CultureInfo.InvariantCulture));
            s.AppendLine("x=" + X).AppendLine("y=" + Y).AppendLine("size=" + Size);
            try { File.WriteAllText(FilePath, s.ToString(), new UTF8Encoding(false)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
