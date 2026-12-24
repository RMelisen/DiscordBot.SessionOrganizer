"""Among trees: the clearing every Plynling has without a thème."""
import math

from places.depth import ground, haze, noise, pillar, shade, tone
from places.groves import frond, tufts
from places.kit import H, W, Canvas, along, lit, still, swing

# ---- La clairière (the default): light falling into a misty clearing, a stump, two old trees ------

MIST = [(214, 232, 184), (172, 210, 168), (130, 182, 156), (94, 148, 140), (66, 114, 118), (44, 84, 96)]
AIR = (148, 192, 160)
TRUNK = [(186, 158, 108), (136, 112, 84), (92, 80, 70), (58, 56, 60), (36, 38, 50)]
TURF = [(208, 224, 118), (152, 192, 90), (98, 150, 80), (58, 110, 76), (36, 78, 70)]
LEAF = [(200, 220, 106), (140, 184, 84), (86, 140, 78), (50, 100, 74), (30, 66, 64), (20, 44, 52)]
MOSS = [(186, 210, 90), (128, 170, 74), (78, 124, 66), (46, 86, 62)]
WOOD = [(224, 178, 122), (178, 128, 88), (128, 86, 66), (86, 56, 54), (52, 36, 44)]
CUT = [(246, 214, 158), (222, 180, 124), (190, 144, 98)]
CUT_RING = (156, 108, 78)
FERN_LIT, FERN, FERN_SHADE, FERN_DARK = (164, 206, 92), (102, 158, 78), (58, 112, 70), (34, 72, 62)
SUN, MOTE = (244, 246, 196), (250, 250, 208)
SHADE, DEEP = (20, 50, 58), (18, 40, 48)


def leaves(c, cx, cy, r, ramp, seed=1):
    """A clump of leaves: round, lit from the upper left, ragged at its edge."""
    for y in range(max(0, math.floor(cy - r - 1)), math.ceil(cy + r + 1) + 1):
        for x in range(math.floor(cx - r * 1.4), math.ceil(cx + r * 1.4) + 1):
            u, v = (x - cx) / (r * 1.25), (y - cy) / r
            if math.hypot(u, v) + (noise(x / 1.3, y / 1.3, seed) - .5) * .7 <= 1:
                c.put(x, y, tone(ramp, .5 - .34 * u - .4 * v + (noise(x / 1.5, y / 1.2, seed + 5) - .5) * .75))


def tree(c, x, w, base, ramp, flare=.5, seed=1):
    """A trunk from the top of the picture to its spreading foot on row `base`, its bark in long ridges."""
    foot = lambda y: max(0, y - base + 4) ** 1.4 * flare
    pillar(c, lambda y: x - foot(y), lambda y: x + w - 1 + foot(y), 0, base, ramp, 0)
    if w > 3:
        for y in range(base + 1):
            for i in range(round(x), round(x + w)):
                if noise(i / 1.3, y / 5, seed) > .68:
                    c.put(i, y, ramp[-1] if i > x + w * .5 else ramp[-2])


@still
def _wood():
    c = Canvas()
    for y in range(H):
        for x in range(W):
            d = math.hypot((x - 46) / 2, (y - 23) / 1.1) + 1.2 * math.sin(x / 5) + .7 * math.sin(y / 3 + x / 9)
            c.put(x, y, tone(MIST, 1.03 - d / 27))
    for deep, base, trees in ((.8, 27, ((19, 1), (25, 2), (32, 1), (37, 2), (43, 1), (55, 1), (60, 2), (66, 1), (72, 2))),
                              (.56, 28, ((14, 2), (22, 3), (30, 2), (64, 2), (69, 3), (78, 2)))):
        for x, w in trees:
            tree(c, x, w, base, haze(TRUNK, AIR, deep), .25)
    for x, r in ((8, 4), (17, 2.6), (27, 2), (35, 1.5), (60, 1.6), (67, 2.4), (75, 2.8), (86, 4)):      # bushes along the edge of the wood
        leaves(c, x, 28.4 - r * .5, r, haze(LEAF[1:], AIR, .5), 11)
    ground(c, lambda x: 27.6 + .8 * math.sin(x / 7), TURF, AIR, 21, seed=5,                             # the light falls in the middle
           light=lambda x, y: .3 * math.exp(-((x - 45) / 21) ** 2) - .58 * min(1, max(0, abs(x - 46 - 7 * math.sin(y * 1.3) * (y > 34)) - 22) / 24) + .06)
    shade(c, 21, 33, 9, 1.2, SHADE, .4, 1)
    tree(c, 12, 5, 33, haze(TRUNK, AIR, .24), .45, 4)
    shade(c, 92, 32, 9, 1, SHADE, .4, 1)
    tree(c, 82, 4, 31, haze(TRUNK, AIR, .32), .45, 6)
    return c


def _stump(c):
    """An old stump: its cut seen a little from above, roots gripping the grass, moss, a toadstool."""
    shade(c, 84, 40, 13, 2, SHADE, .55, 1)
    wide = lambda y: 7.4 + max(0, y - 37) ** 1.5 * .7
    pillar(c, lambda y: 77 - wide(y), lambda y: 77 + wide(y), 32, 40, WOOD, 0)
    for x in range(66, 90):
        for y in range(33, 41):
            if abs(x - 77) < wide(y) and noise(x / 1.2, y / 4, 13) > .66:
                c.put(x, y, WOOD[3 if x < 78 else 4])
    for x0, x1 in ((63, 68), (72, 73), (80, 81), (86, 90)):              # between the roots, grass
        c.box(x0, 40, x1, 40, TURF[3])
    c.stamp(["....lllllmm....", "..lllrrrrrmmm..", "llrrlllrmmmrrmm", "olllrrrrrrmmmmo", ".oolllllmmmmoo.", "...ooooooooo..."],
            70, 30, {"l": CUT[0], "m": CUT[1], "r": CUT_RING, "o": WOOD[1]})
    for x, y, n in ((70, 33, 2), (71, 34, 2), (72, 35, 3), (73, 35, 2), (74, 36, 2), (75, 36, 1), (77, 36, 1)):              # moss, over its left edge
        for j in range(n):
            c.put(x, y + j, MOSS[min(3, j + (x > 73))])
    c.stamp(["..rrr..", ".rwrrd.", "rrrrwrd", "rwrrrdd", ".DssSD.", "..ssS..", "..ssS..", ".sssSS."], 82, 33,          # a toadstool against it
            {"r": (232, 84, 70), "d": (166, 44, 60), "D": (92, 30, 48), "w": (255, 242, 224), "s": (246, 230, 206), "S": (196, 170, 156)})


def clairiere(f):
    """The light breathes as it falls through the leaves, motes rise in it, the leaves stir and catch it, one comes down; a breeze
    in the grass and the ferns."""
    c = _wood()
    strength = .2 + .06 * round(swing(f))
    for y in range(40):                                               # two shafts, leaning, fading before the ground
        for x in range(W):
            if 29 + y * .34 < x < 39 + y * .46 or 53 + y * .3 < x < 57 + y * .36:
                c.mix(x, y, SUN, strength * min(1, (42 - y) / 16))
    for x, y, phase in ((23, 29, 0), (30, 20, 5), (35, 32, 11), (61, 27, 8), (66, 20, 2), (71, 28, 13), (27, 14, 9), (69, 13, 6), (44, 12, 14), (54, 8, 3), (38, 7, 7)):
        u = along(f, phase)
        c.mix(x + round(.8 * math.sin(6.28 * u + x)), y - round(8 * u), MOTE, .95 * math.sin(math.pi * u))
    _stump(c)
    nod = round(.5 + .5 * swing(f, 2))
    shade(c, 20, 40.6, 11, 1.4, SHADE, .5, 1)
    # a fern: its fronds fan out of one root, the lit ones in front
    for dx, rise, tip, inks in ((-11, 11, 37, (FERN_SHADE, FERN_DARK)), (13, 11, 37, (FERN_SHADE, FERN_DARK)), (-9, 19, 27, (FERN, FERN_SHADE)),
                                (11, 19, 27, (FERN, FERN_SHADE)), (-2, 22, 20, (FERN_LIT, FERN)), (5, 16, 27, (FERN_LIT, FERN))):
        frond(c, 17, 40, dx, rise, tip + nod, [*inks, inks[1]], 3)
    tree(c, -4, 11, H - 1, TRUNK, .8, 2)                                   # two old trees right against us, cut by the frame
    tree(c, 91, 10, H - 1, haze(TRUNK, DEEP, .28), .6, 3)
    for y in range(H):                                          # moss on the side of the light
        for x in range(4, 9):
            if noise(x / 1.5, y / 2.6, 9) > .6 + .06 * (8 - x) and c.px[x, y][:3] in TRUNK:
                c.put(x, y, MOSS[1 if x > 6 else 2])
    back = haze(LEAF, AIR, .3)
    for x, y, r in ((22, 3, 6), (33, 1, 4.5), (73, 3, 6), (63, 1, 4.5), (43, -1, 3.4), (53, -1, 3.4)):      # leaves: lit ones behind, dark ones close
        leaves(c, x, y, r, back, 21)
    for x, y, r in ((4, 3, 8), (15, 1, 6.5), (93, 3, 8), (82, 1, 6.5), (0, 11, 5), (97, 11, 5.5)):
        leaves(c, x, y, r, LEAF[1:], 31)
    for i, (x, y) in enumerate(((10, 3), (16, 5), (22, 2), (28, 5), (34, 3), (64, 3), (71, 5), (76, 2), (84, 4), (89, 6), (5, 6), (20, 8))):       # leaves catching the light in turn
        if not lit(f, 7 * i, 6):
            c.put(x, y, LEAF[0])
            c.put(x + 1, y, LEAF[1])
    for i, (x, y) in enumerate(((14, 8), (23, 9), (31, 6), (72, 9), (80, 8), (65, 6), (89, 12), (6, 13))):       # and the lowest ones stirring
        y += lit(f, 6 * i, 8)
        c.put(x, y, LEAF[2])
        c.put(x + 1, y, LEAF[3])
    u = along(f, 5)                                                     # one comes down
    x, y = 68 + round(1.8 * math.sin(4 * math.pi * u)), 7 + round(28 * u)
    c.put(x, y, LEAF[0])
    c.put(x + (1 if lit(f, 0, 8) else -1), y, LEAF[1])
    tufts(c, f, ((30, 41), (35, 35), (62, 36), (66, 41), (24, 36), (59, 42), (28, 33)), TURF[0], TURF[1])
    for x, y in ((33, 38), (61, 39), (38, 42), (27, 40)):                  # small white flowers
        c.stamp([".w.", "wyw", ".w."] if y > 37 else ["w"], x - 1, y - 1, {"w": (250, 250, 236), "y": (246, 206, 96)})
    for x0, tall, lean, phase in ((12, 6, 3, 0), (15, 4, -2, 4), (20, 3, 2, 6)):       # blades against us, in the dark
        for j in range(tall):
            c.put(round(x0 + lean * (j / tall) ** 1.8) + (j > tall * .6 and lit(f, phase, 8)), H - 1 - j, DEEP if j < tall - 2 else FERN_DARK)
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"clairiere": ()}
PLACES = {"clairiere": clairiere}
