"""Greener than the clearing: the fir forest by day, the undergrowth close to the ground, the giant toadstools, the bamboo garden."""
import math

from places.depth import ball, blend, far, ground, haze, noise, pillar, shade, spot, tone
from places.kit import H, W, Canvas, along, lit, still, swing

DARK = (40, 32, 44)


def tufts(c, f, spots, ink, ink_side):
    """Three blades of grass each, the tall one bending in its own turn."""
    for i, (x, y) in enumerate(spots):
        tall = (1, -2) if lit(f, 5 * i, 10) else (2, -1)
        for dx, dy in ((-1, -1), (0, 0), tall, (1, -1), (2, 0)):
            c.put(x + dx, y + dy, ink if 24 < x < 70 else ink_side)


# ---- Forêt: firs from one that is cut by the frame to a ghost in the mist, sun on the ground ------

DAWN = [(246, 244, 216), (226, 236, 216), (202, 224, 220), (176, 210, 218), (150, 194, 212)]
MIST = (172, 206, 216)
SUNBEAM = (255, 248, 204)
FIR = [(158, 200, 96), (98, 158, 86), (56, 120, 86), (34, 88, 82), (24, 58, 68)]
TURF = [(214, 226, 112), (158, 196, 86), (100, 158, 78), (62, 122, 76), (38, 88, 72)]
BARK = [(196, 142, 100), (150, 100, 76), (106, 68, 62), (70, 46, 54), (46, 32, 46)]
ROCK = [(206, 212, 206), (160, 170, 176), (114, 124, 140), (76, 82, 106)]
SHADE = (24, 62, 70)
ROBIN, ROBIN_BREAST = (112, 84, 78), (240, 104, 58)


def fir(c, cx, base, h, w, ramp, f=None, trunk=None):
    """A fir, round: tiers of boughs lit on the left, each in the shadow of the one above it, their tips hanging."""
    tiers = max(3, round(h / 5.5))
    if trunk:
        half = max(.5, w / 13)
        pillar(c, lambda y: cx - half, lambda y: cx + half, base - 3, base + max(1, round(h / 11)), trunk)
    for t in reversed(range(tiers)):                                  # from the bottom, each tier over the next
        top = base - h + t * h / tiers * .97
        bottom = base - h + (t + 1.32) * h / tiers
        wide = w / 2 * ((t + 1) / tiers) ** .85
        stir = 1 if f is not None and lit(f, 5 * t + cx, 8) else 0
        for x in range(round(cx - wide), round(cx + wide) + 1):
            u = (x - cx) / max(.5, wide)
            first = top + (bottom - top) * abs(u) ** 1.15 * .8
            last = min(base, bottom - 1.6 * u * u + ((x * 5 + t * 3) % 4 == 0) + (stir if abs(u) > .72 else 0))
            for y in range(round(first), round(last) + 1):
                k = (y - top) / max(1, bottom - top)
                value = .5 - .5 * u + .42 * (k - .55) - (.3 if t and k < .3 else 0) + (noise(x / 2.2, y / 1.6, t) - .5) * .5
                c.put(x, y, tone(ramp, value, x, y))


@still
def _firs_far():
    c = Canvas()
    for y in range(H):
        for x in range(W):
            d = math.hypot((x - 44) / 1.9, y - 27) + 1.2 * math.sin(x / 6)
            c.put(x, y, tone(DAWN, 1 - d / 34))
    for deep, trees in ((.8, ((4, 14, 9), (17, 17, 10), (26, 12, 8), (35, 15, 9), (43, 10, 6), (50, 11, 6), (57, 14, 8), (66, 17, 10), (75, 13, 8), (84, 16, 10), (94, 14, 9))),
                        (.58, ((11, 21, 13), (29, 17, 11), (62, 15, 10), (71, 21, 13), (88, 22, 13)))):
        for cx, h, w in trees:
            fir(c, cx, 27 + (deep < .7), h, w, haze(FIR[1:], MIST, deep))
    return c


def _turf(x, y):
    """Sun through the trees: warm patches on the ground between long shadows."""
    u, v = spot(x, y, 22)
    side = max(0, abs(x - 46) - 24 - (43 - y) * .7) / 30
    return .12 - .55 * side + (.2 if noise(u / 15 + v / 40, v / 17, 21) > .55 else -.1)


def foret(f):
    """The sunbeams breathe, dust turns in them, the boughs stir, a robin bobs on its rock."""
    c = _firs_far()
    strength = .24 + .08 * round(swing(f))
    ground(c, lambda x: 27 + .7 * math.sin(x / 8), TURF, MIST, 22, light=_turf, seed=3)
    for cx, base, h, w in ((22, 30, 22, 14), (79, 30, 21, 13)):
        shade(c, cx + 5, base + 1, w * .6, 1.1, SHADE, .45, 1)
        fir(c, cx, base, h, w, haze(FIR[1:], MIST, .28), f, haze(BARK, MIST, .3))
    for y in range(36):                                               # rays fanning out from a sun beyond the upper left corner
        for x in range(W):
            a = math.degrees(math.atan2(y + 16, x + 10))
            if any(lo < a < lo + wide for lo, wide in ((21, 3), (30, 6), (44, 3), (52, 6))):
                c.mix(x, y, SUNBEAM, strength * (1 if y < 24 else (36 - y) / 12))
    for i, (x, y) in enumerate(((30, 12), (37, 8), (27, 20), (66, 16), (70, 24), (33, 28), (60, 9), (52, 5))):       # dust in the light
        up = along(f, 3 * i)
        c.mix(x + round(.8 * math.sin(6.28 * up)), y - round(3 * up), SUNBEAM, .9 * math.sin(math.pi * up))
    shade(c, 95, 38.4, 13, 1.7, SHADE, .5, 1)
    fir(c, 93, 37, 39, 27, FIR, f, BARK)
    shade(c, 24, 41, 20, 2.4, SHADE, .5, 1)                              # the nearest one: only its foot and lowest boughs fit
    pillar(c, lambda y: 1 - max(0, y - 38) * .8, lambda y: 11 + max(0, y - 37) * .9, 0, H - 1, BARK, 0)
    c.box(0, 0, 11, 9, FIR[4])
    for y in range(4, H):
        for x in range(1, 12):
            if noise(x / 1.4, y / 5, 5) > .66:
                c.put(x, y, BARK[3 if x < 7 else 4])
    for y0, x1, drop, phase in ((3, 29, 7, 0), (-3, 24, 5, 6)):           # boughs hanging into the picture, dark, close to us
        sway = lit(f, phase, 8)
        for x in range(-1, x1):
            t = x / x1
            mid = y0 + drop * t * t + (sway if t > .6 else 0)
            for j in range(round((1 - t) ** .5 * 6.5) + (x % 3 == 0) + 1):
                c.put(x - j // 3, round(mid) + j, FIR[1] if j == 0 else FIR[3] if j < 3 else FIR[4])
    shade(c, 75, 40, 9, 1.4, SHADE, .55, 1)                              # a mossy rock, a small one, and the robin
    ball(c, 73, 37.5, 6.5, 5, ROCK, .2, y1=40)
    for x in range(67, 80):
        for y in range(31, 37):
            if c.px[x, y][:3] in ROCK and y < 34.4 + 1.3 * math.sin(x * 1.3):
                c.put(x, y, TURF[1 if x < 73 else 2])
    ball(c, 82, 40, 2.6, 2, ROCK, .3, y1=41)
    bob = lit(f, 0, 3) or lit(f, 9, 2)
    c.stamp(["...dd.", "..ddkb", "dddoo.", ".ddoo.", "..k.k."] if not bob else ["......", "...dd.", "ddddkb", ".ddoo.", "..kok."], 70, 28, {"d": ROBIN, "o": ROBIN_BREAST, "k": DARK, "b": (246, 200, 90)})
    tufts(c, f, ((31, 42), (38, 36), (60, 36), (64, 42), (21, 39), (86, 41), (27, 34)), TURF[0], TURF[1])
    for x, y in ((29, 38), (36, 42), (61, 40)):                          # daisies
        c.stamp([".w.", "wyw", ".w."], x - 1, y - 1, {"w": (255, 252, 240), "y": (250, 206, 84)})
    return c


# ---- Sous-bois: nose to the ground in golden light, a log running off, chanterelles, ferns ---------

GOLD_AIR = (178, 176, 96)
UNDER = [(214, 206, 122), (172, 172, 88), (128, 138, 70), (88, 104, 60), (58, 74, 54)]
LITTER = [(196, 172, 92), (150, 138, 72), (112, 108, 58), (78, 80, 50), (52, 56, 46)]
LEAVES = [((246, 196, 96), (226, 136, 58)), ((236, 142, 64), (184, 86, 52)), ((204, 96, 58), (136, 56, 50))]
MOSS = [(206, 222, 92), (152, 190, 70), (98, 146, 62), (58, 104, 56)]
LOG = [(190, 134, 90), (150, 100, 72), (110, 70, 58), (76, 48, 50), (50, 34, 42)]
CUT = [(238, 194, 134), (212, 160, 106), (178, 124, 84)]
CUT_RING = (150, 98, 70)
GILT = [(255, 236, 138), (255, 200, 74), (236, 156, 52), (190, 108, 46), (128, 70, 46)]
STEM = [(255, 244, 208), (246, 220, 160), (220, 180, 120), (172, 128, 90)]
FERN_LIT, FERN, FERN_SHADE, FERN_DARK = (166, 206, 86), (104, 164, 70), (62, 118, 60), (40, 82, 50)
DEW = (226, 246, 250)
DEEP = (36, 44, 40)


def chanterelle(c, cx, base, h, w):
    """A golden funnel, seen a little from above: its hollow, a wavy lit rim, ridges running down into the foot."""
    r, tall = w / 2, max(1.2, w / 7)
    top = base - h + tall
    foot = max(1, w * .15)
    for y in range(round(top), base + 1):                              # outside: a funnel closing on its foot
        k = (y - top) / max(1, base - top)
        half = foot + (r - foot) * max(0, 1 - k * 1.7) ** 1.25
        for x in range(round(cx - half), round(cx + half) + 1):
            u = (x - cx) / max(.6, half)
            if k < .56:
                ridge = .2 if round(u * 5.5) % 2 else -.12
                c.put(x, y, tone(GILT, .5 - .38 * u - .35 * k + ridge - (.25 if k < .08 else 0)))
            else:
                c.put(x, y, tone(STEM, .85 - .6 * (u + 1) / 2 - .5 * max(0, k - .85)))
    for y in range(math.floor(top - tall), math.ceil(top + tall) + 1):     # the hollow and its rim
        for x in range(math.floor(cx - r), math.ceil(cx + r) + 1):
            wave = .5 * math.sin(x * 1.5 + cx)
            d = math.hypot((x - cx) / r, (y - top - wave * (abs(x - cx) > r * .3)) / tall)
            if d <= 1.05:
                u = (x - cx) / r
                c.put(x, y, tone(GILT, .97 - .15 * u) if d > .66 else tone(GILT, .45 + .35 * u))


def frond(c, x0, y0, dx, rise, tip_y, inks, long=4):
    """A fern frond arching from its root (x0, y0) to a tip `dx` cells away on row `tip_y`: a rib, and leaflets growing out of
    both its sides, swept forward, shorter towards the tip. Its tip's cell."""
    cx, cy, x2, y2 = x0 + dx * .3, y0 - rise * 1.25, x0 + dx, tip_y
    at = lambda t: ((1 - t) ** 2 * x0 + 2 * t * (1 - t) * cx + t * t * x2, (1 - t) ** 2 * y0 + 2 * t * (1 - t) * cy + t * t * y2)
    points = [at(i / 200) for i in range(201)]
    walked, step, spine = 0, 0, [points[0]]
    for a, b in zip(points, points[1:]):                              # evenly spaced along the arc
        walked += math.dist(a, b)
        if walked >= step + 1:
            step += 1
            spine.append(b)
    n = len(spine)
    for i in range(3, n - 1, 2):
        (ax, ay), (bx, by) = spine[i - 1], spine[i + 1]
        size = math.dist((ax, ay), (bx, by)) or 1
        tx, ty = (bx - ax) / size, (by - ay) / size
        reach = max(1, round(long * math.sin(math.pi * min(1, .25 + .72 * i / n))))
        for side, ink in ((1, inks[1]), (-1, inks[0])):
            nx, ny = -ty * side, tx * side
            ink = inks[0] if ny < 0 else inks[1]                      # the upper side takes the light
            for s in range(1, reach + 1):
                c.put(round(spine[i][0] + nx * s + tx * s * .6), round(spine[i][1] + ny * s + ty * s * .6), ink)
    for x, y in spine:
        c.put(round(x), round(y), inks[2])
    return round(x2), round(y2)


def _log(c):
    """A fallen trunk running away to the right: its round cut faces us, everything on it narrows with it."""
    shade(c, 86, 40, 24, 2.2, DEEP, .6)
    for x in range(69, W):
        t = (x - 69) / 27
        r, cy = 9.6 - 3.4 * t, 30.6 - 3.2 * t
        for y in range(math.ceil(cy - r), math.floor(cy + r) + 1):
            v = (y - cy) / r
            crack = noise((x - 69) * (1 + t) / 9, v * 6 + 20, 3) > .63
            c.put(x, y, tone(LOG, .72 - .62 * v - .12 * t - (.3 if crack else 0), x, y, .3))
        for y in range(math.floor(cy - r - 1), math.ceil(cy - r * (.42 + .34 * noise(x / 2.6, 1, 8))) + 1):     # moss, dripping
            v = (y - cy) / r
            c.put(x, y, tone(MOSS, .3 - .75 * (v + .35) + .3 * noise(x / 1.7, y / 1.5, 2), x, y, .3))
    for y in range(20, 42):
        for x in range(61, 77):
            d = math.hypot((x - 69) / 6.2, (y - 30.6) / 9.8)
            if d <= 1:
                c.put(x, y, LOG[2] if d > .87 and (x > 68 or y > 31) else LOG[1] if d > .87 else CUT_RING if .48 < d < .66 or d < .17
                      else tone(CUT, .75 - .35 * (x - 69) / 6 - .25 * (y - 30) / 9, x, y, .3))
    for x in range(63, 74):
        c.put(x, round(30.6 - 9.8 * math.sqrt(max(0, 1 - ((x - 69) / 6.4) ** 2))) , MOSS[0 if x < 69 else 1])


@still
def _undergrowth():
    c = Canvas()
    for y in range(H):
        for x in range(W):
            d = math.hypot((x - 40) / 2.1, (y - 22) / 1.05) + 1.3 * math.sin(x / 5 + y / 9)
            c.put(x, y, tone(UNDER, 1.02 - d / 25))
    for x0, w, deep in ((24, 4, .62), (57, 3, .66), (36, 2, .76), (73, 5, .5), (15, 6, .42), (88, 7, .36)):          # trunks, out of focus
        pillar(c, lambda y: x0 - max(0, y - 25) * .3, lambda y: x0 + w + max(0, y - 25) * .4, 0, 28, haze(LOG, GOLD_AIR, deep), .5)
    return c


def sous_bois(f):
    """The blurred light swells and fades, the ferns nod, a drop gathers on a frond and falls, a ladybird opens its wings."""
    c = _undergrowth()
    for i, (x, y, r) in enumerate(((30, 7, 4), (43, 13, 5), (54, 5, 4), (64, 17, 4), (49, 22, 3), (33, 21, 3), (68, 7, 3), (22, 14, 4), (80, 4, 4), (9, 5, 3))):
        swell = round(swing(f, 5 * i))
        for v in range(y - r - 1, y + r + 2):
            for u in range(x - r - 1, x + r + 2):
                d = math.hypot(u - x, v - y)
                if d <= r + 1:                                        # out of focus: it fades towards its edge
                    c.mix(u, v, (250, 236, 150), (.34 if d < r * .45 else .22 if d < r * .8 else .1) * (1 + .3 * swell))
    ground(c, lambda x: 27.5 + .8 * math.sin(x / 7), LITTER, GOLD_AIR, 21, patch=10, rough=1.1, seed=12,
           light=lambda x, y: .16 - .6 * max(0, abs(x - 46) - 20) / 30)
    for i in range(58):                                               # fallen leaves, a dot far off, four cells across up close
        y = 28 + round(15 * noise(i * 3.7, 2.2, 6) ** .8)
        x = round(96 * noise(i * 5.3, 9.1, 14) * 1.3 - 14)
        near, (light, dark) = (y - 21) / 22, LEAVES[i % 3]
        if near < .5:
            c.put(x, y, blend(light, GOLD_AIR, .35))
        elif near < .75:
            c.box(x, y, x + 1, y, light)
            c.put(x + 2, y + 1, dark)
        elif not 34 < x < 60:
            c.stamp([".ll.", "lldd", ".dS."] if i % 2 else ["ll..", "ldl.", ".Sdd"], x, y - 1, {"l": light, "d": dark, "S": DEEP})
    nod = round(.5 + .5 * swing(f, 2))
    frond(c, 90, 22, -17, 19, 9, [FERN_SHADE, FERN_DARK, FERN_DARK])
    frond(c, 90, 22, 10, 21, 5, [FERN_SHADE, FERN_DARK, FERN_DARK])
    _log(c)
    shade(c, 86, 22.4, 5, .8, DEEP, .5)
    chanterelle(c, 83, 22, 15, 15)
    chanterelle(c, 92, 21, 9, 9)
    c.stamp(["r..r", "rddr", ".dd."] if lit(f, 3, 3) else [".dd.", "Rrrs", "rdrs"], 81, 28, {"r": (232, 62, 50), "R": (255, 150, 120), "s": (160, 34, 48), "d": DARK})
    frond(c, 12, 37, -13, 29, 20 + nod, [FERN, FERN_SHADE, FERN_DARK])     # ferns, and chanterelles in front of them
    frond(c, 14, 37, 6, 33, 8 + nod, [FERN, FERN_SHADE, FERN_DARK])
    frond(c, 14, 37, 16, 17, 32 + nod, [FERN, FERN_SHADE, FERN_DARK], 3)
    tip = frond(c, 14, 37, 14, 28, 20 + nod, [FERN_LIT, FERN, FERN_DARK])
    shade(c, 14, 41, 12, 1.8, DEEP, .6, 1)
    chanterelle(c, 20, 40, 11, 11)
    chanterelle(c, 9, 42, 21, 18)
    u = along(f, 4)                                                    # the drop
    if u < .45:
        c.put(tip[0], tip[1] + 1, DEW)
    elif u < .85:
        c.put(tip[0], round(tip[1] + 1 + (36 - tip[1]) * ((u - .45) / .4) ** 2), DEW)
    else:
        for dx in (-1, 1):
            c.put(tip[0] + dx * (1 + (u > .92)), 36 - (u < .92), DEW)
    for x0, tall, lean, phase in ((-3, 8, 3, 0), (14, 5, -2, 4), (97, 12, -6, 8), (92, 7, -5, 12), (87, 4, -3, 2)):       # leaves right against us, in the dark
        for j in range(tall):
            half = 1.7 * math.sin(math.pi * (j + 1) / (tall + 1))
            mid = x0 + lean * (j / tall) ** 1.6 + (j > tall * .6 and lit(f, phase, 8))
            c.box(round(mid - half), H - 1 - j, round(mid + half), H - 1 - j, DEEP)
            c.put(round(mid - half), H - 1 - j, FERN_DARK)
    return c


# ---- Champignonnière: at the foot of giant toadstools, an alley of them going off into the dusk ----

DUSK = [(150, 206, 172), (104, 168, 158), (68, 128, 140), (42, 92, 118), (28, 62, 94), (22, 42, 74)]
HAZE = (74, 134, 142)
CAP = [(255, 150, 116), (244, 92, 76), (226, 62, 62), (206, 48, 60), (170, 34, 60), (124, 26, 60), (82, 20, 54)]
CAP_FAR = [(150, 144, 214), (112, 108, 192), (84, 86, 170), (64, 70, 148), (50, 58, 128), (40, 48, 110), (32, 40, 94)]
SPOT = [(255, 252, 236), (250, 232, 214), (214, 182, 190), (158, 122, 156)]
GILLS = [(255, 226, 196), (232, 184, 168), (180, 128, 142), (120, 80, 118)]
FOOT = [(255, 250, 232), (240, 222, 204), (208, 184, 184), (156, 134, 160), (104, 88, 130)]
FLOOR = [(166, 204, 108), (112, 166, 92), (70, 126, 86), (44, 92, 80), (32, 68, 74)]
NIGHT = (18, 34, 62)
SPORE, LAMP, LAMP_LIT, LAMP_DARK = (255, 230, 150), (92, 214, 232), (214, 252, 250), (48, 146, 190)
UNDER_CAP = (108, 74, 122)


def toadstool(c, cx, rim, rx, ry, foot, base, air=0.0, spots=()):
    """A giant toadstool seen from below: its dome, the gills under it running in to the stem, a skirt, a bulb in the grass.
    `air` (0-1) fades it into the distance. A spot is (across, up, size), -1 to 1 on the dome."""
    cap, gills, stem, white = (haze(ink, HAZE, air) for ink in (CAP_FAR if air else CAP, GILLS, FOOT, SPOT))
    below = ry * .27
    ball(c, cx, rim, rx, ry, cap, .3, y1=round(rim), gain=1.35, dim=.2)
    for u, v, size in spots:                                          # spots lie on the dome: narrower towards its edge
        n = math.sqrt(max(.05, 1 - u * u - v * v))
        x0, y0, wide, tall = cx + u * rx, rim - v * ry, max(.7, size * max(.45, n)), max(.6, size * .72 * max(.6, math.sqrt(1 - v * v * .7)))
        ball(c, x0, y0, wide, tall, white, 0, y1=round(rim - 1), gain=.8)
    for y in range(math.floor(rim - below), math.ceil(rim + below) + 1):   # the underside
        for x in range(math.floor(cx - rx), math.ceil(cx + rx) + 1):
            u, v = (x - cx) / (rx + .2), (y - rim) / (below + .2)
            d = math.hypot(u, v)
            if d <= 1:
                across = u / math.sqrt(max(.04, 1 - v * v * .9))            # gills: ribs from the front edge to the back, bowed like the rim
                blade = (x - round(cx)) % 3 == 0
                value = .95 - .42 * (across + 1) / 2 - (.3 if blade else 0) - (.3 if v < -.45 else 0)
                c.put(x, y, cap[4] if d > .9 and v < .1 else tone(gills, value))
    top = round(rim + below * .1)                                     # the stem: slim under the cap, swelling into its bulb
    def wide(y):
        k = (y - top) / (base - top)
        return foot * (.62 + .3 * k * k) + foot * .5 * math.sin(math.pi * min(1, max(0, (k - .6) / .5)))
    pillar(c, lambda y: cx - wide(y), lambda y: cx + wide(y), top, base, stem, 0)
    dark = rim + below + foot * .4                                     # in the cap's shadow, less and less
    for y in range(top, round(dark) + 1):
        for x in range(round(cx - wide(y)), round(cx + wide(y)) + 1):
            c.mix(x, y, UNDER_CAP, (1 - air) * (.5 if y < dark - foot * .5 else .22))
    if foot > 2:
        at = round(dark + 1)                                          # the ring left by its veil, hanging in a curve
        half = wide(at) + 1.2
        for x in range(round(cx - half), round(cx + half) + 1):
            u = (x - cx) / half
            y = at + round(1.8 * (1 - u * u))
            for j in range(2 + (x % 4 == 1)):
                c.put(x, y + j, tone(stem, 1.02 - .4 * (u + 1) - .1 * j))
            c.mix(x, y + 2 + (x % 4 == 1), UNDER_CAP, .4)
        for u, k in ((-.5, .8), (.1, .74), (.5, .84), (-.15, .9)):        # rough scales on the bulb
            y = round(top + (base - top) * k)
            c.box(round(cx + u * wide(y)), y, round(cx + u * wide(y)) + 1, y, stem[3])


@still
def _alley():
    c = Canvas()
    for y in range(H):
        for x in range(W):
            d = math.hypot((x - 48) / 1.9, (y - 27) / 1.05) + 1.1 * math.sin(x / 5) + .8 * math.sin(y / 3 + x / 11)
            c.put(x, y, tone(DUSK, 1.04 - d / 29))
    for cx, rim, rx, ry, foot, air in ((44, 21, 3.5, 3, .6, .82), (53, 20, 4, 3.4, .7, .8), (38, 18, 5, 4, .9, .66), (60, 17, 6, 5, 1, .62)):
        toadstool(c, cx, rim, rx, ry, foot, 28, air)
    ground(c, lambda x: 27.4 + .7 * math.sin(x / 7), FLOOR, HAZE, 21, seed=31,
           light=lambda x, y: .2 - .62 * max(0, abs(x - 48) - 16 - (43 - y) * .5) / 26)
    for cx, rim, rx, ry, foot, base, air, spots in (
            (29, 15, 9, 8, 1.7, 31, .34, ((-.45, .5, 1.6), (.2, .65, 1.6), (.55, .25, 1.3), (-.1, .2, 1.2))),
            (68, 14, 9, 8, 1.7, 31, .34, ((-.5, .4, 1.6), (0, .7, 1.7), (.5, .4, 1.5), (.05, .2, 1.1)))):
        shade(c, cx + 5, base + .4, 8, 1.1, NIGHT, .4, 1)
        toadstool(c, cx, rim, rx, ry, foot, base, air, spots)
    shade(c, 93, 38.6, 14, 1.8, NIGHT, .4, 1)
    toadstool(c, 86, 17, 19, 15, 4.8, 39, 0, ((-.62, .42, 3), (-.18, .72, 3.2), (.3, .45, 3.4), (-.3, .2, 2), (.62, .2, 2.4), (.1, .15, 1.6)))
    shade(c, 17, 41.4, 14, 1.8, NIGHT, .4, 1)
    toadstool(c, 7, 13, 23, 17, 6, 42, 0, ((-.2, .6, 3.6), (.3, .55, 3.4), (.02, .2, 2.6), (.6, .22, 2.8), (.75, .5, 2), (-.3, .2, 2)))
    return c


def champignonniere(f):
    """Golden spores drift up from under the caps, small blue mushrooms glow and dim and light the grass."""
    c = _alley()
    lamps = ((24, 42, 4), (30, 37, 3), (26, 33, 2), (73, 42, 4), (67, 37, 3), (71, 33, 2))
    for i, (x, base, size) in enumerate(lamps):                          # their light, on the ground around them first
        glow = .5 + .25 * round(swing(f, 5 * i) * 1.4)
        reach = size * 1.9
        for v in range(round(base - reach * 1.2), min(H, round(base + reach * .7)) + 1):
            for u in range(round(x - reach * 1.7), round(x + reach * 1.7) + 1):
                d = math.hypot((u - x) / 1.7, (v - base + size * .4) * (1.2 if v > base else .9))
                if d < reach:
                    c.mix(u, v, LAMP, (.42 if d < reach * .5 else .2) * glow)
    for i, (x, base, size) in enumerate(lamps):
        on = swing(f, 5 * i) > -.3
        rows = {2: [".l.", "lmd", ".s.", ".s."], 3: ["..l..", ".lmm.", "lmmdd", "..s..", "..s.."],
                4: ["..llm..", ".llmmd.", "lmmmmdd", "..ws...", "...s...", "...s..."]}[size]
        c.stamp(rows, x - len(rows[0]) // 2, base - len(rows) + 1, {"l": LAMP_LIT if on else LAMP, "m": LAMP, "d": LAMP_DARK, "w": FOOT[0], "s": FOOT[1]})
    for cx, base, rx in ((15, 42, 4.4), (81, 41, 3.8)):                   # two young ones, by their parents
        shade(c, cx + 3, base, rx, .8, NIGHT, .45, 1)
        toadstool(c, cx, base - round(rx * 1.05), rx, rx * .95, rx * .32, base, 0, ((-.4, .5, 1.1), (.35, .45, 1)))
    for i, (x, y, rise) in enumerate(((24, 31, 10), (19, 27, 9), (30, 25, 8), (69, 32, 9), (74, 30, 8), (66, 26, 9), (31, 34, 9), (79, 34, 7), (17, 33, 8), (38, 12, 6), (59, 11, 6), (64, 7, 5), (44, 8, 5), (53, 6, 4))):
        u = along(f, 7 * i)                                             # spores
        c.mix(x + round(.8 * math.sin(6.28 * u + i)), y - round(rise * u), SPORE, .95 * math.sin(math.pi * u))
    return c


# ---- Jardin de bambou: canes near and far, raked sand running off, a stone lantern, a spout --------

JADE = [(236, 244, 196), (206, 230, 180), (170, 208, 166), (130, 180, 150), (94, 150, 136)]
JADE_AIR = (190, 220, 178)
CANE = [(222, 240, 134), (170, 214, 92), (112, 174, 78), (66, 130, 78), (38, 88, 72)]
CANE_NODE = (240, 248, 190)
MOSSY = [(190, 214, 98), (136, 184, 80), (88, 142, 72), (54, 104, 66), (36, 76, 62)]
SAND = [(255, 248, 222), (238, 226, 192), (212, 196, 160), (176, 158, 132)]
STONE = [(224, 226, 230), (182, 186, 200), (138, 142, 164), (98, 100, 130), (62, 62, 92)]
DRY = [(250, 228, 158), (222, 184, 108), (178, 132, 80), (120, 82, 62)]
FLAME, FLAME_LIT, GLOW = (255, 186, 78), (255, 244, 186), (255, 214, 130)
WATER, WATER_LIT, WATER_DARK = (122, 198, 216), (228, 250, 250), (66, 134, 164)
CANE_LIT, CANE_MID, CANE_SHADE = CANE[0], CANE[2], CANE[3]
DEEP_GREEN = (22, 56, 58)


def cane(c, x, w, joint, ramp, base=H - 1, gap=10):
    """A bamboo stalk, round, from the top down to row `base`; at each joint a pale ring over a dark one."""
    pillar(c, lambda y: x, lambda y: x + w - 1, 0, base, ramp, 0)
    for y in range(joint - gap, base, gap):
        for i in range(w):
            sag = 1 if w > 3 and 0 < i < w - 1 else 0                    # it goes round: lower in the middle
            c.put(x + i, y + sag, blend(ramp[0], CANE_NODE, .6) if i < w * .6 else ramp[1])
            c.put(x + i, y + sag + 1, ramp[-1] if i > w * .3 else ramp[-2])


def blades(c, x, y, way, f, phase):
    """A spray of three leaves from a joint, its tips stirring."""
    down = lit(f, phase, 8)
    for i, (n, slope, ink) in enumerate(((7, .3, CANE_LIT), (6, .8, CANE_MID), (4, 1.3, CANE_SHADE))):
        for s in range(n):
            c.put(x + way * s, y + round(slope * s) + (down and s > n - 3), ink)
            if 0 < s < n - 2:
                c.put(x + way * s, y + 1 + round(slope * s), ink)


@still
def _garden():
    c = Canvas()
    for y in range(H):
        for x in range(W):
            d = math.hypot((x - 48) / 1.9, (y - 25) / 1.1) + math.sin(x / 4) + .8 * math.sin(y / 4)
            c.put(x, y, tone(JADE, 1.04 - d / 27))
    for deep, stalks in ((.78, ((22, 1), (27, 1), (33, 1), (38, 1), (43, 1), (52, 1), (57, 1), (61, 1), (66, 1), (73, 1), (80, 1))),
                         (.55, ((24, 2), (31, 2), (64, 2), (69, 2), (86, 2))),
                         (.3, ((17, 3), (27, 3), (79, 3)))):
        for x, w in stalks:
            cane(c, x, w, 3 + x * 7 % 9, haze(CANE, JADE_AIR, deep), 28 if deep > .7 else 29, 7 if deep > .7 else 9 if deep > .4 else 11)
    ground(c, lambda x: 27.2 + .8 * math.sin(x / 6), MOSSY, JADE_AIR, 20, patch=9, seed=17,
           light=lambda x, y: .12 - .6 * max(0, abs(x - 48) - 24) / 26)
    for y in range(29, H):                                            # the raked sand: furrows running off, and rings round our guest
        for x in range(W):
            u, v = spot(x, y, 20)
            half = (31 + 2 * math.sin(v / 9)) * math.sqrt(max(0, 1 - (max(0, v - 44) / 34) ** 2))
            if abs(u) > half:
                continue
            ring = math.hypot(u, (v - 35.5) * 1.55)
            wave = math.sin(ring / 3.4 * 2 * math.pi / 1.6) if ring < 19 else math.sin(u / 4.6 * 2 * math.pi)
            edge = half - abs(u)
            value = .74 + .3 * wave * min(1, (y - 27) / 9) - (.45 if edge < 1.6 else 0) - .004 * u
            c.put(x, y, tone(haze(SAND, JADE_AIR, max(0, .45 - (y - 29) * .05)), value))
    for x, y, r in ((36, 29.4, 1.4), (62, 29.2, 1.4), (66, 30, 1.8)):          # stones along the back
        shade(c, x + 1.4, y + r * .7, r * 1.3, .5, DEEP_GREEN, .45)
        ball(c, x, y, r * 1.35, r, haze(STONE, JADE_AIR, .22), 0, y1=round(y + r * .7))
    return c


def _lantern(c, x, base):
    """A stone lantern, three of its six sides to us: the left one lit, the right one in shade, its roof over them."""
    shade(c, x + 6, base, 11, 1.8, DEEP_GREEN, .5, 1)
    def block(y0, y1, a, b, top=None):
        """Rows `y0`-`y1`, half as wide as `a` at the top and `b` at the bottom, in three faces; `top` lights its upper edge."""
        for y in range(y0, y1 + 1):
            half = a + (b - a) * (y - y0) / max(1, y1 - y0)
            for u in range(round(x - half), round(x + half) + 1):
                k = (u - x) / max(.5, half)
                ink = STONE[1 if k < -.45 else 2 if k < .5 else 3]
                c.put(u, y, STONE[0 if k < .5 else 1] if top and y == y0 else ink)
    block(base - 2, base, 6.5, 7, True)                                 # its foot, its shaft, the table
    block(base - 4, base - 3, 4.6, 5, True)
    pillar(c, lambda y: x - 2.6, lambda y: x + 2.6, base - 12, base - 5, STONE, 0)
    c.box(x - 3, base - 9, x + 3, base - 9, STONE[1])
    c.box(x + 1, base - 9, x + 3, base - 9, STONE[3])
    block(base - 14, base - 13, 7.4, 5.4, True)
    block(base - 21, base - 15, 5, 5)                                   # the fire box
    c.box(x - 2, base - 20, x + 2, base - 16, FLAME)
    c.box(x + 4, base - 19, x + 4, base - 16, blend(FLAME, STONE[3], .35))
    c.box(x - 4, base - 19, x - 4, base - 16, FLAME)
    c.box(x - 5, base - 22, x + 5, base - 22, STONE[4])                    # under the eaves
    for j, half in enumerate((1.4, 2.4, 3.8, 5.6, 7.6, 9)):                # the roof, its eaves turning up
        y = base - 28 + j
        for u in range(round(x - half), round(x + half) + 1):
            k = (u - x) / half
            lift = 1 if j == 5 and abs(k) > .82 else 0
            c.put(u, y - lift, STONE[0 if k < -.5 and j < 5 else 1 if k < -.1 else 2 if k < .5 else 3] if j < 5 else STONE[2 if k < .3 else 3])
    ball(c, x, base - 30, 1.6, 1.8, STONE, 0)
    for u, y in ((-5, -24), (-4, -24), (-6, -23), (-5, -23), (-2, -26), (3, -24), (4, -23)):          # moss on it
        c.put(x + u, base + y, MOSSY[1 if u < 0 else 2])


def jardin_bambou(f):
    """Water trickles from the bamboo spout into its basin, the lantern's flame flickers, the leaves stir, one comes down."""
    c = _garden()
    shade(c, 24, 40, 14, 2, DEEP_GREEN, .45, 1)
    _lantern(c, 74, 39)
    flick = (0, 1, 0, -1, 1, 0, -1, 0)[f // 2]
    c.box(73, 20 - (flick > 0), 75, 22, FLAME_LIT)
    for y in range(8, 43):                                            # its light, on the air and on the sand
        for x in range(56, 93):
            d = math.hypot(x - 74, (y - 21) * 1.05)
            if d < 13 + flick and c.px[x, y][:3] not in (FLAME, FLAME_LIT):
                c.mix(x, y, GLOW, .3 if d < 8 + flick else .15)
            elif y > 31 and math.hypot((x - 68) / 2.4, y - 37) < 3.4 + flick * .5:
                c.mix(x, y, GLOW, .3)
    pillar(c, lambda y: 11, lambda y: 13, 21, 38, DRY, 0)                   # the spout, of dry bamboo, on its post
    c.box(10, 23, 14, 23, DRY[3])
    c.box(10, 26, 14, 26, DRY[3])
    for s in range(13):
        y = 23 + round(s * .3)
        for j, ink in enumerate((DRY[0], DRY[1], DRY[1], DRY[2])):
            c.put(12 + s, y + j, ink)
    c.box(25, 26, 25, 29, DRY[0])
    c.box(25, 27, 25, 28, DRY[3])
    for y in range(34, 42):                                           # the basin, a hollowed round stone
        half = 9.4 - .9 * ((y - 36) / 5) ** 2 if y > 35 else 9.4
        for x in range(round(23 - half), round(23 + half) + 1):
            if y > 41 - 2.4 * ((x - 23) / 9.4) ** 4:
                continue
            c.put(x, y, tone(STONE, .95 - .85 * (x - 23 + half) / (2 * half) - .04 * (y - 34) + (noise(x / 2, y / 1.5, 6) - .5) * .3))
    for y in range(32, 37):
        for x in range(12, 35):
            d = math.hypot((x - 23) / 9.8, (y - 34) / 2.3)
            if d <= 1:
                c.put(x, y, STONE[0 if x < 26 else 1] if d > .8 else WATER_DARK if y < 34 and d > .5 else WATER)
    ring = f % 8 / 7
    for x in range(14, 34):                                           # rings spreading on its water
        for y in range(33, 36):
            d = math.hypot((x - 26) / 6, (y - 34) / 1.4)
            if abs(d - .25 - ring) < .16 and math.hypot((x - 23) / 9.8, (y - 34) / 2.3) < .8:
                c.put(x, y, WATER_LIT)
    for y in range(29, 35):                                           # and the water falling into it
        c.put(26, y, WATER_LIT if (y - f) % 4 < 2 else WATER)
        if (y - f) % 8 == 3:
            c.put(27, y, WATER_LIT)
    for x, w, joint in ((14, 3, 8), (84, 3, 4)):                          # canes: behind, then right against us
        cane(c, x - 10 if x < 48 else x + 3, w, joint, haze(CANE, JADE_AIR, .16), 37)
    shade(c, 6, 42, 9, 1.6, DEEP_GREEN, .5, 1)
    cane(c, -2, 7, 5, CANE, H - 1, 13)
    cane(c, 90, 8, 9, CANE, H - 1, 13)
    for i, (x, y, way) in enumerate(((5, 5, 1), (7, 10, 1), (5, 17, 1), (12, 0, 1), (89, 9, -1), (86, 3, -1), (89, 21, -1), (80, 0, -1))):
        blades(c, x, y, way, f, 5 * i)
    u = along(f, 6)                                                      # a leaf
    x, y = 61 + round(1.8 * math.sin(4 * math.pi * u)), round(-2 + 38 * u)
    c.put(x, y, CANE_MID)
    c.put(x + (1 if lit(f, 0, 8) else -1), y + 1, CANE_SHADE)
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"foret": (), "sous_bois": (), "champignonniere": (LAMP, LAMP_LIT), "jardin_bambou": (FLAME, FLAME_LIT)}
PLACES = {"foret": foret, "sous_bois": sous_bois, "champignonniere": champignonniere, "jardin_bambou": jardin_bambou}
