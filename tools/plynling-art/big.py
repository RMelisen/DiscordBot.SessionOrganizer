"""The hats, the held items and what is worn on the cap, as a Plynling's card shows them: bigger, each at the size
that suits it.

Everywhere else (visits, events, the journal, the stats) they stay as accessories.py draws them. On the
card there is room, so each has a second drawing here. It is made once per shape, on the content face at
rest (`still`), and the bot moves it up and down with the body (`offsets`): nothing else about one of them
changes from one frame or one face to the next. Everything not here (the sugegasa, already cut to each cap,
and what goes at the neck, on the eyes or on the hands) shows its small drawing on the card too.

The bow, the flower and the kanzashi are drawn in big_head.py. They lie on the cap, so their stills also hold
black half-clear cells: a shadow, which the bot lets fall on the Plynling and never on the place.

The rule of sizes: what fits in a hand is at most about half the body's width (14 cells); a toy, a lamp or
a balloon a little more; what is long in life stays long. A hat is at most 10 rows tall, which is what
fits above the Amanite at the top of its hop, and sits two rows into the cap.

What an item is comes from its name in CosmeticCatalog and its shop icon: look at both before drawing.

    python big.py --check [item…]     # what may not ship: cut off, over the face, in the ground…
    python big.py <outdir>            # four sheets: hats.png, held.png (beside the small ones), head.png, colours.png
    python big.py --blend             # for each item, the places it disappears into the most
"""
import math
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache

from PIL import Image, ImageDraw, ImageFont

import accessories as acc_
import big_head
from accessories import ACCESSORIES, INKS, Pen, looks, loop, measured, recolour
from big_head import HEAD
from common import N, SPECIES, rows
from motion import FRAMES
from places import PLACES

# Every item is drawn on one canvas, in cells: the sprite sits in its middle, its foot at the bottom as in
# every layer. 12 cells to each side is as far as the lantern's light goes; above is all a place leaves.
CANVAS, AT = (56, 41), (12, 9)
STATES = ("happy", "content", "sad", "hungry", "starving", "frozen", "sleeping", "sick")      # the card's faces
SHAPES = [(sp, stage) for sp in SPECIES for stage in ("adult", "baby")]
GROUND = 28                                 # the feet's last row
WIDE_CAP = 24                               # an adult's cap this wide takes the large hat
SETTLE = {("mystique", "adult"): 1, ("coprin", "adult"): 1}   # narrow, pointed caps: a row lower still
DEEPER = {"couronne_fleurs": 2}             # a garland goes round the cap: its ends hang lower than its middle
NOT_BIG = {"sugegasa"}                      # cut to each cap already

# The fingers round what is held, in the body's own colours: lit, mid, shaded.
FINGERS = {"mystique": ((244, 238, 248), (212, 200, 226), (188, 174, 208)),
           "dore": ((250, 226, 150), (238, 204, 116), (212, 170, 84))}
PALE_FINGERS = ((255, 252, 242), (238, 222, 196), (212, 190, 162))


# ---- the hats: (large, small), the bottom row two rows into the cap ----------------------

HATS = {
    "chapeau_paille": (rows("""
        .......DDDDDD.......
        .....DD444455DD.....
        ....D4444555558D....
        ....D4455555588D....
        ....DrrrrrrrrRRD....
        ..DDDRrrrrrrRRRDDD..
        .D4444444555555588D.
        D444DD55555558DD588D
        D88D..DDDDDDDD..D88D
        .DD..............DD."""), rows("""
        .....DDDD.....
        ...DD4455DD...
        ...D444558D...
        ...DrrrrRRD...
        .DDDrrrRRRDDD.
        D444455555588D
        D8D44555588D8D
        .D.DDDDDDDD.D.""")),
    "haut_de_forme": (rows("""
        ...=kkkkkkkkkk=...
        ...=hhHHHHHHkk=...
        ...=hhHHHHHHkk=...
        ...=hHHHHHHHkk=...
        ...=hHHHHHHHkk=...
        ...=rrrrrrrRRR=...
        .===RrrrrrRRRR===.
        =hhhh========HHHk=
        =hHHHHHHHHHHHHkkk=
        .==............==."""), rows("""
        ..=kkkkkk=..
        ..=hHHHHk=..
        ..=hHHHHk=..
        ..=hHHHHk=..
        ..=rrrrRR=..
        ==R====RR===
        =hhHHHHHHkk=
        .==......==.""")),
    "couronne": (rows("""
        .D.....DD.....D.
        DlD...DlgD...DgD
        DlgD.DllggD.DggD
        DlggDllggggDggdD
        DlggglgggggggddD
        DlgbbggrrggbbgdD
        DlgbvggrRggbvgdD
        DllggggggggggddD
        .DDDddddddddDDD."""), rows("""
        D...DD...D
        lD.DlgD.Dg
        lgDlgggDgd
        lggggggggd
        lgbgrrgbgd
        .DDddddDD.""")),
    "bonnet": (rows("""
        .......GssG.......
        ......Gww3sG......
        ....@@@GssG@@@....
        ...@111112222&@...
        .@1112112112122&@.
        .@1121121121122&@.
        @@@@@@@@@@@@@@@@@@
        Gww3w33w33w33s3ssG
        G3w33w33w33s33sssG
        .GGGG........GGGG."""), rows("""
        .....GG.....
        ....GwsG....
        ...@@GG@@...
        ..@111222@..
        .@11211212@.
        .@12112122@.
        Gw3w33w3s3sG
        G33w33s33ssG
        .GGG....GGG.""")),
    "casquette": (rows("""
        .....vvvvvvv........
        ...vvjjBBwwwvv......
        ..vjjBBBwwwwwsv.....
        .vjjBBBBwwwwwwsv....
        .vjBBBBBwwwwwwsv....
        vjjBBBBBwwwwwssJv...
        vBBBBBBJvvvvvvvvvvv.
        vBBBBBJvjBBBBBBBBBJv
        .vvvvvvvJJJJJJJJJJv."""), rows("""
        ...vvvvv......
        .vvjBwwwvv....
        .vjBBwwwwsv...
        vjBBBwwwwsJv..
        vBBBBvvvvvvvv.
        vBBBvjBBBBBBJv
        .vvvvJJJJJJJv.""")),
    "couronne_fleurs": (rows("""
        .........p.P........
        ......6.pPPPP.6.....
        ....6ffF.PyP.fff6...
        ..6ffFffPPPqPfFfff..
        .w.wFf77.P.q.77fy.y.
        wwwwwF.........yyyyE
        .wywfF.........FyXyf
        wwwsw7.........yyyEy
        .w.s7...........y.E."""), rows("""
        ......p.P.....
        ...6fpPPPPf6..
        w.wfFfPyPfFy.y
        wwwF7PPPqP7yyE
        wyw7..P.q..yXy
        wwsF.......yyE
        w.s........y.E""")),
    "chapeau_chinois": (rows("""
        .........ld.........
        .........gD.........
        ........@rR@........
        .......@erRR@.......
        .....@@eerrRR@@.....
        ...@@eerrrrrRRR@@...
        .@@eerrrrrrrrrRRRR@.
        DllggggggggggggggddD
        .DDDDDDDDDDDDDDDDDD."""), rows("""
        ......ld......
        .....@rR@.....
        ....@erRR@....
        ..@@eerrRR@@..
        .@eerrrrrRRR@.
        DlgggggggggddD
        .DDDDDDDDDDDD.""")),
    "bonnet_nuit": (rows("""
        .......vvvvvvv......
        .....vvjjBBBBJvv....
        ....vjBBByBBBBBJv...
        ...vjByBBBBBvvJJJv..
        ...vjBBBBBByJv.GwG..
        ..vjBBBByBBBJv.wwsG.
        ..vjByBBBBBBBJvGssG.
        .GGGGGGGGGGGGGGG.G..
        GwwswwwswwwswwwssG..
        GwswwwswwwswwwsssG.."""), rows("""
        ....vvvvv.....
        ..vvjBBBJvv...
        .vjBByBBBJJv..
        .vjBBBBBvvJv..
        .vByBBByBJGwG.
        GGGGGGGGGGwsG.
        GwwswwswwsGG..
        GwswwswwssG...""")),
    "chapeau_champignon": (rows("""
        ......@@@@@@@@......
        ....@@eewwwrrR@@....
        ..@@eerwwwwrrrRR@@..
        .@eerrrwwwrrrwwwRR@.
        .@ewwwrrrrrrwwwwwR@.
        @ewwwwwrrrrrrwwwwRR@
        @erwwwrrrwwwrrrrrRR@
        @RRRRRRRwwwRRRRRRRR@
        .@4545454545454588@.
        ..@@@@........@@@@.."""), rows("""
        ....@@@@@@....
        ..@@ewwrrR@@..
        .@erwwwrrwwR@.
        @ewwrrrrrwwRR@
        @rwwrrwwrrrRR@
        @RRRRRwwRRRRR@
        .@4545454588@.""")),
    "aureole": (rows("""
        ...dddddddddd...
        .ddllllllllggdd.
        dlgD........DggD
        .DDggggggggddDD.
        ...DDDDDDDDDD..."""), rows("""
        ..dddddddd..
        ddllllllggdD
        dlD......DgD
        .DggggggddD.
        ..DDDDDDDD..""")),
}

# ---- what is held: the left hand's drawing, and the cell of it the hand closes on ---------


def _katana(n=13, guard=8):
    """A sheathed katana, three cells thick, up and out from the hand: a gold cap, a red-lacquer sheath lit
    from above, a gold guard across it, a black-and-white wrapped hilt."""
    g = [["."] * (n + 3) for _ in range(n + 3)]
    for i in range(n):
        lit, mid, dark = ("l", "g", "d") if i == 0 else ("e", "r", "R") if i < guard else \
                         ("l", "g", "D") if i == guard else ("w", "x", "G") if i % 2 else ("x", "w", "x")
        g[i][i + 1], g[i][i], g[i + 1][i] = lit, mid, dark
    for x, y, ch in ((guard + 2, guard - 1, "l"), (guard - 1, guard + 2, "d"), (guard + 1, guard - 1, "g"), (guard - 1, guard + 1, "g")):
        g[y][x] = ch
    return ["".join(r) for r in g], (guard + 3, guard + 3)


def _rod(n=14, w=18, h=22):
    """A fishing rod slanting up and out, its reel by the hand, the line straight down to a red and white float."""
    g = [["."] * w for _ in range(h)]
    for i in range(n):
        g[h - 5 - i][w - 1 - round(i * 0.82)] = "O" if i < 4 else "o"
    reel = w - 1 - round(3 * 0.82)
    g[h - 8][reel - 1], g[h - 7][reel - 1] = "G", "k"
    line = w - 2 - round((n - 1) * 0.82)
    for y in range(h - 5 - (n - 1) + 1, h - 6):
        g[y][line] = "t"
    for y, pair in enumerate(("rR", "rR", "ws")):
        g[h - 6 + y][line], g[h - 6 + y][line + 1] = pair
    return ["".join(r) for r in g], (w - 1, h - 5)


def _fan(radius=8.3, lo=-12, hi=125):
    """accessories._eventail, larger: the pivot in the hand, open outward and up."""
    pts = {}
    for dy in range(-10, 11):
        for dx in range(-10, 11):
            r, angle = math.hypot(dx, dy), math.degrees(math.atan2(dy, dx))
            if r > radius or not lo <= angle <= hi:
                continue
            if r >= 3.2:
                pts[dx, dy] = "R" if r > radius - 1 else "e" if int((angle - lo) // 23) % 2 else "r"
            elif r < 1 or int(angle - lo) % 46 < 12:
                pts[dx, dy] = "O"
    xs, ys = [x for x, _ in pts], [y for _, y in pts]
    g = [["."] * (max(xs) - min(xs) + 1) for _ in range(max(ys) - min(ys) + 1)]
    for (dx, dy), ch in pts.items():
        g[max(ys) - dy][max(xs) - dx] = ch
    return ["".join(r) for r in g], (max(xs), max(ys))


HELD = {
    "cafe": (rows("""
        ..s..s..
        .s..s...
        hhhhhh..
        h9999hhh
        hwwssh.h
        hwssGh.h
        hwssGhhh
        .hhhh..."""), (7, 5)),
    "glace": (rows("""
        ..qqq..
        .qmmMq.
        qmwmMNq
        qmmMMNq
        qMMMNNq
        dqNqqNq
        .dKQKd.
        .dQKQd.
        ..dKd..
        ...d..."""), (5, 7)),
    "doudou": (rows("""
        .WW...WW.
        WKXWWWXKW
        .WWWWWWX.
        .WxWWWxX.
        .WWKxKWX.
        ..WKKKX..
        ..pPPPq..
        .WWKKWXX.
        WWWKKWXWX
        .WWWWWXX.
        .WX...XX."""), (8, 8)),
    "ballon": (rows("""
        ...zzz.......
        .zzaAAzz.....
        .zawaAAz.....
        zaawAAAAz....
        zaaAAAAzz....
        zAAAAAAzz....
        .zAAAAzz.....
        .zzAAzzz.....
        ...zzz.......
        ...z.z.......
        ....t........
        ....t........
        .....t.......
        ......t......
        .......tt....
        .........tt..
        ...........tt"""), (12, 16)),
    "canne": (rows("""
        .lg.
        lggd
        lgdd
        .dD.
        .9X.
        .9X.
        .lg.
        .9X.
        .9X.
        .9X.
        .9X.
        .9X.
        .9X.
        .xx."""), (3, 5)),
    "tulipe": (rows("""
        u.u.U
        uUuUV
        uUUUV
        uUUVV
        .UVV.
        ..f..
        F.fF.
        FffF.
        ..f..
        ..f.."""), (3, 8)),
    "sucette": (rows("""
        ..qqqq....
        .qpPPPq...
        qpwwwwPq..
        qPwPPPwq..
        qPwPwPwq..
        qPPwwPPq..
        .qPPPPq...
        ..qqqqG...
        ......GG..
        .......GG.
        ........GG"""), (9, 10)),
    "onigiri": (rows("""
        ...Gh...
        ..Gwsh..
        .Gwwwsh.
        .Gwwwsh.
        Gww00wsh
        Gww00ssh
        .hh00hh."""), (7, 4)),
    "montre_gousset": (rows("""
        ......d
        .....g.
        ..lgg..
        .lwwwd.
        lwwkwwd
        gwwkkwD
        dwwwwwD
        .dwwwD.
        ..dDD.."""), (6, 1)),
    "bocal": (rows("""
        .sGGGh.
        .GhGhh.
        cwCCCCB
        cCrrCCB
        crxrRxB
        cRRRRxB
        cffFFFB
        .BBBBB."""), (6, 4)),
    "plume_doree": (rows("""
        ll........
        lllg......
        lDlggg....
        lgDgggg...
        .lgDgggd..
        .lggDggdd.
        ..ggdDgd..
        ....d.Dd..
        ...ggdDd..
        .......xZ.
        ........Z.
        .........Z"""), (9, 11)),
    "lanterne": (rows("""
        ..kkk..
        .xDgDx.
        xEylyEx
        xElllEx
        xEylyEx
        xEylyEx
        .xDgDx.
        ..kkk..
        ...r..."""), (10, 1)),
    "katana": _katana(),
    "canne_peche": _rod(),
    "eventail": _fan(),
}

# ---- colours: the small drawing's swaps, the outline following ----------------------------

# Outlines darker than anything accessories.py needed.
INKS = INKS | {"$": (62, 34, 104), "!": (128, 40, 76), "?": (62, 36, 24), "~": (92, 124, 60)}


def _outlined(colours, outlines):
    """The small drawing's swaps, each with the tones its outline takes."""
    return {name: swap | outlines.get(name, {}) for name, swap in colours.items()}


SWAPS = {
    "haut_de_forme": acc_.HAUT_DE_FORME_RUBANS, "ballon": acc_.BALLON_COLOURS, "tulipe": acc_.TULIPE_COLOURS,
    "eventail": acc_.EVENTAIL_COLOURS, "lanterne": acc_.LANTERNE_COLOURS,
    "casquette": _outlined(acc_.CASQUETTE_COLOURS, {"rouge": {"v": "@"}}),
    "bonnet_nuit": _outlined(acc_.BONNET_NUIT_COLOURS, {"rouge": {"v": "@"}, "vert": {"v": "7"}}),
    "bonnet": _outlined(acc_.BONNET_COLOURS, {"bleu": {"&": "J", "@": "v"}, "vert": {"&": "F", "@": "7"},
                                              "rose": {"&": "q", "@": "!"}, "violet": {"&": "Y", "@": "$"}}),
    "glace": _outlined(acc_.GLACE_PARFUMS, {"chocolat": {"q": "?"}, "vanille": {"q": "8"}, "pistache": {"q": "~"}}),
    "sucette": {"rose": {}, "bleue": {"p": "j", "P": "B", "q": "J"}, "verte": {"p": "6", "P": "f", "q": "F"}},
}


def _rainbow(drawing):
    """The sucette in bands from red to violet down its candy, its rim in each band's dark; the white swirl and the stick stay."""
    bands = ("rR", "Ed", "yd", "fF", "BJ", "TY")
    candy = [j for j, row in enumerate(drawing) if set(row) & set("pPq")]
    out = []
    for j, row in enumerate(drawing):
        mid, dark = bands[min(len(bands) - 1, (j - candy[0]) * len(bands) // len(candy))]
        out.append("".join(mid if ch in "pP" else dark if ch == "q" else ch for ch in row))
    return out


def coloured(drawing, acc, colour):
    return _rainbow(drawing) if colour == "arcenciel" else recolour(drawing, SWAPS.get(acc, {}).get(colour, {}))
# The lantern's light, by its colour: flat rings (radius, alpha), nearest first. Under the 90 an aura's
# particles need to land on it, and the bot never lets it fall on the Plynling.
LIGHT = {"ambree": (255, 206, 104), "rouge": (255, 150, 120), "bleue": (150, 196, 255)}
RINGS = ((6.2, 89), (9.5, 56), (13, 28))
SQUASH = 1.15


def split(acc, style):
    """« jaune_droite » -> ("jaune", "droite"); a hat's « rouge » -> ("rouge", None); no style -> (None, None)."""
    parts = style.split("_") if style else []
    side = parts.pop() if parts and parts[-1] in acc_.SIDES else None
    return (parts[0] if parts else None), side


def big_looks():
    """Every (accessory, style) with a big drawing, in catalogue order, spelled as in accessories.looks()."""
    return [(a, st) for a, st in looks() if a in HATS or a in HELD or a in HEAD]


# ---- placing them -------------------------------------------------------------------------

class Mirrored:
    """A pen for the right hand: the hands of every shape are the same distance from the middle."""

    def __init__(self, pen):
        self.pen = pen

    def put(self, x, y, c, a=255):
        self.pen.put(N - 1 - x, y, c, a)


def stamp(pen, drawing, x0, y0):
    for j, row in enumerate(drawing):
        for i, ch in enumerate(row):
            if ch != ".":
                pen.put(x0 + i, y0 + j, INKS[ch])


def _hat(pen, b, acc, colour):
    r = b.rest
    left, right = r.cap_span()
    drawing = coloured(HATS[acc][0 if b.stage == "adult" and right - left + 1 >= WIDE_CAP else 1], acc, colour)
    w = len(drawing[0])
    top = min(t for t in (r.cap_top_at(x) for x in range(16 - w // 4, 16 + w // 4)) if t is not None)
    x0, y0 = 16 - w // 2, top + 2 + SETTLE.get((b.sp, b.stage), 0) + DEEPER.get(acc, 0) - len(drawing) + 1
    if acc == "aureole":                     # it floats two rows over the cap, and glows
        y0 = top - 2 - len(drawing)
        ring = {(x0 + i, y0 + j) for j, row in enumerate(drawing) for i, ch in enumerate(row) if ch != "."}
        for x, y in sorted({(x + dx, y + dy) for x, y in ring for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))} - ring):
            pen.put(x, y, acc_.GOLD_L, 70)
    stamp(pen, drawing, x0, y0)


def _held(pen, b, acc, colour, side):
    hx, hy = b.rest.hand_l, b.rest.arms[0]
    if side == "droite":
        assert b.rest.hand_r == N - 1 - hx, "the hands aren't level with each other"
        pen = Mirrored(pen)
    drawing, (gx, gy) = HELD[acc]
    drawing = coloured(drawing, acc, colour)
    if acc == "canne":                       # it stands on the ground: a baby's is shorter
        while hy - gy + len(drawing) - 1 > GROUND:
            drawing = drawing[:-2] + drawing[-1:]
    # what would hang under the ground (a baby's hands are low) is held higher
    up = max(0, hy - gy + len(drawing) - 1 - GROUND)
    if acc == "lanterne":
        cx, cy = hx - 7, hy + 3 - up
        for y in range(-AT[1], N):
            for x in range(-AT[0], N + AT[0]):
                d = math.hypot((x - cx) / SQUASH, y - cy)
                a = next((a for r, a in RINGS if d < r), 0)
                if a:
                    pen.put(x, y, LIGHT[colour], a)
        rise = [round((3 + up) * min(x, 5) / 5) for x in range(8)]          # the stick, steeper on a baby, in one piece
        for x, y in enumerate(rise):
            for step in range(min(y, rise[max(0, x - 1)] + 1), y + 1):
                pen.put(hx - x, hy - step, INKS["o" if x else "O"])
        pen.put(hx - 7, hy - rise[7] + 1, INKS["x"])                        # the cord
    stamp(pen, drawing, hx - 1 - gx, hy - gy - up)
    lit, mid, shaded = FINGERS.get(b.sp, PALE_FINGERS)
    if side == "droite":
        lit, mid, shaded = mid, shaded, shaded
    for x, y, c in ((hx - 1, hy - 1, lit), (hx - 1, hy, mid), (hx - 1, hy + 1, shaded), (hx, hy - 1, mid)):
        pen.put(x, y, c)


@lru_cache(maxsize=None)
def _content(sp, stage):
    """A shape's content face at rest."""
    return measured("content", sp, 0, stage)[1]


def _head(pen, b, acc, colour, side):
    """On the cap, at the content face's spot whatever the face: some faces of the Coprin change its cap's shape, and
    the item would step sideways. A starving cap sags, and takes it down."""
    content = _content(b.sp, b.stage)
    x, y = big_head.spot(content, acc, side)
    drawing, (cx, cy) = big_head.drawing(content, acc, side)
    tones = big_head.tones(acc, colour)
    y += b.rest.cap_top - content.cap_top
    cells = {(x - cx + i, y - cy + j): ch for j, row in enumerate(drawing) for i, ch in enumerate(row) if ch != "."}
    for u, v in cells:                       # its shadow, which the bot lets fall on the Plynling only
        for under in ((u, v + 1), (u + 1, v + 1)):
            if under not in cells:
                pen.put(*under, (0, 0, 0), big_head.SHADOW)
    for (u, v), ch in cells.items():
        pen.put(u, v, tones[ch])


def draw(pen, b, acc, style):
    colour, side = split(acc, style)
    if acc in HATS:
        _hat(pen, b, acc, colour)
    elif acc in HEAD:
        _head(pen, b, acc, colour, side)
    else:
        _held(pen, b, acc, colour, side)


class _Lift(Pen):
    """A pen that ignores the body's own motion: `dy` rows, and no ice."""

    def __init__(self, im, dy=0):
        self.im, self.dy, self.frozen, (self.ox, self.oy) = im, dy, False, AT


def _drawn(b, acc, style, dy):
    im = Image.new("RGBA", CANVAS, (0, 0, 0, 0))
    draw(_Lift(im, dy), b, acc, style)
    return im


def still(sp, stage, acc, style):
    """The item alone on its canvas, on the content face at rest."""
    return _drawn(measured("content", sp, 0, stage)[1], acc, style, 0)


def stills(sp, stage):
    """Every (accessory, style, still) of one shape, its body measured once."""
    b = measured("content", sp, 0, stage)[1]
    return [(acc, style, _drawn(b, acc, style, 0)) for acc, style in big_looks()]


def framed(sp, stage, state, acc, style, f):
    """The item as that very frame would have it (without the ice, which the bot adds)."""
    b = measured(state, sp, f, stage)[1]
    return _drawn(b, acc, style, b.dy)


def _offsets(frames, content):
    held = [b.dy for _, b in frames]
    sag = frames[0][1].cap_top - content.cap_top              # a starving cap sags, and takes the hat with it
    return held, [dy + sag for dy in held]


def offsets(sp, stage, state):
    """How many rows lower the body is on each frame: (for what is held, for what is on the head)."""
    return _offsets(loop(state, sp, FRAMES, stage), measured("content", sp, 0, stage)[1])


# ---- what may not ship --------------------------------------------------------------------

class _Watch(_Lift):
    """Counts what a drawing asks for outside the canvas."""

    def __init__(self, im, dy):
        super().__init__(im, dy)
        self.lost = 0

    def put(self, x, y, c, a=255):
        inside = 0 <= x + self.ox < CANVAS[0] and 0 <= y + self.oy + self.dy < CANVAS[1]
        self.lost += not inside and a == 255
        super().put(x, y, c, a)


def _shape_problems(job):
    sp, stage, wanted = job
    out, name = [], f"{sp} {stage}"
    say = lambda what, look, fault: out.append(" ".join(filter(None, (name, what, *look))) + ": " + fault)
    content = measured("content", sp, 0, stage)[1]
    rest = {look: _drawn(content, *look, 0) for look in wanted}
    model = measured("content", "cepe", 0)[1]                 # an adult, on which every item was drawn
    for (acc, style), im in rest.items():
        px = im.load()
        solid = [(x - AT[0], y - AT[1]) for y in range(CANVAS[1]) for x in range(CANVAS[0]) if px[x, y][3] == 255]
        if any(12 <= x <= 19 and content.eye <= y <= content.eye + 6 for x, y in solid):
            say("", (acc, style), "over the face")
        if max(y for _, y in solid) > GROUND + 1:
            say("", (acc, style), "below the ground")
        if acc in HELD and (n := _pieces(im)) > (whole := _pieces(_drawn(model, acc, style, 0))):
            say("", (acc, style), f"in {n} pieces, not {whole}")
    for state in STATES:
        frames = loop(state, sp, FRAMES, stage)
        held, hat = _offsets(frames, content)
        for look, im in rest.items():
            lost, off, on_face, least = 0, False, False, 1.0
            for f, (body, b) in enumerate(frames):
                pen = _Watch(Image.new("RGBA", CANVAS, (0, 0, 0, 0)), b.dy)
                draw(pen, b, *look)
                lost = max(lost, pen.lost)
                dy = (held if look[0] in HELD else hat)[f]
                moved = Image.new("RGBA", CANVAS, (0, 0, 0, 0))
                moved.paste(im, (0, dy))
                # Moved up, the light's lowest row leaves a gap at the foot: light only, on the ground.
                off |= _solid(moved) != _solid(pen.im)
                if look[0] in HEAD:
                    face, rested = _resting(moved, body, b)
                    on_face, least = on_face or face, min(least, rested)
            if lost:
                say(state, look, f"{lost} cells cut off")
            if off:
                say(state, look, "moves differently")
            if on_face:
                say(state, look, "over the face")
            if least < 0.4:
                say(state, look, f"off the cap: {least:.0%} of it on the body")
    return out


def _resting(item, body, b):
    """Whether what is on the cap touches the face on that frame, and the share of it that lies on the body."""
    px, under = item.load(), body.load()
    solid = [(x - AT[0], y - AT[1]) for y in range(CANVAS[1]) for x in range(CANVAS[0]) if px[x, y][3] == 255]
    eye = b.eye + b.dy
    on = sum(0 <= x < N and 0 <= y < N and under[x, y][3] == 255 for x, y in solid)
    return any(12 <= x <= 19 and eye <= y <= eye + 6 for x, y in solid), on / len(solid)


def _pieces(im):
    """How many separate things a drawing is made of (cells that touch, corners included)."""
    px = im.load()
    left = {(x, y) for y in range(CANVAS[1]) for x in range(CANVAS[0]) if px[x, y][3] == 255}
    n = 0
    while left:
        n += 1
        near = [left.pop()]
        while near:
            x, y = near.pop()
            touching = {(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)} & left
            left -= touching
            near.extend(touching)
    return n


def _solid(im):
    return [p if p[3] == 255 else None for p in im.getdata()]


def problems(accs=None):
    """What may not ship, one line per fault; empty when all is well."""
    drawn = big_looks()
    asked = [(a, st) for a, st in looks() if ACCESSORIES[a]["family"] in ("hat", "held", "cap") and a not in NOT_BIG and (not accs or a in accs)]
    missing = sorted({a for a, st in asked if (a, st) not in drawn})
    wanted = [look for look in asked if look in drawn]
    with ProcessPoolExecutor(max(1, (os.cpu_count() or 2) // 2)) as pool:
        found = [p for ps in pool.map(_shape_problems, [(sp, stage, wanted) for sp, stage in SHAPES]) for p in ps] if wanted else []
    return [f"{a}: no drawing" for a in missing] + found


# ---- looking at them ----------------------------------------------------------------------

def onto(im, item, dy=0):
    """An item laid on a sprite's canvas as the bot does it: light only where nothing stands, a shadow only on what does."""
    out = im.copy()
    px, it = out.load(), item.load()
    for y in range(CANVAS[1]):
        for x in range(CANVAS[0]):
            c, at = it[x, y], y + dy
            if not c[3] or not 0 <= at < CANVAS[1]:
                continue
            below = px[x, at]
            if c[3] < 255 and c[:3] == (0, 0, 0):
                if below[3] == 255:
                    px[x, at] = tuple(round(v * (1 - c[3] / 255)) for v in below[:3]) + (255,)
            elif c[3] == 255 or below[3] < 90:
                px[x, at] = c
    return out


def card(place, sp, stage="adult", items=(), state="content", f=0, behind=None):
    """The 96x44 picture of a card, its items big; `behind` instead of the bare place when an aura fills it (air.py)."""
    im = Image.new("RGBA", CANVAS, (0, 0, 0, 0))
    im.alpha_composite(measured(state, sp, f, stage)[0], AT)
    held, hat = offsets(sp, stage, state)
    rank = lambda item: (0 if item[0] in HATS else 1 if item[0] in HEAD else 2, item[0])    # AccessoryFit.InDrawOrder
    for acc, style in sorted(items, key=rank):
        im = onto(im, still(sp, stage, acc, style), (held if acc in HELD else hat)[f])
    out = (behind or PLACES[place](f).im).convert("RGBA")
    out.alpha_composite(im, ((out.width - CANVAS[0]) // 2, 0))
    return out


def small_card(place, sp, stage, acc, style):
    """The same with today's small drawing."""
    im, b = measured("content", sp, 0, stage)
    im = acc_.wear(im, acc, b, "content", style or None)
    out = PLACES[place](0).im.convert("RGBA")
    out.alpha_composite(im, ((out.width - im.width) // 2, out.height - 3 - im.height))
    return out


# Where each is shown on the sheets: somewhere it belongs, the hard ones (white on snow, red by the gate) included.
HOME = {"couronne": "royal", "haut_de_forme": "velours", "chapeau_paille": "plage", "bonnet": "flocons", "casquette": "prairie",
        "couronne_fleurs": "lavande", "chapeau_chinois": "torii", "bonnet_nuit": "nuit_etoilee", "chapeau_champignon": "sous_bois",
        "aureole": "ciel", "cafe": "flocons", "glace": "plage", "onigiri": "jardin_bambou", "montre_gousset": "velours", "tulipe": "prairie",
        "bocal": "foret", "katana": "cerisiers", "canne_peche": "riviere", "ballon": "arc_en_ciel", "lanterne": "clairiere", "sucette": "ciel",
        "doudou": "royal", "eventail": "torii", "plume_doree": "feuilles_mortes", "canne": "velours",
        "noeud": "prairie", "fleur": "foret", "kanzashi": "torii"}


def tiles(rows_, name, K, labels=None):
    """Rows of pictures at K px a cell, each row under its label."""
    gap, head = 4, 22 if labels else 0
    w = max(sum(im.width * K + gap for im in row) for row in rows_)
    out = Image.new("RGB", (w + gap, sum(row[0].height * K + gap + head for row in rows_) + gap), (49, 51, 56))
    d, y = ImageDraw.Draw(out), gap
    for i, row in enumerate(rows_):
        if labels:
            d.text((gap + 2, y + 1), labels[i], font=ImageFont.truetype("arial.ttf", 16), fill="white")
        x = gap
        for im in row:
            out.paste(im.resize((im.width * K, im.height * K), Image.NEAREST).convert("RGB"), (x, y + head))
            x += im.width * K + gap
        y += row[0].height * K + gap + head
    out.save(name)
    print(name, out.size)


def _sheet(job):
    kind, folder = job
    first = {}
    for acc, style in big_looks():
        first.setdefault(acc, []).append(style)
    crop = lambda im, l=30, r=66: im.crop((l, 0, r, 42))
    if kind == "hats":
        hats = [a for a in first if a in HATS]
        tiles([[crop(card(HOME[a], sp, stage, [(a, first[a][0])])) for sp, stage in SHAPES] for a in hats],
              os.path.join(folder, "hats.png"), 4, hats)
    elif kind == "held":
        held, species = [a for a in first if a in HELD], list(SPECIES)
        def trio(i, a):
            sp, look = species[i % len(species)], (a, first[a][0])
            return [crop(small_card(HOME[a], sp, "adult", *look), 17, 60), crop(card(HOME[a], sp, "adult", [look]), 17, 60),
                    crop(card(HOME[a], sp, "baby", [look]), 17, 60)]
        blocks = [trio(i, a) for i, a in enumerate(held)]
        tiles([blocks[i] + blocks[i + 1] if i + 1 < len(blocks) else blocks[i] for i in range(0, len(blocks), 2)],
              os.path.join(folder, "held.png"), 4,
              ["   |   ".join(f"{a}: today, big, on a baby" for a in held[i:i + 2]) for i in range(0, len(held), 2)])
    elif kind == "head":
        bow, flower, pin = ("noeud", "rose_gauche"), ("fleur", "blanche_droite"), ("kanzashi", "sakura_droite")
        wide = lambda place, sp, stage, items, state="content": crop(card(place, sp, stage, items, state), 24, 72)
        rows_ = [[wide(HOME[a[0]], sp, stage, [a]) for sp, stage in SHAPES] for a in (bow, flower, pin)]
        hats = [next(look for look in big_looks() if look[0] == h) for h in ("haut_de_forme", "bonnet", "couronne")]
        rows_ += [[wide("prairie", sp, stage, [hat, bow, on]) for sp, stage in SHAPES] for hat, on in zip(hats, (pin, flower, pin))]
        rows_ += [[wide("ciel", sp, "adult", [bow, on], state) for state in STATES] for sp, on in (("coprin", pin), ("cepe", flower))]
        tiles(rows_, os.path.join(folder, "head.png"), 3,
              ["noeud", "fleur", "kanzashi", "under a top hat", "under a bonnet", "under a crown",
               "on the Coprin's faces: " + ", ".join(STATES), "on the Cèpe's faces"])
    else:
        many = [a for a in first if len({split(a, st)[0] for st in first[a]}) > 1]
        shown = lambda a: [st for st in first[a] if split(a, st)[1] in (None, "gauche")]
        tiles([[crop(card(HOME[a], sp, "adult", [(a, st)]), 30 if a in HATS else 20, 68 if a in HATS else 58) for st in shown(a)]
               for a, sp in zip(many, list(SPECIES) * 2)], os.path.join(folder, "colours.png"), 4,
              [a + ": " + ", ".join(split(a, st)[0] for st in shown(a)) for a in many])


def _blend(acc):
    """The share of an item's edge that is nearly its background's colour, place by place."""
    from palette import distance, lab
    style = next(st for a, st in big_looks() if a == acc)
    im = still("cepe", "adult", acc, style)
    im = onto(im, Image.new("RGBA", CANVAS, (0, 0, 0, 0)))
    px, body = im.load(), measured("content", "cepe", 0)[0].load()
    found = []
    for key, draw_place in PLACES.items():
        place = draw_place(0).im.convert("RGBA").load()
        edges = close = 0
        for y in range(CANVAS[1]):
            for x in range(CANVAS[0]):
                if px[x, y][3] != 255:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    u, v = x + dx, y + dy
                    if not (0 <= u < CANVAS[0] and 0 <= v < CANVAS[1]) or px[u, v][3] == 255:
                        continue
                    su, sv = u - AT[0], v - AT[1]
                    if 0 <= su < N and 0 <= sv < N and body[su, sv][3] == 255:
                        continue
                    edges += 1
                    close += distance(lab(px[x, y][:3]), lab(place[u + 20, v][:3])) < 20
        found.append((100 * close // max(1, edges), key))
    return acc, sorted(found, reverse=True)[:4]


if __name__ == "__main__":
    args = sys.argv[1:]
    if args[:1] == ["--check"]:
        faults = problems(args[1:])
        print("\n".join(faults) or "ok")
        sys.exit(1 if faults else 0)
    if not args:
        sys.exit(__doc__)
    with ProcessPoolExecutor(max(1, (os.cpu_count() or 2) // 2)) as pool:
        if args == ["--blend"]:
            for acc, worst in pool.map(_blend, dict.fromkeys(a for a, _ in big_looks())):
                print(f"{acc:20}", ", ".join(f"{key} {share} %" for share, key in worst))
        else:
            os.makedirs(args[0], exist_ok=True)
            list(pool.map(_sheet, [(kind, args[0]) for kind in ("hats", "held", "head", "colours")]))
