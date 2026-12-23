"""By the water: the open sea."""
import math

from places.kit import H, W, Canvas, along, lit, still, swing

# ---- Océan: on a raft, a great wave curling over from the left --------------------------------

SKY = [(86, 140, 184), (104, 160, 196), (128, 180, 204)]            # top to horizon
CLOUD, CLOUD_SHADE = (196, 218, 222), (158, 194, 212)
SEA_FAR, SEA, SEA_DEEP, GLINT = (62, 118, 164), (44, 94, 146), (32, 70, 120), (118, 186, 208)
FOAM, FOAM_SHADE = (246, 246, 232), (178, 216, 226)
WAVE = [(24, 58, 112), (34, 84, 146), (52, 122, 184), (92, 176, 208)]  # the hollow's edge -> the wave's back
LOG_LIT, LOG, LOG_SHADE, LOG_GAP = (228, 188, 130), (206, 160, 106), (182, 132, 86), (106, 62, 46)
LOG_END, LOG_RING, BARK = (248, 226, 180), (214, 168, 114), (86, 50, 44)
MAST, MAST_SHADE = (150, 100, 62), (98, 62, 46)
ROPE, ROPE_SHADE = (178, 74, 62), (120, 44, 50)
SAIL, SAIL_SHADE, SAIL_RED, SAIL_RED_SHADE = (240, 226, 196), (204, 182, 156), (206, 74, 64), (156, 48, 56)
HORIZON = 27
CREST = [(0, 17), (3, 11), (7, 6), (12, 3), (18, 2), (23, 3), (27, 6), (30, 10), (31, 13)]      # the wave's back, left to lip
HOLLOW = (28, 20, 11, 9.5)                                           # centre x, y, radii: the curl, open to the right


def between(points, x):
    """The height at `x` of a line through `points`."""
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        if x0 <= x <= x1:
            return y0 + (y1 - y0) * (x - x0) / (x1 - x0)
    return H


STREAKS = [(1.2, 1.29, 3, 2), (1.42, 1.52, 4, 3), (1.72, 1.9, 4, 4), (2.08, 2.2, 5, 3)]   # inner and outer edge, dashes along the curl, ink


DECK_BACK, DECK_FRONT = (33, 34, 76), (41, 25, 84)                    # y, left and right edge of the deck at each end
LOGS = 6


def deck_x(i, y):
    """Where the edge between logs `i - 1` and `i` runs on row `y`: they spread as they come closer."""
    (y0, a0, b0), (y1, a1, b1) = DECK_BACK, DECK_FRONT
    t = (y - y0) / (y1 - y0)
    left, right = a0 + (a1 - a0) * t, b0 + (b1 - b0) * t
    return left + (right - left) * i / LOGS


def raft(c, f):
    """Logs running away from us, their cut ends in the water, a beam and a rope across them, the mast stepped in a block."""
    for y in range(34, H):                                            # its shadow on the water, to the right
        c.box(round(deck_x(LOGS, y)) + 1, y, round(deck_x(LOGS, y)) + 4, y, SEA_DEEP)
    for y in range(DECK_BACK[0], DECK_FRONT[0]):
        for i in range(LOGS):
            a, b = round(deck_x(i, y)), round(deck_x(i + 1, y)) - 1
            for x in range(a, b + 1):                                  # each one round: lit on its left, dark where it meets the next
                u = (x - a) / max(1, b - a)
                c.put(x, y, LOG_GAP if x == b else LOG_LIT if u < .4 else LOG if u < .75 else LOG_SHADE)
    for i in range(LOGS):                                             # the cut ends, half under water
        cx = (deck_x(i, 41) + deck_x(i + 1, 41) - 1) / 2
        for y in range(39, H):
            for x in range(round(cx - 5), round(cx + 5) + 1):
                d = math.hypot((x - cx) / 1.02, y - 44.6)
                if d <= 4.9:
                    c.put(x, y, BARK if d > 3.9 else LOG_RING if d < 1.7 else LOG_END)
    c.box(33, 33, 77, 33, LOG_LIT)                                     # the beam across the back
    c.box(33, 34, 77, 34, LOG)
    c.box(33, 35, 77, 35, LOG_GAP)
    c.box(32, 33, 33, 34, LOG_END)
    for i in range(LOGS):                                             # one rope, hugging every log
        a, b = round(deck_x(i, 37)), round(deck_x(i + 1, 37)) - 1
        for x in range(a, b + 1):
            c.put(x, 37 + (x in (a, b)), ROPE_SHADE if x >= b - 1 else ROPE)

    belly = [round((2 + 1.1 * swing(f)) * math.sin((y - 8) / 17 * math.pi)) for y in range(8, 26)]
    c.box(73, 5, 74, 35, MAST_SHADE)                                   # the mast and its stay,
    c.box(73, 5, 73, 35, MAST)
    for k in range(29):
        c.put(75 + round(k * 6 / 28), 7 + k, MAST_SHADE)
    for y, out in zip(range(8, 26), belly):                            # the sail, filled from the left
        for x in range(65 + out, 81 + out):
            red, shade = 14 <= y <= 18, x > 77 + out or y > 23
            c.put(x, y, (SAIL_RED_SHADE if shade else SAIL_RED) if red else SAIL_SHADE if shade else SAIL)
    c.box(64, 7, 81, 7, MAST)
    c.box(64, 26, 81, 26, MAST)
    c.box(71, 35, 76, 35, LOG_LIT)                                    # and the block it stands in
    c.box(71, 36, 76, 36, LOG_GAP)

    for i in range(LOGS + 1):                                         # the water lapping between the ends and along both sides
        x = round(deck_x(i, 41))
        up = round(.5 + .5 * swing(f, 5 * i))
        c.box(x - 1, 43 - up, x, 43, FOAM if i in (0, LOGS) else FOAM_SHADE)
    for k, y in enumerate((35, 37, 39, 41)):
        reach = round(.6 + .6 * swing(f, 4 * k))
        c.box(round(deck_x(0, y)) - 1 - reach, y, round(deck_x(0, y)) - 1, y, FOAM)
        c.box(round(deck_x(LOGS, y)), y, round(deck_x(LOGS, y)) + reach, y, FOAM_SHADE)


@still
def _sea_sky():
    c = Canvas()
    for y in range(HORIZON):
        c.box(0, y, W - 1, y, SKY[0] if y < 9 else SKY[1] if y < 19 else SKY[2])
    for x, y, n in ((40, 9, 14), (70, 9, 9), (36, 19, 10), (60, 19, 12), (88, 19, 8)):                # the bands' edges, broken
        c.box(x, y, x + n - 1, y, SKY[0] if y == 9 else SKY[1])
    for x, y, n in ((58, 0, 12), (30, 1, 9), (79, 2, 7)):                 # high wisps: no row is one colour from edge to edge
        c.box(x, y, x + n - 1, y, SKY[1])
    for cx, cy, r in ((90, 21, 5), (83, 24, 4), (95, 17, 5), (77, 25, 3)):                          # a bank of cloud
        c.disc(cx, cy, r, CLOUD, 1.2)
    for cx, cy, r in ((91, 25, 6), (84, 26, 4), (77, 27, 2)):
        c.disc(cx, cy, r, CLOUD_SHADE, 1.5)
    c.box(43, 5, 55, 6, CLOUD_SHADE)                                   # and a wisp by itself, higher up
    c.box(46, 4, 52, 4, CLOUD)
    c.box(45, 5, 53, 5, CLOUD)
    c.box(0, HORIZON, W - 1, H - 1, SEA_FAR)
    return c


def ocean(f):
    """The water rushes up the curl and spray flies off it; the swell heaves in place, the sail fills and slackens. The
    raft stays still: the Plynling stands on it."""
    c = _sea_sky()
    c.under(lambda x: 33 + .9 * math.sin(x / 4.2 + 1) * swing(f, 4), SEA)
    c.under(lambda x: 41 + .9 * math.sin(x / 5.1) * swing(f, 9), SEA_DEEP)
    for i, (x, y, n) in enumerate(((52, 29, 6), (66, 30, 4), (86, 29, 7), (58, 32, 5), (90, 34, 5), (84, 37, 6), (72, 32, 4), (89, 39, 5))):   # swell
        c.box(x, y + round(swing(f, 5 * i)), x + n - 1, y + round(swing(f, 5 * i)), SEA if y < 33 else SEA_DEEP)
        if lit(f, 5 * i, 6):
            c.box(x + 1, y - 1 + round(swing(f, 5 * i)), x + n - 2, y - 1 + round(swing(f, 5 * i)), GLINT)

    hx, hy, rx, ry = HOLLOW                                          # the wave: all that isn't the hollow of its curl
    for x in range(0, 46):
        back = between(CREST, x) if x <= 31 else H
        foot = hy + ry + 12 * max(0, (x - hx + 2) / 20) ** 1.2            # its base, sliding under to the right
        for y in range(H):
            q = math.hypot((x - hx) / rx, (y - hy) / ry)
            if q < 1 or y < back or (y < foot and (x > hx or y > hy) and x > hx - 2 and y > hy):
                continue
            c.put(x, y, WAVE[0] if q < 1.12 else WAVE[1] if q < 1.42 else WAVE[2] if q < 1.72 else WAVE[3] if q < 1.9 else WAVE[2])
            turn = math.atan2(-(x - hx) / rx, (y - hy) / ry) / math.pi  # 0 under the curl, 1 over it
            for near, far, dashes, ink in STREAKS:                     # water rushing up and over
                if near <= q < far and (turn * dashes - f / 16 + near * 7) % 1 < .42:
                    c.put(x, y, (WAVE + [FOAM_SHADE])[ink])
    for x in range(0, 32):                                            # foam along its back, thick and scalloped
        top = round(between(CREST, x))
        for y in range(top, top + 3 + (x % 5 in (1, 2, 3)) + round(.8 * swing(f, 5 * (x // 2))) - (x < 3)):
            c.put(x, y, FOAM if y < top + 2 else FOAM_SHADE)
    for x, y0, y1 in ((26, 8, 12), (27, 8, 11), (28, 9, 14), (29, 10, 13), (30, 11, 16), (31, 12, 15), (32, 14, 15)):  # its claws
        y1 += round(swing(f, 6 * x))
        c.box(x, y0, x, y1, FOAM)
        c.put(x, y1, FOAM_SHADE)
    for i, (x, y, up) in enumerate(((33, 13, 5), (34, 20, 4), (5, 7, 4), (9, 3, 3), (15, 2, 3), (31, 21, 4), (24, 3, 4), (29, 7, 5), (2, 13, 4), (20, 2, 3))):
        u = along(f, 7 * i)                                             # spray, thrown up and falling back
        c.put(x, y - round(up * 4 * u * (1 - u)), FOAM)
    for i, (x, y, n) in enumerate(((8, 33, 6), (18, 36, 7), (2, 38, 6), (12, 40, 5))):                # foam on its foot
        less = round(1 + swing(f, 4 * i))
        c.box(x + less, y, x + n - 1 - less, y, FOAM_SHADE if n < 6 else FOAM)

    raft(c, f)
    down = lit(f, 0, 8)                                                # gulls, two beats a loop apart
    c.stamp(["a...a", ".a.a.", "..a.."] if down else [".....", "aa.aa", "..a.."], 62, 3, {"a": FOAM})
    c.stamp(["a.a", ".a."] if not down else ["...", "aaa"], 91, 5, {"a": FOAM})
    return c


PLACES = {"ocean": ocean}
