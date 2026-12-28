// Whether there is a newer version. GitHub is asked for the number of the latest one, and nothing else.
using System;
using System.Collections.Generic;

namespace PixelWeather
{
    static class Update
    {
        public const string VERSION = "1.0.4";
        /// <summary>Where a new version is fetched by hand. Never taken from an answer.</summary>
        public const string PAGE = "https://github.com/rishabh1057d/pixel-weather/releases/latest";
        /// <summary>Seconds between two questions.</summary>
        public const double DAY = 86400;

        /// <summary>The latest version, or null when the answer names none. Finished versions only, never a nightly one.</summary>
        public static string Ask()
        {
            object tag;
            Json.Parse(Http.Get("api.github.com", "/repos/rishabh1057d/pixel-weather/releases/latest")).TryGetValue("tag_name", out tag);
            return Clean(tag as string);
        }
        /// <summary>"v1.0.3" as "1.0.3"; null for anything that is not a plain version.</summary>
        public static string Clean(string tag)
        {
            if (tag == null) return null;
            string s = tag.StartsWith("v", StringComparison.Ordinal) ? tag.Substring(1) : tag;
            string[] parts = s.Split('.');
            if (parts.Length < 2 || parts.Length > 4) return null;
            foreach (string p in parts)
            {
                if (p.Length < 1 || p.Length > 5) return null;
                foreach (char c in p) if (c < '0' || c > '9') return null;
            }
            return s;
        }
        public static bool Newer(string version, string than)
        {
            version = Clean(version); than = Clean(than);
            if (version == null || than == null) return false;
            string[] a = version.Split('.'), b = than.Split('.');
            for (int i = 0; i < Math.Max(a.Length, b.Length); i++)
            {
                int x = i < a.Length ? int.Parse(a[i]) : 0, y = i < b.Length ? int.Parse(b[i]) : 0;
                if (x != y) return x > y;
            }
            return false;
        }
        /// <summary>Seconds since 1970.</summary>
        public static double Clock { get { return Math.Floor((DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds); } }
    }
}
