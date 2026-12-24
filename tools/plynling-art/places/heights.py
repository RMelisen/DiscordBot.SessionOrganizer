"""Up high: on a cloud, on a hilltop at dawn, under a rainbow."""
import math

from places.depth import LIGHT, ball, blend, ground, haze, noise, pillar, shade, table, tone
from places.groves import fir, tufts
from places.kit import H, W, Canvas, along, lit, still, swing


def sky(c, ramp, rows, wave=1.0):
    """The sky from the top (the ramp's last colour) to row `rows` (its first), its bands uneven: no row is one colour."""
    for y in range(H):
        for x in range(W):
            c.put(x, y, tone(ramp, (y + wave * (1.2 * math.sin(x / 9 + y / 6) + .8 * math.sin(x / 3.7))) / rows))


def sun(c, cx, cy, r, disc, glow, steps, breath):
    """A round sun in a glow of a few steps ((reach, strength), widest first), each a little wider with `breath`."""
    for y in range(H):
        for x in range(W):
            d = math.hypot(x - cx, y - cy)
            for reach, strength in reversed(steps):
                if d < r + reach + breath * reach / 9:
                    c.mix(x, y, glow, strength)
                    break
    for y in range(math.floor(cy - r), math.ceil(cy + r) + 1):
        for x in range(math.floor(cx - r), math.ceil(cx + r) + 1):
            if math.hypot(x - cx, y - cy) <= r + .2:
                c.put(x, y, tone(disc, .5 - (y - cy) / r * .5))


# ---- Ciel: on a great cloud over a sea of them, the sun, two balloons -----------------------------

BLUE = [(222, 238, 246), (184, 220, 246), (146, 198, 240), (110, 172, 232), (80, 146, 220), (58, 120, 204)]      # horizon to top
BLUE_AIR = (176, 212, 242)
PUFF = [(255, 255, 250), (246, 248, 252), (222, 232, 248), (190, 206, 238), (154, 174, 220), (124, 144, 200)]
SUN, SUN_GLOW = [(255, 255, 236), (255, 246, 190), (255, 226, 136)], (255, 250, 214)
CLOTH = [[(255, 150, 122), (236, 92, 84), (190, 56, 74), (132, 36, 66)], [(255, 250, 228), (246, 228, 192), (212, 186, 168), (158, 132, 146)]]
FAR_CLOTH = [[(255, 224, 128), (246, 184, 84), (206, 136, 78)], [(255, 250, 232), (236, 222, 206), (196, 182, 186)]]
BASKET = [(226, 178, 116), (180, 124, 80), (124, 78, 62)]
FIRE = (255, 222, 118)


def balloon(c, cx, cy, r, cloths, burning):
    """A hot-air balloon, its gores round it, narrowing to its mouth; the basket hangs under."""
    for y in range(math.floor(cy - r), math.ceil(cy + r * 1.3) + 1):
        v = (y - cy) / r
        half = r * (math.sqrt(max(0, 1 - v * v)) if v < .45 else .89 - (v - .45) * .82)
        for x in range(round(cx - half), round(cx + half) + 1):
            u = (x - cx) / max(.6, half)
            gore = math.floor((math.asin(max(-1, min(1, u))) / math.pi + .5) * 6.98) % 2
            light = .62 + .62 * (u * LIGHT[0] * half / r + min(1, v) * LIGHT[1]) + .18 * math.sqrt(max(0, 1 - u * u))
            c.put(x, y, tone(cloths[gore], light))
    y, half = round(cy + r * 1.3), max(1, round(r * .22))
    if burning:
        c.put(round(cx), y + 1, FIRE)
    if r > 4:
        for side in (-half, half):
            c.box(round(cx) + side, y + 1, round(cx) + side, y + 2, BASKET[2])
        c.box(round(cx) - half, y + 3, round(cx) + half, y + 3, BASKET[0])
        c.box(round(cx) - half, y + 4, round(cx) + half, y + 5, BASKET[1])
        c.box(round(cx) + half, y + 3, round(cx) + half, y + 5, BASKET[2])
    else:
        c.box(round(cx), y + 1, round(cx), y + 1, BASKET[1])
        c.box(round(cx) - half + 1, y + 2, round(cx) + half, y + 2, BASKET[2])


def bank(c, y, r, step, ramp, seed, lift=lambda i: 0, x0=-4, x1=W + 4, wide=1.3, dim=.0):
    """A row of puffs of about `r`, uneven, one behind the other from the sides."""
    n = round((x1 - x0) / step)
    for i in sorted(range(n + 1), key=lambda i: noise(i * 1.7, 3, seed + 1)):
        k = r * (.72 + .56 * noise(i * 1.3, 1, seed))
        ball(c, x0 + i * step + (noise(i * 1.9, 2, seed) - .5) * step * .7, y + lift(i) + (r - k) * .8, k * wide, k, ramp, .3, gain=1.25, dim=dim)


@still
def _heavens():
    c = Canvas()
    sky(c, BLUE, 24)
    for x, y, n in ((36, 3, 12), (56, 6, 7), (28, 8, 5)):                    # high wisps
        c.box(x, y, x + n, y, blend(BLUE[3], PUFF[1], .35))
        c.box(x + 2, y + 1, x + n + 3, y + 1, blend(BLUE[3], PUFF[1], .2))
    return c


def ciel(f):
    """The sea of clouds heaves, each row in its turn, the far ones less; the balloons rise and sink, the big one's burner flares;
    the sun's glow breathes. The top of the cloud it stands on stays still."""
    c = _heavens()
    sun(c, 15, 8, 5.2, SUN, SUN_GLOW, ((14, .12), (8, .24), (3.6, .5)), round(swing(f)))
    bank(c, 25, 1.8, 5, haze(PUFF, BLUE_AIR, .6), 3, wide=2)
    bob = round(1.3 * swing(f, 9))
    balloon(c, 68, 16 + bob, 2.9, FAR_CLOTH, False)
    for x, y, r in ((-3, 14, 4), (2, 16.4, 3), (-1, 22, 6.4), (7, 20.4, 4.2), (12, 23.6, 3.6), (3, 27, 6.4), (11, 28, 4.8), (18, 29.4, 3.4)):      # a tower of cloud on the left
        ball(c, x, y + (r < 6 and lit(f, 4, 8)), r * 1.12, r, haze(PUFF, BLUE_AIR, .2), .3, gain=1.3)
    bank(c, 27.4, 2.7, 7.4, haze(PUFF, BLUE_AIR, .42), 11, lambda i: lit(f, 2 + 3 * (i % 3), 8) * .8, wide=1.9)
    bank(c, 31.4, 4, 10, haze(PUFF, BLUE_AIR, .22), 17, lambda i: lit(f, 7 + 4 * (i % 3), 8), wide=1.7)
    for y in range(33, H):                                            # deep blue under them, then one more row, in the shade of its own cloud
        for x in range(W):
            c.mix(x, y, BLUE[4], min(.5, .16 * (y - 32)))
    bank(c, 37.4, 3.6, 9, haze(PUFF[1:], BLUE[2], .42), 23, lambda i: lit(f, 1 + 5 * (i % 3), 8), wide=1.6, dim=.12)
    bob = round(1.6 * swing(f, 3))
    balloon(c, 82, 13 + bob, 8.4, CLOTH, f in (4, 5, 6, 12, 13))
    for x, y, r in ((20, 38.6, 3.8), (76, 38.8, 3.6), (28, 37.6, 3.8), (68, 37.8, 3.6), (36, 37.2, 3.6), (61, 37.4, 3.6), (43, 37, 3.4), (53, 37, 3.6)):       # its own cloud: the far edge,
        ball(c, x, y, r * 1.5, r, PUFF, .3, gain=1.15, dim=.02)
    for y in range(36, H):                                            # its soft top, dimpled,
        for x in range(16, 81):
            if abs(x - 48) < 31 - (y - 40) ** 2 * .25:
                c.put(x, y, tone(PUFF, .8 - .05 * (y - 36) - .26 * (x - 44) / 34 + (noise(x / 7, y / 2.4, 5) - .5) * .8))
    for i, (x, y, r) in enumerate(((9, 41.6, 4.6), (87, 42, 4.4), (17, 43.4, 4.6), (79, 43.6, 4.6), (26, 45, 4.4), (70, 45, 4.4), (35, 46, 4), (61, 46, 4), (43, 46.6, 3.6), (52, 46.6, 3.8))):       # and round puffs along its near edge
        ball(c, x, y + (i < 4 and lit(f, 5 * i, 8)) * .7, r * 1.3, r, PUFF, .3, gain=1.35, dim=.14)
    for x, y, r in ((-2, 43, 7), (98, 44, 7)):                             # wisps against us, cut by the frame
        ball(c, x, y - lit(f, x, 8) * .8, r * 1.2, r, haze(PUFF, PUFF[1], .3), .2, gain=1.1)
    c.stamp([".aa.aa.", "a..b..a"] if lit(f, 0, 8) else ["a.....a", ".aa.aa.", "...b..."], 55, 9, {"a": PUFF[0], "b": PUFF[3]})       # gulls
    c.stamp(["a.a", ".a."] if lit(f, 9, 8) else ["...", "aaa"], 63, 6, {"a": PUFF[0]})
    return c


# ---- Aurore: a huge sun coming up over purple ridges, a river, a wind-bent pine ------------------

DAWN = [(255, 226, 184), (255, 198, 168), (248, 164, 164), (222, 132, 170), (178, 108, 172), (128, 88, 160)]      # horizon to top
DAWN_AIR, MIST = (240, 164, 190), (255, 200, 206)
RISING, RISING_GLOW = [(255, 253, 226), (255, 240, 184), (255, 214, 142), (255, 184, 122)], (255, 232, 180)
RIDGE = [(255, 190, 160), (206, 122, 158), (150, 88, 150), (106, 64, 132), (70, 44, 104), (46, 30, 78)]
TURF_DAWN = [(255, 190, 150), (228, 130, 140), (172, 92, 136), (118, 66, 122), (78, 46, 98), (50, 32, 76)]
NEEDLES = [(255, 176, 150), (190, 100, 134), (122, 66, 122), (78, 46, 100), (48, 32, 74), (30, 22, 54)]
BARK = [(255, 178, 142), (176, 96, 116), (110, 62, 96), (66, 40, 74), (40, 26, 54)]
WATER = [(255, 250, 222), (255, 224, 200), (250, 188, 196), (206, 140, 190), (150, 98, 160)]
BLOOM, BLOOM_SHADE, BLOOM_DARK, HEART = (255, 214, 220), (250, 156, 184), (204, 98, 148), (255, 226, 130)
RIVER = ((25, 31), (26, 34), (27, 34.4), (28, 31.5), (29, 27), (30, 24), (31, 23.4), (32, 26), (33, 31), (34, 37), (36, 47))        # row, middle


def ridge(c, top, bottom, air, seed, steep=1.0):
    """A mountain range: its slopes facing the sun lit, their gullies dark, mist rising from its foot."""
    ramp = haze(RIDGE, DAWN_AIR, air)
    for x in range(W):
        start = top(x)
        for y in range(round(start), bottom + 1):
            down = y - start
            slope = top(x + 1.5) - top(x - 1.5) + (noise((x - down * .7) / 2.6, y / 7, seed) - .5) * 1.9 * steep      # falling to the right: away from the sun
            light = .42 - .34 * slope + (.3 if down < 1 else 0) - .004 * abs(x - 22)
            c.put(x, y, tone(ramp, light))
            c.mix(x, y, MIST, max(0, min(.8, 1 - (bottom - y) / 5)) * .8)


@still
def _dawn():
    c = Canvas()
    sky(c, DAWN, 23)
    return c


@still
def _ridges():
    """The land, on a canvas of its own: what it leaves black is sky."""
    c = Canvas()
    ridge(c, lambda x: 19.4 + 2.2 * math.sin(x / 7.3 + 1) + 1.3 * math.sin(x / 2.9), 25, .62, 3, .6)
    ridge(c, lambda x: 21.6 + 2.6 * math.sin(x / 10 + 3.1) + 1.2 * math.sin(x / 3.7 + 1) - 4 * math.exp(-((x - 70) / 11) ** 2), 28, .42, 5, .8)
    for y in range(24, 37):                                           # the valley's floor, paler where it is far
        for x in range(W):
            c.put(x, y, tone(haze(TURF_DAWN, DAWN_AIR, max(.1, .62 - (y - 24) * .06)), .44 + .14 * math.exp(-((x - 28) / 18) ** 2) + (noise(x / 9, y / 1.4, 2) - .5) * .3))
    for y in range(25, 37):                                           # its river, catching the sky
        mid, half = table(RIVER, y), 1 + (y - 25) * .5
        for x in range(round(mid - half) - 1, round(mid + half) + 2):
            k = (x - mid) / half
            c.put(x, y, tone(WATER, .98 - .26 * abs(k) - .018 * abs(x - 26)) if abs(k) < 1.02 else TURF_DAWN[3])
    ridge(c, lambda x: 25 + 2 * math.sin(x / 9 + .4) + math.sin(x / 3.1) - 5 * math.exp(-((x - 2) / 9) ** 2) - 4 * math.exp(-((x - 92) / 14) ** 2) + 13 * math.exp(-((x - 36) / 19) ** 2), 32, .22, 8)
    ridge(c, lambda x: 32.6 + 1.4 * math.sin(x / 8 + 2) + .9 * math.sin(x / 2.7) + 6 * math.exp(-((x - 34) / 13) ** 4), 38, .06, 13)
    for x, y, h, w in ((17, 32.4, 5, 3), (60, 34, 5, 3), (10, 33.6, 9, 5), (69, 33, 6, 4), (64, 34, 9, 5), (3, 34, 12, 7)):   # firs on the near ridge
        fir(c, x, round(y), h + 1, w + 2, RIDGE[1:])
    ground(c, lambda x: 34 + ((x - 50) / 30) ** 2 * 1.6, TURF_DAWN, DAWN_AIR, 25, patch=15, rough=.8, seed=7,
           light=lambda x, y: .1 - (x - 20) / 190 - .02 * (y - 34) + (.34 if y < 35 + ((x - 50) / 30) ** 2 * 1.6 else 0))
    return c


def _pine(c, f):
    """An old pine bent by the wind, its flat pads of needles lit from under by the sun."""
    shade(c, 92, 42, 9, 1.2, NEEDLES[5], .5, 1)
    way = ((3, 83), (9, 85), (16, 90), (24, 89), (32, 86), (43, 90))
    thick = ((3, .6), (16, 1.6), (32, 2.4), (39, 2.8), (43, 4.4))
    pillar(c, lambda y: table(way, y) - table(thick, y), lambda y: table(way, y) + table(thick, y), 5, H - 1, BARK, 0)
    for x0, y0, x1, y1 in ((89, 20, 76, 17), (88, 28, 78, 27), (86, 11, 76, 8)):
        for i in range(21):
            x, y = x0 + (x1 - x0) * i / 20, y0 + (y1 - y0) * i / 20 - 1.4 * math.sin(i / 20 * math.pi)
            c.put(round(x), round(y), BARK[2])
            c.put(round(x), round(y) + 1, BARK[4])
    for i, (x, y, rx, ry) in enumerate(((92, 9, 8, 3), (82, 3.6, 11, 3.4), (73, 9, 8, 2.7), (95, 18, 8, 3), (75, 17, 8.6, 3), (77, 27, 6.6, 2.3))):
        stir = lit(f, 4 * i, 8) * .6
        for v in range(math.floor(y - ry - 1), math.ceil(y + ry + 1) + 1):
            for u in range(math.floor(x - rx - 1), math.ceil(x + rx + 1) + 1):
                a, b = (u - x) / rx, (v - y - (stir if u < x - rx * .4 else 0)) / ry
                if a * a + (b * (1 if b < 0 else 1.7)) ** 2 + (noise(u / 1.4, v / 1.2, i) - .5) * .7 <= 1:
                    c.put(u, v, tone(NEEDLES, .46 - .42 * a - .12 * b + (noise(u / 1.6, v / 1.1, i + 9) - .5) * .7))


def aurore(f):
    """The sun's glow breathes, mist rises between the ridges, light runs on the river, geese beat their wings, the pine and the
    flowers stir."""
    c = _dawn()
    sun(c, 24, 18, 10, RISING, RISING_GLOW, ((15, .1), (8, .24), (3, .46)), round(swing(f)))
    for x, y, n in ((36, 9, 12), (6, 5, 14), (52, 13, 10), (60, 4, 9), (2, 13, 9)):       # streaks of cloud, lit from under
        c.box(x, y, x + n, y, blend(DAWN[3], DAWN[4], .3) if y < 8 else DAWN[2])
        c.box(x + 2, y + 1, x + n - 2, y + 1, DAWN[0] if y > 8 else DAWN[1])
    land, black = _ridges(), (0, 0, 0, 255)
    for y in range(10, H):
        for x in range(W):
            if land.px[x, y] != black:
                c.px[x, y] = land.px[x, y]
    for i, (x, y, n) in enumerate(((44, 25, 15), (62, 29, 12), (18, 22, 11), (52, 22, 9), (78, 31, 12))):               # wisps of mist
        u = .5 + .5 * swing(f, 5 * i)
        for k in range(n):
            c.mix(x + k, y - round(u), MIST, (.3 + .3 * u) * math.sin(math.pi * (k + .5) / n))
            c.mix(x + k + 2, y + 1 - round(u), MIST, .2 * math.sin(math.pi * (k + .5) / n))
    for i in range(14):                                               # glints on the river
        y = 25 + i % 9
        if lit(f, 5 * i, 5):
            c.put(round(table(RIVER, y) + (noise(i * 1.7, 4, 2) - .5) * (y - 24) * .6), y, WATER[0])
    _pine(c, f)
    down = lit(f, 0, 8)
    for i, (x, y) in enumerate(((45, 4), (50, 2), (49, 7), (55, 1), (53, 9))):                        # geese
        c.stamp(["a.a", ".a."] if down != (i % 2 == 0) else ["...", "aaa"], x, y, {"a": RIDGE[4]})
    tufts(c, f, ((26, 41), (64, 38), (35, 38)), TURF_DAWN[0], TURF_DAWN[1])
    for i, (x, y, stem) in enumerate(((4, 33, 11), (12, 36, 8), (20, 39, 5), (72, 38, 5))):              # cosmos, the nearest cut by the frame
        nod = lit(f, 5 * i, 8)
        for j in range(stem + 3):
            c.put(x + (j > stem * .5), y + 2 + j, TURF_DAWN[3 if j % 3 else 2])
        c.stamp([".aa.aa.", "aaabaab", "aabhhab", ".bhhhc.", "aabhbbc", "abb.bcc", ".b..cc."] if stem > 7 else [".a.a.", "aabab", ".bhc.", "abbcc", ".b.c."],
                x - (3 if stem > 7 else 2), y - 3 + nod, {"a": BLOOM, "b": BLOOM_SHADE, "c": BLOOM_DARK, "h": HEART})
    for x, y in ((30, 35), (41, 36), (62, 40), (25, 37), (34, 41)):
        c.put(x, y, BLOOM)
        c.put(x + 1, y, BLOOM_SHADE)
    return c


# ---- Arc-en-ciel: after the rain, a great bow from a near cloud to a far one, puddles ------------

WASHED = [(255, 240, 222), (240, 226, 238), (210, 212, 242), (176, 190, 234), (142, 164, 222), (112, 138, 206)]       # horizon to top
WASHED_AIR = (206, 214, 240)
BOW = [(246, 104, 112), (255, 164, 92), (255, 226, 116), (132, 216, 132), (96, 174, 240), (164, 130, 230)]          # outside in
STORM = [(196, 200, 230), (154, 160, 204), (118, 122, 174), (88, 92, 146), (66, 68, 120)]
FRESH = [(224, 242, 134), (166, 218, 108), (104, 182, 102), (60, 142, 102), (36, 102, 96), (24, 72, 80)]
LEAF = [(214, 246, 158), (136, 208, 112), (74, 160, 100), (40, 114, 92), (24, 76, 78)]
PINK = [(255, 196, 206), (250, 132, 160), (216, 78, 126), (156, 46, 104)]
GOLD = [(255, 244, 170), (255, 212, 92), (240, 162, 62), (190, 106, 54)]
WET, WET_EDGE, DROP = (200, 218, 244), (52, 104, 104), (244, 252, 255)
PUDDLES = ((18, 39, 11, 3.2), (69, 36.4, 7, 1.5), (59, 32, 4, .7))         # centre, radii


def bow_at(x, y):
    """How far (x, y) is across the bow: 0 at its outside, 1 at its inside; it is wide on the left, close to us, narrow on the right."""
    outer = math.hypot(x - 46.5, y - 45) / 50.5
    inner = math.hypot(x - 50, y - 45) / 41
    return None if outer > 1 or inner < 1 else (1 - outer) / max(1e-6, (1 - outer) + (inner - 1))


@still
def _after_rain():
    c = Canvas()
    sky(c, WASHED, 24)
    for x, y, r in ((97, 6, 9), (86, 4, 7), (77, 1, 6), (92, 14, 6.4), (68, -1, 4.4)):            # the storm, leaving, its rain under it
        ball(c, x, y, r * 1.35, r, haze(STORM, WASHED_AIR, .12), .2, gain=1.2)
    for y in range(H):
        for x in range(W):
            if math.hypot(x - 50, y - 45) < 41:                         # the sky is brighter inside a bow
                c.mix(x, y, (255, 250, 236), .2)
            k = bow_at(x, y)
            if k is not None:
                c.mix(x, y, BOW[min(5, int(k * 6))], .86 - .0016 * max(0, x - 40))
    return c


@still
def _wet_land():
    """Hills and grass, on a canvas of its own: what it leaves black is sky."""
    c = Canvas()
    for x, y, r, wide, air in ((60, 44, 21, 1.7, .62), (30, 46, 22, 1.5, .5), (84, 46, 21.4, 1.4, .4), (4, 48, 22, 1.3, .28)):
        ball(c, x, y, r * wide, r, haze(FRESH, WASHED_AIR, air), 0, gain=1.5, dim=.06)
    for x, y, r in ((40, 25, 1.2), (44, 25.4, 1), (57, 24.4, 1.1), (76, 26, 1.8), (80, 25.6, 1.4), (15, 27, 2.2), (20, 27.4, 1.6)):          # copses
        shade(c, x + r, y + r * .8, r * 1.3, .5, FRESH[5], .3)
        ball(c, x, y, r, r, haze(LEAF, WASHED_AIR, .3), .2, gain=1.3)
    ground(c, lambda x: 28 + .8 * math.sin(x / 9 + 1), FRESH, WASHED_AIR, 23, patch=9, seed=4,
           light=lambda x, y: .14 - .4 * max(0, abs(x - 46) - 30) / 20)
    return c


def tulip(c, x, y, stem, petals, nod):
    """A tulip up close, wet: a cup of three petals on its stem, one long leaf."""
    for j in range(stem):
        c.put(x, y + 4 + j, LEAF[2])
        c.put(x + 1, y + 4 + j, LEAF[3])
    for j in range(8):
        c.put(x - 1 - round(3.4 * math.sin(j / 7 * 1.5)), y + 12 - j, LEAF[0 if j > 4 else 1])
        c.put(x - round(3 * math.sin(j / 7 * 1.5)), y + 13 - j, LEAF[2])
    c.stamp(["a..b..c", "aabbbcc", "aabbbcc", "aaabbcc", "aabbccd", ".abccd.", "..ccd.."], x - 3, y - 3 + nod, dict(zip("abcd", petals)))


def arc_en_ciel(f):
    """Light runs up the bow, the clouds at its feet swell, the last drops fall and ring in the puddles, one gathers at the tip
    of a petal."""
    c = _after_rain()
    for y in range(34):                                               # a brighter stretch going up it from both feet, gone at the top
        for x in range(W):
            k, turn = bow_at(x, y), math.atan2(45 - y, abs(x - 48)) / (math.pi / 2)
            if k is not None and turn < .78 and abs(turn - .2 - f / 16 * .7) < .07:
                c.mix(x, y, (255, 255, 250), .22)
    for y in range(9, 28):                                            # the rain, a slanting veil still falling far off
        for x in range(round(74 - (y - 9) * .4), round(90 - (y - 9) * .4)):
            if bow_at(x, y) is None and y > 15 - (x - 74):
                c.mix(x, y, STORM[2], .5 if (x * 5 + y * 2) % 13 < 2 and (y - f + x * 3) % 8 < 6 else .22)
    land, black = _wet_land(), (0, 0, 0, 255)
    for x, y, r in ((85, 24, 2.6), (95, 23, 3.4), (90, 22.4, 3.6), (81, 25.4, 1.8)):                    # the far cloud
        ball(c, x, y - lit(f, x, 8) * .7, r * 1.3, r, haze(PUFF, WASHED_AIR, .3), .3, gain=1.2)
    for y in range(18, H):
        for x in range(W):
            if land.px[x, y] != black:
                c.px[x, y] = land.px[x, y]
    for i, (x, y, r) in enumerate(((-3, 26, 6), (13, 29.4, 3.6), (4, 27.5, 5.4), (9, 30, 4), (0, 31.4, 4), (18, 31, 2.2))):               # the near one
        ball(c, x, y - (i % 2 and lit(f, 3 * i, 8)) * .8, r * 1.3, r, PUFF, .3, y1=33, gain=1.25)
    shade(c, 10, 34, 13, .8, FRESH[4], .45)
    for px, py, rx, ry in PUDDLES:                                      # the puddles: the sky and the bow upside down
        for y in range(math.floor(py - ry), math.ceil(py + ry) + 1):
            for x in range(math.floor(px - rx) - 4, math.ceil(px + rx) + 5):
                d = math.hypot((x - px - (y - py) * 1.2) / rx, (y - py) / (ry + .2))
                if d <= 1 and 0 <= x < W:
                    far_up = max(0, round(22 - (y - py + ry) * 1.9 + .7 * swing(f, 3 * y)))
                    k = bow_at(x, far_up) if rx > 9 else None
                    c.put(x, y, blend(WET, BOW[min(5, int(k * 6))], .4) if k is not None else tone(WASHED, .22 + .07 * (py + ry - y)))
                    if y < py and math.hypot((x - px - (y - 1 - py) * 1.2) / rx, (y - 1 - py) / (ry + .2)) > 1:
                        c.put(x, y, WET_EDGE)                         # its far bank, in shadow
    for px, py, rx, phase in ((18, 38, 4, 0), (26, 39, 3, 7), (72, 37, 4, 11), (66, 36, 2.6, 4)):          # drops, and the rings they make
        u = along(f, phase)
        if u < .35:
            c.put(round(px), round(py - 14 * (1 - u / .35)), DROP)
            c.put(round(px), round(py - 14 * (1 - u / .35)) - 1, blend(DROP, WASHED[3], .5))
        elif u < .7:
            reach = 1 + rx * (u - .35) / .35
            for side in (-1, 1):
                c.put(round(px + side * reach), py, DROP)
            c.box(round(px - reach * .5), py - 1, round(px + reach * .5), py - 1, blend(DROP, WASHED[2], .4))
    tufts(c, f, ((31, 36), (35, 41), (62, 40), (58, 36), (33, 32), (79, 40), (64, 43)), FRESH[0], FRESH[1])
    for i, (x, y) in enumerate(((36, 37), (61, 38), (40, 42), (56, 41), (30, 41), (66, 33), (28, 34))):          # wet grass, sparkling in turn
        if lit(f, 5 * i, 3):
            c.put(x, y, DROP)
    shade(c, 87, 43, 12, 1.6, FRESH[5], .5)
    for i, (x, y, petals) in enumerate(((92, 26, PINK), (80, 34, GOLD), (87, 31, PINK))):                    # tulips against us
        tulip(c, x, y, 20, petals, lit(f, 5 * i, 8))
    for x, y in ((91, 27), (79, 35), (86, 32), (94, 25)):
        c.put(x, y, DROP)
    u = along(f, 7)
    if u > .45:                                                       # a drop at a petal's tip, then falling
        c.put(84, round(35 + (max(0, u - .75) * 4) ** 2 * 7), DROP)
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"ciel": (*SUN, FIRE), "aurore": tuple(RISING[:3]), "arc_en_ciel": ()}
PLACES = {"ciel": ciel, "aurore": aurore, "arc_en_ciel": arc_en_ciel}
