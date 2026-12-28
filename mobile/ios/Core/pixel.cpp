#include "pixel.h"
#include "Own.hpp"
#include "Numbers.hpp"
#include <map>
#include <mutex>
using namespace pixel;

static std::mutex one;
static std::map<int, std::unique_ptr<Extra>> made;

/// Two hues to lean towards, as a wallpaper gives them on a PC.
static const Tint* TintOf(int n)
{
    static const auto two = [](int r, int g, int b, int x, int y, int z) { return Tint(Arr<Arr<double>>{ Inks::LabOf(r, g, b), Inks::LabOf(x, y, z) }, Arr<double>{ 1, 0.6 }); };
    static const Tint all[] = { two(232, 92, 138, 255, 176, 160), two(124, 104, 220, 240, 150, 210), two(48, 168, 150, 240, 214, 150), two(214, 130, 50, 250, 200, 110) };
    return n >= 1 && n <= 4 ? &all[n - 1] : nullptr;
}
static Look LookOf(const PixelAsk& a) { return (Look)M::Clamp((int)a.look, 0, PIXEL_LOOKS - 1); }
/// Every scene has the same day, in inks of its own.
static Day DayOf(const PixelAsk& a)
{
    static std::map<Look, Arr<Stop>> inks;
    // A day of hearts is pink in every scene.
    Look look = a.special == PIXEL_HEARTS ? Look::Blossoms : LookOf(a);
    Arr<Stop>& own = inks[look];
    if (own.Length == 0) own = Extra::Colours(look);
    int n = M::Clamp((int)a.hours, 2, 25);
    Arr<HourEntry> e(n);
    for (int i = 0; i < n; i++) e[i] = Day::FromCode(a.temps[i], a.codes[i]);
    return Day(e, a.sunrise, a.sunset, a.fahrenheit != 0, own);
}

/// The scene, set to a moment.
static Extra& SceneOf(const PixelAsk& a, Day& day, const Palette& p, double h)
{
    const int SH = Scene::SH;
    int rows = M::Clamp((int)a.rows, 100, (int)PIXEL_TALL);
    bool tall = rows > SH;
    std::unique_ptr<Extra>& kept = made[(int)LookOf(a)];
    if (!kept) kept = std::make_unique<Extra>(LookOf(a));
    Extra& x = *kept;
    // A low card keeps the shore: part of the sky goes, and the bank comes up.
    x.top = tall ? 0 : M::Clamp(SH - rows - 43, 0, 60); x.up = tall ? 0 : SH - rows - x.top;
    Scene& s = *x.scene;
    s.Sink = x.top > 0 ? 13 : 0;
    s.Moon = a.moon; s.South = a.south != 0;
    s.GapLeft = a.wordsRight / 2.0; s.GapRight = a.numbersLeft / 2.0; s.WordsFoot = (a.wordsFoot + x.top) / 2.0; s.NumbersFoot = (a.numbersFoot + x.top) / 2.0;
    s.keptDay = nullptr;
    x.t = std::fmod(a.seconds, Scene::LOOP);
    x.H = day.Solar(h); x.night = Light::NightAt(x.H); x.sky = day.LevelsAt(h); x.settled = std::max(s.White, day.Settled(h)); x.tones = p.Tone;
    x.wordsRight = a.wordsRight; x.wordsFoot = a.wordsFoot; x.numbersLeft = a.numbersLeft; x.numbersFoot = a.numbersFoot;
    x.quiet = a.special == PIXEL_HEARTS;
    return x;
}

extern "C" void pixel_draw(const PixelAsk* ask, uint8_t* cells, PixelInks* inks)
{
    std::lock_guard<std::mutex> hold(one);
    const PixelAsk& a = *ask;
    const int CW = Scene::CW, SH = Scene::SH;
    int rows = M::Clamp((int)a.rows, 100, (int)PIXEL_TALL);
    bool tall = rows > SH;
    Day day = DayOf(a);
    if (const Tint* tint = TintOf(a.tint)) day.Dress(*tint);
    double h = M::Clamp(a.hour, 0, 23.999), t = std::fmod(a.seconds, Scene::LOOP);
    Palette p = day.PaletteAt(h);
    if (inks)
        for (int k = 0; k < 4; k++) for (int z = 0; z < 3; z++) { inks->inks[k][z] = (uint8_t)p.A[k][z]; inks->inks[k + 4][z] = (uint8_t)p.B[k][z]; inks->words[k][z] = (uint8_t)p.Mix[k][z]; }
    if (!cells) return;
    Extra& x = SceneOf(a, day, p, h);
    Scene& s = *x.scene;
    int top = x.top, up = x.up;
    Arr<byte> bank = s.bank;
    if (up > 0) {
        Arr<byte> b(bank.Length);
        for (int i = 0; i < b.Length - up * CW; i++) b[i] = x.look == Look::Beach && x.palms[i + up * CW] != 0 && x.sand[i + up * CW] == 0 ? 0 : bank[i + up * CW];
        for (int i = b.Length - up * CW; i < b.Length; i++) b[i] = 1;
        s.bank = b;
    }
    Own own(x, a);
    x.onSky = [&] { own.Draw(Own::SKY); }; x.onLand = [&] { own.Draw(Own::LAND); }; x.onInk = [&] { own.Draw(Own::INK); };
    s.Render(day, p, h, t, t, 0, false, a.numbersLeft);
    x.onSky = x.onLand = x.onInk = nullptr;
    s.bank = bank;
    if (tall) Overlay::Strip(s.Idx, day, h, 0, 1e9, a.waiting != 0);

    if (a.clock >= 0) Numbers::Draw(s.Idx, top, a.clock / 60 % 24, a.clock % 60, a.clock24 != 0);

    // From inks to colours: those of the hour before, or of the next, which roll in from the light.
    Body light = Light::LightAt(x.H);
    double lx = light.X * 2, ly = light.Y * 2, reach = p.Wave * 1.4;
    for (int y = 0, i = 0; y < rows; y++)
        for (int q = 0; q < CW; q++, i++) {
            int yy = y + top, ink = s.Idx[yy * CW + q];
            bool arrived = p.Wave >= 1;
            if (!arrived && p.Wave > 0) {
                double dx = q - lx, dy = (yy - ly) * 1.1;
                arrived = reach - std::sqrt(dx * dx + dy * dy) / 340 > M::Screen(q >> 1, yy >> 1) * 0.4;
            }
            cells[i] = (uint8_t)(arrived ? ink + 4 : ink);
        }
}

extern "C" void pixel_rest(void)
{
    std::lock_guard<std::mutex> hold(one);
    made.clear();
}

extern "C" void pixel_mine(const float* stars, int32_t count, const uint8_t* lines, int32_t pairs)
{
    std::lock_guard<std::mutex> hold(one);
    Own::Kept().Stars.assign(stars, stars + std::max(0, count) * 3);
    Own::Kept().Lines.assign(lines, lines + std::max(0, pairs) * 2);
}
extern "C" int32_t pixel_shot(const PixelAsk* ask, uint32_t seed, int16_t* into, int32_t room)
{
    std::lock_guard<std::mutex> hold(one);
    Day day = DayOf(*ask);
    double h = M::Clamp(ask->hour, 0, 23.999);
    return Own(SceneOf(*ask, day, day.PaletteAt(h), h), *ask).Shot(seed, into, room);
}

extern "C" double pixel_cell(double hour) { return Overlay::HourToCell(hour); }
extern "C" double pixel_hour(double cell) { return M::Clamp(Overlay::CellToHour(cell), 0.0, 23.999); }

extern "C" double pixel_moon(double seconds)
{
    double T = (seconds / 86400 + 2440587.5 - 2451545) / 36525, r = Math::PI / 180;
    double D = 297.8501921 + 445267.1114034 * T, S = (357.5291092 + 35999.0502909 * T) * r, A = (134.9633964 + 477198.8675055 * T) * r, d = D * r;
    double e = D + 6.289 * std::sin(A) - 2.1 * std::sin(S) + 1.274 * std::sin(2 * d - A) + 0.658 * std::sin(2 * d) + 0.214 * std::sin(2 * A) + 0.11 * std::sin(d);
    return std::fmod(std::fmod(e, 360) + 360, 360);
}
extern "C" int32_t pixel_words(const PixelAsk* ask, int32_t clock24, char* into, int32_t room)
{
    std::lock_guard<std::mutex> hold(one);
    Day d = DayOf(*ask);
    std::string s = d.ConditionLabel(ask->hour, clock24 != 0);
    int n = std::min((int)s.size(), room - 1);
    if (n < 0) return 0;
    std::memcpy(into, s.data(), n); into[n] = 0;
    return n;
}
