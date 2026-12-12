# Draws the two skeleton casters from the shared skeleton sheet: the ice wizard and the necromancer.
# Same layout as skeleton_sheet: 5 frames of 40x30 facing left (walk_1, walk_2, attack_windup, attack_strike, dead),
# feet anchor x 20, y 29.
# Usage: python3 tools/make_casters.py <skeleton_sheet_1x.png> <out dir>
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from pixel import blank, ellipse, rect, thick_line, polygon, part, paint, OUTLINE, save_sheet

BONE = (233, 227, 203, 255); BSH = (179, 168, 136, 255); EYE = (127, 227, 255, 255)
SWORD = {(138, 147, 166, 255), (86, 94, 112, 255), (138, 90, 43, 255)}
WOOD = (138, 90, 43, 255); WOODD = (98, 62, 30, 255)

ICE = dict(robe=(70, 120, 190, 255), robed=(46, 82, 140, 255), trim=(196, 236, 255, 255),
           gem=(140, 230, 255, 255), gemhot=(240, 252, 255, 255), eye=(160, 240, 255, 255))
NECRO = dict(robe=(74, 44, 96, 255), robed=(46, 26, 62, 255), trim=(120, 220, 110, 255),
             gem=(130, 240, 120, 255), gemhot=(220, 255, 200, 255), eye=(130, 255, 120, 255))

# Where the staff sits in each standing frame: (bottom, top) of the shaft.
STAFF = {0: ((13, 28), (13, 8)), 1: ((13, 28), (13, 9)), 2: ((12, 25), (14, 3)), 3: ((16, 24), (7, 9))}


def strip_sword(frame):
    """Remove the skeleton's sword and the outline that only belonged to it."""
    f = frame.copy(); px = f.load(); w, h = f.size
    for y in range(h):
        for x in range(w):
            if px[x, y] in SWORD: px[x, y] = (0, 0, 0, 0)
    for _ in range(2):
        lonely = [(x, y) for y in range(h) for x in range(w) if px[x, y] == OUTLINE and not any(
            0 <= x + dx < w and 0 <= y + dy < h and px[x + dx, y + dy][3] and px[x + dx, y + dy] != OUTLINE
            for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy)]
        for p in lonely: px[p] = (0, 0, 0, 0)
    return f


def recolor_eye(frame, color):
    px = frame.load()
    for y in range(frame.height):
        for x in range(frame.width):
            if px[x, y] == EYE: px[x, y] = color


def robe(img, pal, bob):
    """A long robe over the ribcage; the feet still show under the hem."""
    shape = polygon([(17, 18 + bob), (25, 18 + bob), (27, 27), (15, 27)])
    part(img, shape, pal['robe'])
    paint(img, {(x, y) for (x, y) in shape if x >= 23 + (y - 18) // 4}, pal['robed'])
    paint(img, rect(15, 26, 27, 26), pal['trim'])
    paint(img, rect(20, 19 + bob, 21, 25), pal['robed'])


def staff(img, pal, bottom, top, hot):
    part(img, thick_line(bottom, top, 0.6), WOOD)
    tx, ty = top
    gem = {(tx, ty - 2), (tx - 1, ty - 1), (tx, ty - 1), (tx + 1, ty - 1), (tx, ty), (tx - 1, ty), (tx + 1, ty), (tx, ty + 1)}
    part(img, gem, pal['gemhot'] if hot else pal['gem'])
    paint(img, {(tx, ty - 1)}, pal['gemhot'])
    paint(img, {(bottom[0] + (top[0] - bottom[0]) * 6 // 10, bottom[1] + (top[1] - bottom[1]) * 6 // 10)}, BONE)  # hand


def wizard_hat(img, pal, bob):
    brim = rect(14, 9 + bob, 27, 10 + bob)
    cone = polygon([(16, 9.5 + bob), (25, 9.5 + bob), (24, 3 + bob), (27, 0 + bob), (21, 3 + bob)])
    part(img, cone | brim, pal['robe'])
    paint(img, brim, pal['robed'])
    paint(img, {(19, 6 + bob), (22, 4 + bob)}, pal['trim'])  # frost stars


def hood(img, pal, bob):
    """Deep hood over the skull, face left open."""
    px = img.load()
    for y in range(8, 18):
        for x in range(14, 28):
            p = px[x, y]
            if p[3] and p != OUTLINE and x >= 19 and not (y >= 12 and x < 21): px[x, y] = pal['robe'] if y < 14 else pal['robed']
    top = polygon([(16, 9 + bob), (26, 8 + bob), (28, 15 + bob), (25, 18 + bob), (20, 11 + bob)])
    part(img, top, pal['robe'])
    paint(img, {(x, y) for (x, y) in top if x > 24}, pal['robed'])


def sparkle(img, color, points):
    paint(img, set(points), color)


def skull_shift(frame):
    """How far this frame's skull sits right of the walk_1 skull (the hat and hood follow it)."""
    px = frame.load()
    xs = [x for y in range(8, 18) for x in range(40) if px[x, y] in (BONE, BSH)]
    return (min(xs) - 16) if xs else 0


def shifted(draw, dx):
    """Run a head-drawing function on a scratch image and paste it dx pixels to the right."""
    def run(img, pal, bob):
        tmp = blank(40, 30); tmp.alpha_composite(img, (-dx, 0)); draw(tmp, pal, bob)
        img.paste(blank(40, 30)); img.alpha_composite(tmp, (dx, 0))
    return run


def caster_frame(sheet, i, pal, head):
    base = strip_sword(sheet.crop((i * 40, 0, i * 40 + 40, 30)))
    recolor_eye(base, pal['eye'])
    img = blank(40, 30); img.alpha_composite(base)
    bob = 1 if i == 1 else 0
    robe(img, pal, bob)
    shifted(head, skull_shift(base))(img, pal, bob)
    bottom, top = STAFF[i]
    staff(img, pal, bottom, top, hot=i in (2, 3))
    if i == 2: sparkle(img, pal['gemhot'], [(top[0] - 3, top[1] - 1), (top[0] + 3, top[1]), (top[0], top[1] - 5)])
    if i == 3: sparkle(img, pal['gem'], [(3, 8), (4, 11), (2, 12), (5, 7), (1, 9)])
    return img


def dead_frame(sheet, pal, kind):
    img = strip_sword(sheet.crop((160, 0, 200, 30)))
    part(img, rect(10, 27, 30, 28), pal['robed'])
    staff(img, pal, (30, 28), (36, 25), hot=False)
    if kind == 'ice': part(img, polygon([(2, 28), (9, 28), (5, 22), (8, 20)]), pal['robe'])  # hat on the floor
    return img


def sheet_json(kind):
    names = ['walk_1', 'walk_2', 'cast_windup', 'cast', 'dead']
    notes = {'ice': 'Ice wizard skeleton. Blue pointed hat and robe, staff with an ice crystal. While alive, every hero in his row is slowed. cast_windup/cast double as his weak staff poke.',
             'necro': 'Necromancer skeleton. Purple hood and robe, staff with a green soul gem. Never leaves the back square; buffs every other enemy in his row. cast plays on each buff pulse.'}[kind]
    return {'facing': 'left', 'kind': 'enemy',
            'frames': [{'index': i, 'name': n} for i, n in enumerate(names)],
            'animations': {'walk': {'frames': [0, 1], 'loop': True}, 'cast': {'frames': [2, 3, 0], 'ms_per_frame': [250, 200, 150], 'loop': False},
                           'death': {'frames': [4], 'loop': False, 'note': 'hold, then fade out over 0.5 s'}},
            'feet_anchor': {'x': 20, 'y': 29, 'note': 'same as the skeleton'},
            'anchors': {'gem': {'frame': 'walk_1', 'x': 13, 'y': 7, 'note': 'where aura particles start'}},
            'notes': notes}


def main(src, out):
    os.makedirs(out, exist_ok=True)
    sheet = Image.open(src).convert('RGBA')
    for kind, pal, head in (('ice', ICE, wizard_hat), ('necro', NECRO, hood)):
        frames = [caster_frame(sheet, i, pal, head) for i in range(4)] + [dead_frame(sheet, pal, kind)]
        save_sheet(frames, out, ('icewiz' if kind == 'ice' else 'necro') + '_sheet', 40, 30, sheet_json(kind))
    print('ok')


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
