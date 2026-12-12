# Front (facing down) and back (facing up) views of the enemies.
# Each function returns frames in the same order as the enemy's side sheet, so one animation table fits all views.
from PIL import Image

from canvas import Canvas
from pixel import ellipse

W, H = 40, 48          # 40x30 enemies: up/down frames are 40x48, feet anchor (20, 37)
CX = 20
TW, TH = 60, 60        # trolls: up/down frames are 60x60, feet anchor (30, 49)
TCX = 30

BONE = {'O': '#e9e3cb', 'o': '#b3a888', 'g': '#7fe3ff', 'S': '#8a93a6', 'D': '#565e70', 'T': '#8a5a2b',
        't': '#623e1e', 'Y': '#e0b13a'}
BOSS = dict(BONE, O='#a08ec2', o='#6e5c94', g='#ff5a5a')

SKULL_FRONT = ['..OOOOO..',
               '.OOOOOOO.',
               'OOOOOOOOo',
               'OKgOOOKgo',
               'OKKOOOKKo',
               '.OOOKOOo.',
               '..OKOKo..',
               '..OOOOo..']
SKULL_BACK = ['..OOOOO..',
              '.OOOOOOO.',
              'OOOOOOOOo',
              'OOOOOOOOo',
              'OOOOOOOoo',
              '.OOOOOoo.',
              '..ooooo..',
              '...ooo...']
RIBS_FRONT = ['OOOOOOO', 'OKOoOKO', 'OOOoOOO', 'OKOoOKO', '.OOoOO.']
RIBS_BACK = ['OOOOOOO', 'OOKoKOO', 'OOOoOOO', 'OOKoKOO', '.OOoOO.']
PELVIS = ['.OOoOO.']
CROWN = ['Y.Y.Y', 'YYYYY']


def _legs(c, step):
    """Two leg bones; on a step one foot lifts a pixel."""
    lift_l, lift_r = (1, 0) if step == 1 else ((0, 1) if step == 2 else (0, 0))
    c.line((18, 33), (18, 35 - lift_l), 'O'); c.dots([(17, 35 - lift_l)], 'O', True)
    c.line((22, 33), (22, 35 - lift_r), 'O'); c.dots([(23, 35 - lift_r)], 'O', True)


def _bones(c, back, step=0, arms=True, crown=False, bob=0):
    """A skeleton body: legs, pelvis, ribs, arms hanging, skull."""
    _legs(c, step)
    c.stampc(PELVIS, CX, 32)
    c.stampc(RIBS_BACK if back else RIBS_FRONT, CX, 27 + bob)
    if arms:
        c.line((16, 28 + bob), (15, 31 + bob), 'O'); c.line((24, 28 + bob), (25, 31 + bob), 'O')
    c.line((CX, 25 + bob), (CX, 26 + bob), 'o')
    c.stampc(SKULL_BACK if back else SKULL_FRONT, CX, 17 + bob)
    if crown:
        c.stampc(CROWN, CX, 15 + bob)


def _sword(c, hand, tip):
    """A short sword from the hand to its tip, with a brown grip and a cross guard."""
    hx, hy = hand
    dy = 1 if tip[1] > hy else -1
    c.line((hx, hy + dy), tip, 'S')
    c.dots([(hx - 1, hy + dy), (hx + 1, hy + dy)], 'D', True)
    c.dots([(hx, hy), (hx, hy - dy)], 'T', True)


def _sword_poses(back):
    """Where the sword sits in each frame (hand, tip) for the front or back view."""
    if not back:   # our left is his right hand
        return {'walk_1': ((15, 31), (14, 38)), 'walk_2': ((15, 31), (14, 38)),
                'attack_windup': ((15, 23), (15, 12)), 'attack_strike': ((18, 34), (18, 45))}
    return {'walk_1': ((25, 31), (26, 38)), 'walk_2': ((25, 31), (26, 38)),
            'attack_windup': ((25, 32), (27, 40)), 'attack_strike': ((23, 20), (23, 7))}


def _side_dead(side_sheet, fw, fh, new_w, new_h, foot_shift, mirror):
    """The side sheet's 'dead' frame (last frame) moved into the taller frame. A body lying down looks the same
    from every side, so the up and down sheets reuse it."""
    sheet = Image.open(side_sheet).convert('RGBA')
    n = sheet.width // fw
    dead = sheet.crop(((n - 1) * fw, 0, n * fw, fh))
    if mirror:
        dead = dead.transpose(Image.FLIP_LEFT_RIGHT)
    out = Image.new('RGBA', (new_w, new_h), (0, 0, 0, 0))
    out.alpha_composite(dead, ((new_w - fw) // 2, foot_shift))
    return out


def _skeleton_like(side_sheet, palette, back, crown=False):
    frames = []
    swords = _sword_poses(back)
    for i, pose in enumerate(('walk_1', 'walk_2', 'attack_windup', 'attack_strike')):
        c = Canvas(W, H, palette)
        hand, tip = swords[pose]
        behind = back and pose == 'attack_strike'
        if behind:
            _sword(c, hand, tip)
        _bones(c, back, step=(1 if pose == 'walk_1' else 2 if pose == 'walk_2' else 0), crown=crown)
        if not behind:
            _sword(c, hand, tip)
        frames.append(c.img)
    frames.append(_side_dead(side_sheet, 40, 30, W, H, 8, back))
    return frames


def skeleton_down(sheets): return _skeleton_like(sheets['skeleton'], BONE, False)
def skeleton_up(sheets): return _skeleton_like(sheets['skeleton'], BONE, True)
def skeleton_boss_down(sheets): return _skeleton_like(sheets['skeleton_boss'], BOSS, False, crown=True)
def skeleton_boss_up(sheets): return _skeleton_like(sheets['skeleton_boss'], BOSS, True, crown=True)


# ------------------------------------------------------------------------------------------- Spearman
SPEAR = dict(BONE, R='#b04640', r='#962c2c', b='#661e22')
TOWER_FRONT = ['bbbbbbbbb',
               'bRRRRRRrb',
               'bRRRRRRrb',
               'bRRRYRRrb',
               'bRRYYYRrb',
               'bRRRYRRrb',
               'bRRRRRRrb',
               'bRRRRRRrb',
               'bRRRRRRrb',
               '.bRRRRrb.',
               '..bbbbb..']


def _spear(c, x, tip_y, length, tip_up):
    """A long spear along column x: brown shaft, grey head at the tip end."""
    if tip_up:
        c.line((x, tip_y), (x, tip_y + length), 'T')
        c.stampc(['.S.', 'SSS', 'SDS', '.S.'], x, tip_y - 3)
    else:
        c.line((x, tip_y - length), (x, tip_y), 'T')
        c.stampc(['.S.', 'SDS', 'SSS', '.S.'], x, tip_y)


def _spearman(side_sheet, back, shield):
    frames = []
    for pose in ('walk_1', 'walk_2', 'attack_windup', 'attack_strike'):
        c = Canvas(W, H, SPEAR)
        step = 1 if pose == 'walk_1' else 2 if pose == 'walk_2' else 0
        x = 26 if back else 14
        if back:
            if shield:   # shield held in front of him: only its rim shows past his sides
                c.stampc(['b' * 13] + ['bRRRRRRRRRRRb'] * 9 + ['.bbbbbbbbbbb.'], CX, 23)
            if pose in ('walk_1', 'walk_2'):
                _spear(c, x, 12, 25, True)
            elif pose == 'attack_windup':
                _spear(c, x, 16, 25, True)
            else:
                _spear(c, x - 1, 3, 25, True)
            _bones(c, True, step)
        else:
            _bones(c, False, step)
            if pose in ('walk_1', 'walk_2'):
                _spear(c, x, 12, 25, True)
            elif pose == 'attack_windup':
                _spear(c, x + 1, 36, 24, False)
            else:
                _spear(c, x + 1, 44, 24, False)
            if shield:
                c.stampc(TOWER_FRONT, 23, 24)
        frames.append(c.img)
    frames.append(_side_dead(side_sheet, 40, 30, W, H, 8, back))
    return frames


def spearman_down(sheets): return _spearman(sheets['spearman'], False, True)
def spearman_up(sheets): return _spearman(sheets['spearman'], True, True)
def spearman_broken_down(sheets): return _spearman(sheets['spearman_broken'], False, False)
def spearman_broken_up(sheets): return _spearman(sheets['spearman_broken'], True, False)


# ------------------------------------------------------------------------------------------- Archer
ARCH = dict(BONE, V='#345c3a', v='#223e28', B='#8a5a2b', b='#623e1e', R='#962c2c', L='#dcd6be')
HOOD_FRONT = ['..VVVVV..', '.VVVVVVV.', 'VVvvvvvVV', 'Vv.....vV', 'Vv.....vV', 'Vv.....vV', 'V.......V']
HOOD_BACK = ['..VVVVV..', '.VVVVVVV.', 'VVVVVVVVV', 'VVVVVVVVv', 'VVVVVVVvv', '.VVVVVvv.', '..vvvvv..']


def _hooded(c, back, step, hood_front, hood_back):
    _bones(c, back, step)
    if back:
        c.stampc(hood_back, CX, 16)
    else:   # the hood frames the skull: draw only its edges so the face shows through
        rows = hood_front
        c.stamp([r.replace('.', ' ') for r in rows], CX - len(rows[0]) // 2, 16, outline=False)
        _outline_hood(c, rows, CX - len(rows[0]) // 2, 16)


def _outline_hood(c, rows, x, y):
    """Re-draw the hood's outer edge so it reads against the background."""
    from pixel import paint, grow, OUTLINE
    pts = {(x + i, y + j) for j, r in enumerate(rows) for i, ch in enumerate(r) if ch != '.'}
    filled = pts | {(x + i, y + j) for j, r in enumerate(rows) for i, ch in enumerate(r)
                    if ch == '.' and 0 < i < len(r) - 1 and j < len(rows) - 1}
    paint(c.img, {p for p in grow(filled) - filled}, OUTLINE)


def _flat_bow(c, y, bulge, nock):
    arc = [(12, y), (13, y), (14, y + bulge), (15, y + bulge)] + [(x, y + 2 * bulge) for x in range(16, 25)] + \
          [(25, y + bulge), (26, y + bulge), (27, y), (28, y)]
    c.dots(arc, 'B', outline=True)
    c.line((12, y), (20, nock), 'L', outline=False)
    c.line((28, y), (20, nock), 'L', outline=False)


def _archer(side_sheet, back):
    frames = []
    for pose in ('walk_1', 'walk_2', 'aim', 'release'):
        c = Canvas(W, H, ARCH)
        step = 1 if pose == 'walk_1' else 2 if pose == 'walk_2' else 0
        bx = 27 if not back else 13          # bow hand side when walking
        if pose in ('walk_1', 'walk_2'):
            if back:
                c.line((bx, 22), (bx, 35), 'L', outline=False)
                c.dots([(bx, 22), (bx - 1, 23), (bx - 1, 24)] + [(bx - 2, k) for k in range(25, 33)] +
                       [(bx - 1, 33), (bx - 1, 34), (bx, 35)], 'B', True)
            _hooded(c, back, step, HOOD_FRONT, HOOD_BACK)
            if not back:
                c.line((bx, 22), (bx, 35), 'L', outline=False)
                c.dots([(bx, 22), (bx + 1, 23), (bx + 1, 24)] + [(bx + 2, k) for k in range(25, 33)] +
                       [(bx + 1, 33), (bx + 1, 34), (bx, 35)], 'B', True)
        elif not back:   # bow flat at the waist, shooting at the square below
            _hooded(c, back, step, HOOD_FRONT, HOOD_BACK)
            if pose == 'aim':
                _flat_bow(c, 34, 1, 29)
                c.line((20, 29), (20, 40), 'B', outline=False)
                c.stampc(['RRR', '.R.'], 20, 41)
            else:
                _flat_bow(c, 34, 1, 34)
        else:            # bow flat above the head, shooting at the square above
            c.line((16, 28), (13, 15), 'O'); c.line((24, 28), (27, 15), 'O')
            _hooded(c, back, step, HOOD_FRONT, HOOD_BACK)
            if pose == 'aim':
                _flat_bow(c, 13, -1, 17)
                c.line((20, 17), (20, 6), 'B', outline=False)
                c.stampc(['.R.', 'RRR'], 20, 4)
            else:
                _flat_bow(c, 13, -1, 13)
        frames.append(c.img)
    frames.append(_side_dead(side_sheet, 40, 30, W, H, 8, back))
    return frames


def archer_down(sheets): return _archer(sheets['archer'], False)
def archer_up(sheets): return _archer(sheets['archer'], True)


# ------------------------------------------------------------------------------------------- Casters
ICE = dict(BONE, R='#4678be', r='#2e528c', G='#8ce6ff', g='#7fe3ff', w='#f0fcff', j='#c4ecff')
NECRO = dict(BONE, R='#4a2c60', r='#2e1a3e', G='#82f078', g='#82ff78', w='#dcffc8', j='#78dc6e')
HAT = ['....R....', '...RRr...', '...RRr...', '..RRRRr..', '..RRRRr..', '.RRRRRRr.', 'rrrrrrrrr']
HOOD_PURPLE_FRONT = ['..RRRRR..', '.RRRRRRR.', 'RRrrrrrRR', 'Rr.....rR', 'Rr.....rR', 'Rr.....rR', 'R.......R']
HOOD_PURPLE_BACK = ['..RRRRR..', '.RRRRRRR.', 'RRRRRRRRR', 'RRRRRRRRr', 'RRRRRRRrr', '.RRRRRrr.', '..rrrrr..']
ROBE_FRONT = ['..RRRRR..', '.RRRRRRR.', '.RRRrRRR.', 'RRRRrRRRr', 'RRRRrRRRr', 'RRRRrRRrr', 'RRRRrRRrr',
              'RRRRrRRrr', 'rrrrrrrrr', '.O.....O.']
ROBE_BACK = ['..RRRRR..', '.RRRRRRR.', '.RRRRRRR.', 'RRRRRRRRr', 'RRRRRRRRr', 'RRRRRRRrr', 'RRRRRRRrr',
             'RRRRRRRrr', 'rrrrrrrrr', '.O.....O.']
GEM = ['.w.', 'wGj', '.j.']


def _staff(c, x, top, bottom, gem_at_top=True):
    c.line((x, top), (x, bottom), 'T')
    c.stampc(GEM, x, top - 3 if gem_at_top else bottom)


def _caster_body(c, back, bob, hatted):
    c.stampc(ROBE_BACK if back else ROBE_FRONT, CX, 27 + bob)
    c.stampc(SKULL_BACK if back else SKULL_FRONT, CX, 19 + bob)
    if hatted:
        c.stampc(HAT, CX, 13 + bob)
    elif back:
        c.stampc(HOOD_PURPLE_BACK, CX, 18 + bob)
    else:
        rows = HOOD_PURPLE_FRONT
        c.stamp([r.replace('.', ' ') for r in rows], CX - 4, 18 + bob, outline=False)
        _outline_hood(c, rows, CX - 4, 18 + bob)


def _caster(side_sheet, palette, back, hatted):
    frames = []
    for pose in ('walk_1', 'walk_2', 'cast_windup', 'cast'):
        c = Canvas(W, H, palette)
        bob = -1 if pose == 'walk_2' else 0
        x = 26 if back else 14
        if back:
            if pose in ('walk_1', 'walk_2'):
                _staff(c, x, 20 + bob, 36)
            elif pose == 'cast_windup':
                _staff(c, x, 16, 32)
            else:      # staff thrust up at the square above
                c.line((x - 1, 6), (x - 3, 26), 'T'); c.stampc(GEM, x - 1, 3)
                c.dots([(x - 4, 1), (x + 2, 2), (x - 1, 0), (x + 1, 5)], 'w')
            _caster_body(c, True, bob, hatted)
        else:
            _caster_body(c, False, bob, hatted)
            if pose in ('walk_1', 'walk_2'):
                _staff(c, x, 20 + bob, 36)
            elif pose == 'cast_windup':
                _staff(c, x, 16, 32)
            else:      # staff swung down at the square below
                c.line((x + 1, 26), (x + 3, 40), 'T'); c.stampc(GEM, x + 3, 41)
                c.dots([(x, 45), (x + 6, 44), (x + 3, 46), (x + 7, 41)], 'w')
            c.dots([(x + 1, 30)], 'O', True)
        frames.append(c.img)
    frames.append(_side_dead(side_sheet, 40, 30, W, H, 8, back))
    return frames


def ice_wizard_down(sheets): return _caster(sheets['ice_wizard'], ICE, False, True)
def ice_wizard_up(sheets): return _caster(sheets['ice_wizard'], ICE, True, True)
def necromancer_down(sheets): return _caster(sheets['necromancer'], NECRO, False, False)
def necromancer_up(sheets): return _caster(sheets['necromancer'], NECRO, True, False)


# ------------------------------------------------------------------------------------------- Trolls
ROCK = {'S': '#aaa6ac', 's': '#807c84', 'z': '#585460', 'E': '#ffd65a', 'O': '#e9e3cb', 'L': '#7a5232',
        'l': '#583822', 'R': '#a0a8b0', 'r': '#7c848e', 'q': '#565c68'}
CLUB = {'S': '#8eaa6c', 's': '#6c8a58', 'z': '#4a623e', 'E': '#ffd65a', 'O': '#e9e3cb', 'L': '#7a5232',
        'l': '#583822', 'W': '#aa7640', 'w': '#8a5a2b', 'q': '#623e1e', 'N': '#8a93a6'}


def _blob(c, cx, cy, rx, ry, light, mid, dark, outline=True):
    """A shaded round shape: light top-left, dark bottom-right."""
    pts = {}
    for (x, y) in ellipse(cx, cy, rx, ry):
        k = (x - cx) / max(rx, 1) + (y - cy) / max(ry, 1)
        pts[(x, y)] = dark if k > 0.75 else (light if k < -0.9 else mid)
    c._paint(pts, outline)


def _troll_body(c, back, step, arms_up=False, arms_forward=False):
    """Legs, loincloth, big round body, arms and a small head that sits low between the shoulders."""
    ly = (0, 1) if step == 1 else ((1, 0) if step == 2 else (0, 0))
    _blob(c, 24, 45 - ly[0], 4, 3, 's', 's', 'z'); _blob(c, 36, 45 - ly[1], 4, 3, 's', 's', 'z')
    _blob(c, TCX, 33, 13, 11, 'S', 'S', 's')
    c.stampc(['L' * 19, 'LLlLLLLlLLLLlLLLlLL', '.LlL.LlL.LlL.LlL.L.' if not back else '.LLL.LLL.LLL.LLL.L.'], TCX, 38,)
    if arms_up:
        _blob(c, 17, 22, 3, 7, 'S', 'S', 's'); _blob(c, 43, 22, 3, 7, 'S', 's', 's')
    elif arms_forward:
        _blob(c, 22, 41, 3, 6, 'S', 'S', 's'); _blob(c, 38, 41, 3, 6, 'S', 's', 's')
    else:
        _blob(c, 16, 35, 3, 7, 'S', 'S', 's'); _blob(c, 44, 35, 3, 7, 'S', 's', 's')
    if back:
        _blob(c, TCX, 22, 6, 5, 'S', 'S', 's')
        c.dots([(TCX - 4, 31), (TCX + 3, 29), (TCX - 1, 35), (TCX + 6, 34), (TCX - 7, 28)], 's')   # back bumps
    else:
        _blob(c, TCX, 24, 6, 5, 'S', 'S', 's')
        c.dots([(TCX - 3, 23), (TCX + 3, 23)], 'E')                 # yellow eyes
        c.dots([(TCX - 2, 26), (TCX - 1, 26), (TCX, 26), (TCX + 1, 26), (TCX + 2, 26)], 'z')   # mouth
        c.dots([(TCX - 2, 27), (TCX + 2, 27)], 'O', True)           # tusks
        c.dots([(TCX - 4, 31), (TCX + 3, 29), (TCX + 6, 34)], 's')  # belly warts


def _boulder(c, cx, cy):
    _blob(c, cx, cy, 5, 4, 'R', 'r', 'q')


def _club(c, hand, tip):
    c.line(hand, tip, 'w')
    _blob(c, tip[0], tip[1], 4, 4, 'W', 'w', 'q')
    c.dots([(tip[0] - 2, tip[1]), (tip[0] + 2, tip[1] - 1), (tip[0], tip[1] + 2)], 'N')


def _troll(side_sheet, palette, back, rock):
    frames = []
    for pose in ('walk_1', 'walk_2', 'attack_windup', 'attack_strike'):
        c = Canvas(TW, TH, palette)
        step = 1 if pose == 'walk_1' else 2 if pose == 'walk_2' else 0
        if rock:
            if pose in ('walk_1', 'walk_2'):
                _troll_body(c, back, step)
                _boulder(c, 16 if not back else 44, 43)
            elif pose == 'attack_windup':      # boulder lifted over the head
                _troll_body(c, back, 0, arms_up=True)
                _boulder(c, TCX, 13)
            elif not back:                     # thrown down at the square below
                _troll_body(c, back, 0, arms_forward=True)
                _boulder(c, TCX, 51)
            else:                              # thrown up at the square above
                _boulder(c, TCX, 5)
                _troll_body(c, back, 0, arms_up=True)
        else:
            if pose in ('walk_1', 'walk_2'):
                if back:
                    _club(c, (45, 38), (50, 23))
                _troll_body(c, back, step)
                if not back:
                    _club(c, (15, 38), (10, 23))
            elif pose == 'attack_windup':      # club raised over the head
                _troll_body(c, back, 0, arms_up=True)
                _club(c, (17, 17), (22, 6))
            elif not back:                     # smashed down into the square below
                _troll_body(c, back, 0, arms_forward=True)
                _club(c, (22, 45), (25, 54))
            else:                              # swung up into the square above
                _club(c, (43, 17), (38, 4))
                _troll_body(c, back, 0, arms_up=True)
        frames.append(c.img)
    frames.append(_side_dead(side_sheet, 60, 42, TW, TH, 8, back))
    return frames


def rock_troll_down(sheets): return _troll(sheets['rock_troll'], ROCK, False, True)
def rock_troll_up(sheets): return _troll(sheets['rock_troll'], ROCK, True, True)
def club_troll_down(sheets): return _troll(sheets['club_troll'], CLUB, False, False)
def club_troll_up(sheets): return _troll(sheets['club_troll'], CLUB, True, False)
