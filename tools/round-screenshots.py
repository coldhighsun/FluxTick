#!/usr/bin/env python3
"""Give the README screenshots in docs/images transparent, anti-aliased rounded corners.

The screenshots are window captures whose corners are filled with the capture backdrop
(and sometimes desktop pixels). This script fits the window's own corner radius from the
first non-backdrop pixel of each row, then cuts every corner to a rounded rectangle slightly
inside the old arc and paints the partly covered pixels with the window border color, so no
dark fringe is left on a light or dark page.

Usage (requires Pillow, run from anywhere):
    python tools/round-screenshots.py          # dry run: print the fitted radii
    python tools/round-screenshots.py apply    # rewrite the PNGs in place

Frameless captures (asset-focus.png) are skipped. Re-running on already rounded images is
not supported; re-capture or restore them from git first.
"""

import glob
import math
import os
import statistics
import sys

from PIL import Image

IMAGES_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "images")
SKIP = ("asset-focus.png",)
BACKDROP_TOLERANCE = 12
INSET = 0.75  # px; cut inside the old arc to drop its dark fringe
SUPERSAMPLE = 8


def color_distance(a, b):
    """Largest per-channel difference between two RGB(A) pixels."""
    return max(abs(a[i] - b[i]) for i in range(3))


def fit_corner(px, w, h, corner):
    """Fit the outer corner radius of one corner; returns (error, radius) or None."""

    def get(x, y):
        xx = x if corner[0] == 0 else w - 1 - x
        yy = y if corner[1] == 0 else h - 1 - y
        return px[xx, yy][:3]

    backdrop = get(0, 0)
    edges = []
    for y in range(40):
        for x in range(40):
            if color_distance(get(x, y), backdrop) > BACKDROP_TOLERANCE:
                edges.append((y, x))
                break

    best = None
    r = 4.0
    while r <= 40:
        err = 0.0
        n = 0
        for y, e in edges:
            if y >= r:
                continue
            d = r - (y + 0.5)
            predicted = r - math.sqrt(max(r * r - d * d, 0))
            err += (predicted - e - 0.5) ** 2
            n += 1
        if n >= 3 and (best is None or err / n < best[0]):
            best = (err / n, r)
        r += 0.25
    return best


def coverage(x, y, w, h, r):
    """Anti-aliased coverage (0..1) of pixel (x, y) by a w x h rounded rectangle of radius r."""
    inside = 0
    for sy in range(SUPERSAMPLE):
        for sx in range(SUPERSAMPLE):
            px_ = x + (sx + 0.5) / SUPERSAMPLE
            py_ = y + (sy + 0.5) / SUPERSAMPLE
            cx = r if px_ < r else (w - r if px_ > w - r else None)
            cy = r if py_ < r else (h - r if py_ > h - r else None)
            if cx is not None and cy is not None and (px_ - cx) ** 2 + (py_ - cy) ** 2 > r * r:
                continue
            inside += 1
    return inside / (SUPERSAMPLE * SUPERSAMPLE)


def main():
    apply = len(sys.argv) > 1 and sys.argv[1] == "apply"
    files = sorted(
        f
        for f in glob.glob(os.path.join(IMAGES_DIR, "*", "*.png"))
        if os.path.basename(f) not in SKIP
    )

    fitted = []
    for f in files:
        im = Image.open(f).convert("RGBA")
        w, h = im.size
        px = im.load()
        radii = []
        for corner in [(0, 0), (1, 0), (0, 1), (1, 1)]:
            best = fit_corner(px, w, h, corner)
            if best and best[0] < 0.3:  # skip corners with desktop pixels behind them
                radii.append(best[1])
        fitted.extend(radii)
        print(os.path.relpath(f, IMAGES_DIR), w, h, "fits:", radii)

    if not fitted:
        sys.exit("No corner radius could be fitted: the images look already rounded.")

    radius = statistics.median(fitted)
    print(f"radius: {radius}")
    if not apply:
        return

    r = radius + INSET
    n = int(math.ceil(r)) + 2
    for f in files:
        im = Image.open(f).convert("RGBA")
        w, h = im.size
        px = im.load()
        border = px[w // 2, 0]  # window border color along the top edge
        for flip_x, flip_y in [(0, 0), (1, 0), (0, 1), (1, 1)]:
            for yy in range(n):
                for xx in range(n):
                    x = xx if flip_x == 0 else w - 1 - xx
                    y = yy if flip_y == 0 else h - 1 - yy
                    a = coverage(x, y, w, h, r)
                    if a < 1:
                        px[x, y] = (border[0], border[1], border[2], round(255 * a))
        im.save(f, optimize=True)
        print("saved", os.path.relpath(f, IMAGES_DIR))


if __name__ == "__main__":
    main()
