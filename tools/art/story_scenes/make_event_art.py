"""Draws one small pixel art scene per story event.

Run:  python3 tools/art/story_scenes/make_event_art.py     (from the project folder)
Reads each picture's mood and timeOfDay from data/story/events.json and writes
assets/story/scenes/<image>.png (96x54). Pass --preview to also write /tmp/story_scenes_preview.png.
Each scene is one small function named after the event id, registered in SCENES.
"""
import pathlib, sys
from PIL import Image
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from pixel_scene import Scene, mix, K, SCENE_W, SCENE_H

ROOT = pathlib.Path(__file__).resolve().parents[3]
OUT = ROOT / 'assets' / 'story' / 'scenes'

# ---------- palette shared with the hero and enemy sprites ----------
BONE, BONE_D = '#e9e3cb', '#b3a888'
GLOW = '#7cf0c8'
GOLD, GOLD_L, GOLD_D = '#f7d65a', '#fff4b4', '#c79a2a'
WOOD, WOOD_D, WOOD_L = '#8a5a2b', '#4e331f', '#a8674a'
STONE, STONE_D, STONE_L = '#8a93a6', '#565e70', '#b8c0d8'
SKIN, SKIN_D = '#f2c7a0', '#e0a47c'
RED, RED_D = '#c8323a', '#661e22'
CLOTH = '#6e5c94'
LAMP = '#fff4b4'
WATER, WATER_L = '#3d6f8f', '#7fb0e6'
MOSS = '#5fbf4a'

# ---------- small reusable sprites ----------
PERSON = [  # 7 x 12, generic villager: s skin, c clothes, h hair
    '..KKK..',
    '.KhhhK.',
    '.KsssK.',
    '.KsKsK.',
    '..KsK..',
    '.KcccK.',
    'KcccccK',
    'KscccsK',
    '.KcccK.',
    '.KcKcK.',
    '.KcKcK.',
    '.KK.KK.',
]
HOODED = [  # 7 x 12, robed figure with shadowed face
    '...K...',
    '..KcK..',
    '.KcccK.',
    '.KdddK.',
    '.KdedK.',
    'KcccccK',
    'KcccccK',
    'KscccsK',
    'KcccccK',
    'KcccccK',
    'KcccccK',
    'KKKKKKK',
]
SKELETON = [  # 7 x 12, small skeleton with glowing eyes
    '.KKKKK.',
    'KWWWWWK',
    'KWgWgWK',
    'KWWWWWK',
    '.KWKWK.',
    '..KWK..',
    'KKWWWKK',
    'WKKWKKW',
    'K.KWK.K',
    '..KWK..',
    '.KW.WK.',
    '.KK.KK.',
]
SKULL = ['.KKK.', 'KWWWK', 'KgWgK', '.KWK.']
COIN = ['.KKKK.', 'KGGGGK', 'KgGGdK', 'KgGGdK', 'KGddGK', '.KKKK.']
LANTERN = ['.K.', 'KLK', 'KLK', 'KKK']
GRAVE = ['.KKK.', 'KsssK', 'KsKsK', 'KsssK', 'KsssK', 'KKKKK']
WOLF = [  # 14 x 8, grey wolf facing left
    '..KK..........',
    '.KgK..........',
    'KgggKKKKKKKK..',
    'eKgggggggggggK',
    'KKgggggggggKgK',
    '..KgggggggggK.',
    '..KgKKgKKKgK..',
    '..KK..K...KK..',
]
CRATE = ['KKKKK', 'KwWwK', 'KWwWK', 'KwWwK', 'KKKKK']


def pal(**kw):
    return kw


def skeleton(s, x, y, flip=False):
    s.sprite(SKELETON, pal(W=BONE, g=GLOW), x, y, flip)


def person(s, x, y, cloth, hair='#4e331f', flip=False):
    s.sprite(PERSON, pal(s=SKIN, c=cloth, h=hair), x, y, flip)


def hooded(s, x, y, cloth, eyes='#9ea5b4', flip=False):
    s.sprite(HOODED, pal(c=cloth, d='#272b38', e=eyes, s=SKIN_D), x, y, flip)


def lantern(s, x, y, glow=True):
    if glow:  # a small soft halo of light pixels around the flame
        halo = mix(LAMP, s.mood['sky'], .45)
        for dx, dy in [(-1, 1), (3, 1), (-1, 2), (3, 2), (1, -1), (-2, 2), (4, 2), (0, 4), (2, 4)]:
            s.px(x + dx, y + dy, halo)
    s.sprite(LANTERN, pal(L=LAMP), x, y)


# ---------- the scenes, one per event id ----------
def shrine(s):
    s.outdoors(34, trees=0)
    s.road(34, top_w=6, bottom_w=40, cx=30)
    s.road(34, top_w=4, bottom_w=30, cx=78)
    s.box(52, 21, 16, 17, STONE)              # shrine body
    s.box(49, 17, 22, 5, STONE_D)             # roof slab
    s.rect(56, 25, 8, 8, '#454b5e')           # niche
    s.rect(57, 30, 6, 2, GOLD)                # coins in the bowl
    s.px(58, 29, GOLD_L); s.px(61, 29, GOLD)
    s.rect(56, 32, 8, 1, K)
    for x, y in [(50, 18), (53, 18), (54, 21), (66, 24), (67, 30), (53, 34), (60, 17)]:
        s.px(x, y, MOSS); s.px(x + 1, y, MOSS)


def ferry(s):
    s.sky(26); s.hills(26, s.mood['far'], 9, 1.0)
    s.rect(0, 26, 96, 28, WATER)
    for y in range(28, 54, 4):
        for x in range((y * 7) % 11, 96, 13):
            s.rect(x, y, 4, 1, WATER_L)
    s.rect(0, 46, 96, 8, s.mood['ground']); s.rect(0, 46, 96, 1, K)    # near bank
    s.rect(34, 38, 30, 1, K); s.rect(33, 39, 32, 3, WOOD); s.rect(35, 42, 28, 2, WOOD_D); s.rect(36, 44, 26, 1, K)
    hooded(s, 50, 27, '#454b5e')
    s.line(57, 20, 64, 45, WOOD_D)                                       # pole
    lantern(s, 38, 33)


def stranger(s):
    s.outdoors(32, trees=3)
    s.road(32, top_w=8, bottom_w=50, cx=46)
    s.box(66, 26, 9, 16, STONE); s.rect(68, 29, 5, 1, STONE_D); s.rect(68, 32, 5, 1, STONE_D)  # milestone
    s.rect(65, 25, 11, 1, K)
    # slumped man, leaning on the stone
    s.sprite([
        '...KKK....',
        '..KhhhK...',
        '..KsssK...',
        '..KsKsK...',
        '.KcccccK..',
        'KcccRcccK.',
        'KcccRRccKK',
        'KccccccccK',
        '.KKKKKKKK.',
        'KssKKKKssK',
    ], pal(s=SKIN, h=WOOD_D, c='#6b4423', R=RED), 56, 32)


def bridge(s):
    s.sky(30)
    s.hills(30, s.mood['far'], 8, 0.4)
    s.rect(0, 30, 24, 24, s.mood['near']); s.rect(72, 30, 24, 24, s.mood['near'])  # cliffs
    s.rect(24, 30, 48, 24, '#2a1f2a'); s.dither(24, 36, 48, 18, '#1b1b24')        # chasm
    s.rect(0, 30, 24, 1, K); s.rect(72, 30, 24, 1, K)
    for i, x in enumerate(range(22, 74, 4)):                                       # ribs
        sag = int(4 * (1 - ((x - 48) / 26) ** 2))
        s.rect(x, 30 + sag, 3, 2, BONE); s.px(x, 32 + sag, BONE_D); s.px(x + 2, 32 + sag, BONE_D)
    for x in range(22, 74):
        sag = int(4 * (1 - ((x - 48) / 26) ** 2))
        s.px(x, 26 + sag, WOOD_L)                                                   # rope
    for x in (22, 72):
        s.rect(x, 24, 2, 8, BONE); s.px(x, 23, K)
    s.sprite(SKULL, pal(W=BONE, g='#272b38'), 20, 20)


def tavern(s):
    s.outdoors(36, trees=0, far_amp=8, near_amp=4)
    s.box(26, 18, 44, 22, '#6b4423')                       # walls
    for y in range(21, 39, 3):
        s.rect(27, y, 42, 1, WOOD_D)
    for i in range(12):                                     # roof
        s.rect(22 + i * 2 - 0, 6 + i, 52 - i * 4 if False else 0, 0, K)
    for y in range(0, 12):
        w = 8 + y * 4
        s.rect(48 - w // 2, 7 + y, w, 1, RED_D if y % 2 else '#962c2c')
    s.rect(24, 18, 48, 1, K)
    for x in (30, 56):                                      # lit windows
        s.box(x, 23, 9, 7, LAMP); s.rect(x + 4, 24, 1, 5, K); s.rect(x + 1, 26, 7, 1, K)
        s.sparse(x - 1, 41, 11, 4, mix(LAMP, s.mood['ground'], .5), every=3)
    s.box(44, 28, 8, 12, WOOD_D); s.px(50, 34, GOLD)       # door
    s.rect(74, 20, 1, 6, K); s.rect(70, 20, 5, 1, K)
    lantern(s, 73, 26)
    s.rect(62, 9, 4, 6, STONE_D)                                  # chimney and smoke puffs
    for (x, y) in [(63, 6), (65, 3), (68, 1)]:
        s.haze(x, y, 3, 2, '#b8c0d8', .5)


def crypt(s):
    s.stone_wall(0, 0, 96, 54, '#3d3350')
    for i in range(6):                                      # steps going down toward us
        y = 36 + i * 3
        s.rect(26 - i * 4, y, 44 + i * 8, 3, mix('#4a4458', '#000000', .1 * (5 - i)))
        s.rect(26 - i * 4, y, 44 + i * 8, 1, K)
    s.box(36, 8, 24, 29, '#454b5e')                         # door
    s.rect(47, 9, 1, 27, K)
    s.disc(48, 20, 5, '#2f2a3a')
    for (x, y) in [(48, 15), (48, 25), (43, 20), (53, 20), (48, 20)]:   # glowing sigil
        s.px(x, y, GOLD_L)
    s.line(45, 17, 51, 23, GOLD); s.line(51, 17, 45, 23, GOLD)
    s.sparse(36, 4, 24, 4, mix(GOLD, '#3d3350', .4), every=3)
    for (x, y) in [(38, 34), (57, 33), (40, 31)]:           # scratch marks
        s.line(x, y, x + 2, y - 3, BONE_D)


def orchard(s):
    s.outdoors(30, trees=0, far_amp=10, near_amp=5)
    for row, (y, step, size) in enumerate([(30, 16, 3), (38, 22, 4), (48, 30, 6)]):
        for x in range(6 + row * 5, 96, step):
            s.rect(x, y - size * 2, 2, size * 2, WOOD_D)                  # trunk
            s.ring_disc(x + 1, y - size * 2 - size, size + 1, s.mood['near'])
            for dx, dy in [(-size, 0), (size - 1, -1), (0, -size), (1, 1)]:
                s.px(x + 1 + dx, y - size * 3 + dy, '#a6ff8a')            # glowing apples
            if row:
                s.sprite(GRAVE, pal(s=STONE), x + 5, y - 5)


def merchant(s):
    s.outdoors(32, trees=2)
    s.rect(18, 40, 60, 10, '#5a4030'); s.dither(18, 40, 60, 10, '#4e331f')   # mud
    s.box(30, 26, 30, 12, WOOD)                                              # cart bed
    s.box(34, 18, 8, 9, '#b3a888'); s.box(43, 20, 10, 7, '#c98c66')         # sacks / crates
    s.rect(34, 21, 8, 1, K)
    s.ring_disc(36, 41, 5, WOOD_D); s.ring_disc(54, 41, 5, WOOD_D)           # wheels
    s.rect(30, 44, 30, 6, '#5a4030'); s.dither(30, 44, 30, 6, '#4e331f')    # sunk to the axles
    s.line(60, 30, 70, 30, WOOD_D)
    person(s, 70, 28, '#a32632', flip=True)
    s.px(70, 34, SKIN); s.px(69, 33, SKIN)                                   # waving arm
    s.px(72, 29, '#7fe3ff')                                                  # sweat


def fog(s):
    s.sky(36)
    s.hills(36, s.mood['far'], 8, 0.3)
    s.trees(36, s.mood['near'], 5, seed=4, tall=10)
    s.ground(36)
    s.road(36, colour='#3a3a40', top_w=6, bottom_w=36, cx=48)
    for i, y in enumerate(range(16, 54, 6)):                       # drifting fog bands, thicker near the ground
        x0 = (i * 23) % 40 - 20
        s.haze(x0, y, 140, 4, '#b8c0d8', 0.25 + i * 0.04)
        s.haze(x0 + 10, y + 4, 60, 2, '#b8c0d8', 0.2)
    for (x, y) in [(20, 30), (70, 28), (48, 25), (84, 38)]:      # glowing eyes in the fog
        s.px(x, y, GLOW); s.px(x + 3, y, GLOW)
    s.sprite(SKULL, pal(W=BONE, g=GLOW), 12, 42)


def herald(s):
    s.outdoors(36, trees=0)
    s.road(36, top_w=10, bottom_w=40, cx=48)
    s.sprite([
        '...KKKKK...',
        '..KWWWWWK..',
        '..KWgWgWK..',
        '..KWWWWWK..',
        '...KWKWK...',
        '.KKKKKKKKK.',
        'KWKrrrrrKWK',
        'KWKrGGGrKWK',
        '.KKrrGrrKK.',
        '..KrrrrrK..',
        '..KrrrrrK..',
        '..KKrKrKK..',
        '...KW.WK...',
        '...KW.WK...',
        '..KKK.KKK..',
    ], pal(W=BONE, g=GLOW, r='#7a2a3a', G=GOLD_D), 43, 23)
    s.box(31, 24, 10, 13, '#e9e3cb'); s.rect(30, 23, 12, 2, WOOD); s.rect(30, 36, 12, 2, WOOD)  # scroll
    for y in range(27, 35, 2):
        s.rect(33, y, 6, 1, '#8a5a2b')


def cove(s):
    s.sky(30)
    s.rect(0, 30, 96, 24, '#1c3450')
    for y in range(32, 54, 4):
        for x in range((y * 5) % 9, 96, 11):
            s.rect(x, y, 3, 1, '#2c4d72')
    for i in range(8):                                                           # stepped cliffs on both sides
        s.rect(0, 6 + i * 3, 30 - i * 2 + (i % 2) * 2, 3, '#2a2438')
        s.rect(74 + i, 10 + i * 3, 22, 3, '#2a2438')
    s.rect(0, 30, 16, 24, '#2a2438'); s.rect(82, 34, 14, 20, '#2a2438')
    s.rect(28, 44, 50, 10, '#4a4458'); s.rect(28, 44, 50, 1, K)                  # beach
    s.rect(46, 36, 26, 1, K); s.rect(45, 37, 28, 3, WOOD_D); s.rect(47, 40, 24, 1, K)  # boat
    s.rect(58, 22, 1, 15, WOOD_D)
    s.sprite(CRATE, pal(w=WOOD, W=WOOD_L), 32, 40); s.sprite(CRATE, pal(w=WOOD, W=WOOD_L), 37, 40)
    s.sprite(CRATE, pal(w=WOOD, W=WOOD_L), 34, 35)
    hooded(s, 41, 33, '#454b5e')
    for x, y in [(52, 31), (66, 30), (30, 26), (84, 22)]:
        lantern(s, x, y)


def chapel(s):
    s.sky(54)
    s.stone_wall(0, 14, 96, 40, '#4a4458')
    s.rect(30, 0, 36, 22, s.mood['sky']); s.sky(0)                       # hole in the roof
    for x in range(30, 66):
        s.px(x, 22 - abs(x - 48) // 3, K)
    for i in range(30):                                                  # shaft of light from above
        s.haze(34 + i // 3, 2 + i, 28, 1, '#fff4b4', 0.22)
    s.rect(0, 44, 96, 10, '#3a3640'); s.rect(0, 44, 96, 1, K)
    s.box(36, 34, 24, 11, STONE)                                         # altar
    s.rect(37, 35, 22, 1, STONE_L)
    s.box(43, 26, 10, 9, GOLD_D); s.rect(44, 27, 8, 2, GOLD)             # reliquary
    s.px(47, 25, K); s.px(48, 25, K); s.rect(47, 22, 2, 3, GOLD)
    for (x, y) in [(42, 25), (54, 27), (48, 20)]:
        s.px(x, y, '#ffffff')
    for x in (10, 80):
        s.box(x, 10, 8, 34, STONE_D)                                     # broken pillars
    s.rect(10, 9, 3, 1, s.mood['sky'])
    for (x, y) in [(64, 47), (24, 49), (70, 50)]:
        s.box(x, y, 5, 3, STONE_D)                                       # fallen stones


def wolves(s):
    s.outdoors(30, trees=10, far_amp=10, near_amp=8)
    s.road(30, colour='#5a4a3a', top_w=6, bottom_w=40, cx=48)
    for (x, y, f) in [(18, 38, False), (40, 43, False), (64, 37, True)]:
        s.sprite(WOLF, pal(g='#9ea5b4', e='#f7d65a'), x, y, f)


def coin(s):
    s.outdoors(30, trees=2)
    s.road(30, top_w=8, bottom_w=54, cx=48)
    s.disc(48, 43, 8, '#6b5a40')                                          # dead grass circle
    for a in range(0, 360, 30):
        import math
        x = 48 + round(9 * math.cos(math.radians(a))); y = 43 + round(7 * math.sin(math.radians(a)))
        s.px(x, y, '#a8862e')
    for r in (7, 5, 3):                                                   # the coin's glow
        s.haze_disc(48, 43, r, GOLD_L, 0.2)
    s.sprite(COIN, pal(G=GOLD, g=GOLD_L, d=GOLD_D), 45, 40)


def bell(s):
    s.sky(40)
    s.hills(40, s.mood['far'], 14, 1.5)
    s.hills(40, s.mood['near'], 6, 0.2)
    s.ground(40)
    s.rect(4, 38, 20, 16, s.mood['near'])                                 # hill the tower stands on
    s.box(8, 12, 14, 30, STONE)                                           # tower
    for y in range(16, 41, 4):
        s.rect(9, y, 12, 1, STONE_D)
    s.box(6, 6, 18, 3, STONE_D)
    for y in range(0, 6):
        s.rect(15 - y, y, 2 * y + 1, 1, RED_D)                            # roof
    s.rect(11, 9, 8, 8, '#272b38')                                        # opening
    s.ring_disc(15, 13, 2, GOLD); s.px(15, 16, GOLD_D)                    # bell
    s.line(15, 17, 15, 30, WOOD_L)                                        # rope
    for x in (60, 70, 76):                                                # far town
        s.rect(x, 33, 5, 5, '#b3a888'); s.rect(x, 31, 5, 2, RED_D)


def gravedigger(s):
    s.outdoors(28, trees=0, far_amp=6, near_amp=4)
    for x, y in [(8, 30), (24, 33), (70, 30), (84, 34), (58, 36)]:
        s.sprite(GRAVE, pal(s=STONE), x, y)
    s.rect(26, 44, 26, 6, '#4e331f'); s.rect(26, 43, 26, 1, K)          # open grave mound
    s.sprite(['W.W.W', 'W.W.W', 'WKWKW', 'WWWWW', '.WWW.', '..W..'], pal(W=BONE), 36, 38)  # bony hand climbing out
    hooded(s, 55, 34, '#565e70')
    s.line(64, 32, 60, 46, WOOD_D); s.rect(59, 46, 3, 2, STONE)           # shovel
    lantern(s, 66, 41)


def caravan(s):
    s.outdoors(34, trees=0)
    s.road(34, colour='#8a7a5a', top_w=96, bottom_w=96, cx=48)
    s.box(26, 20, 44, 16, WOOD)                                           # wagon bed
    for x in range(28, 68, 10):                                           # cages
        s.box(x, 10, 9, 11, '#272b38')
        for xx in range(x + 2, x + 8, 2):
            s.rect(xx, 11, 1, 9, STONE)
        s.sprite(SKULL, pal(W=BONE, g=GLOW), x + 2, 14)
    s.ring_disc(32, 37, 4, WOOD_D); s.ring_disc(62, 37, 4, WOOD_D)
    hooded(s, 70, 16, '#3a2a35', eyes=GLOW)
    lantern(s, 78, 20)


def mine(s):
    s.sky(30)
    s.hills(30, s.mood['far'], 26, 0.9, step=1)
    s.rect(0, 30, 96, 24, s.mood['ground']); s.rect(0, 30, 96, 1, K)
    s.rect(30, 8, 36, 30, '#1b1b24')                                     # mouth of the mine
    s.box(28, 6, 40, 4, WOOD); s.box(28, 8, 4, 30, WOOD); s.box(64, 8, 4, 30, WOOD)  # timber frame
    for (x, y, r) in [(36, 34, 4), (46, 32, 5), (58, 34, 4), (42, 26, 3), (54, 26, 3), (48, 22, 3)]:
        s.ring_disc(x, y, r, STONE_D)                                      # rubble
        s.px(x - 1, y - 1, STONE)
    s.box(32, 18, 32, 3, WOOD_L)                                          # the one beam holding it up
    for (x, y) in [(40, 14), (56, 13)]:                                   # knock marks
        s.line(x, y, x + 2, y - 2, '#fff4b4'); s.line(x + 2, y, x, y - 2, '#fff4b4')
    s.rect(74, 44, 16, 1, '#565e70'); s.box(78, 38, 10, 6, '#6b4423')    # mine cart


def pitfighter(s):
    s.outdoors(30, trees=0)
    s.rect(0, 34, 96, 6, '#4e331f'); s.rect(0, 34, 96, 1, K)             # bridge deck
    for x in range(0, 96, 6):
        s.rect(x, 35, 1, 5, WOOD_D)
    s.rect(0, 40, 96, 14, '#3d6f8f'); s.dither(0, 40, 96, 2, '#1b1b24')
    for x in range(0, 96, 12):
        s.rect(x, 26, 2, 8, WOOD)
    s.rect(0, 27, 96, 1, WOOD_D)
    s.sprite([
        '.....KKKKKK.....',
        '....KhhhhhhK....',
        '....KssssssK....',
        '....KsKssKsK....',
        '....KssRRssK....',
        '..KKKKssssKKKK..',
        '.KsssssssssssssK',
        'KsssKssssssKsssK',
        'KsssKssssssKsssK',
        'KsssKssssssKsssK',
        'KssK.KbbbbK.KssK',
        'KssK.KbbbbK.KssK',
        '.KK..KbbbbK..KK.',
        '.....KbbKbbK....',
        '.....KbbKbbK....',
        '.....KKKKKKK....',
    ], pal(s=SKIN_D, h=WOOD_D, R=RED_D, b='#454b5e'), 40, 18)
    person(s, 16, 23, '#a08ec2')


# ---------- batch 2: sprites for the newer enemies ----------
TROLL = [  # 16 x 18, hunched troll giant: t skin, d darker skin, c loincloth
    '.....KKKKK......',
    '....KtttttK.....',
    '...KtKttKttK....',
    '...KtttttttK....',
    '...KtdwwdttK....',
    '..KKKtttttKKK...',
    '.KtttttttttttK..',
    'KttdttttttttdtK.',
    'KttKdttttttdKttK',
    'KttKttttttttKttK',
    'KtK.KdttttdK.KtK',
    'KtK.KccccccK.KtK',
    'KK..KccccccK..KK',
    '....KttKKttK....',
    '....KttK.KttK...',
    '...KttK..KttK...',
    '...KdK....KdK...',
    '..KKKK....KKKK..',
]
WIZARD = [  # 9 x 15, ice wizard skeleton: h hat, r robe
    '....K....',
    '...KhK...',
    '..KhhhK..',
    '.KhhhhhK.',
    'KKKKKKKKK',
    '..KWWWK..',
    '..KgWgK..',
    '..KWWWK..',
    '.KrrrrrK.',
    'KrrWrrrrK',
    'KrrrrrrrK',
    'KrrrrrrrK',
    '.KrrrrrK.',
    '.KrrrrrK.',
    '.KKKKKKK.',
]
NECRO = [  # 9 x 14, hooded necromancer skeleton: h hood/robe
    '...KKK...',
    '..KhhhK..',
    '.KhhhhhK.',
    '.KhWWWhK.',
    '.KhgWghK.',
    '.KhKWKhK.',
    'KhhhhhhhK',
    'KhWhhhWhK',
    'KhhhhhhhK',
    'KhhhhhhhK',
    'KhhhhhhhK',
    '.KhhhhhK.',
    '.KhhhhhK.',
    '.KKKKKKK.',
]
SPEARMAN = [  # 10 x 13, skeleton with a big shield (s) and spear
    '..KKKKK...',
    '.KWWWWWK..',
    '.KWgWgWK..',
    '..KWWWK...',
    'KKKKKWKK..',
    'KssssKWWK.',
    'KsSSsKWKK.',
    'KsSSsKWK..',
    'KssssKWK..',
    'KssssK.K..',
    'KKKKKKWK..',
    '...KW.WK..',
    '...KK.KK..',
]
WITCH = [  # 9 x 13, old woman with a pointed hat
    '....K....',
    '...KhK...',
    '..KhhhK..',
    'KKKKKKKKK',
    '..KsssK..',
    '..KsKsK..',
    '..KsssK..',
    '.KrrrrrK.',
    'KrrrrrrrK',
    'KsrrrrrsK',
    'KrrrrrrrK',
    'KrrrrrrrK',
    'KKKKKKKKK',
]


def troll(s, x, y, skin, flip=False):
    s.sprite(TROLL, pal(t=skin, d=mix(skin, K, .35), w='#ffffff', c='#6b4423'), x, y, flip)


def wizard(s, x, y, flip=False):
    s.sprite(WIZARD, pal(h='#4f7fd0', r='#3a5fa8', W=BONE, g='#7fe3ff'), x, y, flip)
    sx = x + 9 if not flip else x - 2
    s.rect(sx, y + 4, 1, 11, WOOD_D); s.px(sx, y + 3, '#7fe3ff'); s.px(sx, y + 2, '#d6e0f6')


def necro(s, x, y, flip=False):
    s.sprite(NECRO, pal(h='#5a3d80', W=BONE, g=GLOW), x, y, flip)
    sx = x + 9 if not flip else x - 2
    s.rect(sx, y + 3, 1, 11, WOOD_D); s.ring_disc(sx, y + 2, 1, '#5fbf4a')


def spearman(s, x, y):
    s.sprite(SPEARMAN, pal(W=BONE, g=GLOW, s='#8a93a6', S=GOLD_D), x, y)
    s.line(x + 8, y - 4, x + 8, y + 12, WOOD_D); s.px(x + 8, y - 5, STONE_L)


# ---------- batch 2 scenes ----------
def troll_toll(s):
    s.sky(30); s.hills(30, s.mood['far'], 10, 0.5)
    s.rect(0, 30, 96, 24, s.mood['ground']); s.rect(0, 40, 96, 14, WATER)
    for y in range(42, 54, 4):
        for x in range((y * 7) % 11, 96, 13):
            s.rect(x, y, 4, 1, WATER_L)
    s.box(10, 34, 76, 5, '#8a93a6'); s.rect(11, 35, 74, 1, STONE_L)            # stone bridge
    for x in (22, 46, 70):
        s.rect(x - 4, 39, 8, 15, STONE_D); s.disc(x, 41, 3, WATER)              # arches
    troll(s, 40, 16, '#9ea5b4')
    s.ring_disc(37, 13, 3, STONE); s.ring_disc(60, 11, 3, STONE)                # juggled boulders
    s.px(36, 12, STONE_L); s.px(59, 10, STONE_L)


def frozen_lake(s):
    s.outdoors(26, trees=4, far_amp=10, near_amp=5)
    s.rect(0, 30, 96, 24, '#b8d4ea'); s.rect(0, 30, 96, 1, K)
    for (x, y, w) in [(6, 34, 20), (60, 37, 26), (20, 48, 30), (70, 50, 18)]:
        s.rect(x, y, w, 1, '#eef3fa')                                           # glints on the ice
    s.sprite([l for l in WIZARD], pal(h='#7f9fcf', r='#6f8fbf', W='#d6e0f6', g='#7fe3ff', K='#5f7ea8'), 44, 35)  # under the ice
    s.line(54, 36, 54, 49, '#5f7ea8'); s.px(54, 35, '#7fe3ff')
    s.line(30, 44, 40, 40, '#5f7ea8'); s.line(36, 42, 34, 46, '#5f7ea8')        # crack


def candle_circle(s):
    s.stone_wall(0, 0, 96, 40, '#3d3350')
    s.rect(0, 40, 96, 14, '#2a2438'); s.rect(0, 40, 96, 1, K)
    s.haze_disc(48, 40, 20, GLOW, 0.12)
    for i in range(10):                                                         # ring of green candles
        import math
        a = i / 10 * math.tau
        x = 48 + round(22 * math.cos(a)); y = 45 + round(6 * math.sin(a))
        s.rect(x, y - 3, 2, 3, BONE); s.px(x, y - 4, GLOW); s.px(x + 1, y - 5, '#a6ff8a')
    necro(s, 43, 28)
    for (x, y) in [(20, 49), (70, 50), (32, 51)]:                               # twitching bones
        s.rect(x, y, 5, 1, BONE); s.px(x, y - 1, BONE); s.px(x + 4, y + 1, BONE)


def spear_wall(s):
    s.sky(34); s.hills(34, s.mood['far'], 14, 1.2)
    s.ground(34)
    for i in range(10):                                                         # cliffs on both sides of the pass
        s.rect(0, 4 + i * 3, 22 - i + (i % 2) * 2, 3, '#565e70')
        s.rect(74 + i, 6 + i * 3, 22, 3, '#565e70')
    s.rect(0, 34, 14, 20, '#565e70'); s.rect(84, 34, 12, 20, '#565e70')
    s.road(34, top_w=20, bottom_w=56, cx=48)
    for x in range(22, 72, 12):
        spearman(s, x, 28)


def watchtower(s):
    s.outdoors(36, trees=0)
    s.box(56, 8, 18, 30, STONE); s.box(53, 4, 24, 5, STONE_D)
    for x in range(54, 76, 4):
        s.rect(x, 1, 2, 3, STONE_D)
    for y in range(12, 36, 4):
        s.rect(57, y, 16, 1, STONE_D)
    s.rect(62, 14, 5, 7, '#272b38')                                            # window
    for x in (55, 63, 71):
        s.sprite(SKULL, pal(W=BONE, g=GLOW), x - 2, -1 + 1)
    for x in range(0, 96, 3):                                                   # long grass
        h = 3 + (x * 7) % 4
        s.rect(x, 54 - h, 1, h, mix(s.mood['ground'], '#ffffff', .15))
    s.line(54, 4, 40, 30, '#e9e3cb')                                            # an arrow in flight


def sleeping_giant(s):
    s.outdoors(30, trees=12, far_amp=10, near_amp=9)
    s.road(30, colour='#5a4a3a', top_w=6, bottom_w=40, cx=48)
    lying = [''.join(TROLL[r][c] for r in range(len(TROLL) - 1, -1, -1)) for c in range(len(TROLL[0]))]  # turned 90 degrees, head to the right
    s.sprite(lying, pal(t='#5f8f4a', d='#3f6b32', w='#ffffff', c='#6b4423'), 38, 36)
    s.box(64, 44, 20, 5, WOOD); s.ring_disc(82, 46, 3, WOOD)                   # club
    for (x, y) in [(56, 30), (60, 25), (64, 19)]:                               # Zzz
        s.sprite(['KKK', '..K', '.K.', 'KKK'], pal(K='#f1efe6'), x, y)


def forge(s):
    s.outdoors(36, trees=2)
    s.box(10, 16, 44, 22, '#6b4423')
    for y in range(0, 10):
        s.rect(32 - 3 - y * 2, 7 + y, 8 + y * 4, 1, WOOD_D if y % 2 else WOOD)
    s.rect(14, 22, 16, 16, '#272b38')                                           # open front
    s.rect(16, 30, 12, 6, '#454b5e'); s.rect(17, 31, 10, 3, '#e0702a'); s.px(19, 31, GOLD_L); s.px(24, 32, GOLD_L)  # coals
    s.haze_disc(22, 32, 8, '#ffb060', 0.25)
    s.sprite(['KKKKKKKKKK', 'KssssssssK', '.KKssssKK.', '...KssK...', '..KssssK..', '..KKKKKK..'], pal(s='#565e70'), 60, 32)  # anvil
    s.line(74, 30, 70, 36, WOOD_D); s.rect(73, 29, 3, 2, STONE)                # hammer
    s.box(80, 33, 6, 5, STONE)                                                   # whetstone


def hedge_witch(s):
    s.outdoors(30, trees=14, far_amp=10, near_amp=9)
    s.disc(48, 46, 18, mix(s.mood['ground'], '#ffffff', .1))
    s.ring_disc(40, 42, 6, '#272b38'); s.rect(33, 36, 15, 6, s.mood['ground'])  # cauldron
    s.rect(34, 37, 13, 2, '#272b38'); s.rect(35, 37, 11, 1, GLOW)
    for (x, y) in [(37, 34), (42, 31), (40, 27)]:
        s.ring_disc(x, y, 1, '#a6ff8a')
    s.rect(36, 48, 2, 3, '#e0702a'); s.rect(42, 48, 2, 3, '#e0702a')           # fire under it
    s.sprite(WITCH, pal(h='#3a2a35', r='#5a3d80', s=SKIN), 52, 33)
    s.line(51, 36, 44, 40, WOOD_D)                                               # stirring spoon


def storm(s):
    s.sky(36)
    s.hills(36, '#2c3d62', 26, 0.8, step=1)
    s.hills(36, '#1c2a3c', 14, 2.4)
    s.ground(36)
    s.rect(66, 26, 14, 12, '#0b0b12'); s.rect(64, 24, 18, 2, '#1c2a3c')       # cave
    s.line(30, 0, 34, 8, '#fff4b4'); s.line(34, 8, 30, 12, '#fff4b4'); s.line(30, 12, 36, 24, '#fff4b4')  # lightning
    s.haze(0, 0, 96, 54, '#d6e0f6', 0.06)
    for i in range(40):                                                         # slanted rain
        x = (i * 37) % 100; y = (i * 23) % 54
        s.line(x, y, x - 2, y + 4, '#7fb0e6')


def pilgrims(s):
    s.outdoors(30, trees=2)
    s.road(30, top_w=6, bottom_w=40, cx=40)
    for i, (x, y) in enumerate([(56, 30), (48, 33), (40, 36), (31, 40), (21, 43)]):
        s.sprite(HOODED, pal(c='#f2f2f2', d=SKIN_D, e=SKIN, s=SKIN), x, y)
        s.line(x + 7, y - 1, x + 7, y + 11, WOOD_D)                             # walking staffs
    s.box(80, 20, 8, 16, STONE); s.rect(83, 16, 2, 5, GOLD)                    # shrine gate in the distance


def ghost_ship(s):
    s.sky(32)
    s.rect(0, 32, 96, 22, '#1c3450')
    for y in range(34, 54, 4):
        for x in range((y * 5) % 9, 96, 11):
            s.rect(x, y, 3, 1, '#2c4d72')
    s.rect(0, 44, 96, 10, '#4a4458'); s.rect(0, 44, 96, 1, K)                 # beach
    for i in range(10):                                                         # tilted hull
        s.rect(26 + i, 34 + i // 2, 46 - i * 2, 1, '#3a2a35')
    s.box(26, 32, 46, 4, '#4e331f')
    s.rect(46, 4, 2, 29, WOOD_D); s.rect(36, 6, 22, 1, WOOD_D)
    for y in range(7, 22):                                                      # tattered sail
        for x in range(37 + (y % 3), 57 - (y % 4)):
            if (x * y) % 7:
                s.px(x, y, '#b3a888')
    lantern(s, 30, 26); lantern(s, 66, 27); lantern(s, 46, 22)
    s.sprite(SKULL, pal(W=BONE, g=GLOW), 56, 26)


def wishing_well(s):
    s.outdoors(32, trees=0, far_amp=6, near_amp=4)
    s.rect(0, 32, 96, 22, '#8a7a5a'); s.rect(0, 32, 96, 1, K)                 # village square
    for (x, y) in [(10, 38), (26, 46), (70, 40), (84, 48)]:
        s.rect(x, y, 6, 1, '#6b5a40')
    for (x, w) in [(2, 16), (78, 16)]:                                           # houses
        s.box(x, 16, w, 17, '#b3a888'); s.rect(x, 12, w, 4, RED_D); s.rect(x + 5, 24, 5, 9, WOOD_D)
    s.ring_disc(48, 40, 9, STONE)                                               # well
    s.rect(38, 40, 21, 6, STONE); s.rect(38, 46, 21, 1, K); s.disc(48, 38, 6, '#1c3450')
    s.rect(38, 22, 2, 18, WOOD); s.rect(57, 22, 2, 18, WOOD); s.rect(36, 20, 25, 3, RED_D)
    s.line(48, 23, 48, 32, WOOD_L); s.box(46, 32, 5, 4, WOOD)                 # bucket
    s.box(62, 30, 10, 6, WOOD_L); s.rect(63, 36, 1, 4, WOOD_D); s.rect(64, 32, 6, 1, K)  # the sign


def deserter(s):
    s.outdoors(34, trees=0)
    s.box(46, 22, 34, 12, WOOD); s.box(48, 14, 30, 9, '#e7be4a')               # hay cart
    for x in range(50, 76, 3):
        s.px(x, 15, '#f7d65a'); s.px(x + 1, 13, '#e7be4a')
    s.ring_disc(52, 36, 4, WOOD_D); s.ring_disc(74, 36, 4, WOOD_D)
    s.sprite([
        '.KK.KKKK.KK.',
        'KWK.KssK.KWK',
        'KWKKssssKKWK',
        '.KKWWWWWWKK.',
        '...KWgWgWK..',
        '...KWWWWWK..',
        '....KWKWK...',
        '...KKKWKKK..',
        '..KWKWWWKWK.',
        '...K.KWK.K..',
        '....KWKWK...',
        '....KW.WK...',
        '....KK.KK...',
    ], pal(W=BONE, g=GLOW, s='#8a93a6'), 32, 24)                                # hands up, broken helmet


def rockslide(s):
    s.sky(40)
    s.hills(40, s.mood['far'], 10, 0.6)
    for i in range(7):                                                          # cliff on the right
        s.rect(44 + i * 3, 19 + i * 3, 52, 3, '#8a7a5a' if i % 2 else '#9e8e6a')
    s.rect(44, 19, 52, 1, K)
    s.ground(40)
    s.road(40, top_w=60, bottom_w=96, cx=40)
    troll(s, 62, 2, '#9ea5b4')
    s.ring_disc(63, 3, 3, STONE); s.px(62, 2, STONE_L)
    for (x, y, r) in [(34, 20, 3), (22, 32, 4), (40, 42, 3)]:                  # falling rocks
        s.ring_disc(x, y, r, STONE); s.px(x - 1, y - 1, STONE_L)
        s.line(x + r, y - r - 1, x + r + 3, y - r - 5, '#b3a888')


def frost_altar(s):
    s.stone_wall(0, 0, 96, 54, '#3d4a68')
    s.haze(0, 0, 96, 54, '#b8d4ea', 0.15)
    for x in (6, 22, 66, 82):                                                   # frozen wizards in niches
        s.box(x - 1, 10, 11, 22, '#b8d4ea')
        s.sprite(WIZARD, pal(h='#7f9fcf', r='#6f8fbf', W='#d6e0f6', g='#7fe3ff', K='#5f7ea8'), x, 14)
    s.rect(0, 42, 96, 12, '#2a3448'); s.rect(0, 42, 96, 1, K)
    s.box(36, 32, 24, 11, '#d6e0f6'); s.rect(37, 33, 22, 1, '#ffffff')         # icy altar
    s.line(40, 31, 56, 22, WOOD_D); s.ring_disc(57, 21, 2, '#7fe3ff')          # crystal staff
    s.haze_disc(57, 21, 7, '#7fe3ff', 0.25)
    for x in range(36, 60, 3):
        s.px(x, 43, '#eef3fa'); s.px(x + 1, 44, '#eef3fa')                     # icicles


def singing_graves(s):
    s.outdoors(30, trees=0, far_amp=6, near_amp=4)
    for x, y in [(6, 34), (20, 38), (70, 36), (84, 40), (12, 44), (78, 46)]:
        s.sprite(GRAVE, pal(s=STONE), x, y)
    s.box(36, 32, 24, 14, STONE_D); s.box(34, 29, 28, 4, STONE)                 # tomb
    necro(s, 43, 15)
    s.haze_disc(48, 22, 12, '#a08ec2', 0.15)
    for (x, y) in [(26, 18), (66, 14), (74, 24), (22, 28)]:                     # music notes
        s.sprite(['.KK', '.K.', '.K.', 'KK.', 'KK.'], pal(K='#a6ff8a'), x, y)


def tournament(s):
    s.outdoors(36, trees=0)
    s.box(4, 10, 20, 27, STONE); s.box(72, 14, 20, 23, STONE)                 # ruined castle walls
    for x in range(4, 24, 4):
        s.rect(x, 7, 2, 3, STONE)
    for x in range(72, 90, 4):
        s.rect(x, 11, 2, 3, STONE)
    s.rect(86, 14, 6, 6, s.mood['sky'])
    for x in (14, 82):
        s.rect(x, 0, 1, 12, WOOD_D); s.rect(x + 1, 1, 6, 4, RED); s.px(x + 6, 5, RED)   # banners
    s.rect(24, 44, 48, 1, WOOD)                                                  # jousting rail
    for x in range(26, 72, 8):
        s.rect(x, 40, 1, 5, WOOD_D)
    s.sprite([
        '..KKKKK....',
        '.KSSSSSK...',
        '.KSKgKgK...',
        '.KSSSSSK...',
        'KKKKKKKKK..',
        'KSSSSSSSK..',
        'KSsSSSSsK..',
        'KSSSSSSSK..',
        '.KSSSSSK...',
        '.KWK.KWK...',
        '.KWK.KWK...',
        'KKKK.KKKK..',
    ], pal(S='#8a93a6', s=RED_D, W=BONE, g=GLOW), 50, 26)                       # armored skeleton champion
    s.line(46, 34, 24, 28, WOOD_L); s.px(23, 28, STONE_L)                        # lance pointed at you


def hermit(s):
    s.sky(36)
    s.hills(36, s.mood['far'], 30, 0.4, step=1)
    s.hills(36, s.mood['near'], 10, 2.0)
    s.ground(36)
    s.sprite([
        '..KKK..',
        '.KhhhK.',
        '.KsssK.',
        '.KsKsK.',
        '.KbbbK.',
        'KcbbbcK',
        'KcbbbcK',
        'KccbccK',
        'KcccccK',
        'KcccccK',
        'KcccccK',
        'KKKKKKK',
    ], pal(h='#d6e0f6', s=SKIN, b='#f2f2f2', c='#a8674a'), 40, 30)              # hermit with a long white beard
    s.line(48, 27, 48, 42, WOOD_D); s.ring_disc(48, 26, 1, WOOD)
    s.sprite([  # goat
        'K.K.......',
        'KWK.......',
        'KWWKKKKKK.',
        '.KWWWWWWWK',
        '..KWWWWWWK',
        '..KWKKKWK.',
        '..KK...KK.',
    ], pal(W='#e3e6ed'), 60, 35)


def troll_child(s):
    s.outdoors(30, trees=16, far_amp=12, near_amp=10)
    s.haze_disc(78, 10, 6, '#1b1b24', 0.35); s.haze_disc(78, 24, 11, '#1b1b24', 0.3)   # mother troll's shadow in the trees
    s.px(76, 9, '#f7d65a'); s.px(80, 9, '#f7d65a')                             # her eyes
    s.line(40, 4, 40, 20, WOOD_D)                                               # the hunter's net on a branch
    s.sprite([
        '...KKKKK...',
        '..KtttttK..',
        '.KtKttKttK.',
        '.KtttttttK.',
        '.KttwwwttK.',
        'KttttttttK.',
        'KtttttttttK',
        'KttttttttK.',
        '.KttKKttK..',
        '.KKK..KKK..',
    ], pal(t='#5f8f4a', w=SKIN), 35, 24)
    for y in range(21, 36, 5):                                                  # net mesh
        s.line(32, y, 48, y + 1, '#b3a888')
    for x in range(33, 50, 5):
        s.line(x, 20, x + 1, 35, '#b3a888')
    s.line(40, 20, 33, 22, '#b3a888'); s.line(40, 20, 47, 22, '#b3a888')
    s.px(37, 29, '#7fe3ff'); s.px(43, 29, '#7fe3ff')                             # tears


def knight_grave(s):
    s.sky(40)
    s.hills(40, s.mood['far'], 10, 1.4)
    for i in range(16):                                                         # the hill
        w = 10 + i * 5
        s.rect(48 - w // 2, 24 + i, w, 1, s.mood['near'])
    s.ground(40)
    s.road(40, colour='#8a7a5a', top_w=96, bottom_w=96, cx=48)
    for (x, y) in [(40, 24), (46, 22), (52, 24), (43, 20), (49, 20), (37, 26), (55, 26)]:
        s.ring_disc(x, y, 2, STONE)                                             # cairn of stones
    s.rect(46, 4, 3, 16, '#d6e0f6'); s.rect(47, 5, 1, 14, '#ffffff')            # sword blade
    s.rect(42, 8, 11, 2, GOLD_D); s.rect(46, 2, 3, 6, WOOD_D); s.rect(46, 1, 3, 1, GOLD)
    s.haze_disc(47, 10, 10, GOLD_L, 0.12)
    s.box(36, 30, 10, 6, STONE_D); s.rect(38, 32, 6, 1, STONE); s.rect(38, 34, 4, 1, STONE)  # plaque


def beggar(s):
    """A ragged old man sitting against a town wall with his bowl held out."""
    s.outdoors(30, trees=0, far_amp=6, near_amp=3)
    s.rect(0, 30, 96, 24, '#8a7a5a'); s.rect(0, 30, 96, 1, K)                  # cobbled street
    for (x, y) in [(8, 36), (22, 44), (60, 48), (80, 38), (40, 50)]:
        s.rect(x, y, 5, 1, '#6b5a40')
    s.box(30, 12, 46, 20, '#b3a888')                                            # town wall behind him
    for x in range(34, 74, 8):
        s.rect(x, 18, 1, 13, '#9a8f72')
    s.rect(30, 9, 46, 3, RED_D); s.rect(30, 12, 46, 1, K)
    s.box(66, 20, 6, 11, WOOD_D)                                                # doorway
    s.sprite([                                                                  # the beggar, sitting, arm out
        '...KKK.....',
        '..KgggK....',
        '..KsssK....',
        '..KsKsK....',
        '..KgggK....',
        '.KrrrrrKKK.',
        'KrrRrrrrrsK',
        'KrrrrRrrKK.',
        'KrrrrrrrK..',
        '.KKKKKKKK..',
        'KssKKKKssK.',
    ], pal(s=SKIN, g='#d8d8d8', r='#7a6a52', R='#5a4d3c'), 40, 26)
    s.box(50, 29, 5, 3, WOOD)                                                   # the begging bowl in his hand
    s.rect(51, 29, 3, 1, GOLD)
    person(s, 18, 30, '#3d6f8f')                                                # a passer-by


SCENES = {f.__name__: f for f in [shrine, ferry, stranger, bridge, tavern, crypt, orchard, merchant, fog, herald,
                                  cove, chapel, wolves, coin, bell, gravedigger, caravan, mine, pitfighter,
                                  troll_toll, frozen_lake, candle_circle, spear_wall, watchtower, sleeping_giant,
                                  forge, hedge_witch, storm, pilgrims, ghost_ship, wishing_well, deserter, rockslide,
                                  frost_altar, singing_graves, tournament, hermit, troll_child, knight_grave,
                                  beggar]}


def draw_scene(index, name, mood, time):
    """Draws one scene. A day-lit mood shown at night gets a night sky, then a moonlight grade."""
    s = Scene(mood, seed=index + 1, time=time)
    SCENES[name](s)
    if time == 'night' and mood not in ('night', 'crypt'):
        s.night_grade()
    return s


def build(looks, preview=False):
    tiles = []
    for i, name in enumerate(SCENES):
        mood, time = looks.get(name, ('day', 'day'))
        s = draw_scene(i, name, mood, time)
        s.save(OUT / f'{name}.png')
        tiles.append(s.img)
    if preview:
        cols = 5
        sheet = Image.new('RGB', (cols * (SCENE_W + 2) * 3, -(-len(tiles) // cols) * (SCENE_H + 2) * 3), (15, 35, 38))
        for i, t in enumerate(tiles):
            sheet.paste(t.resize((SCENE_W * 3, SCENE_H * 3), Image.NEAREST), ((i % cols) * (SCENE_W + 2) * 3, (i // cols) * (SCENE_H + 2) * 3))
        sheet.save('/tmp/story_scenes_preview.png')
    print('wrote', len(tiles), 'scenes to', OUT)


def looks_from_events():
    """Picture name -> (mood, timeOfDay), from the events file. Twins share a picture and a look."""
    import json
    events = json.loads((ROOT / 'data' / 'story' / 'events.json').read_text())['events']
    return {e['image']: (e.get('mood', 'day'), e.get('timeOfDay', 'day')) for e in events if e.get('image')}


if __name__ == '__main__':
    build(looks_from_events(), preview='--preview' in sys.argv)
