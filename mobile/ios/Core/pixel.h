// The picture, for Swift.
#pragma once
#include <stdint.h>
#ifdef __cplusplus
extern "C" {
#endif

enum { PIXEL_WIDTH = 276, PIXEL_TALL = 284, PIXEL_LAND = 216, PIXEL_LAKE = 142, PIXEL_LOOKS = 7 };
/// Seconds after which every picture starts over.
#define PIXEL_LOOP 4.8

enum { PIXEL_COUPLE = 1, PIXEL_PUPPY = 2, PIXEL_HOUSE = 4, PIXEL_STARS = 8, PIXEL_EXTRAS = 15 };
/// Pink all day, and lanterns that rise in the evening; balloons, and fireworks when it is dark; the same over the other shore.
enum { PIXEL_LANTERNS = 1, PIXEL_PARTY = 2, PIXEL_PARTY_THERE = 3 };

typedef struct {
    /// The day: 25 hours from its midnight, weather as WMO codes; the sun as hours, NAN when unknown.
    double temps[25]; int32_t codes[25]; int32_t hours;
    double sunrise, sunset; int32_t fahrenheit;
    /// 0 the weather, then blossoms, lanterns, northern lights, beach, fireflies, misty hills.
    int32_t look;
    /// 0 the scene's own inks, then rose, lavender, mint, honey.
    int32_t tint;
    double hour, seconds;
    double moon; int32_t south;
    /// How many rows it has: PIXEL_TALL with the hours under it, else fewer, without.
    int32_t rows;
    /// Where the words on the left end, the numbers on the right begin, and how far down each goes, in cells.
    int32_t wordsRight, wordsFoot, numbersLeft, numbersFoot;
    /// No forecast yet: the bars lie flat.
    int32_t waiting;
    /// The big clock as part of the picture, in minutes since midnight; below 0 for none.
    int32_t clock, clock24;
    /// The small things of one's own: a sum of PIXEL_COUPLE and the others.
    int32_t extras;
    /// From when until when the windows of the house on the other shore are lit, in hours of the same day.
    double awayFrom, awayTo;
    /// 0, or what this day brings: PIXEL_LANTERNS and the others.
    int32_t special;
} PixelAsk;

typedef struct { uint8_t inks[8][3]; uint8_t words[4][3]; } PixelInks;

/// Fills `cells` (PIXEL_WIDTH x rows) with numbers of `inks`; with NULL for `cells`, only the inks are found. Safe from any thread, one picture at a time.
void pixel_draw(const PixelAsk* ask, uint8_t* cells, PixelInks* inks);
/// Lets go of the scenes that are kept between pictures, about 1.6 MB each. The next picture makes its own again.
void pixel_rest(void);
/// Stars of one's own: x, y and size for each, from 0 to 1, and the pairs of them between which a line runs.
void pixel_mine(const float* stars, int32_t count, const uint8_t* lines, int32_t pairs);
/// The way of a shooting star through the open sky of that moment, as x and y of each cell. Gives how many; 0 when none can be seen.
int32_t pixel_shot(const PixelAsk* ask, uint32_t seed, int16_t* into, int32_t room);
/// The cell above whose middle an hour stands, and the hour at a cell.
double pixel_cell(double hour);
double pixel_hour(double cell);
/// How far the moon is past the sun, in degrees, at a time in seconds since 1970.
double pixel_moon(double seconds);
/// What the sky does at that hour, as few words as will do. Gives its length.
int32_t pixel_words(const PixelAsk* ask, int32_t clock24, char* into, int32_t room);

#ifdef __cplusplus
}
#endif
