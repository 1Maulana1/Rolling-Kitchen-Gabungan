"""Top-down house interior (Rumah), redrawn from bg-rumah-v2.png's layout.
960x540 pixel art, hard pixels, 1 px dark outlines, soft drop shadows down-right.
Run:  python ArtSource/Rumah/draw_rumah.py [output folder]
Writes bg-rumah-v3.png (960x540) and bg-rumah-v3@1920.png (nearest-neighbour x2)."""
import os, random, sys
from PIL import Image, ImageChops, ImageDraw, ImageEnhance

W, H = 960, 540
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))
rnd = random.Random(21)

INK = (44, 32, 36)
base = Image.new('RGBA', (W, H), (0, 0, 0, 255))


def c4(c):
    return tuple(c[:3]) + (255,)


def k(c, f):
    return tuple(max(0, min(255, int(round(v * f)))) for v in c[:3])


def layer():
    l = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    return l, ImageDraw.Draw(l)


def stamp(l, outline=True, shadow=2):
    """Composites a layer: drop shadow on what is below, 1 px ink outline, then the layer."""
    a = l.getchannel('A')
    grown = a
    if outline:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            grown = ImageChops.lighter(grown, ImageChops.offset(a, dx, dy))
    if shadow:
        s = ImageChops.offset(grown, shadow, shadow + 1)
        s = ImageChops.subtract(s, grown)
        base.paste(ImageEnhance.Brightness(base).enhance(0.8), (0, 0), s)
    if outline:
        base.paste(Image.new('RGBA', (W, H), c4(INK)), (0, 0), ImageChops.subtract(grown, a))
    base.alpha_composite(l)


def box(d, x0, y0, x1, y1, c, bevel=True):
    d.rectangle((x0, y0, x1, y1), fill=c4(c))
    if bevel and x1 - x0 > 3 and y1 - y0 > 3:
        d.line((x0, y0, x1, y0), fill=c4(k(c, 1.14)))
        d.line((x0, y0, x0, y1), fill=c4(k(c, 1.08)))
        d.line((x0, y1, x1, y1), fill=c4(k(c, 0.82)))
        d.line((x1, y0, x1, y1), fill=c4(k(c, 0.86)))


def disc(d, cx, cy, rx, ry, c, ring=None):
    d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=c4(c))
    if ring:
        d.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), outline=c4(ring))


def hl(d, cx, cy, rx, ry, c):
    """Top-left highlight arc on a disc."""
    d.arc((cx - rx + 1, cy - ry + 1, cx + rx - 1, cy + ry - 1), 190, 260, fill=c4(c))


# ---------------------------------------------------------------- floors

def checker(x0, y0, x1, y1, s, a, b):
    d = ImageDraw.Draw(base)
    for y in range(y0, y1, s):
        for x in range(x0, x1, s):
            d.rectangle((x, y, min(x + s, x1) - 1, min(y + s, y1) - 1), fill=c4(a if ((x - x0) // s + (y - y0) // s) % 2 == 0 else b))


def tiles(x0, y0, x1, y1, s, fill, grout):
    d = ImageDraw.Draw(base)
    d.rectangle((x0, y0, x1 - 1, y1 - 1), fill=c4(fill))
    for x in range(x0, x1, s):
        d.line((x, y0, x, y1 - 1), fill=c4(grout))
    for y in range(y0, y1, s):
        d.line((x0, y, x1 - 1, y), fill=c4(grout))
    for _ in range((x1 - x0) * (y1 - y0) // 900):
        x, y = rnd.randrange(x0 + 2, x1 - 2), rnd.randrange(y0 + 2, y1 - 2)
        if (x - x0) % s and (y - y0) % s:
            d.point((x, y), fill=c4(k(fill, 1.06)))


def planks(x0, y0, x1, y1, h, cols, seam):
    d = ImageDraw.Draw(base)
    for row, y in enumerate(range(y0, y1, h)):
        x = x0 - rnd.randrange(0, 80)
        while x < x1:
            n = rnd.randrange(56, 132)
            c = rnd.choice(cols)
            ya, yb = y, min(y + h, y1) - 1
            xa, xb = max(x, x0), min(x + n, x1) - 1
            if xa <= xb:
                d.rectangle((xa, ya, xb, yb), fill=c4(c))
                d.line((xa, ya, xb, ya), fill=c4(k(c, 1.07)))
                for _ in range(n // 30):
                    gx = rnd.randrange(xa, xb + 1)
                    d.line((gx, ya + 3, min(xb, gx + rnd.randrange(4, 12)), ya + 3 + rnd.randrange(0, h - 5)), fill=c4(k(c, 0.93)))
                if x + n < x1:
                    d.line((x + n, ya, x + n, yb), fill=c4(seam))
            x += n + 1
        d.line((x0, min(y + h, y1) - 1, x1 - 1, min(y + h, y1) - 1), fill=c4(seam))
    for _ in range((x1 - x0) * (y1 - y0) // 2600):  # knots
        x, y = rnd.randrange(x0 + 3, x1 - 3), rnd.randrange(y0 + 3, y1 - 3)
        d.point((x, y), fill=c4(seam))


# ---------------------------------------------------------------- props

def plant(cx, cy, r=15):
    l, d = layer()
    leaves = [(0, -1), (0.9, -0.5), (0.9, 0.6), (0, 1), (-0.9, 0.6), (-0.9, -0.5), (0.5, -0.9), (-0.5, -0.9)]
    for i, (ux, uy) in enumerate(leaves):
        lx, ly = cx + ux * r * 0.75, cy + uy * r * 0.75
        c = (70, 150, 72) if i % 2 else (96, 176, 84)
        d.ellipse((lx - r * 0.45, ly - r * 0.45, lx + r * 0.45, ly + r * 0.45), fill=c4(c))
    stamp(l)
    l, d = layer()
    disc(d, cx, cy, r * 0.5, r * 0.5, (60, 128, 64))
    for ux, uy in leaves[:6]:
        d.line((cx, cy, cx + ux * r * 0.8, cy + uy * r * 0.8), fill=c4((128, 196, 104)))
    disc(d, cx, cy, 3, 3, (150, 206, 120))
    stamp(l, outline=False, shadow=0)


def pot_plant(cx, cy, r=16):
    l, d = layer()
    disc(d, cx, cy, r, r, (186, 96, 64))
    d.ellipse((cx - r + 3, cy - r + 3, cx + r - 3, cy + r - 3), fill=c4((86, 58, 44)))
    hl(d, cx, cy, r, r, (214, 130, 92))
    stamp(l)
    plant(cx, cy, int(r * 0.72))


def chair(cx, cy, back):
    """Top-down chair: seat square with a backrest bar on the given side (n/s/e/w)."""
    l, d = layer()
    box(d, cx - 11, cy - 10, cx + 11, cy + 10, (140, 92, 56))
    d.rectangle((cx - 8, cy - 7, cx + 8, cy + 7), fill=c4((166, 112, 68)))
    bx = {'n': (cx - 12, cy - 14, cx + 12, cy - 10), 's': (cx - 12, cy + 10, cx + 12, cy + 14),
          'w': (cx - 15, cy - 11, cx - 11, cy + 11), 'e': (cx + 11, cy - 11, cx + 15, cy + 11)}[back]
    box(d, *bx, (112, 70, 42))
    stamp(l)


def stool(cx, cy, r=11):
    l, d = layer()
    disc(d, cx, cy, r, r, (132, 86, 52))
    disc(d, cx, cy, r - 3, r - 3, (164, 110, 66))
    hl(d, cx, cy, r - 3, r - 3, (196, 140, 88))
    stamp(l)


def plate(d, cx, cy, r, food=None):
    disc(d, cx, cy, r, r, (236, 236, 232), ring=(178, 184, 188))
    if food:
        disc(d, cx, cy, r - 4, r - 4, food)
        d.point((cx - 1, cy - 2), fill=c4(k(food, 1.3)))


# ================================================================ build

# Outer walls / ground outside
ImageDraw.Draw(base).rectangle((0, 0, W, H), fill=c4((70, 54, 52)))

# Floors
checker(20, 20, 398, 222, 16, (240, 228, 202), (216, 182, 148))
tiles(408, 20, 586, 222, 12, (200, 218, 230), (160, 184, 202))
planks(596, 20, 940, 222, 12, [(150, 96, 62), (142, 90, 58), (158, 102, 66)], (112, 70, 46))
planks(20, 232, 940, 520, 14, [(206, 148, 86), (198, 140, 80), (212, 156, 94)], (164, 110, 62))

# Walls (top-down cut): outer frame + room partitions, door gaps cut out
wl, wd = layer()
WALL, CAP = (150, 122, 110), (178, 150, 134)
for r in [(0, 0, 959, 19), (0, 0, 19, 539), (940, 0, 959, 539), (0, 520, 959, 539),
          (20, 222, 939, 231), (398, 20, 407, 231), (586, 20, 595, 231)]:
    wd.rectangle(r, fill=c4(WALL))
for gap in [(178, 222, 225, 231), (466, 222, 513, 231), (722, 222, 769, 231), (884, 520, 931, 539)]:
    wd.rectangle(gap, fill=(0, 0, 0, 0))
stamp(wl, outline=True, shadow=3)
cap = ImageDraw.Draw(base)
for x0, y0, x1, y1 in [(2, 2, 957, 16), (2, 2, 16, 537), (943, 2, 957, 537), (2, 523, 881, 537), (934, 523, 957, 537),
                       (21, 224, 175, 229), (228, 224, 463, 229), (516, 224, 719, 229), (772, 224, 938, 229),
                       (400, 21, 405, 219), (588, 21, 593, 219)]:
    cap.line((x0, y0, x1, y0), fill=c4(CAP))
# darker inner edge so the walls read as thick cut walls
for r in [(20, 19, 939, 19), (19, 20, 19, 519), (940, 20, 940, 519), (20, 231, 939, 231)]:
    cap.line(r, fill=c4(k(WALL, 0.78)))

# Windows in the outer wall (glass seen from above)
for x0, x1 in [(116, 186), (446, 498), (690, 770), (280, 340)]:
    l, d = layer()
    box(d, x0, 5, x1, 14, (164, 120, 84))
    d.rectangle((x0 + 3, 8, x1 - 3, 11), fill=c4((168, 214, 236)))
    d.line((x0 + 5, 8, x0 + 12, 8), fill=c4((236, 248, 252)))
    d.line(((x0 + x1) // 2, 8, (x0 + x1) // 2, 11), fill=c4((164, 120, 84)))
    stamp(l, shadow=0)

# Door thresholds + open door leaves
for gx0, gx1, y0, y1, hinge in [(178, 225, 222, 231, 'L'), (466, 513, 222, 231, 'L'), (722, 769, 222, 231, 'R')]:
    t = ImageDraw.Draw(base)
    t.rectangle((gx0, y0, gx1, y1), fill=c4((176, 124, 76)))
    t.line((gx0, y0 + 4, gx1, y0 + 4), fill=c4((150, 102, 60)))
    l, d = layer()
    x = gx0 + 1 if hinge == 'L' else gx1 - 4
    box(d, x, y0 - 42, x + 3, y0 - 1, (186, 132, 82), bevel=False)
    stamp(l, shadow=1)

# Main entrance (bottom-right): threshold, step outside, door leaf, mat inside
t = ImageDraw.Draw(base)
t.rectangle((884, 520, 931, 539), fill=c4((150, 148, 142)))
for y in (526, 532):
    t.line((884, y, 931, y), fill=c4((128, 126, 120)))
t.rectangle((884, 520, 931, 523), fill=c4((176, 124, 76)))
l, d = layer()
box(d, 927, 478, 931, 519, (186, 132, 82), bevel=False)
d.point((929, 498), fill=c4((236, 200, 90)))
stamp(l, shadow=1)
l, d = layer()
box(d, 880, 496, 922, 516, (132, 92, 62))
for x in range(884, 920, 4):
    d.line((x, 499, x, 513), fill=c4((112, 76, 52)))
stamp(l, shadow=1)

# ---------------- Kitchen
l, d = layer()  # fridge
box(d, 22, 22, 62, 74, (206, 214, 222))
d.rectangle((25, 25, 59, 68), fill=c4((222, 230, 236)))
d.line((22, 70, 62, 70), fill=c4((150, 160, 172)))
d.rectangle((26, 71, 58, 73), fill=c4((170, 178, 188)))
d.rectangle((52, 30, 54, 62), fill=c4((150, 160, 172)))
disc(d, 34, 34, 3, 3, (206, 72, 56)); disc(d, 42, 40, 3, 3, (232, 176, 60))
stamp(l)
l, d = layer()  # counter along the top wall
box(d, 64, 20, 397, 62, (226, 210, 178))
d.rectangle((64, 58, 397, 62), fill=c4((176, 140, 104)))
for x in range(64, 397, 37):
    d.point((x + 18, 60), fill=c4((236, 210, 150)))
stamp(l)
l, d = layer()  # stove
box(d, 196, 23, 254, 56, (54, 54, 64))
for cx, cy in [(210, 34), (240, 34), (210, 48), (240, 48)]:
    d.ellipse((cx - 7, cy - 5, cx + 7, cy + 5), outline=c4((118, 118, 132)))
    d.ellipse((cx - 3, cy - 2, cx + 3, cy + 2), outline=c4((92, 92, 104)))
for x in range(202, 250, 9):
    d.point((x, 54), fill=c4((200, 200, 210)))
stamp(l, shadow=0)
l, d = layer()  # pot on the stove
disc(d, 240, 34, 9, 7, (176, 182, 192))
disc(d, 240, 34, 6, 4, (226, 132, 56))
d.point((238, 33), fill=c4((250, 190, 110)))
d.rectangle((249, 33, 254, 35), fill=c4((60, 60, 66)))
stamp(l, shadow=1)
l, d = layer()  # sink
box(d, 270, 24, 324, 56, (190, 198, 208))
d.rounded_rectangle((276, 30, 318, 52), 4, fill=c4((144, 156, 172)))
d.line((278, 32, 300, 32), fill=c4((176, 186, 198)))
d.rectangle((295, 24, 299, 31), fill=c4((110, 118, 130)))
stamp(l, shadow=0)
l, d = layer()  # cutting board, veg, knife
box(d, 336, 27, 376, 53, (204, 160, 108))
disc(d, 346, 37, 5, 5, (214, 62, 50)); d.point((345, 35), fill=c4((246, 140, 120)))
disc(d, 358, 42, 5, 4, (92, 164, 72)); d.point((356, 41), fill=c4((150, 206, 120)))
d.rectangle((345, 47, 368, 48), fill=c4((200, 206, 214))); d.rectangle((369, 46, 374, 49), fill=c4((70, 50, 40)))
stamp(l, shadow=1)
l, d = layer()  # fruit bowl and jars
disc(d, 92, 40, 13, 12, (230, 226, 214))
for cx, cy, c in [(87, 36, (214, 62, 50)), (97, 38, (240, 160, 48)), (91, 45, (120, 176, 72))]:
    disc(d, cx, cy, 4, 4, c)
for i, c in enumerate([(206, 72, 56), (232, 176, 60), (94, 150, 80), (226, 226, 214)]):
    x = 124 + i * 15
    disc(d, x, 38, 5, 5, (210, 226, 232)); disc(d, x, 38, 3, 3, c)
stamp(l, shadow=1)
l, d = layer()  # kitchen island
box(d, 110, 102, 302, 150, (176, 120, 72))
for y in range(108, 148, 8):
    d.line((114, y, 298, y), fill=c4((160, 108, 64)))
stamp(l)
l, d = layer()
plate(d, 138, 124, 11, (236, 190, 70))
box(d, 168, 114, 210, 136, (244, 240, 228)); [d.line((172, y, 204, y), fill=c4((150, 140, 130))) for y in (119, 124, 129)]
box(d, 236, 110, 286, 142, (150, 104, 62))
for cx, cy, c in [(248, 122, (214, 62, 50)), (262, 120, (96, 168, 76)), (274, 128, (240, 160, 48)), (252, 133, (240, 160, 48)), (268, 134, (214, 62, 50))]:
    disc(d, cx, cy, 5, 5, c); d.point((cx - 2, cy - 2), fill=c4(k(c, 1.35)))
stamp(l, shadow=1)
for x in (140, 206, 272):
    stool(x, 170)
l, d = layer()  # bin
disc(d, 372, 196, 12, 12, (110, 120, 136)); disc(d, 372, 196, 9, 9, (132, 142, 158)); d.line((366, 196, 378, 196), fill=c4((96, 104, 120)))
stamp(l)

# ---------------- Bathroom
l, d = layer()  # vanity with basin
box(d, 410, 22, 466, 58, (232, 228, 220))
d.ellipse((420, 28, 456, 52), fill=c4((176, 196, 212)))
d.ellipse((424, 31, 452, 49), fill=c4((150, 174, 194)))
d.rectangle((436, 23, 440, 31), fill=c4((150, 158, 170)))
disc(d, 462, 30, 3, 3, (240, 150, 170))
stamp(l)
l, d = layer()  # bathtub
d.rounded_rectangle((482, 22, 584, 112), 8, fill=c4((238, 242, 246)))
d.rounded_rectangle((490, 30, 576, 104), 6, fill=c4((92, 154, 200)))
d.line((494, 34, 530, 34), fill=c4((150, 196, 226)))
for cx, cy in [(554, 90), (560, 84), (548, 86), (520, 70)]:
    disc(d, cx, cy, 3, 3, (236, 246, 252))
d.rectangle((528, 23, 538, 29), fill=c4((150, 158, 170)))
stamp(l)
l, d = layer()  # toilet facing right
box(d, 410, 150, 424, 190, (236, 240, 244))
d.ellipse((422, 154, 456, 186), fill=c4((236, 240, 244)))
d.ellipse((428, 159, 452, 181), fill=c4((176, 196, 210)))
d.ellipse((432, 162, 450, 178), fill=c4((140, 176, 200)))
d.point((416, 158), fill=c4((160, 168, 178)))
stamp(l)
l, d = layer()  # bath mat
box(d, 494, 132, 552, 160, (92, 164, 96))
for x in range(498, 550, 6):
    d.line((x, 135, x, 157), fill=c4((120, 190, 118)))
stamp(l, shadow=1)
pot_plant(566, 198, 14)
l, d = layer()  # towel ring
box(d, 410, 96, 416, 130, (226, 120, 104), bevel=False)
stamp(l, shadow=1)

# ---------------- Bedroom
l, d = layer()  # round rug
disc(d, 724, 156, 64, 46, (64, 116, 176))
d.ellipse((672, 120, 776, 192), outline=c4((176, 206, 232)))
d.ellipse((690, 132, 758, 180), outline=c4((176, 206, 232)))
disc(d, 724, 156, 14, 10, (96, 148, 204))
stamp(l, shadow=0)
l, d = layer()  # wardrobe
box(d, 600, 21, 690, 58, (126, 82, 54))
d.rectangle((603, 24, 687, 52), fill=c4((140, 92, 60)))
d.line((645, 24, 645, 52), fill=c4((104, 66, 44)))
d.rectangle((600, 54, 690, 58), fill=c4((104, 66, 44)))
stamp(l)
l, d = layer()  # desk + paper + lamp
box(d, 604, 110, 664, 146, (150, 102, 66))
box(d, 612, 116, 636, 138, (244, 240, 228)); [d.line((615, y, 632, y), fill=c4((150, 140, 130))) for y in (121, 126, 131)]
disc(d, 652, 124, 6, 6, (250, 216, 112)); disc(d, 652, 124, 3, 3, (255, 244, 196))
stamp(l)
stool(634, 164, 10)
l, d = layer()  # side table + lamp + book
box(d, 778, 22, 814, 58, (140, 92, 60))
disc(d, 790, 34, 8, 8, (250, 216, 112)); disc(d, 790, 34, 4, 4, (255, 246, 200))
box(d, 800, 44, 811, 54, (70, 110, 170))
stamp(l)
l, d = layer()  # bed (head against the top wall)
box(d, 818, 21, 936, 182, (112, 72, 48))
d.rectangle((822, 24, 932, 32), fill=c4((96, 60, 40)))
d.rectangle((823, 33, 931, 178), fill=c4((236, 230, 214)))
stamp(l)
l, d = layer()
for x0 in (828, 882):
    d.rounded_rectangle((x0, 38, x0 + 44, 62), 5, fill=c4((246, 242, 232)))
    d.line((x0 + 4, 41, x0 + 30, 41), fill=c4((255, 255, 250)))
    d.line((x0 + 6, 58, x0 + 40, 58), fill=c4((214, 206, 190)))
stamp(l, shadow=1)
l, d = layer()  # blanket with folded top
box(d, 821, 76, 933, 180, (206, 66, 58))
d.rectangle((821, 76, 933, 86), fill=c4((240, 236, 222)))
d.line((821, 87, 933, 87), fill=c4((176, 50, 44)))
for y in range(98, 176, 14):
    d.line((825, y, 929, y), fill=c4((186, 56, 50)))
for x in range(835, 925, 18):
    for y in range(92, 176, 14):
        d.point((x, y + 6), fill=c4((240, 160, 120)))
stamp(l, shadow=1)

# ---------------- Living / hallway
l, d = layer()  # low bookshelf against the room wall
box(d, 28, 234, 154, 266, (112, 72, 48))
x = 32
cols = [(206, 72, 56), (64, 116, 176), (232, 176, 60), (94, 150, 80), (150, 96, 160), (226, 226, 214), (226, 120, 60)]
while x < 148:
    w = rnd.choice((4, 5, 6))
    c = rnd.choice(cols)
    d.rectangle((x, 238, x + w - 1, 262), fill=c4(c))
    d.line((x, 238, x + w - 1, 238), fill=c4(k(c, 1.3)))
    x += w + 1
d.line((90, 236, 90, 264), fill=c4((96, 60, 40)))
stamp(l)
l, d = layer()  # side table with the open recipe book
box(d, 366, 250, 414, 292, (150, 102, 66))
box(d, 372, 256, 408, 282, (242, 232, 206))
d.line((390, 256, 390, 282), fill=c4((176, 150, 120)))
for y in (262, 267, 272):
    d.line((375, y, 386, y), fill=c4((140, 120, 110))); d.line((394, y, 405, y), fill=c4((140, 120, 110)))
d.rectangle((388, 282, 391, 288), fill=c4((206, 62, 56)))
stamp(l)
for cx, cy, b in [(244, 300, 'n'), (296, 300, 'n'), (244, 420, 's'), (296, 420, 's'), (180, 360, 'w'), (360, 360, 'e')]:
    chair(cx, cy, b)
l, d = layer()  # dining table + checked cloth
box(d, 198, 316, 342, 404, (140, 92, 60))
d.rectangle((204, 322, 336, 398), fill=c4((248, 242, 230)))
for x in range(204, 337, 12):
    d.line((x, 322, x, 398), fill=c4((240, 150, 120)))
for y in range(322, 399, 12):
    d.line((204, y, 336, y), fill=c4((240, 150, 120)))
stamp(l)
l, d = layer()
plate(d, 236, 340, 11, (220, 178, 150)); plate(d, 304, 380, 11, (220, 178, 150))
disc(d, 270, 360, 7, 7, (240, 160, 48)); d.point((268, 358), fill=c4((255, 210, 120)))
disc(d, 300, 340, 5, 5, (230, 236, 240)); disc(d, 300, 340, 3, 3, (150, 96, 62))
stamp(l, shadow=1)
l, d = layer()  # TV console + TV seen from above
box(d, 566, 236, 706, 262, (104, 66, 44))
for x in (600, 636, 672):
    d.line((x, 239, x, 259), fill=c4((86, 54, 36)))
stamp(l)
l, d = layer()
box(d, 590, 240, 682, 248, (46, 48, 58))
d.line((594, 241, 640, 241), fill=c4((110, 120, 140)))
d.rectangle((630, 248, 642, 254), fill=c4((60, 62, 72)))
stamp(l, shadow=1)
l, d = layer()  # floor lamp: warm pool of light, then the shade
disc(d, 880, 274, 26, 22, (226, 172, 104))
stamp(l, outline=False, shadow=0)
l, d = layer()
disc(d, 880, 272, 13, 13, (250, 210, 104)); disc(d, 880, 272, 7, 7, (255, 240, 180)); disc(d, 880, 272, 2, 2, (110, 80, 50))
stamp(l)
l, d = layer()  # living-room rug
box(d, 590, 296, 864, 488, (206, 62, 58), bevel=False)
d.rectangle((598, 304, 856, 480), outline=c4((240, 180, 60)))
d.rectangle((602, 308, 852, 476), outline=c4((168, 44, 46)))
d.polygon([(727, 324), (806, 392), (727, 460), (648, 392)], fill=c4((168, 44, 46)))
d.polygon([(727, 340), (790, 392), (727, 444), (664, 392)], fill=c4((240, 180, 60)))
d.polygon([(727, 352), (776, 392), (727, 432), (678, 392)], fill=c4((206, 62, 58)))
for x in range(594, 862, 6):
    d.point((x, 293), fill=c4((240, 214, 170))); d.point((x, 491), fill=c4((240, 214, 170)))
stamp(l, shadow=0)
l, d = layer()  # coffee table
box(d, 684, 352, 784, 396, (132, 88, 58))
d.rectangle((688, 356, 780, 392), fill=c4((150, 102, 66)))
stamp(l)
l, d = layer()
disc(d, 704, 372, 7, 7, (240, 160, 48)); d.point((702, 370), fill=c4((255, 210, 120)))
box(d, 728, 362, 768, 384, (244, 240, 228)); d.line((732, 368, 760, 368), fill=c4((150, 140, 130))); d.line((732, 374, 754, 374), fill=c4((150, 140, 130)))
disc(d, 774, 386, 4, 4, (236, 236, 232)); disc(d, 774, 386, 2, 2, (110, 70, 44))
stamp(l, shadow=1)
l, d = layer()  # sofa, back along the bottom, facing up to the TV
box(d, 624, 428, 834, 494, (40, 96, 72))
d.rectangle((624, 478, 834, 494), fill=c4((32, 80, 60)))
d.line((628, 480, 830, 480), fill=c4((56, 120, 88)))
box(d, 624, 428, 644, 478, (34, 86, 64)); box(d, 814, 428, 834, 478, (34, 86, 64))
stamp(l)
l, d = layer()
for x0 in (648, 731):
    d.rounded_rectangle((x0, 432, x0 + 80, 474), 4, fill=c4((76, 156, 90)))
    d.line((x0 + 4, 435, x0 + 60, 435), fill=c4((112, 190, 116)))
    d.line((x0 + 3, 471, x0 + 77, 471), fill=c4((58, 128, 74)))
d.rounded_rectangle((650, 456, 672, 474), 3, fill=c4((240, 180, 60)))
d.rounded_rectangle((786, 456, 808, 474), 3, fill=c4((240, 180, 60)))
stamp(l, shadow=1)

# Potted plants along the bottom
for cx, cy in ((58, 492), (442, 492), (856, 498)):
    pot_plant(cx, cy, 17)

# ---------------------------------------------------------------- save
img = base.convert('RGB')
img.save(os.path.join(OUT, 'bg-rumah-v3.png'))
img.resize((W * 2, H * 2), Image.NEAREST).save(os.path.join(OUT, 'bg-rumah-v3@1920.png'))
print('saved', OUT)
