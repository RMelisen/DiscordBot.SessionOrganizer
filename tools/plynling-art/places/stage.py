"""On stage: red velvet, footlights, a painted town."""
import math

from places.depth import ball, noise, tone
from places.kit import H, W, Canvas, along, lit, still, swing

VELVET = [(255, 128, 122), (228, 66, 82), (182, 34, 64), (130, 22, 56), (84, 16, 48), (50, 12, 40)]
GILT = [(255, 246, 186), (255, 214, 108), (232, 160, 62), (170, 100, 52), (104, 58, 48)]
BOARDS = [(255, 220, 160), (238, 180, 118), (202, 136, 92), (152, 94, 78), (100, 60, 66), (62, 38, 54)]
DUSK = [(250, 214, 190), (206, 194, 214), (150, 170, 220), (108, 134, 202), (78, 100, 172)]                              # the painted sky, horizon to top
PAINT_FAR, PAINT = [(160, 164, 214), (132, 138, 194)], [(120, 120, 186), (88, 90, 156), (64, 66, 126)]
PANE = (255, 226, 150)
BEAM = (255, 244, 206)
STAGE = 30                                                             # the row where the painted cloth meets the boards


def folds(c, x0, x1, top, bottom, step, gather=0.0, sway=0.0, hem=True, dim=0.0):
    """Velvet hanging in folds between two edges (functions of the row): each fold a rounded column, deeper at the foot."""
    for y in range(top, bottom + 1):
        a, b = x0(y), x1(y)
        n = max(1, round(abs(x1(bottom) - x0(bottom)) / step))
        for x in range(round(a), round(b) + 1):
            u = (x - a) / max(1, b - a)
            fold = (u * n + .22 * math.sin(y / 9 + 2 * u) + sway * (y - top) / (bottom - top)) % 1
            value = .82 - 1.05 * abs(fold - .34) ** 1.1 - (.35 if fold > .88 else 0) - gather * (1 - (y - top) / (bottom - top)) - dim
            c.put(x, y, tone(VELVET, value))
        if hem and y >= bottom - 1:
            for x in range(round(a), round(b) + 1):
                c.put(x, y, GILT[1 if (x + y) % 3 else 3])


@still
def _cloth():
    """The painted cloth at the back: a town at dusk, a big paper moon; then the boards running to it."""
    c = Canvas()
    for y in range(STAGE):
        for x in range(W):
            c.put(x, y, DUSK[min(4, max(0, round((STAGE - 4 - y) / 5.2 + .5 * (noise(x / 9, y / 3, 3) - .5))))])
    for x, w, h, roof in ((26, 6, 6, 3), (33, 5, 8, 4), (39, 7, 5, 3), (47, 5, 9, 5), (53, 7, 6, 3), (61, 5, 8, 3), (67, 6, 6, 4)):          # far roofs
        c.box(x, STAGE - 3 - h, x + w, STAGE - 1, PAINT_FAR[1])
        for j in range(roof):
            c.box(x + j, STAGE - 4 - h - j, x + w - j, STAGE - 4 - h - j, PAINT_FAR[0])
    for x, w, h, roof in ((19, 10, 11, 4), (66, 10, 7, 3), (60, 5, 6, 3), (30, 5, 5, 3)):                                                    # nearer houses, at the sides
        c.box(x, STAGE - 1 - h, x + w, STAGE - 1, PAINT[1])
        c.box(x + w - 1, STAGE - 1 - h, x + w, STAGE - 1, PAINT[2])
        for j in range(roof):
            c.box(x - 1 + j, STAGE - 2 - h - j, x + w + 1 - j, STAGE - 2 - h - j, PAINT[2])
        for dx, dy in ((2, 3), (4, 3), (2, 7), (4, 7)):
            if dy < h - 1:
                c.box(x + dx, STAGE - 1 - h + dy, x + dx, STAGE - h + dy, PANE)
    for y in range(STAGE, H):                                         # the boards, each running to one point behind the cloth
        for x in range(W):
            near = (y - 18) / 26
            board = (x - 48) / near / 8.6 + 40
            seam = board % 1 < .13 / near
            value = .6 + .1 * (noise(math.floor(board), 1, 5) - .5) * 1.4 - .42 * max(0, abs(x - 48) - 22) / 26 - .3 * (y < STAGE + 1)
            c.put(x, y, tone(BOARDS, value - (.2 if seam else 0)))
    return c


def _lamp(c, x, on):
    """A footlight seen from the hall: the back of a gilt shell, its light spilling over the top."""
    c.box(x - 1, H - 4, x + 1, H - 4, (255, 255, 236) if on else GILT[1])
    c.stamp(["aabbc", ".bcd."], x - 2, H - 3, dict(zip("abcd", GILT[1:])))


def velours(f):
    """The curtains stir, the spotlight's edge breathes with dust turning in it, the paper moon sways, stars and footlights flicker."""
    c = _cloth()
    sway = swing(f)
    c.box(68, 0, 68, 12, PAINT[1])                                     # a paper moon on its thread
    ball(c, 68, 14 + round(.6 * sway), 3.6, 3.6, [(255, 252, 220), (255, 232, 160), (240, 192, 112)], 0, gain=1.2)
    for x, y, phase in ((38, 9, 0), (45, 13, 6), (53, 8, 11), (59, 14, 3), (32, 13, 8)):                                                   # tin stars
        c.stamp([".a.", "aba", ".a."] if not lit(f, phase, 5) else ["...", ".b.", "..."], x - 1, y - 1, {"a": (232, 226, 236), "b": (255, 252, 226)})
    wide = 17 + .8 * swing(2 * f, 3)                                    # the spotlight: a pool on the boards, a cone in the air
    for y in range(STAGE, H):
        for x in range(W):
            d = math.hypot((x - 48) / wide, (y - 38.6) / 4.6)
            if d < 1:
                c.put(x, y, tuple(min(255, round(v * k)) for v, k in zip(c.px[x, y], (1.24, 1.26, 1.24) if d < .84 else (1.12, 1.12, 1.1))))
    for y in range(6, 37):
        x0, x1 = 78 - (y - 6) * 1.5, 82 - (y - 6) * .56
        for x in range(round(x0), round(x1) + 1):
            c.mix(x, y, BEAM, .15 if x > x0 + 1 and x < x1 - 1 else .08)
    for i in range(9):                                                # dust in it
        u = along(f, 5 * i)
        x, y = 50 + 22 * noise(i * 1.9, 1, 7) + 1.4 * math.sin(6 * u + i), 30 - 16 * noise(i * 2.3, 4, 7) - 3 * u
        c.mix(round(x), round(y), BEAM, .8 * math.sin(math.pi * u))
    for x0, x1, dim in ((lambda y: -2, lambda y: 25 - 5 * (y / 38) ** 2, .26), (lambda y: 73 + 4 * (y / 38) ** 2, lambda y: 98, .34)):             # the second pair, in the shade
        folds(c, x0, x1, 0, 36, 4.4, sway=.05 * sway, dim=dim)
    c.box(0, 37, 20, 38, BOARDS[5])
    c.box(77, 37, 95, 38, BOARDS[5])
    left = lambda y: 21 - 11.5 * math.sin(math.pi * min(1, max(0, (y - 5) / 40))) ** 1.4 - 1.5 * (y > 27)                                          # the great ones, drawn aside by a cord
    right = lambda y: 76 + 11 * math.sin(math.pi * min(1, max(0, (y - 5) / 40))) ** 1.4 + 1.5 * (y > 27)
    folds(c, lambda y: -5, left, 0, 41, 4.6, sway=.08 * sway)
    folds(c, right, lambda y: 101, 0, 41, 4.6, sway=-.08 * sway, dim=.08)
    for x0, x1, way in ((0, 11, 1), (86, 95, -1)):                       # their cords, and a tassel
        for x in range(x0, x1 + 1):
            t = (x - x0) / (x1 - x0) if way > 0 else (x1 - x) / (x1 - x0)
            y = 27 - round(3 * t * t) + round(2 * math.sin(math.pi * t))
            c.put(x, y, GILT[0 if x % 3 else 2])
            c.put(x, y + 1, GILT[2 if x % 3 else 3])
    for x in (8, 88):
        c.box(x, 28, x + 1, 29, GILT[1])
        for j in range(4):
            c.box(x - 1 + (j > 1 and sway > .5), 30 + j, x + 2 + (j > 1 and sway > .5), 30 + j, GILT[2 if j % 2 else 1])
    for x in range(W):                                                # the pelmet: velvet swags under a gilt rail
        u = (x - 48) / 16
        drop = 3.4 + 4.6 * abs(math.sin(math.pi * (u + .5))) ** .8
        for y in range(2, round(drop) + 1):
            k = (y - 2) / drop
            c.put(x, y, tone(VELVET, .78 - .5 * ((k * 3 + .4 * abs(math.sin(math.pi * (u + .5)))) % 1) - .14 * abs(x - 40) / 50))
        c.put(x, round(drop) + 1, GILT[1 if x % 2 else 3])
        c.put(x, 0, GILT[1 if x % 8 else 0])
        c.put(x, 1, GILT[3 if x % 8 else 2])
    for x in range(W):                                                # the edge of the stage, and the footlights along it
        c.box(x, H - 3, x, H - 1, BOARDS[4 if noise(x / 3, 1, 9) > .5 else 5])
        c.put(x, H - 3, BOARDS[2 if 24 < x < 72 else 3])
    for x, phase in ((4, 0), (15, 5), (26, 9), (37, 2), (48, 13), (59, 7), (70, 11), (81, 3), (92, 8)):
        on = not lit(f, phase, 2)
        for y in range(36, 41):
            for u in range(-4, 5):
                d = math.hypot(u / 4.6, (y - 41) / 5)
                if d < 1 and on and not (30 < x + u < 66 and y < 40):
                    c.mix(x + u, y, (255, 230, 160), .5 if d < .6 else .24)
        _lamp(c, x, on)
    return c


# The colours that stay lit when an aura changes the light (air.py): the windows, the lamps and the stars, then the paper
# moon, whose colours change where the spotlight crosses it.
LIT = {"velours": (PANE, (255, 255, 236), (255, 252, 226), (255, 252, 220), (255, 232, 160), (255, 251, 219), (255, 251, 218), (255, 233, 164), (255, 234, 167), (242, 200, 126))}
PLACES = {"velours": velours}
