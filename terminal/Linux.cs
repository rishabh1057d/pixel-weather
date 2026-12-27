// What the terminal version needs of Linux. Windows.cs is its twin.
using System;
using System.Runtime.InteropServices;

namespace PixelWeather
{
    static class Term
    {
        static string Said(string name) { return Environment.GetEnvironmentVariable(name) ?? ""; }
        public static bool Open() { return Said("TERM") != "dumb"; }
        public static void Close() { }
        static PosixSignalRegistration asked, hungUp;
        /// <summary>Runs `leave` when the system asks the program to end, which .NET no longer sees to by itself.</summary>
        public static void OnEnd(Action leave)
        {
            Action<PosixSignalContext> end = delegate(PosixSignalContext c) { c.Cancel = true; leave(); };
            asked = PosixSignalRegistration.Create(PosixSignal.SIGTERM, end);
            hungUp = PosixSignalRegistration.Create(PosixSignal.SIGHUP, end);
        }
        /// <summary>Whether the signs of four dots are there. The bare console of the kernel has too few letters.</summary>
        public static bool Fine { get { return Said("TERM") != "linux"; } }
        /// <summary>Terminals that can show every colour say so. The others get the nearest of 256.</summary>
        public static bool FullColour { get { string s = Said("COLORTERM"); return s == "truecolor" || s == "24bit"; } }
        /// <summary>A second copy of the program fetches from the web, see linux/Child.cs.</summary>
        public static bool Helps(string[] args, out int code)
        {
            code = 0;
            if (args.Length != 2 || args[0] != "--get") return false;
            code = Http.Answer(args[1]);
            return true;
        }
    }
}
