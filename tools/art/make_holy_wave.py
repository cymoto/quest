# Draws the paladin's holy wave: a wall of light as tall as the whole grid that sweeps left to right.
# 3 frames of 24x144 (1x). At 3x one frame is 72x432 px, exactly the 6 grid rows. The bright edge is on the right
# (the direction it travels); light trails off to the left. Loop the 3 frames for a shimmer.
# Usage: python3 tools/make_holy_wave.py <out dir> [wave height] [lance width]
# The demo uses the defaults (144, 88; its squares are 88x72 at 3x). The Godot game's squares are 40x32 at 1x,
# so it uses 192 (6 rows x 32) and 120 (3 squares x 40).
import math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pixel import blank, paint, save_sheet

W, H = 24, 144
WHITE = (255, 255, 255); PALE = (255, 244, 196); GOLD = (255, 214, 102); DEEP = (224, 177, 58)


def edge_x(y, phase):
    """Where the leading edge sits on row y: a soft ripple that moves each frame."""
    return W - 4 + round(1.6 * math.sin(y * 0.11 + phase) + 0.8 * math.sin(y * 0.31 - phase * 1.7))


def trail_color(d):
    """Colour and opacity d pixels behind the leading edge."""
    if d < 2: return WHITE + (255,)
    if d < 4: return PALE + (240,)
    if d < 7: return GOLD + (200,)
    return DEEP + (max(0, 170 - (d - 7) * 14),)


def frame(phase, seed):
    img = blank(W, H); rnd = random.Random(seed)
    for y in range(H):
        ex = edge_x(y, phase)
        for d in range(0, ex + 1):
            col = trail_color(d)
            if col[3] <= 0: break
            if d >= 7 and (y + d) % 2 and d > 9: continue  # dither the tail
            paint(img, {(ex - d, y)}, col)
    for _ in range(9):  # little holy crosses inside the light
        x, y = rnd.randint(3, W - 9), rnd.randint(3, H - 4)
        paint(img, {(x, y), (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1), (x, y - 2)}, WHITE + (255,))
    return img


def lance_frame(length, glow, width):
    """The holy lance thrust: a beam of light reaching `length` pixels to the right, three grid squares at full length."""
    img = blank(width, 12)
    for x in range(length):
        tip = length - x
        core = {(x, 5), (x, 6)}
        paint(img, core, WHITE + (255,))
        if tip > 3: paint(img, {(x, 4), (x, 7)}, PALE + (230,))
        if tip > 6 and glow: paint(img, {(x, 3), (x, 8)}, GOLD + (170,))
        if tip > 10 and glow and x % 2: paint(img, {(x, 2), (x, 9)}, DEEP + (110,))
    tx = length - 1
    paint(img, {(tx + 1, 5), (tx + 1, 6), (tx + 2, 5), (tx + 2, 6), (tx, 3), (tx, 8), (tx - 1, 2), (tx - 1, 9)}, WHITE + (255,))
    return img


def main(out, height=144, lance_width=88):
    global H
    H = height
    os.makedirs(out, exist_ok=True)
    game = height != 144
    frames = [frame(i * 2.1, 7 + i) for i in range(3)]
    save_sheet(frames, out, 'holy_wave', W, H, {
        'kind': 'effect',
        'animations': {'shimmer': {'frames': [0, 1, 2], 'ms_per_frame': [80, 80, 80], 'loop': True}},
        'notes': 'Paladin ult. Place the frame so its right edge is the wave front and its top is the top of the grid; '
                 + ('one frame is exactly as tall as the 6 grid rows at 1x (6 x 32 px). ' if game else 'one frame covers all 6 rows at 3x. ')
                 + 'Moves left to right; enemies it passes are carried to the far-right column.'})
    lw = lance_width
    lance = [lance_frame(round(lw * 0.34), False, lw), lance_frame(round(lw * 0.7), True, lw), lance_frame(lw - 2, True, lw)]
    save_sheet(lance, out, 'holy_lance', lw, 12, {
        'kind': 'effect',
        'animations': {'thrust': {'frames': [0, 1, 2], 'ms_per_frame': [50, 50, 200], 'loop': False}},
        'notes': 'Paladin skill. Drawn pointing right; flip when he faces left. Put the left end on his lance tip; '
                 + ('the full beam (frame 2) is %d px at 1x, three grid squares. ' % lw if game else 'at 3x the full beam (frame 2) is 264 px, three grid squares. ')
                 + 'Fade out after the last frame.'})
    print('ok')


if __name__ == '__main__':
    main(sys.argv[1], *[int(a) for a in sys.argv[2:4]])
