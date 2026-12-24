"""The bow, the flower and the kanzashi as a Plynling's card shows them: big.py's third family, on the edge of the cap.

The owner picked these drawings after many refusals (VERDICTS.md): change a cell only with them. Each has letters of
its own, apart from accessories.INKS. What leans or hangs is mirrored on the other side (the pin, the threads, the
leaves), the bow is drawn once for each side, and the light always comes from the upper left.
"""
from common import N, rows

SMALL_CAPS = {"mystique", "coprin", "russule"}      # and every baby: a smaller bow and flower
INSET = {"mystique": 3, "coprin": 3, "russule": 4, "dore": 4}    # cells in from the cap's edge, 2 elsewhere
NARROWEST = {("mystique", "baby"): 1, ("coprin", "baby"): 1}     # or two items, one each side, would hide each other
LIFT = {("russule", "baby", "noeud"): 2}            # so thin a cap that the ribbon would come into the face
SHADOW = 71                                         # what the black cells under an item take from the cap: 28 %

# (size, side): the drawing, and the cell of it that lies on the cap's spot. No small one: the same for every cap.
HEAD = {
    "noeud": {
        ("large", "gauche"): (rows("""
            .........qq..
            ........qllo.
            .......qlllPo
            .qqq..qllPPPo
            qlllqqkqPPPPo
            qllPPkkKqPPPo
            qlPPqkKKqPPo.
            qPPPPqKoPPo..
            qPPPqoqooo...
            .oqqoPoqPo...
            ..ooqPo.qPo..
            ..oPqo..oPPo.
            ..oqPo...oqPo
            ...o.o...o.o."""), (6, 5)),
        ("large", "droite"): (rows("""
            ..qq.........
            .qlPo........
            qllPPo.......
            qllPPPo..ooo.
            qllPPqkooPPPo
            qlPPqkkKPPPqo
            .qPPqkKKqPPqo
            ..qPPqKoPPPqo
            ...oooqoqPPqo
            ...qPooPoqqo.
            ..qPo.oPqoo..
            .qPPo..oqPo..
            qPqo...oPqo..
            .o.o...o.o..."""), (6, 5)),
        ("small", "gauche"): (rows("""
            .......qq..
            ......qllo.
            .qq..qllPPo
            qllqqkqPPPo
            qlPPkkKqPPo
            qPPqkKoPPo.
            qPPPooqoo..
            .oqoPoqPo..
            ..oqPo.oPo.
            ..oPo..oqPo
            ...o....o.o"""), (5, 4)),
        ("small", "droite"): (rows("""
            ..qq.......
            .qlPo......
            qllPPo..oo.
            qlPPqkooPPo
            qlPqkkKPPqo
            .qPPqKoqPqo
            ..ooqooPPqo
            ..qPooPoqo.
            .qPo.oPqo..
            qPqo..oPo..
            .o.o...o..."""), (5, 4)),
    },
    "fleur": {
        ("large", "gauche"): (rows("""
            ff...........
            fFf..........
            fFff.........
            .fFfww.......
            .wwFwws.ww...
            .wwwiwiwws...
            ..wwwiwwsww..
            wwwiyyEiwws..
            wwwiyEEiss...
            ..wwiiiwwsfff
            .wwwiwwiwwsf.
            .ws.wwsfssf..
            ....wssfff..."""), (5, 7)),
        ("large", "droite"): (rows("""
            ...........ff
            ..........fFf
            .........ffFf
            ......ww.fFf.
            ...ww.wwsFww.
            ...wwwiwiwws.
            ....wwwiwwsww
            ..wwwiyyEiwws
            ..wwwiyEEiss.
            fff.wwiiiwws.
            .fFwwwiwwiwws
            ..fwsfwws.ss.
            ...fffwss...."""), (7, 7)),
        ("small", "gauche"): (rows("""
            ff.........
            fFf........
            fFfwww.....
            .wFwws.w...
            .wwiwiwws..
            ..wyyEw....
            wwiyEEiww..
            ..wiEiwsfff
            .wwiwiwwsf.
            .w.wwsFsf..
            ...wssff..."""), (4, 6)),
        ("small", "droite"): (rows("""
            .........ff
            ........fFf
            .....wwwfFf
            ...w.wwsFw.
            ...wwiwiwws
            ....wyyEw..
            ..wwiyEEiww
            fff.wiEiws.
            .fFwwiwiwws
            ..fwFwws.s.
            ...ffwss..."""), (6, 6)),
    },
    "kanzashi": {
        ("large", "gauche"): (rows("""
            .gG..........
            dGg...i.i....
            .ddg.ihohn...
            ...iihhvhhoi.
            ..ihhwiviwhhn
            ..ihwvsvsvwho
            ...ohvsEsvho.
            ....osEyEsn..
            ...iwvsEsvwn.
            ...ihwvovwso.
            ....oho.owo..
            ....go.g.o...
            ....g.Rr.....
            ....g.RR.....
            ...Bb........
            ...BB........"""), (7, 7)),
        ("large", "droite"): (rows("""
            ..........Gg.
            ....i.i...gGd
            ...ihohn.gdd.
            .iihhvhhoi...
            ihhwiviwhhn..
            ihwvsvsvwho..
            .ohvsEsvho...
            ..osEyEsn....
            .iwvsEsvwn...
            .ihwvovwso...
            ..oho.owo....
            ...o.g.og....
            .....rR.g....
            .....RR.g....
            ........bB...
            ........BB..."""), (5, 7)),
    },
}


# Each colour: the letters it changes from the first one's.
TONES = {
    "noeud": {
        "rose": {"l": (255, 196, 214), "P": (255, 128, 170), "q": (198, 58, 114), "k": (255, 214, 226), "K": (232, 92, 142), "o": (150, 40, 92)},
        "bleu": {"l": (176, 216, 255), "P": (92, 156, 244), "q": (44, 88, 190), "k": (208, 232, 255), "K": (66, 122, 220), "o": (28, 54, 134)},
        "dore": {"l": (255, 240, 168), "P": (250, 198, 66), "q": (198, 134, 34), "k": (255, 248, 204), "K": (226, 164, 46), "o": (134, 82, 24)},
        "blanc": {"l": (255, 255, 255), "P": (232, 236, 250), "q": (170, 174, 206), "k": (255, 255, 255), "K": (206, 210, 232), "o": (112, 112, 150)},
    },
    "fleur": {
        "blanche": {"w": (255, 255, 250), "s": (212, 216, 236), "y": (255, 214, 72), "E": (240, 150, 44), "f": (126, 204, 92), "F": (58, 140, 76), "i": (176, 178, 206)},
        "rose": {"w": (255, 176, 204), "s": (238, 120, 164), "i": (198, 72, 124)},
        "bleue": {"w": (140, 190, 255), "s": (88, 142, 236), "i": (48, 92, 188)},
        "jaune": {"w": (255, 224, 92), "s": (240, 180, 48), "y": (170, 100, 44), "E": (122, 66, 32), "i": (204, 130, 30)},
    },
    "kanzashi": {
        "sakura": {"w": (255, 206, 220), "s": (246, 140, 172), "y": (255, 222, 96), "E": (226, 72, 112), "o": (166, 52, 98), "i": (222, 104, 146), "g": (255, 206, 84), "d": (196, 130, 40), "r": (255, 132, 112), "R": (214, 44, 60), "b": (138, 196, 255), "B": (52, 104, 214), "h": (255, 236, 242), "v": (248, 170, 196), "G": (255, 244, 186), "n": (196, 76, 122)},
        "rouge": {"w": (252, 112, 98), "s": (214, 52, 60), "E": (255, 170, 70), "o": (98, 16, 36), "i": (158, 28, 46), "h": (255, 164, 140), "v": (232, 76, 74), "n": (132, 22, 42)},
        "indigo": {"w": (142, 166, 248), "s": (82, 98, 208), "E": (255, 170, 90), "o": (32, 34, 104), "i": (54, 62, 158), "h": (196, 210, 255), "v": (108, 128, 230), "n": (44, 48, 132)},
        "glycine": {"w": (222, 192, 255), "s": (172, 128, 234), "E": (240, 120, 190), "o": (80, 44, 136), "i": (126, 82, 190), "h": (244, 226, 255), "v": (196, 156, 244), "n": (104, 64, 164)},
    },
}


def small(sp, stage):
    return stage != "adult" or sp in SMALL_CAPS


def drawing(content, acc, side):
    """(rows, the cell on the spot) for that cap."""
    sizes = HEAD[acc]
    return sizes.get(("small" if small(content.sp, content.stage) else "large", side)) or sizes["large", side]


def tones(acc, colour):
    return next(iter(TONES[acc].values())) | TONES[acc][colour]


def spot(content, acc, side):
    """Where an item lies on the cap of this body, the content face at rest: just above mid-height, near the cap's
    edge on that row."""
    ys = [y for y in range(N) if "cap" in content.r[y]]
    y = min(ys) + round((max(ys) - min(ys)) * 0.45)
    xs = [x for x in range(N) if content.r[y][x] == "cap"]
    inset = NARROWEST.get((content.sp, content.stage), INSET.get(content.sp, 2))
    return (min(xs) + inset if side == "gauche" else max(xs) - inset,
            y - LIFT.get((content.sp, content.stage, acc), 0))
