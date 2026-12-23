"""By the water: the open sea."""
import math

from places.kit import H, W, Canvas, still

# ---- Océan: on a raft, a great wave curling over from the left --------------------------------

SKY = [(86, 140, 184), (104, 160, 196), (128, 180, 204)]            # top to horizon
CLOUD, CLOUD_SHADE = (196, 218, 222), (158, 194, 212)
SEA_FAR, SEA, SEA_DEEP, GLINT = (62, 118, 164), (44, 94, 146), (32, 70, 120), (118, 186, 208)
FOAM, FOAM_SHADE = (246, 246, 232), (178, 216, 226)
WAVE = [(24, 58, 112), (34, 84, 146), (52, 122, 184), (92, 176, 208)]  # the hollow's edge -> the wave's back
LOG_LIT, LOG, LOG_SHADE, LOG_END = (222, 182, 126), (190, 144, 94), (86, 50, 44), (242, 214, 162)
MAST, MAST_SHADE = (150, 100, 62), (98, 62, 46)
ROPE, ROPE_SHADE = (178, 74, 62), (120, 44, 50)
SAIL, SAIL_SHADE, SAIL_RED, SAIL_RED_SHADE = (240, 226, 196), (204, 182, 156), (206, 74, 64), (156, 48, 56)
HORIZON = 27
CREST = [(0, 17), (3, 11), (7, 6), (12, 3), (18, 2), (23, 3), (27, 6), (30, 10), (31, 13)]      # the wave's back, left to lip
HOLLOW = (28, 20, 11, 9.5)                                           # centre x, y, radii: the curl, open to the right


def between(points, x):
    """The height at `x` of a line through `points`."""
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        if x0 <= x <= x1:
            return y0 + (y1 - y0) * (x - x0) / (x1 - x0)
    return H


@still
def _ocean():
    c = Canvas()
    for y in range(HORIZON):
        c.box(0, y, W - 1, y, SKY[0] if y < 9 else SKY[1] if y < 19 else SKY[2])
    for x, y, n in ((40, 9, 14), (70, 9, 9), (36, 19, 10), (60, 19, 12), (88, 19, 8)):                # the bands' edges, broken
        c.box(x, y, x + n - 1, y, SKY[0] if y == 9 else SKY[1])
    for cx, cy, r in ((90, 21, 5), (83, 24, 4), (95, 17, 5), (77, 25, 3)):                          # a bank of cloud
        c.disc(cx, cy, r, CLOUD, 1.2)
    for cx, cy, r in ((91, 25, 6), (84, 26, 4), (77, 27, 2)):
        c.disc(cx, cy, r, CLOUD_SHADE, 1.5)
    c.box(43, 5, 55, 6, CLOUD_SHADE)                                   # and a wisp by itself, higher up
    c.box(46, 4, 52, 4, CLOUD)
    c.box(45, 5, 53, 5, CLOUD)
    c.box(0, HORIZON, W - 1, 32, SEA_FAR)
    c.box(0, 33, W - 1, H - 1, SEA)
    c.box(0, 41, W - 1, H - 1, SEA_DEEP)
    for x, y, n in ((52, 29, 6), (66, 30, 4), (86, 29, 7), (62, 32, 5), (90, 34, 5), (84, 37, 6)):     # swell
        c.box(x, y, x + n - 1, y, SEA if y < 33 else SEA_DEEP)
    for x, y, n in ((88, 41, 6), (0, 42, 5), (10, 43, 9)):
        c.box(x, y, x + n - 1, y, SEA)

    hx, hy, rx, ry = HOLLOW                                          # the wave: all that isn't the hollow of its curl
    for x in range(0, 46):
        back = between(CREST, x) if x <= 31 else H
        foot = 29 + 12 * max(0, (x - 16) / 30) ** 1.3                    # its base, sliding under to the right
        for y in range(H):
            q = math.hypot((x - hx) / rx, (y - hy) / ry)
            if q < 1 or y < back or (y < foot and (x > hx or y > hy) and x > hx - 2 and y > hy):
                continue
            c.put(x, y, WAVE[0] if q < 1.12 else WAVE[1] if q < 1.42 else WAVE[2] if q < 1.72 else WAVE[3] if q < 1.9 else WAVE[2])
    for x in range(0, 32):                                            # foam along its back, thick and scalloped
        top = round(between(CREST, x))
        for y in range(top, top + 3 + (x % 5 in (1, 2, 3)) - (x < 3)):
            c.put(x, y, FOAM if y < top + 2 else FOAM_SHADE)
    for x, y0, y1 in ((26, 8, 12), (27, 8, 11), (28, 9, 14), (29, 10, 13), (30, 11, 16), (31, 12, 15), (32, 14, 15)):  # its claws
        c.box(x, y0, x, y1, FOAM)
        c.put(x, y1, FOAM_SHADE)
    for x, y in ((33, 11), (34, 17), (5, 5), (9, 1), (15, 0), (31, 19), (24, 0), (29, 5)):            # spray
        c.put(x, y, FOAM)
    for x, y, n in ((8, 33, 6), (18, 36, 7), (2, 38, 6), (12, 40, 5)):                               # foam on its foot
        c.box(x, y, x + n - 1, y, FOAM_SHADE if n < 6 else FOAM)

    c.box(77, 5, 78, 35, MAST_SHADE)                                   # mast and sail
    c.box(77, 5, 77, 35, MAST)
    for y in range(8, 26):
        belly = round(2.2 * math.sin((y - 8) / 17 * math.pi))
        for x in range(69 - belly, 86 - belly):
            red = 14 <= y <= 18
            shade = x > 82 - belly or y > 23
            c.put(x, y, (SAIL_RED_SHADE if shade else SAIL_RED) if red else SAIL_SHADE if shade else SAIL)
    c.box(68, 7, 86, 7, MAST)
    c.box(68, 26, 85, 26, MAST)
    for i, y in enumerate((34, 37, 40)):                               # three logs, the nearest the longest
        a, b = 29 - i, 80 + i
        c.box(a, y, b, y, LOG_LIT)
        c.box(a, y + 1, b, y + 1, LOG)
        c.box(a, y + 2, b, y + 2, LOG_SHADE)
        c.box(a - 1, y, a, y + 1, LOG_END)
        c.put(b + 1, y + 1, LOG_SHADE)
        for x in (34, 66):                                              # lashings
            c.box(x, y, x + 1, y + 1, ROPE)
            c.box(x, y + 2, x + 1, y + 2, ROPE_SHADE)
    for x, n in ((24, 5), (33, 8), (46, 4), (56, 9), (70, 5), (79, 6)):  # the water breaking on the front log
        c.box(x, 43, x + n - 1, 43, FOAM_SHADE)
    c.box(25, 42, 26, 42, FOAM)
    c.box(83, 42, 85, 42, FOAM)
    c.stamp(["a...a", ".a.a.", "..a.."], 62, 3, {"a": FOAM})
    c.stamp(["a.a", ".a."], 91, 5, {"a": FOAM})
    return c


def ocean(f):
    c = _ocean()
    for i, (x, y, n) in enumerate(((56, 30, 4), (88, 31, 5), (86, 39, 4), (44, 31, 3))):             # glints on the swell
        if (f + 4 * i) % 16 < 6:
            c.box(x, y, x + n - 1, y, GLINT)
    if f % 16 in range(6, 12):                                        # the foam on the front log comes and goes
        c.box(41, 43, 44, 43, FOAM_SHADE)
        c.box(65, 43, 68, 43, FOAM_SHADE)
    return c


PLACES = {"ocean": ocean}
