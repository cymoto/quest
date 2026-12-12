"""Tiny pixel-art canvas for the story event scenes.

Every scene is SCENE_W x SCENE_H pixels with hard edges, drawn with the same dark outline
colour as the hero and enemy sprites, so the game can show them scaled up with Nearest filtering.
"""
import math, random
from PIL import Image

SCENE_W, SCENE_H = 96, 54
K = '#1b1b24'  # outline colour shared with the character sprites

# Sky / far hills / near hills / ground for each event mood, matching the story demo's road strip.
MOODS = {
    'day':    dict(sky='#7fb4d9', far='#6c9a9a', near='#3f6b52', ground='#4d7a3c'),
    'dusk':   dict(sky='#e39a6b', far='#8a6070', near='#4a3d52', ground='#5a4a3a'),
    'night':  dict(sky='#1b2748', far='#2c3d62', near='#1c2a3c', ground='#253428'),
    'forest': dict(sky='#9fd0ae', far='#3d7050', near='#24503a', ground='#2e5a2a'),
    'crypt':  dict(sky='#2a2236', far='#3d3350', near='#2a2438', ground='#3a3640'),
}

# The same places after dark, for events whose timeOfDay is "night" (data/story/events.json).
# The night and crypt moods are already dark, so they keep their own colours.
NIGHT_MOODS = {
    'day':    dict(sky='#1f2d52', far='#34496b', near='#22384a', ground='#2b4230'),
    'dusk':   dict(sky='#2a2148', far='#3d3358', near='#2a2440', ground='#2e2a30'),
    'forest': dict(sky='#1a2e3a', far='#1d3a34', near='#132a24', ground='#1a3320'),
}

# Colours that give off light: the night grade leaves them bright.
LIGHTS = {'#fff4b4', '#7cf0c8', '#f7d65a', '#ffe08a', '#ff9a3c', '#9be8ff', '#e8e2d0'}


def palette(mood, time='day'):
    """Sky / hill / ground colours for a mood at a time of day."""
    if time == 'night' and mood in NIGHT_MOODS:
        return NIGHT_MOODS[mood]
    return MOODS.get(mood, MOODS['day'])


def rgb(c):
    return tuple(int(c[i:i + 2], 16) for i in (1, 3, 5)) if isinstance(c, str) else tuple(c[:3])


def mix(a, b, t):
    """Blend colour a toward b by t (0..1), returned as hex."""
    a, b = rgb(a), rgb(b)
    return '#%02x%02x%02x' % tuple(round(x + (y - x) * t) for x, y in zip(a, b))


class Scene:
    def __init__(self, mood='day', seed=1, time='day'):
        self.mood = palette(mood, time)
        self.mood_name = mood
        self.time = time
        self.img = Image.new('RGB', (SCENE_W, SCENE_H), rgb(self.mood['sky']))
        self.rand = random.Random(seed)

    # ---- single pixels and simple shapes ----
    def px(self, x, y, c):
        if 0 <= x < SCENE_W and 0 <= y < SCENE_H and c:
            self.img.putpixel((int(x), int(y)), rgb(c))

    def rect(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.px(xx, yy, c)

    def box(self, x, y, w, h, fill, line=K):
        """Filled rectangle with a one-pixel outline."""
        self.rect(x, y, w, h, line)
        self.rect(x + 1, y + 1, w - 2, h - 2, fill)

    def line(self, x0, y0, x1, y1, c):
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        while True:
            self.px(x0, y0, c)
            if x0 == x1 and y0 == y1:
                return
            e2 = 2 * err
            if e2 >= dy:
                err += dy; x0 += sx
            if e2 <= dx:
                err += dx; y0 += sy

    def disc(self, cx, cy, r, c):
        for y in range(-r, r + 1):
            for x in range(-r, r + 1):
                if x * x + y * y <= r * r + r * 0.6:
                    self.px(cx + x, cy + y, c)

    def ring_disc(self, cx, cy, r, fill, line=K):
        self.disc(cx, cy, r + 1, line)
        self.disc(cx, cy, r, fill)

    def dither(self, x, y, w, h, c):
        """Checkerboard of colour c over an area (soft edges, fog, light)."""
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if (xx + yy) % 2 == 0:
                    self.px(xx, yy, c)

    def sparse(self, x, y, w, h, c, every=4):
        """Thin scatter of colour c, one pixel in `every` (light beams, mist)."""
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                if (xx * 3 + yy * (every // 2 + 1)) % every == 0:
                    self.px(xx, yy, c)

    def haze(self, x, y, w, h, c, t=0.35):
        """Blend an area toward colour c (fog, light shafts) without breaking the hard pixels."""
        for yy in range(max(0, y), min(SCENE_H, y + h)):
            for xx in range(max(0, x), min(SCENE_W, x + w)):
                self.px(xx, yy, mix(self.img.getpixel((xx, yy)), c, t))

    def haze_disc(self, cx, cy, r, c, t=0.3):
        """Round soft glow: blend a disc toward colour c."""
        for y in range(-r, r + 1):
            for x in range(-r, r + 1):
                if x * x + y * y <= r * r and 0 <= cx + x < SCENE_W and 0 <= cy + y < SCENE_H:
                    self.px(cx + x, cy + y, mix(self.img.getpixel((cx + x, cy + y)), c, t))

    def sprite(self, rows, pal, x, y, flip=False):
        """Paste an ASCII sprite. '.' is transparent; other letters look up pal (K defaults to outline)."""
        pal = {'K': K, **pal}
        for j, row in enumerate(rows):
            r = row[::-1] if flip else row
            for i, ch in enumerate(r):
                if ch != '.':
                    self.px(x + i, y + j, pal[ch])

    # ---- backdrops ----
    def sky(self, horizon):
        top = mix(self.mood['sky'], '#000000', 0.18)
        low = mix(self.mood['sky'], '#ffffff', 0.18)
        bands = [(0, top), (horizon // 3, self.mood['sky']), (horizon * 2 // 3, low)]
        for i, (y0, c) in enumerate(bands):
            y1 = bands[i + 1][0] if i + 1 < len(bands) else horizon
            self.rect(0, y0, SCENE_W, y1 - y0, c)
            if i:
                self.dither(0, y0 - 1, SCENE_W, 1, c)
        if self.mood_name in ('night', 'crypt') or self.time == 'night':
            for _ in range(22):
                self.px(self.rand.randrange(SCENE_W), self.rand.randrange(max(1, horizon - 6)), '#e8e2d0' if self.rand.random() < .6 else '#8a93a6')

    def hills(self, horizon, colour, amp, phase, step=2):
        for x in range(0, SCENE_W, step):
            t = x / SCENE_W * math.pi * 2
            h = amp * (0.55 + 0.25 * math.sin(t * 2 + phase) + 0.2 * math.sin(t * 5 + phase * 2))
            self.rect(x, horizon - int(h), step, int(h) + 1, colour)

    def trees(self, horizon, colour, count, seed=0, tall=8):
        r = random.Random(seed)
        for _ in range(count):
            x = r.randrange(0, SCENE_W - 4)
            h = tall + r.randrange(0, 5)
            self.rect(x + 1, horizon - h, 3, h, colour)
            self.rect(x, horizon - h + 3, 5, h - 3, colour)

    def ground(self, horizon, colour=None, tufts=True):
        g = colour or self.mood['ground']
        self.rect(0, horizon, SCENE_W, SCENE_H - horizon, g)
        self.rect(0, horizon, SCENE_W, 1, mix(g, '#000000', .25))
        if tufts:
            light = mix(g, '#ffffff', .18)
            for _ in range(14):
                x, y = self.rand.randrange(SCENE_W), self.rand.randrange(horizon + 3, SCENE_H)
                self.px(x, y, light); self.px(x + 1, y - 1, light)

    def outdoors(self, horizon=34, trees=0, far_amp=12, near_amp=7):
        """Standard outdoor backdrop for the event's mood: sky, two hill layers, ground."""
        self.sky(horizon)
        self.hills(horizon, self.mood['far'], far_amp, 0.7)
        self.hills(horizon, self.mood['near'], near_amp, 2.1)
        if trees:
            self.trees(horizon, self.mood['near'], trees, seed=trees)
        self.ground(horizon)

    def road(self, horizon, colour='#8a7a5a', top_w=10, bottom_w=44, cx=48):
        """A road running from the horizon toward the viewer."""
        for y in range(horizon, SCENE_H):
            t = (y - horizon) / max(1, SCENE_H - 1 - horizon)
            w = round(top_w + (bottom_w - top_w) * t)
            self.rect(cx - w // 2, y, w, 1, colour)
            self.px(cx - w // 2 - 1, y, mix(colour, '#000000', .3)); self.px(cx + w - w // 2, y, mix(colour, '#000000', .3))

    def stone_wall(self, x, y, w, h, base='#4a4458'):
        """Brick wall for indoor scenes."""
        dark, light = mix(base, '#000000', .35), mix(base, '#ffffff', .1)
        self.rect(x, y, w, h, base)
        for j, yy in enumerate(range(y, y + h, 5)):
            self.rect(x, yy, w, 1, dark)
            off = 0 if j % 2 else 4
            for xx in range(x + off, x + w, 8):
                self.rect(xx, yy, 1, 5, dark)
                self.px(xx + 1, yy + 1, light)

    def night_grade(self):
        """Moonlight: darken and cool every pixel that isn't a light (lamps, glows, stars), for a day scene at night."""
        for y in range(SCENE_H):
            for x in range(SCENE_W):
                c = '#%02x%02x%02x' % self.img.getpixel((x, y))
                if c not in LIGHTS:
                    r, g, b = rgb(c)
                    self.img.putpixel((x, y), (round(r * .5), round(g * .55), round(min(255, b * .8 + 18))))

    def frame(self):
        return self.img

    def save(self, path):
        self.img.save(path)
