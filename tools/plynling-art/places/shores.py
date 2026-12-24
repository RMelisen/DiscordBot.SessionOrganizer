"""By the water: the open sea."""
import math

from places.depth import LIGHT, ball, far, haze, noise, pillar, shade, spot, tone
from places.kit import H, W, Canvas, along, lit, still, swing

# ---- Océan: on a raft, a great wave curling over from the left --------------------------------

SKY = [(216, 232, 224), (176, 212, 222), (134, 186, 212), (100, 160, 200), (76, 136, 184), (60, 116, 168)]      # horizon to top
AIR = (164, 204, 216)
CLOUD = [(255, 252, 240), (234, 240, 240), (200, 220, 230), (162, 192, 214), (130, 166, 198)]
SEA = [(176, 226, 228), (100, 180, 206), (60, 138, 184), (42, 106, 158), (30, 78, 130), (22, 54, 102)]
WAVE = [(206, 244, 238), (126, 212, 224), (68, 164, 212), (42, 120, 186), (30, 84, 150), (22, 56, 116), (16, 38, 88)]
FOAM = [(255, 255, 248), (232, 246, 246), (186, 220, 232), (132, 184, 214)]
LOG = [(252, 224, 172), (236, 194, 136), (210, 156, 102), (156, 88, 52), (92, 50, 44)]
LOG_END, LOG_RING = [(255, 238, 200), (240, 208, 154), (206, 162, 112)], (176, 124, 84)
CASK = [(214, 146, 100), (172, 104, 74), (124, 70, 58), (80, 44, 46)]
ROPE = [(226, 104, 84), (178, 68, 62), (118, 42, 52)]
CREAM = [(255, 250, 228), (242, 228, 198), (216, 194, 166), (174, 148, 138)]
STRIPE = [(240, 112, 92), (212, 76, 68), (166, 50, 60), (118, 34, 52)]
DEEP = (16, 38, 78)
HORIZON = 25
CREST = [(0, 17), (3, 11), (7, 6), (12, 3), (18, 2), (23, 3), (27, 6), (30, 10), (31, 13)]      # the wave's back, left to lip
HOLLOW = (28, 20, 11, 9.5)                                           # centre x, y, radii: the curl, open to the right


def between(points, x):
    """The height at `x` of a line through `points`."""
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        if x0 <= x <= x1:
            return y0 + (y1 - y0) * (x - x0) / (x1 - x0)
    return H


DECK_BACK, DECK_FRONT = (31, 36, 74), (41, 23, 86)                    # y, left and right edge of the deck at each end
LOGS = 6


def deck_x(i, y):
    """Where the edge between logs `i - 1` and `i` runs on row `y`: they spread as they come closer."""
    (y0, a0, b0), (y1, a1, b1) = DECK_BACK, DECK_FRONT
    t = (y - y0) / (y1 - y0)
    left, right = a0 + (a1 - a0) * t, b0 + (b1 - b0) * t
    return left + (right - left) * i / LOGS


def _deck(c):
    """Logs running away from us, round, their cut ends in the water, a beam and a rope across them."""
    for y in range(32, H):                                            # its shadow on the water, to the right
        for x in range(round(deck_x(LOGS, y)), round(deck_x(LOGS, y)) + 6):
            c.mix(x, y, DEEP, .55)
    for y in range(DECK_BACK[0], DECK_FRONT[0]):
        for i in range(LOGS):
            a, b = deck_x(i, y), deck_x(i + 1, y)
            for x in range(round(a), round(b)):
                u = (x - a + .5) / (b - a)
                grain = (noise(i * 5 + u * 2.4, far(y, 22) * 5, 3) - .5) * .35
                c.put(x, y, LOG[4] if x == round(b) - 1 else tone(LOG, 1.06 - abs(u - .3) * 1.25 + grain - .012 * (41 - y)))
    for i in range(LOGS):                                             # the cut ends, half under water
        cx = (deck_x(i, 41) + deck_x(i + 1, 41) - 1) / 2
        for y in range(38, H):
            for x in range(round(cx - 6), round(cx + 6) + 1):
                d = math.hypot((x - cx) / 1.06, y - 44.4)
                if d <= 5.3:
                    c.put(x, y, LOG[4] if d > 4.4 else LOG_RING if 2 < d < 2.9 else tone(LOG_END, .8 - .09 * (x - cx) - .1 * (y - 42)))
    for x in range(35, 76):                                           # the beam across the back, on top of the logs
        for y, light in ((30, .98), (31, .68), (32, .34)):
            c.put(x, y, tone(LOG, light + (noise(x / 5, y, 7) - .5) * .3))
        c.mix(x, 33, LOG[4], .8)
    c.box(34, 30, 34, 32, LOG_END[0])
    for i in range(LOGS):                                             # one rope, hugging every log
        a, b = deck_x(i, 36), deck_x(i + 1, 36)
        for x in range(round(a), round(b)):
            u = (x - a + .5) / (b - a)
            y = 36 + round(1.4 * (2 * u - 1) ** 2)
            c.put(x, y, tone(ROPE, 1.05 - abs(u - .3) * 1.5))
            c.mix(x, y + 1, LOG[4], .22)


@still
def _sky():
    c = Canvas()
    for y in range(HORIZON + 1):
        for x in range(W):
            c.put(x, y, tone(SKY, (y + 1.3 * math.sin(x / 8 + y / 5) + .8 * math.sin(x / 3.3)) / HORIZON))
    for x, y, n in ((58, 0, 12), (38, 1, 9), (82, 2, 7)):                 # high wisps: no row is one colour from edge to edge
        c.box(x, y, x + n - 1, y, SKY[4])
    for x, y, r, air in ((62, 24, 2, .5), (68, 23, 3, .46), (57, 25, 1.6, .5), (75, 21, 4, .4),
                         (84, 18, 5.4, .3), (93, 16, 6.4, .24), (88, 22, 5, .24), (97, 22, 5, .2), (80, 23.4, 3.4, .3)):
        ball(c, x, y, r * 1.3, r, haze(CLOUD, AIR, air * .7), .3, y1=HORIZON, gain=1.25, dim=.12)          # a great cloud, going off along the horizon
    for dx, r in ((-5, 1.2), (4, 1.4), (0, 2)):
        ball(c, 49 + dx, 6 - r * .6, r * 1.6, r, CLOUD, .3, y1=6, gain=1.1)
    return c


def _sea(c, f):
    """Swell rolling towards us: its rows are closer together the farther they are."""
    for y in range(HORIZON, H):
        z = far(y, HORIZON - 2)
        for x in range(W):
            u, v = spot(x, y, HORIZON - 2)
            roll = math.sin(v / 3.6 + 1.1 * math.sin(u / 15 + v / 21) + 2 * math.pi * f / 16)
            value = .4 + (.26 * roll + .42 * (noise(u / 7, v / 5, 5) - .5)) / (1 + .1 * (z - 1))
            c.put(x, y, tone(haze(SEA, AIR, min(.6, .08 * (z - 1))), value))
            if roll > .9 and noise(u / 5, v / 7, 12) > .62 and z < 6:
                c.put(x, y, SEA[0])


def _wave(c, f):
    """The great wave: a tube of water, lit along its back, its hollow running off into the dark."""
    hx, hy, rx, ry = HOLLOW
    for x in range(0, 46):
        back = between(CREST, x) if x <= 31 else H
        foot = hy + ry + 12 * max(0, (x - hx + 2) / 20) ** 1.2            # its base, sliding under to the right
        for y in range(H):
            u, v = (x - hx) / rx, (y - hy) / ry
            q = math.hypot(u, v)
            turn = math.atan2(-u, v) / math.pi                          # 0 under the curl, 1 over it
            if q < 1:                                                 # inside: the far wall of the tube, darker the deeper
                k = math.hypot((x - hx - 5.5) / (rx - 1.5), (y - hy - .4) / (ry - 1.6))
                if k > 1 and x < hx + 7:
                    rib = (turn * 7 - f / 16) % 1 < .3
                    c.put(x, y, tone(WAVE, .3 - .9 * (k - 1) + (.14 if rib else 0)))
                continue
            if y < back or (y < foot and (x > hx or y > hy) and x > hx - 2 and y > hy):
                continue
            s = min(1, (q - 1) / 1.15) * 2 - 1                           # across the tube: -1 at the hollow's edge, 1 on its back
            n = math.sqrt(max(0, 1 - s * s))
            light = (u / q * s) * LIGHT[0] + (v / q * s) * LIGHT[1] + n * LIGHT[2]
            rush = noise(q * 7, turn * 5 + .3 * swing(f), 17)
            value = .46 + .5 * light + (rush - .5) * .3 + (.12 if turn > .7 and q < 1.3 else 0)      # thin water at the lip lets light through
            c.put(x, y, tone(WAVE, value))
            for near, thick, dashes, ink in ((1.2, .08, 3, 2), (1.42, .1, 4, 1), (1.74, .14, 4, 0), (2.08, .12, 5, 1)):     # water rushing up and over
                if near <= q < near + thick and (turn * dashes - f / 16 + near * 7) % 1 < .42:
                    c.put(x, y, WAVE[ink])
    for x in range(-1, 33, 2):                                          # foam along its back, in lumps
        top = between(CREST, max(0, min(31, x)))
        r = 1.7 + .5 * swing(f, 5 * x) + (x % 3 == 0) * .5
        ball(c, x, top + 1.2, r * 1.15, r, FOAM, 0, gain=1.1)
    for x, y0, y1 in ((26, 8, 12), (27, 8, 11), (28, 9, 14), (29, 10, 13), (30, 11, 16), (31, 12, 15), (32, 14, 15)):  # its claws
        y1 += round(swing(f, 6 * x))
        c.box(x, y0, x, y1, FOAM[0 if x < 30 else 1])
        c.put(x, y1, FOAM[2])
    for i, (x, y, up) in enumerate(((33, 13, 5), (34, 20, 4), (5, 7, 4), (9, 3, 3), (15, 2, 3), (31, 21, 4), (24, 3, 4), (29, 7, 5), (2, 13, 4), (20, 2, 3))):
        u = along(f, 7 * i)                                             # spray, thrown up and falling back
        c.put(x, y - round(up * 4 * u * (1 - u)), FOAM[0])
    for i, (x, y, r) in enumerate(((3, 36, 2.2), (9, 34.6, 1.8), (15, 36.4, 2.4), (20, 38.6, 2), (7, 40, 2.8), (14, 41, 2.4), (1, 42, 2.4))):       # foam boiling at its foot
        ball(c, x, y, r * (1.7 + .2 * swing(f, 4 * i)), r * .62, FOAM, 0, gain=1.1)


def _rig(c, f):
    """The mast, its stays, the sail filled by the wind, a barrel lashed beside it."""
    shade(c, 70, 35.4, 6, .8, LOG[4], .5, 1)
    pillar(c, lambda y: 65 - .6 * math.sin((y - 29) / 6 * math.pi), lambda y: 70 + .6 * math.sin((y - 29) / 6 * math.pi), 29, 35, CASK, 0)      # the barrel
    for y in (30, 34):
        c.box(65, y, 70, y, (72, 62, 78))
        c.put(66, y, (142, 136, 150))
    c.box(65, 28, 70, 28, CASK[0])
    c.box(66, 28, 69, 28, CASK[3])
    pillar(c, lambda y: 72, lambda y: 74, 1, 34, LOG[1:], 0)
    c.box(71, 34, 75, 34, LOG[1])
    c.box(71, 35, 75, 35, LOG[4])
    for x in range(75, 82):                                            # its pennant, all of it in the picture
        down = x > 76 and math.sin((x - 75) * .9 - 2 * math.pi * f / 16) > 0
        for y in range(0 + (x > 78), 3 - (x > 77)):
            c.put(x, y + down, STRIPE[0 if y == 0 else 1 if y == 1 else 2])
    for y in range(7, 23):
        k = (y - 14.5) / 8
        out = round((2.2 + 1.1 * swing(f)) * (1 - k * k))
        for x in range(64 + out, 82 + out):
            u = (x - 64 - out) / 17
            fold = .1 * math.sin(u * 17 + y * .35)
            value = 1.02 - 1.15 * abs(u - .28) - .22 * k * k - (.16 if y > 20 else 0) + fold
            c.put(x, y, tone(STRIPE if 12 <= y <= 16 else CREAM, value))
    for y, light in ((5, .95), (6, .45), (23, .8), (24, .3)):              # its yards
        for x in range(63, 83):
            c.put(x, y, tone(LOG[1:], light - .012 * (x - 63)))


def ocean(f):
    """The swell rolls towards us, the water rushes up the curl and spray flies off it, the sail fills and slackens. The raft
    stays still: the Plynling stands on it."""
    c = _sky()
    _sea(c, f)
    _wave(c, f)
    _deck(c)
    _rig(c, f)
    for i in range(LOGS + 1):                                         # water lapping between the ends and along both sides
        x = round(deck_x(i, 41))
        up = round(.5 + .5 * swing(f, 5 * i))
        c.box(x - 1, 43 - up, x, 43, FOAM[0 if i in (0, LOGS) else 2])
    for k, y in enumerate((33, 35, 37, 39, 41)):
        reach = round(.9 + .7 * swing(f, 4 * k))
        c.box(round(deck_x(0, y)) - 1 - reach, y, round(deck_x(0, y)) - 1, y, FOAM[0])
        c.box(round(deck_x(LOGS, y)), y, round(deck_x(LOGS, y)) + reach, y, FOAM[1])
    down = lit(f, 0, 8)                                                # gulls, two beats a loop apart, the farther one small
    c.stamp([".aa.aa.", "a..b..a"] if down else ["a.....a", ".aa.aa.", "...b..."], 53, 9, {"a": FOAM[0], "b": FOAM[2]})
    c.stamp(["a.a", ".a."] if not down else ["...", "aaa"], 88, 6, {"a": FOAM[0]})
    return c


# The colours that stay lit when an aura changes the light (air.py).
LIT = {"ocean": ()}
PLACES = {"ocean": ocean}
