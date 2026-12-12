# Front (facing down) and back (facing up) views of the four heroes.
# Every function returns a list of PIL frames in the same order as the hero's side sheet, so the same
# animation table works for all three views.
from canvas import Canvas

W, H = 40, 48          # frame size for every 40x30 character's up/down sheets
CX = 20                # feet anchor x
FOOT = 37              # feet anchor y: the feet line; the bottom outline sits on row 36


# ------------------------------------------------------------------------------------------- Paladin
PAL_PALADIN = {'B': '#c8323a', 'D': '#9ea5b4', 'G': '#a32632', 'H': '#6b4423', 'L': '#ffffff', 'M': '#eef3fa',
               'R': '#c23b3b', 'S': '#e3e6ed', 'W': '#f2f2f2', 'b': '#8a1f2b', 'q': '#4e331f', 'g': '#e0b13a'}

PLUME = ['.R.', 'RRR', 'RRR', 'RbR']
HELM_FRONT = ['..SLLLS..',
              '.SLLLLLS.',
              'SLLLLLLLD',
              'SLLLLLLSD',
              'SKKKKKKKD',
              'SLLLKLLSD',
              'SSLLKLSDD',
              '.DSSSSDD.']
HELM_BACK = ['..SLRLS..',
             '.SLLRLLS.',
             'SLLLRLLLD',
             'SLLLRLLSD',
             'SLLLRLLSD',
             'SLLLRLLSD',
             'SSLLLLSDD',
             '.DSSSSDD.']
PAL_TORSO_FRONT = ['.SSLBBBLSS.',
                   'SLDBBWBBDLS',
                   'SLDBWWWBDLS',
                   'SDDBBWBBDDS',
                   '.DDBBWBBDD.',
                   '.SDGBBBGDS.',
                   '..DGGGGGD..']
PAL_TORSO_BACK = ['.SSLLLLLSS.',
                  'SLDBBBBBDLS',
                  'SLDBBBBBDLS',
                  'SDDBBBBBDDS',
                  '.DDBBBBBDD.',
                  '.SDGBBBGDS.',
                  '..DGGGGGD..']
LEGS_STAND = ['..SD.SD..',
              '..SD.SD..',
              '.SDD.SDD.',
              '.DDD.DDD.']
LEGS_STEP = ['..SD.SD..',      # one knee up: the left leg is a row shorter
             '.SDD.SD..',
             '.DDD.SDD.',
             '.....DDD.']
SHIELD_FACE = ['GGGGGGG',
               'GBBWBBG',
               'GBWWWBG',
               'GBBWBBG',
               'GBBWBBG',
               'GBBWBBG',
               '.GBBBG.',
               '..GGG..']
SHIELD_BACK = ['GHHHHHG',
               'GHqqqHG',
               'GHHHHHG',
               'GHqqqHG',
               'GHHHHHG',
               'GHHHHHG',
               '.GHHHG.',
               '..GGG..']
GAUNTLET = ['SL', 'DS']
TIP_UP = ['.M.', 'MMM', '.M.', '.g.']     # lance head pointing up, gold collar underneath
TIP_DOWN = ['.g.', '.M.', 'MMM', '.M.']


def _lance(c, x, top, bottom, tip_up, hand_y):
    """An upright lance at column x from row top to row bottom, held at hand_y."""
    c.line((x, top), (x, bottom), 'H')
    if tip_up:
        c.line((x, top + 2), (x, hand_y - 1), 'L', outline=False)
        c.stampc(TIP_UP, x, top - 3)
    else:
        c.line((x, hand_y + 2), (x, bottom - 2), 'L', outline=False)
        c.stampc(TIP_DOWN, x, bottom - 1)
    c.stamp(GAUNTLET, x - 1, hand_y)


def _paladin_body(c, back, legs, bob=0):
    c.stampc(legs, CX, 32)
    c.stampc(PAL_TORSO_BACK if back else PAL_TORSO_FRONT, CX, 25 + bob)
    c.stampc(HELM_BACK if back else HELM_FRONT, CX, 17 + bob)
    c.stampc(PLUME, CX, 14 + bob)


def paladin_down():
    """Front view. His lance (right hand) is on our left, his shield (left arm) on our right."""
    frames = []
    for pose in ('idle', 'walk_step', 'attack_windup', 'attack_thrust', 'shield'):
        c = Canvas(W, H, PAL_PALADIN)
        legs = LEGS_STEP if pose == 'walk_step' else LEGS_STAND
        bob = -1 if pose == 'walk_step' else 0
        if pose in ('idle', 'walk_step', 'shield'):
            _paladin_body(c, False, legs, bob)
            _lance(c, 12, 10 + bob, 36, True, 27 + bob)
            if pose == 'shield':
                c.stampc(SHIELD_FACE, CX, 25)
            else:
                c.stamp(SHIELD_FACE, 25, 27 + bob)
        else:  # the lance turns point-down and stabs into the square below
            _paladin_body(c, False, legs)
            hand, tip = (27, 36) if pose == 'attack_windup' else (31, 45)
            _lance(c, 13, tip - 22, tip, False, hand)
            c.stamp(SHIELD_FACE, 25, 27)
        frames.append(c.img)
    return frames


def paladin_up():
    """Back view. The lance is on our right, the shield on our left (we see its wooden back)."""
    frames = []
    for pose in ('idle', 'walk_step', 'attack_windup', 'attack_thrust', 'shield'):
        c = Canvas(W, H, PAL_PALADIN)
        legs = LEGS_STEP if pose == 'walk_step' else LEGS_STAND
        bob = -1 if pose == 'walk_step' else 0
        if pose == 'shield':  # shield raised in front of him: only its rim shows around his back
            c.stampc(['G' * 13] + ['GHHHHHHHHHHHG'] * 8 + ['.GHHHHHHHHHG.', '..GGGGGGGGG..'], CX, 21)
            _paladin_body(c, True, legs)
            _lance(c, 28, 10, 36, True, 27)
        elif pose in ('idle', 'walk_step'):
            c.stamp(SHIELD_BACK, 8, 27 + bob)
            _paladin_body(c, True, legs, bob)
            _lance(c, 28, 10 + bob, 36, True, 27 + bob)
        else:  # thrust up into the square above
            c.stamp(SHIELD_BACK, 8, 27)
            _paladin_body(c, True, legs)
            tip = 14 if pose == 'attack_windup' else 3
            _lance(c, 27, tip, tip + 27, True, tip + 13)
        frames.append(c.img)
    return frames


# ------------------------------------------------------------------------------------------- Cleric
PAL_CLERIC = {'A': '#f7d65a', 'a': '#c79a2a', 'F': '#f2c7a0', 'f': '#c98c66', 'W': '#f2f2f2', 'E': '#b8c0d8',
              'G': '#e0b13a', 'y': '#a8862e', 'L': '#c9d1de', 'D': '#565e70', 'H': '#6b4423', 'q': '#4e331f',
              'S': '#7fb0e6'}

CL_HEAD_FRONT = ['..WWWWWWW..',
                 '.WWWAAAWWW.',
                 'WWAAAAAAAWW',
                 'WAAFFFFFAAW',
                 'WAFKFFFKFAW',
                 'WAFFFFFFFAW',
                 'WAAFFfFFAAW',
                 '.WAAFFFAAW.',
                 '..WAAAAAW..']
CL_HEAD_PRAY = CL_HEAD_FRONT[:4] + ['WAFfFFFfFAW'] + CL_HEAD_FRONT[5:]   # eyes closed
CL_HEAD_BACK = ['..WWWWWWW..',
                '.WWWWWWWWW.',
                'WWWWWWWWWWE',
                'WWWWWWWWWWE',
                'WWWWWWWWWWE',
                'WAWWWWWWWAE',
                'WAAWWWWWAAE',
                '.WAAWWWAAW.',
                '..WAAAAAW..']
CL_ROBE_FRONT = ['..EWWGWWE..',
                 '.EWWSGSWWE.',
                 'EEWWSGSWWEE',
                 'EEWWSGSWWEE',
                 '.EWWSGSWWE.',
                 '.EWWSGSWWE.',
                 'EWWWSGSWWWE',
                 'EWWWWGWWWWE',
                 'GGGGGGGGGGG']
CL_ROBE_BACK = ['..EWWWWWE..',
                '.EWWSWSWWE.',
                'EEWWSWSWWEE',
                'EEWWSWSWWEE',
                '.EWWSWSWWE.',
                '.EWWSWSWWE.',
                'EWWWSWSWWWE',
                'EWWWWWWWWWE',
                'GGGGGGGGGGG']
CL_ROBE_KNEEL_FRONT = ['..EWWGWWE..',
                       '.EWWSGSWWE.',
                       'EEWWSGSWWEE',
                       'EWWWSGSWWWE',
                       'EWWWWGWWWWWE',
                       'GGGGGGGGGGGGG']
CL_ROBE_KNEEL_BACK = ['..EWWWWWE..',
                      '.EWWWWWWWE.',
                      'EEWWWWWWWEE',
                      'EWWWWWWWWWE',
                      'EWWWWWWWWWWE',
                      'GGGGGGGGGGGGG']
SHOES = ['qq...qq']
HAND = ['FF']
CENSER = ['..G..', '.GAG.', 'GAGAG', 'GGGGy', '.yyy.']


def _censer(c, hand, pot_top_centre):
    """A brass censer hanging on a chain from the hand to the pot."""
    c.line(hand, (pot_top_centre[0], pot_top_centre[1] - 1), 'L', outline=False)
    c.stampc(CENSER, pot_top_centre[0], pot_top_centre[1])


def _cleric_standing(c, back, bob=0):
    c.stampc(SHOES, CX, 35)
    c.stampc(CL_ROBE_BACK if back else CL_ROBE_FRONT, CX, 26 + bob)
    c.stampc(CL_HEAD_BACK if back else CL_HEAD_FRONT, CX, 17 + bob)


def _cleric_kneeling(c, back, praying):
    c.stampc(CL_ROBE_KNEEL_BACK if back else CL_ROBE_KNEEL_FRONT, CX, 30)
    head = CL_HEAD_BACK if back else (CL_HEAD_PRAY if praying else CL_HEAD_FRONT)
    c.stampc(head, CX, 21 + (1 if praying else 0))
    if praying and not back:
        c.stamp(['.FF.', 'FFFF'], 18, 31)


def cleric_down():
    """Front view. The censer hangs from her right hand, on our left."""
    frames = []
    for pose in ('idle', 'swing', 'crouch', 'pray', 'shoot'):
        c = Canvas(W, H, PAL_CLERIC)
        if pose == 'idle':
            _cleric_standing(c, False)
            c.stamp(HAND, 13, 29)
            _censer(c, (14, 31), (13, 32))
        elif pose == 'swing':     # censer swung out into the square below
            _cleric_standing(c, False)
            _censer(c, (16, 31), (19, 39))
            c.stamp(HAND, 15, 30)
        elif pose in ('crouch', 'pray'):
            _censer(c, (31, 32), (31, 32))
            _cleric_kneeling(c, False, pose == 'pray')
        else:                     # shoot: her palm thrust out toward us, the holy arrow leaves downward
            _cleric_standing(c, False)
            c.stamp(HAND, 13, 29)
            _censer(c, (14, 31), (13, 32))
            c.stampc(['.FF.', 'FFFF', 'FFFF', '.FF.'], CX, 29)
        frames.append(c.img)
    return frames


def cleric_up():
    """Back view. The censer is on our right."""
    frames = []
    for pose in ('idle', 'swing', 'crouch', 'pray', 'shoot'):
        c = Canvas(W, H, PAL_CLERIC)
        if pose == 'idle':
            _censer(c, (26, 31), (27, 32))
            _cleric_standing(c, True)
            c.stamp(HAND, 25, 29)
        elif pose == 'swing':     # censer swung up into the square above
            _censer(c, (25, 27), (24, 8))
            _cleric_standing(c, True)
            c.stamp(HAND, 24, 26)
        elif pose in ('crouch', 'pray'):
            _censer(c, (9, 32), (9, 32))
            _cleric_kneeling(c, True, pose == 'pray')
        else:                     # shoot: her arm raised straight up, the holy arrow leaves upward
            _censer(c, (26, 31), (27, 32))
            _cleric_standing(c, True)
            c.stamp(['WW'] * 9, 14, 18)
            c.stamp(['FF', 'FF'], 14, 15)
            c.stamp(HAND, 25, 29)
        frames.append(c.img)
    return frames


# ------------------------------------------------------------------------------------------- Elf
PAL_ELF = {'F': '#f2c7a0', 'f': '#c98c66', 'N': '#f48fbf', 'n': '#c0558a', 'V': '#5fbf4a', 'v': '#2f7d34',
           'H': '#6b4423', 'T': '#8a5a2b', 'L': '#c9d1de', 'M': '#eef3fa', 'W': '#f2f2f2'}

ELF_HEAD_FRONT = ['..NNNNNNN..',
                  '.NNNNNNNNN.',
                  '.NNnNNNnNN.',
                  '.NnFFFFFnN.',
                  'FNFKFFFKFNF',
                  '.NFFFFFFFN.',
                  '.NFFFfFFFN.',
                  '.NnFFFFFnN.']
ELF_HEAD_BACK = ['..NNNNNNN..',
                 '.NNNNNNNNN.',
                 '.NNNnNnNNN.',
                 '.NNNNNNNNN.',
                 'FNNNnNnNNNF',
                 '.NNNNNNNNN.',
                 '.NnNNNNNnN.',
                 '.NNnNNNnNN.']
ELF_TORSO_FRONT = ['.VVVVVVV.',
                   'FVVVVVVVF',
                   'FVVvVvVVF',
                   'FvVVVVVvF',
                   '.HHHTHHH.',
                   '.VvvvvvV.']
ELF_TORSO_BACK = ['.VVVVVVV.',
                  'FVVVVVVVF',
                  'FVVVVVVVF',
                  'FvVVVVVvF',
                  '.HHHHHHH.',
                  '.VvvvvvV.']
ELF_LEGS = ['.VV.VV.', '.VV.VV.', '.vv.vv.', '.vv.vv.']


def _elf_body(c, back):
    c.stampc(ELF_LEGS, CX, 32)
    c.stampc(ELF_TORSO_BACK if back else ELF_TORSO_FRONT, CX, 26)
    c.stampc(ELF_HEAD_BACK if back else ELF_HEAD_FRONT, CX, 18)


def _side_bow(c, x, top, bulge_right):
    """A bow held upright at her side: a curved stave with a straight string."""
    s = 1 if bulge_right else -1
    pts = [(x, top), (x + s, top + 1), (x + s, top + 2), (x + 2 * s, top + 3)] + \
          [(x + 2 * s, top + i) for i in range(4, 10)] + \
          [(x + 2 * s, top + 10), (x + s, top + 11), (x + s, top + 12), (x, top + 13)]
    c.line((x, top), (x, top + 13), 'L', outline=False)
    c.dots(pts, 'H', outline=True)


def _flat_bow(c, y, bulge):
    """A bow held flat across her, drawn as an arc from x 12 to 28 that bulges `bulge` (+1 down, -1 up)."""
    arc = [(12, y), (13, y), (14, y + bulge), (15, y + bulge)] + [(x, y + 2 * bulge) for x in range(16, 25)] + \
          [(25, y + bulge), (26, y + bulge), (27, y), (28, y)]
    c.dots(arc, 'H', outline=True)
    return (12, y), (28, y)


def elf_down():
    frames = []
    for pose in ('idle', 'draw'):
        c = Canvas(W, H, PAL_ELF)
        _elf_body(c, False)
        if pose == 'idle':
            _side_bow(c, 27, 22, True)
            c.stamp(['F'], 27, 29)
        else:   # bow flat across her waist, string drawn back to her chest, arrow pointing at the square below
            left, right = _flat_bow(c, 34, 1)
            c.line(left, (20, 29), 'L', outline=False)
            c.line(right, (20, 29), 'L', outline=False)
            c.line((20, 29), (20, 40), 'T', outline=False)
            c.stampc(['MMM', '.M.'], 20, 41)
            c.stamp(['F'], 11, 33); c.stamp(['F'], 28, 33); c.stamp(['FF'], 19, 28)
        frames.append(c.img)
    return frames


def elf_up():
    frames = []
    for pose in ('idle', 'draw'):
        c = Canvas(W, H, PAL_ELF)
        if pose == 'idle':
            _side_bow(c, 13, 22, False)
            _elf_body(c, True)
            c.stamp(['F'], 12, 29)
        else:   # arms raised, bow flat above her head, arrow pointing at the square above
            c.line((15, 27), (13, 15), 'F')
            c.line((25, 27), (27, 15), 'F')
            _elf_body(c, True)
            left, right = _flat_bow(c, 13, -1)
            c.line(left, (20, 17), 'L', outline=False)
            c.line(right, (20, 17), 'L', outline=False)
            c.line((20, 17), (20, 6), 'T', outline=False)
            c.stampc(['.M.', 'MMM'], 20, 4)
            c.stamp(['F'], 12, 13); c.stamp(['F'], 28, 13)
        frames.append(c.img)
    return frames


# ------------------------------------------------------------------------------------------- Pirate
PAL_PIRATE = {'C': '#454b5e', 'D': '#565e70', 'G': '#e0b13a', 'R': '#c23b3b', 'U': '#e0a47c', 'c': '#272b38',
              'q': '#4e331f', 'u': '#a8674a', 'b': '#8a1f2b'}

PI_HEAD_FRONT = ['..RRRRRRR..',
                 '.RRRRbRRRR.',
                 'RRRRRRRRRRR',
                 '.UUUUUUUUU.',
                 '.UUKUUUKUU.',
                 '.UUUUuUUUU.',
                 '.UuqqqqquU.',
                 '..UUuuuUU..',
                 '...UUUUU...']
PI_HEAD_BACK = ['..RRRRRRR..',
                '.RRRRRRRRR.',
                'RRRRRbRRRRR',
                'RRRRbRbRRRR',
                '.UUUUUUUUU.',
                '.UUUUUUUUU.',
                '.UuUUUUUuU.',
                '..UUUUUUU..',
                '...UUUUU...']
PI_KNOT = ['RR', '.R', '.R']
PI_TORSO_FRONT = ['..UUUUUUUUUUU..',
                  '.UUUUUuUuUUUUU.',
                  'UUUuUUUUUUUuUUU',
                  'UUUUuuUuUuuUUUU',
                  'UUUUUUuUuUUUUUU',
                  'UUUUUUuUuUUUUUU',
                  '.UUUUUUuUUUUUU.',
                  '.qqqqqGGGqqqqq.']
PI_TORSO_BACK = ['..UUUUUUUUUUU..',
                 '.UUUuUUUUUuUUU.',
                 'UUUUUuUUUuUUUUU',
                 'UUUUUUuUuUUUUUU',
                 'UUUUUUUuUUUUUUU',
                 'UUUuUUUuUUUuUUU',
                 '.UUUUUUuUUUUUU.',
                 '.qqqqqqqqqqqqq.']
PI_ARM = ['UUU', 'UUU', 'UuU', 'UUU', 'uUU', 'UUU', '.UU']
PI_LEGS = ['.qqqq.qqqq.', '.qqqq.qqqq.', '.qqqq.qqqq.', 'cccc...cccc']
CANNON = ['.CCCCC.', 'CCDDDCC', 'CCCCCCC', 'GGGGGGG'] + ['CCDCCCC'] * 5 + ['GGGGGGG'] + ['CCDCCCC'] * 5 + \
         ['GGGGGGG', 'CcccccC', '.ccccc.']


def _pirate_body(c, back, dy=0):
    c.stampc(PI_LEGS, CX, 32 + dy)
    c.stamp(PI_ARM, 10, 25 + dy); c.stamp(PI_ARM, 27, 25 + dy, mirror=True)
    c.stampc(PI_TORSO_BACK if back else PI_TORSO_FRONT, CX, 24 + dy)
    c.stampc(PI_HEAD_BACK if back else PI_HEAD_FRONT, CX, 16 + dy)


def pirate_down():
    """Front view. The cannon hangs at his right hip (our left) and points at the square below."""
    frames = []
    for pose in ('idle', 'fire'):
        c = Canvas(W, H, PAL_PIRATE)
        dy = 0 if pose == 'idle' else -2     # recoil pushes him back, which is up the screen
        _pirate_body(c, False, dy)
        c.stampc(CANNON, 6, 26 + dy)
        c.stamp(['UU', 'UU'], 8, 30 + dy)
        frames.append(c.img)
    return frames


def pirate_up():
    """Back view. The cannon is at his right hip (our right) and points at the square above."""
    frames = []
    for pose in ('idle', 'fire'):
        c = Canvas(W, H, PAL_PIRATE)
        dy = 0 if pose == 'idle' else 2      # recoil pushes him back, which is down the screen
        _pirate_body(c, True, dy)
        c.stamp(PI_KNOT, 23, 18 + dy)
        c.stampc(CANNON[::-1], 34, 14 + dy)
        c.stamp(['UU', 'UU'], 30, 28 + dy)
        frames.append(c.img)
    return frames
