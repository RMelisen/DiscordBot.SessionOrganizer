"""Open country: the flowered meadow."""
import math

from places.depth import ball, blend, ground, haze, noise, shade, spot, table, tone
from places.kit import H, W, Canvas, lit, still, swing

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


PLACES = {"prairie": prairie}
