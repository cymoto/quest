"""Draws the road the party walks along on the story screen, for every mood and time of day.

Run:  python3 tools/art/story_scenes/make_road_strips.py     (from the project folder)
Writes assets/story/road/<mood>_<day|night>_back.png and ..._front.png, each 192x44 pixels.
The back layer is sky and far hills; the front layer is near hills and the road, with a see-through sky.
Both repeat seamlessly left to right (the hills use sine waves whose period is the picture's width), so the
game can scroll them at two speeds for a sense of depth. Colours come from the story scene palettes.
"""
import math, pathlib, random, sys
from PIL import Image
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from pixel_scene import palette, mix, rgb, K

W, H = 192, 44
GROUND_Y = 36                     # matches SceneStrip.GroundY in the game
ROOT = pathlib.Path(__file__).resolve().parents[3]
OUT = ROOT / 'assets' / 'story' / 'road'
MOODS = ['day', 'dusk', 'night', 'forest', 'crypt']
DARK_SKIES = ('night', 'crypt')


def hill_height(x, amp, phase, bumps):
    """A wavy hill line that repeats exactly every W pixels."""
    t = x / W * math.pi * 2
    return amp * (0.6 + 0.25 * math.sin(t * bumps + phase) + 0.15 * math.sin(t * bumps * 3 + phase * 2))


def hills(img, colour, base_y, amp, phase, bumps):
    c = rgb(colour)
    for x in range(W):
        top = round(base_y - hill_height(x, amp, phase, bumps))
        for y in range(max(0, top), base_y + 1):
            img.putpixel((x, y), c)
        img.putpixel((x, max(0, top)), rgb(mix(colour, '#ffffff', .12)))


def sky(img, colours, is_dark, rand):
    top, mid, low = rgb(mix(colours['sky'], '#000000', .2)), rgb(colours['sky']), rgb(mix(colours['sky'], '#ffffff', .15))
    for y in range(GROUND_Y):
        c = top if y < 10 else mid if y < 22 else low
        for x in range(W):
            img.putpixel((x, y), c)
    if is_dark:
        for _ in range(18):
            img.putpixel((rand.randrange(W), rand.randrange(18)), rgb('#e8e2d0') if rand.random() < .6 else rgb('#8a93a6'))


def back_layer(mood, time):
    colours = palette(mood, time)
    img = Image.new('RGB', (W, H))
    sky(img, colours, mood in DARK_SKIES or time == 'night', random.Random(len(mood) * 7 + len(time)))
    hills(img, colours['far'], GROUND_Y, 14, 0.7, 2)
    return img


def front_layer(mood, time):
    """Near hills (or trees in the forest) and the road, over transparency."""
    colours = palette(mood, time)
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    hills(img, colours['near'], GROUND_Y, 6, 2.1, 3)
    if mood == 'forest':
        for x in range(4, W, 24):                                    # a line of pine trees, evenly spaced so it tiles
            for y in range(GROUND_Y - 16, GROUND_Y):
                half = (y - (GROUND_Y - 16)) // 3
                for dx in range(-half, half + 1):
                    img.putpixel(((x + dx) % W, y), rgb(colours['near']) + (255,))
    ground = rgb(colours['ground'])
    for y in range(GROUND_Y, H):
        for x in range(W):
            img.putpixel((x, y), ground + (255,))
    for x in range(W):
        img.putpixel((x, GROUND_Y), rgb(mix(colours['ground'], '#000000', .3)) + (255,))
    road = rgb(mix(colours['ground'], '#b8a27a', .35))
    for x in range(W):
        for y in (GROUND_Y + 3, GROUND_Y + 4):
            img.putpixel((x, y), road + (255,))
    for x in range(0, W, 16):                                        # pebbles, every 16 px so the layer tiles
        img.putpixel((x + 5, GROUND_Y + 6), rgb(mix(colours['ground'], '#ffffff', .25)) + (255,))
    return img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for mood in MOODS:
        for time in ('day', 'night'):
            back_layer(mood, time).save(OUT / f'{mood}_{time}_back.png')
            front_layer(mood, time).save(OUT / f'{mood}_{time}_front.png')
    print('wrote', len(MOODS) * 4, 'road layers to', OUT)


if __name__ == '__main__':
    main()
