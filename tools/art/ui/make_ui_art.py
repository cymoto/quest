"""Draws the game's small interface images into assets/ui/.

These replace shapes the game used to draw in code (bars, panels, rings, icons), so the look of each one is a
picture you can open and edit. Most are white so the game can tint them to any colour (Godot's Modulate or a
progress bar's tint); the boxes have their colours baked in.

The colours copy the palette in scripts/UI/Ui.cs; if you change one there, change it here and run again:
    python3 tools/art/ui/make_ui_art.py
"""
import math
import os

from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), '..', '..', '..', 'assets', 'ui')

# The palette from Ui.cs, as 0-255 RGB.
BACKGROUND = (5, 9, 10)
PANEL = (10, 19, 20)
PANEL_LIGHT = (18, 33, 34)
ACCENT = (41, 209, 189)
ACCENT_DIM = (23, 102, 97)
ACCENT_BRIGHT = (153, 255, 240)
BAD = (242, 89, 89)
GOLD = (255, 209, 77)
WHITE = (255, 255, 255)
CLEAR = (0, 0, 0, 0)


def rgba(colour, alpha=1.0):
    return colour[:3] + (round(alpha * 255),)


def save(image, name):
    image.save(os.path.join(OUT, name + '.png'))


# ---- boxes: a 1-pixel border round a fill, stretched to any size as a nine-patch (3 by 3 pixels) ----

def box(fill, border):
    image = Image.new('RGBA', (3, 3), border)
    image.putpixel((1, 1), fill)
    return image


BOXES = {
    # HUD panels: dim teal, lit teal (ready or highlighted), red (downed) and bright (the run map's face).
    'box_panel': (rgba(PANEL, 0.92), rgba(ACCENT_DIM)),
    'box_panel_lit': (rgba(PANEL, 0.92), rgba(ACCENT)),
    'box_panel_bad': (rgba(PANEL, 0.92), rgba(BAD)),
    'box_panel_bright': (rgba(PANEL, 0.92), rgba(ACCENT_BRIGHT)),
}


# ---- bars: a black frame and a white fill the game tints (HP green, shield blue, faith gold...) ----

def bar_back():
    """Black outline round a see-through black middle; stretched as a nine-patch."""
    image = Image.new('RGBA', (3, 3), (0, 0, 0, 230))
    image.putpixel((1, 1), (0, 0, 0, 191))
    return image


def bar_fill():
    """White middle inside a clear 1-pixel edge, so the fill sits inside the outline."""
    image = Image.new('RGBA', (3, 3), CLEAR)
    image.putpixel((1, 1), rgba(WHITE))
    return image


def pip_frame():
    """The ready pip's 1-pixel border (7 by 7), drawn over its fill."""
    image = Image.new('RGBA', (7, 7), rgba(WHITE))
    for x in range(1, 6):
        for y in range(1, 6):
            image.putpixel((x, y), CLEAR)
    return image


def solid(width, height, colour):
    return Image.new('RGBA', (width, height), colour)


# ---- round things, drawn by testing each pixel's distance from the centre ----

def disc(size, radius, colour, inner=0.0, centre=None):
    """A filled disc, or a ring when inner > 0. Pixel centres within the radius are painted."""
    image = Image.new('RGBA', (size, size), CLEAR)
    cx, cy = centre or ((size - 1) / 2, (size - 1) / 2)
    for y in range(size):
        for x in range(size):
            d = math.hypot(x - cx, y - cy)
            if inner <= d <= radius:
                image.putpixel((x, y), colour)
    return image


def prompt_arrows():
    """Four 7 by 7 white arrows side by side: up, down, left, right (the parry and heal prompts)."""
    rows = ['...x...',
            '...xx..',
            '.xxxxx.',
            '.xxxxxx',
            '.xxxxx.',
            '...xx..',
            '...x...']
    right = [(x, y) for y, row in enumerate(rows) for x, cell in enumerate(row) if cell == 'x']
    turns = {
        'up': lambda x, y: (y, 6 - x),
        'down': lambda x, y: (6 - y, x),
        'left': lambda x, y: (6 - x, y),
        'right': lambda x, y: (x, y),
    }
    image = Image.new('RGBA', (28, 7), CLEAR)
    for frame, turn in enumerate(turns.values()):
        for x, y in right:
            tx, ty = turn(x, y)
            image.putpixel((frame * 7 + tx, ty), rgba(WHITE))
    return image


def timer_ring():
    """The prompt's circle timer: a dark disc under, a 2-pixel white ring that empties clockwise."""
    return disc(11, 5.2, (0, 0, 0, 191)), disc(11, 4.6, rgba(WHITE), inner=2.8)


def shield_arc():
    """The pale blue half ring in front of a shielded hero (facing right), centre on the left edge."""
    image = Image.new('RGBA', (16, 31), CLEAR)
    for y in range(31):
        for x in range(16):
            d = math.hypot(x, y - 15)
            if 12.5 <= d <= 15.5:
                image.putpixel((x, y), (140, 204, 255, 90))
    return image


def frost_ring():
    """A flat pale blue ellipse round a slowed hero's feet."""
    image = Image.new('RGBA', (27, 11), CLEAR)
    for y in range(11):
        for x in range(27):
            d = math.hypot((x - 13) / 13, (y - 5) / 4.6)
            if 0.82 <= d <= 1.0:
                image.putpixel((x, y), (179, 230, 255, 204))
    return image


def muzzle_flash():
    """The cannon's flash: a white core in a yellow halo."""
    image = disc(11, 5.2, (255, 224, 138, 204))
    core = disc(11, 2.6, rgba(WHITE))
    image.alpha_composite(core)
    return image


def soft_glow():
    """A 64 by 64 golden glow, bright in the middle and fading to nothing at the edge (the Cleric's charge)."""
    image = Image.new('RGBA', (64, 64), CLEAR)
    for y in range(64):
        for x in range(64):
            t = math.hypot(x - 31.5, y - 31.5) / 32
            if t >= 1:
                continue
            alpha = 0.9 - (0.9 - 0.35) * t * 2 if t < 0.5 else 0.35 * (1 - t) * 2
            image.putpixel((x, y), (255, 240, 161, round(alpha * 255)))
    return image


def crown():
    """The little gold crown over the host's hero on the story screen (9 by 6)."""
    rows = ['x...x...x',
            'xx.xxx.xx',
            'xxxxxxxxx',
            'xxxxxxxxx',
            'x.x.x.x.x',
            'xxxxxxxxx']
    return from_rows(rows, {'x': rgba(GOLD)})


# ---- the run map's 7 by 7 icons; white ones are tinted by the game ----

def from_rows(rows, colours):
    image = Image.new('RGBA', (len(rows[0]), len(rows)), CLEAR)
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c in colours:
                image.putpixel((x, y), colours[c])
    return image


MAP_ICONS = {
    'map_sun': (['.......', '..xxx..', '.xxxxx.', '.xxxxx.', '.xxxxx.', '..xxx..', '.......'], (247, 214, 89, 255)),
    'map_moon': (['..xxx..', '.xx....', 'xx.....', 'xx.....', 'xx.....', '.xx..x.', '..xxx..'], (217, 224, 250, 255)),
    'map_unknown': (['.......', '..xxx..', '.x...x.', '.x...x.', '.x...x.', '..xxx..', '.......'], rgba(WHITE)),
    'map_swords': (['x.....x', '.x...x.', '..x.x..', '...x...', '..x.x..', 'xxx.xxx', 'xx...xx'], rgba(WHITE)),
    'map_skull': (['.xxxxx.', 'xxxxxxx', 'x..x..x', 'xxxxxxx', '.xxxxx.', '.x.x.x.', '.......'], rgba(WHITE)),
    'map_shop': (['..x.x..', '...x...', '.xxxxx.', 'xxxxxxx', 'xxx.xxx', 'xxxxxxx', '.xxxxx.'], (247, 214, 89, 255)),
}


# ---- the fight's grid, drawn over the ground picture ----

def grid_tile():
    """Two by two squares (40 by 32 each): a light shade, a darker checker square, a teal line on the left and top
    edges. Repeated across the grid; the grid's right and bottom edges get their line from one more repeat."""
    image = Image.new('RGBA', (80, 64), CLEAR)
    for sy in range(2):
        for sx in range(2):
            square = Image.new('RGBA', (40, 32), (0, 0, 0, 46))
            if (sx + sy) % 2 == 1:
                square.alpha_composite(Image.new('RGBA', (40, 32), (0, 0, 0, 31)))
            line = Image.new('RGBA', (40, 32), CLEAR)
            for x in range(40):
                line.putpixel((x, 0), rgba(ACCENT_DIM, 0.4))
            for y in range(32):
                line.putpixel((0, y), rgba(ACCENT_DIM, 0.4))
            square.alpha_composite(line)
            image.paste(square, (sx * 40, sy * 32))
    return image


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, (fill, border) in BOXES.items():
        save(box(fill, border), name)
    save(bar_back(), 'bar_back')
    save(bar_fill(), 'bar_fill')
    save(solid(7, 7, rgba(BACKGROUND)), 'pip_back')
    save(solid(7, 7, rgba(WHITE)), 'pip_fill')
    save(pip_frame(), 'pip_frame')
    under, ring = timer_ring()
    save(under, 'timer_back')
    save(ring, 'timer_ring')
    save(prompt_arrows(), 'prompt_arrows')
    save(shield_arc(), 'shield_arc')
    save(frost_ring(), 'frost_ring')
    save(muzzle_flash(), 'muzzle_flash')
    save(soft_glow(), 'soft_glow')
    save(disc(7, 3.2, rgba(WHITE)), 'dot')
    save(disc(73, 36, rgba(WHITE), inner=35), 'pulse_ring')
    save(disc(11, 5.2, rgba(WHITE)), 'bubble')
    save(crown(), 'crown')
    for name, (rows, colour) in MAP_ICONS.items():
        save(from_rows(rows, {'x': colour}), name)
    save(grid_tile(), 'grid_tile')
    save(solid(40, 32, (153, 26, 26, 51)), 'spawn_column')


if __name__ == '__main__':
    main()
