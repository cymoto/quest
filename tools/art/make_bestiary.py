# Draws the second batch of enemies, the three new bosses and their effects for the Godot game.
# Enemies face left. Normal enemies use 40x30 frames with the feet anchor at x 20, y 29 (like the skeleton).
# Usage: python3 tools/make_bestiary.py <skeleton_sheet_1x.png> <out dir>
import math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from pixel import blank, ellipse, rect, thick_line, polygon, part, paint, shade, OUTLINE, save_sheet
from make_casters import strip_sword

BONE = (233, 227, 203, 255); BSH = (179, 168, 136, 255); EYE = (127, 227, 255, 255)
STEEL = (150, 160, 178, 255); STEELD = (92, 100, 120, 255); STEELL = (206, 214, 228, 255)
PLUME = (196, 52, 52, 255)
WOOD = (138, 90, 43, 255); WOODD = (98, 62, 30, 255); IRON = (70, 72, 84, 255)
SPARK = (255, 214, 90, 255); SPARK2 = (255, 120, 40, 255); WHITE = (255, 255, 255, 255)
GREEN_EYE = (150, 255, 110, 255)
FW, FH = 40, 30
FEET = {'x': 20, 'y': 29, 'note': 'bottom-centre of the frame at the feet line, same as the skeleton'}


def frames_of(sheet, w=FW, h=FH):
    return [sheet.crop((i * w, 0, i * w + w, h)) for i in range(sheet.width // w)]


def sheet_json(frame_names, anims, notes, anchors=None, feet=FEET):
    out = {'facing': 'left', 'kind': 'enemy',
           'frames': [{'index': i, 'name': n} for i, n in enumerate(frame_names)],
           'animations': anims, 'feet_anchor': feet, 'notes': notes}
    if anchors: out['anchors'] = anchors
    return out


def anim(frames, ms=None, loop=False, note=None):
    a = {'frames': frames, 'loop': loop}
    if ms is not None: a['ms_per_frame'] = ms
    if note: a['note'] = note
    return a


def recolor(img, mapping):
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            if px[x, y] in mapping: px[x, y] = mapping[px[x, y]]


def skull_top(frame):
    """The y of the topmost outline pixel above a bone pixel: the top of the skull in a standing frame."""
    px = frame.load()
    for y in range(frame.height):
        for x in range(frame.width):
            if px[x, y] == BONE: return y - 1
    return 0


# ---------------------------------------------------------------- armored skeleton
def armor_frame(frame, dead=False):
    f = frame.copy(); px = f.load()
    if dead:
        recolor(f, {BONE: STEEL, BSH: STEELD})
        return f
    t = skull_top(f)
    for y in range(f.height):
        for x in range(f.width):
            p = px[x, y]
            if p not in (BONE, BSH): continue
            dy = y - t
            if dy <= 3: px[x, y] = STEELL if dy <= 1 else STEEL          # helmet
            elif dy == 4: px[x, y] = STEELD                                # visor line
            elif 10 <= dy <= 14: px[x, y] = STEEL if p == BONE else STEELD  # breastplate
            elif dy >= 17: px[x, y] = STEELD                               # greaves
    xs = [x for x in range(f.width) if px[x, t + 1] == STEELL]
    if xs:
        cx = (min(xs) + max(xs)) // 2 + 1
        part(f, {(cx, t - 1), (cx + 1, t - 1), (cx + 1, t - 2), (cx + 2, t - 2), (cx + 3, t - 1)}, PLUME)
    recolor(f, {EYE: (255, 150, 60, 255)})
    return f


def armored(skel):
    fr = frames_of(skel)
    return [armor_frame(fr[i], dead=(i == 4)) for i in range(5)]


# ---------------------------------------------------------------- powder keg skeleton
def keg(img, x, y, lit, phase):
    """A powder keg with its top-left corner at x, y (8x7) and a fuse on top."""
    body = rect(x, y, x + 7, y + 6)
    part(img, body, WOOD)
    paint(img, rect(x, y + 1, x + 7, y + 1) | rect(x, y + 5, x + 7, y + 5), IRON)
    paint(img, rect(x + 6, y, x + 7, y + 6), WOODD)
    paint(img, {(x + 2, y + 3), (x + 3, y + 3)}, (40, 40, 40, 255))  # the X mark
    fx, fy = x + 3, y - 1
    paint(img, {(fx, fy), (fx + 1, fy - 1)}, (60, 50, 40, 255))
    if lit:
        sp = {(fx + 1, fy - 2), (fx + 2, fy - 3), (fx, fy - 3), (fx + 2, fy - 1)} if phase else {(fx + 1, fy - 2), (fx + 1, fy - 3), (fx + 3, fy - 2)}
        paint(img, sp, SPARK if phase else SPARK2)
        paint(img, {(fx + 1, fy - 2)}, WHITE)


def keg_frames(skel):
    fr = [strip_sword(f) for f in frames_of(skel)]
    out = []
    for i, (src, lit, ph, raise_) in enumerate([(0, False, 0, 0), (1, False, 0, 0), (0, True, 0, 3), (1, True, 1, 3)]):
        f = fr[src].copy(); t = skull_top(f)
        keg(f, 9, t + 9 - raise_, lit, ph)
        out.append(f)
    out.append(fr[4].copy())
    return out


# ---------------------------------------------------------------- bone hound
def hound(pose):
    """A skeletal hound facing left. pose: run1, run2, leap, bite, dead."""
    img = blank(FW, FH)
    lift = {'run1': 0, 'run2': 1, 'leap': -5, 'bite': 0, 'dead': 0}[pose]
    by = 21 + lift
    if pose == 'dead':
        bones = thick_line((10, 27), (30, 27), 1.2) | ellipse(12, 25.5, 3, 2.2)
        part(img, bones, BONE)
        paint(img, {(11, 25)}, OUTLINE); paint(img, rect(16, 26, 28, 26), BSH)
        for x in (17, 20, 23, 26): paint(img, {(x, 25), (x, 26)}, OUTLINE)
        return img
    legs = {'run1': [((14, by + 2), (11, 28)), ((17, by + 2), (19, 28)), ((25, by + 2), (23, 28)), ((28, by + 2), (31, 28))],
            'run2': [((14, by + 2), (16, 28)), ((17, by + 2), (14, 28)), ((25, by + 2), (28, 28)), ((28, by + 2), (25, 28))],
            'leap': [((14, by + 2), (9, by + 5)), ((17, by + 2), (12, by + 6)), ((25, by + 2), (30, by + 6)), ((28, by + 2), (33, by + 5))],
            'bite': [((13, by + 2), (10, 28)), ((16, by + 2), (14, 28)), ((25, by + 2), (26, 28)), ((28, by + 2), (31, 28))]}[pose]
    for a, b in legs[2:]: part(img, thick_line(a, b, 0.5), BSH)
    spine = thick_line((15, by), (29, by - 1), 0.7)
    ribs = set()
    for x in range(17, 26, 2): ribs |= thick_line((x, by), (x - 1, by + 3), 0.4)
    tail = thick_line((29, by - 1), (34, by - 5 + (1 if pose == 'run2' else 0)), 0.5)
    part(img, spine | ribs | tail, BONE)
    for x in range(17, 26, 2): paint(img, {(x - 1, by + 2)}, BSH)
    for a, b in legs[:2]: part(img, thick_line(a, b, 0.5), BONE)
    hx, hy = (9, by - 3) if pose != 'bite' else (7, by - 1)
    skull = ellipse(hx + 3, hy + 1, 3.2, 2.4)
    snout = rect(hx - 3, hy + 1, hx + 1, hy + 2)
    jaw_open = pose in ('bite', 'leap')
    jaw = rect(hx - 2, hy + 4, hx + 2, hy + 4) if jaw_open else rect(hx - 2, hy + 3, hx + 1, hy + 3)
    ear = {(hx + 4, hy - 2), (hx + 5, hy - 3), (hx + 5, hy - 2)}
    part(img, skull | snout | ear, BONE)
    part(img, jaw, BSH)
    paint(img, {(hx + 1, hy), (hx + 2, hy)}, OUTLINE)
    paint(img, {(hx + 2, hy)}, GREEN_EYE)
    teeth = {(hx - 2, hy + 3), (hx, hy + 3)} if jaw_open else {(hx - 2, hy + 3)}
    paint(img, teeth, WHITE)
    paint(img, {(hx + 1, hy + 2)}, OUTLINE)
    return img


def hound_frames():
    return [hound(p) for p in ('run1', 'run2', 'leap', 'bite', 'dead')]


def preview(frames, w, h, path, scale=6):
    bg = Image.new('RGBA', (w * len(frames), h), (52, 58, 70, 255))
    for i, f in enumerate(frames): bg.alpha_composite(f, (i * w, 0))
    bg.resize((bg.width * scale, bg.height * scale), Image.NEAREST).save(path)


# ---------------------------------------------------------------- wraith
GHOST = (170, 232, 224, 235); GHOSTD = (96, 170, 170, 225); GHOSTL = (230, 255, 250, 245)
VOID = (20, 26, 40, 255); WEYE = (190, 255, 250, 255)


def wraith(pose):
    """A hooded ghost that floats a little above the floor. pose: float1, float2, windup, strike, dead."""
    img = blank(FW, FH)
    if pose == 'dead':
        for i, (x, y) in enumerate([(14, 25), (19, 21), (24, 24), (28, 19), (17, 16)]):
            part(img, ellipse(x, y, 1.6 - i * 0.15, 1.2), GHOST, outline=False)
            paint(img, {(x, y)}, GHOSTL)
        return img
    bob = {'float1': 0, 'float2': -1, 'windup': -1, 'strike': 0}[pose]
    sway = 1 if pose == 'float2' else 0
    body = polygon([(15, 12 + bob), (25, 11 + bob), (27, 19 + bob), (29, 24 + bob), (26 + sway, 26), (24, 24 + bob),
                    (22 - sway, 27), (19, 24 + bob), (16, 26), (15, 20 + bob)])
    hood = ellipse(20, 12 + bob, 5, 4.5)
    part(img, body | hood, GHOST)
    paint(img, {(x, y) for (x, y) in body if x >= 24}, GHOSTD)
    face = ellipse(18.5, 13 + bob, 2.6, 2.8)
    paint(img, face, VOID)
    paint(img, {(17, 13 + bob), (20, 13 + bob)}, WEYE)
    arm = {'float1': ((17, 18 + bob), (13, 21 + bob)), 'float2': ((17, 18 + bob), (13, 20 + bob)),
           'windup': ((19, 17 + bob), (23, 12 + bob)), 'strike': ((16, 17 + bob), (9, 17 + bob))}[pose]
    part(img, thick_line(arm[0], arm[1], 0.8), GHOSTL)
    hx, hy = arm[1]
    d = -1 if pose != 'windup' else 1
    paint(img, {(hx + d, hy - 1), (hx + d, hy + 1), (hx + 2 * d, hy)}, WHITE)  # claws
    for x, y in [(16, 22 + bob), (25, 15 + bob)]: paint(img, {(x, y)}, GHOSTL)
    return img


def wraith_frames():
    return [wraith(p) for p in ('float1', 'float2', 'windup', 'strike', 'dead')]


# ---------------------------------------------------------------- bog slime and slimeling
SLIME = (110, 196, 84, 230); SLIMED = (66, 140, 60, 235); SLIMEL = (196, 244, 150, 245)


def slime(pose, small=False):
    """A wobbling bog slime (with a skull floating inside, unless small). pose: idle1, idle2, windup, strike, dead."""
    img = blank(FW, FH)
    k = 0.6 if small else 1.0
    rx, ry, cx = {'idle1': (8, 6, 20), 'idle2': (7, 7, 20), 'windup': (7, 7.5, 22), 'strike': (10, 5, 17),
                  'dead': (11, 2, 20)}[pose]
    rx, ry = rx * k, ry * k
    cy = 29 - ry
    blob = ellipse(cx, cy, rx, ry) | rect(int(cx - rx + 1), 27, int(cx + rx - 1), 28)
    part(img, blob, SLIME)
    paint(img, {(x, y) for (x, y) in blob if y >= cy + ry * 0.5 or x >= cx + rx * 0.6}, SLIMED)
    paint(img, {(int(cx - rx * 0.5), int(cy - ry * 0.55)), (int(cx - rx * 0.5) + 1, int(cy - ry * 0.55))}, SLIMEL)
    if pose != 'dead':
        if not small:
            sk = ellipse(cx + 2, cy + 1, 2, 1.6)
            paint(img, sk, (220, 226, 190, 255)); paint(img, {(int(cx + 1), int(cy + 1))}, SLIMED)
        ey = int(cy - ry * 0.3)
        ex = int(cx - rx * 0.45)
        paint(img, {(ex, ey), (ex + 3, ey)} if not small else {(ex, ey), (ex + 2, ey)}, OUTLINE)
        if pose == 'strike': paint(img, {(ex - 1, ey + 2), (ex, ey + 2), (ex + 1, ey + 2)}, OUTLINE)
        for bx, by in [(cx + rx * 0.3, cy - ry * 0.6), (cx + rx * 0.1, cy + ry * 0.1)]:
            paint(img, {(int(bx), int(by))}, SLIMEL)
    return img


def slime_frames(small=False):
    return [slime(p, small) for p in ('idle1', 'idle2', 'windup', 'strike', 'dead')]


# ---------------------------------------------------------------- grave worm
DIRT = (110, 82, 58, 255); DIRTD = (74, 54, 40, 255); DIRTL = (150, 116, 84, 255)
WORM = (214, 170, 160, 255); WORMD = (160, 112, 108, 255); MAW = (120, 30, 40, 255)


def mound(img, wobble):
    m = ellipse(20, 28, 8, 3)
    part(img, m, DIRT)
    paint(img, {(x, y) for (x, y) in m if y >= 28}, DIRTD)
    for x, y in [(15, 26 + wobble), (23, 25), (26, 27 - wobble)]: part(img, {(x, y)}, DIRTL)
    paint(img, {(18, 26), (21, 26 - wobble)}, BONE)  # bits of bone in the dirt


def worm_body(img, top, lean):
    """Segmented worm rising from the ground to a head at `top`, leaning left by `lean` pixels."""
    pts = []
    for i in range(7):
        t = i / 6
        y = 28 - (28 - top) * t
        x = 22 - lean * t * t
        pts.append((x, y))
    for i, (x, y) in enumerate(pts):
        r = 3.0 - i * 0.15
        part(img, ellipse(x, y, r, 2.2), WORM if i % 2 else WORMD)
    return pts[-1]


def worm_head(img, x, y, open_):
    head = ellipse(x, y, 3.2, 3)
    part(img, head, WORM)
    mx = int(x - 2)
    if open_:
        paint(img, rect(mx - 1, int(y) - 1, mx + 1, int(y) + 2), MAW)
        paint(img, {(mx - 1, int(y) - 1), (mx - 1, int(y) + 2), (mx + 1, int(y) - 1), (mx + 1, int(y) + 2)}, WHITE)
    else:
        paint(img, rect(mx, int(y), mx + 1, int(y)), MAW)
        paint(img, {(mx, int(y) - 1)}, WHITE)
    paint(img, {(int(x) + 1, int(y) - 2)}, OUTLINE)


def worm(pose):
    """pose: burrow1, burrow2, erupt, idle, bite_windup, bite, dead."""
    img = blank(FW, FH)
    if pose in ('burrow1', 'burrow2'):
        mound(img, 0 if pose == 'burrow1' else 1)
        return img
    if pose == 'dead':
        for i in range(6): part(img, ellipse(10 + i * 4, 27, 2.6, 1.8), WORM if i % 2 else WORMD)
        mound(img, 0)
        return img
    top, lean, open_ = {'erupt': (14, 2, True), 'idle': (12, 3, False), 'bite_windup': (11, -2, True), 'bite': (16, 9, True)}[pose]
    hx, hy = worm_body(img, top, lean)
    worm_head(img, hx, hy, open_)
    mound(img, 0)
    if pose == 'erupt':
        for x, y in [(11, 20), (13, 15), (29, 18), (27, 13), (17, 11)]: part(img, {(x, y)}, DIRTL)
    return img


def worm_frames():
    return [worm(p) for p in ('burrow1', 'burrow2', 'erupt', 'idle', 'bite_windup', 'bite', 'dead')]


# ---------------------------------------------------------------- soul crystal (the lich's shield)
CRYS = (176, 120, 255, 235); CRYSD = (112, 64, 196, 240); CRYSL = (236, 214, 255, 255)


def crystal(pose):
    """pose: idle1, idle2, cracked, dead."""
    img = blank(FW, FH)
    plinth = polygon([(14, 29), (26, 29), (24, 25), (16, 25)])
    part(img, plinth, BSH)
    paint(img, rect(15, 26, 25, 26), BONE)
    if pose == 'dead':
        for x, y in [(15, 23), (19, 24), (23, 23), (25, 24)]: part(img, {(x, y), (x + 1, y)}, CRYSD)
        return img
    lift = -1 if pose == 'idle2' else 0
    gem = polygon([(20, 6 + lift), (25, 13 + lift), (22, 22 + lift), (18, 22 + lift), (15, 13 + lift)])
    part(img, gem, CRYS)
    paint(img, {(x, y) for (x, y) in gem if x >= 21}, CRYSD)
    paint(img, {(18, 11 + lift), (18, 12 + lift), (19, 10 + lift)}, CRYSL)
    if pose == 'idle2': paint(img, {(20, 14 + lift), (19, 15 + lift), (21, 15 + lift), (20, 16 + lift)}, WHITE)
    if pose == 'cracked':
        paint(img, {(20, 9), (19, 11), (21, 13), (20, 15), (22, 17), (18, 18)}, OUTLINE)
    return img


def crystal_frames():
    return [crystal(p) for p in ('idle1', 'idle2', 'cracked', 'dead')]


# ---------------------------------------------------------------- bosses: 40x30 sheets drawn at 2x, like skeleton_boss
GOLD = (240, 196, 72, 255); GOLDD = (176, 128, 40, 255)
GOWN = (60, 40, 92, 255); GOWND = (38, 24, 60, 255); FROST = (150, 230, 255, 255); FROSTL = (235, 252, 255, 255)


def lich(pose):
    """Lady Marrow, the bone lich: a floating skeletal queen with a crown of bone spikes and a frost staff.
    pose: idle1, idle2, cast_windup, cast, teleport, dead."""
    img = blank(FW, FH)
    if pose == 'dead':
        part(img, polygon([(10, 29), (30, 29), (27, 25), (13, 25)]), GOWN)
        part(img, ellipse(14, 25, 2.5, 2), BONE)
        part(img, {(24, 23), (25, 22), (26, 23)}, BONE)
        part(img, thick_line((17, 27), (31, 24), 0.5), WOOD)
        return img
    bob = {'idle1': 0, 'idle2': -1, 'cast_windup': -1, 'cast': 0, 'teleport': 0}[pose]
    gown = polygon([(16, 14 + bob), (24, 14 + bob), (27, 25 + bob), (25, 27 + bob), (22, 25 + bob), (19, 27 + bob),
                    (16, 25 + bob), (13, 26 + bob)])
    part(img, gown, GOWN)
    paint(img, {(x, y) for (x, y) in gown if x >= 22}, GOWND)
    paint(img, {(x, y) for (x, y) in gown if y in (21 + bob, 22 + bob) and x % 2}, FROST)
    ribs = rect(18, 15 + bob, 21, 18 + bob)
    paint(img, ribs, BONE); paint(img, {(18, 16 + bob), (20, 16 + bob), (18, 18 + bob), (20, 18 + bob)}, BSH)
    skull = ellipse(19.5, 10 + bob, 3.5, 3.2)
    part(img, skull, BONE)
    paint(img, {(18, 10 + bob), (17, 10 + bob)}, OUTLINE); paint(img, {(17, 10 + bob)}, FROST)
    paint(img, {(18, 12 + bob), (20, 12 + bob)}, OUTLINE)
    crown = {(16, 6 + bob), (16, 5 + bob), (18, 6 + bob), (18, 4 + bob), (18, 5 + bob), (20, 6 + bob), (20, 3 + bob),
             (20, 4 + bob), (20, 5 + bob), (22, 6 + bob), (22, 4 + bob), (22, 5 + bob), (23, 6 + bob), (23, 5 + bob)}
    part(img, crown, BONE)
    paint(img, {(20, 5 + bob)}, CRYS)
    hair = polygon([(22, 8 + bob), (25, 9 + bob), (26, 16 + bob), (23, 14 + bob)])
    part(img, hair, (210, 220, 236, 255))
    staff_top = {'idle1': (12, 8), 'idle2': (12, 7), 'cast_windup': (16, 2), 'cast': (8, 9), 'teleport': (12, 8)}[pose]
    bottom = (14, 26 + bob) if pose != 'cast' else (16, 24 + bob)
    part(img, thick_line(bottom, (staff_top[0], staff_top[1] + bob), 0.5), WOOD)
    tx, ty = staff_top[0], staff_top[1] + bob
    gem = {(tx, ty - 2), (tx - 1, ty - 1), (tx, ty - 1), (tx + 1, ty - 1), (tx, ty), (tx - 1, ty), (tx + 1, ty), (tx, ty + 1)}
    part(img, gem, FROSTL if pose in ('cast_windup', 'cast') else FROST)
    hand = (bottom[0] + (tx - bottom[0]) * 6 // 10, bottom[1] + (ty - bottom[1]) * 6 // 10)
    paint(img, {hand}, BONE)
    if pose == 'cast':
        for i in range(4): paint(img, {(tx - 3 - i * 2, ty), (tx - 3 - i * 2, ty - 1 + i % 2)}, FROSTL)
    if pose == 'teleport':
        px = img.load()
        for y in range(FH):
            for x in range(FW):
                if px[x, y][3] and (x + y) % 3 == 0: px[x, y] = (0, 0, 0, 0)
                elif px[x, y][3] and (x * 7 + y * 3) % 5 == 0: px[x, y] = CRYSL
    return img


def lich_frames():
    return [lich(p) for p in ('idle1', 'idle2', 'cast_windup', 'cast', 'teleport', 'dead')]


COAT = (40, 70, 86, 230); COATD = (26, 46, 58, 235); SKIN = (150, 220, 200, 235); SKIND = (96, 160, 150, 235)
HAT = (30, 32, 44, 255); WEED = (70, 130, 70, 255)


def admiral(pose):
    """The Grave Admiral: a drowned ghost captain with a tricorn hat, a long coat, a cutlass and a chained anchor.
    pose: walk1, walk2, throw_windup, throw, signal, dead."""
    img = blank(FW, FH)
    if pose == 'dead':
        part(img, polygon([(11, 29), (29, 29), (27, 25), (13, 25)]), COAT)
        part(img, polygon([(23, 24), (31, 24), (29, 21), (25, 21)]), HAT)
        paint(img, rect(24, 23, 30, 23), GOLD)
        for i, (x, y) in enumerate([(15, 21), (19, 18), (13, 16)]): part(img, ellipse(x, y, 1.3, 1), SKIN, outline=False)
        return img
    step = {'walk1': 0, 'walk2': 1, 'throw_windup': 0, 'throw': 0, 'signal': 0}[pose]
    legs = [((18, 23), (17 - step, 28)), ((22, 23), (23 + step, 28))]
    for a, b in legs: part(img, thick_line(a, b, 0.8), COATD)
    paint(img, {(16 - step, 28), (17 - step, 28), (23 + step, 28), (24 + step, 28)}, HAT)
    coat = polygon([(15, 14), (25, 14), (27, 25), (23, 24), (21, 26), (17, 24), (14, 25)])
    part(img, coat, COAT)
    paint(img, {(x, y) for (x, y) in coat if x >= 23}, COATD)
    paint(img, {(16, y) for y in range(15, 24, 2)}, GOLD)
    head = ellipse(19, 11, 3.2, 3)
    part(img, head, SKIN)
    paint(img, {(17, 10), (19, 10)}, OUTLINE); paint(img, {(17, 10)}, FROSTL)
    beard = polygon([(16, 12), (21, 12), (20, 16), (17, 16)])
    part(img, beard, WEED); paint(img, {(18, 15), (19, 14)}, (40, 90, 50, 255))
    hat = polygon([(13, 8), (26, 7), (24, 4), (20, 2), (16, 4)])
    part(img, hat, HAT)
    paint(img, rect(14, 7, 25, 7), GOLD)
    paint(img, {(19, 4), (20, 4)}, BONE)  # skull badge
    # cutlass arm
    s_hand, s_tip = {'walk1': ((15, 19), (10, 17)), 'walk2': ((15, 19), (10, 18)), 'throw_windup': ((15, 19), (10, 17)),
                     'throw': ((15, 19), (11, 16)), 'signal': ((16, 16), (13, 4))}[pose]
    part(img, thick_line(s_hand, s_tip, 0.4), STEELL)
    paint(img, {s_hand}, GOLD)
    # anchor arm (behind, right side)
    if pose == 'throw_windup': ax, ay = 29, 7
    elif pose == 'throw': ax, ay = 6, 20
    else: ax, ay = 27, 21
    part(img, thick_line((24, 17), (ax, ay), 0.4), IRON)
    anchor = {(ax, ay), (ax, ay + 1), (ax, ay + 2), (ax - 1, ay + 3), (ax + 1, ay + 3), (ax - 2, ay + 2), (ax + 2, ay + 2),
              (ax - 1, ay), (ax + 1, ay)}
    part(img, anchor, STEELD)
    return img


def admiral_frames():
    return [admiral(p) for p in ('walk1', 'walk2', 'throw_windup', 'throw', 'signal', 'dead')]


TROLL = (120, 128, 112, 255); TROLLD = (82, 90, 78, 255); TROLLL = (162, 170, 150, 255)
MOSS = (92, 130, 60, 255); FUR = (120, 84, 54, 255); FURD = (84, 56, 36, 255); STONE = (130, 130, 140, 255)


def troll_king(pose):
    """Bragga the Mountain King: a huge crowned troll with a fur cape and a stone hammer.
    pose: walk1, walk2, slam_windup, slam, throw, roar, dead."""
    img = blank(FW, FH)
    if pose == 'dead':
        body = ellipse(21, 25.5, 11, 3.6)
        part(img, body, TROLL); paint(img, {(x, y) for (x, y) in body if y >= 27}, TROLLD)
        part(img, ellipse(9, 24, 3, 2.5), TROLL)
        part(img, {(7, 21), (8, 21), (9, 20), (10, 21), (11, 21)}, GOLD)
        part(img, rect(27, 26, 34, 28), STONE)
        return img
    step = {'walk1': 0, 'walk2': 1}.get(pose, 0)
    for a, b in [((17, 23), (15 - step, 28)), ((24, 23), (25 + step, 28))]:
        part(img, thick_line(a, b, 1.6), TROLLD)
    cape = polygon([(18, 11), (29, 11), (31, 25), (24, 24)])
    part(img, cape, FUR); paint(img, {(x, y) for (x, y) in cape if x >= 28}, FURD)
    body = ellipse(20, 17, 8, 7)
    part(img, body, TROLL)
    paint(img, {(x, y) for (x, y) in body if (x - 20) + (y - 17) > 6}, TROLLD)
    paint(img, rect(14, 22, 25, 23), FURD)  # belt
    paint(img, {(19, 22), (20, 22)}, GOLD)
    head = ellipse(15, 9.5, 4.2, 3.6)
    part(img, head, TROLL)
    paint(img, {(12, 12), (13, 13), (14, 13), (15, 13), (16, 12)}, MOSS)  # mossy beard
    paint(img, {(12, 9), (14, 9)}, OUTLINE); paint(img, {(12, 9)}, (255, 200, 80, 255))
    paint(img, {(11, 10)}, TROLLD)  # nose
    if pose == 'roar': paint(img, rect(12, 11, 14, 12), MAW); paint(img, {(12, 11), (14, 11)}, WHITE)
    else: paint(img, {(11, 11), (13, 11)}, WHITE)  # tusks
    crown = {(12, 5), (13, 5), (14, 5), (15, 5), (16, 5), (17, 5), (12, 4), (14, 3), (14, 4), (17, 4), (16, 3)}
    part(img, crown, GOLD); paint(img, {(14, 5)}, PLUME)
    # hammer: handle from hand to head; head is a stone block
    hand, top = {'walk1': ((11, 19), (5, 9)), 'walk2': ((11, 20), (5, 10)), 'slam_windup': ((15, 12), (24, 2)),
                 'slam': ((9, 21), (2, 24)), 'throw': ((10, 20), (6, 27)), 'roar': ((10, 19), (6, 27))}[pose]
    part(img, thick_line(hand, top, 0.6), WOOD)
    dx, dy = top[0] - hand[0], top[1] - hand[1]
    n = math.hypot(dx, dy); ux, uy = dx / n, dy / n
    blk = polygon([(top[0] - uy * 3 - ux, top[1] + ux * 3 - uy), (top[0] + uy * 3 - ux, top[1] - ux * 3 - uy),
                   (top[0] + uy * 3 + ux * 3, top[1] - ux * 3 + uy * 3), (top[0] - uy * 3 + ux * 3, top[1] + ux * 3 + uy * 3)])
    part(img, blk, STONE)
    part(img, ellipse(hand[0], hand[1], 1.6, 1.6), TROLLL)
    if pose == 'throw':
        part(img, ellipse(24, 6, 3.5, 3), STONE); paint(img, {(23, 5), (25, 7)}, (100, 100, 110, 255))
        part(img, thick_line((22, 12), (24, 9), 1.2), TROLLL)
    if pose == 'roar':
        part(img, thick_line((24, 13), (28, 6), 1.2), TROLLL)
    if pose == 'slam':
        for x, y in [(1, 27), (4, 26), (8, 27)]: paint(img, {(x, y)}, DIRTL)
    return img


def troll_king_frames():
    return [troll_king(p) for p in ('walk1', 'walk2', 'slam_windup', 'slam', 'throw', 'roar', 'dead')]


# ---------------------------------------------------------------- effects
def danger_tile(bright):
    """A warning square (40x32, one grid square at 1x): red corners and hatching where an attack will land."""
    img = blank(40, 32)
    a = 150 if bright else 90
    for y in range(1, 31):
        for x in range(1, 39):
            if (x + y) % 6 == 0: paint(img, {(x, y)}, (230, 60, 50, a))
    red = (255, 90, 70, 255) if bright else (220, 60, 50, 230)
    for cx, cy, dx, dy in [(0, 0, 1, 1), (39, 0, -1, 1), (0, 31, 1, -1), (39, 31, -1, -1)]:
        paint(img, {(cx + dx * i, cy) for i in range(7)} | {(cx, cy + dy * i) for i in range(6)}, red)
    return img


def explosion(i):
    """5 frames of 32x32: flash, fireball, smoke."""
    img = blank(32, 32)
    r = [5, 9, 12, 13, 13][i]
    rnd = random.Random(40 + i)
    cols = [[WHITE, SPARK], [SPARK, SPARK2], [SPARK2, (200, 60, 30, 255)], [(120, 110, 110, 230), (80, 74, 74, 220)],
            [(110, 104, 104, 140), (80, 74, 74, 110)]][i]
    blob = set()
    for _ in range(7):
        a = rnd.random() * 6.28; d = rnd.random() * r * 0.5
        blob |= ellipse(16 + math.cos(a) * d, 17 + math.sin(a) * d, r * 0.6, r * 0.55)
    paint(img, blob, cols[1])
    paint(img, {(x, y) for (x, y) in blob if math.hypot(x - 15, y - 15) < r * 0.55}, cols[0])
    if i == 1:
        for a in range(8):
            ang = a * 0.785
            paint(img, {(int(16 + math.cos(ang) * (r + 2)), int(17 + math.sin(ang) * (r + 2)))}, SPARK)
    return img


def anchor_sprite():
    img = blank(11, 13)
    shape = rect(5, 1, 5, 10) | rect(3, 3, 7, 3) | {(1, 8), (1, 9), (2, 10), (3, 11), (4, 11), (6, 11), (7, 11), (8, 10),
                                                    (9, 9), (9, 8), (0, 7), (10, 7)}
    ring = {(4, 0), (6, 0), (4, 1), (6, 1)} - {(5, 1)}
    part(img, shape | ring, STEELD)
    paint(img, {(5, 2), (5, 4)}, STEEL)
    return img


def chain_link():
    img = blank(5, 3)
    paint(img, {(0, 1), (1, 0), (2, 0), (3, 0), (4, 1), (1, 2), (2, 2), (3, 2)}, IRON)
    paint(img, {(1, 0), (2, 0)}, STEEL)
    return img


def frost_beam(i):
    """A 40x12 tile of the lich's frost beam; repeat it along the row. 3 frames that flicker."""
    img = blank(40, 12)
    for x in range(40):
        w = 2 + ((x * 3 + i * 5) % 7 > 4)
        for y in range(6 - w, 6 + w):
            paint(img, {(x, y)}, FROSTL if abs(y - 5.5) < 1.2 else FROST)
        if (x + i * 4) % 9 == 0: paint(img, {(x, 6 - w - 1), (x, 6 + w)}, FROSTL)
    return img


def tide_wave(phase, h=192):
    """The Grave Admiral's tide: a wall of grey-green sea water, front edge on the left (it moves right to left)."""
    W = 24; img = blank(W, h)
    for y in range(h):
        ex = 3 + round(1.5 * math.sin(y * 0.13 + phase) + 0.8 * math.sin(y * 0.37 - phase))
        for x in range(ex, W):
            d = x - ex
            if d < 2: c = (236, 250, 246, 255)
            elif d < 5: c = (140, 210, 200, 240)
            elif d < 10: c = (70, 150, 150, 210)
            else: c = (40, 100, 110, max(0, 190 - (d - 10) * 16))
            if c[3] <= 0: break
            if d > 11 and (x + y) % 2: continue
            paint(img, {(x, y)}, c)
    return img


def rubble():
    """A pile of rubble that fills one square (32x22, feet anchor x 16, y 21)."""
    img = blank(32, 22)
    for (x, y, rx, ry) in [(9, 16, 6, 5), (22, 16, 7, 5), (15, 9, 6, 5), (25, 8, 3, 3)]:
        b = ellipse(x, y, rx, ry)
        part(img, b, STONE)
        paint(img, {(px_, py) for (px_, py) in b if (px_ - x) + (py - y) > rx * 0.5}, (96, 96, 108, 255))
        paint(img, {(x - 2, y - 2)}, (178, 178, 188, 255))
    return img


# ---------------------------------------------------------------- writing everything
def enemy_specs(skel):
    walk5 = ['walk_1', 'walk_2', 'attack_windup', 'attack_strike', 'dead']
    melee = {'walk': anim([0, 1], loop=True), 'windup': anim([2]), 'attack': anim([2, 3, 0], [150, 150, 100]),
             'death': anim([4], note='hold, then fade out over 0.5 s')}
    return [
        ('armored_skeleton', armored(skel), walk5, melee,
         'Armored skeleton: the skeleton in steel plate with a red plume. Takes reduced damage (PLAN 6.2).', None),
        ('bone_hound', hound_frames(), ['run_1', 'run_2', 'leap', 'bite', 'dead'],
         {'walk': anim([0, 1], [90, 90], True, 'running'), 'leap': anim([2], note='held while it jumps over a hero'),
          'attack': anim([3, 0], [160, 100]), 'death': anim([4])},
         'Bone hound: a skeletal dog with green eyes. Runs fast and leaps over the first hero in its way (PLAN 6.2).', None),
        ('powder_keg', keg_frames(skel), ['walk_1', 'walk_2', 'fuse_1', 'fuse_2', 'dead'],
         {'walk': anim([0, 1], loop=True), 'fuse': anim([2, 3], [90, 90], True, 'while the fuse burns; then play effects/explosion'),
          'windup': anim([2, 3], [90, 90], True, 'same as fuse, for screens that hold windup'),
          'death': anim([4])},
         'Powder keg skeleton: carries a lit keg toward the heroes and explodes (PLAN 6.2).',
         {'fuse': {'frame': 'fuse_1', 'x': 13, 'y': 12, 'note': 'fuse tip, for spark particles (about where the keg sits in frames 2 and 3)'}}),
        ('wraith', wraith_frames(), ['float_1', 'float_2', 'attack_windup', 'attack_strike', 'dead'],
         {'walk': anim([0, 1], [220, 220], True, 'floating'), 'windup': anim([2]), 'attack': anim([2, 3, 0], [150, 150, 100]),
          'death': anim([4], note='fade out over 0.6 s while drifting up')},
         'Wraith: a hooded ghost. While faded, draw it at about 35% opacity with a slow wobble (PLAN 6.2). Colours are already slightly see-through.', None),
        ('bog_slime', slime_frames(), ['idle_1', 'idle_2', 'attack_windup', 'attack_strike', 'dead'],
         {'walk': anim([0, 1], [260, 260], True, 'oozing along'), 'windup': anim([2]), 'attack': anim([2, 3, 0], [150, 150, 120]),
          'death': anim([4], note='hold, then the two slimelings pop out')},
         'Bog slime: a big green slime with a skull floating inside. Splits into two slimelings when it dies (PLAN 6.2).', None),
        ('slimeling', slime_frames(True), ['idle_1', 'idle_2', 'attack_windup', 'attack_strike', 'dead'],
         {'walk': anim([0, 1], [200, 200], True, 'hopping along'), 'windup': anim([2]), 'attack': anim([2, 3, 0], [120, 120, 100]),
          'death': anim([4])},
         'Slimeling: the small slime a bog slime splits into.', None),
        ('grave_worm', worm_frames(), ['burrow_1', 'burrow_2', 'erupt', 'idle', 'bite_windup', 'bite', 'dead'],
         {'walk': anim([0, 1], [160, 160], True, 'burrowed, moving underground: only the dirt mound shows'),
          'erupt': anim([2, 3], [250, 150], note='bursting out in front of a hero'), 'idle': anim([3], loop=True),
          'attack': anim([4, 5, 3], [200, 150, 120]), 'death': anim([6])},
         'Grave worm: a pale burrowing worm. Travels underground as a mound, then erupts in front of a hero (PLAN 6.2).', None),
        ('soul_crystal', crystal_frames(), ['idle_1', 'idle_2', 'cracked', 'dead'],
         {'walk': anim([0, 1], [400, 400], True, 'resting glow (named walk because the combat screen rests on walk; it never moves)'), 'hurt': anim([2], note='show below half HP'), 'death': anim([3])},
         "Soul crystal: the bone lich's shield anchor, a violet crystal on a bone plinth. Never moves (PLAN 6.8).", None),
    ]


def boss_specs():
    boss_note = ' Drawn at 2x like skeleton_boss while still using one square for the rules.'
    return [
        ('bone_lich', lich_frames(), ['idle_1', 'idle_2', 'cast_windup', 'cast', 'teleport', 'dead'],
         {'walk': anim([0, 1], [300, 300], True, 'hovering'), 'cast': anim([2, 3, 0], [400, 300, 150]),
          'windup': anim([2]),
          'teleport': anim([4], note='fade out, move, fade in at the new square'), 'death': anim([5])},
         'The bone lich: a floating skeletal queen with a bone crown and a frost staff (PLAN 6.8). Named after the run\'s villain (Lady Marrow or Mother Ossuary).' + boss_note,
         {'staff_gem': {'frame': 'cast', 'x': 8, 'y': 9, 'note': 'where the frost beam starts'}}),
        ('grave_admiral', admiral_frames(), ['walk_1', 'walk_2', 'throw_windup', 'throw', 'signal', 'dead'],
         {'walk': anim([0, 1], loop=True), 'throw': anim([2, 3, 0], [400, 250, 150], note='anchor throw'),
          'attack': anim([2, 3, 0], [300, 150, 100], note='cutlass swing'),
          'signal': anim([4], note='raises his cutlass to call the broadside'), 'death': anim([5])},
         'The Grave Admiral: a drowned ghost captain with a tricorn hat, a cutlass and a chained anchor (PLAN 6.9).' + boss_note,
         {'anchor_hand': {'frame': 'throw', 'x': 6, 'y': 20, 'note': 'where the anchor leaves his hand; the chain runs from here'}}),
        ('troll_king', troll_king_frames(), ['walk_1', 'walk_2', 'slam_windup', 'slam', 'throw', 'roar', 'dead'],
         {'walk': anim([0, 1], [300, 300], True), 'slam': anim([2, 3, 0], [500, 300, 200]),
          'attack': anim([2, 3, 0], [300, 150, 150], note='hammer swing at the square in front'),
          'throw': anim([4, 0], [400, 200]), 'roar': anim([5], note='phase change: shake the screen'), 'death': anim([6])},
         'The Mountain King, the troll boss: a huge crowned troll with a fur cape and a stone hammer (PLAN 6.7). Named after the run\'s villain like every boss.' + boss_note, None),
    ]


def save_all(skel, out):
    en = os.path.join(out, 'enemies'); fx = os.path.join(out, 'effects')
    os.makedirs(en, exist_ok=True); os.makedirs(fx, exist_ok=True)
    for name, frames, names, anims, notes, anchors in enemy_specs(skel) + boss_specs():
        meta = sheet_json(names, anims, notes, anchors)
        meta['name'] = name
        save_sheet(frames, en, name + '_sheet', FW, FH, meta)
    save_sheet([danger_tile(False), danger_tile(True)], fx, 'danger_tile', 40, 32)
    save_sheet([explosion(i) for i in range(5)], fx, 'explosion', 32, 32)
    save_sheet([anchor_sprite()], fx, 'anchor', 11, 13)
    save_sheet([chain_link()], fx, 'chain_link', 5, 3)
    save_sheet([frost_beam(i) for i in range(3)], fx, 'frost_beam', 40, 12)
    save_sheet([tide_wave(i * 2.1) for i in range(3)], fx, 'tide_wave', 24, 192)
    save_sheet([rubble()], fx, 'rubble', 32, 22)


if __name__ == '__main__':
    save_all(Image.open(sys.argv[1]).convert('RGBA'), sys.argv[2])
    print('ok')
