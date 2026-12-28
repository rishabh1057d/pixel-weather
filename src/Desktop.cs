// What the widget needs of Windows: a layered window, its menu, and what the desktop is doing.
// linux/Desktop.cs is its twin.
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PixelWeather
{
    sealed unsafe partial class WidgetWindow : NativeWindow
    {
        public const int WM_SHOW_YOURSELF = 0x8002;
        const int WM_FORECAST = 0x8001;
        const int FRAME = 1, WATCH = 2, AGAIN = 3;
        const uint SWP_QUIET = 0x0001 | 0x0002 | 0x0010; // no size, no move, no activate
        static readonly IntPtr TOPMOST = (IntPtr)(-1), BOTTOM = (IntPtr)1;
        Native.WinEventProc onForeground; // kept, so it is not collected

        void Open()
        {
            CreateParams cp = new CreateParams();
            cp.Caption = TITLE;
            cp.Style = unchecked((int)0x80000000);
            cp.ExStyle = 0x80000 | 0x80 | 0x8000000; // layered, no taskbar button, never takes the focus
            CreateHandle(cp);
            onForeground = delegate
            {
                if (menuOpen) return;
                Watch();
                // The windows may change places just after the focus does.
                again = 4; Native.SetTimer(Handle, (IntPtr)AGAIN, 50, IntPtr.Zero);
            };
            Native.SetWinEventHook(3, 3, IntPtr.Zero, onForeground, 0, 0, 0);
            Native.WTSRegisterSessionNotification(Handle, 0);
            Guid display = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
            Native.RegisterPowerSettingNotification(Handle, ref display, 0);
            Native.SetTimer(Handle, (IntPtr)WATCH, 1000, IntPtr.Zero);
        }
        int again;
        void Appear() { Native.ShowWindow(Handle, 8); }
        void Quit() { DestroyHandle(); Application.ExitThread(); }
        /// <summary>Has Arrived() called, from another thread.</summary>
        void Wake() { Native.PostMessage(Handle, WM_FORECAST, IntPtr.Zero, IntPtr.Zero); }
        void Tick(int ms)
        {
            if (ms == 0) Native.KillTimer(Handle, (IntPtr)FRAME);
            else Native.SetTimer(Handle, (IntPtr)FRAME, (uint)ms, IntPtr.Zero);
        }
        void Present(Native.RECT dirty, bool place)
        {
            Native.UPDATELAYEREDWINDOWINFO u = new Native.UPDATELAYEREDWINDOWINFO();
            Native.POINT at = new Native.POINT(cardX - print.Margin, cardY - print.Margin), zero = new Native.POINT(0, 0);
            Native.SIZE size = new Native.SIZE(print.Width, print.Height);
            Native.BLENDFUNCTION b = new Native.BLENDFUNCTION();
            b.Alpha = 255; b.Format = 1;
            u.Size = sizeof(Native.UPDATELAYEREDWINDOWINFO);
            u.SrcDC = print.Picture.DC; u.Src = (IntPtr)(&zero); u.SizePtr = (IntPtr)(&size); u.Dst = (IntPtr)(&at); u.Blend = (IntPtr)(&b); u.Flags = 2;
            if (!place && presentedW == print.Width) u.Dirty = (IntPtr)(&dirty);
            presentedW = print.Width;
            Native.UpdateLayeredWindowIndirect(Handle, &u);
        }
        int presentedW;

        void ReadSystem()
        {
            // "Animation effects" in Windows' accessibility settings.
            int on;
            systemStill = Native.SystemParametersInfo(0x1042, 0, out on, 0) && on == 0;
            ReadPower();
        }

        static bool IsDesktop(string c) { return c == "Progman" || c == "WorkerW"; }
        /// <summary>Whether other windows hide the whole card, and whether the desktop itself lies over it.</summary>
        bool IsCovered(out bool underDesktop)
        {
            underDesktop = false;
            IntPtr left = Native.CreateRectRgn(cardX, cardY, cardX + print.CardW, cardY + print.CardH), other = Native.CreateRectRgn(0, 0, 0, 0);
            bool gone = false;
            IntPtr w = Handle, front = Native.GetForegroundWindow();
            for (int guard = 0; guard < 2000 && (w = Native.GetWindow(w, 3)) != IntPtr.Zero; guard++)
            {
                if (!Native.IsWindowVisible(w) || Native.IsIconic(w)) continue;
                bool desk = IsDesktop(Native.ClassOf(w));
                if (!desk && !Solid(w, front)) continue;
                int cloaked;
                if (Native.DwmGetWindowAttribute(w, 14, out cloaked, 4) == 0 && cloaked != 0) continue;
                Native.RECT r;
                if (Native.DwmGetWindowAttribute(w, 9, out r, 16) != 0 && !Native.GetWindowRect(w, out r)) continue;
                if (r.R <= cardX || r.L >= cardX + print.CardW || r.B <= cardY || r.T >= cardY + print.CardH) continue;
                if (desk)
                {
                    // What it hides itself does not count: only what is above it.
                    underDesktop = true; gone = false;
                    Native.SetRectRgn(left, cardX, cardY, cardX + print.CardW, cardY + print.CardH);
                    continue;
                }
                if (gone) continue;
                // One that is cut to a shape hides no more than that.
                Native.RECT whole;
                if (Native.GetWindowRgn(w, other) > 0 && Native.GetWindowRect(w, out whole)) Native.OffsetRgn(other, whole.L, whole.T);
                else Native.SetRectRgn(other, r.L, r.T, r.R, r.B);
                if (Native.CombineRgn(left, left, other, 4) == 1) gone = true;
            }
            Native.DeleteObject(left);
            Native.DeleteObject(other);
            return gone;
        }
        /// <summary>
        /// Whether a window hides what is under it, as far as can be told. See-through ones do not. Helpers, such as those of
        /// graphics cards and screen recorders, may lie unseen over the whole screen, so they do not count either, and what is
        /// always on top, as some games are, does only while it is in use.
        /// </summary>
        static bool Solid(IntPtr w, IntPtr front)
        {
            int ex = Native.GetWindowLong(w, -20);
            return (ex & (0x80000 | 0x20 | 0x80 | 0x8000000)) == 0 && (w == front || (ex & 8) == 0);
        }
        /// <summary>A film, a game or a page in full screen: no title bar, and all of a screen.</summary>
        bool FillsScreen(IntPtr w)
        {
            Native.RECT r;
            if (w == IntPtr.Zero || w == Handle || (Native.GetWindowLong(w, -16) & 0xC00000) == 0xC00000 || !Native.GetWindowRect(w, out r)) return false;
            Native.MONITORINFO mi = new Native.MONITORINFO();
            mi.Size = Marshal.SizeOf(typeof(Native.MONITORINFO));
            if (!Native.GetMonitorInfo(Native.MonitorFromRect(ref r, 2), ref mi)) return false;
            return r.L <= mi.Monitor.L && r.T <= mi.Monitor.T && r.R >= mi.Monitor.R && r.B >= mi.Monitor.B;
        }
        bool ShowsDesktop() { string front = Native.ClassOf(Native.GetForegroundWindow()); return IsDesktop(front) || front == "Shell_TrayWnd"; }
        IntPtr film;
        /// <summary>
        /// Looked up here, window by window. Windows has an answer of its own, but that one is also yes for a helper that
        /// nobody sees, and then the picture would stand still on an empty desktop.
        /// </summary>
        bool IsFullScreen()
        {
            IntPtr front = Native.GetForegroundWindow();
            if (IsFilm(front, front)) { film = front; return true; }
            // It goes on while something on another screen is used.
            if (film != IntPtr.Zero && ScreenOf(front) != ScreenOf(film) && IsFilm(film, film)) return true;
            film = IntPtr.Zero;
            return false;
        }
        bool IsFilm(IntPtr w, IntPtr front)
        {
            return Native.IsWindowVisible(w) && !Native.IsIconic(w) && Solid(w, front) && !IsDesktop(Native.ClassOf(w)) && FillsScreen(w);
        }
        static IntPtr ScreenOf(IntPtr w)
        {
            Native.RECT r;
            return Native.GetWindowRect(w, out r) ? Native.MonitorFromRect(ref r, 2) : IntPtr.Zero;
        }
        /// <summary>Whether what fills a screen fills another one. On this one it would hide the card, and that is seen to already.</summary>
        bool FilmElsewhere() { return fullScreen && ScreenOf(film) != ScreenOf(Handle); }
        void ReadPower()
        {
            Native.POWERSTATUS p;
            saver = Native.GetSystemPowerStatus(out p) && p.Saver == 1;
        }
        /// <summary>On Windows it is enough to be right above the desktop.</summary>
        static readonly bool LIFTS = false;
        void Layer()
        {
            bool top = (set.OnTop && !fullScreen) || raised;
            if (!Native.SetWindowPos(Handle, top ? TOPMOST : Perch(), 0, 0, 0, 0, SWP_QUIET) && !top)
                Native.SetWindowPos(Handle, BOTTOM, 0, 0, 0, 0, SWP_QUIET);
            if (top || !Sunk()) return;
            // While another program has the focus, Windows may refuse the first place below the windows that are
            // always on top. By way of being one of them for a moment it is always given.
            rising = true;
            Native.SetWindowPos(Handle, TOPMOST, 0, 0, 0, 0, SWP_QUIET);
            rising = false;
            Native.SetWindowPos(Handle, Perch(), 0, 0, 0, 0, SWP_QUIET);
            // That too may be refused, without a word, as while the desktop's menu is open. Then the desktop goes below instead.
            for (int i = 0; i < 4; i++)
            {
                IntPtr desk = DesktopAbove();
                if (desk == IntPtr.Zero) break;
                Native.SetWindowPos(desk, Handle, 0, 0, 0, 0, SWP_QUIET | 0x4000 | 0x0200); // does not wait for it, nor move what it owns
                for (int ms = 0; ms < 5 && DesktopAbove() == desk; ms++) System.Threading.Thread.Sleep(1);
            }
        }
        bool rising;
        /// <summary>The nearest desktop that is still above it, if any.</summary>
        IntPtr DesktopAbove()
        {
            IntPtr w = Handle;
            for (int guard = 0; guard < 5000 && (w = Native.GetWindow(w, 3)) != IntPtr.Zero; guard++) if (IsDesktopHere(w)) return w;
            return IntPtr.Zero;
        }
        bool Sunk() { return DesktopAbove() != IntPtr.Zero; }
        /// <summary>
        /// The place right above the desktop, as what to be put behind. The bottom is not enough: on some PCs, such as
        /// those with a slide show for a wallpaper, the desktop is a window that comes up when it is clicked.
        /// </summary>
        IntPtr Perch()
        {
            IntPtr before = IntPtr.Zero, w = Native.GetWindow(Handle, 0);
            for (int guard = 0; guard < 5000 && w != IntPtr.Zero; guard++, w = Native.GetWindow(w, 2))
            {
                if (w == Handle) continue;
                if (IsDesktopHere(w))
                {
                    if (before != IntPtr.Zero && (Native.GetWindowLong(before, -20) & 8) == 0) return before;
                    // Only windows that are always on top are above it: the first place below those.
                    return (Native.GetWindowLong(Handle, -20) & 8) != 0 ? (IntPtr)(-2) : IntPtr.Zero;
                }
                before = w;
            }
            return BOTTOM;
        }
        bool IsDesktopHere(IntPtr w)
        {
            Native.RECT r;
            return Native.IsWindowVisible(w) && IsDesktop(Native.ClassOf(w)) && Native.GetWindowRect(w, out r)
                && r.R > cardX && r.L < cardX + print.CardW && r.B > cardY && r.T < cardY + print.CardH;
        }
        /// <summary>Whether another window has come between it and the desktop, as when the desktop went back down.</summary>
        bool Adrift()
        {
            IntPtr w = Handle;
            for (int guard = 0; guard < 5000 && (w = Native.GetWindow(w, 2)) != IntPtr.Zero; guard++)
            {
                if (!Native.IsWindowVisible(w)) continue;
                return !IsDesktop(Native.ClassOf(w));
            }
            return false;
        }

        Native.RECT WorkArea(int x, int y, int w, int h)
        {
            Native.RECT r = new Native.RECT(x, y, x + w, y + h);
            Native.MONITORINFO mi = new Native.MONITORINFO();
            mi.Size = Marshal.SizeOf(typeof(Native.MONITORINFO));
            Native.GetMonitorInfo(Native.MonitorFromRect(ref r, 2), ref mi);
            return mi.Work;
        }

        // ---- the hand ----
        static Native.POINT Pointer() { Native.POINT p; Native.GetCursorPos(out p); return p; }
        void Capture(bool on) { if (on) Native.SetCapture(Handle); else Native.ReleaseCapture(); }
        void Shift() { Native.SetWindowPos(Handle, IntPtr.Zero, cardX - print.Margin, cardY - print.Margin, 0, 0, 0x0001 | 0x0004 | 0x0010); }
        /// <summary>The pointer's shape: over an edge, over something to press, or over nothing.</summary>
        static void Point(int gx, int gy, bool hand)
        {
            int id = gx != 0 && gy != 0 ? (gx == gy ? 32642 : 32643) : gx != 0 ? 32644 : gy != 0 ? 32645 : hand ? 32649 : 32512;
            Native.SetCursor(Native.LoadCursor(IntPtr.Zero, (IntPtr)id));
        }
        void Menu()
        {
            const uint CHECK = 8, GREY = 1, LINE = 0x800, SUB = 0x10;
            Native.POINT p = Pointer();
            IntPtr m = Native.CreatePopupMenu(), size = Native.CreatePopupMenu();
            bool starts = Settings.StartsItself;
            foreach (Entry e in Entries(starts))
            {
                if (e.Id == 100) Native.AppendMenu(m, SUB, size, "&Size");
                if (e.Text == null) Native.AppendMenu(m, LINE, IntPtr.Zero, null);
                else Native.AppendMenu(e.Id >= 100 ? size : m, (e.On ? CHECK : 0) | (e.Grey ? GREY : 0), (IntPtr)e.Id, e.Text);
            }
            Native.SetForegroundWindow(Handle);
            menuOpen = true;
            int id = Native.TrackPopupMenuEx(m, 0x100 | 0x2, p.X, p.Y, Handle, IntPtr.Zero);
            menuOpen = false;
            Native.DestroyMenu(m);
            Do(id, starts);
        }
        static void About(string text) { MessageBox.Show(text, "Pixel Weather", MessageBoxButtons.OK); }
        static void Browse(string page)
        {
            try { using (System.Diagnostics.Process.Start(page)) { } }
            catch (System.ComponentModel.Win32Exception) { About("The new version is here:\n" + page); }
        }
        bool asking;
        public void ChooseCity()
        {
            if (asking) return;
            asking = true;
            try
            {
                using (SetupDialog d = new SetupDialog(set.City, Settings.StartsItself))
                    if (d.ShowDialog() == DialogResult.OK && d.Chosen != null) Take(d.Chosen, d.StartWithWindows);
            }
            finally { asking = false; }
        }

        // ---- messages ----
        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x113:
                    if ((int)m.WParam == FRAME) { Frame(false); return; }
                    if ((int)m.WParam == AGAIN && (--again <= 0 || menuOpen)) Native.KillTimer(Handle, (IntPtr)AGAIN);
                    if (!menuOpen || (int)m.WParam == WATCH) Watch();
                    return;
                case 0x20: Cursor(); m.Result = (IntPtr)1; return;
                case 0x21: m.Result = (IntPtr)3; return; // a click does not take the focus
                case 0x201: Down(); return;
                case 0x200: Move(); return;
                case 0x202: Up(); return;
                case 0x215: Up(); return;
                case 0x205: Menu(); return;
                case 0x46: // it stays on the desktop, whoever clicks it
                    if (!set.OnTop && !raised && !rising)
                    {
                        Native.WINDOWPOS* p = (Native.WINDOWPOS*)m.LParam;
                        p->After = Perch();
                        p->Flags &= ~4u;
                    }
                    break;
                case 0x7E: // the screens changed
                    ScreensChanged();
                    break;
                case 0x1A: ReadSystem(); wallAt = Now + 500; break; // the wallpaper too, once Windows has put it in place
                case 0x2B1: // locked, unlocked
                    if ((int)m.WParam == 7) { locked = true; Pace(0); }
                    else if ((int)m.WParam == 8) { locked = false; Watch(); }
                    break;
                case 0x218:
                    if ((int)m.WParam == 0x12) Woken();
                    else if ((int)m.WParam == 0x8013)
                    {
                        // The guid, a length, then 0 for a display that is off.
                        displayOff = Marshal.ReadInt32(m.LParam, 20) == 0;
                        if (displayOff) Pace(0); else Watch();
                    }
                    break;
                case WM_FORECAST: Arrived(); return;
                case WM_SHOW_YOURSELF:
                    ComeForward();
                    return;
            }
            base.WndProc(ref m);
        }
    }
}
