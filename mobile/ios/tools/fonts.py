"""Makes the font whose digits are blinds: 0 and 5 are a full square, everything else is empty.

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


f = FontBuilder(EM, isTTF=True)
f.setupGlyphOrder(order)
f.setupCharacterMap(names)
f.setupGlyf({n: glyph(n in ('zero', 'five')) for n in order})
f.setupHorizontalMetrics({n: (EM, 0) for n in order})
f.setupHorizontalHeader(ascent=EM, descent=0, lineGap=0)
f.setupNameTable({'familyName': 'PixelBlinds', 'styleName': 'Regular', 'psName': 'PixelBlinds-Regular', 'fullName': 'PixelBlinds Regular', 'uniqueFontIdentifier': 'PixelBlinds-Regular', 'version': 'Version 1.0'})
f.setupOS2(sTypoAscender=EM, sTypoDescender=0, sTypoLineGap=0, usWinAscent=EM, usWinDescent=0)
f.setupPost(isFixedPitch=1)
f.save(os.path.join(os.path.dirname(__file__), '..', 'Widget', 'Fonts', 'PixelBlinds.ttf'))
