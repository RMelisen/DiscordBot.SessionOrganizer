"""In the dark, by its own light: the campfire, the cave of treasures."""
import math

from places.depth import ball, blend, ground, haze, noise, shade, tone
from places.groves import fir
from places.heights import sky
from places.kit import H, W, Canvas, along, lit, still, swing


def warm(c, x, y, gain, top=(255, 236, 206)):
    """A cell under a warm light: it multiplies what is there (a colour laid over it would be grey)."""
    c.put(x, y, tuple(min(t, round(v * k)) for v, k, t in zip(c.px[x, y], gain, top)))


# ---- Braises: a campfire in a glade, a tent, the wood around it ----------------------------------

NIGHT = [(104, 108, 166), (68, 86, 148), (44, 66, 124), (28, 48, 100), (20, 34, 78)]                                 # horizon to top
NIGHT_AIR = (62, 76, 134)
NEEDLES = [(120, 122, 138), (76, 86, 118), (50, 62, 98), (34, 44, 78), (22, 30, 58)]
BARK = [(170, 130, 122), (112, 86, 100), (72, 58, 82), (44, 38, 62)]
EARTH = [(128, 122, 172), (94, 92, 152), (70, 70, 130), (50, 52, 106), (34, 36, 80)]
CANVAS = [(250, 214, 150), (222, 164, 112), (170, 112, 98), (116, 74, 90), (74, 48, 76)]
INSIDE = [(226, 142, 92), (176, 96, 80), (120, 66, 76), (84, 46, 70)]
PEBBLE = [(214, 186, 172), (154, 132, 144), (102, 90, 116), (62, 56, 84)]
CHAR = [(196, 116, 80), (124, 70, 66), (72, 44, 56), (42, 28, 46)]
FIRE = [(255, 252, 222), (255, 232, 130), (255, 178, 66), (240, 104, 50), (184, 48, 54)]
EMBER, HOT, STAR = (255, 160, 70), (255, 226, 140), (226, 228, 250)
HEARTH = (17, 36)
REACH = ((7, (2.5, 1.5, .62)), (11.5, (2.1, 1.3, .7)), (15, (1.6, 1.12, .84)), (18, (1.2, 1.03, .94)))
TONGUES = ((-6.6, 10, 1.7, 0), (6.4, 11.4, 1.8, 5), (2.8, 9, 2.4, 9), (-4, 7, 2.4, 13), (-1.4, 16, 2.7, 3))                # each flame: across, height, half width, phase


@still
def _glade():
    c = Canvas()
    sky(c, NIGHT, 25)
    for x, base, h, w, air in ((30, 26, 12, 7, .66), (37, 26, 9, 6, .7), (44, 26, 11, 6, .72), (51, 26, 9, 6, .72), (58, 26, 12, 7, .68), (65, 26, 14, 8, .6),
                               (25, 27, 19, 10, .42), (72, 27, 20, 11, .42), (84, 27, 24, 12, .3), (95, 28, 27, 13, .2), (6, 28, 27, 13, .2)):
        fir(c, x, base, h, w, haze(NEEDLES, NIGHT_AIR, air))
    ground(c, lambda x: 27 + .7 * math.sin(x / 8), EARTH, NIGHT_AIR, 21, patch=10, seed=6, light=lambda x, y: .02 - .1 * max(0, x - 50) / 46)
    return c


def _tent(c):
    """A canvas tent: its front lit by the fire and open on a lamp, its long side running off in the shade."""
    shade(c, 84, 36.6, 15, 1.2, EARTH[4], .6, 1)
    for x in range(75, W):                                            # the long side
        top, low = 14 + (x - 75) * .2, 35 - (x - 75) * .22
        for y in range(round(top), round(low) + 1):
            k = (y - top) / (low - top)
            seam = (x - 75 - round(3 * k)) % 7 == 0                       # its seams, and the cloth sagging between them
            c.put(x, y, tone(CANVAS, .5 - .3 * k - (.2 if seam else 0) - .008 * (x - 75)))
    for y in range(14, 37):                                           # the front
        k = (y - 14) / 22
        for x in range(round(75 - 10 * k), round(75 + 9 * k) + 1):
            c.put(x, y, tone(CANVAS, .9 - .3 * (x - 65) / 19 - .16 * k + (.14 if x == round(75 - 10 * k) else 0)))
    for y in range(20, 37):                                           # its flaps, pulled aside
        k = (y - 20) / 16
        for x in range(round(75 - 4.6 * k), round(75 + 4.4 * k) + 1):
            c.put(x, y, tone(INSIDE, 1.1 - math.hypot((x - 75) / 5, (y - 26) / 9)))
        c.put(round(75 - 4.6 * k) - 1, y, CANVAS[0])
        c.put(round(75 + 4.4 * k) + 1, y, CANVAS[3])
    c.box(75, 24, 75, 26, FIRE[1])                                     # a lantern hung inside
    c.put(74, 25, FIRE[2])
    c.put(76, 25, FIRE[2])
    c.box(75, 11, 75, 14, BARK[1])
    for i in range(8):                                                # its guy ropes
        c.put(65 - round(i * .5), 30 + i, CANVAS[1]) if i > 3 else None


def _fire(c, f):
    x0, y0 = HEARTH
    shade(c, x0, y0 + 2, 11, 2.2, CHAR[3], .8)
    for dx, dy, r in ((-9.4, .6, 1.8), (-7, -1, 1.5), (9.4, .6, 1.9), (7.2, -1, 1.5)):                        # the stones behind
        ball(c, x0 + dx, y0 + dy, r * 1.2, r, PEBBLE, 0, gain=1.3)
    for a, b in (((-8, 2), (5, -2)), ((8, 2), (-5, -2)), ((-3, 3), (2, -3))):                                   # logs, crossed
        for i in range(31):
            t = i / 30
            x, y = x0 + a[0] + (b[0] - a[0]) * t, y0 + a[1] + (b[1] - a[1]) * t
            for k, ink in ((-1, 0), (0, 1), (1, 3)):
                c.put(round(x), round(y) + k, CHAR[ink])
    for band, grow in ((4, 1.22), (3, 1), (2, .74), (1, .5), (0, .26)):                                    # the flames, each colour inside the last
        for dx, h, w, phase in TONGUES:
            tall = h * grow * (1 + .16 * swing(2 * f, phase) + .07 * swing(5 * f, phase))
            bend = 1.8 * swing(f, phase + 4) + .8 * swing(3 * f, phase)
            for j in range(round(tall) + 1):
                t = j / max(1, tall)
                half = w * (.62 + .38 * grow) * grow ** .4 * math.sin(math.pi * min(1, .24 + .76 * t) ** .8) ** .9
                x = x0 + dx * (1 - .12 * t) + bend * t * t
                for u in range(round(x - half), round(x + half) + 1):
                    c.put(u, y0 + 1 - j, FIRE[band])
    for a, b in (((-9, 3), (3, -1)), ((9, 3), (-3, -1))):                                                    # two more logs, over the embers
        for i in range(25):
            t = i / 24
            x, y = x0 + a[0] + (b[0] - a[0]) * t, y0 + a[1] + (b[1] - a[1]) * t
            for k, ink in ((-1, 0), (0, 2), (1, 3)):
                c.put(round(x), round(y) + k, FIRE[2] if ink == 0 and i % 5 == 2 else CHAR[ink])
    for dx, dy, r in ((-10, 3.4, 2), (-6, 5, 2.3), (-1.4, 5.8, 2.3), (3.4, 5.6, 2.2), (8, 4.4, 2.2), (10.6, 2.8, 1.7)):          # the stones in front
        ball(c, x0 + dx, y0 + dy, r * 1.2, r * .86, PEBBLE[1:], 0, gain=1.2)
        c.box(round(x0 + dx - r * .6), round(y0 + dy - r * .8), round(x0 + dx + r * .4), round(y0 + dy - r * .8), FIRE[2])


def braises(f):
    """The flames leap, their light swells and shrinks over the glade, embers fly up and go out, stars blink."""
    c = _glade()
    for i, (x, y) in enumerate(((32, 3), (41, 8), (48, 2), (57, 6), (36, 12), (62, 11), (53, 12), (20, 4), (78, 3), (45, 13), (68, 4))):
        if c.px[x, y][:3] in NIGHT and not lit(f, 7 * i, 4):
            c.put(x, y, STAR if i % 3 else blend(STAR, NIGHT[2], .5))
    _tent(c)
    for y in range(H):                                                # an oak against us: bark in ridges, a knot, roots
        left = 87.6 + 1.6 * (noise(1, y / 7, 3) - .5) - 5.4 * max(0, (y - 33) / 10) ** 2
        for x in range(round(left), W):
            ridge = noise(x / 1.2 + .8 * math.sin(y / 6), y / 9, 14)
            c.put(x, y, tone(BARK, .74 - .075 * (x - left) + (ridge - .5) * .9))
    for y in range(12, 19):
        for x in range(89, 95):
            d = math.hypot((x - 91.6) / 2.6, (y - 15) / 3.2)
            if d < 1:
                c.put(x, y, BARK[3 if d < .55 else 1])
    for x0, y0, x1, y1, r in ((88, 7, 78, 1, 1.3), (80, 2, 74, 2, .6)):                                              # a bough
        for i in range(24):
            t = i / 23
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            for k in range(round(-r * (1 - .5 * t)), round(r) + 1):
                c.put(round(x), round(y) + k, BARK[1 if k < 0 else 2 if k == 0 else 3])
    swell = 1.4 * swing(f) + .8 * swing(3 * f, 5)
    for y in range(H):
        for x in range(W):
            d = math.hypot((x - HEARTH[0]) / 1.7, (y - 33) * (.8 if y < 33 else 1.7)) + 6 * (noise(x / 5, y / 1.6, 23) - .5)
            for reach, gain in REACH:
                if d < reach + round(swell) * reach / 18:
                    if c.px[x, y][:3] not in NIGHT:
                        warm(c, x, y, gain)
                    break
    _fire(c, f)
    for i in range(17):                                               # embers: up, wavering, going out
        u = along(f, 5 * i + i // 3)
        x = HEARTH[0] + (noise(i * 1.7, 3, 5) - .5) * 14 * (1 + u) + 1.6 * math.sin(5 * u + i)
        y = 26 - (18 + 8 * noise(i * 1.3, 1, 5)) * u
        c.put(round(x), round(y), HOT if u < .3 else EMBER if u < .65 else blend(EMBER, NIGHT[2], .5))
    for x0, tall, lean, phase in ((60, 4, -2, 3), (70, 5, -2, 8), (74, 4, 2, 0), (38, 3, 2, 11), (2, 5, 2, 6)):          # grass against the light
        for j in range(tall):
            c.put(round(x0 + lean * (j / tall) ** 1.8) + (j > tall * .6 and lit(f, phase, 8)), H - 1 - j, EARTH[4 if j < tall - 1 else 1])
    return c


# ---- Caverne aux trésors: a gallery running off, a chest that lights the rock, crystals ----------

ROCK = [(206, 180, 240), (156, 130, 210), (112, 92, 172), (80, 66, 136), (54, 46, 102), (34, 30, 72)]
CAVE_AIR = (140, 150, 222)
OUTSIDE = [(255, 252, 226), (206, 238, 250), (150, 212, 246)]                                                  # the sky at the cave's mouth, horizon to top
HILL, TREE = [(222, 240, 214), (184, 218, 206)], [(184, 220, 204), (150, 194, 196), (146, 160, 190)]
AMETHYST = [(255, 232, 255), (230, 166, 255), (182, 104, 240), (128, 62, 196), (78, 36, 142)]
AQUA = [(232, 255, 255), (150, 242, 246), (80, 194, 226), (44, 130, 188), (26, 78, 136)]
GOLD = [(255, 252, 200), (255, 224, 110), (242, 174, 62), (190, 116, 50), (120, 68, 48)]
WOOD = [(232, 164, 112), (184, 112, 78), (130, 72, 62), (82, 44, 52)]
IRON = [(198, 204, 226), (128, 134, 168), (76, 78, 114)]
RUBY, EMERALD = [(255, 170, 170), (236, 60, 92), (160, 28, 74)], [(190, 255, 210), (66, 210, 140), (28, 136, 104)]
HOARD = (80, 27)
ARCHES = ((11, 10, .56, 3), (19, 14, .42, 7), (28, 17.6, .2, 11), (38, 21.4, 0, 17))                          # each vault: half width, height, haze, seed


def crystal(c, x, base, h, w, lean, ramp):
    """A crystal: a prism cut to a point, one facet bright, one middling, one dark."""
    for j in range(round(h) + 1):
        t = j / h
        half = w / 2 * (1 if t < .68 else max(0, (1 - t) / .32))
        cx = x + lean * t
        for u in range(round(cx - half), round(cx + half) + 1):
            k = (u - cx) / max(.5, half)
            c.put(u, round(base - j), ramp[0] if t > .68 and k < .1 and half > .7 else ramp[1 if k < -.35 else 2 if k < .4 else 3])
    c.put(round(x + lean), round(base - h), ramp[0])


@still
def _gallery():
    c = Canvas()
    for y in range(H):
        for x in range(W):
            hill = 26.4 + 1.4 * math.sin((x - 40) / 4)
            c.put(x, y, tone(OUTSIDE, .96 - (26 - y) / 13 + .1 * math.sin(x / 3)) if y < hill else HILL[0 if y < hill + 1.6 else 1])
    for x, y in ((41, 24), (44, 25), (53, 24)):                       # trees out there
        c.stamp([".tt.", "tttT", "ttTT", ".kk."], x - 1, y - 2, {"t": TREE[0], "T": TREE[1], "k": TREE[2]})
    for rx, ry, air, seed in ARCHES:                                   # vault behind vault, the nearest the darkest
        ramp = haze(ROCK, CAVE_AIR, air)
        for y in range(H):
            for x in range(W):
                u, v = (x - 47) / rx, (y - 25) / ry
                edge = math.hypot(u, v) + (noise(x / 4, y / 4, seed) - .5) * .28 + (noise(x / 1.6, y / 5, seed + 1) - .5) * .12
                if edge > 1 and y < 32:
                    facet = noise(x / 3.4 + y / 9, y / 5, seed + 2)
                    c.put(x, y, tone(ramp, .24 + .72 * air - .7 * min(.4, edge - 1) - .1 * u + (facet - .5) * .42 + (.34 if edge < 1.13 and rx < 12 else .2 if edge < 1.09 else 0)))
    ground(c, lambda x: 30 - 1.4 * min(1, abs(x - 47) / 30) + .8 * math.sin(x / 5), ROCK, CAVE_AIR, 20, patch=8, rough=1.1, seed=8,
           light=lambda x, y: .02 + .5 * (abs(x - 47) < 8 + (y - 28) * .5) * max(0, 1 - (y - 28) / 13) - .4 * max(0, abs(x - 47) - 22) / 26)
    for x, h, w, air in ((33, 5, 2.2, .5), (39, 3, 1.6, .6), (60, 4, 2, .5), (26, 9, 3.4, .26), (68, 8, 3, .26), (15, 13, 5, .06), (21, 6, 2.6, .1), (77, 7, 3, .06), (86, 15, 5.4, 0), (4, 18, 6, 0), (94, 9, 4, 0)):     # stalactites
        ramp = haze(ROCK, CAVE_AIR, air)
        top = {.5: 9, .6: 9, .26: 5}.get(air, 0)
        for j in range(h):
            half = w / 2 * (1 - j / h) ** .8
            for u in range(round(x - half), round(x + half) + 1):
                c.put(u, top + j, tone(ramp, (.74 if air > .1 else .5) - (.34 if air > .1 else .5) * (u - x) / max(.8, half) - (.2 if j % 4 == 3 else 0)))
    for x, base, h, w, lean, ramp, air in ((32, 32, 5, 2, -1, AQUA, .4), (34, 32, 3, 1.6, 1, AQUA, .4), (62, 31, 4, 2, 1, AMETHYST, .45), (64, 31, 3, 1.6, 2, AMETHYST, .45),
                                           (28, 34, 7, 2.6, -1, AQUA, .15), (26, 34, 4, 2, -2, AQUA, .15)):                     # crystals, far to near
        shade(c, x + 1, base, w * 1.4, .4, ROCK[5], .4)
        crystal(c, x, base, h, w, lean, haze(ramp, CAVE_AIR, air))
    return c


def _chest(c):
    """An open chest seen from its corner: front, dark side, lid thrown back; heaped with gold, coins round it."""
    for y in range(36, 43):                                           # its shadow, away from the light
        for x in range(74 + (y - 36), W):
            c.mix(x, y, ROCK[5], .6)
    for x in range(75, 94):                                           # the lid's inside, arched, standing behind the gold
        k = (x - 84) / 9.6
        for y in range(round(17.4 - 3.6 * math.sqrt(max(0, 1 - k * k))), 27):
            rim = y < 19.2 - 3.6 * math.sqrt(max(0, 1 - k * k)) or x in (75, 93)
            c.put(x, y, tone(GOLD, .8 - .3 * k) if rim else tone(WOOD, .42 - .3 * k - (.14 if x % 4 == 0 else 0) - .02 * (y - 17)))
    for i in range(3):                                                # its thickness, going back
        for y in range(16 - i + (i > 1), 25 - 2 * i):
            c.put(94 + i, y, WOOD[2 if i == 0 else 3])
    for y in range(26, 42):                                           # the side, in the dark, running up and away
        for x in range(86, 94):
            top, foot = 31 - (x - 86) * .62, 41 - (x - 86) * .62
            if top <= y <= foot:
                edge = y < top + 1 or y > foot - 1
                c.put(x, y, GOLD[3 if y < top + 1 else 4] if edge else IRON[2] if x in (92, 93) else WOOD[3] if (round(y - top) % 4) else (58, 30, 46))
    for x in range(69, 93):                                           # the gold, heaped from the front edge to the back
        top = 28.4 - 5.6 * math.sqrt(max(0, 1 - ((x - 80.5) / 12) ** 2)) - .1 * (x - 80) + 1.2 * (noise(x / 1.8, 1, 4) - .5)
        for y in range(round(top), 31 if x < 87 else round(31.4 - (x - 86) * .62)):
            c.put(x, y, tone(GOLD, 1 - .075 * (y - top) - .03 * max(0, x - 78) + (noise(x / 1.3, y / 1.1, 6) - .5) * .7))
    for x, y, ramp in ((74, 26, RUBY), (87, 25, EMERALD), (80, 23, AQUA)):                                     # jewels among it
        c.stamp([".a.", "abb", "bbc", ".c."], x - 1, y - 1, {"a": ramp[0], "b": ramp[1], "c": ramp[2]})
    for y in range(30, 42):                                           # its front, lit
        for x in range(68, 87):
            band = abs(abs(x - 77) - 6) < 1 or x in (68, 86)
            rim = y in (30, 41)
            value = .96 - .3 * (x - 68) / 18 - .035 * (y - 30)
            c.put(x, y, tone(GOLD, value - .1) if rim else tone(IRON, value) if band else tone(WOOD, value - (.26 if (y - 30) % 4 == 0 else 0)))
    c.stamp(["ggggg", "gHHHg", "gHkHg", ".gkg.", "..g.."], 75, 30, {"g": GOLD[1], "H": GOLD[2], "k": (54, 30, 44)})
    for x, y in ((65, 39), (68, 41), (72, 43), (93, 42), (66, 43), (77, 43), (87, 43)):                            # coins on the ground, lying flat
        c.stamp([".aa.", "abbc", ".cc."], x - 1, y - 1, {"a": GOLD[0], "b": GOLD[1], "c": GOLD[3]})


def caverne_tresors(f):
    """The gold's light breathes on the rock, coins and crystals sparkle in turn, a drop falls and rings in its pool."""
    c = _gallery()
    swell = 1.4 * swing(f)
    for x0, y0, r, ink in ((10, 32, 15, AMETHYST[2]), (28, 31, 7, AQUA[1])):                                   # the crystals' own light
        for y in range(H):
            for x in range(0, 40):
                d = math.hypot((x - x0) / 1.2, y - y0)
                if d < r + swell * .6:
                    c.mix(x, y, ink, .26 if d < r * .6 else .13)
    for y in range(H):                                                # and the gold's
        for x in range(46, W):
            d = math.hypot((x - HOARD[0]) / 1.25, y - HOARD[1] + 2)
            if d < 20 + swell and abs(x - 47) > 10:
                warm(c, x, y, (1.9, 1.36, .82) if d < 9 + swell * .5 else (1.62, 1.22, .87) if d < 13 + swell else (1.36, 1.1, .92) if d < 17 + swell else (1.16, 1.03, .97))
    _chest(c)
    shade(c, 14, 41.6, 15, 1.8, ROCK[5], .6)
    for x, base, h, w, lean in ((3, 40, 24, 7, -3), (18, 40, 14, 5, 5), (22, 41, 8, 3.4, 5), (10, 41, 30, 8, 2), (15, 42, 19, 6, 4), (5, 43, 14, 6, -3), (20, 43, 7, 3.4, 3)):      # the great cluster on the left
        crystal(c, x, base, h, w, lean, AMETHYST)
    for x, y, rx, ry in ((2, 43, 7, 3), (13, 44, 7, 2.6), (22, 44, 5, 1.8)):
        ball(c, x, y, rx, ry, ROCK[2:], 0, gain=1.2)
    for i, (x, y, size) in enumerate(((11, 14, 2), (19, 28, 1), (6, 24, 1), (77, 25, 2), (86, 24, 1), (70, 30, 1), (64, 40, 1), (28, 28, 1), (82, 31, 1), (3, 18, 1), (92, 40, 1))):       # sparkles
        beat = (f + 5 * i) % 16
        if beat < 5:
            c.put(x, y, (255, 255, 255))
            for r in range(1, (size if beat in (1, 2, 3) else 0) + 1):
                for dx, dy in ((r, 0), (-r, 0), (0, r), (0, -r)):
                    c.put(x + dx, y + dy, (255, 250, 236))
    for x in range(23, 40):                                           # a pool, and the drop that made it
        for y in range(36, 39):
            if math.hypot((x - 31) / 7.4, (y - 37) / 1.7) <= 1:
                c.put(x, y, blend(OUTSIDE[1], AQUA[3], .45 if y > 37 or x < 27 else .1))
    u = along(f, 4)
    if u < .4:
        c.put(31, round(12 + 25 * (u / .4) ** 2), AQUA[0])
    elif u < .75:
        r = round(1 + 4 * (u - .4) / .35)
        c.put(31 - r, 37, AQUA[0])
        c.put(31 + r, 37, AQUA[0])
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"braises": (*FIRE, EMBER, HOT, STAR), "caverne_tresors": ()}
PLACES = {"braises": braises, "caverne_tresors": caverne_tresors}
