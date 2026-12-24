"""At the water's edge: the beach in summer, the river coming down from its mountain."""
import math

from places.blooms import clump, limb
from places.depth import ball, ground, haze, noise, pillar, shade, table, tone
from places.groves import fir, tufts
from places.heights import sky
from places.kit import H, W, Canvas, lit, still, swing
from places.skies import _range

# ---- Plage: a bay, a parasol against us, a palm leaning in, waves that come and go, a crab --------

NOON = [(236, 250, 246), (190, 236, 244), (140, 214, 242), (96, 188, 236), (62, 158, 226), (44, 130, 210)]            # horizon to top
NOON_AIR = (190, 232, 240)
SEA = [(214, 255, 240), (126, 238, 222), (62, 206, 212), (34, 166, 200), (28, 124, 182), (26, 92, 156)]
FOAM = [(255, 255, 255), (226, 248, 248)]
SAND = [(255, 250, 220), (255, 236, 186), (248, 214, 152), (230, 182, 124), (196, 144, 108), (150, 104, 96)]
WET_SAND = (222, 186, 146)
STRIPES = [[(255, 160, 130), (244, 92, 84), (200, 54, 74), (146, 34, 66)], [(255, 255, 246), (250, 236, 220), (220, 198, 204), (170, 146, 172)]]
PALM = [(206, 240, 110), (118, 204, 92), (50, 154, 88), (26, 108, 86), (18, 70, 74)]
BARK = [(238, 196, 146), (192, 144, 110), (142, 100, 88), (94, 64, 72)]
CRAB = {"r": (240, 88, 62), "R": (255, 148, 100), "d": (176, 44, 58), "k": (50, 26, 44)}
SHORE = ((0, 25.4), (16, 27.2), (34, 29.4), (52, 31), (68, 33.6), (84, 37.6), (96, 42))                    # x, row where the sea stops


def shore(x):
    return table(SHORE, x)


def _frond(c, x0, y0, dx, dy, f, phase):
    """A palm frond: an arching rib, its leaflets hanging from it, the tip dipping in the breeze."""
    dip = 1 if lit(f, phase, 8) else 0
    n = round(math.hypot(dx, dy) * 1.5)
    for i in range(n + 1):
        t = i / n
        x, y = x0 + dx * t, y0 + dy * t + 7 * t * t - 6 * t * (1 - t) + dip * t * t
        drop = round(1 + 5.4 * math.sin(math.pi * min(1, .12 + t * .86)) - (i % 3))
        for j in range(max(1, drop)):
            c.put(round(x + j * (.5 if dx > 0 else -.5)), round(y) + 1 + j, PALM[1 if j < drop * .35 else 2 if j < drop * .75 else 3])
        c.put(round(x), round(y), PALM[0 if t < .8 else 1])


@still
def _bay():
    c = Canvas()
    sky(c, NOON, 20)
    for x, y, r in ((22, 15.4, 3), (27, 14, 4.2), (33, 15.6, 3), (40, 5, 1.8), (44, 4.4, 2.4), (48, 5.2, 1.6)):
        ball(c, x, y, r * 1.5, r * .8, haze([(255, 255, 255), (244, 250, 254), (208, 228, 246)], NOON_AIR, .15), 0, gain=1.2)
    for y in range(20, H):                                            # the sea: deep far off, clear over the sand
        for x in range(W):
            near = max(0, min(1, (y - 20) / max(1, shore(x) - 20)))
            c.put(x, y, tone(SEA, .22 + .7 * near ** 1.3 + (noise(x / (3 + 5 * near), y / .9, 4) - .5) * .4))
    for x in range(34, 55):                                           # a green island, its beach
        u = (x - 34) / 21
        top = 20 - 4.2 * math.sin(math.pi * u) ** .7 - 1.2 * (noise(x / 1.5, 1, 7) - .5)
        for y in range(round(top), 20):
            c.put(x, y, tone(haze(PALM[1:], NOON_AIR, .42), .9 - .16 * (y - top) - .3 * u))
        if .06 < u < .94:
            c.put(x, 20, haze(SAND, NOON_AIR, .3)[1])
    return c


def _parasol(c, f):
    """A great striped parasol tilted towards us, cut by the frame, its fringe stirring."""
    limb(c, ((9, 43, .8), (14, 6, .6)), [(255, 255, 250), (232, 214, 204), (176, 150, 156)])
    cx, cy = 13, 15
    for x in range(-9, 36):
        u = (x - cx) / 22.5
        if abs(u) > 1:
            continue
        lean = -.12 * (x - cx)
        top, low = cy - 14 * math.sqrt(1 - u * u) - lean * 1, cy + 2.4 * math.cos(u * math.pi * 2.5) * .6 - lean
        panel = math.asin(u) / math.pi * 7 + .5
        for y in range(round(top), round(low) + 1):
            k = (y - top) / max(1, low - top)
            across = math.asin(max(-1, min(1, u / max(.3, .3 + .7 * k)))) / math.pi * 7 + .5
            cloth = STRIPES[math.floor(across) % 2]
            c.put(x, y, tone(cloth, .92 - .42 * (u + 1) / 2 - .24 * k * k))
        if (x % 2 == 0) != lit(f, x // 6 * 3, 8):
            c.put(x, round(low) + 1, STRIPES[math.floor(panel) % 2][2])
    c.box(15, -1, 16, 1, SAND[4])


def plage(f):
    """The wave runs up the sand and draws back, the sea glints, the palm dips, the crab waves a claw, a sail leans."""
    c = _bay()
    sail = 1 if lit(f, 2, 8) else 0                                      # a boat, far out
    c.stamp(["...a...", "..aab..", "..aab..", ".aaabb.", ".aaabb.", "aaaabbb", "...d...", "ddddddd", ".ddddd."], 57, 12 + sail,
            {"a": (255, 172, 96), "b": (230, 100, 74), "d": (110, 66, 92)})
    c.box(57, 21, 63, 21, SEA[3])
    for i in range(24):                                               # glints
        x, y = round(94 * noise(i * 1.7, 1, 21)), round(21 + 14 * noise(i * 2.3, 2, 21) ** 1.4)
        if y < shore(x) - 2 and lit(f, 5 * i, 5):
            c.box(x, y, x + 1 + (y > 25), y, FOAM[0])
    ebb = 1.3 * swing(f)
    ground(c, lambda x: shore(x) + 1.2, SAND, NOON_AIR, 18, patch=12, rough=.8, seed=12,
           light=lambda x, y: .16 - .08 * (x - 30) / 60 - .008 * (y - 34))
    for x in range(W):                                                # the wave: a breaker, clear water, its foam's edge, wet sand
        near = .5 + .9 * x / 96
        edge = shore(x) + ebb * near + 1.1 * math.sin(x / 4.6) * near * .7 + .6
        for y in range(round(shore(x)) - 2, round(edge) + 1):
            c.put(x, y, SEA[0 if y > edge - 1.6 * near else 1])
        c.put(x, round(edge), FOAM[0])
        if x % 5 and near > .8:
            c.put(x, round(edge) - 1, FOAM[1])
        for y in range(round(edge) + 1, round(shore(x) + 2.6 * near + 1.4)):
            c.mix(x, y, WET_SAND, .7)
        roll = shore(x) - 3.4 * near - .5 * ebb + .8 * math.sin(x / 6 + 2)
        if noise(x / 7, 3, 5) > .32:
            c.put(x, round(roll), FOAM[0])
            c.put(x, round(roll) + 1, SEA[3 if x % 4 else 2])
    for i in range(11):                                               # steps in the sand, off along the water
        t = i / 10
        x, y = 60 - 40 * t + (i % 2) * 2.4 * (1 - t), 42.6 - 11 * t ** .8
        c.box(round(x), round(y), round(x) + (t < .5), round(y), SAND[4 if t < .6 else 3])
    shade(c, 17, 41, 21, 3.4, SAND[5], .42, 1)
    for y in range(37, 43):                                           # a towel, a bucket
        for x in range(round(16 - (y - 37) * .9), round(33 - (y - 37) * .9)):
            c.put(x, y, [(120, 214, 214), (255, 244, 214)][(x + round((y - 37) * .9)) // 3 % 2] if y < 42 else (52, 128, 148))
    _parasol(c, f)
    c.stamp([".yyyy.", "y....y", "bbbbbb", "bBBbdd", ".bBbd.", ".bbdd."], 1, 36, {"y": (255, 236, 150), "b": (74, 150, 226), "B": (150, 206, 250), "d": (44, 98, 182)})
    limb(c, ((99, 43, 2), (95, 30, 1.7), (89, 16, 1.5), (82, 6, 1.2)), BARK)                                          # the palm
    for i in range(12):
        t = i / 11
        c.box(round(97 - 14 * t ** 1.3 - 1), round(40 - 33 * t), round(97 - 14 * t ** 1.3 + 1), round(40 - 33 * t), BARK[2])
    for dx, dy, phase in ((14, -3, 0), (-7, 3, 9), (12, 5, 5), (-19, -1, 3), (-13, 6, 12), (-10, -5, 7)):
        _frond(c, 82, 6, dx, dy, f, phase)
    for x, y in ((81, 8), (84, 8)):
        ball(c, x, y, 1.4, 1.4, BARK, 0)
    up = lit(f, 1, 7)                                                   # the crab
    shade(c, 74, 41.4, 7, .8, SAND[5], .5)
    c.stamp(["R.R........", "RrR....R.R.", ".r.k..kRrR.", ".rrr..r.r..", "..rrrrrrr..", ".rRRrrrrrd.", ".rrrrrrrdd.", "r.r.r.r.d.d"] if up else
            ["...........", "R.R....R.R.", "RrRk..kRrR.", ".rrr..r.r..", "..rrrrrrr..", ".rRRrrrrrd.", ".rrrrrrrdd.", ".r.r.r.d.d."], 68, 34, CRAB)
    c.stamp([".a.", "aab", "a.b"], 35, 40, {"a": (255, 170, 130), "b": (226, 110, 100)})                                     # a starfish
    return c


# ---- Rivière: from the snowy mountain down between the firs, over its stones, to our feet ---------

DAY = [(244, 246, 238), (218, 238, 246), (180, 220, 246), (138, 196, 240), (100, 168, 230), (74, 142, 216)]          # horizon to top
DAY_AIR = (196, 222, 240)
PEAK = [(255, 255, 255), (212, 226, 244), (150, 172, 210), (108, 128, 178), (80, 96, 150)]
PINE = [(152, 206, 116), (88, 164, 104), (48, 124, 100), (30, 90, 92), (22, 60, 76)]
MEADOW = [(230, 238, 130), (174, 216, 98), (112, 182, 90), (66, 142, 88), (40, 100, 82)]
STREAM = [(240, 255, 255), (158, 230, 244), (86, 188, 230), (48, 142, 206), (34, 102, 174), (28, 72, 138)]
PEBBLE = [(238, 238, 234), (190, 196, 206), (142, 150, 172), (100, 106, 138), (68, 70, 106)]
BIRCH = [(255, 255, 248), (236, 232, 232), (196, 190, 206), (138, 130, 158)]
BIRCH_LEAF = [(238, 248, 140), (184, 222, 96), (116, 184, 88), (64, 138, 84), (36, 94, 78)]
HERON = {"a": (244, 248, 252), "b": (166, 184, 212), "c": (104, 122, 164), "k": (38, 42, 74), "o": (255, 176, 84), "l": (150, 104, 96)}
COURSE = ((25, 55, .5), (26.4, 57, 1), (28, 53, 1.7), (30, 57, 2.8), (32.4, 66, 4.8), (35, 74, 7.6), (38, 80, 11.4), (41, 84, 15.4), (44, 87, 19))    # row, middle, half width


def _course(y):
    mids, halves = [(a, b) for a, b, _ in COURSE], [(a, b) for a, _, b in COURSE]
    return table(mids, y), table(halves, y)


@still
def _valley():
    c = Canvas()
    sky(c, DAY, 24)
    for x, y, r in ((8, 12, 3), (14, 10.4, 4), (20, 12.2, 3), (78, 6, 2.2), (83, 5, 3), (89, 6.2, 2.2)):
        ball(c, x, y, r * 1.6, r * .8, [(255, 255, 255), (242, 248, 254), (210, 226, 246)], 0, gain=1.2)
    _range(c, ((28, 13), (67, 10.4), (78, 12.6), (94, 15)), haze(PEAK, DAY_AIR, .5), .7, 25, 3, 4)                         # the mountain, and those behind
    _range(c, ((52, 3), (41, 11)), haze(PEAK, DAY_AIR, .16), .86, 25, 7.4, 6)
    for x in range(W):                                                # wooded foothills
        h = 2.4 + 6 * (abs(x - 55) / 42) ** 1.2 + 1.2 * math.sin(x / 5)
        for y in range(round(25 - h), 26):
            c.put(x, y, tone(haze(PINE, DAY_AIR, .5), .7 - .1 * (y - 25 + h) - .2 * (x > 55) + (noise(x / 1.4, y / 1.8, 8) - .5) * .6))
    ground(c, lambda x: 25.6 + .5 * math.sin(x / 6), MEADOW, DAY_AIR, 20, patch=11, seed=15, light=lambda x, y: .1 - .1 * max(0, x - 60) / 36)
    for x, base, h, w, air in ((40, 26, 7, 5, .46), (44, 26, 5, 4, .52), (67, 26, 7, 5, .46), (63, 26, 5, 4, .52), (35, 27, 11, 6.4, .34), (72, 27, 12, 7, .32), (27, 28, 15, 8, .24),
                               (79, 28, 16, 9, .2), (89, 30, 23, 12, .08)):
        shade(c, x + w * .5, base, w * .6, .5, MEADOW[4], .4 * (1 - air))
        fir(c, x, base, h, w, haze(PINE, DAY_AIR, air))
    return c


def riviere(f):
    """The water runs towards us over its stones, foam comes and goes, a heron looks down, birch leaves flutter."""
    c = _valley()
    for y in range(25, H):                                            # the bed: a dark bank on the far side, shingle on ours
        mid, half = _course(y)
        near = (y - 25) / 18
        for x in range(round(mid - half - 1 - 3.4 * near), round(mid + half + 1 + 1.4 * near) + 1):
            u = (x - mid) / half
            if u < -1 and y > 27:
                c.put(x, y, tone(PEBBLE, .86 + (noise(x / 1.5, y / .9, 7) - .5) * .7))
            elif u > 1:
                if y > 28:
                    c.put(x, y, MEADOW[4])
            else:                                                     # the current: streaks along its course, coming down
                flow = sum(share * noise(u * (2 + 4 * near), y / 1.1 - f / 4 + turn, 33) for turn, share in ((0, 1 - f / 16), (4, f / 16)))     # two, so the loop closes
                c.put(x, y, tone(STREAM, .62 - .22 * near - .16 * u + (flow - .5) * .62 + (.16 if u < -.8 else 0)))
    for i, (y, u, r) in enumerate(((29.6, .4, .8), (32, -.4, 1.1), (34, .55, 1.4), (37, -.5, 1.9), (41.4, .1, 2.9))):           # stones, foam round them
        mid, half = _course(y)
        x = mid + u * half
        ball(c, x, y, r * 1.5, r, PEBBLE, 0, gain=1.2)
        for k in range(-round(r * 2), round(r * 2) + 1):
            if noise(k / 1.3, i + .6 * swing(f, 3 * i), 9) > .34:
                c.put(round(x + k), round(y + r * .8 + (r > 1.5) * (1 - abs(k) / (r * 2))), STREAM[0])
        if r > 1.6:
            c.put(round(x - 1), round(y - r), PEBBLE[0])
    for x, y, r in ((64, 42, 1.6), (67, 38.6, 1)):                                          # and on the bank
        ball(c, x, y, r * 1.5, r, PEBBLE, 0, gain=1.2)
    c.stamp(["..kkk...", "ooakak..", "...aa...", "...a....", "...aa...", "....ab..", "...abbb.", "...abbcc", "....bbcc", ".....l.c", ".....l..", "....ll.."] if not lit(f, 4, 6) else
            ["........", "........", "..kkk...", ".aakak..", "ooaaa...", "o..ab...", "...abbb.", "...abbcc", "....bbcc", ".....l.c", ".....l..", "....ll.."], 84, 25, HERON)      # a heron on the far bank
    shade(c, 15, 41, 16, 1.8, MEADOW[4], .5, 1)                          # two birches against us
    for x0, x1, r, seed in ((5, 7, 3.2, 3), (18, 16, 1.8, 8)):
        pillar(c, lambda y: x0 + (x1 - x0) * (1 - y / 43) - r * (.8 + .2 * y / 43), lambda y: x0 + (x1 - x0) * (1 - y / 43) + r * (.8 + .2 * y / 43), 0, 42 if r > 2 else 40, BIRCH, 0)
        for y in range(1, 41):
            n = noise(y / 1.3, 1, seed)
            if n > .62:
                a = round(x0 + (x1 - x0) * (1 - y / 43) - r * (.9 if y % 2 else .1))
                c.box(a, y, a + round(r * .9), y, (74, 62, 88))
    limb(c, ((16, 14, .7), (23, 8, .4), (30, 6, .3)), [BIRCH[1], BIRCH[2], BIRCH[3]])
    for i, (x, y, rx, ry, seed) in enumerate(((2, 2, 9, 6, 1), (14, 1, 9, 5.4, 2), (24, 2.6, 7, 4.4, 3), (0, 13, 4.4, 4, 4), (31, 5, 5, 3, 5), (20, 10, 4, 2.6, 6))):
        clump(c, x, y + (1 if x > 18 and lit(f, 3 * i, 8) else 0), rx, ry, BIRCH_LEAF, seed)
    for i, (x, y) in enumerate(((27, 34), (24, 39), (31, 41), (33, 36), (55, 41), (12, 42), (22, 43), (28, 43))):                                       # flowers
        c.put(x, y, (255, 255, 250) if i % 2 else (255, 190, 214))
        c.put(x, y + 1, MEADOW[4])
        if i % 3 == 0:
            c.put(x + 1, y, (255, 232, 130) if i % 2 else (246, 140, 180))
    tufts(c, f, ((25, 42), (52, 38), (10, 43), (37, 33), (47, 42)), MEADOW[1], MEADOW[1])
    tufts(c, f, ((2, 43), (6, 42), (17, 41), (20, 42)), MEADOW[1], MEADOW[2])
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"plage": (), "riviere": ()}
PLACES = {"plage": plage, "riviere": riviere}
