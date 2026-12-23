"""What every place is drawn with: a 96x44 canvas and a few shapes. No smoothing anywhere: a cell is
one colour. Placement rules and how a place is judged: ../README.md, *The places*."""
import math
from functools import lru_cache

from PIL import Image

W, H = 96, 44
FRAMES = 16


class Canvas:
    """The place's cells. Drawing outside it is ignored, so shapes may run off the edges."""

    def __init__(self, fill=(0, 0, 0)):
        self.im = Image.new("RGBA", (W, H), fill + (255,))
        self.px = self.im.load()

    def copy(self):
        c = Canvas()
        c.im.paste(self.im)
        return c

    def put(self, x, y, c):
        if 0 <= x < W and 0 <= y < H:
            self.px[x, y] = c + (255,)

    def mix(self, x, y, c, t):
        """`c` over what is there, at strength `t` (0-1): a glow, a haze, a reflection."""
        if 0 <= x < W and 0 <= y < H:
            p = self.px[x, y]
            self.put(x, y, tuple(round(p[i] + (c[i] - p[i]) * t) for i in range(3)))

    def box(self, x0, y0, x1, y1, c):
        """Corners included."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, c)

    def disc(self, cx, cy, r, c, wide=1.0):
        """`wide` stretches it sideways."""
        for y in range(math.floor(cy - r), math.ceil(cy + r) + 1):
            for x in range(math.floor(cx - r * wide), math.ceil(cx + r * wide) + 1):
                if math.hypot((x - cx) / wide, y - cy) <= r:
                    self.put(x, y, c)

    def under(self, top, c, x0=0, x1=W - 1, bottom=H - 1):
        """A silhouette: every column from `top(x)` down to `bottom`."""
        for x in range(x0, x1 + 1):
            for y in range(round(top(x)), bottom + 1):
                self.put(x, y, c)

    def stamp(self, rows, x, y, inks, mirror=False):
        """A small drawing as text rows, one character per cell, « . » empty."""
        for j, row in enumerate(rows):
            for i, ch in enumerate(row[::-1] if mirror else row):
                if ch != ".":
                    self.put(x + i, y + j, inks[ch])


# ---- the motion: everything repeats every 16 frames (2 s), so a phase is a frame count ----------

def swing(f, phase=0):
    """-1 to 1 and back over the loop: a breath, a bob."""
    return math.sin(2 * math.pi * (f + phase) / FRAMES)


def lit(f, phase, n):
    """True for `n` frames of the loop, starting at frame -`phase`: a blink, a glint."""
    return (f + phase) % FRAMES < n


def along(f, phase=0):
    """0 to 1 over the loop, then again from 0: something rising or falling."""
    return ((f + phase) % FRAMES) / FRAMES


def still(draw):
    """The unmoving part of a place, drawn once: call it for a fresh copy to put the motion on."""
    base = lru_cache(maxsize=None)(draw)
    return lambda: base().copy()
