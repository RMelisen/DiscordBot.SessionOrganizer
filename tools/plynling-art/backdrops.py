"""The places a Plynling stands in on its card (décors, docs/agents/plynling/art.md): what judges and
previews them. The drawings are in places/, one function of the frame per place.

    python backdrops.py <outdir> [key…]    # per place: the card at Discord's size, all 14 shapes, the loop
    python backdrops.py --check [key…]     # what keeps a place from shipping; exits 1 on anything
    python backdrops.py --blind <keys…>    # the empty places, shuffled and numbered, for a fresh reader
    python backdrops.py --key              # that sheet's answers, once the reader has answered
"""
import os
import random
import sys

from PIL import Image, ImageDraw

from accessories import loop as body_loop
from accessories import wear
from auras import surround
from common import LABEL, N, SPECIES
from motion import FRAME_MS
from palette import distance, lab
from places import PLACES
from places.kit import FRAMES, H, W
from sprites import build

AT = (32, 9)                          # where the 32x32 sprite sits; its foot is 3 cells over the bottom edge
FOOT = 3
BLENDS = 20                           # two colours closer than this (CIE76) don't separate at a glance
MOST_BLENDED = 15                     # % of a shape's outline allowed to blend into the place
SHAPES = [(sp, stage) for stage in ("adult", "baby") for sp in SPECIES]
HERE = os.path.dirname(os.path.abspath(__file__))
BLIND = os.path.join(HERE, "out", "blind")
PAGE, TEXT = (49, 51, 56), (219, 222, 225)


def frames(key):
    """The place's 16 frames, RGBA."""
    return [PLACES[key](f).im for f in range(FRAMES)]


def stand(im, key, f=0):
    """A sprite, or one in a hat on its taller canvas, in the place: centred, its foot where a sprite's is."""
    out = PLACES[key](f).im
    out.alpha_composite(im, ((W - im.width) // 2, H - FOOT - im.height))
    return out


def blended(place, sprite):
    """The % of the sprite's outline that disappears into what is behind it."""
    back, px = place.load(), sprite.load()
    edges = bad = 0
    for y in range(N):
        for x in range(N):
            if px[x, y][3] < 255:
                continue
            for u, v in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if 0 <= u < N and 0 <= v < N and px[u, v][3] == 255:
                    continue
                edges += 1
                bad += distance(lab(px[x, y]), lab(back[AT[0] + u, AT[1] + v])) < BLENDS
    return 100 * bad // edges


def problems(key):
    """What keeps the place from shipping, one line each."""
    found = []
    every = frames(key)
    if len(every) != 16:
        found.append(f"{len(every)} frames, not 16")
    for f, im in enumerate(every):
        if im.size != (96, 44):
            found.append(f"frame {f} is {im.width}x{im.height}")
        elif im.getchannel("A").getextrema() != (255, 255):
            found.append(f"frame {f} isn't opaque everywhere")
        else:                                                         # a run that long costs the bot's WebP encoder 2 to 4 times a frame
            flat = [y for y in range(im.height) if len(set(im.crop((0, y, im.width, y + 1)).getcolors())) == 1]
            if flat:
                found.append(f"frame {f}: row {flat[0]} is one colour from edge to edge, slow to draw")
    if not found:
        for sp, stage in SHAPES:
            sprite = build("content", sp, 0, stage=stage)
            n = max(blended(im, sprite) for im in every)                # the place moves behind it
            if n > MOST_BLENDED:
                found.append(f"{sp} {stage}: {n} % of its outline blends in")
    return found


# ---- previews -----------------------------------------------------------------------------

def inline(im, width=448):
    """As Discord shows the exported picture on a desktop: enlarged x8 with hard edges, then shrunk smoothly."""
    big = im.resize((im.width * 8, im.height * 8), Image.NEAREST)
    return big.resize((width, round(width * im.height / im.width)), Image.LANCZOS).convert("RGB")


def card_sheet(key, path):
    two = [stand(build("content", "cepe", 0), key), stand(build("happy", "amanite", 0, stage="baby"), key)]
    small = [inline(im) for im in two]
    big = two[0].resize((W * 9, H * 9), Image.NEAREST).convert("RGB")
    out = Image.new("RGB", (2 * 448 + 30, small[0].height + big.height + 30), PAGE)
    for i, im in enumerate(small):
        out.paste(im, (10 + i * 458, 10))
    out.paste(big, ((out.width - big.width) // 2, small[0].height + 20))
    out.save(path)


def shapes_sheet(key, path, k=4):
    cells = [(f"{sp} {stage}", build("happy" if i % 2 else "content", sp, 0, stage=stage)) for i, (sp, stage) in enumerate(SHAPES)]
    for sp, acc, aura in (("cepe", "chapeau_paille", "bulles"), ("mystique", "couronne", "lucioles")):
        im, body = body_loop("content", sp, 5)[4]
        cells.append((f"{acc}, {aura}", surround(wear(im, acc, body, "content"), body, "content", aura, 4, tall=True)))
    out = Image.new("RGB", (4 * (W * k + 8), 4 * (H * k + 24)), PAGE)
    d = ImageDraw.Draw(out)
    for i, (name, im) in enumerate(cells):
        x, y = (i % 4) * (W * k + 8), (i // 4) * (H * k + 24)
        out.paste(stand(im, key).resize((W * k, H * k), Image.NEAREST).convert("RGB"), (x, y))
        d.text((x + 4, y + H * k + 3), name, fill=TEXT, font=LABEL)
    out.save(path)


def loop_preview(key, path, k=6):
    every = [stand(im, key, f).resize((W * k, H * k), Image.NEAREST) for f, (im, _) in enumerate(body_loop("content", "cepe", FRAMES))]
    every[0].save(path, save_all=True, append_images=every[1:], duration=FRAME_MS, loop=0, lossless=True)


def blind(keys, seed=1):
    order = keys[:]
    random.Random(seed).shuffle(order)
    rows = -(-len(order) // 2)
    h = round(448 * H / W)
    out = Image.new("RGB", (2 * 458 + 10, rows * (h + 34) + 10), PAGE)
    d = ImageDraw.Draw(out)
    for i, key in enumerate(order):
        x, y = 10 + (i % 2) * 458, 10 + (i // 2) * (h + 34)
        d.text((x, y), str(i + 1), fill=TEXT, font=LABEL)
        out.paste(inline(PLACES[key](0).im), (x, y + 20))
    os.makedirs(os.path.join(BLIND, "answers"), exist_ok=True)
    out.save(os.path.join(BLIND, "places.png"))
    with open(os.path.join(BLIND, "answers", "places.txt"), "w", encoding="utf-8") as f:
        f.writelines(f"{i + 1}. {key}\n" for i, key in enumerate(order))
    print(os.path.join(BLIND, "places.png"))


def main(argv):
    sys.stdout.reconfigure(encoding="utf-8")
    if not argv:
        sys.exit(__doc__)
    if argv[0] == "--key":
        with open(os.path.join(BLIND, "answers", "places.txt"), encoding="utf-8") as f:
            print(f.read(), end="")
        return
    keys = argv[1:] or list(PLACES)
    if unknown := [k for k in keys if k not in PLACES]:
        sys.exit(f"no place called {', '.join(unknown)}")
    if argv[0] == "--check":
        found = {k: problems(k) for k in keys}
        for k, lines in found.items():
            print(f"{k}: " + ("ok" if not lines else "; ".join(lines)))
        sys.exit(1 if any(found.values()) else 0)
    if argv[0] == "--blind":
        blind(keys)
        return
    if argv[0].startswith("-"):
        sys.exit(__doc__)
    os.makedirs(argv[0], exist_ok=True)
    for k in keys:
        card_sheet(k, os.path.join(argv[0], f"{k}_card.png"))
        shapes_sheet(k, os.path.join(argv[0], f"{k}_shapes.png"))
        loop_preview(k, os.path.join(argv[0], f"{k}_loop.webp"))
        print(k)


if __name__ == "__main__":
    main(sys.argv[1:])
