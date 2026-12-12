# Builds the facing-up (back view) and facing-down (front view) sprite sheets for every hero and enemy, the
# vertical versions of the directional effects, and a labelled preview.
# Usage (from the repo root): python3 tools/art/make_vertical_sprites.py assets/sprites
# Needs Pillow. The side sheets in assets/sprites are read (for frame names, animations and dead frames), never changed.
import json, os, sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import heroes_vertical as hv
import enemies_vertical as ev
from make_holy_wave import lance_frame
from pixel import blank, paint, polygon, grow, OUTLINE, save_sheet

SMALL = dict(w=40, h=48, feet=(20, 37))
BIG = dict(w=60, h=60, feet=(30, 49))

# name -> (folder, size, {'down': anchors, 'up': anchors}). Anchors are 1x pixels from the frame's top-left.
HEROES = {
    'paladin': ('heroes', SMALL, {
        'down': {'lance_tip': ('attack_thrust', 13, 47, 'lance point in the square below; the vertical holy lance starts here and runs down'),
                 'shield_center': ('shield', 20, 28, 'centre of the raised shield'),
                 'prompt': ('idle', 20, 11, 'centre of the parry prompt')},
        'up': {'lance_tip': ('attack_thrust', 27, 0, 'lance point in the square above; the vertical holy lance starts here and runs up'),
               'shield_center': ('shield', 20, 27, 'the raised shield is in front of him, hidden by his back; spark here'),
               'prompt': ('idle', 20, 11, 'centre of the parry prompt')}}),
    'cleric': ('heroes', SMALL, {
        'down': {'censer_idle': ('idle', 13, 34, 'censer vent'), 'censer_swing': ('swing', 19, 41, 'censer vent at the end of the swing, in the square below'),
                 'censer_ground': ('crouch', 31, 34, 'censer set down while she kneels'), 'charge_glow': ('pray', 20, 31, 'centre of the charge glow'),
                 'prayer_hands': ('pray', 20, 32, 'folded hands'), 'arrow_spawn': ('shoot', 20, 38, 'the holy arrow starts here and flies down'),
                 'prompt': ('idle', 20, 13, 'centre of the heal prompt')},
        'up': {'censer_idle': ('idle', 27, 34, 'censer vent'), 'censer_swing': ('swing', 24, 10, 'censer vent at the end of the swing, in the square above'),
               'censer_ground': ('crouch', 9, 34, 'censer set down while she kneels'), 'charge_glow': ('pray', 20, 31, 'centre of the charge glow'),
               'prayer_hands': ('pray', 20, 32, 'hidden by her back; glow centre'), 'arrow_spawn': ('shoot', 20, 12, 'the holy arrow starts here and flies up'),
               'prompt': ('idle', 20, 13, 'centre of the heal prompt')}}),
    'elf': ('heroes', SMALL, {
        'down': {'arrow_spawn': ('draw', 20, 42, 'arrowhead tip; the arrow flies down')},
        'up': {'arrow_spawn': ('draw', 20, 4, 'arrowhead tip; the arrow flies up')}}),
    'pirate': ('heroes', SMALL, {
        'down': {'muzzle': ('fire', 6, 45, 'cannon mouth; the ball, smoke and the fire ult start here and go down')},
        'up': {'muzzle': ('fire', 34, 16, 'cannon mouth; the ball, smoke and the fire ult start here and go up')}}),
}
ENEMIES = {
    'skeleton': ('enemies', SMALL, {'down': {'weapon_tip': ('attack_strike', 18, 45, 'sword point in the square below')},
                                    'up': {'weapon_tip': ('attack_strike', 23, 7, 'sword point in the square above')}}),
    'skeleton_boss': ('enemies', SMALL, {'down': {'weapon_tip': ('attack_strike', 18, 45, 'sword point')},
                                         'up': {'weapon_tip': ('attack_strike', 23, 7, 'sword point')}}),
    'spearman': ('enemies', SMALL, {'down': {'spear_tip': ('attack_strike', 15, 47, 'spear point in the square below')},
                                    'up': {'spear_tip': ('attack_strike', 25, 0, 'spear point in the square above')}}),
    'spearman_broken': ('enemies', SMALL, {'down': {'spear_tip': ('attack_strike', 15, 47, 'spear point')},
                                           'up': {'spear_tip': ('attack_strike', 25, 0, 'spear point')}}),
    'archer': ('enemies', SMALL, {'down': {'arrow_spawn': ('aim', 20, 42, 'enemy arrow starts here and flies down')},
                                  'up': {'arrow_spawn': ('aim', 20, 4, 'enemy arrow starts here and flies up')}}),
    'ice_wizard': ('enemies', SMALL, {'down': {'gem': ('walk_1', 14, 18, 'staff gem; frost particles'), 'cast_gem': ('cast', 17, 42, 'staff gem at the end of the cast, in the square below')},
                                      'up': {'gem': ('walk_1', 26, 18, 'staff gem'), 'cast_gem': ('cast', 25, 4, 'staff gem at the end of the cast, in the square above')}}),
    'necromancer': ('enemies', SMALL, {'down': {'gem': ('walk_1', 14, 18, 'staff gem; buff pulse starts here'), 'cast_gem': ('cast', 17, 42, 'staff gem at the end of the cast')},
                                       'up': {'gem': ('walk_1', 26, 18, 'staff gem'), 'cast_gem': ('cast', 25, 4, 'staff gem at the end of the cast')}}),
    'rock_troll': ('enemies', BIG, {'down': {'rock_hold': ('attack_windup', 30, 13, 'boulder held overhead'), 'rock_release': ('attack_strike', 30, 51, 'the thrown rock starts here and flies down')},
                                    'up': {'rock_hold': ('attack_windup', 30, 13, 'boulder held overhead'), 'rock_release': ('attack_strike', 30, 5, 'the thrown rock starts here and flies up')}}),
    'club_troll': ('enemies', BIG, {'down': {'club_head': ('attack_strike', 25, 54, 'club head lands in the square below (shake the screen)')},
                                    'up': {'club_head': ('attack_strike', 38, 4, 'club head lands in the square above')}}),
}


def build_sheet(out_root, name, folder, size, anchors, view, frames):
    side = json.load(open(os.path.join(out_root, folder, name + '_sheet.json')))
    names = [f['name'] for f in side['frames']]
    assert len(names) == len(frames), (name, view, len(names), len(frames))
    facing = 'down' if view == 'down' else 'up'
    extra = {
        'facing': facing,
        'view': 'front (looking at the player)' if facing == 'down' else 'back (looking away from the player)',
        'kind': side.get('kind', folder[:-1]),
        'side_sheet': name + '_sheet.json',
        'frames': [{'index': i, 'name': n} for i, n in enumerate(names)],
        'animations': side['animations'],
        'feet_anchor': {'x': size['feet'][0], 'y': size['feet'][1],
                        'note': 'set the sprite origin here and put it on the grid square floor, like the side sheet. '
                                'The frame is taller than the side sheet so weapons can reach into the square above '
                                'or below; never flip this sheet.'},
        'anchors': {k: {'frame': f, 'x': x, 'y': y, 'note': note} for k, (f, x, y, note) in anchors.items()},
        'notes': ('Same frame names and animations as %s_sheet. Use this sheet while the unit faces %s. '
                  'Do not mirror it: left and right hands stay where they are drawn.' % (name, facing)),
    }
    save_sheet(frames, os.path.join(out_root, folder), '%s_%s_sheet' % (name, facing), size['w'], size['h'], extra)


# ----------------------------------------------------------------------------------------- effects
def rotate_frames(path, fw, fh, n):
    """Cut a horizontal sheet into frames and turn each a quarter turn so 'points right' becomes 'points up'."""
    sheet = Image.open(path).convert('RGBA')
    return [sheet.crop((i * fw, 0, (i + 1) * fw, fh)).transpose(Image.ROTATE_90) for i in range(n)]


def wing_frame(spread):
    """Angel wings seen from the front or back: two feathered wings either side of her shoulders."""
    W_, H_ = 64, 40
    img = blank(W_, H_)
    white, shade, gold = (255, 255, 255, 255), (214, 224, 246, 255), (231, 190, 74, 255)
    for side in (-1, 1):
        sx = 32 + side * 5
        tip = (32 + side * round(12 + 18 * spread), 6 + round(8 * (1 - spread)))
        low = (32 + side * round(10 + 12 * spread), 30)
        pts = [(sx, 26), tip, (tip[0] - side * 2, tip[1] + 6), low, (sx, 32)]
        shape = polygon(pts)
        paint(img, grow(shape) - shape, OUTLINE)
        paint(img, shape, white)
        for k in range(3):   # feather rows
            y0 = tip[1] + 7 + k * 6
            paint(img, {(x, y0 + (abs(x - sx) // 4)) for x in range(min(sx, tip[0]), max(sx, tip[0]) + 1)} & shape, shade)
        paint(img, {(x, y) for (x, y) in shape if (x, y - 1) not in shape}, gold)   # gold top edge
    return img


def build_effects(out_root):
    fx = os.path.join(out_root, 'effects')
    meta = json.load(open(os.path.join(fx, 'effects.json')))

    arrow = Image.open(os.path.join(fx, 'arrow_1x.png')).convert('RGBA').transpose(Image.ROTATE_90)
    save_sheet([arrow], fx, 'arrow_vertical', arrow.width, arrow.height)
    meta['arrow_vertical'] = {'files': ['arrow_vertical_1x.png', 'arrow_vertical_3x.png'], 'size_1x': [1, 13],
                              'points': 'up', 'tip': {'x': 0, 'y': 0},
                              'note': 'The arrow turned to fly up a column. Flip it vertically for arrows flying down. Tint as the side arrow.'}

    holy = rotate_frames(os.path.join(fx, 'holy_arrow_1x.png'), 56, 21, 11)
    save_sheet(holy, fx, 'holy_arrow_vertical', 21, 56)
    meta['holy_arrow_vertical'] = {'files': ['holy_arrow_vertical_1x.png', 'holy_arrow_vertical_3x.png'],
                                   'frame_size_1x': [21, 56], 'frame_count': 11, 'points': 'up', 'tip': {'x': 10, 'y': 2},
                                   'note': 'The holy arrow turned to fly up a column; flip vertically to fly down. Frame i is i * 0.5 s of charge, as the side version.'}

    lance = [lance_frame(round(96 * 0.34), False, 96), lance_frame(round(96 * 0.7), True, 96), lance_frame(94, True, 96)]
    lance = [f.transpose(Image.ROTATE_90) for f in lance]
    save_sheet(lance, fx, 'holy_lance_vertical', 12, 96)
    meta['holy_lance_vertical'] = {'files': ['holy_lance_vertical_1x.png', 'holy_lance_vertical_3x.png'],
                                   'frame_size_1x': [12, 96], 'frame_count': 3, 'points': 'up', 'start': {'x': 5, 'y': 95},
                                   'note': 'The holy lance beam going up a column: three grid squares tall (3 x 32 px at 1x, because squares are '
                                           '40 wide but 32 tall). Put the start point on his up-sheet lance tip; flip vertically when he faces down '
                                           'and use the down-sheet lance tip. Same timing as holy_lance.'}

    wings = [wing_frame(0.55), wing_frame(1.0)]
    save_sheet(wings, fx, 'angel_wings_front', 64, 40)
    meta['angel_wings_front'] = {'files': ['angel_wings_front_1x.png', 'angel_wings_front_3x.png'], 'frame_size_1x': [64, 40],
                                 'frame_count': 2, 'feet_anchor': {'x': 32, 'y': 39},
                                 'note': 'The Cleric\'s wings when she faces up or down. Put feet_anchor on her feet. Facing down (front view) draw '
                                         'them behind her; facing up (back view) her back is toward us, so draw them in front of her. Same timing as angel_wings.'}
    meta['_vertical_note'] = ('Effects with "_vertical" in the name are for shots and beams that travel up or down a column. '
                              'cannonball and rock are round and work in every direction; holy_wave always sweeps left to right.')
    with open(os.path.join(fx, 'effects.json'), 'w') as f:
        json.dump(meta, f, indent=2)


# ----------------------------------------------------------------------------------------- preview
def build_preview(out_root, built):
    """Every side, down and up sheet at 3x on a dark background, one character per block, with labels."""
    blocks = []
    for name, folder in built:
        rows = []
        for suffix in ('_sheet', '_down_sheet', '_up_sheet'):
            rows.append(Image.open(os.path.join(out_root, folder, name + suffix + '_1x.png')).convert('RGBA'))
        blocks.append((name, rows))
    scale, pad = 3, 6
    width = max(max(r.width for r in rows) for _, rows in blocks) * scale + 90
    height = sum(sum(r.height * scale + pad for r in rows) + 16 for _, rows in blocks)
    out = Image.new('RGBA', (width, height), (32, 34, 46, 255))
    d = ImageDraw.Draw(out)
    y = 0
    for name, rows in blocks:
        d.text((4, y + 2), name, fill=(230, 230, 240, 255)); y += 14
        for label, r in zip(('side', 'down', 'up'), rows):
            d.text((4, y + 4), label, fill=(160, 170, 190, 255))
            out.alpha_composite(r.resize((r.width * scale, r.height * scale), Image.NEAREST), (90, y))
            y += r.height * scale + pad
        y += 2
    out.save(os.path.join(out_root, 'vertical_sprites_preview.png'))


def main(out_root):
    sheets = {n: os.path.join(out_root, 'enemies', n + '_sheet_1x.png') for n in ENEMIES}
    built = []
    for name, (folder, size, anchors) in HEROES.items():
        build_sheet(out_root, name, folder, size, anchors['down'], 'down', getattr(hv, name + '_down')())
        build_sheet(out_root, name, folder, size, anchors['up'], 'up', getattr(hv, name + '_up')())
        built.append((name, folder))
    for name, (folder, size, anchors) in ENEMIES.items():
        build_sheet(out_root, name, folder, size, anchors['down'], 'down', getattr(ev, name + '_down')(sheets))
        build_sheet(out_root, name, folder, size, anchors['up'], 'up', getattr(ev, name + '_up')(sheets))
        built.append((name, folder))
    build_effects(out_root)
    build_preview(out_root, built)
    print('built', len(built) * 2, 'sheets')


if __name__ == '__main__':
    main(sys.argv[1])
