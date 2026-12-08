"""Drafting icons from shapes instead of typing pixels: place an ellipse, a box, a polygon or a
hand-drawn silhouette, give it a colour ramp, and the shading follows the README's light (from the
top left, towards the viewer) — so no pillow shading, no bands that just follow the outline. Then
finish by hand: glints, seams, a leaf.

A Fill is the same thing icons.py's helpers take: rows of palette characters, "." for nothing, no
outline yet (centred() or outlined() adds it). Use it in drafts.py, judge it with
`python sheet.py --drafts`, then paste the chosen grid into icons.py as literal rows
(`python drafts.py <key> <label>` prints them): an icon stays a text grid, so a later change in
this file never moves a committed icon.

    f = Fill(12, 12)
    f.ellipse(6, 6.5, 5.5, 5, "red", glint=True)          # a tomato's body, lit as a sphere
    f.blob(2, 0, (".xx.", "xxxx"), "leaf", form="flat")     # its calyx, drawn as a silhouette
    f.put(4, 3, "w")                                        # by hand
    rows = f.rows()

    python shapes.py          a demo: a few shapes printed as grids with their coordinates

Shapes paint in order; a later one covers an earlier one, and with apart=True (the default) the
earlier one gets a 1-cell "#" rim where they meet, like layered(), so the parts stay readable.
"""
import math
import os
import sys

from palette import OUTLINE, PALETTE, TRANSPARENT

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "pixel-checks"))
from pixelchecks import delta_e  # noqa: E402

TWIN = 7.0                             # lint.py's --twin

# Ramps run light to dark along a hue, as the README asks ("shade along a hue ramp, not one colour
# darker"). Two to five colours; the shading uses as many as it has.
RAMPS = {
    "gold":   "yaoR",      # yellow -> orange -> red-brown
    "orange": "feoR",
    "red":    "Ecrz",      # red -> crimson -> plum
    "pink":   "IiCr",
    "plum":   "CnVq",      # lighter than the old prune's M V q, which sank into the dark theme
    "green":  "lLtT",      # green -> teal
    "leaf":   "YlLt",
    "blue":   "BbP",       # blue -> violet
    "sky":    "hDd",
    "cyan":   "xBb",
    "white":  "wsGg",
    "stone":  "sGgk",
    "wood":   "JjUu",
    "cream":  "wJjU",
}

LIGHT = (-0.55, -0.6, 0.58)            # from the top left, and towards the viewer
_n = math.sqrt(sum(c * c for c in LIGHT))
LIGHT = tuple(c / _n for c in LIGHT)
SIDE4 = ((1, 0), (-1, 0), (0, 1), (0, -1))

# How much of a shape each colour of its ramp covers, lightest first: a small lit side, the body
# colour the most, then the turned-away side and a sliver of the darkest. share= overrides it.
SHARES = {1: (1,), 2: (0.6, 0.4), 3: (0.25, 0.5, 0.25), 4: (0.18, 0.42, 0.27, 0.13),
          5: (0.08, 0.2, 0.37, 0.23, 0.12), 6: (0.06, 0.16, 0.3, 0.24, 0.15, 0.09)}


def ramp_of(ramp):
    """A ramp's characters; refused if two neighbours are twins (lint.py's dE 7), whose shared edge
    would vanish at 22 px."""
    chars = RAMPS.get(ramp, ramp)
    bad = [c for c in chars if c not in PALETTE or c == OUTLINE]
    assert not bad and 1 <= len(chars) <= 6, f"ramp {ramp!r}: {bad or 'length'}"
    for a, b in zip(chars, chars[1:]):
        assert delta_e(_rgb(a), _rgb(b)) >= TWIN, f"ramp {ramp!r}: {a} and {b} are twins"
    return chars


def _rgb(ch):
    h = PALETTE[ch]
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def _unit(x, y, z):
    n = math.sqrt(x * x + y * y + z * z) or 1
    return x / n, y / n, z / n


def _lit(normal):
    return max(0.0, sum(a * b for a, b in zip(normal, LIGHT)))


class Fill:
    """A w×h fill being drafted. Coordinates are cells; a shape's centre may be fractional
    (6 is the boundary between cells 5 and 6 of a 12-wide fill, 5.5 the middle of cell 5)."""

    def __init__(self, w, h):
        self.w, self.h = w, h
        self.cells = [[TRANSPARENT] * w for _ in range(h)]

    # ---- shapes ---------------------------------------------------------------------------------

    def ellipse(self, cx, cy, rx, ry, ramp, form="sphere", glint=False, apart=True, angle=0, **kw):
        """Cells whose centre lies inside the ellipse, its rx axis turned `angle` degrees
        anticlockwise (as seen: 45 points up-right). form: sphere (default), dome, flat, cyl_v, cyl_h."""
        ca, sa = math.cos(math.radians(angle)), math.sin(math.radians(angle))

        def local(x, y):                        # the cell centre in the ellipse's own axes, unit-scaled
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            return (dx * ca - dy * sa) / rx, (dx * sa + dy * ca) / ry
        mask = {(x, y) for y in range(self.h) for x in range(self.w) if sum(v * v for v in local(x, y)) <= 1.0}
        normal = None
        if form == "sphere":
            def normal(x, y):
                u, v = local(x, y)
                nz = math.sqrt(max(0.0, 1 - u * u - v * v)) + 0.15
                return _unit(u * ca + v * sa, -u * sa + v * ca, nz)    # back to screen axes
        return self._paint(mask, ramp, form, glint, apart, normal, **kw)

    def region(self, inside, ramp, form="dome", glint=False, apart=True, **kw):
        """Cells whose centre (x + .5, y + .5) passes inside(px, py): unions and cut-outs of circles,
        a bent tube, anything a rule says better than a picture."""
        mask = {(x, y) for y in range(self.h) for x in range(self.w) if inside(x + 0.5, y + 0.5)}
        return self._paint(mask, ramp, form, glint, apart, **kw)

    def circle(self, cx, cy, r, ramp, **kw):
        return self.ellipse(cx, cy, r, r, ramp, **kw)

    def rect(self, x0, y0, x1, y1, ramp, form="cyl_v", glint=False, apart=True, round=0, **kw):
        """Cells x0..x1, y0..y1 inclusive; round cuts that many cells off each corner diagonally."""
        mask = set()
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                dx, dy = min(x - x0, x1 - x), min(y - y0, y1 - y)
                if dx + dy >= round:
                    mask.add((x, y))
        return self._paint(mask, ramp, form, glint, apart, **kw)

    def polygon(self, points, ramp, form="dome", glint=False, apart=True, **kw):
        """Cells whose centre is inside the polygon (points in cell coordinates, any order round)."""
        def inside(px, py):
            hit = False
            for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
                if (ay > py) != (by > py) and px < ax + (py - ay) * (bx - ax) / (by - ay):
                    hit = not hit
            return hit
        mask = {(x, y) for y in range(self.h) for x in range(self.w) if inside(x + 0.5, y + 0.5)}
        return self._paint(mask, ramp, form, glint, apart, **kw)

    def blob(self, x0, y0, rows, ramp, form="dome", glint=False, apart=True, **kw):
        """A silhouette drawn by hand: any character but "." or " " is in. The way to get an exact
        shape (a pear, a leaf, a fish) and still have it shaded for you."""
        mask = {(x0 + i, y0 + j) for j, r in enumerate(rows) for i, c in enumerate(r) if c not in ". "}
        return self._paint(mask, ramp, form, glint, apart, **kw)

    def line(self, x0, y0, x1, y1, ch):
        """A 1-cell line (Bresenham). "+" is the thin outline-coloured line outlined() leaves alone."""
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x1 > x0 else -1), (1 if y1 > y0 else -1)
        err = dx + dy
        while True:
            self.put(x0, y0, ch)
            if (x0, y0) == (x1, y1):
                return self
            e2 = 2 * err
            if e2 >= dy:
                err += dy
                x0 += sx
            if e2 <= dx:
                err += dx
                y0 += sy

    def put(self, x, y, ch):
        if 0 <= x < self.w and 0 <= y < self.h:
            assert ch in PALETTE or ch in (TRANSPARENT, "+"), f"{ch!r} is no palette character"
            self.cells[y][x] = ch
        return self

    def overlay(self, x0, y0, rows):
        """Hand pixels over the draft: "." keeps what is there, anything else replaces it."""
        for j, r in enumerate(rows):
            for i, c in enumerate(r):
                if c != ".":
                    self.put(x0 + i, y0 + j, c)
        return self

    # ---- shading --------------------------------------------------------------------------------

    def _paint(self, mask, ramp, form, glint, apart, normal=None, share=None):
        mask = {(x, y) for x, y in mask if 0 <= x < self.w and 0 <= y < self.h}
        if not mask:
            return self
        chars = ramp_of(ramp)
        normal = normal or self._normal(mask, form)
        light = {p: _lit(normal(*p)) for p in mask}
        # the light only orders the cells; each colour then takes its share of the shape, lightest
        # first (SHARES), so every shape uses its whole ramp whatever its size or form
        share = share or SHARES[len(chars)]
        assert len(share) == len(chars), f"share {share} for {len(chars)} colours"
        order = sorted(mask, key=lambda p: (-light[p], p[1], p[0]))
        bounds, total = [], 0.0
        for s in share:
            total += s
            bounds.append(round(total / sum(share) * len(order)))
        shade = {p: next(i for i, b in enumerate(bounds) if k < b) for k, p in enumerate(order)}
        shade = self._tidy(mask, shade)
        if apart:
            for x, y in mask:
                for dx, dy in SIDE4:
                    n = (x + dx, y + dy)
                    if n not in mask and 0 <= n[0] < self.w and 0 <= n[1] < self.h \
                            and self.cells[n[1]][n[0]] not in (TRANSPARENT, "+"):
                        self.cells[n[1]][n[0]] = OUTLINE
        for (x, y), i in shade.items():
            self.cells[y][x] = chars[i]
        if glint:
            top = max(mask, key=lambda p: (light[p], -p[1], -p[0]))
            self.cells[top[1]][top[0]] = glint if isinstance(glint, str) else "w"
        return self

    def _normal(self, mask, form):
        xs, ys = [x for x, _ in mask], [y for _, y in mask]
        x0, x1, y0, y1 = min(xs), max(xs) + 1, min(ys), max(ys) + 1
        if form == "flat":
            return lambda x, y: (0.0, 0.0, 1.0)
        if form == "cyl_v":
            cx, r = (x0 + x1) / 2, (x1 - x0) / 2
            return lambda x, y: _unit((x + 0.5 - cx) / r, 0.25, math.sqrt(max(0.0, 1 - ((x + 0.5 - cx) / r) ** 2)) + 0.15)
        if form == "cyl_h":
            cy, r = (y0 + y1) / 2, (y1 - y0) / 2
            return lambda x, y: _unit(-0.2, (y + 0.5 - cy) / r, math.sqrt(max(0.0, 1 - ((y + 0.5 - cy) / r) ** 2)) + 0.15)
        if form != "dome":
            raise ValueError(f"form {form!r}: sphere (ellipses), dome, flat, cyl_v or cyl_h")
        # dome: a height from each cell's distance to the edge, rounded like a pebble; the normal is
        # its slope. Works for any silhouette, which is what blob() and polygon() need.
        dist = _distance(mask)
        top = max(dist.values())
        height = {p: math.sqrt(max(0.0, 1 - (1 - d / top) ** 2)) * top for p, d in dist.items()}

        def h(x, y):
            return height.get((x, y), 0.0)

        def normal(x, y):
            gx = (h(x + 1, y) - h(x - 1, y)) / 2
            gy = (h(x, y + 1) - h(x, y - 1)) / 2
            return _unit(-gx, -gy, 1.0)
        return normal

    @staticmethod
    def _tidy(mask, shade):
        """A lone cell whose four neighbours in the shape are all one other shade takes that shade."""
        out = dict(shade)
        for (x, y), s in shade.items():
            ns = [shade[(x + dx, y + dy)] for dx, dy in SIDE4 if (x + dx, y + dy) in mask]
            if len(ns) == 4 and len(set(ns)) == 1 and ns[0] != s:
                out[(x, y)] = ns[0]
        return out

    # ---- out ------------------------------------------------------------------------------------

    def rows(self):
        return ["".join(r) for r in self.cells]

    def show(self, title=""):
        """The fill with its column and row numbers, to name a cell for a hand fix."""
        if title:
            print(title)
        print("     " + "".join(str(x % 10) for x in range(self.w)))
        for y, r in enumerate(self.rows()):
            print(f"  {y:>2} {r}")
        return self


# ---- rules for region() ---------------------------------------------------------------------------

def disc(cx, cy, r):
    return lambda px, py: (px - cx) ** 2 + (py - cy) ** 2 <= r * r


def tube(a, b, r):
    """Within r of the segment a-b: a stalk, a bone, a handle of some thickness."""
    (ax, ay), (bx, by) = a, b
    vx, vy = bx - ax, by - ay
    length = vx * vx + vy * vy or 1

    def inside(px, py):
        t = max(0.0, min(1.0, ((px - ax) * vx + (py - ay) * vy) / length))
        return (px - ax - t * vx) ** 2 + (py - ay - t * vy) ** 2 <= r * r
    return inside


def arc(cx, cy, r_out, r_in, start, end):
    """A ring between two radii, from angle start to end (degrees, anticlockwise as seen, 0 = right).
    r_in may be a function of the angle's progress t (0 at start, 1 at end): a tapering curl."""
    def inside(px, py):
        dx, dy = px - cx, cy - py
        a = math.degrees(math.atan2(dy, dx)) % 360
        span = (end - start) % 360
        t = ((a - start) % 360) / span if span else 0
        if t > 1:
            return False
        inner = r_in(t) if callable(r_in) else r_in
        return inner * inner <= dx * dx + dy * dy <= r_out * r_out
    return inside


def union(*rules):
    return lambda px, py: any(r(px, py) for r in rules)


def minus(rule, *cut):
    return lambda px, py: rule(px, py) and not any(c(px, py) for c in cut)


def _distance(mask):
    """Each cell's distance (chamfer 3-4, in cells) to the nearest cell outside the shape, from 1."""
    big = 10 ** 6
    dist = {p: big for p in mask}
    for x, y in mask:
        if any((x + dx, y + dy) not in mask for dx, dy in SIDE4):
            dist[(x, y)] = 3
    order = sorted(mask, key=lambda p: (p[1], p[0]))
    for seq, steps in ((order, ((-1, 0, 3), (0, -1, 3), (-1, -1, 4), (1, -1, 4))),
                       (order[::-1], ((1, 0, 3), (0, 1, 3), (1, 1, 4), (-1, 1, 4)))):
        for x, y in seq:
            for dx, dy, c in steps:
                n = (x + dx, y + dy)
                if n in dist and dist[n] + c < dist[(x, y)]:
                    dist[(x, y)] = dist[n] + c
    return {p: d / 3 for p, d in dist.items()}


if __name__ == "__main__":
    Fill(12, 12).ellipse(6, 6.5, 5.6, 5.2, "red", glint=True).show("sphere, red ramp")
    Fill(12, 12).blob(2, 0, (
        "....xx....",
        "...xxxx...",
        "...xxxx...",
        "..xxxxxx..",
        ".xxxxxxxx.",
        "xxxxxxxxxx",
        "xxxxxxxxxx",
        "xxxxxxxxxx",
        ".xxxxxxxx.",
        "..xxxxxx.."), "leaf", glint=True).show("blob, dome, leaf ramp (a pear)")
    Fill(12, 12).rect(2, 1, 9, 10, "white", round=2).show("box, cyl_v, white ramp")
