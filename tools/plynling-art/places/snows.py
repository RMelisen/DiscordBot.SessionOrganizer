"""In the snow: under the northern lights, in a field with a snowman."""
import math

from places.depth import ball, blend, ground, haze, noise, shade, table, tone
from places.heights import sky
from places.kit import H, W, Canvas, along, lit, still, swing
from places.skies import _range

WOOD = [(238, 194, 146), (190, 138, 104), (138, 94, 86), (90, 60, 70), (56, 38, 56)]


def white_fir(c, cx, base, h, w, needles, snow, f=None):
    """A fir under snow: tiers of boughs, a thick white pad on each, the needles showing below it."""
    tiers = max(3, round(h / 5.5))
    c.box(round(cx - w / 14), base - 2, round(cx + w / 14), base + (h > 20), needles[-1])
    for t in reversed(range(tiers)):
        top = base - h + t * h / tiers * .97
        bottom = base - h + (t + 1.34) * h / tiers
        wide = w / 2 * ((t + 1) / tiers) ** .85
        stir = 1 if f is not None and lit(f, 5 * t + round(cx), 8) else 0
        for x in range(round(cx - wide), round(cx + wide) + 1):
            u = (x - cx) / max(.5, wide)
            first = top + (bottom - top) * abs(u) ** 1.15 * .72
            last = min(base, bottom - 1.4 * u * u + ((x * 5 + t * 3) % 4 == 0) + (stir if abs(u) > .72 else 0))
            pad = first + (last - first) * (.62 + .3 * (noise(x / 2.4, t, 7) - .5))
            for y in range(round(first), round(last) + 1):
                if y <= pad:
                    c.put(x, y, tone(snow, .92 - .42 * (u + .3) - .25 * (y - first) / max(1, pad - first)))
                else:
                    c.put(x, y, tone(needles, .55 - .45 * u))


# ---- Aurore boréale: ribbons over the peaks, a frozen lake that gives them back, a cabin ----------

POLAR = [(66, 132, 150), (42, 98, 132), (30, 70, 112), (24, 50, 94), (20, 34, 74), (16, 24, 56)]                     # horizon to top
POLAR_AIR = (52, 108, 140)
GREEN, TEAL, VIOLET, ROSE = (120, 255, 178), (70, 226, 206), (168, 104, 244), (246, 124, 206)
PEAK = [(232, 248, 250), (168, 208, 226), (106, 152, 190), (68, 106, 152), (44, 72, 118)]
NIGHT_SNOW = [(222, 250, 244), (164, 218, 226), (112, 168, 200), (76, 122, 170), (50, 84, 134), (34, 58, 104)]
NIGHT_FIR = [(74, 124, 138), (44, 86, 112), (28, 58, 88), (18, 38, 66)]
WINDOW, WINDOW_LIT, LIT_SNOW = (255, 200, 104), (255, 240, 176), ((255, 232, 158), (214, 200, 178))
SMOKE = (176, 204, 220)


def ribbon(c, f, foot, tall, low, high, seed, strength, x0=0, x1=W - 1):
    """A curtain of light: bright along its lower edge, fading upwards in rays, folding a little back and forth."""
    for x in range(x0, x1 + 1):
        y0 = foot(x) + 1.5 * math.sin(x / 5.5 + seed + 1.1 * swing(f, seed))
        ray = .5 + .5 * noise(x / 1.7, 1, seed) + .16 * swing(f, 3 * x + seed)
        h = tall * (.55 + .7 * noise(x / 3.6, 2, seed))
        ends = min(1, (x - x0 + 2) / 10, (x1 - x + 2) / 10)
        for y in range(round(y0 - h), round(y0) + 2):
            t = min(1, max(0, (y0 - y) / h))
            glow = strength * ray * ends * ((1 - t) ** 1.2 + (.35 if y >= round(y0) - 1 else 0)) * (.4 if y > y0 else 1)
            # In five steps: with eight, the picture weighed twice any other and took the bot nearly twice as long to draw.
            glow = math.floor(glow * 5 + .5 + (.36 * (noise(x / 1.3, y / 2.2, seed + 9) - .5) if ends < 1 else 0)) / 5
            if glow > 0:
                c.mix(x, y, blend(low, high, min(1, math.floor(t * 5) / 4)), min(.92, glow))


@still
def _polar():
    c = Canvas()
    sky(c, POLAR, 26, .3)
    return c


@still
def _ice_land():
    """The land, on a canvas of its own: what it leaves black is sky; the lake is filled in later."""
    c = Canvas()
    _range(c, ((8, 15), (24, 18), (45, 19.4), (62, 16), (80, 12.6), (96, 17)), haze(PEAK, POLAR_AIR, .42), .72, 25, 5, 5)
    _range(c, ((-3, 18), (16, 21.4), (37, 22), (58, 22.4), (74, 20), (92, 19)), haze(PEAK, POLAR_AIR, .14), .55, 26, 2.4, 9)
    for x in range(W):                                                # woods along the far shore
        h = .6 + 2.6 * noise(x / 1.6, 1, 12)
        for y in range(round(26 - h), 27):
            c.put(x, y, blend(NIGHT_FIR[1 if y < 26 - h * .4 else 2], POLAR_AIR, .3))
    return c


def _cabin(c, f):
    """A log cabin under its snow, its window lit, the light lying on the snow in front."""
    shade(c, 89, 32.6, 9, .9, NIGHT_SNOW[5], .5)
    for y in range(24, 33):                                           # its front, and its side going off
        for x in range(70, 81):
            c.put(x, y, tone(WOOD[1:], .74 - .3 * (y % 2) - .02 * (x - 70)))
        for x in range(81, 91):
            c.put(x, y, tone(WOOD[1:], .34 - .24 * (y % 2)))
    for j, y in enumerate(range(18, 24)):                              # the gable
        for x in range(75 - j, 76 + j + 1):
            c.put(x, y, tone(WOOD[1:], .66 - .3 * (y % 2)))
    for i in range(8):                                                # snow on the roof, thick at the edge
        for x in range(76 + i, 88 + i):
            c.put(x, 16 + i, tone(NIGHT_SNOW, .84 - .03 * (x - 76 - i) - .04 * i))
        c.put(75 - i, 17 + i, NIGHT_SNOW[0])
        c.put(74 - i, 17 + i, NIGHT_SNOW[0])
        c.put(75 - i, 18 + i, NIGHT_SNOW[2])
    c.box(83, 24, 95, 24, NIGHT_SNOW[3])
    c.box(84, 12, 86, 17, WOOD[2])                                     # its chimney
    c.box(86, 12, 86, 17, WOOD[3])
    c.box(83, 11, 87, 11, NIGHT_SNOW[0])
    c.box(73, 26, 77, 29, WOOD[3])                                     # its window
    c.box(74, 26, 76, 28, WINDOW_LIT if lit(f, 0, 11) else WINDOW)
    c.box(75, 26, 75, 28, WOOD[2])
    for s in range(1, 6):                                             # the window's light on the snow, its two panes
        for x in (72 - s, 76 - s):
            c.box(x, 33 + s, x + 2, 33 + s, LIT_SNOW[0 if s < 5 else 1])
    c.box(84, 26, 86, 32, WOOD[4])                                     # its door
    for i in range(5):                                                # smoke, straight up in the cold
        u = along(f, 3 * i)
        c.mix(85 + round(1.2 * u * math.sin(5 * u + i)), 10 - round(10 * u), SMOKE, .7 * (1 - u))
        c.mix(86 + round(1.2 * u * math.sin(5 * u + i)), 10 - round(10 * u), SMOKE, .5 * (1 - u))


def aurore_boreale(f):
    """The ribbons fold and their rays flicker, the ice gives them back, stars blink, smoke rises from the cabin."""
    c = _polar()
    for i, (x, y) in enumerate(((5, 3), (14, 8), (31, 2), (38, 11), (47, 4), (55, 9), (66, 3), (70, 11), (90, 4), (93, 10), (26, 13), (60, 15), (3, 11))):
        if not lit(f, 7 * i, 4):
            c.put(x, y, (240, 252, 250) if i % 3 else (156, 196, 214))
    ribbon(c, f, lambda x: 7 + 3.4 * math.sin(x / 15 + 2.4), 9, ROSE, VIOLET, 3, .5, 0, 60)
    ribbon(c, f, lambda x: 19 - 13 * (x / 95) ** 1.2 + 2.6 * math.sin(x / 11), 15, GREEN, VIOLET, 7, .8)
    ribbon(c, f, lambda x: 17 + 2 * math.sin(x / 8 + 1), 11, TEAL, GREEN, 12, .5, 58, 95)
    above = c.copy()
    land, black = _ice_land(), (0, 0, 0, 255)
    for y in range(10, H):
        for x in range(W):
            if land.px[x, y] != black:
                c.px[x, y] = land.px[x, y]
    for y in range(27, 36):                                           # the ice: the sky upside down, dulled, a few cracks
        for x in range(W):
            seen = above.px[x, max(0, round(20 - (y - 27) * 2.1))][:3]
            c.put(x, y, blend(blend(seen, POLAR_AIR, .3), (190, 236, 238), .1 + .1 * (noise(x / 9, y * 1.4, 4) > .6)))
    bank = lambda x: 34.4 - 3.8 * min(1, max(0, x - 56) / 14) + 1.6 * math.exp(-((x - 30) / 12) ** 2) - 1.6 * math.exp(-((x - 4) / 12) ** 2)
    ground(c, bank, NIGHT_SNOW, POLAR_AIR, 21, patch=13, rough=.8, seed=5,
           light=lambda x, y: .14 - (x - 20) / 260 - .012 * (y - 34) + (.3 if y < bank(x) + 1 else 0))
    _cabin(c, f)
    for i in range(7):                                                # steps in the snow, up to its door
        t = i / 6
        x, y = round(90 - 5 * t + (i % 2) * 2), round(42.4 - 8 * t ** .8)
        c.box(x, y, x + (t < .5), y, NIGHT_SNOW[4 if x < 88 or y > 38 else 1])
    shade(c, 23, 39.6, 7, .9, NIGHT_SNOW[5], .5, 1)
    white_fir(c, 18, 39, 15, 10, NIGHT_FIR, NIGHT_SNOW, f)
    shade(c, 14, 42.6, 12, 1.4, NIGHT_SNOW[5], .5, 1)
    white_fir(c, 4, 43, 34, 22, NIGHT_FIR, NIGHT_SNOW, f)
    white_fir(c, 97, 43, 22, 14, NIGHT_FIR, NIGHT_SNOW[1:], f)
    for i, (x, y) in enumerate(((28, 38), (36, 41), (57, 40), (66, 41), (31, 42), (46, 42), (79, 39))):                # snow glittering
        if lit(f, 5 * i, 3):
            c.put(x, y, (240, 255, 250))
    return c


# ---- Flocons: a field under falling snow, a white fir, a snowman, sledge tracks ------------------

PALE = [(255, 238, 230), (240, 232, 242), (216, 224, 244), (188, 206, 238), (160, 186, 228), (136, 164, 216)]           # horizon to top
PALE_AIR = (212, 222, 242)
SNOW = [(255, 255, 255), (238, 245, 253), (208, 224, 246), (168, 192, 230), (126, 152, 204), (90, 112, 168)]
FIR = [(120, 168, 160), (72, 124, 132), (46, 88, 108), (30, 60, 84)]
SCARF = [(255, 130, 110), (226, 68, 74), (166, 38, 62)]
HAT, CARROT, COAL = [(110, 104, 140), (70, 64, 100), (44, 40, 70)], [(255, 178, 92), (232, 122, 58)], (48, 46, 74)
TRACK = ((25, 41), (26, 45), (27, 50), (28, 52), (30, 47), (32, 38), (35, 27), (39, 21), (43, 17))              # row, middle


@still
def _snowfield():
    c = Canvas()
    sky(c, PALE, 24)
    for x, y, r, wide, air in ((60, 46, 23, 1.9, .55), (22, 48, 24, 1.6, .4), (92, 47, 24, 1.4, .26)):                 # white hills
        ball(c, x, y, r * wide, r, haze(SNOW, PALE_AIR, air), 0, gain=1.5, dim=.04)
    for x, base, h, w, air in ((44, 25, 4, 3, .62), (48, 25, 5, 3, .6), (52, 25, 4, 3, .62), (30, 26, 7, 5, .46), (35, 26, 5, 4, .5), (66, 26, 6, 4, .46),
                               (71, 26, 9, 6, .36), (62, 25, 4, 3, .55), (88, 26, 11, 7, .28), (94, 27, 13, 8, .24)):
        white_fir(c, x, base, h, w, haze(FIR, PALE_AIR, air), haze(SNOW, PALE_AIR, air * .5))
    ground(c, lambda x: 26.4 + .8 * math.sin(x / 9 + 1), SNOW, PALE_AIR, 22, patch=13, rough=.75, seed=9,
           light=lambda x, y: .2 - .12 * max(0, x - 60) / 36 - .1 * math.exp(-((y - 33) / 2) ** 2) * (abs(x - 50) > 16))
    for crest, x0, x1, deep, dim in ((lambda x: 28.6 + 1.5 * math.sin(x / 8 + .6), 0, W, 3.4, .1), (lambda x: 32 + 2 * math.sin(x / 11 + 3.4), 0, W, 5, .04),
                                     (lambda x: 36.6 + 1.5 * math.sin(x / 14 + 5.2), 0, W, 8, 0)):
        _drift(c, crest, x0, x1, deep, dim)
    for x, y, long in ((72, 26, 6), (88, 27, 7), (66, 26, 4), (30, 26, 4)):                                        # the far firs' shadows
        for i in range(long):
            c.mix(x + 1 + i, y + (i < long / 2), SNOW[4], .5)
    for side in (-1, 1):                                              # the tracks of a sledge, off to the hills
        last = None
        for y in range(H - 1, 25, -1):
            x = round(table(TRACK, y) + side * (.5 + (y - 25) * .27))
            for u in range(min(x, last if last is not None else x), max(x, last if last is not None else x) + 1):
                c.put(u, y, SNOW[3])
                if y > 33:
                    c.put(u, y - 1, SNOW[4])
            last = x
    posts = ((76, 31, 6), (87, 33.4, 8), (97, 36, 10.4))                            # a fence, half buried
    for (x0, y0, h0), (x1, y1, h1) in zip(posts, posts[1:]):
        for part in (.78, .4):
            for x in range(round(x0), round(x1) + 1):
                t = (x - x0) / (x1 - x0)
                y, thick = y0 + (y1 - y0) * t - (h0 + (h1 - h0) * t) * part, 1 + (t * (x1 > 80))
                c.put(x, round(y) - 1, SNOW[0])
                c.box(x, round(y), x, round(y) + round(thick) - 1, WOOD[2])
                if thick > 1.5:
                    c.put(x, round(y) + 1, WOOD[3])
    for x, y, h in posts:
        w = 1 if h < 7 else 2 if h < 10 else 3
        for i in range(w):
            c.box(round(x) + i, round(y - h), round(x) + i, round(y), WOOD[1 if i == 0 else 3 if i == w - 1 else 2])
        c.box(round(x) - (w > 2), round(y - h) - 1, round(x) + w - (w < 3), round(y - h) - 1, SNOW[0])
    return c


def _drift(c, crest, x0, x1, deep, dim=0.0):
    """A bank of wind-blown snow: bright along its crest, blue where it turns away from the light, fading into the next one."""
    for x in range(x0, x1):
        top, slope = crest(x), crest(x + 1) - crest(x - 1)
        for y in range(round(top), min(H, round(top + deep) + 1)):
            t = (y - top) / deep
            value = 1 - dim - 1.5 * max(0, slope) * (1 - t) - .34 * t + (.2 if y == round(top) else 0) + (noise(x / 5, y / 1.6, 33) - .5) * .16
            c.put(x, y, tone(SNOW, max(.42, value)))


def _cast(c, x0, x1, y, tip, ink, t):
    """The shadow of something standing on (x0-x1, y), drawn out to `tip`: broad at its foot, a point at its end."""
    for v in range(round(tip[1]), y + 1):
        k = (y - v) / (y - tip[1])
        for x in range(round(x0 + (tip[0] - x0) * k), round(x1 + (tip[0] - x1) * k) + 1):
            c.mix(x, v, ink, t)


def _bough(c, f):
    """The end of a branch hanging in from the corner, close to us and dark, heavy with snow."""
    dip = lit(f, 9, 8)
    for i in range(13):
        x, y = 95 - i, 2 + round(.03 * i * i) + (dip and i > 8)
        c.box(x, y, x, y + 1 + (noise(x / 1.6, 1, 12) > .35) * 2, FIR[3 if i % 3 else 2])
        if i % 4 != 3:
            c.box(x, y - 2 + (i > 9), x, y - 1, SNOW[1 if i % 4 else 0])
            c.put(x, y, SNOW[3])


def _snowman(c, f):
    """Three balls of snow, a hat, a scarf whose end lifts, stick arms."""
    _cast(c, 74, 85, 41, (101, 33), SNOW[4], .8)
    ball(c, 78, 35.6, 6.8, 5.6, SNOW, 0, gain=1.3, dim=.06)
    ball(c, 78, 27.6, 5, 4.6, SNOW, 0, gain=1.3, dim=.04)
    ball(c, 78, 20.6, 4, 3.8, SNOW, 0, gain=1.25, dim=.02)
    for i in range(7):                                                # arms
        c.put(73 - i, 27 - round(i * .7), WOOD[3])
        c.put(83 + i, 27 - round(i * .5), WOOD[4])
    for x, y in ((67, 22), (69, 21), (88, 22), (91, 24)):
        c.put(x, y, WOOD[3])
    for x in range(74, 83):                                           # the scarf
        c.put(x, 24, tone(SCARF, .9 - .1 * (x - 74)))
        c.put(x, 25, tone(SCARF, .6 - .1 * (x - 74)))
    lift = lit(f, 2, 8)
    for j in range(5):
        c.box(80 + (j > 2 and lift), 26 + j, 81 + (j > 2 and lift), 26 + j, SCARF[1 if j % 2 else 0])
        c.put(82 + (j > 2 and lift), 26 + j, SCARF[2])
    for x, y in ((76, 18), (80, 18), (78, 29), (78, 33), (78, 37)):          # coal
        c.put(x, y, COAL)
    for x, y in ((75, 22), (77, 23), (79, 23), (81, 22)):
        c.put(x, y, COAL)
    c.box(74, 20, 78, 20, CARROT[0])
    c.box(76, 19, 78, 19, CARROT[0])
    c.put(73, 20, CARROT[1])
    c.put(78, 20, CARROT[1])
    c.box(73, 16, 83, 16, HAT[1])                                       # his hat
    c.box(73, 16, 76, 16, HAT[0])
    for x in range(75, 82):
        c.box(x, 11, x, 15, tone(HAT, .95 - .15 * (x - 75)))
    c.box(75, 14, 81, 14, SCARF[1])
    c.box(75, 10, 80, 10, SNOW[0])


def flocons(f):
    """Snow falls, the near flakes big and fast, the far ones a dust; the boughs give under it, the scarf lifts."""
    c = _snowfield()
    for i in range(26):                                               # far: a dust, half a cell a frame
        x, y = noise(i * 1.7, 1, 41) * 96, (noise(i * 2.3, 2, 41) * 8 + f * .5) % 8
        for k in range(4):
            c.mix(round(x + 29 * k) % W, round(y + 8 * k + 3 * (i % 3)) % 34, SNOW[0], .6)
    _snowman(c, f)
    _cast(c, 2, 23, 41, (43, 32), SNOW[4], .75)
    white_fir(c, 11, 41, 40, 26, FIR, SNOW, f)
    for crest, x0, x1 in ((lambda x: 40.4 + .1 * max(0, x - 6), 0, 29), (lambda x: 41.6 - .13 * (x - 68), 68, W)):              # the banks against us, in the shade
        for x in range(x0, x1):
            for y in range(round(crest(x)), H):
                c.put(x, y, SNOW[1] if y == round(crest(x)) else SNOW[3] if noise(x / 4, y / 1.5, 17) < .6 else SNOW[4])
    _bough(c, f)
    for i in range(16):                                               # halfway, a cell and a half a frame
        x, y = (i * 37 + 11) % W, (i * 13 + f * 1.5) % 24
        for k in (0, 24):
            c.put(round(x + 1.2 * math.sin(2 * math.pi * f / 16 + i)), round(y + k), SNOW[0])
    for i in range(9):                                                # near: soft, three cells a frame
        x, y = (i * 41 + 5) % W, (i * 19 + f * 3) % 48 - 2
        x = round(x + 1.6 * math.sin(2 * math.pi * f / 16 + 2 * i))
        if not 30 < x < 66:
            c.box(x, round(y), x + 1, round(y) + 1, SNOW[0])
            for dx, dy in ((-1, 0), (2, 1), (0, -1), (1, 2)):
                c.mix(x + dx, round(y) + dy, SNOW[1], .6)
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"aurore_boreale": (WINDOW, WINDOW_LIT, *LIT_SNOW), "flocons": ()}
PLACES = {"aurore_boreale": aurore_boreale, "flocons": flocons}
