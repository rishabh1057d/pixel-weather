// The widget in a terminal: its clock, its keys, and what it says. It follows src/WidgetWindow.cs:
// a change to the words, the hour's spring or the fetching there belongs here too.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;

namespace PixelWeather
{
    sealed class Widget
    {
        readonly Settings set;
        readonly Scene scene = new Scene();
        readonly Stopwatch watch = Stopwatch.StartNew();
        readonly Day loading = MakeLoading();
        readonly int fixedW, fixedH;
        readonly bool full = Term.FullColour;
        Card card; Sheet shown; int wide, high;

        Forecast forecast; string trouble; bool fetching; int fetchNo, misses; double fetchAt;
        Day day; Forecast dayOf; DateTime dayDate; bool dayUnit;

        // The hour glides on a damped spring, as on the desktop.
        bool live = true, returning, resting = true; double hour, speed, target, temp, tempSpeed;
        double last, owed, calm, struck = -1e9, nextStrike;

        // What other threads have to say is done between two frames.
        readonly Queue<Action> waiting = new Queue<Action>();
        readonly AutoResetEvent bell = new AutoResetEvent(false);
        bool leaving;

        static Day MakeLoading()
        {
            HourEntry[] e = new HourEntry[24];
            for (int i = 0; i < 24; i++) e[i] = new HourEntry(0, Sky.Fog, 0.9);
            return new Day(e, double.NaN, double.NaN, false);
        }

        /// <summary>A size of 0 is the terminal's own.</summary>
        public Widget(Settings settings, int w, int h)
        {
            set = settings; fixedW = w; fixedH = h;
            LoadCache();
            hour = target = NowHour();
            temp = Whole(CurrentDay().Temp(hour));
        }

        void Post(Action a) { lock (waiting) waiting.Enqueue(a); bell.Set(); }
        void Answer()
        {
            while (true)
            {
                Action a;
                lock (waiting) { if (waiting.Count == 0) return; a = waiting.Dequeue(); }
                a();
            }
        }
        static void Start(ThreadStart work)
        {
            Thread t = new Thread(work, 256 * 1024);
            t.IsBackground = true;
            t.Start();
        }

        // ---- time and weather ----
        double Now { get { return watch.Elapsed.TotalMilliseconds; } }
        DateTime PlaceTime() { return forecast != null ? DateTime.UtcNow.AddSeconds(forecast.Offset) : DateTime.Now; }
        double NowHour() { DateTime t = PlaceTime(); return Math.Min(t.Hour + t.Minute / 60.0, 23.999); }
        static double Whole(double v) { return Math.Round(v, MidpointRounding.AwayFromZero); }

        Day CurrentDay()
        {
            DateTime d = PlaceTime().Date;
            if (day != null && dayOf == forecast && dayDate == d && dayUnit == set.Fahrenheit) return day;
            dayOf = forecast; dayDate = d; dayUnit = set.Fahrenheit;
            day = (forecast == null ? null : forecast.DayOf(d, set.Fahrenheit)) ?? loading;
            return day;
        }
        string CacheKey() { return set.Lat.ToString("0.##", CultureInfo.InvariantCulture) + " " + set.Lon.ToString("0.##", CultureInfo.InvariantCulture); }
        void LoadCache()
        {
            if (set.City.Length == 0) return;
            try
            {
                if (!File.Exists(set.CachePath)) return;
                // The first line says which place it is for.
                string[] parts = File.ReadAllText(set.CachePath).Split(new char[] { '\n' }, 2);
                if (parts.Length < 2 || parts[0] != CacheKey()) return;
                DateTime at = File.GetLastWriteTimeUtc(set.CachePath);
                forecast = Forecast.Read(parts[1], at);
                double age = (DateTime.UtcNow - at).TotalMinutes;
                if (age >= 0 && age < 60) fetchAt = Now + (60 - age) * 60000;
            }
            catch (Exception e) { forecast = null; Program.Log(e); }
        }
        static Forecast Get(double lat, double lon, out string json)
        {
            json = null;
            try { json = Forecast.Fetch(lat, lon); return Forecast.Read(json, DateTime.UtcNow); }
            catch (Exception e) { if (!(e is IOException)) Program.Log(e); return null; }
        }
        void Fetch()
        {
            if (fetching || set.City.Length == 0) return;
            fetching = true;
            int no = ++fetchNo;
            double lat = set.Lat, lon = set.Lon;
            Start(delegate()
            {
                string json;
                Forecast f = Get(lat, lon, out json);
                // An answer for the city before this one comes too late.
                Post(delegate { if (no == fetchNo) Arrived(f, json); });
            });
        }
        void Arrived(Forecast f, string json)
        {
            fetching = false;
            if (f == null)
            {
                misses++;
                fetchAt = Now + (misses < 3 ? 60000 : misses < 6 ? 300000 : 900000);
                trouble = "No connection. Trying again soon.";
                return;
            }
            forecast = f; trouble = null; misses = 0;
            fetchAt = Now + 3600000;
            try { File.WriteAllText(set.CachePath, CacheKey() + "\n" + json); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // ---- a newer version ----
        bool asks; double askAt = 60000;
        bool Outdated { get { return set.Updates && Update.Newer(set.Latest, Update.VERSION); } }
        /// <summary>Once a day; after a failure, again in an hour.</summary>
        void AskVersion()
        {
            if (asks || !set.Updates || Now < askAt || Math.Abs(Update.Clock - set.Checked) < Update.DAY) return;
            asks = true;
            Start(delegate()
            {
                string v = null;
                try { v = Update.Ask(); }
                catch (Exception e) { if (!(e is IOException)) Program.Log(e); }
                Post(delegate
                {
                    asks = false; askAt = Now + 3600000;
                    if (v == null || !set.Updates) return;
                    set.Latest = v; set.Checked = Update.Clock;
                    set.Save();
                });
            });
        }

        // ---- a frame ----
        static void Spring(ref double x, ref double v, double to, double dt, double k, double c)
        {
            v += (-k * (x - to) - c * v) * dt;
            x += v * dt;
        }
        void Move(Day d, double now)
        {
            owed += Math.Min(60, Math.Max(0, now - last)) / 1000;
            last = now;
            if (live) { hour = target = NowHour(); speed = 0; resting = true; }
            else if (returning) target = NowHour();
            const double DT = 1 / 240.0;
            for (; owed >= DT; owed -= DT)
            {
                if (!resting)
                {
                    Spring(ref hour, ref speed, target, DT, 90, 17);
                    if (Math.Abs(hour - target) < 0.006 && Math.Abs(speed) < 0.05)
                    {
                        hour = target; speed = 0; resting = true;
                        if (returning) { live = true; returning = false; }
                    }
                }
                double to = Whole(d.Temp(M.Clamp(hour, 0, d.Last)));
                Spring(ref temp, ref tempSpeed, to, DT, 210, 24);
                if (Math.Abs(tempSpeed) < 0.01 && Math.Abs(temp - to) < 0.003) { temp = to; tempSpeed = 0; }
            }
            if (!set.Animate && resting) { temp = Whole(d.Temp(M.Clamp(hour, 0, d.Last))); tempSpeed = 0; }
        }

        /// <summary>Draws the terminal as it is now, and says how long that holds, in milliseconds.</summary>
        int Frame(Sheet to)
        {
            double now = Now;
            Day d = CurrentDay();
            bool idle = d == loading;
            Move(d, now);
            if (card == null) { to.Text(0, 0, Card.Cut("The window is too small.", to.W), -1, -1); return 250; }

            double h = M.Clamp(hour, 0, 23.999);
            Levels lv = d.LevelsAt(h);
            bool raining = lv.Rain > 0.02;
            // The world moves in steps, 12 a second, like the print it is. Rain falls in 24.
            double seconds = set.Animate ? now / 1000 : 0;
            double t = Math.Floor(seconds * 12 + 0.001) / 12, rainT = raining ? Math.Floor(seconds * 24 + 0.001) / 24 : 0;

            // Lightning, once a storm has been held for a moment, and then now and again.
            if (!set.Animate || idle || lv.Bolt < 0.8 || lv.Rain <= 0.5 || Math.Abs(speed) > 1.5) { calm = now; nextStrike = 0; }
            else if (now - calm > 380 && now > nextStrike) { struck = now; nextStrike = now + 15000 + (now * 7919) % 20000; }
            double since = Math.Floor((now - struck) * 0.024) / 0.024;
            bool striking = since < 1100, invert = since < 85 || (since >= 150 && since < 270);
            double flash = !striking ? 0 : since < 270 ? 0.9 : Math.Max(0, 0.9 * Math.Exp((270 - since) / 190) - 0.02);

            Palette P = d.PaletteAt(h);
            // Now, to the minute, or the whole hour that is being looked at.
            int m = live ? M.Round(h * 60) : (M.Round(h) % 24) * 60, hh = (m / 60) % 24, mm = m % 60;
            scene.Moon = Facts.Moon(DateTime.UtcNow);
            scene.South = set.Lat < 0;
            scene.MoonX = (set.BigTime ? (set.Clock24 ? 116 : 108) : 128) / 2.0;
            scene.Render(d, P, h, t, rainT, flash, since < 400, set.BigTime ? Overlay.TimeLeft(hh, set.Clock24) : Overlay.TempLeft);
            if (set.BigTime) Overlay.Time(scene.Idx, hh, mm, set.Clock24);
            else if (!idle) Overlay.Temperature(scene.Idx, temp);
            Overlay.Strip(scene.Idx, d, h, 0, striking ? since : 1e9, idle);
            int left = (to.W - card.W) / 2, top = (to.H - card.H) / 2;
            card.Draw(to, left, top, scene.Idx, P, d.Solar(h), invert, Say(d, h, hh, idle));
            if (left > 7) to.Text(to.W - 7, to.H - 1, "? keys", 0x808080, -1);

            bool busy = !resting || temp != Whole(d.Temp(M.Clamp(hour, 0, d.Last)));
            return busy ? 33 : !set.Animate ? 250 : raining || striking ? 41 : 83;
        }

        Sayings Say(Day d, double h, int hh, bool idle)
        {
            Sayings w = new Sayings();
            w.HourCell = Overlay.HourToCell(h);
            w.Name = set.City.Length > 0 ? set.City : "Pixel Weather";
            w.Dot = Outdated;
            w.Clock24 = set.Clock24;
            w.Wide = idle && !set.BigTime;
            string time = live && !set.BigTime ? Day.TimeLabel(M.Round(h * 60) / 60.0, set.Clock24) : Day.HourLabel(h, set.Clock24);
            if (idle)
            {
                w.Line = set.City.Length == 0 ? "Press C to choose a city" : trouble ?? "Loading the forecast\u2026";
                w.Hour = set.BigTime ? null : time;
                return w;
            }
            string sky = d.ConditionLabel(h, set.Clock24);
            w.Line = sky;
            DateTime local = PlaceTime();
            string half = !set.BigTime || set.Clock24 ? "" : hh < 12 ? "am  " : "pm  ";
            w.Range = half + (set.BigTime ? M.Round(d.Temp(h)) + "\u00b0  " : "") + forecast.Range(local, set.Fahrenheit);
            if (live)
            {
                w.ShortDate = local.ToString("ddd d MMM", CultureInfo.InvariantCulture);
                w.Date = w.ShortDate + (set.BigTime ? "" : ", " + time);
                w.Fact = forecast.Fact(local, set.Fahrenheit, set.Clock24, sky.StartsWith("Sunset", StringComparison.Ordinal));
                return w;
            }
            w.Hour = time;
            // On the side where the hour is not.
            if (resting) { if (h < 11.5) w.Fact = "Space: now"; else w.Date = "Space: now"; }
            return w;
        }

        // ---- the box over the picture: the keys, or the search for a city ----
        enum Box { None, Keys, City }
        Box box; readonly StringBuilder typed = new StringBuilder(); List<Place> found; int pick; string note; int searchNo;
        const string ASK = "Type a city and press Enter.";

        /// <summary>What came from the web or the keyboard, without what a terminal would obey or not know how wide to draw.</summary>
        public static string Clean(string s)
        {
            StringBuilder o = new StringBuilder();
            foreach (char c in s)
            {
                UnicodeCategory k = char.GetUnicodeCategory(c);
                if (char.IsControl(c) || k == UnicodeCategory.NonSpacingMark || k == UnicodeCategory.EnclosingMark || k == UnicodeCategory.Format || k == UnicodeCategory.LineSeparator || k == UnicodeCategory.ParagraphSeparator) continue;
                o.Append(c >= 0x1100 && c < 0x1e00 || c >= 0x2e80 ? '?' : c);
            }
            return o.ToString();
        }
        static string Tick(bool on) { return on ? "on" : "off"; }
        void DrawBox(Sheet to)
        {
            if (box == Box.None) return;
            List<string> l = new List<string>();
            int mark = -1;
            if (box == Box.Keys)
            {
                l.Add("\u2190 \u2192    Look through the day");
                l.Add("Space  Back to now");
                l.Add("T      Big numbers: " + (set.BigTime ? "time" : "temperature"));
                l.Add("F      " + (set.Fahrenheit ? "Fahrenheit" : "Celsius"));
                l.Add("H      " + (set.Clock24 ? "24" : "12") + "-hour clock");
                l.Add("C      Change city");
                l.Add("R      Refresh the forecast");
                l.Add("A      Animation: " + Tick(set.Animate));
                l.Add("U      Check for updates: " + Tick(set.Updates));
                l.Add("Q      Quit");
                l.Add("");
                if (Outdated) { l.Add("Update available: " + Update.Clean(set.Latest)); l.Add("github.com/rishabh1057d/pixel-weather"); }
                else l.Add("Version " + Update.VERSION);
                l.Add("Scene after chatcn (chatcn.dev)");
                l.Add("Weather by Open-Meteo.com (CC BY 4.0)");
            }
            else
            {
                l.Add("Which city's weather should it show?");
                l.Add("> " + typed + "_");
                l.Add("");
                if (found != null) for (int i = 0; i < found.Count; i++) { if (i == pick) mark = l.Count; l.Add((i == pick ? "\u203a " : "  ") + Clean(found[i].ToString())); }
                else l.AddRange(Fold(note ?? ASK, 38));
                l.Add("");
                l.Add(found == null ? "Enter: search   Esc: close" : "\u2191 \u2193: choose   Enter: take   Esc: close");
            }
            int inner = Math.Min(40, to.W - 4), x = Math.Max(0, (to.W - inner - 4) / 2), y = Math.Max(0, (to.H - l.Count - 2) / 2);
            const int F = 0xf3eabd, B = 0x14272c;
            string blank = new string(' ', Math.Max(0, inner + 4));
            to.Text(x, y, blank, F, B);
            for (int i = 0; i < l.Count; i++)
            {
                string s = l[i];
                // Of a long line that is typed, its end is seen.
                if (box == Box.City && i == 1 && s.Length > inner) s = "> \u2026" + s.Substring(s.Length - inner + 3);
                to.Text(x, y + 1 + i, "  " + Card.Cut(s, inner).PadRight(inner) + "  ", i == mark ? B : F, i == mark ? F : B);
            }
            to.Text(x, y + 1 + l.Count, blank, F, B);
        }
        static List<string> Fold(string s, int width)
        {
            List<string> o = new List<string>(); string line = "";
            foreach (string w in s.Split(' '))
            {
                if (line.Length > 0 && line.Length + 1 + w.Length > width) { o.Add(line); line = ""; }
                line += (line.Length > 0 ? " " : "") + w;
            }
            o.Add(line);
            return o;
        }
        void ChooseCity() { box = Box.City; typed.Length = 0; found = null; note = null; }
        void Search()
        {
            string name = typed.ToString().Trim();
            if (name.Length < 2) { note = "Type at least two letters of the city's name."; return; }
            note = "Searching\u2026";
            int no = ++searchNo;
            Start(delegate()
            {
                List<Place> f = null;
                try { f = Forecast.Find(name); }
                catch (Exception e) { if (!(e is IOException)) Program.Log(e); }
                Post(delegate
                {
                    if (no != searchNo) return;
                    if (f == null) note = "The search did not work. Check your connection and try again.";
                    else if (f.Count == 0) note = "No place called \u201c" + name + "\u201d. Check the spelling, or try a larger town nearby.";
                    else { found = f; pick = 0; }
                });
            });
        }
        /// <summary>Another place was chosen.</summary>
        void Take(Place p)
        {
            set.City = Clean(p.Name); set.Lat = p.Lat; set.Lon = p.Lon;
            set.Save();
            box = Box.None;
            forecast = null; trouble = null; fetching = false; misses = 0; fetchNo++; live = true; returning = false;
            Fetch();
        }

        // ---- the keys ----
        void Look(int by)
        {
            if (CurrentDay() == loading) return;
            // From between two hours, the first step goes to the nearest one on that side.
            double from = returning ? hour : target;
            target = M.Clamp(by > 0 ? Math.Floor(from + 1e-6) + by : Math.Ceiling(from - 1e-6) + by, 0, 23);
            live = returning = resting = false;
        }
        void Typed(ConsoleKeyInfo k)
        {
            if (k.Key == ConsoleKey.Escape) { box = Box.None; searchNo++; return; }
            if (found != null && k.Key == ConsoleKey.UpArrow) { pick = (pick + found.Count - 1) % found.Count; return; }
            if (found != null && k.Key == ConsoleKey.DownArrow) { pick = (pick + 1) % found.Count; return; }
            if (k.Key == ConsoleKey.Enter) { if (found != null) Take(found[pick]); else Search(); return; }
            if (k.Key == ConsoleKey.Backspace) { if (typed.Length > 0) typed.Length--; }
            else
            {
                string s = Clean(k.KeyChar.ToString());
                if (s.Length == 0 || typed.Length >= 80) return;
                typed.Append(k.KeyChar);
            }
            found = null; note = null; searchNo++;
        }
        void Key(ConsoleKeyInfo k)
        {
            if (k.KeyChar == '\x03' || (k.Key == ConsoleKey.C && k.Modifiers == ConsoleModifiers.Control)) { leaving = true; return; }
            if (box == Box.City) { Typed(k); return; }
            if (k.Key == ConsoleKey.Escape && box != Box.None) { box = Box.None; return; }
            if (k.Key == ConsoleKey.LeftArrow) { Look(-1); return; }
            if (k.Key == ConsoleKey.RightArrow) { Look(1); return; }
            switch (char.ToLowerInvariant(k.KeyChar))
            {
                case '?': box = box == Box.Keys ? Box.None : Box.Keys; return;
                case ' ': case '\x1b': if (!live) { returning = true; resting = false; } return;
                case 'c': ChooseCity(); return;
                case 'r': fetchAt = 0; return;
                case 'q': leaving = true; return;
                case 't': set.BigTime = !set.BigTime; break;
                case 'h': set.Clock24 = !set.Clock24; break;
                case 'a': set.Animate = !set.Animate; break;
                case 'f': set.Fahrenheit = !set.Fahrenheit; temp = Whole(CurrentDay().Temp(M.Clamp(hour, 0, 23))); tempSpeed = 0; break;
                case 'u': set.Updates = !set.Updates; if (set.Updates) { set.Checked = 0; askAt = 0; } break;
                default: return;
            }
            set.Save();
        }

        // ---- the terminal ----
        void Measure()
        {
            int w = fixedW, h = fixedH;
            if (w == 0)
            {
                try { w = Console.WindowWidth; h = Console.WindowHeight; }
                catch (IOException) { } // written to a file
                if (w < 1 || h < 1) { w = 80; h = 24; }
            }
            if (w == wide && h == high) return;
            wide = w; high = h; shown = null;
            int fit = Card.Fit(w, h);
            card = fit == 0 ? null : new Card(fit, Term.Fine);
        }
        /// <summary>One picture, left standing among the other output.</summary>
        public int Once()
        {
            if (set.City.Length == 0) { Console.Error.WriteLine("Pixel Weather: no city yet. Add --city and its name."); return 1; }
            if (Now > fetchAt)
            {
                string json;
                Arrived(Get(set.Lat, set.Lon, out json), json);
                if (forecast == null) { Console.Error.WriteLine("Pixel Weather: no connection."); return 1; }
                temp = Whole(CurrentDay().Temp(NowHour()));
            }
            Measure();
            if (card == null) { Console.Error.WriteLine("Pixel Weather needs at least " + Card.LEAST + " by " + Card.HeightFor(Card.LEAST) + " characters."); return 1; }
            Sheet s = new Sheet(card.W, card.H);
            Frame(s);
            Send(s.Lines(full));
            return 0;
        }
        Stream output;
        void Send(string s)
        {
            if (output == null) output = Console.OpenStandardOutput();
            byte[] b = Encoding.UTF8.GetBytes(s);
            output.Write(b, 0, b.Length);
            output.Flush();
        }
        int closed;
        /// <summary>Gives the terminal back as it was, once.</summary>
        void Restore()
        {
            if (Interlocked.Exchange(ref closed, 1) != 0) return;
            lock (set)
            {
                try { Send("\x1b[0m\x1b[?7h\x1b[?25h\x1b[?1049l"); }
                catch (IOException) { }
            }
        }
        public int Run()
        {
            // Ctrl+C comes as a key like the others, so that the terminal is always given back in order.
            Console.TreatControlCAsInput = true;
            Term.OnEnd(delegate { Post(delegate { leaving = true; }); });
            AppDomain.CurrentDomain.ProcessExit += delegate { Restore(); };
            // Another screen of the terminal's, without a cursor or line breaks of its own.
            Send("\x1b[?1049h\x1b[?25l\x1b[?7l");
            if (set.City.Length == 0) ChooseCity();
            Start(delegate()
            {
                try { while (true) { ConsoleKeyInfo k = Console.ReadKey(true); Post(delegate { Key(k); }); } }
                catch (InvalidOperationException) { Post(delegate { leaving = true; }); } // nothing to read from any more
                catch (IOException) { Post(delegate { leaving = true; }); }
            });
            try
            {
                while (true)
                {
                    Answer();
                    if (leaving) return 0;
                    if (Now > fetchAt && !fetching) Fetch();
                    AskVersion();
                    Measure();
                    double began = Now;
                    Sheet next = new Sheet(wide, high);
                    int hold = Frame(next);
                    DrawBox(next);
                    string s = next.Changes(shown, full);
                    // Shown at once, by terminals that know how to wait for the end.
                    if (shown == null) s = "\x1b[0m\x1b[2J" + s;
                    if (s.Length > 0) lock (set) { if (closed == 0) Send("\x1b[?2026h" + s + "\x1b[?2026l"); }
                    shown = next;
                    bell.WaitOne(Math.Max(1, hold - (int)(Now - began)));
                }
            }
            finally { Restore(); }
        }
    }
}
