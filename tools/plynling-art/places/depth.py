"""What gives a place its depth: one light, round shapes, ground running away from us, haze, shadows on the ground. The light
comes from the upper left, a little from the front, as on the sprites. A ramp goes from its lightest colour to its darkest."""
import math

from places.kit import H, W

LIGHT = (-.52, -.62, .59)


def blend(a, b, t):
    return tuple(round(p + (q - p) * t) for p, q in zip(a, b))


def haze(ramp, air, t):
    """The same colours seen through `t` (0-1) of air: paler and closer together."""
    return [blend(ink, air, t) for ink in ramp]


def tone(ramp, light, x=0, y=0, soft=.0):
    """The ramp's colour for a light of 0 (dark) to 1; `soft` breaks the border between two tones into a checker."""
    at = (1 - light) * (len(ramp) - 1) + soft * ((x + y) % 2 - .5)
    return ramp[max(0, min(len(ramp) - 1, round(at)))]


def ball(c, cx, cy, rx, ry, ramp, soft=.5, y0=-99, y1=99, gain=1.0, dim=.0):
    """A round thing, lit; only its rows `y0` to `y1`. `gain` sharpens the light, `dim` takes some away."""
    for y in range(max(y0, math.floor(cy - ry)), min(y1, math.ceil(cy + ry)) + 1):
        for x in range(math.floor(cx - rx), math.ceil(cx + rx) + 1):
            u, v = (x - cx) / (rx + .3), (y - cy) / (ry + .3)
            if u * u + v * v <= 1:
                n = math.sqrt(1 - u * u - v * v)
                light = u * LIGHT[0] + v * LIGHT[1] + n * LIGHT[2]
                c.put(x, y, tone(ramp, .5 + (light - .32) * .78 * gain - dim, x, y, soft))


def pillar(c, left, right, y0, y1, ramp, soft=.4):
    """An upright round thing between `left(y)` and `right(y)`: lit on its left, dark on its right, a paler edge at the very end."""
    for y in range(y0, y1 + 1):
        a, b = left(y), right(y)
        for x in range(round(a), round(b) + 1):
            u = (x - a + .5) / max(1, b - a + 1)
            light = 1 - abs(u - .24) * 1.45 if u < .9 else .3
            c.put(x, y, tone(ramp, light, x, y, soft))


def _hash(i, j, seed):
    n = (i * 374761393 + j * 668265263 + seed * 1442695041) & 0xffffffff
    n = ((n ^ (n >> 13)) * 1274126177) & 0xffffffff
    return ((n ^ (n >> 16)) & 0xffff) / 0xffff


def noise(u, v, seed=1):
    """0 to 1, smooth over about one unit: patches that aren't regular."""
    i, j = math.floor(u), math.floor(v)
    s, t = u - i, v - j
    s, t = s * s * (3 - 2 * s), t * t * (3 - 2 * t)
    top = _hash(i, j, seed) * (1 - s) + _hash(i + 1, j, seed) * s
    low = _hash(i, j + 1, seed) * (1 - s) + _hash(i + 1, j + 1, seed) * s
    return top * (1 - t) + low * t


def far(y, horizon):
    """How far the ground is on row `y`: 1 at the bottom of the picture, growing to the horizon."""
    return (H - horizon) / max(.6, y - horizon)


def spot(x, y, horizon, middle=48):
    """Where cell (x, y) is on the ground, in cells of the bottom row: across, and away from us."""
    z = far(y, horizon)
    return (x - middle) * z, 30 * z


def ground(c, top, ramp, air, horizon, patch=13, rough=1.0, seed=1, light=lambda x, y: 0, bottom=H - 1):
    """The ground from `top(x)` down: broad patches of about `patch` cells near us, smaller, paler and fainter with distance, so
    it reads as a surface going away and not as a texture. Calmer behind the Plynling. `light(x, y)` adds or takes away (-1 to 1)."""
    for x in range(W):
        for y in range(round(top(x)), bottom + 1):
            z = far(y, horizon)
            u, v = spot(x, y, horizon)
            n = .82 * noise(u / patch, v / patch, seed) + .18 * noise(u / patch * 2.6, v / patch * 2.6, seed + 7)
            calm = (.6 if abs(x - 48) < 17 else 1) / (1 + .22 * (z - 1))
            value = .5 + (n - .5) * 1.7 * rough * calm + light(x, y)
            c.put(x, y, tone(haze(ramp, air, min(.7, .1 * (z - 1))), value))


def shade(c, cx, cy, rx, ry, ink, t=.45, lean=0):
    """A shadow on the ground: an ellipse, leaning `lean` cells to the right per row down."""
    for y in range(math.floor(cy - ry), math.ceil(cy + ry) + 1):
        for x in range(math.floor(cx - rx - 3), math.ceil(cx + rx + 3) + 1):
            if ((x - cx - lean * (y - cy)) / (rx + .3)) ** 2 + ((y - cy) / (ry + .3)) ** 2 <= 1:
                c.mix(x, y, ink, t)


def table(points, y):
    """A value read off `points` ((y, value), y growing), straight between them."""
    for (y0, a), (y1, b) in zip(points, points[1:]):
        if y <= y1:
            return a + (b - a) * max(0, (y - y0) / (y1 - y0))
    return points[-1][1]
