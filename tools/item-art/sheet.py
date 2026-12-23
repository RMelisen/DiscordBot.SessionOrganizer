"""Review sheets as PNG, for Claude to look at (it reads pictures, not the HTML sheets): each icon
blown up with its pixel grid, and as Discord shows it inline — simulated, then magnified so a
screen pixel is a visible block.

    python sheet.py insectes                 groups, keys or patterns (col.*), as export.py names them
    python sheet.py col.abeille col.fourmi
    python sheet.py --drafts                 every key in drafts.py: the current icon, then each variant
    python sheet.py --drafts col.abeille

Pages go to out/review/<name>_<n>.png (git-ignored) and their paths are printed. Nothing is written
into the bot: icons are rendered from icons.py (and overrides/) as they stand, unexported.

Each card: the art at 8 px per pixel (5 for a 22×22) with a grid bolder every 4 cells; then
"1x dark", "2x dark", "1x light" — what a 22 px inline emoji looks like on a standard screen, on a
high-density one (44 px), and on the light theme, each magnified to 88 px; then "HEAD", the icon as
committed, when it differs. The top strip is every icon on the page at 1x on the dark theme in a
row, a mushroom from the pack first, magnified ×3: a set has to read as one set.

The simulation is an approximation: the exported ×8 PNG shrunk to the 44 px the CDN serves
(Lanczos), then to 22 px (box) for a 1x screen. Close enough to show which lines survive.
"""
import fnmatch
import os
import subprocess
import sys

from PIL import Image, ImageDraw, ImageFont

import export
from icons import GROUPS, ICONS

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "out", "review")
REPO = os.path.normpath(os.path.join(HERE, "..", ".."))
DARK, LIGHT, PAGE = (0x31, 0x33, 0x38), (0xff, 0xff, 0xff), (0x1e, 0x1f, 0x22)
TEXT, MUTED = (0xdb, 0xde, 0xe1), (0x94, 0x9b, 0xa4)
GRID1, GRID4 = (0x45, 0x47, 0x4e), (0x80, 0x83, 0x8c)
TILE = 88                  # each Discord view is magnified to this
MAX_W, MAX_H = 1560, 1500  # a page stays readable when shown whole


def font(size):
    for name in ("segoeui.ttf", "arial.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


FONT, SMALL = font(15), font(12)


# ---- what Discord shows --------------------------------------------------------------------------

def exported(small):
    """The PNG the bot uploads: the art scaled up by export.SCALES, nearest neighbour."""
    big = small.width * export.SCALES[small.width]
    return small.resize((big, big), Image.NEAREST)


def on(bg, im):
    base = Image.new("RGBA", im.size, bg + (255,))
    base.alpha_composite(im)
    return base.convert("RGB")


def inline(small, density=1, bg=DARK):
    """The icon as an inline emoji: 22 CSS px, at 1 or 2 device pixels per CSS pixel."""
    served = exported(small).resize((44, 44), Image.LANCZOS)
    shown = served if density == 2 else served.resize((22, 22), Image.BOX)
    return on(bg, shown)


def magnified(im, size=TILE):
    return im.resize((size, size), Image.NEAREST)


def art(small, cell=None):
    """The art itself, one block per pixel, transparency as the page, a grid bolder every 4 cells."""
    n = small.width
    cell = cell or (8 if n <= 16 else 5)
    im = on(DARK, small).resize((n * cell, n * cell), Image.NEAREST)
    draw = ImageDraw.Draw(im)
    for i in range(1, n):
        colour = GRID4 if i % 4 == 0 else GRID1
        draw.line([(i * cell, 0), (i * cell, n * cell - 1)], fill=colour)
        draw.line([(0, i * cell), (n * cell - 1, i * cell)], fill=colour)
    return im


def committed(key):
    """The icon at HEAD, back to its art pixels, or None (new, or git unavailable)."""
    path = f"ProjectSYNCS/Assets/Icons/{key}.png"
    try:
        blob = subprocess.run(["git", "-C", REPO, "show", f"HEAD:{path}"], capture_output=True, check=True).stdout
    except (OSError, subprocess.CalledProcessError):
        return None
    import io
    big = Image.open(io.BytesIO(blob)).convert("RGBA")
    n = next(n for n, scale in export.SCALES.items() if n * scale == big.width)     # its size then, not now
    return big.resize((n, n), Image.NEAREST)


def reference():
    big = Image.open(export.REFERENCE).convert("RGBA")
    return big.resize((16, 16), Image.NEAREST)


# ---- pages ---------------------------------------------------------------------------------------

class Entry:
    """One card: a title, the art, and optionally the committed art to compare with."""

    def __init__(self, title, note, small, before=None):
        self.title, self.note, self.small, self.before = title, note, small, before


def card(e):
    a = art(e.small)
    views = [("1x dark", magnified(inline(e.small))), ("2x dark", magnified(inline(e.small, 2))),
             ("1x light", magnified(inline(e.small, bg=LIGHT)))]
    if e.before is not None:
        views.append(("HEAD", magnified(on(DARK, e.before), TILE)))
    pad = 10
    w = pad + a.width + pad + len(views) * (TILE + 8) + pad
    h = pad + max(a.height, TILE + 18) + 40
    im = Image.new("RGB", (w, h), PAGE)
    draw = ImageDraw.Draw(im)
    im.paste(a, (pad, pad))
    x = pad + a.width + pad
    for label, v in views:
        im.paste(v, (x, pad))
        draw.text((x, pad + TILE + 2), label, font=SMALL, fill=MUTED)
        x += TILE + 8
    y = pad + max(a.height, TILE + 18) + 4
    draw.text((pad, y), e.title, font=FONT, fill=TEXT)
    draw.text((pad, y + 19), e.note, font=SMALL, fill=MUTED)
    return im


def strip(entries):
    """Every icon of the page at 1x on the dark theme, a mushroom first, magnified ×3."""
    icons = [reference()] + [e.small for e in entries]
    gap = 6
    row = Image.new("RGB", (len(icons) * (22 + gap) + gap, 22 + 2 * gap), DARK)
    for i, s in enumerate(icons):
        row.paste(inline(s), (gap + i * (22 + gap), gap))
    scale = max(1, min(3, MAX_W // row.width))
    return row.resize((row.width * scale, row.height * scale), Image.NEAREST)


def pages(name, entries):
    """Lays the cards out in pages that stay under MAX_W × MAX_H; returns the paths written."""
    os.makedirs(OUT, exist_ok=True)
    for old in os.listdir(OUT):
        if old.startswith(name + "_") and old.endswith(".png"):
            os.remove(os.path.join(OUT, old))
    cards = [card(e) for e in entries]
    cw, ch = max(c.width for c in cards), max(c.height for c in cards)
    cols = max(1, MAX_W // cw)
    rows = max(1, (MAX_H - 120) // ch)
    per = cols * rows
    paths = []
    for p in range(0, len(cards), per):
        chunk, ents = cards[p:p + per], entries[p:p + per]
        top = strip(ents)
        head = 34
        w = max(cols * cw, top.width) + 20
        h = head + top.height + 12 + ((len(chunk) + cols - 1) // cols) * ch + 10
        im = Image.new("RGB", (w, h), PAGE)
        draw = ImageDraw.Draw(im)
        n = p // per + 1
        draw.text((10, 8), f"{name}  —  page {n} of {(len(cards) + per - 1) // per}  —  "
                           f"strip: mushroom pack reference, then this page at 1x dark", font=FONT, fill=TEXT)
        im.paste(top, (10, head))
        y0 = head + top.height + 12
        for i, c in enumerate(chunk):
            im.paste(c, (10 + (i % cols) * cw, y0 + (i // cols) * ch))
        path = os.path.join(OUT, f"{name}_{n}.png")
        im.save(path)
        paths.append(path)
    return paths


# ---- what to show --------------------------------------------------------------------------------

def resolve(targets):
    keys = []
    for t in targets:
        hits = GROUPS.get(t) or [k for k in ICONS if fnmatch.fnmatchcase(k, t)]
        if not hits:
            raise SystemExit(f"{t!r} is no group, key or pattern; groups: {', '.join(GROUPS)}")
        keys += [k for k in hits if k not in keys]
    return keys


def icon_entries(keys):
    out = []
    for key in keys:
        small = export.render(key)
        before = committed(key)
        changed = before is not None and before.tobytes() != small.tobytes()
        note = "changed since HEAD" if changed else ("new" if before is None else "as committed")
        out.append(Entry(f"{ICONS[key].name}  ·  {key}", note, small, before if changed else None))
    return out


def draft_entries(keys):
    import drafts
    keys = keys or list(drafts.DRAFTS)
    out = []
    for key in keys:
        if key not in drafts.DRAFTS:
            raise SystemExit(f"{key} has no draft in drafts.py")
        if key in ICONS:
            out.append(Entry(f"{ICONS[key].name}  ·  current", key, export.render(key)))
        for label, grid in drafts.DRAFTS[key]:
            out.append(Entry(f"{key}  ·  {label}", "draft", export.grid_image(key, grid)))
    return out


def main(argv):
    if argv and argv[0] == "--drafts":
        entries = draft_entries(argv[1:])
        name = "drafts"
    else:
        if not argv:
            raise SystemExit(__doc__)
        entries = icon_entries(resolve(argv))
        name = argv[0].replace("*", "").replace(".", "_").strip("_") if len(argv) == 1 else "selection"
    if not entries:
        raise SystemExit("nothing to show")
    for path in pages(name, entries):
        print(path)


if __name__ == "__main__":
    main(sys.argv[1:])
