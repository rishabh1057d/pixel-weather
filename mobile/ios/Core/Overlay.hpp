// Made from src/Overlay.cs by mobile/ios/tools/port.py. A port, see NOTICE.md for the original.
#pragma once
#include "Scene.hpp"

namespace pixel {
// The big rolling numerals and the strip of hours, drawn on the scene's own cells.
// Ported, see NOTICE.md for the original. The clock numerals are an addition.

struct Overlay
{
    static constexpr int K = Scene::K, CW = Scene::CW, SH = Scene::SH, CH = Scene::CH;
    static constexpr int TICK0 = 10 * K, PITCH = 5 * K, BAR = 3 * K, TICK_BASE = 132 * K + 1, THUMB_Y = 124 * K;
    static constexpr int NUM_X = 79 * K, NUM_Y = 8 * K, NUM_STEP = 20 * K, NUM_ROLL = 37 * K, DROP = K, FEATHER = 5 * K;
    static constexpr int DIGIT_W = 16 * K, DIGIT_H = 31 * K, DEGREE_W = 11 * K;
    /// <summary>Where the big numbers start: nothing falls over them.</summary>
    static constexpr int TempLeft = 74 * K;

    static double HourToCell(double h) { return TICK0 + BAR / 2.0 + h * PITCH; }
    static double CellToHour(double cell) { return (cell - TICK0 - BAR / 2.0) / PITCH; }

    // ---- the hours ----
    static void Put(Arr<byte> idx, int x, int y, int k)
    {
        if (x >= 0 && x < CW && y >= SH - 4 * K && y < CH) idx[y * CW + x] = (byte)k;
    }
    /// <summary>Half the width of the thumb at a height: a disc, or a drop when it rains.</summary>
    static double Half(double dy, double r, double rain)
    {
        double circle = Math::Abs(dy) > r ? -1 : Math::Sqrt(r * r - dy * dy);
        if (dy >= 0) return circle;
        double tip = r * 1.56, drop = dy < -tip ? -1 : r * (1 - Math::Pow(-dy / tip, 1.45));
        // Even a drizzle reads as a drop.
        return M::Lerp(circle, drop, Math::Max(rain, Math::Min(0.9, rain * 2.2)));
    }
    /// <summary>Six arms, each with a pair of twigs.</summary>
    static bool Snowflake(double x, double y, double R)
    {
        if (M::Hypot(x, y) > R * 1.12) return false;
        for (int a = 0; a < 3; a++)
        {
            double an = a * Math::PI / 3 + Math::PI / 2, c = Math::Cos(an), s = Math::Sin(an);
            double along = Math::Abs(x * c + y * s), side = Math::Abs(y * c - x * s);
            if (side < 0.45 * K || (along > R * 0.5 && Math::Abs(along - R * 0.5 - side) < 0.42 * K && side < R * 0.36)) return true;
        }
        return false;
    }

    /// <summary>The hours as bars, with the sun, the moon, a drop or a flake riding over them.</summary>
    static void Strip(Arr<byte> idx, Day& day, double h, double press, double since, bool waiting)
    {
        double thumb = HourToCell(h);
        for (int i = 0; i < day.Bars; i++)
        {
            int c = TICK0 + PITCH * i;
            double dist = (c + BAR / 2.0 - thumb) / PITCH, far = Math::Abs(dist);
            double swell = waiting ? 0 : Math::Exp(-dist * dist * 0.42) * 2.2;
            // Thunder runs through the bars.
            double rumble = since < 1100 ? Math::Sin(since / 46 - far * 1.5) * 2.6 * Math::Exp(-since / 260) * Math::Exp(-far * 0.13) : 0;
            // Bars sink as the thumb passes over them.
            double duck = waiting ? 1 : M::Clamp01((far - 0.95) / 0.6);
            int tall = M::Round(Math::Max(2, 2.6 + day.Rise(i) + swell + rumble) * duck * K);
            Levels now = day.LevelsAt(i);
            bool falls = !waiting && Math::Max(now.Rain, now.Snow) > 0.3;
            for (int j = 0; j < tall; j++)
                for (int k = 0; k < BAR; k++)
                    if (!falls || ((j + k) & 1) == 0 || j == tall - 1) Put(idx, c + k, TICK_BASE - j, !waiting && i < h ? 2 : 1);
        }
        if (waiting) return;
        Levels lv = day.LevelsAt(h);
        double night = Light::NightAt(day.Solar(h));
        double R = (4.6 + press * 0.9 - lv.Rain * 0.1) * K;
        int cx = M::Round(thumb - 0.5);
        for (int y = -11 * K; y <= 8 * K; y++)
        {
            double outer = Half(y, R + 1.4 * K, lv.Rain), inner = Half(y, R, lv.Rain);
            for (int x = -9 * K; x <= 9 * K; x++)
            {
                if (Math::Abs(x) > outer) continue;
                int k = Math::Abs(x) <= inner ? 3 : 0;
                if (lv.Snow > 0.15) k = Snowflake(x, y, R) ? 3 : 0;
                else if (k != 0 && night > 0.5 && lv.Rain < 0.15 && M::Hypot(x - 2.6 * K, y + 1.8 * K) < R * 0.82) k = 0;
                Put(idx, cx + x, THUMB_Y + y, k);
            }
        }
    }
};

}
