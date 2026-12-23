"""Among trees: the clearing every Plynling has without a thème."""
import math

from places.kit import H, W, Canvas, along, lit, swing

# ---- La clairière (the default): a misty clearing at dusk, a mossy stump ----------------------

MIST = [(150, 194, 160), (118, 166, 146), (90, 140, 132), (72, 118, 116)]     # near the horizon -> away from it
FAR_TREES, FAR_TREES_SIDE = (100, 150, 138), (82, 130, 124)
THIN_TRUNK, THIN_TRUNK_SIDE = (80, 128, 122), (60, 104, 104)
MID, MID_LIT, BUSH_LIT = (50, 90, 92), (76, 122, 108), (70, 116, 100)
BARK, BARK_LIT, BARK_DARK = (34, 62, 64), (58, 94, 78), (22, 42, 48)
GRASS_LIT, GRASS, GRASS_SHADE, GRASS_DARK = (138, 178, 92), (92, 140, 76), (62, 108, 68), (40, 78, 60)
LEAF_LIT, LEAF, LEAF_SHADE, LEAF_DARK = (122, 168, 88), (74, 124, 74), (44, 88, 66), (24, 54, 52)
WOOD_TOP, WOOD_RING, WOOD, WOOD_SHADE, WOOD_DARK = (206, 168, 116), (178, 136, 90), (122, 86, 58), (92, 62, 46), (62, 42, 38)
HORIZON = 33                                                    # where the floor starts
UNEVEN = [0, 0, 1, 1, 0, -1, -1, 0, 1, 0, 0, -1]                # a band's edge, so the mist never reads as a disc
FERN = ["..a.....b..",
        ".a.b.a.b.b.",
        "a.a.bab.b.b",
        ".a.bbabb.c.",
        "a.bb.b.bc.c",
        "..b.bbc.c..",
        "....bbc...."]
GLINTS = [(9, 2), (12, 4), (22, 3), (76, 3), (84, 2), (67, 2), (2, 7), (89, 6), (19, 6), (87, 9)]   # leaves catching light


TUFTS = ((26, 37), (31, 41), (66, 36), (68, 41), (12, 41), (35, 36), (87, 41))
MOTE = (226, 240, 184)
MOTES = [(23, 27, 0), (29, 20, 5), (34, 30, 11), (60, 26, 8), (66, 19, 2), (71, 29, 13), (26, 14, 9), (69, 12, 6), (44, 13, 14), (54, 17, 3)]   # x, lowest y, phase


def canopy(c, clumps):
    """Leaf clumps (cx, cy, r), each lit on its upper left, the small ones behind."""
    for cx, cy, r in sorted(clumps, key=lambda k: k[2]):
        for y in range(max(0, cy - r), cy + r + 1):
            for x in range(cx - r - 1, cx + r + 2):
                if math.hypot((x - cx) / 1.25, y - cy) + ((x * 3 + y * 5) % 4 == 0) * .9 > r:
                    continue
                light = ((x - cx) + (y - cy)) / r
                c.put(x, y, LEAF if light < -.7 else LEAF_SHADE if light < .55 else LEAF_DARK)


def near_trunk(c, x0, w, lit_right):
    """A big trunk framing the picture, lit on the side of the clearing, its foot flaring."""
    for y in range(0, H - 3):
        flare = max(0, y - 34) // 2
        a, b = x0 - flare, x0 + w - 1 + flare
        for x in range(a, b + 1):
            depth = (b - x) if lit_right else (x - a)
            c.put(x, y, BARK_LIT if depth == 0 else BARK if depth < w - 2 else BARK_DARK)
    for dx, y, n in ((2, 6, 5), (4, 14, 6), (1, 22, 5), (3, 30, 4)):
        c.box(x0 + dx, y, x0 + dx, y + n - 1, BARK_DARK)


def clairiere(f):
    """The mist breathes, motes rise through its light, the leaves catch it in turn, one comes down; a breeze in the grass."""
    c = Canvas()
    breath = .7 * swing(f)
    for y in range(H):                                          # the mist, brightest low over the horizon
        for x in range(W):
            d = math.hypot((x - 48) / 2.6, (y - HORIZON) / 1.25) + UNEVEN[(x // 3) % 12] * .8
            c.put(x, y, MIST[0] if d < 9 + breath else MIST[1] if d < 17 + breath else MIST[2] if d < 24 else MIST[3])
    for cx, h, r in ((22, 15, 5), (31, 11, 4), (38, 8, 3), (58, 8, 3), (65, 12, 4), (74, 16, 5)):   # a far treeline
        for j in range(h):
            half = round(r * (j + 1) / h)
            c.box(cx - half, HORIZON - h + j, cx + half, HORIZON - h + j, FAR_TREES if abs(cx - 48) < 20 else FAR_TREES_SIDE)
    for x, w in ((17, 2), (24, 1), (30, 2), (64, 1), (69, 2), (77, 2)):
        c.box(x, 0, x + w - 1, HORIZON - 1, THIN_TRUNK if abs(x - 48) < 26 else THIN_TRUNK_SIDE)
    for x, w in ((11, 4), (82, 4)):
        c.box(x, 0, x + w - 1, HORIZON, MID)
        c.box(x, 0, x, HORIZON, MID_LIT)
        c.put(x - 1, HORIZON, MID)
        c.put(x + w, HORIZON, MID)
    for cx, r in ((6, 5), (20, 4), (28, 3), (67, 3), (75, 4), (90, 5)):                             # bushes
        for x in range(cx - r, cx + r + 1):
            top = HORIZON - round(math.sqrt(max(0, r * r - (x - cx) ** 2)) * .8)
            c.box(x, top, x, HORIZON, MID)
            c.put(x, top, BUSH_LIT if x < cx + 1 else MID)
    for y in range(HORIZON, H):                                 # the floor, lit in the middle
        for x in range(W):
            d = abs(x - 48) / (22 + 14 * (y - HORIZON) / (H - HORIZON))
            c.put(x, y, GRASS if d < 1 else GRASS_SHADE if d < 1.45 else GRASS_DARK)
    for x in range(25, 73):                                     # its lit, uneven lip
        c.put(x, HORIZON + (x in (27, 28, 33, 40, 41, 55, 62, 63, 69)), GRASS_LIT)
    for i, (x, y) in enumerate(TUFTS):
        tall = (1, -2) if lit(f, 5 * i, 10) else (2, -1)
        for dx, dy in ((-1, -1), (0, 0), tall, (1, -1), (2, 0), (3, -1)):
            c.put(x + dx, y + dy, GRASS_LIT if dx < 2 else GRASS if 26 < x < 70 else GRASS_SHADE)
    for x, y, phase in MOTES:
        u = along(f, phase)
        c.mix(x, y - round(7 * u), MOTE, .85 * math.sin(math.pi * u))
    near_trunk(c, 0, 7, lit_right=True)
    near_trunk(c, 89, 7, lit_right=False)
    canopy(c, [(4, 3, 8), (15, 1, 7), (26, 0, 5), (36, -2, 4), (92, 3, 8), (81, 1, 7), (70, 0, 5), (60, -2, 4), (48, -3, 4), (0, 9, 5), (95, 9, 5)])
    for i, (x, y) in enumerate(GLINTS):
        shown = not lit(f, 7 * i, 5)
        c.put(x, y, LEAF_LIT if shown else LEAF)
        c.put(x + 1, y, LEAF_LIT if shown else LEAF)
        c.put(x + 1, y + 1, LEAF if shown else LEAF_SHADE)
    for i, (x, y) in enumerate(((13, 11), (21, 8), (29, 5), (73, 8), (79, 9), (64, 5))):               # the lowest leaves stir
        c.put(x, y + lit(f, 6 * i, 8), LEAF_SHADE)
    u = along(f, 5)                                                     # the leaf: out of the canopy, down to the grass
    x, y = 72 + round(1.6 * math.sin(4 * math.pi * u)), 7 + round(29 * u)
    c.put(x, y, LEAF_LIT)
    c.put(x + (1 if lit(f, 0, 8) else -1), y, LEAF)
    c.box(74, 35, 76, 41, WOOD)                                 # the stump
    c.box(77, 35, 81, 41, WOOD_SHADE)
    c.box(82, 35, 83, 41, WOOD_DARK)
    c.box(75, 34, 82, 34, WOOD_TOP)
    c.box(75, 35, 82, 35, WOOD_RING)
    c.box(77, 34, 80, 34, WOOD_RING)
    for x, d in ((73, 1), (74, 3), (75, 2), (76, 1), (81, 1), (82, 2), (83, 1)):                    # its moss
        c.box(x, 36, x, 35 + d, GRASS_SHADE)
        c.put(x, 36, GRASS)
    for x in (72, 73, 84, 85):
        c.put(x, 41, WOOD_DARK)
    c.stamp(FERN, 12, 32, {"a": LEAF_LIT, "b": LEAF, "c": LEAF_SHADE})
    return c


PLACES = {"clairiere": clairiere}
