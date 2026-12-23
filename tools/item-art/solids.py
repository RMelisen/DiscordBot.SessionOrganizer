"""Drafting an icon from a 3D model: build the object from balls, limbs and crystals, turn it to its
best angle, and render() gives the 22×22 grid with the light, the overlaps and the outline worked
out. Then finish by hand: a render has the volume a hand-typed grid lacks, and none of its clarity.

shapes.py is for flat things seen face on; this is for objects, which should be seen at an angle.

    scene = [("body", "foRr", at(ball(3.3, 2.9), -3.4, 1.8, az=-25)),        # a part: name, ramp, solid
             ("leg", "Rr", union(limb((0, 0, 1), (2, -1, 3), .36), limb((2, -1, 3), (3, -5, 3), .36)))]
    print("\\n".join(render(scene)))

Units: the frame is 16 wide whatever its size in cells, centre (0, 0), x right, y up, z towards the
viewer. Keep a model within ±6.5, so its outline stays off the frame's edge.
A ramp is palette characters, light to dark; shades= moves where the light changes colour (cosines,
lightest first). A part standing well in front of another cuts a "#" line into the one behind; give
two parts the same name to keep them joined.

    python solids.py          a demo: a cane

What the first round taught (2026-12, six icons):
- A limb is .33 to .4 thick: thinner and it breaks up between cells. Colour it (R, G), never "k":
  dark legs vanish on Discord's dark theme.
- Leave air between limbs, about 3 cells, or their outlines merge into a black mass.
- By hand afterwards: straighten stair-steps, draw facets as clean columns, one or two "w" glints,
  an eye. Thin parallel detail (a shell's ribs) comes out as noise: draw it by hand from the start.
"""
import math

from palette import OUTLINE, PALETTE, TRANSPARENT

LIGHT = (-0.50, 0.68, 0.54)            # from the top left, towards the viewer
_n = math.sqrt(sum(c * c for c in LIGHT))
LIGHT = tuple(c / _n for c in LIGHT)
SHADES = (0.80, 0.45, 0.10, -0.20)     # where the light steps down a ramp
HALF = 8.0                             # half the frame, in units
FAR = 14.0
SIDE4 = ((1, 0), (-1, 0), (0, 1), (0, -1))


# ---- solids: a function of a point, its distance to the surface (negative inside) ----------------

def ball(rx, ry=None, rz=None):
    """A ball, or an ellipsoid with a radius per axis (rz small: a wing, a petal)."""
    ry = ry or rx
    rz = rz or min(rx, ry)
    least = min(rx, ry, rz)
    return lambda p: (math.sqrt((p[0] / rx) ** 2 + (p[1] / ry) ** 2 + (p[2] / rz) ** 2) - 1) * least


def limb(a, b, r, r2=None):
    """A rounded stick from a to b, r thick at a and r2 at b."""
    r2 = r if r2 is None else r2
    ab = [b[i] - a[i] for i in range(3)]
    d = sum(c * c for c in ab) or 1

    def f(p):
        t = max(0.0, min(1.0, sum((p[i] - a[i]) * ab[i] for i in range(3)) / d))
        return math.sqrt(sum((p[i] - a[i] - t * ab[i]) ** 2 for i in range(3))) - (r + (r2 - r) * t)
    return f


def crystal(r, h, tip, sides=6, turn=0):
    """A prism standing on y = 0, h tall to its shoulder, then a point tip tall."""
    faces = [(math.cos(2 * math.pi * i / sides + math.radians(turn)),
              math.sin(2 * math.pi * i / sides + math.radians(turn))) for i in range(sides)]
    slant = math.hypot(tip, r)

    def f(p):
        x, y, z = p
        side = max(nx * x + nz * z for nx, nz in faces)
        return max(side - r, ((side - r) * tip + (y - h) * r) / slant, -y)
    return f


def slab(lo, hi, axis=0):
    """Everything between two planes: both(body, slab(-1, 1)) is a stripe round a body."""
    return lambda p: max(lo - p[axis], p[axis] - hi)


def union(*solids):
    return lambda p: min(f(p) for f in solids)


def both(*solids):
    return lambda p: max(f(p) for f in solids)


def minus(solid, hole):
    return lambda p: max(solid(p), -hole(p))


def at(solid, x=0, y=0, z=0, ax=0, ay=0, az=0):
    """The solid moved to (x, y, z) and turned, in degrees: az in the picture (counter-clockwise),
    ay round the vertical, ax tipped towards the viewer."""
    (ca, sa), (cb, sb), (cc, sc) = ((math.cos(math.radians(a)), math.sin(math.radians(a))) for a in (az, ay, ax))

    def f(p):
        X, Y, Z = p[0] - x, p[1] - y, p[2] - z
        X, Y = ca * X + sa * Y, ca * Y - sa * X
        X, Z = cb * X - sb * Z, sb * X + cb * Z
        Y, Z = cc * Y + sc * Z, cc * Z - sc * Y
        return solid((X, Y, Z))
    return f


# ---- the picture ---------------------------------------------------------------------------------

def _hit(parts, x, y):
    """The first part a ray into the picture meets, and how deep."""
    z = FAR
    for _ in range(80):
        d, i = min((part[2]((x, y, z)), i) for i, part in enumerate(parts))
        if d < 0.02:
            return i, z
        z -= max(d * 0.8, 0.02)
        if z < -FAR:
            return None
    return (i, z) if d < 0.12 else None


def _light(solid, p, e=0.03):
    n = [solid(tuple(c + e * (i == k) for i, c in enumerate(p))) - solid(tuple(c - e * (i == k) for i, c in enumerate(p)))
         for k in range(3)]
    return sum(a * b for a, b in zip(n, LIGHT)) / (math.sqrt(sum(c * c for c in n)) or 1)


def render(parts, size=22, samples=4, need=0.5, step=1.2):
    """The scene as rows of palette characters, outlined. A cell is filled when need of it is covered;
    a part step nearer than its neighbour gets a dark line round it."""
    parts = [tuple(p) + (SHADES,) * (4 - len(p)) for p in parts]
    for name, ramp, _, _ in parts:
        assert ramp and all(c in PALETTE for c in ramp), f"{name}: ramp {ramp!r}"
    cell = 2 * HALF / size
    grid = [[TRANSPARENT] * size for _ in range(size)]
    seen = {}
    for gy in range(size):
        for gx in range(size):
            hits = {}
            for sy in range(samples):
                for sx in range(samples):
                    x, y = -HALF + (gx + (sx + .5) / samples) * cell, HALF - (gy + (sy + .5) / samples) * cell
                    hit = _hit(parts, x, y)
                    if hit:
                        hits.setdefault(hit[0], []).append((_light(parts[hit[0]][2], (x, y, hit[1])), hit[1]))
            if sum(map(len, hits.values())) < need * samples ** 2:
                continue
            i = max(hits, key=lambda k: len(hits[k]))
            lit = sum(h[0] for h in hits[i]) / len(hits[i])
            name, ramp, _, shades = parts[i]
            grid[gy][gx] = ramp[min(sum(lit < s for s in shades), len(ramp) - 1)]
            seen[gx, gy] = name, sum(h[1] for h in hits[i]) / len(hits[i])
    behind = [(x, y) for (x, y), (name, z) in seen.items()
              if any((x + dx, y + dy) in seen and seen[x + dx, y + dy][0] != name and seen[x + dx, y + dy][1] - z > step
                     for dx, dy in SIDE4)]
    for x, y in behind:
        grid[y][x] = OUTLINE
    return outlined("".join(r) for r in grid)


def outlined(rows):
    """The rows with "#" wherever the drawing meets air; for a hand-finished fill too."""
    rows = list(rows)
    size = len(rows)
    assert all(len(r) == size for r in rows), [(y, len(r)) for y, r in enumerate(rows) if len(r) != size]
    filled = {(x, y) for y, r in enumerate(rows) for x, c in enumerate(r) if c not in (TRANSPARENT, OUTLINE)}
    return ["".join(OUTLINE if c == TRANSPARENT and any((x + dx, y + dy) in filled for dx, dy in SIDE4) else c
                    for x, c in enumerate(r)) for y, r in enumerate(rows)]


if __name__ == "__main__":
    arc = [(3.9 + 2.3 * math.cos(math.radians(a)), 2.4 + 2.3 * math.sin(math.radians(a)), 0) for a in range(140, -69, -26)]
    print("\n".join(render([
        ("shaft", "JjUu", limb((1.4, 1.8, 0), (-4.8, -5.0, 0), .92), (.72, .3, -.1)),
        ("collar", "wsG", limb((2.0, 2.3, 0), (1.5, 1.8, 0), 1.15)),
        ("crook", "wyaoR", union(*(limb(a, b, .95) for a, b in zip(arc, arc[1:]))), (.95, .66, .25, -.15)),
        ("tip", "sG", limb((-5.0, -5.2, 0), (-5.6, -5.8, 0), .92), (.4,)),
    ])))
