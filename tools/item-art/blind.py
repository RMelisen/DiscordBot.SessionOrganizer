"""The blind-read test: icons as a member sees them, numbered and shuffled, without their names, for
a reader who has never seen icons.py to name. An icon the reader can't name doesn't say what it
is — the README's first rule — whatever lint.py thinks of its pixels.

    python blind.py insectes              groups, keys or patterns, as sheet.py takes them
    python blind.py insectes --seed 7     another order (default: 1)
    python blind.py --key insectes        print the answers, once the reader has answered
    python blind.py --drafts insectes     every draft in drafts.py, among the group's icons that
                                          have none (out/blind/drafts.png; --key drafts)

Writes out/blind/<name>.png: each icon at 2x and 1x on Discord's dark theme, magnified, under its
number. The answers go to out/blind/answers/<name>.txt, a folder the reader is told not to open.

The reader is a fresh subagent given only the picture's path and the context a member would have
(the kind of thing: "produce from a vegetable garden"), told to name each number in a word or two
and say how sure it is. Score it against --key: a wrong or unsure answer is an icon to redraw;
a right one at low confidence is worth a second look. See README, *The review loop*.
"""
import os
import random
import sys

from PIL import Image, ImageDraw

import export
import sheet
from icons import ICONS

OUT = os.path.join(sheet.HERE, "out", "blind")
ANSWERS = os.path.join(OUT, "answers")


def name_of(argv):
    return argv[0].replace("*", "").replace(".", "_").strip("_") if len(argv) == 1 else "selection"


def build(items, name, seed):
    """items: (answer, art) pairs."""
    order = items[:]
    random.Random(seed).shuffle(order)
    cols = 6
    cw, ch = 2 * sheet.TILE + 24, sheet.TILE + 34
    rows = (len(order) + cols - 1) // cols
    im = Image.new("RGB", (cols * cw + 20, rows * ch + 20), sheet.PAGE)
    draw = ImageDraw.Draw(im)
    for i, (_, small) in enumerate(order):
        x, y = 10 + (i % cols) * cw, 10 + (i // cols) * ch
        draw.text((x, y), f"{i + 1}", font=sheet.FONT, fill=sheet.TEXT)
        im.paste(sheet.magnified(sheet.inline(small, 2)), (x, y + 22))
        im.paste(sheet.magnified(sheet.inline(small)), (x + sheet.TILE + 8, y + 22))
    os.makedirs(ANSWERS, exist_ok=True)
    path = os.path.join(OUT, f"{name}.png")
    im.save(path)
    with open(os.path.join(ANSWERS, f"{name}.txt"), "w", encoding="utf-8") as f:
        f.writelines(f"{i + 1}. {answer}\n" for i, (answer, _) in enumerate(order))
    return path


def main(argv):
    sys.stdout.reconfigure(encoding="utf-8")
    if argv and argv[0] == "--key":
        with open(os.path.join(ANSWERS, f"{name_of(argv[1:])}.txt"), encoding="utf-8") as f:
            print(f.read(), end="")
        return
    seed = 1
    if "--seed" in argv:
        i = argv.index("--seed")
        seed = int(argv[i + 1])
        argv = argv[:i] + argv[i + 2:]
    if argv and argv[0] == "--drafts":
        print(build(draft_items(argv[1:]), "drafts", seed))
        return
    if not argv:
        raise SystemExit(__doc__)
    print(build([icon_item(k) for k in sheet.resolve(argv)], name_of(argv), seed))


def icon_item(key):
    return f"{ICONS[key].name} ({key})", export.render(key)


def draft_items(around):
    """Every draft in drafts.py, among the current icons of the groups or keys named that have no
    draft, so the reader sees each draft in the company it will keep."""
    import drafts
    items = [(f"{ICONS[k].name if k in ICONS else k} ({k}), draft {label}", export.grid_image(k, grid))
             for k, variants in drafts.DRAFTS.items() for label, grid in variants]
    others = [k for k in (sheet.resolve(around) if around else []) if k not in drafts.DRAFTS]
    return items + [icon_item(k) for k in others]


if __name__ == "__main__":
    main(sys.argv[1:])
