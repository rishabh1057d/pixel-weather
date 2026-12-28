// Draws pictures to look at: sheet OUT-FOLDER LOOK TINT ROWS CODE HOUR... writes raw RGB, PIXEL_WIDTH x ROWS each. With LOOP as the hour: 40 pictures of the loop at 21.
#include "../Core/pixel.h"
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <cmath>
#include <string>
#include <vector>
int main(int c, char** v)
{
    PixelAsk a; std::memset(&a, 0, sizeof a);
    for (int i = 0; i < 25; i++) { a.temps[i] = 19 + 6 * std::sin((i - 9) / 24.0 * 6.283); a.codes[i] = std::atoi(v[5]); }
    a.hours = 25; a.sunrise = 6.4; a.sunset = 18.1; a.look = std::atoi(v[2]); a.tint = std::atoi(v[3]); a.rows = std::atoi(v[4]); a.moon = 140;
    a.wordsRight = 98; a.wordsFoot = 70; a.numbersLeft = 134; a.numbersFoot = 93; a.clock = -1;
    // OWN=extras,special in the environment
    a.awayFrom = 18; a.awayTo = 23.6;
    if (const char* own = std::getenv("OWN")) std::sscanf(own, "%d,%d", &a.extras, &a.special);
    if (const char* mine = std::getenv("MINE")) {
        // x y size, ... / a b, ...
        std::vector<float> st; std::vector<uint8_t> li; std::string all = mine; size_t cut = all.find('/');
        for (const char* p = all.c_str(); p < all.c_str() + cut;) { char* e; float f = std::strtof(p, &e); if (e == p) p++; else { st.push_back(f); p = e; } }
        for (const char* p = all.c_str() + cut + 1; *p;) { char* e; long f = std::strtol(p, &e, 10); if (e == p) p++; else { li.push_back((uint8_t)f); p = e; } }
        pixel_mine(st.data(), (int)st.size() / 3, li.data(), (int)li.size() / 2);
    }
    std::vector<uint8_t> cells(PIXEL_WIDTH * PIXEL_TALL); PixelInks k;
    bool loop = std::string(v[6]) == "LOOP";
    for (int n = 0; n < (loop ? 40 : c - 6); n++) {
        a.hour = loop ? (c > 7 ? std::atof(v[7]) : 21) : std::atof(v[6 + n]); a.seconds = loop ? n * PIXEL_LOOP / 40 : 1.7;
        pixel_draw(&a, cells.data(), &k);
        char name[300]; std::snprintf(name, sizeof name, "%s/%d-%d-%d-%s-%s%02d.rgb", v[1], a.look, a.tint, a.rows, v[5], loop ? "loop" : "h", n);
        FILE* f = std::fopen(name, "wb");
        for (int i = 0; i < PIXEL_WIDTH * a.rows; i++) std::fwrite(k.inks[cells[i]], 1, 3, f);
        std::fwrite(k.words, 1, 12, f);
        std::fclose(f);
    }
}
