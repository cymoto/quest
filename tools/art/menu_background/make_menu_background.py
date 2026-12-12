"""Draws the main menu background: a medieval castle on a hill at dusk, in three layers.

Run:  python3 tools/art/menu_background/make_menu_background.py      (from the project folder)
Writes three 480x270 pictures to assets/menu/:
  castle_dusk_sky.png     the sky: dusk colours in bands, the setting sun and the first stars (no transparency)
  castle_dusk_clouds.png  clouds on a transparent picture; its left and right edges match, so the game can
                          slide it sideways forever with no seam
  castle_dusk_front.png   far hills, the castle on its hill, the road and the dark foreground, transparent above

The game stacks them sky, clouds, front, so the clouds drift behind the hills and the castle. The castle sits
on the right; the left side, under the title and the menu buttons, is kept plain and dark so text stays
readable. Lit windows use the warm lamp colour that the story scene shader makes flicker.
"""
import math, pathlib, random
from PIL import Image

W, H = 480, 270
K = (27, 27, 36)                       # outline colour shared with the sprites
ROOT = pathlib.Path(__file__).resolve().parents[3]
OUT = ROOT / 'assets' / 'menu'
HORIZON = 176                          # where the sun sets behind the far hills
SUN = (214, HORIZON - 2)

SKY_BANDS = [                          # (from y, colour): top of the sky down to the horizon
    (0, (36, 28, 58)), (26, (48, 33, 70)), (52, (66, 39, 80)), (78, (92, 46, 86)),
    (100, (124, 56, 86)), (120, (164, 72, 80)), (138, (200, 96, 74)), (154, (228, 130, 78)),
    (166, (244, 170, 92)),
]
WINDOW = (255, 214, 122)               # warm lamp light: the shader flickers this colour
WINDOW_DIM = (214, 150, 84)
STONE = (58, 44, 66)                   # castle walls, in shadow with the sun behind
STONE_DARK = (44, 33, 52)
STONE_RIM = (186, 104, 84)             # sunlight catching the walls' edges nearest the sun
ROOF = (40, 30, 52)
FLAG = (150, 46, 58)


def mix(a, b, t):
    return tuple(round(x + (y - x) * t) for x, y in zip(a, b))


class Layer:
    """One 480x270 RGBA picture with a few pixel-art drawing helpers."""

    def __init__(self, seed, fill=(0, 0, 0, 0)):
        self.img = Image.new('RGBA', (W, H), fill)
        self.rand = random.Random(seed)

    def px(self, x, y, c, wrap=False):
        x, y = int(x), int(y)
        if wrap:
            x %= W
        if 0 <= x < W and 0 <= y < H:
            self.img.putpixel((x, y), tuple(c[:3]) + (c[3] if len(c) > 3 else 255,))

    def get(self, x, y):
        return self.img.getpixel((int(x) % W, int(y)))

    def rect(self, x, y, w, h, c):
        for yy in range(y, y + h):
            for xx in range(x, x + w):
                self.px(xx, yy, c)

    def disc(self, cx, cy, r, c, wrap=False):
        for y in range(-r, r + 1):
            for x in range(-r, r + 1):
                if x * x + y * y <= r * r + r * 0.6:
                    self.px(cx + x, cy + y, c, wrap)

    def save(self, name):
        OUT.mkdir(parents=True, exist_ok=True)
        self.img.save(OUT / name)


# ---------------------------------------------------------------- sky

def sky_colour(y):
    colour = SKY_BANDS[0][1]
    for start, band in SKY_BANDS:
        if y >= start:
            colour = band
    return colour


def draw_sky():
    sky = Layer(1, (0, 0, 0, 255))
    for y in range(H):
        for x in range(W):
            colour = sky_colour(y)
            nxt = sky_colour(y + 3)
            # A checker of the next band's colour on the rows just above each edge: classic pixel-art dithering.
            if nxt != colour and (x + y) % 2 == 0:
                colour = nxt
            # Slightly darker toward the left edge, under the title and the menu.
            colour = mix(colour, (20, 16, 34), max(0.0, 0.35 - x / 480))
            sky.px(x, y, colour)
    draw_sun(sky)
    draw_stars(sky)
    return sky


def draw_sun(sky):
    cx, cy = SUN
    for r, t in ((34, 0.12), (24, 0.2), (16, 0.3)):            # soft glow rings around the sun
        for y in range(-r, r + 1):
            for x in range(-r, r + 1):
                if x * x + y * y <= r * r and 0 <= cy + y < H:
                    sky.px(cx + x, cy + y, mix(sky.get(cx + x, cy + y)[:3], (255, 214, 140), t))
    sky.disc(cx, cy, 11, (255, 222, 150))
    sky.disc(cx, cy, 9, (255, 236, 180))


def draw_stars(sky):
    star = (232, 226, 208)               # the shader's star colour: these twinkle
    for _ in range(46):
        x, y = sky.rand.randrange(W), sky.rand.randrange(70)
        if sky.rand.random() < 1 - y / 80:
            sky.px(x, y, star if sky.rand.random() < 0.5 else mix(star, sky_colour(y), 0.5))


# ---------------------------------------------------------------- clouds

def draw_clouds():
    clouds = Layer(2)
    for _ in range(10):
        x = clouds.rand.randrange(W)
        y = clouds.rand.randrange(36, 132)
        draw_cloud(clouds, x, y, clouds.rand.randrange(26, 64))
    return clouds


def draw_cloud(clouds, x, y, length):
    """A flat-bottomed dusk cloud made of overlapping round puffs: purple on top, lit pink-orange underneath
    by the low sun. Wraps at the picture's edges so the layer can repeat."""
    top = mix(sky_colour(y), (96, 62, 104), 0.6)
    under = mix(sky_colour(y), (238, 150, 116), 0.55)
    puffs = [(x + i, clouds.rand.randrange(2, 3 + max(1, round(7 * (1 - (2 * i / length) ** 2)))))
             for i in range(-length // 2, length // 2, 5)]
    for cx, r in puffs:
        for dy in range(-r, 1):                                  # only the upper half: a flat cloud bottom
            for dx in range(-r, r + 1):
                if dx * dx + dy * dy <= r * r + r * 0.6:
                    colour = under if dy >= -1 else top
                    clouds.px(cx + dx, y + dy, colour + (235,), wrap=True)


# ---------------------------------------------------------------- front: hills, castle, ground

def hill_line(rand, base, rise, roughness):
    heights, h = [], 0.0
    for x in range(W):
        h += rand.uniform(-roughness, roughness)
        h *= 0.96
        heights.append(base - rise * math.sin(x / W * math.pi * 1.3 + 0.4) + h)
    return heights


def fill_below(front, heights, colour, rim=None):
    for x, top in enumerate(heights):
        for y in range(int(top), H):
            front.px(x, y, rim if rim and y == int(top) else colour)


PLATEAU = (270, 448, HORIZON)          # the flat hilltop the castle stands on: from x, to x, at y


def castle_hill_top(x):
    """The hill the castle stands on: flat under the castle, sloping away gently on both sides."""
    left, right, top = PLATEAU
    distance = max(left - x, x - right, 0)
    return top + 40 * (1 - math.exp(-(distance / 70) ** 2))


def draw_front():
    front = Layer(3)
    fill_below(front, hill_line(front.rand, HORIZON + 6, 10, 0.6), (82, 48, 84), (120, 64, 90))
    fill_below(front, hill_line(front.rand, HORIZON + 18, 6, 0.8), (62, 38, 66))
    fill_below(front, [castle_hill_top(x) for x in range(W)], (46, 32, 52), (96, 56, 72))
    draw_castle(front)
    draw_road(front)
    draw_foreground(front)
    draw_birds(front)
    return front


def draw_castle(front):
    base = HORIZON + 1
    wall(front, 286, base - 34, 150, 34)                          # curtain wall
    tower(front, 280, base - 52, 16, 52, roof=True)              # left corner tower
    tower(front, 424, base - 48, 16, 48, roof=True)              # right corner tower
    keep(front, 334, base - 86, 52, 58)                          # the keep in the middle
    tower(front, 322, base - 104, 14, 76, roof=True)             # tall tower left of the keep
    tower(front, 386, base - 96, 14, 68, roof=True)              # tower right of the keep
    gate(front, 352, base - 22)


def battlements(front, x, y, w, colour):
    for i in range(0, w, 4):
        front.rect(x + i, y - 3, 2, 3, colour)


def wall(front, x, y, w, h):
    front.rect(x, y, w, h, STONE)
    battlements(front, x, y, w, STONE)
    for row in range(y + 4, y + h, 6):                         # a hint of stone courses
        for col in range(x + (row // 6 % 2) * 4, x + w, 9):
            front.px(col, row, STONE_DARK)
    for col in range(x + 10, x + w - 8, 22):
        lit_window(front, col, y + 10)


def tower(front, x, y, w, h, roof):
    front.rect(x, y, w, h, STONE)
    front.rect(x, y, 1, h, STONE_RIM)                          # sunlit left edge
    front.rect(x + w - 1, y, 1, h, STONE_DARK)
    for wy in range(y + 10, y + h - 12, 16):
        lit_window(front, x + w // 2 - 1, wy)
    if roof:
        cone(front, x - 2, y, w + 4)
    else:
        battlements(front, x, y, w, STONE)


def cone(front, x, y, w):
    """A pointed roof: rows narrowing to a tip, with a little flag at the top."""
    height = w + 6
    for row in range(height):
        half = (w / 2) * (1 - row / height)
        for xx in range(round(x + w / 2 - half), round(x + w / 2 + half)):
            front.px(xx, y - row, STONE_RIM if xx == round(x + w / 2 - half) else ROOF)
    tip_x, tip_y = round(x + w / 2), y - height
    front.rect(tip_x, tip_y - 6, 1, 6, K)
    front.rect(tip_x + 1, tip_y - 6, 4, 2, FLAG)
    front.px(tip_x + 5, tip_y - 5, FLAG)


def keep(front, x, y, w, h):
    front.rect(x, y, w, h, STONE)
    battlements(front, x, y, w, STONE)
    front.rect(x, y, 1, h, STONE_RIM)
    front.rect(x + w - 1, y, 1, h, STONE_DARK)
    for row, cols in ((y + 10, (x + 8, x + 22, x + 36)), (y + 26, (x + 12, x + 32))):
        for col in cols:
            lit_window(front, col, row, tall=True)
    banner(front, x + w // 2 - 3, y + 34)


def lit_window(front, x, y, tall=False):
    height = 5 if tall else 3
    front.rect(x - 1, y - 1, 4, height + 2, K)
    front.rect(x, y, 2, height, WINDOW)
    front.rect(x, y + height - 1, 2, 1, WINDOW_DIM)


def banner(front, x, y):
    front.rect(x, y, 7, 12, FLAG)
    front.rect(x + 2, y + 3, 3, 1, (226, 190, 96))              # a small gold cross
    front.rect(x + 3, y + 2, 1, 4, (226, 190, 96))
    front.px(x, y + 12, FLAG)
    front.px(x + 6, y + 12, FLAG)


def gate(front, x, y):
    front.rect(x, y, 16, 22, K)
    front.rect(x + 2, y + 2, 12, 20, (88, 52, 46))
    for bar in range(x + 4, x + 14, 3):                          # portcullis bars
        front.rect(bar, y + 2, 1, 14, K)
    front.rect(x + 2, y + 18, 12, 4, WINDOW_DIM)                # firelight under the gate


def draw_road(front):
    """A pale road winding down from the gate to the bottom left."""
    gate_x, gate_y = 360, int(castle_hill_top(360)) + 2
    for y in range(gate_y, H):
        t = (y - gate_y) / (H - gate_y)
        centre = gate_x - 150 * t + 18 * math.sin(t * 5)
        half = 3 + 14 * t
        for x in range(round(centre - half), round(centre + half)):
            edge = x in (round(centre - half), round(centre + half) - 1)
            front.px(x, y, (74, 52, 62) if edge else (104, 72, 76))


def draw_foreground(front):
    """Dark grass and a few trees along the bottom, so the menu's message line stays readable."""
    for x in range(W):
        top = 246 + 4 * math.sin(x / 37) + front.rand.choice((0, 0, 1))
        for y in range(int(top), H):
            front.px(x, y, (28, 22, 34))
        if front.rand.random() < 0.3:
            front.px(x, top - 1, (28, 22, 34))
    for x in (12, 150, 232, 458):
        tree(front, x, 250)


def tree(front, x, foot):
    """A dark pine: a short trunk under a stack of rows that narrow to a point."""
    front.rect(x, foot - 6, 2, 6, (24, 18, 28))
    for row in range(26):
        half = 1 + (row % 8) * 0.5 + (26 - row) * 0.18
        front.rect(round(x + 1 - half), foot - 6 - row, round(half * 2), 1, (24, 18, 28))


def draw_birds(front):
    for x, y in ((150, 92), (162, 86), (171, 95)):
        for dx, dy in ((-2, -1), (-1, 0), (0, 0), (1, 0), (2, -1)):
            front.px(x + dx, y + dy, (40, 26, 46))


def main():
    draw_sky().save('castle_dusk_sky.png')
    draw_clouds().save('castle_dusk_clouds.png')
    draw_front().save('castle_dusk_front.png')
    print('wrote', OUT)


if __name__ == '__main__':
    main()
