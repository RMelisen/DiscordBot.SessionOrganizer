"""Under a great sky: the starry night."""
import math

from places.kit import H, W, Canvas, still

# ---- Nuit étoilée: a bare hill, a crescent moon, twinkling stars -------------------------------

NIGHT = [(26, 34, 78), (34, 50, 102), (46, 72, 128), (66, 98, 152)]                      # top to horizon
MOON, MOON_SHADE, GLOW = (255, 236, 156), (236, 196, 102), (140, 168, 214)
STAR, STAR_WARM, STAR_DIM = (250, 246, 226), (255, 222, 130), (136, 164, 208)
RIDGE_FAR, RIDGE, PINE = (58, 86, 134), (38, 62, 104), (22, 40, 76)
HILL_LIT, HILL, HILL_SHADE, HILL_DARK = (132, 176, 150), (62, 112, 112), (44, 86, 98), (30, 62, 80)
ROOF, HOUSE, WINDOW = (92, 58, 84), (120, 122, 152), (255, 206, 112)
WAVER = [0, 0, 1, 1, 1, 0, 0, -1, -1, 0, 0, 1, 0, 0, -1, 0]


def pine(c, x, base, h, ink):
    """A fir seen from afar: tiers widening down, its trunk hidden."""
    for j in range(h):
        half = (j % 4 + j // 3) // 2
        c.box(x - half, base - h + j, x + half, base - h + j, ink)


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
    for y in range(0, 26):                                            # the moon's glow, lighter than any band behind it
        for x in range(2, 32):
            d = math.hypot(x - 16, y - 12)
            if d < 13:
                c.mix(x, y, GLOW, .26 if d < 10.6 else .1)
    for y in range(3, 23):
        for x in range(6, 28):
            if math.hypot(x - 16, y - 12) <= 8.3 and math.hypot(x - 20.5, y - 9.5) > 7.4:
                c.put(x, y, MOON_SHADE if math.hypot(x - 17.2, y - 10.6) > 8.3 and y > 13 else MOON)
    for x, y in ((3, 4), (30, 10), (27, 20), (41, 3), (52, 6), (58, 13), (68, 2), (66, 17), (73, 25), (82, 3), (93, 14), (85, 21), (5, 24), (79, 9), (91, 22), (35, 15)):
        c.put(x, y, STAR_DIM)
    c.under(lambda x: 29 - 4 * math.sin(x / 11 + .6) - 1.5 * math.sin(x / 4), RIDGE_FAR)
    c.under(lambda x: 32 - 2.5 * math.sin(x / 8 + 2.6), RIDGE)
    for x, y in ((72, 32), (78, 33), (84, 32)):                        # a hamlet in the valley, its windows lit
        c.stamp(["..rr..", ".rrrr.", "rrrrrr", ".www..", ".wlw.."], x - 2, y - 3, {"r": ROOF, "w": HOUSE, "l": WINDOW})
        c.box(x + 1, y, x + 1, y + 1, HOUSE)
    for x, base, h in ((2, 42, 15), (7, 42, 11), (12, 42, 8), (94, 42, 14), (89, 42, 10)):
        pine(c, x, base, h, PINE)
    c.under(hill_top, HILL_SHADE)
    for x in range(W):                                                # the hill, lit on the moon's side
        top = round(hill_top(x))
        c.put(x, top, HILL_LIT if x < 60 else HILL)
        for y in range(top + 1, H):
            c.put(x, y, HILL if y < top + 5 - (x > 60) * 2 + WAVER[(x // 2) % 16] else HILL_SHADE if y < top + 9 else HILL_DARK)
    for x, y in ((22, 38), (28, 41), (70, 38), (66, 42), (36, 38), (12, 41), (80, 41)):
        for dx, dy in ((-1, -1), (0, 0), (1, -2), (1, -1), (2, 0)):
            c.put(x + dx, y + dy, HILL_LIT if x < 60 else (92, 140, 130))
    return c


def twinkle(c, x, y, size, ink):
    """A star: a point, a cross, or a cross with long arms."""
    c.put(x, y, STAR)
    for r in range(1, size + 1):
        for dx, dy in ((r, 0), (-r, 0), (0, r), (0, -r)):
            c.put(x + dx, y + dy, ink if r == size else STAR)


def nuit_etoilee(f):
    c = _nuit()
    for i, (x, y, size, ink) in enumerate(((31, 5, 2, STAR), (64, 9, 2, STAR), (78, 16, 2, STAR_WARM), (89, 8, 2, STAR), (47, 2, 1, STAR_WARM), (72, 4, 1, STAR), (70, 21, 1, STAR), (28, 25, 1, STAR_WARM), (92, 27, 1, STAR))):
        beat = (f + 5 * i) % 16                                       # each shrinks in its own turn
        twinkle(c, x, y, size - (1 if beat in (6, 7, 10, 11) else 2 if beat in (8, 9) and size > 1 else 1 if beat in (8, 9) else 0), ink)
    return c


PLACES = {"nuit_etoilee": nuit_etoilee}
