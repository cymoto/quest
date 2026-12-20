# Draws the art for the shop weapons (PLAN.md 8.1):
#   heroes/paladin_hammer_sheet  the Paladin with the war hammer instead of his lance and shield
#   heroes/pirate_grapeshot_sheet  the Pirate with the short, flared grape shot cannon
#   effects/hammer_impact  dust and cracks where the hammer lands (4 frames, one grid square)
#   effects/grapeshot  the spray of shot over the 2 by 2 block in front of the Pirate (4 frames)
# Same style as the other sheets: 40x30 hero frames facing right, feet at (20, 29), 1x and 3x PNGs plus JSON.
# Usage (from the repo root): python3 tools/art/shop_weapons/make_shop_weapons.py
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..'))
from PIL import Image
from pixel import blank, rect, thick_line, polygon, part, paint, ellipse, OUTLINE, save_sheet

ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
HEROES = os.path.join(ROOT, 'assets', 'sprites', 'heroes')
EFFECTS = os.path.join(ROOT, 'assets', 'sprites', 'effects')
FW, FH = 40, 30


def hexc(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


PAL = {k: hexc(v) for k, v in json.load(open(os.path.join(HEROES, 'paladin_sheet.json')))['palette'].items()}
K, L, S, D, M, W = PAL['K'], PAL['L'], PAL['S'], PAL['D'], PAL['M'], PAL['W']
B, G, b, H, R = PAL['B'], PAL['G'], PAL['b'], PAL['H'], PAL['R']
STEEL, STEEL_D, STEEL_L = (138, 147, 166, 255), (86, 94, 112, 255), (200, 208, 222, 255)
WOOD, WOOD_D = (138, 90, 43, 255), (98, 62, 30, 255)


def frame_of(sheet, index):
    return sheet.crop((index * FW, 0, index * FW + FW, FH))


def from_rows(rows, x0, y0):
    """Pixels from character rows (paladin palette letters, '.' is empty) placed with their top-left at (x0, y0)."""
    img = blank(FW, FH)
    for y, row in enumerate(rows):
        for x, c in enumerate(row):
            if c != '.': img.putpixel((x0 + x, y0 + y), PAL[c])
    return img


# ---- the Paladin with the war hammer ----

# His torso without the shield, under the original helmet (rows 17-28, starting at column 13). Two leg poses.
TORSO = ['KGKKKKKKGK',
         'KSSBBBBSSK',
         'KSKBBWBBKK',
         'KSKBWWWBK.',
         'KDKBBWBBK.',
         '.KKBBWBBK.',
         '.KGGGGGGK.',
         '.KbBBBBbK.']
LEGS_STAND = ['.KSDKKSDK.',
              '.KSDKKSDK.',
              'KDDDKKDDDK',
              'KKKKKKKKKK']
LEGS_STEP = ['KSDK.KSDK.',
             'KSDK..KSDK',
             'DDDK..KDDK',
             'KKKK..KKKK']


def helmet():
    """The original helmet and plume (frame 0, rows 0-16, right of the lance)."""
    original = Image.open(os.path.join(HEROES, 'paladin_sheet_1x.png')).convert('RGBA')
    head = frame_of(original, 0).crop((13, 0, FW, 17))
    out = blank(FW, FH)
    out.alpha_composite(head, (13, 0))
    return out


def body(step=False):
    img = helmet()
    img.alpha_composite(from_rows(TORSO, 13, 17))
    img.alpha_composite(from_rows(LEGS_STEP if step else LEGS_STAND, 13, 25))
    return img


def arm(img, shoulder, hand):
    """An armoured arm from shoulder to hand, with a gauntlet."""
    part(img, thick_line(shoulder, hand, 0.7), S)
    part(img, ellipse(hand[0], hand[1], 1.2, 1.2), D)


def haft(img, a, b_):
    part(img, thick_line(a, b_, 0.5), WOOD)


def head(img, x0, y0, x1, y1, band_vertical=True):
    """The hammer's steel head: a block with a lit edge, a dark edge and a red band round the middle."""
    part(img, rect(x0, y0, x1, y1), STEEL)
    paint(img, rect(x0, y0, x1, y0), STEEL_L)
    paint(img, rect(x0, y1, x1, y1), STEEL_D)
    if band_vertical: paint(img, rect((x0 + x1) // 2, y0, (x0 + x1) // 2, y1), B)
    else: paint(img, rect(x0, (y0 + y1) // 2, x1, (y0 + y1) // 2), B)


def hammer_frame(pose, step=False):
    img = blank(FW, FH)
    # Behind him first (the raised hammer), then his body, then whatever is in front.
    if pose == 'windup':
        # Arms up behind his helmet: only the gauntlets and the haft show above it.
        head(img, 3, 1, 9, 5, band_vertical=True)
        haft(img, (9, 4), (19, 6))
        arm(img, (15, 18), (17, 7))
        arm(img, (20, 18), (20, 6))
    img.alpha_composite(body(step))
    if pose in ('idle', 'walk'):
        haft(img, (19, 19), (29, 25))
        head(img, 27, 23, 33, 28)
        arm(img, (15, 18), (21, 20))
        arm(img, (19, 18), (24, 22))
    elif pose == 'windup':
        part(img, ellipse(17, 7, 1.2, 1.2), D)
        part(img, ellipse(20, 6, 1.2, 1.2), D)
    elif pose == 'smash':
        haft(img, (23, 17), (31, 24))
        head(img, 29, 21, 35, 27)
        arm(img, (15, 18), (23, 17))
        arm(img, (19, 18), (26, 19))
    elif pose == 'block':
        haft(img, (14, 19), (28, 19))
        head(img, 27, 15, 31, 23, band_vertical=False)
        arm(img, (15, 18), (17, 20))
        arm(img, (19, 18), (24, 20))
    elif pose == 'holy':
        haft(img, (18, 19), (31, 19))
        head(img, 31, 16, 35, 22, band_vertical=False)
        arm(img, (15, 18), (21, 20))
        arm(img, (19, 18), (25, 20))
    return img


def paladin_hammer():
    poses = ['idle', 'walk', 'windup', 'smash', 'block', 'holy']
    frames = [hammer_frame(p, step=(p == 'walk')) for p in poses]
    meta = {
        'facing': 'right', 'kind': 'heroe',
        'frames': [{'index': i, 'name': n} for i, n in enumerate(['idle', 'walk_step', 'hammer_raised', 'hammer_down', 'block', 'hammer_forward'])],
        'animations': {
            'idle': {'frames': [0], 'loop': True},
            'walk': {'frames': [1, 0], 'ms_per_frame': 150, 'loop': False, 'note': 'one step per grid move'},
            'attack': {'frames': [2, 2, 3, 3, 0], 'ms_per_frame': [200, 200, 120, 280, 100], 'loop': False,
                       'note': 'overhead swing: the hammer lands 0.4 s in (paladin.hammer.hitDelay)'},
            'shield': {'frames': [4], 'loop': False, 'note': 'holy wave and a successful parry: the haft held across'},
            'holy': {'frames': [5, 0], 'ms_per_frame': [300, 80], 'loop': False, 'note': 'holy lance from the hammer head'},
        },
        'feet_anchor': {'x': 20, 'y': 29, 'note': 'bottom-centre of the frame, at the feet line'},
        'anchors': {
            'lance_tip': {'frame': 'hammer_forward', 'x': 36, 'y': 19, 'note': 'where the holy lance beam starts'},
            'prompt': {'frame': 'idle', 'x': 20, 'y': 4, 'note': 'centre of the arrow prompt above his head'},
        },
        'notes': 'The Paladin with the shop war hammer (no lance, no shield). Drawn by tools/art/shop_weapons/make_shop_weapons.py.',
        'palette': json.load(open(os.path.join(HEROES, 'paladin_sheet.json')))['palette'],
    }
    save_sheet(frames, HEROES, 'paladin_hammer_sheet', FW, FH, meta)


# ---- the Pirate with the grape shot cannon ----

PIRATE = json.load(open(os.path.join(HEROES, 'pirate_sheet.json')))
P_BARREL, P_BARREL_D = hexc(PIRATE['palette']['C']), hexc(PIRATE['palette']['c'])
P_BARREL_L, P_GOLD = hexc(PIRATE['palette']['D']), hexc(PIRATE['palette']['G'])
BARREL_COLOURS = {P_BARREL, P_BARREL_D, P_BARREL_L, P_GOLD}


def cut_barrel(frame, keep_to):
    """Removes the long barrel's pixels right of column keep_to (and their outline), leaving his arms and body."""
    f = frame.copy(); px = f.load()
    for y in range(18, FH):
        for x in range(keep_to + 1, FW):
            if px[x, y][3] and (px[x, y] in BARREL_COLOURS or px[x, y] == OUTLINE): px[x, y] = (0, 0, 0, 0)
    return f


def bell(img, x0, y_mid, firing):
    """A short barrel that opens into a wide bell mouth, the grape shot cannon's look."""
    part(img, rect(x0, y_mid - 2, x0 + 4, y_mid + 2), P_BARREL)
    part(img, polygon([(x0 + 4, y_mid - 2), (x0 + 9, y_mid - 5), (x0 + 9, y_mid + 6), (x0 + 4, y_mid + 3)]), P_BARREL)
    paint(img, rect(x0, y_mid - 2, x0 + 4, y_mid - 2), P_BARREL_L)
    paint(img, rect(x0 + 2, y_mid - 2, x0 + 2, y_mid + 2), P_GOLD)
    paint(img, rect(x0 + 8, y_mid - 4, x0 + 8, y_mid + 5), P_GOLD)
    paint(img, rect(x0 + 9, y_mid - 3, x0 + 9, y_mid + 4), P_BARREL_D if not firing else (255, 214, 120, 255))


def pirate_grapeshot():
    sheet = Image.open(os.path.join(HEROES, 'pirate_sheet_1x.png')).convert('RGBA')
    frames = []
    for index, firing in ((0, False), (1, True)):
        # The fire pose recoils the cannon back one pixel, like the original sheet.
        mouth = 21 if not firing else 20
        f = cut_barrel(frame_of(sheet, index), keep_to=mouth)
        bell(f, mouth, 22, firing)
        frames.append(f)
    meta = {k: PIRATE[k] for k in ('facing', 'kind', 'frames', 'animations', 'feet_anchor', 'palette') if k in PIRATE}
    meta['anchors'] = {'muzzle': {'frame': 'fire', 'x': 30, 'y': 22.5, 'note': 'bell mouth in the fire pose; the spray starts here'}}
    meta['notes'] = 'The Pirate with the shop grape shot cannon: short barrel, wide bell mouth. Drawn by tools/art/shop_weapons/make_shop_weapons.py.'
    save_sheet(frames, HEROES, 'pirate_grapeshot_sheet', FW, FH, meta)


# ---- effects ----

DUST, DUST_D = (214, 196, 160, 255), (160, 138, 104, 255)
SPARK, SPARK_D = (255, 226, 140, 255), (230, 150, 60, 255)


def hammer_impact():
    """One grid square (40x32): a bright flash where the hammer hits, dust clouds rolling out along the ground,
    cracks, then the dust thinning out."""
    w, h = 40, 32
    ground = 29
    frames = []
    for i in range(4):
        img = blank(w, h)
        if i >= 1:  # cracks in the ground stay once made
            paint(img, thick_line((20, ground), (12, ground + 1), 0.3), OUTLINE)
            paint(img, thick_line((20, ground), (29, ground + 2), 0.3), OUTLINE)
        for side in (-1, 1):
            cx = 20 + side * (4 + i * 4)
            r = (2.5, 4.5, 5, 3.5)[i]
            colour = DUST if i < 3 else DUST_D
            part(img, ellipse(cx, ground - r * 0.7, r, r * 0.7), colour, outline=False)
            if i in (1, 2): paint(img, ellipse(cx - side, ground - r, r * 0.5, r * 0.4), (236, 224, 196, 255))
        if i < 2:
            part(img, ellipse(20, ground - 5, 6 - i * 2, 4 - i), SPARK, outline=False)
            paint(img, ellipse(20, ground - 5, 2.5 - i, 1.5), (255, 255, 230, 255))
        frames.append(img)
    save_sheet(frames, EFFECTS, 'hammer_impact', w, h)


def grapeshot():
    """The spray over the 2 by 2 block ahead of the Pirate: 80 wide (two squares) by 64 tall (two rows), facing right.
    It starts at its left edge at muzzle height in the first row (y 13) and fans out right and down over both rows."""
    w, h = 80, 64
    import random
    rng = random.Random(7)
    pellets = [(rng.uniform(0.05, 1), rng.uniform(-0.3, 1.0)) for _ in range(44)]
    frames = []
    for i in range(4):
        img = blank(w, h)
        reach = (i + 1) / 4
        if i < 2:  # a cone of smoke and flame from the bell mouth
            part(img, polygon([(0, 10), (14 + i * 8, 4), (14 + i * 8, 26 + i * 6), (0, 17)]), (255, 214, 120, 120), outline=False)
        for t, spread in pellets:
            if i == 3 and t < 0.55: continue
            d = t * reach
            x = 1 + d * 76
            y = 13 + spread * d * 50
            paint(img, ellipse(x, y, 1.1, 1.1), SPARK if (t * 7) % 1 > 0.4 else SPARK_D)
            if i < 3: paint(img, {(int(x) - k, int(y)) for k in (1, 2, 3)}, (255, 240, 200, 150))
        frames.append(img)
    save_sheet(frames, EFFECTS, 'grapeshot', w, h)


if __name__ == '__main__':
    paladin_hammer()
    pirate_grapeshot()
    hammer_impact()
    grapeshot()
