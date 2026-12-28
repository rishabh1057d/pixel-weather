// What the widget needs of Linux: a window without a frame on the desktop's layer, and what the desktop
// is doing. src/Desktop.cs is its twin.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace PixelWeather
{
    sealed unsafe partial class WidgetWindow
    {
        IntPtr window, gc, colours; bool alpha, composited, unmanaged, mapped, partOfDesktop, ended, bus = true; IntPtr busLine;
        int wakeIn, wakeOut; int tick; double tickAt, watchAt; DateTime seen = DateTime.UtcNow;
        Child menuChild, askChild; bool menuStarts;
        int shapedW; bool shapedAlpha;

        // ---- the window ----
        void Open()
        {
            Native.VisualInfo v;
            // One with see-through pixels, for the shadow and the round corners.
            alpha = Native.XMatchVisualInfo(X.Display, X.Screen, 32, 4, out v) != 0;
            if (!alpha) { v.Visual = Native.XDefaultVisual(X.Display, X.Screen); v.Depth = Native.XDefaultDepth(X.Display, X.Screen); }
            Surface.Display = X.Display; Surface.Visual = v.Visual; Surface.Depth = v.Depth;
            colours = Native.XCreateColormap(X.Display, X.Root, v.Visual, 0);
            Native.SetAttributes a = new Native.SetAttributes();
            a.Colormap = colours; a.BitGravity = 1;
            // Buttons, the pointer, leaving, exposure, structure.
            a.Events = 1 << 2 | 1 << 3 | 1 << 6 | 1 << 4 | 1 << 15 | 1 << 17;
            // No background, so that nothing flashes before the picture is there.
            window = Native.XCreateWindow(X.Display, X.Root, 0, 0, 100, 100, 0, v.Depth, 1, v.Visual, 1 << 0 | 1 << 3 | 1 << 4 | 1 << 11 | 1 << 13, ref a);
            gc = Native.XCreateGC(X.Display, window, 0, IntPtr.Zero);
            Native.XStoreName(X.Display, window, "Pixel Weather");
            X.SetText(window, "_NET_WM_NAME", "UTF8_STRING", "Pixel Weather");
            X.SetText(window, "WM_CLASS", "STRING", "pixelweather\0PixelWeather\0");
            X.Set(window, "_NET_WM_PID", "CARDINAL", Native.getpid());
            X.Set(window, "WM_PROTOCOLS", "ATOM", (long)X.Atom("WM_DELETE_WINDOW"));
            manager = Manager();
            X.Set(window, "_MOTIF_WM_HINTS", "_MOTIF_WM_HINTS", 2, 0, 0, 0, 0);
            X.Set(window, "WM_HINTS", "WM_HINTS", 1 | 2, 0, 1, 0, 0, 0, 0, 0, 0);
            X.Set(window, "_NET_WM_USER_TIME", "CARDINAL", 0);
            Native.XSetSelectionOwner(X.Display, X.Atom(Program.Single), window, 0);
            // The root tells of the active window, of the windows' order, and of the screens' sizes.
            Native.XSelectInput(X.Display, X.Root, 1 << 22 | 1 << 17);
            int* p = stackalloc int[2];
            Native.pipe2(p, 0x80000 | 0x800);
            wakeIn = p[0]; wakeOut = p[1];
            watchAt = Now + 1000;
        }
        /// <summary>The name of the window manager.</summary>
        static string Manager()
        {
            long w = X.First(X.Root, "_NET_SUPPORTING_WM_CHECK", 0);
            return w == 0 ? "" : X.Text((IntPtr)w, "_NET_WM_NAME");
        }
        void Appear() { Place(); States(); Native.XMapWindow(X.Display, window); mapped = true; Native.XFlush(X.Display); }
        void Quit() { Native.XDestroyWindow(X.Display, window); Native.XSync(X.Display, 0); ended = true; }
        /// <summary>Has Arrived() called, from another thread.</summary>
        void Wake() { byte b = 1; Native.write(wakeOut, &b, 1); }
        void Tick(int ms) { tick = ms; tickAt = Now + ms; }

        /// <summary>Where and how large it is. The window manager is asked to leave it there.</summary>
        void Place()
        {
            int x = cardX - print.Margin, y = cardY - print.Margin;
            // Position and size as the user's own, both kept as they are, and counted from the window itself.
            long* h = stackalloc long[18];
            for (int i = 0; i < 18; i++) h[i] = 0;
            h[0] = 1 | 2 | 4 | 8 | 16 | 32 | 512;
            int* n = (int*)(h + 1);
            n[0] = x; n[1] = y; n[2] = print.Width; n[3] = print.Height;
            n[4] = n[6] = print.Width; n[5] = n[7] = print.Height;
            n[16] = 10; // static gravity
            Native.XSetNormalHints(X.Display, window, h);
            Native.XMoveResizeWindow(X.Display, window, x, y, (uint)print.Width, (uint)print.Height);
        }
        void Shift() { Native.XMoveWindow(X.Display, window, cardX - print.Margin, cardY - print.Margin); Native.XFlush(X.Display); }

        /// <summary>With a compositor only the card takes clicks. Without one there is no half-transparent shadow: the window is cut to the card.</summary>
        void Shape()
        {
            composited = alpha && Native.XGetSelectionOwner(X.Display, X.Atom("_NET_WM_CM_S" + X.Screen)) != IntPtr.Zero;
            if (shapedW == print.CardW && shapedAlpha == composited) return;
            shapedW = print.CardW; shapedAlpha = composited;
            Native.XRect[] r = new Native.XRect[print.CardH];
            for (int y = 0; y < r.Length; y++)
            {
                int q = print.Inset(y);
                r[y].X = (short)q; r[y].Y = (short)y; r[y].W = (ushort)(print.CardW - 2 * q); r[y].H = 1;
            }
            fixed (Native.XRect* p = r)
            {
                Native.XRect whole = Rect(0, 0, print.CardW, print.CardH);
                Native.XShapeCombineRectangles(X.Display, window, 2, print.Margin, print.Margin, &whole, 1, 0, 3);
                if (composited) Native.XShapeCombineMask(X.Display, window, 0, 0, 0, IntPtr.Zero, 0);
                else Native.XShapeCombineRectangles(X.Display, window, 0, print.Margin, print.Margin, p, r.Length, 0, 3);
            }
        }
        int presentedW;
        void Present(Native.RECT dirty, bool place)
        {
            if (place || presentedW != print.Width) { presentedW = print.Width; Place(); Shape(); dirty = new Native.RECT(0, 0, print.Width, print.Height); }
            print.Picture.Put(window, gc, dirty);
        }

        // ---- its layer ----
        string manager;
        /// <summary>What kind of window it says it is. Without a frame, a taskbar button and the keyboard, whichever it is.</summary>
        void Kind(bool top)
        {
            // GNOME slides from one workspace to the next with whatever is on all of them drawn over every other window,
            // even what is to stay below. Only the desktop itself stays behind, so there it is a part of that.
            partOfDesktop = manager == "GNOME Shell" && !top;
            if (partOfDesktop) X.Set(window, "_NET_WM_WINDOW_TYPE", "ATOM", (long)X.Atom("_NET_WM_WINDOW_TYPE_DESKTOP"));
            // Weston, which is what WSL shows its windows with, puts small helper windows out of sight, so there it is an ordinary one.
            else if (manager == "Weston WM") X.Set(window, "_NET_WM_WINDOW_TYPE", "ATOM", (long)X.Atom("_NET_WM_WINDOW_TYPE_NORMAL"));
            else X.Set(window, "_NET_WM_WINDOW_TYPE", "ATOM", (long)X.Atom("_NET_WM_WINDOW_TYPE_UTILITY"), (long)X.Atom("_NET_WM_WINDOW_TYPE_NORMAL"));
        }
        void States()
        {
            bool top = (set.OnTop && !fullScreen) || raised;
            Kind(top);
            X.Set(window, "_NET_WM_STATE", "ATOM", (long)X.Atom(top ? "_NET_WM_STATE_ABOVE" : "_NET_WM_STATE_BELOW"),
                (long)X.Atom("_NET_WM_STATE_STICKY"), (long)X.Atom("_NET_WM_STATE_SKIP_TASKBAR"), (long)X.Atom("_NET_WM_STATE_SKIP_PAGER"));
            X.Set(window, "_NET_WM_DESKTOP", "CARDINAL", 0xffffffff);
        }
        /// <summary>Its window manager keeps it below the others by itself.</summary>
        static bool Adrift() { return false; }
        /// <summary>Whether it has to be always on top to be seen over a lifted desktop.</summary>
        static readonly bool LIFTS = true;
        void Layer()
        {
            if (!mapped) return;
            // While the desktop is shown every ordinary window is hidden. It goes with the desktop then,
            // as a window that the manager has no hand in.
            bool over = raised && ShowsDesktop();
            if (over != unmanaged)
            {
                unmanaged = over;
                Native.XWithdrawWindow(X.Display, window, X.Screen);
                Native.XSync(X.Display, 0);
                Native.SetAttributes a = new Native.SetAttributes();
                a.Override = over ? 1 : 0;
                Native.XChangeWindowAttributes(X.Display, window, 1 << 9, ref a);
                Place();
                if (!over) States();
                Native.XMapWindow(X.Display, window);
                Native.XFlush(X.Display);
                return;
            }
            if (unmanaged) return;
            bool top = (set.OnTop && !fullScreen) || raised;
            Kind(top);
            const long TO_MANAGER = 1 << 19 | 1 << 20;
            X.Send(X.Root, window, "_NET_WM_STATE", TO_MANAGER, 0, (long)X.Atom(top ? "_NET_WM_STATE_BELOW" : "_NET_WM_STATE_ABOVE"), 0, 1);
            X.Send(X.Root, window, "_NET_WM_STATE", TO_MANAGER, 1, (long)X.Atom(top ? "_NET_WM_STATE_ABOVE" : "_NET_WM_STATE_BELOW"), 0, 1);
            // As a part of the desktop it is under all programs anyway, but has to be over the desktop's icons to be clicked.
            if (top || partOfDesktop) Native.XRaiseWindow(X.Display, window); else Native.XLowerWindow(X.Display, window);
            Native.XFlush(X.Display);
        }
        bool ShowsDesktop() { return X.First(X.Root, "_NET_SHOWING_DESKTOP", 0) == 1; }
        static bool IsHidden(IntPtr w, long desk)
        {
            long on = X.First(w, "_NET_WM_DESKTOP", -1);
            return X.Has(w, "_NET_WM_STATE", "_NET_WM_STATE_HIDDEN") || (on >= 0 && on != 0xffffffff && desk >= 0 && on != desk);
        }
        /// <summary>Whether other windows hide the whole card, and whether the shown desktop does.</summary>
        bool IsCovered(out bool underDesktop)
        {
            bool desktop = ShowsDesktop();
            underDesktop = !unmanaged && !partOfDesktop && desktop;
            if (unmanaged || raised || (partOfDesktop && desktop)) return false;
            long[] order = X.Get(X.Root, "_NET_CLIENT_LIST_STACKING"); // from the lowest up
            int me = Array.IndexOf(order, (long)window);
            if (me < 0) return false;
            long desk = X.First(X.Root, "_NET_CURRENT_DESKTOP", -1);
            IntPtr left = Native.XCreateRegion(), other;
            Native.XRect card = Rect(cardX, cardY, print.CardW, print.CardH);
            Native.XUnionRectWithRegion(ref card, left, left);
            bool gone = false;
            for (int i = order.Length - 1; i > me && !gone; i--)
            {
                IntPtr w = (IntPtr)order[i], child; Native.Attributes a; int x, y;
                if (Native.XGetWindowAttributes(X.Display, w, out a) == 0 || a.MapState != 2) continue;
                Native.XTranslateCoordinates(X.Display, w, X.Root, 0, 0, out x, out y, out child);
                long[] f = X.Get(w, "_NET_FRAME_EXTENTS"); // left, right, top, bottom
                if (f.Length < 4) f = new long[4];
                if (x - f[0] >= cardX + print.CardW || x + a.Width + f[1] <= cardX || y - f[2] >= cardY + print.CardH || y + a.Height + f[3] <= cardY) continue;
                if (IsHidden(w, desk) || X.Has(w, "_NET_WM_WINDOW_TYPE", "_NET_WM_WINDOW_TYPE_DESKTOP")) continue;
                long[] solid;
                if (a.Depth != 32) solid = new long[] { -f[0], -f[2], a.Width + f[0] + f[1], a.Height + f[2] + f[3] };
                else solid = X.Get(w, "_NET_WM_OPAQUE_REGION"); // see-through ones hide only what they say they do
                other = Native.XCreateRegion();
                for (int k = 0; k + 3 < solid.Length; k += 4)
                {
                    Native.XRect r = Rect(x + solid[k], y + solid[k + 1], solid[k + 2], solid[k + 3]);
                    Native.XUnionRectWithRegion(ref r, other, other);
                }
                Native.XSubtractRegion(left, other, left);
                Native.XDestroyRegion(other);
                gone = Native.XEmptyRegion(left) != 0;
            }
            Native.XDestroyRegion(left);
            return gone;
        }
        static Native.XRect Rect(long x, long y, long w, long h)
        {
            Native.XRect r = new Native.XRect();
            long x0 = Math.Clamp(x, -32000, 32000), y0 = Math.Clamp(y, -32000, 32000);
            r.X = (short)x0; r.Y = (short)y0;
            r.W = (ushort)Math.Clamp(x + w - x0, 0, 64000); r.H = (ushort)Math.Clamp(y + h - y0, 0, 64000);
            return r;
        }
        bool IsFullScreen()
        {
            IntPtr front = (IntPtr)X.First(X.Root, "_NET_ACTIVE_WINDOW", 0);
            return front != IntPtr.Zero && front != window && X.Has(front, "_NET_WM_STATE", "_NET_WM_STATE_FULLSCREEN") && !X.Has(front, "_NET_WM_WINDOW_TYPE", "_NET_WM_WINDOW_TYPE_DESKTOP");
        }

        bool FilmElsewhere() { return fullScreen; }

        // ---- the system ----
        void ReadSystem() { systemStill = Wallpaper.Still; ReadPower(); }
        void ReadPower()
        {
            const string PROFILE = "/sys/firmware/acpi/platform_profile";
            try { saver = File.Exists(PROFILE) && File.ReadAllText(PROFILE).StartsWith("low-power"); }
            catch (IOException) { saver = false; }
            catch (UnauthorizedAccessException) { saver = false; }
        }
        /// <summary>Whether the session is locked and whether the display is off.</summary>
        void ReadSession()
        {
            bool shut = false;
            if (bus)
                try
                {
                    int v = 0;
                    if (busLine == IntPtr.Zero && Native.sd_bus_default_system(out busLine) < 0) bus = false;
                    else if (Native.sd_bus_get_property_trivial(busLine, "org.freedesktop.login1", "/org/freedesktop/login1/session/auto", "org.freedesktop.login1.Session", "LockedHint", IntPtr.Zero, (byte)'b', out v) < 0) bus = false;
                    shut = bus && v != 0;
                }
                catch (DllNotFoundException) { bus = false; }
            int p, q; ushort level; byte on;
            bool off = Native.DPMSQueryExtension(X.Display, out p, out q) != 0 && Native.DPMSInfo(X.Display, out level, out on) != 0 && on != 0 && level != 0;
            locked = shut; displayOff = off;
            if (locked || displayOff) Pace(0);
        }
        Native.RECT WorkArea(int x, int y, int w, int h)
        {
            Native.RECT best = new Native.RECT(0, 0, Native.XDisplayWidth(X.Display, X.Screen), Native.XDisplayHeight(X.Display, X.Screen));
            try
            {
                int n; byte* m = (byte*)Native.XRRGetMonitors(X.Display, X.Root, 1, out n);
                double most = double.NegativeInfinity;
                for (int i = 0; m != null && i < n; i++)
                {
                    int* q = (int*)(m + i * 56);
                    Native.RECT r = new Native.RECT(q[5], q[6], q[5] + q[7], q[6] + q[8]);
                    // The one with the most of it, or else the nearest. A lone point at the start means the main one.
                    double ox = Math.Min(x + w, r.R) - Math.Max(x, r.L), oy = Math.Min(y + h, r.B) - Math.Max(y, r.T);
                    double much = ox > 0 && oy > 0 ? ox * oy : Math.Min(ox, 0) + Math.Min(oy, 0) - 1;
                    if (x == 0 && y == 0 && w == 1 && q[2] != 0) much = 1e12;
                    if (much > most) { most = much; best = r; }
                }
                if (m != null) Native.XRRFreeMonitors((IntPtr)m);
            }
            catch (DllNotFoundException) { }
            long[] a = X.Get(X.Root, "_NET_WORKAREA");
            int d = (int)X.First(X.Root, "_NET_CURRENT_DESKTOP", 0) * 4;
            if (d < 0 || d + 3 >= a.Length) d = 0;
            if (a.Length >= 4)
            {
                Native.RECT r = new Native.RECT(Math.Max(best.L, (int)a[d]), Math.Max(best.T, (int)a[d + 1]), Math.Min(best.R, (int)(a[d] + a[d + 2])), Math.Min(best.B, (int)(a[d + 1] + a[d + 3])));
                if (r.R - r.L > 200 && r.B - r.T > 200) best = r;
            }
            return best;
        }

        // ---- the hand ----
        static Native.POINT Pointer()
        {
            IntPtr root, child; int x, y, wx, wy; uint mask;
            Native.XQueryPointer(X.Display, X.Root, out root, out child, out x, out y, out wx, out wy, out mask);
            return new Native.POINT(x, y);
        }
        void Capture(bool on)
        {
            if (on) Native.XGrabPointer(X.Display, window, 0, 1 << 2 | 1 << 3 | 1 << 6, 1, 1, IntPtr.Zero, IntPtr.Zero, 0);
            else Native.XUngrabPointer(X.Display, 0);
            Native.XFlush(X.Display);
        }
        readonly Dictionary<uint, IntPtr> cursors = new Dictionary<uint, IntPtr>(); uint cursorIs = uint.MaxValue;
        /// <summary>The pointer's shape: over an edge, over something to press, or over nothing.</summary>
        void Point(int gx, int gy, bool hand)
        {
            uint id = gx < 0 ? (gy < 0 ? 134u : gy > 0 ? 12u : 70u) : gx > 0 ? (gy < 0 ? 136u : gy > 0 ? 14u : 96u) : gy < 0 ? 138u : gy > 0 ? 16u : hand ? 60u : 68u;
            if (id == cursorIs) return;
            cursorIs = id;
            IntPtr c;
            if (!cursors.TryGetValue(id, out c)) cursors[id] = c = Native.XCreateFontCursor(X.Display, id);
            Native.XDefineCursor(X.Display, window, c);
            Native.XFlush(X.Display);
        }

        // ---- the menu and the windows, which a helper shows ----
        void Menu()
        {
            if (menuChild != null) return;
            Native.POINT p = Pointer();
            menuStarts = Settings.StartsItself;
            List<string> a = new List<string>();
            a.Add("--menu"); a.Add(p.X.ToString(CultureInfo.InvariantCulture)); a.Add(p.Y.ToString(CultureInfo.InvariantCulture));
            foreach (Entry e in Entries(menuStarts)) a.Add(e.Id + (e.On ? "+" : "-") + (e.Grey ? "g" : "-") + e.Text);
            menuChild = new Child(a.ToArray());
            menuOpen = true;
        }
        void MenuDone()
        {
            string s = menuChild.End();
            menuChild = null; menuOpen = false;
            int id;
            if (s == null) { Program.Log(new IOException("The menu needs GTK 3, which did not start")); return; }
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out id)) Do(id, menuStarts);
        }
        static readonly List<Child> open = new List<Child>();
        static void About(string text) { if (open.Count == 0) open.Add(new Child("--about", text)); }
        static void Browse(string page) { open.Add(new Child("--open", page)); }
        public void ChooseCity()
        {
            if (askChild != null) return;
            askChild = new Child("--city", set.City, Settings.StartsItself ? "1" : "0");
        }
        void CityDone()
        {
            string s = askChild.End();
            askChild = null;
            if (s == null) { Program.Log(new IOException("Choosing a city needs GTK 3, which did not start")); return; }
            string[] v = s.Split('\n');
            if (v.Length < 4) return;
            Place p = new Place();
            p.Name = v[0]; p.Region = "";
            p.Lat = double.Parse(v[1], CultureInfo.InvariantCulture); p.Lon = double.Parse(v[2], CultureInfo.InvariantCulture);
            Take(p, v[3] == "1");
        }

        // ---- messages ----
        void Heard(ref Native.Event e)
        {
            switch (e.Type)
            {
                case 4: if (e.Button == 1) Down(); return;
                case 5: if (e.Button == 1) Up(); else if (e.Button == 3 && hold == Hold.None) Menu(); return;
                case 6: // only where it is now matters
                    Native.Event later;
                    while (Native.XCheckTypedWindowEvent(X.Display, window, 6, out later) != 0) { }
                    if (hold == Hold.None) Cursor(); else Move();
                    return;
                case 7: Cursor(); return;
                case 12: if (print.Picture != null) print.Picture.Put(window, gc, new Native.RECT(0, 0, print.Width, print.Height)); return;
                case 22:
                    if (e.Window == X.Root) { if (e.Changed == X.Root) ScreensChanged(); }
                    else if (e.Changed == window && hold == Hold.None && !unmanaged) Moved();
                    return;
                case 28:
                    if (e.Window != X.Root) return;
                    if (e.Atom == X.Atom("_NET_ACTIVE_WINDOW") || e.Atom == X.Atom("_NET_CLIENT_LIST_STACKING") || e.Atom == X.Atom("_NET_SHOWING_DESKTOP") || e.Atom == X.Atom("_NET_CURRENT_DESKTOP")) soon = true;
                    return;
                case 33:
                    if (e.Atom == X.Atom("_PIXELWEATHER_SHOW")) ComeForward();
                    else if (e.Atom == X.Atom("WM_PROTOCOLS") && (IntPtr)e.D0 == X.Atom("WM_DELETE_WINDOW")) { set.Save(); Quit(); }
                    return;
            }
        }
        bool soon;
        /// <summary>The window manager put it elsewhere: that is where it is, then.</summary>
        void Moved()
        {
            int x, y; IntPtr child; Native.Attributes a;
            // While a new size is on its way the old place says nothing.
            if (Native.XGetWindowAttributes(X.Display, window, out a) == 0 || a.Width != print.Width) return;
            if (Native.XTranslateCoordinates(X.Display, window, X.Root, 0, 0, out x, out y, out child) == 0) return;
            cardX = x + print.Margin; cardY = y + print.Margin;
        }

        public void Run()
        {
            Native.Poll* p = stackalloc Native.Poll[5];
            byte* b = stackalloc byte[64];
            while (!ended)
            {
                while (!ended && Native.XPending(X.Display) > 0) { Native.Event e; Native.XNextEvent(X.Display, out e); Heard(ref e); }
                if (ended) break;
                if (soon) { soon = false; Watch(); }
                double now = Now;
                if (now >= watchAt)
                {
                    watchAt = now + 1000;
                    // The clock went further than the time awake: it has slept.
                    DateTime at = DateTime.UtcNow;
                    if ((at - seen).TotalSeconds > 20) Woken();
                    seen = at;
                    ReadSession();
                    systemStill = Wallpaper.Still;
                    Shape();
                    Watch();
                }
                if (tick > 0 && Now >= tickAt) { tickAt = Math.Max(Now, tickAt + tick); Frame(false); }
                Native.XFlush(X.Display);
                if (Native.XPending(X.Display) > 0) continue;
                int n = 2;
                p[0].Fd = Native.XConnectionNumber(X.Display); p[1].Fd = wakeIn;
                Child m = menuChild, c = askChild, o = open.Count > 0 ? open[0] : null;
                if (m != null) p[n++].Fd = m.Fd;
                if (c != null) p[n++].Fd = c.Fd;
                if (o != null) p[n++].Fd = o.Fd;
                for (int i = 0; i < n; i++) { p[i].Events = 1; p[i].Got = 0; }
                double until = watchAt;
                if (tick > 0) until = Math.Min(until, tickAt);
                if (Native.poll(p, (ulong)n, Math.Max(0, (int)Math.Ceiling(until - Now))) <= 0) continue;
                if ((p[0].Got & 0x18) != 0) return; // the screen's server has gone
                if (p[1].Got != 0) { Native.read(wakeIn, b, 64); Arrived(); }
                n = 2;
                if (m != null && p[n++].Got != 0 && !m.Read()) MenuDone();
                if (c != null && p[n++].Got != 0 && !c.Read()) CityDone();
                if (o != null && p[n++].Got != 0 && !o.Read()) { o.End(); open.Clear(); }
            }
        }
    }
}
