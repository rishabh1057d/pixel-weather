// The scenes that only the iPhone has: blossoms, lanterns, northern lights, a beach, fireflies and misty hills.
// Each lives through the same day as the weather: the same sun, moon, clouds, rain and snow, in inks of its own, with
// a few things that move. All movement starts over after Scene::LOOP seconds. Lengths are in units of the scene, 138
// across; K cells make one.
#pragma once
#include <random>
#include "Overlay.hpp"

namespace pixel {

enum class Look { Weather, Blossoms, Lanterns, Aurora, Beach, Fireflies, Hills };

struct Extra
{
    static constexpr int K = Scene::K, CW = Scene::CW, SH = Scene::SH, WATER = Scene::WATER;
    static constexpr double TURN = 2 * Math::PI / Scene::LOOP;

    Look look;
    std::unique_ptr<Scene> scene;
    /// Set before each picture: seconds into the loop, and where the words are, in cells. A low card leaves out `top` rows and moves the shore up by `up`.
    double t = 0; int wordsRight = 98, wordsFoot = 70, numbersLeft = 134, numbersFoot = 93, top = 0, up = 0;
    /// The hour of a day from 6 to 20, its weather, how dark it is, how its inks are used, and the snow that lies.
    double H = 12, night = 0, settled = 0; Levels sky; Arr<double> tones;
    /// What Own.hpp adds, before the lake mirrors the sky, over the land, and in ink. `quiet` keeps the lanterns down.
    std::function<void()> onSky, onLand, onInk; bool quiet = false;

    explicit Extra(Look l) : look(l)
    {
        Scene::Maker land, trees, shore;
        if (l == Look::Blossoms) trees = [](Scene& s) { Orchard(s); };
        if (l == Look::Beach) { land = [](Scene& s) { Sea(s); }; shore = [this](Scene& s) { Sand(s); }; }
        if (l == Look::Hills) { land = [this](Scene& s) { Hills(s); }; shore = [](Scene&) {}; }
        scene = std::make_unique<Scene>(land, trees, shore);
        scene->Loop = Scene::LOOP;
        scene->Lonely = l == Look::Beach || l == Look::Hills;
        if (l == Look::Beach) scene->Dip = 0.5;
        if (l == Look::Aurora) scene->White = 0.75;
        scene->OnSky = [this] { if (look == Look::Lanterns) Lanterns(); if (look == Look::Aurora) Curtains(); if (onSky) onSky(); };
        scene->OnAll = [this] { if (look == Look::Beach) Surf(); if (look == Look::Hills) Valley(); if (onLand) onLand(); };
        scene->OnInk = [this] {
            if (look == Look::Beach) Dry();
            if (onInk) onInk();
            if (look == Look::Fireflies) { Flies(); Butterflies(); }
            if (look == Look::Blossoms) Petals();
        };
    }
    /// Lights in the sky come with the dark, and go when the weather is bad.
    double Evening() const { return night * (1 - M::Smooth(0.4, 0.95, sky.Storm)) * (1 - 0.7 * sky.Fog); }

    // ---- inks: dark to light, for the hours at which the weather's clear day has its own ----
    static Arr<Stop> Dressed(Arr<const char*> hexes, double horizon)
    {
        Arr<Stop> o(Day::ClearDay.Length);
        for (int i = 0; i < o.Length; i++)
        {
            Stop c = Day::ClearDay[i];
            Arr<double> tone(c.Set.Tone.Length);
            for (int k = 0; k < tone.Length; k++) tone[k] = c.Set.Tone[k];
            // A darker night, where lights are what one looks at.
            if (c.H < 5 || c.H > 21) tone[1] = std::min(tone[1], horizon);
            // The fifth ink is the ground beside a card, which a phone has no use for.
            std::string four = hexes[i == o.Length - 1 ? 0 : i];
            o[i] = Stop(c.H, Inks((four + four.substr(13, 7)).c_str(), tone));
        }
        return o;
    }
    static Arr<Stop> Colours(Look l)
    {
        switch (l) {
            //                                  midnight                       4                              dawn                           7                              8                              10
            //                                  noon                           15                             18                             sunset                         dusk                           21
            case Look::Blossoms: return Dressed({ "160f2a 3a2a5c b985ab ffe3e6", "1c1433 46326a c78fb0 ffe6e2", "2c1b3c 7a4a7e f0a3b0 ffe9d8", "33244a 9a5c86 f6aab0 ffeedd", "34304f 6a86ac f2b3c4 fff4ea", "30355a 6490b8 f3b6c8 fff6ee",
                                                  "2c3a5c 5f9cc4 f4b9ca fff8f0", "33345a 6c8fba f4b2c2 fff3e6", "36294c 8a6c98 f7a6a8 ffeed8", "331c3a a8517a f8a08f ffe5c4", "20163a 543c78 e08aa2 ffdcd0", "170f2c 3d2c60 bd87ae ffe3e4" }, 1.95);
            case Look::Lanterns: return Dressed({ "0c1030 2b2a5e d6844f ffe2a0", "121438 35306a dd8c58 ffe4a6", "1e1a42 6a4580 f09a7c ffe4bc", "3a2746 b5566a f8b07e fff0cc", "2f3556 5f7fa0 f4bd8c fff2d2", "28395c 4a80a8 f0c79a fff4d8",
                                                  "263c62 4a88b4 efcfa4 fff6de", "2a3a5c 5583a6 f2c592 fff2d2", "33304e 7a6c92 f6ae6c ffedc4", "301a38 9c3f5c f6903e ffe09a", "1a1636 4d3570 ea8a58 ffdf9e", "0e1132 2f2c62 d8864f ffe2a0" }, 1.55);
            case Look::Aurora: return Dressed({ "07101f 173a52 46b892 dcf9d0", "0b1830 1f4260 56bda0 e2fad6", "16263f 4a5f8a d89aa8 ffe9dc", "223350 7a6f9c f2b09e fff0e0", "1f3c58 5c8db0 b9d3e0 fbfaf2", "1b3f60 4a90ba a9d3e4 fbfcf8",
                                                "173f66 3f8cc0 a6d4ea fcfdfb", "1b4062 4a8fb8 acd2e2 fbfaf2", "243a5a 6c86ac e6c3b0 fff2e0", "271f48 7a4f8c f0958c ffe4cc", "131d3e 36487c 8fb0b4 f0f0d8", "081122 193c56 4abb96 def9d0" }, 1.3);
            case Look::Beach: return Dressed({ "0c1430 1f3f68 6c95b4 fbe9c0", "101a3a 28497a 8a9cc0 fdeac6", "1f2448 5a5c92 f09c94 ffe4c2", "2c3a5a c0647a fab08a fff0cc", "1c4a5c 3f9fa6 f6cf98 fff5d6", "10495c 1fa2ae f2d9a2 fff7dc",
                                               "0e4562 1898bc f0dca8 fffae4", "124a5e 259fb0 f3d8a0 fff6d8", "24405a 3f8a96 f7bc7c fff1c6", "2a1b3a b04a6a f99d6c ffe7b2", "1f1838 6a3c78 ee8078 ffd9ac", "0e1632 26436e 7d97ba fbe8be" }, 1.95);
            case Look::Fireflies: return Dressed({ "08161a 1c4442 7ea35c fbf3a6", "0c1c20 235049 88aa60 fbf3ac", "1a2c30 4e7264 e6b07c ffefc0", "25382f 7c8a52 f3c07e fff3c8", "1b4038 4f9468 d8d88c fffad2", "14403a 3a9670 c0dc98 fffcda",
                                                   "123e40 2f9478 b4dca0 fffde0", "163f3c 3e9670 c8d890 fffad2", "223a30 6a8a50 ecc468 fff3c0", "2a2420 8a5a34 f0a44a ffeaa4", "14233a 2d5a62 b3b56c fdf0b0", "09181d 1e4745 82a65e fbf3a6" }, 1.8);
            case Look::Hills: return Dressed({ "0b1122 2a3860 7d8ab8 f6e8cc", "10162c 36406c 9a93bc fae6cc", "1f1d34 6c5280 ee9c86 ffe3c0", "2b2330 a55c5e f6a86c ffebc2", "2a3238 8c7f80 f5c294 fff2d4", "22393e 6a9096 ecd2b0 fff6e0",
                                               "1e3c44 5f95a2 e3dac2 fffaea", "263a3e 74918f efd0a4 fff5dc", "2b3032 96766a f6b878 ffeec6", "281c2a 9c4a54 f69350 ffe0a2", "1a1830 58427a e08a86 ffdcbc", "0d1326 2f3c66 858fba f7e7cc" }, 1.9);
            default: return Day::ClearDay;
        }
    }

    // ---- blossoms ----
    /// A cherry tree: a leaning trunk that forks, under clouds of blossom.
    static void Cherry(Scene& s, double ux, double foot, double r, int seed)
    {
        Rng g(seed);
        double tall = r * 1.25;
        for (int side = -1; side <= 1; side++)
            for (int j = 0; j < tall * K; j++)
            {
                double f = j / (tall * K), lean = side * std::max(0.0, f - 0.35) * r * 0.9;
                int w = side == 0 ? std::max(1, M::Round(r * 0.2 * (1 - f * 0.6) * K)) : 1;
                for (int k = 0; k < w; k++) s.Put(M::Round((ux + lean) * K) - w / 2 + k, M::Round(foot * K) - j, Scene::TREE, 0.05, 0);
            }
        const int N = 13;
        for (int pass = 0; pass < N; pass++)
        {
            double an = Math::PI * (0.02 + 0.96 * g.Next()), far = pass < 4 ? 0.25 : 0.55 + g.Next() * 0.3;
            double cx = ux + std::cos(an) * r * far * 1.15, cy = foot - tall - std::sin(an) * r * far * 0.55, q = r * (0.34 + g.Next() * 0.2);
            for (int y = M::Floor((cy - q) * K); y <= (cy + q) * K; y++)
                for (int x = M::Floor((cx - q) * K); x <= (cx + q) * K; x++)
                {
                    double dx = (x / (double)K - cx) / q, dy = (y / (double)K - cy) / q, d = dx * dx + dy * dy;
                    // Ragged at the edge, as petals are.
                    if (d > 1 - M::Hash(x, y + seed) * 0.35) continue;
                    double lit = 2.05 - dy * 0.75 + (M::Hash(x + 7, y) - 0.5) * 0.8 - (d > 0.7 && dy > 0 ? 0.6 : 0);
                    s.Put(x, y, Scene::TREE, lit, dx * 0.5);
                }
        }
    }
    static void Orchard(Scene& s)
    {
        s.Plant(Scene::SmallPines, 0.1);
        Cherry(s, 79.5, 71, 4.2, 5); Cherry(s, 4, 70, 6, 11); Cherry(s, 19, 70, 3.6, 12); Cherry(s, 33, 70, 4.6, 17);
        Cherry(s, 116, 69, 7, 21); Cherry(s, 133, 69, 10.5, 34); Cherry(s, 124.5, 71, 6.5, 8);
    }
    void Petals()
    {
        // In columns of two, so that each one ends the loop where the other began it.
        for (int i = 0; i < 26; i++)
        {
            double f = Mod(M::Hash(i / 2, 3) + (i % 2) * 0.5 + t / Scene::LOOP * 0.5, 1), y = f * 108;
            double x = Mod(M::Hash(i / 2, 9) * 150 - f * 46 + 160 + std::sin(f * 4 * Math::PI + i / 2) * 3, 150) - 6;
            int cx = M::Round(x * K), cy = M::Round(y * K), turn = M::Floor(f * 24 + i) % 3;
            if (Written(cx, cy) || cy >= SH - 3) continue;
            Ink(cx, cy, 3); Ink(cx + 1, cy + (turn == 0 ? 1 : 0), 3);
            if (turn != 2) Ink(cx + (turn == 0 ? 1 : 0), cy + (turn == 0 ? 0 : 1), 2);
        }
        // And some that have come down on the lake.
        for (int i = 0; i < 34; i++)
        {
            double d = M::Hash(i, 41), x = M::Hash(i, 40) * 138 + std::sin(t * TURN + i) * 0.8;
            int cy = WATER + 6 + M::Round(d * d * 52), cx = M::Round(x * K);
            Ink(cx, cy, 3); Ink(cx + 1, cy, d > 0.4 ? 3 : 2);
        }
    }

    // ---- lanterns ----
    void Lanterns()
    {
        // They rise from the lake as it gets dark, and are gone by the morning.
        double much = Evening() * (1 - 0.8 * std::max(sky.Rain, sky.Snow)), rise = M::Smooth(0.05, 1, night);
        // x, y, size. The large ones are near; none hangs behind the words.
        static const double L[] = { 13, 49, 4, 31, 44, 3, 60, 40, 3, 71, 57, 5, 86, 52, 3, 45, 58, 3, 101, 54, 2, 117, 53, 4, 131, 58, 3, 3, 60, 2, 58, 50, 2, 127, 50, 2 };
        const int n = (int)(sizeof L / sizeof *L);
        if (much > 0.08 && !quiet)
            for (int i = 0; i < n; i += 3)
            {
                double x = L[i] + std::sin(t * TURN + i) * 0.8, y = L[i + 1] + std::sin(t * TURN + i * 1.7) * (0.6 + L[i + 2] * 0.18);
                y += shift(y);
                // One after another.
                double own = M::Clamp(rise * 1.6 - i / (double)n * 0.6, 0, 1);
                if (own < 0.04 || much < i / (double)n * 0.5) continue;
                Lantern(M::Round(x * K), M::Round(M::Lerp(WATER / (double)K - 2, y, own) * K), (int)L[i + 2], (0.9 + 0.1 * std::sin(t * TURN * 3 + i * 2.3)) * std::min(1.0, much * 1.5));
            }
        // A string of small ones on two poles over the jetty, which are paper by day.
        double lit = Light::LampAt(H, std::max(sky.Rain, sky.Snow));
        for (int side = 0; side < 2; side++) for (int j = 0; j < 22; j++) Tone(M::Round((side ? 88.5 : 66) * K), WATER - 1 - j, 0.1f);
        for (int x = 66 * K; x <= 88.5 * K; x++) { double f = (x - 66.0 * K) / (22.5 * K); Tone(x, WATER - 22 + M::Round(4 * 5 * f * (1 - f)), 0.2f); }
        for (int i = 0; i < 6; i++)
        {
            double f = (i + 0.5) / 6;
            int x = M::Round((66 + 22.5 * f + std::sin(t * TURN + i) * 0.25) * K), y = WATER - 21 + M::Round(4 * 5 * f * (1 - f));
            if (lit > 0.1) Glow(x, y + 2, 8, 0.8 * lit);
            for (int j = 0; j < 5; j++) for (int k = -1; k <= 2; k++) if ((j > 0 && j < 4) || k == 0 || k == 1) Tone(x + k, y + j, (float)M::Lerp(j == 2 ? 1.5 : 2.6, 3.2, lit));
        }
    }
    /// Where the top is cut off, what hangs high comes down.
    double shift(double y) const { return top > 0 ? (64 - y) * 0.45 : 0; }
    void Lantern(int x, int y, int size, double beat)
    {
        if (Written(x, y)) return;
        int w = size == 2 ? 1 : size - 1, h = size == 2 ? 3 : size * 2 - 1;
        Glow(x, y, size * 4.2, 1.15 * beat);
        for (int j = -h; j <= h / 2; j++)
        {
            // Narrow at the crown, widest a little above the flame.
            double f = (j + h) / (h * 1.5);
            int half = M::Round(w * (f < 0.2 ? 0.6 : f < 0.8 ? 1 : 0.75));
            for (int k = -half; k <= half; k++)
                Tone(x + k, y + j, f > 0.55 || std::abs(k) < half ? 3.2f : 2.3f);
        }
        if (size > 3) for (int k = -w / 2; k <= w / 2; k++) Tone(x + k, y + h / 2 + 1, 1.2f);
    }
    void Glow(int cx, int cy, double r, double much)
    {
        for (int y = M::Floor(cy - r); y <= cy + r; y++)
            for (int x = M::Floor(cx - r); x <= cx + r; x++)
            {
                if (x < 0 || x >= CW || y < 0 || y >= WATER) continue;
                double d = M::Hypot(x - cx, y - cy) / r;
                if (d < 1) { float& v = scene->tone[y * CW + x]; v = (float)std::max((double)v, std::min(2.1, v + (1 - d) * (1 - d) * much * 1.25)); }
            }
    }

    // ---- northern lights ----
    void Curtains()
    {
        double w = t * TURN, shown = M::Smooth(0.25, 1, Evening());
        if (shown < 0.02) return;
        for (int x = 0; x < CW; x++)
        {
            double u = x / (double)K;
            for (int c = 0; c < 2; c++)
            {
                double foot = (c == 0 ? 45 : 31) + 6.5 * std::sin(u / (c ? 17.0 : 23.0) + c * 2.1 + 0.35 * std::sin(w + c)) + 2.6 * std::sin(u / 6.1 + c + 0.5 * std::sin(w + 1));
                foot += shift(foot) * 0.8;
                double folds = 0.62 + 0.38 * std::sin(u / 9.5 + c * 1.3 + 0.9 * std::sin(w * 1 + u / 40));
                double rays = 0.62 + 0.38 * std::sin(u * 1.55 + 2.2 * std::sin(u / 5.3) + std::sin(w + u / 11) * 1.4);
                double tall = (c == 0 ? 25 : 17) * (0.55 + 0.45 * folds), much = (c == 0 ? 2.9 : 2.3) * (0.35 + 0.65 * folds) * rays;
                for (int y = std::max(0, M::Floor((foot - tall * 1.6) * K)); y < std::min((int)WATER, M::Round((foot + 1.5) * K)); y++)
                {
                    int i = y * CW + x;
                    if (scene->mat[i] != Scene::SKY) continue;
                    double up = foot - y / (double)K, k = up < 0 ? 1 + up / 1.5 : std::exp(-up / tall * 2.1);
                    double quiet = Written(x, y) ? 0.45 : 1;
                    float& v = scene->tone[i];
                    v = (float)std::max((double)v, std::min(3.0, v + much * k * quiet * shown));
                }
            }
        }
    }

    // ---- the beach ----
    static void Sea(Scene& s)
    {
        for (int x = 0; x < CW; x++)
        {
            double u = Scene::Unit(x);
            // Two headlands far out, and nothing else before the horizon.
            double left = 71 - 7.5 * std::exp(-std::pow((u + 2) / 17, 2)) - 3.6 * std::exp(-std::pow((u - 22) / 9, 2)) - (M::Noise(u / 2.2, 5) - 0.5) * 1.3;
            double right = 71 - 5 * std::exp(-std::pow((u - 140) / 13, 2)) - (M::Noise(u / 2.0, 9) - 0.5) * 1.1;
            for (int y = 0; y < SH; y++)
            {
                double v = Scene::Unit(y);
                if (y >= WATER) { s.Put(x, y, Scene::LAKE, 1, 0); continue; }
                if ((v >= left && u < 38) || (v >= right && u > 118)) s.Put(x, y, Scene::MID, 0.75 + (M::Noise(u / 1.3, v) - 0.5) * 0.5, 0);
            }
        }
    }
    static double SandTop(double u) { return 100.5 - 12.5 * M::Smooth(62, 138, u) - M::Smooth(30, -10, u) * 2 + std::sin(u / 13) * 0.9; }
    /// A low card has no palms: they would reach into the clock.
    bool Palmed(int i) const { return up == 0 && palms[i] != 0; }
    /// Dry sand is light by day. The palms before it stay dark, and a wet edge lies along the water.
    void Dry()
    {
        double light = M::Lerp(2.35, 0.55, night) - 0.5 * sky.Storm * (1 - night);
        for (int y = 80 * K - up; y < SH - up; y++)
            for (int x = 0; x < CW; x++)
            {
                int i = y * CW + x;
                if (sand[(y + up) * CW + x] == 0 || Palmed(i + up * CW)) continue;
                double in = (y + up) - SandTop(Scene::Unit(x)) * K, v = light + (M::Noise(x / 9.0, y / 2.5) - 0.5) * 0.8 + (M::Hash(x, y) > 0.965 ? -0.9 : 0) - (in < 5 + 2 * std::sin(x / 21.0) ? 0.75 : 0) - in * 0.008 + settled * 0.8;
                v = M::Clamp(v, 0, 3);
                int f = (int)v;
                scene->Idx[i] = (byte)std::min(3, (v - f - 0.06) / 0.88 > M::Bayer[(y & 7) * 8 + (x & 7)] ? f + 1 : f);
            }
    }
    static void Palm(Scene& s, double foot, double base, double height, double lean, double r, int seed)
    {
        Rng g(seed);
        int n = M::Round(height * K);
        double tx = 0, ty = 0;
        for (int j = 0; j <= n; j++)
        {
            double f = j / (double)n;
            tx = foot + lean * f * f; ty = base - height * f;
            int w = f < 0.15 ? 4 : f < 0.6 ? 3 : 2;
            for (int k = 0; k < w; k++) s.SetBank(M::Round(tx * K) - w / 2 + k, M::Round(ty * K));
        }
        // Fronds: arcs that rise a little and droop, with leaflets hanging from them.
        for (int i = 0; i < 9; i++)
        {
            double side = i < 5 ? 1 : -1, k = i < 5 ? i / 4.0 : (i - 5) / 3.0, reach = r * (0.75 + 0.25 * g.Next()) * (k < 0.2 ? 0.75 : 1), rise = r * (0.62 - k * 0.72), sag = r * (0.55 + k * 0.5);
            for (double f = 0; f <= 1; f += 0.02)
            {
                double x = tx + side * reach * f, y = ty - rise * std::sin(f * Math::PI * 0.6) + sag * f * f * f;
                int cx = M::Round(x * K), cy = M::Round(y * K), leaf = M::Round(std::sin(f * Math::PI) * r * 0.34 + 1);
                s.SetBank(cx, cy); s.SetBank(cx, cy + 1);
                if ((cx & 1) == 0) for (int j = 0; j < leaf; j++) s.SetBank(cx - (int)(side * j / 3), cy + j);
            }
        }
        for (int k = 0; k < 4; k++) for (int j = 0; j < 3; j++) s.SetBank(M::Round(tx * K) - 2 + k, M::Round(ty * K) + 1 + j);
    }
    /// The sand without what grows on it.
    Arr<byte> sand, palms;
    void Sand(Scene& s)
    {
        for (int x = 0; x < CW; x++)
            for (int y = M::Round(SandTop(Scene::Unit(x)) * K); y < SH; y++) s.SetBank(x, y);
        Arr<byte> bare(CW * SH);
        for (int i = 0; i < bare.Length; i++) bare[i] = s.bank[i];
        Palm(s, 121, 94, 37, -9, 15, 4);
        Palm(s, 131, 92, 24, 5, 11, 9);
        sand = Arr<byte>(CW * SH);
        // Grass at the foot of the palms.
        Rng g(6);
        for (int i = 0; i < 26; i++)
        {
            double u = 104 + g.Next() * 34, h = 1.5 + g.Next() * 3.5, lean = (g.Next() - 0.5) * 3;
            for (int j = 0; j < h * K; j++) { double f = j / (h * K); s.SetBank(M::Round((u + lean * f * f) * K), M::Round(SandTop(u) * K) - j); }
        }
        for (int i = 0; i < sand.Length; i++) sand[i] = bare[i];
        // What the palms cover: draw them alone, and take that away.
        Arr<byte> all = s.bank;
        s.bank = Arr<byte>(CW * SH);
        Palm(s, 121, 94, 37, -9, 15, 4); Palm(s, 131, 92, 24, 5, 11, 9);
        palms = s.bank;
        s.bank = all;
    }
    void Surf()
    {
        // Lines of foam run up the sand and slip back.
        double w = t * TURN;
        float foam = (float)M::Lerp(3.1, 2.3, night);
        for (int x = 0; x < CW; x++)
        {
            double u = Scene::Unit(x), edge = SandTop(u) * K;
            for (int n = 0; n < 3; n++)
            {
                double far = 2 + n * 9 + 2.2 * std::sin(w - n * 1.4) + 2.4 * std::sin(u / (7.0 + n * 3) + n * 2) + (M::Noise(u / 2, n * 7) - 0.5) * 3;
                int y = M::Round(edge - far), thick = n == 0 ? 3 : n == 1 ? 2 : 1;
                if (n > 0 && std::sin(u / (5.0 + n * 2) + n * 3 + std::sin(w + n)) < (n == 1 ? -0.35 : 0.25)) continue;
                for (int j = 0; j < thick; j++) { int yy = y + j; if (yy > WATER + 4 && yy < SH) scene->tone[yy * CW + x] = n == 0 ? foam : foam - 0.35f; }
                // Wet sand under the first one mirrors the sky.
            }
        }
        // A small sail far out, with a light by night.
        float sail = (float)M::Lerp(3.1, 1.7, night);
        int bx = M::Round((31 + std::sin(w) * 0.3) * K), by = WATER + 3;
        for (int j = 0; j < 14; j++) for (int k = 0; k <= j / 2; k++) { scene->tone[(by - 3 - 13 + j) * CW + bx + 1 + k] = sail; if (k < j / 3) scene->tone[(by - 3 - 13 + j) * CW + bx - 1 - k] = sail - 0.6f; }
        for (int j = 0; j < 3; j++) for (int k = -6 + j; k <= 8 - j; k++) scene->tone[(by - 2 + j) * CW + bx + k] = 0.1f;
        if (night > 0.4) for (int j = 0; j < 2; j++) for (int k = 0; k < 2; k++) scene->tone[(by - 5 + j) * CW + bx - 4 + k] = 3.2f;
    }

    // ---- fireflies ----
    /// A few over the bank by day.
    void Butterflies()
    {
        if (night > 0.25 || std::max(sky.Rain, sky.Snow) > 0.1 || sky.Storm > 0.9) return;
        for (int i = 0; i < 7; i++)
        {
            double a = M::Hash(i, 90), p = M::Hash(i, 91) * 6.28;
            int x = M::Round((a * 122 + 8 + 5 * std::sin(t * TURN + p)) * K), y = M::Round((84 + M::Hash(i, 92) * 12 + 2.5 * std::sin(2 * t * TURN + p * 2)) * K) - up;
            bool open = M::Floor(t / Scene::LOOP * 40 + i * 3) % 4 < 2;
            for (int side = -1; side <= 1; side += 2)
            {
                Ink(x + side, y - 1, 3); Ink(x + side, y, 3);
                if (open) { Ink(x + side * 2, y - 2, 3); Ink(x + side * 2, y - 1, 3); Ink(x + side * 3, y - 2, 2); Ink(x + side * 2, y + 1, 2); }
                else Ink(x + side, y - 2, 3);
            }
            Ink(x, y, 0); Ink(x, y - 1, 0); Ink(x, y + 1, 0);
        }
    }
    void Flies()
    {
        double much = M::Smooth(0.15, 0.9, night) * (1 - std::max(sky.Rain, sky.Snow));
        for (int i = 0; i < 38 * much; i++)
        {
            double a = M::Hash(i, 70), b = M::Hash(i, 71), p = M::Hash(i, 72);
            double x = a * 134 + 2 + std::sin(t * TURN + p * 6.28) * (1.5 + b * 2.5), y = 62 + b * 42 + std::sin(t * TURN * (1 + i % 2) + p * 9) * 1.8;
            double glow = std::sin(t * TURN * (1 + i % 2) + p * 6.28 * 3);
            if (glow < -0.25) continue;
            int cx = M::Round(x * K), cy = M::Round(y * K) - up;
            if (cy >= SH - up - 3 || Written(cx, cy)) continue;
            bool full = glow > 0.35;
            if (i % 3 == 0 && full) Shine(cx, cy);
            Ink(cx, cy, 3); Ink(cx + 1, cy, 3); Ink(cx, cy + 1, 3); Ink(cx + 1, cy + 1, 3);
            if (full) { Ink(cx - 1, cy, 2); Ink(cx + 2, cy + 1, 2); Ink(cx, cy - 1, 2); Ink(cx + 1, cy + 2, 2); Ink(cx + 2, cy, 2); Ink(cx - 1, cy + 1, 2); Ink(cx + 1, cy - 1, 2); Ink(cx, cy + 2, 2); }
        }
    }
    /// A loose ring of light through the screen.
    void Shine(int cx, int cy)
    {
        for (int y = -6; y <= 7; y++) for (int x = -6; x <= 7; x++)
        {
            double d = M::Hypot(x - 0.5, y - 0.5) / 7;
            if (d < 1 && (1 - d) * 0.75 > M::Screen(cx + x, cy + y)) { int i = (cy + y) * CW + cx + x; if (cx + x >= 0 && cx + x < CW && cy + y >= 0 && cy + y < SH && scene->Idx[i] < 2) Ink(cx + x, cy + y, scene->Idx[i] + 1); }
        }
    }

    // ---- misty hills ----
    static constexpr int RIDGES = 4;
    Arr<float> ridge, veil, frontTone, frontTurn; Arr<byte> front;
    static double Hump(double u, double at, double wide) { double d = (u - at) / wide; return std::exp(-d * d); }
    static double FrontLine(double u) { return 68 + 30 * M::Smooth(-14, 84, u) - 3.5 * Hump(u, 20, 9) - 7 * M::Smooth(104, 142, u) + (M::Noise(u / 6, 63) - 0.5) * 2; }
    void Hills(Scene& s)
    {
        ridge = Arr<float>(CW * RIDGES); veil = Arr<float>(CW * SH);
        front = Arr<byte>(CW * SH); frontTone = Arr<float>(CW * SH); frontTurn = Arr<float>(CW * SH);
        for (int x = 0; x < CW; x++)
        {
            double u = Scene::Unit(x);
            ridge[x] = (float)(62 - 9.5 * Hump(u, 40, 15) - 5 * Hump(u, 70, 9) - 6.5 * Hump(u, 112, 20) + (M::Noise(u / 6, 11) - 0.5) * 3 + (M::Noise(u / 1.6, 12) - 0.5) * 0.9);
            ridge[CW + x] = (float)(68.5 - 7.5 * Hump(u, 124, 20) - 5 * Hump(u, 60, 15) - 3 * Hump(u, 4, 16) + (M::Noise(u / 5, 21) - 0.5) * 2.6 - Scene::Spires(u, 1.1, 0.1, 0.9, 22));
            ridge[CW * 2 + x] = (float)(76 - 6 * Hump(u, 91, 15) - 6 * Hump(u, 16, 20) + (M::Noise(u / 5, 31) - 0.5) * 2.4 - Scene::Spires(u, 1.4, 0.3, 2, 32));
            ridge[CW * 3 + x] = (float)(86 - 7.5 * Hump(u, 126, 17) - 5 * Hump(u, 66, 11) + (M::Noise(u / 5, 41) - 0.5) * 2.4 - Scene::Spires(u, 1.8, 0.7, 3.6, 42));
            for (int y = 0; y < SH; y++) veil[y * CW + x] = (float)(M::Fbm(u / 11, Scene::Unit(y) / 3.2) - 0.5);
        }
        // The near slope, with its wood, is painted once and kept.
        for (int x = 0; x < CW; x++)
            for (int y = std::max(0, M::Round(FrontLine(Scene::Unit(x)) * K)); y < SH; y++) s.Put(x, y, Scene::TREE, 0.18 + (M::Noise(x / 3.0, y / 2.0) - 0.5) * 0.7, 0);
        Rng g(29);
        for (int row = 0; row < 6; row++)
            for (double u = -3 + row * 1.3; u < 142; u += 2.6 + g.Next() * 2.8)
            {
                double foot = FrontLine(u) + 1 + row * (3.4 + row * 0.5) + g.Next() * 2, grown = 0.75 + row * 0.13;
                if (foot > 112) continue;
                if (g.Next() < 0.2) Crown(s, u, foot, (1.6 + g.Next() * 1.1) * grown, (int)(u * 7) + row * 100);
                else s.Pine(u, foot, (6 + g.Next() * 6.5) * grown, (1.8 + g.Next() * 0.9) * grown, 0.04);
            }
        for (int i = 0; i < CW * SH; i++)
        {
            front[i] = s.mat[i] == Scene::TREE; frontTone[i] = s.bas[i]; frontTurn[i] = s.turn[i];
            s.mat[i] = i < WATER * CW ? Scene::SKY : Scene::LAKE; s.bas[i] = i < WATER * CW ? 0 : 1; s.turn[i] = 0;
        }
    }
    /// A round tree, gold where the light falls on it.
    static void Crown(Scene& s, double ux, double foot, double r, int seed)
    {
        double cy = foot - r * 1.5;
        for (int y = M::Floor((cy - r * 1.5) * K); y <= foot * K; y++)
            for (int x = M::Floor((ux - r) * K); x <= (ux + r) * K; x++)
            {
                double dx = (x / (double)K - ux) / r, dy = (y / (double)K - cy) / (r * 1.5);
                // Narrower at the top, and ragged.
                if (dx * dx * (dy < 0 ? 1.5 : 1) + dy * dy > 1 - M::Hash(x, y + seed) * 0.55) continue;
                s.Put(x, y, Scene::TREE, 1.45 - dy * 0.75 + (M::Hash(x + 5, y + seed) - 0.5) * 0.9, dx * 0.7);
            }
    }
    /// The hills one behind another, and the mist that lies between them and breathes.
    void Valley()
    {
        double w = t * TURN, horizon = tones[1], mist = tones[9], lit = (1 - night) * (1 - sky.Storm * 0.85), foggy = std::max((double)sky.Fog, 0.35 * sky.Rain);
        Body sun = scene->SunAt(H), moon = scene->Lower(Light::MoonAt(H));
        bool bySun = sun.Up && night < 0.6;
        double lx = bySun ? sun.X : moon.X, shine = bySun ? lit : moon.Up ? 0.55 * night * scene->MoonShine() * (1 - sky.Storm) : 0;
        static const double Far[] = { 0.74, 0.54, 0.34, 0.16 }, Raise[] = { 0, 0.12, 0.35, 0.6 };
        // Two veils that slide past each other.
        int sway[RIDGES + 1], back[RIDGES + 1];
        auto within = [](int x) { return x < 0 ? -x - 1 : x >= CW ? 2 * CW - 1 - x : x; };
        for (int k = 0; k <= RIDGES; k++) { sway[k] = M::Round(std::sin(w + k * 1.7) * (9 + k * 2)); back[k] = M::Round(std::cos(w + k * 1.1) * (7 + k * 2)); }
        for (int x = 0; x < CW; x++)
        {
            double u = Scene::Unit(x), beam = std::exp(-std::abs(u - lx) / 26) * shine;
            double lineAt[RIDGES], swell[RIDGES];
            for (int k = 0; k < RIDGES; k++)
            {
                lineAt[k] = ridge[k * CW + x] - Raise[k] * up / (double)K * 0.55;
                swell[k] = 1.5 * std::sin(u / 12 + k * 1.9 + 0.9 * std::sin(w + k)) + 0.9 * std::sin(u / 4.7 + k * 2.3 + 1.2 * std::sin(w + k * 2 + 1)) + 0.5 * std::sin(w + u / 15);
            }
            int from = SH;
            for (int k = 0; k < RIDGES; k++) from = std::min(from, M::Round(lineAt[k] * K));
            for (int y = std::max(0, from); y < SH - up; y++)
            {
                double v = Scene::Unit(y);
                int k = RIDGES - 1;
                while (k > 0 && v < lineAt[k]) k--;
                double d = v - lineAt[k];
                if (d < 0) continue;
                double still = veil[y * CW + x], puff = veil[y * CW + within(x + sway[k])] * 0.75 + veil[(SH - 1 - y) * CW + within(x + back[k])] * 0.75;
                double hill = M::Lerp(0.05, horizon * (0.92 - 0.12 * night), Far[k] + foggy * 0.25) + still * 0.35 + (k > 1 && d < 1 ? lit * 0.12 : 0) + settled * (d < 2 + k ? 0.9 : 0.35) * (1 - night * 0.5);
                double bank = mist - 0.16 + puff * 1.15 + beam * 0.75 - k * 0.07 + night * 0.3;
                double deep = M::Smooth(0.6 - foggy * 2, 6.2 - k * 0.2 - foggy * 2, d + swell[k] * 0.8 + puff * 3);
                scene->tone[y * CW + x] = (float)M::Clamp(M::Lerp(hill, bank, deep * 0.96), 0, 3.1);
            }
        }
        // The near slope.
        int lift = M::Round(up * 0.56);
        double side = M::Clamp((lx - 66) / 40, -1, 1);
        for (int y = 40 * K; y < SH - up; y++)
            for (int x = 0; x < CW; x++)
            {
                int i = (y + lift) * CW + x;
                if (front[i] == 0) continue;
                double b = frontTone[i], n = frontTurn[i], o = b * M::Lerp(1, 0.62, night) * (1 - 0.3 * sky.Storm) + n * side * 0.5 * lit + (lit - 0.6) * 0.12;
                if (settled > 0) o += settled * (1 - night * 0.45) * (b > 0.4 ? 1.7 : b > 0.27 ? 0.5 : 0);
                // The mist reaches its lower edge.
                double low = (Scene::Unit(y) - (72 - up * 0.2)) / 30, over = M::Smooth(0.35, 1.2, low + veil[y * CW + (x + sway[4] + CW) % CW] * 1.2 + 0.05 * std::sin(x / 14.0 + w)) * 0.5 * (0.35 + foggy);
                scene->tone[y * CW + x] = (float)M::Clamp(M::Lerp(o, mist, over), 0, 3.1);
            }
    }

    bool Written(int x, int y) const { return (x < wordsRight && y - top < wordsFoot && y >= top) || (x > numbersLeft && y - top < numbersFoot && y >= top); }
    void Ink(int x, int y, int k) { if (x >= 0 && x < CW && y >= 0 && y < SH) scene->Idx[y * CW + x] = (byte)k; }
    void Tone(int x, int y, float v) { if (x >= 0 && x < CW && y >= 0 && y < WATER) scene->tone[y * CW + x] = v; }
};
}
