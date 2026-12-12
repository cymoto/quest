"""Draws the fight backgrounds: one 480x270 picture per story mood and time of day.

Run:  python3 tools/art/fight_backgrounds/make_fight_backgrounds.py      (from the project folder)
Writes assets/fight/backgrounds/<mood>_<day|night>.png. Pass --preview to also write
/tmp/fight_backgrounds_preview.png with all ten side by side.

Each picture is ground seen from above (grass, dry earth, forest floor or flagstones) filling the screen,
with scenery (trees, rocks, graves, pillars, torches) only in the 40 pixel margins left and right of the
grid, so nothing busy sits under the heroes and enemies. The game draws its grid lines on top.
The ground stays dark and low in contrast so the outlined sprites remain the brightest things on screen.
Night versions are the day picture darkened toward moonlight, with lights (torches, lanterns, fireflies)
left bright.
"""
import pathlib, random, sys
from PIL import Image

W, H = 480, 270
GRID_LEFT, GRID_RIGHT, GRID_TOP, GRID_BOTTOM = 40, 440, 38, 230   # matches CombatLayout in the game
K = (27, 27, 36)                                                    # outline shared with the sprites
ROOT = pathlib.Path(__file__).resolve().parents[3]
OUT = ROOT / 'assets' / 'fight' / 'backgrounds'


def hexc(c):
    return tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


# Ground colours per mood: base, dark specks, light specks, accent (flowers, leaves, cracks).
GROUND = {
    'day':    dict(base='#2f4a2c', dark='#263d24', light='#3b5a35', accent='#c9b458'),
    'dusk':   dict(base='#4a3a30', dark='#3c2f27', light='#5a4838', accent='#a8674a'),
    'night':  dict(base='#243528', dark='#1d2b21', light='#2c4130', accent='#6c7fa8'),
    'forest': dict(base='#22381f', dark='#1a2c18', light='#2c4627', accent='#7a5a2b'),
    'crypt':  dict(base='#34303c', dark='#28252f', light='#423d4c', accent='#4a4458'),
}


class Canvas:
    """A 480x270 RGB picture with a few pixel-art drawing helpers."""

    def __init__(self, seed):
        self.img = Image.new('RGB', (W, H))
        self.rand = random.Random(seed)
        # Lights are drawn last, after any night darkening, so torches and lanterns glow at night too.
        self.lights = []

    def add_light(self, draw_light, *args):
        self.lights.append((draw_light, args))

    def draw_lights(self):
        for draw_light, args in self.lights:
            draw_light(self, *args)

    def px(self, x, y, c):
        if 0 <= x < W and 0 <= y < H:
            self.img.putpixel((int(x), int(y)), c)

    def rect(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.px(xx, yy, c)

    def disc(self, cx, cy, r, c):
        for y in range(-r, r + 1):
            for x in range(-r, r + 1):
                if x * x + y * y <= r * r + r * 0.6:
                    self.px(cx + x, cy + y, c)

    def outlined_disc(self, cx, cy, r, fill):
        self.disc(cx, cy, r + 1, K)
        self.disc(cx, cy, r, fill)

    def glow(self, cx, cy, r, c, t=0.35):
        """Blend a disc toward colour c: soft light around a torch or lantern."""
        for y in range(-r, r + 1):
            for x in range(-r, r + 1):
                d = (x * x + y * y) ** 0.5
                if d <= r and 0 <= cx + x < W and 0 <= cy + y < H:
                    old = self.img.getpixel((cx + x, cy + y))
                    self.px(cx + x, cy + y, mix(old, c, t * (1 - d / r)))

    def in_margin(self, x):
        return x < GRID_LEFT - 2 or x >= GRID_RIGHT + 2


# ---------- ground textures ----------

def speckle(cv, g, density=0.12):
    """Base colour with scattered darker and lighter pixels, two pixels tall like blades of grass."""
    base, dark, light = hexc(g['base']), hexc(g['dark']), hexc(g['light'])
    cv.rect(0, 0, W, H, base)
    for _ in range(int(W * H * density)):
        x, y = cv.rand.randrange(W), cv.rand.randrange(H)
        c = dark if cv.rand.random() < 0.55 else light
        cv.px(x, y, c); cv.px(x, y - 1, c)


def patches(cv, g, count, r_min, r_max):
    """Large soft patches of the dark colour, so the ground isn't flat."""
    dark = hexc(g['dark'])
    for _ in range(count):
        cx, cy, r = cv.rand.randrange(W), cv.rand.randrange(H), cv.rand.randrange(r_min, r_max)
        for y in range(-r, r + 1):
            for x in range(-r, r + 1):
                if x * x + y * y <= r * r and (x + y) % 2 == 0:
                    cv.px(cx + x, cy + y, dark)


def flowers(cv, g, count, margin_only=False):
    accent = hexc(g['accent'])
    for _ in range(count):
        x, y = cv.rand.randrange(W), cv.rand.randrange(H)
        if margin_only and not cv.in_margin(x):
            continue
        cv.px(x, y, accent)


def flagstones(cv, g):
    """Square-ish stone slabs with dark joints and a light top edge, for the crypt floor."""
    base, dark, light = hexc(g['base']), hexc(g['dark']), hexc(g['light'])
    cv.rect(0, 0, W, H, base)
    for row, y in enumerate(range(0, H, 16)):
        offset = 0 if row % 2 == 0 else 10
        for x in range(-offset, W, 20):
            shade = mix(base, light if cv.rand.random() < 0.5 else dark, cv.rand.random() * 0.5)
            cv.rect(x + 1, y + 1, 19, 15, shade)
            cv.rect(x, y, 20, 1, dark); cv.rect(x, y, 1, 16, dark)
            cv.rect(x + 1, y + 1, 18, 1, mix(shade, light, 0.5))
            if cv.rand.random() < 0.25:                                    # a crack
                cx, cy = x + cv.rand.randrange(4, 16), y + cv.rand.randrange(4, 12)
                for i in range(cv.rand.randrange(3, 7)):
                    cv.px(cx + i, cy + (i // 2) * (1 if cv.rand.random() < .5 else -1), dark)


# ---------- scenery for the margins ----------

def tree_canopy(cv, cx, cy, r, leaf, trunk='#4e331f'):
    """A tree seen from above: round outlined canopy with a lighter top-left side and a shadow."""
    cv.disc(cx + 3, cy + 3, r, mix(cv.img.getpixel((min(W - 1, max(0, cx)), min(H - 1, max(0, cy)))), K, 0.5))
    cv.outlined_disc(cx, cy, r, leaf)
    cv.disc(cx - r // 3, cy - r // 3, max(1, r // 2), mix(leaf, (255, 255, 255), 0.15))
    for _ in range(r * 2):
        a, b = cv.rand.randrange(-r + 1, r), cv.rand.randrange(-r + 1, r)
        if a * a + b * b < (r - 1) ** 2:
            cv.px(cx + a, cy + b, mix(leaf, K, 0.3))


def rock(cv, cx, cy, r, stone='#6a6f7e'):
    s = hexc(stone)
    cv.disc(cx + 2, cy + 2, r, mix(cv.img.getpixel((min(W - 1, cx), min(H - 1, cy))), K, 0.5))
    cv.outlined_disc(cx, cy, r, s)
    cv.disc(cx - 1, cy - 1, max(1, r - 2), mix(s, (255, 255, 255), 0.2))


def gravestone(cv, x, y, stone='#7a8090'):
    s = hexc(stone)
    cv.rect(x + 2, y + 11, 9, 2, mix(cv.img.getpixel((x, y)), K, 0.5))   # shadow
    cv.rect(x, y, 9, 12, K)
    cv.rect(x + 1, y + 1, 7, 10, s)
    cv.rect(x + 1, y + 1, 7, 1, mix(s, (255, 255, 255), 0.25))
    cv.rect(x + 3, y + 3, 3, 1, mix(s, K, 0.4)); cv.rect(x + 4, y + 2, 1, 4, mix(s, K, 0.4))


def pillar(cv, x, y, h):
    s = hexc('#5a5568')
    cv.rect(x + 3, y + 3, 14, h, mix(cv.img.getpixel((x, y)), K, 0.55))  # shadow
    cv.rect(x, y, 14, h, K)
    cv.rect(x + 1, y + 1, 12, h - 2, s)
    cv.rect(x + 1, y + 1, 4, h - 2, mix(s, (255, 255, 255), 0.18))
    for yy in range(y + 6, y + h - 2, 8):
        cv.rect(x + 1, yy, 12, 1, mix(s, K, 0.4))


def torch(cv, x, y):
    """A wall torch: glow, a stick and a flame. The flame colours are lights, kept bright at night."""
    cv.glow(x + 1, y, 16, hexc('#ff9a3c'), 0.45)
    cv.rect(x, y + 1, 3, 6, K); cv.rect(x + 1, y + 2, 1, 4, hexc('#8a5a2b'))
    cv.rect(x, y - 3, 3, 4, hexc('#ff9a3c')); cv.px(x + 1, y - 3, hexc('#ffd36b')); cv.px(x + 1, y - 2, hexc('#fff4b4'))


def lantern(cv, x, y):
    cv.glow(x + 1, y + 2, 12, hexc('#ffd36b'), 0.4)
    cv.rect(x, y, 4, 5, K); cv.rect(x + 1, y + 1, 2, 3, hexc('#fff4b4'))


def fireflies(cv, count):
    for _ in range(count):
        x, y = cv.rand.randrange(W), cv.rand.randrange(GRID_TOP, GRID_BOTTOM)
        if cv.in_margin(x):
            cv.px(x, y, hexc('#e8f6a0'))


def margin_spots(cv, count, step=22):
    """Spots spread down both margins: (x, y) inside the 40 pixel strips beside the grid."""
    spots = []
    for side in (0, 1):
        for i in range(count):
            y = GRID_TOP + 6 + i * step + cv.rand.randrange(-4, 5)
            x = cv.rand.randrange(6, 30) if side == 0 else cv.rand.randrange(GRID_RIGHT + 8, W - 8)
            spots.append((x, y))
    return spots


# ---------- one function per mood ----------

def day(cv, g):
    speckle(cv, g); patches(cv, g, 30, 6, 18); flowers(cv, g, 160)
    for i, (x, y) in enumerate(margin_spots(cv, 9)):
        if i % 3 == 0: rock(cv, x, y, 4)
        else: tree_canopy(cv, x, y, 9 + i % 3, hexc('#3f6b52'))


def dusk(cv, g):
    speckle(cv, g, 0.1); patches(cv, g, 25, 8, 20); flowers(cv, g, 60)
    for i, (x, y) in enumerate(margin_spots(cv, 8, step=24)):
        if i % 2 == 0: rock(cv, x, y, 3 + i % 3, '#7a6a60')
        else: tree_canopy(cv, x, y, 7, hexc('#6a5a3a'))


def night(cv, g):
    speckle(cv, g); patches(cv, g, 30, 6, 18); flowers(cv, g, 40)
    for i, (x, y) in enumerate(margin_spots(cv, 7, step=27)):
        if i % 3 == 1: cv.add_light(lantern, x, y)
        elif i % 3 == 2: rock(cv, x, y, 4, '#4a5260')
        else: gravestone(cv, x - 4, y - 6, '#5a6070')


def forest(cv, g):
    speckle(cv, g, 0.16); patches(cv, g, 40, 8, 22); flowers(cv, g, 220)
    for i, (x, y) in enumerate(margin_spots(cv, 11, step=18)):
        tree_canopy(cv, x, y, 10 + i % 4, hexc('#24503a') if i % 2 else hexc('#2e5a3a'))


def crypt(cv, g):
    flagstones(cv, g)
    for side_x in (12, GRID_RIGHT + 14):
        for i, y in enumerate(range(GRID_TOP + 4, GRID_BOTTOM - 24, 48)):
            pillar(cv, side_x, y, 26)
            cv.add_light(torch, side_x + 5, y + 36)


MOODS = {'day': day, 'dusk': dusk, 'night': night, 'forest': forest, 'crypt': crypt}


# ---------- day and night ----------

def daylight(cv, mood):
    """A day crypt gets pale light falling through cracks in the ceiling; other moods are already lit."""
    if mood == 'crypt':
        for cx in (120, 260, 380):
            cv.glow(cx, 140, 40, hexc('#b8c0d8'), 0.18)


def moonlight(cv):
    """Darken and cool everything; lights are drawn afterwards, so they stay bright."""
    px = cv.img.load()
    for y in range(H):
        for x in range(W):
            r, g, b = px[x, y]
            px[x, y] = (round(r * .55), round(g * .6), round(min(255, b * .72 + 10)))


def draw(mood, time):
    cv = Canvas(seed=sum(map(ord, mood)))   # fixed seed: the same picture every run
    MOODS[mood](cv, GROUND[mood])
    if time == 'night':
        moonlight(cv)
        if mood in ('forest', 'day'):
            cv.add_light(fireflies, 24)
    else:
        daylight(cv, mood)
    cv.draw_lights()
    return cv.img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    pictures = []
    for mood in MOODS:
        for time in ('day', 'night'):
            img = draw(mood, time)
            img.save(OUT / f'{mood}_{time}.png')
            pictures.append(img)
    if '--preview' in sys.argv:
        sheet = Image.new('RGB', (W * 2, H * 5))
        for i, img in enumerate(pictures):
            sheet.paste(img, ((i % 2) * W, (i // 2) * H))
        sheet.save('/tmp/fight_backgrounds_preview.png')
    print('wrote', len(pictures), 'fight backgrounds to', OUT)


if __name__ == '__main__':
    main()
