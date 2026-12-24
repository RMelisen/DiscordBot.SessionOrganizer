"""An aura in the place its Plynling stands in, on its card: it fills the place, and the place answers.

Everywhere else (visits, events, the journal, the stats) an aura stays the few specks auras.py draws round
the body. On the card there is a whole place, so each aura has a second drawing here, made once for all the
shapes: a transparent loop over the place's 96x44 cells, one pixel a cell (air_auras.py). Some change the light too
(`LIGHT`): night falls for the fireflies. The bot recolours the place, lays the loop on it, then the
Plynling, so nothing passes in front of it, and it keeps its own colours.

A light multiplies the place's colours, except those the place says stay lit (`LIT` in its file: a moon, a
flame, a window). A dark place takes less of it. Rules, the owner's among them: no clouds with the rain;
nothing crosses the picture sideways; big particles only at the sides; what lies on the ground stays in the
middle, the one part every place leaves free; and never a flash.

    python air.py --check                  # what may not ship: a Plynling lost in the dark, a flash…
    python air.py --lights <file> [light…] # the 24 places in each light
    python air.py <outdir> [aura…]         # each aura moving, in four places
"""
import os
import sys
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache

from PIL import Image, ImageDraw

import big
from air_auras import AIR, Air
from auras import AURAS
from backdrops import AT, BLENDS, MOST_BLENDED, SHAPES
from common import LABEL, N
from motion import FRAME_MS
from palette import distance, lab
from places import LIT, PLACES
from places.kit import FRAMES, H, W
from sprites import build

STILL = (28, 68, 36)                  # what lies on the ground: between these columns, from this row down
FLASH = .02                           # the most a picture's average light may move from one frame to the next

# ---- the light ----------------------------------------------------------------------------

NIGHT = (88, 115, 173)
# What an aura makes of white: the place's colours are multiplied by it.
LIGHT = {"lucioles": NIGHT, "etoiles_filantes": NIGHT, "averse": (163, 188, 216), "eclairs": (92, 90, 150), "koi": (120, 190, 214),
         "flocons": (207, 235, 252), "feuilles": (246, 230, 171), "coeurs": (255, 218, 226)}
# How much of a light a place takes, where the usual share (`share`) isn't right.
TAKES = {("sous_bois", "averse"): .9, ("aurore", "averse"): .8, ("lavande", "averse"): .7, ("desert", "averse"): .7, ("velours", "averse"): .7,
         ("feuilles_mortes", "averse"): .5, ("sous_bois", "koi"): .6, ("foret", "coeurs"): .4, ("velours", "feuilles"): .3}


@lru_cache(maxsize=None)
def _brightness(place):
    im = PLACES[place](0).im.convert("L")
    return sum(i * n for i, n in enumerate(im.histogram())) / (W * H)


def share(place, aura):
    """0 to 1: a place already dark takes little of a light, or it would go black."""
    return TAKES.get((place, aura), min(1, max(0, (_brightness(place) - 62) / 50)))


def multipliers(place, aura):
    """What the bot multiplies red, green and blue by, over 256: in air/lights.json, so both round alike."""
    k = share(place, aura)
    return tuple(round(256 * (1 - k + k * c / 255)) for c in LIGHT[aura])


def relit(im, place, aura):
    """A frame of the place in the aura's light."""
    if aura not in LIGHT:
        return im.copy()
    lit, was = set(LIT[place]), im.load()
    out = im.point([v * k >> 8 for k in multipliers(place, aura) for v in range(256)] + list(range(256)))
    px = out.load()
    for y in range(H if lit else 0):
        for x in range(W):
            if was[x, y][:3] in lit:
                px[x, y] = was[x, y]
    return out


# ---- the auras in a place ----------------------------------------------------------------

def drawn(aura, f):
    """One frame of the aura alone: 96x44, a pixel a cell, transparent where the place shows."""
    a = Air()
    AIR[aura](a, f)
    return a.im


@lru_cache(maxsize=None)
def frames(aura):
    return [drawn(aura, f) for f in range(FRAMES)]


def shown(place, aura, f):
    """The place in the aura's light with the aura on it, before the Plynling."""
    im = relit(PLACES[place](f).im, place, aura)
    im.alpha_composite(frames(aura)[f])
    return im


# ---- what may not ship --------------------------------------------------------------------

def lost(place, sprite):
    """The % of the sprite's outline that can't be told from what is behind it: neither the edge nor the cell just inside it.
    Fairer than backdrops.blended in the dark, where an outline may melt into the night with a bright body right behind it."""
    back, px = place.load(), sprite.load()
    tone = lru_cache(maxsize=None)(lab)
    edges = gone = 0
    for y in range(N):
        for x in range(N):
            if px[x, y][3] < 255:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                u, v = x + dx, y + dy
                if 0 <= u < N and 0 <= v < N and px[u, v][3] == 255:
                    continue
                edges += 1
                behind = tone(back[AT[0] + u, AT[1] + v][:3])
                if distance(tone(px[x, y][:3]), behind) >= BLENDS:
                    continue
                i, j = x - dx, y - dy
                inside = 0 <= i < N and 0 <= j < N and px[i, j][3] == 255
                gone += not inside or distance(tone(px[i, j][:3]), behind) < BLENDS
    return 100 * gone // edges


def _light_problems(place):
    if place not in LIT:
        return [f"{place}: no lights declared"]
    every = [PLACES[place](f).im for f in range(FRAMES)]
    used = {c[:3] for im in every for _, c in im.getcolors(W * H)}
    found = [f"{place}: its light {c} is never used" for c in LIT[place] if c not in used]
    sprites = [(sp, stage, build("content", sp, 0, stage=stage)) for sp, stage in SHAPES]
    done = {}
    for aura in LIGHT:
        m = multipliers(place, aura)
        if m not in done:
            lights = [relit(every[f], place, aura) for f in (0, 8)]
            done[m] = [(max(lost(im, sprite) for im in lights), sp, stage) for sp, stage, sprite in sprites]
        bad = [b for b in done[m] if b[0] > MOST_BLENDED]
        if bad:
            n, sp, stage = max(bad)
            found.append(f"{place} {aura}: {len(bad)} shape(s) lost in the light, the {sp} {stage} most ({n} % of its outline), at {share(place, aura):.2f}")
    return found


def _brightest(im):
    return sum(i * n for i, n in enumerate(im.convert("L").histogram())) / (W * H)


def _aura_problems(aura):
    if aura not in AIR:
        return [f"{aura}: no drawing"]
    found, loop = [], frames(aura)
    if drawn(aura, FRAMES).tobytes() != loop[0].tobytes():
        found.append(f"{aura}: doesn't loop, frame {FRAMES} isn't frame 0")
    x0, x1, top = STILL
    cells = [im.load() for im in loop]
    lying = [(x, y) for y in range(H) for x in range(W) if not (x0 <= x <= x1 and y >= top)
             and cells[0][x, y][3] >= 128 and all(px[x, y] == cells[0][x, y] for px in cells)]
    if lying:
        found.append(f"{aura}: {len(lying)} cell(s) lie outside the middle, e.g. {lying[0]}")
    worst = (0, "")
    for place in PLACES:
        behind = [relit(PLACES[place](f).im, place, aura) for f in range(FRAMES)]
        bare = [_brightest(im) for im in behind]
        for im, cells in zip(behind, loop):
            im.alpha_composite(cells)
        light = [_brightest(im) for im in behind]
        # Only what the aura adds: a camp fire flickers by itself.
        worst = max(worst, *((abs((light[f] - bare[f]) - (light[f - 1] - bare[f - 1])) / bare[f], place) for f in range(FRAMES)))
    if worst[0] > FLASH:
        found.append(f"{aura}: flashes, the light of {worst[1]} moves by {worst[0]:.1%} in a frame")
    return found


def problems():
    with ProcessPoolExecutor(max(1, (os.cpu_count() or 2) // 2)) as pool:
        lights, auras = pool.map(_light_problems, PLACES), pool.map(_aura_problems, AURAS)
        return [p for found in (*lights, *auras) for p in found]


# ---- looking at them ----------------------------------------------------------------------

def lights_sheet(path, auras=None, k=3):
    """The 24 places down, each in its own light and in the others."""
    auras = auras or [a for i, a in enumerate(LIGHT) if LIGHT[a] not in list(LIGHT.values())[:i]]
    gap, head = 4, 18
    out = Image.new("RGB", ((len(auras) + 1) * (W * k + gap) + gap, head + len(PLACES) * (H * k + gap)), (49, 51, 56))
    d = ImageDraw.Draw(out)
    for i, aura in enumerate([None, *auras]):
        d.text((gap + i * (W * k + gap) + 4, 2), aura or "as it is", font=LABEL, fill="white")
        for j, place in enumerate(PLACES):
            im = PLACES[place](0).im.convert("RGBA")
            im = relit(im, place, aura) if aura else im
            sp, stage = SHAPES[j % len(SHAPES)]
            im.alpha_composite(build("content", sp, 0, stage=stage), AT)
            out.paste(im.resize((W * k, H * k), Image.NEAREST).convert("RGB"), (gap + i * (W * k + gap), head + j * (H * k + gap)))
    out.save(path)
    print(path, out.size)


# Where each is looked at: the clearing, the place that suits it, a hard one with a baby in it.
SEEN_IN = {"scintillements": ("caverne_tresors", "ciel"), "bulles": ("ocean", "ciel"), "petales": ("cerisiers", "desert"), "flocons": ("flocons", "desert"),
           "feuilles": ("feuilles_mortes", "flocons"), "lucioles": ("foret", "plage"), "mouches": ("sous_bois", "royal"), "confettis": ("velours", "arc_en_ciel"),
           "eclairs": ("ocean", "desert"), "etoiles_filantes": ("lavande", "aurore_boreale"), "koi": ("riviere", "royal"), "coeurs": ("cerisiers", "torii"),
           "averse": ("jardin_bambou", "flocons")}
WHO = (("amanite", "adult"), ("cepe", "adult"), ("rose", "baby"), ("mystique", "adult"))
DRESSED = {"mystique": (("lanterne", "ambree_gauche"), ("haut_de_forme", "rouge"))}


def moving_sheet(aura, path, k=5):
    """The aura moving in four places, on a dressed one last."""
    scenes = list(zip(("clairiere", *SEEN_IN[aura], "nuit_etoilee"), WHO))
    out = []
    for f in range(FRAMES):
        page = Image.new("RGB", (2 * W * k + 6, 2 * H * k + 6), (49, 51, 56))
        for i, (place, (sp, stage)) in enumerate(scenes):
            im = big.card(place, sp, stage, DRESSED.get(sp, ()), f=f, behind=shown(place, aura, f))
            page.paste(im.convert("RGB").resize((W * k, H * k), Image.NEAREST), (i % 2 * (W * k + 6), i // 2 * (H * k + 6)))
        out.append(page)
    out[0].save(path, save_all=True, append_images=out[1:], duration=FRAME_MS, loop=0, lossless=True)
    print(path)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    args = sys.argv[1:]
    if args[:1] == ["--check"]:
        found = problems()
        print("\n".join(found) or "ok")
        sys.exit(1 if found else 0)
    elif args[:1] == ["--lights"] and len(args) > 1:
        lights_sheet(args[1], args[2:])
    elif args and not args[0].startswith("-"):
        os.makedirs(args[0], exist_ok=True)
        todo = args[1:] or list(AIR)
        with ProcessPoolExecutor(max(1, (os.cpu_count() or 2) // 2)) as pool:
            list(pool.map(moving_sheet, todo, [os.path.join(args[0], aura + ".webp") for aura in todo]))
    else:
        sys.exit(__doc__)
