// The scenes that only the iPhone has: blossoms, lanterns, northern lights, a beach at sunset and fireflies.
// Each is the same printed picture with its own inks, its own hours and a few things that move. All movement
// starts over after Scene::LOOP seconds. Lengths are in units of the scene, 138 across; K cells make one.
#pragma once
#include "Overlay.hpp"

namespace pixel {

enum class Look { Weather, Blossoms, Lanterns, Aurora, Beach, Fireflies };

struct Extra
{
    static constexpr int K = Scene::K, CW = Scene::CW, SH = Scene::SH, WATER = Scene::WATER;
    static constexpr double TURN = 2 * Math::PI / Scene::LOOP;

    Look look;
    std::unique_ptr<Scene> scene;
    std::unique_ptr<Day> day;
    /// Set before each picture: seconds into the loop, and where the words are, in cells.
    double t = 0; int wordsRight = 116, wordsFoot = 62, numbersLeft = 96, numbersFoot = 88, top = 0;

    explicit Extra(Look l) : look(l)
    {
        Scene::Maker land, trees, shore;
        if (l == Look::Blossoms) trees = [](Scene& s) { Orchard(s); };
        if (l == Look::Beach) { land = [](Scene& s) { Sea(s); }; shore = [](Scene& s) { Sand(s); }; }
        scene = std::make_unique<Scene>(land, trees, shore);
        scene->Loop = Scene::LOOP;
        if (l == Look::Weather) return;
        Arr<HourEntry> e(25);
        for (int i = 0; i < 25; i++) e[i] = HourEntry(20, Sky::Clear, -1);
        day = std::make_unique<Day>(e, 6, 20 + 2 / 60.0, false); // its clock is the scene's own
        day->stops = Colours(l);
        if (l == Look::Beach) { scene->Lonely = true; }
        scene->Moonless = l == Look::Lanterns || l == Look::Aurora;
        if (l == Look::Lanterns) scene->OnSky = [this] { Lanterns(); };
        if (l == Look::Aurora) scene->OnSky = [this] { Curtains(); };
        if (l == Look::Beach) scene->OnAll = [this] { Surf(); };
        if (l == Look::Fireflies) scene->OnInk = [this] { Flies(); };
        if (l == Look::Blossoms) scene->OnInk = [this] { Petals(); };
    }

    /// The scene's own hour for an hour of the clock: the night scenes stay in the night, the beach before dusk.
    double Hour(double h, double real) const
    {
        switch (look) {
            case Look::Lanterns: case Look::Aurora: case Look::Fireflies: { double v = 20.7 + h / 24 * 7.4; return v >= 24 ? v - 24 : v; }
            case Look::Beach: return 18.75 + h / 24 * 1.35;
            default: return real;
        }
    }

    // ---- inks: dark to light, the ground, then how they are used (see Inks) ----
    static Stop At(double h, const char* hexes, Arr<double> tone) { return Stop(h, Inks(hexes, tone)); }
    static Arr<Stop> Colours(Look l)
    {
        Arr<double> night{ 0.04, 1.95, 1.75, 0.62, 0, 0.06, 0, 10, 1.1, 1.4, 1 };
        switch (l) {
            case Look::Blossoms: return Arr<Stop>{
                At(0, "160f2a 3a2a5c b985ab ffe3e6 2a2046", night),
                At(4.4, "1c1433 46326a c78fb0 ffe6e2 33284f", { 0.2, 2, 1.6, 0.6, 0.03, 0.1, 0.2, 12, 1.3, 1.7, 1 }),
                At(6.2, "2c1b3c 7a4a7e f0a3b0 ffe9d8 b98a9d", { 0.85, 2.2, 1.6, 0.5, 0.05, 0.2, 0.85, 13, 2, 2.3, 0.9 }),
                At(8.6, "34304f 6a86ac f2b3c4 fff4ea e9cdd2", { 1, 2.4, 1.5, 0.8, 0.1, 0.22, 0.8, 10, 3, 2.6, 0.9 }),
                At(12, "2c3a5c 5f9cc4 f4b9ca fff8f0 ecd6da", { 1, 2.35, 1.6, 0.9, 0.05, 0.15, 0.7, 9, 3.1, 2.6, 0.9 }),
                At(16, "33345a 6c8fba f4b2c2 fff3e6 ebcfd2", { 1, 2.4, 1.5, 0.85, 0.08, 0.2, 0.8, 10, 3, 2.6, 0.9 }),
                At(18.7, "331c3a a8517a f8a08f ffe5c4 dd9c98", { 1, 2.3, 1.4, 0.6, 0, 0.12, 1, 12, 2.4, 2.4, 1.1 }),
                At(20.3, "20163a 543c78 e08aa2 ffdcd0 7c5a80", { 0.6, 2.2, 1.7, 0.45, 0, 0.08, 0.6, 14, 1.6, 2, 0.9 }),
                At(21.6, "170f2c 3d2c60 bd87ae ffe3e4 2c2148", { 0.08, 2, 1.75, 0.62, 0, 0.06, 0, 10, 1.2, 1.5, 1 }),
                At(24, "160f2a 3a2a5c b985ab ffe3e6 2a2046", night) };
            case Look::Lanterns: return Arr<Stop>{
                At(0, "0c1030 2b2a5e d6844f ffe2a0 1a1c44", { 0.05, 1.5, 1.9, 0.62, 0, 0.05, 0, 10, 1, 1.2, 0.8 }),
                At(4.8, "14153a 3a3270 e08f5c ffe6ac 24244f", { 0.25, 1.8, 1.7, 0.6, 0, 0.08, 0, 10, 1, 1.4, 0.8 }),
                At(20.6, "1a1636 4d3570 ea8a58 ffdf9e 332a58", { 0.4, 2, 1.7, 0.55, 0, 0.08, 0, 12, 1.3, 1.6, 0.8 }),
                At(22, "0e1132 2f2c62 d8864f ffe2a0 1c1e47", { 0.08, 1.6, 1.9, 0.62, 0, 0.05, 0, 10, 1, 1.2, 0.8 }),
                At(24, "0c1030 2b2a5e d6844f ffe2a0 1a1c44", { 0.05, 1.5, 1.9, 0.62, 0, 0.05, 0, 10, 1, 1.2, 0.8 }) };
            case Look::Aurora: return Arr<Stop>{
                At(0, "07101f 173a52 46b892 dcf9d0 0f2a3c", { 0.02, 1.25, 1.9, 0.62, 0, 0.05, 0, 10, 1, 1.2, 0.7 }),
                At(4.8, "0b1830 24486a 5fc4a8 e6fad8 173650", { 0.15, 1.6, 1.8, 0.62, 0, 0.08, 0, 10, 1, 1.4, 0.7 }),
                At(20.6, "0f1a38 33406e 6cc0ae e8f6d4 22335a", { 0.25, 1.7, 1.8, 0.6, 0, 0.08, 0, 12, 1.2, 1.5, 0.7 }),
                At(22, "081122 193c56 4abb96 def9d0 102c40", { 0.04, 1.3, 1.9, 0.62, 0, 0.05, 0, 10, 1, 1.2, 0.7 }),
                At(24, "07101f 173a52 46b892 dcf9d0 0f2a3c", { 0.02, 1.25, 1.9, 0.62, 0, 0.05, 0, 10, 1, 1.2, 0.7 }) };
            case Look::Beach: return Arr<Stop>{
                At(18.5, "24203c 3f7f92 f6b07a fff0c8 e9b88c", { 0.95, 2.5, 1.35, 0.6, 0, 0.1, 1, 14, 2.6, 2.4, 1.2 }),
                At(19.3, "2a1b3a b04a6a f99d6c ffe7b2 e59a7c", { 0.95, 2.4, 1.35, 0.56, 0, 0.12, 1, 15, 2.4, 2.4, 1.25 }),
                At(20.2, "1f1838 6a3c78 ee8078 ffd9ac a8688a", { 0.7, 2.3, 1.5, 0.5, 0, 0.1, 0.9, 16, 2, 2.2, 1.1 }) };
            default: return Arr<Stop>{
                At(0, "08161a 1c4442 7ea35c fbf3a6 12302f", { 0.04, 1.75, 1.8, 0.62, 0, 0.06, 0, 10, 1.1, 1.5, 0.9 }),
                At(4.8, "0f2026 2a5852 94b36c fbf4b4 1c3f3e", { 0.2, 1.95, 1.7, 0.6, 0, 0.1, 0, 12, 1.2, 1.7, 0.9 }),
                At(20.6, "14233a 2d5a62 b3b56c fdf0b0 234650", { 0.4, 2.05, 1.7, 0.55, 0, 0.1, 0, 12, 1.3, 1.8, 0.9 }),
                At(22, "09181d 1e4745 82a65e fbf3a6 133333", { 0.06, 1.8, 1.8, 0.62, 0, 0.06, 0, 10, 1.1, 1.5, 0.9 }),
                At(24, "08161a 1c4442 7ea35c fbf3a6 12302f", { 0.04, 1.75, 1.8, 0.62, 0, 0.06, 0, 10, 1.1, 1.5, 0.9 }) };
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
        // x, y, size. The large ones are near; none hangs behind the words.
        static const double L[] = { 13, 49, 4, 31, 41, 3, 60, 35, 3, 71, 55, 5, 86, 46, 3, 45, 58, 3, 101, 52, 2, 117, 50, 4, 131, 57, 3, 3, 60, 2, 58, 47, 2, 127, 45, 2 };
        for (int i = 0; i < (int)(sizeof L / sizeof *L); i += 3)
        {
            double x = L[i] + std::sin(t * TURN + i) * 0.8, y = L[i + 1] + std::sin(t * TURN + i * 1.7) * (0.6 + L[i + 2] * 0.18);
            double beat = 0.9 + 0.1 * std::sin(t * TURN * 3 + i * 2.3);
            Lantern(M::Round(x * K), M::Round((y + shift(y)) * K), (int)L[i + 2], beat);
        }
        // A string of small ones along the jetty.
        for (int i = 0; i < 5; i++)
        {
            int x = M::Round((74.5 + i * 3.5) * K), y = WATER - 7 + (i % 2) + M::Round(std::sin(t * TURN + i) * 0.4);
            Glow(x, y, 7, 0.8);
            for (int j = 0; j < 3; j++) for (int k = 0; k < 2; k++) Tone(x + k, y + j, 3.2f);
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
        double w = t * TURN;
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
                    v = (float)std::max((double)v, std::min(3.0, v + much * k * quiet));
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
    static void Sand(Scene& s)
    {
        for (int x = 0; x < CW; x++)
            for (int y = M::Round(SandTop(Scene::Unit(x)) * K); y < SH; y++) s.SetBank(x, y);
        Palm(s, 121, 94, 37, -9, 15, 4);
        Palm(s, 131, 92, 24, 5, 11, 9);
        // Grass at the foot of the palms.
        Rng g(6);
        int tx, ty;
        (void)tx; (void)ty;
        for (int i = 0; i < 26; i++)
        {
            double u = 104 + g.Next() * 34, h = 1.5 + g.Next() * 3.5, lean = (g.Next() - 0.5) * 3;
            for (int j = 0; j < h * K; j++) { double f = j / (h * K); s.SetBank(M::Round((u + lean * f * f) * K), M::Round(SandTop(u) * K) - j); }
        }
    }
    void Surf()
    {
        // Lines of foam run up the sand and slip back.
        double w = t * TURN;
        for (int x = 0; x < CW; x++)
        {
            double u = Scene::Unit(x), edge = SandTop(u) * K;
            for (int n = 0; n < 3; n++)
            {
                double far = 2 + n * 9 + 2.2 * std::sin(w - n * 1.4) + 2.4 * std::sin(u / (7.0 + n * 3) + n * 2) + (M::Noise(u / 2, n * 7) - 0.5) * 3;
                int y = M::Round(edge - far), thick = n == 0 ? 3 : n == 1 ? 2 : 1;
                if (n > 0 && std::sin(u / (5.0 + n * 2) + n * 3 + std::sin(w + n)) < (n == 1 ? -0.35 : 0.25)) continue;
                for (int j = 0; j < thick; j++) { int yy = y + j; if (yy > WATER + 4 && yy < SH) scene->tone[yy * CW + x] = n == 0 ? 3.1f : 2.75f; }
                // Wet sand under the first one mirrors the sky.
            }
        }
        // A small sail far out.
        int bx = M::Round((31 + std::sin(w) * 0.3) * K), by = WATER + 3;
        for (int j = 0; j < 14; j++) for (int k = 0; k <= j / 2; k++) { scene->tone[(by - 3 - 13 + j) * CW + bx + 1 + k] = 3.1f; if (k < j / 3) scene->tone[(by - 3 - 13 + j) * CW + bx - 1 - k] = 2.4f; }
        for (int j = 0; j < 3; j++) for (int k = -6 + j; k <= 8 - j; k++) scene->tone[(by - 2 + j) * CW + bx + k] = 0.1f;
    }

    // ---- fireflies ----
    void Flies()
    {
        for (int i = 0; i < 38; i++)
        {
            double a = M::Hash(i, 70), b = M::Hash(i, 71), p = M::Hash(i, 72);
            double x = a * 134 + 2 + std::sin(t * TURN + p * 6.28) * (1.5 + b * 2.5), y = 62 + b * 42 + std::sin(t * TURN * (1 + i % 2) + p * 9) * 1.8;
            double glow = std::sin(t * TURN * (1 + i % 2) + p * 6.28 * 3);
            if (glow < -0.25) continue;
            int cx = M::Round(x * K), cy = M::Round(y * K) - top;
            if (cy >= SH - top - 3 || Written(cx, cy)) continue;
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

    bool Written(int x, int y) const { return (x < wordsRight && y - top < wordsFoot && y >= top) || (x > numbersLeft && y - top < numbersFoot && y >= top); }
    void Ink(int x, int y, int k) { if (x >= 0 && x < CW && y >= 0 && y < SH) scene->Idx[y * CW + x] = (byte)k; }
    void Tone(int x, int y, float v) { if (x >= 0 && x < CW && y >= 0 && y < WATER) scene->tone[y * CW + x] = v; }
};
}
