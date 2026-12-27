// What the terminal version needs of Windows. Linux.cs is its twin.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace PixelWeather
{
    static class Term
    {
        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int which);
        [DllImport("kernel32.dll")] static extern bool GetConsoleMode(IntPtr h, out int mode);
        [DllImport("kernel32.dll")] static extern bool SetConsoleMode(IntPtr h, int mode);
        static int before; static Encoding letters;

        /// <summary>Lets the console take colours and any letter. False when it is too old for that.</summary>
        public static bool Open()
        {
            letters = Console.OutputEncoding;
            Console.OutputEncoding = new UTF8Encoding(false);
            IntPtr h = GetStdHandle(-11);
            // Written to a file, there is nothing to set.
            return !GetConsoleMode(h, out before) || SetConsoleMode(h, before | 1 | 4);
        }
        public static void Close()
        {
            if (before != 0) SetConsoleMode(GetStdHandle(-11), before);
            if (letters != null) Console.OutputEncoding = letters;
        }
        /// <summary>Windows ends a program together with its console, so there is nothing to give back.</summary>
        public static void OnEnd(Action leave) { }
        /// <summary>Whether the signs of four dots are there: Windows Terminal draws them itself, the old console's fonts lack them.</summary>
        public static bool Fine { get { return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WT_SESSION")); } }
        public static bool FullColour { get { return true; } }
        /// <summary>The program was started as its own helper. That is only done on Linux.</summary>
        public static bool Helps(string[] args, out int code) { code = 0; return false; }
    }
}
