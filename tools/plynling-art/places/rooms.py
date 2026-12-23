"""Indoors: the throne room."""
import math

from places.kit import H, W, Canvas, lit, still, swing

# ---- Royal: a throne to the right, purple hangings, a red carpet --------------------------------

WALL, WALL_LINE, SKIRTING = (66, 82, 124), (56, 70, 110), (44, 54, 90)
STONE_LIT, STONE, STONE_SHADE = (190, 180, 204), (150, 138, 172), (110, 98, 138)
DRAPE_LIT, DRAPE, DRAPE_SHADE, DRAPE_DARK = (138, 84, 184), (104, 56, 150), (74, 38, 112), (50, 26, 80)
GOLD_LIT, GOLD, GOLD_SHADE, GOLD_DARK = (255, 232, 142), (240, 184, 78), (190, 122, 58), (122, 72, 48)
RED_LIT, RED, RED_SHADE, RED_DARK = (226, 86, 78), (188, 48, 62), (142, 32, 60), (98, 24, 52)
FLOOR_LIT, FLOOR, FLOOR_SHADE = (86, 70, 118), (66, 52, 96), (48, 38, 76)
GEM_LIT, GEM, GEM_SHADE = (196, 244, 250), (84, 178, 226), (48, 108, 180)
FLAME, FLAME_CORE, WAX = (255, 170, 72), (255, 240, 170), (240, 230, 214)
CANDLELIGHT, SPARKLE = (255, 178, 96), (255, 250, 222)
SPARKLES = [(70, 9, 0), (86, 20, 9), (66, 20, 5), (78, 3, 12), (22, 22, 3), (73, 30, 14)]    # x, y, phase: where the gold catches the flames
FLOOR_Y = 33


def folds(c, x0, x1, y0, y1, edge=lambda y: 0):
    """A hanging between two columns, its folds straight down; `edge` widens it row by row."""
    for y in range(y0, y1 + 1):
        e = edge(y)
        for x in range(x0, x1 + e + 1):
            k = (x - x0) % 6
            c.put(x, y, DRAPE_LIT if k == 1 else DRAPE if k in (0, 2, 3) else DRAPE_SHADE if k == 4 else DRAPE_DARK)


@still
def _walls():
    c = Canvas(WALL)
    for row, y in enumerate(range(0, FLOOR_Y, 6)):                      # large stones, barely drawn
        c.box(0, y, W - 1, y, WALL_LINE)
        for x in range(6 + 7 * (row % 2), W, 14):
            c.box(x, y, x, y + 5, WALL_LINE)
    c.box(0, FLOOR_Y, W - 1, H - 1, FLOOR)
    c.box(0, FLOOR_Y, W - 1, FLOOR_Y, FLOOR_LIT)
    c.box(0, FLOOR_Y - 2, W - 1, FLOOR_Y - 1, SKIRTING)
    c.box(0, 43, W - 1, 43, FLOOR_SHADE)
    c.box(0, 36, W - 1, 42, RED)                                        # the carpet, along the room to the throne
    c.box(0, 36, W - 1, 36, GOLD)
    c.box(0, 37, W - 1, 37, RED_LIT)
    c.box(0, 41, W - 1, 41, RED_SHADE)
    c.box(0, 42, W - 1, 42, GOLD_SHADE)
    for x in range(3, 68, 8):
        c.put(x, 42, GOLD_LIT)
        c.put(x + 4, 36, GOLD_LIT)
    return c


def royal(f):
    """The three flames dance and their light breathes on the wall, the gold catches it here and there, the tied curtain stirs."""
    c = _walls()
    reach = 12 + round(1.4 * swing(f) + .6 * swing(3 * f, 5))
    for y in range(4, FLOOR_Y):
        for x in range(6, 42):
            d = math.hypot(x - 22.5, (y - 14) * 1.1)
            if d < reach + 5:
                c.mix(x, y, CANDLELIGHT, .3 if d < reach - 4 else .18 if d < reach else .08)
    folds(c, 64, 95, 0, FLOOR_Y - 1)                                     # hangings: behind the throne, and tied back on the left
    folds(c, 0, 5, 0, 35, lambda y: round(9 * (1 - (y / 23) ** 3)) if y < 23 else round((6 + swing(f, 4)) * math.sqrt((y - 23) / 12)))
    c.box(0, 22, 5, 22, GOLD)                                           # its cord, no wider than the gathered cloth, and the tassel
    c.box(0, 23, 5, 23, GOLD_SHADE)
    c.box(3, 24, 4, 24, GOLD_LIT)
    c.box(3, 25, 4, 27, GOLD)
    c.put(4, 27, GOLD_SHADE)
    for x in range(64):                                                # swags along the top, fringed with gold, tied up over the middle: a hat goes there
        k = (x % 16 - 7.5) / 8
        low = round(1 + 4 * (1 - k * k))
        for y in range(low):
            c.put(x, y, DRAPE_LIT if y == low - 4 else DRAPE if y > low - 6 else DRAPE_SHADE)
        c.put(x, low, GOLD_LIT if x % 5 == 0 and lit(f, x, 5) else GOLD)
        c.put(x, low + 1, GOLD_SHADE if x % 2 else GOLD)

    c.box(64, 39, 95, 43, STONE_SHADE)                                  # the dais, two steps, the carpet running up it
    c.box(66, 35, 95, 38, STONE)
    c.box(66, 35, 95, 35, STONE_LIT)
    c.box(64, 39, 95, 39, STONE_LIT)
    c.box(64, 40, 95, 41, STONE)
    c.box(71, 35, 85, 43, RED)
    c.box(71, 35, 85, 35, RED_LIT)
    c.box(71, 39, 85, 39, RED_LIT)
    c.box(71, 38, 85, 38, RED_SHADE)
    for x in (71, 85):
        c.box(x, 35, x, 43, GOLD)

    c.box(70, 9, 86, 28, GOLD_SHADE)                                    # the throne: its back,
    c.box(70, 9, 85, 27, GOLD)
    c.box(70, 9, 70, 27, GOLD_LIT)
    c.box(70, 9, 85, 9, GOLD_LIT)
    c.box(72, 11, 84, 27, RED_SHADE)
    c.box(72, 11, 83, 26, (170, 40, 72))
    for x, y in ((75, 14), (81, 14), (78, 17), (75, 20), (81, 20)):
        c.put(x, y, RED_DARK)
        c.put(x - 1, y - 1, RED_LIT)
    for x, top in ((70, 6), (86, 6), (74, 6), (82, 6), (78, 3)):        # the crown along its top,
        c.box(x - (x == 86), top + 1, x + (x != 86), 8, GOLD)
        c.put(x, top, GOLD_LIT)
    c.box(77, 5, 79, 7, GEM)
    c.put(77, 5, GEM_LIT)
    c.put(79, 7, GEM_SHADE)
    c.box(69, 26, 87, 28, RED_LIT)                                      # its seat and apron,
    c.box(69, 28, 87, 28, RED)
    c.box(69, 29, 87, 31, GOLD)
    c.box(69, 31, 87, 31, GOLD_SHADE)
    c.box(72, 32, 84, 34, DRAPE_DARK)
    for x0, x1 in ((66, 69), (87, 90)):                                 # its arms and legs
        c.box(x0, 22, x1, 34, GOLD)
        c.box(x0, 22, x0, 34, GOLD_LIT)
        c.box(x1, 23, x1, 34, GOLD_SHADE)
        c.box(x0 - 1, 20, x1, 22, GOLD)
        c.box(x0 - 1, 20, x1, 20, GOLD_LIT)
        c.box(x0, 34, x1, 34, GOLD_DARK)

    c.box(22, 20, 22, 34, GOLD)                                         # a tall candelabrum
    c.box(23, 20, 23, 34, GOLD_SHADE)
    c.box(17, 22, 28, 22, GOLD)
    c.box(17, 23, 28, 23, GOLD_SHADE)
    for x in (17, 22, 27):
        c.box(x, 17 - (x == 22) * 2, x + 1, 21 - (x == 22), WAX)
        c.box(x - 1, 21 - (x == 22), x + 2, 21 - (x == 22), GOLD_LIT)
    c.box(20, 34, 25, 34, GOLD)
    c.box(19, 35, 26, 35, GOLD_SHADE)
    for i, (x, y) in enumerate(((17, 16), (22, 14), (27, 16))):          # the flames: tall, leaning, short, leaning back
        shape = (f + 3 * i) // 2 % 4
        c.box(x, y - 1, x + 1, y, FLAME)
        c.put(x + (shape in (1, 2)), y - 2, FLAME)
        if shape != 2:
            c.put(x + (shape == 1), y - 3, FLAME)
        if shape == 0:
            c.put(x, y - 4, FLAME)
        c.put(x, y, FLAME_CORE)
        c.put(x + 1, y - (shape == 0), FLAME_CORE)
    for x, y, phase in SPARKLES:
        if lit(f, phase, 4):
            c.put(x, y, SPARKLE)
            if lit(f, phase - 1, 2):
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    c.put(x + dx, y + dy, SPARKLE)
    return c


PLACES = {"royal": royal}
