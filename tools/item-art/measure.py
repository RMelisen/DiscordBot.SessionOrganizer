"""Measures how icons are drawn, to compare ours with the mushroom pack (the third-party art they must
sit beside) and with icons the owner approved: numbers, so "match the pack's style" becomes a target.

    python measure.py                  the pack, then each group: medians
    python measure.py insectes --each  one row per icon too
    python measure.py --pack --each    the pack's 31 icons one by one

Columns (fill = opaque pixels that are not the outline):
  colours   distinct fill colours
  box       the opaque bounding box, w x h
  cover     opaque pixels, % of the frame
  outline   outline pixels, % of the opaque ones
  lit       fill in its lightest colour, %
  L, Lrng   fill lightness (CIE L*), mean and range: how bright, how much contrast
  light     where the lit half of the fill sits from its centre, as a compass point (NW = top left, - = centred)
  pillow    how much darker the fill is along the outline than inside it, top-left rim and
            bottom-right rim (L* differences): light from the top left wants the first near 0 or
            negative and the second clearly positive; both high is pillow shading
"""
import glob
import math
import os
import statistics
import sys

from PIL import Image

import export
import sheet
from icons import ICONS

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "pixel-checks"))
from pixelchecks import lab  # noqa: E402

PACK = os.path.join(export.ASSETS, "Mushrooms")
SIDE4 = ((1, 0), (-1, 0), (0, 1), (0, -1))
FRAMED = ("badge.", "plbadge.", "trait.")


def pack():
    out = []
    for path in sorted(glob.glob(os.path.join(PACK, "*.png"))):
        big = Image.open(path).convert("RGBA")
        out.append((os.path.splitext(os.path.basename(path))[0], big.resize((16, 16), Image.NEAREST)))
    return out


def measure(im):
    px, w, h = im.load(), im.width, im.height
    on = {(x, y) for y in range(h) for x in range(w) if px[x, y][3] > 0}
    air = lambda x, y: (x, y) not in on                                            # noqa: E731
    edge = {p for p in on if any(air(p[0] + dx, p[1] + dy) for dx, dy in SIDE4)}
    outline_rgb = min((px[p][:3] for p in edge), key=lambda c: lab(c)[0]) if edge else None
    outline = {p for p in on if px[p][:3] == outline_rgb}
    fill = on - outline
    if not fill:
        return None
    L = {p: lab(px[p])[0] for p in fill}
    colours = {px[p][:3] for p in fill}
    top = max(colours, key=lambda c: lab(c)[0])
    xs, ys = [x for x, _ in on], [y for _, y in on]
    cx, cy = statistics.mean(x for x, _ in fill), statistics.mean(y for _, y in fill)
    lit = sorted(fill, key=lambda p: -L[p])[:max(1, len(fill) // 2)]
    lx, ly = statistics.mean(x for x, _ in lit) - cx, statistics.mean(y for _, y in lit) - cy
    rim_tl = [L[p] for p in fill if any((p[0] + dx, p[1] + dy) in outline or air(p[0] + dx, p[1] + dy)
                                        for dx, dy in ((-1, 0), (0, -1)))]
    rim_br = [L[p] for p in fill if any((p[0] + dx, p[1] + dy) in outline or air(p[0] + dx, p[1] + dy)
                                        for dx, dy in ((1, 0), (0, 1)))]
    inner = [L[p] for p in fill if all((p[0] + dx, p[1] + dy) in fill for dx, dy in SIDE4)]
    mid = statistics.mean(inner) if inner else statistics.mean(L.values())
    return {
        "colours": len(colours),
        "box": (max(xs) - min(xs) + 1, max(ys) - min(ys) + 1),
        "cover": 100 * len(on) / (w * h),
        "outline": 100 * len(outline) / len(on),
        "lit": 100 * sum(px[p][:3] == top for p in fill) / len(fill),
        "L": statistics.mean(L.values()),
        "Lrange": max(L.values()) - min(L.values()),
        "light": (lx, ly),
        "tl": mid - statistics.mean(rim_tl) if rim_tl else 0.0,
        "br": mid - statistics.mean(rim_br) if rim_br else 0.0,
    }


def compass(v):
    x, y = v
    if math.hypot(x, y) < 0.35:
        return "-"
    a = math.degrees(math.atan2(-y, x)) % 360
    return ("E", "NE", "N", "NW", "W", "SW", "S", "SE")[int((a + 22.5) // 45) % 8]


HEAD = f"{'':<28}{'colours':>8}{'box':>8}{'cover':>7}{'outline':>8}{'lit':>6}{'L':>6}{'Lrng':>5}{'light':>7}{'pillow tl/br':>14}"


def row(label, m):
    return (f"{label:<28}{m['colours']:>8}{m['box'][0]:>5}x{m['box'][1]:<2}{m['cover']:>7.0f}{m['outline']:>8.0f}"
            f"{m['lit']:>6.0f}{m['L']:>6.0f}{m['Lrange']:>5.0f}{compass(m['light']):>7}{m['tl']:>8.0f}{m['br']:>6.0f}")


def median(ms):
    med = lambda k: statistics.median(m[k] for m in ms)                            # noqa: E731
    return {"colours": int(med("colours")), "box": (int(statistics.median(m["box"][0] for m in ms)),
                                                     int(statistics.median(m["box"][1] for m in ms))),
            "cover": med("cover"), "outline": med("outline"), "lit": med("lit"), "L": med("L"),
            "Lrange": med("Lrange"), "light": (statistics.mean(m["light"][0] for m in ms),
                                               statistics.mean(m["light"][1] for m in ms)),
            "tl": med("tl"), "br": med("br")}


def main(argv):
    each = "--each" in argv
    only_pack = "--pack" in argv
    targets = [a for a in argv if not a.startswith("--")]
    print(HEAD)
    sets = [("mushroom pack", pack())]
    if not only_pack:
        groups = {}
        keys = sheet.resolve(targets) if targets else list(ICONS)
        for key in keys:
            if key.startswith(FRAMED):
                continue                        # badges and traits sit on frames: another kind of drawing
            group = next(g for g, ks in __import__("icons").GROUPS.items() if key in ks)
            groups.setdefault(group, []).append((key, export.render(key)))
        sets += list(groups.items())
    for name, items in sets:
        ms = [(k, measure(im)) for k, im in items]
        ms = [(k, m) for k, m in ms if m]
        if each:
            for k, m in ms:
                print(row("  " + k, m))
        print(row(f"{name} ({len(ms)})", median([m for _, m in ms])))


if __name__ == "__main__":
    main(sys.argv[1:])
