"""Indoors: the throne room."""
import math

from places.depth import ball, noise, pillar, shade, tone
from places.kit import H, W, Canvas, lit, still, swing

# ---- Royal: a long hall of columns, a throne on its steps, a candelabrum, a round carpet ----------

STONE = [(150, 158, 204), (112, 120, 174), (84, 92, 146), (62, 68, 118), (44, 48, 92), (30, 32, 68)]
MARBLE = [(250, 242, 250), (216, 204, 232), (172, 156, 202), (126, 108, 164), (86, 72, 128), (54, 44, 92)]
TILE = [(178, 162, 208), (150, 134, 190), (122, 106, 166), (90, 76, 134)]
TILE_DARK = [(104, 88, 148), (80, 66, 124), (60, 48, 100), (42, 32, 76)]
DRAPE = [(206, 146, 236), (158, 98, 206), (116, 64, 168), (80, 42, 126), (50, 26, 86), (32, 16, 60)]
GOLD = [(255, 248, 190), (255, 218, 112), (236, 170, 66), (184, 112, 54), (116, 66, 50)]
RED = [(255, 142, 110), (230, 80, 76), (188, 46, 64), (136, 30, 60), (88, 20, 50)]
WAX = [(255, 250, 232), (238, 222, 204), (190, 164, 170)]
GEM = [(226, 252, 255), (118, 208, 240), (58, 130, 200), (34, 76, 146)]
FLAME, FLAME_CORE = (255, 172, 70), (255, 246, 184)
GLOWS = (2.1, 1.4, .8), (1.6, 1.12, .84), (1.22, 1.02, .94)                              # what the candlelight does to red, green and blue, from the flames outwards
SPARKLE, DARK = (255, 252, 226), (24, 18, 52)
SPARKLES = [(71, 6, 0), (87, 12, 9), (69, 20, 5), (79, 2, 12), (21, 21, 3), (88, 30, 14), (26, 41, 7)]    # x, y, phase: where the gold catches the flames
VANISH = (60, 15)                                                      # where every line running away from us meets
STEPS = ((79, 38, 23, 3.9, 3), (79, 33.6, 17, 2.9, 3))                      # the dais: centre, radii, height of each step


def wall_foot(x):
    """The row where the left wall meets the floor; past column 34 it is the back wall's."""
    return VANISH[1] + max(26, VANISH[0] - x) * .47


def _hall(c):
    """The left wall and its courses running away, the back wall, a floor of tiles."""
    for x in range(W):
        foot = wall_foot(x)
        for y in range(H):
            if y > foot:                                              # tiles
                z = 28 / (y - VANISH[1])
                u, v = (x - VANISH[0]) * z, 30 * z
                pale = (math.floor(u / 11 + 40) + math.floor(v / 8)) % 2
                value = .86 - .55 * min(1, abs(x - 30) / 60) - .016 * (H - y) + (noise(math.floor(u / 11), math.floor(v / 8), 3) - .5) * .06
                c.put(x, y, tone(TILE if pale else TILE_DARK, value))
                continue
            if x < 34:                                                # the side wall: its courses all run to one point
                near = VANISH[0] - x
                course = (y - VANISH[1]) / near * 8 + 20
                joint = 130 / near + (math.floor(course) % 2) * .5
                line = course % 1 < 8 / near or joint % 1 < 130 / near ** 2
                value = .5 - .006 * abs(x - 18) + (noise(math.floor(joint), math.floor(course), 5) - .5) * .2
            else:                                                     # the back wall, plain: it is behind the Plynling
                line = y % 6 == 3 or (x + 7 * (y // 6 % 2)) % 14 == 4 and y % 6 != 3
                value = .52 - .1 * abs(x - 48) / 40 + (noise((x + 7 * (y // 6 % 2)) // 14, y // 6, 8) - .5) * .12
            c.put(x, y, tone(STONE, value - (.17 if line and x < 34 else .12 if line else 0) - (.3 if y < 4 else .16 if y < 7 else 0)))
        c.put(x, round(foot), STONE[4])
        c.put(x, round(foot) - 1, STONE[3 if x < 34 else 2])


def _column(c, x, base, half):
    """A round column with its foot and head, half as wide as `half`."""
    shade(c, x + half * 2.2, base, half * 2.4, max(.6, half * .32), DARK, .4, 1)
    pillar(c, lambda y: x - half, lambda y: x + half, 0, base, MARBLE, 0)
    for k in (-.45, .1, .55):                                         # flutes
        for y in range(base - 2):
            if half > 2:
                c.mix(round(x + k * half), y, MARBLE[4], .3)
    for up, wide in ((0, 1.5), (round(half * .45) + 1, 1.24)):
        for y in range(base - up - (half > 3), base - up + 1):
            for u in range(round(x - half * wide), round(x + half * wide) + 1):
                c.put(u, y, tone(MARBLE, 1 - .8 * (u - x + half * wide) / (2 * half * wide) - (.2 if y == base - up else 0)))


def _folds(c, x0, x1, top, bottom, step=5.2):
    """A hanging, its folds round and deep, darker towards the floor."""
    for x in range(x0, x1 + 1):
        for y in range(round(top(x)), round(bottom(x)) + 1):
            k = ((x + .7 * math.sin(y / 7 + x / 9)) / step) % 1
            c.put(x, y, tone(DRAPE, .98 - abs(k - .32) * 1.5 - y / 90))


def _dais(c):
    """Two round steps, the carpet running down them."""
    for cx, cy, rx, ry, high in STEPS:
        shade(c, cx - 1, cy + high + .8, rx + 1.5, ry, MARBLE[4], .6)
        for x in range(math.floor(cx - rx), min(W, math.ceil(cx + rx) + 1)):
            k = (x - cx) / (rx + .3)
            if abs(k) > 1:
                continue
            bow = ry * math.sqrt(1 - k * k)
            red = abs(x - cx) < 7 + (cy > 35) * 1.4
            for y in range(round(cy - bow), round(cy + bow) + 1):       # its top,
                c.put(x, y, tone(RED, .74 - .3 * k) if red else tone(MARBLE, .78 - .3 * (k + 1) / 2))
            for y in range(round(cy + bow) + 1, round(cy + bow) + high + 1):          # and its face
                c.put(x, y, tone(RED, .34 - .2 * k) if red else tone(MARBLE, .42 - .26 * k))
            edge = 7 + (cy > 35) * 1.4
            if edge <= abs(x - cx) < edge + 1:
                c.box(x, round(cy - bow), x, round(cy + bow) + high, GOLD[2])
            elif not red:
                c.put(x, round(cy + bow), MARBLE[0 if k < .2 else 1])


def _throne(c):
    """Gold round deep red velvet, a jewel on its crest, the seat's top turned towards us."""
    shade(c, 82, 34.4, 12, 1.4, DARK, .5)
    for y in range(4, 31):                                            # its back: a gold frame round deep red velvet
        for x in range(69, 90):
            k = (x - 79) / 8.6
            top = 8 - 3.4 * math.sqrt(max(0, 1 - k * k))
            if abs(k) > 1 or y < top:
                continue
            inside = abs(x - 79) < 6.6 and y > top + 2.2
            if inside:
                tuft = math.cos((x - 79) * math.pi / 3) * math.cos((y - 12) * math.pi / 3)
                c.put(x, y, tone(RED, .5 - .3 * (x - 79) / 7 + .24 * tuft - (.28 if y < top + 3.4 or x < 73.6 else 0)))
            else:
                c.put(x, y, tone(GOLD, .8 - .5 * k - (.3 if abs(abs(x - 79) - 7) < .6 else 0) + (.2 if y < top + 1 else 0)))
    for x, y in ((76, 15), (82, 15), (79, 12), (79, 18), (76, 21), (82, 21)):
        c.put(x, y, RED[4])
    for x, y, r in ((71, 7, 1.7), (87, 7, 1.7)):
        ball(c, x, y, r, r, GOLD, 0, gain=1.2)
    c.stamp(["g.g.g.g", "ggggggg", ".GGGGG."], 76, 3, {"g": GOLD[1], "G": GOLD[3]})
    ball(c, 79, 2.4, 1.9, 2.1, GEM, 0, gain=1.2)
    for y in range(23, 29):                                           # the seat: a cushion, its top towards us
        half = 7 + (y - 23) * .35
        for x in range(round(79 - half), round(79 + half) + 1):
            c.put(x, y, tone(RED, .98 - .3 * (x - 79 + half) / (2 * half) - (.09 * (y - 23)) - (.35 if y == 23 else 0)))
    for x in range(70, 89):                                           # the gold apron under it, carved
        for y, light in ((29, .95), (30, .62), (31, .36)):
            c.put(x, y, tone(GOLD, light - .2 * (x - 79) / 9 + (.2 if (x + y) % 4 == 0 else 0)))
        c.box(x, 32, x, 33, (58, 22, 50))
    for x0 in (67, 88):                                               # arms: a post, a rest running back, a scroll in front
        pillar(c, lambda y: x0, lambda y: x0 + 3, 21, 34, GOLD, 0)
        for x in range(x0, x0 + 4):
            for y in range(17, 21):
                c.put(x, y, tone(RED if 0 < x - x0 < 3 else GOLD, .95 - .1 * (x - x0) - .06 * (20 - y)))
        ball(c, x0 + 1.5, 21.4, 2.5, 2.2, GOLD, 0, gain=1.15)
        c.put(x0 + 2, 22, GOLD[4])
        c.box(x0 - 1, 34, x0 + 4, 34, GOLD[3])


@still
def _room():
    c = Canvas()
    _hall(c)
    _column(c, 31, 28, 1.2)
    _column(c, 25.5, 32, 2.2)
    _folds(c, 62, 95, lambda x: 0, lambda x: 27)                          # hangings behind the throne
    for x in range(60, W):                                            # and the canopy over it, scalloped, fringed with gold
        k = ((x - 60) % 9 - 4) / 4.6
        low = 1.4 + 2.4 * (1 - k * k)
        for y in range(0, round(low) + 1):
            c.put(x, y, tone(DRAPE, .95 - .4 * abs(k) - .06 * y))
        c.put(x, round(low) + 1, GOLD[1 if x % 3 else 2])
        if x % 2:
            c.put(x, round(low) + 2, GOLD[3])
    for y in range(30, H):                                            # a round carpet, lying clear of the steps
        for x in range(20, 64):
            d = (abs((x - 41.5) / 17.6) ** 2.7 + abs((y - 38) / 5.2) ** 2.7) ** (1 / 2.7)
            if d <= 1:
                value = .58 - .14 * (x - 41.5) / 18 + .05 * (y - 38) / 5 + (noise(x / 4, y / 1.5, 6) - .5) * .12
                c.put(x, y, tone(GOLD, value - .08) if .8 < d < .9 else tone(RED, value - (.2 if d >= .9 else .16 if d < .55 else 0)))
            elif d < 1.08 and y > 38:
                c.mix(x, y, DARK, .4)
    _dais(c)
    _throne(c)
    return c


def royal(f):
    """The three flames dance, their light breathes on the walls, the columns and the floor, the gold catches it here and there,
    the tied curtain stirs."""
    c = _room()
    reach = 13 + round(1.4 * swing(f) + .6 * swing(3 * f, 5))
    for y in range(H):
        for x in range(0, 44):
            d = math.hypot(x - 15.5, y - 13)
            if d < reach + 7:
                gain = GLOWS[0 if d < reach - 6 else 1 if d < reach else 2]
                c.put(x, y, tuple(min(top, round(v * k)) for v, k, top in zip(c.px[x, y], gain, (255, 236, 214))))
    shade(c, 19, 40.6, 8, 1, DARK, .45, 1)
    ball(c, 15.5, 40.4, 5, 1.7, GOLD, 0, gain=1.1)                         # the candelabrum: a foot, a turned stem, two curved arms
    pillar(c, lambda y: 14.6 - (y in (27, 34)) - (y > 37), lambda y: 16.4 + (y in (27, 34)) + (y > 37), 19, 39, GOLD, 0)
    for x in range(9, 23):
        k = (x - 15.5) / 6.2
        y = 20 + round(4.6 * math.sqrt(max(0, 1 - k * k)))
        for v in range(20 if abs(k) > .96 else y, y + 1):
            c.put(x, v, GOLD[1 if x < 15 else 2])
        c.put(x, y + 1, GOLD[3])
    candles = ((9, 13), (15, 10), (21, 14))
    for x, top in candles:
        cup = 20 if x != 15 else 18
        pillar(c, lambda y: x, lambda y: x + 1.4, top, cup, WAX, 0)
        c.put(x + 1, top, WAX[0])
        c.box(x - 1, cup, x + 2, cup, GOLD[0])
        c.box(x - 1, cup + 1, x + 2, cup + 1, GOLD[3])
    for i, (x, top) in enumerate(candles):                               # the flames: tall, leaning, short, leaning back
        y, shape = top - 1, (f + 3 * i) // 2 % 4
        c.box(x, y - 1, x + 1, y, FLAME)
        c.put(x + (shape in (1, 2)), y - 2, FLAME)
        if shape != 2:
            c.put(x + (shape == 1), y - 3, FLAME)
        if shape == 0:
            c.put(x, y - 4, FLAME)
        c.put(x, y, FLAME_CORE)
        c.put(x + 1, y - (shape == 0), FLAME_CORE)
    _column(c, 1, 42, 4.4)                                                # the nearest column, cut by the frame, and its curtain
    hem = lambda x: 3 + 17 * math.sqrt(max(0, 1 - (x / (8.2 + .8 * swing(f, 4))) ** 2))
    _folds(c, 0, 7, lambda x: 0, hem, 4.4)
    for x in range(0, 8):
        y = round(hem(x)) + 1
        c.put(x, y, GOLD[1])
        c.put(x, y + 1, GOLD[3])
    for x, y, phase in SPARKLES:
        if lit(f, phase, 4):
            c.put(x, y, SPARKLE)
            if lit(f, phase - 1, 2):
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    c.put(x + dx, y + dy, SPARKLE)
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"royal": (FLAME, FLAME_CORE, SPARKLE)}
PLACES = {"royal": royal}
