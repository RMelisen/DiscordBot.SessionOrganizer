"""Three that lean in over the Plynling: the cherry in flower, the red gate on the water, the avenue in autumn."""
import math

from places.depth import ball, blend, ground, haze, noise, pillar, shade, table, tone
from places.groves import tufts
from places.heights import sky, sun
from places.kit import H, W, Canvas, along, lit, still, swing


def limb(c, points, ramp, lit_side=-1):
    """A branch through (x, y, half width) points: rounded, its light on top."""
    for (x0, y0, r0), (x1, y1, r1) in zip(points, points[1:]):
        steps = max(2, round(math.hypot(x1 - x0, y1 - y0) * 2))
        steep = abs(y1 - y0) > abs(x1 - x0)
        for i in range(steps + 1):
            t = i / steps
            x, y, r = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, r0 + (r1 - r0) * t
            for k in range(round(-r), round(r) + 1):
                value = .56 - .4 * k / max(.6, r) + (noise(x / 2, y / 3 + k, 31) - .5) * .3
                c.put(round(x + (k if steep else 0)), round(y + (0 if steep else k)), tone(ramp, value))


def clump(c, cx, cy, rx, ry, ramp, seed, dense=1.0):
    """A mass of blossom or leaves: many small tufts in a ball, light on the upper left, holes near its edge."""
    for y in range(math.floor(cy - ry), math.ceil(cy + ry) + 1):
        for x in range(math.floor(cx - rx), math.ceil(cx + rx) + 1):
            u, v = (x - cx) / rx, (y - cy) / ry
            d = math.hypot(u, v) + (noise(x / 1.7, y / 1.5, seed) - .5) * .62
            if d < dense:
                c.put(x, y, tone(ramp, .62 - .3 * u - .4 * v + (noise(x / 1.5, y / 1.3, seed + 3) - .5) * .7))


# ---- Cerisiers: a great cherry leaning in, a lane of others going off, petals coming down ---------

SPRING = [(255, 240, 236), (240, 234, 246), (214, 226, 248), (184, 210, 244), (156, 194, 238), (130, 176, 230)]         # horizon to top
SPRING_AIR = (232, 224, 242)
BLOSSOM = [(255, 250, 252), (255, 222, 234), (250, 184, 210), (232, 138, 180), (190, 94, 150), (140, 64, 124)]
CHERRY = [(190, 140, 142), (142, 96, 112), (100, 64, 88), (68, 42, 68), (44, 28, 52)]
SPRING_GRASS = [(220, 240, 140), (170, 216, 112), (116, 180, 100), (74, 140, 96), (46, 102, 90)]
LANE = [(255, 240, 224), (244, 214, 200), (222, 182, 178), (186, 142, 156)]
LANE_MID = ((26, 53), (28, 52), (31, 49), (35, 47), (40, 48), (44, 50))             # row, middle of the lane
BRIDGE = [(255, 150, 120), (226, 76, 74), (170, 40, 62), (116, 26, 56)]
PETAL, PETAL_DARK = (255, 214, 230), (244, 160, 196)


def cherry(c, x, base, h, r, air, seed):
    """A cherry some way off: a short trunk, a wide pink head, its fallen petals round it."""
    ramp, wood = haze(BLOSSOM, SPRING_AIR, air), haze(CHERRY, SPRING_AIR, air)
    for dx in range(round(-r), round(r) + 1):
        if noise((x + dx) / 1.4, base, seed) > .4:
            c.put(x + dx, base + 1, ramp[1])
    limb(c, ((x, base, max(.4, r * .13)), (x - .1 * r, base - h * .5, max(.3, r * .1))), wood)
    clump(c, x, base - h * .68, r, h * .4, ramp, seed)
    clump(c, x - r * .3, base - h * .84, r * .6, h * .26, ramp, seed + 5)


@still
def _orchard():
    c = Canvas()
    sky(c, SPRING, 25)
    for x, y, r in ((30, 17, 2.6), (34, 16, 3.4), (39, 17.4, 2.6), (62, 9, 2), (66, 8.4, 2.8), (70, 9.4, 2)):                     # clouds
        ball(c, x, y, r * 1.5, r * .8, [(255, 255, 255), (246, 242, 252), (224, 226, 246)], 0, gain=1.2)
    for x in range(W):                                                # far hills, pink with other orchards
        h = 5.5 + 3 * math.sin(x / 17 + 1) + 1.4 * math.sin(x / 6)
        for y in range(round(27 - h), 28):
            c.put(x, y, tone(haze([BLOSSOM[2], BLOSSOM[3], SPRING_GRASS[3]], SPRING_AIR, .62), .8 - .1 * (y - 27 + h) + (noise(x / 2.4, y / 1.4, 6) - .5) * .5))
    ground(c, lambda x: 26 + .7 * math.sin(x / 7), SPRING_GRASS, SPRING_AIR, 20, patch=11, seed=4, light=lambda x, y: .1 - .1 * max(0, x - 60) / 36)
    for y in range(26, H):                                            # the lane
        mid, half = table(LANE_MID, y), .6 + (y - 25) * .78
        for x in range(round(mid - half), round(mid + half) + 1):
            c.put(x, y, tone(haze(LANE, SPRING_AIR, max(0, .5 - .05 * (y - 26))), .8 - .24 * (x - mid) / half + (noise(x / 5, y / 1.3, 9) - .5) * .4))
    for x, base, h, r, air, seed in ((47, 26, 5, 3, .62, 2), (59, 26, 5, 3, .62, 3), (42, 27, 8, 4.4, .5, 4), (64, 27, 9, 5, .46, 5), (35, 29, 13, 7, .32, 6),
                                     (73, 30, 17, 8.6, .22, 7)):
        cherry(c, x, base, h, r, air, seed)
    return c


def _bridge(c):
    """An arched red bridge: its deck of planks between two rails, a stream coming from behind it, under it, to us."""
    water = [(230, 244, 255), (166, 210, 246), (112, 170, 226), (72, 128, 196), (52, 96, 164)]
    arch = lambda x: 32.4 + 6.4 * ((x - 82) / 15) ** 2                    # the deck's near edge
    for y in range(29, H):
        mid, half = (table(((29, 95), (33, 88), (36, 83), (39, 82), (43, 80)), y), table(((29, 1), (33, 3), (36, 5.4), (39, 8), (43, 13)), y))
        for x in range(round(mid - half) - 1, round(mid + half) + 2):
            if abs(x - mid) > half:
                c.put(x, y, SPRING_GRASS[4])
                continue
            c.put(x, y, tone(water, .78 - .03 * (y - 33) - .16 * (x - mid) / half + (noise(x / 2.6, y / .9, 12) - .5) * .5 - (.45 if arch(x) < y < 39.4 else 0)))
    for x in range(66, W):
        y = round(arch(x))
        c.put(x, y - 9, BRIDGE[2])                                       # the far rail
        if x % 5 == 1:
            c.box(x, y - 9, x, y - 4, BRIDGE[3])
        c.box(x, y - 3, x, y - 1, (226, 178, 138) if x % 3 else (172, 118, 104))                                       # planks
        c.put(x, y, BRIDGE[0])
        c.put(x, y + 1, BRIDGE[1])
        c.put(x, y + 2, BRIDGE[3])
        c.put(x, y - 6, BRIDGE[0])                                       # the near rail
        c.put(x, y - 5, BRIDGE[2])
    for x in (67, 77, 87, 95):
        y = round(arch(x))
        c.box(x, y - 7, x, y + 1, BRIDGE[1])
        c.box(x + 1, y - 7, x + 1, y + 1, BRIDGE[3])
        c.box(x, y - 8, x + 1, y - 8, (255, 224, 130))


def cerisiers(f):
    """Petals come down turning, the near branch gives a little, the stream glints."""
    c = _orchard()
    _bridge(c)
    for i, (x, y) in enumerate(((78, 41), (84, 42), (88, 40), (80, 43), (74, 43))):
        if lit(f, 5 * i, 6):
            c.box(x, y, x + 2, y, (255, 255, 255))
    shade(c, 14, 41.4, 17, 2, SPRING_GRASS[4], .5, 1)
    limb(c, ((8, 43, 5), (9, 38, 3.4), (10, 31, 2.8), (13, 24, 2.6), (15, 17, 2.2), (14, 9, 1.6)), CHERRY)
    for x, y, r in ((2, 43, 2), (15, 43, 2)):                            # its roots
        ball(c, x, y, r * 2, r, CHERRY, 0)
    give = swing(f)
    limb(c, ((13, 24, 1.4), (6, 17, 1.2), (-2, 13, 1)), CHERRY)
    limb(c, ((15, 17, 1.6), (24, 11, 1.2), (36, 7 + .4 * give, .8), (50, 5 + .7 * give, .5), (60, 6 + give, .3)), CHERRY)
    limb(c, ((24, 11, .8), (29, 14, .5), (34, 15 + .5 * give, .3)), CHERRY)
    for i, (x, y, rx, ry, seed) in enumerate(((3, 6, 10, 6, 1), (16, 4, 11, 6, 2), (-1, 15, 7, 5, 3), (28, 3, 8, 4.4, 4), (40, 2, 8, 3.8, 5), (53, 2.6, 7, 3.2, 6), (62, 5, 4.4, 2.6, 7), (22, 11, 5, 3.2, 8),
                                              (33, 14, 4, 2.4, 9), (8, 12, 6, 3.6, 10))):
        dip = round(.7 * give) if x > 36 else 0
        clump(c, x, y + dip, rx, ry, BLOSSOM, seed)
    for i, (x, y) in enumerate(((26, 38), (31, 42), (22, 42), (38, 41), (57, 42), (63, 39), (68, 42), (34, 36), (60, 36), (52, 43), (43, 43), (28, 40))):       # petals already down
        c.box(x, y, x + (i % 3 > 0), y, PETAL if i % 2 else PETAL_DARK)
    for i in range(15):                                               # and those coming
        u = along(f, 7 * i)
        lane = i % 5
        x = (4, 17, 27, 68, 82)[lane] + 6 * noise(i * 1.3, 2, 8) + 2.4 * math.sin(2 * math.pi * (u + i / 7))
        y = 8 + ((i * 11) % 24) + 12 * u
        turned = lit(f, 3 * i, 8)
        if y < 42:
            c.put(round(x), round(y), PETAL)
            c.put(round(x) + (0 if turned else 1), round(y) + (1 if turned else 0), PETAL_DARK if i % 2 else PETAL)
    tufts(c, f, ((20, 43), (72, 43), (30, 33), (66, 34)), SPRING_GRASS[1], SPRING_GRASS[1])
    return c


# ---- Torii: the gate standing in the water, the sun going down through it, a causeway of stones ---

GLOW = [(255, 226, 158), (255, 190, 134), (250, 150, 128), (222, 114, 134), (170, 88, 142), (116, 70, 136)]           # horizon to top
GLOW_AIR = (248, 164, 136)
WATER = [(255, 222, 160), (244, 160, 132), (204, 112, 132), (142, 82, 134), (92, 62, 120), (60, 44, 98)]
LACQUER = [(255, 156, 96), (240, 84, 62), (196, 44, 54), (140, 28, 54), (86, 20, 48)]
KASAGI = [(120, 86, 112), (78, 52, 84), (50, 34, 62), (32, 22, 46)]
STONE = [(236, 206, 196), (190, 158, 168), (140, 114, 142), (96, 78, 116), (62, 50, 88)]
GRASS_DUSK = (58, 36, 78), (108, 58, 104)
ROPE = [(255, 246, 214), (232, 206, 164), (186, 150, 130)]
ISLE = [(255, 186, 140), (222, 124, 130), (164, 78, 128), (112, 52, 116), (72, 36, 98)]
PINE = [(214, 176, 112), (134, 134, 104), (80, 96, 100), (48, 62, 86), (34, 38, 68)]
LAMPS = ((["..a..", ".aab.", "aabbc", ".LLl.", ".LLl.", ".abc.", "..b..", ".abc."], 78, 33, .14), (["..a..", ".abc.", "..L..", "..b..", ".abc."], 66, 28, .3))          # drawing, middle, foot, haze
MOSS = [(190, 176, 104), (134, 128, 92), (88, 92, 92)]


@still
def _bay():
    c = Canvas()
    sky(c, GLOW, 24)
    return c


def _isles(c):
    """Islands, the farther the paler: folds running down them, lit on the side of the sun, mist at their foot."""
    for x0, x1, h, air, seed in ((56, 104, 8, .64, 3), (-12, 34, 7.5, .58, 9), (77, 118, 14, .3, 5)):
        ramp = haze(ISLE, GLOW_AIR, air)
        sunny = 1 if x0 + x1 < 96 else -1
        for x in range(max(0, x0), min(W, x1)):
            top = 25 - h * math.sin(math.pi * (x - x0) / (x1 - x0)) ** .8 - 1.8 * (noise(x / 2.4, 1, seed + 40) - .5)
            for y in range(round(top), 26):
                fold = noise((x - sunny * (y - top) * .4) / 4.2, (y - top) / 3.4, seed) - .5
                face = sunny * (x - (x0 + x1) / 2) / (x1 - x0)                 # turned to the sun, or away
                value = .5 + .8 * fold + .5 * face + (.26 if y == round(top) else 0) - .015 * (y - top)
                c.put(x, y, blend(tone(ramp, value), GLOW[1], .38 if y > 23 else 0))


def _pine(c, x, base, h, lean, air=0.0):
    """A pine bent by the wind: a crooked trunk, its needles in flat shelves lit on top."""
    ramp, wood = haze(PINE, GLOW_AIR, air), haze(TRUNK, GLOW_AIR, air)
    limb(c, ((x, base, h / 16), (x + lean * .7, base - h * .45, h / 22), (x + lean * .4, base - h * .9, .3)), wood)
    for t, side, r in ((.52, 1, .24), (.62, -1, .28), (.8, .7, .27), (.98, -.2, .24)):
        cx, cy = x + lean * (.8 - .3 * t) + side * h * .2, base - h * t
        ball(c, cx, cy, h * r, max(1.1, h * .12), ramp, .5, gain=1.35)


def _headland(c):
    """The shore on the left: a hump of rock with its pines, nearer than the islands, its dark lying on the water."""
    for x in range(0, 17):
        top = 30.5 - 5.5 * math.sqrt(max(0, 1 - ((x - 2) / 15) ** 2)) + 1.6 * (noise(x / 2, 1, 21) - .5)
        for y in range(round(top), 33):
            value = .74 - .11 * (y - top) + (noise(x / 2.2 - y / 5, y / 2, 22) - .5) * .8
            c.put(x, y, tone(haze(STONE, GLOW_AIR, .16), value) if y > top + 1 else tone(haze(PINE, GLOW_AIR, .16), .8 - .4 * noise(x / 1.5, 1, 6)))
    _pine(c, 13, 27, 8, 1.5, .34)
    _pine(c, 4, 26, 15, 3, .12)


def _gate(c, cx, base, half, h, thick, air=0.0):
    """A torii: two posts leaning in, two beams, the upper one curling up at its ends."""
    red, dark = haze(LACQUER, GLOW_AIR, air), haze(KASAGI, GLOW_AIR, air)
    top = base - h
    for side in (-1, 1):
        lean = lambda y: cx + side * (half - (1 if thick > 3 and y < base - h * .55 else 0))
        pillar(c, lambda y: lean(y) - thick / 2, lambda y: lean(y) + thick / 2, round(top), round(base), red, 0)
        if thick > 3:
            x = cx + side * half
            for y in range(round(base) - 5, round(base) + 1):              # the black foot of each post
                for u in range(round(x - thick / 2 - .6), round(x + thick / 2 + .6) + 1):
                    c.put(u, y, tone(dark, .8 - .7 * (u - x + thick / 2) / thick))
    over = half * 1.28
    bar = max(1, round(thick * .62))
    y0 = round(top + h * .2)
    for x in range(round(cx - half - thick * .9), round(cx + half + thick * .9) + 1):                                # the lower beam
        for j in range(bar):
            c.put(x, y0 + j, tone(red, .78 - .4 * j / bar - .2 * (x - cx) / over))
    for x in range(round(cx - over), round(cx + over) + 1):                                                    # the upper one, and its black cap
        curl = 2.6 * abs((x - cx) / over) ** 3 * thick / 4
        y = round(top - curl)
        for j in range(bar + 1):
            c.put(x, y - 1 + j, tone(red, .84 - .5 * j / bar - .2 * (x - cx) / over))
        for j in range(max(1, bar - 1)):
            c.put(x, y - 1 - bar + 1 + j, dark[0 if j == 0 else 2])
    if thick > 3:                                                     # the tablet between them
        c.box(round(cx) - 2, round(top) + bar, round(cx) + 2, y0 - 1, KASAGI[2])
        c.box(round(cx) - 1, round(top) + bar, round(cx) + 1, y0 - 1, ROPE[1])


def torii(f):
    """The water's glints come and go under the sun, the rope's papers lift, two cranes beat their wings, the lantern breathes."""
    c = _bay()
    sun(c, 48, 17, 7.6, [(255, 252, 224), (255, 240, 176), (255, 220, 140)], (255, 224, 150), ((22, .16), (16, .2), (11, .3)), swing(f))
    for x, y, w in ((8, 9, 14), (66, 13, 12), (28, 14, 8), (78, 7, 14), (2, 15, 9)):                                # bars of cloud
        for i in range(w):
            c.put(x + i, y, blend(GLOW[0], GLOW[2], .3))
            if 1 < i < w - 3:
                c.put(x + i, y + 1, GLOW[3])
    _isles(c)
    _gate(c, 48, 25.4, 3.6, 5.4, 1, .3)                                  # another gate, far out
    for y in range(25, H):                                            # the sea, the sun's road down its middle
        near = (y - 24) / 20
        for x in range(W):
            road = max(0, 1 - abs(x - 48) / (5 + 13 * near))
            wave = noise(x / (2 + 6 * near), y / (.6 + .7 * near) + .5 * swing(f, 3 * y), 14) - .5
            dark = .3 * max(0, 1 - (y - 25) / 7) * (x > 80) + .34 * max(0, 1 - (y - 32) / 6) * (x < 17)      # what the land lays on it
            c.put(x, y, tone(WATER, .74 - .66 * near + .5 * road - dark + wave * (.42 + .3 * road)))
    _headland(c)
    for i in range(26):                                               # glints at the sides
        x, y = round(94 * noise(i * 1.7, 1, 27)), round(26 + 15 * noise(i * 2.3, 2, 27))
        if abs(x - 48) > 6 + (y - 25) and lit(f, 5 * i, 6):
            c.box(x, y, x + 1 + (y > 31), y, WATER[0 if y < 31 else 1])
    for side in (-1, 1):                                              # the posts' shadows, drawn out towards us, broken by the water
        for y in range(38, H):
            x = 48 + side * (24 + 1.5 * (y - 38)) + swing(f, 5 * y)
            for u in range(round(x - 3), round(x + 4)):
                c.mix(u, y, (52, 24, 74), .72 if y % 2 else .56)
    for y in range(28, H):                                            # the causeway: slabs, wider and wider
        near = (y - 26) / 17
        half = 2 + 21 * near
        row = math.log(y - 24) * 4.4
        gap = row % 1 < .22 / max(.4, near)
        for x in range(round(48 - half), round(48 + half) + 1):
            u = (x - 48) / half
            slab = math.floor((u + 1) * 1.5 + .5 * (math.floor(row) % 2))
            joint = abs(((u + 1) * 1.5 + .5 * (math.floor(row) % 2)) % 1) < .07 / near ** .3
            edge = abs(u) > .97 - .1 * (noise(x, y, 3) > .6)
            value = .84 - .22 * u - .1 * near + (noise(slab, math.floor(row), 8) - .5) * .22
            if edge and near < .95 and noise(x / 2, y, 5) > .5:
                c.put(x, y, tone(MOSS, value))
            else:
                c.put(x, y, tone(haze(STONE, GLOW_AIR, .4 * (1 - near)), value - (.34 if gap or joint else 0)))
    for rows, x, foot, air in LAMPS:                                    # lanterns along it, smaller and smaller, each with its light on the water
        for side in (-1, 1):
            at = 48 + side * (x - 48)
            for j in range(1, 3 if air > .2 else 5):
                c.mix(at + round(swing(f, 5 * j)), foot + j, (255, 226, 150), .7 - .12 * j)
            c.stamp(rows, at - 2, foot - len(rows) + 1, dict(zip("abclL", haze(STONE[:1] + STONE[1:2] + STONE[3:4], GLOW_AIR, air) + [(255, 206, 110), (255, 246, 190)])))
    _gate(c, 48, 39, 24, 34, 5.4)
    for x in range(28, 69):                                           # the straw rope, sagging, its papers
        y = 15 + round(2.6 * (1 - ((x - 48) / 20) ** 2))
        c.put(x, y, ROPE[0 if x % 3 else 2])
        c.put(x, y + 1, ROPE[1 if x % 3 else 2])
    for i, x in enumerate((32, 39, 56, 63)):
        y = 17 + round(2.6 * (1 - ((x - 48) / 20) ** 2))
        dx = 1 if lit(f, 5 * i, 6) else 0
        c.stamp(["ww.", ".ww", "ww."], x - 1 + dx, y, {"w": (255, 250, 240)})
    c.stamp(["....a....", "...abb...", ".aaabbbb.", "aabbbbbcc", ".ddddddd.", "..aLLlc..", "..aLLlc..", "..aLLlc..", ".aabbbcc.", "...abc...", "...abc...", "...abc...", "..aabcc..", ".aabbbcc."], 84, 29,
            {"a": STONE[0], "b": STONE[1], "c": STONE[3], "d": STONE[4], "l": (255, 206, 110), "L": (255, 250, 200) if lit(f, 0, 9) else (255, 232, 150)})          # a stone lantern on its rock
    ball(c, 87, 44, 11, 3.2, STONE[1:], 0, gain=1.2)
    ball(c, 7, 44, 12, 5, STONE[1:], 0, gain=1.2)                          # rocks against us
    ball(c, 16, 44.6, 6, 2.6, STONE[1:], 0, gain=1.2)
    for i, (x0, tall, lean) in enumerate(((4, 9, -6), (5, 14, -3), (6, 16, 2), (7, 13, 7), (8, 8, 10))):          # grass against us, fanning out of one tuft, dark on the water
        for j in range(tall):
            t = j / tall
            x = round(x0 + lean * t ** 1.5) + (t > .6 and lit(f, 3 * i, 8))
            c.put(x, 42 - j, GRASS_DUSK[t > .75])
            if t < .45:
                c.put(x + 1, 42 - j, GRASS_DUSK[0])
    for i, (x, y) in enumerate(((3, 5), (12, 8))):                                # cranes
        up = lit(f, 4 * i, 8)
        c.stamp(["w...w", ".www.", "..w.."] if up else [".....", "wwwww", "..w.."], x, y - 2, {"w": (255, 244, 230)})
    return c


# ---- Feuilles mortes: an avenue of maples running off into a gold haze, leaves on the path --------

OCTOBER = [(255, 244, 206), (255, 234, 184), (252, 212, 184), (228, 192, 208), (196, 180, 222), (166, 166, 218)]        # horizon to top
GOLD_AIR = (254, 226, 180)
LEAVES = [(255, 232, 120), (255, 186, 72), (244, 132, 54), (212, 80, 50), (158, 46, 54), (104, 32, 56)]
LEAVES_RED = [(255, 190, 110), (250, 128, 70), (224, 74, 56), (176, 42, 56), (122, 28, 56), (80, 22, 52)]
TRUNK = [(210, 140, 104), (158, 92, 78), (110, 62, 70), (74, 42, 60), (46, 26, 46)]
PATH = [(255, 236, 200), (238, 204, 172), (208, 166, 154), (166, 126, 140)]
LITTER = [(255, 206, 102), (246, 158, 72), (222, 110, 60), (176, 74, 62), (124, 50, 66)]
BENCH = [(128, 176, 164), (72, 122, 126), (44, 80, 98), (32, 48, 72)]
AVENUE = (50, 23)                                                      # where the two rows of trees meet


@still
def _avenue():
    c = Canvas()
    sky(c, OCTOBER, 24)
    for x in range(W):                                                # far woods in the haze
        h = 3 + 3.4 * abs(x - 50) / 40 + 2 * noise(x / 2.6, 1, 3)
        for y in range(round(25 - h), 26):
            c.put(x, y, tone(haze(LEAVES[1:], GOLD_AIR, .74), .8 - .1 * (y - 25 + h) + (noise(x / 1.6, y / 1.4, 5) - .5) * .5))
    ground(c, lambda x: 25 + 0 * x, LITTER, GOLD_AIR, 19, patch=7, rough=1.2, seed=7, light=lambda x, y: .1 - .12 * max(0, x - 58) / 38)
    for i in range(170):                                              # leaves lying on it, bigger towards us
        y = 26 + 17 * noise(i * 1.37, 1, 51) ** .9
        x, near = 95 * noise(i * 2.19, 2, 51), (y - 25) / 18
        c.box(round(x), round(y), round(x + 1.4 * near), round(y), LITTER[(i * 7) % 5])
        if near > .5:
            c.put(round(x) + i % 2, round(y) - 1, LITTER[(i * 7) % 3])
    for y in range(25, H):                                            # the path, barred by the trees' shadows
        half = .5 + (y - 24) * .98
        mid = 50 - .12 * (y - 24)
        for x in range(round(mid - half), round(mid + half) + 1):
            u = (x - mid) / half
            if abs(u) > .9 + .3 * (noise(x / 1.4, y, 2) - .5):
                continue
            bar = noise((x + 2.2 * y) / 13, y / 2.2, 15) > .6
            c.put(x, y, tone(haze(PATH, GOLD_AIR, max(0, .6 - .05 * (y - 25))), .82 - (.26 if bar else 0) - .06 * u + (noise(x / 3, y / 1.2, 18) - .5) * .24))
    return c


def _maple(c, side, k, f, red):
    """One tree of the avenue; k is its nearness (1 is against us, 0 far off): everything runs to one point."""
    vx, vy = AVENUE
    x, base = vx + side * (5 + 41 * k), vy + 2.4 + 17.6 * k
    h, r, air = 6 + 46 * k, 2.4 + 15 * k, .78 * (1 - k) ** 1.2
    ramp, wood = haze(LEAVES_RED if red else LEAVES, GOLD_AIR, air), haze(TRUNK, GOLD_AIR, air)
    shade(c, x + r * .3, base + .4, r * .9, .3 + 1.4 * k, LITTER[4], .45 * (1 - air), 1)
    limb(c, ((x, base, .5 + 2.6 * k), (x - side * 1 * k, base - h * .4, .4 + 1.8 * k), (x - side * 3 * k, base - h * .72, .3 + 1.2 * k)), wood)
    limb(c, ((x - side * k, base - h * .42, .3 + k), (x - side * 11 * k, base - h * .62, .3 + .5 * k)), wood)
    top = base - h * .76
    clump(c, x, top, r, h * .26, ramp, round(9 + 20 * k), 1.02)
    clump(c, x - side * r * .62, top + h * .07, r * .62, h * .15, ramp, round(12 + 20 * k))
    clump(c, x + side * r * .4, top + h * .1, r * .6, h * .16, ramp[1:], round(15 + 20 * k))


@still
def _trees():
    c = _avenue()
    for n, k in enumerate((.03, .09, .17, .28, .44, .68)):
        _maple(c, 1, k * 1.04, 0, n % 2 == 0)
        _maple(c, -1, k, 0, n % 2 == 1)
    return c


def _bench(c):
    """A bench facing us: its seat comes forward, plank after plank, wider and brighter; its shade lies under it."""
    for y in range(37, 43):                                           # the shade, off to the right
        for x in range(70 + (y - 37), 96):
            c.mix(x, y, (92, 36, 62), .62 if y < 41 else .4)
    for x in (71, 88):                                                # the back legs, in the dark
        c.box(x, 36, x + 1, 39, BENCH[3])
    for x in (72, 88):                                                # what holds the back
        c.box(x, 24, x, 34, BENCH[2])
        c.box(x + 1, 24, x + 1, 34, BENCH[3])
    for y in (24, 27, 30):                                            # the back: three boards, each with its edge
        for x in range(70, 92):
            c.put(x, y, tone(BENCH, 1.05 - .016 * (x - 70)))
            c.put(x, y + 1, tone(BENCH, .74 - .012 * (x - 70)))
    c.box(71, 32, 90, 32, BENCH[3])                                    # the gap behind the seat
    for j, (x0, x1) in enumerate(((70, 91), (69, 92), (68, 93), (67, 94))):        # the seat, seen from above
        for x in range(x0, x1 + 1):
            c.put(x, 33 + j, BENCH[2] if j % 2 else tone([(170, 210, 188)] + BENCH, .98 - .008 * (x - x0) - (.12 if j == 0 else 0)))
    c.box(67, 37, 94, 37, BENCH[1])                                    # its front edge
    c.box(68, 38, 93, 38, BENCH[3])
    for x in (69, 91):                                                # the front legs, the arms
        c.box(x, 38, x, 43, BENCH[2])
        c.box(x + 1, 38, x + 1, 43, BENCH[3])
        c.box(x - 1, 30, x + 1, 30, BENCH[0])
        c.put(x, 31, BENCH[1])
        c.box(x, 31, x, 34, BENCH[2])


def _leaf(c, x, y, ramp, turned):
    c.stamp([".a.", "aab", ".b."] if turned else ["aa", "bb"], round(x), round(y), {"a": ramp[1], "b": ramp[3]})


def feuilles_mortes(f):
    """Leaves come down turning, sun bars breathe through the trees."""
    c = _trees()
    for k, x0 in enumerate((20, 31, 43)):                                # the sun through the leaves, slanting to the lower right
        for y in range(6, 38):
            for x in range(round(x0 + (y - 6) * .62), round(x0 + (y - 6) * .62 + 3 + k)):
                c.mix(x, y, (255, 246, 200), .14 if swing(f, 5 * k) > 0 else .09)
    ball(c, 82, 42, 12, 3.6, LITTER, 0, gain=1.2)                          # a heap of leaves
    for i in range(26):
        x, y = 71 + 23 * noise(i * 1.7, 1, 9), 39 + 4.4 * noise(i * 2.1, 3, 9)
        c.box(round(x), round(y), round(x) + 1, round(y), LITTER[i % 4])
    _bench(c)
    for x, y in ((75, 35), (85, 33), (80, 23)):                           # leaves settled on it
        c.box(x, y, x + 1, y, LEAVES[1])
        c.put(x, y - 1, LEAVES[2])
    for i, (x, y) in enumerate(((22, 41), (28, 38), (33, 42), (39, 40), (57, 42), (64, 39), (60, 36), (44, 42), (31, 35), (68, 42), (52, 41), (14, 42), (5, 41))):            # fallen on the path
        c.box(x, y, x + 1, y, LITTER[1 + i % 3])
        c.put(x + i % 2, y - 1, LITTER[i % 3])
    for i in range(13):                                               # and falling: each its own column, rocking
        u = along(f, 5 * i)
        x = (3, 11, 19, 27, 67, 75, 86, 92, 23, 71, 7, 81, 15)[i] + 2.6 * math.sin(2 * math.pi * (u + i / 5))
        y = 4 + (i * 13) % 24 + 11 * u
        if u < .96:
            _leaf(c, x, y, LEAVES_RED if i % 2 else LEAVES, lit(f, 3 * i, 8))
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"cerisiers": (), "torii": ((255, 252, 224), (255, 240, 176), (255, 220, 140), (255, 250, 200), (255, 232, 150)), "feuilles_mortes": ()}
PLACES = {"cerisiers": cerisiers, "torii": torii, "feuilles_mortes": feuilles_mortes}
