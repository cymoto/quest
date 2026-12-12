# A tiny letter-grid canvas for the up/down (front and back view) sprites.
# Parts are "stamps": a few rows of palette letters ('.' is see-through). Each stamp gets its own 1-pixel dark
# outline, so later stamps sit on top of earlier ones with a clean edge, just like the side-view sheets.
from PIL import Image

from pixel import blank, grow, paint, OUTLINE


def rgb(hex_colour):
    return tuple(int(hex_colour[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


class Canvas:
    def __init__(self, w, h, palette):
        self.w, self.h = w, h
        self.img = blank(w, h)
        self.pal = {k: rgb(v) for k, v in palette.items()}
        self.pal['K'] = OUTLINE

    # --- drawing -------------------------------------------------------------------------------------------
    def stamp(self, rows, x, y, outline=True, mirror=False):
        """Draw a letter grid with its top-left at (x, y)."""
        if mirror:
            rows = [r[::-1] for r in rows]
        pts = {}
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch not in '. ':
                    pts[(x + i, y + j)] = ch
        self._paint(pts, outline)

    def stampc(self, rows, cx, y, outline=True, mirror=False):
        """Draw a letter grid centred on column cx (for odd widths the middle letter lands on cx)."""
        self.stamp(rows, cx - len(rows[0]) // 2, y, outline, mirror)

    def line(self, p0, p1, ch, outline=True):
        """A 1-pixel line (Bresenham) in one letter."""
        self._paint({p: ch for p in line_points(p0, p1)}, outline)

    def dots(self, pts, ch, outline=False):
        self._paint({p: ch for p in pts}, outline)

    def _paint(self, pts, outline):
        if outline:
            paint(self.img, grow(pts.keys()) - set(pts.keys()), OUTLINE)
        for p, ch in pts.items():
            paint(self.img, {p}, self.pal[ch])


def line_points(p0, p1):
    (x0, y0), (x1, y1) = p0, p1
    dx, dy = abs(x1 - x0), -abs(y1 - y0)
    sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
    err, out = dx + dy, []
    while True:
        out.append((x0, y0))
        if (x0, y0) == (x1, y1):
            return out
        e2 = 2 * err
        if e2 >= dy:
            err += dy; x0 += sx
        if e2 <= dx:
            err += dx; y0 += sy


def shifted(img, dx, dy):
    """The same picture moved by (dx, dy) pixels."""
    out = blank(*img.size)
    out.alpha_composite(img, (0, 0), (0, 0)) if (dx, dy) == (0, 0) else out.paste(img, (dx, dy), img)
    return out


def dead_frame(standing, w, h, foot_y):
    """A lying-down body made from a standing frame: rotate it a quarter turn and rest it on the feet line."""
    box = standing.getbbox()
    body = standing.crop(box).transpose(Image.ROTATE_270)
    if body.height > 12:  # squash tall front views a little so the body lies flat like the side sheets
        body = body.resize((body.width, max(8, body.height * 2 // 3)), Image.NEAREST)
    out = blank(w, h)
    out.alpha_composite(body, (max(0, (w - body.width) // 2), foot_y + 1 - body.height))
    return out
