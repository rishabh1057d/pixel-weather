// Draws what Reference.cs drew and compares every cell and ink. compare REFERENCE-FILE
#include "../Core/Overlay.hpp"
#include <cstdio>
using namespace pixel;
int main(int argc, char** argv)
{
    FILE* f = argc > 1 ? std::fopen(argv[1], "rb") : nullptr;
    if (!f) return 2;
    static Scene s;
    int n = 0; long long cells = 0, off = 0, inks = 0;
    std::vector<byte> want(Scene::CW * Scene::CH + 36);
    for (int c = 0; c < 8; c++)
        for (int k = 0; k < 12; k++, n++) {
            Arr<HourEntry> e(25);
            for (int i = 0; i < 25; i++) e[i] = HourEntry(15 + (i * 7 + c) % 11, i % 5 == 4 ? Sky::Clear : (Sky)c, i % 3 == 0 ? 0.5 : -1);
            static std::vector<std::unique_ptr<Day>> days;
            days.push_back(std::make_unique<Day>(e, 5.5 + c * 0.2, 17.5 + c * 0.3, false));
            Day& d = *days.back();
            double h = k * 2 + 0.37, t = 3 + n * 0.75; Palette p = d.PaletteAt(h);
            s.Moon = n * 41 % 360; s.South = c % 2 == 1; s.MoonX = 64; s.WordsEnd = 35;
            s.Render(d, p, h, t, t, k == 5 ? 0.5 : 0, k == 5, 150);
            Overlay::Strip(s.Idx, d, h, 0, 1e9, false);
            if (std::fread(want.data(), 1, want.size(), f) != want.size()) return 2;
            for (int i = 0; i < s.Idx.Length; i++) { cells++; off += want[i] != s.Idx[i]; }
            int at = s.Idx.Length;
            for (auto* set : { &p.A, &p.B, &p.Mix }) for (int q = 0; q < 4; q++) for (int z = 0; z < 3; z++) inks += want[at++] != (*set)[q][z];
        }
    std::printf("%d pictures, %lld of %lld cells differ, %lld inks differ\n", n, off, cells, inks);
    return off * 100000 > cells || inks ? 1 : 0;
}
