// Whether the picture keeps moving while it can be seen, and rests while it cannot.
// Rest.exe WIDGET.exe DATA-FOLDER [0|1]   0: on the desktop, 1: always on top. Puts windows over the widget and over the whole screen: black for some seconds. About a minute.
using System; using System.Diagnostics; using System.Drawing; using System.Drawing.Imaging; using System.IO; using System.Runtime.InteropServices; using System.Text; using System.Threading; using System.Windows.Forms;
static class Rest {
  delegate IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l); delegate bool Each(IntPtr h, IntPtr l);
  [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] struct WC { public uint style; public Proc proc; public int a, b; public IntPtr inst, icon, cursor, back; public string menu, name; }
  [StructLayout(LayoutKind.Sequential)] struct R { public int L, T, Rt, B; }
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern ushort RegisterClass(ref WC c);
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string c, string t, uint s, int x, int y, int w, int h, IntPtr p, IntPtr m, IntPtr i, IntPtr l);
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
  [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h, int k, byte a, int f);
  [DllImport("user32")] static extern bool EnumWindows(Each f, IntPtr l); [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p);
  [DllImport("user32")] static extern bool GetWindowRect(IntPtr h, out R r); [DllImport("user32")] static extern bool PrintWindow(IntPtr h, IntPtr dc, int f);
  [DllImport("user32")] static extern bool DestroyWindow(IntPtr h); [DllImport("user32")] static extern int SetWindowRgn(IntPtr h, IntPtr r, bool d); [DllImport("gdi32")] static extern IntPtr CreateRectRgn(int l, int t, int r, int b);
  [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32")] static extern IntPtr GetForegroundWindow(); [DllImport("user32")] static extern IntPtr GetShellWindow();
  [DllImport("user32")] static extern void keybd_event(byte k, byte s, int f, IntPtr e); [DllImport("user32")] static extern bool SetProcessDPIAware();
  [DllImport("shell32")] static extern int SHQueryUserNotificationState(out int s);
  [DllImport("user32")] static extern IntPtr GetWindow(IntPtr h, uint c); [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32")] static extern bool IsIconic(IntPtr h); [DllImport("user32")] static extern int GetWindowLong(IntPtr h, int i);
  [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n); [DllImport("dwmapi")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int s);
  static int wrong; static IntPtr widget;
  static string Name(IntPtr h) { StringBuilder s = new StringBuilder(99); GetClassName(h, s, 99); uint p; GetWindowThreadProcessId(h, out p); string of = ""; try { of = Process.GetProcessById((int)p).ProcessName; } catch (ArgumentException) { } return s + "/" + of; }
  /// <summary>On a fault: who has the focus, and what lies over the widget, from the nearest up.</summary>
  static string Over() {
    R m, q; GetWindowRect(widget, out m); string o = "      front " + Name(GetForegroundWindow()) + "; over it:"; int c;
    for (IntPtr w = GetWindow(widget, 3); w != IntPtr.Zero; w = GetWindow(w, 3)) {
      if (!IsWindowVisible(w) || IsIconic(w) || !GetWindowRect(w, out q) || q.Rt <= m.L || q.L >= m.Rt || q.B <= m.T || q.T >= m.B) continue;
      if (DwmGetWindowAttribute(w, 14, out c, 4) == 0 && c != 0) continue;
      o += " " + Name(w) + " (" + GetWindowLong(w, -20).ToString("X") + " at " + q.L + "," + q.T + "," + q.Rt + "," + q.B + ")"; }
    return o; }
  static void Wait(int ms) { Stopwatch t = Stopwatch.StartNew(); while (t.ElapsedMilliseconds < ms) { Application.DoEvents(); Thread.Sleep(5); } }
  static void Front(IntPtr h) { keybd_event(0x88, 0, 0, IntPtr.Zero); keybd_event(0x88, 0, 2, IntPtr.Zero); SetForegroundWindow(h); }
  static int Picture() {
    R r; GetWindowRect(widget, out r); int w = r.Rt - r.L, h = r.B - r.T, sum = 17;
    using (Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
      using (Graphics g = Graphics.FromImage(b)) { IntPtr dc = g.GetHdc(); PrintWindow(widget, dc, 2); g.ReleaseHdc(dc); }
      BitmapData d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); int[] row = new int[w];
      for (int y = 0; y < h; y++) { Marshal.Copy(new IntPtr(d.Scan0.ToInt64() + y * d.Stride), row, 0, w); foreach (int v in row) sum = sum * 31 + v; }
      b.UnlockBits(d); }
    return sum; }
  static void Check(string what, bool moves) {
    Wait(1250); int state; SHQueryUserNotificationState(out state); int changes = 0, was = Picture();
    for (int i = 0; i < 8; i++) { Wait(100); int now = Picture(); if (now != was) changes++; was = now; }
    bool ok = moves ? changes >= 5 : changes == 0; if (!ok) wrong++;
    Console.WriteLine((ok ? "ok    " : "WRONG ") + what + ": " + (moves ? "moves" : "rests") + "   (" + changes + " of 8 pictures new, Windows says " + state + ")" + (ok ? "" : "\n" + Over())); }
  static IntPtr Put(int ex, string kind, R r) { return CreateWindowEx(ex, kind, "", 0x90000000, r.L, r.T, r.Rt - r.L, r.B - r.T, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); }
  [STAThread] static int Main(string[] a) {
    const int TOP = 8, THROUGH = 0x20, TOOL = 0x80, LAYERED = 0x80000, BARE = 0x200000, IDLE = 0x8000000;
    SetProcessDPIAware(); IntPtr old = GetForegroundWindow(); Proc proc = DefWindowProc; Rectangle s = Screen.PrimaryScreen.Bounds; Directory.CreateDirectory(a[1]);
    foreach (int ontop in a.Length > 2 ? new[] { int.Parse(a[2]) } : new[] { 0, 1 }) {
      File.WriteAllText(Path.Combine(a[1], "PixelWeather.ini"), "city=Chennai\r\nlat=13.09\r\nlon=80.28\r\nx=" + (s.Left + 300) + "\r\ny=" + (s.Top + 120) + "\r\nsize=276\r\nupdates=0\r\nontop=" + ontop + "\r\n");
      Console.WriteLine(ontop == 1 ? "always on top" : "on the desktop");
      Process p = Process.Start(a[0], "/data \"" + a[1] + "\"");
      try {
        Wait(2500); widget = IntPtr.Zero;
        EnumWindows((h, l) => { uint o; GetWindowThreadProcessId(h, out o); StringBuilder t = new StringBuilder(99); GetWindowText(h, t, 99); if (o == p.Id && t.ToString() == "PixelWeatherWidget") widget = h; return true; }, IntPtr.Zero);
        if (widget == IntPtr.Zero) { Console.WriteLine("no widget"); return 2; }
        foreach (string c in new[] { "PixelRestSolid", "PixelRestClear" }) { WC w = new WC(); w.proc = proc; w.name = c; w.back = (IntPtr)(c == "PixelRestSolid" ? 8 : 0); RegisterClass(ref w); }
        R r; GetWindowRect(widget, out r); R all = new R { L = s.Left, T = s.Top, Rt = s.Right, B = s.Bottom };
        IntPtr shell = GetShellWindow(); Front(shell); Check("nothing over it", true);
        IntPtr x = Put(TOP | TOOL | IDLE | BARE, "PixelRestClear", all); Check("an unseen helper over the whole screen", true); DestroyWindow(x);
        // On one PC the picture stood still on an empty desktop and moved once a program was used. This is a guess at why.
        x = Put(LAYERED, "PixelRestSolid", all); SetLayeredWindowAttributes(x, 0, 1, 2); Front(x); Check("a see-through layer that is in use", true);
        R near = r; near.L = r.Rt + 20; near.Rt = near.L + 200; IntPtr z = Put(0, "PixelRestSolid", near); Front(z); Check("  and then a program beside the widget", true); DestroyWindow(z); DestroyWindow(x);
        x = Put(TOP | TOOL | BARE, "PixelRestClear", all); Front(x); Check("an unseen helper that is in use", true); DestroyWindow(x); Front(shell);
        x = Put(TOOL | IDLE | BARE, "PixelRestClear", all); Check("  one that is not always on top", true); DestroyWindow(x);
        x = Put(TOP | THROUGH | LAYERED, "PixelRestSolid", all); SetLayeredWindowAttributes(x, 0, 0, 2); Check("  one that lets clicks through", true);
        R some = r; some.L = r.Rt + 20; some.Rt = some.L + 200; IntPtr y = Put(0, "PixelRestSolid", some); Front(y); Check("    and a program beside the widget", true); DestroyWindow(y); Front(shell); Check("    back on the desktop", true); DestroyWindow(x);
        x = Put(0, "PixelRestSolid", all); SetWindowRgn(x, CreateRectRgn(0, 0, 40, 40), true); Check("a window cut down to its corner", true); DestroyWindow(x);
        if (ontop == 0) { x = Put(0, "PixelRestSolid", r); Front(x); Check("a program over it", false); DestroyWindow(x); Front(shell); Check("  closed again", true); }
        x = Put(0, "PixelRestSolid", all); Front(x); Check("a film over the whole screen", false); DestroyWindow(x); Front(shell); Check("  closed again", true);
        x = Put(TOP, "PixelRestSolid", all); Front(x); Check("a game always on top", false); DestroyWindow(x); Front(shell); Check("  closed again", true);
      } finally { p.Kill(); p.WaitForExit(); }
    }
    if (old != IntPtr.Zero) SetForegroundWindow(old);
    Console.WriteLine(wrong == 0 ? "all as it should be" : wrong + " WRONG"); return wrong == 0 ? 0 : 1;
  }
}
