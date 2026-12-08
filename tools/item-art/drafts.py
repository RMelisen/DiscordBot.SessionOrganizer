"""Variants waiting for the owner's pick: two or three drafts of an icon, judged side by side with the
current one (`python sheet.py --drafts [key…]`), never exported.

    draft("col.cerise", "A shapes", *centred(*f.rows()))   a full 16×16 grid (or 22×22 for badges, traits)

    python drafts.py                       every draft, by key
    python drafts.py col.cerise "A shapes" the chosen draft as literal rows, to paste into icons.py

Once a variant is picked, its rows go into icons.py and every draft of that key leaves this file.
Why the others lost goes in VERDICTS.md — that is what stops the same mistake coming back.
"""
import sys

from icons import centred  # noqa: F401  (drafts use it)
from shapes import Fill  # noqa: F401

DRAFTS: dict = {}


def draft(key, label, *rows):
    assert all(label != l for l, _ in DRAFTS.get(key, [])), f"{key}: two drafts called {label!r}"
    DRAFTS.setdefault(key, []).append((label, tuple(rows)))


# No drafts waiting. The last round (the produce, 2026-12-07, whose icons were then dropped) and
# why each variant won or lost are in VERDICTS.md.


def main(argv):
    if not argv:
        for key, variants in DRAFTS.items():
            print(f"{key}: {', '.join(l for l, _ in variants)}")
        return
    key, label = argv[0], " ".join(argv[1:])
    rows = dict(DRAFTS.get(key, [])).get(label)
    if rows is None:
        raise SystemExit(f"no draft {label!r} of {key}; drafts: {[l for l, _ in DRAFTS.get(key, [])]}")
    print(",\n".join(f'     "{r}"' for r in rows) + ")")


if __name__ == "__main__":
    main(sys.argv[1:])
