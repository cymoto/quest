# Small pixel-art helpers shared by the sprite scripts.
# Shapes are sets of (x, y) pixels; part() paints a shape with a 1-pixel dark outline around it.
from PIL import Image

OUTLINE = (27, 27, 36, 255)


def blank(w, h):
    return Image.new('RGBA', (w, h), (0, 0, 0, 0))


def ellipse(cx, cy, rx, ry):
    """Pixels inside an axis-aligned ellipse."""
    return {(x, y) for y in range(int(cy - ry) - 1, int(cy + ry) + 2)
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2)
            if ((x - cx) / max(rx, 0.5)) ** 2 + ((y - cy) / max(ry, 0.5)) ** 2 <= 1.0}


def rect(x0, y0, x1, y1):
    """Pixels in a rectangle, both corners included."""
    return {(x, y) for y in range(y0, y1 + 1) for x in range(x0, x1 + 1)}


def thick_line(p0, p1, r):
    """A line of round dots of radius r from p0 to p1."""
    (x0, y0), (x1, y1) = p0, p1
    steps = max(1, int(max(abs(x1 - x0), abs(y1 - y0)) * 2))
    out = set()
    for i in range(steps + 1):
        t = i / steps
        out |= ellipse(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, r, r)
    return out


def polygon(points):
    """Pixels inside a polygon (even-odd rule, sampled at pixel centres)."""
    xs = [p[0] for p in points]; ys = [p[1] for p in points]
    out = set()
    for y in range(int(min(ys)), int(max(ys)) + 1):
        for x in range(int(min(xs)), int(max(xs)) + 1):
            if _inside(x + 0.5, y + 0.5, points): out.add((x, y))
    return out


def _inside(x, y, pts):
    hit = False
    for i in range(len(pts)):
        (ax, ay), (bx, by) = pts[i], pts[i - 1]
        if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax: hit = not hit
    return hit


def grow(shape):
    """The shape plus its 4-neighbours (used for outlines)."""
    out = set(shape)
    for x, y in shape: out |= {(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)}
    return out


def paint(img, shape, color):
    w, h = img.size; px = img.load()
    for x, y in shape:
        if 0 <= x < w and 0 <= y < h: px[x, y] = color


def part(img, shape, color, outline=True):
    """Paint a shape with its own outline, so parts drawn later sit on top with a clean edge."""
    if outline: paint(img, grow(shape), OUTLINE)
    paint(img, shape, color)


def shade(img, shape, cx, cy, rx, ry, dark, light):
    """Darken the lower-right of a shape and light its upper-left, for a simple round look."""
    for x, y in shape:
        k = (x - cx) / max(rx, 1) + (y - cy) / max(ry, 1)
        if k > 0.7: paint(img, {(x, y)}, dark)
        elif k < -0.9 and light: paint(img, {(x, y)}, light)


def lay_down(frame, w, h, foot_y):
    """Turn a standing frame onto its back (head to the right, as if knocked backwards) for a 'dead' frame."""
    box = frame.getbbox()
    body = frame.crop(box).transpose(Image.ROTATE_270)
    out = blank(w, h)
    out.alpha_composite(body, (max(0, (w - body.width) // 2), foot_y + 1 - body.height))
    return out


def save_sheet(frames, out_dir, name, fw, fh, extra_json=None):
    """Save frames as one horizontal row at 1x and 3x, plus a JSON describing it."""
    import json, os
    sheet = blank(fw * len(frames), fh)
    for i, f in enumerate(frames): sheet.alpha_composite(f, (i * fw, 0))
    sheet.save(os.path.join(out_dir, name + '_1x.png'))
    sheet.resize((sheet.width * 3, sheet.height * 3), Image.NEAREST).save(os.path.join(out_dir, name + '_3x.png'))
    if extra_json is not None:
        meta = dict(name=name, files={'1x': name + '_1x.png', '3x': name + '_3x.png'},
                    layout='one horizontal row of frames, left to right, no padding, transparent background',
                    frame_width=fw, frame_height=fh, frame_count=len(frames),
                    coordinates='All x/y values are in 1x pixels from the top-left of a frame. Multiply by 3 for the 3x sheet.')
        meta.update(extra_json)
        with open(os.path.join(out_dir, name + '.json'), 'w') as fh_:
            json.dump(meta, fh_, indent=2)
    return sheet
