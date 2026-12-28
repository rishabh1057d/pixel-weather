// The widget on the desktop: its clock, the hand that moves it, and when to rest. What it needs of
// Windows is in Desktop.cs, and of Linux in linux/Desktop.cs.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace PixelWeather
{
    sealed unsafe partial class WidgetWindow
    {
        public const string TITLE = "PixelWeatherWidget";
        public const int SMALLEST = Scene.CW;

        readonly Settings set;
        readonly Scene scene = new Scene();
        readonly Presenter print = new Presenter();
        readonly Stopwatch watch = Stopwatch.StartNew();
        Day loading = MakeLoading();
        /// <summary>The wallpaper's colours, which the day wears, and what they were read from.</summary>
        Tint tint, dayTint; string wall = ""; double wallAt;

        Forecast forecast; string trouble; bool fetching; volatile int fetchNo; int misses; double fetchAt;
        volatile Forecast arrived; volatile int arrivedNo; readonly object answers = new object();
        Day day; Forecast dayOf; DateTime dayDate; bool dayUnit;

        // The hour glides on a damped spring, as in the original.
        enum Mode { Rest, Drag, Fling }
        Mode mode; bool live = true; double hour, speed, target, press, temp, tempSpeed; bool returning;
        readonly double[] trailT = new double[16], trailH = new double[16]; int trail;
        double last, owed, calm, struck = -1e9, nextStrike;
        readonly double[] drawn = new double[10]; Day drawnDay; Words words; bool wordsStale = true;

        // The hand.
        enum Hold { None, Move, Size, Hours, Click }
        Hold hold; int gripX, gripY, startW, startX, startY; Native.POINT grab; bool shifted;
        bool raised, covered, fullScreen, away, locked, displayOff, saver, systemStill, menuOpen; int pace; int cardX, cardY;

        static Day MakeLoading()
        {
            HourEntry[] e = new HourEntry[24];
            for (int i = 0; i < 24; i++) e[i] = new HourEntry(0, Sky.Fog, 0.9);
            return new Day(e, double.NaN, double.NaN, false);
        }

        public WidgetWindow(Settings settings)
        {
            set = settings;
            Open();
            ReadSystem();
            LoadCache();
            ReadWallpaper();
            Settle(set.Size);
            hour = target = NowHour();
            temp = Math.Round(CurrentDay().Temp(hour));
            Layer();
            Frame(true);
            Appear();
            Layer();
            Watch();
        }

        // ---- time and weather ----
        double Now { get { return watch.Elapsed.TotalMilliseconds; } }
        DateTime PlaceTime()
        {
            return forecast != null ? DateTime.UtcNow.AddSeconds(forecast.Offset) : DateTime.Now;
        }
        double NowHour() { DateTime t = PlaceTime(); return t.Hour + t.Minute / 60.0; }
        bool Waiting { get { return day == null || day == loading; } }

        Day CurrentDay()
        {
            DateTime d = PlaceTime().Date;
            if (day != null && dayOf == forecast && dayDate == d && dayUnit == set.Fahrenheit && dayTint == tint) return day;
            if (dayTint != tint) { loading = MakeLoading(); if (tint != null) loading.Dress(tint); }
            dayOf = forecast; dayDate = d; dayUnit = set.Fahrenheit; dayTint = tint;
            day = forecast == null ? null : forecast.DayOf(d, set.Fahrenheit);
            if (day != null && tint != null) day.Dress(tint);
            if (day == null) day = loading;
            wordsStale = true;
            return day;
        }
        /// <summary>Whether the wallpaper is another than before. It is only opened when it is.</summary>
        bool ReadWallpaper()
        {
            wallAt = Now + 60000;
            string mark = "";
            try { if (set.Match) mark = Wallpaper.Mark(); }
            catch (Exception e) { Program.Log(e); }
            if (mark == wall) return false;
            wall = mark;
            tint = mark.Length == 0 ? null : Wallpaper.Read();
            return true;
        }
        void LoadCache()
        {
            fetchAt = Now;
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
        string CacheKey() { return set.Lat.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + " " + set.Lon.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture); }

        void Fetch()
        {
            if (fetching || set.City.Length == 0) return;
            fetching = true;
            int no = ++fetchNo;
            double lat = set.Lat, lon = set.Lon;
            string key = CacheKey(), path = set.CachePath;
            Thread t = new Thread(delegate()
            {
                Forecast f = null; string json = null;
                try
                {
                    json = Forecast.Fetch(lat, lon);
                    f = Forecast.Read(json, DateTime.UtcNow);
                }
                catch (Exception e) { if (!(e is IOException)) Program.Log(e); }
                lock (answers)
                {
                    // Late, for the city before this one: it must not take the place of the right answer.
                    if (no != fetchNo) return;
                    if (f != null)
                        try { File.WriteAllText(path, key + "\n" + json); }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    arrived = f; arrivedNo = no;
                }
                Wake();
            }, 256 * 1024);
            t.IsBackground = true;
            t.Start();
        }
        void Arrived()
        {
            Told();
            if (!fetching || arrivedNo != fetchNo) return; // an answer for the city before this one
            fetching = false;
            if (arrived != null)
            {
                forecast = arrived; arrived = null; trouble = null; misses = 0;
                fetchAt = Now + 3600000;
            }
            else
            {
                misses++;
                fetchAt = Now + (misses < 3 ? 60000 : misses < 6 ? 300000 : 900000);
                trouble = "No connection. Trying again soon.";
            }
            wordsStale = true;
            Frame(true);
        }

        // ---- a newer version ----
        bool asks; double askAt = 60000; volatile string told;
        bool Outdated { get { return set.Updates && Update.Newer(set.Latest, Update.VERSION); } }
        /// <summary>Once a day; after a failure, again in an hour.</summary>
        void AskVersion()
        {
            if (asks || !set.Updates || Now < askAt || Math.Abs(Update.Clock - set.Checked) < Update.DAY) return;
            asks = true; told = null;
            Thread t = new Thread(delegate()
            {
                string v = null;
                try { v = Update.Ask(); }
                catch (Exception e) { if (!(e is IOException)) Program.Log(e); }
                told = v ?? "";
                Wake();
            }, 256 * 1024);
            t.IsBackground = true;
            t.Start();
        }
        void Told()
        {
            string v = told;
            if (!asks || v == null) return;
            asks = false; told = null;
            askAt = Now + 3600000;
            if (v.Length == 0 || !set.Updates) return;
            set.Latest = v; set.Checked = Update.Clock;
            set.Save();
            wordsStale = true;
            Frame(true);
        }

        // ---- a frame ----
        static void Spring(ref double x, ref double v, double to, double dt, double k, double c)
        {
            v += (-k * (x - to) - c * v) * dt;
            x += v * dt;
        }
        bool Still { get { return !set.Animate || systemStill; } }

        void Frame(bool force)
        {
            double now = Now;
            Day d = CurrentDay();
            bool idle = Waiting;
            owed += Math.Min(60, Math.Max(0, now - last)) / 1000;
            last = now;
            double nowHour = Math.Min(NowHour(), 23.999);

            if (live) { hour = target = nowHour; mode = Mode.Rest; speed = 0; }
            else if (returning) target = nowHour;
            double to = Math.Round(d.Temp(M.Clamp(hour, 0, d.Last)), MidpointRounding.AwayFromZero);
            const double DT = 1 / 240.0;
            for (; owed >= DT; owed -= DT)
            {
                if (mode == Mode.Drag) Spring(ref hour, ref speed, target, DT, 620, 46);
                else if (mode == Mode.Fling)
                {
                    Spring(ref hour, ref speed, target, DT, 27, 8.1);
                    if (Math.Abs(hour - target) < 0.006 && Math.Abs(speed) < 0.05)
                    {
                        hour = target; speed = 0; mode = Mode.Rest;
                        if (returning) { live = true; returning = false; }
                        wordsStale = true;
                    }
                }
                press += ((mode == Mode.Drag ? 1 : 0) - press) * Math.Min(1, DT * 18);
                to = Math.Round(d.Temp(M.Clamp(hour, 0, d.Last)), MidpointRounding.AwayFromZero);
                Spring(ref temp, ref tempSpeed, to, DT, 210, 24);
                if (Math.Abs(tempSpeed) < 0.01 && Math.Abs(temp - to) < 0.003) { temp = to; tempSpeed = 0; }
            }
            if (press < 0.001) press = 0;
            // Nobody watches the numbers roll, or nobody wants to: they are simply there.
            if ((Still || covered || away || locked || displayOff) && mode == Mode.Rest) { temp = to; tempSpeed = 0; press = 0; }

            double h = M.Clamp(hour, 0, 23.999);
            Levels lv = d.LevelsAt(h);
            bool raining = lv.Rain > 0.02;
            // The world moves in steps, 12 a second, like the print it is. Rain falls in 24.
            double seconds = Still ? 0 : now / 1000;
            double t = Math.Floor(seconds * 12 + 0.001) / 12, rainT = raining ? Math.Floor(seconds * 24 + 0.001) / 24 : 0;

            // Lightning, once a storm has been held for a moment, and then now and again.
            if (Still || idle || lv.Bolt < 0.8 || lv.Rain <= 0.5 || Math.Abs(speed) > 1.5) { calm = now; nextStrike = 0; }
            else if (now - calm > 380 && now > nextStrike)
            {
                struck = now;
                nextStrike = now + 15000 + (now * 7919) % 20000;
            }
            double since = Math.Floor((now - struck) * 0.024) / 0.024; // in the rain's own steps
            bool striking = since < 1100;
            bool invert = since < 85 || (since >= 150 && since < 270);
            double flash = !striking ? 0 : since < 270 ? 0.9 : Math.Max(0, 0.9 * Math.Exp((270 - since) / 190) - 0.02);
            double shake = striking ? since : 1e9;

            bool changed = force || drawnDay != d || wordsStale;
            changed |= Was(0, h) | Was(1, t) | Was(2, rainT) | Was(3, flash) | Was(4, shake) | Was(5, temp) | Was(6, press) | Was(7, invert ? 1 : 0) | Was(8, live ? 1 : 0) | Was(9, set.Size);
            if (changed)
            {
                drawnDay = d;
                Palette P = d.PaletteAt(h);
                int hh, mm;
                BigTime(h, out hh, out mm);
                const int left = Overlay.TempLeft;
                scene.Moon = Facts.Moon(DateTime.UtcNow);
                scene.South = set.Lat < 0;
                scene.MoonX = (set.BigTime ? (set.Clock24 ? 116 : 108) : 128) / 2.0;
                scene.Render(d, P, h, t, rainT, flash, since < 400, left);
                Overlay.Strip(scene.Idx, d, h, press, shake, idle);
                Say(d, h, hh, mm, idle);
                Native.RECT dirty;
                if (print.Draw(scene.Idx, P, d.Solar(h), lv.Storm, invert, words, out dirty)) Present(dirty, false);
            }
            bool busy = mode != Mode.Rest || press > 0 || temp != to;
            Pace(busy ? 15 : Still ? (live ? 1000 : 250) : raining || striking ? 31 : 78);
        }
        bool Was(int i, double v) { if (drawn[i] == v) return false; drawn[i] = v; return true; }

        /// <summary>Now, to the minute, or the whole hour that is being looked at.</summary>
        void BigTime(double h, out int hh, out int mm)
        {
            int m = live ? M.Round(h * 60) : (M.Round(h) % 24) * 60;
            hh = (m / 60) % 24; mm = m % 60;
        }
        double saidHour = -1;
        void Say(Day d, double h, int hh, int mm, bool idle)
        {
            words.Big = set.BigTime ? (set.Clock24 ? hh.ToString("00") : (hh % 12 == 0 ? 12 : hh % 12).ToString()) + ":" + mm.ToString("00")
                : idle ? null : M.Round(temp) + "\u00b0";
            words.HourCell = Overlay.HourToCell(h);
            if (!wordsStale && saidHour == h) return;
            saidHour = h; wordsStale = false;
            words.Name = set.City.Length > 0 ? set.City : "Pixel Weather";
            words.Axis = true;
            words.Dot = Outdated;
            words.Clock24 = set.Clock24;
            words.Half = !set.BigTime || set.Clock24 ? null : hh < 12 ? "am" : "pm";
            words.Range = words.Date = words.Fact = null;
            words.NameWidth = idle && !set.BigTime ? 0.86 : set.BigTime ? 0.3 : 0.42;
            string time = live && !set.BigTime ? Day.TimeLabel(M.Round(h * 60) / 60.0, set.Clock24) : Day.HourLabel(h, set.Clock24);
            if (idle)
            {
                words.Line = set.City.Length == 0 ? "Right-click to choose a city" : trouble ?? "Loading the forecast\u2026";
                words.Hour = set.BigTime ? null : time;
            }
            else
            {
                string sky = d.ConditionLabel(h, set.Clock24);
                words.Line = sky;
                words.Hour = live ? null : time;
                DateTime local = DateTime.UtcNow.AddSeconds(forecast.Offset);
                // At rest the time stands with the date; while the hours are looked through it follows the hand.
                if (live) words.Date = local.ToString("ddd d MMM") + (set.BigTime ? "" : ", " + time);
                words.Range = (set.BigTime ? M.Round(d.Temp(h)) + "\u00b0  " : "") + forecast.Range(local, set.Fahrenheit);
                // What comes next is said of now, not of an hour that is being looked at.
                if (live) words.Fact = forecast.Fact(local, set.Fahrenheit, set.Clock24, sky.StartsWith("Sunset"));
                else if (mode == Mode.Rest)
                {
                    // On the side where the hour is not.
                    if (h < 11.5) words.Fact = "Click sky to reset"; else words.Date = "Click sky to reset";
                }
            }
        }

        // ---- when to draw ----
        void Pace(int ms)
        {
            if (locked || displayOff || ((covered || away) && hold == Hold.None)) ms = 0;
            else if (saver && ms > 15) ms *= 2;
            if (ms == pace) return;
            pace = ms;
            Tick(ms);
        }
        /// <summary>Once a second, and when another window comes to the front.</summary>
        void Watch()
        {
            if (locked || displayOff || hold != Hold.None) return;
            if (Now > fetchAt && !fetching) Fetch();
            AskVersion();
            if (Now > wallAt && ReadWallpaper()) Frame(true);
            bool under;
            covered = IsCovered(out under);
            if (!set.OnTop)
            {
                // "Show desktop", and on some PCs a mere click, lifts the desktop. Go with it, and come back down after.
                bool lift = LIFTS && under && !raised && ShowsDesktop();
                if (lift) { raised = true; Layer(); covered = false; }
                else if (raised && Now > raisedUntil && !(LIFTS && ShowsDesktop())) { raised = false; Layer(); covered = IsCovered(out under); }
                else if (!raised && (under || Adrift())) { Layer(); covered = IsCovered(out under); }
            }
            bool full = IsFullScreen();
            if (full != fullScreen) { fullScreen = full; if (set.OnTop) Layer(); }
            away = FilmElsewhere();
            ReadPower();
            // Rested ones still tell the right time.
            if (covered || away)
            {
                // Out of sight it is there at once, rather than gliding once it is seen again.
                if (mode == Mode.Fling) { hour = target; speed = 0; mode = Mode.Rest; if (returning) { live = true; returning = false; } wordsStale = true; Frame(true); }
                else if (pace != 0 || (away && live && Math.Min(NowHour(), 23.999) != drawn[0])) Frame(false);
                Pace(0);
            }
            else if (pace == 0) Frame(false);
        }
        double raisedUntil;
        // ---- place and size ----
        static int Largest(Native.RECT work)
        {
            return Math.Max(SMALLEST, Math.Min(work.R - work.L, (int)((work.B - work.T) * (double)Scene.CW / Scene.CH)));
        }
        /// <summary>Brings the card back onto a screen, at a size that fits it.</summary>
        void Settle(int size)
        {
            if (set.X == int.MinValue)
            {
                Native.RECT p = WorkArea(0, 0, 1, 1);
                set.X = p.R - size - 48; set.Y = p.T + 48;
            }
            Native.RECT w = WorkArea(set.X, set.Y, size, Presenter.HeightFor(size));
            size = M.Clamp(size, SMALLEST, Largest(w));
            int h = Presenter.HeightFor(size);
            // At least a good part of it stays in reach.
            cardX = M.Clamp(set.X, w.L - size / 2, w.R - size / 2);
            cardY = M.Clamp(set.Y, w.T, Math.Max(w.T, w.B - h / 2));
            set.X = cardX; set.Y = cardY; set.Size = size;
            print.Resize(size);
        }
        void Remember() { set.X = cardX; set.Y = cardY; set.Save(); }

        // ---- the hand ----
        /// <summary>Which edges a point is on: -1, 0 or 1 each way.</summary>
        void Grip(int x, int y, out int gx, out int gy)
        {
            gx = gy = 0;
            if (set.Locked) return;
            int edge = Math.Max(7, print.CardW / 60), corner = Math.Max(20, print.CardW / 16);
            int r = print.CardW - x, b = print.CardH - y;
            bool near = x < edge || y < edge || r <= edge || b <= edge;
            bool inCorner = (x < corner || r <= corner) && (y < corner || b <= corner);
            if (!near && !(inCorner && Math.Min(x, r) + Math.Min(y, b) < corner)) return;
            gx = x < (inCorner ? corner : edge) ? -1 : r <= (inCorner ? corner : edge) ? 1 : 0;
            gy = y < (inCorner ? corner : edge) ? -1 : b <= (inCorner ? corner : edge) ? 1 : 0;
        }
        bool OnHours(int y) { return !Waiting && y >= print.CardH * 0.76; }
        double HourUnder(int x)
        {
            double h = Overlay.CellToHour((x - cardX) * (double)Scene.CW / print.CardW);
            int end = CurrentDay().Last;
            // Past either end it follows a quarter of the way.
            return h < 0 ? h * 0.25 : h > end ? end + (h - end) * 0.25 : h;
        }

        void Down()
        {
            // Who presses it has a screen that is on, whatever was heard of it.
            locked = displayOff = false;
            grab = Pointer();
            int x = grab.X - cardX, y = grab.Y - cardY;
            if (x < 0 || y < 0 || x >= print.CardW || y >= print.CardH) return;
            Grip(x, y, out gripX, out gripY);
            startW = print.CardW; startX = cardX; startY = cardY; shifted = false;
            if (gripX != 0 || gripY != 0) hold = Hold.Size;
            else if (OnHours(y))
            {
                hold = Hold.Hours; live = false; returning = false; mode = Mode.Drag; trail = 0; wordsStale = true;
                target = HourUnder(grab.X);
                Frame(false);
            }
            else if (!set.Locked) hold = Hold.Move;
            else if (!live) hold = Hold.Click;
            else return;
            Capture(true);
        }
        void Move()
        {
            if (hold == Hold.None || hold == Hold.Click) return;
            Native.POINT p = Pointer();
            int dx = p.X - grab.X, dy = p.Y - grab.Y;
            if (hold == Hold.Hours)
            {
                target = HourUnder(p.X);
                if (trail == trailT.Length) { Array.Copy(trailT, 1, trailT, 0, --trail); Array.Copy(trailH, 1, trailH, 0, trail); }
                trailT[trail] = Now; trailH[trail++] = target;
                return;
            }
            if (!shifted && Math.Abs(dx) + Math.Abs(dy) < 4) return;
            shifted = true;
            if (hold == Hold.Move)
            {
                cardX = startX + dx; cardY = startY + dy;
                Shift();
                return;
            }
            double ratio = Scene.CW / (double)Scene.CH, byX = dx * gripX, byY = dy * gripY * ratio;
            double grow = gripX == 0 ? byY : gripY == 0 ? byX : Math.Abs(byX) > Math.Abs(byY) ? byX : byY;
            int w = M.Clamp((int)(startW + grow), SMALLEST, Largest(WorkArea(p.X, p.Y, 1, 1)));
            // Whole steps are the sharpest, so it leans towards them.
            int step = M.Round(w / (double)Scene.CW) * Scene.CW;
            if (Math.Abs(w - step) <= 10) w = step;
            if (w == print.CardW) return;
            SizeTo(w, gripX < 0 ? startX + startW - w : gripX == 0 ? startX + (startW - w) / 2 : startX,
                gripY < 0 ? startY + Presenter.HeightFor(startW) - Presenter.HeightFor(w) : startY);
        }
        void SizeTo(int w, int x, int y)
        {
            set.Size = w; cardX = x; cardY = y;
            print.Resize(w);
            Frame(true);
        }
        void Up()
        {
            Hold was = hold;
            if (was == Hold.None) return;
            hold = Hold.None;
            Capture(false);
            if (was == Hold.Hours)
            {
                double now = Now, v = 0;
                int first = 0;
                while (first < trail - 1 && now - trailT[first] > 90) first++;
                if (trail > 1 && now - trailT[trail - 1] < 70 && trailT[trail - 1] - trailT[first] > 8)
                    v = (trailH[trail - 1] - trailH[first]) / (trailT[trail - 1] - trailT[first]) * 1000;
                // Thrown: it rests at the hour where friction would leave it.
                bool thrown = Math.Abs(v) > 2;
                if (thrown) speed = M.Clamp(v, -70, 70);
                target = M.Clamp(M.Round(thrown ? hour + v * 0.32 : target), 0, CurrentDay().Last);
                mode = Mode.Fling;
                Frame(false);
                return;
            }
            if (!shifted)
            {
                // A click on the picture brings it back to now.
                if ((was == Hold.Move || was == Hold.Click) && !live) { returning = true; target = Math.Min(NowHour(), 23.999); mode = Mode.Fling; wordsStale = true; Frame(false); }
                return;
            }
            Remember();
            Settle(print.CardW);
            Frame(true);
            Present(new Native.RECT(), true);
            set.Save();
            Watch();
        }
        void Cursor()
        {
            Native.POINT p = Pointer();
            int gx, gy, x = p.X - cardX, y = p.Y - cardY;
            Grip(x, y, out gx, out gy);
            if (hold == Hold.Size) { gx = gripX; gy = gripY; }
            else if (hold != Hold.None) gx = gy = 0;
            Point(gx, gy, OnHours(y) || !live);
        }

        // ---- the menu ----
        static readonly int[] Sizes = { 276, 414, 552, 828 };
        static readonly string[] SizeNames = { "&Small", "&Medium", "&Large", "&Extra large" };
        /// <summary>One line of the menu. Without a text it is a rule; from 100 on it is a size.</summary>
        struct Entry
        {
            public int Id; public string Text; public bool On, Grey;
            public Entry(int id, string text, bool on, bool grey) { Id = id; Text = text; On = on; Grey = grey; }
        }
        List<Entry> Entries(bool starts)
        {
            List<Entry> m = new List<Entry>();
            if (Outdated) { m.Add(new Entry(14, "&Update available: " + Update.Clean(set.Latest), false, false)); m.Add(new Entry(0, null, false, false)); }
            int largest = Largest(WorkArea(cardX, cardY, print.CardW, print.CardH));
            for (int i = 0; i < Sizes.Length; i++) m.Add(new Entry(100 + i, SizeNames[i] + "\t" + Sizes[i] + " px", print.CardW == Sizes[i], Sizes[i] > largest));
            m.Add(new Entry(1, "Big numbers: &temperature", !set.BigTime, false));
            m.Add(new Entry(2, "Big numbers: t&ime", set.BigTime, false));
            m.Add(new Entry(0, null, false, false));
            m.Add(new Entry(3, "&Fahrenheit", set.Fahrenheit, false));
            m.Add(new Entry(4, "&24-hour clock", set.Clock24, false));
            m.Add(new Entry(5, "Change &city\u2026", false, false));
            m.Add(new Entry(6, "&Refresh the forecast", false, set.City.Length == 0));
            m.Add(new Entry(0, null, false, false));
            m.Add(new Entry(7, "Always on to&p", set.OnTop, false));
            m.Add(new Entry(8, "Loc&k position and size", set.Locked, false));
            m.Add(new Entry(9, "&Animation", set.Animate, false));
            m.Add(new Entry(13, "&Match my wallpaper", set.Match, false));
            m.Add(new Entry(10, Settings.START, starts, false));
            m.Add(new Entry(0, null, false, false));
            m.Add(new Entry(15, "Check for up&dates", set.Updates, false));
            m.Add(new Entry(11, "A&bout", false, false));
            m.Add(new Entry(12, "E&xit", false, false));
            return m;
        }
        const string ABOUT = "Pixel Weather for " + Settings.SYSTEM + " " + Update.VERSION + "\n\nPixel scene based on \u201cPixel weather\u201d by chatcn (chatcn.dev).\nWeather data by Open-Meteo.com (CC BY 4.0).\nType: Hedvig Letters Sans (SIL Open Font License).";
        void Do(int id, bool starts)
        {
            if (id >= 100 && id < 100 + Sizes.Length)
            {
                int w = Sizes[id - 100];
                // It grows from its middle.
                set.X = cardX + (print.CardW - w) / 2;
                set.Y = cardY + (print.CardH - Presenter.HeightFor(w)) / 2;
                Settle(w);
                Frame(true);
            }
            switch (id)
            {
                case 0: return;
                case 1: set.BigTime = false; temp = Math.Round(CurrentDay().Temp(hour)); break;
                case 2: set.BigTime = true; break;
                case 3: set.Fahrenheit = !set.Fahrenheit; break;
                case 4: set.Clock24 = !set.Clock24; break;
                case 5: ChooseCity(); return;
                case 6: fetchAt = 0; Watch(); return;
                case 7: set.OnTop = !set.OnTop; raised = false; Layer(); break;
                case 8: set.Locked = !set.Locked; break;
                case 9: set.Animate = !set.Animate; break;
                case 13: set.Match = !set.Match; ReadWallpaper(); break;
                case 10: Settings.StartsItself = !starts; return;
                case 11:
                    About(ABOUT);
                    return;
                case 14: Browse(Update.PAGE); return;
                case 15:
                    set.Updates = !set.Updates;
                    if (set.Updates) { set.Checked = 0; askAt = 0; }
                    break;
                case 12: set.Save(); Quit(); return;
            }
            wordsStale = true;
            set.Save();
            Frame(true);
            Watch();
        }
        /// <summary>Another place was chosen.</summary>
        void Take(Place place, bool starts)
        {
            set.City = place.Name; set.Lat = place.Lat; set.Lon = place.Lon;
            if (starts != Settings.StartsItself) Settings.StartsItself = starts;
            set.Save();
            forecast = null; day = null; trouble = null; fetching = false; misses = 0; fetchNo++; fetchAt = 0; live = true; wordsStale = true;
            Frame(true);
            Fetch();
        }

        // ---- what the system tells ----
        void ScreensChanged()
        {
            if (hold != Hold.None) return;
            Settle(print.CardW);
            Frame(true);
            Present(new Native.RECT(), true);
            Layer();
        }
        /// <summary>The program was started a second time.</summary>
        void ComeForward()
        {
            Settle(print.CardW); Frame(true); Present(new Native.RECT(), true);
            if (!set.OnTop) { raised = true; raisedUntil = Now + 4000; Layer(); }
            if (set.City.Length == 0) ChooseCity();
        }
        void Woken() { if (forecast != null && (DateTime.UtcNow - forecast.Fetched).TotalMinutes > 20) fetchAt = Now + 5000; }
    }
}
