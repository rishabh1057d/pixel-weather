// Draws random moments, to find what no picture shows: build it with -fsanitize=address,undefined. shake SEED SECONDS
#include "../Core/pixel.h"
#include <chrono>
#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <random>
#include <vector>
int main(int, char** v)
{
    std::mt19937 r(std::atoi(v[1])); auto u = [&](double a, double b) { return a + (b - a) * (r() / 4294967296.0); };
    static const int codes[] = { 0, 1, 2, 3, 45, 48, 51, 61, 65, 71, 75, 80, 85, 95, 99 };
    auto t0 = std::chrono::steady_clock::now(); auto past = [&] { return std::chrono::duration<double>(std::chrono::steady_clock::now() - t0).count(); };
    int n = 0;
    while (past() < std::atof(v[2])) {
        PixelAsk a; std::memset(&a, 0, sizeof a);
        for (int i = 0; i < 25; i++) { a.temps[i] = u(-40, 120); a.codes[i] = codes[r() % 15]; }
        a.hours = r() % 5 ? 25 : r() % 26; a.sunrise = u(3, 9); a.sunset = u(15, 26); if (r() % 20 == 0) a.sunrise = a.sunset = NAN;
        a.fahrenheit = r() % 2; a.look = r() % PIXEL_LOOKS; a.tint = r() % 5; a.rows = r() % 3 ? 284 : r() % 2 ? 129 : 216; a.moon = u(0, 360); a.south = r() % 2;
        a.wordsRight = (int)u(0, 190); a.wordsFoot = (int)u(0, 80); a.numbersLeft = (int)u(100, 277); a.numbersFoot = (int)u(0, 90); a.waiting = r() % 10 == 0; a.clock = r() % 2 ? -1 : r() % 1440; a.clock24 = r() % 2;
        std::vector<uint8_t> cells(PIXEL_WIDTH * a.rows); PixelInks k; char w[80];
        double h = u(0, 24), way = u(-3, 3);
        std::fprintf(stderr, "look %d tint %d rows %d hours %d rise %.3f set %.3f waiting %d hour %.4f\n", a.look, a.tint, a.rows, a.hours, a.sunrise, a.sunset, a.waiting, h);
        for (int i = 0; i < 6; i++, n++) {
            a.hour = std::fmin(23.999, std::fmax(0, h + way * i / 6)); a.seconds = u(0, PIXEL_LOOP);
            pixel_draw(&a, cells.data(), &k); pixel_words(&a, r() % 2, w, 80); pixel_hour(u(-50, 330)); pixel_cell(u(0, 24));
            for (uint8_t c : cells) if (c > 7) { std::printf("ink %d\n", c); return 1; }
        }
    }
    std::printf("%d pictures, %.1f ms each, nothing wrong\n", n, past() * 1000 / n);
}
