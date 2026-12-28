// The small things that make a card somebody's own, the same in every scene: two people by the water with their puppy,
// a house on the other shore, stars of one's own, a shooting star, and what a special day brings. Each can be left out,
// and without them the weather is drawn as on Windows. Positions are in cells.
#pragma once
#include "pixel.h"
#include "Extra.hpp"

namespace pixel {

struct Own
{
    static constexpr int CW = Scene::CW, SH = Scene::SH, WATER = Scene::WATER;
    enum Stage { SKY, LAND, INK };
    struct Mine { std::vector<float> Stars; std::vector<uint8_t> Lines; };
    static Mine& Kept() { static Mine m; return m; }

    Extra& x; Scene& s; const PixelAsk& a;
    double lamp, wet; bool dark, beach, hills;
    /// Where they sit: the first cell from the left, and the last row.
    int px, py;

    Own(Extra& e, const PixelAsk& ask) : x(e), s(*e.scene), a(ask)
    {
        wet = std::max(x.sky.Rain, x.sky.Snow);
        lamp = Light::LampAt(x.H, wet); dark = x.night > 0.45;
        beach = x.look == Look::Beach; hills = x.look == Look::Hills;
        // On a low card they keep away from the date.
        px = x.top > 0 ? 80 : 112;
        py = SH - x.up - (hills ? 8 : beach ? 5 : 14);
    }
    bool Has(int what) const { return (a.extras & what) != 0; }

    void Draw(Stage at)
    {
        if (at == SKY) {
            if (Has(PIXEL_STARS)) Stars();
            if (Has(PIXEL_HOUSE) && !hills) House(at, beach ? 14 : 20, beach ? 138 : WATER - 1);
            if (a.special == PIXEL_HEARTS) Hearts();
            if (a.special >= PIXEL_PARTY && x.night > 0.3) Fireworks();
        }
        if (at == LAND && Has(PIXEL_HOUSE) && hills) House(at, HillHouse(), HillFoot());
        if (at == INK && hills && Somebody()) Lookout();
        if (at == INK && !hills && !beach && Somebody()) Jetty();
        if (at != LAND && a.special >= PIXEL_PARTY) Balloons(at);
        if (at == INK) People();
    }

    void Put(Stage at, int X, int Y, int k)
    {
        if (X < 0 || X >= CW || Y < 0 || Y >= SH) return;
        int i = Y * CW + X;
        if (at == INK) s.Idx[i] = (byte)k;
        else if (Y < WATER || hills) s.tone[i] = k == 3 ? 3.2f : (float)k;
    }
    /// Rows of inks 0 to 3; anything else is left as it is.
    void Print(Stage at, int X, int Y, std::initializer_list<const char*> rows)
    {
        for (const char* r : rows) { for (int i = 0; r[i]; i++) if (r[i] >= '0' && r[i] <= '3') Put(at, X + i, Y, r[i] - '0'); Y++; }
    }
    /// Light through the screen, over what is there.
    void Halo(int cx, int cy, double r, double much)
    {
        for (int y = M::Floor(cy - r); y <= cy + r; y++) for (int q = M::Floor(cx - r); q <= cx + r; q++) {
            if (q < 0 || q >= CW || y < 0 || y >= SH - x.up) continue;
            double d = M::Hypot(q - cx, y - cy) / r;
            byte& k = s.Idx[y * CW + q];
            if (d < 1 && k < 2 && (1 - d) * much > M::Screen(q, y)) k++;
        }
    }

    // ---- the two, their lantern and the puppy, seen from behind, before the water ----
    bool Somebody() const { return Has(PIXEL_COUPLE) || Has(PIXEL_PUPPY); }
    /// Fills a shape and draws a dark line round it. `part` gives the ink at a cell beside (X, Y), or -1.
    template <class F> void Figure(int X, int Y, int left, int right, int tall, F part)
    {
        for (int j = -tall - 1; j <= 0; j++) for (int i = left - 1; i <= right + 1; i++) {
            int k = part(i, j);
            // The moon and the sky light the upper edges by night.
            if (k < 0 && (part(i - 1, j) >= 0 || part(i + 1, j) >= 0 || part(i, j - 1) >= 0 || part(i, j + 1) >= 0)) k = dark && part(i, j + 1) >= 0 ? 2 : 0;
            if (k >= 0) Put(INK, X + i, Y + j, k);
        }
    }
    static bool Round(double i, double j, double x, double y, double w, double h) { double a = (i - x) / w, b = (j - y) / h; return a * a + b * b <= 1; }
    void People()
    {
        if (!Somebody()) return;
        double w = x.t * Extra::TURN;
        bool wetNow = wet > 0.25;
        Halo(px + 2, py - 5, 30, 0.75 * lamp);
        // The lantern stands beside them.
        Print(INK, px, py - 10, { "..0..", ".0.0.", "00000", "0...0", "0...0", "0...0", "0...0", "0...0", "00000" });
        for (int j = 0; j < 5; j++) for (int i = 0; i < 3; i++) Put(INK, px + 1 + i, py - 7 + j, lamp > 0.3 ? (i == 1 || j > 0 ? 3 : 2) : 2);
        int skin = dark ? 2 : 3, dress = dark ? 2 : 3, shirt = dark ? 1 : 2;
        if (Has(PIXEL_COUPLE)) {
            // He first, then she before him, and his arm round her last, so that a line runs between them.
            double lean = 0.45 * std::sin(w);
            Figure(px + 9, py, 6, 27, 29, [&](int i, int j) {
                if ((i == 14 || i == 22) && j >= -23 && j <= -21) return skin;
                if (Round(i, j, 18, -23, 3.7, 4.4)) return j > -20 ? skin : j == -25 && i > 15 && i < 19 ? (dark ? 2 : 1) : dark ? 1 : 0;
                if (j >= -19 && j <= -17 && i >= 17 && i <= 19) return skin;
                if (j > -18 && std::abs(i - 18) <= 4 + std::min(3, j + 17)) return i > 23 && j > -13 ? shirt - 1 : j == -17 ? shirt - 1 : shirt;
                return -1;
            });
            Figure(px + 9, py, -1, 16, 26, [&](int i, int j) {
                // A bow in her hair.
                if (j >= -19 && j <= -17 && (i == 6 || i == 10 || (j == -18 && i > 6 && i < 10))) return 3;
                double q = i + (j < -13 ? -lean : 0);
                if (Round(q, j, 8.4, -18, 4.1, 4.4) || (j > -18 && j <= -7 && std::abs(q - 8) < 4.1 - std::max(0, j + 12) * 0.35))
                    return (i + (j > -14 ? 1 : 0)) % 4 == 2 && j > -21 ? (dark ? 0 : 2) : 1;
                if (j > -14 && std::abs(i - 7.5) < 4.4 + (j + 14) * 0.27) return j > -4 && (i + j) % 5 == 0 ? dress - 1 : dress;
                return -1;
            });
            Figure(px + 9, py, 2, 13, 9, [&](int i, int j) { return j >= -7 && j <= -5 && i >= 3 && i <= 12 - (j + 7) / 2 ? (i < 5 ? skin : shirt) : -1; });
        }
        if (Has(PIXEL_PUPPY)) {
            int X = px + 43, fur = dark ? 2 : 3, ear = dark ? 0 : 1;
            if (x.night > 0.6 && !wetNow) {
                // Asleep, curled up; its back goes up and down.
                double deep = 0.5 * std::sin(w * 2);
                Figure(X, py, -8, 9, 9, [&](int i, int j) {
                    if (Round(i, j, -5, -1.4, 1.6, 2.2)) return ear;
                    if (Round(i, j, -5, -2.4, 3.3, 2.9)) return i == -8 && j == -1 ? 0 : fur;
                    if (j == 0 && i > -2 && i < 6) return 1;
                    return Round(i, j, 1.5, -2.6, 6.8, 4.6 + deep) ? fur : -1;
                });
            } else {
                int wag = M::Round(std::sin(w * 6) * 2.2);
                Figure(X, py, -8, 10, 18, [&](int i, int j) {
                    if (Round(i, j, -4, -11.5, 1.5, 3.2) || Round(i, j, 4, -11.5, 1.5, 3.2)) return ear;
                    if (Round(i, j, 0, -12.6, 3.9, 3.7)) return fur;
                    // A patch on the back.
                    if (Round(i, j, 1.4, -4.4, 2.2, 2.4)) return ear;
                    if (Round(i, j, 0, -4, 4.4, 6)) return j == -9 ? 1 : fur;
                    int up = -j;
                    if (up >= 1 && up <= 7 && std::abs(i - (4.5 + up * 0.4 + wag * up / 7.0)) < 1.1) return fur;
                    return -1;
                });
            }
        }
        if (wetNow) {
            // One umbrella for all.
            int cx = px + 26, top = py - 38;
            for (int j = 8; j < 28; j++) { Put(INK, cx, top + j, 0); if (j < 14) Put(INK, cx + 1, top + j, 0); }
            for (int i = -25; i <= 25; i++) {
                double f = i / 25.5;
                int from = M::Round(10 - std::sqrt(1 - f * f) * 10), rib = (i + 25) % 10, to = 11 - (rib == 0 ? 0 : rib < 3 || rib > 7 ? 1 : 2);
                for (int j = from; j <= to; j++) Put(INK, cx + i, top + j, j == from || j == to || (rib == 0 && j > from + 2) ? 0 : (i + 25) / 10 % 2 ? (dark ? 1 : 2) : dark ? 2 : 3);
            }
            Put(INK, cx, top - 1, 0); Put(INK, cx, top - 2, 0);
        }
    }
    /// The jetty that they sit on: planks that lead from the bank out to the end, between posts.
    void Jetty()
    {
        int far = py - 3, near = SH - x.up, left = px - 5, right = px + 56;
        bool white = x.settled > 0.3;
        int wood = dark ? 1 : 2;
        for (int y = far; y < near; y++) {
            int out = (y - far) * 2 / 3, row = y - far, plank = row < 4 ? row : row < 9 ? row - 4 : row - 9;
            for (int i = left - out; i <= right + out; i++) {
                bool edge = i <= left - out + 1 || i >= right + out - 1, seam = plank == 0 && row > 0;
                // Each plank has its own shade, and nails near its ends.
                int k = edge || seam ? 0 : M::Hash(i / 9, row < 4 ? 1 : row < 9 ? 2 : 3) > 0.7 && M::Hash(i, y) > 0.6 ? wood - 1 : wood;
                if (row == 0) k = dark ? 2 : 3;
                if (white && !edge && !seam && M::Hash(i, y + 3) > 0.35) k = dark ? 2 : 3;
                Put(INK, i, y, k);
            }
        }
        for (int X : { left - 2, right - 1 }) for (int y = far - 7; y < far + 8; y++) for (int i = 0; i < 4; i++)
            Put(INK, X + i, y, y == far - 7 ? (white ? 3 : dark ? 2 : 3) : i == 0 || i == 3 ? 0 : i == 1 ? wood : wood - 1);
    }
    /// A bare knoll among the trees, from which one sees over the mist.
    void Lookout()
    {
        for (int i = -38; i <= 38; i++) {
            double f = i / 38.0;
            int from = py + 1 + M::Round(9 * f * f * f * f);
            for (int y = from; y < SH - x.up; y++) {
                int k = M::Hash(i, y) > (y - from < 3 ? 0.5 : 0.85) ? 1 : 0;
                if (y == from) k = x.settled > 0.3 ? (dark ? 2 : 3) : M::Hash(i, 3) > 0.4 ? 1 : 0;
                Put(INK, px + 25 + i, y, k);
            }
        }
    }

    // ---- the house on the other shore ----
    static int HillHouse() { return 236; }
    int HillFoot() const { return M::Round((x.ridge[3 * CW + HillHouse() + 8] - 0.6 * x.up / 2.0 * 0.55) * 2) + 4; }
    /// Whether somebody is in and awake there.
    bool Lit() const { return Wrap(a.hour - a.awayFrom) < Wrap(a.awayTo - a.awayFrom); }
    static double Wrap(double h) { return h - 24 * std::floor(h / 24); }
    void House(Stage at, int X, int foot)
    {
        static const char* const rows[] = {
            "...........00....",
            "....rrrrrrr00....",
            "...rRrrRrrrRr....",
            "..rrrRrrrRrrrr...",
            ".rRrrrRrrrRrrrr..",
            "00000000000000000",
            ".wwwwwwwwwwwwww..",
            ".wggwwwwwwwggww..",
            ".wggwwdddwwggww..",
            ".wwwwwdddwwwwww..",
            ".wwwwwdddwwwwww.." };
        bool in = Lit();
        int Y = foot - 10;
        for (const char* r : rows) {
            for (int i = 0; r[i]; i++) {
                int k = -1;
                switch (r[i]) {
                    case '0': k = 0; break;
                    case 'r': k = x.settled > 0.3 ? (dark ? 2 : 3) : dark ? 0 : 1; break;
                    case 'R': k = x.settled > 0.3 ? 2 : dark ? 1 : 0; break;
                    case 'w': k = dark ? 1 : 3; break;
                    case 'd': k = 0; break;
                    case 'g': k = in ? 3 : 0; break;
                }
                // By day a light behind a pane is seen as well: the wall round it is a little darker.
                if (r[i] == 'w' && in && !dark) k = 2;
                if (k >= 0) Put(at, X + i, Y, k);
            }
            Y++;
        }
        if (in && x.night > 0.2) {
            for (int w : { 3, 12 }) {
                if (!hills) x.Glow(X + w, foot - 3, 9, 0.8 * x.night);
                for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) Put(at, X + (w == 3 ? 2 : 11) + i, foot - 3 + j, 3);
            }
        }
    }

    // ---- stars of one's own ----
    double Starry() const { return x.night * M::Clamp(1 - x.sky.Storm * 1.3, 0, 1) * (1 - x.sky.Fog * 0.6); }
    void Spark(int X, int Y, float v)
    {
        if (X < 0 || X >= CW || Y < 0 || Y >= WATER || s.mat[Y * CW + X] != Scene::SKY) return;
        float& t = s.tone[Y * CW + X];
        t = std::max(t, v);
    }
    void Stars()
    {
        // A low card has no room for them beside its words.
        const Mine& m = Kept();
        double much = Starry();
        if (x.top > 0 || much < 0.35 || m.Stars.empty()) return;
        const int left = 10, top = 76, wide = 52, tall = 27, n = (int)m.Stars.size() / 3;
        auto at = [&](int i, int& X, int& Y) { X = left + M::Round(m.Stars[i * 3] * wide); Y = top + M::Round(m.Stars[i * 3 + 1] * tall); };
        for (size_t i = 0; i + 1 < m.Lines.size(); i += 2) {
            if (m.Lines[i] >= n || m.Lines[i + 1] >= n) continue;
            int ax, ay, bx, by; at(m.Lines[i], ax, ay); at(m.Lines[i + 1], bx, by);
            int steps = std::max(std::abs(bx - ax), std::abs(by - ay));
            for (int k = 3; k < steps - 2; k += 2) Spark(M::Round(M::Lerp(ax, bx, k / (double)steps)), M::Round(M::Lerp(ay, by, k / (double)steps)), (float)(1.95 * much));
        }
        for (int i = 0; i < n; i++) {
            int X, Y; at(i, X, Y);
            float big = m.Stars[i * 3 + 2];
            bool dim = Mod(i * 0.37 + x.t / 2.4, 1) < 0.14;
            Spark(X, Y, 3.2f); Spark(X + 1, Y, 3.2f); Spark(X, Y + 1, 3.2f); Spark(X + 1, Y + 1, 3.2f);
            if (dim) continue;
            for (int k = 0; k < 2; k++) for (int d = 1; d <= (big > 0.7f ? 2 : big > 0.3f ? 1 : 0); d++) {
                float v = d == 1 ? 2.9f : 2;
                Spark(X + k, Y - d, v); Spark(X + k, Y + 1 + d, v); Spark(X - d, Y + k, v); Spark(X + 1 + d, Y + k, v);
            }
        }
    }

    // ---- shooting stars ----
    bool Open(int X, int Y, const Body& moon) const
    {
        if (X < 2 || X >= CW - 2 || Y < x.top + 2 || Y >= WATER - 8 || s.mat[Y * CW + X] != Scene::SKY || x.Written(X, Y)) return false;
        int b = (Y + x.up) * CW + X;
        if (s.bank[b] != 0) return false;
        if (hills) for (int k = 0; k < Extra::RIDGES; k++) if (Y > x.ridge[k * CW + X] * 2 - x.up - 4) return false;
        return !(moon.Up && M::Hypot(X / 2.0 - moon.X, Y / 2.0 - moon.Y) < 10);
    }
    /// The cells of its way, from the first to the last, in rows of the card. None by day, or when clouds hide it.
    int Shot(uint32_t seed, int16_t* into, int room) const
    {
        if (Starry() < 0.6 || wet > 0.1) return 0;
        Body moon = s.Lower(Light::MoonAt(x.H));
        std::mt19937 r(seed);
        auto u = [&](double from, double to) { return from + (to - from) * (r() / 4294967296.0); };
        for (int go = 0; go < 4000; go++) {
            double X = u(4, CW - 4), Y = u(x.top + 3, WATER - 20), an = u(0.42, 1.0), side = r() % 4 ? -1 : 1, dx = std::cos(an) * side, dy = std::sin(an);
            int len = M::Round(go < 2500 ? u(26, 44) : u(16, 26)), n = 0;
            bool clear = true;
            for (int i = 0; i < len && clear; i++) clear = Open(M::Round(X + dx * i), M::Round(Y + dy * i), moon);
            if (!clear) continue;
            for (int i = 0; i < len && n + 2 <= room; i++) { into[n++] = (int16_t)M::Round(X + dx * i); into[n++] = (int16_t)(M::Round(Y + dy * i) - x.top); }
            return n / 2;
        }
        return 0;
    }

    // ---- special days ----
    bool Over(int X, int Y) const { return X >= 0 && X < CW && Y >= x.top && Y < WATER && !x.Written(X, Y); }
    static bool InHeart(double u, double v)
    {
        // From -1 to 1, the point at the bottom.
        v = 0.12 - v * 1.12; u *= 1.14;
        double q = u * u + v * v - 0.75;
        return q * q * q - u * u * v * v * v < 0;
    }
    void Hearts()
    {
        static const int L[] = { 24, 101, 5, 62, 82, 4, 116, 62, 5, 107, 100, 4, 146, 108, 5, 196, 104, 4, 236, 106, 5, 82, 112, 3, 172, 116, 3, 44, 118, 3, 262, 100, 3 };
        for (int i = 0; i < (int)(sizeof L / sizeof *L); i += 3) {
            int r = L[i + 2], cx = L[i] + M::Round(std::sin(x.t * Extra::TURN + i) * 1.6), cy = L[i + 1];
            cy += M::Round(x.shift(cy / 2.0) * 2 + std::sin(x.t * Extra::TURN + i * 1.7) * 2);
            if (!Over(cx - r - 2, cy - r - 2) || !Over(cx + r + 2, cy - r - 2) || cy + r + 2 >= WATER) continue;
            if (dark) { r++; x.Glow(cx, cy, r * 2.9, 0.8); }
            auto in = [&](int k, int j) { return InHeart(k / (r + 0.3), j / (r + 0.3)); };
            for (int j = -r - 1; j <= r + 1; j++) for (int k = -r - 1; k <= r + 1; k++) {
                float& t = s.tone[(cy + j) * CW + cx + k];
                // By night they are lit from within, by day a line runs round them.
                if (in(k, j)) t = dark ? 3.2f : r > 3 && (k == -r / 2 || k == -r / 2 + 1) && (j == -r / 2 || j == -r / 2 + 1) ? 3.2f : 2;
                else if (in(k - 1, j) || in(k + 1, j) || in(k, j - 1) || in(k, j + 1)) t = dark ? 1 : 0;
            }
        }
    }
    void Fireworks()
    {
        // Where, how wide, and when in the loop. The third kind of day has them over the other shore.
        static const double Here[] = { 116, 58, 30, 0, 52, 92, 28, 0.2, 178, 110, 20, 0.4, 104, 96, 25, 0.6, 236, 106, 17, 0.8 }, There[] = { 32, 94, 28, 0, 76, 92, 25, 0.2, 116, 56, 28, 0.4, 46, 100, 23, 0.6, 172, 110, 18, 0.8 };
        const double* L = a.special == PIXEL_PARTY ? Here : There;
        double much = M::Smooth(0.3, 0.8, x.night);
        for (int b = 0; b < 5; b++) {
            double cx = L[b * 4], cy = L[b * 4 + 1], R = L[b * 4 + 2], f = Mod(x.t / Scene::LOOP - L[b * 4 + 3], 1);
            cy += x.shift(cy / 2) * 2;
            auto dot = [&](double X, double Y, double v) {
                int q = M::Round(X), y = M::Round(Y);
                if (!Over(q, y)) return;
                float& t = s.tone[y * CW + q];
                if (s.mat[y * CW + q] <= Scene::TREE) t = std::max(t, (float)(v * much));
            };
            if (f < 0.12) { for (int k = 0; k < 7; k++) dot(cx + std::sin(k + b) * 0.6, M::Lerp(WATER - 6, cy, f / 0.12) + k, 3.2 - k * 0.3), dot(cx + 1 + std::sin(k + b) * 0.6, M::Lerp(WATER - 6, cy, f / 0.12) + k, 3 - k * 0.4); continue; }
            double g = (f - 0.12) / 0.44;
            if (g > 1) continue;
            x.Glow(M::Round(cx), M::Round(cy), R * 1.35, 0.9 * (1 - g) * (1 - g) * much);
            double out = 1 - std::pow(1 - g, 2.4);
            for (int ring = 0; ring < 3; ring++) {
                int n = ring == 0 ? 22 : ring == 1 ? 14 : 8;
                for (int k = 0; k < n; k++) {
                    // They go out one by one.
                    if (M::Hash(k + ring * 31, b) < (g - 0.55) * 2.1) continue;
                    double an = 2 * Math::PI * (k + ring * 0.4) / n, r = R * (1 - ring * 0.32) * out * (0.93 + 0.1 * M::Hash(k, ring + b));
                    for (int tail = 0; tail < 5; tail++) {
                        double q = r - tail * (1.2 - 0.5 * g);
                        if (q <= 0) continue;
                        double X = cx + std::cos(an) * q, Y = cy + std::sin(an) * q * 0.95 + g * g * 9, v = 3.3 - tail * 0.4 - g * 0.6;
                        dot(X, Y, v);
                        // Sparks of two cells, until they fade.
                        if (tail < 2 && g < 0.7) { dot(X + 1, Y, v); if (ring != 1) { dot(X, Y + 1, v); dot(X + 1, Y + 1, v); } }
                    }
                }
            }
        }
    }
    void Balloon(Stage at, int cx, int cy, int r, int k)
    {
        for (int j = -r - 1; j <= r + 1; j++) for (int i = -r; i <= r; i++) {
            double d = M::Hypot(i / (r + 0.35), j / (r + 1.3));
            if (d <= 1) Put(at, cx + i, cy + j, i == -r / 2 && j <= -r / 2 + 1 && j >= -r / 2 - 1 ? 3 : d > 0.8 && (i > 0 || j > 0) ? std::max(0, k - 1) : k);
        }
        Put(at, cx, cy + r + 2, 0);
    }
    void Balloons(Stage at)
    {
        // A bunch on strings, at the lantern or at the house on the other shore, and a few that got away.
        // What is far away stays behind the mist; the rest is drawn once more in solid ink.
        bool there = a.special == PIXEL_PARTY_THERE && Has(PIXEL_HOUSE), lake = !beach && !hills;
        if (at == SKY && !lake) return;
        int hx = there ? (hills ? HillHouse() + 11 : beach ? 26 : 32) : px + 2, hy = there ? (hills ? HillFoot() : beach ? 138 : WATER - 1) - 10 : py - 11;
        double sway = std::sin(x.t * Extra::TURN);
        static const int B[] = { -9, -20, 4, 3, 0, -27, 4, 2, 9, -20, 4, 1, -3, -14, 3, 1, 5, -13, 3, 3 };
        if (!there || !lake || at == SKY) {
            for (int i = 0; i < 20; i += 4) {
                int bx = hx + B[i] + M::Round(sway * (1 + i % 3)), by = hy + B[i + 1], foot = by + B[i + 2] + 2;
                for (int y = foot; y < hy; y++) Put(at, M::Round(M::Lerp(bx, hx, (y - foot) / (double)std::max(1, hy - foot))), y, 0);
            }
            for (int i = 0; i < 20; i += 4) Balloon(at, hx + B[i] + M::Round(sway * (1 + i % 3)), hy + B[i + 1], B[i + 2], B[i + 3]);
        }
        static const int Free[] = { 20, 92, 4, 3, 108, 84, 4, 1, 58, 88, 4, 2, 214, 106, 4, 3, 80, 106, 3, 3 };
        for (int i = 0; i < 20; i += 4) {
            // By night the place of the stars stays free.
            if (x.night > 0.3 && Has(PIXEL_STARS) && !Kept().Stars.empty() && Free[i] < 64) continue;
            int bx = Free[i] + M::Round(std::sin(x.t * Extra::TURN + i) * 2), by = Free[i + 1];
            by += M::Round(x.shift(by / 2.0) * 2 + std::sin(x.t * Extra::TURN + i * 1.3) * 2);
            if (!Over(bx - 5, by - 6) || !Over(bx + 5, by - 6)) continue;
            for (int j = 0; j < 7; j++) Put(at, bx + M::Round(std::sin(j * 0.9 + x.t * Extra::TURN) * 0.8), by + Free[i + 2] + 2 + j, 0);
            Balloon(at, bx, by, Free[i + 2], Free[i + 3]);
        }
    }
};
}
