"""Makes the two fonts of the widget. PixelNumbers has the big numbers: the bones of src/Overlay.cs on the phone's size, one cell to 20 units.

PixelBlinds is the font whose digits are blinds: 0 and 5 are a full square, everything else is empty.

A timer written in it shows a square for one second out of five. Needs fontTools."""
import os
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

EM = 1000
names = {ord(c): n for c, n in zip('0123456789: \u00a0', ['zero', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine', 'colon', 'space', 'space'])}
order = ['.notdef'] + list(dict.fromkeys(names.values()))


def glyph(full):
    pen = TTGlyphPen(None)
    if full:
        pen.moveTo((0, 0)); pen.lineTo((0, EM)); pen.lineTo((EM, EM)); pen.lineTo((EM, 0)); pen.closePath()
    return pen.glyph()


def build(name, order, cmap, glyf, widths, ascent, rules=None):
    f = FontBuilder(EM, isTTF=True)
    f.setupGlyphOrder(order)
    f.setupCharacterMap(cmap)
    f.setupGlyf(glyf)
    f.setupHorizontalMetrics({n: (widths[n], 0) for n in order})
    f.setupHorizontalHeader(ascent=ascent, descent=0, lineGap=0)
    f.setupNameTable({'familyName': name, 'styleName': 'Regular', 'psName': name + '-Regular', 'fullName': name + ' Regular', 'uniqueFontIdentifier': name + '-Regular', 'version': 'Version 1.0'})
    f.setupOS2(sTypoAscender=ascent, sTypoDescender=0, sTypoLineGap=0, usWinAscent=ascent, usWinDescent=0)
    f.setupPost(isFixedPitch=1)
    if rules:
        f.addOpenTypeFeatures(rules)
    f.save(os.path.join(os.path.dirname(__file__), '..', 'Shared', 'Fonts', name + '.ttf'))


build('PixelBlinds', order, names, {n: glyph(n in ('zero', 'five')) for n in order}, {n: EM for n in order}, EM)

# Two more, for what happens once. A timer that began an hour before reads 59:59 and then 1:00:00. With PixelOnce its last digit is
# empty until there is an hour, and full from then on; with PixelUntil it is the other way round.
for name, early in (('PixelOnce', False), ('PixelUntil', True)):
    all_ = order + ['late']
    rule = '@D = [%s];\nlookup LATE { %s } LATE;\nfeature calt { sub @D colon @D @D colon @D @D\' lookup LATE; } calt;' % (' '.join(order[1:11]), ' '.join('sub %s by late;' % n for n in order[1:11]))
    # Only the last place is looked at, so the others may be full as well.
    build(name, all_, names, {n: glyph(early if n in order[1:11] else n == 'late' and not early) for n in all_}, {n: EM for n in all_}, EM, rule)

# And one for what is seen now and then, a shooting star: the last digit is full for one second, in four minutes out of ten.
rule = '@M = [zero three five eight];\nlookup NOW { sub zero by now; } NOW;\nfeature calt { sub @M colon zero zero\' lookup NOW; } calt;'
build('PixelRare', order + ['now'], names, {n: glyph(n == 'now') for n in order + ['now']}, {n: EM for n in order + ['now']}, EM, rule)

# ---- the numbers ----
CELL, STEP, PEN, TALL, WIDE, GAP = 20, 4, 5, 41, 21, 4


def dots(first, rows):
    return [(x, y + first) for y, r in enumerate(rows.split()) for x, c in enumerate(r) if c == '#']


def slant(x0, y0, x1, y1):
    return [(x0 + (x1 - x0) * i / (y1 - y0), y0 + i) for i in range(y1 - y0 + 1)]


O = ' #...# '
BONES = [
    dots(0, '.###.' + O * 9 + '.###.'),
    dots(0, '..#.. .##.. ' + '..#.. ' * 7 + '#####'),
    dots(0, '.###.' + O + O + '....#') + slant(3.67, 4, 1, 8) + dots(9, '#####'),
    dots(0, '.###.' + O + '....# ....# ..##. ....# ....# ....#' + O + '.###.'),
    slant(2.67, 0, 1, 5) + [(0.33, 6), (0.67, 6)] + dots(5, '...#. ...#. ##### ...#. ...#.'),
    dots(0, '##### #.... #.... #.... ####. ....# ....# ....#' + O + '.###.'),
    dots(0, '.###.' + O + '#.... #.... ####.' + O * 4 + '.###.'),
    dots(0, '#####' + O + '....#') + slant(3.67, 3, 1.67, 9),
    dots(0, '.###.' + O * 3 + '.###.' + O * 4 + '.###.'),
    dots(0, '.###.' + O * 4 + '.#### ....# ....#' + O + '.###.'),
]
BONES[0] = dots(0, '.###.' + O * 8 + '.###.')


def stamp(bones):
    on = set()
    for x, y in bones:
        x0, y0 = int(x * STEP + 0.5), int(y * STEP + 0.5)
        on |= {(i, j) for i in range(x0, min(WIDE, x0 + PEN)) for j in range(y0, min(TALL, y0 + PEN))}
    # The outer corners lose one cell.
    cut = {(x, y) for x, y in on for dx in (-1, 1) for dy in (-1, 1)
           if all((x + dx * k, y) in on and (x, y + dy * k) in on and (x + dx * k, y - dy) not in on and (x - dx, y + dy * k) not in on for k in range(PEN))}
    return on - cut


def ring(r):
    return {(x, y) for x in range(15) for y in range(15) if r - 4.2 < ((x - 7) ** 2 + (y - 7) ** 2) ** 0.5 < r}


def outline(on):
    """Follows the edges of the cells, so that no seam shows between two of them."""
    step = {}
    for x, y in on:
        for a, b, gone in (((x, y), (x + 1, y), (x, y - 1)), ((x + 1, y), (x + 1, y + 1), (x + 1, y)), ((x + 1, y + 1), (x, y + 1), (x, y + 1)), ((x, y + 1), (x, y), (x - 1, y))):
            if gone not in on:
                step.setdefault(a, []).append(b)
    pen = TTGlyphPen(None)
    while step:
        start = at = next(iter(step))
        path, way = [], None
        while True:
            ways = step[at]
            # Where two corners touch, turn right, and stay with the same shape.
            to = min(ways, key=lambda q: 0 if way is None else {(-way[1], way[0]): 0, way: 1}.get((q[0] - at[0], q[1] - at[1]), 2))
            ways.remove(to)
            if not ways:
                del step[at]
            new = (to[0] - at[0], to[1] - at[1])
            if new != way:
                path.append(at)
            at, way = to, new
            if at == start:
                break
        for i, (x, y) in enumerate(path):
            (pen.moveTo if i == 0 else pen.lineTo)((x * CELL, (TALL - y) * CELL))
        pen.closePath()
    return pen.glyph()


def block(x, y, w, h):
    return {(i, j) for i in range(x, x + w) for j in range(y, y + h)}


shapes = {n: stamp(b) for n, b in zip(['zero', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine'], BONES)}
shapes.update({'.notdef': set(), 'space': set(), 'colon': block(0, 11, PEN, PEN) | block(0, 26, PEN, PEN), 'degree': ring(7.5), 'minus': block(0, 18, 14, PEN)})
wide = {n: (WIDE + GAP) * CELL for n in shapes}
wide.update({'colon': (PEN + GAP) * CELL, 'degree': 15 * CELL, 'minus': 18 * CELL, 'space': 8 * CELL})
# In 10:58:07 the last three are blank and as wide as ever: a widget's clock is a timer, and shows no seconds.
shapes.update({'colon.off': set(), 'digit.off': set()})
wide.update({'colon.off': wide['colon'], 'digit.off': wide['zero']})
DIGITS = 'zero one two three four five six seven eight nine'
RULES = '@D = [%s];\nlookup OFF { sub colon by colon.off; %s } OFF;\nfeature calt { sub colon @D @D colon\' lookup OFF @D\' lookup OFF @D\' lookup OFF; } calt;' % (
    DIGITS, ' '.join('sub %s by digit.off;' % d for d in DIGITS.split()))
marks = dict(names)
marks.update({ord('\u00b0'): 'degree', ord('-'): 'minus', 0x2212: 'minus'})
# The first one stands for characters that a font lacks.
build('PixelNumbers', sorted(shapes, key=lambda n: n != '.notdef'), marks, {n: outline(c) if c else TTGlyphPen(None).glyph() for n, c in shapes.items()}, wide, TALL * CELL, RULES)

# The same digits as cells, for pictures in which the clock runs quickly from one hour to another.
rows = ['{ ' + ', '.join('0x%06x' % sum(1 << x for x in range(WIDE) if (x, y) in stamp(b)) for y in range(TALL)) + ' }' for b in BONES]
open(os.path.join(os.path.dirname(__file__), '..', 'Core', 'Numbers.hpp'), 'w', encoding='utf8', newline='\n').write('''// Made by tools/fonts.py: the digits of the big clock as cells, a bit for each.
#pragma once
#include "Overlay.hpp"

namespace pixel {
struct Numbers
{
    static constexpr int W = %d, H = %d, GAP = %d, PEN = %d, TOP = 18, DROP = 2;
    static constexpr uint32_t Digits[10][H] = {
        %s };
    static int Right(bool clock24) { return clock24 ? 256 : 239; }
    static void Put(Arr<byte> idx, int x, int y, int k) { if (x >= 0 && x < Scene::CW && y >= 0 && y < Scene::SH) idx[y * Scene::CW + x] = (byte)k; }
    /// `top` is the first row that is seen.
    static void Draw(Arr<byte> idx, int top, int hour, int minute, bool clock24)
    {
        int hh = clock24 ? hour : hour %% 12 == 0 ? 12 : hour %% 12;
        bool two = clock24 || hh > 9;
        for (int pass = 0; pass < 2; pass++)
        {
            int off = pass == 0 ? DROP : 0, x = Right(clock24) - ((two ? 4 : 3) * (W + GAP) + PEN) + off, y = top + TOP + off;
            auto digit = [&](int n) { for (int j = 0; j < H; j++) for (int i = 0; i < W; i++) if (Digits[n][j] >> i & 1) Put(idx, x + i, y + j, pass * 3); x += W + GAP; };
            if (two) digit(hh / 10);
            digit(hh %% 10);
            for (int j = 0; j < PEN; j++) for (int i = 0; i < PEN; i++) { Put(idx, x + i, y + 11 + j, pass * 3); Put(idx, x + i, y + 26 + j, pass * 3); }
            x += PEN + GAP;
            digit(minute / 10); digit(minute %% 10);
        }
    }
};
}
''' % (WIDE, TALL, GAP, PEN, ',\n        '.join(rows)))
