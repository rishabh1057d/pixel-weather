"""Turns src/Scene.cs and src/Overlay.cs into the C++ that the iPhone draws with, in Core/.

Run it from the project's folder after changing the C#. tools/Reference.cs and tools/compare.cpp prove that both draw the same; .github/workflows/iphone.yml shows how."""
import re, sys

SRC, OUT = 'src/', 'mobile/ios/Core/'


def swap(s, pairs):
    for a, b in pairs:
        if a not in s:
            sys.exit('not found: ' + a[:100])
        s = s.replace(a, b)
    return s


def types(s):
    for _ in range(2):
        s = re.sub(r'\b(double|int|float|byte|string|Levels|HourEntry|Stop|Cloud|Star|Drop|Ring|Flake|bool)\[\]\[\]', r'Arr<Arr<\1>>', s)
        s = re.sub(r'\b(double|int|float|byte|string|Levels|HourEntry|Stop|Cloud|Star|Drop|Ring|Flake|bool)\[\]', r'Arr<\1>', s)
    return s


def common(s):
    s = s.replace('\r\n', '\n').lstrip('\ufeff')
    s = re.sub(r'^using .*\n', '', s, flags=re.M)
    s = s.replace('namespace PixelWeather\n{\n', '').rstrip()
    assert s.endswith('}')
    s = re.sub(r'^    ', '', s[:-1], flags=re.M)
    s = re.sub(r'\b(static class|sealed class|class)\b(?= \w+(\n| \{))', 'struct', s)
    s = re.sub(r'^enum ', 'enum class ', s, flags=re.M)
    # A struct is closed with a semicolon.
    s = re.sub(r'^((?:struct|enum class) \w+ \{.*\})$', r'\1;', s, flags=re.M)
    s = re.sub(r'^    (struct \w+ \{.*\})$', r'    \1;', s, flags=re.M)
    s = re.sub(r'^}$', '};', s, flags=re.M)
    s = re.sub(r'\bpublic |\bprivate ', '', s)
    # Arrays with a size, then arrays with their contents.
    s = re.sub(r'new (\w+)\[([^\]\n]+)\]\[\]', r'Arr<Arr<\1>>(\2)', s)
    s = re.sub(r'new (\w+)\[([^\]\n]+)\]', r'Arr<\1>(\2)', s)
    s = re.sub(r'new (\w+)\[\] ?\{', r'Arr<\1>{', s)
    s = types(s)
    s = re.sub(r'^    static readonly ', '    inline static const ', s, flags=re.M)
    s = s.replace('readonly ', '')
    s = re.sub(r'^    const ', '    static constexpr ', s, flags=re.M)
    s = re.sub(r'\bout (int|double|byte) (\w+)', r'\1& \2', s)
    s = re.sub(r'\bout (\w+)', r'\1', s)
    s = re.sub(r'foreach \(([^()]+?) (\w+) in ', r'for (\1 \2 : ', s)
    s = re.sub(r'^( *)unchecked$', '', s, flags=re.M)
    s = re.sub(r'(?<![.\w])(M|Math|Light|Day|Inks|Overlay|Scene|Sky)\.(?=[A-Z])', r'\1::', s)
    s = re.sub(r'\blong\b', 'long long', s)
    s = re.sub(r'\bstring\b', 'std::string', s)
    s = re.sub(r'\bList<Arr<int>>\(\)', 'List<Arr<int>>()', s)
    s = re.sub(r'\bnew (List<|Levels|Stop\(|Cloud|Rng|Palette|Inks\(|HourEntry)', r'\1', s)
    s = s.replace('double.NaN', 'NAN').replace('double.IsNaN', 'std::isnan').replace('double.MinValue', '-1.7976931348623157e308').replace('double.MaxValue', '1.7976931348623157e308')
    s = s.replace('.Count;', '.Count();').replace('.Count,', '.Count(),')
    s = re.sub(r'Array\.Copy\(', 'Copy(', s)
    return s


HEAD = '// Made from %s by mobile/ios/tools/port.py. A port, see NOTICE.md for the original.\n'

s = common(open(SRC + 'Scene.cs', encoding='utf8').read())
s = swap(s, [
    ('    static int Clamp(int v, int a, int b)', '    template <class A, class B, class C> static auto Clamp(A v, B a, C b) { return Clamp((double)v, (double)a, (double)b); }\n    static int Clamp(int v, int a, int b)'),
    ('64f;', '64.0f;'),
    # The bodies in the sky come before the day, which asks for them.
    ('struct HourEntry\n{\n', 'struct HourEntry\n{\n    HourEntry() : Temp(0), Condition(Sky::Clear), Intensity(-1) {}\n'),
    ('struct Levels { double Storm, Rain, Bolt, Snow, Fog, Wind; };', 'struct Levels { double Storm = 0, Rain = 0, Bolt = 0, Snow = 0, Fog = 0, Wind = 0; };'),
    ('int h = (int)(x * 374761393L + y * 668265263L);\n            h = (h ^ (int)((uint)h >> 13)) * 1274126177;\n            return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296.0;',
     'uint32_t h = (uint32_t)(x * 374761393LL + y * 668265263LL);\n            h = (h ^ (h >> 13)) * 1274126177u;\n            return (h ^ (h >> 16)) / 4294967296.0;'),
    ('    int a;\n    Rng(int seed) { a = seed; }', '    uint32_t a;\n    Rng(int seed) { a = (uint32_t)seed; }'),
    ('int t = (a ^ (int)((uint)a >> 15)) * (1 | a);\n            t = (t + (t ^ (int)((uint)t >> 7)) * (61 | t)) ^ t;\n            return (uint)(t ^ (int)((uint)t >> 14)) / 4294967296.0;',
     'uint32_t t = (a ^ (a >> 15)) * (1 | a);\n            t = (t + (t ^ (t >> 7)) * (61 | t)) ^ t;\n            return (t ^ (t >> 14)) / 4294967296.0;'),
    ("    Inks(std::string hexes, params Arr<double> tone)\n    {\n        Arr<std::string> parts = hexes.Split(' ');\n        Lab = Arr<Arr<double>>(parts.Length);\n        for (int i = 0; i < parts.Length; i++) Lab[i] = HexToLab(parts[i]);",
     "    Inks() {}\n    Inks(const char* hexes, Arr<double> tone)\n    {\n        Lab = Arr<Arr<double>>(((int)std::strlen(hexes) + 1) / 7);\n        for (int i = 0; i < Lab.Length; i++) Lab[i] = HexToLab(hexes + i * 7);"),
    ('static Arr<double> HexToLab(std::string x)\n    {\n        return LabOf(Convert.ToInt32(x.Substring(0, 2), 16), Convert.ToInt32(x.Substring(2, 2), 16), Convert.ToInt32(x.Substring(4, 2), 16));',
     'static Arr<double> HexToLab(const char* x)\n    {\n        int v = (int)std::strtol(std::string(x, 6).c_str(), nullptr, 16);\n        return LabOf(v >> 16, v >> 8 & 255, v & 255);'),
    ('Arr<double> q = null;', 'Arr<double> q;'),
    ('struct Stop\n{\n', 'struct Stop\n{\n    Stop() : H(0) {}\n'),
    ('(to - from) % 360', 'Mod(to - from, 360)'),
    ('    double cool, warm, vivid, bright;', '    double cool, warm, vivid, bright;'),
    ('Inks Dye(Inks set)', 'Inks Dye(const Inks& set) const'),
    ('const std::string NIGHT', 'const char* NIGHT') if 'const std::string NIGHT' in s else ('static constexpr std::string NIGHT', 'static constexpr const char* NIGHT'),
    ('    static constexpr double SUNRISE', '    static constexpr double SUNRISE'),
    ('Levels p = levels[a], q = levels[b], o;', 'Levels p = levels[a], q = levels[b], o;'),
    ('Kind(h) != Kind(h - 1)', 'Kind(h).Lab.p != Kind(h - 1).Lab.p'),
    ('Kind(end) == SNOWY', 'Kind(end).Lab.p == SNOWY.Lab.p'),
    ('void Dress(Tint t)', 'void Dress(const Tint& t)'),
    ('n.ToString("00")', 'Two(n)'), ('(m % 60).ToString("00")', 'Two(m % 60)'), ('h.ToString("00")', 'Two(h)'),
    ('return n < 12 ? n + " am" : (n - 12) + " pm";', 'return n < 12 ? std::to_string(n) + " am" : std::to_string(n - 12) + " pm";'),
    ('return (h % 12 == 0 ? 12 : h % 12) + ":" + mm', 'return std::to_string(h % 12 == 0 ? 12 : h % 12) + ":" + mm'),
    
    ('(j % T) / (double)T', '(j % T) / (double)T'),
    ('(tier * T - Math::Abs(e) * 1.6 + T) % T', 'Mod(tier * T - Math::Abs(e) * 1.6 + T, T)'),
    ('(i * 0.61803) % 1', 'Mod(i * 0.61803, 1)'),
    ('struct Star { int X, Y; double M, Ph; }', 'struct Star { int X, Y; double M, Ph; }'),
    ('bool same = keptDay == day &&', 'bool same = keptDay == &day &&'), ('keptDay = day;', 'keptDay = &day;'),
    ('    Day keptDay;\n    double keptH, keptFlash, keptT;', '    const Day* keptDay = nullptr;\n    double keptH = 0, keptFlash = 0, keptT = 0;'),
    ('void Render(Day day, Palette P,', 'void Render(Day& day, const Palette& P,'), ('void DrawStill(Palette P,', 'void DrawStill(const Palette& P,'),
    ('Array.Clear(Idx, SH * CW, Idx.Length - SH * CW);', 'std::fill(Idx.p + SH * CW, Idx.end(), (byte)0);'),
    ('xiKept = long long.MinValue', 'xiKept = INT64_MIN'),
    ('Boat[j].Length', '(int)Boat[j].size()'),
    ('for (Cloud c : clouds)', 'for (const Cloud& c : clouds)'),
    ('Body b;\n', 'Body b;\n'),
])
# With Loop above 0 all movement starts over without a seam after that many seconds: a widget can only play a loop.
s = swap(s, [
    ('    Arr<Cloud> clouds = MakeClouds();', """    /// Seconds after which everything starts over: LOOP, or 0 for never.
    double Loop = 0;
    static constexpr double LOOP = 4.8;
    Arr<Flake> looped;
    /// Snow in columns of evenly spaced flakes, so that each one ends where the one below it began.
    Arr<Flake>& Looped()
    {
        if (looped.Length > 0) return looped;
        looped = Arr<Flake>(flakes.Length);
        for (int d = 0, g = 0; d < looped.Length; g++)
        {
            int m = 2 + g % 2;
            for (int j = 0; j < m && d < looped.Length; j++)
            {
                Flake& f = looped[d++];
                f.X = flakes[g].X; f.Y = flakes[g].Y + j * SH / (double)m; f.V = SH / LOOP / m; f.Sway = flakes[g].Sway; f.Size = flakes[d - 1].Size;
            }
        }
        return looped;
    }
    /// What a scene of its own adds, see Extra.hpp. Called before the lake mirrors the sky, and after all else.
    std::function<void()> OnSky, OnAll;
    /// Leaves out the birds.
    bool Birdless = false;

    Arr<Cloud> clouds = MakeClouds();"""),
    ('if (lit * (1 - snow) * (early + late) > 0.4)\n', 'if (!Birdless && lit * (1 - snow) * (early + late) > 0.4)\n'),
    ('for (int n = 0; n < Birds.Length / 2; n++)\n                {', 'for (int b = 0; b < Birds.Length / (Loop > 0 ? 1 : 2); b++)\n                {\n                    int n = b % (Birds.Length / 2); // in a loop there are two flocks, a loop\'s flight apart'),
    ('(((Birds[n * 2] + t * 16.25) % 156) - 9)', '(Mod(Birds[n * 2] + (b == n ? 0 : 78) + t * 16.25, 156) - 9)'),
    ('M::Floor(t * 6 + n * 1.7) % 4', 'M::Floor(t * (Loop > 0 ? 28 / LOOP : 6) + n * 1.7) % 4'),
    ('(n / (double)SMOKE + t / 2.4) % 1', 'Mod(n / (double)SMOKE + t / 2.4, 1)'),
    ('(s.Ph + t / 2.4) % 1', 'Mod(s.Ph + t / 2.4, 1)'),
    ('(M::Floor(t * 2.5 + 1e-6) % 24)', '(M::Floor(t * 2.5 + 1e-6) % (Loop > 0 ? 12 : 24))'),
    ('double cyc = rainT / p.Per + p.Ph, a = cyc % 1;', 'double cyc = rainT / (Loop > 0 ? 0.6 : p.Per) + p.Ph, a = Mod(cyc, 1);'),
    ('(p.X + Math::Floor(cyc) * 37) % UNITS', 'Mod(p.X + (Loop > 0 ? Mod(Math::Floor(cyc), 8) : Math::Floor(cyc)) * 37, UNITS)'),
    ('(p.Y + rainT * p.V) % SH', 'Mod(p.Y + rainT * (Loop > 0 ? SH / LOOP * (p.Near ? 4 : 3) : p.V), SH)'),
    ('Flake p = flakes[d];\n                int y = M::Floor((p.Y + t * p.V) % SH);', 'Flake p = Loop > 0 ? Looped()[d] : flakes[d];\n                int y = M::Floor(Mod(p.Y + t * p.V, SH));'),
    ('(p.X + Math::Sin(t * 1.3 + p.Sway) * 5 + CW) % CW', 'Mod(p.X + Math::Sin((Loop > 0 ? y * 0.05 : t * 1.3) + p.Sway) * 5 + CW, CW)'),
    ('            // Mist lies on the far shore.\n', '            if (OnSky) OnSky();\n\n            // Mist lies on the far shore.\n'),
    ('        DrawBoat(t, night, sto, rain, wind);\n', '        DrawBoat(t, night, sto, rain, wind);\n        if (OnAll) OnAll();\n'),
])
# Other land, trees and shores for the scenes that only the iPhone has.
s = swap(s, [
    ('    Scene()\n    {\n        BuildLand();\n        BuildBank();\n', '''    typedef std::function<void(Scene&)> Maker;
    Maker plants;
    /// Lowers the sun and the moon where the top of the sky is cut off, in units at their highest.
    double Sink = 0;
    /// Without a cottage there is no smoke and no boat.
    bool Lonely = false;
    /// How much snow lies on the land at least.
    double White = 0;
    std::function<void()> OnInk;
    /// The gap between the words and the numbers, and how far down each goes, in units: up there the sun and the moon keep to it.
    double GapLeft = 0, GapRight = 0, WordsFoot = 0, NumbersFoot = 0;
    Body Lower(Body b) const
    {
        b.Y += Sink * Math::Max(0, (62 - b.Y) / 43);
        if (GapRight <= GapLeft) return b;
        double mid = (GapLeft + GapRight) / 2, left = Math::Min(GapLeft + 9, mid), right = Math::Max(GapRight - 9, mid);
        if (b.X < left) b.X = M::Lerp(b.X, left, 1 - M::Smooth(WordsFoot, WordsFoot + 8, b.Y - 9));
        if (b.X > right) b.X = M::Lerp(b.X, right, 1 - M::Smooth(NumbersFoot, NumbersFoot + 8, b.Y - 9));
        return b;
    }
    /// How much deeper the sun goes where no land hides it, so that it has set at sunset.
    double Dip = 0;
    Body SunAt(double H) const { Body b = Lower(Light::SunAt(H)); b.Y += Dip * Math::Max(0, b.Y - 40); return b; }

    Scene(Maker land = nullptr, Maker trees = nullptr, Maker shore = nullptr)
    {
        plants = trees;
        if (land) land(*this); else BuildLand();
        if (shore) shore(*this); else BuildBank();
'''),
    ('        Plant(Pines, 0);\n        Plant(SmallPines, 0.1);\n', '        if (plants) plants(*this);\n        else { Plant(Pines, 0); Plant(SmallPines, 0.1); }\n'),
    ('Body sun = Snap(Light::SunAt(H)), moon = Light::MoonAt(H);', 'Body sun = Snap(SunAt(H)), moon = Lower(Light::MoonAt(H));'),
    ('if (M::Hypot(ux - moon.X, uy - moon.Y) < moonR + 3) continue;', 'if (moon.Up && M::Hypot(ux - moon.X, uy - moon.Y) < moonR + 3) continue;'),
    ('double settled = day.Settled(h);', 'double settled = Math::Max(White, day.Settled(h));'),
    # The same day in other inks: `own` stands in for the clear day.
    ('    Day(Arr<HourEntry> hourly, double sunriseAt, double sunsetAt, bool fahrenheit)\n    {\n', '    Arr<Stop> clear;\n    Day(Arr<HourEntry> hourly, double sunriseAt, double sunsetAt, bool fahrenheit, Arr<Stop> own = ClearDay)\n    {\n        clear = own;\n'),
    ('if (dark) { all.Add(ClearDay[0]); all.Add(ClearDay[ClearDay.Length - 1]); }\n        else for (Stop c : ClearDay)', 'if (dark) { all.Add(clear[0]); all.Add(clear[clear.Length - 1]); }\n        else for (Stop c : clear)'),
    ('if (smoke > 0.05)', 'if (smoke > 0.05 && !Lonely)'),
    ('        DrawBoat(t, night', '        if (!Lonely) DrawBoat(t, night'),
    ('        // Nothing falls over the type', '        if (OnInk) OnInk();\n        // Nothing falls over the type'),
])
s = re.sub(r'(?<!const )\bInks\((NIGHT|"[^"]*"), ([^()]*)\)', r'Inks(\1, Arr<double>{\2})', s)
s = re.sub(r'^    inline static const Inks (\w+) = ', r'    inline static const Inks \1 = ', s, flags=re.M)
# Everything a value is made from has to stand above it.
bayer = '    inline static const Arr<float> Bayer = MakeBayer();\n'
s = swap(s, [(bayer, ''), ('    static double Screen(int x, int y)', bayer + '    static double Screen(int x, int y)')])
a = s.index('struct Body { '); b = s.index('struct Scene\n')
body = s[a:b]
s = s[:a] + s[b:]
i = s.index('/// <summary>A forecast for one day')
s = s[:i] + body + s[i:]

o = common(open(SRC + 'Overlay.cs', encoding='utf8').read())
# The numbers are letters of a font there, see fonts.py. The bars of the hours are drawn.
a = o.index('    // ---- the numerals'); b = o.index('    // ---- the hours')
o = o[:a] + o[b:]
o = swap(o, [('static void Strip(Arr<byte> idx, Day day,', 'static void Strip(Arr<byte> idx, Day& day,')])
open(OUT + 'Scene.hpp', 'w', encoding='utf8', newline='\n').write(HEAD % 'src/Scene.cs' + '#pragma once\n#include <functional>\n#include "sharp.hpp"\n\nnamespace pixel {\n' + s + '\n}\n')
open(OUT + 'Overlay.hpp', 'w', encoding='utf8', newline='\n').write(HEAD % 'src/Overlay.cs' + '#pragma once\n#include "Scene.hpp"\n\nnamespace pixel {\n' + o + '\n}\n')
