"""Under a great sky: the starry night."""
import math

from places.kit import H, W, Canvas, along, lit, still, swing

# ---- Nuit étoilée: a bare hill, a crescent moon, twinkling stars -------------------------------

NIGHT = [(26, 34, 78), (34, 50, 102), (46, 72, 128), (66, 98, 152)]                      # top to horizon
MOON, MOON_SHADE, GLOW = (255, 236, 156), (236, 196, 102), (140, 168, 214)
STAR, STAR_WARM, STAR_DIM = (250, 246, 226), (255, 222, 130), (136, 164, 208)
RIDGE_FAR, RIDGE, PINE = (58, 86, 134), (38, 62, 104), (22, 40, 76)
HILL_LIT, HILL_LIT_FAR, HILL, HILL_SHADE, HILL_DARK = (132, 176, 150), (92, 140, 130), (62, 112, 112), (44, 86, 98), (30, 62, 80)
ROOF, HOUSE, WINDOW = (92, 58, 84), (120, 122, 152), (255, 206, 112)
SMOKE = (196, 204, 226)
DUST = [(86, 1), (89, 4), (81, 6), (84, 9), (78, 9), (75, 12), (80, 13), (72, 16), (76, 19), (69, 19), (67, 23), (88, 0), (73, 21)]   # stars of the Milky Way
WAVER = [0, 0, 1, 1, 1, 0, 0, -1, -1, 0, 0, 1, 0, 0, -1, 0]


def pine(c, x, base, h, ink):
    """A fir seen from afar: tiers widening down, its trunk hidden."""
    for j in range(h):
        half = (j % 4 + j // 3) // 2
        c.box(x - half, base - h + j, x + half, base - h + j, ink)


TUFTS = ((22, 38), (28, 41), (70, 38), (66, 42), (36, 38), (12, 41), (80, 41))


def hill_top(x):
    return 33 + ((x - 46) / 24) ** 2 * 1.35


@still
def _nuit():
    c = Canvas()
    for y in range(H):
        for x in range(W):
            d = y + WAVER[(x // 3) % 16] * .9
            c.put(x, y, NIGHT[0] if d < 7 else NIGHT[1] if d < 14 else NIGHT[2] if d < 21 else NIGHT[3])
    for y in range(0, 26):                                            # the Milky Way, leaning across the right
        mid = 88 - y * 1.15 + WAVER[y % 16]
        for x in range(W):
            d = abs(x - mid)
            if d < 5 + WAVER[(y * 3) % 16] or (d < 8 and (x + y) % 2 == 0 and (x * 7 + y * 3) % 5 < 2):
                c.mix(x, y, (150, 160, 214), .3 if d < 3 else .18)
    return c


def _ground(c):
    """The hills, the hamlet, the firs and the hill it stands on."""
    c.under(lambda x: 29 - 4 * math.sin(x / 11 + .6) - 1.5 * math.sin(x / 4), RIDGE_FAR)
    c.under(lambda x: 32 - 2.5 * math.sin(x / 8 + 2.6), RIDGE)
    for x, y in ((72, 32), (78, 33), (84, 32)):                        # a hamlet in the valley, its windows lit
        c.stamp(["..rr..", ".rrrr.", "rrrrrr", ".www..", ".wlw.."], x - 2, y - 3, {"r": ROOF, "w": HOUSE, "l": WINDOW})
        c.box(x + 1, y, x + 1, y + 1, HOUSE)
        c.put(x + 2, y - 4, ROOF)                                     # its chimney
    for x, base, h in ((2, 42, 15), (7, 42, 11), (12, 42, 8), (94, 42, 14), (89, 42, 10)):
        pine(c, x, base, h, PINE)
    c.under(hill_top, HILL_SHADE)
    for x in range(W):                                                # the hill, lit on the moon's side
        top = round(hill_top(x))
        c.put(x, top, HILL_LIT if x < 60 else HILL)
        for y in range(top + 1, H):
            c.put(x, y, HILL if y < top + 5 - (x > 60) * 2 + WAVER[(x // 2) % 16] else HILL_SHADE if y < top + 9 else HILL_DARK)
    for x, y in TUFTS:
        for dx, dy in ((-1, -1), (0, 0), (1, -2), (1, -1), (2, 0)):
            if dy > -2:                                               # the tall blade moves: nuit_etoilee
                c.put(x + dx, y + dy, HILL_LIT if x < 60 else HILL_LIT_FAR)


def twinkle(c, x, y, size, ink):
    """A star: a point, a cross, or a cross with long arms."""
    c.put(x, y, STAR)
    for r in range(1, size + 1):
        for dx, dy in ((r, 0), (-r, 0), (0, r), (0, -r)):
            c.put(x + dx, y + dy, ink if r == size else STAR)


def nuit_etoilee(f):
    """The moon's glow breathes, every star blinks in its own turn, smoke rises from the hamlet, a breeze lifts the grass."""
    c = _nuit()
    breath = round(swing(f))                                          # -1, 0 or 1: steps, or every cell changes on every frame
    reach = 11 + breath
    for y in range(0, 28):                                            # the glow, lighter than any band behind it
        for x in range(0, 34):
            d = math.hypot(x - 16, y - 12)
            if d < reach + 2.6:
                c.mix(x, y, GLOW, .25 + .04 * breath if d < reach else .1)
    for y in range(3, 23):
        for x in range(6, 28):
            if math.hypot(x - 16, y - 12) <= 8.3 and math.hypot(x - 20.5, y - 9.5) > 7.4:
                c.put(x, y, MOON_SHADE if math.hypot(x - 17.2, y - 10.6) > 8.3 and y > 13 else MOON)
    for i, (x, y) in enumerate(((3, 4), (30, 10), (27, 20), (41, 3), (52, 6), (58, 13), (68, 2), (66, 17), (73, 25), (82, 3), (93, 14), (85, 21), (5, 24), (79, 9), (91, 22), (35, 15))):
        if not lit(f, 7 * i, 4):
            c.put(x, y, STAR if lit(f, 7 * i + 8, 3) else STAR_DIM)
    for i, (x, y) in enumerate(DUST):
        c.mix(x, y, STAR, .15 + .55 * max(0, swing(f, 5 * i)))
    for i, (x, y, size, ink) in enumerate(((31, 5, 2, STAR), (64, 9, 2, STAR), (78, 16, 2, STAR_WARM), (89, 8, 2, STAR), (47, 2, 1, STAR_WARM), (72, 4, 1, STAR), (70, 21, 1, STAR), (28, 25, 1, STAR_WARM), (92, 18, 1, STAR))):
        beat = (f + 5 * i) % 16                                       # each shrinks to a point in its own turn
        twinkle(c, x, y, max(0, size - (1 if beat in (5, 6, 11, 12) else 2 if 7 <= beat <= 10 else 0)), ink)
    for x, y in ((74, 28), (86, 28)):                                 # smoke, a little to the side as it thins
        for i in range(4):
            u = along(f, 4 * i + x)
            at, up = x + round(1.4 * u * math.sin(6 * u + x)), y - round(11 * u)
            c.mix(at, up, SMOKE, .8 * (1 - u))
            if u > .3:
                c.mix(at + 1, up, SMOKE, .6 * (1 - u))
    _ground(c)
    for i, (x, y) in enumerate(((72, 32), (78, 33), (84, 32))):          # a candle behind each window
        if lit(f, 6 * i, 3):
            c.put(x, y + 1, (255, 236, 170))
    for i, (x, y) in enumerate(TUFTS):
        tall = lit(f, 5 * i, 10)
        c.put(x + (1 if tall else 2), y - (2 if tall else 1), HILL_LIT if x < 60 else HILL_LIT_FAR)
    return c


PLACES = {"nuit_etoilee": nuit_etoilee}
