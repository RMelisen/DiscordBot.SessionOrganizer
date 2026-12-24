"""Under a great sky: the starry night."""
import math

from places.depth import ball, blend, ground, haze, noise, shade, table, tone
from places.groves import fir, tufts
from places.kit import H, W, Canvas, along, lit, still, swing

# ---- Nuit étoilée: a hill over a lake and its hamlet, mountains, the moon ----------------------

NIGHT = [(112, 146, 196), (80, 114, 174), (56, 84, 148), (40, 60, 118), (30, 42, 92), (22, 28, 70)]          # horizon to top
AIR = (92, 124, 180)
MOON = [(255, 252, 214), (255, 238, 164), (242, 208, 118), (204, 162, 96)]
MOON_DARK, GLOW = (56, 78, 134), (150, 178, 222)
STAR, STAR_WARM, STAR_DIM = (252, 248, 230), (255, 224, 138), (134, 162, 210)
CLOUD = [(206, 216, 238), (150, 168, 212), (104, 124, 180), (72, 92, 150)]
ROCK = [(214, 224, 244), (142, 164, 208), (90, 112, 166), (58, 78, 134), (40, 56, 106)]
LAKE = [(150, 182, 222), (92, 126, 184), (60, 90, 152), (42, 64, 122)]
SLOPE = [(126, 172, 158), (84, 132, 138), (56, 100, 120), (38, 74, 102), (26, 52, 82)]
HILL = [(176, 212, 160), (116, 164, 138), (74, 124, 120), (46, 90, 104), (28, 60, 84)]
NEEDLES = [(158, 204, 182), (74, 122, 130), (38, 76, 102), (24, 50, 80), (16, 34, 62)]
BARK = [(74, 72, 104), (56, 54, 86), (38, 38, 68), (24, 26, 52)]
WAY = [(214, 208, 200), (170, 164, 178), (116, 118, 150), (72, 80, 120)]
ROOF, ROOF_SHADE, HOUSE, HOUSE_SHADE = (176, 104, 116), (106, 60, 92), (184, 184, 206), (104, 108, 152)
WINDOW, WINDOW_LIT = (255, 200, 104), (255, 238, 172)
SMOKE, SHADE = (196, 206, 230), (16, 30, 62)
DUST = [(86, 1), (89, 4), (81, 6), (84, 9), (78, 9), (75, 12), (80, 13), (72, 14), (69, 16), (88, 0)]            # stars of the Milky Way
FAINT = [(3, 4), (30, 10), (41, 3), (52, 6), (58, 13), (68, 2), (66, 12), (82, 3), (93, 12), (79, 9), (32, 13), (44, 12), (4, 13), (62, 8), (56, 1),
         (37, 7), (95, 3)]
BRIGHT = [(32, 4, 2, STAR), (64, 6, 1, STAR), (75, 5, 1, STAR_WARM), (88, 8, 2, STAR), (47, 2, 1, STAR_WARM), (35, 15, 1, STAR_WARM),
          (70, 10, 1, STAR), (93, 5, 1, STAR)]                             # x, y, length of its arms, ink
DOOR, SLATE, SLATE_SHADE = (96, 58, 72), (124, 130, 178), (72, 74, 126)
BRICKS = {"g": WINDOW, "d": DOOR, "B": SLATE, "b": SLATE_SHADE, "R": ROOF, "r": ROOF_SHADE, "w": HOUSE, "s": HOUSE_SHADE, "l": WINDOW}
HOUSES = ((61, 28), (70, 30), (81, 28))                                # where each one's front corner stands


def hill_top(x):
    return 32 + ((x - 46) / 25) ** 2 * 1.3 + .13 * max(0, 34 - x)


def _range(c, peaks, ramp, steep, bottom, snow, seed):
    """Mountains, lit on the moon's side, their ridges broken, snow on what is high enough."""
    for x in range(W):
        top, px, py = min((y + abs(x - at) * steep * (.8 + .5 * noise(x / 3, at, seed)), at, y) for at, y in peaks)
        for y in range(round(top), bottom + 1):
            edge = px + (noise(y / 1.8, px, seed + 3) - .4) * (y - py) * .8
            light = (.62 if x < edge else .2) + (noise((x + y * (1 if x < edge else -1)) / 2.2, y / 5, seed + 8) - .5) * .5
            white = y < py + snow + 2.5 * noise(x / 1.6, 1, seed + 2)
            c.put(x, y, tone(ramp, light + (.4 if white else 0)))


@still
def _sky():
    c = Canvas()
    for y in range(H):
        for x in range(W):
            c.put(x, y, tone(NIGHT, (y + 1.1 * math.sin(x / 8 + y / 5) + .8 * math.sin(x / 3.1)) / 26))
    for y in range(0, 24):                                            # the Milky Way, leaning across the right
        mid = 88 - y * 1.15 + 1.5 * math.sin(y / 2.6)
        for x in range(W):
            d = abs(x - mid) + 3 * (noise(x / 2.4, y / 2.4, 4) - .5)
            if d < 7:
                c.mix(x, y, (170, 176, 226), .36 if d < 2.2 else .22 if d < 4.6 else .1)
    return c


@still
def _land():
    """Everything under the sky, on a canvas of its own: what it leaves black is sky."""
    c = Canvas()
    _range(c, ((4, 17), (22, 21), (40, 19), (58, 20), (76, 15), (92, 18)), haze(ROCK, AIR, .5), .62, 26, 2.6, 5)
    _range(c, ((-4, 21), (12, 23.5), (31, 23), (50, 24), (67, 22), (87, 20)), haze(ROCK, AIR, .22), .5, 27, .4, 9)
    for y in range(26, 34):                                           # the lake, paler where it is far
        for x in range(W):
            ripple = noise(x / 7, y * 1.7, 6)
            c.put(x, y, tone(haze(LAKE, AIR, max(0, .4 - (y - 26) * .1)), .78 - .07 * (y - 26) + (ripple - .5) * .5))
    for x in range(W):                                                # woods on its far shore, and their reflection
        h = 4.2 * noise(x / 5, 1, 12) + 1.6 * noise(x / 1.4, 2, 12) - 1
        for y in range(round(26 - h), 27):
            c.put(x, y, blend(NEEDLES[1 if y < 27 - h and noise(x / 1.4, 2, 13) > .4 else 2], AIR, .34))
        c.mix(x, 27, NEEDLES[2], .5)
    for x in range(50, W):                                            # the near shore, climbing to the right: the hamlet's
        top = round(29.6 - 3.4 * min(1, max(0, x - 54) / 16) + .5 * math.sin(x / 4))
        for y in range(top, 36):
            c.put(x, y, tone(haze(SLOPE, AIR, .12), .85 - .1 * (y - top) + (noise(x / 5, y / 2, 14) - .5) * .7 - (x - 60) / 140))
    for x, y in ((66, 28), (78, 29), (88, 29), (57, 30)):                   # small firs between the houses
        fir(c, x, y + 1, 5, 4, haze(NEEDLES, AIR, .1))
    c.stamp(["..g..", "..B..", ".BBb.", ".BBb.", ".wws.", ".wls.", ".wws.", ".wws.", ".wws."], 73, 18, BRICKS)        # its little church
    for x, y in HOUSES:
        shade(c, x + 4, y + 1, 5, .7, SHADE, .5, 1)
        c.stamp(["...RRRR.", "..RRRRrr", ".RRRRrrr", ".wwwwss.", ".wlwdsl.", ".wwwdss."], x - 3, y - 5, BRICKS)
        c.put(x, y - 6, ROOF_SHADE)
    ground(c, hill_top, HILL, AIR, 22, patch=10, seed=23, rough=1.25, light=lambda x, y: .36 - (x - 10) / 125 - .026 * (y - 32) + (.18 if y < hill_top(x) + 1 else 0))
    for y in range(31, H):                                            # a path coming up from a door of the hamlet
        mid, half = table(((31, 71), (32, 69), (34, 65), (37, 66), (40, 71), (43, 79)), y), table(((31, .5), (33, 1), (35, 1.7), (43, 5.5)), y)
        for x in range(round(mid - half), round(mid + half) + 1):
            if y >= hill_top(x) or y < 33:
                k = (x - mid) / max(.5, half)
                c.put(x, y, tone(WAY, .82 - .3 * k - (.2 if k > .7 else 0) + (noise(x / 3, y / 1.5, 3) - .5) * .4))
    return c


def nuit_etoilee(f):
    """The moon's glow breathes and its light glitters on the lake, every star blinks in its own turn, smoke rises from the
    hamlet, the firs stir, a breeze lifts the grass."""
    c = _sky()
    breath = round(swing(f))                                          # -1, 0 or 1: steps, or every cell changes on every frame
    for y in range(0, 28):                                            # the glow, lighter than any band behind it
        for x in range(0, 38):
            d = math.hypot(x - 20, y - 10)
            if d < 15.5 + breath:
                c.mix(x, y, GLOW, .32 + .04 * breath if d < 9.6 + breath * .5 else .19 if d < 12.4 + breath * .7 else .08)
    for y in range(2, 20):                                            # the moon: a globe, a crescent of it lit
        for x in range(11, 30):
            if math.hypot(x - 20, y - 10) <= 7.7:
                edge = math.hypot(x - 23.6, y - 7.7) - 6.9
                spot = noise(x / 2.2, y / 2.2, 31) > .64
                c.put(x, y, blend(MOON_DARK, GLOW, .12 if spot else 0) if edge < 0 else tone(MOON, .28 + edge / 4.4 - (.22 if spot else 0)))
    for i, (x, y) in enumerate(FAINT):
        if not lit(f, 7 * i, 4):
            c.put(x, y, STAR if lit(f, 7 * i + 8, 3) else STAR_DIM)
    for i, (x, y) in enumerate(DUST):
        c.mix(x, y, STAR, .15 + .55 * max(0, swing(f, 5 * i)))
    for i, (x, y, size, ink) in enumerate(BRIGHT):
        beat = (f + 5 * i) % 16                                       # each shrinks to a point in its own turn
        size -= 1 if beat in (5, 6, 11, 12) else 2 if 7 <= beat <= 10 else 0
        c.put(x, y, STAR)
        for r in range(1, size + 1):
            for dx, dy in ((r, 0), (-r, 0), (0, r), (0, -r)):
                c.put(x + dx, y + dy, ink if r == size else STAR)
    for x, y, rx, r in ((9, 14.6, 6, 1.2), (4, 15.6, 6, 1.5), (27, 18.6, 7, 1.2), (33, 19.2, 5, .9)):        # thin clouds, the moon on them
        ball(c, x, y, rx, r + (breath > 0 and x < 20) * .3, haze(CLOUD, AIR, .1 if x < 40 else .4), 0, gain=1.3)
    land, black = _land(), (0, 0, 0, 255)
    for y in range(12, H):
        for x in range(W):
            if land.px[x, y] != black:
                c.px[x, y] = land.px[x, y]
    for y in range(27, 36):                                           # the moon on the water: glints in a column, longer near us
        half = (y - 24.5) * .5 + .6
        for x in range(8, 36):
            off = abs(x - 20.8 - .8 * swing(f, 5 * y))
            if off <= half and y < round(hill_top(x)) and (y % 2 or off < half * .5) and noise(x / 1.7, y * 3.1 + f // 4 * 5.3, 41) > (.3 if y % 2 else .52):
                c.mix(x, y, MOON[1], .95 if off < half * .6 else .5)
    for x, y in ((61, 21), (81, 21)):                                 # smoke, a little to the side as it thins
        for i in range(4):
            u = along(f, 4 * i + x)
            at, up = x + round(1.4 * u * math.sin(6 * u + x)), y - round(9 * u)
            c.mix(at, up, SMOKE, .75 * (1 - u))
            if u > .3:
                c.mix(at + 1, up, SMOKE, .55 * (1 - u))
    for i, (x, y) in enumerate(HOUSES):                                 # a candle behind each window
        if lit(f, 6 * i, 4):
            c.put(x, y - 1, WINDOW_LIT)
        c.mix(x + 1, y + 1, WINDOW, .3)
    for x, base, h, w in ((13, 40, 12, 8), (3, 42, 25, 15)):                # firs: on the brow, and one cut by the frame
        shade(c, x + 6, base + .6, w * .7, 1, SHADE, .45, 1)
        fir(c, x, base, h, w, NEEDLES, f, BARK)
    shade(c, 96, 42.4, 12, 1.4, SHADE, .5, 1)
    shade(c, 4, 43, 13, 1.6, SHADE, .6)
    fir(c, 93, 42, 41, 25, NEEDLES[1:], f, BARK)
    tufts(c, f, ((25, 40), (58, 37), (35, 37), (61, 42), (84, 41)), HILL[0], HILL[1])
    for i, (x, y) in enumerate(((27, 36), (33, 39), (57, 41), (38, 42), (74, 36))):                          # flowers, closed for the night, pale
        c.put(x, y, (214, 220, 246) if i % 2 else (178, 178, 232))
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"nuit_etoilee": (*MOON, STAR, STAR_WARM, WINDOW, WINDOW_LIT)}
PLACES = {"nuit_etoilee": nuit_etoilee}
