"""Open country: the flowered meadow, the lavender, the desert."""
import math

from places.depth import ball, blend, far, ground, haze, noise, shade, spot, table, tone
from places.heights import sky, sun
from places.kit import H, W, Canvas, along, lit, still, swing

# ---- Prairie: a path off to the hills, a fence, daisies from big to a dot -----------------------

BLUE = [(74, 144, 222), (94, 164, 232), (120, 184, 240), (150, 204, 246), (184, 222, 248), (214, 236, 246)]
AIR = (196, 226, 240)
CLOUD = [(255, 255, 250), (246, 250, 252), (220, 234, 248), (186, 208, 238), (156, 184, 224)]
GRASS = [(206, 228, 100), (160, 206, 84), (116, 178, 72), (78, 146, 68), (48, 110, 66)]
LEAF = [(140, 192, 84), (88, 150, 76), (52, 112, 72), (36, 80, 64)]
PATH = [(246, 224, 170), (226, 194, 138), (194, 156, 110), (150, 118, 90)]
WOOD = [(236, 206, 160), (194, 152, 112), (142, 100, 82), (92, 64, 66)]
SHADOW = (34, 74, 78)
PETAL, PETAL_SHADE, PETAL_DARK = (255, 255, 248), (214, 224, 242), (166, 180, 218)
HEART_LIT, HEART, HEART_SHADE = (255, 232, 120), (255, 196, 64), (214, 132, 48)
PINK, PINK_SHADE, PINK_DARK = (255, 158, 184), (232, 104, 146), (176, 64, 120)
WING, WING_SHADE = (255, 156, 62), (210, 92, 46)
WING_PINK, WING_PINK_SHADE = (214, 120, 222), (142, 72, 178)
INK = (52, 40, 56)

MEADOW = 24                                                           # the horizon's row
WAY = ((20, 72), (22, 69), (24, 66), (25, 67), (26, 72), (27, 76), (28, 77), (30, 72), (32, 61), (35, 43), (38, 29), (43, 15))     # the path: row, middle
WIDE = ((20, .3), (25, .8), (27, 1.5), (29, 2.6), (32, 4.6), (35, 7), (38, 9.5), (43, 14))          # and half its width

BIG = ["..aa.aa..", ".aaaaaab.", "aaahhhaab", "aahhHHHab", "aaahHSSbb", ".aabSSbbc", ".abbbbbc.", "..bc.bc.."]
MIDDLE = [".aab.", "aahab", "aahSb", ".bbc."]
SMALL = [".a.", "ahb", ".b."]


def cloud(c, x, y, puffs, breath):
    """Round puffs (dx, dy, radius), lit from the left, on a flat shaded base; every other one a cell higher with `breath`."""
    for i, (dx, dy, r) in enumerate(puffs):
        ball(c, x + dx, y - r * .55 - dy - (breath > .3 and i % 2), r * 1.25, r, CLOUD, .5, y1=y, gain=1.15)
    left = round(min(x + dx - r * 1.1 for dx, _, r in puffs))
    right = round(max(x + dx + r * 1.1 for dx, _, r in puffs))
    for u in range(left, right + 1):
        c.put(u, y, CLOUD[3])
        c.mix(u, y - 1, CLOUD[3], .55)


def daisy(c, x, y, rows, stem, nod, pink=False):
    """A flower of the size of `rows`, its middle on (x, y), on its stem."""
    w, h = len(rows[0]), len(rows)
    for j in range(stem):
        at = x + round(math.sin(j / max(1, stem) * 2.6) * (w > 5))
        c.put(at, y + h // 2 + j, LEAF[2])
        if w > 5:
            c.put(at - 1, y + h // 2 + j, LEAF[1])
    if stem > 5:
        for dx, dy in ((1, 1), (2, 0), (3, 0), (4, -1), (3, -1)):
            c.put(x + dx, y + h // 2 + stem // 2 + dy, LEAF[0 if dy < 0 else 1])
        for dx, dy in ((-2, 2), (-3, 1), (-4, 1), (-5, 0), (-4, 0)):
            c.put(x + dx, y + h // 2 + stem // 2 + dy, LEAF[1 if dy < 1 else 2])
    a, b, d = (PINK, PINK_SHADE, PINK_DARK) if pink else (PETAL, PETAL_SHADE, PETAL_DARK)
    c.stamp(rows, x - w // 2, y - h // 2 + nod, {"a": a, "b": b, "c": d, "h": HEART_LIT, "H": HEART, "S": HEART_SHADE})


@still
def _meadow():
    c = Canvas()
    for y in range(H):                                                # no row is one colour from edge to edge
        for x in range(W):
            c.put(x, y, tone(BLUE, 1 - (y + 1.2 * math.sin(x / 9 + y / 6) + .8 * math.sin(x / 3.7)) / 27))
    for x, y, n in ((34, 0, 13), (28, 1, 8), (56, 2, 8)):
        c.box(x, y, x + n, y, BLUE[1])
    ball(c, 46, 39, 30, 20, haze(GRASS, AIR, .62), 0, gain=1.5, dim=.08)      # hills, each lit on its left flank, dark on its right
    ball(c, 90, 40, 34, 22, haze(GRASS, AIR, .46), 0, gain=1.5, dim=.08)
    ball(c, 8, 40, 31, 19, haze(GRASS, AIR, .34), 0, gain=1.5, dim=.08)
    ball(c, 62, 46, 27, 23, haze(GRASS, AIR, .24), 0, gain=1.5, dim=.08)
    for x, y, r in ((10, 24, 2.4), (14, 24.5, 1.8), (5, 24.5, 1.6), (88, 21.5, 1.8), (92, 21, 2.2), (81, 23, 1.3), (27, 24.5, 1.1)):     # copses
        shade(c, x + r, y + r * .8, r * 1.3, .5, SHADOW, .35)
        ball(c, x, y, r, r, haze(LEAF, AIR, .34), .3, gain=1.3)

    def light(x, y):                                                  # a bank on the left, a hollow on the right, dark near corners
        side = max(0, abs(x - 48) - 26 - (43 - y) * .9) / 26
        return .16 - .5 * side + .1 * math.sin(x / 11 + y / 5)
    ground(c, lambda x: 26.4 + .8 * math.sin(x / 9 + 2), GRASS, AIR, MEADOW, patch=8, light=light)
    shade(c, 27, 31.4, 7, 1, SHADOW, .45, 1)                               # an oak halfway, to measure the distance by
    c.box(22, 27, 23, 31, WOOD[3])
    c.box(22, 27, 22, 31, WOOD[2])
    crown = haze(LEAF, AIR, .14)
    for dx, dy, r in ((3, 0, 3.4), (-3.2, .4, 3.2), (.4, -2.6, 4)):
        ball(c, 22.5 + dx, 24 + dy, r * 1.1, r, crown, .3, gain=1.35)
    for y in range(23, H):                                            # the path: a lit far bank, a shaded near one, two ruts
        mid, half = table(WAY, y), table(WIDE, y)
        for x in range(round(mid - half) - 1, round(mid + half) + 2):
            k = (x - mid) / max(.5, half)
            if abs(k) > 1:
                if y > 30:
                    c.put(x, y, GRASS[1] if k < 0 else GRASS[3])
                continue
            u, v = spot(x, y, MEADOW)
            rut = min(abs(k + .42), abs(k - .42)) < .13 and y > 30
            value = .78 - .2 * k - (.34 if rut else 0) - (.3 if k > .8 else 0) + (noise(u / 5, v / 5, 4) - .5) * .5
            c.put(x, y, tone(haze(PATH, AIR, max(0, .5 - (y - 26) * .06)), value, x, y, .3))
    posts = ((94, 41, 19), (85.5, 35.6, 12.4), (80, 32.2, 8.6), (76.4, 30, 6))                       # the fence, off along the path
    for (x0, y0, h0), (x1, y1, h1) in zip(posts, posts[1:]):
        for part in (.82, .46):
            for x in range(round(x1), round(x0) + 1):
                t = (x - x1) / (x0 - x1)
                y, thick = y1 + (y0 - y1) * t - (h1 + (h0 - h1) * t) * part, (h1 + (h0 - h1) * t) / 9
                c.put(x, round(y), blend(WOOD[0], AIR, .3 * (1 - (x - 72) / 24)))
                if thick > .8:
                    c.put(x, round(y) + 1, WOOD[2])
                if thick > 1.7:
                    c.put(x, round(y) + 1, WOOD[1])
                    c.put(x, round(y) + 2, WOOD[2])
    for x, y, h in posts:
        shade(c, x + h * .3, y, h * .35, .6, SHADOW, .5)
        w = max(1, round(h / 5))
        for i in range(w):
            ink = WOOD[0 if i == 0 else 1 if i < w - 1 else 3] if w > 1 else WOOD[1]
            c.box(round(x) + i, round(y - h) + (i > 0 and w > 2), round(x) + i, round(y), ink)
    return c


def prairie(f):
    """The wind comes towards us over the grass in waves, the daisies nod one after the other, the clouds swell, two butterflies
    flutter on the spot."""
    c = _meadow()
    cloud(c, 16, 13, ((-9, 0, 2.6), (8, 0, 3.4), (-3, 1, 4.4), (3, 2, 5)), swing(f))
    cloud(c, 79, 11, ((-10, 0, 2.4), (11, 0, 3), (-5, 1, 3.6), (6, 1, 4.4), (0, 2, 5)), swing(f, 6))
    cloud(c, 72, 19, ((-4, 0, 1.4), (4, 0, 1.6), (0, 0, 2.4)), swing(f, 11))
    grass = {GRASS[i]: GRASS[i - 1] for i in (2, 3)}
    for y in range(29, H):                                            # the wind
        for x in range(W):
            u, v = spot(x, y, MEADOW)
            if abs(x - 48) > 12 and math.sin(v / 7 + u / 34 + 2 * math.pi * f / 16) > .82 and noise(u / 3, v / 3, 9) > .42:
                p = c.px[x, y][:3]
                if p in grass:
                    c.put(x, y, grass[p])
    for i, (x, y) in enumerate(((3, 29), (9, 28), (15, 30), (22, 28), (28, 30), (61, 30), (68, 33), (82, 29), (88, 28), (93, 30), (64, 36), (58, 34), (25, 33))):       # far off, a dot each
        c.put(x, y, PINK if i % 4 == 1 else PETAL)
        c.mix(x, y + 1, SHADOW, .3)
    for i, (x, y, pink) in enumerate(((6, 33, False), (14, 34, True), (21, 32, False), (71, 37, False), (78, 38, True), (66, 41, False), (90, 33, False), (39, 42, False))):
        shade(c, x + 1, y + 3, 1.6, .4, SHADOW, .4)
        daisy(c, x, y, SMALL, 2, lit(f, 3 * i, 8) and 0, pink)
    for i, (x, y, pink) in enumerate(((22, 40, False), (75, 41, False), (82, 38, True))):
        daisy(c, x, y, MIDDLE, 4, lit(f, 5 * i + 2, 8), pink)
    for i, (x, y, stem, pink) in enumerate(((4, 31, 14, False), (91, 36, 10, False), (12, 38, 8, True))):               # and right in front of us
        daisy(c, x, y, BIG, stem, lit(f, 4 * i, 8), pink)
    for x, tall, lean in ((-1, 9, 3), (1, 6, 2), (18, 5, 2), (21, 4, -1), (79, 5, -2), (82, 6, 1), (95, 9, -3), (90, 5, 2)):          # blades across the bottom edge
        for j in range(tall):
            c.put(round(x + lean * (j / tall) ** 2) + (j > tall - 3 and lit(f, x, 8)), H - 1 - j, LEAF[3 if j < 2 else 2 if j < tall - 2 else 1])
    for x, y, phase, wing, shaded in ((11, 18, 0, WING, WING_SHADE), (69, 25, 7, WING_PINK, WING_PINK_SHADE)):
        up = y + round(1.6 * swing(f, phase))
        c.stamp(["aa...aa", "aaaiaaa", ".aaiaa.", ".bbibb.", ".b...b."] if (f + phase) % 4 < 2 else [".a...a.", ".aa.aa.", ".aaiaa.", "..bib..", "..b.b.."],
                x - 3, up - 2, {"a": wing, "b": shaded, "i": INK})
    return c


# ---- Lavande: rows running to a low sun, a farmhouse and its cypresses, stalks against us ---------

EVENING = [(255, 238, 190), (255, 220, 168), (250, 198, 178), (222, 178, 204), (178, 162, 216), (136, 142, 208)]       # horizon to top
EVENING_AIR = (242, 200, 196)
LOW_SUN, LOW_GLOW = [(255, 254, 232), (255, 246, 196), (255, 222, 140)], (255, 240, 192)
SPIKE = [(240, 208, 255), (202, 156, 246), (156, 108, 220), (112, 72, 182), (74, 46, 136), (46, 32, 96)]
STALK = [(176, 206, 140), (116, 164, 116), (72, 122, 104), (44, 82, 88)]
SOIL = [(246, 206, 164), (218, 164, 136), (170, 118, 120), (118, 80, 104)]
WALL = [(255, 238, 206), (240, 208, 172), (196, 156, 150), (146, 112, 132)]
TILES = [(248, 164, 122), (214, 116, 96), (158, 78, 88)]
CYPRESS = [(150, 178, 120), (84, 130, 104), (50, 92, 92), (32, 62, 76), (24, 42, 62)]
DUSK = (58, 36, 92)
ROWS, VANISH = 21, 43                                                 # the horizon's row, the column every furrow runs to
SPACE = 16                                                            # between two rows of lavender, in cells of the bottom row


def hedge(x, y):
    """Where (x, y) is in its row of lavender: -1 to 1 across it, beyond that on the path; which row; how far away."""
    u, v = spot(x, y, ROWS, VANISH)
    at = (u - 6) / SPACE                                              # a path runs under the Plynling
    return (at - math.floor(at) - .5) * 3.1, math.floor(at), u, v


@still
def _lavender():
    c = Canvas()
    sky(c, EVENING, 22)
    for x, y, n in ((44, 5, 16), (60, 9, 11), (30, 11, 9), (4, 2, 12), (82, 4, 12)):          # long thin clouds
        c.box(x, y, x + n, y, blend(EVENING[2], EVENING[1], .5))
        c.box(x + 2, y + 1, x + n - 3, y + 1, EVENING[3])
    return c


def _hills(c):
    hills = [(156, 134, 196), (128, 108, 180), (102, 84, 158), (80, 66, 136)]
    for x, y, r, wide, air in ((56, 34, 17, 2.4, .62), (14, 32, 14, 2.2, .46), (90, 34, 17.4, 1.7, .36)):
        ball(c, x, y, r * wide, r, haze(hills, EVENING_AIR, air), 0, gain=1.5, y1=ROWS + 3)


def _farm(c):
    """The farmhouse and its cypresses, on their strip of garden."""
    for x in range(56, W):                                            # the garden they stand on, running out into the field
        depth = 2.6 * min(1, (x - 56) / 14) * (.6 + .8 * noise(x / 3, 1, 4))
        for y in range(22, 23 + round(depth)):
            c.put(x, y, tone(haze(CYPRESS, EVENING_AIR, .42), .78 - .16 * (y - 22) + (noise(x / 2.4, y, 4) - .5) * .5))
    for x, h, w in ((67.6, 8, 1.3), (71.4, 12, 1.7)):
        cypress(c, x, 23, h, w, .3)
    shade(c, 87, 23.4, 9, .8, DUSK, .5)
    c.box(75, 17, 82, 23, WALL[1])                                     # the house, one wall in the light,
    c.box(83, 17, 87, 23, WALL[2])
    c.box(75, 17, 75, 23, WALL[0])
    for y, a, b in ((13, 77, 84), (14, 76, 86), (15, 75, 87), (16, 74, 88)):          # its tiles,
        for x in range(a, b + 1):
            c.put(x, y, TILES[0 if y == 13 else 2 if x > 82 + (y - 13) * .3 else 1])
    c.box(81, 11, 82, 13, WALL[1])
    c.box(82, 11, 82, 13, WALL[2])
    for x, y in ((77, 19), (80, 19)):                                  # blue shutters, a door
        c.box(x, y, x, y + 1, DUSK)
        c.put(x + 1, y, (120, 150, 206))
        c.put(x + 1, y + 1, (96, 122, 184))
    c.box(85, 20, 85, 23, DUSK)
    c.put(79, 23, TILES[2])
    c.box(78, 21, 78, 23, (120, 92, 126))
    cypress(c, 91.4, 24, 18, 2.4, .14)


def cypress(c, x, base, h, w, air):
    ramp = haze(CYPRESS, EVENING_AIR, air)
    shade(c, x + w * 2, base, w * 2.4, .5, DUSK, .4)
    for y in range(base - h, base + 1):
        t = (y - base + h) / h
        half = w * min(1, t * 1.7 + .05) ** .8 * (1 - max(0, t - .8) * 1.6)
        for u in range(round(x - half), round(x + half) + 1):
            c.put(u, y, tone(ramp, .6 - .5 * (u - x) / max(.8, half) + (noise(u / 1.2, y / 2, 5) - .5) * .5))


def stalk(c, x, base, h, lean, sway, size=2):
    """A stalk of lavender close up: a thin stem, whorls of flowers, narrower to the tip."""
    at = lambda j: x + (lean + sway) * (j / h) ** 1.8
    flower = round(h * .52)
    for j in range(h):
        px, y = round(at(j)), base - j
        if j < h - flower:
            c.put(px, y, STALK[1 if j > 3 else 2])
            if j == round(h * .22):
                for k in range(1, 5):
                    c.put(px - k, y - k, STALK[0 if k > 2 else 1])
                    c.put(px + k, y - k + 1, STALK[2])
            continue
        k = j - (h - flower)
        half = size * (1 - .5 * k / flower) - (k % 3 == 2) * .9
        for u in range(-round(half), round(half) + 1):
            c.put(px + u, y, tone(SPIKE, .72 - .3 * u / max(1, half) - (.26 if k % 3 == 0 else 0) + (.18 if k % 3 == 1 and u < 0 else 0)))


def lavande(f):
    """The wind comes towards us through the rows, the stalks against us sway, two bees hover, the sun's glow breathes."""
    c = _lavender()
    sun(c, 24, 14.6, 5.2, LOW_SUN, LOW_GLOW, ((15, .14), (8, .3), (3, .5)), round(swing(f)))
    _hills(c)
    soil, stalks = (haze(r, EVENING_AIR, 0) for r in (SOIL, STALK))
    for y in range(ROWS + 1, H):
        z = far(y, ROWS)
        air = min(.62, .1 * (z - 1))
        for x in range(W):
            t, row, u, v = hedge(x, y)
            slant = math.hypot(1, (x - VANISH) / (y - ROWS))
            clear = max(0, min(1, (SPACE / z / slant - 1.7) / 2.4))       # rows closer than about three cells melt into one field
            late = -.16 * max(0, x - 50) / 46 - .3 * max(0, abs(x - 48) - 26) / 22 * min(1, max(0, y - 25) / 9)      # darker behind the near stalks
            wind = .15 if math.sin(v / 9 + row * 1.3 + 2 * math.pi * f / 16) > .72 and abs(x - 48) > 9 else 0
            if clear > .35 and abs(t) > 1.02 + .3 * (1 - clear):          # the path between two rows
                n = noise(u / 3, v / 4, 3)
                ramp, value = (stalks, .5) if abs(t) < 1.14 else (soil, .72 + (n - .5) * .5 - (.34 if t > -1.3 and t < 0 else 0))
            else:                                                     # a row: round, lit on the side of the sun, in tufts
                tuft = math.sqrt(max(0, 1 - (t / 1.6) ** 2))
                clump = noise(u / 2.1 + row * 9, v / 5, 7) if z < 2.4 else noise(x / 2.4, y / 1.1, 7)
                ramp, value = SPIKE, .42 + clear * (.3 * tuft - .24 - .36 * t) + (clump - .5) * (.3 + .5 * clear) + wind * (.4 + .6 * clear)
            c.put(x, y, tone(haze(ramp, EVENING_AIR, air), value + late))
    _farm(c)
    for x, y in ((52, 41), (43, 43), (55, 37)):                             # pebbles
        c.put(x, y, SOIL[0])
        c.put(x + 1, y, SOIL[2])
    for i, (x, h, lean, size) in enumerate(((13, 13, 2, 2), (83, 14, -2, 2), (5, 22, 3, 2.6), (90, 20, -3, 2.6), (0, 29, 2, 3), (95, 27, -2, 3), (19, 9, 2, 1.4), (77, 8, -2, 1.4))):
        stalk(c, x, H - 1, h, lean, .9 * swing(f, 3 * i), size)
    for x, y, phase in ((17, 24, 0), (66, 26, 7)):                          # bees
        y += round(1.4 * swing(f, phase))
        x += round(swing(f, phase + 3))
        c.stamp([".w.w", "yky.", ".yky"] if (f + phase) % 2 else ["w..w", "yky.", ".yky"], x, y, {"w": (255, 252, 240), "y": (255, 206, 84), "k": (74, 48, 62)})
    return c


# ---- Désert: dunes with a sharp crest, a tall cactus, red buttes in the heat ---------------------

HEAT = [(232, 240, 214), (200, 230, 214), (160, 214, 212), (118, 194, 208), (80, 168, 200), (50, 138, 186)]          # horizon to top
HEAT_AIR, FAR_ROCK = (250, 214, 176), (226, 190, 200)
HIGH_SUN, HIGH_GLOW = [(255, 255, 244), (255, 250, 214), (255, 238, 170)], (255, 250, 210)
SAND = [(255, 232, 164), (252, 204, 124), (236, 166, 96), (204, 122, 82), (156, 86, 80), (106, 58, 76)]
ROCK = [(255, 190, 138), (228, 134, 100), (180, 92, 84), (128, 64, 80), (84, 46, 70)]
CACTUS = [(196, 226, 128), (128, 186, 100), (74, 142, 92), (40, 100, 84), (26, 66, 72)]
SPINE, COOL = (246, 246, 206), (112, 62, 92)
FLOWER = {"a": (255, 170, 190), "b": (236, 88, 136), "h": (255, 232, 130)}
LIZARD = [(144, 224, 196), (64, 172, 160), (34, 110, 120)]
CRESTS = ((54, 23.4, .12, .16, 16, .5, 2), (84, 22.6, .2, .3, 16, .34, 8), (21, 18.6, .34, .4, 16, .2, 5), (68, 28, .13, .3, 18, .14, 11), (-4, 26, .1, .3, 22, .06, 13))      # peak, slopes to its left and right, how its crest runs, haze, seed


def dune(c, px, py, left, right, run, air, seed):
    """A dune: its crest comes down towards us in a curve, the side of the sun bright and rippled, the other in shade."""
    ramp = haze(SAND, HEAT_AIR, air)
    for x in range(W):
        d = x - px
        top = py + (abs(d) * (left if d < 0 else right)) ** 1.12 * (1 if abs(d) < 60 else 2)
        for y in range(round(top), H):
            down = y - py
            edge = px + run * math.sin(min(1.4, down / 15)) * .5 + 1.6 * math.sin(down / 3.4 + seed)
            if x < edge:
                ripple = math.sin(down * 1.5 + (x - px) / 6 + 1.4 * noise(x / 6, y / 4, seed)) > .55
                value = .95 - .012 * (edge - x) - (.13 if ripple and air < .4 else 0) - .006 * down
            else:
                value = .3 + .006 * (x - edge) + .006 * down
            c.put(x, y, tone(ramp, value))


def butte(c, x0, x1, top, base, air, seed):
    """A red butte: a flat top, a cliff in bands and gullies, scree spreading at its foot."""
    ramp = haze(ROCK, FAR_ROCK, air)
    for y in range(top, base + 1):
        k = (y - top) / (base - top)
        spread = max(0, k - .45) * 9 + (noise(y / 2, 1, seed) > .6)
        for x in range(round(x0 - spread), round(x1 + spread) + 1):
            u = (x - x0 + spread) / (x1 - x0 + 2 * spread)
            gully = noise((x - spread * (u - .5) * 2) / 1.7, y / 9, seed)
            c.put(x, y, tone(ramp, (.8 if u < .5 else .42) - .1 * u + (gully - .5) * .6 - (.22 if (y - top) % 4 == 2 and k < .55 else 0) + (.2 if y == top else 0)))


def saguaro(c, x, base, h, w, arms, air=0.0):
    """A cactus: a ribbed column with a round top, its arms (side, how high it leaves, how long, how tall) bent upwards."""
    ramp = haze(CACTUS, HEAT_AIR, air)

    def column(cx, y0, y1, half, foot=False):
        for y in range(round(y0), round(y1) + 1):
            wide = half
            if y < y0 + half:
                wide = min(half, half * math.sqrt(max(0, 1 - ((y0 + half - y) / half) ** 2)) + .3)
            elif foot and y > y1 - half:
                wide = min(half, half * math.sqrt(max(0, 1 - ((y - y1 + half) / half) ** 2)) + .3)
            for u in range(round(cx - wide), round(cx + wide) + 1):
                k = (u - cx) / max(.6, half)
                groove = half > 1.6 and (u - round(cx)) % 2 == 1
                c.put(u, y, tone(ramp, .84 - .5 * abs(k + .3) - (.24 if groove else 0)))
                if half > 1.6 and not groove and (y + u // 2 * 2) % 4 == 0 and abs(k) < .8:
                    c.mix(u, y, blend(SPINE, HEAT_AIR, air), .75 if k < .3 else .45)

    for side, up, out, tall in arms:
        y, half = base - up, w * .36
        for u in range(0, round(out + w / 2) + 1):
            for v in range(-round(half), round(half) + 1):
                c.put(round(x + side * u), round(y) + v, tone(ramp, .62 - .3 * v / max(1, half) - (.2 if side > 0 else 0)))
        column(x + side * (out + w / 2), y - tall, y + half, half, True)
    column(x, base - h, base, w / 2)


@still
def _sands():
    c = Canvas()
    sky(c, HEAT, 23)
    sun(c, 15, 8, 5.2, HIGH_SUN, HIGH_GLOW, ((3, .5),), 0)
    butte(c, 66, 77, 13, 24, .42, 3)
    butte(c, 90, 99, 20, 24, .4, 6)
    butte(c, 41, 48, 17, 24, .6, 9)
    butte(c, 30, 33, 16, 24, .54, 12)
    for crest in CRESTS:
        dune(c, *crest)
    ground(c, lambda x: 32.4 + 1.5 * math.sin(x / 13 + 2.2), SAND, HEAT_AIR, 22, patch=15, rough=.7, seed=6,
           light=lambda x, y: .2 - .1 * max(0, x - 60) / 36 + (.16 if y < 33.4 + 1.5 * math.sin(x / 13 + 2.2) else 0))
    for y in range(33, H):                                            # ripples, farther apart near us
        for x in range(W):
            u, v = spot(x, y, 22)
            wave = math.sin(v / 1.9 + 1.5 * math.sin(u / 11) + 2 * noise(u / 9, v / 9, 4))
            if wave > .8 and noise(u / 6, v / 5, 15) > (.62 if abs(x - 48) < 14 else .36):
                c.put(x, y, SAND[3 if x > 62 else 2])
    return c


def desert(f):
    """The air trembles over the far sand, sand smokes off the crests, the sun's glow breathes, a buzzard hangs in the sky, a
    lizard flicks its tail."""
    c = _sands()
    glow = round(swing(f))
    for y in range(0, 24):
        for x in range(0, 38):
            d = math.hypot(x - 15, y - 8)
            if 5.4 < d < 16 + glow:
                c.mix(x, y, HIGH_GLOW, .3 if d < 9 + glow * .6 else .13)
    for y in range(21, 26):                                           # heat: the far rows waver, one cell at most
        shift = round(.8 * swing(f, 5 * y))
        if shift:
            row = [c.px[x, y] for x in range(W)]
            for x in range(1, W - 1):
                c.px[x, y] = row[x + shift]
    for i, (x, y) in enumerate(((21, 18), (24, 19), (18, 19), (27, 20), (84, 22), (87, 23), (68, 27), (71, 28), (65, 28), (30, 22))):          # sand off the crests
        u = along(f, 5 * i)
        for k in range(3):
            c.mix(x + round(2.6 * u) + k, y - round(2.4 * u) - (k == 1), SAND[0], .75 * (1 - u) * (1 - k * .25))
    saguaro(c, 35, 27, 4, 1, (), .4)                                   # cacti: far, halfway, close
    shade(c, 28.5, 32, 4, .4, COOL, .35)
    saguaro(c, 26, 32, 7, 2, ((1, 3, 1, 2),), .3)
    for i in range(26):                                               # the long shadow of the close one
        for k in range(3):
            c.mix(80 + i, 42 - k - round(i * .14), COOL, .55)
    saguaro(c, 82, 42, 37, 7, ((-1, 13, 5.6, 9), (1, 18, 5.4, 9)))
    for x in range(72, 95):                                           # sand heaped round its foot
        for y in range(round(41.6 - 2.6 * math.sqrt(max(0, 1 - ((x - 83) / 11) ** 2)) + (noise(x / 2, 1, 3) - .5) * 1.4), H):
            c.put(x, y, tone(SAND, .98 - .034 * (x - 72) - .05 * (y - 39)))
    c.stamp([".a.a.", "abhba", ".bab."], 80, 3, FLOWER)
    c.stamp(["a.a", "bhb"], 71, 18, FLOWER)
    shade(c, 14, 41.6, 13, 1.6, COOL, .5, 1)                               # a rock, its lizard, a small round cactus
    for x, y, rx, ry in ((3, 39, 9, 7), (12, 41, 6, 4)):
        for v in range(math.floor(y - ry), H):
            for u in range(math.floor(x - rx), math.ceil(x + rx) + 1):
                a, b = (u - x) / rx, (v - y) / ry
                if a * a + b * b * (b < 0) + (noise(u / 2, v / 2, 7) - .5) * .3 <= 1:
                    facet = noise((u + v) / 3.4, (u - v) / 5, 21)
                    c.put(u, v, tone(ROCK, .56 - .3 * a - .34 * b + (facet - .5) * .7))
    ball(c, 21, 40.4, 3.4, 3, CACTUS, 0, y1=42, gain=1.2)
    for x in (19, 21, 23):
        for y in range(38, 43):
            c.mix(x, y, CACTUS[4], .35)
    c.stamp(["a.a", "bhb"], 20, 36, FLOWER)
    flick = lit(f, 0, 3) or lit(f, 6, 3)                               # the lizard, basking
    c.stamp([".........bb..", "t......bbbkb.", "t...aaabbbbbb", ".tbbbabbbCC..", "..bbCCbb.c...", "...c...c....."] if flick else
            [".........bb..", ".......bbbkb.", "....aaabbbbbb", ".tbbbabbbCC..", "t.bbCCbb.c...", ".t.c...c....."], 1, 28,
            {"a": LIZARD[0], "b": LIZARD[1], "t": LIZARD[1], "C": SPINE, "c": LIZARD[2], "k": (30, 36, 52)})
    c.stamp(["a.......a", "aaa...aaa", "..aabaa..", "...bbb...", "....b...."] if lit(f, 3, 9) else ["..aabaa..", ".aabbbaa.", "aa..b..aa"], 33, 3 + round(.8 * swing(f)), {"a": (112, 74, 88), "b": (76, 48, 70)})
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"prairie": (), "lavande": tuple(LOW_SUN), "desert": tuple(HIGH_SUN)}
PLACES = {"prairie": prairie, "lavande": lavande, "desert": desert}
