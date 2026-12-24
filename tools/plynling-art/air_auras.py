"""The auras that fill the place on a card, by key: each a function of the canvas and the frame, drawn once for every
place and every shape. What they must respect, their light and their checks: air.py. Their smaller sisters, round the
body everywhere else, are in auras.py and lend their colours."""
import math
import random
from functools import lru_cache

from auras import (BLINK, BOLT, BOLT_CORE, CONFETTI, DROP_L, EMBER, FLY_HEAD, FLY_WING, GLOW, GLOW_CORE, GLOW_HALO, HEART, HEART_BIG, HEART_D, HEART_L,
                   KOI_ORANGE, KOI_ORANGE_D, KOI_ORANGE_L, KOI_RED, KOI_WHITE, LEAF_INKS, PETAL, PETAL_D, PETAL_L, SHOOT, SHOOT_CORE,
                   SHOOT_TRAIL, SNOW, SNOW_ARM, STAR, STAR_CORE, STAR_DIM, STEM, WANDER)
from PIL import Image

from places.depth import noise
from places.kit import FRAMES, H, W

# ---- what an aura is drawn on ----------------------------------------------------------------

class Air:
    """The place's cells, all empty. Drawing outside is ignored; a colour goes over what is there."""

    def __init__(self):
        self.im = Image.new("RGBA", (W, H))
        self.px = self.im.load()

    def put(self, x, y, colour, alpha=255):
        if not (0 <= x < W and 0 <= y < H):
            return
        under, a = self.px[x, y], alpha / 255
        whole = a + under[3] / 255 * (1 - a)
        if whole > 0:
            self.px[x, y] = tuple(round((c * a + u * under[3] / 255 * (1 - a)) / whole) for c, u in zip(colour, under)) + (round(255 * whole),)

    def stamp(self, rows, x, y, inks, alpha=255):
        """A small drawing as text rows, « . » empty; an ink may carry its own alpha."""
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch != ".":
                    ink = inks[ch]
                    self.put(x + i, y + j, ink[:3], (ink[3] if len(ink) > 3 else 255) * alpha // 255)


# ---- how things move ----------------------------------------------------------------------

EDGE = 6                              # how far over the top and under the bottom a falling thing still travels


def falling(rng, x0, x1, columns, copies, sway=0.0, rise=False, start=None):
    """Columns of things falling (or rising) one behind the other: (x, y at frame f, 0-1 of the way down, the column).

    In one loop each takes the place of the next, so it closes at any speed: more copies, slower and
    denser. Everything else about it (its turn, its drift) must follow from how far down it is. `start` (0-1)
    says where the first is on frame 0, for columns side by side to be told apart."""
    assert sway <= 2, "nothing crosses the picture sideways"
    paths = []
    for i in range(columns):
        x = x0 + (i + rng.random()) * (x1 - x0) / columns
        first, turn, flutter = rng.random(), rng.random(), rng.uniform(.5, 1)

        def at(f, x=x, start=first if start is None else start, turn=turn, flutter=flutter):
            for j in range(copies):
                u = ((f / FRAMES + start + j) / copies) % 1
                wave = 2 * math.pi * (u * 2 + turn)
                down = u * (H + 2 * EDGE) - EDGE + sway * .8 * math.sin(2 * wave)
                yield round(x + sway * flutter * math.sin(wave)), round(H - down if rise else down), math.cos(wave)
        paths.append(at)
    return paths


# ---- the first four ----------------------------------------------------------------------

RIM_LIGHT, RIM, RIM_DARK, RIM_PINK = (226, 246, 255), (150, 206, 250), (92, 144, 216), (232, 168, 226)


def bubble(a, x, y, r, strength=255):
    """A soap bubble round (x, y): light where the sky catches it, blue then pink on the far side, nearly nothing inside."""
    if r == 1:
        a.stamp([".l.", "lwb", ".b."], x - 1, y - 1, {"l": RIM_LIGHT, "w": (214, 240, 255, 60), "b": RIM}, strength)
        return
    for j in range(-r, r + 1):
        for i in range(-r, r + 1):
            d = math.hypot(i, j)
            if d >= r + .5:
                continue
            if d < r - .5:
                a.put(x + i, y + j, (214, 240, 255), 44 * strength // 255)
                continue
            side = (i + j) / (r * 1.42)                                      # -1 towards the light, 1 away from it
            a.put(x + i, y + j, RIM_LIGHT if side < -.45 else RIM if side < .2 or r == 2 and side < .7 else RIM_PINK if side > (.95 if r < 4 else .8) else RIM_DARK, strength)
    a.put(x - r // 2, y - r // 2, (255, 255, 255), strength)
    if r > 2:
        a.put(x - r // 2 + 1, y - r // 2, (255, 255, 255), strength)
        a.put(x - r // 2, y - r // 2 + 1, (255, 255, 255), strength)
        a.put(x + r // 2, y + r // 2, RIM_LIGHT, 170 * strength // 255)


def shade(a, x, y, half, alpha=70):
    """What a thing lying on the ground keeps in the dark under it."""
    for i in range(-half, half + 1):
        a.put(x + i, y, (24, 34, 62), alpha if abs(i) < half else alpha // 2)


def bulles(a, f):
    """Small ones far off, bigger ones nearer; a few have settled at its feet, and one swells until it bursts."""
    rng = random.Random("bulles")
    for x, y, r in ((33, 40, 3), (28, 42, 1), (38, 42, 1), (68, 42, 1)):
        shade(a, x, y + r + 1, r)
        bubble(a, x, y, r)
    f %= FRAMES
    if f < 14:
        r = 1 + (f > 2) + (f > 6)
        shade(a, 63, 43, r)
        bubble(a, 63, 42 - r, r)
    else:
        for i, j in ((-3, -1), (3, -1), (-2, -3), (2, -3), (0, -4)) if f == 14 else ((-4, -1), (4, -1), (0, -5)):
            a.put(63 + i, 40 + j, RIM_LIGHT, 220 if f == 14 else 130)
    for path in falling(rng, 0, 96, 11, 4, .8, rise=True):
        for x, y, _ in path(f):
            a.put(x, y, RIM_LIGHT, 170)
    for path in falling(rng, 2, 94, 8, 3, 1, rise=True):
        for x, y, _ in path(f):
            bubble(a, x, y, 1, 230)
    for path in falling(rng, 6, 90, 5, 2, 1.2, rise=True):
        for x, y, _ in path(f):
            bubble(a, x, y, 2)
    for x0, x1, r in ((4, 5, 4), (12, 14, 3), (82, 84, 3), (91, 92, 4)):
        for path in falling(rng, x0, x1, 1, 1 if r == 4 else 2, 1, rise=True):
            for x, y, _ in path(f):
                bubble(a, x, y, r)


PETALS = {"l": PETAL_L, "p": PETAL, "d": PETAL_D}
# A petal as it turns: one side, flat, the other side.
TURNING = {2: (["lp.", ".pd"], ["lpd"], [".pl", "dp."]), 3: (["ll...", "lppd.", ".pppd", "...dd"], [".lpp.", "lpppd", ".ddd."], ["...ll", ".dppl", "dppp.", "dd..."])}


def turned(way):
    """Which side of it shows, from the cosine of its swing."""
    return 0 if way > .4 else 2 if way < -.4 else 1


def petales(a, f):
    """Petals at three depths, turning as they drift down to the carpet at its feet."""
    rng = random.Random("petales")
    lying = set()
    while len(lying) < 30:
        x, y = round(rng.gauss(48, 9.5)), rng.randrange(37, 44)
        if 29 <= x <= 65 and not any(abs(x - u) < 4 and y == v or abs(x - u) < 2 and abs(y - v) < 2 for u, v in lying):
            lying.add((x, y))
    for x, y in sorted(lying, key=lambda p: p[1]):
        a.stamp(rng.choice((["lp"], ["pd"], ["lpd"], ["lp"])), x, y, PETALS)
    for path in falling(rng, 0, 96, 10, 4, 1.4):
        for x, y, way in path(f):
            a.put(x, y, PETAL_L if way > 0 else PETAL, 200)
    for path in falling(rng, 1, 95, 7, 3, 1.8):
        for x, y, way in path(f):
            a.stamp(TURNING[2][turned(way)], x - 1, y, PETALS)
    for x0, x1 in ((2, 4), (10, 12), (83, 85), (90, 92)):
        for path in falling(rng, x0, x1, 1, 2, 2):
            for x, y, way in path(f):
                a.stamp(TURNING[3][turned(way)], x - 2, y - 1, PETALS)


def lucioles(a, f):
    """Night falls. Far ones are sparks; each near one lights the leaves and the ground round it while it glows."""
    rng = random.Random("lucioles")
    flies = [(rng.randrange(96), rng.randrange(5, 32), i * 7 % FRAMES, 1) for i in range(24)]             # their phases spread, or the picture would pulse
    flies += [(round((i + rng.random()) * 96 / 12), rng.randrange(7, 38), (i * 5 + 2) % FRAMES, 2) for i in range(12)]
    flies += [(6, 31, 0, 3), (12, 11, 8, 3), (31, 39, 3, 3), (65, 38, 11, 3), (89, 13, 5, 3), (83, 33, 13, 3)]
    for x, y, phase, size in flies:
        t = (f + phase) % FRAMES
        glow, (dx, dy) = BLINK[t], WANDER[t]
        if size == 1:
            a.put(x, y, GLOW, 75 * glow)
            continue
        x, y = x + dx, y + dy
        reach = {2: 3.2, 3: 6.2}[size]
        if glow > 1:
            for j in range(-7, 8):
                for i in range(-9, 10):
                    d = math.hypot(i / 1.3, j) / reach
                    if d <= 1:
                        a.put(x + i, y + j, GLOW_HALO, (92 if d < .4 else 58 if d < .7 else 28) * glow // 3)
        if glow == 0:
            a.put(x, y, EMBER, 190)
            continue
        for i, j in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            a.put(x + i, y + j, GLOW, (255 if size == 3 else 120) * glow // 3)
        a.put(x, y, GLOW_CORE)
        if size == 3 and glow == 3:
            for i, j in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
                a.put(x + i, y + j, GLOW, 120)
            for i, j in ((2, 0), (-2, 0), (0, 2), (0, -2)):
                a.put(x + i, y + j, GLOW_CORE, 150)


POOL, POOL_EDGE, POOL_SHINE, RAIN = (138, 176, 224), (74, 104, 162), (226, 240, 252), (184, 216, 252)
# Puddles at its feet, as (row, first column, last column) top to bottom, then where drops hit them.
PUDDLES = ((((39, 32, 37), (40, 29, 41), (41, 28, 42), (42, 31, 39)), ((33, 41, 0), (38, 40, 8))),
           (((39, 59, 63), (40, 56, 66), (41, 55, 68), (42, 58, 65)), ((64, 41, 4), (59, 40, 12))),
           (((42, 43, 52), (43, 42, 54)), ((48, 43, 10),)))


def puddle(a, rows, hits, f):
    """Flat water: a dark lip at the back, the sky in it, a ring that widens from each drop."""
    wet = {(x, y) for y, x0, x1 in rows for x in range(x0, x1 + 1)}
    for x, y in sorted(wet):
        back = (x, y - 1) not in wet
        a.put(x, y, POOL_EDGE if back else POOL, 200 if back else 225)
    y, x0, x1 = rows[-1]
    for x in range(x0 + 2, x1 - 3):
        a.put(x, y, POOL_SHINE, 120)
    for cx, cy, phase in hits:
        t = (f + phase) % FRAMES
        if t < 7:
            for x, y in {(cx + s * (t + 1), cy) for s in (-1, 1)} | {(cx + i, cy + j) for j in (-1, 1) for i in range(1 - t, t) if t > 1}:
                if (x, y) in wet:
                    a.put(x, y, POOL_SHINE, 255 - 28 * t)


def averse(a, f):
    """Grey light, no clouds: fine rain far off, long drops near, splashes where they land and rings in the puddles."""
    rng = random.Random("averse")
    for rows, hits in PUDDLES:
        puddle(a, rows, hits, f)
    drops = [(round((i + rng.random()) * 96 / 44), rng.randrange(25, 33), 8, 2, 150) for i in range(44)]          # column, foot, period, length, strength
    drops += [(round((i + rng.random()) * 96 / 34), rng.randrange(33, 42), 8, 3, 225) for i in range(34)]
    drops += [(x, 49, 8, 6, 255) for x in (1, 5, 9, 13, 82, 86, 90, 94)] + [(x, 49, 8, 5, 230) for x in (3, 11, 84, 92)]
    for x, land, period, size, strength in drops:
        t, fall = (f + rng.randrange(period)) % period, 6
        if t < fall:
            y = round((t + rng.random()) * (land + 3) / fall) - 2
            for j in range(size + 1):
                if y - j < land:
                    a.put(x, y - j, DROP_L if j == 0 and size > 2 else RAIN, round(strength * (1 - .55 * j / size)))
        else:
            rng.random()
            if land < H and size > 2:
                near = t == fall
                for i in (-1, 1) if near else (-2, 2):
                    a.put(x + i, land - near, DROP_L, 230 if near else 130)
                if near:
                    a.put(x, land, DROP_L, 190)


# ---- the nine others ----------------------------------------------------------------------

# How big a star is over the loop, and how a bigger one is made: the arm's cells from the heart outwards.
TWINKLE = [0, 1, 2, 3, 3, 3, 2, 1, 0, 0, 0, 0, 0, 0, 0, 0]
GOLD_TIP = (255, 190, 92)


def star(a, x, y, arm, strength=255):
    """A four-pointed star, white at heart, gold then amber out along its arms, its lower right in the shade."""
    for i in range(1, arm + 1):
        fade = 1 if i < arm or arm < 3 else .6
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            far = i > arm / 2
            a.put(x + dx * i, y + dy * i, GOLD_TIP if far and dx + dy > 0 else STAR if far or arm < 3 else STAR_CORE, round(strength * fade))
    if arm > 2:
        for dx, dy in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
            a.put(x + dx, y + dy, GOLD_TIP if dx + dy > 0 else STAR, strength)
    a.put(x, y, STAR_CORE, strength)


def scintillements(a, f):
    """Stars twinkling at three depths, and glints on the ground round its feet."""
    rng = random.Random("scintillements")
    for i in range(34):
        x, y, t = round((i + rng.random()) * 96 / 34), rng.randrange(1, 34), TWINKLE[(f + i * 7) % FRAMES]
        if t:
            a.put(x, y, STAR_DIM, 80 * t)
    for i in range(14):
        x, y, t = round((i + rng.random()) * 96 / 14), rng.randrange(3, 32), TWINKLE[(f + i * 5 + 3) % FRAMES]
        if t:
            star(a, x, y, t - 1, 235)
    for i, (x, y) in enumerate(((30, 39), (35, 42), (40, 43), (57, 43), (61, 40), (66, 42))):
        t = TWINKLE[(f + i * 11) % FRAMES]
        if t:
            star(a, x, y, t - 1, 240)
            for dx in range(-t - 1, t + 2):
                a.put(x + dx, y + 1, STAR, 70)
    for x, y, phase in ((6, 9, 0), (12, 27, 9), (3, 36, 4), (84, 6, 12), (91, 20, 6), (83, 33, 2)):
        t = TWINKLE[(f + phase) % FRAMES]
        if t:
            star(a, x, y, 2 * t - 1 if t < 3 else 4)


# A flake close to us, upright then turned.
FLAKE = ["...w...", ".c.w.c.", "..cwc..", "wwwwwww", "..cwc..", ".c.w.c.", "...w..."]
FLAKE_TURNED = [".w...w.", "wcc.ccw", ".cw.wc.", "...w...", ".cw.wc.", "wcc.ccw", ".w...w."]
SNOW_SOFT, SNOW_BLUE = (226, 238, 255), (170, 202, 244)


@lru_cache(maxsize=None)
def dusting():
    """Snow settling: thin uneven patches with the ground showing through, closer together round its feet, a mere frost
    towards the sides, where a place keeps its flowers and its rocks."""
    x0, x1, top = 28, 68, 36
    patches = {}
    for y in range(34, H):
        for x in range(W):
            near = max(0, 1 - ((x - 48) / 23) ** 2 - ((y - 42) / 5.8) ** 2)
            much = .21 + .28 * (y - 34) / (H - 35) + .2 * near                     # how much of the ground is covered here
            bump = .75 * noise(x / 3, y / .85, 3) + .25 * noise(x / 1.3, y / .7, 11)
            if bump < much:
                patches[x, y] = bump / much, near
    cells = {}
    for (x, y), (bump, near) in patches.items():                              # white where the light falls, blue under the lip of a patch
        ink = SNOW if (x, y - 1) not in patches or bump < .45 else SNOW_BLUE if y < H - 1 and (x, y + 1) not in patches else SNOW_SOFT
        middle = x0 <= x <= x1 and y >= top and near > 0
        cells[x, y] = ink, round(127 + 118 * min(1, 1.9 * near)) if middle else round(max(30, 118 - 2.6 * max(0, abs(x - 48) - 16)) * (.55 + .45 * (y - 33) / (H - 34)))
    return cells


def flocons(a, f):
    """Snow at three depths in a colder light, settling on the ground round its feet."""
    rng = random.Random("flocons")
    for (x, y), (ink, alpha) in dusting().items():
        a.put(x, y, ink, alpha)
    for i, (x, y) in enumerate(((31, 41), (37, 39), (40, 42), (56, 42), (60, 40), (65, 41))):         # it glitters
        if (f + i * 5) % FRAMES < 3:
            a.put(x, y, SNOW)
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if (f + i * 5) % FRAMES == 1 else ():
                a.put(x + dx, y + dy, SNOW, 190)
    for path in falling(rng, 0, 96, 15, 4, 1):
        for x, y, _ in path(f):
            a.put(x, y, SNOW, 190)
    for path in falling(rng, 0, 96, 9, 3, 1.6):
        for x, y, way in path(f):
            a.put(x, y, SNOW)
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if way > 0 else ((1, 1), (-1, -1), (1, -1), (-1, 1)):
                a.put(x + dx, y + dy, SNOW_ARM, 190)
    for x0, x1, start in ((3, 4, 0), (11, 13, .5), (83, 85, .25), (91, 92, .75)):
        for path in falling(rng, x0, x1, 1, 2, 1.6, start=start):
            for x, y, way in path(f):
                a.stamp(FLAKE if way > 0 else FLAKE_TURNED, x - 3, y - 3, {"w": SNOW, "c": SNOW_ARM})


# A leaf as it tumbles, near and far: leaning, edge-on, leaning back.
LEAVES = {2: ([".ol", "odo", "s.."], ["sodo"], ["lo.", "odo", "..s"]),
          3: (["...ool", ".oolod", "oolodd", "olodd.", "sddd..", "s....."], ["..oool.", "sodddoo"], ["loo...", "doloo.", "ddoloo", ".ddolo", "..ddds", ".....s"])}
# The heap at its feet: the middle of each leaf, and which way it lies.
HEAPED = ((34, 38, 1), (31, 39, 0), (36, 39, 2), (62, 39, 0), (33, 40, 2), (38, 41, 0), (30, 41, 0), (59, 41, 2), (65, 41, 0), (35, 42, 0), (41, 42, 1), (30, 42, 2), (56, 43, 1), (62, 42, 2), (47, 43, 1), (66, 43, 1))


def feuilles(a, f):
    """Leaves tumbling down in a golden light, two small heaps of them at its feet."""
    rng = random.Random("feuilles")
    for i, (x, y, way) in enumerate(HEAPED):
        shape = LEAVES[2][way]
        a.stamp(shape, x - 1, y - len(shape) // 2, {**LEAF_INKS[i % 3], "s": STEM})
    for i, path in enumerate(falling(rng, 0, 96, 9, 4, 1.8)):
        for x, y, way in path(f):
            ink = LEAF_INKS[i % 3]
            a.put(x, y, ink["o"], 220)
            a.put(x + (1 if way > 0 else -1), y, ink["l" if way > 0 else "d"], 220)
    for i, path in enumerate(falling(rng, 2, 94, 7, 2, 2)):
        for x, y, way in path(f):
            a.stamp(LEAVES[2][turned(way)], x - 1, y - 1, {**LEAF_INKS[(i + 1) % 3], "s": STEM})
    for i, (x0, x1) in enumerate(((3, 5), (11, 12), (83, 84), (90, 92))):
        for path in falling(rng, x0, x1, 1, 2, 2, start=(0, .5, .75, .25)[i]):
            for x, y, way in path(f):
                a.stamp(LEAVES[3][turned(way)], x - 3, y - 3, {**LEAF_INKS[i % 3], "s": STEM})


# A fly close to us, wings up then out (r its eyes, k its back, g its green belly, l a gleam, w its wings).
BIG_FLY = (["ww.r.r.ww", "www.k.www", ".wwkkkww.", "...kgk...", "...lgd...", "...ggd...", "....d...."],
           [".........", "...r.r...", "wwwkkkwww", "wwwkkkwww", "..wlgdw..", "...ggd...", "....d...."])
FLY_INKS = {"w": (226, 238, 252, 225), "r": (240, 76, 66), "k": (122, 118, 142), "g": (104, 200, 104), "l": (190, 240, 150), "d": (48, 122, 96), "b": (96, 88, 104)}


def mouches(a, f):
    """Flies near and far, buzzing in tight loops."""
    rng = random.Random("mouches")
    for i in range(16):                                                       # far: a speck and its shimmer
        cx, cy, phase, turn = round((i + rng.random()) * 96 / 16), rng.randrange(6, 34), rng.random(), rng.choice((-1, 1))
        t = 2 * math.pi * (turn * f / FRAMES + phase)
        x, y = cx + round(1.8 * math.cos(t)), cy + round(1.5 * math.sin(2 * t))
        a.put(x, y, FLY_HEAD)
        a.put(x + (1 if (f + i) % 2 else -1), y - 1, FLY_WING, 230)
    for cx, cy, phase in ((21, 14, 0), (26, 31, 5), (71, 12, 9), (75, 30, 3), (17, 24, 12)):
        t = 2 * math.pi * (f + phase) / FRAMES
        x, y = cx + round(2 * math.cos(2 * t)), cy + round(1.6 * math.sin(3 * t))
        a.stamp(["w...w", ".wkw.", "..g..", "..b.."] if (f + phase) % 2 else [".....", "wwkww", "..g..", "..b.."], x - 2, y - 1, FLY_INKS)
    for cx, cy, phase in ((7, 12, 0), (10, 32, 6), (88, 22, 11)):
        t = 2 * math.pi * (f + phase) / FRAMES
        a.stamp(BIG_FLY[(f + phase) % 2], cx - 4 + round(1.8 * math.cos(t)), cy - 3 + round(1.6 * math.sin(2 * t)), FLY_INKS)


def darker(c, by=.68):
    return tuple(round(v * by) for v in c)


def lighter(c):
    return tuple(round(v + (255 - v) * .45) for v in c)


# A bit of paper close to us: leaning, edge-on, leaning back.
PAPER = (["llc.", "lccc", ".ccd"], ["l", "c", "c", "d"], [".cll", "cccl", "dcc."])


def streamer(a, x, y, length, colour, down=False, turn=0.0):
    """A curled paper ribbon: its face where it comes towards us, its back where it goes away."""
    light = lighter(colour)
    for i in range(length):
        wave = 2 * math.pi * (i / 8 + turn)
        at, front = round(1.5 * math.sin(wave)), math.cos(wave) > -.2
        for w in (0, 1, 2) if front else (0, 1):
            ink = (light if w == 0 else colour) if front else darker(colour)
            a.put(*((x + at + w, y + i) if down else (x + i, y + at + w)), ink)


def confettis(a, f):
    """Paper flipping as it falls, at three depths, two ribbons uncurling at the sides; it lies all over the ground."""
    rng = random.Random("confettis")
    taken = set()
    while len(taken) < 17:
        x, y = round(rng.gauss(48, 11)), rng.randrange(37, 44)
        ribbon = 28 <= x <= 41 and y > 37 or 56 <= x <= 68 and y > 37
        if 28 <= x <= 66 and not ribbon and not any(abs(x - u) < 3 and abs(y - v) < 2 for u, v in taken):
            taken.add((x, y))
    for i, (x, y) in enumerate(sorted(taken, key=lambda p: (p[1], p[0]))):
        c = CONFETTI[(i * 2) % 5]
        a.put(x, y, c)
        a.put(x + 1, y, darker(c) if i % 3 else c)
    streamer(a, 28, 39, 14, (240, 104, 164))
    streamer(a, 57, 39, 12, (76, 190, 224), turn=.45)
    for i, path in enumerate(falling(rng, 0, 96, 13, 4, 1.4)):
        for x, y, way in path(f):
            a.put(x, y, CONFETTI[i % 5] if way > 0 else darker(CONFETTI[i % 5]), 235)
    for i, path in enumerate(falling(rng, 1, 95, 11, 3, 1.8)):
        for x, y, way in path(f):
            c, side = CONFETTI[(i + 2) % 5], turned(way)
            for dx, dy in (((0, 0), (1, 0)), ((0, 0), (0, 1)), ((0, 0), (1, 1)))[side]:
                a.put(x + dx, y + dy, c if (dx, dy) == (0, 0) else darker(c, .8))
    for i, (x0, x1) in enumerate(((2, 3), (12, 13), (81, 82), (92, 93))):
        for path in falling(rng, x0, x1, 1, 2, 1.8, start=(.1, .6, .35, .85)[i]):
            for x, y, way in path(f):
                c = CONFETTI[(i * 2 + 1) % 5]
                a.stamp(PAPER[turned(way)], x - 1, y - 1, {"l": lighter(c), "c": c, "d": darker(c)})
    for x, colour, start in ((7, (250, 196, 72), .2), (87, (186, 120, 236), .7)):
        y = round(((f / FRAMES + start) % 1) * (H + 12)) - 12
        streamer(a, x, y, 11, colour, down=True, turn=y / 24)


VIOLET, BOLT_SHADE = (176, 156, 255), (240, 158, 62)
# Four bolts, left and right in turn: the corners of each from the sky to where it strikes, its forks, and how thick it starts.
BOLTS = ((((11, -1), (6, 8), (10, 10), (4, 19), (9, 21), (5, 35)), (((10, 10), (14, 14), (13, 19)), ((9, 21), (13, 25), (12, 28))), 2.8),
         (((77, -1), (73, 7), (77, 9), (72, 18), (76, 20), (73, 30)), (((77, 9), (80, 12), (79, 17)), ((76, 20), (79, 23), (78, 26))), 3),
         (((19, -1), (22, 7), (18, 9), (23, 18), (19, 20), (22, 30)), (((18, 9), (15, 12), (16, 17)), ((19, 20), (16, 23), (17, 26))), 3.4),
         (((85, -1), (90, 8), (86, 10), (92, 19), (87, 21), (91, 35)), (((86, 10), (82, 14), (83, 19)), ((87, 21), (83, 25), (84, 28))), 2.5))


def line(points):
    """The cells from each corner to the next, row after row."""
    cells = {}
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(n + 1):
            cells[round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n)] = None
    return list(cells)


def strike(a, bolt, t):
    """One bolt at its frame `t` (0-5): it feels its way down, strikes, burns, breaks up. As one goes out the next comes
    down, so the picture's light stays level: a flash would hurt."""
    corners, forks, thick = bolt
    trunk = line(corners)
    foot = trunk[-1]
    if t == 0:
        for i, (x, y) in enumerate(trunk[:len(trunk) * 17 // 20]):
            for dx in range(-2, 4):
                a.put(x + dx, y, VIOLET, 14 if dx not in (-1, 1) else 44)
            a.put(x, y, VIOLET, 235 if i % 7 else 140)
        return
    if t == 5:
        for i, (x, y) in enumerate(trunk):
            if i % 6 < 4:
                a.put(x, y, VIOLET, 235 if i % 6 else 130)
                a.put(x + 1, y, VIOLET, 90)
        return
    full = t in (2, 3)                                                       # before and after, as wide but golden: nearly the same light
    for x, y in trunk:                                                       # the air glows round it
        for dx in range(-3, 6):
            a.put(x + dx, y, VIOLET, 16 if dx not in (-1, 3) else 34)
    for n, fork in enumerate(forks):
        branch = line(fork)
        for i, (x, y) in enumerate(branch):
            a.put(x, y, BOLT if t < 4 and i < len(branch) * .6 else VIOLET, 255 if full else 200)
    for i, (x, y) in enumerate(trunk):
        wide = max(1, round((thick if t > 1 else thick * .8) * (1 - .7 * i / len(trunk))))
        if t == 4 and i % 9 == 8:
            continue                                                         # it breaks up
        for dx in range(wide):
            ink = BOLT_CORE if dx == 0 or full and dx < wide - 1 else BOLT if dx < wide - 1 else BOLT_SHADE
            a.put(x + dx, y, ink if full else BOLT if dx == 0 else BOLT_SHADE)
    x, y = foot                                                              # where it strikes: a glow, and sparks thrown up
    for dx in range(-5, 7):
        for dy in range(-1, 3):
            if math.hypot(dx / 2.6, dy) < 2.3:
                a.put(x + dx, y + dy, BOLT, 64 if abs(dx) < 3 else 32)
    if full:
        a.put(x, y, BOLT_CORE)
        a.put(x + 1, y, BOLT_CORE)
        far = 2 if t == 2 else 4
        for dx, dy in ((-far, -1), (far + 1, -1), (-far + 1, -far), (far, -far)):
            a.put(x + dx, y + dy, BOLT if t == 2 else BOLT_SHADE)


# The current running over the ground round its feet: each arc's cells, twice, for it to crackle.
ARCS = ((((29, 41), (31, 39), (33, 41), (35, 40), (37, 42)), ((29, 41), (30, 42), (32, 40), (35, 42), (37, 41))),
        (((58, 42), (60, 40), (62, 42), (64, 40), (66, 41)), ((58, 42), (59, 41), (61, 42), (63, 40), (66, 41))),
        (((38, 43), (41, 42), (43, 43), (46, 42)), ((38, 42), (40, 43), (43, 42), (46, 43))),
        (((51, 43), (54, 42), (56, 43), (59, 42)), ((51, 42), (53, 43), (56, 42), (59, 43))))


def eclairs(a, f):
    """A storm's dark light, which never flickers; bolts striking left and right in turn, and the current running over the ground."""
    for i, bolt in enumerate(BOLTS):
        t = (f - 4 * i) % FRAMES
        if t < 6:
            strike(a, bolt, t)
    for i, arc in enumerate(ARCS):
        t = (f - 4 * i - 2) % FRAMES
        if t < 5:
            cells = line(arc[t % 2])
            for x, y in cells:
                for dy in (-1, 1):
                    a.put(x, y + dy, VIOLET, 60)
            for n, (x, y) in enumerate(cells):
                a.put(x, y, BOLT_CORE if n % 4 == t % 4 else BOLT if t < 4 else VIOLET, 255 if t < 4 else 170)


FALLEN = ["...ly...", "...yy...", "lyyyyyoo", ".lyyyoo.", "..yyyo..", ".lyyooo.", ".yy..oo.", ".y....o."]
FALLEN_INKS = {"l": (255, 255, 236), "y": (255, 226, 112), "o": (244, 166, 72)}


def etoiles_filantes(a, f):
    """Night falls. Stars streak down high on both sides, steeply, never across; one has landed at its feet and glows."""
    glow = .5 + .5 * math.sin(2 * math.pi * f / FRAMES)
    for y in range(28, H):
        for x in range(46, 78):
            d = math.hypot((x - 62) / 1.5, y - 40)
            if d < 9.5:
                a.put(x, y, SHOOT, round((74 if d < 5 else 46 if d < 7.5 else 22) * (.8 + .2 * glow)))
    a.stamp(FALLEN, 58, 36, FALLEN_INKS)
    for i, x in enumerate((57, 66, 61)):                                      # what still rises from it
        t = (f + i * 5) % FRAMES
        if t < 9:
            a.put(x + (t // 3) % 2, 36 - t, SHOOT_CORE, 230 - 22 * t)
    rng = random.Random("etoiles_filantes")
    for i in range(18):
        x, y, t = rng.randrange(96), rng.randrange(1, 20), TWINKLE[(f + i * 7) % FRAMES]
        if t:
            a.put(x, y, SHOOT_TRAIL, 70 * t)
    # first column, first row, which way it leans, its phase, how long its trail is
    for x, y, lean, phase, trail in ((13, 0, -1, 0, 14), (82, 1, 1, 8, 14), (24, 2, -1, 5, 8), (72, 0, 1, 13, 8), (6, 9, -1, 11, 9), (89, 10, 1, 3, 9)):
        t, near = (f + phase) % FRAMES, trail > 10
        if t < 8:
            down = (2.6 if near else 2) * t
            for k in range(trail, -1, -1):                                    # white at the head, gold, then blue as it cools
                at = down - k
                if at < 0:
                    continue
                cx, cy, ink = x + round(lean * at / 4), y + round(at), SHOOT_CORE if k < 2 else SHOOT if k < trail * .45 else SHOOT_TRAIL
                a.put(cx, cy, ink, round(255 * (1 - k / (trail + 1)) ** .8))
                if k < (9 if near else 4):
                    a.put(cx - lean, cy, SHOOT if k < 4 else SHOOT_TRAIL, 235 - 24 * k)
            hx, hy = x + round(lean * down / 4), y + round(down)
            for dx, dy in ((lean, 0), (0, 1), (lean, 1), (-lean, 1)) if near else ((0, 1),):   # its head, round and burning
                a.put(hx + dx, hy + dy, SHOOT_CORE if (dx, dy) == (0, 1) and near else SHOOT, 255 if near else 200)
            if near:
                for dx, dy in ((2 * lean, 0), (0, 2), (2 * lean, 1), (-lean, 2), (lean, 2), (lean, -1), (-2 * lean, 1)):
                    a.put(hx + dx, hy + dy, SHOOT, 90)
        elif t < 10:
            star(a, x + round(lean * (18 if near else 14) / 4), y + (19 if near else 15), 10 - t, 190)


# A koï by size, facing right (t its tail, r its patch, w its body, s its belly in the shade, f a fin, k its eye), and turning, seen from the front.
KOIS = {3: (["t....rrrw...", "tt.wrrrwwrw..", ".twwrrwwwrrkw", "tt.swwwwwswww", "t....sfsss...", "......ff....."], [".rrw.", "wrrww", "kwrwk", "swwws", ".fsf."]),
        2: (["t..rrw..", ".twrrwrw", ".twwwwkw", "t..sfs.."], [".rr.", "wrww", "kwwk", ".fs."]),
        1: (["t.rr.", ".wrww", "t.ws."], [".r.", "www", ".s."])}
KOI_INKS = ({"r": KOI_RED, "w": KOI_WHITE, "s": (196, 200, 222), "t": (236, 232, 236), "f": (220, 220, 236), "k": (44, 38, 60)},
            {"r": KOI_ORANGE_L, "w": KOI_ORANGE, "s": KOI_ORANGE_D, "t": KOI_ORANGE_L, "f": (255, 210, 140), "k": (60, 34, 40)},
            {"r": KOI_ORANGE, "w": KOI_WHITE, "s": (200, 196, 210), "t": KOI_ORANGE, "f": KOI_ORANGE_L, "k": (44, 38, 60)})
LIGHT_WATER = (214, 250, 246)


def koi(a, f):
    """Under water: a blue-green light, its net of ripples on the ground, and koï of three sizes, each on its slow oval."""
    turn = 2 * math.pi * f / FRAMES
    for x in range(W):                                                        # shafts of light from the surface, still
        for y in range(30):
            if (x + y // 3) % 27 in (3, 4, 5, 6) or (x + y // 3) % 27 == 15:
                a.put(x, y, LIGHT_WATER, max(0, 34 - y))
    for x in range(W):                                                        # two waves of light crossing on the ground, swaying in place
        for k, (row, high, long, phase) in enumerate(((35, 1.4, 17, 0), (38, 1.7, 21, 2), (41, 1.8, 26, 4))):
            wave = math.sin(2 * math.pi * x / long + phase + .8 * math.sin(turn + k)) + .6 * math.sin(2 * math.pi * x / (long * .62) - phase - .8 * math.cos(turn + k))
            a.put(x, row + round(high * wave * .7), LIGHT_WATER, 70 + 35 * k if wave < .9 else 40)
    rng = random.Random("koi")
    for path in falling(rng, 4, 92, 7, 2, 1, rise=True):
        for x, y, _ in path(f):
            a.put(x, y, LIGHT_WATER, 170)
    # middle of its oval, half width, half height, size, coat, phase, which way round
    for cx, cy, rx, ry, size, coat, phase, way in ((27, 9, 4, 1.4, 1, 1, 3, 1), (69, 14, 4, 1.4, 1, 0, 11, -1), (73, 5, 3.5, 1.2, 1, 2, 7, 1), (22, 20, 4.5, 1.8, 2, 1, 9, -1), (74, 27, 4.5, 1.8, 2, 2, 1, 1),
                                                   (8, 31, 3, 1.8, 3, 0, 5, 1), (87, 14, 3, 1.8, 3, 1, 13, -1)):
        t = turn * way + 2 * math.pi * phase / FRAMES
        x, y, speed = cx + rx * math.cos(t), cy + ry * math.sin(t), -math.sin(t) * way
        side, front = KOIS[size]
        rows = front if abs(speed) < .3 else side if speed > 0 else [r[::-1] for r in side]
        a.stamp(rows, round(x - len(rows[0]) / 2), round(y - len(rows) / 2), KOI_INKS[coat])


HEARTS = {1: ["p.p", "ppd", ".d."], 2: HEART_BIG, 3: [".ll.pp.", "lwlpppd", "llppppd", ".ppppd.", "..ppd..", "...d..."]}
HEART_INKS = {"w": (255, 246, 250), "l": HEART_L, "p": HEART, "d": HEART_D}
RED_HEART = {"w": (255, 226, 220), "l": (255, 150, 140), "p": (234, 72, 84), "d": (168, 36, 76)}


def coeurs(a, f):
    """Hearts rising at three depths in a rosy light, a few small ones lying at its feet."""
    rng = random.Random("coeurs")
    for i, (x, y, size) in enumerate(((29, 40, 1), (33, 39, 2), (38, 41, 1), (56, 41, 1), (60, 39, 2), (66, 41, 1), (44, 41, 1), (51, 41, 1))):
        shade(a, x + len(HEARTS[size][0]) // 2, min(H - 1, y + len(HEARTS[size])), size)
        a.stamp(HEARTS[size], x, y, RED_HEART if i % 3 == 1 else HEART_INKS)
    for i, path in enumerate(falling(rng, 0, 96, 11, 4, 1.2, rise=True)):
        for x, y, _ in path(f):
            a.put(x, y, HEART_L if i % 2 else HEART, 210)
            a.put(x + (1 if i % 2 else -1), y - 1, HEART_L if i % 2 else HEART, 130)
    for i, path in enumerate(falling(rng, 2, 92, 8, 2, 1.6, rise=True)):
        for x, y, _ in path(f):
            a.stamp(HEARTS[1 + i % 2], x, y, RED_HEART if i % 3 == 2 else HEART_INKS, 245)
    for i, (x0, x1) in enumerate(((4, 5), (12, 13), (82, 84), (90, 92))):
        for path in falling(rng, x0, x1, 1, 2, 1.8, rise=True, start=(0, .5, .25, .75)[i]):
            for x, y, _ in path(f):
                a.stamp(HEARTS[3], x - 3, y - 3, RED_HEART if i in (1, 2) else HEART_INKS)


# By key, in the shop's order.
AIR = {"scintillements": scintillements, "bulles": bulles, "petales": petales, "flocons": flocons, "feuilles": feuilles, "lucioles": lucioles, "mouches": mouches,
       "confettis": confettis, "eclairs": eclairs, "etoiles_filantes": etoiles_filantes, "koi": koi, "coeurs": coeurs, "averse": averse}
